using System;
namespace Forge {
partial class Port {
    // Every assembly keeps the same local axes on both sides of the hall.
    // U runs away from the front door, V runs outwards from the facade.
    public static int HallSide(V at,int seed){
        int h=unchecked((int)at.x*73856093^(int)at.z*19349663^seed);
        return ((h^(h>>11))&1)==0?-1:1;
    }
    void HallPane(float x,float y,float z,float w,float h,float d,int kind,bool outside){
        int first=map.count;
        map.Box(x,y,z,w,h,d,kind==4?0x437864:0x28444d,outside?45:46);
        for(int i=first;i<map.count;i++){
            var p=map.v[i].p;
            map.v[i].u=(w>d?p.x-x:p.z-z)*.846f;
            map.v[i].v=(p.y-y)*1.32f/h;
        }
    }
    // Internal frame uses the same opening heights as Bay's exterior panels.
    void HallWindow(V site,int q,int s,int kind,int paint){
        float x=site.x+8.842f*q,z=site.z+4.36f*s;
        float h=kind==2?1.02f:kind==4?3.222f:kind==0?1.87f:1.49f;
        float sill=2.28f-h*.5f,top=2.28f+h*.5f;
        int rail=kind==0?0xd8e3de:kind==4?0x527263:0x647375;
        void Frame(float u,float y,float v,float w,float height,float depth,int color,int mat=2){
            map.Box(x-u*q,y,z+v*s,w,height,depth,color,mat);
        }
        Frame(0,sill*.5f,0,.058f,sill-.045f,5.41f,kind==0?0xa4bab6:kind==1?0x94785c:0x647877,48);
        Frame(.044f,.147f,0,.056f,.192f,5.41f,Steel);
        Frame(.033f,sill-.199f,0,.066f,.106f,5.418f,paint);
        HallPane(x-.019f*q,2.28f,z,.067f,h,4.565f,kind,false);
        for(int k=-2;k<=2;k++)Frame(.081f,2.28f,k*.9f,.067f,h+.097f,.079f,rail);
        for(int k=-1;k<=1;k+=2){
            Frame(.081f,2.28f,k*2.283f,.086f,h+.098f,.093f,Steel);
            Frame(.099f,2.28f+k*h*.5f,0,.232f,.09f,4.762f,rail);
        }
        Frame(.083f,2.28f+h*.201f,0,.078f,.064f,4.629f,rail);
        Frame(.107f,top+.137f,0,.195f,.159f,4.858f,Steel);
        if(kind==0||kind==1||kind==5){
            int length=kind==0?5:kind==5?3:2;
            for(int j=0;j<length;j++)Frame(.168f,top-.087f-j*.119f,0,.089f,.064f,4.582f,kind==0?0xc5d7ce:0xb7ac8d);
            for(int k=-1;k<=1;k+=2)Frame(.224f,top-length*.06f,1.61f*k,.017f,length*.119f,.016f,Steel);
        }
    }
    void HallPorch(float x,float z,int q,int s,int kind,int paint){
        const int aluminium=0x90988d,trim=0xd8d5bd,slate=0x29383b,ivory=0xe2e3d3;
        V P(float u,float y,float v)=>new V(x+q*u,y,z+s*(7+v));
        void B(float u,float y,float v,float w,float h,float d,int c,int mat=2){
            map.Box(x+q*u,y,z+s*(7+v),w,h,d,c,mat);
        }
        void Solid(float u,float y,float v,float w,float h,float d){
            Barrier(x+q*u,y,z+s*(7+v),w,h,d);
        }
        void Stick(float u,float h,float v,float a,float b,float c,float r,int color){
            map.Line(P(u,h,v),P(a,b,c),r,color);
        }
        // Intake drain, jamb, anti-slip threshold strips and door indicators.
        B(1.011f,.037f,.151f,2.014f,.017f,1.452f,slate);
        for(int j=0;j<6;j++)B(1.011f,.053f,-.396f+j*.213f,1.946f,.011f,.051f,aluminium);
        B(2.19f,1.56f,.363f,.224f,.432f,.091f,ink);
        B(2.19f,1.612f,.419f,.162f,.197f,.036f,0x78daba,4);
        B(2.19f,1.455f,.414f,.142f,.033f,.026f,trim);
        B(8.634f,2.14f,.321f,.117f,4.297f,.14f,slate);
        for(int j=0;j<4;j++)B(8.634f,.309f+1.18f*j,.325f,.21f,.078f,.182f,aluminium);
        float depth=kind==1?3.26f:kind==0?2.41f:kind==4?1.53f:kind==5?2.066f:1.22f;
        int canopy=kind==0?ivory:kind==5?0x73724e:paint;
        if(kind!=0){
            V a=P(5.983f,4.316f,.074f),b=P(5.983f,4.017f,depth);
            map.Block((a+b)*.5f,V.X*3.077f,new V(0,.063f,.063f*s*.299f/depth),(b-a)*.5f,canopy,kind==4?3:kind==5?8:2);
            for(int j=0;j<7;j++)Stick(3.046f+j*.978f,4.379f,.074f,3.046f+j*.978f,4.081f,depth,.032f,aluminium);
        }
        float eave=kind==0?4.372f:3.958f;
        Solid(5.977f,eave+.114f,depth*.5f,6.142f,.348f,depth);
        B(5.977f,eave,depth,6.262f,.22f,.169f,kind==0?paint:Steel);
        B(5.977f,eave-.114f,depth+.017f,6.266f,.048f,.173f,canopy);
        B(5.977f,eave-.126f,depth*.79f,2.035f,.099f,.184f,0xffeece,4);
        for(int j=0;j<2;j++){
            float u=3.206f+j*5.494f;
            Stick(u,eave-.845f,.19f,u,eave-.114f,depth-.138f,.051f,slate);
            B(u,eave-.59f,.256f,.168f,1.08f,.208f,slate);
            Stick(u,eave+.052f,.188f,u,eave-.101f,depth-.058f,.062f,aluminium);
        }
        // Glass side doors have deep reveals. A clerestory light identifies the
        // uninterrupted central corridor even when approached from the annex.
        if(q==1){
            V a=new V(x+s*9.41f,3.352f,z);
            map.Box(a.x,a.y,a.z,.983f,.158f,3.864f,paint,2);
            map.Box(a.x,a.y-.102f,a.z,.151f,.067f,1.966f,0xffdf92,4);
            Barrier(a.x,a.y,a.z,.983f,.174f,3.864f);
            Sign(16+kind,new V(x+s*9.173f,3.823f,z),V.X*s,2.583f,.805f);
        }
        if(kind==0){
            // Covered reception bench with linked seats, dark feet and wall rail.
            Solid(5.812f,.598f,.841f,3.946f,1.196f,.927f);
            B(5.812f,.454f,.809f,3.964f,.141f,.157f,Steel);
            for(int j=0;j<4;j++){
                float u=4.34f+j*.982f;
                B(u,.551f,.896f,.884f,.137f,.745f,j==1?0xb2c5b5:0x4e8480);
                B(u,.891f,.536f,.886f,.596f,.139f,j==1?0xb2c5b5:0x4e8480);
                B(u,.911f,.613f,.766f,.036f,.024f,ivory);
                if(j%2==0)B(u+.44f,.737f,.92f,.06f,.259f,.359f,Steel);
                B(u,.229f,.899f,.133f,.438f,.593f,Steel);
            }
            B(3.264f,.039f,1.774f,.066f,.009f,2.585f,paint);
            for(int j=-1;j<=1;j+=2){
                B(6+j*2.64f,2.227f,2.182f,.18f,4.454f,.199f,ivory);
                Solid(6+j*2.64f,2.227f,2.182f,.218f,4.454f,.218f);
                B(6+j*2.64f,.576f,2.182f,.221f,1.152f,.239f,paint);
            }
        }else if(kind==1){
            // Roller shutter dock. The two stacked loads do not narrow the main entrance.
            for(int j=0;j<2;j++){
                float u=4.622f+j*1.909f,v=1.784f-j*.485f;
                int layers=1+((q+s+j+2)&1);
                float h=.278f+.734f*layers;
                Solid(u,h*.5f,v,1.678f,h,1.526f);
                for(int b=-1;b<=1;b++)B(u+b*.696f,.124f,v,.152f,.224f,1.576f,0x766046);
                for(int b=-2;b<=2;b++)B(u,.234f,v+.317f*b,1.718f,.078f,.269f,0x9c8055);
                B(u,.277f+.367f*layers,v,1.531f,.72f*layers,1.391f,j==1?0x717f79:0xb99a70,8);
                for(int k=-1;k<=1;k+=2)B(u+k*.559f,h*.5f+.143f,v,.074f,h-.211f,1.413f,slate);
                B(u,h-.385f,v+.708f,.63f,.349f,.034f,ivory);
                for(int k=0;k<9;k++)B(u+.045f*(k-4),h-.396f,v+.728f,.014f+.01f*(k%3),.17f,.014f,ink);
            }
        }else if(kind==2){
            Solid(6.23f,1.045f,.624f,3.743f,2.09f,.918f);
            for(int j=-1;j<=1;j++){
                float u=6.23f+j*1.231f;
                B(u,1.025f,.624f,1.153f,2.031f,.91f,j==0?0x526368:0x324648);
                B(u,1.849f,1.096f,.805f,.097f,.064f,aluminium);
                for(int k=0;k<9;k++)B(u,.236f+k*.158f,1.104f,.939f,.091f,.061f,ink);
                B(u-.285f,1.612f,1.127f,.182f,.057f,.029f,0x5bffd7,4);
                Tube(P(u,2.02f,.648f),P(u,2.268f,.648f),.087f,aluminium,7);
                Stick(u,2.24f,.648f,u,2.24f,.116f,.072f,slate);
            }
        }else if(kind==3){
            Solid(5.533f,.672f,.721f,5.144f,1.345f,.989f);
            for(int j=0;j<3;j++)Tube(P(3.089f,.421f+j*.351f,.763f),P(7.885f,.421f+j*.351f,.763f),.144f,j==1?0xd9a331:0x657a80,10);
            for(int k=-2;k<=2;k++){
                float u=5.53f+k*1.195f;
                B(u,.683f,.785f,.15f,1.366f,.957f,Steel);
                for(int j=0;j<3;j++)B(u,.421f+j*.351f,1.269f,.095f,.09f,.051f,trim);
            }
        }else if(kind==4){
            Solid(5.721f,.336f,.878f,5.324f,.67f,.942f);
            B(5.721f,.337f,.878f,5.324f,.669f,.942f,0x88654a);
            B(5.721f,.677f,.878f,5.105f,.028f,.866f,0x48342a);
            for(int k=0;k<15;k++){
                V root=P(3.33f+.342f*k,.673f,.71f+.122f*(k%3));
                for(int j=0;j<4;j++){
                    float a=k*.87f+j*1.573f;
                    V leaf=new V((float)Math.Sin(a),0,(float)Math.Cos(a));
                    Bough(root,leaf*.313f+V.Y*(.376f+.047f*((k+j)%5)),V.Cross(leaf,V.Y)*.205f,0x90b451);
                }
            }
        }else{
            // Weathered field cases with latch bars and stacking straps.
            for(int k=0;k<3;k++){
                float u=4.289f+k*1.45f,v=1.335f+.286f*(k%2),h=.637f+.441f*(k%2);
                Solid(u,h*.5f,v,1.238f,h,1.04f);
                B(u,h*.5f,v,1.236f,h,1.04f,0x79765a);
                B(u,h-.067f,v,1.281f,.135f,1.063f,0x9a8965);
                for(int j=-1;j<=1;j+=2){
                    B(u+.401f*j,h*.5f,v,.061f,h+.019f,1.082f,slate);
                    B(u+.401f*j,h-.201f,v+.548f,.153f,.138f,.058f,aluminium);
                }
                B(u,h-.305f,v+.528f,.338f,.107f,.066f,ink);
            }
        }
    }
}
}
