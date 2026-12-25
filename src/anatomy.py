"""Auricle and nasal surfaces in head-local millimetres. Loaded by operator.py."""
# Colour multipliers are indexed by the same vertices in Blender and in the
# desktop export. No texture lookup in world space when the head turns.
dermis={}
def skin_tones(ob,rgb,tones):
    assert len(tones)==len(ob.data.vertices)
    dermis[ob.name]=tones
    paint=ob.data.color_attributes.new(name="Complexion",type='FLOAT_COLOR',domain='POINT')
    base=[((rgb>>bit&255)/255)**2.2 for bit in (16,8,0)]
    for entry,colour in zip(paint.data,tones):
        entry.color=tuple(min(1,max(.001,k)**2.2*c) for k,c in zip(colour,base))+(1,)

def pinna(kind,s,skin):
    # The angular parameter runs from the root in front, over the helix
    # to the back of the ear. Both sides of the pinna share the rim.
    vertices=[];quads=[];colour=[]
    sectors=52
    size=(1,.947,.981,1.07)[kind]
    sweep=(.179,.147,.12,.215)[kind]+.009*s
    flare=(0,1.22,-.4,-2.64)[kind]
    def point(r,a,back=0):
        u,v=r*cos(a),r*sin(a)
        def gauss(x,y,w,h):
            return math.exp(-((u-x)/w)**2-((v-y)/h)**2)
        # A broad superior pole, a rounded lobule, and the notch between
        # the tragus and antitragus, with a slightly different cant per side.
        w=18.46+3.27*v-1.27*v*v
        z=1.52+size*(u*w-33.5*v*sweep-3.58*gauss(.75,-.434,.252,.133))
        y=115.96+size*(33.67*v+1.72*u*v-1.88*gauss(.5,-.66,.445,.32))+.55*s
        bowl=gauss(.122,.008,.483,.381)
        canal=gauss(.229,-.122,.218,.165)
        scapha=math.exp(-((r-.684)/.139)**2)
        helix=math.exp(-((r-.874)/.136)**2)
        weight=min(1.,max(0.,(v+.897-.42*u)*2.19))
        stem=gauss(-.383+.115*v,-.046,.147,.454)
        fork=gauss(-.276+.425*(v-.33),.441,.159,.24)
        branch=gauss(-.04,.34+.097*u,.394,.092)
        root=gauss(.544,.154+.31*u,.399,.108)
        crest=gauss(-.31,-.437,.234,.172)
        tragus=gauss(.623,-.102,.197,.231)
        lobe=gauss(.021,-.756,.507,.277)
        ridge=4.94*stem+4.19*fork+2.76*branch+4.17*root
        lip=5.32*helix*weight-1.72*scapha*weight
        # Skull attachment sits well inside the cheek, and the free edge
        # rolls round before the rear surface returns to the attachment.
        plane=106.12+flare-4.88*u+1.23*v
        x=plane+ridge+lip+3.64*crest+6.57*tragus+3.83*lobe-3.87*bowl-2.43*canal
        x-=3.78*max(0,(r-.942)/.058)**1.47
        if back:
            x=plane-back
            z-=.91*r*u
        vertices.append((s*x*.001,y*.001,z*.001))
        blush=.054*weight+.068*bowl+.033*lobe
        tone=.922+.027*helix-.087*scapha*weight-.112*bowl-.388*canal
        if back:tone=.921
        colour.append((tone+blush*.51,tone-blush*.58,tone-blush*.31))
    point(0,0)
    def face(*corners):
        quads.append(corners if s>0 else tuple(reversed(corners)))
    ring=0
    for r,back in [(i/17,0) for i in range(1,18)]+[(.958,6.51),(.854,8.13),(.63,11.81),(.33,16.49)]:
        start=len(vertices)
        for i in range(sectors):
            point(r,i*2*pi/sectors,back)
            j=(i+1)%sectors
            if ring:face(ring+i,start+i,start+j,ring+j)
            else:face(0,start+i,start+j)
        ring=start
    pole=len(vertices)
    point(0,0,19)
    for i in range(sectors):face(ring+i,pole,ring+(i+1)%sectors)
    rgb=tint(skin,.988)
    ear=item('Auricle | folded helix, concha and tragus',vertices,quads,rgb,18,0,True)
    skin_tones(ear,rgb,colour)
    assert len(quads)==22*sectors and len(ear.data.edges)==len(vertices)+len(quads)-2
    assert ear.data.vertices[0].normal.x*s>.64

def nare(kind,x,y):
    # A slanted oval, pinched medially and fuller under the lateral ala.
    # The fold, its pigment and the concave opening use this same boundary.
    side=1 if x>=0 else -1
    center=(10.46,10.95,12.21,10.11)[kind]+.178*side
    a=(abs(x)-center)/(4.58,4.66,5.55,4.13)[kind]
    mid=87.74+.91*a-.43*a*a+.103*side
    b=(y-mid)/(1.79+.198*max(-1,min(1,a)))
    return math.sqrt(a*a+b*b)

def nose_form(kind,x,y):
    if y<74 or y>119 or abs(x)>35:return 0
    a=abs(x)
    def bump(cx,cy,w,h):return math.exp(-((a-cx)/w)**2-((y-cy)/h)**2)
    radius=nare(kind,x,y)
    recess=5.74*math.exp(-1.87*radius**3)
    rim=1.21*math.exp(-((radius-1.18)/.331)**2)
    wing=(15.79,16.33,18.21,15.34)[kind]
    vault=1.72*bump(wing,93.31,5.56,6.64)-1.69*bump(wing+5.53,91.47,2.58,6.92)
    column=2.43*bump(0,86.03,3.86,4.37)
    bulb=2.6*bump(5.66,99,7.19,7.54)-1.53*bump(0,101,6.53,7.86)
    return rim-recess+vault+column+bulb

def complexion(kind,x,y,z):
    if y>106 and (z>16 or abs(x)>72):
        a=math.atan2(x,z)
        distance=growth_edge(kind,a)-y
        if -10<distance<10:
            # A short diffuse band below the roots, muted at the temples.
            feather=.128*math.exp(-((distance+.91)/4.98)**2)
            return (1-feather,1-.941*feather,1-.883*feather)
    if z>105 and abs(x)<29 and 78<y<113:
        r=nare(kind,x,y)
        lumen=math.exp(-1.11*r**4)
        shadow=math.exp(-((abs(x)-19.88)/3.61)**2-((y-90.32)/7.42)**2)
        t=1-.703*lumen-.132*shadow
        return (t+.045*lumen,t-.058*lumen,t-.032*lumen)
    if z>38 and abs(x)>38 and 87<y<127:
        # Soften the abrupt malar highlight under the lower eyelid.
        a=math.exp(-((abs(x)-57.4)/20.47)**2-((y-109.1)/10.56)**2)
        return (1-.047*a,1-.022*a,1-.018*a)
    return (1,1,1)
