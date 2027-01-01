"""Blender 5.2 background. Preserve the active motion tracks and the Unity packet ABI."""
from pathlib import Path
folder=Path(__file__).resolve().parent
base=(folder.parent/'20261228_Demo/build.py').read_text('utf-8-sig')
exec(base[:base.index('def hand(')])
exec(base[base.index('def tray('):base.index('def pinch(')])
from mathutils import Matrix
from math import sqrt
from datetime import datetime
print('Start',datetime.now().isoformat(timespec='seconds'),bpy.app.version_string,flush=True)
skin.diffuse_color=(.705,.346,.215,1)
skin.metallic=.12 # studio soft skin flag
nail.diffuse_color=(.795,.448,.342,1)
# Sections follow wrist extension, the arch of the metacarpals and individual finger pads.
def palm(sections,digits,sleeve):
    vs=[]
    fs=[]
    def sweep(path,normal=(0,0,1),n=16):
        # Catmull-Rom interpolation follows the joint axes without flat planes across the knuckle.
        data=[Vector(q) for q in path]
        path=[]
        for k in range(len(data)-1):
            a,b,c,d=data[max(0,k-1)],data[k],data[k+1],data[min(len(data)-1,k+2)]
            for t in [0,.25,.5,.75]:
                path.append(b+.5*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*(b-c)+d-a))))
        path.append(data[-1])
        start=len(vs)
        points=[Vector(a[:3]) for a in path]
        for i,(_,_,_,w,h) in enumerate(path):
            t=(points[min(i+1,len(path)-1)]-points[max(i-1,0)]).normalized()
            if not i: u=t.cross(Vector(normal)).normalized()
            else: u=(u-t*t.dot(u)).normalized()
            v=t.cross(u)
            for j in range(n):
                a=j*2*pi/n
                vs.append(points[i]+w*cos(a)*u+h*sin(a)*v)
            if i:
                k=start+(i-1)*n
                for j in range(n):
                    a=k+j;b=k+(j+1)%n
                    fs.append((a,b,b+n,a+n))
        fs.extend([tuple(reversed(range(start,start+n))),tuple(range(len(vs)-n,len(vs)))])
    # Tuck the hidden end of the wrist under the cloth, including the diagonal carry pose.
    sections[0]=(*sections[0][:3],20,16)
    sweep(sections,n=28)
    # Four metacarpal rays flow from the wrist into staggered knuckles.
    # Thumb has a separate thenar eminence that blends into the carpus.
    origin=Vector(sections[2][:3])
    for j,(nodes,radius,normal) in enumerate(digits):
        a,b=map(Vector,nodes[:2])
        direction=(b-a).normalized()
        rise=Vector((0,0,1))
        if j==4 and len(sections)>6:
            sweep([(*origin,15,12),(*origin.lerp(a,.72),18,14),(*a,15,13),(*a.lerp(b,.72),11,10)])
        elif (len(sections)>6 and j<4) or (len(sections)==5 and j<4) or (len(sections)==6 and sections[0][1]>100 and j>0):
            radius*=1.04
            ray=origin.lerp(a,.3)
            sweep([(*ray,7,8),(*(origin.lerp(a,.6)+rise*3),radius*1.26,12.3),
                   (*(a+rise*1.3),radius*1.19,11.5),(*(a+direction*10),radius*.88,8)])

    for j,(nodes,radius,normal) in enumerate(digits):
        a,b,c,d=map(Vector,nodes)
        # broad knuckle, tapered phalanges, distal pad and rolled fingertip
        axis=(d-c).normalized()
        path=[(*point,radius*r,radius*h) for point,r,h in [
            (a,1.19,1.10),(a.lerp(b,.35),1.04,.96),(a.lerp(b,.77),.90,.89),
            (b,1.0,.99),(b.lerp(c,.32),.87,.84),(b.lerp(c,.74),.8,.79),
            (c,.855,.84),(c.lerp(d,.43),.78,.73),(d,.765,.71),
            (d+axis*radius*.31,.68,.62),(d+axis*radius*.6,.44,.41),(d+axis*radius*.74,.09,.09)]]
        sweep(path,normal)
        z=Vector(normal)
        z=(z-z.dot(axis)*axis).normalized()
        x=axis.cross(z)
        o=E(*(d.lerp(c,.24)+z*radius*.635),radius*.53,radius*.73,1.0,nail)
        o.name='Nail bed'
        o.rotation_euler=Matrix((x,axis,z)).transposed().to_euler()
    o=mesh('Hand • continuous skin',vs,fs,skin,par=p,smooth=True)
    bpy.context.view_layer.objects.active=o
    o.data.remesh_voxel_size=.00122
    bpy.ops.object.voxel_remesh()
    # Reduce dense interior sampling while preserving the finger webs and thumb saddle.
    smooth=o.modifiers.new('Soft tissue','SMOOTH')
    smooth.factor=.76
    smooth.iterations=9
    dec=o.modifiers.new('Silhouette','DECIMATE')
    dec.ratio=.118
    for f in o.data.polygons:f.use_smooth=True
    a,b=sleeve
    a=Vector(a); b=Vector(b)
    axis=(b-a).normalized()
    # Oval cloth cuff with a gathered seam. Flare into the forearm.
    vs.clear();fs.clear()
    sweep([(*(a+axis*l),w,h) for l,w,h in [(0,32,27),(11,33,28),(20,32,27),(32,35,30),(75,37,32),((b-a).length,47,41)]])
    mesh("Sleeve",vs,fs,navy,par=p,smooth=True)
    vs.clear();fs.clear()
    sweep([(*(a+axis*l),w,h) for l,w,h in [(-3,32,27),(-2,33,28),(5,33,28),(8,33.5,28.4)]])
    mesh("Seam",vs,fs,jade,par=p,smooth=True)

def hand(x,y,z,tap=False,up=False):
    def pt(a,b,c):return (a+x,b+y,z+c)
    wrist=[(*pt(a,b,c),w,h) for a,b,c,w,h in [
        (14,-100,36,32,25),(9,-73,20,29,20),(4,-50,6,27,17),
        (1,-39,2,27,16),(-3,-17,0,35,16),(-1,6,0,38,14),
        (-2,19,0,37,12),(-6,30,0,29,7),(-10,34,0,18,3)]]
    ds=[]
    for j,(length,r) in enumerate([(68,8.65),(76,8.85),(70,8.3),(56,7.1)]):
        u=[-27,-8,10,26][j]
        spread=[-6,-1,3,9][j]
        if tap and j==0:
            nodes=[(-27,29,1),(-33,61,-6),(-35,84,-24),(-35,101,-43)]
            face=(0,1,1)
        elif tap:
            nodes=[(u,31-4*j,1),(u+3,66-6*j,-9-j),(u+1,68-7*j,-29),(u-2,54-6*j,-38)]
            face=(0,1,-1)
        else:
            nodes=[(u+spread*k,[31,33,29,20][j]+length*k,(1 if up else -1)*drop)
                   for k,drop in [(0,0),(.46,1+j*.5),(.76,5+j*.6),(1,9+j*.45)]]
            face=(0,0,-1 if up else 1)
        ds.append(([pt(*a) for a in nodes],r,face))
    ds.append(([pt(*a) for a in [(-22,-19,-1),(-43,-2,-5),(-54,18,-7),(-60,38,-9)]],11,(-1,0,.6)))
    palm(wrist,ds,(pt(10,-83,28),pt(105,-926,208)))

def pinch(x,y,z,gap):
    def pt(a,b,c):return (a+x,b+y,c+z)
    wrist=[(*pt(a,b,c),w,h) for a,b,c,w,h in [
        (26,137,106,32,24),(15,99,85,27,19),(7,77,71,31,17),
        (-2,57,64,34,16),(-5,41,57,35,12),(-6,30,53,25,6)]]
    ds=[([pt(*q) for q in [(18,67,58),(31,41,43),(30,13,23),(gap+9.2,0,6)]],10.7,(1,0,-.45)),
        ([pt(*q) for q in [(-24,37,57),(-30,7,47),(-28,-5,24),(-gap-8,0,6)]],9.4,(-1,-.5,-.25))]
    for i in range(3):
        u=-9+16*i
        ds.append(([pt(u,36+3*i,58),pt(u-1,7+i*6,48),pt(u+1,12+i*6,30),pt(u+1,28+i*5,28)],8.3-i*.4,(0,0,-1)))
    palm(wrist,ds,(pt(18,118,98),pt(96,375,241)))

def carry(side):
    wrist=[(x*side,y,z,w,h) for x,y,z,w,h in [
        (202,-126,73,30,24),(165,-76,52,26,18),(146,-48,39,28,19),
        (131,-21,36,29,22),(127,5,36,27,23),(124,19,36,23,18)]]
    ds=[]
    for i in range(4):
        y=-25+i*17
        ds.append(([(123*side,y,32),(114*side,y+7,22),(99*side,y+12,18),(88*side,y+14,16)],8.8-i*.3,(0,0,-1)))
    ds.append(([(140*side,-28,45),(129*side,-16,59),(121*side,6,72),(118*side,22,84)],10.6,(side,0,.6)))
    palm(wrist,ds,((183*side,-100,62),(512*side,-760,175)))

def transfer():
    wrist=[(x,y,z,w,h) for x,y,z,w,h in [
        (24,247,95,32,26),(8,181,70,28,19),(4,157,60,31,18),
        (0,131,55,35,16),(0,116,48,30,8)]]
    ds=[]
    for i in range(4):
        x=-25+17*i
        ds.append(([(x,120+i,51),(x+2,96+2*i,45),(x,96+i,28),(x-1,96+i,14+2*i)],8.3,(0,-1,0)))
    ds.append(([(-20,145,53),(-39,118,50),(-33,90,44),(-14,74,37)],10.2,(0,-1,1)))
    palm(wrist,ds,((20,220,86),(79,450,182)))

flesh=rgb('Tomato cut','fa693e')
seed=rgb('Seed','ffe09a')
fat=rgb('Fat edge','e6bda0')
beef=rgb('Beef','a64e3f')
vein=rgb('Rib','add75b')
leaf=rgb('Leaf','3a8b3a')
def slice_at(x,y,z,r,h):
    def ring2(r,z):
        return [(x+r*cos(a)*(1+.027*cos(5*a)),y+r*sin(a)*(1+.027*cos(5*a)),z) for a in [i*pi/32 for i in range(64)]]
    loft('Skin',[ring2(rad*r,z+k*h) for rad,k in [(.92,0),(1,.14),(1,.86),(.94,1)]],red,True,0,p)
    E(x,y,z+h,r*.92,r*.92,.68,flesh)
    E(x,y,z+h+.42,r*.25,r*.25,.65,seed)
    for i in range(5):
        a=i*2*pi/5
        c=x+r*.56*cos(a);d=y+r*.56*sin(a)
        E(c,d,z+h+.24,r*.23,r*.31,.9,red,i*72)
        for t in [-.23,0,.23]:
            E(x+.53*r*cos(a+t),y+.53*r*sin(a+t),z+h+1.1,r*.071,r*.036,.51,seed,i*72)
def greens(x,y,z):
    def v(t,u):
        return (x+t*64,y+u*(1.5+sin(pi*t)**.8*19)*(1+.1*sin(27*t)),z+9*t+u*u*(2+3*t)+2*sin(9*t+u))
    loft('Ruffled leaf',[[v(i/22,j/5) for j in range(-5,6)] for i in range(23)],leaf,False,0,p,sheet=.85)
    wire([Vector(v(i/22,0))+Vector((0,0,.66)) for i in range(20)],1.55,vein)
    for j in (-1,1):
        for i in range(4):
            wire([Vector(v(.14+.16*i+t*.033,j*t*.16))+Vector((0,0,.57)) for t in range(6)],.57,vein)
def rolls(x,y,z):
    for i in range(3):
        def point(t,j):
            a=4*pi*t+.13*j
            r=4+7*t+.4*sin(j*2+i)
            return (x+j*5+.75*cos(3*a),y+24*i+r*cos(a),z+r*sin(a))
        loft('Beef ribbon',[[point(k/70,j) for j in range(13)] for k in range(71)],beef,False,0,p,sheet=2.3)
        for j in [0,12]:
            wire([point(k/70,j) for k in range(71)],1.32,fat)
        for t in [.61,.72,.88]:
            wire([point(t+sin(j+i)*.014,j) for j in range(13)],1.37,fat)

def garnish(h):
    for i in range(2):slice_at(-43,-8+i*31,h-7+10*i,28,8)
    for y in (1,30):greens(4,y,h-3)
    rolls(-9,-44,h+3)
    for i in range(2):E(-39+i*30,-46,h+1,14,16,13,milk)
    for i in range(14):
        a=i*2.4
        roundbar(-35+15*cos(a),11+20*sin(a),h+13,2.6,1.05,sea)
# Import the accepted keyframes and prop builders verbatim, overriding only the four grip geometries.
source=base[base.index('def wall('):base.index('build_front()\nfirst=')]
def replace_block(text,start,end,new):
    i=text.index(start)
    return text[:i]+new+text[text.index(end,i):]
source=replace_block(source,'        # sculpted','        track((0,-44+','        carry(side)\n')
source=replace_block(source,'        E(0,128','        a=4.1','        transfer()\n')
source=replace_block(source,"    new('Welcome'","    new('Place'","")
exec(source)
exec(replace_block(base[base.index('def dish('):base.index('def spoon(')],'    for a in [-1,0,1]:','    for i in range(21):','    garnish(h)\n').split('    for i in range(21):')[0])
# Uniform studio origin, same vertex shading as in training. Only changed clips are published.
write_clip=export
def export():
    if names[-1] in ('Stock','Basket','Wash'):
        col.hide_viewport=col.hide_render=True
        return
    write_clip()
build_front()
build_kitchen()
out=out.parent/'Studio'
out.mkdir(exist_ok=True)
new('Ingredients')
root('BeefRolls')
rolls(-30,-24,0)
root('RoundSlice')
slice_at(0,0,0,42,10)
roots.pop(0)
export()
for n in names:
    c=bpy.data.collections[n]
    c.hide_viewport=c.hide_render=False
    bpy.context.view_layer.layer_collection.children[n].exclude=n!='Serve'
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Studio.blend'),compress=True)
print('Finished',datetime.now().isoformat(timespec='seconds'))
