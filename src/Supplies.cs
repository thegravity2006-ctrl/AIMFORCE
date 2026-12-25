using System;
using System.Windows.Forms;
namespace Forge {
partial class Round {
    public int health=100,kits=2,gait=1,opened=-1,selection,packRow;
    public int Capacity=>TotalSlots;
    public int Medicines=>kits+user.drugs;
    public bool Choosing=>opened>=0;
    public bool Quiet=>gait==0&&!sprint||duck>.5f;
    public string GaitName=>sprint?"跑步":Quiet?"静步":gait==2?"跑步":"快走";
    public void ChangeGait(){
        if(!Mobile||done)return;
        autoRun=false;gait=(gait+1)%3;sprint=false;Say("移动档位    /    "+new[]{"静步","快走","跑步"}[gait]);
    }
    public void Harm(int amount,bool mitigate=true){
        if(mode!=0||done)return;
        health=Math.Max(0,health-Math.Max(1,amount-(mitigate?user.Reduction:0)));damage=.56f;Sound(2);
        if(health==0)Finish(false);
    }
    public static int Healing(int item)=>item==0?18:item==6?45:item==18?80:item==24?14:item==27?32:item==30?60:item==56?40:0;

    public void Prepare(Find chest,int index){
        if(chest.contents!=null)return;
        var dice=new Random(unchecked(seed*4099+index*16273+271));
        var set=chest.contents=new System.Collections.Generic.List<Find>();
        int type=chest.type;
        // Cumulative tier thresholds, separate from the item families.
        int count=dice.Next(type==6?2:type==5?3:2,type==7?5:6);
        for(int attempt=0;set.Count<count;attempt++){
            int n=dice.Next(100)+(classified?6:0);
            int tier=n<Odds[type,0]?0:n<Odds[type,1]?1:n<Odds[type,2]?2:3;
            int id=Pool(type,tier,dice);
            if(set.Count==0&&chest.rank>=2&&type!=4&&type!=7)id=chest.item;
            if(attempt>32)id=dice.Next(36);
            if(set.Count==1&&dice.Next(500)<2)id=36+dice.Next(3);
            if(set.Exists(f=>f.item==id))continue;
            var piece=new Find(chest.at,type,id,Grade(id),Profile.Price[id]);
            set.Add(piece);
        }
        // Guarantee a pocket-size option even in a crate of large equipment.
        if(!set.Exists(f=>Cargo.Size(f.item)==1)){
            int small=type==4?24:type==7?34:type==5?15:type==6?33:type==2?7:3;
            set[set.Count-1]=NewItem(chest.at,type,small);
        }
        chest.Preview(set[0]);
    }
    static readonly int[,] Odds={{59,87,98},{33,74,94},{49,84,97},{26,63,89},{46,85,96},{22,61,90},{5,30,72},{43,78,92}};
    static int Pool(int type,int tier,Random dice){
        if(type==4&&dice.Next(100)<83)return tier==3?18:tier==2?30:dice.Next(2)==0?tier*6:24+tier*3;
        if(type==7&&dice.Next(100)<76)return 25+tier*3;
        if(type==5&&dice.Next(100)<76)return tier==2&&dice.Next(2)==0?32:tier*6+2+dice.Next(2);
        if(type==2&&dice.Next(100)<68)return tier*6+1+dice.Next(3);
        if(type==6&&dice.Next(100)<71)return tier==3?33+dice.Next(3):24+3*tier+dice.Next(3);
        return dice.Next(3)==0?24+tier*3+dice.Next(3):tier*6+dice.Next(6);
    }
    void Reveal(int search){
        autoRun=false;var f=loot[search];
        Prepare(f,search);
        opened=search;selection=0;
        if(!f.searched){collected++;f.searched=true;}
        foreach(var piece in f.contents)piece.BeginScan(1+Bonus(4));
        fire=aim=false;noticeTime=0;Sound(4);
    }
    public void CloseCase(){opened=-1;selection=0;}
    public void ScrollItems(int delta){
        int n=Pack?bag.Count:Choosing?loot[opened].contents.Count:0;
        if(n==0)return;
        if(Pack)packRow=(packRow+delta+n)%n;else selection=(selection+delta+n)%n;
    }
    public void Take(int i,bool safe=false){
        if(done||Busy||!Choosing||!CanCollect(opened))return;
        var f=loot[opened];var stock=f.contents;
        if(i<0||i>=stock.Count)return;
        var item=stock[i];
        if(item.Hidden){Say("正在辨认物资");return;}
        bool card=FirstCard(item.item)&&user.AcquireCard(item.item-36,false);
        if(!card){
            if(!safe&&AutoSafe(item))safe=true;
            if(!HasRoom(item.item,safe)){
                string error=StorageError(item.item,safe);
                if(HasRoom(item.item,!safe))error+=safe?"    /    F 放入背包":"    /    T 放入安全箱";
                Say(error);return;
            }
            if(!safe){
                if(!Space(item.item,out int z,out int pos))return;
                Locate(item,z,pos);
            }else Locate(item,Safe,-1);
            bag.Add(item);value+=item.value;if(safe)ArrangeSafe();
        }
        stock.RemoveAt(i);selection=Math.Min(selection,stock.Count-1);Sound(5);
        if(stock.Count==0){f.empty=true;selection=0;if(!Pack)CloseCase();}
        else f.Preview(stock[0]);
        Say((card?"已存卡包    ":safe?"已存安全箱    ":"已装入    ")+item.name);
    }
    public void TakeAll(){
        if(!Choosing||done)return;
        for(int i=0;Choosing&&i<loot[opened].contents.Count;){
            int count=loot[opened].contents.Count;Take(i);
            if(Choosing&&count==loot[opened].contents.Count)i++;
        }
        if(Choosing&&loot[opened].contents.Exists(x=>x.Hidden)){Say("已拿取可放下的物资，其余仍在辨认");return;}
        if(Choosing&&loot[opened].contents.Count!=0){Say("剩余物资放不下，已留在原处");CloseCase();}
    }
    void RemoveItem(int i){
        value-=bag[i].value;bag.RemoveAt(i);packRow=Math.Max(0,Math.Min(packRow,bag.Count-1));
    }
    public void PutBack(){
        if(packRow<0||packRow>=bag.Count||!ToBox(bag[packRow]))Say("当前无法放回");
    }
    public bool SupplyKey(Keys key){
        if(mode!=0)return false;
        if(key==Keys.G){Heal();return true;}
        if(key==Keys.Tab){TogglePack();return true;}
        if(Busy)return true;
        if(!Choosing&&!Pack)return false;
        if(key==Keys.Y){HoldSelected();return true;}
        if(key==Keys.F&&Choosing){Take(selection);return true;}
        if(key==Keys.Down||key==Keys.Up)ScrollItems(key==Keys.Down?1:-1);
        if(Pack){
            if(key==Keys.T)Secure();
            if(key==Keys.E)Heal(true);
            if(key==Keys.X)PutBack();
        }else{
            if(key==Keys.T)Take(selection,true);
            if(key==Keys.X)TakeAll();
            if(key==Keys.Enter)Take(selection);
            if(key>=Keys.D1&&key<=Keys.D9)Take(key-Keys.D1);
            if(key==Keys.D0)Take(9);
        }
        return true;
    }
}
}
