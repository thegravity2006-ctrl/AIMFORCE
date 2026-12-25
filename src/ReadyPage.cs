using System;
using System.Collections.Generic;
using System.Drawing;
namespace Forge {
partial class Interface {
    sealed class StoreHit {
        public int kind,cell,k;
        public RectangleF bounds;
        public Reservation ticket;
        public Find item;
    }
    readonly List<StoreHit> stores=new List<StoreHit>();
    public bool details,manual,arsenal;
    public int stackPage;
    public bool Preparing=>screen==Page.Lobby||screen==Page.Warehouse&&!details||screen==Page.Outfit&&!manual&&!fitting;
    public bool DragReady=>held!=null;
    StoreHit held;
    Round ready;
    float handX,handY,grabX,grabY;
    int stampReady=-1;
    Bitmap operatorView;
    Preview dressingView;
    public void ClearHold(){held=null;}
    void Area(int kind,float x,float y,float w,float h,int item=-1,int cell=0,Reservation ticket=null,Find piece=null){
        stores.Add(new StoreHit{kind=kind,k=item,bounds=new RectangleF(x,y,w,h),cell=cell,ticket=ticket,item=piece});
    }
    StoreHit SlotAt(){
        for(int i=stores.Count-1;i>=0;i--)if(stores[i].bounds.Contains(handX,handY))return stores[i];
        return null;
    }
    public void ReadyMove(int x,int y,int w,int h){
        if(w<=0||h<=0)return;handX=x*W/w-ox;handY=y*H/h-oy;
    }
    public bool ReadyDown(){
        if(!Preparing)return false;
        held=SlotAt();if(held==null||held.k<0){held=null;return false;}
        grabX=handX;grabY=handY;feedback="";return true;
    }
    public void ReadyDrop(){
        if(held==null)return;
        var a=held;held=null;var b=SlotAt();
        if(!Preparing||b==null||a.k<0)return;
        bool tap=Math.Abs(handX-grabX)+Math.Abs(handY-grabY)<6;
        if(tap){
            if(a.kind==18){
                if(a.k>=39&&a.k<=48)b=new StoreHit{kind=14+slot};
                else if(a.k>=52&&a.k!=56)b=new StoreHit{kind=10+Cargo.Slot(a.k)};
                else if(a.k>=36&&a.k<=38)b=new StoreHit{kind=16};
                else if(a.k>=49&&a.k<=51&&a.ticket!=null){feedback=u.Claim(u.shipments.IndexOf(a.ticket.source),a.ticket.row)?"弹药已转入配装":"无法领用";return;}
                else if(ready.Space(a.k,out int zone,out int cell))b=new StoreHit{kind=zone,cell=cell};
                else {feedback="没有合适空格，可手动拖入安全箱";return;}
            }else if(a.kind==14||a.kind==15){slot=a.kind-14;arsenal=true;stackPage=0;return;}
            else b=new StoreHit{kind=17};
        }
        if(b.kind==17||b.kind==18){
            if(a.kind<6&&a.ticket!=null){
                a.ticket.Cancel();u.Save();feedback="已移回仓库";
            }else if(a.kind>=10&&a.kind<14&&u.Wear(a.kind-10)){
                u.TogglePart(a.kind-10);arsenal=false;feedback="已卸下，物品留在仓库";
            }else if(a.kind==15){u.Outfit(1,-1);feedback="已卸下副武器";}
            else if(a.kind==14)feedback="请保留一把主武器";
            return;
        }
        if(b.kind==14||b.kind==15){
            if(a.k<39||a.k>48){feedback="请选择武器";return;}
            feedback=u.SelectWeapon(b.kind-14,a.k-39,a.ticket)?"已配备 "+Round.Items[a.k]:"请先购买或从对局带出";return;
        }
        if(b.kind>=10&&b.kind<14){
            int pos=b.kind-10;
            if(a.k>=52&&a.k!=56&&Cargo.Slot(a.k)==pos){
                if(a.ticket!=null&&u.SetGear(a.ticket,pos)){feedback="已换装，原装备已入库";return;}
                if(u.Own(pos)&&!u.Wear(pos)){u.TogglePart(pos);feedback="已穿戴";return;}
            }
            feedback="请拖入对应部位的装备";return;
        }
        if(a.ticket==null){feedback="请从库存选择可携带物资";return;}
        if(b.kind==16){
            if(a.k>=36&&a.k<=38&&!u.HasCard(a.k-36)){
                a.ticket.Use();u.AcquireCard(a.k-36,false);feedback="已存入卡包    20 / 20";
            }else feedback="仅可存入尚未持有的钥匙卡";
            return;
        }
        if(b.kind>=0&&b.kind<6){
            int dest=b.cell;
            if(a.item!=null){
                int w=ready.WidthOf(a.kind),dx=a.cell%w-a.item.cell%w,dy=a.cell/w-a.item.cell/w;
                if(dest%ready.WidthOf(b.kind)>=dx&&dest/ready.WidthOf(b.kind)>=dy)dest-=dx+dy*ready.WidthOf(b.kind);
            }
            if(b.kind==Round.Safe&&Round.Weapon(a.k)){feedback="武器不能放入安全箱";return;}
            if(!ready.CanPlace(a.k,b.kind,dest,a.item)){feedback="空间不足或超出分区边界";return;}
            a.ticket.source.planned[a.ticket.row]=100*b.kind+dest;u.Save();
            feedback=b.kind==5?"已预装到安全箱":"已加入本局配装";
        }
    }
    void ReadyTile(int k,float x,float y,float w,float h,int condition=-1){
        int c=Round.Grades[Round.Grade(k)];
        Box(x,y,w,h,0x101b21);Fade(x,y,w,h,c,46,100,true);Rim(x,y,w,h,c,105);
        bool compact=h<59;
        IconAt(k,x+2,y+2,w-4,h-(compact?15:22));
        string name=Round.Items[k];
        if(w<61&&name.Length>4)name=name.Substring(0,4);
        Box(x,y+h-(compact?14:18),w,compact?14:18,Ink,181);
        Txt(name,x+w/2,y+h-(compact?7:10),compact?11:14,White,true,1);
        if(condition>=0&&Find.MaxWear(k)>0){
            Box(x,y,w*condition/Find.MaxWear(k),3,condition>0?Mint:Red);
            Num(condition+"/"+Find.MaxWear(k),x+w-4,y+12,12,White,2);
        }
    }
    void ReadyRegion(int z,float x,float y,float size){
        int w=ready.WidthOf(z),h=ready.HeightOf(z);
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            float a=x+i*size,b=y+j*size;
            Box(a,b,size-3,size-3,z==5?0x16332f:0x1c2b33);
            Rim(a,b,size-3,size-3,Gray,62);
        }
        foreach(var item in ready.bag)if(item.zone==z)
            ReadyTile(item.item,x+item.cell%w*size,y+item.cell/w*size,Cargo.Width(item.item)*size-3,Cargo.Height(item.item)*size-3,item.condition);
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            Find found=null;
            foreach(var item in ready.bag)if(item.zone==z&&i>=item.cell%w&&j>=item.cell/w&&i<item.cell%w+Cargo.Width(item.item)&&j<item.cell/w+Cargo.Height(item.item)){found=item;break;}
            float a=x+i*size,b=y+j*size;
            Area(z,a,b,size,size,found?.item??-1,j*w+i,found==null?null:ready.reservations[found],found);
            if(held!=null&&handX>=a&&handX<a+size&&handY>=b&&handY<b+size){
                int c=held.ticket!=null&&ready.CanPlace(held.k,z,j*w+i,held.item)?Mint:Orange;
                Rim(a,b,size*Math.Min(w-i,Cargo.Width(held.k))-3,size*Math.Min(h-j,Cargo.Height(held.k))-3,c,255,2);
            }
        }
    }
    void ReadyPart(int part,float x,float y,float w,float h){
        var f=ready.wornItems[part];
        Area(10+part,x,y,w,h,f?.item??-1);
        if(f!=null)ReadyTile(f.item,x,y,w,h,f.condition);
        else{
            Box(x,y,w,h,0x1a2c32,231);Rim(x,y,w,h,Gray,81);
            ItemGlyph(Cargo.Product(part,1),x+w/2,y+h*.36f,Dim);
            Txt(Profile.Parts[part],x+w*.5f,y+h*.76f,14,Gray,true,1);
            Region(Act.Shop,x,y,w,h);
        }
        if(held!=null&&held.k>=52&&held.k!=56&&Cargo.Slot(held.k)==part)Rim(x,y,w,h,Mint,255,2);
    }
    void ReadyCharacter(){
        int stamp=u.gear+1;
        for(int i=0;i<4;i++)stamp=stamp*4+ready.Level(i);
        if(stampReady!=stamp){
            if(dressingView==null)dressingView=new Preview(642,912);
            if(mannequin==null)mannequin=new Mesh();
            mannequin.count=0;Avatar.Draw(mannequin,ready,null,false,false,true);
            operatorView=dressingView.Render(0,.908f,.042f,1.03f,0,0,operatorView,mannequin);
            stampReady=stamp;
        }
        Fade(28,105,428,545,0x1e353d,88,241,true);
        Num("LANCHUAN    /    01",49,130,14,Mint);
        Txt("岚川河谷",48,167,31,White,true);
        TierButtons(194,142,68);
        Txt(u.classified?"机密  ·  刷卡 −2   /   更多干员和高价值物资":"普通  ·  刷卡 −1   /   20 分钟   ·   随机天气",49,201,15,u.classified?Orange:Gray);
        g.DrawImage(operatorView,38,211,309,439);
        ReadyPart(3,340,125,99,97);ReadyPart(2,340,233,99,110);
        Button(Act.Modify,"改枪",339,366,101,40);
        Button(413,"试穿",339,416,101,40);
        Button(Act.Plan,"地图",339,466,101,40);
        for(int j=0;j<2;j++){
            int id=j==0?u.gear:u.secondary;
            int x=36+j*211;
            Box(x,662,204,92,0x142429,241);
            Rim(x,662,204,92,held!=null&&held.k>=39&&held.k<49?Mint:Gray,154);
            Area(14+j,x,662,204,92,id<0?-1:39+id);
            if(id>=0)IconAt(39+id,x+28,666,165,57);
            Num("0"+(j+1),x+8,678,14,Mint);
            Txt(id<0?"拖入副武器":Catalog.Gear[id],x+102,737,16,White,true,1);
            if(id<0)Region(412,x,662,204,92);
        }
    }
    void ReadyStores(){
        const int x=919,y=188,dim=56,width=8,height=7;
        Box(898,104,490,565,Ink,236);
        Txt("仓库",914,128,21,White,true);
        Txt(u.Stored+" / 112 格",979,129,16,u.Stored>112?Orange:Mint,true);
        Button(418,"出售",1099,110,92,33);
        Num(u.tokens.ToString("N0"),1314,128,23,Orange,2);
        Txt("魔拉",1323,128,16,Orange,true);
        Button(410,"库存",914,149,93,32,!arsenal);
        Button(411,"武器",1013,149,94,32,arsenal);
        Button(414,"逐局明细",1115,149,135,32);
        Button(415,"全部配装",1257,149,114,32);
        Area(17,x,y,dim*width,dim*height);
        for(int i=0;i<width;i++)for(int j=0;j<height;j++){
            Box(x+i*dim,y+j*dim,dim-2,dim-2,0x1a2930,219);
            Rim(x+i*dim,y+j*dim,dim-2,dim-2,Dim,63);
        }
        int pageNo=0,count=0;
        bool[] used=new bool[width*height];
        void Place(int k,Reservation ticket=null){
            int w=Cargo.Width(k),h=Cargo.Height(k),pos=-1;
            while(pos<0){
                for(int j=0;j<=height-h&&pos<0;j++)for(int i=0;i<=width-w&&pos<0;i++){
                    bool fits=true;
                    for(int v=0;v<h;v++)for(int t=0;t<w;t++)if(used[(j+v)*width+i+t])fits=false;
                    if(fits)pos=j*width+i;
                }
                if(pos<0){pageNo++;Array.Clear(used,0,used.Length);}
            }
            for(int v=0;v<h;v++)for(int t=0;t<w;t++)used[pos+v*width+t]=true;
            count++;
            if(pageNo!=stackPage)return;
            int a=x+pos%width*dim,b=y+pos/width*dim;
            ReadyTile(k,a,b,dim*w-2,dim*h-2,ticket!=null?ticket.source.WearAt(ticket.row):k>=52&&k!=56?u.Durability(Cargo.Slot(k)):-1);
            Area(18,a,b,dim*w,dim*h,k,0,ticket);
        }
        if(arsenal){
            for(int i=0;i<10;i++)if(u.HasWeapon(i))Place(39+i);
        }else{
            for(int i=0;i<4;i++)if(u.Own(i)&&!u.Wear(i))Place(Cargo.Product(i,u.grades[i]));
            foreach(var s in u.shipments)for(int i=0;i<s.items.Count;i++)
                if(!s.sold[i]&&!s.planned.ContainsKey(i))Place(s.items[i],new Reservation(s,i));
            if(count==0){
                Box(x+22,y+183,414,90,Ink,237);
                Txt("暂无库存",x+229,y+210,20,White,true,1);
                Txt("撤离带回物资，或从军需处购买装备",x+229,y+248,16,Gray,false,1);
            }
        }
        if(!arsenal)pageNo=Math.Max(1,pageNo);
        if(stackPage>pageNo){stackPage=pageNo;ReadyStores();return;}
        Txt(arsenal?"仅显示已持有武器，点击或拖动配备":u.Stored>112?"库存超量，物资已暂存。请出售后再购买。":"右键出售    ·    单击配装    ·    拖动放置",x+4,605,15,u.Stored>112?Orange:Gray);
        Txt(count+" 件    /    "+(stackPage+1)+" · "+(pageNo+1),x+4,657,14,Gray);
        if(stackPage>0)Button(416,"上一页",1160,648,97,32);
        if(stackPage<pageNo)Button(417,"下一页",1267,648,99,32);
    }
    public void ReadyPage(){
        Header();stores.Clear();
        ready=new Round(u,port,1,33){pos=V.Y*1.58f,yaw=0,pitch=-.06f,age=.5f,grounded=false};
        ready.Dress();ready.LoadPrepared(false);
        ReadyCharacter();
        Box(470,104,413,650,Ink,238);
        int value=ready.value+Profile.Price[39+u.gear]+(u.secondary<0?0:Profile.Price[39+u.secondary]);
        for(int j=0;j<4;j++)if(ready.wornItems[j]!=null)value+=ready.wornItems[j].value;
        Txt("装备价值",487,129,17,White,true);
        Num(value.ToString("N0"),585,131,23,Mint);
        Txt("随身 "+ready.LoadSize(false)+" / "+ready.Capacity+" 格",862,129,15,Gray,true,2);
        void Title(string title,int top){
            Box(484,top,384,27,0x1c3037);Box(484,top,3,27,Mint);
            Txt(title,495,top+13,15,White,true);
        }
        Title("胸挂",153);ReadyPart(1,487,188,83,79);
        if(ready.Level(1)==0)Txt("可拖入胸挂开启分区",596,229,16,Gray);
        else for(int z=1;z<=3;z++)ReadyRegion(z,582+(z-1)*94,188,41);
        Title("口袋    /    5 格",277);ReadyRegion(0,488,312,50);
        Title("背包",370);ReadyPart(0,488,406,91,111);
        if(ready.Level(0)==0)Txt("可拖入背包增加容量",605,458,16,Gray);
        else ReadyRegion(4,605,406,41);
        Title("门禁卡包                          安全箱    "+ready.LoadSize(true)+" / 9",579);
        Area(16,484,611,183,137);
        for(int j=0;j<3;j++){
            Box(487+j*57,619,53,57,0x1e3136);
            if(u.HasCard(j))IconAt(36+j,490+j*57,621,47,36);
            Txt(AccessRoom.Codes[j],513+j*57,664,13,u.HasCard(j)?Profile.CardColors[j]:Dim,true,1);
            if(u.HasCard(j))Num(u.uses[j]+"/20",513+j*57,690,14,u.uses[j]<(u.classified?2:1)?Orange:Mint,1);
        }
        Txt("撤离失败仍保留",490,723,15,Mint);
        ReadyRegion(5,699,615,46);
        ReadyStores();
        Button(Act.Shop,"军需处",899,691,134,63);ActionButton(Act.Start,"开始行动",1046,688,343);
        Txt(feedback.Length==0?"拖动物资到穿戴栏或格子，拖回仓库可卸下。点击物品可快速配装。":feedback,44,781,16,feedback.Length>0?Orange:Gray,true);
        Txt("F  模型预览    /    1  靶场    /    3  军需处",1384,781,15,Gray,false,2);
        if(SalePending){SalePanel();return;}
        if(held!=null){
            float x=Round.Clamp(handX+10,0,1270),y=Round.Clamp(handY+10,0,700);
            ReadyTile(held.k,x,y,153,98);
        }else{
            var tip=SlotAt();
            if(tip!=null&&tip.k>=0){
                float a=Round.Clamp(handX+14,0,1220),b=Round.Clamp(handY+14,0,728);
                Box(a,b,210,71,Ink,248);Rim(a,b,210,71,Gray,135);
                Txt(Round.Items[tip.k]+"    "+Cargo.Format(tip.k),a+12,b+20,16,Round.Grades[Round.Grade(tip.k)],true);
                Txt("价值   "+Profile.Price[tip.k].ToString("N0")+" 魔拉",a+12,b+49,15,White);
            }
        }
    }
}
}
