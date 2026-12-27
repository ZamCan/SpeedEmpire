"""Road-conforming height fields for the desert and forest. Metres, Unity Y up."""
import numpy as np
from meshkit import Mesh
class Landscape:
    def __init__(self,road,theme):
        self.centres=np.array([[p['x'],p['z']] for p in road])
        self.right=np.array([[p['rx'],p['rz']] for p in road])
        self.height=np.array([p['y'] for p in road]);self.bank=np.array([p['bank'] for p in road])
        self.half=road[0]['w'];self.theme=theme
    def elevation(self,x,z):
        v=np.array([x,z])-self.centres;k=np.argmin(np.sum(v*v,axis=1));dist=np.linalg.norm(v[k])
        # Give the shoulder a continuous, gentle descent into the scale of each hillside.
        verge=self.height[k]+self.bank[k]*np.clip(v[k]@self.right[k],-self.half,self.half)-1.36
        s=np.clip((dist-self.half-6)/32,0,1);s=s*s*(3-2*s)
        if self.theme=='ridge':h=6+4*np.sin(x*.032+z*.016)+6*np.cos(z*.036)+5*np.sin(x*.009-z*.018)
        else:h=3.2+3.8*np.sin(x*.023+z*.018)+3*np.cos(z*.035+x*.025)
        fade=np.clip((240-max(abs(x),abs(z)))/40,0,1)
        return -.28+fade*max(.03,verge*(1-s)+h*s+.28)
    def bake(self,key):
        m=Mesh();grid=np.arange(-240,241,5);n=len(grid);step=5
        h=np.array([[self.elevation(x,z) for x in grid] for z in grid]);dz,dx=np.gradient(h,step)
        base=m.slot('Sand' if self.theme=='ridge' else 'Moss')
        for j,z in enumerate(grid):
            for i,x in enumerate(grid):
                normal=np.array([-dx[j,i],1,-dz[j,i]]);normal/=np.linalg.norm(normal)
                m.vertices.append((x,h[j,i],z,*normal,x*.12,z*.12))
                if i<n-1 and j<n-1:
                    a=j*n+i;m.faces.extend([(a,a+n,a+1,base),(a+1,a+n,a+n+1,base)])
        m.write(key+'Landscape')
