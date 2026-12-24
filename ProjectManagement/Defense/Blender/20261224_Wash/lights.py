def aim(o,target):
    o.rotation_euler=(mm(target)-o.location).to_track_quat('-Z','Y').to_euler()
def light(name,pos,target,size,power,tone):
    d=bpy.data.lights.new(name,'AREA')
    d.energy=power
    d.shape='RECTANGLE'
    d.size,d.size_y=size
    d.color=tone
    o=link(name,d,pos)
    aim(o,target)
def camera(name,pos,target,lens=50):
    d=bpy.data.cameras.new(name)
    d.lens=lens
    o=link(name,d,pos)
    aim(o,target)
    return o
light('Window',(-1860,-1300,2330),(0,0,750),(1.38,2.1),135,(1,.93,.83))
light('Fill',(2040,-1340,1500),(0,0,800),(.65,2),100,(.76,.88,1))
light('Strip',(0,-530,2470),(0,100,720),(2.3,.43),155,(1,.99,.96))
light('Bounce',(-260,-2200,560),(0,0,540),(1.68,.32),36,(.86,.93,1))
s.world=bpy.data.worlds.new('Studio')
s.world.color=(.077,.086,.099)
box('Negative fill',(-340,-3100,1100),(2300,22,2300),dark).visible_camera=False
s.render.engine='CYCLES'
s.cycles.samples=16
s.cycles.use_denoising=True
s.cycles.max_bounces=5
s.render.resolution_x=1320
s.render.resolution_y=1220
s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG'
s.render.image_settings.color_mode='RGB'
s.view_settings.exposure=-.58
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            sp=area.spaces.active
            sp.overlay.show_overlays=False
            sp.region_3d.view_perspective='CAMERA'
            sp.shading.color_type='MATERIAL'
bpy.context.view_layer.update()
