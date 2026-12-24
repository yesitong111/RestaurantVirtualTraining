"""Separate equipment mock-up. The two fronts are an estimate from the cropped photograph."""
exec(compile(open('common.py',encoding='utf-8-sig').read(),'common.py','exec'))
s.name='Cutlery return'
group('05 Under counter')
glass=material('Smoked window',(.065,.084,.106),.09,.16)
bs=glass.node_tree.nodes.get("Principled BSDF")
bs.inputs['Transmission Weight'].default_value=.86
bs.inputs['Base Color'].default_value=(.38,.42,.45,1)
graphite=material('Black steel',(.023,.028,.033),.66,.27)
gray=material('Grey PP',(.29,.344,.42),0,.32)
gold=material('Tab',(.96,.64,.078),.1,.4)
porcelain=material('Glazed bowl',(.88,.875,.82),0,.15)
walnut=material('Veneer',(.245,.12,.071),0,.44)
nodes=walnut.node_tree.nodes
links=walnut.node_tree.links
tc=nodes.new('ShaderNodeTexCoord')
scale=nodes.new('ShaderNodeVectorMath')
scale.operation='MULTIPLY'
scale.inputs[1].default_value=(53,1,1.8)
noise=nodes.new('ShaderNodeTexNoise')
noise.inputs['Scale'].default_value=3
ramp=nodes.new('ShaderNodeValToRGB')
ramp.color_ramp.elements[0].color=(.068,.03,.018,1)
ramp.color_ramp.elements[1].color=(.295,.145,.086,1)
for a,b in [(tc.outputs['Object'],scale.inputs[0]),(scale.outputs[0],noise.inputs[0]),(noise.outputs[0],ramp.inputs[0]),(ramp.outputs[0],nodes['Principled BSDF'].inputs[0])]:links.new(a,b)
for side in [-1,1]:
    x=side*213
    box('Back',(x,205,414),(421,24,720),steel)
    for k in [-1,1]:
        box('Side',(x+201*k,-26,414),(19,444,720),steel)
        box('Liner',(x,-26,414+348*k),(384,444,22),steel)
    for z in (154,333,512,691):
        for j in range(-8,9):
            rod('Rack',(x+j*21,-198,z),(x+j*21,165,z),2.6,polish,edge=0,n=8)
        for y in (-197,164):
            rod('Support',(x-192,y,z-5),(x+192,y,z-5),4,steel,edge=0,n=10)
            rod('Rail',(x-192,y,z+33),(x+192,y,z+33),3.5,steel,edge=0,n=10)
    door=link('Cabinet door',None,(side*423,-282,414))
    for k in [-1,1]:
        box('Door stile',(-side*209+k*195,16,0),(28,32,716),graphite,3,door)
        box('Door rail',(-side*209,16,337*k),(366,32,42),graphite,3,door)
    box('Glass',(-side*209,16,0),(366,7,632),glass,1,door)
    for z in (85,264):
        rod('Stand off',(-side*380,3,z),(-side*380,-38,z),7,steel,door)
    rod('Pull',(-side*380,-38,67),(-side*380,-38,282),8,polish,door)
    for f,a in [(1,0),(35,86),(65,86),(98,0)]:
        door.rotation_euler.z=radians(side*a)
        door.keyframe_insert(data_path='rotation_euler',index=2,frame=f)
    for y in (-211,180):
        for dx in (-163,163):rod('Foot',(x+dx,y,0),(x+dx,y,55),19,dark)
box('Panel',(0,-30,807),(847,500,65),graphite,4)
box('Display',(0,-282,807),(148,4,39),dark)
for x in [-95,95]:
    rod('Button',(x,-281,807),(x,-286,807),10,steel)
    rod('Indicator',(x,-286,807),(x,-287,807),3,gold)
group('06 Return bins')
for j in range(3):
    z=900+154*j
    for i in [-1,1]:
        x=445+i*107
        y=-53+j*46
        name=('Chopsticks' if i<0 else 'Spoons') if j==0 else 'Spare'
        holder=link(name,None,(x,y,z))
        box('Tray',(0,0,5),(210,335,10),gray,3,holder)
        box('Back',(0,163,64),(210,8,120),gray,2,holder)
        box('Low front',(0,-163,24),(210,9,43),gray,3,holder)
        for k in [-1,1]:
            X=k*101
            mesh('Cutaway',[(X,-164,8),(X,163,8),(X,163,123),(X,-76,123),(X,-160,45)],[(0,1,2,3,4)],gray,1.6,holder,sheet=7)
            tube('Upper lip',[(X,-160,45),(X,-76,123),(X,164,123)],4,gray,holder)
            if j<2:
                for v in [-51,145]:box('Stack pin',(X,v,139),(9,12,30),graphite,1,holder)
        box('Card holder',(0,-170,24),(115,6,30),gray,2,holder)
        box('Tag',(0,-174,24),(49,2,16),gold,.8,holder)
        link('Stock point',None,(0,4,11),holder)
group('07 Bowl return sample')
# A 42 mm rise per nested bowl. No restaurant marks.
profile=[(39,3),(41,0),(47,0),(49,3),(50,13),(55,17),(70,22),(88,33),
         (99,46),(106,62),(111,83),(112,92),(111,94),(108,95),(105,93),(104,85),
         (101,71),(96,56),(88,44),(77,35),(65,29),(51,25),(35,23),(14,22)]
for i in range(6):
    loft('Rice noodle bowl',[ring(r,h,n=64) for r,h in profile],porcelain,True,pos=(-395,476,900+i*42))
link('Stack point',None,(-395,476,900+6*42))
group('Review only')
box('Countertop',(0,0,874),(2200,690,52),white,5)
box('Noodle ledge',(-435,515,881),(595,340,38),steel,3)
for x in [-754,754]:
    box('Cabinet',(x,18,425),(654,620,846),walnut,4)
    for a in (-1,1):
        box('Veneer front',(x+a*163,-302,449),(321,22,766),walnut,2)
box('Wall',(0,910,1250),(6000,35,3500),pipe)
box('Floor',(0,-400,-15),(6600,6600,30),pipe)
exec(compile(open('lights.py',encoding='utf-8-sig').read(),'lights.py','exec'))
s.camera=camera('Counter view',(870,-2950,1580),(27,0,662),56)
s.frame_end=98
s.frame_set(1)
print('Counter equipment',len(s.objects))
bpy.ops.wm.save_as_mainfile(filepath=str(Path.cwd()/'03_Counter.blend'),compress=True)
