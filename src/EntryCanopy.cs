using System;

namespace Forge {
partial class Port {
    // The main doors face north and south. Keep the original sill and clear
    // width, with a weather canopy, shallow drain and two raised light boxes.
    public int coveredDoors;
    void Shelter(float x,float y,float z,int s,int department,int paint){
        coveredDoors++;
        V outward=V.Z*s,root=new V(x,y,z)+outward*7;
        V P(float u,float h,float v)=>root+V.X*u+V.Y*h+outward*v;
        bool wide=department==1||department==4||department==6;
        float half=wide?3.11f:2.53f,reach=wide?2.96f:2.35f;
        int stripe=department==3||department==5||department==8?teal:Painted;
        V Edge(float side,float f)=>P(side,3.54f-.26f*f+.083f*(float)Math.Sin(f*Math.PI),.16f+f*reach);
        for(int k=0;k<6;k++){
            V a=Edge(0,k/6f),b=Edge(0,(k+1)/6f);
            V n=V.Cross((b-a)*s,V.X).Unit;
            map.Face((a+b)*.5f,V.X*half,(b-a)*.5f,n,0x314c57,2);
            map.Line(a-V.X*half,a+V.X*half,.027f,Steel);
        }
        for(int j=-3;j<=3;j++)map.Line(Edge(half*j/3,0)-V.Y*.014f,Edge(half*j/3,1)-V.Y*.032f,.039f,Steel);
        Barrier(x,y+3.398f,z+s*(7.16f+reach*.5f),2*half,.372f,reach);
        map.Box(x,y+3.261f,z+s*(7.16f+reach),half*2+.22f,.224f,.208f,stripe,2);
        map.Box(x,y+3.359f,z+s*(7.16f+reach),half*2+.28f,.047f,.25f,Steel,2);
        for(int side=-1;side<=1;side+=2){
            float end=side*half;
            V bracket=P(end,3.293f,reach+.12f);
            map.Line(P(end,4.53f,.31f),bracket,.033f,gray);
            map.Line(P(end,3.51f,.25f),bracket,.082f,Steel);
            map.Line(P(end,4.19f,.24f),P(end,4.61f,.24f),.091f,Steel);
            for(int j=0;j<3;j++)map.Disc(P(end,4.27f+.134f*j,.34f),outward,.031f,Stripe,2,6);
            map.Box(x+end,y+3.247f,bracket.z,.259f,.323f,.241f,ink,2);
            V outlet=P(end,3.02f,reach+.127f);
            Tube(outlet,bracket,.071f,gray,10);
            Tube(outlet,outlet+V.Y*.04f,.088f,ink,10);
            // The column of water is below the lip, over the centre of the grate.
            int start=map.count;
            for(int k=0;k<5;k++){
                V top=outlet+V.X*(k-2)*.02f;
                V bottom=top-V.Y*2.985f+outward*.101f;
                map.Face((bottom+top)*.5f,V.X*.0097f,(top-bottom)*.5f,outward,0xa3bec2,209);
            }
            for(int k=start;k<map.count;k++){
                map.v[k].u=map.v[k].p.x;
                map.v[k].v=(map.v[k].p.y-y)*.3311f;
            }
            V drain=P(end,.024f,reach+.218f);
            map.Box(drain.x,y+.015f,drain.z,.824f,.033f,.636f,Steel,2);
            map.Face(drain+V.Y*.013f,V.X*.376f,V.Z*.27f,V.Y,0x0b191c,2);
            for(int j=-6;j<=6;j++)map.Box(drain.x+.057f*j,y+.044f,drain.z,.026f,.015f,.542f,gray,2);
            V light=P(side*1.52f,3.133f,reach-.173f);
            map.Box(light.x,light.y,light.z,1.235f,.124f,.228f,ink,2);
            map.Box(light.x,light.y-.065f,light.z,1.148f,.045f,.183f,0xffedc5,4);
            map.Box(light.x,light.y+.103f,light.z,1.354f,.128f,.099f,Steel,2);
            // Emergency egress markers align with the existing frame.
            float u=side*2.081f;
            V marker=P(u,1.55f,.238f);
            map.Box(marker.x,marker.y,marker.z,.334f,.84f,.131f,Steel,2);
            map.Box(marker.x,y+1.73f,marker.z+s*.071f,.293f,.36f,.031f,ink,2);
            for(int j=0;j<4;j++)map.Box(marker.x,y+1.621f+.071f*j,marker.z+s*.101f,.22f,.018f,.025f,j==3?0x64f7db:teal,4);
            map.Box(marker.x,y+1.28f,marker.z+s*.082f,.242f,.114f,.051f,Stripe,2);
            for(int j=0;j<3;j++){
                float offset=3.83f+.158f*j;
                V plate=P(offset*side,2.787f,.19f);
                map.Line(plate,plate+V.X*(side*.157f)+V.Y*.273f,.032f,paint);
            }
            for(int j=0;j<5;j++){
                V a=P(1.42f*side,.036f,1.27f+j*.249f);
                map.Face(a,V.X*.196f,outward*.044f,V.Y,0xc3a16d,2);
            }
        }
        V mat=P(0,.031f,1.21f);
        map.Box(mat.x,y+.022f,mat.z,2.53f,.024f,1.73f,0x18252a,2);
        for(int j=-8;j<=8;j++)map.Box(mat.x,y+.043f,mat.z+.099f*j,2.463f,.019f,.059f,0x455153,2);
    }
}
}
