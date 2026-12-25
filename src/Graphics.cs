using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using P=System.IntPtr;

namespace Forge {
struct V {
    public float x,y,z;
    public V(float X,float Y,float Z){x=X;y=Y;z=Z;}
    public static V operator +(V a,V b)=>new V(a.x+b.x,a.y+b.y,a.z+b.z);
    public static V operator -(V a,V b)=>new V(a.x-b.x,a.y-b.y,a.z-b.z);
    public static V operator *(V a,float t)=>new V(a.x*t,a.y*t,a.z*t);
    public static float Dot(V a,V b)=>a.x*b.x+a.y*b.y+a.z*b.z;
    public static V Cross(V a,V b)=>new V(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
    public float Length=>(float)Math.Sqrt(x*x+y*y+z*z);
    public V Unit=>this*(1f/Math.Max(.00001f,Length));
    public static V X=>new V(1,0,0);
    public static V Y=>new V(0,1,0);
    public static V Z=>new V(0,0,1);
}
struct Vertex {
    public V p,n,c;
    public float mat,u,v;
    public Vertex(V pt,V normal,int rgb,float material,float intensity=1f){
        p=pt;n=normal;mat=material;u=pt.x+.64f*pt.z;v=pt.y-.32f*pt.z;
        float k=intensity/255f;
        c=new V((rgb>>16&255)*k,(rgb>>8&255)*k,(rgb&255)*k);
    }
}
struct Camera {
    public V eye,right,up,dir;
    public float tan,aspect;
    public Camera(V origin,float yaw,float pitch,float fov,float ratio){
        eye=origin;right=new V((float)Math.Cos(yaw),0,-(float)Math.Sin(yaw));
        dir=V.Cross(right,V.Y)*(float)Math.Cos(pitch)+V.Y*(float)Math.Sin(pitch);
        up=V.Cross(dir,right);tan=(float)Math.Tan(fov*Math.PI/360);aspect=ratio;
    }
    public bool Project(V p,float w,float h,out float x,out float y){
        V rel=p-eye;
        float d=V.Dot(rel,dir)*tan;
        x=w*.5f+h*.5f*V.Dot(rel,right)/Math.Max(.01f,d);
        y=h*.5f-h*.5f*V.Dot(rel,up)/Math.Max(.01f,d);
        return d>.02f;
    }
}

// Tiny DX11 backend. COM pointers are owned by this object, called only on the render thread.
unsafe sealed class Dx : IDisposable {
    [DllImport("d3d11.dll")] static extern int D3D11CreateDeviceAndSwapChain(P adapter,int type,P module,uint flags,P levels,uint count,uint sdk,Swap* desc,out P swap,out P device,out int level,out P ctx);
    [DllImport("d3dcompiler_47.dll",CharSet=CharSet.Ansi)] static extern int D3DCompile(byte[] src,UIntPtr len,string name,P defines,P include,string entry,string target,uint flags,uint flags2,out P code,out P errors);
    struct Swap {public int w,h,numer,denom,fmt,scan,scaling,samples,quality,usage,count; public P window; public int windowed,effect,flags;}
    struct Tex {public int w,h,mips,array,fmt,samples,quality,usage,bind,cpu,misc;}
    struct Buffer {public int size,usage,bind,cpu,misc,stride;}
    #pragma warning disable 649 // fields populated or defaulted by the native API
    struct Element {public P name; public int index,fmt,slot,offset,kind,step;}
    struct Map {public P data;public int pitch,slice;}
    #pragma warning restore 649
    struct Port {public float x,y,w,h,min,max;}
    P dev,ctx,swap,back,rt,msTarget,msView,depth,shadowRT,shadowTex,shadowDepth,sampler,blend,raster,layout;
    P screenVS,worldVS,mainPS,depthPS,skyPS,uiPS,constant,world,dynamicBuf,uiTex,uiView,noiseView;
    int nWorld,uw,uh,mapSize;
    P localRT,localTex,localDepth,branchView,signView,fieldView,levelView;
    const int localSize=1024;
    P mirrorRT,mirrorTex,mirrorDepth;
    int mirrorW,mirrorH;
    P coverView,rainVS,rainPS,plumePS,boardView;
    Camera wetCamera;
    bool wetCached;
    float wetTime,wetElevation;
    public int RoadPasses {get;private set;}
    bool coverReady;
    const int CoverSize=2048;
    public int CoverBuilds {get;private set;}
    public bool Showers=>large && weather==3;
    public float MirrorPlane {get;private set;}=-100;
    float mirrorFade;
    public readonly int W,H;
    public bool Software {get;private set;}
    public static Stream Asset(string name)=>Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
    static void Check(int code){if(code<0)Marshal.ThrowExceptionForHR(code);}
    static void Release(ref P p){if(p!=P.Zero){Marshal.Release(p);p=P.Zero;}}
    static void* Fn(P obj,int i)=>((void***)obj)[0][i];
    static P Data(P blob)=>((delegate* unmanaged[Stdcall]<P,P>)Fn(blob,3))(blob);
    static UIntPtr Size(P blob)=>((delegate* unmanaged[Stdcall]<P,UIntPtr>)Fn(blob,4))(blob);
    P Shader(byte[] src,string entry,bool vs=false,bool input=false){
        P blob,err,shader=P.Zero;
        int hr=D3DCompile(src,(UIntPtr)src.Length,"world",P.Zero,P.Zero,entry,vs?"vs_4_0":"ps_4_0",1<<15,0,out blob,out err);
        try {
            if(hr<0)throw new Exception(err==P.Zero?"HLSL "+entry:Marshal.PtrToStringAnsi(Data(err)));
            Check(((delegate* unmanaged[Stdcall]<P,P,UIntPtr,P,out P,int>)Fn(dev,vs?12:15))(dev,Data(blob),Size(blob),P.Zero,out shader));
            if(input){
                Element* elements=stackalloc Element[4];
                IntPtr attr=Marshal.StringToHGlobalAnsi("TEXCOORD");
                for(int i=0;i<3;i++)elements[i]=new Element{name=attr,index=i,fmt=i==2?2:6,offset=i*12};
                elements[3]=new Element{name=attr,index=3,fmt=16,offset=40};
                int result=((delegate* unmanaged[Stdcall]<P,Element*,int,P,UIntPtr,out P,int>)Fn(dev,11))(dev,elements,4,Data(blob),Size(blob),out layout);
                Marshal.FreeHGlobal(attr);Check(result);
            }
            return shader;
        } finally {Release(ref err);Release(ref blob);}
    }
    P Texture(int w,int h,int fmt,int bind,bool read=false,int samples=1,int levels=1){
        Tex info=new Tex{w=w,h=h,mips=levels,array=1,fmt=fmt,samples=samples,usage=read?3:0,bind=bind,cpu=read?0x20000:0};
        P val;Check(((delegate* unmanaged[Stdcall]<P,Tex*,P,out P,int>)Fn(dev,5))(dev,&info,P.Zero,out val));return val;
    }
    P View(P resource,int slot){
        P view;Check(((delegate* unmanaged[Stdcall]<P,P,P,out P,int>)Fn(dev,slot))(dev,resource,P.Zero,out view));return view;
    }
    P Depth(int w,int h,int samples=1){P tex=Texture(w,h,45,64,false,samples);P res=View(tex,10);Release(ref tex);return res;}
    P MakeBuffer(int bytes,int bind=1){
        Buffer b=new Buffer{size=bytes,bind=bind,usage=2,cpu=65536};
        P buf;Check(((delegate* unmanaged[Stdcall]<P,Buffer*,P,out P,int>)Fn(dev,3))(dev,&b,P.Zero,out buf));return buf;
    }
    P State(int index,void* info){
        P result;Check(((delegate* unmanaged[Stdcall]<P,void*,out P,int>)Fn(dev,index))(dev,info,out result));return result;
    }
    void Update(P tex,P data,int pitch,int level=0){
        ((delegate* unmanaged[Stdcall]<P,P,int,P,P,int,int,void>)Fn(ctx,48))(ctx,tex,level,P.Zero,data,pitch,0);
    }
    Map Lock(P resource,int mode){
        Map m;Check(((delegate* unmanaged[Stdcall]<P,P,int,int,int,out Map,int>)Fn(ctx,14))(ctx,resource,0,mode,0,out m));return m;
    }
    void Unlock(P res)=>((delegate* unmanaged[Stdcall]<P,P,int,void>)Fn(ctx,15))(ctx,res,0);
    void Upload(P buf,void* ptr,int bytes){
        Map m=Lock(buf,4);System.Buffer.MemoryCopy(ptr,(void*)m.data,bytes,bytes);Unlock(buf);
    }
    void Slot(int method,int start,P val)=>((delegate* unmanaged[Stdcall]<P,int,int,P*,void>)Fn(ctx,method))(ctx,start,1,&val);
    void Bind(P buf){
        int stride=sizeof(Vertex),offset=0;
        ((delegate* unmanaged[Stdcall]<P,int,int,P*,int*,int*,void>)Fn(ctx,18))(ctx,0,1,&buf,&stride,&offset);
    }
    void Targets(P target,P d,int w,int h){
        ((delegate* unmanaged[Stdcall]<P,int,P*,P,void>)Fn(ctx,33))(ctx,1,&target,d);
        Port port=new Port{w=w,h=h,max=1};
        ((delegate* unmanaged[Stdcall]<P,int,Port*,void>)Fn(ctx,44))(ctx,1,&port);
        if(d!=P.Zero)Clear(d);
    }
    void Clear(P d)=>((delegate* unmanaged[Stdcall]<P,P,int,float,byte,void>)Fn(ctx,53))(ctx,d,1,1,0);
    void Op(int i,P arg)=>((delegate* unmanaged[Stdcall]<P,P,void>)Fn(ctx,i))(ctx,arg);
    void Sh(int i,P arg)=>((delegate* unmanaged[Stdcall]<P,P,P,int,void>)Fn(ctx,i))(ctx,arg,P.Zero,0);
    void Blend(P val)=>((delegate* unmanaged[Stdcall]<P,P,P,uint,void>)Fn(ctx,35))(ctx,val,P.Zero,uint.MaxValue);
    void Draw(P vs,P ps,int count,int first=0){
        Sh(11,vs);Sh(9,ps);
        ((delegate* unmanaged[Stdcall]<P,int,int,void>)Fn(ctx,13))(ctx,count,first);
    }
    // Keep the global shadow pass intact. Reject groups of adjacent triangles
    // against all four camera planes before submitting the colour pass.
    struct Cluster { public V centre;public float radius; }
    const int Batch=3*288;
    Cluster[] bounds;
    void MakeBounds(Mesh m){
        bounds=new Cluster[(m.count+Batch-1)/Batch];
        for(int i=0;i<bounds.Length;i++){
            int start=i*Batch,stop=Math.Min(m.count,start+Batch);
            V lo=m.v[start].p,hi=lo;
            for(int j=start+1;j<stop;j++){
                V p=m.v[j].p;
                lo.x=Math.Min(lo.x,p.x);lo.y=Math.Min(lo.y,p.y);lo.z=Math.Min(lo.z,p.z);
                hi.x=Math.Max(hi.x,p.x);hi.y=Math.Max(hi.y,p.y);hi.z=Math.Max(hi.z,p.z);
            }
            bounds[i]=new Cluster{centre=(lo+hi)*.5f,radius=(hi-lo).Length*.5f+.21f};
        }
    }
    void DrawVisible(Camera cam,bool roadMirror=false){
        Sh(11,worldVS);Sh(9,mainPS);
        var submit=(delegate* unmanaged[Stdcall]<P,int,int,void>)Fn(ctx,13);
        float width=cam.tan*cam.aspect,rx=(float)Math.Sqrt(1+width*width),ry=(float)Math.Sqrt(1+cam.tan*cam.tan);
        int start=-1;
        for(int i=0;i<bounds.Length;i++){
            V v=bounds[i].centre-cam.eye;float r=bounds[i].radius,z=V.Dot(v,cam.dir);
            bool inRange=i*Batch<loaded.interiorStart || V.Dot(v,v)<(r+76)*(r+76);
            if(roadMirror && (i*Batch>=loaded.interiorStart || V.Dot(v,v)>(r+211)*(r+211)))inRange=false;
            if(inRange && z+r>0 && Math.Abs(V.Dot(v,cam.right))<=width*z+rx*r && Math.Abs(V.Dot(v,cam.up))<=cam.tan*z+ry*r){
                if(start<0)start=i*Batch;
            }else if(start>=0){submit(ctx,i*Batch-start,start);start=-1;}
        }
        if(start>=0)submit(ctx,nWorld-start,start);
    }
    int capacity=393216,worldSeed;
    public Dx(P handle,int width,int height,bool forceSoft=false){
        W=width;H=height;
        Swap desc=new Swap{w=W,h=H,fmt=87,samples=1,usage=32,count=2,window=handle,windowed=1,effect=0};
        bool headless=handle==P.Zero;
        int level=0;
        int hr=headless?-1:D3D11CreateDeviceAndSwapChain(P.Zero,forceSoft?5:1,P.Zero,32,P.Zero,0,7,&desc,out swap,out dev,out level,out ctx);
        Software=forceSoft;
        if(hr<0 || headless){
            Release(ref swap);Release(ref ctx);Release(ref dev);
            if(headless){
                hr=D3D11CreateDevice(P.Zero,forceSoft?5:1,P.Zero,32,P.Zero,0,7,out dev,out level,out ctx);
                if(hr<0){Software=true;hr=D3D11CreateDevice(P.Zero,5,P.Zero,32,P.Zero,0,7,out dev,out level,out ctx);}
            }else{
                Software=true;
                hr=D3D11CreateDeviceAndSwapChain(P.Zero,5,P.Zero,32,P.Zero,0,7,&desc,out swap,out dev,out level,out ctx);
            }
        }
        Check(hr);
        try {
            if(headless)back=Texture(W,H,87,32);
            else {
                Guid id=new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c");
                Check(((delegate* unmanaged[Stdcall]<P,int,Guid*,out P,int>)Fn(swap,9))(swap,0,&id,out back));
            }
            rt=View(back,9);
            if(!Software && W*H<=4300000){
                try{
                    int samples=W*H>2200000?2:4;
                    msTarget=Texture(W,H,87,32,false,samples);
                    msView=View(msTarget,9);
                    depth=Depth(W,H,samples);
                }catch(ExternalException){Release(ref msView);Release(ref msTarget);}
                catch(ArgumentException){Release(ref msView);Release(ref msTarget);}
            }
            if(depth==P.Zero)depth=Depth(W,H);
            mapSize=Software?1024:4096;
            P shadow=Texture(mapSize,mapSize,41,40);
            shadowRT=View(shadow,9);shadowTex=View(shadow,7);Release(ref shadow);
            shadowDepth=Depth(mapSize,mapSize);
            P nearMap=Texture(localSize,localSize,41,40);
            localRT=View(nearMap,9);localTex=View(nearMap,7);Release(ref nearMap);localDepth=Depth(localSize,localSize);
            // Reflections use one capped, single-sample target. The two water
            // levels are separated by the dam, so only the nearer one is needed.
            mirrorW=Math.Max(1,Math.Min(960,W/2));mirrorH=Math.Max(1,Math.Min(540,H/2));
            P mirror=Texture(mirrorW,mirrorH,87,40);
            try{mirrorRT=View(mirror,9);mirrorTex=View(mirror,7);}finally{Release(ref mirror);}
            mirrorDepth=Depth(mirrorW,mirrorH);
            int* state=stackalloc int[80];
            for(int i=0;i<80;i++)state[i]=0;
            state[0]=3;state[1]=1;state[6]=1;state[8]=1;
            raster=State(22,state);Op(43,raster);
            state[8]=0;state[0]=0x15;state[1]=1;state[2]=1;state[3]=1;state[5]=1;state[6]=1;
            ((float*)state)[12]=100;
            sampler=State(23,state);Slot(10,0,sampler);
            for(int i=0;i<80;i++)state[i]=0;
            state[2]=1;state[3]=2;state[4]=6;state[5]=1;state[6]=2;state[7]=6;state[8]=1;state[9]=15;
            blend=State(20,state);
            byte[] src;
            using(var s=new StreamReader(Asset("shader")))src=Encoding.UTF8.GetBytes(s.ReadToEnd());
            worldVS=Shader(src,"World",true,true);screenVS=Shader(src,"Screen",true);
            plumePS=Shader(src,"Plume");mainPS=Shader(src,"Shade");depthPS=Shader(src,"Depth");
            skyPS=Shader(src,"Sky");uiPS=Shader(src,"Overlay");
            rainVS=Shader(src,"Raindrops",true);rainPS=Shader(src,"Precipitation");
            Op(17,layout);
            ((delegate* unmanaged[Stdcall]<P,int,void>)Fn(ctx,24))(ctx,4);
            constant=MakeBuffer(208,4);Slot(7,0,constant);Slot(16,0,constant);
            dynamicBuf=MakeBuffer(capacity*sizeof(Vertex));
            using(var branch=ValleyPlants.Atlas()){
                P texture=Texture(1024,1024,87,8,levels:8);
                try{
                    byte[] bgra=PlantPixels.Read(branch);
                    for(int mip=0;mip<8;mip++){
                        int w=1024>>mip;
                        fixed(byte* bytes=bgra)Update(texture,(P)bytes,w*4,mip);
                        if(mip<7)bgra=PlantPixels.Shrink(bgra,w);
                    }
                    branchView=View(texture,7);Slot(8,4,branchView);
                }finally{Release(ref texture);}
            }
            using(var signs=DistrictArt.Build()){
                P texture=Texture(signs.Width,signs.Height,87,8);
                var bitmap=signs.LockBits(new Rectangle(0,0,signs.Width,signs.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                Update(texture,bitmap.Scan0,bitmap.Stride);signs.UnlockBits(bitmap);
                signView=View(texture,7);Release(ref texture);Slot(8,5,signView);
            }
            var noise=new byte[256*256];new Random(713).NextBytes(noise);
            P nt=Texture(256,256,61,8);
            fixed(byte* data=noise)Update(nt,(P)data,256);
            noiseView=View(nt,7);Release(ref nt);Slot(8,2,noiseView);
        } catch {Dispose();throw;}
    }
    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(P adapter,int type,P module,uint flags,P levels,uint count,uint sdk,out P device,out int level,out P ctx);
    V footL,footR,axisL,axisR;
    void Params(Camera cam,float pass,float t){
        float* values=stackalloc float[52]{
            cam.eye.x,cam.eye.y,cam.eye.z,pass,cam.right.x,cam.right.y,cam.right.z,cam.tan*cam.aspect,
            cam.up.x,cam.up.y,cam.up.z,cam.tan,cam.dir.x,cam.dir.y,cam.dir.z,t,1f/mapSize,W,H,large?1+weather:0,
            footL.x,footL.y,footL.z,MirrorPlane,footR.x,footR.y,footR.z,mirrorFade,
            wetCamera.eye.x,wetCamera.eye.y,wetCamera.eye.z,0,
            wetCamera.right.x,wetCamera.right.y,wetCamera.right.z,wetCamera.tan*wetCamera.aspect,
            wetCamera.up.x,wetCamera.up.y,wetCamera.up.z,wetCamera.tan,
            wetCamera.dir.x,wetCamera.dir.y,wetCamera.dir.z,0,
            axisL.x,axisL.y,axisL.z,0,axisR.x,axisR.y,axisR.z,0};
        Upload(constant,values,208);
    }
    Mesh loaded;
    bool large;
    int weather;
    public void SetWorld(Forge.Port arena,int conditions){
        if(weather!=conditions)wetCached=false;
        weather=conditions;
        Mesh mesh=arena.map;bool expanded=arena.dam;
        if(loaded==mesh && worldSeed==arena.generation)return;
        worldSeed=arena.generation;
        loaded=mesh;large=expanded;MakeBounds(mesh);
        coverReady=false;wetCached=false;
        Slot(8,8,P.Zero);Release(ref coverView);
        if(large){
            Release(ref boardView);
            using(var sheet=RouteBoards.Make(arena)){
                P signsTexture=Texture(sheet.Width,sheet.Height,87,8);
                try{
                    var data=sheet.LockBits(new Rectangle(0,0,sheet.Width,sheet.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                    try{Update(signsTexture,data.Scan0,data.Stride);}finally{sheet.UnlockBits(data);}
                    boardView=View(signsTexture,7);Slot(8,9,boardView);
                }finally{Release(ref signsTexture);}
            }
            Slot(8,10,P.Zero);Release(ref levelView);
            P rooms=Texture(Forge.Port.IndoorWidth,Forge.Port.IndoorHeight,28,8);
            try{
                fixed(byte* data=arena.indoor)Update(rooms,(P)data,4*Forge.Port.IndoorWidth);
                levelView=View(rooms,7);Slot(8,10,levelView);
            }finally{Release(ref rooms);}
            Release(ref fieldView);
            const int size=Forge.Port.FieldSize;
            P texture=Texture(size,size,28,8);
            fixed(byte* data=arena.field)Update(texture,(P)data,4*size);
            fieldView=View(texture,7);Release(ref texture);Slot(8,6,fieldView);
        }
        Release(ref world);nWorld=mesh.count;world=MakeBuffer(nWorld*sizeof(Vertex));
        fixed(Vertex* data=mesh.v)Upload(world,data,nWorld*sizeof(Vertex));
        Slot(8,1,P.Zero);Targets(shadowRT,shadowDepth,mapSize,mapSize);
        float* color=stackalloc float[4]{1,1,1,1};
        ((delegate* unmanaged[Stdcall]<P,P,float*,void>)Fn(ctx,50))(ctx,shadowRT,color);
        Params(default,1,0);Bind(world);Draw(worldVS,depthPS,nWorld);
    }
    // Orthographic height buffer for rain. Build once on first use for each
    // static layout, including gate roofs, upper floors, shelters and heights.
    void RainCover(){
        if(!Showers || coverReady)return;
        P target=P.Zero,d=P.Zero,tex=Texture(CoverSize,CoverSize,41,40);
        try{
            target=View(tex,9);d=Depth(CoverSize,CoverSize);
            Targets(target,d,CoverSize,CoverSize);
            float* color=stackalloc float[4]{1,1,1,1};
            ((delegate* unmanaged[Stdcall]<P,P,float*,void>)Fn(ctx,50))(ctx,target,color);
            Params(default,5,0);Bind(world);Draw(worldVS,depthPS,nWorld);
            Targets(P.Zero,P.Zero,W,H);
            coverView=View(tex,7);Slot(8,8,coverView);
            coverReady=true;CoverBuilds++;
        }finally{Release(ref target);Release(ref d);Release(ref tex);}
    }
    internal float[] CheckRainCover(params V[] points){
        if(!coverReady)throw new InvalidOperationException("No rain cover");
        var heights=new float[points.Length];
        P tex=P.Zero,read=Texture(CoverSize,CoverSize,41,0,true);
        try{
            ((delegate* unmanaged[Stdcall]<P,out P,void>)Fn(coverView,7))(coverView,out tex);
            ((delegate* unmanaged[Stdcall]<P,P,P,void>)Fn(ctx,47))(ctx,read,tex);
            Map mapped=Lock(read,1);
            try{
                for(int i=0;i<points.Length;i++){
                    int x=(int)((points[i].x+384)*CoverSize/768);
                    int y=(int)((points[i].z+544)*CoverSize/768);
                    if(x<0||y<0||x>=CoverSize||y>=CoverSize)throw new ArgumentOutOfRangeException();
                    heights[i]=56-64*((float*)((byte*)mapped.data+y*mapped.pitch))[x];
                }
            }finally{Unlock(read);}
        }finally{Release(ref read);Release(ref tex);}
        return heights;
    }
    internal static Camera Reflect(Camera view,float water){
        view.eye.y=2*water-view.eye.y;
        view.dir.y=-view.dir.y;view.up.y=-view.up.y;view.right.y=-view.right.y;
        return view;
    }
    void WaterView(Camera cam,float t){
        MirrorPlane=-100;mirrorFade=0;
        if(!large || Software)return;
        bool lake=cam.eye.z>151 && cam.eye.y>Forge.Port.BasinLevel;
        float level=lake?Forge.Port.BasinLevel:Forge.Port.CanalLevel;
        float shore=lake?192:22;
        float dx=Math.Max(Math.Abs(cam.eye.x)-(lake?390:11),0);
        float dz=Math.Max(Math.Max(shore-cam.eye.z,cam.eye.z-(lake?374:154)),0);
        float height=cam.eye.y-level;
        if(height<.015f)return;
        float distance=(float)Math.Sqrt(dx*dx+dz*dz+height*height);
        if(distance>63)return;
        // AABB against the four side planes, with a small margin for the ripples.
        V centre=new V(0,level,lake?283:88)-cam.eye;
        bool Outside(V n)=>V.Dot(n,centre)+Math.Abs(n.x)*(lake?390:11)+Math.Abs(n.z)*(lake?91:66)<-1;
        V vertical=cam.dir*cam.tan,horizontal=vertical*cam.aspect;
        float stretchZ=(Math.Abs(cam.up.z)+Math.Abs(cam.right.z)*cam.aspect)*cam.tan;
        float stretchX=(Math.Abs(cam.up.x)+Math.Abs(cam.right.x)*cam.aspect)*cam.tan;
        if((cam.eye.z<shore&&cam.dir.z+stretchZ<=0)||
           (cam.eye.z>(lake?374:154)&&cam.dir.z-stretchZ>=0)||
           (dx>0&&cam.dir.x*Math.Sign(cam.eye.x)>=stretchX))return;
        if(Outside(cam.dir)||Outside(horizontal+cam.right)||Outside(horizontal-cam.right)||
           Outside(vertical+cam.up)||Outside(vertical-cam.up))return;
        MirrorPlane=level;mirrorFade=Math.Min(1,(63-distance)/24);
    }
    void ReflectScene(Camera cam,float t){
        WaterView(cam,t);
        if(mirrorFade>0)wetCached=false;
        if(mirrorFade<=0 && Showers && !Software){
            float ground=cam.eye.z>154?Forge.Port.Deck:0;
            float above=cam.eye.y-ground;
            if(above>.1f && above<16 && cam.dir.y<cam.tan){
                // Reuse the water target on wet roads. Never do two mirror
                // renders in a frame and never sample it from its own pass.
                MirrorPlane=ground+.042f;
                mirrorFade=Math.Min(1,(16-above)/10);
                // Reproject a recent reflection onto its plane when the
                // camera barely moved. Raindrops still advance every frame.
                if(wetCached && wetElevation==MirrorPlane && t>=wetTime && t-wetTime<.096f &&
                   (wetCamera.eye-cam.eye).Length<.178f && V.Dot(wetCamera.dir,cam.dir)>.99965f &&
                   Math.Abs(cam.tan-wetCamera.tan)<.006f)return;
                wetCamera=cam;wetTime=t;wetElevation=MirrorPlane;wetCached=true;RoadPasses++;
            }
        }
        if(mirrorFade<=0)return;
        Camera reflected=Reflect(cam,MirrorPlane);
        Slot(8,7,P.Zero);Targets(mirrorRT,mirrorDepth,mirrorW,mirrorH);
        Params(reflected,4,t);Draw(screenVS,skyPS,3);
        Bind(world);DrawVisible(reflected,wetCached);
    }
    public void Scene(Camera cam,Mesh moving,int firstHand,float t,int smoke=0){
        footL=moving.leftFoot.y< -90?moving.leftFoot:moving.printL;
        footR=moving.rightFoot.y< -90?moving.rightFoot:moving.printR;
        axisL=moving.axisL;axisR=moving.axisR;
        if(moving.count>capacity){
            capacity=moving.count+65536;
            Release(ref dynamicBuf);dynamicBuf=MakeBuffer(capacity*sizeof(Vertex));
        }
        fixed(Vertex* ptr=moving.v)Upload(dynamicBuf,ptr,moving.count*sizeof(Vertex));
        Slot(8,3,P.Zero);Targets(localRT,localDepth,localSize,localSize);
        float* color=stackalloc float[4]{1,1,1,1};
        ((delegate* unmanaged[Stdcall]<P,P,float*,void>)Fn(ctx,50))(ctx,localRT,color);
        if(firstHand>smoke){Params(cam,3,t);Bind(dynamicBuf);Draw(worldVS,depthPS,firstHand-smoke);}
        Targets(P.Zero,P.Zero,W,H);Slot(8,1,shadowTex);Slot(8,3,localTex);
        RainCover();
        ReflectScene(cam,t);
        Targets(msView==P.Zero?rt:msView,depth,W,H);
        Slot(8,7,mirrorFade>0?mirrorTex:P.Zero);
        Params(cam,0,t);Draw(screenVS,skyPS,3);
        Bind(world);DrawVisible(cam);
        Bind(dynamicBuf);
        if(firstHand>smoke)Draw(worldVS,mainPS,firstHand-smoke);
        if(smoke>0){Blend(blend);Draw(worldVS,plumePS,smoke,firstHand-smoke);Blend(P.Zero);}
        if(Showers){
            // Last world-space layer. The HUD and first-person models stay sharp.
            Blend(blend);Draw(rainVS,rainPS,6*(Software?2048:10240));Blend(P.Zero);
        }
        if(moving.count>firstHand){
            Clear(depth);Params(cam,2,t);Draw(worldVS,mainPS,moving.count-firstHand,firstHand);
        }
        if(msView!=P.Zero){
            Targets(P.Zero,P.Zero,W,H);
            ((delegate* unmanaged[Stdcall]<P,P,int,P,int,int,void>)Fn(ctx,57))(ctx,back,0,msTarget,0,87);
        }
    }
    public void Composite(Bitmap hud,bool changed,bool opaque,bool sync){
        if(uw!=hud.Width||uh!=hud.Height){
            Release(ref uiView);Release(ref uiTex);
            uw=hud.Width;uh=hud.Height;uiTex=Texture(uw,uh,87,8);uiView=View(uiTex,7);changed=true;
        }
        if(changed){
            BitmapData b=hud.LockBits(new Rectangle(0,0,uw,uh),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            Update(uiTex,b.Scan0,b.Stride);hud.UnlockBits(b);
        }
        Targets(rt,P.Zero,W,H);Slot(8,0,uiView);
        if(!opaque)Blend(blend);
        Draw(screenVS,uiPS,3);Blend(P.Zero);
        if(swap!=P.Zero)Check(((delegate* unmanaged[Stdcall]<P,int,int,int>)Fn(swap,8))(swap,sync?1:0,0));
    }
    public void Save(string path){
        P read=Texture(W,H,87,0,true);
        ((delegate* unmanaged[Stdcall]<P,P,P,void>)Fn(ctx,47))(ctx,read,back);
        Map m=Lock(read,1);
        using(var bmp=new Bitmap(W,H,m.pitch,PixelFormat.Format32bppRgb,m.data))bmp.Save(path,ImageFormat.Png);
        Unlock(read);Release(ref read);
    }
    public void Dispose(){
        if(ctx!=P.Zero)((delegate* unmanaged[Stdcall]<P,void>)Fn(ctx,110))(ctx);
        Release(ref uiView);Release(ref uiTex);Release(ref noiseView);
        Release(ref world);Release(ref dynamicBuf);Release(ref constant);
        Release(ref screenVS);Release(ref worldVS);Release(ref mainPS);Release(ref depthPS);Release(ref skyPS);Release(ref uiPS);
        Release(ref sampler);Release(ref raster);Release(ref blend);Release(ref layout);
        Release(ref mirrorRT);Release(ref mirrorTex);Release(ref mirrorDepth);
        Release(ref plumePS);Release(ref rainVS);Release(ref rainPS);Release(ref coverView);Release(ref boardView);
        Release(ref levelView);Release(ref fieldView);Release(ref signView);Release(ref branchView);Release(ref localRT);Release(ref localTex);Release(ref localDepth);
        Release(ref shadowRT);Release(ref shadowTex);Release(ref shadowDepth);Release(ref msView);Release(ref msTarget);Release(ref rt);Release(ref depth);Release(ref back);
        Release(ref ctx);Release(ref swap);Release(ref dev);
    }
}
}
