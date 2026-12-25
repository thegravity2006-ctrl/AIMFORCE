"""Original swept cuts, nape transitions and temple hair. Loaded by operator.py.
Mesh ribbons carry longitudinal and cross-strand coordinates for the desktop shader.
All coordinates here are in the same head-local space as sculpt()."""
groom_uv={}
def grid_patch(label,point,rows,cols,color,material=201):
    points=[];faces=[];uv=[]
    for j in range(rows+1):
        t=j/rows
        for k in range(cols+1):
            s=k/cols
            points.append(point(t,2*s-1))
            uv.append((s,t))
            if j and k:
                q=len(points)-1
                faces.append((q-cols-2,q-cols-1,q,q-1))
    # Blender stores (X,Z,Y) for the game's (X,Y,Z), which changes handedness.
    a,b,c,d=faces[(rows//2)*cols+cols//2]
    p=Vector(points[a])
    n=(Vector(points[b])-p).cross(Vector(points[d])-p)
    if n.dot(p-Vector((0,.159,-.004)))>0:
        faces=[tuple(reversed(f)) for f in faces]
    ob=item(label,points,faces,color,material,0,True)
    groom_uv[ob.name]=uv
    return ob

def tint(rgb,scale):
    return sum(max(0,min(255,round((rgb>>bit&255)*scale)))<<bit for bit in (16,8,0))

def growth_edge(kind,a):
    # Local direction is measured from the centre of the forehead. A gentle
    # recess at the temples blends into a short, rounded sideburn.
    side=1 if a>=0 else -1
    a=min(pi,abs(a))
    levels=[(0,191),(.25,193),(.54,199),(.74,191),(.895,176),(.966,170),
            (1.035,162),(1.126,135),(1.207,126),(1.281,136),(1.415,154),
            (1.71,156),(1.834,134),(1.95,91),(2.16,78),(2.63,67),(pi,61)]
    for (lo,y),(hi,z) in zip(levels,levels[1:]):
        if a<=hi:
            b=(a-lo)/(hi-lo)
            edge=y+(z-y)*b*b*(3-2*b)
            return edge+1.17*sin(13*a+kind)+.67*sin(31*a)+side*1.53*sin(a*4.62)
    return 61

def sidecut(kind,row,depth,hair,skin):
    rnd=random.Random(24073+kind)
    def edge(a):return growth_edge(kind,a*sign)

    def scalp(a,y,h):
        w,f,b,_=row(y)
        x=w*sin(a)
        z=depth(x,y) if cos(a)>0 else (b+f)/2+cos(a)*(f-b)/2
        return ((x+h*sin(a))*.001,y*.001,(z+h*cos(a))*.001)
    for sign in (-1,1):
        def base(t,s):
            a=(s+1)*pi*.5
            height=218+13.8*math.sin(a*.74)
            y=edge(a)+(height-edge(a))*t
            return scalp(a*sign,y,.42+2.46*sin(pi*t*.78))
        undercoat=grid_patch('Taper | hairline',base,15,86,skin,216)
        # Blend from the shaved temple up into the darker locks based on
        # physical distance to the actual edge, on both sides and the nape.
        tones=[]
        tintRatio=[(hair>>bit&255)/(skin>>bit&255) for bit in (16,8,0)]
        for u,v in groom_uv[undercoat.name]:
            a=u*pi
            height=218+13.8*math.sin(a*.74)
            d=(height-edge(a))*v
            extent=6.04+21.7*math.exp(-((a-1.31)/.47)**2)+23.4*math.exp(-((a-2.79)/.78)**2)
            feather=min(1,max(0,d/extent))
            weight=.137+.863*feather**.728
            tones.append(tuple((1-weight)*.954+weight*r*.943 for r in tintRatio))
        skin_tones(undercoat,skin,tones)
        for j in range(47):
            a0=.706+j*.052+rnd.uniform(-.013,.013)
            width=rnd.uniform(.033,.066)
            length=rnd.uniform(21,42)
            spread=rnd.uniform(.1,.24)
            stop=rnd.uniform(3,8)+9.17*math.exp(-((a0-1.32)/.58)**2)+10.27*math.exp(-((a0-2.59)/.66)**2)
            color=tint(hair,rnd.uniform(.76,1.32))
            if kind==3 and j%3==0:color=rnd.choice((0x948477,0x827568,0x786b60))
            def crop(t,s):
                arc=sin(t*pi)**.72
                a=min(pi,a0-.46*spread*(1-t)+s*width*(.08+.91*arc))
                y=min(224,edge(a0)+stop+length*(1-t))
                y=max(y,edge(a)+stop*.84)
                h=.27+1.54*(1-t)+1.93*arc*(1-s*s)
                return scalp(a*sign,y,h)
            grid_patch('Taper | layered strands',crop,6,3,color)
        # Overlap the two growth directions above the ear. The roots disappear
        # below the cap and the tapered ends follow the jaw and nape.
        for j in range(54):
            origin=1.026+j*.0393
            offset=rnd.uniform(-.053,.012)
            width=rnd.uniform(.023,.054)
            low=max(edge(origin)+12,115+33*sin(origin*1.43))+rnd.uniform(-4,13)
            high=rnd.uniform(186,205)
            if kind==0 or kind==3:high+=rnd.uniform(9,29)
            lift=rnd.uniform(3.7,6.8)
            color=tint(hair,rnd.uniform(.79,1.19))
            if kind==3 and j%4==0:color=tint(hair,1.33)
            def blend(t,s):
                spread=max(0,sin(t*pi))**.66
                a=origin+offset*t+.132*sin(t*1.76)+s*width*(.06+.94*spread)
                if a>pi:a=pi-(a-pi)
                y=max(high*(1-t)+low*t,edge(a)+10)
                h=.91+lift*spread*(1-.71*s*s)-.57*t
                return scalp(a*sign,y,h)
            grid_patch('Taper | comb transition',blend,8,3,color)
        for j in range(32):
            a0=1.94+.0365*j
            low=edge(a0)+rnd.uniform(11,26)
            high=rnd.uniform(149,196)
            shift=rnd.uniform(-.11,.093)
            width=rnd.uniform(.025,.047)
            def neck(t,s):
                k=sin(t*pi)**.51
                a=a0+shift*(1-t)+.071*sin(2.26*t)+width*s*(.06+.94*k)
                y=max(high-t*(high-low),edge(a)+14.7)
                return scalp(a*sign,y,1.1+4.18*k*(1-.67*s*s)-.79*t)
            grid_patch('Taper | nape',neck,8,3,tint(hair,rnd.uniform(.81,1.19)))
        # Slanted locks bridge the short cut and swept crown. Independent
        # seeds keep the nape and low taper stable when this layer changes.
        if kind in (0,3):
            comb=random.Random(7112+kind+21*sign)
            for j in range(56):
                a0=.915+j*.0394+comb.uniform(-.016,.016)
                y0=max(edge(a0)+7,comb.uniform(139,177))
                y1=comb.uniform(219,247)
                sweep=comb.uniform(.063,.203)
                w=comb.uniform(.019,.047)
                h=comb.uniform(4.81,7.58)
                def strand(t,s):
                    arch=sin(pi*t)**.8
                    a=a0-sweep*t-.021*arch+s*w*(.027+.97*arch)
                    if a>pi:a=pi-(a-pi)
                    y=y0+t*(y1-y0)+s*2.07*arch
                    return scalp(a*sign,y,.36+h*arch*(1-.74*s*s)-1.83*t*t)
                grid_patch('Taper | crown overlap',strand,9,2,tint(hair,comb.uniform(.81,1.16)))
        # Fine short transition hairs. Keep the coarser groom's random stream unchanged.
        fringe=random.Random(481+kind*5+sign)
        for j in range(161):
            start=.008+j*.00864+fringe.uniform(-.006,.006)
            low=edge(start)-fringe.uniform(.6,4.3)
            length=fringe.uniform(5.1,11.5)
            width=fringe.uniform(.00083,.00246)
            drift=fringe.uniform(.007,.037)*(1 if sign>0 else -.57)
            def fine(t,s):
                a=start+drift*t+.004*sin(2.63*t)+s*width*(.21+.79*sin(t*pi)**.47)
                return scalp(a*sign,low+length*t,.22+1.04*sin(t*pi)+.29*t)
            grid_patch('Taper | transition',fine,4,1,tint(hair,fringe.uniform(1.11,1.97)))
        for j in range(87):
            angle=.908+j*.00589+fringe.uniform(-.013,.013)
            y0=edge(angle)+fringe.uniform(-4,7)
            rise=fringe.uniform(8.3,27.7)
            width=fringe.uniform(.0017,.0062)
            drift=fringe.uniform(.011,.085)
            def wisp(t,s):
                a=angle+drift*(1-t)+.012*sin(pi*t)+s*width*(1-.957*t)
                return scalp(a*sign,y0+rise*(1-t),.61+2.32*(1-t)+1.67*sin(pi*t)*(1-s*s))
            grid_patch('Taper | sideburn',wisp,5,1,tint(hair,fringe.uniform(.94,1.54)))
    # Soft rear transition. Its top overlaps the roots of both crown styles.
    loft('Short undercut',[(.163,.094,.091,0,-.005),(.19,.097,.099,0,-.002),
          (.22,.094,.104),(.259,.081,.09),(.278,.051,.064),(.283,.022,.023)],tint(hair,.83),40,201)

def swept_crown(silver):
    rnd=random.Random(125 if silver else 649)
    palette=(0x645c52,0x776d63,0x938578,0x8a796b,0x695e54) if silver else (0x28231e,0x362c24,0x4b392d,0x393029,0x2d2821)
    # Comb a continuous crown first. The same skew is applied to the roots and
    # tips of every lock so there is one consistent part and no bare parting.
    def surface(u,t,h):
        u=max(-1.558,min(1.558,u))
        a=t*3.29-.014
        w=cos(u)
        forward=math.exp(-((a-.67)/.88)**2)
        lower=max(0,cos(a))**2
        line=.031+.047*sin(5.72*u-.79)+.029*sin(8.73*u)+.071*u
        a+=line*lower
        if not silver:
            a+=.089*lower+.115*lower*math.exp(-((abs(u)-.57)/.23)**2)
        sweep=(.094 if silver else .199)*sin(a*1.6)*w
        arc=u-sweep
        volume=math.exp(-((u+.03)/.96)**2)*forward
        part=math.exp(-((u-.617)/.055)**2)*forward
        wave=.0014*sin(14*u+.8*sin(4*a)+.83)*w
        shape=h+wave+.008*volume-.0024*part
        # Turn the outer lip into the undercut instead of a hard shelf over the ears.
        fold=max(0,1-min(1,(sin(a)*cos(arc)+.031)/.33))
        fold=fold*fold*(3-2*fold)
        x=(.105+shape-.010*fold)*sin(arc)
        y=.185+((.126 if silver else .11)+shape)*sin(a)*cos(arc)+(.002 if silver else -.0008)*volume
        # The back of the crown follows the occipital curve. A gradual change
        # in depth prevents a ledge above the shorter hair at the nape.
        back=min(1,max(0,(a-1.56)/1.19))
        back=back*back*(3-2*back)
        z=-.006+(.127+shape-.008*fold-(.0157+.0038*fold)*back)*cos(a)*cos(arc)
        if not silver:
            y-=.0031*math.exp(-((u-.614)/.091)**2)*forward
            x+=.002*sin(11*u+cos(a*4))*forward
            z-=.005*forward*lower
        return x,y,z
    grid_patch('Crown | continuous underlayer',lambda t,s:surface(s*1.555,t,-.0004),33,64,palette[0])
    # Overlapping elliptical sections sink back into the underlayer on both sides.
    # Height, width and bend vary independently along the comb direction.
    for j in range(58):
        centre=(j-28.5)*.053
        spread=rnd.uniform(.041,.081)
        seed=rnd.uniform(-pi,pi)
        lift=rnd.uniform(.0033,.0077)
        bend=rnd.uniform(-.031,.031)
        def comb(t,s):
            swing=sin(t*pi)**.46
            u=centre+.027*sin(t*6+seed)*swing+bend*sin(3*t)
            u+=s*spread*(.14+.86*sin(t*pi)**.27)
            h=-.002+(lift+.0017)*(.42+.58*swing)*(1-s*s)+.0005*sin(t*11+seed)
            return surface(u,t,h)
        grid_patch('Crown | combed wave',comb,24,4,rnd.choice(palette))
    # Long tapered streaks interrupt the regularity of the broad locks.
    for j in range(83):
        centre=rnd.uniform(-1.45,1.45)
        start=rnd.uniform(.018,.67)
        end=min(1,start+rnd.uniform(.21,.55))
        bend=rnd.uniform(-.09,.09)
        width=rnd.uniform(.012,.032)
        lift=rnd.uniform(.0048,.009)
        def streak(t,s):
            factor=sin(pi*t)**.73
            u=centre+bend*t+.025*sin(t*5+centre)+width*s*(.05+.95*factor)
            h=-.0016+lift*factor*(1-.46*s*s)
            return surface(u,start+t*(end-start),h)
        grid_patch('Crown | highlight lock',streak,12,3,tint(rnd.choice(palette),1.12))
    # Asymmetrical wisps swept away from the near temple.
    for j in range(52 if not silver else 17):
        u0=-1.13+j*(2.21/(51 if not silver else 16))
        width=rnd.uniform(.008,.018)
        sweep=rnd.uniform(.05,.18)
        if u0>.61:sweep=-.066
        length=rnd.uniform(.115,.208)
        edge=rnd.uniform(-.012,.013)
        if not silver:edge-=.008*math.exp(-((u0-.244)/.306)**2)
        else:edge+=.07
        h0=rnd.uniform(.0044,.008)
        def strand(t,s):
            arc=sin(pi*t)**.67
            u=u0+(t-.37)*sweep+.019*sin(t*4.17)+s*width*(.037+arc)
            h=-.002+h0*arc*(1-.58*s*s)-.0025*t**6
            return surface(u,edge+(1-t)*length,h)
        grid_patch('Crown | hairline wisp',strand,9,3,tint(rnd.choice(palette),.97),202)
    for j in range(109):
        anchor=-1.05+2.12*j/108+rnd.uniform(-.009,.009)
        direction=1 if anchor<.56 else -.75
        start=rnd.uniform(.04,.13)
        finish=rnd.uniform(-.027,-.004)+.005*cos(8*anchor)
        def trace(t,s):
            arc=sin(t*pi)**.57
            u=anchor+t*(.14+.038*sin(anchor*32))*direction+.008*sin(t*pi)*cos(81*anchor)+s*.0031*(.017+arc)
            return surface(u,start*(1-t)+finish*t,.004*arc-.0036*t**5)
        grid_patch('Crown | single strand',trace,8,1,tint(rnd.choice(palette),1.17),202)
    for side in (-1,1):
        # Connect the short temple fade to the longer wave above it.
        for j in range(27):
            theta=.01+j*.037
            height=rnd.uniform(.005,.008)
            def transition(t,s):
                u=side*(1.46-.492*t+s*.054*(.02+sin(pi*t)**.55))
                a=theta+.047*sin(2.2*t)+.024*s*sin(pi*t)
                return surface(u,a,-.0019+height*sin(pi*t)**.73*(1-.67*s*s))
            grid_patch('Crown | side transition',transition,7,3,tint(rnd.choice(palette),.92))
    for j in range(22):
        u0=rnd.uniform(-1.35,1.27)
        a0=rnd.uniform(.046,.51)
        length=rnd.uniform(.22,.37)
        lift=rnd.uniform(.008,.013)
        def flyaway(t,s):
            u=u0-.048*t+.005*s*(1-.89*t)
            return surface(u,a0+t*length,-.001+lift*sin(t*pi)**.76-.002*t)
        grid_patch('Crown | loose tip',flyaway,14,2,tint(rnd.choice(palette),1.18),202)
