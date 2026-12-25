using System;
using System.Collections.Generic;
using System.Drawing;
namespace Forge {
partial class Interface {
    struct InventoryHit {
        public RectangleF rect;
        public int zone,cell;
        public Find item;
    }
    readonly List<InventoryHit> regions=new List<InventoryHit>();
    InventoryHit origin;
    float pointerX,pointerY,beginX,beginY;
    public bool MovingItem=>origin.item!=null;
    public void CancelItem(){origin=default;}
    void Bind(float x,float y,float w,float h,int zone,Find f=null,int cell=-1){
        regions.Add(new InventoryHit{rect=new RectangleF(x,y,w,h),zone=zone,item=f,cell=cell});
    }
    InventoryHit Under(){
        for(int i=regions.Count-1;i>=0;i--)if(regions[i].rect.Contains(pointerX,pointerY))return regions[i];
        return new InventoryHit{zone=-1,cell=-1};
    }
    public void BagMove(int x,int y,int w,int h){
        if(w<=0||h<=0)return;
        pointerX=x*W/w;pointerY=y*H/h;
    }
    public void BagDown(bool right){
        CancelItem();var hit=Under();var r=round;
        if(r==null||!r.Panel||r.done||r.MapOpen)return;
        if(hit.zone==24){r.CancelCare();return;}
        if(hit.zone==25){r.TogglePack();return;}
        if(right&&!r.Pack){r.CloseCase();return;}
        if(r.Busy)return;
        if(hit.zone==20){r.Heal();return;}
        if(hit.zone==21){r.Care(null,1);return;}
        if(hit.zone==22||hit.zone==23){r.Care(null,hit.zone-20);return;}
        if(hit.zone==26){r.Heal(true);return;}
        if(hit.item==null)return;
        int row=r.bag.IndexOf(hit.item);
        if(row>=0)r.packRow=row;
        if(hit.zone==Round.ChestZone&&r.Choosing){
            int item=r.loot[r.opened].contents.IndexOf(hit.item);
            if(item<0)return;
            r.selection=item;
        }
        if(right){
            if(row>=0)r.Secure();
            else if(hit.zone==Round.ChestZone&&r.Choosing)r.Take(r.selection);
            return;
        }
        origin=hit;beginX=pointerX;beginY=pointerY;
    }
    public void BagUp(){
        if(!MovingItem)return;
        var src=origin;CancelItem();var dest=Under();var r=round;
        if(r==null||!r.Panel||r.done||r.MapOpen||r.Busy)return;
        var f=src.item;
        if(Math.Abs(pointerX-beginX)+Math.Abs(pointerY-beginY)<5){
            if(src.zone==Round.ChestZone&&r.Choosing&&r.loot[r.opened].contents.Contains(f))
                r.Take(r.loot[r.opened].contents.IndexOf(f));
            return;
        }
        if(dest.zone<0)return;
        if(dest.zone==22||dest.zone==23)dest.zone-=10;
        if(dest.zone==30||dest.zone==31){
            if(!Round.Weapon(f.item))r.CannotMove();else r.HoldWeapon(f,dest.zone-30);
            return;
        }
        if(dest.zone==Round.Safe&&Round.Weapon(f.item)){r.WeaponWarning();return;}
        bool moved=false;
        if(dest.zone==Round.GroundZone)moved=r.Drop(f);
        else if(dest.zone==Round.ChestZone)moved=r.ToBox(f);
        else if(dest.zone>=10&&dest.zone<=13)moved=r.SwapGear(f,dest.zone-10);
        else if(dest.zone>=0&&dest.zone<=Round.Safe){
            int z=dest.zone,at=dest.cell;
            if(src.zone>=0&&src.zone<=Round.Safe&&src.cell>=0){
                int w=r.WidthOf(src.zone);
                int ox=src.cell%w-f.cell%w,oy=src.cell/w-f.cell/w;
                if(at%r.WidthOf(z)>=ox&&at/r.WidthOf(z)>=oy)at-=ox+oy*r.WidthOf(z);
            }
            if(src.zone==Round.ChestZone&&z==Round.Safe&&at<0&&r.Choosing){
                int row=r.loot[r.opened].contents.IndexOf(f);
                if(row>=0)r.Take(row,true);
                return;
            }
            moved=src.zone==30||src.zone==31?r.StowWeapon(f,z,at):src.zone>=10&&src.zone<=13?r.Unequip(f,z,at):r.Stow(f,z,at);
        }
        if(!moved)r.CannotMove();
    }
    void CellGroup(Round r,int z,float x,float y,int cellSize){
        int w=r.WidthOf(z),h=r.HeightOf(z);
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            float a=x+i*cellSize,b=y+j*cellSize;
            Box(a,b,cellSize-3,cellSize-3,z==Round.Safe?0x183932:0x1c3034);
            Rim(a,b,cellSize-3,cellSize-3,z==Round.Safe?Mint:Gray,z==Round.Safe?98:49);
            Line(a+cellSize*.5f-6,b+cellSize*.5f-2,a+cellSize*.5f+3,b+cellSize*.5f-2,Gray,1,74);
            Line(a+cellSize*.5f-1.5f,b+cellSize*.5f-6.5f,a+cellSize*.5f-1.5f,b+cellSize*.5f+2.5f,Gray,1,74);
        }
        foreach(var f in r.bag)if(f.zone==z&&f.cell>=0){
            int color=Round.Grades[f.rank];
            float a=x+f.cell%w*cellSize,b=y+f.cell/w*cellSize;
            float sx=cellSize*Cargo.Width(f.item)-3,sy=cellSize*Cargo.Height(f.item)-3;
            bool sel=r.bag.IndexOf(f)==r.packRow;
            Box(a,b,sx,sy,0x102126);Fade(a,b,sx,sy,color,85,14,true);
            Rim(a,b,sx,sy,sel?White:color,sel?255:155,sel?2:1);
            IconAt(f.item,a+3,b+2,sx-6,sy-19);
            string shortName=f.name.Length>5?f.name.Substring(0,4):f.name;
            Box(a,b+sy-17,sx,17,Ink,186);
            Txt(sx>86?f.name:shortName,a+sx/2,b+sy-9,sx>86?14:12,color,true,1);
            if(f.Maximum>0)Box(a+4,b+4,(sx-8)*f.condition/f.Maximum,3,Mint);
        }
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            float a=x+i*cellSize,b=y+j*cellSize;
            Find holder=null;
            foreach(var t in r.bag)if(t.zone==z&&t.cell>=0&&i>=t.cell%w&&i<t.cell%w+Cargo.Width(t.item)&&j>=t.cell/w&&j<t.cell/w+Cargo.Height(t.item)){holder=t;break;}
            Bind(a,b,cellSize,cellSize,z,holder,j*w+i);
            if(MovingItem&&pointerX>=a&&pointerX<a+cellSize&&pointerY>=b&&pointerY<b+cellSize){
                int item=origin.item.item;
                bool ok=r.CanPlace(item,z,j*w+i,origin.item);
                int c=ok?Mint:Orange;
                float ww=Math.Min(w-i,Cargo.Width(item))*cellSize-3,hh=Math.Min(h-j,Cargo.Height(item))*cellSize-3;
                Box(a,b,ww,hh,c,56);Rim(a,b,ww,hh,c,244,2);
            }
        }
    }
    void GearStatus(Round r,float x,float y){
        Box(x,y,350,604,Ink,247);Box(x,y,350,3,Mint);
        Txt("生命",x+19,y+31,18,White,true);Num(r.health+" / 100",x+330,y+33,25,r.health>30?Mint:Red,2);
        Box(x+20,y+58,310,7,0x304243);Box(x+20,y+58,3.1f*r.health,7,r.health>30?Mint:Red);
        Txt(r.bleeding?"伤口失血  −1 / 4 秒":"无出血",x+20,y+91,16,r.bleeding?Red:Gray,true);
        Txt(r.fracture?"腿部骨折 · 减速":"无骨折",x+330,y+91,16,r.fracture?Orange:Gray,true,2);
        Txt("上次受伤  "+r.lastHit,x+20,y+119,15,Gray);
        Txt("维修包 × "+r.repairs,x+330,y+119,15,Gray,false,2);
        for(int n=0;n<4;n++){
            int slot=3-n;var f=r.wornItems[slot];float top=y+145+n*81;
            int c=f==null?Dim:Round.Grades[f.rank];
            Box(x+16,top,318,75,0x172c30);Box(x+16,top,3,75,c);
            Bind(x+16,top,318,75,10+slot,f);
            if(f!=null)IconAt(f.item,x+21,top+7,75,61);
            else{ItemGlyph(Cargo.Product(slot,1),x+58,top+36,Dim);}
            Txt(Profile.Parts[slot]+(f==null?"":"   "+r.Level(slot)+" 级"),x+101,top+21,17,c,true);
            if(f==null)Txt("可拖入装备",x+101,top+49,15,Gray);
            else if(slot<2)Txt("容量   "+r.user.BonusSlots(slot,r.Level(slot))+" 格",x+101,top+49,16,Gray);
            else{
                int tint=f.condition==0?Red:f.condition*3<f.Maximum?Orange:Mint;
                Txt("耐久 "+f.condition+" / "+f.Maximum,x+101,top+43,14,tint,true);
                Box(x+101,top+58,131,4,0x435353);Box(x+101,top+58,131f*f.condition/f.Maximum,4,tint);
                if(f.condition<f.Maximum){
                    Box(x+248,top+15,74,45,0x34504d);Txt("维修",x+285,top+37,16,Mint,true,1);
                    Bind(x+248,top+15,74,45,20+slot);
                }
            }
        }
        for(int i=0;i<2;i++){
            float a=x+16+163*i;
            Box(a,y+481,155,59,0x20423d);Bind(a,y+481,155,59,20+i);
            Txt(i==0?"药包  × "+r.Medicines:"手术包  × "+r.surgery,a+77,y+500,16,Mint,true,1);
            Txt(i==0?"止血  +40  ·  2.45 秒":"治骨折  ·  5.2 秒",a+77,y+524,14,White,false,1);
        }
        Txt("拖入对应栏位穿戴或交换装备",x+175,y+571,15,Gray,false,1);
    }
    void InventoryBoard(Round r){
        float x=(W-1320)/2,y=(H-604)/2;
        Box(0,0,W,H,0x051317,184);
        Txt("个人状态",x,y-47,31,White,true);
        Txt("对局继续    /    剩余 "+(int)Math.Ceiling(r.Remaining)+" 秒",x+173,y-41,17,Gray);
        Txt("Tab / Esc    收起",x+1319,y-44,18,White,true,2);
        Bind(x+1131,y-78,189,58,25);
        for(int j=0;j<2;j++){
            int id=j==0?r.primary:r.secondary;
            float a=x+463+297*j,top=y-81;
            Box(a,top,286,68,0x13252a,235);
            Rim(a,top,286,68,id==r.gear?Mint:Dim);
            if(id>=0)IconAt(id+Cargo.Gear,a+7,top+4,117,59);
            Txt((j+1)+"   "+(id<0?"空位":Catalog.Gear[id]),a+134,top+21,17,id==r.gear?Mint:White,true);
            Txt(r.carried[j]==null?"拖入武器换装":"战利品  ·  可拖回",a+134,top+47,14,Gray);
            Bind(a,top,286,68,30+j,r.carried[j]);
        }
        GearStatus(r,x,y);
        float mid=x+364;
        Box(mid,y,550,604,Ink,246);Box(mid,y,550,3,Orange);
        Txt("口袋",mid+19,y+29,19,White,true);
        Txt("5 个独立单格",mid+83,y+30,15,Gray);
        CellGroup(r,0,mid+20,y+51,57);
        Txt("预计带出",mid+528,y+55,15,Gray,false,2);Num(r.CargoValue.ToString("N0"),mid+528,y+87,26,Orange,2);
        Txt("胸挂",mid+20,y+139,19,White,true);
        int rig=r.Level(1);
        Txt(rig==0?"未装备":"分区容量  "+r.user.BonusSlots(1,rig)+" 格",mid+84,y+140,15,Gray);
        if(rig==0){
            Rim(mid+20,y+166,510,95,Gray,56);
            Txt("从军需处购买或拾取胸挂后拖入装备栏",mid+275,y+214,16,Gray,false,1);
        }else for(int i=1;i<=3;i++)CellGroup(r,i,mid+20+(i-1)*130,y+164,57);
        int protection=0;foreach(var t in r.bag)if(t.safe)protection+=t.value;
        Txt("背包",mid+20,y+308,19,White,true);
        Txt(r.Level(0)==0?"未装备":r.user.BonusSlots(0,r.Level(0))+" 格",mid+82,y+310,15,Gray);
        if(r.Level(0)==0){
            Rim(mid+20,y+334,282,223,Gray,56);
            Txt("装备背包可扩大容量",mid+161,y+446,16,Gray,false,1);
        }else CellGroup(r,4,mid+20,y+334,57);
        Txt("安全箱   "+r.LoadSize(true)+" / 9",mid+330,y+308,19,Mint,true);
        CellGroup(r,5,mid+330,y+334,65);
        Txt("失败保留   "+protection.ToString("N0"),mid+332,y+548,15,Mint,true);
        Txt("随身占用   "+r.LoadSize(false)+" / "+r.Capacity+" 格",mid+20,y+579,15,Gray);
        Txt(r.TierName+"  卡包   B1 "+r.user.uses[0]+"   G2 "+r.user.uses[1]+"   P3 "+r.user.uses[2],mid+529,y+579,15,Mint,true,2);
        float side=x+928;
        Box(side,y,392,604,Ink,247);Box(side,y,392,3,Gray);
        if(r.Choosing){
            var box=r.loot[r.opened];
            int slots=box.Slots;
            Txt(box.source,side+18,y+28,20,White,true);
            Txt(box.type==8?"地面":box.contents.Count+" / "+slots+" 件    空位 "+(slots-box.contents.Count),side+372,y+29,15,Gray,false,2);
            Bind(side+13,y+49,366,443,Round.ChestZone);
            for(int i=0;i<slots;i++){
                float a=side+14+(i%2)*184,b=y+52+(i/2)*63;
                if(i>=box.contents.Count){
                    Box(a,b,179,58,0x132327);Rim(a,b,179,58,0x395055,144);
                    Txt(box.type==8?"已拾取":"＋   空位",a+89,b+29,15,Dim,false,1);
                    continue;
                }
                var f=box.contents[i];
                if(f.Hidden){
                    Box(a,b,179,58,0x192c31);RevealArc(f,a+28,b+28,15);
                    Txt("辨认中",a+59,b+17,15,Gray,true);Num(f.revealLeft.ToString("0.00")+" s",a+59,b+40,15,Mint);
                    continue;
                }
                int tint=Round.Grades[f.rank];
                Box(a,b,179,58,0x183136);Box(a,b,3,58,tint);
                IconAt(f.item,a+6,b+4,55,50);Txt(f.name,a+66,b+17,15,tint,true);
                Txt(f.Maximum>0?f.condition+"/"+f.Maximum:Cargo.Format(f.item),a+66,b+40,13,Gray);
                Num(f.value.ToString("N0"),a+171,b+41,15,White,2);
                Bind(a,b,179,58,Round.ChestZone,f);
            }
            if(slots<14)Txt(box.type==8?"将物资拖入左侧格子或装备栏":"可将随身物资拖回空位",side+196,y+471,15,Gray,false,1);
        }else{
            Txt("当前配装",side+20,y+31,20,White,true);
            for(int j=0;j<2;j++){
                int weapon=j==0?r.primary:r.secondary;
                float b=y+59+j*88;
                Box(side+16,b,360,80,0x192c30);Bind(side+16,b,360,80,30+j,r.carried[j]);
                if(weapon>=0){
                    IconAt(weapon+39,side+22,b+5,165,70);
                    Txt(Catalog.Gear[weapon],side+198,b+26,18,White,true);
                    Txt((j==0?"主武器":"副武器")+"   /   "+r.ammo[weapon]+" 发",side+198,b+54,15,Gray);
                }else Txt("未配备副武器",side+180,b+40,16,Gray,false,1);
            }
            Txt("选中物资",side+21,y+264,18,Gray,true);
            if(r.packRow>=0&&r.packRow<r.bag.Count){
                var f=r.bag[r.packRow];
                IconAt(f.item,side+20,y+293,140,110);
                Txt(f.name,side+181,y+319,20,Round.Grades[f.rank],true);
                Txt(Cargo.Format(f.item)+" 格",side+181,y+353,16,Gray);
                Num(f.value.ToString("N0"),side+181,y+388,23,White);
                bool med=Round.Healing(f.item)>0;
                Txt(med?ItemHint(r,f)+"    "+Round.UseTime(f.item).ToString("0.##")+" 秒":ItemHint(r,f),side+19,y+434,16,Gray);
                if(med){Box(side+19,y+456,352,36,0x244940);Txt("使用选中药品    E",side+195,y+473,16,Mint,true,1);Bind(side+19,y+456,352,36,26);}
            }else Txt("拖动物资到空格或对应装备栏",side+196,y+371,16,Gray,false,1);
        }
        Box(side+16,y+510,360,74,MovingItem?0x61352f:0x342629);
        Rim(side+16,y+510,360,74,0xef8c6e,137);
        Txt("拖到这里丢在地上",side+196,y+548,18,0xffb999,true,1);
        Bind(side+16,y+510,360,74,Round.GroundZone);
        Txt("滚轮选择    右键 / T 保护    Y 装备武器    E 用药    G 快速治疗",x,y+649,16,White,true);
        if(r.noticeTime>0&&!r.Busy)Txt(r.notice,x+1319,y+649,18,Mint,true,2);
    }
    void DragOverlay(Round r){
        if(MovingItem){
            var f=origin.item;float x=Round.Clamp(pointerX+12,5,W-160),y=Round.Clamp(pointerY+12,4,H-99);
            Box(x,y,151,91,Ink,236);Rim(x,y,151,91,Round.Grades[f.rank]);
            IconAt(f.item,x+8,y+4,135,57);
            Txt(f.name+"   "+Cargo.Format(f.item),x+76,y+74,14,White,true,1);
        }
        if(r.Busy){
            float x=W/2-181,y=H-93;
            Box(x,y,362,61,Ink,247);Box(x,y+56,362*(1-r.careLeft/r.careTotal),5,Mint);
            Txt(r.careName+"   "+r.careLeft.ToString("0.0")+" 秒    /    G 取消",x+181,y+27,17,Mint,true,1);
            Bind(x,y,362,61,24);
        }
    }
}
}
