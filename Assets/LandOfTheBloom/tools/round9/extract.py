import sys; sys.path.insert(0,'/tmp/r9')
import numpy as np
from PIL import Image
from scipy import ndimage
import grid2
U='/mnt/user-data/uploads/'
BG=np.array([110,110,110])
def is_shadow(px):
    r,g,b=px[...,0],px[...,1],px[...,2]
    return (abs(g-b)<=2)&(r-g>=8)&(r-g<=20)&(r>=78)&(r<=104)
def to_rgba(o, keep_largest=True, center=None):
    H,W=o.shape[:2]
    bgm=np.all(np.abs(o-BG)<=3,axis=2)
    sh=is_shadow(o); sh[:int(H*0.6)]=False
    m=~bgm & ~sh
    lab,n=ndimage.label(m, structure=np.ones((3,3)))
    if n>1:
        sizes=ndimage.sum(m,lab,range(1,n+1))
        if center is not None:
            cy,cx=center; keep=set()
            # component containing/nearest center + any large
            big=sizes.max()
            for i,s in enumerate(sizes):
                ys,xs=np.nonzero(lab==i+1)
                touches_edge = xs.min()==0 or xs.max()==W-1 or ys.min()==0
                if s>=0.25*big and not (touches_edge and s<0.6*big): keep.add(i+1)
        else:
            big=sizes.max(); keep={i+1 for i,s in enumerate(sizes) if s>=0.08*big}
        m=np.isin(lab,list(keep))
    rgba=np.zeros((H,W,4),np.uint8); rgba[...,:3]=o; rgba[...,3]=m*255
    im=Image.fromarray(rgba); bb=im.getbbox(); return im.crop(bb)
def single(name):
    o,_,_=grid2.load(U+name); return to_rgba(o, center=(o.shape[0]//2,o.shape[1]//2))
def sheet():
    a=np.array(Image.open(U+'87169dd2-image.png').convert('RGB')).astype(int)
    red=(a[...,0]>200)&(a[...,1]<60)&(a[...,2]<60)
    lab,n=ndimage.label(red); boxes=ndimage.find_objects(lab)
    boxes=[b for b in boxes if (b[0].stop-b[0].start)>30 and (b[1].stop-b[1].start)>30]
    nb=[]
    for b in boxes:
        y0,y1,x0,x1=b[0].start,b[0].stop,b[1].start,b[1].stop
        rr=red[y0:y1,x0:x1].sum(axis=1); cuts=[y0]
        for i in range(8,y1-y0-8):
            if rr[i]>0.6*(x1-x0) and y0+i-cuts[-1]>20: cuts.append(y0+i)
        cuts.append(y1)
        for c0,c1 in zip(cuts,cuts[1:]): nb.append((slice(c0,c1),slice(x0,x1)))
    boxes=nb
    b2=a.copy(); b2[red]=BG
    Image.fromarray(b2.astype(np.uint8)).save('/tmp/r9/sheet_nored.png')
    o,bx,by=grid2.load('/tmp/r9/sheet_nored.png')
    _,sx,ox=bx; _,sy,oy=by
    out=[]
    for b in boxes:
        y0,y1,x0,x1=b[0].start,b[0].stop,b[1].start,b[1].stop
        gx0=int(np.ceil((x0+4-ox)/sx)); gx1=int((x1-4-ox)/sx); gy0=int(np.ceil((y0+4-oy)/sy)); gy1=int((y1-4-oy)/sy)
        c=o[gy0:gy1,gx0:gx1]
        out.append(((y0,x0),to_rgba(c,center=(c.shape[0]//2,c.shape[1]//2))))
    out.sort(key=lambda t:(t[0][0]//60,t[0][1]))
    return out
if __name__=='__main__':
    ims=[('golem',single('2041831a-image.png')),('cav',single('dd3f0c3d-image.png')),('reaper',single('f0c067a1-image.png'))]
    for i,(p,im) in enumerate(sheet()): ims.append((f's{i}_{p}',im))
    W=sum(im.width+6 for _,im in ims); H=max(im.height for _,im in ims)
    c=Image.new('RGBA',(W,H+2),(60,90,60,255)); x=0
    for n,im in ims: c.paste(im,(x,H-im.height),im); x+=im.width+6; print(n,im.size)
    c.resize((c.width*4,c.height*4),Image.NEAREST).save('/tmp/r9/extract_prev.png')
    import pickle; pickle.dump([(n,np.array(im)) for n,im in ims],open('/tmp/r9/extracted.pkl','wb'))
