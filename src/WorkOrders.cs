using System;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace Forge {
static partial class DistrictArt {
    // The last six 512 x 256 plots of the existing instrument atlas.
    static void WorkOrders(Graphics g){
        string[] titles={"门诊观察","货位分拣","中继网络","储能监测","幼苗培育","地层测绘"};
        string[] tags={"OBSERVATION","SORTING","RADIO LINK","STORAGE","NURSERY","FIELD NOTES"};
        string[] stats={"A  06","B  12","C  03","D  08","E  17","F  22"};
        int[] colors={0xff7966,0xffb750,0x75d9e9,0xffd063,0x93dd85,0xc3b89c};
        using(var title=new Font("Microsoft YaHei UI",35,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var data=new Font("Bahnschrift",23,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var paper=new SolidBrush(Color.FromArgb(234,232,210)))
        using(var bg=new SolidBrush(Color.FromArgb(19,38,43)))
        using(var grid=new Pen(Color.FromArgb(56,79,80),1.5f)){
            for(int k=0;k<6;k++){
                var old=g.Save();g.ResetTransform();
                g.TranslateTransform((k+10)%4*512,960+(k+10)/4*256);
                g.SetClip(new Rectangle(0,0,512,256));
                Color c=Color.FromArgb(unchecked((int)0xff000000)|colors[k]);
                using(var line=new Pen(c,4))
                using(var marker=new SolidBrush(c)){
                    g.FillRectangle(bg,0,0,512,256);
                    g.FillRectangle(marker,0,0,9,256);
                    g.DrawString(titles[k],title,paper,21,10);
                    g.DrawString(tags[k],data,marker,26,60);
                    g.DrawString(stats[k],data,paper,420,25);
                    g.DrawLine(line,394,22,394,78);
                    for(int j=0;j<=16;j++)g.DrawLine(grid,30+j*28,103,30+j*28,229);
                    for(int j=0;j<=4;j++)g.DrawLine(grid,30,103+31*j,478,103+31*j);
                    if(k==0){
                        for(int j=0;j<4;j++){
                            int a=30+j*112;
                            g.DrawLines(line,new Point[]{new Point(a,179),new Point(a+24,179),new Point(a+32,161),new Point(a+41,182),new Point(a+52,118),new Point(a+62,212),new Point(a+70,170),new Point(a+81,168),new Point(a+88,179),new Point(a+112,179)});
                        }
                    }else if(k==1){
                        for(int j=0;j<8;j++)for(int b=0;b<4;b++){
                            if((j*7+b*13)%9<3)continue;
                            g.FillRectangle(b==2&&j<3?paper:marker,36+56*j,109+b*31,45,19);
                        }
                    }else if(k==2){
                        Point[] path={new Point(60,196),new Point(155,137),new Point(262,185),new Point(339,129),new Point(436,164)};
                        g.DrawLines(line,path);g.DrawLine(line,path[1],path[3]);g.DrawLine(line,path[2],path[4]);
                        foreach(var p in path){g.FillEllipse(bg,p.X-13,p.Y-13,26,26);g.DrawEllipse(line,p.X-13,p.Y-13,26,26);}
                    }else if(k==3){
                        for(int j=0;j<16;j++){
                            int h=(int)(69-31*Math.Cos(j*.479)+18*Math.Cos(j*1.21));
                            g.FillRectangle(j==9?paper:marker,35+j*28,227-h,18,h);
                        }
                    }else if(k==4){
                        for(int j=0;j<5;j++){
                            int a=74+j*89,top=181-13*j;
                            g.DrawLine(line,a,219,a,top);
                            g.FillPie(marker,a-34,top-21,68,50,180,89);
                            g.FillPie(paper,a,top-25,32,50,270,91);
                        }
                    }else{
                        for(int j=0;j<6;j++){
                            PointF[] ridge=new PointF[51];
                            for(int t=0;t<=50;t++)ridge[t]=new PointF(33+8.8f*t,139+j*13+(float)(Math.Sin(t*.281+j*.11)*19+Math.Cos(t*.45)*8));
                            g.DrawLines(line,ridge);
                        }
                    }
                }
                g.Restore(old);
            }
        }
    }
}
}
