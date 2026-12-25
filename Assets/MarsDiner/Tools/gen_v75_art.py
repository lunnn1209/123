"""v0.75 第 1 章加長的暫代圖。
World/Objects：洗碗沙盆、訂位表、檢查器、大天線、行李箱、看日出的石頭、種花的記號、停機坪、大圓石、向日葵四個階段。
Art：岩心鑽探點、大岩石、洗碗、檢查器的燈和天線小遊戲的圖、日出三張大圖（640×360）。
重畫好以後同檔名、同尺寸蓋過去就會生效。"""
import os, math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter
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
WD, WL, WX = hx('#6a4630'), hx('#a8744a'), hx('#c8945f')
def table(d, x0, x1, y):
    d.rectangle((x0 + 2, y + 3, x0 + 4, y + 11), fill=WD); d.rectangle((x1 - 4, y + 3, x1 - 2, y + 11), fill=WD)
    d.rectangle((x0, y, x1, y + 3), fill=WL); d.line((x0, y, x1, y), fill=WX)

# ================================================================ 洗碗沙盆：木桶裝沙＋一疊盤子
im, d = new(38, 28)
d.rectangle((2, 13, 25, 24), fill=WL); d.rectangle((2, 13, 5, 24), fill=WX); d.rectangle((22, 13, 25, 24), fill=WD)
for x in (9, 14, 19): d.line((x, 13, x, 24), fill=WD)
d.line((2, 17, 25, 17), fill=ME); d.line((2, 22, 25, 22), fill=ME)
d.ellipse((2, 9, 25, 16), fill=hx('#c86a40')); d.ellipse((5, 10, 19, 14), fill=hx('#e08a58')); d.point([(9, 11), (14, 13), (20, 12)], fill=hx('#ffc08a'))
d.ellipse((8, 5, 17, 13), fill=hx('#f4f7ff')); d.ellipse((10, 7, 15, 11), fill=hx('#c8d4ec'))
for k in range(6): d.ellipse((26, 20 - k * 2, 36, 24 - k * 2), fill=hx('#dfe6f6') if k % 2 else hx('#f8faff')); d.line((27, 23 - k * 2, 35, 23 - k * 2), fill=hx('#a8b4d0'))
obj(outline(im), 'wash_tub')

# ================================================================ 訂位表：桌子、翻開的本子、鉛筆
im, d = new(38, 28)
table(d, 1, 36, 14)
d.polygon([(6, 12), (8, 5), (18, 6), (18, 13)], fill=hx('#fff6e0')); d.polygon([(18, 13), (18, 6), (29, 5), (31, 12)], fill=hx('#f0e2c4')); d.line((18, 6, 18, 13), fill=hx('#b89a70'))
for y in (8, 10): d.line((10, y, 16, y), fill=hx('#b8a890')); d.line((20, y, 27, y), fill=hx('#b8a890'))
d.rectangle((12, 7, 15, 9), fill=hx('#d8a080')); d.rectangle((22, 9, 26, 11), fill=hx('#d8a080'))
d.line((30, 13, 34, 9), fill=hx('#ffd24a')); d.point((34, 9), fill=hx('#ff8a78'))
obj(outline(im), 'book_table')

# ================================================================ 小鍋的檢查器
im, d = new(40, 40)                                              # 圓燈（白色，遊戲裡再上色）
d.ellipse((1, 1, 38, 38), fill=(200, 200, 200, 255)); d.ellipse((3, 2, 36, 35), fill=(226, 226, 226, 255)); d.ellipse((6, 4, 33, 30), fill=(244, 244, 244, 255)); d.ellipse((10, 6, 22, 15), fill=(255, 255, 255, 255))
d.arc((3, 3, 36, 36), 20, 160, fill=(168, 168, 168, 255), width=2); art(im, 'beep_lamp', 2)
im, d = new(48, 48)                                              # 燈座
d.ellipse((0, 0, 47, 47), fill=MD); d.ellipse((1, 1, 46, 45), fill=ME); d.ellipse((3, 3, 44, 44), fill=hx('#0c1120')); d.arc((1, 1, 46, 45), 200, 300, fill=ML, width=1)
for a in (45, 135, 225, 315): x, y = 23.5 + 21.6 * math.cos(math.radians(a)), 23.5 + 21.6 * math.sin(math.radians(a)); d.rectangle((x - 1, y - 1, x, y), fill=ML)
art(im, 'beep_ring', 2)
im, d = new(28, 36)
d.rectangle((3, 4, 24, 30), fill=ME); d.rectangle((3, 4, 6, 30), fill=ML); d.rectangle((22, 4, 24, 30), fill=MD); d.rectangle((5, 31, 8, 34), fill=MD); d.rectangle((19, 31, 22, 34), fill=MD)
d.rectangle((8, 7, 20, 14), fill=hx('#0e1c26')); d.line((9, 11, 11, 11, 12, 9, 14, 13, 15, 11, 19, 11), fill=hx('#7de8ff'))
for (x, y), c in zip(((13, 17), (17, 20), (13, 23), (9, 20)), ('#ff7a6a', '#ffd24a', '#7dff95', '#6ab8ff')): d.rectangle((x, y, x + 2, y + 2), fill=hx(c))
d.line((13, 3, 13, 1), fill=ML); d.point((13, 0), fill=hx('#ff7a6a'))
d.line((24, 26, 27, 29, 26, 34), fill=hx('#2a3044'))
obj(outline(im), 'diag_box')

# ================================================================ 大天線（還沒對準／對準了）
def antenna(on):
    im, d = new(46, 54)
    d.polygon([(17, 52), (29, 52), (25, 30), (21, 30)], fill=ME); d.line((18, 51, 27, 40), fill=MD); d.line((28, 51, 20, 40), fill=MD); d.line((21, 30, 18, 52), fill=ML)
    d.rectangle((12, 50, 34, 53), fill=MD); d.rectangle((20, 26, 26, 31), fill=ML)
    L = Image.new('RGBA', (92, 92)); e = ImageDraw.Draw(L)
    e.ellipse((14, 30, 78, 62), fill=hx('#8fa0c0')); e.ellipse((16, 28, 76, 54), fill=hx('#e4ecfa')); e.ellipse((26, 32, 66, 48), fill=hx('#c0cce4')); e.line((46, 40, 46, 14), fill=hx('#6f7a92'), width=3); e.ellipse((42, 9, 50, 17), fill=hx('#7dff95') if on else hx('#ff7a6a'))
    L = L.rotate(28 if on else -50, resample=Image.NEAREST, center=(46, 46)).resize((46, 46), Image.NEAREST)
    im.alpha_composite(L, (0, 0)) if L.size == (46, 46) else None
    im = outline(im); d = ImageDraw.Draw(im)
    if on:
        for r in (5, 8): d.arc((11 - r, 8 - r, 11 + r, 8 + r), 175, 275, fill=hx('#7dff95'))
    return im
obj(antenna(False), 'antenna_off'); obj(antenna(True), 'antenna_on')

# ================================================================ 行李箱（兩種）
for i, (a, b, c, s) in enumerate((('#d8743a', '#f29a5a', '#9a4a24', '#ffe08a'), ('#3f8f9a', '#6ac0c8', '#28606a', '#ffe08a'))):
    im, d = new(30, 24)
    d.rectangle((11, 1, 18, 3), fill=MD); d.rectangle((1, 4, 28, 22), fill=hx(a)); d.rectangle((1, 4, 28, 6), fill=hx(b)); d.rectangle((1, 4, 3, 22), fill=hx(b)); d.rectangle((26, 4, 28, 22), fill=hx(c)); d.line((1, 13, 28, 13), fill=hx(c))
    for x in (6, 21): d.rectangle((x, 4, x + 2, 22), fill=hx(c)); d.rectangle((x, 12, x + 2, 14), fill=hx(s))
    d.rectangle((11, 8, 18, 11), fill=hx('#fff6e0')); d.line((12, 9, 17, 9), fill=hx('#8a7a60'))
    if i: d.polygon([(12, 16), (14, 19), (16, 16)], fill=hx('#ff8a78'))
    else: d.ellipse((12, 16, 16, 20), fill=hx('#7de8ff'))
    obj(outline(im), 'luggage_%d' % i)

# ================================================================ 看日出的平石頭
im, d = new(44, 20)
d.polygon([(2, 16), (4, 9), (10, 6), (32, 5), (40, 9), (42, 16), (36, 18), (8, 18)], fill=hx('#7a3c2a')); d.polygon([(4, 9), (10, 6), (32, 5), (40, 9), (34, 11), (10, 11)], fill=hx('#b8643c')); d.line((8, 8, 30, 7), fill=hx('#d88a58')); d.line((12, 14, 20, 15), fill=hx('#542a20')); d.line((28, 13, 36, 14), fill=hx('#542a20'))
obj(outline(im), 'view_rock')

# ================================================================ 種花的記號、向日葵四個階段（玻璃碗）
im, d = new(26, 22)
d.ellipse((3, 11, 22, 20), fill=hx('#6e3626')); d.ellipse((5, 11, 20, 17), fill=hx('#a4583a')); d.ellipse((10, 12, 15, 15), fill=hx('#2a1a18')); d.line((12, 1, 12, 7), fill=hx('#ffd24a')); d.line((9, 5, 12, 8, 15, 5), fill=hx('#ffd24a'))
obj(im, 'flower_mark')
def glass(im, box, tilt=0):
    G = Image.new('RGBA', im.size); g = ImageDraw.Draw(G); x0, y0, x1, y1 = box
    g.chord((x0, y0, x1, y1 + (y1 - y0)), 180, 360, fill=hx('#bfe8ff', 58)); g.arc((x0, y0, x1, y1 + (y1 - y0)), 180, 360, fill=hx('#e8f8ff', 235)); g.line((x0, y1, x1, y1), fill=hx('#e8f8ff', 220))
    g.line((x0 + 4, y1 - 4, x0 + 6, y0 + 7), fill=hx('#ffffff', 200)); g.rectangle((x1 - 8, y1 - 7, x1 - 4, y1 - 5), fill=hx('#fff6e0'))
    if tilt: G = G.rotate(tilt, resample=Image.NEAREST, center=((x0 + x1) // 2, y1))
    return G
def sun(stage):
    im, d = new(34, 48)
    d.ellipse((7, 39, 26, 46), fill=hx('#6a4a34')); d.ellipse((9, 39, 24, 44), fill=hx('#7e5a40'))
    g1, g2 = hx('#4fa050'), hx('#8ad070')
    if stage == 0: d.line((16, 41, 16, 39), fill=g1)
    if stage == 1:
        d.line((16, 41, 16, 34), fill=g1); d.line((16, 35, 12, 32), fill=g2); d.line((16, 35, 20, 32), fill=g2); d.point([(11, 32), (21, 32)], fill=g1)
    if stage == 2:
        d.line((16, 41, 16, 25), fill=g1); d.line((17, 41, 17, 27), fill=g2)
        for y, s in ((36, -1), (32, 1)): d.polygon([(16, y), (16 + s * 6, y - 3), (16 + s * 7, y - 1), (16 + s * 3, y + 1)], fill=g2)
        d.ellipse((13, 21, 20, 27), fill=g1); d.line((15, 22, 15, 25), fill=hx('#ffd24a')); d.line((18, 22, 18, 25), fill=g2)
    if stage == 3:
        d.line((16, 41, 16, 14), fill=g1); d.line((17, 41, 17, 16), fill=g2)
        for y, s in ((36, -1), (31, 1), (26, -1)): d.polygon([(16, y), (16 + s * 7, y - 4), (16 + s * 9, y - 2), (16 + s * 4, y + 1)], fill=g2)
        for k in range(12):
            a = k * math.pi / 6; d.ellipse((16.5 + math.cos(a) * 7 - 2, 10 + math.sin(a) * 7 - 2, 16.5 + math.cos(a) * 7 + 2, 10 + math.sin(a) * 7 + 2), fill=hx('#ffd24a') if k % 2 else hx('#ffb52e'))
        d.ellipse((11, 5, 22, 15), fill=hx('#7a4a24')); d.ellipse((13, 7, 20, 13), fill=hx('#5a3418')); d.point([(15, 9), (18, 9), (16, 11), (18, 12)], fill=hx('#c8945f'))
    im = outline(im)
    if stage < 3: im.alpha_composite(glass(im, (4, 17, 29, 42)))
    else: im.alpha_composite(glass(im, (17, 32, 33, 44), -24))
    return im
for s in range(4): obj(sun(s), 'sunflower_%d' % s)

# ================================================================ 停機坪：白線圓圈、寫好字的
def pad(done):
    S = 220; im, d = new(S, S)
    if done: d.ellipse((6, 6, S - 7, S - 7), fill=hx('#5a3428', 120))
    col = hx('#f4ead8', 235)
    for k in range(48):
        if not done and k % 4 == 3: continue
        d.arc((6, 6, S - 7, S - 7), k * 7.5, k * 7.5 + 7.6, fill=col, width=5)
    if done:
        d.arc((18, 18, S - 19, S - 19), 0, 360, fill=hx('#ffb35a', 220), width=2)
        f = ImageFont.truetype(os.path.join(R, 'Fonts', 'Cubic11.ttf'), 72); t = '歡迎'
        b = d.textbbox((0, 0), t, font=f); d.text(((S - b[2] - b[0]) / 2, (S - b[3] - b[1]) / 2), t, font=f, fill=col)
        rnd = random.Random(5); px = im.load()
        for _ in range(900):                                     # 白漆有一點斑駁
            x, y = rnd.randrange(S), rnd.randrange(S)
            if px[x, y][3] > 200: px[x, y] = hx('#d8b8a0', 190)
    im.save(os.path.join(W, 'pad_done.png' if done else 'pad_ring.png'))
pad(False); pad(True)
im, d = new(28, 28)
d.ellipse((1, 1, 26, 26), fill=hx('#a4583a')); d.ellipse((2, 2, 21, 20), fill=hx('#c8764c')); d.ellipse((5, 4, 14, 11), fill=hx('#e09a68'))
for x, y, r in ((17, 14, 3), (9, 18, 2), (18, 6, 1), (13, 22, 1)): d.ellipse((x - r, y - r, x + r, y + r), fill=hx('#7e3e2a')); d.arc((x - r, y - r, x + r, y + r), 20, 160, fill=hx('#d88a58'))
obj(outline(im), 'pad_rock')

# ================================================================ 岩心鑽探點、大岩石
im, d = new(18, 22)
d.line((3, 21, 8, 8), fill=ME); d.line((14, 21, 9, 8), fill=ME); d.line((4, 21, 9, 8), fill=ML); d.rectangle((6, 4, 11, 9), fill=hx('#ffb04a')); d.line((6, 4, 11, 4), fill=hx('#ffe08a')); d.rectangle((8, 10, 9, 20), fill=ML); d.line((8, 12, 9, 13), fill=MD); d.line((8, 16, 9, 17), fill=MD); d.line((3, 6, 5, 6), fill=ML); d.line((12, 6, 14, 6), fill=ML)
art(outline(im), 'q_core')
im, d = new(18, 22)
d.rectangle((6, 4, 11, 20), fill=hx('#b0603a')); d.rectangle((6, 4, 7, 20), fill=hx('#d88a58')); d.line((6, 8, 11, 8), fill=hx('#7e3e2a')); d.ellipse((6, 10, 11, 15), fill=hx('#1c1018')); d.line((6, 17, 11, 17), fill=hx('#7e3e2a')); d.ellipse((6, 2, 11, 5), fill=hx('#e8a878')); d.ellipse((8, 3, 9, 4), fill=hx('#1c1018'))
art(outline(im), 'q_core_ok')
def rock(on):
    im, d = new(28, 24)
    d.polygon([(1, 22), (3, 11), (9, 4), (17, 1), (24, 7), (27, 16), (26, 22)], fill=hx('#6b5a62')); d.polygon([(3, 11), (9, 4), (17, 1), (18, 6), (10, 10), (5, 16)], fill=hx('#94808a')); d.line((18, 6, 21, 13, 19, 21), fill=hx('#463a42')); d.line((10, 10, 13, 16), fill=hx('#463a42')); d.line((22, 9, 25, 15), fill=hx('#83707a'))
    if on:
        for x in (10, 13, 16): d.rectangle((x, 11, x + 1, 19), fill=hx('#e0483c')); d.line((x, 11, x, 19), fill=hx('#ff8a78'))
        d.line((9, 14, 18, 14), fill=hx('#2a3044')); d.line((14, 10, 16, 7, 19, 8), fill=hx('#f4ead8')); d.rectangle((19, 7, 20, 8), fill=hx('#ffd24a'))
    else: d.line((11, 12, 16, 17), fill=hx('#ffd24a')); d.line((16, 12, 11, 17), fill=hx('#ffd24a'))
    return outline(im)
art(rock(False), 'q_bigrock'); art(rock(True), 'q_bigrock_on')

# ================================================================ 洗碗小遊戲：盤子、湯碗、髒汙、海綿
def plate(bowl):
    im, d = new(72, 72)
    d.ellipse((2, 2, 69, 69), fill=hx('#a8b4d0')); d.ellipse((2, 1, 69, 67), fill=hx('#eef3ff')); d.arc((4, 3, 67, 65), 0, 360, fill=hx('#5fa8d8') if not bowl else hx('#e0785a'), width=2)
    if bowl: d.ellipse((10, 9, 61, 60), fill=hx('#c4d0e8')); d.ellipse((12, 13, 59, 60), fill=hx('#dfe7f8')); d.ellipse((20, 24, 51, 54), fill=hx('#eef3ff'))
    else: d.ellipse((14, 13, 57, 56), fill=hx('#d4deF0'.lower())); d.ellipse((15, 15, 56, 56), fill=hx('#f8fbff'))
    d.arc((8, 7, 63, 62), 200, 250, fill=hx('#ffffff'), width=2)
    return outline(im)
art(plate(False), 'wash_plate', 2); art(plate(True), 'wash_bowl', 2)
rnd = random.Random(11); im, d = new(24, 20)
for _ in range(9): x, y, r = rnd.randint(6, 17), rnd.randint(6, 13), rnd.randint(3, 6); d.ellipse((x - r, y - r, x + r, y + r), fill=hx('#7a4c2a'))
for _ in range(7): x, y, r = rnd.randint(6, 17), rnd.randint(6, 13), rnd.randint(1, 3); d.ellipse((x - r, y - r, x + r, y + r), fill=hx(rnd.choice(('#94602f', '#5e3820', '#a8743a'))))
art(im, 'wash_grime', 2)
im, d = new(26, 20)
d.rounded_rectangle((1, 2, 24, 13), 3, fill=hx('#ffd86a')); d.rounded_rectangle((1, 11, 24, 18), 3, fill=hx('#5fae6a')); d.rectangle((2, 11, 23, 13), fill=hx('#7cc886'))
for x, y in ((5, 5), (10, 8), (15, 4), (19, 8), (8, 10), (21, 5)): d.ellipse((x, y, x + 1, y + 1), fill=hx('#d8a83a'))
art(outline(im), 'wash_sponge', 2)

# ================================================================ 天線小遊戲的三個訊號
im, d = new(20, 20)
d.rectangle((8, 7, 11, 12), fill=hx('#e4ecfa')); d.rectangle((1, 8, 6, 11), fill=hx('#4a90d0')); d.rectangle((13, 8, 18, 11), fill=hx('#4a90d0')); d.line((6, 9, 13, 9), fill=ML); d.line((3, 8, 3, 11), fill=hx('#8ad0ff')); d.line((16, 8, 16, 11), fill=hx('#8ad0ff')); d.line((9, 6, 9, 3), fill=ML); d.point((9, 2), fill=hx('#ff7a6a'))
art(outline(im), 'sky_station', 2)
im, d = new(20, 20)
d.ellipse((4, 4, 15, 15), fill=hx('#3f8fe0')); d.ellipse((5, 5, 10, 9), fill=hx('#8ad0ff')); d.polygon([(8, 9), (12, 7), (14, 10), (11, 13), (9, 12)], fill=hx('#6ac06a')); d.line((5, 12, 8, 13), fill=hx('#ffffff')); d.ellipse((16, 3, 18, 5), fill=hx('#d8dce8'))
art(im, 'sky_earth', 2)
im, d = new(20, 20)
for r, a in ((9, 60), (7, 110), (4, 255)): d.ellipse((10 - r, 10 - r, 9 + r, 9 + r), fill=hx('#ff8ab8', a))
d.ellipse((8, 8, 11, 11), fill=hx('#fff0f8'))
art(im, 'sky_unknown', 2)

# ================================================================ 日出三張大圖
def lerp(a, b, k): return tuple(int(a[i] + (b[i] - a[i]) * k) for i in range(3))
def grad(stops):
    im = Image.new('RGB', (640, 360)); d = ImageDraw.Draw(im)
    st = [(p, hx(c)[:3]) for p, c in stops]
    for y in range(360):
        k = y // 3 * 3 / 252
        for (a, ca), (b, cb) in zip(st, st[1:]):
            if a <= k <= b: d.line((0, y, 640, y), fill=lerp(ca, cb, (k - a) / (b - a))); break
        else: d.line((0, y, 640, y), fill=st[-1][1])
    return im
def ridge(d, y0, amp, seed, col, hi):
    r = random.Random(seed); pts = []; y = y0
    x = 0
    while x <= 640:
        w = r.choice((36, 52, 76, 100)); top = y0 - r.randint(0, amp)
        pts += [(x, top + 8), (x + 8, top), (x + w - 10, top), (x + w, top + 10)]; x += w
    d.polygon([(0, 360)] + pts + [(640, 360)], fill=hx(col)[:3])
    for a, b in zip(pts, pts[1:]): d.line((*a, *b), fill=hx(hi)[:3], width=2)
def ch(n): return Image.open(os.path.join(R, 'World', 'Chars', n + '.png')).convert('RGBA')
UP = 78
def dawn(k):
    im = grad([[(0, '#05060f'), (0.6, '#0e0f22'), (1, '#241828')], [(0, '#2a1a24'), (0.55, '#6e3a30'), (1, '#c87a50')], [(0, '#8a5444'), (0.45, '#c08a6c'), (0.8, '#a8c0d0'), (1, '#8ac4e8')]][k]).convert('RGBA')
    sky, im = im, Image.new('RGBA', (640, 360 + UP), (0, 0, 0, 255)); im.paste(sky, (0, 0))   # 先畫高一點，最後把上面切掉：對話框會蓋住下面 107
    d = ImageDraw.Draw(im)
    if k == 0:
        r = random.Random(3)
        for _ in range(170): x, y = r.randrange(640), r.randrange(220); s = r.choice((1, 1, 2)); d.rectangle((x, y, x + s, y + s), fill=lerp((150, 160, 190), (255, 255, 255), r.random()) + (255,))
    if k == 2:                                                   # 小小白白的太陽，旁邊一圈藍色的光
        G = Image.new('RGBA', (320, 180)); g = G.load()
        for y in range(180):
            for x in range(320):
                q = max(0, 1 - math.hypot(x - 210, y - 107) / 118)
                g[x, y] = hx('#4cb4f6', int(225 * q * q))
        im.alpha_composite(G.resize((640, 360), Image.NEAREST))
        d = ImageDraw.Draw(im); d.ellipse((408, 202, 432, 226), fill=hx('#ffffff')); d.ellipse((404, 198, 436, 230), outline=hx('#d8f2ff'))
    if k == 1:
        G = Image.new('RGBA', im.size); ImageDraw.Draw(G).ellipse((250, 190, 590, 330), fill=hx('#ffb070', 90)); im.alpha_composite(G.filter(ImageFilter.GaussianBlur(26))); d = ImageDraw.Draw(im)
    far, mid, near = [('#1a1420', '#120e18', '#0a0810'), ('#7a4030', '#4e2822', '#2c1614'), ('#9a6a5c', '#6e3e30', '#3e201a')][k]
    ridge(d, 250, 34, 5, far, ['#2a2030', '#a8603e', '#c8e0ec'][k]); ridge(d, 276, 20, 8, mid, ['#1e1622', '#7a4030', '#8a5444'][k])
    d.rectangle((0, 300, 640, 360 + UP), fill=hx(near))
    r = random.Random(9)
    for _ in range(130): x, y = r.randrange(640), r.randrange(306, 358 + UP); d.line((x, y, x + r.randint(4, 14), y), fill=hx(['#120e18', '#4a2620', '#5e3428'][k]))
    d.polygon([(196, 322), (206, 300), (370, 296), (392, 304), (400, 322)], fill=hx(['#1c1622', '#5a3026', '#7a4434'][k])); d.line((206, 300, 370, 296), fill=hx(['#2e2432', '#a8603e', '#b8d8e8'][k]), width=2)
    you, pot = ch('player_up_0'), ch('npc_kettle_0')             # 並排坐著的背影
    if k < 2:                                                    # 天還暗：只看得到輪廓
        for p in (you, pot):
            px = p.load()
            for y in range(p.height):
                for x in range(p.width):
                    if px[x, y][3] > 40: c = px[x, y]; m = 0.16 if k == 0 else 0.45; px[x, y] = (int(c[0] * m + (4 if k == 0 else 30)), int(c[1] * m + (4 if k == 0 else 12)), int(c[2] * m + (10 if k == 0 else 10)), c[3])
    pot = pot.crop((0, 0, pot.width, pot.height))
    im.alpha_composite(you.crop((0, 0, you.width, you.height - 12)), (236, 240)); im.alpha_composite(pot, (300, 226))
    im.crop((0, UP, 640, 360 + UP)).convert('RGB').save(os.path.join(A, 'end_dawn_%d.png' % k))
for k in range(3): dawn(k)
print('ok')
