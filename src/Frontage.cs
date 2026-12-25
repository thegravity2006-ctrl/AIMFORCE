using System;
namespace Forge {
partial class Port {
    public int frontCount,aprons,streetVertices;
    // Use each block's own axes. U is the offset out of the closed stair wall,
    // T follows the long wall. Keep the side passage and the end windows clear.
    void StreetFront(Pavilion b){
        int start=map.count;
        int kind=b.theme,tone=b.paint;
        float w=b.W,d=b.D,first=b.First*Pavilion.Rise,h=b.Top;
        const int dark=0x273437,steel=0x576364,cream=0xd3d7ca,pale=0xb2bcb9,brass=0xd29c52;
        V S(float u,float y,float t)=>b.P(w+u,y,t);
        void Box(float u,float y,float t,float a,float height,float length,int colour,int mat=2){
            var p=S(u,y,t);
            map.Box(p.x,p.y,p.z,a,height,length,colour,mat);
            if(y-height*.5f>=first+2.38f && u+a*.5f>.62f && a>.29f && length>.4f)
                Barrier(p.x,p.y,p.z,a,height,length);
        }
        void Beam(float u,float y,float t,float v,float z,float end,float thick,int c){
            map.Line(S(u,y,t),S(v,z,end),thick,c);
        }
        // Fixed fittings close to the facade. Never bridge the ground-level door.
        int variant=(b.index*31+(generation&7))%3;
        int cladding=kind==0?0xe0e3da:kind==1?0xaa754c:kind==2?0x718898:kind==3?0x9a9589:kind==4?0x91a28b:0x926c49;
        for(int sign=-1;sign<=1;sign+=2){
            float corner=(d-.39f)*sign;
            Box(.23f,(first+h)*.5f,corner,.21f,h-first,.56f,dark);
            Box(.381f,(first+h)*.5f,corner,.11f,h-first,.248f,kind==5?brass:pale);
            for(int j=b.First;j<b.floors;j++)
                Box(.39f,j*Pavilion.Rise+1.13f,corner,.14f,.145f,.39f,steel);
            if(!b.Upper){
                Box(.36f,.263f,corner,.18f,.52f,.38f,dark);
                Box(.361f,.419f,corner,.19f,.116f,.398f,brass);
            }
        }
        for(int j=b.First;j<b.floors;j++){
            float y=Pavilion.Rise*j;
            float mid=j==0?3.24f:0;
            float outer=d-.75f;
            for(int q=-1;q<=1;q+=2){
                float a=mid+1.64f*q,t=(a+outer*q)*.5f,len=Math.Abs(outer*q-a);
                Box(.188f,y+.573f,t,.081f,1.016f,len,cladding,kind==5?55:52);
                Box(.234f,y+.151f,t,.121f,.217f,len,dark);
                Box(.257f,y+1.102f,t,.233f,.117f,len+.07f,kind==0?cream:steel);
                Box(.205f,y+2.772f,t,.112f,.477f,len,cladding,52);
                if(kind==0||kind==2||kind==5){
                    float width=len/3;
                    for(int k=-1;k<=1;k++)
                        Box(.246f,y+.619f,t+width*k,.059f,.84f,.036f,steel);
                }
            }
            if(j==0){
                Box(.252f,2.78f,mid,.314f,.446f,3.43f,dark);
                Box(.421f,2.779f,mid,.061f,.276f,2.73f,0xc8eee1,4);
                for(int q=-1;q<=1;q+=2){
                    Box(.271f,1.263f,mid+1.575f*q,.199f,2.52f,.193f,tone);
                    Box(.365f,1.223f,mid+1.583f*q,.029f,.716f,.115f,cream);
                }
                continue;
            }
            // Separate side elevations. All brackets and ducts sit on the
            // existing closed side wall, above the ground floor.
            if(kind==0){
                // Recessed clinic return-air unit and two independently angled sun fins.
                float t=(j%2==0?1:-1)*(d-2.11f);
                Box(.451f,y+1.51f,t,.52f,2.926f,2.34f,cream,52);
                Box(.756f,y+1.732f,t,.107f,1.59f,1.927f,dark);
                for(int i=-3;i<=3;i++)Box(.85f,y+1.73f+.198f*i,t,.152f,.09f,1.826f,pale);
                Box(.736f,y+.494f,t,.087f,.366f,2.427f,tone);
                for(int i=0;i<2;i++)
                    Box(.812f,y+2.345f+i*.232f,-t*.662f,.582f,.094f,d*.624f,cream);
                Box(.296f,y+.621f,-t*.603f,.086f,.344f,d*.561f,tone);
            }else if(kind==1){
                // Orange crane service galleries with open safety rails and truss hangers.
                float len=d*1.45f;
                Box(.789f,y+.204f,0,1.34f,.184f,len,dark);
                Box(1.476f,y+.204f,0,.131f,.323f,len+.09f,tone);
                for(int i=-3;i<=3;i++){
                    float z=i*len/6;
                    Box(1.419f,y+.813f,z,.079f,1.12f,.082f,brass);
                    if((i&1)!=0)Beam(.216f,y-.477f,z,1.396f,y+.12f,z,.078f,steel);
                }
                for(int i=0;i<2;i++)Box(1.425f,y+.824f+.531f*i,0,.091f,.078f,len+.086f,brass);
                for(int q=-1;q<=1;q+=2){
                    float z=q*(d-.889f);
                    Box(.56f,y+1.647f,z,.664f,3.299f,.699f,tone,52);
                    Box(.887f,y+1.647f,z,.086f,2.985f,.374f,steel);
                }
            }else if(kind==2){
                // Blue photovoltaic blades, framed apart from the wall.
                for(int i=-2;i<=2;i++){
                    float z=i*d*.36f,angle=.764f+.078f*variant;
                    V slope=V.Y*angle-V.X*(b.sign*.482f),normal=V.X*(b.sign*angle)+V.Y*.482f;
                    V p=S(.849f,y+1.96f,z);
                    map.Block(p,slope,normal*.062f,V.Z*(d*.172f),dark,2);
                    map.Face(p+normal*.066f,slope*.926f,V.Z*(d*.163f),normal.Unit,0x284a67,53);
                    for(int step=-1;step<=1;step++){
                        V anchor=p+slope*(step*.66f);
                        Barrier(anchor.x,anchor.y,anchor.z,.391f,angle*.71f,d*.344f);
                    }
                    Beam(.278f,y+1.061f,z,1.257f,y+1.231f,z,.064f,steel);
                }
                Box(.448f,y+.721f,0,.384f,.162f,1.83f,0x7ad8ed,4);
            }else if(kind==3){
                // Service risers, inspection bands and wall-mounted breaker cabinets.
                for(int i=0;i<3;i++){
                    float z=-d+1.44f+i*.882f;
                    Box(.521f,y+1.66f,z,.628f,3.32f,.624f,i==0?0x975744:i==1?brass:steel);
                    Box(.843f,y+1.66f,z,.057f,3.277f,.21f,i==0?0xc1825b:i==1?0xdab971:pale);
                    for(int k=0;k<2;k++)Box(.53f,y+.351f+2.41f*k,z,.773f,.162f,.751f,dark);
                }
                Box(.359f,y+1.726f,d*.56f,.566f,2.294f,3.785f,steel,52);
                for(int i=-2;i<=2;i++)Box(.697f,y+1.682f+i*.292f,d*.56f,.207f,.148f,3.627f,dark);
                Box(.766f,y+2.558f,d*.56f,.104f,.154f,3.714f,brass);
            }else if(kind==4){
                // Seed-house trellises, staggered herb beds and irrigation line.
                for(int q=-1;q<=1;q+=2){
                    float t=d*.522f*q;
                    Box(.554f,y+1.123f,t,.801f,.411f,d*.764f,steel,52);
                    Box(.962f,y+1.025f,t,.077f,.128f,d*.774f,tone);
                    for(int k=-4;k<=4;k++){
                        float z=t+k*d*.077f;
                        float size=.446f+.187f*(float)Math.Sin(j*7.11+k*1.57+variant*3.1);
                        V p=S(.661f,y+1.224f,z);
                        Bough(p,V.Y*size+V.X*(b.sign*.401f),V.Z*.514f,((k+j)&1)==0?0x778838:0x536f36,20);
                        Bough(p,V.Y*(size+.15f)-V.Z*.214f,V.X*(b.sign*.463f),0x8e9634,20);
                    }
                    Box(.561f,y+2.451f,t,.313f,.082f,d*.817f,cream);
                    for(int i=-2;i<=2;i++)Box(.374f,y+1.812f,t+i*d*.176f,.123f,1.53f,.082f,pale);
                }
            }else{
                // Weathered timber shutters and alternating triangular supports.
                for(int side=-1;side<=1;side+=2){
                    float z=side*(d*.48f+(j%2==1?-1.52f:1.52f));
                    Box(.376f,y+1.834f,z,.208f,1.72f,3.323f,dark);
                    for(int i=-3;i<=3;i++)Box(.504f,y+1.839f,z+i*.46f,.237f,1.685f,.387f,i%3==0?0xa37f50:0x906643,55);
                    Box(.537f,y+2.695f,z,.88f,.155f,3.716f,steel);
                    for(int k=-1;k<=1;k+=2)Beam(.326f,y+2.151f,z+1.668f*k,.897f,y+2.676f,z+1.668f*k,.077f,brass);
                }
            }
        }
        // End walls get reveal liners and suspended shade frames. The clear
        // width of the centre opening and the original collision are retained.
        for(int side=-1;side<=1;side+=2){
            float z=side*(d+.302f);
            for(int j=b.First;j<b.floors;j++){
                float y=j*Pavilion.Rise;
                for(int q=-1;q<=1;q+=2){
                    float x=q*(w+1.61f)*.5f,width=w-1.867f;
                    V p=b.P(x,y+.585f,z);
                    map.Box(p.x,p.y,p.z,width,.767f,.109f,kind==2?0x304955:cladding,kind==5?55:52);
                    p=b.P(x,y+.216f,z+side*.071f);
                    map.Box(p.x,p.y,p.z,width,.102f,.084f,steel,2);
                    if(j==0||kind==1||kind==3)continue;
                    V from=b.P(x,y+2.617f,z),to=b.P(x,y+2.374f,z+side*.817f);
                    V slope=(to-from)*.5f;
                    map.Block((from+to)*.5f,V.X*(width*.49f),slope,new V(0,.062f,side*.018f),kind==0?cream:kind==2?0x568598:kind==4?tone:0x73583b,2);
                    map.Box(to.x,to.y,to.z,width,.118f,.095f,dark,2);
                }
            }
        }
        if(!b.Upper){Forecourt(b,variant);Sidewalk(b,variant);}
        frontCount++;streetVertices+=map.count-start;
    }
    void Forecourt(Pavilion b,int variant){
        // Everything here is a shallow surface inset into the already walkable
        // concrete pad. Avoid new barriers on the narrow approach to the stairs.
        float d=b.D;
        void Patch(float u,float h,float a,float width,float depth,int colour,int material=2){
            V p=b.P(u,h,-d-a);
            map.Face(p,V.X*(width*.5f),V.Z*(depth*.5f),V.Y,colour,material);
        }
        const int ochre=0xe1bd65,dark=0x303937;
        int trim=b.theme==0?0xe3e4d4:b.theme==2?0x9ed6cf:ochre;
        Patch(0,.016f,3.127f,b.W*2+.413f,6.242f,0x807e72,54);
        Patch(0,.024f,3.25f,2.715f,5.47f,0x93958b,54);
        Patch(0,.03f,1.021f,2.42f,.631f,dark);
        for(int j=-8;j<=8;j++)Patch(j*.139f,.034f,1.021f,.054f,.633f,0x9da19a);
        for(int j=0;j<7;j++)Patch(0,.031f,3.073f+j*.423f,2.18f,.198f,trim,50);
        for(int q=-1;q<=1;q+=2){
            Patch(q*1.52f,.029f,3.009f,.09f,5.861f,trim,50);
            Patch(q*4.153f,.029f,5.98f,5.11f,.113f,trim,50);
            Patch(q*6.52f,.029f,3.009f,.112f,5.86f,trim,50);
            for(int j=0;j<5;j++)Patch(q*(2.235f+j*.95f),.03f,2.856f,.537f,.172f,0xc8b994,50);
            Patch(q*4.21f,.036f,1.236f,3.18f,.71f,0x454942);
            for(int i=0;i<5;i++)Patch(q*(2.871f+.673f*i),.041f,1.236f,.35f,.685f,trim,50);
        }
        // Worn embedded inspection hatch with a bolted rim.
        float u=variant==1?-3.06f:3.06f;
        V hatch=b.P(u,.034f,-d-4.09f);
        map.Disc(hatch,V.Y,.585f,0x373f41,2,16);
        map.Disc(hatch+V.Y*.004f,V.Y,.511f,0x757e77,2,16);
        for(int i=-3;i<=3;i++)Patch(u,.043f,4.09f+.116f*i,.81f-.043f*Math.Abs(i),.033f,dark);
        // Hangers carry a thick fascia and numbered department sign.
        int steel=0x2e3b40;
        float reach=b.theme==0?3.009f:b.theme==1?2.541f:2.013f;
        V front=b.P(0,2.789f,-d-reach);
        if(b.theme!=0){
            V p=b.P(0,2.74f,-d-reach*.5f);
            Wall(p.x,p.y,p.z,4.885f,.163f,reach,steel,2);
        }
        Wall(front.x,2.819f,front.z,5.062f,.465f,.23f,b.paint,2);
        map.Box(front.x,2.584f,front.z,5.086f,.099f,.321f,steel,2);
        map.Box(front.x,2.498f,front.z+.08f,3.04f,.048f,.121f,0xf8ebc7,4);
        for(int s=-1;s<=1;s+=2){
            map.Line(b.P(s*2.29f,2.994f,-d-reach),b.P(s*2.29f,3.86f,-d-.26f),.045f,steel);
            V root=b.P(s*1.876f,1.326f,-d-.387f);
            Wall(root.x,root.y,root.z,.298f,2.553f,.444f,steel,2);
            for(int i=0;i<5;i++)map.Box(root.x,.331f+i*.218f,root.z-.233f,.303f,.106f,.045f,i%2==0?trim:dark,2);
            V p=b.P(s*1.756f,2.841f,-d-reach-.128f);
            map.Box(p.x,p.y,p.z,1.234f,.101f,.039f,creamRail,2);
        }
        // Warm recessed channel on the header under the large department sign.
        map.Box(front.x,front.y,front.z-.132f,1.524f,.234f,.047f,steel,2);
        for(int i=-3;i<=3;i++)map.Box(front.x+i*.204f,front.y,front.z-.164f,.124f,.107f,.036f,i==0?0xf7bf65:0xece8cb,4);
        aprons++;
    }
    void Sidewalk(Pavilion b,int variant){
        const int dark=0x29383b,stone=0x929589,curb=0xa6a697;
        float w=b.W,d=b.D;
        // The prepared pad ends just beyond the stair wall. Follow the same
        // land surface as movement along the outboard edge of this footpath.
        V At(float a,float z,float lift){
            V p=b.P(w+a,0,z);
            p.y=Math.Max(.008f,Terrain(p.x,p.z))+lift;return p;
        }
        float from=-d-4.98f,to=d+.43f;
        for(int i=0;i<42;i++){
            float a=from+(to-from)*i/42,bz=from+(to-from)*(i+1)/42;
            void Strip(float l,float u,float bottom,float top,float y,int c,int m){
                V v=At(l,bottom,y),x=At(u,bottom,y),z=At(l,top,y),k=At(u,top,y);
                map.Tri(v,x,z,V.Y,c,m);map.Tri(z,k,x,V.Y,c,m);
            }
            Strip(.053f,1.036f,a,bz,.012f,stone,54);
            Strip(1.036f,2.92f,a,bz,.014f,stone,54);
            Strip(2.92f,3.16f,a,bz,.018f,(i/3)%2==0?curb:0x757c73,2);
            if(i%3==0)Strip(.12f,2.88f,a,a+.041f,.022f,0x515651,2);
            if(i%8>3)Strip(2.687f,2.777f,a,bz,.023f,b.theme==0?0xe8e1ce:0xd1ae67,50);
            if(a>2&&a<5||i<6||i>38)continue;
            // Plant clumps stay below knee height and leave the side gate open.
            V outside=At(3.42f,a,.011f);
            if(outside.z< -16&&RoadMargin(outside.x,outside.z)<2.1f)continue;
            if((i+variant)%8>4)continue;
            for(int j=0;j<3;j++){
                float t=2.397f*(i*3+j+b.index);
                V p=At(3.64f+.26f*(float)Math.Sin(t),a+.22f*j,.001f);
                float size=.361f+.134f*(float)Math.Cos(t);
                Bough(p,V.Y*size+V.X*(.231f*b.sign),V.Z*.523f,(i+j)%2==0?0x777d42:0x535e37,20);
                Bough(p,V.Y*(size*.88f)+V.Z*.225f,V.X*.383f,0x8c8d51,20);
            }
        }
        // Doorway number panel, lamp hood and trim sit on the existing piers.
        V plate=b.P(w+.436f,2.791f,3.24f);
        Sign(16+b.kind,plate,V.X*b.sign,1.23f,.347f);
        for(int q=-1;q<=1;q+=2){
            float doorZ=3.24f+q*1.62f;
            V under=b.P(w+.532f,2.811f,doorZ);
            map.Box(under.x,under.y,under.z,1.044f,.176f,.163f,dark,2);
        }
        V brow=b.P(w+.781f,3.043f,3.24f);
        Wall(brow.x,brow.y,brow.z,1.533f,.112f,3.95f,b.paint,2);
        V pylon=b.P(w+.326f,1.215f,1.23f);
        map.Box(pylon.x,pylon.y,pylon.z,.189f,.539f,.349f,dark,2);
        map.Box(pylon.x+b.sign*.1f,pylon.y+.073f,pylon.z,.031f,.136f,.247f,0xb3e4cf,4);
        // Recessed joint and drain channels at the foot of the glazing.
        for(int q=-1;q<=1;q+=2){
            float centre=q<0?-5.42f:8.36f;
            V a=b.P(w+.62f,.031f,centre);
            map.Face(a,V.X*.164f,V.Z*1.263f,V.Y,dark,2);
            for(int k=-7;k<=7;k++){
                V p=a+V.Y*.004f+V.Z*(k*.163f);
                map.Face(p,V.X*.16f,V.Z*.026f,V.Y,0x7b817b,2);
            }
        }
    }
    const int creamRail=0xe6e4cf;
}

}
