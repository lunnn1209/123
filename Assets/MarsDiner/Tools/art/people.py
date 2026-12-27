"""人物：同一份設定同時畫出地圖上的小人、餐館裡的客人、對話頭像，才會是同一個人。"""
from px import *
SK = {'light': '#f3c39c', 'tan': '#d99a6c', 'dark': '#9a5f42', 'pale': '#f8d6b8'}

# ================================================================ 小人（48×74，腳底貼齊下緣）
def legs(c, pants, boots, y=54, w=8, gap=1, st=0):
    for i, x in enumerate((24 - gap / 2 - w, 24 + gap / 2)):
        up = 3 if (st == 1 and i == 0) or (st == 2 and i == 1) else 0
        c.fill(rrect(x, y - 2, x + w, 69 - up, 2.5), pants, depth=4); c.fill(rrect(x - .8, 66 - up, x + w + .8, 72.6 - up, 3), boots, depth=4)
def arms(c, sleeve, hand, y=36, L=17, w=7, out=0, cuff=None, st=0):
    for sx in (-1, 1):
        sw = (st * 2 - 3) * 2 * sx if st else 0; x = 24 + sx * 12.5
        c.fill([limb([(x, y + 2), (x + sx * (3 + out), y + 9), (x + sx * (2.5 + out), y + L - abs(sw) * .5)], w, w - 1)], sleeve, depth=4)
        if cuff: c.fill(rrect(x + sx * (2.5 + out) - w / 2 + .3, y + L - 3, x + sx * (2.5 + out) + w / 2 - .3, y + L), cuff, shade='cyl', line=False)
        c.fill(ell(x + sx * (2.5 + out), y + L + 2, 3.3), hand, depth=3)
def torso(c, col, y0=33, y1=56, w=23, r=7): return c.fill(rrect(24 - w / 2, y0, 24 + w / 2, y1, r), col, depth=7)
def head(c, skin, cy=21, rx=13, ry=12.5):
    for sx in (-1, 1): c.fill(ell(24 + sx * (rx - .4), cy + 2.5, 2.4, 3), skin, depth=2)
    return c.fill(ell(24, cy, rx, ry), skin, depth=12, gain=.62)
def face(c, cy=21, eye='#2a1c2c', brow=None, mouth='smile', blush=True, glasses=None, wide=5.2):
    """五官：一格一格點上去的。中間的分界線是 X，左右對稱。"""
    X, Y = c.at(24, cy + 1.4); d = max(1, int(wide * c.k)); f = c.k / .5
    P = lambda i, y, k: (c.pix(X + i, y, k), c.pix(X - 1 - i, y, k))
    for y in range(max(2, round(2 * f))): P(d, Y + y, eye)
    n = max(2, round(2 * f))
    if brow: P(d, Y - 2, brow); P(d + 1, Y - 2, brow)
    if blush: P(d + 1, Y + n, '#f0907e')
    if glasses:
        for y in (0, 1): P(d + 1, Y + y, '#d8f0fa'); P(d - 1, Y + y, glasses); P(d + 2, Y + y, glasses)
        for i in (d, d + 1): P(i, Y - 1, glasses); P(i, Y + 2, glasses)
        c.pix(X, Y, glasses); c.pix(X - 1, Y, glasses)
    m = '#a04a44'; M = Y + n + 1
    if mouth == 'smile': P(0, M, m); P(1, M - 1, m)
    elif mouth == 'flat': P(0, M, m)
    elif mouth == 'grin': P(0, M - 1, m); P(1, M - 1, m); P(0, M, '#ffffff'); P(1, M, '#ffffff')

def lia(c, st=0):
    H = '#6b3f2c'; U = '#2f4f8f'
    c.fill(smooth([(10, 20), (14, 7), (24, 4), (34, 7), (38, 20), (38, 35), (33, 38), (15, 38), (10, 35)]), H, depth=9)
    legs(c, '#2a3760', '#22263c', st=st); arms(c, U, SK['tan'], cuff='#f2c14e', st=st); torso(c, U)
    c.fill([(19, 33), (29, 33), (24, 42)], '#f4f0e8', depth=2); c.fill([(23, 36), (25, 36), (26, 44), (24, 47), (22, 44)], '#c8453c', depth=2)
    for sx in (-1, 1): c.fill(rrect(24 + sx * 9 - 3, 33.5, 24 + sx * 9 + 3, 36.5, 1), '#f2c14e', depth=1.5)
    for y in (46, 50): c.dot(20, y, '#ffe08a'); c.dot(28, y, '#ffe08a')
    c.fill(rrect(12.5, 52, 35.5, 55), '#22263c', shade='cyl', line=False); c.fill(rrect(22, 51.5, 26, 55.5), '#f2c14e', depth=1)
    head(c, SK['tan']); face(c, brow='#4a2a20')
    c.fill(smooth([(10.5, 22), (11, 11), (18, 5), (27, 4.5), (36, 9), (37.8, 22), (35.5, 17), (30, 14), (21, 15.5), (14, 13.5), (12.6, 20)]), H, depth=6)

def ade(c, st=0):
    O = '#f08a2c'
    legs(c, '#4a5474', '#5a3a2c', st=st); arms(c, '#e8dcc8', SK['dark'], st=st); torso(c, O)
    c.fill([(20, 33), (28, 33), (27, 56), (21, 56)], '#e8dcc8', depth=3)
    for x in (14.5, 30.5): c.fill(rrect(x, 35, x + 3, 55), '#ffe86a', shade='flat', line=False, bias=1)
    c.fill(rrect(12.5, 45, 20, 48), '#ffe86a', shade='flat', line=False, bias=1); c.fill(rrect(28, 45, 35.5, 48), '#ffe86a', shade='flat', line=False, bias=1)
    c.fill(rrect(12, 53, 36, 57, 1), '#6a4630', shade='cyl'); c.fill(rrect(14, 55, 19, 61, 1.5), '#8a5c3c', depth=2)
    head(c, SK['dark']); face(c, mouth='grin', brow='#2a1814', blush=False)
    c.fill(smooth([(10, 17), (12, 8), (24, 3), (36, 8), (38, 17), (24, 14)]), '#f6c02c', depth=8); c.fill(rrect(8.5, 14.5, 39.5, 18, 1.7), '#f6c02c', depth=2)
    c.fill(rrect(14, 9, 34, 15, 3), '#3a3f58', depth=2)
    for x in (19, 29): c.fill(ell(x, 12, 4, 2.7), '#59d8f0', depth=2.5); c.dot(x - 2, 11, '#ffffff')

def mira(c, st=0):
    H = '#d9502f'
    c.fill(ell(35, 8, 6.5), H, depth=5)
    legs(c, '#3f6a6a', '#5a4a4a', st=st); arms(c, '#f2f4f8', SK['pale'], st=st); torso(c, '#4aa890', w=17)
    for p in ([(12.5, 38), (17, 33), (21, 34), (20, 61), (11, 62)], [(35.5, 38), (31, 33), (27, 34), (28, 61), (37, 62)]): c.fill(p, '#f2f4f8', depth=5)
    c.fill(rrect(30, 42, 34, 47, .8), '#dfe4ee', depth=1); c.seg(31, 40, 31, 43, '#7dffc0'); c.seg(33, 41, 33, 43, '#ff8a6a')
    head(c, SK['pale']); face(c, glasses='#2a2440', mouth='smile')
    c.fill(smooth([(10, 24), (10, 11), (17, 4), (29, 3.5), (37, 10), (38, 24), (35.5, 16), (29, 12), (23, 15), (17, 12.5), (13, 17)]), H, depth=6)

def kettle(c, st=0):
    M = '#c3cee2'; up = 2 if st == 1 else 0; c.dy -= up
    for x in (15, 25): c.fill(rrect(x, 62, x + 8, 70, 2), '#5a6684', depth=3); c.fill(rrect(x - 1.5, 67 + up * (x < 20), x + 9.5, 72.6 + up * (x < 20), 2.6), '#7d8bab', depth=3)
    for sx in (-1, 1): c.fill([limb([(24 + sx * 16, 44), (24 + sx * 20.5, 50), (24 + sx * 18, 57)], 4, 4)], '#7d8bab', depth=3); c.fill(ell(24 + sx * 18, 59, 4), '#f08a4c', depth=3)
    c.fill(smooth([(8, 44), (10, 37), (38, 37), (40, 44), (39, 58), (33, 65), (15, 65), (9, 58)]), M, depth=10)      # 鍋子一樣的身體
    c.fill(smooth([(14, 47), (34, 47), (35, 58), (30, 65), (18, 65), (13, 58)]), '#f4f0e6', depth=3)                 # 圍裙
    c.fill(rrect(19, 54, 29, 60, 2), '#ffb0a0', depth=1.5)
    c.fill(rrect(6.5, 35, 41.5, 40, 2.4), '#9fadc8', depth=2.5)                                                     # 鍋緣
    c.fill(rrect(7, 9, 41, 36, 11), M, depth=11); c.fill(rrect(11, 14.5, 37, 31.5, 7), '#1c2440', depth=3, lo=0, hi=3)
    for x in (18.5, 29.5): c.flat(ell(x, 22, 2.7, 3.6), '#6af0ff'); c.dot(x - 1.4, 20, '#ffffff'); c.dot(x - .4, 20, '#ffffff')
    c.dot(21.5, 27, '#6af0ff'); c.seg(22.5, 28, 25.5, 28, '#6af0ff'); c.dot(26.5, 27, '#6af0ff')
    for x in (14, 34): c.dot(x, 26, '#ff9ab0'); c.dot(x - 1, 26, '#ff9ab0')
    for sx in (-1, 1): c.fill(rrect(24 + sx * 18.5 - 2.5, 18, 24 + sx * 18.5 + 2.5, 28, 2), '#7d8bab', depth=2.5)
    c.fill(rrect(15, 6.5, 33, 10.5, 2), '#9fadc8', depth=2); c.fill(rrect(23, 3.5, 25, 7), '#7d8bab', depth=1); c.fill(ell(24, 3.2, 2.6), '#ff7a4a', depth=2.5)

def folk(c, st=0, body='#7fd060', cloak='#6a4a9a', tip='#d8ffb0', trim='#f2c14e', old=False, prop=None):
    """晶語族：額頭上長著結晶，手心會發光。"""
    for x in (16, 25.5): up = 2 if (st == 1 and x < 20) else 0; c.fill(rrect(x, 62, x + 7, 72.6 - up, 3), body, depth=3.5)
    c.fill(smooth([(15, 36), (24, 32), (33, 36), (38.5, 52), (39.5, 67), (24, 69.5), (8.5, 67), (9.5, 52)]), cloak, depth=9)
    c.fill([(22.6, 37), (25.4, 37), (28, 69), (20, 69)], mix(cloak, '#100818', .35), depth=2, line=False)
    c.path(smooth([(9.3, 64.5), (24, 66.8), (38.7, 64.5)], False), trim)
    for sx in (-1, 1): c.fill([limb([(24 + sx * 11, 41), (24 + sx * 15.5, 49), (24 + sx * 14, 55)], 7, 6.5)], cloak, depth=4); c.fill(ell(24 + sx * 14, 58, 3.3), body, depth=3); c.dot(24 + sx * 14 - .5, 57.6, tip); c.dot(24 + sx * 14 + .5, 57.6, tip)
    c.fill(smooth([(13, 35), (24, 38.5), (35, 35), (33.5, 40), (24, 43), (14.5, 40)]), cloak, depth=3, bias=.6); c.fill(ell(24, 40.6, 2.2), trim, depth=2)
    for x, y, l, hh, w in ((12.6, 14.5, -5.5, 9, 5), (18.4, 10, -2.2, 9.5, 5.4), (24.6, 9, .6, 8.6, 6), (30.6, 10.5, 3, 9, 5.2), (35.6, 15, 5.6, 8.5, 4.6)):
        c.fill([(x - w / 2, y + 2), (x - w / 2 + l * .55, y - hh * .55), (x + l, y - hh), (x + w / 2 + l * .6, y - hh * .5), (x + w / 2, y + 3)], tip, depth=2.6)
        c.seg(x + l * .3, y - hh * .1, x + l * .85, y - hh * .75, '#ffffff')
    c.fill(smooth([(10, 21), (12, 12), (24, 7.5), (36, 12), (38, 21), (34.5, 30), (24, 35.5), (13.5, 30)]), body, depth=11)
    X, Y = c.at(24, 21.4); w, h = max(2, round(6 * c.k)), max(3, round(8.6 * c.k)); d = max(1, round(3.4 * c.k)); D = '#1f1838'
    for sx in (-1, 1):                                                  # 大眼睛：左上亮點、下面紫光，圓角
        for i in range(w):
            for j in range(h):
                if i in (0, w - 1) and j in (0, h - 1) and w > 2 and not (i == (0 if sx > 0 else w - 1) and j == h - 1): continue
                c.pix(X + (d + i if sx > 0 else -1 - d - i), Y - h // 2 + j, D)
        x0 = X + (d if sx > 0 else -d - w); y0 = Y - h // 2
        c.pix(x0 + (1 if w > 2 else 0), y0 + (1 if h > 3 else 0), '#ffffff'); c.pix(x0 + w - 2 + (w == 2), y0 + h - 2 + (h == 3), '#a08cf4')
        if w > 3: c.pix(x0 + 1, y0 + 2, '#ffffff'); c.pix(x0 + 2, y0 + h - 2, '#a08cf4')
    m = mix(body, INK, .6); q = Y - h // 2 + h; [c.pix(X + i, q + 1, m) for i in (-1, 0)]
    if old: c.fill(smooth([(17, 30), (24, 32), (31, 30), (28, 41), (24, 47), (20, 41)]), '#eef2f8', depth=4); c.fill([limb([(43, 24), (43, 72)], 2.4)], '#8a5c3c', depth=2); c.fill([(43, 11), (47, 19), (43, 26), (39, 19)], '#ff9ac8', depth=4)

def player(c, st=0):
    W = '#eceff5'; O = '#f08a3c'; G = '#8f9ab4'
    c.fill(rrect(11, 31, 37, 56, 6), G, depth=5)
    legs(c, W, G, st=st, w=8.6); arms(c, W, O, st=st, cuff=O, w=8); torso(c, W, w=24)
    c.fill(rrect(12, 50, 36, 53), O, shade='cyl', line=False); c.fill(rrect(18, 40, 30, 47, 2), G, depth=2)
    for x, k in ((20, '#7dffb0'), (23.5, '#ffd24a'), (27, '#ff6a5a')): c.dot(x, 43, k); c.dot(x + 1, 43, k)
    c.fill(ell(24, 20, 17, 16.5), W, depth=14); c.fill(rrect(11.5, 11.5, 36.5, 29.5, 9), '#39405c', depth=2, bias=-1); c.fill(rrect(13, 13, 35, 28, 8), '#f0a030', depth=9, span=1.2)
    c.fill(ell(18, 17, 2.8, 1.6, -25), '#fff4d0', shade='flat', line=False, bias=2)
    for sx in (-1, 1): c.fill(ell(24 + sx * 16.6, 21, 2.4, 4), O, depth=2)

def victor(c, st=0):
    legs(c, '#2a2f48', '#1c1c28', st=st); arms(c, '#f4f4f8', SK['light'], st=st); torso(c, '#f4f4f8')
    c.fill(smooth([(15, 42), (33, 42), (35, 62), (13, 62)]), '#23283e', depth=5); c.fill([(20, 33), (28, 33), (26, 42), (22, 42)], '#23283e', depth=2)
    for y in (37, 40): c.dot(18, y, '#c8a040'); c.dot(30, y, '#c8a040')
    c.fill([(21, 33), (27, 33), (24, 38)], '#c8a040', depth=2)
    head(c, SK['light']); face(c, brow='#1c1c28', mouth='flat', blush=False)
    c.fill(smooth([(10.4, 21), (10.5, 10), (18, 4), (30, 3.4), (37.5, 9.5), (37.8, 21), (35.8, 15.5), (30, 11.5), (17, 11), (12.6, 15.5)]), '#2b2c40', depth=6)
    c.path([(16, 9), (22, 6.6), (29, 6.4)], '#5a6088')


# ================================================================ 其他居民
def hair_short(c, H, tuft=0):
    c.fill(smooth([(10.4, 22), (10.2, 11), (17, 4), (29, 3), (37.4, 9.5), (37.8, 22), (35.6, 16), (30, 12), (24, 14.5), (17, 11.5), (12.6, 17)]), H, depth=6)
    if tuft: c.fill(smooth([(20, 5), (23, -.5), (27, 2), (31, .5), (30, 6)]), H, depth=3, line=False)
def chef(c, st=0, scarf='#e0483c', skin=SK['light'], coat='#f6f4ee', stache=False, eye='#2a1c2c', apron='#e0483c'):
    legs(c, '#4a5066', '#33303c', st=st); arms(c, coat, skin, st=st); torso(c, coat)
    c.fill(smooth([(14.5, 47), (33.5, 47), (34, 60), (14, 60)]), apron, depth=4); c.fill(rrect(13, 46, 35, 48.5), apron, shade='hcyl', line=False)
    for x in (20, 28):
        for y in (39, 43): c.dot(x, y, '#c8a86a'); c.dot(x + .9, y, '#c8a86a')
    c.fill([(17, 32.5), (31, 32.5), (27, 38), (24, 40.5), (21, 38)], scarf, depth=3)
    head(c, skin); face(c, brow='#4a2e22', eye=eye, mouth='smile' if not stache else 'grin')
    c.fill(smooth([(11, 20), (11, 13), (24, 11), (37, 13), (37, 20), (34, 15.5), (24, 14), (14, 15.5)]), '#5a3826', depth=3)
    if stache: c.fill(smooth([(16, 27), (20, 25), (24, 26.5), (28, 25), (32, 27), (28, 29), (24, 28), (20, 29)]), '#3a2620', depth=2)
    c.fill([ell(16, 5, 6.5, 5.5), ell(24, 2.5, 7.5, 6), ell(32, 5, 6.5, 5.5), rrect(14, 5, 34, 13)], '#fbfaf6', depth=6); c.fill(rrect(12.5, 10, 35.5, 15, 1.6), '#e8e4da', shade='cyl')
def guoba(c, st=0):
    """鍋巴：粗眉毛、紅頭巾、手上永遠拿著鍋子。"""
    chef(c, st, scarf='#2f5a9a', skin=SK['tan'], coat='#e8553a', apron='#f4efe2', stache=True); 
    c.fill([limb([(41, 52), (49, 47)], 2.6)], '#5a3a28', depth=2); c.fill(ell(52, 43, 6.6, 5.4, -20), '#4a4e60', depth=3); c.fill(ell(52, 42.4, 4.8, 3.6, -20), '#2c2f3e', depth=2); c.fill(ell(52, 42, 2.6, 1.8), '#ffd86a', depth=2)
def farmer(c, st=0):
    """小禾：草帽、兩條辮子、吊帶褲，手上捧著一株苗。"""
    H = '#4a3024'; legs(c, '#5a7a4a', '#7a4e34', st=st)
    for sx in (-1, 1): c.fill([limb([(24 + sx * 12.5, 24), (24 + sx * 14.5, 33), (24 + sx * 13, 41)], 5.4, 3.4)], H, depth=3); c.fill(ell(24 + sx * 13.2, 39, 2.4, 1.7), '#ffb0a0', depth=1.5)
    arms(c, '#f6e6b8', SK['pale'], st=st); torso(c, '#f6e6b8'); c.fill(rrect(15.5, 43, 32.5, 60, 4), '#5a7a4a', depth=6)
    for x in (16.5, 28): c.fill(rrect(x, 33, x + 3.4, 45), '#5a7a4a', depth=1.5); c.dot(x + 1.2, 44, '#ffe08a')
    c.fill(rrect(20, 47, 28, 53, 1.5), '#6c9058', depth=2)
    head(c, SK['pale']); face(c, mouth='smile'); c.fill(smooth([(10.8, 23), (11, 12), (24, 8), (37, 12), (37.2, 23), (33, 15.5), (27, 17), (24, 14.5), (20, 17), (15, 15.5)]), H, depth=5)
    c.fill(ell(24, 12.6, 21, 4.6), '#e8c068', depth=4); c.fill(smooth([(13, 12), (15, 3), (24, 0), (33, 3), (35, 12), (24, 14)]), '#f0cc78', depth=7); c.fill(smooth([(13.4, 9), (24, 11.6), (34.6, 9), (35, 12), (24, 14.4), (13, 12)]), '#d85a4a', depth=2, line=False)
    c.fill(rrect(18, 53, 30, 60, 2), '#b8653e', depth=3); c.fill([limb([(24, 54), (24, 47)], 1.8)], '#5aa84a', depth=1); c.fill(ell(20.6, 46, 3.6, 2.2, 25), '#7fd060', depth=2); c.fill(ell(27.4, 45.6, 3.6, 2.2, -25), '#7fd060', depth=2)
    for x in (16.6, 31.4): c.fill(ell(x, 56.6, 3), SK['pale'], depth=3)
def kid(c, st=0):
    """小豆：青綠色帽子、大背包，肩膀旁邊飛著無人機小咻。"""
    c.fill(rrect(11.5, 33, 36.5, 54, 6), '#4a86c8', depth=5); legs(c, '#5a6a9a', '#ff8a3c', st=st); arms(c, '#ffd24a', SK['light'], st=st); torso(c, '#ffd24a'); c.fill(rrect(12.5, 43, 35.5, 47), '#ffffff', shade='cyl', line=False)
    c.fill(star(24, 40.5, 4, 1.8), '#ff7a4a', depth=1.5)
    head(c, SK['light'], rx=13.6, ry=13); face(c, mouth='grin', brow='#6a3a22', wide=5.6)
    c.fill(smooth([(10.6, 24), (11, 14), (37, 14), (37.4, 24), (34, 17), (28, 19), (22, 16.5), (15, 19)]), '#7a4428', depth=4)
    c.fill(smooth([(10, 15), (12, 5), (24, 1.5), (36, 5), (38, 15), (24, 13)]), '#2aa79a', depth=8); c.fill(smooth([(18, 13), (30, 12.6), (42, 14.5), (41, 18), (30, 16.6), (19, 17)]), '#1f8a86', depth=3); c.fill(ell(24, 7.6, 3.6), '#ffffff', depth=2)
def xiaoxiu(c, x=50, y=16):
    c.fill(rrect(x - 4.5, y - 3, x + 4.5, y + 4, 2.6), '#e8eef8', depth=3); c.fill(ell(x, y + .6, 2.2), '#59d8f0', depth=2); c.seg(x - 8, y - 4, x - 3, y - 4, '#8f9ab4'); c.seg(x + 2, y - 4, x + 7, y - 4, '#8f9ab4'); c.seg(x - 5, y - 4, x - 5, y - 2, '#5c667e'); c.seg(x + 5, y - 4, x + 5, y - 2, '#5c667e')
def mechanic(c, st=0):
    """芮塔：護目鏡推到頭上，扛著大扳手。"""
    H = '#5a3a2c'; c.fill([limb([(33, 10), (41, 14), (42, 24)], 6.5, 3)], H, depth=3)
    legs(c, '#4f6a86', '#4a3a34', st=st); arms(c, '#4f6a86', '#8a5a3a', st=st, cuff='#38506a'); torso(c, '#4f6a86'); c.fill([(20, 33), (28, 33), (24, 41)], '#f0ece4', depth=2); c.seg(24, 41, 24, 55, '#2c4058')
    c.fill(rrect(12.5, 51, 35.5, 54.6), '#7a4e34', shade='cyl', line=False); c.fill(rrect(27, 44, 33, 49, 1), '#5f7c98', depth=1.5); c.fill(ell(16.5, 41, 2.6), '#e0483c', depth=2)
    head(c, SK['light']); face(c, mouth='flat', brow='#4a2e22'); c.dot(31, 28, '#8a7a78'); c.dot(32, 28, '#8a7a78')
    hair_short(c, H); c.fill(rrect(11, 9.6, 37, 13.2), '#3a3440', shade='cyl')
    for x in (18.4, 29.6): c.fill(ell(x, 11, 5, 4), '#c89a4a', depth=3); c.fill(ell(x, 11, 3.4, 2.6), '#8ae0f0', depth=2)
    c.fill([limb([(41, 56), (45, 40)], 3.6)], '#b8c2d6', depth=2); q = c.mask(ell(46, 36, 5.6)) & ~c.mask([(44, 27), (50, 28), (48, 37), (45, 36)]); c.fill(q, '#b8c2d6', depth=3)
def miner(c, st=0):
    """布洛克：橘色的重裝採礦服。"""
    O, G = '#e07a2c', '#4a4658'; up = 3 if st else 0
    for i, x in enumerate((9.5, 25)): u = up if i == 0 else 0; c.fill(rrect(x, 52, x + 13.5, 68 - u, 4), O, depth=6); c.fill(rrect(x - 1, 64 - u, x + 14.5, 72.6 - u, 4), G, depth=5)
    for sx in (-1, 1): c.fill([limb([(24 + sx * 17, 38), (24 + sx * 21, 48), (24 + sx * 20, 55)], 10, 9)], O, depth=5); c.fill(ell(24 + sx * 20, 58, 5.4), G, depth=4)
    c.fill(rrect(6, 30, 42, 58, 10), O, depth=11); c.fill(rrect(15, 40, 33, 54, 3), G, depth=3); c.fill(ell(24, 47, 4), '#ffd24a', depth=4)
    for sx in (-1, 1): c.fill(ell(24 + sx * 18, 35, 7.6, 7), O, depth=7, bias=.4)
    c.fill(smooth([(9, 22), (11, 9), (24, 3), (37, 9), (39, 22), (35, 33), (24, 36), (13, 33)]), O, depth=12); c.fill(smooth([(12, 21), (15, 14), (33, 14), (36, 21), (33, 28), (24, 30), (15, 28)]), '#2c2430', depth=3); v = smooth([(14, 21), (16.5, 16), (31.5, 16), (34, 21), (31.4, 26), (24, 27.6), (16.6, 26)]); c.fill(v, '#ffc23a', depth=6, span=1.2)
    for sx in (-1, 1): c.fill(rrect(24 + sx * 5 - 1, 19.4, 24 + sx * 5 + 1, 23.4, .8), '#5a2a1c', shade='flat', line=False)
    c.fill(rrect(19, 28.5, 29, 34, 2.4), G, depth=3); c.fill(ell(24, 7.6, 3.6, 3), '#fff2b8', depth=3)
def pick(c, x=49, y=24): c.fill([limb([(x, y + 38), (x, y)], 2.8)], '#8a5c3c', depth=2); c.fill(smooth([(x - 13, y + 6), (x - 6, y - 2), (x, y - 4), (x + 6, y - 2), (x + 12, y + 6), (x, y + 1)]), '#b8c2d6', depth=3)
def officer(c, st=0):
    """韓副官：制服筆挺，手上抱著平板。"""
    U = '#34508a'; legs(c, '#263254', '#1c1c28', st=st); arms(c, U, SK['pale'], st=st, cuff='#f2c14e'); torso(c, U); c.fill([(20.5, 33), (27.5, 33), (24, 39)], '#f4f4f8', depth=1.5); c.seg(24, 39, 24, 55, '#1f3260')
    for y in (42, 46, 50): c.dot(26.5, y, '#ffe08a'); c.dot(21, y, '#ffe08a')
    for sx in (-1, 1): c.fill(rrect(24 + sx * 9.4 - 3, 33.4, 24 + sx * 9.4 + 3, 36.4, 1), '#f2c14e', depth=1.5)
    c.fill(rrect(12.5, 52, 35.5, 55), '#1c1c28', shade='cyl', line=False); c.fill(rrect(27.5, 40.5, 32.5, 43, .5), '#e0483c', depth=1)
    head(c, SK['pale']); face(c, mouth='flat', brow='#1c1820', blush=False); c.fill(smooth([(10.6, 22), (11, 12), (37, 12), (37.4, 22), (35, 16.4), (13, 16.4)]), '#26222e', depth=4)
    c.fill(smooth([(8.6, 12), (11, 4), (24, .6), (37, 4), (39.4, 12), (24, 10)]), U, depth=6); c.fill(rrect(11, 9.6, 37, 13.6, 1), '#263254', shade='cyl'); c.fill(smooth([(12, 13), (36, 13), (34, 17), (24, 18.6), (14, 17)]), '#1c1c28', depth=3); c.fill(star(24, 6.6, 3.2, 1.5), '#f2c14e', depth=1.5)
def tablet(c, x=40, y=50): c.fill(rrect(x - 6, y - 8, x + 6, y + 8, 1.6), '#2c3040', depth=2); c.fill(rrect(x - 4.4, y - 6.4, x + 4.4, y + 5.4, .6), '#59c8f0', shade='v'); c.seg(x - 3, y - 4, x + 2, y - 4, '#ffffff'); c.seg(x - 3, y - 2, x + 3, y - 2, '#c8f2ff'); c.seg(x - 3, y, x, y, '#c8f2ff')
def scientist(c, st=0):
    """艾克斯博士：從頭到腳的防護服，抱著發光的標本罐。"""
    W, T = '#eef4f6', '#2fb8b0'; c.fill(rrect(11, 31, 37, 55, 6), '#8f9ab4', depth=5); legs(c, W, T, st=st, w=8.6); arms(c, W, T, st=st, w=8); torso(c, W, w=24); c.fill(rrect(22.4, 34, 25.6, 57), T, shade='flat', line=False)
    c.fill(ell(24, 20, 16.4, 16), W, depth=13); c.fill(smooth([(11, 20), (13, 12), (24, 9), (35, 12), (37, 20), (33, 28), (24, 31), (15, 28)]), '#24424e', depth=3); v = smooth([(12.8, 20), (15, 13.6), (24, 11), (33, 13.6), (35.2, 20), (31.8, 26.6), (24, 29), (16.2, 26.6)]); c.fill(v, '#38c8c0', depth=8)
    for sx in (-1, 1): c.fill(ell(24 + sx * 5.4, 20, 2.6, 3.4), '#eaffff', shade='flat', line=False); c.fill(ell(24 + sx * 5.4 + .6, 20.6, 1.2, 1.8), '#14303a', shade='flat', line=False)
    c.fill([(16, 14), (20, 12), (17, 24), (14.6, 21)], '#d8ffff', shade='flat', clip=v, line=False, ao=False)
    for sx in (-1, 1): c.fill(ell(24 + sx * 16, 21, 2.6, 4.4), T, depth=2)
def jar(c, x=41, y=48): c.fill(rrect(x - 6, y - 7, x + 6, y + 9, 3), '#9ae8ff', depth=4); c.fill(smooth([(x - 3, y + 6), (x - 2, y - 2), (x, y - 4), (x + 2, y - 1), (x + 3, y + 6)]), '#5aff9a', depth=2, line=False); c.fill(rrect(x - 5, y - 10, x + 5, y - 6, 1.4), '#8f9ab4', depth=2); c.seg(x - 4, y - 4, x - 4, y + 4, '#ffffff')
def traveler(c, st=0):
    """諾亞：皮外套、圍巾，背著捲起來的睡袋。"""
    c.fill(rrect(9, 30, 39, 54, 7), '#6a7a4a', depth=6); c.fill(rrect(8, 26, 40, 34, 4), '#c8a868', depth=4); legs(c, '#5a5468', '#5a3a2a', st=st); arms(c, '#8a5a36', SK['tan'], st=st, cuff='#e8d4a8'); torso(c, '#8a5a36'); c.fill([(20, 33), (28, 33), (27.4, 57), (20.6, 57)], '#e8dcc0', depth=3); c.fill(rrect(12.5, 52, 35.5, 54.6), '#4a2e22', shade='cyl', line=False)
    head(c, SK['tan']); face(c, brow='#4a2e1e', mouth='smile')
    c.fill(smooth([(13, 33), (24, 36), (35, 33), (36, 38), (24, 42), (12, 38)]), '#d8553c', depth=4); c.fill([(28, 39), (34, 38), (35, 52), (30, 53)], '#d8553c', depth=3)
    hair_short(c, '#6a4228', 1); c.fill(smooth([(18, 29), (24, 31), (30, 29), (29, 33), (24, 34.5), (19, 33)]), '#6a4228', depth=2, line=False)
def mug(c, x=41, y=52): c.fill(rrect(x - 4, y - 5, x + 4, y + 4, 1.4), '#4a8ac8', depth=3); c.fill(ell(x + 5, y - .6, 2.4, 2.8), '#4a8ac8', depth=1.5); c.path(smooth([(x, y - 8), (x + 1.4, y - 11), (x - .8, y - 14)], False, 4), '#ffffff')
def gray(c, st=0, fake=False):
    """葛雷：灰頭髮、三件式西裝、紅領帶、單眼鏡。"""
    S0 = '#3c3a4e' if not fake else '#7a5a3c'; legs(c, '#2c2a3a', '#1c1a24', st=st); arms(c, S0, SK['light'], st=st, cuff='#f4f4f8'); torso(c, S0); c.fill([(19.6, 33), (28.4, 33), (24, 46)], '#f4f4f8', depth=2); c.fill([(22.8, 35.6), (25.2, 35.6), (26, 43), (24, 46), (22, 43)], '#c8353c', depth=1.5)
    for p in ([(19, 33), (24, 47), (17.6, 42)], [(29, 33), (24, 47), (30.4, 42)]): c.fill(p, S0, depth=2, bias=.7)
    c.dot(24, 50, '#d8c08a'); c.dot(24, 53, '#d8c08a'); c.fill(rrect(28.4, 40, 32, 42, .4), '#f4f4f8', depth=1)
    head(c, SK['light']); face(c, mouth='flat', brow='#8a8a98', blush=False)
    if not fake:
        c.fill(smooth([(10.4, 24), (10.2, 12), (17, 5), (28, 3.4), (37.2, 10), (37.8, 24), (35.8, 16), (31, 10.4), (22, 12), (15, 11), (12.6, 17)]), '#aab0c0', depth=6)
        for a in range(0, 360, 14): c.dot(29.4 + 4 * math.cos(math.radians(a)), 23.6 + 3.8 * math.sin(math.radians(a)), '#e8c060')
        c.path([(33, 25), (34.4, 29), (34, 34)], '#e8c060')
    else:
        c.fill(smooth([(10.6, 24), (11, 13), (37, 13), (37.4, 24), (35, 18), (13, 18)]), '#aab0c0', depth=4); c.fill(ell(24, 12.6, 18, 3.6), '#5a4030', depth=3); c.fill(smooth([(14, 12), (15, 3), (24, 1), (33, 3), (34, 12), (24, 13.6)]), '#6a4c38', depth=6); c.fill(rrect(14.6, 9, 33.4, 12), '#c8353c', shade='cyl', line=False)
        c.fill(smooth([(14.6, 26), (19, 25), (24, 27), (29, 25), (33.4, 26), (32, 30), (27, 30), (24, 29), (21, 30), (16, 30)]), '#2a2024', depth=3)
def hatman(c, st=0):
    """王先生：帽子壓低、領子立起來，只看得到鼻子。"""
    K = '#5a4c44'; legs(c, '#2a2f48', '#1c1c28', st=st); arms(c, K, SK['light'], st=st); torso(c, K); c.fill([(14, 40), (34, 40), (36.6, 63), (11.4, 63)], K, depth=7); c.seg(24, 41, 24, 62, '#362c28')
    for y in (45, 50, 55): c.dot(27, y, '#d8b060')
    head(c, SK['light'], cy=22); c.seg(21.4, 29.4, 26.6, 29.4, '#a04a44'); c.dot(23.6, 25.6, '#c88a66'); c.dot(24.4, 25.6, '#c88a66')
    for p in ([(10, 38), (12, 27), (20, 34), (18, 42)], [(38, 38), (36, 27), (28, 34), (30, 42)]): c.fill(p, K, depth=4, bias=.5)
    c.fill(rrect(12, 13, 36, 22, 3), '#1e1a26', shade='flat', line=False); c.fill(ell(24, 16.4, 19.6, 4), '#3a3a50', depth=3); c.fill(smooth([(13.4, 16), (14.4, 3.6), (20, 1.4), (24, 3.4), (28, 1.4), (33.6, 3.6), (34.6, 16), (24, 17.6)]), '#44445c', depth=7); c.fill(rrect(13.6, 11, 34.4, 14.6), '#c8353c', shade='cyl', line=False)
def settler(c, st=0, shirt='#5a9ac8', H='#8a5a34', skin=SK['light']):
    legs(c, '#6a6478', '#4a3a34', st=st); arms(c, shirt, skin, st=st); torso(c, shirt); c.fill([(20, 33), (28, 33), (24, 38)], '#f4f0e6', depth=1.5); c.fill(rrect(12.5, 45, 35.5, 48), '#f4f0e6', shade='cyl', line=False); c.fill([limb([(15, 34), (32, 56)], 2.6)], '#8a5c3c', depth=1); c.fill(rrect(28, 51, 37, 60, 2), '#a87044', depth=3)
    head(c, skin); face(c, brow=None, mouth='smile'); hair_short(c, H)
def survey(c, st=0, B='#3f72b8', skin=SK['tan'], H='#3a2620', W='#e4e6ec'):
    """勘測隊員：工作服、開著面罩的頭盔。"""
    c.fill(rrect(12, 32, 36, 55, 6), '#8f9ab4', depth=5); legs(c, W, B, st=st, w=8.6); arms(c, W, B, st=st, w=8, cuff=B); torso(c, W, w=24); c.fill(rrect(12, 49, 36, 52), B, shade='cyl', line=False); c.fill(rrect(27, 38, 33, 42, 1), '#ffd24a', depth=1.5)
    c.fill(ell(24, 20, 17, 16.5), W, depth=14); c.fill(ell(24, 21.4, 12.6, 11.4), '#2c3450', depth=2); f = ell(24, 21.8, 11, 10); c.fill(f, skin, depth=9, gain=.6); face(c, cy=20, mouth='smile', wide=4.8); c.fill(smooth([(13.4, 19), (16, 11), (32, 11), (34.6, 19), (28, 15.4), (20, 15.4)]), H, depth=3, clip=f)
    c.fill([(29, 13), (32, 14.6), (34, 22), (32, 26)], '#ffffff', shade='flat', clip=f, line=False, ao=False); c.fill(rrect(10, 5.6, 38, 10, 2), B, depth=2)
def robot(c, st=0, M='#aab6cc', eye='#ffb03a'):
    for x in (15.5, 26): c.fill(rrect(x, 60, x + 6.5, 69), '#5c667e', depth=2); c.fill(rrect(x - 2, 67, x + 8.5, 72.6, 2), '#7d8bab', depth=3)
    for sx in (-1, 1): c.fill([limb([(24 + sx * 14, 40), (24 + sx * 18, 47), (24 + sx * 16, 54)], 4)], '#5c667e', depth=2); c.fill(rrect(24 + sx * 16 - 4, 53, 24 + sx * 16 + 4, 59, 2), '#7d8bab', depth=3)
    c.fill(rrect(10, 34, 38, 62, 5), M, depth=8); c.fill(rrect(15, 40, 33, 52, 2), '#1c2440', depth=2); c.path([(17, 47), (20, 47), (22, 43), (24, 50), (26, 45), (27, 47), (31, 47)], '#7dffb0')
    for x, k in ((17, '#ff6a5a'), (21, '#ffd24a'), (25, '#7dffb0')): c.fill(ell(x, 57, 1.5), k, depth=1)
    c.fill(rrect(20, 29, 28, 36), '#5c667e', depth=3); c.fill(rrect(9, 9, 39, 31, 5), M, depth=8); c.fill(rrect(13, 13.5, 35, 26, 3), '#1c2440', depth=2)
    for x in (18.6, 29.4): c.flat(rrect(x - 2.6, 16.6, x + 2.6, 22), eye); c.dot(x - 2, 17, '#fff0c0'); c.dot(x - 1, 17, '#fff0c0')
    for x in range(18, 31, 3): c.seg(x, 28, x, 29.4, '#5c667e')
    c.fill([limb([(24, 9), (24, 4)], 1.8)], '#5c667e', depth=1); c.fill(ell(24, 3, 2.4), '#59d8f0', depth=2)
    for sx in (-1, 1): c.fill(rrect(24 + sx * 16.6 - 2, 15, 24 + sx * 16.6 + 2, 24, 1.4), '#7d8bab', depth=2)
def crew(c, st=0, suit='#e08a3c', trim='#f4ead0', skin=SK['light'], H='#4a3024', style='short', mouth='smile'):
    """軌道站的人：沒戴頭盔的工作服。style 決定頭髮和配件。"""
    if style == 'long': c.fill(smooth([(10, 20), (12, 8), (24, 3.5), (36, 8), (38, 20), (37, 36), (31, 39), (17, 39), (11, 36)]), H, depth=7)
    if style == 'tail': c.fill([limb([(33, 10), (42, 15), (42, 28)], 6.5, 3)], H, depth=3)
    legs(c, suit, '#33303c', st=st); arms(c, suit, skin, st=st, cuff=trim); torso(c, suit, w=22); c.fill([(20.4, 33), (27.6, 33), (24, 39)], '#f4f4f8', depth=1.5); c.seg(24, 39, 24, 56, mix(suit, INK, .5))
    c.fill(rrect(12.5, 51, 35.5, 54), trim, shade='cyl', line=False); c.fill(rrect(27, 41, 33, 45, 1), trim, depth=1.5); c.dot(17, 42, '#7dffb0'); c.dot(18, 42, '#7dffb0')
    head(c, skin); face(c, mouth=mouth, brow=H if style != 'bald' else '#6a5a50', glasses='#2a2440' if style == 'bald' else None)
    if style in ('short', 'beard', 'headset'): hair_short(c, H, 1 if style == 'short' else 0)
    if style in ('long', 'tail'): c.fill(smooth([(10.4, 23), (11, 11), (19, 4.6), (29, 4), (37, 10), (37.8, 23), (34.6, 15), (27, 12), (18, 14.4), (13, 17)]), H, depth=6)
    if style == 'beard': c.fill(smooth([(12.6, 25), (17, 27.4), (24, 26), (31, 27.4), (35.4, 25), (33, 33), (24, 36.6), (15, 33)]), H, depth=4); c.seg(22, 29.6, 26, 29.6, '#a04a44')
    if style == 'bald': c.fill(smooth([(10.6, 24), (10.6, 17), (13, 15.6), (13.6, 23)]), H, depth=2); c.fill(smooth([(37.4, 24), (37.4, 17), (35, 15.6), (34.4, 23)]), H, depth=2)
    if style == 'cap': c.fill(smooth([(10.6, 22), (11, 13), (37, 13), (37.4, 22), (35, 17), (13, 17)]), H, depth=3); c.fill(smooth([(10, 14), (12.6, 4.6), (24, 1.6), (35.4, 4.6), (38, 14), (24, 12)]), trim, depth=7); c.fill(smooth([(12, 13), (36, 13), (35, 17), (24, 18.4), (13, 17)]), mix(suit, INK, .35), depth=3); c.fill(star(24, 7.4, 3, 1.4), suit, depth=1.5)
    if style == 'headset': c.path(smooth([(9.6, 21), (12, 6), (24, 1.8), (36, 6), (38.4, 21)], False), '#2c3040'); c.fill(ell(9.8, 22, 3, 4), '#2c3040', depth=2); c.fill(ell(38.2, 22, 3, 4), '#2c3040', depth=2); c.path([(10, 25), (13, 30), (19, 31)], '#2c3040')
def sit(im, hip=70):
    """坐著：身體往下移，腿縮成一半（垂在椅子前面）。"""
    w, h = im.size; hip = int(hip / 92 * h) // Z * Z; low = im.crop((0, hip, w, h)); n = (h - hip) * 5 // 11 // Z * Z; low = low.resize((w // Z, n // Z), 0).resize((w // Z * Z, n), 0); o = Image.new('RGBA', (w, h)); o.paste(low, (0, h - n)); top = im.crop((0, 0, w, hip)); o.alpha_composite(top, (0, h - n - hip)); return o
def alien(c, st=0, body='#6ac85a', suit='#3f5fb0', eyes=2, spots='#a8f07a'):
    """外星來的客人（不是晶語族）：圓圓的頭、一條天線、亮亮的眼睛。"""
    legs(c, suit, '#2c3450', st=st, y=56, w=7); arms(c, suit, body, st=st, w=6.4); torso(c, suit, w=21); c.fill(rrect(14, 48, 34, 51), '#ffd24a', shade='cyl', line=False); c.fill(ell(24, 41, 3), '#ffd24a', depth=2)
    c.fill([limb([(24, 8), (25, 2), (30, 0)], 1.8)], body, depth=1); c.fill(ell(31, 1.6, 2.6), '#ffe08a', depth=2)
    c.fill(smooth([(8, 20), (12, 9), (24, 6), (36, 9), (40, 20), (35, 30), (24, 34), (13, 30)]), body, depth=12)
    for x, y, r in ((14, 12.6, 1.7), (33.6, 11.6, 2), (37, 18, 1.4), (11.6, 21, 1.3)): c.fill(ell(x, y, r), spots, depth=1.5, line=False)
    xs = {1: (24,), 2: (17, 31), 3: (14.6, 24, 33.4)}[eyes]
    for x in xs:
        X, Y = c.at(x, 20); r = 3 if eyes < 3 else 2
        for p in range(-r, r):
            for q in range(-r, r):
                if r == 3 and p in (-3, 2) and q in (-3, 2): continue
                c.pix(X + p, Y + q, '#ffffff')
        for p in (-1, 0):
            for q in ((-1, 0, 1) if r == 3 else (-1, 0)): c.pix(X + p, Y + q, '#2a1c4a')
        c.pix(X - 1, Y - 1, '#8a7ac8')
    c.path(smooth([(18, 28), (24, 30.4), (30, 28)], False, 5), mix(body, INK, .65))
def deleg1(c, st=0):
    U = '#7c8294'; legs(c, '#3c4256', '#22222c', st=st); arms(c, U, SK['pale'], st=st, cuff='#e8c060'); torso(c, U); c.fill([(20, 33), (28, 33), (24, 41)], '#f4f4f8', depth=1.5); c.fill([(23, 35), (25, 35), (25.6, 41), (24, 43), (22.4, 41)], '#34508a', depth=1.5); c.fill(ell(16.6, 41, 2.8), '#59b0f0', depth=2); c.dot(16, 40, '#6ac86a'); c.dot(17, 42, '#6ac86a')
    for sx in (-1, 1): c.fill(rrect(24 + sx * 9.4 - 3, 33.4, 24 + sx * 9.4 + 3, 36.2, 1), '#e8c060', depth=1.5)
    head(c, SK['pale']); face(c, mouth='smile', brow='#b8bcc8', blush=False); hair_short(c, '#d4d8e2'); c.path([(17, 30), (20, 31)], '#d8a888'); c.path([(31, 30), (28, 31)], '#d8a888')
def deleg2(c, st=0):
    H = '#1f1a26'; c.fill(smooth([(10, 20), (13, 7), (24, 3.5), (35, 7), (38, 20), (37.4, 32), (32, 36), (16, 36), (10.6, 32)]), H, depth=8); legs(c, '#4a4660', '#22222c', st=st); arms(c, '#b85a6a', SK['dark'], st=st); torso(c, '#b85a6a'); c.fill([(20, 33), (28, 33), (26, 57), (22, 57)], '#f4ead8', depth=2)
    head(c, SK['dark']); face(c, mouth='smile', glasses='#f2c14e', brow='#1f1a26', blush=False); c.fill(smooth([(10.4, 23), (11, 11), (19, 5), (29, 4.6), (37, 10), (37.6, 23), (34, 13.6), (24, 11.6), (14, 13.6)]), H, depth=5)
def deleg3(c, st=0):
    legs(c, '#5a5468', '#3a2c28', st=st); arms(c, '#a89a6a', SK['light'], st=st); torso(c, '#a89a6a')
    for p in ([(13, 34), (20, 34), (21, 57), (13, 57)], [(35, 34), (28, 34), (27, 57), (35, 57)]): c.fill(p, '#8a7c50', depth=3)
    c.fill([limb([(17, 34), (22, 46)], 1.6)], '#3a3440', depth=1); c.fill(rrect(18, 45, 29, 53, 1.4), '#3a3440', depth=2); c.fill(ell(23.6, 49, 3), '#8ae0f0', depth=2)
    head(c, SK['light']); face(c, mouth='grin', brow='#7a4a2a'); c.fill(smooth([(10.6, 24), (11, 14), (37, 14), (37.4, 24), (35, 17.6), (13, 17.6)]), '#b06a34', depth=3); c.fill(smooth([(10, 15), (12, 5), (24, 2), (36, 5), (38, 15), (24, 13)]), '#4a8a6a', depth=8); c.fill(smooth([(12, 14), (24, 12.6), (36, 14), (34, 18), (24, 17), (14, 18)]), '#3a7058', depth=3)

# ================================================================ 主角：背面、側面
def player_up(c, st=0):
    W, O, G = '#eceff5', '#f08a3c', '#8f9ab4'; legs(c, W, G, st=st, w=8.6); arms(c, W, O, st=st, cuff=O, w=8); torso(c, W, w=24); c.fill(ell(24, 20, 17, 16.5), W, depth=14)
    for sx in (-1, 1): c.fill(ell(24 + sx * 16.6, 21, 2.4, 4), O, depth=2)
    c.fill(rrect(18, 10, 30, 13.6, 1.6), O, depth=2); c.fill(rrect(12.4, 31, 35.6, 55, 5), '#aab4cc', depth=6); c.fill(rrect(16, 35, 23, 49, 3), G, depth=3.4); c.fill(rrect(25, 35, 32, 49, 3), G, depth=3.4); c.fill(rrect(20, 51, 28, 53.4, 1), O, depth=1)
def player_side(c, st=0, gun=False, jet=False, back=True):
    """朝右。gun＝拿著採礦雷射。"""
    W, O, G = '#eceff5', '#f08a3c', '#8f9ab4'
    A = {0: ((0, 0), (0, 0)), 1: ((-6, 2), (7, 0)), 2: ((4, 0), (-3, 3.5)), 3: ((-5, 3), (3, 1))}[3 if jet else st]
    for i, (dx, up) in enumerate(A):
        x = 21.4 + i * 1.6; c.fill([limb([(x, 53), (x + dx * .55, 60), (x + dx, 67 - up)], 8.4, 8)], W, depth=4, bias=-1 if i == 0 else 0); c.fill(smooth([(x + dx - 5, 65 - up), (x + dx + 3, 65 - up), (x + dx + 7.4, 69.6 - up), (x + dx + 7, 72.6 - up), (x + dx - 5, 72.6 - up)]), G, depth=4, bias=-.7 if i == 0 else 0)
    c.fill(rrect(7.4, 31, 19, 56, 4.6), '#aab4cc', depth=5); c.fill(rrect(9, 26.5, 13.6, 33, 2), G, depth=2); c.fill(rrect(8.4, 53, 15, 58.6, 2), O, depth=2.4)
    c.fill(rrect(14, 33, 32.6, 57, 7), W, depth=7); c.fill(rrect(14, 50, 32.6, 53), O, shade='cyl', line=False)
    c.fill(ell(23.6, 20, 16.4, 16.4), W, depth=14); c.fill(smooth([(22, 12), (36, 11), (40.4, 20), (37, 28.6), (23, 29), (20, 20)]), '#39405c', depth=2, bias=-1); c.fill(smooth([(23.6, 13.6), (35, 12.8), (38.8, 20), (35.6, 27.2), (24.4, 27.4), (21.8, 20)]), '#f0a030', depth=8, span=1.2); c.fill(ell(27, 17, 2.8, 1.6, -20), '#fff4d0', shade='flat', line=False, bias=2); c.fill(ell(13.6, 21, 3.6, 5), O, depth=3)
    if gun:
        c.fill(rrect(27, 41, 45, 47.4, 2), '#5c667e', depth=3); c.fill(rrect(43, 42, 47.6, 46.4, 1), '#59d8f0', depth=2); c.fill(rrect(30, 38.4, 38, 42, 1.4), G, depth=2); c.fill([limb([(33, 46), (32, 51)], 3.4)], '#3a4056', depth=2); c.fill([limb([(21, 39), (24, 47), (32, 47.4)], 7.4, 6.4)], W, depth=4); c.fill(ell(33.4, 47.4, 3.6), O, depth=3)
    else:
        s = {0: 0, 1: 5, 2: -4}[st]; c.fill([limb([(22, 38), (22 + s * .5, 46), (22.6 + s, 52.4)], 8, 7)], W, depth=4); c.fill(ell(22.8 + s * 1.05, 55, 3.6), O, depth=3)

FOLK = {'咕嚕': dict(body='#7fd060', cloak='#6a4a9a', tip='#d8ffb0'), '長老': dict(body='#a8c4e0', cloak='#2f6a64', tip='#e8f8ff', old=True), 'lulu': dict(body='#f08ab0', cloak='#3a8a8a', tip='#ffe0f0'), 'shi': dict(body='#7f98b8', cloak='#7a5a40', tip='#d8e8ff', old=True), 'mimi': dict(body='#f0d870', cloak='#b8506a', tip='#fff8c8'), 'ayin': dict(body='#b090f0', cloak='#3f5fb0', tip='#f0e4ff'), 'hui': dict(body='#9ab0a8', cloak='#55505e', tip='#e0f4ec'), 'guang': dict(body='#8ae0f0', cloak='#d89a3c', tip='#f0ffff'), 'stone': dict(body='#a8d0a0', cloak='#5a6a88', tip='#ecffe0')}
def make(fn, st=0, w=48, h=74, k=1., extra=None, dx=0, dy=0, **kw):
    c = Px(w, h, k, dx, dy, pad=True); fn(c, st, **kw)
    if extra: extra(c)
    return c.image()
def build():
    ch = lambda im, n: save(im, 'World', 'Chars', n)
    def pair(n, fn, **kw):
        for i in (0, 1): ch(make(fn, i, **kw), '%s_%d' % (n, i))
    for n, fn in (('npc_lia', lia), ('npc_ade', ade), ('npc_mira', mira), ('npc_kettle', kettle), ('npc_gray', gray), ('deleg_0', deleg1), ('deleg_1', deleg2), ('deleg_2', deleg3)): pair(n, fn)
    pair('npc_elder', folk, **FOLK['長老'])
    for n in ('lulu', 'shi', 'ayin', 'hui'): pair('vil_' + n, folk, **FOLK[n])
    for n in ('mimi', 'guang', 'stone'): pair('vil_' + n, folk, w=36, h=54, k=.73, dx=.6, **FOLK[n])
    for st in (0, 1, 2): ch(make(player, st), 'player_down_%d' % st); ch(make(player_up, st), 'player_up_%d' % st); ch(make(player_side, st), 'player_side_%d' % st)
    W = dict(w=62, dx=7)
    ch(make(folk, 0, **FOLK['咕嚕']), 'town_alien'); ch(make(guoba, 0, w=68, dx=10), 'town_chef'); ch(make(farmer, 0), 'town_farmer'); ch(make(kid, 0, w=54, h=60, k=.8, dx=9, extra=xiaoxiu), 'town_kid'); ch(make(mechanic, 0, w=58, dx=5), 'town_mechanic')
    ch(make(miner, 0, w=70, dx=11, extra=pick), 'town_miner'); ch(make(officer, 0, extra=tablet), 'town_officer'); ch(make(scientist, 0, extra=jar), 'town_scientist'); ch(make(traveler, 0, w=52, dx=2, extra=mug), 'town_traveler'); ch(bot(), 'town_bot')
    # 餐館裡的客人：同一個人，大一號（60×90）
    K = dict(w=60, h=92, k=1.24, dx=.2); two = lambda im, n: (art(im, n), art(sit(im), n + '_sit')); cu = lambda n, fn, **kw: two(make(fn, 0, **{**K, **kw}), 'cust_' + n)
    cu('astro', survey); cu('crystal', folk, body='#6fd0e8', cloak='#4a5aa8', tip='#d8faff'); cu('elder', folk, body='#b8cce4', cloak='#6a5a8a', tip='#f0f8ff', old=True); cu('gray', gray); cu('mustache', gray, fake=True); cu('hat', hatman); cu('victor', victor); cu('settler', settler); cu('robot', robot); cu('green', alien); cu('purple', alien, body='#a070e0', suit='#d88a34', eyes=3, spots='#d8b0ff')
    two(make(kid, 0, w=54, h=74, k=1.0, dx=3), 'cust_kid')
    cu('astro2', survey, B='#e0783c', skin=SK['pale'], H='#d9a03a'); cu('astro3', survey, B='#3f9a78', skin=SK['dark'], H='#1f1a26', W='#d8dcc8')
    cu('eng', crew, suit='#e08a3c', style='beard', H='#6a3a22'); cu('eng2', crew, suit='#d8a83a', style='tail', H='#2c2430', skin=SK['tan']); cu('eng3', crew, suit='#c86a4a', style='bald', H='#8a8a98', skin=SK['pale'], mouth='flat')
    cu('pilot', crew, suit='#3f5f9a', trim='#f2c14e', style='cap', H='#3a2620'); cu('pilot2', crew, suit='#4a7a86', trim='#f4f4f8', style='headset', H='#8a4a2a', skin=SK['pale']); cu('pilot3', crew, suit='#6a4a86', trim='#ffb0c8', style='long', H='#e0b060', skin=SK['light'])
    cu('green2', alien, body='#4ab8a0', suit='#b8603a', eyes=3, spots='#a8f4dc'); cu('purple2', alien, body='#e08ab8', suit='#4a5a86', eyes=2, spots='#ffd0e4'); cu('robot2', robot, M='#d8a86a', eye='#6af0ff')
    cu('settler2', settler, shirt='#c86a5a', H='#2c2430', skin=SK['tan']); cu('settler3', settler, shirt='#7a9a4a', H='#c8c8d4', skin=SK['pale']); art(make(chef, 0, w=60, h=94, k=1.24, dx=.2, dy=1.6), 'chef')
    G = dict(w=50, h=61, k=.82, dx=4, gun=True); art(make(player_side, 0, **G), 'astro_idle'); art(make(player_side, 1, **G), 'astro_walk1'); art(make(player_side, 2, **G), 'astro_walk2'); art(make(player_side, 0, jet=True, **G), 'astro_jet')
def bot():
    """叮咚：一顆輪子的送餐機器人，頭上頂著餐盤。"""
    c = Px(56, 70); c.fill(ell(28, 60, 9.4), '#33303c', depth=6); c.fill(ell(28, 60, 4.4), '#aab6cc', depth=3); c.fill(rrect(17, 47, 39, 56, 4), '#5c667e', depth=4)
    for sx in (-1, 1): c.fill([limb([(28 + sx * 13, 36), (28 + sx * 19, 30), (28 + sx * 18, 20)], 3.6)], '#7d8bab', depth=2)
    c.fill(rrect(12, 24, 44, 52, 11), '#f4f6fa', depth=11); c.fill(rrect(12.4, 43, 43.6, 47), '#ff8a3c', shade='cyl', line=False); c.fill(rrect(17, 28, 39, 41, 5), '#1c2440', depth=2)
    for x in (23, 33): c.path([(x - 2.4, 35), (x, 32), (x + 2.4, 35)], '#7af4ff'); c.path([(x - 2.4, 34), (x, 31), (x + 2.4, 34)], '#7af4ff')
    c.path(smooth([(25, 37), (28, 39), (31, 37)], False, 4), '#7af4ff'); c.fill(ell(28, 19, 22, 4), '#c8d2e4', depth=3); c.fill(rrect(16, 9, 30, 18, 2), '#ff8a3c', depth=3); c.fill(rrect(15, 7, 31, 11, 1.6), '#f4f6fa', depth=2); c.fill(rrect(33, 9, 41, 18, 2), '#f4ead0', depth=3); c.fill(rrect(33, 7.4, 41, 10, 1), '#e0483c', depth=1); c.path(smooth([(36, 5), (37.4, 3), (35.6, 1)], False, 4), '#ffffff')
    return c.image()
if __name__ == '__main__': build()
