"""Blender background, in the batch directory on ../20261224_Wash/00_Empty.blend."""
from pathlib import Path
folder=Path(__file__).resolve().parent
exec((folder.parent/'20261224_Wash/common.py').read_text(encoding='utf-8-sig'))
import gzip,struct,array,random,json,sys
out=folder.parents[3]/'Assets/Resources/Procedure'
font=bpy.data.fonts.load('C:/Windows/Fonts/msyh.ttc')
names=[]
s.name="Procedures"
s.render.fps=30
s.frame_end=541
def rgb(key,h,m=0):
    return material(key,tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4)),m)
oak=rgb('Oak','dcaa73',1)
chestnut=rgb('Walnut','855030',1)
milk=rgb('Ceramic','f6f5ea')
jade=rgb('Enamel','106257')
sea=rgb('Green','25a37b')
gold=rgb('Rim','dca551')
navy=rgb('Cuff','183240')
skin=rgb('Hand','e7ae85')
nail=rgb('Nails','f1c9ab')
water=rgb('Water','77bcca')
red=rgb('Tomato','df4020')
green=rgb('Greens','6fba42')
blue=rgb('Blue rag','247fb8')
toast=rgb('Weave','eddbb6')
soup=rgb('Stock','de7820')
noodle=rgb('Noodles','ffebbb')
stone=rgb('Bench','bdcdc9')
def new(name,z=65,height=510,angle=50):
    global roots,target
    group(name)
    roots=[]
    names.append(name)
    target=(z,height,angle)
    s.frame_set(1)
    random.seed(8)
    root('Set')
def root(label,pos=(0,0,0)):
    global p
    p=link(label,None,pos)
    roots.append(p)
    return p
def B(x,y,z,w,d,h,m=steel,b=2):
    return box('Edge',(x,y,z),(w,d,h),m,b,p)
def R(a,b,r,m=steel):
    return rod('Bar',a,b,r,m,p,min(.6,r/3),20)
def E(x,y,z,w,d,h,m=milk,tilt=0):
    a=loft('Oval',[ring(max(.001,cos(i*pi/14)),sin(i*pi/14),n=22) for i in range(-7,8)],m,True,0,p,(x,y,z))
    a.scale=(w,d,h)
    a.rotation_euler.z=radians(tilt)
    return a
def wire(points,r,m):return tube('Wire',points,r,m,p)
def roundbar(x,y,z,r,d,m):return wire([(x+r*cos(i*pi/32),y+r*sin(i*pi/32),z) for i in range(65)],d,m)
def word(txt,x,y,z,size,m=navy):
    # Keep editable text here. Export the evaluated outlines without the font file.
    data=bpy.data.curves.new('Sign','FONT')
    data.font=font
    data.body=txt
    data.align_x='CENTER'
    data.align_y='CENTER'
    data.size=size/1000
    data.materials.append(m)
    return link('Legend',data,(x,y,z),p)
def pose(t,x,y,z,rx=0,ry=0,rz=0,sx=1,sy=1,sz=1):
    p.location=mm((x,y,z))
    p.rotation_euler=tuple(map(radians,(rx,ry,rz)))
    p.scale=(sx,sy,sz)
    for key in ('location','rotation_euler','scale'):
        p.keyframe_insert(data_path=key,frame=round(t*30)+1)
def track(*keys):
    for k in keys:pose(*k)
def table():
    for i in range(-3,4):B(0,i*164,-19,1850,163.8,38,oak,1.4)
def number(x=289,y=139):
    B(x,y,2,176,100,4,jade)
    B(x+36,y,4.5,83,84,1,milk,.3)
    word('08',x-43,y+8,4.3,52,milk)
    word('桌号',x-42,y-26,4.4,18,milk)
    # Non-scannable tabletop illustration.
    for i in range(11):
        for j in range(11):
            if random.random()<.48:B(x+36+(i-5)*6,y+(j-5)*6,5.3,6,6,.6,navy,0)
def dish(r,h,food=False):
    loft('Porcelain',[ring(rad,z,n=64) for rad,z in [(1,0),(r*.47,0),(r*.49,6),(r*.7,h*.32),(r*.88,h*.62),(r,h-2),(r,h),(r-5,h),(r*.84,h*.64),(r*.65,h*.37),(r*.43,10),(1,10)]],milk,True,0,p)
    roundbar(0,0,h-1,r-1,1.5,jade)
    roundbar(0,0,h-6,r-5,1,gold)
    if not food:return
    R((0,0,53),(0,0,h-13),r*.79,soup)
    for i in range(12):
        a=i*.52
        wire([(17*cos(a)+46*cos(j*.15+a),17*sin(a)+44*sin(j*.15+a),h-10+4*sin(j*.3+a)) for j in range(41)],2,noodle)
    for a in [-1,0,1]:
        E(-47,a*26,h-3,25,15,9,red,a*12)
        E(40,24*a,h,37,13,9,green,20*a)
        E(8+19*a,-38,h,14,16,14,milk)
    for i in range(21):
        x=random.uniform(-50,50)
        y=random.uniform(-40,40)
        R((x,y,h+8),(x,y,h+11),3,sea)
def spoon():
    loft('Spoon',[[(21*x,30*y-57,z) for x,y,_ in ring(r,z)] for r,z in [(.1,0),(.55,.9),(.97,12),(1,15),(.92,15),(.49,3),(.05,2)]],milk,True,0,p)
    R((0,-30,13),(0,77,6),6,milk)
    E(0,69,6,9,17,5,milk)
def sticks():
    for i in (-6,6):
        R((i,-107,4),(i,104,4),4,chestnut)
        R((i,83,4),(i,99,4),4.3,jade)
        R((i,80,4),(i,83,4),4.3,gold)
def hand(x,y,z,tap=False,up=False):
    # Palm, metacarpals and three tapered segments per finger in first-person view.
    sign=-1 if up else 1
    E(x,y,z,44,60,19,skin)
    R((x,y-32,z),(x+12,y-101,z+37),27,skin)
    R((x+9,y-83,z+32),(x+105,y-926,z+208),38,navy)
    R((x+10,y-87,z+34),(x+11,y-94,z+37),39,jade)
    for j,h in enumerate([70,78,72,55]):
        a=x-28+18*j
        b=y+31
        points=[(a,b,z)]
        for k in (1,2,3):
            cur=tap and j!=0
            points.append((a+(j-1.5)*k*1.6,b+h*([0,.39,.46,.36][k] if cur else k/3),z+sign*([0,-7,-24,-38][k] if cur else -k*k*(4.4 if tap else 1))))
        for k in range(3):
            R(points[k],points[k+1],8-k*.55,skin)
            E(*points[k+1],8-k*.55,8-k*.55,8-k*.55,skin)
        if not up and not cur:
            a,b,c=points[3]
            E(a,b-3,c+5,5,6,2,nail)
    for a,b in [((-31,0),(-53,21)),((-53,21),(-59,40))]:
        R((x+a[0],y+a[1],z),(x+b[0],y+b[1],z-6*sign),11,skin)
        E(x+b[0],y+b[1],z-6*sign,11,11,10,skin)
def tray(x,y,z,w,d,h,m):
    loft('Lip',[rect(a,b,c,10,x,y) for a,b,c in [(w-14,d-14,z),(w,d,z+h),(w-7,d-7,z+h),(w-20,d-20,z+4)]],m,True,1,p)
def export():
    s.frame_set(1)
    bpy.context.view_layer.update()
    deps=bpy.context.evaluated_depsgraph_get()
    packets=[]
    for a in roots:
        points=bytearray()
        tris=array.array('I')
        seen={}
        inv=a.matrix_world.inverted()
        for o in a.children:
            obj=o.evaluated_get(deps)
            mat=inv@obj.matrix_world
            normal=mat.to_3x3().inverted_safe().transposed()
            mesh=obj.to_mesh()
            mesh.calc_loop_triangles()
            surface=mesh.materials[0]
            color=tuple(round(max(0,min(v,1))*255) for v in (*surface.diffuse_color[:3],surface.metallic))
            ns=mesh.corner_normals
            for t in mesh.loop_triangles:
                for i in reversed(t.loops):
                    x,y,z=mat@mesh.vertices[mesh.loops[i].vertex_index].co
                    u,v,w=(normal@ns[i].vector).normalized()
                    record=struct.pack('<6f4B',x,z,y,u,w,v,*color)
                    if record not in seen:
                        seen[record]=len(seen)
                        points.extend(record)
                    tris.append(seen[record])
            obj.to_mesh_clear()
        assert len(points)>0,a.name
        packets.append((a,points,tris,[]))
    for f in range(1,542):
        s.frame_set(f)
        for a,_,_,frames in packets:
            if len(frames) and not a.animation_data:continue
            x,y,z=a.location
            q=a.rotation_euler.to_quaternion()
            u,v,w=a.scale
            frames.append((x,z,y,-q.x,-q.z,-q.y,q.w,u,w,v))
    with gzip.GzipFile(str(out/(names[-1]+'.pgdemo')),'wb',mtime=0) as file:
        file.write(struct.pack('<I3f',len(packets),*target))
        for a,points,tris,frames in packets:
            key=a.name.encode()
            file.write(struct.pack('<B',len(key))+key+struct.pack('<II',len(points)//28,len(tris)))
            file.write(points)
            file.write(tris.tobytes())
            file.write(struct.pack('<I',len(frames)))
            for line in zip(*frames):file.write(array.array('f',line).tobytes())
    print(names[-1],len(packets),'parts',sum(len(t)//3 for _,_,t,_ in packets),'triangles',flush=True)
    s.frame_set(1)
    col.hide_viewport=True
    col.hide_render=True
def pinch(x,y,z,gap):
    # Thumb and forefinger close around the dry end of the handle.
    E(x,y+45,z+63,40,41,18,skin)
    R((x,y+59,z+63),(x+46,y+208,z+149),27,skin)
    R((x+18,y+118,z+98),(x+96,y+375,z+241),37,navy)
    for sign in (-1,1):
        a=(x+sign*21,y+32,z+61)
        b=(x+sign*28,y+3,z+29)
        c=(x+sign*(gap+9.15),y,z+5)
        R(a,b,10,skin)
        R(b,c,9,skin)
        E(*b,10,10,10,skin)
        E(*c,9,10,10,skin)
    for i in range(3):E(x-15+14*i,y+28,z+43,9,21,12,skin)
def wall():
    for i in range(-5,6):
        for j in range(5):B(144*i,340,j*144-20,142,12,142,milk)
    B(0,339,259,1540,17,12,jade)
def build_front():
    new('Welcome',45,650,39)
    for i in range(5):B(0,110-164*i,-19,1850,163.8,38,oak,1.4)
    B(0,550,-469,1600,1100,52,stone)
    number(191,130)
    for x in [-187,187]:
        B(x,369,37,310,43,80,navy,9)
        B(x,258,-226,328,282,44,chestnut,8)
        B(x,258,-198,321,270,28,navy,10)
        for j in [-132,132]:B(x+j,369,-217,30,32,460,chestnut)
    B(-188,114,1,242,159,2,jade)
    word('欢迎光临',-188,121,2.6,41,milk)
    word('杭州平哥餐饮',-188,74,2.6,20,toast)
    root('Guide')
    hand(0,0,0,up=True)
    track((0,135,-473,75),(1.4,77,-130,102,4,12,40),(3,46,-124,84,4,20,39),
        (5.7,63,-147,95,4,8,43),(7.3,53,-54,125,5,-15,10),(8.7,128,-48,100,4,-17,-16),
        (11.4,139,-48,113,5,-14,-14),(13,175,-19,66,0,5,-8),(15.5,177,-19,63,0,7,-8),(17.7,285,-510,65))
    export()
    new('Place',25,445,62)
    table()
    number(-222,131)
    B(0,-39,1,479,280,2,toast)
    for i in [-1,1]:B(224*i,-39,2.2,3,279,.4,chestnut,0)
    root('Bowl',(-61,-42,2))
    dish(102,77)
    for j,x in enumerate([95,161]):
        delay=6*j
        root(['Spoon','Sticks'][j])
        if j:sticks()
        else:spoon()
        track((0,x+215*j,644,130+delay*30),(6.4+delay,x+215*j,644,130+delay*30),(7.8+delay,x-12,73,105,4,0,5),
            (8.7+delay,x,-41,57),(9.45+delay,x,-41,2.55))
        root('Grip')
        pinch(0,61,5,10 if j else 8.4)
        track((0,x+215*j,644,130+delay*30),(6.4+delay,x+215*j,644,130+delay*30),(7.8+delay,x-12,73,105,4,0,5),
            (8.7+delay,x,-41,57),(9.45+delay,x,-41,2.55),(9.75+delay,x,-41,2.55),
            (10.25+delay,x,-41,42),(11.6+delay,x-163+326*j,616,183))
    export()
    new('Order',20,552,61)
    B(0,0,-70,1400,1170,64,stone)
    B(0,0,-19,654,446,38,dark,16)
    B(0,0,.3,616,405,.6,milk,0)
    B(0,164,1,615,76,1,jade,0)
    word('堂食   /   吧台点餐',-167,164,2,36,milk)
    word('订单  A016',193,164,2,28,milk)
    for label,x,y,w in [('番茄肥牛米线',-129,57,269),('08 桌',71,57,104),('09 桌',204,57,104),('扫码支付',-129,-83,269),('确认收款',138,-83,239)]:
        B(x,y,2,w,92,2,stone,1)
        word(label,x,y,3.4,34)
    for i,(x,y,t,w) in enumerate([(-129,57,3,269),(71,57,9,104),(-129,-83,13.6,269),(138,-83,15.5,239)]):
        root('Highlight')
        for k in [-1,1]:
            B(0,k*46,0,w,5,1,jade,.3)
            B(k*w/2,0,0,5,96,1,jade,.3)
        track((0,x,y,-1),(t-.1,x,y,-1),(t,x,y,4))
    root('Index')
    hand(0,0,0,tap=True)
    pose(0,0,-406,92)
    for x,y,t in [(-129,57,3),(71,57,9),(-129,-83,13.6),(138,-83,15.5)]:
        for dt,h in [(-1.3,111),(-.5,71),(0,55),(.13,55),(.46,82)]:
            pose(t+dt,x+35,y-101,h)
    pose(17,285,-470,134)
    root('Printer')
    B(379,167,-9,96,100,58,dark,8)
    B(379,116,9,78,2,8,navy,.5)
    B(379,43,-14.5,84,151,46,navy,3)
    root('Receipt')
    B(0,0,0,72,145,1,milk,.3)
    for i,txt in enumerate(['前台联','A016','08 桌','米线×1']):
        word(txt,0,41-i*29,1,19)
    track((0,379,114.7,9.2,0,0,0,1,.001,1),(15.83,379,114.7,9.2,0,0,0,1,.001,1),
           (16.9,379,42,9.2))
    export()
    new('Serve',63,530,54)
    table()
    number(282,155)
    for i,x in enumerate([-286,-99]):
        B(x,0,.6,151,254,1.2,milk,.4)
        word(['前台联','后厨联'][i],x,96,1.5,25)
        for j,txt in enumerate(['A016','08 桌','番茄肥牛','米线 × 1']):
            word(txt,x,37-j*44,1.5,[34,34,24,24][j])
        B(x,71,1.5,111,2,.2,jade,0)
    root('Lunch')
    dish(110,82,True)
    keys=[(0,-44,75,1.85),(7,-44,75,1.85),(8.1,-44,75,81),(9.5,12,16,116),
        (11,99,-50,119),(12.6,173,-85,92),(14.1,183,-84,23),(14.7,183,-84,.2)]
    track(*keys)
    for side in [-1,1]:
        root('Carry')
        # sculpted side grip, fingertips below the outer rim
        E(side*124,0,41,25,42,23,skin)
        E(side*120,-9,65,12,25,10,skin,side*12)
        for i in range(4):E(side*97,-25+17*i,23,20,8,8,skin)
        R((side*134,0,42),(side*204,-133,73),27,skin)
        R((side*181,-88,63),(side*512,-760,175),36,navy)
        track((0,-44+side*452,-233,25),(5,-44+side*452,-233,25),(6.4,-44+side*40,75,4),
              (6.85,-44,75,1.85),*keys[1:],(15,183,-84,.2),(15.5,183+side*87,-84,7),
              (17,183+side*243,-515,40))
    export()
    new('Clear',28,495,56)
    table()
    tray(-266,0,0,234,292,22,navy)
    tray(266,0,0,234,292,22,jade)
    root('Old')
    dish(86,26)
    for i in range(7):E(random.uniform(-30,32),random.uniform(-26,32),13,10,5,4,soup)
    track((0,0,0,.2),(6.6,0,0,.2),(7.6,0,0,72),(9,-266,0,87),(9.9,-266,0,4.1))
    root('Fresh')
    dish(86,26)
    track((0,266,0,4.1),(12.6,266,0,4.1),(13.6,266,0,85),(15,0,0,72),(16,0,0,.2))
    # Grasp at back rim, clear both tray walls vertically.
    for x,y,t in [(0,-266,6.6),(266,0,12.6)]:
        root('Transfer')
        E(0,128,55,42,46,19,skin)
        R((0,148,56),(49,324,129),28,skin)
        R((20,220,86),(79,450,182),37,navy)
        for i in [-24,-8,8,24]:
            R((i,108,48),(i,95,16),8,skin)
            E(i,95,16,8,8,8,skin)
        R((-30,105,55),(-5,78,35),9,skin)
        E(-5,78,35,10,10,8,skin)
        a=4.1 if x else .2
        b=.2 if x else 4.1
        track((0,x,390,118),(t-1.6,x,390,118),(t-.6,x,0,58),(t,x,0,a),
              (t+1,x,0,85 if x else 72),(t+2.4,y,0,72 if x else 87),(t+(3.4 if x else 3.3),y,0,b),
              (t+3.8,y,0,64),(t+4.8,y,390,115))
    export()
    new('Wipe',30,476,60)
    table()
    number(-292,173)
    for j,y in enumerate([60,-22,-104]):
        root('Spill')
        for i in range(9):E(random.uniform(-29,29),random.uniform(-17,17),0,random.uniform(3,14),7,.4,soup)
        t=[7.6,9.55,11.5][j]
        track((0,0,y,.5),(t-.02,0,y,.5),(t+.07,0,y,-1))
    root('Cloth')
    for i in range(3):B(0,0,3.15+5*i,145-i*2,101-i,6,blue,2.7)
    for x in (-60,60):B(x,0,15,5,94,1,water,.3)
    hand(0,-14,35.6)
    track((0,285,-118,0),(2,285,-118,0),(3,265,-76,80),(5,-192,60,71),(6.5,-211,60,0),
          (8.7,211,60,0),(8.95,211,-22,0),(10.15,-211,-22,0),(10.65,-211,-104,0),
          (12.35,211,-104,0),(13.1,231,-104,0),(14.6,256,-97,63),(16,333,-422,88))
    export()
def stream(x,y,z,length,t0,t1):
    root('Water')
    R((0,0,0),(0,0,-length),7,water)
    for t,scale in [(0,.001),(t0,.001),(t0+.26,1),(t1-.26,1),(t1,.001)]:
        pose(t,x,y,z,0,0,0,scale,scale,scale)
def build_kitchen():
    new('Stock',885,850,38)
    # Re-use the production dual kettle from the closing batch. No change to that source.
    with bpy.data.libraries.load(str(folder.parent/'20261225_Close/01_Kettle.blend')) as (src,dst):
        dst.objects=list(src.objects)
    parts=['Kettle','Front cover','Rear cover','Front panel','Rear panel','Fill tap','Rest']
    for o in dst.objects:
        if not o.parent and o.name in parts:
            col.objects.link(o)
            roots.append(o)
            for child in o.children:col.objects.link(child)
    global p
    p=roots[0]
    B(0,0,70,1960,2520,20,stone)
    for i in range(-5,6):
        for j in range(7):B(168*i,360,620+168*j,166,14,166,milk)
    p=next(o for o in roots if o.name=='Front cover')
    # Maintain horizontal clearance from spout; move to rear wall only once above tap.
    track((0,0,-157,854),(2,0,-157,854),(2.6,0,-157,890),(3.28,-162,-157,907),(4.1,-162,-157,1040),
          (5,-162,-157,1120),(6,-162,-157,1120),(7.4,0,18,1140,7),
          (8.45,0,194,1128,53),(9.8,0,266,1096,76),(10.9,0,291,1006,76))

    root('Liquid')
    B(0,0,-47,573,282,94,water)
    track((0,0,-157,716),(12.4,0,-157,716),(16.7,0,-157,786))
    stream(185,-146,983,268,12,16.8)
    export()
    new('Basket',92,592,36)
    wall()
    B(0,0,-232,983,640,44,steel,6)
    for y in [-223,223]:B(0,y,-106,983,194,212,steel,4)
    for x in [-143,143]:B(x,0,-106,52,252,212,steel,2)
    for x in [-385,385]:B(x,0,-106,213,252,212,steel,2)
    loft('Well',[ring(115,-210),ring(115,1),rect(236,253,1,20,n=7)],steel,False,0,p,sheet=1)
    for x in [-281,0,281]:
        if x:R((x,0,0),(x,0,1),124,navy)
        R((x,0,-195 if not x else 1.1),(x,0,2),113,water)
        roundbar(x,0,5,119,6,polish)
    root('Basket')
    for j in range(28):
        a=pi*j/14
        R((86*cos(a),86*sin(a),0),(97*cos(a),97*sin(a),145),1.5,steel)
    for j in range(14):roundbar(0,0,j*11,86+.85*j,1.5,polish)
    roundbar(0,0,145,98,4,polish)
    for i in range(-8,9):
        a=(86**2-(10*i)**2)**.5
        R((-a,10*i,0),(a,10*i,0),1.3)
    wire([(0,-91,81),(0,-97,141),(0,-128,156),(0,-293,187)],6,steel)
    R((0,-150,160),(0,-312,191),14,chestnut)
    for j in range(37):
        a=j*.8
        wire([((55+j%8)*cos(a+i*.26),(56+j%12)*sin(a+i*.26),12+1.86*j+6*sin(i*.5+a)) for i in range(24)],3,noodle)
    # move in a straight line through the centre of the opening
    track((0,0,0,151),(2,0,0,134),(3,0,0,64),(4.9,0,0,-114),(11.9,0,0,-114),
          (12.95,0,0,30),(13.9,0,0,142),(14.45,0,0,125),(15,0,0,143),(16,0,0,136))
    # Gentle boiling visible between lowering and draining.
    for i in range(6):
        root('Foam')
        for j in range(5):
            a=(i*5+j)*2*pi/30
            r=random.uniform(66,80)
            E(r*cos(a),r*sin(a),0,3.6,3.6,3.1,milk)
        pose(0,0,0,-5)
        for j in range(30):
            pose(4.7+j*.256,0,0,4 if (i+j)%3==1 else -4)
        pose(12.5,0,0,-5)
    for j in range(10):
        root('Drop')
        E(0,0,0,3,3,7,water)
        x=random.uniform(-54,54)
        y=random.uniform(-54,54)
        t=13.83+.225*j
        track((0,x,y,112,0,0,0,.001,.001,.001),(t-.05,x,y,112,0,0,0,.001,.001,.001),(t,x,y,119),
              (t+.13,x,y,62),(t+.22,x,y,3,0,0,0,.4,.4,.4),(t+.25,x,y,-13))
    export()
    new('Wash',50,850,49)
    wall()
    for x in [-276,276]:
        loft('Basin',[rect(w,d,h,21,x,0) for w,d,h in [(552,609,0),(485,504,0),(476,490,-12),(441,454,-206),(4,4,-206)]],steel,False,1,p,sheet=2)
        B(x,0,-139,451,461,120,water)
        wire([(x,273,0),(x,273,177)]+[(x,142+131*cos(i*pi/32),192+109*sin(i*pi/32)) for i in range(33)]+[(x,11,174)],11,polish)
        R((x,273,0),(x,273,85),18)
        R((x,11,167),(x,11,196),14,steel)
        B(x,-276,2,208,41,3,jade if x<0 else navy)
        word('清水漂洗' if x<0 else '洗洁精刷洗',x,-276,4,31,milk)
    root('WashBowl')
    dish(117,88)
    track((0,276,-37,-86),(6.35,276,-37,-86),(7.8,276,-37,64),(8.4,241,-47,68),
        (9.85,-252,-47,65),(10.4,-276,-37,62),(11.45,-276,-37,-67),(14.75,-276,-37,-67),
        (15.9,-276,-37,10),(16.8,-276,-47,12,0,50),(18,-276,-47,14,0,60))
    root('Sponge')
    B(0,0,15,67,38,23,gold,5)
    B(0,0,3,68,38,6,jade)
    for i in range(25):
        a=i*.79
        pose(i*.22,276+26*cos(a),-37+24*sin(a),-64,0,0,i*6)
    track((5.9,286,-37,82),(6.6,351,-186,133),(7.4,431,-715,161))
    stream(276,11,167,213,.25,5.6)
    stream(-276,11,167,209,12,14.6)
    export()
    new('Sort',60,602,53)
    B(0,0,-24,1416,830,48,stone)
    for i,x in enumerate([-134,134]):
        tray(x,127,0,242,271,51,jade)
        B(x,13,53,117,30,4,milk)
        word('筷子' if not i else '汤勺',x,13,55.5,22)
    root('Box')
    tray(0,0,0,316,270,41,milk)
    track((0,0,-574,74),(1,0,-542,74),(3.2,0,-169,52),(4.45,0,-169,.2))
    for i,x in enumerate([-76,76]):
        root('SortTool')
        if i:spoon()
        else:sticks()
        t=6.4+i*6
        keys=[(0,x,-574,79),(1,x,-542,79),(3.2,x,-169,57),(4.45,x,-169,5.2),(t,x,-169,5.2),
              (t+.88,x,-169,107),(t+2.36,x*1.76,141,96),(t+3.4,x*1.76,141,5.2)]
        track(*keys)
        root('SortGrip')
        pinch(0,60,5,8.4 if i else 10)
        track((0,x,-169,855),(t-1.2,x,-169,855),(t-.54,x,-169,84),*keys[4:],
              (t+3.8,x*1.76,141,52),(t+4.6,x*1.76,422,357))
    export()
build_front()
first=bpy.data.collections['Welcome']
first.hide_viewport=first.hide_render=False
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Front.blend'),compress=True)
first.hide_viewport=first.hide_render=True
build_kitchen()
# Arrange separate collections, only one teaching set visible at a time.
for name in names:
    c=bpy.data.collections[name]
    c.hide_viewport=c.hide_render=False
    layer=bpy.context.view_layer.layer_collection.children[name]
    layer.exclude=name!='Serve'
font.filepath='C:/Windows/Fonts/msyh.ttc'
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Lessons.blend'),compress=True)
print('DONE',names)
