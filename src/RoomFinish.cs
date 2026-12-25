using System;
namespace Forge {
partial class Port {
    // Coordinates belong to the individual panel, even on mirrored floor plans.
    void InteriorFace(V centre,V halfU,V halfV,V normal,int tint,int material){
        int first=map.count;
        map.Face(centre,halfU,halfV,normal,tint,material);
        for(int i=first;i<map.count;i++){
            V d=map.v[i].p-centre;
            map.v[i].u=.5f+.5f*V.Dot(d,halfU)/V.Dot(halfU,halfU);
            map.v[i].v=.5f+.5f*V.Dot(d,halfV)/V.Dot(halfV,halfV);
        }
    }
    void CeilingLamp(V bottom,float length,float width,bool across,int colour){
        V u=(across?V.X:V.Z)*(length*.5f),v=(across?V.Z:V.X)*(width*.5f);
        InteriorFace(bottom,u,v,V.Y*-1,colour,57);
        for(int s=-1;s<=1;s+=2)
            map.Face(bottom+v*s+V.Y*.031f,u,V.Y*.032f,v.Unit*s,0x394442,2);
    }
    // Reuse the underside of each structural slab. The half-open stairwell
    // keeps its real opening and all three slabs share one continuous grid.
    static readonly int[] ceilingTints={0xd7dfd9,0x998d74,0x93abb0,0x8e9595,0xa2a795,0xc7b99e};
    void Soffit(Pavilion b){
        int first=map.count-36;
        int kind=b.theme==0||b.theme==5?71:b.theme==2||b.theme==3?72:73;

        V tint=new Vertex(default,V.Y,ceilingTints[b.theme],kind).c;
        for(int j=first;j<map.count;j++){
            ref Vertex v=ref map.v[j];
            if(v.n.y>-.98f)continue;
            v.mat=kind;v.c=tint;
            v.u=(v.p.x-b.at.x)*b.sign;
            v.v=v.p.z-b.at.z;
        }
    }
    internal static V Diffuser(Pavilion b,int level,int side){
        float centre=(b.D+(b.Upper?4.5f:5.32f))*.5f;
        return b.P(b.Upper?-4.14f:-3.43f,level*Pavilion.Rise+3.048f,side*(centre+1.19f));
    }
    void Duct(Pavilion b,int level,int side){
        V p=Diffuser(b,level,side);
        // Lower lip and inset grille are a single solid. The face occupies
        // the real bottom of the casing so shots cannot pass through it.
        Wall(p.x,p.y,p.z,1.12f,.15f,.586f,0x414c4f,2);
        V c=p-V.Y*.075f;
        for(int i=map.count-36;i<map.count;i++){
            ref Vertex v=ref map.v[i];
            if(v.n.y>-.98f)continue;
            v.u=(v.p.x-c.x)/1.12f+.5f;
            v.v=(v.p.z-c.z)/.586f+.5f;
            v.mat=74;
        }
        for(int j=-1;j<=1;j+=2)
            map.Box(p.x+j*.423f,p.y-.087f,p.z,.022f,.026f,.548f,0x98a19c,2);
    }
    void DressedBed(V centre,int sign,int q){
        // Soft rolled edges and irregular creases over the existing bed collider.
        V At(float u,float y,float z)=>centre+new V(u*sign,y,z*q);
        const int N=12,K=6;
        for(int part=0;part<=1;part++){
            bool blanket=part==0;
            V Corner(int i,int j){
                float a=i*2f/N-1,b=j*2f/K-1;
                float fold=.014f*(float)Math.Sin(9*a+b*1.67f)+.007f*(float)Math.Cos(13*a-5*b);
                if(blanket){
                    float end=(float)Math.Pow(Math.Abs(a),8);
                    return At(.608f*a,.865f+fold-.187f*end-.018f*b*b,.333f+.586f*b+.033f*(float)Math.Cos(a*8+b));
                }
                return At(a*(.48f-.052f*b*b),.811f+.151f*(1-.83f*a*a)*(1-.83f*b*b)+fold*.39f,-.767f+b*(.286f-.034f*a*a));
            }
            void Surface(V a,V b,V c,int col){
                V n=V.Cross(b-a,c-a).Unit;
                if(n.y<0)n=n*-1;
                map.Tri(a,b,c,n,col,58);
            }
            for(int j=0;j<K;j++)for(int i=0;i<N;i++){
                V a=Corner(i,j),b=Corner(i+1,j),c=Corner(i,j+1),d=Corner(i+1,j+1);
                int col=blanket?(j==0?0x699b94:0x477f7b):0xe0e0cd;
                Surface(a,c,b,col);Surface(c,d,b,col);
            }
        }
    }
    void WorkBay(Pavilion b,int level,int q,float y,float z,bool supply){
        AddWindowBay(b,level,q,supply);
        float end=b.Upper?4.5f:5.32f,near=b.Upper?-2.51f:-1.68f;
        float width=b.W+near;
        V At(float x,float h,float t)=>b.P(x,y+h,t);
        int colour=b.theme==0?0x6d968e:b.theme==2?0x486675:b.theme==3?0xa58649:b.theme==4?0x607d65:0x836d5a;
        // Wainscoting, channel rail, coving and a recessed ceiling air return.
        float cx=(near-b.W)*.5f;
        V side=V.Z*q,along=V.X*b.sign;
        for(int i=0;i<3;i++){
            float h=i==0?.095f:i==1?.514f:2.957f;
            float half=i==0?.074f:i==1?.339f:.088f;
            InteriorFace(At(cx,h,q*(end+.102f)),along*(width*.49f),V.Y*half,side,
                i==0?0x324549:i==1?colour:0x687773,i==1?59:2);
        }
        float offset=-q*(supply?1.45f:1.25f);
        InteriorFace(At(near-1.13f,3.079f,z+offset),V.Z*.676f,V.X*.343f,V.Y*-1,0x697976,60);
        // Thin cable tray along the window and contrasting task-light housings.
        float wall=b.D-.44f;
        for(int i=0;i<2;i++)
            map.Line(At(near-.31f,2.641f+i*.132f,q*wall),At(-b.W+.27f,2.641f+i*.132f,q*wall),.031f,i==0?0x38464a:colour,2);
        float boxX=b.Upper?-4.41f:-3.679f;
        int white=b.theme==1||b.theme==5?0xffe0aa:0xcadfdc;
        CeilingLamp(At(boxX,2.891f,z),1.63f,.224f,false,white);
        CeilingLamp(At(-b.W+1.68f,2.981f,z),2.04f,.312f,true,white);
    }
}
}
