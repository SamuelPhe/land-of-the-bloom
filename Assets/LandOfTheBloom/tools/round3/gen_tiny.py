import sys, json
from PIL import Image
SRC, OUT = sys.argv[1], sys.argv[2]
sets = {
 'tiny_soldier': ('Soldier/Soldier with shadows/Soldier-', {'idle': ('Idle', 8, True), 'walk': ('Walk', 10, True), 'atk': ('Attack01', 14, False), 'atk2': ('Attack02', 14, False), 'throw': ('Attack03', 14, False), 'hurt': ('Hurt', 10, False), 'die': ('Death', 8, False)}),
 'tiny_orc': ('Orc/Orc with shadows/Orc-', {'idle': ('Idle', 8, True), 'walk': ('Walk', 10, True), 'atk': ('Attack01', 12, False), 'atk2': ('Attack02', 12, False), 'hurt': ('Hurt', 10, False), 'die': ('Death', 8, False)}),
}
CX0, CY0, CX1, CY1 = 14, 22, 96, 66   # potongan dari sel 100x100
meta = {}
for key, (prefix, anims) in sets.items():
    S = {}
    for an, (file, fps, loop) in anims.items():
        im = Image.open(f'{SRC}/{prefix}{file}.png').convert('RGBA'); n = im.width // 100
        fw, fh = CX1 - CX0, CY1 - CY0
        sheet = Image.new('RGBA', (fw * n, fh))
        for i in range(n): sheet.alpha_composite(im.crop((i * 100 + CX0, CY0, i * 100 + CX1, CY1)), (i * fw, 0))
        sheet.save(f'{OUT}/{key}_{an}.png'); S[an] = {'file': f'{key}_{an}.png', 'fw': fw, 'fh': fh, 'n': n, 'fps': fps, 'loop': loop}
    meta[key] = {'ppu': 1.0, 'ax': 50 - CX0, 'ay': 61 - CY0, 'w': CX1 - CX0, 'h': CY1 - CY0, 'set': S}
arrow = Image.open(f'{SRC}/Soldier/Arrow(projectile)/Arrow01(32x32).png').convert('RGBA'); arrow.save(f'{OUT}/fx_arrow.png')
json.dump(meta, open(f'{OUT}/tiny_meta.json', 'w')); print({k: list(v['set']) for k, v in meta.items()}, arrow.size, arrow.getbbox())
