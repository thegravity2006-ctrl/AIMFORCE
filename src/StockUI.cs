using System;
using System.Collections.Generic;
namespace Forge {
partial class Interface {
    public void StockAction(int id){
        if(id>=340&&id<=342){
            if(id==340||u.supply[id-340]>0){u.ammoTier=id-339;u.Save();}
        }
    }

    void Cards(){
        string[] labels={"蓝港","金岭","紫杉"};
        Txt("卡包",836,266,18,White,true);
        for(int j=0;j<3;j++){
            int x=918+144*j;Box(x,242,134,48,0x1c3033);
            Box(x,242,4,48,Profile.CardColors[j]);
            Txt(labels[j]+(u.HasCard(j)?"  "+u.uses[j]+"/20":"  —"),x+67,266,16,u.HasCard(j)?Mint:Gray,true,1);
        }
        Txt("九格安全箱    /    卡包和安全箱撤离失败保留",837,313,16,Mint);
    }


}
}
