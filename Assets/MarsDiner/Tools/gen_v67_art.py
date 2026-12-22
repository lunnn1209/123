"""v0.67 晶語族村落的暫代圖（洞窟地磚、光井、符文石碑、心晶、小屋、交換攤、村民、長老）。
之後可以交給 Gemini 重畫：同檔名、同尺寸蓋過去就會生效。畫在 1/2 解析度再放大 2 倍，維持像素感。"""
import os, math, random, colorsys
from PIL import Image, ImageDraw, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__))
W = os.path.join(HERE, '..', 'Resources', 'World')
A = os.path.join(HERE, '..', 'Resources', 'Art')
def hx(s, a=255): s = s.lstrip('#'); return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)
def mix(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3)) + (255,)
def save(im, rel, k=2):
    p = os.path.join(W, rel + '.png'); os.makedirs(os.path.dirname(p), exist_ok=True)
    im.resize((im.width * k, im.height * k), Image.NEAREST).save(p)
def new(w, h): return Image.new('RGBA', (w, h), (0, 0, 0, 0))
OUT = hx('#0b0e1c')

def outline(im, c=OUT):
    """外圍描一圈深色邊。"""
    o = im.copy(); s = im.load(); d = o.load()
    for y in range(im.height):
        for x in range(im.width):
            if s[x, y][3] > 0: continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < im.width and 0 <= ny < im.height and s[nx, ny][3] > 128: d[x, y] = c; break
    return o

# ---------------------------------------------------------------- 地磚（24×24 → 48×48）
def floor(seed, base, hi, lo, cracks=2):
    r = random.Random(seed); im = Image.new('RGBA', (24, 24), base); px = im.load()
    for _ in range(26):
        x, y = r.randrange(24), r.randrange(24); c = hi if r.random() < .45 else lo
        for dx in range(r.choice((1, 2, 3))): px[(x + dx) % 24, y] = c
    for _ in range(cracks):
        x, y = r.randrange(3, 20), r.randrange(3, 20)
        for _ in range(r.randrange(3, 7)):
            px[x % 24, y % 24] = lo; x += r.choice((-1, 0, 1)); y += r.choice((0, 1))
    return im
FB, FH, FL = hx('#3a4468'), hx('#46527a'), hx('#2f3856')
for i in range(4): save(floor(10 + i, FB, FH, FL, 1 + i % 3), 'Tiles/vil_floor_%d' % i)
PB, PH, PL = hx('#5a6a94'), hx('#6d80ac'), hx('#46547a')
for i in range(2):
    im = floor(30 + i, PB, PH, PL, 0); d = ImageDraw.Draw(im)
    # 六角石板的縫
    for (x0, y0, x1, y1) in (((0, 0, 23, 0), (0, 12, 23, 12), (6, 0, 6, 12), (17, 12, 17, 23)) if i == 0 else ((0, 0, 23, 0), (0, 12, 23, 12), (15, 0, 15, 12), (8, 12, 8, 23))):
        d.line((x0, y0, x1, y1), fill=PL)
        d.line((x0, y0 + 1, x1, y1 + 1) if y0 == y1 else (x0 + 1, y0, x1 + 1, y1), fill=PH)
    save(im, 'Tiles/vil_path_%d' % i)
TB, TH, TL = hx('#151a30'), hx('#1c2340'), hx('#0f1324')
for i in range(2): save(floor(50 + i, TB, TH, TL, 2), 'Tiles/vil_top_%d' % i)
# 牆面（地板上方那一格）：直立岩柱＋發光礦脈
for i in range(3):
    r = random.Random(70 + i); im = Image.new('RGBA', (24, 24), hx('#2a3154')); d = ImageDraw.Draw(im); x = 0
    while x < 24:
        w = r.randrange(3, 7); c = mix(hx('#2a3154'), hx('#47528a'), r.random())
        d.rectangle((x, 0, x + w - 1, 23), fill=c); d.line((x, 0, x, 23), fill=mix(c, hx('#ffffff'), .12)); d.line((x + w - 1, 0, x + w - 1, 23), fill=hx('#1a2040')); x += w
    d.rectangle((0, 0, 23, 2), fill=hx('#5a68a4')); d.line((0, 3, 23, 3), fill=hx('#1a2040'))
    d.rectangle((0, 21, 23, 23), fill=hx('#1a2040'))
    if i > 0:
        x, y = r.randrange(4, 19), 6
        for _ in range(12):
            im.putpixel((max(0, min(23, x)), y), hx('#7ff5e0')); y += 1; x += r.choice((-1, 0, 1))
    save(im, 'Tiles/vil_face_%d' % i)

# ---------------------------------------------------------------- 結晶
def crystal(d, cx, by, w, h, c, lean=0):
    """一根六角柱結晶：左亮右暗。"""
    hw = w / 2; tip = (cx + lean, by - h); sh = by - h + w * .9
    L, M, R = mix(c, (255, 255, 255), .45), c, mix(c, (10, 12, 40), .42)
    d.polygon([(cx - hw, by), (cx - hw + lean * .6, sh), tip, (cx - hw * .2 + lean * .6, sh + w * .25), (cx - hw * .2, by)], fill=L)
    d.polygon([(cx - hw * .2, by), (cx - hw * .2 + lean * .6, sh + w * .25), tip, (cx + hw * .45 + lean * .6, sh + w * .2), (cx + hw * .45, by)], fill=M)
    d.polygon([(cx + hw * .45, by), (cx + hw * .45 + lean * .6, sh + w * .2), tip, (cx + hw + lean * .6, sh), (cx + hw, by)], fill=R)
def rock(d, x0, y0, x1, y1, c=hx('#39426a')):
    d.ellipse((x0, y0, x1, y1), fill=mix(c, (0, 0, 0), .35)); d.ellipse((x0 + 1, y0, x1 - 1, y1 - 3), fill=c); d.ellipse((x0 + 3, y0 + 1, x1 - 6, y0 + (y1 - y0) * .5), fill=mix(c, (255, 255, 255), .15))
CY, PK, VI, AM = hx('#5fe8d4'), hx('#ff8fc0'), hx('#a98bff'), hx('#ffc46a')

im = new(24, 28); d = ImageDraw.Draw(im); rock(d, 1, 20, 22, 27)
crystal(d, 7, 24, 5, 13, CY, -2); crystal(d, 17, 24, 5, 11, CY, 2); crystal(d, 12, 25, 6, 21, CY); save(outline(im), 'Objects/vil_crystal_a')
im = new(28, 24); d = ImageDraw.Draw(im); rock(d, 1, 16, 26, 23)
crystal(d, 6, 20, 4, 9, VI, -2); crystal(d, 21, 20, 5, 12, VI, 2); crystal(d, 13, 21, 6, 17, VI, -1); save(outline(im), 'Objects/vil_crystal_b')

# 心晶（廣場中央）
im = new(64, 88); d = ImageDraw.Draw(im)
d.ellipse((4, 70, 59, 86), fill=hx('#232a48')); d.ellipse((7, 68, 56, 82), fill=hx('#4a5686')); d.ellipse((12, 69, 51, 79), fill=hx('#5d6ba0'))
for x, w, h, l in ((14, 7, 24, -4), (50, 7, 22, 4), (21, 9, 38, -3), (43, 9, 36, 3)): crystal(d, x, 77, w, h, PK, l)
crystal(d, 32, 79, 17, 72, PK)
for x, y in ((28, 40), (30, 30), (29, 55)): d.rectangle((x, y, x + 1, y + 5), fill=hx('#ffe6f2'))
save(outline(im), 'Objects/vil_heart')

# 光井：暗／亮
def well(on):
    im = new(48, 52); d = ImageDraw.Draw(im)
    st, sh, hi = hx('#59659a'), hx('#2c3458'), hx('#8492c8')
    d.ellipse((2, 24, 45, 50), fill=sh); d.ellipse((2, 18, 45, 44), fill=st); d.ellipse((4, 18, 43, 41), fill=hi); d.ellipse((7, 21, 40, 39), fill=st)
    d.ellipse((9, 22, 38, 38), fill=hx('#bafff0') if on else hx('#0d1122'))
    if on:
        d.ellipse((13, 25, 34, 36), fill=hx('#eafffa')); beam = new(48, 52); px = beam.load()
        for y in range(0, 31):
            for x in range(48):
                k = abs(x - 23.5) / (7 + y * .17)
                if k < 1: px[x, y] = (150, 255, 226, int((1 - k * k) * (40 + y * 6)))
        im.alpha_composite(beam); d = ImageDraw.Draw(im)
    else: d.arc((10, 23, 37, 37), 180, 360, fill=hx('#1c2340'))
    for k in range(7):
        a = math.pi * (k + .5) / 7; x, y = 23.5 + math.cos(a) * 20.5, 33 + math.sin(a) * 12.5
        d.rectangle((x - 1, y - 1, x + 1, y + 3), fill=CY if on else hx('#39426a'))
    return im
save(well(False), 'Objects/vil_well_off'); save(well(True), 'Objects/vil_well_on')

# 符文石碑：暗／亮（0 光、1 水、2 心）
GL = [((4, 0, 4, 8), (0, 3, 1, 5), (8, 3, 7, 5), (0, 8, 4, 5), (8, 8, 4, 5)), ((0, 1, 3, 3), (3, 3, 6, 1), (6, 1, 8, 2), (0, 5, 3, 7), (3, 7, 6, 5), (6, 5, 8, 6)), ((4, 8, 0, 4), (0, 4, 1, 1), (1, 1, 4, 3), (4, 3, 7, 1), (7, 1, 8, 4), (8, 4, 4, 8))]
for i in range(3):
    for on in (0, 1):
        im = new(24, 38); d = ImageDraw.Draw(im); c = hx('#4d588a')
        d.polygon([(3, 35), (4, 9), (9, 2), (16, 1), (20, 8), (21, 35)], fill=c); d.polygon([(3, 35), (4, 9), (9, 2), (8, 35)], fill=mix(c, (255, 255, 255), .16)); d.polygon([(18, 35), (17, 5), (20, 8), (21, 35)], fill=mix(c, (0, 0, 0), .35))
        d.rectangle((1, 33, 22, 37), fill=hx('#323b62')); d.line((1, 33, 22, 33), fill=hx('#6a78b4'))
        for x0, y0, x1, y1 in GL[i]: d.line((8 + x0, 12 + y0, 8 + x1, 12 + y1), fill=hx('#b6fff0') if on else hx('#2a3258'))
        save(outline(im), 'Objects/vil_stele_%d_%s' % (i, 'on' if on else 'off'))
for i in range(3): # 介面用的大符文
    im = new(32, 32); d = ImageDraw.Draw(im)
    for x0, y0, x1, y1 in GL[i]: d.line((4 + x0 * 3, 4 + y0 * 3, 4 + x1 * 3, 4 + y1 * 3), fill=(255, 255, 255, 255), width=2)
    im.resize((128, 128), Image.NEAREST).save(os.path.join(A, 'rune_%d.png' % i))

im = Image.new('RGBA', (512, 512), (0, 0, 0, 0)); ImageDraw.Draw(im).ellipse((14, 14, 497, 497), outline=(255, 255, 255, 255), width=28)
im.resize((128, 128), Image.LANCZOS).save(os.path.join(A, 'rune_ring.png'))

# 結晶小屋
def hut(c, roof, seed):
    im = new(72, 68); d = ImageDraw.Draw(im); r = random.Random(seed)
    d.ellipse((4, 54, 67, 67), fill=hx('#1c2340')); d.ellipse((6, 18, 65, 78), fill=mix(c, (0, 0, 0), .3)); d.rectangle((0, 63, 71, 67), fill=(0, 0, 0, 0))
    d.pieslice((6, 18, 63, 76), 180, 360, fill=c); d.rectangle((6, 46, 63, 62), fill=c); d.rectangle((52, 44, 63, 62), fill=mix(c, (0, 0, 0), .25))
    d.pieslice((10, 21, 46, 62), 180, 270, fill=mix(c, (255, 255, 255), .1))
    for y in (34, 45, 54): d.line((8, y, 61, y), fill=mix(c, (0, 0, 0), .18))
    for k in range(9): x, y = r.randrange(10, 60), r.randrange(28, 60); d.rectangle((x, y, x + 3, y + 1), fill=mix(c, (0, 0, 0), .15))
    for x, w, h, l in ((17, 7, 18, -5), (55, 7, 16, 5), (26, 9, 24, -3), (46, 9, 22, 3), (36, 11, 30, 0)): crystal(d, x, 30 + abs(x - 36) * .35, w, h, roof, l)
    d.ellipse((26, 36, 45, 64), fill=OUT); d.rectangle((26, 50, 45, 62), fill=OUT); d.ellipse((28, 38, 43, 62), fill=hx('#ffd98a')); d.rectangle((28, 50, 43, 62), fill=hx('#ffc46a')); d.rectangle((35, 40, 36, 62), fill=hx('#b0703a'))
    d.ellipse((12, 42, 21, 51), fill=OUT); d.ellipse((13, 43, 20, 50), fill=hx('#ffd98a')); d.ellipse((50, 42, 59, 51), fill=OUT); d.ellipse((51, 43, 58, 50), fill=hx('#ffd98a'))
    return outline(im)
save(hut(hx('#6a6fae'), VI, 1), 'Objects/vil_hut_a'); save(hut(hx('#4f7f9c'), CY, 2), 'Objects/vil_hut_b')

# 交換攤：石桌、結晶柱、布棚
im = new(60, 54); d = ImageDraw.Draw(im)
for x in (5, 53): crystal(d, x, 50, 5, 40, VI)
d.polygon([(2, 14), (8, 4), (52, 4), (58, 14)], fill=hx('#c86a9a'))
for k in range(4): d.polygon([(2 + k * 14, 14), (8 + k * 11, 4), (13.5 + k * 11, 4), (9 + k * 14, 14)], fill=hx('#f2b6d0'))
for k in range(8): d.pieslice((2 + k * 7, 10, 9 + k * 7, 18), 0, 180, fill=hx('#f2b6d0') if k % 2 == 0 else hx('#c86a9a'))
d.rectangle((6, 34, 53, 50), fill=hx('#4a5686')); d.rectangle((4, 30, 55, 35), fill=hx('#7482ba')); d.line((4, 30, 55, 30), fill=hx('#98a6dc')); d.rectangle((6, 48, 53, 50), fill=hx('#2c3458'))
for x, c in ((10, CY), (18, AM), (26, hx('#ff7a5a')), (34, hx('#c896ff')), (43, hx('#9ad07a'))): d.ellipse((x, 25, x + 6, 31), fill=c); d.point((x + 2, 27), fill=(255, 255, 255, 255))
for x in (14, 29, 44): d.line((x - 3, 42, x + 3, 42), fill=CY); d.line((x, 39, x, 45), fill=CY)
save(outline(im), 'Objects/vil_stall')

# 發光蘑菇
for n, c in (('a', hx('#6fe0c8')), ('b', hx('#d08aff'))):
    im = new(30, 32); d = ImageDraw.Draw(im)
    for x, y, w, h in ((8, 30, 12, 13), (21, 30, 14, 24)):
        d.rectangle((x - 1, y - h + 4, x + 1, y), fill=hx('#dfe6f2')); d.line((x + 1, y - h + 4, x + 1, y), fill=hx('#9aa6c2'))
        d.pieslice((x - w / 2, y - h - 1, x + w / 2, y - h + 12), 180, 360, fill=c); d.pieslice((x - w / 2 + 1, y - h, x, y - h + 9), 180, 300, fill=mix(c, (255, 255, 255), .4))
        d.point((x + 2, y - h + 2), fill=(255, 255, 255, 255)); d.point((x - 2, y - h + 4), fill=(255, 255, 255, 255))
    save(outline(im), 'Objects/vil_mushroom_' + n)

# 地表密道入口／村子的出口拱門
def arch(inner):
    im = new(56, 56); d = ImageDraw.Draw(im)
    rock(d, 1, 14, 54, 66, hx('#7a4636') if inner == 0 else hx('#3b4570')); d.rectangle((0, 55, 55, 55), fill=(0, 0, 0, 0))
    d.ellipse((14, 20, 41, 60), fill=OUT); d.rectangle((14, 40, 41, 55), fill=OUT); d.ellipse((17, 24, 38, 60), fill=hx('#1c4a52')); d.rectangle((17, 40, 38, 55), fill=hx('#1c4a52')); d.ellipse((21, 32, 34, 62), fill=hx('#4fc8b8'))
    d.rectangle((21, 46, 34, 55), fill=hx('#4fc8b8'))
    for x, w, h, l in ((9, 6, 16, -3), (47, 6, 18, 3), (16, 6, 11, -3), (41, 6, 12, 3)): crystal(d, x, 54, w, h, CY, l)
    crystal(d, 28, 21, 7, 17, CY); crystal(d, 21, 23, 5, 11, CY, -3); crystal(d, 35, 23, 5, 11, CY, 3)
    return outline(im)
save(arch(0), 'Objects/vil_passage')

# 柔光（白色圓形，程式上色）
im = new(96, 96); px = im.load()
for y in range(96):
    for x in range(96):
        k = max(0, 1 - math.hypot(x - 47.5, y - 47.5) / 47.5); px[x, y] = (255, 255, 255, int(255 * k * k * .75))
save(im, 'Objects/vil_glow')

# ---------------------------------------------------------------- 村民（用咕嚕的圖換膚色、衣服色；之後給 Gemini 重畫）
def no_noodles(im):
    """拿掉碗、麵、筷子（村民還沒吃過地表的菜）：碗麵用旁邊的顏色補，伸出去的筷子變透明。"""
    import cv2, numpy as np
    a = np.array(im); hsv = cv2.cvtColor(a[..., :3], cv2.COLOR_RGB2HSV).astype(int); h, s, v = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    big = im.width > 60; yy, xx = np.mgrid[0:im.height, 0:im.width]
    warm = (h < 28) & (s > 35) & (v > 60) | ((h > 172) & (s > 60)); pale = (s < 60) & (v > 120)
    if big:
        zone = (yy >= 74) & (xx > 44); warm = warm | ((h < 34) & (s > 25)); m = zone & (warm | pale); hole = m & (xx > 66)
    else: zone = (yy >= 25) & (yy < 50) & (xx > 9) & (xx < 36); m = zone & (warm | pale); hole = (yy >= 22) & (yy < 34) & (xx >= 31) & (warm | pale)
    m = m | hole; m = cv2.dilate(m.astype('uint8'), np.ones((2, 2), 'uint8')) & (zone | hole).astype('uint8')
    m[a[..., 3] == 0] = 0
    ok = (m == 0) & (a[..., 3] > 0) & (v > 45)
    # 用最近的「好」像素補（保持像素感，不會糊）
    _, lab = cv2.distanceTransformWithLabels((~ok).astype('uint8'), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    src = np.zeros((lab.max() + 1, 3), 'uint8'); src[lab[ok]] = a[ok][:, :3]
    a[..., :3][m > 0] = src[lab[m > 0]]; a[..., 3][hole] = 0
    return Image.fromarray(a).copy()

def recolor(src, skin, cloth, flip=False):
    im = no_noodles(Image.open(src).convert('RGBA')); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a == 0: continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if .2 < h < .5 and s > .2: nh, ns, nv = skin; h, s, v = nh, min(1, s * ns), min(1, v * nv)
            elif .68 < h < .93 and s > .15 and v > .28: nh, ns, nv = cloth; h, s, v = nh, min(1, s * ns), min(1, v * nv)
            r, g, b = colorsys.hsv_to_rgb(h, s, v); px[x, y] = (int(r * 255), int(g * 255), int(b * 255), a)
    return im.transpose(Image.FLIP_LEFT_RIGHT) if flip else im
CH, PO = os.path.join(W, 'Chars'), os.path.join(W, 'Portraits')
VIL = { # 名字: 膚色(h,s倍,v倍), 衣服, 縮放, 左右反
 'lulu': ((.92, .55, 1.12), (.48, 1.1, 1.0), 1.0, False),   # 露露：粉膚、青衣（交換攤）
 'shi':  ((.58, .45, .80), (.08, 1.1, .75), 1.04, True),     # 石伯：灰藍、褐衣（守井人）
 'mimi': ((.13, .70, 1.15), (.96, 1.1, 1.1), .72, False),    # 米米：黃膚、紅衣（小孩）
 'ayin': ((.75, .60, 1.12), (.62, 1.2, 1.1), .98, True),     # 阿音：淡紫、藍衣（唱歌）
 'hui':  ((.50, .35, .92), (.0, .08, .55), 1.06, False),     # 灰灰：灰青、黑衣（守門）
}
def bob(im, up):
    o = Image.new('RGBA', im.size, (0, 0, 0, 0))
    if not up: return im
    top = im.crop((0, 0, im.width, im.height * 2 // 3)); o.paste(im, (0, 0)); o.paste((0, 0, 0, 0), (0, 0, im.width, im.height * 2 // 3)); o.alpha_composite(top, (0, 1)); return o
for n, (sk, cl, k, fl) in VIL.items():
    b = recolor(os.path.join(CH, 'town_alien.png'), sk, cl, fl)
    if k != 1: b = b.resize((round(b.width * k), round(b.height * k)), Image.LANCZOS)
    b.save(os.path.join(CH, 'vil_%s_0.png' % n)); bob(b, True).save(os.path.join(CH, 'vil_%s_1.png' % n))
    recolor(os.path.join(PO, 'town_alien.png'), sk, cl, fl).save(os.path.join(PO, 'vil_%s.png' % n))
# 長老：跟 portrait_elder 同色（淡紫膚、青袍），加長袍下擺和一根結晶手杖
b = recolor(os.path.join(CH, 'town_alien.png'), (.72, .28, 1.05), (.48, 1.15, .85)); im = Image.new('RGBA', (58, 78), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
im.alpha_composite(b, (0, 4))
d.polygon([(10, 50), (34, 50), (39, 76), (6, 76)], fill=hx('#1f5f5c')); d.polygon([(10, 50), (19, 50), (15, 76), (6, 76)], fill=hx('#2f8078')); d.line((6, 76, 39, 76), fill=hx('#ffd98a')); d.line((6, 75, 39, 75), fill=hx('#c89a4a'))
d.rectangle((49, 22, 51, 76), fill=hx('#6a4a3a')); d.line((49, 22, 49, 76), fill=hx('#9a7050')); crystal(d, 50, 25, 9, 20, PK)
im = outline(im)
im.save(os.path.join(CH, 'npc_elder_0.png')); bob(im, True).save(os.path.join(CH, 'npc_elder_1.png'))
recolor(os.path.join(PO, 'town_alien.png'), (.72, .28, 1.05), (.48, 1.15, .85)).save(os.path.join(A, 'portrait_elder.png'))
print('ok')
