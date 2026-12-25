using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
namespace Forge {
static class ValleyPlants {
    // Four equal tiles. Colour is stored unassociated with alpha in the mip chain.
    public static Bitmap Atlas(){
        var img=new Bitmap(1024,1024,PixelFormat.Format32bppArgb);
        using(var pine=Canopy.Build())
        using(var g=Graphics.FromImage(img)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.DrawImageUnscaled(pine,0,0);
            var rnd=new Random(3814);
            float R()=>(float)rnd.NextDouble();
            float S(float a)=>(float)Math.Sin(a);
            float C(float a)=>(float)Math.Cos(a);
            void Tile(int x,int y){
                g.ResetTransform();g.ResetClip();
                g.TranslateTransform(x,y);
                g.SetClip(new Rectangle(5,5,502,502));
            }
            void Stroke(PointF a,PointF b,float width,Color color){
                using(var pen=new Pen(color,width))g.DrawLine(pen,a,b);
            }
            void Leaf(PointF centre,float angle,float r,int grey){
                PointF P(float u,float v)=>new PointF(centre.X+r*(C(angle)*u+S(angle)*v),centre.Y+r*(S(angle)*u-C(angle)*v));
                using(var brush=new SolidBrush(Color.FromArgb(grey,grey+6,grey-12))){
                    g.FillPolygon(brush,new[]{P(-.83f,0),P(-.38f,.48f),P(.21f,.38f),P(1,0),P(.21f,-.43f),P(-.48f,-.45f)});
                }
                Stroke(P(-.67f,0),P(.43f,0),1.1f,Color.FromArgb(147,228,237,185));
            }
            Tile(512,0);
            // Forked deciduous branch. Leaf sizes and brightness vary from core to tip.
            var bark=Color.FromArgb(92,75,53);
            for(int j=-5;j<=5;j++){
                float a=j*.19f;
                float length=(406+65*R())*(1-.27f*Math.Abs(a));
                PointF Limb(float t)=>new PointF(253+length*S(a)*t*.89f+S(t*4)*12,498-length*C(a)*t);
                Stroke(Limb(0),Limb(.51f),6,bark);Stroke(Limb(.51f),Limb(1),3,bark);
                for(int k=0;k<21;k++){
                    float t=.23f+.75f*R();
                    PointF basePt=Limb(t);
                    float tilt=a+(k%2==0?.94f:-.94f);
                    float span=24+R()*51;
                    PointF tip=new PointF(basePt.X+S(tilt)*span,basePt.Y-C(tilt)*span);
                    Stroke(basePt,tip,2,bark);
                    for(int i=0;i<8;i++){
                        float f=.13f+R()*.98f;
                        PointF pt=new PointF(basePt.X+(tip.X-basePt.X)*f+R()*32-16,basePt.Y+(tip.Y-basePt.Y)*f+R()*31-16);
                        Leaf(pt,tilt+R()*3.14f,10+R()*15,78+rnd.Next(94)+(int)(t*56));
                    }
                }
            }
            for(int type=0;type<2;type++){
                Tile(type*512,512);
                for(int i=0;i<(type==0?108:62);i++){
                    float x=256+(R()-.5f)*331, bend=(x-256)*.55f+R()*122-61;
                    float h=(148+R()*317)*(1-.21f*Math.Abs(bend)*.007f);
                    int col=rnd.Next(56)+80;
                    PointF Blade(float t,float w)=>new PointF(x+bend*t*t+w,506-h*t+Math.Abs(bend)*.55f*t*t*t);
                    float width=2+R()*6.6f;
                    using(var brush=new LinearGradientBrush(Blade(0,0),Blade(1,0),Color.FromArgb(col-47,col-36,col-38),Color.FromArgb(col+91,col+95,col+67))){
                        g.FillPolygon(brush,new[]{Blade(0,-width),Blade(.36f,-width*.8f),Blade(.72f,-width*.6f),Blade(1,0),Blade(.72f,width*.6f),Blade(.36f,width*.8f),Blade(0,width)});
                    }
                    if(type==0 && i%7==0){
                        for(int q=0;q<11;q++){
                            float t=.86f+q*.012f;
                            Stroke(Blade(t,0),Blade(t+.054f,q%2==0?6:-6),3,Color.FromArgb(225,216,182));
                        }
                    }
                    if(type==1){
                        for(int k=0;k<8;k++){
                            float t=.24f+.7f*R();
                            Leaf(Blade(t,k%2==0?9:-9),k%2==0?-.8f:.71f,13+R()*15,98+rnd.Next(105));
                        }
                        if(i%3==0){
                            for(int j=0;j<6;j++){
                                float a=j*1.0472f;
                                PointF q=Blade(1,0);
                                Stroke(q,new PointF(q.X+C(a)*9,q.Y+S(a)*9),6,Color.FromArgb(255,241,190));
                            }
                        }
                    }
                }
            }
        }
        return img;
    }
}
static class PlantPixels {
    public static byte[] Read(Bitmap atlas){
        int w=atlas.Width;
        var bitmap=atlas.LockBits(new Rectangle(0,0,w,w),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try{
            byte[] bgra=new byte[w*w*4];
            for(int y=0;y<w;y++)System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(bitmap.Scan0,bitmap.Stride*y),bgra,w*4*y,w*4);
            return bgra;
        }finally{atlas.UnlockBits(bitmap);}
    }
    // Weight each colour by covered area to keep transparent texels from darkening thin twigs.
    public static byte[] Shrink(byte[] src,int w){
        int n=w/2;
        byte[] dst=new byte[n*n*4];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            int a=8*(y*w+x),b=a+4,c=a+w*4,d=c+4,q=4*(y*n+x);
            int total=src[a+3]+src[b+3]+src[c+3]+src[d+3];
            if(total==0)continue;
            dst[q+3]=(byte)((total+2)/4);
            for(int k=0;k<3;k++)
                dst[q+k]=(byte)((src[a+k]*src[a+3]+src[b+k]*src[b+3]+src[c+k]*src[c+3]+src[d+k]*src[d+3]+total/2)/total);
        }
        return dst;
    }
}
}
