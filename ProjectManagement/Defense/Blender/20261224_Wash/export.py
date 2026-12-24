"""Write grouped, indexed triangles and pivots for WashImporter. +Z points to wall in Unity."""
import bpy, gzip, struct, array
from pathlib import Path
from mathutils import Vector
scene=bpy.context.scene
scene.frame_set(1)
deps=bpy.context.evaluated_depsgraph_get()
groups={}
def identity(o,collection):
    name=o.name.split('.')[0]
    if o.parent:
        return o.parent.name,o.parent.matrix_world.translation
    if collection.startswith("05 "):return collection[3:],Vector()
    if collection.startswith("07 "):return "Dish",o.location
    if name in ('Clean cutlery box','Rinse L','Wash R','Hopper flange'):return name,Vector()
    return 'Frame',Vector()
for c in scene.collection.children:
    if c.name=='Review only':continue
    for o in c.objects:
        if o.type not in {'MESH','CURVE'}:continue
        if c.name.startswith("07 ") and o.name!='Rice noodle bowl':continue
        name,pivot=identity(o,c.name)
        q=o.evaluated_get(deps)
        m=q.to_mesh()
        m.calc_loop_triangles()
        mat=m.materials[0]
        n=mat.name
        parts=groups.setdefault(name,(pivot,{}))[1]
        coords,idx,seen=parts.setdefault(n,(array.array('f'),array.array('I'),{}))
        normals=m.corner_normals
        for t in m.loop_triangles:
            for loop in reversed(t.loops):
                v=q.matrix_world@m.vertices[m.loops[loop].vertex_index].co-pivot
                a=(q.matrix_world.to_3x3()@normals[loop].vector).normalized()
                key=(v.x,v.z,v.y,a.x,a.z,a.y)
                if key not in seen:
                    seen[key]=len(seen)
                    coords.extend(key)
                idx.append(seen[key])
        q.to_mesh_clear()
out=Path.cwd().parents[3]/'Assets'/'Resources'/('Scullery.wash' if scene.name=='Washroom' else 'ServiceBar.wash')
def string(t):
    data=t.encode()
    assert len(data)<128
    f.write(bytes([len(data)])+data)
with gzip.GzipFile(str(out),'wb',mtime=0) as f:
    f.write(struct.pack('<I',len(groups)))
    for name,(p,parts) in groups.items():
        string(name)
        f.write(struct.pack('<fffI',p.x,p.z,p.y,len(parts)))
        for material,(coords,idx,seen) in parts.items():
            mat=bpy.data.materials[material]
            string(material)
            f.write(struct.pack('<5fII',*mat.diffuse_color[:3],mat.metallic,1-mat.roughness,len(seen),len(idx)))
            f.write(coords.tobytes())
            f.write(idx.tobytes())
print(out.name,out.stat().st_size,list(groups.keys()))
