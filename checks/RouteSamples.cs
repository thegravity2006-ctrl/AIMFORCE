using System;
using System.Collections.Generic;
namespace Forge{
partial class Port {
    public void VerifyRay(V p,V dir,float padding){
        float d=360;
        V pad=new V(padding,padding,padding);
        foreach(var block in walls){
            var box=block;
            box.high+=pad;box.low-=pad;d=box.Intersect(p,dir,d);
        }
        float indexed=Obstruction(p,dir,360,padding);
        if(Math.Abs(indexed-d)>.0006f)throw new Exception("ray "+d+" vs "+indexed);
    }
}
partial class Round {
    public bool OpenArea(V at,float radius)=>ClearCircle(at,radius);
}
static class RouteSamples{
    static int Main(){
        try{
            var p=new Port(true);var u=new Profile(null);
            var rng=new Random(2913);
            int north=0,south=0,tally=0,rays=0,wide=0,min=500,max=0,peak=0;
            float summit=0,lowestPeak=100,grade=0,clearance=200,mean=0;
            int highCount=0;
            var used=new HashSet<int>();
            for(int i=0;i<24;i++){
                int seed=rng.Next(1,100000000);
                var r=new Round(u,p,0,seed);
                Checks.CheckWindowBays(p);Checks.CheckGuides(p);
                peak=Math.Max(p.map.count,peak);
                float local=0;
                for(int z=-484;z<=-24;z+=4)for(int x=-336;x<=336;x+=4){
                    float y=p.Terrain(x,z);
                    float dx=p.Terrain(x+4,z)-y,dz=p.Terrain(x,z+4)-y;
                    grade=Math.Max(grade,(float)Math.Sqrt(dx*dx+dz*dz)*.25f);
                    dx=p.Terrain(x-4,z)-y;dz=p.Terrain(x,z-4)-y;
                    grade=Math.Max(grade,(float)Math.Sqrt(dx*dx+dz*dz)*.25f);
                    local=Math.Max(local,y);if(y>4)highCount++;
                }
                mean+=local/24;lowestPeak=Math.Min(lowestPeak,local);summit=Math.Max(summit,local);
                foreach(var route in p.routes){
                    for(int k=1;k<500;k++){
                        var q=route.Foot(k*.002f);
                        if(q.z>=-20)continue;
                        clearance=Math.Min(clearance,q.y-p.Terrain(q.x,q.z));
                    }
                }
                int fills=0;
                foreach(var b in p.blocks)fills+=b.supplies.Count;
                min=Math.Min(min,fills);max=Math.Max(max,fills);
                for(int j=0;j<100;j++){
                    r.siteMask=0;
                    r.PickSites();used.Add(r.landing);
                    if(!r.OpenArea(r.insertion,.64f)||p.Blocked(r.pos))throw new Exception("spawn "+seed+" "+r.landing);
                    bool half=r.insertion.z>=-146;
                    if(half)north++;else south++;
                    if(Round.Range(r.exits[0],r.exits[1])<239.99f)throw new Exception("adjacent exits");
                    foreach(V a in r.exits){
                        if((a.z>=-146)==half||Round.Range(a,r.pos)<192.99f||p.Blocked(a+V.Y*1.58f))throw new Exception("same half, exit obstructed or too near "+seed+" "+r.landing+" "+a.x+","+a.y+","+a.z);
                        if(r.OpenArea(a,2.48f))wide++;
                        tally++;
                    }
                }
                for(int j=0;j<12;j++){
                    var b=p.blocks[rng.Next(36)];
                    V start=b.P(rng.Next(-17,18),rng.Next(1,16),rng.Next(-17,18));
                    V dir=j==0?V.X:j==1?V.Z:j==2?V.Y:new V(rng.Next(-18,19),rng.Next(-5,6),rng.Next(-18,19)).Unit;
                    p.VerifyRay(start,dir,0);p.VerifyRay(start,dir,.14f);rays+=2;
                }
                Console.WriteLine("case "+i+" done "+seed+" checks "+tally+" / "+wide);
            }
            if(lowestPeak<8.5f||grade>.881f||clearance<6.25f)throw new Exception("relief and cable clearance");
            Console.WriteLine("Relief. mean peak "+mean+", min "+lowestPeak+", max "+summit+", over 4m "+highCount+", max grade "+grade+", cable min "+clearance);
            Console.WriteLine("PASS. spawns "+(north+south)+", north "+north+", south "+south+", distinct camps "+used.Count+", exits "+tally+", wide "+wide+", rays "+rays+", added cases "+min+"-"+max+", peak "+peak);
            return 0;
        }catch(Exception ex){Console.WriteLine(ex);return 1;}
    }
}
}
