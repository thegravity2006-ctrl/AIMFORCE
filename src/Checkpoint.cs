using System;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace Forge {
static partial class DistrictArt {
    // The unused 64-pixel strip at the bottom of the existing 2048 atlas.
    static void DoorPlates(Graphics g){
        var save=g.Save();g.ResetTransform();
        using(var dark=new SolidBrush(Color.FromArgb(14,29,35)))
        using(var white=new SolidBrush(Color.FromArgb(234,241,225)))
        using(var title=new Font("Microsoft YaHei UI",39,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var display=new Font("Microsoft YaHei UI",36,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var code=new Font("Bahnschrift",44,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var mid=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
            g.FillRectangle(dark,0,1984,2048,64);
            for(int k=0;k<3;k++){
                int x=k*336;
                using(var band=new SolidBrush(Color.FromArgb(unchecked((int)0xff000000)|Profile.CardColors[k]))){
                    g.FillRectangle(band,x+4,1988,79,56);
                    g.DrawString(AccessRoom.Codes[k],code,dark,x+43,2019,mid);
                    g.DrawString(AccessRoom.Names[k],title,white,x+209,2015,mid);
                }
            }
            string[] states={"请刷卡","缺少卡片","验证通过","已开放"};
            int[] inks={0x9ddaff,0xff8667,0xffdc7a,0x6bffd2};
            for(int k=0;k<states.Length;k++){
                int x=1008+k*256;
                using(var band=new SolidBrush(Color.FromArgb(unchecked((int)0xff000000)|inks[k]))){
                    g.FillRectangle(band,x+6,1992,7,48);
                    g.DrawString(states[k],display,band,x+128,2015,mid);
                    g.FillRectangle(band,x+243,1992,7,48);
                }
            }
        }
        g.Restore(save);
    }
}
partial class Port {
    static void DoorPlate(Mesh m,V p,V normal,float width,int id){
        int source=id<3?id*336:1008+(id-3)*256,size=id<3?336:256;
        V right=V.Cross(normal,V.Y)*(.5f*width),up=V.Y*(width*32/size);
        int first=m.count;
        m.Face(p,right,up,normal,0xffffff,id<3?16:24);
        for(int i=first;i<m.count;i++){
            var dp=m.v[i].p-p;
            m.v[i].u=(source+(V.Dot(right,dp)>0?size-2:2))/2048f;
            m.v[i].v=(dp.y>0?1986:2046)/2048f;
        }
    }
    void Checkpoint(AccessRoom room,int trim){
        const int black=0x18252b,frame=0x32454b,alloy=0x86969b,white=0xe3e2cb;
        float x=room.center.x,z=room.center.z;
        int type=room.key,clad=type==0?0x4b727e:type==1?0x937044:0x72687e;
        void B(float u,float h,float v,float w,float height,float d,int c,int material=2){
            map.Box(x+u,h,z+v,w,height,d,c,material);
        }
        // Threshold lights, drain, perforated steel apron and suspended canopy.
        B(0,.013f,-3.624f,2.176f,.026f,1.653f,frame);
        for(int k=-5;k<=5;k++)B(0,.033f,-3.617f+k*.136f,1.92f,.015f,.051f,alloy);
        B(0,3.828f,-3.652f,5.956f,.211f,1.533f,frame);
        Barrier(x,3.828f,z-3.652f,5.956f,.211f,1.533f);
        B(0,3.779f,-4.431f,5.967f,.127f,.087f,trim);
        B(0,3.696f,-4.231f,3.881f,.059f,.148f,0xffecc3,4);
        B(0,3.224f,-3.133f,3.901f,.823f,.214f,black);
        DoorPlate(map,new V(x,3.224f,z-3.246f),V.Z*-1,3.746f,type);
        for(int a=-1;a<=1;a+=2){
            B(a*1.083f,1.379f,-3.064f,.178f,2.773f,.215f,frame);
            B(a*1.092f,1.39f,-3.183f,.043f,2.643f,.037f,trim,4);
            B(a*2.783f,1.872f,-3.078f,.235f,3.741f,.178f,frame);
            B(a*2.653f,3.158f,-3.114f,.152f,1.125f,.191f,frame);
            map.Line(new V(x+a*2.663f,2.867f,z-3.159f),new V(x+a*2.663f,3.719f,z-4.225f),.062f,alloy);
            B(a*2.367f,1.864f,-3.053f,.303f,3.674f,.063f,clad,48);
            for(int k=0;k<4;k++)B(a*2.78f,.301f+k*.269f,-3.181f,.208f,.103f,.056f,k%2==0?trim:white);
            B(a*1.027f,.043f,-3.776f,.057f,.021f,1.536f,trim);
            B(a*1.988f,.409f,-3.065f,1.539f,.456f,.061f,frame);
            // Side cladding, card type and condensation louvers fit inside the existing wall clearance.
            B(a*2.959f,1.94f,0,.088f,3.352f,5.685f,clad,48);
            for(int k=-3;k<=3;k++)B(a*3.046f,1.93f,.877f*k,.092f,3.606f,.111f,frame);
            B(a*3.069f,2.739f,0,.109f,1.036f,4.945f,black);
            DoorPlate(map,new V(x+a*3.132f,2.739f,z),V.X*a,4.694f,type);
            B(a*3.069f,1.121f,0,.111f,1.362f,3.257f,frame);
            for(int k=0;k<7;k++)B(a*3.138f,.587f+k*.174f,0,.084f,.082f,3.156f,alloy);
            Barrier(x+a*3.034f,1.881f,z,.256f,3.762f,5.751f);
            B(a*3.075f,3.481f,0,.125f,.11f,5.666f,trim,4);
            B(a*1.839f,1.826f,3.052f,1.502f,3.474f,.064f,clad,48);
            B(a*2.784f,1.872f,3.068f,.235f,3.741f,.178f,frame);
            B(a*2.762f,4.026f,-.377f,.173f,.279f,5.897f,frame);
            Barrier(x+a*2.762f,4.026f,z-.377f,.173f,.279f,5.897f);
        }
        B(0,2.867f,3.106f,4.813f,1.027f,.101f,frame);
        DoorPlate(map,new V(x,2.867f,z+3.166f),V.Z,4.667f,type);
        for(int k=0;k<3;k++){
            Tube(new V(x-2.551f,.476f+k*.213f,z+3.143f),new V(x+2.551f,.476f+k*.213f,z+3.143f),.068f,k==1?trim:alloy,7);
        }
        Barrier(x,1.783f,z+3.103f,5.741f,3.564f,.187f);
        B(1.73f,1.89f,-3.086f,1.002f,1.419f,.104f,frame);
        for(int k=0;k<7;k++)B(1.73f,1.344f+k*.144f,-3.171f,.923f,.082f,.079f,black);
        B(1.729f,2.454f,-3.167f,.664f,.065f,.067f,trim);
        // Contactless reader on the left, with a raised cover, contact slot and status screen.
        B(-1.685f,1.461f,-3.118f,.894f,1.042f,.191f,frame);
        B(-1.685f,1.472f,-3.226f,.79f,.891f,.079f,black);
        B(-1.685f,1.996f,-3.263f,.973f,.096f,.391f,alloy);
        B(-1.687f,1.278f,-3.288f,.589f,.219f,.062f,frame);
        B(-1.687f,1.296f,-3.325f,.494f,.071f,.029f,black);
        B(-1.687f,1.355f,-3.336f,.432f,.017f,.014f,trim,4);
        for(int k=-1;k<=1;k+=2)for(int j=-1;j<=1;j+=2)
            map.Disc(new V(x-1.685f+k*.396f,1.47f+j*.469f,z-3.224f),V.Z*-1,.031f,alloy,2,8);
        Barrier(x-1.685f,1.471f,z-3.208f,.906f,1.061f,.216f);
        // Three distinct roof profiles visible from hills and zip lines.
        if(type==0){
            for(int s=-1;s<=1;s+=2){
                Wall(x+s*1.036f,4.391f,z+.608f,1.733f,1.012f,2.373f,clad,2);
                for(int k=0;k<5;k++)B(s*1.036f,4.081f+k*.161f,-.603f,1.613f,.083f,.071f,frame);
                for(int k=-1;k<=1;k+=2){
                    V p=new V(x+s*1.036f,4.903f,z+.608f+k*.561f);
                    map.Disc(p,V.Y,.522f,black,2,16);
                    for(int j=-3;j<=3;j++)map.Line(p+new V(.124f*j,.026f,-.452f),p+new V(.124f*j,.026f,.452f),.019f,alloy);
                }
            }
        }else if(type==1){
            for(int k=-2;k<=2;k++){
                B(0,4.168f,k*.992f,4.983f,.53f,.254f,frame);
                B(0,4.381f,k*.992f,5.019f,.128f,.37f,clad);
                Barrier(x,4.168f,z+k*.992f,4.983f,.553f,.362f);
            }
        }else{
            for(int k=-1;k<=1;k++){
                float u=k*1.596f;
                B(u,4.357f,.245f,1.226f,.932f,3.764f,clad);
                B(u,4.813f,.245f,1.354f,.135f,3.914f,frame);
                B(u,4.371f,-1.648f,.921f,.497f,.038f,black);
                for(int j=0;j<3;j++)B(u,4.233f+j*.129f,-1.688f,.998f,.059f,.056f,alloy);
                Barrier(x+u,4.393f,z+.245f,1.354f,.99f,3.914f);
            }
        }
    }
}
}
