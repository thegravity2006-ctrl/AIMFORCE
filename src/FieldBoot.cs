using System;
namespace Forge {
static class FieldBoot {
    // The sole belongs to the ankle frame. The top of the gaiter belongs
    // to the shin. Transport the foot's side axis to preserve its toe-out.
    public static void Draw(Mesh m,Vertex[] shoe,V at,V ax,V toe,V knee,bool trim){
        V normal=V.Cross(toe,ax),shin=(knee-at).Unit;
        V across=(ax-shin*V.Dot(shin,ax)).Unit;
        V ahead=V.Cross(across,shin);
        int start=m.count;
        m.Model(shoe,at,ax,normal,toe,1);
        if(trim)m.Model(Details,at,ax,normal,toe,1);
        V dx=across-ax,dy=shin-normal,dz=ahead-toe;
        for(int i=start;i<m.count;i++){
            Vertex p=i-start<shoe.Length?shoe[i-start]:Details[i-start-shoe.Length];
            if(p.p.y<=.004f)continue;
            float t=Round.Clamp((p.p.y-.004f)/.097f,0,1);
            float w=t*t*(3-2*t);
            ref Vertex v=ref m.v[i];
            v.p+=(dx*p.p.x+dy*p.p.y+dz*p.p.z)*w;
            v.n=(v.n+(dx*p.n.x+dy*p.n.y+dz*p.n.z)*w).Unit;
        }
    }
    static readonly Vertex[] Details=Build();
    static Vertex[] Build(){
        const int welt=0x5d5646,leather=0x302f29,stitch=0x998863,canvas=0x50513f,tab=0x292e2a;
        Mesh m=new Mesh();
        // Match the 14-section outsole on the original boot.
        V Rim(int i,float height,float expansion){
            float Power(double a)=>(float)(Math.Sign(a)*Math.Pow(Math.Abs(a),.61));
            double q=i*Math.PI/7;
            return new V(.077f*Power(Math.Cos(q))*expansion,height,.065f+.155f*Power(Math.Sin(q))*expansion);
        }
        for(int i=0;i<14;i++){
            V a=Rim(i,-.064f,1.009f),b=Rim(i+1,-.064f,1.009f);
            m.Line(a,b,.005f,welt,8);
            m.Line(a+V.Y*.006f,b+V.Y*.006f,.0023f,leather,8);
            for(int j=0;j<3;j++){
                V p=Rim(i,-.066f,1.036f),step=(Rim(i+1,-.066f,1.036f)-p)*(1f/3);
                m.Line(p+step*(j+.12f),p+step*(j+.75f),.00114f,stitch,8);
            }
        }
        for(int side=-1;side<=1;side+=2){
            V P(float x,float h,float z)=>new V(x*side,h,z);
            // Curved quarter reinforcement, eyelets and heel counter.
            m.Line(P(.067f,-.049f,-.025f),P(.074f,-.022f,.052f),.009f,leather,8);
            m.Line(P(.074f,-.022f,.052f),P(.063f,.029f,.071f),.009f,leather,8);
            m.Line(P(.066f,.005f,.031f),P(.071f,-.042f,.091f),.006f,canvas,8);
            m.Line(P(.068f,-.047f,-.009f),P(.066f,.032f,-.029f),.009f,canvas,8);
            m.Line(P(.069f,.037f,-.027f),P(.068f,.032f,.012f),.012f,tab,8);
            for(int j=0;j<3;j++){
                float h=.014f+j*.015f;
                V stud=P(.061f-j*.003f,h,.099f-j*.013f);
                V face=P(.8f,0,.6f);
                m.Line(stud-face*.013f,stud,.009f,leather,8);
                m.Disc(stud+face*.002f,face,.0066f,stitch,2,8,.003f);
            }
            m.Box(side*.076f,.094f,0,.009f,.036f,.058f,leather,8);
            m.Box(side*.081f,.094f,0,.004f,.022f,.041f,welt,8);
            m.Box(side*.084f,.094f,0,.003f,.01f,.027f,tab,8);
        }
        m.Box(0,.122f,-.082f,.032f,.062f,.011f,canvas,9);
        m.Box(0,.15f,-.084f,.035f,.011f,.021f,leather,8);
        Array.Resize(ref m.v,m.count);
        return m.v;
    }
}
}
