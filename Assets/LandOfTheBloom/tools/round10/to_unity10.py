# Ronde 10: salin aset web -> Unity Resources/LOTB + perbarui manifest.json (anim, ikon, fx dengan by/cx/cy, posisi tangan Aren, senjata)
import json, shutil, os
W = '/tmp/build/web/'; U = '/tmp/unity/LandOfTheBloom/Resources/LOTB/'
M = json.loads(open(W + 'assets.js').read()[16:].rstrip(';'))
UM = json.load(open(U + 'manifest.json'))
ANIMS = ['hero', 'd_cross', 'd_trident', 'd_glaive', 'd_flame', 'd_skull', 'd_viking', 'd_bat', 'd_spear', 'd_brute', 'd_cult', 'demon_a',
         'boss_magma', 'boss_reaper', 'unit_cavalry', 'boss_nightborne', 'npc_hunter', 'boss_veyr'] + [k for k in M['anims'] if k.startswith('npc_')]
ANIMS = list(dict.fromkeys(ANIMS))
stem = lambda f: os.path.splitext(f)[0]
files = set()
UM['anims'] = [a for a in UM['anims'] if a['name'] not in ANIMS]
for k in ANIMS:
    A = M['anims'][k]; sets = []
    for an, s in A['set'].items():
        d = {'an': an, 'file': stem(s['file']), 'fw': s['fw'], 'fh': s['fh'], 'n': s['n'], 'fps': s['fps'], 'loop': s['loop']}
        if 'ax' in s: d['ax'] = s['ax']
        sets.append(d); files.add(s['file'])
    UM['anims'].append({'name': k, 'ppu': A['ppu'], 'ax': A['ax'], 'ay': A['ay'], 'set': sets})
newimg = [k for k in M['images'] if k.startswith('ui/it_') or k.startswith('portrait/')]
UM['images'] = [i for i in UM['images'] if i['key'] not in newimg and i['key'] != 'ui/it_elixir']
for k in newimg:
    I = M['images'][k]; UM['images'].append({'key': k, 'file': stem(I['file']), 'w': I['w'], 'h': I['h']}); files.add(I['file'])
files.add('portrait_hunter.png')
# font BoldPixels (CC BY-SA 4.0) -> Resources/LOTB/BoldPixels.ttf
shutil.copy(W + 'BoldPixels.ttf', U + 'BoldPixels.ttf')
UM['fx'] = []
for k, F in M['fx'].items():
    UM['fx'].append({'key': k, 'file': stem(F['file']), 'fw': F['fw'], 'fh': F['fh'], 'n': F['n'], 'fps': F['fps'], 'px': F['px'], 'py': F['py'], 'loop': F['loop'],
                     'by': F.get('by', 0), 'cx': F.get('cx', 0), 'cy': F.get('cy', 0)}); files.add(F['file'])
# posisi tangan: v = [x, y, sudut] per frame (frame tanpa senjata = 999)
UM['hands'] = []
for an, fr in M['anims']['hero']['hands'].items():
    v = []
    for h in fr: v += (h if h else [999, 999, 999])
    UM['hands'].append({'an': an, 'v': v})
UM['wpn'] = [{'id': k, 'file': stem(w['file']), 'gx': w['gx'], 'gy': w['gy'], 's': w['s'], 'type': w['type']} for k, w in M['wpn'].items()]
for f in files: shutil.copy(W + 'assets/' + f, U + f)
json.dump(UM, open(U + 'manifest.json', 'w'))
print('copied', len(files))
