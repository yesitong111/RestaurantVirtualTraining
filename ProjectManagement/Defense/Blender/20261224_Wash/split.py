"""Create the approved split counter from the archived draft. Run in the empty file."""
from pathlib import Path
source=Path('front.py').read_text(encoding='utf-8-sig')
source=source.replace('    x=side*213',"""    group('05 Sanitizer' if side<0 else '05 Drinks')
    x=side*213""").replace("door=link('Cabinet door',","door=link('SterilizerDoor' if side<0 else 'CoolerDoor',")
source=source.replace("radians(side*a)","radians(side*a if side<0 else 0)")
source=source[:source.index("box('Panel'")]+"""
    box('Panel',(x,-30,807),(421,500,65),graphite,4)
    box('Display',(x,-282,807),(128,4,39),dark)
    color=material('Warm' if side<0 else 'Cold',(.94,.38,.06) if side<0 else (.07,.58,.92))
    for u in [-87,87]:
        rod('Button',(x+u,-281,807),(x+u,-286,807),10,steel)
        rod('Indicator',(x+u,-286,807),(x+u,-287,807),3,color)
    if side>0:
        for i in range(6):
            box('Vent',(x+137,-283,787+8*i),(59,4,4),steel,1)
        for j,z in enumerate((157,336,515)):
            tint=material('Drink'+str(j),[(.04,.34,.37),(.83,.35,.08),(.35,.055,.04)][j],.3,.25)
            for i in range(-2,3):
                px=x+i*68
                rod('Can',(px,-130,z),(px,-130,z+119),30,tint,edge=3)
                rod('Label',(px,-130,z+41),(px,-130,z+76),30.3,white)
                rod('Lid',(px,-130,z+119),(px,-130,z+122),28,polish)
"""+source[source.index("group('06"):]
exec(compile(source.replace("03_Counter.blend","04_Split.blend"),'split-counter','exec'))
assert len([o for o in s.objects if o.name=='SterilizerDoor'])==1
print('Independent units',[(c.name,len(c.objects)) for c in s.collection.children][:3])
