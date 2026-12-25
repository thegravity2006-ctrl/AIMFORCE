using System;
using System.Windows.Forms;
using System.Globalization;
namespace Forge {
static partial class Checks {
    public static string CheckCarry(Port port){
        var mesh=new Mesh();
        string report=CheckHands(port);
        foreach(int fps in new[]{30,60,144}){
            float dt=1f/fps;
            var runner=new Round(new Profile(null),port,1,fps==60?36:33);
            runner.pos=new V(0,1.58f,-5.9f);runner.pitch=0;runner.ToggleRun();
            int strideCount=0,against=0;
            float peak=0,shake=0,reach=0,braking=0,min=1,max=-1;
            V last=default;
            for(int i=0;i<2*fps;i++){
                if(i==fps)runner.keys[(int)Keys.A]=true;
                if(i==fps*5/4){runner.keys[(int)Keys.A]=false;runner.keys[(int)Keys.D]=true;}
                if(i==fps*3/2)runner.ReleaseInput();
                runner.Tick(dt);
                V offset=runner.carry.offset;
                mesh.count=0;Avatar.Draw(mesh,runner,medium:true);
                peak=Math.Max(peak,offset.Length);
                shake=Math.Max(shake,(offset-last).Length/dt);
                reach=Math.Max(reach,mesh.armReach);
                if(i>=fps*3/2)braking=Math.Max(braking,offset.z);
                last=offset;
                if(i>fps/3&&i<fps){
                    min=Math.Min(min,offset.y);max=Math.Max(max,offset.y);
                    float swing=mesh.rightFoot.z-mesh.leftFoot.z;
                    if(Math.Abs(swing)>.61f){
                        strideCount++;
                        if(mesh.hipAxis.z*swing>.015f&&mesh.shoulderAxis.z*swing<-.009f)against++;
                    }
                }
                var mount=mesh.loadFrame;
                Assert(Math.Abs(V.Dot(mount.y,mount.x))+Math.Abs(V.Dot(mount.y,mount.z))+Math.Abs(V.Dot(mount.x,mount.z))<.0001f,"square pack frame");
                Assert(mount.shift.Length<=.026f,"pack yoke excursion");
                if(i==fps/2){
                    V point=mount.Point(new V(.11f,.416f,-.26f));
                    runner.Orbit(true);runner.yaw+=1.37f;
                    mesh.count=0;Avatar.Draw(mesh,runner);
                    Assert((runner.carry.offset-offset).Length==0&&(point-mesh.loadFrame.Point(new V(.11f,.416f,-.26f))).Length<.0001f,"free look and redraw preserve pack");
                    runner.Orbit(false);
                }
            }
            report+=string.Format(CultureInfo.InvariantCulture,"Kit {0} Hz  opposite={1}/{2} travel={3:F2}mm peak={4:F2}mm brake={5:F2}mm speed={6:F3}m/s reach={7:F3}m\r\n",fps,against,strideCount,(max-min)*1000,peak*1000,braking*1000,shake,reach);
            Assert(strideCount>fps*.18f&&against>=strideCount*.78f,"hip and shoulder coordination "+report);
            Assert(peak<.0322f&&shake<1.58f&&max-min>.021f&&braking>.005f,"load response "+report);
            Assert(reach<.554f&&runner.carry.offset.Length<.0001f,"arm reach and settlement "+report);
            runner.Jump();Step(runner,1.28f);
            Assert(runner.grounded&&runner.carry.offset.Length<.0001f,"landing settlement");
        }
        for(int level=1;level<=3;level++){
            V hip=new V(.87f,.86f,-2.57f);
            var steady=LoadFrame.Mount(hip,V.X,V.Y,V.Z,default,level);
            var loaded=LoadFrame.Mount(hip,V.X,V.Y,V.Z,new V(.016f,-.021f,.003f),level);
            V anchor=new V(0,.433f,-.139f);
            Assert((steady.Point(anchor)-(hip+anchor)).Length<.00002f,"upper anchor by grade");
            Assert((loaded.Point(anchor)-steady.Point(anchor)-loaded.shift).Length<.00002f,"strap and pack agree");
            V a=new V(.145f,.15f,-.311f),b=new V(-.15f,.42f,-.184f);
            Assert(Math.Abs((steady.Point(a)-steady.Point(b)).Length-(loaded.Point(a)-loaded.Point(b)).Length)<.00001f,"rigid bag when loaded");
        }
        return report+"Hip counter-rotation, reach, pack pivot, free look, wet rig, stop and landing recovery PASS\r\n";
    }
    static void CarryHands(Port port,Scene scene,Dx dx){
        var u=new Profile(null);
        var r=new Round(u,port,1,33);
        r.pos=new V(0,1.58f,-5.7f);r.pitch=-.067f;
        r.Orbit(true);
        void Pose(string shot,float turn,float tilt,float distance,int field){
            u.cfg[1]=field;r.yaw=turn;r.pitch=tilt;r.follow=distance;
            scene.Draw(dx,r);dx.Save("checks/"+shot+".png");
        }
        for(int i=0;i<Catalog.Gear.Length;i++){
            r.gear=i;
            Pose("held"+i,2.145f,-.149f,1.812f,44);
        }
        r.gear=5;
        Pose("palm",4.188f,-.155f,1.574f,37);
        r.gear=0;
        Pose("butt",4.591f,-.191f,1.815f,39);
        r.Orbit(false);u.cfg[1]=70;r.third=false;Step(r,.54f);
        r.gear=5;r.zoom=1;scene.Draw(dx,r);dx.Save("checks/compactSight.png");
        r.zoom=0;r.ToggleRun();Step(r,.95f);
        scene.Draw(dx,r);dx.Save("checks/compactRun.png");
        r.gear=0;scene.Draw(dx,r);dx.Save("checks/rifleRun.png");
        r.Orbit(true);r.gear=6;
        Pose("compactStride",2.374f,-.115f,1.59f,41);
        Pose("compactFront",3.516f,-.087f,1.69f,43);
        r.gear=4;
        Pose("longStride",1.827f,-.121f,1.617f,42);
    }
    static string CheckHands(Port port){
        var m=new Mesh();
        var r=new Round(new Profile(null),port,1,33);
        r.pos=new V(0,1.58f,-5.75f);
        float largest=0,clearance=2,compactSpan=0;
        for(int gear=0;gear<Catalog.Gear.Length;gear++){
            for(int i=0;i<9;i++){
                r.gear=gear;r.motion=i%2;r.runBlend=i%2;r.kick=i==7?.81f:0;
                r.pitch=i<3?-.86f:i>5?.77f:0;
                r.step=.87f*i;r.zoom=i%3==0?1:0;r.duck=i==3?1:0;
                m.count=0;Avatar.Draw(m,r,medium:true);
                var p=m.hold;
                Assert(p.model==gear && V.Dot(V.Cross(p.x,p.y),p.z)>.999f,"weapon frame "+gear);
                Assert((p.Wrist(-1)-m.wristL).Length<.00004f&&(p.Wrist(1)-m.wristR).Length<.00004f,"hand sockets");
                largest=Math.Max(largest,m.armReach);
                float ahead=V.Dot(p.Muzzle-m.wristL,p.z);
                clearance=Math.Min(clearance,ahead);
                Assert(m.armReach<.554f&&ahead>.139f,"elbow and muzzle "+gear+" sample "+i+" reach "+m.armReach+" clearance "+ahead);
                if(p.Compact){
                    compactSpan=Math.Max(compactSpan,(m.wristR-m.wristL).Length);
                    Assert((m.wristL-p.Handle).Length<.091f&&(m.wristR-p.Handle).Length<.098f,"compact grip");
                }else Assert(V.Dot(m.wristL-m.wristR,p.z)>.241f,"forward support");
            }
        }
        for(int gear=5;gear<=6;gear++){
            var aim=HoldFrame.FirstCompact(gear,0,0,0,0,0,0,0,0,default);
            V sight=aim.Point(0,.094f*aim.scale,.25f*aim.scale);
            Assert(Math.Abs(sight.x)+Math.Abs(sight.y)<.001f,"compact sight alignment");
            int dots=0;
            foreach(var a in Models.Gear[gear]){
                if(a.mat==4&&Math.Abs(a.p.x)<.00001f&&a.p.z>.45f){
                    V pt=aim.at+new V(a.p.x,a.p.y,a.p.z)*aim.scale;
                    if(Math.Abs(pt.x)+Math.Abs(pt.y)<.0001f)dots++;
                }
            }
            Assert(dots>=10,"front sight aligned with compact rear sight "+gear);
            for(int step=0;step<12;step++){
                float bob=(float)Math.Sin(step*Math.PI/6);
                var view=HoldFrame.FirstCompact(gear,1,bob,1,.012f,.21f,.224f,.57f,.002f,default);
                m.count=0;view.DrawArms(m);
                for(int i=0;i<m.count;i++)Assert(V.Dot(m.v[i].p-view.Muzzle,view.z)<-.057f,"first person fingertip clearance");
            }
        }
        return string.Format(CultureInfo.InvariantCulture,"Ten carry poses, 90 rig samples, 24 compact glove sweeps, max reach={0:F3}m, min support wrist to muzzle={1:F3}m, compact span={2:F3}m PASS\r\n",largest,clearance,compactSpan);
    }
    static void CarryViews(Port port,Scene scene,Dx dx){
        CarryHands(port,scene,dx);
        foreach(int seed in new[]{33,36}){
            var u=new Profile(null);
            var runner=new Round(u,port,1,seed);
            runner.pos=new V(0,1.58f,-6.2f);
            runner.pitch=-.04f;runner.ToggleRun();runner.Orbit(true);
            Step(runner,.91f);
            void Pose(string name,float yaw,float tilt,float radius,int fov){
                u.cfg[1]=fov;
                runner.yaw=yaw;runner.pitch=tilt;runner.follow=radius;
                scene.Draw(dx,runner);dx.Save("checks/"+name+".png");
            }
            if(seed==36){
                Pose("carryRain",-.59f,-.134f,1.49f,47);
                runner.keys[(int)Keys.D]=true;Step(runner,.117f);
                Pose("carryTurn",-.69f,-.136f,1.51f,47);
                continue;
            }
            for(int i=0;i<6;i++){
                Pose("swing"+i,-1.092f,-.094f,2.24f,55);
                Step(runner,.077f);
            }
            Pose("frontRig",2.53f,-.157f,1.76f,42);
            Pose("rightGrip",-2.467f,-.147f,1.728f,43);
            Pose("crossbody",3.122f,-.161f,1.861f,54);
            Pose("shoulder",-.746f,-.149f,1.61f,39);
            Pose("elbow",1.798f,-.134f,1.65f,40);
            Pose("brace",-.639f,-.153f,1.42f,42);
            runner.autoRun=false;Step(runner,.05f);
            Pose("brake",-.639f,-.153f,1.42f,42);
            Step(runner,.39f);
            Pose("settle",-.639f,-.153f,1.42f,42);
        }
    }
}
}
