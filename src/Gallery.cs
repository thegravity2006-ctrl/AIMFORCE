using System;
using System.Collections.Generic;

namespace Forge {
partial class Port {
    public const float GalleryHeight=3.04f;
    public const float FlightX=1.9f,FlightZ=-3.80f,Going=.28f,Riser=GalleryHeight/16;
    public static int GallerySide(int number)=>number%2==0?-1:1;
    // Local X runs up the stairs. Local Z runs from the landing towards the parcel.
    public static V GalleryPoint(V room,int number,float x,float y,float z){
        int side=GallerySide(number);
        return room+new V(x*side,y,z*side);
    }
    public readonly List<V> galleries=new List<V>();
    void PlaceParcels(int seed){
        var slots=new Random(seed^0x45c679);
        galleries.Clear();
        for(int i=0;i<8;i++){
            V box=GalleryPoint(rooms[i],i+1,7.49f+slots.Next(-2,3)*.134f,GalleryHeight+.026f,2.35f+slots.Next(5)*.303f);
            galleries.Add(box);
            Barrier(box.x,box.y+.386f,box.z,1.27f,.78f,.9f);
        }
    }

    // Open upper windows on the gallery side. Sills, posts and lintels remain solid.
    void GalleryWindow(float x,float y,float z,int s,int accent){
        float wall=x+9*s;
        Wall(wall,y+3.544f,z,.36f,1.132f,2.67f,Steel,2);
        Wall(wall,y+5.829f,z,.36f,.662f,14,Concrete);
        for(int q=-1;q<=1;q+=2){
            Wall(wall,y+2.055f,z+4.16f*q,.36f,4.11f,5.66f,Concrete);
            Wall(wall,y+4.804f,z+5.83f*q,.36f,1.39f,2.33f,Concrete);
        }
        for(int j=-3;j<3;j++){
            float pz=z+(j+.5f)*1.54f;
            Wall(wall,y+4.81f,pz,.408f,1.416f,.109f,Steel,2);
            map.Box(wall+s*.219f,y+4.81f,pz,.124f,1.621f,.148f,accent,2);
        }
        map.Box(wall,y+4.108f,z,.66f,.073f,9.62f,Steel,2);
        map.Box(wall-s*.299f,y+4.041f,z,.053f,.076f,9.32f,accent,2);
        map.Box(wall+s*.316f,y+5.53f,z,1.04f,.121f,9.87f,accent,2);
        for(int j=-2;j<=2;j++)map.Box(wall+s*.40f,y+5.438f,z+1.76f*j,.048f,.062f,1.14f,0xffe2ab,4);
        for(int k=-1;k<=1;k+=2){
            float pz=z+6.05f*k;
            map.Box(wall+s*.21f,y+4.72f,pz,.081f,1.18f,1.22f,Steel,2);
            for(int j=0;j<6;j++)map.Box(wall+s*.279f,y+4.29f+.169f*j,pz,.156f,.081f,1.11f,gray,2);
        }
    }

    void Gallery(float x,float y,float z,int number,int accent){
        int s=GallerySide(number);
        V room=new V(x,y,z);
        ProcessBay(room,number);
        V P(float a,float b,float c)=>GalleryPoint(room,number,a,b,c);
        void B(float a,float b,float c,float w,float h,float d,int color,int mat=2){
            V p=P(a,b,c);
            map.Box(p.x,p.y,p.z,w,h,d,color,mat);
        }
        void SolidBox(float a,float b,float c,float w,float h,float d,int color){
            V p=P(a,b,c);
            Wall(p.x,p.y,p.z,w,h,d,color,2);
        }
        const int dark=0x1c2c30,deck=0x4e5958,warm=0xf8ac38,cold=0x68e1d4;
        const float start=FlightX,run=Going,rise=Riser,mid=FlightZ;
        // Each riser is below the 23 cm movement step. Solid under-stair cabinets
        // keep feet and the chase camera out of the sloping service space.
        for(int j=0;j<16;j++){
            float px=start+(j+.5f)*run,high=rise*(j+1);
            SolidBox(px,high/2,mid,run,high,1.7f,dark);
            B(px,high-.034f,mid,.279f,.066f,1.73f,deck);
            B(px-.116f,high+.004f,mid,.051f,.012f,1.56f,warm);
            for(int k=-1;k<=1;k+=2){
                B(px+.032f,high+.003f,mid+.54f*k,.109f,.007f,.24f,ink);
                B(px-.143f,high-.105f,mid+.64f*k,.012f,.034f,.171f,j%4==0?cold:gray,j%4==0?4:2);
            }
        }
        for(int k=-1;k<=1;k+=2){
            float rail=mid+k*.862f;
            for(int j=0;j<16;j++){
                float px=start+(j+.5f)*run,high=rise*(j+1);
                V b=P(px,high+.473f,rail);
                Barrier(b.x,b.y,b.z,run,1.072f,.072f);
            }
            for(int j=0;j<=4;j++){
                float px=start+run*4*j,high=rise*4*j;
                B(px,high+.489f,rail,.078f,1.095f,.078f,accent);
                B(px,high+.806f,rail,.087f,.074f,.087f,warm);
            }
            for(int j=0;j<3;j++){
                float high=.08f+j*.469f;
                map.Line(P(start,.05f+high,rail),P(6.38f,GalleryHeight+.05f+high,rail),j==2?.045f:.032f,j==2?warm:Steel);
            }
            if(k==1){
                for(int j=0;j<3;j++){
                    float a=3.90f+.85f*j;
                    B(a,.553f,-2.935f,.761f,1.015f,.064f,0x455354);
                    B(a,.584f,-2.894f,.641f,.894f,.026f,0x293839);
                    for(int l=0;l<5;l++)B(a,.247f+l*.052f,-2.872f,.477f,.024f,.022f,ink);
                    B(a-.243f,.79f,-2.853f,.048f,.201f,.077f,gray);
                    B(a+.17f,.87f,-2.875f,.142f,.036f,.017f,0x64caae,4);
                }
                B(5.478f,1.546f,-2.911f,1.37f,.696f,.068f,dark);
                HouseGraphic(P(5.478f,1.546f,-2.87f),V.Z*s,1.314f,.651f,s==1?8:9,false);
            }
        }

        SolidBox(7.57f,GalleryHeight-.109f,-.14f,2.38f,.218f,9.05f,deck);
        for(int j=0;j<12;j++){
            float pz=-4.28f+j*.753f;
            B(7.57f,GalleryHeight+.005f,pz,2.32f,.009f,.727f,j%2==0?0x586363:0x485452);
            for(int k=-1;k<=1;k+=2){
                B(7.57f+.944f*k,GalleryHeight+.013f,pz,.068f,.008f,.699f,j%3==2?dark:warm);
                B(7.57f+.792f*k,GalleryHeight+.014f,pz,.109f,.009f,.433f,Steel);
            }
        }
        for(int j=-1;j<=1;j++){
            float pz=mid+.54f+j*.24f;
            for(int k=-1;k<=1;k+=2)
                map.Line(P(7.49f,GalleryHeight+.023f,pz),P(7.49f+.26f*k,GalleryHeight+.023f,pz-.142f),.024f,warm);
        }
        for(int j=-1;j<=1;j+=2){
            float pz=j<0?-4.62f:4.31f;
            V b=P(7.56f,GalleryHeight+.526f,pz);
            Barrier(b.x,b.y,b.z,2.38f,1.065f,.081f);
            for(int k=0;k<3;k++)B(7.56f,GalleryHeight+.103f+k*.469f,pz,2.38f,.066f,.082f,k==2?warm:Steel);
            for(int k=0;k<=2;k++)B(6.417f+1.142f*k,GalleryHeight+.529f,pz,.074f,1.062f,.078f,Steel);
            SolidBox(6.472f,1.399f,j*2.824f,.178f,2.806f,.162f,Steel);
            for(int k=0;k<4;k++)B(6.472f,.222f+k*.249f,j*2.824f,.187f,.118f,.17f,warm);
            B(7.518f,2.736f,j*2.817f,2.42f,.184f,.174f,Steel);
            B(7.48f,2.704f,j*1.687f,1.444f,.094f,.225f,ink);
            B(7.48f,2.647f,j*1.687f,1.362f,.048f,.157f,cold,4);
        }
        V fence=P(6.418f,GalleryHeight+.52f,.687f);
        Barrier(fence.x,fence.y,fence.z,.086f,1.062f,7.273f);
        for(int j=0;j<3;j++)B(6.418f,GalleryHeight+.101f+j*.47f,.687f,.077f,.076f,7.27f,j==2?warm:Steel);
        for(int j=0;j<6;j++){
            float pz=-2.944f+1.449f*j;
            B(6.42f,GalleryHeight+.513f,pz,.083f,1.063f,.086f,Steel);
            B(6.42f,GalleryHeight+.443f,pz,.094f,.087f,.093f,cold,4);
            if(j<5){
                map.Line(P(6.422f,GalleryHeight+.129f,pz),P(6.422f,GalleryHeight+.544f,pz+1.45f),.016f,gray);
                map.Line(P(6.42f,GalleryHeight+.544f,pz),P(6.42f,GalleryHeight+.129f,pz+1.45f),.016f,gray);
            }
        }
        B(6.429f,2.88f,-.122f,.183f,.235f,9.19f,accent);
        B(6.32f,2.87f,.12f,.075f,.073f,2.61f,cold,4);
        B(6.351f,3.678f,1.42f,.12f,.637f,1.985f,dark);
        Sign(number,P(6.28f,3.678f,1.42f),V.X*(-s),1.89f,.588f);
        // Two lamps and a wall display above the landing and work zone.
        for(int k=-1;k<=1;k+=2){
            B(7.23f,5.509f,k*2.41f,1.15f,.092f,.294f,dark);
            B(7.23f,5.446f,k*2.41f,1.03f,.052f,.186f,0xffe3ad,4);
        }
        B(7.49f,4.663f,4.405f,2.04f,1.091f,.106f,dark);
        for(int k=-1;k<=1;k+=2)B(7.49f+k*.77f,4.08f,4.465f,.063f,.848f,.065f,Steel);
        HouseGraphic(P(7.49f,4.663f,4.344f),V.Z*(-s),1.963f,.984f,number-1,true);
        // Visible from the floor opposite the stair. Department-specific monitor.
        B(-8.737f,4.53f,.03f,.163f,2.15f,4.17f,Steel);
        HouseGraphic(P(-8.642f,4.53f,.03f),V.X*s,4.025f,2.018f,number-1,true);
        for(int k=-1;k<=1;k+=2)B(-8.59f,4.53f,2.033f*k,.095f,2.018f,.058f,cold,4);
    }
}
}
