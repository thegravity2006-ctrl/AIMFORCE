using System;
namespace Forge {
partial class Port {
    // Four-metre triangles. Movement, obstruction queries and the render mesh use the same diagonal.
    const int NX=176,NZ=124;
    const float RidgeLimit=12.6f;
    readonly float[,] hills=new float[NX+1,NZ+1];
    public float Terrain(float x,float z){
        if(!dam||z< -512||z>=-16||x< -352||x>=352)return 0;
        float u=(x+352)*.25f,v=(z+512)*.25f;
        int i=Math.Min(NX-1,(int)u),j=Math.Min(NZ-1,(int)v);
        u-=i;v-=j;
        float b=hills[i+1,j],c=hills[i,j+1];
        return u+v<=1?hills[i,j]*(1-u-v)+b*u+c*v:
            hills[i+1,j+1]*(u+v-1)+b*(1-v)+c*(1-u);
    }
    float HillsHit(V p,V dir,float max){
        if(!dam || (p.z>=-16 && p.z+dir.z*max>=-16) || (p.y>RidgeLimit && p.y+dir.y*max>RidgeLimit))return max;
        for(float t=.32f;t<max;t+=t<5?.145f:.54f){
            V a=p+dir*t;
            if(a.y<0 || a.y<Terrain(a.x,a.z))return t-.102f;
        }
        return max;
    }
    float Clearance(float x,float z){
        if(z>=-18 || z< -507 || Math.Abs(x)>346)return 0;
        float d=RoadMargin(x,z);
        d=Math.Min(d,Math.Min(-z-18,z+510));
        d=Math.Min(d,350-Math.Abs(x));
        if(z>-75)d=Math.Min(d,Math.Abs(x)-5);
        if(d<=0)return 0;
        foreach(var c in camps){
            float u=Math.Abs(x-c.at.x)-27,v=Math.Abs(z-c.at.z)-24;
            d=Math.Min(d,Math.Max(u,v));
        }
        foreach(var line in routes){
            if(line.a.z<0)d=Math.Min(d,Math.Max(Math.Abs(x-line.a.x),Math.Abs(z-line.a.z))-6);
            if(line.b.z<0)d=Math.Min(d,Math.Max(Math.Abs(x-line.b.x),Math.Abs(z-line.b.z))-6);
        }
        return LaneClearance(x,z,Math.Max(0,d));
    }
    float MaxTreeHeight(float x,float z,float ground){
        V p=new V(x,0,z);
        float available=16;
        foreach(var route in routes){
            V span=route.b-route.a,offset=p-route.a;span.y=offset.y=0;
            float t=Round.Clamp(V.Dot(offset,span)/V.Dot(span,span),0,1);
            if((offset-span*t).Length<4.6f)
                available=Math.Min(available,(route.Foot(t).y-ground-.8f)/1.11f);
        }
        return available;
    }
    V Slope(int i,int j){
        float nx=hills[Math.Max(0,i-1),j]-hills[Math.Min(NX,i+1),j];
        float nz=hills[i,Math.Max(0,j-1)]-hills[i,Math.Min(NZ,j+1)];
        return new V(nx,8,nz).Unit;
    }
    void RollingLand(Random rnd){
        float ph=(float)rnd.NextDouble()*6.283f;
        var flora=new Random(generation^0x14922);
        cragCount=aspenCount=0;
        for(int i=0;i<=NX;i++)for(int j=0;j<=NZ;j++){
            float x=i*4-352,z=j*4-512;
            float envelope=Math.Max(0,Clearance(x,z)-3);
            if(envelope==0){hills[i,j]=0;continue;}
            // Warp the ridge axis independently of the road grid. The envelope
            // leaves the same flat margins at gates, landings and carriageways.
            float warp=(float)Math.Sin(z*.081+ph)*5.8f;
            float ridge=(float)Math.Sin((x+warp)*.043+z*.061+ph);
            float shoulder=(float)Math.Sin(x*.074-z*.058+ph*2);
            float cut=(float)Math.Cos(z*.143+(x+warp)*.109);
            float wave=.527f+.126f*ridge+.092f*shoulder+.064f*cut;
            float taper=Math.Min(1,envelope*.159f);
            float uplift=envelope*wave*(taper*(2-taper));
            float value=RidgeLimit*(float)Math.Tanh(uplift*.089f);
            if(value>5.4f)foreach(var route in routes){
                V e=route.b-route.a,d=new V(x,0,z)-route.a;e.y=d.y=0;
                float t=Round.Clamp(V.Dot(d,e)/Math.Max(.001f,V.Dot(e,e)),0,1);
                float edge=(d-e*t).Length;
                if(edge<14)value=Math.Min(value,Math.Max(0,route.Foot(t).y-6.64f+.52f*Math.Max(0,edge-6)));
            }
            hills[i,j]=value;
        }
        // Separable distance transform caps both triangle gradients. Lower
        // outliers only: flat roads and pads must never gain elevation.
        const float maxRise=2.49f;
        for(int j=0;j<=NZ;j++){
            for(int i=1;i<=NX;i++)hills[i,j]=Math.Min(hills[i,j],hills[i-1,j]+maxRise);
            for(int i=NX-1;i>=0;i--)hills[i,j]=Math.Min(hills[i,j],hills[i+1,j]+maxRise);
        }
        for(int i=0;i<=NX;i++){
            for(int j=1;j<=NZ;j++)hills[i,j]=Math.Min(hills[i,j],hills[i,j-1]+maxRise);
            for(int j=NZ-1;j>=0;j--)hills[i,j]=Math.Min(hills[i,j],hills[i,j+1]+maxRise);
        }
        for(int i=0;i<NX;i++)for(int j=0;j<NZ;j++){
            V VertexAt(int u,int v)=>new V(u*4-352,hills[u,v],v*4-512);
            V a=VertexAt(i,j),b=VertexAt(i+1,j),c=VertexAt(i,j+1),d=VertexAt(i+1,j+1);
            if(a.z>=-20){map.Box(a.x+2,-.112f,-19,4,.224f,2,0x818157,12);continue;}
            V na=Slope(i,j),nb=Slope(i+1,j),nc=Slope(i,j+1),nd=Slope(i+1,j+1);
            map.Tri(a,c,b,na,0x818157,12);
            map.v[map.count-2].n=nc;map.v[map.count-1].n=nb;
            map.Tri(b,c,d,nb,0x818157,12);
            map.v[map.count-2].n=nc;map.v[map.count-1].n=nd;
        }
        for(int i=0;i<510;i++){
            float x=rnd.Next(-340,340),z=rnd.Next(-505,-19);
            if(Clearance(x,z)<5)continue;
            if(rnd.Next(4)==0)Crag(x,z,1.7f+rnd.Next(22)*.1f,flora);
            bool grove=rnd.Next(9)<4;
            for(int t=0;t<3;t++){
                float u=x+rnd.Next(-5,6),v=z+rnd.Next(-5,6);
                float baseY=Terrain(u,v);
                if(Clearance(u,v)<1)continue;
                if(t==0 || rnd.Next(3)==0){
                    float size=Math.Min(6+rnd.Next(8),MaxTreeHeight(u,v,baseY));
                    if(grove)Aspen(u,v,size*.86f,baseY,flora);
                    else Pine(u,v,size,flora,true,baseY-.29f);
                    Barrier(u,baseY+size*.32f,v,.46f,size*.72f,.46f);
                }
                for(int k=0;k<5;k++){
                    V p=new V(u,baseY-.07f,v);V forward=Polar(k*1.256637f);
                    V edge=V.Cross(V.Y,forward)*.74f;
                    float a=Terrain(u+edge.x,v+edge.z),b=Terrain(u-edge.x,v-edge.z);
                    edge.y=(a-b)*.5f;
                    p.y=Math.Min(baseY,(a+b)*.5f)-.07f;
                    Bough(p,forward*(.67f+.071f*t)+V.Y*(.81f+.17f*t),edge,grove?0xb5a75a:0x9bad62,grove?21:11);
                }
            }
        }
        Meadow(flora);
    }
}
}
