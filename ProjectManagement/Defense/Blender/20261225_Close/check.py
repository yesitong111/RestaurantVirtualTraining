"""Blender independent inspection of saved sources. Run in background."""
import bpy
from pathlib import Path
assert bpy.app.background
for f in ('01_Kettle','02_Closing','03_Carts'):
    bpy.ops.wm.open_mainfile(filepath=str(Path.cwd()/(f+'.blend')))
    objects=bpy.context.scene.objects
    if f!='03_Carts':
        for key in ['Front cover','Rear cover','Front panel','Rear panel','Pigtail','Dipper','Rest','Spider','Poached hen']:
            assert objects[key].type=='EMPTY' and objects[key].parent is None
        assert len(objects['Front cover'].children)==4
        assert len(objects['Rear cover'].children)==4
        if f=='02_Closing':
            for key in ['Reel','Coil','Jet','Hall mop','Galley mop','Wringer','Press','Grate','Pan','Broom']:
                assert len(objects[key].children)>0
    else:
        assert len(objects['Cart Liquid bin'].children)==3
        assert len(objects['Cart Solids bin'].children)==3
    print('PASS', f, 'objects',len(objects),'meshes',sum(o.type=='MESH' for o in objects))
