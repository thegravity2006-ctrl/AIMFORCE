using System;
namespace Forge {

// Cabinet positions are the original 1.27 x .90 collision footprints. All pivots
// below are relative to the centre of the base. Lift platforms sit below the lids.
static partial class SupplyCases {
    const int ink=0x1a252d,steel=0x76858b,lining=0x303d44,white=0xdce0cf;
    static readonly int[] accent={0x6fefc1,0xffb244,0x60cfff,0xed8c50,0xff6560,0x87c5ff,0xffd468,0xcebb8f};
    public static int Tint(int type)=>accent[type];
    static readonly int[] shell={0x49584c,0xb76328,0x245777,0x785439,0xd6dbcd,0x455965,0x4d514e,0x88694d};
    static float S(float t)=>(float)Math.Sin(t);
    static float C(float t)=>(float)Math.Cos(t);
    static float Ease(float a){
        a=Round.Clamp(a,0,1);return a*a*(3-2*a);
    }
    public static void Draw(Mesh m,V p,int type,float dist,bool used,float time,int item,bool onStep=false,bool elite=false,bool longStep=false){
        int tint=used?0x465250:accent[type];
        if(type==3){Recovery(m,p,elite,onStep,used,time,dist,item,longStep);return;}
        if(dist>=32){
            {

                m.Block(p+V.Y*.37f,V.X*.626f,V.Y*.35f,V.Z*.436f,shell[type],2);
                m.Block(p+V.Y*.655f,V.X*.632f,V.Y*.047f,V.Z*.443f,ink,2);
            }
            return;
        }
        float open=Ease((time-.04f)/.54f),lift=Ease((time-.41f)/.33f);
        if(type>=4){Special(m,p,type,used,item,open,lift);return;}

        if(type==0){
            m.Model(Models.Crate,p,V.X,V.Y,V.Z,1);
            V normal=new V(0,C(open*1.71f),S(open*1.71f));
            V along=V.Cross(V.X,normal);
            V hinge=p+new V(0,.641f,.416f);
            m.Model(Models.Lid,hinge,V.X,normal,along,1);
            m.Block(hinge+normal*.145f-along*.423f,V.X*.033f,normal*.009f,along*.243f,tint,used?8:4);
            // Recessed liner and woven retention straps on the inside of the lid.
            for(int side=-1;side<=1;side+=2){
                V mid=hinge+V.X*(side*.267f)-normal*.029f-along*.417f;
                m.Block(mid,V.X*.194f,normal*.007f,along*.28f,0x313f37,8);
                for(int j=-1;j<=1;j++){
                    V tab=mid+along*(j*.17f)-normal*.011f;
                    m.Block(tab,V.X*.195f,normal*.006f,along*.024f,0x746d53,8);
                    m.Block(tab-normal*.008f,V.X*.033f,normal*.006f,along*.03f,ink,2);
                }
            }
        }else{
            Body(m,p,type);
            if(type==1)Shutter(m,p,tint,used,open);
            else Wings(m,p,tint,used,open);
        }
        for(int side=-1;side<=1;side+=2){
            V panel=p+new V(0,.366f,side*.467f);
            m.Block(panel,V.X*.189f,V.Y*.053f,V.Z*.006f,0x0c171d,8);
            for(int j=0;j<10;j++){
                bool lit=!used && (time<=0 || j<time*10/Round.SearchTime+.5f);
                m.Block(panel+new V((j-4.5f)*.034f,.009f,side*.008f),V.X*.014f,V.Y*.012f,V.Z*.003f,lit?tint:lining,lit?4:8);
            }
            for(int j=0;j<=type;j++)m.Block(panel+new V((j-type*.5f)*.042f,-.029f,side*.009f),V.X*.016f,V.Y*.007f,V.Z*.003f,tint,used?8:4);
        }
        float deck=.435f+lift*.215f;
        if(used)deck=.435f+.215f*(1-Ease((time-Round.SearchTime)*3.6f));
        V tray=p+V.Y*deck;
        for(int j=-1;j<=1;j+=2){
            V axle=p+V.X*(j*.177f);
            m.Line(axle+V.Y*.224f-V.Z*.189f,axle+V.Y*deck+V.Z*.184f,.016f,steel);
            m.Line(axle+V.Y*.224f+V.Z*.189f,axle+V.Y*deck-V.Z*.184f,.016f,steel);
        }
        m.Block(tray,V.X*.41f,V.Y*.023f,V.Z*.274f,ink,8);
        m.Block(tray+V.Y*.024f,V.X*.371f,V.Y*.007f,V.Z*.224f,lining,8);
        for(int j=-1;j<=1;j+=2){
            m.Block(tray+new V(.391f*j,.029f,0),V.X*.021f,V.Y*.018f,V.Z*.265f,steel,2);
            for(int i=-1;i<=1;i++)
                m.Block(tray+new V(.305f*j,.034f,i*.08f),V.X*.043f,V.Y*.008f,V.Z*.023f,ink,8);
        }
        if(!used && open>.22f){
            Display(m,tray+V.Y*.032f,item,1);
            if(lift>.6f)for(int j=-1;j<=1;j+=2){
                m.Block(tray+new V(j*.257f,.035f,0),V.X*.005f,V.Y*.004f,V.Z*.161f,item<0?steel:Round.Grades[Round.Grade(item)],4);
            }
        }
    }

    static void Body(Mesh m,V p,int type){
        int paint=shell[type],trim=type==1?0xf4b657:0x88bbcd;
        void B(float x,float y,float z,float w,float h,float d,int color,int mat=2){
            m.Box(p.x+x,p.y+y,p.z+z,w,h,d,color,mat);
        }
        B(0,.084f,0,1.21f,.112f,.842f,ink);
        B(0,.162f,0,1.17f,.086f,.806f,lining,8);
        for(int i=-1;i<=1;i+=2){
            B(i*.566f,.37f,0,.081f,.528f,.803f,paint);
            B(0,.368f,i*.399f,1.156f,.519f,.068f,paint);
            B(0,.583f,i*.43f,1.11f,.025f,.021f,trim);
            B(0,.364f,i*.433f,.467f,.2f,.052f,ink);
            B(.331f,.171f,i*.438f,.175f,.055f,.015f,white,8);
            for(int j=0;j<9;j++)B(.26f+j*.017f,.173f,i*.447f,j%3==0?.012f:.006f,.042f,.005f,ink,8);
            B(i*.613f,.419f,0,.035f,.149f,.433f,ink);
            B(i*.641f,.441f,0,.027f,.034f,.344f,steel);
            B(i*.644f,.441f,0,.03f,.039f,.234f,lining);
            for(int j=-1;j<=1;j+=2){
                B(i*.633f,.432f,j*.154f,.044f,.076f,.031f,steel);
                B(i*.543f,.057f,j*.352f,.152f,.103f,.161f,ink,8);
                B(i*.561f,.361f,j*.366f,.114f,.55f,.138f,lining);
                B(i*.55f,.588f,j*.373f,.144f,.103f,.137f,steel);
                B(i*.56f,.172f,j*.372f,.132f,.081f,.142f,steel);
                for(int k=0;k<3;k++)
                    B(i*.56f,.272f+k*.074f,j*.437f,.085f,.033f,.018f,ink);
                m.Disc(p+new V(i*.552f,.59f,j*.444f),V.Z*j,.021f,ink,2,8);
            }
            if(type==1){
                for(int j=-1;j<=1;j+=2){
                    B(.363f*j,.393f,.433f*i,.18f,.212f,.011f,lining);
                    for(int k=0;k<4;k++)B(.363f*j,.322f+k*.043f,.446f*i,.145f,.018f,.021f,ink);
                }
            }else{
                for(int k=0;k<2;k++){
                    float y=.226f+.277f*k;
                    B(0,y,.435f*i,.89f,.063f,.024f,ink);
                    B(0,y,.45f*i,.28f,.034f,.018f,steel);
                    for(int s=-1;s<=1;s+=2)B(.374f*s,y,.451f*i,.055f,.022f,.017f,trim);
                }
            }
        }
        for(int i=-1;i<=1;i+=2){
            B(0,.619f,i*.397f,1.18f,.035f,.068f,ink);
            B(i*.56f,.619f,0,.11f,.035f,.783f,ink);
        }
    }

    // Segmented roller lid. Slats turn at the back of the case, then stow
    // behind the liner. The leading handle follows the same path.
    static void Shutter(Mesh m,V p,int tint,bool used,float open){
        for(int s=-1;s<=1;s+=2){
            m.Block(p+new V(s*.567f,.694f,0),V.X*.058f,V.Y*.084f,V.Z*.425f,ink,2);
            m.Block(p+new V(s*.57f,.781f,0),V.X*.028f,V.Y*.006f,V.Z*.372f,0xe89235,2);
        }
        m.Block(p+new V(0,.698f,.351f),V.X*.524f,V.Y*.083f,V.Z*.078f,0x8e481e,2);
        m.Block(p+new V(0,.78f,.349f),V.X*.388f,V.Y*.007f,V.Z*.044f,ink,2);
        for(int i=0;i<14;i++){
            float track=-.388f+i*.05f+open*.701f;
            if(track>.72f)continue;
            float turn=Round.Clamp((track-.275f)/.078f,0,1.571f);
            V n=V.Y*C(turn)+V.Z*S(turn),along=V.Cross(V.X,n);
            V center=p+V.Y*(.632f-Math.Max(0,track-.398f))+V.Z*Math.Min(.275f,track)+n*.078f;
            m.Block(center,V.X*.514f,n*.03f,along*.024f,i==0?ink:0xd67c32,2);
            if(i==0){
                V handle=center+n*.053f;
                m.Block(handle,V.X*.19f,n*.023f,along*.021f,steel,2);
                m.Block(handle+n*.025f,V.X*.125f,n*.007f,along*.017f,tint,used?8:4);
            }else {
                m.Block(center+n*.031f-along*.021f,V.X*.509f,n*.003f,along*.0038f,0x673d22,2);
                for(int j=-1;j<=1;j+=2)
                    m.Block(center+V.X*(.401f*j)+n*.031f,V.X*.044f,n*.004f,along*.024f,lining,2);
                if(i==6 || i==7)m.Block(center+n*.034f,V.X*.125f,n*.007f,along*.022f,ink,2);
                if(i==6 || i==7)m.Block(center+n*.043f,V.X*.067f,n*.003f,along*.012f,tint,used?8:4);
            }
        }
    }

    static void Wings(Mesh m,V p,int tint,bool used,float open){
        float a=1.62f*open;
        for(int s=-1;s<=1;s+=2){
            V inward=new V(-s*C(a),S(a),0),normal=new V(s*S(a),C(a),0);
            V hinge=p+new V(.592f*s,.659f,0);
            V leaf=hinge+inward*.294f+normal*.036f;
            void Panel(float u,float h,float z,float w,float b,float d,int c,int mat=2){
                m.Block(leaf+inward*u+normal*h+V.Z*z,inward*(w*.5f),normal*(b*.5f),V.Z*(d*.5f),c,mat);
            }
            Panel(0,0,0,.584f,.082f,.84f,0x377497);
            Panel(0,.043f,0,.46f,.023f,.678f,0x20415a);
            Panel(.17f,.062f,0,.039f,.015f,.421f,tint,used?8:4);
            Panel(0,-.048f,0,.515f,.019f,.77f,ink);
            Panel(.24f,.065f,0,.044f,.038f,.318f,steel);
            for(int j=-1;j<=1;j+=2){
                Panel(0,.04f,j*.365f,.587f,.075f,.074f,lining);
                m.Block(hinge+V.Z*(j*.29f),V.X*.038f,V.Y*.035f,V.Z*.083f,steel,2);
                V arm=p+new V(.492f*s,.419f,j*.318f);
                V tip=hinge+inward*.355f-normal*.04f+V.Z*(j*.318f);
                m.Line(arm,arm+(tip-arm)*.58f,.021f,ink);
                m.Line(arm+(tip-arm)*.52f,tip,.013f,steel);
            }
            for(int j=-2;j<=2;j++){
                Panel(-.063f,.058f,j*.108f,.23f,.021f,.055f,lining);
                Panel(0,-.067f,j*.112f,.386f,.023f,.052f,0x465761);
                Panel(-.12f,-.082f,j*.112f,.061f,.014f,.051f,0x8497a0);
            }
        }
    }

    static void Special(Mesh m,V p,int type,bool used,int item,float open,float lift){
        int color=shell[type],stripe=used?lining:accent[type];
        void B(float x,float y,float z,float w,float h,float d,int c,int mat=2)=>m.Box(p.x+x,p.y+y,p.z+z,w,h,d,c,mat);
        B(0,.339f,0,1.226f,.65f,.86f,color);B(0,.066f,0,1.25f,.086f,.874f,ink);
        B(0,.682f,0,1.205f,.04f,.853f,lining);
        float split=.31f+open*.31f;
        for(int s=-1;s<=1;s+=2){
            B(s*split,.724f,0,.618f,.129f,.89f,color);
            B(s*split,.795f,0,.482f,.023f,.78f,used?lining:steel);
            B(s*(split-.209f),.815f,0,.039f,.037f,.521f,stripe);
            B(s*.595f,.303f,0,.074f,.512f,.82f,steel);
            B(s*.637f,.418f,0,.043f,.059f,.326f,ink);
            float z=s*.439f;
            B(0,.624f,z,1.141f,.054f,.035f,stripe,used?2:4);
            if(type==4){
                B(0,.346f,z,.126f,.394f,.033f,stripe);B(0,.346f,z,.394f,.126f,.035f,stripe);
                for(int j=-1;j<=1;j+=2)B(j*.42f,.347f,z,.079f,.48f,.055f,lining);
            }else if(type==5){
                for(int i=0;i<4;i++){
                    float y=.184f+.111f*i;
                    B(0,y,z,1.064f,.089f,.053f,ink);
                    for(int j=0;j<7;j++)B(-.448f+j*.096f,y,z+s*.033f,.068f,.04f,.022f,steel);
                    B(.388f,y,z+s*.033f,.099f,.032f,.022f,i==1?stripe:0x52cf9e,used?2:4);
                }
            }else if(type==6){
                B(0,.361f,z,1.08f,.457f,.073f,ink);B(0,.361f,z+s*.047f,.992f,.401f,.042f,color);
                V axis=p+new V(-.204f,.347f,z+s*.078f);
                m.Disc(axis,V.Z*s,.17f,steel,2,20,.128f);
                for(int i=0;i<3;i++)m.Line(axis,axis+new V(C(i*2.094f),S(i*2.094f),0)*.15f,.021f,steel);
                for(int i=0;i<9;i++)B(.218f+.068f*(i%3),.251f+.076f*(i/3),z+s*.078f,.056f,.055f,.022f,stripe);
            }else{
                for(int i=0;i<3;i++){
                    float y=.184f+.166f*i;
                    B(0,y,z,1.1f,.149f,.04f,lining);
                    B(.32f,y,z+s*.028f,.297f,.084f,.023f,white);
                    B(-.13f,y,z+s*.04f,.316f,.053f,.052f,steel);
                }
            }
        }
        if(!used&&lift>.01f)Display(m,p+V.Y*(.711f+lift*.146f),item,1);
    }
    // Item IDs match Round.Items. Dimensions are local to the carrier.
    public static void Display(Mesh m,V at,int item,float scale){
        if(item<0)return;
        int grade=Round.Grades[Round.Grade(item)];
        const int copper=0xc37b47,gold=0xd2a451,green=0x4f9777,red=0xb6483a;
        V P(float x,float y,float z)=>at+new V(x,y,z)*scale;
        void B(float x,float y,float z,float w,float h,float d,int c,int mat=2){
            m.Block(P(x,y,z),V.X*(w*.5f*scale),V.Y*(h*.5f*scale),V.Z*(d*.5f*scale),c,mat);
        }
        void Disc(float x,float y,float z,float rad,float h,int c,int n=14){
            V top=P(x,y+h,z),d=V.Y*(h*.5f*scale),last=V.X*(scale*rad);
            for(int j=1;j<=n;j++){
                float a=j*6.2831853f/n;
                V cur=new V(C(a),0,S(a))*(scale*rad);
                m.Face(top-d+(last+cur)*.5f,(cur-last)*.5f,d,(last+cur).Unit,c,2);
                m.Tri(top,top+last,top+cur,V.Y,c,2);
                last=cur;
            }
        }
        void Vial(float x,float z,int color,float radius,float h){
            Disc(x,0,z,radius,h,white,10);
            Disc(x,h*.16f,z,radius*1.03f,h*.52f,color,10);
            Disc(x,h,z,radius*.84f,.031f,ink,10);
            Disc(x,h+.031f,z,radius*.61f,.007f,color,10);
        }
        B(0,.004f,0,.456f,.008f,.334f,0x263538,8);
        B(0,.011f,-.157f,.196f,.009f,.013f,grade,4);
        if(item>=36){
            if(item>=39&&item<49)m.Model(Models.Gear[item-39],P(0,.115f,-.13f),V.X,V.Y,V.Z,.374f*scale);
            else Equipment(m,at,item,scale);
            return;
        }
        if(item==18){
            B(0,.071f,0,.36f,.119f,.238f,0x356172,8);
            B(0,.137f,0,.374f,.034f,.25f,0x316574,2);
            for(int s=-1;s<=1;s+=2){
                B(s*.129f,.094f,-.124f,.043f,.077f,.018f,steel);
                B(s*.129f,.156f,0,.019f,.007f,.232f,white);
            }
            B(0,.159f,0,.051f,.008f,.159f,white);
            B(0,.159f,0,.159f,.008f,.051f,white);
            B(0,.074f,-.131f,.168f,.016f,.018f,grade,4);
            return;
        }
        if(item==26){
            Disc(0,.012f,0,.087f,.176f,0x8ca5a6,16);
            Disc(0,.186f,0,.067f,.026f,steel);Disc(0,.212f,0,.046f,.037f,ink);
            for(int j=0;j<4;j++)Disc(0,.063f+j*.028f,0,.09f,.009f,lining);
            B(.096f,.152f,0,.029f,.146f,.043f,ink,8);return;
        }
        if(item==24){
            for(int j=-1;j<=1;j++){
                B(j*.095f,.037f,0,.09f,.034f,.227f,white);
                B(j*.095f,.059f,0,.076f,.008f,.049f,red);
                B(j*.095f,.065f,0,.043f,.007f,.01f,white);
                B(j*.095f,.065f,0,.01f,.007f,.043f,white);
            }
            return;
        }
        if(item>=24){
            if(item==27||item==30){
                for(int j=-1;j<=1;j++)Vial(.103f*j,.012f*j,grade,.038f,.099f+.021f*(item%4));
            }else if(item==33||item==35||item==29){
                Disc(0,.023f,0,.112f,item==29?.178f:.044f,item==29?ink:gold,24);
                Disc(0,item==29?.204f:.07f,0,.095f,.009f,item==33?white:grade,24);
                if(item==33)B(.03f,.084f,0,.079f,.009f,.013f,ink);
            }else{
                B(0,.05f,0,.312f,.054f,.236f,item==32?green:item==28?0xa88755:item==31?0x426e93:item==34?0xeece7c:white);
                B(-.083f,.082f,0,.074f,.008f,.222f,grade);
                for(int j=0;j<5;j++)B(.059f,.082f,-.082f+j*.033f,.133f,.009f,.008f,ink);
            }
            return;
        }
        switch(item){
            case 0: case 6:
                B(0,.062f,0,.342f,.102f,.236f,item==0?white:red,8);
                for(int j=-1;j<=1;j+=2)B(.12f*j,.069f,0,.035f,.111f,.24f,lining,8);
                B(0,.116f,0,.048f,.009f,.136f,item==0?red:white);
                B(0,.116f,0,.132f,.009f,.046f,item==0?red:white);
                if(item==6)B(0,.072f,-.126f,.187f,.037f,.025f,ink);
                break;
            case 1: case 3:
                Disc(0,.01f,0,.147f,.023f,steel);
                for(int i=0;i<5;i++)Disc(0,.033f+i*.018f,0,.118f,.016f,item==1?0x54b8c6:copper,18);
                Disc(0,.124f,0,.147f,.018f,steel);
                Disc(0,.142f,0,.055f,.006f,ink);
                break;
            case 2: case 9:
                for(int j=-2;j<=2;j++){
                    float h=item==2?.115f:.145f-.029f*(j&1);
                    Disc(j*.079f,.012f,0,.038f,h,item==2?0xae6837:0x456e8e);
                    Disc(j*.079f,h+.012f,0,.033f,.009f,steel);
                    Disc(j*.079f,h+.021f,0,.012f,.013f,gold);
                }
                B(0,.055f,0,.41f,.026f,.088f,ink);
                break;
            case 4: case 10: case 16: case 22:
                int fluid=item==4?green:item==10?0x81bc4f:item==16?0x9a69bf:item==22?0xe69633:0x37c3df;
                if(item>=18){
                    Vial(0,0,fluid,.076f,.153f);
                    for(int j=-1;j<=1;j+=2)B(.14f*j,.037f,0,.073f,.072f,.227f,lining);
                }else{
                    for(int k=-1;k<=1;k++)Vial(k*.121f,k==0?.057f:-.034f,fluid,.051f,k==0?.144f:.119f);
                }
                break;
            case 5: case 17:
                for(int j=-2;j<=2;j++){
                    V p=P(j*.069f,.01f,.032f*S(j*1.77f)),peak=p+new V(j*.021f,(item==5?.12f:.203f)-Math.Abs(j)*.029f,.025f)*scale;
                    int c=item==5?0xb79762:0x8b98d6;
                    V prev=V.X*(.066f*scale);
                    for(int k=1;k<=6;k++){
                        V next=new V(C(k*1.0472f),0,S(k*1.0472f))*(.063f*scale);
                        m.Tri(p+prev,p+next,peak,V.Cross(peak-p-prev,next-prev).Unit,c,2);
                        prev=next;
                    }
                }
                break;
            case 7: case 12: case 23:
                Disc(0,.01f,0,.146f,.049f,item==23?gold:steel,24);
                Disc(0,.06f,0,.118f,.01f,item==12?0x568e9d:ink,24);
                if(item==23){
                    for(int j=0;j<12;j++){
                        V d=new V(C(j*.5236f),0,S(j*.5236f));
                        m.Line(P(0,.074f,0)+d*(.084f*scale),P(0,.074f,0)+d*(.103f*scale),.004f*scale,white);
                    }
                    m.Line(P(-.048f,.078f,-.056f),P(.066f,.078f,.073f),.009f*scale,red);
                    Disc(0,.08f,0,.018f,.013f,gold);
                }else if(item==12)m.Line(P(-.082f,.072f,0),P(-.021f,.072f,.072f),.007f*scale,white);
                else {
                    for(int j=0;j<8;j++)Disc(.087f*C(j*.7854f),.069f,.087f*S(j*.7854f),.025f,.009f,white);
                    Disc(0,.069f,0,.046f,.011f,steel);
                }
                break;
            case 13: case 19:
                for(int k=-1;k<=1;k++){
                    if(item==13)B(.117f*k,.053f,0,.104f,.09f,.24f,0xa2a6ad);
                    else for(int j=0;j<6+k*2;j++)Disc(.126f*k,.01f+.016f*j,.036f*S(3.8f*k),.064f,.014f,0xbdbbb0);
                }
                break;
            case 21:
                Disc(0,.011f,0,.146f,.039f,steel);
                for(int j=0;j<3;j++){
                    Disc(0,.052f+j*.034f,0,.104f,.033f,0x42949e);
                    Disc(0,.072f+j*.034f,0,.118f,.013f,copper);
                }
                Disc(0,.155f,0,.076f,.008f,ink);
                m.Disc(P(0,.165f,0),V.Y,.059f*scale,grade,4,16,.048f*scale);
                break;
            case 8: case 11: case 14: case 15: case 20:
                B(0,.037f,0,.358f,.051f,.239f,ink);
                B(0,.064f,0,.323f,.022f,.211f,item==14?green:lining);
                for(int j=0;j<9;j++)B(j*.023f-.091f,.053f,-.122f,.012f,.024f,.026f,gold);
                B(-.033f,.087f,0,.166f,.029f,.132f,0x10232e);
                if(item==20 || item==11){
                    for(int k=0;k<3;k++)B(-.039f,.103f,-.028f+.027f*k,.106f-k*.021f,.003f,.011f,grade,4);
                    if(item==11)Disc(.103f,.077f,0,.046f,.044f,steel);
                }else{
                    for(int k=0;k<5;k++)B(-.093f+.03f*k,.108f,0,.012f,.019f,.107f,item==15?gold:steel);
                    for(int k=0;k<3;k++)B(.111f,.086f,-.057f+.057f*k,.042f,.019f,.024f,item==8?copper:ink);
                }
                break;
        }
    }
}
}
