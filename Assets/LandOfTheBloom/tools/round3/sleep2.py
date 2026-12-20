from PIL import Image
import numpy as np
A='/tmp/build/web/assets/'
b=Image.open(A+'prop_bed.png').convert('RGBA'); d=Image.open(A+'npc_blacksmith_idle.png').convert('RGBA').crop((0,0,66,92))
D=np.array(d).astype(int)
# eyes in full-res frame: find sclera (very light, low saturation) in rows 20-45
mask=np.zeros(D.shape[:2],bool)
for y in range(20,45):
  for x in range(10,56):
    r,g,bb,a=D[y,x]
    if a>200 and r>215 and g>215 and bb>205: mask[y,x]=True
ys,xs=np.nonzero(mask); print('eye px',len(ys), ys.min() if len(ys) else None, ys.max() if len(ys) else None, xs.min() if len(xs) else None, xs.max() if len(xs) else None)
# skin sample: pixel just below eyes center-ish
skin=None
for y in range(ys.max()+2, ys.max()+6):
  r,g,bb,a=D[y,33]
  if a>200 and r>180 and g>120 and bb<170: skin=(r,g,bb); break
print('skin',skin)
if skin is None: skin=(232,170,130)
# for each eye blob region (left/right), fill bounding box rows with skin, draw a line
for side in [xs<33, xs>=33]:
  ex,ey=xs[side],ys[side]
  if len(ex)==0: continue
  x0,x1,y0,y1=ex.min()-1,ex.max()+1,ey.min()-2,ey.max()+1
  for y in range(y0,y1+1):
    for x in range(x0,x1+1):
      if D[y,x,3]>0: D[y,x,:3]=skin
  ly=(y0+y1)//2+1
  for x in range(x0,x1+1): D[ly,x,:3]=(70,40,30)
  D[ly-1,x0,:3]=(70,40,30); D[ly-1,x1,:3]=(70,40,30)
# sick tint: slightly pale/greenish
face=D.copy()
d2=Image.fromarray(np.clip(D,0,255).astype('uint8'))
head=d2.crop((8,0,58,50)); s=0.62
hw,hh=int(head.width*s),int(head.height*s); head=head.resize((hw,hh),Image.NEAREST)
H=np.array(head).astype(int)
# dark bloom veins on cheek
top=8; W=b.width; Hh=b.height+top
c=Image.new('RGBA',(W,Hh),(0,0,0,0)); c.alpha_composite(b,(0,top))
blank=21+top
hx=(W-hw)//2; hy=blank+7-hh
c.alpha_composite(Image.fromarray(H.astype('uint8')),(hx,hy))
C=np.array(c)
vein=(60,30,80,255)
for (x,y) in [(hx+8,hy+20),(hx+7,hy+21),(hx+6,hy+21),(hx+7,hy+22),(hx+5,hy+22)]:
  C[y,x]=vein
c=Image.fromarray(C)
# body bump under blanket: draw slightly lighter ridge
cover=b.crop((0,21,W,b.height)); c.alpha_composite(cover,(0,blank))
C=np.array(c).astype(int)
for x in range(16,50):
  y=blank+3+int(2*np.sin((x-16)/34*np.pi))*-1
  if C[y,x,3]>0: C[y,x,:3]=np.clip(C[y,x,:3]*1.25,0,255)
c=Image.fromarray(C.astype('uint8'))
c.save('/tmp/art/prop_bed_sleep.png')
c.resize((W*6,Hh*6),Image.NEAREST).save('/tmp/prev/sleep.png')
print(W,Hh)
