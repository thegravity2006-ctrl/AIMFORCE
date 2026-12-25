using System;
using System.IO;
using System.Collections.Generic;

namespace Forge {
class Mesh {
    public Vertex[] v=new Vertex[32768];
    public int count,interiorStart=int.MaxValue;
    public V leftFoot,rightFoot,pelvis,hipAxis,chestAxis,shoulderAxis;
    public float armReach;
    public V wristL,wristR;
    public HoldFrame hold;
    public LoadFrame loadFrame;
    public float supportSpan;
    public V leftKnee,rightKnee,leftHip,rightHip,leftAnkle,rightAnkle;
    public V printL,printR,axisL,axisR;
    void Reserve(int n){if(count+n>v.Length)Array.Resize(ref v,Math.Max(v.Length>=2097152?v.Length+524288:v.Length*2,count+n));}
    public void Tri(V a,V b,V c,V normal,int color,float mat=1,float amp=1){
        Reserve(3);
        v[count++]=new Vertex(a,normal,color,mat,amp);
        v[count++]=new Vertex(b,normal,color,mat,amp);
        v[count++]=new Vertex(c,normal,color,mat,amp);
    }
    public void Face(V p,V u,V w,V n,int color,float mat=1){
        Tri(p-u-w,p+u-w,p+u+w,n,color,mat);
        Tri(p-u-w,p+u+w,p-u+w,n,color,mat);
    }
    public void Block(V p,V x,V y,V z,int c,float m=1){
        Face(p+x,y,z,x.Unit,c,m);Face(p-x,y,z,x.Unit*-1,c,m);
        Face(p+y,x,z,y.Unit,c,m);Face(p-y,x,z,y.Unit*-1,c,m);
        Face(p+z,x,y,z.Unit,c,m);Face(p-z,x,y,z.Unit*-1,c,m);
    }
    public void Box(float x,float y,float z,float w,float h,float d,int c,float m=1){
        Block(new V(x,y,z),V.X*(w*.5f),V.Y*(h*.5f),V.Z*(d*.5f),c,m);
    }
    public void Line(V a,V b,float r,int c,float mat=2){
        V f=(b-a).Unit, x=V.Cross(Math.Abs(f.y)>.95f?V.X:V.Y,f).Unit;
        Block((a+b)*.5f,x*r,V.Cross(f,x)*r,(b-a)*.5f,c,mat);
    }
    public void Disc(V p,V normal,float radius,int c,float mat=4,int sides=32,float inner=0){
        V x=V.Cross(Math.Abs(normal.y)>.95f?V.X:V.Y,normal).Unit;
        V y=V.Cross(normal,x);
        V last=x;
        for(int i=1;i<=sides;i++){
            double a=i*2*Math.PI/sides;
            V cur=x*(float)Math.Cos(a)+y*(float)Math.Sin(a);
            Tri(p+last*inner,p+cur*radius,p+last*radius,normal,c,mat);
            if(inner>0)Tri(p+last*inner,p+cur*inner,p+cur*radius,normal,c,mat);
            last=cur;
        }
    }
    public void Projector(Round r,V pos,V x,V y,V z,float scale){
        int start=count;
        Model(Models.Gear[r.gear],pos,x,y,z,scale);
        float fill=(float)r.ammo[r.gear]/r.Magazine(r.gear);
        // The authoring script packs all six indicator tags ahead of the static shell.
        for(int i=start;i<count && v[i].mat>=27;i++){
            float level=Round.Clamp(6*fill-(v[i].mat-27),0,1);
            v[i].c=v[i].c*level+new V(.079f,.14f,.16f)*(1-level);
        }
    }
    public void Model(Vertex[] model,V pos,V x,V y,V z,float scale){
        Reserve(model.Length);
        for(int i=0;i<model.Length;i++){
            Vertex a=model[i];V p=a.p,n=a.n;
            a.p.x=pos.x+(x.x*p.x+y.x*p.y+z.x*p.z)*scale;
            a.p.y=pos.y+(x.y*p.x+y.y*p.y+z.y*p.z)*scale;
            a.p.z=pos.z+(x.z*p.x+y.z*p.y+z.z*p.z)*scale;
            a.n.x=x.x*n.x+y.x*n.y+z.x*n.z;
            a.n.y=x.y*n.x+y.y*n.y+z.y*n.z;
            a.n.z=x.z*n.x+y.z*n.y+z.z*n.z;
            v[count++]=a;
        }
    }
}
static class Models {
    public static Vertex[] Crate,Lid,Satchel,Hands;
    public static readonly Vertex[][] Gear=new Vertex[Catalog.Gear.Length][];
    public static readonly Vertex[][] Suit=new Vertex[32][];
    static Vertex[] Read(BinaryReader r){
        var v=new Vertex[r.ReadInt32()];
        for(int i=0;i<v.Length;i++){
            V p=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            V n=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            v[i]=new Vertex(p,n,r.ReadInt32(),r.ReadSingle());
            if(v[i].mat>=2097152){
                int code=(int)v[i].mat-2097152;
                v[i].mat=114-(code>>16);
                v[i].u=(code&255)/255f;v[i].v=((code>>8)&255)/255f;
            }else if(v[i].mat>=1048576){
                // Hair patches carry a byte for each of the two strand coordinates.
                int code=(int)v[i].mat-1048576;
                v[i].mat=201+(code>>16);
                v[i].u=(code&255)/255f;v[i].v=((code>>8)&255)/255f;
            }
        }
        return v;
    }
    public static readonly Vertex[][][] Guard=new Vertex[3][][],FarGuard=new Vertex[3][][];
    public static readonly Vertex[] PatrolGear,EliteGear;
    static Vertex[] Reduce(Vertex[] model,float step){
        var list=new List<Vertex>();
        float Snap(float x)=>(float)Math.Round(x/step)*step;
        Vertex SnapV(Vertex v){v.p=new V(Snap(v.p.x),Snap(v.p.y),Snap(v.p.z));return v;}
        for(int j=0;j<model.Length;j+=3){
            Vertex a=SnapV(model[j]),b=SnapV(model[j+1]),c=SnapV(model[j+2]);
            if(V.Cross(b.p-a.p,c.p-a.p).Length<step*step*.45f)continue;
            list.Add(a);list.Add(b);list.Add(c);
        }
        return list.ToArray();
    }
    // Cluster the skin and hair separately at load time. Keep expression ribbons and
    // corneas intact, so the same morphs still work in the intermediate mesh.
    public static readonly LipRig[] Lips=new LipRig[8];
    public static readonly Vertex[][] MidHead=new Vertex[4][];
    public static readonly Vertex[] MidHair;
    struct Cell {
        public V sum;
        public int samples;
    }
    static Vertex[] HeadMesh(Vertex[] source){
        int[] ids=new int[source.Length];
        var clusters=new Dictionary<int,Cell>(9000);
        for(int i=0;i<source.Length;i++){
            ref Vertex v=ref source[i];
            if(v.mat>=32 && v.mat<200)continue;
            int group=v.mat==216?7:v.mat>=203?1:v.mat>=201?2:v.mat==18?3:4;
            // The fine nostril openings and folded pinnae disappear under
            // the general head grid. Preserve them with local subdivisions.
            if(group==1&&Math.Abs(v.p.x)<.024f&&v.p.y>.081f&&v.p.y<.106f&&v.p.z>.1f)group=5;
            if(group==3&&Math.Abs(v.u)>.192f)group=6;
            if(group==1&&Math.Abs(v.p.x)<.039f&&v.p.y>.046f&&v.p.y<.078f&&v.p.z>.085f)group=8;
            float spacing=group==1?.0083f:group==2?.0097f:group==5?.00256f:group==6?.00364f:group==8?.00333f:.0053f;
            int Grid(float x)=>(int)Math.Round(x/spacing)+128;
            int key=ids[i]=(group<<24)|(Grid(v.p.x)<<16)|(Grid(v.p.y)<<8)|Grid(v.p.z);
            clusters.TryGetValue(key,out Cell cell);
            cell.sum+=v.p;cell.samples++;
            clusters[key]=cell;
        }
        var result=new List<Vertex>(source.Length/3);
        for(int i=0;i<source.Length;i+=3){
            if(ids[i]!=0 && (ids[i]==ids[i+1]||ids[i+1]==ids[i+2]||ids[i+2]==ids[i]))continue;
            for(int k=i;k<i+3;k++){
                Vertex v=source[k];
                if(ids[k]!=0){
                    var c=clusters[ids[k]];
                    v.p=c.sum*(1f/c.samples);
                }
                result.Add(v);
            }
        }
        return result.ToArray();
    }
    // Evaluate pigment and small contact shadows once, in the head's bind pose.
    // All four heads share landmark heights, but have different brow and cheek widths.
    static void Skin(Vertex[] head,int kind){
        for(int i=0;i<head.Length;i++){
            ref Vertex v=ref head[i];
            if(LipRig.Tagged(v.mat))continue;
            if(v.mat==40||v.mat==50||v.mat==136||v.mat==178)EyeRig.Bind(ref v,kind);
            if(v.mat==203){
                // Cylindrical, head-local coordinates keep the stubble stationary on the jaw.
                v.u=(float)Math.Atan2(v.p.x,v.p.z)*.106f;
                v.v=v.p.y;
                v.mat+=kind;
            }else if(v.mat%32!=18)continue;
            if(v.mat==18&&Math.Abs(v.p.x)>.076f&&v.p.y>.075f&&v.p.y<.16f&&Math.Abs(v.p.z)<.033f){
                // Separate UV strip for the side of the pinna so the shader
                // can light cartilage without stubble or cheek pigmentation.
                v.u=Math.Sign(v.p.x)*(.229f+v.p.z);
                v.v=v.p.y;
            }
            float x=Math.Abs(v.p.x)*1000,y=v.p.y*1000,z=v.p.z*1000;
            float Spot(float a,float b,float w,float h){
                float u=(x-a)/w,t=(y-b)/h;
                return (float)Math.Exp(-u*u-t*t);
            }
            float front=Round.Clamp((z-18)/42,0,1);
            float eye=Spot(40,134,24,11),cheek=Spot(kind==3?54:50,108,25,17);
            float warmth=front*(.81f*cheek+.6f*Spot(5,96,18,12))+.59f*Spot(105,114,12,29);
            float creases=.119f*eye+.23f*Spot(8,85,17,4)+.11f*Spot(7,47,24,6)+.076f*Spot(76,141,17,36);
            float occlusion=1-front*creases-.19f*Spot(17,8,62,24)-.12f*Round.Clamp((y-164)/34,0,1);
            float light=front*(.031f*Spot(50,116,29,9)+.049f*Spot(0,118,8,23)+.053f*Spot(0,32,19,14));
            float tone=occlusion+light;
            V c=v.c;
            v.c=new V(c.x*(tone+.035f*warmth),c.y*(tone-.041f*warmth),c.z*(tone-.026f*warmth));
        }
    }
    static Models(){using(var r=new BinaryReader(Dx.Asset("meshes"))){Crate=Read(r);Lid=Read(r);Satchel=Read(r);for(int i=0;i<Gear.Length;i++)Gear[i]=Read(r);Hands=Read(r);}
        for(int g=5;g<=6;g++)Gear[g]=HoldFrame.CompactDetail(Gear[g],g);
        using(var r=new BinaryReader(Dx.Asset("operator")))for(int i=0;i<Suit.Length;i++)Suit[i]=Read(r);
        for(int i=0;i<4;i++){
            Skin(Suit[15+i],i);
            EyeRig.FitEdges(Suit[15+i],i);
            MidHead[i]=HeadMesh(Suit[15+i]);
            Lips[i]=new LipRig(Suit[15+i]);
            Lips[i+4]=new LipRig(MidHead[i]);
        }
        MidHair=HeadMesh(Suit[20]);
        // Faces are shared with the source groups; only dyed cloth and webbing need copies.
        V[] cloth={new V(1.29f,.944f,.87f),new V(.78f,.97f,1.29f),new V(1.31f,1.18f,.91f)};
        V[] straps={new V(1.22f,.94f,.86f),new V(.81f,.89f,1.11f),new V(.87f,.79f,.71f)};
        for(int style=0;style<Guard.Length;style++){
            var close=Guard[style]=(Vertex[][])Suit.Clone();
            var far=FarGuard[style]=new Vertex[Suit.Length][];
            for(int i=0;i<Suit.Length;i++){
                if(i==1||i>=15&&i<=21||i==26||i==31)continue;
                var verts=close[i]=(Vertex[])Suit[i].Clone();
                for(int j=0;j<verts.Length;j++){
                    ref Vertex v=ref verts[j];
                    if(v.mat==4)v.c=new V(1,.28f,.093f);
                    if(v.mat!=9 && v.mat!=8)continue;
                    V dye=v.mat==9?cloth[style]:straps[style];
                    v.c=new V(v.c.x*dye.x,v.c.y*dye.y,v.c.z*dye.z);
                }
                far[i]=Reduce(verts,.036f);
            }
            far[16+style]=Reduce(close[16+style],.024f);
            var shell=close[21]=(Vertex[])Suit[21].Clone();
            for(int k=0;k<shell.Length;k++){
                ref Vertex v=ref shell[k];
                if(v.mat==207 && v.c.x<v.c.z){
                    float tone=v.c.y;
                    v.c=style==0?new V(1.33f,.74f,.532f)*tone:style==1?new V(.54f,.89f,1.12f)*tone:new V(.913f,.982f,.51f)*tone;
                }
            }
            far[21]=Reduce(shell,.02f);
        }
        PatrolGear=Reduce(Gear[1],.03f);EliteGear=Reduce(Gear[7],.03f);
    }
}
struct Solid {
    public V low,high;
    public Solid(V p,V size){low=p-size*.5f;high=p+size*.5f;}
    static bool Slab(float p,float d,float l,float h,ref float near,ref float far){
        if(Math.Abs(d)<.00001f)return p>=l && p<=h;
        float a=(l-p)/d,b=(h-p)/d;
        near=Math.Max(near,Math.Min(a,b));far=Math.Min(far,Math.Max(a,b));return near<far;
    }
    public float Intersect(V p,V d,float max){
        float t=0,f=max;
        if(Slab(p.x,d.x,low.x,high.x,ref t,ref f) && Slab(p.y,d.y,low.y,high.y,ref t,ref f) && Slab(p.z,d.z,low.z,high.z,ref t,ref f))return t;
        return max;
    }
}
partial class Port {
    public readonly Mesh map=new Mesh();
    public readonly List<Solid> walls=new List<Solid>();
    public readonly V[] caches={new V(-7,.02f,9),new V(10,.02f,22),new V(-8,.02f,32)};

    const int ink=0x303b40,gray=0x9b9a8c,sand=0xd1c3a4,yellow=0xe6aa37,rust=0xb04d2d,teal=0x356572;
    public readonly bool dam;
    public const float Deck=10.8f;
    // Slab tests on the same 8 m cells used for movement. Cell indexing expands
    // every solid by 1 m, covering camera padding and exact grid-line rays.
    float Obstruction(V p,V dir,float d,float padding){
        int x=Cell(p.x),z=Cell(p.z),sx=dir.x>=0?1:-1,sz=dir.z>=0?1:-1;
        float dx=Math.Abs(dir.x)<.0000001f?float.PositiveInfinity:Math.Abs(8/dir.x);
        float dz=Math.Abs(dir.z)<.0000001f?float.PositiveInfinity:Math.Abs(8/dir.z);
        float tx=float.IsInfinity(dx)?dx:((x+(sx>0?1:0))*8-p.x)/dir.x;
        float tz=float.IsInfinity(dz)?dz:((z+(sz>0?1:0))*8-p.z)/dir.z;
        V pad=new V(padding,padding,padding);
        while(true){
            if(cells.TryGetValue(x+z*512,out var group)){
                foreach(var block in group){
                    var box=block;
                    if(padding>0){box.high+=pad;box.low-=pad;}
                    d=box.Intersect(p,dir,d);
                }
            }
            if(Math.Min(tx,tz)>=d)break;
            if(tx<tz){x+=sx;tx+=dx;}else{z+=sz;tz+=dz;}
        }
        return d;
    }
    public float Trace(V p,V dir,float d=360){
        foreach(var room in suites)if(!room.open)d=room.gate.Intersect(p,dir,d);
        d=Obstruction(p,dir,d,0);
        if(dir.y<-.001f)d=Math.Min(d,-p.y/dir.y);
        return Math.Max(0,HillsHit(p,dir,d));
    }
    public float Boom(V p,V dir,float d){
        foreach(var room in suites)if(!room.open)d=room.gate.Intersect(p,dir,d);
        d=Obstruction(p,dir,d,.14f);

        if(dir.y<-.001f)d=Math.Min(d,(.14f-p.y)/dir.y);
        return Math.Max(0,HillsHit(p,dir,d)-.035f);
    }
    public bool Blocked(V eye)=>!CanStand(eye.x,eye.z,eye.y-1.58f,1.79f);
    static bool Contains(Solid b,float x,float z){
        float dx=Math.Max(Math.Max(b.low.x-x,x-b.high.x),0),dz=Math.Max(Math.Max(b.low.z-z,z-b.high.z),0);
        return dx*dx+dz*dz<.325f*.325f;
    }
    // Query only the nearby colliders while sliding, stepping and resolving vertical contacts.
    readonly Dictionary<int,List<Solid>> cells=new Dictionary<int,List<Solid>>();
    static int Cell(float x)=>(int)Math.Floor(x/8);
    void Index(){
        foreach(var b in walls)for(int x=Cell(b.low.x-1);x<=Cell(b.high.x+1);x++)for(int z=Cell(b.low.z-1);z<=Cell(b.high.z+1);z++){
            int key=x+z*512;
            if(!cells.TryGetValue(key,out var list))cells[key]=list=new List<Solid>();list.Add(b);
        }
    }
    static readonly List<Solid> empty=new List<Solid>();
    List<Solid> Nearby(float x,float z)=>cells.TryGetValue(Cell(x)+Cell(z)*512,out var list)?list:empty;
    public bool CanStand(float x,float z,float foot,float h){
        if(dam?(Math.Abs(x)>337.65f || z< -483.65f || z>191.65f):(Math.Abs(x)>17.3f || z< -6.75f || z>42.3f))return false;
        if(foot+.015f<Terrain(x,z))return false;
        if(foot<AccessRoom.Height)foreach(var room in suites)if(!room.open&&room.Bottom<foot+h-.001f&&Contains(room.gate,x,z))return false;
        foreach(var b in Nearby(x,z))if(b.high.y>foot+.001f && b.low.y<foot+h-.001f && Contains(b,x,z))return false;
        return true;
    }
    public float Ground(float x,float z,float maxY){
        float floor=Terrain(x,z);
        foreach(var b in Nearby(x,z))if(b.high.y<=maxY+.001f && b.high.y>floor && Contains(b,x,z))floor=b.high.y;
        return floor;
    }
    public float Ceiling(float x,float z,float foot){
        float roof=100;
        foreach(var room in suites)
            if(room.opening&&room.Bottom>foot+.01f&&room.Bottom<roof&&Contains(room.gate,x,z))roof=room.Bottom;
        foreach(var b in Nearby(x,z))if(b.low.y>foot+.01f && b.low.y<roof && Contains(b,x,z))roof=b.low.y;
        return roof;
    }
    void Wall(float x,float y,float z,float w,float h,float d,int c,int mat=1){
        walls.Add(new Solid(new V(x,y,z),new V(w,h,d)));
        map.Box(x,y,z,w,h,d,c,mat);
    }
    void Container(float x,float z,int c,bool stack=false,float width=5.6f){
        float y=stack?2.91f:0;
        Wall(x,y+1.44f,z,width,2.88f,2.8f,c,2);
        for(int s=-1;s<=1;s+=2){
            for(float xx=-width*.5f+.19f;xx<width*.5f-.1f;xx+=.29f)
                map.Box(x+xx,y+1.43f,z+s*1.404f,.115f,2.66f,.064f,c,2);
            for(int i=0;i<2;i++){
                map.Box(x,y+.067f+i*2.76f,z+s*1.42f,width,.132f,.11f,ink,2);
                map.Box(x+s*width*.5f,y+1.44f,z+(i*2-1)*1.365f,.13f,2.88f,.127f,ink,2);
            }
            for(int j=-1;j<=1;j+=2){
                map.Box(x+s*(width*.5f+.025f),y+1.45f,z+j*.65f,.07f,2.59f,1.23f,c,2);
                map.Box(x+s*(width*.5f+.087f),y+1.45f,z+j*.38f,.067f,2.75f,.056f,gray,2);
                map.Box(x+s*(width*.5f+.087f),y+.86f,z+j*.58f,.07f,.07f,.52f,ink,2);
            }
            map.Box(x+width*.34f,y+2.24f,z+s*1.449f,.58f,.41f,.018f,sand,2);
            map.Box(x+width*.34f,y+2.29f,z+s*1.463f,.47f,.155f,.018f,ink,2);
            map.Box(x+width*.34f,y+2.109f,z+s*1.463f,.47f,.043f,.018f,ink,2);
        }
    }
    void Paint(float x,float z,float w,float d,int color=0xe7b04e){
        map.Face(new V(x,.014f,z),V.X*(w/2),V.Z*(d/2),V.Y,color,1);
    }
    void Number(int number,float x,float y,float z,float size,int color){
        int mask=new[]{63,6,91,79,102,109,125,7,127,111}[number];
        float w=.43f*size,l=.087f*size;
        for(int i=0;i<7;i++){
            if((mask&(1<<i))==0)continue;
            if(i==0||i==3||i==6)
                map.Box(x,y+(i==0?.45f:i==3?-.45f:0)*size,z,w,l,.032f,color,2);
            else map.Box(x+(i<3?1:-1)*(w-l)*.5f,y+(i==1||i==5?.225f:-.225f)*size,z,l,.451f*size,.032f,color,2);
        }
    }
    void Crane(float x,float z,float h,int sign){
        for(int s=-1;s<=1;s+=2){
            V a=new V(x+s*2.7f,0,z),b=new V(x+s*.84f,h,z);
            map.Line(a,b,.32f,0xb87932);
            map.Line(new V(x+s*2.1f,h*.33f,z),new V(x-s*1.36f,h*.7f,z),.15f,ink);
        }
        map.Box(x,h-1,z,4,2.35f,2.8f,0xda8932,2);
        map.Box(x-.8f,h-.77f,z-1.43f,1.9f,.9f,.16f,ink,3);
        V top=new V(x,h+5,z);
        for(int s=-1;s<=1;s+=2){
            map.Line(new V(x+s*1.5f,h,z),top,.16f,ink);
            map.Line(new V(x+s*sign*(s==1?16:6),h,z),top,.052f,ink);
        }
        for(int i=0;i<2;i++)map.Box(x+sign*5,h+i*1.19f,z,24,.167f,1.62f,0xd58b35,2);
        for(int i=-7;i<17;i++)map.Line(new V(x+sign*i,h+(i&1)*1.2f,z-.73f),new V(x+sign*(i+1),h+(1-(i&1))*1.2f,z-.73f),.074f,0xb8742f);
        map.Box(x-sign*5,h-.56f,z,3.3f,1.6f,2.8f,ink);
        for(int a=12;a<=13;a++)map.Box(x+sign*a,h-3.5f,z,.06f,7,.06f,ink);
        map.Box(x+sign*12.5f,h-7,z,1.6f,.84f,1.1f,yellow);
    }
    void Building(float x,float z,float w,float h,int index){
        map.Box(x,h/2,z,w,h,7,0xb6afa0);
        map.Box(x,h-.14f,z,w+.45f,.5f,7.4f,ink,2);
        map.Box(x,1.12f,z-3.51f,w,2.24f,.07f,0x656d69);
        for(float xx=x-w*.5f+.8f;xx<x+w*.5f-.45f;xx+=1.75f){
            map.Box(xx,h-1.86f,z-3.57f,1.48f,1.69f,.12f,0x304751,3);
            map.Box(xx,h-1.89f,z-3.67f,1.48f,.075f,.1f,ink);
        }
        for(int k=0;k<2;k++){
            map.Box(x,h+k*.76f,z-3.47f,w,.082f,.08f,ink);
            map.Box(x+(k*2-1)*w*.48f,h*.49f,z-3.65f,.24f,h,.31f,0x6f7772);
        }
        for(float xx=x-w*.5f;xx<x+w*.5f;xx+=1.52f)map.Box(xx,h+.41f,z-3.47f,.049f,.85f,.05f,ink);
        map.Box(x,h-3.2f,z-3.76f,w,.23f,.55f,0xb15732);
        map.Box(x-1.7f,2,z-3.6f,4.9f,4,.11f,ink,2);
        for(int i=0;i<14;i++)map.Box(x-1.7f,.2f+i*.275f,z-3.68f,4.65f,.045f,.06f,0x616368,2);
        Number(0,x+2,2.29f,z-3.68f,2.41f,0xe6ddc6);
        Number(index,x+3.32f,2.29f,z-3.68f,2.41f,0xe6ddc6);
    }
    void Barricade(float x,float z){
        Wall(x,.57f,z,3.33f,1.14f,.73f,gray);
        map.Box(x,.17f,z,3.47f,.34f,.92f,0x787569);
        for(int s=-1;s<=1;s+=2){
            map.Box(x,.84f,z+s*.374f,3.27f,.31f,.03f,ink);
            for(int i=-3;i<=3;i++)map.Block(new V(x+.45f*i,.84f,z+s*.393f),new V(.097f,0,0),new V(.085f,.15f,0),V.Z*.012f,yellow,2);
        }
    }
    public Port(bool expanded=false){
        dam=expanded;
        if(dam){
            map.v=new Vertex[6815744]; // capacity for the basin, hills and 28 procedurally furnished sites
            BuildDam();Arrange(715);return;
        }
        var rng=new Random(99);
        for(int layer=0;layer<2;layer++){
            V[,] ridge=new V[361,6];
            for(int i=0;i<=360;i++){
                double a=i*Math.PI/180;
                V n=new V((float)Math.Sin(a),0,(float)Math.Cos(a));
                float h=(float)(17+layer*10+5*Math.Sin(5*a+layer)+3*Math.Cos(a*8)+2*Math.Cos(a*14)+Math.Sin(a*36)+rng.NextDouble()*1.5);
                for(int k=0;k<=5;k++)ridge[i,k]=n*(52+layer*21+k*3+rng.Next(4))+new V(0,(h+5)*k/5-5,17);
            }
            for(int i=0;i<360;i++)for(int k=0;k<5;k++){
                V a=ridge[i,k],b=ridge[i+1,k],c=ridge[i,k+1],d=ridge[i+1,k+1];
                int color=layer==1?0x595763:0x695849;
                map.Tri(a,b,c,V.Cross(c-a,b-a).Unit,color,5);
                map.Tri(c,d,b,V.Cross(d-c,b-c).Unit,color,5);
            }
        }
        foreach(int s in new[]{-1,1}){
            float x=s*12;
            for(int k=0;k<2;k++){
                float z=23+17*k,h=12+k*2;
                map.Box(x,h/2,z,.126f,h,.126f,ink,2);
                map.Box(x,h-.24f,z,2.17f,.124f,.124f,ink,2);
                if(k==0)for(int j=-1;j<=1;j++){
                    V prev=new V(x+.87f*j,h,z);
                    for(int seg=1;seg<=16;seg++){
                        float t=seg/16f;
                        V next=new V(x+.87f*j,h+2*t-1.7f*(float)Math.Sin(Math.PI*t),z+17*t);
                        map.Line(prev,next,.014f,ink);prev=next;
                    }
                }
            }
        }
        for(int k=0;k<3;k++){
            float x=-6.4f+k*.61f;
            map.Box(x,10,49,.105f,12,.105f,ink,2);
            map.Box(x,16.08f,49,.156f,.183f,.156f,0xff5d31,4);
        }
        for(int i=0;i<6;i++)map.Box(-5.77f,10.6f+.83f*i,49,1.42f,.09f,.09f,ink,2);
        map.Box(0,-.12f,16,110,.24f,118,0x888780,0);
        for(int s=-1;s<=1;s+=2){
            Paint(s*4.9f,17,.118f,51);
            Paint(s*5.15f,17,.06f,51,0xe9dfbb);
            for(int i=-1;i<9;i++)Paint(s*9,5*i,7.5f,.108f,0xd9cfb6);
            Wall(18.2f*s,2,18,1.1f,4,52,gray);
            for(int z=-7;z<45;z+=4){
                map.Box(s*17.61f,2.52f,z,.37f,5.08f,.31f,ink,2);
                map.Box(s*17.55f,1.17f,z,.2f,1.77f,3.94f,0x516164);
            }
            for(int j=0;j<3;j++)map.Box(s*17.6f,4.26f+j*.32f,18,.05f,.05f,52,ink,2);
            for(int i=0;i<3;i++){
                float x=15*s,z=6+15*i;
                map.Box(x,4.53f,z,.17f,9.06f,.17f,ink,2);
                map.Box(x,9.05f,z,2.38f,.81f,.27f,ink,2);
                for(int k=-2;k<=2;k++)map.Box(x+k*.451f,9.05f,z-.15f,.35f,.62f,.056f,0xffedbb,4);
            }
        }
        for(int i=-1;i<11;i++)Paint(0,4*i,.12f,1.8f,0xe5decb);
        for(int i=-3;i<=3;i++)Paint(i*1.25f,4,.65f,1.17f,0xe4d9bd);
        Wall(0,2,-7.65f,37,4,1.07f,0x676f6d);
        Wall(0,1.07f,43.2f,36,2.14f,1,gray);
        Building(0,47.5f,15,8.7f,7);Building(-15,49,14,11,6);Building(15,48.4f,14,7.9f,8);
        for(int j=-1;j<=1;j++)Building(27*j,63,24,13+4*j,4+j);
        Crane(20,36,17,-1);Crane(-24,47,21,1);
        for(int s=-1;s<=1;s+=2){
            for(int k=0;k<4;k++){
                float x=s*(24+k%2*7),z=k*11;
                map.Box(x,4.8f,z,9,9.6f,9,0x9d988c);
                map.Box(x,9.65f,z,9.6f,.28f,9.8f,ink);
                map.Box(x,10.73f,z,4.67f,2.14f,3.6f,0x6b7472,2);
            }
        }
        Container(-10.9f,4.5f,rust);Container(-10.9f,4.5f,teal,true);
        Container(10.3f,6.7f,teal);Container(15f,9.6f,0xa88955);
        Container(-13.7f,14,teal);Container(-7.85f,14,0x285762);
        Container(-10.87f,14,0xb6793b,true);
        Container(7.9f,17,rust);Container(7.9f,17,0x904732,true);
        Container(14,17,0x5e6c60);Container(14,28,teal);
        Container(-8.9f,24,rust);Container(-14.6f,24,0xa98655);
        Container(-13.6f,35.9f,teal);Container(-7.8f,36,0x9a4b36);
        Container(8,32,0xbfa364);Container(12.7f,34.9f,teal);
        Barricade(-5.04f,6.3f);Barricade(4.81f,11);Barricade(-3.14f,19);
        Barricade(4.31f,26.7f);Barricade(-.63f,34.39f);Barricade(10,39.5f);
        for(int i=0;i<3;i++){
            V p=caches[i];
            for(int j=-1;j<=1;j+=2)Paint(p.x+j,p.z,.1f,1.87f);
        }
        Index();
    }
}
}
