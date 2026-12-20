import sys, glob, os, json
from PIL import Image, ImageFilter
SRC, OUT = sys.argv[1], sys.argv[2]
S = 0.064
def pixelize(im, size):
    im = im.convert('RGBA').resize(size, Image.LANCZOS)
    r, g, b, a = im.split()
    a = a.point(lambda v: 255 if v > 110 else 0)
    rgb = Image.merge('RGB', (r, g, b)).quantize(colors=28, method=Image.MEDIANCUT, dither=Image.Dither.NONE).convert('RGB')
    out = rgb.convert('RGBA'); out.putalpha(a)
    # 1px outline gelap
    o = Image.new('RGBA', out.size, (0, 0, 0, 0)); px = out.load(); po = o.load(); W, H = out.size
    for y in range(H):
        for x in range(W):
            if px[x, y][3] == 0 and any(0 <= x + dx < W and 0 <= y + dy < H and px[x + dx, y + dy][3] for dx, dy in ((1,0),(-1,0),(0,1),(0,-1))):
                po[x, y] = (18, 12, 24, 255)
    o.alpha_composite(out); return o
anims = {  # nama: (folder, step, fps, loop)
 'idle': ('idle', 5, 10, True), 'walk': ('walk', 3, 12, True), 'run': ('run', 2, 14, True), 'atk': ('attack', 2, 16, False),
 'leap': ('jump_airborne_attack', 2, 14, False), 'jump': ('jump', 2, 12, False), 'land': ('jump_land', 2, 14, False),
 'hurt': ('hurt', 2, 16, False), 'die': ('die', 4, 10, False), 'run_atk': ('run_attack', 2, 14, True), 'throw': ('walk_attack', 3, 14, False),
}
FW, FH = round(1048 * S), round(1281 * S)
meta = {}
for name, (folder, step, fps, loop) in anims.items():
    fs = sorted(glob.glob(f'{SRC}/{folder}/*.png'))[::step]
    sheet = Image.new('RGBA', (FW * len(fs), FH))
    for i, f in enumerate(fs): sheet.alpha_composite(pixelize(Image.open(f), (FW, FH)), (i * FW, 0))
    sheet.save(f'{OUT}/boss_assassin_{name}.png')
    meta[name] = {'file': f'boss_assassin_{name}.png', 'fw': FW, 'fh': FH, 'n': len(fs), 'fps': fps, 'loop': loop}
    print(name, len(fs))
# tengkorak (proyektil)
fs = sorted(glob.glob(f'{SRC}/Skull-Attack_skull/*.png'))[::2]
bb = None
for f in fs:
    b = Image.open(f).getbbox()
    if b: bb = b if bb is None else (min(bb[0], b[0]), min(bb[1], b[1]), max(bb[2], b[2]), max(bb[3], b[3]))
cw, ch = bb[2] - bb[0], bb[3] - bb[1]; k = 22 / max(cw, ch); sw, sh = max(1, round(cw * k)), max(1, round(ch * k))
sheet = Image.new('RGBA', (sw * len(fs), sh))
for i, f in enumerate(fs): sheet.alpha_composite(pixelize(Image.open(f).crop(bb), (sw, sh)), (i * sw, 0))
sheet.save(f'{OUT}/fx_skull.png'); print('skull', len(fs), sw, sh, bb)
json.dump({'anim': {'ppu': 1.0, 'ax': round(490 * S), 'ay': round(1218 * S), 'w': FW, 'h': FH, 'set': meta}, 'skull': {'file': 'fx_skull.png', 'w': sw * len(fs), 'h': sh, 'fw': sw, 'n': len(fs)}}, open(f'{OUT}/assassin_meta.json', 'w'))
