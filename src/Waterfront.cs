using System;
namespace Forge {
partial class Port {
    // Isolated from the playable surface by the bank railings. These meshes
    // stay in the static buffer, including the waterline markers moving in World.
    void Hydrology(){
        map.Box(0,-.91f,153.86f,22,1.96f,.28f,0x4a5858);
        for(int j=-3;j<=3;j++){
            map.Box(j*3.41f,-.938f,153.49f,.341f,2.22f,.6f,Steel,2);
        }
        for(int s=-1;s<=1;s+=2){
            Intake(3+s*15,246,s);
            foreach(int z in new[]{27,48,68,94,117,141}){
                V p=new V(s*10.33f,-1.48f,z);
                map.Box(p.x,-.82f,z,.13f,1.5f,.46f,0xeee2c0,2);
                for(int j=0;j<14;j++){
                    float size=j%5==0?.342f:j%2==0?.214f:.126f;
                    map.Box(p.x-s*.072f,p.y+.1f*j,z+(.41f-size)*.5f,.026f,.046f,size,j%5==0?rust:ink,2);
                }
                foreach(float dz in new[]{-.73f,.73f}){
                    V v=p+new V(s*.11f,0,dz);
                    Tube(v,v+V.Y*1.41f,.109f,Steel);
                    for(int i=0;i<2;i++){
                        V k=v+V.Y*(.37f+.71f*i);
                        Tube(k,k+V.Y*.114f,.136f,Painted);
                    }
                }
            }
            foreach(int z in Crossings){
                float end=z+5.04f*s;
                map.Box(0,-.55f,end,21.97f,.36f,.255f,ink,2);
                map.Box(0,-.754f,end,21.97f,.066f,.361f,Painted,2);
                for(int j=-4;j<=4;j++){
                    map.Box(j*2.28f,-.56f,end+.138f*s,.13f,.415f,.119f,Steel,2);
                    map.Box(j*2.28f,-.38f,end+.218f*s,.484f,.086f,.07f,0xffcd82,4);
                }
                for(int j=-1;j<=1;j+=2){
                    V foot=new V(j*10.14f,-1.41f,end);
                    map.Line(foot,foot+new V(-j*2.14f,.934f,0),.134f,Steel);
                    map.Box(foot.x,-.99f,end,.42f,1.07f,.38f,Concrete);
                }
            }
            // Vertical trash screens and a service lamp on each side of the sluices.
            for(int j=-1;j<=1;j++){
                float x=6.63f*j+2.58f*s;
                map.Box(x,6.74f,150.452f,.295f,4.41f,.59f,Steel,2);
                map.Box(x,6.74f,150.105f,.107f,4.23f,.171f,Painted,2);
                for(int k=0;k<6;k++){
                    V v=new V(x,5.12f+k*.658f,150);
                    map.Disc(v,V.Z*-1,.058f,gray,2,9);
                }
                map.Box(x,8.81f,149.978f,.411f,.404f,.675f,ink,2);
                map.Box(x,8.74f,149.636f,.316f,.205f,.042f,0xffca76,4);
                map.Line(new V(x,8.88f,150),new V(x-s*2.06f,8.36f,150),.078f,gray);
            }
        }
        for(int j=-1;j<=1;j++){
            float x=6.63f*j;
            map.Box(x,9.022f,150.37f,5.51f,.29f,1.09f,Steel,2);
            map.Box(x,8.69f,149.66f,1.05f,1.059f,.176f,0x183843,2);
            Number(j+2,x,8.69f,149.552f,.71f,0xffd594);
            for(int k=-7;k<=7;k++)map.Box(x+.327f*k,6.51f,150.703f,.047f,3.71f,.1f,0x607076,2);
        }
        // The pipe gallery links the paired intake towers, behind the rail.
        map.Box(3,17.85f,246,30,.45f,3.6f,Steel,2);
        for(int s=-1;s<=1;s+=2){
            float z=246+s*1.72f;
            map.Box(3,20.65f,z,30,.186f,.206f,Painted,2);
            map.Box(3,18.28f,z,30,.206f,.215f,Painted,2);
            for(int j=0;j<10;j++)map.Line(new V(-12+3*j,j%2==0?18.28f:20.65f,z),new V(-9+3*j,j%2==1?18.28f:20.65f,z),.116f,Painted);
            Tube(new V(-12,17.28f,246+s*.64f),new V(18,17.28f,246+s*.64f),.427f,teal,12);
        }
        for(int j=-6;j<=6;j++){
            V p=new V(3+9*j,BasinLevel,214+.76f*j*j);
            Buoy(p,(j&1)==0);
        }
        foreach(float z in new[]{42.5f,71.5f,89,120,135.7f}){
            for(int s=-1;s<=1;s+=2)Buoy(new V(8.72f*s,CanalLevel,z+.33f*s),false);
        }
    }
    void Intake(float x,float z,int side){
        V p=new V(x,0,z);
        Tube(p+V.Y*7,p+V.Y*17.74f,3.47f,0x928e7e,24);
        Tube(p+V.Y*9.92f,p+V.Y*10.35f,3.57f,0x575b51,24);
        for(int k=0;k<16;k++){
            V axis=Polar(k*.392699f),edge=V.Cross(V.Y,axis);
            V root=p+axis*3.45f;
            map.Block(root+V.Y*13.3f,axis*.275f,edge*.135f,V.Y*4.64f,Steel,2);
            map.Line(root+V.Y*15,root+V.Y*17.62f+axis*1.79f,.128f,Steel);
            V brace=p+axis*5.36f+V.Y*18.02f;
            V next=p+Polar((k+1)*.392699f)*5.36f+V.Y*18.02f;
            if(V.Dot(axis,V.X)*side<-.86f)continue;
            map.Line(brace,brace+V.Y*1.21f,.062f,Painted);
            map.Line(brace+V.Y*1.21f,next+V.Y*1.21f,.062f,Painted);
            map.Line(brace+V.Y*.62f,next+V.Y*.62f,.051f,Steel);
        }
        Tube(p+V.Y*17.64f,p+V.Y*18.14f,5.52f,gray,24);
        Tube(p+V.Y*18.12f,p+V.Y*20.42f,3.68f,teal,24);
        Tube(p+V.Y*20.23f,p+V.Y*20.55f,3.91f,Stripe,24);
        Tube(p+V.Y*20.55f,p+V.Y*22.88f,3.69f,ink,24);
        for(int j=0;j<12;j++){
            V axis=Polar(j*.523599f),edge=V.Cross(V.Y,axis);
            map.Face(p+axis*3.719f+V.Y*21.62f,edge*.883f,V.Y*.958f,axis,0x314758,3);
            map.Block(p+axis*3.764f+V.Y*21.62f,edge*.036f,V.Y*1.092f,axis*.115f,Steel,2);
        }
        Tube(p+V.Y*22.79f,p+V.Y*23.17f,4.74f,Painted,24);
        Tube(p+V.Y*23.17f,p+V.Y*23.46f,4.59f,gray,24);
        Tube(p+V.Y*23.46f,p+V.Y*24.91f,1.12f,teal,16);
        float top=side>0?30.52f:26.72f;
        Tube(p+V.Y*24.84f,p+V.Y*top,.145f,Steel,10);
        map.Box(x,top,z,.32f,.52f,.32f,0xff6940,4);
        if(side>0){
            for(int j=-1;j<=1;j++){
                V a=Polar(j*2.0944f);
                map.Line(p+V.Y*29.17f,p+V.Y*23.2f+a*2.7f,.034f,gray);
                map.Box(x,26.7f+j*.86f,z,2.69f-.46f*j,.095f,.102f,Stripe,2);
            }
        }
    }
    void Buoy(V p,bool tall){
        int start=map.count;
        float h=tall?1:.51f,r=h*.61f;
        Tube(p-V.Y*(.24f*h),p+V.Y*(.36f*h),r,0xd96622,16);
        Tube(p+V.Y*(.17f*h),p+V.Y*(.23f*h),r*1.035f,0xf5e3c1,16);
        Tube(p+V.Y*(.36f*h),p+V.Y*(.43f*h),r*.69f,Steel,12);
        Tube(p+V.Y*(.43f*h),p+V.Y*(1.36f*h),r*.17f,Stripe,8);
        Tube(p+V.Y*(1.28f*h),p+V.Y*(1.48f*h),r*.32f,0xeb473d,10);
        map.Box(p.x,p.y+h*1.54f,p.z,h*.228f,h*.179f,h*.228f,0xffcb67,4);
        for(int i=start;i<map.count;i++){
            // Encode a common anchor for the vertex animation. The mast stays rigid.
            map.v[i].mat+=40;
            map.v[i].u=p.x;map.v[i].v=p.z;
        }
    }
}
}
