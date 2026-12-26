"""v0.78 主線補到 40 小時的暫代圖。
World/Objects：漏氣的洞（wall_hole／wall_patch）、芮塔的扳手（wrench_spot）、被剪斷的接線箱（cut_box）、埋住門的沙堆（sand_pile）。
Art：地底的任務物件 q_*（_ok＝裝好以後）、戴帽子的客人 cust_hat、晶語族的長輩 cust_elder。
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

# ================================================================ 地表
im, d = new(26, 26)                                              # 漏氣的洞：一片牆、一個破洞、往外噴的白氣
d.rectangle((2, 4, 17, 23), fill=ML); d.rectangle((2, 4, 17, 5), fill=hx('#dfe6f6')); d.rectangle((2, 22, 17, 23), fill=MD); d.line((9, 6, 9, 21), fill=ME)
d.polygon([(6, 10), (9, 8), (13, 10), (14, 14), (11, 17), (7, 16), (5, 13)], fill=hx('#14161f')); d.line((13, 9, 15, 7), fill=MD); d.line((6, 17, 4, 19), fill=MD)
for x, y in ((16, 11), (18, 10), (20, 12), (22, 9), (23, 13), (19, 14)): d.rectangle((x, y, x + 1, y + 1), fill=hx('#e8f6ff'))
obj(outline(im), 'wall_hole')
im, d = new(26, 26)                                              # 補好了：十字補片和四顆鉚釘
d.rectangle((2, 4, 17, 23), fill=ML); d.rectangle((2, 4, 17, 5), fill=hx('#dfe6f6')); d.rectangle((2, 22, 17, 23), fill=MD); d.line((9, 6, 9, 21), fill=ME)
d.rectangle((4, 8, 15, 18), fill=hx('#ffc070')); d.rectangle((4, 8, 15, 9), fill=hx('#ffe0a8')); d.rectangle((4, 17, 15, 18), fill=hx('#c8803c'))
for x, y in ((5, 10), (14, 10), (5, 16), (14, 16)): d.point((x, y), fill=OUT)
d.arc((7, 11, 12, 15), 20, 160, fill=OUT)
obj(outline(im), 'wall_patch')
im, d = new(24, 20)                                              # 扳手斜插在沙子上
d.ellipse((2, 13, 21, 18), fill=hx('#b86440')); d.ellipse((5, 13, 17, 16), fill=hx('#d88058'))
d.line((9, 14, 15, 6), fill=ML, width=3); d.line((9, 13, 14, 6), fill=hx('#dfe6f6'))
d.rectangle((13, 2, 15, 6), fill=ML); d.rectangle((17, 4, 19, 8), fill=ML); d.rectangle((14, 5, 18, 7), fill=ML); d.point([(13, 2), (17, 4)], fill=hx('#dfe6f6')); d.rectangle((10, 11, 12, 13), fill=hx('#ff8a5a'))
obj(outline(im), 'wrench_spot')
im, d = new(24, 32)                                              # 被剪斷的接線箱
d.rectangle((5, 22, 8, 29), fill=ME); d.rectangle((15, 22, 18, 29), fill=ME)
d.rectangle((2, 5, 21, 22), fill=ME); d.rectangle((2, 5, 21, 6), fill=ML); d.rectangle((2, 20, 21, 22), fill=MD); d.rectangle((5, 8, 18, 18), fill=hx('#1c2238'))
for y, c in ((10, '#ffd24a'), (13, '#ff7a4a'), (16, '#6adcff')): d.line((6, y, 9, y), fill=hx(c)); d.line((14, y, 17, y), fill=hx(c)); d.point((10, y + 1), fill=hx(c)); d.point((13, y - 1), fill=hx(c))
d.point([(11, 9), (12, 11), (11, 14)], fill=hx('#ffffff')); d.rectangle((10, 1, 12, 4), fill=hx('#ff5a4a'))
obj(outline(im), 'cut_box')
im, d = new(40, 26)                                              # 沙堆：埋掉半扇門
d.rectangle((13, 2, 27, 20), fill=ME); d.rectangle((15, 4, 25, 20), fill=hx('#2a3450')); d.rectangle((17, 6, 23, 9), fill=hx('#ffe09a'))
d.polygon([(1, 24), (6, 16), (12, 12), (18, 13), (24, 10), (31, 14), (38, 24)], fill=hx('#b86440')); d.polygon([(6, 17), (12, 13), (18, 14), (24, 11), (28, 14), (18, 17)], fill=hx('#d88058'))
for x, y in ((9, 20), (15, 21), (22, 18), (29, 21), (33, 22), (19, 22)): d.rectangle((x, y, x + 1, y), fill=hx('#8a4530'))
obj(outline(im), 'sand_pile')

# ================================================================ 地底
im, d = new(20, 18)                                              # 潮濕的地方：一灘水和水珠
d.ellipse((2, 10, 17, 16), fill=hx('#3a78b0')); d.ellipse((4, 11, 13, 14), fill=hx('#8ad8ff'))
for x, y in ((6, 4), (12, 6), (9, 1)): d.rectangle((x, y, x + 1, y + 2), fill=hx('#8ad8ff')); d.point((x, y), fill=hx('#ffffff'))
art(outline(im), 'q_vein')
im, d = new(16, 24)                                              # 標記：小旗子、水滴
d.rectangle((6, 3, 7, 22), fill=ML); d.polygon([(8, 3), (14, 6), (8, 10)], fill=hx('#4ab0f0')); d.point([(10, 6), (10, 7)], fill=hx('#ffffff')); d.ellipse((3, 20, 11, 23), fill=hx('#6a4a3a'))
art(outline(im), 'q_vein_ok')
im, d = new(20, 24)                                              # 會說話的岩壁：石頭、裂縫、兩道聲波
d.polygon([(2, 22), (3, 10), (8, 4), (13, 7), (13, 22)], fill=hx('#8a6a4a')); d.polygon([(4, 11), (8, 6), (10, 9), (6, 14)], fill=hx('#b8906a')); d.line((9, 8, 7, 13, 10, 16, 8, 21), fill=OUT)
d.arc((10, 7, 16, 17), 300, 60, fill=hx('#ffe0a0')); d.arc((8, 4, 19, 20), 305, 55, fill=hx('#ffc878'))
art(outline(im), 'q_ear')
def crystal(d, dx, c1, c2, c3):
    d.polygon([(7 + dx, 21), (4 + dx, 9), (8 + dx, 1), (12 + dx, 8), (11 + dx, 21)], fill=hx(c1)); d.polygon([(6 + dx, 10), (8 + dx, 3), (8 + dx, 20)], fill=hx(c2)); d.line((8 + dx, 2, 8 + dx, 20), fill=hx(c3))
im, d = new(20, 24); crystal(d, 1, '#7a4ab0', '#b088e0', '#d8c0ff')  # 走音的結晶（歪的）
im = im.rotate(-14, resample=Image.NEAREST, center=(9, 21)); d = ImageDraw.Draw(im); d.point([(2, 5), (3, 7), (2, 9)], fill=hx('#ff9a9a')); art(outline(im), 'q_hum')
im, d = new(20, 24); crystal(d, 1, '#9a5ae0', '#d0a8ff', '#ffffff')
for x, y in ((3, 4), (16, 6), (15, 14)): d.point((x, y), fill=hx('#ffffff')); d.point([(x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)], fill=hx('#d8a0ff'))
art(outline(im), 'q_hum_ok')
def buoy(on):
    im, d = new(18, 22); g = '#fff2a8' if on else '#44607a'
    d.polygon([(8, 0), (4, 5), (13, 5)], fill=hx('#ffd24a') if on else ME); d.rectangle((5, 6, 12, 14), fill=hx(g)); d.rectangle((6, 7, 8, 10), fill=hx('#ffffff') if on else hx('#6a8aa8'))
    d.rectangle((4, 15, 13, 17), fill=ME); d.rectangle((4, 15, 13, 15), fill=ML); d.line((8, 18, 8, 21), fill=ML); return outline(im)
art(buoy(False), 'q_light'); art(buoy(True), 'q_light_ok')
def wall_text(paper):
    im, d = new(22, 24); d.rectangle((1, 2, 20, 22), fill=hx('#7a7068')); d.rectangle((1, 2, 20, 4), fill=hx('#a89c90')); d.rectangle((1, 20, 20, 22), fill=hx('#554c46'))
    if paper: d.rectangle((4, 5, 17, 19), fill=hx('#f4ead0'))
    c = hx('#3a3430') if paper else hx('#ffe0a0')
    for y in (8, 11, 14): d.line((6, y, 9, y), fill=c); d.line((11, y, 15, y), fill=c)
    d.arc((8, 13, 14, 18), 0, 180, fill=c); return outline(im)
art(wall_text(False), 'q_glyph'); art(wall_text(True), 'q_glyph_ok')
im, d = new(18, 18)                                              # 守衛的零件：金色關節
d.ellipse((2, 2, 15, 15), fill=hx('#c8943c')); d.ellipse((3, 2, 13, 12), fill=hx('#ffd27a')); d.ellipse((6, 6, 11, 11), fill=OUT); d.ellipse((7, 7, 10, 10), fill=hx('#7a5a28'))
for x, y in ((8, 3), (3, 8), (13, 8), (8, 13)): d.rectangle((x, y, x + 1, y + 1), fill=hx('#8a6428'))
art(outline(im), 'q_gpart')
im, d = new(24, 16)                                              # 斷掉的機翼
d.polygon([(2, 12), (5, 4), (20, 2), (22, 6), (16, 9), (18, 12)], fill=ML); d.polygon([(5, 5), (19, 3), (20, 5), (6, 7)], fill=hx('#dfe6f6')); d.line((14, 8, 16, 12), fill=OUT); d.rectangle((6, 9, 9, 11), fill=hx('#ff5a4a')); d.point([(19, 12), (21, 10), (20, 14)], fill=hx('#ffb070'))
art(outline(im), 'q_wing')
im, d = new(18, 16)                                              # 慢慢發熱的石頭
d.polygon([(1, 14), (3, 6), (8, 2), (14, 5), (16, 14)], fill=hx('#5a3038')); d.polygon([(4, 7), (8, 4), (11, 6), (6, 11)], fill=hx('#8a4a48')); d.line((8, 6, 10, 9, 8, 13), fill=hx('#ffb070')); d.line((10, 9, 13, 11), fill=hx('#ff8a4a'))
art(outline(im), 'q_ember')
im, d = new(24, 18)                                              # 聽雨的位子：石椅、石碗
d.rectangle((1, 9, 14, 12), fill=hx('#a89078')); d.rectangle((1, 9, 14, 9), fill=hx('#d0b898')); d.arc((3, 6, 12, 11), 0, 180, fill=hx('#7a6450')); d.rectangle((2, 13, 4, 16), fill=hx('#7a6450')); d.rectangle((11, 13, 13, 16), fill=hx('#7a6450'))
d.polygon([(16, 11), (22, 11), (21, 16), (17, 16)], fill=hx('#a89078')); d.line((16, 11, 22, 11), fill=hx('#9ad0ff'))
for x, y in ((17, 3), (20, 6), (15, 5)): d.line((x, y, x, y + 1), fill=hx('#9ad0ff'))
art(outline(im), 'q_rain')
def mill(on):
    im, d = new(24, 28); cx, cy = 11, 9
    d.polygon([(7, 27), (10, 10), (12, 10), (15, 27)], fill=ME); d.line((10, 11, 8, 26), fill=ML)
    if on:
        for a in (30, 150, 270): x, y = cx + 9 * math.cos(math.radians(a)), cy + 9 * math.sin(math.radians(a)); d.line((cx, cy, x, y), fill=hx('#dff8ea'), width=3)
        d.arc((1, 0, 21, 19), 40, 110, fill=hx('#a8e8c8')); d.arc((1, 0, 21, 19), 180, 240, fill=hx('#a8e8c8'))
    else:
        d.rectangle((2, 23, 5, 26), fill=hx('#dff8ea')); d.rectangle((17, 24, 22, 26), fill=hx('#dff8ea'))
    d.rectangle((cx - 1, cy - 1, cx + 1, cy + 1), fill=hx('#ffd24a')); return outline(im)
art(mill(False), 'q_wind'); art(mill(True), 'q_wind_ok')
def peg(on):
    im, d = new(20, 24); d.polygon([(2, 22), (3, 14), (9, 11), (16, 14), (17, 22)], fill=hx('#6a4a6a')); d.polygon([(5, 15), (9, 12), (12, 14), (7, 18)], fill=hx('#94709a'))
    if on: d.rectangle((9, 3, 11, 15), fill=ML); d.rectangle((9, 3, 9, 15), fill=hx('#dfe6f6')); d.ellipse((7, 1, 13, 5), outline=hx('#ffc88a')); d.line((13, 4, 18, 0), fill=hx('#ffc88a')); d.line((7, 4, 1, 9), fill=hx('#ffc88a'))
    else: d.ellipse((8, 14, 11, 17), fill=OUT); d.line((9, 3, 9, 8), fill=hx('#ffc88a')); d.point([(8, 7), (10, 7)], fill=hx('#ffc88a'))
    return outline(im)
art(peg(False), 'q_rope'); art(peg(True), 'q_rope_ok')
im, d = new(16, 16)                                              # 小小的影子：圓圓的，有兩個很大的眼睛
d.ellipse((2, 3, 13, 14), fill=hx('#4a2a70')); d.ellipse((3, 3, 11, 11), fill=hx('#7a4ab0')); d.rectangle((4, 7, 6, 10), fill=hx('#ffffff')); d.rectangle((9, 7, 11, 10), fill=hx('#ffffff')); d.point([(5, 9), (10, 9)], fill=OUT); d.point([(7, 12), (8, 12)], fill=hx('#ffb0c8'))
d.point([(3, 1), (12, 1), (3, 2), (12, 2)], fill=hx('#7a4ab0'))
art(outline(im), 'q_small')

# ================================================================ 戴帽子的客人（帽子壓得很低，大衣領子立起來）
im, d = new(20, 30)
d.rectangle((6, 25, 8, 29), fill=hx('#2a3048')); d.rectangle((11, 25, 13, 29), fill=hx('#2a3048'))
d.rectangle((4, 13, 15, 25), fill=hx('#5a4a40')); d.rectangle((4, 13, 6, 25), fill=hx('#7a6656')); d.line((10, 14, 10, 25), fill=hx('#3a2e28')); d.point([(9, 17), (9, 21)], fill=hx('#ffd24a'))
d.rectangle((6, 7, 13, 13), fill=hx('#e8b890')); d.polygon([(4, 14), (6, 10), (8, 14)], fill=hx('#7a6656')); d.polygon([(15, 14), (13, 10), (11, 14)], fill=hx('#7a6656'))
d.rectangle((3, 6, 16, 7), fill=hx('#2a2a38')); d.rectangle((6, 2, 13, 6), fill=hx('#3a3a4e')); d.rectangle((6, 5, 13, 5), fill=hx('#c84a4a')); d.line((8, 10, 11, 10), fill=hx('#b07858'))
art(outline(im), 'cust_hat')

# ================================================================ 晶語族的長輩：從 cust_crystal 改，顏色淡一點、白鬍子、拐杖
im = Image.open(os.path.join(A, 'cust_crystal.png')).convert('RGBA'); d = ImageDraw.Draw(im); px = im.load()
for y in range(im.height):
    for x in range(im.width):
        r, g, b, a = px[x, y]
        if a and r + g + b > 150: px[x, y] = ((r + 230) // 2, (g + 225) // 2, (b + 240) // 2, a)
d.rectangle((7, 13, 12, 17), fill=hx('#f8faff')); d.rectangle((8, 18, 11, 20), fill=hx('#dfe6f6')); d.line((8, 14, 11, 14), fill=hx('#b8c4dc'))
d.line((18, 16, 18, 29), fill=hx('#a8744a')); d.line((17, 15, 19, 15), fill=hx('#c8945f'))
art(im, 'cust_elder')
