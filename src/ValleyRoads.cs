using System;
using System.Collections.Generic;

namespace Forge {
partial class Port {
    public struct AccessLane {
        public V start,end,post;
        public int camp,road;
        public int Side=>Math.Sign(end.x-start.x);
        public float Bottom=>2*(float)Math.Floor((start.z-4.64f)/2);
        public float Top=>2*(float)Math.Ceiling((start.z+4.64f)/2);
        public float Bend(float u)=>start.z+(end.z-start.z)*u*u*(3-2*u);
        public V At(float u)=>new V(start.x+(end.x-start.x)*u,0,Bend(u));
    }
    public readonly List<AccessLane> lanes=new List<AccessLane>();
    void SurveyRoads(){
        // Derive access from the rolled camp centres without consuming any of
        // the random numbers used for expeditions or patrols.
        lanes.Clear();
        for(int row=0;row<4;row++)for(int col=0;col<5;col++){
            int index=8+5*row+col;
            V p=camps[index].at;
            int side=col<2?1:col>2?-1:(row%2==0?1:-1);
            int road=side>0?col:col+1;
            V to=new V(p.x-26.42f*side,0,p.z-14.55f);
            float z=to.z+((row+col)%2==0?7:-7);
            // Keep short connectors drivable when a random camp rolls close
            // to a bend. Use the same mouth on the terrain, render and M map.
            float offset=z-to.z;
            for(int pass=0;pass<5;pass++){
                float available=side*(to.x-Highway(false,road,z))-4.31f;
                if(available>Math.Abs(offset)*2.19f+4)break;
                offset*=.62f;z=to.z+offset;
            }
            float highway=Highway(false,road,z);
            V from=new V(highway+4.31f*side,0,z);
            lanes.Add(new AccessLane{start=from,end=to,camp=index,road=road,post=new V(Highway(false,road,z+6.2f)+5.84f*side,0,z+6.2f)});
        }
        NorthLanes();
    }
    float LaneClearance(float x,float z,float distance){
        foreach(var lane in lanes){
            if(Math.Abs(z-lane.start.z)>26)continue;
            float dx=lane.end.x-lane.start.x;
            float u=Round.Clamp((x-lane.start.x)/dx,0,1);
            float offset=Math.Max(Math.Abs(x-lane.start.x-dx*u),Math.Abs(z-lane.Bend(u)));
            distance=Math.Min(distance,offset-4.39f);
            if(distance<=0)return 0;
        }
        return distance;
    }
    void LayRoads(){
        foreach(var lane in lanes){
            V p=lane.post;
            int side=Math.Sign(lane.end.x-lane.start.x);
            int kind=camps[lane.camp].kind;
            int paint=Paints[kind];
            float len=Math.Abs(lane.end.x-lane.start.x);
            for(int j=0;j<22;j++){
                V a=lane.At(j/22f)+V.Y*.011f,b=lane.At((j+1)/22f)+V.Y*.011f;
                V edge=V.Z*3.66f;
                map.Tri(a-edge,a+edge,b-edge,V.Y,0x796342,36);
                map.Tri(b-edge,b+edge,a+edge,V.Y,0x796342,36);
                for(int k=0;k<6;k++){
                    int v=map.count-6+k;
                    map.v[v].u=len*(j+(k<2||k==5?0:1))/22f;
                    map.v[v].v=k==0||k==2||k==3?-3.66f:3.66f;
                }
            }
            // A two-sided cantilever with the same symbol as this run's actual building.
            Wall(p.x,.47f,p.z,.62f,.94f,.58f,Concrete);
            Wall(p.x,3.31f,p.z,.202f,4.96f,.199f,Steel,2);
            for(int k=0;k<3;k++)map.Box(p.x,1.07f+.2f*k,p.z,.227f,.086f,.229f,Stripe,2);
            V top=p+V.Y*5.69f;
            map.Line(top,top-V.X*side*4.72f,.123f,Steel);
            map.Line(top-V.Y*1.19f,top-V.X*side*1.57f,.083f,Steel);
            map.Box(p.x,5.91f,p.z,.244f,.162f,.236f,0xffaf54,4);
            V board=p+V.Y*4.759f-V.X*side*2.51f;
            Wall(board.x,board.y,board.z,4.33f,1.19f,.218f,ink,2);
            map.Box(board.x,5.409f,board.z,4.49f,.127f,.446f,paint,2);
            map.Box(board.x,4.134f,board.z,4.41f,.108f,.291f,Steel,2);
            for(int sign=-1;sign<=1;sign+=2){
                Sign(16+kind,board-V.X*side*.504f+V.Z*sign*.114f,V.Z*sign,3.28f,1.024f);
                V point=board+V.X*side*1.943f+V.Z*sign*.118f;
                for(int k=-1;k<=1;k+=2){
                    V line=new V(.334f*side,k*.327f,0);
                    map.Face(point-line*.5f,line*.5f,V.Cross(line,V.Z).Unit*.067f,V.Z*sign,0xffcb78,4);
                }
                map.Face(point-V.X*side*.37f,V.X*.32f,V.Y*.065f,V.Z*sign,0xffcb78,4);
                map.Box(board.x,5.318f,p.z+.135f*sign,3.63f,.052f,.049f,0xffdf9e,4);
            }
            for(int k=0;k<2;k++)map.Box(p.x-side*(1.12f+2.82f*k),5.56f,p.z,.081f,.34f,.104f,Steel,2);
            DriveApron(lane);
        }
    }
    // The retaining wall follows the original boundary. The deeper gate
    // panels also receive their own collision bounds.
    void RetainingWall(int side){
        float x=side*337.794f;
        int colour=side>0?0x43747c:0x985c37;
        for(int j=0;j<79;j++){
            float z=-480+8*j;
            map.Box(x,5.54f,z,.132f,11.08f,.496f,0x746f62);
            map.Box(x,9.22f,z,.134f,.473f,8,colour,2);
            map.Box(x,1.04f,z,.148f,1.37f,.68f,0x504b42);
            if(j%3==0){
                map.Box(x,11.48f,z,.27f,1.139f,1.3f,Steel,2);
                map.Box(x-side*.159f,11.43f,z,.096f,.23f,.944f,0xe3c386,4);
            }
        }
        map.Box(x,11.946f,-166,.45f,.379f,636,Steel,2);
        for(int row=0;row<4;row++){
            float z=-468+row*120;
            map.Box(x-side*.107f,3.54f,z,.112f,7.08f,10.86f,ink,2);
            for(int s=-1;s<=1;s+=2){
                map.Box(x-side*.171f,3.82f,z+s*5.53f,.271f,7.64f,.632f,Steel,2);
                map.Box(x-side*.183f,3.2f,z+s*2.54f,.11f,6.36f,5.01f,colour,2);
                for(int i=-5;i<=5;i++)map.Box(x-side*.241f,3.11f,z+s*2.54f+i*.421f,.088f,5.96f,.099f,Steel,2);
                map.Box(x-side*.26f,6.97f,z+s*4.92f,.24f,.217f,.741f,0xff6037,4);
                for(int i=0;i<5;i++){
                    V edge=new V(x-side*.312f,1.26f,z+s*(.99f+.716f*i));
                    map.Line(edge,edge+new V(0,.51f,.32f*s),.099f,Stripe);
                }
            }
            map.Box(x-side*.218f,7.56f,z,.317f,.306f,11.88f,Painted,2);
            map.Box(x-side*.242f,6.93f,z,.239f,.154f,5.18f,gray,2);
            map.Box(x-side*.397f,1.027f,z,.076f,.16f,10.23f,Painted,2);
            Barrier(x-side*.23f,3.97f,z,.562f,7.94f,11.91f);
            // Short asphalt apron at each closed service portal.
            map.Face(new V(side*332.59f,.017f,z),V.X*4.66f,V.Z*4.31f,V.Y,0x46484a,2);
            for(int i=-5;i<=5;i++)map.Face(new V(side*333,.021f,z+i*.76f),V.X*1.39f,V.Z*.147f,V.Y,0xcab372,2);
        }
    }
}
}
