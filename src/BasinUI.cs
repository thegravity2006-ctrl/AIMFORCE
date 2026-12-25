using System;
namespace Forge {
partial class Interface {
    const int Sky=0x76d7fe;
    public void PlacePin(float px,float py,int w,int h){
        if(round==null||!round.MapOpen||w<=0||h<=0)return;
        float x=px*W/w-W/2,y=py*H/h-H/2-2;
        if(Math.Abs(x)>320||Math.Abs(y)>320)return;
        float k=640f/700f*round.chartZoom;
        float wx=round.chartCentre.x+x/k,wz=round.chartCentre.z-y/k;
        if(Math.Abs(wx)>338||wz< -484||wz>192)return;
        round.marked=true;
        round.pinnedRoom=null;
        V hit=new V(wx,0,wz);
        if(round.mode==0)foreach(var exit in round.exits)
            if(Round.Range(exit,hit)*k<=12){round.waypoint=exit;return;}
        if(round.mode==0)foreach(var f in round.highlights){
            if(f==null||f.empty||Round.Range(f.at,hit)*k>10)continue;
            round.waypoint=f.at;return;
        }
        if(round.mode==0)foreach(var room in port.suites){
            float dx=(wx-room.center.x)*k,dy=(wz-room.center.z)*k;
            if(Math.Abs(dx)>15||dy< -2||dy>22)continue;
            round.pinnedRoom=room;
            round.waypoint=room.Approach;return;
        }
        round.waypoint=new V(wx,wz>=154?Port.Deck:port.Terrain(wx,wz),wz);
    }
    void CardLegend(float cx,float cy,Round r){
        if(r.mode==0){
            for(int j=0;j<3;j++){
                float x=cx-319+216*j;
                int color=Profile.CardColors[j];
                Box(x,cy+325,206,27,0x1a3032);Box(x,cy+325,4,27,color);
                Num(AccessRoom.Codes[j],x+14,cy+340,16,color);
                Txt(Profile.CardNames[j],x+51,cy+339,15,White,true);
                Txt(r.user.HasCard(j)?r.user.uses[j]+"/20":"未持有",x+190,cy+339,15,r.user.HasCard(j)?r.user.uses[j]>=r.KeyCost?Mint:Orange:Gray,true,2);
            }
            Txt("金色菱形 重点物资    蓝线 滑索    绿点 撤离    左键标记    右键清除    M 关闭",cx,cy+368,15,White,false,1);
        }else Txt("左键标记    右键清除    蓝线 滑索    M 关闭    对局仍在进行",cx,cy+351,17,White,false,1);
    }
    void Tactical(float x,float y,float w,Round r){
        bool full=r!=null;
        int zoom=full?r.chartZoom:1;
        float k=w*zoom/700,cx=x+w*.5f,cy=y+w*.5f;
        V centre=full?r.chartCentre:new V(0,0,-146);
        cx-=centre.x*k;cy+=centre.z*k;
        var saved=g.Save();
        g.SetClip(new System.Drawing.RectangleF(x,y,w,w),System.Drawing.Drawing2D.CombineMode.Intersect);
        float X(float wx)=>cx+wx*k;
        float Y(float wz)=>cy-wz*k;
        if(zoom==1)MapBase(x,y,w);
        else{
            MapBase(0,0,0);
            float half=700f/zoom;
            g.DrawImage(terrainChart,new System.Drawing.RectangleF(x,y,w,w),
                new System.Drawing.RectangleF(700+centre.x*2-half,408-centre.z*2-half,2*half,2*half),System.Drawing.GraphicsUnit.Pixel);
        }
        if(zoom>=4)ChartInterior(r,cx,cy,k);

        foreach(var line in port.routes){
            float a=X(line.a.x),b=Y(line.a.z),u=X(line.b.x),v=Y(line.b.z);
            bool riding=full && line==r.ride;
            Line(a,b,u,v,riding?Mint:Sky,riding?3.2f:full?1.9f:1,riding?255:205);
            if(full){
                int n=line.number;
                float t=n==1||n==6?.439f:n==2||n==7?.769f:n==3||n==8?.193f:n>=11?.5f:.34f;
                float mx=a+(u-a)*t,my=b+(v-b)*t;
                Box(mx-13,my-7,26,14,0x0f2a35,221);
                Num(line.Code,mx,my,11,riding?Mint:Sky,1);
            }
            foreach(V p in new[]{line.a,line.b}){
                float rad=full?4:2;
                Dot(X(p.x),Y(p.z),rad+1,Ink);Dot(X(p.x),Y(p.z),rad,Sky);
            }
        }
        if(full&&r.mode==0)foreach(var cache in r.highlights){
            if(cache==null||cache.empty)continue;
            float a=X(cache.at.x),b=Y(cache.at.z);
            Poly(Ink,P(a,b-9),P(a+9,b),P(a,b+9),P(a-9,b));
            Poly(0xffdf72,P(a,b-6),P(a+6,b),P(a,b+6),P(a-6,b));
            if(Round.CacheFloor(cache.at)>1){
                Box(a+7,b-8,22,16,Ink,225);Num(Round.CacheFloor(cache.at)+"F",a+18,b+1,12,0xffdf72,1);
            }
        }

        if(full){
            Txt("岚川水坝",X(0),Y(142),13,White,true,1);
            if(r.mode==0){
                for(int j=0;j<2;j++){
                    float a=X(r.exits[j].x),b=Y(r.exits[j].z);
                    Dot(a,b,14,Ink);Dot(a,b,11,Mint);Num(j==0?"A":"B",a,b+1,15,Ink,1);
                }
            }
            if(r.marked)Line(X(r.pos.x),Y(r.pos.z),X(r.waypoint.x),Y(r.waypoint.z),0xff73ce,2,222);
            if(r.mode==0)foreach(var vault in port.suites){
                float dx=X(vault.center.x),dy=Y(vault.center.z)-11;
                int c=vault.open?Mint:Profile.CardColors[vault.key];
                Box(dx-14,dy-10,28,20,Ink);
                Rim(dx-14,dy-10,28,20,r.marked&&r.pinnedRoom==vault?0xff73ce:c,255,1.5f);
                if(vault.open)Txt("✓",dx,dy,15,c,true,1);
                else Num(vault.Code,dx,dy+1,14,c,1);
                Poly(c,P(dx-4,dy+10),P(dx+4,dy+10),P(dx,dy+14));
            }
            if(r.marked&&X(r.waypoint.x)>=x&&X(r.waypoint.x)<=x+w&&Y(r.waypoint.z)>=y&&Y(r.waypoint.z)<=y+w){
                float xx=X(r.waypoint.x),yy=Y(r.waypoint.z);
                string distance=(int)Math.Ceiling(Round.Range(r.pos,r.waypoint))+" m";
                var vault=r.pinnedRoom;
                if(vault==null){
                    if(r.MarkedExit>=0){
                        Dot(xx,yy,16,Ink);Circle(xx,yy,15,0xff83cf,2.4f);Dot(xx,yy,11,Mint);
                        Num(r.MarkedExit==0?"A":"B",xx,yy+1,15,Ink,1);
                    }else{
                        Dot(xx,yy,14,Ink);Dot(xx,yy,10,0xff73ce);Num("P",xx,yy+1,14,Ink,1);
                    }
                    var chosen=r.PinnedCache;
                    float width=chosen==null?36:88;
                    float label=Round.Clamp(xx,x+width+2,x+w-width-2),yLabel=yy<y+43?yy+26:yy-26;
                    Box(label-width,yLabel-11,width*2,22,Ink,240);
                    if(chosen!=null)Txt("重点物资   "+Round.CacheFloor(chosen.at)+"F    "+distance,label,yLabel,15,0xffdf72,true,1);
                    else Num(distance,label,yLabel,15,White,1);
                }else{
                    float label=Round.Clamp(xx,x+123,x+w-123),ly=yy<y+62?yy+35:yy-45;
                    string state=vault.open?"已开放":vault.opening?"开门中":!r.user.HasCard(vault.key)?"缺"+vault.Label:r.user.uses[vault.key]<r.KeyCost?"耐久不足":"刷卡 −"+r.KeyCost;
                    Box(label-122,ly-14,244,28,Ink,248);
                    Box(label-122,ly-14,4,28,0xff73ce);
                    Txt(vault.Name+"   /   "+state,label-108,ly,15,White,true);
                    Num(distance,label+112,ly+1,15,0xffa9de,2);
                }
            }
            float u=X(r.pos.x),v=Y(r.pos.z);
            float a1=(float)Math.Sin(r.BodyYaw),a2=-(float)Math.Cos(r.BodyYaw);
            Dot(u,v,13,Ink,200);Poly(White,P(u+a1*12,v+a2*12),P(u-a1*7+a2*8,v-a2*7-a1*8),P(u-a1*4,v-a2*4),P(u-a1*7-a2*8,v-a2*7+a1*8));
            int distanceMark=zoom==1?100:zoom==2?50:zoom==4?25:10;
            float length=distanceMark*k;
            Box(x+6,y+w-32,length+14,29,Ink,192);
            Line(x+12,y+w-8,x+12+length,y+w-8,White,2);
            Line(x+12,y+w-8,x+12,y+w-13,White,2);Line(x+12+length,y+w-8,x+12+length,y+w-13,White,2);
            Num(distanceMark+" m",x+12+length*.5f,y+w-20,13,White,1);
        }
        g.Restore(saved);Rim(x,y,w,w,Gray,86);
    }
    void Pointer(Round r,Camera cam,V p,int color,string text){
        float dist=Round.Range(p,r.pos);
        bool front=cam.Project(p+V.Y*1.54f,W,H,out float x,out float y);
        if(Math.Abs(x-W/2)<48 && Math.Abs(y-H/2)<54)y=H/2-89;
        if(!front || x<60 || x>W-60 || y<135 || y>H-152){
            int dir=V.Dot(cam.right,p-r.pos)>0?1:-1;
            x=dir>0?W-77:77;y=H*(color==Orange?.44f:color==Mint?.59f:.30f);
            Arrow(x+dir*31,y,color,9,dir);
        }
        Poly(Ink,P(x,y-14),P(x+14,y),P(x,y+14),P(x-14,y));
        Poly(color,P(x,y-11),P(x+11,y),P(x,y+11),P(x-11,y));
        Num(text,x,y+1,13,Ink,1);
        float rise=p.y-r.feet;
        if(dist<16 && Math.Abs(rise)>1.47f){
            Box(x-48,y+16,96,23,Ink,219);
            Txt((rise>0?"上层":"下层")+"  "+(int)Math.Ceiling(Math.Sqrt(dist*dist+rise*rise))+" m",x,y+27,14,White,true,1);
        }else{
            Box(x-32,y+16,64,22,Ink,203);Num((int)Math.Ceiling(dist)+" m",x,y+27,15,White,1);
        }
    }
    void Prompt(string text,float progress,int color){
        float x=W/2-182,y=H*.657f;
        Box(x,y,364,51,Ink,218);Txt(text,W/2,y+24,18,color,true,1);
        if(progress>0)Box(x,y+47,364*progress,4,color);
    }
    void Objective(Round r,Camera cam){
        RadarDetailed(r,cam);if(r.Pack||r.Choosing)return;
        int nearest=r.Nearest();
        if(!r.orbit && r.ride==null){

            if(r.HasCargo && r.extract<=0)Pointer(r,cam,r.Exit,Mint,Round.Range(r.Exit,r.exits[0])<1?"A":"B");
        }
        var access=r.DoorNearby();
        if(access!=null){
            bool owned=r.user.HasCard(access.key);
            if(access.opening)Prompt(access.Name+"    /    门禁开启中",access.travel,Mint);
            else Prompt(access.Code+"   "+access.Name+(!owned?"   /   缺少"+access.Label:r.user.uses[access.key]<r.KeyCost?"   耐久不足":"   E   −"+r.KeyCost+"    "+r.user.uses[access.key]+"/20"),0,access.denial>0?0xff8a72:Profile.CardColors[access.key]);
        }

        else if(r.CanCollect(nearest)){
            var f=r.loot[nearest];
            if(f.type==8)Prompt("[ F ]  拾取   "+f.name+"   "+f.value.ToString("N0"),0,Round.Grades[f.rank]);
            else Prompt("[ F ]   "+(f.searched?"查看":"搜索")+f.source,0,f.operatorBag?Orange:Mint);
        }
        else if(r.extract>0)Prompt("正在撤离   /   "+r.CargoValue.ToString("N0"),r.extract/2.5f,Mint);
        foreach(var a in r.targets){
            if(!a.spotted || !cam.Project(a.at+V.Y*.96f,W,H,out float xx,out float yy))continue;
            Box(xx-28,yy-6,56,12,Ink,215);Box(xx-26,yy-4,52*a.hp/(a.Elite?10:6),4,a.Elite?Orange:Red);Box(xx-26,yy+2,52*a.alert/a.Warning,2,Orange);
            Txt(a.Label,xx,yy-19,14,a.Elite?Orange:White,true,1);
        }
        Fade(30,214,292,102,Ink,218,17);Box(30,214,3,102,Orange);
        Txt("随身",48,234,18,White,true);Num(r.LoadSize(false)+" / "+r.Capacity,106,234,19,Orange);Txt("安全箱 "+r.LoadSize(true)+"/9",191,234,15,Mint);
        Txt("价值",48,263,16,Gray);Num(r.CargoValue.ToString("N0"),106,263,20,Mint);
        Txt(!r.HasCargo?"先搜索一份物资":"可撤离   /   TAB 查看物资",48,296,15,White);
    }
    void Transport(Round r){
        if(r.Climbing){Prompt(r.Vaulting?"翻越":"攀爬",r.ClimbPhase,Mint);return;}
        if(r.ride!=null){
            string phase=r.railTime<Round.LiftTime?"上升":r.railDuration-r.railTime<Round.LiftTime?"下降":"滑行";
            string distance=phase=="滑行"?((int)Round.Range(r.pos,r.RideEnd))+" m":Math.Max(0,(int)Math.Ceiling(r.railDuration-r.railTime))+" s";
            int risk=r.DropRisk();
            string label=risk>=r.health?"脱离有致命风险":risk>0?"脱离预计 −"+risk+" 生命":"空格  脱离";
            Prompt(r.ride.Code+"   "+phase+"   /   "+distance+"    "+label,r.railTime/r.railDuration,risk>0?Orange:Sky);return;
        }
        int i=r.NearestRoute(out bool back);
        if(i<0)return;
        var l=r.port.routes[i];
        Prompt("[ E ]  "+l.Code+"   "+l.Destination(r.port,back)+"   "+(int)l.length+" m",0,Sky);
    }


}
}
