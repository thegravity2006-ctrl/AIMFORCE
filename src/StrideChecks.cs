using System;
using System.Windows.Forms;
namespace Forge {
static partial class Checks {
    static void CheckStride(Port port){
        var body=new Mesh();
        for(int style=0;style<3;style++){
            var runner=new Round(new Profile(null),port,1,33);
            runner.gait=style;runner.keys[(int)Keys.W]=true;
            Step(runner,1.18f);
            V a=default,b=default;
            bool left=false,right=false;
            int contacts=0,airborne=0;
            float skid=0;
            for(int frame=0;frame<84;frame++){
                runner.Tick(.01f);
                body.count=0;Avatar.Draw(body,runner);
                var l=FootCycle.Sample(runner.step,-1,runner.cycleLength,runner.runBlend,0);
                var r=FootCycle.Sample(runner.step,1,runner.cycleLength,runner.runBlend,0);
                if(left&&l.support){skid=Math.Max(skid,(body.leftFoot-a).Length);contacts++;}
                if(right&&r.support){skid=Math.Max(skid,(body.rightFoot-b).Length);contacts++;}
                if(!l.support&&!r.support)airborne++;
                a=body.leftFoot;b=body.rightFoot;left=l.support;right=r.support;
                Assert(a.y>-.01f && b.y>-.01f && Math.Max(a.y,b.y)<.75f,"stride clearance");
            }
            Assert(contacts>=12&&skid<.0015f,"support foot slip "+style+" n "+contacts+" max "+skid);
            if(style==2)Assert(airborne>8,"running flight");
            runner.ReleaseInput();Step(runner,.45f);
            Assert(runner.motion<.001f&&runner.runBlend<.003f,"foot recovery after stop");
        }
    }
    static V Summit(Port p){
        V peak=default;
        for(int x=-318;x<=318;x+=2)for(int z=-464;z<=-36;z+=2){
            float y=p.Terrain(x,z);
            if(y>peak.y&&p.CanStand(x,z,y,1.79f))peak=new V(x,y,z);
        }
        return peak;
    }
    static void CheckRidges(Port p){
        var peak=Summit(p);
        Assert(peak.y>=8.5f,"height range "+peak.y);
        foreach(var line in p.routes)for(int i=0;i<=256;i++){
            V foot=line.Foot(i/256f);
            if(foot.z< -20)Assert(foot.y-p.Terrain(foot.x,foot.z)>6.25f,"cable too close to hill");
        }
        float grade=0;
        for(int x=-336;x<=336;x+=4)for(int z=-484;z<=-24;z+=4){
            float y=p.Terrain(x,z);
            for(int s=-4;s<=4;s+=8){
                float a=p.Terrain(x+s,z)-y,b=p.Terrain(x,z+s)-y;
                grade=Math.Max(grade,(float)Math.Sqrt(a*a+b*b)*.25f);
            }
        }
        Assert(grade<.881f,"terrain slope cap");
    }
}
}
