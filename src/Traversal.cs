using System;
using System.Windows.Forms;
namespace Forge {
partial class Port {
    public static bool Dry(float x,float z)=>Math.Abs(x)>=11||z<=22||z>=154||Bridge(z);
    // Reinforced pallet platforms on either side of the practice entrance.
    void LoadingSteps(int s){
        float x=14*s,z=6.62f;
        Wall(x,.785f,z,2.62f,1.57f,1.64f,0x665541,8);
        for(int k=-1;k<=1;k+=2){
            for(int j=0;j<8;j++){
                map.Box(x,.153f+j*.179f,z+k*.832f,2.618f,.167f,.043f,(j&1)==1?0xa58258:0x9f774d,8);
                map.Box(x+k*1.324f,.153f+j*.179f,z,.038f,.167f,1.64f,(j&1)==1?0x886343:0x876644,8);
            }
            for(int i=-1;i<=1;i++){
                map.Box(x+i*1.217f,.783f,z+k*.867f,.109f,1.56f,.054f,Steel,2);
                for(int j=0;j<3;j++)map.Box(x+i*1.217f,.18f+j*.599f,z+k*.904f,.048f,.044f,.018f,gray,2);
            }
            map.Box(x,1.47f,z+k*.85f,2.68f,.109f,.09f,Stripe,2);
            map.Box(x+k*1.317f,.73f,z,.071f,1.44f,.148f,Steel,2);
            map.Box(x+k*.76f,.829f,z-.872f,.17f,.58f,.068f,sand,2);
            for(int i=-1;i<=1;i+=2){
                V p=new V(x+k*.76f,1.161f,z-.872f);
                map.Line(p,p+new V(i*.24f,-.254f,0),.052f,sand);
            }
        }
        for(int j=0;j<8;j++)map.Box(x,1.564f,z-.71f+.202f*j,2.63f,.029f,.19f,0xbc945e,8);
    }
}
partial class Round {
    public bool Climbing=>duration>0;
    public bool Vaulting {get;private set;}
    public float ClimbPhase=>Climbing?Clamp(elapsed/duration,0,1):0;
    public V grip,forward;
    public int impactLoss;
    public float impactTime;
    float elapsed,duration,summit,approach,travel,catchWindow;
    V startFoot,endFoot;
    static float EaseStep(float u){u=Clamp(u,0,1);return u*u*(3-2*u);}
    bool ClearTransit(V p,float h){
        return Port.Dry(p.x,p.z)&&port.CanStand(p.x,p.z,p.y,h)&&!GuardBlocking(p.x,p.z,p.y);
    }
    V MotionAt(float t){
        float drive=EaseStep(t/.29f)*approach;
        float finish=Vaulting?.728f:.865f;
        drive+=(travel-approach)*EaseStep((t-.405f)/(finish-.405f));
        V p=startFoot+forward*drive;
        float crest=summit+.074f;
        p.y+=(crest-startFoot.y)*EaseStep((t-.089f)/.316f)+(endFoot.y-crest)*EaseStep((t-finish)/(1-finish));
        return p;
    }
    float Tuck(float t)=>EaseStep(t/.36f)*(1-EaseStep((t-.61f)/.39f));
    bool TryClimb(){
        if(!Mobile||!grounded&&vy< -3.95f||Climbing||duck>.29f||ride!=null||orbit||Pack||MapOpen||Choosing||done)return false;
        startFoot=new V(pos.x,feet,pos.z);
        forward=new V((float)Math.Sin(BodyYaw),0,(float)Math.Cos(BodyYaw));
        float contact=0,top=0;
        for(int i=1;i<=25;i++){
            float distance=i*.036f;
            V p=startFoot+forward*distance;
            if(!Port.Dry(p.x,p.z))return false;
            float next=port.Ground(p.x,p.z,feet+2.22f);
            if(next>feet+.34f){
                contact=distance;top=next;break;
            }
            if(!port.CanStand(p.x,p.z,feet,1.76f))return false;
        }
        if(contact==0)return false;
        summit=top;approach=Math.Max(0,contact-.073f);
        grip=startFoot+forward*(contact+.371f);grip.y=top;
        travel=contact+.764f;
        Vaulting=false;
        // Prefer the far side of low and narrow barriers. Tall wide crates
        // need a stable support polygon for landing on top instead.
        V candidate=startFoot+forward*travel;
        if(top-feet<=1.39f||port.Ground(candidate.x,candidate.z,top+.02f)<top-.03f){
            for(int j=1;j<=48;j++){
                float distance=contact+j*.042f;
                V q=startFoot+forward*distance;
                float ground=port.Ground(q.x,q.z,top+.021f);
                if(ground>=top-.03f)continue;
                if(ground<feet-1.2f||ground>feet+.3f)break;
                q+=forward*.192f;q.y=port.Ground(q.x,q.z,top+.021f);
                if(Math.Abs(ground-q.y)>.21f||!ClearTransit(q,1.8f))break;
                travel=distance+.192f;candidate=q;Vaulting=true;break;
            }
        }
        if(!Vaulting){
            candidate.y=port.Ground(candidate.x,candidate.z,top+.02f);
            if(Math.Abs(candidate.y-top)>.03f||!ClearTransit(candidate,1.8f))return false;
            V right=V.Cross(V.Y,forward);
            for(int s=-1;s<=1;s+=2){
                V q=candidate+right*(s*.206f);
                if(Math.Abs(top-port.Ground(q.x,q.z,top+.02f))>.05f)return false;
            }
        }
        endFoot=candidate;
        for(int i=0;i<=64;i++){
            float t=i/64f;
            if(!ClearTransit(MotionAt(t),1.79f-.41f*Tuck(t)))return false;
        }
        catchWindow=0;
        duration=(Vaulting?.53f:.65f)+.145f*(top-feet)+.057f*travel;
        elapsed=0;motion=runBlend=land=zoom=vy=duck=0;carry=default;
        grounded=fire=aim=sprint=false;
        shoulder=1;Sound(3);return true;
    }
    void AdvanceClimb(float dt){
        elapsed=Math.Min(duration,elapsed+dt);
        float t=ClimbPhase;
        V p=MotionAt(t);
        // A moving actor can enter the landing area after the initial probe.
        if(!ClearTransit(p,1.79f-.41f*Tuck(t))){
            duration=elapsed=0;vy=0;grounded=false;Say("通路被挡住");return;
        }
        feet=p.y;duck=.79f*Tuck(t);
        pos=p+V.Y*(1.58f-.52f*duck);lift=.39f*Tuck(t);
        if(t<1)return;
        duration=elapsed=0;grounded=true;vy=duck=lift=0;land=.63f;
        feet=endFoot.y;pos=endFoot+V.Y*1.58f;
    }
    public static int FallCost(float metres){
        float excess=Math.Max(0,metres-3.5f);
        return Math.Min(100,(int)Math.Round(excess*(10+.6f*excess)));
    }
    void OnLanding(float speed){
        land=1;
        if(!Mobile||speed<=0)return;
        int loss=FallCost(speed*speed/(2*13.8f));
        if(loss==0)return;
        impactLoss=Math.Min(health,loss);impactTime=1.6f;
        health-=impactLoss;damage=.61f;Sound(2);
        if(mode==0){lastHit="腿部";if(impactLoss>=23)fracture=true;}
        if(health==0&&mode==0)Finish(false);
    }
    public int DropRisk(){
        if(ride==null)return 0;
        return FallCost(Math.Min(196/27.6f,feet-port.Ground(pos.x,pos.z,feet+.002f)));
    }
}
}
