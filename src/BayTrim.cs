using System;
namespace Forge {
partial struct WindowBay {
    // A work island has a different axis from the window wall. Positive X
    // here runs along the bed, positive Z points toward the room entrance.
    static readonly Vertex[][] islandMeshes=new Vertex[12][];
    public Vertex[] Gear {
        get{
            int key=code*2+(supply?1:0);
            return islandMeshes[key]??(islandMeshes[key]=BuildIsland(code,supply));
        }
    }
    static Vertex[] BuildIsland(int kind,bool stocked){
        var m=new Mesh();
        const int ink=0x1d2b30,rim=0xb0bbb5,metal=0x62777b,amber=0xe9a94b,
            jade=0x65dfbe,pale=0xdedbc3,red=0xbd4331,blue=0x386077;
        V P(float x,float y,float z)=>new V(x,y,z);
        void Box(float x,float y,float z,float w,float h,float d,int c,int mat=2)=>m.Box(x,y,z,w,h,d,c,mat);
        void Surface(V a,V u,V v,V n,int c,int mat){
            int first=m.count;
            m.Face(a,u,v,n,c,mat);
            for(int i=first;i<m.count;i++){
                V d=m.v[i].p-a;
                m.v[i].u=.5f+.5f*V.Dot(d,u)/V.Dot(u,u);
                m.v[i].v=.5f+.5f*V.Dot(d,v)/V.Dot(v,v);
            }
        }
        void Cable(V a,V b,float drop,float bulge,float size,int c){
            V last=a;
            for(int i=1;i<=12;i++){
                float t=i/12f;
                V p=a+(b-a)*t+(V.Z*bulge-V.Y*drop)*(4*t*(1-t));
                m.Line(last,p,size,c,8);last=p;
            }
        }
        float flip=stocked?-1:1;
        if(kind==0){
            // An articulated patient monitor and the bedside call panel.
            m.Line(P(-1.134f,.905f,.476f),P(-1.134f,1.314f,.476f),.025f,rim);
            m.Line(P(-1.134f,1.293f,.476f),P(-.932f,1.293f,.476f),.022f,metal);
            Box(-.932f,1.397f,.476f,.428f,.301f,.086f,0xb5cac8);
            Box(-.932f,1.412f,.523f,.393f,.235f,.021f,ink);
            Surface(P(-.932f,1.412f,.535f),V.X*.18f,V.Y*.106f,V.Z,0x3d7b85,56);
            for(int i=0;i<4;i++)Box(-1.078f+.042f*i,1.271f,.524f,.026f,.014f,.013f,i==1?red:ink);
            Cable(P(-.73f,1.365f,.489f),P(-.244f,.89f,.582f),.228f,.05f,.0065f,ink);
            Box(.292f,.777f,.636f,.388f,.159f,.049f,pale);
            for(int j=-1;j<=1;j++)m.Disc(P(.292f+.101f*j,.777f,.664f),V.Z,.035f,j==0?red:blue,2,10);
            for(int k=-1;k<=1;k+=2){
                Box(k*.901f,.217f,.493f,.197f,.042f,.138f,metal);
                Box(k*.901f+.069f,.178f,.548f,.074f,.023f,.045f,red);
                m.Disc(P(.904f*k,.109f,.536f),V.Z,.029f,ink,8,12);
            }
        }else if(kind==1){
            // Bent steel corner guards, ratchets and folded parcel documents.
            for(int j=0;j<3;j++){
                float y=.199f+.42f*j;
                for(int s=-1;s<=1;s+=2){
                    Box(1.091f*s,y,.679f,.136f,.345f,.023f,metal);
                    Box(1.151f*s,y,.604f,.026f,.319f,.147f,metal);
                    for(int k=-1;k<=1;k+=2)m.Disc(P(1.091f*s,y+.1f*k,.693f),V.Z,.02f,rim,2,8);
                    Box(.794f*s,y-.046f,.699f,.123f,.088f,.032f,rim);
                    Box(.794f*s,y-.048f,.716f,.074f,.044f,.013f,ink);
                }
                Box(.021f,y+.139f,.678f,1.474f,.011f,.013f,0x5a412d,8);
            }
            Box(0,1.229f,0,2.281f,.009f,.076f,0xbfa579);
            for(int k=0;k<(stocked?2:1);k++){
                var u=P(.993f,0,-.121f+k*.224f).Unit;
                var v=V.Cross(u,V.Y);
                V a=P(.169f-.131f*k,1.242f+.011f*k,.185f+.034f*k);
                m.Block(a,u*.303f,V.Y*.004f,v*.201f,k==0?0x8d663e:pale,8);
                Surface(a+V.Y*.005f,u*.272f,v*.175f,V.Y,pale,67);
            }
        }else if(kind==2){
            // Each station has cabling, a pointing device and a real key bed.
            for(int i=-1;i<=1;i++){
                float x=i*.735f;
                Box(x,.995f,-.177f,.217f,.072f,.087f,metal);
                Box(x,1.071f,-.173f,.074f,.012f,.021f,i==1?amber:jade,4);
                for(int j=0;j<3;j++){
                    for(int k=-5;k<=5;k++){
                        Box(x+.0352f*k+.004f*j,.996f,.209f+.073f*j,.031f,.019f,.047f,
                            k==5&&j==1?0x557c84:ink,8);
                    }
                }
                Box(x,.984f,.404f,.183f,.028f,.044f,ink,8);
                float mouse=x+.288f;
                Box(mouse,.913f,.238f,.175f,.013f,.257f,0x31464f,8);
                Box(mouse,.942f,.258f,.091f,.052f,.145f,ink);
                Box(mouse,.972f,.234f,.012f,.021f,.044f,metal);
                Cable(P(mouse,.945f,.187f),P(x+.105f,.981f,-.149f),.012f,-.048f,.004f,ink);
                Cable(P(x-.136f,1.074f,-.251f),P(x-.157f,.922f,-.606f),.024f,0,.009f,ink);
            }
            Box(.635f,.407f,.191f,.469f,.67f,.655f,ink);
            Surface(P(.635f,.479f,.522f),V.X*.207f,V.Y*.231f,V.Z,metal,64);
            Box(.635f,.049f,.186f,.497f,.098f,.69f,metal);
            Cable(P(.64f,.498f,-.139f),P(-.631f,.732f,-.451f),.228f,-.03f,.015f,ink);
        }else if(kind==3){
            // Generator service face. A rotary gauge and insulated leads
            // make the service side distinct from the grating.
            for(int j=-1;j<=1;j+=2){
                Box(-.27f,1.038f+j*.551f,.732f,1.267f,.033f,.036f,metal);
                for(int s=-1;s<=1;s+=2){
                    m.Disc(P(-.27f+.579f*s,1.032f+j*.536f,.758f),V.Z,.023f,rim,2,10);
                }
            }
            Box(.431f,1.038f,.677f,.039f,1.281f,.086f,ink);
            Surface(P(.73f,1.369f,.789f),V.X*.139f,V.Y*.031f,V.Z,0x295361,56);
            for(int j=-1;j<=1;j++)m.Disc(P(.731f+j*.104f,1.21f,.761f),V.Z,.035f,j==0?red:j==1?jade:amber,2,10);
            m.Disc(P(.723f,.884f,.67f),V.Z,.139f,ink,2,22);
            m.Disc(P(.723f,.884f,.677f),V.Z,.115f,pale,2,22);
            for(int j=0;j<=10;j++){
                float a=-2.261f+j*.452f;
                V center=P(.723f,.884f,.68f),dir=P((float)Math.Sin(a),(float)Math.Cos(a),0);
                m.Line(center+dir*.087f,center+dir*.108f,.005f,ink);
            }
            m.Line(P(.723f,.884f,.695f),P(.723f+.06f*flip,.953f,.695f),.007f,red);
            Cable(P(.631f,.68f,.674f),P(.917f,.648f,.678f),.271f,.063f,.018f,ink);
            Cable(P(.726f,.684f,.674f),P(.974f,.631f,.675f),.209f,.059f,.011f,red);
            Box(0,1.69f,.666f,2.057f,.03f,.019f,ink);
            for(int i=0;i<5;i++)Box(.991f,.716f+.132f*i,.672f,.064f,.039f,.032f,metal);
        }else if(kind==4){
            // Irrigation loop with a row-by-row feeder and removable plugs.
            for(int k=-1;k<=1;k+=2){
                Box(k*1.032f,1.273f,-.458f,.047f,.773f,.048f,metal);
                Box(k*1.032f,1.673f,-.14f,.047f,.046f,.694f,metal);
                Box(0,1.012f,.442f*k,2.039f,.029f,.031f,ink);
                for(int j=-2;j<=2;j++){
                    Box(.385f*j,1.013f,.359f*k,.018f,.021f,.163f,metal);
                    Box(.385f*j,1.021f,.274f*k,.037f,.045f,.049f,0x518975);
                }
            }
            Box(0,1.684f,.069f,2.16f,.074f,.317f,ink);
            for(int j=-1;j<=1;j+=2)Box(0,1.644f,.067f+j*.075f,2.034f,.018f,.043f,0xe4ffd6,4);
            Box(0,.728f,.649f,1.247f,.241f,.049f,ink);
            Surface(P(.061f,.741f,.677f),V.X*.312f,V.Y*.086f,V.Z,0x5a8a89,56);
            for(int j=0;j<3;j++)m.Disc(P(-.511f+.076f*j,.739f,.681f),V.Z,.027f,j==0?amber:jade,4,10);
        }else{
            // Reference table with stacked files, clips and annotated forms.
            for(int j=-1;j<=1;j++){
                float x=.71f*j;
                for(int k=-1;k<=1;k+=2){
                    Box(x,1.117f+k*.041f,.412f,.384f,.012f,.009f,pale);
                    Box(x+.101f*k,1.224f,.165f,.019f,.008f,.477f,0x5f4734,8);
                }
                V u=P(1,0,(j-.4f)*.098f*flip).Unit,v=V.Cross(u,V.Y);
                V center=P(x,1.236f,.177f);
                m.Block(center,u*.174f,V.Y*.009f,v*.21f,pale,8);
                Surface(center+V.Y*.011f,u*.162f,v*.198f,V.Y,0xe1d5ac,67);
                m.Block(center-v*.181f+V.Y*.018f,u*.072f,V.Y*.012f,v*.02f,metal,2);
                Surface(P(x,1.129f,-.152f),V.X*.107f,V.Y*.052f,V.Z,pale,63);
            }
        }
        Vertex[] data=new Vertex[m.count];Array.Copy(m.v,data,m.count);return data;
    }
}
}
