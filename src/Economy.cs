using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace Forge {
sealed class Shipment {
    public string date;
    public int seed;
    public readonly List<int> items=new List<int>();
    public readonly List<bool> sold=new List<bool>(),taken=new List<bool>();
    public readonly Dictionary<int,int> planned=new Dictionary<int,int>();
    public readonly List<int> condition=new List<int>();
    public int WearAt(int i)=>i<condition.Count?condition[i]:Find.MaxWear(items[i]);
    public bool rescue;
    public int Total(bool unsold){
        int n=0;
        for(int i=0;i<items.Count;i++)if(!unsold||!sold[i])n+=Profile.Price[items[i]];
        return n;
    }
}
partial class Profile {
    public static readonly int[] Price={155,175,190,135,120,160,485,438,520,456,497,599,1180,990,1210,1320,1140,1490,2780,2440,3150,3460,2980,3950,149,103,192,520,632,575,1380,1650,1890,3790,4200,4990,1800,2300,2800,
        1360,1120,1780,1510,1640,610,750,1480,1610,1250,65,225,580,
        425,245,550,340,57,850,490,1100,680,1700,980,2200,1360};
    public static readonly string[] Parts={"远行背包","勤务胸挂","轻型护甲","复合头盔","便携药包"};
    public static readonly string[] Benefits={"携带上限增加 8 格","额外增加 4 格","每次受伤少扣 3 点","每次受伤少扣 2 点","按 G 恢复 40 点生命"};
    public static readonly int[] Cost={850,490,1100,680,115};
    public readonly List<Shipment> shipments=new List<Shipment>();
    public long tokens=1800;
    public int secondary=-1,owned,worn,drugs;
    public readonly int[] mods=new int[10];
    public bool Own(int slot)=>(owned&(1<<slot))!=0;
    public bool Wear(int slot)=>(worn&(1<<slot))!=0;
    public int[] durability={-1,-1,-1,-1};
    public int Durability(int i)=>durability[i]<0?Find.MaxWear(Cargo.Product(i,grades[i])):durability[i];
    public int Capacity=>5+(Wear(0)?BonusSlots(0,grades[0]):0)+(Wear(1)?BonusSlots(1,grades[1]):0);
    public int Reduction=>(Wear(2)?3:0)+(Wear(3)?2:0);
    public void Outfit(int slot,int id)=>SelectWeapon(slot,id);

    public void TogglePart(int i){if(i>=0&&i<4&&Own(i)){worn^=1<<i;Save();}}
    public bool Trade(int i,bool buy,int grade=1){
        if(i<0||i>=Cost.Length||grade<1||grade>3)return false;
        int cost=Retail(i,grade);
        if(buy){
            if(tokens<cost||(i==4?drugs>=99:Own(i)))return false;
            if(i==4)drugs++;else {durability[i]=-1;grades[i]=grade;owned|=1<<i;worn|=1<<i;}
            tokens-=cost;
        }else{
            if(i==4?drugs==0:!Own(i))return false;
            if(i==4)drugs--;else{owned&=~(1<<i);worn&=~(1<<i);}
            tokens+=Retail(i,i==4?1:grades[i])/2;
        }
        Save();return true;
    }
    public void Receive(Round r){
        var batch=new Shipment{seed=r.seed,date=r.result.date,rescue=!r.win};
        void Collect(Find f){
            batch.items.Add(f.item);batch.condition.Add(f.condition);
            batch.sold.Add(false);batch.taken.Add(false);
        }
        foreach(var f in r.bag)if(r.win||f.safe&&!Round.Weapon(f.item))Collect(f);
        if(r.win)foreach(var f in r.carried)if(f!=null)Collect(f);
        for(int i=0;i<4;i++){
            var item=r.wornItems[i];
            if(item==null){
                if(Wear(i)){worn&=~(1<<i);owned&=~(1<<i);durability[i]=-1;}
            }else if(Own(i)&&!Wear(i)){
                if(r.win)Collect(item);
            }else{
                grades[i]=Cargo.Tier(item.item);durability[i]=item.condition;
                owned|=1<<i;worn|=1<<i;
            }
        }
        r.secured=batch.Total(false);
        if(batch.items.Count==0)return;
        shipments.Insert(0,batch);vault+=batch.Total(false);
    }
    public int Sell(int page,int row){
        if(page<0||page>=shipments.Count)return 0;
        var s=shipments[page];
        if(row<0||row>=s.items.Count||s.sold[row]||s.planned.ContainsKey(row))return 0;
        int amount=Price[s.items[row]];
        s.planned.Remove(row);s.sold[row]=true;tokens+=amount;Save();return amount;
    }
    bool storageError;
    void ReadDepot(){
        if(secondary==gear)secondary=0;
        string file=Path.Combine(folder,"depot.txt");
        if(!File.Exists(file))return;
        try{
            string[] data=File.ReadAllLines(file,Encoding.UTF8);
            var head=data[0].Split('|');
            int primary=int.Parse(head[2]),spare=int.Parse(head[3]),o=int.Parse(head[4]),w=int.Parse(head[5]),d=int.Parse(head[6]);
            long coins=long.Parse(head[1]),total=long.Parse(head[8]);
            bool legacy=head[0]=="1";
            if(!legacy&&head[0]!="2"&&head[0]!="3"&&head[0]!="4"&&head[0]!="5"||coins<0||total<0||primary<0||primary>=mods.Length||spare< -1||spare>=mods.Length||
               primary==spare||o<0||o>15||w<0||w>15||d<0||d>99||head[7].Length!=mods.Length*(legacy?1:2))throw new InvalidDataException();
            int[] parts=new int[mods.Length];
            for(int i=0;i<mods.Length;i++){
                if(legacy)parts[i]=head[7][i]=='1'?48:head[7][i]=='2'?8:0;
                else parts[i]=Convert.ToByte(head[7].Substring(i*2,2),16);
            }
            if(head[0]=="3"||head[0]=="4"||head[0]=="5")ParseExtra(head[9]);
            if(head[0]=="4"||head[0]=="5"){
                for(int i=2;i<4;i++){
                    int point=int.Parse(head[8+i]);
                    if(point< -1||point>Find.MaxWear(Cargo.Product(i,grades[i])))throw new InvalidDataException();
                    durability[i]=point;
                }
            }
            var list=new List<Shipment>();
            for(int j=1;j<data.Length;j++){
                if(data[j].Length==0)continue;
                string[] cells=data[j].Split('|');
                var batch=new Shipment{date=cells[0],seed=int.Parse(cells[1])};
                if(batch.seed<0){batch.rescue=true;batch.seed=-batch.seed;}
                if(batch.date.Length>19||cells.Length<3||cells.Length>56)throw new InvalidDataException();
                for(int k=2;k<cells.Length;k++){
                    var dataItem=cells[k].Split(':');
                    bool used=dataItem[0].StartsWith("!");int n=int.Parse(used?dataItem[0].Substring(1):dataItem[0]);
                    batch.taken.Add(used);
                    if(n==0||n< -Price.Length||n>Price.Length)throw new InvalidDataException();
                    int cap=Find.MaxWear(Math.Abs(n)-1);
                    int points=dataItem.Length>1?int.Parse(dataItem[1]):cap;
                    if(points<0||points>cap)throw new InvalidDataException();
                    if(n>0&&dataItem.Length==3)batch.planned[batch.items.Count]=int.Parse(dataItem[2]);
                    batch.condition.Add(points);
                    batch.items.Add(Math.Abs(n)-1);batch.sold.Add(n<0);
                }
                list.Add(batch);
            }
            tokens=coins;gear=primary;secondary=spare;owned=o;worn=w&o;drugs=d;vault=total;
            for(int i=0;i<mods.Length;i++)mods[i]=parts[i];
            shipments.AddRange(list);
        }catch{failed=storageError=true;}
    }
    void SaveDepot(){
        if(storageError)throw new InvalidDataException();
        var s=new StringBuilder();
        s.AppendLine(string.Join("|","5",tokens,gear,secondary,owned,worn,drugs,string.Join("",Array.ConvertAll(mods,x=>x.ToString("X2"))),vault,Extra(),durability[2],durability[3]));
        foreach(var batch in shipments){
            s.Append(batch.date).Append('|').Append(batch.rescue?-batch.seed:batch.seed);
            for(int i=0;i<batch.items.Count;i++){
                s.Append('|').Append(batch.taken[i]?"!":"").Append((batch.items[i]+1)*(batch.sold[i]?-1:1)).Append(':').Append(batch.WearAt(i));
                if(!batch.sold[i]&&batch.planned.TryGetValue(i,out int cell))s.Append(':').Append(cell);
            }
            s.AppendLine();
        }
        Atomic("depot.txt",s.ToString());
    }
}
}
