using System;
namespace Forge {
partial class Port {
    void PavilionRoof(Pavilion b){
        if(b.theme==4||b.theme==5)return;
        const int black=0x28383b;
        int color=b.paint;
        V P(float x,float y,float z)=>b.P(x,b.Top+y,z);
        void B(float x,float y,float z,float w,float h,float d,int c,int mat=2){
            V p=P(x,y,z);map.Box(p.x,p.y,p.z,w,h,d,c,mat);
        }
        // Raised mechanical equipment and a low protected service hatch.
        for(int q=-1;q<=1;q+=2){
            B(-2.83f,.534f,3*q,3.25f,.895f,3.95f,0x7e8686);
            B(-2.83f,1.01f,3*q,3.47f,.109f,4.16f,black);
            for(int i=-2;i<=2;i++)B(-2.83f,1.09f,3*q+i*.667f,3.16f,.072f,.231f,steelBlue);
        }
        if(b.theme==4||b.theme==3){
            for(int j=-2;j<=2;j++){
                V p=P(2.56f,.462f,j*2.45f);
                map.Block(p,V.X*1.79f,new V(0,.111f,.012f),new V(0,-.26f,1.106f),0x254b5d,3);
                for(int i=-2;i<=2;i++)map.Line(p+new V(i*.756f,.381f,-1.09f),p+new V(i*.756f,-.139f,1.09f),.031f,gray);
            }
        }else if(b.theme==0){
            B(2.45f,.162f,0,4.76f,.06f,5.18f,0xa74a3c);
            B(2.45f,.199f,0,1.17f,.038f,4.26f,0xf3e8db);B(2.45f,.2f,0,4.07f,.04f,1.2f,0xf3e8db);
        }else{
            B(2.73f,.51f,0,3.36f,.82f,6.08f,black);
            for(int i=-3;i<=3;i++)B(2.73f,.953f,i*.84f,3.46f,.17f,.24f,color);
        }
    }
    const int steelBlue=0x61757a;
    void FurnishWing(Pavilion b,int seed){
        const int dark=0x2a373c,trim=0x516568,door=0x425257;
        float w=b.W,d=b.D;
        int n=b.theme,paint=b.paint;
        for(int level=b.First;level<b.floors;level++){
            float y=level*Pavilion.Rise;
            V P(float x,float h,float z)=>b.P(x,y+h,z);
            void B(float x,float h,float z,float width,float height,float length,int c,int mat=2,bool solid=false){
                V p=P(x,h,z);if(solid)Wall(p.x,p.y,p.z,width,height,length,c,mat);
                else map.Box(p.x,p.y,p.z,width,height,length,c,mat);
                if(solid&&mat==1&&height>2.8f)Partition(b,level,false,Math.Abs(x-b.Lining)<.001f);
                if(c==paint&&Math.Abs(h-1.056f)<.023f&&height>=.20f)Partition(b,level,true);
            }
            float wallX=b.Lining;
            float divider=b.Divider;
            int finish=n==0?0xbecdc8:n==5?0xa58d73:0xa8ae9e;
            for(int q=-1;q<=1;q+=2){
                float roomZ=q*(divider+d)*.5f;
                // Longitudinal distribution corridor and side rooms.
                B((wallX-w)*.5f,1.54f,q*divider,w+wallX,3.08f,.19f,finish,1,true);
                B((wallX-w)*.5f,1.04f,q*divider,w+wallX,.22f,.212f,paint);
                float jamb=(d-divider)*.5f-1.08f;
                for(int s=-1;s<=1;s+=2){
                    float pz=roomZ+s*(1.08f+jamb*.5f);
                    B(wallX,1.54f,pz,.183f,3.09f,jamb,finish,1,true);
                    B(wallX+.013f,1.058f,pz,.205f,.21f,jamb,paint);
                    B(wallX,1.22f,roomZ+1.09f*s,.264f,2.44f,.118f,door);
                }
                B(wallX,2.78f,roomZ,.206f,.683f,2.21f,trim,2,true);
                B(wallX+.124f,2.584f,roomZ,.066f,.085f,1.57f,0x9ce2cd,4);
                B(.02f,3.031f,roomZ,.54f,.089f,2.61f,dark);
                Duct(b,level,q);
                RoomThreshold(b,level,q);
                CeilingLamp(P(.02f,2.982f,roomZ),2.37f,.406f,false,0xe8efe1);
                B(q*1.194f,.024f,0,.063f,.012f,d*1.928f,paint);
                if(b.Upper){
                    B(4.1f,1.55f,q*2.36f,.223f,3.1f,3.39f,finish,1,true);
                    B(4.1f,1.066f,q*2.36f,.237f,.272f,3.396f,paint);
                    B(7.19f,1.53f,q*2.97f,5.99f,3.06f,.211f,finish,1,true);
                    Fixture(b,y,7.03f,q*1.45f,(n+level)%6,q);
                    B(-8.43f,1.527f,roomZ+q*.45f,.17f,3.054f,3.12f,finish,1,true);
                    B(-7.111f,1.56f,q*(d-1.03f),2.71f,3.117f,.155f,trim,2,true);
                }else{
                    B(2.44f,1.56f,q*8.75f,.192f,3.1f,3.53f,finish,1,true);
                    B(2.44f,1.053f,q*8.75f,.214f,.256f,3.53f,paint);
                    Fixture(b,y,4.56f,q*9.2f,(n+level+1)%6,q);
                }
                Fixture(b,y,-w+1.51f,roomZ,b.Fitting(level),q);
                RoomKit(b,level,q,y,roomZ,((seed+b.index+level)&1)==(q<0?0:1));
                B(-w+1.68f,3.047f,roomZ,2.04f,.123f,.32f,0x455254,2);
                WorkBay(b,level,q,y,roomZ,((seed+b.index+level)&1)==(q<0?0:1));
            }
            // The clear passage at z=3.24 connects the original building.
            Walkway(b,level,wallX,finish);
            StageSigns(b,level,wallX);
            B(-w+1.36f,1.001f,-1.63f,1.02f,2.002f,3.17f,dark,2,true);
            for(int j=-1;j<=1;j++){
                B(-w+1.89f,1.02f,-1.63f+j,.12f,1.88f,.944f,steelBlue);
                B(-w+1.97f,1.38f,-1.63f+j,.058f,.455f,.736f,dark);
                B(-w+2.01f,1.382f,-1.63f+j,.033f,.08f,.5f,j==0?0xf3b851:0x71ded8,4);
            }
            CabinetPlate(b,level);
            // Emergency hose cabinet and alarm face the stairs. The coil sits inside the frame.
            float fx=wallX+.223f;
            const int red=0x993f33;
            B(fx,1.249f,.193f,.26f,1.357f,1.718f,red,2,true);
            B(fx+.135f,1.271f,.495f,.025f,.998f,.961f,0x252f30);
            B(fx+.14f,1.258f,-.347f,.032f,1.02f,.502f,0x752b21);
            B(fx+.157f,1.49f,-.352f,.025f,.305f,.378f,0xe4d5bb);
            B(fx+.181f,1.487f,-.352f,.026f,.186f,.061f,red);
            B(fx+.181f,1.49f,-.351f,.027f,.06f,.199f,red);
            B(fx+.201f,.983f,-.177f,.043f,.238f,.047f,gray);
            V normal=V.X*b.sign;
            for(int j=0;j<5;j++){
                float radius=.421f-j*.058f;
                map.Disc(P(fx+.155f,1.266f,.492f),normal,radius,0xd3c19d,8,18,radius-.049f);
            }
            map.Disc(P(fx+.183f,1.266f,.492f),normal,.139f,red,2,16);
            B(fx+.161f,1.847f,.204f,.048f,.056f,1.223f,0xe7d4ad);
            B(fx,2.211f,.173f,.187f,.266f,.417f,dark);
            B(fx+.086f,2.213f,.173f,.117f,.143f,.303f,0xe2633c,4);
            for(int j=0;j<=level;j++)B(fx+.014f,2.589f,.545f-j*.237f,.063f,.212f,.118f,0xffc160,4);

            B(0,3.049f,0,.462f,.113f,3.037f,0xdef6e6,4);
            // Offset caches within each wing without changing the entry or patrol RNG.
            int side=((seed+b.index+level)&1)==0?-1:1;
            float lootX=b.Upper?-5.48f:-3.134f;
            V cache=P(lootX,.026f,side*(divider+d)*.5f);
            b.supplies.Add(cache);
            Barrier(cache.x,cache.y+.386f,cache.z,1.27f,.78f,.9f);
            B(lootX,.021f,side*(divider+d)*.5f,1.642f,.019f,1.337f,paint);
        }
    }
    void Fixture(Pavilion b,float y,float x,float z,int type,int q){
        const int dark=0x25363b,pale=0xd5d5c9,screen=0x49646c;
        V centre=b.P(x,y,z);
        void B(float u,float h,float v,float w,float height,float depth,int c,int mat=2){
            V p=centre+new V(u*b.sign,h,q*v);
            map.Box(p.x,p.y,p.z,w,height,depth,c,mat);
        }
        float high=type==0?.79f:type==1?1.32f:type==2?1.667f:type==3?1.78f:type==4?1.24f:1.06f;
        Barrier(centre.x,centre.y+high*.5f,centre.z,1.44f,high,2.38f);
        if(type!=0&&type!=2&&type!=5)B(0,.287f,0,1.22f,.479f,2.09f,dark);
        else{
            for(int end=-1;end<=1;end+=2){
                float legX=.485f*end;
                for(int s=-1;s<=1;s+=2){
                    float t=.904f*s;
                    B(legX,type==0?.329f:.423f,t,.066f,type==0?.494f:.833f,.071f,steelBlue);
                    if(type==0){
                        V hub=centre+new V(legX*b.sign,.109f,t*q);
                        map.Disc(hub+V.X*.043f,V.X,.096f,ink,8,10);map.Disc(hub-V.X*.043f,V.X*-1,.096f,ink,8,10);
                        map.Disc(hub+V.X*.048f,V.X,.046f,gray,2,10);map.Disc(hub-V.X*.048f,V.X*-1,.046f,gray,2,10);
                    }else B(legX,.048f,t,.133f,.093f,.159f,ink);
                }
                B(legX,.287f,0,.078f,.067f,1.866f,steelBlue);
            }
        }
        switch(type){
        case 0:
            B(0,.57f,0,1.28f,.131f,2.41f,steelBlue);
            B(0,.697f,0,1.14f,.18f,2.13f,pale,8);
            DressedBed(centre,b.sign,q);
            // Headboard-mounted infusion stand, pump and flexible feed.
            // Keep the upper obstruction confined to the stand and headboard.
            V T(float u,float h,float v)=>centre+new V(u*b.sign,h,q*v);
            V pole=T(-.55f,1.405f,-1.112f);
            Barrier(pole.x,pole.y,pole.z,.106f,1.29f,.116f);
            map.Line(T(-.55f,.71f,-1.112f),T(-.55f,2.04f,-1.112f),.018f,gray);
            B(-.55f,1.27f,-1.112f,.055f,.076f,.055f,ink);
            B(-.515f,2.034f,-1.112f,.405f,.028f,.029f,gray);
            for(int v=0;v<2;v++){
                float a=-.634f+v*.264f,l=v==0?1.821f:1.866f;
                B(a,1.98f,-1.112f,.014f,.107f,.014f,dark);
                B(a,l,-1.112f,.125f,.204f,.066f,v==0?0xb3d7cd:0xe4d3aa,8);
                B(a,l+.111f,-1.112f,.101f,.024f,.048f,pale);
                B(a,l-.111f,-1.112f,.022f,.034f,.025f,screen);
                B(a,l,-1.074f,.091f,.076f,.009f,0xf0efdf);
                B(a,l+.019f,-1.068f,.069f,.014f,.006f,0x297778);
                V prev=T(a,l-.117f,-1.112f);
                for(int j=1;j<=9;j++){
                    float t=j/9f;
                    V next=T(a-(a+.527f)*t,prev.y-centre.y-(l-1.52f)/9,-1.112f+.089f*(float)Math.Sin(t*3.14f));
                    map.Line(prev,next,.005f,0x9dbbb9);prev=next;
                }
            }
            B(-.53f,1.349f,-1.037f,.224f,.205f,.135f,pale);
            B(-.53f,1.385f,-.965f,.18f,.081f,.012f,dark);
            for(int j=0;j<3;j++){
                B(-.579f+j*.05f,1.301f,-.962f,.033f,.025f,.018f,j==2?0xd88545:screen);
                B(-.58f+j*.045f,1.383f,-.957f,.027f,.014f,.005f,0x80dcb9,4);
            }
            for(int k=-1;k<=1;k+=2){
                B(0,.652f,k*1.16f,1.253f,.768f,.103f,0x546d78);
                B(k*.615f,.913f,.317f,.044f,.056f,.916f,gray);
                for(int j=-1;j<2;j++)B(.615f*k,.764f,.317f+j*.39f,.044f,.309f,.047f,gray);
                B(.069f,.797f,1.229f*k,.4f,.178f,.021f,pale);
                B(.067f,.809f,1.244f*k,.256f,.034f,.021f,0x367579);
            }
            // The pump and bags attach to the same headboard stand.
            map.Line(T(-.53f,1.26f,-1.03f),T(-.58f,.97f,-.93f),.007f,0x94bdbb,8);
            map.Line(T(-.58f,.97f,-.93f),T(-.49f,.886f,-.52f),.007f,0x94bdbb,8);
            break;
        case 1:
            for(int i=0;i<3;i++){
                B(0,.199f+i*.42f,0,1.35f,.372f,2.32f,i==1?0x88603e:0x926e49,8);
                for(int k=-1;k<=1;k+=2)B(0,.199f+i*.42f,.794f*k,1.382f,.386f,.09f,dark);
                InteriorFace(centre+new V(.678f*b.sign,.23f+i*.42f,0),V.Z*(-.219f*b.sign),V.Y*.091f,V.X*b.sign,pale,63);
                for(int s=-1;s<=1;s+=2)B(.68f,.195f+i*.42f,.586f*s,.026f,.065f,.162f,0x553d2e);
            }break;
        case 2:
            B(0,.816f,0,1.283f,.177f,2.32f,steelBlue);
            for(int i=-1;i<=1;i++){
                B(-.274f,1.354f,i*.735f,.13f,.626f,.672f,dark);
                B(-.201f,1.37f,i*.735f,.046f,.505f,.602f,screen);
                InteriorFace(centre+new V(-.174f*b.sign,1.371f,i*.735f*q),V.Z*(-.297f*b.sign),V.Y*.251f,V.X*b.sign,
                    i==0?0x667980:i==1?0x93a2a4:0x349087,56);
                B(.301f,.943f,i*.735f,.264f,.064f,.472f,ink);
                B(-.286f,1.019f,i*.735f,.087f,.218f,.106f,steelBlue);
                B(-.186f,.932f,i*.735f,.317f,.066f,.389f,dark);
                for(int line=0;line<3;line++)B(.209f+.073f*line,.98f,i*.735f,.047f,.019f,.397f,steelBlue);
            }break;
        case 3:
            B(0,1.02f,0,1.314f,1.52f,2.17f,0xb6923e);
            B(.675f,1.032f,-.27f,.086f,1.133f,1.24f,ink);
            for(int j=-3;j<=3;j++)B(.741f,1.03f+j*.135f,-.27f,.071f,.05f,1.093f,gray);
            B(.697f,1.28f,.73f,.119f,.45f,.45f,dark);
            B(.77f,1.374f,.73f,.035f,.084f,.314f,0x99e1ca,4);break;
        case 4:
            B(0,.699f,0,1.266f,.438f,2.328f,steelBlue);
            B(0,.936f,0,1.073f,.098f,2.063f,0x654b33,8);
            for(int j=-2;j<=2;j++){
                for(int row=-1;row<=1;row+=2){
                    V root=centre+new V(row*.234f,1.0f,j*.385f);
                    float rise=.23f+.055f*((j+row+3)%4);
                    map.Line(root,root+V.Y*rise,.014f,0x487746,8);
                    for(int leaf=0;leaf<8;leaf++){
                        float angle=leaf*2.41f+j*.41f;
                        var radial=new V((float)Math.Cos(angle),0,(float)Math.Sin(angle));
                        var edge=V.Cross(radial,V.Y)*.055f;
                        V baseLeaf=root+V.Y*(rise*(.21f+leaf*.107f)),tip=baseLeaf+radial*.156f+V.Y*(.042f+leaf*.013f);
                        V mid=(baseLeaf+tip)*.5f+V.Y*.031f;
                        int green=leaf%3==0?0x58843c:leaf>4?0x8ca84c:0x406735;
                        map.Tri(baseLeaf,mid-edge,tip,V.Y,green,8);
                        map.Tri(baseLeaf,tip,mid+edge,V.Y,green,8);
                    }
                }
            }break;
        default:
            B(0,.839f,0,1.411f,.154f,2.32f,0x976f4c,55);
            for(int j=-1;j<=1;j++){
                B(0,.99f,.71f*j,1.18f,.14f,.598f,0x444334);
                B(.167f,1.125f,.71f*j,.484f,.193f,.409f,j==0?0x90674d:0x869496);
                B(-.327f,1.137f,.71f*j,.344f,.217f,.344f,0x98826a);
            }break;
        }
    }
}
}
