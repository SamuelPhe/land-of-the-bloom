import json, shutil, os
W='/tmp/build/web/'; U='/tmp/unity/LandOfTheBloom/Resources/LOTB/'
M=json.loads(open(W+'assets.js').read()[16:].rstrip(';'))
UM=json.load(open(U+'manifest.json'))
NEW_ANIMS=['d_cross','d_trident','d_glaive','d_flame','d_skull','d_viking','d_bat','d_spear','d_brute','d_cult','demon_a','boss_magma','boss_reaper','unit_cavalry','boss_nightborne','npc_hunter']
stem=lambda f: os.path.splitext(f)[0]
files=set()
UM['anims']=[a for a in UM['anims'] if a['name'] not in NEW_ANIMS]
for k in NEW_ANIMS:
    A=M['anims'][k]; sets=[]
    for an,s in A['set'].items():
        d={'an':an,'file':stem(s['file']),'fw':s['fw'],'fh':s['fh'],'n':s['n'],'fps':s['fps'],'loop':s['loop']}
        if 'ax' in s: d['ax']=s['ax']
        sets.append(d); files.add(s['file'])
    UM['anims'].append({'name':k,'ppu':A['ppu'],'ax':A['ax'],'ay':A['ay'],'set':sets})
newimg=[k for k in M['images'] if k.startswith('ui/it_') or k in ('portrait/hunter','portrait/veyr')]
UM['images']=[i for i in UM['images'] if i['key'] not in newimg]
for k in newimg:
    I=M['images'][k]; UM['images'].append({'key':k,'file':stem(I['file']),'w':I['w'],'h':I['h']}); files.add(I['file'])
UM['images']=[i for i in UM['images'] if i['key']!='ui/it_elixir']
UM['fx']=[]
for k,F in M['fx'].items():
    UM['fx'].append({'key':k,'file':stem(F['file']),'fw':F['fw'],'fh':F['fh'],'n':F['n'],'fps':F['fps'],'px':F['px'],'py':F['py'],'loop':F['loop']}); files.add(F['file'])
for f in files: shutil.copy(W+'assets/'+f, U+f)
json.dump(UM, open(U+'manifest.json','w'))
print('copied',len(files))
