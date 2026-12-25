"""Continuous neck, shaped stand collar and binding for the field jacket.
The neck base stays in the torso frame at runtime. All dimensions in metres.
"""
def folded_collar():
    # Same low-frequency fabric noise stream as the preceding field suit.
    table=[[rnd.random()-.5 for _ in range(26)] for _ in range(17)]
    def panel(t,a):
        co,si=cos(a),sin(a)
        bend=sin(2*a+.55)*(1-t)*.0048
        h=.47+(.093-.013*si+.004*sin(3*a+.47))*t+bend
        pleat=sin(12*t-1.31*co+.58*sin(2*a))+.41*sin(19*t+3*a)
        w=.152-.073*t**1.34+.012*sin(pi*t)+.005*pleat
        d=.134-.048*t**1.28+.007*sin(pi*t)+.0042*pleat
        u=a/(2*pi)*26
        r=min(16,int(t*16))
        fleck=table[r][int(u)%26]*(1-u%1)+table[r][(int(u)+1)%26]*(u%1)
        return (co*(w+.0023*fleck),h+.0021*pleat,si*(d+.0022*fleck)+.016*t)
    n=64
    def shell(name,loops,col,mat):
        vs=[];fs=[]
        for j,loop in enumerate(loops):
            for i in range(n):
                vs.append(loop(i*2*pi/n))
                if j:
                    a=(j-1)*n+i;b=(j-1)*n+(i+1)%n
                    fs.append((a,b,b+n,a+n))
        return item(name,vs,fs,col,mat,0,True)
    def offset(a,t,dr,dh):
        x,h,z=panel(t,a)
        return (x+dr*cos(a),h+dh,z+dr*sin(a))
    shell('Gaiter | bias cut',[(lambda a,t=i/19:panel(t,a)) for i in range(20)],olive,9)
    # Fold the hem inward into the liner. No opaque horizontal cap under the jaw.
    shell('Gaiter | rolled edge',[
        (lambda a,t=t,r=r,y=y:offset(a,t,r,y)) for (t,r,y) in
        ((.917,.0007,0),(.958,.0015,0),(1,.0013,0),(1,-.001,.0018),(1,-.005,.0009),(1,-.008,-.002))],0x494c3e,8)
    shell('Gaiter | lining',[
        lambda a:offset(a,1,-.008,-.002),lambda a:offset(a,.895,-.011,-.004),
        lambda a:offset(a,.702,-.022,-.012),lambda a:offset(a,.52,-.028,-.019)],0x30352f,8)
    for i in range(62):
        a=2*pi*i/62
        cord('Overlock',offset(a,.964,.0018,-.0012),offset(a+.053,.964,.0018,-.0012),.00072,0xada183,8,4)
    # Diagonal opening with a bound placket, zipper teeth and hinged pull tab.
    def placket(t,dx,dr):
        return offset(1.52+(.76-t)*.39+dx,t,dr,0)
    for s in (-1,1):
        piping('Throat binding',[placket(.045+j*.045,.075*s,.002) for j in range(20)],.0033,0x3e463b)
    for i in range(18):
        t=.066+.045*i
        cord('Zip coil',placket(t,-.034,.0034),placket(t,.034,.0034),.00138,0x7c7563,8,5)
    x,y,z=placket(.813,0,.005)
    box('Gaiter zip',x,y,z,.016,.015,.01,0x4e5247,.002)
    for s in (-1,1):cord('Slider edge',(x+s*.004,y,z+.004),(x+s*.004+.006,y-.021,z+.024),.00174,brass)
    cord('Slider end',(x+.002,y-.021,z+.024),(x+.01,y-.021,z+.024),.0021,brass)

def attached_height(y,angle):
    # Transition rim slopes from the underside of the chin to the occiput.
    # Remap only the lowermost rings. Preserve all orbital and nasal landmarks.
    return y+27*(1-sin(angle))*max(0.,(79-y)/71)

def extend_neck(vertices,faces,n,kind):
    # The very first ring of the skull doubles as the last ring of the neck.
    # Shared positions AND normals prevent the seam opening during a head turn.
    last=0
    for layer in range(1,22):
        u=layer/21
        start=len(vertices)
        for i in range(n):
            a=i*2*pi/n
            x,z=cos(a),sin(a)
            top_x,top_y,top_z=vertices[i]
            y=top_y-(top_y+.076)*u
            t=(y+.076)/.148
            chord=abs(x)-(.28+.73*t)
            width=.0529+.031*(1-t)**3+.009*t**3+.0014*cos(a*4-t*1.74)
            front=.056+.018*(1-t)**3+.014*t*t
            muscle=.0066*math.exp(-(chord/.153)**2)*max(0,z+.14)*sin(t*pi)
            ridge=.0039*math.exp(-(x/.235)**2-((y+.008)/.014)**2)*max(0,z)
            crease=.0007*math.exp(-((y+.019+.002*cos(a*4))/.0038)**2)*max(0,z)
            vx=x*(width+muscle)*(1,.978,1.035,1.008)[kind]
            vz=z*(front+muscle+ridge-crease)-.017+.012*t
            # Sharper break below the chin, broad blend up the back of the neck.
            dist=.021+.020*(1-z)
            w=max(0.,1-(top_y-y)/dist)
            w=w*w*(3-2*w)
            # Sweep back beneath the chin before descending into the throat.
            # The back of the neck retains its original vertical tangent.
            recess=.017*max(0,z)**2*sin(pi*(1-w))
            vertices.append((vx+(top_x-vx)*w,y+recess,vz+(top_z-vz)*w))
            j=(i+1)%n
            faces.append((start+i,start+j,last+j,last+i))
        last=start

def neck_tone(x,y,z):
    if y>68:return (1,1,1)
    a=math.atan2(x,z+10)
    # Occlusion of the throat falls off below the mandible and just above the hem.
    edge=35-27*sin(a)
    strength=max(0.,min(1.,(edge-y+19)/32))
    shade=math.exp(-((y+18+18*sin(a))/18)**2)
    jaw=math.exp(-((y-edge+8)/17)**2)
    tone=1-strength*(.159+.162*shade+.173*jaw*max(0.,sin(a)+.16))
    return (tone,tone-.027*strength,tone-.032*strength)

