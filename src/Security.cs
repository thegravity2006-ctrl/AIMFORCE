using System;
using System.Collections.Generic;
namespace Forge {
sealed class AccessRoom {
    public V center;
    public int key;
    public static readonly string[] Codes={"B1","G2","P3"};
    public static readonly string[] Names={"蓝港机房","金岭保管室","紫杉档案室"};
    public string Code=>Codes[key];
    public string Name=>Names[key];
    public V Door=>center-V.Z*2.91f;
    public V Approach=>Door-V.Z*1.86f;
    public const float Height=2.736f;
    public float travel,denial;
    public bool opening {get;private set;}
    public bool open {
        get=>travel>=1;
        set{travel=value?1:0;opening=false;denial=0;}
    }
    public void Unlock(){if(!open&&!opening){opening=true;denial=0;}}
    public void Animate(float dt){
        if(denial>0)denial=Math.Max(0,denial-dt);
        if(!opening)return;
        travel=Math.Min(1,travel+dt/.58f);
        if(open)opening=false;
    }
    public float Bottom=>Height*(travel*travel*(3-2*travel));
    public Solid gate=>new Solid(Door+V.Y*((Height+Bottom)*.5f),new V(2.18f,Height-Bottom,.227f));
    public string Label=>Profile.CardNames[key];
}
partial class Port {
    public readonly List<AccessRoom> suites=new List<AccessRoom>();
    void SecureWing(int seed){
        suites.Clear();
        var random=new Random(seed^0x57751);
        for(int row=0;row<4;row++){
            int a=random.Next(5),b=(a+1+random.Next(4))%5;
            foreach(int col in new[]{a,b}){
                var site=camps[8+row*5+col];
                var room=new AccessRoom{center=site.at+new V(-11.29f,0,14.93f),key=(suites.Count+seed%3)%3};
                suites.Add(room);
                float x=room.center.x,z=room.center.z;
                int trim=Profile.CardColors[room.key];
                SuiteInterior(room,trim);
                Checkpoint(room,trim);
                Wall(x,1.88f,z+2.91f,5.8f,3.76f,.215f,Concrete);
                Wall(x,3.78f,z,6.24f,.24f,6.4f,Steel,2);
                for(int s=-1;s<=1;s+=2){
                    Wall(x+s*2.81f,1.88f,z,.212f,3.76f,5.85f,Concrete);
                    Wall(x+s*1.99f,1.88f,z-2.91f,1.83f,3.76f,.218f,Concrete);

                    map.Box(x+s*1.47f,3.56f,z,.105f,.08f,3.14f,0xfff1ca,4);
                }
                Wall(x,3.25f,z-2.91f,2.23f,1.042f,.225f,Steel,2);

                for(int k=-1;k<=1;k+=2){
                    V p=room.center+new V(1.53f*k,.02f,1.37f);
                    Barrier(p.x,p.y+.39f,p.z,1.27f,.78f,.9f);
                    map.Box(p.x,.027f,p.z,1.65f,.04f,1.224f,trim,2);
                }
            }
        }
    }
    // Shallow wall equipment stays behind the perimeter of the walkable floor.
    void SuiteInterior(AccessRoom room,int trim){
        float x=room.center.x,z=room.center.z;
        const int rail=0x263434,casework=0x526064,paper=0xd7cfab;
        void Panel(float a,float b,float depth,float w,float h,float d,int c,int mat=2){
            map.Box(x+a,b,z+2.80f-depth,w,h,d,c,mat);
        }
        Panel(0,1.78f,.012f,5.36f,3.52f,.059f,rail);
        Panel(0,3.21f,.101f,5.29f,.115f,.097f,trim);
        for(int i=-2;i<=2;i++){
            float u=i*1.032f;
            Panel(u,1.64f,.057f,.982f,2.88f,.076f,casework);
            Panel(u,.462f,.108f,.88f,.391f,.045f,rail);
            for(int k=0;k<3;k++)Panel(u,.359f+.098f*k,.139f,.751f,.038f,.026f,casework);
            Panel(u,1.762f,.106f,.852f,1.954f,.04f,0x19262a);
            Panel(u,2.897f,.11f,.556f,.126f,.038f,i==0?trim:paper);
            if(i==0){
                Panel(0,1.809f,.145f,.78f,.858f,.045f,0x193b42,4);
                for(int j=0;j<6;j++)Panel(-.22f+j*.087f,1.86f,.178f,.047f,.13f+((j+room.key*2)%5)*.082f,.021f,j==5?paper:trim,4);
                Panel(0,1.523f,.18f,.65f,.025f,.027f,trim,4);
                Panel(0,1.138f,.149f,.68f,.15f,.073f,casework);
            }else if(room.key==0){
                for(int j=0;j<7;j++){
                    Panel(u, .975f+j*.241f,.134f,.798f,.181f,.065f,0x39494b);
                    Panel(u-.311f,.975f+j*.241f,.176f,.048f,.047f,.032f,j%3==0?0xf9ac41:trim,4);
                    Panel(u+.147f,.975f+j*.241f,.176f,.402f,.051f,.02f,rail);
                }
            }else if(room.key==1){
                for(int j=0;j<4;j++){
                    float b=1.038f+j*.456f;
                    Panel(u,b,.139f,.795f,.412f,.067f,0x867660);
                    Panel(u,b+.062f,.18f,.294f,.111f,.026f,paper);
                    Panel(u,b-.074f,.187f,.354f,.055f,.061f,rail);
                }
            }else{
                for(int j=0;j<3;j++){
                    float b=.857f+j*.612f;
                    Panel(u,b,.147f,.876f,.047f,.094f,casework);
                    for(int k=-2;k<=2;k++){
                        int n=(j+k+i+5)%4;
                        Panel(u+k*.154f,b+.283f,.133f,.136f,.47f-n*.027f,.091f,n==1?0x804943:n==2?0x66647a:0x937e63);
                        Panel(u+k*.154f,b+.202f,.185f,.096f,.118f,.022f,paper);
                    }
                }
            }
        }
        for(int sign=-1;sign<=1;sign+=2){
            float a=x+sign*2.665f;
            map.Box(a,1.155f,z,.09f,.169f,5.43f,trim,2);
            map.Box(a,.233f,z,.088f,.379f,5.44f,rail,2);
            map.Box(a,3.293f,z,.193f,.263f,5.47f,casework,2);
            for(int j=-2;j<=2;j++){
                map.Box(a,1.69f,z+j*1.105f,.143f,3.337f,.072f,rail,2);
                map.Box(x+sign*.55f,.009f,z+j*.904f,.056f,.011f,.637f,paper,2);
            }
            map.Box(x+sign*1.47f,3.622f,z,.319f,.092f,3.42f,rail,2);
        }
        for(int j=-2;j<=2;j++)map.Box(x,3.51f,z+j*1.19f,5.28f,.11f,.092f,rail,2);
    }
    public void RenderDoors(Mesh m,V eye){
        foreach(var room in suites){
            V p=room.Door;int trim=Profile.CardColors[room.key];
            int state=room.open?3:room.opening?2:room.denial>0?1:0;
            int light=state==3?0x51fac4:state==2?0xffdc75:state==1?0xff6249:trim;
            bool close=Round.Range(eye,p)<48;
            if(close){
                DoorPlate(m,p+new V(-1.685f,1.66f,-.366f),V.Z*-1,.756f,state+3);
                m.Box(p.x-1.685f,1.475f,p.z-.37f,.542f,.044f,.038f,light,4);
                for(int s=-1;s<=1;s+=2)m.Box(p.x+s*1.949f,3.229f,p.z-.327f,.073f,.614f,.061f,light,4);
            }
            if(room.open)continue;
            // Cut the rising shutter at the lintel. Render, queries and movement share Bottom.
            float lower=room.Bottom,roof=AccessRoom.Height;
            void Strip(float u,float h,float d,float w,float height,float thick,int color,int material=2){
                float lo=lower+h-height*.5f,hi=Math.Min(roof,lo+height);
                if(hi-lo>.001f)m.Box(p.x+u,(lo+hi)*.5f,p.z-d,w,hi-lo,thick,color,material);
            }
            Strip(0,roof*.5f,0,2.18f,roof,.227f,0x2a383e);
            if(!close)continue;
            for(int j=0;j<10;j++){
                float y=.246f+j*.259f;
                Strip(0,y,.127f,2.026f,.225f,.045f,j%3==2?0x617173:0x4d5e65);
                Strip(0,y+.096f,.151f,1.94f,.023f,.018f,0x7b8d8e);
                for(int s=-1;s<=1;s+=2)Strip(s*.868f,y,.161f,.084f,.225f,.021f,trim);
            }
            Strip(0,.063f,.121f,2.04f,.126f,.113f,0x161e23);
            Strip(0,.094f,.184f,1.944f,.031f,.022f,light,4);
            Strip(0,1.507f,.172f,.716f,.798f,.066f,ink);
            Strip(0,1.444f,.219f,.442f,.274f,.044f,light,4);
            for(int s=-1;s<=1;s+=2)
                if(s>0||!room.opening)Strip(.138f*s,1.666f,.217f,.048f,.217f,.041f,light,4);
            Strip(room.opening?.267f:0,1.782f,.217f,.318f,.047f,.041f,light,4);
            Strip(0,1.435f,.251f,.046f,.136f,.023f,ink);
        }
    }
}
partial class Round {
    public AccessRoom pinnedRoom;
    public AccessRoom DoorNearby(){
        if(mode!=0||ride!=null||Math.Abs(feet)>.65f)return null;
        foreach(var room in port.suites)if(!room.open&&pos.z<room.Door.z&&Range(pos,room.Door)<2.75f)return room;
        return null;
    }
    bool Swipe(){
        var room=DoorNearby();if(room==null)return false;
        if(room.opening)return true;
        if(!user.HasCard(room.key)){
            room.denial=1.67f;
            Say("需要"+room.Label+"    /    军需处或野外搜索");Sound(2);return true;
        }
        if(!user.SpendKey(room.key,KeyCost)){
            room.denial=1.67f;
            Say(user.uses[room.key]<KeyCost?"耐久不足，机密需 2 点，剩余 1 点可在普通使用":"存档失败，未扣除耐久");Sound(2);return true;
        }
        room.Unlock();Say(room.Code+"   验证通过    −"+KeyCost+"    剩余 "+user.uses[room.key]+"/20");Sound(5);return true;
    }
    void Scatter(){
        var dice=new Random(seed^0x27d41);
        // Open-air sites on the apron stay out of overhead cover and other cases.
        for(int i=8;i<port.camps.Count;i++)for(int sign=-1;sign<=1;sign+=2){
            for(int attempt=0;attempt<24;attempt++){
                V p=port.camps[i].at+new V(dice.Next(-75,76)*.1f,.026f,sign*dice.Next(106,171)*.1f);
                if(!port.CanStand(p.x,p.z,0,1.79f)||port.Ceiling(p.x,p.z,0)<20||loot.Exists(f=>Range(p,f.at)<2.2f))continue;
                int n=dice.Next(1000);
                int id=n<10?36+dice.Next(3):n<58?49+dice.Next(8):Pool(dice.Next(3),n<653?0:n<915?1:n<987?2:3,dice);
                if(id>=52&&id<=55&&n<28)id=Cargo.Product(id-52,n<14?3:2);
                var piece=NewItem(p,8,id);
                var item=NewItem(p,8,id);item.contents=new List<Find>{piece};
                loot.Add(item);break;
            }
        }
        for(int j=0;j<port.suites.Count;j++){
            var room=port.suites[j];
            for(int k=-1;k<=1;k+=2){
                V p=room.center+new V(1.53f*k,.02f,1.37f);
                var box=NewItem(p,6,33+dice.Next(3));box.door=j;
                box.contents=new List<Find>{NewItem(p,6,box.item)};
                int n=classified?5:dice.Next(3,6);
                while(box.contents.Count<n){
                    int id=dice.Next(100)<33?39+dice.Next(17):Pool(6,dice.Next(100)<(classified?24:54)?2:3,dice);
                    if(!box.contents.Exists(it=>it.item==id))box.contents.Add(NewItem(p,6,id));
                }
                loot.Add(box);
            }
        }
    }
    public static Find NewItem(V p,int type,int id)=>new Find(p,type,id,Grade(id),Profile.Price[id]);
}
}
