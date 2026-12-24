import bpy, datetime
from mathutils.bvhtree import BVHTree
s=bpy.context.scene
dg=bpy.context.evaluated_depsgraph_get()
def hull(o):
    q=o.evaluated_get(dg)
    return BVHTree.FromPolygons([o.matrix_world@v.co for v in q.data.vertices],[p.vertices[:] for p in q.data.polygons])
s.frame_set(1)
walls=[hull(o) for o in s.objects if o.name.startswith(('Veneer front','Cabinet.','Cabinet','Panel','Side','Countertop')) and o.type=='MESH']
doors=[o for o in s.objects if o.parent and o.parent.name.startswith('Cabinet door')]
assert len(doors)==16
for f in range(1,36):
    s.frame_set(f)
    for o in doors:
        door=hull(o)
        assert not any(door.overlap(ob) for ob in walls),(o.name,f)
bowls=[hull(o) for o in s.objects if o.name.startswith('Rice noodle bowl')]
assert len(bowls)==6 and not any(a.overlap(b) for a,b in zip(bowls,bowls[1:]))
s.frame_set(98)
assert all(abs(o.parent.rotation_euler.z)<1e-4 for o in doors)
print('35 opening frames clear of cabinet sides, 6 stacked bowls clear, doors reset',datetime.datetime.now().astimezone().isoformat())
