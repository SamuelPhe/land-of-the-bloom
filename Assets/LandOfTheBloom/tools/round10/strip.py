# Hapus pedang bawaan dari frame serangan Aren -> varian _nw (tanpa senjata) dan _arc (tanpa bilah, busur tebasan tetap)
from PIL import Image
import math, json, sys
D=sys.argv[1] if len(sys.argv)>1 else '/tmp/build/web/assets/'
def orange(p): return p[3]>0 and p[0]>170 and 80<p[1]<170 and p[2]<90
BLADE={(161,201,235),(95,102,190),(255,255,255),(0,0,0),(88,194,255),(42,83,176),(35,23,135),(159,149,171)}
hands={}
for n in ['hero_atk','hero_atk_end','hero_combo2','hero_combo2_end','hero_combo3','hero_combo3_end']:
    im=Image.open(D+n+'.png').convert('RGBA'); N=im.width//102
    nw=im.copy(); arc=im.copy(); H=[]; prev=None
    for f in range(N):
        fr=im.crop((f*102,0,f*102+102,51)); px=fr.load()
        o=[(x,y) for x in range(55,102) for y in range(51) if orange(px[x,y])]
        if o:
            hx=sum(p[0] for p in o)/len(o); hy=sum(p[1] for p in o)/len(o)
            bl=[(x,y) for x in range(int(hx)+3,102) for y in range(max(0,int(hy)-6),min(51,int(hy)+14)) if px[x,y][:3] in {(161,201,235),(95,102,190)} and px[x,y][3]>0]
            ang=math.degrees(math.atan2(sum(p[1] for p in bl)/len(bl)-hy,sum(p[0] for p in bl)/len(bl)-hx)) if len(bl)>2 else 20
            h=(hx,hy,ang)
        elif n.endswith('_end') and f==1 and prev: h=(prev[0]-4,prev[1]-4,prev[2]+6)
        else: h=None
        lim = (h[0]+1.5) if h else ((H[0][0]-2) if H and H[0] else None)
        for x in range(102):
            for y in range(51):
                p=px[x,y]
                if p[3]==0 or lim is None: continue
                kill=False; keeparc=False
                if x>lim:
                    if p[:3] in BLADE or orange(p): kill=True
                    if h and y<h[1]+3: kill=True
                    if h and p[:3]==(255,255,255) and y<h[1]-3: keeparc=True
                if h and p[:3]==(255,255,255) and x>h[0]-8 and y<h[1]-4: kill=True; keeparc=True
                if h and p[:3]==(255,255,255) and x>h[0]-2 and y>h[1]+2: kill=True; keeparc=False
                if x>55 and orange(p): kill=True; keeparc=False
                if h and abs(x-h[0])<=4 and abs(y-h[1])<=4 and p[:3] in {(88,194,255),(42,83,176),(161,201,235),(95,102,190),(35,23,135)}: kill=True; keeparc=False
                if kill:
                    nw.putpixel((f*102+x,y),(0,0,0,0))
                    if not keeparc: arc.putpixel((f*102+x,y),(0,0,0,0))
        H.append(None if h is None else [round(h[0]-51,1),round(h[1]-51,1),round(h[2])]); prev=h
    nw.save(D+n+'_nw.png'); arc.save(D+n+'_arc.png'); hands[n.replace('hero_','')]=H
json.dump(hands,open('/tmp/r10/hands.json','w')); print(hands)
