using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Forge {
static partial class DistrictArt {
    // The original cells retain their pixel addresses. A 256px extension
    // holds number tiles, use labels and two mirrored wayfinding arrows.
    static void RoomLabels(Graphics g){
        var state=g.Save();
        string[] cn={"护理室","分拣间","机房","维修间","育苗室","档案室"};
        string[] en={"NURSING","SORTING","SERVER","WORKSHOP","NURSERY","ARCHIVE"};
        using(var large=new Font("Bahnschrift",59,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var title=new Font("Microsoft YaHei UI",46,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var small=new Font("Bahnschrift",23,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var band=new SolidBrush(Color.FromArgb(205,225,220)))
        using(var paper=new SolidBrush(Color.FromArgb(248,248,232)))
        using(var ink=new SolidBrush(Color.FromArgb(22,38,43)))
        using(var rule=new Pen(Color.FromArgb(120,158,157),3))
        using(var arrow=new Pen(Color.FromArgb(243,193,90),13))
        using(var centre=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
            void Tile(int x,int y,int size){
                g.ResetClip();g.ResetTransform();g.TranslateTransform(x,4096+y);
                g.SetClip(new Rectangle(0,0,size,128));
                g.FillRectangle(ink,0,0,size,128);
            }
            for(int i=0;i<8;i++){
                Tile(i*128,0,128);
                g.FillRectangle(band,3,3,122,122);
                g.DrawString((101+i/2*100+i%2).ToString(),large,ink,64,54,centre);
                g.DrawString("ROOM",small,ink,64,98,centre);
            }
            for(int i=0;i<6;i++){
                Tile((i+4)%8*256,(i+4)/8*128,256);
                using(var tint=new SolidBrush(Color.FromArgb(unchecked((int)0xff000000)|accents[i]))){
                    g.FillRectangle(tint,9,9,9,110);
                    g.DrawString(cn[i],title,paper,135,44,centre);
                    g.DrawString(en[i],small,band,135,95,centre);
                    g.FillRectangle(tint,218,94,22,6);
                }
            }
            for(int i=0;i<2;i++){
                Tile(512+i*512,128,512);
                int direction=i*2-1,head=256+direction*205;
                g.DrawRectangle(rule,6,6,500,116);
                g.DrawLine(arrow,head,64,head-direction*100,64);
                g.DrawLines(arrow,new[]{new Point(head-direction*38,26),new Point(head,64),new Point(head-direction*38,102)});
                g.DrawString("主走廊",title,paper,256-direction*50,42,centre);
                g.DrawString("MAIN CORRIDOR",small,band,256-direction*50,94,centre);
            }
            Tile(1536,128,512);
            g.FillRectangle(Brushes.Goldenrod,4,4,504,120);
            g.FillPolygon(ink,new[]{new Point(73,9),new Point(15,114),new Point(131,114)});
            g.FillPolygon(Brushes.Goldenrod,new[]{new Point(79,33),new Point(55,81),new Point(74,75),new Point(68,100),new Point(96,57),new Point(74,63)});
            g.DrawString("当心触电",title,ink,312,48,centre);
            g.DrawString("ELECTRICAL HAZARD",small,ink,312,95,centre);
        }
        g.Restore(state);
    }
}
sealed partial class Pavilion {
    public float Lining=>Upper?-2.51f:-1.68f;
    public float Divider=>Upper?4.5f:5.32f;
    public float RoomZ=>(D+Divider)*.5f;
    public V Entrance(int level,int side)=>P(Lining,level*Rise,RoomZ*side);
    public V RoomPlate(int level,int side)=>Entrance(level,side)+new V(.134f*sign,1.659f,-side*1.689f);
    // Clinic and greenhouse sun shades extend 415 mm inside the wall.
    public V ExitPlate(int side)=>P(0,2.805f,side*(D-(theme==0||theme==4?.46f:.312f)));
    public V ReturnPlate(int level,int side)=>P(Bypass,level*Rise+1.748f,side*(Divider-.138f));
    public int FinishCode=>theme==0||theme==4?75:theme==2||theme==3?76:77;
    public static int NumberTile(int level,int side)=>2*level+(side>0?1:0);
}
partial class Port {
    // The long faces share a local height so skirting and protection rails
    // continue around corners. Only the approach side receives plaque AO.
    void Partition(Pavilion b,int level,bool strip=false,bool doorWall=false){
        for(int i=map.count-36;i<map.count;i++){
            ref Vertex v=ref map.v[i];
            if(Math.Abs(v.n.y)>.5f)continue;
            V local=v.p-b.at;
            bool xFace=Math.Abs(v.n.x)>.5f;
            v.mat=strip?81:b.FinishCode;
            v.u=xFace?local.z:local.x*b.sign;
            v.v=local.y-level*Pavilion.Rise;
            if(!strip&&!xFace&&Math.Abs(local.z)-b.Divider<0&&Math.Abs(Math.Abs(local.z)-b.Divider+.095f)<.003f&&v.n.z*local.z<0){
                v.mat+=9;
                v.u-=b.Bypass;
            }
            if(!strip&&xFace&&Math.Abs(local.x*b.sign-b.Lining-.093f)<.003f&&v.n.x*b.sign>.9f&&!doorWall)
                v.mat+=12;
            if(!doorWall||strip||!xFace||v.n.x*b.sign<.9f)continue;
            if(Math.Abs(local.x*b.sign-b.Lining-.0915f)>.004f||Math.Abs(local.z)<b.Divider-.01f)continue;
            v.mat+=3;
            v.u=Math.Abs(local.z)-(b.RoomZ-1.689f);
        }
    }
    void RoomThreshold(Pavilion b,int level,int side){
        int n=b.Fitting(level);
        V normal=V.X*b.sign,across=V.Cross(normal,V.Y);
        V tag=b.RoomPlate(level,side);
        Wall(tag.x,tag.y,tag.z,.086f,.334f,.936f,0x233239,2);
        V face=tag+normal*.046f;
        Plate(face-across*.302f,normal,.302f,.302f,Pavilion.NumberTile(level,side)*128,4096,128,128);
        Plate(face+across*.151f,normal,.604f,.302f,(n+4)%8*256,4096+(n+4)/8*128,256,128);
        V route=b.ReturnPlate(level,side);
        Wall(route.x,route.y,route.z,1.464f,.392f,.086f,0x243139,2);
        int arrow=b.sign*side>0?1:0;
        Plate(route-V.Z*(side*.046f),V.Z*(-side),1.426f,.3565f,512+arrow*512,4224,512,128);
        V lamp=route+V.Y*.319f-V.Z*(side*.061f);
        map.Box(lamp.x,lamp.y,lamp.z,1.328f,.062f,.209f,0x192e33,2);
        InteriorFace(lamp-V.Y*.034f,V.X*.592f,V.Z*.062f,V.Y*-1,
            b.theme==0||b.theme==2||b.theme==4?0xc6f2fb:0xffde9e,57);
        if(level==0)InteriorFace(b.P(0,.041f,b.D*side),V.X*1.438f,V.Z*.168f,V.Y,0x718384,82);
        V tread=b.Entrance(level,side)+V.Y*.041f;
        InteriorFace(tread,V.Z*.999f,normal*.156f,V.Y,0x788787,82);
    }
    void CabinetPlate(Pavilion b,int level){
        V tag=b.P(-b.W+2.018f,level*Pavilion.Rise+1.549f,-1.63f);
        map.Box(tag.x,tag.y,tag.z,.022f,.167f,.633f,0x202d34,2);
        Plate(tag+V.X*(b.sign*.014f),V.X*b.sign,.603f,.15f,1536,4224,512,128);
    }
}

static class FrameKit {
    internal static readonly Vertex[] Clean=Build(false),Workshop=Build(true);
    internal static readonly Vertex[] Exit=Transit(true),Bypass=Transit(false);
    static Vertex[] Transit(bool outside){
        var m=new Mesh();
        const int dark=0x253336,hinge=0x859994,alloy=0xa4b7b0;
        float half=outside?1.58f:.916f;
        float edge=outside?.145f:.172f;
        float upper=outside?2.558f:2.407f;
        void Box(float x,float y,float z,float w,float h,float d,int color,int mat=2)=>m.Box(x,y,z,w,h,d,color,mat);
        for(int side=-1;side<=1;side+=2){
            float x=side*half;
            float nose=outside?.226f:.137f;
            // Wraparound steel on the adjacent post. Its narrow side faces
            // the corridor, without a projecting edge in the opening.
            Box(x,1.201f,nose,edge,2.359f,.034f,hinge);
            Box(x,1.205f,nose+.022f,edge-.027f,2.329f,.026f,dark);
            Box(x,.513f,nose+.038f,edge,.944f,.029f,hinge);
            Box(x,1.581f,nose+.047f,.038f,.911f,.012f,alloy);
            int start=m.count;
            m.Face(new V(x,.504f,nose+.055f),V.X*(edge*.439f),V.Y*.413f,V.Z,0xe5aa49,83);
            for(int i=start;i<m.count;i++){
                m.v[i].u=.5f+(m.v[i].p.x-x)*side/(edge*.878f);
                m.v[i].v=(m.v[i].p.y-.091f)/.826f;
            }
            for(int j=0;j<3;j++){
                float h=1.054f+j*.504f;
                Box(x,h,nose+.047f,edge,.104f,.026f,hinge);
                for(int q=-1;q<=1;q+=2)
                    m.Disc(new V(x+q*(edge*.289f),h,nose+.063f),V.Z,.012f,dark,2,7);
            }
            Box(x,upper-.175f,nose+.032f,edge+.022f,.217f,.064f,dark);
            for(int j=0;j<3;j++)
                Box(x,upper-.234f+j*.053f,nose+.069f,edge-.028f,.026f,.014f,outside?0xd99f48:0xb2c6b9);
            if(!outside){
                Box(x,1.49f,-.142f,.121f,1.193f,.026f,dark);
                Box(x,1.491f,-.164f,.067f,.921f,.024f,hinge);
            }
        }
        if(outside){
            Box(0,upper+.073f,.182f,3.312f,.138f,.122f,dark);
            Box(0,upper+.072f,.249f,3.068f,.056f,.013f,hinge);
            for(int j=-1;j<=1;j+=2){
                Box(j*.961f,upper+.072f,.267f,.221f,.121f,.057f,dark);
                Box(j*.961f,upper+.072f,.299f,.129f,.029f,.017f,0xe5d397,4);
            }
        }else{
            for(int i=-1;i<=1;i+=2){
                Box(0,2.698f,i*.124f,1.547f,.268f,.048f,dark);
                for(int j=0;j<5;j++)
                    Box(0,2.611f+j*.042f,i*.158f,1.424f,.011f,.029f,hinge);
                for(int j=-1;j<=1;j++)
                    Box(j*.466f,2.703f,i*.178f,.027f,.238f,.019f,alloy);
            }
        }
        Array.Resize(ref m.v,m.count);
        return m.v;
    }
    static Vertex[] Build(bool industrial){
        // Local X points out towards the window, local Z towards the main aisle.
        var m=new Mesh();
        const int steel=0x829397,chrome=0xb7bfbb,rubber=0x1b252a;
        int paint=industrial?0xe8aa47:0x64b6b3;
        void B(float x,float y,float z,float w,float h,float d,int colour,int mat=2)=>m.Box(x,y,z,w,h,d,colour,mat);
        for(int s=-1;s<=1;s+=2){
            float x=s*1.091f;
            B(x,.379f,.139f,.119f,.706f,.017f,rubber);
            B(x,1.595f,.137f,.062f,1.61f,.015f,steel);
            B(x,.414f,.148f,.101f,.555f,.011f,steel);
            for(int k=0;k<3;k++){
                B(x,.253f+.145f*k,.157f,.097f,.034f,.009f,industrial?paint:chrome);
                B(x,.228f+.145f*k,.157f,.097f,.014f,.01f,rubber);
            }
            for(int k=0;k<3;k++){
                float h=.841f+.713f*k;
                B(x,h,.151f,.093f,.126f,.019f,rubber);
                B(x,h,.167f,.068f,.101f,.014f,chrome);
                for(int a=-1;a<=1;a+=2)
                    m.Disc(new V(x,h+a*.034f,.178f),V.Z,.009f,rubber,2,6);
            }
            B(x,2.274f,.143f,.092f,.192f,.018f,paint);
            B(x,2.279f,.155f,.056f,.071f,.015f,steel);
            B(x,2.274f,.171f,.023f,.052f,.016f,rubber);
            B(x,1.384f,-.14f,.085f,2.003f,.021f,steel);
        }
        // Brushed aluminium header with a recessed light and fixing screws.
        B(0,2.462f,.122f,2.256f,.075f,.093f,rubber);
        B(0,2.463f,.173f,2.189f,.039f,.013f,steel);
        for(int j=-1;j<=1;j++){
            B(j*.92f,2.463f,.182f,.047f,.019f,.013f,rubber);
            B(j*.477f,2.589f,.17f,.027f,.089f,.012f,steel);
        }
        B(-1.692f,1.859f,.138f,.933f,.044f,.105f,rubber);
        B(-1.692f,1.834f,.163f,.808f,.012f,.041f,industrial?0xffdf9c:0xc1f4e8,4);
        // A service switch, channel and fasteners beside the outer jamb.
        B(1.348f,1.519f,.105f,.065f,1.93f,.031f,steel);
        B(1.348f,1.298f,.131f,.238f,.316f,.06f,rubber);
        B(1.348f,1.298f,.166f,.203f,.284f,.015f,chrome);
        B(1.348f,1.333f,.182f,.145f,.127f,.021f,rubber);
        B(1.348f,1.335f,.203f,.104f,.096f,.029f,paint);
        for(int j=-1;j<=1;j++)
            B(1.348f+j*.042f,1.214f,.184f,.069f,.021f,.009f,rubber);
        if(industrial){
            B(1.348f,2.192f,.137f,.269f,.188f,.069f,rubber);
            for(int j=-1;j<=1;j++)
                B(1.348f,2.191f+j*.047f,.179f,.196f,.018f,.014f,paint);
        }
        Array.Resize(ref m.v,m.count);
        return m.v;
    }
}
}
