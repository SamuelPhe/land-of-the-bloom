# Gabungkan semua strip animasi satu tokoh menjadi 1 lembar (set ditumpuk vertikal, offset 'sy') supaya artifact < 512 file.
import json, os, sys
from PIL import Image
D = sys.argv[1].rstrip('/') + '/'; MAN = D + 'assets.js'; pre = 'window.MANIFEST='
M = json.loads(open(MAN).read()[len(pre):].rstrip().rstrip(';'))
used_other = set(v['file'] for v in M['images'].values()) | set(v['file'] for v in M['fx'].values())
removed = set()
for name, A in M['anims'].items():
    files = []
    for s in A['set'].values():
        if s['file'] not in files: files.append(s['file'])
    if len(files) < 2: continue
    ims = {f: Image.open(D + 'assets/' + f).convert('RGBA') for f in files}
    W = max(i.width for i in ims.values()); H = sum(i.height for i in ims.values())
    sheet = Image.new('RGBA', (W, H)); off = {}; y = 0
    for f in files: sheet.paste(ims[f], (0, y)); off[f] = y; y += ims[f].height
    out = 'pk_' + name + '.png'; sheet.save(D + 'assets/' + out, optimize=True)
    for s in A['set'].values(): s['sy'] = off[s['file']]; s['file'] = out
    removed |= set(files)
for f in removed - used_other:
    if os.path.exists(D + 'assets/' + f): os.remove(D + 'assets/' + f)
# file yang tidak dirujuk lagi
txt = json.dumps(M) + ''.join(open(D + f).read() for f in ['game.js', 'engine.js', 'entities.js', 'levels.js', 'index.html'])
for f in os.listdir(D + 'assets'):
    if f not in txt: os.remove(D + 'assets/' + f)
open(MAN, 'w').write(pre + json.dumps(M) + ';')
print('files', len(os.listdir(D + 'assets')))
