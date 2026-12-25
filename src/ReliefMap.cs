using System;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace Forge {
partial class Round {
    public static int MapFloor(float h)=>1+(int)Math.Round(Math.Max(0,h)/Pavilion.Rise);
    public static int CacheFloor(V position)=>MapFloor(position.y-(position.z>=154?Port.Deck:0));
    const int HighValue=1000;
    static int Worth(Find stock){
        if(stock.empty||stock.contents==null)return 0;
        int price=0;foreach(var item in stock.contents)price+=item.value;
        return price;
    }
    void UpdatePriority(Find stock){
        int i=Array.IndexOf(highlights,stock);
        if(i>=0&&Worth(stock)<HighValue)highlights[i]=null;
    }
    public Find PinnedCache{
        get{
            if(marked&&pinnedRoom==null)foreach(var f in highlights)if(f!=null&&!f.empty&&(f.at-waypoint).Length<.02f)return f;
            return null;
        }
    }
    public readonly Find[] highlights=new Find[3];
    void MarkImportant(){
        for(int j=0;j<featured.Length;j++){
            V p=port.camps[featured[j]].at;int highest=0;
            foreach(var f in loot){
                if(f.type==8||f.type==3||f.door>=0||Range(p,f.at)>35)continue;
                int score=Worth(f);
                if(score<HighValue||score<=highest)continue;
                highest=score;highlights[j]=f;
            }
        }
    }
}
partial class Interface {
    Bitmap terrainChart;
    int chartSeed;
    void MapBase(float x,float y,float w){
        // Shared chart is drawn once per map, independent of the cursor or the player.
        if(terrainChart==null||chartSeed!=port.generation){
            terrainChart?.Dispose();terrainChart=Atlas.Bake(port);
            var old=g;
            using(var draw=Graphics.FromImage(terrainChart)){
                try{
                    g=draw;draw.SmoothingMode=SmoothingMode.AntiAlias;
                    ChartSurface();
                }finally{g=old;}
            }
            chartSeed=port.generation;
        }
        if(w>0)g.DrawImage(terrainChart,x,y,w,w);
    }
    void ChartSurface(){
        float X(float a)=>700+a*2;
        float Y(float a)=>408-a*2;
        for(int n=0;n<10;n++){
            bool across=n<4;
            float from=across?-335:-483,to=across?335:n==6||n==7?-1.5f:-11;
            int index=across?n:n-4;
            for(float t=from;t<to;t+=8){
                V a=Port.HighwayPoint(across,index,t);
                V b=Port.HighwayPoint(across,index,Math.Min(to,t+3));
                Line(X(a.x),Y(a.z),X(b.x),Y(b.z),0xe2d595,1.45f,213);
            }
        }
        foreach(var block in port.blocks){
            float left=X(block.at.x-block.W),upper=Y(block.at.z+block.D);
            Rim(left,upper,block.W*4,block.D*4,0xe0ead7,171,1.2f);
            // A small tick for each floor along the roof parapet.
            for(int i=0;i<block.floors;i++){
                Box(left+3+i*4,upper+3,3,6,Ink,187);
                Box(left+3+i*4,upper+3,2,5,0xf5da9a);
            }
        }
        for(int i=-3;i<=3;i++){
            float x=X(i*100),y=Y(-146+i*100);
            Line(x,24,x,1376,White,1,32);
            Line(24,y,1376,y,White,1,32);
            for(int j=-3;j<=3;j++){
                float a=X(j*100);
                Line(a-5,y,a+5,y,White,1,76);
                Line(a,y-5,a,y+5,White,1,76);
            }
        }
        Rim(24,24,1352,1352,0x93beb6,158,2);
    }
    // Keep original paint order and all floors. Rebuild only when crossing
    // a 16 m grid line. The exact floor and radius checks still run each frame.
    readonly System.Collections.Generic.List<Solid> radarWalls=new System.Collections.Generic.List<Solid>();
    int radarCellX,radarCellZ,radarLayout;
    Port radarWorld;
    internal System.Collections.Generic.List<Solid> LocalWalls(Port world,V pos){
        int x=(int)Math.Floor(pos.x/16),z=(int)Math.Floor(pos.z/16);
        if(world==radarWorld&&world.generation==radarLayout&&x==radarCellX&&z==radarCellZ)return radarWalls;
        radarWorld=world;radarLayout=world.generation;radarCellX=x;radarCellZ=z;
        radarWalls.Clear();
        foreach(var b in world.walls){
            if(b.high.x<x*16-42||b.low.x>x*16+58||b.high.z<z*16-42||b.low.z>z*16+58)continue;
            radarWalls.Add(b);
        }
        return radarWalls;
    }
    void RadarDetailed(Round r,Camera cam){
        const float x=124,y=111,rad=92;
        int floorNo=0;
        float k=2.32f;
        Pavilion inside=null;
        foreach(var wing in r.port.blocks){
            V local=r.pos-wing.at;
            float offset=Math.Max(Math.Abs(local.x)-wing.W,Math.Abs(local.z)-wing.D);
            if(offset>=4.5f||r.feet>=wing.at.y+wing.Top-.05f)continue;
            // Blend on the approach, keeping the player centred at either scale.
            k=Math.Max(k,2.32f+2.48f*Round.Clamp(1-offset/4.5f,0,1));
            if(offset<=0){inside=wing;floorNo=Round.MapFloor(r.feet-wing.at.y);}
        }
        Dot(x,y,rad+3,Ink,232);
        V ahead=V.Cross(cam.right,V.Y);
        PointF Map(V p){
            p-=r.pos;return P(x+V.Dot(p,cam.right)*k,y-V.Dot(p,ahead)*k);
        }
        var state=g.Save();
        using(var clip=new GraphicsPath()){
            clip.AddEllipse(x-rad,y-rad,2*rad,2*rad);g.SetClip(clip,CombineMode.Intersect);
        }
        if(r.port.dam){
            MapBase(0,0,0);
            var at=new V(r.pos.x,0,r.pos.z);
            var corners=new[]{Map(at+new V(-46,0,46)),Map(at+new V(46,0,46)),Map(at+new V(-46,0,-46))};
            g.DrawImage(terrainChart,corners,new RectangleF(700+at.x*2-92,408-at.z*2-92,184,184),GraphicsUnit.Pixel);
        }
        // Cut through nearby roofs so outlines never sit over a textured roof.
        foreach(var wing in r.port.blocks){
            V d=r.pos-wing.at;
            if(r.feet>=wing.at.y+wing.Top-.05f||Math.Abs(d.x)>wing.W+42||Math.Abs(d.z)>wing.D+42)continue;
            FloorTint(wing,r,Map);
        }
        using(var brush=new LinearGradientBrush(new PointF(x,y),new PointF(x,y-rad),Col(Mint,57),Col(Mint,0))){
            g.FillPie(brush,x-rad,y-rad,2*rad,2*rad,230,80);
        }
        foreach(var b in LocalWalls(r.port,r.pos)){
            if(b.high.y<r.feet+.35f||b.low.y>r.feet+1.5f||b.high.x<r.pos.x-42||b.low.x>r.pos.x+42||b.high.z<r.pos.z-42||b.low.z>r.pos.z+42)continue;
            V d=b.high-b.low;
            if(d.x<.1f&&d.z<.1f)continue;
            var a=Map(b.low);var c=Map(b.high);
            var b1=Map(new V(b.low.x,0,b.high.z));var b2=Map(new V(b.high.x,0,b.low.z));
            if(d.x<.62f||d.z<.62f){
                if(d.x<.62f){a=Map((new V(b.high.x,0,b.low.z)+b.low)*.5f);c=Map((new V(b.low.x,0,b.high.z)+b.high)*.5f);}
                else{a=Map((new V(b.low.x,0,b.high.z)+b.low)*.5f);c=Map((new V(b.high.x,0,b.low.z)+b.high)*.5f);}
                Line(a.X,a.Y,c.X,c.Y,d.y<1.25f?0xa3b4a9:0xe0e4d4,d.y<1.25f?1.35f:1.97f);
            }
            else Poly(d.y>2?0xd0cfb9:0x72868b,a,b1,c,b2);
        }
        foreach(var l in r.port.routes){
            var a=Map(l.a);var b=Map(l.b);Line(a.X,a.Y,b.X,b.Y,Sky,1.5f,198);
            Dot(a.X,a.Y,4,Sky);Dot(b.X,b.Y,4,Sky);
        }
        Line(x-rad,y,x+rad,y,White,1,54);Line(x,y-rad,x,y+rad,White,1,54);
        Circle(x,y,k*(k>3.6f?10:20),Gray,1,115);
        foreach(var room in r.port.blocks){
            V local=r.pos-room.at;
            if(Math.Abs(local.x)>room.W+40||Math.Abs(local.z)>room.D+40)continue;
            StairKey(room,r,Map,inside==room);
        }
        foreach(var a in r.targets){
            V delta=a.at-r.pos;if(delta.Length>32||r.age<a.born)continue;
            var q=Map(a.at);
            Dot(q.X,q.Y,4.6f,Ink);Dot(q.X,q.Y,3.5f,a.Elite?0xff8d54:Red);
            if(Math.Abs(delta.y)>2)Txt(delta.y>0?"▲":"▼",q.X,q.Y-9,10,White,true,1);
        }
        if(r.mode==0){
            foreach(var f in r.highlights)if(f!=null&&!f.empty){
                var p=Map(f.at);
                Poly(Ink,P(p.X-8,p.Y),P(p.X,p.Y-8),P(p.X+8,p.Y),P(p.X,p.Y+8));
                Poly(0xffdd65,P(p.X-6,p.Y),P(p.X,p.Y-6),P(p.X+6,p.Y),P(p.X,p.Y+6));
                if(Math.Abs(f.at.y-r.feet)>1.55f)Txt(f.at.y>r.feet?"▲":"▼",p.X,p.Y-11,12,0xffde74,true,1);
            }
            foreach(var room in r.port.suites)if(!room.open){
                var p=Map(room.Door);Box(p.X-5,p.Y-4,10,8,Profile.CardColors[room.key]);Dot(p.X,p.Y,2,Ink);
            }
        }
        g.Restore(state);Circle(x,y,rad,White,1.5f,164);
        for(int j=0;j<24;j++){
            float t=j*(float)Math.PI/12;
            float vx=(float)Math.Cos(t),vy=(float)Math.Sin(t),inner=rad-(j%6==0?7:3);
            Line(x+vx*inner,y+vy*inner,x+vx*rad,y+vy*rad,White,1.25f,184);
        }
        PointF previous=P(-100,-100),older=previous;
        void Icon(V point,string name,int colour){
            V p=point-r.pos;
            float scale=Math.Min(k,(rad-12)/Math.Max(1,Round.Range(default,p)));
            float a=x+V.Dot(p,cam.right)*scale,b=y-V.Dot(p,ahead)*scale;
            bool Clash(PointF slot)=>(a-slot.X)*(a-slot.X)+(b-slot.Y)*(b-slot.Y)<361;
            // Pull overlapping bearings inward without pointing at a different direction.
            for(int i=0;i<2&&(Clash(previous)||Clash(older));i++){
                float len=(float)Math.Sqrt((a-x)*(a-x)+(b-y)*(b-y));
                if(len<42)break;
                a-=(a-x)*20/len;b-=(b-y)*20/len;
            }
            older=previous;previous=P(a,b);
            Dot(a,b,9,Ink);Circle(a,b,8,colour,1.5f);Num(name,a,b+1,12,colour,1);
        }
        int gate=r.MarkedExit;
        if(r.mode==0){Icon(r.exits[0],"A",gate==0?0xff83cf:Mint);Icon(r.exits[1],"B",gate==1?0xff83cf:Mint);}
        if(r.marked&&gate<0)Icon(r.waypoint,"P",0xff73ce);
        float nx=x+cam.right.z*(rad+8),ny=y-ahead.z*(rad+8);Dot(nx,ny,9,Ink);Num("N",nx,ny+1,14,White,1);
        int metres=k>3.6f?10:20;
        float tick=metres*k*.5f,bar=y+rad+1;
        Box(x-tick-5,bar-16,tick*2+10,20,Ink,230);Num(metres+" m",x,bar-9,11,White,1);
        Line(x-tick,bar,x+tick,bar,White,1.2f);
        Line(x-tick,bar-4,x-tick,bar,White,1.4f);Line(x+tick,bar-4,x+tick,bar,White,1.4f);
        if(floorNo>0){
            Box(31,34,44,23,Ink,231);Num(floorNo+"F",53,46,16,0xffd07d,1);
        }
        Poly(Ink,P(x,y-13),P(x-10,y+10),P(x+10,y+10));
        Poly(White,P(x,y-10),P(x-7,y+7),P(x,y+4),P(x+7,y+7));
    }
}
}
