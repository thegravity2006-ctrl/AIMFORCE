using System;
using System.Globalization;
using System.Windows.Forms;
namespace Forge {
static partial class Checks {
    // Simulate the same inputs at several update rates. Only use transient
    // profiles and a test field, never a saved character or an active game.
    public static void SprintSamples(){
        var world=new Port(true);
        V hill=TestHillside(world,out var up);
        var m=new Mesh();
        foreach(int hz in new[]{30,60,90,120,144}){
            float span=0,ankle=0,knee=0,skid=0,stopped=0,bearing=0;
            int count=0,frames=0;
            for(int c=0;c<8;c++){
                var r=c<3?BankCourse(world,hill,c==0?up:c==1?up*-1:V.Cross(V.Y,up)):new Round(new Profile(null),world,1,33);
                r.gait=2;
                if(c==7)r.ToggleRun();else r.keys[(int)Keys.W]=true;
                V[] last=new V[2],joint=new V[2];
                bool[] locked=new bool[2];
                int end=(int)Math.Round(.805*hz);
                V at=default;
                for(int i=0;i<hz;i++){
                    float t=i/(float)hz;
                    if(c==4&&t>.32f&&t<.67f)r.yaw+=6.4f/hz;
                    if(c>=5){
                        r.keys[(int)Keys.A]=t>.351f&&t<.508f;
                        r.keys[(int)Keys.D]=t>=.508f&&i<end;
                    }
                    if(c==6&&t>.27f&&t<.68f){r.Orbit(true);r.yaw+=3.1f/hz;}
                    if(i==end){
                        at=r.pos;
                        if(c==7)r.ToggleMap();else r.ReleaseInput();
                    }
                    r.Tick(1f/hz);
                    if(i>=end){
                        V d=r.pos-at;d.y=0;
                        stopped=Math.Max(stopped,d.Length);
                        if(c==7)Assert(!r.autoRun&&r.MapOpen,"auto run on map");
                    }
                    if(c==6&&i<end)bearing=Math.Max(bearing,Math.Abs(r.BodyYaw));
                    if(t<.21f)continue;
                    Assert(r.grounded,"terrain gap "+hz+" course "+c);
                    frames++;
                    m.count=0;Avatar.Draw(m,r,medium:true);
                    V root=new V(r.pos.x,r.feet,r.pos.z);
                    var g=new GroundFrame(r,root,new V((float)Math.Sin(r.BodyYaw),0,(float)Math.Cos(r.BodyYaw)));
                    for(int j=0;j<=1;j++){
                        V a=j==0?m.leftAnkle:m.rightAnkle,k=j==0?m.leftKnee:m.rightKnee,h=j==0?m.leftHip:m.rightHip;
                        var goal=r.Goal(g,j*2-1);
                        float d=(a-last[j]).Length;
                        span=Math.Max(span,(a-h).Length);
                        if(t>.21f+1f/hz){
                            ankle=Math.Max(ankle,d*hz);knee=Math.Max(knee,(k-joint[j]).Length*hz);
                            if(i<end&&locked[j]&&goal.hold){skid=Math.Max(skid,d);count++;}
                        }
                        last[j]=a;joint[j]=k;locked[j]=goal.hold;
                    }
                }
            }
            string row=string.Format(CultureInfo.InvariantCulture,"{0} Hz: {1} poses, {2} contacts, drift {3:F3}mm, ankle {4:F2}m/s, knee {5:F2}m/s, span {6:F3}m, stop {7:F3}mm, orbit {8:F4}rad",hz,frames,count,skid*1000,ankle,knee,span,stopped*1000,bearing);
            Console.WriteLine(row);
            Assert(stopped<.0001f && bearing<.001f && skid<.0015f && count>0 && span<.94f && ankle<24 && knee<24,row);
        }
        Console.WriteLine("PASS: slopes, continuous turn, reversal, orbit, auto run and live map stops");
    }
}
static class SprintSamples {
    [STAThread]static int Main(){try{Checks.SprintSamples();return 0;}catch(Exception ex){Console.WriteLine(ex);return 1;}}
}
}
