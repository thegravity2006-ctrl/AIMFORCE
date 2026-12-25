using System;
namespace Forge {
// Player collision uses a cylinder. Draw the boots on the actual tread underneath
// each foot rather than the highest surface touched by the cylinder's front edge.
struct StairPose {
    public float mix,floor,step,sign,waist,run,riser,steps;
    public bool alongZ;
    public static StairPose Find(Round r,V feet,V forward,bool grounded){
        if(!grounded||!r.Mobile)return default;
        if(Math.Abs(forward.z)>=.6f)foreach(var block in r.port.blocks){
            if(!block.OnStairs(feet))continue;
            for(int level=0;level<block.floors-1;level=block.Upper&&level==0?2:level+1){
                float half=block.HalfRun(level),baseHeight=block.at.y+Pavilion.Rise*level;
                bool tall=block.Upper&&level==0;
                int count=tall?33:17;
                float going=half*2/count,rise=Pavilion.Rise*(tall?2:1)/count;
                float slot=(feet.z-block.at.z+half)/going+.5f;
                if(slot<-.56f||slot>count+1.57f)continue;
                float surface=baseHeight+rise*Round.Clamp(slot,0,count);
                if(Math.Abs(feet.y-surface)>.41f)continue;
                float influence=Round.Clamp(Math.Min(slot+1.6f,count+2.6f-slot)*.64f,0,1)*Round.Clamp((Math.Abs(forward.z)-.6f)*3.2f,0,1);
                return new StairPose{alongZ=true,sign=1,mix=influence,floor=baseHeight,step=slot,run=going,riser=rise,steps=count,
                    waist=(surface-feet.y-.074f+.013f*(float)Math.Cos(slot*Math.PI*2))*influence};
            }
        }
        if(Math.Abs(forward.x)<.6f)return default;
        for(int i=0;i<r.port.galleries.Count;i++){
            int sign=Port.GallerySide(i+1);
            V room=r.port.camps[i].at;
            float x=(feet.x-room.x)*sign-Port.FlightX,z=(feet.z-room.z)*sign-Port.FlightZ;
            if(Math.Abs(z)>.76f || x<-.61f || x>5.11f)continue;
            float t=x/Port.Going+.5f;
            float floor=room.y+Port.Riser*Round.Clamp(t,0,16);
            if(Math.Abs(feet.y-floor)>.41f)continue;
            float ramp=Round.Clamp(Math.Min(t+1.6f,18.6f-t)*.64f,0,1);
            float factor=ramp*Round.Clamp((Math.Abs(forward.x)-.6f)*3.2f,0,1);
            return new StairPose{run=Port.Going,riser=Port.Riser,steps=16,sign=sign,mix=factor,floor=room.y,step=t,
                waist=(floor-feet.y-.074f+.013f*(float)Math.Cos(t*Math.PI*2))*factor};
        }
        return default;
    }
    public V Plant(V boot,V origin,V side,V forward,int leg,float pace,float duck){
        float parity=leg==1?0:1;
        // Odd and even treads belong to alternating feet. Each boot stays put
        // for half a cycle. Running the same curve backwards gives descent.
        float planted=parity+2*(float)Math.Floor((step-parity+.5f)*.5f);
        float t=Round.Clamp(step-planted-.5f,0,1);
        float u=t*t*(3-2*t);
        float rest=(float)Math.Floor(step+.5f);
        float slot=rest+(planted+2*u-rest)*pace;
        float lift=.184f*(float)Math.Pow(Math.Max(0,Math.Sin(t*Math.PI)),.76)*pace;
        V onStep=origin+side*(leg*(.137f+.035f*duck))-forward*.069f;
        if(alongZ)onStep.z=origin.z+(slot-step)*run-forward.z*.071f-.036f;
        else onStep.x=origin.x+sign*(slot-step)*run-forward.x*.071f-sign*.036f;
        onStep.y=floor+riser*Round.Clamp(slot,0,steps)+.112f+lift;
        return boot+(onStep-boot)*mix;
    }
    public V Parcel(V foot){
        float tread=Round.Clamp((float)Math.Floor(step+.5f),0,steps);
        return new V(foot.x,floor+riser*tread+.015f,foot.z)+(alongZ?V.Z:V.X*sign)*((tread-step)*run);

    }
}
static class PatrolKit {
    const int Graphite=0x172126,Orange=0xf9a347,Rim=0x849391,Teal=0x64ffe0;
    public static void Radio(Mesh m,V h,V side,V up,V face,float call,float age,int style){
        V ear=h+(up*.119f-side*.124f+face*.009f)*NeckPose.Scale;
        V n=side*-1;
        m.Line(ear,ear+up*.049f+side*.012f,.009f,Graphite,8);
        m.Line(ear+up*.049f+side*.012f,ear+up*.046f+side*.036f-face*.031f,.008f,Graphite,8);
        m.Block(ear,side*.019f,up*.036f,face*.028f,Graphite,8);
        m.Disc(ear+n*.021f,n,.033f,Rim,2,16);
        m.Disc(ear+n*.022f,n,.029f,0x273438,2,16);
        m.Disc(ear+n*.023f,n,.019f,Graphite,8,12);
        int color=call>.1f?Teal:Orange;
        m.Disc(ear+n*.024f,n,.015f,color,4,12,.012f);
        m.Disc(ear+n*.025f,n,.005f,color,4,8);
        V prev=ear;
        for(int j=1;j<=7;j++){
            float k=j/7f;
            V p=ear+(side*(.069f*k*k)-up*(.084f*k-.024f*k*k)+face*(.20f*k-.077f*k*k))*NeckPose.Scale;
            m.Line(prev,p,.0037f,j<3?Rim:Graphite);prev=p;
        }
        m.Block(prev,side*.015f,up*.008f,face*.009f,Graphite,8);
        for(int i=0;i<3;i++){
            V p=prev+face*.0096f+side*((i-1)*.006f);
            bool lit=call>.3f && Math.Sin(age*13+style+i*1.6f)>-.23f;
            m.Block(p,side*.0015f,up*.004f,face*.0008f,lit?Teal:Rim,lit?4:2);
        }
    }
    public static void Readout(Mesh m,V wrist,V elbow,V side,V up,float age,int id){
        V longAxis=(wrist-elbow).Unit;
        V normal=(side*(-.1f)+up*.8f+(elbow-wrist)*.26f).Unit;
        V x=V.Cross(normal,longAxis).Unit;
        V n=V.Cross(longAxis,x).Unit;
        V center=wrist-longAxis*.104f+n*.073f;
        void Plate(float a,float b,float h,float w,float d,float depth,int col,int mat=2){
            m.Block(center+x*a+longAxis*b+n*h,x*(w*.5f),longAxis*(d*.5f),n*(depth*.5f),col,mat);
        }
        Plate(0,0,-.008f,.129f,.151f,.041f,Graphite,8);
        for(int sideSign=-1;sideSign<=1;sideSign+=2){
            Plate(sideSign*.062f,0,-.021f,.013f,.126f,.038f,0x594d3e,8);
            Plate(sideSign*.063f,.016f,.015f,.006f,.044f,.012f,Orange,2);
            for(int j=-1;j<=1;j+=2)Plate(sideSign*.061f,.064f*j,.012f,.009f,.009f,.008f,Rim);
        }
        Plate(0,0,.01f,.115f,.127f,.011f,Rim);
        Plate(0,0,.017f,.105f,.119f,.006f,0x102329);
        Plate(-.019f,.044f,.021f,.055f,.007f,.002f,Teal,4);
        for(int j=0;j<5;j++){
            float a=(j-2)*.019f;
            float h=.016f+.013f*(1+(float)Math.Sin(j*1.24f+age*3.23f+id));
            Plate(a,-.023f+h*.5f,.021f,.012f,h,.002f,j==id%5?Orange:Teal,4);
        }
        for(int j=0;j<7;j++)Plate((j-3)*.013f,-.041f,.021f,.009f,.006f,.002f,j<id%6+2?Orange:Rim,4);
    }
    public static void Insignia(Mesh m,V shoulder,V elbow,V side,int s,int style){
        V up=(shoulder-elbow).Unit;
        V n=(side-up*V.Dot(up,side)).Unit*s,across=V.Cross(up,n);
        V p=shoulder-up*.107f+n*.098f;
        m.Block(p,across*.056f,up*.054f,n*.008f,0x262524,8);
        m.Disc(p+n*.009f,n,.05f,0x8e2c24,8,14);
        m.Disc(p+n*.011f,n,.047f,Orange,2,14,.043f);
        m.Tri(p+n*.013f+up*.032f,p+n*.013f-across*.029f-up*.009f,p+n*.013f+across*.029f-up*.009f,n,0xfed38b,8);
        for(int j=0;j<=style;j++)m.Disc(p+n*.014f+across*((j-style*.5f)*.015f)-up*.024f,n,.005f,Orange,4,7);
    }
}
}
