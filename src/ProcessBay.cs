using System;
namespace Forge {
partial class Port {
    // Display bays are set into the unoccupied outer corner opposite each staircase.
    // U goes along the wall, D is depth towards the aisle.
    void ProcessBay(V room,int number){
        int s=GallerySide(number);
        V outwards=V.X*s;
        V P(float u,float h,float d)=>room+new V((d-8.76f)*s,h,(3.31f+u)*s);
        void B(float u,float h,float d,float w,float height,float depth,int tint,int mat=2){
            V p=P(u,h,d);
            map.Box(p.x,p.y,p.z,depth,height,w,tint,mat);
        }
        void Shaft(float u,float h,float d,float length,float r,int tint,int seg=14){
            Tube(P(u,h,d),P(u,h,d+length),r,tint,seg);
        }
        void Disk(float u,float h,float d,float rad,int tint,int mat=2,float hole=0){
            map.Disc(P(u,h,d),outwards,rad,tint,mat,24,hole);
        }
        void Column(float u,float h,float d,float length,float r,int tint){
            Tube(P(u,h,d),P(u,h+length,d),r,tint,12);
        }
        const int iron=0x253237,liner=0x121f23,grayBlue=0x62767b,paper=0xe4e1cd,copper=0xb06036;
        int ribbon=new[]{0xd67b2c,0x3a8c95,0x397696,0xd4a355,0xe06d32,0x35786f,0x97a566,0x459597}[number-1];
        int lamp=(number==1 || number==4 || number==5)?0xffc573:0x72ebdf;
        V solid=P(0,1.47f,.663f);
        Barrier(solid.x,solid.y,solid.z,1.34f,2.94f,2.974f);
        B(0,.124f,.682f,3.01f,.194f,1.362f,iron);
        B(0,1.531f,.055f,2.925f,2.796f,.125f,0x3b494a);
        B(0,3.05f,.565f,3.042f,.182f,1.111f,ribbon);
        B(0,2.932f,.791f,2.573f,.065f,.187f,lamp,4);
        for(int j=-1;j<=1;j+=2){
            B(j*1.434f,1.565f,.331f,.102f,2.937f,.556f,iron);
            B(j*1.434f,1.616f,.626f,.09f,2.564f,.047f,grayBlue);
            B(j*1.407f,.475f,1.096f,.14f,.628f,.422f,ribbon);
            B(j*1.407f,.476f,1.318f,.081f,.184f,.044f,liner);
        }
        B(0,.217f,1.355f,2.83f,.06f,.055f,ribbon);
        for(int j=-3;j<=3;j++)B(.31f*j,.109f,1.384f,.223f,.037f,.03f,grayBlue);
        if(number==1 || number==4){
            // Roller conveyor and parcel scan hoop, or stacked shipping totes.
            void Parcel(float u,float h,float d,float w,float height,float depth,int paint){
                B(u,h+height*.5f,d,w,height,depth,paint,8);
                B(u,h+height-.071f,d,w+.02f,.077f,depth+.025f,iron);
                for(int k=-1;k<=1;k+=2)B(u+.331f*k*w,h+.5f*height,d,.037f,height+.024f,depth+.034f,grayBlue);
                B(u,h+.448f*height,d+depth*.5f,.343f,.187f,.023f,paper,8);
                for(int j=0;j<7;j++)B(u-.121f+j*.039f,h+.46f*height,d+depth*.5f+.014f,.009f+.009f*(j%3),.114f,.009f,liner);
            }
            if(number==1){
                B(0,.483f,.703f,2.74f,.501f,1.145f,grayBlue);
                for(int j=-8;j<=8;j++)Shaft(j*.151f,.821f,.253f,1.034f,.067f,j%2==0?Steel:0x93a09e,8);
                B(0,.764f,1.293f,2.711f,.139f,.072f,ribbon);
                Parcel(-.639f,.894f,.795f,.916f,.693f,.816f,0xac8b60);
                Parcel(.764f,.894f,.706f,.787f,.534f,.763f,0x776850);
                for(int j=-1;j<=1;j+=2)B(.14f,1.531f,.772f+.522f*j,.18f,1.617f,.13f,ribbon);
                B(.14f,2.345f,.772f,.186f,.182f,1.181f,iron);
                B(.14f,2.211f,.772f,.141f,.094f,.637f,0x67def1,4);
                B(.14f,1.736f,1.369f,.293f,.521f,.114f,iron);
                B(.14f,1.814f,1.431f,.207f,.228f,.022f,0x71d8b2,4);
            }else{
                for(int level=0;level<3;level++){
                    float h=.274f+.831f*level;
                    B(0,h,.709f,2.782f,.124f,1.217f,ribbon);
                    for(int j=-1;j<=1;j+=2)Parcel(j*.676f,h+.069f,.681f,1.109f,.624f,.908f,level==1?0x985732:0x4f6869);
                }
                for(int i=-1;i<=1;i++)B(1.289f*i,1.615f,1.264f,.081f,2.671f,.094f,Steel);
            }
        }else if(number==2){
            // Recirculation motor with a bolted inspection flange and return pipe.
            Shaft(-.283f,1.324f,.135f,.844f,.896f,ribbon,24);
            Shaft(-.283f,1.324f,.978f,.147f,.944f,iron,24);
            Disk(-.283f,1.324f,1.13f,.802f,grayBlue,2,.712f);
            Disk(-.283f,1.324f,1.134f,.66f,0x182d30);
            for(int k=0;k<12;k++){
                float a=k*.523599f;
                float u=(float)Math.Cos(a),v=(float)Math.Sin(a);
                Shaft(-.283f+.86f*u,1.324f+.86f*v,1.13f,.046f,.039f,paper,6);
                map.Line(P(-.283f+u*.285f,1.324f+v*.285f,1.154f),
                    P(-.283f+u*.566f-v*.214f,1.324f+v*.566f+u*.214f,1.153f),.054f,ribbon);
            }
            Shaft(-.283f,1.324f,1.141f,.13f,.287f,ribbon);
            Disk(-.283f,1.324f,1.273f,.16f,iron);
            Column(.962f,.216f,.678f,2.236f,.196f,copper);
            Tube(P(-.283f,2.486f,.678f),P(.959f,2.486f,.678f),.178f,copper);
            Column(-.283f,2.112f,.678f,.38f,.179f,copper);
            for(int j=0;j<4;j++)Column(.962f,.27f+.637f*j,.678f,.1f,.239f,Steel);
        }else if(number==3 || number==6){
            if(number==3){
                B(0,.696f,.752f,2.68f,.972f,1.094f,0x41565e);
                B(0,1.226f,.773f,2.817f,.095f,1.22f,grayBlue);
                for(int j=-1;j<=1;j++){
                    B(j*.88f,.698f,1.311f,.842f,.778f,.046f,iron);
                    B(j*.88f,.957f,1.357f,.29f,.05f,.082f,Steel);
                    B(j*.81f,1.344f,1.075f,.706f,.085f,.357f,liner);
                    for(int n=0;n<4;n++)B(j*.81f,1.399f,.98f+.069f*n,.623f,.024f,.041f,grayBlue);
                }
                B(0,2.1f,.394f,2.656f,1.371f,.427f,liner);
                HouseGraphic(P(0,2.1f,.615f),outwards,2.542f,1.27f,number-1,true);
            }else{
                for(int j=-1;j<=1;j++){
                    float u=j*.876f;
                    B(u,1.53f,.689f,.819f,2.595f,1.09f,liner);
                    B(u,2.624f,1.246f,.714f,.173f,.053f,ribbon);
                    for(int k=0;k<10;k++){
                        float h=.423f+k*.208f;
                        B(u,h,1.252f,.726f,.167f,.066f,grayBlue);
                        B(u-.138f,h,1.296f,.372f,.092f,.034f,liner);
                        B(u+.127f,h,1.294f,.088f,.037f,.015f,(k+j)%4==0?0xf9a955:lamp,4);
                        B(u+.245f,h,1.294f,.085f,.037f,.015f,lamp,4);
                    }
                }
            }
        }else if(number==5){
            B(0,.56f,.755f,2.691f,.677f,1.108f,iron);
            B(0,.977f,.719f,2.744f,.146f,1.268f,grayBlue);
            for(int j=0;j<3;j++){
                B(0,.343f+j*.207f,1.312f,2.474f,.132f,.038f,ribbon);
                B(0,.343f+j*.207f,1.353f,.564f,.041f,.076f,Steel);
            }
            Column(-.744f,1.044f,.754f,.227f,.337f,Steel);
            V[] pivots={P(-.744f,1.346f,.754f),P(-.305f,2.41f,.732f),P(.719f,2.031f,.785f)};
            for(int k=1;k<3;k++)Tube(pivots[k-1],pivots[k],.139f,ribbon);
            foreach(V p in pivots){
                Tube(p-outwards*.255f,p+outwards*.247f,.197f,iron);
                Tube(p+outwards*.247f,p+outwards*.281f,.105f,gray);
            }
            Column(.719f,1.531f,.785f,.51f,.087f,Steel);
            B(.719f,1.475f,.785f,.571f,.155f,.427f,ribbon);
            B(.719f,1.219f,.785f,.404f,.332f,.407f,0x796747);
        }else if(number==7){
            B(0,.821f,.615f,2.6f,1.204f,.867f,0x44534d);
            for(int j=-7;j<=7;j++)B(j*.168f,.819f,1.148f,.059f,1.008f,.236f,grayBlue);
            for(int j=-1;j<=1;j++){
                float u=j*.8f;
                Column(u,1.423f,.705f,1.063f,.117f,ink);
                for(int q=0;q<6;q++)Column(u,1.536f+.134f*q,.705f,.066f,.231f,paper);
                Column(u,2.346f,.705f,.158f,.174f,copper);
            }
            Tube(P(-.8f,2.507f,.705f),P(.8f,2.507f,.705f),.051f,copper);
            B(0,.907f,1.284f,.624f,.389f,.057f,iron);
            B(0,.933f,1.321f,.499f,.198f,.03f,lamp,4);
        }else{
            B(0,.604f,.695f,2.709f,.774f,1.196f,0x9ca99f);
            B(0,1.044f,.688f,2.791f,.104f,1.25f,iron);
            for(int j=-1;j<=1;j++){
                float u=j*.871f;
                B(u,.616f,1.314f,.762f,.676f,.051f,grayBlue);
                B(u,.849f,1.351f,.316f,.054f,.066f,iron);
                Column(u,1.108f,.632f,1.494f,.259f,iron);
                Column(u,1.237f,.632f,1.19f,.282f,j==0?0x3f797e:0x2e6078);
                for(int k=0;k<8;k++)B(u-.105f,1.336f+.133f*k,.926f,k%2==0?.139f:.075f,.019f,.022f,lamp,4);
                Column(u,2.392f,.632f,.17f,.334f,paper);
                for(int k=-1;k<=1;k++){
                    float n=u+k*.172f;
                    Column(n,1.098f,1.17f,.263f,.058f,0x93b8c0);
                    Column(n,1.361f,1.17f,.079f,.063f,k==0?copper:Steel);
                }
            }
        }
    }
}
}
