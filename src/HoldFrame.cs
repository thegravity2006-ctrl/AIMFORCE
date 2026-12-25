using System;

namespace Forge {
// Local offsets are read from the ten existing visual meshes. All coordinates
// in a pose rotate about a single frame, including both wrists and muzzle.
struct HoldFrame {
    public V at,x,y,z;
    public int model;
    public float scale;
    public bool Compact=>model==5||model==6;
    public V Point(float side,float up,float length)=>at+x*side+y*up+z*length;
    public V Muzzle=>Point(0,0,Catalog.Length[model]*scale);
    // Mesh-local positions of the butt pads and unobstructed fore-end sections.
    static readonly float[] pad={.256f,.141f,.256f,.256f,.312f,0,0,.141f,.312f,.144f};
    static readonly float[] support={.549f,.477f,.601f,.597f,.556f,0,0,.558f,.607f,.489f};
    static readonly float[] size={.693f,.756f,.661f,.665f,.645f,.608f,.608f,.746f,.627f,.743f};
    public V Stock=>Point(0,-.061f*scale,-pad[model]*scale);
    public V Handle=>Point(0,-.122f*scale,.233f*scale);
    public V Wrist(int s){
        // The compact models place the support glove over the gripping hand.
        if(s>0)return Handle+x*(Compact?.041f:.046f)-y*.002f-z*.083f;
        if(Compact)return Handle-x*.062f-y*.018f-z*.061f;
        float drop=model==9?.145f: model==3?.084f:.071f;
        return Point(-.093f,-drop*scale,support[model]*scale);
    }
    public void Glove(Mesh m,Vertex[] hand,V wrist,int s){
        if(Compact||s>0){
            // The support palm wraps inward. Its fingers turn across the
            // gripping knuckles instead of forming a second parallel fist.
            V across=s<0?(x-z*.462f).Unit:x;
            V axis=(V.Cross(across,y)*-1+y*(s<0?.113f:-.048f)).Unit;
            m.Model(hand,wrist,across,axis,V.Cross(across,axis),s>0?1:.947f);
        }else{
            V palm=(x*-1-y*.196f).Unit;
            m.Model(hand,wrist,V.Cross(palm,z),palm,z,1);
        }
    }
    public static HoldFrame Carry(int gear,V side,V front,V up,V shoulderR,V shoulderL,
            V right,V vertical,V forward,V lag,float phase,float strength,float aim,float recoil,float action){
        var pose=new HoldFrame{model=gear,scale=size[gear],x=right,y=vertical,z=forward};
        V center=(shoulderR+shoulderL)*.5f;
        float wave=(float)Math.Sin(phase-.59f),bounce=(float)Math.Cos(phase*2-.82f);
        V motion=side*(lag.x*.27f)+V.Y*(lag.y*.29f)+front*(lag.z*.24f);
        motion+=(side*(-.013f*wave)+V.Y*(.011f*bounce)+front*(.008f*wave))*strength;
        motion-=forward*(.029f*recoil);
        if(pose.Compact){
            V hand=center+up*(-.043f+.145f*aim-.038f*strength)
                +side*(.046f-.025f*aim+.099f*strength)
                +forward*(.473f+.049f*aim-.098f*strength);
            pose.at=hand-pose.Handle+motion;
        }else{
            // Keep the butt near the shoulder while the barrel swings. The
            // support point is ahead of the magazine even on the drum model.
            V rear=center+(shoulderR-center)*.632f+front*(.045f+.048f*strength)
                +up*(.006f+.044f*aim-.039f*strength)+side*(.022f*strength+.068f*action);
            pose.at=rear-pose.Stock+motion;
        }
        // Ease into the reach limit, retaining a slight bend rather than
        // snapping from a flexed elbow to a fully extended arm.
        if(!pose.Compact){
            V span=pose.Wrist(-1)-shoulderL;
            float over=span.Length-.493f;
            if(over>0)pose.at-=span.Unit*(over-.044f*(1-(float)Math.Exp(-over/.044f)));
        }
        // Translate the entire frame to enforce the elbow limit. This never
        // moves a single hand separately from its grip.
        for(int k=0;k<2;k++){
            for(int s=-1;s<=1;s+=2){
                V span=pose.Wrist(s)-(s<0?shoulderL:shoulderR);
                float d=span.Length;
                if(d>.546f)pose.at-=span*((d-.546f)/d);
            }
        }
        return pose;
    }
    public static HoldFrame FirstCompact(int gear,float hip,float bob,float run,float sway,
            float roll,float tilt,float kick,float breathing,V inertia){
        var view=new Camera(default,-.119f*hip-.166f*run,.056f*hip+.109f*kick-tilt*.88f,1,1);
        V right=view.right*(float)Math.Cos(roll)+view.up*(float)Math.Sin(roll);
        var pose=new HoldFrame{model=gear,x=right,y=V.Cross(view.dir,right),z=view.dir,scale=.688f};
        // The compact sight height differs from the long gun sight. At full
        // zoom it is centred at rest, independently of the step phase.
        V pivot=new V((.149f+bob*.014f-.038f*run)*hip,
            -.148608f-.064f*hip+sway+breathing-.135f*tilt,
            .509f+.027f*(1-hip)-.034f*kick-.033f*run)+inertia*.34f;
        pose.at=pivot-pose.Handle;
        return pose;
    }
    public static Vertex[] CompactDetail(Vertex[] body,int gear){
        // Continue the visual sight line between the two rear dots. Preserve
        // the six UI gauge segments at the beginning of the authored mesh.
        var m=new Mesh();
        float end=Catalog.Length[gear]-.081f;
        m.Box(0,.083f,end,.029f,.02f,.042f,0x242b2f,2);
        m.Box(0,.093f,end-.004f,.018f,.02f,.028f,0x23272a,2);
        m.Disc(new V(0,.094f,end-.0217f),V.Z*-1,.0056f,gear==5?0xb4e3b5:0xffd27c,4,10);
        m.Box(0,.014f,.188f,.051f,.042f,.009f,0x191d22,2);
        for(int i=-2;i<=2;i++)m.Box(0,.014f+.0067f*i,.182f,.039f,.0022f,.003f,0x485052,2);
        for(int t=-1;t<=1;t+=2){
            m.Box(.028f*t,.088f,.25f,.017f,.009f,.036f,0x272e32,2);
            m.Disc(new V(.028f*t,.094f,.23f),V.Z*-1,.0047f,0xd2dcbe,4,10);
        }
        var model=new Vertex[body.Length+m.count];
        body.CopyTo(model,0);Array.Copy(m.v,0,model,body.Length,m.count);
        return model;
    }
    public void DrawArms(Mesh m){
        for(int s=-1;s<=1;s+=2){
            V wrist=Wrist(s);
            V toElbow=new V(s*.149f,-.148f,-.285f).Unit;
            V elbow=wrist+toElbow*.32f;
            V side=(x-toElbow*V.Dot(x,toElbow)).Unit;
            V normal=V.Cross(side,toElbow);
            int i=s<0?6:12;
            m.Model(Models.Suit[i],elbow,side,toElbow*(.32f/.259f),normal,1);
            Glove(m,Models.Suit[i+1],wrist,s);
        }
    }
}
}
