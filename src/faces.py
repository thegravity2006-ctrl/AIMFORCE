# Included from operator.py. Units and pivots are shared with the original helmet.
# Horizontal sections of the skull, jaw and nose, in millimetres.
def sculpt(kind):
    scout=kind>0
    part(('16 Open face | courier','17 Patrol | rust beret','18 Patrol | canvas cap','19 Patrol | silver crest')[kind],(.56+.42*kind,1.445,.028))
    skin=[0xd29b78,0xb8825f,0x915f42,0xcd9875][kind]
    hair=[0x45332b,0x3e2d25,0x261f1b,0x51483d][kind]
    lip=[0xab6957,0x935d4c,0x794338,0x945d50][kind]
    # y, half width, front plane, rear plane, nose prominence
    profile=[(8,24,94,45,0),(14,41,108,18,0),(22,55,119,-27,0),(34,69,122,-44,0),
             (49,78,122,-65,0),(65,83,121,-78,0),(76,87,120,-85,0),(85,91,119,-91,8),
             (92,94,118.5,-96,25),(98,96,118,-99,30),(107,98,118,-102,26),
             (124,100,116,-105,18),(139,99,114,-106,10),(155,98,117,-106,4),
             (175,98,116,-105,0),(205,97,112,-102,0),(235,90,99,-92,0),
             (264,72,78,-79,0),(282,41,50,-54,0),(290,9,9,-12,0)]
    if kind==0:
        profile=[(y,w*(1-.022*math.exp(-((y-26)/33)**2)+.041*math.exp(-((y-53)/18)**2)),f+2.7*math.exp(-((y-33)/23)**2),b,n*.995) for y,w,f,b,n in profile]
    if kind==2:
        profile=[(y,w*(1+.112*math.exp(-((y-50)/44)**2)),f-3*math.exp(-((y-65)/36)**2),b,n*.72) for y,w,f,b,n in profile]
    if kind==3:
        profile=[(y,w*(1-.091*math.exp(-((y-84)/47)**2)+.12*math.exp(-((y-28)/20)**2)),f+4*math.exp(-((y-22)/28)**2),b,n*1.12) for y,w,f,b,n in profile]
    # Narrow the mass below the cheek a little and carry the chin forward.
    profile=[(y,w*(1-(.046,.028,.039,.027)[kind]*math.exp(-((y-45)/28)**2)),
              f+1.46*math.exp(-((y-29)/20)**2),b,n) for y,w,f,b,n in profile]
    def row(y):
        # Nonuniform cubic interpolation keeps the bridge of the nose, jaw and
        # cheeks smooth through the closely spaced profile landmarks.
        for i,(a,b) in enumerate(zip(profile,profile[1:])):
            if y<=b[0]:
                h=b[0]-a[0]
                t=max(0,(y-a[0])/h)
                prev=profile[max(0,i-1)];nxt=profile[min(len(profile)-1,i+2)]
                values=[]
                for k in range(1,5):
                    m0=(b[k]-prev[k])*h/(b[0]-prev[0])
                    m1=(nxt[k]-a[k])*h/(nxt[0]-a[0])
                    if (b[k]-a[k])*(a[k]-prev[k])<=0:m0=0
                    if (b[k]-a[k])*(nxt[k]-b[k])<=0:m1=0
                    values.append(a[k]+(b[k]-a[k])*t*t*(3-2*t)+t*(1-t)*((1-t)*m0-t*m1))
                return values
        return profile[-1][1:]
    def g(x,y):return math.exp(-x*x-y*y)
    def depth(x,y):
        w,f,b,n=row(y)
        r=abs(x)/w
        z=(f+b)/2+(f-b)/2*math.sqrt(max(0,1-r*r))
        z+=n*(1-.143*g(0,(y-97)/12))*g((x-.52*math.exp(-((y-102)/17)**2))/(15.64-1.42*math.tanh((y-103)/10)),0)
        z+=1.92*g((abs(x)-4)/2.7,(y-76)/6)-1.38*g(x/4,(y-77)/6)
        z+=1.52*g((abs(x)-11)/7,(y-95)/9)+nose_form(kind,x,y)
        z-=1.21*g((abs(x)-31)/6,(y-61)/5)
        z+=7.1*g((abs(x)-(16 if kind==2 else 14))/(9 if kind==2 else 7.7),(y-92)/8.4)
        z-=7.7*g((abs(x)-40)/24,(y-134)/13)
        z+=5.9*g((abs(x)-40)/29,(y-153)/11)
        z+=2.76*g((abs(x)-51)/31,(y-109)/21)
        z+=7.32*g(x/31,(y-64)/13.5)-2.28*g(x/21,(y-44)/7.6)
        if kind==0:
            z-=1.86*g((abs(x)-21-(91-y)*.53)/6.8,(y-76)/15)
            z-=1.16*g((abs(x)-45)/16,(y-124)/5.4)
        if kind==3:
            z-=2.9*g((abs(x)-22-(93-y)*.49)/5,(y-77)/19)
            z-=2.1*g((abs(x)-47)/17,(y-124)/4)
        return z+relief(kind,x,y)
    v=[];faces=[];n=208 if not scout else 160
    ys=sorted(set([a[0] for a in profile]+list(range(13,198,2))+list(range(83,105))+[85.5+i for i in range(6)]+list(range(123,148))+list(range(53,72))))
    for j,level in enumerate(ys):
        for i in range(n):
            t=2*pi*i/n
            y=attached_height(level,t)
            w,f,b,_=row(y)
            # Redistribute existing vertices smoothly across the nasal wings.
            # The profile seam, ears, eye sockets and expression curves stay fixed.
            if i<=n//2 and 61<=y<=123:
                t+=.355*sin(2*t)*math.exp(-((t-pi/2)/.65)**2-((y-92)/17.1)**4)
            x=w*cos(t)
            z=depth(x,y) if i<=n//2 else (b+f)/2+sin(t)*(f-b)/2
            v.append((x*.001,y*.001,z*.001))
            if j:
                k=(j-1)*n+i;l=(j-1)*n+(i+1)%n;faces.append((k,l,l+n,k+n))
    extend_neck(v,faces,n,kind)
    skull=item('Sculpt | cheekbones, eye sockets, nose, jaw',v,faces,skin,18,0,True)
    skin_tones(skull,skin,[complexion(kind,x*1000,y*1000,z*1000) if y>.068 else neck_tone(x*1000,y*1000,z*1000) for x,y,z in v])
    def pt(x,y,d=0):return (x*.001,y*.001,(depth(x,y)+d)*.001)
    def stripe(name,x0,x1,base,width,c,d,bulge=0,mat=18):
        vs=[];qs=[]
        for i in range(31):
            t=i/30;x=x0+(x1-x0)*t
            for j in range(7):
                q=j/3-1
                vs.append(pt(x,base(t)+q*width(t),d+bulge*(1-q*q)*sin(t*pi)))
                if i and j:
                    k=i*7+j;qs.append((k-8,k-7,k,k-1))
        stripe_obj=item(name,vs,qs if x1>x0 else [tuple(reversed(q)) for q in qs],c,mat,0,True)
        if name=='Brow':
            # Leave individual hair tips readable above a feathered base.
            tones=[]
            for i in range(31):
                for j in range(7):
                    t=i/30
                    density=sin(pi*t)**.55*(.24+.76*sin(j*pi/6)**.83)
                    mix=.64*(1-density)
                    tones.append(tuple(1+mix*((skin>>k&255)/(c>>k&255)-1) for k in (16,8,0)))
            skin_tones(stripe_obj,c,tones)
    for s in [-1,1]:
        pinna(kind,s,skin)
        # A convex eye patch and two wraparound lids share the same margins.
        # The colour field is projected from the current gaze at draw time.
        def eye(t):
            return 134.81+(1.22+.17*s)*t+.72*sin(t*pi)+.26*sin(2*t*pi)+.14*s
        def radius(t):
            return (4.21,4.04,4.35,3.82)[kind]*max(0,sin(t*pi))**.78*(1.104-.203*t)
        def dome(t,q):
            return .41+5.32*max(0,sin(t*pi))**.92*(1-.18*q*q)
        def strip_surface(name,edge,rows,col,mat):
            vs=[];qs=[]
            for i in range(33):
                t=i/32
                for j in range(rows+1):
                    y,d=edge(t,j/rows)
                    vs.append(pt(s*(22+36*t),y,d))
                    if i and j:
                        k=len(vs)-1
                        q=(k-rows-2,k-rows-1,k,k-1)
                        qs.append(q if s>0 else tuple(reversed(q)))
            return item(name,vs,qs,col,mat,0,True)
        def globe(t,u):
            q=2*u-1
            return eye(t)+radius(t)*q,dome(t,q)
        globe_obj=strip_surface('Iris',globe,10,0xc1b8a7,8)
        # Pigment for the Blender viewport. The EXE projects the iris in
        # head space so a blink occludes a round iris without flattening it.
        for name,tone in [('Iris pigment',(0x665437,0x704832,0x513526,0x4f6059)[kind]),('Pupil',0x141413)]:
            key=name+str(kind)
            if key not in mats:
                m=mats[key]=bpy.data.materials.new(key)
                m.diffuse_color=tuple(((tone>>shift&255)/255)**2.2 for shift in (16,8,0))+(1,)
            globe_obj.data.materials.append(mats[key])
        for face in globe_obj.data.polygons:
            p=face.center
            radial=(abs(p.x)*1000-39.32)**2+(p.z*1000-136.42)**2
            face.material_index=2 if radial<10 else 1 if radial<47 else 0
        for side in (-1,1):
            def curtain(t,u):
                amount=u if side>0 else 1-u
                a=max(0,sin(t*pi))**.66
                height=radius(t)-.22*a+(.54+(6.85 if side>0 else 5.65)*a)*amount
                y=eye(t)+side*height
                z=(dome(t,1)+.26+.37*a)*(1-amount)**1.69-.13*amount+.76*a*sin(pi*amount)
                return y,z
            strip_surface('Lid fan',curtain,5,tint(skin,.986 if side==1 else .974),18)
        def border(t,u):
            return eye(t)+radius(t)+(.10+1.06*(u-.5))*sin(pi*t)**.52,dome(t,1)+1.07+.29*sin(pi*u)
        strip_surface('Lashes',border,3,0x412e26,8)
        def wetline(t,u):
            return eye(t)-radius(t)+(.16+.57*(u-.5))*sin(pi*t)**.52,dome(t,1)+.98+.23*sin(pi*u)
        strip_surface('Lid',wetline,2,tint(lip,1.25),18)
        stripe('Lid fold',s*23,s*61,lambda t:eye(t)+radius(t)+4.57,lambda t:.39*sin(pi*t)**.61,tint(skin,.856),.77,.49)
        stripe('Lid',s*21.9,s*26.3,lambda t:134.75+.72*t,lambda t:.88*sin(pi*t),tint(lip,1.19),1.54,1.01)
        # Individual short lashes grow outwards with a flatter outer fan.
        vs=[];fs=[]
        for i in range(26):
            u=.22+i*.029
            y0=eye(u)+radius(u)
            x0=22+36*u
            z0=dome(u,1)+1.27
            at=len(vs)
            vs.extend((pt(s*(x0-.20),y0-.18,z0),pt(s*(x0+.19),y0,z0),pt(s*(x0+.42+1.69*u),y0+1.42+.49*sin(i*3),z0+1.04)))
            fs.append((at,at+2,at+1) if s>0 else (at,at+1,at+2))
        item('Lashes',vs,fs,0x402d23,8)
        def brow(t):return (148.7,148.8,149.5,148.4)[kind]+(4.08,4.15,3.72,4.17)[kind]*sin((t-.124*t*(1-t))*pi)+(1.69,.79,-1.35,2.18)[kind]*t+(.41*s if not scout else 0)+.367*sin(14*t)
        def browWidth(t):
            notch=.71*math.exp(-((t-.56)/.033)**2) if kind==0 and s<0 else 0
            return (.087+(3.29 if kind==3 else 2.91)*sin(pi*t)**.68*(1.17-.43*t))*(1-notch)
        stripe('Brow',15*s,69*s,brow,lambda t:browWidth(t)*.97,tint(hair,1.68),1.12,.66,8)
        stripe('Orbital crease',24*s,60*s,lambda t:126-1.7*sin(t*pi)+t*3,lambda t:.33*sin(t*pi),tint(skin,.911),.57)
        # Short tufts point up near the bridge and flatten towards the temple.
        # A separate stream keeps the exported head deterministic.
        fibres=random.Random(4157+kind*89+s)
        for layer in range(3):
            vs=[];fs=[]
            for j in range(142):
                a=fibres.uniform(.012,.976)
                if kind==0 and s<0 and .538<a<.579:continue
                x=14.82+54*a
                h=browWidth(a)
                y=brow(a)+h*fibres.uniform(-1.09,.64)+fibres.uniform(-.29,.24)
                span=fibres.uniform(.49,1.04)
                length=span*(.94+4.21*a)+fibres.uniform(-.49,.83)
                tip=y+span*(4.09-5.28*a)+fibres.uniform(-.68,1.06)
                z=1.98+.19*layer+fibres.uniform(-.12,.12)
                base=fibres.uniform(.078,.223)
                k=len(vs)
                vs.extend([pt(s*(x-base),y,z),pt(s*(x+base),y-.13,z),pt(s*(x+length),tip,z+.51)])
                fs.append((k,k+2,k+1) if s>0 else (k,k+1,k+2))
            item('Brow hair',vs,fs,tint(hair,(1.37,.98,1.65)[layer]),8)
        if kind==3:
            for j in range(3):
                stripe('Eye crease',s*58,s*(71-j*2),lambda t:134-j*2+(4-j*5)*t,lambda t:.61*sin(t*pi),0x94664c,1.05)
            stripe('Smile line',s*20,s*37,lambda t:89-33*t,lambda t:.72*sin(t*pi),0x99694f,1.4)
        stripe('Cheek shadow',s*24,s*66,lambda t:120+3*t*t,lambda t:.44*sin(t*pi),tint(skin,.92),.87)
    lips(kind,pt,skin,lip)
    if kind in (1,3):moustache(kind,pt)
    mantle(kind,pt,row,skin)
    sidecut(kind,row,depth,hair,skin)
    if kind==1:
        band('Beret welt',0,.2,0,.108,.026,.121,ink,8,30)
        loft('Rust beret',[(.205,.11,.126),(.22,.134,.139,.014,.001),(.246,.143,.134,.026,-.002),(.273,.116,.119,.015,-.005),(.298,.067,.084)],0x973e32,32,8,.024)
        band('Corded piping',0,.207,0,.115,.004,.13,0xbc6340,8,32)
        box('Brass insignia',-.041,.234,.129,.026,.032,.008,brass,.003,roll=.67)
        box('Enamel',-.041,.234,.133,.018,.024,.004,0x932d21,.002,roll=.67)
        piping('Ridge pin',[(-.05,.231,.136),(-.042,.24,.136),(-.034,.231,.136)],.002,brass)
    elif kind==2:
        # Stiffened canvas cap with a curved double seam, panel bands and a side receiver.
        cloth=0x495a60
        loft('Canvas cap',[(.181,.105,.12),(.203,.113,.126),(.248,.113,.125),(.273,.105,.109),(.293,.089,.094),(.306,.059,.067),(.312,.016,.019)],cloth,40,8,.02,.88)
        band('Hat binding',0,.188,0,.109,.012,.124,ink,8,40)
        v=[];f=[]
        for j in range(3):
            for i in range(33):
                u=(i-16)/16
                x=u*.107
                z=.037+.052*(1-u*u)+j*.054*math.sqrt(1-.95*u*u)
                y=.201-.016*u*u-.005*j
                v.append((x,y,z))
                if i and j:
                    k=j*33+i;f.append((k-34,k-33,k,k-1))
        # Bound upper and lower panels with a contrasting leading edge.
        item('Cap bill',v,f,cloth,8,0,True)
        item('Dark lining',[(x,y-.006,z) for x,y,z in v],[tuple(reversed(q)) for q in f],ink,8,0,True)
        for row in (0,32):piping('Side seam',v[row::33],.004,ink)
        piping('Bill edge',[(x,y-.003,z) for x,y,z in v[-33:]],.004,0xb97c4d)
        for i in range(0,32,2):
            a,b=v[66+i:68+i]
            cord('Canvas stitch',(a[0],a[1]+.001,a[2]-.007),(b[0],b[1]+.001,b[2]-.007),.0008,brass,8,4)
        for s in (-1,1):
            piping('Raised panel seam',[(s*.075,.195,.104),(s*.075,.249,.105),(s*.063,.278,.092),(s*.044,.301,.077),(0,.313,0)],.002,0x7b8584)
            ball('Earpiece',s*.111,.124,.002,.022,.045,.037,ink)
            box('Receiver',s*.127,.124,.002,.02,.066,.056,cloth,.007)
            cord('Wire', (s*.117,.117,-.01),(s*.105,.043,-.056),.005,boot)
        box('Signal patch',0,.237,.126,.072,.045,.008,ink,.004)
        for j in range(3):box('Copper signal',-.016+.015*j,.231+j*.004,.132,.008,.012+j*.008,.003,0xe69850,.001,roll=-.29)
        ball('Top button',0,.312,0,.011,.005,.011,ink)
    elif kind==3:
        swept_crown(True)
        band('Goggle strap',0,.203,0,.11,.036,.124,ink,8,40)
        band('Strap binding',0,.21,0,.111,.005,.125,0x9f683f,8,40)
        for s in (-1,1):
            box('Hinge',s*.106,.204,.048,.024,.044,.039,boot,.006)
            ball('Lens surround',s*.051,.212,.11,.062,.041,.033,ink,8,20)
            ball('Bronze rim',s*.051,.212,.116,.058,.037,.03,0xb27c49,8,20)
            ball('Smoke lens',s*.051,.212,.12,.054,.033,.029,0x2d454e,8,20)
            piping('Lens reflection',[(s*.02,.224,.142),(s*.043,.235,.143),(s*.079,.228,.141)],.0017,0x95afb6)
        box('Nose bridge',0,.206,.141,.026,.015,.013,dark,.004)
def courier_helmet():
        part('20 Courier | removable helmet',(.56,1.94,.028))
        loft('Head liner',[(.183,.108,.117),(.222,.124,.128),(.268,.099,.113)],ink,32)
        loft('Field helmet',[(.195,.125,.147),(.215,.134,.155),(.261,.127,.15),(.302,.102,.122),(.321,.069,.086),(.328,.042,.062)],shell,32,8,0,.88)
        band('Visor track',0,.201,.001,.135,.015,.157,dark,8,36)
        for s in [-1,1]:
            # Cup and mounting plates follow the liner.
            ball('Headphones',s*.112,.13,-.01,.035,.071,.061,ink)
            box('Earcup',s*.136,.132,-.009,.044,.111,.082,olive,.014)
            box('Patch',s*.16,.133,-.009,.005,.056,.043,boot,.003)
            cord('Brace',(s*.141,.147,.019),(s*.136,.226,.044),.008,edge)
            box('Band',s*.129,.229,.008,.024,.029,.129,olive,.006)
            for j in range(4):box('Slot',s*.141,.229,-.038+j*.031,.004,.014,.014,ink,.001)
        # One continuous woven sling. The front ends fold into a padded chin
        # cup, and the rear branches support it below the ear protectors.
        route=[(0,-3,91),(22,-2,91),(39,5,91),(56,18,89),(72,35,85),
               (83,51,78),(92,74,69),(101,95,55),(109,118,41),(113,130,26)]
        def band_path(points,spacing,name,col,rear=False):
            path=[Vector(t)*.001 for t in points]
            vertices=[];quads=[];stitch=[[],[]]
            for j in range((len(path)-1)*4+1):
                i=min(j//4,len(path)-2)
                t=j*.25-i
                a,b,c,d=path[max(0,i-1)],path[i],path[i+1],path[min(i+2,len(path)-1)]
                centre=b+((c-a)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t**3)*.5
                tangent=((c-a)+(2*a-5*b+4*c-d)*2*t+(-a+3*b-3*c+d)*3*t*t).normalized()
                normal=Vector((centre.x,-.019 if rear else min(0,centre.y-.088),.002 if rear else centre.z*.28))
                lateral=tangent.cross(normal).normalized()
                normal=lateral.cross(tangent).normalized()
                for k,(u,v1) in enumerate([(-1,-.6),(-.91,-1),(.91,-1),(1,-.6),(1,.6),(.91,1),(-.91,1),(-1,.6)]):
                    vertices.append(centre+lateral*(spacing*u)+normal*(.0031*v1))
                    if j:
                        l=(j-1)*8+k;r=(j-1)*8+(k+1)%8
                        quads.append((l,r,r+8,l+8))
                for side in range(2):
                    stitch[side].append(centre+lateral*(spacing*.72*(side*2-1))+normal*.00324)
            item(name,vertices,quads,col,8,0,True)
            for line in stitch:
                for a,b in zip(line,line[1:]):
                    cord('Woven seam',a,a+(b-a)*.56,.00058,0x8b8870,8,4)
        band_path([(-x,y,z) for x,y,z in route[:0:-1]]+route,.0113,'Helmet | sling',0x353d3c)
        # Soft rolled rim around the underside and the front of the chin.
        def pad(t,k):
            y,z,w=[(-.004,.069,.032),(-.009,.082,.049),(-.007,.102,.051),
                   (.003,.119,.048),(.016,.126,.044),(.022,.128,.037)][k]
            return (t*w,y+t*t*(.014-.0016*k),z-t*t*(.004+.0016*k))
        vv=[];ff=[]
        for k in range(6):
            for i in range(21):
                vv.append(pad(i*.1-1,k))
                n=len(vv)-1
                if i and k:ff.append((n-22,n-1,n,n-21))
        item('Helmet | chin cradle',vv,ff,0x3b4441,8,0,True)
        for k in (0,5):
            piping('Bound chin pad',[pad(i*.1-1,k) for i in range(21)],.0025,boot)
        for s in (-1,1):
            piping('Pad welting',[pad(s,k) for k in range(6)],.0023,boot)
            band_path([(s*x,y,z) for x,y,z in [(70,33,86),(82,35,61),(95,49,23),(102,66,-16),(108,107,-39)]],.009,'Rear retention',dark,True)
            # Buckle body with a raised release tongue and two retaining bars.
            box('Ladder lock',s*.085,.047,.078,.016,.029,.037,0x252d30,.003)
            for y in (.036,.058):
                box('Buckle bar',s*.094,y,.078,.005,.005,.035,edge,.001)
            box('Thumb release',s*.094,.047,.079,.005,.013,.022,0x777961,.001)
            for j in range(3):
                box('Grip',s*.097,.043+j*.004,.079,.002,.0014,.017,ink)
            cord('Snap stud',(s*.107,.111,.044),(s*.117,.111,.044),.009,dark,2,12)
            cord('Snap pin',(s*.116,.111,.044),(s*.119,.111,.044),.005,brass,2,12)
            for i in range(4):
                a=pad(s*(.113+i*.186),5)
                cord('Cover stitch',(a[0],a[1]-.004,a[2]+.001),(a[0]+s*.004,a[1]-.004,a[2]+.001),.00063,sand,8,4)
        box('Centre tab',0,.009,.124,.026,.011,.004,ink,.001)
        for i in range(4):box('Pad rib',-.008+i*.0053,.009,.126,.002,.008,.002,edge)

        # Contoured top panels, inset seams and a stamped emblem on the crown.
        radii=[(.195,.125,.147),(.215,.134,.155),(.261,.127,.15),(.302,.102,.122),(.321,.069,.086),(.328,.042,.062)]
        def shell_pt(a,y,h=0):
            for lo,hi in zip(radii,radii[1:]):
                if y<=hi[0]+.00001:
                    t=(y-lo[0])/(hi[0]-lo[0])
                    def radius(k):return lo[k]*(1-t)+hi[k]*t+h
                    def fit(z):return math.copysign(abs(z)**.88,z)
                    return (radius(1)*fit(sin(a)),y,radius(2)*fit(cos(a)))
        for s in (-1,1):
            def panel(name,lo,hi,bottom,top,offset,color):
                v=[];f=[]
                ys=sorted(set([bottom,top]+[r[0] for r in radii if bottom<r[0]<top]))
                for j,y in enumerate(ys):
                    q=(y-bottom)/(top-bottom)
                    for i in range(13):
                        a=lo+(.098*q if hi<2.1 else 0)+(hi-lo)*i/12
                        v.append(shell_pt(a*s,y,offset))
                        if i and j:
                            k=j*13+i
                            face=(k-14,k-13,k,k-1)
                            f.append(face if s<0 else tuple(reversed(face)))
                item(name,v,f,color,8,0,True)
            panel('Helmet | upper side',.49,1.96,.248,.325,.0017,0x454f50)
            panel('Helmet | trim',.47,.506,.212,.325,.0023,0x7b7d67)
            panel('Helmet | rolled edge',.005,pi,.209,.219,.0028,edge)
            panel('Helmet | ridge patch',.60,1.27,.257,.303,.004,0x252c30)
            panel('Helmet | rear elastic',1.96,pi,.256,.274,.0028,0x252e30)
            for j in range(3):
                a=s*(.861+j*.112)
                cord('Badge slash',shell_pt(a,.265,.005),shell_pt(a+s*.09,.29-.004*j,.006),.0026,0xf4bf75 if j==0 else 0xb4c5b6)
            for j in range(3):
                for k in range(3):
                    a=s*(1.62+j*.11)
                    p=shell_pt(a,.264+.012*k,.004)
                    ball('Vent',*p,.0035,.0032,.0055,ink,8,7)
            for a in (.385,1.39,1.9,2.55):
                p=shell_pt(a*s,.226,.0023)
                ball('Stud',*p,.0046,.0046,.0046,0x98927e,n=8)
            for j in range(4):
                a=(.24+j*.065)*s
                p=shell_pt(a,.22,.002)
                ball('Temple tack',*p,.0034,.0034,.0034,ink,n=8)
            for j in range(3):
                box('Headset grille',s*.164,.118+j*.014,-.011,.007,.005,.033,edge,.001)
            box('Latch',s*.161,.166,-.008,.007,.011,.036,boot,.002)
            box('Comms accent',s*.166,.166,-.008,.006,.004,.022,jade,.001,4)
            for dz in (-.026,.026):
                cord('Side pin',(s*.157,.097,-.008+dz),(s*.162,.097,-.008+dz),.0042,brass,8,9)
            piping('Panel cord',[(s*.145,.156,-.037),(s*.146,.184,-.064),
                (s*.121,.215,-.092),(s*.086,.225,-.126),(s*.051,.231,-.155)],.0039,0x23262a)
            box('Rear latch',s*.048,.227,-.152,.021,.046,.018,olive,.003)
            for y in (.215,.238):box('Rear latch groove',s*.048,y,-.162,.013,.003,.004,ink)
            for j in range(7):
                a=(.21+j*.122)*s
                p=shell_pt(a,.201,.002)
                ball('Rim stud',*p,.0038,.0038,.0038,dark,n=7)
        box('Rear unit',0,.233,-.156,.083,.056,.023,dark,.007)
        box('Rear inset',0,.233,-.168,.064,.038,.009,ink,.004)
        for j in range(3):
            box('Status',-.018+j*.018,.235,-.174,.012,.007,.004,jade if j==0 else brass,.001,4 if j==0 else 8)
        box('Lamp frame',0,.24,.161,.087,.048,.02,0x575e58,.006)
        box('Lamp gasket',0,.24,.171,.074,.033,.009,ink,.003)
        for j in (-1,0,1):
            cord('Lamp bezel',(j*.02,.24,.173),(j*.02,.24,.179),.0088,0x8b917e,2,14)
            cord('Lamp glass',(j*.02,.24,.179),(j*.02,.24,.181),.0065,0x9fbdce if j else 0xefd4a0,4,14)
        for s in (-1,1):
            box('Brow clamp',s*.046,.239,.146,.014,.044,.018,olive,.003)
            for j in (-1,1):
                cord('Pin',(s*.046,.239+j*.014,.153),(s*.046,.239+j*.014,.158),.0033,brass,8,8)
        piping('Comms',[(-.141,.126,.001),(-.116,.079,.081),(-.061,.066,.131)],.004,ink)
        ball('Microphone',-.057,.066,.132,.016,.009,.011,boot)
        for i in range(5):
            x=-.065+i*.004
            box('Mic grille',x,.066,.143-abs(i-2)*.0009,.0017,.009,.002,0x64675a,.0004)
for kind in range(4):sculpt(kind)
courier_helmet()
part('21 Courier | swept hair',(.98,1.94,.028))
swept_crown(False)
