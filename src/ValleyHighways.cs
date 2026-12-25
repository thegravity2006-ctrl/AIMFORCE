using System;
namespace Forge {
partial class Port {
    // Both views, the terrain cut, and every access lane use this same centreline.
    public static float Highway(bool across,int n,float t){
        float start=across?-320:-468,span=across?128:120;
        float origin=across?-468+120*n:-320+128*n;
        if(t<=start||t>=(across?320:-4))return origin;
        int cell=(int)((t-start)/span);
        float u=(t-start)/span-cell;
        // The final northbound interval is 104 m long. Finish its bend without
        // a lateral step where the road meets the existing basin pavement.
        if(!across&&cell==3)u=(t+108)/104f;
        int pattern=cell*7+n*11+(across?3:1);
        double phase=Math.PI*u;
        double bend=Math.Sin(phase);
        float amplitude=across?9+(pattern*7)%9:7+(pattern*3)%7;
        if(!across&&cell==3)amplitude*=.65f;
        if(!across&&n==5||!across&&n==0)amplitude*=.72f;
        if(across&&n==0)amplitude*=cell==2?.36f:.54f;
        float offset=(float)(bend*bend*amplitude*(.85+.23*Math.Cos(phase)+(pattern%4==0?.64*Math.Sin(phase*2):0)));
        return origin+((pattern%5)<2?offset:-offset);
    }
    public static V HighwayPoint(bool across,int n,float t){
        float v=Highway(across,n,t);return across?new V(t,0,v):new V(v,0,t);
    }
    static float RoadMargin(float x,float z){
        int col=Math.Max(0,Math.Min(5,(int)((x+384)/128)));
        int row=Math.Max(0,Math.Min(3,(int)((z+528)/120)));
        return Math.Min(Math.Abs(x-Highway(false,col,z)),Math.Abs(z-Highway(true,row,x)))-6.16f;
    }
    void BuildHighways(){
        // The main road paint is generated after the camp entrances have been surveyed.
        // Edges on the opposite side of a turn-off stay continuous.
        for(int road=0;road<10;road++){
            bool across=road<4;
            int n=across?road:road-4;
            V axis=across?V.Z:V.X;
            float begin=across?-336:-484,end=across?336:n==2||n==3?-1.5f:-11f;
            V P(float t)=>HighwayPoint(across,n,t)+V.Y*(across?.034f:.019f);
            for(float t=begin;t<end;t+=2){
                float next=Math.Min(t+2,end);
                V a=P(t),b=P(next),d=b-a;
                float mid=(t+next)*.5f;
                int node=across?Math.Max(0,Math.Min(5,(int)((mid+384)/128))):Math.Max(0,Math.Min(3,(int)((mid+528)/120)));
                float crossing=across?-320+128*node:-468+120*node;
                float dist=Math.Abs(mid-crossing);
                const float width=5.69f;
                map.Face((a+b)*.5f,d*.5f,axis*width,V.Y,0x505454,across?15:13);
                for(int i=map.count-6;i<map.count;i++){
                    V v=map.v[i].p;
                    float offset=V.Dot(v-(a+b)*.5f,axis);
                    map.v[i].u=offset>=0?width:-width;
                    float join=Math.Abs((across?v.x:v.z)-crossing);
                    map.v[i].v=5.07f+Round.Clamp((8-join)*.83f,0,2.6f);
                }
                if(dist<8)continue;
                V centre=(a+b)*.5f+V.Y*.011f;
                if(((int)(t-begin)/2)%3==0)map.Face(centre,d*.49f,axis*.067f,V.Y,0xe5e2cf,50);
                for(int s=-1;s<=1;s+=2){
                    if(!across&&AtDrive(n,s,mid))continue;
                    V edge=centre+axis*(4.02f*s);
                    map.Face(edge,d*.5f,axis*.063f,V.Y,Stripe,50);
                    if(((int)(t-begin)/2)%6==0)map.Face(edge+V.Y*.003f+axis*(.23f*s),d*.062f,axis*.046f,V.Y,0xffd182,4);
                }
            }
        }
        for(int row=0;row<4;row++)for(int col=0;col<6;col++)Junction(row,col);
    }
}
}
