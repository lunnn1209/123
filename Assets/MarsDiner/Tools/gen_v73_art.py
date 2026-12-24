"""v0.73 第 3～5 章新任務的暫代圖。
World/Objects：水管箱、接線箱、顯微鏡桌、地圖桌、試菜桌、地震儀、發光腳印、湯鍋、拍照點、結晶盆栽、視線範圍。
World/Maps：長老的三層地圖（480×300，拼圖用，會被切成 3×2、4×2、4×3 塊）。
Art：孢子寶寶、火山岩、共鳴器、小小客人、戴假鬍子的葛雷。
重畫好以後同檔名、同尺寸蓋過去就會生效。"""
import os, math, random
from PIL import Image, ImageDraw, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__))
R = os.path.join(HERE, '..', 'Resources')
W, C, M, A = (os.path.join(R, *x) for x in (('World', 'Objects'), ('World', 'Chars'), ('World', 'Maps'), ('Art',)))
os.makedirs(M, exist_ok=True)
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
def art(im, n): im.save(os.path.join(A, n + '.png'))
ME, ML, MD = hx('#6f7a92'), hx('#a4b0c8'), hx('#454e64')

# ================================================================ 地表物件
im, d = new(28, 24)                                              # 水管箱
d.rectangle((3, 6, 24, 21), fill=ME); d.line((3, 6, 24, 6), fill=ML); d.rectangle((3, 20, 24, 21), fill=MD); d.rectangle((6, 9, 21, 18), fill=hx('#2a3550'))
d.rectangle((6, 12, 13, 14), fill=hx('#5fa8d8')); d.rectangle((11, 12, 13, 18), fill=hx('#5fa8d8')); d.rectangle((16, 9, 18, 15), fill=hx('#5fa8d8')); d.line((6, 12, 13, 12), fill=hx('#a8dcff')); d.line((16, 9, 16, 15), fill=hx('#a8dcff'))
d.rectangle((0, 11, 3, 15), fill=hx('#4a7aa0')); d.rectangle((24, 11, 27, 15), fill=hx('#4a7aa0')); d.ellipse((12, 1, 17, 6), fill=hx('#d8503c')); d.point((14, 3), fill=hx('#ffb0a0'))
obj(outline(im), 'pipe_box')
im, d = new(24, 32)                                              # 接線箱
d.rectangle((3, 4, 20, 25), fill=hx('#8a93a8')); d.line((3, 4, 20, 4), fill=hx('#c4cde0')); d.rectangle((3, 24, 20, 25), fill=MD); d.rectangle((6, 7, 17, 21), fill=hx('#232c44'))
for i, c in enumerate(('#f2c84a', '#e8703c', '#5fd0ff')): d.line((7, 10 + i * 4, 11, 10 + i * 4, 13, 12 + i * 3, 16, 12 + i * 3), fill=hx(c))
d.rectangle((6, 26, 8, 30), fill=ME); d.rectangle((15, 26, 17, 30), fill=ME); d.polygon([(11, 0), (9, 3), (11, 3), (10, 5), (14, 2), (12, 2)], fill=hx('#ffd24a'))
obj(outline(im), 'cable_box')
def table(w, h, top, leg='#5a4632'):
    im, d = new(w, h); d.rectangle((1, h - 14, w - 2, h - 10), fill=hx(top)); d.line((1, h - 14, w - 2, h - 14), fill=tuple(min(255, int(v * 1.25)) for v in hx(top)[:3]) + (255,)); d.rectangle((3, h - 9, 5, h - 2), fill=hx(leg)); d.rectangle((w - 6, h - 9, w - 4, h - 2), fill=hx(leg)); return im, d
im, d = table(34, 34, '#9aa6be', '#5b6680')                       # 顯微鏡桌
d.rectangle((8, 17, 18, 19), fill=hx('#2c3550')); d.rectangle((15, 7, 17, 17), fill=hx('#e4e9f4')); d.polygon([(8, 4), (12, 2), (17, 11), (14, 13)], fill=hx('#4a5878')); d.rectangle((7, 1, 11, 4), fill=hx('#2c3550')); d.rectangle((9, 14, 15, 15), fill=hx('#7dffa0'))
for x, c in ((22, '#6dff92'), (26, '#8fe8ff')): d.rectangle((x, 13, x + 2, 19), fill=hx('#cfe0f0')); d.rectangle((x, 15, x + 2, 19), fill=hx(c))
obj(outline(im), 'scope_table')
im, d = table(38, 28, '#a87a4c')                                 # 地圖桌
for i, (x, y, c) in enumerate(((5, 7, '#9fd0e8'), (14, 5, '#e8a070'), (23, 8, '#c8a0e0'))): d.polygon([(x, y), (x + 9, y - 1), (x + 10, y + 7), (x + 1, y + 7)], fill=hx(c)); d.line((x + 2, y + 2, x + 7, y + 5), fill=hx('#4a3a2c'))
obj(outline(im), 'map_table')
im, d = table(36, 28, '#c8a070')                                 # 試菜桌
d.rectangle((2, 13, 33, 15), fill=hx('#f0ece0'))
for x, c in ((5, '#e8503c'), (14, '#f2d060'), (23, '#9fe0ff')): d.ellipse((x, 7, x + 8, 13), fill=hx('#e8ecf4')); d.ellipse((x + 1, 7, x + 7, 11), fill=hx(c)); d.point((x + 3, 8), fill=hx('#ffffff'))
obj(outline(im), 'taste_table')
im, d = new(24, 16)                                              # 要裝地震儀的地方
d.ellipse((1, 4, 22, 14), outline=hx('#ffd24a')); d.ellipse((6, 7, 17, 12), outline=hx('#ffd24a', 190)); d.line((11, 0, 11, 6), fill=hx('#ffd24a')); d.line((9, 4, 11, 6, 13, 4), fill=hx('#ffd24a'))
obj(im, 'quake_mark')
im, d = new(24, 28)                                              # 地震儀
d.line((11, 14, 3, 26), fill=ME, width=2); d.line((12, 14, 20, 26), fill=ME, width=2); d.line((11, 14, 11, 25), fill=MD, width=2); d.rectangle((5, 3, 18, 14), fill=hx('#e8ecf4')); d.rectangle((5, 13, 18, 14), fill=hx('#a4b0c8')); d.rectangle((7, 5, 16, 11), fill=hx('#1c2a24'))
d.line((7, 8, 9, 8, 10, 6, 11, 10, 12, 7, 13, 8, 16, 8), fill=hx('#7dffa0')); d.line((11, 0, 11, 3), fill=ML); d.point((11, 0), fill=hx('#ff6a5a'))
obj(outline(im), 'quake_on')
def foot(d, x, y, c, c2): d.ellipse((x, y, x + 5, y + 8), fill=hx(c)); d.ellipse((x + 1, y + 2, x + 4, y + 7), fill=hx(c2)); [d.point((x + k, y - 2), fill=hx(c)) for k in (0, 2, 4)]
im, d = new(38, 32); foot(d, 10, 15, '#5fd8c0', '#c8fff0'); foot(d, 21, 10, '#5fd8c0', '#c8fff0')
g = big(im, 2); glow = g.filter(ImageFilter.GaussianBlur(5)); glow.putalpha(glow.getchannel('A').point(lambda v: min(255, int(v * 1.5)))); Image.alpha_composite(glow, g).save(os.path.join(W, 'print_glow.png'))
im, d = new(34, 18)                                              # 三顆馬鈴薯和一顆石頭
for x in (1, 9, 17): d.ellipse((x, 7, x + 7, 15), fill=hx('#d8a860')); d.ellipse((x + 1, 8, x + 4, 11), fill=hx('#f0cc8c')); d.point([(x + 5, 12), (x + 3, 13)], fill=hx('#9a7238'))
d.polygon([(29, 6), (32, 10), (30, 15), (26, 15), (25, 10)], fill=hx('#5fd8c0')); d.polygon([(29, 6), (29, 15), (26, 15), (25, 10)], fill=hx('#c8fff0'))
obj(outline(im), 'print_end')
im, d = new(32, 34)                                              # 湯鍋＋爐子
d.rectangle((3, 25, 28, 31), fill=hx('#3c4358')); d.line((3, 25, 28, 25), fill=hx('#6a7490'))
for x in (7, 12, 17, 22): d.polygon([(x, 27), (x + 2, 22), (x + 4, 27)], fill=hx('#ff9a3c')); d.line((x + 2, 25, x + 2, 27), fill=hx('#ffe08a'))
d.rounded_rectangle((4, 9, 27, 24), 3, fill=hx('#8a96b4')); d.rectangle((5, 10, 8, 22), fill=hx('#b8c4dc')); d.ellipse((4, 6, 27, 13), fill=hx('#c8d2e6')); d.ellipse((6, 7, 25, 12), fill=hx('#e8b45c')); d.ellipse((9, 8, 14, 10), fill=hx('#f6d890')); d.rectangle((1, 13, 3, 16), fill=MD); d.rectangle((28, 13, 30, 16), fill=MD)
for x, y in ((10, 1), (16, 0), (21, 2)): d.line((x, y + 4, x + 1, y + 2, x, y), fill=hx('#ffffff', 150))
obj(outline(im), 'stock_pot')
im, d = new(28, 24)                                              # 拍照點
d.line((7, 23, 13, 12), fill=ME, width=2); d.line((20, 23, 14, 12), fill=ME, width=2); d.line((13, 12, 13, 22), fill=MD, width=2); d.rounded_rectangle((5, 3, 22, 13), 2, fill=hx('#2c3550')); d.ellipse((9, 4, 17, 12), fill=hx('#8fd8ff')); d.ellipse((11, 6, 15, 10), fill=hx('#2a5a8a')); d.rectangle((17, 1, 20, 3), fill=hx('#ffd24a')); d.line((6, 4, 8, 4), fill=hx('#6a7a9a'))
obj(outline(im), 'photo_mark')
im, d = new(20, 28)                                              # 結晶盆栽
d.polygon([(4, 18), (15, 18), (13, 26), (6, 26)], fill=hx('#b8683c')); d.line((4, 18, 15, 18), fill=hx('#e89464'))
for p, c, c2 in ((((9, 1), (13, 8), (11, 18), (7, 18), (6, 8)), '#b070e0', '#e0b8ff'), (((4, 8), (7, 12), (6, 18), (3, 18), (2, 12)), '#9a5cd0', '#d0a0f8'), (((15, 7), (18, 11), (16, 18), (13, 18), (12, 12)), '#9a5cd0', '#d0a0f8')):
    d.polygon(p, fill=hx(c)); d.polygon([p[0], p[4], p[3], ((p[2][0] + p[3][0]) // 2, 18)], fill=hx(c2))
obj(outline(im), 'crystal_pot')
S = 264; wd = 306; im = Image.new('RGBA', (wd, S)); px = im.load()  # 視線：尖端在底邊中間，往上張開 30 度
for y in range(S):
    for x in range(wd):
        dx, dy = x - wd / 2, S - y; r = math.hypot(dx, dy)
        if r > S or abs(math.degrees(math.atan2(dx, dy))) > 30: continue
        px[x, y] = (255, 255, 255, int(235 * (1 - r / S * .72)))
im.save(os.path.join(W, 'vision_cone.png'))

# ================================================================ 探勘、餐館
im, d = new(16, 16)                                              # 孢子寶寶
d.ellipse((2, 2, 13, 13), fill=hx('#7ee89a')); d.ellipse((3, 3, 9, 8), fill=hx('#d0ffd8')); d.point([(6, 8), (10, 8)], fill=hx('#1c3a2a')); d.line((7, 10, 9, 10), fill=hx('#1c3a2a')); d.point([(5, 10), (11, 10)], fill=hx('#ff9ab0'))
for p in ((1, 4), (0, 9), (14, 5), (15, 10), (5, 0), (10, 0), (7, 15), (12, 14)): d.point(p, fill=hx('#b8ffc8'))
art(outline(im), 'q_spore')
im, d = new(20, 17)                                              # 火山岩
d.polygon([(1, 15), (2, 7), (6, 2), (13, 1), (18, 6), (18, 15)], fill=hx('#4a3a40')); d.polygon([(2, 7), (6, 2), (13, 1), (11, 5), (5, 8)], fill=hx('#6e565c')); d.line((4, 12, 8, 9, 11, 12, 15, 8), fill=hx('#ff8a3c')); d.line((8, 9, 9, 5), fill=hx('#ffc060')); d.point([(13, 13), (6, 14)], fill=hx('#ff8a3c'))
art(outline(im), 'q_lavarock')
for ok in (0, 1):                                                # 共鳴器：要裝的地方／裝好了
    im, d = new(16, 18)
    if ok:
        d.rectangle((3, 14, 12, 16), fill=MD); d.rectangle((7, 9, 8, 14), fill=ME); d.line((4, 1, 4, 7, 7, 9), fill=ML); d.line((11, 1, 11, 7, 8, 9), fill=ML); d.line((5, 2, 5, 6), fill=hx('#ffffff')); d.ellipse((6, 3, 9, 6), fill=hx('#d8a0ff'))
    else:
        d.ellipse((1, 10, 14, 16), outline=hx('#d8a0ff')); d.ellipse((4, 11, 11, 15), fill=hx('#7a48a8')); d.polygon([(7, 1), (10, 6), (8, 12), (5, 6)], fill=hx('#b878e8')); d.line((7, 2, 6, 6, 7, 10), fill=hx('#f0d8ff'))
    art(outline(im), 'q_reso_ok' if ok else 'q_reso')
im, d = new(18, 24)                                              # 小小客人
S1, H1 = hx('#f6cfa6'), hx('#7a4a2c')
d.ellipse((3, 1, 14, 11), fill=H1); d.rectangle((4, 5, 13, 11), fill=S1); d.rectangle((4, 4, 13, 5), fill=H1); d.point([(6, 8), (11, 8)], fill=OUT); d.line((8, 10, 9, 10), fill=hx('#c8705a')); d.point([(5, 9), (12, 9)], fill=hx('#ff9a90'))
d.rectangle((4, 12, 13, 18), fill=hx('#f2b43c')); d.rectangle((6, 12, 11, 15), fill=hx('#fff4e0')); d.rectangle((2, 12, 3, 16), fill=hx('#f2b43c')); d.rectangle((14, 12, 15, 16), fill=hx('#f2b43c')); d.rectangle((5, 19, 7, 22), fill=hx('#4a5a88')); d.rectangle((10, 19, 12, 22), fill=hx('#4a5a88'))
art(outline(im), 'cust_kid')
im, d = new(20, 30)                                              # 戴假鬍子（還戴反了）的葛雷：灰髮、帽子、風衣
S2, G2, K2 = hx('#f0c8a0'), hx('#c4c8d2'), hx('#8a6a48')
d.rectangle((5, 5, 14, 12), fill=S2); d.rectangle((5, 5, 6, 9), fill=G2); d.rectangle((13, 5, 14, 9), fill=G2); d.rectangle((6, 1, 13, 4), fill=hx('#4a3a34')); d.rectangle((3, 4, 16, 5), fill=hx('#362a26')); d.line((6, 3, 13, 3), fill=hx('#b8483c'))
d.point([(8, 8), (11, 8)], fill=OUT); d.line((7, 11, 12, 11), fill=hx('#2a1c14')); d.point([(6, 10), (13, 10), (5, 9), (14, 9)], fill=hx('#2a1c14'))
d.rectangle((4, 13, 15, 24), fill=K2); d.line((9, 13, 9, 24), fill=hx('#6a4e34')); d.line((4, 13, 15, 13), fill=hx('#b08c64')); d.rectangle((2, 13, 3, 19), fill=K2); d.rectangle((16, 13, 17, 19), fill=K2); d.line((2, 20, 3, 20), fill=S2); d.line((16, 20, 17, 20), fill=S2); d.rectangle((4, 18, 15, 19), fill=hx('#5a4230')); d.rectangle((6, 25, 8, 28), fill=hx('#2c3040')); d.rectangle((11, 25, 13, 28), fill=hx('#2c3040'))
art(outline(im), 'cust_mustache')

# ================================================================ 三層地圖（160×100 畫好再放大 3 倍）
def person(d, x, y, c, h=5): d.point((x, y), fill=c); d.line((x, y + 1, x, y + h - 2), fill=c); d.point([(x - 1, y + h - 1), (x + 1, y + h - 1)], fill=c)
def paper(base, dark, rng):
    im, d = new(160, 100, hx(base))
    for _ in range(1500): x, y = rng.randrange(160), rng.randrange(100); im.putpixel((x, y), hx(dark, 255) if rng.random() < .35 else tuple(max(0, v - rng.randrange(14)) for v in hx(base)[:3]) + (255,))
    return im, ImageDraw.Draw(im)
def route(d, pts, c):
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(1, int(math.hypot(x1 - x0, y1 - y0) / 4))
        for i in range(n): x, y = x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n; d.rectangle((x, y, x + 1, y + 1), fill=c)
def frame(d, c): d.rectangle((0, 0, 159, 99), outline=c); d.rectangle((2, 2, 157, 97), outline=c)
rng = random.Random(3)
im, d = paper('#cfe4ea', '#b4d0da', rng); INK, IN2 = hx('#2c5a74'), hx('#6fa8c0')          # 冰
for x in range(0, 160, 9): d.polygon([(x, 0), (x + 8, 0), (x + 4, 8 + rng.randrange(14))], fill=hx('#9cc8d8'), outline=IN2)
for x in range(4, 160, 13): d.polygon([(x, 99), (x + 9, 99), (x + 4, 88 - rng.randrange(10))], fill=hx('#9cc8d8'), outline=IN2)
d.ellipse((104, 58, 150, 80), fill=hx('#7fb8d0'), outline=INK); [d.arc((110 + i * 11, 62 + i % 2 * 5, 122 + i * 11, 70 + i % 2 * 5), 200, 340, fill=hx('#dff4fa')) for i in range(3)]; d.polygon([(120, 72), (126, 70), (130, 73), (126, 75)], fill=INK); d.point((122, 72), fill=hx('#ffffff'))
d.ellipse((14, 16, 28, 26), outline=INK); d.arc((12, 14, 30, 30), 0, 180, fill=INK); d.line((21, 8, 21, 14), fill=INK); d.line((17, 10, 17, 14), fill=INK); d.line((25, 10, 25, 14), fill=INK)  # 起點：一個冒煙的碗
route(d, [(21, 32), (30, 46), (56, 50), (80, 40), (96, 48), (92, 66), (70, 78), (64, 96)], INK)
for i in range(9): person(d, 34 + i * 6, 56 + (i % 2), INK); d.point((37 + i * 6, 58), fill=INK)                 # 手牽手的人
for x, y in ((70, 20), (120, 28), (140, 40)): d.line((x - 4, y, x + 4, y), fill=INK); d.line((x, y - 4, x, y + 4), fill=INK); d.line((x - 3, y - 3, x + 3, y + 3), fill=INK); d.line((x - 3, y + 3, x + 3, y - 3), fill=INK)
frame(d, INK); big(im, 3).save(os.path.join(M, 'map_0.png'))
im, d = paper('#ecd0a8', '#dcb888', rng); INK, IN2 = hx('#8a3018'), hx('#d86a30')          # 火
for y0, a in ((70, 5), (84, 7)): pts = [(x, y0 + a * math.sin(x / 11 + y0)) for x in range(0, 164, 4)]; d.polygon(pts + [(160, y0 + 12), (0, y0 + 12)], fill=hx('#e87a34')); d.line(pts, fill=INK)
for x, h in ((14, 26), (30, 18), (128, 30), (146, 20)): d.polygon([(x - 10, 66), (x, 66 - h), (x + 10, 66)], fill=hx('#c88a58'), outline=INK); d.polygon([(x - 3, 66 - h + 7), (x, 66 - h), (x + 3, 66 - h + 7)], fill=IN2)
for x in (62, 76, 90): d.rectangle((x, 38, x + 10, 48), fill=hx('#f4e0c0'), outline=INK); d.polygon([(x - 2, 38), (x + 5, 31), (x + 12, 38)], fill=hx('#c8623c'), outline=INK); d.rectangle((x + 4, 43, x + 6, 48), fill=INK)
route(d, [(64, 4), (58, 18), (48, 30), (52, 54), (80, 58), (108, 52), (116, 70), (104, 96)], INK)
for x, y in ((66, 53), (73, 53), (110, 42), (116, 44), (100, 82), (108, 86)): person(d, x, y, INK)
for x, y in ((20, 16), (110, 14), (140, 18)): d.polygon([(x - 4, y + 6), (x - 2, y - 2), (x, y + 2), (x + 1, y - 5), (x + 5, y + 6)], fill=IN2, outline=INK)
d.line((56, 86, 60, 82, 64, 86, 68, 82), fill=hx('#ffe0a0')); d.line((20, 88, 24, 84, 28, 88), fill=hx('#ffe0a0'))
frame(d, INK); big(im, 3).save(os.path.join(M, 'map_1.png'))
im, d = paper('#dccce6', '#c6b0d6', rng); INK, IN2 = hx('#5a2a7a'), hx('#a868d0')          # 心
for k in range(24): a = k * math.pi / 12; d.line((80 + 26 * math.cos(a), 50 + 22 * math.sin(a), 80 + (44 + k % 2 * 40) * math.cos(a), 50 + (38 + k % 2 * 34) * math.sin(a)), fill=hx('#c0a0d8'))
d.ellipse((56, 28, 104, 72), fill=hx('#b87ae0'), outline=INK); d.ellipse((62, 33, 98, 67), fill=hx('#d8a8f4')); d.ellipse((70, 40, 90, 60), fill=hx('#fff0ff'), outline=IN2)
for k in range(22): a = k * 2 * math.pi / 22; person(d, int(80 + 36 * math.cos(a)), int(48 + 32 * math.sin(a)), INK)
route(d, [(104, 2), (118, 12), (126, 26), (118, 40), (106, 48)], INK)
for x, y, s in ((14, 90, 14), (26, 94, 20), (140, 92, 18), (150, 88, 10), (12, 14, -10), (30, 8, -14), (146, 10, -12)): d.polygon([(x - 5, y), (x, y - s), (x + 5, y)], fill=IN2, outline=INK)
for x, y in ((24, 50), (18, 40), (142, 58), (136, 70), (40, 84), (120, 84)): d.ellipse((x - 2, y - 2, x + 2, y + 2), fill=hx('#fff0ff'), outline=INK)
d.arc((10, 56, 34, 76), 180, 360, fill=INK); d.line((10, 66, 34, 66), fill=INK); d.arc((128, 34, 150, 52), 0, 180, fill=INK)
frame(d, INK); big(im, 3).save(os.path.join(M, 'map_2.png'))
print('ok')
