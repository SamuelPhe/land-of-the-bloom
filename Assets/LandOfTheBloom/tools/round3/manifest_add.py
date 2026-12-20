import json, sys
p = sys.argv[1]; s = open(p).read(); j = json.loads(s[s.index('{'):s.rindex('}')+1])
H = j['anims']['hero']['set']
spec = {'idle_turn':(4,24,False),'walk_turn':(4,24,False),'run_turn':(4,22,False),'run_to_idle':(4,14,False),'dash':(4,20,True),
 'slide':(3,12,True),'wall_slide':(3,8,True),'wall_jump':(4,16,False),'ledge_hang':(3,5,True),'ledge_climb':(5,14,False),
 'combo2':(3,18,False),'combo2_end':(4,16,False),'combo3':(4,16,False),'combo3_end':(4,14,False),'hurt':(3,14,False),'death':(8,10,False)}
for k,(n,fps,loop) in spec.items(): H[k] = {'file':f'hero_{k}.png','fw':102,'fh':51,'n':n,'fps':fps,'loop':loop}
j['images']['prop/bed_sleep'] = {'file':'prop_bed_sleep.png','w':65,'h':68}
for extra in sys.argv[2:]:
    k, v = extra.split('=',1); 
    exec(v)
open(p,'w').write('window.MANIFEST=' + json.dumps(j) + ';')
print(len(H), 'hero anims')
