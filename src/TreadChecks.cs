using System;
using System.Globalization;
using System.Windows.Forms;
namespace Forge {
static partial class Checks {
    // Probe rotations separately from the already-tested flat stance. Sample
    // the actual running controller at 240 Hz so short contacts are visible.
    static string CheckRoll(Port port){
        float maxSlip=0,heelRise=0,toeRise=0;
        int toeContacts=0,heelContacts=0;
        var mid=TestHillside(port,out var ascent);
        var boot=new Mesh();
        V leg=new V(.14f,.74f,.61f).Unit;
        foreach(int index in new[]{4,10}){
            var vertices=Models.Suit[index];
            boot.count=0;
            FieldBoot.Draw(boot,vertices,default,V.X,V.Z,leg,true);
            int baseCount=0,topCount=0;
            for(int j=0;j<vertices.Length;j++){
                V p=vertices[j].p,q=boot.v[j].p;
                if(p.y<-.068f){
                    Assert((q-p).Length<.000001f,"rigid outsole");baseCount++;
                }
                if(p.y>.109f){
                    Assert(Math.Abs(V.Dot(q,leg)-p.y)<.00001f,"gaiter follows shin");
                    topCount++;
                }
            }
            Assert(baseCount>50&&topCount>24,"boot detail coverage");
        }
        for(int course=0;course<4;course++){
            var r=course==0?new Round(new Profile(null),port,1,33):
                BankCourse(port,mid,course==1?ascent:course==2?ascent*-1:V.Cross(V.Y,ascent));
            r.gait=2;r.keys[(int)Keys.W]=true;
            V[] prev=new V[2];int[] edge=new int[2];
            int count=0;
            float slip=0;
            for(int frame=0;frame<244;frame++){
                r.Tick(1/240f);
                if(frame<72)continue;
                V root=new V(r.pos.x,r.feet,r.pos.z);
                var floor=new GroundFrame(r,root,new V((float)Math.Sin(r.BodyYaw),0,(float)Math.Cos(r.BodyYaw)));
                for(int i=0;i<2;i++){
                    var g=r.Goal(floor,i*2-1);
                    g.Fit(port,root);
                    int mode=g.rock>.998f?1:g.rock<-.998f?-1:0;
                    V origin=g.at-V.Cross(g.toe,g.ax)*.103f;
                    V tip=origin+g.toe*.215f,heel=origin-g.toe*.085f;
                    V point=mode>0?tip:heel;
                    if(mode!=0){
                        float toe=tip.y-port.Terrain(tip.x,tip.z),rear=heel.y-port.Terrain(heel.x,heel.z);
                        if(mode>0){toeContacts++;heelRise=Math.Max(heelRise,rear);}
                        else{heelContacts++;toeRise=Math.Max(toeRise,toe);}
                        Assert(Math.Min(toe,rear)>-.0021f,"pivot cuts ground "+course);
                        if(edge[i]==mode){
                            count++;
                            slip=Math.Max(slip,(point-prev[i]).Length);
                        }
                    }
                    edge[i]=mode;prev[i]=point;
                }
            }
            Assert(count>6 && slip<(course==0?.0015f:.014f),"edge contact course "+course+" n="+count+" delta="+slip);
            maxSlip=Math.Max(maxSlip,slip);
        }
        Assert(heelRise>.048f&&toeRise>.011f,"distinct boot roll phases");
        return string.Format(CultureInfo.InvariantCulture,
            "Pivot toe={0}, heel={1}, max travel {2:F2}mm/step at 240Hz, lift heel {3:F1}mm toe {4:F1}mm PASS\r\n",
            toeContacts,heelContacts,maxSlip*1000,heelRise*1000,toeRise*1000);
    }
    static void TreadViews(Port port,Dx dx){
        var m=new Mesh();
        var mid=TestHillside(port,out var ascent);
        for(int course=0;course<3;course++){
            var r=course==0?new Round(new Profile(null),port,1,33):BankCourse(port,mid+ascent*(course==1?.70f:-1.06f),course==1?ascent:ascent*-1);
            r.gait=2;r.keys[(int)Keys.W]=true;
            if(course==0)r.pos=new V(0,1.58f,-6.4f);
            dx.SetWorld(port,r.Weather);
            int made=0;
            // Include the first full downhill heel strike on the steep
            // stretch, with a second pass available for all four phases.
            for(int tick=0;tick<302 && made!=15;tick++){
                r.Tick(1/300f);
                if(tick<(course==0?95:course==1?105:145))continue;
                V root=new V(r.pos.x,r.feet,r.pos.z);
                V front=new V((float)Math.Sin(r.BodyYaw),0,(float)Math.Cos(r.BodyYaw));
                var floor=new GroundFrame(r,root,front);
                var g=r.Goal(floor,1);
                int slot=g.rock>.99f&&g.pitch<-.144f?0:g.hold?1:g.rock<-.99f&&g.pitch>.029f?2:g.lift>.296f?3:-1;
                if(slot<0 || (made&(1<<slot))!=0)continue;
                made|=1<<slot;
                m.count=0;Avatar.Draw(m,r);
                V aim=root+V.Y*(.421f+.1f*floor.forwardGrade)+front*.022f;
                V eye=aim+V.Cross(V.Y,front)*1.952f-front*.108f+V.Y*.209f;
                V dir=(aim-eye).Unit;
                var cam=new Camera(eye,(float)Math.Atan2(dir.x,dir.z),(float)Math.Asin(dir.y),39,(float)dx.W/dx.H);
                dx.Scene(cam,m,m.count,r.age);
                dx.Save("checks/tread"+course+slot+".png");
            }
            Assert(made==15,"tread captures "+course+" "+made);
        }
    }
}
}
