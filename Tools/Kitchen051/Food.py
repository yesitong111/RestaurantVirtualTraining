"""Run with Blender's runpy. Geometry in metres. Uses the fixture exporter in Store050."""
from pathlib import Path
src=Path(__file__).resolve().parents[1]/'Store050'/'equipment.py'
exec(src.read_text(encoding="utf-8-sig").split("start('Till')")[0].replace('V050 | training fixtures','Kitchen 051').replace('V050_', 'Food051_'))
out=out.with_name("food051.json")
import random
from math import pi,sin,cos
random.seed(51)
palette.update(Skin='E9B682',Joint='C98E67',Flesh='DFAC87',Ginger='E4AF49',Garlic='F2DEC0',Pith='FFAD68',
 SkinRed='C93821',Gel='AD2B16',Seed='FFD277',Leaf='397432',Vein='8CAA47',Stem='B2C970',Egg='F8ECD2',Beef='B74538',
 Fat='F3C7AB',Ear='39201D',Bean='EFC680',Broth='DBA240',Bone='EDD5B6',Pouch='EACF89',DeepRed='8A241F')
def ball(mat,x,y,z,w,h,d,rot=0,style='',n=18):
 t=bmesh.new()
 bmesh.ops.create_uvsphere(t,u_segments=n,v_segments=max(6,n//2),radius=.5)
 R=Matrix.Rotation(rot,3,'Z')
 vs={}
 for v in t.verts:
  a,b,c=v.co;angle=math.atan2(b,a)
  r=1+.015*sin(5*angle+3*c)
  if style=='tomato':
   r+=.039*cos(6*angle)*(.65+c)
   c-=.13*max(0,c*2)**10
  if style=='pear':r*=1-.73*b
  if style=='chunk':r+=.13*cos(4*angle+2*c)+.045*sin(6*c)
  if style=='chicken':r*=1+.17*cos(2*angle)+.015*sin(30*angle)
  vs[v]=bm.verts.new(R@Vector((a*w*r,b*d*r,c*h))+Vector((x,z,y)))
 if mat not in materials:materials.append(mat)
 for f in t.faces:
  face=bm.faces.new([vs[v] for v in f.verts]);face.material_index=materials.index(mat);face.smooth=True
 t.free()
def tube(mat,a,b,d,e):
 v=Vector(b)-Vector(a)
 t=bmesh.new()
 bmesh.ops.create_cone(t,cap_ends=True,cap_tris=False,segments=14,radius1=d*.5,radius2=e*.5,depth=v.length)
 R=Vector((0,0,1)).rotation_difference(Vector((v.x,v.z,v.y)))
 vs={p:bm.verts.new(R@p.co+Vector(((a[0]+b[0])/2,(a[2]+b[2])/2,(a[1]+b[1])/2))) for p in t.verts}
 if mat not in materials: materials.append(mat)
 for f in t.faces:
  face=bm.faces.new([vs[p] for p in f.verts]);face.material_index=materials.index(mat);face.smooth=True
 t.free()
start("Hen")
ball('Skin',0,0,0,.14,.129,.26,0,'chicken',40)
for i in [-1,1]:
 ball('Flesh',i*.034,.033,.003,.084,.076,.159,i*.146,'pear',26)
 ball('Skin',i*.067,-.003,.053,.067,.088,.121,i*.21,'pear',26)
 tube('Skin',(i*.066,.021,.061),(i*.043,.055,.139),.061,.023)
 ball('Joint',i*.043,.055,.139,.028,.029,.032)
 ball('Skin',i*.067,.011,-.061,.056,.063,.086,i*.27,'pear',22)
 tube('Flesh',(i*.077,.014,-.082),(i*.095,-.026,-.009),.028,.019)
 tube('Joint',(i*.095,-.026,-.009),(i*.081,-.04,-.068),.016,.007)
finish()
start("Ginger")
for x,z,a in [(0,0,0),(-.015,.015,.8),(.013,.02,-.7),(.016,-.021,.6)]:
 ball('Ginger',x,0,z,.023,.02,.037,a,'chunk')
finish()
start("Garlic")
for i in range(6):
 a=i*pi/3
 ball('Garlic',.016*sin(a),.003*cos(a),.016*cos(a),.014,.016,.024,-a,'pear')
finish()
start("SpiceTin")
B(M,0,.003,0,.138,.006,.134)
for i in [-1,1]:
 B(M,0,.033,.065*i,.134,.064,.004)
 B(M,.066*i,.033,0,.005,.064,.13)
 for j in range(10):
  for y in [.017,.033,.049]:
   cyl('Trim',i*.0686,y,(j-4.5)*.011,.005,.001,axis='Y')
 B(C,.066*i,.064,0,.008,.005,.136)
finish()
start("TinLid")
B(M,-.069,0,0,.142,.007,.14)
cyl(C,0,0,0,.012,.127,axis='X')
for i in [-1,1]:B(A,-.069,.012,i*.022,.009,.022,.008)
B(A,-.069,.024,0,.01,.007,.052)
finish()
start("VineTomato")
ball('SkinRed',0,.037,0,.087,.073,.087,0,'tomato',36)
for j in range(6):
 a=j*pi/3
 ball('Leaf',.012*sin(a),.066,.012*cos(a),.008,.005,.031,-a,'pear',12)
tube('Stem',(0,.064,0),(.004,.079,.005),.006,.003)
finish()
start("RoundSlice")
cyl('SkinRed',0,.005,0,.087,.010)
cyl('Pith',0,.0101,0,.076,.001)
for j in range(5):
 a=2*pi*j/5
 ball('Gel',.024*sin(a),.0106,.024*cos(a),.026,.002,.021,-a,'chunk',16)
 for k in [-1,0,1]:
  t=a+k*.247
  ball('Seed',.024*sin(t),.0116,.024*cos(t),.0023,.001,.004,-t,'pear',10)
ball('Pith',0,.011,0,.018,.0018,.018)
finish()
start('Garnishes')
for i in range(4):
 a=i*.5-.7
 x=.043+.027*sin(a);z=.003+.042*cos(a)
 ball('Leaf',x,.011+i*.004,z,.044,.013,.066,-a,'chunk')
 tube('Stem',(.044,.009+i*.004,-.019),(x,.021+i*.004,z+.016),.012,.002)
 for j in [-1,1]:tube('Vein',(x,.019+i*.004,z),(x+j*.015,.018+i*.004,z+.013),.002,.001)
for i in range(5):
 for k in range(3):
  a=i*.35
  tube('Ear',(-.062+i*.009,.012+.005*sin(k*3+i),-.078+.014*k),(-.061+i*.009,.012+.005*sin(k*3+3+i),-.064+.014*k),.008,.008)
for i in range(3):
 for j in range(4):ball('Bean',.022+i*.019+.003*sin(j),.012+i*.004+j*.001,-.074+j*.012,.02,.016,.022,i*.25,'chunk',12)
ball('Egg',-.009,.019,-.078,.026,.035,.026,0,'pear',22)
finish()
start('BeefRolls')
for i in range(4):
 x=(i-1.5)*.026;z=.008*sin(i)
 cyl('Beef',x,.015,z,.026,.064,axis='X')
 for j in range(3):tube('Fat',(x-.009,.023,z-.024+j*.017),(x+.01,.023,z-.013+j*.017),.003,.002)
 for side in [-1,1]:
  for k in range(12):
   a=k*.66;b=(k+1)*.66;r=.002+.00068*k
   tube('Fat',(x+cos(a)*r,.015+sin(a)*r,z+.032*side),(x+cos(b)*(r+.00068),.015+sin(b)*(r+.00068),z+.032*side),.0018,.0017)
finish()
start('ChickenPieces')
for i in range(5):
 a=i*pi*.4
 x=.034*sin(a);z=.026*cos(a)
 ball('Flesh',x,.016,z,.038,.027,.033,a,'chunk')
 ball('Skin',x,.026,z,.041,.015,.03,a,'chunk')
 ball('Bone',x+.009,.033,z,.01,.005,.009)
finish()
start("ChefKnife")
B(C,0,.046,0,.003,.081,.176,.001)
B(M,0,.007,0,.002,.009,.173,.0006)
B(A,0,.071,-.144,.024,.031,.129,.009)
for i in range(3):cyl(C,0,.071,-.112-i*.033,.006,.025,axis='Y')
finish()
start("Pouch")
B('Pouch',0,0,0,.024,.132,.10,.011)
for i in [-1,1]:
 B('Pouch',0,i*.069,0,.006,.012,.103,.002)
 B('Pouch',0,0,i*.051,.006,.143,.006,.002)
finish()
start("Scallions")
for i in range(3):
 x=(i-1)*.012
 tube("Stem",(x,0,-.044),(x,.002,.002),.013,.012)
 tube("Leaf",(x,.002,.002),(x+.004,.005,.043),.012,.01)
finish()
start("Luncheon")
palette.update(Ham='C97365')
for i in range(2):
 z=(i-.5)*.032
 B('Ham',i*.013,.007+i*.012,z,.087,.012,.053,.006)
 for j in range(19):ball('Fat',i*.013+random.uniform(-.038,.038),.013+i*.012,z+random.uniform(-.021,.021),.0017,.0005,.002,n=8)
finish()
out.write_text(json.dumps(dict(items=parts),separators=(',',':')))
scene=bpy.data.scenes.new('Food kit')
scene.collection.children.link(collection)
for i,o in enumerate(collection.objects):o.location=((i%4)*.35,(i//4)*.4,0)
dest=src.parents[1]/'Kitchen051'/'Food.blend'
if not dest.exists():bpy.data.libraries.write(str(dest),{scene},compress=True)
bpy.data.scenes.remove(scene)
print([x['name'] for x in parts])
