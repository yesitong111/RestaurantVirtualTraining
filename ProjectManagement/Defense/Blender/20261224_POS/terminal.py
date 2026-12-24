"""Rebuild the touch terminal from the empty project in the wash archive."""
from pathlib import Path
base=Path('../20261224_Wash')
exec((base/'common.py').read_text(encoding='utf-8-sig'))
s.name='Checkout'
group('05 Terminal')
alu=material('Anodized',(.18,.21,.24),.68,.3)
case=material('Graphite',(.038,.049,.058),.23,.33)
glass=material('Bezel',(.006,.012,.017),.18,.14)
led=material('Power',(.04,.87,.61),0,.18)
for x in [-98,98]:
    for y in [-64,64]:
        rod('Rubber foot',(x,y,0),(x,y,5),9,dark)
loft('Base',[rect(244,178,h,16) for h in [5,11]]+[rect(231,166,17,13)],case,True,1)
loft('Silver rim',[rect(238,172,h,14) for h in [12,13.6]],alu,True,.35)
loft('Riser',[rect(121,92,17,11),rect(92,58,47,9,0,5),rect(84,44,225,7,0,14)],alu,True,2)
box('Cable cover',(0,34,129),(58,9,176),case,3)
rod('Hinge',(-64,9,220),(64,9,220),22,case)
for side in [-1,1]:
    x=side*65
    rod('End cap',(x,9,220),(x+side*3,9,220),19,alu)
    rod('Bolt',(x+side*3,9,220),(x+side*4,9,220),6,dark)
    box('Yoke',(side*49,-12,220),(22,49,26),case,4)
def screen(name,x,y,z,w,h,d,angle=0):
    obj=box(name,(x,-53+y*cos(.314159)+z*sin(.314159),258-y*sin(.314159)+z*cos(.314159)),(w,h,d),angle[0],angle[1])
    obj.rotation_euler.x=radians(-18)
screen('Back shell',0,8,0,366,23,227,(case,10))
screen('Chamfer',0,-4,0,370,4,231,(alu,1.9))
screen('Front glass',0,-7,0,366,3,227,(glass,1.4))
screen('Status light',146,-9,-106,13,1,2,(led,.4))
screen('Camera',0,-9,106,5,1,4,(case,.45))
for i in range(26):
    screen('Air slot',-100+i*8,19.6,73,3,1,19,(dark,.45))
for i in [-1,1]:
    screen('Volume',i*183,8,-33,2,6,15,(alu,.8))
box('Rear head',(0,68,227),(184,23,92),case,8)
box('Rear display',(0,80,227),(174,3,82),glass,1)
box('Rear mount',(0,44,215),(73,34,41),alu,4)
tube('Power cable',[(0,34,95),(0,42,81),(0,55,58),(0,68,38),(0,68,17)],3.4,dark)
bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=str(Path.cwd()/'Terminal.blend'),compress=True)
print('Terminal parts',len(s.objects))
exec((base/'export.py').read_text(encoding='utf-8-sig').replace('ServiceBar.wash','Terminal.wash'))
