# potret anime (Figma AI) -> buang latar (flood fill dari tepi), potong rapat, tinggi 480 px
import sys, json
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage
SRC = '/tmp/r12/anime/'; OUT = '/tmp/build/web/assets/'; MAN = '/tmp/build/web/assets.js'; H = 480
pre = 'window.MANIFEST='; M = json.loads(open(MAN).read()[len(pre):].rstrip().rstrip(';'))
def cut(fn):
    src = Image.open(SRC + fn)
    if src.mode == 'RGBA':   # sudah transparan dari generator
        rgba = src.copy(); al = rgba.getchannel('A').point(lambda v: 255 if v > 200 else (0 if v < 40 else v)); rgba.putalpha(al)
        bb = rgba.getbbox(); rgba = rgba.crop(bb); w = round(rgba.width * H / rgba.height); return rgba.resize((w, H), Image.LANCZOS)
    im = src.convert('RGB'); a = np.array(im).astype(int)
    border = np.concatenate([a[0], a[-1], a[:, 0], a[:, -1]]); bg = np.median(border, 0)
    d = np.sqrt(((a - bg) ** 2).sum(-1)); near = d < 42
    lab, n = ndimage.label(near); edge = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    bgm = np.isin(lab, list(edge))
    alpha = (~bgm).astype(np.uint8) * 255
    al = Image.fromarray(alpha).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.8))
    rgba = im.convert('RGBA'); rgba.putalpha(al)
    # buang sisa warna latar di tepi (despill)
    arr = np.array(rgba).astype(float); edgezone = (arr[..., 3] > 0) & (arr[..., 3] < 250)
    if bg[1] > 200 and bg[0] < 100:   # latar hijau
        g = arr[..., 1]; m = arr[..., 1] > np.maximum(arr[..., 0], arr[..., 2]); arr[..., 1] = np.where(m, np.maximum(arr[..., 0], arr[..., 2]), g)
    rgba = Image.fromarray(arr.clip(0, 255).astype('uint8'))
    bb = rgba.getbbox(); rgba = rgba.crop(bb)
    w = round(rgba.width * H / rgba.height); return rgba.resize((w, H), Image.LANCZOS)
for f in sorted(__import__('os').listdir(SRC)):
    role = f[:-4]; p = cut(f); fn = f'portrait_{role}.png'; p.save(OUT + fn, optimize=True)
    M['images']['portrait/' + role] = {'file': fn, 'w': p.width, 'h': p.height}
    print(role, p.size)
open(MAN, 'w').write(pre + json.dumps(M) + ';')
