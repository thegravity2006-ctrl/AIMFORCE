using System;
namespace Forge {
static partial class SupplyCases {
    // Build only on first sight. The same small prop appears on a shelf, in a
    // searched bag and on the ground. Scale and the base tray belong to the caller.
    static readonly Vertex[][] equipment=new Vertex[65][];
    static void Equipment(Mesh target,V at,int k,float size){
        if(equipment[k]==null)equipment[k]=BuildEquipment(k);
        target.Model(equipment[k],at,V.X,V.Y,V.Z,size);
    }
    static Vertex[] BuildEquipment(int k){
        var m=new Mesh();
        const int metal=0x8c978f,dark=0x182227,edge=0x414c4e,ivory=0xeee8ce;
        int rank=Round.Grade(k),tint=Round.Grades[rank];
        int tier=k<39?k-35:k<52?k-48:Cargo.Tier(k);
        int cloth=tier==1?0x6d705a:tier==2?0x4d706d:0x8b7551;
        int web=tier==1?0x454b37:tier==2?0x253b42:0x453c2e;
        V P(float x,float y,float z)=>new V(x,y,z);
        void B(float x,float y,float z,float w,float h,float d,int c,int mat=2){
            m.Box(x,y,z,w,h,d,c,mat);
        }
        void L(float x,float y,float z,float u,float v,float w,float r,int c,int mat=8){
            m.Line(P(x,y,z),P(u,v,w),r,c,mat);
        }
        void Patch(float x,float h,float z,float w,float height,int c){
            B(x,h,z,w,height,.009f,dark);
            float step=w/(tier+1);
            for(int j=0;j<tier;j++)B(x+(j-(tier-1)*.5f)*step,h,z-.006f,step*.58f,height*.66f,.006f,c,4);
        }
        // Bevelled canvas volumes with separate base, side and rim colours.
        void Pad(float x,float y,float z,float w,float h,float d,int c,int mat=8){
            V Corner(int i,int ring){
                float trim=Math.Min(w,Math.Min(d,h))*.122f;
                float side=(ring==0||ring==3)?trim:0;
                float a=w*.5f-side,b=d*.5f-side;
                float y0=y+(ring<2?-1:1)*(h*.5f-(ring==0||ring==3?0:trim));
                float sx=(i==1||i==2||i==3||i==4)?1:-1,sz=(i<=2||i==7)?-1:1;
                return P(x+sx*(a-(i%4<2?trim:0)),y0,z+sz*(b-(i%4>=2?trim:0)));
            }
            for(int j=0;j<8;j++){
                int next=(j+1)%8;
                for(int i=0;i<3;i++){
                    V a=Corner(j,i),b=Corner(next,i),p=Corner(next,i+1),q=Corner(j,i+1);
                    V n=V.Cross(q-a,b-a).Unit;
                    m.Tri(a,q,p,n,c,mat);m.Tri(a,p,b,n,c,mat);
                }
                m.Tri(P(x,y+h*.5f,z),Corner(next,3),Corner(j,3),V.Y,c,mat);
                m.Tri(P(x,y-h*.5f,z),Corner(j,0),Corner(next,0),V.Y*-1,web,mat);
            }
        }
        void Handle(float y,float z,float w){
            for(int j=-1;j<=1;j+=2)L(j*w,y,z,j*(w-.015f),y+.036f,z,.009f,dark);
            L(-w+.012f,y+.036f,z,w-.012f,y+.036f,z,.01f,web);
        }
        if(k<39){
            int band=Profile.CardColors[k-36];
            Pad(0,.032f,0,.336f,.034f,.221f,dark,2);
            B(0,.051f,0,.319f,.005f,.21f,ivory);
            B(0,.055f,.053f,.318f,.004f,.071f,band,4);
            B(-.102f,.056f,-.039f,.055f,.005f,.041f,0xc7974a);
            B(-.102f,.06f,-.039f,.063f,.003f,.004f,web);
            for(int j=0;j<8;j++)B(.011f+j*.014f,.057f,-.04f,.005f+.002f*(j%3),.004f,.058f,ink);
            for(int j=0;j<tier;j++)B(-.127f+j*.029f,.059f,.052f,.017f,.006f,.045f,ink);
            Patch(0,.033f,-.113f,.119f,.024f,band);
        }else if(k<52){
            Pad(0,.085f,0,.308f,.143f,.204f,cloth,2);
            Pad(0,.17f,0,.329f,.043f,.226f,web,2);
            B(0,.15f,0,.327f,.01f,.222f,dark);
            Handle(.195f,.019f,.081f);
            for(int s=-1;s<=1;s+=2){
                B(s*.118f,.098f,0,.032f,.181f,.232f,edge);
                B(s*.118f,.149f,-.12f,.04f,.061f,.014f,metal);
                B(s*.118f,.152f,-.129f,.028f,.018f,.007f,dark);
                B(s*.144f,.188f,.017f,.021f,.012f,.178f,tint);
            }
            Patch(0,.094f,-.105f,.143f,.071f,tint);
            for(int j=0;j<tier;j++)B((j-(tier-1)*.5f)*.033f,.196f,-.064f,.021f,.006f,.038f,tint,4);
        }else if(k==56){
            Pad(0,.076f,0,.308f,.132f,.233f,0x9c3536);
            B(0,.101f,0,.312f,.013f,.237f,ink,8);
            Handle(.143f,.073f,.066f);
            for(int s=-1;s<=1;s+=2)B(s*.104f,.083f,0,.038f,.143f,.241f,web,8);
            B(0,.146f,-.013f,.14f,.005f,.037f,white);
            B(0,.147f,-.013f,.037f,.005f,.14f,white);
            B(0,.075f,-.122f,.03f,.088f,.009f,white);
            B(0,.076f,-.123f,.088f,.03f,.009f,white);
        }else if(Cargo.Slot(k)==0){
            float h=.238f+.034f*tier;
            Pad(0,.013f+h*.5f,.018f,.264f,h,.187f,cloth);
            Pad(0,h+.016f,.014f,.277f,.062f,.203f,web);
            Pad(0,.111f,-.103f,.238f,.169f,.097f,cloth);
            Handle(h+.043f,.016f,.063f);
            for(int s=-1;s<=1;s+=2){
                Pad(.157f*s,.107f,.021f,.065f,.171f,.151f,web);
                B(.159f*s,.148f,.021f,.066f,.016f,.153f,edge,8);
                L(.083f*s,h+.022f,.097f,.093f*s,h*.6f,.153f,.017f,web);
                L(.093f*s,h*.6f,.153f,.086f*s,.038f,.101f,.017f,web);
                B(s*.083f,.134f,-.153f,.03f,.116f,.009f,web,8);
                B(s*.083f,.152f,-.161f,.035f,.039f,.013f,dark);
                B(s*.083f,.152f,-.169f,.024f,.01f,.004f,metal);
            }
            for(int j=0;j<3;j++)B(0,.052f+j*.023f,-.153f,.216f,.013f,.009f,web,8);
            Patch(0,h-.058f,-.081f,.111f,.048f,tint);
        }else if(Cargo.Slot(k)==1||Cargo.Slot(k)==2){
            bool rig=Cargo.Slot(k)==1;
            float h=rig?.148f:.237f;
            Pad(0,.014f+h*.5f,.013f,.292f,h,.128f,web);
            for(int s=-1;s<=1;s+=2){
                float u=.099f*s;
                L(u,h,-.024f,u*.93f,h+.079f,-.002f,.022f,cloth);
                L(u*.93f,h+.079f,-.002f,u,h+.031f,.099f,.022f,cloth);
                L(u,h+.031f,.099f,u,h-.022f,.036f,.022f,web);
                B(u,h+.035f,-.046f,.054f,.024f,.017f,edge);
                for(int j=-1;j<=1;j++)B(s*.156f,.088f+.036f*j,.016f,.057f,.026f,.108f,cloth,8);
            }
            if(rig){
                for(int j=-2;j<=2;j++){
                    float u=j*.065f;
                    Pad(u,.085f,-.078f,.061f,.136f,.084f,cloth);
                    B(u,.129f,-.117f,.06f,.049f,.021f,web,8);
                    B(u,.102f,-.132f,.02f,.042f,.013f,dark);
                }
                Patch(0,.058f,-.126f,.055f,.031f,tint);
            }else{
                Pad(0,.125f,-.071f,.235f,.216f,.068f,cloth);
                for(int j=0;j<4;j++){
                    B(0,.051f+j*.028f,-.111f,.227f,.019f,.009f,web,8);
                    for(int s=-1;s<=1;s++)B(.063f*s,.05f+j*.028f,-.116f,.009f,.019f,.005f,metal,8);
                }
                Patch(0,.195f,-.111f,.124f,.047f,tint);
            }
        }else{
            // A layered dome, overhanging brow and raised ear cups.
            V Dome(int side,int ring){
                float a=side*.31415927f,b=ring*.2244f,r=C(b);
                return P(.145f*C(a)*r,.083f+.143f*S(b),.154f*S(a)*r);
            }
            for(int j=0;j<20;j++){
                for(int i=0;i<7;i++){
                    V a=Dome(j,i),b=Dome(j+1,i),p=Dome(j,i+1),q=Dome(j+1,i+1);
                    V n=V.Cross(p-a,b-a).Unit;
                    if(i<6)m.Tri(a,p,q,n,cloth,8);m.Tri(a,q,b,n,cloth,8);
                }
                m.Line(Dome(j,0),Dome(j+1,0),.011f,dark);
            }
            for(int s=-1;s<=1;s+=2){
                Pad(.134f*s,.076f,.012f,.045f,.124f,.132f,edge,2);
                m.Disc(P(.16f*s,.076f,.012f),V.X*s,.039f,web,2,14);
                m.Disc(P(.161f*s,.076f,.012f),V.X*s,.012f,metal,2,10);
                L(.103f*s,.126f,-.099f,.136f*s,.096f,.094f,.012f,web);
            }
            Pad(0,.087f,-.121f,.228f,.036f,.078f,dark,2);
            Patch(0,.13f,-.143f,.1f,.049f,tint);
            Pad(0,.044f,.062f,.237f,.069f,.127f,web);
        }
        var vertices=new Vertex[m.count];Array.Copy(m.v,vertices,m.count);return vertices;
    }
}
}
