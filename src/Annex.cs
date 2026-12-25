using System;
using System.Collections.Generic;
namespace Forge {
partial class Port {
    public readonly List<V> annexes=new List<V>();
    // Local +X faces the main building. Keep cross aisles on two sides.
    void Annex(float x,float z,int side,int kind,int paint){
        annexes.Add(new V(x,.026f,z));
        int plaster=kind==0?0xcac8b7:kind==5?0xaf916b:kind==4?0x98ad93:0x879494;
        V P(float u,float h,float v)=>new V(x+u*side,h,z+v);
        void B(float u,float h,float v,float w,float height,float depth,int color,int material=2){
            map.Box(x+u*side,h,z+v,w,height,depth,color,material);
        }
        void Panel(float u,float h,float v,float w,float height,float depth,int color,int mat=1){
            Wall(x+u*side,h,z+v,w,height,depth,color,mat);
        }
        float roof=kind==2||kind==5?4.65f:4.18f;
        int floorStart=map.count;
        B(0,.014f,0,7.96f,.028f,9.94f,kind==0?0x9caeab:kind==4?0x808e7a:kind==5?0x9a8875:0x828984,47);
        for(int j=floorStart;j<map.count;j++){map.v[j].u=map.v[j].p.x-x;map.v[j].v=map.v[j].p.z-z;}
        ServiceElevation(x,z,side,kind,roof,paint);
        float equipment=StationTop(kind);
        Barrier(x+3.166f*side,equipment*.5f,z+2.913f,1.04f,equipment,2.084f);
        for(int s=-1;s<=1;s+=2){
            // Side openings and deeply set clerestory windows.
            for(int i=-1;i<=1;i+=2){
                Panel(s*3.88f,.58f,i*3.16f,.21f,1.16f,3.54f,plaster);
                Panel(s*3.88f,(roof+2.48f)*.5f,i*3.16f,.21f,roof-2.48f,3.54f,plaster,kind==0||kind==5?1:48);
                int paneStart=map.count;
                Panel(s*3.88f,1.82f,i*3.16f,.055f,1.32f,3.44f,0x40616a,45);
                for(int t=paneStart;t<map.count;t++){
                    ref var pane=ref map.v[t];
                    if(pane.n.x*s*side<0)pane.mat=46;
                    pane.u=pane.p.z-z-i*3.16f;pane.v=pane.p.y-1.82f;
                }
                for(int j=-2;j<=2;j++)B(s*3.88f,1.83f,i*3.16f+.846f*j,.172f,1.407f,.069f,Steel);
                B(s*3.88f,1.15f,i*3.16f,.35f,.082f,3.5f,paint);
                Panel(s*3.88f,1.5f,i*1.39f,.32f,3,.21f,Steel,2);
                B(s*4.042f,.595f,i*1.39f,.024f,.92f,.23f,Stripe);
                B(s*4.05f,.35f,i*3.19f,.086f,.36f,3.44f,paint);
                B(s*3.85f,roof*.5f,i*4.893f,.342f,roof+.16f,.26f,Steel);
            }
            Panel(s*3.88f,(roof+2.77f)*.5f,0,.24f,roof-2.77f,2.88f,Steel,2);
            if(s<0)Sign(16+kind,P(s*4.013f,3.29f,0),V.X*(side*s),2.57f,.806f);
            Panel(-1.51f,roof*.5f,s*4.9f,4.77f,roof,.211f,plaster);
            Panel(3.376f,roof*.5f,s*4.9f,1.07f,roof,.211f,plaster);
            Panel(1.85f,(roof+2.69f)*.5f,s*4.9f,2.06f,roof-2.69f,.22f,paint,2);
            for(int j=-1;j<=1;j+=2)B(1.85f+j*1.016f,1.338f,s*4.9f,.128f,2.67f,.323f,Steel);
            B(0,roof-.33f,s*5.04f,8.19f,.348f,.162f,paint);
            B(1.85f,2.913f,s*5.42f,2.62f,.111f,1.156f,Steel);
            B(1.85f,2.84f,s*5.253f,1.126f,.056f,.118f,0xffe4a1,4);
            for(int j=0;j<7;j++)B(-1.62f,2.12f+.119f*j,s*5.038f,2.41f,.073f,.095f,Steel);
            B(-1.62f,2.46f,s*5.01f,2.58f,.92f,.029f,ink);
            for(int j=0;j<2;j++)B(-3.33f+.116f*j,roof/2,s*5.124f,.084f,roof,.086f,j==0?paint:gray);
            B(0,3.91f,s*2.21f,6.92f,.168f,.171f,Steel);

        }
        Panel(0,roof,0,8.32f,.218f,10.49f,Steel,2);
        if(kind==4||kind==5){
            for(int s=-1;s<=1;s+=2){
                V a=P(4.24f*s,roof+.08f,0),b=P(0,roof+1.54f,0);
                map.Face((a+b)*.5f,(b-a)*.5f,V.Z*5.3f,new V(.33f*s*side,1,0).Unit,paint,2);
                for(int i=-5;i<=5;i++)map.Line(a+V.Z*i,b+V.Z*i,.064f,Steel);
                map.Tri(P(-4.1f,roof,s*5.2f),P(4.1f,roof,s*5.2f),P(0,roof+1.54f,s*5.2f),V.Z*s,plaster);
            }
        }else{
            for(int i=-1;i<=1;i+=2){
                B(-1.38f,roof+.604f,i*2.33f,2.36f,1.06f,2.726f,0x717b76);
                B(-1.38f,roof+1.15f,i*2.33f,2.49f,.126f,2.84f,paint);
                for(int j=-4;j<=4;j++)B(-.19f,roof+.619f+j*.087f,i*2.33f,.062f,.047f,2.276f,ink);
            }
            map.Line(P(-.88f,roof+.64f,-1.33f),P(-.88f,roof+.64f,1.33f),.183f,gray);
        }
        // Locker wall and a different workbench in each service room.
        Panel(-1.67f,1.06f,4.02f,2.42f,2.12f,1.34f,ink,2);
        Locker(x-1.67f*side,0,z+4.02f,-1,kind);
        Panel(-1.74f,.48f,-4.09f,2.96f,.96f,1.14f,0x545d59,2);
        V origin=BenchRig.Origin(new V(x,0,z),side);
        V At(V local)=>origin+new V(side*local.x,local.y,local.z);
        var kit=BenchRig.All[kind];
        // The raised top and individual casings stop shots. The gap between
        // devices must remain open, including when viewed from the side.
        int first=map.count;
        int finish=kind==0?0x8caea8:kind==4?0x8b9d73:kind==5?0xbc9670:0x7f9297;
        Panel(-1.74f,1,-4.09f,BenchRig.W,.095f,BenchRig.D,paint);
        for(int j=first;j<map.count;j++){
            ref Vertex a=ref map.v[j];
            if(a.n.y<.9f)continue;
            a=new Vertex(a.p,a.n,finish,93);
            a.u=kind%3+.5f+side*(a.p.x-origin.x)*(.99986f/BenchRig.W);
            a.v=kind/3+.5f+(a.p.z-origin.z)*(.99986f/BenchRig.D);
        }
        map.Model(kit.body,origin,V.X*side,V.Y,V.Z,1);
        foreach(var hull in kit.bounds)walls.Add(new Solid(At((hull.low+hull.high)*.5f),hull.high-hull.low));
        Plate(At(kit.display),V.Z,kit.width,.4f*kit.width,kind*320,DistrictArt.ReadoutY,320,128);
        for(int j=0;j<4;j++){
            float u=-2.82f+j*.705f;
            int start=map.count;
            B(u,.572f,-3.486f,.651f,.637f,.073f,plaster,90);
            for(int k=start;k<map.count;k++){
                ref Vertex a=ref map.v[k];
                a.u=((a.p.x-x)*side-u)/.651f;
                a.v=(a.p.y-.572f)/.637f;
            }
            B(u,.726f,-3.423f,.246f,.041f,.046f,Steel);
        }
    }
}
}
