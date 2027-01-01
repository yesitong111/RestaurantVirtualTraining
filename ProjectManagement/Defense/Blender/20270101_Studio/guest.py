"""Original adult commuter. Source dimensions in mm, +Z faces the table in Unity."""
from pathlib import Path
from math import sin,cos,pi
from datetime import datetime
import mathutils,bpy,bmesh,gzip,struct
print("Adult",datetime.now().isoformat(timespec="seconds"),bpy.app.version_string)
folder=Path(__file__).resolve().parent
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
bones={}
def bone(key,parent,x,y,z):
    bones[key]=(parent,(x,y,z))
bone("Root","",0,882,0)
bone("Spine","Root",0,980,0)
bone("Head","Spine",0,1546,10)
verts=[];faces=[];colors=[];weights=[]
def loft(rows,color,joint,n=24):
    first=len(verts)
    for i,(x,y,z,w,h) in enumerate(rows):
        start=len(verts)
        for j in range(n):
            a=2*pi*j/n
            verts.append((x+w*sin(a),y,z+h*cos(a)))
            colors.append(color)
            weights.append(joint(y) if callable(joint) else (joint,joint,0))
        if i:
            for j in range(n):
                k=start+j;l=start+(j+1)%n
                faces.append((k-n,l-n,l,k))
    faces.extend([tuple(reversed(range(first,first+n))),tuple(range(start,start+n))])
def form(x,rows,*args):
    loft([(x,y,z,w,h) for y,z,w,h in rows],*args)
def oval(x,y,z,w,h,d,col,joint,n=16):
    loft([(x,y+h*sin(t*pi/12),z,w*cos(t*pi/12),d*cos(t*pi/12)) for t in [-5.98,-5,-4,-3,-2,-1,0,1,2,3,4,5,5.98]],col,joint,n)
def mix(a,b,y,t,span):
    u=max(0,min(1,.5+(y-t)/span))
    return a,b,u*u*(3-2*u)
skin='cf8964';lip='914e43';hair='261e1c';ink='19262c';pale='f0eadb';coat='386267';edge='28474d';pants='454650'
# Fitted overshirt over a crew-neck jersey, with a curved yoke and cuffs.
torso=lambda y:mix("Root","Spine",y,986,142)
form(0,[(852,0,139,98),(862,0,151,102),(899,-8,161,106),(953,-4,157,105),(1005,0,146,93)],pants,'Root')
form(0,[(918,4,165,116),(939,5,166,117),(980,0,158,111),(1019,0,162,117),(1063,1,156,113),(1110,0,159,110),(1172,1,172,115),(1224,0,181,120),(1280,0,185,116),(1337,-6,199,107),(1372,-5,194,96),(1400,-9,157,87),(1420,-6,88,74)],coat,torso,36)
form(0,[(1388,-4,69,56),(1420,0,60,51),(1498,9,50,51),(1545,0,56,51)],skin,'Spine')
form(0,[(1391,-5,100,80),(1427,1,84,72),(1434,1,71,64)],edge,'Spine')
form(0,[(1426,1,80,70),(1434,1,74,64),(1437,1,64,59)],pale,'Spine')
form(0,[(931,120,6,3),(980,111,6,3),(1019,117,6,3),(1110,110,6,3),(1224,120,6,3),(1280,116,6,3),(1372,91,6,3),(1400,78,6,3)],edge,torso)
for y,z in [(966,115),(1048,116),(1130,113),(1215,121),(1299,110),(1376,91)]:
    oval(0,y,z,6,6,3,'c6ad85',torso,10)
# Jaw, temples, brow ridge, sculpted side-part and hairline.
form(0,[(1476,66,20,24),(1482,57,35,43),(1504,36,57,68),(1533,18,70,89),(1556,11,74,98),(1584,9,74,93),(1601,6,76,99),(1642,2,78,96),(1675,-2,65,78),(1689,-3,42,51)],skin,'Head',32)
form(0,[(1521,-66,39,27),(1545,-53,65,43),(1587,-40,79,67),(1620,-18,82,97),(1643,-5,84,108),(1664,-1,83,109),(1687,0,70,94),(1701,0,52,69),(1711,-4,24,36),(1713,-5,4,8)],hair,'Head',32)
oval(-19,1668,61,69,42,55,'302523','Head',24)
oval(48,1650,51,38,40,50,hair,'Head')
form(0,[(1547,107,7,4),(1554,108,12,15),(1560,109,11,16),(1577,101,7,10),(1598,100,6,4)],skin,'Head')
oval(0,1526,106,20,2.4,3,lip,'Head')
oval(0,1521,105,14,3,3,'bb735d','Head')
for sign,side in [(-1,"Left"),(1,"Right")]:
    oval(sign*75,1557,0,12,24,14,skin,'Head')
    oval(sign*78,1558,8,8,15,7,'b37157','Head')
    oval(sign*29,1575,96,13,5.8,5,'ead5be','Head')
    oval(sign*28,1575,100,6,6,3,hair,'Head')
    oval(sign*30,1593,97,19,4,4,hair,'Head')
    oval(sign*76,1604,24,6,28,20,hair,'Head')
    def add(key,parent,x,y,z):
        bone(side+key,side+parent if parent not in ('Root','Spine') else parent,sign*x,y,z)
    add('UpLeg','Root',88,882,0)
    add('Leg','UpLeg',88,485,0)
    add('Foot','Leg',88,88,0)
    add('Toes','Foot',88,88,173)
    leg=lambda y:mix(side+'Leg',side+'UpLeg',y,485,160)
    form(88*sign,[(119,0,52,53),(143,0,54,55),(156,-3,59,57),(177,-1,54,54),(289,-11,61,69),(344,-12,63,68),(422,0,61,62),(470,5,66,65),(498,4,65,64),(523,0,65,66),(569,-2,70,72),(710,0,77,83),(823,0,82,89),(876,0,83,86),(914,0,73,76),(946,0,54,54),(966,0,18,20)],pants,leg)
    form(88*sign,[(100,0,41,43),(148,0,46,47)],ink,side+'Leg')
    form(88*sign,[(3,62,55,133),(10,62,59,136),(28,62,59,136),(35,62,56,132)],pale,side+'Foot')
    form(88*sign,[(33,62,56,130),(53,62,55,127),(64,54,55,118),(75,34,54,97),(105,8,52,69),(121,0,50,56)],ink,side+'Foot')
    for i in range(4):oval(88*sign,73+i*7,125-i*14,36,4,5,pale,side+'Foot',10)
    add('Arm','Spine',193,1342,0)
    add('ForeArm','Arm',215,1050,0)
    add('Hand','ForeArm',234,801,0)
    add('HandIndex1','Hand',238,717,0)
    add('HandIndex2','HandIndex1',238,685,4)
    add('HandThumb1','Hand',222,765,23)
    add('HandThumb2','HandThumb1',202,731,35)
    arm=lambda y:mix(side+'ForeArm',side+'Arm',y,1050,128)
    loft([(sign*x,y,z,w,h) for x,y,w,h,z in [(231,854,40,40,0),(229,874,44,43,0),(233,897,41,43,0),(227,949,53,56,-4),(215,1017,54,55,-2),(216,1052,51,55,0),(214,1081,55,57,0),(214,1116,53,54,0),(204,1215,60,65,0),(193,1310,64,72,0),(191,1351,58,64,0),(188,1380,43,50,0),(182,1396,14,15,0)]],coat,arm)
    form(231*sign,[(834,0,39,40),(843,0,42,42),(878,0,44,46)],edge,arm)
    form(234*sign,[(703,0,10,25),(717,0,17,37),(749,0,20,39),(786,0,18,28),(816,0,24,30),(858,0,31,34)],skin,lambda y:mix(side+'Hand',side+'ForeArm',y,800,50))
    for i,h in enumerate([62,72,68,52]):
        z=25-i*17
        loft([(sign*x,y,z,w,w) for x,y,w in [(212,712-h,2),(215,718-h,6),(229,685,8),(234,717,9),(234,731,8)]],skin,lambda y:mix(side+'HandIndex2',side+'Hand',y,685,54),12)
    loft([(sign*x,y,z,w,w) for x,y,z,w in [(190,708,28,4),(192,714,31,9),(202,731,35,10),(220,759,23,14),(231,770,19,12)]],skin,lambda y:mix(side+'HandThumb1',side+'Hand',y,761,28),12)
data=bpy.data.meshes.new('Commuter')
data.from_pydata([(x*.001,-z*.001,y*.001) for x,y,z in verts],[],faces)
bm=bmesh.new();bm.from_mesh(data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(data);bm.free()
for poly in data.polygons:poly.use_smooth=True
obj=bpy.data.objects.new('Visitor',data);bpy.context.collection.objects.link(obj)
for color in sorted(set(colors)):
    m=bpy.data.materials.new(color)
    m.diffuse_color=tuple((i/255)**2.2 for i in bytes.fromhex(color))+(1,)
    data.materials.append(m)
lookup={m.name:i for i,m in enumerate(data.materials)}
for face in data.polygons:face.material_index=lookup[colors[face.vertices[0]]]
arm=bpy.data.armatures.new('Visitor')
rig=bpy.data.objects.new('Adult rig',arm);bpy.context.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT')
for key,(parent,(x,y,z)) in bones.items():
    b=arm.edit_bones.new(key);b.head=(x/1000,-z/1000,y/1000);b.tail=b.head+mathutils.Vector((0,0,.045))
    if parent:b.parent=arm.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')
for key in bones:obj.vertex_groups.new(name=key)
for i,(a,b,v) in enumerate(weights):
    if v<1:obj.vertex_groups[a].add([i],1-v,'REPLACE')
    if v>0:obj.vertex_groups[b].add([i],v,'REPLACE')
obj.modifiers.new("Pose","ARMATURE").object=rig
data.calc_loop_triangles()
out=folder.parents[3]/'Assets/Resources/Studio/Visitor.pgactor'
keys=list(bones)
with gzip.open(out,'wb') as stream:
    def write(fmt,*values):stream.write(struct.pack('<'+fmt,*values))
    write('iii',len(keys),len(verts),len(data.loop_triangles))
    for key,(parent,point) in bones.items():
        write('B',len(key));stream.write(key.encode())
        write('i3f',keys.index(parent) if parent else -1,*(v/1000 for v in point))
    for i,v in enumerate(data.vertices):
        x,y,z=v.normal
        a,b,t=weights[i]
        write('6f3B2Bf',*(k/1000 for k in verts[i]),x,z,-y,*bytes.fromhex(colors[i]),keys.index(a),keys.index(b),t)
    for tri in data.loop_triangles:write('iii',*reversed(tri.vertices))
print(len(keys),'bones',len(verts),'vertices',len(data.loop_triangles),'triangles')
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Visitor.blend'),compress=True)
