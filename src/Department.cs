using System;
namespace Forge {
partial class Port {
    void RearBay(Pavilion b){
        // Keep the north door on the centreline clear. The loading bays open on two sides.
        const int steel=0x2c393c,edge=0x8d9795;
        float z=b.D+4.19f;
        int tint=b.paint,n=b.theme;
        V P(float x,float h,float t)=>b.P(x,h,z+t);
        void Box(float x,float y,float t,float w,float h,float d,int color,bool solid=false){
            var pt=P(x,y,t);
            if(solid)Wall(pt.x,pt.y,pt.z,w,h,d,color,2);
            else map.Box(pt.x,pt.y,pt.z,w,h,d,color,2);
        }
        Box(0,.018f,0,12.63f,.021f,6.86f,0x74786c);
        Box(0,3.284f,0,12.24f,.196f,5.81f,tint,true);
        for(int j=-5;j<=5;j++)Box(j*1.079f,3.402f,0,.117f,.093f,5.82f,steel);
        for(int q=-1;q<=1;q+=2){
            Box(0,3.144f,2.83f*q,12.34f,.195f,.189f,steel);
            Box(q*4.3f,.042f,0,3.05f,.018f,5.642f,0x666859);
            Box(q*2.6f,.056f,0,.115f,.011f,5.906f,0xeac578);
            for(int side=-1;side<=1;side+=2){
                float x=q*5.48f,t=side*2.52f;
                Box(x,1.614f,t,.216f,3.23f,.224f,steel,true);
                for(int j=0;j<3;j++)Box(x,.157f+j*.297f,t,.231f,.136f,.23f,0xe3ac3e);
                map.Line(P(x,2.2f,t),P(x-q*.894f,3.11f,t),.087f,edge);
            }
            if((q>0)==(n%2==0)){
                Box(q*4.18f,.595f,-.26f,2.317f,1.19f,3.58f,0x6f7772,true);
                Box(q*4.18f,1.203f,-.26f,2.41f,.098f,3.71f,edge);
                for(int j=-1;j<=1;j++)Box(q*2.98f,.717f,-.25f+j*.865f,.115f,.43f,.56f,steel);
            }else{
                Box(q*4.011f,.951f,.844f,2.012f,1.9f,2.368f,0x796342,true);
                for(int j=-1;j<=1;j+=2)Box(q*4.011f,1.01f,.844f+j*.711f,2.046f,1.974f,.116f,steel);
                Box(q*2.996f,1.361f,.844f,.062f,.322f,.523f,0xdcbf85);
            }
        }
    }
    void RoomKit(Pavilion b,int level,int q,float y,float roomZ,bool supply){
        const int metal=0x495457,trim=0x95a19b,light=0xdadac6;
        float along=b.Upper?-4.41f:-3.679f;
        int n=b.theme,tone=n==0?0x94aea9:n==2?0x415d68:n==1||n==5?0x937559:0x667065;
        V P(float x,float a,float z)=>b.P(x,y+a,roomZ+q*z);
        void B(float x,float h,float z,float w,float height,float d,int col,int material=2){
            V p=P(x,h,z);
            map.Box(p.x,p.y,p.z,w,height,d,col,material);
        }
        float turn=(b.D-Math.Abs(roomZ))-.36f;
        float end=-turn;
        B(along,3.003f,0,.074f,.08f,2*turn+.7f,metal);
        B(along,2.931f,0,.228f,.073f,1.632f,0x364346,2);
        for(int s=-1;s<=1;s+=2){
            float panel=s*turn;
            B(along,2.878f,panel,b.Upper?3.21f:4.82f,.141f,.178f,metal);
            B(along,2.771f,panel,b.Upper?3.2f:4.78f,.083f,.044f,tone);
        }
        // Outward-facing storage and an instrument tray on the inward partition.
        V car=P(along,.557f,end);
        Barrier(car.x,car.y,car.z,2.456f,1.126f,.509f);
        B(along,.557f,end,2.417f,1.091f,.494f,tone);
        B(along,1.119f,end,2.51f,.093f,.662f,trim);
        for(int j=-1;j<2;j++){
            float x=along+.783f*j;
            B(x,.577f,end+.251f,.731f,.911f,.055f,metal);
            for(int k=0;k<3;k++){
                // A recessed front lies against the solid cabinet. Keep
                // its protruding handle but omit the five hidden faces.
                InteriorFace(P(x,.291f+.292f*k,end+.283f),V.X*(.346f*q),V.Y*.1235f,V.Z*q,tone,62);
                B(x,.334f+.292f*k,end+.306f,.265f,.043f,.049f,light);
            }
        }
        B(along-.519f,1.213f,end+.017f,.873f,.094f,.474f,metal);
        B(along-.481f,1.266f,end+.018f,.791f,.047f,.397f,supply?0xbbad74:light);
        for(int i=0;i<4;i++){
            float x=along+.196f+.234f*i,h=.216f+(level+i)%3*.076f;
            B(x,1.168f+h*.5f,end,.16f,h,.177f,n==0?light:n==4?0x7a9148:metal);
            B(x,1.191f+h,end,.156f,.056f,.174f,b.paint);
        }
        B(along,2.028f,end-.197f,1.879f,1.246f,.098f,metal);
        DepartmentPanel(n,supply,P(along,2.029f,end-.139f),V.Z*q,1.794f);
        if(!b.Upper){

            // Supply-room blinds and towel / cable rail above the work area.
            for(int j=0;j<4;j++)B(-4.24f,2.394f-j*.145f,turn+.192f,4.51f,.081f,.197f,trim);
            B(-5.72f,2.769f,0,.063f,.071f,5.937f,tone);
        }
    }
    // Department-specific rooflines and window sun control are built in local space.
    void Department(Pavilion b,bool low){
        const int frame=0x273739,china=0xdfe5d8,pale=0xb2bdb6,stone=0x737c79;
        float w=b.W,d=b.D,h=b.Top;
        int coat=b.paint,n=b.theme;
        V At(float x,float y,float z)=>b.P(x,y,z);
        void B(float x,float y,float z,float width,float high,float deep,int color,int mat=2,bool solid=false){
            var m=At(x,y,z);
            if(solid)Wall(m.x,m.y,m.z,width,high,deep,color,mat);
            else map.Box(m.x,m.y,m.z,width,high,deep,color,mat);
        }
        void Bar(float x,float y,float z,float a,float t,float v,float radius,int color){
            map.Line(At(x,y,z),At(a,t,v),radius,color);
        }
        // The opposite side remains open so the stair landing is visible from the yard.
        for(int side=-1;side<=1;side+=2){
            float z=side*(d+.31f),ax=side*(w+.23f);
            for(int level=b.First;level<b.floors;level++){
                float y=level*Pavilion.Rise;
                if(n==0||n==4){
                    B(0,y+2.88f,z,w*2+.88f,.227f,1.45f,china,2,true);
                    B(ax,y+2.88f,0,1.08f,.24f,d*2+.71f,n==0?china:0x607d62,2,true);
                    for(int q=-1;q<=1;q+=2)
                        B(q*w*.62f,y+2.756f,z+side*.58f,w*.56f,.059f,.097f,frame);
                }else if(n==2){
                    for(int q=-1;q<=1;q+=2){
                        B(q*w*.61f,y+.574f,z,w*.77f,.942f,.205f,0x1f4256);
                        for(int k=0;k<4;k++)
                            B(q*(1.86f+(w-2)*k/3),y+1.622f,z,.151f,3.18f,.84f,0xa6b3b8);
                    }
                    if(level>0)B(ax,y+.56f,0,.225f,.955f,d*2,0x203c49);
                }else if(n==1||n==3){
                    float edge=(n==1?1:-1);
                    for(int q=-1;q<=1;q+=2)Bar(edge*1.72f,y+1.83f+q*1.235f,z+side*.086f,edge*(w-.16f),y+1.83f-q*1.235f,z+side*.086f,.105f,frame);
                    B(ax,y+2.649f,0,.667f,.135f,d*2+.71f,n==1?coat:stone);
                }else{
                    for(int q=-1;q<=1;q+=2){
                        B(q*w*.61f,y+2.58f,z,w*.77f,.1f,1.39f,0x806244);
                        B(q*w*.61f,y+2.517f,z+side*.663f,w*.77f,.157f,.108f,frame);
                        B(q*w*.61f,y+.548f,z,w*.77f,.724f,.121f,0x886c51,8);
                    }
                }
            }
            if(n==0){
                B(0,h-1.27f,z,3.17f,3.03f,.18f,coat);
                B(0,h-1.27f,z+side*.109f,2.23f,.656f,.093f,china,4);
                B(0,h-1.27f,z+side*.113f,.656f,2.23f,.094f,china,4);
            }
            if(n==1||n==5){
                for(int j=-1;j<=1;j++){
                    float a=j*(d-.41f);
                    B(side*(w+.062f),h*.5f+1.62f*b.First,a,.32f,h-3.22f*b.First,.42f,n==1?coat:0x83674e,2,true);
                    B(ax,h-1.183f,a,.431f,.155f,.52f,frame);
                }
            }
        }
        if(n==0){
            // Corner stair core and backlit ambulance entrance.
            B(-w+1.61f,h+.865f,d-2.61f,3.17f,1.55f,4.67f,china,2,true);
            B(-w+1.61f,h+1.678f,d-2.61f,3.62f,.177f,5.07f,frame);
            if(b.Upper)return;
            B(0,2.779f,-d-1.48f,6.87f,.21f,2.94f,coat,2,true);
            for(int j=-1;j<2;j+=2)B(j*2.52f,2.635f,-d-1.46f,.135f,.084f,2.282f,0xffefda,4);
        }else if(n==1){
            float t=h+(low?.52f:1.996f);
            for(int j=-1;j<=1;j+=2){
                B(j*(w-.72f),(t+h)*.5f,0,.371f,t-h,1.298f,0xb87929);
                B(j*(w-.72f),t,0,.527f,.518f,d*1.81f,frame);
            }
            B(0,t+.157f,-d*.65f,w*2,.539f,1.25f,0xe69c37);
            for(int j=-3;j<=3;j++)B(j*1.134f,t+.157f,-d*.65f-.63f,.41f,.328f,.046f,frame);
        }else if(n==2&&!low){
            for(int s=-1;s<=1;s+=2){
                float x=s==1?2.81f:-3.1f,z=s*3.99f;
                for(int j=0;j<5;j++){
                    float y=h+1+j*.968f;
                    B(x,y,z,.163f,1.006f,.163f,j%2==0?china:0xab4239);
                    if(j>1)B(x+.192f,y,z,.706f,.089f,.088f,frame);
                }
                B(x,h+5.56f,z,.202f,.146f,.205f,0xff6447,4);
                Bar(x,h+3.15f,z,x+1.45f,h+.23f,z+1.65f,.026f,frame);
                Bar(x,h+3.15f,z,x-1.45f,h+.23f,z-1.65f,.026f,frame);
                B(x+.598f,h+4.451f,z,.255f,2.03f,.49f,pale);
            }
        }else if(n==3&&!low){
            for(int q=-1;q<=1;q+=2){
                float x=w-1.46f,z=q*2.47f;
                for(int j=0;j<4;j++){
                    float y=h+j*.97f;
                    Bar(x,y,z,x,y+.97f,z,.561f,j%2==0?stone:0x963e2f);
                    B(x,y+.94f,z,1.24f,.152f,1.24f,pale);
                }
                B(x,h+3.956f,z,.884f,.054f,.884f,frame);
            }
        }else if(n==4||n==5){
            float rise=low?.7f:n==4?1.98f:2.71f;
            float span=w+.72f;
            for(int s=-1;s<=1;s+=2){
                V slope=new V(b.sign*s*span/2,-rise*.5f,0);
                map.Block(At(s*span/2,h+.36f+rise*.5f,0),slope,V.Y*.091f,V.Z*(d+.89f),n==4?0x497979:0x6d6950,n==4?3:8);
                for(int j=-5;j<=5;j++){
                    float z=j*(d+.81f)/5;
                    Bar(0,h+.51f+rise,z,s*span,h+.51f,z,.079f,n==4?pale:frame);
                }
                for(int k=0;k<2;k++){
                    float z=k==0?d+.04f:-d-.04f;
                    var a=At(0,h+.308f,z);var v=At(s*span,h+.308f,z);
                    map.Tri(a,v,At(0,h+.308f+rise,z),V.Z*(k==0?1:-1),n==4?0x376265:0x806345,2);
                }
            }
            B(0,h+.55f+rise,0,.24f,.188f,2*d+1.96f,frame);
        }
    }
}
}
