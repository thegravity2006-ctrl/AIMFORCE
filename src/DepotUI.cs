using System;
namespace Forge {
partial class Interface {
    public int slot,chosen,shopFocus=-1;
    public string feedback="";
    void LoadCards(){
        if(cards[0]!=null)return;
        var small=new Preview(486,258);
        for(int j=0;j<cards.Length;j++)cards[j]=small.Render(j);
    }
    public void DepotAction(int id){
        if(id>=175&&id<=179){FitControls(id);return;}
        if(id>=300){StockAction(id);return;}
        if(id>=180&&id<184){u.TogglePart(id-180);}
        else if(id>=160&&id<170){feedback=u.SelectWeapon(slot,id-160)?"已配备":"请先购买或从对局带出";}

        else if(id==171||id==170){slot=id-170;fitting=false;}
        else if(id==172)u.Outfit(1,-1);

        else if(id>=230&&id<240)chosen=id-230;
        else if(id>=240)ChangePart(id);
        if(u.failed)feedback="存档写入失败，请检查本地存储";
    }

    void Section(string title,string en){
        Header();
        Box(48,121,1344,627,Ink,237);Box(48,121,5,62,Mint);
        Txt(title,79,165,33,White,true);Num(en,80,201,15,Mint);
        if(feedback.Length>0)Txt(feedback,721,173,18,Orange,true,1);
        Txt("可用魔拉",1102,171,16,Gray);Num(u.tokens.ToString("N0"),1356,173,32,Orange,2);
        Line(79,227,1358,227,White,1,46);
        Footer(shopFocus>=0&&screen==Page.Shop?"ESC  返回配装":"ESC  返回出发准备");
    }

    void Outfit(){
        Section("配装","LOADOUT    /    02");
        LoadCards();
        {
            Button(170,"主武器",80,251,146,50,!fitting&&slot==0);
            Button(171,"副武器",237,251,146,50,!fitting&&slot==1);
            Button(175,"穿戴预览",394,251,175,50,fitting);
            if(u.secondary>=0&&!fitting)Button(172,"卸下副武器",586,251,187,50);
        }
        if(fitting)FittingRoom();
        else for(int i=0;i<10;i++){
            int x=80+i/5*353,y=316+i%5*79;
            bool h=Region(160+i,x,y,340,72);
            bool equipped=i==(slot==0?u.gear:u.secondary);
            Box(x,y,340,72,equipped?0x1c4239:h?0x253e40:0x16272a);
            if(equipped)Box(x,y,3,72,Mint);
            g.DrawImage(cards[i],x+11,y+2,126,67);
            Txt(Catalog.Gear[i],x+148,y+22,19,White,true);
            Txt(u.HasWeapon(i)?Catalog.Style[i]:"未持有  ·  "+u.Asking(39+i)+" 魔拉",x+148,y+49,15,Gray);
            if(i==u.gear||i==u.secondary)Txt(i==u.gear?"主":"副",x+314,y+36,16,Mint,true,1);
        }
        Line(801,254,801,702,Gray,1,65);
        {
            Cards();
            for(int i=0;i<4;i++){
                int y=340+i*53;
                Box(836,y,520,49,0x16272a);
                Txt(Profile.Parts[i]+(u.Own(i)?"   "+u.grades[i]+" 级":""),854,y+24,18,White,true);
                if(u.Own(i)){
                    string benefit=i<2?"容量 +"+u.BonusSlots(i,u.grades[i])+" 格":"耐久 "+u.Durability(i)+" / "+Find.MaxWear(Cargo.Product(i,u.grades[i]));
                    Txt(u.Wear(i)?benefit:"未穿戴",1169,y+24,16,u.Wear(i)?Mint:Gray,false,2);
                    Button(180+i,u.Wear(i)?"卸下":"穿戴",1208,y+4,134,40);
                }else{
                    Txt(u.Retail(i,1)+" 起",1169,y+24,16,Gray,false,2);
                    Button(184+i,"去购买",1208,y+4,134,40);
                }
            }
            Txt("弹药",837,586,18,Gray);
            for(int i=0;i<3;i++)Button(340+i,(i+1)+" 级  "+(i==0?"∞":u.supply[i]),919+146*i,563,137,45,u.CurrentAmmo==i+1);
            Txt("随身 "+u.Capacity+" 格    /    安全箱 9 格    /    药包 × "+(u.drugs+2),837,642,17,Mint);
            Button(Act.Home,"完成配装",833,674,523,49,true);
        }

    }
}
}
