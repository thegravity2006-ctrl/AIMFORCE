using System;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace Forge {
partial class Round {
    // Chart centre in world metres, shared by mouse picking and the renderer.
    public int chartZoom=1;
    public V chartCentre=new V(0,0,-146);
    public void Chart(int zoom,V centre){
        chartZoom=Math.Max(1,Math.Min(8,zoom));
        float limit=350-350f/chartZoom;
        chartCentre=new V(Clamp(centre.x,-limit,limit),0,Clamp(centre.z,-146-limit,-146+limit));
    }
    public int MarkedExit{
        get{
            if(marked&&mode==0&&pinnedRoom==null){
                for(int j=0;j<2;j++)if((waypoint-exits[j]).Length<.001f)return j;
            }
            return -1;
        }
    }
    public void Magnify(int dir){
        Chart(dir>0?chartZoom*2:chartZoom/2,chartZoom==1?(marked?waypoint:pos):chartCentre);
    }
}
partial class Interface {
    Round mapPress;
    PointF mapStart;
    V mapFrom;
    bool chartDragged;
    public bool ChartPressed=>mapPress!=null;
    public void CancelChart(){mapPress=null;chartDragged=false;}
    public void ChartDown(float px,float py,int w,int h){
        CancelChart();
        if(round==null||!round.MapOpen||w<=0||h<=0)return;
        float x=px*W/w-W*.5f,y=py*H/h-H*.5f;
        var r=round;
        if(Math.Abs(x)<=320&&Math.Abs(y-2)<=320){
            mapStart=P(x,y);mapPress=r;mapFrom=r.chartCentre;return;
        }
        float a=x-374,b=y+318;
        if(a<0||a>242)return;
        if(b>=46&&b<=85&&a>=12&&a<232){
            int zoom=1<<((int)((a-12)/55));
            r.Chart(zoom,r.chartZoom==1?(r.marked?r.waypoint:r.pos):r.chartCentre);
        }else if(b>=95&&b<133){
            if(a<121)r.Chart(Math.Max(4,r.chartZoom),r.pos);
            else if(r.marked)r.Chart(Math.Max(4,r.chartZoom),r.waypoint);
        }else if(r.mode==0&&b>=246&&b<350){
            r.Chart(Math.Max(4,r.chartZoom),r.exits[b<298?0:1]);
        }
    }
    public void ChartMove(float px,float py,int w,int h){
        if(!ChartPressed)return;
        if(round!=mapPress||!round.MapOpen||w<=0||h<=0){CancelChart();return;}
        float dx=px*W/w-W*.5f-mapStart.X,dy=py*H/h-H*.5f-mapStart.Y;
        if(dx*dx+dy*dy>=25)chartDragged=true;
        if(chartDragged)round.Chart(round.chartZoom,mapFrom+new V(-dx,0,dy)*(700f/(640*round.chartZoom)));
    }
    public void ChartUp(float px,float py,int w,int h){
        ChartMove(px,py,w,h);
        if(ChartPressed&&!chartDragged)PlacePin(px,py,w,h);
        CancelChart();
    }
    void ChartPanel(Round r,float cx,float cy){
        float x=cx+374,y=cy-318;
        Box(x,y,242,191,0x09181c,255);Box(x,y,3,32,Mint);
        Txt("地图比例",x+14,y+21,18,White,true);
        Num("−  /  +",x+226,y+21,16,Gray,2);
        for(int i=0;i<4;i++){
            int scale=1<<i;
            bool selected=r.chartZoom==scale;
            float s=x+12+55*i;
            Box(s,y+46,51,39,selected?Mint:0x1a3035);
            Num(scale+"×",s+25,y+66,18,selected?Ink:White,1);
        }
        Box(x+12,y+95,106,38,0x1b3438);Box(x+122,y+95,106,38,0x1b3438);
        Txt("我的位置",x+65,y+114,16,White,true,1);
        Txt("标记位置",x+175,y+114,16,r.marked?0xff9cda:Dim,true,1);
        Txt("按住左键拖动   /   1 返回全图",x+13,y+161,15,Gray);
        if(r.mode==0){
            Box(x,y+201,242,155,0x09181c,243);Box(x,y+201,3,32,Mint);
            Txt("撤离导航",x+14,y+222,18,White,true);Txt("点击定位",x+226,y+222,14,Mint,false,2);
            for(int j=0;j<2;j++){
                V d=r.exits[j]-r.pos;
                int bearing=(int)Math.Round(Math.Atan2(d.x,d.z)*180/Math.PI+360)%360;
                float b=y+246+52*j;
                Box(x+12,b,216,47,0x192e32);
                if(r.MarkedExit==j)Rim(x+12,b,216,47,0xff89cb,230,1.6f);
                Dot(x+34,b+23,13,Mint);Num(j==0?"A":"B",x+34,b+24,16,Ink,1);
                Num(bearing.ToString("000")+"°",x+64,b+24,16,Gray);
                Num((int)Math.Ceiling(Round.Range(default,d))+" m",x+215,b+24,19,White,2);
            }
        }
        if(r.marked){
            float b=y+(r.mode==0?367:201);
            Box(x,b,242,83,0x09181c,242);Box(x,b,3,30,0xff88cb);
            var target=r.PinnedCache;
            string label=r.MarkedExit>=0?(r.MarkedExit==0?"撤离点  A":"撤离点  B"):target!=null?"重点物资  "+Round.CacheFloor(target.at)+"F":r.pinnedRoom!=null?r.pinnedRoom.Name:"我的标记";
            Txt(label,x+14,b+21,17,target!=null?0xffde79:0xffa8df,true);
            float height=r.waypoint.y-r.feet;
            Txt(Math.Abs(height)<1.58f?"同高度":height>0?"高出 "+Math.Round(height,1)+" m":"低于 "+Math.Round(-height,1)+" m",x+14,b+56,15,Gray);
            Num((int)Math.Ceiling(Round.Range(r.pos,r.waypoint))+" m",x+220,b+56,18,White,2);
        }
    }
    static Pavilion FloorHere(Round r){
        foreach(var b in r.port.blocks){
            V d=r.pos-b.at;
            if(Math.Abs(d.x)<=b.W&&Math.Abs(d.z)<=b.D&&r.feet<b.at.y+b.Top-.05f)return b;
        }
        return null;
    }
    void FloorTint(Pavilion b,Round r,Func<V,PointF> project){
        void Patch(float left,float near,float right,float far,int colour){
            Poly(colour,project(b.P(left,0,near)),project(b.P(right,0,near)),project(b.P(right,0,far)),project(b.P(left,0,far)));
        }
        Patch(-b.W,-b.D,b.W,b.D,0x183136);
        int level=Round.MapFloor(r.feet-b.at.y)-1;
        if(level<b.First||level>=b.floors)return;
        float entry=b.Passage(level);
        Patch(-1.29f,-b.D+.16f,1.29f,b.D-.16f,0x2e5557);
        Patch(b.Bypass-.79f,entry,b.Bypass+.79f,3.24f,0x24484c);
        Patch(b.Bypass-.79f,entry-.76f,0,entry+.76f,0x24484c);
        Patch(b.Bypass-.79f,2.47f,0,4.01f,0x24484c);
        if(!b.Upper&&level==0)Patch(-b.W,2.23f,0,4.25f,0x2e5557);
    }
    void StairKey(Pavilion room,Round r,Func<V,PointF> project,bool inside){
        float half=room.HalfRun(room.Upper&&r.feet<room.at.y+6.7f?0:1);
        PointF Step(float u,float z)=>project(room.P(room.Stair+u,0,z));
        Poly(0x423a29,Step(-1.23f,-half),Step(1.23f,-half),Step(1.23f,half),Step(-1.23f,half));
        for(int n=0;n<6;n++){
            float z=half*(n*.4f-1);
            var a=Step(-1.01f,z);var b=Step(1.01f,z);
            Line(a.X,a.Y,b.X,b.Y,0xffca6d,1.42f);
        }
        if(inside){
            Poly(Ink,Step(-1.18f,half),Step(0,half+1.84f),Step(1.18f,half));
            Poly(0xffcf79,Step(-.86f,half+.23f),Step(0,half+1.51f),Step(.86f,half+.23f));
        }
    }
    void ChartInterior(Round r,float cx,float cy,float k){
        var b=FloorHere(r);if(b==null)return;
        PointF Project(V v)=>P(cx+v.x*k,cy-v.z*k);
        FloorTint(b,r,Project);
        foreach(var wall in LocalWalls(r.port,r.pos)){
            if(wall.high.y<r.feet+.35f||wall.low.y>r.feet+1.5f)continue;
            V c=(wall.high+wall.low)*.5f-b.at;
            if(Math.Abs(c.x)>b.W+.22f||Math.Abs(c.z)>b.D+.22f)continue;
            PointF a=Project(wall.low),d=Project(wall.high);
            Box(a.X,d.Y,Math.Max(1.61f,d.X-a.X),Math.Max(1.61f,a.Y-d.Y),wall.high.y-wall.low.y<1.43f?0x71918a:0xd4dfcf);
        }
        StairKey(b,r,Project,true);
        float x=cx+(b.at.x-b.W)*k,y=cy-(b.at.z+b.D)*k;
        Box(x,y-21,35,20,0x0a191b,244);Num(Round.MapFloor(r.feet-b.at.y)+"F",x+17,y-10,14,0xffd07d,1);
    }
}
}
