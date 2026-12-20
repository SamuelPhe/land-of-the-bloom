import numpy as np
from PIL import Image
def cnts(a):
    dy=np.any(np.diff(a,axis=0)!=0,axis=2).sum(axis=1)
    dx=np.any(np.diff(a,axis=1)!=0,axis=2).sum(axis=0)
    return dx,dy
def fit(cnt,ss=np.arange(3.70,3.80,0.0025)):
    pos=np.arange(len(cnt))+1.0; w=cnt.astype(float); best=None
    for s in ss:
        for o in np.arange(0,s,0.02):
            ph=((pos-o)/s)%1.0; dist=np.minimum(ph,1-ph)*s
            sc=(w*dist**2).sum()/w.sum()
            if best is None or sc<best[0]: best=(sc,s,o)
    return best
def load(path):
    a=np.array(Image.open(path).convert('RGB')).astype(int)
    dx,dy=cnts(a); bx=fit(dx); by=fit(dy)
    _,sx,ox=bx; _,sy,oy=by; H,W=a.shape[:2]
    nx=int((W-ox)/sx); ny=int((H-oy)/sy)
    xs=(ox+(np.arange(nx)+0.5)*sx).astype(int).clip(0,W-1); ys=(oy+(np.arange(ny)+0.5)*sy).astype(int).clip(0,H-1)
    return a[ys][:,xs],bx,by
if __name__=='__main__':
    import sys
    for p in sys.argv[1:]:
        o,bx,by=load(p); print(p,o.shape,bx,by)
        Image.fromarray(o.astype(np.uint8)).resize((o.shape[1]*6,o.shape[0]*6),Image.NEAREST).save('/tmp/r9/ds_'+p.split('/')[-1])
