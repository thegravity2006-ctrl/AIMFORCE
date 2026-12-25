using System;
namespace Forge {
// Virtual perk cards. Each two-bit field selects one independently saved option.
static class Workshop {
    public static readonly string[] Slots={"显示模块","平衡模块","储备模块","辅助模块"};
    public static readonly string[,] Names={
        {"默认","疾影视窗","稳像视窗","巡游视窗"},
        {"默认","轻量框架","缓震框架","平衡框架"},
        {"默认","增容匣","轻量匣","标准加长匣"},
        {"默认","检索芯片","动态芯片","校准芯片"}};
    public static readonly string[] Metrics={"视野响应","镜头稳定","移动速度","容量","搜索速度"};
    static readonly int[,] Values={
        {0,0,0,0,0},{30,-8,0,0,0},{-10,22,0,0,0},{10,0,0,0,8},
        {0,0,0,0,0},{0,-12,9,0,0},{0,28,-6,0,0},{8,12,-3,0,0},
        {0,0,0,0,0},{-12,0,-4,40,0},{15,0,6,-20,0},{0,0,-2,20,0},
        {0,0,0,0,0},{-8,0,0,0,38},{16,0,4,0,-10},{0,17,0,0,-7}
    };
    public static int Part(int code,int slot)=>(code>>(2*slot))&3;
    public static int Fit(int code,int slot,int option)=>(code&~(3<<(2*slot)))|(option<<(2*slot));
    public static int Score(int code,int stat){
        int value=0;for(int i=0;i<4;i++)value+=Values[i*4+Part(code,i),stat];return value;
    }
    public static string Change(int slot,int option){
        string line="";
        for(int i=0;i<5;i++){
            int n=Values[slot*4+option,i];if(n==0)continue;
            line+=(line==""?"":"     ")+Metrics[i]+" "+(n>0?"+":"")+n+"%";
        }
        return line==""?"无额外效果":line;
    }
    public static int Stock(int model,int code)=>(int)Math.Round(Catalog.Mag[model]*(1+.01*Score(code,3)));
}
partial class Round {
    public float Bonus(int i)=>Mobile?.01f*Workshop.Score(user.mods[gear],i):0;
}
partial class Interface {
    public int part;
    public void ChangePart(int id){
        if(id>=250&&id<254){part=id-250;feedback="";return;}
        if(id<240||id>244)return;
        u.mods[chosen]=id==244?0:Workshop.Fit(u.mods[chosen],part,id-240);
        u.Save();feedback=u.failed?"无法保存":"已保存  ·  "+Catalog.Gear[chosen];
    }
    void WorkshopScreen(){
        Section("改枪","WORKSHOP    /    04");
        LoadCards();
        for(int i=0;i<10;i++){
            float y=249+i*46;
            bool h=Region(230+i,79,y,222,42);
            Box(79,y,222,42,i==chosen?0x1f4a40:h?0x2e4144:0x142629);
            Num((i+1).ToString("00"),94,y+22,15,Dim);
            Txt(Catalog.Gear[i],127,y+21,17,i==chosen?Mint:White,true);
            if(u.mods[i]!=0)Dot(283,y+21,4,Mint);
        }
        int code=u.mods[chosen],candidate=code;
        if(hover>=240&&hover<=243)candidate=Workshop.Fit(code,part,hover-240);
        if(hover==244)candidate=0;
        Box(319,249,510,249,0x142427);
        g.DrawImage(cards[chosen],369,261,414,221);
        Txt(Catalog.Style[chosen],339,276,17,Gray);
        for(int j=0;j<5;j++){
            int y=528+39*j,a=Workshop.Score(code,j),b=Workshop.Score(candidate,j);
            Txt(Workshop.Metrics[j],335,y,16,Gray);
            Box(456,y-3,198,6,Dim,66);Box(456,y-3,(100+a)*1.2f,6,Mint,130);
            Box(456,y-3,(100+b)*1.2f,6,b<a?Orange:Mint);
            string Value(int stat)=>j==3?Workshop.Stock(chosen,stat).ToString():(100+Workshop.Score(stat,j))+"%";
            Txt(Value(code),682,y,17,White,true);
            if(a!=b)Txt("→ "+Value(candidate),746,y,17,b<a?Orange:Mint,true);
        }
        for(int j=0;j<4;j++){
            int x=850+128*j;
            bool h=Region(250+j,x,249,120,80);
            Box(x,249,120,80,j==part?0x225144:h?0x304445:0x19292b);
            Txt(Workshop.Slots[j],x+60,272,17,j==part?Mint:White,true,1);
            Txt(Workshop.Names[j,Workshop.Part(code,j)],x+60,305,15,Gray,false,1);
            if(j==part)Box(x,326,120,3,Mint);
        }
        for(int i=0;i<4;i++){
            int y=347+76*i;
            bool on=Workshop.Part(code,part)==i,h=Region(240+i,850,y,504,69);
            Box(850,y,504,69,on?0x1b4036:h?0x293d3f:0x16272a);
            Txt(Workshop.Names[part,i],867,y+21,19,on?Mint:White,true);
            Txt(Workshop.Change(part,i),867,y+49,15,Gray);
            Txt(on?"已装配":"装配",1328,y+22,16,on?Mint:White,true,2);
        }
        Txt("悬停对比，点击装配并保存",850,686,16,Gray);
        Button(244,"恢复默认",1183,662,171,47);
    }
}
}
