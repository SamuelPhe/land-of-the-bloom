import sys, math
from PIL import Image, ImageDraw
SRC, OUT = sys.argv[1], sys.argv[2]
im = Image.open(SRC).convert('RGBA'); FW, FH = 58, 92
fr = [im.crop((i * FW, 0, (i + 1) * FW, FH)) for i in range(4)]
NW = 84   # bingkai lebih lebar untuk busur & anak panah
def canvas(): return Image.new('RGBA', (NW, FH), (0, 0, 0, 0))
def shear(img, k):
    return img.transform(img.size, Image.AFFINE, (1, k, -k * FH, 0, 1, 0), Image.NEAREST)
# --- lari: kaki bergantian naik-turun, badan memantul dan condong ke depan
run = []
LEG = 70
for i in range(6):
    ph = math.sin(i / 6 * math.pi * 2)
    base = fr[i % 2]
    body = base.crop((0, 0, FW, LEG)); lleg = base.crop((0, LEG - 5, FW // 2, FH)); rleg = base.crop((FW // 2, LEG - 5, FW, FH))
    c = canvas(); bob = -abs(round(ph * 3))
    c.alpha_composite(lleg, (round(ph * 3), LEG - 5 + bob + max(0, round(-ph * 4)) - max(0, round(ph * 3))))
    c.alpha_composite(rleg, (FW // 2 - round(ph * 3), LEG - 5 + bob + max(0, round(ph * 4)) - max(0, round(-ph * 3))))
    c.alpha_composite(body, (0, bob))
    run.append(c)
# --- menembak panah
BOW = (139, 90, 43, 255); BOWD = (90, 55, 25, 255); STR = (235, 230, 210, 255); SHAFT = (220, 200, 160, 255); TIP = (200, 210, 220, 255)
SLEEVE = (60, 110, 50, 255); SKIN = (232, 176, 130, 255)
def shoot(pull, arrow, flash=False):
    c = canvas(); c.alpha_composite(fr[0], (0, 0)); d = ImageDraw.Draw(c)
    cx, cy, r = 57, 48, 15
    d.rectangle((42, 45, 54, 49), fill=SLEEVE); d.rectangle((53, 45, 57, 49), fill=SKIN)       # lengan memegang busur
    d.arc((cx - r, cy - r, cx + r, cy + r), -80, 80, fill=BOW, width=3)
    d.arc((cx - r + 1, cy - r + 1, cx + r - 1, cy + r - 1), -80, 80, fill=BOWD, width=1)
    top = (cx + round(r * math.cos(math.radians(-80))), cy + round(r * math.sin(math.radians(-80))))
    bot = (top[0], cy + (cy - top[1]))
    sx = top[0] - pull
    d.line((top, (sx, cy), bot), fill=STR, width=1)
    if pull: d.rectangle((sx - 3, cy - 2, sx + 1, cy + 2), fill=SKIN); d.rectangle((min(44, sx - 3), cy - 1, max(44, sx - 3), cy + 1), fill=SLEEVE)
    if arrow:
        d.line(((sx, cy), (cx + r + 6, cy)), fill=SHAFT, width=1); d.polygon([(cx + r + 6, cy - 2), (cx + r + 10, cy), (cx + r + 6, cy + 2)], fill=TIP)
        d.line(((sx, cy - 1), (sx + 3, cy - 1)), fill=(220, 60, 60, 255)); d.line(((sx, cy + 1), (sx + 3, cy + 1)), fill=(220, 60, 60, 255))
    if flash: d.line(((cx + r + 2, cy), (NW - 1, cy)), fill=(255, 255, 255, 180))
    return c
sh = [shoot(0, False), shoot(3, True), shoot(8, True), shoot(11, True), shoot(0, False, True), shoot(0, False)]
for name, frames in (('run', run), ('shoot', sh)):
    s = Image.new('RGBA', (NW * len(frames), FH))
    for i, f in enumerate(frames): s.alpha_composite(f, (i * NW, 0))
    s.save(f'{OUT}/npc_hunter_{name}.png'); print(name, len(frames))
