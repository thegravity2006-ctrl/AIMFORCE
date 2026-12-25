using System;
namespace Forge {
partial class Round {
    // Starting weapons are reusable loadout choices. Only a physical pickup
    // occupies an inventory record, including when it replaces a starter.
    public readonly Find[] carried=new Find[2];
    public static bool Weapon(int k)=>k>=Cargo.Gear&&k<Cargo.Ammo;
    public bool AutoSafe(Find f)=>user.safeLimit>=0&&!Weapon(f.item)&&!FirstCard(f.item)
        &&f.value>user.safeLimit*Cargo.Size(f.item)&&HasRoom(f.item,true);
    void DrawWeapon(int slot,int id){
        if(slot==0)primary=id;else secondary=id;
        gear=id;swap=.12f;delay=zoom=0;aim=fire=false;Sound(4);
    }
    public bool HoldWeapon(Find f,int slot){
        if(mode!=0||f==null||!Weapon(f.item)||f.Hidden||slot<0||slot>1||Busy||done)return false;
        int row=bag.IndexOf(f),id=f.item-Cargo.Gear;
        if(row<0&&!LootSource(f))return false;
        if((slot==0?secondary:primary)==id){
            Say("另一个武器栏已装备同型号");return false;
        }
        var old=carried[slot];
        if(row>=0){
            if(old==null)RemoveItem(row);
            else{
                int z=f.zone,c=f.cell;
                if(!CanPlace(old.item,z,c,f)&&!Space(old.item,out z,out c,f)){
                    Say("请先为换下的武器腾出空间");return false;
                }
                Locate(old,z,c);bag[row]=old;value+=old.value-f.value;
            }
        }else if(old==null)Detach(f);
        else{
            var box=loot[opened];
            box.contents[box.contents.IndexOf(f)]=old;box.Preview(box.contents[0]);
        }
        Locate(f,-1,-1);f.scanStarted=true;carried[slot]=f;DrawWeapon(slot,id);
        Say((slot==0?"主武器    ":"副武器    ")+f.name);return true;
    }
    public void HoldSelected(){
        var items=Pack?bag:Choosing?loot[opened].contents:null;
        int row=Pack?packRow:selection;
        if(items==null||row<0||row>=items.Count)return;
        var f=items[row];
        if(f.Hidden||!Weapon(f.item))return;
        int id=f.item-Cargo.Gear;
        HoldWeapon(f,id==primary?0:id==secondary||secondary<0?1:gear==primary?0:1);
    }
    public bool StowWeapon(Find f,int z,int cell){
        int slot=Array.IndexOf(carried,f);
        if(f==null||slot<0||done||Busy||!CanPlace(f.item,z,cell))return false;
        int fallback=slot==0?user.gear:user.secondary,other=slot==0?secondary:primary;
        if(fallback==other)fallback=slot==0?user.secondary:-1;
        if(slot==0&&fallback<0){Say("需保留一把主武器");return false;}
        bool active=gear==f.item-Cargo.Gear;
        if(slot==0)primary=fallback;else secondary=fallback;
        carried[slot]=null;
        if(active){gear=fallback>=0?fallback:other;swap=.12f;delay=zoom=0;}
        Locate(f,z,cell);bag.Add(f);value+=f.value;packRow=bag.Count-1;
        Sound(4);Say("武器已收起    "+f.name);return true;
    }
    public int CargoValue=>value+(carried[0]?.value??0)+(carried[1]?.value??0);
}
}
