using System;

namespace Forge {
// Built once per department. Local -Z faces the operator, +X faces the window.
// Heavy housings and collision stay in the permanent HallDesk mesh.
static class DeskKit {
    static readonly Vertex[][] parts={Build(0),Build(1),Build(2),Build(3),Build(4),Build(5)};
    public static Vertex[] For(int type)=>parts[type];
    static Vertex[] Build(int kind){
        var m=new Mesh();
        const int iron=0x425359,black=0x172325,alloy=0x95a6a8,bright=0xc6ccbf,ivory=0xeee9d5;
        const int mint=0x66efda,signal=0xeb6947,gold=0xe4b94e;
        int color=new[]{0xa54a46,0xe69b49,0x4abec7,0xe7b046,0x4f9369,0xa48761}[kind];
        void B(float x,float y,float z,float w,float h,float d,int c,int mat=2)=>m.Box(x,y,z,w,h,d,c,mat);
        float Sin(float a)=>(float)Math.Sin(a);
        float Cos(float a)=>(float)Math.Cos(a);
        void Tube(V a,V b,float r,int c,int sides=10,int mat=2,float tip=0){
            if(tip==0)tip=r;
            V axis=(b-a).Unit;
            V x=V.Cross(Math.Abs(axis.y)<.98f?V.Y:V.X,axis).Unit,y=V.Cross(axis,x);
            V last=x;
            for(int k=1;k<=sides;k++){
                float t=k*6.2831853f/sides;
                V cur=x*Cos(t)+y*Sin(t),norm=((last+cur).Unit+axis*((r-tip)/(b-a).Length)).Unit;
                m.Tri(a+last*r,b+last*tip,b+cur*tip,norm,c,mat);
                m.Tri(a+last*r,a+cur*r,b+cur*tip,norm,c,mat);
                m.Tri(a,a+last*r,a+cur*r,axis*-1,c,mat);
                m.Tri(b,b+last*tip,b+cur*tip,axis,c,mat);
                last=cur;
            }
        }
        void Wire(V a,V middle,V b,int c,float radius=.009f,int steps=9){
            V last=a;
            for(int i=1;i<=steps;i++){
                float t=i/(float)steps,s=1-t;
                V next=a*(s*s)+middle*(2*s*t)+b*(t*t);
                V ext=(next-last).Unit*(radius*.4f);
                m.Line(last-ext,next+ext,radius,c);
                last=next;
            }
        }
        void Knob(float x,float y,float z,float r,int c){
            V p=new V(x,y,z);
            Tube(p,p-V.Z*.019f,r*1.38f,black,12);
            Tube(p-V.Z*.019f,p-V.Z*.056f,r,c,12);
            B(x,y+r*.41f,z-.058f,r*.24f,r*.67f,.006f,ivory);
        }
        for(int i=-1;i<=1;i++){
            float x=1.167f*i;
            for(int s=-1;s<=1;s+=2){
                B(x+s*.155f,.864f,-.813f,.038f,.035f,.047f,iron);
                B(x+s*.476f,.614f,-.8f,.051f,.51f,.018f,iron);
                for(int t=-1;t<=1;t+=2)
                    m.Disc(new V(x+s*.476f,.614f+t*.213f,-.812f),V.Z*-1,.012f,bright,2,7);
            }
            B(x,.881f,-.839f,.351f,.009f,.023f,bright);
            if(i==0)continue;
            B(x,.447f,-.797f,.494f,.138f,.013f,iron);
            for(int k=-4;k<=4;k++)B(x+k*.051f,.447f,-.809f,.023f,.105f,.018f,black);
            Knob(x+.307f,.849f,-.793f,.022f,alloy);
        }
        B(0,1.028f,-.753f,3.579f,.041f,.095f,black);
        B(0,1.076f,-.817f,3.626f,.019f,.009f,alloy);
        // Recessed rim and louvres on the luminaire, plus protected end stops.
        B(0,3.413f,-.702f,3.781f,.078f,.092f,black);
        for(int i=-4;i<=4;i++)
            B(i*.399f,3.392f,-.195f,.022f,.032f,.896f,iron);
        for(int j=-1;j<=1;j+=2){
            B(j*1.818f,3.412f,-.195f,.096f,.076f,1.061f,alloy);
            B(j*1.792f,1.13f,-.822f,.118f,.121f,.069f,iron);
            B(j*1.793f,1.13f,-.865f,.064f,.045f,.024f,ivory);
        }
        if(kind==0){
            // Pump dispenser, sample rack and queue ticket printer.
            B(.848f,1.151f,-.513f,.535f,.031f,.224f,iron);
            B(.848f,1.244f,-.513f,.529f,.019f,.188f,alloy);
            for(int i=0;i<5;i++){
                float x=.648f+.099f*i;
                V p=new V(x,1.169f,-.513f);
                Tube(p,p+V.Y*.165f,.032f,0x8eaca9,8);
                Tube(p+V.Y*.164f,p+V.Y*.197f,.039f,i<3?signal:0x4389b9,8);
                B(x,1.291f,-.546f,.046f,.048f,.007f,ivory);
            }
            B(.214f,1.237f,-.537f,.201f,.203f,.172f,0x83b5af);
            Tube(new V(.214f,1.331f,-.537f),new V(.214f,1.39f,-.537f),.085f,ivory,10,2,.039f);
            B(.214f,1.423f,-.537f,.042f,.071f,.036f,iron);
            B(.177f,1.46f,-.536f,.161f,.026f,.048f,ivory);
            B(.214f,1.238f,-.627f,.139f,.098f,.011f,ivory);
            B(.214f,1.238f,-.635f,.025f,.084f,.008f,signal);
            B(.214f,1.238f,-.635f,.085f,.024f,.009f,signal);
            B(-.602f,1.202f,-.534f,.489f,.132f,.307f,iron);
            B(-.602f,1.282f,-.534f,.479f,.039f,.294f,bright);
            B(-.572f,1.305f,-.55f,.247f,.015f,.038f,black);
            m.Block(new V(-.572f,1.353f,-.52f),V.X*.096f,new V(0,.047f,.023f),new V(0,-.002f,.004f),ivory,8);
            B(-.736f,1.229f,-.693f,.08f,.022f,.011f,mint,4);
            Wire(new V(-.418f,1.21f,-.498f),new V(-.169f,1.035f,-.453f),new V(-.263f,1.469f,-.225f),black);
            for(int s=-1;s<=1;s+=2){
                B(s*1.479f,3.015f,.327f,.584f,.055f,.756f,iron);
                for(int i=0;i<5;i++){
                    float h=1.362f+.317f*i;
                    B(s*1.479f,h+.022f,-.135f,.183f,.012f,.029f,bright);
                    B(s*1.642f,h+.03f,-.112f,.049f,.151f,.017f,i==2?ivory:color);
                    B(s*1.479f,h-.083f,-.113f,.124f,.041f,.019f,ivory);
                }
            }
        }else if(kind==1){
            // Package restraint straps, roller bearings, scanner and belt controls.
            for(int i=0;i<2;i++){
                float x=-1.018f+1.318f*i,h=.657f+.223f*i;
                B(x,1.439f,0,1.074f,.054f,1.069f,0x6c5138);
                B(x-.253f,1.317f+h*.5f,0,.063f,h+.018f,1.078f,0xc09a56);
                B(x-.253f,1.521f,-.545f,.094f,.089f,.021f,iron);
                B(x-.253f,1.521f,-.558f,.066f,.046f,.013f,bright);
                for(int k=-1;k<=1;k++)
                    B(x+.242f,1.753f+k*.024f,-.561f,.19f-.044f*k,.009f,.009f,black);
            }
            for(int k=-8;k<=8;k++)
                m.Disc(new V(.207f*k,1.226f,-.775f),V.Z*-1,.031f,iron,2,8);
            B(.964f,2.68f,-.713f,.173f,.109f,.013f,black);
            for(int k=-1;k<=1;k++)
                m.Line(new V(.945f+.055f*k,2.635f,-.723f),new V(.981f+.055f*k,2.723f,-.723f),.011f,gold);
            B(.964f,2.577f,0,.143f,.077f,.879f,iron);
            B(.964f,2.533f,0,.073f,.014f,.719f,0xe54a3b,4);
            B(.968f,2.028f,-.722f,.151f,.478f,.057f,black);
            for(int k=0;k<5;k++)B(.968f,1.86f+.081f*k,-.757f,.072f,.041f,.02f,k==3?signal:gold,4);
            Knob(1.528f,1.496f,-.622f,.073f,signal);
            B(1.302f,1.52f,-.625f,.152f,.082f,.021f,black);
            B(1.302f,1.521f,-.641f,.106f,.044f,.012f,mint,4);
            Wire(new V(1.427f,1.646f,-.309f),new V(1.71f,1.763f,.07f),new V(1.448f,2.478f,.186f),black,.017f);
            Wire(new V(1.421f,1.571f,-.207f),new V(1.093f,1.595f,-.193f),new V(.968f,1.756f,-.62f),gold,.012f);
        }else if(kind==2||kind==3){
            for(int k=-1;k<=1;k++){
                float u=k*.737f-.413f;
                V dial=new V(u,1.541f,-.087f);
                m.Disc(dial,V.Z*-1,.211f,black,2,24,.165f);
                m.Disc(dial-V.Z*.005f,V.Z*-1,.199f,alloy,2,24,.173f);
                m.Disc(dial-V.Z*.023f,V.Z*-1,.022f,iron,2,10);
                for(int j=-10;j<=10;j++){
                    V dir=new V(Sin(.215f*j),Cos(.215f*j),0),basePt=dial-V.Z*.008f;
                    m.Line(basePt+dir*(j%5==0?.104f:.129f),basePt+dir*.152f,j%5==0?.006f:.003f,j>=7?signal:iron);
                }
                B(u,1.459f,-.089f,.097f,.029f,.006f,iron);
                B(u,1.271f,-.541f,.535f,.018f,.027f,black);
                for(int j=-2;j<=2;j++){
                    B(u+.11f*j,1.245f,-.632f,.068f,.017f,.012f,bright);
                    B(u+.11f*j,1.332f,-.437f,.059f,.008f,.051f,j==2?mint:iron,j==2?4:2);
                }
            }
            for(int k=0;k<8;k++){
                float y=1.34f+.233f*k;
                B(1.536f,y,-.052f,.039f,.138f,.062f,alloy);
                if(kind==2&&k==0)continue;
                for(int j=0;j<4;j++){
                    V jack=new V(1.216f+j*.036f,y,-.025f);
                    m.Disc(jack,V.Z*-1,.014f,black,2,7);
                }
                if(kind==2){
                    if(k==1)continue;
                    Wire(new V(1.223f,y,-.023f),new V(1.54f,y-.254f,-.481f),new V(1.315f,y-.233f,-.024f),k%2==0?gold:color,.011f);
                }else{
                    for(int j=0;j<3;j++)B(1.022f+j*.082f,y,-.064f,.045f,.051f,.038f,(k+j)%5==0?signal:ivory);
                }
            }
            if(kind==2){
                B(1.191f,1.312f,-.642f,.605f,.274f,.015f,black);
                B(1.107f,1.344f,-.657f,.296f,.091f,.023f,0x448883,4);
                for(int i=0;i<8;i++)B(.984f+.035f*i,1.252f,-.678f,.022f,.037f,.036f,i==0?gold:alloy);
                Knob(1.391f,1.313f,-.654f,.068f,iron);
                Tube(new V(1.472f,1.481f,-.241f),new V(1.472f,1.872f,-.241f),.018f,black,8);
                Tube(new V(1.472f,1.864f,-.241f),new V(1.472f,2.184f,-.241f),.008f,alloy,7);
                B(1.124f,1.553f,-.392f,.355f,.115f,.134f,black);
                for(int j=-1;j<=1;j+=2)B(1.123f+.185f*j,1.556f,-.393f,.119f,.123f,.19f,iron);
                Wire(new V(.875f,1.55f,-.451f),new V(.654f,1.197f,-.731f),new V(.931f,1.256f,-.64f),black,.014f);
            }else{
                Knob(1.423f,1.304f,-.635f,.072f,signal);
                for(int j=-1;j<=1;j+=2){
                    float x=1.227f+.117f*j;
                    Tube(new V(x,1.492f,-.461f),new V(x,1.767f,-.303f),.024f,iron,8);
                }
                Tube(new V(1.072f,1.767f,-.303f),new V(1.382f,1.767f,-.303f),.044f,signal,10);
            }
        }else if(kind==4){
            // Manifold, drippers, hanging branch feeds and a common shutoff wheel.
            for(int j=0;j<3;j++){
                float y=1.232f+.719f*j;
                Tube(new V(-1.67f,y+.522f,-.279f),new V(1.64f,y+.522f,-.279f),.019f,iron,8);
                for(int i=-4;i<=4;i++){
                    float x=.365f*i;
                    B(x,y+.455f,-.279f,.028f,.134f,.032f,black);
                    B(x,y+.391f,-.279f,.049f,.048f,.052f,gold);
                    B(x,y+.09f,-.446f,.276f,.041f,.049f,0x844f3b);
                    if((i+j)%3==0){
                        B(x,y+.148f,-.441f,.017f,.104f,.015f,bright);
                        B(x,y+.219f,-.444f,.137f,.09f,.012f,ivory);
                        B(x,y+.224f,-.454f,.108f,.014f,.009f,color);
                    }
                    V basePt=new V(x,y+.093f,.133f*(i%2));
                    for(int k=0;k<4;k++){
                        float phi=k*1.571f+.48f*i+.84f*j;
                        V dir=new V(Sin(phi),0,Cos(phi)),side=V.Cross(dir,V.Y)*.048f;
                        V mid=basePt+dir*.113f+V.Y*(.13f+.021f*k),tip=basePt+dir*.221f+V.Y*(.149f+.035f*k);
                        V spine=mid+V.Y*.043f;
                        int c=k%2==0?0x729440:0x517231;
                        for(int h=-1;h<=1;h+=2){
                            V n=(V.Y+side*(h*11)-dir*.54f).Unit;
                            m.Tri(basePt,mid+side*h,spine,n,c,2);
                            m.Tri(spine,mid+side*h,tip,n,c,2);
                        }
                    }
                }
                B(0,y,-.557f,3.348f,.04f,.024f,0xb7845d);
                B(-1.671f,y+.523f,-.456f,.071f,.074f,.423f,alloy);
            }
            Tube(new V(-1.671f,1.161f,-.646f),new V(-1.671f,3.246f,-.646f),.034f,iron,9);
            Tube(new V(-1.671f,3.24f,-.646f),new V(-1.671f,3.24f,-.324f),.033f,iron,9);
            Tube(new V(-1.671f,1.553f,-.633f),new V(-1.671f,1.553f,-.725f),.041f,alloy,9);
            V pivot=new V(-1.671f,1.553f,-.733f);
            m.Disc(pivot,V.Z*-1,.124f,signal,2,18,.103f);
            for(int t=-1;t<=1;t++)m.Line(pivot,pivot+new V(Sin(t*2.094f),Cos(t*2.094f),0)*.111f,.011f,signal);
        }else{
            // Core tray: separate cut samples, ID tabs, scales and a survey telescope.
            B(-.63f,1.189f,-.333f,.896f,.039f,.594f,iron);
            for(int k=-1;k<=1;k++){
                float z=-.333f+.181f*k;
                B(-.63f,1.232f,z-.09f,.887f,.068f,.023f,alloy);
                int c=k==0?0x916b51:k<0?0xb6aa8d:0x75807c;
                for(int j=0;j<3;j++){
                    float x=-1.037f+j*.243f;
                    Tube(new V(x,1.276f,z),new V(x+.232f,1.276f,z),.067f,c,10,8);
                    B(x+.082f,1.344f,z,.041f,.009f,.071f,ivory);
                }
                B(-.244f,1.221f,z,.094f,.019f,.129f,bright);
            }
            for(int k=0;k<5;k++){
                float h=2.14f+.303f*k;
                B(1.284f,h+.105f,-.059f,.692f,.036f,.028f,iron);
                B(1.499f,h,-.073f,.102f,.05f,.027f,black);
                B(1.031f,h,-.073f,.102f,.05f,.027f,black);
                B(1.264f,h+.019f,-.091f,.174f,.009f,.008f,black);
            }
            for(int k=0;k<3;k++){
                V roll=new V(-1.31f,1.211f+k*.119f,-.499f);
                m.Disc(roll,V.Z*-1,.037f,iron,2,12);
                m.Disc(roll,V.Z*-1,.059f,0xa79678,2,14,.046f);
            }
            m.Line(new V(.98f,1.773f,-.452f),new V(1.001f,1.168f,-.136f),.028f,iron);
            Tube(new V(.98f,1.941f,-.244f),new V(.98f,1.941f,-.647f),.093f,iron,14);
            Tube(new V(.98f,1.941f,-.584f),new V(.98f,1.941f,-.704f),.124f,alloy,14);
            m.Disc(new V(.98f,1.941f,-.709f),V.Z*-1,.104f,black,2,18);
            m.Disc(new V(.98f,1.941f,-.711f),V.Z*-1,.073f,0x27444c,3,18);
            Knob(.826f,1.835f,-.558f,.038f,gold);
            Knob(1.148f,1.835f,-.558f,.038f,alloy);
        }
        Array.Resize(ref m.v,m.count);
        return m.v;
    }
}
}
