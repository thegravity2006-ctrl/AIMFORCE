using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Forge {
// Offscreen depth renderer. One reusable buffer for the turntable, smaller static list cards.
sealed class Preview {
    readonly int w,h;
    readonly float[] depth;
    readonly int[] pixels;
    public Preview(int width,int height){
        w=width;h=height;
        depth=new float[w*h];pixels=new int[w*h];
    }
    public const float HomeYaw=.34f,HomePitch=.28f;
    public Bitmap Render(int id,float yaw=HomeYaw,float pitch=HomePitch,float zoom=1,float dx=0,float dy=0,Bitmap target=null,Mesh character=null){
        Array.Clear(depth,0,depth.Length);Array.Clear(pixels,0,pixels.Length);
        float cp=(float)Math.Cos(pitch);
        V toward=new V(-cp*(float)Math.Cos(yaw),(float)Math.Sin(pitch),cp*(float)Math.Sin(yaw));
        V right=V.Cross(V.Y,toward).Unit,up=V.Cross(toward,right);
        V lamp=(toward*.43f+up*.8f-right*.51f).Unit,half=(toward+lamp).Unit;
        V kicker=(right*.67f+up*.36f-toward*.68f).Unit;
        var mesh=character?.v??Models.Gear[id];
        int count=character?.count??mesh.Length;
        V local(V p)=>new V(V.Dot(p,right),-V.Dot(p,up),V.Dot(p,toward));
        float minX=10,maxX=-10,minY=10,maxY=-10;
        for(int j=0;j<count;j++){
            V p=local(mesh[j].p);minX=Math.Min(p.x,minX);maxX=Math.Max(p.x,maxX);minY=Math.Min(p.y,minY);maxY=Math.Max(p.y,maxY);
        }
        float scale=Math.Min(w*.951f/(maxX-minX),h*.936f/(maxY-minY))*zoom;
        // Keep a portion of the silhouette reachable even when the long axis rotates away.
        float limitX=.32f+.34f*(maxX-minX)*scale/w,limitY=.32f+.34f*(maxY-minY)*scale/h;
        dx=Round.Clamp(dx,-limitX,limitX);dy=Round.Clamp(dy,-limitY,limitY);
        float ox=w*(.5f+dx)-(minX+maxX)*.5f*scale,oy=h*(.5f+dy)-(minY+maxY)*.5f*scale;
        V screen(V p){V q=local(p);return new V(q.x*scale+ox,q.y*scale+oy,2+q.z);}
        int rgb(float c)=>Math.Max(0,Math.Min(255,(int)(255*c)));
        for(int i=0;i<count;i+=3){
            Vertex v=mesh[i];V a=screen(v.p),b=screen(mesh[i+1].p),c=screen(mesh[i+2].p);
            V e=b-a,f=c-a;float det=e.x*f.y-e.y*f.x;if(Math.Abs(det)<.0001f)continue;
            int left=Math.Max(0,(int)Math.Min(a.x,Math.Min(b.x,c.x))),top=Math.Max(0,(int)Math.Min(a.y,Math.Min(b.y,c.y)));
            int endX=Math.Min(w-1,(int)Math.Max(a.x,Math.Max(b.x,c.x))),endY=Math.Min(h-1,(int)Math.Max(a.y,Math.Max(b.y,c.y)));
            if(endX<left||endY<top)continue;
            float lit=.56f+.64f*Math.Max(0,V.Dot(v.n,lamp))+.085f*V.Dot(v.n,up);
            float edge=.15f*(float)Math.Pow(1-Math.Abs(V.Dot(v.n,toward)),3)+.28f*Math.Max(0,V.Dot(v.n,kicker));
            float sheen=.33f*(float)Math.Pow(Math.Max(0,V.Dot(v.n,half)),26);
            V accent=new V(.68f,.9f,1.18f)*edge+new V(1,.95f,.87f)*sheen;
            bool glow=v.mat>=26&&v.mat<=32;
            if(character!=null){
                float skin=LipRig.Surface(v.mat)?.134f:v.mat>=203&&v.mat!=216?.24f:0;
                lit=.718f+.609f*Math.Max(0,V.Dot(v.n,lamp))+skin;
                accent*=skin>0?.22f:v.mat>=201?.115f:.485f;
                if(v.mat==4)glow=true;
            }
            bool cornea=EyeRig.Cornea(v.mat);
            V color=glow?v.c*1.08f+new V(.04f,.04f,.04f):v.c*lit+accent;
            // Smooth the baked contact shadows across each facet.
            V db=(mesh[i+1].c-v.c)*lit,dc=(mesh[i+2].c-v.c)*lit;
            if(cornea){
                color=EyeRig.Preview(v)*lit;
                db=EyeRig.Preview(mesh[i+1])*lit-color;
                dc=EyeRig.Preview(mesh[i+2])*lit-color;
            }
            int argb(V value)=>unchecked((int)0xff000000)|(rgb(value.x)<<16)|(rgb(value.y)<<8)|rgb(value.z);
            int solid=argb(color);
            bool gradient=V.Dot(db,db)+V.Dot(dc,dc)>.00004f;
            float inv=1/det;
            for(int y=top;y<=endY;y++)for(int x=left;x<=endX;x++){
                float u=((x-a.x)*f.y-(y-a.y)*f.x)*inv,t=((y-a.y)*e.x-(x-a.x)*e.y)*inv;
                if(u<0||t<0||u+t>1)continue;
                int p=y*w+x;float z=a.z+u*e.z+t*f.z;
                if(depth[p]<z){
                    depth[p]=z;
                    pixels[p]=gradient?argb(color+db*u+dc*t):solid;
                }
            }
        }
        var image=target??new Bitmap(w,h,PixelFormat.Format32bppArgb);
        var data=image.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
        Marshal.Copy(pixels,0,data.Scan0,pixels.Length);image.UnlockBits(data);return image;
    }
}

partial class Interface {
    public bool studio,draggingModel;
    public float Spin{get;private set;}=Preview.HomeYaw;
    public float Tilt{get;private set;}=Preview.HomePitch;
    public float Magnify{get;private set;}=1;
    public float PanX{get;private set;}
    public float PanY{get;private set;}
    int rendered=-1;
    Preview display,detail,fast;
    Bitmap portrait,enlarged,moving;
    public void HomePose(){
        Spin=Preview.HomeYaw;Tilt=Preview.HomePitch;Magnify=1;PanX=PanY=0;rendered=-1;
    }
    public void ZoomModel(int delta){
        Magnify=Round.Clamp(Magnify*(float)Math.Pow(1.16,delta/120.0),.72f,3);
        LimitPan(PanX,PanY);rendered=-1;
    }
    void LimitPan(float x,float y){
        float limit=Math.Max(.16f,(Magnify-.73f)*.5f);
        PanX=Round.Clamp(x,-limit,limit);PanY=Round.Clamp(y,-limit,limit);
    }
    public void DragModel(float dx,float dy,int w,int h,bool pan){
        float width=studio?1018:496;
        float u=dx*W/(width*w),v=dy*H/(width*.53f*h);
        if(pan)LimitPan(PanX+u,PanY+v);
        else{
            Spin=(Spin-5*u)%((float)Math.PI*2);
            Tilt=Round.Clamp(Tilt+2.4f*v,-1.49f,1.49f);
        }
        rendered=-1;
    }
    void Showcase(int id,int tint){
        float w=studio?1018:496,h=w*.53f,x=studio?211:236,y=studio?152:287;
        bool hoverModel=Region(Act.Inspect,x,y,w,h);
        int key=id+(draggingModel?20:studio?10:0);
        if(rendered!=key){
            if(draggingModel){
                // Restore the full-resolution image on release, including when the cursor leaves the panel.
                if(fast==null)fast=new Preview(684,362);
                moving=fast.Render(id,Spin,Tilt,Magnify,PanX,PanY,moving);
            }else if(studio){
                if(detail==null)detail=new Preview(1512,802);
                enlarged=detail.Render(id,Spin,Tilt,Magnify,PanX,PanY,enlarged);
            }else{
                if(display==null)display=new Preview(1080,572);
                portrait=display.Render(id,Spin,Tilt,Magnify,PanX,PanY,portrait);
            }
            rendered=key;
        }
        for(int side=0;side<=1;side++)for(int end=0;end<=1;end++){
            float a=x+side*w,b=y+end*h;
            int alpha=hoverModel?233:109;
            Line(a,b,a+(1-2*side)*16,b,tint,2,alpha);
            Line(a,b,a,b+(1-2*end)*16,tint,2,alpha);
        }
        using(var brush=new SolidBrush(Col(Ink,76)))
            g.FillEllipse(brush,x+w*.16f,y+h*.85f,w*.68f,h*.054f);
        g.DrawImage(draggingModel?moving:studio?enlarged:portrait,x,y,w,h);
        Num(Magnify.ToString("0.00")+"×",studio?922:730,studio?113:240,17,tint,2);
    }
    void FullStudio(int id,int tint){
        Box(-ox,-oy,W,H,Ink,208);
        Box(161,60,1118,690,0x101f23);
        Fade(161,60,1118,580,tint,23,0,true);
        for(int j=0;j<28;j++)for(int k=0;k<14;k++)Dot(233+j*36,185+k*36,1,White,51);
        Box(161,60,5,58,tint);
        Txt(Catalog.Gear[id],208,110,32,White,true);
        Num((id+1).ToString("00")+"    /    10",490,113,18,tint);
        Button(Act.ResetPose,"复位",947,91,95,44);
        Button(Act.Expand,"收起    ESC",1057,91,172,44);
        Showcase(id,tint);
        Txt("左键旋转      右键平移      滚轮缩放      双击复位",211,718,17,Gray);
        Txt("1 – 0    切换装备",1229,718,17,White,false,2);
    }
}
}
