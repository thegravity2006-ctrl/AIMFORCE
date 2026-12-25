using System;
namespace Forge {
partial class Round {
    // Support belongs to the simulation. Additional draws (mirrors, previews)
    // must not change a contact, and first person still advances both legs.
    FootPlant leftPlant,rightPlant;
    public float slopeLoad;
    V plantRoot;
    float plantYaw,plantStep,plantAge;
    bool plantValid;
    void UpdatePlants(V last,float dt,bool wasGrounded){
        plantValid=false;
        slopeLoad=Smooth(slopeLoad,0,dt*14);
        if(!grounded||!wasGrounded||Climbing||ride!=null){
            leftPlant=rightPlant=default;return;
        }
        V root=new V(pos.x,feet,pos.z);
        V front=new V((float)Math.Sin(BodyYaw),0,(float)Math.Cos(BodyYaw));
        V delta=root-last;delta.y=0;
        if(delta.Length>.53f||StairPose.Find(this,root,front,true).mix>0){
            leftPlant=rightPlant=default;return;
        }
        var frame=new GroundFrame(this,root,front);
        // The support envelope changes with grade, not the instantaneous
        // length of a swinging leg. Keep the hips smooth over toe-off.
        float grade=(float)Math.Sqrt(frame.forwardGrade*frame.forwardGrade+frame.crossGrade*frame.crossGrade);
        float bias=(.008f*motion+(.09f+.058f*motion)*grade)*(1-.85f*duck);
        slopeLoad+=bias*(1-(float)Math.Exp(-dt*14));
        bool moving=delta.Length>.0001f;
        leftPlant.Tick(frame.Goal(this,-1),root,dt,moving);
        rightPlant.Tick(frame.Goal(this,1),root,dt,moving);
        plantRoot=root;plantYaw=BodyYaw;plantStep=step;plantAge=age;plantValid=true;
    }
    public BootGoal Goal(GroundFrame frame,int sign){
        if(plantValid&&age==plantAge&&step==plantStep&&BodyYaw==plantYaw&&(frame.root-plantRoot).Length<.0001f)
            return sign<0?leftPlant.current:rightPlant.current;
        return frame.Goal(this,sign);
    }
}
struct GroundFrame {
    public V root,front,hipSide;
    V travel,uphill;
    public float forwardGrade,crossGrade;
    // Strafe to backpedal passes continuously through neutral. Flipping
    // the old sign at walkZ = -0.18 swapped both hip sockets in one tick.
    public static float Turn(float x,float z,float weight){
        float a=(float)Math.Atan2(x,Math.Abs(z)+.10f);
        return a*Round.Clamp(.405f+z*1.52f,-.96f,1)*weight;
    }
    public GroundFrame(Round r,V at,V f){
        root=at;front=f;
        V side=V.Cross(V.Y,f);
        float a=Turn(r.walkX,r.walkZ,r.motion);
        hipSide=side*(float)Math.Cos(a)-f*(float)Math.Sin(a);
        travel=side*r.walkX+f*r.walkZ;
        if(travel.Length>1)travel=travel.Unit;
        Port p=r.port;
        uphill=default;
        if(Math.Abs(p.Terrain(at.x,at.z)-at.y)<.018f){
            uphill=new V(p.Terrain(at.x+.4f,at.z)-p.Terrain(at.x-.4f,at.z),0,
                         p.Terrain(at.x,at.z+.4f)-p.Terrain(at.x,at.z-.4f))*1.25f;
        }
        forwardGrade=V.Dot(f,uphill);crossGrade=V.Dot(side,uphill);
    }
    public BootGoal Goal(Round r,int s){
        float pace=r.motion;
        // Shorten the loaded interval during push-off, cross-steps and
        // steep ascents. Stride frequency and actual travel are untouched.
        float trim=Round.Clamp(.41f*(1-pace)+.34f*Math.Abs(V.Dot(travel,uphill))+.12f*Math.Abs(r.walkX),0,.48f);
        FootCycle step=FootCycle.Sample(r.step,s,r.cycleLength,r.runBlend,r.duck,trim);
        float through=Round.Clamp((r.walkZ-.34f)*1.92f,0,1)*Round.Clamp((pace-.35f)*2,0,1);
        step.RollThrough(through*(1-.62f*r.duck));
        V normal=V.Cross(hipSide,V.Y);
        V flat=(normal+hipSide*(s*(.154f-.101f*pace))).Unit;
        float reach=1-(1-pace)*(1-pace)*(1-pace);
        V foot=root+hipSide*(s*(.157f+r.duck*.06f-pace*(.022f+.035f*r.runBlend)))+
               travel*(step.travel*reach)-front*(s*.112f*(1-reach));
        // Bias the footprint uphill. The downhill leg needs room to extend.
        float descent=Round.Clamp(-V.Dot(travel,uphill)*1.7f,0,1)*r.runBlend;
        foot+=uphill*((.14f+.052f*descent)*reach*(1-.42f*r.duck));
        float reverse=Round.Clamp((.12f-r.walkZ)*1.65f,0,1);
        return new BootGoal{at=foot,flat=flat,pitch=step.roll*pace*(1-1.62f*reverse),
            lift=step.lift*pace*(1-.113f*r.runBlend),hold=step.support,rock=step.rock};
    }
}
struct FootPlant {
    public BootGoal current;
    BootGoal settled;
    V offset,bearing;
    bool planted,active,brake;
    float settle,release;
    V swingSpeed;
    public void Tick(BootGoal goal,V root,float dt,bool moving){
        if(!moving){
            if(active&&!brake){
                settled=current;
                // The airborne boot returns first. The loaded boot supports
                // the stop, then takes a small settling step if needed.
                settle=current.hold?-.065f:0;brake=true;
            }
            if(brake){
                settle+=dt;
                float u=Round.Clamp(settle/.133f,0,1);
                u=u*u*(3-2*u);
                V d=goal.at-settled.at;d.y=0;
                if(d.Length<.57f&&V.Dot(goal.flat,settled.flat)>-.35f){
                    // The free boot carries a little momentum into a
                    // sudden stop. Never displace a loaded sole or the player.
                    float t=Round.Clamp(settle/.073f,0,1);
                    goal.at=settled.at+d*u+swingSpeed*(.073f*t*(1-t)*(1-t));
                    goal.flat=(settled.flat*(1-u)+goal.flat*u).Unit;
                    goal.lift=settled.lift*(1-u)+goal.lift*u+4*u*(1-u)*Math.Min(.061f,d.Length*.31f);
                    goal.pitch=settled.pitch*(1-u)+goal.pitch*u;
                    goal.rock=settled.rock*(1-u)+goal.rock*u;
                }
                else brake=false;
                if(u>=1)brake=false;
            }
            current=goal;active=planted=false;release=0;return;
        }
        bool track=active;
        active=true;brake=false;
        swingSpeed=default;
        if(goal.hold){
            if(planted){
                V d=current.at-root;d.y=0;
                // Release impossible contacts on teleports or snap turns.
                if(d.Length<.524f&&V.Dot(current.flat,goal.flat)>-.29f){
                    offset=current.at-goal.at;offset.y=0;
                    bearing=current.flat-goal.flat;
                    return;
                }
            }
            planted=true;current=goal;offset=bearing=default;release=0;return;
        }
        if(planted){
            planted=false;
            // Preserve small discrepancies, but never freeze the whole swing.
            if(offset.Length>.225f)offset=offset.Unit*.225f;
            release=1;
        }
        if(release>0){
            release=Math.Max(0,release-dt*10.3f);
            float w=release*release*(3-2*release);
            goal.at+=offset*w;goal.flat=(goal.flat+bearing*w).Unit;
        }
        if(track&&goal.lift>.015f&&dt>.0001f){
            V velocity=goal.at-current.at;velocity.y=0;
            float strength=Round.Clamp((goal.lift-.015f)*6,0,1);
            swingSpeed=velocity*(strength/Math.Max(dt,velocity.Length/9.3f));
        }
        current=goal;
    }
}
struct BootGoal {
    public V at,flat,ax,toe;
    public float pitch,lift,rock;
    public bool hold;
    static float Bottom(Port p,V basePoint,V offset){
        return p.Terrain(basePoint.x+offset.x,basePoint.z+offset.z)-offset.y;
    }
    public void Fit(Port port,V root){
        float ground=port.Ground(at.x,at.z,root.y+.23f);
        bool hill=Math.Abs(ground-port.Terrain(at.x,at.z))<.012f&&Math.Abs(ground-root.y)<.57f;
        if(!hill)ground=Round.Clamp(ground,root.y-.26f,root.y+.265f);
        V right=V.Cross(V.Y,flat),normal=V.Y;
        if(hill){
            // A sole spans more than one triangle on a ridge. Estimate both
            // axes under the tread, tapering orientation during recovery.
            V c=at+flat*.057f;
            float f=(Bottom(port,c,flat*.145f)-Bottom(port,c,flat*-.145f))/.29f;
            float x=(Bottom(port,c,right*.075f)-Bottom(port,c,right*-.075f))/.15f;
            float influence=1-Round.Clamp(lift*4.3f,0,1);
            normal=(V.Y-(flat*Round.Clamp(f,-.8f,.8f)+right*Round.Clamp(x,-.74f,.74f))*influence).Unit;
        }
        ax=V.Cross(normal,flat).Unit;
        toe=V.Cross(ax,normal)*(float)Math.Cos(pitch)+normal*(float)Math.Sin(pitch);
        V basePoint=V.Cross(toe,ax)*-.103f;
        if(rock!=0){
            float edge=rock>0?.215f:-.085f;
            V flatEdge=V.Cross(ax,normal)*edge-normal*.103f;
            V adjust=(flatEdge-basePoint-toe*edge)*Math.Abs(rock);
            at.x+=adjust.x;at.z+=adjust.z;
            if(hill)ground=port.Terrain(at.x,at.z);
        }
        V heel=basePoint-toe*.065f,nose=basePoint+toe*.191f,side=ax*.073f;
        float floor;
        if(hill){
            floor=Math.Max(Bottom(port,at,basePoint-toe*.085f),Bottom(port,at,basePoint+toe*.215f));
            floor=Math.Max(floor,Math.Max(Bottom(port,at,heel-side),Bottom(port,at,heel+side)));
            floor=Math.Max(floor,Math.Max(Bottom(port,at,nose-side),Bottom(port,at,nose+side)));
            floor=Math.Max(floor,Bottom(port,at,basePoint));
        }else floor=ground-basePoint.y+Math.Max(.085f*toe.y,-.215f*toe.y);
        // Avoid adding a full flat-ground swing on top of an already
        // raised landing. The measured tread envelope is always respected.
        float bank=hill?Math.Max(0,ground-root.y):0;
        float arc=lift*(1-Round.Clamp(bank*1.88f,0,.68f));
        // Keep a swinging ankle referenced to the moving pelvis when
        // the ground falls away. Return to the actual tread on landing.
        if(hill&&ground<root.y){
            float flight=Round.Clamp(lift*3.8f,0,1);
            arc+=(root.y-ground)*flight*flight*(3-2*flight)*.40f;
        }
        at.y=Math.Max(ground+.105f+arc,floor+.002f);
        if(rock!=0)at.y+=(floor+.002f-at.y)*Math.Abs(rock);
    }
    // A rising ankle can tuck to maintain reach, but the support foot
    // must not move when the pelvis changes direction.
    public void Recover(V thigh){
        V d=thigh-at;
        float limit=(float)Math.Sqrt(Math.Max(.09f,.827f*.827f-d.x*d.x-d.z*d.z));
        float w=Round.Clamp(lift*7.9f,0,1);w=w*w*(3-2*w);
        at.y+=Math.Min(.32f,Math.Max(0,d.y-limit))*w;
    }
}
}
