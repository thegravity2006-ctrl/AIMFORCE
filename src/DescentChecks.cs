using System;
using System.Globalization;
using System.Windows.Forms;
namespace Forge {
static partial class Checks {
    // Bound the actual rendered joints, not just the ankle targets. Sweep
    // both feet through a half-stride of alternative stop/turn timings.
    static string CheckDescent(Port world){
        string log="";
        V hill=TestHillside(world,out var rise);
        var m=new Mesh();
        for(int course=0;course<19;course++){
            var r=course==0||course>=4?new Round(new Profile(null),world,1,33):BankCourse(world,hill,course==1?rise:course==2?rise*-1:V.Cross(V.Y,rise));
            r.gait=2;r.keys[(int)Keys.W]=true;
            V[] last=new V[2],prev=new V[2],knee=new V[2],kVel=new V[2];
            float peak=0,stretch=0,acc=0,kPeak=0,kAcc=0,flex=200;

            for(int i=0;i<128;i++){
                if(i>=52&&i<78&&course==4)r.yaw+=.091f;
                if(course>=5){
                    int c=i-(course-5)*2;
                    if(c==50)r.keys[(int)Keys.A]=true;
                    if(c==60){r.keys[(int)Keys.A]=false;r.keys[(int)Keys.D]=true;}
                    if(c==85){r.keys[(int)Keys.D]=r.keys[(int)Keys.W]=false;}
                }
                r.Tick(1/120f);
                if(i<28)continue;
                m.count=0;Avatar.Draw(m,r,medium:true);
                Assert(r.grounded,"grounded sprint "+course);
                for(int j=0;j<=1;j++){
                    V a=j==0?m.leftAnkle:m.rightAnkle,k=j==0?m.leftKnee:m.rightKnee,h=j==0?m.leftHip:m.rightHip;
                    float angle=(float)(Math.Acos(Round.Clamp(V.Dot((k-h).Unit,(a-k).Unit),-1,1))*180/Math.PI);
                    V v=a-last[j],diff=v-prev[j],vk=k-knee[j],dk=vk-kVel[j];
                    if(i>=30){
                        peak=Math.Max(peak,v.Length);stretch=Math.Max(stretch,(a-h).Length);
                        kPeak=Math.Max(kPeak,vk.Length);
                        kAcc=Math.Max(kAcc,dk.Length);flex=Math.Min(flex,angle);
                        acc=Math.Max(acc,diff.Length);
                    }
                    last[j]=a;prev[j]=v;knee[j]=k;kVel[j]=vk;
                }
            }
            string entry=string.Format(CultureInfo.InvariantCulture,
                "Descent {0}: span={1:F3}m ankle={2:F1}mm delta={3:F1}mm knee={4:F1}mm delta={5:F1}mm flex={6:F1}deg at 120Hz\r\n",
                course,stretch,peak*1000,acc*1000,kPeak*1000,kAcc*1000,flex);
            Assert(stretch<.903f&&flex>15&&peak<.17f&&kPeak<.18f,"leg extension "+entry);
            Assert(acc<(course<5?.082f:.151f)&&kAcc<(course<5?.075f:.161f),"limb discontinuity "+entry);
            log+=entry;
        }
        return log+"Downhill, cross-slope, turns and 14 staggered sprint reversals PASS\r\n";
    }
}
}
