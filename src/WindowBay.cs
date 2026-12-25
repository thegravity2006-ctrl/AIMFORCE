using System;
using System.Collections.Generic;
namespace Forge {
partial class Port {
    internal readonly List<WindowBay> windowBays=new List<WindowBay>(240);
    // Static components are present at every distance. The same placement
    // drives obstacles, lighting and the smaller, reusable equipment meshes.
    void AddWindowBay(Pavilion b,int level,int q,bool supply){
        var bay=new WindowBay(b,level,q,supply);
        windowBays.Add(bay);
        var p=bay.at;
        if(bay.code==0){
            V monitor=bay.island-bay.along*.932f+V.Y*1.401f+bay.face*.476f;
            Barrier(monitor.x,monitor.y,monitor.z,.094f,.302f,.431f);
        }
        if(bay.code==4){
            V lamp=bay.island+V.Y*1.684f+bay.face*.069f;
            Barrier(lamp.x,lamp.y,lamp.z,.317f,.076f,2.16f);
        }
        float plinth=bay.Base;
        int body=bay.Body;
        Barrier(p.x,p.y+bay.Height*.5f,p.z,2.54f,bay.Height,.738f);
        map.Box(p.x,p.y+plinth*.5f,p.z,2.54f,plinth,.738f,body,bay.code==5?55:2);
        if(bay.code>0){
            V back=p-bay.forward*.319f;
            map.Box(back.x,p.y+(plinth+bay.Height)*.5f,back.z,2.51f,bay.Height-plinth,.085f,0x2e4143);
            for(int s=-1;s<=1;s+=2){
                map.Box(p.x+s*1.229f,p.y+(plinth+bay.Height)*.5f,p.z,.078f,bay.Height-plinth,.73f,body,2);
            }
        }
        // Installation rails and the matching light pool run parallel to
        // the work surface, rather than through the central equipment island.
        V rail=p+V.Y*2.674f+bay.forward*.439f;
        map.Box(rail.x,rail.y,rail.z,2.509f,.094f,.223f,0x293b3e,2);
        CeilingLamp(rail-V.Y*.048f,2.389f,.202f,true,bay.Warm?0xffce83:0xb6e4ef);
        // Recessed anti-fatigue mat on the working side of each bay.
        var floor=p+V.Y*.029f+bay.forward*.877f;
        InteriorFace(floor,bay.right*1.266f,bay.forward*.439f,V.Y,bay.code==0?0x537672:0x394346,61);
    }
    public void DrawWindowBays(Mesh m,Camera camera){
        bool Visible(V point,float limit){
            V delta=point+V.Y*1.21f-camera.eye;
            if(Math.Abs(delta.y)>9.1f||V.Dot(delta,delta)>limit*limit)return false;
            float depth=V.Dot(delta,camera.dir);
            if(depth< -2.16f)return false;
            float span=(Math.Max(0,depth)+2.16f)*camera.tan;
            return Math.Abs(V.Dot(delta,camera.right))<=span*camera.aspect+2.16f&&
                   Math.Abs(V.Dot(delta,camera.up))<=span+2.16f;
        }
        foreach(var bay in windowBays){
            if(Visible(bay.at,38))m.Model(bay.Detail,bay.at,bay.right,V.Y,bay.forward,1);
            if(Visible(bay.island,23))m.Model(bay.Gear,bay.island,bay.along,V.Y,bay.face,1);
        }
    }
}
partial struct WindowBay {
    public readonly V at,forward,right,island,along,face;
    public readonly int code,floor,building;
    public readonly bool supply;
    public WindowBay(Pavilion b,int level,int q,bool stocked){
        building=b.index;floor=level;code=b.Fitting(level);supply=stocked;
        float offset=b.Upper?.12f:.353f;
        float x=-4.16f+offset*(stocked?1:-1);
        at=b.P(x,level*Pavilion.Rise,q*(b.D-.70f));
        forward=V.Z*(-q);right=V.X*(-q);
        island=b.P(-b.W+1.51f,level*Pavilion.Rise,q*(b.D+(b.Upper?4.5f:5.32f))*.5f);
        along=V.Z*q;face=V.X*b.sign;
    }
    static readonly float[] plinth={.896f,.18f,.171f,.876f,.468f,.411f};
    static readonly float[] top={.948f,2.084f,2.164f,1.936f,2.169f,2.161f};
    static readonly int[] body={0x78a9a4,0x58646a,0x2b414b,0xb98537,0x588078,0x6a5442};
    public float Height=>top[code];
    public float Base=>plinth[code];
    public int Body=>body[code];
    public bool Warm=>code==1||code==3||code==5;
    static readonly Vertex[][] forms=new Vertex[12][];
    public Vertex[] Detail {
        get{
            int id=code*2+(supply?1:0);
            return forms[id]??(forms[id]=Build(code,supply));
        }
    }
    // Local +Z is the service side. No gameplay RNG is consumed by dressing.
    static Vertex[] Build(int kind,bool full){
        var m=new Mesh();
        const int ink=0x1a292f,steel=0x697a7b,rim=0xb5bfba,wood=0x97694c,
            paper=0xeee6cf,amber=0xf39a3e,teal=0x49caba,ruby=0xbb4231;
        float flip=full?-1:1;
        float high=top[kind];
        V P(float x,float y,float z)=>new V(x,y,z);
        void Box(float x,float h,float z,float width,float height,float d,int c,int mat=2){
            m.Box(x,h,z,width,height,d,c,mat);
        }
        void Panel(float x,float h,float z,float w,float d,int c,int mat){
            int start=m.count;
            m.Face(P(x,h,z),V.X*(w*.5f),V.Y*(d*.5f),V.Z,c,mat);
            for(int i=start;i<m.count;i++){
                V pt=m.v[i].p;
                m.v[i].u=.5f+(pt.x-x)/w;m.v[i].v=.5f+(pt.y-h)/d;
            }
        }
        void Cord(V a,V b,float sag,int tint,float size){
            V last=a;
            for(int i=1;i<=9;i++){
                float u=i/9f;
                V pt=a+(b-a)*u-V.Y*(sag*4*u*(1-u))+V.Z*(.068f*(float)Math.Sin(u*Math.PI));
                m.Line(last,pt,size,tint,8);last=pt;
            }
        }
        void Shelf(float at,int colour){
            Box(0,at-.027f,.026f,2.42f,.054f,.684f,colour,kind==5?55:2);
            Box(0,at-.037f,.367f,2.428f,.063f,.024f,kind==1?0xc47034:colour);
        }
        void Lamp(float x,float h,float z,float w,int c){
            Box(x,h,z,w,.045f,.093f,ink);
            Box(x,h-.026f,z,w-.078f,.014f,.08f,c,4);
        }
        void Drawer(float x,float y,float z,float width,float height,int c){
            Box(x,y,z,width,height,.037f,c);
            Box(x,y+height*.21f,z+.024f,width*.49f,.062f,.021f,ink);
            Box(x,y+height*.21f+.018f,z+.049f,width*.47f,.029f,.045f,rim);
            Panel(x-width*.27f,y-height*.222f,z+.021f,.132f,.063f,paper,63);
        }
        void Tin(float x,float y,float z,float d,float h,int c){
            // Faceted round bottle with shoulders, threaded cap, label.
            V at=P(x,y,z);int n=10;
            for(int j=0;j<n;j++){
                float a=j*6.2831853f/n,b=(j+1)*6.2831853f/n;
                V u=P((float)Math.Cos(a),0,(float)Math.Sin(a)),v=P((float)Math.Cos(b),0,(float)Math.Sin(b));
                V normal=(u+v).Unit;
                V p=at+u*d,q=at+v*d,l=p+V.Y*h,r=q+V.Y*h;
                m.Tri(p,q,r,normal,c,2);m.Tri(p,r,l,normal,c,2);
                V neck=at+V.Y*(h+.038f);
                m.Tri(l,r,neck+v*(d*.44f),normal,c,2);
                m.Tri(l,neck+v*(d*.44f),neck+u*(d*.44f),normal,c,2);
            }
            Box(x,y+h+.046f,z,d,.041f,d,ink);
            Panel(x,y+h*.54f,z+d+.001f,d*1.25f,.075f,paper,63);
        }
        void Carton(float x,float y,float z,float width,float h,float depth,int c){
            Box(x,y+h*.5f,z,width,h,depth,c,8);
            Box(x-width*.17f,y+h*.5f,z,width*.119f,h+.007f,depth+.01f,0xc8ac77);
            Panel(x+width*.16f,y+h*.58f,z+depth*.5f+.002f,width*.37f,h*.47f,paper,63);
            Box(x,y+h+.003f,z,width*.982f,.004f,.013f,0x583e2a);
        }
        // Adjustable brackets end on the light rail rather than the window.
        for(int side=-1;side<=1;side+=2){
            Box(side*1.047f,2.862f,.44f,.027f,.32f,.037f,steel);
            Box(side*1.047f,3.02f,.44f,.134f,.039f,.114f,ink);
        }
        Box(0,.073f,.373f,2.406f,.117f,.027f,ink);
        if(kind!=0)Shelf(high,body[kind]);
        if(kind==0){
            // Sterile wash station, two basins, mixer necks, dispensers.
            Box(0,.913f,0,2.63f,.072f,.81f,0xd2dad3);
            Box(0,1.056f,-.316f,2.55f,.254f,.064f,steel);
            for(int s=-1;s<=1;s+=2){
                float x=.514f*s;
                Box(x,.951f,0,.704f,.014f,.47f,0x77898a);
                Box(x,.958f,0,.631f,.007f,.409f,0x344647);
                m.Disc(P(x,.964f,0),V.Y,.063f,rim,2,12,.026f);
                for(int j=-1;j<=1;j+=2){
                    Box(x+j*.345f,.965f,0,.022f,.021f,.48f,rim);
                    Box(x,.965f,j*.227f,.68f,.021f,.021f,rim);
                    Drawer(.618f*s,.348f+(j==1?.383f:0),.386f,1.192f,.35f,0x709691);
                }
                m.Line(P(x,.963f,-.252f),P(x,1.20f,-.252f),.024f,rim);
                V old=P(x,1.2f,-.252f);
                for(int j=1;j<=9;j++){
                    float a=j*.349066f;
                    V next=P(x,1.20f+.117f*(float)Math.Sin(a),-.135f-.117f*(float)Math.Cos(a));
                    m.Line(old,next,.019f,rim);old=next;
                }
                Box(x,1.185f,-.018f,.053f,.064f,.053f,ink);
                for(int i=0;i<2;i++){
                    float k=x+(2*i-1)*.168f;
                    Box(k,.996f,-.244f,.047f,.087f,.044f,rim);
                    Box(k,1.05f,-.241f,.09f,.026f,.036f,i==0?0x3c88b7:ruby);
                }
            }
            for(int i=0;i<(full?4:2);i++)
                Tin(1.026f*flip,.951f,-.17f+.118f*i,.055f,.163f+.037f*(i%2),i%2==0?0xa28152:0xa1c2bb);
            Box(-1.046f*flip,1.024f,.016f,.284f,.15f,.27f,0x598aaa);
            Box(-1.046f*flip,1.101f,.016f,.161f,.009f,.115f,ink);
            m.Line(P(-1.046f*flip,1.103f,.012f),P(-1.012f*flip,1.197f,.032f),.041f,paper,8);
        }else if(kind==1){
            // Staggered cargo bins and the empty slots of a picking rack.
            for(int i=0;i<4;i++){
                float h=.18f+i*.47f;
                if(i>0)Shelf(h,steel);
                for(int j=-1;j<=1;j++){
                    if(!full&&(i+j+1)%3==0)continue;
                    float x=(j*.765f+.032f*(float)Math.Sin(17*i+j*2.6f))*flip;
                    Carton(x,h,.012f+.056f*(float)Math.Cos(i*12.9+j*4),.59f+.039f*((2*j+i+3)%3),.245f+.062f*((j+i+2)%3),.501f,(i+j)%2==0?0x87603d:0xa47e50);
                    Panel(x,h-.034f,.381f,.257f,.053f,paper,63);
                }
            }
            for(int side=-1;side<=1;side+=2){
                Box(1.216f*side,1.119f,.372f,.093f,1.982f,.083f,0x365266);
                for(int k=0;k<20;k++)Box(1.216f*side,.224f+.094f*k,.415f,.032f,.051f,.007f,ink);
            }
        }else if(kind==2){
            // Patch bays with independent port banks, removable units and leads.
            for(int i=-1;i<=1;i++){
                float x=i*.789f;
                Box(x,1.106f,.024f,.756f,1.88f,.627f,ink);
                for(int side=-1;side<=1;side+=2)
                    Box(x+.361f*side,1.112f,.332f,.041f,1.923f,.053f,steel);
                for(int j=0;j<9;j++){
                    if(!full&&(i+j*3+9)%7==0)continue;
                    float h=.31f+.195f*j;
                    Box(x,h,.351f,.688f,.168f,.043f,j%3==0?0x536571:0x304049);
                    Panel(x,h,.374f,.646f,.148f,j%3==0?0x546773:0x21303b,64);
                    for(int k=-1;k<=1;k+=2)Box(x+.308f*k,h,.384f,.023f,.101f,.038f,rim);
                }
                Panel(x,2.028f,.34f,.312f,.052f,paper,63);
                for(int j=0;j<4;j++){
                    float a=x-.21f+.051f*j+.055f*(i+1);
                    Cord(P(a,1.87f,.391f),P(x+.151f+.024f*j,1.482f+.195f*i,.39f),.13f+.077f*j+.077f*i,
                        ((j+i+1)%3==0?amber:(j+i+1)%3==1?teal:0x476f92),.0069f);
                }
            }
        }else if(kind==3){
            // Maintenance bench. A perforated board holds a graduated wrench
            // set, screwdrivers and a cable. A vice is bolted to the worktop.
            for(int j=-1;j<=1;j++)for(int row=0;row<3;row++)
                Drawer(.783f*j,.247f+.239f*row,.382f,.746f,.217f,0xad7b37);
            Box(0,.909f,0,2.461f,.076f,.77f,wood,55);
            Panel(0,1.416f,-.271f,2.332f,.886f,0x516066,65);
            for(int j=0;j<8;j++){
                float x=flip*(-1.02f+j*.125f),y=1.732f,r=.051f-j*.0023f;
                m.Disc(P(x,y,-.238f),V.Z,r,rim,2,12,r*.56f);
                Box(x,y-.142f+j*.008f,-.239f,.031f,.219f-j*.015f,.014f,rim);
                Box(x,y-.255f+j*.016f,-.239f,.073f,.045f,.019f,rim);
            }
            for(int j=0;j<5;j++){
                float x=flip*(.023f+j*.082f);
                Box(x,1.597f,-.236f,.021f,.289f,.021f,rim);
                Box(x,1.39f,-.23f,.043f,.16f,.045f,j%2==0?ruby:amber);
            }
            for(int j=0;j<4;j++){
                float r=.242f-j*.026f;
                m.Disc(P(.771f*flip,1.51f,-.226f),V.Z,r,0xbf5628,8,24,r-.022f);
            }
            float vice=flip*-.726f;
            Box(vice,1.003f,.131f,.501f,.119f,.277f,ink);
            for(int j=-1;j<=1;j+=2){
                Box(vice+.121f*j,1.097f,.14f,.164f,.174f,.232f,0x526e85);
                Box(vice+.121f*j,1.2f,.14f,.161f,.042f,.241f,steel);
            }
            m.Line(P(vice-.344f,1.083f,.136f),P(vice+.253f,1.083f,.136f),.018f,rim);
            Lamp(0,1.84f,.192f,2.11f,0xffd486);
            Tin(.974f*flip,.95f,.12f,.095f,.207f,ruby);
        }else if(kind==4){
            // Two irrigated tiers of seedlings in labelled plugs.
            for(int row=0;row<2;row++){
                float h=.47f+row*.791f;
                if(row==1)Shelf(h,steel);
                Lamp(0,h+.702f,.264f,2.281f,0xa3f2da);
                Box(0,h+.044f,0,2.239f,.088f,.58f,0x334a43);
                for(int j=0;j<11;j++){
                    float x=(j-5)*.194f;
                    if(!full&&(row+j)%4==0)continue;
                    Box(x,h+.16f,.03f,.169f,.145f,.173f,0x935c3c,8);
                    Panel(x,h+.154f,.121f,.095f,.065f,paper,63);
                    V root=P(x,h+.23f,.03f);
                    float height=.123f+.049f*((j*3+row)%5);
                    m.Line(root,root+V.Y*height,.007f,0x446131,8);
                    for(int k=0;k<7;k++){
                        float a=k*2.4f+j;
                        V baseLeaf=root+V.Y*(height*(.26f+k*.119f));
                        V dir=P((float)Math.Cos(a),0,(float)Math.Sin(a));
                        V mid=baseLeaf+dir*.063f+V.Y*.049f,wing=V.Cross(V.Y,dir)*.036f;
                        V tip=baseLeaf+dir*.122f+V.Y*.075f;
                        int tint=k%2==0?0x6e9b4a:0x90ac5c;
                        m.Tri(baseLeaf,mid-wing,tip,V.Y,tint,8);m.Tri(baseLeaf,tip,mid+wing,V.Y,tint,8);
                    }
                }
            }
            for(int side=-1;side<=1;side+=2)
                Box(side*1.124f,1.219f,.244f,.027f,1.66f,.028f,teal);
        }else{
            // Tall folders with linen spines, punched rings and index cards.
            int[] fabric={0x864e3f,0x536c64,0x50616c,0xafa178,0x755a46,0x45525d};
            for(int row=0;row<4;row++){
                float h=.413f+row*.426f;
                if(row>0)Shelf(h,wood);
                for(int j=0;j<20;j++){
                    if(!full&&(j+row*3)%13<3)continue;
                    float x=(j-9.5f)*.114f;
                    float size=.314f+.014f*((7*j+row)%5);
                    float front=.223f+.041f*(float)Math.Cos(j*7.37f);
                    int col=fabric[((j/4)+row+(full?1:0))%6];
                    Box(x,h+size*.5f,front-.173f,.105f,size,.346f,col,8);
                    Panel(x,h+size*.5f,front+.001f,.104f,size,col,66);
                }
            }
            Box(0,1.242f,.228f,.054f,1.687f,.248f,wood,55);
        }
        var mesh=new Vertex[m.count];
        Array.Copy(m.v,mesh,m.count);return mesh;
    }
}
}
