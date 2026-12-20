import numpy as np
from PIL import Image
def edges(a,axis):
    # positions where color changes along axis
    d=np.any(np.diff(a,axis=axis)!=0,axis=2)
    cnt=d.sum(axis=1-axis) if axis==0 else d.sum(axis=0)
    return cnt  # count per boundary index
def fit(cnt):
    best=None
    pos=np.arange(len(cnt))+1.0  # boundary between i and i+1 -> at i+1
    w=cnt.astype(float)
    for s in np.arange(3.0,4.6,0.005):
        for o in np.arange(0,s,0.05):
            ph=((pos-o)/s)%1.0
            dist=np.minimum(ph,1-ph)*s
            score=(w*(dist>0.6)).sum()
            if best is None or score<best[0]: best=(score,s,o)
    return best
def downsample(path):
    a=np.array(Image.open(path).convert('RGB')).astype(int)
    cy=edges(a,0); cx=edges(a,1)
    by=fit(cy); bx=fit(cx)
    return a,bx,by
def sample(a,bx,by):
    _,sx,ox=bx; _,sy,oy=by
    H,W=a.shape[:2]
    nx=int((W-ox)/sx); ny=int((H-oy)/sy)
    out=np.zeros((ny,nx,3),int)
    for j in range(ny):
        for i in range(nx):
            x=int(ox+(i+0.5)*sx); y=int(oy+(j+0.5)*sy)
            out[j,i]=a[min(y,H-1),min(x,W-1)]
    return out
if __name__=='__main__':
    import sys
    for p in sys.argv[1:]:
        a,bx,by=downsample(p); print(p,bx,by)
