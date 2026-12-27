"""結局大圖（640×360）。人物和建築都用同一套畫法重畫成需要的大小，不是把小圖拉大。
畫面下面四分之一會被對話框蓋住：begin(n) 先往下多畫 n 格，存檔時切掉上面。"""
from px import *
from props import OBJ, box, crystals, ring, mound, DS, BL, WOOD
from PIL import ImageFont
import food as F, people as P, portraits as PO, town, misc as M, tiles as T, random
SW, SH = 640, 360
def begin(n): global SH; SH = 360 + n
CH = dict(player=(P.player, {}, 48), player_up=(P.player_up, {}, 48), lia=(P.lia, {}, 48), ade=(P.ade, {}, 48), mira=(P.mira, {}, 48), kettle=(P.kettle, {}, 48), gray=(P.gray, {}, 48), elder=(P.folk, P.FOLK['長老'], 48), alien=(P.folk, P.FOLK['咕嚕'], 48), farmer=(P.farmer, {}, 48), miner=(P.miner, {}, 60), officer=(P.officer, {}, 48), scientist=(P.scientist, {}, 48), traveler=(P.traveler, {}, 48), mechanic=(P.mechanic, {}, 58), chef=(P.guoba, {}, 68), deleg0=(P.deleg1, {}, 48), deleg1=(P.deleg2, {}, 48), deleg2=(P.deleg3, {}, 48))
CH.update({'vil_' + n: (P.folk, P.FOLK[n], 48) for n in ('lulu', 'shi', 'ayin', 'hui')}); KID = {'vil_mimi': P.FOLK['mimi'], 'vil_guang': P.FOLK['guang']}
_c = {}
def spr(n, s=1.):
    """畫一個角色、擺設或建築，s＝倍率。"""
    k = (n, s)
    if k in _c: return _c[k]
    if n in CH: fn, kw, w = CH[n]; c = Px(math.ceil(w * s) + 4, math.ceil(78 * s) // 2 * 2, s, (w - 48) / 2 + 1, 2); fn(c, 0, **kw)
    elif n in KID: c = Px(math.ceil(36 * s) + 2, math.ceil(56 * s) // 2 * 2, .73 * s, .6, 1, pad=True); P.folk(c, 0, **KID[n])
    elif n == 'kid': c = Px(math.ceil(44 * s), math.ceil(62 * s) // 2 * 2, .8 * s, 3, 2, pad=True); P.kid(c, 0)
    elif n == 'bot': im = P.bot(); _c[k] = im; return im
    elif n in OBJ: fn, w, h, _ = OBJ[n]; c = Px(math.ceil(w * s), math.ceil(h * s), s, pad=True); fn(c)
    elif n in town.B: fn, w, h = town.B[n]; c = Px(math.ceil(w * s), math.ceil(h * s), s, pad=True); fn(c)
    else: im = auto(F.DISH[n], round(34 * s), round(32 * s), grow=3); _c[k] = im; return im
    _c[k] = c.image(); return _c[k]
def paste(bg, im, x, y):
    x, y = int(round(x / Z)) * Z, int(round(y / Z)) * Z; x0, y0, x1, y1 = max(0, x), max(0, y), min(bg.width, x + im.width), min(bg.height, y + im.height)
    if x1 > x0 and y1 > y0: bg.alpha_composite(im.crop((x0 - x, y0 - y, x1 - x, y1 - y)), (x0, y0))
def tint(im, k): a = np.array(im).astype(float); a[..., :3] = np.clip(a[..., :3] * np.array(k), 0, 255); return Image.fromarray(a.astype(np.uint8), 'RGBA')
def put(bg, n, x, y, s=1., flip=False, t=None):
    """x 是中心、y 是腳底。"""
    im = spr(n, s) if isinstance(n, str) else n
    if flip: im = im.transpose(Image.FLIP_LEFT_RIGHT)
    if t: im = tint(im, t)
    paste(bg, im, x - im.width / 2, y - im.height)
def shadow(bg, x, y, w): c = Px(int(w * 2) + 2, 8); c.fill(ell(w + 1, 4, w, 3.4), '#000000', shade='flat', line=False); a = np.array(c.image(False)); a[..., 3] = a[..., 3] // 3; paste(bg, Image.fromarray(a), x - w, y - 5)
def crowd(bg, names, y, x0, x1, t=None, jit=5, seed=3, s=1.):
    r = random.Random(seed); L = []
    for i, n in enumerate(names): L.append((y + (r.randrange(-jit, jit + 1) if jit else 0), x0 + (x1 - x0) * i / max(1, len(names) - 1), n))
    for yy, x, n in sorted(L): shadow(bg, x, yy, 17 * s); put(bg, n, x, yy, s, flip=x > (x0 + x1) / 2 and n not in ('elder', 'vil_shi', 'officer', 'scientist', 'chef', 'mechanic'), t=t)
def glow(bg, x, y, r, col, a=90, n=5):
    """一圈一圈的光（像素風：幾個固定亮度，邊緣用網點）。"""
    Y, X = np.mgrid[0:SH, 0:SW]; d = np.hypot(X - x, Y - y) / r; b = M.BAYER[(Y // 2) % 4, (X // 2) % 4]; k = np.clip(np.floor((1 - d) * n + b), 0, n) / n; o = np.zeros((SH, SW, 4), np.uint8); o[..., :3] = hx(col); o[..., 3] = (k * a).astype(np.uint8); bg.alpha_composite(Image.fromarray(o, 'RGBA'))
def vign(bg, k=90, n=4):
    Y, X = np.mgrid[0:SH, 0:SW]; d = np.hypot((X - SW / 2) / (SW / 2), (Y - SH / 2) / (SH / 2)); b = M.BAYER[(Y // 2) % 4, (X // 2) % 4]; q = np.clip(np.floor((d - .78) / .5 * n + b), 0, n) / n; o = np.zeros((SH, SW, 4), np.uint8); o[..., :3] = (10, 6, 20); o[..., 3] = (q * k).astype(np.uint8); bg.alpha_composite(Image.fromarray(o, 'RGBA'))
def done(bg, n): save(bg.crop((0, bg.height - 360, SW, bg.height)).convert('RGB').convert('RGBA'), 'Art', n)
def table(bg, x0, x1, y, h=26, cloth='#a03c38'): c = Px(SW, SH); c.fill(rrect(x0, y + 5, x1, y + h), cloth, depth=4); [c.seg(x, y + 12, x, y + h - 2, mix(cloth, INK, .4)) for x in range(int(x0) + 10, int(x1), 18)]; box(c, x0 - 3, y, x1 + 3, y + 9, '#c88850', 2, 3); bg.alpha_composite(c.image())
DS_ = ['hotpot', 'koisashimi', 'donburi', 'planetfeast', 'soup', 'flatbread', 'parfait', 'mash', 'ancestorsoup', 'salad', 'figcake', 'saltgrill', 'omelet', 'ramen', 'pizza']
def plates(bg, x0, x1, y, n): [put(bg, DS_[i % len(DS_)], x0 + (x1 - x0) * (i + .5) / n, y + 6) for i in range(n)]
def cave(cols, seed, n=26):
    """洞穴：天花板的石筍、兩側的岩壁。"""
    c = Px(SW, SH); r = random.Random(seed)
    for i in range(n): x, h, w = r.randrange(SW), r.randrange(16, 66), r.randrange(9, 17); c.fill([(x - w, -2), (x + w, -2), (x + w * .3, h * .6), (x, h), (x - w * .3, h * .6)], r.choice(cols), depth=7, line=False)
    for sd in (0, 1):
        for i in range(9): w, y = r.randrange(40, 130), i * 44; x = -4 if sd == 0 else SW + 4; k = 1 if sd == 0 else -1; c.fill(smooth([(x, y - 34), (x + k * w * .7, y - 8), (x + k * w, y + 12), (x + k * w * .6, y + 30), (x, y + 48)], True, 4), r.choice(cols), depth=14, line=False)
    return c.image(False)
def river(bg, x0, x1, y0, col): pass

def dinner():
    begin(68); s = Image.open(os.path.join(RES, 'Art', 'diner_bg.png')).convert('RGBA'); bg = Image.new('RGBA', (SW, SH)); bg.paste(s.crop((0, 0, 640, 156)), (0, 0)); f = T.checker('#a84a3c', '#6a2e2c'); [bg.paste(f, (i * 48, 156 + j * 48)) for i in range(14) for j in range(6)]; c = Px(SW, SH); c.fill(rrect(-4, 150, 644, 166), '#8a3a34', depth=5); bg.alpha_composite(c.image(False)); [glow(bg, x, 60, 110, '#ffd080', 46) for x in (110, 330, 530)]
    crowd(bg, ['farmer', 'miner', 'kid', 'lia', 'mira', 'deleg1', 'deleg0', 'deleg2', 'elder', 'vil_mimi', 'vil_shi', 'alien', 'officer'], 240, 36, 604, jit=2); table(bg, 12, 628, 226, 44); plates(bg, 18, 622, 226, 16); crowd(bg, ['chef', 'kettle', 'player_up', 'mechanic', 'ade'], 342, 130, 510, jit=2); vign(bg); done(bg, 'end_table')
def heart(feast):
    begin(22); u = 36 if feast else 0; bg = M.sky(SW, SH, [(0, '#1c0e34'), (.5, '#3a1a5c'), (1, '#241040')], 10); bg.alpha_composite(cave(('#2c1648', '#38205a', '#241040'), 9)); hy = 116 if not feast else 84; glow(bg, 320, hy, 210, '#ff7ad0', 80, 6); k = 1.05 if not feast else .66; c = Px(SW, SH, k, 320 / k - 50, (hy - 6) / k - 60)
    crystals(c, 122, ((22, 10, 62, -12), (78, 10, 60, 12), (36, 12, 88, -7), (64, 12, 86, 7)), '#b86af0'); c.fill([(50, -2), (74, 30), (68, 92), (50, 122), (32, 92), (26, 30)], '#ff7ad8', depth=18, span=1.2); c.fill([(50, -2), (50, 122), (32, 92), (26, 30)], '#ffa8e4', shade='flat', line=False, ao=False); c.path([(50, 0), (50, 120)], '#fff0fc'); c.path([(26, 30), (50, 40), (74, 30)], '#fff0fc')
    for a in range(14): t = a * math.pi / 7; c.fill([(50 + 66 * math.cos(t), 56 + 60 * math.sin(t) - 4), (53 + 66 * math.cos(t), 56 + 60 * math.sin(t)), (50 + 66 * math.cos(t), 56 + 60 * math.sin(t) + 4), (47 + 66 * math.cos(t), 56 + 60 * math.sin(t))], ('#ffd0f4', '#a8f4ff', '#c8a8ff')[a % 3], depth=2)
    bg.alpha_composite(c.image()); bg.alpha_composite(M.ground(SW, SH, 250 - u, '#3a2060', 4, 220)); [put(bg, 'vil_crystal_a' if i % 2 else 'vil_crystal_b', x, 264 - u, s, t=(1.1, .8, 1.25)) for i, (x, s) in enumerate(((58, 1.2), (112, .8), (530, .9), (588, 1.3)))]; t = (.92, .8, 1.02)
    if feast: crowd(bg, ['miner', 'farmer', 'kid', 'lia', 'elder', 'vil_mimi', 'mira', 'mechanic', 'ade'], 268 - u, 118, 522, t=t, jit=2); table(bg, 96, 544, 254 - u, 38, '#6a3a80'); plates(bg, 102, 538, 254 - u, 13); crowd(bg, ['alien', 'kettle', 'player_up', 'chef', 'officer'], 346 - u, 170, 470, t=t, jit=2)
    else: crowd(bg, ['mira', 'player_up', 'elder'], 278, 170, 470, t=t, jit=2)
    vign(bg, 130); done(bg, 'end_feast' if feast else 'end_core')
def front(stops, ms, g, t, names, wet=False, extra=None, name='', star=0, pave='#6a6878'):
    begin(56); bg = M.sky(SW, SH, stops, 14); bg.alpha_composite(M.mesa(SW, SH, 176, 76, ms[0], 5, 60)); bg.alpha_composite(M.mesa(SW, SH, 196, 46, ms[1], 8, 70)); bg.alpha_composite(M.ground(SW, SH, 204, g, 1, 240)); c = Px(SW, SH); c.fill([(150, 250), (490, 250), (592, SH + 4), (48, SH + 4)], pave, shade='flat')
    for i in range(6): y = 256 + i * i * 4 + i * 4; c.seg(150 - i * 13, y, 490 + i * 13, y, mix(pave, INK, .3)); c.seg(150 - i * 13, y + 1, 490 + i * 13, y + 1, mix(pave, '#ffffff', .15))
    for x in range(-3, 4): c.path([(320 + x * 50, 252), (320 + x * 80, SH)], mix(pave, INK, .3))
    if wet:
        r = random.Random(12)
        for _ in range(15): x, y, w = r.randrange(70, 570), r.randrange(280, SH - 8), r.randrange(16, 46); c.fill(ell(x, y, w, 5), '#7aa4d8', depth=2, line=False); c.seg(x - w * .5, y - 1, x + w * .2, y - 1, '#e0f0ff')
    bg.alpha_composite(c.image(False)); put(bg, 'command', 92, 238, .8, t=t); put(bg, 'bld_tower', 566, 236, .8, t=t); put(bg, 'diner', 320, 264, 1.1); glow(bg, 320, 84, 130, '#ff8ab0', 40); glow(bg, 320, 232, 60, '#ffd890', 50); [put(bg, 'lamp', x, 268, 1) for x in (164, 476)]
    if extra: extra(bg)
    h = (len(names) + 1) // 2; crowd(bg, names[:h], 306, 66, 574, t=t, jit=5, seed=2); crowd(bg, names[h:], 350, 40, 600, t=t, jit=4, seed=6); vign(bg, 80); done(bg, name)
YEAR = ['alien', 'kid', 'kettle', 'player', 'lia', 'chef', 'mechanic', 'ade', 'bot']
def years():
    D = ([(0, '#b85c40'), (.35, '#e09058'), (.6, '#f6c890'), (1, '#f8d8a8')], ('#c87850', '#a85838'), '#b0603a', (1, 1, 1))
    front(*D, YEAR, name='end_year'); front(*D, YEAR, extra=lambda bg: [put(bg, 'mars_flag', x, 272, 1.2) for x in (206, 446)], name='end_year_menu')
    def rack(bg):
        c = Px(40, 44); [(c.fill([limb([(9 + i * 7, 6), (8 + i * 7, 32)], 4)], k, depth=2), c.path(smooth([(9 + i * 7, 6), (11 + i * 7, 2), (13 + i * 7, 5)], False), DS)) for i, k in enumerate(('#e0584c', '#4a9ae0', '#ffc83a', '#5ab87a'))]; box(c, 2, 22, 38, 42, '#7f8ba6', 3, 5); put(bg, c.image(), 408, 270)
    front([(0, '#5478a8'), (.4, '#8cacc4'), (.6, '#d8ccb8'), (1, '#e0d4c0')], ('#a07c74', '#8a6456'), '#6f8a4a', (.96, .98, 1.02), YEAR, wet=True, extra=rack, name='end_year_rain')
    front([(0, '#2c3a60'), (.4, '#54689c'), (.6, '#8a94b0'), (1, '#98a0b8')], ('#6a6280', '#5c5068'), '#7a5450', (.86, .91, 1.02), ['miner', 'farmer', 'vil_mimi', 'kettle', 'kid', 'player', 'elder', 'lia', 'alien', 'vil_lulu', 'mechanic', 'ade', 'chef', 'vil_shi', 'officer', 'mira', 'traveler'], wet=True, name='end_rain', pave='#565c78')
def river():
    begin(46); bg = M.sky(SW, SH, [(0, '#4a80bc'), (.35, '#90bcd4'), (.55, '#f0d8b0'), (1, '#f0d8b0')], 14); bg.alpha_composite(M.mesa(SW, SH, 180, 88, '#c08468', 21, 70)); bg.alpha_composite(M.mesa(SW, SH, 204, 50, '#a4644a', 33, 80)); bg.alpha_composite(M.ground(SW, SH, 202, '#96603f', 3, 260)); c = Px(SW, SH)
    b = [(296, 202), (354, 202), (400, 236), (524, 290), (660, 352), (660, SH + 6), (10, SH + 6), (146, 300), (246, 240)]; m = c.fill(smooth(b, True, 4), '#3f94d4', depth=9); r = random.Random(3)
    for _ in range(110): y = r.randrange(212, SH - 4); k = (y - 200) / 160; x = r.randrange(int(290 - 170 * k), int(350 + 240 * k)); c.seg(x, y, x + 4 + 14 * k, y, r.choice(('#7ac8f4', '#2f78b8', '#c8f0ff')))
    bg.alpha_composite(c.image(False))
    for x, y, s in ((300, 312, .5), (378, 336, .56), (236, 356, .56)): glow(bg, x, y - 28, 46, '#a0fff0', 80); im = tint(spr('vil_hut_a', s), (.6, 1.05, 1.3)); a = np.array(im); a[..., 3] = a[..., 3] // 2; put(bg, Image.fromarray(a), x, y)
    c = Px(SW, SH)
    for _ in range(120):
        y = r.randrange(210, SH - 6); k = (y - 200) / 160; x = (284 - 175 * k - r.random() * 60) if r.random() < .5 else (366 + 190 * k + r.random() * 70); q = r.choice(('#5fb05a', '#7fd06a', '#469050')); c.fill([limb([(x, y), (x + r.choice((-1, 1)), y - 7)], 2.4, 1.4)], q, depth=1); c.dot(x, y - 8, '#ffe08a' if r.random() < .3 else '#b8f08a')
    bg.alpha_composite(c.image()); [put(bg, n, x, y, s) for n, x, y, s in (('vil_hut_b', 146, 240, .6), ('vil_hut_a', 66, 270, .8), ('vil_hut_a', 566, 256, .76), ('tree_b', 26, 330, .9), ('tree_a', 612, 316, .9))]; crowd(bg, ['elder', 'vil_mimi', 'vil_ayin'], 336, 72, 156, jit=3); crowd(bg, ['player', 'farmer', 'kid'], 318, 510, 606, jit=3); vign(bg, 60); done(bg, 'end_river')
def village():
    begin(56); bg = M.sky(SW, SH, [(0, '#0e1230'), (.6, '#1c2248'), (1, '#20264e')], 8); bg.alpha_composite(cave(('#161c40', '#1e2650', '#121838'), 7, 34)); bg.alpha_composite(M.ground(SW, SH, 200, '#2a3264', 7, 240)); put(bg, 'vil_heart', 320, 224, .92, t=(.42, .42, .56)); [put(bg, n, x, y, s, t=(.62, .64, .82)) for n, x, y, s in (('vil_hut_b', 212, 210, .74), ('vil_hut_a', 432, 210, .74), ('vil_hut_a', 90, 224, .94), ('vil_hut_b', 554, 224, .94))]
    for i in range(6): x, y = 66 + i * 102, 214 + (i % 2) * 28; glow(bg, x, y - 40, 52, '#ffc060', 70); put(bg, 'stormlamp_on', x, y + 8, .9)
    glow(bg, 320, 290, 120, '#ffc060', 70); put(bg, 'generator', 320, 312, 1.3); crowd(bg, ['kid', 'miner'], 318, 264, 216, jit=0); crowd(bg, ['officer', 'vil_mimi'], 318, 384, 430, jit=0); crowd(bg, ['mechanic', 'elder', 'vil_shi', 'player', 'farmer', 'vil_hui'], 352, 110, 530, t=(.92, .9, .98), jit=3); vign(bg, 120); done(bg, 'end_village')
def window():
    begin(40); bg = Image.new('RGBA', (SW, SH)); [bg.paste(T.panel(('#28304c', '#242b45')[(i + j) % 2], i + j, .15), (i * 48, j * 48)) for i in range(14) for j in range(9)]; o = M.sky(SW, SH, [(0, '#10142e'), (.5, '#2e2648'), (.62, '#6a3448'), (1, '#8a4a40')], 12); M.stars(o, 260, 190, 5); o.alpha_composite(M.mesa(SW, SH, 212, 66, '#5a303c', 13, 70)); o.alpha_composite(M.ground(SW, SH, 212, '#6a3a30', 4, 140)); w = (110, 22, 530, 234); c = Px(SW, SH); c.fill(rrect(w[0] - 12, w[1] - 12, w[2] + 12, w[3] + 12, 16), '#8f9ab4', depth=6); bg.alpha_composite(c.image()); bg.paste(o.crop(w), w[:2]); c = Px(SW, SH); box(c, 315, 18, 325, 236, '#8f9ab4', 1, 4); c.fill([(130, 22), (190, 22), (120, 120), (110, 120), (110, 60)], '#8a86b0', shade='flat', line=False) if 0 else None; box(c, 62, 242, 578, 266, WOOD, 3, 6); [c.seg(x, 252, x + 40, 252, '#8a5434') for x in range(76, 560, 70)]; c.fill(rrect(-4, 268, SW + 4, SH + 4), '#2c3452', shade='flat', line=False); c.fill(rrect(-4, 266, SW + 4, 272), '#1c2238', shade='flat', line=False); bg.alpha_composite(c.image(False)); glow(bg, 260, 210, 110, '#ffb060', 70)
    [put(bg, n, x, 248, 1.4) for n, x in (('probe_1', 166), ('probe_2', 240), ('probe_3', 308), ('probe_0', 380))]; put(bg, 'kettle', 474, 366, 1.8); put(bg, 'mash', 548, 247, 1.2); vign(bg, 110); done(bg, 'end_window')
def vote():
    begin(56); bg = M.sky(SW, SH, [(0, '#d87c54'), (.4, '#f0b080'), (.6, '#f8dcb0'), (1, '#f8dcb0')], 12); bg.alpha_composite(M.mesa(SW, SH, 172, 74, '#cc8458', 44, 70)); bg.alpha_composite(M.mesa(SW, SH, 192, 44, '#b06a46', 17, 80)); [bg.paste(T.panel('#7a7a90', i * 3 + j, .2), (i * 48, 198 + j * 48)) for i in range(14) for j in range(5)]; put(bg, 'command', 320, 232, 1.05); put(bg, 'dome', 116, 232, 1); put(bg, 'dome', 532, 232, 1); [put(bg, 'mars_flag', x, 240, 1.3) for x in (206, 434)]
    crowd(bg, ['bot', 'scientist', 'ade', 'mechanic', 'mira', 'traveler', 'gray', 'vil_ayin', 'vil_hui', 'vil_shi'], 280, 46, 594, jit=4); r = random.Random(6); c = Px(SW, SH)
    for i in range(16): x = 44 + i * 37 + r.randrange(-6, 7); y = 194 + r.randrange(0, 12); c.fill([limb([(x, y + 2), (x, y + 14)], 2.4)], WOOD, depth=1); c.fill(ell(x, y - 4, 5.4, 6.4), '#fff4dc', depth=5)
    bg.alpha_composite(c.image()); crowd(bg, ['kid', 'farmer', 'miner', 'chef', 'lia', 'player', 'officer', 'elder', 'alien', 'vil_mimi', 'kettle'], 344, 34, 606, jit=5, seed=8); vign(bg, 60); done(bg, 'end_vote')
def passport():
    begin(0); w = T.planks('#7a4e3a'); bg = Image.new('RGBA', (SW, SH)); [bg.paste(w, (i * 48, j * 48)) for i in range(14) for j in range(8)]; c = Px(SW, SH); box(c, 52, 14, 296, 262, '#28406e', 10, 6); c.fill(c.mask(rrect(59, 21, 289, 255, 8)) & ~c.mask(rrect(61.6, 23.6, 286.4, 252.4, 7)), '#e8c060', shade='flat', line=False); c.fill(ell(174, 92, 50), '#e8743a', depth=34); [c.fill(ell(x, y, a, a * .7), '#c0542c', depth=3, line=False) for x, y, a in ((206, 78, 7), (148, 118, 9), (200, 116, 5))]; c.fill([limb([(174, 74), (174, 128)], 7)], '#fff0c8', depth=3); c.fill(ell(174, 66, 12, 15), '#fff0c8', depth=8); c.text(174, 172, '火星護照', 33, '#f0cc80'); c.text(174, 208, 'MARS PASSPORT', 22, '#c8a860')
    L = lambda p, k: c.fill([limb(p, 3.4, 3.4, False)], k, depth=1, line=False); L([(84, 50), (98, 36)], '#7fd0ff'); ring(c, 252, 44, 9, 9, 3, '#ff9ac0', line=False); L([(78, 230), (98, 238), (114, 228)], '#8fe08a')      # 小豆的塗鴉
    box(c, 312, 14, 600, 262, '#f6ecd4', 8, 5); c.fill(rrect(313, 15, 322, 261), '#dccfa8', shade='cyl', line=False); [c.seg(328, y, 592, y, '#e8dcbc') for y in range(28, 258, 14)]; box(c, 332, 30, 436, 134, '#b8a47c', 2, 3)
    bg.alpha_composite(c.image()); bg.alpha_composite(PO.p_you(), (336, 34)); im = bg; f = lambda s: ImageFont.truetype(os.path.join(RES, 'Fonts', 'Cubic11.ttf'), s); K = (74, 58, 52, 255); lay = Image.new('RGBA', (SW // 2, SH // 2)); d = ImageDraw.Draw(lay); d.fontmode = '1'      # 字先用一半大小寫，再放大成粗像素
    [d.text((x // 2, y // 2), t, font=f(s), fill=q) for x, y, t, s, q in ((450, 34, '編號 0001', 11, (176, 64, 48, 255)), (450, 68, '姓名 主廚', 11, K), (450, 102, '國籍 火星', 11, K), (338, 132, "職業 主廚", 22, K), (338, 194, '居住地　赤岩', 11, K), (338, 224, '請準時開飯', 11, K))]
    im.alpha_composite(lay.resize((SW, SH), 0)); s = Image.new('RGBA', (60, 60)); q = ImageDraw.Draw(s); q.fontmode = '1'; R = (192, 64, 48, 255); q.ellipse((5, 5, 54, 54), outline=R, width=2); q.text((30, 23), '赤岩', font=f(11), fill=R, anchor='mm'); q.text((30, 37), '殖民地', font=f(11), fill=R, anchor='mm'); s = s.resize((120, 120), 0); paste(im, s, 484, 152); vign(im, 80); done(im, 'end_passport')
def cradle():
    begin(0); bg = M.sky(SW, SH, [(0, '#1e1234'), (.6, '#442858'), (1, '#2c183e')], 10); glow(bg, 320, 130, 240, '#ffb0e0', 56, 6); c = Px(SW, SH); B = '#6a7ab0'; c.fill(ell(320, 264, 262, 26), '#1e1230', shade='flat', line=False)
    for x in (170, 470): c.fill([limb(smooth([(x - 66, 236), (x - 36, 262), (x, 270), (x + 36, 262), (x + 66, 236)], False), 13, 13, False)], '#46548a', depth=6)
    c.fill(smooth([(112, 92), (124, 56), (180, 36), (320, 28), (460, 36), (516, 56), (528, 92)], True, 6), '#e8a8cc', depth=20); [c.fill([limb(smooth([(x, 48 + abs(x - 320) * .06), (x + 8, 70), (x + 4, 88)], False), 4, 2)], '#d088b4', depth=2, line=False) for x in range(160, 500, 38)]; box(c, 84, 82, 556, 238, B, 16, 13); box(c, 84, 80, 556, 98, '#8a9ad0', 7, 6); box(c, 104, 108, 536, 220, '#5a6aa0', 9, 4); crystals(c, 62, ((74, 6, 28, -4), (96, 6, 26, 4), (85, 8, 44, 0)), '#6ae0d0'); crystals(c, 62, ((545, 6, 28, -4), (567, 6, 26, 4), (556, 8, 44, 0)), '#6ae0d0'); [box(c, x - 17, 58, x + 17, 244, B, 7, 8) for x in (84, 556)]; [c.fill(star(x, 84, 7, 2.6, 4), '#a8f4e4', depth=2) for x in (84, 556)]
    [c.text(320, y, t, 22, '#dce8ff', '#2f3a5c') for t, y in (('阿光　石伯　灰灰　星禾', 134), ('露露　阿音　小火　咕嚕', 164))]; c.fill(rrect(264, 203, 376, 206), '#8a9ad0', depth=1, line=False)      # 空著的那一格
    bg.alpha_composite(c.image()); vign(bg, 120); done(bg, 'end_cradle')
def dawn():
    """火星的藍色日出，三格。遠山故意留一條淡邊，天還黑的時候也看得出輪廓。"""
    S = (([(0, '#0a0e22'), (.6, '#181a34'), (1, '#2a2238')], '#26202e', '#1c1824', '#2c2430', (.42, .42, .56)), ([(0, '#3a2438'), (.45, '#8a4a40'), (.62, '#d0804c'), (1, '#e8a060')], '#6a3a34', '#4a2826', '#5a322a', (.72, .6, .62)), ([(0, '#c89070'), (.16, '#d8ac90'), (.3, '#a8c0d4'), (.42, '#6ab4ec'), (.6, '#b8e0f8'), (1, '#c8e4f8')], '#a86850', '#8a4c38', '#7a4430', (1, .96, .96)))
    for i, (st, m1, m2, g, t) in enumerate(S):
        begin(46); bg = M.sky(SW, SH, st, 16)
        if i == 0: M.stars(bg, 260, 170, 5)
        if i == 2: glow(bg, 392, 130, 210, '#7ac8ff', 120, 7); glow(bg, 392, 130, 62, '#e8f8ff', 170, 4); c = Px(SW, SH); c.fill(ell(392, 130, 15), '#ffffff', shade='flat', line=False); bg.alpha_composite(c.image(False))
        if i == 1: glow(bg, 420, 210, 190, '#ffb060', 90, 6)
        bg.alpha_composite(M.mesa(SW, SH, 206, 62, m1, 41, 70)); bg.alpha_composite(M.mesa(SW, SH, 224, 34, m2, 23, 80)); bg.alpha_composite(M.ground(SW, SH, 222, g, 5, 260)); c = Px(SW, SH); c.fill(smooth([(192, 262), (212, 234), (300, 228), (396, 236), (412, 262)], True, 4), mix(g, '#ffffff', .12), depth=9); bg.alpha_composite(tint(c.image(), t) if i < 2 else c.image()); put(bg, 'player_up', 258, 246, 1, t=t); put(bg, 'kettle', 328, 246, 1, t=t); vign(bg, 90); done(bg, 'end_dawn_%d' % i)
def build(): dinner(); heart(False); heart(True); years(); river(); village(); window(); vote(); passport(); cradle(); dawn()
if __name__ == '__main__': build()

# ================================================================ v0.81 開場：登陸
def lander(c, fire=False, open_=False):
    """登陸艇：130×150，圓頂艙、四隻腳、鍋鏟天線。"""
    if fire: [c.fill([(65 + s - w, 120), (65 + s + w, 120), (65 + s, 120 + h)], k, shade='flat', line=False) for s in (-20, 20) for w, h, k in ((11, 62, '#ff7a3a'), (7.5, 46, '#ffc04a'), (4, 28, '#fff4c8'))]
    for x, k in ((22, -1), (108, 1)): c.fill([limb([(x, 92), (x + k * 16, 132)], 6, 4)], '#7f8ba6', depth=3); c.fill(rrect(x + k * 16 - 12, 130, x + k * 16 + 12, 137, 3), '#5c667e', depth=3)
    for s in (-20, 20): c.fill([(65 + s - 9, 108), (65 + s + 9, 108), (65 + s + 13, 122), (65 + s - 13, 122)], '#4a5270', depth=4)
    c.fill([(20, 76), (110, 76), (102, 110), (28, 110)], '#d8703c', depth=12); c.fill(smooth([(16, 78), (24, 40), (48, 16), (82, 16), (106, 40), (114, 78)], True, 6), '#e8edf6', depth=20); c.fill(rrect(12, 74, 118, 84, 4), '#8f9ab4', depth=4)
    c.fill(rrect(12, 90, 118, 94), '#e8c060', shade='flat', line=False, clip=[(20, 76), (110, 76), (102, 110), (28, 110)])
    if open_: c.fill(rrect(47, 38, 83, 108, 9), '#5c667e', depth=4); c.fill(rrect(51, 42, 79, 106, 7), '#ffdc90', depth=5); c.fill([(48, 106), (82, 106), (96, 146), (34, 146)], '#8f9ab4', depth=4); [c.seg(47 - i * 3, 112 + i * 9, 83 + i * 3, 112 + i * 9, '#5c667e') for i in range(4)]
    else: c.fill(ell(65, 52, 19), '#5c667e', depth=4); c.fill(ell(65, 52, 14.5), '#5ac8f0', depth=7); c.fill([(56, 48), (62, 42), (67, 42), (57, 54)], '#e0fbff', shade='flat', line=False)
    [c.fill(ell(x, 62, 5), '#5ac8f0', depth=2) for x in (31, 99)]; c.fill([limb([(82, 20), (92, -4)], 2.4)], '#8f9ab4', depth=1); c.fill(ell(93, -8, 5), '#d8403c', depth=3)
def _ld(s, **k): c = Px(math.ceil(146 * s), math.ceil(200 * s) // 2 * 2, s, 8, 16); lander(c, **k); return c.image()
def space():
    begin(0); bg = M.sky(SW, SH, [(0, '#05060f'), (.6, '#0b1026'), (1, '#131a38')], 8); M.stars(bg, 420, 356, 12); glow(bg, 470, 250, 330, '#ff8a4a', 70, 7); c = Px(SW, SH); P_ = ell(480, 270, 196); c.fill(P_, '#c8663a', depth=120, line=False)
    r = random.Random(5)
    for y, h, k in ((120, 12, '#d87c4a'), (170, 22, '#b4552f'), (222, 14, '#e08c58'), (262, 26, '#a84c2a'), (318, 16, '#d87c4a')): c.fill(smooth([(270, y + 6), (360, y - h * .4), (470, y + h * .3), (590, y - h * .5), (690, y + 4), (690, y + h), (560, y + h * 1.3), (430, y + h * .7), (270, y + h * 1.2)], True, 5), k, shade='flat', line=False, clip=P_)
    c.fill([(400, 236), (440, 228), (500, 240), (566, 232), (572, 238), (500, 250), (440, 240)], '#7c3220', shade='flat', line=False, clip=P_)
    for _ in range(26): x, y, s = r.randrange(310, 650), r.randrange(90, 356), r.randrange(4, 13); c.fill(ell(x, y, s, s * .7), '#a04a2a', depth=4, line=False, clip=P_); c.fill(ell(x + 1, y + 1, s * .66, s * .44), '#c06038', shade='flat', line=False, clip=P_)
    c.fill(ell(470, 92, 58, 13), '#fff0e4', depth=5, line=False, clip=P_); c.fill(ell(120, 78, 10), '#a89aa0', depth=6); bg.alpha_composite(c.image(False)); c = Px(SW, SH); c.fill(ell(60, 300, 4), '#7ab8ff', shade='flat', line=False); bg.alpha_composite(c.image(False)); glow(bg, 60, 300, 24, '#7ab8ff', 90)
    im = _ld(.62).rotate(90, expand=True, resample=0); im = _ld(.62); [glow(bg, 214 - i * 26, 198 - i * 3, 34 - i * 6, '#ffb060', 80 - i * 14) for i in range(4)]; q = Px(SW, SH); q.fill([(206, 188), (206, 208), (120, 194)], '#ffb04a', shade='flat', line=False); q.fill([(206, 193), (206, 204), (158, 197)], '#fff4c8', shade='flat', line=False); bg.alpha_composite(q.image(False)); paste(bg, im.rotate(-90, expand=True, resample=0), 190, 152); vign(bg, 90); done(bg, 'land_space')
def fall():
    begin(56); bg = M.sky(SW, SH, [(0, '#5a2c4a'), (.3, '#b8584a'), (.6, '#e89a5c'), (1, '#f8d890')], 16); M.stars(bg, 60, 70, 4); bg.alpha_composite(M.mesa(SW, SH, 262, 96, '#d08050', 13, 80)); bg.alpha_composite(M.mesa(SW, SH, 292, 66, '#b05e3c', 27, 90)); bg.alpha_composite(M.ground(SW, SH, 296, '#8e4630', 6, 260)); glow(bg, 330, 306, 150, '#ffc070', 110, 6); c = Px(SW, SH); r = random.Random(3)
    for _ in range(46): a = r.uniform(-1, 1); x = 330 + a * 210; s = r.uniform(8, 20) * (1.2 - abs(a) * .5); c.fill(ell(x, 306 - r.random() * 14 * (1 - abs(a)), s, s * .55), r.choice(('#d89a70', '#c4845c', '#e8b488')), depth=5, line=False)
    bg.alpha_composite(c.image(False)); [glow(bg, x, 250, 60, '#ffb050', 120) for x in (302, 358)]; paste(bg, _ld(1.35, fire=True), 330 - 98, 40); c = Px(SW, SH)
    for _ in range(40): x, y = r.randrange(0, SW), r.randrange(0, 280); c.seg(x, y, x, y - r.randrange(6, 20), '#ffe0b0')
    bg.alpha_composite(c.image(False)); vign(bg, 80); done(bg, 'land_fall')
def hatch():
    begin(84); D = [(0, '#b85c40'), (.35, '#e09058'), (.6, '#f6c890'), (1, '#f8d8a8')]; bg = M.sky(SW, SH, D, 14); bg.alpha_composite(M.mesa(SW, SH, 196, 86, '#c87850', 5, 70)); bg.alpha_composite(M.mesa(SW, SH, 216, 50, '#a85838', 8, 80)); bg.alpha_composite(M.ground(SW, SH, 222, '#b0603a', 1, 260)); put(bg, 'dome', 566, 246, .8); put(bg, 'scaffold', 440, 256, 1.5); [put(bg, 'solar', x, 250, .9) for x in (350, 392)]; put(bg, 'crate', 500, 266, 1); put(bg, 'mars_flag', 38, 292, 1.2)
    [put(bg, 'drone', x, y, 1) for x, y in ((420, 150), (512, 176), (300, 120))]; paste(bg, _ld(1.3, open_=True), 60, 58); glow(bg, 154, 170, 60, '#ffdc90', 60); [shadow(bg, x, y, 18) for x, y in ((232, 280), (286, 284))]; put(bg, 'player', 232, 280, 1.15); put(bg, 'kettle', 286, 284, 1.05); vign(bg, 60); done(bg, 'land_hatch')
def wild():
    """還沒有餐館的時候用的背景：同一片峽谷，只有登陸艇。"""
    begin(0); bg = M.sky(SW, SH, [(0, '#5a2c4a'), (.25, '#a84a48'), (.5, '#e0804c'), (.7, '#f6b868'), (1, '#f8d890')], 18); M.stars(bg, 60, 80, 4); bg.alpha_composite(M.mesa(SW, SH, 206, 90, '#d8785a', 31, 70)); bg.alpha_composite(M.mesa(SW, SH, 228, 86, '#b8543e', 8, 84)); bg.alpha_composite(M.ground(SW, SH, 254, '#7a3028', 3, 320)); paste(bg, _ld(1.1), 60, 108); put(bg, 'mars_flag', 236, 292, 1.3); put(bg, 'crate', 270, 296, 1); done(bg, 'canyon_wild')
def landing(): space(); fall(); hatch(); wild()
_b81 = build
def build(): _b81(); landing()
