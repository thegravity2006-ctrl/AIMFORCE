using System;
using System.Collections.Generic;
namespace Forge {
partial class Port {
    public readonly List<V> roadLamps=new List<V>();
    public int signedCorners,driveMouths;
    const int Chalk=0xe4e0ca;
    bool AtDrive(int column,int side,float z){
        foreach(var lane in lanes)if(lane.road==column&&lane.Side==side&&z>=lane.Bottom&&z<=lane.Top)return true;
        return false;
    }
    // The end points lie on existing pavement strip vertices. Storing the
    // outside distance separately lets the asphalt fade into the verge.
    void Apron(V a,V b,V c,float wa=0,float wb=0,float wc=0){
        map.Tri(a,b,c,V.Y,0x515456,49);
        map.v[map.count-3].u=wa;map.v[map.count-2].u=wb;map.v[map.count-1].u=wc;
    }
    void BendEdge(V start,V tangent,V end,V inside,V outside,int tint,float skirt){
        V last=start,outer=default;
        for(int j=1;j<=10;j++){
            float t=j*.1f,k=1-t;
            V p=start*(k*k)+tangent*(2*k*t)+end*(t*t);
            V old=last;
            V d=(p-old).Unit;
            V normal=V.Cross(V.Y,d).Unit;
            if(V.Dot(normal,outside)<0)normal=normal*-1;
            if(j==1)outer=old+normal*skirt;
            V border=p+normal*skirt;
            Apron(inside,old,p);
            Apron(old,p,outer,0,0,1);Apron(p,outer,border,0,1,1);
            map.Face((p+old)*.5f+V.Y*.006f,(p-old)*.551f,normal*.065f,V.Y,tint,50);
            if(j==5||j==8)map.Face(p+normal*.227f+V.Y*.01f,d*.083f,normal*.045f,V.Y,0xffc56a,4);
            last=p;outer=border;
        }
    }
    void Junction(int row,int col){
        float x=-320+128*col,z=-468+120*row;
        V j=new V(x,.038f,z);
        bool village=(col+row*3)%4==1;
        for(int s=-1;s<=1;s+=2){
            for(int k=-1;k<=1;k+=2){
                V a=HighwayPoint(true,row,x+s*8)+V.Z*(k*4.02f)+V.Y*j.y;
                V b=HighwayPoint(false,col,z+k*8)+V.X*(s*4.02f)+V.Y*j.y;
                V tangent=j+new V(s*4.02f,0,k*4.02f);
                BendEdge(a,tangent,b,tangent-new V(s*.74f,0,k*.74f),new V(s,0,k),Stripe,1.67f);
                signedCorners++;
            }
            // Hold lines for the local north/south lanes. Crossings sit between
            // the hold line and the through road, away from the turning radius.
            float y=village?10.86f:8.97f;
            V stop=HighwayPoint(false,col,z+y*s)-V.X*(s*1.991f)+V.Y*.033f;
            map.Face(stop,V.X*1.865f,V.Z*.157f,V.Y,Chalk,50);
            if(village){
                for(int m=-4;m<=4;m++){
                    V p=HighwayPoint(false,col,z+s*8.76f)+V.X*(m*.813f)+V.Y*.05f;
                    map.Face(p,V.X*.216f,V.Z*1.057f,V.Y,Chalk,50);
                }
            }else{
                for(int k=-2;k<=2;k++){
                    V apex=stop+V.Z*(1.052f*s)+V.X*(k*.678f);
                    V edge=apex-V.Z*(.596f*s);
                    map.Tri(apex,edge-V.X*.229f,edge+V.X*.229f,V.Y,Chalk,50);
                }
            }
            // Direction arrows follow the local tangent even near the sharper curves.
            for(int index=0;index<2;index++){
                bool across=index==0;
                float distance=across?12.86f:14.94f;
                float t=(across?x:z)+s*distance;
                int n=across?row:col;
                V forward=(HighwayPoint(across,n,t-s)-HighwayPoint(across,n,t+s)).Unit;
                V right=V.Cross(V.Y,forward);
                V p=HighwayPoint(across,n,t)+right*1.93f+V.Y*(across?.047f:.034f);
                map.Face(p-forward*.472f,forward*.987f,right*.133f,V.Y,Chalk,50);
                V tip=p+forward*1.57f;
                map.Tri(tip,p+forward*.36f+right*.642f,p+forward*.36f-right*.642f,V.Y,Chalk,50);
            }
        }
    }
    // Northern camps use the short valley service roads. The old southern
    // extension of each road ran through the randomly placed buildings.
    public static float TrunkX(int road,float z)=>road<0?(road==-1?-238:238):Highway(false,road,z);
    void NorthLanes(){
        for(int i=28;i<36;i++){
            var site=camps[i];
            int bank=Math.Sign(site.at.x),road=bank<0?-1:-2;
            int exit=Math.Sign(site.at.x-bank*238);
            bool inner=Math.Abs(site.at.x)<238;
            float row=site.at.z<70?32:105;
            float toZ=site.at.z+(inner?-13.38f:13.38f);
            float roadZ=row+(inner?-9.74f:9.74f);
            V start=new V(238*bank+4.31f*exit,0,roadZ);
            V stop=new V(site.at.x-26.42f*exit,0,toZ);
            V board=new V(238*bank+5.84f*exit,0,roadZ+6.2f);
            lanes.Add(new AccessLane{start=start,end=stop,camp=i,road=road,post=board});
        }
    }
    void NorthRoads(){
        for(int sign=-1;sign<=1;sign+=2){
            int road=sign<0?-1:-2;
            float x=238*sign;
            for(int z=-12;z<152;z+=2){
                V p=new V(x,.019f,z+1);
                map.Face(p,V.X*4.56f,V.Z,V.Y,0x505454,13);
                for(int i=map.count-6;i<map.count;i++){
                    map.v[i].u=map.v[i].p.x-x;
                    map.v[i].v=4.56f;
                }
                if(z<-6||Math.Abs(z+1-72)<6||Math.Abs(z+1-135)<6)continue;
                p.y=.031f;
                if(z%6==0)map.Face(p,V.X*.067f,V.Z*.97f,V.Y,Chalk,50);
                for(int k=-1;k<=1;k+=2)if(!AtDrive(road,k,z+1))
                    map.Face(p+V.X*(4.02f*k),V.X*.064f,V.Z,V.Y,Stripe,50);
            }
            foreach(int row in new[]{-11,72,135}){
                float first=row==-11?109:row==72?117:96.5f;
                float last=row==-11?349:row==72?349:347.5f;
                for(float a=first;a<last;a+=2){
                    float b=Math.Min(last,a+2),m=(a+b)*.5f;
                    V spot=new V(m*sign,.046f,row);
                    V h=V.X*((b-a)*.5f);
                    map.Face(spot,h,V.Z*4,V.Y,0x4b504f,15);
                    for(int k=map.count-6;k<map.count;k++){
                        map.v[k].u=map.v[k].p.z-row;
                        map.v[k].v=4;
                    }
                    bool join=Math.Abs(m-238)<6;
                    bool through=row==-11&&(Math.Abs(m-192)<6||Math.Abs(m-320)<6);
                    spot.y=.055f;
                    if(!join&&!through&&(int)((a-first)/2)%3==0)map.Face(spot,h*.957f,V.Z*.073f,V.Y,Chalk,50);
                    if(!join&&!through)map.Face(spot+V.Z*3.58f,h,V.Z*.067f,V.Y,Stripe,50);
                    if(!through&&(!join||row==-11))map.Face(spot-V.Z*3.58f,h,V.Z*.067f,V.Y,Stripe,50);
                }
            }
        }
    }
    void DriveApron(AccessLane lane){
        int side=lane.Side;
        float span=Math.Abs(lane.start.x-lane.end.x);
        float u=Math.Min(.42f,4.83f/span);
        V basePoint=lane.At(0)-V.X*(side*1.56f)+V.Y*.022f;
        V end=lane.At(u)+V.Y*.022f;
        for(int s=-1;s<=1;s+=2){
            float t=s<0?lane.Bottom:lane.Top;
            V corner=new V(TrunkX(lane.road,t),0,t)+V.X*(side*4.02f)+V.Y*.022f;
            V border=end+V.Z*(s*2.436f);
            V elbow=new V(TrunkX(lane.road,border.z)+side*4.02f,.022f,border.z);
            BendEdge(corner,elbow,border,basePoint,new V(side,0,s),0xe3cca0,.794f);
            Apron(basePoint,end,border);
            // Flushed drain wells and individual steel bars on each flank.
            V q=corner+new V(.59f*side,.016f,-.17f*s);
            map.Face(q,V.Z*.649f,V.X*.183f,V.Y,0x1b2728,2);
            for(int k=-5;k<=5;k++)map.Box(q.x,.047f,q.z+k*.118f,.353f,.016f,.041f,gray,2);
        }
        V f=V.X*side;
        V edgeLine=lane.At(u*.71f)+V.Y*.033f;
        for(int j=-2;j<=2;j++)map.Face(edgeLine+V.Z*(j*.753f),f*.104f,V.Z*.213f,V.Y,Chalk,50);
        driveMouths++;
    }
    // Footings are kept outside the marked lane, passing and dismount space.
    bool ClearVerge(V p){
        if(Math.Abs(p.x)>344||p.z< -503||p.z> -25||RoadMargin(p.x,p.z)<.22f)return false;
        if(LaneClearance(p.x,p.z,10)<1.23f)return false;
        foreach(var route in routes){
            if(Round.Range(route.a,p)<9||Round.Range(route.b,p)<9)return false;
        }
        foreach(var wall in walls){
            if(p.x>=wall.low.x-1.12f&&p.x<=wall.high.x+1.12f&&p.z>=wall.low.z-1.12f&&p.z<=wall.high.z+1.12f)return false;
        }
        return true;
    }
    void PanelGlass(V centre,V width,V slope){
        map.Face(centre,width,slope,V.Cross(slope,width).Unit,0x284350,51);
        for(int v=map.count-6;v<map.count;v++){
            V delta=map.v[v].p-centre;
            map.v[v].u=V.Dot(delta,width.Unit);
            map.v[v].v=V.Dot(delta,slope.Unit);
        }
    }
    void Lamp(V p,int sign,int kind){
        float x=p.x,z=p.z;
        int metal=0x5a6363,dark=0x303b3f;
        Barrier(x,p.y+3.67f,z,.452f,7.45f,.452f);
        Barrier(x,p.y+.44f,z,.825f,1.08f,.825f);
        map.Box(x,p.y+.331f,z,.814f,1.158f,.814f,0x8f9085);
        map.Box(x,p.y+.889f,z,.889f,.116f,.889f,Concrete);
        Tube(p+V.Y*.936f,p+V.Y*1.73f,.21f,dark,8);
        for(int i=0;i<3;i++)Tube(p+V.Y*(1.031f+i*.24f),p+V.Y*(1.156f+i*.24f),.216f,Stripe,8);
        Tube(p+V.Y*1.7f,p+V.Y*4.12f,.115f,metal,8);
        Tube(p+V.Y*3.99f,p+V.Y*7.53f,.095f,gray,8);
        map.Box(x,p.y+2.027f,z+.159f,.31f,.52f,.147f,metal,2);
        map.Box(x,p.y+2.102f,z+.24f,.192f,.057f,.033f,0xf7bb51,4);
        V along=V.X*(-sign);
        V e=p+V.Y*7.164f+along*3.468f;
        map.Line(p+V.Y*6.352f,e,.083f,metal);
        map.Line(p+V.Y*5.567f,e-along*1.089f-V.Y*.271f,.054f,metal);
        map.Line(e,e+along*.904f,.073f,metal);
        map.Box(e.x,e.y-.079f,e.z,1.42f,.202f,.604f,dark,2);
        map.Box(e.x,e.y-.187f,e.z,1.235f,.073f,.501f,kind%2==0?0xffd593:0xc3edf9,4);
        for(int k=-1;k<=1;k+=2)map.Box(e.x+k*.35f,e.y-.237f,e.z,.028f,.042f,.501f,metal,2);
        // Sloping photovoltaic cap, frame and transverse cell separators.
        V a=p+V.Y*7.721f;
        V axis=new V(0,.236f,.972f);
        map.Block(a,V.X*.976f,axis*.724f,new V(0,.057f,-.014f),metal,2);
        PanelGlass(a+new V(0,.061f,-.015f),V.X*.96f,axis*.71f);
        for(int k=-2;k<=2;k++)map.Line(a+V.X*(k*.481f)-axis*.752f+V.Y*.071f,a+V.X*(k*.481f)+axis*.752f+V.Y*.071f,.017f,gray);
        for(int k=-1;k<=1;k++)map.Line(a-V.X*.997f+axis*(.729f*k)+V.Y*.071f,a+V.X*.997f+axis*(.729f*k)+V.Y*.071f,.021f,gray);
        for(int i=-1;i<=1;i+=2)for(int k=-1;k<=1;k+=2){
            V stud=p+V.Y*.923f+new V(i*.312f,0,k*.312f);
            Tube(stud,stud+V.Y*.089f,.048f,metal,6);
        }
        roadLamps.Add(e);
    }
    void DressRoads(){
        roadLamps.Clear();
        for(int row=0;row<4;row++)for(int col=0;col<6;col++){
            float x=-320+128*col,z=-468+120*row;
            for(int s=-1;s<=1;s+=2){
                int k=(row+col)%2==0?s:-s;
                V p=new V(x+s*8.77f,0,z+k*8.52f);
                p.y=Terrain(p.x,p.z);
                if(ClearVerge(p))Lamp(p,s,col+row);
            }
        }
    }
}
}
