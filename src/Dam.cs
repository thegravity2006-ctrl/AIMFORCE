using System;
using System.Collections.Generic;
namespace Forge {
partial class Port {
    const int Concrete=0xb9b29d,Steel=0x424e51,Painted=0xd87735,Stripe=0xe2c481,Water=0x1d646b;
    public const float RunTime=1200;
    public const float CanalLevel=-1.385f,BasinLevel=9.01f;
    public static readonly int[] Crossings={34,80,126};
    public static bool Bridge(float z){foreach(int t in Crossings)if(Math.Abs(t-z)<5)return true;return false;}
    public string District(V p){
        if(p.z< -18 || Math.Abs(p.x)>110){
            var n=ClosestCamp(p);
            if(n!=null && Round.Range(n.at,p)<38)return n.name;
            if(p.z< -320)return p.x<0?"西南林地":"南部荒原";
            return Math.Abs(p.x)<90?"河谷南路":p.x<0?"西侧山道":"东侧公路";
        }
        if(p.z>=154)return "坝顶控制区";
        if(Math.Abs(Math.Abs(p.x)-60)<5 && p.z>=127)return "登坝梯道";
        if(p.z<22)return "南岸入口";
        if(Math.Abs(p.x)<13)return "泄洪渠";
        return p.x<0?(p.z<79?"西岸仓储区":"西岸变电站"):(p.z<79?"东岸罐区":"东岸泵站");
    }
    void Barrier(float x,float y,float z,float w,float h,float d){walls.Add(new Solid(new V(x,y,z),new V(w,h,d)));}
    void Road(float x,float z,float w,float d,bool across,float y=0){
        map.Face(new V(x,y+.019f,z),V.X*(w*.5f),V.Z*(d*.5f),V.Y,0x4b504f,across?15:13);
        for(int i=map.count-6;i<map.count;i++){
            V at=map.v[i].p;
            map.v[i].u=across?at.z-z:at.x-x;
            map.v[i].v=(across?d:w)*.5f;
        }
        for(int s=-1;s<=1;s+=2){
            if(across)map.Box(x,y+.026f,z+s*(d*.5f-.42f),w,.012f,.12f,Stripe,2);
            else map.Box(x+s*(w*.5f-.42f),y+.026f,z,.12f,.012f,d,Stripe,2);
        }
        float len=across?w:d;
        for(float i=2;i<len-2;i+=5.5f)map.Box(across?x+i-len/2:x,y+.035f,across?z:z+i-len/2,across?2.9f:.126f,.01f,across?.126f:2.9f,0xe3ddc5,2);
    }
    void Rail(float x,float y,float z,float length,bool across,int c=Painted){
        Barrier(x,y+.64f,z,across?length:.14f,1.28f,across?.14f:length);
        for(int j=0;j<3;j++)map.Box(x,y+.15f+j*.54f,z,across?length:.089f,j==0?.28f:.079f,across?.089f:length,j==0?Steel:c,2);
        int n=(int)Math.Ceiling(length/3.3f);
        for(int i=0;i<=n;i++){
            float v=i*length/n-length/2;
            map.Box(x+(across?v:0),y+.64f,z+(across?0:v),.104f,1.27f,.104f,Steel,2);
        }
    }
    void Channel(){
        map.Box(0,-.24f,2,220,.48f,40,0x928e7d,0);
        map.Face(new V(0,CanalLevel,88),V.X*11,V.Z*66,V.Y,Water,6);
        map.Box(0,-.84f,22,22,1.68f,.32f,Concrete);
        Rail(0,0,21.92f,22,true);
        foreach(int s in new[]{-1,1}){
            map.Box(s*60,-1,88,98,2,132,0x918e7c,0);
            for(int i=0;i<4;i++){
                float start=i==0?22:Crossings[i-1]+5,stop=i==3?154:Crossings[i]-5;
                Rail(s*11,0,(stop+start)/2,stop-start,false);
                for(float z=start+1;z<stop;z+=3.8f)map.Box(s*10.74f,-.73f,z,.57f,1.5f,.61f,Concrete);
            }
            Road(s*20,82,10,144,false);
            Road(s*80,81,8,142,false);
        }
        Road(0,5,10,32,false);
        Road(0,14,177,9,true,.03f);
        foreach(int z in Crossings){
            map.Box(0,-.255f,z,22.2f,.51f,10,Steel,2);
            Road(0,z,167,9.96f,true,.032f);
            for(int s=-1;s<=1;s+=2){
                Rail(0,.02f,z+s*4.99f,22.2f,true);
                for(int i=-1;i<=1;i+=2){
                    Wall(i*10.64f,2.09f,z+s*4.84f,.52f,4.18f,.58f,Steel,2);
                    map.Box(i*10.64f,4.12f,z+s*4.84f,.61f,.32f,.61f,0xffb150,4);
                }
                if(z!=80)continue;
                map.Box(0,4,z+s*4.84f,21.28f,.31f,.34f,Painted,2);
                for(int j=0;j<8;j++)map.Line(new V(-10.64f+j*2.66f,(j&1)*2.73f+1.19f,z+s*4.84f),new V(-10.64f+(j+1)*2.66f,(1-(j&1))*2.73f+1.19f,z+s*4.84f),.123f,Painted);
                Barrier(0,2.09f,z+s*4.84f,21.28f,4.18f,.32f);
            }
        }
    }
    void DamBody(){
        Wall(0,Deck*.5f,173,704,Deck,38,Concrete);
        Road(0,161,700,8,true,Deck);
        map.Box(0,Deck-.56f,153.89f,216,1.02f,.24f,Steel,2);
        map.Box(0,Deck-.26f,153.72f,216,.18f,.09f,Painted,2);
        for(int j=-9;j<=9;j++){
            float x=j*11;
            if(Math.Abs(j)==5||Math.Abs(j)==6)continue;
            Wall(x,5,152.87f,1.68f,10,2.47f,0x8e8e80);
            map.Box(x,9.12f,151.48f,1.81f,.46f,.36f,Painted,2);
            if(Math.Abs(j)>1)Number(Math.Abs(j),x,7.54f,151.60f,1.73f,sand);
        }
        for(int i=-1;i<=1;i++){
            float x=i*6.63f;
            map.Box(x,4.2f,151.39f,5.29f,9.84f,.95f,ink,2);
            for(int j=0;j<5;j++)map.Box(x,5.21f+j*.78f,150.87f,5.1f,.21f,.17f,Steel,2);
            Spill(x,i);
        }
        Rail(0,Deck,154.07f,111.6f,true);
        for(int s=-1;s<=1;s+=2){
            Rail(86*s,Deck,154.07f,44,true);
            float x=s*60;
            for(int i=0;i<54;i++){
                float h=(i+1)*.2f,z=127.25f+i*.5f;
                Wall(x,h/2,z,8,h,.50f,0xb9b4a3);
                map.Box(x,h+.003f,z-.201f,8,.009f,.088f,i%6==0?yellow:gray,2);
                if(i%3==0)for(int a=-1;a<=1;a+=2)map.Box(x+a*4,h+.51f,z,.11f,1.29f,.11f,Steel,2);
                for(int a=-1;a<=1;a+=2)Barrier(x+a*4,h+.59f,z,.13f,1.25f,.5f);
            }
            for(int a=-1;a<=1;a+=2){
                for(int j=0;j<2;j++)map.Line(new V(x+a*4,.63f+j*.59f,127),new V(x+a*4,Deck+.63f+j*.59f,154),.06f,Painted);
                Wall(x+a*4.57f,1.97f,126.26f,.68f,3.94f,.68f,Steel,2);
                map.Box(x+a*4.57f,3.71f,126.26f,.71f,.36f,.71f,0x65ffd8,4);
            }
            map.Box(x,4.24f,126.26f,9.82f,.69f,.5f,Steel,2);
            for(int i=-1;i<=1;i+=2)for(int a=-1;a<=1;a+=2)map.Line(new V(x+2*i+a*.25f,4.11f,125.99f),new V(x+2*i,4.39f,125.99f),.048f,0x55f4c6,4);
            Barrier(x,4.24f,126.26f,9.82f,.69f,.5f);
        }
        map.Face(new V(0,BasinLevel,283),V.X*390,V.Z*91,V.Y,Water,6);
        Hydrology();
        Rail(0,Deck,191.88f,704,true);
        for(int i=-1;i<=1;i+=2){
            float x=i*12;
            for(int j=0;j<2;j++){
                float z=156+j*9;
                Wall(x,Deck+6.5f,z,1.08f,13,1.06f,0xba5c27,2);
                map.Box(x,Deck+10,z,1.11f,.74f,1.11f,Stripe,2);
                map.Box(x,Deck+13.74f,z,.4f,.68f,.4f,0xff8e41,4);
                map.Line(new V(x,Deck+6,z),new V(x-i*5,Deck+12,z),.24f,Painted);
            }
            map.Box(x,Deck+11.6f,160.5f,1.14f,.79f,10,Steel,2);
        }
        for(int j=0;j<2;j++){
            map.Box(0,Deck+12.59f,156+9*j,26,1.64f,1.38f,Painted,2);
            map.Box(0,Deck+12.98f,155.26f+9*j,26,.21f,.13f,Stripe,2);
        }
        for(int j=-4;j<=4;j++)map.Box(j*2.62f,Deck+12.43f,160.5f,.31f,.58f,9,Steel,2);
    }
    void House(float x,float z,float baseY,int number,int accent){
        rooms.Add(new V(x,baseY,z));float y=baseY;Controls(x,z,y,number,accent);RoomDetail(x,y,z,number,accent);
        int gallery=GallerySide(number);
        Gallery(x,y,z,number,accent);
        GalleryWindow(x,y,z,gallery,accent);
        // Open north/south doors and side entrances. Window frames share their solid bounds.
        for(int s=-1;s<=1;s+=2){
            for(int q=-1;q<=1;q+=2){
                float ax=x+q*5.37f,az=z+s*7;
                Wall(ax,y+3.08f,az,7.26f,6.16f,.35f,Concrete);
                if(s!=gallery)Wall(x+9*s,y+3.08f,z+q*4.16f,.36f,6.16f,5.66f,Concrete);
                map.Box(ax,y+.54f,az+s*.185f,7.26f,1.08f,.04f,accent,2);
                map.Box(x+9.19f*s,y+.54f,z+q*4.16f,.04f,1.08f,5.66f,accent,2);
                map.Box(ax,y+4.57f,az+s*.19f,6.59f,1.68f,.06f,0x213840,3);
                if(s!=gallery)map.Box(x+s*9.21f,y+4.57f,z+q*4.16f,.069f,1.68f,5.06f,0x213840,3);
                for(int j=-2;j<=2;j++){
                    map.Box(ax+1.21f*j,y+4.57f,az+s*.237f,.075f,1.71f,.08f,ink,2);
                    if(s!=gallery)map.Box(x+s*9.26f,y+4.57f,z+q*4.16f+j*.93f,.066f,1.71f,.093f,ink,2);
                }
                map.Box(x+q*1.82f,y+1.7f,az,.18f,3.4f,.54f,accent,2);
                Wall(x+q*7.8f,y+.63f,z+s*5.84f,1.97f,1.26f,1.78f,oliveBox,2);
                map.Box(x+q*7.8f,y+1.27f,z+s*5.84f,1.98f,.072f,1.81f,Steel,2);
            }
            Wall(x,y+4.75f,z+7*s,3.48f,2.82f,.35f,Steel,2);
            if(s!=gallery)Wall(x+9*s,y+4.75f,z,.36f,2.82f,2.66f,Steel,2);
            Shelter(x,y,z,s,number,accent);
            map.Box(x,y+3.29f,z+7.23f*s,2.19f,.067f,.29f,0xffefc3,4);
            map.Box(x+9.52f*s,y+3.41f,z,1.28f,.18f,3.67f,accent,2);

            for(int i=-1;i<=1;i++)map.Box(x+4.5f*s,y+5.69f,z+4*i,3.18f,.093f,.43f,0xffedb9,4);
            Wall(x+4.61f*s,y+1.06f,z+s*2.77f,2.32f,2.12f,1.29f,Steel,2);

        }
        // Roof and upper wings are rebuilt together with the other districts.

        map.Box(x,y+.013f,z,17.91f,.021f,13.9f,0x797e74,0);
    }
    const int oliveBox=0x727351;
    void Tower(float x,float z,float h,int paint){
        const float radius=4.6f;
        V p=new V(x,0,z);
        for(int j=0;j<9;j++){
            float dz=j-4,half=(float)Math.Sqrt(radius*radius-dz*dz);
            Barrier(x,h*.5f,z+dz,half*2,h,1.01f);
        }
        for(int i=0;i<24;i++){
            double a=i*Math.PI/12;V n=new V((float)Math.Cos(a),0,(float)Math.Sin(a)),t=V.Cross(n,V.Y);
            V q=p+n*radius;
            map.Face(q+V.Y*h*.5f,t*.607f,V.Y*h*.5f,n,Concrete);
            foreach(float y in new[]{.21f,h*.38f,h-.28f})map.Face(q+n*.02f+V.Y*y,t*.616f,V.Y*.146f,n,Steel,2);
            map.Face(q+n*.022f+V.Y*(h-1.36f),t*.617f,V.Y*.64f,n,paint,2);
            map.Line(q+V.Y*h,q+V.Y*(h+1.06f),.045f,Steel);
            map.Line(q+V.Y*(h+1.06f)-t*.61f,q+V.Y*(h+1.06f)+t*.61f,.048f,Painted);
        }
        map.Disc(p+V.Y*h,V.Y,4.66f,Steel,2,24);
        Wall(x,h*.5f,z-4.82f,.62f,h,.56f,Steel,2);
        for(int j=0;j<h;j++)map.Box(x,j+.5f,z-5.12f,.81f,.078f,.119f,paint,2);
    }


    void BuildDam(){
        ValleyRim();
        var random=new Random(715);
        // Preserve the original tree positions and trunk collisions in the main basin.
        for(int i=0;i<480*2*27;i++)random.Next();
        Channel();DamBody();Landscape();Utilities();
        House(-42,48,0,1,Painted);House(44,95,0,2,teal);House(-30,172,Deck,3,Painted);
        House(-92,56,0,4,teal);House(92,106,0,5,Painted);House(57,175,Deck,6,teal);
        House(-43,105,0,7,teal);House(37,12,0,8,rust);

        Tower(41,47,12,Painted);Tower(57,47,9,teal);Tower(57,63,9,teal);Tower(68,102,12,Painted);
        Tower(-71,91,11,teal);Tower(-88,138,15,rust);
        for(int j=0;j<3;j++){
            float x=-71.8f+j*7.5f;
            Wall(x,2.3f,111,6,4.6f,6,Steel,2);
            for(int k=0;k<9;k++)map.Box(x,1.2f+k*.38f,111,6.35f,.145f,6.3f,0x728484,2);
            for(int k=-1;k<=1;k++){
                map.Box(x+1.6f*k,6.36f,111,.28f,3.52f,.28f,ink,2);
                for(int n=0;n<6;n++)map.Box(x+1.6f*k,5+n*.45f,111,.69f,.18f,.69f,sand,2);
                if(j!=2)map.Line(new V(x+1.6f*k,8,111),new V(x+7.5f+1.6f*k,8,111),.041f,ink);
            }
        }
        foreach(int s in new[]{-1,1})Wall(s*6,1.7f,-18.13f,6,3.4f,.33f,gray);
        foreach(int s in new[]{-1,1}){
            Barrier(s*118,16,93,6.4f,32,1.2f);Barrier(s*118,Deck+14,187,6.4f,28,1.2f);
            Crane(s*118,93,32,-s);Crane(s*118,187,40,-s);
            for(int j=0;j<32;j++)Pine((115+random.Next(9))*s,-19+j*5.6f,8+random.Next(13),random);
            for(int j=1;j<16;j++)Pine((j*7+2)*s,-11-random.Next(3),8+random.Next(7),random);
            foreach(int z in new[]{22,44,62,90,116,140}){
                Wall(s*14.2f,3.6f,z,.21f,7.2f,.21f,Steel,2);
                map.Box(s*15.3f,7.1f,z,2.4f,.14f,.16f,Steel,2);
                map.Box(s*16.43f,6.96f,z,1.31f,.216f,.66f,0xffedc5,4);
                map.Box(s*14.2f,5.32f,z+1.22f,.11f,2.73f,1.85f,z<80?Painted:teal,2);
                map.Box(s*14.2f,4.5f,z+1.22f,.12f,.22f,1.85f,Stripe,2);
            }
            for(int j=0;j<6;j++){
                float z=23+j*23;
                for(int k=0;k<3;k++)Pine(s*(27+random.Next(5)),z+random.Next(5),6+random.Next(5),random);
                Pine(s*(99+random.Next(5)),z,11+random.Next(6),random);
            }
            for(int j=0;j<3;j++){
                float x=s*(56+j*9);
                Container(x,24,j==1?teal:rust);Container(x,24,gray,true);
                Container(92*s,20+4*j,j==1?teal:rust);
                Container(s*(36+j*11),68,teal);if(j!=1)Container(s*(36+j*11),68,rust,true);
                Container(s*(72+j*10),146,oliveBox);Container(s*(34+j*11),137,gray);
                Wall(s*(72+j*8),Deck+1.47f,174,5.6f,2.94f,2.8f,j==1?teal:rust,2);
            }
            foreach(int z in new[]{27,60,86,118,143}){
                Barricade(s*17,z);Barricade(s*23,z+1);
            }
            Barricade(s*6.85f,6.8f);Barricade(s*4,18.3f);
            Container(s*11,3,s==1?teal:rust);Container(s*11,3,gray,true);
            Container(s*14,9,s==1?rust:teal);LoadingSteps(s);
            Wall(s*5.73f,3.84f,10.1f,.69f,7.68f,.72f,Steel,2);
            map.Box(s*5.73f,1.17f,10.1f,.73f,1.88f,.76f,Painted,2);
            map.Line(new V(s*5.73f,4.43f,10.1f),new V(s*3.45f,6.2f,10.1f),.143f,Steel);
            map.Box(s*5.73f,7.87f,10.1f,.33f,.53f,.33f,0xff9251,4);
        }
        Wall(0,6.82f,10.1f,11.6f,1.36f,.64f,Steel,2);
        map.Box(0,6.18f,9.73f,11.75f,.112f,.076f,Painted,2);
        for(int s=-1;s<=1;s+=2){

            for(int j=1;j<=3;j++)for(int a=-1;a<=1;a+=2)map.Line(new V(s*(2+j*.6f),6.9f,9.75f),new V(s*(2.25f+j*.6f),6.9f+.32f*a,9.75f),.085f,0xffb960,4);
        }
        Yards();Outskirts();
        for(int j=0;j<12;j++)map.Box(-4.18f+j*.76f,.049f,8.68f,.37f,.01f,1.45f,0xd1cbad,2);
    }
}
}
