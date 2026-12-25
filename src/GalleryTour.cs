using System;
namespace Forge {
// One shift per building. Changing the patrol starting point or dwell time does
// not consume random numbers from the session's supply and extraction rolls.
sealed class GalleryTour {
    public readonly int number;
    public readonly V[] path;
    public readonly float speed;
    public int node,sign;
    public float pause,obstruction;
    public bool returnTrip;
    public readonly Pavilion block;
    public GalleryTour(Pavilion wing,int level,Random rng){
        block=wing;number=9+wing.index;
        var main=wing.Path(level);
        int upper=wing.Upper&&level==0?2:level+1;
        V P(float x,float z)=>wing.P(x,upper*Pavilion.Rise,z);
        float t=wing.Passage(upper);
        // Walk around the central wall instead of stopping in the open stair aisle.
        path=new[]{main[0],main[1],main[2],P(0,3.24f),P(wing.Bypass,3.24f),
                   P(wing.Bypass,t),P(0,t),main[3]};
        speed=1.32f+rng.Next(28)*.01f;
    }
    public GalleryTour(V room,int n,Random rng){
        number=n;
        V Point(float x,float y,float z)=>Port.GalleryPoint(room,n,x,y,z);
        float aisle=rng.Next(720,776)*.01f;
        path=new[]{Point(0,0,-rng.Next(535,643)*.01f),Point(0,0,Port.FlightZ),
                    Point(aisle,Port.GalleryHeight,Port.FlightZ),Point(aisle,Port.GalleryHeight,rng.Next(12,127)*.01f)};
        speed=1.04f+rng.Next(25)*.01f;
    }
    public V Forward(int from,int to){
        V step=path[to]-path[from];step.y=0;
        return step.Unit;
    }
    public void Begin(Target actor,int i,int direction){
        sign=i==0?1:i==path.Length-1?-1:direction;
        node=i+sign;
        actor.at=path[i]+V.Y*1.01f;actor.origin=path[0];actor.home=path[path.Length-1];actor.goal=path[node];
        V f=Forward(i,node);
        actor.facing=(float)Math.Atan2(f.x,f.z);
    }
}
partial class Round {
    void PostWatch(){
        var roll=new Random(seed^0x6119b);
        foreach(var b in port.blocks){
            int level=b.Upper?roll.Next(2)*2:roll.Next(b.floors-1);
            var post=new GalleryTour(b,level,roll);
            int first=roll.Next(post.path.Length);
            for(int i=0;i<post.path.Length;i++){
                int node=(first+i)%post.path.Length;
                if(!Clear(post.path[node],null))continue;
                var a=new Target{hp=6,style=roll.Next(3),phase=(float)roll.NextDouble()*6.28f,radius=.34f,tour=post};
                post.Begin(a,node,roll.Next(2)*2-1);
                targets.Add(a);break;
            }
        }
    }
    void AssignDuties(Target[] shifts){
        var rand=new Random(seed^0x25506e);
        for(int k=0;k<shifts.Length;k++){
            var duty=new GalleryTour(port.camps[k].at,k+1,rand);
            var a=shifts[k];
            int first=rand.Next(4),way=rand.Next(2)*2-1;
            for(int offset=0;offset<4;offset++){
                int start=(first+offset)%4;
                if(!Clear(duty.path[start],a))continue;
                if(a==null){
                    a=new Target{hp=6,style=rand.Next(3),phase=(float)rand.NextDouble()*6.28f,radius=.34f};
                    targets.Add(a);
                }
                a.tour=duty;duty.Begin(a,start,way);
                break;
            }
        }
    }
    static float Turn(Target a,V facing,float dt){
        float gap=(float)Math.IEEERemainder(Math.Atan2(facing.x,facing.z)-a.facing,Math.PI*2);
        a.facing+=Clamp(gap,-dt*4.35f,dt*4.35f);
        return Math.Abs(gap);
    }
    internal void TourStep(Target a,float dt){
        var duty=a.tour;
        V foot=a.at-V.Y*1.01f;
        bool upstairs=duty.node==duty.path.Length-2 && duty.sign<0;
        if(duty.block!=null&&a.spotted){
            Turn(a,pos-a.at,dt);a.call=Smooth(a.call,0,dt*9);a.reading=Smooth(a.reading,0,dt*8);
            a.stride=Smooth(a.stride,0,dt*10);return;
        }
        if(duty.pause>0){
            duty.pause=Math.Max(0,duty.pause-dt);
            V look=duty.block!=null?(upstairs?V.X*(-duty.block.sign):V.Z):(upstairs?V.X:V.Z*-1)*Port.GallerySide(duty.number);
            if(a.spotted)look=pos-a.at;
            float turn=Turn(a,look,dt);
            bool gesture=turn<.46f && duty.pause>.37f;
            a.call=Smooth(a.call,gesture && !upstairs?1:0,dt*9);
            a.reading=Smooth(a.reading,gesture && upstairs?1:0,dt*8);
            a.stride=Smooth(a.stride,0,dt*10);
            return;
        }
        a.call=Smooth(a.call,0,dt*10);
        a.reading=Smooth(a.reading,0,dt*10);
        V dir=a.goal-foot;dir.y=0;
        float distance=dir.Length;
        if(distance<.002f){
            if(duty.node==duty.path.Length-1 || duty.node==0){
                duty.sign=-duty.sign;
                duty.pause=(duty.node!=0?3.46f:2.54f)+a.style*.38f;
                if(duty.node==0)duty.returnTrip=true;
            }
            duty.node+=duty.sign;
            a.goal=duty.path[duty.node];
            return;
        }
        float gap=Turn(a,dir,dt);
        bool stairs=duty.node==2 && duty.sign>0 || duty.node==1 && duty.sign<0;
        bool incline=stairs && Math.Abs(foot.x-duty.path[1].x)>1.34f && Math.Abs(foot.x-duty.path[1].x)<6.58f;
        if(duty.block!=null)incline=duty.block.OnStairs(foot);
        float speed=incline?(duty.sign>0?.79f:.68f):duty.speed;
        float walk=Math.Min(distance,speed*dt*Clamp(1-gap*.74f,0,1));
        bool moved=false;
        if(walk>0){
            V next=foot+dir.Unit*walk;
            next.y=port.Ground(next.x,next.z,foot.y+.23f);
            bool close=Math.Abs(feet-next.y)<1.55f && Range(pos,next)<.72f;
            if(!close && Math.Abs(next.y-foot.y)<.235f && Clear(next,a)){
                a.at=next+V.Y*1.01f;
                a.phase=(a.phase+walk*4.04f)%6.2831853f;
                duty.obstruction=0;moved=true;
            }else if((duty.obstruction+=dt)>.53f){
                // On narrow landings yield in the direction we just came from.
                duty.node-=duty.sign;
                duty.sign=-duty.sign;
                a.goal=duty.path[duty.node];duty.obstruction=0;
            }
        }
        a.stride=Smooth(a.stride,moved?1:0,dt*12);
    }
}
}
