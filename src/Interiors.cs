using System;
namespace Forge {
partial class Port {
    void Locker(float x,float y,float z,int s,int number){
        // The cabinet and its back panel share the solid already placed in House.
        foreach(int t in new[]{-1,1}){
            float face=z+t*.68f;
            for(int j=-1;j<=1;j++){
                float u=x+j*.72f;
                map.Box(u,y+1.09f,face,.651f,1.82f,.065f,t==s?0x485255:0x5c716f,2);
                for(int k=0;k<6;k++)map.Box(u,y+.32f+.067f*k,face+t*.038f,.45f,.031f,.028f,ink,2);
                map.Box(u-.235f,y+1.12f,face+t*.043f,.064f,.304f,.06f,ink,2);
                map.Box(u-.221f,y+1.12f,face+t*.075f,.033f,.218f,.034f,gray,2);
                map.Box(u,y+1.746f,face+t*.043f,.298f,.13f,.016f,ink,2);
                for(int led=-1;led<=1;led++)
                    map.Box(u+led*.074f,y+1.743f,face+t*.055f,.046f,.046f,.015f,led==1?0xffa751:0x51e2c5,4);
                if(t==-s)Sign(number==2?13:14,new V(u,y+1.49f,face+t*.045f),V.Z*t,.43f,.137f);
            }
            map.Box(x,y+2.097f,face,2.36f,.069f,.075f,0xa39f8e,2);
        }
    }
    void Stock(float x,float y,float z,int s,int accent){
        // Storage bins hang over a low plinth. Only add collision inside its footprint.
        Barrier(x,y+2.15f,z,1.92f,1.8f,1.7f);
        for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)
            map.Box(x+a*.91f,y+2.15f,z+b*.8f,.079f,1.82f,.083f,Steel,2);
        for(int q=0;q<2;q++){
            float py=y+1.35f+q*.79f;
            map.Box(x,py,z,1.96f,.089f,1.77f,accent,2);
            for(int j=-1;j<=1;j+=2){
                float u=x+j*.417f;
                map.Box(u,py+.356f,z,.75f,.61f,1.44f,q==0?0x92775d:0x556161,2);
                map.Box(u,py+.59f,z,.78f,.065f,1.46f,0x333f40,2);
                map.Box(u,py+.36f,z-s*.724f,.29f,.145f,.018f,sand,2);
                for(int k=-1;k<=1;k+=2)map.Box(u+k*.26f,py+.36f,z,.052f,.65f,1.465f,Steel,2);
            }
        }
        map.Box(x,y+3,z,1.97f,.103f,1.77f,accent,2);
    }
    void Pump(float x,float y,float z,int s,int accent){
        Barrier(x,y+2.4f,z,1.85f,2.25f,1.73f);
        for(int n=-1;n<=1;n+=2){
            V p=new V(x+n*.429f,y+1.29f,z);
            Tube(p,p+V.Y*3.95f,.244f,n==-1?teal:0x9a633d,14);
            for(int k=0;k<4;k++)Tube(p+V.Y*(k+.19f),p+V.Y*(k+.295f),.316f,Steel);
            V center=p+V.Y*.73f-V.Z*(s*.55f);
            Tube(p+V.Y*.73f,center,.131f,gray);
            map.Disc(center,V.Z*s,.325f,accent,2,20,.263f);
            for(int j=0;j<3;j++){
                V d=V.X*(float)Math.Sin(j*Math.PI/3)+V.Y*(float)Math.Cos(j*Math.PI/3);
                map.Line(center-d*.29f,center+d*.29f,.024f,accent);
            }
            map.Disc(center-V.Z*(s*.029f),V.Z*(-s),.078f,ink,2,10);
            V meter=p+V.Y*1.54f-V.Z*(s*.244f);
            Tube(meter,meter-V.Z*(s*.073f),.169f,ink);
            meter-=V.Z*(s*.082f);
            map.Disc(meter,V.Z*(-s),.136f,sand,2,16);
            map.Line(meter,meter+new V(n*.069f,.091f,-.014f*s),.012f,rust);
        }
    }
    void Display(float x,float y,float z,int s){
        V p=new V(x,y+2.51f,z-s*.431f);
        map.Box(x,p.y,p.z,1.91f,1.15f,.166f,Steel,2);
        map.Box(x,p.y,p.z-s*.089f,1.795f,1.04f,.03f,0x11252c,4);
        p.z-=.113f*s;
        for(int j=-3;j<=3;j++)map.Line(p+new V(-.82f,j*.121f,0),p+new V(.82f,j*.121f,0),.006f,0x235161,4);
        for(int j=-6;j<=6;j++)map.Line(p+new V(.121f*j,-.404f,0),p+new V(.121f*j,.404f,0),.006f,0x235161,4);
        for(int k=0;k<2;k++){
            V at=p+new V(-.796f,.17f*k,-.02f*s);
            for(int j=1;j<=28;j++){
                V to=p+new V(-.796f+j*.056f,(float)(.16*Math.Sin(k*2+j*.52)+.073*Math.Sin(j*2)+.17*k-.032),-.022f*s);
                map.Line(at,to,.01f,k==0?0x53efd9:0xffb154,4);at=to;
            }
        }
        map.Box(x,y+1.56f,z-s*.439f,.217f,.52f,.18f,Steel,2);
        Barrier(x,y+2.24f,z-s*.439f,1.91f,1.85f,.188f);
    }
    void RoomDetail(float x,float y,float z,int number,int accent){
        int kind=number==2||number==7?1:number==3||number==6||number==8?2:0;
        for(int s=-1;s<=1;s+=2){
            Locker(x+4.61f*s,y,z+s*2.77f,s,number);
            // Numbered portal, weather lip, strip lighting and exposed rafters.
            float az=z+s*7.28f;
            map.Box(x,y+4.7f,az,5.16f,1.68f,.16f,ink,2);
            Sign(number,new V(x,y+4.7f,az+s*.087f),V.Z*s,5,1.56f);
            map.Box(x,y+5.65f,az,.11f+5.18f,.092f,.886f,Steel,2);
            map.Box(x,y+5.601f,az+s*.36f,4.33f,.058f,.069f,0xffdfaa,4);
            Sign(number,new V(x,y+4.53f,z+s*6.714f),V.Z*(-s),3.27f,1.018f);
            if(s!=GallerySide(number))Sign(number,new V(x+9.195f*s,y+4.58f,z),V.X*s,2.62f,.83f);
            else {
                map.Box(x+9.3f*s,y+3.754f,z,.09f,.64f,2.14f,ink,2);
                Sign(number,new V(x+9.354f*s,y+3.754f,z),V.X*s,1.96f,.59f);
            }
            for(int q=-1;q<=1;q+=2){
                float lx=x+7.8f*q,lz=z+5.84f*s;
                if(kind==0)Stock(lx,y,lz,s,accent);
                if(kind==1)Pump(lx,y,lz,s,Painted);
                if(kind==2)Display(lx,y,lz,s);
                map.Box(x+q*1.83f,y+1.66f,z+s*6.78f,.188f,3.31f,.24f,Steel,2);
                map.Box(x+q*1.83f,y+.62f,z+s*6.78f,.212f,1.24f,.253f,Painted,2);
                map.Line(new V(x+q*1.82f,y+3.36f,az+s*.713f),new V(x+q*1.82f,y+3.98f,az),.055f,ink);
                for(int k=0;k<5;k++){
                    map.Box(x+q*1.83f,y+.153f+k*.209f,z+s*6.638f,.222f,.077f,.036f,ink,2);
                    map.Box(x+q*1.83f,y+.153f+k*.209f,z+s*7.306f,.222f,.077f,.036f,ink,2);
                }
                float corner=x+8.425f*q;
                map.Box(corner,y+3.04f,z+s*7.251f,.123f,5.85f,.116f,Steel,2);
                for(int j=0;j<4;j++)map.Box(corner,y+.58f+j*1.54f,z+s*7.251f,.161f,.079f,.151f,accent,2);
                // Air handling fins are inset into the upper third of the exterior windows.
                for(int j=0;j<3;j++)map.Box(x+5.48f*q,y+5.651f-j*.211f,az+s*.128f,5.83f,.081f,.5f,Steel,2);
                map.Box(x+5.7f*q,y+5.926f,z+4.97f*s,6.58f,.16f,.23f,Steel,2);
                map.Line(new V(x+5.45f*q,y+5.84f,z+4.97f*s),new V(x+8.79f*q,y+3.37f,z+4.97f*s),.063f,accent);
                map.Box(x+8.72f*q,y+2.89f,z+4.97f*s,.19f,5.78f,.296f,Steel,2);
                // Raised roof trusses, alternating between the different sites.
                if(kind==0){
                    map.Line(new V(x+9.2f*q,y+6.47f,z+s*7.448f),new V(x,y+8.63f,z+s*7.448f),.145f,accent);
                    map.Line(new V(x+8.9f*q,y+6.68f,z+s*7.441f),new V(x,y+6.68f,z+s*7.441f),.077f,Steel);
                    for(int j=0;j<4;j++){
                        float bx=2.14f*j*q;
                        map.Line(new V(x+bx,y+6.68f,z+s*7.441f),new V(x+bx,y+8.51f-.497f*j,z+s*7.441f),.061f,Steel);
                    }
                }
            }
            for(int j=-2;j<=2;j++){
                float px=x+j*1.62f;
                map.Box(px,y+5.941f,z+3.33f*s,.13f,.315f,6.67f,Steel,2);
                map.Box(px,y+5.8f,z+3.33f*s,.278f,.051f,6.67f,gray,2);
            }
            // Flush floor drains and the two overhead inspection lamps.
            for(int q=-1;q<=1;q+=2){
                map.Box(x+2.74f*s,y+.028f,z+3.664f*q,.344f,.009f,5.33f,Steel,2);
                for(int k=0;k<21;k++)map.Box(x+2.74f*s,y+.037f,z+q*(1.14f+k*.25f),.29f,.012f,.136f,ink,2);
            }
            map.Box(x,y+5.64f,z+s*2.18f,2.69f,.13f,.47f,Steel,2);
            map.Box(x,y+5.57f,z+s*2.18f,2.34f,.038f,.32f,0x8ae4eb,4);
            // Roof racks and tall covered service stacks differentiate the site silhouettes.
            if(kind!=0){
                float qx=x+6.46f*s;
                if(kind==1){
                    Tube(new V(qx,y+6.44f,z+2),new V(qx,y+10.8f,z+2),.645f,gray,16);
                    for(int j=0;j<3;j++)Tube(new V(qx,y+8.91f+j*.72f,z+2),new V(qx,y+9.24f+j*.72f,z+2),.667f,rust,16);
                    Tube(new V(qx,y+10.81f,z+2),new V(qx,y+11.04f,z+2),.74f,Steel);
                }else{
                    map.Box(qx,y+7.88f,z,3.06f,2.5f,7.65f,Steel,2);
                    map.Box(qx,y+8.14f,z,3.15f,1.49f,7.77f,teal,3);
                    map.Box(qx,y+9.2f,z,3.62f,.19f,8.24f,accent,2);
                    for(int j=-3;j<=3;j++)map.Box(qx,y+8.14f,z+j,3.2f,1.57f,.11f,ink,2);
                }
            }
        }
        if(kind==0){
            for(int j=-1;j<=1;j+=2){
                V start=new V(x+9.25f*j,y+6.49f,z),ridge=new V(x,y+8.69f,z);
                map.Face((start+ridge)*.5f,(ridge-start)*.5f,V.Z*7.51f,new V(.238f*j,1,0).Unit,Steel,2);
                for(int k=-7;k<=7;k++)map.Line(start+V.Z*k,ridge+V.Z*k,.047f,gray);
            }
        }
    }
}
}
