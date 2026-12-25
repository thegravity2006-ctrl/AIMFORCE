using System;
namespace Forge {
class Scene {
    readonly Mesh moving=new Mesh();
    public static void Pulse(Mesh m,Round r,V p,V x,V y,V forward){
        int tint=Catalog.Glow[r.gear];float fade=Math.Min(1,r.flash*16);
        float size=(r.gear==3?.132f:r.gear==1?.064f:.092f)*fade;
        m.Disc(p+forward*.025f,forward,size*.39f,0xfff8db,4,12);
        if(r.gear==4 || r.gear==2){
            float radius=.032f+(.15f-r.flash)*1.08f;
            m.Disc(p+forward*(.23f-r.flash),forward,radius,tint,4,24,radius*.88f);
        }
        for(int i=0;i<7;i++){
            double angle=i*.8976+r.age*15;
            V edge=x*(float)Math.Sin(angle)+y*(float)Math.Cos(angle);
            m.Tri(p-edge*.02f,p+V.Cross(edge,forward)*.037f,p+edge*size+forward*size*(r.gear==2?4:1.6f),forward,tint,4);
        }
    }
    public void Draw(Dx dx,Round r,bool observer=false){
        dx.SetWorld(r.port,r.Weather);
        var m=moving;m.count=0;m.leftFoot=m.rightFoot=new V(0,-100,0);
        var cam=r.View((float)dx.W/dx.H);
        if(r.Mobile && r.pos.z>84 && Math.Abs(r.pos.x)<57){
            // Low arcs of broken water over the impact zone.
            for(int j=0;j<530;j++){
                float t=(r.age*(1.02f+.1f*(j%9))+j*.61803f)%1;
                float seed=(float)Math.Sin(j*143.721);
                float high=(float)Math.Cos(j*3.397)*.5f+.5f;
                float peak=.31f+high*high*(.77f+j%4*.17f);
                float elevation=Port.CanalLevel+.13f+4*t*(1-t)*peak;
                var drop=new V(seed*9.2f+t*(float)Math.Cos(j),elevation,146.61f-t*(1.14f+j%9*.31f));
                V velocity=new V(.013f,.138f*peak*(1-2*t),-.02f-j%9*.008f);
                V side=cam.right*(.008f+.013f*high);
                m.Tri(drop-side,drop+side,drop+velocity,V.Y,j%4==0?0x90c8cb:0xe0fffb,4);
            }
        }
        if(r.Mobile){
            r.port.RenderDoors(m,cam.eye);
            r.port.DrawWindowBays(m,cam);
            r.port.DrawLandings(m,cam);
            void Case(V p,Find f){
                V to=p-cam.eye;
                float dist=to.Length;
                if(dist>105 || V.Dot(cam.dir,to)<-1.7f)return;
                int type=f==null?0:f.type;
                bool used=f==null||f.empty;
                if(type==8){
                    if(!used){
                        m.Disc(p+V.Y*.031f,V.Y,.426f,Round.Grades[f.rank],4,20,.397f);
                        if(dist<47)SupplyCases.Display(m,p+V.Y*.054f,f.item,1.42f);
                    }
                    return;
                }
                bool onStep=type==3 && StairPose.Find(r,p,V.X,true).mix>0;
                bool longStep=type==3&&!onStep&&StairPose.Find(r,p,V.Z,true).mix>0;
                int shown=f==null?0:f.item;
                if(r.Choosing&&r.loot[r.opened]==f&&f!=null&&r.selection>=0&&r.selection<f.contents.Count)
                    shown=f.contents[r.selection].Hidden?-1:f.contents[r.selection].item;
                else if(f!=null&&f.contents!=null&&f.contents.Count>0&&f.contents[0].Hidden)shown=-1;
                SupplyCases.Draw(m,p,type,dist,used,f==null?0:f.openTime,shown,onStep,f!=null&&f.operatorBag,longStep);
                if(!used && dist<25){
                    float rad=type==3?(f.operatorBag?.68f:.53f):.96f;
                    int tint=type==3?(f.operatorBag?0xffb737:0x5bdbc9):SupplyCases.Tint(type);
                    if(longStep){
                        for(int k=-1;k<=1;k+=2)m.Line(p+new V(.426f*k,.032f,-.115f),p+new V(.426f*k,.032f,.115f),.012f,tint,4);
                    }else if(onStep){
                        for(int k=-1;k<=1;k+=2)m.Line(p+new V(-.115f,.032f,.426f*k),p+new V(.115f,.032f,.426f*k),.012f,tint,4);
                    }else m.Disc(p+V.Y*.056f,V.Y,rad,tint,4,32,rad-.022f);
                }
            }
            if(r.mode==0)foreach(var f in r.loot)Case(f.at,f);
            else {
                foreach(var h in r.port.camps)foreach(V p in h.sites)Case(p,null);
                foreach(V p in r.port.galleries)Case(p,null);
                foreach(var district in r.port.blocks)foreach(V p in district.supplies)Case(p,null);
            }
        }
        if(r.mode==0)foreach(V exit in r.exits){
            V e=exit+V.Y*.073f;
            int color=r.HasCargo?0x3effad:0x8cb9a8;
            m.Disc(e,V.Y,2.52f,color,4,56,2.38f);
            m.Disc(e,V.Y,2.23f,color,4,56,2.18f);
            for(int i=-1;i<=1;i+=2){
                V p=e+V.X*i*2.33f;
                m.Line(p,p+V.Y*2.64f,.055f,color,4);
                m.Line(e+V.X*i*.79f-V.Z*.44f,e+V.Z*.42f,.085f,color,4);
            }
        }
        foreach(Target a in r.targets){
            if(r.age<a.born)continue;
            V face=(cam.eye-a.at).Unit;
            if(r.mode==0){
                V delta=a.at-cam.eye;float d=delta.Length;
                if(d>137||V.Dot(cam.dir,delta)<-1.3f)continue;
                if(d>6 && (Math.Abs(V.Dot(cam.right,delta))>V.Dot(cam.dir,delta)*cam.tan*cam.aspect+1.8f ||
                    Math.Abs(V.Dot(cam.up,delta))>V.Dot(cam.dir,delta)*cam.tan+1.8f))continue;
                float footprint=d*cam.tan;
                Avatar.Draw(m,r,a,d>12 && footprint>6.45f,medium:footprint>1.85f);
                if(a.tracer>0){
                    V start=a.at+V.Y*(.25f-a.HeadDrop);
                    V direction=(a.tracerEnd-start).Unit;
                    start+=direction*Math.Min(.73f,(a.tracerEnd-start).Length*.45f);
                    float t=Round.Clamp(1-a.tracer/.061f,0,1);
                    V path=a.tracerEnd-start;
                    m.Line(start+path*t,start+path*Math.Min(1,t+.23f),.012f,a.Elite?0xffbf47:0xff7b5d,4);
                }
                if(a.flash>0)m.Disc(a.at+face*.36f,face,.184f,0xffcc92,4,14,.16f);
            }else{
                float k=a.radius;
                V p=a.at;
                m.Disc(p,face,k,0x242a2f);
                m.Disc(p+face*.004f,face,k*.918f,0xfff6da);
                m.Disc(p+face*.008f,face,k*.82f,a.flash>0?0x36e6c1:0xf24b28);
                m.Disc(p+face*.012f,face,k*.46f,0xfff8de);
                m.Disc(p+face*.016f,face,k*.305f,0xcc2d17);
            }
        }
        foreach(Spark s in r.sparks)m.Line(s.pos,s.pos+s.velocity*.037f,Math.Min(s.life*.14f,.019f),s.tint,4);
        int Plumes(){
            if(r.mode!=0)return 0;
            int start=m.count;
            int far=Round.Range(r.exits[0],cam.eye)>Round.Range(r.exits[1],cam.eye)?0:1;
            for(int i=0;i<2;i++){
                V bottom=r.exits[far^i]+V.Y*.08f;
                V rel=cam.eye-bottom;rel.y=0;
                if(rel.Length<.56f)continue;
                V axis=V.Cross(V.Y,rel.Unit);
                for(int layer=0;layer<3;layer++){
                    V basePoint=bottom+rel.Unit*(.31f*(layer-1));
                    V center=basePoint+V.Y*12;
                    m.Face(center,axis*9,V.Y*12,rel.Unit,0xffffff,42+layer);
                    for(int k=m.count-6;k<m.count;k++){
                        V offset=m.v[k].p-basePoint;
                        m.v[k].u=V.Dot(offset,axis);
                        m.v[k].v=offset.y;
                    }
                }
            }
            return m.count-start;
        }
        if(observer){int n=Plumes();dx.Scene(cam,m,m.count,r.age,n);return;}
        if(r.ride!=null || (cam.eye-r.pos).Length>(r.orbit?.59f:.70f)){
            Avatar.Draw(m,r,medium:(cam.eye-r.pos).Length*cam.tan>1.87f);
            int n=Plumes();dx.Scene(cam,m,m.count,r.age,n);return;
        }
        int smoke=Plumes();
        int first=m.count;
        if(r.Climbing){
            float t=r.ClimbPhase;
            float weight=(float)Math.Sin(Math.PI*t);
            V p=new V(.13f-.07f*weight,-.51f+weight*.194f,-.08f+weight*.17f);
            m.Model(Models.Hands,p,V.X,V.Y,V.Z,1);
            dx.Scene(cam,m,first,r.age,smoke);return;
        }
        float z=r.zoom, hip=1-z;
        if((r.gear==2||r.gear==8)&&z>.38f){dx.Scene(cam,m,first,r.age,smoke);return;}
        float bob=(float)Math.Sin(r.step-.31f)*r.motion*hip;
        float run=r.runBlend*r.motion*hip;
        V carry=r.carry.Local(r.BodyYaw)*(hip*hip);
        float tilt=r.swap*1.8f+run*(.205f+.019f*bob)+carry.z*.73f;
        float sway=(float)Math.Cos(r.step*2-.72f)*(.0054f+.0063f*run)*r.motion*hip;
        float roll=tilt+run*bob*.038f+.037f*r.sideLean*hip+carry.x*.83f+(r.shots%2==0?1:-1)*r.kick*(r.gear==4?.15f:.052f)*hip;
        float light=(float)Math.Sin(r.age*1.9f)*.003f*hip;
        if(r.gear==5||r.gear==6){
            var shortPose=HoldFrame.FirstCompact(r.gear,hip,bob,run,sway,roll,tilt,r.kick,light,carry);
            shortPose.DrawArms(m);
            m.Projector(r,shortPose.at,shortPose.x,shortPose.y,shortPose.z,shortPose.scale);
            if(r.flash>0&&z<.82f)Pulse(m,r,shortPose.Muzzle,shortPose.x,shortPose.y,shortPose.z);
            dx.Scene(cam,m,first,r.age,smoke);
            return;
        }
        var pose=new Camera(default,-.156f*hip+tilt*.33f-.163f*run,.048f*hip+.043f*r.kick*hip-tilt*.465f,1,1);
        V pos=new V((.192f+bob*(.008f+.011f*run)-.038f*run)*hip,-.149f-.102f*hip+sway+light-.133f*tilt,.058f+.011f*z-r.kick*.017f+.013f*run*(float)Math.Cos(r.step-.58f));
        pos+=new V(carry.x*.35f,carry.y*.31f,carry.z*.29f);
        V x=pose.right*(float)Math.Cos(roll)+pose.up*(float)Math.Sin(roll);
        V y=V.Cross(pose.dir,x);
        float advance=r.gear==1?-.06f:r.gear==3?.046f:r.gear==2||r.gear==8?.038f:0;
        m.Model(Models.Hands,pos+pose.dir*advance-y*(r.gear==9?.066f:0),x,y,pose.dir,1);
        m.Projector(r,pos,x,y,pose.dir,1);
        if(r.flash>0 && z<.82f)Pulse(m,r,pos+pose.dir*Catalog.Length[r.gear],x,y,pose.dir);
        dx.Scene(cam,m,first,r.age,smoke);
    }
}
}
