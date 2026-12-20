# Land of the Bloom - ronde 12: animasi jalan NPC buatan sendiri, potret NPC halus (xBR), Nara seukuran Aren
import json, sys
sys.path.insert(0, '/tmp/r12')
from PIL import Image
from walk import synth_walk
from hd import crisp_portrait
OUT = '/tmp/build/web/assets/'; MAN = '/tmp/build/web/assets.js'
SV = '/tmp/s2/png/MEMORIA/mz/2x/sv_actors/'; C = 96
pre = 'window.MANIFEST='; M = json.loads(open(MAN).read()[len(pre):].rstrip().rstrip(';'))
NPC = {'blacksmith': 'MZ_People1_5', 'healer': 'MZ_People4_2', 'guard': 'MZ_People3_5', 'farmer': 'MZ_People1_3', 'elder': 'MZ_People2_5',
       'girl': 'MZ_Actor2_4', 'fisherman': 'MZ_People1_7', 'merchant': 'MZ_People4_5', 'innkeeper': 'MZ_People1_6', 'bard': 'MZ_People4_7',
       'grandmother': 'MZ_People1_8', 'boy': 'MZ_People1_1', 'noble_lady': 'MZ_People4_4', 'wizard': 'MZ_People2_6', 'traveler': 'MZ_People3_8',
       'v1': 'MZ_People1_2', 'v2': 'MZ_People3_6', 'v3': 'MZ_People4_3', 'v4': 'MZ_People4_6', 'v5': 'MZ_People4_8', 'v6': 'MZ_People1_4'}
def strip(frames, fn):
    s = Image.new('RGBA', (C * len(frames), C), (0, 0, 0, 0))
    for i, f in enumerate(frames): s.paste(f, (i * C, 0))
    s.save(OUT + fn); return len(frames)
def base(sheet):
    im = Image.open(SV + sheet + '.png').convert('RGBA'); return im.crop((C, 0, 2 * C, C))   # motion 0 frame 1 (menghadap kiri)
def portrait(f, fn):
    p = crisp_portrait(f); W = max(200, p.width + 8); can = Image.new('RGBA', (W, 300), (0, 0, 0, 0))
    can.paste(p, ((W - p.width) // 2, 300 - p.height), p); can.save(OUT + fn)
    M['images']['portrait/' + fn[9:-4]] = {'file': fn, 'w': W, 'h': 300}
for role, sheet in list(NPC.items()) + [('veyr', 'MZ_Evil1_5')]:
    f = base(sheet); key = 'boss_veyr' if role == 'veyr' else 'npc_' + role
    fn = f'{key}_walk.png'; n = strip(synth_walk(f.transpose(Image.FLIP_LEFT_RIGHT), 8), fn)
    M['anims'][key]['set']['walk'] = {'file': fn, 'fw': C, 'fh': C, 'n': n, 'fps': 10, 'loop': True}
    portrait(f, f'portrait_{role}.png')
# Nara (FREE Knight) setinggi Aren: NPC_SCALE 0.78 -> efektif ~1.02
M['anims']['npc_hunter']['ppu'] = round(0.78 / 1.02, 4)
open(MAN, 'w').write(pre + json.dumps(M) + ';')
print('ok r12')
