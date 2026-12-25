using System;
using System.IO;
using System.Windows.Forms;
namespace Forge {
static class MotionView{
    [STAThread]
    static int Main(){
        var world=new Port(true);
        var scene=new Scene();
        Directory.CreateDirectory("checks/motion");
        using(var dx=new Dx(IntPtr.Zero,960,540)){
            int frame=0;
            for(int shot=0;shot<3;shot++){
                var r=new Round(new Profile(null),world,1,33);
                r.third=shot!=2;r.pos=new V(0,1.58f,-6.5f);
                if(shot==0){r.Orbit(true);r.follow=2.035f;r.yaw=-1.52f;r.pitch=-.068f;}
                if(shot==1){r.follow=2.91f;r.pitch=-.109f;}
                for(int n=0;n<100;n++){
                    if(n==5)r.ToggleRun();
                    if(shot==1){
                        r.keys[(int)Keys.A]=n>17&&n<38;
                        r.keys[(int)Keys.D]=n>=39&&n<62;
                    }
                    if(n==77)r.ToggleRun();
                    for(int i=0;i<3;i++)r.Tick(1/120f);
                    scene.Draw(dx,r);
                    dx.Save("checks/motion/m"+(frame++).ToString("000")+".png");
                }
                Console.WriteLine("Scene "+shot+" end "+r.pos.x+","+r.pos.z+" airborne "+!r.grounded);
            }
            for(int shot=0;shot<2;shot++){
                var r=new Round(new Profile(null),world,1,33);
                r.pos=new V(0,1.58f,-6.5f);r.gear=shot==0?6:5;
                r.third=shot==0;
                if(shot==0){
                    r.Orbit(true);r.follow=1.879f;r.yaw=2.294f;r.pitch=-.113f;
                    r.user.cfg[1]=49;
                }else for(int k=0;k<70;k++)r.Tick(1/120f);
                for(int n=0;n<100;n++){
                    if(n==7||n==59)r.ToggleRun();
                    if(shot==1)r.aim=n>=66&&n<91;
                    for(int i=0;i<3;i++)r.Tick(1/120f);
                    scene.Draw(dx,r);
                    dx.Save("checks/motion/m"+(frame++).ToString("000")+".png");
                }
            }
            for(int shot=0;shot<3;shot++){
                var r=Checks.HillRunner(world,shot);
                for(int n=0;n<48;n++){
                    if(n==38)r.keys[(int)Keys.W]=false;
                    for(int i=0;i<3;i++)r.Tick(1/120f);
                    scene.Draw(dx,r);
                    dx.Save("checks/motion/m"+(frame++).ToString("000")+".png");
                }
                Console.WriteLine("Hill "+shot+" end "+r.pos.x+","+r.pos.z+" airborne "+!r.grounded);
            }
            Console.WriteLine("Captured "+frame+" direct 3D frames at 40 fps.");
        }
        return 0;
    }
}
}
