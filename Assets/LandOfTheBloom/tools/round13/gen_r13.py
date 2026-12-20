# Land of the Bloom - ronde 13: NPC hanya diam + jalan (tanpa pose gaya), animasi mati Aren menapak tanah
import json
from PIL import Image
OUT = '/tmp/build/web/assets/'; MAN = '/tmp/build/web/assets.js'; C = 96
SV = '/tmp/s2/png/MEMORIA/mz/2x/sv_actors/'
pre = 'window.MANIFEST='; M = json.loads(open(MAN).read()[len(pre):].rstrip().rstrip(';'))
import sys; sys.path.insert(0, '/tmp/r12'); from gen_r12_map import NPC
for role, sheet in NPC.items():
    key = 'npc_' + role; f = Image.open(SV + sheet + '.png').convert('RGBA').crop((C, 0, 2 * C, C)).transpose(Image.FLIP_LEFT_RIGHT)
    fn = f'{key}_idle.png'; f.save(OUT + fn)
    one = {'file': fn, 'fw': C, 'fh': C, 'n': 1, 'fps': 1, 'loop': True}   # 1 frame: mesin menambah efek bernapas
    S = M['anims'][key]['set']; S['idle'] = dict(one); S['talk'] = dict(one); S['side'] = dict(one)
# Aren mati: frame terlempar di udara diturunkan agar kaki/badan menapak tanah (garis bawah = 51)
s = M['anims']['hero']['set']['death']; im = Image.open(OUT + s['file']).convert('RGBA'); fw, fh = s['fw'], s['fh']
out = Image.new('RGBA', im.size)
for i in range(s['n']):
    fr = im.crop((i * fw, 0, (i + 1) * fw, fh)); bb = fr.getbbox(); dy = fh - bb[3] if bb else 0
    out.paste(fr, (i * fw, dy), fr)
out.save(OUT + s['file'])
open(MAN, 'w').write(pre + json.dumps(M) + ';')
print('ok r13')
