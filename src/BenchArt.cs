using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace Forge {
static partial class DistrictArt {
    // Render close contact and broader light occlusion from the same triangles as
    // the physical equipment, once for each of the six reusable workbenches.
    internal const int MaskW=640,MaskH=256,MaskY=4480,ReadoutY=4992;
    internal static byte[] ContactMap(BenchRig rig){
        const int w=MaskW,h=MaskH;
        var near=new float[w*h];var shadow=new float[w*h];var temp=new float[w*h];
        void Raster(Vertex[] verts,float[] field,bool tight){
            V Project(V p){
                float y=Math.Max(0,p.y);
                return new V((.5f+p.x*(tight?1:1+y*.105f)/BenchRig.W)*w-.5f,
                    (.5f+(p.z+(tight?0:y*.18f))/BenchRig.D)*h-.5f,y);
            }
            for(int j=0;j<verts.Length;j+=3){
                V p=verts[j].p,q=verts[j+1].p,r=verts[j+2].p;
                float limit=tight?.173f:.72f;
                if(Math.Min(p.y,Math.Min(q.y,r.y))>limit||Math.Max(p.y,Math.Max(q.y,r.y))<-.001f)continue;
                V a=Project(p),b=Project(q),c=Project(r),u=b-a,v=c-a;
                float det=u.x*v.y-u.y*v.x;
                if(Math.Abs(det)<.0001f)continue;
                int x0=Math.Max(0,(int)Math.Min(a.x,Math.Min(b.x,c.x)));
                int x1=Math.Min(w-1,(int)Math.Max(a.x,Math.Max(b.x,c.x)));
                int y0=Math.Max(0,(int)Math.Min(a.y,Math.Min(b.y,c.y)));
                int y1=Math.Min(h-1,(int)Math.Max(a.y,Math.Max(b.y,c.y)));
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    float s=((x-a.x)*v.y-(y-a.y)*v.x)/det;
                    float t=(u.x*(y-a.y)-u.y*(x-a.x))/det;
                    if(s<0||t<0||s+t>1)continue;
                    float z=a.z+s*u.z+t*v.z;
                    float intensity=tight?1-z/limit:1-.65f*z;
                    int i=y*w+x;
                    if(field[i]<intensity)field[i]=intensity;
                }
            }
        }
        void Soften(float[] field,int r){
            float k=1f/(r*2+1);
            for(int y=0;y<h;y++){
                float sum=0;
                for(int x=-r;x<w;x++){
                    if(x+r<w)sum+=field[y*w+x+r];
                    if(x>r)sum-=field[y*w+x-r-1];
                    if(x>=0)temp[y*w+x]=sum*k;
                }
            }
            for(int x=0;x<w;x++){
                float sum=0;
                for(int y=-r;y<h;y++){
                    if(y+r<h)sum+=temp[(y+r)*w+x];
                    if(y>r)sum-=temp[(y-r-1)*w+x];
                    if(y>=0)field[y*w+x]=sum*k;
                }
            }
        }
        Raster(rig.body,near,true);Raster(rig.detail,near,true);
        Raster(rig.body,shadow,false);Raster(rig.detail,shadow,false);
        Soften(near,3);Soften(near,3);Soften(shadow,9);Soften(shadow,11);
        var result=new byte[w*h*4];
        for(int i=0;i<w*h;i++){
            result[i*4+1]=(byte)Round.Clamp(shadow[i]*255,0,255);
            result[i*4+2]=(byte)Round.Clamp(near[i]*255,0,255);
            result[i*4+3]=255;
        }
        return result;
    }
    static void WriteBenchMasks(Bitmap atlas){
        for(int k=0;k<6;k++){
            byte[] pixels=ContactMap(BenchRig.All[k]);
            var rect=new Rectangle((k%3)*MaskW,MaskY+(k/3)*MaskH,MaskW,MaskH);
            var data=atlas.LockBits(rect,ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
            try{
                for(int y=0;y<MaskH;y++)Marshal.Copy(pixels,y*MaskW*4,data.Scan0+y*data.Stride,MaskW*4);
            }finally{atlas.UnlockBits(data);}
        }
    }
    static void DrawerTags(Graphics g){
        string[] bins={"样本架","运单","接收单元","断路器","种质样本","岩芯目录",
                       "耗材","复核单","发射单元","母线保护","培养基","测区图册","留样","种苗","送检","基质"};
        using(var name=new Font("Microsoft YaHei UI",28,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var text=new Font("Bahnschrift",26,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var black=new SolidBrush(Color.FromArgb(33,43,48)))
        using(var tan=new SolidBrush(Color.FromArgb(241,235,212)))
        using(var ink=new SolidBrush(Color.FromArgb(54,94,99))){
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            for(int j=0;j<16;j++){
                g.ResetTransform();g.TranslateTransform((j<12?j%6:6+j%2)*256,5120+(j<12?j/6:(j-12)/2)*64);
                g.FillRectangle(tan,0,0,256,64);
                g.FillRectangle(ink,5,5,79,54);
                g.DrawString((j<6?"A":j<12?"B":j<14?"C":"D")+" 0"+(j<12?j%6+1:j%2==0?1:5),text,tan,13,15);
                g.DrawString(bins[j],name,black,93,11);
                g.FillRectangle(black,242,9,6,46);
            }
        }
        g.ResetTransform();
    }
    static void BenchScreens(Graphics g){
        string[] title={"样本离心","复核称重","中继频谱","输出电压","育苗湿度","地层岩芯"};
        string[] number={"3 200","05.74","146.8","227.4","68.2","D  034"};
        string[] unit={"RPM","kg","MHz","V","% RH","8.2 m"};
        int[] tint={0x83e6d2,0xffbb61,0x69eace,0xffcd60,0xb3e987,0x775032};
        using(var name=new Font("Microsoft YaHei UI",23,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var digit=new Font("Bahnschrift",61,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var text=new Font("Bahnschrift",23,FontStyle.Bold,GraphicsUnit.Pixel)){
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            for(int k=0;k<6;k++){
                g.ResetTransform();g.TranslateTransform(320*k,ReadoutY);
                using(var accent=new SolidBrush(Color.FromArgb(unchecked((int)0xff000000)|tint[k])))
                using(var bg=new SolidBrush(k==5?Color.FromArgb(236,219,181):Color.FromArgb(9,27,32))){
                    g.FillRectangle(bg,0,0,320,128);
                    g.DrawString(title[k],name,accent,7,6);
                    g.DrawString(number[k],digit,k==5?Brushes.Black:Brushes.WhiteSmoke,1,45);
                    g.DrawString(unit[k],text,accent,236,76);
                    for(int j=0;j<22;j++){
                        int h=k==2?5+(int)(29*Math.Pow(Math.Cos(j*.63),6)):j<12+k?18:6;
                        g.FillRectangle(accent,134+8*j,41-h,5,h);
                    }
                    g.FillRectangle(accent,12,117,296,2);
                }
            }
        }
        g.ResetTransform();
    }
}
}
