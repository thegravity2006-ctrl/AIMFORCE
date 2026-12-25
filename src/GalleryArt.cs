using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Forge {
static partial class DistrictArt {
    // Four columns, three extra rows below the existing 24 wayfinding plates.
    static void DrawInstruments(Graphics g){
        string[] labels={"货位总览","供水压力","水库水位","转运进度","检修工单","调度网络","供电负载","水质检测"};
        string[] tags={"BAY STATUS","LINE PRESSURE","RESERVOIR","OUTBOUND","WORK ORDERS","GRID LINK","POWER LOAD","WATER CHECK"};
        string[] readings={"36 / 48","2.76","184.6","84 %","08 / 12","12 / 14","63 %","7.42"};
        string[] units={"库位","MPa","米","已完成","已完成","节点在线","负载率","pH"};
        int[] colors={0xffad50,0x46d9d7,0x55cafd,0xeaaf54,0xf09861,0x66d9b4,0x8ce19c,0x69d6e7};
        using(var title=new Font("Microsoft YaHei UI",28,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var text=new Font("Microsoft YaHei UI",18,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var number=new Font("Bahnschrift",55,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var data=new Font("Bahnschrift",18,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var light=new SolidBrush(Color.FromArgb(220,241,234)))
        using(var dark=new SolidBrush(Color.FromArgb(14,29,35)))
        using(var grid=new Pen(Color.FromArgb(43,71,78),1.5f))
        using(var small=new SolidBrush(Color.FromArgb(158,187,188))){
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            for(int i=0;i<10;i++){
                g.ResetTransform();
                g.TranslateTransform(i%4*512,960+i/4*256);
                Color colour=Color.FromArgb(unchecked((int)0xff000000)|(i>=8?0xffb24c:colors[i]));
                using(var accent=new SolidBrush(colour))
                using(var pen=new Pen(colour,3.5f)){
                    g.FillRectangle(dark,0,0,512,256);
                    g.DrawRectangle(grid,6,6,499,243);
                    if(i>=8){
                        using(var caption=new Font("Microsoft YaHei UI",51,FontStyle.Bold,GraphicsUnit.Pixel)){
                            g.DrawString("夹层物资",caption,light,192,53);
                            g.DrawString("UPPER LEVEL    /    02",data,accent,207,149);
                        }
                        g.FillRectangle(accent,17,19,156,218);
                        int X(int k)=>i==8?189-k:k;
                        for(int k=0;k<4;k++)
                            g.FillRectangle(dark,Math.Min(X(42+26*k),X(67+26*k)),178-19*k,23,25+19*k);
                        using(var arrow=new Pen(dark.Color,12)){
                            g.DrawLine(arrow,X(50),138,X(133),57);
                            g.DrawLine(arrow,X(93),57,X(133),57);
                            g.DrawLine(arrow,X(133),51,X(133),99);
                        }
                        continue;
                    }
                    g.FillRectangle(accent,17,19,63,53);
                    g.DrawString((i+1).ToString("00"),data,dark,35,34);
                    g.DrawString(labels[i],title,light,91,12);
                    g.DrawString(tags[i],data,accent,96,49);
                    g.DrawString("LANCHUAN  /  HYDRO",data,small,309,23);
                    for(int j=0;j<7;j++)g.FillRectangle(j<5?accent:small,392+14*j,56,9,9);
                    g.DrawLine(grid,18,85,494,85);
                    g.DrawString(readings[i],number,light,16,107);
                    g.DrawString(units[i],text,accent,23,176);
                    for(int j=0;j<12;j++)g.FillRectangle(j<8+i%4?accent:small,22+13*j,213,8,7);
                    int left=206;
                    for(int j=0;j<=10;j++)g.DrawLine(grid,left+j*28,106,left+j*28,224);
                    for(int j=0;j<=4;j++)g.DrawLine(grid,left,106+j*29,left+280,106+j*29);
                    if(i==0||i==3||i==4){
                        for(int j=0;j<24;j++){
                            int a=left+4+(j%8)*35,b=111+(j/8)*39;
                            if(((j*13+2*i)%23)<(i==4?15:18))g.FillRectangle(accent,a,b,28,29);
                            else g.DrawRectangle(grid,a,b,28,29);
                        }
                    }else if(i==5){
                        PointF prev=new PointF(left+15,174);
                        for(int j=0;j<8;j++){
                            var node=new PointF(left+22+j*34,119+(j*41)%93);
                            g.DrawLine(pen,prev,node);
                            g.FillEllipse(light,node.X-6,node.Y-6,12,12);
                            prev=node;
                        }
                    }else if(i==6){
                        for(int j=0;j<17;j++){
                            int h=18+(j*7+31)%43+j*3;
                            g.FillRectangle(accent,left+7+16*j,224-h,11,h);
                        }
                    }else{
                        PointF prev=new PointF(left,163);
                        for(int j=1;j<57;j++){
                            var point=new PointF(left+5*j,(float)(169+22*Math.Sin(.16*j+.58*i)+13*Math.Sin(.41*j+2.2*i)+5*Math.Cos(.81*j)));
                            g.DrawLine(pen,prev,point);prev=point;
                        }
                    }
                }
            }
        }
        g.ResetTransform();
    }
}

partial class Port {
    void HouseGraphic(V centre,V normal,float width,float height,int index,bool monitor,int tableSide=1){
        V vertical=Math.Abs(normal.y)>.95f?V.X*tableSide:V.Y;
        V horizontal=V.Cross(normal,vertical)*(.5f*width);
        int first=map.count;
        map.Face(centre,horizontal,vertical*(.5f*height),normal,0xffffff,monitor?24:16);
        for(int i=first;i<map.count;i++){
            V delta=map.v[i].p-centre;
            map.v[i].u=((index%4)*512+(V.Dot(horizontal,delta)>0?511:1))/2048f;
            map.v[i].v=(960+index/4*256+(V.Dot(vertical,delta)>0?1:255))/2048f;
        }
    }
}
}
