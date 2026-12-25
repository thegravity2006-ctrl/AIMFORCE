using System;
using System.Drawing;
namespace Forge {
partial class Interface {
    public bool fitting;
    int fitAngle=1,fitStamp=-1;
    bool fitUpper=true;
    Preview dressing;
    Mesh mannequin;
    Bitmap portraitKit;
    void FitControls(int id){
        if(id==175)fitting=true;
        if(id==176)fitAngle=(fitAngle+7)%8;
        if(id==177)fitAngle=(fitAngle+1)%8;
        if(id==178)fitUpper=!fitUpper;
        if(id==179)fitAngle=(fitAngle+4)%8;
    }
    void FittingRoom(){
        int stamp=fitAngle*2+(fitUpper?1:0);
        for(int i=0;i<4;i++)stamp=stamp*4+(u.Wear(i)?u.grades[i]:0);
        if(stamp!=fitStamp){
            if(dressing==null){
                dressing=new Preview(1386,792);mannequin=new Mesh();
            }
            // No raid generation, RNG changes, inventory mutations or record writes.
            var pose=new Round(u,port,1,33){pos=V.Y*1.58f,yaw=0,pitch=-.06f,age=.5f,grounded=false};
            mannequin.count=0;
            Avatar.Draw(mannequin,pose,null,false,true);
            float angle=(2-fitAngle)*(float)Math.PI/4;
            portraitKit=dressing.Render(0,angle,.055f,fitUpper?1.82f:1,0,fitUpper?.394f:0,portraitKit,mannequin);
            fitStamp=stamp;
        }
        const int x=80,y=316,w=693,h=396;
        Box(x,y,w,h,0x121f23);
        Fade(x,y,w,h,0x345457,136,4,true);
        for(int j=0;j<23;j++){
            int line=j%5==0?17:6;
            Line(x+157,345+j*15,x+157+line,345+j*15,Gray,1,j%5==0?119:55);
            Line(x+w-157-line,345+j*15,x+w-157,345+j*15,Gray,1,j%5==0?119:55);
        }
        g.DrawImage(portraitKit,x,y,w,h);
        Num("OPERATOR",100,343,14,Mint);
        Txt("穿戴预览",100,371,22,White,true);
        string[] angles={"正面","左前","左侧","左后","背面","右后","右侧","右前"};
        Txt(angles[fitAngle],749,349,18,Mint,true,2);
        Button(176,"向左转",99,488,107,45);
        Button(177,"向右转",645,488,107,45);
        Button(179,"转身",99,645,107,45);
        Button(178,fitUpper?"看全身":"看近景",645,645,107,45);
        Rim(x,y,w,h,Gray,66);
    }
}
}
