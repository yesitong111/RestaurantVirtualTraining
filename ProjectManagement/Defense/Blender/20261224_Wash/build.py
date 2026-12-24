exec(compile(open('common.py',encoding='utf-8-sig').read(),'common.py','exec'))
def base(x,w):
    for d in (-1,1):
        box('Apron',(x,d*293,789),(w,12,58),steel,2)
        box('Return',(x+d*(w/2-7),0,789),(12,576,58))
        u=x+d*(w/2-35)
        for y in (-257,257):
            rod('Foot',(u,y,0),(u,y,14),22,dark)
            rod('Leveler',(u,y,14),(u,y,42),16,polish)
            rod('Post',(u,y,40),(u,y,770),21)
            for z in (41,735): rod('Collar',(u,y,z),(u,y,z+24),22.5,polish)
        rod('Side brace',(u,-257,170),(u,257,170),13)
    rod('Rear brace',(x-w/2+35,268,175),(x+w/2-35,268,175),13)
    box('Upstand',(x,294,904),(w,11,175),steel,3)
    box('Fold',(x,290,992),(w,18,9),steel,2)
    box('Front hem',(x,-291,816),(w,18,6),polish,2)

group('01 Double bowl')
base(-300,1200)
rod('Front rail',(-865,-257,370),(265,-257,370),14)
def sink(x,label):
    # A continuous rolled rim, radiused basin bottom and open central outlet.
    profile=[(600,600,820,.3,0),(568,500,820,42,-25),(557,489,822,37,-25),
      (549,481,825,34,-25),(540,472,824,31,-25),(531,463,820,30,-25),
      (525,457,812,30,-25),(523,455,800,30,-25),(511,443,565,32,-25),
      (507,439,552,34,-25),(495,427,543,35,-25),(475,407,538,39,-25),(450,382,537,42,-25)]
    rings=[rect(w,d,h,r,x,y,7) for w,d,h,r,y in profile]
    rings.extend([ring(r,h,x,-25) for r,h in [(105,534),(62,533),(58,532),(54,527),(49,525),(47,514)]])
    loft(label,rings,steel,sheet=1.6)
    loft('Drain ring',[ring(r,h,x,-25) for r,h in [(60,533),(57,534),(52,531),(46,530),(41,525),(41,516)]],polish,sheet=1)
    rod('Drain throat',(x,-25,510),(x,-25,516),43,dark)
    rod('Strainer hub',(x,-25,517),(x,-25,529),9,polish)
    for i in range(12):
        a=i*pi/6
        rod('Strainer spoke',(x+7*cos(a),-25+7*sin(a),522),(x+42*cos(a),-25+42*sin(a),525),2.4,polish,edge=0,n=8)
    rod('Waste socket',(x,-25,487),(x,-25,511),50)
    for z in [472,425]: rod('Compression ring',(x,-25,z),(x,-25,z+16),35,pipe)
    pts=[(x,-25,490)]+[(x,32-57*cos(t*pi/24),329-57*sin(t*pi/24)) for t in range(25)]
    pts+=[(x,130-41*cos(t*pi/32),348+41*sin(t*pi/32)) for t in range(17)]+[(x,298,389)]
    tube('Trap',pts,24,pipe)
    y=251
    for r,b,h,m in [(34,821,824,dark),(33,824,833,polish),(24,833,936,steel),(21,936,943,polish),(16,943,956,polish)]:
        rod('Tap base',(x,y,b),(x,y,h),r,m,n=40)
    pts=[(x,y,956)]+[(x,135+116*cos(t*pi/36),1100+116*sin(t*pi/36)) for t in range(37)]+[(x,19,1053)]
    tube('Swan neck '+label,pts,12,polish)
    rod('Aerator',(x,19,1046),(x,19,1073),14,steel)
    rod('Outlet',(x,19,1045),(x,19,1047),11,dark)
    rod('Tap spindle',(x,y,889),(x+35,y,889),22,polish)
    rod('Seal',(x+35,y,889),(x+38,y,889),20,dark)
    lever=link(label+' Lever',None,(x+38,y,889))
    rod('Valve',(0,0,0),(16,0,0),22,steel,lever)
    box('Paddle',(11,0,44),(8,16,79),polish,3,lever)
    pivot(lever,38,(1,5,17,31,44,110))
    link(label+' Flow',None,(x,19,1044))
sink(-600,'Rinse L')
sink(0,'Wash R')
group('02 Shelving')
for z in [1410,1750]:
    box('Shelf',(0,145,z-14),(1800,310,28),steel,3)
    box('Turned lip',(0,294,z+9),(1800,9,21),steel,2)
    for x in (-822,-286,286,822):
        box('Wall plate',(x,293,z-112),(39,10,169))
        box('Flange',(x,144,z-32),(37,296,8))
        mesh('Gusset',[(x,19,z-36),(x,287,z-192),(x,287,z-36)],[(0,1,2)],steel,1,sheet=4)
        for a in (60,170): rod('Anchor',(x+12,284,z-a),(x+12,290,z-a),4,polish,n=6)
def tub(name,w,d,h,m,p):
    profile=[(w-42,d-37,0),(w-33,d-28,4),(w-14,d-14,h-17),(w,d,h-15),(w,d,h-3),
        (w-4,d-4,h),(w-17,d-17,h),(w-21,d-21,h-5),(w-40,d-35,11),(w-48,d-43,7)]
    return loft(name,[rect(a,b,c,14) for a,b,c in profile],m,True,pos=p)
tub('Clean cutlery box',320,208,134,white,(-330,121,1410))
group('03 Scrap station')
base(601,598)
loft('Hopper flange',[rect(w,d,z,r,601,0,7) for w,d,z,r in [(598,600,820,.3),(408,492,820,12),(402,486,822,10),(393,477,823,8),(382,466,819,6),(378,462,814,5)]],steel,sheet=2)

# Isolated chutes, with the divider directly below the pivot.
def chute(name,side,outwidth,outdepth,z):
    a=1 if side>0 else -1
    loft(name,[rect(w,d,h,4,601,y*a) for w,d,h,y in
        [(378,229,814,116),(378,229,702,116),(outwidth,outdepth,z,128),(outwidth,outdepth,z-20,128)]],steel,sheet=2)
chute('Soup funnel',-1,66,66,578)
chute('Dry chute',1,281,151,586)
tub('Liquid bin',441,235,531,wet,(601,-128,0))
tub('Solids bin',441,235,531,dry,(601,128,0))
for y in [-128,128]:
    for d in [-1,1]: box('Moulded grip',(601+d*223,y,487),(26,112,22),dark,6)
    link('Catch',None,(601,y,520))
rod('Axle',(403,0,826),(799,0,826),5.5,polish)
for x in [405,797]:
    box('Bearing block',(x,0,825),(10,36,16),steel,3)
    rod('Bearing cap',(x-6,0,826),(x+6,0,826),8,polish,n=8)
for x in [417,785]:
    box('Basket ledge',(x,-181,816),(11,47,4),polish,.55)
    box('Rubber rest',(x,-181,819),(10,36,1.9),dark,.4)
group('04 Pivot basket')
hinge=link('Tip toward wall',None,(601,0,826))
pivot(hinge,-121)
# Build a pierced sheet with shared borders. All panel coordinates local to the axle.
def sieve(name,a,b,c,d,nx,ny):
    vs=[]; fs=[]
    a,b,c,d=map(Vector,[a,b,c,d])
    def interp(u,v):return a.lerp(b,u).lerp(d.lerp(c,u),v)
    for j in range(ny):
        for i in range(nx):
            k=len(vs)
            for inner in (False,True):
                for q in range(8):
                    x,y=cos(q*pi/4),sin(q*pi/4)
                    r=.267 if inner else .5/max(abs(x),abs(y))
                    vs.append(interp((i+.5+x*r)/nx,(j+.5+y*r)/ny))
            for q in range(8):
                t=(q+1)%8
                fs.append((k+q,k+t,k+8+t,k+8+q))
    obj=mesh(name,vs,fs,steel,par=hinge,sheet=1.15)
    bm=bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.00001)
    bm.to_mesh(obj.data)
    bm.free()
sieve('Basket base',(-176,-168,-99),(176,-168,-99),(176,-12,-99),(-176,-12,-99),34,15)
sieve('Front screen',(-176,-214,-5),(176,-214,-5),(176,-168,-99),(-176,-168,-99),34,10)
sieve('Rear screen',(-176,-12,-99),(176,-12,-99),(176,-6,-5),(-176,-6,-5),34,9)
for x in [-176,176]:
    mesh('Basket cheek',[(x,-214,-5),(x,-168,-99),(x,-12,-99),(x,-6,-5)],[(0,1,2,3)],steel,par=hinge,sheet=1.4)
    box('Folded side',(x*1.024,-108,-4),(13,214,4),polish,1,hinge)
    rod('Hinge knuckle',(x-7,0,0),(x+7,0,0),8,steel,hinge)
box('Lift edge',(0,-213,-4),(359,9,7),polish,2,hinge)
box('Back fold',(0,-5,-4),(356,7,7),polish,1,hinge)
tube('Lift loop',[(-54,-213,0),(-54,-213,18),(-48,-213,23),(48,-213,23),(54,-213,18),(54,-213,0)],4,polish,hinge)
for x in [-54,54]: rod('Weld',(x,-213,-1),(x,-213,3),6,steel,hinge)
s.frame_start=1
s.frame_end=110
s.render.fps=30
s.frame_set(1)
for f,n in [(1,'Collect'),(20,'Lift'),(40,'Discharge'),(65,'Return'),(89,'Ready')]:
    s.timeline_markers.new(n,frame=f)

# Separate review set, excluded from equipment export.
studio=group('Review only')
tile=material('Ceramic',(.58,.61,.62),.03,.24)
floor=material('Stone',(.21,.23,.245),.04,.46)
grout=material('Grout',(.067,.076,.081))
box('Wall',(0,324,1350),(5600,29,3200),grout)
def grid(name,n,m,step,side,depth,mat):
    ob=box(name,(-step*n/2,305 if side else -step*m+step/2+310,step/2 if side else -depth/2),
           (step-3.6,depth,step-3.6) if side else (step-3.6,step-3.6,depth),mat,.8)
    for count,v in [(n+1,(step,0,0)),(m,(0,0,step) if side else (0,step,0))]:
        mod=ob.modifiers.new('Tiles','ARRAY')
        mod.use_relative_offset=False
        mod.use_constant_offset=True
        mod.constant_offset_displace=mm(v)
        mod.count=count
grid('Wall tiles',34,20,150,True,10,tile)
grid('Floor',26,20,200,False,12,floor)
box('Floor backing',(0,-1950,-20),(5700,4800,15),grout)
exec(compile(open('lights.py',encoding='utf-8-sig').read(),'lights.py','exec'))
s.camera=camera('Overview',(1230,-3550,1900),(0,0,912),58)
camera('Operator',(40,-1380,2280),(0,0,842),36)
camera('Tip view',(1050,-794,1550),(573,-16,852),58)
camera('Chutes',(1620,-1120,720),(611,0,430),59)
print('Wash assembly',len(s.objects),'objects',sum(len(o.data.polygons) for o in s.objects if o.type=='MESH'),'base faces')
bpy.ops.wm.save_as_mainfile(filepath=str(Path.cwd()/'02_Wash.blend'),compress=True)
