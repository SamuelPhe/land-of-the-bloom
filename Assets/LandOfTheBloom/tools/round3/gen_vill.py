import sys, json
from PIL import Image
SRC, OUT = sys.argv[1], sys.argv[2]
im = Image.open(SRC).convert('RGBA'); FW, FH = 30, 48
TUNIC = {(207,192,120),(225,224,164),(225,224,172),(170,153,106),(205,204,161)}
VAR = {'a': None, 'b': (80, 120, 200), 'c': (190, 70, 60), 'd': (90, 150, 80)}
bottom = max(im.crop((0, 0, FW, FH)).getbbox()[3], im.crop((0, FH * 4, FW, FH * 5)).getbbox()[3] - 0)
meta = {}
for k, col in VAR.items():
    v = im.copy()
    if col:
        px = v.load()
        for y in range(v.height):
            for x in range(v.width):
                p = px[x, y]
                if p[3] and p[:3] in TUNIC:
                    l = (p[0] * 0.3 + p[1] * 0.59 + p[2] * 0.11) / 200
                    px[x, y] = tuple(min(255, int(c * l)) for c in col) + (255,)
    walk = Image.new('RGBA', (FW * 8, FH)); idle = Image.new('RGBA', (FW * 4, FH))
    for i in range(8): walk.alpha_composite(v.crop((i * FW, 0, (i + 1) * FW, FH)), (i * FW, 0))
    for i in range(4): idle.alpha_composite(v.crop(((4 + i) * FW, FH * 4, (5 + i) * FW, FH * 5)), (i * FW, 0))
    walk.save(f'{OUT}/villager_{k}_walk.png'); idle.save(f'{OUT}/villager_{k}_idle.png')
    meta[f'villager_{k}'] = {'ppu': 1.0, 'ax': 15, 'ay': 46, 'w': FW, 'h': FH, 'set': {
        'walk': {'file': f'villager_{k}_walk.png', 'fw': FW, 'fh': FH, 'n': 8, 'fps': 9, 'loop': True},
        'idle': {'file': f'villager_{k}_idle.png', 'fw': FW, 'fh': FH, 'n': 4, 'fps': 4, 'loop': True}}}
json.dump(meta, open(f'{OUT}/vill_meta.json', 'w')); print(list(meta), bottom)
