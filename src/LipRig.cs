using System;
using System.Collections.Generic;

namespace Forge {
// Bind a sparse lower-face mask once for each head and detail level.
// The commissures, skin, stubble and chin move in the same local frame.
sealed class LipRig {
    struct Anchor {
        public int index;
        public float open,depth,corner,draw;
    }
    readonly Anchor[] anchors;
    static float Smooth(float a,float b,float x){
        float t=Round.Clamp((x-a)/(b-a),0,1);
        return t*t*(3-2*t);
    }
    public static bool Surface(float m)=>m>=217&&m<=219.25f;
    public static bool Tagged(float m)=>m>=112&&m<=114;
    // The fraction of 219 describes exposure of the mouth interior during a call.
    public static float Decode(float m,float speech)=>m==112?219+.25f*Round.Clamp(speech,0,1):217+(114-m);
    public LipRig(Vertex[] model){
        var bind=new List<Anchor>(model.Length/10);
        for(int i=0;i<model.Length;i++){
            ref Vertex a=ref model[i];
            bool lip=Tagged(a.mat);
            if(!lip && a.mat!=8 && a.mat!=18 && (a.mat<203||a.mat>206))continue;
            V p=a.p;
            float x=Math.Abs(p.x),h=p.y;
            if(h<.003f||h>.086f||p.z<.014f||x>.087f)continue;
            float jaw=Smooth(.014f,.114f,p.z)*(1-Smooth(.052f,.071f,h))*(1-Smooth(.054f,.087f,x));
            // Rotate around a point close to the auditory canal. Translation
            // along the tangent is sufficient at this small opening angle.
            float open=-.77f*jaw,depth=-(.113f-h)*5.38f*jaw;
            float corner=Smooth(.005f,.032f,x)*(1-Smooth(.033f,.056f,x))*
                (1-Smooth(.001f,.021f,Math.Abs(h-.061f)))*Smooth(.065f,.102f,p.z);
            float draw=corner*Math.Sign(p.x);
            if(lip){
                float u=Math.Abs(a.u*2-1);
                float seal=1-Smooth(0,1,u);
                // The two lips and their recessed contact strip have identical
                // edge coordinates and displacements. Their outer rims taper
                // back to the jaw and cheek weights at the surface of the skin.
                float attach=a.mat==112?1:1-Smooth(.024f,1,a.v);
                float layer=a.mat==114?1:a.mat==113?0:a.v;
                open+=(seal*(layer-.824f)-open)*attach;
                depth+=(seal*.266f-depth)*attach;
                corner+=(Smooth(.13f,1,u)-corner)*attach;
                draw=corner*Math.Sign(p.x);
            }
            if(jaw+corner<.0001f&&!lip)continue;
            bind.Add(new Anchor{index=i,open=open,depth=depth,corner=corner*(p.x>0?1:.81f),draw=draw});
        }
        anchors=bind.ToArray();
    }
    public void Pose(Vertex[] v,int start,V side,V up,V ahead,float speech,float effort,float breath,float focus,float lift){
        float gap=.000034f+.00535f*speech+.00131f*effort+(.000164f+.00067f*effort)*(.5f+.5f*breath);
        V chin=up*gap,roll=ahead*gap;
        V lip=up*(lift*.43f-.00108f*focus)+ahead*(.00023f*focus+.00039f*speech);
        V pull=side*(.00042f*focus-.00088f*speech);
        for(int i=0;i<anchors.Length;i++){
            ref Anchor a=ref anchors[i];
            v[start+a.index].p+=chin*a.open+roll*a.depth+lip*a.corner+pull*a.draw;
        }
    }
}

static partial class Checks {
    static void CheckLipRig(){
        // For every column test both welded edges, open and closed, against the
        // actual evaluated model. Cover near and intermediate vertex clustering.
        for(int kind=0;kind<4;kind++)for(int lod=0;lod<2;lod++){
            Vertex[] rest=lod==0?Models.Suit[kind+15]:Models.MidHead[kind];
            var rig=Models.Lips[kind+4*lod];
            var points=new int[49,4];
            int count=0,outward=0,chin=-1,bridge=-1;
            for(int i=0;i<rest.Length;i++){
                ref Vertex a=ref rest[i];
                if(a.mat==203+kind && Math.Abs(a.p.x)<.013f){
                    if(a.p.z>.104f&&a.p.y>.021f&&a.p.y<.042f)chin=i;
                    if(a.p.z>.109f&&a.p.y>.104f&&a.p.y<.12f)bridge=i;
                }
                if(!LipRig.Tagged(a.mat))continue;
                Assert(a.u>=0&&a.u<=1&&a.v>=0&&a.v<=1,"lip parameter limits");
                count++;if(a.n.z>.1f)outward++;
                int col=(int)Math.Round(a.u*48);
                if(a.v==0)points[col,a.mat==114?0:a.mat==113?1:2]=i+1;
                if(a.mat==112&&a.v==1)points[col,3]=i+1;
            }
            Assert(count==5760&&outward>count*.94f&&chin>=0&&bridge>=0,"lip topology "+kind+"/"+lod+" vertices "+count+" front "+outward);
            var posed=(Vertex[])rest.Clone();
            for(int step=0;step<4;step++){
                Array.Copy(rest,posed,rest.Length);
                rig.Pose(posed,0,V.X,V.Y,V.Z,step==1?1:0,step==2?1:0,1,step==3?1:0,.0012f);
                for(int j=0;j<49;j++){
                    V At(int row){int k=points[j,row];Assert(k>0,"missing lip column");return posed[k-1].p;}
                    V top=At(0),bottom=At(1);
                    Assert((top-At(3)).Length<.000004f && (bottom-At(2)).Length<.000004f,"lip contact continuity");
                    Assert(top.y>bottom.y&&top.y-bottom.y<.007f,"lip order");
                    if(j==24){
                        float gap=top.y-bottom.y;
                        Assert(step==1?gap>.0058f:step==2?gap>.0022f:gap<.00085f,"expression opening "+step+" "+gap);
                    }
                }
                if(step==1)Assert(rest[chin].p.y-posed[chin].p.y>.0032f,"chin articulation");
                Assert((posed[bridge].p-rest[bridge].p).Length<.000001f,"stationary nose");
            }
        }
    }
}
}
