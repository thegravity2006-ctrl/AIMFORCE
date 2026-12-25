using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
namespace Forge {
// One orthographic pass per layout. Pixel centres are sampled at half-metre
// intervals and reuse the same north-up transform as the radar and markers.
static class Atlas {
    const int N=1400;
    static int Byte(int v)=>v>255?255:v<0?0:v;
    static int Tint(int c,int f)=>(Byte(((c>>16)&255)+f)<<16)|(Byte(((c>>8)&255)+f)<<8)|Byte((c&255)+f);
    static int Tone(ref Vertex a,int m){
        V t=a.c;
        int brightness=(int)(t.x*58+t.y*111+t.z*31)-85;
        switch(m){
            case 6:return 0x187089;
            case 12:return 0x334939;
            case 13:case 15:return 0x748384;
            case 36:return 0x8d8166;
            case 50:return 0xb8b99c;
            case 19:return Tint(t.x>t.y?0x8b823a:0x738440,(int)(a.n.y*9)-10);
            case 20:case 21:case 11:return Tint(t.x>t.y*.96f?0x768348:0x4e733f,(int)(a.n.y*14)-8);
            case 22:return 0x635a46;
            case 23:return Tint(0x8b8675,(int)(a.n.y*16)-9);
        }
        if(m==1&&Math.Abs(a.p.y-Port.Deck)<.01f&&a.p.z>=154)return 0x617376;
        if(a.p.y<.17f)return Tint(0x475455,brightness/3);
        if(a.p.y<2.1f)return Tint(0x778983,brightness/2);
        int col=t.x>t.y*1.26f?0xbb8962:t.z>t.x*1.18f?0x61939b:t.y>t.x*1.19f?0x729483:0x9ba8a3;
        return Tint(col,brightness/2+(int)Round.Clamp((a.n.y-a.n.x+a.n.z)*11,-16,16));
    }
    public static Bitmap Bake(Port world){
        float[] heights=new float[N*N];
        int[] colour=new int[N*N];
        for(int i=0;i<heights.Length;i++)heights[i]=-12;
        var vertices=world.map.v;
        int end=Math.Min(world.map.count,world.map.interiorStart);
        for(int i=0;i<end;i+=3){
            ref Vertex a=ref vertices[i];
            int m=(int)a.mat;
            if(m==5||m==34||m==35||m==42||m==43||m==44||m==14)continue;
            V u=a.p,b=vertices[i+1].p-u,c=vertices[i+2].p-u;
            // Barycentric gradients in chart space. Winding varies between
            // procedural surfaces, so test coverage independent of winding.
            float bx=b.x*2,by=-b.z*2,cx=c.x*2,cy=-c.z*2;
            float det=bx*cy-by*cx;
            if(Math.Abs(det)<.07f)continue;
            float sx=699.5f+u.x*2,sy=407.5f-u.z*2;
            int l=Math.Max(24,(int)Math.Ceiling(sx+Math.Min(0,Math.Min(bx,cx))));
            int r=Math.Min(1375,(int)(sx+Math.Max(0,Math.Max(bx,cx))));
            if(l>r)continue;
            int top=Math.Max(24,(int)Math.Ceiling(sy+Math.Min(0,Math.Min(by,cy))));
            int bottom=Math.Min(1375,(int)(sy+Math.Max(0,Math.Max(by,cy))));
            if(top>bottom)continue;
            int ink=Tone(ref a,m)|(m==12?1<<24:m==13||m==15?2<<24:m==6?3<<24:0);
            float du=cy/det,dv=-by/det;
            for(int y=top;y<=bottom;y++){
                float f=(l-sx)*du-(y-sy)*(cx/det);
                float g=(l-sx)*dv+(y-sy)*(bx/det);
                int offset=y*N;
                for(int x=l;x<=r;x++,f+=du,g+=dv){
                    if(f<-.00008f||g<-.00008f||f+g>1.00008f)continue;
                    int ix=offset+x;
                    float h=u.y+f*b.y+g*c.y;
                    if(h<heights[ix])continue;
                    heights[ix]=h;colour[ix]=ink;
                }
            }
        }
        for(int y=0,i=0;y<N;y++)for(int x=0;x<N;x++,i++){
            int mat=colour[i]>>24;
            if(x<24||x>=1376||y<24||y>=1376){
                colour[i]=unchecked((int)0xff0c1e21);continue;
            }
            float h=heights[i];
            if(h<=-12){colour[i]=unchecked((int)0xff374842);continue;}
            int grain=unchecked(x*92837111 ^ y*689287499 ^ (x*y)*23779);
            int light=((grain>>15)&7)-4;
            float rise=heights[i+N+1]-heights[i-1-N];
            if(mat==1){
                light+=(int)(Round.Clamp(h*3.8f,-9,29)+Round.Clamp(rise*17,-16,18));
                if(h>.45f&&(int)(h*.666667f)!=(int)(heights[i+N+1]*.666667f))light-=13;
                if(h>.45f&&(int)(h*.666667f)!=(int)(heights[i+N-1]*.666667f))light-=8;
            }else if(mat==3)light+=(y%9==0?8:0);
            // North-west light with short contact shadows and roof-edge highlights.
            float shadow=Math.Max(heights[i-2*N-2]-h-.79f,Math.Max(heights[i-5*N-5]-h-2.63f,heights[i-9*N-9]-h-5.28f));
            if(shadow>0)light-=(int)Math.Min(37,shadow*14+9);
            if(h-Math.Min(heights[i-1],heights[i-N])>1.38f)light+=26;
            if(Math.Max(heights[i-1],heights[i-N])-h>1.31f)light-=15;
            if(mat==2&&((colour[i+1]>>24)!=2||(colour[i+N]>>24)!=2))light+=30;
            colour[i]=unchecked((int)0xff000000)|Tint(colour[i],light);
        }
        Bitmap chart=new Bitmap(N,N,PixelFormat.Format32bppPArgb);
        var data=chart.LockBits(new Rectangle(0,0,N,N),ImageLockMode.WriteOnly,chart.PixelFormat);
        try{Marshal.Copy(colour,0,data.Scan0,colour.Length);}finally{chart.UnlockBits(data);}
        return chart;
    }
}
}
