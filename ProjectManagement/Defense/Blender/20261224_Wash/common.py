"""Run from the batch folder on 00_Empty.blend. Dimensions below are in mm."""
import bpy, math, bmesh, datetime
from mathutils import Vector
from math import pi, sin, cos, radians
from pathlib import Path

s=bpy.context.scene
assert not s.objects and bpy.app.background
s.name="Washroom"
s.unit_settings.system='METRIC'
bpy.context.preferences.filepaths.save_version=0
def group(name):
    global col
    col=bpy.data.collections.new(name)
    s.collection.children.link(col)
    return col

def material(name,color,metal=0,rough=.38):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=(*color,1)
    p.inputs['Metallic'].default_value=metal
    p.inputs['Roughness'].default_value=rough
    m.diffuse_color=(*color,1)
    m.metallic=metal
    m.roughness=rough
    return m

steel=material("Satin steel",(.56,.59,.62),.94,.32)
polish=material("Turned chrome",(.68,.71,.74),.98,.17)
dark=material("Gasket",(.018,.023,.03),.08,.42)
white=material("Milk PP",(.86,.89,.9),0,.29)
pipe=material("PVC",(.41,.45,.48))
wet=material("Liquid pail",(.075,.24,.25))
dry=material("Solids pail",(.18,.21,.24))
for mat,stretch in [(steel,(1,12,18)),(polish,(3,5,8))]:
    nodes=mat.node_tree.nodes
    links=mat.node_tree.links
    tex=nodes.new('ShaderNodeTexCoord')
    mult=nodes.new('ShaderNodeVectorMath')
    mult.operation='MULTIPLY'
    mult.inputs[1].default_value=stretch
    n=nodes.new('ShaderNodeTexNoise')
    n.inputs['Scale'].default_value=165
    n.inputs['Detail'].default_value=2
    bump=nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value=.12
    bump.inputs['Distance'].default_value=.000035
    links.new(tex.outputs['Object'],mult.inputs[0])
    links.new(mult.outputs[0],n.inputs[0])
    links.new(n.outputs[0],bump.inputs['Height'])
    links.new(bump.outputs[0],nodes['Principled BSDF'].inputs['Normal'])

def mm(v): return Vector(v)*.001
def link(name,data,pos,parent=None):
    o=bpy.data.objects.new(name,data)
    col.objects.link(o)
    o.parent=parent
    o.location=mm(pos)
    if data is None: o.empty_display_size=.035
    return o

def mesh(name,verts,faces,m=steel,bevel=0,par=None,pos=(0,0,0),smooth=False,sheet=0):
    data=bpy.data.meshes.new(name)
    data.from_pydata([mm(v) for v in verts],[],faces)
    data.update()
    data.materials.append(m)
    o=link(name,data,pos,par)
    if smooth:
        data.polygons.foreach_set("use_smooth",[True]*len(data.polygons))
    if sheet:
        t=o.modifiers.new('Sheet','SOLIDIFY')
        t.thickness=sheet*.001
        t.offset=0
    if bevel:
        b=o.modifiers.new('Soft edges','BEVEL')
        b.width=bevel*.001
        b.segments=3
        b.harden_normals=True
        o.modifiers.new('Face normals','WEIGHTED_NORMAL')
    return o

def loft(name,rings,m=steel,cap=False,bevel=0,par=None,pos=(0,0,0),smooth=True,sheet=0,loop=False):
    k=len(rings[0])
    vs=sum(rings,[])
    fs=[]
    for j in range(len(rings)-1+int(loop)):
        for i in range(k):
            a=j*k+i
            b=j*k+(i+1)%k
            fs.append((a,b,(b+k)%len(vs),(a+k)%len(vs)))
    if cap: fs.extend([list(reversed(range(k))),list(range(len(vs)-k,len(vs)))])
    return mesh(name,vs,fs,m,bevel,par,pos,smooth,sheet)

def rect(w,d,z,r=0,x=0,y=0,n=6):
    return [(x+sx*(w/2-r)+r*cos((a+i/n)*pi/2),y+sy*(d/2-r)+r*sin((a+i/n)*pi/2),z)
        for a,(sx,sy) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]) for i in range(n+1)]
def ring(r,z,x=0,y=0,n=32):
    return [(x+r*cos(i*2*pi/n),y+r*sin(i*2*pi/n),z) for i in range(n)]
def box(name,p,size,m=steel,b=1.6,par=None):
    x,y,z=(i/2 for i in size)
    vs=[(a*x,c*y,h*z) for h in [-1,1] for a,c in [(1,1),(-1,1),(-1,-1),(1,-1)]]
    return mesh(name,vs,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],m,b,par,p)
def rod(name,a,b,r,m=steel,par=None,edge=.65,n=24):
    v=Vector(b)-Vector(a)
    o=loft(name,[ring(r,h,n=n) for h in (0,v.length)],m,True,edge,par,a,False)
    for p in list(o.data.polygons)[:n]: p.use_smooth=True
    o.rotation_euler=v.to_track_quat('Z','Y').to_euler()
    return o
def tube(name,pts,r,m=steel,par=None):
    data=bpy.data.curves.new(name,'CURVE')
    data.dimensions='3D'
    data.bevel_depth=r/1000
    data.bevel_resolution=4
    data.use_fill_caps=True
    seg=data.splines.new('POLY')
    seg.points.add(len(pts)-1)
    for v,p in zip(seg.points,pts): v.co=(*mm(p),1)
    data.materials.append(m)
    return link(name,data,(0,0,0),par)
def pivot(o,degrees,times=(1,20,40,65,89,110)):
    for frame,angle in zip(times,[0,0,degrees,degrees,0,0]):
        o.rotation_euler.x=radians(angle)
        o.keyframe_insert(data_path='rotation_euler',index=0,frame=frame)
