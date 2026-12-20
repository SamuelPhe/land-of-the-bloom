# Animasi jalan buatan sendiri dari 1 frame sprite MEMORIA (sheet aslinya tidak punya siklus jalan samping yang benar)
import numpy as np, math
from PIL import Image
C = 96
def synth_walk(f, n=8):
    """f: frame RGBA 96x96 menghadap kanan. Kaki dipisah depan/belakang lalu diayun; badan naik-turun."""
    a = np.array(f); al = a[..., 3] > 0; ys, xs = np.nonzero(al)
    yt, yb = ys.min(), ys.max(); H = yb - yt + 1
    # celana (ada celah di antara kaki) -> ayun seluruh kaki; rok/jubah -> hanya ujung kaki
    def runs(row):
        r = 0; prev = False
        for v in row:
            if v and not prev: r += 1
            prev = v
        return r
    hip = int(yt + H * 0.72) // 2 * 2
    two = sum(1 for y in range(hip, yb + 1) if runs(al[y]) >= 2)
    if two < (yb - hip + 1) * 0.45: hip = (yb - 5) // 2 * 2       # rok: cuma kaki
    top = a.copy(); top[hip:] = 0
    leg = a.copy(); leg[:hip] = 0
    lx = np.nonzero(leg[..., 3].any(0))[0]
    mid = int((lx.min() + lx.max() + 1) / 2) // 2 * 2 if len(lx) else 48
    front = leg.copy(); front[:, :mid] = 0
    back = leg.copy(); back[:, mid:] = 0
    out = []
    def shift(img, dx, dy):
        r = np.zeros_like(img); h, w = img.shape[:2]
        xs0, xd0 = (0, dx) if dx >= 0 else (-dx, 0); ys0, yd0 = (0, dy) if dy >= 0 else (-dy, 0)
        ww, hh = w - abs(dx), h - abs(dy)
        r[yd0:yd0 + hh, xd0:xd0 + ww] = img[ys0:ys0 + hh, xs0:xs0 + ww]; return r
    def over(dst, src):
        m = src[..., 3] > 0; dst[m] = src[m]; return dst
    for i in range(n):
        p = i / n * 2 * math.pi; s = math.sin(p); c = math.cos(p)
        dx = int(round(s * 2)) * 2                       # ayunan kaki (piksel 2x)
        bob = -2 if abs(s) < 0.5 else 0                  # badan naik saat kaki berpapasan
        lf = -2 if (c > 0.3) else 0; lb = -2 if (c < -0.3) else 0   # kaki yang melangkah sedikit terangkat
        fr = np.zeros_like(a)
        over(fr, shift(back, -dx, lb + bob))
        over(fr, shift(front, dx, lf + bob))
        over(fr, shift(top, 0, bob))
        out.append(Image.fromarray(fr))
    return out
