"""Kestrel | removable weather skin. Local coordinates match the torso group."""
part("22 Rain fly | elastic hem and taped seams",(0,.93,0))
# Rows are height, half width, forward and rear distances from the spine.
# The opening stays above the left radio, the rolled bedroll remains exposed.
profile=[
 (.094,.139,.224,.353),(.103,.154,.218,.377),(.119,.157,.206,.382),
 (.132,.161,.199,.385),(.149,.164,.198,.389),(.186,.165,.198,.391),
 (.218,.163,.199,.394),(.254,.168,.202,.396),(.283,.167,.207,.406),
 (.311,.168,.204,.407),(.353,.166,.205,.408),(.392,.165,.206,.405),
 (.414,.165,.203,.401),(.439,.163,.201,.379),(.457,.155,.186,.345),
 (.479,.152,.161,.321),(.504,.131,.154,.303),(.521,.122,.159,.278),
 (.531,.093,.171,.236),(.534,.052,.174,.204)]
tide=0x284b59
seal=0x112a33
pale=0x98c7c5
flare=0xe18936
def edgePoint(row,a,inflate=0):
    y,w,near,far=profile[row]
    def curve(x):return math.copysign(abs(x)**.405,x)
    u=curve(cos(a));v=curve(sin(a))
    crease=.0029*sin(a*13+y*46)+.0021*sin(a*19-y*21)+.0014*cos(y*153-4*a)
    tail=(.006*math.sin(a*11)+.0023*sin(a*21))*(1-row/(len(profile)-1))**6
    x=u*(w+inflate+crease)
    z=-(far+near)*.5-v*((far-near)*.5+inflate+crease+tail)
    return (x,y+.003*math.sin(a*3+y*13),z)
steps=56
def ringShell(start,stop,amount,title,colour,material=207,closed=False):
    verts=[];faces=[]
    for j in range(start,stop+1):
        for k in range(steps):
            a=k*2*pi/steps
            verts.append(edgePoint(j,a,amount))
            if j==start:continue
            i=(j-start-1)*steps+k
            q=(j-start-1)*steps+(k+1)%steps
            faces.append((i,i+steps,q+steps,q))
    if closed:faces.append(tuple(reversed(range(len(verts)-steps,len(verts)))))
    item(title,verts,faces,colour,material,0,True)
ringShell(0,len(profile)-1,0,'Coated shell',tide,closed=True)
ringShell(0,1,.0028,'Gathered skirt',seal)
ringShell(2,3,.0025,'Elastic tape',0x527378)
ringShell(11,13,.0022,'Upper yoke',flare)
for row in (1,11,13):
    path=[edgePoint(row,k*2*pi/steps,.003) for k in range(steps+1)]
    piping('Sealed seam',path,.00175,seal,207)
for s in (-1,1):
    angle=pi/2+s*.637
    piping("Bound edge",[edgePoint(i,angle,.003) for i in range(1,len(profile)-2)],.0027,seal,207)
    piping("Reflective cord",[edgePoint(i,angle,.004) for i in range(3,11)],.00145,pale,208)
    for i in range(3,10):
        a=Vector(edgePoint(i,angle+s*.089,.003))
        b=Vector(edgePoint(i+1,angle+s*.089,.003))
        stitches(a,b,3,0x8db4b4,.001)
# A shallow rubber ID panel with a mountain emblem sewn through the storm flap.
box("Badge surround",0,.343,-.414,.162,.079,.012,seal,.005,207)
box("Badge face",0,.343,-.420,.143,.064,.006,0x16323b,.002,207)
badge(0,.343,-.426,1.11)
for s in (-1,1):
    for i in range(3):
        box("Hi-viz tick",s*(.095+i*.012),.341,-.413,.007,.036,.006,pale,.001,208,roll=-s*.176)
# V-shaped tension tapes, low-profile buckle, carabiner loops and lanyard.
for s in (-1,1):
    path=[(s*.137,.283,-.389),(s*.103,.257,-.402),(s*.052,.218,-.403),(s*.018,.193,-.402)]
    piping("Binding",path,.009,0x14252b)
    piping("Stitching",[(x,y,z-.0086) for x,y,z in path],.0014,0xa7b9ad)
    box("Tab",s*.13,.283,-.398,.031,.047,.012,ink,.004,roll=-s*.27)
    box("Slider",s*.13,.283,-.405,.026,.017,.009,0x728b88,.002,roll=-s*.27)
    for j in range(3):
        box("Slot",s*.074,.164+.012*j,-.4,.033,.004,.003,seal,.001,207)
box("Bridge",0,.191,-.405,.049,.038,.017,ink,.004)
box("Latch",0,.191,-.415,.033,.018,.007,flare,.002,207)
piping("Lanyard",[(.01,.181,-.409),(.016,.137,-.401),(.009,.114,-.387),(-.015,.132,-.394),(-.009,.179,-.412)],.0025,seal)
box("Tug",.004,.117,-.398,.031,.013,.011,flare,.003,207)

