using System;
using System.Collections.Generic;

namespace Forge {
partial class Port {
    // 36 buildings x 4 storeys. Each tile covers 32 x 32 m at four texels per metre.
    // The last 360 rows index the tiles with 2 m cells in world coordinates.
    internal const int IndoorWidth=1536,IndoorHeight=1896;
    internal byte[] indoor;
    static int IndoorCell(int x,int z)=>4*((IndoorWidth+z)*IndoorWidth+x);
    void BakeLevels(){
        if(indoor==null)indoor=new byte[IndoorWidth*IndoorHeight*4];
        else Array.Clear(indoor,0,indoor.Length);
        var nearby=new List<Solid>(640);
        foreach(var b in blocks){
            int cx=(int)Math.Round(b.at.x),cz=(int)Math.Round(b.at.z);
            int left=(int)Math.Floor((b.at.x-b.W+360)/2),right=(int)Math.Floor((b.at.x+b.W+360)/2);
            int top=(int)Math.Floor((b.at.z-b.D+520)/2),bottom=(int)Math.Floor((b.at.z+b.D+520)/2);
            for(int z=top;z<=bottom;z++)for(int x=left;x<=right;x++){
                int i=IndoorCell(x,z);
                indoor[i]=(byte)((x*2-360-cx+16)*4);
                indoor[i+1]=(byte)((z*2-520-cz+16)*4);
                indoor[i+2]=(byte)(1+4*b.index);
                indoor[i+3]=(byte)(b.First*100+b.floors);
            }
            nearby.Clear();
            foreach(var ob in walls){
                if(ob.high.x<b.at.x-b.W-.3f||ob.low.x>b.at.x+b.W+.3f||
                   ob.high.z<b.at.z-b.D-.3f||ob.low.z>b.at.z+b.D+.3f)continue;
                if(ob.high.y-ob.low.y<.18f||ob.high.x-ob.low.x>29||ob.high.z-ob.low.z>27)continue;
                nearby.Add(ob);
            }
            for(int level=b.First;level<b.floors;level++){
                int tile=4*b.index+level;
                int ox=128*(tile%12),oz=128*(tile/12);
                float floor=b.at.y+level*Pavilion.Rise;
                void Fill(V p,float rx,float rz,float range,int channel,float strength){
                    float ux=(p.x-cx+16)*4-.5f,uz=(p.z-cz+16)*4-.5f;
                    float r=range*4;rx*=4;rz*=4;
                    int x0=Math.Max(0,(int)(ux-rx-r)),x1=Math.Min(127,(int)(ux+rx+r+1));
                    int z0=Math.Max(0,(int)(uz-rz-r)),z1=Math.Min(127,(int)(uz+rz+r+1));
                    for(int z=z0;z<=z1;z++){
                        float dz=Math.Max(0,Math.Abs(z-uz)-rz);
                        int index=((oz+z)*IndoorWidth+ox+x0)*4+channel;
                        for(int x=x0;x<=x1;x++,index+=4){
                            float dx=Math.Max(0,Math.Abs(x-ux)-rx);
                            float t=Math.Max(0,1-(float)Math.Sqrt(dx*dx+dz*dz)/r);
                            float falloff=channel==0?t*t:t*t*(3-2*t);
                            byte intensity=(byte)(255*strength*falloff);
                            if(intensity>indoor[index])indoor[index]=intensity;
                        }
                    }
                }
                V At(float x,float z)=>b.P(x,0,z);
                Fill(b.at,b.W-.65f,b.D-.65f,.67f,3,1);
                foreach(var solid in nearby){
                    if(solid.low.y>floor+.29f||solid.high.y<=floor+.145f)continue;
                    var center=(solid.low+solid.high)*.5f;
                    var dim=(solid.high-solid.low)*.5f;
                    // Broad floor slabs are not separate occluders.
                    if(dim.x>1.51f&&dim.z>1.51f)continue;
                    Fill(center,dim.x,dim.z,dim.y>.83f?1.04f:.72f,0,dim.y>.83f?.81f:.63f);
                }
                float desk=(b.D+(b.Upper?4.5f:5.32f))*.5f;
                int room=b.theme==0||b.theme==2||b.theme==4?2:1;
                int task=room==2?1:2;
                Fill(At(0,0),.18f,1.4f,3.04f,room,.66f);
                Fill(At(b.Bypass,(b.Passage(level)+3.24f)*.5f),.09f,2.5f,2.27f,2,.57f);
                Fill(At(b.Upper?-2.35f:-1.49f,b.Passage(level)),.1f,.65f,1.62f,2,.94f);
                Fill(At(b.Upper?-2.2f:-1.42f,.16f),.13f,.22f,1.63f,1,.61f);
                foreach(int s in new[]{-1,1}){
                    Fill(b.RoomPlate(level,s)+V.X*(b.sign*.274f),.073f,.374f,1.127f,2,.716f);
                    Fill(b.ReturnPlate(level,s)-V.Z*(s*.162f),.574f,.09f,1.483f,room,.58f);
                    Fill(At(0,s*desk),.18f,1.11f,2.94f,2,.63f);
                    Fill(At(b.Upper?-4.41f:-3.68f,s*desk),.14f,.82f,3.43f,room,.86f);
                    Fill(At(-b.W+1.68f,s*desk),.78f,.125f,2.21f,task,.68f);
                    Fill(At(b.Stair,b.LandingLight(level,s)),.68f,.12f,2.74f,1,.74f);
                    Fill(At(b.Upper?7.03f:4.56f,s*(b.Upper?1.45f:9.2f)),.38f,.64f,2.81f,task,.56f);
                }
                Fill(At(-b.W+1.86f,-1.63f),.087f,1.226f,1.658f,1,.665f);
                foreach(var guide in guides){
                    if(guide.building!=b||guide.start!=level)continue;
                    Fill(guide.foot,.824f,.259f,2.316f,guide.up?1:2,.942f);
                }
                foreach(var bay in windowBays){
                    if(bay.building!=b.index||bay.floor!=level)continue;
                    V lamp=bay.at+bay.forward*.44f;
                    Fill(lamp,.848f,.091f,1.85f,bay.Warm?1:2,.971f);
                }
                if(b.Upper)Fill(At(-8.49f,-.68f),.89f,.089f,3.79f,2,.72f);
            }
        }
    }
    internal byte FloorLight(V point,int level,int channel){
        int x=(int)Math.Floor((point.x+360)*.5),z=(int)Math.Floor((point.z+520)*.5);
        int idx=IndoorCell(x,z),id=indoor[idx+2]-1+level;
        if(indoor[idx+2]==0||level<indoor[idx+3]/100||level>=indoor[idx+3]%100)return 0;
        int localX=(int)((point.x+360-x*2)*4)+indoor[idx],localZ=(int)((point.z+520-z*2)*4)+indoor[idx+1];
        return indoor[((id/12*128+localZ)*IndoorWidth+id%12*128+localX)*4+channel];
    }
}
}
