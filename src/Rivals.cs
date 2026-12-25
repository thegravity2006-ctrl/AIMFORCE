using System;
using System.Collections.Generic;
namespace Forge {
partial class Round {
    public int operatorCount;
    Random rivals;
    void Reinforce(int spawn){
        rivals=new Random(seed^0x35711);
        var districts=new List<int>();
        for(int k=8;k<port.camps.Count;k++){
            var site=port.camps[k];
            districts.Add(k);
            // A second shift is on the outside apron. Never place someone in a wall.
            int s=rivals.Next(2)==0?1:-1;
            for(int tries=0;tries<14;tries++){
                V a=site.at+new V(s*(10.3f+rivals.Next(4)),0,rivals.Next(-11,12));
                if(!Clear(a,null)||Range(a,pos)<19)continue;
                V b=a,dir=V.Z*(tries%2==0?1:-1);
                for(int j=0;j<24;j++){
                    V q=b+dir*.45f;if(!Clear(q,null)||Range(q,pos)<14)break;b=q;
                }
                if(Range(a,b)<3)continue;
                targets.Add(new Target{origin=a,at=a+V.Y*1.01f,goal=b,home=b,style=rivals.Next(3),hp=6,phase=rivals.Next(6),radius=.34f});
                break;
            }
        }
        // One rival works the starting district. The rest draw different districts each run.
        for(int n=0;n<(classified?14:10);n++){
            int ix=n==0?districts.IndexOf(spawn):rivals.Next(districts.Count);
            int district=districts[ix];districts.RemoveAt(ix);
            int index=16+(district-8)*3+(n==0?1:rivals.Next(3));
            Find f=loot[index];float startAngle=rivals.Next(16)*.392699f;
            for(int j=0;j<16;j++){
                float t=startAngle+j*.392699f;
                V p=f.at+new V((float)Math.Cos(t)*1.94f,-f.at.y,(float)Math.Sin(t)*1.94f);
                if(!Clear(p,null)||Range(p,pos)<13)continue;
                V delta=f.at+V.Y*.84f-(p+V.Y*1.37f);
                if(port.Trace(p+V.Y*1.37f,delta.Unit,delta.Length)<delta.Length-.03f)continue;
                var a=new Target{at=p+V.Y*1.01f,origin=p,goal=p,home=p,style=1,hp=10,
                    phase=rivals.Next(6),radius=.34f,carry=new List<Find>(),scavenge=index,
                    inspectTime=2.5f+(float)rivals.NextDouble()*4,walkTime=12,facing=t+3.14159f};
                targets.Add(a);operatorCount++;break;
            }
        }
    }
    bool Browse(Target a,V foot,float dt,out V destination){
        destination=a.goal;
        if(a.carry.Count>=5)return false;
        if((a.walkTime-=dt)<0||a.scavenge<0||loot[a.scavenge].empty){
            int previous=a.scavenge,best=-1;float distance=48;
            for(int i=0;i<loot.Count;i++){
                var box=loot[i];if(i==previous||box.door>=0||box.empty||i==opened||box.type==3)continue;
                if(Math.Abs(box.at.y-foot.y)>1||Range(box.at,a.origin)>37)continue;
                float score=Range(box.at,foot)+rivals.Next(12);
                if(score<distance){best=i;distance=score;}
            }
            a.scavenge=best;a.walkTime=14;a.peek=0;a.reachable=false;a.inspectTime=1.9f+(float)rivals.NextDouble()*2.7f;
            if(best<0){a.scavenge=previous;a.walkTime=5;return false;}
        }
        if(a.scavenge<0)return false;
        Find f=loot[a.scavenge];destination=f.at;
        if(Range(foot,f.at)>2.24f||a.scavenge==opened)return true;
        V delta=f.at+V.Y*.83f-(foot+V.Y*1.37f);
        if((a.peek-=dt)<=0){
            a.peek=.38f;
            a.reachable=port.Trace(foot+V.Y*1.37f,delta.Unit,delta.Length)>=delta.Length-.04f;
        }
        if(!a.reachable)return true;
        destination=foot;Turn(a,delta,dt);
        if(f.type!=8)f.examinedUntil=age+.12f;
        a.reading=Smooth(a.reading,1,dt*8);
        if((a.inspectTime-=dt)>0)return true;
        TakeRivalItem(a,a.scavenge);
        a.walkTime=0;a.inspectTime=3;
        return true;
    }
    internal bool TakeRivalItem(Target a,int index){
        // Check against the live list and player interaction at the moment of transfer.
        if(!a.Elite||a.hp<=0||a.carry.Count>=5||index<0||index>=loot.Count||index==opened)return false;
        var f=loot[index];
        if(f.empty||f.door>=0||f.type==3||f.contents==null||f.contents.Count==0)return false;
        V eye=a.at+V.Y*.36f,ray=f.at+V.Y*(f.type==8?.12f:.83f)-eye;
        if(Range(f.at,eye)>2.25f||Math.Abs(f.at.y-(a.at.y-1.01f))>1||
           port.Trace(eye,ray.Unit,ray.Length)<ray.Length-.04f)return false;
        int ix=rivals.Next(f.contents.Count);
        a.carry.Add(f.contents[ix]);f.contents.RemoveAt(ix);UpdatePriority(f);
        f.searched=true;f.openTime=SearchTime;f.empty=f.contents.Count==0;
        if(!f.empty)f.Preview(f.contents[0]);
        return true;
    }
    internal void DropCache(Target a,V point){
        var drop=Roll(point,3,rng.Next(6),true);
        if(a.Elite){
            drop.operatorBag=true;
            if(a.carry.Count>0){
                drop.contents=new List<Find>(a.carry);a.carry.Clear();
                drop.Preview(drop.contents[0]);
            }
        }
        if(drop.contents==null)drop.contents=new List<Find>{NewItem(point,3,drop.item)};
        int equipmentStart=drop.contents.Count;
        int grade=a.AmmoLevel;
        drop.contents.Add(NewItem(point,3,39+(a.Elite?7:1)));
        drop.contents.Add(NewItem(point,3,48+grade));
        if(a.ArmorLevel>0)drop.contents.Add(NewItem(point,3,Cargo.Product(2,a.ArmorLevel)));
        if(a.HelmetLevel>0)drop.contents.Add(NewItem(point,3,Cargo.Product(3,a.HelmetLevel)));
        if(a.ArmorLevel==0||a.Elite)drop.contents.Add(NewItem(point,3,Cargo.Product(rivals.Next(2),grade)));
        if(!a.Elite&&rivals.Next(2)==0)drop.contents.Add(NewItem(point,3,56));
        for(int i=equipmentStart;i<drop.contents.Count;i++){
            var piece=drop.contents[i];
            if(piece.Wearable&&piece.Maximum>0)piece.condition=Math.Max(0,piece.Maximum-(Cargo.Slot(piece.item)==3?a.headWear:a.bodyWear));
        }
        loot.Add(drop);
    }
}
}
