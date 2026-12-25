using System;

namespace Forge {
partial class Round {
    public LoadResponse carry;
}
// A damped suspension in world space. Only the movement simulation updates
// it, so opening a preview or drawing a second camera cannot advance a pose.
struct LoadResponse {
    V velocity,drive;
    public V offset;
    public void Advance(Round r,V before,float phase,float dt,float impact){
        if(dt<=0)return;
        V travel=r.pos-before;
        travel.y=0;
        if(dt>.21f||travel.Length>2.14f){this=default;return;}
        V next=travel*(1/(9.55f*dt));
        if(next.Length>1)next=next.Unit;
        // Changes of velocity move the carried mass in the opposite direction.
        velocity-=(next-drive)*.68f;
        drive=next;
        velocity.y-=Round.Clamp(impact*.092f,0,.91f);
        V side=new V((float)Math.Cos(r.BodyYaw),0,-(float)Math.Sin(r.BodyYaw));
        float power=r.grounded?r.motion*next.Length*(1-.49f*r.duck):0;
        float run=r.runBlend;
        float advance=r.step-phase;
        if(advance<0)advance+=6.2831853f;
        // Integrate the damped oscillator analytically for a piecewise constant
        // force. Subdivide by cadence to preserve the phase across slow frames.
        int count=Math.Max(1,(int)Math.Ceiling(dt*120));
        float h=dt/count;
        const float decay=18,omega=24;
        float a=(float)Math.Exp(-decay*h),c=a*(float)Math.Cos(omega*h),s=a*(float)Math.Sin(omega*h)/omega;
        for(int i=0;i<count;i++){
            float t=phase+advance*((i+.5f)/count);
            V force=side*((.0054f+.0046f*run)*(float)Math.Sin(t-.22f)*power)
                +V.Y*((.009f+.0115f*run)*(float)Math.Cos(2*t-.07f)*power);
            V d=offset-force;
            offset=force+d*(c+decay*s)+velocity*s;
            velocity=velocity*(c-decay*s)-d*((decay*decay+omega*omega)*s);
        }
        if(offset.Length>.032f)offset=offset.Unit*.032f;
    }
    public V Local(float yaw){
        float c=(float)Math.Cos(yaw),s=(float)Math.Sin(yaw);
        return new V(c*offset.x-s*offset.z,offset.y,s*offset.x+c*offset.z);
    }
}

struct LoadFrame {
    public V origin,x,y,z,shift;
    public V Point(V local)=>origin+x*local.x+y*local.y+z*local.z;
    public static LoadFrame Mount(V hip,V side,V up,V front,V lag,int grade){
        float width=grade==1?.789f:grade==2?1:1.097f;
        float height=grade==1?.775f:grade==2?1:1.085f;
        float depth=grade==1?.737f:grade==2?1:1.174f;
        // The top stays against the shoulder yoke. The lower bag moves in
        // a short arc, not a translation through the spine or collar.
        lag*=grade==1?.71f:grade==3?1.13f:1;
        float tilt=Round.Clamp(-lag.y*1.08f+lag.z*1.67f,-.044f,.022f);
        float roll=Round.Clamp(2.41f*lag.x,-.049f,.049f);
        V lateral=(side+up*roll).Unit;
        V normal=(front+up*tilt-side*(tilt*roll)).Unit;
        V upright=V.Cross(normal,lateral).Unit;
        V displacement=side*(.31f*lag.x)+up*(.66f*lag.y)+front*(.24f*lag.z-Math.Abs(lag.y)*.13f);
        V mount=hip+up*.433f-front*.139f+displacement;
        return new LoadFrame{x=lateral*width,y=upright*height,z=normal*depth,shift=displacement,
            origin=mount-upright*(.433f*height)+normal*(.139f*depth)};
    }
}

static class FieldCloth {
    static float Fade(float t){t=Round.Clamp(t,0,1);return t*t*(3-2*t);}
    // Belt and hip pouches follow the legs, the shoulder yoke follows the
    // upper spine. Interpolate in between, with a rigid band for the belt.
    public static void Jacket(Mesh mesh,Vertex[] source,V hip,V rib,V up,V front,float twist,float drop){
        int start=mesh.count;
        mesh.Model(source,hip,rib,up,front,1);
        twist=Round.Clamp(twist,-.34f,.34f);
        if(Math.Abs(twist)+Math.Abs(drop)<.0001f)return;
        V x=(rib*(float)Math.Cos(twist)-front*(float)Math.Sin(twist)+up*drop).Unit;
        V z=V.Cross(x,up).Unit;
        V dx=x-rib,dy=V.Cross(z,x)-up,dz=z-front;
        for(int i=0;i<source.Length;i++){
            V p=source[i].p;
            if(p.y>.316f)continue;
            float w=1-Fade((p.y-.103f)/.213f);
            ref Vertex v=ref mesh.v[start+i];
            V n=source[i].n;
            v.p+=(dx*p.x+dy*p.y+dz*p.z)*w;
            v.n=(v.n+(dx*n.x+dy*n.y+dz*n.z)*w).Unit;
        }
    }
    public static void Cowl(Mesh m,Vertex[] hood,V hip,V rib,V up,V front,V lag,float sway){
        V x=(rib+up*(lag.x*1.14f+sway)).Unit;
        V z=(front+up*(lag.y*1.45f-.66f*lag.z)).Unit;
        V y=V.Cross(z,x).Unit;z=V.Cross(x,y);
        V neck=hip+up*(.48f+.13f*lag.y)-front*(.112f-.17f*lag.z)+rib*(.145f*lag.x);
        m.Model(hood,neck,x,y,z,1);
    }
    public static void Straps(Mesh m,Vertex[] straps,V hip,V rib,V up,V front,V shift,V shoulder){
        int start=m.count;
        m.Model(straps,hip,rib,up,front,1);
        if(shift.Length+shoulder.Length<.0001f)return;
        for(int i=0;i<straps.Length;i++){
            V p=straps[i].p;
            float top=Fade((p.y-.21f)/.243f);
            float pull=Fade((.132f-p.z)/.231f);
            m.v[start+i].p+=(shift*pull+shoulder*(Math.Sign(p.x)*.46f))*top;
        }
    }
    // Flex the soft part of each sleeve towards the elbow crease. Hard
    // plates, watch, wrist seal and the actual grip remain on the bones.
    public static void Sleeve(Mesh m,Vertex[] source,int start,V along,V bend,float flex,bool lower){
        if(flex<.001f)return;
        for(int i=0;i<source.Length;i++){
            if(source[i].mat!=9)continue;
            float d=lower?-source[i].p.y:.30f+source[i].p.y;
            if(d<0||d>.184f)continue;
            ref Vertex v=ref m.v[start+i];
            float w=Fade(d/.054f)*(1-Fade((d-.058f)/.126f))*flex;
            float inner=V.Dot(bend,v.n);
            float fold=(float)Math.Sin((d-.024f)*102);
            v.p+=(along*(.011f*inner)+v.n*(.0054f*fold))*w;
            v.n=(v.n-along*(.318f*w*(float)Math.Cos((d-.024f)*102))).Unit;
        }
    }
}
}
