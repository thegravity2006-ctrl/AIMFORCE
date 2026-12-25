using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
namespace Forge {
// Draw one branch texture at startup. Both depth passes sample its silhouette.
static class Canopy {
    public static Bitmap Build(){
        var image=new Bitmap(512,512,PixelFormat.Format32bppArgb);
        var rand=new Random(972);
        using(var g=Graphics.FromImage(image)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            void Limb(float x,float y,float dx,float dy,int level){
                float len=(float)Math.Sqrt(dx*dx+dy*dy),a=dx/len,b=dy/len;
                int tint=rand.Next(22)+level*13;
                using(var pen=new Pen(level==0?Color.FromArgb(77,65,49):Color.FromArgb(23+tint,37+tint,28+tint/2),level==0?7:level==1?4:2))
                    g.DrawLine(pen,x,y,x+dx,y+dy);
                int count=level==0?21:level==1?12:14;
                for(int i=0;i<count;i++){
                    float t=(i+(float)rand.NextDouble())/count;
                    for(int s=-1;s<=1;s+=2){
                        float run=(.54f+(float)rand.NextDouble()*.31f),side=(1-(float)rand.NextDouble()*.35f)*s;
                        float r=(.93f-t*.77f)*(level==0?231:level==1?79:28)*(.69f+rand.Next(40)*.01f);
                        float q=x+t*dx,p=y+t*dy,u=(a*run-b*side)*r,v=(b*run+a*side)*r;
                        if(level<2)Limb(q,p,u,v,level+1);
                        else {
                            int c=rand.Next(38)+(int)(47*t);
                            using(var pen=new Pen(Color.FromArgb(49+c,70+c,41+c/2),1.6f+rand.Next(20)*.12f))g.DrawLine(pen,q,p,q+u,p+v);
                        }
                    }
                }
            }
            Limb(255,507,1,-486,0);
        }
        return image;
    }
}
partial class Port {
    void Bough(V origin,V branch,V lateral,int color,int mat=11){
        V a=origin-lateral,b=origin+lateral,c=a+branch,d=b+branch;
        map.Tri(a,b,c,V.Y,color,mat);map.Tri(b,c,d,V.Y,color,mat);
        int j=map.count-6;
        float texels=512/Math.Max(.19f,Math.Min(branch.Length,lateral.Length*2));
        map.v[j].n=new V(0,1,texels);map.v[j+1].n=new V(1,1,texels);map.v[j+2].n=new V(0,0,texels);
        map.v[j+3].n=new V(1,1,texels);map.v[j+4].n=new V(0,0,texels);map.v[j+5].n=new V(1,0,texels);
    }
    void Pine(float x,float z,float h,Random rand,bool far=false,float baseY=0){
        float R()=> (float)rand.NextDouble();
        V p=new V(x,baseY,z);float rad=h*.018f;
        if(!far)Barrier(x,baseY+h*.35f,z,rad*2,h*.7f,rad*2);
        for(int j=0;j<8;j++){
            float a=j*.785398f;V n=new V((float)Math.Sin(a),0,(float)Math.Cos(a));
            V m=new V((float)Math.Sin(a+.785398f),0,(float)Math.Cos(a+.785398f));
            V q=p+V.Y*h*.94f;
            map.Tri(p+n*rad,p+m*rad,q+n*rad*.27f,n,0x554537,1);
            map.Tri(p+m*rad,q+n*rad*.27f,q+m*rad*.27f,n,0x514235,1);
        }
        float start=.15f+R()*.14f,twist=R()*6.28f;
        int layers=far?9:15;
        int tone=rand.Next(19);
        for(int k=0;k<layers;k++){
            float f=(float)k/layers;float height=start+(.98f-start)*f;
            int shade=tone+(int)(f*36);
            int col=(0x829084+shade*0x010101);
            for(int j=0;j<(far?5:7);j++){
                float angle=twist+k*2.37f+j*(far?1.2566f:.8976f)+R()*.37f;
                V dir=new V((float)Math.Cos(angle),0,(float)Math.Sin(angle)),side=V.Cross(V.Y,dir);
                float extent=h*(.242f-.206f*f)*(.7f+R()*.45f);
                V stem=p+V.Y*(h*(height+.035f*R()));
                V branch=dir*extent+V.Y*((-.28f+.46f*f+R()*.24f)*extent+h*.016f);
                Bough(stem,branch,side*extent*.63f+V.Y*(extent*(R()-.5f)*.42f),col);
                if(!far||j%2==0)Bough(stem,branch,side*extent*.17f+V.Y*extent*.43f,col);
            }
        }
        for(int j=0;j<3;j++)Bough(p+V.Y*h*.87f,V.Y*(h*.175f),new V((float)Math.Cos(j),0,(float)Math.Sin(j))*h*.069f,0xb9c6a3);
    }
    void Verge(float x,float z,float w,float d,Random r){
        float R()=>(float)r.NextDouble();
        map.Box(x,.035f,z,w,.068f,d,0x635d44,12);
        for(int s=-1;s<=1;s+=2){
            map.Box(x+s*w*.5f,.065f,z,.15f,.13f,d,0x948f82,1);
            map.Box(x,.065f,z+s*d*.5f,w,.13f,.15f,0x948f82,1);
        }
        for(int i=0;i<Math.Min(650,(int)(w*d*4.6f));i++){
            V root=new V(x+(R()-.5f)*(w-.26f),.066f,z+(R()-.5f)*(d-.26f));
            float size=.09f+R()*.29f;
            int col=0x68683a+r.Next(46)*0x010101;
            V a=new V(R()-.5f,0,R()-.5f).Unit;
            for(int j=-1;j<=1;j++){
                V tip=root+V.Y*size*(.46f+R()*.65f)+a*(size*j*.34f);
                if(j==0 || (j==1&&i%4==0)){
                    V rib=(a+V.Cross(a,V.Y)*j)*size*.59f;
                    Bough(root,tip-root,rib,col+0x242724,i%9==0?21:20);
                }
            }
        }
        for(int j=0;j<7;j++){
            V o=new V(x+(R()-.5f)*(w-1.4f),.07f,z+(R()-.5f)*(d-1.4f));
            float width=.37f+R()*.63f;
            for(int k=0;k<21;k++){
                float a=k*2.39996f;V n=new V((float)Math.Cos(a),0,(float)Math.Sin(a));
                Bough(o,(n*(R()*.85f)+V.Y*(R()*.61f+.18f))*width,V.Cross(n,V.Y)*.43f*width,0xc0bd83);
            }
        }
    }
    void Landscape(){
        var r=new Random(181);
        foreach(int s in new[]{-1,1}){
            for(int j=0;j<6;j++)Verge(s*29,25+j*23,7,8,r);
            Verge(s*32,-5,28,8,r);Verge(s*72,5,25,8,r);Verge(s*93,79,12,30,r);
            for(int i=0;i<6;i++)Pine(s*(22+i*4),-6+r.Next(3),r.Next(7,12),r);
            for(int i=0;i<6;i++)Pine(s*(62+i*4),4+r.Next(3),r.Next(7,13),r);
            for(int i=0;i<9;i++)Pine(s*r.Next(90,97),66+i*3,8+r.Next(8),r);
            for(int j=0;j<40;j++){
                float z=-490+j*16;
                for(int row=0;row<4;row++){
                    float gate=-468+120*row;
                    if(Math.Abs(z-gate)<6.5f)z=gate+(z>gate?8:-8);
                }
                Pine((337+r.Next(12))*s,z,r.Next(11,25),r);
            }
        }
        // Leave open water in the central basin. Stagger low islands to either
        // side so the tower reflections remain visible along the north railing.
        Islet(-92,242,29,12,4.3f,181);Islet(88,255,34,16,6.8f,257);
        Islet(-171,269,26,19,6.1f,689);Islet(199,237,18,9,3.29f,319);
        Islet(-261,251,44,16,8.62f,759);Islet(283,271,46,22,6.42f,81);
    }
}
}
