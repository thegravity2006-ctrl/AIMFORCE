"""Tailored kit, component groups 23 to 32. Parent frames match the original jacket and head."""
assert len(parts)==22
for i,name in enumerate(('Carrier','Front rig','Backpack','Shared harness','Visor helmet')):
    part('%02d %s'%(i+23,name),(0,1.445,.028) if i==4 else (0,.93,0))
    for obj,colour,material,smooth in layers[i]:
        obj.parent=root
        group.append((obj,colour,material,smooth))
# Jacket details exposed when the outer vest is removed.
part('28 Shell | zip and slanted breast pockets',(0,.93,0))
piping('Placket',[(0,.101,.119),(0,.223,.125),(0,.332,.143),(0,.434,.14),(0,.507,.111)],.009,boot)
for j in range(19):
    t=j/18
    z=.126+.024*sin(t*pi*.843)
    box('Zip tooth',0,.149+t*.282,z,.013,.004,.006,brass,.001)
box('Jacket pull',0,.418,.155,.011,.043,.005,ink,.002,roll=.12)
for s in (-1,1):
    box('Jacket pocket',s*.085,.327,.127,.116,.125,.021,0x535e50,.009,roll=s*.081)
    box('Flap',s*.085,.371,.141,.121,.046,.012,0x626961,.004,roll=s*.081)
    box('Tab',s*.086,.355,.147,.027,.026,.006,web,.003)
    cord('Stud',(s*.086,.357,.15),(s*.086,.357,.154),.005,boot)
    stitches((s*.033,.276,.14),(s*.135,.284,.14),9,0xaca18b,.00095)
    piping('Side pleat',[(s*.125,.181,.093),(s*.154,.269,.092),(s*.183,.396,.081)],.003,0x394137)
    piping('Jacket yoke',[(0,.401,-.142),(s*.106,.408,-.126),(s*.166,.432,-.089)],.004,0x303936)
    piping('Back dart',[(s*.097,.109,-.094),(s*.128,.279,-.111),(s*.165,.422,-.087)],.003,0x343f33)
    for j in range(8):
        a=j*.011
        box('Jacket binding',s*(a+.011),.414,-.142+a*.123,.006,.002,.002,0x93987d)
# Harness backing, present even when a pack is equipped without a vest.
for s in (-1,1):
    path=[(s*.15,.51,-.085),(s*.146,.434,-.134),(s*.141,.313,-.129),(s*.172,.196,-.066),(s*.178,.199,.053),(s*.131,.336,.148)]
    for k in range(len(path)-1):
        cord('Returning strap',path[k],path[k+1],.017,web,8,8)
    for ob in list(group[-5:]):
        ob[0].parent=parts[25][0][0].parent
        parts[25].append(ob)
    del group[-5:]
part('29 Expedition | cargo wings',(0,.93,0))
for s in (-1,1):
    pocket(s*.166,.208,-.317,.079,.176,.091,0x686451)
    for j in range(2):
        box('Wing tie',s*.165,.168+.091*j,-.368,.083,.014,.009,boot,.003)
        box('Wing clasp',s*.163,.168+.091*j,-.374,.023,.021,.009,brass,.002)
    cord('Tie down',(s*.168,.276,-.365),(s*.14,.342,-.345),.004,0xa29c73)
    piping('Wing edging',[(s*.208,.133,-.344),(s*.208,.248,-.344),(s*.197,.288,-.311)],.005,boot)
part('30 Field vest | segmented sides',(0,.93,0))
for s in (-1,1):
    for j in range(3):
        box('Rib guard',s*(.175+j*.008),.163+j*.052,.005,.038,.047,.206,0x434b49,.007)
        box('Rib flange',s*(.193+j*.008),.171+j*.052,.008,.008,.009,.174,edge,.002)
    box('Mantle',s*.154,.487,-.046,.087,.054,.196,shell,.014)
    for j in range(3):box('Mantle trim',s*.155,.516,-.092+j*.042,.075,.007,.011,brass,.002)
part('31 Chest rig | field organisers',(0,.93,0))
for s in (-1,1):
    pocket(s*.158,.199,.139,.067,.121,.079,0x7b7864)
    cord('Tether',(s*.111,.282,.223),(s*.179,.251,.187),.004,0xb6a684)
    box('Card sleeve',s*.067,.319,.185,.086,.047,.016,dark,.003)
    box('ID tape',s*.067,.321,.196,.069,.03,.009,0xad9d70,.002)
    for k in range(6):box('ID stitch',s*(.048+.007*k),.321,.203,.002,.017,.004,boot)
part('32 Ridge | reflective overband',(0,1.445,.028))
for s in (-1,1):
    piping('Crown binding',[(s*.111,.24,-.084),(s*.097,.287,-.061),(s*.068,.318,-.024),(s*.042,.327,.06)],.009,0x8d8769)
    box('Side tab',s*.143,.238,.026,.009,.039,.089,0x677267,.003)
    for j in range(3):box('Side reflector',s*.15,.24,.008+j*.017,.008,.017,.009,0xb0c9bb,.001)
box('Back tape',0,.263,-.149,.086,.023,.012,0x646f5a,.003)
for j in range(3):box('Altitude stripes',-.026+j*.026,.263,-.158,.011,.014,.006,0xc6d1b1,.001)
assert all(len(layer)>0 for layer in parts)

