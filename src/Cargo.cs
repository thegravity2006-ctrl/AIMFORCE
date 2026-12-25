using System;
using System.Collections.Generic;
namespace Forge {
static class Cargo {
    public const int Cards=36,Gear=39,Ammo=49,Wear=52;
    public static int Width(int k){
        if(k>=39&&k<49)return k==44||k==45?2:3;
        if(k>=52)return k==56?1:2;
        if(k>=36)return 1;
        return k==2||k==6||k==11||k==14||k==20||k==21||k==25||k==28||k==31?2:1;
    }
    public static int Height(int k){
        if(k>=39&&k<49)return k==44||k==45?1:2;
        if(k>=52)return k==56?1:k>=61&&Slot(k)==0?3:2;
        return k==6||k==11||k==20||k==21?2:1;
    }
    public static int Size(int k)=>Width(k)*Height(k);
    public static string Format(int k)=>Width(k)+"×"+Height(k);
    public static int Slot(int k)=>k<57?k-52:(k-57)%4;
    public static int Tier(int k)=>k<57?1:k<61?2:3;
    public static int Product(int part,int level)=>level==1||part==4?52+part:57+part+4*(level-2);
    // Search larger pieces first. Equal sizes retain bag order so the highlighted
    // footprint becomes the actual placement after a successful transfer.
    public static bool Fit(List<int> pieces,int[] start=null){
        int cells=0;
        foreach(int k in pieces)if((cells+=Size(k))>9)return false;
        return Arrange(pieces,start,0,0);
    }
    static bool Arrange(List<int> pieces,int[] start,int i,int mask){
        if(i==pieces.Count)return true;
        int w=Width(pieces[i]),h=Height(pieces[i]),shape=(1<<w)-1;
        if(h>=2)shape|=shape<<3;
        if(h>=3)shape|=shape<<3;
        for(int y=0;y<=3-h;y++)for(int x=0;x<=3-w;x++){
            int cell=y*3+x,bits=shape<<cell;
            if((bits&mask)==0&&Arrange(pieces,start,i+1,mask|bits)){
                if(start!=null)start[i]=cell;
                return true;
            }
        }
        return false;
    }
}
enum FitState { Ready, Full, Shape, Weapon }

// Transient layout, separate from item ownership and player records. An incoming
// item is indexed as if appended to the bag, including duplicate product IDs.
sealed class SafeLayout {
    public readonly List<int> items=new List<int>(10),rows=new List<int>(10);
    public readonly int[] start=new int[9];
    public int count,value,incoming;
    public FitState state;
    void Insert(int id,int row){
        int pos=items.Count,size=Cargo.Size(id);
        while(pos>0){
            int prev=Cargo.Size(items[pos-1]);
            if(prev>size||prev==size&&rows[pos-1]<row)break;
            pos--;
        }
        items.Insert(pos,id);rows.Insert(pos,row);
    }
    bool Retain(List<Find> bag){
        int mask=0,missing=-1;
        for(int i=0;i<items.Count;i++){
            int p=i==incoming?-1:bag[rows[i]].cell;
            if(p<0){if(missing>=0)return false;missing=i;continue;}
            int w=Cargo.Width(items[i]),h=Cargo.Height(items[i]);
            if(p%3+w>3||p/3+h>3)return false;
            start[i]=p;
            for(int j=0;j<h;j++)for(int k=0;k<w;k++){
                int bit=1<<(p+3*j+k);
                if((mask&bit)!=0)return false;mask|=bit;
            }
        }
        if(missing<0)return true;
        int a=Cargo.Width(items[missing]),b=Cargo.Height(items[missing]);
        for(int y=0;y<=3-b;y++)for(int x=0;x<=3-a;x++){
            bool fit=true;
            for(int j=0;j<b;j++)for(int k=0;k<a;k++)if((mask&(1<<((y+j)*3+x+k)))!=0)fit=false;
            if(fit){start[missing]=3*y+x;return true;}
        }
        return false;
    }
    public FitState Update(List<Find> bag,int item=-1,int row=-1){
        count=value=0;items.Clear();rows.Clear();incoming=-1;state=FitState.Ready;
        for(int i=0;i<bag.Count;i++){
            var f=bag[i];if(!f.safe)continue;
            Insert(f.item,i);count+=Cargo.Size(f.item);value+=f.value;
        }
        if(item>=0){
            if(Round.Weapon(item))state=FitState.Weapon;
            else if(count+Cargo.Size(item)>9)state=FitState.Full;
            else{
                Insert(item,row<0?bag.Count:row);
                incoming=rows.IndexOf(row<0?bag.Count:row);
                if(Retain(bag)||Cargo.Fit(items,start))return state;
                items.RemoveAt(incoming);rows.RemoveAt(incoming);incoming=-1;
                state=FitState.Shape;
            }
        }
        if(!Retain(bag)&&!Cargo.Fit(items,start))throw new InvalidOperationException("Invalid secure inventory");
        return state;
    }
}
partial class Profile {
    public static readonly string[] CardNames={"蓝港卡","金岭卡","紫杉卡"};
    public static readonly int[] CardColors={0x55cbff,0xffb443,0xc996ff};
    public const int FullCard=20;
    public bool classified;
    public int ammoTier=1;
    public readonly int[] uses=new int[3];
    public int cards {
        get=> (uses[0]>0?1:0)|(uses[1]>0?2:0)|(uses[2]>0?4:0);
        set{for(int i=0;i<3;i++)uses[i]=(value&(1<<i))!=0?FullCard:0;}
    }
    public bool SpendKey(int i,int amount){
        if(i<0||i>=3||amount<1||amount>uses[i]||storageError)return false;
        uses[i]-=amount;
        if(folder!=null){
            try{System.IO.Directory.CreateDirectory(folder);SaveDepot();}
            catch{uses[i]+=amount;failed=true;return false;}
        }
        return true;
    }
    public readonly int[] grades={1,1,1,1},supply={0,0,0};
    public bool HasCard(int i)=>(cards&(1<<i))!=0;
    public bool AcquireCard(int i,bool buy){
        if(i<0||i>2||HasCard(i))return false;
        int cost=buy?Price[36+i]:0;
        if(tokens<cost)return false;
        uses[i]=FullCard;tokens-=cost;Save();return true;
    }
    public int Protection(bool head)=>Wear(head?3:2)&&Durability(head?3:2)>0?grades[head?3:2]:0;
    public int CurrentAmmo=>ammoTier>1&&supply[ammoTier-1]>0?ammoTier:1;
    public bool SupplyAmmo(int tier){
        if(tier<1||tier>3)return false;
        if(tier>1&&tokens<Price[48+tier])return false;
        if(tier>1){tokens-=Price[48+tier];supply[tier-1]+=60;}
        ammoTier=tier;Save();return true;
    }
    public int BonusSlots(int i,int level)=>level<=0?0:i==0?(level==3?20:level==2?12:8):i==1?(level==3?10:level==2?6:4):0;
    public int Retail(int i,int level)=>i==4?Cost[i]:Cost[i]*(level==3?4:level==2?2:1);
    public bool Claim(int page,int row){
        if(page<0||page>=shipments.Count)return false;
        var batch=shipments[page];
        if(row<0||row>=batch.items.Count||batch.sold[row])return false;
        int k=batch.items[row];
        if(k>=36&&k<=38){
            if(HasCard(k-36))return false;uses[k-36]=FullCard;
        }else if(k>=39&&k<49){
            return SelectWeapon(0,k-39,new Reservation(batch,row));
        }else if(k>=49&&k<=51){
            if(k==49){ammoTier=1;Save();return true;}
            supply[k-49]+=60;ammoTier=k-48;
        }else if(k==56||Round.Healing(k)>0){
            if(drugs>=99)return false;drugs++;
        }else if(k>=52){
            int slot=Cargo.Slot(k);
            if(Own(slot))return false;
            durability[slot]=batch.WearAt(row);grades[slot]=Cargo.Tier(k);owned|=1<<slot;worn|=1<<slot;
        }else return false;
        batch.planned.Remove(row);batch.sold[row]=true;batch.taken[row]=true;Save();return true;
    }
    string Extra()=>string.Join(",",cards,ammoTier,supply[1],supply[2],grades[0],grades[1],grades[2],grades[3],uses[0],uses[1],uses[2],classified?1:0);
    void ParseExtra(string data){
        var v=Array.ConvertAll(data.Split(','),int.Parse);
        if((v.Length!=8&&v.Length!=12)||v[0]<0||v[0]>7||v[1]<1||v[1]>3||v[2]<0||v[3]<0)throw new System.IO.InvalidDataException();
        for(int i=0;i<4;i++)if(v[i+4]<1||v[i+4]>3)throw new System.IO.InvalidDataException();
        cards=v[0];ammoTier=v[1];supply[1]=v[2];supply[2]=v[3];Array.Copy(v,4,grades,0,4);
        if(v.Length==12){
            for(int i=0;i<3;i++)if(v[8+i]<0||v[8+i]>FullCard||(v[8+i]>0)!=HasCard(i))throw new System.IO.InvalidDataException();
            Array.Copy(v,8,uses,0,3);classified=v[11]==1;
        }
    }
}
partial class Round {
    public int LoadSize(bool safe){
        int n=0;foreach(var f in bag)if(f.safe==safe)n+=Cargo.Size(f.item);
        return n;
    }
    public readonly SafeLayout layout=new SafeLayout();
    public bool FirstCard(int k)=>k>=36&&k<=38&&!user.HasCard(k-36);
    public bool HasRoom(int item,bool safe){
        return safe?layout.Update(bag,item)==FitState.Ready:Space(item,out _,out _);
    }
    public string StorageError(int item,bool safe){
        if(safe){
            if(Weapon(item))return "武器不能放入安全箱";
            if(layout.state==FitState.Shape)return "没有连续的 "+Cargo.Format(item)+" 空间";
            return "安全箱还差 "+(Cargo.Size(item)+LoadSize(true)-9)+" 格";
        }
        int need=Cargo.Size(item)+LoadSize(false)-Capacity;
        return need>0?"随身空间还差 "+need+" 格":"需要 "+Cargo.Format(item)+" 的连续空间";
    }
    public void Secure(){
        if(done||Busy||packRow<0||packRow>=bag.Count)return;
        var f=bag[packRow];if(!HasRoom(f.item,!f.safe)){Say(StorageError(f.item,!f.safe));return;}
        if(f.safe){
            if(!Space(f.item,out int z,out int pos))return;
            Locate(f,z,pos);
        }else{Locate(f,Safe,-1);ArrangeSafe();}
        Say(f.safe?"已保护    "+f.name:"已移回背包    "+f.name);
    }
    public static int ProtectionCost(int baseValue,int penetration,int protection){
        if(protection==0)return baseValue;
        int resistance=Math.Max(0,protection-penetration+1);
        return Math.Max(1,baseValue-(resistance*baseValue+3)/5);
    }
}
}
