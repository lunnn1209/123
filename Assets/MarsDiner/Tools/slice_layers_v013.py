"""切 v0.13 地層美術（Gemini 產生，洋紅色 #FF00FF 背景）→ Resources/Art。
用法：python3 slice_layers_v013.py
"""
import os, cv2, numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'art_source', 'layers_v013')
OUT = os.path.join(HERE, '..', 'Resources', 'Art')

def load(n):
    return cv2.cvtColor(cv2.imread(os.path.join(SRC, n + '.jpg')), cv2.COLOR_BGR2RGB)

def magenta(a):
    r, g, b = [a[..., i].astype(int) for i in range(3)]
    return (r > 150) & (b > 150) & (g < 110) & (abs(r - b) < 90)

def blobs(a, min_area):
    m = (~magenta(a)).astype(np.uint8)
    m = cv2.morphologyEx(m, cv2.MORPH_OPEN, np.ones((5, 5), np.uint8))
    n, lab, st, _ = cv2.connectedComponentsWithStats(m, 8)
    rs = [tuple(st[i][:4]) for i in range(1, n) if st[i][4] >= min_area]
    rs.sort(key=lambda r: (round(r[1] / 150), r[0]))
    return rs

def tiles(name, inset):
    a = load(name)
    rs = blobs(a, 20000)[:4]
    out = []
    for x, y, w, h in rs:
        dx, dy = int(w * inset), int(h * inset)
        out.append(Image.fromarray(a[y + dy:y + h - dy, x + dx:x + w - dx]))
    assert len(out) == 4, (name, len(out))
    return out

def save_tile(im, fn, size=32, mul=1.0):
    im = im.resize((size, size), Image.LANCZOS)
    if mul != 1.0:
        im = Image.eval(im, lambda v: int(v * mul))
    im.convert('RGBA').save(os.path.join(OUT, fn + '.png'))

def cutout(a, x, y, w, h):
    c = a[y:y + h, x:x + w].copy()
    m = magenta(c)
    alpha = np.where(m, 0, 255).astype(np.uint8)
    alpha = cv2.erode(alpha, np.ones((3, 3), np.uint8))
    # 去洋紅溢色
    r, g, b = c[..., 0].astype(int), c[..., 1].astype(int), c[..., 2].astype(int)
    spill = np.minimum(r, b) - g
    fix = spill > 40
    c[..., 0] = np.where(fix, np.clip(r - spill // 2, 0, 255), r)
    c[..., 2] = np.where(fix, np.clip(b - spill // 2, 0, 255), b)
    return Image.fromarray(np.dstack([c, alpha]))

def fit(im, w, h):
    bb = im.getbbox()
    im = im.crop(bb)
    s = min(w / im.width, h / im.height)
    im = im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS)
    al = im.split()[3].point(lambda v: 255 if v > 110 else 0)
    im.putalpha(al)
    return im

os.makedirs(OUT, exist_ok=True)
for L in range(5):
    for i, t in enumerate(tiles('1-%d' % (L + 1), 0.03)):
        save_tile(t, 'L%d_soil_%d' % (L, i))
        save_tile(t, 'L%d_rock_%d' % (L, i), mul=0.72)
    for i, t in enumerate(tiles('2-%d' % (L + 1), 0.2)):
        save_tile(t, 'L%d_wall_%d' % (L, i), 24)

# 守護巨獸：兩格
a = load('3')
for i, (x, y, w, h) in enumerate(sorted(blobs(a, 3000), key=lambda r: r[0])[:2]):
    fit(cutout(a, x, y, w, h), 192, 128).save(os.path.join(OUT, 'boss_%s.png' % 'ab'[i]))

# 氣氛元素（2x2：冰柱、孢子、熔岩池、晶簇）——每格內再找物件
a = load('4')
H, W = a.shape[:2]
names = ['deco_icicle', 'deco_spore', 'deco_lava', 'deco_crystal']
for k, nm in enumerate(names):
    x0, y0 = (k % 2) * W // 2, (k // 2) * H // 2
    cell = a[y0:y0 + H // 2, x0:x0 + W // 2]
    # 格子底色是偏暗洋紅，也當成背景
    m = ~(magenta(cell) | ((cell[..., 0] > 140) & (cell[..., 2] > 140) & (cell[..., 1] < 90)))
    ys, xs = np.where(m)
    im = cutout(cell, xs.min(), ys.min(), xs.max() - xs.min() + 1, ys.max() - ys.min() + 1)
    fit(im, 96, 96).save(os.path.join(OUT, nm + '.png'))

# 裝備圖示（2x2：氧氣罐、雷射、太空衣、背包）
a = load('5')
H, W = a.shape[:2]
for k, nm in enumerate(['upg_tank', 'upg_drill', 'upg_suit', 'upg_bag']):
    x0, y0 = (k % 2) * W // 2, (k // 2) * H // 2
    cell = a[y0:y0 + H // 2, x0:x0 + W // 2]
    ys, xs = np.where(~magenta(cell))
    im = cutout(cell, xs.min(), ys.min(), xs.max() - xs.min() + 1, ys.max() - ys.min() + 1)
    fit(im, 64, 64).save(os.path.join(OUT, nm + '.png'))
print('ok')
