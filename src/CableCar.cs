using System;
namespace Forge {
sealed partial class Lineway {
    public V Tangent(float t)=>(b-a+V.Y*(24*t-12)).Unit;
    public V Right=>V.Cross(V.Y,b-a).Unit;
}

partial class Round {
    // Equal acceleration and braking intervals, with a constant speed in between.
    const float AccelTime=.77f;
    public float HaulTime=>railDuration-2*LiftTime;
    public float CruiseTime=>Clamp(railTime-LiftTime,0,HaulTime);
    public float SpeedFraction=>ride==null?0:Math.Min(1,Math.Min(CruiseTime,HaulTime-CruiseTime)/AccelTime);
    public float Progress {
        get {
            if(ride==null)return 0;
            float t=CruiseTime,left=HaulTime-t,area=HaulTime-AccelTime;
            if(t<AccelTime)return .5f*t*t/(AccelTime*area);
            if(left<AccelTime)return 1-.5f*left*left/(AccelTime*area);
            return (t-.5f*AccelTime)/area;
        }
    }
    public float CablePosition=>reverse?1-Progress:Progress;
    public float CableYaw=>(float)Math.Atan2(RideEnd.x-RideStart.x,RideEnd.z-RideStart.z);
    public float Swing {
        get {
            if(ride==null)return 0;
            float Ramp(float t)=>t<AccelTime?(float)Math.Sin(Math.PI*t/AccelTime):0;
            return Ramp(HaulTime-CruiseTime)-Ramp(CruiseTime);
        }
    }
}

// Dynamic cable carriage. Its bogie follows the cable tangent, while the suspended
// grab bar stays horizontal. Both share the same centre line as the rider's hands.
static class CableCar {
    const int iron=0x222e34,steel=0x849298,brass=0xefad49,orange=0xd16a2b,rubber=0x172124;
    public const float GripHeight=1.895f,Reach=.087f,GripOffset=.218f;
    public static V Handle(V foot,V front)=>foot+V.Y*GripHeight+front*Reach;
    static void Drum(Mesh m,V centre,V axis,float r,float half,int color,int steps=10){
        V u=V.Cross(axis,Math.Abs(axis.y)>.92f?V.Z:V.Y).Unit,w=V.Cross(axis,u);
        V start=centre-axis*half,stop=centre+axis*half,prev=u;
        for(int j=1;j<=steps;j++){
            float t=6.2831853f*j/steps;
            V n=u*(float)Math.Cos(t)+w*(float)Math.Sin(t);
            m.Face(centre+(n+prev)*(.5f*r),(n-prev)*(.5f*r),axis*half,(prev+n).Unit,color,2);
            m.Tri(start,start+n*r,start+prev*r,axis*-1,color,2);
            m.Tri(stop,stop+prev*r,stop+n*r,axis,color,2);
            prev=n;
        }
    }
    static void Wheel(Mesh m,V p,V right,V tangent,V up,float angle){
        Drum(m,p,right,.089f,.061f,rubber,16);
        for(int s=-1;s<=1;s+=2){
            V hub=p+right*(.067f*s);
            Drum(m,hub,right,.105f,.01f,steel,16);
            hub+=right*(.011f*s);
            m.Disc(hub,right*s,.078f,iron,2,16);
            for(int j=0;j<3;j++){
                float t=angle+2.094395f*j;
                V radial=up*(float)Math.Cos(t)+tangent*(float)Math.Sin(t);
                m.Line(hub+radial*.024f,hub+radial*.066f,.007f,j==0?brass:steel);
            }
            Drum(m,hub+right*(s*.016f),right,.026f,.027f,orange,8);
        }
    }
    public static void Draw(Mesh m,Round r,V bottom,V hip,V side,V forward){
        float pos=r.CablePosition;
        V anchor=r.ride.Cable(pos),tangent=r.ride.Tangent(pos)*(r.reverse?-1:1);
        V up=V.Cross(tangent,side);
        float travel=r.Progress*r.ride.length;
        float spin=(float)Math.IEEERemainder(travel/.089f,2*Math.PI);
        V bar=Handle(bottom,forward);
        for(int k=-1;k<=1;k+=2){
            V wheel=anchor+tangent*(k*.17f)+up*.128f;
            Wheel(m,wheel,side,tangent,up,spin);
            V plate=anchor+side*(k*.112f)-up*.042f;
            m.Block(plate,side*.016f,up*.066f,tangent*.262f,orange,2);
            for(int j=-1;j<=1;j+=2){
                V basePoint=plate+tangent*(j*.154f);
                m.Line(basePoint,anchor+tangent*(j*.17f)+side*(k*.112f)+up*.13f,.023f,iron,2);
                Drum(m,anchor+tangent*(j*.17f)+side*(k*.143f)+up*.13f,side,.021f,.013f,steel,6);
                m.Block(plate+tangent*(j*.225f)+side*(k*.018f),side*.004f,up*.044f,tangent*.012f,brass,2);
            }
            for(int j=-2;j<=2;j++)m.Block(plate+tangent*(j*.036f)+side*(k*.018f),side*.003f,up*.029f,tangent*.009f,iron,2);
        }
        V spool=anchor-up*.111f;
        Drum(m,spool,side,.056f,.109f,iron,12);
        // When lifting, the spool stays on the cable; the harness is drawn up underneath it.
        V joint=bar+V.Y*.064f;
        for(int s=-1;s<=1;s+=2){
            V pivot=joint+side*(.058f*s);
            m.Line(spool+side*(s*.059f),pivot,.009f,steel);
            m.Line(pivot,bar+side*(.092f*s),.014f,iron);
        }
        Drum(m,joint,side,.031f,.077f,orange);
        Drum(m,bar,side,.022f,.359f,steel,12);
        for(int s=-1;s<=1;s+=2){
            V grip=bar+side*(s*GripOffset);
            Drum(m,grip,side,.029f,.092f,rubber,12);
            for(int j=-1;j<=1;j+=2)Drum(m,grip+side*(j*.1f),side,.033f,.009f,brass);
            for(int j=-3;j<=3;j++)Drum(m,grip+side*(j*.024f),side,.031f,.003f,iron,8);
            V end=bar+side*(s*.348f);
            Drum(m,end,side,.036f,.016f,orange,10);
            V belt=hip+side*(.154f*s)+forward*.041f;
            V clasp=belt+(end-belt)*.27f;
            m.Line(belt,clasp,.021f,iron);m.Line(clasp,end,.013f,rubber);
            m.Line(clasp+forward*.018f,end+forward*.015f,.005f,brass);
            m.Block(clasp,side*.042f,V.Y*.054f,forward*.028f,steel,2);
            m.Block(clasp+forward*.03f,side*.026f,V.Y*.033f,forward*.008f,iron,2);
        }
    }
}
}
