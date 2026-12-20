# Veyr: animasi bersenjata (pedang gelap) buatan sendiri di atas sprite MEMORIA MZ_Evil1_5 (sheet hanya punya frame jalan)
import json, math, sys
sys.path.insert(0, '/tmp/r12')
import numpy as np
from PIL import Image, ImageDraw
from walk import synth_walk
OUT = '/tmp/build/web/assets/'; MAN = '/tmp/build/web/assets.js'; C = 96
pre = 'window.MANIFEST='; M = json.loads(open(MAN).read()[len(pre):].rstrip().rstrip(';'))
SV = '/tmp/s2/png/MEMORIA/mz/2x/sv_actors/'
src = Image.open(SV + 'MZ_Evil1_5.png').convert('RGBA')
W = [src.crop((f * C, 0, (f + 1) * C, C)).transpose(Image.FLIP_LEFT_RIGHT) for f in range(3)]; base = W[1]
HAND = (62, 72); PIV = (48, 92)
def pose(f, rot=0, dx=0, dy=0, tint=None, sq=1.0):
    g = f
    if sq != 1.0:
        g2 = g.resize((C, int(C * sq)), Image.NEAREST); g = Image.new('RGBA', (C, C)); g.paste(g2, (0, C - g2.height))
    g = g.rotate(rot, resample=Image.NEAREST, center=PIV, translate=(dx, dy))
    if tint:
        a = np.array(g).astype(int); m = a[..., 3] > 0
        for k in range(3): a[..., k][m] = (a[..., k][m] * (1 - tint[3]) + tint[k] * tint[3]).astype(int)
        g = Image.fromarray(a.astype('uint8'))
    return g
def hand(rot=0, dx=0, dy=0, sq=1.0, h=HAND):
    x, y = h[0], PIV[1] - (PIV[1] - h[1]) * sq
    a = math.radians(rot); cx, cy = PIV
    return (cx + (x - cx) * math.cos(a) + (y - cy) * math.sin(a) + dx, cy - (x - cx) * math.sin(a) + (y - cy) * math.cos(a) + dy)
def sword(ang, hp, glow=0.0):
    """pedang gelap 1x digambar per piksel lalu x2; ang derajat (0 = ke depan, -90 = ke atas, layar y ke bawah)"""
    L = Image.new('RGBA', (64, 48)); px = L.load(); hx, hy = hp[0] / 2, hp[1] / 2; a = math.radians(ang); ux, uy = math.cos(a), math.sin(a)
    def put(x, y, c):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < 64 and 0 <= y < 48: px[x, y] = c
    BL = 16
    def along(t0, t1, offs, c):
        for t in np.arange(t0, t1, 0.4):
            for o in offs: put(hx + ux * t - uy * o, hy + uy * t + ux * o, c)
    along(-3.5, BL + 1.5, (-1.6, -1, 0, 1, 1.6, 2.2), (12, 8, 20, 255))      # garis luar tebal
    along(-3, -0.5, (0, 0.6), (110, 60, 36, 255))                            # gagang
    put(hx - ux * 3.4, hy - uy * 3.4, (230, 190, 80, 255))                   # pommel
    along(-0.6, 0.8, (-2.6, -2, -1, 0, 1, 2, 2.6), (12, 8, 20, 255))
    along(-0.3, 0.5, (-2, -1, 0, 1, 2), (235, 195, 80, 255))                # pelindung emas
    along(1, BL, (0,), (70, 60, 100, 255))                                   # punggung pedang gelap
    along(1, BL, (0.9,), (170, 140, 230, 255))                               # mata pedang
    along(2, BL - 2, (0.45,), (110, 90, 160, 255))
    along(BL - 1.2, BL + 0.6, (0, 0.5), (240, 225, 255, 255))                # ujung
    L = L.resize((128, 96), Image.NEAREST)
    if glow:
        g = Image.new('RGBA', (128, 96)); d = ImageDraw.Draw(g)
        ex, ey = hp[0] + ux * 30, hp[1] + uy * 30; d.ellipse((ex - 5, ey - 5, ex + 5, ey + 5), fill=(190, 110, 255, int(150 * glow)))
        L = Image.alpha_composite(g, L)
    return L
def trail(hp, a0, a1, r0=12, r1=36, col=(200, 140, 255), alpha=170):
    g = Image.new('RGBA', (128, 96)); d = ImageDraw.Draw(g); n = 14
    for i in range(n):
        t0 = a0 + (a1 - a0) * i / n; t1 = a0 + (a1 - a0) * (i + 1) / n; k = (i + 1) / n
        p = [(hp[0] + math.cos(math.radians(t)) * r, hp[1] + math.sin(math.radians(t)) * r) for t, r in ((t0, r0 + 8 * k), (t1, r0 + 8 * k), (t1, r1), (t0, r1))]
        d.polygon([(round(x / 2) * 2, round(y / 2) * 2) for x, y in p], fill=col + (int(alpha * k),))
    hi = Image.new('RGBA', (128, 96)); dh = ImageDraw.Draw(hi)
    pts = [(hp[0] + math.cos(math.radians(a0 + (a1 - a0) * i / 20)) * (r1 - 2), hp[1] + math.sin(math.radians(a0 + (a1 - a0) * i / 20)) * (r1 - 2)) for i in range(8, 21)]
    dh.line(pts, fill=(255, 245, 255, alpha), width=2)
    return Image.alpha_composite(g, hi)
def streak(hp, length, alpha=170):
    g = Image.new('RGBA', (128, 96)); d = ImageDraw.Draw(g)
    for i, (w, c) in enumerate(((6, (150, 90, 230)), (2, (245, 235, 255)))):
        d.rectangle((hp[0] - length, hp[1] - w // 2, hp[0] + 26, hp[1] + w // 2), fill=c + (alpha,))
    return g
FW = 128; OX = 16
def wide(img):
    g = Image.new('RGBA', (FW, C)); g.paste(img, (OX, 0), img); return g
def frame(body, ang, rot=0, dx=0, dy=0, sq=1.0, fx=None, glow=0.0, behind=False, orb=0):
    hp = hand(rot, dx, dy, sq); hp = (hp[0] + OX, hp[1]); body = wide(body); out = Image.new('RGBA', (FW, C))
    if fx is not None: out = Image.alpha_composite(out, fx(hp))
    sw = sword(ang, hp, glow) if ang is not None else None
    if sw and behind: out = Image.alpha_composite(out, sw)
    out = Image.alpha_composite(out, body)
    if sw and not behind: out = Image.alpha_composite(out, sw)
    if orb:
        g = Image.new('RGBA', (FW, C)); d = ImageDraw.Draw(g); x, y = hp[0] + 4, hp[1] - 4
        d.ellipse((x - orb - 2, y - orb - 2, x + orb + 2, y + orb + 2), fill=(120, 40, 200, 120)); d.ellipse((x - orb, y - orb, x + orb, y + orb), fill=(200, 120, 255, 230)); d.ellipse((x - orb / 2, y - orb / 2, x + orb / 3, y + orb / 3), fill=(250, 230, 255, 255))
        out = Image.alpha_composite(out, g)
    return out
REST = 38   # pedang diturunkan ke depan-bawah
P = lambda **k: k
WK = synth_walk(base, 8)
def walkset(frames, ang, rot=0):
    res = []
    for i, f in enumerate(frames):
        s = math.sin(i / len(frames) * 2 * math.pi); bob = -2 if abs(s) < 0.5 else 0
        res.append(frame(pose(f, rot) if rot else f, ang, rot, 0, bob))
    return res
VS = {
 'idle': ([frame(base, REST), frame(pose(base, sq=.97), REST + 3, sq=.97), frame(base, REST), frame(pose(base, sq=.97), REST + 3, sq=.97)], 4, True),
 'walk': (walkset(WK, REST), 10, True),
 'run': (walkset(WK[::2], 150, -8), 12, True),
 'atk': ([frame(pose(base, 8, -2), -115, 8, -2, glow=.8),
          frame(pose(W[0], -14, 4), -30, -14, 4, fx=lambda h: trail(h, -150, -30)),
          frame(pose(W[2], -18, 6), 55, -18, 6, fx=lambda h: trail(h, -110, 55, alpha=120)),
          frame(pose(base, -6, 2), REST, -6, 2)], 10, False),
 'run_atk': ([frame(pose(W[0], -10, 2), 175, -10, 2),
              frame(pose(W[2], -22, 8), 0, -22, 8, fx=lambda h: streak(h, 30)),
              frame(pose(base, -16, 6), 0, -16, 6, fx=lambda h: streak(h, 18, 110)),
              frame(pose(base, -4), REST, -4)], 12, False),
 'throw': ([frame(pose(base, 6, -1), REST + 20, 6, -1, orb=2),
            frame(pose(base, 10, -2, tint=(170, 60, 200, .25)), REST + 25, 10, -2, orb=4),
            frame(pose(W[0], -12, 3, tint=(170, 60, 200, .15)), REST + 15, -12, 3, orb=6),
            frame(base, REST)], 8, False),
 'leap': ([frame(pose(base, -6, 0, -2, sq=.9), -100, -6, 0, -2, sq=.9), frame(pose(W[0], -14, 0, -4), -70, -14, 0, -4, glow=.6)], 10, False),
 'jump': ([frame(pose(W[0], -10), -80, -10), frame(pose(W[2], -14), -60, -14)], 10, False),
 'land': ([frame(pose(base, sq=.88), 40, sq=.88, fx=lambda h: trail(h, -80, 40, alpha=110)), frame(pose(base, sq=.95), REST, sq=.95)], 10, False),
 'hurt': ([frame(pose(base, 14, -3, tint=(255, 255, 255, .7)), 110, 14, -3), frame(pose(base, 10, -2, tint=(255, 80, 80, .3)), 105, 10, -2)], 10, False),
 'die': ([frame(pose(base, 10, -2, tint=(255, 255, 255, .5)), 110, 10, -2), frame(pose(base, 30, -4), 140, 30, -4), wide(pose(base, 60, -6, 2)), wide(pose(base, 85, -8, 6))], 6, False)}
sets = {}
for an, (fr, fps, loop) in VS.items():
    fn = f'boss_veyr_{an}.png'; s = Image.new('RGBA', (FW * len(fr), C))
    for i, f in enumerate(fr): s.paste(f, (i * FW, 0))
    s.save(OUT + fn); sets[an] = {'file': fn, 'fw': FW, 'fh': C, 'n': len(fr), 'fps': fps, 'loop': loop}
M['anims']['boss_veyr']['set'] = sets; M['anims']['boss_veyr'].update({'ax': 48 + OX, 'w': FW})
open(MAN, 'w').write(pre + json.dumps(M) + ';')
print('ok veyr', {k: v['n'] for k, v in sets.items()})
