"""Local facial landmarks, tapered whisker meshes and stitched sleeve details.
Loaded by operator.py; all parts inherit its metre scale and original rig pivots.
"""
# Author the two rolled surfaces and recessed line together. Coordinates on
# their inner borders must match exactly, even after an asymmetric expression.
labial_uv={}
def lips(kind,point,skin,lip):
    span=(31.86,32.85,34.32,32.28)[kind]
    warmth=(0xb57662,0x9c6452,0x805040,0xa16c5a)[kind]
    groove=(0x472b25,0x40231f,0x341e1a,0x422520)[kind]
    for region,name,shade,rows in [(0,'Lip | upper roll',lip,8),(1,'Lip | lower roll',warmth,8),(2,'Lip | contact',groove,4)]:
        vs=[];faces=[];tones=[];uv=[]
        for i in range(49):
            t=i/48
            x=(2*t-1)*span
            a=abs(x)
            arc=max(0.,sin(pi*t))
            seal=.062+.194*arc**.54
            def bump(center,width):return math.exp(-((a-center)/width)**2)
            ridge=.68*bump(8.51,6.18)-.41*bump(0,4.86)
            corner=(-1.18,-1.21,-.24,-1.93)[kind]*(1-arc)
            y0=61.67+.72*ridge+corner+.46*(t-.5)+.18*sin(t*5*pi+.3)
            wing=arc**.62
            bow=(4.81,5.13,6.21,4.45)[kind]+1.41*ridge+.42*bump(17,7)
            pillow=(6.61,6.12,7.96,6.03)[kind]-.41*bump(0,3.8)
            base=.134+1.03*wing
            for j in range(rows+1):
                u=j/rows
                if region==2:
                    y=y0+seal*(2*u-1)
                    z=base-.24*wing*sin(pi*u)
                    colour=(.83+.22*abs(u*2-1),)*3
                else:
                    upper=region==0
                    y=y0+(1 if upper else -1)*(seal+(.35+wing*(bow if upper else pillow))*u)
                    roll=sin(pi*u)**.84*(1.0+.47*cos(pi*u))
                    volume=1.48+.73*bump(0,6) if upper else 1.95+.39*bump(9,8)
                    z=base*(1-u*u)+volume*wing*roll-.27*u**4
                    # The pigment fades to skin tone over the outer bevel.
                    mix=max(0,min(1,(u-.57)*2.51))
                    mix=mix*mix*(3-2*mix)
                    shadeY=(.866 if upper else .898)+(.165 if upper else .203)*sin(pi*u)+.16*u**4
                    colour=tuple(shadeY*(1+mix*((skin>>b&255)/(shade>>b&255)-1)) for b in (16,8,0))
                k=len(vs)
                vs.append(point(x,y,z))
                uv.append((t,u));tones.append(colour)
                if i and j:
                    q=(k-rows-2,k-rows-1,k,k-1)
                    faces.append(tuple(reversed(q)) if region==1 else q)
        ob=item(name,vs,faces,shade,114-region,0,True)
        skin_tones(ob,shade,tones)
        labial_uv[ob.name]=uv

def relief(kind,x,y):
    # Dimensions and offsets in mm. Preserve the original sockets and lip seam.
    a=abs(x)
    def lump(cx,cy,rx,ry):
        return math.exp(-((a-cx)/rx)**2-((y-cy)/ry)**2)
    z=0.
    # Malar arch over a tapered cheek hollow; a shallow trough below the lower lid.
    z+=2.49*lump(58,109,26,21)-1.96*lump(66,83,23,23)
    z-=1.04*lump(36,124-.11*(a-29),17,4.5)
    z+=1.77*lump(27,151+.13*(a-24),19,9)-1.18*lump(11,151,4,12)
    # Glabella, paired alar pads, the central ridge and the wings of the nostril.
    z+=1.8*lump(0,145,10,14)+1.6*lump(0,102,8.4,5.9)
    z+=2.65*lump(13.7,93.7,6.5,5.9)-2.45*lump(10.6,87,5.8,3.1)
    z+=1.99*lump(1.1,87.3,3.4,6.3)-1.36*lump(20.4,90.4,2.9,8.1)
    z-=1.82*lump(20+(89-y)*.515,77,4.5,15)
    # Mental crease, chin pad and slight left/right difference in the jaw.
    z+=3.74*lump(8.4,30,19,12)-1.14*lump(0,28,3.7,7.7)
    z-=1.28*lump(0,49.8,22,3.7)
    z+=1.84*lump(63,49,19,13)
    if x>0:z+=.87*lump(43,107,29,26)-.66*lump(34,62,14,9)
    z-=(1.52 if kind==0 else .86)*lump(39,133,17,10)
    if kind==3:z-=1.15*lump(16,158,3.1,9.7)
    # A shallow temporal hollow, subtler tear trough and sloping cheek pad.
    z-=2.62*lump(81,141,19,23)
    z+=1.39*lump(48,112+.17*(a-41),23,12)-1.32*lump(66,81,18,19)
    z+=.93*lump(39,129+.047*(a-38),16.8,3.13)
    z-=1.36*lump(34,142,17,4.8)
    z+=1.31*lump(32,148,18,6.1)+.63*lump(61,151,17.2,7.1)
    z+=1.42*lump(0,100,7.5,6.7)-.8*lump(4,92,5.9,2.2)
    z+=1.15*lump(15.1,93,4.16,5.1)-.92*lump(18.44,88.3,3.23,3.31)
    z+=1.23*lump(7.3,69,5.55,5.6)+1.37*lump(12.4,57,13.2,4.7)
    z-=2.16*lump(31.9,61.4,5.82,5.78)+.73*lump(35,54.3,8.24,6.61)
    z+=1.29*lump(21.7,55.3,10.35,8.38)-1.14*lump(12.41,52.96,16.1,4.1)
    z-=.87*lump(17.9+.57*(88-y),76.2,2.47,11.9)
    if x<0:z+=.91*lump(27,110.2,12,15)-.47*lump(21.4,75.2,5.41,8.71)
    # Broken orbital fold and a soft pad beneath the lower lashes.
    z+=.68*lump(44,126.1-.042*(a-40),16,4.1)-.49*lump(49,120.7+.081*(a-43),16,3.8)
    z-=.64*lump(45,143.31-.093*(a-44),13.6,2.42)
    z+=.63*lump(54,145.8,9.47,4.63)
    z+=.81*lump(43,37+.39*(a-44),13,9.4)-.52*lump(26,41,8,12)
    return z*(1,.78,.85,1.04)[kind]

def moustache(kind,pt):
    # Root rows follow the philtrum and taper at the outer corner. Keep
    # individual strands joined to the lip instead of parallel solid rods.
    silver=kind==3
    colors=(0x52463d,0x736354,0x918373,0x4e463d,0xa08e79) if silver else (0x3e2a22,0x563829,0x694a33,0x835e47,0x492e22)
    rng=random.Random(3102+kind*77)
    buckets=[([],[]) for _ in colors]
    for side in (-1,1):
        for i in range(507 if silver else 435):
            a=rng.uniform(.013,.994)
            q=sin(a*pi)**.56
            x=.36+(36.53 if silver else 33.1)*a
            root=(76.72 if silver else 75.29)+2.09*q-(9.7 if silver else 8.41)*a**1.63-1.57*math.exp(-(x/4.11)**2)
            length=(4.69 if silver else 3.86)+4.44*q
            t=rng.random()
            y=root-t*length*.58+rng.uniform(-.63,.65)
            drop=(1-.47*t)*length*rng.uniform(.52,1.14)
            spread=(1.36+1.89*a+.74*q)*rng.uniform(.52,1.23)+rng.uniform(-.88,.69)
            if x<2.5:spread*=.72
            w=rng.uniform(.114,.364)*(.72+.31*q)
            z=rng.uniform(.18,1.29)+.46*t
            p=(x+.44*spread)*side
            tip=(x+spread)*side
            vs,fs=buckets[rng.choices(range(5),weights=(25,30,14,21,10))[0]]
            k=len(vs)
            vs.extend([pt(side*x-w,y,z),pt(side*x+w,y,z),
                       pt(p-w*.71,y-drop*.47,z+1.62),pt(p+w*.71,y-drop*.47,z+1.62),
                       pt(tip,y-drop,z+2.16-.53*a)])
            fs.extend(((k,k+1,k+3,k+2),(k+2,k+3,k+4)))
    for j,(vs,fs) in enumerate(buckets):
        item('Moustache | tapered locks',vs,fs,colors[j],8,0,True)

def mantle(kind,point,section,skin):
    # Thin raised ribbons with feathered ends, in the same local space as the skull.
    def trace(label,curve,rise,width,color,depth=.58,steps=17):
        v=[];q=[]
        for j in range(steps+1):
            u=j/steps
            x,y=curve(u)
            w=width*max(.025,sin(pi*u)**.61)
            for side in (-1,0,1):
                v.append(point(x,y+w*side,depth+rise*(1-abs(side))))
            k=3*j
            if j:q.extend(((k-3,k,k+1,k-2),(k-2,k+1,k+2,k-1)))
        if v[0][0]<v[-1][0]:q=[tuple(reversed(f)) for f in q]
        item(label,v,q,color,18,0,True)
    for s in (-1,1):
        trace('Lower eyelid rim',lambda t:(s*(23+34*t),129.6+2.2*t-1.38*sin(t*pi)),.24,.86,tint(skin,.965))
        trace('Lacrimal fold',lambda t:(s*(18.4+7*t),134-1.76*sin(t*pi)+t),.47,.93,tint(skin,.79),.81)
        for j in range(3 if kind==3 else 2):
            trace('Outer canthus',lambda t:(s*(57+14*t),135.8-j*2.4+t*(3.7-j*5.2)+.32*sin(7*t)),.14,.38,tint(skin,.895),.54)
        for j in range(2):
            trace('Glabella crease',lambda t:(s*(6.1+j*5.8+t*(6+j*2.2)),149+14*t+1.4*sin(4*t)),.16,.46,tint(skin,.91),.48)

        trace('Philtrum pillar',lambda t:(s*(3.3+3.8*t),81.38-10.4*t),.34,.68,tint(skin,1.035))
        trace('Mouth corner',lambda t:(s*((31.86,32.85,34.32,32.28)[kind]-.21+3.83*t),61.67+(-1.18,-1.21,-.24,-1.93)[kind]+.27*s-2.71*t),.17,.39,tint(skin,.81))
        trace('Suborbital fold',lambda t:(s*(25.2+29.8*t),125.48-2.39*sin(t*pi)+1.82*t),.17,.54,tint(skin,.936),.42)

        trace('Cheek ridge',lambda t:(s*(21.4+11.42*t),89.48-23.8*t+1.28*sin(6*t)),.14,.79,tint(skin,.971),.43)
        if kind in (0,3):
            trace('Chin cleft',lambda t:(s*(1.21+15.83*t),51.38-2.41*sin(t*2.02)),.37,.61,tint(skin,.861),.52)
    # One shallow break above the left brow, not shared by other heads.
    if kind==0:
        trace('Brow mark',lambda t:(-49.8+10.8*t,164.6-22.9*t+sin(t*9)*.54),.29,.96,0xb7826a,1.22)
        trace('Brow ridge',lambda t:(-48.8+10.8*t,164.6-22.9*t+sin(t*9)*.54),.32,.47,0xdeac89,1.29)
    if kind in (0,3):
        for j in range(2):
            trace('Forehead line',lambda t:(-36+72*t,168.8+j*6+1.4*sin(t*pi)+.45*sin(19*t+j)),.14,.39,tint(skin,.927),.46,29)
    # Each whisker has a tapered tip and its own tangent on the curved surface.
    # Micro detail uses fixed random streams, independent of procedural level rolls.
    rng=random.Random(807+1401*kind)
    palette=((0x523e34,0x635043,0x775a4a,0x563f31),(0x312821,0x513f31,0x654736,0x30261e),
             (0x2d2724,0x392d24,0x52392a,0x483122),(0x71655b,0x928476,0x4d443b,0x57483c))[kind]
    buckets=[([],[]) for _ in palette]
    for i in range((4900,2100,1650,2250)[kind]):
        y=rng.uniform(13,131)
        w=section(y)[0]
        x=rng.uniform(-.986,.986)*w
        a=abs(x)
        cheek=40.3+67*min(1,a/91)**2.42+3.3*sin(a*.26)
        underlip=abs(x)<13 and 42<y<52-abs(x)*.27
        moustache=69<y+.05*a<80.9-.22*a and a<37 and kind in (0,2)
        if y>cheek and not (underlip or moustache or (a>86 and y<126)):continue
        if abs(y-62)<7.44 and a<38:continue
        if a<4 and moustache and rng.random()<.58:continue
        j=rng.randrange(4)
        vs,fs=buckets[j]
        k=len(vs)
        size=rng.uniform(.69,1.99)*(1.09 if kind==0 else .96)
        width=rng.uniform(.076,.172)
        dx=(1 if x>0 else -1)*size*(.53 if moustache else .174)+rng.uniform(-.41,.41)
        dy=-size
        x1=x+dx
        if y+dy<9 or abs(x1)>section(y+dy)[0]-.67:continue
        angle=math.asin(max(-1,min(1,abs(x1)/section(y+dy)[0])))
        if y+dy<attached_height(8,math.pi/2-angle)+.5:continue
        inset=rng.uniform(.18,.96)
        vs.extend([point(x-width,y,inset),point(x+width,y,inset),point(x1,y+dy,inset+.61+size*.25)])
        fs.append((k,k+1,k+2))
    for i,(vs,fs) in enumerate(buckets):
        if fs:item('Jaw | micro groom',vs,fs,palette[i],8)

def sleeve_detail(s):
    # A pliable reinforcement wraps the front of the sleeve below the cap.
    def wrap(a,h,r=0):
        t=(h+.143)/.188
        return (s*(.089+r+.006*t)*sin(a),h,(.094+r+.015*t)*cos(a))
    for j in range(3):
        y=-.128+j*.039
        path=[wrap(.08+.914*i/15,y+.014*sin(pi*i/15)+.014*j*i/15,.0014) for i in range(16)]
        piping('Sleeve | raised dart',path,.0024,0x343932)
        for i in range(1,14,2):
            a=Vector(path[i]);b=Vector(path[i+1])
            cord('Sleeve | bar tack',a+Vector((0,.0008,.0021)),b+Vector((0,.0008,.0021)),.00071,0x978a69,8,4)
    # Textile shoulder tab with an original topographic chevron and woven border.
    box('Sleeve | loop panel',s*.101,-.078,-.002,.008,.104,.115,0x282f2d,.004)
    for side in (-1,1):
        cord('Sleeve | patch trim',(s*.106,-.123,side*.052-.002),(s*.106,-.033,side*.052-.002),.00165,sand,8,5)
        cord('Sleeve | patch trim',(s*.106,-.078+side*.045,-.054),(s*.106,-.078+side*.045,.05),.00165,sand,8,5)
        for lane in range(3):
            y=-.047-lane*.018
            cord('Sleeve | relief chevron',(s*.107,y-.018,side*.036-.002),(s*.107,y,-.002),.0034,brass if lane==0 else 0x9b9e85,8,5)
    for side in (-1,1):
        for j in range(4):
            z=-.028+.019*j
            cord('Sleeve | trim tack',(s*.107,-.079+side*.039,z-.0037),(s*.107,-.079+side*.039,z+.0037),.00093,0x91815f,8,4)
    # Shoulder seam retention loop.
    cord('Sleeve | keeper',(s*.036,.015,.106),(s*.077,.006,.093),.0071,ink)
    for i in range(3):
        x=.043+.012*i
        cord('Sleeve | keeper rib',(s*x,.021-i*.0025,.104-.0034*i),(s*x,.007-i*.0025,.104-.0034*i),.0023,web)

