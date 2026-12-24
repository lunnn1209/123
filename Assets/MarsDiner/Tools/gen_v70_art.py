"""v0.70 第 6～8 章新任務的暫代圖（湖水樣本、冰封種子、古燈、噴氣口、水草、冰莓、祖先的畫、線索、偷拍無人機）。
之後可以交給 Gemini 重畫：同檔名、同尺寸蓋過去就會生效。"""
import os, math, random, colorsys
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__))
W = os.path.join(HERE, '..', 'Resources', 'World', 'Objects'); A = os.path.join(HERE, '..', 'Resources', 'Art')
def hx(s, a=255): s = s.lstrip('#'); return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)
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
def world(im, name): im.resize((im.width * 2, im.height * 2), Image.NEAREST).save(os.path.join(W, name + '.png'))
def art(im, name): im.save(os.path.join(A, name + '.png'))

# ---------------------------------------------------------------- 地底（16 像素＝1 格）
im = new(12, 16); d = ImageDraw.Draw(im)                       # 湖水樣本：小玻璃瓶
d.rectangle((4, 1, 7, 3), fill=hx('#c8a070')); d.rectangle((4, 4, 7, 5), fill=hx('#d8f4ff')); d.rounded_rectangle((2, 5, 9, 14), 2, fill=hx('#bfeaff')); d.rectangle((3, 8, 8, 13), fill=hx('#3fc4f0')); d.line((3, 8, 8, 8), fill=hx('#a0f4ff')); d.point([(4, 11), (7, 10), (6, 12)], fill=hx('#f4ffd0')); d.line((3, 6, 3, 9), fill=hx('#ffffff'))
art(outline(im), 'q_sample')
im = new(16, 14); d = ImageDraw.Draw(im)                       # 冰封的種子
d.polygon([(3, 12), (1, 6), (5, 1), (11, 1), (14, 6), (12, 12)], fill=hx('#a8e4ff')); d.polygon([(4, 11), (3, 6), (6, 2), (9, 2), (7, 7)], fill=hx('#d8f6ff')); d.ellipse((6, 4, 10, 10), fill=hx('#3a70d8')); d.line((7, 5, 7, 8), fill=hx('#8ab4ff')); d.line((8, 4, 9, 2), fill=hx('#7ddf6a'))
art(outline(im), 'q_seedpod')
def lamp(on):
    im = new(16, 22); d = ImageDraw.Draw(im); S, SL, SH = hx('#5f6f8f'), hx('#42506e'), hx('#8494b4')
    d.rectangle((3, 19, 12, 20), fill=SL); d.rectangle((5, 14, 10, 18), fill=S); d.line((5, 14, 5, 18), fill=SH); d.rectangle((2, 12, 13, 13), fill=S); d.line((2, 12, 13, 12), fill=SH)
    d.polygon([(7, 2), (3, 7), (5, 11), (10, 11), (12, 7), (8, 2)], fill=hx('#ffd27a') if on else hx('#7f8cae')); d.polygon([(7, 4), (5, 7), (7, 10), (9, 7)], fill=hx('#fff6c8') if on else hx('#a4b0cc'))
    if on: d.point([(1, 5), (14, 4), (2, 1), (13, 1)], fill=hx('#ffe9a0'))
    return outline(im)
art(lamp(False), 'q_lamp'); art(lamp(True), 'q_lamp_on')
def vent(k):
    im = new(20, 24 if k != 1 else 34); d = ImageDraw.Draw(im); b = im.height
    d.polygon([(2, b - 2), (6, b - 9), (13, b - 9), (17, b - 2)], fill=hx('#5a2e24')); d.polygon([(4, b - 3), (7, b - 8), (10, b - 8), (9, b - 3)], fill=hx('#7a4030')); d.ellipse((6, b - 11, 13, b - 7), fill=hx('#ff7a3a')); d.ellipse((8, b - 10, 11, b - 8), fill=hx('#ffd27a'))
    if k == 1:
        r = random.Random(4)
        for i in range(26): y = b - 11 - i * .8; w = 2 + i * .22; x = 9.5 + math.sin(i * .9) * 1.4; d.ellipse((x - w, y - 2, x + w, y + 2), fill=hx('#ffcf8a' if i % 3 else '#ff9a5a', 230 - i * 4))
    if k == 2:
        d.rectangle((5, b - 15, 14, b - 10), fill=hx('#8f97ac')); d.rectangle((6, b - 14, 13, b - 12), fill=hx('#1f3a4a')); d.line((7, b - 13, 9, b - 14, 10, b - 12, 12, b - 13), fill=hx('#7dffb0')); d.line((9, b - 16, 9, b - 20), fill=hx('#5b6277')); d.rectangle((8, b - 22, 10, b - 20), fill=hx('#7dffb0'))
    return outline(im)
art(vent(0), 'q_vent'); art(vent(1), 'q_vent_b'); art(vent(2), 'q_vent_ok')
im = new(48, 48); d = ImageDraw.Draw(im); r = random.Random(11)   # 發光水草
for k, (x0, h, c) in enumerate(((10, 34, '#2f9f8f'), (19, 44, '#3fc4a8'), (28, 38, '#2f9f8f'), (37, 28, '#58e0c0'))):
    pts = [(x0 + math.sin(t * .35 + k * 1.7) * (2 + t * .10), 47 - t) for t in range(h)]
    for t, (x, y) in enumerate(pts):
        w = 2.6 * (1 - t / h) + .8; d.ellipse((x - w, y - w, x + w, y + w), fill=hx(c))
        if t % 7 == 3: s = -1 if (t // 7) % 2 else 1; d.ellipse((x + s * 2 - 2, y - 2, x + s * 5 + 2 if s > 0 else x + 1, y + 1) if s > 0 else (x - 6, y - 2, x, y + 1), fill=hx(c))
    d.ellipse((pts[-1][0] - 2, pts[-1][1] - 2, pts[-1][0] + 2, pts[-1][1] + 2), fill=hx('#d8fff0'))
art(im, 'deco_kelp')
im = new(16, 16); d = ImageDraw.Draw(im)                       # 謎題用的結晶（白色，程式上色）
d.polygon([(8, 0), (14, 6), (8, 15), (2, 6)], fill=(215, 215, 225, 255)); d.polygon([(8, 0), (8, 15), (2, 6)], fill=(255, 255, 255, 255)); d.line((2, 6, 14, 6), fill=(170, 170, 190, 255)); art(im, 'vil_gem')

# ---------------------------------------------------------------- 冰莓：把草莓的紅色換成藍色
def berry(src, dst):
    im = Image.open(os.path.join(A, src + '.png')).convert('RGBA'); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r_, g, b, a = px[x, y]
            if a == 0: continue
            h, s, v = colorsys.rgb_to_hsv(r_ / 255, g / 255, b / 255)
            if (h < .09 or h > .80) and s > .22: h, s, v = .575, min(1, s * .95), min(1, v * 1.05); q = colorsys.hsv_to_rgb(h, s, v); px[x, y] = tuple(int(c * 255) for c in q) + (a,)
            elif .2 < h < .45: q = colorsys.hsv_to_rgb(.45, s * .8, v); px[x, y] = tuple(int(c * 255) for c in q) + (a,)
    art(im, dst)
for i in range(4): berry('crop_strawberry_%d' % i, 'crop_iceberry_%d' % i)
berry('seed_strawberry', 'seed_iceberry')
im = new(16, 13); d = ImageDraw.Draw(im)                       # 冰莓雪酪
d.polygon([(3, 6), (12, 6), (9, 10), (6, 10)], fill=hx('#d8f0ff')); d.rectangle((7, 10, 8, 11), fill=hx('#b0d0e8')); d.line((5, 12, 10, 12), fill=hx('#d8f0ff')); d.ellipse((3, 2, 8, 7), fill=hx('#5fa8f4')); d.ellipse((7, 1, 12, 7), fill=hx('#7fc4ff')); d.point([(5, 3), (9, 2)], fill=hx('#e8f8ff')); d.line((10, 0, 11, 1), fill=hx('#58c890'))
art(outline(im), 'dish_berrysorbet')

# ---------------------------------------------------------------- 祖先的畫（石板上刻的，亮起來會有顏色）
def slab(on):
    im = new(62, 54); d = ImageDraw.Draw(im); r = random.Random(3)
    base, hi, lo = (hx('#4a5878'), hx('#64749a'), hx('#364260')) if on else (hx('#3d4866'), hx('#4f5c80'), hx('#2c3550'))
    d.polygon([(2, 52), (1, 10), (7, 3), (24, 1), (45, 2), (57, 6), (60, 16), (59, 52)], fill=base); d.line([(1, 10), (7, 3), (24, 1), (45, 2), (57, 6)], fill=hi, width=2); d.rectangle((2, 47, 59, 52), fill=lo)
    for _ in range(26): x, y = r.randrange(4, 57), r.randrange(8, 46); d.line((x, y, x + r.randrange(1, 4), y), fill=lo)
    return im, d
def mural(k, on):
    im, d = slab(on); c = (lambda a: hx(a)) if on else (lambda a: hx('#5c6a90'))
    if k == 0:   # 河
        d.ellipse((42, 7, 51, 16), fill=c('#ffe08a')); d.line([(6, 40), (16, 34), (26, 38), (38, 32), (55, 37)], fill=c('#5fc8ff'), width=4); d.line([(6, 44), (18, 39), (30, 42), (42, 37), (55, 41)], fill=c('#9fe6ff'), width=1)
        for x in (12, 21, 30): d.ellipse((x, 20, x + 4, 24), fill=c('#b8ffd0')); d.polygon([(x - 1, 32), (x + 2, 24), (x + 5, 32)], fill=c('#7fe0b0'))
    elif k == 1: # 走進地底
        d.ellipse((46, 8, 51, 13), fill=c('#c8d8ff')); d.polygon([(4, 44), (8, 26), (18, 22), (24, 30), (25, 44)], fill=c('#26304c' if on else '#26304c')); d.line([(26, 44), (56, 44)], fill=c('#cfe8ff'), width=2)
        for i, x in enumerate((29, 36, 43, 50)): d.ellipse((x, 30, x + 4, 34), fill=c('#b8ffd0')); d.polygon([(x - 1, 43), (x + 2, 34), (x + 5, 43)], fill=c('#7fe0b0'))
        d.ellipse((53, 34, 58, 39), fill=c('#ff8ac4'))
    else:        # 星球深處的心
        d.ellipse((13, 8, 49, 44), fill=c('#a8583a')); d.ellipse((18, 13, 44, 39), fill=c('#7a3a34') if on else hx('#46527a')); d.ellipse((25, 20, 37, 32), fill=c('#ff8ac4')); d.ellipse((28, 23, 34, 29), fill=c('#fff0fa') if on else hx('#46527a'))
        for a in range(0, 360, 45): x, y = 31 + 9.5 * math.cos(math.radians(a)), 26 + 9.5 * math.sin(math.radians(a)); d.rectangle((x - .5, y - .5, x + .5, y + .5), fill=c('#ffd0ea'))
    return outline(im)
for k in range(3):
    for on in (False, True): world(mural(k, on), 'vil_mural_%d_%s' % (k, 'on' if on else 'off'))

# ---------------------------------------------------------------- 線索、偷拍無人機、集合點
im = new(24, 16); d = ImageDraw.Draw(im); d.ellipse((1, 3, 22, 15), fill=hx('#c8784a'))      # 四個圓點
for x, y in ((6, 5), (15, 5), (6, 11), (15, 11)): d.ellipse((x, y, x + 3, y + 2), fill=hx('#6a3422'))
world(im, 'clue_0')
im = new(24, 22); d = ImageDraw.Draw(im); d.rectangle((3, 7, 20, 20), fill=hx('#a8784a')); d.rectangle((3, 7, 20, 9), fill=hx('#c89a68')); d.line((3, 14, 20, 14), fill=hx('#7a5230')); d.rectangle((9, 7, 14, 20), fill=hx('#e8e0d0')); d.line((8, 12, 15, 10), fill=hx('#2a1c18'), width=1); d.point([(8, 11), (15, 11)], fill=hx('#ff9a5a'))
world(outline(im), 'clue_1')
im = new(28, 24); d = ImageDraw.Draw(im); d.rectangle((2, 3, 25, 19), fill=hx('#6a7288')); d.rectangle((2, 3, 25, 5), fill=hx('#8f97ac')); d.line((3, 20, 3, 22), fill=hx('#5b6277'), width=2); d.line((24, 20, 24, 22), fill=hx('#5b6277'), width=2)   # 工具架
for x in (6, 19): d.line((x, 8, x, 16), fill=hx('#d8dce8'), width=2); d.ellipse((x - 2, 6, x + 2, 10), fill=hx('#d8dce8'))
d.rectangle((11, 7, 15, 16), fill=hx('#7f879c')); d.point([(12, 9), (14, 11), (12, 13), (13, 15)], fill=hx('#a8b0c4')); world(outline(im), 'clue_2')
im = new(24, 18); d = ImageDraw.Draw(im); d.polygon([(2, 14), (4, 4), (12, 6), (12, 16)], fill=hx('#f4ead8')); d.polygon([(12, 16), (12, 6), (20, 4), (22, 14)], fill=hx('#e4d8c0'))                       # 訂位本
for y in (7, 9, 11): d.line((5, y, 10, y + 1), fill=hx('#8a7a68')); d.line((14, y + 1, 19, y), fill=hx('#8a7a68'))
d.line((14, 13, 19, 12), fill=hx('#e0503a')); world(outline(im), 'clue_3')
im = new(18, 14); d = ImageDraw.Draw(im); d.ellipse((3, 3, 14, 12), fill=hx('#7a5a4a', 120)); d.ellipse((5, 3, 11, 8), fill=hx('#e8f0ff')); d.line((6, 5, 10, 6), fill=hx('#5b6277')); d.rectangle((9, 7, 13, 10), fill=hx('#b8c4d8')); d.point([(6, 3), (12, 1)], fill=hx('#ffffff')); world(outline(im), 'clue_4')
def drone(k):
    im = new(34, 26); d = ImageDraw.Draw(im)
    for x in (2, 20):
        if k == 1: d.ellipse((x + 4, 2, x + 8, 4), fill=hx('#c8d4e8', 200))
        else: d.ellipse((x, 2, x + 11, 4), fill=hx('#c8d4e8', 160))
        d.line((x + 6, 4, x + 6, 9), fill=hx('#7f879c'))
    d.rounded_rectangle((6, 8, 27, 17), 3, fill=hx('#c3cadb')); d.rectangle((7, 14, 26, 16), fill=hx('#8f97ac')); d.line((8, 9, 24, 9), fill=hx('#f0f4ff')); d.rectangle((9, 11, 12, 12), fill=hx('#e0503a'))
    d.ellipse((13, 12, 21, 20), fill=hx('#2a3046')); d.ellipse((15, 14, 19, 18), fill=hx('#ff5a4a') if k == 2 else hx('#5fe8ff')); d.point((16, 15), fill=hx('#ffffff')); d.line((8, 18, 8, 21), fill=hx('#7f879c')); d.line((25, 18, 25, 21), fill=hx('#7f879c'))
    if k == 2: d.line((23, 6, 26, 3), fill=hx('#ffe14a')); d.line((27, 9, 31, 8), fill=hx('#ffe14a'))
    # 飛在空中：腳下留影子
    o = new(34, 44); s = ImageDraw.Draw(o); s.ellipse((9, 38, 24, 43), fill=(20, 14, 20, 90)); o.alpha_composite(outline(im), (0, 0)); return o
for k in range(3): world(drone(k), 'spydrone_%d' % k)
im = new(24, 14); d = ImageDraw.Draw(im); d.ellipse((1, 1, 22, 12), outline=hx('#b8ffd0'), width=2); d.ellipse((7, 4, 16, 9), fill=hx('#b8ffd0', 150)); world(im, 'tour_mark')
print('ok')
