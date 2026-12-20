# Membuat sprite NPC menghadap samping (dipakai saat NPC berbicara) dari paket_karakter/characters/npc.
# Hasil dibalik agar menghadap KANAN (arah default engine), tinggi disamakan dengan sprite idle depan.
# 2 frame: normal + napas (badan atas turun 1 px).
import sys, os, json
from PIL import Image
SRC, OUT = sys.argv[1], sys.argv[2]   # SRC = folder npc_*.png sisi, OUT = folder assets (berisi npc_*_idle.png)
info = {}
for f in sorted(os.listdir(SRC)):
    if not f.startswith('npc_') or not f.endswith('.png'): continue
    n = f[4:-4]; front = os.path.join(OUT, 'npc_%s_idle.png' % n)
    if not os.path.exists(front): continue
    fr = Image.open(front).convert('RGBA'); fw = fr.width // 4; fr0 = fr.crop((0, 0, fw, fr.height)); fb = fr0.getbbox()
    H = fr.height; th = fb[3] - fb[1]; bottom = fb[3]
    s = Image.open(os.path.join(SRC, f)).convert('RGBA'); s = s.crop(s.getbbox()).transpose(Image.FLIP_LEFT_RIGHT)
    sw = max(1, round(s.width * th / s.height)); s = s.resize((sw, th), Image.LANCZOS)
    # rapikan alpha agar tetap tajam seperti pixel art
    px = s.load()
    for y in range(s.height):
        for x in range(s.width):
            r, g, b, a = px[x, y]; px[x, y] = (r, g, b, 255 if a >= 110 else 0)
    W = sw + 4; sheet = Image.new('RGBA', (W * 2, H), (0, 0, 0, 0))
    sheet.paste(s, (2, bottom - th), s)
    # frame napas: bagian atas (di atas pinggang) turun 1 px
    cut = int(th * 0.55); top = s.crop((0, 0, sw, cut)); bot = s.crop((0, cut, sw, th))
    sheet.paste(bot, (W + 2, bottom - th + cut), bot); sheet.paste(top, (W + 2, bottom - th + 1), top)
    sheet.save(os.path.join(OUT, 'npc_%s_side.png' % n))
    # titik pijak = pusat massa piksel kaki (40% bawah), agar tongkat/senjata tidak menggeser posisi
    lo = s.crop((0, int(th * 0.6), sw, th)); a = lo.getchannel('A').load(); sx = cnt = 0
    for y in range(lo.height):
        for x in range(lo.width):
            if a[x, y]: sx += x; cnt += 1
    info[n] = {'fw': W, 'fh': H, 'ax': round(2 + (sx / cnt if cnt else sw / 2), 1)}
print(json.dumps(info))
