"""v0.71 第 9、10 章新任務和四個結局的暫代圖。
小圖：防風燈、火星旗、代表團、石板、聽診器、兩道湯、端盤子的維克多。
結局大圖 end_*.png（640×360）：用遊戲現有的人物和建築拼出來的，給 Gemini 重畫時當構圖參考。
重畫好以後同檔名、同尺寸蓋過去就會生效。"""
import os, math, random, colorsys
from PIL import Image, ImageDraw, ImageFilter, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__))
R = os.path.join(HERE, '..', 'Resources')
W, C, P, A = (os.path.join(R, *x) for x in (('World', 'Objects'), ('World', 'Chars'), ('World', 'Portraits'), ('Art',)))
def hx(s, a=255): s = s.lstrip('#'); return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)
def new(w, h, c=(0, 0, 0, 0)): return Image.new('RGBA', (w, h), c)
def load(d, n): return Image.open(os.path.join(d, n + '.png')).convert('RGBA')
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
def art(im, n): im.save(os.path.join(A, n + '.png'))

# ================================================================ 小圖
def stormlamp(on):
    im = new(16, 32); d = ImageDraw.Draw(im); M, ML, MD = hx('#6f7a92'), hx('#a4b0c8'), hx('#454e64')
    d.rectangle((7, 14, 8, 29), fill=M); d.line((7, 14, 7, 29), fill=ML); d.polygon([(4, 30), (11, 30), (9, 27), (6, 27)], fill=MD)
    d.rectangle((4, 4, 11, 13), fill=hx('#ffd27a') if on else hx('#3a4460')); d.rectangle((6, 6, 9, 12), fill=hx('#fff6c8') if on else hx('#56618a'))
    d.rectangle((3, 3, 12, 4), fill=M); d.rectangle((3, 13, 12, 14), fill=M); d.line((4, 5, 4, 12), fill=MD); d.line((11, 5, 11, 12), fill=MD); d.rectangle((6, 1, 9, 2), fill=ML)
    return outline(im)
for on in (0, 1): big(stormlamp(on)).save(os.path.join(W, 'stormlamp_%s.png' % ('on' if on else 'off')))

im = new(26, 48); d = ImageDraw.Draw(im)                        # 火星旗：橘色星球＋一支湯匙
d.rectangle((3, 2, 4, 45), fill=hx('#c8ccd8')); d.line((3, 2, 3, 45), fill=hx('#f0f2f8')); d.rectangle((1, 45, 6, 46), fill=hx('#5a6274')); d.rectangle((2, 1, 5, 2), fill=hx('#ffd24a'))
d.polygon([(5, 4), (23, 5), (22, 11), (23, 18), (5, 18)], fill=hx('#27365a')); d.line((5, 4, 23, 5), fill=hx('#3d5286'))
d.ellipse((8, 6, 18, 16), fill=hx('#e8743a')); d.ellipse((9, 7, 14, 11), fill=hx('#ff9a5a')); d.point([(15, 12), (12, 14), (16, 9)], fill=hx('#b84f24'))
d.line((13, 9, 13, 15), fill=hx('#fff0c8')); d.ellipse((12, 7, 14, 10), fill=hx('#fff0c8'))
big(outline(im)).save(os.path.join(W, 'mars_flag.png'))

def suit(src, hue, sat, val, allc=False):
    """把制服換成地球代表團的灰／藍／棕西裝。"""
    im = load(C, src); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a < 10 or y < im.height * .36: continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if not allc and .02 < h < .11 and s > .25 and v > .45: continue  # 手的膚色
            q = colorsys.hsv_to_rgb(hue, sat, min(1, v * val)); px[x, y] = tuple(int(c * 255) for c in q) + (a,)
    return im
for i, (src, h, s, v) in enumerate((('town_officer', .62, .10, .95), ('town_traveler', .60, .30, .85), ('npc_mira_0', .08, .18, .72))):
    a = suit(src, h, s, v, i == 1)
    a.save(os.path.join(C, 'deleg_%d_0.png' % i))
    b = new(a.width, a.height); b.paste(a.crop((0, 0, a.width, a.height - 2)), (0, 2)); b.save(os.path.join(C, 'deleg_%d_1.png' % i))
pt = load(P, 'town_officer'); px = pt.load()                      # 蘇團長頭像
for y in range(pt.height):
    for x in range(pt.width):
        r, g, b, a = px[x, y]; h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        if a > 10 and .5 < h < .72 and s > .2: q = colorsys.hsv_to_rgb(.6, .08, min(1, v * 1.15)); px[x, y] = tuple(int(c * 255) for c in q) + (a,)
        elif a > 10 and v < .3 and y < pt.height * .4: px[x, y] = (int(120 + v * 200), int(122 + v * 200), int(130 + v * 200), a)  # 灰白的頭髮
pt.save(os.path.join(P, 'deleg.png'))

im = new(18, 13); d = ImageDraw.Draw(im)                        # 石板
d.polygon([(1, 11), (2, 3), (6, 1), (15, 2), (16, 11)], fill=hx('#b88a5a')); d.line((2, 3, 6, 1, 15, 2), fill=hx('#e0b884')); d.rectangle((1, 10, 16, 11), fill=hx('#8a6240'))
for x, y in ((4, 4), (6, 4), (9, 4), (12, 4), (5, 7), (8, 7), (11, 7), (13, 7)): d.line((x, y, x + 1, y + 1), fill=hx('#5a3a24'))
art(outline(im), 'q_slab')
def echo(ok):
    im = new(16, 18); d = ImageDraw.Draw(im)
    if ok:
        d.rounded_rectangle((3, 9, 12, 16), 2, fill=hx('#8f97ac')); d.rectangle((4, 10, 11, 13), fill=hx('#2a1f3f')); d.line((4, 12, 6, 12, 7, 10, 8, 13, 9, 12, 11, 12), fill=hx('#ff9ae0')); d.line((7, 8, 7, 4), fill=hx('#5b6277')); d.ellipse((5, 0, 10, 5), fill=hx('#ffb0e8')); d.ellipse((6, 1, 8, 3), fill=hx('#ffffff'))
    else:
        d.polygon([(8, 2), (13, 8), (10, 16), (5, 16), (2, 8)], fill=hx('#b060d8')); d.polygon([(8, 2), (8, 16), (5, 16), (2, 8)], fill=hx('#d890ff')); d.point([(6, 7), (7, 5)], fill=hx('#ffffff'))
    return outline(im)
art(echo(0), 'q_echo'); art(echo(1), 'q_echo_ok')
def bowl(c1, c2, bits, rim='#c8ccd8'):
    im = new(16, 13); d = ImageDraw.Draw(im); d.ellipse((1, 3, 14, 8), fill=hx(rim)); d.ellipse((2, 4, 13, 7), fill=hx(c1)); d.line((4, 5, 9, 5), fill=hx(c2)); d.polygon([(1, 6), (14, 6), (11, 11), (4, 11)], fill=hx('#8088a0')); d.line((3, 8, 12, 8), fill=hx('#a8b0c8'))
    for x, y, c in bits: d.point((x, y), fill=hx(c)); d.point((x + 1, y), fill=hx(c))
    return outline(im)
art(bowl('#d88a3c', '#f0b060', ((4, 5, '#f4e0a0'), (8, 6, '#f0d070'), (10, 5, '#a8d870'))), 'dish_stormstew')
art(bowl('#58d8b0', '#b0fff0', ((5, 5, '#ffffff'), (9, 6, '#d8ffe8'), (7, 4, '#a0ffd0')), '#d0b898'), 'dish_ancestorsoup')

im = new(20, 30); d = ImageDraw.Draw(im)                        # 端盤子的維克多（跟客人同尺寸）
S, H, V = hx('#f0c8a0'), hx('#23202c'), hx('#3a4468')
d.rectangle((6, 2, 13, 5), fill=H); d.rectangle((5, 4, 14, 6), fill=H); d.rectangle((6, 6, 13, 12), fill=S); d.rectangle((6, 6, 7, 7), fill=H); d.point([(8, 9), (11, 9)], fill=H); d.line((9, 11, 11, 11), fill=hx('#b07850'))
d.rectangle((5, 13, 14, 22), fill=hx('#e8ecf4')); d.rectangle((6, 15, 13, 24), fill=hx('#f6a04a')); d.line((6, 15, 13, 15), fill=hx('#ffc88a')); d.rectangle((3, 13, 4, 18), fill=hx('#e8ecf4')); d.rectangle((15, 13, 16, 16), fill=hx('#e8ecf4')); d.rectangle((3, 19, 4, 20), fill=S); d.rectangle((15, 11, 16, 12), fill=S)
d.ellipse((14, 9, 19, 11), fill=hx('#c8d0e0')); d.rectangle((6, 25, 8, 28), fill=V); d.rectangle((11, 25, 13, 28), fill=V)
art(outline(im), 'cust_victor')

# ================================================================ 結局大圖
SW, SH = 640, 360
# 畫面下面四分之一會被對話框蓋住：先畫在比較高的畫布上，存檔時把上面切掉，人物就會往上移
def begin(shift): global SH; SH = 360 + shift
def grad(stops):
    im = new(SW, SH); d = ImageDraw.Draw(im)
    for y in range(SH):
        k = (y // 6 * 6) / (SH - 1)
        for (a, ca), (b, cb) in zip(stops, stops[1:]):
            if a <= k <= b: t = (k - a) / max(1e-6, b - a); d.line((0, y, SW, y), fill=tuple(int(ca[i] + (cb[i] - ca[i]) * t) for i in range(3)) + (255,)); break
    return im
def put(bg, im, x, y, scale=1.0, flip=False, tint=None):
    """x 是中心、y 是腳底。"""
    if scale != 1: im = im.resize((max(1, round(im.width * scale)), max(1, round(im.height * scale))), Image.NEAREST)
    if flip: im = im.transpose(Image.FLIP_LEFT_RIGHT)
    if tint: im = shade(im, tint)
    bg.alpha_composite(im, (0, 0)) if False else paste(bg, im, int(x - im.width / 2), int(y - im.height))
def paste(bg, im, x, y):
    x0, y0 = max(0, x), max(0, y); x1, y1 = min(bg.width, x + im.width), min(bg.height, y + im.height)
    if x1 > x0 and y1 > y0: bg.alpha_composite(im.crop((x0 - x, y0 - y, x1 - x, y1 - y)), (x0, y0))
def shade(im, k):
    r, g, b, a = im.split(); return Image.merge('RGBA', (r.point(lambda v: min(255, int(v * k[0]))), g.point(lambda v: min(255, int(v * k[1]))), b.point(lambda v: min(255, int(v * k[2]))), a))
def mesas(bg, y, col, seed, hmax, step=46):
    r = random.Random(seed); d = ImageDraw.Draw(bg); x = -20
    while x < SW + 40:
        w, h = r.randrange(step, step * 3), r.randrange(int(hmax * .3), hmax); s = r.randrange(6, 14)
        d.polygon([(x, y), (x + s, y - h), (x + w - s, y - h), (x + w, y)], fill=col); x += w + r.randrange(6, 40)
    d.rectangle((0, y, SW, SH), fill=col)
def soil(bg, y, c, c2, seed=1, n=260):
    d = ImageDraw.Draw(bg); d.rectangle((0, y, SW, SH), fill=c); r = random.Random(seed)
    for _ in range(n): x, yy = r.randrange(SW), r.randrange(y + 2, SH); w = 2 + (yy - y) // 26; d.line((x, yy, x + w, yy), fill=c2)
def stars(bg, n, ymax, seed=2):
    d = ImageDraw.Draw(bg); r = random.Random(seed)
    for _ in range(n): d.point((r.randrange(SW), r.randrange(ymax)), fill=r.choice((hx('#ffffff'), hx('#c8d0ff'), hx('#ffe8c0'))))
def shadow(bg, x, y, w): o = new(SW, SH); ImageDraw.Draw(o).ellipse((x - w, y - 4, x + w, y + 4), fill=(0, 0, 0, 80)); bg.alpha_composite(o)
def crowd(bg, names, y, x0, x1, tint=None, jit=5, seed=3, scale=1.0):
    r = random.Random(seed)
    for i, n in enumerate(names):
        x = x0 + (x1 - x0) * i / max(1, len(names) - 1); yy = y + r.randrange(-jit, jit + 1) if jit else y
        shadow(bg, x, yy, 18); put(bg, load(C, n), x, yy, scale, flip=x > (x0 + x1) / 2, tint=tint)
def vign(bg, k=110):
    m = Image.new('L', (SW, SH), 0); d = ImageDraw.Draw(m); d.ellipse((-90, -90, SW + 90, SH + 90), fill=255); m = m.filter(ImageFilter.GaussianBlur(70)); bg.alpha_composite(Image.merge('RGBA', (Image.new('L', (SW, SH), 6), Image.new('L', (SW, SH), 5), Image.new('L', (SW, SH), 16), m.point(lambda v: int((255 - v) * k / 255)))))
def glow(bg, x, y, r, c, a=90):
    o = new(SW, SH); d = ImageDraw.Draw(o)
    for i in range(8, 0, -1): q = r * i / 8; d.ellipse((x - q, y - q, x + q, y + q), fill=c[:3] + (int(a * (1 - (i - 1) / 8) ** 1.6),))
    bg.alpha_composite(o)
def save(bg, n): bg.crop((0, bg.height - 360, SW, bg.height)).convert('RGB').quantize(160, dither=Image.NONE).convert('RGBA').save(os.path.join(A, n + '.png'))
FOLK = ['town_farmer', 'town_miner', 'town_kid', 'town_alien', 'town_mechanic', 'npc_ade_0', 'town_chef', 'npc_lia_0', 'npc_mira_0', 'town_officer', 'town_traveler', 'town_scientist', 'town_bot']
VIL = ['npc_elder_0', 'vil_mimi_0', 'vil_ayin_0', 'vil_hui_0', 'vil_lulu_0', 'vil_shi_0']
def table(bg, x0, x1, y, h=26, cloth='#7a3a34'):
    d = ImageDraw.Draw(bg); d.rectangle((x0, y, x1, y + 8), fill=hx('#b87848')); d.line((x0, y, x1, y), fill=hx('#e0a870')); d.rectangle((x0, y + 9, x1, y + h), fill=hx(cloth)); d.line((x0, y + 9, x1, y + 9), fill=hx('#4a2420'))
    for x in range(x0 + 8, x1, 16): d.line((x, y + 12, x, y + h), fill=hx('#5f2c28'))
def plates(bg, x0, x1, y, n, seed=5):
    r = random.Random(seed); ds = ['dish_hotpot', 'dish_koisashimi', 'dish_donburi', 'dish_planetfeast', 'dish_soup', 'dish_flatbread', 'dish_parfait', 'dish_mash', 'dish_ancestorsoup', 'dish_salad', 'dish_figcake', 'dish_saltgrill']
    for i in range(n): x = x0 + (x1 - x0) * (i + .5) / n; put(bg, big(load(A, ds[i % len(ds)])), x, y + 5 + r.randrange(-1, 2))

# --- 晚宴
begin(46); src = load(A, 'diner_bg'); bg = new(SW, SH); bg.paste(src, (0, 0)); bg.paste(src.crop((0, 296, SW, 360)), (0, 360 - 18 + 0))
bg.paste(src, (0, 0))
glow(bg, 110, 90, 90, hx('#ffc070'), 50); glow(bg, 320, 90, 110, hx('#ffc070'), 50); glow(bg, 530, 90, 90, hx('#ffc070'), 50)
crowd(bg, ['town_farmer', 'town_miner', 'town_kid', 'npc_lia_0', 'npc_mira_0', 'deleg_1_0', 'deleg_0_0', 'deleg_2_0', 'npc_elder_0', 'vil_mimi_0', 'vil_shi_0', 'town_alien', 'town_officer'], 236, 40, 600, jit=3)
table(bg, 14, 626, 222, 40); plates(bg, 24, 616, 222, 15)
crowd(bg, ['town_chef', 'npc_kettle_0', 'player_up_0', 'town_mechanic', 'npc_ade_0'], 334, 130, 510, jit=2)
vign(bg); save(bg, 'end_table')

# --- 地心：end_core 只有它自己；end_feast 是大家把桌子搬下來之後
for feast in (False, True):
 begin(22)
 bg = grad([(0, hx('#150a26')), (.5, hx('#2c1248')), (1, hx('#1a0c2c'))]); d = ImageDraw.Draw(bg); r = random.Random(9)
 for side in (0, 1):
     for i in range(9):
         w, y = r.randrange(40, 150), i * 42; x = 0 if side == 0 else SW
         d.polygon([(x, y - 30), (x + (w if side == 0 else -w), y + 10), (x, y + 46)], fill=hx(r.choice(('#241038', '#2e1546', '#1c0c2e'))))
 for i in range(26): x = r.randrange(SW); h = r.randrange(14, 64); d.polygon([(x - 9, 0), (x + 9, 0), (x, h)], fill=hx(r.choice(('#241038', '#1c0c2e'))))
 glow(bg, 320, 116, 190, hx('#ff7ad0'), 70)
 put(bg, big(load(A, 'heart_core')), 320, 176 if feast else 214, 1.55 if feast else 2.1)
 d = ImageDraw.Draw(bg); d.polygon([(0, 262), (90, 246), (550, 246), (640, 262), (640, 360), (0, 360)], fill=hx('#2a1640')); r = random.Random(4)
 for _ in range(160): x, y = r.randrange(SW), r.randrange(250, 358); d.line((x, y, x + 5, y), fill=hx('#3a2056'))
 for x, s in ((60, 1.2), (112, .8), (540, .9), (590, 1.3)): put(bg, shade(load(W, 'vil_crystal_a'), (1.1, .75, 1.2)), x, 262, s)
 if feast: crowd(bg, ['town_miner', 'town_farmer', 'town_kid', 'npc_lia_0', 'npc_elder_0', 'vil_mimi_0', 'npc_mira_0', 'town_mechanic', 'npc_ade_0'], 262, 118, 522, tint=(.86, .72, .95), jit=3)
 if feast: table(bg, 96, 544, 252, 34, '#4a2a5a'); plates(bg, 104, 536, 252, 12)
 if feast: crowd(bg, ['town_alien', 'npc_kettle_0', 'player_up_0', 'town_chef', 'town_officer'], 346, 170, 470, tint=(.86, .72, .95), jit=2)
 if not feast: crowd(bg, ['npc_mira_0', 'player_up_0', 'npc_elder_0'], 262, 170, 470, tint=(.8, .66, .92), jit=2)
 vign(bg, 140); save(bg, 'end_feast' if feast else 'end_core')

# --- 餐館門口（雨、一年後）
begin(46)
def front(sky, m1, m2, g1, g2, tint, names, wet=False, night=False, extra=None):
    bg = grad(sky)
    if night: stars(bg, 90, 130)
    mesas(bg, 172, m1, 5, 74); mesas(bg, 190, m2, 8, 44); soil(bg, 204, g1, g2)
    d = ImageDraw.Draw(bg); d.polygon([(150, 250), (490, 250), (590, SH), (50, SH)], fill=hx('#5c5a66') if not wet else hx('#4a5068'))
    for i in range(6): y = 256 + i * i * 4 + i * 4; d.line((150 - i * 13, y, 490 + i * 13, y), fill=hx('#4c4a56') if not wet else hx('#3c4258'))
    put(bg, load(W, 'command'), 92, 236, .72, tint=tint); put(bg, load(W, 'bld_tower'), 566, 232, .72, tint=tint)
    put(bg, load(W, 'diner'), 320, 262, 1.12, tint=(1, 1, 1))
    glow(bg, 320, 116, 120, hx('#ff6a8a'), 46); glow(bg, 372, 226, 60, hx('#ffd890'), 60)
    for x in (178, 462): put(bg, load(W, 'lamp'), x, 262, .9)
    if wet:
        o = new(SW, SH); dd = ImageDraw.Draw(o); r = random.Random(12)
        for _ in range(16): x, y, w = r.randrange(60, 580), r.randrange(276, 350), r.randrange(16, 52); dd.ellipse((x - w, y - 5, x + w, y + 5), fill=(120, 160, 220, 110)); dd.line((x - w // 2, y - 2, x + w // 3, y - 2), fill=(220, 236, 255, 150))
        bg.alpha_composite(o)
    if extra: extra(bg)
    half = (len(names) + 1) // 2
    crowd(bg, names[:half], 306, 66, 574, tint=tint, jit=6, seed=2); crowd(bg, names[half:], 350, 40, 600, tint=tint, jit=4, seed=6)
    vign(bg, 90); return bg
save(front([(0, hx('#2c3a5c')), (.4, hx('#56698c')), (.6, hx('#8a8ea0')), (1, hx('#8a8ea0'))], hx('#5a5470'), hx('#6a5660'), hx('#7a5650'), hx('#64463f'), (.82, .88, 1.0),
           ['town_miner', 'town_farmer', 'vil_mimi_0', 'npc_kettle_0', 'town_kid', 'player_down_0', 'npc_elder_0', 'npc_lia_0', 'town_alien', 'vil_lulu_0', 'town_mechanic', 'npc_ade_0', 'town_chef', 'vil_shi_0', 'town_officer', 'npc_mira_0', 'town_traveler'], wet=True), 'end_rain')
def rack(bg): d = ImageDraw.Draw(bg); d.rectangle((402, 238, 426, 262), outline=hx('#3a4052'), fill=hx('#6a7288')); [d.line((406 + i * 5, 226, 408 + i * 5, 244), fill=hx(c), width=2) for i, c in enumerate(('#e05a5a', '#4fa8e0', '#f0c050', '#6ac08a'))]
def flags(bg): put(bg, load(W, 'mars_flag'), 208, 270, 1.25); put(bg, load(W, 'mars_flag'), 446, 270, 1.25)
YEAR = ['town_alien', 'town_kid', 'npc_kettle_0', 'player_down_0', 'npc_lia_0', 'town_chef', 'town_mechanic', 'npc_ade_0', 'town_bot']
DAY = ([(0, hx('#c8703e')), (.35, hx('#e89a5c')), (.58, hx('#f6c890')), (1, hx('#f6c890'))], hx('#b8683e'), hx('#a05434'), hx('#b0603a'), hx('#98502f'), (1, 1, 1))
save(front(*DAY, YEAR), 'end_year'); save(front(*DAY, YEAR, extra=flags), 'end_year_menu')
save(front([(0, hx('#5a7ea8')), (.4, hx('#90a8bc')), (.6, hx('#d8c8b0')), (1, hx('#d8c8b0'))], hx('#8a6a68'), hx('#7a5a50'), hx('#6f7a4a'), hx('#5f8a48'), (.94, .97, 1.0), YEAR, wet=True, extra=rack), 'end_year_rain')

# --- 水手谷的河
bg = grad([(0, hx('#5a86b8')), (.35, hx('#98b8cc')), (.55, hx('#f0d0a8')), (1, hx('#f0d0a8'))]); mesas(bg, 176, hx('#b07a62'), 21, 84); mesas(bg, 200, hx('#9a5e48'), 33, 50)
d = ImageDraw.Draw(bg); d.rectangle((0, 200, SW, SH), fill=hx('#8a5a40')); r = random.Random(3)
for _ in range(240): x, y = r.randrange(SW), r.randrange(202, 358); d.line((x, y, x + 4, y), fill=hx('#7a4c36'))
river = [(300, 200), (350, 200), (400, 236), (520, 290), (640, 350), (640, 406), (20, 406), (150, 300), (250, 240)]
d.polygon(river, fill=hx('#3f8ec8')); d.line(river[1:5], fill=hx('#9fe0ff'), width=2); d.line([river[0], river[8], river[7], river[6]], fill=hx('#9fe0ff'), width=2)
for _ in range(90):
    y = r.randrange(214, 356); k = (y - 200) / 160; x = r.randrange(int(290 - 170 * k), int(350 + 250 * k)); d.line((x, y, x + int(5 + 14 * k), y), fill=hx(r.choice(('#6ab8e8', '#2f7ab4', '#b8ecff'))))
for x, y, s in ((300, 300, .42), (372, 322, .5), (246, 340, .5)):               # 河底發光的屋頂
    o = new(SW, SH); put(o, shade(load(W, 'vil_hut_a'), (.55, .95, 1.25)), x, y, s); o.putalpha(o.split()[3].point(lambda v: int(v * .42))); glow(bg, x, y - 26, 44, hx('#a0fff0'), 70); bg.alpha_composite(o)
d = ImageDraw.Draw(bg)
for _ in range(150):                                                            # 河邊的綠芽
    y = r.randrange(206, 352); k = (y - 200) / 160; side = r.random() < .5; x = (288 - 175 * k - r.random() * 60) if side else (362 + 190 * k + r.random() * 70); d.line((x, y, x, y - 5), fill=hx(r.choice(('#5faf5a', '#7fcf6a', '#468f4e')))); d.point((x + 1, y - 5), fill=hx('#b8f08a'))
for x, y, s in ((70, 262, .72), (134, 236, .52), (566, 250, .7)): put(bg, load(W, 'vil_hut_a' if x != 134 else 'vil_hut_b'), x, y, s)
for x, y in ((28, 300), (610, 292)): put(bg, load(W, 'tree_a'), x, y, .8)
crowd(bg, ['npc_elder_0', 'vil_mimi_0', 'vil_ayin_0'], 330, 70, 150, jit=3); crowd(bg, ['player_down_0', 'town_farmer', 'town_kid'], 300, 520, 610, jit=3)
vign(bg, 70); save(bg, 'end_river')

# --- 暗下來的村子
begin(46)
bg = grad([(0, hx('#0b0e20')), (.6, hx('#161a34')), (1, hx('#1a1c36'))]); d = ImageDraw.Draw(bg); r = random.Random(7)
for i in range(34): x = r.randrange(SW); h = r.randrange(10, 58); d.polygon([(x - 12, 0), (x + 12, 0), (x, h)], fill=hx(r.choice(('#12152c', '#181c38'))))
d.rectangle((0, 196, SW, SH), fill=hx('#22264a'))
for _ in range(220): x, y = r.randrange(SW), r.randrange(198, 358); d.line((x, y, x + 5, y), fill=hx('#2c3160'))
put(bg, shade(load(W, 'vil_heart'), (.36, .34, .46)), 320, 214, .95)
for x, y, s, n in ((96, 214, .9, 'vil_hut_a'), (212, 200, .7, 'vil_hut_b'), (438, 200, .7, 'vil_hut_a'), (556, 214, .9, 'vil_hut_b')): put(bg, shade(load(W, n), (.55, .56, .72)), x, y, s)
for i in range(6): x, y = 70 + i * 100, 178 + (i % 2) * 34; glow(bg, x, y - 6, 46, hx('#ffc060'), 60); put(bg, load(W, 'stormlamp_on'), x, y + 26, .8)
glow(bg, 320, 280, 110, hx('#ffc060'), 60); put(bg, load(W, 'generator'), 320, 300, 1.2)
crowd(bg, ['town_kid', 'town_miner'], 304, 262, 220, jit=0); crowd(bg, ['town_officer', 'vil_mimi_0'], 304, 378, 424, jit=0)
crowd(bg, ['town_mechanic', 'npc_elder_0', 'vil_shi_0', 'player_down_0', 'town_farmer', 'vil_hui_0'], 350, 110, 530, tint=(.86, .82, .88), jit=3)
vign(bg, 130); save(bg, 'end_village')

# --- 窗邊的先驅者七號
begin(40)
bg = new(SW, SH, hx('#1c2030')); d = ImageDraw.Draw(bg)
for x in range(0, SW, 40): d.line((x, 0, x, SH), fill=hx('#181b2a'))
out = grad([(0, hx('#10142c')), (.5, hx('#2a2440')), (.62, hx('#5a3040')), (1, hx('#6a3a38'))]); stars(out, 260, 200, 5); mesas(out, 210, hx('#4a2a34'), 13, 60); soil(out, 222, hx('#5a302c'), hx('#4a2624'), 4, 160)
win = (110, 26, 530, 232); bg.paste(out.crop(win), win[:2]); d = ImageDraw.Draw(bg)
for k, c in ((8, '#4a5268'), (5, '#8a94ac'), (2, '#2a3044')): d.rounded_rectangle((win[0] - k, win[1] - k, win[2] + k, win[3] + k), 14, outline=hx(c), width=3)
d.line((320, 26, 320, 232), fill=hx('#4a5268'), width=6); d.line((320, 26, 320, 232), fill=hx('#8a94ac'), width=2)
d.rectangle((70, 240, 570, 262), fill=hx('#7a4a34')); d.line((70, 240, 570, 240), fill=hx('#b07850'), width=2); d.rectangle((70, 258, 570, 262), fill=hx('#5a3424')); d.rectangle((0, 262, SW, SH), fill=hx('#242838')); d.rectangle((0, 262, SW, 266), fill=hx('#141826'))
glow(bg, 250, 214, 90, hx('#ffb060'), 60)
for i, (n, x, s) in enumerate((('probe_1', 178, 1.5), ('probe_2', 236, 1.5), ('probe_3', 300, 1.6), ('probe_0', 362, 1.5))): put(bg, load(W, n), x, 246, s)
put(bg, load(C, 'npc_kettle_0'), 470, 352, 2.0); put(bg, big(load(A, 'dish_mash')), 516, 246)
vign(bg, 120); save(bg, 'end_window')

# --- 廣場投票
begin(46)
bg = grad([(0, hx('#e0885a')), (.4, hx('#f0b080')), (.6, hx('#f8d8a8')), (1, hx('#f8d8a8'))]); mesas(bg, 168, hx('#c0784e'), 44, 70); mesas(bg, 186, hx('#a86040'), 17, 40)
d = ImageDraw.Draw(bg); d.rectangle((0, 198, SW, SH), fill=hx('#6c6a78')); r = random.Random(1)
for y in range(198, 360, 18): d.line((0, y, SW, y), fill=hx('#5e5c6a'))
for y in range(198, 360, 18): [d.line((x + (y // 18 % 2) * 20, y, x + (y // 18 % 2) * 20, y + 18), fill=hx('#5e5c6a')) for x in range(0, SW, 40)]
put(bg, load(W, 'command'), 320, 226, 1.0); put(bg, load(W, 'dome'), 118, 224, 1.0); put(bg, load(W, 'dome'), 532, 224, 1.0)
for x in (206, 434): put(bg, load(W, 'mars_flag'), x, 234, 1.35)
crowd(bg, ['town_bot', 'town_scientist', 'npc_ade_0', 'town_mechanic', 'npc_mira_0', 'town_traveler', 'npc_gray_0', 'vil_ayin_0', 'vil_hui_0', 'vil_shi_0'], 276, 46, 594, jit=4)
crowd(bg, ['town_kid', 'town_farmer', 'town_miner', 'town_chef', 'npc_lia_0', 'player_down_0', 'town_officer', 'npc_elder_0', 'town_alien', 'vil_mimi_0', 'npc_kettle_0'], 336, 34, 606, jit=5, seed=8)
r = random.Random(6); d = ImageDraw.Draw(bg)
for i in range(16): x = 44 + i * 37 + r.randrange(-6, 7); y = r.randrange(188, 206) if i % 2 else r.randrange(244, 258); d.line((x, y, x, y + 13), fill=hx('#fff0c8'), width=2); d.ellipse((x - 3, y - 7, x + 3, y + 1), fill=hx('#fff0c8'), outline=hx('#c8a870'))
vign(bg, 70); save(bg, 'end_vote')

# --- 火星護照
begin(0)
F = lambda s: ImageFont.truetype(os.path.join(R, 'Fonts', 'Cubic11.ttf'), s)
bg = new(SW, SH, hx('#3a2a28')); d = ImageDraw.Draw(bg); r = random.Random(2)
for y in range(0, SH, 30): d.rectangle((0, y, SW, y + 28), fill=hx('#5c3c30')); d.line((0, y, SW, y), fill=hx('#7a5240')); [d.line((r.randrange(SW), y + r.randrange(6, 26), r.randrange(SW), y + r.randrange(6, 26)), fill=hx('#54362c')) for _ in range(2)]
d.rounded_rectangle((52, 14, 296, 262), 10, fill=hx('#1c2a4c')); d.rounded_rectangle((59, 21, 289, 255), 8, outline=hx('#d8b060'), width=2)
d.ellipse((124, 42, 224, 142), fill=hx('#e8743a')); d.ellipse((134, 50, 182, 94), fill=hx('#ff9a5a')); d.line((174, 66, 174, 130), fill=hx('#fff0c8'), width=7); d.ellipse((162, 50, 186, 80), fill=hx('#fff0c8'))
d.text((174, 172), '火星護照', font=F(33), fill=hx('#f0cc80'), anchor='mm'); d.text((174, 208), 'MARS PASSPORT', font=F(22), fill=hx('#c8a860'), anchor='mm')
d.line((84, 50, 98, 36), fill=hx('#7fd0ff'), width=3); d.ellipse((244, 36, 260, 52), outline=hx('#ff9ac0'), width=3); d.line((78, 230, 98, 238, 114, 228), fill=hx('#8fe08a'), width=3)  # 小豆的塗鴉
d.rounded_rectangle((312, 14, 600, 262), 8, fill=hx('#f4ead0')); d.rectangle((312, 14, 320, 262), fill=hx('#dccfa8'))
for y in range(28, 258, 14): d.line((328, y, 594, y), fill=hx('#ece0c0'))
d.rectangle((334, 32, 434, 132), fill=hx('#a8c8d8'), outline=hx('#8a7a5a')); f = load(A, 'portrait_you').resize((96, 96), Image.NEAREST); paste(bg, f, 336, 34)
INK = hx('#4a3a34'); d = ImageDraw.Draw(bg)
d.text((450, 34), '編號 0001', font=F(22), fill=hx('#b04030')); d.text((450, 68), '姓名 主廚', font=F(22), fill=INK); d.text((450, 102), '國籍 火星', font=F(22), fill=INK)
d.text((338, 144), '職業　主廚', font=F(33), fill=INK); d.text((338, 192), '居住地　赤岩', font=F(22), fill=INK); d.text((338, 222), '請準時開飯', font=F(22), fill=INK)
s = new(120, 120); sd = ImageDraw.Draw(s); sd.ellipse((14, 14, 106, 106), outline=hx('#c04030', 200), width=4); sd.text((60, 48), '赤岩', font=F(33), fill=hx('#c04030', 210), anchor='mm'); sd.text((60, 78), '殖民地', font=F(22), fill=hx('#c04030', 210), anchor='mm'); s = s.rotate(14, resample=Image.NEAREST); paste(bg, s, 492, 142)
vign(bg, 90); save(bg, 'end_passport')

# --- 空的搖籃：晶語族的石搖籃，側面刻著一代一代的名字
bg = grad([(0, hx('#1a1028')), (.6, hx('#38204a')), (1, hx('#241434'))]); glow(bg, 320, 130, 220, hx('#ffb0e0'), 46); d = ImageDraw.Draw(bg)
B, BL, BD, BX = hx('#5f6f9c'), hx('#8fa2d0'), hx('#414e76'), hx('#2f3a5c')
d.ellipse((60, 226, 580, 284), fill=hx('#1c1028'))                                                                    # 影子
for x0, x1 in ((150, 250), (390, 490)): d.pieslice((x0 - 30, 170, x1 + 30, 268), 20, 160, fill=BX); d.pieslice((x0 - 22, 170, x1 + 22, 258), 20, 160, fill=hx('#241434'))   # 搖腳
d.pieslice((116, 34, 524, 128), 180, 360, fill=hx('#c890b8')); d.pieslice((132, 44, 508, 124), 180, 360, fill=hx('#e0b0d0'))                       # 毯子
for x in range(170, 490, 40): d.line((x, 58, x + 10, 84), fill=hx('#c890b8'), width=2)
d.rounded_rectangle((84, 80, 556, 236), 18, fill=B); d.rounded_rectangle((84, 80, 556, 96), 8, fill=BL); d.rectangle((92, 222, 548, 232), fill=BD); d.rounded_rectangle((104, 104, 536, 216), 10, outline=BD, width=2)
for x in (84, 556): d.rounded_rectangle((x - 16, 58, x + 16, 240), 8, fill=BD); d.rounded_rectangle((x - 16, 58, x - 6, 240), 6, fill=B); put(bg, load(W, 'vil_crystal_a'), x, 62, .85)
d = ImageDraw.Draw(bg)
for t, y in (('阿光　石伯　灰灰　星禾', 126), ('露露　阿音　小火　咕嚕', 156)): d.text((321, y + 1), t, font=F(22), fill=BX, anchor='mm'); d.text((320, y), t, font=F(22), fill=hx('#c8d8ff'), anchor='mm')
d.line((266, 208, 374, 208), fill=BL, width=2)                                                                                                   # 空著的那一格
vign(bg, 130); save(bg, 'end_cradle')
