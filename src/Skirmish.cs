using System;
using System.Collections.Generic;
namespace Forge {
partial class Round {
    sealed class Relief {
        public V station;
        public float due;
        public int attempts;
    }
    readonly List<Relief> relief=new List<Relief>();
    float nextRelief;
    public int rivalKills,reliefCount;
    Random patrolRoll;
    void LostPatrol(Target a){
        V p=a.at-V.Y*1.01f;
        var stairs=StairPose.Find(this,p,V.X,true);
        if(stairs.mix<=0)stairs=StairPose.Find(this,p,V.Z,true);
        DropCache(a,stairs.mix>0?stairs.Parcel(p):p+V.Y*.02f);
        if(!a.Elite&&!a.replacement&&a.tour==null&&Remaining>135)
            relief.Add(new Relief{station=a.origin,due=age+patrolRoll.Next(60,96)});
        foreach(var other in targets)if(other.opponent==a)other.opponent=null;
    }
    bool VisibleEnemy(Target a,Target b){
        if(b==null||a.Elite==b.Elite||b.hp<=0)return false;
        V from=a.at+V.Y*(.37f-a.HeadDrop),delta=b.at+V.Y*(.21f-b.HeadDrop)-from;
        float d=delta.Length;
        return d>.15f&&d<(Weather==2?19:27)&&port.Trace(from,delta.Unit,d+.25f)>=d-.02f;
    }
    // Rivals interrupt looting for a visible hostile. No hidden hit or player kill credit.
    bool Duel(Target a,V foot,float dt){
        if(age<7.5f||a.spotted||a.tour!=null&&a.tour.block==null){a.opponent=null;return false;}
        if((a.scanEnemy-=dt)<=0){
            a.scanEnemy=.31f+.06f*a.style;
            if(!VisibleEnemy(a,a.opponent))a.opponent=null;
            if(a.Elite&&a.opponent==null&&a.memory<.2f){
                float nearest=27;
                foreach(var b in targets){
                    if(b.Elite||b.tour!=null&&b.tour.block==null||b.hp<=0)continue;
                    V delta=b.at-a.at;float distance=delta.Length;
                    if(distance>=nearest||distance>9&&Math.Sin(a.facing)*delta.x+Math.Cos(a.facing)*delta.z<-.12f*distance)continue;
                    if(VisibleEnemy(a,b)){nearest=distance;a.opponent=b;}
                }
                if(a.opponent!=null){
                    a.exchange=.48f;
                    if(a.opponent.opponent==null){a.opponent.opponent=a;a.opponent.exchange=1.05f;}
                }
            }
        }
        var target=a.opponent;
        if(target==null||target.hp<=0)return false;
        V dir=target.at-a.at;dir.y=0;
        float turn=Turn(a,dir,dt);
        a.focus=Smooth(a.focus,1,dt*15);a.reading=Smooth(a.reading,0,dt*12);a.call=0;
        bool moved=false;
        if(a.tour==null&&a.searchRoute==null&&dir.Length>.1f&&turn<.65f){
            V tangent=V.Cross(dir.Unit,V.Y)*(Math.Sin(age*1.29f+a.origin.x)<0?1:-1);
            V next=foot+tangent*((a.Elite?1.6f:.84f)*dt);
            if(Range(next,pos)>1&&Range(next,a.origin)<36&&Clear(next,a)){
                moved=true;a.at=next+V.Y*1.01f;a.phase=(a.phase+dt*6)%6.2831853f;
            }
        }
        a.stride=Smooth(a.stride,moved?.72f:0,dt*9);
        if((a.exchange-=dt)<=0&&turn<.22f){
            if(!VisibleEnemy(a,target)){a.opponent=null;return false;}
            a.exchange=(a.Elite?.72f:1.39f)+patrolRoll.Next(18)*.01f;
            a.tracer=.061f;a.tracerEnd=target.at+V.Y*(.21f-target.HeadDrop);
            target.flash=.105f;target.ApplyImpact(a.Elite?3:2,a.AmmoLevel,false);
            if(Range(pos,target.at)<42){Burst(a.tracerEnd,0xffc579,3);Sound(2);}
            if(target.hp<=0){
                if(a.Elite)rivalKills++;
                a.opponent=null;
                if(Range(pos,target.at)<34&&!Panel)Say(a.Elite?"附近交火    干员击败了巡逻兵":"附近交火    巡逻队击败了干员");
            }
        }
        return true;
    }
    void ResolveDuties(){
        for(int i=targets.Count-1;i>=0;i--)if(targets[i].hp<=0){
            var a=targets[i];targets.RemoveAt(i);LostPatrol(a);
        }
        if(relief.Count==0||age<nextRelief||Remaining<=75)return;
        nextRelief=age+2.4f;
        for(int j=0;j<relief.Count;j++){
            var shift=relief[j];
            if(shift.due>age)continue;
            // Reinforcements enter through previously patrolled, unobserved ground.
            V p=shift.station,eye=p+V.Y*1.45f;
            V path=eye-pos;float dist=path.Length;
            bool hidden=dist>45&&(dist>145||port.Trace(pos,path.Unit,dist)<dist-2);
            if(hidden&&Clear(p,null)&&!loot.Exists(c=>!c.empty&&Range(p,c.at)<1.1f)&&
                !targets.Exists(b=>Range(b.at,p)<7)&&Range(exits[0],p)>12&&Range(exits[1],p)>12){
                for(int k=0;k<8;k++){
                    float angle=(k+shift.attempts)*.785398f;
                    V d=new V((float)Math.Cos(angle),0,(float)Math.Sin(angle)),end=p;
                    for(int m=0;m<26;m++){
                        V q=end+d*.37f;if(!Clear(q,null))break;end=q;
                    }
                    if(Range(end,p)<3)continue;
                    targets.Add(new Target{at=p+V.Y*1.01f,origin=p,home=end,goal=end,style=patrolRoll.Next(3),radius=.34f,hp=6,
                        replacement=true,phase=patrolRoll.Next(6),facing=angle});
                    relief.RemoveAt(j);reliefCount++;return;
                }
            }
            shift.due=age+13;
            if(++shift.attempts>=10)relief.RemoveAt(j--);
        }
    }
}
}
