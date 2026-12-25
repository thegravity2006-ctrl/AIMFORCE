using System;
namespace Forge {
partial class Round {
    public bool bleeding,fracture,packOpen,lineBrake;
    public int repairs=2,surgery=1;
    public float bleedClock,careLeft,careTotal;
    public string careName,lastHit="无";
    Find remedy;
    int careSlot=-1;
    public bool Busy=>careLeft>0;
    public bool Panel=>Pack||Choosing;
    public static float UseTime(int id){
        switch(id){
            case 0:return 1.55f;
            case 24:return 1.05f;
            case 6:return 5.2f;
            case 18:return 3.85f;
            case 27:return 2.15f;
            case 30:return 2.8f;
            default:return 2.45f;
        }
    }
    public void Wound(int strength,int tier,bool head){
        int part=head?3:2;
        var shield=wornItems[part];
        int protection=shield!=null&&shield.condition>0?Level(part):0;
        int cost=ProtectionCost(strength,tier,protection);
        if(protection!=0)shield.condition=Math.Max(0,shield.condition-4-tier*2-(head?1:0));
        lastHit=head?"头部":"躯干";
        if(cost>=10&&!bleeding){bleeding=true;bleedClock=0;}
        if(!head&&cost>=16)fracture=true;
        Harm(cost,false);
    }
    public bool Care(Find item=null,int slot=-1){
        if(mode!=0||done||Busy||Climbing||ride!=null)return false;
        if(slot>=2){
            if(slot>3||wornItems[slot]==null||repairs<=0){Say("未穿戴防具或维修包已用完");return false;}
            var target=wornItems[slot];
            if(target.condition>=target.Maximum){Say("防具耐久已满");return false;}
            careName=slot==3?"维修头盔":"维修护甲";careTotal=(slot==3?2.55f:3.1f)+Level(slot)*.45f;
        }else{
            if(item!=null&&(!bag.Contains(item)||Healing(item.item)==0)){Say("请选择药品");return false;}
            if(slot==1&&surgery==0){Say("随身手术包已用完");return false;}
            if(item==null&&slot!=1&&Medicines==0){Say("没有可用药包");return false;}
            int id=item?.item??(slot==1?6:56);
            if(health==100&&!bleeding&&(!fracture||id!=6&&id!=18)){Say(fracture?"请使用手术包":"当前无需治疗");return false;}
            careName=Items[id];careTotal=UseTime(id);
        }
        remedy=item;careSlot=slot;careLeft=careTotal;fire=aim=false;Sound(4);return true;
    }
    public void CancelCare(){
        if(!Busy)return;
        careLeft=0;remedy=null;careSlot=-1;Say("已中止，未消耗物品");
    }
    void TickCare(float dt){
        if(Busy&&(careLeft=Math.Max(0,careLeft-dt))==0){
            if(careSlot>=2){
                var shield=wornItems[careSlot];repairs--;
                shield.condition=Math.Min(shield.Maximum,shield.condition+55);
                Say(careName+"完成    "+shield.condition+" / "+shield.Maximum);
            }else{
                int id=remedy?.item??(careSlot==1?6:56);
                if(remedy!=null){
                    int i=bag.IndexOf(remedy);if(i<0){remedy=null;careSlot=-1;return;}RemoveItem(i);
                }else if(careSlot==1)surgery--;
                else if(kits>0)kits--;else {user.drugs--;user.Save();}
                if(id==6||id==18)fracture=false;
                bleeding=false;bleedClock=0;
                int gain=Math.Min(100-health,Healing(id));health+=gain;
                Say(careName+"    生命 +"+gain);
            }
            careSlot=-1;remedy=null;Sound(5);
        }
        if(bleeding&&(bleedClock+=dt)>=4){
            bleedClock-=4;health--;damage=.24f;
            if(health<=0){health=0;Finish(false);}
        }
    }
    public void Heal(bool selected=false){
        if(Busy){CancelCare();return;}
        if(!selected&&Medicines>0){Care();return;}
        int i=selected?packRow:bag.FindIndex(f=>!f.safe&&Healing(f.item)>0);
        if(!selected&&i<0)i=bag.FindIndex(f=>Healing(f.item)>0);
        if(i>=0&&i<bag.Count)Care(bag[i]);else Say("没有可用药品");
    }
}
}
