using System;
using System.Collections.Generic;

namespace Forge {
sealed class Camp {
    public V at;
    public string name;
    public int kind;
    public readonly List<V> sites=new List<V>();
}
sealed partial class Lineway {
    public V a,b;
    public float length;
    public V Cable(float t)=>a+(b-a)*t+V.Y*(18f-12*t*(1-t));
    public V Foot(float t)=>Cable(t)-V.Y*2.17f;
}
partial class Port {
    public readonly List<Camp> camps=new List<Camp>();
    public readonly List<Lineway> routes=new List<Lineway>();
    public int generation;
    int baseMesh,baseSolids,baseRooms;
    public static readonly string[] CampTypes={"山地诊所","中转货场","通信站","能源中心","育种温室","勘探队营地"};
    static readonly int[] Paints={0xba5443,0xd77e3a,0x378b96,0xddaa46,0x65945a,0x7f8b9a};
    public Camp ClosestCamp(V p){
        Camp best=null;float d=9999;
        foreach(var c in camps){float k=Round.Range(c.at,p);if(k<d){d=k;best=c;}}
        return best;
    }
    void Route(float x,float z,float bx,float bz){
        var r=new Lineway{a=new V(x,z>154?Deck:0,z),b=new V(bx,bz>154?Deck:0,bz)};
        r.length=(r.a-r.b).Length;r.number=routes.Count+1;routes.Add(r);
        for(int j=0;j<48;j++){
            V p=r.Cable(j/48f),q=r.Cable((j+1)/48f);
            Tube(p,q,.039f,ink,8);
            map.Line(p+V.Y*.385f,q+V.Y*.385f,.016f,Stripe);
            if(j%4==2)map.Box(p.x,p.y+.386f,p.z,.064f,.084f,.089f,Painted,2);
        }
        V right=V.Cross(V.Y,r.b-r.a).Unit;
        foreach(V p in new[]{r.a,r.b}){
            float u=p.x,h=p.y,v=p.z;
            map.Disc(p+V.Y*.084f,V.Y,2.38f,0xffc066,4,40,2.24f);
            for(int k=-1;k<=1;k+=2){
                V mast=p+right*(2.75f*k);
                float ix=mast.x,iz=mast.z;
                Wall(ix,h+9.43f,iz,.46f,18.86f,.52f,Steel,2);
                Wall(ix,h+.78f,iz,.91f,1.56f,1.06f,Concrete);
                for(int j=0;j<6;j++){
                    map.Box(ix,h+j*2.78f+2,iz,.54f,.42f,.55f,Painted,2);
                    V tip=mast+right*(k*.79f)+V.Y*(2.9f+j*2.78f);
                    map.Line(mast+V.Y*(1.51f+j*2.78f),tip,.077f,gray);
                    map.Line(tip,mast+V.Y*(4.29f+j*2.78f),.077f,gray);
                }
                map.Box(ix,h+18.96f,iz,.29f,.46f,.29f,0xff5638,4);
                V face=V.Cross(right,V.Y),panel=mast+V.Y*3.7f;
                map.Block(panel,right*1.52f,V.Y*.482f,face*.363f,ink,2);
                if(k==1)StationPanel(panel,right,face,r,(p-r.b).Length<.1f);
                else foreach(int s in new[]{-1,1})Sign(22,panel+face*(s*.375f),face*s,2.96f,.925f);
            }
            WindStation(p,right);
            map.Line(p-right*3.36f+V.Y*18.7f,p+right*3.36f+V.Y*18.7f,.35f,Painted);
            map.Line(p-right*2.23f+V.Y*18.29f,p+right*2.23f+V.Y*18.29f,.07f,0xffcd78,4);
            V along=V.Cross(right,V.Y);
            map.Disc(p+V.Y*.062f,V.Y,2.25f,Steel,2,40);
            map.Disc(p+V.Y*.064f,V.Y,1.85f,ink,2,40,1.49f);
            map.Disc(p+V.Y*.066f,V.Y,1.17f,gray,2,40,1.129f);
            for(int i=0;i<16;i++){
                float a=i*.392699f;
                V dir=along*(float)Math.Cos(a)+right*(float)Math.Sin(a);
                V cross=V.Cross(V.Y,dir);
                map.Face(p+dir*1.68f+V.Y*.069f,dir*.127f,cross*.039f,V.Y,(i%4)==0?Stripe:gray,2);
            }
            float sign=(p-r.a).Length<.1f?1:-1;
            for(int i=-1;i<=1;i++){
                V apex=p+along*((i*.438f+.21f)*sign)+V.Y*.073f;
                for(int k=-1;k<=1;k+=2){
                    V line=along*(.278f*sign)+right*(k*.409f);
                    map.Face(apex-line*.5f,line*.5f,V.Cross(line,V.Y).Unit*.071f,V.Y,0xf1ae43,4);
                }
            }
            for(int k=-1;k<=1;k+=2){
                V c=p+right*(k*2.67f);
                for(int i=-1;i<=1;i+=2){
                    V normal=along*i;
                    V panel=c+V.Y*1.62f+normal*.331f;
                    map.Block(panel,right*.281f,V.Y*.379f,normal*.121f,Steel,2);
                    map.Block(panel+normal*.124f,right*.217f,V.Y*.292f,normal*.025f,ink,2);
                    for(int j=-1;j<=1;j++)map.Block(panel+normal*.155f+V.Y*(j*.139f),right*(.157f-.035f*j),V.Y*.027f,normal*.014f,j==1?0xffb547:0x56dfcf,4);
                }
            }
        }
    }
    void Outskirts(){
        // Land continues across the old perimeter. Preserve the canal cut and deck height.

        Wall(0,1.23f,-484,676,2.46f,.45f,Concrete);
        for(int s=-1;s<=1;s+=2){
            map.Box(s*231,-.51f,2,242,1.02f,40,0x83805e,12);
            map.Box(s*230.5f,-.5f,88,243,1,132,0x787855,12);
            Wall(s*338,6,-146,.42f,12,676,0x8b8778);
            RetainingWall(s);
            Wall(s*338,Deck+1.22f,173,.46f,2.44f,38,Steel,2);
            Rail(s*230,Deck,154.07f,244,true);
            // Service road edges follow the camp entrances after SurveyRoads.
            Road(s*272,178,129,6,true,Deck);
            for(int i=0;i<8;i++){
                int x=(128+i*29)*s;
                map.Box(x,4.99f,153.21f,2.47f,9.98f,1.6f,0x8c8979);
                Barrier(x,5,153.21f,2.47f,10,1.6f);
                map.Box(x,9.5f,152.36f,2.6f,.56f,.27f,Painted,2);
                if(i%3==1)ContainerYard(x,Deck,186,teal);
            }
        }
        Road(0,-33,8,55,false);
        // Interchange stations use separate pads to leave space for dismounting.
        for(int s=-1;s<=1;s+=2){
            Route(310*s,-478,204*s,-239);
            Route(179*s,-216,76*s,-119);
            Route(51*s,-95,78*s,14);
            Route(234*s,-93,229*s,164);
            Route(307*s,-336,308*s,-97);
        }
        Route(-178,-359,178,-359);
        Route(-181,-238,181,-238);
        Route(-79,161,79,161);
        baseMesh=map.count;baseSolids=walls.Count;baseRooms=rooms.Count;
    }
    void ContainerYard(float x,float y,float z,int color){
        Wall(x,y+1.48f,z,6.36f,2.96f,2.91f,color,2);
        foreach(int s in new[]{-1,1}){
            for(int i=-7;i<=7;i++)map.Box(x+i*.414f,y+1.47f,z+s*1.47f,.101f,2.84f,.07f,ink,2);
            map.Box(x+s*3.2f,y+1.46f,z,.13f,2.91f,2.98f,Steel,2);
            for(int k=-1;k<=1;k+=2)map.Box(x+s*3.28f,y+1.51f,z+k*.77f,.043f,2.75f,.074f,gray,2);
        }
    }
    void Lodge(float x,float z,int kind,int paint){
        rooms.Add(new V(x,0,z));
        int wall=kind==5?0x908368:0x959487;
        int floorStart=map.count;
        map.Box(x,.012f,z,18.42f,.024f,14.48f,kind==0?0x98aba8:kind==4?0x808e7a:0x898579,47);
        for(int i=floorStart;i<map.count;i++){
            map.v[i].u=map.v[i].p.x-x;
            map.v[i].v=map.v[i].p.z-z;
        }
        for(int s=-1;s<=1;s+=2){
            float f=z+s*7;
            for(int q=-1;q<=1;q+=2){
                Bay(x,z,s,q,kind,paint);
                HallPorch(x,z,q,s,kind,paint);
                map.Box(x+q*3.47f,.028f,z+s*4.18f,.082f,.006f,4.65f,kind==0?teal:Stripe,2);
                map.Box(x+q*3.61f,4.14f,z+s*3.49f,.169f,.24f,6.97f,Steel,2);
                if(kind==1){
                    map.Box(x+q*1.97f,.024f,z+s*12.27f,.132f,.013f,9.8f,Stripe,2);
                    for(int j=0;j<6;j++)
                        map.Box(x+q*(2.71f+j*.42f),.024f,z+s*9.75f,.265f,.021f,1.15f,0xccbd8d,2);
                }
            }
            map.Box(x,3.86f,f-s*.176f,3.03f,.868f,.123f,ink,2);
            Sign(16+kind,new V(x,3.86f,f-s*.251f),V.Z*-s,2.56f,.796f);
            map.Box(x,4.121f,z+s*4.77f,17.81f,.226f,.127f,Steel,2);
            map.Box(x,4.009f,z+s*4.77f,2.93f,.139f,.399f,Steel,2);
            map.Box(x,3.928f,z+s*4.77f,2.762f,.077f,.363f,0x8ce5dc,4);
            for(int j=-1;j<=1;j+=2){
                float post=x+j*2.19f;
                map.Box(post,1.712f,f+s*.176f,.293f,3.421f,.32f,Steel,2);
                for(int k=0;k<4;k++)map.Box(post,.28f+k*.29f,f+s*.187f,.3f,.128f,.327f,paint,2);
            }
            Wall(x,3.81f,f,4.1f,1.02f,.29f,Steel,2);
            Wall(x+9*s,3.81f,z,.31f,1.02f,3.23f,Steel,2);
            map.Box(x,4.34f,f+s*.864f,5.93f,1.8f,.21f,ink,2);
            foreach(int a in new[]{-1,1})map.Box(x+a*1.93f,4.18f,f+s*.424f,.141f,.21f,.91f,Steel,2);
            Sign(16+kind,new V(x,4.34f,f+s*.983f),V.Z*s,5.64f,1.75f);
            map.Box(x,3.41f,f+s*.61f,5.28f,.119f,1.57f,paint,2);
            map.Box(x,3.321f,f+s*.81f,3.34f,.05f,.15f,0xffde8b,4);
            map.Box(x+s*8.92f,4.39f,z,.28f,.28f,14.42f,paint,2);
            if(kind==1||kind==5){
                V a=new V(x+9.58f*s,4.49f,z),b=new V(x,7.6f,z);
                map.Face((a+b)*.5f,(a-b)*.5f,V.Z*7.46f,new V(.324f*s,1,0).Unit,kind==5?0x88804b:paint,kind==5?8:2);
                for(int i=-7;i<=7;i+=2)map.Line(a+V.Z*i,b+V.Z*i,.082f,Steel);
                map.Tri(new V(x-9,4.46f,f),new V(x+9,4.46f,f),b+V.Z*7*s,V.Z*s,wall);
            }
        }
        Wall(x,4.38f,z,19,.22f,14.83f,kind==4?0x659888:Steel,kind==4?3:2);
        CampCanopy(x,z,kind,paint);
        if(kind==2){
            for(int s=-1;s<=1;s+=2){
                map.Line(new V(x+2*s,4,z),new V(x+.25f*s,23,z),.16f,paint);
                for(int j=0;j<9;j++)map.Line(new V(x+s*(2-.19f*j),4+j*2,z),new V(x-s*(1.8f-.19f*j),6+j*2,z),.077f,Steel);
                map.Box(x+s,19,z,.49f,3,.54f,sand,2);
            }
            map.Box(x,23,z,.41f,.64f,.41f,0xfe5741,4);
        }
    }
    void Compound(float x,float z,int kind,int side,Random rng){
        var c=new Camp{at=new V(x,0,z),kind=kind,name=CampTypes[kind]};
        camps.Add(c);int paint=Paints[kind];
        map.Box(x,-.09f,z,53,.196f,43,0x837e65,0);
        Lodge(x,z,kind,paint);
        float west=x-side*18;
        // The former sealed equipment yard now contains a walkable wing.

        foreach(int s in new[]{-1,1}){
            if(kind==5||kind==2)ContainerYard(west,0,z+11*s,paint);
            for(int j=-1;j<=1;j++){
                float dx=x+19*s+rng.Next(-3,4),dz=z+17*j+rng.Next(-2,3);
                if(s==side&&j==-1){dz=z-20.72f;dx=x+s*11.84f;}
                if(s==side&&j==1){dx=x+s*22.93f;dz=z+18.99f;}
                if(j!=0)Pine(dx,dz,8+rng.Next(9),rng,true);
                if(j!=0)Barrier(dx,3,dz,.45f,6,.45f);
            }
            // Leave the forecourt crossing clear on mirrored plots. Physical
            // cover and its coloured coping must terminate at the same jamb.
            float end=s==side?16.19f:20f;
            float wallX=x+(end+4)*.5f*s;
            Wall(wallX,1.04f,z+18*s,end-4,2.08f,.34f,Concrete);
            map.Box(wallX,1.99f,z+18*s,end-3.87f,.22f,.39f,paint,2);
            for(int section=0;section<4;section++){
                float px=x+(4+section*(end-4)/3)*s;
                map.Box(px,.957f,z+18*s,.277f,1.923f,.466f,0x586664,2);
                map.Box(px,2.086f,z+18*s,.39f,.204f,.541f,Steel,2);
                if(section==3){
                    map.Box(px,2.236f,z+18*s,.328f,.14f,.396f,0xffcb7a,4);
                    map.Box(px,2.362f,z+18*s,.388f,.11f,.545f,Steel,2);
                }
            }
        }
        Annex(west-side*2,z,side,kind,paint);
        c.sites.Add(new V(x+rng.Next(-2,3),.026f,z+rng.Next(-2,3)));
        c.sites.Add(new V(west-side*2,.021f,z+rng.Next(-2,3)));
        c.sites.Add(new V(x+rng.Next(-6,7),.021f,z+(rng.Next(2)*2-1)*13));
    }
    public void Arrange(int seed){
        // Restore the immutable basin and append a fresh set of districts.
        if(generation==seed && field!=null){foreach(var room in suites)room.open=false;return;}
        generation=seed;
        map.count=baseMesh;walls.RemoveRange(baseSolids,walls.Count-baseSolids);
        rooms.RemoveRange(baseRooms,rooms.Count-baseRooms);
        camps.Clear();cells.Clear();annexes.Clear();
        var rnd=new Random(seed);
        for(int i=0;i<rooms.Count;i++){
            V p=rooms[i];
            var c=new Camp{at=p,kind=i%6,name=District(p)};
            c.sites.Add(p+new V(rnd.Next(-2,3),.026f,rnd.Next(-1,2)));
            c.sites.Add(p+new V((rnd.Next(2)*2-1)*4.3f,.026f,0));
            camps.Add(c);
        }
        var kinds=new List<int>();
        for(int i=0;i<28;i++)kinds.Add(i%6);
        void Add(int x,int z,int radius){
            int slot=rnd.Next(kinds.Count);
            Compound(x+rnd.Next(-radius,radius+1),z+rnd.Next(-radius/2,radius/2+1),kinds[slot],rnd.Next(2)*2-1,rnd);
            kinds.RemoveAt(slot);
        }
        for(int j=0;j<4;j++)for(int i=-2;i<=2;i++)Add(i*128,-408+j*120,13);
        foreach(int s in new[]{-1,1})foreach(int j in new[]{32,105})foreach(int i in new[]{182,284})Add(i*s,j,8);
        SecureWing(seed);
        SurveyRoads();
        RollingLand(rnd);
        signedCorners=driveMouths=0;
        BuildHighways();NorthRoads();LayRoads();DressRoads();
        PlaceParcels(seed);BuildDistricts();
        foreach(var c in camps)foreach(V p in c.sites)Barrier(p.x,p.y+.386f,p.z,1.27f,.78f,.9f);
        // Put small interior details together so the colour pass can skip distant rooms.
        map.interiorStart=map.count;
        for(int i=8;i<camps.Count;i++){
            var site=camps[i];
            V annex=annexes[i-8];
            ServiceRoom(annex,Math.Sign(site.at.x-annex.x),site.kind,Paints[site.kind]);
            int layout=HallSide(site.at,seed);
            for(int s=-1;s<=1;s+=2)for(int q=-1;q<=1;q+=2){
                HallWindow(site.at,q,s,site.kind,Paints[site.kind]);
                if(q*s==layout)HallDesk(site.at,q,s,site.kind,Paints[site.kind]);
                else CampFixtures(site.at.x+q*6.2f,site.at.z+s*4.81f,q,s,site.kind,Paints[site.kind]);
            }
        }
        windowBays.Clear();
        foreach(var wing in blocks)FurnishWing(wing,seed);
        Index();BakeField();BakeLevels();
    }
}
}
