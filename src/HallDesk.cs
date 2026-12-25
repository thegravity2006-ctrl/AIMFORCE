using System;
namespace Forge {
partial class Port {
    // Secondary bays alternate diagonally. A low return and privacy panel bound an
    // alcove while the two axial corridors and loot approaches remain unobstructed.
    void HallDesk(V site,int q,int s,int kind,int paint){
        const int zinc=0x9ba5a2,ivory=0xd9d5c6,trim=0x334349,black=0x192728;
        float x=site.x+q*6.2f,z=site.z+s*4.81f;
        V P(float u,float h,float v)=>new V(x+u*q,h,z+v*s);
        void B(float u,float h,float v,float w,float hgt,float d,int c,int m=2){
            map.Box(x+u*q,h,z+v*s,w,hgt,d,c,m);
        }
        void Stop(float u,float h,float v,float w,float hgt,float d){
            Barrier(x+u*q,h,z+v*s,w,hgt,d);
        }
        // Keep the finish in object space, including both mirrored layouts.
        void Finish(float u,float h,float v,float w,float height,float d,int color,int mat){
            int start=map.count;
            B(u,h,v,w,height,d,color,mat);
            for(int i=start;i<map.count;i++){
                ref Vertex a=ref map.v[i];
                a.u=((a.p.x-x)*q-u)/w;
                a.v=mat==92?((a.p.z-z)*s-v)/d:(a.p.y-h)/height;
            }
        }
        void Poster(float u,float h,float v,float width,int id,bool lit=true){
            B(u,h,v,width+.116f,width*.5f+.129f,.136f,trim);
            HouseGraphic(P(u,h,v-.077f),V.Z*-s,width,width*.5f,id,lit);
        }
        // A floor-to-beam post, side wall and a translucent upper screen.
        float a=-2.213f;
        B(a,.77f,.235f,.161f,1.54f,3.382f,kind==0?0x87b0a6:trim);
        B(a,2.11f,.235f,.081f,1.13f,3.382f,kind==4?0x589771:0x395967,3);
        B(a,1.513f,.235f,.201f,.137f,3.441f,paint);
        B(a,2.735f,.235f,.19f,.163f,3.427f,Steel);
        Stop(a,1.401f,.235f,.211f,2.802f,3.445f);
        for(int j=-1;j<=1;j++){
            B(a,2.098f,.235f+j*1.689f,.21f,4.196f,.114f,Steel);
            Stop(a,2.098f,.235f+j*1.689f,.213f,4.196f,.114f);
        }
        B(a-.101f,.967f,.226f,.124f,.45f,1.75f,black);
        Sign(16+kind,P(a-.171f,.966f,.225f),V.X*-q,1.23f,.381f);
        B(.017f,3.551f,-.198f,3.866f,.191f,1.281f,trim);
        B(0,3.431f,-.195f,3.56f,.066f,.837f,kind==0||kind==2?0xadf0ee:0xffde9e,4);
        B(0,3.546f,-.877f,3.859f,.115f,.086f,paint);
        for(int j=-1;j<=1;j+=2)B(j*1.473f,3.918f,-.294f,.094f,.709f,.089f,zinc);
        Stop(.017f,3.551f,-.198f,3.866f,.191f,1.281f);
        Stop(0,.605f,-.759f,3.54f,.965f,.112f);
        Stop(0,1.093f,-.025f,3.711f,.103f,1.599f);
        B(0,.171f,-.786f,3.541f,.171f,.107f,black);
        for(int j=-1;j<=1;j++){
            float u=1.167f*j;
            Finish(u,.635f,-.755f,1.087f,.752f,.076f,kind==0?0xc4d4ce:kind==4?0x71897a:kind==5?0x93816a:0x687877,90);
            B(u,.864f,-.835f,.355f,.039f,.038f,trim);
            if(j==0){
                B(u,.474f,-.81f,.448f,.226f,.029f,trim);
                Plate(P(u,.474f,-.828f),V.Z*-s,.425f,.209f,kind*256,4352,256,128);
            }
        }
        Finish(0,.036f,-1.453f,3.435f,.01f,1.011f,0x505d58,92);
        B(0,1.133f,-.789f,3.74f,.101f,.089f,paint);
        if(kind==0){
            // Reception, observation readout and two wall-mounted cubby units.
            Poster(.176f,2.523f,.51f,1.826f,10);
            Stop(.176f,2.523f,.51f,1.956f,1.061f,.159f);
            for(int t=-1;t<=1;t+=2){
                B(t*1.479f,2.067f,.327f,.549f,1.862f,.742f,ivory);
                Stop(t*1.479f,2.067f,.327f,.549f,1.862f,.742f);
                for(int j=0;j<5;j++){
                    float h=1.362f+.317f*j;
                    B(t*1.479f,h,-.079f,.469f,.279f,.056f,j==2?paint:0x8ba199);
                    B(t*1.479f,h,-.118f,.162f,.042f,.029f,black);
                }
            }
            B(-.51f,1.194f,-.122f,.743f,.122f,.411f,zinc);
            B(-.51f,1.445f,-.146f,.119f,.411f,.147f,Steel);
            B(-.51f,1.672f,-.263f,1.063f,.601f,.136f,trim);
            Plate(P(-.51f,1.672f,-.337f),V.Z*-s,.947f,.474f,1536,4352,256,128);
            B(.176f,1.789f,.624f,.143f,1.38f,.137f,Steel);
            Stop(.176f,1.789f,.624f,.143f,1.38f,.137f);
            Stop(.588f,1.236f,-.171f,.528f,.198f,.46f);
            Stop(-.51f,1.561f,-.211f,1.067f,.866f,.369f);
            for(int j=0;j<4;j++){
                B(.588f,1.157f+.047f*j,-.171f,.528f,.045f,.46f,j==2?paint:ivory,8);
                B(.748f,1.158f+.047f*j,-.415f,.118f,.034f,.033f,0x42776d);
            }
        }else if(kind==1){
            for(int j=-8;j<=8;j++){
                float u=j*.207f;
                Tube(P(u,1.239f,-.726f),P(u,1.239f,.675f),.086f,j%3==0?0x6f8587:zinc,8);
            }
            B(0,1.234f,-.714f,3.651f,.203f,.106f,paint);
            Stop(0,1.226f,0,3.567f,.204f,1.459f);
            for(int j=0;j<2;j++){
                float u=-1.018f+1.318f*j,h=.657f+.223f*j;
                Finish(u,1.317f+h*.5f,0,1.062f,h,1.056f,j==0?0xb99265:0x899484,91);
                Stop(u,1.317f+h*.5f,0,1.062f,h,1.056f);
                B(u,1.331f+h*.5f,0,.112f,h+.046f,1.098f,0x5a4c38);
                B(u+.242f,1.721f,-.546f,.302f,.212f,.021f,ivory);
                for(int k=-3;k<=3;k++)B(u+.242f+.028f*k,1.678f,-.56f,.013f,.077f,.009f,ink);
            }
            // The scan gate straddles the belt. The monitor bolts to the outer post.
            for(int t=-1;t<=1;t+=2){
                B(.964f,1.889f,t*.637f,.132f,1.554f,.137f,Steel);
                Stop(.964f,1.889f,t*.637f,.132f,1.554f,.137f);
            }
            B(.964f,2.68f,0,.196f,.134f,1.417f,paint);
            Stop(.964f,2.68f,0,.196f,.134f,1.417f);
            B(1.411f,1.958f,.34f,.127f,1.64f,.131f,paint);
            Stop(1.411f,1.958f,.34f,.127f,1.64f,.131f);
            Poster(1.437f,2.624f,.21f,.714f,3);
            Stop(1.437f,2.624f,.21f,.83f,.486f,.136f);
            B(1.412f,1.489f,-.407f,.572f,.339f,.426f,trim);
            Stop(1.412f,1.489f,-.407f,.572f,.339f,.426f);
        }else if(kind==2||kind==3){
            int lit=kind==2?0x6cd4db:0xffaf4a;
            B(0,2.18f,.493f,3.483f,2.095f,.49f,black);
            Stop(0,2.18f,.411f,3.475f,2.095f,.671f);
            Poster(-.42f,2.478f,.11f,2.283f,kind==2?12:13);
            Stop(-.42f,2.478f,.11f,2.399f,1.27f,.136f);
            B(-.42f,2.478f,.216f,1.949f,.85f,.113f,Steel);
            B(-.42f,1.498f,.21f,2.114f,.397f,.109f,Steel);
            for(int k=-1;k<=1;k++){
                float u=k*.737f-.413f;
                B(u,1.529f,.065f,.666f,.498f,.26f,trim);
                map.Disc(P(u,1.541f,-.081f),V.Z*-s,.172f,ivory,2,14);
                Stop(u,1.529f,.065f,.666f,.498f,.26f);
                Stop(u,1.205f,-.363f,.617f,.124f,.532f);
                map.Line(P(u,1.541f,-.095f),P(u+.074f*k,1.639f,-.095f),.008f,black);
                B(u,1.205f,-.363f,.617f,.124f,.532f,Steel);
                for(int j=0;j<5;j++)B(u-.217f+.11f*j,1.298f,-.402f,.064f,.067f,.142f,j==2?lit:zinc);
            }
            for(int j=0;j<8;j++){
                B(1.202f,1.34f+.233f*j,.126f,.741f,.177f,.29f,trim);
                B(1.017f,1.338f+.233f*j,-.032f,.264f,.066f,.033f,black);
                B(1.429f,1.338f+.233f*j,-.038f,.087f,.046f,.031f,j==5?0xfd865b:lit,4);
            }
            Stop(1.202f,2.1555f,.126f,.741f,1.808f,.29f);
            B(1.199f,1.314f,-.39f,.706f,.36f,.488f,kind==3?paint:Steel);
            Stop(1.199f,1.314f,-.39f,.706f,.36f,.488f);
            if(kind==3)Plate(P(1.06f,1.315f,-.64f),V.Z*-s,.373f,.187f,1792,4352,256,128);
            for(int t=0;t<3;t++){
                float h=3.163f+t*.119f;
                Tube(P(1.28f-.29f*t,3.071f,.395f),P(1.28f-.29f*t,h,.395f),.043f,paint,6);
                Tube(P(1.28f-.29f*t,h,.395f),P(1.28f-.29f*t,h,2.061f),.043f,paint,6);
            }
        }else if(kind==4){
            // A vertical nursery with suspended irrigation lines.
            for(int j=-1;j<=1;j+=2){
                B(j*1.723f,2.28f,0,.092f,2.41f,1.173f,0x477b65);
                Stop(j*1.723f,2.28f,0,.112f,2.41f,1.173f);
            }
            for(int j=0;j<3;j++){
                float y=1.232f+.719f*j;
                Stop(0,y,0,3.407f,.135f,1.099f);
                B(0,y,0,3.407f,.135f,1.099f,0x95634b);
                B(0,y+.069f,0,3.32f,.027f,.994f,0x422f24);
                B(0,y-.084f,0,3.216f,.028f,.088f,0xc5efbc,4);
                for(int k=-4;k<=4;k++){
                    V root=P(.365f*k,y+.066f,.133f*(k%2));
                    for(int l=0;l<4;l++){
                        float phase=1.572f*l+.387f*k+j;
                        V dir=new V((float)Math.Cos(phase),0,(float)Math.Sin(phase));
                        Bough(root,dir*.217f+V.Y*(.333f+.041f*l),V.Cross(dir,V.Y)*.155f,l%2==1?0x8da940:0x7f9d48);
                    }
                }
            }
            Tube(P(-1.711f,3.24f,-.341f),P(1.711f,3.24f,-.341f),.043f,Steel,7);
            for(int j=-3;j<=3;j++)B(j*.436f,3.147f,-.346f,.068f,.184f,.065f,0x628577);
        }else{
            Poster(-.344f,2.326f,.496f,2.388f,15,false);
            Stop(-.344f,2.326f,.496f,2.519f,1.329f,.149f);
            for(int k=-2;k<=2;k++){
                float y=2.14f+.303f*k;
                B(1.267f,y,.241f,.71f,.282f,.569f,0x8e7558);
                B(1.267f,y,-.063f,.264f,.121f,.047f,ivory);
            }
            Stop(1.267f,2.14f,.241f,.731f,1.52f,.593f);
            B(-.344f,1.766f,.622f,.156f,1.295f,.179f,Steel);
            Stop(-.344f,1.766f,.622f,.156f,1.295f,.179f);
            B(1.267f,1.256f,.241f,.728f,.272f,.597f,trim);
            Stop(1.267f,1.256f,.241f,.728f,.272f,.597f);
            Stop(-1.31f,1.328f,.036f,.157f,.388f,1.053f);
            B(0,1.153f,-.051f,1.941f,.039f,1.023f,0xd9c28d,8);
            for(int k=0;k<3;k++)Tube(P(-1.31f,1.211f+.119f*k,-.49f),P(-1.31f,1.211f+.119f*k,.563f),.076f,k==1?sand:ivory,8);
            HouseGraphic(P(0,1.178f,-.04f),V.Y,1.581f,.791f,15,false,q);
            for(int j=-1;j<=1;j+=2)map.Line(P(.98f+j*.242f,1.167f,-.453f),P(.98f,1.797f,-.453f),.024f,Steel);
            B(.98f,1.836f,-.453f,.472f,.18f,.206f,paint);
            Stop(.98f,1.836f,-.453f,.472f,.18f,.206f);
            Stop(.98f,1.976f,-.473f,.244f,.172f,.459f);
        }
    }
}
}
