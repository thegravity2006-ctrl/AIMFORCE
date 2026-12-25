using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
namespace Forge {
static partial class Checks {
    static void Assert(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static void Aim(Round r,V p){
        V d=(p-r.pos).Unit;r.yaw=(float)Math.Atan2(d.x,d.z);r.pitch=(float)Math.Asin(d.y);
    }
    static void Step(Round r,float seconds){
        for(int i=0;i<(int)Math.Ceiling(seconds*100);i++)r.Tick(.01f);
    }
    static void Walk(Round r,float x,float z){
        V goal=new V(x,0,z);
        r.keys[(int)Keys.W]=r.keys[(int)Keys.ShiftKey]=true;
        for(int i=0;i<8000 && !r.done && Round.Range(r.pos,goal)>.12f;i++){
            r.yaw=(float)Math.Atan2(x-r.pos.x,z-r.pos.z);r.Tick(.01f);
        }
        r.ReleaseInput();
        Assert(Round.Range(r.pos,goal)<.13f,"obstructed route to "+x+","+z+" at "+r.pos.x+","+r.feet+","+r.pos.z+" age "+r.age);
    }
    static unsafe void CheckMouse(Port port,Port range){
        Assert(sizeof(MouseLook.Header)==24 && sizeof(MouseLook.Packet)==48,"Win64 mouse packet layout");
        var input=new MouseLook();
        byte* buffer=stackalloc byte[MouseLook.Capacity];
        MouseLook.Packet* packet=(MouseLook.Packet*)buffer;
        *packet=default;
        *(uint*)(buffer+4)=48;*(int*)(buffer+36)=55;*(int*)(buffer+40)=-26;
        var u=new Profile(null);
        var game=new Round(u,port,0,713);
        Point center=new Point(500,400),moved=new Point(555,374);
        var before=game.View(1);
        float initial=game.pitch;
        input.Accept(game,buffer,48);
        Assert(game.yaw>0 && game.pitch>initial,"48-byte mouse motion in a 64-byte buffer");
        var after=game.View(1);
        Assert(after.dir.x>before.dir.x && after.dir.y>before.dir.y,"camera changed on both axes");
        float yaw=game.yaw,pitch=game.pitch;
        input.PointerMoved();input.FinishFrame(game,moved,center);
        Assert(game.yaw==yaw && game.pitch==pitch && !input.Pending,"no duplicate pointer motion");
        input.Accept(game,buffer,uint.MaxValue);input.Accept(game,buffer,40);
        packet->header.bytes=64;input.Accept(game,buffer,48);packet->header.bytes=48;
        packet->header.type=1;input.Accept(game,buffer,48);packet->header.type=0;
        Assert(game.yaw==yaw && game.pitch==pitch && !input.Pending,"ignore malformed and non-mouse data");
        game.third=false;
        packet->flags=1;input.Accept(game,buffer,48);input.PointerMoved();
        input.FinishFrame(game,new Point(445,426),center);
        Assert(Math.Abs(game.yaw)<1e-6 && Math.Abs(game.pitch-initial)<1e-6,"absolute mouse fallback");
        input.PointerMoved();input.Reset();input.FinishFrame(game,moved,center);
        Assert(Math.Abs(game.yaw)<1e-6,"no stale movement after unlock");
        input.PointerMoved();input.FinishFrame(game,moved,center);
        Assert(game.yaw==yaw && game.pitch==pitch,"pointer-only fallback when registered but silent");
        game.Orbit(true);packet->flags=0;input.Accept(game,buffer,48);
        Assert(game.BodyYaw==yaw && game.yaw>yaw,"raw movement in free look");
        game.ReleaseInput();input.Reset();
        Assert(game.yaw==yaw && game.pitch==pitch,"free look release");
        var drill=new Round(u,range,2);
        input.Accept(drill,buffer,48);input.Accept(drill,buffer,48);
        Assert(Math.Abs(drill.yaw-yaw*2)<1e-6 && drill.pitch>0,"multiple raw messages in a frame");
    }
    static void CheckPortrait(){
        for(int i=0;i<4;i++){
            var near=Models.Suit[15+i];
            var mid=Models.MidHead[i];
            Assert(Array.Exists(near,v=>v.mat==216&&v.v<.01f)&&Array.Exists(mid,v=>v.mat==216&&v.v>.8f),"scalp edge and crown "+i);
            foreach(var v in near)if(v.mat==216)
                Assert(v.u>=0&&v.u<=1&&v.v>=0&&v.v<=1&&v.p.y>.048f&&v.p.y<.245f,"scalp coordinates");
            for(int step=0;step<2;step++){
                var skin=step==0?near:mid;
                for(int side=-1;side<2;side+=2){
                    int rim=0,outer=0,cavity=0,ala=0;
                    float low=1,high=0,peak=0,bridge=0;
                    foreach(var v in skin){
                        float x=v.p.x*side,y=v.p.y,z=v.p.z;
                        if(x<0)continue;
                        if(v.mat==18&&x>.1f&&y>.077f&&y<.157f&&Math.Abs(z)<.024f){
                            rim++;
                            Assert(v.n.Length>.92f&&v.n.Length<1.05f,"pinna vertex normal");
                            if(v.n.x*side>0)outer++;
                            low=Math.Min(low,y);high=Math.Max(high,y);
                            peak=Math.Max(peak,x);
                        }
                        if(v.mat!=203+i||x>.023f||y<.082f||y>.107f||z<.102f)continue;
                        if(x<.005f)bridge=Math.Max(bridge,z);
                        if(y>.084f&&y<.092f&&x>.004f&&x<.019f&&v.c.x<.277f)cavity++;
                        if(x>.013f&&y>.091f&&y<.098f&&v.n.z>0)ala++;
                    }
                    string id=" head "+i+" LOD "+step+" side "+side;
                    Assert(peak>.108f&&peak<.124f&&high-low>.052f&&outer>rim*.65f,"ear silhouette"+id);
                    Assert(rim>(step==0?3600:160),"ear mesh"+id);
                    Assert(bridge>.135f&&bridge<.161f&&cavity>(step==0?21:1)&&ala>15,"nose contour"+id+" cavity "+cavity+" ala "+ala);
                }
            }
        }
    }
    static void CheckDetails(Port port){
        CheckPortrait();
        var pose=new Round(new Profile(null),port,1,33);
        var mesh=new Mesh();
        pose.walkZ=pose.motion=1;
        pose.step=(float)Math.PI*.5f;
        Avatar.Draw(mesh,pose);
        Assert(mesh.leftFoot.y>mesh.rightFoot.y+.1f && Math.Abs(mesh.rightFoot.y-.105f)<.005f,"left leg swing and right support");
        pose.step+=(float)Math.PI;
        mesh.count=0;Avatar.Draw(mesh,pose);
        Assert(mesh.rightFoot.y>mesh.leftFoot.y+.1f && Math.Abs(mesh.leftFoot.y-.105f)<.005f,"right leg swing and left support");
        for(int j=0;j<3;j++){
            var a=new Target{style=j,at=V.Y*1.01f};
            var head=Models.Guard[j][16+j];
            int samples=0;
            foreach(var vertex in head){
                if(vertex.mat!=203+j+1)continue;
                V c=vertex.c;
                Assert(c.x>=0 && c.y>=0 && c.z>=0 && c.x<1.1f && c.y<1.1f && c.z<1.1f,"skin pigment bounds");
                samples++;
            }
            Assert(samples>4000,"skin coverage");
            int eyes=0,lit=0;
            foreach(var vertex in head)if(vertex.mat==136){
                eyes++;
                if(vertex.n.z>0)lit++;
            }
            Assert(eyes>1000 && lit>eyes*.51f,"outward cornea "+j+" / "+lit+" / "+eyes);
            int offset=Models.Guard[j][0].Length+Models.Guard[j][14].Length;
            int brow=Array.FindIndex(head,v=>v.mat==72);
            Assert(brow>=0 && Array.Exists(head,v=>v.mat==136) && Array.Exists(head,v=>v.mat==114),"face expression groups");
            mesh.count=0;Avatar.Draw(mesh,pose,a);
            V loose=mesh.v[offset+brow].p;
            a.focus=1;mesh.count=0;Avatar.Draw(mesh,pose,a);
            Assert((loose-mesh.v[offset+brow].p).Length>.0001f,"focus movement");
            int near=mesh.count;
            for(int k=offset;k<offset+head.Length;k++)Assert(mesh.v[k].mat<32 || mesh.v[k].mat>=201 && mesh.v[k].mat<=206 || mesh.v[k].mat==216 || EyeRig.Cornea(mesh.v[k].mat)||LipRig.Surface(mesh.v[k].mat),"expression material decoded");
            mesh.count=0;Avatar.Draw(mesh,pose,a,medium:true);
            int mid=mesh.count;
            Assert(near-mid>head.Length*.45f && Models.MidHead[j+1].Length%3==0,"mid face reduction "+j);
            for(int k=offset;k<offset+Models.MidHead[j+1].Length;k++)
                Assert(mesh.v[k].mat<32||mesh.v[k].mat>=201 && mesh.v[k].mat<=206 || mesh.v[k].mat==216 || EyeRig.Cornea(mesh.v[k].mat)||LipRig.Surface(mesh.v[k].mat),"mid decoded expression");
            mesh.count=0;Avatar.Draw(mesh,pose,a,true);
            Assert(mesh.count<mid && mesh.count>3000,"patrol distance model");
        }
        Assert(Models.Suit.Length==32 && Models.Suit[19].Length>600,"separate helmet");
        for(int j=15;j<=18;j++){
            int whiskers=0;
            foreach(var v in Models.Suit[j])if(v.mat==8 && v.p.y<.056f && v.p.z>.045f)whiskers++;
            Assert(whiskers>(j==15?3200:1000),"jaw grooming "+j);
        }
        foreach(var v in Models.Suit[20])Assert(v.p.y<.34f,"player crown profile");
        Assert(Models.MidHair.Length<Models.Suit[20].Length*.55f && Models.MidHair.Length>1500,"mid hair reduction");
        Assert(Models.MidHead[0].Length<Models.Suit[15].Length*.55f,"mid player face reduction");
        for(int j=15;j<=20;j++){
            if(j==19)continue;
            int hair=0;
            foreach(Vertex v in Models.Suit[j])if(v.mat>=200 && v.mat<203){
                Assert((v.mat==201||v.mat==202) && v.u>=0 && v.u<=1 && v.v>=0 && v.v<=1,"strand coordinates");
                Assert(v.p.y>.04f && v.p.y<.38f && Math.Abs(v.p.x)<.18f && Math.Abs(v.p.z)<.2f,"groom envelope");
                hair++;
            }
            Assert(hair>3000,"hair patches "+j);
        }
        pose.uncovered=true;
        mesh.count=0;Avatar.Draw(mesh,pose);
        int hairCount=mesh.count;
        pose.masked=true;
        mesh.count=0;Avatar.Draw(mesh,pose);
        int visorCount=mesh.count;
        pose.masked=false;pose.uncovered=false;
        mesh.count=0;Avatar.Draw(mesh,pose);
        Assert(mesh.count-Models.Suit[19].Length==hairCount-Models.Suit[20].Length && visorCount!=hairCount,"one headwear mesh per state");
        int clearCount=mesh.count;
        pose=new Round(pose.user,port,1,36);
        mesh.count=0;Avatar.Draw(mesh,pose);
        Assert(mesh.count==clearCount+Models.Suit[21].Length,"storm pack equips in rain");
        foreach(Vertex v in Models.Suit[21])Assert(Math.Abs(v.p.x)<.19f&&v.p.y>.07f&&v.p.y<.56f&&v.p.z<-.131f,"storm fly extent");
        Assert(Array.Exists(Models.Suit[21],v=>v.mat==207) && Array.Exists(Models.Suit[21],v=>v.mat==208),"weather shell and reflective cord");
        pose=new Round(pose.user,port,1,33);mesh.count=0;Avatar.Draw(mesh,pose);
        Assert(mesh.count==clearCount,"remove rain cover");
        var stopped=new Round(new Profile(null),port,1,33);
        stopped.pos=new V(-46,1.58f,38.5f);
        stopped.keys[(int)Keys.W]=true;
        Step(stopped,1);
        float phase=stopped.step;
        Step(stopped,.5f);
        Assert(stopped.pos.z>40.3f && stopped.pos.z<40.55f && stopped.step==phase && stopped.motion<.01f,"wall stops stride");
        // Check solids above the original plinth at three interior fixtures.
        Assert(!port.CanStand(-34.2f,53.84f,1.4f,1.79f),"shelving");
        Assert(!port.CanStand(51.8f,100.84f,1.4f,1.79f),"pump");
        Assert(!port.CanStand(-22.2f,177.4f,Port.Deck+1.4f,1.79f),"control screen");
        byte Light(float x,float z,int ch)=>port.field[((int)((z+520)*4)*Port.FieldSize+(int)((x+360)*4))*4+ch];
        Assert(Light(-42,48,3)==255 && Light(0,0,3)==0,"indoor mask");
        Assert(Light(-37.5f,48,1)>220 && Light(44,95,2)>125,"warm and cool lamps");
    }
    static void CheckTours(Round r,bool screenshots,Action<string,V,V> shoot=null){
        V parked=r.pos;
        var active=r.targets.ToArray();
        for(int number=1;number<=8;number++){
            Target a=Array.Find(active,t=>t.tour!=null && t.tour.number==number);
            Assert(a!=null,"patrol missing in room "+number);
            var tour=a.tour;
            r.targets.Clear();r.targets.Add(a);
            V room=r.port.camps[number-1].at;
            V P(float x,float y,float z)=>Port.GalleryPoint(room,number,x,y,z);
            r.pos=P(-3,1.58f,-2);r.feet=room.y;
            bool called=false,read=false,up=false,down=false;
            float top=room.y+Port.GalleryHeight;
            for(int j=0;j<2400;j++){
                V old=a.at;
                r.TourStep(a,.025f);
                float floor=a.at.y-1.01f;
                float height=floor-room.y;
                Assert(Math.Abs(a.at.y-old.y)<=.2f && Round.Range(old,a.at)<.034f,"patrol step "+number);
                Assert(r.port.CanStand(a.at.x,a.at.z,floor,1.8f) && Math.Abs(r.port.Ground(a.at.x,a.at.z,floor+.01f)-floor)<.005f,"patrol contact "+number);
                if(height>.01f && height<3 && j%8==0){
                    V f=V.X*Port.GallerySide(number)*tour.sign;
                    V standing=a.at-V.Y*1.01f;
                    var pose=StairPose.Find(r,standing,f,true);
                    Assert(pose.mix>0,"stair pose blend");
                    V contact=pose.Parcel(standing);
                    float slot=(contact.x-room.x)*Port.GallerySide(number)-Port.FlightX;
                    Assert(Math.Abs(contact.y-room.y-Port.Riser*(float)Math.Ceiling(slot/Port.Going)-.015f)<.002f,"bag on steel tread");
                    int fixedFoot=((int)Math.Floor(pose.step+.5f)&1)==0?1:-1;
                    V source=standing+V.Y*.105f;
                    V sole=pose.Plant(source,standing,V.Cross(V.Y,f),f,fixedFoot,1,0);
                    float expected=source.y*(1-pose.mix)+(contact.y+.097f)*pose.mix;
                    Assert(Math.Abs(sole.y-expected)<.002f,"alternating foot lock at "+pose.step+" y "+sole.y+" parcel "+contact.y);
                }
                if(a.call>.95f && !called){
                    Assert(Math.Abs(floor-room.y)<.01f,"radio at door");
                    if(screenshots && number==1){
                        shoot("checkin",a.at+new V(-.62f,.61f,-1.15f),a.at+V.Y*.397f);
                        shoot("radio",a.at+new V(.52f,.64f,-.92f),a.at+V.Y*.438f);
                    }
                    called=true;
                }
                if(a.reading>.95f && !read){
                    Assert(Math.Abs(floor-top)<.01f,"check wrist upstairs");
                    if(screenshots && number==1){
                        shoot("wrist",a.at+new V(.064f,1.041f,.53f),a.at+new V(.294f,.33f,.037f));
                        shoot("watch",a.at+new V(.94f,.71f,-.73f),a.at+V.Y*.365f);
                        shoot("window",a.at+new V(-.52f,.73f,-1.51f),a.at+V.Y*.266f);
                    }
                    read=true;
                }
                if(height>1.59f && height<1.86f && tour.sign>0 && !up){
                    up=true;
                    if(screenshots && number==1){
                        shoot("ascending",P(2.27f,2.41f,-1.96f),a.at-V.Y*.062f);
                        shoot("stairsback",P(1.62f,2.61f,-3.91f),a.at-V.Y*.149f);
                    }
                }
                if(height>2.21f && height<2.32f && tour.sign<0 && !down){
                    down=true;
                    if(screenshots && number==1){
                        shoot("descending",P(1.86f,2.07f,-3.8f),a.at-V.Y*.119f);
                        shoot("stairside",P(3.61f,3.27f,-1.68f),a.at-V.Y*.16f);
                    }
                }
                if(called && read && up && down && tour.returnTrip)break;
            }
            Assert(called && read && up && down && tour.returnTrip,"complete gallery patrol "+number+" "+a.at.x+", "+a.at.y+", "+a.at.z+" node "+tour.node);
            // The player blocks a narrow stair. Wait briefly, then reverse without intersecting.
            tour.Begin(a,1,1);tour.pause=0;
            r.pos=P(3.22f,2.5f,Port.FlightZ);r.feet=room.y+.98f;
            bool yielded=false;
            for(int j=0;j<175;j++){
                r.TourStep(a,.025f);
                Assert(Round.Range(a.at,r.pos)>.714f,"patrol player overlap");
                if(tour.sign<0)yielded=true;
            }
            Assert(yielded,"patrol waiting on stair");
            if(number==1){
                tour.Begin(a,0,1);tour.pause=2;a.call=a.reading=0;
                r.pos=tour.path[1]+V.Y*1.58f;r.feet=room.y;
                a.spotted=true;
                for(int i=0;i<40;i++)r.TourStep(a,.025f);
                Assert(a.call>.97f && a.reading==0,"radio on approach");
                a.spotted=false;
            }
        }
        r.pos=parked;r.feet=parked.y-1.58f;
        r.targets.Clear();r.targets.AddRange(active);
    }
    static void CheckGalleries(Round raid){
        var port=raid.port;
        raid.targets.Clear(); // Isolate traversal and use normal movement/contact resolution.
        for(int i=0;i<8;i++){
            V room=port.camps[i].at;
            int side=Port.GallerySide(i+1);
            V P(float x,float y,float z)=>Port.GalleryPoint(room,i+1,x,y,z);
            void Place(float x,float z){
                raid.feet=room.y;raid.pos=P(x,1.58f,z);
                raid.grounded=true;
                Assert(!port.Blocked(raid.pos),"gallery spawn "+i);
            }
            void To(float x,float z){
                V b=P(x,0,z);Walk(raid,b.x,b.z);
            }
            V upper=port.galleries[i];
            Assert(Round.Range(upper,raid.loot[100+i].at)<.01f,"gallery parcel slot");
            raid.pos=new V(upper.x,room.y+1.58f,upper.z);
            raid.feet=room.y;
            Assert(!raid.CanCollect(100+i),"cannot collect through floor");
            Place(0,-6.5f);To(0,-3.8f);To(7.5f,-3.8f);
            Assert(Math.Abs(raid.feet-room.y-Port.GalleryHeight)<.025f,"16-step ascent "+i);
            float access=(upper.z-room.z)*side-1.65f;
            To(7.5f,access);
            Assert(raid.Nearest()==100+i && raid.CanCollect(100+i),"upper priority "+i);
            V outside=P(8.98f,Port.GalleryHeight,0);
            Assert(!port.CanStand(outside.x,outside.z,outside.y,1.79f),"sill collision");
            V balcony=P(6.42f,Port.GalleryHeight,0);
            Assert(!port.CanStand(balcony.x,balcony.z,balcony.y,1.79f),"gallery railing");
            Assert(port.Trace(P(7.49f,4.62f,0),V.X*side,1.96f)>1.89f,"open observation bay");
            raid.bag.Clear();raid.value=0;raid.Interact();Step(raid,5.05f);raid.TakeAll();
            Assert(raid.loot[100+i].empty && raid.collected==i+1,"gallery search "+i);
            To(7.5f,-3.8f);To(0,-3.8f);To(0,-6.37f);
            Assert(raid.grounded && Math.Abs(raid.feet-room.y)<.021f,"gallery descent "+i);
            Place(9.32f,0);To(5.68f,0);To(9.32f,0);
        }
    }
    static void CheckWatches(Round r){
        var active=r.targets.ToArray();V parked=r.pos;float oldFeet=r.feet;
        r.pos=new V(330,30,190);r.feet=28;
        foreach(var b in r.port.blocks){
            var a=Array.Find(active,t=>t.tour!=null&&t.tour.block==b);
            Assert(a!=null,"new post "+b.index);
            r.targets.Clear();r.targets.Add(a);
            for(int floor=0;floor<b.floors-1;floor=b.Upper&&floor==0?2:floor+1){
                var tour=a.tour=new GalleryTour(b,floor,new Random(5));
                tour.Begin(a,0,1);
                bool upper=false,parcel=false;
                int detour=0;
                for(int j=0;j<5200&&!tour.returnTrip;j++){
                    r.TourStep(a,.025f);
                    var foot=a.at-V.Y*1.01f;
                    if(tour.node==(tour.sign<0?4:5))detour|=tour.sign<0?2:1;
                    if(tour.node==2&&tour.sign<0&&Math.Abs(foot.y-tour.path[3].y)<.01f)upper=true;
                    if(!parcel&&foot.y>tour.path[0].y+.65f){
                        var pose=StairPose.Find(r,foot,V.Z,true);
                        var drop=pose.Parcel(foot);
                        Assert(pose.alongZ&&pose.mix>.95f&&Math.Abs(drop.y-r.port.Ground(drop.x,drop.z,drop.y+.015f)-.015f)<.02f,"new step contact "+b.index);
                        parcel=true;
                    }
                }
                Assert(upper&&parcel&&detour==3&&tour.returnTrip&&Math.Abs(a.at.y-tour.path[0].y-1.01f)<.03f,"post round trip "+b.index+" level "+floor+" at "+a.at.x+","+a.at.y+","+a.at.z);
            }
        }
        r.targets.Clear();r.targets.AddRange(active);r.pos=parked;r.feet=oldFeet;
    }
    static void CheckDistricts(Round r){
        Assert(r.port.blocks.Count==36,"one expanded block per district");
        Assert(r.port.frontCount==36&&r.port.aprons==28&&r.port.streetVertices>50000&&r.port.streetVertices<410000,"frontage coverage and budget");
        r.targets.Clear();r.ReleaseInput();
        foreach(var b in r.port.blocks){
            r.age=0;r.grounded=true;r.feet=b.at.y;
            if(!b.Upper){
                for(int row=0;row<=23;row++)for(int col=-1;col<=1;col++){
                    V probe=b.P(col*.79f,1.58f,-b.D-.27f*row);
                    Assert(!r.port.Blocked(probe),"forecourt crossing "+b.index+" / "+row+" / "+col);
                }
            }
            V start=b.Upper?b.Path(0)[0]:b.P(0,0,-b.D-6.15f);
            r.pos=start+V.Y*1.58f;
            void Go(V p){
                r.keys[(int)Keys.W]=r.keys[(int)Keys.ShiftKey]=true;
                for(int j=0;j<650&&Round.Range(r.pos,p)>.052f;j++){
                    r.yaw=(float)Math.Atan2(p.x-r.pos.x,p.z-r.pos.z);r.Tick(.01f);
                }
                r.ReleaseInput();Step(r,.1f);
                Assert(Round.Range(r.pos,p)<.082f&&Math.Abs(r.feet-p.y)<.065f,"wing "+b.index+" route "+p.x+","+p.y+","+p.z+" stopped "+r.pos.x+","+r.feet+","+r.pos.z);
            }
            void Search(int k){
                V cache=b.supplies[k],centre=new V(b.at.x,cache.y-.026f,cache.z);
                Go(centre);Go(cache+new V(b.sign*1.45f,-.026f,0));
                int id=r.loot.FindIndex(a=>(a.at-cache).Length<.01f);
                Assert(id>=0&&r.CanCollect(id),"reachable room "+b.index+" level "+k);
                Go(centre);
                float y=centre.y-b.at.y,z=b.Passage(k+b.First);
                Go(b.P(0,y,z));Go(b.P(b.Bypass,y,z));Go(b.P(b.Bypass,y,3.24f));Go(b.P(0,y,3.24f));
                Assert(!r.port.CanStand(b.P(b.Upper?-2.51f:-1.68f,0,0).x,b.at.z,centre.y,1.79f),"solid wall beside passage");
            }
            if(!b.Upper){Search(0);Go(b.P(0,0,-3.78f));}
            var paths=new System.Collections.Generic.Stack<V[]>();
            for(int f=0;f<b.floors-1;f=b.Upper&&f==0?2:f+1){
                V[] path=b.Path(f);paths.Push(path);
                foreach(V node in path)Go(node);
                Search((b.Upper&&f==0?2:f+1)-b.First);Go(path[3]);
            }
            while(paths.Count>0){
                var path=paths.Pop();
                for(int j=3;j>=0;j--)Go(path[j]);
            }
            if(!b.Upper){Go(b.P(0,0,-3.78f));Go(start);}
        }
    }
    static void TestBasin(Port port,Profile u){
        var scenarios=new System.Collections.Generic.HashSet<string>();
        for(int trial=1;trial<=12;trial++){
            var raid=new Round(u,port,0,trial*873);
            Assert(port.vaneCount==26 && port.routes.Count==13,"wind instruments");
            foreach(var pair in port.routes){
                Assert(pair.number==port.routes.IndexOf(pair)+1,"line code");
                Assert(pair.Heading(false)!=pair.Heading(true),"reversed board direction");
                Assert(pair.Destination(port,false)==port.District(pair.b) && pair.Destination(port,true)==port.District(pair.a),"board districts");
            }
            Assert(port.lanes.Count==28&&port.annexes.Count==28,"annexes and access lanes");
            float[] porchU={5.812f,4.622f,6.23f,5.533f,5.721f,4.289f};
            float[] porchV={.841f,1.784f,.624f,.721f,.878f,1.335f};
            for(int hallId=8;hallId<port.camps.Count;hallId++){
                var hall=port.camps[hallId];
                int flip=Port.HallSide(hall.at,port.generation);
                for(int dir=-1;dir<=1;dir+=2){
                    float ax=hall.at.x+3.987f*dir,az=hall.at.z+dir*flip*5.045f;
                    Assert(!port.CanStand(ax,az,0,1.79f),"hall partition");
                    Assert(port.CanStand(hall.at.x+dir*3.05f,az,0,1.79f),"clear hall aisle");
                    Assert(!port.CanStand(hall.at.x+dir*5.9f,hall.at.z+dir*7.67f,3.85f,1.79f),"shelter collision");
                    Assert(port.CanStand(hall.at.x,hall.at.z+dir*7.55f,0,1.79f)&&port.CanStand(hall.at.x+dir*9,hall.at.z,0,1.79f),"hall doorways");
                    for(int wing=-1;wing<=1;wing+=2)
                        Assert(!port.CanStand(hall.at.x+wing*porchU[hall.kind],hall.at.z+dir*(7+porchV[hall.kind]),0,1.79f),"porch fixtures");
                }
            }
            Assert(port.signedCorners==96&&port.driveMouths==28&&port.roadLamps.Count>=24,"street fixtures "+port.roadLamps.Count);
            for(int h=0;h<6;h++)Assert(Math.Abs(Port.Highway(false,h,-4.001f)-Port.Highway(false,h,-4))<.002f,"smooth final bend");
            foreach(var lamp in port.roadLamps){
                Assert(lamp.y>6.99f&&lamp.y<8.24f,"lamp height");
                foreach(var line in port.routes)Assert(Round.Range(lamp,line.a)>4.88f&&Round.Range(lamp,line.b)>4.88f,"clear dismount");
            }
            foreach(V p in port.annexes)foreach(int side in new[]{-1,1}){
                float s=Math.Sign(port.camps[8+port.annexes.IndexOf(p)].at.x-p.x);
                Assert(port.CanStand(p.x+side*3.88f,p.z,0,1.79f)&&port.CanStand(p.x+s*1.85f,p.z+side*4.9f,0,1.79f),"annex door access");
                Assert(!port.CanStand(p.x-1.67f*s,p.z+4.02f,0,1.79f),"locker collision");
                Assert(!port.CanStand(p.x+3.166f*s,p.z+2.913f,0,1.79f),"service station collision");
                // Walk a whole aisle through both end doors, including the new rack and the central crate.
                for(int sampleIndex=0;sampleIndex<=40;sampleIndex++){
                    float aisleZ=p.z+side*sampleIndex*.15f;
                    Assert(port.CanStand(p.x+1.85f*s,aisleZ,0,1.79f),"clear aisle through service station");
                }
                float sourceZ=p.z+2.913f;
                var viewRay=new V(p.x+1.85f*s,1.38f,sourceZ);
                Assert(port.Boom(viewRay,V.X*s,4f)<1.89f,"side station/window camera limit");
                Assert(port.CanStand(p.x+4.47f*s,p.z,0,1.79f)&&port.Ceiling(p.x+4.47f*s,p.z,0)>2.66f&&port.Ceiling(p.x+4.47f*s,p.z,0)<3.65f,"entrance clearance");
                int tx=(int)((p.x+360)*4),tz=(int)((p.z+520)*4);
                Assert(port.field[4*(tz*Port.FieldSize+tx)+3]>223,"service room light mask");
            }
            for(int road=0;road<10;road++){
                bool across=road<4;int index=across?road:road-4;
                for(int t=across?-335:-481;t<(across?335:-24);t++){
                    V pt=Port.HighwayPoint(across,index,t);
                    Assert(port.Terrain(pt.x,pt.z)<.004f&&port.CanStand(pt.x,pt.z,0,1.8f),"trunk road slope or obstacle "+road+" "+t);
                }
            }
            foreach(var lane in port.lanes){
                Assert(port.Blocked(lane.post+V.Y*1.58f),"direction sign post");
                Assert(lane.Top-lane.Bottom>=9&&lane.Top-lane.Bottom<=14,"flared opening");
                Assert(Math.Abs(lane.start.x-Port.TrunkX(lane.road,lane.start.z)-lane.Side*4.31f)<.001f,"road/drive link");
                for(int m=-3;m<=3;m++){
                    V corner=new V(Port.TrunkX(lane.road,lane.start.z+m),0,lane.start.z+m)+V.X*(lane.Side*4);
                    Assert(port.CanStand(corner.x,corner.z,0,1.8f),"clear turning apron");
                }
                Assert(Math.Abs(lane.end.x-port.camps[lane.camp].at.x)<26.5f,"drive touches apron");
                for(int j=0;j<=22;j++){
                    V p=lane.At(j/22f);
                    Assert(port.Terrain(p.x,p.z)<.004f && port.CanStand(p.x,p.z,0,1.8f),"access lane obstructed "+lane.camp+" trial "+trial+" kind "+port.blocks[lane.camp].theme+" sample "+j+" local "+(p.x-port.blocks[lane.camp].at.x)*port.blocks[lane.camp].sign+","+(p.z-port.blocks[lane.camp].at.z));
                }
            }
            Assert(port.aspenCount>32 && port.cragCount>20 && port.grassCount>6000,"tree and grass coverage");
            foreach(V center in new[]{port.firstCrag,port.firstAspen})
                Assert(!port.CanStand(center.x,center.z,center.y,1.78f),"rock/tree collision");
            Assert(raid.loot.Count>=166 && port.suites.Count==8 && port.galleries.Count==8 && raid.targets.Count>=80 && raid.operatorCount>=8 && port.camps.Count==36,"raid population "+trial);
            if(trial==1){
                Assert(!port.CanStand(339,42,0,1.8f)&&!port.CanStand(0,-485,0,1.8f),"compact map bounds");
                var agent=raid.targets.Find(a=>a.Elite&&Round.Range(a.at,raid.pos)>80);
                int id=agent.scavenge;var stock=raid.loot[id].contents;int initial=stock.Count;
                Step(raid,7);
                Assert(agent.carry.Count==1&&stock.Count==initial-1,"operator transfers real item");
                var piece=agent.carry[0];raid.DropCache(agent,agent.origin);var dropped=raid.loot[raid.loot.Count-1];
                Assert(dropped.contents.Exists(t=>t.item==Cargo.Product(2,agent.ArmorLevel))&&dropped.contents.Exists(t=>t.item==Cargo.Product(3,agent.HelmetLevel))&&dropped.operatorBag&&dropped.contents.Contains(piece)&&agent.carry.Count==0,"operator cache recovery");
                raid.loot.RemoveAt(raid.loot.Count-1);
                raid=new Round(u,port,0,trial*873);
            }
            Assert(!port.Blocked(raid.pos),"spawn obstruction "+trial);
            Assert(raid.targets.Exists(a=>{
                V q=a.at+V.Y*.35f-raid.pos;
                return q.z>4&&q.Length<18&&Math.Abs(q.x)<q.z*.8f&&port.Trace(raid.pos,q.Unit,q.Length)>=q.Length-.01f;
            }),"opening patrol visible "+trial);
            Assert(raid.landing>=8&&raid.highlights.Length==3&&raid.siteMask!=0,"entry exit generation");
            foreach(var mark in raid.highlights)if(mark!=null)Assert(mark.door<0&&mark.type!=8&&mark.type!=3,"high value map markers only");
            foreach(var crate in raid.loot){
                Assert(crate.contents.Count>=(crate.type==8?1:2)&&crate.contents.Count<=5,"random container size");
                var items=new System.Collections.Generic.HashSet<int>();
                foreach(var cargo in crate.contents)Assert(items.Add(cargo.item)&&cargo.value==Profile.Price[cargo.item],"unique priced items");
            }
            Assert(scenarios.Add(raid.pos.x+" "+raid.pos.z+" "+raid.loot[17].value+" "+raid.exits[0].x+" "+port.camps[11].kind),"repeated roll");
            foreach(var e in raid.exits)Assert((e.z>=-146)!=(raid.insertion.z>=-146)&&!port.Blocked(e+V.Y*1.58f) && Round.Range(raid.pos,e)>=193,"exit distance");
            for(int i=0;i<raid.loot.Count;i++){
                var site=raid.loot[i];
                V at=site.at;bool access=false;
                if(site.door>=0){
                    var room=port.suites[site.door];
                    for(int m=0;m<9;m++)Assert(port.CanStand(room.Approach.x,room.Approach.z-m*.37f,0,1.79f),"free door approach");
                    Assert(!port.CanStand(room.Approach.x,room.Door.z-.819f,3.1f,1.79f),"entry canopy collision");
                    Assert(!port.CanStand(room.Door.x,room.Door.z,0,1.8f)&&!room.open,"card door locked");
                    room.open=true;
                    Assert(port.CanStand(room.Door.x,room.Door.z,0,1.8f),"card door unlocked");
                }
                for(int j=0;j<8;j++){
                    float t=j*.785398f;
                    raid.feet=at.y-.026f;raid.pos=at+new V((float)Math.Sin(t)*1.42f,1.56f,(float)Math.Cos(t)*1.42f);
                    if(!port.Blocked(raid.pos) && raid.CanCollect(i)){
                        float ground=port.Ground(raid.pos.x,raid.pos.z,raid.feet+.03f);
                        if(Math.Abs(ground-raid.feet)<.036f){access=true;break;}
                    }
                }
                if(site.door>=0)port.suites[site.door].open=false;
                Assert(access,"loot access "+i+" trial "+trial+" "+at.x+","+at.z);
            }
            CheckTours(raid,false);
            if(trial==1){raid.wornItems[0]=Round.NewItem(default,3,61);CheckWatches(raid);CheckGalleries(raid);CheckDistricts(raid);}
            foreach(var line in port.routes)for(int j=0;j<=100;j++){
                V at=line.Foot(j/100f);
                Assert(port.CanStand(at.x,at.z,at.y,1.8f),"cable obstruction "+port.routes.IndexOf(line)+" trial "+trial+" at "+at.x+","+at.z);
            }
        }
        var ferry=new Round(u,port,1,36);
        foreach(var line in port.routes){
            ferry.pos=line.a+V.Y*1.58f;ferry.feet=line.a.y;
            foreach(bool reverse in new[]{false,true}){
                Assert(!port.Blocked(ferry.pos),"station obstructed "+port.routes.IndexOf(line));
                ferry.Interact();
                Assert(ferry.ride==line && ferry.reverse==reverse,"board");
                Step(ferry,Round.LiftTime*.47f);
                Assert(ferry.Progress==0 && ferry.feet>ferry.RideStart.y+2,"lift");
                Step(ferry,ferry.railDuration*.5f-ferry.railTime);
                V centre=line.Foot(ferry.CablePosition);
                Assert(Math.Abs(ferry.Progress-.5f)<.004f && ferry.SpeedFraction>.999f && (centre+V.Y*1.58f-ferry.pos).Length<.003f,"cable following");
                float track=ferry.CableYaw;
                ferry.Look(345,-142);
                Assert(ferry.CableYaw==track && Math.Abs(ferry.yaw-track)>.1f,"camera independent of carriage");
                Step(ferry,ferry.railDuration-ferry.railTime-Round.LiftTime*.49f);
                Assert(ferry.Progress>.999f && ferry.SpeedFraction==0 && ferry.feet>ferry.RideEnd.y,"braking");
                Step(ferry,Round.LiftTime*.5f+.12f);
                Assert(ferry.ride==null && ferry.grounded && Round.Range(ferry.pos,reverse?line.a:line.b)<.01f,"dismount");
            }
        }
        ferry.Interact();Step(ferry,3);ferry.Jump();Step(ferry,3);
        Assert(ferry.ride==null && ferry.grounded,"drop from cable");
        // Seed 713 is kept as a real movement regression: spawn, outdoor supply, 
        // southern highway, eastern cable and the high deck. No position warps.
        var play=new Round(u,port,0,713);
        play.wornItems[0]=Round.NewItem(default,3,61);
        V spawn=play.pos;int parcel=play.Nearest();V supply=play.loot[parcel].at;
        Walk(play,supply.x,supply.z-1.61f);
        play.Interact();Step(play,1.6f);if(play.Choosing)play.Take(0,true);play.TakeAll();
        Assert(play.value>0,"first camp supply "+parcel+" "+play.loot[parcel].source+" "+play.loot[parcel].name+" "+play.loot[parcel].contents.Count+" "+play.notice+" "+play.collected);
        Walk(play,spawn.x,spawn.z);Walk(play,spawn.x,Port.Highway(true,1,spawn.x));
        for(float x=spawn.x+5;x<190;x+=5)Walk(play,x,Port.Highway(true,1,x));
        Walk(play,192,-348);
        for(float z=-343;z<=-108;z+=5)Walk(play,Port.Highway(false,4,z),z);
        Walk(play,234,-108);Walk(play,234,-93);
        play.Interact();Assert(play.ride!=null,"walk to eastern cable");
        Step(play,play.railDuration+.2f);
        Walk(play,229,161);V goal=play.Exit;
        Assert(goal.z>154&&goal.x>0,"deck extraction fixture "+goal.x+","+goal.z);
        Walk(play,goal.x,161);
        Walk(play,goal.x,goal.z);Step(play,2.6f);
        Assert(play.done && play.win && play.secured>0,"full route from actual spawn, seed 713");
        var loss=new Round(u,port,0,1001);loss.wornItems[0]=Round.NewItem(default,3,61);
        var f=loss.loot[0];loss.pos=f.at+new V(0,1.55f,-1.47f);loss.Interact();Step(loss,.42f);
        float openTime=f.openTime;Assert(openTime>.36f,"lid moves during search");
        loss.pos=new V(0,1.58f,0);Step(loss,.05f);
        Assert(f.openTime>0 && f.openTime<openTime,"smooth close on cancel");
        Step(loss,.51f);Assert(f.openTime==0,"restored after cancellation");
        Assert(!loss.Choosing && loss.value==0 && !f.empty,"range cancels search");
        loss.pos=f.at+new V(0,1.55f,-1.47f);loss.Interact();Step(loss,5.05f);long vault=u.vault;
        Assert(loss.Choosing&&loss.value==0,"no automatic collection");
        loss.Take(1);int original=loss.value;loss.CloseCase();loss.Interact();
        Assert(loss.Choosing&&original>0&&loss.value==original,"resume opened case");
        loss.PutBack();Assert(loss.bag.Count==0&&loss.value==0,"put back");
        loss.TakeAll();
        Assert(f.empty && f.openTime>=Round.SearchTime,"empty lid stays open");
        loss.wornItems[0]=null;loss.Finish(false);Assert(loss.value>0 && u.vault==vault && loss.secured==0,"unsecured loot");
    }
    public static void Run(){
        Directory.CreateDirectory("checks");
        var port=new Port(true);var range=new Port();

        var u=new Profile(null);
        var scene=new Scene();
        string log="AimForge Desktop verification\r\n";
        var crate=new Mesh();
        for(int i=0;i<Round.Items.Length;i++){
            int type=i%3;
            crate.count=0;SupplyCases.Draw(crate,default,type,2,true,2,i);
            int baseline=crate.count;
            crate.count=0;SupplyCases.Draw(crate,default,type,2,false,.96f,i);
            Assert(crate.count>baseline+36,"cargo geometry "+i);
            for(int k=0;k<crate.count;k++){
                V p=crate.v[k].p;
                Assert(Math.Abs(p.x)<.83f && Math.Abs(p.z)<.82f && p.y>=-.001f && p.y<1.6f,"cargo envelope "+i);
            }
        }
        log+="Seven fixed case designs, 65 item identifiers, smooth lid cancellation and open state PASS\r\n";
        crate.count=0;
        SupplyCases.Draw(crate,default,3,1,false,0,0,true);
        Assert(crate.count>300,"stair parcel geometry");
        for(int i=0;i<crate.count;i++)Assert(Math.Abs(crate.v[i].p.x)<Port.Going*.5f,"parcel fits tread");
        Assert(port.distantPines>1800,"valley tree line");
        foreach(float level in new[]{Port.CanalLevel,Port.BasinLevel}){
            var cam=new Camera(new V(-2,level+3,14),.37f,-.27f,70,1.77778f);
            var mirrored=Dx.Reflect(cam,level);
            V p=new V(4,level,27);
            cam.Project(p,1440,810,out float x,out float y);
            mirrored.Project(p,1440,810,out float xx,out float yy);
            Assert(Math.Abs(x-xx)+Math.Abs(y-yy)<.001f,"reflection invariant on surface");
            Assert(Math.Abs(mirrored.eye.y-level+3)<.001f && mirrored.dir.y>0,"reflected eye and pitch");
        }
        CheckGuides(port);
        CheckBenchGeometry();
        log+="28 annexes, 6 tool sets, case and cabinet collision, open gaps, worktop contact maps and task lights PASS\r\n";
        log+="Six room types, eight room numbers, approach lighting, plaque collision and threshold clearance PASS\r\n";
        log+="Two-way stair signs, concourse skips, installed case collision and floor illumination PASS\r\n";
        CheckWindowBays(port);
        log+="Six window stations, twelve equipment variants, task lights, fixture hits and approach lanes PASS\r\n";
        CheckLipRig();
        log+="Four heads, two resolutions, 49 lip columns, seal, speech, stride, aim and jaw weights PASS\r\n";
        CheckLids();
        log+="Four sets of curved eyelids, off-axis fixation, iris scale and full blink coverage PASS\r\n";
        CheckDetails(port);CheckStride(port);CheckRidges(port);
        log+=CheckNeck(port);
        log+="Helmet cradle outward normals and seventeen webbing sections PASS\r\n";
        log+=CheckBank(port);
        log+=CheckDescent(port);
        log+=CheckCarry(port);
        log+="Three gaits, foot contact, sprint flight, grade bounds and line clearance PASS\r\n";
        log+="Alternating foot contact, stride against a wall, rack, pump, console, indoor mask and lighting PASS\r\n";
        TestBasin(port,u);
        InspectSearchRoutes(port);
        log+="Indoor rivals, real stair movement and supply transfer in 36 buildings, alternate routes, cover, live price markers, light tiles and protected player searches PASS\r\n";
        var athlete=new Round(new Profile(null),port,1,713);
        void ForwardJump(Round runner){
            runner.keys[(int)Keys.W]=true;runner.Jump();runner.keys[(int)Keys.W]=false;
        }
        athlete.pos=new V(-6.85f,1.58f,5.61f);ForwardJump(athlete);
        Assert(athlete.Climbing&&athlete.Vaulting,"low vault begins");
        for(int n=0;n<101;n++){athlete.Tick(.01f);Assert(port.CanStand(athlete.pos.x,athlete.pos.z,athlete.feet,1.79f-.52f*athlete.duck),"vault clearance");}
        Assert(athlete.grounded&&athlete.pos.z>7.49f&&athlete.health==100,"vault lands");
        athlete.pos=new V(-14,1.58f,4.92f);ForwardJump(athlete);
        Assert(athlete.Climbing&&!athlete.Vaulting,"pallet step");
        Step(athlete,1.2f);Assert(athlete.grounded&&Math.Abs(athlete.feet-1.57f)<.005f,"pallet landing");
        athlete.keys[(int)Keys.W]=true;Step(athlete,.175f);athlete.Jump();athlete.ReleaseInput();
        Assert(athlete.Climbing&&!athlete.Vaulting,"second climb");
        Step(athlete,1.1f);Assert(athlete.grounded&&Math.Abs(athlete.feet-2.88f)<.005f,"container landing");
        athlete=new Round(new Profile(null),port,1,713);
        athlete.pos=new V(-14.73f,1.58f,4.13f);Assert(!port.Blocked(athlete.pos),"air catch start");athlete.keys[(int)Keys.Space]=athlete.keys[(int)Keys.W]=true;
        athlete.Jump();Assert(!athlete.Climbing&&!athlete.grounded,"forward jump before edge");
        Step(athlete,.22f);Assert(athlete.Climbing,"catch approaching edge while holding space");athlete.ReleaseInput();
        Step(athlete,1.2f);Assert(athlete.grounded&&Math.Abs(athlete.feet-1.57f)<.005f,"air catch landing");
        athlete=new Round(new Profile(null),port,1,713);
        athlete.pos=new V(0,1.58f,21.4f);ForwardJump(athlete);Assert(!athlete.Climbing,"no vault into open water");
        athlete=new Round(new Profile(null),port,1,713);
        athlete.pos=new V(-11,1.58f,.9f);ForwardJump(athlete);Assert(!athlete.Climbing,"no climb through double container");
        var dropper=new Round(new Profile(null),port,0,713);
        dropper.targets.Clear();
        void Drop(float h){
            dropper.pos=new V(0,h+1.58f,0);dropper.grounded=false;dropper.feet=h;dropper.vy=0;Step(dropper,1.8f);
        }
        Drop(3.3f);Assert(dropper.health==100&&dropper.grounded,"small drop");
        Drop(6);Assert(dropper.health==100-Round.FallCost(6)&&dropper.health>0,"graded fall damage");
        Drop(14);Assert(dropper.done&&!dropper.win&&dropper.health==0,"lethal fall");
        var zip=new Round(new Profile(null),port,0,713);zip.targets.Clear();
        zip.pos=port.routes[0].a+V.Y*1.58f;zip.feet=port.routes[0].a.y;zip.Interact();
        float normalTime=zip.railDuration;Step(zip,normalTime+.12f);
        Assert(zip.health==100&&zip.ride==null&&zip.grounded,"normal ride no fall damage");
        zip.Interact();Step(zip,Round.LiftTime+.08f);Assert(zip.ride!=null&&zip.DropRisk()>0,"drop warning");
        zip.Jump();Step(zip,2.5f);Assert(zip.ride==null&&zip.health<100,"detach injury");
        log+="Vault, two-stage climb, double stack and canal blocked, small, medium and fatal falls, fast lift and detach damage PASS"+Environment.NewLine;
        var hero=new Profile(null);
        var session=new Round(hero,port,0,713);
        int live=session.targets.Count;
        log+="Opening patrol visible and shared loot checked. Seed 713 roster "+live+", including "+session.operatorCount+" rivals."+Environment.NewLine;
        session.ToggleMap();Step(session,11);
        Assert(session.health<100&&!session.done&&session.age>=10.9f,"real time damage under map");
        session.ToggleMap();session.targets.Clear();session.bleeding=false;int was=session.health;session.Heal();
        Step(session,.62f);Assert(session.health==was&&session.kits==2&&session.Busy,"medicine waits");
        Step(session,2f);
        Assert(session.health==Math.Min(was+40,100)&&session.kits==1,"pocket recovery");
        session.Harm(50);
        session.bag.Add(new Find(default,4,6,1,Profile.Price[6]));session.value=Profile.Price[6];session.Heal(true);Step(session,5.3f);
        Assert(session.bag.Count==0&&session.value==0&&session.kits==1,"consumed med removed");
        session.Harm(200);Assert(session.done&&!session.win&&session.health==0&&hero.shipments.Count==0,"defeat and no loot");
        Assert(hero.tokens==2800,"defeat payout");session.Finish(false);Assert(hero.tokens==2800,"no second bonus");hero.tokens=1800;
        float Speed(int g){
            var sprint=new Round(hero,port,1,33){gait=g};
            sprint.keys[(int)Keys.W]=true;Step(sprint,.49f);return sprint.pos.z;
        }
        Assert(Speed(0)<Speed(1)&&Speed(1)<Speed(2)&&Speed(2)>4.1f,"three gaits and faster run");
        var runner=new Round(hero,port,1,33);
        runner.ToggleRun();Step(runner,.49f);
        Assert(runner.autoRun&&runner.sprint&&Math.Abs(runner.pos.z-Speed(2))<.03f,"hands free sprint");
        runner.ToggleMap();float stop=runner.pos.z;Step(runner,.1f);runner.ToggleMap();
        Assert(!runner.autoRun&&runner.pos.z==stop,"map cancels automatic movement");
        runner.ToggleRun();runner.aim=true;Step(runner,.1f);Assert(!runner.autoRun&&!runner.sprint,"aim cancels automatic movement");
        Assert(hero.Trade(0,true)&&hero.Trade(1,true)&&hero.Capacity==17&&!hero.Trade(0,true)&&!hero.Trade(3,true),"bulk purchase and balance");
        hero.TogglePart(0);Assert(hero.Capacity==9&&hero.Trade(0,false)&&hero.Trade(3,true)&&hero.Reduction==2,"trade and wear");
        hero.StoreItem(48);hero.StoreItem(44);hero.Outfit(1,9);hero.Outfit(0,5);hero.mods[5]=Workshop.Fit(Workshop.Fit(0,2,1),1,2);
        var kit=new Round(hero,port,0,713);
        Assert(kit.gear==5&&kit.Magazine(5)==21&&kit.Bonus(1)>.27f,"combined modifications");
        kit.Equip(6);Assert(kit.gear==5,"unauthorized third slot");
        kit.Equip(9);kit.Trigger();Assert(kit.shots==1&&kit.gear==9,"instant switch response");
        log+="Normal and elite patrols, live map damage, first aid, health defeat, three speeds, pricing, buyback, gear slots, stacked mods and instant input PASS"+Environment.NewLine;
        log+="Eight mezzanines, ascent, window openings, railing collision, search, descent, side entry PASS\r\n";
        log+="Eight patrols over twelve rolls, 16 risers each way, floors, reversal, earpiece and wrist checks PASS\r\n";
        CheckMouse(port,range);
        log+="Mouse packet 48/64, yaw, pitch, first/third person, raw, fallback, deduplication, orbit and reset PASS\r\n";
        using(var dx=new Dx(IntPtr.Zero,1440,810))
        using(var ui=new Interface(u,port)){
            ui.Resize(1440,810);
            void Shot(string name,Page page){
                ui.screen=page;
                if(ui.SceneVisible && ui.round.mode!=7)scene.Draw(dx,ui.round);
                ui.Paint();dx.Composite(ui.image,true,!ui.SceneVisible,false);dx.Save("checks/"+name+".png");
            }
            {
                for(int i=0;i<Round.Items.Length;i++)Assert(ui.Thumbnail(i).Width>5,"mesh thumbnail "+i);
                var weakTier=new Target{hp=6,style=2};var highTier=new Target{hp=6,style=2};
                for(int repeat=0;repeat<5;repeat++){weakTier.ApplyImpact(1,1,false);highTier.ApplyImpact(1,3,false);}
                Assert(weakTier.hp==3&&highTier.hp==1,"fractional effects");
                weakTier.ApplyImpact(5,2,true);Assert(weakTier.hp==-2,"independent helmet");
                var courier=new Profile(null){tokens=40000};
                Assert(courier.Trade(0,true,3)&&courier.Trade(1,true,3)&&courier.Capacity==35&&courier.tokens==34640,"large equipment cost");
                Assert(courier.Trade(2,true,2)&&courier.Trade(3,true,3)&&courier.Protection(true)==3&&courier.Protection(false)==2&&courier.SupplyAmmo(3)&&courier.CurrentAmmo==3,"tier equipment");
                Assert(Round.ProtectionCost(20,1,3)<Round.ProtectionCost(20,2,3)&&Round.ProtectionCost(20,2,3)<Round.ProtectionCost(20,3,3)&&Round.ProtectionCost(20,3,1)==20,"grade scaling");
                Assert(!Cargo.Fit(new System.Collections.Generic.List<int>{6,6}),"safe shape");
                var conflict=ui.round=new Round(new Profile(null),port,0,713){age=10};
                var hunter=conflict.targets.Find(a=>a.Elite);
                var watch=conflict.targets.Find(a=>!a.Elite&&a.tour==null);
                conflict.targets.Clear();conflict.targets.Add(hunter);conflict.targets.Add(watch);
                V flank=Port.HighwayPoint(true,1,-102);
                V farAway=port.camps[33].at+V.Y*1.58f;
                conflict.pos=farAway;
                hunter.origin=hunter.goal=hunter.home=flank;hunter.at=flank+V.Y*1.01f;hunter.facing=1.57f;
                watch.origin=Port.HighwayPoint(true,1,-84);
                watch.at=flank+new V(6,1.01f,0);watch.goal=watch.home=watch.origin;
                int drops=conflict.loot.Count;
                for(int frame=0;frame<180&&hunter.tracer<=0;frame++)conflict.Tick(.01f);
                Assert(hunter.tracer>0&&watch.hp<6&&hunter.opponent==watch,"visible rival engagement");
                conflict.third=false;conflict.pos=flank+new V(2.9f,1.77f,-5.6f);
                Aim(conflict,(hunter.at+watch.at)*.5f);Shot("crossfire",Page.Game);conflict.pos=farAway;
                Step(conflict,6);
                Assert(!conflict.targets.Contains(watch)&&conflict.rivalKills==1&&conflict.kills==0&&conflict.loot.Count==drops+1&&conflict.loot[drops].type==3,"rival patrol drop no player credit");
                conflict.targets.Clear();conflict.age=118;conflict.pos=watch.origin+V.Y*1.58f;
                Step(conflict,.1f);Assert(conflict.reliefCount==0,"no respawn near player");
                conflict.pos=farAway;conflict.age+=17;Step(conflict,.12f);
                Assert(conflict.reliefCount==1&&conflict.targets.Count==1&&conflict.targets[0].replacement,"remote delayed replacement");
                conflict.targets[0].hp=0;Step(conflict,.01f);conflict.age+=110;Step(conflict,.12f);
                Assert(conflict.reliefCount==1&&conflict.targets.Count==0,"no endless replacement");
                log+="676 m playable area, rival and patrol engagement, patrol drop and delayed offscreen relief PASS\r\n";
                var secret=new Profile(null){classified=true,cards=7};
                var difficult=ui.round=new Round(secret,port,0,713);
                Assert(difficult.classified&&difficult.indoorTeams==8&&difficult.operatorCount>=20&&difficult.loot.TrueForAll(f=>f.door<0||f.contents.Count==5),"classified roster and locked cargo");
                var accessGate=port.suites[0];int keyId=accessGate.key;difficult.targets.Clear();
                difficult.pos=accessGate.Door+new V(0,1.58f,-2);
                secret.uses[keyId]=1;difficult.Interact();
                Assert(!accessGate.opening&&secret.uses[keyId]==1,"classified needs two");
                secret.uses[keyId]=20;difficult.Interact();difficult.Interact();
                Assert(accessGate.opening&&secret.uses[keyId]==18,"single double-cost swipe");
                Assert(secret.SpendKey(keyId,18)&&!secret.HasCard(keyId)&&!secret.SpendKey(keyId,1),"no negative or phantom card");
                Assert(secret.AcquireCard(keyId,false)&&secret.uses[keyId]==20,"replacement card");
                var trip=ui.round=new Round(courier,port,0,713);trip.targets.Clear();
                var suite=port.suites[0];trip.pos=suite.Door+new V(-.182f,1.58f,-2.438f);trip.yaw=0;trip.pitch=-.04f;trip.third=false;
                Assert(trip.Nearest()<0||trip.loot[trip.Nearest()].door<0,"no guidance through locked gates");
                trip.Interact();Assert(!suite.open&&suite.denial>0,"no access");Shot("access",Page.Game);
                trip.ToggleMap();
                foreach(var door in port.suites){
                    ui.PlacePin(720+door.center.x*640/700,405-318+(204-door.center.z)*640/700-11,1440,810);
                    Assert(trip.marked&&trip.pinnedRoom==door&&Round.Range(trip.waypoint,door.Approach)<.001f,"entrance marker");
                }
                ui.PlacePin(720,241,1440,810);
                Assert(trip.marked&&trip.pinnedRoom==null,"free pin replaces door");
                trip.marked=false;trip.ToggleMap();
                Assert(courier.AcquireCard(suite.key,true)&&!courier.AcquireCard(suite.key,true),"card purchase");
                trip.Interact();Assert(suite.opening&&!suite.open&&suite.denial==0,"swipe");
                Step(trip,.245f);
                Assert(suite.Bottom>.8f&&suite.Bottom<1.6f&&!port.CanStand(suite.Door.x,suite.Door.z,0,1.8f),"half closed");
                Assert(Math.Abs(port.Ceiling(suite.Door.x,suite.Door.z,0)-suite.Bottom)<.005f,"moving clearance");
                float expectedHit=suite.gate.low.z-trip.pos.z;
                Assert(Math.Abs(port.Trace(trip.pos,V.Z,3)-expectedHit)<.003f&&port.Trace(trip.pos-V.Y,V.Z,3)>2.9f,"moving shutter rays");
                float progress=suite.travel;trip.Interact();Assert(suite.travel==progress&&courier.uses[suite.key]==19,"no duplicate swipe");
                Shot("opening",Page.Game);Step(trip,.39f);
                Assert(suite.open&&!suite.opening&&port.CanStand(suite.Door.x,suite.Door.z,0,1.8f),"open shutter");
                Shot("unlocked",Page.Game);
                Walk(trip,suite.center.x,suite.center.z-.15f);trip.yaw=.79f;trip.pitch=-.36f;
                trip.Interact();Step(trip,.21f);Shot("scanning",Page.Game);
                trip.SupplyKey(Keys.Tab);Step(trip,.64f);Shot("scanBoth",Page.Game);
                trip.SupplyKey(Keys.Tab);trip.Interact();Step(trip,4.27f);Assert(trip.Choosing&&trip.loot[trip.opened].door==0,"enter suite");
                Shot("strongbox",Page.Game);trip.Take(0,true);
                Assert(trip.LoadSize(true)==1,"gold pickup");
                trip.packOpen=true;Shot("exchange",Page.Game);
                trip.SupplyKey(Keys.T);Assert(!trip.bag[0].safe&&trip.LoadSize(false)==1,"return to bag");
                trip.SupplyKey(Keys.T);Assert(trip.bag[0].safe,"return to safe");
                trip.packOpen=false;trip.ReleaseInput();trip.CloseCase();
                for(int suiteType=0;suiteType<3;suiteType++){
                    var interior=port.suites.Find(s=>s.key==suiteType);
                    trip.pos=interior.center+new V(0,1.58f,-2.24f);trip.yaw=0;trip.pitch=-.047f;trip.noticeTime=0;
                    Shot("suite"+suiteType,Page.Game);
                    trip.pos=interior.Door+new V(-.449f,1.691f,-4.956f);Aim(trip,interior.Door+V.Y*2.021f);
                    Assert(!port.Blocked(trip.pos),"gate view is clear");
                    scene.Draw(dx,trip,true);dx.Save("checks/gate"+suiteType+".png");
                    trip.pos=interior.Door+new V(-4.381f,4.712f,-5.655f);Aim(trip,interior.center+V.Y*2.118f);
                    scene.Draw(dx,trip,true);dx.Save("checks/vault"+suiteType+".png");
                }
                trip.ToggleMap();
                var remoteGate=port.suites.Find(h=>h.key!=suite.key);
                ui.PlacePin(720+remoteGate.center.x*640/700,405-318+(204-remoteGate.center.z)*640/700-11,1440,810);
                Shot("keymap",Page.Game);trip.ToggleMap();trip.marked=false;trip.pinnedRoom=null;
                var loosePick=trip.loot.Find(it=>it.type==8);
                trip.pos=loosePick.at+new V(0,1.56f,-1.4f);trip.pitch=-.78f;trip.yaw=0;trip.noticeTime=0;Shot("loose",Page.Game);
                foreach(int pick in new[]{61,50,49,56}){
                    var piece=Round.NewItem(default,3,pick);trip.bag.Add(piece);trip.value+=piece.value;trip.packRow=trip.bag.Count-1;trip.Secure();
                }
                Assert(trip.LoadSize(true)==9&&trip.LoadSize(false)==1,"protected capacity");
                trip.packOpen=true;Shot("safe",Page.Game);trip.Harm(500);
                Assert(trip.done&&!trip.win&&courier.HasCard(suite.key)&&courier.shipments[0].items.Count==4&&!courier.shipments[0].items.Contains(56)&&courier.shipments[0].items.Contains(61),"protected recovery");
                var buyer=new Profile(null){tokens=8000};buyer.Trade(0,true,2);
                var testBag=ui.round=new Round(buyer,port,0,713);
                testBag.targets.Clear();testBag.third=false;
                var sample=testBag.loot[0]=Round.NewItem(port.suites[0].Approach+V.Y*.026f,3,6);
                sample.contents=new System.Collections.Generic.List<Find>();sample.operatorBag=true;
                testBag.pos=sample.at+new V(0,1.554f,-1.6f);testBag.feet=0;testBag.yaw=0;testBag.pitch=-.29f;
                Assert(testBag.CanCollect(0),"test satchel in reach");
                foreach(int k in new[]{6,20,0,49,61,39,50,55,59,36})sample.contents.Add(Round.NewItem(sample.at,3,k));
                testBag.opened=0;sample.searched=true;
                testBag.selection=9;Shot("cardpickup",Page.Game);
                testBag.SupplyKey(Keys.D0);
                Assert(testBag.user.HasCard(0)&&testBag.bag.Count==0&&sample.contents.Count==9,"slot ten to card wallet");
                testBag.Take(0,true);testBag.selection=0;
                var plan=testBag.layout;
                int money=testBag.value;
                Assert(plan.Update(testBag.bag,20)==FitState.Shape&&plan.incoming<0&&plan.count==4,"shape rejection");
                testBag.Take(0,true);Shot("shape",Page.Game);
                Assert(sample.contents.Count==8&&testBag.bag.Count==1&&testBag.value==money,"no lost supplies");
                testBag.selection=1;
                Assert(plan.Update(testBag.bag,0)==FitState.Ready&&plan.incoming>=0,"cell preview");
                int posHint=plan.start[plan.incoming];Shot("proposed",Page.Game);
                testBag.Take(1,true);
                Assert(plan.Update(testBag.bag)==FitState.Ready&&plan.start[plan.rows.IndexOf(1)]==posHint&&plan.value==testBag.value,"preview committed");
                testBag.Take(0);testBag.packRow=2;
                testBag.packOpen=true;Shot("exchangeFull",Page.Game);
                testBag.SupplyKey(Keys.X);Assert(testBag.bag.Count==2&&sample.contents.Count==7,"return to operator bag");
                testBag.packOpen=false;testBag.selection=1;testBag.Take(1,true);
                Assert(plan.Update(testBag.bag,61)==FitState.Full&&testBag.LoadSize(true)==5,"capacity rejection");
                testBag.Take(0);testBag.Take(0);Assert(testBag.LoadSize(false)==7,"pack sizes");
                testBag.Take(3);testBag.packRow=0;testBag.packOpen=true;
                testBag.Secure();Assert(testBag.bag[0].safe,"reject full backpack");
                Shot("returnBlocked",Page.Game);
                // Exercise actual item hit regions at logical 1440x810 coordinates.
                var owner=new Profile(null){tokens=50000};
                for(int j=0;j<4;j++)Assert(owner.Trade(j,true,j<2?3:1),"equip test armor");
                var inv=ui.round=new Round(owner,port,0,713){packOpen=true};
                inv.targets.Clear();
                var testPoint=port.suites[1].Approach;
                inv.pos=testPoint+new V(0,1.58f,-1.41f);inv.feet=0;inv.yaw=0;inv.pitch=-.21f;
                var ground=inv.loot[0]=Round.NewItem(testPoint+V.Y*.026f,3,63);
                ground.contents=new System.Collections.Generic.List<Find>();ground.operatorBag=true;ground.searched=true;
                foreach(int k in new[]{63,64,6,18,10,39,2,51,28,37})ground.contents.Add(Round.NewItem(ground.at,3,k));
                inv.opened=0;
                Assert(inv.CanCollect(0),"gear pickup range");
                void Drag(int ax,int ay,int bx,int by){
                    ui.Paint();ui.BagMove(ax,ay,1440,810);ui.BagDown(false);
                    Assert(ui.MovingItem,"drag source "+ax+" "+ay);
                    ui.BagMove(bx,by,1440,810);ui.BagUp();
                }
                void AssertOwned(Find f,int z,int pos){
                    Assert(inv.bag.Contains(f)&&f.zone==z&&f.cell==pos&&f.safe==(z==Round.Safe),"unexpected placement "+f.name+" "+f.zone+"/"+f.cell);
                }
                var armor=ground.contents[0];var helmet=ground.contents[1];
                var pills=ground.contents[2];var reagent=ground.contents[4];
                var oldArmor=inv.wornItems[2];var oldHelmet=inv.wornItems[3];
                inv.Wound(17,2,false);inv.Wound(13,2,true);
                int wearOld=oldArmor.condition;
                Assert(wearOld<oldArmor.Maximum&&inv.bleeding&&inv.fracture&&oldHelmet.condition<oldHelmet.Maximum,"head and torso wear");
                Shot("injuries",Page.Game);
                Drag(1100,184,215,355);Drag(1269,184,221,281);
                Assert(inv.wornItems[2]==armor&&inv.wornItems[3]==helmet&&ground.contents[0]==oldArmor&&ground.contents[1]==oldHelmet,"equip swap");
                Assert(ground.contents[0].condition==wearOld&&inv.Level(2)==3&&inv.Level(3)==3,"swap retains wear");
                inv.Wound(9,1,true);inv.Wound(13,2,false);
                int damaged=armor.condition;
                Assert(inv.Care(null,2),"start repair");
                Step(inv,1);Assert(inv.repairs==2&&armor.condition==damaged&&inv.Busy,"repair pending");
                inv.CancelCare();Assert(inv.repairs==2&&armor.condition==damaged&&!inv.Busy,"free cancel");
                inv.Care(null,2);Step(inv,2);Shot("repair",Page.Game);Step(inv,2.51f);
                Assert(!inv.Busy&&inv.repairs==1&&armor.condition==armor.Maximum,"timed repair");
                Assert(inv.Care(null,3),"helmet repair");Step(inv,4.12f);
                Assert(helmet.condition==helmet.Maximum&&inv.repairs==0,"helmet condition");
                Drag(1102,247,461,281);AssertOwned(pills,1,0);
                Drag(1269,247,459,176);AssertOwned(reagent,0,0);
                Drag(460,175,521,174);AssertOwned(reagent,0,1);
                Drag(1269,247,463,462);
                Assert(inv.bag.Exists(f=>f.item==39&&f.zone==4),"pack 3 by 2");
                Drag(1269,247,594,298);Drag(1269,247,723,305);
                Drag(1269,247,773,460);
                Assert(!inv.CanPlace(6,0,2)&&!inv.CanPlace(6,3,0)&&!inv.CanPlace(39,2,0),"pocket and pouch boundaries");
                Shot("equipment",Page.Game);
                inv.packRow=inv.bag.IndexOf(pills);inv.Heal(true);Step(inv,2.5f);
                Assert(inv.bag.Contains(pills)&&inv.Busy&&inv.fracture,"surgery pending");
                Shot("surgery",Page.Game);Step(inv,2.85f);
                Assert(!inv.fracture&&!inv.bleeding&&!inv.Busy&&!inv.bag.Contains(pills)&&Round.UseTime(18)<Round.UseTime(6),"surgery finish");
                int costBefore=inv.value;
                Drag(522,173,1185,651);
                var fresh=inv.loot.Find(f=>f.discard&&!f.empty);
                int parcelId=inv.loot.IndexOf(fresh);
                Assert(fresh!=null&&fresh.contents[0]==reagent&&!inv.bag.Contains(reagent)&&inv.value==costBefore-reagent.value,"drop on ground");
                inv.SupplyKey(Keys.Tab);Assert(!inv.Pack&&!inv.Choosing,"close both panels");
                inv.opened=0;inv.SupplyKey(Keys.Tab);
                Assert(inv.Pack&&inv.Choosing&&ground.Slots>ground.contents.Count,"persistent dual panels");
                inv.SupplyKey(Keys.Tab);
                Assert(inv.CanCollect(parcelId),"dropped item reachable");
                inv.opened=parcelId;inv.Take(0);
                Assert(fresh.empty&&inv.bag.Contains(reagent)&&inv.value==costBefore&&!inv.Choosing,"pick up exactly once");
                inv.packOpen=true;Shot("status",Page.Game);
                inv.Wound(10,1,true);int headRemainder=helmet.condition;
                long pay=owner.tokens;inv.Finish(true);inv.Finish(true);
                Assert(owner.tokens==pay+1000&&owner.Durability(3)==headRemainder&&owner.grades[2]==3,"settlement durability and payout");
                var nextRun=new Round(owner,port,0,713);
                Assert(nextRun.wornItems[3].condition==headRemainder,"next deployment condition");
                var broke=new Round(new Profile(null),port,0,713);broke.targets.Clear();
                var spare=Round.NewItem(testPoint+V.Y*.026f,3,0);
                spare.contents=new System.Collections.Generic.List<Find>{Round.NewItem(spare.at,3,0)};
                broke.pos=inv.pos;broke.feet=0;broke.loot[0]=spare;broke.opened=0;broke.SupplyKey(Keys.Tab);
                broke.Take(0);Step(broke,.12f);
                Assert(spare.empty&&broke.Choosing&&broke.Pack,"empty container remains open");
                Assert(broke.ToBox(broke.bag[0])&&spare.contents.Count==1&&!spare.empty,"deposit after empty");
                Assert(broke.Drop(spare.contents[0])&&broke.Choosing&&spare.empty,"drop from container");
                broke.SupplyKey(Keys.Tab);Assert(!broke.Choosing&&!broke.Pack,"close empty container");
                Assert(broke.Capacity==5&&!broke.HasRoom(6,false)&&broke.HasRoom(6,true),"five starting pockets");
                var probe=new Round(new Profile(null),port,0,713);probe.targets.Clear();
                var quick=Round.NewItem(testPoint,6,56);var valuable=Round.NewItem(testPoint,6,35);
                var looseCheck=ui.round=new Round(new Profile(null),port,0,713);
                looseCheck.targets.Clear();looseCheck.pos=inv.pos;looseCheck.feet=0;
                var looseItem=Round.NewItem(testPoint,8,35);
                var looseSpot=looseCheck.loot[0]=Round.NewItem(testPoint+V.Y*.026f,8,35);
                looseSpot.contents=new System.Collections.Generic.List<Find>{looseItem};
                looseCheck.Interact(true,false);
                Assert(!looseCheck.Choosing&&looseSpot.empty&&looseCheck.bag.Contains(looseItem)&&looseItem.revealTime==0,"immediate exposed loot");
                for(int type=0;type<2;type++){
                    var box=looseCheck.loot[0]=Round.NewItem(testPoint+V.Y*.026f,3,35);
                    box.operatorBag=type==1;
                    box.contents=new System.Collections.Generic.List<Find>{Round.NewItem(testPoint,3,35)};
                    looseCheck.third=false;looseCheck.pos=testPoint+new V(.57f,.969f,-1.21f);Aim(looseCheck,box.at+V.Y*.286f);
                    scene.Draw(dx,looseCheck,true);dx.Save("checks/recovery"+type+".png");
                    box.openTime=1;scene.Draw(dx,looseCheck,true);dx.Save("checks/openCase"+type+".png");
                }
                var testRoot=probe.loot[0]=Round.NewItem(testPoint+V.Y*.026f,3,35);
                testRoot.contents=new System.Collections.Generic.List<Find>{valuable,quick};
                probe.pos=inv.pos;probe.feet=0;probe.Interact();
                Assert(probe.Choosing&&probe.opened==0&&quick.Hidden&&valuable.Hidden&&Math.Abs(quick.revealTime-.05f)<.0001f&&valuable.revealTime<=5,"price based scan");
                probe.SupplyKey(Keys.F);probe.Take(0,true);Assert(probe.bag.Count==0&&!probe.SwapGear(valuable,2)&&!probe.Drop(valuable),"hidden loot protected");
                probe.SupplyKey(Keys.Tab);
                for(int n=0;n<4;n++)probe.Tick(.01f);
                Assert(probe.Pack&&quick.Hidden&&valuable.Hidden,"scan not revealed at 40ms");
                probe.Tick(.01f);Assert(!quick.Hidden&&valuable.Hidden,"independent item timers at 50ms");
                float pending=valuable.revealLeft;
                probe.SupplyKey(Keys.Tab);Step(probe,.31f);
                Assert(!probe.Pack&&!probe.Choosing&&valuable.revealLeft==pending,"closing freezes remaining time");
                probe.Interact();Assert(probe.Choosing&&!quick.Hidden&&valuable.revealLeft==pending,"reopen resumes timers");
                probe.TakeAll();Assert(probe.bag.Count==1&&probe.Choosing&&valuable.Hidden,"take only visible items");
                for(int n=0;n<494;n++)probe.Tick(.01f);
                Assert(valuable.Hidden,"most valuable still hidden at 4.99s");
                probe.Tick(.01f);probe.Take(0,true);Assert(probe.bag.Count==2&&!probe.Choosing,"maximum scan 5s");
                foreach(int price in Profile.Price){
                    float seconds=Round.ItemSeconds(price);
                    Assert(seconds>=.05f&&seconds<=5&&Round.ItemSeconds(price,1.2f)>=.05f,"scan time limits");
                    foreach(int other in Profile.Price)if(price<other)Assert(seconds<Round.ItemSeconds(other),"price order");
                }
                log+="Value-based item reveal at 0.05 to 5 seconds, partial collection, Tab and resume PASS\r\n";

                var scav=new Profile(null){tokens=30000,safeLimit=100,gear=0,secondary=-1};
                scav.Trade(0,true,3);
                var hands=ui.round=new Round(scav,port,0,713){packOpen=true,opened=0,pos=inv.pos,feet=0};
                hands.targets.Clear();
                var stash=hands.loot[0]=Round.NewItem(testRoot.at,3,40);
                stash.contents=new System.Collections.Generic.List<Find>();
                foreach(int k in new[]{40,41,2,35,44})stash.contents.Add(Round.NewItem(testRoot.at,3,k));
                var rifle=stash.contents[0];var backup=stash.contents[1];
                Assert(hands.CanCollect(0)&&!hands.HasRoom(40,true)&&!hands.CanPlace(44,Round.Safe,0),"all firearms banned from case");
                hands.Take(0,true);Assert(stash.contents.Count==5&&hands.bag.Count==0,"no quick transfer to safe");
                Drag(1100,184,887,53);
                Assert(hands.gear==1&&hands.secondary==1&&hands.carried[1]==rifle&&hands.HasCargo,"pickup directly to hand");
                Shot("pickupSlot",Page.Game);
                Drag(887,53,466,451);Assert(hands.bag.Contains(rifle)&&hands.secondary<0&&hands.gear==0,"drag weapon back");
                Drag(466,451,804,466);Assert(!rifle.safe&&rifle.zone==4,"no drag into safe");
                hands.packRow=0;hands.Secure();Assert(!rifle.safe,"no secure key for weapons");
                hands.SupplyKey(Keys.Y);Assert(hands.gear==1&&hands.bag.Count==0,"hold weapon from pack");
                Assert(hands.HoldWeapon(backup,1)&&stash.contents[0]==rifle&&hands.gear==2,"weapon swap, no duplication");
                hands.Take(1);hands.Take(1);
                Assert(!hands.bag[0].safe&&hands.bag[1].safe,"price per occupied cell, not total");
                scav.safeLimit=155;
                Assert(!hands.AutoSafe(Round.NewItem(default,3,0))&&!hands.AutoSafe(rifle),"strict price threshold and firearm exclusion");
                hands.Finish(true);Assert(scav.shipments[0].items.Count==3&&scav.shipments[0].items.Contains(41)&&hands.secured==hands.CargoValue,"withdraw carried pickup once");
                log+="Auto run, weapon slots, manual and automatic secure restrictions, price per cell and transfer PASS\r\n";
                var wallet=new Profile(null){tokens=100000};
                using(var merchant=new Interface(wallet,port)){
                    merchant.Resize(1440,810);merchant.screen=Page.Shop;merchant.ResetTrade(false,1);merchant.Paint();
                    Assert(!wallet.SelectWeapon(1,2)&&wallet.secondary<0,"cannot equip unowned weapon");
                    int price=wallet.Asking(41);merchant.TradeAction(452);
                    Assert(wallet.tokens==100000-price&&wallet.Stored==6&&wallet.secondary<0&&wallet.HasWeapon(2),"paid weapon to warehouse only");
                    merchant.screen=Page.Warehouse;merchant.Paint();merchant.ReadyMove(937,213,1440,810);
                    Assert(merchant.ReadySell(),"right click sell from warehouse");
                    merchant.Paint();dx.Composite(merchant.image,true,true,false);dx.Save("checks/sale.png");
                    merchant.TradeAction(432);
                    Assert(wallet.SelectWeapon(1,2)&&wallet.Stored==0&&!wallet.Stock().GetEnumerator().MoveNext(),"no duplicated stock");
                    wallet.SelectWeapon(1,-1);
                    merchant.screen=Page.Shop;merchant.ResetTrade(true);merchant.Paint();merchant.TradeAction(450);merchant.TradeAction(433);
                    Assert(!wallet.HasWeapon(2)&&wallet.Stored==0&&wallet.tokens==100000-price+Profile.Price[41],"sale through market");
                    Assert(wallet.BuyStock(63)&&wallet.BuyStock(36)&&!wallet.Own(2)&&!wallet.HasCard(0)&&wallet.Stored==5,"all purchases go to stock");
                    while(wallet.Stored<112)Assert(wallet.BuyStock(56),"fill warehouse");
                    long rest=wallet.tokens;
                    Assert(wallet.Stored==112&&!wallet.BuyStock(56)&&wallet.tokens==rest,"112 cell purchase cap");
                    wallet.StoreItem(35);Assert(wallet.Stored==113,"excess extracted loot preserved");
                }
                log+="Paid inventory, 112-cell capacity, stock-only orders, resale and no free weapon unlock PASS\r\n";
                var baseProfile=new Profile(null){tokens=38000,secondary=1};
                for(int n=0;n<4;n++)baseProfile.Trade(n,true,n<2?3:1);
                var pallet=new Shipment{date="2026-12-17 11:00",seed=713};
                foreach(int id in new[]{0,63,6,61,13,36,18,9,24,51,10,11,55,37,25,17,39,64,7,8,60,14,45,35,29,33,34,44,27,62,2,16,3,31,19,20,21,42,50,4,9,18,22}){
                    pallet.items.Add(id);pallet.condition.Add(Find.MaxWear(id));pallet.sold.Add(false);pallet.taken.Add(false);
                }
                baseProfile.shipments.Add(pallet);
                using(var prep=new Interface(baseProfile,port)){
                    prep.Resize(1440,810);prep.screen=Page.Warehouse;
                    void MoveSlot(int ax,int ay,int bx,int by){
                        prep.Paint();prep.ReadyMove(ax,ay,1440,810);Assert(prep.ReadyDown(),"prep drag begin "+ax+" "+ay);
                        prep.ReadyMove(bx,by,1440,810);prep.ReadyDrop();
                    }
                    MoveSlot(995,211,390,292);
                    Assert(baseProfile.grades[2]==3&&pallet.sold[1]&&baseProfile.shipments.Count==2,"warehouse armor replacement");
                    MoveSlot(932,211,504,335);
                    Assert(pallet.planned[0]==0&&!pallet.sold[0],"reserve first pocket");
                    MoveSlot(504,335,733,640);
                    Assert(pallet.planned[0]==500,"move to secure");
                    MoveSlot(733,640,1161,327);
                    Assert(!pallet.planned.ContainsKey(0),"release warehouse reservation");
                    MoveSlot(932,211,504,335);
                    MoveSlot(931,212,599,205);
                    prep.arsenal=true;MoveSlot(942,216,312,703);
                    Assert(baseProfile.secondary==0&&baseProfile.gear==1,"reverse weapon slots by drag");
                    prep.arsenal=false;
                    pallet.planned[16]=400;pallet.planned[23]=503;
                    pallet.planned[7]=1;pallet.planned[8]=2;pallet.planned[9]=3;
                    baseProfile.cards=5;baseProfile.uses[2]=1;baseProfile.classified=true;
                    prep.ReadyMove(360,575,1440,810);prep.Paint();dx.Composite(prep.image,true,true,false);dx.Save("checks/ready.png");
                    MoveSlot(506,336,810,642);
                    prep.Paint();dx.Composite(prep.image,true,true,false);dx.Save("checks/kitgrid.png");
                    var started=new Round(baseProfile,port,0,713);started.LoadPrepared(true);
                    Assert(pallet.sold[0]&&pallet.planned.Count==0&&started.bag.Exists(t=>t.item==0&&t.zone==5&&t.cell==2),"reservation deployed");
                }
                log+="65 mesh icons, pointer pickup, pouch boundaries, gear swaps, wear, injury, bleed, surgery, repair, drop and recovery, 1000 payout PASS\r\n";
                ui.round=null;ui.ResetTrade(false,3);Shot("shop3",Page.Shop);ui.ResetTrade();
                log+="Equipment cost, protection tiers, physical card access, 3x3 fit and protected recovery PASS\n";
            }
            {
                // Use the same isolated profile as the menu and restore the loadout after each display pass.
                int savedOwned=u.owned,savedWorn=u.worn;
                var levels=(int[])u.grades.Clone();
                long beforeFunds=u.tokens;int beforeBatches=u.shipments.Count;
                var meshFit=new Mesh();
                int DrawCount(Round subject){
                    subject.Dress();
                    meshFit.count=0;Avatar.Draw(meshFit,subject);
                    return meshFit.count;
                }
                u.owned=15;u.worn=0;
                ui.DepotAction(175);Shot("fittingBare",Page.Outfit);
                Assert(ui.fitting&&ui.At(673,504,1440,810)==177&&ui.At(138,664,1440,810)==179,"interactive outfit preview");
                var dryFit=new Round(u,port,0,713);
                dryFit.targets.Clear();dryFit.yaw=0;dryFit.pitch=-.153f;dryFit.Orbit(true);
                dryFit.follow=1.46f;dryFit.yaw=.473f;dryFit.pitch=-.086f;
                int bare=DrawCount(dryFit);
                dryFit.uncovered=false;
                Assert(bare==DrawCount(dryFit),"helmet unavailable even after toggling cosmetics");
                dryFit.masked=true;
                int plainMask=DrawCount(dryFit);u.worn=8;
                Assert(DrawCount(dryFit)==plainMask+Models.Suit[26].Length,"visor is independent from helmet");
                dryFit.masked=false;u.worn=0;
                for(int level=0;level<=3;level++){
                    u.worn=level==0?0:15;
                    for(int i=0;i<4;i++)u.grades[i]=Math.Max(1,level);
                    int equipped=DrawCount(dryFit);
                    dryFit.yaw=.49f;scene.Draw(dx,dryFit);dx.Save("checks/carrier"+level+".png");
                    dryFit.yaw=2.536f;scene.Draw(dx,dryFit);dx.Save("checks/vest"+level+".png");
                    if(level==0)continue;
                    // The swept hair has more strand vertices than a helmet; check the selected groups exactly.
                    int GroupCount(int index)=>Models.Suit[index].Length;
                    int expected=bare-GroupCount(20)-GroupCount(27)+GroupCount(19)+GroupCount(22)+GroupCount(23)+GroupCount(24)+GroupCount(25);
                    if(level==3)expected+=GroupCount(28)+GroupCount(29)+GroupCount(30)+GroupCount(31);
                    Assert(equipped==expected&&u.Capacity==new[]{5,17,23,35}[level],"tier affects model and capacity");
                    for(int partIndex=0;partIndex<4;partIndex++){
                        ui.DepotAction(180+partIndex);
                        int remove=partIndex==0?GroupCount(24):partIndex==1?GroupCount(23):partIndex==2?GroupCount(22)-GroupCount(27):GroupCount(19)-GroupCount(20);
                        if(level==3)remove+=GroupCount(partIndex==1?30:partIndex==2?29:28+partIndex);
                        Assert(DrawCount(dryFit)==equipped-remove,"visible unequip "+partIndex);
                        ui.DepotAction(180+partIndex);
                        Assert(DrawCount(dryFit)==equipped,"equip restores layer");
                    }
                    Shot("fitting"+level,Page.Outfit);
                }
                ui.DepotAction(179);Shot("fittingBack",Page.Outfit);
                ui.DepotAction(178);Shot("fittingFull",Page.Outfit);
                ui.DepotAction(177);ui.DepotAction(176);ui.DepotAction(179);ui.DepotAction(178);ui.DepotAction(170);
                Assert(!ui.fitting&&u.tokens==beforeFunds&&u.shipments.Count==beforeBatches,"fitting does not commit a raid");
                u.worn=0;
                var wetFit=new Round(u,port,0,716);
                wetFit.targets.Clear();wetFit.yaw=0;wetFit.Orbit(true);wetFit.follow=1.47f;wetFit.yaw=-.503f;wetFit.pitch=-.141f;
                Assert(DrawCount(wetFit)==bare,"no rain fly without pack");
                scene.Draw(dx,wetFit);dx.Save("checks/wetBare.png");
                u.worn=1;
                Assert(DrawCount(wetFit)==bare+Models.Suit[24].Length+Models.Suit[25].Length+Models.Suit[28].Length+Models.Suit[21].Length,"pack and cover share transform");
                scene.Draw(dx,wetFit);dx.Save("checks/wetLarge.png");
                u.grades[0]=1;scene.Draw(dx,wetFit);dx.Save("checks/wetDaypack.png");
                u.owned=savedOwned;u.worn=savedWorn;Array.Copy(levels,u.grades,4);
                port.Arrange(713);
                log+="Live grade layers, independent jacket, chest rig, backpack, rain fly, helmet and menu fitting controls PASS\r\n";
            }
            ui.DepotAction(175);Shot("fittingStart",Page.Outfit);
            Assert(ui.At(1250,364,1440,810)==184,"empty backpack shop shortcut");
            ui.shopFocus=0;Shot("fittingMarket",Page.Shop);
            Assert(ui.At(399,169,1440,810)==420,"shop only handles trade");
            ui.shopFocus=-1;ui.DepotAction(170);
            Shot("lobby",Page.Lobby);
            Assert(ui.At(439,50,1440,810)==Act.Training&&ui.At(520,50,1440,810)==Act.Warehouse&&ui.At(604,50,1440,810)==Act.Shop,"peer navigation");
            Assert(ui.At(1150,720,1440,810)==Act.Start&&ui.selected==0,"raid ready at startup");
            Shot("shop",Page.Shop);Shot("outfit",Page.Outfit);ui.part=2;ui.hover=241;Shot("modify",Page.Modify);ui.hover=0;
            var mover=ui.round=new Round(u,port,1,713);
            mover.pos=new V(-6.85f,1.58f,5.61f);ForwardJump(mover);Step(mover,.42f);
            mover.Orbit(true);mover.yaw=-1.4f;mover.pitch=-.237f;mover.follow=3.02f;
            Shot("vault",Page.Game);mover.Orbit(false);
            mover=ui.round=new Round(u,port,1,713);mover.pos=new V(-14,1.58f,4.92f);ForwardJump(mover);
            Step(mover,.18f);mover.Orbit(true);mover.yaw=1.036f;mover.pitch=-.14f;mover.follow=2.35f;Shot("ledge",Page.Game);mover.Orbit(false);
            Step(mover,.13f);mover.Orbit(true);mover.yaw=1.212f;mover.pitch=-.197f;mover.follow=3.1f;Shot("mantle",Page.Game);mover.Orbit(false);
            Step(mover,1);mover.keys[(int)Keys.W]=true;Step(mover,.175f);mover.Jump();mover.ReleaseInput();Step(mover,1.16f);
            mover.pitch=-.26f;mover.yaw=1.63f;Shot("rooftop",Page.Game);
            mover=ui.round=new Round(u,port,0,713);mover.targets.Clear();mover.pos=new V(0,7.58f,0);mover.feet=6;mover.grounded=false;Step(mover,1.13f);Shot("landing",Page.Game);
            mover.pos=port.routes[0].a+V.Y*1.58f;mover.Interact();Step(mover,Round.LiftTime+.25f);Shot("quicklift",Page.Game);
            ui.round=null;ui.branch=Page.Training;
            Shot("training",Page.Training);
            Assert(ui.At(1150,720,1440,810)==Act.Start,"training launch");
            for(int k=0;k<6;k++)Assert(ui.At(1250,218+k*62,1440,810)==Act.Mode+k+2,"drill button "+k);
            Assert(ui.At(1250,618,1440,810)==Act.Mode+1,"free range");
            ui.drill=1;Shot("free-range",Page.Training);
            Assert(ui.At(366,704,1440,810)==Act.Armory,"range gear");
            ui.branch=Page.Lobby;Shot("extraction",Page.Extraction);
            Assert(ui.selected==0 && ui.At(1150,720,1440,810)==Act.Start,"extraction launch");
            Assert(ui.At(366,704,1440,810)==Act.Armory,"extraction gear");
            log+="Direct raid lobby, warehouse, shop, workshop, six scored drills, free range and extraction menus PASS\r\n";
            Shot("settings",Page.Settings);Shot("help",Page.Help);Shot("loadout",Page.Gear);Assert(ui.At(910,243,1440,810)==Act.Item,"gear cards");
            Assert(ui.At(565,243,1440,810)==Act.Expand && ui.At(476,390,1440,810)==Act.Inspect,"studio controls");
            int savedGear=u.gear;
            ui.studio=true;
            for(int i=0;i<10;i++){
                ui.HomePose();u.gear=i;
                ui.DragModel(new float[]{3,178,19,218,-68}[i%5],new float[]{14,38,-12,14,-17}[i%5],1440,810,false);
                Shot("studio"+i,Page.Gear);
                Assert(ui.At(1100,340,1440,810)==Act.Inspect && ui.At(1111,105,1440,810)==Act.Expand,"expanded inspection");
                var geometry=Models.Gear[i];
                int segmentBits=0,finishCount=0,lightCount=0;
                for(int j=0;j<geometry.Length;j++){
                    int mat=(int)geometry[j].mat;
                    if(mat==25)finishCount++;
                    if(mat==26)lightCount++;
                    if(mat>=27){Assert(finishCount+lightCount==0,"gauge prefix");segmentBits|=1<<(mat-27);}
                }
                Assert(segmentBits==63 && finishCount>9000 && lightCount<200,"matte finish and six cells");
            }
            ui.ZoomModel(12000);ui.DragModel(-145,37,1440,810,true);
            Shot("closeup",Page.Gear);
            Assert(ui.Magnify==3 && ui.PanX<0 && ui.PanY>0,"zoom and pan");
            ui.ZoomModel(-12000);ui.DragModel(683,-952,1440,810,false);ui.Paint();
            Assert(ui.Magnify==.72f && ui.Tilt==-1.49f,"zoom and orbit clamp");
            ui.HomePose();ui.studio=false;u.gear=savedGear;
            Assert(ui.PanY==0 && ui.Spin==Preview.HomeYaw && ui.Magnify==1,"return to starting pose");
            log+="Ten original game props, brushed metal, dark trim, turntable, zoom, drag, pan and reset PASS\r\n";
            log+="Frontages "+port.frontCount+", forecourts "+port.aprons+", "+port.streetVertices/3+" exterior triangles PASS\r\n";
            log+="Direct3D 11 "+(dx.Software?"WARP":"hardware")+" | "+port.map.count/3+" world triangles\r\n";
            for(int mode=0;mode<8;mode++){
                var r=ui.round=new Round(u,mode<2?port:range,mode,713);
                Step(r,.35f);
                Shot("mode"+mode,Page.Game);
                if(mode==0)IndoorViews(port,(sampleRaid,file,eye,target)=>{
                    sampleRaid.third=false;sampleRaid.pos=eye;Aim(sampleRaid,target);scene.Draw(dx,sampleRaid,true);dx.Save("checks/"+file+".png");
                });
                if(mode==0){
                    Shot("pause",Page.Pause);
                    var rival=r.targets.Find(z=>z.Elite);
                    V returnPos=r.pos;float returnYaw=r.yaw;float returnPitch=r.pitch;
                    r.pos=rival.at+new V(0,.58f,-2.7f);
                    Aim(r,rival.at+V.Y*.25f);r.third=false;
                    scene.Draw(dx,r,true);dx.Save("checks/rival.png");
                    r.pos=returnPos;r.yaw=returnYaw;r.pitch=returnPitch;r.third=true;
                    var beforeSmoke=r.pos;float savedYaw=r.yaw,savedPitch=r.pitch;
                    r.third=false;r.pos=r.exits[0]+new V(-35,1.85f,0);Aim(r,r.exits[0]+V.Y*7);Shot("beacon",Page.Game);
                    r.pos=beforeSmoke;r.third=true;r.yaw=savedYaw;r.pitch=savedPitch;
                    foreach(var wing in port.blocks){
                        V spot=wing.at;
                        var localWalls=ui.LocalWalls(port,spot);
                        int count=0;
                        foreach(var wall in port.walls)
                            if(wall.high.x>=spot.x-42&&wall.low.x<=spot.x+42&&wall.high.z>=spot.z-42&&wall.low.z<=spot.z+42)count++;
                        int kept=0;
                        foreach(var wall in localWalls)
                            if(wall.high.x>=spot.x-42&&wall.low.x<=spot.x+42&&wall.high.z>=spot.z-42&&wall.low.z<=spot.z+42)kept++;
                        Assert(count==kept&&count>0&&localWalls.Count<port.walls.Count/2,"radar neighborhood coverage");
                    }
                    r.ToggleMap();Shot("map",Page.Game);
                    var chosenLoot=Array.Find(r.highlights,t=>t!=null&&!t.empty);
                    Assert(chosenLoot!=null,"at least one priority point");
                    ui.PlacePin(720+chosenLoot.at.x*640/700,87+(204-chosenLoot.at.z)*640/700,1440,810);
                    Assert(r.PinnedCache==chosenLoot,"priority pin retains floor");
                    Shot("pinlevel",Page.Game);
                    r.Magnify(1);
                    Assert(r.chartZoom==2,"zoom in");
                    Shot("chart2",Page.Game);
                    r.Magnify(1);r.Magnify(1);r.Magnify(1);
                    Assert(r.chartZoom==8,"zoom upper limit");
                    Shot("chart8",Page.Game);
                    var savedMark=r.waypoint;
                    float chartK=640f/700*8;
                    // Mouse coordinates are actual client pixels, even under DPI scaling.
                    float pinX=720+(savedMark.x-r.chartCentre.x)*chartK,pinY=407-(savedMark.z-r.chartCentre.z)*chartK;
                    ui.ChartDown(pinX*2,pinY*2,2880,1620);ui.ChartUp(pinX*2+2,pinY*2+1,2880,1620);
                    Assert(r.PinnedCache==chosenLoot,"magnified pin retains floor");
                    r.Chart(4,new V(0,0,-146));
                    ui.ChartDown(720,407,1440,810);ui.ChartMove(538,544,1440,810);ui.ChartUp(538,544,1440,810);
                    Assert(!ui.ChartPressed&&Math.Abs(r.chartCentre.x-182*700f/2560)<.01f&&Math.Abs(r.chartCentre.z+146-137*700f/2560)<.01f&&(r.waypoint-savedMark).Length<.001f,"pan without replacing pin");
                    Shot("chartpan",Page.Game);
                    r.Chart(8,new V(500,0,-800));
                    Assert(Math.Abs(r.chartCentre.x-306.25f)<.001f&&Math.Abs(r.chartCentre.z+452.25f)<.001f,"zoom clamp");
                    ui.ChartDown(1200,356,1440,810);
                    V focusExit=r.exits[0];
                    Assert(Round.Range(r.chartCentre,focusExit)<52&&!ui.ChartPressed,"jump to exit");
                    ui.PlacePin(720+(focusExit.x-r.chartCentre.x)*chartK,407-(focusExit.z-r.chartCentre.z)*chartK,1440,810);
                    Assert((r.waypoint-focusExit).Length<.001f&&r.MarkedExit==0,"pin at A");
                    Shot("chartexit",Page.Game);
                    ui.ChartDown(1119,151,1440,810);
                    Assert(r.chartZoom==1&&Math.Abs(r.chartCentre.z+146)<.001f,"overview control");
                    ui.PlacePin(838,443,1440,810);Shot("waypoint",Page.Game);
                    float clockBefore=r.age;V originBefore=r.pos;Step(r,.5f);Assert(r.age>clockBefore&&r.marked&&Round.Range(r.pos,originBefore)<.001f,"live waypoint");
                    r.ToggleMap();Shot("guide",Page.Game);r.marked=false;
                    var tourRoom=port.blocks[r.landing];
                    float backFeet=r.feet;
                    r.third=false;r.feet=tourRoom.at.y+Pavilion.Rise;r.pos=tourRoom.P(.38f,1.58f+Pavilion.Rise,-7.7f);
                    Aim(r,tourRoom.P(0,Pavilion.Rise+1.36f,1.28f));Shot("floorradar",Page.Game);
                    r.ToggleMap();Assert(r.chartZoom==1,"reopened chart");
                    ui.ChartDown(1145,196,1440,810);
                    Assert(r.chartZoom==4&&Round.Range(r.chartCentre,r.pos)<.02f,"centre on player");
                    r.Magnify(1);Shot("chartfloor",Page.Game);
                    r.Chart(8,tourRoom.at);Shot("chartcorridor",Page.Game);
                    r.ToggleMap();
                    log+="Chart raster, ground and floor radar, zoom, pan, 2x input scaling, exits and priority pins PASS\r\n";
                    r.feet=backFeet;r.pos=originBefore;r.third=true;r.yaw=savedYaw;r.pitch=savedPitch;
                    r.Orbit(true);r.yaw=2.57f;r.pitch=-.17f;r.follow=1.99f;Shot("operator",Page.Game);
                    r.follow=.78f;r.pitch=.035f;r.yaw=2.80f;scene.Draw(dx,r);dx.Save("checks/face.png");
                    r.masked=true;Shot("masked",Page.Game);r.masked=false;
                    float savedTime=r.age;
                    void Head(string file,float angle,float tilt,float distance){
                        r.yaw=angle;r.pitch=tilt;r.follow=distance;
                        scene.Draw(dx,r);dx.Save("checks/"+file+".png");
                    }
                    r.uncovered=true;
                    Head("courier",2.70f,.019f,.765f);
                    Head("hairside",1.74f,.065f,.781f);
                    Head("crown",-.83f,-.301f,.78f);
                    Head("fringe",-2.75f,-.172f,.768f);
                    Head("openface",3.14f,.015f,.747f);
                    Head("jaw",2.14f,.03f,.64f);
                    Head("temple",4.13f,-.086f,.695f);
                    int savedFov=u.cfg[1];u.cfg[1]=37;
                    Head("detail",3.42f,.033f,.726f);
                    Head("contour",2.52f,.01f,.75f);
                    u.cfg[1]=27;
                    r.age=.42f;
                    Head("auricleL",1.545f,.038f,.652f);
                    Head("auricleR",4.669f,.032f,.652f);
                    Head("auricleBack",.971f,.011f,.703f);
                    Head("nasal",3.289f,.125f,.673f);
                    Head("profileR",4.255f,.023f,.675f);
                    Head("profileL",2.037f,.04f,.68f);
                    Head("roots",3.405f,-.092f,.721f);
                    Head("templecut",2.193f,-.073f,.679f);
                    Head("crest",3.097f,-.205f,.786f);
                    Head("backcut",.739f,-.121f,.773f);
                    Head("nape",-.165f,-.049f,.789f);
                    Head("alar",2.755f,.098f,.685f);
                    r.age=.42f;Head("looknear",3.14f,.032f,.692f);
                    r.age=1.42f;Head("lookside",3.14f,.032f,.692f);
                    r.age=2.808f;Head("lookhalf",3.14f,.032f,.692f);
                    r.age=2.85f;Head("lookclosed",3.14f,.032f,.692f);
                    r.age=3.41f;Head("lookangle",2.61f,.022f,.704f);
                    u.cfg[1]=21;
                    r.age=.21f;Head("resting",3.14f,.102f,.706f);
                    float oldEffort=r.runBlend;
                    r.runBlend=1;r.age=.387f;
                    Head("breathing",3.032f,.101f,.714f);
                    Head("breathAngle",2.405f,.083f,.722f);
                    r.runBlend=oldEffort;r.age=2.804f;
                    Head("blinkDetail",3.166f,.002f,.687f);
                    u.cfg[1]=savedFov;
                    r.age=2.85f;Head("eyelids",3.14f,.015f,.747f);
                    r.age=savedTime;r.uncovered=false;
                    int previousWear=u.worn;u.worn|=8;
                    Head("headset",1.98f,.01f,.78f);
                    Head("helmetback",.44f,-.127f,.807f);
                    Head("fieldgear",2.80f,.022f,.966f);u.worn=previousWear;
                    r.follow=1.36f;r.yaw=-2.58f;r.pitch=.18f;Shot("portrait",Page.Game);r.Trigger();Assert(r.shots==0 && r.BodyYaw==0,"free look");r.Orbit(false);r.follow=2.85f;Assert(r.yaw==0,"return view");
                    r.aim=true;Step(r,.55f);Shot("aim",Page.Game);r.aim=false;r.third=false;
                    var sample=r.targets.Find(a=>!a.Elite&&Round.Range(a.at,r.pos)<56 && Round.Range(a.at,r.pos)>6);
                    Assert(sample!=null,"nearby patrol");
                    V prev=sample.at;Step(r,.4f);Assert(Round.Range(prev,sample.at)>.01f,"patrol motion");
                    r.pos=new V(0,1.58f,0);r.pitch=0;r.yaw=0;
                    sample.at=new V(0,1.01f,1.02f);sample.facing=(float)Math.PI;sample.spotted=false;sample.stride=0;
                    int chosen=sample.style;
                    float captureTime=r.age;r.age=.19f;
                    V spawnOrigin=sample.origin;sample.origin=default;sample.focus=0;
                    for(int j=0;j<3;j++){
                        sample.style=j;sample.at=new V(.004f,1.01f,.725f);
                        sample.facing=(float)Math.PI+(j==0?-.28f:j==1?.07f:-.19f);
                        r.pitch=-.04f;
                        scene.Draw(dx,r,true);dx.Save("checks/patrol"+j+".png");
                        u.cfg[1]=40;
                        scene.Draw(dx,r,true);dx.Save("checks/portrait"+j+".png");
                        float held=sample.call;
                        u.cfg[1]=26;r.pitch=-.086f;sample.call=0;
                        scene.Draw(dx,r,true);dx.Save("checks/quiet"+j+".png");
                        sample.call=1;r.age=.0714f+j*(12.5663706f-1.63f)/22f;
                        scene.Draw(dx,r,true);dx.Save("checks/radioCall"+j+".png");
                        sample.call=held;r.age=.19f;r.pitch=-.04f;u.cfg[1]=savedFov;
                    }
                    sample.focus=1;
                    scene.Draw(dx,r,true);dx.Save("checks/focus.png");
                    sample.focus=0;
                    var left=new Target{style=0,at=new V(-.79f,1.01f,2.14f),facing=2.84f};
                    var right=new Target{style=2,at=new V(.81f,1.01f,2.09f),facing=3.46f};
                    r.targets.Add(left);r.targets.Add(right);
                    sample.style=1;sample.facing=(float)Math.PI;sample.at=new V(0,1.01f,1.85f);r.pitch=-.29f;
                    scene.Draw(dx,r,true);dx.Save("checks/patrol.png");
                    r.targets.Remove(left);r.targets.Remove(right);
                    sample.style=0;r.pitch=0;r.age=captureTime;sample.origin=spawnOrigin;
                    sample.at=new V(0,1.01f,5.2f);sample.origin=sample.at-V.Y*1.01f;sample.spotted=true;sample.check=1;
                    Shot("guard",Page.Game);
                    for(int i=0;i<3;i++){Aim(r,sample.at);r.Trigger();Step(r,.17f);}
                    Assert(r.kills==1&&r.loot[r.loot.Count-1].type==3&&r.loot[r.loot.Count-1].contents.Exists(f=>f.item>=39&&f.item<49),"patrol gear and drop");
                    r.third=true;
                    // Isolate the subsequent long loot and transit captures from active patrol fire.
                    r.targets.Clear();
                    // Inspect the actual scene renderer at the same depot with each mechanism.
                    var original=r.loot[0];r.third=false;
                    r.pos=original.at+new V(.48f,1.37f,-1.38f);
                    Aim(r,original.at+V.Y*.59f);
                    foreach(int j in new[]{0,1,2,4,5,6,7}){
                        int id=new[]{18,21,17,0,27,32,35,34}[j];
                        var example=r.loot[0]=new Find(original.at,j,id,Round.Grade(id),Profile.Price[id]);
                        scene.Draw(dx,r,true);dx.Save("checks/box"+j+".png");
                        example.openTime=.86f;
                        scene.Draw(dx,r,true);dx.Save("checks/inside"+j+".png");
                    }
                    foreach(int id in new[]{36,49,50,51,52,57,61,62,63,64,56,60}){
                        var point=port.suites[0].Approach+V.Y*.026f;
                        r.loot[0]=Round.NewItem(point,8,id);r.pos=point+new V(.317f,.543f,-.803f);Aim(r,point+V.Y*.207f);
                        scene.Draw(dx,r,true);dx.Save("checks/item"+id+".png");
                    }
                    r.loot[0]=original;r.third=true;
                    var site=r.loot[0];r.pos=site.at+new V(0,1.554f,-1.6f);r.yaw=0;r.pitch=-.29f;
                    Assert(r.CanCollect(0),"site access");
                    r.noticeTime=0;r.Interact();Step(r,.48f);Shot("search",Page.Game);Step(r,.35f);Shot("discovery",Page.Game);Step(r,4.24f);
                    r.third=false;r.pitch=-.5f;Shot("opened",Page.Game);r.third=true;
                    Assert(r.Choosing&&site.contents.Count>=2&&r.value==0,"manual selection");
                    int cost=site.contents[1].value;r.Take(1);
                    Assert(r.value==cost&&!site.empty&&r.bag.Count==1,"only selected item");
                    r.CloseCase();r.Interact();Step(r,.21f);Assert(r.bag.Count==1,"single pickup");r.TakeAll();
                    for(int i=1;i<13;i++){
                        V p=r.loot[i].at;r.pos=p+new V(0,1.554f,-1.5f);r.feet=p.y-.026f;
                        r.Interact();Step(r,5.05f);r.TakeAll();
                    }
                    int sum=0;foreach(var f in r.bag)sum+=f.value;
                    Assert(r.LoadSize(false)==r.Capacity && sum==r.value,"bag capacity and value");
                    r.packOpen=true;Shot("backpack",Page.Game);r.packOpen=false;r.ReleaseInput();
                    var link=port.routes[3];r.pos=link.a+V.Y*1.58f;r.feet=link.a.y;r.yaw=0;r.pitch=.07f;
                    Shot("station",Page.Game);r.Interact();
                    Step(r,Round.LiftTime*.42f);r.Orbit(true);r.yaw=1.29f;r.pitch=.12f;r.follow=3.02f;
                    scene.Draw(dx,r);dx.Save("checks/lift.png");r.Orbit(false);
                    Step(r,r.railDuration*.5f-r.railTime);
                    Assert(r.ride!=null,"in transit");r.pitch=-.31f;r.follow=4.6f;Shot("zipline",Page.Game);
                    r.Orbit(true);r.yaw=-1.12f;r.pitch=-.345f;r.follow=3.2f;scene.Draw(dx,r);dx.Save("checks/rider.png");
                    r.yaw=2.06f;r.pitch=-.15f;r.follow=1.26f;scene.Draw(dx,r);dx.Save("checks/carriage.png");r.Orbit(false);
                    Step(r,r.railDuration*.5f+.06f);Assert(r.ride==null,"transit complete");
                    r.feet=r.exits[0].y;r.pos=r.exits[0]+V.Y*1.58f;long before=u.vault;
                    Step(r,2.6f);Assert(r.win&&r.done&&r.secured==r.value&&u.vault==before+r.value,"extraction and vault");

                    Shot("report",Page.Results);
                    var album=new Profile(Path.GetFullPath("checks/profile/album"));
                    using(var pixel=new Bitmap(3,3))for(int i=0;i<21;i++){
                        pixel.SetPixel(1,1,Color.FromArgb(i,2,3));album.CaptureReport(pixel);
                    }
                    album.CaptureReport(ui.image);
                    var frames=album.Reports();
                    Assert(!album.failed&&frames.Length==20,"report ring maximum");
                    using(var first=new Bitmap(frames[0]))using(var last=new Bitmap(frames[19]))
                        Assert(first.Width==1440&&last.GetPixel(1,1).R==2,"latest twenty screenshots only");
                    for(int j=0;j<20;j++)File.SetLastWriteTime(frames[j],new DateTime(2026,12,17,11,30,0).AddMinutes(-j));
                    using(var viewer=new Interface(album,port)){
                        viewer.screen=Page.Warehouse;viewer.details=true;viewer.Resize(1440,810);viewer.Paint();
                        Assert(viewer.At(153,497,1440,810)==441&&viewer.At(1180,386,1440,810)==0,"history is read-only");
                        dx.Composite(viewer.image,true,true,false);dx.Save("checks/reports.png");
                    }
                    log+="Independent twenty-frame report archive and read-only viewer PASS\r\n";
                    Assert(u.shipments.Count>=2&&u.shipments[0].Total(false)==r.secured,"shipment details");
                    u.shipments[0].date="2026-12-16 23:12";ui.details=false;Shot("warehouse",Page.Warehouse);ui.ResetTrade(true);Shot("stock",Page.Shop);
                    long balance=u.tokens;int revenue=u.Sell(0,0);
                    Assert(revenue>0&&u.Sell(0,0)==0&&u.tokens==balance+revenue,"sell once");Shot("sold",Page.Shop);ui.ResetTrade();
                }else if(mode==1){
                    r.third=false;
                    for(int i=0;i<10;i++){
                        r.Equip(i);Step(r,.53f);Shot("gear"+i,Page.Game);
                        var gauge=new Mesh();int full=Catalog.Mag[i];
                        void SampleGauge(int stock){
                            gauge.count=0;r.ammo[i]=stock;
                            gauge.Projector(r,default,V.X,V.Y,V.Z,1);
                            for(int j=0;j<gauge.count && gauge.v[j].mat>=27;j++){
                                var v=gauge.v[j];
                                float strength=Round.Clamp(6f*stock/full-(v.mat-27),0,1);
                                V want=Models.Gear[i][j].c*strength+new V(.079f,.14f,.16f)*(1-strength);
                                Assert((v.c-want).Length<.001f,"gauge level");
                            }
                        }
                        SampleGauge(0);SampleGauge(full/2);SampleGauge(full);
                        if(i==0){
                            r.ammo[i]=full/2;
                            Shot("gauge",Page.Game);r.ammo[i]=full;
                        }
                        r.Trigger();Assert(r.ammo[i]==Catalog.Mag[i]-1,"use gear "+i);r.Load();Assert(r.ammo[i]==Catalog.Mag[i],"instant refill "+i);Step(r,2);
                    }
                    log+="Six-segment display at empty, half capacity and full across ten models PASS\r\n";
                    r.third=true;
                    r.keys[(int)Keys.W]=true;Step(r,.4f);r.ReleaseInput();
                    Assert(r.pos.z>1.6f,"movement");
                    r.Equip(3);Step(r,.35f);r.Trigger();Assert(r.ammo[3]==55,"energy");
                    r.Load();Step(r,2);Assert(r.ammo[3]==56,"charge");
                    r.Finish(true);
                    var photo=ui.round=new Round(u,port,1,33);
                    photo.keys[(int)Keys.W]=photo.keys[(int)Keys.ShiftKey]=true;
                    Step(photo,.68f);photo.Orbit(true);photo.yaw=-1.27f;photo.pitch=-.12f;photo.follow=2.06f;Shot("run",Page.Game);
                    var track=ui.round=new Round(u,port,1,33);
                    track.pos=new V(0,1.58f,-5.6f);track.ToggleRun();Step(track,1.17f);track.Orbit(true);track.follow=1.93f;
                    track.yaw=-1.542f;track.pitch=-.074f;
                    for(int i=0;i<23;i++){
                        scene.Draw(dx,track);dx.Save("checks/stride"+i.ToString("00")+".png");Step(track,.02f);
                    }
                    track.keys[(int)Keys.A]=true;Step(track,.21f);
                    track.yaw=-2.84f;track.pitch=-.139f;track.follow=2.41f;
                    scene.Draw(dx,track);dx.Save("checks/cutleft.png");
                    CollarViews(port,dx);
                    BankViews(port,scene,dx);
                    CarryViews(port,scene,dx);
                    var dash=ui.round=new Round(u,port,1,33);dash.ToggleRun();Step(dash,.41f);Shot("autorun",Page.Game);
                    dash.third=false;Step(dash,.08f);Shot("running",Page.Game);
                    ui.round=photo;photo.ReleaseInput();photo.keys[(int)Keys.C]=true;Step(photo,.55f);photo.Orbit(true);photo.yaw=2.05f;photo.pitch=.01f;photo.follow=1.66f;Shot("crouch",Page.Game);
                    photo=ui.round=new Round(u,port,1,33);
                    photo.pos=new V(-17,1.58f,80);photo.yaw=1.525f;photo.pitch=-.09f;Shot("bridge",Page.Game);
                    photo.pos=new V(-60,1.58f,119);photo.yaw=0;photo.pitch=.11f;Shot("stair",Page.Game);
                    photo.pos=new V(-42,1.58f,43);photo.yaw=.09f;photo.pitch=-.12f;Shot("indoor",Page.Game);
                    photo.pos=new V(-40,1.58f,27);photo.yaw=-.23f;photo.pitch=.021f;Shot("facility",Page.Game);
                    photo.pos=new V(44,1.58f,89.8f);photo.yaw=.28f;photo.pitch=-.044f;Shot("pump",Page.Game);
                    photo.pos=new V(0,1.58f,125.3f);photo.yaw=.064f;photo.pitch=.032f;Shot("spillway",Page.Game);
                    photo.pos=new V(-13.75f,1.58f,137);photo.yaw=.86f;photo.pitch=-.036f;Shot("channel",Page.Game);
                    var close=new Round(u,port,1,33);
                    close.pos=new V(-13.75f,1.58f,137);close.yaw=-1.60f;close.pitch=-.15f;
                    Step(close,.4f);close.Orbit(true);close.follow=1.2f;close.pitch=.19f;close.yaw=.86f;
                    scene.Draw(dx,close);dx.Save("checks/suit.png");
                    photo.pos=new V(-4.1f,1.58f,130.31f);photo.yaw=.19f;photo.pitch=-.107f;
                    Assert(!port.Blocked(photo.pos),"bridge observation point");Shot("spillwalk",Page.Game);
                    photo.pos=new V(11.71f,1.58f,65);photo.yaw=-.613f;photo.pitch=-.186f;
                    Assert(!port.Blocked(photo.pos),"towpath observation point");Shot("towpath",Page.Game);
                    photo.pos=new V(-5,12.38f,191.37f);photo.feet=Port.Deck;photo.yaw=.314f;photo.pitch=-.061f;
                    Assert(!port.Blocked(photo.pos),"reservoir observation point");Shot("damwalk",Page.Game);
                    photo.pos=new V(-6,12.38f,158);photo.feet=Port.Deck;photo.yaw=2.98f;photo.pitch=-.27f;Shot("deck",Page.Game);
                }else{
                    if(mode==6||mode==7){
                        while(!r.green && r.targets.Count==0 && r.age<6)r.Tick(.01f);
                        Step(r,.16f);Shot("ready"+mode,Page.Game);
                    }
                    if(mode!=7)Aim(r,r.targets[0].at);
                    r.Trigger();Assert(r.hits==1,"hit "+mode);
                    Step(r,61);Assert(r.done,"settlement "+mode);
                }
                log+=Catalog.Titles[mode]+" PASS    "+r.points+" pts\r\n";
            }
            // Only test records use fixed timestamps for reproducible screenshot comparisons.
            for(int i=0;i<u.history.Count;i++)u.history[i].date="2026-12-16 08:"+i.ToString("00");
            Shot("history",Page.History);
            var inspect=ui.round=new Round(u,port,1,713);
            inspect.third=false;inspect.gear=1;
            for(int k=0;k<6;k++){
                var district=port.camps.FindIndex(8,c=>c.kind==k);
                Assert(district>=8,"missing district "+k);
                V centre=port.camps[district].at;
                inspect.pos=centre+new V(2.25f,1.63f,-20.82f);inspect.yaw=-.115f;inspect.pitch=.145f;
                scene.Draw(dx,inspect);dx.Save("checks/camp"+k+".png");
                inspect.pos=centre+new V(1.29f,1.6f,-2.97f);inspect.yaw=.641f;inspect.pitch=.01f;
                scene.Draw(dx,inspect);dx.Save("checks/room"+k+".png");
                Assert(!port.CanStand(centre.x+6.2f,centre.z+4.81f,.12f,1.78f),"counter collision");
                foreach(int direction in new[]{-1,1}){
                    Assert(port.CanStand(centre.x,centre.z+direction*7,0,1.79f),"front gate "+k);
                    Assert(port.CanStand(centre.x+direction*9,centre.z,0,1.79f),"side gate "+k);
                }
            }
            void Vista(string name,V origin,V aim){
                inspect.pos=origin;Aim(inspect,aim);scene.Draw(dx,inspect,true);dx.Save("checks/"+name+".png");
            }
            for(int kind=0;kind<6;kind++){
                int id=port.camps.FindIndex(8,c=>c.kind==kind);
                V centre=port.annexes[id-8];float s=Math.Sign(port.camps[id].at.x-centre.x);
                Vista("station"+kind,centre+new V(.85f*s,1.61f,.95f),centre+new V(3.15f*s,1.12f,2.82f));
                Vista("work"+kind,centre+new V(-1.43f*s,1.63f,-1.208f),centre+new V(-1.73f*s,1.714f,-4.11f));
                var rig=BenchRig.All[kind];
                Vista("tools"+kind,centre+new V(-1.17f*s,1.726f,-2.348f),centre+new V(-1.795f*s,1.303f,-4.04f));
                Vista("reading"+kind,centre+new V((-1.74f+rig.display.x-.329f)*s,1.602f,-2.864f),centre+new V((-1.74f+rig.display.x)*s,rig.display.y+1.074f,-3.801f));
                int flip=port.camps.FindIndex(8,c=>c.kind==kind&&Math.Sign(c.at.x-port.annexes[port.camps.IndexOf(c)-8].x)!=s);
                if(flip>=8){
                    V loc=port.annexes[flip-8];
                    Vista("benchSide"+kind,loc+new V(2.593f*s,1.693f,-2.096f),loc+new V(1.648f*s,1.456f,-4.144f));
                }
                Vista("wing"+kind,centre+new V(10*s,1.57f,-8),centre+V.Y*2.1f);
                var building=port.blocks[id];
                float ht=building.Top-3.32f;
                float rz=(5.32f+building.D)*.5f*(building.supplies[building.supplies.Count-1].z>building.at.z?-1:1);
                Vista("tower"+kind,building.P(kind==4?18.8f:14.21f,kind==4?9.63f:7.45f,kind==4?-19.44f:-26.67f),building.P(0,building.Top*.43f,-2.9f));
                Vista("facade"+kind,building.P(19.44f,5.39f,-12.68f),building.P(6.55f,building.Top*.44f,-2.55f));
                Vista("arrival"+kind,building.P(-2.33f,1.63f,-building.D-7.84f),building.P(.075f,2.57f,-building.D));
                Vista("edge"+kind,building.P(building.W+2.24f,1.68f,-10.66f),building.P(building.W+.55f,1.95f,1.48f));
                for(int type=0;type<2;type++){
                    var bench=port.windowBays.Find(b=>b.code==kind&&b.supply==(type==1)&&b.building>=8);
                    V aim=bench.at+V.Y*(kind==0?.87f:1.092f);
                    var ob=port.blocks[bench.building];
                    V eye=bench.at+V.Y*1.552f+bench.forward*(type==0?2.58f:2.09f)+V.X*(ob.sign*(type==0?1.121f:.451f));
                    Vista((type==0?"bench":"bay")+kind,eye,aim);
                }
                var detail=port.windowBays.Find(b=>b.code==kind&&!b.supply&&b.building>=8);
                V focal=detail.island+V.Y*(kind==0?1.1f:kind==1?.821f:1.161f);
                Vista("island"+kind,detail.island+detail.face*2.38f+detail.along*.627f+V.Y*1.554f,focal);
                int wing=detail.along.z>0?1:-1;
                var tagged=port.blocks[detail.building];
                V door=tagged.Entrance(detail.floor,wing);
                V plaque=tagged.RoomPlate(detail.floor,wing);
                V into=V.X*tagged.sign;
                if(kind==2||kind==4)
                    Vista("insideExit"+kind,building.P(-.942f,1.666f,building.D-3.29f),building.P(0,2.149f,building.D));
                Vista("roomid"+kind,plaque+into*1.308f-V.Z*(wing*.43f)-V.Y*.048f,plaque+V.Z*(wing*.216f));
                Vista("portal"+kind,door+into*2.43f+V.Y*1.61f-V.Z*(wing*1.246f),door+V.Y*1.397f-V.Z*(wing*.48f));
                if(kind<2){
                    int side=kind==0?1:-1;
                    V back=tagged.ReturnPlate(detail.floor,side);
                    Vista("wayback"+kind,back-V.Z*(side*2.15f)-V.Y*.154f,back-V.Y*.275f);
                }
                Vista("ceiling"+kind,building.P(-1.36f,ht+1.59f,rz-.51f),building.P(-3.98f,ht+2.76f,rz+1.01f));
                Vista("unit"+kind,building.P(-1.16f,ht+1.59f,rz+.42f),building.P(-5.27f,ht+1.2f,rz));
                Vista("passage"+kind,building.P(.93f,ht+1.578f,-4.18f),building.P(-1.44f,ht+1.46f,-.74f));
                if(kind==0){
                    Vista("exitframe",building.P(-.39f,1.557f,building.D-3.28f),building.P(0,1.431f,building.D));
                    Vista("innerarch",building.P(.648f,ht+1.66f,building.Passage(building.floors-1)-.28f),building.P(building.Lining,ht+1.422f,building.Passage(building.floors-1)));
                    Vista("stepsup",building.P(.18f,1.59f,-3.953f),building.P(building.Stair-1.14f,1.454f,-2.314f));
                    Vista("stepsdown",building.P(.371f,ht+1.6f,3.74f),building.P(building.Stair-1.32f,ht+1.17f,2.26f));
                    Vista("treads",building.P(building.Stair,1.587f,-4.89f),building.P(building.Stair+.17f,1.678f,-1.57f));
                    Vista("stairtop",building.P(building.Stair-.246f,ht+1.59f,4.66f),building.P(building.Stair-.49f,ht-.249f,1.96f));
                    Vista("wiring",building.P(-2.78f,4.884f,-2.702f),building.P(-4.812f,4.646f,-1.726f));
                    Vista("hose",building.P(.374f,4.808f,-.26f),building.P(-1.508f,4.723f,-.089f));
                    Vista("entrance",building.P(.56f,1.569f,-6.636f),building.P(-.371f,1.926f,-11.978f));
                    Vista("hydrant",building.P(.91f,4.81f,1.57f),building.P(-1.41f,4.607f,.25f));
                    Vista("sidehall",building.P(-3.25f,4.861f,3.811f),building.P(-3.46f,4.65f,-2.94f));
                }
                Vista("landing"+kind,building.P(.21f,4.9f,6.83f),building.P(.05f,5.26f,.16f));
                Vista("ward"+kind,building.P(-2.25f,ht+1.58f,rz+Math.Sign(rz)*1.68f),building.P(-4.57f,ht+1.25f,rz-Math.Sign(rz)*.73f));
                if(kind==0)Vista("yard",building.P(-2.74f,2.19f,21.46f),building.P(1,1.97f,15));
                Vista("campus"+kind,building.P(21.4f,21.9f,-35),building.P(-12.56f,3,-1));
                V hallView=port.camps[id].at;
                int sideDesk=Port.HallSide(hallView,port.generation);
                Vista("desk"+kind,hallView+new V(sideDesk*4.97f,1.686f,.393f),hallView+new V(sideDesk*6.267f,1.679f,4.69f));
                V counterPos=hallView+new V(sideDesk*6.2f,0,4.81f);
                float center=kind==1?.66f:kind==2||kind==3?.61f:kind==4?-.49f:0;
                Vista("nearDesk"+kind,counterPos+new V(sideDesk*(center-.524f),1.667f,-2.07f),
                    counterPos+new V(sideDesk*center,kind==4?1.898f:kind==1?1.833f:1.466f,-.273f));
                if(kind==2)Vista("deskFinish",counterPos+new V(-.725f*sideDesk,1.301f,-2.896f),counterPos+new V(0,.497f,-.98f));
                Vista("mirrorDesk"+kind,hallView+new V(-sideDesk*7.67f,1.668f,-1.487f),hallView+new V(-sideDesk*6.242f,1.389f,-4.71f));
                Vista("porch"+kind,hallView+new V(2.383f,1.792f,-15.259f),hallView+new V(3.921f,2.245f,-7.77f));
                Vista("shopfloor"+kind,centre+new V(2.26f*s,1.54f,.24f),centre+new V(-1.59f*s,1.38f,-3.9f));
            }
            for(int k=0;k<8;k++){
                var extension=port.blocks[k];
                if(k==0){
                    var startGuide=new StairGuide(extension,0,2);
                    V viewpoint=StairView(port,startGuide);
                    Vista("doubleup",viewpoint,startGuide.plate+V.X*(extension.sign*.44f)-V.Y*.28f);
                    Vista("doubledown",extension.P(extension.Stair-4.011f,8.17f,6.52f),extension.P(extension.Stair-1.22f,7.777f,4.953f));
                }
                Vista("district"+k,extension.P(23.6f,8.5f,-24.7f),extension.P(1,5.52f,-1));
                V local=port.camps[k].at;
                V P(float x,float y,float z)=>Port.GalleryPoint(local,k+1,x,y,z);
                Vista("hall"+(k+1),P(-2.68f,1.62f,.68f),P(4.68f,2.36f,-1.99f));
                Vista("process"+(k+1),P(-4.41f,1.739f,1.472f),P(-7.824f,1.568f,3.256f));
                Assert(port.CanStand(P(-6.47f,0,3.32f).x,P(-6.47f,0,3.32f).z,local.y,1.79f),"clear working aisle "+(k+1));
                V unit=P(-7.938f,.2f,3.25f);
                Assert(!port.CanStand(unit.x,unit.z,unit.y,1.79f),"process bay collision "+(k+1));
                if(k==0){
                    Vista("steps",P(.09f,1.65f,-2.79f),P(6.58f,3.77f,-3.82f));
                    Vista("overlook",P(7.49f,4.62f,1.53f),P(1.26f,3.23f,-.11f));
                    Vista("bay",P(6.95f,4.69f,-.82f),P(10.53f,4.29f,.74f));
                }
                if(k==2)Vista("monitor",P(7.47f,4.58f,1.88f),P(7.51f,4.28f,4.33f));
            }
            var ladder=ui.round=new Round(u,port,0,713);
            ladder.wornItems[0]=Round.NewItem(default,3,61);ladder.third=false;
            CheckTours(ladder,true,(name,eye,focus)=>{
                V prior=ladder.pos;ladder.pos=eye;Aim(ladder,focus);
                scene.Draw(dx,ladder,true);dx.Save("checks/"+name+".png");
                ladder.pos=prior;
            });
            ladder.third=true;ladder.pitch=ladder.yaw=0;
            ladder.targets.Clear();ladder.noticeTime=0;
            V origin=port.camps[0].at;
            ladder.pos=origin+new V(.15f,1.58f,-3.8f);ladder.feet=0;
            Walk(ladder,origin.x+4.4f,origin.z-3.8f);
            ladder.pitch=.09f;Shot("climb",Page.Game);
            Walk(ladder,origin.x+7.47f,origin.z-3.8f);
            Walk(ladder,origin.x+7.47f,ladder.loot[100].at.z-1.69f);
            Aim(ladder,ladder.loot[100].at+V.Y*.68f);
            ladder.Interact();Step(ladder,.81f);Assert(ladder.opened==100,"upper crate in view");Shot("upper",Page.Game);
            Step(ladder,4.33f);ladder.TakeAll();Assert(ladder.loot[100].empty,"upper chest collected");
            V aspen=port.firstAspen;
            V granite=port.firstCrag;
            Vista("aspen",aspen+new V(4.3f,1.7f,-9.7f),aspen+V.Y*3.83f);
            Vista("crag",granite+new V(4.65f,2.74f,-6.63f),granite+V.Y*1.3f);
            Vista("northwood",new V(241.4f,1.63f,52),new V(261.11f,3.2f,32));
            Vista("highway",new V(188.1f,1.58f,-399),new V(196,1.84f,-364));
            V summit=Summit(port);
            Vista("ridgecrest",summit+new V(-6.6f,8.95f,5.31f),summit+new V(-43,-14,38));
            Vista("contours",new V(-83,32,-373),new V(36,0,-324));
            Vista("ridgeline",summit+new V(-19,1.77f,-25),summit-V.Y*2);
            Vista("ridgepass",new V(-109,8.2f,-162),new V(-65,4.5f,-201));
            Vista("slope",aspen+new V(-1.2f,.71f,-3.53f),aspen+new V(2,.77f,1.4f));
            Vista("ridge",new V(-52,24,-334),new V(80,6,-246));
            Assert(dx.MirrorPlane==-100,"no reflection away from water");
            foreach(int ix in new[]{1,7,13}){
                var lane=port.lanes[ix];
                int sign=Math.Sign(lane.end.x-lane.start.x);
                Vista("turn"+ix,lane.start+new V(-5.17f*sign,1.64f,-8.7f),lane.post+new V(-1.64f*sign,3.57f,0));
                Vista("trail"+ix,lane.start+new V(3.19f*sign,1.84f,-1.7f),lane.end+V.Y*1.57f);
            }
            foreach(var k in new[]{20,23,26}){
                var approach=port.lanes[k];
                Vista("northlane"+k,approach.start+new V(-9*approach.Side,8.98f,-12),approach.start+V.X*(3.828f*approach.Side));
            }
            Vista("roadpaint",new V(-181,13.72f,-459.15f),new V(-183,7.35f,-459.58f));
            V luminaire=port.roadLamps[0];
            int bankSign=Math.Sign(luminaire.x+320-128*Math.Round((luminaire.x+320)/128));
            V panelTop=luminaire+V.X*(3.468f*bankSign)+V.Y*.557f;
            Vista("cells",panelTop+new V(-2.874f*bankSign,2.48f,-2.913f),panelTop-V.X*(bankSign*1.14f)-V.Y*.541f);
            Vista("crossroads",new V(-204,15,-366),new V(-191,0,-348));
            Vista("crossing",new V(-188.6f,1.575f,-489),new V(-192,1.7f,-462));
            Vista("sunroad",new V(61.73f,1.62f,-247),new V(64.4f,1.44f,-218));
            Vista("driveway",port.lanes[1].start+new V(-7.19f,8.93f,-5.91f),port.lanes[1].start+V.X*2);
            Vista("sweep",new V(-171,34,-374),new V(-115,0,-338));
            Vista("bend",new V(-185,1.6f,-348),new V(-144,1.48f,Port.Highway(true,1,-144)));
            Vista("wall",new V(322.81f,1.61f,-355.21f),new V(352,5,-348));
            Vista("summit",new V(-142,17,-211),new V(-313,45,-393));
            Vista("pinegate",new V(292,4,-347),new V(378,14,-360));
            Vista("lowpass",new V(-184,8,-368),new V(-310,23,-258));
            Vista("sluices",new V(1.3f,1.66f,131.42f),new V(0,2.621f,149));
            Assert(dx.Software || dx.MirrorPlane==Port.CanalLevel,"channel reflection enabled");
            Vista("wake",new V(8.76f,1.61f,131.84f),new V(6.11f,-.34f,139.19f));
            Vista("undertow",new V(-8.83f,1.58f,132.02f),new V(4.1f,.79f,146.41f));
            Vista("span",new V(-9.27f,1.62f,85.28f),new V(0,.082f,103.6f));
            Vista("canal",new V(-10.69f,1.72f,65.1f),new V(3,.66f,80));
            Vista("westerly",new V(7,1.72f,39.35f),new V(-5.6f,-.16f,61.39f));
            Vista("headwater",new V(-8.1f,12.51f,191.52f),new V(1,13.92f,243));
            Assert(dx.Software || dx.MirrorPlane==Port.BasinLevel,"reservoir reflection enabled");
            inspect.age+=.69f;
            Vista("drift",new V(-8.1f,12.51f,191.52f),new V(1,13.92f,243));
            using(var still=new Bitmap("checks/headwater.png"))
            using(var drift=new Bitmap("checks/drift.png")){
                int moved=0;
                for(int x=225;x<1200;x+=6)for(int y=515;y<756;y+=6){
                    var c=still.GetPixel(x,y);var d=drift.GetPixel(x,y);
                    if(Math.Abs(c.G-d.G)+Math.Abs(c.B-d.B)+Math.Abs(c.R-d.R)>6)moved++;
                }
                Assert(moved>530,"moving reservoir surface");
                log+="Animated reservoir PASS    "+moved+" water samples changed"+Environment.NewLine;
            }
            inspect.age-=.69f;
            Vista("intake",new V(35.82f,13.45f,191.58f),new V(4.1f,12.64f,241));
            Vista("treeline",new V(-99,12.53f,191.27f),new V(-122,14,292));
            Vista("embankment",new V(-143,12.58f,179),new V(-140,11.55f,161));
            Assert(dx.MirrorPlane==-100,"reflection disabled facing away");
            log+="20 access lanes over 12 layouts, sign collisions and camp connections PASS\r\n";
            log+="Three mountain layers, "+port.distantPines+" pines, mirrored cameras, both water levels and visibility PASS\r\n";
            log+="Trees, rock collisions and ground cover PASS    "+port.aspenCount+" aspens, "+port.cragCount+" crags, "+port.grassCount+" tufts\r\n";
            log+="Six camp designs, fixtures, four entrances per site and twelve views PASS\r\n";
            void Stop(string label,int index,bool reverse){
                Lineway route=port.routes[index];
                V p=reverse?route.b:route.a;
                V side=V.Cross(V.Y,route.b-route.a).Unit;
                V along=V.Cross(side,V.Y)*(reverse?1:-1);
                Vista("line"+label,p+along*10.74f+side*1.051f+V.Y*1.74f,p+V.Y*3.27f);
                V board=p+side*2.75f+V.Y*3.7f;
                Vista("board"+label,board+along*2.88f+V.Y*.118f-side*.92f,board);
                if(V.Dot(side,new V(.881f,0,.473f))<0)side=side*-1;
                V hub=p-side*4.28f+V.Y*5.65f,axis=p+side*4.61f+V.Y*6.64f;
                Vista("rotor"+label,hub-side*1.46f+along*1.63f+V.Y*.19f,hub-V.Y*.085f);
                V focus=axis+new V(1.35f,-.45f,.67f);
                Vista("flag"+label,focus+new V(-1.58f,-.41f,2.88f),focus);
            }
            Stop("Day",0,false);
            int coverFrames=dx.CoverBuilds;
            for(int sky=1;sky<=3;sky++){
                inspect=ui.round=new Round(u,port,1,713+sky){third=false,gear=1};
                Assert(inspect.Weather==sky,"weather preview "+sky);
            }
            Assert(inspect.SkyName=="阵雨","shower forecast");
            V street=port.lanes[1].start;
            V rainEye=street+new V(-4.342f,1.48f,-11.75f);
            V rainLook=street+new V(-2.31f,1.47f,4.51f);
            inspect.age=7.1f;
            Vista("shower",rainEye,rainLook);
            Assert(dx.Showers && dx.CoverBuilds==coverFrames+1,"rain cover allocation");
            Assert(dx.Software||Math.Abs(dx.MirrorPlane-.042f)<.001f,"road mirror active");
            float[] heightMap=dx.CheckRainCover(new V(-42,0,48),new V(-30,0,172),new V(0,0,103),rainEye,port.camps[10].at);
            log+="Rain cover samples "+String.Join(", ",heightMap)+Environment.NewLine;
            Assert(heightMap[0]>5.9f&&heightMap[1]>16&&heightMap[4]>4.18f,"rain shield for hall, deck and remote shelter");
            Assert(Math.Abs(heightMap[2]-Port.CanalLevel)<.01f && Math.Abs(heightMap[3])<.23f,"open water and road");
            inspect.age+=.154f;
            Vista("shower2",rainEye,rainLook);
            var wearer=new Round(u,port,1,36);
            wearer.pos=rainEye;wearer.yaw=0;wearer.pitch=0;wearer.age=7.5f;
            wearer.Orbit(true);
            void Storm(string name,float yaw,float pitch,float distance){
                wearer.follow=distance;wearer.yaw=yaw;wearer.pitch=pitch;
                scene.Draw(dx,wearer);dx.Save("checks/"+name+".png");
            }
            Storm("rainpack",.392f,-.031f,1.132f);
            Storm("raincover",-.185f,-.007f,.831f);
            Storm("raincoat",-.716f,-.145f,1.91f);
            Storm("weatherface",2.729f,.038f,.765f);
            wearer.masked=true;Storm("beads",2.85f,.067f,.743f);
            wearer.masked=false;wearer.uncovered=true;Storm("wethair",-2.527f,.064f,.771f);
            Stop("Rain",0,false);
            Stop("Gate",5,true);
            Vista("raincamp",port.camps[9].at+new V(2.31f,1.62f,-21.14f),port.camps[9].at+V.Y*1.93f);
            Vista("raincross",new V(-190.326f,1.61f,-485.24f),new V(-192.196f,1.87f,-461.473f));
            Vista("raintrack",street+new V(2.11f,1.68f,-1.6f),port.lanes[1].end+V.Y*1.31f);
            Vista("rainhill",new V(-52,22,-334),new V(74,4,-246));
            Vista("rainroad",new V(188.1f,1.58f,-399),new V(196,1.84f,-364));
            Vista("rainrun",new V(-18.97f,1.72f,80.3f),new V(0,1.92f,80.18f));
            Vista("rainfalls",new V(-6.19f,1.68f,130.37f),new V(2.11f,1.57f,147.1f));
            Assert(dx.Software || dx.MirrorPlane==Port.CanalLevel,"water priority over road");
            Vista("dryhall",new V(-44.73f,1.67f,48.37f),new V(-37.29f,2.31f,46.11f));
            Vista("threshold",new V(-41.7f,1.68f,43.11f),new V(-42.1f,1.44f,32.9f));
            Vista("porch",new V(-38.12f,1.57f,36.21f),new V(-42.14f,2.052f,40.86f));
            Vista("gutter",new V(-46.17f,1.62f,35.12f),new V(-44.29f,1.61f,38.3f));
            Assert(port.coveredDoors==16,"sixteen canopies");
            float[] shelter=dx.CheckRainCover(new V(-42,0,39),new V(-42,0,36));
            Assert(shelter[0]>3&&shelter[1]<.13f,"covered porch and open apron");
            Assert(port.CanStand(-42,39,0,1.8f)&&port.Ceiling(-42,39,.1f)>3&&port.Ceiling(-42,39,.1f)<3.5f,"porch clearance");
            Vista("raindoor",new V(-42.72f,1.59f,25.41f),new V(-42.2f,1.85f,45.37f));
            Vista("rainwater",new V(-8.1f,12.51f,191.52f),new V(1,13.92f,243));
            Assert(dx.Software || dx.MirrorPlane==Port.BasinLevel,"rain lake reflection");
            inspect=ui.round=new Round(u,port,1,713){third=false,gear=1};Assert(inspect.Weather==0,"new daylight session");
            Vista("clearing",rainEye,rainLook);
            Vista("daydoor",new V(-38.12f,1.57f,36.21f),new V(-42.14f,2.052f,40.86f));
            Assert(!dx.Showers && dx.CoverBuilds==coverFrames+1 && dx.MirrorPlane==-100,"reused weather buffers");
            log+="26 opposing station boards and wind instruments, 16 porch covers with walkable thresholds PASS"+Environment.NewLine;
            log+="Four lighting presets, wet road and dam reflection priority, roof depth and buffer reuse PASS"+Environment.NewLine;
            foreach(int alternate in new[]{714,715,716}){
                var v=ui.round=new Round(u,port,0,alternate);
                Assert(v.Weather==alternate-713,"weather locked in extraction run");
                v.ToggleMap();Shot("map"+alternate,Page.Game);
                v.Chart(4,alternate==714?new V(0,0,108):alternate==715?port.blocks[21].at:port.firstAspen);
                Shot("topo"+alternate,Page.Game);v.ToggleMap();
                if(alternate==716){
                    v.ReleaseInput();Shot("deployment",Page.Game);
                    int lastPass=dx.RoadPasses;
                    var rainCost=Stopwatch.StartNew();
                    for(int n=0;n<24;n++){v.age+=.016f;scene.Draw(dx,v);ui.Paint();dx.Composite(ui.image,true,false,false);}
                    dx.Save("checks/rainframe.png");
                    log+="24 rain frames including readback: "+rainCost.ElapsedMilliseconds+" ms"+Environment.NewLine;
                    int redrawn=dx.RoadPasses-lastPass;
                    Assert(dx.Software||redrawn>0&&redrawn<10,"road reflection reuse");
                    log+="Rain road mirror refresh count: "+redrawn+" / 24"+Environment.NewLine;
                    v.age=0;
                    var at=v.pos;
                    v.pos=new V(0,1.58f,0);v.third=false;v.pitch=-.27f;
                    var watchers=new[]{new Target{style=0,at=new V(-.83f,1.01f,1.91f),facing=.41f},new Target{style=2,at=new V(.92f,1.01f,2.16f),facing=-.743f},new Target{style=1,at=new V(.035f,1.01f,1.674f),facing=-.2f}};
                    v.targets.AddRange(watchers);
                    scene.Draw(dx,v,true);dx.Save("checks/crewrain.png");
                    foreach(var actor in watchers)v.targets.Remove(actor);
                    v.pos=at;v.third=true;v.pitch=0;
                    Assert(dx.Showers && dx.CoverBuilds==coverFrames+2,"new seed refreshes cover");
                }
                v.ReleaseInput();v.pos=port.routes[0].a+V.Y*1.58f;v.Interact();Step(v,v.railDuration*.47f);
                v.Orbit(true);v.yaw=.934f;v.pitch=-.31f;v.follow=3.1f;Shot("sky"+alternate,Page.Game);
                v.Orbit(false);v.ride=null;v.third=false;
                v.pos=new V(-9,12.43f,191.66f);Aim(v,new V(5,13.42f,241.6f));
                scene.Draw(dx,v,true);dx.Save("checks/reservoir"+alternate+".png");
                v.pos=new V(10.646f,1.64f,70);Aim(v,new V(1,.88f,82));
                scene.Draw(dx,v,true);dx.Save("checks/canal"+alternate+".png");
            }
            var test=ui.round=new Round(u,port,0,90);ui.screen=Page.Game;
            var sw=Stopwatch.StartNew();
            for(int j=0;j<60;j++){
                test.Tick(.016f);scene.Draw(dx,test);ui.Paint();dx.Composite(ui.image,true,false,false);
            }
            dx.Save("checks/scene.png");
            log+="60 frames: "+sw.ElapsedMilliseconds+" ms including readback\r\n";
            ui.branch=Page.Training;ui.drill=4;ui.round=null;
            ui.Resize(1024,768);ui.screen=Page.Lobby;ui.Paint();
            Assert(ui.At(311,131,1024,768)==Act.Training,"4:3 training");
            ui.screen=Page.Training;ui.Paint();
            Assert(ui.At(804,608,1024,768)==Act.Start,"4:3 action");
            ui.Resize(1920,800);ui.screen=Page.Lobby;ui.Paint();
            Assert(ui.At(1400,712,1920,800)==Act.Start,"ultrawide extraction");
            ui.screen=Page.Extraction;ui.Paint();
            Assert(ui.At(1400,712,1920,800)==Act.Start,"ultrawide action");
        }
        log+="Seed 713: walk from spawn, loot, highway, cable to dam, deck and successful cash-out PASS\r\n";
        log+="3x3 preview, protected value, irregular gaps, transfer rejection, wallet auto-store and tenth pickup PASS\r\n";
        log+="Door plate markers, card states, moving shutter clearance, line of sight and approach to 8 secured rooms PASS\r\n";
        log+="28 main halls, 56 partitioned desks, 112 porch sets and 112 clear doorways across 12 layouts PASS\r\n";
        log+="24 intersections, 96 radiused corners, 28 driveway links, signs and lamp clearance across 12 layouts PASS\r\n";
        log+="28 service stations per layout, aisle and entrance collision, 6 service rooms and work panels PASS\r\n";
        log+="12 layouts, all loot approaches, 36 building walk-throughs with new bypass on every floor, stair patrols, tread drops, 13 lines both directions, lift, cruise, independent view, braking, dismount, search cancellation and vault PASS\r\n";
        var run=new Round(u,port,1,36);
        Walk(run,0,14);Walk(run,-42,14);Walk(run,-42,39);Walk(run,-42,14);Walk(run,-20,14);
        Walk(run,-20,80);Walk(run,44,80);Walk(run,20,80);Walk(run,20,124.5f);
        Walk(run,-60,124.5f);Walk(run,-60,161);Walk(run,-30,161);Walk(run,18,161);Walk(run,18,178);
        log+="Movement, bridge crossing, west ascent and deck traversal PASS\r\n";
        var east=new Round(u,port,1,100);east.pos=new V(60,1.58f,123);
        Walk(east,60,158);Assert(Math.Abs(east.feet-Port.Deck)<.01f,"east ascent");Walk(east,60,123);
        Assert(east.feet<.01f,"descent");east.Jump();Step(east,.28f);Assert(east.feet>.65f,"jump");Step(east,1);Assert(east.grounded&&east.feet==0,"land");
        east.keys[(int)Keys.C]=true;Step(east,.5f);Assert(east.pos.y<1.1f,"crouch");east.ReleaseInput();
        east.pos=new V(-46,1.58f,40.35f);east.yaw=(float)Math.PI;east.pitch=0;Assert(east.View(1).eye.z<40.82f,"camera obstruction");
        Assert(port.Blocked(new V(-6.85f,1.58f,6.8f)),"barricade collision");
        Assert(port.Trace(new V(-6.85f,1,4.9f),V.Z)<3,"occlusion");
        Assert(port.Blocked(new V(0,1.58f,21.92f)),"channel boundary");
        for(int i=0;i<10;i++)for(int j=i+1;j<10;j++)Assert(Models.Gear[i].Length!=Models.Gear[j].Length,"unique models");
        log+="Four heads, nasal recesses and alar pads, bilateral auricles, outward normals at two detail levels PASS\r\n";
            log+="32 character groups, rain fly, hair UVs, helmet and mask, 3 patrol looks, jaw, gaze and expression, near, mid and distant meshes, 10 distinct models, free look, camera obstruction, east stairs, jump, crouch PASS\r\n";
        var a=new Round(u,port,0,713);a.age=Port.RunTime-.1f;Step(a,.21f);Assert(a.done&&!a.win,"exit fail");
        var b=new Round(u,port,7,713);b.Trigger();Assert(b.hits==0 && b.shots==1,"early reaction");
        string path=Path.GetFullPath("checks/profile");var save=new Profile(path);
        save.history.Clear();save.history.AddRange(u.history);save.cfg[0]=37;save.vault=u.vault;save.Save();
        save.shipments.Clear();save.shipments.AddRange(u.shipments);
        save.safeLimit=625;save.gear=hero.gear;save.secondary=hero.secondary;save.mods[5]=hero.mods[5];save.tokens=u.tokens;save.worn=hero.worn;save.owned=hero.owned;save.grades[3]=3;save.durability[3]=24;save.cards=5;save.uses[0]=3;save.classified=true;save.supply[2]=44;save.ammoTier=3;save.shipments[0].planned[1]=505;save.Save();
        var load=new Profile(path);
        Assert(load.classified&&load.uses[0]==3&&load.uses[2]==20&&load.safeLimit==625&&load.shipments[0].planned[1]==505&&load.cards==5&&load.Durability(3)==24&&load.Protection(true)==3&&load.supply[2]==44&&load.CurrentAmmo==3,"card and tier persistence");
        Assert(load.shipments.Count==u.shipments.Count&&load.shipments[0].sold[0]&&load.Sell(0,0)==0&&load.tokens==u.tokens&&load.gear==5&&
               load.secondary==9&&load.mods[5]==hero.mods[5]&&load.Reduction==2,"economic save state");
        Assert(!load.failed && load.history.Count==u.history.Count && load.cfg[0]==37 && load.vault==u.vault,"storage");
        string legacyPath=Path.GetFullPath("checks/profile/old");Directory.CreateDirectory(legacyPath);
        File.WriteAllText(Path.Combine(legacyPath,"depot.txt"),"3|2350|0|1|12|12|1|00000000000000000000|485|5,1,0,0,1,1,3,2\n2026-12-16 21:00|87|7|55\n");
        var legacy=new Profile(legacyPath);
        Assert(!legacy.failed&&legacy.Durability(2)==100&&legacy.Durability(3)==65&&legacy.shipments[0].WearAt(1)==60,"legacy durability defaults");
        legacy.Save();var migrated=new Profile(legacyPath);
        Assert(!migrated.failed&&migrated.tokens==2350&&migrated.HasCard(2)&&migrated.uses[2]==20&&migrated.shipments[0].items.Count==2,"isolated save migration");
        File.WriteAllText("checks/log.txt",log+"Collision, timeout, early input and profile roundtrip PASS");
    }
}
}
