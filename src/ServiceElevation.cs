using System;
namespace Forge {
partial class Port {
    // Relative to the service building. Positive U always points towards the main hall.
    void ServiceElevation(float x,float z,int side,int kind,float roof,int paint){
        const int dark=0x223035, bone=0xe0dac5, zinc=0xa6aba2;
        V P(float u,float h,float v)=>new V(x+u*side,h,z+v);
        void B(float u,float h,float v,float w,float height,float depth,int color,int mat=2){
            map.Box(x+u*side,h,z+v,w,height,depth,color,mat);
        }
        void Bar(V a,V b,float radius,int color)=>map.Line(a,b,radius,color);
        float span=kind==1?4.69f:kind==4?4.32f:kind==5?3.92f:kind==0?3.46f:2.23f;
        float reach=kind==1?2.02f:kind==5?1.82f:kind==2?.82f:1.29f;
        int canopy=kind==5?0xb09a61:kind==0?0xe1ddcd:paint;
        float height=kind==1?3.56f:kind==4?3.34f:3.09f;
        float y=height-.24f;
        // Cantilevered entry. One walkable/camera-blocking envelope beneath the roof skin.
        Barrier(x+side*(4+reach*.5f),height-.123f,z,reach,.24f,span*2);
        V r=P(4,height,0),e=P(4+reach,y,0);
        V tilt=new V(.24f*side,reach,0).Unit;
        map.Block((r+e)*.5f,(e-r)*.5f,tilt*.052f,V.Z*span,canopy,kind==4?3:kind==5?8:2);
        B(4+reach,y-.016f,0,.117f,.206f,span*2+.14f,kind==0?paint:dark);
        B(4+reach+.061f,y+.048f,0,.031f,.066f,span*2+.14f,canopy);
        B(4.073f,height-.21f,0,.156f,.244f,span*2,dark);
        B(4+reach,y+.481f,0,.105f,.892f,2.85f,dark);
        Sign(kind+16,P(4+reach+.067f,y+.478f,0),V.X*side,2.68f,.821f);
        B(4+reach*.61f,y-.043f,0,.13f,.07f,1.68f,0xffe9bd,4);
        for(int s=-1;s<=1;s+=2){
            float v=(span-.124f)*s;
            Bar(P(4.08f,height-.73f,v),P(3.92f+reach,y-.134f,v),.045f,dark);
            Bar(P(3.97f,height-.095f,v),P(4+reach,y-.106f,v),.058f,zinc);
            B(4.04f,height-.41f,v,.11f,.78f,.122f,dark);
            B(4.02f,roof-.223f,s*3.18f,.13f,.19f,3.54f,canopy);
            for(int j=0;j<=3;j++){
                float a=(.12f+j*.317f)*s*span;
                Bar(r+V.Z*a+V.Y*.061f,e+V.Z*a+V.Y*.061f,.026f,kind==5?dark:zinc);
            }
            for(int j=-1;j<=1;j+=2){
                B(s*4.008f,1.998f,3.16f*j,.064f,.056f,3.43f,dark);
                B(s*4.044f,2.489f,3.16f*j,.184f,.089f,3.47f,Steel);
                B(s*3.744f,1.776f,1.58f*j,.099f,3.41f,.143f,Steel);
            }
            B(4.085f,1.366f,1.39f*s,.063f,.358f,.144f,paint);
            B(4.12f,1.38f,1.39f*s,.021f,.168f,.086f,0x95f3d2,4);
            B(3.657f,1.478f,s*5.128f,.133f,2.967f,.117f,zinc);
            for(int n=0;n<3;n++)B(3.657f,.319f+n*1.19f,s*5.128f,.189f,.083f,.168f,dark);
            B(3.657f,3.11f,s*5.128f,.164f,.31f,.151f,paint);
            B(.193f,1.485f,s*5.061f,.736f,.945f,.128f,Steel);
            B(.193f,1.481f,s*5.139f,.628f,.78f,.045f,zinc);
            for(int n=0;n<3;n++)B(.193f,1.314f+n*.083f,s*5.17f,.425f,.029f,.021f,dark);
            B(.193f,1.747f,s*5.169f,.452f,.083f,.022f,paint);
            B(-1.35f,.433f,s*5.056f,4.176f,.685f,.078f,0x545d5b);
            if(kind==4||kind==5){
                for(int j=-1;j<=1;j+=2)Bar(P(3.94f*j,roof+.052f,s*5.236f),P(0,roof+1.512f,s*5.236f),.082f,Steel);
                B(0,roof+.632f,5.228f*s,.096f,1.355f,.089f,dark);
                for(int j=0;j<3;j++)B(0,roof+.292f+.201f*j,5.302f*s,3.78f-.72f*j,.104f,.094f,paint);
            }
        }
        // Each trade has a different skyline visible from adjoining roads.
        if(kind==0){
            B(3.796f,roof+.478f,0,.305f,1.688f,1.55f,0xf4e8d6);
            B(3.966f,roof+.524f,0,.056f,1.231f,.422f,paint);
            B(3.966f,roof+.524f,0,.056f,.422f,1.227f,paint);
            for(int j=-1;j<=1;j+=2)B(3.534f,roof+.382f,.571f*j,.21f,.902f,.122f,dark);
        }else if(kind==1){
            for(int s=-1;s<=1;s+=2){
                B(3.09f,roof+.59f,s*3.85f,.165f,1.12f,.151f,paint);
                B(3.09f,roof+1.168f,s*3.85f,.337f,.129f,.372f,dark);
                B(3.09f,roof+1.322f,s*3.85f,.215f,.243f,.22f,0xffb84e,4);
                Bar(P(3.09f,roof+.19f,s*2.63f),P(3.09f,roof+1.026f,s*3.85f),.052f,dark);
            }
            B(3.09f,roof+1.02f,0,.137f,.156f,7.69f,paint);
            B(3.09f,roof+.56f,0,.091f,.081f,7.69f,paint);
        }else if(kind==2){
            V mast=P(1.12f,roof+.12f,-.29f);
            Tube(mast,mast+V.Y*4.23f,.081f,zinc,7);
            for(int s=-1;s<=1;s+=2){
                Bar(mast+V.Z*(s*2.54f),mast+V.Y*3.428f,.027f,Steel);
                B(1.12f,roof+2.68f,-.29f+s*.691f,.247f,1.982f,.251f,bone);
            }
            B(1.12f,roof+2.91f,-.29f,.164f,.14f,1.492f,dark);
            B(1.12f,roof+4.37f,-.29f,.174f,.206f,.174f,0xff7656,4);
            for(int j=0;j<2;j++){
                V o=P(1.52f,roof+1.136f,1.72f-j*3.96f),axis=new V(.891f*side,.447f,.13f).Unit;
                Tube(o-V.Y*1.036f,o,.09f,dark,6);
                map.Disc(o,axis,.788f,bone,2,16);
                map.Disc(o+axis*.025f,axis,.814f,Steel,2,16,.729f);
                Tube(o,o+axis*.562f,.066f,paint,7);
            }
        }else if(kind==3){
            for(int j=-1;j<=1;j+=2){
                V a=P(1.954f,roof+.373f,j*2.183f),b=P(1.954f,roof+2.12f,j*2.183f);
                Tube(a-V.Y*.253f,b,.713f,0x858b83,14);
                Tube(a+V.Y*1.048f,a+V.Y*1.38f,.73f,paint,14);
                Tube(b-V.Y*.053f,b+V.Y*.087f,.828f,Steel,14);
                Tube(b,b+V.Y*.305f,.528f,ink,10);
                for(int k=0;k<3;k++)B(4.053f,3.229f+.146f*k,3.208f*j,.197f,.088f,3.17f,zinc);
            }
        }else if(kind==4){
            for(int s=-1;s<=1;s+=2){
                V a=P(s*1.364f,roof+1.18f,0),b=P(0,roof+2.043f,0);
                map.Block((a+b)*.5f,(b-a)*.5f,new V(s*side*.022f,.036f,0),V.Z*4.35f,0x689087,3);
                for(int j=-4;j<=4;j+=2){
                    Bar(a+V.Z*j,b+V.Z*j,.059f,bone);
                    Bar(a+V.Z*j,a+V.Z*j-V.Y*.329f,.049f,dark);
                }
            }
        }else{
            for(int s=-1;s<=1;s+=2){
                B(3.982f,roof-.184f,4.973f*s,.169f,.203f,.162f,dark);
                Bar(P(3.982f,roof-.18f,4.973f*s),P(4+reach,y,span*.89f*s),.019f,ink);
            }
            Tube(P(3.66f,roof+.18f,-2.11f),P(3.66f,roof+2.267f,-2.11f),.137f,0x6a5850,9);
            Tube(P(3.66f,roof+2.226f,-2.11f),P(3.66f,roof+2.344f,-2.11f),.331f,Steel,9);
        }
    }
}
}
