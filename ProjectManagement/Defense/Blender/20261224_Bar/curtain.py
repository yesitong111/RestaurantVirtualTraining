"""Run from this folder with 20261224_Wash/00_Empty.blend. Coordinates in metres."""
import bpy, math
from pathlib import Path
scene=bpy.context.scene
assert not scene.objects
scene.name='Staff entry'
bpy.context.preferences.filepaths.save_version=0
for side,name in [(-1,'Left'),(1,'Right')]:
    group=bpy.data.collections.new('05 '+name)
    scene.collection.children.link(group)
    verts,faces=[],[]
    nx,ny=56,32
    for j in range(ny+1):
        v=j/ny
        for i in range(nx+1):
            u=i/nx
            phase=math.tau*(4.25*u+.06*v*math.sin(u*7+side))+.45*side
            fold=(.015+.008*v)*math.sin(phase)+.004*math.cos(phase*2)
            x=side*(.002+.428*u+.003*v*v*math.sin(9*u))
            y=fold-.012*v*v*(1-u)
            z=2.076-1.898*v+.009*v*v*math.sin(phase+.5)
            verts.append((x,y,z))
            if i and j:
                k=len(verts)-1
                face=(k-nx-2,k-nx-1,k,k-1)
                faces.append(face if side<0 else face[::-1])
    m=bpy.data.meshes.new(name)
    m.from_pydata(verts,[],faces)
    m.update()
    obj=bpy.data.objects.new('Drape '+name,m)
    group.objects.link(obj)
    mat=bpy.data.materials.new('Jade')
    mat.diffuse_color=(.013,.167,.062,1)
    mat.roughness=.93
    m.materials.append(mat)
    for f in m.polygons:f.use_smooth=True
    solid=obj.modifiers.new('Fabric thickness','SOLIDIFY')
    solid.thickness=.002
    obj.shape_key_add(name='Basis')
    key=obj.shape_key_add(name='Part')
    for p in key.data:
        v=min(1,max(0,(2.076-p.co.z)/.52))
        p.co.x+=(side*.43-p.co.x)*v*(2-v)*.85
    for frame,value in [(1,0),(24,1),(44,1),(74,0)]:
        key.value=value
        key.keyframe_insert('value',frame=frame)
scene.frame_end=74
scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(Path.cwd()/'Curtain.blend'),compress=True)
# Reuse the project's grouped mesh format without writing over ServiceBar.
src=(Path('../20261224_Wash/export.py')).read_text(encoding='utf-8-sig')
assert src.count('ServiceBar.wash')==1
exec(compile(src.replace('ServiceBar.wash','StaffCurtain.wash'),'export.py','exec'))
