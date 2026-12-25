using System;
using System.Collections.Generic;

namespace Forge {
// Coordinates in metres on the worktop. +Z is always the aisle, X is mirrored
// with the annex. Only load-bearing parts enter the permanent map and collision.
sealed class BenchRig {
    internal const float W=3.09f,D=1.25f,H=1.0475f;
    internal static readonly BenchRig[] All={new BenchRig(0),new BenchRig(1),new BenchRig(2),new BenchRig(3),new BenchRig(4),new BenchRig(5)};
    internal readonly Vertex[] body,detail;
    internal readonly Solid[] bounds;
    internal readonly V display;
    internal readonly float width;
    internal static V Origin(V room,int side)=>new V(room.x-1.74f*side,H,room.z-4.09f);
    const int carbon=0x202d32,gum=0x151f23,casework=0x49585b,grey=0x899793,
        ivory=0xe4e3d5,alloy=0xa7b3b2,sky=0x398689,red=0xbf4739,amber=0xf1ab47,
        lamp=0x72e5bb,paper=0xf5efd6,oak=0xb58c5f,clay=0x985837;
    BenchRig(int kind){
        Mesh frame=new Mesh(),m=new Mesh();
        var hulls=new List<Solid>();
        void Blocker(float x,float y,float z,float w,float h,float d){
            hulls.Add(new Solid(new V(x,y,z),new V(w,h,d)));
        }
        void Shape(float x,float y,float z,float w,float h,float d,int col,int mat=95){
            frame.Box(x,y,z,w,h,d,col,mat);
            hulls.Add(new Solid(new V(x,y,z),new V(w,h,d)));
        }
        void B(float x,float y,float z,float w,float h,float d,int col,int mat=95){
            m.Box(x,y,z,w,h,d,col,mat);
        }
        // Bevel the long corners of a horizontal lid or moulded instrument base.
        void Rim(float x,float y,float z,float w,float h,float d,float r,int col,int mat=94){
            V centre=new V(x,y,z);
            float a=.5f*w,b=.5f*d;
            V Pt(int j){
                int s=j<2||j>5?1:-1,t=j<4?1:-1;
                bool shortX=j%4==1||j%4==2;
                return centre+new V((shortX?a-r:a)*s,0,(shortX?b:b-r)*t);
            }
            V up=V.Y*(h*.5f);
            for(int j=0;j<8;j++){
                V p=Pt(j),q=Pt((j+1)%8);
                V n=V.Cross(V.Y,q-p).Unit;
                m.Face((p+q)*.5f,(q-p)*.5f,up,n,col,mat);
                m.Tri(centre+up,p+up,q+up,V.Y,col,mat);
                m.Tri(centre-up,q-up,p-up,V.Y*-1,col,mat);
            }
        }
        void Tube(V a,V b,float r,int col,int mat=94,int sides=12,float end=0){
            if(end==0)end=r;
            V axis=(b-a).Unit;
            V right=V.Cross(Math.Abs(axis.y)<.98f?V.Y:V.X,axis).Unit,up=V.Cross(right,axis);
            V last=right;
            for(int j=1;j<=sides;j++){
                double angle=2*Math.PI*j/sides;
                V cur=right*(float)Math.Cos(angle)+up*(float)Math.Sin(angle);
                V normal=((last+cur).Unit+axis*((r-end)/(b-a).Length)).Unit;
                m.Tri(a+last*r,a+cur*r,b+cur*end,normal,col,mat);
                m.Tri(a+last*r,b+cur*end,b+last*end,normal,col,mat);
                m.Tri(a,a+last*r,a+cur*r,axis*-1,col,mat);
                m.Tri(b,b+last*end,b+cur*end,axis,col,mat);
                last=cur;
            }
        }
        void Cable(V a,V via,V b,float r,int col){
            V last=a;
            for(int j=1;j<=16;j++){
                float f=j/16f;
                V pt=a*((1-f)*(1-f))+via*(2*f*(1-f))+b*(f*f);
                V pad=(pt-last).Unit*(r*.39f);
                m.Line(last-pad,pt+pad,r,col,96);last=pt;
            }
        }
        void Dial(float x,float y,float z,float r,int col,float heading){
            V p=new V(x,y,z);
            Tube(p,p+V.Z*.021f,r*1.23f,carbon,96,16);
            Tube(p+V.Z*.021f,p+V.Z*.064f,r,col,94,16);
            V arm=V.Y*(float)Math.Cos(heading)+V.X*(float)Math.Sin(heading);
            m.Line(p+V.Z*.065f+arm*(r*.17f),p+V.Z*.065f+arm*(r*.89f),r*.095f,paper);
            for(int i=-4;i<=4;i++){
                V a=V.Y*(float)Math.Cos(i*.53)+V.X*(float)Math.Sin(i*.53);
                m.Line(p+V.Z*.002f+a*(r*1.35f),p+V.Z*.002f+a*(r*1.59f),.0023f,i==4?red:alloy);
            }
        }
        void Vents(float x,float y,float z,float w,int n){
            for(int j=0;j<n;j++){
                B(x,y+j*.024f,z,w,.012f,.005f,gum,96);
                B(x,y+j*.024f+.006f,z+.003f,w,.004f,.011f,grey,94);
            }
        }
        void Screw(float x,float y,float z){
            m.Disc(new V(x,y,z),V.Z,.0104f,alloy,94,9);
            m.Line(new V(x-.004f,y-.003f,z+.001f),new V(x+.004f,y+.003f,z+.001f),.0018f,carbon);
        }
        void Strip(float x,float y,float z,int n,int col){
            for(int j=0;j<n;j++){
                float u=x+(j-(n-1)*.5f)*.044f;
                B(u,y,z,.038f,.051f,.018f,carbon);
                B(u,y+.004f,z+.012f,.026f,.033f,.013f,j==0?col:ivory);
            }
        }
        V screen=default;float screenWidth=0;
        void Meter(float x,float y,float z,float w){
            screenWidth=w;
            B(x,y,z,w+.051f,w*.4f+.049f,.032f,gum,96);
            B(x,y,z+.015f,w+.017f,w*.4f+.017f,.009f,grey,94);
            screen=new V(x,y,z+.021f);
        }
        // Raised worktop edge, worn inset bar pulls and protected toe kick.
        B(0,-.058f,.626f,3.076f,.047f,.013f,casework,94);
        B(0,-.018f,.631f,3.072f,.018f,.021f,alloy,94);
        B(0,-.921f,.579f,2.954f,.119f,.022f,carbon,96);
        for(int j=0;j<4;j++){
            float x=-1.08f+j*.705f;
            foreach(int s in new[]{-1,1}){
                B(x+s*.111f,-.322f,.661f,.027f,.051f,.052f,grey,94);
                B(x+s*.284f,-.474f,.645f,.012f,.563f,.011f,grey,94);
                Screw(x+s*.284f,-.222f,.655f);
                Screw(x+s*.284f,-.731f,.655f);
            }
            B(x,-.309f,.69f,.254f,.01f,.022f,alloy,94);
            if(j==1||j==3)Vents(x,-.729f,.643f,.303f,4);
        }
        if(kind==0){
            // Low-speed centrifuge. Split latch, domed cover and inspection window.
            Shape(-.042f,.149f,.043f,.792f,.298f,.648f,0xc5d6cb);
            Rim(-.042f,.037f,.043f,.819f,.061f,.669f,.036f,casework,96);
            Rim(-.042f,.289f,.043f,.823f,.057f,.677f,.052f,sky);
            Blocker(-.042f,.373f,.038f,.51f,.152f,.515f);
            V p=new V(-.042f,.311f,.038f);
            Tube(p,p+V.Y*.053f,.309f,carbon,96,32);
            Tube(p+V.Y*.053f,p+V.Y*.124f,.303f,ivory,95,32,.252f);
            Tube(p+V.Y*.122f,p+V.Y*.136f,.221f,grey,94,32);
            Tube(p+V.Y*.136f,p+V.Y*.142f,.181f,0x214957,95,32);
            m.Disc(p+V.Y*.143f,V.Y,.137f,0x468388,94,24,.118f);
            B(-.04f,.345f,.353f,.19f,.093f,.071f,casework);
            B(-.04f,.359f,.398f,.155f,.029f,.025f,alloy,94);
            Meter(-.135f,.161f,.373f,.291f);
            Dial(.183f,.161f,.369f,.065f,sky,-.65f);
            Vents(-.368f,.119f,.369f,.068f,4);
            for(int j=0;j<2;j++){
                float x=-.042f+(j==0?-1:1)*.341f;
                Screw(x,.261f,.369f);Screw(x,.082f,.369f);
                B(x,.308f,.35f,.033f,.023f,.034f,grey,94);
            }
            for(int k=0;k<12;k++){
                double f=k*Math.PI/6;
                V d=new V((float)Math.Sin(f),0,(float)Math.Cos(f));
                m.Line(p+d*.146f+V.Y*.144f,p+d*.167f+V.Y*.144f,.0027f,alloy);
            }
            // Sterile field and two offset rows of capped vials.
            Shape(.921f,.029f,.054f,.755f,.058f,.593f,0x699d9a,96);
            Blocker(.911f,.093f,.124f,.634f,.07f,.326f);
            Rim(.911f,.091f,.124f,.634f,.065f,.326f,.025f,ivory);
            for(int i=0;i<2;i++)for(int j=0;j<6;j++){
                if(i==1&&j==4)continue;
                V t=new V(.67f+j*.096f,.123f,.048f+i*.149f);
                float h=.189f+.029f*(j%3);
                Tube(t,t+V.Y*h,.032f,0x90b3bb,95,10);
                Tube(t+V.Y*.034f,t+V.Y*.125f,.033f,paper,95,10);
                B(t.x,.195f,t.z+.034f,.041f,.011f,.004f,sky);
                Tube(t+V.Y*h,t+V.Y*(h+.046f),.038f,(j+i)%3==1?0xd79c40:i==1?red:sky,96,10);
            }
            for(int i=0;i<3;i++){
                float x=-1.256f+i*.234f;
                V a=new V(x,0,.054f+(i%2)*.139f);float h=i==0?.252f:i==1?.307f:.338f;
                Tube(a,a+V.Y*h,.098f,i==1?0x905737:0x4c7776,95,18);
                Tube(a+V.Y*h,a+V.Y*(h+.046f),.098f,i==1?0x905737:0x4c7776,95,18,.059f);
                Tube(a+V.Y*.053f,a+V.Y*(h-.058f),.099f,paper,95,18);
                Tube(a+V.Y*(h+.046f),a+V.Y*(h+.098f),.069f,i==1?red:ivory,96);
                B(x,.114f,a.z+.099f,.093f,.019f,.012f,sky);
                for(int j=0;j<3;j++)B(x,.144f+j*.013f,a.z+.099f,.078f-j*.009f,.005f,.008f,casework);
                for(int j=0;j<3;j++){
                    V p0=a+V.Y*(h+.052f+j*.019f);
                    Tube(p0,p0+V.Y*.005f,.071f,i==1?0x8e3028:alloy,96,16);
                }
            }
        }else if(kind==1){
            // Parcels on a shipping scale with an elevated readout and label printer.
            Shape(-.19f,.061f,.066f,1.035f,.122f,.756f,casework);
            Rim(-.19f,.154f,.066f,1.082f,.06f,.789f,.038f,alloy);
            Shape(-.23f,.375f,.1f,.748f,.382f,.53f,0xb99569,91);
            for(int i=frame.count-36;i<frame.count;i++){
                ref Vertex v=ref frame.v[i];v.u=(v.p.x+.23f)/.748f;v.v=(v.p.y-.375f)/.382f;
                if(Math.Abs(v.n.y)>.5f)v.v=(v.p.z-.1f)/.53f;
            }
            B(-.19f,.114f,.446f,.936f,.016f,.019f,gum,96);
            for(int j=0;j<17;j++)B(-.622f+.054f*j,.067f,.446f,.004f,.023f+j%4*.009f,.005f,alloy,94);
            foreach(int s in new[]{-1,1}){
                B(-.23f+s*.243f,.375f,.099f,.05f,.386f,.539f,0xd6bc83,96);
                B(-.23f+s*.243f,.574f,.037f,.064f,.018f,.039f,casework);
            }
            B(-.23f,.569f,.099f,.746f,.007f,.093f,0x9e7848);
            B(-.18f,.401f,.368f,.262f,.168f,.006f,paper,96);
            for(int j=0;j<17;j++)B(-.286f+.013f*j,.387f,.372f,.004f+j%3*.002f,.074f,.004f,gum);
            B(-.18f,.448f,.372f,.217f,.012f,.005f,red);
            Shape(.584f,.274f,.07f,.08f,.548f,.073f,casework);
            Shape(.683f,.49f,.122f,.554f,.258f,.144f,0x4a5b5e);
            Meter(.682f,.49f,.197f,.409f);
            Shape(.971f,.148f,.172f,.517f,.296f,.45f,ivory);
            Rim(.971f,.294f,.172f,.529f,.068f,.459f,.038f,0x44545a);
            B(.971f,.201f,.401f,.389f,.073f,.031f,gum);
            B(.971f,.173f,.436f,.245f,.015f,.129f,paper);
            for(int i=0;i<25;i++){
                V u=new V(.871f+i*.008f,.115f,.522f);
                m.Line(u-new V(0,.026f,-.014f),u+new V(0,.026f,-.014f),i%3==0?.003f:.0016f,gum,96);
            }
            for(int j=-1;j<=1;j+=2){
                B(.971f+j*.217f,.152f,.399f,.012f,.251f,.009f,grey);
                Screw(.971f+j*.217f,.233f,.407f);
            }
            B(.971f,.329f,.181f,.371f,.004f,.031f,gum,96);
            m.Face(new V(.971f,.123f,.516f),V.X*.122f,new V(0,.05f,-.027f),new V(0,.475f,.88f),paper,96);
            Strip(1.093f,.101f,.403f,3,red);
            for(int k=0;k<3;k++){
                float h=.035f+k*.071f;
                Rim(-1.086f,h,.053f,.503f,.071f,.541f,.034f,k==1?oak:0xdbbd7a);
            }
            for(int k=0;k<2;k++){
                V t=new V(-1.19f+k*.239f,.212f,.069f);
                Tube(t,t+V.Y*.096f,.111f,k==0?0xbc9057:amber,95,22);
                m.Disc(t+V.Y*.098f,V.Y,.076f,carbon,96,20);
            }
        }else if(kind==2){
            // Duplex radio, spectrum panel, patch looms and a desk microphone.
            Shape(-.19f,.23f,.052f,.968f,.46f,.634f,0x263234);
            for(int s=-1;s<=1;s+=2){
                float x=-.19f+s*.462f;
                B(x,.226f,.382f,.049f,.463f,.063f,alloy,94);
                Screw(x,.423f,.417f);Screw(x,.04f,.417f);
                Tube(new V(x,.105f,.39f),new V(x,.105f,.486f),.019f,grey);
                Tube(new V(x,.342f,.39f),new V(x,.342f,.486f),.019f,grey);
                Tube(new V(x,.103f,.486f),new V(x,.345f,.486f),.021f,carbon);
            }
            Rim(-.19f,.466f,.052f,.978f,.034f,.645f,.027f,casework);
            Meter(-.253f,.288f,.378f,.477f);
            Strip(-.272f,.126f,.383f,10,amber);
            Dial(.129f,.26f,.374f,.074f,alloy,.819f);
            Vents(-.19f,.047f,.374f,.515f,2);
            Shape(-1.075f,.206f,.056f,.516f,.412f,.54f,casework);
            Vents(-1.075f,.289f,.329f,.391f,4);
            for(int j=0;j<4;j++)for(int k=0;k<2;k++){
                V p=new V(-1.251f+j*.119f,.098f+k*.108f,.326f);
                Tube(p,p+V.Z*.024f,.037f,alloy);
                Tube(p+V.Z*.025f,p+V.Z*.04f,.024f,gum,96);
                if(k==1&&j%2==0){
                    int col=j==2?amber:sky;
                    Tube(p+V.Z*.032f,p+V.Z*.116f,.027f,col,96);
                    V q=p+V.X*.119f-V.Y*.108f;
                    Tube(q+V.Z*.034f,q+V.Z*.112f,.026f,col,96);
                    Cable(p+V.Z*.114f,p+new V(.078f,.052f,.316f),q+V.Z*.109f,.013f,col);
                }
            }
            Shape(.602f,.048f,.149f,.38f,.096f,.388f,carbon);
            V arm=new V(.603f,.415f,.016f);
            Tube(new V(.603f,.077f,.19f),arm,.025f,casework);
            Tube(arm,arm+V.Z*.224f+V.Y*.067f,.046f,carbon,96);
            Tube(arm+V.Z*.212f+V.Y*.064f,arm+V.Z*.309f+V.Y*.093f,.061f,gum,96);
            for(int j=0;j<5;j++){
                V start=arm+new V(0,.098f+j*.005f,.225f+j*.017f);
                m.Line(start-V.X*.042f,start+V.X*.042f,.003f,casework,94);
            }
            for(int j=-2;j<=2;j++){
                float h=.109f+j*.015f;
                B(.603f+j*.016f,.506f,.326f,.006f,h*.53f,.012f,casework,94);
            }
            Tube(arm-V.Y*.051f,arm+V.Y*.036f,.047f,grey);
            B(.602f,.078f,.311f,.299f,.053f,.111f,casework);
            Strip(.605f,.063f,.349f,4,red);
            Shape(1.142f,.126f,.046f,.414f,.252f,.423f,0x324446);
            Vents(1.142f,.059f,.262f,.255f,5);
            for(int j=-1;j<=1;j+=2){
                V a=new V(1.142f+.12f*j,.251f,.034f);
                Tube(a,a+V.Y*.091f,.035f,grey);
                Tube(a+V.Y*.09f,a+V.Y*(j>0?.445f:.386f),.016f,gum,96,10,.009f);
            }
            Cable(new V(.605f,.036f,-.034f),new V(.427f,.036f,-.385f),new V(.222f,.114f,-.245f),.013f,gum);
        }else if(kind==3){
            // Metering deck and an exposed winding on a laminated core.
            Shape(-.592f,.253f,.073f,1.011f,.506f,.581f,0x54666b);
            Rim(-.592f,.523f,.073f,1.049f,.049f,.607f,.031f,amber);
            B(-.592f,.251f,.368f,.949f,.467f,.019f,carbon);
            Meter(-.724f,.334f,.387f,.406f);
            Dial(-.288f,.312f,.379f,.077f,grey,-.417f);
            for(int j=0;j<4;j++){
                float x=-.853f+j*.175f;
                int tint=j%2==0?red:gum;
                V p=new V(x,.111f,.379f);
                Tube(p,p+V.Z*.036f,.047f,alloy);
                Tube(p+V.Z*.035f,p+V.Z*.093f,.036f,tint,96);
                if(j>1){
                    V a=p+V.Z*.09f,b=new V(.237f,.102f+(j-2)*.074f,.381f);
                    Cable(a,new V(-.212f,.013f,.651f),b,.012f,tint);
                }
            }
            Shape(.573f,.09f,.011f,.829f,.18f,.693f,casework);
            Rim(.573f,.19f,.011f,.863f,.044f,.707f,.028f,alloy);
            for(int j=0;j<2;j++){
                V p=new V(.237f,.102f+j*.074f,.355f);
                Tube(p,p+V.Z*.032f,.023f,j==0?red:gum);
            }
            Blocker(.598f,.424f,.028f,.686f,.461f,.368f);
            V root=new V(.599f,.212f,.029f);
            Tube(root,root+V.Y*.367f,.168f,0x9d522e,94,28);
            for(int k=0;k<15;k++){
                V b=root+V.Y*(.023f+k*.021f);
                Tube(b,b+V.Y*.016f,.184f,k%3==2?0xde8443:0xca6939,94,26);
            }
            for(int s=-1;s<=1;s+=2){
                B(.598f+s*.298f,.416f,.028f,.092f,.408f,.281f,casework,94);
                B(.598f,.557f,.028f+s*.189f,.794f,.086f,.068f,grey,94);
                Tube(new V(.598f+s*.298f,.539f,.211f),new V(.598f+s*.298f,.539f,.245f),.024f,carbon);
            }
            B(.598f,.61f,.033f,.693f,.089f,.291f,casework,94);
            foreach(int s in new[]{-1,1}){
                float x=.599f+s*.297f;
                Tube(new V(x,.638f,.029f),new V(x,.684f,.029f),.051f,alloy,94,8);
                Tube(new V(x,.683f,.029f),new V(x,.7f,.029f),.027f,carbon,94,6);
                B(.598f+s*.389f,.095f,.36f,.031f,.176f,.055f,casework);
                Screw(.598f+s*.389f,.073f,.39f);
                B(-.592f+s*.478f,.241f,.381f,.018f,.457f,.013f,grey,94);
                Screw(-.592f+s*.478f,.079f,.392f);
                Screw(-.592f+s*.478f,.441f,.392f);
            }
            for(int j=0;j<3;j++){
                float y=.57f+j*.017f;
                B(.598f,y,.185f,.689f,.009f,.023f,carbon,94);
            }
            Shape(1.25f,.15f,.04f,.271f,.3f,.522f,0xe5aa42);
            Vents(1.25f,.076f,.304f,.181f,6);
        }else if(kind==4){
            // Propagation tray with independent pots, leaf blades, ID stakes and lamp.
            Shape(-.398f,.056f,.044f,1.759f,.112f,.714f,0x526258);
            Rim(-.398f,.111f,.044f,1.787f,.034f,.74f,.043f,0x879480);
            for(int s=-1;s<=1;s+=2){
                B(-.398f+s*.766f,.068f,.406f,.134f,.051f,.022f,grey,94);
                Screw(-.398f+s*.766f,.068f,.421f);
            }
            for(int j=0;j<14;j++)B(-1.003f+j*.093f,.061f,.403f,.039f,.041f,.012f,carbon);
            B(-.398f,.131f,.044f,1.689f,.016f,.66f,0x473727,96);
            for(int row=0;row<2;row++)for(int j=0;j<6;j++){
                V p=new V(-1.098f+.28f*j,.135f,-.103f+.303f*row);
                Tube(p,p+V.Y*.129f,.082f,clay,96,12,.109f);
                Tube(p+V.Y*.121f,p+V.Y*.151f,.117f,0xc27750,96,12);
                m.Disc(p+V.Y*.152f,V.Y,.098f,0x392a1e,96,12);
                V sprout=p+V.Y*(.222f+.053f*(float)Math.Sin(j*2.49+row*1.9)+.048f*(1-row));
                m.Line(p+V.Y*.149f,sprout,.006f,0x829246,7);
                for(int k=0;k<6;k++){
                    double angle=k*2.413+j+row;
                    V r=new V((float)Math.Cos(angle),0,(float)Math.Sin(angle));
                    float scale=.83f+.19f*(float)Math.Sin(angle*1.62);
                    V side=V.Cross(r,V.Y);
                    V prev=sprout,p0=prev,p1=prev;
                    for(int layer=1;layer<=5;layer++){
                        float t=.2f*layer,curve=(float)Math.Sin(Math.PI*t);
                        V mid=sprout+(r*((.181f-.011f*k)*t)+V.Y*(t*(.004f+.031f*k)+curve*.059f))*scale;
                        V edge=side*(.052f*curve*scale);
                        V e0=mid-edge-V.Y*(curve*.016f),e1=mid+edge-V.Y*(curve*.016f);
                        int col=(k+j)%3==0?0x538447:k<4?0x689545:0x95b74d;
                        V normal=V.Cross(side,mid-prev).Unit;
                        if(normal.y<0)normal=normal*-1;
                        V n0=(normal-side*.31f).Unit,n1=(normal+side*.31f).Unit;
                        if(layer>1){
                            m.Tri(prev,p0,e0,n0,col,7);
                            m.Tri(prev,p1,e1,n1,col,7);
                        }
                        if(layer<5){
                            m.Tri(prev,mid,e0,n0,col,7);
                            m.Tri(prev,mid,e1,n1,col,7);
                        }
                        prev=mid;p0=e0;p1=e1;
                    }
                }
                if(row==1&&j%2==0){
                    B(p.x,.252f,.326f,.016f,.258f,.015f,ivory);
                    B(p.x,.37f,.334f,.128f,.074f,.014f,paper);
                    B(p.x,.372f,.343f,.09f,.015f,.007f,j==2?sky:clay);
                }
            }
            for(int s=-1;s<=1;s+=2)B(-.397f+.862f*s,.376f,-.157f,.037f,.599f,.037f,casework);
            Blocker(-.397f,.662f,-.036f,1.79f,.057f,.376f);
            Rim(-.397f,.662f,-.036f,1.79f,.057f,.376f,.03f,casework);
            B(-.397f,.627f,.077f,1.661f,.02f,.098f,0xf5ffce,4);
            Shape(.932f,.178f,.018f,.569f,.356f,.489f,0xd4d4bc);
            Meter(.934f,.212f,.277f,.383f);
            Strip(.934f,.072f,.27f,5,sky);
            V stem=new V(.925f,.352f,.026f);
            Tube(stem,stem+V.Y*.092f,.13f,grey);
            Tube(stem+V.Y*.087f,stem+V.Y*.297f,.09f,sky,95,16);
            Tube(stem+V.Y*.29f,stem+V.Y*.332f,.103f,carbon);
            for(int j=0;j<5;j++){
                float y=.46f+.03f*j;
                B(.925f,y,.118f,.068f-j%2*.035f,.006f,.009f,ivory);
            }
            for(int i=0;i<2;i++){
                V p=new V(.925f,.43f+i*.194f,.026f);
                Tube(p,p+V.Y*.018f,.102f,grey);
            }
            Cable(new V(.65f,.213f,.179f),new V(.543f,.31f,.327f),new V(.428f,.132f,.307f),.018f,sky);
        }else{
            // Rock saw sample case, stepped hand lens and catalogued core segments.
            Shape(-.917f,.18f,.048f,.848f,.36f,.611f,0x675843);
            Blocker(-.917f,.39f,.048f,.881f,.067f,.646f);
            Rim(-.917f,.363f,.048f,.881f,.121f,.646f,.039f,oak);
            Rim(-.917f,.324f,.048f,.892f,.028f,.649f,.035f,carbon,96);
            Meter(-.919f,.176f,.368f,.406f);
            for(int s=-1;s<=1;s+=2){
                B(-.917f+s*.321f,.327f,.381f,.076f,.151f,.047f,alloy,94);
                B(-.917f+s*.321f,.327f,.408f,.046f,.066f,.015f,carbon);
                Screw(-.917f+s*.321f,.279f,.409f);
            }
            Shape(.426f,.04f,.073f,1.339f,.08f,.677f,oak);
            Blocker(.426f,.153f,.073f,1.286f,.146f,.639f);
            B(.426f,.083f,.073f,1.308f,.018f,.64f,carbon,96);
            for(int j=0;j<4;j++){
                float z=-.246f+j*.212f;
                B(.426f,.136f,z,1.318f,.107f,.018f,0xcfb17d);
                if(j==3)continue;
                for(int i=0;i<3;i++){
                    V t=new V(-.19f+i*.414f,.172f,z+.106f);
                    Tube(t,t+V.X*(.379f-.021f*j),.079f,(i+j)%3==1?0xc49363:j==2?0x796454:0x89847a,97,16);
                    Tube(t+V.X*.074f,t+V.X*.105f,.081f,j==0?amber:paper,96);
                }
            }
            for(int j=0;j<3;j++){
                float x=.02f+j*.401f;
                B(x,.143f,.403f,.295f,.069f,.016f,ivory);
                for(int i=0;i<12;i++)B(x-.115f+.019f*i,.143f,.414f,i%3==0?.012f:.004f,.032f,.005f,casework);
            }
            for(int s=-1;s<=1;s+=2){
                B(-.919f+s*.127f,.459f,.038f,.056f,.077f,.093f,carbon);
                B(-.919f+s*.412f,.127f,.359f,.034f,.197f,.03f,grey,94);
                Screw(-.919f+s*.412f,.159f,.378f);
            }
            B(-.919f,.494f,.039f,.296f,.043f,.087f,carbon,96);
            V basePt=new V(1.294f,0,.089f);
            Tube(basePt,basePt+V.Y*.052f,.138f,carbon);
            Tube(basePt,basePt+V.Y*.54f,.022f,alloy);
            V lens=new V(.891f,.441f,.088f);
            Tube(lens,basePt+V.Y*.424f,.028f,casework);
            Tube(lens-V.Y*.039f,lens+V.Y*.036f,.16f,casework,94,22);
            Tube(lens+V.Y*.036f,lens+V.Y*.073f,.128f,grey,94,22);
            m.Disc(lens+V.Y*.075f,V.Y,.108f,0x35545d,95,24);
            m.Disc(lens+V.Y*.077f,V.Y,.084f,0x73a4a3,94,24,.063f);
        }
        bounds=hulls.ToArray();display=screen;width=screenWidth;
        Array.Resize(ref frame.v,frame.count);Array.Resize(ref m.v,m.count);
        body=frame.v;detail=m.v;
    }
}
}
