using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace Forge {
enum Page { Lobby, Training, Extraction, Game, Pause, Settings, History, Results, Help, Gear, Confirm, Warehouse, Shop, Outfit, Modify }
static class Act {
    public const int Start=1,Back=2,Quit=3,Setup=4,Full=5,Archive=6,Help=7,Home=8,Resume=9,
        Clear=10,Reset=11,Armory=12,Prev=13,Next=14,Erase=15,Training=16,Extraction=17,Leave=18,Inspect=19,Expand=30,ResetPose=31;
    public const int Warehouse=100,Shop=101,Outfit=102,Modify=103,Primary=104,Secondary=105,Plan=106;
    public const int Mode=20,Item=40,Minus=60,Plus=80;
}
partial class Interface : IDisposable {
    const int White=0xf2f7f6,Gray=0xaabbbd,Dim=0x779397,Mint=0x53f4bc,Ink=0x061013,Orange=0xffad58,Red=0xff674f;
    readonly Dictionary<string,Font> fonts=new Dictionary<string,Font>();
    readonly List<KeyValuePair<RectangleF,int>> actions=new List<KeyValuePair<RectangleF,int>>();
    readonly Image art;
    readonly Stream stream;
    readonly StringFormat format=new StringFormat(StringFormat.GenericTypographic);
    readonly Profile u;
    public Bitmap image;
    Graphics g;
    float W,H,ox,oy,scale;
    // Existing round IDs stay stable so previous scores remain attached to the same drill.
    public Page branch=Page.Lobby;
    public int drill=2,hover,page,fps;
    public int selected=>branch==Page.Training?drill:0;
    public bool full;
    public Page screen=Page.Lobby;
    public Round round;
    readonly Port port;
    public Interface(Profile p,Port arena){
        port=arena;
        u=p;stream=Dx.Asset("harbor");art=Image.FromStream(stream);
        format.LineAlignment=StringAlignment.Center;
        format.FormatFlags|=StringFormatFlags.NoWrap;
    }
    public void Resize(int w,int h){
        g?.Dispose();image?.Dispose();
        float ratio=Math.Min(1,Math.Min(1800f/w,1080f/h));
        int a=(int)(w*ratio),b=(int)(h*ratio);
        image=new Bitmap(a,b,PixelFormat.Format32bppPArgb);
        g=Graphics.FromImage(image);g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;g.InterpolationMode=InterpolationMode.HighQualityBilinear;
        scale=Math.Min(a/1440f,b/810f);W=a/scale;H=b/scale;
        ox=(W-1440)/2;oy=(H-810)/2;
    }
    readonly Bitmap[] cards=new Bitmap[Catalog.Gear.Length];
    public void Dispose(){terrainChart?.Dispose();ReloadReport();operatorView?.Dispose();foreach(var item in thumbs)item?.Dispose();portraitKit?.Dispose();portrait?.Dispose();enlarged?.Dispose();moving?.Dispose();foreach(var card in cards)card?.Dispose();g?.Dispose();image?.Dispose();foreach(var f in fonts.Values)f.Dispose();art.Dispose();stream.Dispose();format.Dispose();}
    static Color Col(int c,int a=255)=>Color.FromArgb(Math.Max(0,Math.Min(255,a)),c>>16&255,c>>8&255,c&255);
    void Box(float x,float y,float w,float h,int c,int a=255){
        if(w<=0||h<=0)return;
        using(var b=new SolidBrush(Col(c,a)))g.FillRectangle(b,x,y,w,h);
    }
    void Fade(float x,float y,float w,float h,int col,int a,int b,bool vertical=false){
        var rc=new RectangleF(x,y,w,h);
        using(var brush=new LinearGradientBrush(rc,Col(col,a),Col(col,b),vertical?90:0))g.FillRectangle(brush,rc);
    }
    void Line(float x,float y,float xx,float yy,int c,float width=1,int a=255){
        using(var pen=new Pen(Col(c,a),width))g.DrawLine(pen,x,y,xx,yy);
    }
    void Rim(float x,float y,float w,float h,int c,int a=255,float stroke=1){
        using(var pen=new Pen(Col(c,a),stroke))g.DrawRectangle(pen,x,y,w,h);
    }
    void Dot(float x,float y,float r,int c,int a=255){
        using(var b=new SolidBrush(Col(c,a)))g.FillEllipse(b,x-r,y-r,2*r,2*r);
    }
    void Circle(float x,float y,float r,int c,float width=1,int a=255){
        using(var p=new Pen(Col(c,a),width))g.DrawEllipse(p,x-r,y-r,2*r,2*r);
    }
    void Poly(int c,params PointF[] p){using(var b=new SolidBrush(Col(c)))g.FillPolygon(b,p);}
    void Txt(string text,float x,float y,int size,int color=White,bool bold=false,int align=0,bool latin=false,int alpha=255){
        string key=(latin?"e":"c")+size+(bold?"b":"r");
        if(!fonts.TryGetValue(key,out Font f)){
            try{f=new Font(latin?"Bahnschrift":"Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
            catch{f=new Font("Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel);}
            fonts.Add(key,f);
        }
        format.Alignment=(StringAlignment)align;
        using(var b=new SolidBrush(Col(color,alpha)))g.DrawString(text,f,b,new PointF(x,y),format);
    }
    void Num(string s,float x,float y,int sz,int c=White,int align=0,bool bold=true)=>Txt(s,x,y,sz,c,bold,align,true);
    static PointF P(float x,float y)=>new PointF(x,y);
    void Arrow(float x,float y,int c,float size=7,int direction=1){
        Line(x-size*.55f*direction,y-size,x+size*.4f*direction,y,c,2.2f);
        Line(x+size*.4f*direction,y,x-size*.55f*direction,y+size,c,2.2f);
    }
    void Logo(float x,float y,float k){
        Poly(Mint,P(x,y+33*k),P(x+17*k,y),P(x+27*k,y),P(x+10*k,y+33*k));
        Poly(White,P(x+17*k,y+33*k),P(x+30*k,y+8*k),P(x+35*k,y+18*k),P(x+27*k,y+33*k));
        Poly(Mint,P(x+34*k,y+33*k),P(x+39*k,y+23*k),P(x+44*k,y+33*k));
    }
    bool Region(int id,float x,float y,float w,float h){
        actions.Add(new KeyValuePair<RectangleF,int>(new RectangleF(x,y,w,h),id));return hover==id;
    }
    public int At(float x,float y,int w,int h){
        float a=x*W/w-ox,b=y*H/h-oy;
        for(int i=actions.Count-1;i>=0;i--)if(actions[i].Key.Contains(a,b))return actions[i].Value;
        return 0;
    }
    void Button(int id,string text,float x,float y,float w,float h,bool accent=false){
        bool hot=Region(id,x,y,w,h);
        Box(x,y,w,h,accent?(hot?0x98ffda:Mint):(hot?0x284442:0x172426),accent?255:238);
        if(!accent)Rim(x,y,w,h,hot?Mint:Dim,hot?220:99);
        Txt(text,x+w/2,y+h/2,19,accent?Ink:hot?Mint:White,true,1);
    }
    void ActionButton(int id,string title,float x,float y,float w){
        bool hot=Region(id,x,y,w,68);
        Box(x,y,w,68,hot?0x98ffdb:Mint);
        Arrow(x+31,y+34,Ink,9);Arrow(x+41,y+34,Ink,9);
        Txt(title,x+65,y+34,26,Ink,true);
        Rim(x+w-92,y+20,66,28,Ink,120);Num("ENTER",x+w-59,y+35,14,Ink,1);
        for(int k=0;k<5;k++)Line(x+w-4-k*7,y+67,x+w+5-k*7,y+53,Ink,2,95);
    }
    void Background(){
        float k=Math.Max(W/art.Width,H/art.Height);
        g.DrawImage(art,(W-art.Width*k)/2,(H-art.Height*k)*.33f,art.Width*k,art.Height*k);
        Fade(0,0,W,.24f*H,Ink,225,0,true);Fade(0,H*.57f,W,H*.43f,Ink,0,235,true);
        Fade(0,0,W*.41f,H,Ink,187,0);Fade(.56f*W,0,.44f*W,H,Ink,0,247);
    }
    void Header(){
        Logo(48,31,1.02f);Num("AIMFORGE",107,49,32);
        Line(294,33,294,64,White,1,83);
        string[] names={"准备","靶场","仓库","军需处","配装","改枪","档案","说明","设置"};
        int[] ids={Act.Home,Act.Training,Act.Warehouse,Act.Shop,Act.Outfit,Act.Modify,Act.Archive,Act.Help,Act.Setup};
        Page[] pages={Page.Lobby,Page.Training,Page.Warehouse,Page.Shop,Page.Outfit,Page.Modify};
        for(int i=0;i<names.Length;i++){
            float x=354+i*84;
            bool hot=Region(ids[i],x-39,24,79,56),current=i<pages.Length&&screen==pages[i];
            Txt(names[i],x,49,19,current||hot?Mint:White,true,1);
            if(current)Box(x-26,83,52,3,Mint);
        }
        Dot(1107,49,4,Mint);Txt("本地模式",1122,49,16,White);
        bool h=Region(Act.Full,1220,21,108,56);
        Txt(full?"窗口化":"全屏",1275,49,16,h?Mint:White,true,1);
        Line(1334,35,1334,63,White,1,90);
        h=Region(Act.Quit,1345,22,55,55);
        Line(1364,41,1380,57,h?Red:White,2);Line(1380,41,1364,57,h?Red:White,2);
        Line(48,86,1392,86,White,1,64);
    }
    void ModeIcon(int m,float x,float y,int color){
        if(m==0){
            Line(x-12,y+9,x,y-12,color,2.5f);Line(x,y-12,x+12,y+9,color,2.5f);
            Line(x-12,y+9,x-2,y+9,color,2.5f);Line(x+12,y+9,x+2,y+9,color,2.5f);
            Dot(x,y+2,2.5f,color);
        }else if(m==2){
            for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++)Box(x+a*9-2.7f,y+b*9-2.7f,5.4f,5.4f,color);
        }else if(m==4){
            Circle(x+5,y,8,color,2);Line(x-15,y-5,x-6,y-5,color,2);Line(x-18,y,x-9,y,color,2);Line(x-15,y+5,x-6,y+5,color,2);
        }else if(m==7){
            Rim(x-12,y-10,24,20,color,255,2);Box(x-11,y-9,11,18,color);
        }else if(m==6){
            Circle(x,y+2,10,color,2);Line(x-4,y-12,x+4,y-12,color,2);Line(x,y+2,x+4,y-4,color,2);
        }else{
            Circle(x,y,m==5?7:11,color,2);
            if(m!=3){Line(x-15,y,x-7,y,color,2);Line(x+7,y,x+15,y,color,2);Line(x,y-15,x,y-7,color,2);Line(x,y+7,x,y+15,color,2);}
            Dot(x,y,2.4f,color);
        }
    }
    void Footer(string hint){
        Line(48,771,1392,771,White,1,52);
        Num("AF   /   DESKTOP    4.50",53,791,14,Gray);
        Txt(u.failed?"本地存档写入失败":hint,1390,791,14,u.failed?Orange:Gray,false,2);
    }

    void Brief(int mode){
        int tint=mode==0?Orange:Mint;
        Num(Catalog.Labels[mode],59,455,18,tint);
        Line(59,481,107,481,tint,3);
        Txt(Catalog.Titles[mode],54,533,60,White,true);
        string[] s=Catalog.Tips[mode].Split('\n');
        for(int i=0;i<s.Length;i++)Txt(s[i],61,608+i*33,19,White);
        string duration=mode==0?"20 分钟":mode==1?"不限时长":Catalog.Times[u.cfg[3]]+" 秒";
        int best=u.Best(mode);
        Box(60,692,3,19,tint);
        Txt(duration+"     /     "+(mode<2?"装备  "+Catalog.Gear[u.gear]:"个人最佳  "+(best<0?"—":best.ToString())),75,701,17,0xc9d7d6,true);
        if(mode<2)Button(Act.Armory,"选择装备",315,679,126,44);
    }
    void Training(){
        Header();Brief(drill);
        const int x=940,w=452;
        Txt("靶场",x,146,29,White,true);
        Txt("六项计分训练  /  自由练习",x+w,149,17,Gray,false,2);
        for(int i=0;i<7;i++){
            bool free=i==6;
            int mode=free?1:i+2;
            float y=free?592:191+i*62;
            bool hot=Region(Act.Mode+mode,x,y,w,55),active=drill==mode;
            Box(x,y,w,55,active?0x123c36:hot?0x233b3e:0x0b171c,active?243:221);
            if(free)Line(x,573,x+w,573,White,1,99);
            if(active){
                Box(x,y,5,55,Mint);Rim(x,y,w,55,Mint,165);Arrow(x+w-27,y+28,Mint,7);
            }
            int c=active||hot?Mint:0xc7d6d5;
            Num(free?"F":"0"+(i+1),x+29,y+29,16,c,1);
            ModeIcon(mode,x+70,y+27,c);
            Txt(Catalog.Titles[mode],x+110,y+27,20,active?Mint:White,true);
            if(free)Txt("不限时长",x+w-53,y+28,16,active?Mint:Gray,false,2);
            else Num(Catalog.Labels[mode],x+w-53,y+29,15,active?Mint:Gray,2);
        }
        ActionButton(Act.Start,drill==1?"进入靶场":"开始训练",x,687,w);
        Footer("1 – 6  选择项目       F  自由靶场       ENTER  开始       ESC  返回大厅");
    }

    void TierButtons(float x,float y,float width){
        Button(470,"普通",x,y,width,39,!u.classified);
        Button(471,"机密",x+width+5,y,width,39,u.classified);
    }
    void Extraction(){
        Header();Brief(0);
        const int x=940,w=452;
        Txt("搜打撤",x,146,29,White,true);
        Num("LANCHUAN VALLEY   /   02",x+w,149,16,Orange,2);
        Box(x,191,w,456,0x09171b,232);
        Box(x,191,w,3,Orange);
        Txt("区域预览  /  每局重排",x+24,227,20,White,true);
        Num("20:00",x+w-25,228,22,Orange,2);
        Tactical(x+22,275,233,null);
        Line(x+272,258,x+272,534,White,1,49);
        string[] steps={"搜索","对抗","撤离"},tasks={"按 F 搜索拾取","留意赤岭巡逻队","携物资停留 2.5 秒"};
        for(int i=0;i<3;i++){
            int y=294+i*90;
            Txt(steps[i],x+294,y,20,i==2?Mint:Orange,true);
            Txt(tasks[i],x+294,y+31,16,White);
        }
        Line(x+24,562,x+w-24,562,White,1,55);
        TierButtons(x+24,584,100);
        Txt(u.classified?"每次刷卡消耗 2 点":"每次刷卡消耗 1 点",x+w-25,604,17,Mint,true,2);
        ActionButton(Act.Start,"开始行动",x,687,w);
        Footer("F  选择装备       ENTER  开始行动       ESC  返回大厅");
    }
    void Title(string cn,string en){
        Box(-ox,-oy,W,H,Ink,195);
        Box(161,60,1118,690,0x091519,245);Box(161,60,5,58,Mint);
        Txt(cn,205,108,32,White,true);Num(en,205,148,16,Mint);
        Line(205,176,1235,176,White,1,65);
        Button(Act.Back,"返回   ESC",1084,91,148,49);
    }
    public string limitText;
    void Settings(){
        Title("游戏设置","PREFERENCES");
        for(int i=0;i<u.cfg.Length;i++){
            int col=i/6,row=i%6;
            float x=205+535*col,y=205+row*72;
            Box(x,y,493,57,0x142529);
            Txt(Profile.Names[i],x+19,y+28,18,White,true);
            for(int k=0;k<2;k++){
                float a=x+270+181*k;
                bool hoverItem=Region((k==0?Act.Minus:Act.Plus)+i,a-9,y+2,49,53);
                Arrow(a+14,y+28,hoverItem?Mint:Gray,8,k*2-1);
            }
            Txt(u.Value(i),x+374,y+28,19,i==6?Catalog.Tints[u.cfg[i]]:Mint,true,1);
        }
        float px=740,py=565;
        Box(px,py,246,57,0x27353e);Box(px+246,py,247,57,0xc3c6ba);
        Cross(px+123,py+28);Cross(px+369,py+28);
        Txt("自动存入安全箱    /    单格价值超过",205,675,17,White,true);
        Button(107,limitText!=null?limitText+" ▏":u.safeLimit<0?"点击输入金额":u.safeLimit+" 魔拉",491,648,183,52);
        Button(108,"关闭自动存入",690,648,166,52);
        Txt(limitText!=null?"键入金额，按 Enter 保存，Esc 取消":"按价值除以占格数计算。新卡优先进入卡包，武器除外，安全箱放不下时尝试随身收纳。",205,729,16,Gray);
        Button(Act.Reset,"恢复默认",1034,663,198,54);
    }
    void Archive(){
        Title("行动档案","LOCAL RECORDS    /    "+u.history.Count);
        string[] labels={"日期与时间","模式","积分","命中率","最高连击","时长","评定"};
        int[] x={209,436,635,781,918,1053,1180};
        for(int i=0;i<x.Length;i++)Txt(labels[i],x[i],211,16,Gray,true);
        if(u.history.Count==0)Txt("暂无记录，完成一次训练后会显示在这里。",720,420,22,Gray,true,1);
        for(int i=0;i<8;i++){
            int k=page*8+i;if(k>=u.history.Count)break;
            Record r=u.history[k];float y=258+i*48;
            if(i%2==0)Box(205,y-22,1030,44,0x152429);
            string[] data={r.date,Catalog.Titles[r.mode],r.points.ToString(),r.Accuracy+"%",r.combo.ToString(),r.seconds+" s",r.Rank};
            for(int j=0;j<x.Length;j++)Txt(data[j],x[j]+4,y,18,j==2||j==6?Mint:White,j==2||j==6,0,j!=1);
        }
        if(u.history.Count>0)Button(Act.Clear,"清空档案",205,668,159,51);
        if(page>0)Button(Act.Prev,"上一页",785,668,120,51);
        Num((page+1).ToString("00")+"   /   "+Math.Max(1,(u.history.Count+7)/8).ToString("00"),1002,693,18,Gray,1);
        if((page+1)*8<u.history.Count)Button(Act.Next,"下一页",1114,668,120,51);
    }
    void Manual(){
        Title("操作说明","FIELD GUIDE");
        string[] keys={"W A S D","SHIFT   /   C","SPACE","鼠标左键","鼠标右键","1   /   2","R","F   /   E","V   /   滚轮","按住 Q 或中键","M","ESC   /   F11"};
        string[] info={"自由移动","加速跑  /  蹲下","跳跃，前进时攀爬或翻越","单击或按住连续发射","按住放大视野","主武器  /  副武器","即时补满，计分训练中重开","拾取搜索  /  滑索与刷卡","切换视角  /  切换装备","自由环视，松开回正","地图标点，对局继续","暂停或返回  /  全屏切换"};
        for(int i=0;i<keys.Length;i++){
            float y=208+i*42;
            Txt(keys[i],211,y,17,Mint,true);Txt(info[i],432,y,18,White);
            Line(210,y+26,720,y+26,White,1,35);
        }
        Box(773,211,455,456,0x142529);
        Txt("搜打撤  /  岚川河谷",806,259,24,White,true);
        string[] lines={"Z 切换步速，B 自动奔跑，S 停止。","F 拾取或搜索，滚轮选择，F 拿取，X 全拿。","按 ESC 留下物品，按 G 使用药包。","Tab 开关个人状态，可拖动物资、穿戴、维修。","T 存入安全箱，状态页按 X 放回容器。","M 打开实时地图标点，蓝线为滑索，E 搭乘。","携物资在撤离点停留 2.5 秒即可带出。"};
        for(int i=0;i<lines.Length;i++)Txt(lines[i],806,319+i*42,18,i==5||i==6?Mint:Gray);
        Txt("失败保留安全箱与卡包，每局奖励 1,000 魔拉",806,633,17,Gray);
    }
    void Gear(){
        int id=inspectId<0?u.gear:inspectId,tint=Catalog.Glow[id];
        if(studio){FullStudio(id,tint);return;}
        Title("装备预览","COLLECTION    /    10");
        LoadCards();
        Box(205,207,559,430,0x14272c);Fade(205,207,559,300,tint,18,0,true);
        for(int j=0;j<15;j++)for(int k=0;k<9;k++)Dot(231+j*36,253+k*36,1,White,42);
        Txt(Catalog.Gear[id],232,244,28,White,true);
        Button(Act.Expand,"展开模型",508,225,131,39);
        Showcase(id,tint);
        Line(232,557,735,557,White,1,55);
        Txt("容量",232,592,16,Gray);Num(Workshop.Stock(id,u.mods[id]).ToString(),282,592,26,White);
        Txt("强度",369,592,16,Gray);for(int k=0;k<6;k++)Box(423+k*16,585,12,14,k<Catalog.Power[id]?tint:0x405255);
        Txt("响应",572,592,16,Gray);Txt("即时",644,592,19,Mint,true);
        for(int i=0;i<10;i++){
            float y=207+44*i;int c=Catalog.Glow[i];
            bool over=Region(Act.Item+i,783,y,450,40),sel=id==i;
            Box(783,y,450,40,sel?0x183d35:over?0x233638:0x142429);
            if(sel){Rim(783,y,450,40,c,170);Box(783,y,4,40,c);}
            Num((i+1).ToString("00"),797,y+20,16,c);g.DrawImage(cards[i],833,y,75,40);
            Txt(Catalog.Gear[i],923,y+20,18,White,true);Txt(Catalog.Style[i],1064,y+20,15,Gray);
            if(sel)Txt("预览",1220,y+20,15,c,true,2);else Arrow(1208,y+20,Gray,5);
        }
        Txt("左键旋转，右键平移，滚轮缩放，双击复位。按 1–0 预览，去仓库配备已持有的武器。",205,689,17,Gray);
        Button(Act.Back,round==null?"结束预览":"继续对局",1029,661,203,56,true);
    }
    void Pause(){
        Box(-ox,-oy,W,H,Ink,182);Box(485,123,470,564,Ink,224);
        Box(485,123,470,3,Mint);
        Txt("已暂停",720,183,35,White,true,1);Txt(Catalog.Titles[round.mode],720,229,18,Mint,true,1);
        Button(Act.Resume,"继续   ESC",537,276,366,60,true);
        Button(Act.Start,"重新开始",537,350,366,60);
        Button(Act.Setup,"设置",537,424,366,60);
        if(round.mode==1)Button(Act.Armory,"切换装备",537,498,366,60);
        Button(Act.Leave,round.mode==1?"结束并结算":round.mode==0?"返回搜打撤":"返回靶场",537,round.mode==1?572:498,366,60);
    }
    void Result(){
        Round r=round;
        Box(-ox,-oy,W,H,Ink,187);Box(228,131,984,546,0x091517,239);
        Box(228,131,984,4,r.win?Mint:Orange);
        Num("AF    /    AFTER ACTION REPORT",282,182,17,Mint);
        Txt(r.mode==0?(r.win?"撤离成功":r.health<=0?"生命耗尽":"行动超时"):"训练完成",280,244,43,White,true);
        Txt(Catalog.Titles[r.mode]+(r.mode==0?"   ·   "+r.TierName:"")+"    /    "+r.result.seconds+" 秒",282,310,20,Gray);
        Num(r.points.ToString("N0"),1152,242,63,Mint,2);
        Txt(r.highScore?"个人新纪录":"本局积分",1150,310,18,r.highScore?Orange:Gray,true,2);
        string[] labs={"命中率","命中 / 尝试","最高连击",r.mode==0?(r.win?"带出价值":"安全箱保留"):r.mode==4?"有效跟踪":r.mode==1?"训练时长":"平均反应"};
        string[] values={r.Accuracy+"%",r.hits+" / "+r.shots,r.peak.ToString(),r.mode==0?r.secured.ToString("N0"):r.mode==4?(r.hits*.065f).ToString("0.0")+" s":r.mode==1?r.result.seconds+" s":r.reacts==0?"—":r.Average+" ms"};
        for(int i=0;i<4;i++){
            float x=283+i*221;Box(x,362,210,123,0x162729);
            Txt(labs[i],x+18,392,17,Gray);Num(values[i],x+18,446,30,White);
        }
        Txt(u.failed?"保存失败，请检查本地存储权限":r.mode==0?"搜索 "+r.collected+" 处    /    击败 "+r.kills+" 名巡逻兵    /    累计带出 "+u.vault.ToString("N0"):r.bestMs>0?"最快反应   "+r.bestMs+" ms":"评定   "+r.result.Rank,283,522,17,Gray);
        Txt("本局奖励  +1,000 魔拉",1150,522,19,Orange,true,2);
        Button(Act.Leave,r.mode==0?"返回搜打撤":"返回靶场",282,566,213,64);Button(Act.Home,"返回大厅",509,566,198,64);ActionButton(Act.Start,"再来一局",803,564,351);
    }
    void Cross(float x,float y,float spread=0){
        int style=u.cfg[5],color=Catalog.Tints[u.cfg[6]];
        float size=3+u.cfg[7]*2+spread;
        for(int j=0;j<2;j++){
            int c=j==0?0x031316:color;
            float b=j==0?4:1.88f;
            if(style==3)Circle(x,y,size,c,b);
            if(style<2)Dot(x,y,(style==1?size*.41f:1.72f)+(j==0?1:0),c);
            if(style==0 || style==2)for(int i=-1;i<=1;i+=2){
                Line(x+i*(size+4),y,x+i*4,y,c,b);Line(x,y+i*(size+4),x,y+i*4,c,b);
            }
        }
    }
    void Compass(Round r){
        float x=W/2;
        int deg=(int)(r.yaw*180/Math.PI+360)%360;
        for(int i=-43;i<=43;i++){
            int a=(deg+i+360)%360;if(a%5!=0)continue;
            Line(x+i*5.35f,27,x+i*5.35f,a%15==0?38:32,White,1,215);
            if(a%15==0 && Math.Abs(i)>5)
                Num(a%90==0?new[]{"N","E","S","W"}[a/90]:a.ToString(),x+i*5.35f,52,15,White,1);
        }
        Poly(Mint,P(x-5,17),P(x+5,17),P(x,24));
        Num(deg.ToString("000"),x,47,22,Mint,1);
    }

    void Hud(){
        Round r=round;float cx=W/2,cy=H/2;
        if(r.Pack&&!r.MapOpen){
            regions.Clear();InventoryBoard(r);DragOverlay(r);return;
        }
        if(r.mode==7){
            Box(0,0,W,H,r.green?0x29ca93:0x11252d);
            Circle(cx,cy-50,83,r.green?Ink:Gray,2,148);
            if(!r.green)for(int i=-1;i<=1;i++)Dot(cx+i*23,cy-50,5,Gray);
            else {Line(cx-31,cy-49,cx-8,cy-25,Ink,7);Line(cx-8,cy-25,cx+35,cy-78,Ink,7);}
            Txt(r.green?"现在点击":"等待变色",cx,cy+95,42,r.green?Ink:White,true,1);
        }else{
            Fade(0,0,W,153,Ink,145,0,true);Fade(0,H-154,W,154,Ink,0,150,true);
            if(r.damage>0){
                int a=(int)(r.damage*345);Fade(0,0,164,H,Red,a,0);Fade(W-164,0,164,H,Red,0,a);
            }
            if(r.Mobile&&!r.orbit)Compass(r);
            if(r.mode==0)Objective(r,r.View(W/H));
            if(r.Mobile)Transport(r);
            if(r.Mobile&&r.marked&&!r.MapOpen&&(r.pinnedRoom==null||Round.Range(r.pos,r.waypoint)>3))
            Pointer(r,r.View(W/H),r.waypoint,0xff73ce,r.pinnedRoom==null?"P":r.pinnedRoom.Code);
            if(!r.orbit && !r.Climbing && r.ride==null)Cross(cx,cy,r.kick*3);
            if(r.hit>0){
                for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
                    Line(cx+8*i,cy+8*j,cx+16*i,cy+16*j,White,2.5f);
            }
            if(r.bonusTime>0)Num(r.bonus,cx+37,cy-31-(.43f-r.bonusTime)*38,21,Mint);

        }
        if(r.mode!=0){
            Fade(29,30,290,76,Ink,218,35);
            Box(29,30,4,76,Mint);Txt(Catalog.Titles[r.mode],49,53,21,White,true);
            Num(Catalog.Labels[r.mode],50,85,15,Mint);
        }
        int remaining=(int)Math.Ceiling(r.Remaining);
        float xx=W-258;
        Box(xx,31,223,76,Ink,195);
        if(r.limit>0){
            Num((remaining/60).ToString("00")+":"+(remaining%60).ToString("00"),xx+17,72,32,remaining<11?Orange:White);
        }else Num("FREE",xx+17,72,30);
        Line(xx+117,48,xx+117,91,White,1,85);Txt("积分",xx+137,52,14,Gray);
        Num(r.points.ToString(),xx+137,83,23,Mint);
        if(u.cfg[9]==1)Num(fps+" FPS",W-37,128,15,White,2);
        if(r.mode==0){
            Fade(31,H-119,323,76,Ink,214,32);Txt("生命",51,H-92,18,White,true);
            Num(r.health.ToString(),117,H-92,27,r.health>30?Mint:Red);
            Txt("G   药包 × "+r.Medicines,191,H-92,16,White,true);
            for(int k=0;k<10;k++){
                Box(51+k*25,H-67,21,7,Gray,116);
                Box(51+k*25,H-67,21*Round.Clamp((r.health-k*10)/10f,0,1),7,r.health>30?Mint:Red);
            }
        }else{
            Fade(31,H-119,347,78,Ink,219,55);
            Txt("命中率",51,H-96,16,Gray);Txt("连击",168,H-96,16,Gray);Txt("命中",260,H-96,16,Gray);
            Num(r.Accuracy+"%",51,H-62,24);Num("×"+r.combo,168,H-62,24,Mint);Num(r.hits.ToString(),260,H-62,24);
        }
        if(r.Mobile){
            Fade(W-348,H-130,314,87,Ink,55,220);
            Txt(Catalog.Gear[r.gear],W-299,H-102,20,White,true);
            if(!r.orbit){
                Box(cx-111,80,222,31,Ink,161);Txt(r.port.District(r.pos)+"   /   "+((r.View(W/H).eye-r.pos).Length>.70f?"第三人称":"第一人称"),cx,95,16,White,true,1);
            }else{
                Box(W-247,121,199,34,Ink,174);Txt("自由环视   /   松开回正",W-147,137,16,Mint,true,1);
            }
            Txt(r.mode==0?"弹药 "+u.CurrentAmmo+" 级"+(u.CurrentAmmo==1?"":" · "+u.supply[u.CurrentAmmo-1]):Catalog.Single(r.gear)?"单次":"连发",W-299,H-70,16,Gray);
            Num(r.ammo[r.gear].ToString("00"),W-119,H-85,45,r.ammo[r.gear]<6?Orange:White,2);
            Num("/ "+r.Magazine(r.gear),W-54,H-78,23,Gray,2);
            Box(W-298,H-51,245*r.ammo[r.gear]/r.Magazine(r.gear),3,Catalog.Glow[r.gear]);
        }
        if(r.noticeTime>0){Box(cx-199,118,398,40,Ink,200);Txt(r.notice,cx,138,18,Mint,true,1);}
        string text=r.Mobile?"V  视角    Q  环视    W + 空格  攀爬    M  地图    F  拾取    E  滑索":r.mode==4?"按住左键持续跟踪      R  重开      ESC  暂停":"左键点击      R  重开      ESC  暂停";
        if(r.mode==1)text="V  视角    Q  环视    H  面罩    J  头盔    M  地图    W + 空格  攀爬";
        if(r.age<9 && !r.orbit){Box(cx-282,H-45,564,32,Ink,166);Txt(text,cx,H-29,15,White,false,1);}
        if(r.Mobile){
            Box(34,H-163,277,35,Ink,180);
            if(r.impactTime>0){Box(34,H-209,245,37,Ink,210);Txt("坠落    −"+r.impactLoss+"     生命 "+r.health,49,H-191,17,Red,true);}
            Txt(r.autoRun?"▶▶   自动奔跑    B / S  停止":"Z   "+r.GaitName+"   /   "+r.SkyName+"      B 自动跑",48,H-145,16,r.autoRun?Orange:Mint,true);
        }
        regions.Clear();
        if(r.Panel&&!r.MapOpen)SuppliesPanel(r);
        if(r.mode==0&&!r.MapOpen){
            if(!r.Panel&&(r.bleeding||r.fracture)){
                Box(34,H-209,318,39,Ink,226);
                Txt((r.bleeding?"伤口失血  ":"")+(r.fracture?"腿部骨折  ":"")+"Tab 治疗",49,H-189,17,Orange,true);
            }
            DragOverlay(r);
        }
        if(r.MapOpen){
            Box(0,0,W,H,Ink,169);Box(cx-355,cy-387,710,774,0x0b191c,247);
            Txt("实时地图",cx-325,cy-350,24,White,true);Txt("北  ↑     /     "+r.SkyName+"   "+r.port.District(r.pos)+(r.mode==0?"    #"+r.seed.ToString("X8"):""),cx+325,cy-350,18,Mint,true,2);
            Tactical(cx-320,cy-318,640,r);
            CardLegend(cx,cy,r);ChartPanel(r,cx,cy);
        }
    }
    public bool SceneVisible=>screen==Page.Game||screen==Page.Pause;
    public void Paint(){
        actions.Clear();g.ResetTransform();g.ScaleTransform(scale,scale);
        g.Clear(SceneVisible?Color.Transparent:Col(Ink));
        if(SceneVisible)Hud();else Background();
        g.TranslateTransform(ox,oy);
        if(Preparing){ReadyPage();return;}
        switch(screen){
            case Page.Warehouse:Warehouse();break;
            case Page.Shop:Market();break;
            case Page.Outfit:Outfit();break;
            case Page.Modify:WorkshopScreen();break;
            case Page.Training:Training();break;
            case Page.Extraction:Extraction();break;
            case Page.Gear:Gear();break;
            case Page.History:Archive();break;
            case Page.Settings:Settings();break;
            case Page.Help:Manual();break;
            case Page.Pause:Pause();break;
            case Page.Results:Result();break;
            case Page.Confirm:
                Box(-ox,-oy,W,H,Ink,210);Box(435,271,570,268,0x112124);
                Txt("清空全部本地训练档案？",720,347,25,White,true,1);
                Button(Act.Back,"取消",480,418,215,62);Button(Act.Erase,"确认清空",745,418,215,62,true);break;
        }
    }
}
}
