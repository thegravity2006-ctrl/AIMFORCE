using System;
using System.Windows.Forms;
namespace Forge {
static partial class Checks {
    // Find a traversable side slope on the current layout, clear in all
    // directions. A fixed coordinate would put later seeds inside a tree.
    static V TestHillside(Port port,out V ascent){
        for(int z=-422;z<=-73;z+=2)for(int x=-277;x<=277;x+=2){
            V point=new V(x,port.Terrain(x,z),z);
            if(point.y<2.6f)continue;
            V grade=new V(port.Terrain(x+1,z)-port.Terrain(x-1,z),0,port.Terrain(x,z+1)-port.Terrain(x,z-1))*.5f;
            if(grade.Length<.39f||grade.Length>.70f)continue;
            var up=grade.Unit;
            var across=V.Cross(V.Y,up);
            bool ok=true;
            for(int i=-16;ok&&i<=16;i++)for(int j=-4;ok&&j<=4;j++){
                V p=point+up*(i*.35f)+across*(j*.36f);
                float y=port.Terrain(p.x,p.z);
                ok=port.CanStand(p.x,p.z,y,1.79f);
                if(Math.Abs(i)<=6&&Math.Abs(j)<=2&&Math.Abs(y-point.y-V.Dot(p-point,grade))>.47f)ok=false;
                p=point+across*(i*.35f)+up*(j*.36f);
                ok=ok&&port.CanStand(p.x,p.z,port.Terrain(p.x,p.z),1.79f);
            }
            if(!ok)continue;
            ascent=up;return point;
        }
        throw new Exception("No accessible slope");
    }
    static Round BankCourse(Port port,V mid,V dir){
        var r=new Round(new Profile(null),port,1,33);
        r.gait=2;r.keys[(int)Keys.W]=true;
        r.pos=mid-dir*4.85f;
        r.feet=port.Terrain(r.pos.x,r.pos.z);
        r.pos.y=r.feet+1.58f;
        r.yaw=(float)Math.Atan2(dir.x,dir.z);
        return r;
    }
    public static Round HillRunner(Port port,int i){
        var mid=TestHillside(port,out var up);
        V dir=i==0?up:i==1?up*-1:V.Cross(V.Y,up);
        var runner=BankCourse(port,mid,dir);
        runner.Orbit(true);
        runner.yaw+=i==1?1.48f:-1.48f;
        runner.follow=2.19f;
        runner.pitch=i==2?-.018f:-.082f;
        return runner;
    }
    static void BankViews(Port port,Scene scene,Dx dx){
        TreadViews(port,dx);
        for(int i=0;i<3;i++){
            var runner=HillRunner(port,i);
            Step(runner,.39f);
            for(int j=0;j<5;j++){
                scene.Draw(dx,runner);
                dx.Save("checks/bank"+i+j+".png");
                Step(runner,.065f);
            }
        }
    }
    static void CheckBrake(Port port){
        var r=new Round(new Profile(null),port,1,33);
        r.ToggleRun();Step(r,.83f);
        for(int i=0;i<42;i++){
            V root=new V(r.pos.x,r.feet,r.pos.z);
            var frame=new GroundFrame(r,root,V.Z);
            var left=r.Goal(frame,-1);
            if(left.hold){
                r.ReleaseInput();
                var mesh=new Mesh();
                Avatar.Draw(mesh,r,medium:true);
                V fixedPoint=mesh.leftFoot;
                Step(r,.05f);
                mesh.count=0;Avatar.Draw(mesh,r,medium:true);
                Assert((fixedPoint-mesh.leftFoot).Length<.0005f,"braking support displacement");
                Step(r,.37f);
                mesh.count=0;Avatar.Draw(mesh,r,medium:true);
                Assert(Math.Abs(mesh.leftFoot.y-.105f)<.002f&&Math.Abs(mesh.rightFoot.y-.105f)<.002f,"stop stance");
                r.Jump();Step(r,.24f);
                mesh.count=0;Avatar.Draw(mesh,r,medium:true);
                Assert(!r.grounded&&mesh.leftFoot.y>.46f&&mesh.rightFoot.y>.46f,"no stale anchors after jump");
                return;
            }
            r.Tick(.01f);
        }
        throw new Exception("No sprint support before stop");
    }
    public static string CheckBank(Port port){
        var mid=TestHillside(port,out var up);
        var across=V.Cross(V.Y,up);
        var mesh=new Mesh();
        string log="Hillside "+mid.x+","+mid.y+","+mid.z+"\r\n";
        foreach(int k in new[]{0,1,2,3,4}){
            V dir=k==2?up:k==3?up*-1:across;
            var r=k<2?new Round(new Profile(null),port,1,33):BankCourse(port,mid,dir);
            if(k<2){r.gait=k==0?2:1;r.keys[(int)Keys.W]=true;}
            V[] last=new V[2];
            bool[] contact=new bool[2];
            float worst=0,total=0,delta=0,peak=0,hip=0,oldHip=0,prevChange=0,jerk=0,toeGap=100,heelGap=100,maxLift=0,span=0;
            int count=0;
            for(int frame=0;frame<103;frame++){
                if(k==0)r.yaw+=.029f;
                if(k==1){
                    r.keys[(int)Keys.A]=frame>=22&&frame<42;
                    r.keys[(int)Keys.D]=frame>=48&&frame<79;
                    r.keys[(int)Keys.W]=frame<57||frame>=94;
                    r.keys[(int)Keys.S]=frame>=67&&frame<94;
                }
                r.Tick(.01f);
                Assert(r.grounded,"terrain gap in course "+k);
                if(frame<12)continue;
                mesh.count=0;Avatar.Draw(mesh,r,medium:true);

                span=Math.Max(span,mesh.supportSpan);
                float h=mesh.pelvis.y-r.feet,change=h-oldHip;
                if(frame>12)hip=Math.Max(hip,Math.Abs(change));
                if(frame>13)jerk=Math.Max(jerk,Math.Abs(change-prevChange));
                oldHip=h;prevChange=change;
                V root=new V(r.pos.x,r.feet,r.pos.z);
                var framePose=new GroundFrame(r,root,new V((float)Math.Sin(r.BodyYaw),0,(float)Math.Cos(r.BodyYaw)));
                for(int j=0;j<2;j++){
                    var goal=r.Goal(framePose,j*2-1);
                    goal.Fit(port,root);
                    V sole=goal.at-V.Cross(goal.toe,goal.ax)*.103f;
                    float Gap(float a,float b){
                        V p=sole+goal.toe*a+goal.ax*b;
                        return p.y-port.Terrain(p.x,p.z);
                    }
                    float toe=Gap(.213f,0),heel=Gap(-.082f,0);
                    toeGap=Math.Min(toeGap,toe);heelGap=Math.Min(heelGap,heel);
                    if(goal.hold)maxLift=Math.Max(maxLift,Math.Min(toe,heel));
                    var c=framePose.Goal(r,2*j-1);
                    var pt=j==0?mesh.leftFoot:mesh.rightFoot;
                    float movement=(pt-last[j]).Length;
                    if(frame>12)peak=Math.Max(peak,movement);
                    if(c.hold&&contact[j]){
                        worst=Math.Max(worst,movement);total+=movement;count++;
                        delta=Math.Max(delta,Math.Abs(pt.y-last[j].y));
                    }
                    last[j]=pt;contact[j]=c.hold;
                }
            }
            Assert(count>12,"too few foot contacts");
            Assert(worst<.0015f&&peak<.25f,"contact drift or swing jump on course "+k);
            Assert(hip<.025f&&jerk<.012f&&span<.898f,"pelvis or leg reach on course "+k+" span "+span);
            Assert(toeGap>=-.003f&&heelGap>=-.003f&&maxLift<.025f,"tread clearance on course "+k);
            log+=string.Format(System.Globalization.CultureInfo.InvariantCulture,"Course {0}  n={1}  max={2:F3}mm  mean={3:F3}mm  height={4:F3}mm  swingMax={5:F1}mm\r\n",k,count,worst*1000,total*1000/count,delta*1000,peak*1000);
            log+=string.Format(System.Globalization.CultureInfo.InvariantCulture,"  bob={0:F1}mm  diff={1:F1}mm  toe={2:F1}mm  heel={3:F1}mm  tipMax={4:F1}mm  length={5:F3}m\r\n",hip*1000,jerk*1000,toeGap*1000,heelGap*1000,maxLift*1000,span);
        }
        CheckBrake(port);
        log+=CheckRoll(port);
        return log+"Curves, diagonal reversals, uphill, downhill, cross-slope, braking and jump release PASS\r\n";
    }
}
}
