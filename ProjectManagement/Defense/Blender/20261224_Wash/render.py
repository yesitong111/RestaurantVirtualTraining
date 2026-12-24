import bpy,sys
from pathlib import Path
s=bpy.context.scene
p=bpy.context.preferences.addons['cycles'].preferences
try:
    p.compute_device_type='OPTIX'
    p.refresh_devices()
    if any(d.type=='OPTIX' for d in p.devices):
        for d in p.devices:d.use=d.type=='OPTIX'
        s.cycles.device='GPU'
except TypeError: pass
def shot(name,cam,f,w,h,samples=24):
    s.camera=bpy.data.objects[cam]
    s.frame_set(f)
    s.cycles.samples=samples
    s.render.resolution_x=w
    s.render.resolution_y=h
    s.render.filepath=str(Path.cwd()/(name+'.png'))
    bpy.ops.render.render(write_still=True)
if 'clip' in sys.argv:
    for f in range(1,111,2):
        shot('frames/step%03d'%f,'Tip view',f,720,540,4)
elif 'front' in sys.argv:
    shot('Counter','Counter view',1,1280,990)
    shot('Access','Counter view',45,1120,870)
else:
    shot('Overview','Overview',1,1350,1260)
    shot('Operator','Operator',1,1520,840)
    shot('Collect','Tip view',1,1024,780)
    shot('Tip','Tip view',47,1024,780)
    shot('Chutes','Chutes',1,1010,770)
