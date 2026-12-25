using System;
using System.Collections.Generic;

namespace Forge {
// Nodes sit on the actual room, landing, stair and aisle centre lines.
// Edges connect only through real openings. No straight-line floor changes.
sealed class SearchRoute {
    internal sealed class Stop {
        internal readonly V at;
        internal readonly List<int> links=new List<int>(4);
        internal int cache=-1;
        internal bool checkedBox;
        internal Stop(V point){at=point;}
    }
    internal readonly Pavilion wing;
    internal readonly List<Stop> stops=new List<Stop>();
    internal readonly List<int> sites=new List<int>();
    internal int entrance,lookout,current,next=-1,objective=-1,lastRadial=-1;
    internal float delayed,blocked,cooldown;
    internal bool descending;
    internal int gathered;
    readonly float[] cost;
    readonly int[] parent;
    readonly bool[] visited;
    readonly Random roll;
    int Add(V p,int from=-1){
        int index=stops.Count;
        stops.Add(new Stop(p));
        if(from>=0)Link(from,index);
        return index;
    }
    void Link(int x,int y){
        stops[x].links.Add(y);stops[y].links.Add(x);
    }
    internal SearchRoute(Pavilion b,List<Find> stock,int seed){
        wing=b;
        roll=new Random(seed);
        int lower=-1;
        if(b.Upper)entrance=lower=Add(b.Path(0)[0]);
        for(int f=b.First;f<b.floors;f++){
            float height=f*Pavilion.Rise;
            V P(float x,float z)=>b.P(x,height,z);
            float cz=(b.D+(b.Upper?4.5f:5.32f))*.5f,passage=b.Passage(f);
            float south=b.Upper?-5.46f:-3.78f;
            float north=b.Upper?(f==2?6.34f:5.46f):3.78f;
            int s=Add(P(0,-cz)),takeoff=Add(P(0,south),s);
            if(f==0)entrance=Add(P(0,-b.D-.84f),s);
            int left=Add(P(0,passage),takeoff);
            int mid=Add(P(0,.03f),left);
            int right=Add(P(0,3.24f),mid);
            int side=Add(P(b.Bypass,passage),left);
            int end=Add(P(b.Bypass,3.24f),side);
            Link(end,right);
            int landing=Add(P(0,north),right),n=Add(P(0,cz),landing);
            if(lower>=0){
                int upper=Add(P(b.Stair,north),lower);
                Link(upper,landing);
            }
            if(f+1<b.floors)lower=Add(P(b.Stair,south),takeoff);
            var box=b.supplies[f-b.First];
            int id=stock.FindIndex(t=>(t.at-box).Length<.018f);
            if(id>=0){
                int room=Add(box+new V(b.sign*1.45f,-.026f,0),box.z<b.at.z?s:n);
                sites.Add(room);stops[room].cache=id;
            }
            lookout=mid;
        }
        cost=new float[stops.Count];parent=new int[stops.Count];visited=new bool[stops.Count];
        current=entrance;
    }
    internal int Nearest(V point){
        int best=0;float distance=float.MaxValue;
        for(int i=0;i<stops.Count;i++){
            V d=point-stops[i].at;
            float score=d.x*d.x+d.z*d.z+10*d.y*d.y;
            if(score<distance){distance=score;best=i;}
        }
        return best;
    }
    // Only run when a decision point is reached. No allocations in the game loop.
    internal int Advance(int goal){
        if(goal==current)return -1;
        for(int i=0;i<cost.Length;i++){cost[i]=float.PositiveInfinity;visited[i]=false;}
        cost[current]=0;
        for(int k=0;k<cost.Length;k++){
            int best=-1;float d=float.PositiveInfinity;
            for(int i=0;i<cost.Length;i++)if(!visited[i]&&cost[i]<d){d=cost[i];best=i;}
            if(best<0)break;
            if(best==goal){
                while(parent[best]!=current)best=parent[best];
                return best;
            }
            visited[best]=true;
            foreach(var to in stops[best].links){
                if(visited[to])continue;
                V shift=stops[to].at-stops[best].at;
                float weight=shift.Length+.53f*Math.Abs(shift.y);
                if(best==current&&to==lastRadial&&cooldown>0)weight+=29;
                if(cost[to]>d+weight){cost[to]=d+weight;parent[to]=best;}
            }
        }
        return -1;
    }
    internal void Plan(List<Find> loot,int opened,int size){
        float best=float.MaxValue;
        objective=-1;
        if(size<5)foreach(int id in sites){
            Stop s=stops[id];var f=loot[s.cache];
            if(s.checkedBox||f.empty||s.cache==opened)continue;
            var delta=stops[current].at-s.at;
            float score=Math.Abs(delta.y)*1.5f+delta.Length+roll.Next(0,12)-(f.type==6?7:0);
            if(score<best){best=score;objective=id;}
        }
        if(objective>=0)return;
        if(current==lookout)descending=true;
        if(current==entrance)descending=false;
        objective=descending?entrance:lookout;
    }
    internal Target Create(){
        V start=stops[entrance].at;
        return new Target{origin=start,at=start+V.Y*1.01f,goal=start,home=start,style=1,hp=10,phase=roll.Next(6),
            radius=.34f,carry=new List<Find>(),scavenge=-1,searchRoute=this,inspectTime=2.8f};
    }
}
partial class Round {
    internal int indoorTeams;
    void DeploySearchers(){
        var choose=new Random(seed^0x3a525);
        var remaining=new List<Pavilion>(port.blocks);
        int quota=classified?8:5;
        while(remaining.Count>0&&indoorTeams<quota){
            int k=choose.Next(remaining.Count);
            var b=remaining[k];remaining.RemoveAt(k);
            if(b.index==landing||Range(b.at,pos)<49)continue;
            var route=new SearchRoute(b,loot,choose.Next());
            var a=route.Create();
            if(!Clear(a.origin,null)||Range(a.origin,exits[0])<16||Range(a.origin,exits[1])<16)continue;
            targets.Add(a);operatorCount++;indoorTeams++;
        }
    }
    internal void SearchStep(Target a,float dt){
        var plan=a.searchRoute;
        var points=plan.stops;
        V foot=a.at-V.Y*1.01f;
        plan.cooldown=Math.Max(0,plan.cooldown-dt);
        a.call=Smooth(a.call,0,dt*9);
        a.reading=Smooth(a.reading,0,dt*4);
        bool pursuit=a.memory>.01f;
        if(a.spotted){
            a.stride=Smooth(a.stride,0,dt*12);Turn(a,pos-a.at,dt);return;
        }
        if(plan.delayed>0&&!pursuit){
            plan.delayed-=dt;a.stride=Smooth(a.stride,0,dt*12);return;
        }
        if(plan.next<0){
            if(plan.objective>=0){
                int index=points[plan.objective].cache;
                if(index>=0&&(index==opened||loot[index].empty)){plan.objective=-1;a.inspectTime=2.8f;}
            }
            if(plan.objective<0)plan.Plan(loot,opened,a.carry.Count);
            int goal=pursuit?plan.Nearest(a.last-V.Y*1.58f):plan.objective;
            if(goal==plan.current){
                a.stride=Smooth(a.stride,0,dt*11);
                if(pursuit){Turn(a,a.last-a.at,dt);return;}
                var site=points[goal];int index=site.cache;
                if(index>=0){
                    Find f=loot[index];a.scavenge=index;
                    V eye=foot+V.Y*1.37f;V ray=f.at+V.Y*.83f-eye;
                    if(Turn(a,ray,dt)>.38f)return;
                    if(ray.Length<2.4f&&index!=opened&&!f.empty&&
                       port.Trace(eye,ray.Unit,ray.Length)>=ray.Length-.04f){
                        f.examinedUntil=age+.12f;
                        a.reading=Smooth(a.reading,1,dt*13);
                        if((a.inspectTime-=dt)>0)return;
                        if(TakeRivalItem(a,index))plan.gathered++;
                    }
                    site.checkedBox=true;
                }
                plan.objective=-1;plan.delayed=index<0?1.7f:.39f;
                a.scavenge=-1;a.inspectTime=2.1f+(float)rivals.NextDouble()*1.85f;
                return;
            }
            plan.next=plan.Advance(goal);
            if(plan.next<0){plan.objective=-1;return;}
        }
        V dest=points[plan.next].at;
        a.goal=dest;V dir=dest-foot;dir.y=0;
        float dist=dir.Length;
        if(dist<.002f){
            plan.current=plan.next;plan.next=-1;plan.blocked=0;return;
        }
        float angle=Turn(a,dir,dt);
        bool climbing=Math.Abs(dest.y-points[plan.current].at.y)>.3f;
        float speed=climbing?(pursuit?1.95f:1.36f):(pursuit?3.31f:2.21f);
        float step=Math.Min(dist,speed*dt*Clamp(1-angle*.71f,0,1));
        bool moving=false;
        if(step>.00001f){
            V next=foot+dir.Unit*step;
            next.y=port.Ground(next.x,next.z,foot.y+.23f);
            bool overlap=Math.Abs(feet-next.y)<1.57f&&Range(pos,next)<.735f;
            if(!overlap&&Math.Abs(next.y-foot.y)<.235f&&Clear(next,a)){
                a.at=next+V.Y*1.01f;
                a.phase=(a.phase+step*4.18f)%6.2831853f;
                plan.blocked=0;moving=true;
            }else if((plan.blocked+=dt)>.64f){
                // Backtrack on the same physical segment. Prefer the bypass on retry.
                int from=plan.current;plan.lastRadial=plan.current=plan.next;
                plan.next=from;plan.cooldown=9;plan.blocked=0;plan.delayed=.21f;
            }
        }
        a.stride=Smooth(a.stride,moving?1:0,dt*11);
    }
}
}
