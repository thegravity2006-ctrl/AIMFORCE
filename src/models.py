"""Rebuild original game meshes with Blender --background --factory-startup --python models.py"""
import bpy, os, struct, math
from math import pi, sin, cos
bpy.ops.wm.read_factory_settings(use_empty=True)
folder=os.path.dirname(os.path.abspath(__file__))
mats={}
parts={}
dark=0x1b2329
rubber=0x10181d
slate=0x41505a
steel=0x73818a
white=0xd7d4bb
mint=0x47f6c2
orange=0xf56826
def finish(name,c,mat,b):
    if group in device_groups and mat in (2,4):mat=25 if mat==2 else 26
    ob=bpy.context.object
    ob.name=group+' / '+name
    if (c,mat) not in mats:
        m=mats[c,mat]=bpy.data.materials.new(hex(c))
        m.diffuse_color=tuple(((c>>s&255)/255)**2.2 for s in (16,8,0))+(1,)
    ob.data.materials.append(mats[c,mat])
    if b:
        mod=ob.modifiers.new('Edge wear','BEVEL')
        mod.width=b
        mod.segments=3 if group=='Hands' else 2 if b>=.008 else 1
        mod.harden_normals=True
    parts.setdefault(group,[]).append((ob,c,mat))
    return ob
def box(name,x,y,z,w,h,d,c,b=0,mat=2,angle=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,z,y))
    ob=bpy.context.object
    for v in ob.data.vertices:
        v.co.x*=w
        v.co.y*=d
        v.co.z*=h
    ob.rotation_euler.x=angle
    return finish(name,c,mat,b)
def cyl(name,x,y,z,r,d,c,axis='z',n=14,mat=2):
    bpy.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=d,location=(x,z,y),rotation=(pi/2 if axis=='z' else 0,pi/2 if axis=='x' else 0,0))
    return finish(name,c,mat,0)
def ring(name,x,y,z,r,t,c,axis='z',n=20,mat=2):
    bpy.ops.mesh.primitive_torus_add(major_segments=n, minor_segments=6, major_radius=r,minor_radius=t,location=(x,z,y),rotation=(pi/2 if axis=='z' else 0,0,0))
    return finish(name,c,mat,0)

device_groups=('Aster','Swift','Prism','Forge','Lumen','Tarn','Lynx','Ridge','Mica','Vale')
with open(os.path.join(folder,'energy.py'),encoding='utf-8-sig') as script:
    exec(compile(script.read(),'energy.py','exec'))
group='Cache'
box('Base tray',0,.038,0,1.23,.069,.82,0x46564b,.031)
for s in (-1,1):
    box('Side',s*.585,.343,0,.061,.594,.822,0x516354,.013)
    box('Inner rail',s*.521,.305,0,.056,.51,.74,rubber,.008)
    box('Hand hold',s*.624,.441,0,.062,.054,.378,steel,.009)
    for j in (-1,1):
        box('Bracket',s*.627,.405,j*.185,.059,.111,.051,dark,.009)
        box('Corner',s*.596,.326,j*.376,.089,.619,.089,dark,.009)
        box('Foot',s*.574,.045,j*.356,.139,.09,.149,rubber,.011)
    for j in range(4):box('Rib',s*.62,.214,-.265+j*.172,.022,.252,.054,slate,.005)
    box('Wall',0,.34,s*.385,1.18,.602,.057,0x49544c,.019)
    for j in range(5):box('Pressed rib',-.424+j*.212,.282,s*.411,.133,.378,.026,0x364238,.008)
    box('Seal',0,.62,s*.415,1.21,.027,.025,rubber)
    for x in (-.51,.51):
        box('Guard',x,.334,s*.418,.107,.616,.059,dark,.016)
        box('Corner',x,.51,s*.439,.145,.23,.054,steel,.01)
        box('Buckle',x,.53,s*.461,.081,.135,.032,rubber,.005)
    box('Scanner',0,.366,s*.428,.51,.211,.055,dark,.021)
    box('Display',0,.366,s*.457,.421,.13,.013,0x0b191f,.005)
    for j in range(3):
        box('Label',.318,.363+j*.027,s*.431,.099,.012,.011,white)
box('Lining',0,.18,0,1.08,.18,.721,rubber,.036)
for j in range(-1,2):box('Foam inserts',j*.293,.31,0,.055,.201,.745,slate,.016)
# Pivot at the rear edge. Local Z is negative across the lid.
group='Lid'
box('Rim',0,.035,-.418,1.267,.069,.875,dark,.03)
box('Cover',0,.092,-.418,1.242,.081,.852,0x78877b,.025)
for s in (-1,1):
    box('Hinge',s*.423,.044,0,.236,.072,.101,steel,.012)
    box('Rib',s*.513,.111,-.418,.099,.081,.867,dark,.012)
    box('Clip',s*.513,.05,-.862,.124,.116,.047,steel,.007)
    box('Pin',s*.513,.048,-.892,.073,.066,.02,rubber,.004)
    box('Inset panel',s*.237,.137,-.418,.347,.018,.59,slate,.008)
    for j in range(5):
        box('Vent',s*.239,.146,-.62+j*.095,.232,.019,.039,dark,.008)
    box('Inside panel',s*.266,-.011,-.42,.47,.027,.645,0x505453,.008)
box('Handle',0,.154,-.745,.354,.036,.04,rubber,.011)
for s in (-1,1):box('Handle cap',s*.196,.158,-.745,.048,.066,.066,steel,.008)
group='Satchel'
box('Duffel',0,.172,0,.716,.34,.418,0x7d5a3c,.093,8)
box('Binding',0,.258,0,.736,.032,.428,0x271f1b,.011,8)
box('Flap',0,.317,-.018,.605,.095,.385,0x96643e,.032,8)
for s in (-1,1):
    box('Pocket',s*.354,.161,0,.127,.219,.303,0x473a2f,.033,8)
    box('Harness',s*.201,.194,-.008,.064,.374,.442,0x332f29,.016,8)
    box('Snap',s*.201,.282,-.234,.072,.085,.032,steel,.008)
    box('Grip anchor',s*.093,.394,0,.041,.079,.062,0x282626,.012,8)
box('Handle',0,.44,0,.234,.037,.051,rubber,.012)
box('Badge',0,.176,-.218,.16,.092,.017,orange,.003)

# Original nonfunctional game props, designed around the same animated wrist.
for kind,group in enumerate(device_groups):
    shell=(0x716854,0x374345,0x787960,0x555941,0x504d48,0x4c5156,0x7e725e,0x656c64,0x555048,0x88755f)[kind]
    glow=(0x8ed4ae,0xe5b16b,0x72afc4,0xe0854c,0xbeb6dd,0x99c4ae,0xd2a869,0x82b8d2,0xcd9971,0xdab575)[kind]
    length=(.86,.68,1.09,.96,.83,.574,.612,.91,1.14,.753)[kind]
    short=kind in (5,6)
    long=kind in (2,8)
    w=(.089,.083,.092,.116,.085,.072,.081,.091,.086,.099)[kind]
    trim=(0x948872,0x758180,0xa49a7a,0x767965,0x83796c)[kind%5]
    graphite=0x26292a
    edge=0x44494a
    nose=length-(.27 if long else .038 if short else .114 if kind!=1 else .046)
    tail=.192 if short else .132
    width=w
    if short:
        wafer('Compact outline',0,w,[(tail,-.016),(tail,.041),(tail+.021,.063),(nose-.008,.063),(nose,.044),(nose,-.032),(.364,-.036),(.341,-.016)],edge,.006)
        wafer('Compact lower',0,w*.91,[(.228,.004),(.325,.002),(.29,-.209),(.164,-.217)],graphite,.009)
        wafer('Two-tone panel',0,w*.94,[(.203,-.097),(.288,-.087),(.258,-.198),(.174,-.197)],rubber,.004)
        box('Heel',0,-.216,.224,w*.99,.019,.131,shell,.004)
        box('Curve',0,-.048,.402,.032,.064,.015,graphite,.005)
        box('Contour',0,-.081,.354,.032,.013,.104,graphite,.005)
    else:
        wafer('Cast silhouette',0,w,[(tail,-.032),(tail+.011,.045),(tail+.049,.068),(nose-.024,.068),(nose,.039),(nose,-.039),(.468,-.053),(.392,-.079),(.254,-.069)],graphite,.008)
        wafer('Lower profile',0,w*.84,[(.206,-.043),(.306,-.051),(.257,-.228),(.164,-.225)],rubber,.012)
        rear=.172 if kind in (1,9) else .285
        if kind in (1,7):
            for y in (.013,-.05):
                box('Slim profile',0,y,.008,.042,.027,.296,edge,.004)
            box('Butt plate',0,-.034,-.129,.053,.156,.024,graphite,.009)
        elif kind in (4,8):
            wafer('Grain',0,w*.89,[(-.3,-.159),(-.306,.003),(-.092,.033),(-.044,.016),(.199,.027),(.201,-.051),(.065,-.053),(-.107,-.12)],0x634333,.013)
            box('Fold',0,-.078,-.301,w*.86,.173,.022,graphite,.008)
            for j in range(4):
                box('Inlay',0,.031,-.224+.039*j,.078,.025,.027,0x473629,.003)
        else:
            wafer('Rear shell',0,w*.83,[(.228,.04),(.08,.036),(.04-rear,.017),(.041-rear,-.139),(.116-rear,-.132),(.07,-.039),(.24,-.022)],shell,.012)
            box('Soft end',0,-.059,.041-rear,w*.91,.176,.023,graphite,.008)
            box('Upper pad',0,.038,.137-rear/2,w*.92,.038,rear*.79,edge,.012)
            for k in range(7):box('Bumper',0,-.12+k*.021,.03-rear,w*.92,.007,.006,rubber,.001)
        ext=.03+kind*.006
        if kind==3:
            cyl('Wheel cover',0,-.105,.383,.105,.142,graphite,'x',36)
            for side in (-1,1):
                for j in range(3):cyl('Pressed relief',side*(.073+j*.003),-.105,.383,.089-j*.018,.005,shell if j!=1 else rubber,'x',32)
        elif kind==9:
            cyl('Underside',0,-.092,.495,.058,.36,graphite,n=24)
            for j in range(12):ring('Ridge',0,-.092,.347+j*.026,.056,.005,edge,n=16)
        elif kind==1:
            box('Vertical accent',0,-.153,.291,.063,.225,.076,edge,.006)
            for j in range(3):box('Pressed line',0,-.184+j*.021,.291,.065,.006,.076,rubber,.002)
        else:
            h=.155 if long else .224
            wafer('Module',0,w*.8,[(.322,-.06),(.421,-.036),(.445+ext,-h*.77),(.438+ext,-h),(.35+ext,-h-.02)],edge,.009)
            for j in range(3):
                box('Pressed stripe',0,-.043-h*.49,.365+j*.021,w*.83,h*.8,.008,graphite,.002,angle=-.36)
            box('Bead',0,-h-.009,.393+ext,w*.87,.016,.11,graphite,.002,angle=.19)
    
    box('Upper band',0,.067,(nose+tail)*.5,w*.76,.019,nose-tail-.012,edge,.005)
    for j in range(0 if short else 10+kind):
        box('Texture',0,.079,.33+j*(nose-.354)/(10+kind),w*.78,.007,.01,graphite,.001)
    if long:
        box('Display shoe',0,.086,.344,.069,.034,.127,rubber,.004)
        for z,r,d in ((.255,.061,.105),(.406,.038,.201),(.551,.066,.103)):
            cyl('Opaque casing',0,.156,z,r,d,graphite,n=32)
            for k in (-1,1):ring('Beaded relief',0,.156,z+d*.43*k,r,.003,edge,n=32)
        for j in range(2):
            cyl('Support',0,.117,.368+j*.079,.023,.079,edge,'y',16)
        cyl('Glass reflection',0,.156,.199,.05,.003,0x304248,n=32)
        cyl('Collar',0,.209,.403,.022,.044,edge,'y',18)
    elif kind in (0,3,7):
        box('Display shoe',0,.086,.344,.069,.034,.127,rubber,.004)
        for s in (-1,1):
            box('Window frame',s*.046,.138,.332,.011,.102,.068,edge,.004)
            box('Corner',s*.038,.185,.332,.02,.016,.072,graphite,.003,angle=-.08)
        box('Crown',0,.193,.332,.078,.012,.068,graphite,.003)
    else:
        for side in (-1,1):
            box('Low display',side*.028,.09,.25,.014,.033,.029,edge,.004)
            box('Fiducial',side*.028,.094,.235,.006,.007,.002,0xaaad9a,.0006)
    if short:
        for s in (-1,1):
            for j in range(10+kind):
                box('Indented check',s*w*.5,.023,tail+.027+j*.007,.005,.043,.003,rubber,.0008,angle=.31)
            for j in range(12):
                box('Side facets',s*w*.473,-.104-j*.007,.245-.002*j,.0038,.003,.068,edge,.001)
            box('Finishing strip',s*w*.502,.045,.442,.002,.004,.16,trim,.001)
            for j in range(3):
                cyl('Stud',s*w*.486,-.125,.236,.017-j*.004,.003,graphite if j==1 else shell,'x',18)
        if kind==6:
            for j in range(4):box('Satin insert',0,.067,.43+j*.028,w*.87,.011,.014,0x9a8b70,.003)
    for s in (() if short else (-1,1)):
        x=s*(w*.5+.001)
        wafer('Enamel',x,.011,[(tail+.003,-.016),(tail+.041,.049),(.387,.055),(.452,.021),(.436,-.039),(.284,-.047)],shell,.004)
        wafer('Nose plate',x,.012,[(.446,.044),(.459,.058),(nose-.022,.052),(nose-.008,.016),(nose-.015,-.031),(.478,-.043)],shell,.004)
        for j in range((4 if short else 8)+kind%3):
            z=.463+j*(nose-.486)/((4 if short else 8)+kind%3)
            box('Scallop',x+s*.006,.018,z,.004,.027,.006 if short else .011,rubber,.0015,angle=.12*(kind%4))
        for j in range(7):
            box('Grip texture',s*w*.416,-.105-.015*j,.228-.004*j,.005,.006,.067,edge,.001)
        for z in (tail+.055,.365,.417,nose-.027):
            for j in range(3):
                cyl('Surface stud',x+s*(.007+j*.0014),-.014,z,.009-j*.0026,.002,(rubber,trim,graphite)[j],'x',14-j*3)
        box('Data plate',x+s*.006,.025,.335,.005,.026,.102,graphite,.001)
        for j in range(11):
            box('Stamp',x+s*.009,.025,.297+j*.006,.002,.012 if j%3 else .008,.0018 if (j+kind)%3 else .004,0xb0a996,.0004)
        for j in range(3):
            box('Stripe',x+s*.008,.013,.407+j*.006,.002,.018,.003,trim,.0005,angle=.3)
    box('Display',0,.061,.232,.082,.021,.027,rubber,.004)
    for j in range(6):box('Cell',-.03+j*.012,.067,.218,.009,.006,.003,glow,.0007,27+j)
    cyl('Dark core',0,0,(nose+length)/2,.028,length-nose+.021,graphite,n=24)
    for j in range(5+kind%4):
        z=length-.009-j*.009
        cyl('Chamfer',0,0,z,.034 if j%2 else .036,.008,edge if j==2 else rubber,n=24)
    ring('Outer bevel',0,0,length,.022,.002,edge,n=24)
    cyl('Inset',0,0,length,.019,.005,0x101314,n=24)
group='Hands'
# A tailored cuff and asymmetrical, oval hand cross sections follow the wrist.
def sleeve(name,rows,c,mat):
    vs=[];faces=[];N=18
    for i,(x,y,z,w,h) in enumerate(rows):
        for j in range(N):
            a=j*2*pi/N;r=1+.018*sin(a*4+i*.77)+.016*sin(a*3+i*1.22)
            vs.append((x+w*cos(a)*r,z,y+h*sin(a)*r))
        if i:
            for j in range(N):
                k=(i-1)*N+j;l=(i-1)*N+(j+1)%N
                faces.append((k,k+N,l+N,l))
    faces+=[tuple(range(N)),tuple(reversed(range(len(vs)-N,len(vs))))]
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],faces);me.update()
    ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob)
    bpy.context.view_layer.objects.active=ob
    for poly in me.polygons:poly.use_smooth=len(poly.vertices)==4
    return finish(name,c,mat,0)
rows=[]
for j in range(34):
    t=j/33;fold=.006*sin(j*1.1)+.003*cos(j*1.8)
    rows.append((-.198+.082*t,-.213+.123*t,.178+.312*t,.092-.019*t+fold,.093-.028*t+fold))
sleeve('Smock',rows,0x525b4b,9)
sleeve('Cuff',[(-.144,-.121,.403,.081,.08),(-.139,-.114,.419,.085,.077),(-.124,-.092,.467,.077,.069),(-.116,-.081,.484,.068,.066)],0x272f31,8)
for z,c in ((.425,0x857759),(.456,0x696b54),(.464,0xaba17d)):
    x=-.144+(z-.403)*.326;y=-.12+(z-.403)*.463
    sleeve('Binding',[(x,y,z,.087,.081),(x+.002,y+.002,z+.005,.088,.082)],c,8)
box('Wrist guard',-.136,-.048,.45,.099,.024,.099,0x363c36,.009,8,.42)
box('Fabric badge',-.135,-.033,.445,.081,.01,.067,0x202627,.004,8,.42)
for k in (-1,0,1):box('Indicator',-.135+.018*k,-.025,.439,.009,.004,.034,0x93c6ac,.001,8,.42)
sleeve('Palm',[(-.109,-.086,.451,.057,.061),(-.107,-.073,.476,.065,.064),(-.101,-.055,.521,.064,.057),(-.084,-.044,.592,.062,.062),(-.071,-.04,.63,.049,.043),(-.067,-.037,.649,.029,.029)],0x42453b,8)
for j in range(4):
    z=.514+.034*j
    box('Glove',-.042,-.067,z,.13,.046,.033,0x34362e,.014,8)
    box('Knuckle plate',-.145,-.046+j*.004,z,.026,.047,.029,0x686854,.009,8)
    box('Inset',-.157,-.046+j*.004,z,.006,.024,.015,0x272b27,.003,8)
sleeve('Thumb',[(-.098,-.009,.474,.024,.025),(-.096,.001,.501,.031,.031),(-.083,.016,.539,.028,.034),(-.076,.022,.567,.026,.027),(-.071,.022,.607,.025,.027),(-.069,.019,.625,.016,.019),(-.069,.016,.634,.008,.008)],0x535343,8)
for j in range(3):
    box('Thumb panel',-.085+.006*j,.036+j*.004,.52+j*.031,.033,.012,.024,0x292f2d,.004,8,.14)
    box('Thread',-.112+.006*j,.013+j*.004,.515+j*.031,.004,.003,.022,0xc2b087,.001,8,.16)
box('Right',.056,-.115,.243,.117,.109,.138,0x2c302c,.034,8)
# Bake short-range ambient shading into exported shell colours. The editable
# Blender materials remain unlit and the binary layout stays compatible.
def shade_device(data):
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    records=list(struct.iter_unpack('<6fif',data))
    points=[r[:3] for r in records]
    scene=BVHTree.FromPolygons(points,[(i,i+1,i+2) for i in range(0,len(points),3)],all_triangles=True)
    count=16
    rays=[]
    for j in range(count):
        a=2.39996323*j
        r=math.sqrt((j+.5)/count)
        rays.append(Vector((cos(a)*r,sin(a)*r,math.sqrt(1-r*r))))
    cache={}
    for i,rec in enumerate(records):
        if rec[7]!=25:continue
        key=rec[:6]
        if key not in cache:
            n=Vector(rec[3:6]).normalized()
            if n.length<.5:continue
            q=n.to_track_quat('Z','Y')
            point=Vector(rec[:3])+n*.00044
            occlusion=0
            for ray in rays:
                hit=scene.ray_cast(point,q@ray,.056)[3]
                if hit!=None:occlusion+=(1-hit/.056)**1.5
            cache[key]=1-.45*occlusion/count
        c=rec[6]
        color=sum(round((c>>s&255)*cache[key])<<s for s in (0,8,16))
        struct.pack_into('<i',data,i*32+24,color)

# Keep all exported groups editable and spaced apart in Blender.
bpy.context.view_layer.update()
dg=bpy.context.evaluated_depsgraph_get()
with open(os.path.join(folder,'meshes.bin'),'wb') as f:
    for group,items in parts.items():
        data=bytearray()
        # Front-load gauge vertices for cheap updates during animation.
        if group in device_groups:items.sort(key=lambda item:item[2]<27)
        for obj,c,m in items:
            eva=obj.evaluated_get(dg)
            mesh=eva.to_mesh()
            mesh.calc_loop_triangles()
            for tri in mesh.loop_triangles:
                n=eva.matrix_world.to_3x3()@tri.normal
                for i in tri.vertices:
                    v=eva.matrix_world@mesh.vertices[i].co
                    if mesh.polygons[tri.polygon_index].use_smooth:n=eva.matrix_world.to_3x3()@mesh.vertices[i].normal
                    data.extend(struct.pack('<6fif',v.x,v.z,v.y,n.x,n.z,n.y,c,m))
            eva.to_mesh_clear()
        if group in device_groups:shade_device(data)
        print(group,len(data)//96,'triangles')
        f.write(struct.pack('<i',len(data)//32))
        f.write(data)
for group,dx in zip(parts,(0,-1.65,-2.94,1.1,1.58,2.06,2.54,3.02,3.5,3.98,4.46,4.94,5.42,5.94)):
    for obj,c,m in parts[group]: obj.location.x+=dx
bpy.ops.object.select_all(action='DESELECT')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(folder,'AimForge.blend'),compress=True)
