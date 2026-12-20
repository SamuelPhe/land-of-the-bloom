# Land of the Bloom - ronde 9: aset dari Source.zip + sprite dipotong dari screenshot Ellie
# Menulis PNG ke OUT dan memperbarui manifest (assets.js) web.
import sys, os, json, glob, math, pickle
sys.path.insert(0, '/tmp/r9')
import numpy as np
from PIL import Image

SRC = '/tmp/src9/Source/'
OUT = sys.argv[1] if len(sys.argv) > 1 else '/tmp/build/web/assets/'
MAN = '/tmp/build/web/assets.js'
txt = open('/tmp/r9/assets.js.bak').read(); pre = 'window.MANIFEST='; M = json.loads(txt[len(pre):].rstrip().rstrip(';'))
M.setdefault('fx', {})

def save_strip(frames, name):
    fw, fh = frames[0].size; s = Image.new('RGBA', (fw * len(frames), fh), (0, 0, 0, 0))
    for i, f in enumerate(frames): s.paste(f, (i * fw, 0))
    s.save(OUT + name); return fw, fh

# ---------------------------------------------------------------- animasi prosedural untuk sprite statis
def tf(S, CW, CH, dx=0, dy=0, sx=1.0, sy=1.0, shear=0.0, rot=0.0, alpha=1.0, tint=None, ta=0.0):
    W, H = S.size
    im = S
    if tint is not None and ta > 0:
        a = np.array(im).astype(float); c = np.array(tint, float)
        a[..., :3] = a[..., :3] * (1 - ta) + c * ta; im = Image.fromarray(a.clip(0, 255).astype(np.uint8))
    # titik acuan: tengah bawah sprite -> (CW/2+dx, CH-1+dy)
    # inverse affine: canvas (X,Y) -> sprite (x,y)
    bx, by = CW / 2 + dx, CH - 1 + dy
    cr, sr = math.cos(rot), math.sin(rot)
    # forward: p' = R * (Sh * (S * (p - pivot))) + base ; pivot = (W/2, H)
    # build forward matrix A (2x2)
    Sm = np.array([[sx, 0], [0, sy]]); Sh = np.array([[1, -shear / max(1, H)], [0, 1]]); R = np.array([[cr, -sr], [sr, cr]])
    A = R @ Sh @ Sm; Ai = np.linalg.inv(A)
    # sprite = Ai*(P-base)+pivot
    a, b = Ai[0]; c, d = Ai[1]
    e = W / 2 - (a * bx + b * by); f = H - (c * bx + d * by)
    out = im.transform((CW, CH), Image.AFFINE, (a, b, e, c, d, f), resample=Image.NEAREST)
    if alpha < 1:
        arr = np.array(out); arr[..., 3] = (arr[..., 3] * alpha).astype(np.uint8); out = Image.fromarray(arr)
    return out

def static_anims(S, kind='ground', extra=()):
    W, H = S.size
    padx = int(H * 0.45) + 6; CW = W + 2 * padx; CH = H + 10
    F = lambda **k: tf(S, CW, CH, **k)
    A = {}
    if kind == 'fly':
        A['idle'] = [F(dy=-round(2 * math.sin(i / 6 * 2 * math.pi)) - 3) for i in range(6)]
        A['walk'] = [F(dy=-round(2 * math.sin(i / 6 * 2 * math.pi)) - 3, shear=1 if i % 2 else -1) for i in range(6)]
        A['atk'] = [F(dx=-1, dy=-4, shear=-2), F(dx=-2, dy=-5, shear=-3), F(dx=4, dy=-1, shear=3, tint=(255, 255, 255), ta=0.35), F(dx=5, dy=0, shear=3), F(dx=3, dy=-2), F(dx=1, dy=-3)]
        A['die'] = [F(dy=-3 + i * 2, rot=i * 0.25, alpha=1 - i / 7, sy=1 - i * 0.05) for i in range(6)]
    else:
        A['idle'] = [F(sy=1.0), F(sy=0.98), F(sy=0.96), F(sy=0.98)]
        A['walk'] = [F(dy=[0, -1, -2, -1, 0, -1][i], shear=[1, 1, 0, -1, -1, 0][i]) for i in range(6)]
        A['atk'] = [F(dx=-1, shear=-2), F(dx=-2, shear=-4, sy=0.97), F(dx=4, shear=4, tint=(255, 255, 255), ta=0.3), F(dx=5, shear=3), F(dx=3, shear=1), F(dx=1)]
        A['die'] = [F(rot=-i * 0.12, sy=1 - i * 0.1, dx=-i, alpha=1 if i < 3 else 1 - (i - 2) / 4.5) for i in range(6)]
    A['hurt'] = [F(dx=-2, tint=(255, 255, 255), ta=0.7, **({'dy': -3} if kind == 'fly' else {})), F(dx=-2, tint=(255, 60, 60), ta=0.35, **({'dy': -3} if kind == 'fly' else {})), F(dx=-1, **({'dy': -3} if kind == 'fly' else {}))]
    if 'atk2' in extra: A['atk2'] = [F(dy=-2, shear=-1), F(dy=-4, shear=-3, sy=1.02), F(dx=3, dy=0, shear=5, sy=0.94, tint=(255, 240, 200), ta=0.3), F(dx=3, shear=3), F(dx=1)]
    if 'throw' in extra: A['throw'] = [F(sy=1.02, shear=-1), F(sy=1.05, shear=-2, tint=(200, 120, 255), ta=0.15), F(sy=1.05, shear=-2, tint=(200, 120, 255), ta=0.3), F(sy=1.0, shear=2), F(dx=1, shear=1), F()]
    if 'run' in extra: A['run'] = [F(dx=[0, 1, 0, -1][i % 4], dy=[0, -2, -3, -1][i % 4], shear=3) for i in range(6)]
    if 'leap' in extra: A['leap'] = [F(sy=0.9), F(dy=-2, sy=1.08, shear=2), F(dy=-3, shear=3), F(dy=-3, shear=2), F(dy=-2, rot=0.15), F(dy=-1)]
    if 'land' in extra: A['land'] = [F(sy=0.85, sx=1.1), F(sy=0.92), F(sy=1.0)]
    return A, CW, CH

FPS = {'idle': 6, 'walk': 9, 'run': 14, 'atk': 12, 'atk2': 12, 'throw': 10, 'hurt': 12, 'die': 8, 'leap': 12, 'land': 12}
LOOP = {'idle', 'walk', 'run'}

def add_anim(key, A, CW, CH, ax=None, ay=None, ppu=1.0, fps=None, alias=None):
    sets = {}
    for an, frames in A.items():
        fn = f'{key}_{an}.png'; fw, fh = save_strip(frames, fn)
        sets[an] = {'file': fn, 'fw': fw, 'fh': fh, 'n': len(frames), 'fps': (fps or FPS).get(an, 10), 'loop': an in LOOP}
    for a, b in (alias or {}).items():
        if b in sets: sets[a] = dict(sets[b])
    M['anims'][key] = {'ppu': ppu, 'ax': CW / 2 if ax is None else ax, 'ay': CH - 1 if ay is None else ay, 'w': CW, 'h': CH, 'set': sets}

ext = dict(pickle.load(open('/tmp/r9/extracted.pkl', 'rb')))
def clean(arr):
    im = Image.fromarray(arr)
    a = np.array(im); al = a[..., 3] > 0
    # buang garis tipis sisa kotak merah (baris dengan 1 px tinggi melebar)
    from scipy import ndimage
    lab, n = ndimage.label(al, structure=np.ones((3, 3)))
    for i, sl in enumerate(ndimage.find_objects(lab)):
        h = sl[0].stop - sl[0].start; w = sl[1].stop - sl[1].start
        if h <= 2 and w >= 4: a[lab == i + 1] = 0
    # buang garis abu-abu sisa bingkai di baris paling atas
    im = Image.fromarray(a); a = np.array(im.crop(im.getbbox()))
    while a.shape[0] > 4:
        row = a[0]; op = row[..., 3] > 0; px = row[op][:, :3].astype(int)
        if len(px) and (px.max(axis=1) - px.min(axis=1)).max() < 16: a = a[1:]
        else: break
    im = Image.fromarray(a); return im.crop(im.getbbox())

# kaki (baris bawah badan) & pusat badan: kolom terpadat, bukan bbox (senjata yang menjuntai diabaikan)
def body_anchor(S, CW, CH):
    a = np.array(S)[..., 3] > 0; W, H = S.size
    cnt = a.sum(axis=0); body = np.flatnonzero(cnt >= cnt.max() * 0.45)
    c0, c1 = body.min(), body.max(); feet = max(np.flatnonzero(a[:, x]).max() for x in range(c0, c1 + 1) if a[:, x].any())
    return CW / 2 + ((c0 + c1 + 1) / 2 - W / 2), CH - 1 - (H - 1 - feet)

def by_prefix(p):
    for k, v in ext.items():
        if k.startswith(p): return clean(v)
    raise KeyError(p)

# --- musuh baru (kroco stage 2, dari kotak merah)
KROCO = [('s1_', 'd_cross', 'ground'), ('s2_', 'd_trident', 'ground'), ('s3_', 'd_glaive', 'ground'), ('s4_', 'd_flame', 'ground'),
         ('s5_', 'd_skull', 'fly'), ('s6_', 'd_viking', 'ground'), ('s7_', 'd_bat', 'fly'), ('s8_', 'd_spear', 'ground'),
         ('s9_', 'd_brute', 'ground'), ('s10_', 'd_cult', 'ground')]
for pfx, key, kind in KROCO:
    S = by_prefix(pfx); A, CW, CH = static_anims(S, kind); ax, ay = body_anchor(S, CW, CH); add_anim(key, A, CW, CH, ax=ax, ay=ay)
# boss golem magma, reaper, kavaleri
S = clean(ext['golem']); A, CW, CH = static_anims(S, 'ground', extra=('atk2',)); ax, ay = body_anchor(S, CW, CH); add_anim('boss_magma', A, CW, CH, ax=ax, ay=ay, fps={**FPS, 'atk': 9, 'walk': 6})
S = clean(ext['reaper']); A, CW, CH = static_anims(S, 'ground', extra=('throw', 'run', 'leap', 'land', 'atk2')); ax, ay = body_anchor(S, CW, CH); add_anim('boss_reaper', A, CW, CH, ax=ax, ay=ay, alias={'run_atk': 'run'})
S = clean(ext['cav']); A, CW, CH = static_anims(S, 'ground', extra=('atk2',)); ax, ay = body_anchor(S, CW, CH); add_anim('unit_cavalry', A, CW, CH, ax=ax, ay=ay, alias={'throw': 'atk'}, fps={**FPS, 'walk': 12})

# --- Demon_A (animasi asli Tiny RPG 02)
DA = SRC + 'x_Tiny RPG Character Asset Pack 02 v1.01-Free Demon_A&Blood Monster_A/Tiny RPG Character Asset Pack 02 -Free Demon_A&Blood Monster_A/Characters(100x100 split)/Demon_A/Demon_A/'
def grid_frames(path, fw, fh, n=None, row=0):
    im = Image.open(path).convert('RGBA'); k = n or im.width // fw
    return [im.crop((i * fw, row * fh, i * fw + fw, row * fh + fh)) for i in range(k)]
dmap = {'idle': 'Idle', 'walk': 'Walk', 'atk': 'Attack01', 'atk2': 'Attack02', 'hurt': 'Hurt', 'die': 'Death'}
fr = {a: grid_frames(DA + f'Demon_A_{b}.png', 100, 100) for a, b in dmap.items()}
def union_crop(fr, pad=2):
    bb = None
    for fs in fr.values():
        for f in fs:
            b = f.getbbox()
            if b: bb = b if bb is None else (min(bb[0], b[0]), min(bb[1], b[1]), max(bb[2], b[2]), max(bb[3], b[3]))
    x0, y0, x1, y1 = bb[0] - pad, bb[1] - pad, bb[2] + pad, bb[3] + 1
    return {a: [f.crop((x0, y0, x1, y1)) for f in fs] for a, fs in fr.items()}, (x0, y0, x1, y1)
def feet_y(frames):
    f = frames[0]; a = np.array(f)[..., 3]; rows = np.flatnonzero(a.sum(axis=1)); return rows.max()
frc, bb = union_crop(fr)
# pusat badan di frame idle
def body_cx(f):
    a = np.array(f)[..., 3]; cols = np.flatnonzero(a.sum(axis=0)); return (cols.min() + cols.max()) / 2
fy = feet_y(frc['idle']); cw, ch = frc['idle'][0].size
add_anim('demon_a', frc, cw, ch, ax=body_cx(frc['idle'][0]), ay=fy, fps={**FPS, 'atk': 14, 'atk2': 14})

# --- NightBorne (Boss Fase 2): grid 80x80, baris idle9 run6 atk12 hurt5 death23
NB = SRC + 'x_Boss Phase 2/NightBorne.png'
rows = [('idle', 9), ('walk', 6), ('atk', 12), ('hurt', 5), ('die', 23)]
fr = {a: grid_frames(NB, 80, 80, n, r) for r, (a, n) in enumerate(rows)}
frc, bb = union_crop(fr)
fy = feet_y(frc['idle']); cw, ch = frc['idle'][0].size
add_anim('boss_nightborne', frc, cw, ch, ax=body_cx(frc['idle'][0]), ay=fy, fps={**FPS, 'idle': 10, 'walk': 12, 'atk': 16, 'die': 14},
         alias={'run': 'walk', 'throw': 'atk', 'leap': 'walk', 'land': 'idle', 'run_atk': 'walk'})
M['anims']['boss_nightborne']['set']['throw'] = dict(M['anims']['boss_nightborne']['set']['atk'])

# --- Nara (penyihir): menggantikan sprite npc_hunter, ppu 2 (diperbesar 2x)
NR = SRC + 'x_Nara/'
def seq(d): return [Image.open(f).convert('RGBA') for f in sorted(glob.glob(NR + d + '/frame_*.png'))]
def fit(frames, size):
    out = []
    for f in frames:
        c = Image.new('RGBA', (size, size)); c.paste(f, ((size - f.width) // 2, (size - f.height) // 2)); out.append(c)
    return out
nf = {'idle': fit(seq('u_Idle_Idle/south-east'), 68), 'side': fit(seq('u_Idle_Idle/south-east'), 68)[::2],
      'run': fit(seq('u_Running_Running/east'), 68), 'shoot': fit(seq('u_attack_casting wand /east'), 68)}
nf = {a: [f.resize((136, 136), Image.NEAREST) for f in fs] for a, fs in nf.items()}
nfc, bb = union_crop(nf, pad=4)
fy = feet_y(nfc['idle']); cw, ch = nfc['idle'][0].size
sets = {}
for an, fs in nfc.items():
    fn = f'npc_hunter_{an}.png'; fw, fh = save_strip(fs, fn)
    sets[an] = {'file': fn, 'fw': fw, 'fh': fh, 'n': len(fs), 'fps': {'idle': 8, 'side': 3, 'run': 12, 'shoot': 14}[an], 'loop': an != 'shoot'}
sets['side']['ax'] = body_cx(nfc['side'][0])
M['anims']['npc_hunter'] = {'ppu': 2, 'ax': body_cx(nfc['idle'][0]), 'ay': fy, 'w': cw, 'h': ch, 'set': sets}

# --- potret: Nara (hunter) dan Veyr (dari Dark Assassin)
def portrait(src, name, crop_top=0.0, scale=None):
    b = src.getbbox(); s = src.crop(b)
    if crop_top: s = s.crop((0, 0, s.width, int(s.height * (1 - crop_top))))
    k = scale or max(1, min(200 // s.width, 290 // s.height))
    s = s.resize((s.width * k, s.height * k), Image.NEAREST)
    c = Image.new('RGBA', (max(170, s.width + 10), 300)); c.paste(s, ((c.width - s.width) // 2, 300 - s.height), s)
    c.save(OUT + f'portrait_{name}.png'); M['images'][f'portrait/{name}'] = {'file': f'portrait_{name}.png', 'w': c.width, 'h': 300}
portrait(seq('u_Idle_Idle/south-west')[0], 'hunter')
asn = Image.open('/tmp/build/web/assets/boss_assassin_idle.png').convert('RGBA'); A_ = M['anims']['boss_assassin']['set']['idle']
portrait(asn.crop((0, 0, A_['fw'], A_['fh'])).transpose(Image.FLIP_LEFT_RIGHT), 'veyr')

# --- ikon senjata & ramuan (Icon Pack + Kyrise RPG Icon Pack)
IP = Image.open(SRC + 'Icon Pack.png').convert('RGBA')
KY = SRC + "x__RPG_Icon_Pack_V1.3/Kyrise's 16x16 RPG Icon Pack - V1.3/icons/32x32/"
def ipc(i): r, c = divmod(i, 6); return IP.crop((c * 32, r * 32, c * 32 + 32, r * 32 + 32))
ICONS = {'wood': ('k', 'sword_01a'), 'iron': ('k', 'sword_02c'), 'dagger': ('p', 24), 'bow': ('k', 'bow_02a'), 'spear': ('p', 13),
         'flame': ('p', 0), 'frost': ('p', 8), 'staff': ('k', 'staff_02b'), 'thunder': ('p', 12), 'moon': ('p', 14),
         'phoenix': ('p', 4), 'glacier': ('p', 1), 'voidblade': ('p', 15), 'verdant': ('p', 20), 'gale': ('k', 'bow_03b'), 'sage': ('k', 'staff_03e'),
         'potion': ('k', 'potion_02a'), 'bigpotion': ('k', 'potion_03a')}
for id_, (src, ref) in ICONS.items():
    im = ipc(ref) if src == 'p' else Image.open(KY + ref + '.png').convert('RGBA')
    fn = f'ui_it_{id_}.png'; im.save(OUT + fn); M['images'][f'ui/it_{id_}'] = {'file': fn, 'w': 32, 'h': 32}
M['images'].pop('ui/it_elixir', None)

# --- efek (PVFX Foundry CC0 + Super Pixel Effects Gigapack)
PV = glob.glob(SRC + 'x_pvfx*')[0] + '/effects/'
PVFX = {  # nama: (efek, varian)
    'slash': ('melee/sword-combo', None), 'xslash': ('melee/x-slash', None), 'dagger': ('melee/dagger-slash', None),
    'cleave': ('melee/heavy-cleave', None), 'smash': ('melee/hammer-smash', None), 'thrust': ('melee/spear-thrust', None),
    'spin': ('melee/spin-slash', None), 'sweep': ('melee/greatsword-sweep', None), 'scythe': ('melee/scythe-reap', None),
    'hit': ('impacts/hit-spark', None), 'crit': ('impacts/crit-hit', None), 'poof': ('impacts/death-poof', None), 'slam': ('impacts/ground-slam', None),
    'fireimp': ('fire/fireball-impact', None), 'flames': ('fire/ground-flames', None), 'lava': ('fire/lava-burst', None),
    'firepillar': ('fire/fire-pillar', None), 'meteor': ('fire/meteor-strike', None),
    'iceshatter': ('ice/ice-shatter', None), 'frostnova': ('ice/frost-nova', None),
    'lstrike': ('lightning/lightning-strike', None), 'static': ('lightning/static-burst', None),
    'arcimp': ('projectiles/arcane-bolt-impact', None), 'arcbolt': ('projectiles/arcane-bolt-flight', None),
    'fireball': ('projectiles/fireball-flight', None), 'iceshard': ('projectiles/ice-shard-flight', None),
    'shadowbolt': ('projectiles/shadow-bolt-flight', None), 'shadowimp': ('projectiles/shadow-bolt-impact', None),
    'shburst': ('shadow/shadow-burst', None), 'void': ('shadow/void-implosion', None), 'shspikes': ('shadow/shadow-spikes', None),
    'soul': ('shadow/soul-harvest', None), 'darkmist': ('shadow/dark-mist', None),
    'warn': ('telegraphs/danger-exclamation', None), 'roar': ('telegraphs/boss-roar-wave', None), 'enrage': ('telegraphs/enrage-flare', None),
    'summon': ('arcane/portal-summon', None), 'cast': ('arcane/arcane-cast', None), 'heal': ('ui/heal-plus', None), 'levelup': ('ui/level-up', None),
    'coin': ('ui/coin-pickup', None), 'potion': ('ui/potion-drink', None), 'windwave': ('wind/wind-slash-wave', None),
    'earth': ('nature/earth-spike', None), 'holy': ('holy/holy-nova', None), 'shieldfx': ('holy/shield-bubble', None),
    'dashfx': ('movement/air-dash-burst', None), 'jumpring': ('movement/double-jump-ring', None), 'dust': ('smoke/landing-dust', None),
    'emberx': ('melee/x-slash', 'ember'), 'voidx': ('melee/x-slash', 'void'),
}
def pvfx(eff, var):
    base = PV + eff + ('/variants/' + var if var else '') + '/lit/grid/'
    if not os.path.exists(base + 'manifest.json'):
        base = PV + eff + ('/variants/' + var if var else '') + '/strict/grid/'
    m = json.load(open(base + 'manifest.json')); sh = Image.open(base + 'sprite-sheet.png').convert('RGBA')
    fw, fh = m['source_size']; frames = []
    for f in m['frames']:
        s = f['sheet']; frames.append(sh.crop((s['x'], s['y'], s['x'] + s['width'], s['y'] + s['height'])).resize((fw, fh), Image.NEAREST) if (s['width'], s['height']) != (fw, fh) else sh.crop((s['x'], s['y'], s['x'] + fw, s['y'] + fh)))
    dur = np.mean([f['duration']['numerator_ms'] / f['duration']['denominator'] for f in m['frames']])
    return frames, 1000 / dur, m['pivot'], m.get('loop_mode', 'none') != 'none'
for name, (eff, var) in PVFX.items():
    try: frames, fps, piv, loop = pvfx(eff, var)
    except Exception as e: print('skip', name, eff, e); continue
    fn = f'fx_{name}.png'; fw, fh = save_strip(frames, fn)
    M['fx'][name] = {'file': fn, 'fw': fw, 'fh': fh, 'n': len(frames), 'fps': round(fps, 2), 'px': piv[0], 'py': piv[1], 'loop': loop}
GP = SRC + 'x_Super Pixel Effects Gigapack (Free Version) v3.4.0/Super Pixel Effects Gigapack (Free Version)/spritesheet/'
GIGA = {'boom': 'Explosions/epic_explosion_001', 'boom2': 'Explosions/stylized_explosion_002', 'lightning': 'Lightning/lightning_strike_001',
        'lburst': 'Lightning/lightning_burst_001', 'claw': 'Fantasy Spells/attack_claw_001', 'gslash': 'Fantasy Spells/attack_slash_001',
        'death': 'Fantasy Spells/spell_death_001', 'healg': 'Fantasy Spells/spell_heal_001', 'sparkle': 'Magic Bursts/round_sparkle_burst_001',
        'impact': 'Impacts/symmetrical_impact_002'}
for name, rel in GIGA.items():
    ds = sorted(glob.glob(GP + rel + '/*/'));
    d = [x for x in ds if 'small' in x] or ds
    d = d[0]; lines = [l for l in open(d + 'spritesheet.txt').read().splitlines() if '=' in l]
    sh = Image.open(d + 'spritesheet.png').convert('RGBA'); frames = []
    for l in lines:
        x, y, w, h = map(int, l.split('=')[1].split()); frames.append(sh.crop((x, y, x + w, y + h)))
    fn = f'fx_{name}.png'; fw, fh = save_strip(frames, fn)
    M['fx'][name] = {'file': fn, 'fw': fw, 'fh': fh, 'n': len(frames), 'fps': 18, 'px': fw / 2, 'py': fh / 2, 'loop': False}

open(MAN, 'w').write(pre + json.dumps(M, default=lambda o: o.item() if hasattr(o, 'item') else str(o)) + ';')
print('anims', len(M['anims']), 'fx', len(M['fx']), 'images', len(M['images']))
