using System;
namespace Forge {
static partial class SupplyCases {
    static void Recovery(Mesh m,V p,bool elite,bool stairs,bool used,float t,float dist,int item,bool longStep){
        if(used&&dist>18)return;
        int accent=used?0x556563:elite?0xffb737:0x5bdbc9;
        int paint=elite?0x2a333e:0x66715d,edge=elite?0x485269:0x37463c;
        float half=elite?.508f:.391f,depth=elite?.307f:.246f,top=elite?.414f:.32f;
        V X=stairs?V.Z:V.X,Z=stairs?V.X*-.42f:longStep?V.Z*.42f:V.Z,Y=V.Y;
        void B(float x,float y,float z,float w,float h,float d,int c,int mat=2){
            m.Block(p+X*x+Y*y+Z*z,X*(w*.5f),Y*(h*.5f),Z*(d*.5f),c,mat);
        }
        B(0,.047f,0,2*half,.081f,2*depth,ink);
        if(dist>29){
            B(0,top*.52f,0,half*2,top,depth*2,paint);
            B(0,top,0,half*2,.061f,depth*2,accent,4);return;
        }
        B(0,.098f,0,half*1.91f,.061f,depth*1.89f,0x151b1e,8);
        for(int side=-1;side<=1;side+=2){
            B(side*(half-.021f),top*.55f,0,.042f,top*.91f,2*depth,paint);
            B(0,top*.55f,side*(depth-.021f),half*2,top*.91f,.042f,paint);
            B(0,top-.015f,depth*side,half*2,.024f,.021f,edge);
            for(int end=-1;end<=1;end+=2){
                B(end*(half-.052f),top*.54f,side*depth,.087f,top*.96f,.038f,ink);
                B(end*(half-.052f),.065f,side*depth,.115f,.064f,.055f,edge);
                B(end*half*.61f,top*.69f,side*(depth+.006f),.086f,top*.42f,.036f,edge);
                B(end*half*.61f,top*.78f,side*(depth+.027f),.061f,.045f,.016f,steel);
                B(end*half*.61f,top*.94f,side*(depth+.033f),.041f,.018f,.008f,accent,4);
            }
            B(0,top*.57f,side*(depth+.012f),.25f,.14f,.024f,ink);
            B(0,top*.63f,side*(depth+.027f),.195f,.033f,.012f,accent,4);
            for(int i=0;i<(elite?3:1);i++)B((i-(elite?1:0))*.05f,top*.475f,side*(depth+.027f),.031f,.019f,.009f,white);
            B(side*half,top*.54f,0,.044f,.11f,.22f,ink);
            B(side*(half+.019f),top*.63f,0,.047f,.033f,.185f,steel);
        }
        float open=used?1:Ease(t/.48f);
        if(!elite){
            V axis=Y*C(open*1.73f)+Z*S(open*1.73f),span=Z*C(open*1.73f)-Y*S(open*1.73f);
            V centre=p+Y*top+Z*depth-span*depth;
            m.Block(centre,X*half,axis*.04f,span*depth,paint,2);
            for(int j=-1;j<=1;j+=2){
                V rib=centre+X*(j*half*.59f);
                m.Block(rib+axis*.042f,X*.034f,axis*.012f,span*depth,edge,8);
                m.Block(rib-axis*.042f,X*.015f,axis*.009f,span*(depth*.8f),steel,2);
            }
            m.Block(centre+axis*.043f,X*.093f,axis*.006f,span*.087f,ink,2);
            m.Block(centre+axis*.052f,X*.064f,axis*.005f,span*.022f,accent,4);
        }else{
            for(int s=-1;s<=1;s+=2){
                V axis=Y*C(open*1.66f)+X*(s*S(open*1.66f)),span=X*(s*C(open*1.66f))-Y*S(open*1.66f);
                V centre=p+Y*top+X*(s*half)-span*(half*.5f);
                m.Block(centre,span*(half*.503f),axis*.047f,Z*depth,edge,2);
                m.Block(centre+axis*.049f,span*(half*.427f),axis*.011f,Z*(depth*.88f),paint,2);
                m.Block(centre+axis*.064f-span*.19f,span*.022f,axis*.009f,Z*(depth*.78f),accent,4);
                for(int i=-2;i<=2;i++)m.Block(centre+axis*.065f+Z*(i*.079f),span*.11f,axis*.009f,Z*.012f,ink,2);
                m.Block(centre-axis*.053f,span*.18f,axis*.009f,Z*.234f,ink,8);
                m.Block(centre-axis*.068f,span*.13f,axis*.004f,Z*.014f,accent,4);
                B(0,top*.37f,s*depth*.41f,.88f,.05f,.025f,steel);
            }
        }
        if(!used&&open>.24f&&item>=0)Display(m,p+Y*(.17f+open*.245f),item,elite?1:.82f);
    }
}
}
