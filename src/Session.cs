using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Forge {
static class Catalog {
    public static readonly string[] Titles={"岚川河谷","自由靶场","网格速点","单体甩枪","持续跟枪","微调精度","反应速度","变色反应"};
    public static readonly string[] Labels={"EXTRACTION","FREE RANGE","GRID SHOT","FLICK","TRACKING","PRECISION","REFLEX","COLOR SHIFT"};
    public static readonly string[] Tips={
        "探索 36 个区域，搜集物资带出河谷。\n每局重排营地、补给和两个撤离点。",
        "在坝区自由探索，试用 10 套模拟装备。\n击中任意标靶，观察连击与命中率。",
        "场上始终有 3 个标靶。\n快速清除目标，连续命中获得额外积分。",
        "每次只出现一个标靶。\n在不同方位间切换，尽快命中下一个目标。",
        "按住左键，跟随移动的标靶。\n命中时间越长，获得的积分越多。",
        "命中远处的小型标靶。\n每次失误将扣除 20 分。",
        "标靶会随机闪现并在短时间内消失。\n越快命中，单次获得的积分越高。",
        "画面变成绿色时立即单击。\n提前点击会重置等待时间并扣分。"};
    public static readonly string[] Gear={"M4A1","UZI","霜线 PR-9","汤姆逊","SCAR-H","G17","G18","K416","K437","野牛"};
    public static readonly string[] Style={"突击步枪","冲锋枪","狙击步枪","冲锋枪","突击步枪","手枪","手枪","突击步枪","突击步枪","冲锋枪"};
    public static readonly float[] Delay={.117f,.074f,.58f,.169f,.39f,.18f,.24f,.099f,.73f,.081f};
    public static readonly int[] Mag={32,42,10,56,14,15,12,28,7,36};
    public static readonly int[] Power={2,1,6,3,5,2,3,2,6,1};
    public static readonly int[] Glow={0x8ed4ae,0xe5b16b,0x72afc4,0xe0854c,0xbeb6dd,0x99c4ae,0xd2a869,0x82b8d2,0xcd9971,0xdab575};
    public static readonly float[] Length={.86f,.68f,1.09f,.96f,.83f,.574f,.612f,.91f,1.14f,.753f};
    public static readonly float[] Bounce={.83f,.48f,1.41f,1.17f,1.08f,.67f,.86f,.94f,1.55f,.56f},Restore={17,24,10,13,12,22,19,16,9,21};
    public static bool Single(int i)=>i==2||i==4||i==5||i==6||i==8;

    public static readonly string[] Rets={"十字点","圆点","十字","圆环"};
    public static readonly int[] Tints={0x64ffcf,0xffffff,0xffb34d,0xff576c,0x5fcdff};
    public static readonly int[] Times={30,60,90,120};
}
class Record {
    public string date;
    public int mode,points,shots,hits,combo,seconds,ms;
    public bool win;
    public string Rank=>mode==0?(win?"S":"—"):shots==0?"—":Accuracy>=95?"S":Accuracy>=85?"A":Accuracy>=70?"B":"C";
    public int Accuracy=>shots==0?0:(int)Math.Round(100.0*hits/shots);
    public override string ToString()=>string.Join("|",date,mode,points,shots,hits,combo,seconds,ms,win?1:0);
}
partial class Profile {
    public static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AimForge","Desktop");
    readonly string folder;
    public readonly List<Record> history=new List<Record>();
    public bool failed;
    public int safeLimit=-1;
    public int[] cfg=Defaults();
    public int gear;
    public long vault;
    public static int[] Defaults()=>new[]{30,68,55,1,100,0,0,2,1,0,0};
    public static readonly int[] Min={5,50,20,0,60,0,0,1,0,0,0},Max={100,95,100,3,160,3,4,4,1,1,1},Step={5,1,5,1,10,1,1,1,1,1,1};
    public static readonly string[] Names={"鼠标灵敏度","垂直视野","瞄准灵敏度","训练时长","标靶大小","准星样式","准星颜色","准星大小","声音反馈","显示帧率","垂直同步"};
    public string Value(int i){
        int k=cfg[i];
        switch(i){case 0:return (k/10f).ToString("0.0");case 1:return k+"°";case 2:case 4:return k+"%";
            case 3:return Catalog.Times[k]+" 秒";case 5:return Catalog.Rets[k];case 6:return new[]{"薄荷绿","白色","橙黄","珊瑚红","天蓝"}[k];
            case 7:return k.ToString();default:return k==1?"开":"关";}
    }
    public Profile(string path){
        folder=path;if(path==null)return;
        try{
            string file=Path.Combine(folder,"setup.txt");
            if(File.Exists(file)){
                var list=File.ReadAllLines(file);
                for(int i=0;i<list.Length && i<cfg.Length;i++)if(int.TryParse(list[i],out int k) && k>=Min[i] && k<=Max[i])cfg[i]=k;
                if(list.Length>cfg.Length && int.TryParse(list[cfg.Length],out int g) && g>=0 && g<Catalog.Gear.Length)gear=g;
                if(list.Length>cfg.Length+1&&int.TryParse(list[cfg.Length+1],out int threshold)&&threshold>=-1&&threshold<=99999)safeLimit=threshold;
                if(list.Length>cfg.Length+3){int.TryParse(list[cfg.Length+2],out lastLanding);int.TryParse(list[cfg.Length+3],out lastSites);}
            }
            file=Path.Combine(folder,"vault.txt");
            if(File.Exists(file) && long.TryParse(File.ReadAllText(file),out long balance) && balance>=0)vault=balance;
            ReadDepot();
            file=Path.Combine(folder,"history.txt");
            if(File.Exists(file))foreach(string line in File.ReadAllLines(file)){
                var p=line.Split('|');if(p.Length!=9)continue;
                int[] v=new int[8];bool ok=true;
                for(int i=0;i<8;i++)if(!int.TryParse(p[i+1],out v[i])||v[i]<0)ok=false;
                if(!ok || v[0]>7 || v[3]>v[2] || p[0].Length>19)continue;
                history.Add(new Record{date=p[0],mode=v[0],points=v[1],shots=v[2],hits=v[3],combo=v[4],seconds=v[5],ms=v[6],win=v[7]!=0});
                if(history.Count>=200)break;
            }
        }catch{failed=true;}
    }
    public void Save(){
        if(folder==null)return;
        try{
            Directory.CreateDirectory(folder);
            SaveDepot();
            Atomic("setup.txt",string.Join("\n",cfg)+"\n"+gear+"\n"+safeLimit+"\n"+lastLanding+"\n"+lastSites);
            Atomic("vault.txt",vault.ToString());
            Atomic("history.txt",string.Join("\n",history));failed=false;
        }catch{failed=true;}
    }
    void Atomic(string name,string data){
        string dest=Path.Combine(folder,name),tmp=dest+".tmp";
        File.WriteAllText(tmp,data,Encoding.UTF8);
        if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
    }
    public int Best(int m,int duration=0){
        if(duration==0)duration=Catalog.Times[cfg[3]];
        int top=-1;
        foreach(var r in history)if(r.mode==m && (m!=0||r.win) && (m<2||r.seconds==duration))top=Math.Max(top,r.points);
        return top;
    }
}
class Target {
    public V at,origin;
    public float radius,born,phase,alert=0,flash=0;
    public int hp=1,style,partialDamage,attackCount,headWear,bodyWear;
    public int ArmorLevel=>Elite?3:style==2?2:style==1?1:0;
    public int HelmetLevel=>Elite?2:style==2?1:style==1?2:0;
    public int AmmoLevel=>Elite?3:1+style%2;
    public void ApplyImpact(int value,int tier,bool head){
        // Keep fractional damage in fifths across hits, including low-power game items.
        int part=head?HelmetLevel:ArmorLevel;
        if(part>0&&(head?headWear:bodyWear)>=Find.MaxWear(Cargo.Product(head?3:2,part)))part=0;
        partialDamage+=Round.ProtectionCost(value*5,tier,part);
        if(head)headWear+=value*3;else bodyWear+=value*3;
        hp-=partialDamage/5;partialDamage%=5;
    }
    public V goal,home,last;
    public float memory,detour;
    public float facing,stride,check,focus;
    public bool spotted,reachable,replacement;
    public Target opponent;
    public float scanEnemy,exchange,tracer;
    public V tracerEnd;
    public List<Find> carry;
    public int scavenge;
    public float inspectTime,walkTime,peek;
    public bool Elite=>carry!=null;
    public float SearchDuck=>Elite?.57f*reading:0;
    public float HeadDrop=>SearchDuck*.45f;
    public float Warning=>Elite?3.2f:4.6f;
    public string Label=>Elite?"敌对干员":"赤岭巡逻队";
    public GalleryTour tour;
    public SearchRoute searchRoute;
    public float call,reading;
}
struct Spark {public V pos,velocity;public float life;public int tint;}
partial class Round {
    public readonly Profile user;
    public readonly Port port;
    public readonly bool classified;
    public int KeyCost=>classified?2:1;
    public string TierName=>classified?"机密":"普通";
    public readonly int mode;
    public readonly Random rng;
    public readonly List<Target> targets=new List<Target>();
    public readonly List<Spark> sparks=new List<Spark>();

    public readonly bool[] keys=new bool[256];
    public readonly int[] ammo=(int[])Catalog.Mag.Clone();
    public int primary,secondary;
    public int gear,points,shots,hits,combo,peak,reacts,bestMs,ms,totalMs,collected,kills;
    public float yaw,pitch,age,limit,delay,wait,flash,hit,damage,zoom,kick,swap,step,motion,vy,lift,duck,extract,noticeTime,bonusTime,streak;
    public string notice="",bonus="";
    public bool fire,aim,done,win,green,sprint,highScore,captured;
    public V pos=new V(0,1.58f,0);
    public Record result;
    public Action<int> sound;
    public bool Mobile=>mode<2;
    public int Accuracy=>shots==0?0:(int)Math.Round(100.0*hits/shots);
    public float Remaining=>Math.Max(0,limit-age);
    public int Average=>reacts==0?0:totalMs/reacts;
    public readonly float Size;
    public static float Clamp(float k,float lo,float hi)=>Math.Max(lo,Math.Min(hi,k));
    public static float Smooth(float a,float b,float dt)=>a+(b-a)*(1-(float)Math.Exp(-dt));
    public bool third,orbit,grounded=true,autoRun;
    public void ToggleRun(){
        if(!Mobile||done||Panel||MapOpen||ride!=null||Climbing||Busy||fracture)return;
        autoRun=!autoRun;
        Say(autoRun?"自动奔跑    /    B 或 S 停止":"已停止自动奔跑");
    }
    public float feet,walkX,walkZ,runBlend,land,follow=2.85f;
    float heldYaw,heldPitch,shoulder=1;
    float inspect;
    public float BodyYaw=>orbit?heldYaw:yaw;
    public float BodyPitch=>orbit?heldPitch:pitch;
    public bool MapOpen {get;private set;}
    public bool marked;
    public V waypoint;
    public void ToggleMap(){
        if(!Mobile||done)return;
        ReleaseInput();MapOpen=!MapOpen;if(MapOpen)Chart(1,pos);
    }
    public void Orbit(bool on){
        if(!Mobile||on==orbit)return;
        if(on){heldYaw=yaw;heldPitch=pitch;fire=aim=false;zoom=0;}
        else {yaw=heldYaw;pitch=heldPitch;follow=Math.Max(1.22f,follow);}
        orbit=on;
    }
    public Camera View(float ratio){
        var c=new Camera(pos,yaw,pitch,(user.cfg[1]+motion*runBlend*4.3f*(1-zoom))*(1-zoom*(gear==2||gear==8?.59f:.34f))+(Mobile?kick*1.24f:0),ratio);
        if(Mobile && (orbit || third && shoulder>.015f)){
            V shift=(c.right*(orbit?0:.57f)-c.dir*follow+V.Y*(orbit?-.49f+.408f*Clamp((1.28f-follow)*2,0,1):.08f))*(orbit?1:shoulder);
            if(!orbit && inspect>.001f){
                float t=inspect*inspect*(3-2*inspect)*shoulder;
                float room=0;
                foreach(V bay in port.galleries){
                    if(Math.Abs(feet-bay.y)>.32f || Range(pos,bay)>3.3f)continue;
                    room=1;break;
                }
                shift+=(c.right*(.66f-.4f*room)+c.dir*Clamp(follow-1.54f+.29f*room,0,1.34f+.29f*room)+V.Y*(.13f-.122f*room))*t;
            }
            if(orbit && ride!=null){
                float near=Clamp((1.96f-follow)/.7f,0,1);
                shift+=V.Y*((.93f-.408f*Clamp((1.28f-follow)*2,0,1))*near*near*(3-2*near));
            }
            c.eye+=shift.Unit*port.Boom(pos,shift.Unit,shift.Length);
        }
        return c;
    }
    public Round(Profile u,Port arena,int selection,int seed=0){
        user=u;port=arena;mode=selection;classified=mode==0&&u.classified;primary=u.gear;secondary=u.secondary;
        for(int i=0;i<ammo.Length;i++)ammo[i]=Magazine(i);
        gear=Mobile?u.gear:0;Size=u.cfg[4]*.01f;
        procedural=seed==0;
        this.seed=seed==0?Guid.NewGuid().GetHashCode()&int.MaxValue:seed;
        if(this.seed==0)this.seed=1;
        rng=new Random(this.seed);
        third=Mobile;pitch=Mobile?-.164f:0;
        limit=mode==0?Port.RunTime:mode==1?0:Catalog.Times[u.cfg[3]];
        if(mode==0){
            uncovered=!u.Wear(3);
            Dress();port.Arrange(this.seed);EnterBasin();
        }else if(mode==1){
            foreach(var p in new[]{new V(-3,1.62f,8.4f),new V(0,1.65f,10),new V(3.2f,2.1f,8),new V(1.88f,3.1f,16),new V(-1.86f,2.9f,17),new V(-7,2.1f,13),new V(9,2.41f,15),new V(-10,1.8f,22),new V(5,2.48f,30),new V(-3,3.38f,34)})
                targets.Add(new Target{at=p,origin=p,radius=.467f*Size});
        }else if(mode==6||mode==7)ResetWait();
        else for(int i=0;i<(mode==2?3:1);i++)Spawn();
    }

    float RandomF(float a,float b)=>a+(float)rng.NextDouble()*(b-a);
    void Spawn(){
        float radius=(mode==5?.195f:mode==4?.55f:.431f)*Size;
        V p=default;
        for(int i=0;i<60;i++){
            int k=rng.Next(15);
            p=mode==2?new V((k%5-2)*1.92f,.93f+(k/5)*1.53f,9.52f):new V(RandomF(-4.32f,4.32f),RandomF(.94f,4.04f),mode==5?12.5f:9.55f);
            bool ok=true;
            foreach(var other in targets)if((other.at-p).Length<radius*2.1f)ok=false;
            if(ok)break;
        }
        targets.Add(new Target{at=p,origin=p,radius=radius,born=age});
    }
    void ResetWait(){green=false;wait=RandomF(mode==7?1.15f:.44f,mode==7?3.28f:1.51f);}
    void Sound(int id){if(user.cfg[8]==1)sound?.Invoke(id<=1?6+gear*2+id:id);}
    void Say(string text){notice=text;noticeTime=2.1f;}
    public void Look(int x,int y){
        if(mode==7||done||Choosing||Pack||MapOpen)return;
        float factor=user.cfg[0]*.000053f*(1-zoom*(1-user.cfg[2]*.01f));
        yaw=(float)Math.IEEERemainder(yaw+x*factor,2*Math.PI);pitch=Clamp(pitch-y*factor,-1.48f,1.48f);
    }
    public void ReleaseInput(){autoRun=false;Array.Clear(keys,0,keys.Length);fire=aim=false;Orbit(false);}
    public int Magazine(int i)=>Workshop.Stock(i,user.mods[i]);
    public void Equip(int id){
        if(Busy||Climbing||!Mobile||id==gear||id<0||id>=Catalog.Gear.Length||done||Choosing||MapOpen||Pack)return;
        if(mode==0&&id!=primary&&id!=secondary)return;
        gear=id;swap=.12f;delay=0;zoom=0;Sound(4);
    }
    public void Load(){
        if(!Mobile || ammo[gear]>=Magazine(gear))return;
        ammo[gear]=Magazine(gear);Sound(4);
    }
    public static float Range(V a,V b){a.y=b.y;return (a-b).Length;}

    public void Jump(){
        if(!Mobile||done||Busy||Climbing||Choosing||Pack||MapOpen)return;
        if(ride!=null){Unclip(false);return;}
        if((autoRun||Key(Keys.W))&&TryClimb())return;
        if(grounded&&duck<.3f){vy=4.92f;grounded=false;catchWindow=.54f;}
    }
    bool Key(Keys k)=>keys[(int)k&255];
    void Slide(float x,float z,float height){
        float floor=grounded?port.Ground(x,z,feet+.233f):feet;
        if(floor>feet+.235f)return;
        float bottom=Math.Max(feet,floor);
        if(Port.Dry(x,z)&&port.CanStand(x,z,bottom,height) && !GuardBlocking(x,z,bottom)){pos.x=x;pos.z=z;feet=bottom;}
    }
    float runSide;
    bool steering;
    void Move(float dt){
        if(Panel||MapOpen||Busy||fracture||aim||fire||Key(Keys.ControlKey)||Key(Keys.C)||Key(Keys.S))autoRun=false;
        int x=(Key(Keys.D)?1:0)-(Key(Keys.A)?1:0),z=(autoRun||Key(Keys.W)?1:0)-(Key(Keys.S)?1:0);
        if(MapOpen||Panel)x=z=0;
        if(catchWindow>0){
            catchWindow=Math.Max(0,catchWindow-dt);
            if(!grounded&&z>0&&Key(Keys.Space)&&TryClimb())return;
        }
        bool crouch=Key(Keys.ControlKey)||Key(Keys.C);
        float next=Smooth(duck,crouch?1:0,dt*16);
        if(next>=duck || port.CanStand(pos.x,pos.z,feet,1.79f-.52f*next))duck=next;
        sprint=!Busy&&!fracture&&(autoRun||gait==2||Key(Keys.ShiftKey))&&!aim&&!fire&&!crouch&&z>0;
        runBlend=Smooth(runBlend,sprint?1:0,dt*(sprint?9:15));
        float speed=(sprint?6.1f+3.45f*runBlend:gait==0?1.65f:crouch?2.12f:4.46f)*(1-.42f*zoom)*(1+Bonus(2)),height=1.79f-.52f*duck;
        if(fracture)speed*=.64f;if(Busy)speed*=.52f;
        V prev=pos;
        bool wasGrounded=grounded;
        land=Smooth(land,0,dt*11);
        // Only lateral steering during a continuous forward sprint has
        // inertia. Stopping, aiming and camera rotation remain immediate.
        runSide=sprint&&steering?Smooth(runSide,x,dt*37):x;
        steering=sprint;
        if((x|z)!=0){
            V dir=new V(runSide,0,z).Unit;
            V f=new V((float)Math.Sin(BodyYaw),0,(float)Math.Cos(BodyYaw));
            V d=(f*dir.z+V.Cross(V.Y,f)*dir.x)*(speed*dt);
            Slide(pos.x+d.x,pos.z,height);Slide(pos.x,pos.z+d.z,height);
        }
        float oldPhase=step;
        AdvanceStride(prev,dt);
        float floorY=port.Ground(pos.x,pos.z,feet+.001f),roof=port.Ceiling(pos.x,pos.z,feet);
        float previousHeight=feet,previousSpeed=vy;
        vy-=13.8f*dt;if(lineBrake)vy=Math.Max(-14f,vy);feet+=dt*(previousSpeed+vy)*.5f;
        if(feet+height>roof){feet=roof-height;vy=Math.Min(0,vy);}
        if(feet<=floorY || grounded && vy<=0 && feet-floorY<.24f){feet=floorY;vy=0;grounded=true;}
        else grounded=false;
        if(grounded){
            catchWindow=0;
            if(!wasGrounded){
                float impact=(float)Math.Sqrt(previousSpeed*previousSpeed+27.6f*Math.Max(0,previousHeight-floorY));
                OnLanding(lineBrake?Math.Min(14,impact):impact);
            }
            lineBrake=false;
        }
        UpdatePlants(prev,dt,wasGrounded);
        carry.Advance(this,prev,oldPhase,dt,grounded&&!wasGrounded?Math.Max(0,-previousSpeed):0);
        lift=feet-floorY;pos.y=feet+1.58f-.52f*duck+(.007f+.005f*runBlend)*motion*(grounded?1:0)*(1-zoom)*(float)Math.Cos(step*2-.43f);
    }
    void React(float seconds){
        ms=Math.Max(1,(int)Math.Round(seconds*1000));
        if(ms<bestMs || bestMs==0)bestMs=ms;
        totalMs+=ms;reacts++;
    }
    void Award(int n){
        hits++;combo++;peak=Math.Max(peak,combo);
        n+=Math.Min(15,combo-1)*(mode==4?1:3);
        points+=n;hit=.146f;bonus="+"+n;bonusTime=.43f;Sound(1);
    }
    void Miss(int n){combo=0;points=Math.Max(0,points-n);}
    public void Trigger(){
        if(Busy || Climbing || orbit || MapOpen || Pack || Choosing || ride!=null || done || delay>0)return;
        if(mode==7){
            shots++;delay=.14f;
            if(green){
                React(age-streak);Award(Math.Max(25,550-ms));Say(ms+" ms");
            }else{Miss(60);Sound(2);Say("抢先点击   −60");}
            ResetWait();return;
        }
        if(mode==6 && targets.Count==0){shots++;Miss(25);Say("等待标靶出现");delay=.21f;Sound(2);return;}
        if(Mobile && ammo[gear]==0)Load();
        int tier=mode==0?user.CurrentAmmo:1;
        if(tier>1)user.supply[tier-1]--;
        shots++;if(Mobile)ammo[gear]--;
        delay=Mobile?Catalog.Delay[gear]:mode==4?.065f:.069f;
        kick=Mobile?Catalog.Bounce[gear]*(1-Bonus(1)):.44f;flash=gear==4?.108f:.065f;
        Camera c=View(1);float best=port.Trace(c.eye,c.dir);Target chosen=null;
        foreach(Target a in targets){
            if(a.born>age)continue;
            V p=a.at-c.eye;
            float t=V.Dot(p,c.dir);
            if(t<=.025f)continue;
            V offset=p-c.dir*t;
            if(mode==0){
                t=PatrolHit(a,c);if(t<.01f)continue;
            }else if(offset.Length>a.radius)continue;
            if(t<best){chosen=a;best=t;}
        }
        V impact=c.eye+c.dir*best;
        if((c.eye-pos).Length>.01f){
            V delta=impact-pos;float clear=port.Trace(pos,delta.Unit,delta.Length);
            if(clear<delta.Length-.022f){chosen=null;impact=pos+delta.Unit*clear;}
        }
        if((impact-pos).Length<170)Burst(impact,chosen==null?0xffc579:Catalog.Glow[gear],chosen==null?4:9);
        if(chosen==null){Miss(mode==5?20:mode==4?0:5);Sound(0);}
        else{
            chosen.flash=.093f;
            if(mode==0){
                chosen.ApplyImpact(Catalog.Power[gear],tier,impact.y>chosen.at.y+.443f-chosen.HeadDrop);
                Award(chosen.hp<=0?160:30);
                if(chosen.hp<=0){
                    kills++;targets.Remove(chosen);
                    LostPatrol(chosen);

                    Say(chosen.Elite?"敌对干员   /   可搜索干员背包":"赤岭巡逻队   /   可搜索巡逻包");
                }else {chosen.spotted=true;chosen.check=.35f;}
            }else if(mode==4){Award(12);}
            else{
                React(age-chosen.born);Award(mode==6?Math.Max(30,310-ms/4):100);
                if(mode==1)chosen.born=age+.76f;
                else {targets.Remove(chosen);if(mode==6)ResetWait();else Spawn();}
            }
        }
        if(Mobile && ammo[gear]==0)Load();
    }
    void Burst(V p,int c,int n){
        if(sparks.Count>150)return;
        for(int i=0;i<n;i++)sparks.Add(new Spark{pos=p,velocity=new V(RandomF(-2,2),RandomF(-1,2.5f),RandomF(-2,2)),life=RandomF(.12f,.34f),tint=c});
    }
    public void Tick(float dt){
        if(done)return;
        age+=dt;
        if(mode==0){TickCare(dt);if(done)return;foreach(var room in port.suites)room.Animate(dt);}
        if(limit>0 && age>=limit){Finish(mode!=0);return;}
        delay=Math.Max(0,delay-dt);hit-=dt;flash-=dt;noticeTime-=dt;bonusTime-=dt;damage-=dt;
        kick*= (float)Math.Exp(-dt*Catalog.Restore[gear]);swap=Math.Max(0,swap-dt);
        zoom=Smooth(zoom,aim && !orbit && swap<=0?1:0,dt*16*(1+Bonus(0)));
        if(impactTime>0&&(impactTime-=dt)<=0&&mode==1)health=100;
        if(Mobile){
            shoulder=Smooth(shoulder,aim && !orbit?0:1,dt*23);
            if(ride!=null)Travel(dt);else if(Climbing)AdvanceClimb(dt);else Move(dt);
            if(done)return;
        }
        for(int i=sparks.Count-1;i>=0;i--){
            Spark a=sparks[i];a.pos+=a.velocity*dt;a.velocity.y-=6*dt;a.life-=dt;
            if(a.life<0)sparks.RemoveAt(i);else sparks[i]=a;
        }
        foreach(var a in targets){
            a.flash-=dt;
            if(mode==0){
                a.tracer-=dt;if(a.hp>0)UpdatePatrol(a,dt);if(done)return;
            }else if(mode==4)a.at=new V(4.25f*(float)Math.Sin(age*1.34),2.2f+1.05f*(float)Math.Sin(age*2.07),9.64f);
        }
        if(mode==0){
            ResolveDuties();TickRaid(dt);if(done)return;
            float target=0;
            if(Choosing && third && !orbit && !aim){
                V toward=loot[opened].at+V.Y*.72f-pos;
                target=Clamp((V.Dot(toward.Unit,new V((float)Math.Sin(yaw),0,(float)Math.Cos(yaw)))-.45f)*3,0,1);
            }
            inspect=Smooth(inspect,target,dt*6);
        }
        if(mode==6||mode==7){
            if(mode==6 && targets.Count>0 && age-targets[0].born>1.34f){
                targets.Clear();shots++;Miss(15);ResetWait();
            }
            if(targets.Count==0 && !green && (wait-=dt)<=0){
                if(mode==6)Spawn();else {green=true;streak=age;}
            }
        }
        if(fire && (mode==4 || (Mobile && !Catalog.Single(gear))))Trigger();
    }
    public void Finish(bool success){
        if(done)return;
        done=true;win=success;ReleaseInput();CloseCase();
        result=new Record{date=DateTime.Now.ToString("yyyy-MM-dd HH:mm"),mode=mode,points=points,shots=shots,hits=hits,combo=peak,
            seconds=Mobile?(int)age:(int)limit,ms=Average,win=win};
        highScore=(mode!=0||win)&&points>user.Best(mode,(int)limit)&&points>0;
        if(mode==0){packOpen=false;user.Receive(this);}
        user.tokens+=1000;
        user.history.Insert(0,result);if(user.history.Count>200)user.history.RemoveAt(200);
        user.Save();Sound(win?5:2);
    }
}
}
