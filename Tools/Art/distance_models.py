"""Bake distance LODs from the checked-in close meshes. Keep paint and lamp boundaries separate."""
import numpy as np
from meshkit import Mesh, MODELS, read
def reduce(name,cell):
    vertices,faces,slots=read(MODELS/(name+'.ply'));out=Mesh()
    for i,mat in enumerate(slots):
        tris=faces[faces[:,3]==i,:3]
        if not len(tris):continue
        used,original=np.unique(tris.ravel(),return_inverse=True)
        vs=vertices[used];_,groups=np.unique(np.rint(vs[:,:3]/cell).astype(int),axis=0,return_inverse=True)
        counts=np.bincount(groups)
        coarse=np.column_stack([np.bincount(groups,weights=column)/counts for column in vs.T])
        normals=coarse[:,3:6];normals/=np.maximum(1e-8,np.linalg.norm(normals,axis=1,keepdims=True))
        mapped=groups[original].reshape(-1,3)
        keep=(mapped[:,0]!=mapped[:,1])&(mapped[:,1]!=mapped[:,2])&(mapped[:,0]!=mapped[:,2])
        mapped=mapped[keep]
        if not len(mapped):continue
        _,first=np.unique(np.sort(mapped,axis=1),axis=0,return_index=True);mapped=mapped[np.sort(first)]
        referenced,index=np.unique(mapped.ravel(),return_inverse=True)
        base=len(out.vertices);idx=out.slot(mat);out.vertices.extend(coarse[referenced])
        out.faces.extend([(*t,idx) for t in (index.reshape(-1,3)+base)])
    out.write(name+'Far');print(name,len(out.faces))
if __name__=='__main__':reduce('Coupe',.085);reduce('Wheel',.045)
