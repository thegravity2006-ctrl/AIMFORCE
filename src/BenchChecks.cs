using System;
namespace Forge {
static partial class Checks {
    internal static void CheckBenchGeometry(){
        for(int k=0;k<6;k++){
            var kit=BenchRig.All[k];
            Assert(kit.detail.Length>4800&&kit.detail.Length<20000,"countertop complexity "+k);
            Assert(kit.display.z>.186f&&kit.width>.25f,"instrument footprint "+k);
            foreach(var mesh in new[]{kit.body,kit.detail})foreach(var v in mesh){
                V a=v.p;
                Assert(Math.Abs(a.x)<1.552f&&a.y>-.997f&&a.y<.731f&&a.z>-.52f&&a.z<.713f&&
                    Math.Abs(v.n.Length-1)<.006f,"countertop mesh "+k+" "+a.x+" "+a.y+" "+a.z);
            }
            byte[] data=DistrictArt.ContactMap(kit);
            int contact=0,soft=0;
            for(int i=0;i<data.Length;i+=4){
                if(data[i+2]>196)contact++;
                if(data[i+2]<14&&data[i+1]>32)soft++;
            }
            Assert(contact>6100&&soft>1300,"footprint and falloff "+k+" "+contact+" "+soft);
            int pos=4*((int)((kit.display.x/BenchRig.W+.5f)*DistrictArt.MaskW)+
                (int)(DistrictArt.MaskH*.967f)*DistrictArt.MaskW);
            Assert(data[pos+2]<17,"front edge kept clear "+k);
        }
    }
    // Per-layout collision and lighting tests. Independently probe from the aisle,
    // both at worktop height and through open air between the instrument cases.
    static void CheckBenchLayouts(Port port){
        int types=0,signs=0;
        for(int j=0;j<port.annexes.Count;j++){
            V centre=port.annexes[j];
            var site=port.camps[8+j];
            int side=Math.Sign(site.at.x-centre.x),k=site.kind;
            var kit=BenchRig.All[k];
            V origin=BenchRig.Origin(centre,side);
            V P(float x,float y,float z)=>origin+new V(x*side,y,z);
            float Probe(float x,float y)=>port.Trace(P(x,y,1.19f),V.Z*-1,1.892f);
            float face=new[]{.367f,.194f,.369f,.3635f,.2625f,.3535f}[k];
            float hit=Probe(kit.display.x,kit.display.y);
            Assert(Math.Abs(hit-(1.19f-face))<.004f,"instrument collision "+j+" "+k+" "+hit);
            float gap=new[]{.492f,.419f,-.752f,1.043f,.579f,-.36f}[k];
            Assert(Probe(gap,.28f)>1.49f,"blocked gap between devices "+j);
            Assert(Math.Abs(Probe(gap,-.034f)-.565f)<.004f,"worktop lip collision "+j);
            Assert(!port.CanStand(origin.x,origin.z,.041f,1.79f),"bench floor collision "+j);
            for(int s=-1;s<=1;s++){
                V pt=P(1.1f*s,0,1.095f);
                Assert(port.CanStand(pt.x,pt.z,.033f,1.79f),"bench approach "+j+" "+s);
                if(s!=0)Assert(Probe(.01f+1.355f*s,1.1375f)<1.46f,"mounted cabinet "+j);
            }
            int tx=(int)((origin.x+360)*4),tz=(int)((origin.z+520)*4);
            int offset=4*(tz*Port.FieldSize+tx);
            Assert(port.field[offset+1]>147&&port.field[offset+2]>86,"lamp balance "+j+" "+k);
            types|=1<<k;signs|=side>0?1:2;
        }
        Assert(port.annexes.Count==28&&types==63&&signs==3,"bench layout coverage");
    }
}
}
