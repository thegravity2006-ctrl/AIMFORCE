using System;
namespace Forge {
partial class Port {
    // A sheet accelerates downwards as it leaves each outlet. Store stream coordinates for foam and ripples.
    void Spill(float x,int segment){
        const int rows=14,columns=44;
        V[,] points=new V[rows+1,columns+1];
        for(int row=0;row<=rows;row++)for(int col=0;col<=columns;col++){
            float t=(float)row/rows,b=(float)col/columns-.5f;
            double a=col*1.93+segment;
            float detail=(float)(.082*Math.Sin(a)+.052*Math.Cos(a*4.217));
            float width=4.83f+.23f*t+1.23f*t*t+detail*t;
            float z=150.875f-4.65f*t+detail*(.46f+t)+b*b*t*.73f;
            float y=4.592f-.724f*t-5.59f*t*t+detail*t;
            points[row,col]=new V(x+b*width,y,z);
        }
        for(int j=0;j<rows;j++)for(int k=0;k<columns;k++){
            V a=points[j,k],b=points[j,k+1],c=points[j+1,k],d=points[j+1,k+1];
            V n=V.Cross(b-a,c-a).Unit;
            int i=map.count;
            map.Tri(a,b,c,n,0x62b9c3,17);map.Tri(c,b,d,n,0x62b9c3,17);
            for(int v=i;v<map.count;v++){
                int id=v-i;
                map.v[v].u=(k+(id==1||id>=4?1:0))/(float)columns;
                map.v[v].v=(j+(id==2||id==3||id==5?1:0))/(float)rows;
            }
        }
        foreach(int s in new[]{-1,1}){
            map.Box(x+s*2.605f,4.21f,150.45f,.247f,1.158f,1.246f,Steel,2);
            map.Box(x+s*2.605f,4.67f,150.46f,.285f,.18f,1.32f,Painted,2);
        }
        // Broken foam at the hydraulic jump. Per-vertex flow coordinates
        // keep the crest animated even in the reflection view.
        for(int j=0;j<4;j++){
            float offset=.431f*j;
            V Crest(float s,float t){
                float fillet=.5f+.5f*(float)Math.Sin(3.1415927*s);
                float h=(float)Math.Sin(Math.PI*t)*(.53f-.073f*j)*fillet;
                return new V(x+(s-.5f)*(6.44f+.42f*j),CanalLevel-.079f+h,146.88f-1.31f*t-offset+.44f*(float)Math.Sin(8.73*s+j)+.22f*(float)Math.Cos(21*s));
            }
            for(int k=0;k<41;k++)for(int row=0;row<5;row++){
                float a=k/41f,b=(k+1)/41f,lo=row/5f,hi=(row+1)/5f;
                V pa=Crest(a,lo),pb=Crest(b,lo),pc=Crest(a,hi),pd=Crest(b,hi);
                map.Tri(pa,pb,pc,V.Cross(pb-pa,pc-pa).Unit,0xcaede4,35);
                map.Tri(pb,pd,pc,V.Cross(pd-pb,pc-pb).Unit,0xcaede4,35);
                for(int i=0;i<6;i++){
                    int v=map.count-6+i;
                    map.v[v].u=(i==0||i==2||i==5?a:b)+j*3.3f+segment*1.3f;
                    map.v[v].v=(i==0||i==1||i==3)?lo:hi;
                }
            }
        }
        map.Box(x,4.452f,150.523f,5.23f,.28f,.804f,ink,2);
        map.Box(x,4.83f,150.855f,5.29f,.125f,.148f,gray,2);
    }
    void Yards(){
        // The gantry, stairways and central span are visible from both banks.
        for(int s=-1;s<=1;s+=2){
            // Keep the centre clear behind the heading indicator.
            for(int j=-1;j<=1;j++)map.Box(j*.45f,6.86f,10.1f+s*.343f,.242f,.613f,.038f,0x88948b,2);
            Sign(9,new V(60*s,4.24f,125.963f),V.Z*-1,2.28f,.664f);
            Sign(10,new V(0,Deck+12.49f,160.5f+s*5.253f),V.Z*s,6.81f,1.72f);
            map.Box(s*10.62f,5.19f,80,.54f,2.49f,.529f,Steel,2);
            map.Box(s*10.62f,6.36f,80,.69f,.227f,.72f,Painted,2);
            map.Box(s*10.62f,5.58f,80,.614f,.12f,.612f,0xffcd73,4);
            map.Box(s*10.62f,4.14f,80,.517f,.439f,9.97f,Steel,2);
            Sign(15,new V(s*10.993f,5.403f,80),V.X*s,5.14f,1.45f);
            map.Box(s*10.62f,5.403f,80,.659f,1.52f,5.279f,Steel,2);
            map.Line(new V(s*10.62f,4.211f,75.2f),new V(s*10.62f,6.13f,77.81f),.106f,Painted);
            map.Line(new V(s*10.62f,4.211f,84.8f),new V(s*10.62f,6.13f,82.19f),.106f,Painted);
            Barrier(s*10.62f,5.224f,80,.69f,2.42f,9.93f);
            // Inspection decks over the spillways, outside the playable footprint.
            for(int j=0;j<4;j++){
                float x=(j*11+21.99f)*s;
                map.Box(x,4.681f,152.114f,10.59f,.426f,2.66f,Steel,2);
                map.Box(x,4.477f,150.799f,10.91f,.353f,.18f,Painted,2);
                map.Box(x,6.012f,150.839f,10.94f,.093f,.089f,Painted,2);
                Barrier(x,5.28f,152.114f,10.59f,1.62f,2.66f);
                for(int k=-2;k<=2;k++){
                    map.Box(x+2.19f*k,5.481f,150.839f,.064f,1.174f,.095f,Steel,2);
                    map.Line(new V(x+2.19f*k,2.97f,153.85f),new V(x+2.19f*k,4.43f,150.91f),.083f,Steel);
                }
            }
            for(int j=0;j<3;j++){
                float z=57+j*46;
                Sign(12,new V(s*11.114f,.804f,z),V.X*s,1.85f,.57f);
                map.Box(s*11,.802f,z,.182f,.65f,1.94f,Steel,2);
            }
            // Sidewall panel behind the starting zone and sector markings at the gate.
            Sign(10,new V(5.61f*s,2.15f,-17.81f),V.Z,4.74f,1.39f);
            Sign(s<0?1:2,new V(s*6.176f,3.916f,9.515f),V.Z*-1,1.925f,.603f);
            map.Box(s*6.176f,3.916f,9.625f,2.059f,.694f,.16f,ink,2);
            for(int j=0;j<3;j++){
                float u=s*5.713f;
                map.Box(u,2.463f+j*.379f,9.694f,.693f,.122f,.155f,0xdbc29a,2);
            }
            // Surface plates, bolts and small status lamps break up the entry frame.
            for(int k=0;k<5;k++){
                float y=1.2f*k+.384f;
                map.Box(s*5.73f,y,10.1f,.79f,.099f,.837f,0x2c373d,2);
                for(int j=-1;j<=1;j+=2)map.Disc(new V(s*5.73f+j*.273f,y,9.666f),V.Z*-1,.046f,gray,2,8);
            }
            for(int k=0;k<3;k++)map.Box(s*5.74f,4.92f+k*.226f,9.705f,.38f,.094f,.13f,k==2?0x48ebc6:0x1a282c,4);
        }
        Sign(12,new V(0,.796f,21.823f),V.Z*-1,2.11f,.63f);
        map.Box(0,.79f,21.911f,2.21f,.694f,.152f,Steel,2);
    }
}
}
