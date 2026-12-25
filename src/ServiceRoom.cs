using System;
namespace Forge {
partial class Port {
    // Render these with the short-range fixtures. The aisle and solid outlines are
    // already registered when the shell is built, before scatter and light baking.
    static float StationTop(int kind)=>kind==0?1.01f:kind==1?1.86f:kind==2?2.36f:kind==3?1.65f:kind==4?1.85f:1.29f;
    // A sectioned textile cushion with a horizontal welt, crowned top and
    // soft corners. The edge rings use their own smooth fabric normals.
    void Cushion(V centre,float w,float h,float d,int cloth){
        V Point(int j,int band){
            double a=Math.PI*j/10;
            float sx=(float)Math.Cos(a),sz=(float)Math.Sin(a);
            float x=Math.Sign(sx)*(float)Math.Pow(Math.Abs(sx),.49);
            float z=Math.Sign(sz)*(float)Math.Pow(Math.Abs(sz),.49);
            float expand=band==0?.86f:band==1||band==2?1:band==3?.898f:.58f;
            float height=band==0?-.81f:band==1?-.24f:band==2?.054f:band==3?.69f:.986f;
            return centre+new V(w*x*expand,h*(height+.044f*(float)Math.Cos(7*a)),d*z*expand)*.5f;
        }
        for(int k=0;k<20;k++){
            for(int band=0;band<4;band++){
                V a=Point(k,band),b=Point(k+1,band),c=Point(k+1,band+1),d1=Point(k,band+1);
                V normal=V.Cross(d1-a,b-a).Unit;
                int tint=band==1?0x9eaaa3:cloth;
                map.Tri(a,b,c,normal,tint,8);map.Tri(a,c,d1,normal,tint,8);
            }
            map.Tri(Point(k,4),Point(k+1,4),centre+V.Y*(h*.513f),V.Y,cloth,8);
        }
    }
    // Set part bins, breakers and pigeonholes within the same wall recess.
    void BenchCabinet(V back,int side,int kind,int paint){
        const int iron=0x415057,black=0x1d282d,ivory=0xe5e3d4,zinc=0x98a7a4;
        V P(float x,float y,float z)=>back+new V(x*side,y,z);
        void B(float x,float y,float z,float w,float h,float d,int col,int mat=95){
            V p=P(x,y,z);map.Box(p.x,p.y,p.z,w,h,d,col,mat);
        }
        B(0,0,0,.538f,1.366f,.216f,black,96);
        V a=P(0,0,.108f);
        Barrier(a.x,a.y,a.z,.538f,1.366f,.432f);
        if(kind==0||kind==4){
            for(int j=0;j<3;j++){
                float y=-.467f+j*.439f;
                B(0,y,.162f,.488f,.398f,.143f,j==0?zinc:ivory);
                B(0,y-.064f,.244f,.277f,.064f,.027f,iron,96);
                B(0,y-.043f,.266f,.233f,.018f,.033f,zinc,94);
                B(0,y+.083f,.245f,.382f,.11f,.029f,iron,94);
                int slot=(side<0?2-j:j);
                int tile=slot==2?6+(kind==4?1:0):kind;
                int row=slot==2?(side<0?0:1):slot;
                Plate(P(0,y+.083f,.261f),V.Z,.359f,.09f,tile*256,5120+row*64,256,64);
                B(.214f*side,y,.238f,.022f,.346f,.015f,paint);
            }
        }else if(kind==1||kind==5){
            // Open slots, paper edges and project binders with individual tabs.
            for(int j=0;j<4;j++){
                float y=-.637f+j*.321f;
                B(0,y,.169f,.522f,.038f,.246f,kind==1?zinc:0xa07951);
                if(j==1&&side<0)continue;
                for(int i=0;i<3;i++){
                    float u=(i-1)*.157f;
                    float h=.17f+.025f*((i+j*2)%4);
                    B(u,y+.02f+h*.5f,.179f,.136f,h,.216f,(j+i)%3==0?paint:j%2==0?0xb79e76:0x66757a,96);
                    B(u,y+h-.029f,.289f,.091f,.038f,.009f,ivory);
                    B(u,y+.064f,.29f,.049f,.015f,.01f,black);
                }
            }
            B(0,.59f,.16f,.521f,.147f,.245f,iron);
            Plate(P(0,.59f,.285f),V.Z,.453f,.113f,kind*256,5120+(side>0?0:64),256,64);
        }else{
            B(0,.013f,.162f,.491f,1.269f,.117f,iron);
            B(0,.552f,.233f,.422f,.098f,.027f,zinc);
            Plate(P(0,.552f,.249f),V.Z,.392f,.098f,kind*256,5120+(side>0?0:64),256,64);
            for(int j=0;j<4;j++){
                float y=.364f-j*.214f;
                B(0,y,.235f,.421f,.186f,.042f,black);
                B(0,y+.061f,.262f,.371f,.022f,.015f,zinc);
                if(kind==2){
                    B(.065f,y-.014f,.262f,.195f,.045f,.015f,j==1?0xe9be55:0x62b489,4);
                    B(-.124f,y-.012f,.273f,.084f,.061f,.041f,0x7a8c88);
                }else{
                    for(int i=-1;i<=1;i++){
                        B(i*.119f,y-.012f,.276f,.096f,.127f,.048f,ivory);
                        B(i*.119f,y+(j==2?-.032f:.005f),.319f,.081f,.051f,.051f,i==0?paint:black);
                    }
                }
            }
            if(kind==3)Plate(P(0,-.512f,.234f),V.Z,.34f,.17f,1792,4352,256,128);
            else for(int i=0;i<5;i++)B(0,-.568f+i*.039f,.235f,.39f,.019f,.029f,black);
        }
    }
    void ServiceRoom(V origin,int side,int kind,int paint){
        const int bone=0xd8d5c2,alum=0x96a4a1,metal=0x34454b,dark=0x202d31,linen=0x70a297;
        V P(float u,float h,float v)=>new V(origin.x+side*u,h,origin.z+v);
        void B(float u,float h,float v,float w,float height,float depth,int color,int material=2){
            map.Box(origin.x+u*side,h,origin.z+v,w,height,depth,color,material);
        }
        // Recessed wall units, task lighting and a trade-specific instrument panel.
        B(-1.73f,2.214f,-4.708f,3.43f,2.19f,.148f,metal);
        Barrier(origin.x-1.73f*side,2.236f,origin.z-4.638f,2.061f,1.128f,.281f);
        B(-1.73f,2.236f,-4.581f,1.978f,1.075f,.139f,dark);
        HouseGraphic(P(-1.73f,2.243f,-4.499f),V.Z,1.868f,.932f,10+kind,kind==2||kind==3);
        B(-1.73f,2.975f,-4.419f,3.558f,.112f,.741f,paint);
        B(-1.73f,2.899f,-4.138f,2.589f,.057f,.095f,kind==0||kind==2?0xc3f6ff:0xffeac5,4);
        for(int s=-1;s<=1;s+=2){
            float u=-1.73f+s*1.355f;
            BenchCabinet(P(u,2.185f,-4.526f),side*s,kind,paint);
            B(-1.68f+s*1.391f,1.162f,4.19f,.148f,2.273f,1.1f,0x687774);
            B(-1.68f+s*1.391f,1.562f,3.617f,.164f,.346f,.1f,paint);
            B(0,3.492f,s*2.18f,6.94f,.086f,.127f,alum);
            for(int j=-1;j<=1;j+=2)B(j*1.436f,3.703f,s*2.18f,.055f,.407f,.055f,metal);
            B(0,3.418f,s*2.18f,2.719f,.065f,.151f,kind==0||kind==2?0xccf3ff:0xffdc93,4);
            B(1.85f,2.682f,4.723f*s,2.16f,.13f,.123f,paint);
            B(1.85f,2.79f,4.623f*s,.496f,.188f,.119f,0x3d9173);
            B(1.85f,2.794f,4.552f*s,.268f,.049f,.027f,0xdbffcf,4);
            // Low wall kick strips, lane edge, dark nonslip entrance ribbing.
            B(-1.498f,.157f,4.758f*s,4.7f,.254f,.096f,metal);
            B(1.85f,.036f,s*4.669f,1.797f,.016f,.593f,metal);
            for(int j=-2;j<=2;j++)B(1.85f,.047f,s*4.669f+j*.1f,1.735f,.008f,.033f,alum);
            B(-1.704f,.034f,3.129f*s,3.43f,.006f,.067f,paint);
            B(3.632f*s,2.632f,0,.107f,.099f,2.72f,paint);
        }
        B(-1.68f,2.325f,4.157f,3.124f,.182f,1.238f,paint);
        B(-1.68f,2.216f,3.791f,2.413f,.05f,.157f,0xffe2a3,4);
        B(-1.68f,2.898f,4.692f,2.594f,.789f,.119f,metal);
        Sign(16+kind,P(-1.68f,2.898f,4.611f),V.Z*-1,2.44f,.741f);
        const float a=3.166f,v=2.913f;
        float top=StationTop(kind);
        B(a,.033f,v,1.268f,.007f,2.552f,paint);
        B(a,.039f,v,1.12f,.005f,2.401f,metal);
        for(int k=-1;k<=1;k+=2)for(int j=-1;j<=1;j+=2){
            float u=a+.39f*k,t=v+.889f*j;
            B(u,top*.46f,t,.064f,top*.91f,.069f,metal);
            if(kind==0||kind==1)Tube(P(u-.062f,.108f,t),P(u+.062f,.108f,t),.085f,dark,7);
        }
        if(kind==0){
            B(a,.429f,v,.884f,.124f,1.971f,alum);
            B(a,.602f,v,.89f,.221f,2.037f,bone,8);
            B(a,.731f,v-.342f,.921f,.089f,1.086f,linen,8);
            B(a,.739f,v-.279f,.936f,.096f,.181f,0x457d76,8);
            Cushion(P(a,.799f,v+.588f),.759f,.221f,.528f,0xe3decd);
            B(a-.439f,.378f,v-.2f,.051f,.131f,.313f,0xd14a3b);
            B(a-.478f,.378f,v-.2f,.017f,.083f,.04f,bone);
            B(a-.478f,.378f,v-.2f,.017f,.037f,.111f,bone);
            for(int s=-1;s<=1;s+=2){
                B(a+s*.436f,.777f,v+.47f,.041f,.275f,.042f,alum);
                Tube(P(a+s*.436f,.918f,v-.89f),P(a+s*.436f,.918f,v+.47f),.029f,alum,7);
                map.Line(P(a+s*.38f,.297f,v-.856f),P(a+s*.38f,.425f,v+.791f),.029f,metal);
            }
            for(int j=-1;j<=1;j+=2){
                B(a,.906f,v+j*.894f,.899f,.159f,.075f,alum);
                B(a+.428f*j,.725f,v-.337f,.047f,.24f,1.031f,linen);
            }
        }else if(kind==1){
            for(int j=0;j<3;j++){
                float y=.262f+j*.571f;
                B(a,y,v,.983f,.083f,2.06f,paint);
                for(int l=-1;l<=1;l++){
                    float h=l==0?.35f:.412f;
                    B(a,y+.055f+h/2,v+.617f*l,.797f,h,.558f,j==1?0x8f7252:0xb69669,2);
                    B(a,y+.067f+h,v+.617f*l,.814f,.039f,.132f,sand);
                    B(a-.403f,y+.265f,v+.617f*l,.025f,.167f,.28f,bone);
                    for(int j1=-2;j1<=2;j1++){
                        B(a-.422f,y+.248f,v+.617f*l+.032f*j1,.011f,.079f,j1%2==0?.022f:.012f,dark);
                    }
                    B(a-.421f,y+.314f,v+.617f*l,.009f,.018f,.19f,paint);
                }
            }
        }else if(kind==2){
            for(int j=-1;j<=1;j+=2){
                float t=v+j*.512f;
                B(a,1.196f,t,.935f,2.29f,.966f,metal);
                B(a-.473f,1.181f,t,.063f,2.127f,.828f,dark);
                for(int k=0;k<10;k++){
                    float y=.241f+k*.208f;
                    B(a-.527f,y,t,.063f,.144f,.771f,k%3==1?0x435960:0x313c42);
                    B(a-.571f,y,t-.242f,.025f,.065f,.223f,dark);
                    B(a-.57f,y,t+.041f,.024f,.033f,.167f,k==2?paint:alum);
                    if(k%3==0)B(a-.585f,y,t-.244f,.019f,.042f,.094f,0xffaa43,4);
                    B(a-.571f,y,t+.259f,.028f,.04f,.077f,k%5==0?0xffb045:0x66efae,4);
                }
            }
        }else if(kind==3){
            B(a,.216f,v,.918f,.31f,2.04f,metal);
            for(int k=-1;k<=1;k++){
                float t=v+k*.662f;
                B(a,.971f,t,1.02f,1.337f,.62f,k==0?paint:alum);
                B(a-.527f,1.226f,t,.048f,.42f,.471f,dark);
                map.Disc(P(a-.564f,1.224f,t),V.X*-side,.166f,bone,2,16);
                for(int m=-3;m<=3;m++){
                    float theta=m*.601f;
                    V pointer=new V(0,(float)Math.Cos(theta),(float)Math.Sin(theta));
                    V o=P(a-.576f,1.224f,t);
                    map.Line(o+pointer*.121f,o+pointer*.154f,.008f,m==3?paint:dark);
                }
                map.Line(P(a-.579f,1.225f,t),P(a-.579f,1.316f,t+k*.097f),.011f,dark);
                for(int j=0;j<5;j++)B(a-.522f,.509f+.071f*j,t,.042f,.044f,.426f,metal);
            }
        }else if(kind==4){
            for(int j=0;j<2;j++){
                float y=.57f+j*.758f;
                B(a,y,v,.947f,.132f,2.008f,metal);
                B(a,y+.063f,v,.81f,.071f,1.93f,0x553d30);
                for(int k=0;k<10;k++){
                    float dz=v-.812f+k*.18f,h=y+.224f+.097f*(float)Math.Sin(k*2.7f+j);
                    V root=P(a+.194f*(k%2==0?1:-1),h,dz);
                    map.Line(root,P(a+.194f*(k%2==0?1:-1),y+.078f,dz),.012f,0x788743);
                    for(int l=0;l<5;l++){
                        float angle=l*2.28f+.791f*k+j;
                        V rad=new V((float)Math.Cos(angle),0,(float)Math.Sin(angle));
                        V across=V.Cross(rad,V.Y);
                        float scale=.76f+.21f*(float)Math.Sin(l*.97f+k);
                        V mid=root+(rad*.129f+V.Y*(.114f+.016f*l))*scale;
                        V tip=mid+(rad*.147f+V.Y*(.027f*l-.046f))*scale;
                        for(int edge=-1;edge<=1;edge+=2){
                            V wing=mid+(across*(edge*.075f)-V.Y*.022f)*scale;
                            V n=V.Cross(wing-mid,tip-root).Unit;
                            if(n.y<0)n=n*-1;
                            int leaf=edge>0?(l%2==0?0x809c47:0x67904d):(l%2==0?0x77924c:0x5c8042);
                            map.Tri(root,wing,mid,n,leaf,7);
                            map.Tri(mid,wing,tip,n,leaf,7);
                        }
                    }
                }
            }
        }else{
            B(a,.884f,v,.954f,.119f,2.049f,0x896844);
            B(a,.95f,v,.842f,.018f,1.768f,0xd3c499);
            HouseGraphic(P(a-.064f,.971f,v),V.Y,1.151f,.579f,15,false,side);
            for(int j=0;j<5;j++)B(a-.28f+j*.145f,.963f,v,.013f,.007f,1.56f,gray);
            for(int j=-1;j<=1;j+=2)Tube(P(a-.452f,1.045f,v+j*.71f),P(a+.452f,1.045f,v+j*.71f),.082f,bone,9);
            for(int j=0;j<3;j++)Tube(P(a+.291f,1.009f+j*.086f,v-.54f),P(a+.291f,1.009f+j*.086f,v+.54f),.054f,j==1?sand:alum,7);
        }
    }
}
}
