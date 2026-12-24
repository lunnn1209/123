"""v0.69 第 1、2 章新任務與隨機事件的暫代圖（先驅者七號零件、積沙的太陽能板、空投艙、流浪商船、漏氣的管線、齒輪、受困的勘測員）。
之後可以交給 Gemini 重畫：同檔名、同尺寸蓋過去就會生效。地表的圖畫在 1/2 解析度再放大 2 倍，維持像素感。"""
import os, math, random
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__))
W = os.path.join(HERE, '..', 'Resources', 'World'); A = os.path.join(HERE, '..', 'Resources', 'Art')
def hx(s, a=255): s = s.lstrip('#'); return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)
def mix(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3)) + (255,)
def save(im, rel, k=2): im.resize((im.width * k, im.height * k), Image.NEAREST).save(os.path.join(W, rel + '.png'))
def new(w, h): return Image.new('RGBA', (w, h), (0, 0, 0, 0))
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
ST, SH, SL, OR, GO, CY = hx('#8f97ac'), hx('#c3cadb'), hx('#5b6277'), hx('#e0703a'), hx('#ffcf5a'), hx('#5fe8ff')
SAND, SANDH = hx('#b8623a'), hx('#d98452')
def sandpile(d, x0, y0, x1, y1):
    d.ellipse((x0, y0, x1, y1), fill=SAND); d.ellipse((x0 + 2, y0, x1 - 5, y0 + (y1 - y0) * .55), fill=SANDH)

# ---------------------------------------------------------------- 先驅者七號的四個零件（半埋在沙裡）
im = new(28, 26); d = ImageDraw.Draw(im)            # 0 天線
d.line((14, 21, 15, 11), fill=SL, width=2); d.pieslice((3, 1, 23, 17), 20, 200, fill=ST); d.pieslice((5, 2, 21, 14), 20, 200, fill=SH); d.line((12, 9, 18, 3), fill=SL); d.rectangle((17, 2, 19, 4), fill=OR)
sandpile(d, 3, 18, 25, 25); save(outline(im), 'Objects/probe_0')
im = new(32, 24); d = ImageDraw.Draw(im)            # 1 斷掉的太陽能翼
d.polygon([(3, 15), (9, 3), (28, 6), (23, 18)], fill=hx('#2f4d86'))
for t in (.25, .5, .75): d.line((3 + 20 * t, 15 + 3 * t, 9 + 19 * t, 3 + 3 * t), fill=hx('#6f93cf'))
d.line((6, 9, 26, 12), fill=hx('#6f93cf')); d.line((15, 5, 12, 10, 16, 12, 13, 17), fill=hx('#dfe9ff'))
sandpile(d, 1, 14, 27, 23); save(outline(im), 'Objects/probe_1')
im = new(26, 24); d = ImageDraw.Draw(im)            # 2 輪子
d.ellipse((4, 2, 21, 19), fill=SL); d.ellipse((7, 5, 18, 16), fill=ST); d.ellipse((10, 8, 15, 13), fill=SH)
for a in range(0, 360, 45): x, y = 12.5 + 8 * math.cos(math.radians(a)), 10.5 + 8 * math.sin(math.radians(a)); d.rectangle((x - 1, y - 1, x + 1, y + 1), fill=hx('#3d4358'))
sandpile(d, 2, 15, 24, 23); save(outline(im), 'Objects/probe_2')
im = new(26, 24); d = ImageDraw.Draw(im)            # 3 黑盒子（橘色）
d.rectangle((4, 5, 21, 17), fill=OR); d.rectangle((4, 5, 21, 7), fill=hx('#ff9a5a')); d.rectangle((7, 9, 18, 13), fill=hx('#f4ead8')); d.line((9, 11, 16, 11), fill=SL); d.rectangle((18, 2, 19, 5), fill=SL); d.rectangle((17, 1, 20, 2), fill=CY)
sandpile(d, 1, 14, 24, 23); save(outline(im), 'Objects/probe_3')

# ---------------------------------------------------------------- 積沙、破掉的太陽能板（用原本的圖改）
im = Image.open(os.path.join(W, 'Objects', 'solar.png')).convert('RGBA'); px = im.load(); r = random.Random(7)
for y in range(im.height):
    for x in range(im.width):
        if px[x, y][3] < 60: continue
        c = px[x, y]
        if y < 40:
            k = .30 + .45 * max(0, math.sin(x * .09 + 1.2)) * (y / 40)
            if r.random() < .10: k = .8
            px[x, y] = mix(mix(c, (40, 34, 44), .35), SAND, min(.92, k))[:3] + (c[3],)
d = ImageDraw.Draw(im)
for pts in ([(34, 6), (30, 14), (36, 20), (31, 30)], [(60, 10), (55, 18), (61, 24)]): d.line(pts, fill=(235, 240, 250, 255), width=2)
d.ellipse((18, 47, 64, 57), fill=SAND); d.ellipse((24, 47, 54, 53), fill=SANDH); im.save(os.path.join(W, 'Objects', 'solar_dusty.png'))

# ---------------------------------------------------------------- 空投艙（降落傘攤在後面）
im = new(52, 40); d = ImageDraw.Draw(im)
d.ellipse((1, 2, 34, 24), fill=hx('#e8e4da'))
for i in range(0, 5, 2): d.pieslice((1, 2, 34, 24), 180 + i * 36, 216 + i * 36, fill=OR)
d.ellipse((4, 16, 32, 26), fill=hx('#cfc8b8')); d.line((12, 20, 28, 26), fill=SL); d.line((26, 19, 34, 24), fill=SL)
d.rectangle((24, 17, 46, 35), fill=ST); d.rectangle((24, 17, 46, 20), fill=SH); d.rectangle((24, 32, 46, 35), fill=SL); d.rectangle((29, 17, 31, 35), fill=SL); d.rectangle((40, 17, 42, 35), fill=SL)
d.rectangle((33, 23, 38, 28), fill=hx('#1d2a3a')); d.rectangle((34, 24, 37, 25), fill=CY); d.rectangle((34, 27, 35, 27), fill=OR)
sandpile(d, 20, 32, 50, 39); save(outline(im), 'Objects/airdrop')

# ---------------------------------------------------------------- 流浪商船
im = new(60, 48); d = ImageDraw.Draw(im)
d.polygon([(6, 30), (14, 12), (40, 8), (55, 24), (52, 34), (10, 36)], fill=hx('#7a5aa8')); d.polygon([(14, 12), (40, 8), (47, 15), (13, 20)], fill=hx('#9f7ed0'))
d.ellipse((32, 10, 48, 22), fill=hx('#1d2a3a')); d.ellipse((34, 11, 45, 18), fill=CY); d.rectangle((12, 22, 30, 33), fill=hx('#3b2a55'))
for i in range(6): d.rectangle((12 + i * 3, 19, 14 + i * 3, 23), fill=GO if i % 2 else hx('#f4ead8'))
d.rectangle((14, 28, 18, 32), fill=hx('#4fbf6a')); d.rectangle((20, 27, 24, 32), fill=OR); d.rectangle((26, 29, 28, 32), fill=CY)
d.rectangle((12, 33, 30, 34), fill=hx('#c99a5a')); d.rectangle((49, 26, 57, 31), fill=SL); d.rectangle((56, 27, 58, 30), fill=GO)
for x in (14, 44): d.line((x, 35, x - 3, 43), fill=SL, width=2); d.line((x + 3, 35, x + 6, 43), fill=SL, width=2); d.rectangle((x - 5, 43, x + 8, 44), fill=ST)
d.line((22, 11, 20, 3), fill=SL); d.rectangle((19, 1, 22, 3), fill=GO); save(outline(im), 'Objects/trader_ship')

# ---------------------------------------------------------------- 漏氣的管線（兩格動畫）、修好的管線、齒輪
def pipe(leak):
    im = new(30, 34); d = ImageDraw.Draw(im)
    d.rectangle((2, 22, 27, 28), fill=ST); d.rectangle((2, 22, 27, 23), fill=SH); d.rectangle((2, 27, 27, 28), fill=SL)
    d.rectangle((1, 20, 5, 30), fill=SL); d.rectangle((24, 20, 28, 30), fill=SL); d.rectangle((12, 19, 17, 30), fill=hx('#3d4358'))
    d.ellipse((10, 13, 19, 21), fill=hx('#c94a3a')); d.ellipse((13, 16, 16, 18), fill=hx('#7a2a22'))
    if leak >= 0:
        r = random.Random(20 + leak)
        for i in range(12):
            y = 12 - i; x = 20 + (i % 4) - 1 + r.randrange(-1, 2); s = 1 + i // 4
            d.ellipse((x - s, y - s, x + s, y + s), fill=hx('#e6f6ff', 230 - i * 14))
        d.line((18, 21, 21, 23), fill=hx('#14161f')); return im
    return outline(im)
save(pipe(0), 'Objects/pipe_leak_0'); save(pipe(1), 'Objects/pipe_leak_1'); save(pipe(-1), 'Objects/pipe_ok')
im = new(20, 20); d = ImageDraw.Draw(im)
for a in range(0, 360, 45): x, y = 9.5 + 7.5 * math.cos(math.radians(a)), 9.5 + 7.5 * math.sin(math.radians(a)); d.rectangle((x - 1.5, y - 1.5, x + 1.5, y + 1.5), fill=GO)
d.ellipse((3, 3, 16, 16), fill=GO); d.ellipse((4, 4, 14, 13), fill=hx('#ffe69a')); d.ellipse((6, 6, 13, 13), fill=GO); d.ellipse((8, 8, 11, 11), fill=hx('#5a3a10')); save(outline(im), 'Objects/gear_part')

# ---------------------------------------------------------------- 受困的勘測員（地底用，1 格 = 16 像素，坐在地上揮手）
im = new(16, 17); d = ImageDraw.Draw(im); WH, WS = hx('#eef1f8'), hx('#aeb6c8')
d.rectangle((4, 2, 11, 8), fill=WH); d.rectangle((6, 4, 11, 7), fill=hx('#f0a12e')); d.rectangle((7, 4, 8, 5), fill=hx('#ffe3a0'))
d.rectangle((4, 9, 10, 13), fill=WH); d.rectangle((4, 11, 10, 11), fill=OR); d.rectangle((2, 9, 3, 13), fill=WS); d.rectangle((8, 13, 14, 15), fill=WS); d.rectangle((13, 13, 14, 15), fill=SL)
d.rectangle((11, 5, 12, 10), fill=WH); d.rectangle((12, 2, 13, 5), fill=WH); d.rectangle((13, 0, 14, 2), fill=hx('#ff5a4a')); outline(im).save(os.path.join(A, 'q_scout.png'))
