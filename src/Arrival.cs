using System;
using System.Collections.Generic;
namespace Forge {
partial class Profile {
    public int lastLanding=-1,lastSites;
}
partial class Round {
    public int landing,siteMask;
    public V insertion;
    public readonly bool procedural;
    public void RememberSites(){
        if(!procedural||mode!=0)return;
        user.lastLanding=landing;user.lastSites=siteMask;
    }
    bool ClearCircle(V p,float radius){
        if(port.Ceiling(p.x,p.z,p.y)<p.y+4.1f)return false;
        for(int n=-1;n<12;n++){
            V q=n<0?p:p+new V((float)Math.Cos(n*.523599)*radius,0,(float)Math.Sin(n*.523599)*radius);
            if(!Port.Dry(q.x,q.z)||!port.CanStand(q.x,q.z,q.y,1.8f)||Math.Abs(port.Ground(q.x,q.z,q.y+.12f)-q.y)>.08f)return false;
        }
        return true;
    }
    public int PickSites(){
        var roll=new Random(seed^0x18a752);
        int start=rng.Next(8,port.camps.Count);
        if(procedural&&start==user.lastLanding)start=8+(start-8+roll.Next(1,port.camps.Count-8))%(port.camps.Count-8);
        // Enter from the open frontage of a roll-dependent district.
        landing=start;
        V centre=port.camps[start].at;
        insertion=centre+new V(0,0,-23);
        for(int k=0;k<24;k++){
            V p=centre+new V(roll.Next(-32,33)*.1f,0,-roll.Next(207,236)*.1f);
            if(!ClearCircle(p,.87f))continue;
            bool path=true;
            for(float z=p.z;z<centre.z-14;z+=.55f)if(!port.CanStand(p.x,z,0,1.8f)){path=false;break;}
            if(path){insertion=p;break;}
        }
        pos=insertion+V.Y*1.58f;yaw=0;
        var bases=new[]{new V(18,Port.Deck,178),new V(-305,Port.Deck,161),new V(305,Port.Deck,161),
            new V(0,0,-468),new V(-318,0,-108),new V(318,0,-108),new V(-308,0,-348),new V(308,0,-228),new V(0,0,14),
            new V(-239,0,71),new V(235,0,71),new V(-69,0,-228),new V(69,0,-348)};
        bool Available(V p,int j)=>(p.z>=-146)!=(pos.z>=-146)&&Range(p,pos)>=193&&(j==0||Range(p,exits[0])>=240)&&!port.Blocked(p+V.Y*1.58f);
        for(int j=0;j<2;j++){
            var choices=new List<int>();
            for(int i=0;i<bases.Length;i++)if(Available(bases[i],j))choices.Add(i);
            if(procedural&&choices.Exists(i=>(user.lastSites&(1<<i))==0))
                choices.RemoveAll(i=>(user.lastSites&(1<<i))!=0);
            int index=choices[rng.Next(choices.Count)];siteMask|=1<<index;
            V anchor=bases[index];exits[j]=anchor;
            for(int k=0;k<40;k++){
                float du=roll.Next(-160,161)*.1f,dv=roll.Next(-12,13)*.1f;
                if(index==8||index==0)du*=.25f;
                V candidate=anchor+new V(du,0,dv);
                if(!Available(candidate,j)||!ClearCircle(candidate,2.48f))continue;
                bool connected=true;
                for(int m=0;m<=36;m++){
                    V test=anchor+(candidate-anchor)*(m/36f);
                    if(!port.CanStand(test.x,test.z,test.y,1.8f)||!Port.Dry(test.x,test.z)){connected=false;break;}
                }
                if(connected){exits[j]=candidate;break;}
            }
        }
        return start;
    }
}
}
