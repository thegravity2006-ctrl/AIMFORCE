using System;
namespace Forge {
static class Avatar {
    static float S(float t)=>(float)Math.Sin(t);
    static float C(float t)=>(float)Math.Cos(t);
    static V Joint(V a,V b,V bend,float upper,float lower,bool knee=false){
        float d=Math.Max(.001f,(b-a).Length);
        V dir=(b-a)*(1/d);
        float along=Round.Clamp((d*d+upper*upper-lower*lower)/(2*d),0,d);
        float radius=(float)Math.Sqrt(Math.Max(.00001f,upper*upper-along*along));
        // Avoid a fully straight knee flipping from one bend axis to
        // another when the ankle reaches the end of its travel.
        if(knee&&d>.771f){
            float bent=.771f+.043f*(1-(float)Math.Exp(-((d-.771f)/.043f)));
            float projected=(bent*bent+upper*upper-lower*lower)/(2*bent);
            along=d*projected/bent;
            radius=(float)Math.Sqrt(upper*upper-projected*projected);
        }
        return a+dir*along+(bend-dir*V.Dot(bend,dir)).Unit*radius;
    }
    static void Bone(Mesh m,Vertex[][] suit,int i,V a,V b,V side,float rest){
        V up=(a-b).Unit;V x=(side-up*V.Dot(side,up)).Unit;
        m.Model(suit[i],a,x,up*((a-b).Length/rest),V.Cross(x,up),1);
    }
    static void Equipment(Mesh m,Vertex[][] suit,V hip,V rib,V up,V front,Round r,Target actor,bool far,bool fitting,V lag,V shoulder){
        bool bot=actor!=null,live=r.mode==0||fitting;
        int Level(int slot)=>!live?2:fitting?r.user.Wear(slot)?r.user.grades[slot]:0:r.Level(slot);
        int pack=bot?(actor.Elite?3:1):Level(0);
        int rig=bot?(actor.Elite?3:1):Level(1);
        int vest=bot?actor.ArmorLevel:Level(2);
        // The jacket is the constant base. One set of shoulder straps serves all
        // three detachable layers and follows the animated torso, including zips.
        if(vest==0)m.Model(suit[27],hip,rib,up,front,1);
        else{
            m.Model(suit[22],hip,rib*(vest==1?.965f:1),up,front*(vest==1?.964f:vest==3?1.05f:1),1);
            if(vest==3&&!far)m.Model(suit[29],hip,rib,up,front,1);
        }
        var mount=pack==0?default:LoadFrame.Mount(hip,rib,up,front,lag,pack);
        if(!bot)m.loadFrame=mount;
        if(pack+rig+vest>0)FieldCloth.Straps(m,suit[25],hip,rib,up,front,mount.shift,shoulder);
        if(rig>0){
            float width=rig==1?.811f:rig==2?1:1.067f;
            float height=rig==1?.824f:rig==2?1:1.084f;
            V anchor=hip+up*(.321f*(1-height))+front*(vest==0?-.017f:vest==3?.009f:0);
            anchor+=up*(.173f*lag.y)+rib*(.13f*lag.x);
            m.Model(suit[23],anchor,rib*width,up*height,front,1);
            if(rig==3&&!far)m.Model(suit[30],anchor,rib,up,front,1);
        }
        if(pack==0)return;
        // Keep the load against the spine as its volume changes. The rain fly
        // uses the exact same coordinate system as the underlying bag.
        m.Model(suit[24],mount.origin,mount.x,mount.y,mount.z,1);
        if(pack==3&&!far)m.Model(suit[28],mount.origin,mount.x,mount.y,mount.z,1);
        if(r.Weather==3)m.Model(suit[21],mount.origin,mount.x,mount.y,mount.z,1);
    }
    static void Headwear(Mesh mesh,Round r,Vertex[][] suit,V head,V side,V up,V look,bool fitting,bool medium){
        int grade=fitting?(r.user.Wear(3)?r.user.grades[3]:0):r.mode==0?r.Level(3):2;
        if(grade==0||r.uncovered){
            if(!r.masked)mesh.Model(medium?Models.MidHair:suit[20],head,side,up,look,NeckPose.Scale);
            return;
        }
        // The mask and protective shell are separate even for a covered face.
        int begin=mesh.count;
        mesh.Model(suit[r.masked?26:19],head,side,up,look,NeckPose.Scale);
        if(grade==3)mesh.Model(suit[31],head,side,up,look,NeckPose.Scale);
        if(grade==2)return;
        V hue=grade==1?new V(1.254f,1.192f,.937f):new V(.753f,.914f,1.076f);
        for(int j=begin;j<mesh.count;j++){
            ref Vertex v=ref mesh.v[j];if(v.mat!=8&&v.mat!=9)continue;
            v.c=new V(v.c.x*hue.x,v.c.y*hue.y,v.c.z*hue.z);
        }
    }
    public static void Draw(Mesh m,Round r,Target actor=null,bool far=false,bool fitting=false,bool display=false,bool medium=false){
        bool bot=actor!=null,zip=!bot&&r.ride!=null;
        var suit=bot?(far?Models.FarGuard[actor.style]:Models.Guard[actor.style]):Models.Suit;
        float t=bot?actor.phase:r.step,run=bot?0:r.runBlend,pace=bot?actor.stride:r.motion*(r.grounded?1:.21f);
        float air=bot?0:Round.Clamp(r.lift*2,0,1),duck=bot?actor.SearchDuck:r.duck,land=bot?0:r.land;
        float pitch=bot?(-.044f+.054f*actor.focus):r.BodyPitch;
        float yaw=bot?actor.facing:r.BodyYaw,lean=duck*.438f+(bot?.085f*pace:.048f*pace+.154f*r.driveLean)+.035f+land*.105f;
        float sway=0,drift=0;
        bool climb=!bot&&r.Climbing;
        float progress=climb?r.ClimbPhase:0;
        float reach=S(progress*(float)Math.PI);
        if(climb){
            yaw=(float)Math.Atan2(r.forward.x,r.forward.z);
            pitch=-.16f+.21f*reach;lean+=reach*.36f;
            air=0;pace=0;
        }
        if(zip){
            yaw=r.CableYaw;
            sway=r.Swing;
            drift=S(r.railTime*3.73f)*air;
            lean=-.135f*air-.078f*sway+.015f*drift;
            pitch=Round.Clamp(pitch,-.52f,.39f);
        }
        float walkX=bot?0:r.walkX,walkZ=bot?1:r.walkZ;
        int gear=bot?(actor.Elite?7:1):r.gear;
        float phaseOffset=bot?actor.style*1.63f+actor.origin.x*.17f+actor.origin.z*.19f:0;
        float scan=bot?(.195f*S(r.age*1.37f+phaseOffset)+.1f*S(r.age*.68f+phaseOffset*1.6f))*(1-actor.focus):0;
        float call=bot?actor.call:0,reading=bot?actor.reading:0;
        if(bot && actor.tour!=null){
            V gaze=r.pos-actor.at;
            float offset=(float)Math.IEEERemainder(Math.Atan2(gaze.x,gaze.z)-yaw,Math.PI*2);
            scan+=Round.Clamp(offset,-.66f,.66f)*actor.focus*(1-reading);
        }
        scan-=.19f*reading+.087f*call;
        lean+=.08f*reading;
        if(bot&&actor.Elite)lean+=.067f*reading;
        // At phase zero the right boot is ahead. Its hip advances and its
        // shoulder recedes, reversed for backpedalling and muted in a strafe.
        float reachAxis=Round.Clamp(walkZ*1.46f,-1,1);
        float effortMix=pace*(1-.52f*duck)*(bot?1-.63f*actor.focus:1-.76f*r.zoom);
        float twist=(.065f+.053f*run)*C(t-.32f)*effortMix*reachAxis+.013f*S(r.age*1.57f+phaseOffset)+scan*.17f;
        V lag=bot?(far?default:new V(.004f*S(t-.93f),.006f*C(2*t-1.11f),0)*pace):
            (zip||climb||fitting||display?default:r.carry.Local(yaw));
        lean+=lag.z*1.48f;
        V side=new V(C(yaw),0,-S(yaw)),f=V.Cross(side,V.Y);
        V bottom=bot?actor.at-V.Y*1.01f:new V(r.pos.x,r.feet,r.pos.z);
        float length=bot?1.57f:r.cycleLength;
        float running=pace*run;
        float loading=.5f-.5f*C(t*2-.10f);
        float height=.888f-.399f*duck-.078f*land+pace*(.017f*run-(.027f+.052f*run)*loading)+.0035f*S(r.age*2+phaseOffset);
        V travelAxis=side*walkX+f*walkZ;
        float movingWeight=Math.Min(1,travelAxis.Length);
        if(movingWeight>.001f)travelAxis=travelAxis.Unit;
        float waistTurn=GroundFrame.Turn(walkX,walkZ,pace);
        float turn=waistTurn-(.069f+.066f*run)*C(t-.045f)*pace*reachAxis*(1-.37f*duck);
        V legSide=side*C(waistTurn)-f*S(waistTurn);
        V legForward=V.Cross(legSide,V.Y);
        var stair=StairPose.Find(r,bottom,f,!zip && (bot||r.grounded));
        if(stair.mix>0){
            height+=stair.waist;
            lean+=stair.mix*(.03f+.062f*(stair.alongZ?f.z:f.x*stair.sign));
        }
        V hip=bottom+V.Y*height-f*(duck*.145f)+legSide*((.027f-.014f*run)*S(t-.09f)*pace);
        if(zip)hip+=f*(.064f*sway-.016f*air)+side*(.024f*drift);
        bool plant=!bot&&!zip&&!climb&&r.grounded&&stair.mix==0;
        V socket=(side*C(turn)-f*S(turn))*.108f+V.Y*(.014f*pace*S(t));
        BootGoal left=default,right=default;
        float slopeBank=0;
        if(plant){
            var frame=new GroundFrame(r,bottom,f);
            left=r.Goal(frame,-1);right=r.Goal(frame,1);
            left.Fit(r.port,bottom);right.Fit(r.port,bottom);
            hip.y-=r.slopeLoad;
            m.supportSpan=left.hold?(hip-socket-left.at).Length:0;
            if(right.hold)m.supportSpan=Math.Max(m.supportSpan,(hip+socket-right.at).Length);
            left.Recover(hip-socket);right.Recover(hip+socket);
            lean+=frame.forwardGrade*(.051f+.073f*pace);
            slopeBank=frame.crossGrade*(.052f+.031f*pace);
        }
        if(!bot)m.pelvis=hip;
        V rib=side*C(twist)-f*S(twist);
        float bank=slopeBank+lag.x*.93f+(bot||zip||climb?0:r.sideLean*.104f)+(.017f+.016f*run)*S(t-.31f)*pace;
        V up=(V.Y*C(lean)+V.Cross(rib,V.Y)*S(lean)+rib*bank).Unit;
        rib=(rib-up*V.Dot(up,rib)).Unit;
        V front=V.Cross(rib,up);
        V shoulderMotion=up*(.013f*effortMix*S(t-.89f)*reachAxis-.26f*lag.x)
            -front*(.013f*effortMix*C(t-.28f)*reachAxis);
        if(!bot){
            m.hipAxis=socket.Unit;m.chestAxis=rib;
            m.shoulderAxis=(rib*.226f+shoulderMotion).Unit;m.armReach=0;
        }
        FieldCloth.Jacket(m,suit[0],hip,rib,up,front,far?0:turn-twist,far?0:.044f*pace*S(t));
        FieldCloth.Cowl(m,suit[14],hip,rib,up,front,lag,effortMix*.023f*S(t-.72f));
        float nod=Round.Clamp(pitch*.66f,-.72f,.64f)+.018f*S(r.age*1.57f)-.016f*pace*S(t*2-.49f)-land*.054f;
        if(bot)nod+=.013f*S(r.age*2.16f+actor.phase)*(1-actor.focus);
        nod-=.49f*reading+.097f*call+.145f*stair.mix;
        V headSide=side*C(scan)-f*S(scan);
        V look=V.Cross(headSide,V.Y)*C(nod)+V.Y*S(nod);
        int faceId=bot?16+actor.style:r.masked?1:15;
        V gazeUp=V.Cross(look,headSide);
        int start=m.count;
        var joint=new NeckPose(hip,rib,up,front,gazeUp);
        V head=joint.head;
        const float size=NeckPose.Scale;
        Vertex[] portrait=medium && !far && faceId>=15?Models.MidHead[faceId-15]:suit[faceId];
        m.Model(portrait,head,headSide,gazeUp,look,size);
        if(faceId==1){
            for(int k=0;k<portrait.Length;k++){
                ref Vertex src=ref portrait[k];
                if(src.mat==9 && src.p.y<.059f)joint.Fit(ref m.v[start+k],src,true);
            }
        }else{
            // Each exported vertex carries a material and an optional 32-step expression code.
            float focus=bot?actor.focus:Round.Clamp(r.zoom+r.runBlend*.38f,0,1);
            float cycle=(r.age+phaseOffset+200*3.76f)%3.76f;
            float blink=Round.Clamp(1-Math.Abs(cycle-2.85f)/(cycle<2.85f?.085f:.132f),0,1);
            blink=blink*blink*(3-2*blink);
            float narrow=Math.Max(.149f*focus,blink);
            if(!far && r.Weather==3 && r.port.Ceiling(head.x,head.z,head.y)>60){
                float squint=.101f+.038f*S(r.age*3.1f+phaseOffset);
                narrow+=squint*(1-narrow);
            }
            // Brief shifts followed by a stable fixation, with continuous transitions across periods.
            float eyes=(r.age+.35f*phaseOffset)*.772f;
            int fixation=(int)Math.Floor(eyes);
            float change=Round.Clamp((eyes-fixation)*16,0,1);
            change*=change*(3-2*change);
            float gaze=fixation*2.464f+phaseOffset;
            float glance=(.00168f*((1-change)*S(gaze)+change*S(gaze+2.464f))+.00012f*S(r.age*5.24f))*(1-focus);
            float dip=((1-change)*C(gaze)+change*C(gaze+2.464f))*.00044f*(1-focus)-.00087f*reading;
            float effort=bot?actor.stride*.29f:r.runBlend;
            // Crossfade fixed oscillator phases so starting and stopping a run
            // never jumps to a different breath late in a match.
            float breath=S(r.age*2.44f+phaseOffset)*(1-effort)+S(r.age*4.03f+phaseOffset)*effort;
            float speech=call*(.5f+.5f*S(r.age*22+phaseOffset))*(.68f+.32f*S(r.age*11.3f));
            float rest=bot?0:(1-pace)*(1-focus)*(.55f+.45f*S(r.age*.94f));
            float lift=.00144f*rest+.0018f*reading;
            if(!far)Models.Lips[faceId-15+(medium?4:0)].Pose(m.v,start,headSide*size,gazeUp*size,look*size,speech,effort,breath,focus,lift);
            for(int k=start;k<m.count;k++){
                ref Vertex v=ref m.v[k];
                if(v.mat>=203 && v.mat<=206){
                    // Evaluate the blend from the reduced positions as well, so
                    // vertices that share a cluster always share the same weight.
                    ref var src=ref portrait[k-start];
                    if(NeckPose.Lower(src.p))joint.Fit(ref v,src,false);
                    continue;
                }
                if(v.mat<32 || v.mat>=200)continue;
                if(LipRig.Tagged(v.mat)){
                    v.mat=far?18:LipRig.Decode(v.mat,speech);
                    continue;
                }
                int tag=(int)v.mat/32;
                v.mat-=tag*32;
                if(far)continue;
                V p=portrait[k-start].p;
                if(tag==1||tag==4||tag==5){
                    EyeRig.Animate(ref v,p,gazeUp*size,look*size,faceId-15,tag,narrow,glance,dip);
                }else if(tag==2){
                    float weight=Round.Clamp((.068f-Math.Abs(p.x))/.052f,0,1);
                    v.p+=(gazeUp*((.0011f-.0054f*weight)*focus+.00075f*blink+lift*(p.x>0?.8f:.42f))+look*(.0018f*focus))*size;
                }
            }
        }
        if(bot&&actor.Elite){
            if(!far)m.Model(Models.Suit[19],head,headSide,gazeUp,look,size);
            for(int s=-1;s<=1;s+=2)
                m.Block(hip+up*.349f+rib*(s*.222f),rib*.083f,up*.027f,front*.109f,0xedb64c,2);
        }
        if(!bot)Headwear(m,r,suit,head,headSide,gazeUp,look,fitting||display,medium);
        Equipment(m,suit,hip,rib,up,front,r,actor,far,fitting||display,lag,shoulderMotion);
        if(bot&&!far)PatrolKit.Radio(m,head,headSide,gazeUp,look,call,r.age,actor.style);
        float runLower=running*(1-r.zoom);
        float lower=bot?.24f*(1-actor.focus)+.53f*(call+reading):zip?.86f:r.swap*1.3f+runLower*(.329f+.046f*C(t*2-.49f));
        float angle=display?-.46f:Round.Clamp(pitch,-.9f,.84f)-lower+(bot?0:.092f*r.kick);
        // Lower the barrel across the body during a sprint. All attachments,
        // the hands and the muzzle share the carried weapon frame.
        float carry=bot||zip||climb||fitting||display?0:running*(1-r.zoom);
        float cross=carry*(-.504f+.059f*C(t-.67f))+lag.x*.58f;
        V gunSide=side*C(cross)-f*S(cross);
        V nose=V.Cross(gunSide,V.Y);
        V dir=nose*C(angle)+V.Y*S(angle),gy=V.Cross(dir,gunSide);
        float cant=carry*(.136f+.058f*S(t-.64f));
        gunSide=gunSide*C(cant)+gy*S(cant);gy=V.Cross(dir,gunSide);
        V ArmRoot(int hand)=>hip+up*.422f+(rib*.226f+shoulderMotion)*hand;
        var frameHeld=HoldFrame.Carry(gear,side,f,up,ArmRoot(1),ArmRoot(-1),gunSide,gy,dir,
            lag,t,carry,bot?actor.focus:r.zoom,bot?0:r.kick,call+reading);
        if(!bot)m.hold=frameHeld;
        if(bot)m.Model(far?(actor.Elite?Models.EliteGear:Models.PatrolGear):Models.Gear[gear],frameHeld.at,gunSide,gy,dir,frameHeld.scale);
        else if(!zip&&!climb&&!fitting)m.Projector(r,frameHeld.at,gunSide,gy,dir,frameHeld.scale);
        if(zip)CableCar.Draw(m,r,bottom,hip,side,f);
        if(!bot&&!zip&&!climb&&!fitting&&r.flash>0)Scene.Pulse(m,r,frameHeld.Muzzle,gunSide,gy,dir);
        for(int s=-1;s<=1;s+=2){
            int i=s<0?2:8;
            V thigh=hip+socket*s;
            V boot,toe,ax;
            if(plant){
                var goal=s<0?left:right;
                boot=goal.at;toe=goal.toe;ax=goal.ax;
            }else{
                var contact=FootCycle.Sample(t,s,length,run,duck);
                float stride=contact.travel*pace*movingWeight;
                float rise=contact.lift*pace;
                boot=bottom+legSide*(s*(.157f+duck*.06f-pace*(.022f+.035f*run)))+travelAxis*stride+
                    f*(-s*.112f*(1-pace)+air*s*.15f+(zip?.259f*air+.127f*sway+.047f*drift*s:0));
                if(zip)boot+=side*(.05f*drift);
                float support=bot||r.grounded?r.port.Ground(boot.x,boot.z,bottom.y+.23f):bottom.y;
                float roll=contact.roll*pace*(walkZ<-.18f?-.62f:1)-air*(s>0?.28f:.41f);
                float ground=Round.Clamp(support,bottom.y-.26f,bottom.y+.265f);
                float pivot=contact.roll*pace;
                float clearance=(pivot<0?-.203f:.081f)*S(pivot)+.103f*(C(pivot)-1);
                boot.y=ground+.105f+Math.Max(rise,clearance)+air*(s>0?.19f:.08f);
                if(climb){
                    float kneeLift=reach*(s>0?.14f:.092f);
                    boot+=V.Y*kneeLift+f*(reach*s*.159f);
                    roll=reach*(s>0?-.22f:.25f);
                }
                if(stair.mix>0){
                    boot=stair.Plant(boot,bottom,side,f,s,pace,duck);
                    roll*=1-stair.mix;
                }
                if(!contact.support&&!zip&&!climb&&stair.mix==0&&r.grounded&&pace>.05f){
                    V span=boot-thigh;
                    if(span.Length>.82f)boot.y+=Math.Min(.209f,(span.Length-.82f)*1.34f);
                }
                V flat=(legForward+legSide*(s*(.154f-.101f*pace))).Unit;
                toe=flat*C(roll)+V.Y*S(roll);ax=V.Cross(V.Y,flat);
            }
            V knee=Joint(thigh,boot,legForward+legSide*(s*(.155f+.19f*duck)),.427f,.395f,plant);
            Bone(m,suit,i,thigh,knee,legSide,.427f);Bone(m,suit,i+1,knee,boot,legSide,.395f);
            if(far)m.Model(suit[i+2],boot,ax,V.Cross(toe,ax),toe,1);
            else FieldBoot.Draw(m,suit[i+2],boot,ax,toe,knee,!medium);
            V sole=boot+toe*.045f;
            if(!bot){
                V print=boot+toe*.064f-V.Cross(toe,ax)*.101f;
                if(s<0){m.leftKnee=knee;m.leftHip=thigh;m.leftAnkle=boot;}
                else{m.rightKnee=knee;m.rightHip=thigh;m.rightAnkle=boot;}
                if(s<0){m.leftFoot=sole;m.printL=print;m.axisL=toe;}
                else{m.rightFoot=sole;m.printR=print;m.axisR=toe;}
            }
            V shoulder=ArmRoot(s);
            V wrist=frameHeld.Wrist(s);
            if(bot && s<0){
                V ear=head+(gazeUp*.019f-headSide*.193f+look*.044f)*size;
                V wristCheck=hip+up*.441f+f*.365f-side*.021f;
                wrist+=(ear-wrist)*call+(wristCheck-wrist)*reading;
            }
            if(climb){
                V hold=r.grip+side*(s*.239f)+V.Y*.047f;
                V natural=shoulder+f*(.213f+.122f*reach)-V.Y*(.35f+.117f*reach);
                V aimed=natural+(hold-natural)*Round.Clamp(reach*1.54f,0,1);
                V offset=aimed-shoulder;
                wrist=shoulder+offset.Unit*Math.Min(.555f,offset.Length);
            }
            if(fitting)wrist=shoulder+rib*(s*.079f)-V.Y*.537f+f*.065f;
            if(zip)wrist=CableCar.Handle(bottom,f)-V.Y*.078f+side*(s*CableCar.GripOffset);
            V elbow=Joint(shoulder,wrist,side*(s*(.56f+.061f*run))-V.Y*(.73f+.061f*running*S(t)*s)-f*(.42f+.122f*running*C(t)*s),.30f,.259f);
            if(!bot){
                m.armReach=Math.Max(m.armReach,(wrist-shoulder).Length);
                if(s<0)m.wristL=wrist;else m.wristR=wrist;
            }
            int upperStart=m.count;
            Bone(m,suit,i+3,shoulder,elbow,side,.30f);
            int lowerStart=m.count;
            Bone(m,suit,i+4,elbow,wrist,side,.259f);
            if(!far&&!medium){
                V upperAxis=(shoulder-elbow).Unit,lowerAxis=(wrist-elbow).Unit;
                V fold=(upperAxis+lowerAxis).Unit;
                float flex=Round.Clamp((1+V.Dot(upperAxis,lowerAxis))*.62f,0,1);
                FieldCloth.Sleeve(m,suit[i+3],upperStart,upperAxis,fold,flex,false);
                FieldCloth.Sleeve(m,suit[i+4],lowerStart,lowerAxis,fold,flex,true);
            }
            if(bot && !far){
                PatrolKit.Insignia(m,shoulder,elbow,side,s,actor.style);
                if(s<0 && (actor.tour!=null||actor.Elite))PatrolKit.Readout(m,wrist,elbow,side,V.Y-f*(.4f*reading),r.age,actor.tour!=null?actor.tour.number:actor.scavenge+3);
            }
            if(fitting)m.Model(suit[i+5],wrist,side,V.Y,f,1);
            else if(climb)m.Model(suit[i+5],wrist,side,f,V.Y*-1,1);
            else if(zip)m.Model(suit[i+5],wrist,side,V.Y*-1,f*-1,1);
            else if(s<0 && call+reading>.0001f){
                V palmUp=(gunSide*(-1+call)-V.Y*call).Unit;
                V finger=(dir*(1-call-reading)+f*(call+reading)).Unit;
                V knuckle=V.Cross(palmUp,finger).Unit;
                m.Model(suit[i+5],wrist,knuckle,palmUp,V.Cross(knuckle,palmUp),1);
            }
            else frameHeld.Glove(m,suit[i+5],wrist,s);

        }
    }
}
}
