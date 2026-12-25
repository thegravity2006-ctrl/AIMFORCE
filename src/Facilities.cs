using System;
namespace Forge {
partial class Port {
    void Tube(V a,V b,float radius,int color,int sides=10){
        V f=(b-a).Unit,x=V.Cross(f,Math.Abs(f.y)>.91f?V.X:V.Y).Unit,y=V.Cross(f,x);
        V last=x;
        for(int i=1;i<=sides;i++){
            double angle=Math.PI*i*2/sides;
            V dir=x*(float)Math.Cos(angle)+y*(float)Math.Sin(angle),n=(last+dir).Unit;
            map.Face((a+b)*.5f+(last+dir)*(radius*.5f),(dir-last)*(radius*.5f),(b-a)*.5f,n,color,2);
            last=dir;
        }
        map.Disc(a,f*-1,radius,color,2,sides);map.Disc(b,f,radius,color,2,sides);
    }
    void Controls(float x,float z,float y,int number,int accent){
        int light=number%2==0?0x75d1e5:0x60e4ba;
        foreach(int s in new[]{-1,1}){
            float panel=z+s*6.804f;
            map.Box(x,y+4.65f,panel,3.3f,1.87f,.046f,ink,2);

            for(int side=-1;side<=1;side+=2){
                map.Box(x+side*5.27f,y+3.14f,panel,6.94f,.14f,.12f,accent,2);
                map.Box(x+side*5.27f,y+.47f,panel,6.94f,.88f,.062f,Steel,2);
                map.Box(x+side*5.27f,y+4.57f,panel,6.33f,1.49f,.052f,0x304959,3);
                for(int k=-2;k<=2;k++)map.Box(x+side*5.27f+1.27f*k,y+4.57f,panel,.071f,1.51f,.105f,Steel,2);
            }
            float bx=x+s*5.05f,bz=z+s*6.35f;
            Wall(bx,y+.51f,bz,3.49f,1.02f,.92f,0x39444a,2);
            map.Box(bx,y+1.043f,bz,3.58f,.076f,1.012f,0x9e9e8b,2);
            Wall(bx,y+1.69f,bz,3.28f,1.19f,.23f,ink,2);
            for(int t=-1;t<=1;t++){
                float px=bx+1.056f*t;
                map.Box(px,y+1.74f,bz-.121f*s,.997f,.89f,.022f,0x091e23,4);
                map.Box(px,y+2.064f,bz-.141f*s,.85f,.05f,.021f,light,4);
                for(int j=-4;j<=4;j++){
                    float h=.07f+.33f*Math.Abs((float)Math.Sin(j*1.77f+number+t));
                    map.Box(px+j*.086f,y+1.42f+h*.5f,bz-.135f*s,.051f,h,.017f,light,4);
                }
                map.Box(px,y+1.098f,bz-s*.324f,.72f,.038f,.25f,ink,2);
                for(int j=0;j<3;j++)map.Box(px,y+1.12f,bz-s*(.25f+j*.066f),.57f,.018f,.017f,gray,2);
            }
            float ceiling=y+(s==GallerySide(number)?6.242f:5.86f);
            for(int t=-1;t<=1;t+=2){
                float q=x+s*(7.66f+t*.29f);
                Tube(new V(q,y+.23f,z-6.7f),new V(q,ceiling-.49f,z-6.7f),.147f,t==1?accent:Steel);
                Tube(new V(q,ceiling-.47f,z-6.71f),new V(q,ceiling-.47f,z+6.74f),.148f,t==1?accent:Steel);
                for(int k=-2;k<=2;k++)map.Box(q,ceiling-.47f,z+k*2.6f,.338f,.34f,.112f,gray,2);
            }
            float fx=x+5.8f*s;
            for(int k=-1;k<=1;k++){
                map.Box(fx,y+5.78f,z+k*4.9f,5.71f,.18f,.2f,Steel,2);
                map.Box(x+s*2.14f,y+2.33f,z+k*6.98f,.22f,.045f,.45f,Stripe,2);
            }
            for(int t=-1;t<=1;t+=2){
                float edge=z+t*7.26f;
                map.Box(x+8.61f*s,y+3.02f,edge,.28f,6.08f,.24f,Steel,2);
                map.Box(x+8.61f*s,y+1.04f,edge,.32f,1.98f,.29f,accent,2);
                map.Box(x+8.61f*s,y+1.66f,edge,.33f,.27f,.3f,Stripe,2);
                map.Box(x+5.26f*s,y+3.48f,edge,6.82f,.127f,.69f,Steel,2);
                for(int j=0;j<3;j++){
                    float px=x+s*(3.57f+j*1.47f);
                    map.Box(px,y+1.76f,edge,1.34f,.92f,.16f,Steel,2);
                    for(int n=-3;n<=3;n++)map.Box(px,y+1.75f+n*.112f,edge+.093f*t,1.22f,.041f,.095f,0x838983,2);
                }
                Tube(new V(x+s*9.27f,y+.16f,z+t*5.1f),new V(x+s*9.27f,y+6.02f,z+t*5.1f),.125f,accent);
                for(int n=0;n<4;n++)map.Box(x+s*9.27f,y+.4f+n*1.64f,z+t*5.1f,.31f,.09f,.31f,Steel,2);
            }
            for(int t=-1;t<=1;t+=2){
                float px=x+s*1.61f;
                map.Box(px,y+.044f,z+t*4.38f,.1f,.01f,5.21f,Stripe,2);
                map.Box(x+t*5.22f,y+.044f,z+s*1.37f,6.9f,.01f,.1f,Stripe,2);
            }
        }
    }
    void Utilities(){
        foreach(int s in new[]{-1,1}){
            for(int i=0;i<4;i++){
                float x=s*75,z=32+i*35;
                Wall(x,6.1f,z,.42f,12.2f,.42f,Steel,2);
                map.Box(x,11.75f,z,5.36f,.19f,.28f,Steel,2);
                map.Box(x,1.16f,z,.46f,1.63f,.46f,Painted,2);
                for(int j=-1;j<=1;j++){
                    float wire=x+j*2.34f;
                    for(int n=0;n<4;n++)map.Box(wire,11.91f+n*.12f,z,.29f,.075f,.29f,sand,2);
                    if(i<3){
                        V a=new V(wire,12.28f,z);
                        for(int k=1;k<=12;k++){
                            V b=new V(wire,12.28f-1.37f*(float)Math.Sin(k*Math.PI/12),z+35*k/12f);
                            map.Line(a,b,.033f,ink);a=b;
                        }
                    }
                }
            }
            for(int k=-1;k<=1;k+=2){
                float x=k*10.64f;
                foreach(int z in Crossings){
                    map.Box(x,.28f,z+s*4.84f,.96f,.56f,.86f,gray,2);
                    map.Box(x,1.73f,z+s*4.84f,.55f,.89f,.61f,Painted,2);
                    for(int j=0;j<4;j++)map.Box(x,1.41f+j*.21f,z+s*4.84f,.56f,.067f,.63f,Stripe,2);
                }
            }
            for(int i=0;i<=8;i++){
                float x=i*2.66f-10.64f,y=1.19f+(i%2)*2.73f,z=80+s*4.84f;
                map.Box(x,y,z,.78f,.51f,.36f,0x994621,2);
                for(int j=0;j<4;j++)map.Box(x+(j%2-.5f)*.53f,y+(j/2-.5f)*.26f,z,.077f,.076f,.402f,Steel,2);
            }
            for(int j=0;j<=5;j++){
                float x=-9.83f+j*3.94f;
                map.Box(x,4.24f,80+s*4.84f,.19f,.33f,.24f,Steel,2);
                map.Box(x,4.49f,80+s*4.84f,.27f,.35f,.28f,0xffae47,4);
            }
            for(int i=0;i<12;i++){
                float z=25.7f+i*10.72f;
                map.Box(s*10.85f,-.68f,z,.33f,1.34f,.21f,Steel,2);
                map.Box(s*10.63f,-.68f,z,.34f,.34f,.27f,Steel,2);
            }
            Tube(new V(s*10.48f,-.62f,22),new V(s*10.48f,-.62f,154),.193f,0x9e5735);
            for(int i=0;i<19;i++){
                float x=(i+.5f)*5.62f*s;
                map.Box(x,1.7f,-17.81f,.36f,3.69f,.34f,Steel,2);
                map.Box(x,3.42f,-17.81f,5.73f,.195f,.3f,Steel,2);
                map.Box(x,1.03f,-17.88f,5.63f,.36f,.21f,0x777b6e,2);
                map.Box(x,3.67f,-17.81f,.36f,.19f,.32f,0xffbe66,4);
            }
            for(int j=0;j<3;j++){
                float x=s*(4.74f+j*.24f);
                map.Box(x,6.72f,9.74f,.115f,.57f,.1f,0xffb246,4);
            }
            for(int j=0;j<6;j++){
                float x=s*(6.53f+j*.25f);
                map.Box(x,.049f,2.87f,.098f,.009f,4.11f,Stripe,2);
            }
            Wall(6.54f*s,1.08f,9.69f,1.19f,2.16f,.87f,Steel,2);
            map.Box(s*6.54f,1.47f,9.235f,.88f,.62f,.068f,ink,2);
            for(int j=0;j<4;j++)map.Box(s*6.54f,1.24f+j*.123f,9.19f,.49f+(j%3)*.12f,.044f,.03f,j==0?Painted:0x66e9b3,4);
            for(int j=0;j<3;j++)map.Box(s*6.54f,.61f+j*.125f,9.21f,.88f,.057f,.07f,ink,2);
        }
    }
}
}
