"""Run in Blender with __file__ set. Coordinates in metres, local x right, y up, z forward."""
from pathlib import Path
import bpy, bmesh, math, json
from mathutils import Matrix, Vector
out=Path(__file__).resolve().parents[2]/'Temp'/'fixtures050.json'
collection=bpy.data.collections.new('V050 | training fixtures')
bpy.context.scene.collection.children.link(collection)
parts=[]
palette={'Inox':'A7B0B5','Chrome':'D1DBDE','ABS':'20262B','Trim':'3D474A','Glass':'132431','Ivory':'EFEDE4','Ceramic':'F6F2E4','PP':'D9DED4','Teal':'137F76','Red':'C34728','Amber':'DBA137','Blue':'2462B6','Rubber':'171B20','Stock':'83512E'}
M='Inox'
C='Chrome'
A='ABS'
W='Ivory'
def start(name):
 global bm,materials,label
 label=name;bm=bmesh.new();materials=[]
def finish():
 bmesh.ops.triangulate(bm,faces=list(bm.faces))
 bm.normal_update()
 me=bpy.data.meshes.new(label);bm.to_mesh(me);bm.free()
 obj=bpy.data.objects.new(label,me);collection.objects.link(obj)
 obj.location=(len(parts)%4*3,len(parts)//4*3,0)
 for mat in materials:
  m=bpy.data.materials.get('V050_'+mat) or bpy.data.materials.new('V050_'+mat)
  m.diffuse_color=(*[int(palette[mat][i:i+2],16)/255 for i in (0,2,4)],1)
  m.metallic=.7 if mat in [M,C] else 0
  m.roughness=.3 if mat in [M,C,'Glass'] else .53
  me.materials.append(m)
 def xyz(v):return [round(a,6) for a in (v.x,v.z,v.y)]
 parts.append(dict(name=label,vertices=[x for v in me.vertices for x in xyz(v.co)],groups=[dict(material=m,color=palette[m],indices=[i for p in me.polygons if p.material_index==k for i in reversed(p.vertices[:])]) for k,m in enumerate(materials)]))
def shape(mat,x,y,z,w,h,d,b=.004,kind=None,axis='Z',tilt=0):
 t=bmesh.new()
 if kind is None:
  bmesh.ops.create_cube(t,size=1)
  bmesh.ops.scale(t,vec=(w,d,h),verts=list(t.verts))
 else:
  bmesh.ops.create_cone(t,cap_ends=True,cap_tris=False,segments=22,radius1=w/2,radius2=kind/2,depth=h)
 if b>0:bmesh.ops.bevel(t,geom=[e for e in t.edges if e.calc_face_angle()>.4],offset=min(b,min(w,h,d)*.42),segments=2,affect='EDGES',clamp_overlap=True)
 rot=Matrix.Rotation(math.radians(tilt),3,'Y') @ Matrix.Rotation(math.pi/2 if axis!='Z' else 0,3,axis if axis!='Z' else 'X')
 vmap={v:bm.verts.new(rot@v.co+Vector((x,z,y))) for v in t.verts}
 if mat not in materials:materials.append(mat)
 for f in t.faces:
  face=bm.faces.new([vmap[v] for v in f.verts]);face.material_index=materials.index(mat)
 t.free()
def cyl(m,x,y,z,d,h,top=None,axis='Z'):
 shape(m,x,y,z,d,h,d,.0015,top or d,axis)
B=shape
start('Till')
B(A,0,.016,0,.23,.032,.29,.012);B('Trim',.025,.038,0,.15,.022,.205)
B(A,.036,.117,0,.055,.17,.102,.012,tilt=13)
cyl('Trim',0,.202,0,.053,.205,axis='X')
B(A,0,.255,0,.048,.246,.39,.018,tilt=15)
B('Trim',.034,.26,0,.027,.135,.198,.011,tilt=15)
for i in range(12):B('Rubber',.051,.248,(i-5.5)*.013,.005,.045,.005,.001,tilt=15)
cyl('Teal',-.056,.15,0,.006,.003,axis='Y')
B('Trim',.075,.158,0,.029,.11,.07,tilt=-12)
B(A,.097,.212,0,.035,.115,.215,.012,tilt=-12)
B('Glass',.115,.216,0,.004,.094,.188,.001,tilt=-12)
finish()
start('ReceiptPrinter')
B(A,0,.07,0,.185,.14,.143,.014);B('Trim',0,.139,0,.175,.022,.138)
B('Rubber',-.023,.15,0,.012,.004,.096)
B(W,-.02,.174,0,.002,.049,.079,.0004,tilt=8)
for j in range(4):B('Trim',-.022+j*.0007,.166+j*.005,0,.001,.001,.062,.0002)
B('Teal',-.068,.152,.045,.018,.004,.014);finish()
start('PrepLine')
for z in [-1.28,0,1.28]:
 for x in [-.255,.255]:
  cyl(M,x,.438,z,.044,.745);cyl('Rubber',x,.044,z,.05,.088)
B(M,0,.86,0,.64,.072,2.69,.012);B(C,0,.887,0,.657,.022,2.71)
B(M,-.305,.96,0,.034,.155,2.7);B(M,0,.469,0,.594,.715,2.65)
for i in range(4):
 z=(i-1.5)*.657
 B('Trim',.297,.469,z,.014,.69,.654);B(M,.312,.469,z,.026,.68,.644)
 B('Trim',.327,.756,z,.012,.048,.314);B(C,.339,.772,z,.023,.018,.33)
 for j in range(5):B('Trim',.326,.18+.014*j,z,.004,.005,.38,.001)
for z in [-1.23,0,1.23]:
 B(M,-.47,1.61,z,.035,.98,.039)
 for y in [1.37,1.91]:B(M,-.27,y-.042,z,.42,.051,.025)
for y in [1.37,1.91]:
 B(M,-.265,y,0,.452,.036,2.68)
 B(C,-.04,y,0,.016,.045,2.68)
for z in [-1.04,-.69,-.34,.01,.36]:
 for i in range(2):
  B('PP',-.21,1.45+i*.126,z,.27,.114,.31,.018)
  B('Ivory',-.21,1.508+i*.126,z,.29,.012,.318)
  B('Teal',-.074,1.45+i*.126,z,.003,.034,.112)
for i in range(5):
 z=.22*i
 cyl('Ivory',.021,1.016,z,.157,.236);cyl('Red' if i%2 else 'Amber',.021,1.147,z,.166,.03)
finish()
start('Microwave')
B(W,0,.152,0,.38,.304,.51,.019);B(A,.194,.151,-.047,.016,.253,.38,.008)
B('Glass',.204,.15,-.058,.009,.192,.309)
B(C,.226,.15,.119,.037,.22,.019)
for y in [.083,.167]:cyl('Trim',.201,y,.197,.053,.028,axis='Y')
B('Glass',.192,.248,.197,.012,.047,.085)
for j in range(8):B('Trim',-.06+.015*j,.169,-.256,.006,.135,.002,.001)
finish()
start('WashStation')
B(M,0,.61,0,.51,.45,.33)
B(M,0,.799,-.182,.555,.156,.032)
for x in [-.263,.263]:B(M,x,.799,0,.028,.156,.35)
B(M,0,.799,.158,.553,.155,.032);B(C,0,.727,0,.497,.016,.285)
B(M,0,.86,.204,.553,.044,.092);B(M,0,.947,.249,.56,.2,.026)
cyl('Trim',0,.736,0,.062,.005)
cyl(C,0,1.006,.194,.032,.256);cyl(C,0,1.128,.105,.026,.199,axis='X');cyl(C,0,1.104,.013,.031,.07)
B(C,.052,1.001,.194,.104,.018,.022)
cyl(M,0,.205,0,.065,.405)
for x in [-.235,.235]:cyl(M,x,.199,-.13,.03,.393)
B('Ivory',-.18,1.255,.197,.123,.172,.086,.019);B('Teal',-.18,1.208,.151,.052,.03,.012)
finish()
start('WaterHeater')
B('ABS',0,0,0,.61,.339,.19,.023);B('Glass',0,.005,-.093,.562,.287,.015,.007)
B('Trim',0,-.084,-.105,.255,.066,.009)
for i in [-1,0,1]:cyl('Teal',.072*i,-.084,-.112,.021,.005,axis='X')
for i in [-1,1]:
 x=.18*i
 cyl('Chrome',x,-.42,.032,.021,.512)
 cyl('Red' if i>0 else 'Blue',x,-.203,.032,.04,.046)
 B(M,x,-.66,.077,.022,.024,.106)
finish()
start('DishStack')
for i in range(9):
 y=.036+.022*i
 cyl('Ceramic',0,y,0,.102,.071,.207)
 cyl('Ivory',0,y+.035,0,.21,.007)
cyl('PP',0,.251,0,.187,.003);finish()
start('Condiments')
B('Trim',0,.012,0,.21,.024,.42,.01)
for i,mat in enumerate(['Red','Stock','Amber']):
 z=(i-1)*.133
 cyl('Ceramic',0,.072,z,.112,.11,.124)
 cyl(mat,0,.131,z,.127,.014)
 cyl(C,0,.148,z,.028,.023)
 B(C,.046,.152,z,.011,.082,.011,tilt=28)
finish()
start('SupplyRack')
for x in [-.412,.412]:
 for z in [-.173,.173]:B(M,x,.86,z,.032,1.72,.032)
for i in range(4):
 y=.14+i*.48
 B(M,0,y,0,.88,.039,.39)
 for x in [-.205,.205]:
  B('Blue',x,y+.132,0,.37,.22,.34,.01)
  B('Blue',x,y+.246,0,.391,.027,.36)
  B('Trim',x,y+.176,-.17,.112,.037,.006)
  for j in [-1,1]:B('Blue',x+j*.135,y+.135,-.174,.014,.197,.01)
finish()
out.write_text(json.dumps(dict(items=parts),separators=(',',':')))
print([p['name'] for p in parts],out.stat().st_size)

