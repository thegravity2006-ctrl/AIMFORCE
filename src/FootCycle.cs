using System;
namespace Forge {
partial class Round {
    // One cycle = two steps. Distance drives the contacts, including diagonal
    // movement and sliding past a wall. Input alone cannot move the feet.
    public float cycleLength=1.56f;
    public float sideLean,driveLean;
    void AdvanceStride(V last,float dt){
        V d=pos-last;d.y=0;
        float distance=d.Length;
        bool moving=distance>.0001f;
        float speed=distance/Math.Max(.0001f,dt);
        motion=Smooth(motion,moving?1:0,dt*(moving?17:21));
        V front=new V((float)Math.Sin(BodyYaw),0,(float)Math.Cos(BodyYaw));
        float side=0,ahead=0;
        if(moving){
            side=V.Dot(d,V.Cross(V.Y,front))/distance;
            ahead=V.Dot(d,front)/distance;
            float response=motion<.19f?1000:27;
            walkX=Smooth(walkX,side,dt*response);walkZ=Smooth(walkZ,ahead,dt*response);
        }
        float power=Clamp(speed/9.55f,0,1);
        sideLean=Smooth(sideLean,side*power,dt*10);
        driveLean=Smooth(driveLean,ahead*power,dt*11);
        if(!grounded||!moving)return;
        float length=Clamp(.93f+.315f*speed+.078f*Math.Max(0,speed-4.4f),1.18f,4.52f);
        length*=1-.22f*duck;
        cycleLength=Smooth(cycleLength,length,dt*(motion<.22f?60:17));
        step=(step+distance*6.2831853f/cycleLength)%6.2831853f;
    }
}
// Normalised stride time is zero under the hip. During contact the foot
// cancels the exact root translation, then passes through toe-off, recovery,
// knee drive, extension and touchdown with continuous position and velocity.
struct FootCycle {
    public float travel,lift,roll;
    public bool support;
    public float rock;
    float swing,energy,pivotTravel;
    // Begin each swing by rolling about the toe, finish it by rolling
    // about the heel. During those two short intervals the supporting
    // edge cancels the actual stride travel, including on banked ground.
    static float Ramp(float x){
        x=Round.Clamp(x,0,1);
        return x*x*(3-2*x);
    }
    public void RollThrough(float amount){
        if(support||amount<=0)return;
        float push=1-Ramp((swing-.047f)/.097f);
        float strike=1-Ramp((1-swing-.023f)/.079f);
        float blend=amount*(push+strike);
        if(blend<=0)return;
        float rollUp=Ramp(swing/.077f);
        float rollDown=Ramp((1-swing)/.052f);
        float angle=push>0?-(.267f+.124f*energy)*rollUp:(.188f-.029f*energy)*rollDown;
        float weight=blend*(2-blend);
        roll+=(angle-roll)*weight;
        lift*=1-blend;
        travel+=(pivotTravel-travel)*blend;
        rock=push>0?blend:-blend;
    }

    static float Hermite(float a,float b,float da,float db,float t){
        return a+(b-a)*t*t*(3-2*t)+t*(1-t)*((1-t)*da-t*db);
    }
    public static FootCycle Sample(float phase,int leg,float length,float run,float crouch,float trim=0){
        float u=phase/6.2831853f+(leg>0?-.25f:.25f);
        u-=(float)Math.Floor(u+.5f);
        float effort=Round.Clamp((length-1.56f)/1.64f,0,1);
        float jog=(.46f*effort+.54f*run)*(1-.77f*crouch);
        float bound=Math.Min(length*.251f,(.324f+.019f*jog)*(1-.22f*crouch));
        // At a sprint the toe and heel already spend part of the swing
        // on the ground. Reserve this distance in the flat contact interval.
        float reserve=Ramp((length-2.45f)/1.95f)*(.079f-.105f*trim);
        float shortfall=bound*trim+reserve;
        bound-=shortfall;
        float half=bound/length;
        if(Math.Abs(u)<=half)return new FootCycle{support=true,travel=-u*length};
        float p=(u<0?u+1:u)-half;
        p/=1-2*half;
        float arc=length-2*bound;
        float back=-bound-.039f-.136f*jog-.47f*shortfall,front=bound+.036f+.101f*jog+.39f*shortfall;
        float z;
        if(p<.125f)z=Hermite(-bound,back,-arc*.125f,0,p/.125f);
        else if(p<.49f)z=Hermite(back,-.011f+.09f*jog,0,.64f+.23f*jog,(p-.125f)/.365f);
        else if(p<.885f)z=Hermite(-.011f+.09f*jog,front,.693f+.249f*jog,0,(p-.49f)/.395f);
        else z=Hermite(front,bound,0,-arc*.115f,(p-.885f)/.115f);
        float hump=(float)Math.Sin(Math.PI*p);
        float h=hump*(.133f+jog*(.277f+.111f*(float)Math.Sin(6.2831853f*p)))*(1-.3f*crouch);
        float pitch=hump*((.34f+.602f*jog)*(float)Math.Sin(4.46f*p-2.87f)-.145f-.1f*jog);
        // After the edge leaves the ground, decelerate the last bit of
        // tangential motion. Extrapolating the pivot unbounded pulls the shin
        // straight just before touchdown on a downhill run.
        float end=p<.5f?p:1-p;
        float fixedEdge=p<.5f?.047f:.023f;
        float width=p<.5f?.023f:.014f;
        float ease=Round.Clamp((end-fixedEdge)/width,0,1);
        end=Math.Min(end,fixedEdge)+width*ease*(1-.5f*ease);
        return new FootCycle{travel=z,lift=h,roll=pitch,swing=p,energy=jog,
            pivotTravel=(p<.5f?-1:1)*(bound+end*arc)};
    }
}
}
