using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
namespace Forge {
partial class Profile {
    public const int StoreCapacity=112;
    public int Stored {
        get{
            int n=0;
            for(int i=0;i<4;i++)if(Own(i)&&!Wear(i))n+=Cargo.Size(Cargo.Product(i,grades[i]));
            foreach(var s in shipments)for(int i=0;i<s.items.Count;i++)if(!s.sold[i])n+=Cargo.Size(s.items[i]);
            return n;
        }
    }
    public IEnumerable<Reservation> Stock(){
        foreach(var s in shipments)for(int i=0;i<s.items.Count;i++)
            if(!s.sold[i]&&!s.planned.ContainsKey(i))yield return new Reservation(s,i);
    }
    public int Asking(int k){
        if(k==56)return Cost[4];
        if(k>=52)return Retail(Cargo.Slot(k),Cargo.Tier(k));
        return k>=36&&k<=38||k>=49?Price[k]:(Price[k]*5+3)/4;
    }
    public void StoreItem(int k,int wear=-1){
        var s=new Shipment{date="库存"};
        s.items.Add(k);s.condition.Add(wear<0?Find.MaxWear(k):wear);s.sold.Add(false);s.taken.Add(false);
        shipments.Insert(0,s);
    }
    public bool BuyStock(int k){
        if(k<0||k>=Price.Length||storageError||Stored+Cargo.Size(k)>StoreCapacity||tokens<Asking(k))return false;
        tokens-=Asking(k);StoreItem(k);Save();return true;
    }
    public bool HasWeapon(int id)=>gear==id||secondary==id||Stock().Any(t=>t.Key==39+id);
    public bool SelectWeapon(int slot,int id,Reservation ticket=null){
        if(slot<0||slot>1||id< -1||id>=10||id<0&&slot==0)return false;
        int previous=slot==0?gear:secondary;
        if(id==previous)return true;
        if(id>=0&&id!=gear&&id!=secondary){
            if(ticket==null)ticket=Stock().FirstOrDefault(t=>t.Key==39+id);
            if(ticket==null||ticket.Key!=39+id||!shipments.Contains(ticket.source)||ticket.source.sold[ticket.row])return false;
            ticket.Use();
        }
        if(id>=0&&(id==gear||id==secondary)){
            if(secondary<0)return false;
            int tmp=gear;gear=secondary;secondary=tmp;
        }else{
            if(previous>=0)StoreItem(39+previous);
            if(slot==0)gear=id;else secondary=id;
        }
        Save();return true;
    }
    // A fixed ring independent of the warehouse. Replace only a known report file.
    public string[] Reports(){
        if(folder==null)return Array.Empty<string>();
        string dir=Path.Combine(folder,"reports");
        return Enumerable.Range(0,20).Select(i=>Path.Combine(dir,"raid-"+i.ToString("00")+".png"))
            .Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).ToArray();
    }
    public void CaptureReport(Bitmap frame){
        if(folder==null)return;
        try{
            string dir=Path.Combine(folder,"reports");Directory.CreateDirectory(dir);
            var list=Reports();
            var dest=list.Length==20?list[19]:Enumerable.Range(0,20).Select(i=>Path.Combine(dir,"raid-"+i.ToString("00")+".png")).First(p=>!File.Exists(p));
            string temp=dest+".tmp";
            frame.Save(temp,ImageFormat.Png);
            if(list.Length>0&&File.GetLastWriteTimeUtc(temp)<=File.GetLastWriteTimeUtc(list[0]))
                File.SetLastWriteTimeUtc(temp,File.GetLastWriteTimeUtc(list[0]).AddMilliseconds(1));
            if(File.Exists(dest))File.Replace(temp,dest,null);else File.Move(temp,dest);
        }catch{failed=true;}
    }
}
partial class Interface {
    public int reportIndex,inspectId=-1;
    string currentReport;
    Bitmap report;
    public void ReloadReport(){
        report?.Dispose();report=null;currentReport=null;
    }
    void Warehouse(){
        Header();
        var reports=u.Reports();int n=reports.Length;
        reportIndex=Math.Max(0,Math.Min(reportIndex,n-1));
        Box(48,109,1344,636,Ink,238);
        Txt("逐局明细",82,164,30,White,true);
        Txt("行动结算截图",84,209,19,Mint,true);
        Txt("最近 "+n+" / 20 局",84,246,18,Gray);
        Button(Act.Warehouse,"返回仓库",82,654,209,50);
        if(n==0){
            Txt("暂无战绩截图",824,403,29,White,true,1);
            Txt("完成搜打撤后自动保存，最多保留最近 20 局。",824,464,18,Gray,false,1);
        }else{
            string path=reports[reportIndex];
            if(path!=currentReport){
                ReloadReport();currentReport=path;
                try{using(var source=new Bitmap(path))report=new Bitmap(source);}catch{}
            }
            if(report!=null){
                float scale=Math.Min(1046f/report.Width,587f/report.Height);
                g.DrawImage(report,844-report.Width*scale/2,428-report.Height*scale/2,report.Width*scale,report.Height*scale);
            }else Txt("截图读取失败",844,416,24,Orange,true,1);
            Num(File.GetLastWriteTime(path).ToString("yyyy-MM-dd  HH:mm"),84,312,18,White);
            Num((reportIndex+1)+"   /   "+n,84,368,22,Mint);
            if(reportIndex>0)Button(440,"较新一局",82,418,209,49);
            if(reportIndex<n-1)Button(441,"较早一局",82,481,209,49);
        }
        Footer("ESC   返回仓库");
    }
    int category,tradePage;
    bool selling;
    readonly List<Reservation> offers=new List<Reservation>();
    readonly List<int> goods=new List<int>();
    // Unequipped legacy gear has no shipment row.
    int legacySale=-1;
    Reservation sale;
    public bool SalePending=>sale!=null||legacySale>=0;
    public void CancelSale(){sale=null;legacySale=-1;}
    public bool ReadySell(){
        var hit=SlotAt();if(!Preparing||hit==null||hit.kind!=18||SalePending||arsenal)return false;
        if(hit.ticket!=null)sale=hit.ticket;
        else if(hit.k>=52&&hit.k!=56)legacySale=Cargo.Slot(hit.k);
        return SalePending;
    }
    public void ResetTrade(bool sell=false,int filter=0){
        selling=sell;category=filter;tradePage=0;CancelSale();feedback="";
    }
    int SaleAmount=>sale==null?u.Retail(legacySale,u.grades[legacySale])/2:Profile.Price[sale.Key];
    void SalePanel(){
        if(!SalePending)return;
        actions.Clear();Box(-ox,-oy,W,H,Ink,192);
        int k=sale!=null?sale.Key:Cargo.Product(legacySale,u.grades[legacySale]);
        Box(452,229,536,346,0x102229);Rim(452,229,536,346,Dim);
        Txt("确认出售",487,274,25,White,true);
        IconAt(k,484,318,201,112);
        Txt(Round.Items[k],715,341,22,White,true);
        Txt("获得   +"+SaleAmount.ToString("N0")+" 魔拉",715,399,21,Orange,true);
        Button(432,"取消",486,483,212,56);Button(433,"确认出售",728,483,224,56,true);
    }
    public void TradeAction(int id){
        if(id==432){CancelSale();return;}
        if(id==433&&SalePending){
            int got=0;
            if(sale!=null){
                if(!sale.source.planned.ContainsKey(sale.row))got=u.Sell(u.shipments.IndexOf(sale.source),sale.row);
            }else if(u.Own(legacySale)&&!u.Wear(legacySale)){
                int amount=SaleAmount;if(u.Trade(legacySale,false))got=amount;
            }
            CancelSale();feedback=got>0?"已出售    +"+got+" 魔拉":"库存已变化";return;
        }
        if(screen==Page.Warehouse&&details){
            if(id==440)reportIndex--;
            if(id==441)reportIndex++;
            return;
        }
        if(screen!=Page.Shop)return;
        if(id==420||id==421){ResetTrade(id==421);return;}
        if(id>=422&&id<429){category=id-422;tradePage=0;feedback="";return;}
        if(id==430||id==431){tradePage+=id==430?-1:1;feedback="";return;}
        int i=tradePage*12+id-450;
        if(id<450||id>=462||i<0||i>=goods.Count)return;
        int k=goods[i];
        if(selling){
            if(offers[i]==null)legacySale=Cargo.Slot(k);else sale=offers[i];
        }else feedback=u.BuyStock(k)?"入库  "+Round.Items[k]+"   −"+u.Asking(k):u.Stored+Cargo.Size(k)>Profile.StoreCapacity?"仓库空间不足，请先出售":"余额不足或无法写入";
        if(u.failed)feedback="存档写入失败";
    }
    static int Family(int k)=>Round.Weapon(k)?1:k>=49&&k<52?2:Round.Healing(k)>0?4:k>=52?3:k>=36?5:6;
    void Market(){
        Section("军需处","FREE TRADE    /    "+u.Stored+" / 112");
        Button(420,"购买",290,149,114,46,!selling);
        Button(421,"出售",412,149,114,46,selling);
        Button(Act.Warehouse,"仓库",925,149,111,46);
        string[] tags={"全部","武器","弹药","装备","药品","钥匙卡","物资"};
        for(int j=0;j<tags.Length;j++)Button(422+j,tags[j],81+j*119,243,110,41,category==j);
        Txt("仓库   "+u.Stored+" / 112 格",1353,264,17,u.Stored>=112?Orange:Gray,true,2);
        goods.Clear();offers.Clear();
        void Add(int k,Reservation ticket=null){
            if(category!=0&&category!=Family(k))return;
            goods.Add(k);offers.Add(ticket);
        }
        if(selling){
            foreach(var ticket in u.Stock())Add(ticket.Key,ticket);
            for(int j=0;j<4;j++)if(u.Own(j)&&!u.Wear(j))Add(Cargo.Product(j,u.grades[j]));
        }else for(int fam=1;fam<=6;fam++)for(int k=0;k<Round.Items.Length;k++)if(Family(k)==fam)Add(k);
        int pages=Math.Max(1,(goods.Count+11)/12);
        tradePage=Math.Min(Math.Max(0,tradePage),pages-1);
        if(goods.Count==0)Txt("没有该类可出售物资",720,460,25,Gray,true,1);
        for(int j=0;j<12;j++){
            int i=tradePage*12+j;if(i>=goods.Count)break;
            int k=goods[i],x=81+j%3*428,y=303+j/3*88,tint=Round.Grades[Round.Grade(k)];
            int price=!selling?u.Asking(k):offers[i]!=null?Profile.Price[k]:u.Retail(Cargo.Slot(k),Cargo.Tier(k))/2;
            Box(x,y,416,80,0x16292f);Box(x,y,3,80,tint);
            IconAt(k,x+8,y+6,106,66);
            Txt(Round.Items[k],x+123,y+23,17,White,true);
            string info=Cargo.Format(k)+" 格";
            if(Find.MaxWear(k)>0)info+="   "+(offers[i]?.source.WearAt(offers[i].row)??(selling?u.Durability(Cargo.Slot(k)):Find.MaxWear(k)))+"/"+Find.MaxWear(k);
            Txt(info,x+123,y+55,14,Gray);
            Num(price.ToString("N0"),x+309,y+40,19,Orange,2);
            Button(450+j,selling?"出售":"购买",x+322,y+17,83,46);
        }
        Txt(selling?"已穿戴和预装物资需先卸下或拖回仓库。":"购买后自动入库，可在准备页拖动配装。",82,700,17,Gray);
        if(tradePage>0)Button(430,"上一页",926,674,129,49);
        Num((tradePage+1)+" / "+pages,1135,699,20,Mint,1);
        if(tradePage+1<pages)Button(431,"下一页",1211,674,140,49);
        SalePanel();
    }
}
}
