using System;
using System.Collections.Generic;
namespace Forge {
sealed partial class Pavilion {
    public const float Rise=3.32f;
    public readonly int index,sign,kind,floors,theme,paint;
    public readonly V at;
    public readonly float W,D;
    public readonly List<V> supplies=new List<V>();
    public bool Upper=>index<8;
    public float Stair=>W-1.71f;
    public int First=>Upper?2:0;
    public V P(float x,float y,float z)=>at+new V(x*sign,y,z);
    public float Top=>Rise*floors;
    public float HalfRun(int start)=>Upper&&start==0?5.28f:2.72f;
    public Pavilion(Camp camp,int i,int dir,int colour,bool clearance){
        index=i;sign=dir;kind=camp.kind;paint=colour;
        theme=i<8?new[]{1,3,2,1,3,2,4,5}[i]:kind;
        W=Upper?13.38f:6.73f;
        D=Upper?9.04f:12.05f;
        at=Upper?camp.at:camp.at+new V(sign*19.08f,0,-3.24f);
        floors=Upper?4:!clearance&&(kind==0||kind==2||kind==3)?4:3;
    }
    public V[] Path(int start){
        float end=Upper&&start==0?2:start+1;
        float turn=Upper?(start==0?6.34f:5.46f):3.78f;
        return new[]{P(Stair,Rise*start,-turn),P(Stair,Rise*end,turn),
            P(0,Rise*end,turn),P(0,Rise*end,Upper?-5.46f:-3.78f)};

    }
    public bool OnStairs(V point){
        float x=(point.x-at.x)*sign,z=Math.Abs(point.z-at.z);
        return Math.Abs(x-Stair)<1.32f&&z<=(Upper&&point.y<at.y+Rise*2?5.62f:3.05f);
    }
}
partial class Port {
    public readonly List<Pavilion> blocks=new List<Pavilion>();
    void BuildDistricts(){
        blocks.Clear();guides.Clear();frontCount=aprons=streetVertices=0;
        int[] direction={-1,1,-1,1,1,-1,1,1};
        for(int i=0;i<camps.Count;i++){
            var camp=camps[i];bool core=i<8;
            int sign=core?direction[i]:Math.Sign(camp.at.x-annexes[i-8].x);
            bool underCable=false;
            if(!core)foreach(var cable in routes)for(int k=0;k<=80;k++){
                V spot=cable.Foot(k/80f);
                if(Math.Abs(spot.x-camp.at.x-sign*19)<12&&Math.Abs(spot.z-camp.at.z+3)<17){underCable=true;break;}
            }
            var b=new Pavilion(camp,i,sign,Paints[camp.kind],underCable);blocks.Add(b);
            PavilionShell(b);Department(b,underCable||core);
            if(!core)RearBay(b);
            StreetFront(b);
        }
    }
    void PavilionShell(Pavilion b){
        const int rim=0x263436,glass=0x23404b;
        int paint=b.paint,n=b.theme,sign=b.sign;
        int skin=new[]{0xd3d2c0,0xb19a7c,0x94a9ac,0xada694,0x9ea895,0xa79882}[n];
        float w=b.W,d=b.D,top=b.Top;
        V P(float x,float y,float z)=>b.P(x,y,z);
        void Box(float x,float y,float z,float width,float height,float depth,int c,int mat=2,bool solid=false){
            V p=P(x,y,z);
            if(solid)Wall(p.x,p.y,p.z,width,height,depth,c,mat);
            else map.Box(p.x,p.y,p.z,width,height,depth,c,mat);
        }
        void Tiles(float x,float y,float z,float w1,float depth,int color){
            int j=map.count;
            Box(x,y,z,w1,.011f,depth,color,47);
            float scale=n==0?.93f:n==1?.56f:n==2?1.32f:.79f;
            for(int k=j;k<map.count;k++){
                V offset=map.v[k].p-b.at;
                map.v[k].u=offset.x*scale;
                map.v[k].v=offset.z*scale;
            }
        }
        void Slab(float l,float r,float a,float z,float level){
            Box((l+r)/2,level-.103f,(a+z)/2,r-l,.206f,z-a,0x777e77,1,true);
            if(level>Pavilion.Rise*b.First)Soffit(b);
            Tiles((l+r)/2,level+.006f,(a+z)/2,r-l,z-a,n==0?0xb0b6ac:n==2?0x778991:n==5?0x958977:0x92968d);
        }
        if(b.Upper){
            // New wings overhang the old ground floor. Side stairs do not block its four doors.
            for(int face=-1;face<=1;face+=2)for(int side=-1;side<=1;side+=2){
                V p=P((w-.48f)*side,0,(d-.44f)*face);
                bool clear=!walls.Exists(ob=>ob.high.y>p.y+.03f&&ob.low.y<p.y+6.4f&&ob.low.x<p.x+.4f&&ob.high.x>p.x-.4f&&ob.low.z<p.z+.4f&&ob.high.z>p.z-.4f);
                if(clear)Box((w-.48f)*side,3.21f,(d-.44f)*face,.42f,6.42f,.42f,rim,2,true);
                Box((w-.48f)*side,6.12f,(d-.44f)*face,.55f,.61f,.55f,paint);
            }
            Flight(b,0,33,2);
        }else{
            Tiles(0,.012f,0,w*2,d*2,n==0?0xa4b2ac:0x848477);
            // Continuous awning linking the original hall to this entrance.
            Box(-8.28f,3.02f,3.24f,3.42f,.18f,3.78f,paint,2,true);
            Box(-8.32f,2.91f,3.24f,2.86f,.064f,.17f,0xffe3ad,4);
            for(int q=-1;q<=1;q+=2)Box(-8.34f,.032f,3.24f+1.21f*q,3.64f,.026f,.084f,0xf9ca78);
        }
        for(int level=b.First;level<b.floors;level++){
            float y=level*Pavilion.Rise;
            if(level>0){
                float hole=b.HalfRun(b.Upper&&level==2?0:level-1);
                Slab(-w,w-3.18f,-d,d,y);
                Slab(w-3.18f,w,-d,-2.72f,y);
                Slab(w-3.18f,w,hole,d,y);
                if(level==b.floors-1||hole>3){
                    for(int edge=-1;edge<=1;edge+=2){
                        float ex=edge==1?w-.25f:w-3.12f;
                        Box(ex,y+.49f,(hole-2.72f)*.5f,.092f,.98f,hole+2.72f,Steel,2,true);
                        Box(ex,y+.949f,(hole-2.72f)*.5f,.131f,.111f,hole+2.72f,paint);
                    }
                }
            }
            if(level+1<b.floors)Flight(b,level,17,1);
            for(int side=-1;side<=1;side+=2){
                float z=side*d,ax=side*w;
                float u=(w+1.58f)*.5f,span=w-1.58f;
                // Split perimeter walls into piers and open windows with physical sills.
                for(int q=-1;q<=1;q+=2){
                    Box(q*u,y+.543f,z,span,1.086f,.26f,skin,1,true);
                    Box(q*u,y+2.805f,z,span,.64f,.26f,skin,1,true);
                    Box(q*u,y+1.084f,z,span,.078f,.397f,rim);
                    for(int j=0;j<=(b.Upper?4:2);j++){
                        float x=q*(1.58f+j*span/(b.Upper?4:2));
                        Box(x,y+1.767f,z,.166f,1.48f,.263f,rim,2,true);
                        if(j%2==0)Box(x,y+1.53f,z+side*.142f,.274f,3.06f,.257f,paint);
                    }
                    if((q==1&&n==1)||(q==-1&&n==3)){
                        Box(q*u,y+1.78f,z,span,1.53f,.22f,paint,2,true);
                        for(int j=0;j<6;j++)Box(q*u,y+1.24f+j*.193f,z+side*.145f,span*.85f,.082f,.098f,rim);
                    }
                }
                if(level==0){
                    Box(0,y+2.861f,z,3.19f,.542f,.27f,paint,2,true);
                    Box(0,y+2.654f,z+side*.68f,4.24f,.168f,1.55f,rim,2,true);
                    Box(0,y+2.55f,z+side*1.221f,3.5f,.073f,.131f,0xa9f1d9,4);
                    for(int q=-1;q<=1;q+=2)Box(q*1.58f,1.28f,z,.209f,2.55f,.424f,paint,2,true);
                }else{
                    Box(0,y+1.57f,z,3.19f,3.14f,.267f,paint,2,true);
                    if(level==b.First+1||b.Upper&&level==2){
                        Box(0,y+1.656f,z+side*.19f,4.52f,1.456f,.21f,rim);
                        Sign(b.Upper?b.index+1:16+b.kind,P(0,y+1.656f,z+side*.319f),V.Z*side,4.31f,1.303f);
                    }
                }
                Box(0,y+3.136f,z,w*2+.29f,.289f,.49f,rim);
                Box(0,y+3.19f,z+side*.251f,w*2+.31f,.098f,.041f,paint);
                // A cross passage aligns with the existing hall door.
                float door=level==0?3.24f:0;
                for(int q=-1;q<=1;q+=2){
                    float end=q*d,begin=door+1.54f*q,cz=(end+begin)/2,len=Math.Abs(end-begin);
                    Box(ax,y+.59f,cz,.29f,1.18f,len,skin,1,true);
                    Box(ax,y+2.826f,cz,.29f,.68f,len,skin,1,true);
                    for(int j=0;j<=4;j++){
                        float pz=begin+(end-begin)*j/4;
                        Box(ax,y+1.817f,pz,.297f,1.364f,.157f,rim,2,true);
                        if(j%2==0)Box(ax+side*.145f,y+1.596f,pz,.24f,3.21f,.287f,paint);
                    }
                    Box(ax,y+1.16f,cz,.418f,.078f,len,rim);
                    if(n==4||side==1){
                        Box(ax,y+1.824f,cz,.153f,1.394f,len,glass,3,true);
                    }
                }
                if(level==0)Box(ax,2.838f,door,.292f,.615f,3.18f,rim,2,true);
                else Box(ax,y+1.59f,0,.29f,3.18f,3.16f,paint,2,true);
                Box(ax,y+3.154f,0,.514f,.23f,d*2,rim);
                if(n==0&&level>0){
                    Box(ax+side*.168f,y+1.654f,door,.16f,1.675f,.47f,0xf0f4ea,4);
                    Box(ax+side*.175f,y+1.654f,door,.17f,.47f,1.675f,0xf0f4ea,4);
                }
            }
        }
        Box(0,top-.085f,0,w*2+.25f,.192f,d*2+.25f,Steel,2,true);
        Soffit(b);
        Box(0,top+.06f,0,w*2+.37f,.132f,d*2+.37f,paint);
        for(int q=-1;q<=1;q+=2){
            Box(0,top+.235f,d*q,w*2+.45f,.31f,.237f,rim,2,true);
            Box(w*q,top+.235f,0,.237f,.31f,d*2,rim,2,true);
        }
        PavilionRoof(b);
    }
    void Flight(Pavilion b,int floor,int steps,int height){
        float half=b.HalfRun(floor),run=2*half/steps,rise=Pavilion.Rise*height/steps;
        float x=b.Stair,y=floor*Pavilion.Rise;
        V P(float a,float h,float z)=>b.P(x+a,y+h,z);
        GuideAt(b,floor,floor+height);
        GuideAt(b,floor+height,floor);
        for(int j=0;j<steps;j++){
            float z=-half+run*(j+.5f),h=(j+1)*rise;
            V mid=P(0,h-.106f,z);
            Wall(mid.x,mid.y,mid.z,2.7f,.212f,run+.002f,Steel,2);
            for(int i=map.count-36;i<map.count;i++){
                ref Vertex v=ref map.v[i];
                if(v.n.y<.98f)continue;
                v.mat=68;
                v.u=.5f+(v.p.x-mid.x)/2.7f;
                v.v=.5f+(v.p.z-mid.z)/(run+.002f);
            }
            for(int q=-1;q<=1;q+=2){
                V edge=P(1.33f*q,h+.41f,z);
                Barrier(edge.x,edge.y,edge.z,.097f,1.054f,run+.002f);
                if(j%4==0)map.Box(edge.x,edge.y,edge.z,.093f,1.11f,.092f,b.paint,2);
            }
        }
        foreach(int q in new[]{-1,1})foreach(float h in new[]{-.15f,.52f,1.04f})
            map.Line(P(q*1.33f,h,-half),P(q*1.33f,h+rise*steps,half),h<0?.119f:.044f,h>1?Stripe:Steel);
    }
}
}
