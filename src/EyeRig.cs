using System;
namespace Forge {
// Vertices on the corneal surface describe the visible aperture. UVs are
// measured in iris radii after the blink, never stretched across the eyelid.
static class EyeRig {
    static readonly float[] opening={4.21f,4.04f,4.35f,3.82f};
    static readonly V[] pigment={new V(.35f,.293f,.181f),new V(.34f,.216f,.133f),new V(.245f,.161f,.105f),new V(.303f,.345f,.30f)};
    public static bool Cornea(float mat)=>mat>=212&&mat<=215;
    public static void Bind(ref Vertex v,int kind){
        float s=Math.Sign(v.p.x);
        float t=Round.Clamp((Math.Abs(v.p.x)-.022f)/.036f,0,1);
        float arc=(float)Math.Sin(Math.PI*t);
        float line=134.81f+(1.22f+.17f*s)*t+.72f*arc+.26f*(float)Math.Sin(2*Math.PI*t)+.14f*s;
        float join=line-1.76f*arc;
        float y=v.p.y*1000;
        if(v.mat==136){
            v.u=(join-y)*.001f;v.v=-.00162f;
            v.c=pigment[kind];
            return;
        }
        float edge=opening[kind]*(float)Math.Pow(arc,.78)*(1.104f-.203f*t);
        bool upper=v.mat==40 || y>line+.25f;
        float margin=line+(upper?edge:-edge);
        float w=1;
        if(v.mat==178){
            float span=.54f+(upper?6.85f:5.65f)*(float)Math.Pow(arc,.66);
            w=1-Round.Clamp((Math.Abs(y-line)-edge+.22f*(float)Math.Pow(arc,.66))/span,0,1);
        }
        v.u=(join-margin)*.001f*w;
        v.v=(upper?-.00022f:.00025f)*w;
    }
    struct Sample {
        public V normal,tone;
        public float weight;
    }
    // Accumulate the front of the sculpt in a temporary 4 mm grid. Fade the
    // outer edges of the overlapping lid and fold meshes into its lighting,
    // keeping each inner wet rim, lash and tear duct independent.
    public static void FitEdges(Vertex[] head,int kind){
        const int size=48;
        var field=new Sample[size*size];
        for(int pass=0;pass<2;pass++){
            for(int i=0;i<head.Length;i++){
                ref Vertex v=ref head[i];
                if(pass==0?v.mat!=203+kind:v.mat!=178&&v.mat!=18)continue;
                V p=v.p;
                if(Math.Abs(p.x)>.081f||p.y<.038f||p.y>.182f||p.z<.052f)continue;
                float x=p.x*250+24,y=p.y*250-7;
                int ix=(int)x,iy=(int)y;
                Sample below=default;
                for(int j=iy;j<=iy+1;j++)for(int k=ix;k<=ix+1;k++){
                    float w=(1-Math.Abs(x-k))*(1-Math.Abs(y-j));
                    ref Sample cell=ref field[size*j+k];
                    if(pass==0){
                        cell.normal+=v.n*w;cell.tone+=v.c*w;cell.weight+=w;
                    }else if(cell.weight>.0001f){
                        float t=w/cell.weight;
                        below.normal+=cell.normal*t;below.tone+=cell.tone*t;below.weight+=w;
                    }
                }
                if(pass==0||below.weight<.36f||below.normal.Length<.16f)continue;
                bool fan=v.mat==178;
                float roll=fan?Round.Clamp(Math.Abs(v.v)/(v.v<0?.00022f:.00025f),0,1):0;
                float shade=fan?.96f-.764f*roll:.54f;
                float blend=fan?.956f-.777f*roll:.51f;
                v.n=(v.n*(1-blend)+below.normal.Unit*blend).Unit;
                v.c=v.c*(1-shade)+below.tone*(shade/below.weight);
                if(!fan){
                    v.u=(float)Math.Atan2(p.x,p.z)*.106f;
                    v.v=p.y;
                }
            }
        }
    }
    public static void Animate(ref Vertex v,V p,V vertical,V forward,int kind,int tag,float close,float glance,float dip){
        float dy=v.u*close;
        v.p+=vertical*dy+forward*(v.v*close);
        if(tag==4){
            v.u=(p.x-Math.Sign(p.x)*.03932f-glance)/.00686f;
            v.v=(p.y+dy-.13642f-Math.Sign(p.x)*.00014f-dip)/.00686f;
            v.mat=212+kind;
        }else{
            v.u=p.x;v.v=p.y+dy;
        }
    }
    public static V Preview(Vertex v){
        float d=v.u*v.u+v.v*v.v;
        if(d>1)return new V(.615f,.574f,.52f);
        if(d<.212f)return new V(.071f,.052f,.04f);
        return v.c*(d>.8f?.57f:.94f);
    }
}
static partial class Checks {
    static void CheckLids(){
        for(int kind=0;kind<4;kind++){
            int count=0;
            foreach(var a in Models.Suit[15+kind]){
                if(a.mat==178){
                    Assert(Math.Abs(a.n.Length-1)<.005f&&a.c.x>=0&&a.c.x<=1.1f,"socket blend "+kind);
                }
                if(a.mat!=136)continue;
                count++;
                var open=a;var partial=a;var shut=a;
                EyeRig.Animate(ref open,a.p,V.Y,V.Z,kind,4,0,0,0);
                EyeRig.Animate(ref partial,a.p,V.Y,V.Z,kind,4,.48f,.0012f,0);
                EyeRig.Animate(ref shut,a.p,V.Y,V.Z,kind,4,1,0,0);
                Assert(EyeRig.Cornea(open.mat)&&Math.Abs(partial.u-open.u+.0012f/.00686f)<.0001f,"iris motion");
                Assert(Math.Abs((partial.v-open.v)*.00686f-(partial.p.y-open.p.y))<.00001f,"iris radius through blink");
                Assert(shut.p.y>.132f&&shut.p.y<.137f&&shut.p.z<a.p.z,"eyelid closure");
            }
            Assert(count>3000&&Array.Exists(Models.MidHead[kind],v=>v.mat==178),"wrapped eyelid coverage");
        }
    }
}
}
