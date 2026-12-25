# Run in a background Blender process on the archived empty scene.
from pathlib import Path
base=Path.cwd().parent/'20261224_Wash'
exec((base/'common.py').read_text(encoding='utf-8-sig'))
s.name="Closing"
blue=material('Hall blue',(.026,.24,.55))
red=material('Kitchen coral',(.74,.065,.025))
orange=material('Amber',(.97,.31,.022))
fiber=material('Yarn',(.61,.63,.56),0,.86)
def part(name,x=0,y=0,z=0):
    global p
    group(name+' components')
    p=link(name,None,(x,y,z))
def B(name,x,y,z,w,d,h,m=steel,b=1.5):return box(name,(x,y,z),(w,d,h),m,b,p)
def R(a,b,r,m=steel):return rod('Spindle',a,b,r,m,p,.35,16)
def T(pts,r,m=polish):return tube('Bent bar',pts,r,m,p)
def L(rings,m=steel,cap=False,sheet=0):return loft('Spun',rings,m,cap,0,p,sheet=sheet)
def holes(x,y,z,n,k,d,vertical=False):
    vs=[];fs=[]
    for i in range(n):
        for j in range(k):
            a=x+(i-(n-1)/2)*d
            b=(z if vertical else y)+(j-(k-1)/2)*d
            q=len(vs)
            for f in [0,1]:
                for u in range(12):
                    c=cos((u+.5)*pi/6);h=sin((u+.5)*pi/6)
                    r=d*(.31 if f else .5/max(abs(c),abs(h)))
                    vs.append((a+c*r,y,b+h*r) if vertical else (a+c*r,b+h*r,z))
            for u in range(12):fs.append([q+u,q+(u+1)%12,q+12+(u+1)%12,q+12+u])
    mesh("Punched plate",vs,fs,steel,par=p)
part('Kettle')
B('Cabinet',0,0,472,698,664,480,steel,6)
for x in [-323,323]:
    for y in [-305,305]:
        B('Leg',x,y,118,40,40,212)
        R((x,y,0),(x,y,20),16,dark)
    B('Rim',x,0,780,54,674,140)
B('Rear splash',0,337,986,699,9,324)
for y,d in [(-319,36),(0,26),(319,36)]:B('Join',0,y,780,592,d,140)
for y in [-157,157]:
    B('Well base',0,y,713,592,288,3)
    for x in [-292,292]:B('Wall',x,y,782,8,288,136)
R((0,-332,696),(0,-345,696),23,polish)
R((0,-345,696),(0,-347,696),18,blue)
B('Power',0,-348,700,3,1,12,white,.3)
for x in [-145,145]:
    R((x,-330,314),(x,-385,314),22,polish)
    R((x,-377,314),(x,-377,275),14)
    R((x,190,0),(x,190,234),19,pipe)
L([ring(r,z) for r,z in [(1,1),(114,1),(127,208),(130,213),(126,216),(123,211),(112,4),(1,4)]])
for i,x in enumerate([-161,161]):
    part(['Rear panel','Front panel'][i],x,-334,697)
    B('Escutcheon',0,0,0,214,8,62,polish)
    B('Control glass',0,-5,0,207,4,55,dark)
    for a in [-86,33,59,85]:B('Membrane',a,-8,-8,20,3,17,red if a<0 else orange)
    for a in [33,59,85]:B('Mark',a,-10,-8,10,1,2,white,.3)
    B('Plus',59,-10,-8,2,1,10,white,.25)
    part(['Rear valve','Front valve'][i],[-145,145][i],-399,314)
    R((0,20,0),(0,-6,0),12)
    B('Lever',0,-6,25,15,12,68,polish)
    B('Lever grip',0,-6,50,17,14,36,dark)
    part(['Rear cover','Front cover'][i],0,[157,-157][i],854)
    B('Lift off cover',0,0,0,610,303,7,steel,3)
    B('Strap',0,0,37,124,24,4,polish)
    for a in [-60,60]:B('Stand off',a,0,20,4,24,35,polish)
part('Fill tap',325,-26,850)
R((0,0,0),(0,0,60),16,polish)
T([(0,0,55),(0,0,153)]+[(-70+70*cos(i*pi/24),-60+60*cos(i*pi/24),153+80*sin(i*pi/24)) for i in range(25)]+[(-140,-120,133)],9)
B('Mixer',17,0,67,7,25,75)
part('Rest',0,-55,846)
holes(0,0,-51,56,7,10)
for y in [-35,35]:
    holes(0,y,-26,56,5,10,True)
    B('Lip',0,y,-2,602,4,4)
for x in [-281,281]:B('End',x,0,-26,2,70,50)
part('Dipper',-80,-55,884)
L([ring(r,z) for r,z in [(1,-35),(35,-35),(37,-31),(37,35),(36,36),(35,35),(35,-32),(1,-32)]],polish)
T([(0,-35,12),(-130,-341,39)],7)
T([(-107,-284,34),(-111,-300,14),(-115,-320,14)],2)
part('Spice mesh',980,0,0)
for z in [2,65]:L([ring(68,z-2),ring(68,z+2)],polish,sheet=2)
for i in range(80):
    a=i*pi/40
    T([(67*cos(a),67*sin(a),h) for h in [3,64]],.65)
for z in range(6,65,5):L([ring(67,z),ring(67,z+1.2)],steel)
R((0,0,0),(0,0,2),67)
part('Mesh cap',980,0,68)
R((0,0,-1),(0,0,1),68,dark)
for i in range(-63,64,4):
    d=(65**2-i**2)**.5
    B('Weft',0,i,1.4,2*d,1,1,steel,0)
    B('Warp',i,0,1.4,1,2*d,1,steel,0)
L([ring(68,-1),ring(68,4)],polish,sheet=3)
T([(-9,0,2),(-9,0,12),(9,0,12),(9,0,2)],2)
part('Spider',1000,350,0)
for i in range(1,11):
    L([ring(i*10, .004*i*i*100+h) for h in [0,2]],polish,sheet=2)
for i in range(16):
    T([(j*cos(i*pi/8),j*sin(i*pi/8),.004*j*j) for j in range(0,101,10)],1.1)
T([(0,-90,32),(0,-130,81),(0,-410,177)],7)
R((0,-297,138),(0,-424,182),10,dark)
part('Grate',1100,800,0)
B('Gully',0,0,-5,186,499,8,dark)
holes(0,0,0,10,30,16)
for x in [-86,86]: B('Rail',x,0,-1,12,499,4)
for y in [-244,244]:B('Joint',0,y,-1,161,9,4)
part('Poached hen',970,-210,70)
skin=material('Chicken skin',(.85,.53,.205),.02,.45)
joint=material('Joint',(.86,.725,.446))
def oval(x,y,z,a,b,c,angle=0,m=skin,tilt=0):
    o=L([[(a*cos(i*pi/12)*sin(j*pi/16),b*sin(i*pi/12)*sin(j*pi/16),-c*cos(j*pi/16)) for i in range(24)] for j in range(17)],m)
    o.location=mm((x,y,z))
    o.rotation_euler=(radians(tilt),0,radians(angle))
oval(0,10,-1,49,70,43)
oval(0,19,14,45,55,37)
for i in [-1,1]:
    oval(i*37,-23,-3,24,33,29,i*9)
    oval(i*26,-52,13,14,34,15,-i*29,tilt=-22)
    oval(i*11,-78,23,8,10,9,m=joint)
    oval(i*47,29,1,12,30,17,i*7)
    oval(i*50,23,14,8,25,9,-i*12)
    oval(i*40,9,23,7,20,6,-i*38)
part('Pigtail',1150,-210,70)
for i in range(16):
    a=i*10
    if i%2:T([(a+6*cos(j*pi/8),3.6*sin(j*pi/8),0) for j in range(17)],1)
    else:T([(a+6*cos(j*pi/8),0,3.6*sin(j*pi/8)) for j in range(17)],1)
bpy.ops.wm.save_as_mainfile(filepath=str(Path.cwd()/'01_Kettle.blend'),compress=True)

for j,(name,m) in enumerate([('Hall mop',blue),('Galley mop',red),('Broom',orange),('Pan',dry)]):
    part(name,1600+305*j,0,0)
    y=55 if j==3 else 0
    R((0,y,31),(0,y,1200),10,polish)
    R((0,y,1030),(0,y,1210),13,m)
    R((0,y,26),(0,y,115),15,m)
    T([(-8,y,1210),(-10,y,1230),(10,y,1230),(8,y,1210)],4,m)
    if j<2:
        B('Swivel',0,0,35,200,70,25,m,6)
        for i in range(43):
            x=(i-21)*5
            for k in [-1,1]:
                T([(x,23*k,29),(x+4,37*k,11),(x*1.17,(58+7*sin(i))*k,6)],4,fiber)
    if j==2:
        B('Stock',0,0,95,220,43,35,orange,6)
        for i in range(-23,24):
            B('Bristles',i*5,0,42,4,37,82,dry,1).rotation_euler.y=-i*.009
    if j==3:
        B('Tray',0,-20,4,264,170,6,dry)
        B('Back',0,63,31,264,5,58,dry)
        for i in [-129,129]:B('Wing',i,-15,26,5,155,46,dry)
part('Wringer',1800,550,0)
L([rect(w,d,h,40) for w,d,h in [(300,340,30),(340,400,300),(345,405,309),(336,395,312),(328,389,300),(290,330,36)]],blue,True)
for x in [-120,120]:
    for y in [-133,133]:R((x-9,y,22),(x+9,y,22),22,dark)
B('Water',0,0,179,300,326,4,wet)
for x in [-146,146]:
    B('Cheek',x,103,315,11,146,103,orange)
    T([(x,-35,249),(x,-188,333),(0,-188,333)],5)
R((-144,144,324),(144,144,324),24,pipe)
part('Press',1800,550,0)
R((-142,56,324),(142,56,324),24,white)
T([(134,56,324),(134,119,435),(134,70,502)],8)
R((134,70,502),(134,36,547),11,orange)
for j,m in enumerate([blue,red]):
    part(['Dining rag','Sink rag'][j],2250,550+190*j,0)
    for z in [3,9,15]:B('Fold',0,0,z,153,101,6,m,2.9)
    for x in [53,59]:B('Stripe',x,0,18,3,99,1,white,.3)
part('Reel',1500,1100,1050)
B('Mount',0,0,98,220,9,140)
T([(0,-5,108),(0,-132,108),(0,-132,163)],12)
for i in [-1,1]:B('Saddle',i*39,-69,101,106,124,6).rotation_euler.y=i*.26
R((-250,0,-50),(-250,-87,-50),18)
R((-250,-80,-50),(-250,-80,-130),13)
R((-250,-80,-23),(-250,-80,31),8)
B('Handle',-250,-80,33,84,14,12,blue)
part('Coil',1500,1100,1050)
T([(-250,-80,-130),(-250,-80,-191),(-172,-23,-202)]+[(168*sin(a),-22-i*.31,168*cos(a)-45) for i in range(321) for a in [(i/32-1)*pi]]+[(180,-113,-226),(214,-113,-192)],10,blue)
part('Jet',1714,987,858)
R((0,0,0),(0,0,150),14,polish)
R((0,0,16),(0,0,100),17,dry)
R((0,0,130),(0,0,164),19,blue)
T([(0,-14,103),(0,-40,85),(0,-30,28)],4)
bpy.ops.wm.save_as_mainfile(filepath=str(Path.cwd()/'02_Closing.blend'),compress=True)
exec((base/'export.py').read_text(encoding='utf-8-sig').replace('ServiceBar.wash','Closing.wash'))

# Regroup the two bins from our last scullery revision so they can slide out separately.
bpy.ops.wm.open_mainfile(filepath=str(base/'02_Wash.blend'))
s=bpy.context.scene
assert s.name=='Washroom'
for key,y in [('Solids bin',128),('Liquid bin',-128)]:
    o=bpy.data.objects[key]
    par=bpy.data.objects.new('Cart '+key,None)
    o.users_collection[0].objects.link(par)
    par.location=(.601,y*.001,0)
    for child in list(s.objects):
        if child==o or (child.name.startswith('Moulded grip') and abs(child.location.y-y*.001)<.01):
            child.parent=par
            child.location-=par.location
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(Path.cwd()/'03_Carts.blend'),compress=True)
exec((base/'export.py').read_text(encoding='utf-8-sig'))
