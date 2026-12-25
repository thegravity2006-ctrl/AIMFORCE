"""Original Kestrel field suit. Coordinates in local metres, y up, +z forward."""
import bpy, os, math, struct, random
from math import sin,cos,pi
from mathutils import Vector
from mathutils.bvhtree import BVHTree
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
folder=os.path.dirname(os.path.abspath(__file__))
ink=0x17212a; shell=0x374249; edge=0x56616a; boot=0x282d30; olive=0x5b604f; moss=0x454d43; sand=0xa2916b; web=0x636553; dark=0x303735; jade=0x49f1bf; gold=0xff9643; brass=0xcbb282
layers=[[] for _ in range(5)]
parts=[]; mats={}; rnd=random.Random(937)
def vec(p):return Vector((p[0],p[2],p[1]))
def part(name,origin):
    global group,root
    group=[];parts.append(group)
    root=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(root);root.location=vec(origin);root.empty_display_size=.035

def item(name,v,f,c,mat=8,bevel=0,smooth=False):
    me=bpy.data.meshes.new(name);me.from_pydata([vec(p) for p in v],[],f);me.update()
    ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob);ob.parent=root
    if c not in mats:
        m=mats[c]=bpy.data.materials.new('%06x'%c);m.diffuse_color=tuple(((c>>s&255)/255)**2.2 for s in [16,8,0])+(1,)
    me.materials.append(mats[c]);group.append((ob,c,mat,smooth))
    if bevel:
        mod=ob.modifiers.new('Chamfer','BEVEL');mod.width=bevel;mod.segments=2 if bevel>=.006 else 1
    if smooth:
        for poly in me.polygons:poly.use_smooth=len(poly.vertices)==4
    return ob

def box(name,x,y,z,w,h,d,c,b=0,mat=8,rot=0,roll=0):
    v=[]
    for l in [-1,1]:
        for s,t in [(-1,-1),(1,-1),(1,1),(-1,1)]:
            xx=s*w*.5;zz=t*d*.5;yy=h*l*.5
            xx,yy=xx*cos(roll)-yy*sin(roll),xx*sin(roll)+yy*cos(roll)
            yy,zz=yy*cos(rot)-zz*sin(rot),zz*cos(rot)+yy*sin(rot)
            v.append((x+xx,y+yy,z+zz))
    return item(name,v,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,(i+1)%4+4,i+4) for i in range(4)],c,mat,b)

def loft(name,rows,c,n=14,mat=8,cloth=0,power=1):
    v=[];f=[]
    # Interleave tilted folds between the original silhouette rings. Keep the articulation pivots fixed.
    if cloth>.06 and mat==9:
        refined=[];n=26
        for lower,upper in zip(rows,rows[1:]):
            for step in range(4):
                refined.append(tuple(a+(b-a)*step/4 for a,b in zip(lower,upper)))
        rows=refined+[rows[-1]]
    for j,row in enumerate(rows):
        y,w,d,x,z=(*row,0,0)[:5]
        for i in range(n):
            a=i*2*pi/n
            def wave(t):return math.copysign(abs(t)**power,t)
            fold=cloth*(.54*sin(y*117+1.75*sin(2*a+y*6))+.3*sin(y*168-3*a)+.17*sin(a*7+y*18))
            ripple=1+fold*.63+cloth*(rnd.random()-.5)*.21
            v.append((x+wave(cos(a))*w*ripple,y+cloth*.038*sin(a*3+y*11),z+wave(sin(a))*d*ripple))
            if j:
                k=(j-1)*n+i;l=(j-1)*n+(i+1)%n
                f.append((k,l,l+n,k+n))
    f.extend([tuple(reversed(range(n))),tuple(range(len(v)-n,len(v)))])
    return item(name,v,f,c,mat,0,True)

def band(name,x,y,z,w,h,d,c,mat=8,n=14):
    return loft(name,[(y-h/2,w*.98,d*.98,x,z),(y+h/2,w,d,x,z)],c,n,mat)

def ball(name,x,y,z,w,h,d,c,mat=8,n=12):
    return loft(name,[(y+h*sin(a),w*cos(a),d*cos(a),x,z) for a in (-1.44,-.85,-.35,.35,.85,1.44)],c,n,mat)

def cord(name,a,b,r,c,mat=8,n=7):
    A=Vector(a);B=Vector(b);u=(B-A).normalized();v=u.cross(Vector((0,0,1)) if abs(u.z)<.93 else Vector((1,0,0))).normalized();w=v.cross(u)
    vs=[p+r*(v*cos(t*2*pi/n)+w*sin(t*2*pi/n)) for p in (A,B) for t in range(n)]
    return item(name,vs,[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]+[tuple(reversed(range(n))),tuple(range(n,2*n))],c,mat,0,True)

def pocket(x,y,z,w,h,d,c):
    s=1 if z>0 else -1
    box('Pocket',x,y,z,w,h,d,c,.011)
    box('Flap',x,y+.24*h,z+s*d*.48,w*1.03,h*.43,.014,web,.004)
    box('Tab',x,y+.085*h,z+s*(d*.48+.009),w*.22,h*.38,.009,dark,.002)

# Piped seams, fabric binding and top stitching.
def piping(name,path,width,c,mat=8):
    for a,b in zip(path,path[1:]):cord(name,a,b,width,c,mat,6)
def stitches(a,b,n,c=brass,r=.0014):
    p=Vector(a);span=(Vector(b)-p)/n
    for i in range(n):cord('Bar tack',p+span*(i+.13),p+span*(i+.73),r,c,8,4)
def badge(x,y,z,scale=1):
    # Three ridge silhouettes under a rising sun. Readable at close range.
    for i in (-1,0,1):
        p=x+i*.031*scale
        a=y+.007*scale*(1-abs(i))
        piping('Embroidered ridge',[(p-.022*scale,a-.015*scale,z),(p,a+.008*scale,z),(p+.018*scale,a-.015*scale,z)],.0037*scale,0x92dfc5)
    ball('Dawn',x+.032*scale,y+.015*scale,z,.006*scale,.006*scale,.002,gold,n=8)
with open(os.path.join(folder,'portrait.py'),encoding='utf-8-sig') as fp:
    exec(compile(fp.read(),'portrait.py','exec'))
part('01 Torso | field harness',(0,.93,0))
loft('Field jacket',[(-.108,.14,.105),(-.056,.185,.138),(.026,.183,.135),(.089,.16,.117),(.122,.175,.131),(.15,.158,.123),(.216,.172,.12),(.33,.213,.139),(.432,.232,.134),(.49,.218,.113),(.518,.149,.09),(.534,.066,.064)],moss,18,9,.091)
group=layers[0]
loft('Carrier',[(.117,.172,.133),(.18,.185,.145),(.33,.215,.162),(.437,.219,.161),(.47,.174,.14),(.488,.128,.127)],dark,16,8,.02,.63)
group=parts[0]
with open(os.path.join(folder,'neckline.py'),encoding='utf-8-sig') as fp:
    exec(compile(fp.read(),'neckline.py','exec'))
folded_collar()
band('Belt',0,.054,0,.194,.069,.15,boot)
box('Buckle',0,.057,.151,.079,.054,.024,edge,.008)
for s in [-1,1]:
    group=layers[3]
    box('Strap',s*.138,.432,.131,.065,.221,.036,web,.009,roll=-s*.15)
    box('Shoulder clasp',s*.13,.404,.158,.061,.055,.02,ink,.005)
    box('Latch',s*.13,.4,.173,.04,.02,.006,sand)
    box('Shoulder',s*.148,.508,.0,.067,.03,.245,web,.008)
    # Follow the rolled straps with bound edges, twin stitch lines and bar tacks.
    def strap_point(dx,y,z):
        a=.15
        return (s*(.138+(y-.432)*sin(a)+cos(a)*dx),y-(dx*sin(a)),z)
    for dx in (-.025,.025):
        base=strap_point(dx,.422,.149)
        end=strap_point(dx,.529,.149)
        cord('Strap piping',base,end,.0023,0x373c35,8,6)
        stitches(strap_point(dx*.77,.436,.150),strap_point(dx*.77,.524,.150),10,0xc3b495,.00094)
    for y in (.448,.484):
        p=strap_point(0,y,.15)
        box('Strap rib',*p,.053,.016,.007,0x454839,.002,roll=-s*.15)
        stitches(strap_point(-.021,y,.154),strap_point(.021,y,.154),6,sand,.00083)
    for dl in (-.018,.018):
        for dy in (-.018,.018):
            cord('Clasp rivet',(s*(.13+dl),.404+dy,.167),(s*(.13+dl),.404+dy,.17),.003,edge,2,8)
    for i in range(3):
        box('Clasp groove',s*(.118+i*.012),.399,.176,.005,.013,.002,0x494439,.0007)
    piping('Upper harness edge',[strap_point(-.023,.51,.141),strap_point(-.019,.533,.116),(s*.13,.524,.04),(s*.13,.524,-.092)],.003,0x34392e)
    for j in range(3):
        box('Bridge binding',s*.15,.524,.066-j*.075,.071,.009,.017,0x51544b,.002)
    if s<0:
        piping('Lead return',[(-.164,.507,.066),(-.173,.54,.129),(-.165,.527,.155),(-.142,.49,.167),(-.132,.47,.164)],.004,ink)
        box('Transmitter',-.143,.472,.163,.044,.06,.023,0x273235,.006,roll=.15)
        box('Transmitter grille',-.143,.478,.176,.035,.035,.006,0x101919,.003,roll=.15)
        for j in range(4):
            box('Pickup bar',-.141-j*.001,.466+j*.007,.181,.023,.003,.003,edge,.001,roll=.15)
        box('Status pip',-.138,.45,.177,.015,.004,.003,jade,.001,4)
    else:
        box('ID tab',.15,.508,.155,.03,.015,.007,0x594d39,.002,roll=-.15)
        for j in range(3):
            box('ID stitch',.141+.008*j,.509-j*.001,.16,.004,.009,.002,brass,roll=.25)
    group=parts[0]
    box('Hip pack',s*.19,.026,-.045,.086,.13,.129,olive,.014)
    box('Snap',s*.233,.061,-.045,.011,.035,.125,ink,.003)
    box('Belt loop',s*.104,.052,.128,.029,.076,.027,olive,.006)
group=layers[1]
for j in range(4):box('Webbing',0,.219+j*.042,.163,.276,.023,.012,web,.003)
for k in (-1,0,1):pocket(k*.109,.226,.196,.102,.145,.072,moss)
for s in [-1,1]:
    group=layers[3]
    for j in range(5):
        box('Harness seam',s*.14,.306+j*.016,.161,.053,.004,.005,brass,.001)
    cord('Sling',(s*.193,.402,.089),(s*.205,.245,.103),.013,dark)
    group=parts[0]
    box('Utility pouch',s*.181,.108,.115,.069,.121,.07,web,.008)
    box('Seal',s*.181,.128,.153,.072,.018,.016,boot,.004)
    box('Bound belt',s*.116,.036,.131,.038,.074,.023,0x393e39,.004)
    box('Double seam',s*.116,.04,.146,.03,.032,.009,sand,.002)
    stitches((s*.1,.047,.153),(s*.132,.047,.153),4,ink)
    group=layers[2]
    for k in range(4):box('Pack web',s*.166,.138+k*.051,-.28,.052,.021,.017,boot,.003)
    for k in range(6):box('Stitch',s*.123,.204+k*.023,-.369,.003,.014,.005,brass)
    cord('Tie',(s*.146,.4,-.339),(s*.128,.175,-.374),.005,brass)
    cord('Tie',(s*.128,.175,-.374),(s*.013,.151,-.377),.004,brass)
for j in range(3):
    box('Rear molle',0,.179+j*.041,-.355,.156,.022,.022,web,.004)
    for k in range(4):box('Rear loop',-.06+k*.04,.179+j*.041,-.37,.011,.026,.014,ink,.002)
group=layers[0]
box('Chest patch',0,.395,.168,.158,.06,.012,ink,.004)
badge(0,.395,.177)
for y in (.374,.416):stitches((-.068,y,.176),(.068,y,.176),13)
for s in [-1,1]:
    group=layers[1]
    box('Webbing bridge',s*.105,.343,.182,.041,.042,.019,ink,.004)
    box('Tongue',s*.105,.34,.195,.023,.018,.008,brass,.002)
    for y in (.187,.28):stitches((s*.01,y,.236),(s*.153,y,.236),11)
    group=layers[3]
    cord('Harness cord',(s*.177,.322,.105),(s*.148,.493,.123),.009,boot)
    cord('Harness cord',(s*.148,.493,.123),(s*.109,.526,.043),.009,boot)
group=layers[1]
for k in (-1,0,1):
    box('Zip band',k*.109,.267,.242,.097,.019,.009,dark,.003)
    box('Slide',k*.109+.021,.261,.249,.012,.021,.009,brass,.002)
    box('Web pull',k*.109+.019,.239,.254,.011,.031,.005,olive,.002,roll=.16)
group=parts[0]
box('Hip clasp',0,.055,.17,.064,.038,.015,ink,.004)
for k in range(3):box('Catch',.015*(k-1),.055,.179,.007,.018,.004,brass)

# Pack, load straps, radio, rolled weather cover and service patches.
group=layers[2]
loft('Pack',[(.055,.127,.061,0,-.177),(.085,.172,.086,0,-.187),(.216,.178,.105,0,-.193),(.416,.166,.101,0,-.19),(.49,.15,.084,0,-.176),(.518,.116,.057,0,-.171)],moss,16,9,.04,.45)
box('Main pack',0,.266,-.292,.28,.337,.068,olive,.023)
box('Hydration seam',0,.267,-.33,.262,.309,.027,dark,.012)
box('Rain flap',0,.356,-.35,.25,.118,.034,web,.013)
box('Patch',0,.354,-.37,.153,.076,.011,ink,.005)
badge(0,.354,-.381,1.14)
for y in (.327,.382):stitches((-.066,y,-.378),(.066,y,-.378),13)
for s in [-1,1]:
    piping('Pack zipper',[(s*.14,.121,-.33),(s*.144,.375,-.32),(s*.127,.429,-.307),(s*.087,.448,-.279)],.006,boot)
    piping('Zip pull',[(s*.142,.31,-.331),(s*.158,.26,-.355),(s*.134,.276,-.345),(s*.142,.31,-.331)],.0024,brass)
    stitches((s*.112,.121,-.377),(s*.112,.266,-.377),10,0x988a6b)
    box('Pack tab',s*.177,.159,-.284,.046,.047,.01,dark,.004)
    box('Tab bar',s*.177,.163,-.29,.035,.011,.005,brass,.001)
    box('Reflector',s*.101,.38,-.376,.019,.072,.008,0xaddfd1,.002)
piping('Carry handle',[(-.097,.449,-.252),(-.059,.502,-.281),(.063,.502,-.281),(.097,.449,-.252)],.012,boot)
box('Trail roll strap',0,.076,-.318,.067,.069,.015,dark,.007)
for k in range(3):box('Rank',.017*(k-1),.077,-.33,.008,.036,.01,jade,.002,4,roll=.31)

for i in range(4):box('Lashing',0,.139+i*.041,-.35,.247,.021,.013,olive,.004)
for s in [-1,1]:
    box('Vertical strap',s*.102,.26,-.367,.026,.339,.013,boot,.004)
    box('Buckle',s*.102,.294,-.378,.039,.044,.015,edge,.005)
    box('Lock',s*.102,.293,-.388,.018,.027,.006,ink)
    box('Side pouch',s*.169,.207,-.212,.084,.208,.131,web,.021)
    box('Velcro',s*.207,.239,-.212,.021,.046,.124,dark,.006)
    cord('Webbing',(s*.143,.49,-.23),(s*.119,.413,-.326),.014,boot)
cord('Bedroll',(-.172,.076,-.261),(.172,.076,-.261),.058,0x726a56,9,16)
for s in (-1,1):cord('Bedroll strap',(s*.093,.076,-.261),(s*.118,.076,-.261),.061,ink)
box('Transceiver',-.176,.374,-.205,.076,.162,.096,ink,.012)
cord('Aerial',(-.175,.44,-.213),(-.203,.685,-.253),.006,ink)
cord('Sleeve',(-.175,.44,-.213),(-.183,.501,-.221),.012,edge)
for j in range(3):box('Receiver',-.179,.375+j*.019,-.257,.059,.008,.008,edge)
for j in range(2):cord('Dial',(-.197+j*.033,.433,-.199),(-.197+j*.033,.476,-.199),.012,boot)
piping('Coiled lead',[(-.205,.413,-.222),(-.237,.452,-.163),(-.202,.496,-.092),(-.166,.497,-.005),(-.165,.507,.071)],.006,ink)
# Rolled shell tether on the right flank.
cord('Insulated pouch',(.19,.29,-.226),(.19,.412,-.226),.042,0x7f745b,8,14)
for y in (.312,.371,.409):cord('Band',(.19,y,-.226),(.19,y+.013,-.226),.044,ink,8,14)
cord('Seal',(.19,.422,-.226),(.19,.442,-.226),.03,edge)
box('Pull tag',.14,.21,-.331,.025,.096,.009,gold,.002,4,roll=.09)
part('02 Head | helmet and shield',(0,1.445,.028))
loft('Hood',[(-.078,.062,.057,0,-.011),(-.029,.073,.067),(.012,.079,.087),(.048,.086,.092),(.074,.09,.107,0,.026),(.116,.103,.117,0,.021),(.194,.11,.123,0,.008),(.255,.1,.113),(.296,.067,.087)],ink,20,9,.023)
loft('Visor seal',[(.121,.105,.126,0,.021),(.155,.119,.135,0,.02),(.206,.122,.135,0,.018),(.224,.116,.125,0,.017)],boot,24,8,0,.78)
# Front only wraparound lens, separate gasket with a raised nose bridge.
for layer in (0,1):
    pts=[];quads=[]
    for j in range(9):
        for i in range(33):
            a=(i/16-1)*(1.35-layer*.064)
            bottom=.11+.03*abs(sin(a))**3+.023*math.exp(-a*a*18)+layer*.006
            y=bottom+(.206-layer*.008-bottom)*j/8
            pts.append(((.135+layer*.003)*sin(a),y,.032+(.137+layer*.004)*cos(a)+.003*sin(j*pi/8)))
            if i and j:
                k=j*33+i;quads.append((k-34,k-1,k,k-33))
    item('Face seal' if not layer else 'Amber lens',pts,quads,ink if not layer else gold,8 if not layer else 10,0,True)
for side in [-1,1]:
    cord('Goggle trim',(side*.04,.119,.164),(side*.093,.122,.14),.004,ink)
    cord('Mask seam',(side*.036,.032,.14),(side*.077,.102,.138),.006,edge)
    ball('Respirator lock',side*.067,.079,.136,.019,.021,.012,ink)
    ball('Latch',side*.067,.079,.146,.009,.012,.004,edge)
loft('Face guard',[(.021,.067,.068,0,.045),(.035,.084,.093,0,.051),(.084,.099,.112,0,.046),(.113,.097,.11,0,.046),(.15,.043,.054,0,.105)],0x313d40,24,8,0,.72)
# Faceted jaw, individually inset cheek plates and a curved lens gasket.
for s in (-1,1):
    outline=[(.014,.126,.16),(.043,.11,.157),(.071,.101,.144),(.092,.119,.108),(.109,.091,.079),(.085,.046,.108),(.048,.016,.121),(.021,.032,.147)]
    vs=[(x*s,y,z+.004) for x,y,z in outline]+[(s*.061,.074,.162)]
    item('Cheek panel',vs,[(j,(j+1)%8,8) if s==1 else (8,(j+1)%8,j) for j in range(8)],0x414d50,8)
    piping('Rubber bevel',[(x*s,y,z+.006) for x,y,z in outline],.0032,boot)
    piping('Cheek rib',[(s*.042,.051,.16),(s*.063,.065,.167),(s*.099,.09,.108)],.003,0x7a826e)
    a=(s*.064,.08,.156);b=(s*.072,.08,.168)
    cord('Seal bezel',a,b,.022,ink,8,14)
    cord('Cheek disk',b,(s*.075,.08,.172),.016,edge,8,14)
    for j in (-1,0,1):box('Baffle',s*.076,.08+j*.007,.174,.017,.003,.004,ink,.001)
    piping('Jawline',[(s*.08,.039,.115),(s*.043,.019,.131),(0,.013,.133)],.006,ink)
    piping('Ear strap',[(s*.091,.055,.086),(s*.121,.091,.05),(s*.126,.12,-.021)],.011,boot)
    for i in range(3):box('Strap clip',s*.113,.072+i*.009,.067,.008,.004,.021,sand,.001)
    path=[]
    for i in range(17):
        a=1.33*i/16;h=.11+.03*abs(sin(a))**3+.023*math.exp(-a*a*18)
        path.append((s*.14*sin(a),h+.001,.034+.142*cos(a)))
    piping('Gasket',path,.0041,ink)
    piping('Upper rim',[(s*.14*sin(a/12),.199,.037+.144*cos(a/12)) for a in range(17)],.005,0x554b3b)
    for i in range(4):box('Lens index',s*(.083+.005*i),.174,.148-i*.004,.002,.004 if i else .01,.003,0xd4be8d)
box('Bridge',0,.088,.163,.073,.072,.02,ink,.01)
for i in range(5):
    for s in [-1,1]:box('Chequer',s*.016,.064+i*.011,.174,.03,.004,.006,edge,.001,roll=s*.18)
box('Chin',0,.038,.15,.049,.018,.01,boot,.003)
box('Chin seam',0,.039,.156,.034,.004,.004,brass)

group=layers[4]
loft('Helmet shell',[(.19,.142,.154,0,-.008),(.224,.148,.178),(.267,.14,.162),(.313,.122,.142),(.339,.09,.104),(.348,.051,.072)],shell,24,8,0,.84)
loft('Rim',[(.194,.147,.176),(.211,.151,.18)],ink,24)
box('Crown tape',0,.346,.003,.044,.009,.123,olive,.003)
for s in [-1,1]:
    cord('Helmet edging',(s*.043,.336,.085),(s*.084,.304,.112),.01,olive)
    cord('Helmet edging',(s*.084,.304,.112),(s*.096,.245,.132),.01,olive)
    cord('Plate bevel',(s*.06,.316,-.111),(s*.083,.247,-.145),.012,boot)
    box('Counterweight',s*.067,.239,-.149,.048,.085,.029,olive,.007,roll=.1*s)
    for j in range(4):box('Clip',s*.067,.219+j*.013,-.164,.033,.006,.01,ink,.002)
    for j in range(3):
        cord('Band',(s*.12,.188-j*.011,-.073),(s*.069,.183-j*.011,-.123),.006,dark)
    box('Rim lock',s*.094,.209,.135,.031,.028,.023,edge,.006)
    box('Amber tab',s*.094,.211,.148,.018,.009,.005,gold,.001,4)
box('Mount',0,.245,.173,.083,.074,.021,boot,.008)
box('Clip',0,.245,.187,.051,.043,.016,edge,.004)
# Rounded crown panels, stitch lines and brow lamp.
for s in (-1,1):
    piping('Helmet binding',[(s*.097,.208,.145),(s*.094,.257,.139),(s*.071,.302,.12),(s*.044,.342,.059),(s*.044,.35,-.032),(s*.06,.323,-.111),(s*.093,.237,-.149)],.005,0x797761)
    for j in range(4):
        box('Brow slots',s*(.056+j*.013),.231,.175-j*.007,.006,.018,.012,ink,.002,roll=-.18*s)
    box('Clamp',s*.043,.251,.184,.012,.054,.018,0x6f705e,.003)
    for y in (.231,.273):cord('Rivet',(s*.043,y,.19),(s*.043,y,.199),.004,brass)
    for j in range(3):
        box('Earcup grating',s*.172,.11+.018*j,-.009,.009,.007,.036,edge,.002)
    cord('Attachment',(s*.159,.105,-.039),(s*.174,.106,-.039),.009,brass)
    piping('Leads',[(s*.15,.17,-.036),(s*.145,.202,-.084),(s*.113,.212,-.131),(s*.069,.228,-.176)],.0045,boot)
box('Headlamp',0,.249,.2,.056,.034,.015,ink,.006)
for j in range(3):cord('LED',((j-1)*.015,.25,.207),((j-1)*.015,.25,.21),.005,0xe3d4b2)
box('Rear module',0,.218,-.169,.147,.068,.037,ink,.009)
box('Rear marker',0,.224,-.19,.081,.014,.005,jade,.002,4)
for s in [-1,1]:
    box('Rail',s*.137,.238,-.003,.027,.039,.175,olive,.008)
    for i in range(4):box('Fastener',s*.15,.238,-.067+i*.044,.005,.018,.021,ink,.001)
    ball('Headset',s*.12,.136,-.011,.04,.084,.06,ink)
    box('Earcup',s*.143,.136,-.009,.042,.114,.086,olive,.017)
    box('Earcup insert',s*.165,.131,-.009,.008,.064,.058,dark,.003)
    cord('Hinge',(s*.154,.151,.026),(s*.143,.247,.057),.009,edge)
cord('Boom',(-.157,.122,.02),(-.131,.068,.126),.006,ink)
cord('Boom',(-.131,.068,.126),(-.069,.073,.165),.006,ink)
ball('Mic',-.065,.073,.165,.021,.015,.012,boot)
for s in [-1,1]:
    label='Left ' if s<0 else 'Right '
    part(label+'thigh',(.108*s,.925,0))
    loft('Cargo trousers',[(-.46,.069,.066),(-.415,.08,.082),(-.362,.083,.088),(-.344,.093,.089),(-.308,.086,.084),(-.261,.093,.103),(-.17,.101,.113),(-.095,.108,.126),(-.02,.101,.118),(.055,.092,.098)],moss,14,9,.138)
    band('Thigh webbing',0,-.149,0,.114,.042,.129,boot);band('Lower wrap',0,-.29,0,.105,.031,.115,boot)
    for y in (-.165,-.134):band('Binding',0,y,0,.115,.003,.13,0x817a61)
    box('Thigh latch',s*.037,-.146,-.124,.046,.031,.019,edge,.003)
    box('Thigh latch recess',s*.037,-.146,-.135,.028,.014,.006,ink)
    box('ID patch',s*.135,-.206,0,.011,.032,.078,ink,.003)
    for j in range(3):box('Team',s*.142,-.205,.016*(j-1),.006,.018,.008,brass)
    stitches((s*.141,-.166,-.06),(s*.141,-.166,.06),8)
    box('Cargo pocket',s*.098,-.213,0,.067,.171,.145,olive,.012)
    box('Cover',s*.131,-.167,0,.017,.058,.149,web,.005)
    for z in (-.04,.04):box('Strap',s*.137,-.224,z,.008,.111,.021,dark,.003)
    part(label+'shin',(.108*s,.498,0))
    loft('Field trouser',[(-.403,.066,.062),(-.362,.071,.082),(-.308,.078,.079),(-.283,.069,.065),(-.255,.082,.084),(-.157,.083,.089),(-.065,.074,.082),(.009,.077,.081),(.051,.061,.054)],olive,12,9,.094)
    for y in [-.067,-.186]:band('Knee strap',0,y,0,.086,.036,.094,boot)
    ball('Knee pad',0,-.023,.079,.075,.104,.038,dark)
    box('Guard',0,-.027,.104,.109,.122,.041,shell,.018)
    for i in range(3):box('Relief',0,-.057+i*.027,.126,.075,.009,.007,ink,.003)
    part(label+'boot',(.108*s,.103,0))
    loft('Leather',[(-.072,.074,.151,0,.064),(-.032,.076,.145,0,.064),(.004,.071,.129,0,.052),(.056,.063,.081),(.124,.07,.072)],0x413e36,14,8,.02,.66)
    loft('Tread',[(-.103,.073,.15,0,.065),(-.067,.077,.155,0,.065)],boot,14,8,0,.61)
    band('Collar',0,.127,0,.08,.04,.084,ink)
    for k in range(5):box('Lace',0,.021+k*.018,.104-.009*k,.093,.01,.011,sand,.002,roll=.1*(-1)**k)
    loft('Toe cap',[(-.066,.073,.071,0,.146),(-.017,.071,.065,0,.147),(.003,.056,.047,0,.142)],0x343632,18,8,0,.67)
    band('Gaiter',0,.082,0,.077,.052,.095,0x4c4b3e)
    for j in range(7):
        box('Tread bar',0,-.086,-.051+j*.039,.154,.031,.022,ink,.004)
    for j in range(4):
        for sign in [-1,1]:
            cord('Lace',(-.047*sign,.016+j*.018,.129-j*.011),(.047*sign,.037+j*.018,.122-j*.011),.003,brass,8,5)
    part(label+'upper arm',(.226*s,1.352,0))
    loft('Sleeve',[(-.335,.061,.066),(-.266,.074,.08),(-.224,.071,.079),(-.178,.087,.089),(-.131,.084,.087),(-.058,.094,.105),(.014,.088,.099),(.059,.072,.078),(.082,.045,.052)],olive,14,9,.106)
    band('Armband',0,-.181,0,.092,.056,.101,dark)
    band('Team stripe',0,-.179,0,.093,.018,.102,jade if s==1 else web,4 if s==1 else 8)
    for y in (-.209,-.154):band('Piping',0,y,0,.094,.006,.102,sand)
    ball('Shoulder cap',s*.035,.007,0,.087,.073,.108,web,8,24)
    # Curved reinforced seams stay on the shoulder with the arm pose.
    for lane in (-1,1):
        def stitch_pt(t):
            b=.52*lane
            return (s*(.035+.088*sin(t)),.007+.075*cos(t)*cos(b),.11*cos(t)*sin(b))
        path=[stitch_pt(-.56+1.79*i/14) for i in range(15)]
        piping('Cap binding',path,.0023,0x333c35)
        for j in range(14):
            a=Vector(path[j]);b=Vector(path[j+1])
            cord('Shoulder thread',a*.86+b*.14+Vector((0,.0017,0)),a*.32+b*.68+Vector((0,.0017,0)),.001,0xb2a37d,8,4)
    for j in range(3):
        x0=.019+.026*j
        box('Patch tab',s*x0,.080-(j*j)*.0017,.001,.017,.004,.05,0x565442,.002,roll=-s*(x0-.035)*8)
    for k in range(3):
        box('Shoulder seam',s*.105,-.004,.041*(k-1),.017,.03,.022,boot,.005)
    cord('Seam',(s*.089,-.009,-.049),(s*.071,-.148,-.061),.007,web)
    box('Unit patch',s*.085,-.078,0,.029,.125,.131,dark,.012)
    sleeve_detail(s)
    part(label+'forearm',(.226*s,1.052,0))
    loft('Sleeve',[(-.272,.046,.048),(-.238,.057,.056),(-.211,.058,.067),(-.184,.055,.061),(-.138,.071,.074),(-.058,.079,.084),(.012,.069,.074),(.049,.046,.057)],moss,14,9,.129)
    ball('Elbow pad',0,-.009,-.042,.068,.078,.048,dark)
    band('Pad clamp',0,-.071,0,.086,.024,.086,boot)
    band('Edge',0,-.082,0,.086,.005,.086,sand)
    box('Forearm plate',s*.067,-.14,-.013,.022,.094,.064,web,.008)
    for j in range(4):box('Forearm ribs',s*.082,-.17+j*.019,-.013,.008,.008,.049,dark,.002)
    band('Wrist seal',0,-.233,0,.064,.052,.065,ink)
    box('Tracker',s*.061,-.235,.008,.025,.055,.076,shell,.009)
    box('Monitor bezel',s*.075,-.235,.008,.006,.038,.056,ink,.002,8)
    box('Monitor glass',s*.078,-.235,.008,.0025,.031,.048,0x153437,.001,8)
    for j in range(4):
        h=(.008,.012,.016,.009)[j]
        box('Signal',s*.0794,-.245+h/2,-.007+.007*j,.001,h,.004,0x83d8b2,.0004,4)
    for yy in (-.019,.019):
        for zz in (-.027,.027):
            cord('Monitor | screw',(s*.073,-.235+yy,.008+zz),(s*.078,-.235+yy,.008+zz),.0023,0x82928e,8,7)
    band('Cuff | bound lip',0,-.211,0,.065,.005,.066,0x5e6557,8,19)
    part(label+'glove',(.226*s,.793,0))
    loft('Leather palm',[(-.102,.021,.041,0,.012),(-.085,.033,.054,0,.009),(-.047,.038,.057,0,.006),(-.017,.043,.05),(.023,.049,.051)],0x343938,16,8,.019,.71)
    band('Glove cuff',0,-.009,0,.05,.039,.055,ink)
    band('Edge binding',0,-.021,0,.051,.005,.056,sand)
    box('Back of hand',s*.034,-.057,.003,.017,.054,.087,0x665e47,.007)
    for i in range(4):
        z=-.032+i*.025;dx=(i-1.5)*.0016
        l=(.022,.029,.031,.027)[i]
        a=(s*.019,-.084,z);b=(s*.012,-.084-l,z+dx);c=(-s*.019,-.095-l,z+dx);d=(-s*.041,-.08-l*.59,z)
        cord('Proximal phalanx',a,b,.014,dark,8,9)
        cord('Middle phalanx',b,c,.0135,0x4f5140,8,9)
        cord('Tip pad',c,d,.0125,boot,8,9)
        for joint in [b,c,d]:ball('Rounded seam',*joint,.013,.013,.012,boot,n=8)
        box('Knuckle cap',s*.035,-.081,z,.017,.025,.023,ink,.005)
        box('Knuckle welt',s*.044,-.079,z,.003,.01,.015,web,.001)
        box('Protective rib',s*.044,-.054,z,.006,.024,.013,dark,.002)
    cord('Thumb',(-s*.014,-.031,.038),(-s*.048,-.048,.063),.021,web)
    cord('Thumb tip',(-s*.048,-.048,.063),(-s*.064,-.071,.054),.017,dark)
    ball('Thumb cap',-s*.064,-.071,.054,.016,.018,.017,boot,n=9)
# The folded storm hood sits on the collar and shifts with the shoulders.
part('15 Storm hood',(0,1.41,-.112))
loft('Hood folds',[(-.116,.113,.066,0,-.098),(-.077,.151,.08,0,-.096),(-.042,.173,.098,0,-.081),(-.023,.171,.081,0,-.068),(.012,.19,.109,0,-.05),(.02,.171,.096,0,-.045),(.047,.184,.113,0,-.042),(.073,.148,.092,0,-.028),(.098,.122,.073,0,-.011)],olive,24,9,.09)
for s in (-1,1):
    cord('Hood drawcord',(s*.115,.046,-.114),(s*.071,-.014,-.174),.006,boot)
    cord('Hood drawcord',(s*.071,-.014,-.174),(0,-.066,-.186),.006,boot)
    box('Fabric tag',s*.15,.025,-.101,.027,.019,.012,brass,.003)
with open(os.path.join(folder,'groom.py'),encoding='utf-8-sig') as fp:
    exec(compile(fp.read(),'groom.py','exec'))
with open(os.path.join(folder,'anatomy.py'),encoding='utf-8-sig') as fp:
    exec(compile(fp.read(),'anatomy.py','exec'))
with open(os.path.join(folder,'faces.py'),encoding='utf-8-sig') as fp:
    exec(compile(fp.read(),'faces.py','exec'))
with open(os.path.join(folder,'rainfly.py'),encoding='utf-8-sig') as fp:
    exec(compile(fp.read(),'rainfly.py','exec'))
with open(os.path.join(folder,'tailor.py'),encoding='utf-8-sig') as fp:
    exec(compile(fp.read(),'tailor.py','exec'))
bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get()
# Short-range ambient occlusion is evaluated in joint space. This avoids
# baking a T-pose arm shadow onto the jacket when an elbow moves.
def bake(items):
    def expression_tag(name):
        if name in ('Sclera','Lashes','Lid'):return 32
        if name in ('Brow','Brow hair'):return 64
        if name in ('Upper lip','Lower lip','Mouth'):return 96
        if name in ('Iris','Pupil','Eye light'):return 128
        if name=='Lid fan':return 160
        return 0
    vs=[];normals=[];faces=[];info=[];strand=[];skin_colors={}
    for ob,c,m,smooth in items:
        obj=ob.evaluated_get(dg);me=obj.to_mesh();me.calc_loop_triangles()
        base=len(vs)

        vs.extend(v.co.copy() for v in me.vertices)
        normals.extend(v.normal.copy() for v in me.vertices)
        coords=labial_uv.get(ob.name) if m in (112,113,114) else groom_uv.get(ob.name)
        strand.extend(coords if coords is not None else [(.5,.5)]*len(me.vertices))
        if ob.name in dermis:
            assert len(dermis[ob.name])==len(me.vertices)
            for j,ratio in enumerate(dermis[ob.name]):
                if ratio!=(1,1,1):skin_colors[base+j]=ratio
        for t in me.loop_triangles:
            faces.append(tuple(base+i for i in t.vertices))
            info.append((c,m,smooth,t.normal.copy(),expression_tag(ob.name.split('.')[0])))
        obj.to_mesh_clear()
    tree=BVHTree.FromPolygons(vs,faces,all_triangles=True)
    hemi=[]
    for j in range(12):
        t=j*2.399963;z=(j+.5)/12;r=math.sqrt(1-z*z)
        hemi.append((cos(t)*r,sin(t)*r,z))
    def occlusion(p,n):
        tangent=n.orthogonal().normalized()
        side=n.cross(tangent);o=p+n*.0017
        strength=0
        for x,y,z in hemi:
            hit=tree.ray_cast(o,tangent*x+side*y+n*z,.057)[3]
            if hit!=None:strength+=1-hit/.057
        return 1-.55*strength/len(hemi)
    ao=[occlusion(p,n) for p,n in zip(vs,normals)]
    buf=bytearray()
    for tri,(c,m,smooth,normal,tag) in zip(faces,info):
        for i in tri:
            n=normals[i] if smooth else normal;p=vs[i]
            value=ao[i] if m not in (4,10) else 1.
            if m in (112,113,114):value=.62+.38*value
            if m==18:
                value=.37+.63*value
                if c in (0xb8825f,0xd29b78,0x915f42,0xcd9875):
                    # Broken stubble gradient follows the jaw rather than floating in front of it.
                    x,y,z=abs(p.x)*1000,p.z*1000,p.y*1000
                    extent=41+68*min(1,x/87)**2.5
                    beard=min(1,max(0,(extent-y+9)/18))*min(1,max(0,(z-13)/39))*min(1,max(0,(y+1)/19))
                    value*=1-{0xb8825f:.39,0xd29b78:.255,0x915f42:.21,0xcd9875:.31}[c]*beard*(.92+.16*cos(y*23+x*13))
                    value*=1-.123*math.exp(-((x-40)/28)**2-((y-132)/13)**2)
                    value*=1-.064*math.exp(-((x-64)/19)**2-((y-79)/22)**2)
                    value*=1-.051*math.exp(-((x-34)/33)**2-((y-170)/18)**2)
            if tag==128 and m==8:value=.28*value+.72
            if m in (201,202,216):value=.66*value+.34
            if m==9:
                a,b,d=p.x,p.y,p.z
                cam=sin(36*a+2*sin(d*31)+b*21)+.77*cos(d*64+b*43)+.48*sin(a*133-b*65+d*122)
                value*=.82 if cam<-.55 else (1.23 if cam>.67 else .99)
            tint=(1,1,1)
            if m==18 and c in (0xb8825f,0xd29b78,0x915f42,0xcd9875):
                cheek=math.exp(-((x-56)/24)**2-((y-104)/16)**2)*min(1,max(0,z/67))
                tint=(1+.021*cheek,1-.021*cheek,1-.023*cheek)
                value*=1+.016*sin(y*1.31+p.x*513)*cos(p.x*813+z)
            if i in skin_colors:tint=tuple(a*b for a,b in zip(tint,skin_colors[i]))
            color=sum(int(min(255,((c>>shift)&255)*value*k))<<shift for shift,k in zip([16,8,0],tint))
            attribute=m+tag
            if m==18 and c in (0xb8825f,0xd29b78,0x915f42,0xcd9875):attribute=203
            if m in (201,202,216):
                # Losslessly store the material and two UNORM8 coordinates in
                # the unused high range of the existing float attribute.
                u,v=strand[i]
                attribute=1048576+(m-201)*65536+round(v*255)*256+round(u*255)
            if m in (112,113,114):
                # Exact integral packed data below 2^24 in the material float.
                u,v=strand[i]
                attribute=2097152+(114-m)*65536+round(v*255)*256+round(u*255)
            buf.extend(struct.pack('<6fif',p.x,p.z,p.y,n.x,n.z,n.y,color,attribute))
    return buf
count=0
with open(os.path.join(folder,'operator.bin'),'wb') as f:
    for items in parts:
        buf=bake(items)
        f.write(struct.pack('<i',len(buf)//32));f.write(buf);count+=len(buf)//96
print('Character groups:',len(parts),'triangles:',count)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(folder,'Operator.blend'),compress=True)
