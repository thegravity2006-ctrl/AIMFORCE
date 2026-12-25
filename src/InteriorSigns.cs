using System;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace Forge {
static partial class DistrictArt {
    // One 512 x 160 door strip per level and one illustrated 512 x 320 wall panel
    // per department. The upper half of the texture retains its original UV space.
    static readonly string[] levels={
        "急诊接待","影像检查","临床检验","留观病房",
        "分拣入口","货运调度","集装暂存","出库复核",
        "备件接收","机房配电","链路分析","通信值班",
        "检修接待","运行监测","变流设备","电力控制",
        "样本收集","生长监测","苗圃试验","种质保存",
        "勘探物资","测绘档案","岩芯分析","地层观测"
    };
    static readonly string[] english={
        "TRIAGE","IMAGING","LABORATORY","OBSERVATION",
        "SORTING","DISPATCH","CARGO HOLD","INSPECTION",
        "INTAKE","POWER SYSTEMS","LINK ANALYSIS","RELAY CONTROL",
        "REPAIR BAY","MONITORING","CONVERTERS","GRID CONTROL",
        "SAMPLE INTAKE","MONITORING","CULTIVATION","SEED BANK",
        "EXPEDITION","CHART ARCHIVE","CORE SAMPLES","GEOLOGY"
    };
    static readonly int[] accents={0xcb5d50,0xe89b3e,0x409cc2,0xe0b23b,0x60986d,0x997851};
    static void BuildingPlates(Graphics g){
        var state=g.Save();
        using(var title=new Font("Microsoft YaHei UI",49,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var small=new Font("Microsoft YaHei UI",23,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var face=new Font("Bahnschrift",86,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var caption=new Font("Bahnschrift",23,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var ink=new SolidBrush(Color.FromArgb(19,39,45)))
        using(var paper=new SolidBrush(Color.FromArgb(229,230,208)))
        using(var metal=new SolidBrush(Color.FromArgb(64,83,81))){
            for(int kind=0;kind<6;kind++){
                using(var color=new SolidBrush(Color.FromArgb(unchecked((int)0xff000000)|accents[kind])))
                using(var line=new Pen(color,5))
                using(var thin=new Pen(metal,2))
                using(var white=new Pen(paper,3)){
                    for(int f=0;f<4;f++){
                        int i=kind*4+f;
                        g.ResetTransform();g.TranslateTransform(512*f,2048+kind*160);
                        g.FillRectangle(ink,0,0,512,160);
                        g.FillRectangle(color,6,6,137,148);
                        g.DrawString((f+1)+"F",face,Brushes.White,12,21);
                        g.DrawString(levels[i],title,paper,154,11);
                        g.DrawString(english[i],caption,color,164,96);
                        g.FillRectangle(metal,165,134,322,4);
                        for(int j=0;j<=f;j++)g.FillRectangle(color,165+j*81,134,78,4);
                    }
                    for(int alt=0;alt<2;alt++){
                        int id=kind+alt*6;
                        g.ResetTransform();g.TranslateTransform(512*(id%4),3008+(id/4)*320);
                        g.SetClip(new Rectangle(0,0,512,320));
                        g.FillRectangle(ink,0,0,512,320);
                        for(int i=0;i<16;i++)g.DrawLine(thin,i*32,74,i*32,274);
                        for(int j=0;j<7;j++)g.DrawLine(thin,0,80+j*32,512,80+j*32);
                        g.FillRectangle(color,0,0,512,64);
                        g.DrawString(departments[16+kind],small,Brushes.White,16,13);
                        g.DrawString(captions[16+kind],caption,ink,245,17);
                        g.DrawString(alt==0?"LC    /    FIELD SERIES    01":"LC    /    FIELD SERIES    02",caption,paper,16,279);
                        if(kind==0){
                            for(int j=0;j<2;j++){
                                int t=154+83*j;
                                for(int i=0;i<3;i++){
                                    int x=i*154+24;
                                    g.DrawLines(j==0?line:white,new[]{new Point(x,t),new Point(x+30,t),new Point(x+45,t-12),new Point(x+62,t+4),new Point(x+78,t-62+14*alt),new Point(x+90,t+23),new Point(x+104,t),new Point(x+154,t)});
                                }
                            }
                        }else if(kind==1){
                            for(int j=0;j<3;j++)for(int i=0;i<5;i++){
                                int x=32+91*i,y=84+61*j;
                                g.DrawRectangle(white,x,y,77,46);
                                for(int t=0;t<6;t++)g.FillRectangle((i+j+alt)%3==0?color:metal,x+7+t*11,y+6,6,34);
                            }
                        }else if(kind==2){
                            for(int i=0;i<56;i++){
                                int h=13+(int)(Math.Pow(Math.Abs(Math.Sin(i*.156+alt*.74)),5)*(62+Math.Abs(Math.Sin(i*3.78))*81));
                                g.FillRectangle(i%4==0?paper:color,32+i*8,252-h,6,h);
                            }
                            g.DrawLine(white,28,255,486,255);
                        }else if(kind==3){
                            for(int i=0;i<5;i++){
                                int x=43+94*i;
                                g.DrawLine(white,x,107,x,229);
                                g.DrawRectangle(line,x-17,142,34,52);
                                g.FillEllipse((i+alt)%3==0?color:paper,x-9,220,18,18);
                            }
                            g.DrawLine(line,25,106,468,106);g.DrawLine(line,25,231,468,231);
                        }else if(kind==4){
                            for(int i=0;i<4;i++){
                                int tx=72+i*123,ty=251;
                                g.DrawLine(white,tx,ty,tx,ty-25-i*39);
                                for(int j=0;j<=i;j++){
                                    int k=ty-36-j*37;
                                    g.FillEllipse((i+j+alt)%2==0?color:paper,tx-36,k-13,36,19);
                                    g.FillEllipse(color,tx,k-20,33,21);
                                }
                            }
                        }else{
                            for(int j=0;j<9;j++){
                                var path=new PointF[51];
                                for(int i=0;i<=50;i++)path[i]=new PointF(8+10*i,(float)(115+15*j+18*Math.Sin(i*.19+j*.15)+14*Math.Sin(i*.31+alt)));
                                g.DrawLines(j%3==0?line:white,path);
                            }
                        }
                        g.ResetClip();
                    }
                }
            }
        }
        g.Restore(state);
    }
}
partial class Port {
    void Plate(V center,V normal,float width,float height,int left,int top,int w,int h){
        V u=V.Cross(normal,V.Y)*(width*.5f);
        int start=map.count;
        map.Face(center,u,V.Y*(height*.5f),normal,0xffffff,16);
        for(int j=start;j<map.count;j++){
            V delta=map.v[j].p-center;
            map.v[j].u=(left+(V.Dot(delta,u)>0?w-2:2))/2048f;
            map.v[j].v=(top+(delta.y<0?h-2:2))/2048f;
        }
    }
    void LevelName(Pavilion b,int level,V center,V normal,float w){
        Plate(center,normal,w,w*.3125f,level*512,2048+b.theme*160,512,160);
    }
    void DepartmentPanel(int n,bool alt,V center,V normal,float w){
        int id=n+(alt?6:0);
        Plate(center,normal,w,w*.625f,id%4*512,3008+id/4*320,512,320);
    }
}
}
