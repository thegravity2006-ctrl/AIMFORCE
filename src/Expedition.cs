using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Forge {
sealed class Find {
    public readonly V at;
    public int type;
    public bool operatorBag,safe,discard,fromHome;
    public int zone=-1,cell=-1,condition;
    public bool Wearable=>item>=52&&item!=56;
    public int Maximum=>MaxWear(item);
    public static int MaxWear(int k)=>k<52||k==56||Cargo.Slot(k)<2?0:((Cargo.Slot(k)==3?25:40)+Cargo.Tier(k)*20);
    public int door=-1;
    public int item,value,rank;
    public List<Find> contents;
    public bool searched,scanStarted;
    public float revealLeft=0,revealTime;
    double remaining;
    public bool Hidden=>revealLeft>0;
    public void ScanFor(float dt){
        remaining-=dt;
        revealLeft=remaining<=.000001?0:(float)remaining;
    }
    public void BeginScan(float speed){
        if(scanStarted)return;
        scanStarted=true;
        remaining=revealLeft=revealTime=Round.ItemSeconds(value,speed);
    }
    public void Preview(Find f){item=f.item;value=f.value;rank=f.rank;}
    public bool empty;
    public float openTime,examinedUntil;
    public string name=>Round.Items[item];
    public static readonly string[] Sources={"补给箱","设备箱","工具箱","巡逻兵遗留箱","医用冷藏箱","数据机柜","保险箱","档案柜","露天物资"};
    public int Slots=>type==8?1:operatorBag?14:type==3?12:type==6||type==5?10:8;
    public string source=>operatorBag?"干员战利品箱":Sources[type];
    public Find(V at,int type,int item,int rank,int value){this.at=at;this.type=type;this.item=item;condition=MaxWear(item);this.value=value;this.rank=rank;}
}
partial class Round {
    public static readonly string[] Items={
        "纱布包","光缆","电池组","铜线圈","植物样本","矿石标本",
        "手术包 Ⅰ","密封轴承","频谱模块","电容阵列","育种试剂","测绘仪",
        "光学镜片","钛合金","通信主板","储能芯片","稀有菌株","水晶簇",
        "手术包 Ⅱ","沉船银币","加密终端","超导核心","琥珀标本","鎏金罗盘",
        "止血贴","旧报纸","铝制水壶","医用喷雾","技术手册","相机胶卷",
        "冷链试剂","水坝蓝图","光刻晶片","古董怀表","签章密函","金质纪念币",
        "蓝港卡","金岭卡","紫杉卡",Catalog.Gear[0],Catalog.Gear[1],Catalog.Gear[2],Catalog.Gear[3],Catalog.Gear[4],Catalog.Gear[5],Catalog.Gear[6],Catalog.Gear[7],Catalog.Gear[8],Catalog.Gear[9],
        "Ⅰ 级弹药","Ⅱ 级弹药","Ⅲ 级弹药","背包 Ⅰ","胸挂 Ⅰ","护甲 Ⅰ","头盔 Ⅰ","便携药包","背包 Ⅱ","胸挂 Ⅱ","护甲 Ⅱ","头盔 Ⅱ","背包 Ⅲ","胸挂 Ⅲ","护甲 Ⅲ","头盔 Ⅲ"};
    public static int Grade(int id)=>id<24?id/6:id<36?(id-24)/3:id<39?3:id<49?2:id<52?id-49:id==56?1:Cargo.Tier(id);
    public static readonly int[] Grades={0xb5cecf,0x54d4ed,0xcb91ff,0xffbd46};
    public readonly List<Find> loot=new List<Find>(),bag=new List<Find>();
    public readonly V[] exits=new V[2];
    public readonly int seed;
    public int Weather=>(seed-1)&3;
    static readonly string[] Skies={"晴空","暮色","薄雾","阵雨"};
    public string SkyName=>Skies[Weather];

    public readonly int[] featured=new int[3];
    public int value,secured;
    public bool masked,uncovered;
    public bool Pack=>mode==0&&packOpen;
    public const float SearchTime=1.25f; // mechanical cycle of the container lid only
    public static float ItemSeconds(int price,float speed=1){
        float ratio=Clamp((price-57)/4933f,0,1);
        return Clamp((.05f+4.95f*ratio)/Math.Max(1,speed),.05f,5);
    }
    public Lineway ride;
    public bool reverse;
    public float railTime,railDuration;
    public V RideStart=>reverse?ride.b:ride.a;
    public V RideEnd=>reverse?ride.a:ride.b;
    public const float LiftTime=.92f;
    public V DropOff;
    public int NearestRoute(out bool back){
        int found=-1;back=false;float d=2.55f;
        if(!Mobile || ride!=null)return -1;
        for(int i=0;i<port.routes.Count;i++){
            Lineway link=port.routes[i];
            for(int k=0;k<2;k++){
                V p=k==1?link.b:link.a;
                float kdist=Range(pos,p);
                if(kdist<d && Math.Abs(feet-p.y)<.65f){found=i;d=kdist;back=k==1;}
            }
        }
        return found;
    }
    bool Board(){
        int i=NearestRoute(out bool back);
        if(i<0||!grounded)return false;
        autoRun=false;reverse=back;ride=port.routes[i];railTime=0;railDuration=2*LiftTime+AccelTime+ride.length/36f;
        DropOff=new V(pos.x,feet,pos.z);
        vy=0;fire=aim=false;grounded=false;
        motion=land=duck=runBlend=0;lift=.1f;carry=default;
        ThirdRide=third;third=true;shoulder=1;
        yaw=CableYaw;pitch=-.14f;
        Sound(3);return true;
    }
    bool ThirdRide;
    void Unclip(bool end){
        V at=end?RideEnd:pos-V.Y*1.58f;
        float floor=port.Ground(at.x,at.z,at.y+.005f);
        if(!end && (!port.CanStand(at.x,at.z,floor,1.8f)||port.Ceiling(at.x,at.z,floor)<at.y+1.8f||
           (Math.Abs(at.x)<11 && at.z>22 && at.z<154 && !Port.Bridge(at.z)))){
            Say("下方无法降落，请稍后再试");return;
        }
        lineBrake=!end;ride=null;third=ThirdRide;vy=0;feet=at.y;pos=at+V.Y*1.58f;
        grounded=end;lift=end?0:feet-floor;
        Sound(4);
    }
    void Travel(float dt){
        railTime+=dt;
        if(railTime>=railDuration){Unclip(true);return;}
        V foot=ride.Foot(CablePosition);
        float blend=Clamp(Math.Min(railTime,railDuration-railTime)/LiftTime,0,1);
        blend=blend*blend*(3-2*blend);
        V anchor=railTime<LiftTime?DropOff:RideEnd;
        foot=anchor+(foot-anchor)*blend;
        pos=foot+V.Y*1.58f;feet=foot.y;lift=blend;
    }
    Find Roll(V at,int type,int kind,bool bonus){
        int roll=rng.Next(100)+(bonus?16:0);
        int rank=roll<46?0:roll<76?1:roll<94?2:3;
        int item=rank*6+(rng.Next(3)==0?rng.Next(6):kind%6);
        rng.Next(3,24); // Preserve layout generation for old seeds.
        int cost=Profile.Price[item];
        return new Find(at,type,item,rank,cost);
    }
    public int GuardCount;
    void EnterBasin(){
        int start=PickSites();
        var camp=port.camps[start];

        var roll=new Random(seed^0x541874);
        for(int k=0;k<featured.Length;k++)featured[k]=k*12+roll.Next(12);
        var shifts=new Target[port.galleries.Count];
        for(int region=0;region<port.camps.Count;region++){
            Camp h=port.camps[region];
            for(int i=0;i<h.sites.Count;i++){
                var f=Roll(h.sites[i],rng.Next(3),h.kind,i==0&&rng.Next(4)==0);
                if(i==0 && Array.IndexOf(featured,region)>=0 && f.rank<2){
                    int grade=roll.Next(2,4);
                    roll.Next(32,298);int special=grade*6+h.kind;
                    f=new Find(f.at,f.type,special,grade,Profile.Price[special]);
                }
                loot.Add(f);
            }
            int count=h==camp?1:rng.Next(1,4);
            int first=targets.Count;
            for(int i=0;i<count;i++)Patrol(h,i,h==camp);
            if(h==camp)EntrancePatrol(first);
            if(region<shifts.Length && targets.Count>first)shifts[region]=targets[targets.Count-1];
        }
        // Append the raised caches after rolling the original sites and patrols.
        foreach(V p in port.galleries){
            int kind=port.ClosestCamp(p).kind;
            loot.Add(Roll(p,rng.Next(3),kind,true));
        }
        var kinds=new Random(seed^0x72b5);
        for(int i=0;i<loot.Count;i++){
            var c=loot[i];
            if(i>=16&&i<100&&(i-16)%3==1){
                int k=port.camps[8+(i-16)/3].kind;
                c.type=k==0?4:k==2?5:k==3?6:k==5?7:4+kinds.Next(4);
            }else if(kinds.Next(100)<26)c.type=4+kinds.Next(4);
            Prepare(c,i);
        }
        // Append the new sites after the legacy layout to preserve all saved route indices.
        var wingRoll=new Random(seed^0x528f14);
        foreach(var wing in port.blocks)foreach(V spot in wing.supplies){
            int type=wing.theme==0?4:wing.theme==1?0:wing.theme==2?5:wing.theme==3?2:wing.theme==4?7:1;
            if(wingRoll.Next(100)<(classified?27:11))type=6;
            int k=Pool(type,wingRoll.Next(1,4),wingRoll);
            var supply=NewItem(spot,type,k);Prepare(supply,loot.Count);loot.Add(supply);
        }
        Scatter();MarkImportant();
        AssignDuties(shifts);
        patrolRoll=new Random(seed^0x539a);
        Reinforce(start);PostWatch();DeploySearchers();
        GuardCount=targets.Count;
        Say(TierName+"  ·  "+SkyName+"   /   金色菱形为重点物资   ·   按 M 查看");
    }
    void Patrol(Camp camp,int index,bool first){
        for(int j=0;j<25;j++){
            float dx=RandomF(-13,13),dz=RandomF(-12,12);
            if(first){dz=RandomF(8.7f,11.8f);dx=RandomF(-6,6);}
            V a=camp.at+new V(dx,0,dz);
            if(!Clear(a,null)||Range(a,pos)<18)continue;
            V dir=rng.Next(2)==0?V.X:V.Z;
            if(rng.Next(2)==0)dir=dir*-1;
            V b=a;
            for(int k=0;k<24;k++){
                V q=b+dir*.4f;if(!Clear(q,null)||Range(q,pos)<17)break;b=q;
            }
            if((a-b).Length<2.3f)continue;
            targets.Add(new Target{at=a+V.Y*1.01f,origin=a,goal=b,home=b,hp=6,style=rng.Next(3),phase=RandomF(0,6),
                facing=(float)Math.Atan2(dir.x,dir.z),radius=.34f});return;
        }
    }
    bool Clear(V foot,Target ignore){
        if(!port.CanStand(foot.x,foot.z,foot.y,1.8f))return false;
        if(Math.Abs(foot.x)<11 && foot.z>22 && foot.z<154 && !Port.Bridge(foot.z))return false;
        if(Math.Abs(port.Ground(foot.x,foot.z,foot.y+.03f)-foot.y)>.08f)return false;
        foreach(var other in targets)if(other!=ignore && Math.Abs(other.at.y-1.01f-foot.y)<1.55f && Range(other.at,foot)<.77f)return false;
        return true;
    }
    bool GuardBlocking(float x,float z,float floor){
        if(mode!=0)return false;
        foreach(var a in targets){
            float dx=x-a.at.x,dz=z-a.at.z;
            if(dx*dx+dz*dz<.39f && Math.Abs(floor+1-a.at.y)<1.52f)return true;
        }
        return false;
    }
    // Pick a walkable cross-route in the opening camera's field of view.
    void EntrancePatrol(int index){
        float side=(seed&1)==0?1:-1;
        for(int i=0;i<24;i++){
            V p=pos+new V((i%2==0?side:-side)*(3.5f+(i/8)*.76f),-1.58f,14-i%8);
            if(!Clear(p,null))continue;
            V ray=p+V.Y*1.35f-pos;
            if(port.Trace(pos,ray.Unit,ray.Length)<ray.Length-.02f)continue;
            V end=p,dir=V.X*(p.x<pos.x?1:-1);
            for(int k=0;k<23;k++){
                V next=end+dir*.38f;
                if(!Clear(next,null))break;
                end=next;
            }
            if(Range(p,end)<2.2f)continue;
            if(index>=targets.Count)targets.Add(new Target{hp=6,radius=.34f,style=seed%3});
            var a=targets[index];
            a.at=p+V.Y*1.01f;a.origin=p;a.home=a.goal=end;a.facing=dir.x*1.57f;
            return;
        }
    }
    void UpdatePatrol(Target a,float dt){
        V foot=a.at-V.Y*1.01f;
        V delta=pos-a.at;float d=delta.Length;
        if(d>148&&!a.Elite&&a.opponent==null){a.spotted=false;a.memory=a.alert=0;return;}
        a.memory=Math.Max(0,a.memory-dt);
        if((a.check-=dt)<=0){
            a.check=.126f+a.style*.019f;
            float sight=(Weather==2?24:33)+(a.Elite?6:0);
            float front=(float)(Math.Sin(a.facing)*delta.x+Math.Cos(a.facing)*delta.z);
            bool moving=motion>.24f;
            bool heard=d<(flash>0||fire?37:moving?(sprint?26:Quiet?3:12):0);
            V eye=delta-V.Y*(.36f-a.HeadDrop);
            bool track=ride==null && d<sight && (d<5 || front>-.16f*d || a.memory>0 || heard);
            a.spotted=track&&port.Trace(a.at+V.Y*(.36f-a.HeadDrop),eye.Unit,eye.Length+.15f)>=eye.Length-.01f;
            if(a.spotted||heard&&ride==null){
                if(a.spotted&&a.memory<=0){
                    foreach(var b in targets)if(b!=a&&a.Elite==b.Elite&&b.memory<=0&&Range(a.at,b.at)<18){
                        b.memory=3.5f;b.last=pos;
                    }
                }
                a.last=pos;a.memory=a.spotted?5.4f:2.6f;
            }
        }
        a.focus=Smooth(a.focus,a.spotted?1:0,dt*(a.spotted?11:4));
        a.alert=a.spotted&&age>4&&ride==null?a.alert+dt:Math.Max(0,a.alert-2*dt);
        if(a.alert>=a.Warning){
            a.alert=0;
            // Perception is staggered; never apply damage based on a stale sighting.
            V from=a.at+V.Y*(.36f-a.HeadDrop),ray=pos-from;
            if(!a.spotted||ride!=null||port.Trace(from,ray.Unit,ray.Length+.15f)<ray.Length-.01f){
                a.spotted=false;a.check=0;
            }else{
                a.tracer=.061f;a.tracerEnd=pos;
                Wound(a.Elite?22:12+a.style*2,a.AmmoLevel,(a.attackCount++ + a.style)%4==2);if(done)return;
            }
        }
        if(Duel(a,foot,dt))return;
        if(a.searchRoute!=null){SearchStep(a,dt);return;}
        if(a.tour!=null){TourStep(a,dt);return;}
        a.call=Smooth(a.call,a.spotted && a.alert>.32f && a.alert<1.34f?1:0,dt*8);
        bool follow=a.memory>0 && Range(foot,a.origin)<32;
        V dest=follow?a.last:a.goal;
        bool gathering=false;
        if(a.Elite){
            a.reading=Smooth(a.reading,0,dt*3);
            if(!follow)gathering=Browse(a,foot,dt,out dest);
            if(!follow&&!gathering)dest=a.origin;
        }
        V dir=dest-foot;dir.y=0;
        if(!follow && !a.Elite && dir.Length<.35f){a.goal=Range(a.goal,a.home)<.1f?a.origin:a.home;dir=a.goal-foot;}
        float dist=dir.Length;
        if(dist<.05f){a.memory=0;a.stride=0;return;}
        dir=dir.Unit;
        Turn(a,dir,dt);
        float walk=(a.Elite?(follow?3.38f:2.18f):follow?2.78f:1.37f)*dt;
        bool moved=false;
        bool circle=follow&&a.spotted&&dist<=5.2f+a.style&&Math.Sin(age*1.8f+a.phase*.12f)>-.16;
        if(circle)dir=V.Cross(dir,V.Y)*(Math.Sin(age*1.21f+a.origin.z)>0?1:-1);
        if(circle||!follow || dist>(a.spotted?5.2f+a.style:1.2f)){
            a.detour=Math.Max(0,a.detour-dt);
            V across=V.Cross(dir,V.Y)*(a.style==1?1:-1);
            for(int j=0;j<3;j++){
                int option=a.detour>0?(j+1)%3:j;
                V stepDir=option==0?dir:option==1?across:across*-1;
                V next=foot+stepDir*walk;
                if(Range(next,pos)<.76f||!Clear(next,a))continue;
                if(option==1&&a.detour==0)a.detour=.43f;
                a.at=next+V.Y*1.01f;a.phase=(a.phase+walk*4)%6.2831853f;moved=true;break;
            }
            if(!moved&&!follow)a.goal=Range(a.goal,a.home)<.1f?a.origin:a.home;
        }
        a.stride=Smooth(a.stride,moved?1:0,dt*12);
    }
    public int Nearest(){
        int i=-1;float dist=float.MaxValue;
        for(int j=0;j<loot.Count;j++)if(!loot[j].empty){
            if(loot[j].door>=0&&!port.suites[loot[j].door].open)continue;
            V at=loot[j].at;
            float flat=Range(pos,at);
            float dy=feet-at.y;
            float d=flat*flat+dy*dy;
            // Prefer reachable items even if another crate is closer through a floor or wall.
            if(flat<=2.52f && Math.Abs(dy)<=1.15f && CanCollect(j))d-=16;
            if(d<dist){dist=d;i=j;}
        }
        return i;
    }
    public V Exit=>Range(pos,exits[0])<Range(pos,exits[1])?exits[0]:exits[1];
    public bool CanCollect(int i){
        if(i<0||i>=loot.Count || (loot[i].empty&&!(Pack&&i==opened)) || ride!=null)return false;
        if(loot[i].door>=0&&!port.suites[loot[i].door].open)return false;
        V q=loot[i].at;
        float h=loot[i].type==8?.12f:loot[i].type==3?.42f:.83f;
        V delta=q+V.Y*h-pos;
        if(Math.Abs(feet-q.y)>1.15f || Range(pos,q)>2.52f)return false;
        return port.Trace(pos,delta.Unit,delta.Length)>=delta.Length-.016f;
    }
    public void Interact(bool pickup=true,bool travel=true){
        if(!Mobile||Climbing||MapOpen||orbit||done||Busy)return;
        if(Choosing){if(pickup)Take(selection);return;}
        if(Pack)return;
        if(ride!=null){if(travel)Unclip(false);return;}
        if(travel&&(Board()||mode!=0||Swipe()))return;
        if(!pickup||mode!=0)return;
        int i=Nearest();
        if(!CanCollect(i)){Say("请靠近物资");return;}
        if(loot[i].type==8){
            var f=loot[i];var piece=f.contents[0];
            piece.scanStarted=true;piece.revealLeft=0;
            opened=i;selection=0;
            Take(0);
            if(Choosing){CloseCase();Say(Weapon(piece.item)?"随身空间不足    Tab 可拖入武器栏":"随身空间不足    Tab 可拖入安全箱");}
            else if(!f.searched){f.searched=true;collected++;}
            return;
        }
        Reveal(i);
    }

    void TickRaid(float dt){
        // Only the lid closes. Unfinished item timers resume on the next visit.

        for(int index=0;index<loot.Count;index++){
            Find found=loot[index];
            if(found.empty||index==opened||found.examinedUntil>age){
                if(found.openTime<SearchTime+.3f)found.openTime+=dt;
            }else if(found.openTime>0)found.openTime=Math.Max(0,Math.Min(.74f,found.openTime)-dt*1.58f);
        }
        if(Choosing){
            if(!CanCollect(opened)){CloseCase();Say("已离开搜索范围");}
            else foreach(var f in loot[opened].contents)
                if(f.Hidden)f.ScanFor(dt);
        }
        var e=Exit;
        if(HasCargo && grounded && !Climbing && ride==null && Math.Abs(feet-e.y)<.6f && Range(pos,e)<2.54f){
            extract+=dt;
            if(extract>=2.5f){points+=1000+CargoValue;secured=CargoValue;Finish(true);}
        }else extract=0;
    }
    // Vertical collision volume tracks the animated character's world position.
    static float PatrolHit(Target a,Camera cam){
        V p=cam.eye-a.at,dir=cam.dir;
        float u=dir.x*dir.x+dir.z*dir.z,b=p.x*dir.x+p.z*dir.z,c=p.x*p.x+p.z*p.z-.322f*.322f;
        float det=b*b-u*c;
        if(det<0)return -1;
        float near=0,far=1000,top=.737f-a.HeadDrop;
        if(u>.000001f){float h=(float)Math.Sqrt(det);near=Math.Max(0,(-b-h)/u);far=(-b+h)/u;}
        else if(c>0)return -1;
        if(Math.Abs(dir.y)<.000001f){if(p.y< -1.01f || p.y>top)return -1;}
        else{
            float l=(-1.01f-p.y)/dir.y,h=(top-p.y)/dir.y;
            near=Math.Max(near,Math.Min(l,h));far=Math.Min(far,Math.Max(l,h));
        }
        return near<=far?near:-1;
    }
}
}
