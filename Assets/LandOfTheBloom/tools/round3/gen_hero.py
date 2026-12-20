# Derive extra hero animations from the free Male Hero frames (Ozzbit Games).
import sys, math
from PIL import Image, ImageChops
SRC = sys.argv[1]; OUT = sys.argv[2]
FW, FH = 102, 51
PX, PY = 46, 51   # pivot = feet
def frames(name):
    im = Image.open(f'{SRC}/hero_{name}.png').convert('RGBA')
    return [im.crop((i*FW, 0, (i+1)*FW, FH)) for i in range(im.width // FW)]
F = {n: frames(n) for n in ['idle','walk','run','jump','fall','fall_loop','atk','atk_end']}
def xf(img, sx=1.0, sy=1.0, rot=0.0, shear=0.0, dx=0, dy=0, mirror=False, px=PX, py=PY):
    # map output (x,y) -> input via inverse affine around pivot
    if mirror: img = img.transpose(Image.FLIP_LEFT_RIGHT); px2 = FW - 1 - px
    else: px2 = px
    c, s = math.cos(rot), math.sin(rot)
    # forward: p' = P + R * S * Sh * (p - P) + d ; build inverse numerically
    # M = R*S*Sh ; Sh = [[1,shear],[0,1]]
    a = sx; b = sx*shear; d_ = 0; e = sy
    m00 = c*a - s*d_; m01 = c*b - s*e; m10 = s*a + c*d_; m11 = s*b + c*e
    det = m00*m11 - m01*m10
    i00, i01, i10, i11 = m11/det, -m01/det, -m10/det, m00/det
    ox, oy = px2 + dx, py + dy   # output pivot
    # input = P + Minv*(out - O)
    coeffs = (i00, i01, px2 - i00*ox - i01*oy, i10, i11, py - i10*ox - i11*oy)
    return img.transform((FW, FH), Image.AFFINE, coeffs, Image.NEAREST)
def tint(img, col, k):
    r, g, b, a = img.split()
    flat = Image.new('RGBA', img.size, col + (255,))
    mixed = Image.blend(img, flat, k); mixed.putalpha(a); return mixed
def alpha(img, k):
    r, g, b, a = img.split(); a = a.point(lambda v: int(v*k)); return Image.merge('RGBA', (r, g, b, a))
def over(*imgs):
    base = Image.new('RGBA', (FW, FH), (0,0,0,0))
    for im in imgs: base.alpha_composite(im)
    return base
def save(name, fr):
    sheet = Image.new('RGBA', (FW*len(fr), FH), (0,0,0,0))
    for i, f in enumerate(fr): sheet.alpha_composite(f, (i*FW, 0))
    sheet.save(f'{OUT}/hero_{name}.png'); print(name, len(fr))
def turn(src):
    # sheet drawn with the NEW facing: first half mirrored (old facing) squeezing, second half expanding
    a, b = src[0], src[len(src)//2]
    return [xf(a, sx=0.7, mirror=True), xf(a, sx=0.3, mirror=True), xf(b, sx=0.35), xf(b, sx=0.75)]
save('idle_turn', turn(F['idle']))
save('walk_turn', turn(F['walk']))
save('run_turn', [xf(F['run'][2], sx=0.8, shear=0.25, mirror=True), xf(F['run'][4], sx=0.35, shear=0.2, mirror=True), xf(F['run'][5], sx=0.4, shear=-0.2), xf(F['run'][6], sx=0.8, shear=-0.15)])
save('run_to_idle', [xf(F['run'][3], shear=0.25, sy=0.95), xf(F['run'][8], shear=0.18, sy=0.92), xf(F['idle'][0], shear=0.1, sy=0.94), xf(F['idle'][0], sy=0.98)])
def dash(i):
    body = xf(F['run'][i], shear=-0.35, sx=1.1, sy=0.92)
    ghosts = [tint(alpha(xf(F['run'][i], shear=-0.35, sx=1.1, sy=0.92, dx=-10*k), 0.45/k), (140,220,255), 0.6) for k in (2, 1)]
    return over(*ghosts, body)
save('dash', [dash(3), dash(4), dash(9), dash(3)])
save('slide', [xf(F['run'][4], sx=1.15, sy=0.7, shear=0.5), xf(F['run'][4], sx=1.2, sy=0.62, shear=0.55, dx=2), xf(F['run'][5], sx=1.2, sy=0.62, shear=0.55, dx=2)])
save('wall_slide', [xf(f, rot=-0.12, dx=4, mirror=True) for f in F['fall_loop']])
save('wall_jump', [xf(F['jump'][0], sy=0.85, mirror=True)] + [xf(F['jump'][i], rot=0.15*(1 - j/3)) for j, i in enumerate([3, 4, 5])])
save('ledge_hang', [xf(f, sx=1.0, dy=-1*(i % 2), dx=-4) for i, f in enumerate(F['fall_loop'])])
save('ledge_climb', [xf(F['fall_loop'][0], dx=-4), xf(F['jump'][0], sy=0.8, shear=-0.2), xf(F['jump'][0], sy=0.9, shear=-0.1), xf(F['idle'][0], sy=0.96), F['idle'][0]])
# combos: 2 = lunge with forward shear, 3 = rising spin slash
save('combo2', [xf(f, shear=-0.2, dx=5) for f in F['atk']])
save('combo2_end', [xf(f, shear=-0.1, dx=5 - 1.5*i) for i, f in enumerate(F['atk_end'])])
save('combo3', [xf(F['jump'][0], sy=0.85)] + [xf(f, rot=-0.35, sx=1.08, sy=1.08, dy=-3) for f in F['atk']])
save('combo3_end', [xf(f, rot=-0.15*(1 - i/4), dy=-2 + i*0.5) for i, f in enumerate(F['atk_end'])])
save('hurt', [tint(xf(F['idle'][0], shear=0.3, dx=-2), (255,255,255), 0.85), tint(xf(F['idle'][0], shear=0.25, dx=-3), (255,80,80), 0.45), xf(F['idle'][0], shear=0.12, dx=-1)])
dd = []
for i in range(8):
    k = min(1, i/5); src = F['fall'][min(i, 3)] if i < 4 else F['fall_loop'][0]
    im = xf(src, rot=-k*math.pi/2*0.98, dy=-2*math.sin(k*math.pi) - 9*k, px=46, py=50)
    if i >= 6: im = tint(im, (80,40,90), 0.3*(i-5))
    dd.append(im)
save('death', dd)
