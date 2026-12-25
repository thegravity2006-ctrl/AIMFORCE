using System;
namespace Forge {
// Head motion is rotation about the upper cervical joint. The lower rings
// blend down to the torso frame. The camera and hit volumes
// are deliberately independent of these cosmetic transforms.
struct NeckPose {
    public const float Scale=.91f;
    public const float Hinge=.101f;
    public readonly V head,basePoint;
    readonly V side,up,front;
    public NeckPose(V hip,V rib,V vertical,V forward,V skullUp){
        side=rib;up=vertical;front=forward;
        basePoint=hip+up*(.658f-Hinge*Scale)+front*.028f;
        // Let the top of the neck straighten a little as the shoulders lean.
        head=basePoint+((up*.46f+V.Y*.54f).Unit-skullUp)*(Hinge*Scale);
    }
    public static bool Lower(V p)=>p.y<.052f && p.z<.085f;
    public void Fit(ref Vertex v,Vertex src,bool hood){
        V p=src.p;
        float t=Round.Clamp((p.y+.046f)/.097f,0,1);
        float anchor=1-t*t*(3-2*t);
        if(!hood){
            float edge=Round.Clamp((p.z-.049f)/.035f,0,1);
            // Only the jaw has a stiff leading edge. All vertices under the
            // collar belong to the chest, including the forward throat ridge.
            float jaw=Round.Clamp((p.y+.04f)/.045f,0,1);
            anchor*=1-edge*edge*(3-2*edge)*jaw*jaw*(3-2*jaw);
        }
        V fixedAt=basePoint+(side*p.x+up*p.y+front*p.z)*Scale;
        V n=side*src.n.x+up*src.n.y+front*src.n.z;
        v.p+=(fixedAt-v.p)*anchor;
        v.n=(v.n+(n-v.n)*anchor).Unit;
    }
}
}
