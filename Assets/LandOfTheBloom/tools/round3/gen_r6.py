# Ronde 6: bunga & pohon untuk mengganti kebun sayur di desa (dari paket_latar_4waktu_dan_props/props/hutan)
import json, os, sys
from PIL import Image
X = '/tmp/assets/x/paket_latar_4waktu_dan_props/props/hutan/'; OUT = sys.argv[1]
props = {'wildflowers': ('prop_hutan_wildflowers.png', 16), 'oaktree': ('prop_hutan_oak_tree.png', 84), 'birchtree': ('prop_hutan_birch_tree.png', 80)}
man = {}
for k, (f, h) in props.items():
    im = Image.open(X + f).convert('RGBA'); im = im.crop(im.getchannel('A').getbbox())
    H = h * 2; W = round(im.width * H / im.height); im = im.resize((W, H), Image.LANCZOS)
    fn = f'prop_{k}.png'; im.save(os.path.join(OUT, fn)); man['prop/' + k] = {'file': fn, 'w': W, 'h': H}
print(json.dumps(man))
