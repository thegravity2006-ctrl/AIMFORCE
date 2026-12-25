using System;
namespace Forge {
partial class Port {
    public int aspenCount,cragCount,grassCount;
    public V firstAspen,firstCrag;
    static V Polar(float a)=>new V((float)Math.Cos(a),0,(float)Math.Sin(a));
    void Aspen(float x,float z,float h,float ground,Random r){
        V root=new V(x,ground-.21f,z);
        if(aspenCount++==0)firstAspen=root+V.Y*.21f;
        float R()=>(float)r.NextDouble();
        float angle=R()*6.28f;
        V lean=Polar(angle)*(.024f*h);
        int tone=r.Next(4);
        int colour=tone==0?0xdbac4b:tone==1?0xb4b652:tone==2?0x91a845:0xc89739;
        // The trunk tapers and tilts above head height. Its pale bark has horizontal scars.
        V Trunk(float t)=>root+V.Y*(h*t)+lean*(t*t);
        void Stem(V a,V b,float from,float to,int tint,int sides){
            V axis=(b-a).Unit,u=V.Cross(axis,V.Z).Unit,v=V.Cross(axis,u);
            V last=u;
            for(int j=1;j<=sides;j++){
                float t=j*6.2831853f/sides;
                V radial=u*(float)Math.Cos(t)+v*(float)Math.Sin(t);
                V normal=(radial+last).Unit;
                map.Tri(a+last*from,a+radial*from,b+last*to,normal,tint,22);
                map.Tri(b+last*to,b+radial*to,a+radial*from,normal,tint,22);
                last=radial;
            }
        }
        Stem(Trunk(0),Trunk(.42f),h*.017f,h*.012f,0xaca492,8);
        Stem(Trunk(.42f),Trunk(.91f),h*.012f,h*.003f,0xa8a092,6);
        for(int i=0;i<11;i++){
            float t=i/11f;
            V axis=Polar(angle+2.39996f*i);
            float reach=h*(.186f-.098f*t)*(.86f+R()*.33f);
            V node=Trunk(.265f+.56f*t);
            V tip=node+axis*(reach*.69f)+V.Y*(h*(.115f+.075f*R()));
            Stem(node,tip,.047f,.016f,0x73604b,4);
            for(int j=-1;j<=1;j++){
                V dir=Polar(angle+i*2.39996f+j*1.22f);
                V side=V.Cross(dir,V.Y);
                V extent=dir*reach*(.64f+R()*.38f)+V.Y*reach*(.76f+R()*.62f);
                V start=tip-extent*.32f;
                Bough(start,extent,side*reach*.88f+V.Y*reach*(R()-.5f)*.78f,colour,19);
                if(j==0)Bough(tip-axis*reach*.56f,axis*reach*1.37f+V.Y*.16f,side*reach,colour,19);
            }
        }
    }

    void Crag(float x,float z,float radius,Random r){
        float R()=>(float)r.NextDouble();
        float y=Terrain(x,z),height=radius*(.61f+.42f*R()),phase=6.28f*R();
        if(cragCount++==0)firstCrag=new V(x,y,z);
        V origin=new V(x,y,z);
        // Stratified stone around a solid core. Each layer follows the same tilted bedding plane.
        const int sides=10;
        V[] lower=new V[sides],upper=new V[sides],form=new V[sides];
        V drift=Polar(phase+.72f)*radius*.11f;
        for(int j=0;j<sides;j++){
            V dir=Polar(phase+j*6.2831853f/sides);
            float xAxis=(float)Math.Sign(dir.x)*(float)Math.Pow(Math.Abs(dir.x),.75);
            float zAxis=(float)Math.Sign(dir.z)*(float)Math.Pow(Math.Abs(dir.z),.72);
            form[j]=new V(xAxis,.215f*dir.x+.065f*dir.z,zAxis*.85f)*radius*(.83f+R()*.22f);
        }
        void Ring(float f,float width,int tint,bool first=false){
            for(int j=0;j<sides;j++){
                V d=form[j];
                upper[j]=origin+V.Y*(f*height+(.5f-R())*height*.064f)+d*(width*(.95f+.09f*R()))+drift*f;
            }
            if(!first){
                for(int j=0;j<sides;j++){
                    int k=(j+1)%sides;
                    V a=lower[j],b=lower[k],c=upper[j],d=upper[k];
                    map.Tri(a,c,b,V.Cross(c-a,b-a).Unit,tint,23);
                    map.Tri(b,c,d,V.Cross(c-b,d-b).Unit,tint,23);
                }
            }
            V[] swap=lower;lower=upper;upper=swap;
        }
        Ring(-.81f,1,0,true);
        Ring(.17f,.98f,0x716657);
        Ring(.39f,.91f,0x8a816b);
        Ring(.44f,.81f,0x594f43);
        Ring(.51f,.87f,0x655e54);
        Ring(.79f,.82f,0x8c8272);
        Ring(.96f,.61f,0xa29880);
        V top=origin+V.Y*height+drift;
        for(int j=0;j<sides;j++){
            V a=lower[j],b=lower[(j+1)%sides];
            map.Tri(a,top,b,V.Cross(top-a,b-a).Unit,0xa69d81,23);
        }
        Barrier(x,y+.1f*height,z,radius*1.46f,height*1.83f,radius*1.32f);
        // Small scree pieces follow the slope. Keep them below the player's step height.
        var grit=new Random((int)(x*389+z*791));
        for(int j=0;j<18;j++){
            float a=phase+2.4f*j;
            float rad=.087f+.024f*grit.Next(9);
            V point=origin+Polar(a)*radius*(.89f+grit.Next(9)*.059f);
            float level=Terrain(point.x,point.z);
            point.y=level-rad*.28f;
            V apex=point+V.Y*(rad*.89f);
            V prev=point+Polar(a)*rad;
            for(int k=1;k<=5;k++){
                V now=point+Polar(a+k*1.256637f)*rad;
                map.Tri(prev,apex,now,V.Cross(apex-prev,now-prev).Unit,0x887e69,23);
                prev=now;
            }
        }
    }

    void Meadow(Random r){
        grassCount=0;
        float R()=>(float)r.NextDouble();
        void Tuft(float x,float z,float size,int tint,bool flower){
            V p=new V(x,Terrain(x,z)-.031f,z);
            float a=R()*6.28f;
            for(int k=0;k<2;k++){
                V across=Polar(a+k*1.53f);
                V shoot=V.Y*size+V.X*(.14f*size);
                float dx=across.x*size*.64f,dz=across.z*size*.64f;
                float slope=(Terrain(x+dx,z+dz)-Terrain(x-dx,z-dz))*.5f;
                Bough(p,shoot,new V(dx,slope,dz),tint,flower?21:20);
            }
            grassCount++;
        }
        // Spatial order keeps the small ground-cover clusters cheap to cull.
        for(int col=0;col<22;col++)for(int row=0;row<16;row++){
            for(int k=0;k<12;k++){
                float x=-352+32*(col+R()),z=-512+31*(row+R());
                float d=Clearance(x,z);
                if(d<.7f)continue;
                bool flowers=r.Next(7)==0;
                int tone=flowers?0x94ae52:r.Next(3)==0?0xb59f52:0x8a963f;
                float angle=R()*6.28f;
                V dir=Polar(angle);
                int count=5+r.Next(4);
                for(int j=0;j<count;j++){
                    float advance=(R()-.5f)*Math.Min(10,d*1.53f);
                    float u=x+dir.x*advance+(R()-.5f)*1.2f;
                    float v=z+dir.z*advance+(R()-.5f)*1.2f;
                    if(d<3 && Clearance(u,v)<.2f)continue;
                    Tuft(u,v,.25f+.53f*R(),tone,flowers);
                }
            }
        }
        // Mixed trees along the northern approaches. Stay clear of cross roads,
        // station landings, camp aprons, exits and the long north/south path.
        for(int side=-1;side<=1;side+=2)for(int j=0;j<124;j++){
            float east=120+R()*221,x=east*side,z=R()*147;
            if(LaneClearance(x,z,10)<3)continue;
            if(Math.Abs(east-238)<11 || Math.Abs(z-72)<8 || Math.Abs(z-135)<8)continue;
            if(Round.Range(ClosestCamp(new V(x,0,z)).at,new V(x,0,z))<33)continue;
            float size=5.4f+R()*4.9f;
            if(j%3==0){
                Aspen(x,z,size,0,r);
                Barrier(x,size*.32f,z,.38f,size*.72f,.38f);
            }else if(j%3==1){
                Pine(x,z,size,r,true,-.16f);
                Barrier(x,size*.32f,z,.38f,size*.72f,.38f);
            }else Crag(x,z,1.43f+R()*1.37f,r);
            for(int q=0;q<17;q++)
            {
                float u=x+R()*6-3,v=z+R()*6-3,h=.37f+R()*.59f;
                if(LaneClearance(u,v,1)>.08f)Tuft(u,v,h,0x90a95b,q%4==0);
            }
        }
        // Seam between gravel and turf. Leave junctions, verges and station platforms clear.
        void Edge(float x,float z,bool across){
            for(int s=-1;s<=1;s+=2){
                float a=(4.97f+R()*1.46f)*s;
                float u=across?x:x+a,v=across?z+a:z;
                if(Clearance(u,v)<.15f)continue;
                Tuft(u,v,.16f+R()*.38f,r.Next(2)==0?0xc1a660:0x929347,false);
            }
        }
        for(int j=0;j<4;j++)for(float x=-341;x<341;x+=.73f+R()*2.18f)Edge(x,Highway(true,j,x),true);
        for(int j=-5;j<=5;j+=2)for(float z=-493;z<-20;z+=.82f+R()*2.28f)Edge(Highway(false,(j+5)/2,z),z,false);
    }
}
}
