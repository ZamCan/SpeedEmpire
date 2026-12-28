"""Author metre-scale, Y-up meshes as standard binary PLY. Face material IDs are named in the header."""
import math
import struct
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
MODELS = ROOT / 'Assets/Resources/Coastal/Models'

class Mesh:
    def __init__(self):
        self.vertices = []
        self.faces = []
        self.materials = []

    def slot(self, name):
        if name not in self.materials: self.materials.append(name)
        return self.materials.index(name)

    def polygon(self, points, mat, normal=None):
        p=np.array(points, dtype=float)
        n=np.cross(p[1]-p[0],p[2]-p[0]) if normal is None else np.array(normal,dtype=float)
        if np.linalg.norm(n)<1e-8: return
        n=n/np.linalg.norm(n); start=len(self.vertices); slot=self.slot(mat)
        for i,v in enumerate(p): self.vertices.append((*v,*n,*[(0,0),(1,0),(1,1),(0,1)][i%4]))
        for i in range(1,len(p)-1): self.faces.append((start,start+i,start+i+1,slot))

    def box(self, c, size, mat, yaw=0):
        c=np.array(c); h=np.array(size)*.5
        a=math.radians(yaw); rot=np.array([[math.cos(a),0,math.sin(a)],[0,1,0],[-math.sin(a),0,math.cos(a)]])
        p=[c+rot@(h*np.array(i)) for i in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
        for f in [(0,3,2,1),(4,5,6,7),(0,4,7,3),(1,2,6,5),(3,7,6,2),(0,1,5,4)]: self.polygon([p[i] for i in f],mat)

    def rod(self,a,b,r,mat,sides=8,r2=None):
        a,b=np.array(a),np.array(b); axis=b-a;axis=axis/np.linalg.norm(axis)
        u=np.cross(axis,[0,1,0] if abs(axis[1])<.94 else [1,0,0]);u/=np.linalg.norm(u);v=np.cross(axis,u)
        dirs=[math.cos(2*math.pi*i/sides)*u+math.sin(2*math.pi*i/sides)*v for i in range(sides)]
        lo=[a+r*d for d in dirs];hi=[b+(r if r2 is None else r2)*d for d in dirs]
        for i in range(sides):
            j=(i+1)%sides;self.polygon([lo[i],lo[j],hi[j],hi[i]],mat)
        self.polygon(lo[::-1],mat);self.polygon(hi,mat)

    def write(self,name):
        MODELS.mkdir(parents=True,exist_ok=True)
        path=MODELS/(name+'.ply')
        with path.open('wb') as f:
            h=['ply','format binary_little_endian 1.0']+['comment material '+s for s in self.materials]
            h+=['element vertex '+str(len(self.vertices))]+['property float '+s for s in ['x','y','z','nx','ny','nz','s','t']]
            h+=['element face '+str(len(self.faces)),'property list uchar int vertex_indices','property uchar material_index','end_header']
            f.write(('\n'.join(h)+'\n').encode());f.write(np.asarray(self.vertices,'<f4').tobytes())
            for i,j,k,m in self.faces:f.write(struct.pack('<BiiiB',3,i,j,k,m))

def read(path):
    with Path(path).open('rb') as f:
        mats=[];nv=nf=0
        while True:
            line=f.readline().decode().strip()
            if line.startswith('comment material '):mats.append(line[17:])
            if line.startswith('element vertex '):nv=int(line.split()[-1])
            if line.startswith('element face '):nf=int(line.split()[-1])
            if line=='end_header':break
            if not line:raise ValueError(path)
        vs=np.frombuffer(f.read(nv*32),'<f4').reshape((-1,8)).copy()
        fs=np.array([struct.unpack('<BiiiB',f.read(14))[1:] for _ in range(nf)],dtype=int)
        return vs,fs,mats
