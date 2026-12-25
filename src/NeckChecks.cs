using System;
using System.Collections.Generic;
using System.Globalization;
namespace Forge {
static partial class Checks {
    // Test topology across the mandible and back of the skull in the exported
    // model, including after runtime clustering. Exclude the hem inside the suit.
    static int ClosedNeck(Vertex[] skin,int kind){
        var ids=new Dictionary<V,int>();
        var edges=new Dictionary<long,int>();
        int Id(V p){
            if(!ids.TryGetValue(p,out var i))ids.Add(p,i=ids.Count);
            return i;
        }
        void Edge(V a,V b){
            if(Math.Max(a.y,b.y)<-.065f||Math.Min(a.y,b.y)>.069f)return;
            int i=Id(a),j=Id(b);
            if(i==j)return;
            long key=((long)Math.Min(i,j)<<32)|(uint)Math.Max(i,j);
            edges.TryGetValue(key,out int winding);
            edges[key]=winding+(i<j?1:-1);
        }
        for(int k=0;k<skin.Length;k+=3){
            if(skin[k].mat!=203+kind)continue;
            V a=skin[k].p,b=skin[k+1].p,c=skin[k+2].p;
            Edge(a,b);Edge(b,c);Edge(c,a);
        }
        int open=0;
        foreach(int balance in edges.Values)if(balance!=0)open++;
        Assert(edges.Count>460 && open==0,"jaw/neck topology "+kind+" edges="+edges.Count+" unpaired="+open);
        return edges.Count;
    }
    static void CheckHelmetSling(){
        var gear=Models.Suit[19];
        int outer=0,web=0;
        int[] band=new int[17];
        foreach(var v in gear){
            V p=v.p;
            if(p.y<-.013f||p.y>.091f)continue;
            if(Math.Abs(p.x)<.034f&&p.z>.09f&&p.y<.024f){
                if(p.y<-.003f&&v.n.y<-.41f || p.z>.119f&&v.n.z>.52f)outer++;
            }
            if(p.z>=.054f && p.z<=.106f && p.y<.079f && Math.Abs(p.x)<.085f){
                int i=(int)Math.Floor(p.x*100)+8;
                if(i>=0&&i<17)band[i]++;
                web++;
            }
        }
        for(int i=0;i<17;i++)Assert(band[i]>9,"gap below chin "+i+" "+band[i]);
        Assert(outer>134&&web>1000,"chin cradle normals and span "+outer+" / "+web);
    }
    static string CheckNeck(Port port){
        CheckHelmetSling();
        var m=new Mesh();
        var r=new Round(new Profile(null),port,1,33);
        r.age=.21f;r.uncovered=true;r.pitch=0;
        int edges=0,total=0;
        float drift=0,turn=1;
        for(int kind=0;kind<4;kind++)for(int level=0;level<2;level++){
            var source=level==0?Models.Suit[15+kind]:Models.MidHead[kind];
            edges+=ClosedNeck(source,kind);
            var bot=kind==0?null:new Target{style=kind-1,at=V.Y*1.01f};
            var suit=kind==0?Models.Suit:Models.Guard[kind-1];
            int start=suit[0].Length+suit[14].Length;
            var rest=new V[source.Length];
            // Record the frame from three vertices of the rendered jacket.
            // A guard turns the shoulders slightly while operating the radio.
            var cloth=suit[0];
            int l=0,h=0,f=0;
            for(int j=0;j<cloth.Length;j++){
                V p=cloth[j].p;
                if(p.y<.47f)continue;
                if(l==0||p.x<cloth[l].p.x)l=j;
                if(h==0||p.x>cloth[h].p.x)h=j;
                if(f==0||p.z>cloth[f].p.z)f=j;
            }
            int samples=0;
            for(int j=0;j<3;j++){
                r.pitch=j==0?0:j==1?1.08f:-1.064f;
                if(bot!=null){bot.phase=0;bot.call=j==1?1:0;bot.focus=j==2?1:0;}
                m.count=0;Avatar.Draw(m,r,bot,medium:level==1);
                V root=m.v[l].p,x=(m.v[h].p-root).Unit;
                V y=V.Cross(m.v[f].p-root,x).Unit,z=V.Cross(x,y);
                Assert(y.Length>.99f,"jacket reference");
                float reach=0;
                for(int k=0;k<source.Length;k++){
                    if(source[k].mat!=203+kind)continue;
                    V p=source[k].p,v=m.v[start+k].p;
                    v-=root;
                    v=new V(V.Dot(v,x),V.Dot(v,y),V.Dot(v,z));
                    if(j==0){rest[k]=v;continue;}
                    float shift=(v-rest[k]).Length;
                    if(p.y<-.061f){drift=Math.Max(drift,shift);samples++;}
                    if(p.y>.115f&&p.z>.065f)reach=Math.Max(reach,shift);
                }
                if(j>0)turn=Math.Min(turn,reach);
            }
            Assert(samples>34,"neck anchors "+kind+" "+level);
            total+=samples;
        }
        Assert(turn>.005f && drift<.00002f,"skull turns on stationary collar "+drift+" turn "+turn);
        return string.Format(CultureInfo.InvariantCulture,"Neck seam {0} edges, four heads at two levels, {1} root samples, max drift {2:F3}mm, min face motion {3:F1}mm PASS\r\n",edges,total,1000*drift,1000*turn);
    }
    static void CollarViews(Port world,Dx dx){
        var r=new Round(new Profile(null),world,1,713);
        dx.SetWorld(world,r.Weather);
        var m=new Mesh();
        r.third=true;r.uncovered=true;r.yaw=0;r.pitch=0;r.age=.21f;
        r.pos=new V(0,1.58f,-6.3f);
        void Show(string name,float angle,float height,float focus,float distance,int fov,Target actor=null,bool medium=false){
            m.count=0;Avatar.Draw(m,r,actor,medium:medium);
            V aim=new V(0,focus,-6.26f);
            V at=aim+new V((float)Math.Sin(angle)*distance,height,(float)Math.Cos(angle)*distance);
            V dir=(aim-at).Unit;
            var camera=new Camera(at,(float)Math.Atan2(dir.x,dir.z),(float)Math.Asin(dir.y),fov,(float)dx.W/dx.H);
            dx.Scene(camera,m,m.count,r.age);dx.Save("checks/"+name+".png");
        }
        Show("collarFront",0,0,1.531f,.736f,32);
        Show("collarClose",0,.025f,1.551f,.607f,21);
        Show("collarTurn",-.717f,.019f,1.55f,.759f,32);
        Show("collarSide",1.598f,0,1.515f,.747f,29);
        Show("collarMid",-.717f,.019f,1.55f,.759f,32,null,true);
        Show("collarBody",.49f,-.095f,1.395f,1.284f,38);
        r.pitch=.986f;
        Show("collarUp",-1.174f,.201f,1.548f,.753f,32);
        r.pitch=-1.04f;Show("collarDown",1.605f,.027f,1.507f,.756f,31);
        r.masked=true;r.pitch=.307f;Show("collarCover",-1.45f,.091f,1.48f,.844f,35);
        r.masked=false;r.uncovered=false;r.pitch=0;
        Show("collarGear",.517f,-.021f,1.503f,.903f,34);
        r.gear=6;
        Show("slingFront",0,-.032f,1.513f,.697f,29);
        Show("slingBuckle",.965f,-.042f,1.471f,.618f,23);
        Show("slingMic",-.802f,.007f,1.492f,.689f,26);
        Show("slingSide",-1.487f,-.019f,1.505f,.777f,29);
        r.pitch=.509f;Show("slingLift",-.691f,-.085f,1.515f,.727f,30);
        r.pitch=-.43f;Show("slingTuck",.973f,-.067f,1.459f,.753f,29);
        r.gear=1;r.pitch=0;
        for(int i=0;i<3;i++){
            var actor=new Target{style=i,at=new V(0,1.01f,-6.3f),focus=.27f};
            Show("collarPatrol"+i,.032f,0,1.527f,.828f,32,actor);
            actor.reading=1;Show("collarRead"+i,1.025f,-.115f,1.44f,.875f,33,actor);
        }
    }
}
}
