# Ikon skill & bahan (32x32) untuk HUD Land of the Bloom. Digambar 4x lalu diperkecil agar halus.
import math, sys
from PIL import Image, ImageDraw, ImageFilter
OUT = sys.argv[1]
S = 128; K = S / 32
def P(pts): return [(x * K, y * K) for x, y in pts]
def badge(c1, c2, rim):
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    for r in range(60, 0, -1):          # gradasi radial
        t = r / 60; col = tuple(int(c1[i] * (1 - t) + c2[i] * t) for i in range(3)) + (255,)
        d.ellipse([64 - r, 60 - r, 64 + r, 60 + r] if False else [64 - r, 64 - r, 64 + r, 64 + r], fill=col)
    d.ellipse([4, 4, 124, 124], outline=rim + (255,), width=8)
    d.ellipse([10, 10, 118, 118], outline=(255, 255, 255, 70), width=3)
    d.pieslice([14, 12, 114, 90], 200, 340, fill=(255, 255, 255, 38))
    return im, d
def glow(im, col, rad=6):
    g = Image.new('RGBA', im.size, (0, 0, 0, 0)); a = im.split()[3]
    g.paste(col + (255,), mask=a); g = g.filter(ImageFilter.GaussianBlur(rad)); return Image.alpha_composite(g, im)
def layer(): im = Image.new('RGBA', (S, S), (0, 0, 0, 0)); return im, ImageDraw.Draw(im)
def poly(d, pts, fill, outline=(30, 20, 40, 255), w=5):
    d.polygon(P(pts), fill=fill); d.line(P(pts + [pts[0]]), fill=outline, width=w, joint='curve')
def finish(base, fg, name, gcol):
    fg = glow(fg, gcol, 5); im = Image.alpha_composite(base, fg)
    im.resize((32, 32), Image.LANCZOS).save(f'{OUT}/{name}.png')

# --- skill
b, _ = badge((255, 236, 170), (150, 90, 20), (90, 50, 10)); fg, d = layer()
for k, ang in enumerate([-40, 40, 0]):
    L, _d = layer(); poly(_d, [(3, 16), (16, 13.6), (29, 16), (16, 18.4)], (255, 252, 235, 255), (150, 90, 20, 255), 2); _d.line(P([(6, 16), (26, 16)]), fill=(255, 255, 255, 255), width=2); L = L.rotate(ang, center=(64, 64), resample=Image.BICUBIC); fg = Image.alpha_composite(fg, L)
d = ImageDraw.Draw(fg)
for y in (8, 24): d.line(P([(5, y), (11, y)]), fill=(255, 255, 255, 180), width=4)
finish(b, fg, 'ui_sk_flurry', (255, 230, 120))

b, _ = badge((200, 250, 255), (30, 110, 160), (10, 50, 80)); fg, d = layer()
d.arc([28, 22, 100, 106], -70, 70, fill=(30, 40, 60, 255), width=22); d.arc([28, 22, 100, 106], -66, 66, fill=(240, 255, 255, 255), width=14)
for y, x0, x1 in ((10, 5, 17), (16, 3, 15), (22, 6, 16)): d.line(P([(x0, y), (x1, y)]), fill=(220, 250, 255, 230), width=5)
finish(b, fg, 'ui_sk_wind', (160, 240, 255))

b, _ = badge((255, 210, 140), (120, 60, 20), (70, 35, 10)); fg, d = layer()
poly(d, [(3, 22), (29, 22), (29, 27), (3, 27)], (150, 95, 50, 255))
poly(d, [(6, 22), (10, 9), (13, 22)], (230, 180, 110, 255)); poly(d, [(13, 22), (17, 5), (21, 22)], (250, 205, 130, 255)); poly(d, [(20, 22), (24, 11), (27, 22)], (220, 165, 95, 255))
d.line(P([(9, 27), (12, 23), (15, 27), (18, 23)]), fill=(40, 20, 10, 255), width=4)
for x, y in ((6, 6), (26, 6), (24, 3)): d.rectangle(P([(x, y), (x + 2, y + 2)]), fill=(255, 220, 150, 255))
finish(b, fg, 'ui_sk_quake', (255, 190, 110))

b, _ = badge((255, 250, 200), (170, 130, 30), (90, 70, 10)); fg, d = layer()
poly(d, [(16, 4), (27, 8), (26, 18), (16, 28), (6, 18), (5, 8)], (255, 246, 190, 255))
poly(d, [(16, 8), (23, 10.5), (22.5, 17), (16, 24), (9.5, 17), (9, 10.5)], (255, 214, 90, 255), (200, 150, 40, 255), 3)
st = [(16 + math.cos(a) * (6 if i % 2 == 0 else 2.6), 15.5 + math.sin(a) * (6 if i % 2 == 0 else 2.6)) for i, a in enumerate([-math.pi / 2 + i * math.pi / 5 for i in range(10)])]
d.polygon(P(st), fill=(255, 255, 255, 255))
finish(b, fg, 'ui_sk_shield', (255, 240, 150))

b, _ = badge((220, 190, 255), (70, 30, 140), (35, 10, 70)); fg, d = layer()
poly(d, [(18, 3), (8, 17), (15, 17), (12, 29), (24, 13), (17, 13), (21, 3)], (250, 240, 255, 255))
d.line(P([(17, 6), (12, 15)]), fill=(200, 160, 255, 255), width=3)
finish(b, fg, 'ui_sk_bolt', (200, 150, 255))

# --- bahan (tanpa lencana, hanya benda dengan cahaya)
def item(draw_fn, name, gcol):
    fg, d = layer(); draw_fn(d, fg); fg = glow(fg, gcol, 7); fg.resize((32, 32), Image.LANCZOS).save(f'{OUT}/{name}.png')
def compass(d, im):
    d.ellipse(P([(4, 4), (28, 28)]), fill=(200, 150, 60, 255), outline=(70, 45, 10, 255), width=6)
    d.ellipse(P([(8, 8), (24, 24)]), fill=(250, 240, 210, 255), outline=(120, 80, 20, 255), width=3)
    poly(d, [(16, 9), (18, 16), (14, 16)], (220, 40, 40, 255), (90, 10, 10, 255), 2); poly(d, [(16, 23), (14, 16), (18, 16)], (80, 90, 110, 255), (30, 30, 40, 255), 2)
    d.ellipse(P([(15, 15), (17, 17)]), fill=(255, 220, 90, 255)); d.rectangle(P([(14.5, 1.5), (17.5, 4.5)]), fill=(200, 150, 60, 255), outline=(70, 45, 10, 255), width=3)
item(compass, 'ui_it_compass', (255, 210, 120))
def flower(d, im):
    d.line(P([(16, 17), (16, 30)]), fill=(70, 150, 90, 255), width=6); poly(d, [(16, 25), (22, 21), (20, 26)], (90, 180, 110, 255), (30, 70, 40, 255), 3)
    for i in range(6):
        a = i * math.pi / 3 - math.pi / 2; cx, cy = 16 + math.cos(a) * 6, 12 + math.sin(a) * 6
        d.ellipse(P([(cx - 4, cy - 4), (cx + 4, cy + 4)]), fill=(225, 235, 255, 255), outline=(110, 120, 190, 255), width=3)
    d.ellipse(P([(13, 9), (19, 15)]), fill=(255, 245, 170, 255), outline=(200, 170, 60, 255), width=2)
item(flower, 'ui_it_flower', (170, 190, 255))
def crystal(d, im):
    poly(d, [(16, 2), (25, 11), (22, 28), (10, 28), (7, 11)], (255, 120, 60, 255), (90, 20, 10, 255), 5)
    poly(d, [(16, 2), (19, 12), (16, 28), (13, 12)], (255, 190, 110, 255), (200, 80, 30, 255), 2)
    poly(d, [(7, 11), (13, 12), (10, 28)], (220, 70, 40, 255), (200, 60, 30, 255), 1); d.line(P([(12, 6), (10, 10)]), fill=(255, 245, 220, 255), width=3)
item(crystal, 'ui_it_crystal', (255, 140, 60))
def water(d, im):
    poly(d, [(12, 3), (20, 3), (20, 9), (25, 15), (25, 27), (7, 27), (7, 15), (12, 9)], (210, 235, 250, 200), (40, 70, 100, 255), 5)
    poly(d, [(8.5, 17), (23.5, 17), (23.5, 25.5), (8.5, 25.5)], (70, 190, 255, 255), (70, 190, 255, 255), 1)
    d.rectangle(P([(11, 1), (21, 4)]), fill=(150, 100, 60, 255), outline=(60, 35, 15, 255), width=3)
    d.ellipse(P([(14, 19), (17, 22)]), fill=(230, 250, 255, 255)); d.line(P([(10, 13), (10, 23)]), fill=(255, 255, 255, 180), width=3)
item(water, 'ui_it_water', (110, 210, 255))
def emblem(d, im):
    poly(d, [(16, 2), (28, 7), (26, 20), (16, 30), (6, 20), (4, 7)], (120, 70, 170, 255), (40, 15, 60, 255), 5)
    poly(d, [(16, 7), (22, 16), (16, 25), (10, 16)], (255, 215, 110, 255), (140, 90, 20, 255), 3)
    d.ellipse(P([(14, 14), (18, 18)]), fill=(255, 255, 230, 255))
item(emblem, 'ui_it_emblem', (200, 140, 255))
def seed(d, im):
    d.ellipse(P([(6, 6), (26, 26)]), fill=(255, 120, 190, 255), outline=(110, 20, 70, 255), width=5)
    d.ellipse(P([(10, 9), (18, 16)]), fill=(255, 210, 235, 255)); d.line(P([(16, 6), (20, 1)]), fill=(80, 170, 90, 255), width=4)
item(seed, 'ui_it_seed', (255, 140, 200))
print('ok')
