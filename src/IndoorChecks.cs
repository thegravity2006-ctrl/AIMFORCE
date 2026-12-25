using System;
using System.Collections.Generic;

namespace Forge {
static partial class Checks {
    static V StairView(Port p,StairGuide s){
        // Test from a standing player's position on the actual approach.
        var b=s.building;
        for(int i=0;i<10;i++){
            V a=b.P(b.Stair-3.36f+.481f*i,s.start*Pavilion.Rise,-7.416f);
            if(!p.CanStand(a.x,a.z,a.y+.011f,1.79f))continue;
            V eye=a+V.Y*1.623f,d=s.plate-eye;
            if(p.Trace(eye,d.Unit,d.Length)>=d.Length-.186f&&Math.Abs(V.Dot(d.Unit,s.normal))>.38f)return eye;
        }
        throw new InvalidOperationException("Obstructed long flight "+b.index);
    }
    static void CheckRoomEntries(Port p){
        int numbers=0,types=0,arrows=0;
        foreach(var b in p.blocks)for(int level=b.First;level<b.floors;level++){
            for(int side=-1;side<=1;side+=2){
                V front=V.X*b.sign,tag=b.RoomPlate(level,side),route=b.ReturnPlate(level,side);
                if(level==0){
                    V exit=b.ExitPlate(side);
                    float hit=p.Trace(exit-V.Z*(side*.771f),V.Z*side,.89f);
                    Assert(Math.Abs(hit-.692f)<.006f,"clear outside sign "+b.index+" ray "+hit);
                }
                int number=Pavilion.NumberTile(level,side);
                string where=" room "+b.index+"/"+number;
                Assert(number/2==level&&(number%2==0)==(side<0),"room number"+where);
                numbers|=1<<number;
                types|=1<<b.Fitting(level);
                int arrow=b.sign*side;
                arrows|=1<<(arrow>0?1:0);
                Assert(V.Dot(V.Cross(V.Z*(-side),V.Y)*arrow,front)>.99f,"main corridor arrow"+where);
                float tagHit=p.Trace(tag+front*.472f,front*-1,.59f);
                float routeHit=p.Trace(route-V.Z*(side*.472f),V.Z*side,.59f);
                Assert(Math.Abs(tagHit-.429f)<.005f,"door plate collision"+where+" at "+tagHit);
                Assert(Math.Abs(routeHit-.429f)<.005f,"direction plate collision"+where+" at "+routeHit);
                int ambient=p.FloorLight(tag+front*.274f,level,2);
                Assert(ambient>158,"room lighting"+where+" "+ambient);
                V opening=b.Entrance(level,side);
                for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
                    V pt=opening+front*(.419f*x)+V.Z*(.492f*z);
                    Assert(p.CanStand(pt.x,pt.z,pt.y+.012f,1.79f),"doorway clearance"+where+" lane "+x+"/"+z);
                }
            }
        }
        Assert(types==63&&numbers==255&&arrows==3,"door plaque coverage");
    }
    static void CheckHallDesks(Port p){
        // Emphasize the real hulls rather than testing only for decoration indices.
        int kinds=0,sides=0,total=0;
        for(int k=0;k<6;k++){
            Vertex[] kit=DeskKit.For(k);
            Assert(kit.Length>2800 && kit.Length<20000,"desk detail budget "+k+" "+kit.Length);
            foreach(var v in kit){
                V at=v.p;
                Assert(Math.Abs(at.x)<2 && at.y>.208f && at.y<3.61f && Math.Abs(at.z)<.929f && Math.Abs(v.n.Length-1)<.011f,"desk vertex "+k+" "+at.x+" "+at.y+" "+at.z);
            }
        }
        for(int i=8;i<p.camps.Count;i++){
            var site=p.camps[i];
            int layout=Port.HallSide(site.at,p.generation);
            for(int s=-1;s<=1;s+=2){
                int q=s*layout,k=site.kind;
                V P(float u,float y,float v)=>site.at+new V(q*(6.2f+u),y,s*(4.81f+v));
                void Test(float x,float y,float depth,string tag){
                    float t=p.Trace(P(x,y,-1.68f),V.Z*s,2.41f);
                    Assert(Math.Abs(t-1.68f-depth)<.006f,tag+" "+k+" trace "+t);
                }
                Test(0,.539f,-.815f,"counter");
                Test(0,3.568f,-.8385f,"lamp");
                if(k==0)Test(-.51f,1.675f,-.3955f,"queue monitor");
                if(k==1){
                    Test(.964f,2.068f,-.7055f,"scan gate");
                    Test(1.411f,1.506f,-.62f,"belt controls");
                    Test(1.437f,2.623f,.142f,"outbound monitor");
                }
                if(k==2||k==3){
                    Test(1.22f,1.365f,-.634f,"station controls");
                    Test(-.414f,1.546f,-.065f,"meter");
                }
                if(k==4)Test(.149f,1.952f,-.5495f,"irrigation");
                if(k==5){
                    Test(.985f,1.842f,-.556f,"survey instrument");
                    Test(.985f,1.976f,-.7025f,"survey scope");
                    Test(1.266f,1.219f,-.0575f,"sample cabinet");
                }
                for(int j=-3;j<=3;j++){
                    V stand=P(.497f*j,.012f,-1.345f);
                    Assert(p.CanStand(stand.x,stand.z,stand.y,1.79f),"counter approach "+i);
                }
                kinds|=1<<k;sides|=1<<(s+1+(q>0?1:0));total++;
            }
        }
        Assert(kinds==63&&sides==15&&total==56,"desk types and orientation");
    }
    public static void CheckGuides(Port p){
        CheckHallDesks(p);
        CheckBenchLayouts(p);
        CheckRoomEntries(p);
        int expected=0,mask=0;
        foreach(var b in p.blocks){
            for(int floor=b.First;floor<b.floors;floor++){
                for(int side=-1;side<=1;side+=2){
                    V point=Port.Diffuser(b,floor,side);
                    float hit=p.Trace(point-V.Y*.23f,V.Y,.43f);
                    Assert(Math.Abs(hit-.155f)<.003f,"ceiling grille collision "+b.index+" floor "+floor+" range "+hit);
                }
            }
            expected+=2*(b.floors-1-(b.Upper?1:0));
            for(int floor=0;floor<b.floors-1;floor=b.Upper&&floor==0?2:floor+1){
                int destination=b.Upper&&floor==0?2:floor+1;
                int up=0,down=0;
                foreach(var s in p.guides){
                    if(s.building!=b)continue;
                    if(s.start==floor&&s.destination==destination)up++;
                    if(s.start==destination&&s.destination==floor)down++;
                }
                Assert(up==1&&down==1,"matching stair destinations "+b.index+" floor "+floor);
            }
        }
        Assert(p.guides.Count==expected,"rebuilt stair guide index");
        foreach(var s in p.guides){
            if(s.up&&s.destination-s.start>1)StairView(p,s);
            if(s.start>=s.building.First)Assert(Math.Abs(s.foot.z-s.building.at.z-s.building.LandingLight(s.start,s.up?-1:1))<.001f,"lamp aligned with stair pad");
            Assert(s.Strip>=0&&s.Strip<6,"stair strip bounds");
            mask|=1<<s.Strip;
            Assert((s.up?s.Strip+2:s.Strip-2)==s.destination+1,"printed floor agrees with landing");
            Assert(p.CanStand(s.foot.x,s.foot.z,s.foot.y+.011f,1.79f),"clear stair pad "+s.building.index);
            float hit=p.Trace(s.plate+s.normal*.549f,s.normal*-1,.81f);
            Assert(Math.Abs(hit-.495f)<.008f,"stair plaque collision "+s.building.index+" hit "+hit);
            if(s.start>=s.building.First){
                int light=p.FloorLight(s.foot,s.start,s.up?1:2);
                Assert(light>178,"landing light "+s.building.index+" level "+s.start+" lux "+light);
            }
        }
        Assert(mask==63,"all guide signs covered");
    }
    public static void CheckWindowBays(Port p){
        int count=0,types=0;
        foreach(var b in p.blocks)count+=2*(b.floors-b.First);
        Assert(p.windowBays.Count==count,"two work areas on every accessible floor");
        foreach(var bay in p.windowBays){
            int id=bay.code*2+(bay.supply?1:0);
            types|=1<<id;
            string note=" building "+bay.building+" level "+bay.floor+" type "+id;
            Assert(bay.Detail.Length>600&&bay.Detail.Length<10000&&bay.Detail.Length%3==0,"equipment budget"+note);
            Assert(bay.Gear.Length>200&&bay.Gear.Length<10000&&bay.Gear.Length%3==0,"work island detail"+note);
            if(bay.code==0){
                V monitor=bay.island-bay.along*.932f+V.Y*1.401f+bay.face*.476f;
                Assert(Math.Abs(p.Trace(monitor+bay.face*.47f,bay.face*-1,.62f)-.423f)<.016f,"monitor contact"+note);
            }
            if(bay.code==4){
                V light=bay.island+bay.face*.069f;
                Assert(Math.Abs(p.Ground(light.x,light.z,light.y+1.76f)-light.y-1.722f)<.003f,"grow light cover"+note);
            }
            var floor=bay.at+bay.forward*1.039f;
            Assert(p.CanStand(floor.x,floor.z,floor.y+.008f,1.79f),"clear work area"+note);
            Assert(!p.CanStand(bay.at.x,bay.at.z,bay.at.y+.021f,1.79f),"bench blocks movement"+note);
            Assert(Math.Abs(p.Ground(bay.at.x,bay.at.z,bay.at.y+bay.Height+.01f)-bay.at.y-bay.Height)<.006f,"solid work surface"+note);
            float hit=p.Trace(floor+V.Y*.707f,bay.forward*-1,2);
            Assert(Math.Abs(hit-.670f)<.008f,"ray against work surface"+note+" depth "+hit);
            int glow=p.FloorLight(bay.at+bay.forward*.44f,bay.floor,bay.Warm?1:2);
            Assert(glow>216,"light alignment"+note+" level "+glow);
            Assert(p.FloorLight(bay.at,bay.floor,0)>119,"cabinet shadow"+note);
        }
        Assert(types==4095,"all twelve workshop variants "+types);
    }
    static void VerifyIndoorCombat(Port port){
        var r=new Round(new Profile(null),port,0,713);
        var b=port.blocks.Find(wing=>!wing.Upper&&Round.Range(wing.at,r.pos)>111);
        var plan=new SearchRoute(b,r.loot,49);
        var a=plan.Create();
        r.targets.Clear();r.targets.Add(a);
        plan.objective=plan.sites[1];
        int idx=plan.stops[plan.objective].cache;
        var f=r.loot[idx];f.contents.Clear();
        foreach(int k in new[]{5,6,7})f.contents.Add(Round.NewItem(f.at,f.type,k));
        f.Preview(f.contents[0]);
        Array.Clear(r.highlights,0,r.highlights.Length);r.highlights[0]=f;
        r.marked=true;r.waypoint=f.at;
        Assert(r.PinnedCache==f,"specific value marker");
        bool seen=false;
        for(int k=0;k<3000&&plan.gathered==0;k++){
            r.Tick(.025f);
            if(f.openTime>.91f&&a.reading>.51f)seen=true;
        }
        Assert(seen&&plan.gathered==1&&f.contents.Count==2&&a.carry.Count==1,"active search animation and transfer");
        Assert(r.highlights[0]==null&&r.marked&&r.PinnedCache==null,"price no longer qualifies, preserve the manual pin");
        var covered=new Round(new Profile(null),port,0,713);
        covered.age=24;covered.targets.Clear();
        var watcher=plan.Create();
        watcher.at=b.P(0,1.01f,.14f);watcher.spotted=true;watcher.alert=watcher.Warning;watcher.check=.3f;
        covered.targets.Add(watcher);covered.pos=b.P(b.Bypass,1.58f,.14f);
        covered.feet=0;covered.grounded=true;
        covered.Tick(.01f);
        Assert(covered.health==100&&watcher.attackCount==0&&watcher.tracer<=0,"cover invalidates pending hit, health "+covered.health+" attacks "+watcher.attackCount+" timer "+watcher.tracer);
        covered.pos=b.P(0,1.58f,2.76f);
        watcher.spotted=true;watcher.alert=watcher.Warning;watcher.check=.3f;
        covered.Tick(.01f);
        Assert(covered.health<100&&watcher.attackCount==1&&watcher.tracer>0,"confirmed visible contact");
    }
    static void InspectSearchRoutes(Port port){
        VerifyIndoorCombat(port);
        var r=new Round(new Profile(null),port,0,713);
        Assert(r.indoorTeams==5&&r.targets.FindAll(t=>t.searchRoute!=null).Count==5,"normal search teams");
        r.targets.Clear();r.pos=new V(-330,31,147);r.feet=29;
        foreach(var b in port.blocks){
            foreach(var box in b.supplies){
                int floor=Round.MapFloor(box.y-b.at.y)-1;
                Assert(Round.CacheFloor(box)==floor+1,"marker height relative to deck");
                Assert(port.FloorLight(box,floor,3)>220&&port.FloorLight(box,floor,0)>80,"floor AO and room coverage "+b.index);
                Assert(port.FloorLight(b.P(0,0,0),floor,b.theme==0||b.theme==2||b.theme==4?2:1)>139,"corridor light "+b.index);
            }
            Assert(port.FloorLight(b.at,b.floors,3)==0,"no roof spill");
            var plan=new SearchRoute(b,r.loot,100+b.index);
            var a=plan.Create();
            Assert(plan.sites.Count==b.supplies.Count&&plan.sites.Count>=2,"search targets "+b.index);
            var stock=new List<Find>();
            int initial=0;
            foreach(int id in plan.sites){
                var supply=r.loot[plan.stops[id].cache];
                initial+=supply.contents.Count;stock.AddRange(supply.contents);
            }
            r.targets.Clear();r.targets.Add(a);
            var invalid=plan.stops[plan.sites[plan.sites.Count-1]].cache;
            Assert(!r.TakeRivalItem(a,invalid),"no remote collection");
            // A real blocked branch must permit a detour through both green doors.
            int junction=plan.stops.FindIndex(p=>Math.Abs(p.at.z-b.at.z-b.Passage(b.First))<.012f&&Math.Abs(p.at.x-b.at.x)<.012f);
            int far=plan.stops.FindIndex(p=>Math.Abs(p.at.z-b.at.z-3.24f)<.012f&&Math.Abs(p.at.x-b.at.x)<.012f);
            Assert(junction>=0&&far>=0,"corridor graph");
            plan.current=junction;plan.lastRadial=plan.Advance(far);plan.cooldown=9;
            int alternate=plan.Advance(far);
            Assert(alternate!=plan.lastRadial&&Math.Abs(plan.stops[alternate].at.x-b.at.x)>2,"bypass around obstruction");
            plan.current=plan.entrance;plan.cooldown=0;
            bool checkedLock=false,returned=false;
            for(int frame=0;frame<12000;frame++){
                var old=a.at;r.SearchStep(a,.025f);
                float floor=a.at.y-1.01f;
                Assert(Round.Range(a.at,old)<.085f&&Math.Abs(a.at.y-old.y)<.232f,"safe stair spacing "+b.index);
                Assert(port.CanStand(a.at.x,a.at.z,floor,1.79f)&&Math.Abs(port.Ground(a.at.x,a.at.z,floor+.01f)-floor)<.007f,"real foot support "+b.index);
                if(!checkedLock&&a.reading>.5f&&a.scavenge>=0){
                    r.opened=a.scavenge;
                    int before=r.loot[r.opened].contents.Count;
                    Assert(!r.TakeRivalItem(a,r.opened)&&r.loot[r.opened].contents.Count==before,"no concurrent theft");
                    r.opened=-1;checkedLock=true;
                }
                if(plan.gathered==plan.sites.Count&&plan.current==plan.entrance&&plan.next<0){returned=true;break;}
            }
            Assert(checkedLock&&returned&&a.carry.Count==plan.sites.Count,"floor sweep "+b.index+" got "+a.carry.Count+"/"+plan.sites.Count+" nodes "+plan.current+" -> "+plan.next+" at "+a.at.x+","+a.at.y+","+a.at.z);
            int remaining=0;foreach(int node in plan.sites)remaining+=r.loot[plan.stops[node].cache].contents.Count;
            Assert(initial-remaining==a.carry.Count&&a.carry.TrueForAll(t=>stock.Contains(t)),"stock identity");
            var picked=new List<Find>(a.carry);
            r.DropCache(a,a.origin);var bag=r.loot[r.loot.Count-1];
            Assert(bag.operatorBag&&picked.TrueForAll(t=>bag.contents.Contains(t))&&a.carry.Count==0,"recover searcher inventory");
        }
    }
    static void IndoorViews(Port port,Action<Round,string,V,V> shot){
        var r=new Round(new Profile(null),port,0,713);
        r.targets.Clear();r.pos=new V(-330,31,147);r.feet=29;
        var b=port.blocks.Find(k=>!k.Upper&&k.theme==2);
        var plan=new SearchRoute(b,r.loot,714);
        var a=plan.Create();r.targets.Add(a);
        plan.objective=plan.sites[1];
        bool flight=false,hall=false,caseView=false;
        for(int i=0;i<4500&&!caseView;i++){
            r.age+=.025f;r.SearchStep(a,.025f);
            if(a.scavenge>=0&&r.loot[a.scavenge].examinedUntil>r.age)r.loot[a.scavenge].openTime+=.025f;
            float y=a.at.y-1.01f-b.at.y;
            void Photo(string file,V eye,V look){
                V p=r.pos;
                shot(r,file,eye,look);r.pos=p;
            }
            if(!flight&&y>1.45f&&y<2.2f){
                Photo("scoutclimb",b.P(b.Stair-.76f,4.61f,3.85f),a.at+V.Y*.25f);
                flight=true;
            }
            if(!hall&&y>3.3f&&Math.Abs(a.at.x-b.at.x)<.5f){
                Photo("scouthall",b.P(-.69f,4.79f,-.61f),a.at+V.Y*.28f);
                hall=true;
            }
            if(a.reading>.65f&&a.scavenge>=0&&r.loot[a.scavenge].openTime>.96f){
                var point=r.loot[a.scavenge].at;
                var side=Math.Sign(point.z-b.at.z);
                Photo("scoutcase",point+new V(.318f*b.sign,1.436f,2.298f*side),a.at+new V(-.43f*b.sign,.062f,0));
                Photo("scoutscan",point+new V(-.39f*b.sign,1.16f,1.37f*side),a.at+V.Y*.417f);
                caseView=true;
            }
        }
        Assert(flight&&hall&&caseView,"searcher inspection views");
    }
}
}
