# Land of the Bloom - ronde 10: Free Knight (Nara), senjata di tangan Aren, efek skill baru (PVFX Foundry)
# Selalu membaca manifest hasil ronde 9 (/tmp/r10/assets.r9.js) -> idempoten.
import sys, os, json, math, subprocess
import numpy as np
from PIL import Image, ImageDraw
OUT = '/tmp/build/web/assets/'; MAN = '/tmp/build/web/assets.js'
KN = '/tmp/r10/kn/FREE_Knight 2D Pixel Art v1.2/Sprites/'
PV = '/tmp/r10/pv/effects/'
txt = open('/tmp/r10/assets.r9.js').read(); pre = 'window.MANIFEST='; M = json.loads(txt[len(pre):].rstrip().rstrip(';'))

def save_strip(frames, name):
    fw, fh = frames[0].size; s = Image.new('RGBA', (fw * len(frames), fh), (0, 0, 0, 0))
    for i, f in enumerate(frames): s.paste(f, (i * fw, 0))
    s.save(OUT + name); return fw, fh

# ---- 1. Aren: frame serangan tanpa pedang bawaan (_nw) + versi busur tebasan saja (_arc), posisi tangan per frame
subprocess.run([sys.executable, '-I', '/tmp/r10/s/strip.py', OUT], check=True, stdout=subprocess.DEVNULL)
hands = json.load(open('/tmp/r10/hands.json'))
H = M['anims']['hero']
for an in hands:
    base = H['set'][an]
    for suf in ('_nw', '_arc'):
        H['set'][an + suf] = dict(base, file=f'hero_{an}{suf}.png')
H['hands'] = hands

# ---- 2. ikon kapak & palu (belum ada gambar) - digambar piksel, arah sama dengan ikon lain (bilah ke kiri atas)
def paint(kind):
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    OL = (24, 16, 20, 255)
    # gagang diagonal dari kanan bawah ke kiri atas
    for t in range(0, 22):
        x, y = 27 - t, 27 - t
        d.rectangle([x - 1, y - 1, x + 1, y + 1], fill=OL)
    for t in range(0, 22):
        x, y = 27 - t, 27 - t
        d.point((x, y), fill=(140, 90, 50, 255)); d.point((x + 1, y), fill=(100, 62, 36, 255))
    if kind == 'axe':
        pts = [(4, 13), (9, 3), (14, 6), (18, 10), (12, 16), (9, 14)]
        d.polygon(pts, fill=(176, 186, 200, 255), outline=OL)
        d.line([(5, 12), (10, 4)], fill=(240, 244, 250, 255), width=1)
        d.polygon([(10, 11), (13, 8), (15, 10), (12, 13)], fill=(110, 116, 130, 255))
    else:
        d.polygon([(2, 9), (9, 2), (16, 9), (9, 16)], fill=(150, 156, 170, 255), outline=OL)
        d.polygon([(4, 9), (9, 4), (11, 6), (6, 11)], fill=(214, 220, 232, 255))
        d.polygon([(9, 14), (14, 9), (16, 9), (9, 16)], fill=(96, 100, 116, 255))
        d.rectangle([8, 8, 10, 10], fill=(230, 190, 80, 255))
    d.rectangle([25, 25, 29, 29], fill=OL); d.rectangle([26, 26, 28, 28], fill=(200, 150, 60, 255))
    return im
for k in ('axe', 'hammer'):
    fn = f'ui_it_{k}.png'; paint(k).save(OUT + fn); M['images'][f'ui/it_{k}'] = {'file': fn, 'w': 32, 'h': 32}

# ---- 3. data senjata di tangan: ikon dibalik (bilah ke kanan atas = -45 derajat), titik genggam
LEV = open('/tmp/build/web/levels.js').read()
import re
types = dict(re.findall(r"^\s*(\w+):\s*\{ name: '[^']+',\s*type: '(\w+)'", LEV, re.M))
SC = {'sword': 0.62, 'dagger': 0.5, 'heavy': 0.72, 'spear': 0.95, 'bow': 0.62, 'staff': 0.8}
M['wpn'] = {}
for wid, ty in types.items():
    p = OUT + f'ui_it_{wid}.png'
    if not os.path.exists(p): continue
    a = np.array(Image.open(p).convert('RGBA'))[:, ::-1]; ys, xs = np.nonzero(a[..., 3] > 0)
    i = np.argmax(ys - xs); ex, ey = xs[i], ys[i]  # ujung gagang (kiri bawah setelah dibalik)
    g = 4 if ty in ('sword', 'dagger') else 6
    gx, gy = (int(ex + g * 0.7), int(ey - g * 0.7)) if ty != 'bow' else (int((xs.min() + xs.max()) / 2), int((ys.min() + ys.max()) / 2))
    M['wpn'][wid] = {'file': f'ui_it_{wid}.png', 'gx': gx, 'gy': gy, 's': SC.get(ty, 0.62), 'type': ty}

# ---- 4. Free Knight -> Nara (ksatria jarak dekat)
KSETS = {'idle': ('IDLE', 10, True), 'side': ('IDLE', 10, True), 'run': ('RUN', 12, True), 'walk': ('WALK', 10, True),
         'shoot': ('ATTACK 1', 16, False), 'atk2': ('ATTACK 2', 16, False), 'atk3': ('ATTACK 3', 16, False),
         'hurt': ('HURT', 14, False), 'die': ('DEATH', 12, False), 'block': ('BLOCK', 12, False)}
sets = {}
for an, (fn, fps, loop) in KSETS.items():
    im = Image.open(KN + fn + '.png').convert('RGBA'); n = im.width // 112
    out = f'npc_hunter_{an}.png'; im.save(OUT + out)
    sets[an] = {'file': out, 'fw': 112, 'fh': 96, 'n': n, 'fps': fps, 'loop': loop}
M['anims']['npc_hunter'] = {'ppu': 1, 'ax': 54, 'ay': 85, 'w': 112, 'h': 96, 'set': sets}
# portrait: setengah badan atas, diperbesar 6x, menghadap kiri (aturan portrait NPC)
fr = Image.open(KN + 'IDLE.png').convert('RGBA').crop((0, 0, 112, 96))
bb = fr.getbbox(); crop = fr.crop((bb[0] - 3, bb[1] - 4, bb[2] + 3, bb[1] + 26)).transpose(Image.FLIP_LEFT_RIGHT)
por = crop.resize((crop.width * 6, crop.height * 6), Image.NEAREST)
canvas = Image.new('RGBA', (max(180, por.width), 300), (0, 0, 0, 0)); canvas.paste(por, ((canvas.width - por.width) // 2, 300 - por.height), por)
canvas.save(OUT + 'portrait_hunter.png')

# ---- 5. efek skill baru
def pvfx(eff, var=None):
    base = PV + eff + ('/variants/' + var if var else '') + '/lit/grid/'
    if not os.path.exists(base + 'manifest.json'): base = base.replace('/lit/', '/strict/')
    m = json.load(open(base + 'manifest.json')); sh = Image.open(base + 'sprite-sheet.png').convert('RGBA')
    fw, fh = m['source_size']; frames = []
    for f in m['frames']:
        s = f['sheet']; c = sh.crop((s['x'], s['y'], s['x'] + s['width'], s['y'] + s['height']))
        frames.append(c if c.size == (fw, fh) else c.resize((fw, fh), Image.NEAREST))
    while len(frames) > 2 and frames[-1].getbbox() is None and frames[-2].getbbox() is None: frames.pop()
    dur = np.mean([f['duration']['numerator_ms'] / f['duration']['denominator'] for f in m['frames']])
    return frames, 1000 / dur, m['pivot'], m.get('loop_mode', 'none') != 'none'
NEW = {'flurry': 'melee/flurry-strikes', 'rapier': 'melee/rapier-flurry', 'bladebeam': 'melee/blade-beam-slash', 'axesmear': 'melee/axe-smear',
       'glint': 'melee/weapon-charge-glint', 'windblade': 'wind/wind-blade', 'airburst': 'wind/air-burst', 'sonic': 'wind/sonic-boom',
       'fissure': 'nature/fissure', 'crater': 'impacts/crater-impact', 'shockring': 'impacts/shockwave-ring', 'rockshat': 'impacts/rock-shatter',
       'aegis': 'holy/aegis-ward', 'shbreak': 'holy/divine-shield-break', 'radiant': 'holy/radiant-burst',
       'tcloud': 'lightning/thunder-cloud', 'lcast': 'lightning/lightning-cast', 'lexpl': 'explosions/lightning-explosion',
       'tclap': 'lightning/thunderclap', 'flash': 'telegraphs/super-flash-ring', 'clash': 'impacts/clash-sparks'}
for name, eff in NEW.items():
    frames, fps, piv, loop = pvfx(eff)
    fn = f'fx_{name}.png'; fw, fh = save_strip(frames, fn)
    M['fx'][name] = {'file': fn, 'fw': fw, 'fh': fh, 'n': len(frames), 'fps': round(fps, 2), 'px': piv[0], 'py': piv[1], 'loop': loop}

open(MAN, 'w').write(pre + json.dumps(M, default=lambda o: o.item() if hasattr(o, 'item') else str(o)) + ';')
print('wpn', len(M['wpn']), 'fx', len(M['fx']), {k: (v['fw'], v['fh'], v['n']) for k, v in M['fx'].items() if k in NEW})

# ---- 6. jarak titik pivot ke dasar gambar (by) tiap efek -> efek tanah bisa diletakkan tepat menapak lantai
M2 = json.loads(open(MAN).read()[len(pre):].rstrip().rstrip(';'))
for k, D in M2['fx'].items():
    im = Image.open(OUT + D['file']).convert('RGBA'); a = np.array(im)[..., 3] > 8
    rows = np.flatnonzero(a.any(axis=1)); D['by'] = int(rows.max() + 1 - D['py']) if len(rows) else 0
    # pusat visual (seluruh frame) relatif ke pivot -> efek bisa dipusatkan tepat di tubuh
    cols = np.flatnonzero(a.reshape(a.shape[0], -1, D['fw']).any(axis=(0, 1))) if False else None
    n = D['n']; fw = D['fw']; acc = np.zeros((a.shape[0], fw), bool)
    for i in range(n): acc |= a[:, i * fw:(i + 1) * fw]
    cc = np.flatnonzero(acc.any(axis=0))
    D['cx'] = round(float((cc.min() + cc.max() + 1) / 2 - D['px']), 1) if len(cc) else 0
    D['cy'] = round(float((rows.min() + rows.max() + 1) / 2 - D['py']), 1) if len(rows) else 0
open(MAN, 'w').write(pre + json.dumps(M2) + ';')
