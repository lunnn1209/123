"""v0.74 第 2 章加長的暫代圖。
World/Objects：岩壁裂縫（v0.73 腳印的終點）、路標旗、漏水的水塔、暖爐、保溫布、信封。
Art：冰樣、支撐架（未裝／裝好）、補給箱。
重畫好以後同檔名、同尺寸蓋過去就會生效。"""
import os, math, random
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__))
R = os.path.join(HERE, '..', 'Resources')
W, A = os.path.join(R, 'World', 'Objects'), os.path.join(R, 'Art')
def hx(s, a=255): s = s.lstrip('#'); return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)
def new(w, h, c=(0, 0, 0, 0)): im = Image.new('RGBA', (w, h), c); return im, ImageDraw.Draw(im)
OUT = hx('#14161f')
def outline(im, c=OUT):
    o = im.copy(); s = im.load(); d = o.load()
    for y in range(im.height):
        for x in range(im.width):
            if s[x, y][3] > 0: continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < im.width and 0 <= ny < im.height and s[nx, ny][3] > 128: d[x, y] = c; break
    return o
def big(im, k=2): return im.resize((im.width * k, im.height * k), Image.NEAREST)
def obj(im, n, k=2): big(im, k).save(os.path.join(W, n + '.png'))
def art(im, n, k=1): big(im, k).save(os.path.join(A, n + '.png'))
ME, ML, MD = hx('#6f7a92'), hx('#a4b0c8'), hx('#454e64')

# ================================================================ 岩壁裂縫（v0.73 發光的腳印）
rnd = random.Random(74)
im, d = new(76, 54)
top = [(3, 52), (4, 34), (9, 22), (15, 15), (24, 10), (31, 4), (42, 2), (51, 7), (59, 11), (66, 20), (71, 33), (73, 52)]
d.polygon(top, fill=hx('#8a4630'))
px = im.load()
for y in range(54):
    for x in range(76):
        if px[x, y][3] == 0: continue
        n = math.sin(x * 0.31 + y * 0.12) + math.sin(x * 0.11 - y * 0.27 + 2)
        c = '#a4583a' if n > 0.9 else '#6e3626' if n < -0.9 else '#8a4630'
        if y > 44: c = '#6e3626' if n > -0.5 else '#542a20'
        px[x, y] = hx(c)
for a, b in zip(top[1:-2], top[2:-1]): d.line((a[0] + 1, a[1] + 1, b[0], b[1] + 1), fill=hx('#c8764c'))
for _ in range(9):                                               # 岩層的橫紋
    x, y = rnd.randint(8, 58), rnd.randint(16, 46); w = rnd.randint(5, 12)
    d.line((x, y, x + w, y + rnd.choice((-1, 0, 1))), fill=hx('#542a20'))
crack = [(37, 12), (35, 19), (38, 25), (34, 32), (36, 39), (33, 47), (33, 53), (40, 53), (41, 46), (39, 39), (42, 32), (41, 25), (40, 18)]
d.polygon(crack, fill=hx('#1c1018'))
d.line((38, 22, 40, 27, 37, 33, 38, 40, 36, 47, 37, 53), fill=hx('#ff9a4a'))
d.line((37, 44, 37, 53), fill=hx('#ffd08a'))
for a, b in zip(crack[:6], crack[1:7]): d.line((a[0] - 1, a[1], b[0] - 1, b[1]), fill=hx('#b05a34'))
obj(outline(im), 'cliff_crack')

# ================================================================ 路標旗
im, d = new(24, 44)                                              # 還沒插：地上的記號＋小沙堆
d.ellipse((4, 34, 19, 41), fill=hx('#6e3626')); d.ellipse((6, 33, 17, 38), fill=hx('#a4583a')); d.ellipse((9, 34, 14, 37), fill=hx('#2a1a18'))
d.line((11, 24, 11, 30), fill=hx('#7de8ff')); d.line((9, 28, 11, 30, 13, 28), fill=hx('#7de8ff'))
obj(im, 'sign_mark')
im, d = new(24, 44)                                              # 插好：紅旗＋藍抹布
d.ellipse((5, 36, 18, 41), fill=hx('#6e3626')); d.rectangle((10, 4, 12, 38), fill=ML); d.line((12, 4, 12, 38), fill=ME); d.ellipse((9, 1, 13, 5), fill=hx('#ffd24a'))
d.polygon([(13, 5), (23, 8), (13, 15)], fill=hx('#e0483c')); d.line((13, 5, 22, 8), fill=hx('#ff8a78')); d.line((13, 14, 19, 11), fill=hx('#a02c28'))
d.rectangle((8, 20, 14, 23), fill=hx('#4a90d0')); d.line((8, 24, 7, 29), fill=hx('#4a90d0')); d.line((9, 24, 9, 28), fill=hx('#3a70a8'))
obj(outline(im), 'sign_flag')

# ================================================================ 漏水的水塔（兩格動畫＋修好）
def tank(leak):
    im, d = new(32, 44)
    for x in (6, 24): d.rectangle((x, 26, x + 2, 39), fill=MD)
    d.line((7, 38, 25, 28), fill=MD); d.line((7, 28, 25, 38), fill=MD)
    d.rectangle((4, 7, 27, 26), fill=hx('#4f7fa8')); d.rectangle((4, 7, 8, 26), fill=hx('#7fb0d4')); d.rectangle((23, 7, 27, 26), fill=hx('#35587a'))
    d.polygon([(3, 7), (15, 1), (16, 1), (28, 7)], fill=ML); d.line((3, 7, 28, 7), fill=ME)
    for y in (12, 21): d.line((4, y, 27, y), fill=hx('#2d4a66'))
    d.rectangle((14, 14, 18, 19), fill=hx('#e8f4ff')); d.polygon([(16, 14), (14, 17), (18, 17)], fill=hx('#5fc0ff'))
    d.rectangle((13, 26, 18, 30), fill=ME); d.rectangle((12, 29, 19, 31), fill=ML)
    im = outline(im); d = ImageDraw.Draw(im)
    if leak is None:
        d.line((11, 30, 20, 30), fill=hx('#7de8a0'))
        return im
    w, w2 = hx('#8fdcff'), hx('#d8f6ff')
    for k in range(5):
        x = 19 + k * 2; y = 29 + k * k // 2 + (leak + k) % 2
        if x < 32 and y < 43: d.rectangle((x, y, min(31, x + 1), y + 1), fill=w if k % 2 else w2)
    d.line((12, 31, 11 - leak, 37), fill=w); d.point((10, 39 + leak), fill=w2)
    d.ellipse((6, 39, 31, 43), fill=hx('#5fb4e0')); d.line((10 + leak * 2, 41, 17 + leak * 2, 41), fill=w2); d.line((21 - leak, 40, 27 - leak, 40), fill=w2)
    return im
obj(tank(0), 'water_leak_0'); obj(tank(1), 'water_leak_1'); obj(tank(None), 'water_ok')

# ================================================================ 暖爐
def heater(on):
    im, d = new(26, 36)
    d.rectangle((11, 1, 14, 10), fill=MD); d.rectangle((9, 0, 16, 2), fill=ME)
    d.rectangle((3, 10, 22, 31), fill=hx('#5a4a50')); d.rectangle((3, 10, 6, 31), fill=hx('#7c6a70')); d.rectangle((2, 9, 23, 11), fill=hx('#8a7a80'))
    d.rectangle((5, 32, 7, 35), fill=MD); d.rectangle((18, 32, 20, 35), fill=MD)
    d.rectangle((7, 15, 18, 26), fill=hx('#1c1418'))
    if on:
        d.rectangle((8, 20, 17, 25), fill=hx('#ff7a2a')); d.polygon([(9, 21), (11, 16), (13, 21)], fill=hx('#ffb04a')); d.polygon([(12, 21), (15, 17), (17, 21)], fill=hx('#ffd24a')); d.rectangle((9, 24, 16, 25), fill=hx('#fff0b0'))
    else:
        for y in (18, 21, 24): d.line((8, y, 17, y), fill=hx('#3a3036'))
    for x in (9, 12, 15): d.line((x, 15, x, 26), fill=hx('#3c3238'))
    d.rectangle((9, 28, 16, 29), fill=hx('#ffb04a') if on else hx('#39434f'))
    im = outline(im); d = ImageDraw.Draw(im)
    if not on:                                                   # 結霜、冰柱
        for x in range(2, 24): d.point((x, 9 + (x * 7 % 3 == 0)), fill=hx('#d8f0ff'))
        for x, l in ((4, 4), (9, 3), (16, 5), (21, 3)): d.line((x, 12, x, 12 + l), fill=hx('#b8e4ff'))
    return im
obj(heater(False), 'heater_off'); obj(heater(True), 'heater_on')

# ================================================================ 保溫布、信封
im, d = new(30, 20)                                              # 結霜趴下來的菜苗
d.ellipse((2, 12, 27, 19), fill=hx('#6a4a34')); d.ellipse((4, 12, 25, 17), fill=hx('#7e5a40'))
for x, s in ((8, -1), (14, 1), (20, -1)):
    d.line((x, 14, x + s, 10, x + s * 4, 9, x + s * 6, 12), fill=hx('#6f9a70')); d.point((x + s * 5, 10), fill=hx('#dff4ff')); d.point((x + s * 2, 9), fill=hx('#dff4ff'))
for x, y in ((5, 13), (11, 16), (17, 13), (23, 15)): d.point((x, y), fill=hx('#e8f8ff'))
obj(outline(im), 'frost_sprout')
im, d = new(30, 20)
d.polygon([(2, 17), (5, 8), (11, 5), (19, 5), (25, 8), (28, 17)], fill=hx('#c8574a'))
for x in range(4, 28):
    for y in range(5, 18):
        if im.getpixel((x, y))[3] and ((x // 4 + y // 4) % 2 == 0): im.putpixel((x, y), hx('#e8b86a'))
d = ImageDraw.Draw(im); d.line((5, 8, 11, 5, 19, 5, 25, 8), fill=hx('#f8dca0'))
for x in range(3, 28, 3): d.line((x, 17, x, 18), fill=hx('#f0e0c0'))
obj(outline(im), 'warm_cloth')
im, d = new(15, 11)
d.rectangle((1, 1, 13, 9), fill=hx('#f6ead0')); d.line((1, 1, 7, 6, 13, 1), fill=hx('#b89a70')); d.rectangle((6, 5, 8, 7), fill=hx('#d8483c'))
obj(outline(im), 'envelope')

# ================================================================ 地底：冰樣、支撐架、補給箱（Art，16～20 px 一格）
im, d = new(16, 18)
d.polygon([(4, 16), (2, 9), (5, 3), (8, 9), (8, 16)], fill=hx('#8fdcff')); d.polygon([(8, 16), (8, 6), (11, 1), (14, 8), (12, 16)], fill=hx('#c8f0ff'))
d.line((5, 4, 5, 13), fill=hx('#e8faff')); d.line((11, 3, 11, 13), fill=hx('#ffffff')); d.line((2, 9, 4, 16), fill=hx('#5aa8d8'))
art(outline(im), 'q_icesample')
def brace(ok):
    im, d = new(18, 22)
    c, l = (hx('#d89a3c'), hx('#ffd27a')) if ok else (hx('#8a6a3a'), hx('#b08a50'))
    d.rectangle((1, 1, 16, 3), fill=c); d.line((1, 1, 16, 1), fill=l)
    for x in (3, 13): d.rectangle((x, 4, x + 1, 20), fill=c); d.line((x, 4, x, 20), fill=l)
    if ok:
        d.line((4, 12, 8, 4), fill=l); d.line((13, 12, 9, 4), fill=l); d.rectangle((7, 1, 10, 3), fill=hx('#7dff95'))
    else:
        d.line((4, 20, 13, 8), fill=hx('#6a5030')); d.rectangle((7, 1, 10, 3), fill=hx('#ff7a4a'))
        for x, y in ((6, 19), (9, 20), (11, 18), (7, 16)): d.rectangle((x, y, x + 1, y + 1), fill=hx('#7a5a4a'))
    d.rectangle((1, 20, 6, 21), fill=MD); d.rectangle((11, 20, 16, 21), fill=MD)
    return outline(im)
art(brace(False), 'q_brace'); art(brace(True), 'q_brace_ok')
im, d = new(18, 15)
d.rectangle((1, 3, 16, 13), fill=hx('#d8c070')); d.rectangle((1, 3, 16, 5), fill=hx('#f4e2a0')); d.rectangle((1, 12, 16, 13), fill=hx('#9a8040'))
for x in (4, 12): d.rectangle((x, 3, x + 1, 13), fill=hx('#5a6278'))
d.rectangle((7, 6, 10, 9), fill=hx('#e0483c')); d.line((8, 6, 8, 9), fill=hx('#ffffff')); d.line((7, 7, 10, 7), fill=hx('#ffffff')); d.rectangle((6, 1, 11, 2), fill=hx('#5a6278'))
art(outline(im), 'q_supply')

# ================================================================ 寒夜熱湯：畫面四周的冰霜（480×270，整張拉滿螢幕）
import numpy as np
def frost(w=480, h=270):
    r = np.random.RandomState(74)
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    dx, dy = np.minimum(x, w - 1 - x) / (w * 0.20), np.minimum(y, h - 1 - y) / (h * 0.24)
    edge = np.minimum(dx, dy)                                    # 0＝邊緣，1＝霜的盡頭
    corner = np.clip(1.25 - np.hypot(np.minimum(dx, 1.4), np.minimum(dy, 1.4)), 0, 1)
    n = np.zeros((h, w), np.float32)
    for s, a in ((40, .5), (20, .3), (9, .2)):
        g = r.rand(h // s + 2, w // s + 2).astype(np.float32)
        n += a * np.asarray(Image.fromarray((g * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), np.float32) / 255
    a = np.clip(1 - edge * (0.75 + n * 0.9), 0, 1) ** 1.6 + corner * 0.35
    a = np.floor(np.clip(a, 0, 1) * 10) / 10                      # 分成幾階，才像像素畫
    im = np.zeros((h, w, 4), np.uint8); im[..., 0], im[..., 1], im[..., 2] = 222, 241, 255; im[..., 3] = (a * 235).astype(np.uint8)
    im = Image.fromarray(im); ice = Image.new('RGBA', (w, h), (255, 255, 255, 0)); d = ImageDraw.Draw(ice)
    rr = random.Random(5)
    def branch(px, py, ang, ln, dep):                            # 冰晶的枝
        ex, ey = px + math.cos(ang) * ln, py + math.sin(ang) * ln
        d.line((px, py, ex, ey), fill=(255, 255, 255, 235 - dep * 55))
        if dep < 2:
            for k in (0.4, 0.7):
                for s in (-1, 1): branch(px + (ex - px) * k, py + (ey - py) * k, ang + s * 0.95, ln * 0.36, dep + 1)
    for cx, cy, base in ((0, 0, 0.7), (w, 0, 2.44), (0, h, -0.7), (w, h, -2.44)):
        for _ in range(7): branch(cx, cy, base + rr.uniform(-0.75, 0.75), rr.uniform(28, 74), 0)
    for _ in range(26):
        t = rr.random(); side = rr.choice('LRB')
        if side == 'L': branch(0, h * t, rr.uniform(-0.5, 0.5), rr.uniform(10, 26), 1)
        elif side == 'R': branch(w, h * t, math.pi + rr.uniform(-0.5, 0.5), rr.uniform(10, 26), 1)
        else: branch(w * t, h, -math.pi / 2 + rr.uniform(-0.5, 0.5), rr.uniform(8, 20), 1)
    im.alpha_composite(ice)
    return im
frost().save(os.path.join(A, 'frost_frame.png'))
