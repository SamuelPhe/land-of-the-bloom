from PIL import Image
import math
D='/tmp/build/web/assets/'
def orange(p): return p[3]>0 and p[0]>170 and 80<p[1]<170 and p[2]<90
BL={(255,255,255),(161,201,235),(95,102,190),(0,0,0)}
res={}
for n in ['hero_atk','hero_atk_end','hero_combo2','hero_combo2_end','hero_combo3','hero_combo3_end']:
    im=Image.open(D+n+'.png').convert('RGBA'); out=[]
    for f in range(im.width//102):
        fr=im.crop((f*102,0,f*102+102,51)); px=fr.load()
        o=[(x,y) for x in range(55,102) for y in range(51) if orange(px[x,y])]
        if not o: out.append(None); continue
        hx=sum(p[0] for p in o)/len(o); hy=sum(p[1] for p in o)/len(o)
        bl=[(x,y) for x in range(int(hx)+3,102) for y in range(max(0,int(hy)-6),min(51,int(hy)+14)) if px[x,y][:3] in {(161,201,235),(95,102,190)} and px[x,y][3]>0]
        if len(bl)>2:
            mx=sum(p[0] for p in bl)/len(bl); my=sum(p[1] for p in bl)/len(bl); ang=math.degrees(math.atan2(my-hy,mx-hx))
        else: ang=None
        out.append((round(hx,1),round(hy,1),None if ang is None else round(ang),len(o),len(bl)))
    res[n]=out; print(n,out)
