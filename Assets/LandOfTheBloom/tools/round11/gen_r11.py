# Land of the Bloom - ronde 11: NPC berjalan (MEMORIA sv_actors dari Source2), Veyr baru (MZ_Evil1_5), portrait baru, font BoldPixels
import json, os, shutil
import numpy as np
from PIL import Image
OUT = '/tmp/build/web/assets/'; MAN = '/tmp/build/web/assets.js'
SV = '/tmp/s2/png/MEMORIA/mz/2x/sv_actors/'
pre = 'window.MANIFEST='; M = json.loads(open(MAN).read()[len(pre):].rstrip().rstrip(';'))
C = 96
def motion(im, m, flip=True):
    b, r = divmod(m, 6); fr = [im.crop(((b * 3 + f) * C, r * C, (b * 3 + f + 1) * C, (r + 1) * C)) for f in range(3)]
    return [f.transpose(Image.FLIP_LEFT_RIGHT) if flip else f for f in fr]
def strip(frames, fn):
    s = Image.new('RGBA', (C * len(frames), C), (0, 0, 0, 0))
    for i, f in enumerate(frames): s.paste(f, (i * C, 0))
    s.save(OUT + fn); return len(frames)
def complete(im, m):
    a = np.array(im); b, r = divmod(m, 6)
    for f in range(3):
        c = a[r*C:(r+1)*C, (b*3+f)*C:(b*3+f+1)*C]
        if ((c[..., 3] == 255) & ~((c[..., 0] > 230) & (c[..., 1] > 230) & (c[..., 2] > 230))).sum() < 300: return False
    return True
def portrait(im, fn):
    # potret badan penuh (sheet MEMORIA tidak punya gambar wajah): bbox sprite, skala bulat, alas di bawah
    f = motion(im, 1 if complete(im, 1) else 0, flip=False)[1]; a = np.array(f)[..., 3] > 0; ys, xs = np.nonzero(a)
    crop = f.crop((xs.min() - 2, ys.min() - 2, xs.max() + 3, ys.max() + 1))
    k = max(1, 290 // crop.height); por = crop.resize((crop.width * k, crop.height * k), Image.NEAREST)
    W = max(200, por.width + 8); can = Image.new('RGBA', (W, 300), (0, 0, 0, 0)); can.paste(por, ((W - por.width) // 2, 300 - por.height), por); can.save(OUT + fn)
    M['images']['portrait/' + fn[9:-4]] = {'file': fn, 'w': can.width, 'h': 300}
# peran NPC -> lembar sv_actors (dari gambar yang dikirim Ellie: People1, People2, People3, People4)
NPC = {'blacksmith': 'MZ_People1_5', 'healer': 'MZ_People4_2', 'guard': 'MZ_People3_5', 'farmer': 'MZ_People1_3', 'elder': 'MZ_People2_5',
       'girl': 'MZ_Actor2_4', 'fisherman': 'MZ_People1_7', 'merchant': 'MZ_People4_5', 'innkeeper': 'MZ_People1_6', 'bard': 'MZ_People4_7',
       'grandmother': 'MZ_People1_8', 'boy': 'MZ_People1_1', 'noble_lady': 'MZ_People4_4', 'wizard': 'MZ_People2_6', 'traveler': 'MZ_People3_8',
       'v1': 'MZ_People1_2', 'v2': 'MZ_People3_6', 'v3': 'MZ_People4_3', 'v4': 'MZ_People4_6', 'v5': 'MZ_People4_8', 'v6': 'MZ_People1_4'}
PING = lambda fr: [fr[0], fr[1], fr[2], fr[1]]
for role, sheet in NPC.items():
    im = Image.open(SV + sheet + '.png').convert('RGBA'); key = 'npc_' + role
    sets = {}
    for an, m, fps in (('idle', 1, 5), ('walk', 0, 8), ('talk', 9, 6)):
        ok = complete(im, m); fr = PING(motion(im, m)) if ok else [motion(im, 0)[1]]
        if not ok: fps = 1
        fn = f'{key}_{an}.png'; n = strip(fr, fn); sets[an] = {'file': fn, 'fw': C, 'fh': C, 'n': n, 'fps': fps, 'loop': True}
    sets['side'] = dict(sets['idle'])
    M['anims'][key] = {'ppu': 1.45, 'ax': 48, 'ay': 95, 'w': C, 'h': C, 'set': sets}
    for old in (f'{key}.png',):
        pass
    portrait(im, f'portrait_{role}.png')
# Veyr: penjelajah yang terkorupsi (MZ_Evil1_5), tinggi ~40 px seperti badan Aren
im = Image.open(SV + 'MZ_Evil1_5.png').convert('RGBA'); sets = {}
W = motion(im, 0); base = W[1]
def pose(f, rot=0, dx=0, dy=0, tint=None, sq=1.0):
    g = f
    if sq != 1.0:
        g2 = g.resize((C, int(C * sq)), Image.NEAREST); g = Image.new('RGBA', (C, C)); g.paste(g2, (0, C - g2.height))
    g = g.rotate(rot, resample=Image.NEAREST, center=(48, 92), translate=(dx, dy))
    if tint:
        a = np.array(g).astype(int); m = a[..., 3] > 0
        for k in range(3): a[..., k][m] = (a[..., k][m] * (1 - tint[3]) + tint[k] * tint[3]).astype(int)
        g = Image.fromarray(a.astype('uint8'))
    return g
# menghadap kanan; rot negatif = condong ke depan
VS = {'idle': ([base, pose(base, sq=.97), base, pose(base, sq=.97)], 4, True), 'walk': (PING(W), 8, True), 'run': (PING([pose(w, -8) for w in W]), 14, True),
      'atk': ([pose(base, 8, -2), pose(W[0], -14, 4), pose(W[2], -18, 6), pose(base, -6, 2)], 10, False),
      'run_atk': ([pose(W[0], -10, 2), pose(W[2], -22, 8), pose(base, -16, 6), pose(base, -4)], 12, False),
      'throw': ([pose(base, 6, -1), pose(base, 10, -2, tint=(170, 60, 200, .35)), pose(W[0], -12, 3, tint=(170, 60, 200, .25)), base], 8, False),
      'leap': ([pose(base, -6, 0, -2, sq=.9), pose(W[0], -14, 0, -4)], 10, False), 'jump': ([pose(W[0], -10), pose(W[2], -14)], 10, False),
      'land': ([pose(base, sq=.88), pose(base, sq=.95)], 10, False), 'hurt': ([pose(base, 14, -3, tint=(255, 255, 255, .7)), pose(base, 10, -2, tint=(255, 80, 80, .3))], 10, False),
      'die': ([pose(base, 10, -2, tint=(255, 255, 255, .5)), pose(base, 30, -4), pose(base, 60, -6, 2), pose(base, 85, -8, 6)], 6, False)}
for an, (fr, fps, loop) in VS.items():
    fn = f'boss_veyr_{an}.png'; n = strip(fr, fn); sets[an] = {'file': fn, 'fw': C, 'fh': C, 'n': n, 'fps': fps, 'loop': loop}
M['anims']['boss_veyr'] = {'ppu': 1.5, 'ax': 48, 'ay': 95, 'w': C, 'h': C, 'set': sets}
portrait(im, 'portrait_veyr.png')
# font
shutil.copy('/tmp/s2/Source2/BoldPixels.ttf', '/tmp/build/web/BoldPixels.ttf')
open(MAN, 'w').write(pre + json.dumps(M) + ';')
print('ok npc', len(NPC))
