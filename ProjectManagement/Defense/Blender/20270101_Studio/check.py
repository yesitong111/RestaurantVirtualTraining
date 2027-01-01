"""Validate rigid mesh contacts in the exact packets read by Unity. Run with Blender -b --python."""
from pathlib import Path
import gzip,struct,numpy as np,itertools
from mathutils import Quaternion
from mathutils.bvhtree import BVHTree
out=Path(__file__).resolve().parents[4]/'Assets/Resources/Procedure'
skip={'Water','Foam','Drop','Liquid','Spill','Highlight'}
def load(path):
    with gzip.open(path,'rb') as stream:
        def get(fmt):return struct.unpack('<'+fmt,stream.read(struct.calcsize('<'+fmt)))
        count,*_=get('I3f')
        for _ in range(count):
            name=stream.read(get('B')[0]).decode()
            n,k=get('II')
            data=stream.read(n*28)
            vertices=np.frombuffer(data,'<f4').reshape((-1,7))[:,:3].copy()
            faces=np.frombuffer(stream.read(4*k),'<u4').reshape((-1,3))
            samples=get('I')[0]
            tracks=np.frombuffer(stream.read(samples*40),'<f4').reshape((10,-1)).T
            if name.split('.')[0] in skip:continue
            # Ignore simulated water in basins / wells, retained food inside its bowl.
            color=np.frombuffer(data,'u1').reshape((-1,28))[:,24:27]
            solids=np.any(abs(color[faces[:,0]].astype(int)-[48,130,153])>3,axis=1)
            faces=faces[solids]
            yield name,vertices,faces.tolist(),tracks
def verify(path):
    sets=list(load(path))
    cache={}
    hits={}
    for f in range(541):
        trees=[]
        for key,v,faces,tracks in sets:
            pos=tracks[min(f,len(tracks)-1)]
            tag=pos.tobytes()
            if key not in cache or cache[key][0]!=tag:
                x,y,z,w=pos[3:7]
                rot=np.array(Quaternion((w,x,y,z)).to_matrix())
                data=(v*pos[7:])@rot.T+pos[:3]
                cache[key]=(tag,BVHTree.FromPolygons(data.tolist(),faces,all_triangles=True))
            trees.append((key,len(tracks),cache[key][1]))
        for (a,na,t),(b,nb,u) in itertools.combinations(trees,2):
            if na==nb==1:continue
            if t.overlap(u):hits.setdefault(a+' vs '+b,[]).append(f/30)
    print(path.stem,541,"frames",[(pair,min(ts),max(ts),len(ts)) for pair,ts in hits.items()],flush=True)
    return not hits
results=[verify(path) for path in sorted(out.glob('*.pgdemo')) if path.stem!="Welcome"]
assert len(results)==9 and all(results)
print("PASS 9 x 541 frames")
