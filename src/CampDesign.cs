using System;
namespace Forge {
partial class Port {
    // Service fixtures share the existing counter footprints, keeping both aisles open.
    void CampFixtures(float x,float z,int q,int s,int kind,int accent){
        const int ivory=0xded9c3,blue=0x46798c,screen=0x142930;
        float front=z-s*.736f;
        for(int i=-1;i<=1;i++){
            float u=x+1.17f*i;
            map.Box(u,.57f,front,1.11f,.89f,.042f,kind==0?0x9cb7b4:0x566160,2);
            map.Box(u,.901f,front-s*.046f,.36f,.06f,.05f,ink,2);
            map.Box(u,.27f,front-s*.024f,1.03f,.039f,.021f,gray,2);
        }
        if(kind==0){
            // Cots with privacy curtains, stowed blankets and bedside displays.
            map.Box(x,1.23f,z,3.36f,.207f,1.28f,ivory,8);
            map.Box(x+q*1.17f,1.405f,z,.71f,.18f,1.11f,0xc1dad1,8);
            map.Box(x-q*.71f,1.349f,z,1.43f,.067f,1.35f,blue,8);
            for(int j=0;j<2;j++)map.Box(x-q*(.17f+j*.12f),1.39f,z,.051f,.022f,1.37f,ivory,8);
            map.Box(x+q*1.73f,1.63f,z,.065f,1.12f,.064f,gray,2);
            float a=x+q*1.47f;
            map.Box(a,2.33f,z,.86f,.641f,.174f,ivory,2);
            map.Box(a,2.33f,z-s*.094f,.75f,.53f,.038f,screen,4);
            for(int j=0;j<13;j++){
                V Pt(int n)=>new V(a-.337f+n*.052f,2.316f+(n==7?.172f:n==8?-.129f:n%5==0?.048f:0),z-s*.119f);
                map.Line(Pt(j),Pt(j+1),.012f,0x57ebbc,4);
            }
            Tube(new V(x-1.8f,3.39f,front),new V(x+1.8f,3.39f,front),.031f,gray,6);
            for(int j=-1;j<=1;j+=2)map.Box(x+j*1.7f,3.845f,front,.046f,.91f,.046f,gray,2);
            for(int j=0;j<7;j++){
                float f=front+s*(j%2)*.043f;
                map.Box(x-q*(1.78f-j*.084f),2.19f,f,.094f,2.23f,.071f,j%2==0?0x689895:0x8dc0ba,8);
            }
            Barrier(x+q*1.54f,1.89f,z,.64f,1.54f,.28f);
            Barrier(x-q*1.52f,2.23f,front,.569f,2.21f,.095f);
        }else if(kind==1){
            for(int sign=-1;sign<=1;sign+=2)map.Box(x+sign*1.76f,2.3f,z,.091f,2.45f,1.43f,Steel,2);
            for(int level=0;level<2;level++){
                float h=1.16f+level*1.12f;
                map.Box(x,h,z,3.63f,.127f,1.45f,accent,2);
                for(int j=-1;j<=1;j++){
                    float u=x+1.08f*j;
                    map.Box(u,h+.512f,z,.98f,.888f,1.22f,(level+j+s+3)%2==0?0x988464:0x6c887a,8);
                    map.Box(u,h+.52f,z,.082f,.91f,1.246f,0x473e32,8);
                    map.Box(u+.251f,h+.635f,z-s*.625f,.302f,.201f,.016f,ivory,8);
                    map.Box(u+.251f,h+.621f,z-s*.639f,.211f,.084f,.012f,ink,8);
                }
            }
            map.Box(x,3.46f,z,3.67f,.105f,1.46f,accent,2);
            Barrier(x,2.31f,z,3.61f,2.4f,1.45f);
        }else if(kind==4){
            for(int j=-2;j<=2;j++){
                float xx=x+j*.666f;
                map.Box(xx,1.27f,z,.596f,.32f,1.21f,0x734633,2);
                map.Box(xx,1.43f,z,.51f,.036f,1.04f,0x30271e,1);
                for(int k=0;k<9;k++){
                    float a=k*2.39996f;V radial=new V((float)Math.Cos(a),0,(float)Math.Sin(a));
                    V p=new V(xx,1.43f,z);
                    Bough(p,radial*.476f+V.Y*(.62f+.063f*k),V.Cross(V.Y,radial)*.317f,0xbfe789);
                }
            }
            map.Box(x,3.05f,z,3.56f,.15f,.49f,Steel,2);
            map.Box(x,2.962f,z,3.33f,.041f,.36f,0xd5ffd0,4);
            for(int j=-1;j<=1;j+=2)map.Box(x+j*1.4f,3.634f,z,.037f,1.05f,.042f,Steel,2);
            Barrier(x,1.28f,z,3.47f,.34f,1.22f);
        }else if(kind==5){
            // Open core-sample racks and standing survey board.
            for(int i=-3;i<=3;i++){
                V a=new V(x+i*.438f,1.29f,z);
                Tube(a-V.Z*.54f,a+V.Z*.54f,.15f,(i&1)==0?0xbb8254:0x927957,8);
                map.Box(a.x,1.16f,z,.41f,.068f,1.24f,0x464846,2);
            }
            map.Box(x,2.21f,z+s*.59f,3.44f,1.95f,.114f,0x847b67,2);
            for(int i=-1;i<=1;i++){
                float a=x+i*1.01f;
                map.Box(a,2.32f,z+s*.524f,.91f,1.32f,.032f,0xcbbc94,8);
                for(int j=0;j<6;j++)map.Box(a,1.86f+j*.138f,z+s*.505f,.68f-j*.047f,.052f,.022f,j%3==0?blue:gray,2);
            }
            Barrier(x,2.21f,z+s*.59f,3.44f,1.95f,.114f);
            Barrier(x,1.25f,z,3.18f,.36f,1.24f);
        }else{
            // Relay bays carry waveform screens. Power banks have sealed cabinets.
            for(int j=-1;j<=1;j++){
                float a=x+j*1.087f;
                map.Box(a,2.12f,z,1.02f,1.97f,1.18f,kind==2?ink:0x939f9a,2);
                map.Box(a,2.52f,z-s*.599f,.863f,.727f,.046f,screen,4);
                for(int k=0;k<8;k++){
                    float height=.12f+.044f*((k*k+3*k+j+6)%9);
                    map.Box(a-.333f+k*.095f,2.27f+height*.5f,z-s*.631f,.06f,height,.018f,kind==2?0x50ead9:0xffb13c,4);
                }
                for(int k=0;k<5;k++){
                    map.Box(a,1.39f+k*.136f,z-s*.606f,.887f,.083f,.062f,0x283338,2);
                    map.Box(a+.312f,1.39f+k*.136f,z-s*.644f,.108f,.029f,.024f,k==1?0xff9c55:0x5bcca0,4);
                }
            }
            Barrier(x,2.12f,z,3.24f,1.98f,1.29f);
        }
    }
    void Bay(float x,float z,int s,int q,int kind,int paint){
        float a=x+5.53f*q,f=z+s*7;
        int panel=kind==0?0xdadbc9:kind==2?0x637078:kind==3?0x99a7a0:0x9c9280;
        float h=kind==2?1.02f:kind==4?3.222f:kind==0?1.87f:1.49f;
        float m=kind==2?2.97f:2.26f;
        Wall(a,2.14f,f,6.97f,4.28f,.24f,panel,1);
        Wall(x+9*s,2.14f,z+q*4.36f,.25f,4.28f,5.5f,panel,1);
        if(kind==1){
            map.Box(a,1.93f,f+s*.139f,5.09f,3.79f,.085f,0x485860,2);
            for(int j=0;j<13;j++)map.Box(a,.22f+j*.273f,f+s*.192f,4.94f,.182f,.055f,0x657279,2);
            map.Box(a,3.875f,f+s*.296f,5.42f,.443f,.523f,paint,2);
            for(int j=-1;j<=1;j++)map.Box(a+j*1.3f,2.42f,f+s*.231f,1.12f,.392f,.045f,0x325468,3);
            for(int j=-1;j<=1;j+=2){
                map.Box(a+j*2.635f,1.93f,f+s*.181f,.192f,3.86f,.283f,Steel,2);
                for(int k=0;k<4;k++)map.Box(a+j*2.635f,.256f+.31f*k,f+s*.191f,.208f,.174f,.285f,Stripe,2);
            }
        }else{
            foreach(int t in new[]{-1,1}){
                map.Box(a,m,f+t*.136f,6.02f,h+.124f,.04f,Steel,2);
                HallPane(a,m,f+t*.169f,5.88f,h,.036f,kind,s==t);
                for(int j=-2;j<=2;j++)map.Box(a+j,m,f+t*.202f,.079f,h+.038f,.061f,Steel,2);
                map.Box(a,m+h*.187f,f+t*.209f,5.94f,.069f,.071f,Steel,2);
            }
            map.Box(a,.31f,f+s*.14f,6.96f,.61f,.093f,paint,2);
            map.Box(a,m-h*.5f-.095f,f+s*.221f,6.19f,.103f,.391f,gray,2);
            if(kind==0||kind==3)for(int j=0;j<4;j++)map.Box(a,3.513f+j*.164f,f+s*(.483f-.064f*j),6.11f,.077f,.437f,kind==0?0xf0ead9:paint,2);
            if(kind==2){
                for(int j=0;j<4;j++)map.Box(a-2.64f+j*.22f,1.364f,f+s*.225f,.134f,1.865f,.215f,Steel,2);
                map.Box(a+.177f,1.632f,f+s*.219f,3.2f,.091f,.24f,paint,2);
            }
            if(kind==5){
                map.Box(a,m+h*.5f+.14f,f+s*.51f,6.37f,.12f,1.17f,0x827052,8);
                map.Box(a,m+h*.5f,f+s*1.06f,6.37f,.22f,.095f,0x4b4534,8);
            }
        }
        HallPane(x+9.14f*s,2.28f,z+q*4.36f,.05f,h,4.57f,kind,true);
        for(int j=-2;j<=2;j++)map.Box(x+9.2f*s,2.28f,z+q*4.36f+j*.901f,.092f,h+.14f,.078f,Steel,2);
        map.Box(x+9.13f*s,.34f,z+q*4.36f,.064f,.65f,5.51f,paint,2);
        map.Box(x+2.09f*q,1.7f,f,.18f,3.38f,.32f,paint,2);
        map.Box(x+8.92f*q,2.22f,f,.374f,4.44f,.43f,Steel,2);
        map.Box(x+8.92f*q,1.01f,f,.399f,2.01f,.474f,paint,2);
        map.Box(x+q*4.5f,4.13f,z+s*3.95f,3.1f,.094f,.35f,0xffdeac,4);
        float ax=x+q*6.2f,az=z+s*4.81f;
        Wall(ax,.54f,az,3.61f,1.08f,1.45f,Steel,2);
        map.Box(ax,1.09f,az,3.7f,.087f,1.54f,gray,2);

    }
    void CampCanopy(float x,float z,int kind,int paint){
        // Keep all large roof volumes solid for players dropping off a line.
        if(kind==0){
            Wall(x,5.46f,z,12.59f,1.98f,8.74f,0xd1cabb);
            map.Box(x,6.39f,z,13.32f,.352f,9.56f,paint,2);
            for(int j=-1;j<=1;j+=2){
                float f=z+j*4.39f;
                map.Box(x,5.48f,f,12.6f,1.21f,.082f,0x354a52,3);
                for(int i=-5;i<=5;i++)map.Box(x+i,5.54f,f+j*.071f,.108f,1.31f,.128f,ink,2);
                map.Box(x,6.41f,z+j*4.843f,2.84f,2.84f,.26f,0xe9ead7,2);
                for(int i=0;i<2;i++)map.Box(x,6.41f,z+j*5,i==0?2.17f:.667f,i==0?.667f:2.17f,.09f,paint,4);
                foreach(int q in new[]{-1,1}){
                    map.Box(x+q*6.29f,4.49f,z+j*8.33f,6.36f,.304f,2.16f,paint,2);
                    map.Line(new V(x+q*8.64f,3.06f,z+j*7.14f),new V(x+q*8.64f,4.35f,z+j*9.25f),.078f,Steel);
                }
            }
        }else if(kind==3){
            for(int i=-1;i<=1;i++){
                float a=x+i*6;
                V centre=new V(a,5.26f,z),rise=new V(0,.762f,2.61f);
                for(int j=-1;j<=1;j+=2){
                    V p=centre+V.Z*3.35f*j;
                    map.Block(p,V.X*2.76f,new V(0,.127f,-.038f),rise,0x234d63,3);
                    PanelGlass(p+new V(0,.133f,-.039f),V.X*2.738f,rise*.983f);
                    for(int n=-2;n<=2;n++)map.Line(p+V.X*n-rise+V.Y*.135f,p+V.X*n+rise+V.Y*.135f,.03f,Steel);
                    for(int n=-1;n<=1;n++)map.Line(p+rise*n-V.X*2.77f+V.Y*.147f,p+rise*n+V.X*2.77f+V.Y*.147f,.035f,gray);
                    map.Box(a,4.84f,p.z,3,.78f,.18f,Steel,2);
                    Barrier(a,5.25f,p.z,5.54f,1.71f,5.23f);
                }
            }
        }else if(kind==4){
            for(int side=-1;side<=1;side+=2){
                V rib(float ang)=>new V(x+4.63f*side+4.62f*(float)Math.Sin(ang),4.49f+3.56f*(float)Math.Cos(ang),z);
                for(int j=-6;j<6;j++){
                    V a=rib(j*.2617994f),b=rib((j+1)*.2617994f),delta=b-a;
                    map.Face((a+b)*.5f,delta*.5f,V.Z*7.37f,V.Cross(V.Z,delta).Unit,0x357c74,3);
                    for(int k=-2;k<=2;k++)map.Line(a+V.Z*k*3.71f,b+V.Z*k*3.71f,.057f,Steel);
                    if(j%3==0)map.Line(a-V.Z*7.44f,a+V.Z*7.44f,.052f,gray);
                    foreach(int s in new[]{-1,1}){
                        map.Tri(a+V.Z*s*7.19f,b+V.Z*s*7.19f,new V(x+4.63f*side,4.45f,z+s*7.19f),V.Z*s,0x367263,3);
                        if(j%2==0 && j!=-6)map.Line(a+V.Z*s*7.22f,new V(a.x,4.47f,z+s*7.22f),.052f,Steel);
                    }
                    float high=Math.Max(a.y,b.y);
                    Barrier((a.x+b.x)*.5f,(high+4.46f)*.5f,z,delta.x,high-4.46f,14.88f);
                }
            }
        }else if(kind==2){
            // Parabolic receiver and mast on the communications building.
            V basePoint=new V(x+5.77f,4.48f,z+1.09f);
            V v=new V(.33f,.55f,-.768f).Unit,axis=V.Cross(v,V.Y).Unit,up=V.Cross(axis,v);
            V o=basePoint+V.Y*2.18f;
            Tube(basePoint,o,.23f,gray);
            for(int i=0;i<20;i++){
                V Spoke(int j)=>axis*(float)Math.Cos(j*.31415927)+up*(float)Math.Sin(j*.31415927);
                V a=Spoke(i),b=Spoke(i+1);
                V pa=o+a*2.17f+v*.73f,pb=o+b*2.17f+v*.73f;
                map.Tri(o,pa,pb,(v-a*.32f).Unit,0xd2d0bd,2);
                map.Line(pa,pb,.054f,Steel);
                if(i%5==0)map.Line(pa,o+v*2.5f,.038f,ink);
            }
            Tube(o+v*2.2f,o+v*2.61f,.174f,paint);
            Barrier(o.x,o.y-.147f,o.z,4.3f,4.48f,3.14f);
        }else{
            for(int s=-1;s<=1;s+=2){
                float f=z+s*7.469f;
                int c=kind==5?0x574d39:Steel;
                V apex=new V(x,7.58f,f);
                map.Line(apex-V.Y*2.28f,apex,.087f,c);
                for(int q=-1;q<=1;q+=2){
                    V edge=new V(x+q*9.56f,4.48f,f);
                    map.Line(edge,apex,.114f,c);
                    map.Line(new V(x+q*6.1f,4.48f,f),apex+V.X*q*2.38f-V.Y*.83f,.074f,c);
                    for(int k=1;k<=3;k++){
                        V p=edge+(apex-edge)*(k*.25f);
                        map.Box(p.x,(p.y+4.47f)*.5f,f,.092f,p.y-4.47f,.139f,c,2);
                    }
                }
            }
            for(int i=-9;i<=9;i++){
                float top=7.6f-.3246f*Math.Abs(i);
                Barrier(x+i,(top+4.44f)*.5f,z,1,top-4.44f,14.91f);
            }
            if(kind==1)Wall(x,7.82f,z,3.18f,.932f,13.31f,Steel,2);
            else for(int i=-1;i<=1;i+=2)Tube(new V(x+i*5,5.9f,z+3),new V(x+i*5,8.06f,z+3),.245f,Steel);
        }
    }
}
}
