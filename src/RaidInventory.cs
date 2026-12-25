using System;
using System.Collections.Generic;
namespace Forge {
partial class Round {
    // 0 pockets, 1..3 independent rig pouches, 4 pack, 5 secure case.
    public const int Safe=5,GroundZone=6,EquipmentZone=10,ChestZone=14;
    public readonly Find[] wornItems=new Find[4];
    public int Level(int i)=>wornItems[i]==null?0:Cargo.Tier(wornItems[i].item);
    public int WidthOf(int z)=>z==0?5:z==5?3:z==4?(Level(0)==3?5:4):2;
    public int HeightOf(int z){
        int b=Level(0),rig=Level(1);
        switch(z){
            case 0:return 1;
            case 1:return rig>=2?2:rig;
            case 2:return rig==3?2:rig>0?1:0;
            case 3:return rig==3?1:0;
            case 4:return b>0?b+1:0;
            case 5:return 3;
            default:return 0;
        }
    }
    public int TotalSlots=>5+user.BonusSlots(0,Level(0))+user.BonusSlots(1,Level(1));
    internal void Dress(){
        Array.Clear(wornItems,0,4);
        for(int i=0;i<4;i++)if(user.Wear(i)){
            var f=wornItems[i]=NewItem(default,3,Cargo.Product(i,user.grades[i]));
            f.fromHome=true;if(i>=2)f.condition=user.Durability(i);
        }
    }
    public bool CanPlace(int item,int z,int cell,Find ignore=null,Find other=null){
        if(z<0||z>Safe||cell<0||z==Safe&&Weapon(item))return false;
        int w=WidthOf(z),x=cell%w,y=cell/w,a=Cargo.Width(item),b=Cargo.Height(item);
        if((z==0&&a*b!=1)||x+a>w||y+b>HeightOf(z))return false;
        foreach(var f in bag){
            if(f==ignore||f==other||f.zone!=z||f.cell<0)continue;
            int u=f.cell%w,v=f.cell/w;
            if(x<u+Cargo.Width(f.item)&&u<x+a&&y<v+Cargo.Height(f.item)&&v<y+b)return false;
        }
        return true;
    }
    public bool Space(int item,out int place,out int cell,Find skip=null){
        for(int z=0;z<5;z++){
            for(int i=0;i<WidthOf(z)*HeightOf(z);i++)if(CanPlace(item,z,i,skip)){
                place=z;cell=i;return true;
            }
        }
        place=cell=-1;return false;
    }
    static void Locate(Find f,int z,int cell){f.zone=z;f.cell=cell;f.safe=z==Safe;}
    public void TogglePack(){
        ReleaseInput();packOpen=!packOpen;
        if(!packOpen)CloseCase();
        else if(!Choosing&&mode==0){
            int i=Nearest();
            if(CanCollect(i)&&loot[i].type==8){opened=i;selection=0;}
        }
    }
    public bool HasCargo=>CargoValue>0||Array.Exists(wornItems,f=>f!=null&&!f.fromHome);
    public void ArrangeSafe(){
        layout.Update(bag);
        for(int i=0;i<layout.items.Count;i++)Locate(bag[layout.rows[i]],Safe,layout.start[i]);
    }
    bool LootSource(Find f)=>!f.Hidden&&Choosing&&CanCollect(opened)&&loot[opened].contents.Contains(f);
    void Detach(Find f){
        var root=loot[opened];root.contents.Remove(f);UpdatePriority(root);
        if(root.contents.Count==0){root.empty=true;selection=0;if(!Pack)CloseCase();}
        else {root.Preview(root.contents[0]);selection=Math.Min(selection,root.contents.Count-1);}
    }
    public bool Stow(Find f,int z,int cell){
        if(f==null||done||Busy||!bag.Contains(f)&&!LootSource(f))return false;
        bool fromBag=bag.Contains(f);
        if(!fromBag&&FirstCard(f.item)){Take(loot[opened].contents.IndexOf(f));return true;}
        if(!CanPlace(f.item,z,cell,f)){
            // A drag over one occupied cell can exchange two items when both footprints fit.
            if(!fromBag)return false;
            Find other=null;
            foreach(var t in bag)if(t!=f&&t.zone==z&&Occupies(t,cell)){other=t;break;}
            if(other==null||!CanPlace(f.item,z,cell,f,other)||!CanPlace(other.item,f.zone,f.cell,f,other))return false;
            if(z==f.zone){
                int w=WidthOf(z),xx=f.cell%w,yy=f.cell/w;
                if(xx<cell%w+Cargo.Width(f.item)&&cell%w<xx+Cargo.Width(other.item)&&yy<cell/w+Cargo.Height(f.item)&&cell/w<yy+Cargo.Height(other.item))return false;
            }
            Locate(other,f.zone,f.cell);
        }
        if(!fromBag){Detach(f);bag.Add(f);value+=f.value;}
        Locate(f,z,cell);packRow=bag.IndexOf(f);
        Sound(4);Say(f.safe?"已保护    "+f.name:"已移动    "+f.name);return true;
    }
    bool Occupies(Find f,int cell){
        int w=WidthOf(f.zone),x=cell%w-f.cell%w,y=cell/w-f.cell/w;
        return x>=0&&y>=0&&x<Cargo.Width(f.item)&&y<Cargo.Height(f.item);
    }
    public bool SwapGear(Find f,int slot){
        if(f==null||Busy||done||!f.Wearable||Cargo.Slot(f.item)!=slot||slot<0||slot>3)return false;
        int row=bag.IndexOf(f);
        if(row<0&&!LootSource(f))return false;
        var old=wornItems[slot];
        if(slot<2&&old!=null&&Level(slot)!=Cargo.Tier(f.item)){
            if(row>=0&&(slot==0?f.zone==4:f.zone>=1&&f.zone<=3))return false;
            foreach(var a in bag)if(a!=f&&(slot==0?a.zone==4:a.zone>=1&&a.zone<=3)){
                Say("请先清空要更换的容器");return false;
            }
        }
        if(row>=0){
            if(old!=null){
                if(!CanPlace(old.item,f.zone,f.cell,f))return false;
                Locate(old,f.zone,f.cell);bag[row]=old;value+=old.value-f.value;
            }else RemoveItem(row);
        }else if(old==null)Detach(f);
        else{
            var box=loot[opened];box.contents[box.contents.IndexOf(f)]=old;
            box.Preview(box.contents[0]);
        }
        wornItems[slot]=f;Locate(f,-1,-1);if(slot==3)uncovered=false;
        Say("已穿戴    "+f.name);Sound(5);return true;
    }
    public void WeaponWarning()=>Say("武器不能放入安全箱");
    public void CannotMove()=>Say("无法放置，请检查尺寸、栏位和剩余空间");
    public bool Unequip(Find f,int z,int at){
        int slot=Array.IndexOf(wornItems,f);if(slot<0||Busy||done)return false;
        if(slot<2){
            bool Same(int n)=>slot==0?n==4:n>=1&&n<=3;
            if(Same(z)||bag.Exists(a=>Same(a.zone)))return false;
        }
        if(!CanPlace(f.item,z,at))return false;
        wornItems[slot]=null;Locate(f,z,at);bag.Add(f);value+=f.value;
        packRow=bag.Count-1;Say("已卸下    "+f.name);return true;
    }
    public bool Drop(Find f){
        if(done||Busy||f==null||!grounded||ride!=null||Climbing)return false;
        int index=bag.IndexOf(f),slot=Array.IndexOf(wornItems,f);
        bool fromBox=index<0&&slot<0;
        if(fromBox&&(!LootSource(f)||loot[opened].type==8))return false;
        if(slot==0||slot==1)foreach(var t in bag)if(slot==0?t.zone==4:t.zone>=1&&t.zone<=3)return false;
        for(int n=0;n<24;n++){
            float angle=BodyYaw+(n%2==0?1:-1)*((n+1)/2%6)*.54f;
            V p=pos+new V((float)Math.Sin(angle),0,(float)Math.Cos(angle))*(n<12?1.18f:1.978f);
            float h=port.Ground(p.x,p.z,feet+.24f);
            if(Math.Abs(h-feet)>.38f||!port.CanStand(p.x,p.z,h,1.15f)||!Port.Dry(p.x,p.z))continue;
            p.y=h+.026f;
            if(loot.Exists(a=>!a.empty&&Range(p,a.at)<.71f))continue;
            V delta=p+V.Y*.12f-pos;
            if(port.Trace(pos,delta.Unit,delta.Length)<delta.Length-.016f)continue;
            if(fromBox)Detach(f);else if(index>=0)RemoveItem(index);else wornItems[slot]=null;
            Locate(f,-1,-1);f.scanStarted=true;f.revealLeft=0;
            var parcel=NewItem(p,8,f.item);parcel.contents=new List<Find>{f};parcel.condition=f.condition;
            int reuse=loot.FindIndex(a=>a.discard&&a.empty&&(!Choosing||a!=loot[opened]));parcel.discard=true;
            if(reuse>=0)loot[reuse]=parcel;else loot.Add(parcel);
            Say("已放到地面    "+f.name);Sound(4);return true;
        }
        Say("附近地面没有空位");return false;
    }
    public bool ToBox(Find f){
        if(done||Busy||!Choosing||!CanCollect(opened)||!bag.Contains(f))return false;
        var box=loot[opened];if(box.type==8||box.contents.Count>=box.Slots)return false;
        Locate(f,-1,-1);f.scanStarted=true;box.contents.Add(f);box.empty=false;box.Preview(box.contents[0]);RemoveItem(bag.IndexOf(f));Say("已放回    "+f.name);return true;
    }
}
}
