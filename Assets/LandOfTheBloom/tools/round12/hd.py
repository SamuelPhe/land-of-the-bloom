# potret halus: sprite asli 1x -> xBR 4x (ffmpeg) -> 2x lagi -> diperkecil ke ~290 px
import subprocess, tempfile, os
import numpy as np
from PIL import Image, ImageFilter
def _ff(img, flt):
    d = tempfile.mkdtemp(); i = os.path.join(d, 'i.png'); o = os.path.join(d, 'o.png'); img.save(i)
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', i, '-vf', flt, o], check=True)
    r = Image.open(o).convert('RGB'); return r
def _bleed(rgba):
    # isi piksel transparan dengan warna tetangga agar tepi tidak ber-halo
    a = np.array(rgba).astype(float); al = a[..., 3] > 0; rgb = a[..., :3].copy(); m = al.copy()
    for _ in range(4):
        acc = np.zeros_like(rgb); cnt = np.zeros(m.shape)
        for dy, dx in ((1,0),(-1,0),(0,1),(0,-1),(1,1),(-1,-1),(1,-1),(-1,1)):
            sm = np.roll(np.roll(m, dy, 0), dx, 1); sr = np.roll(np.roll(rgb, dy, 0), dx, 1)
            acc += sr * sm[..., None]; cnt += sm
        new = (~m) & (cnt > 0); rgb[new] = acc[new] / cnt[new][:, None]; m = m | new
    return Image.fromarray(rgb.astype('uint8'))
def xbr(rgba, n=4):
    rgb = _ff(_bleed(rgba), f'xbr=n={n}')
    al = Image.fromarray(((np.array(rgba)[..., 3] > 0) * 255).astype('uint8')).convert('RGB')
    am = _ff(al, f'xbr=n={n}').convert('L')
    out = rgb.convert('RGBA'); out.putalpha(am.point(lambda v: 255 if v >= 128 else 0)); return out
def hd_portrait(f2x, H=290):
    # f2x: frame 96x96 dari lembar 2x (piksel 2x2) -> kembali ke 1x
    a = np.array(f2x)[..., 3] > 0; ys, xs = np.nonzero(a)
    crop = f2x.crop((xs.min() - 2, ys.min() - 2, xs.max() + 4, ys.max() + 2))
    one = crop.resize((crop.width // 2, crop.height // 2), Image.NEAREST)
    big = xbr(xbr(one, 4), 2)  # 8x
    k = H / big.height; out = big.resize((round(big.width * k), H), Image.LANCZOS)
    arr = np.array(out); arr[..., 3] = np.where(arr[..., 3] >= 140, 255, 0); return Image.fromarray(arr)
def crisp_portrait(f2x, H=290, n=3):
    a = np.array(f2x)[..., 3] > 0; ys, xs = np.nonzero(a)
    crop = f2x.crop((xs.min() - 2, ys.min() - 2, xs.max() + 4, ys.max() + 2))
    one = crop.resize((crop.width // 2, crop.height // 2), Image.NEAREST)
    big = xbr(one, n); k = max(1, H // big.height)
    return big.resize((big.width * k, big.height * k), Image.NEAREST)
