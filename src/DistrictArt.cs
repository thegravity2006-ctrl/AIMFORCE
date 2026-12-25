using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace Forge {
// Fixed sign atlas, generated once at native font resolution for the embedded 3D scene.
static partial class DistrictArt {
    static readonly string[] departments={"南岸入口","西岸仓库","东岸泵站","坝顶控制室","物资转运","检修车间","调度中心","西岸变电站","水质实验室","上坝通道","岚川水电站","撤离平台","当心临水","设备间","数据终端","中段联桥","山地诊所","中转货场","通信站","能源中心","育种温室","地质勘探","滑索站","资源仓库"};
    static readonly string[] captions={"SOUTH GATE","WEST LOGISTICS","PUMP HOUSE","DAM CONTROL","FREIGHT DEPOT","MAINTENANCE","DISPATCH","SUBSTATION","WATER LAB","TO UPPER DECK","LANCHUAN HYDRO","EVACUATION","WATER EDGE","PLANT ROOM","DATA TERMINAL","CENTRAL LINK","CLINIC","TRANSIT YARD","RELAY SITE","SOLAR FARM","GREENHOUSE","FIELD SURVEY","SKY LINE","SUPPLY HUB"};
    static readonly string[] marks={"S","01","02","03","04","05","06","07","08","↑","LC","E","!","P","D","02","+","T","R","S","G","D","Z","B"};
    static void BenchLabels(Graphics g){
        string[] names={"分诊台","分拣线","中继台","配电台","育苗架","岩芯室","门诊叫号","当心触电"};
        string[] codes={"TRIAGE","DISPATCH","RADIO","SUPPLY","SEEDLINGS","CORE LAB","B  027","HIGH VOLTAGE"};
        int[] accent={0xcc604f,0xef9141,0x5cbabe,0xf1c150,0x83b26f,0xbc9366,0x89e8dc,0xffbe42};
        using(var cn=new Font("Microsoft YaHei UI",35,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var id=new Font("Bahnschrift",23,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var digits=new Font("Bahnschrift",47,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var black=new SolidBrush(Color.FromArgb(21,37,43)))
        using(var white=new SolidBrush(Color.FromArgb(231,236,225))){
            for(int i=0;i<8;i++){
                g.ResetTransform();g.TranslateTransform(i*256,4352);
                using(var a=new SolidBrush(Color.FromArgb(unchecked((int)0xff000000)|accent[i]))){
                    g.FillRectangle(i==6?black:i==7?a:white,0,0,256,128);
                    if(i<6){
                        g.FillRectangle(a,8,8,55,112);
                        g.DrawString((i+1).ToString("00"),id,black,20,47);
                        g.DrawString(names[i],cn,black,77,11);
                        g.FillRectangle(black,81,65,157,3);
                        g.DrawString(codes[i],id,black,78,77);
                    }else if(i==6){
                        g.FillRectangle(a,14,19,37,13);g.FillRectangle(a,26,7,13,37);
                        g.DrawString(names[i],cn,white,68,1);
                        g.FillRectangle(a,11,55,233,2);
                        g.DrawString(codes[i],digits,a,57,65);
                    }else{
                        g.FillPolygon(black,new[]{new Point(12,68),new Point(42,9),new Point(72,68)});
                        g.DrawString("!",cn,a,27,20);
                        g.DrawString(names[i],cn,black,77,14);
                        g.DrawString(codes[i],id,black,44,80);
                    }
                }
            }
            g.ResetTransform();
        }
    }
    public static Bitmap Build(){
        var atlas=new Bitmap(2048,ReadoutY+256,PixelFormat.Format32bppArgb);
        using(var g=Graphics.FromImage(atlas))
        using(var cn=new Font("Microsoft YaHei UI",53,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var en=new Font("Bahnschrift",25,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var large=new Font("Bahnschrift",84,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var icon=new Font("Microsoft YaHei UI",77,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var ink=new SolidBrush(Color.FromArgb(24,40,45)))
        using(var text=new SolidBrush(Color.FromArgb(247,241,218)))
        using(var border=new Pen(Color.FromArgb(135,158,153),2))
        using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.Clear(ink.Color);
            for(int i=0;i<24;i++){
                g.ResetTransform();g.TranslateTransform(512*(i%4),160*(i/4));
                Color color=(i==11||i==14)?Color.FromArgb(98,231,177):(i==2||i==4||i==7||i==15)?Color.FromArgb(104,198,206):Color.FromArgb(255,164,61);
                using(var label=new SolidBrush(color)){
                    g.DrawRectangle(border,7,7,497,145);
                    g.FillRectangle(label,15,15,135,130);
                    g.DrawString(marks[i],i==9?icon:large,ink,83,82,format);
                    g.DrawString(departments[i],cn,text,164,19);
                    g.DrawString(captions[i],en,label,172,99);
                    for(int j=0;j<3;j++)g.FillPolygon(label,new[]{new Point(447+14*j,127),new Point(455+14*j,127),new Point(462+14*j,109),new Point(454+14*j,109)});
                }
            }
            DrawInstruments(g);
            WorkOrders(g);
            DoorPlates(g);
            BuildingPlates(g);
            Guidance(g);
            RoomLabels(g);
            BenchLabels(g);
            BenchScreens(g);
            DrawerTags(g);
        }
        WriteBenchMasks(atlas);
        return atlas;
    }
}

// The ground map holds contact darkening, warm fixtures, cool spill and indoor coverage.
// Both levels occupy disjoint footprints. Keep the map on the CPU across device recreations.
partial class Port {
    public const int FieldSize=2880;
    public byte[] field;
    readonly List<V> rooms=new List<V>();
    void PaintArea(float x,float z,float rx,float rz,float spread,int channel,float power){
        int w=FieldSize;
        int xmin=Math.Max(0,(int)((x+360-rx-spread)*4)),xmax=Math.Min(w-1,(int)((x+360+rx+spread)*4));
        int ymin=Math.Max(0,(int)((z+520-rz-spread)*4)),ymax=Math.Min(w-1,(int)((z+520+rz+spread)*4));
        for(int j=ymin;j<=ymax;j++){
            float dz=Math.Max(0,Math.Abs((j+.5f)/4-520-z)-rz);
            for(int i=xmin;i<=xmax;i++){
                float dx=Math.Max(0,Math.Abs((i+.5f)/4-360-x)-rx);
                float factor=Math.Max(0,1-(float)Math.Sqrt(dx*dx+dz*dz)/spread);
                int a=4*(j*w+i)+channel;
                float alpha=channel==0?factor*factor:factor*factor*(3-2*factor);
                field[a]=Math.Max(field[a],(byte)(alpha*255*power));
            }
        }
    }
    void BakeField(){
        if(field==null)field=new byte[FieldSize*FieldSize*4];else Array.Clear(field,0,field.Length);
        foreach(var b in walls){
            V p=(b.low+b.high)*.5f,size=b.high-b.low;
            float level=p.z>=154?Deck:Terrain(p.x,p.z);
            if(b.low.y>level+.14f || size.y<.24f || size.z>30&&size.x>30)continue;
            float falloff=Math.Min(2.5f,.58f+size.y*.4f);
            PaintArea(p.x,p.z,size.x*.5f,size.z*.5f,falloff,0,.65f);
            PaintArea(p.x,p.z,size.x*.5f,size.z*.5f,.52f,0,1);
        }
        for(int i=0;i<annexes.Count;i++){
            V p=annexes[i];int kind=camps[i+8].kind;float s=Math.Sign(camps[i+8].at.x-p.x);
            V hall=camps[i+8].at;
            int pattern=HallSide(hall,generation);
            for(int t=-1;t<=1;t+=2)
                PaintArea(hall.x+t*pattern*6.2f,hall.z+t*4.22f,1.48f,.52f,2.475f,kind==0||kind==2?2:1,.938f);
            PaintArea(p.x,p.z,3.812f,4.824f,.65f,3,.975f);
            PaintArea(p.x+s*5,p.z,.21f,1.05f,2.17f,1,.62f);
            bool cool=kind==0||kind==2;
            PaintArea(p.x-1.73f*s,p.z-4.027f,.823f,.231f,2.61f,1,cool?.624f:.906f);
            PaintArea(p.x-1.73f*s,p.z-3.964f,1.138f,.168f,1.558f,2,cool?.838f:kind==4?.519f:.371f);
            PaintArea(p.x-1.68f*s,p.z+3.967f,.681f,.22f,2.12f,1,.658f);
            for(int j=-1;j<=1;j+=2)PaintArea(p.x,p.z+j*2.18f,1.18f,.164f,3.44f,kind==0||kind==2?2:1,.58f);
        }
        foreach(var room in suites){
            V p=room.center;
            PaintArea(p.x,p.z,2.79f,2.879f,.56f,3,.997f);
            PaintArea(p.x,p.z-3.848f,1.817f,.46f,2.4f,2,.418f);
            for(int a=-1;a<=1;a+=2)PaintArea(p.x+a*1.47f,p.z,.125f,1.72f,2.54f,room.key==1?1:2,.74f);
        }
        foreach(var lamp in roadLamps)PaintArea(lamp.x,lamp.z,.93f,.78f,5.24f,1,.43f);
        foreach(V p in rooms){
            PaintArea(p.x,p.z,8.55f,6.5f,.72f,3,1);
            PaintArea(p.x,p.z,0,0,3.7f,2,.56f);
            foreach(int s in new[]{-1,1}){
                for(int j=-1;j<=1;j++)PaintArea(p.x+s*4.5f,p.z+j*4,1.2f,0,3.62f,1,.96f);
                PaintArea(p.x+s*5.05f,p.z+s*6.1f,1.3f,0,2.9f,2,.83f);
                PaintArea(p.x,p.z+s*7.25f,1,0,3.65f,1,.95f);
                PaintArea(p.x+s*9,p.z,0,1.36f,3.25f,2,.82f);
            }
        }
        for(int i=0;i<8;i++){
            V c=rooms[i];int s=GallerySide(i+1);
            foreach(int face in new[]{-1,1})for(int side=-1;side<=1;side+=2)
                PaintArea(c.x+side*1.52f,c.z+face*9.17f,.33f,.11f,3.57f,1,.88f);
            PaintArea(c.x-8.55f*s,c.z,.12f,1.82f,2.63f,2,.86f);
            PaintArea(c.x-7.64f*s,c.z+3.31f*s,.76f,1.15f,2.15f,i==0||i==3||i==4?1:2,.98f);
            PaintArea(c.x+7.51f*s,c.z,.82f,3.91f,1.54f,2,.77f);
            PaintArea(c.x+3.42f*s,c.z-3.81f*s,1.63f,.63f,1.74f,1,.89f);
        }
        foreach(int s in new[]{-1,1}){
            PaintArea(s*5.62f,10,0,0,2.2f,1,.78f);
            foreach(int z in new[]{22,44,62,90,116,140})PaintArea(s*16.4f,z,.65f,0,3.9f,1,.54f);
        }
        foreach(var route in routes){
            V right=V.Cross(V.Y,route.b-route.a).Unit;
            foreach(V end in new[]{route.a,route.b}){
                V sign=end+right*2.78f;
                PaintArea(sign.x,sign.z,.25f,.25f,3.72f,2,.825f);
                PaintArea(end.x,end.z,1.41f,1.41f,2.59f,1,.33f);
            }
        }
        PaintArea(18,178,0,0,4.2f,2,.91f);
    }
    void Sign(int code,V center,V normal,float width,float height){
        V u=V.Cross(normal,V.Y)*(.5f*width),v=V.Y*(.5f*height);
        int j=map.count;
        map.Face(center,u,v,normal,0xffffff,16);
        float x=(code%4)*.25f,y=(code/4)*160/2048f;
        for(int k=j;k<map.count;k++){
            V delta=map.v[k].p-center;
            map.v[k].u=x+(V.Dot(delta,u)>0?.249f:.001f);
            map.v[k].v=y+(delta.y<0?159:1)/2048f;
        }
    }
}
}
