import bpy,datetime
from mathutils import Vector
from mathutils.bvhtree import BVHTree
s=bpy.context.scene
s.frame_set(1)
dg=bpy.context.evaluated_depsgraph_get()
def geometry(o):
    q=o.evaluated_get(dg)
    mesh=q.to_mesh()
    vs=[v.co.copy() for v in mesh.vertices]
    fs=[tuple(p.vertices) for p in mesh.polygons]
    q.to_mesh_clear()
    return vs,fs
def tree(o,geo):
    vs,fs=geo
    return BVHTree.FromPolygons([o.matrix_world@v for v in vs],fs)
static={o.name:tree(o,geometry(o)) for o in bpy.data.collections['03 Scrap station'].objects if o.type=='MESH' and not o.name.startswith(('Axle','Bearing'))}
parts={o:geometry(o) for o in bpy.data.collections['04 Pivot basket'].objects if o.type in {'MESH','CURVE'}}
collisions=set()
for frame in range(20,41):
    s.frame_set(frame)
    for o,geo in parts.items():
        t=tree(o,geo)
        for name,other in static.items():
            if t.overlap(other):
                collisions.add((frame,name,o.name))
h=bpy.data.objects['Tip toward wall']
pt=h.matrix_world@Vector((0,-.213,.023))
print('clearance',len(collisions),sorted(collisions)[:8],'handle at frame 40',list(round(x,4) for x in pt))
assert pt.y>0 and pt.z>.95
assert not collisions
s.frame_set(110)
assert abs(h.rotation_euler.x)<.0001
for name,y in [('Soup funnel',-.128),('Dry chute',.128)]:
    o=bpy.data.objects[name]
    end=[v.co for v in o.data.vertices if v.co.z<.57]
    assert end and all(abs(v.y-y)<.1 and abs(v.x-.601)<.19 and v.z>.531 for v in end)
print('Outlet and rest checks OK',datetime.datetime.now().astimezone().isoformat())
