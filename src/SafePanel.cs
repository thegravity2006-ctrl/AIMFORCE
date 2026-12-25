using System;
namespace Forge {
partial class Interface {
    // Small line drawings remain legible in the one-cell slots.
    void ItemGlyph(int k,float x,float y,int c){
        void L(float a,float b,float u,float v,float w=2){Line(x+a,y+b,x+u,y+v,c,w);}
        void R(float a,float b,float w,float h){Rim(x+a,y+b,w,h,c,245,1.7f);}
        if(Round.Healing(k)>0){
            R(-10,-7,20,15);R(-4,-10,8,3);L(-5,0,5,0,3);L(0,-5,0,5,3);
        }else if(k>=52){
            switch(Cargo.Slot(k)){
                case 0:
                    R(-8,-8,16,17);R(-4,-11,8,3);R(-5,0,10,6);L(-5,-4,5,-4);break;
                case 1:
                    R(-11,-4,22,12);L(-8,-5,-6,-10);L(8,-5,6,-10);L(-4,-4,-4,7);L(4,-4,4,7);L(-10,0,10,0);break;
                case 2:
                    L(-9,-8,0,-10);L(0,-10,9,-8);L(-9,-8,-7,5);L(9,-8,7,5);L(-7,5,0,10);L(7,5,0,10);L(-4,-3,4,-3);L(-4,1,4,1);break;
                default:
                    L(-10,3,-7,-6);L(-7,-6,-2,-9);L(-2,-9,6,-7);L(6,-7,9,2);L(-11,3,11,3);L(-7,4,-5,9);L(-5,9,-1,5);break;
            }
        }else if(k>=49){
            R(-10,-7,20,15);L(-10,-3,10,-3);
            for(int i=0;i<=k-49;i++)L(-5+i*5,0,-5+i*5,5,3);
        }else if(k>=39){
            L(-10,-2,7,-2,5);L(5,-2,12,-2);L(-7,-1,-9,7,4);
            if(Cargo.Width(k)==3){L(1,-1,3,6,4);L(-4,-6,2,-6,2);}
        }else if(k>=36){
            R(-11,-7,22,14);L(-10,-3,10,-3,3);L(-7,3,-2,3);
        }else if(k==14||k==32||k==15||k==8){
            R(-7,-7,14,14);R(-3,-3,6,6);
            for(int i=-1;i<=1;i++){L(i*5,7,i*5,10);L(i*5,-7,i*5,-10);}
        }else if(k==33||k==35||k==19||k==23||k==1||k==3){
            Circle(x,y,9,c,2);Circle(x,y,5,c,1.6f);L(0,0,0,-5);L(0,0,4,2);
        }else if(k==25||k==28||k==31||k==34){
            R(-8,-9,16,18);for(int j=-1;j<2;j++)L(-5,j*4,4,j*4,1.6f);
        }else{
            L(-10,-5,0,-10);L(0,-10,10,-5);L(-10,-5,0,0);L(10,-5,0,0);
            L(-10,-5,-10,5);L(10,-5,10,5);L(-10,5,0,10);L(10,5,0,10);L(0,0,0,10);
        }
    }
    string ItemHint(Round r,Find f){
        if(f==null)return "搜索后可挑选要带走的物资";
        int k=f.item;
        if(r.FirstCard(k))return "首次获得会自动存入卡包，不占格";
        if(k>=36&&k<=38)return "重复卡片可带回仓库出售";
        if(Round.Healing(k)>0)return "治疗用品    恢复 "+Round.Healing(k)+" 点生命";
        if(k>=52){
            int type=Cargo.Slot(k),tier=Cargo.Tier(k);
            return type<2?"带出后装备可增加 "+r.user.BonusSlots(type,tier)+" 格容量":"带出后可装备    "+tier+" 级"+(type==2?"护甲":"头盔");
        }
        if(k>=49)return "弹药等级 "+(k-48)+"    等级越高穿透越强";
        return k>=39?"Y 直接持用，或拖到武器栏":"军需处回收    每格约 "+(f.value/Cargo.Size(k)).ToString("N0");
    }
    void SafePanel(Round r,Find focus,float x,float y){
        const int w=288;
        bool card=focus!=null&&r.FirstCard(focus.item),stored=focus!=null&&focus.safe;
        bool preview=focus!=null&&!card&&!stored;
        var plan=r.layout;
        var state=plan.Update(r.bag,preview?focus.item:-1,r.Pack?r.packRow:-1);
        bool fits=state==FitState.Ready;
        bool canRemove=stored&&r.HasRoom(focus.item,false);
        Box(x,y,w,492,Ink,247);Box(x,y,w,3,Mint);
        Txt("安全箱",x+20,y+32,22,White,true);
        Num(plan.count+" / 9",x+w-19,y+34,23,Mint,2);
        Txt("撤离失败仍可保留箱内物资",x+20,y+61,15,Gray);
        const int cell=77;
        float left=x+28.5f,top=y+84;
        for(int i=0;i<9;i++){
            float ax=left+i%3*cell,ay=top+i/3*cell;
            Box(ax+2,ay+2,cell-4,cell-4,0x192c30);
            Rim(ax+2,ay+2,cell-4,cell-4,0x355057);
            Line(ax+33,ay+38.5f,ax+44,ay+38.5f,Gray,1,83);
            Line(ax+38.5f,ay+33,ax+38.5f,ay+44,Gray,1,83);
        }
        for(int i=0;i<plan.items.Count;i++){
            int k=plan.items[i],row=plan.rows[i],id=plan.start[i];
            bool ghost=i==plan.incoming,sel=!ghost&&stored&&row==r.packRow;
            int tint=ghost?Mint:Round.Grades[Round.Grade(k)];
            float a=left+id%3*cell+2,b=top+id/3*cell+2,bw=cell*Cargo.Width(k)-4,bh=cell*Cargo.Height(k)-4;
            Box(a,b,bw,bh,0x102126);Fade(a,b,bw,bh,tint,ghost?58:93,21,true);
            if(ghost){
                for(float n=0;n<bw;n+=12){
                    Line(a+n,b,a+Math.Min(bw,n+7),b,Mint,2);
                    Line(a+n,b+bh,a+Math.Min(bw,n+7),b+bh,Mint,2);
                }
                for(float n=0;n<bh;n+=12){
                    Line(a,b+n,a,b+Math.Min(bh,n+7),Mint,2);
                    Line(a+bw,b+n,a+bw,b+Math.Min(bh,n+7),Mint,2);
                }
            }else Rim(a,b,bw,bh,sel?White:tint,sel?255:171,sel?2.5f:1.3f);
            if(ghost)Txt("预览",a+5,b+11,12,Mint,true);
            else Num((row+1).ToString("00"),a+6,b+12,13,tint);
            IconAt(k,a+4,b+13,bw-8,bh-38);
            Txt(Round.Items[k],a+bw*.5f,b+bh-14,bw<90?13:16,White,true,1);
        }
        string msg=focus==null?"T 可在背包和安全箱间转移":card?"新卡将自动存入卡包":
            stored?canRemove?"T  移回背包，取消保护":"背包空间不足，暂时无法移出":
            state==FitState.Weapon?"武器不能放入安全箱":
            !fits?state==FitState.Full?"安全箱还差 "+(plan.count+Cargo.Size(focus.item)-9)+" 格":"缺少连续的 "+Cargo.Format(focus.item)+" 空间":
            r.AutoSafe(focus)?"单格超限，拾取时自动保护":
            "T  存入虚线区    +"+Cargo.Size(focus.item)+" 格";
        bool warning=!fits||stored&&!canRemove;
        Box(x+17,y+329,w-34,37,warning?0x402c26:0x173b37);
        Txt(msg,x+w*.5f,y+347,16,warning?Orange:Mint,true,1);
        Txt("已保护价值",x+21,y+397,16,Gray);Num(plan.value.ToString("N0"),x+w-20,y+398,23,Mint,2);
        Line(x+20,y+423,x+w-20,y+423,Gray,1,72);
        Txt("预计带出",x+21,y+454,18,White,true);Num(r.CargoValue.ToString("N0"),x+w-20,y+455,26,White,2);
    }
    void RevealArc(Find f,float x,float y,float radius){
        Circle(x,y,radius,0x40575c,2);
        float t=1-f.revealLeft/f.revealTime;
        using(var pen=new System.Drawing.Pen(Col(Mint),2.5f))
            g.DrawArc(pen,x-radius,y-radius,2*radius,2*radius,-90,Math.Max(6,t*360));
        float phase=f.revealLeft*-8;
        Dot(x+radius*(float)Math.Cos(phase),y+radius*(float)Math.Sin(phase),2.7f,White);
    }
    void StockList(Round r,bool bag,float x,float y,float width){
        var source=bag?null:r.loot[r.opened];
        var list=bag?r.bag:source.contents;
        int index=bag?r.packRow:r.selection;
        bool active=bag==r.Pack;
        var focus=index>=0&&index<list.Count?list[index]:null;
        int color=bag?Mint:Orange;
        Box(x,y,width,492,Ink,247);Box(x,y,width,3,active?color:Dim);
        Txt(bag?"随身物资":source.source,x+20,y+32,22,White,true);
        Txt(bag?"背包 "+r.LoadSize(false)+" / "+r.Capacity+" 格":list.Count+" 件    随身剩余 "+(r.Capacity-r.LoadSize(false))+" 格",x+width-20,y+32,16,color,true,2);
        float right=x+width-22;
        Txt(bag?"序号":"按键",x+18,y+68,14,Gray);Txt("物品",x+100,y+68,14,Gray);
        Txt("占格",right-134,y+68,14,Gray,false,1);Txt("价值",right,y+68,14,Gray,false,2);
        const int limit=10;
        int first=Math.Max(0,Math.Min(index-4,list.Count-limit));
        for(int i=first;i<Math.Min(first+limit,list.Count);i++){
            var item=list[i];float top=y+85+(i-first)*31;
            if(item.Hidden){
                Box(x+16,top,width-32,29,i==index?0x294342:0x16272c);
                RevealArc(item,x+42,top+14,9);
                Txt("辨认中",x+81,top+14,15,Gray);
                float progress=1-item.revealLeft/item.revealTime;
                Box(x+182,top+13,138,3,0x41595d);Box(x+182,top+13,138*progress,3,Mint);
                Num(item.revealLeft.ToString("0.00")+" s",right,top+15,16,Mint,2);
                continue;
            }
            int tint=Round.Grades[item.rank];
            bool chosen=i==index&&active;
            Box(x+16,top,width-32,29,chosen?0x254944:0x192c30,chosen?255:224);
            Box(x+16,top,3,29,tint);
            if(chosen)Rim(x+16,top,width-32,29,Mint,193);
            Num(bag?(i+1).ToString("00"):i>9?"·":(i==9?0:i+1).ToString(),x+37,top+16,15,chosen?White:Gray,1);
            IconAt(item.item,x+51,top+1,43,27);
            Bind(x+16,top,width-32,30,Round.ChestZone,item);
            Txt(item.name,x+100,top+14,16,tint,true);
            Txt(Cargo.Format(item.item),right-134,top+15,14,Gray,false,1);
            if(item.safe)Txt("保",right-91,top+14,14,Mint,true,1);
            if(r.FirstCard(item.item))Txt("卡",right-91,top+14,14,Mint,true,1);
            Num(item.value.ToString("N0"),right,top+16,17,White,2);
        }
        if(list.Count==0)Txt("尚未拾取物品",x+width*.5f,y+218,18,Gray,false,1);
        else if(list.Count>limit){
            Box(x+width-9,y+85,3,308,Dim);
            Box(x+width-9,y+85+308f*first/list.Count,3,308f*limit/list.Count,Mint);
        }
        if(focus!=null&&!focus.Hidden&&list.Count<=6){
            int id=focus.item;float px=right-105;
            for(int i=0;i<Cargo.Height(id);i++)for(int j=0;j<Cargo.Width(id);j++)
                Box(px+j*12,y+352+i*12,10,10,Round.Grades[focus.rank],200);
            Txt(focus.name,x+22,y+347,18,Round.Grades[focus.rank],true);
            Txt(ItemHint(r,focus),x+22,y+376,15,Gray);
            Txt(Cargo.Format(id),right,y+370,16,White,true,2);
        }
        Line(x+20,y+404,x+width-20,y+404,Gray,1,79);
        if(!active){
            Txt("Tab 管理随身物资",x+21,y+430,16,White,true);
            Txt("Tab 关闭两侧面板",x+21,y+460,15,Gray);
        }else if(bag){
            Txt("滚轮选择    T 转移    E 使用药品"+(r.Choosing?"    X 放回":""),x+21,y+430,16,Mint,true);
            Txt("Tab 返回    保 = 已在安全箱    对局继续",x+21,y+460,15,Gray);
        }else{
            if(focus!=null&&focus.Hidden){
                Txt("辨认中，可先拿取已显示物资",x+21,y+430,16,Mint,true);
                Txt("滚轮选择    Tab 展开两侧    右键 / Esc 关闭",x+21,y+460,15,Gray);
                return;
            }
            bool fits=focus!=null&&(r.FirstCard(focus.item)||r.HasRoom(focus.item,false));
            Txt(focus!=null&&Round.Weapon(focus.item)?"Y 直接装备    F 收入背包    Tab 拖动配装":focus!=null&&r.FirstCard(focus.item)?"左键 / F 或 T 收入卡包    X 全拿":fits?"左键 / F 拿取    T 存安全箱    X 全拿":"随身空间不足    可查看安全箱或按 Tab 整理",x+21,y+430,16,fits?Mint:Orange,true);
            Txt("滚轮选择    数字键拿取    Tab 背包    右键 / Esc 关闭",x+21,y+460,15,Gray);
        }
    }
    void SuppliesPanel(Round r){
        if(r.Pack){InventoryBoard(r);return;}
        float x=(W-786)*.5f,y=H*.5f-240;
        StockList(r,false,x,y,486);
        var list=r.loot[r.opened].contents;
        SafePanel(r,r.selection>=0&&r.selection<list.Count&&!list[r.selection].Hidden?list[r.selection]:null,x+498,y);
        Bind(x+512,y+75,259,244,Round.Safe);
        Box(x+15,y+500,458,38,Ink,240);
        Txt("Tab   打开个人状态与拖动整理",x+244,y+519,17,Mint,true,1);
        Bind(x+15,y+500,458,38,25);
    }
}
}
