using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Forge {
static partial class DistrictArt {
    // The last 128 rows of the existing sign atlas are reserved for guidance.
    static void Guidance(Graphics g){
        var state=g.Save();
        using(var han=new Font("Microsoft YaHei UI",32,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var big=new Font("Bahnschrift",70,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var en=new Font("Bahnschrift",19,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var pen=new Pen(Color.WhiteSmoke,6))
        using(var border=new Pen(Color.FromArgb(158,189,185),2))
        using(var ink=new SolidBrush(Color.FromArgb(22,40,48)))
        using(var amber=new SolidBrush(Color.FromArgb(242,173,70)))
        using(var aqua=new SolidBrush(Color.FromArgb(103,222,199)))
        using(var centre=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
            for(int i=0;i<8;i++){
                g.ResetTransform();g.TranslateTransform(256*i,3968);
                g.SetClip(new Rectangle(0,0,256,128));
                g.FillRectangle(ink,0,0,256,128);
                if(i<6){
                    bool up=i<3;
                    var tint=up?amber:aqua;
                    g.DrawRectangle(border,5,5,246,118);
                    g.FillRectangle(tint,9,9,7,110);
                    g.DrawString(up?"上行":"下行",han,Brushes.White,74,38,centre);
                    g.DrawString(up?"UP":"DOWN",en,tint,74,68,centre);
                    g.DrawString((up?i+2:i-2)+"F",big,tint,184,59,centre);
                    g.DrawLines(pen,new[]{new Point(28,107),new Point(56,107),new Point(56,96),new Point(84,96),new Point(84,84),new Point(112,84)});
                    for(int j=0;j<3;j++)g.FillRectangle(tint,143+j*32,99,24,7);
                }else{
                    g.FillRectangle(i==6?Brushes.Firebrick:Brushes.SeaGreen,5,5,246,118);
                    g.DrawRectangle(pen,11,11,234,106);
                    g.DrawString(i==6?"消防设施":"室外出口",han,Brushes.White,128,47,centre);
                    g.DrawString(i==6?"FIRE  HOSE":"EXIT",en,Brushes.White,128,88,centre);
                }
                g.ResetClip();
            }
        }
        g.Restore(state);
    }
}
sealed partial class Pavilion {
    // High concourses skip the mezzanine on the way up. Keep the light
    // above its actual threshold even when the opposite run is shorter.
    public float LandingLight(int level,int side){
        int first=side>0?(Upper&&level==2?0:level-1):level;
        return side*(HalfRun(first)+.851f);
    }
}
struct StairGuide {
    public readonly Pavilion building;
    public readonly int start,destination;
    public readonly V plate,normal,foot;
    public readonly bool up;
    public int Strip=>up?destination-1:destination+3;
    public StairGuide(Pavilion b,int from,int to){
        building=b;start=from;destination=to;up=to>from;
        float half=b.HalfRun(Math.Min(from,to));
        float s=up?-1:1;
        plate=b.P(b.Stair-1.355f,from*Pavilion.Rise+(up?1.712f:1.137f),s*(half-.516f));
        normal=V.X*(-b.sign);
        foot=b.P(b.Stair,from*Pavilion.Rise,s*(half+.851f));
    }
}
partial class Port {
    internal readonly List<StairGuide> guides=new List<StairGuide>(208);
    void GuideAt(Pavilion b,int from,int to){
        var guide=new StairGuide(b,from,to);
        guides.Add(guide);
        V axis=guide.normal,plate=guide.plate;
        // Attach the case to an existing railing, outside the walking width.
        Wall(plate.x,plate.y,plate.z,.108f,.579f,1.166f,0x213239,2);
        Plate(plate+axis*.057f,axis,1.104f,.552f,guide.Strip*256,3968,256,128);
        Plate(plate-axis*.057f,axis*-1,1.104f,.552f,guide.Strip*256,3968,256,128);
        for(int s=-1;s<=1;s+=2){
            V mount=plate+V.Z*(.363f*s)-axis*.026f;
            map.Line(mount-V.Y*.967f,mount-V.Y*.233f,.023f,0x637373);
        }
        V apron=guide.foot+V.Y*.023f;
        InteriorFace(apron,V.X*1.253f,V.Z*(guide.up?.46f:-.46f),V.Y,guide.up?0xeab14f:0x66d1c0,69);
    }
    void StageSigns(Pavilion b,int level,float wallX){
        float y=level*Pavilion.Rise;
        V front=V.X*b.sign;
        // Both side rooms and the connecting passage advertise their real
        // level. Ground exits alone carry the green exterior plaque.
        for(int s=-1;s<=1;s+=2){
            float z=s*(b.D+(b.Upper?4.5f:5.32f))*.5f;
            V door=b.P(wallX+.134f,y+2.837f,z);
            map.Box(door.x,door.y,door.z,.047f,.413f,1.309f,0x15262a,2);
            LevelName(b,level,door+front*.026f,front,1.246f);
            if(level==0){
                V exit=b.ExitPlate(s);
                Wall(exit.x,exit.y,exit.z,.991f,.528f,.158f,0x233637,2);
                Plate(exit-V.Z*(.082f*s),V.Z*(-s),.924f,.462f,1792,3968,256,128);
            }
        }
        V alarm=b.P(wallX+.413f,y+1.829f,.191f);
        Plate(alarm,front,.618f,.265f,1536,3968,256,128);
        // Dull rubber runner down the short service passage.
        float mid=(b.Passage(level)+3.24f)*.5f;
        InteriorFace(b.P(b.Bypass,y+.022f,mid),V.X*.763f,V.Z*2.27f,V.Y,0x526063,70);
    }
    public void DrawLandings(Mesh m,Camera c){
        bool Near(V p,float limit,float size){
            V d=p-c.eye;
            if(Math.Abs(d.y)>8.75f||V.Dot(d,d)>limit*limit)return false;
            float z=V.Dot(c.dir,d);
            if(z< -size)return false;
            float h=(Math.Max(z,0)+size)*c.tan;
            return Math.Abs(V.Dot(d,c.right))<=h*c.aspect+size&&Math.Abs(V.Dot(d,c.up))<=h+size;
        }
        for(int i=8;i<camps.Count;i++){
            Camp site=camps[i];
            V room=annexes[i-8];
            int wall=Math.Sign(site.at.x-room.x);
            V bench=BenchRig.Origin(room,wall);
            if(Near(bench,20,2.12f))
                m.Model(BenchRig.All[site.kind].detail,bench,V.X*wall,V.Y,V.Z,1);
            int side=HallSide(site.at,generation);
            for(int s=-1;s<=1;s+=2){
                int q=s*side;
                V origin=site.at+new V(6.2f*q,0,4.81f*s);
                if(Near(origin+V.Y*1.68f,19,2.73f))
                    m.Model(DeskKit.For(site.kind),origin,V.X*q,V.Y,V.Z*s,1);
            }
        }
        foreach(var g in guides){
            if(!g.up)continue;
            bool tall=g.destination-g.start>1;
            V basePoint=g.building.P(g.building.Stair,g.start*Pavilion.Rise,0);
            if(Near(basePoint+V.Y*(tall?3.32f:1.66f),32,tall?6.7f:3.76f))
                m.Model(tall?PassageKit.Long:PassageKit.Short,basePoint,V.X,V.Y,V.Z,1);
        }
        foreach(var b in blocks){
            V normal=V.X*b.sign;
            float x=b.Lining;
            for(int f=b.First;f<b.floors;f++){
                for(int side=-1;side<=1;side+=2){
                    if(f==0){
                        V outside=b.P(0,0,b.D*side);
                        if(Near(outside+V.Y*1.31f,24,2.34f))
                            m.Model(FrameKit.Exit,outside,V.X,V.Y,V.Z*(-side),1);
                    }
                    V basePoint=b.Entrance(f,side);
                    if(!Near(basePoint+V.Y*1.376f,24,2.57f))continue;
                    int code=b.Fitting(f);
                    m.Model(code>=1&&code<=3?FrameKit.Workshop:FrameKit.Clean,basePoint,V.Z*side,V.Y,normal,1);
                }
                V passage=b.P(x,f*Pavilion.Rise,b.Passage(f));
                if(Near(passage+V.Y*1.398f,24,2.085f))
                    m.Model(FrameKit.Bypass,passage,V.Z,V.Y,normal,1);
                V p=b.P(x,f*Pavilion.Rise,0);
                if(Near(p+V.Y*1.56f,26,2.65f))
                    m.Model(PassageKit.Hose,p,V.Z,V.Y,normal,1);
                V locker=b.P(-b.W+1.89f,f*Pavilion.Rise,-1.63f);
                if(Near(locker+V.Y*1.46f,25,2.34f))
                    m.Model(PassageKit.Cabinet,locker,V.Z,V.Y,normal,1);
            }
        }
    }
}
static class PassageKit {
    public static readonly Vertex[] Short=Flight(17,2.72f,1);
    public static readonly Vertex[] Long=Flight(33,5.28f,2);
    public static readonly Vertex[] Hose=Equipment(false),Cabinet=Equipment(true);
    const int steel=0x6a7775,edge=0xb4b9af,dark=0x19292d,signal=0xe9ad47,white=0xd8e0d4;
    static Vertex[] Trim(Mesh m){
        var result=new Vertex[m.count];
        Array.Copy(m.v,result,m.count);return result;
    }
    static Vertex[] Flight(int count,float half,int levels){
        var m=new Mesh();
        float step=2*half/count,rise=Pavilion.Rise*levels/count;
        foreach(int s in new[]{-1,1}){
            V P(float x,float h,float z)=>new V(s*x,h,z);
            for(int j=0;j<count;j++){
                float z=-half+step*(j+.5f),h=(j+1)*rise;
                // U-channel on the outside and luminous stair lights every
                // third step, with countersunk fasteners on the nosings.
                m.Box(s*1.245f,h+.044f,z,.034f,.088f,step+.003f,steel);
                m.Disc(P(1.135f,h+.003f,z+.035f),V.Y,.022f,edge,2,8);
                m.Disc(P(1.135f,h+.004f,z+.035f),V.Y,.008f,dark,2,6);
                if(j%3==0){
                    m.Box(s*1.218f,h+.056f,z,.029f,.071f,.182f,dark);
                    m.Box(s*1.201f,h+.057f,z,.008f,.029f,.131f,0xffdc91,4);
                }
                if(j%4==0){
                    m.Box(s*1.33f,h+.047f,z,.166f,.088f,.182f,dark);
                    m.Box(s*1.33f,h+.105f,z,.124f,.033f,.124f,edge);
                    m.Box(s*1.33f,h+.799f,z,.098f,.074f,.096f,signal,2);
                    m.Box(s*1.33f,h+.945f,z,.117f,.083f,.138f,steel);
                }
            }
            V beam=P(1.365f,-.186f,-half);
            m.Line(beam,beam+new V(0,Pavilion.Rise*levels,2*half),.038f,edge);
            for(int k=0;k<2;k++){
                V a=P(1.323f,.241f+k*.461f,-half);
                m.Line(a,a+new V(0,Pavilion.Rise*levels,2*half),.011f,steel);
            }
        }
        return Trim(m);
    }
    static Vertex[] Equipment(bool lockers){
        var m=new Mesh();
        V P(float x,float h,float z)=>new V(x,h,z);
        void B(float x,float h,float z,float w,float high,float d,int c,int mat=2)=>m.Box(x,h,z,w,high,d,c,mat);
        void Front(float x,float h,float z,float w,float high,int tint,int mat){
            int start=m.count;
            m.Face(P(x,h,z),V.X*(w*.5f),V.Y*(high*.5f),V.Z,tint,mat);
            for(int j=start;j<m.count;j++){
                V v=m.v[j].p;
                m.v[j].u=(v.x-x)/w+.5f;m.v[j].v=(v.y-h)/high+.5f;
            }
        }
        if(lockers){
            // Individually numbered breaker compartments and overhead conduits.
            for(int i=-1;i<=1;i++){
                B(i,.618f,.073f,.756f,.743f,.035f,dark);
                Front(i,.618f,.093f,.679f,.678f,steel,60);
                for(int s=-1;s<=1;s+=2){
                    B(i-.406f,1.041f+.676f*s,.083f,.069f,.146f,.038f,edge);
                    B(i+.386f,1.119f+.105f*s,.109f,.066f,.059f,.091f,steel);
                }
                B(i+.386f,1.119f,.159f,.042f,.248f,.042f,edge);
                for(int j=-1;j<=1;j++){
                    m.Disc(P(i+j*.237f,1.811f,.071f),V.Z,.084f,dark,2,16);
                    m.Disc(P(i+j*.237f,1.811f,.076f),V.Z,.061f,white,2,16);
                    m.Line(P(i+j*.237f,1.811f,.081f),P(i+j*.259f,1.851f,.081f),.006f,0x8a4131);
                    B(i+.187f*j,1.239f,.115f,.122f,.068f,.031f,steel);
                }
                Front(i-.192f,1.036f,.066f,.224f,.078f,white,63);
                for(int k=-1;k<=1;k+=2){
                    float x=i+.178f*k;
                    m.Line(P(x,1.975f,-.226f),P(x,2.847f,-.226f),.046f,k>0?steel:dark);
                    B(x,2.391f,-.226f,.108f,.047f,.107f,edge);
                    B(x,2.015f,-.226f,.142f,.037f,.145f,dark);
                }
            }
            B(0,2.883f,-.227f,3.19f,.129f,.371f,steel);
            B(0,2.949f,-.227f,3.223f,.024f,.407f,dark);
            B(0,2.803f,-.093f,2.819f,.024f,.082f,0xf8e4be,4);
        }else{
            // Maintain the existing fire cabinet dimensions and hose pivot.
            const int red=0x923a2e;
            for(int i=-1;i<=1;i+=2){
                B(.193f,1.249f+i*.624f,.367f,1.693f,.042f,.039f,red);
                B(.193f+i*.811f,1.249f,.368f,.041f,1.27f,.047f,red);
                B(-.568f,1.246f+i*.338f,.387f,.042f,.121f,.049f,edge);
                B(.193f+i*.396f,2.793f,.158f,.065f,.59f,.068f,steel);
            }
            m.Disc(P(.492f,1.266f,.419f),V.Z,.083f,steel,2,22);
            m.Disc(P(.492f,1.266f,.423f),V.Z,.038f,dark,2,16);
            m.Line(P(.519f,.859f,.395f),P(.928f,.844f,.398f),.029f,white,8);
            m.Line(P(.931f,.848f,.398f),P(.931f,1.084f,.396f),.039f,edge);
            B(.923f,1.106f,.399f,.088f,.085f,.083f,dark);
            B(-.343f,.954f,.392f,.269f,.156f,.039f,dark);
            Front(-.343f,.954f,.413f,.241f,.122f,white,63);
            B(.168f,2.215f,.373f,.291f,.159f,.036f,red);
            for(int i=0;i<4;i++)B(.168f,2.157f+.037f*i,.394f,.262f,.018f,.019f,0xff7941,4);
            // Twin insulated runs with straps, an inspection hatch and a shutoff.
            for(int k=0;k<2;k++){
                float x=-.878f-k*.194f;
                B(x,1.532f,.176f,.085f,3.045f,.085f,k==1?steel:red);
                for(int n=0;n<4;n++)B(x,.237f+n*.791f,.176f,.113f,.052f,.117f,edge);
            }
            B(-.881f,1.183f,.254f,.102f,.109f,.116f,steel);
            m.Disc(P(-.881f,1.183f,.324f),V.Z,.146f,red,2,18,.12f);
            for(int j=0;j<3;j++){
                float a=2.094395f*j;
                V p=P(-.881f,1.183f,.32f);
                m.Line(p,p+P(.138f*(float)Math.Cos(a),.138f*(float)Math.Sin(a),0),.011f,red);
            }
            B(-.881f,1.183f,.328f,.052f,.052f,.051f,edge);
        }
        return Trim(m);
    }
}
}
