using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Forge {
sealed partial class Lineway {
    public int number;
    public string Code=>"L"+number.ToString("00");
    public string Heading(bool back){
        V d=back?a-b:b-a;
        int octant=((int)Math.Round(Math.Atan2(d.x,d.z)*4/Math.PI)+8)%8;
        return new[]{"N","NE","E","SE","S","SW","W","NW"}[octant];
    }
    public string Destination(Port port,bool back)=>port.District(back?a:b);
}

// Station identity is shared by signs and the tactical map. The name at
// either end is resolved only after this run's camps have been placed.
static class RouteBoards {
    public const int W=1024,H=2080;
    public static Bitmap Make(Port port){
        var page=new Bitmap(W,H,PixelFormat.Format32bppArgb);
        using(var g=Graphics.FromImage(page))
        using(var title=new Font("Microsoft YaHei UI",45,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var large=new Font("Bahnschrift",79,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var detail=new Font("Bahnschrift",31,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var small=new Font("Microsoft YaHei UI",22,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var navy=new SolidBrush(Color.FromArgb(12,30,42)))
        using(var warm=new SolidBrush(Color.FromArgb(255,192,89)))
        using(var mint=new SolidBrush(Color.FromArgb(111,234,217)))
        using(var white=new SolidBrush(Color.FromArgb(241,251,245)))
        using(var border=new Pen(Color.FromArgb(71,127,140),3))
        using(var centre=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.Clear(navy.Color);
            foreach(var line in port.routes)for(int j=0;j<2;j++){
                bool back=j==1;
                g.ResetTransform();g.TranslateTransform(j*512,(line.number-1)*160);
                g.DrawRectangle(border,5,5,501,149);
                g.FillRectangle(mint,12,12,149,136);
                g.DrawString(line.Code,large,navy,86,65,centre);
                g.DrawString("滑   索",small,navy,86,124,centre);
                g.DrawString(line.Destination(port,back),title,white,172,14);
                g.DrawLine(border,182,85,486,85);
                g.DrawString(line.Heading(back)+"   /   "+(int)line.length+" m",detail,warm,178,98);
                for(int k=0;k<3;k++){
                    int x=420+23*k;
                    g.FillPolygon(mint,new[]{new Point(x,100),new Point(x+12,100),new Point(x+24,116),new Point(x+12,132),new Point(x,132),new Point(x+12,116)});
                }
            }
        }
        return page;
    }
}
partial class Port {
    public int vaneCount;
    void StationPanel(V p,V side,V face,Lineway r,bool reverse){
        int row=r.number-1;
        for(int s=-1;s<=1;s+=2){
            V n=face*s,q=p+n*.376f;
            V u=V.Cross(n,V.Y)*1.474f;
            map.Face(q,u,V.Y*.452f,n,0xffffff,37);
            for(int k=map.count-6;k<map.count;k++){
                V d=map.v[k].p-q;
                map.v[k].u=(reverse?.5f:0)+(V.Dot(d,u)>0?.499f:.001f);
                map.v[k].v=(row*160+(d.y>0?1:159))/(float)RouteBoards.H;
            }
            map.Block(p+n*.079f+V.Y*.537f,side*1.62f,V.Y*.059f,face*.49f,Steel,2);
            map.Block(p+n*.485f+V.Y*.464f,side*1.41f,V.Y*.024f,face*.042f,0xb0f5f3,4);
            map.Block(p+n*.373f-V.Y*.521f,side*1.51f,V.Y*.046f,face*.059f,Steel,2);
            for(int j=-1;j<=1;j+=2){
                map.Block(p+side*1.538f*j+n*.284f,side*.043f,V.Y*.487f,face*.111f,Painted,2);
                for(int k=-1;k<=1;k+=2)map.Disc(p+side*1.538f*j+n*.397f+V.Y*.343f*k,n,.027f,gray,2,6);
            }
        }
    }
    // Each station has a striped fabric sleeve on the downwind mast and
    // a three-cup rotor opposite. The boarding path between the pylons stays clear.
    void WindStation(V origin,V side){
        V flow=new V(.881f,0,.473f).Unit;
        if(V.Dot(flow,side)<0)side=side*-1;
        V edge=V.Cross(flow,V.Y);
        V axis=origin+side*4.61f+V.Y*6.64f;
        V hub=origin-side*4.28f+V.Y*5.651f;
        for(int s=-1;s<=1;s+=2){
            V top=s>0?axis:hub;
            V foot=top-V.Y*(s>0?1.237f:.941f);
            V from=origin+side*2.78f*s+V.Y*(foot.y-origin.y);
            map.Line(from,foot,.066f,Steel);
            map.Line(from-V.Y*.849f,foot,.051f,gray);
            Tube(foot-V.Y*.106f,top,.049f,Painted,8);
            Tube(foot-V.Y*.074f,foot+V.Y*.062f,.113f,gray,8);
            Tube(top-V.Y*.111f,top+V.Y*.104f,.097f,Steel,8);
            map.Box(top.x,top.y+.165f,top.z,.132f,.143f,.132f,0xffab53,4);
        }
        // The cut of the cloth is tapered. Vertex UVs are local to the
        // sleeve, so changing wind affects the far end while the mouth stays taut.
        const int bands=20,sides=14;
        V Radial(int k){
            double a=k*Math.PI*2/sides;
            return edge*(float)Math.Cos(a)+V.Y*(float)Math.Sin(a);
        }
        V Point(int k,int j){
            float v=j/(float)bands;
            return axis+flow*(.398f+2.61f*v)+Radial(k)*(.371f-.199f*v);
        }
        for(int k=0;k<sides;k++){
            V a=Radial(k),b=Radial(k+1),n=(a+b).Unit;
            map.Line(Point(k,0),Point(k+1,0),.017f,Steel);
            if(k%3==0)map.Line(axis,Point(k,0),.012f,gray);
            for(int j=0;j<bands;j++){
                int shade=j%8<4?0xe9671e:0xe9e2cd;
                map.Tri(Point(k,j),Point(k+1,j),Point(k,j+1),n,shade,38);
                map.Tri(Point(k,j+1),Point(k+1,j),Point(k+1,j+1),n,shade,38);
                for(int i=0;i<6;i++){
                    int v=map.count-6+i;
                    map.v[v].u=(j+(i==2||i==3||i==5?1:0))/(float)bands;
                    map.v[v].v=(k+(i==0||i==2||i==3?0:1))/(float)sides;
                }
            }
        }
        int start=map.count;
        for(int j=0;j<3;j++){
            V spoke=Polar(2.0943951f*j);
            V across=V.Cross(V.Y,spoke);
            V ctr=hub+spoke*.481f;
            map.Line(hub,ctr,.027f,ink);
            V Ring(int k)=>(V.Y*(float)Math.Sin(k*.62831853)+spoke*(float)Math.Cos(k*.62831853))*.162f;
            for(int k=0;k<10;k++){
                V a=Ring(k),b=Ring(k+1);
                V u=ctr+a,v=ctr+b;
                V c=ctr+a*.739f-across*.107f,d=ctr+b*.739f-across*.107f;
                V tip=ctr-across*.159f;
                V n=(a+b-across*.086f).Unit;
                map.Tri(u,v,d,n,0xd78538,39);map.Tri(u,d,c,n,0xd78538,39);
                map.Tri(c,d,tip,(n-across).Unit,0xa96632,39);
            }
        }
        for(int i=start;i<map.count;i++){
            map.v[i].u=hub.x;map.v[i].v=hub.z;map.v[i].mat=39;
        }
        vaneCount++;
    }
}
}
