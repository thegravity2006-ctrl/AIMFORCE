"""Editable sci-fi cladding and colour codes. Local Blender Y points along the device."""
def wafer(label,x,thick,outline,color,edge=0,material=2):
    # Extrude a silhouette in the YZ plane. Keep both reflected sides facing out.
    k=len(outline)
    if sum(outline[i-1][0]*y-z*outline[i-1][1] for i,(z,y) in enumerate(outline))<0:
        outline=outline[::-1]
    vs=[(x+s*thick/2,z,y) for s in (-1,1) for z,y in outline]
    faces=[tuple(reversed(range(k))),tuple(range(k,2*k))]
    for i in range(k):
        j=(i+1)%k
        faces.append((i,j,j+k,i+k))
    me=bpy.data.meshes.new(label)
    me.from_pydata(vs,[],faces)
    me.update()
    ob=bpy.data.objects.new(label,me)
    bpy.context.collection.objects.link(ob)
    bpy.context.view_layer.objects.active=ob
    finish(label,color,material,edge)

def jacket(kind,w,shell,glow,trim):
    pearl=(0xf3f6ee,0x419da3,0xf5cf8f,0xe76b38,0xb79bdb)[kind]
    ink=(0x224543,0x132d36,0x393b4b,0x431e1e,0x353351)[kind]
    alloy=(0x81a29b,0xc6a271,0x9e824a,0x93786a,0x888eaf)[kind]
    def chip(x,y,z,r,c,sides=6,material=2):
        cyl('Facet',x,y,z,r,.0028,c,'x',sides,material)
    # Six gauge segments, flanked by light pipes, travel with the display.
    box('Recess',0,.088,.309,.098,.022,.014,ink,.004)
    box('Glass',0,.088,.3,.079,.016,.005,0x061722,.002)
    for i in range(6):
        box('Segment',-.03+i*.012,.088,.296,.008,.007+.001*i,.003,glow,.0007,27+i)
    if kind in (0,2,4):
        n=8 if kind==2 else 32
        ring('Bezel',0,.149,.316,.059,.006,ink,n=n)
        ring('Bezel line',0,.149,.314,.064,.0019,alloy,n=n)
    for side in (-1,1):
        def skin(label,x,d,p,c,b=.0015,m=2):
            wafer(label,side*x,d,p,c,b,m)
        def badge(x,y,z,r,c):
            chip(side*(x-.0007),y,z,r,rubber,16)
            chip(side*(x+.0021),y,z,r*.74,c,8)
            chip(side*(x+.0042),y,z,r*.43,ink,6)
            chip(side*(x+.0063),y,z,r*.24,glow,6,4)
        # Asymmetric split in the side panels and a recessed number strip.
        outer=w/2+.02
        skin('Sweep',outer-.01,.019,[(.198,-.024),(.222,.039),(.275,.052),(.375,.052),(.411,.02),(.381,-.044),(.237,-.052)],shell,.004)
        skin('Floating inlay',outer,.007,[(.213,-.019),(.23,.024),(.37,.028),(.393,.012),(.369,-.034),(.24,-.04)],ink)
        skin('Signal',outer+.005,.004,[(.257,.012),(.274,.018),(.37,.02),(.358,.011)],glow,.0007,4)
        badge(outer+.005,-.006,.243,.024,alloy)
        for j in range(kind+1):
            box('Series',side*(outer+.005),-.012,.28+j*.016,.003,.02,.008,pearl,.0005,2,.37)
        skin('Brace',outer-.018,.018,[(.205,-.07),(.223,-.102),(.298,-.126),(.321,-.108),(.347,-.054),(.38,-.041),(.393,-.004),(.37,-.018),(.312,-.051),(.294,-.092)],ink,.004)
        skin('Brace inlay',outer-.007,.004,[(.236,-.099),(.293,-.115),(.304,-.108),(.261,-.098)],alloy)
        # A low strip anchors the rear display to the body.
        box('Base saddle',side*.046,.074,.355,.039,.026,.107,shell,.007)
        if kind==2:
            box('Crown band',side*.022,.203,.376,.018,.012,.106,ink,.003)
            box('Crown trim',side*.022,.21,.377,.008,.004,.09,alloy,.001)
            box('Bridge',side*.025,.095,.392,.027,.016,.084,ink,.003)
            for j in range(3):
                box('Clamp',side*.022,.213,.36+j*.026,.018,.005,.008,glow,.001,4)
        if kind in (1,3):
            box('Vertical support',side*.063,.145,.322,.024,.12,.034,ink,.004)
            for j in (0,1):
                cyl('Stud',side*.064,.092+j*.108,.304,.005,.005,alloy,n=8)
        if kind==0:
            for j in range(6):
                z=.716+j*.016
                box('Feather code',side*.065,-.007,z,.003,.013,.005,ink,.001,2,.42)
        # Distinctive dash patterns and luminous studs on the upper edges.
        for j in range(4):
            z=.29+j*.021
            box('Dash',side*(outer-.011),.052,z,.012,.004,.008,ink,.0008)
            box('Inlay',side*(outer-.011),.054,z,.008,.002,.004,alloy if j!=2 else glow,mat=2 if j!=2 else 4)
        # Coloured plinth and supports. Both variants have continuous rear trim.
        shape=[(.238,.059),(.267,.081),(.303,.081),(.327,.118),(.386,.112),(.428,.058)]
        skin('Shoulder',.048,.022,shape,ink,.003)
        skin('Shoulder enamel',.059,.008,[(.261,.066),(.318,.074),(.34,.102),(.379,.092),(.401,.066)],shell)
        box('Beacon housing',side*.041,.084,.269,.019,.013,.06,slate,.003)
        for j in range(3):
            box('Gauge pipe',side*.041,.092,.25+j*.017,.012,.004,.012,glow,.001,27+j*2+(1 if side>0 else 0))
        if kind in (0,2,4):
            # A softly faceted bezel with contrasting enamel inserts.
            # Inset blocks overlap the rounded rim.
            for j in range(4):
                a=pi*(.105+j*.128)
                radius=.055 if kind==2 else .059
                x,y=radius*sin(a),.149+radius*cos(a)
                ob=box('Enamel',side*x,y,.3105,.009 if j!=2 else .015,.005,.005,pearl if j!=2 else glow,.0007,2 if j!=2 else 4)
                ob.rotation_euler.y=side*a
            box('Crown',side*.018,.207,.34,.029,.014,.043,shell,.004)
            box('Crown light',side*.018,.208,.317,.013,.003,.005,glow,mat=4)
            for j in range(12):
                a=j*pi/6
                ob=box('Dial face',side*.076,.149+.015*cos(a),.346+.015*sin(a),.004,.003,.004,alloy)
                ob.rotation_euler.x=-a
        else:
            skin('Cheek',.069,.018,[(.307,.099),(.307,.181),(.328,.207),(.366,.203),(.387,.154),(.383,.092)],shell,.004)
            box('Inlay',side*.064,.149,.308,.019,.094,.01,ink,.003)
            box('Marker',side*.063,.155,.302,.009,.047,.004,glow,.001,4)
            box('Crest',side*.063,.186,.302,.011,.005,.004,pearl,.001)
            for j in range(3):
                box('Label',side*.063,.113+j*.006,.302,.01,.002,.004,alloy)
            badge(.08,.159,.344,.019,alloy)
            if kind==3:
                box('Top casing',side*.036,.209,.33,.057,.021,.06,ink,.004)
                box('Top lights',side*.036,.209,.299,.039,.006,.004,glow,.001,4)
        if kind==0:
            # Aster: two swept ivory blades, with an inverted fork on the lower edge.
            skin('Delta fairing',.065,.018,[(.367,-.041),(.413,.031),(.499,.052),(.748,.061),(.816,.041),(.846,.016),(.718,.014),(.63,-.039),(.46,-.068)],shell,.004)
            skin('Delta inset',.075,.005,[(.398,-.035),(.434,.022),(.615,.031),(.689,.032),(.666,.011),(.536,-.044),(.431,-.05)],ink)
            skin('Feather',.079,.004,[(.422,-.021),(.46,.008),(.621,.019),(.576,.006)],glow,.0006,4)
            skin('Heel',.062,.021,[(.408,-.051),(.423,-.083),(.53,-.099),(.705,-.017),(.525,-.034)],alloy,.005)
            for j in range(6):
                box('Gill',side*.076,.037,.681+j*.02,.005,.026,.009,ink,.001,2,.44)
            badge(.079,-.024,.456,.016,pearl)
            skin('Crown strip',.044,.023,[(.533,.045),(.588,.072),(.778,.067),(.85,.032),(.774,.044)],pearl,.004)
        elif kind==1:
            # Swift: back-swept fins around the turquoise winding.
            skin('Wing',.058,.021,[(.256,.032),(.279,.057),(.491,.061),(.641,.039),(.563,-.04),(.431,-.102),(.347,-.088),(.404,-.005)],shell,.005)
            skin('Feather well',.071,.007,[(.3,.038),(.455,.047),(.595,.032),(.529,-.027),(.432,-.073),(.402,-.066),(.446,.002)],ink,.002)
            skin('Feather edge',.076,.004,[(.388,-.065),(.493,.015),(.586,.026),(.531,.002),(.448,-.063)],pearl,.002)
            skin('Flash',.079,.003,[(.451,-.042),(.521,.014),(.572,.02),(.514,-.003)],glow,.0005,4)
            badge(.077,.013,.454,.023,alloy)
            for j in range(3):
                box('Wing tip',side*.043,.059,.432+j*.042,.022,.023,.027,pearl,.005,2,-.29)
            skin('Winglet',.036,.021,[(.203,.019),(.243,.063),(.284,.054),(.257,.025)],pearl,.003)
        elif kind==2:
            # Prism: converging crystal cages.
            skin('Pearl',.064,.017,[(.354,-.028),(.445,.058),(.562,.064),(.664,.019),(.531,-.032),(.403,-.074)],shell,.004)
            skin('Foil',.074,.004,[(.393,-.031),(.467,.032),(.589,.042),(.534,-.004)],ink)
            badge(.077,.00,.486,.025,alloy)
            for j in range(4):
                z=.648+j*.09
                skin('Diamond',.053,.025,[(z-.064,.013),(z,.055),(z+.058,.011),(z,-.053)],shell,.004)
                skin('Socket',.068,.006,[(z-.038,.009),(z,.042),(z+.041,.008),(z,-.037)],ink)
                skin('Crystal',.072,.005,[(z-.024,.008),(z,.031),(z+.023,.008),(z,-.026)],glow,.001,4)
            skin('Upper thread',.021,.014,[(.538,.046),(.614,.068),(.946,.069),(.994,.037),(.939,.057),(.617,.057)],pearl,.002)
        elif kind==3:
            # Forge: sculpted power pods and concentric rings.
            skin('Pod shell',.14,.024,[(.247,-.074),(.256,-.002),(.31,.035),(.449,.035),(.514,-.013),(.514,-.073),(.419,-.118),(.308,-.118)],shell,.008)
            skin('Pod lining',.155,.01,[(.273,-.063),(.314,.009),(.436,.013),(.494,-.034),(.44,-.093),(.308,-.092)],ink,.004)
            badge(.161,-.039,.352,.054,alloy)
            for j in range(3):
                box('Pod marking',side*.162,-.039,.428+j*.017,.005,.054,.009,glow,.001,4,.4)
            skin('Backbone',.083,.022,[(.462,.019),(.596,.072),(.842,.071),(.907,.006),(.844,-.077),(.614,-.077)],ink,.005)
            for j in range(5):
                z=.612+j*.05
                chip(side*.096,-.011,z,.028,pearl)
                chip(side*.098,-.011,z,.019,rubber)
                chip(side*.1,-.011,z,.013,glow,6,4)
            for j in range(3):
                ring('Pod metal',.075*side,-.041,.282+j*.096,.075,.006,alloy,n=16)
        else:
            # Lumen: petals and orbiting light bands.
            skin('Outer petal',.067,.026,[(.327,.023),(.399,.051),(.494,.049),(.639,-.027),(.521,-.041),(.407,-.104)],shell,.005)
            skin('Inner petal',.082,.008,[(.364,.023),(.43,.041),(.49,.019),(.528,-.014),(.431,-.077)],ink)
            badge(.087,-.007,.447,.041,pearl)
            skin('Orbit fork',.101,.024,[(.475,-.049),(.55,.034),(.664,.066),(.773,.071),(.717,.004),(.547,-.034)],shell,.004)
            skin('Orbit well',.116,.007,[(.529,-.024),(.57,.02),(.753,.062),(.711,.018)],ink)
            skin('Branch',.121,.005,[(.548,-.017),(.643,.028),(.735,.053),(.685,.023)],glow,.001,4)
            skin('Underwing',.094,.024,[(.488,-.005),(.54,-.08),(.728,-.051),(.769,-.029),(.557,-.046)],pearl,.004)
            for j in range(3):
                chip(side*.117,.033+j*.009,.59+j*.038,.007,alloy)
    if kind==4:
        cyl('Orbital core',0,0,.615,.029,.147,glow,n=12,mat=4)
    if kind==0:
        box('Spine',0,.013,.634,.044,.045,.153,ink,.006)

