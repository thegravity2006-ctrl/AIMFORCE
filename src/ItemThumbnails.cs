using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
namespace Forge {
partial class Interface {
    // Orthographic z-buffered thumbnails share the exact scene meshes. Render on
    // demand once per item rather than maintaining a second library of sprites.
    readonly Bitmap[] thumbs=new Bitmap[Round.Items.Length];
    public Bitmap Thumbnail(int k){
        if(thumbs[k]!=null)return thumbs[k];
        var mesh=new Mesh();SupplyCases.Display(mesh,default,k,1);
        int first=72; // exclude the two blocks of the display tray
        if(mesh.count<=first)throw new InvalidOperationException("No item model "+k);
        bool gear=k>=39&&k<49;
        V eye=(gear?new V(1,.31f,-.19f):new V(.41f,k>=49?.48f:1.18f,-1)).Unit;
        V right=V.Cross(V.Y,eye)*-1,up=V.Cross(right,eye).Unit;
        right=right.Unit;
        const int side=176;
        float x0=100,x1=-100,y0=100,y1=-100;
        for(int i=first;i<mesh.count;i++){
            V p=mesh.v[i].p;
            float x=V.Dot(p,right),y=-V.Dot(p,up);
            mesh.v[i].p=new V(x,y,V.Dot(p,eye));
            x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y);
        }
        float scale=(side-7)/Math.Max(x1-x0,y1-y0);
        int w=(int)Math.Ceiling((x1-x0)*scale)+6,h=(int)Math.Ceiling((y1-y0)*scale)+6;
        var depths=new float[w*h];var rgb=new int[w*h];
        V light=(eye*.64f+up*.8f-right*.51f).Unit;
        for(int i=first;i<mesh.count;i+=3){
            Vertex material=mesh.v[i];
            V origin=new V(x0-3/scale,y0-3/scale,0);
            V a=(material.p-origin)*scale,b=(mesh.v[i+1].p-origin)*scale,c=(mesh.v[i+2].p-origin)*scale;
            V u=b-a,v=c-a;
            float d=u.x*v.y-u.y*v.x;
            if(Math.Abs(d)<.00001f)continue;
            int left=Math.Max(0,(int)Math.Min(a.x,Math.Min(b.x,c.x))),rightEdge=Math.Min(w-1,(int)Math.Max(a.x,Math.Max(b.x,c.x)));
            int top=Math.Max(0,(int)Math.Min(a.y,Math.Min(b.y,c.y))),bottom=Math.Min(h-1,(int)Math.Max(a.y,Math.Max(b.y,c.y)));
            float lit=material.mat==4?1.42f:.67f+.68f*Math.Max(0,V.Dot(material.n,light));
            float gloss=6+19*(float)Math.Pow(Math.Max(0,V.Dot(material.n,(eye+light).Unit)),7);
            int Channel(float f)=>Math.Min(255,Math.Max(0,(int)(255*lit*f+gloss)));
            int color=unchecked((int)0xff000000)|(Channel(material.c.x)<<16)|(Channel(material.c.y)<<8)|Channel(material.c.z);
            for(int y=top;y<=bottom;y++)for(int x=left;x<=rightEdge;x++){
                float px=x+.5f-a.x,py=y+.5f-a.y;
                float s=(px*v.y-py*v.x)/d,t=(py*u.x-px*u.y)/d;
                if(s<0||t<0||s+t>1)continue;
                float z=a.z+s*u.z+t*v.z;int pos=y*w+x;
                if(rgb[pos]!=0&&depths[pos]>z)continue;
                depths[pos]=z;rgb[pos]=color;
            }
        }
        var bmp=new Bitmap(w,h,PixelFormat.Format32bppArgb);
        var data=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,bmp.PixelFormat);
        try{Marshal.Copy(rgb,0,data.Scan0,rgb.Length);}finally{bmp.UnlockBits(data);}
        return thumbs[k]=bmp;
    }
    void IconAt(int k,float x,float y,float w,float h){
        var image=Thumbnail(k);
        float scale=Math.Min(w/image.Width,h/image.Height),a=scale*image.Width,b=scale*image.Height;
        g.DrawImage(image,x+(w-a)*.5f,y+(h-b)*.5f,a,b);
    }
}
}
