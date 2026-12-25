using System;
namespace Forge {
sealed partial class Pavilion {
    public float Passage(int level)=>-3.32f+((index+level)%3)*.34f;
    public float Bypass=>Upper?-5.34f:-3.38f;
    // Per-department route and equipment by floor, independent of the item roll.
    static readonly int[] fittings={0,2,5,0, 1,2,1,5, 1,3,2,2, 5,2,3,3, 5,2,4,4, 1,2,5,5};
    public int Fitting(int level)=>fittings[theme*4+level];
}
partial class Port {
    void Walkway(Pavilion b,int level,float x,int finish){
        float y=level*Pavilion.Rise,entry=b.Passage(level);
        const int rim=0x203034,silver=0x83938e;
        int tint=b.paint;
        V At(float a,float h,float z)=>b.P(a,y+h,z);
        void Box(float a,float h,float z,float w,float high,float length,int color,int material=2,bool solid=false){
            V pos=At(a,h,z);
            if(solid)Wall(pos.x,pos.y,pos.z,w,high,length,color,material);
            else map.Box(pos.x,pos.y,pos.z,w,high,length,color,material);
        }
        void Section(float left,float right){
            float z=(left+right)*.5f,len=right-left;
            Box(x,1.532f,z,.186f,3.064f,len,finish,1,true);
            Partition(b,level);
            Box(x,1.058f,z,.215f,.21f,len,tint);
            Partition(b,level,true);
            Box(x,.112f,z,.222f,.192f,len,rim);
        }
        Section(b.Upper?-4.5f:-5.32f,entry-.916f);
        Section(entry+.916f,1.92f);
        Box(x,2.753f,entry,.192f,.642f,1.84f,tint,2,true);
        Box(x+.052f,2.426f,entry,.241f,.122f,1.94f,rim);
        Box(x+.122f,2.387f,entry,.085f,.047f,1.563f,0x9ae4bd,4);
        for(int s=-1;s<=1;s+=2){
            Box(x,1.206f,entry+s*.916f,.26f,2.412f,.123f,rim);
            for(int j=0;j<3;j++)Box(x,.178f+j*.245f,entry+s*.916f,.269f,.111f,.127f,silver);
        }
        // This short route joins two corridor openings. The trim stays clear of the player capsule.
        InteriorFace(At(x,.041f,entry),V.Z*.838f,V.X*.173f,V.Y,0x818c8b,82);
        float route=b.Bypass,mid=(entry+3.24f)*.5f,span=3.24f-entry;
        Box(route,3.014f,mid,.385f,.179f,span+.89f,rim);
        for(int j=0;j<3;j++)Box(route,2.911f,mid+1.846f*(j-1),.248f,.035f,1.416f,0xd8eedf,4);
        for(int side=-1;side<=1;side+=2){
            float z=side<0?entry:3.24f;
            Box((x+route)*.5f,.031f,z,x-route,.016f,.092f,tint);
            Box(route+side*.093f,.034f,mid,.102f,.017f,span+.09f,tint);
        }
        for(int s=-1;s<=1;s+=2){
            float landing=b.LandingLight(level,s);
            Box(b.Stair,3.023f,landing,1.69f,.141f,.341f,rim);
            Box(b.Stair,2.946f,landing,1.47f,.055f,.21f,0xfad394,4);
            for(int tip=-1;tip<=1;tip+=2)Box(b.Stair+tip*.307f,2.914f,landing,.038f,.05f,.241f,silver);
        }
        // Deep service bays in the dam's overhanging floors take a second equipment island.
        if(b.Upper){
            Fixture(b,y,-8.49f,-.69f,b.Fitting(level),1);
            Box(-8.48f,3.011f,-.68f,1.95f,.103f,.22f,0xddebe8,4);
            Box(-8.5f,.022f,-.685f,2.126f,.012f,2.73f,tint);
        }
        if(level>0)for(int side=-1;side<=1;side+=2){
            float z=(b.D-.19f)*side;
            Box(0,1.69f,z,2.855f,1.011f,.093f,rim);
            Sign(b.Upper?b.index+1:16+b.kind,At(0,1.69f,z-side*.055f),V.Z*-side,2.72f,.85f);
        }
        // Hanging fascia points down the centre aisle. Keep the entire doorway clear above 2.4 m.
        float hanging=b.Upper?0:1.16f;
        Box(.027f,2.777f,hanging,2.163f,.708f,.106f,rim);
        for(int side=-1;side<=1;side+=2){
            LevelName(b,level,At(.027f,2.777f,hanging+side*.062f),V.Z*side,2.079f);
            Box(side*.877f,3.144f,hanging,.051f,.216f,.063f,silver);
        }
    }
}
}
