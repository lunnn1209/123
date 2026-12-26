"""料理和食材（48×48）。"""
from px import *
def bowl(c, col, top, rim='#f2f6ff', y=25, band='#ffffff', w=19):
    c.fill(ell(24, y - 1, w, 7.6), rim, depth=3); c.fill(ell(24, y - .4, w - 2.8, 5.6), top, depth=2)
def bowl2(c, col, y=25, w=19, band='#ffffff'):
    m = c.mask([(24 - w, y), (24 + w, y), (24 + w - 7, y + 16), (24 - w + 7, y + 16)]) & ~c.mask(ell(24, y - 1, w, 7.4))
    c.fill(m, col, depth=10); c.fill(rrect(16, y + 15, 32, y + 18.4, 1), col, depth=2, bias=-1)
    if band: c.fill(m & c.mask(rrect(0, y + 6.5, 48, y + 9)), band, shade='cyl', line=False)
def plate(c, y=33, w=21, col='#eef2fa'): c.fill(ell(24, y, w, 7), col, depth=3); c.fill(ell(24, y - .8, w - 4, 4.6), col, depth=2, bias=-.8, line=False)
def steam(c, xs=(17, 24, 31), y=11):
    for i, x in enumerate(xs): c.path(smooth([(x, y + 3), (x + 1.6, y), (x - 1.4, y - 4), (x + .8, y - 8)], False, 5), '#ffffff')
def ramen(c):
    bowl(c, 0, '#f0b050')
    for i in range(6): c.fill([limb([(10 + i * 4, 26.5), (14 + i * 4, 21.5), (18 + i * 4, 26.5)], 1.8)], '#ffeab0', depth=2)
    c.fill(ell(17, 21.5, 5, 3.4), '#fff8ee', depth=3); c.fill(ell(17.3, 21.2, 2.3, 1.8), '#ffa62a', depth=3, line=False)
    c.fill(ell(28, 22, 6, 3, -8), '#d8705a', depth=2); c.path([(24, 22.4), (28, 21.4), (32, 21.2)], '#ffd0b8')
    c.fill([(32, 11), (40, 13), (38, 24), (31, 23)], '#2f5a48', depth=1.5)
    for x, y in ((22, 26), (25, 28), (34, 26), (20, 25)): c.dot(x, y, '#7ddc6a'); c.dot(x + 1, y, '#4aa84a')
    bowl2(c, '#3f7cc4')
def parfait(c):
    c.fill(rrect(21.5, 36, 26.5, 43), '#c8ecff', depth=2); c.fill(ell(24, 44, 9, 2.4), '#c8ecff', depth=2)
    g = [(11, 16), (37, 16), (30, 37), (18, 37)]; c.fill(g, '#d8f4ff', depth=8)
    for y0, y1, k in ((19, 24, '#fff2e0'), (24, 28.5, '#ff6a8a'), (28.5, 32, '#fff2e0'), (32, 36, '#a83a5a')): c.fill(rrect(8, y0, 40, y1), k, clip=[(13, 17), (35, 17), (28.8, 36), (19.2, 36)], depth=4, line=False)
    c.seg(15, 20, 19, 34, '#ffffff'); c.seg(16, 20, 20, 34, '#ffffff')
    for x, y, r in ((17, 15, 6), (30, 15, 6.2), (23.5, 10.5, 6.6)): c.fill(ell(x, y, r, r * .85), '#fff4ea', depth=5)
    c.fill(smooth([(20, 5), (28, 5), (27.5, 11), (24, 14.5), (20.5, 11)]), '#f0405a', depth=4); c.fill([(20, 5), (24, 7), (28, 5), (26, 2.6), (22, 2.6)], '#5ac05a', depth=2)
    for x, y in ((22, 8), (25, 9), (24, 12)): c.dot(x, y, '#ffe08a')
    c.fill([limb([(33, 12), (39, 2)], 2.4)], '#e8b878', depth=2)
def flatbread(c):
    plate(c, 35)
    for k, (x, y) in enumerate(((19, 33), (28, 31), (23, 27))):
        c.fill(ell(x, y, 13, 6.4, -4), '#e0913e', depth=5); c.fill(ell(x, y - .8, 9.6, 4.2, -4), '#f2b45c', depth=3, line=False)
    for x, y in ((17, 26), (22, 24), (28, 26), (24, 28), (19, 29), (30, 28)): c.dot(x, y, '#8a4a22'); c.dot(x + 1, y, '#8a4a22')
    for x, y in ((20, 25.4), (26, 24.6), (27, 28.4)): c.fill(ell(x, y, 1.9, 1.3), '#e8402c', depth=2)
    steam(c, (18, 27), 14)
def hotpot(c):
    for sx in (-1, 1): c.fill(rrect(24 + sx * 20 - 3, 24, 24 + sx * 20 + 3, 28, 2), '#4a3a3a', depth=2)
    bowl(c, 0, '#e0523a', '#6a5450', w=20)
    c.fill(ell(15, 22, 4.6, 3.4), '#fff0d8', depth=3); c.fill(ell(33, 22, 5, 3), '#8a5fd0', depth=3); c.fill(ell(24, 20.5, 5, 3.6), '#7ddc7a', depth=3); c.fill(ell(24, 26, 4.4, 2.6), '#ffb050', depth=3); c.fill(ell(17, 27, 3, 2), '#ff9ac0', depth=2); c.fill(ell(31, 27, 3, 2), '#6ae0e8', depth=2)
    bowl2(c, '#5a4644', w=20, band='#e8a04a'); steam(c)
def planetfeast(c):
    plate(c, 34, 22.5, '#e8ecf8')
    c.fill(smooth([(7, 31), (12, 23), (21, 24), (26, 31), (18, 34)]), '#f09a5a', depth=5)
    for i in range(3): c.path(smooth([(11 + i * 4, 25), (13 + i * 4, 28), (12 + i * 4, 32)], False, 4), '#fff0d8')
    c.fill(ell(32, 25, 10, 9.6), '#4a90e0', depth=9)
    for p in ([(25, 21), (30, 18), (33, 22), (29, 27), (25, 26)], [(34, 27), (39, 25), (40, 29), (36, 32)]): c.fill(smooth(p), '#6ac86a', depth=2, line=False)
    c.fill(ell(17, 19, 6.6), '#d8603a', depth=6); c.dot(15, 18, '#a03a2a'); c.dot(18, 21, '#a03a2a'); c.dot(19, 17, '#a03a2a'); c.dot(20, 17, '#a03a2a')
    for x, y in ((25, 34), (30, 36), (20, 36), (36, 34)): c.fill(ell(x, y, 1.7), '#ffd24a', depth=2)
    for x, y in ((8, 10), (39, 9), (27, 7)): c.dot(x, y, '#ffffff'); [c.dot(x + a, y + b, '#ffe9a0') for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))]
def soup(c):
    bowl(c, 0, '#5a6ae0', '#e8e4ff')
    for x, y, r in ((17, 24, 2.4), (25, 22, 3), (32, 25, 2.2), (22, 27, 1.8)): c.fill(ell(x, y, r, r * .7), '#ffe68a', depth=2)
    for x, y in ((14, 25), (20, 22), (29, 27), (30, 21), (35, 23)): c.dot(x, y, '#ffffff')
    c.fill(smooth([(26, 20), (31, 13), (34, 18), (30, 22)]), '#6ad8a0', depth=2)
    bowl2(c, '#37407a', band='#ffd86a'); steam(c, (16, 23), 12)


# ================================================================ 配料
def dots(c, pts, *cols):
    for i, (x, y) in enumerate(pts): c.dot(x, y, cols[i % len(cols)]); c.dot(x + 1, y, cols[(i + 1) % len(cols)])
def herb(c, x, y, r=4, rot=-30, col='#5ab84a'): c.fill(ell(x, y, r, r * .5, rot), col, depth=2)
def berry(c, x, y, r=5, col='#f0405a'):
    c.fill(smooth([(x - r, y - r * .5), (x, y - r * .8), (x + r, y - r * .5), (x + r * .6, y + r * .6), (x, y + r * 1.2), (x - r * .6, y + r * .6)]), col, depth=r * .9); c.fill([(x - r * .7, y - r * .6), (x, y - r * 1.3), (x + r * .7, y - r * .6), (x, y - r * .3)], '#5ac05a', depth=1.5)
    for a, b in ((-.4, 0), (.3, -.1), (0, .5)): c.dot(x + a * r, y + b * r, '#ffe08a')
def tomato(c, x, y, r=4.4): c.fill(ell(x, y, r, r * .72), '#e8402c', depth=r); c.fill(ell(x, y - .3, r * .68, r * .44), '#ff7a5a', depth=1.5, line=False); c.dot(x - 1, y, '#ffe0b0'); c.dot(x + 1, y - 1, '#ffe0b0')
def shroom(c, x, y, r=5, col='#d8b078'): c.fill(rrect(x - r * .35, y, x + r * .35, y + r * 1.1, 1), '#fff2dc', depth=2); c.fill(smooth([(x - r, y + r * .2), (x - r * .7, y - r * .7), (x, y - r), (x + r * .7, y - r * .7), (x + r, y + r * .2), (x, y + r * .4)]), col, depth=r * .8)
def prawn(c, x, y, r=6, col='#ff8a6a', flip=1, tail='#ffd0b0'):
    p = [(x + flip * r * math.cos(math.radians(a)), y - r * .85 * math.sin(math.radians(a))) for a in range(-40, 221, 20)]
    c.fill([limb(p, r * 1.2, r * .6, False), ell(x, y, r * .7)], col, depth=r * .6)
    for q in p[3:-2:2]: c.seg(q[0], q[1] - r * .3, x + (q[0] - x) * .65, y + (q[1] - y) * .5, mix(col, INK, .35))
    e = p[-1]; c.fill([(e[0], e[1] - 2), (e[0] - flip * r * .1 - r * .6, e[1] + r * .5), (e[0] + r * .3, e[1] + r * .6)], tail, depth=1.5)
def egg(c, x, y, r=5): c.fill(ell(x, y, r, r * .7), '#fff8ee', depth=3); c.fill(ell(x + .3, y - .3, r * .48, r * .38), '#ffa62a', depth=2, line=False)
def fish(c, x, y, L, H, col, belly=None, eyec='#1c1430', stripes=None, fin=None, fl=1):
    """一條魚，頭在右邊（fl=-1 在左邊）。"""
    f = lambda q: [(x + fl * (a - x), b) for a, b in q]; fin = fin or mix(col, '#ffffff', .15)
    c.fill(f([(x - L * .38, y), (x - L * .56, y - H * .55), (x - L * .5, y), (x - L * .56, y + H * .55)]), fin, depth=2); c.fill(f(smooth([(x - L * .1, y - H * .38), (x + L * .02, y - H * .8), (x + L * .2, y - H * .35)])), fin, depth=2)
    b = smooth(f([(x - L * .42, y), (x - L * .15, y - H * .42), (x + L * .2, y - H * .46), (x + L * .5, y + H * .04), (x + L * .2, y + H * .46), (x - L * .15, y + H * .38)])); c.fill(b, col, depth=H * .4)
    if belly: c.fill(f(smooth([(x - L * .3, y + H * .15), (x + L * .1, y + H * .2), (x + L * .46, y + H * .12), (x + L * .2, y + H * .5), (x - L * .15, y + H * .42)])), belly, depth=2, clip=b, line=False)
    if stripes:
        for i in (-.18, -.02, .14): c.fill(f([(x + L * i, y - H * .5), (x + L * i + L * .05, y - H * .5), (x + L * i + L * .02, y + H * .1), (x + L * i - L * .02, y + H * .1)]), stripes, clip=b, line=False, ao=False, depth=2)
    c.fill(f(smooth([(x + L * .08, y + H * .05), (x - L * .06, y + H * .3), (x + L * .06, y + H * .28)])), fin, depth=1.5); r = max(1.4, H * .13); c.fill(ell(x + fl * L * .33, y - H * .08, r, r), '#ffffff', depth=1, line=False); c.dot(x + fl * L * .34, y - H * .08, eyec); c.dot(x + fl * L * .34, y - H * .08 - .9, eyec)
def slab(c, x, y, w, h, col, fat=None, d=3): c.fill(rrect(x - w / 2, y - h / 2, x + w / 2, y + h / 2, h * .45), col, depth=d); [c.seg(x - w * .3 + i * w * .22, y - h * .3, x - w * .36 + i * w * .22, y + h * .3, fat) for i in range(4) if fat]
def rice(c, x, y, w, h):
    c.fill(smooth([(x - w, y), (x - w * .7, y - h * .8), (x, y - h), (x + w * .7, y - h * .8), (x + w, y), (x, y + h * .25)]), '#fff8ec', depth=h * .8); import random; r = random.Random(3)
    for _ in range(int(w * 1.4)): a, b = r.uniform(-.75, .75), r.uniform(-.75, 0); c.dot(x + a * w, y + b * h * (1 - abs(a) * .5), '#dcd0c8')
def noodles(c, col='#ffeab0', y=22, n=6, x0=10):
    for i in range(n): c.fill([limb([(x0 + i * 4, y + 5), (x0 + 4 + i * 4, y - .5), (x0 + 8 + i * 4, y + 5)], 1.8)], col, depth=2)
def crystalbit(c, x, y, r, col='#c8f4ff'): c.fill([(x, y - r * 1.4), (x + r * .7, y - r * .3), (x + r * .4, y + r * .8), (x - r * .4, y + r * .8), (x - r * .7, y - r * .3)], col, depth=r * .6); c.seg(x - .5, y - r * .8, x - .5, y + r * .4, '#ffffff')
def glint(c, *p):
    for x, y in p: c.dot(x, y, '#ffffff'); [c.dot(x + a, y + b, '#ffe9a0') for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))]
def wood(c, y=34, w=21, h=5): c.fill(rrect(24 - w, y - h, 24 + w, y + h * .5, 1.5), '#b8804a', depth=4); c.fill(rrect(24 - w, y + h * .5, 24 + w, y + h, 1), '#8a5c34', depth=2); [c.seg(6 + i * 11, y - h + 3 + i % 2 * 2, 13 + i * 11, y - h + 3 + i % 2 * 2, '#9a6838') for i in range(4)]
def box(c, x0, y0, x1, y1, col, dark): c.fill([(x0, y0), (x1, y0), (x1 - 2.4, y1), (x0 + 2.4, y1)], col, depth=4); [c.fill([(x0 + (x1 - x0) * t, y0), (x0 + (x1 - x0) * (t + .12), y0), (x0 + 2.4 + (x1 - x0 - 4.8) * (t + .12), y1), (x0 + 2.4 + (x1 - x0 - 4.8) * t, y1)], dark, clip=[(x0, y0), (x1, y0), (x1 - 2.4, y1), (x0 + 2.4, y1)], line=False, ao=False, depth=3) for t in (.12, .44, .76)]
def pool(c, x, y, rx, ry, col): c.fill(ell(x, y, rx, ry), col, depth=2, line=False)

# ================================================================ 其他料理
def mash(c): bowl(c, 0, '#fff0b8'); c.fill([ell(16, 20, 7.4, 6), ell(31, 20, 7.6, 6), ell(24, 15.6, 8.6, 7)], '#ffeaa4', depth=7); c.fill(rrect(20, 9, 28, 14, 1.4), '#ffd24a', depth=3); pool(c, 25, 17, 5, 2, '#ffc23a'); dots(c, ((14, 19), (33, 18), (28, 23), (19, 23)), '#5ab84a', '#8ada6a'); bowl2(c, '#d8603a')
def bread(c):
    plate(c, 36); c.fill(smooth([(6, 33), (7, 22), (16, 15), (32, 15), (41, 22), (42, 33), (24, 37)]), '#d8893c', depth=12)
    for x in (14, 23, 32): c.fill([limb([(x - 2, 28), (x + 3, 18)], 3.4)], '#ffdca0', depth=2)
    glint(c, (10, 12), (38, 11)); steam(c, (20, 28), 10)
def fries(c):
    for i, (x, t, r) in enumerate(((11, 14, -2), (15, 9, -1), (19, 12, 0), (23, 6, 0), (27, 10, 1), (31, 8, 1), (35, 13, 2), (13, 18, 0), (21, 16, 0), (29, 17, 0), (33, 19, 1))): c.fill([(x - 2 + r, t), (x + 2 + r, t), (x + 2, 32), (x - 2, 32)], '#ffc83a' if i % 3 else '#f0a82c', depth=2)
    c.fill([(8, 24), (40, 24), (36, 44), (12, 44)], '#e0483c', depth=6); c.fill(smooth([(8, 24), (24, 29), (40, 24), (39, 30), (24, 34), (9, 30)]), '#ff7a5a', depth=2, line=False); c.fill(ell(24, 37, 4.4), '#fff4e0', depth=2); c.fill(ell(24.6, 36.6, 2.4), '#e07a3c', depth=2)
def grill(c, meat='#c8583a', salt=False):
    wood(c, 36)
    for x, y in ((14, 29), (25, 30), (35, 29)): c.fill(smooth([(x - 7, y + 3), (x - 6, y - 6), (x, y - 9), (x + 6, y - 6), (x + 7, y + 3), (x, y + 5)]), meat, depth=6); c.path(smooth([(x - 5, y - 2), (x, y - 5), (x + 5, y - 2)], False, 4), mix(meat, INK, .5)); c.path(smooth([(x - 5, y + 1), (x, y - 2), (x + 5, y + 1)], False, 4), mix(meat, INK, .5))
    if salt: dots(c, ((12, 22), (17, 25), (23, 23), (27, 26), (33, 22), (37, 25)), '#ffffff', '#ffd8e0'); c.fill(ell(8, 37, 4, 2.4), '#ffe0e4', depth=2)
    else: herb(c, 8, 34, 5, -40); herb(c, 41, 34, 4, 30)
    steam(c, (16, 25, 34), 13)
def saltgrill(c): grill(c, '#e08a4a', True); c.fill(smooth([(37, 33), (43, 31), (42, 35), (38, 36)]), '#e8402c', depth=2)
def risotto(c): plate(c, 35); rice(c, 24, 34, 17, 15); [shroom(c, x, y, r) for x, y, r in ((15, 24, 5), (32, 25, 5), (24, 19, 6))]; dots(c, ((18, 30), (27, 31), (34, 31), (12, 31), (23, 28)), '#5ab84a', '#9ae07a'); steam(c, (18, 29), 8)
def stew(c, broth='#e0523a'): bowl(c, 0, broth, '#8a5a44'); tomato(c, 16, 22, 5); c.fill(rrect(21, 18, 29, 24, 2), '#a85a3a', depth=3); c.fill(rrect(30, 20, 36, 25, 2), '#c87048', depth=3); c.fill(ell(24, 26, 4, 2.6), '#ffd24a', depth=2); herb(c, 32, 26.6, 3); bowl2(c, '#9a5c3e', band='#e8b070'); steam(c)
def salad(c):
    bowl(c, 0, '#4a9a4a')
    for x, y, r, k in ((11, 22, -30, '#6ac85a'), (18, 17, -60, '#8ae06a'), (29, 16, -100, '#6ac85a'), (37, 21, 20, '#8ae06a'), (24, 22, 0, '#a8f07a')): c.fill(ell(x, y, 7, 4.4, r), k, depth=3); c.seg(x - 3, y, x + 3, y, '#d8ffb0')
    tomato(c, 16, 24, 4); tomato(c, 33, 24, 4.4); c.fill(ell(25, 17, 3), '#b8ffd8', depth=3); c.fill(ell(21, 13, 2), '#b8ffd8', depth=2); glint(c, (25, 9), (13, 13)); bowl2(c, '#e8e4d8', band='#7ac86a')
def duo(c):
    c.fill(rrect(3, 23, 45, 42, 6), '#3a3448', depth=5); a, b = rrect(5, 24.6, 23, 38, 4), rrect(25, 24.6, 43, 38, 4); c.fill(a, '#7ad8ff', depth=2); c.fill(b, '#ff6a3a', depth=2)
    for x, y, r in ((10, 27, 5), (17, 28, 6), (13, 33, 4)): crystalbit(c, x, y, r)
    c.fill(rrect(27, 25, 35, 32, 2), '#b85a3a', depth=3); c.fill(rrect(33, 29, 41, 36, 2), '#d8704a', depth=3); c.fill([limb([(30, 35), (35, 34), (39, 27)], 2.6, 1.4)], '#e8302c', depth=1.5); c.path(smooth([(33, 20), (35, 16), (32, 12)], False, 5), '#ffd0a0'); c.path(smooth([(39, 20), (41, 16), (38, 12)], False, 5), '#ffd0a0'); glint(c, (11, 16), (19, 19))
def feast(c):
    plate(c, 36, 22.5, '#d8c8f0'); c.fill(smooth([(6, 34), (8, 21), (18, 14), (30, 14), (40, 21), (42, 34), (24, 39)]), '#c85a4a', depth=12)
    for y in (20, 26): c.path(smooth([(9, y + 6), (24, y), (39, y + 6)], False, 6), '#8a3438')
    for x in (12, 24, 36): c.fill(ell(x, 34 + (x == 24) * 2, 4, 3.4), '#c8a0ff', depth=3)
    tomato(c, 18, 36, 3.6); berry(c, 30, 35, 3.6); c.fill([(16, 13), (19, 5), (22, 11), (24, 3), (26, 11), (29, 5), (32, 13)], '#ffd24a', depth=2); glint(c, (7, 11), (41, 12))
def cakes(c, top, n=3, y0=34):
    plate(c, 37)
    for i in range(n): y = y0 - i * 5; c.fill(rrect(8 + i, y - 4, 40 - i, y + 2.4, 3), '#d88a3c', depth=3); c.fill(ell(24, y - 3.6, 16 - i, 3.4), '#f8c870', depth=3)
def pancake(c): cakes(c, 0); y = 20; pool(c, 24, 20.4, 11, 2.6, '#e8305a'); [c.fill([limb([(x, 21), (x, z)], 3)], '#e8305a', depth=2, line=False) for x, z in ((15, 29), (22, 33), (31, 27))]; c.fill(rrect(20, 14, 28, 20, 1.4), '#fff0a0', depth=3); glint(c, (38, 13))
def eggmilkcake(c): cakes(c, 0, 4, 35); pool(c, 24, 16.6, 10, 2.6, '#ffd24a'); [c.fill([limb([(x, 17), (x, z)], 3)], '#ffc02a', depth=2, line=False) for x, z in ((16, 27), (24, 32), (32, 24))]; c.fill([ell(20, 12.6, 5, 4), ell(27, 12.6, 5, 4), ell(24, 9, 4.4, 3.6)], '#ffffff', depth=4); berry(c, 24, 6, 3.4)
def donburi(c): bowl(c, 0, '#fff4dc'); rice(c, 24, 25, 16, 8); [slab(c, x, y, 13, 5, '#b85a34', '#f0b080') for x, y in ((17, 21), (30, 20), (24, 25))]; egg(c, 24, 16, 5.4); [shroom(c, x, y, 3.4, '#c89a4a') for x, y in ((11, 22), (37, 23))]; dots(c, ((20, 18), (29, 23), (33, 17)), '#5ab84a', '#8ada6a'); bowl2(c, '#2f4f8f', band='#e8c060')
def pizza(c):
    plate(c, 34, 22.5, '#c8a878'); c.fill(ell(24, 30, 20, 9.4), '#d88a3c', depth=5); c.fill(ell(24, 29.4, 16.6, 7), '#ffd86a', depth=3); [c.fill(ell(x, y, 3.6, 2.2), '#d83a2c', depth=2) for x, y in ((14, 28), (24, 25), (33, 29), (22, 33))]; [shroom(c, x, y, 3) for x, y in ((29, 25), (17, 32), (29, 33))]; dots(c, ((19, 27), (27, 29), (36, 27), (12, 31)), '#4aa84a', '#7ad86a')
    c.path([(24, 29), (40, 24)], '#b87030'); c.path([(24, 29), (38, 35)], '#b87030'); steam(c, (17, 25, 33), 13)
def skewer(c):
    wood(c, 38, 21, 4)
    for y in (22, 31):
        c.seg(3, y + 1, 45, y + 1, '#d8b070'); c.seg(3, y + 2, 45, y + 2, '#9a7038')
        for i, x in enumerate((10, 18, 26, 34)): c.fill(rrect(x - 4, y - 4, x + 4, y + 6, 3), '#c86a3a' if i % 2 == 0 else '#ffd86a', depth=4); c.seg(x - 2, y - 1, x + 2, y + 3, '#7a3420' if i % 2 == 0 else '#c89030')
    dots(c, ((12, 18), (24, 27), (30, 18), (20, 29)), '#5ab84a', '#8ada6a'); steam(c, (16, 28), 12)
def gratin(c):
    [c.fill(rrect(24 + sx * 20 - 4, 26, 24 + sx * 20 + 4, 31, 2), '#c85a3a', depth=2) for sx in (-1, 1)]; c.fill(rrect(5, 24, 43, 41, 6), '#c85a3a', depth=6); c.fill(ell(24, 25, 18, 7), '#ffd868', depth=6)
    for x, y, r in ((14, 24, 3.4), (23, 22, 4), (32, 25, 3.6), (24, 28, 3)): c.fill(ell(x, y, r, r * .6), '#d8843a', depth=2, line=False)
    q = c.mask(ell(33, 13, 7, 7.4)) & ~c.mask([(32, 13), (36, 2), (26, 3)]); c.fill([limb([(29, 24), (32, 17)], 5)], '#c85a3a', depth=2); c.fill(q, '#e87048', depth=5); dots(c, ((12, 27), (19, 25), (29, 22), (36, 24)), '#5ab84a', '#8ada6a')
def jellysalad(c):
    plate(c, 36); c.fill(ell(24, 33, 15, 5), '#6ac85a', depth=3); c.fill(smooth([(9, 29), (12, 16), (24, 10), (36, 16), (39, 29), (24, 33)]), '#a8ecff', depth=11)
    [c.fill([limb([(x, 28), (x + d, 32), (x - d, 37)], 2.4, 1.4)], '#d8f8ff', depth=1.5) for x, d in ((13, 2), (19, -2), (25, 2), (31, -2), (36, 2))]; c.fill(ell(19, 18, 3.4, 2, -30), '#ffffff', shade='flat', line=False); tomato(c, 30, 24, 3.4); tomato(c, 17, 26, 3); glint(c, (39, 12))
def froglegs(c):
    plate(c, 36); [herb(c, x, 34, 5, r) for x, r in ((9, -20), (39, 20))]
    for x, y, fl in ((16, 27, -1), (31, 27, 1), (24, 31, 1)): c.fill([limb([(x - fl * 6, y + 5), (x, y), (x + fl * 8, y - 11)], 10, 3.4)], '#e8a040', depth=5); c.fill(ell(x + fl * 9, y - 13, 2.6), '#fff4dc', depth=2); dots(c, ((x - fl * 3, y), (x, y + 3), (x + fl * 3, y - 3)), '#a8602a', '#ffd890')
    c.fill([(20, 36), (27, 38), (21, 41)], '#ffe86a', depth=2)
def lizardgrill(c):
    wood(c, 36); c.fill([limb([(6, 30), (16, 26), (28, 29), (38, 24), (43, 14)], 12, 3)], '#e0542a', depth=6)
    for x, y in ((9, 28), (16, 25), (23, 26), (30, 26), (36, 22)): c.fill([(x - 2, y - 2), (x + 1, y - 8), (x + 3, y - 1)], '#ffb03a', depth=1.5); c.seg(x, y + 1, x + 2, y + 6, '#7a2418')
    c.fill([limb([(12, 36), (18, 34), (24, 36)], 3, 1.4)], '#e8302c', depth=1.5); steam(c, (14, 24), 14)
def unagi(c):
    c.fill(rrect(3, 22, 45, 42, 3), '#2a2030', depth=4); c.fill(rrect(5, 23.4, 43, 38, 2), '#c8383c', depth=2); rice(c, 24, 36, 17, 11); [c.fill(rrect(8, y, 40, y + 6.4, 2.6), '#8a4420', depth=3) for y in (24.6, 31)]
    for y in (25.6, 32): [c.seg(x, y + 1, x + 2, y + 4, '#d89048') for x in range(11, 38, 5)]
    c.fill(ell(24, 30.6, 3.4), '#c8a0ff', depth=3); herb(c, 30, 30.6, 3); steam(c, (15, 24, 33), 14)
def fishplate(c, col, stripes=None, extra=None, belly='#ffe0c0', y=29):
    plate(c, 35, 23, '#e4ecf8'); [herb(c, x, 35, 5, r) for x, r in ((9, 20), (38, -20))]; fish(c, 25, y, 38, 17, col, belly, stripes=stripes)
    if extra: extra()
def grillcarp(c): fishplate(c, '#d8482c', '#6a2018', lambda: (c.fill([limb([(12, 36), (18, 34.6), (24, 36.4)], 3, 1.4)], '#ff3a2c', depth=1.5), dots(c, ((18, 23), (25, 21), (31, 25)), '#ffd24a', '#ff8a3a'), steam(c, (18, 28), 12)))
def trouttoast(c):
    plate(c, 37); c.fill(smooth([(5, 33), (7, 25), (24, 22), (41, 25), (43, 33), (24, 38)]), '#d8923c', depth=6); c.fill(ell(24, 28, 16, 4.6), '#f8d088', depth=3); fish(c, 25, 22, 34, 13, '#7ab05a', '#ffe8c0', stripes='#4a7a3a'); dots(c, ((14, 30), (24, 31), (33, 30)), '#5ab84a', '#8ada6a'); c.fill(ell(9, 35, 4, 3), '#ffe86a', depth=2)
def sashimi(c, col, fat, garnish):
    c.fill(rrect(3, 32, 45, 40, 3), '#3a4a6a', depth=4); [crystalbit(c, x, y, r) for x, y, r in ((8, 30, 5), (16, 31, 4), (32, 31, 4), (40, 30, 5), (24, 30, 4))]
    for i in range(5): x = 10 + i * 7; c.fill(smooth([(x - 4, 31), (x - 2, 19), (x + 4, 17), (x + 5, 29), (x + 1, 33)]), col, depth=4); [c.seg(x - 1, 22 + j * 3, x + 3, 21 + j * 3, fat) for j in range(3)]
    garnish()
def koisashimi(c): sashimi(c, '#ffa62a', '#fff0c0', lambda: (c.fill(star(24, 12, 6, 2.6), '#ffe08a', depth=2), herb(c, 14, 14), herb(c, 34, 14, 4, 30), glint(c, (6, 12), (42, 11))))
def icefinsashimi(c): sashimi(c, '#8accf4', '#f0fcff', lambda: (herb(c, 36, 14, 5, 30), c.fill(ell(10, 15, 3.4, 2.6), '#8ae06a', depth=2), glint(c, (24, 11))))
def shrimpsoup(c): bowl(c, 0, '#f0583c'); prawn(c, 16, 20, 6); prawn(c, 31, 20, 6, flip=-1); tomato(c, 24, 25.4, 4); herb(c, 34, 26, 3); herb(c, 13, 27, 3, 20); bowl2(c, '#f4e4c8', band='#e0483c'); steam(c, (24,), 11)
def codpot(c):
    [c.fill(rrect(24 + sx * 20 - 3, 24, 24 + sx * 20 + 3, 28, 2), '#4a5a80', depth=2) for sx in (-1, 1)]; bowl(c, 0, '#eef6ff', '#5a6a94', w=20); fish(c, 22, 19, 26, 11, '#c8d8f8', '#ffffff'); shroom(c, 35, 20, 4.4); c.fill(ell(14, 26, 4, 2.6), '#ffd86a', depth=2); herb(c, 29, 27, 3); c.fill(star(24, 26, 3, 1.4, 6), '#ffffff', depth=1); bowl2(c, '#46557e', w=20, band='#a8c8ff'); steam(c, (30, 37), 10)
def omelet(c): plate(c, 36); c.fill(smooth([(5, 32), (9, 21), (24, 16), (39, 21), (43, 32), (24, 38)]), '#ffd24a', depth=11); c.fill([limb([(12, 25), (18, 29), (24, 24), (30, 29), (36, 25)], 3.4)], '#e0382c', depth=2); tomato(c, 9, 35, 4); herb(c, 39, 35, 5, -30); herb(c, 35, 37, 4, 20); steam(c, (19, 28), 12)
def milkpudding(c): plate(c, 37); c.fill([(12, 34), (15, 18), (33, 18), (36, 34), (24, 38)], '#fff2dc', depth=7); c.fill(ell(24, 18.6, 9.6, 3.6), '#c8702c', depth=2); [c.fill([limb([(x, 19), (x, z)], 2.8)], '#c8702c', depth=2, line=False) for x, z in ((16.6, 26), (22, 23), (31, 27))]; berry(c, 24, 13, 5)
def glowcandy(c):
    c.fill([limb([(24, 28), (24, 46)], 3)], '#f4e8d8', depth=1.5); c.fill([ell(14, 20, 9.4, 8), ell(34, 20, 9.4, 8), ell(24, 12, 11, 9), ell(24, 24, 11, 7)], '#a8f8d0', depth=9)
    for p in ([(12, 16), (18, 12), (24, 15)], [(24, 22), (30, 18), (36, 21)], [(16, 24), (22, 27), (28, 25)]): c.path(smooth(p, False, 5), '#ffb0d8')
    glint(c, (8, 9), (40, 9), (37, 27), (24, 10))
def prawnnoodle(c): bowl(c, 0, '#8adcf4'); noodles(c, '#fff4d8'); prawn(c, 17, 19, 6.4, '#a8ecff', tail='#ffffff'); prawn(c, 31, 19, 6.4, '#a8ecff', flip=-1, tail='#ffffff'); crystalbit(c, 24, 14, 5); herb(c, 24, 27, 3); bowl2(c, '#2f6f9a', band='#c8f4ff')
def berrysorbet(c):
    c.fill(rrect(21.5, 36, 26.5, 43), '#d8f0ff', depth=2); c.fill(ell(24, 44, 10, 2.6), '#d8f0ff', depth=2); c.fill([ell(16, 20, 8), ell(32, 20, 8), ell(24, 13, 9)], '#6aa8ff', depth=7); c.fill(smooth([(7, 24), (41, 24), (36, 35), (24, 38), (12, 35)]), '#d8f4ff', depth=7)
    [c.fill(ell(x, y, 2.6), '#3a5ae0', depth=2) for x, y in ((20, 9), (28, 11), (13, 18), (34, 17))]; herb(c, 26, 4, 4, -30); c.seg(12, 27, 16, 33, '#ffffff'); c.seg(13, 27, 17, 33, '#ffffff')
def herbflatbread(c): flatbread(c); [c.fill(ell(x, y, 3.4, 1.8, r), '#8affc8', depth=1.5) for x, y, r in ((16, 27, 30), (24, 24, -20), (30, 27, 40), (22, 29, 0))]; crystalbit(c, 34, 24, 3.4, '#c8ffe8'); glint(c, (10, 16), (39, 15))
def stormstew(c):
    [c.fill(rrect(24 + sx * 21 - 3, 22, 24 + sx * 21 + 3, 27, 2), '#4a4658', depth=2) for sx in (-1, 1)]; c.fill(rrect(4, 20, 44, 44, 8), '#5c5870', depth=9); c.fill(ell(24, 20.6, 19.4, 6.6), '#7a768e', depth=2); c.fill(ell(24, 20.8, 16.6, 5), '#e89a48', depth=2); [c.fill(rrect(x - 3, y - 2.4, x + 3, y + 2.4, 1.4), k, depth=2) for x, y, k in ((14, 20, '#ffe08a'), (23, 22, '#e0603a'), (32, 20, '#ffe08a'))]; herb(c, 27, 18, 3); [c.fill(ell(x, 34, 2), '#8a86a0', depth=1) for x in (10, 38)]
    c.fill([limb([(34, 20), (41, 4)], 2.6)], '#c8ccd8', depth=1.5); steam(c, (14, 22, 30), 12)
def ancestorsoup(c):
    bowl(c, 0, '#7af0c8', '#a8b0c8'); c.fill([limb(smooth([(15, 23), (20, 20), (26, 21), (28, 25), (23, 27), (19, 25)], False, 5), 1.8, 1.8, False)], '#e8fff4', depth=1, line=False); [crystalbit(c, x, y, 3.4, '#d8fff0') for x, y in ((33, 21), (14, 20))]; herb(c, 30, 26, 3, 10, '#3ac89a'); bowl2(c, '#6a7494', band=None)
    for x in (13, 21, 29): c.path([(x, 34), (x + 3, 31), (x + 6, 34)], '#7af0c8')
    glint(c, (24, 11), (10, 13), (38, 12)); steam(c, (17, 31), 12)
def figcake(c):
    plate(c, 37); c.fill([(8, 24), (30, 18), (41, 25), (19, 32)], '#f0b050', depth=4); c.fill([(8, 24), (19, 32), (19, 39), (8, 31)], '#b8642c', shade='v'); c.fill([(19, 32), (41, 25), (41, 32), (19, 39)], '#d8843c', shade='v'); c.fill([(19, 34.6), (41, 27.6), (41, 29.4), (19, 36.6)], '#fff0d0', depth=1, line=False)
    [c.fill(ell(x, y, 4, 3.2), '#a8402c', depth=3) for x, y in ((17, 23), (26, 22), (34, 24))]; pool(c, 24, 27, 6, 1.6, '#ffd24a'); berry(c, 25, 15, 3.6)

DISH = {k: globals()[k] for k in 'ancestorsoup berrysorbet bread codpot donburi duo eggmilkcake feast figcake flatbread fries froglegs glowcandy gratin grill grillcarp herbflatbread hotpot icefinsashimi jellysalad koisashimi lizardgrill mash milkpudding omelet pancake parfait pizza planetfeast prawnnoodle ramen risotto salad saltgrill shrimpsoup skewer soup stew stormstew trouttoast unagi'.split()}
def build():
    for n, f in DISH.items(): art(auto(f, 48, 46, grow=1.1), 'dish_' + n)

# ================================================================ 食材
def canyonfig(c): c.fill(smooth([(24, 10), (30, 16), (38, 26), (36, 38), (24, 43), (12, 38), (10, 26), (18, 16)]), '#b8482c', depth=14); c.fill([limb([(24, 12), (26, 5)], 3)], '#7a5a34', depth=1.5); herb(c, 32, 9, 7, -20); [c.path(smooth([(24, 14), (24 + d, 28), (24 + d * .6, 41)], False, 6), '#e88a4a') for d in (-8, 8)]
def claw(c): c.fill([limb([(12, 42), (16, 32), (22, 28)], 9)], '#a8573c', depth=4); q = c.mask(ell(27, 20, 16, 15, -30)) & ~c.mask([(27, 19), (40, -4), (22, -6)]); c.fill(q, '#d8704a', depth=11); [c.fill(ell(x, y, 1.7), '#ffb890', depth=1) for x, y in ((18, 22), (22, 29), (32, 28), (16, 16))]; c.fill(ell(11, 42, 5, 4), '#fff0dc', depth=2)
def cod(c): fish(c, 24, 25, 44, 24, '#b8ccf4', '#f4faff', fin='#dceaff'); [crystalbit(c, x, y, 2.6, '#ffffff') for x, y in ((14, 22), (22, 20))]
def icefin(c): fish(c, 24, 25, 44, 24, '#3f9ade', '#d8f4ff', fin='#8ae0ff')
def koi(c): fish(c, 24, 25, 44, 24, '#ffb42c', '#fff4d8', stripes='#e85a2c', fin='#ffe08a'); glint(c, (8, 10), (42, 13))
def redcarp(c): fish(c, 24, 25, 44, 24, '#d8482c', '#ffd8a8', fin='#ff8a5a')
def trout(c): fish(c, 24, 25, 44, 22, '#6aa84a', '#f4ecc0', fin='#9ad06a'); dots(c, ((14, 21), (20, 19), (26, 20), (22, 24)), '#3a6a2c')
def corehoney(c): c.fill(smooth([(24, 5), (32, 16), (38, 28), (34, 40), (24, 44), (14, 40), (10, 28), (16, 16)]), '#ffb42c', depth=16, span=1.2); c.fill(ell(24, 31, 7, 8), '#fff0a0', depth=5, line=False); c.fill(ell(17, 24, 2.6, 4.4, 20), '#ffffff', shade='flat', line=False); glint(c, (8, 12), (40, 14))
def crystal(c): [c.fill(p, k, depth=5) for p, k in (([(8, 42), (5, 26), (11, 18), (17, 26), (18, 42)], '#5ab0f0'), ([(30, 42), (31, 24), (38, 15), (43, 25), (40, 42)], '#5ab0f0'), ([(16, 44), (15, 16), (23, 4), (32, 15), (32, 44)], '#9ae0ff'))]; c.path([(23, 5), (22, 18), (22, 42)], '#ffffff'); c.path([(24, 5), (23, 18), (23, 42)], '#ffffff'); c.path([(11, 19), (11, 40)], '#d8f4ff'); c.path([(37, 17), (36, 40)], '#d8f4ff')
def crystalherb(c):
    c.fill([limb([(24, 44), (24, 28), (22, 14)], 3)], '#3aa87a', depth=1.5)
    for x, y, r in ((13, 32, 30), (35, 30, -30), (13, 20, 35), (34, 18, -35)): c.fill([limb([(24, y + 8), (x, y)], 2)], '#3aa87a', depth=1); c.fill(ell(x, y, 8.6, 4.4, r), '#8af8c4', depth=3); c.seg(x - 4, y, x + 4, y, '#e8fff4')
    crystalbit(c, 22, 9, 6, '#c8fff0')
def eel(c): c.fill([limb([(5, 34), (12, 24), (22, 32), (33, 28), (41, 15)], 6, 13)], '#5a3fb0', depth=6); c.fill([limb([(8, 36), (13, 28), (22, 36), (34, 32), (41, 21)], 1.6, 4)], '#c8b0ff', depth=2, line=False); c.fill(ell(40, 13, 2.4), '#ffffff', depth=1); c.dot(40, 13, '#201040'); c.dot(41, 13, '#201040'); [c.fill(ell(x, y, 1.6), '#6af0ff', depth=1) for x, y in ((13, 23), (22, 29), (31, 26))]
def frogleg(c): c.fill([limb([(12, 14), (26, 20), (36, 26)], 16, 9)], '#6ac07a', depth=8); c.fill([limb([(36, 26), (28, 35), (20, 40)], 7, 4)], '#58a868', depth=4); [c.fill([limb([(20, 40), (x, y)], 3)], '#58a868', depth=1.5) for x, y in ((11, 38), (12, 43), (19, 46))]; [c.fill(ell(x, y, 2.4, 2), '#e8583c', depth=1.5) for x, y in ((14, 11), (21, 16), (13, 19))]
def fungus(c, cap='#d86a3c', spot='#fff0d0', glow=False):
    c.fill(smooth([(18, 24), (30, 24), (31, 42), (17, 42)]), '#f8ecd0', depth=6); c.fill(smooth([(5, 26), (9, 12), (24, 5), (39, 12), (43, 26), (24, 31)]), cap, depth=13); [c.fill(ell(x, y, r, r * .8), spot, depth=2) for x, y, r in ((15, 17, 3.4), (26, 12, 4), (35, 20, 3), (24, 23, 2.4))]; c.fill(rrect(35, 34, 39, 43, 1), '#f8ecd0', depth=2); c.fill(smooth([(30, 36), (32, 30), (37, 28), (42, 30), (44, 36), (37, 37)]), cap, depth=4)
def glowsilk(c): c.fill([ell(16, 24, 11, 12), ell(32, 24, 11, 12)], '#8af8c0', depth=9); c.fill(rrect(20, 17, 28, 31, 3), '#ffd24a', depth=3); [c.path(smooth([(x - 6, y - 6), (x, y - 2), (x + 6, y + 4)], False, 4), '#e8fff4') for x, y in ((14, 21), (13, 27), (34, 21), (35, 27))]; c.path(smooth([(24, 31), (28, 38), (22, 42), (30, 46)], False, 5), '#b8ffd8'); glint(c, (6, 9), (42, 8))
def jarred(c, col, lid, label, inner): c.fill(rrect(9, 13, 39, 45, 6), '#d8ecf4', depth=6); c.fill(rrect(11.5, 18, 36.5, 43, 4), col, depth=7, line=False); inner(); c.fill(rrect(11, 5, 37, 13, 2), lid, depth=3); c.fill(rrect(13, 12, 35, 15), '#c8dce4', depth=1); c.fill(rrect(14, 26, 34, 37, 1.6), '#fff4dc', depth=2); label(); c.seg(12, 19, 12, 40, '#ffffff'); c.seg(13, 19, 13, 40, '#ffffff')
def jam(c): jarred(c, '#e8305a', '#ffd24a', lambda: berry(c, 24, 31, 4), lambda: dots(c, ((17, 22), (27, 21), (32, 24)), '#ff8aa8'))
def pickle(c): jarred(c, '#c8b84a', '#6a8a4a', lambda: shroom(c, 24, 31, 4.4, '#d86a3c'), lambda: [shroom(c, x, 21, 3.4, '#a88a4a') for x in (17, 25, 32)])
def jellyfin(c): [c.fill([limb(smooth([(x, 8), (x + d, 18), (x - d, 28), (x + d * .6, 42)], False, 6), 4.4, 1.8, False)], k, depth=2) for x, d, k in ((9, 3, '#7ad8ff'), (17, -3, '#b8f0ff'), (25, 3, '#8ae0ff'), (33, -3, '#c8f4ff'), (40, 2, '#7ad8ff'))]; c.fill(smooth([(4, 12), (10, 5), (24, 3), (39, 5), (45, 12), (24, 15)]), '#a8ecff', depth=5)
def lakeprawn(c, col='#6ae0f8', leg='#3aa0c8', tip='#e8fcff'):
    [c.fill([limb([(x, 30), (x - 2, 40)], 2.4, 1.4)], leg, depth=1) for x in (17, 22, 27, 32)]; c.path(smooth([(40, 20), (45, 12), (38, 5)], False, 6), leg); c.path(smooth([(40, 19), (36, 9), (28, 5)], False, 6), leg)
    c.fill([(10, 32), (2, 28), (3, 36), (6, 42), (11, 38)], tip, depth=2); c.fill([limb([(9, 34), (13, 24), (22, 17), (33, 18), (41, 25)], 9, 13)], col, depth=6); [c.path(smooth([(x, y), (x + 3, y + 5), (x + 2, y + 11)], False, 4), leg) for x, y in ((12, 22), (17, 17), (23, 13), (29, 12))]; c.fill(ell(40, 22, 2), '#1c1430', depth=1); c.dot(39.4, 21, '#ffffff')
def shrimp(c): lakeprawn(c, '#ff8a94', '#c84a5a', '#ffe0dc')
def lizardtail(c): c.fill([limb([(8, 14), (20, 16), (30, 26), (34, 36), (28, 43)], 17, 3)], '#e0502a', depth=8); c.fill(ell(8, 14, 5, 8, 10), '#ffc0a0', depth=3); c.fill(ell(8, 14, 2, 3.4, 10), '#fff4e4', depth=1); [c.fill([(x - 3, y), (x + 2, y - 7), (x + 4, y + 1)], '#ffb03a', depth=2) for x, y in ((15, 8), (23, 12), (31, 20), (36, 30))]
def loin(c): c.fill(smooth([(5, 26), (9, 13), (24, 8), (39, 14), (44, 26), (38, 37), (22, 41), (9, 36)]), '#d8604a', depth=12); c.fill(smooth([(5, 26), (9, 13), (24, 8), (39, 14), (42, 20), (24, 14), (11, 20)]), '#ffe4cc', depth=3); [c.path(smooth(p, False, 5), '#ffc0a8') for p in ([(12, 28), (20, 24), (30, 27)], [(18, 34), (27, 31), (37, 31)], [(22, 21), (31, 20), (38, 24)])]
def meat(c): c.fill([limb([(33, 33), (41, 41)], 6)], '#fff0dc', depth=3); [c.fill(ell(x, y, 3.6), '#fff0dc', depth=3) for x, y in ((43, 38), (39, 44))]; c.fill(smooth([(6, 18), (12, 7), (26, 6), (36, 16), (37, 30), (28, 37), (14, 34), (6, 27)]), '#c8543a', depth=13); [c.path(smooth([(10 + i * 6, 14 + i * 2), (15 + i * 6, 11 + i * 2), (20 + i * 5, 13 + i * 3)], False, 4), '#7a2c24') for i in range(3)]; c.fill(ell(14, 14, 3.4, 2.4, -30), '#ffb090', shade='flat', line=False)
def marsegg(c): c.fill(smooth([(24, 4), (34, 14), (39, 29), (33, 41), (24, 44), (15, 41), (9, 29), (14, 14)]), '#f4e0bc', depth=16); [c.fill(ell(x, y, r, r * .8), '#c8804a', depth=2, line=False) for x, y, r in ((18, 20, 3), (29, 15, 2.4), (32, 28, 3.6), (20, 34, 3), (26, 25, 1.8))]
def marsmilk(c): c.fill(smooth([(17, 14), (31, 14), (37, 23), (37, 40), (33, 45), (15, 45), (11, 40), (11, 23)]), '#f8fcff', depth=9); c.fill(rrect(17, 4, 31, 14, 3), '#4a8ac8', depth=4); c.fill(rrect(11.6, 26, 36.4, 37), '#ffb8a0', shade='cyl'); c.fill(ell(24, 31.4, 5.4, 4), '#d8604a', depth=3); [c.fill(ell(24 + sx * 5, 28, 2.4), '#d8604a', depth=1.5) for sx in (-1, 1)]; c.dot(22, 31, '#2a1420'); c.dot(26, 31, '#2a1420')
def microbe(c):
    for x, y, r, k in ((14, 17, 9, '#7dffb0'), (33, 13, 7, '#9affd0'), (34, 33, 9, '#5af0a0'), (17, 36, 6, '#b8ffd8')): c.fill([limb([(24, 26), (x, y)], 2.6)], '#2fa87a', depth=1); c.fill(ell(x, y, r), k, depth=r * .9, span=1.1); c.fill(ell(x - r * .3, y - r * .3, r * .3), '#ffffff', shade='flat', line=False)
    [(c.dot(12 + i * 4, 18, '#1c4a3a'), c.dot(12 + i * 4, 17, '#1c4a3a')) for i in (0, 1)]; glint(c, (24, 6), (6, 30), (44, 22))
def pearl(c): c.fill(ell(24, 25, 19), '#b08af4', depth=19, span=1.25); c.fill(ell(16, 17, 5, 3.4, -35), '#ffffff', shade='flat', line=False); c.fill(ell(31, 34, 6, 3, -35), '#e0c8ff', shade='flat', line=False, ao=False); glint(c, (42, 8), (6, 41))
def pepper(c): c.fill(smooth([(17, 14), (26, 10), (35, 16), (36, 27), (28, 38), (14, 45), (20, 34), (18, 24)]), '#f0402c', depth=9, span=1.15); c.fill(smooth([(16, 15), (20, 9), (30, 9), (36, 16), (28, 15), (22, 18)]), '#5ab04a', depth=3); c.fill([limb([(26, 10), (30, 3)], 3)], '#4a9040', depth=1.5); c.fill(smooth([(23, 20), (26, 18), (27, 27), (23, 34), (22, 28)]), '#ffb060', shade='flat', line=False); c.fill(smooth([(36, 34), (41, 26), (44, 36), (40, 42), (35, 40)]), '#ffb02c', depth=3)
def scraps(c): c.fill(smooth([(3, 38), (8, 28), (24, 22), (40, 28), (45, 38), (24, 44)]), '#7a6244', depth=8); c.fill(rrect(10, 20, 20, 29, 2), '#c8703a', depth=3); herb(c, 29, 22, 7, -40); c.fill([limb([(33, 31), (42, 22)], 3)], '#fff0dc', depth=1.5); c.fill(ell(43, 21, 2.6), '#fff0dc', depth=2); tomato(c, 25, 32, 5); c.fill(rrect(12, 33, 20, 39, 2), '#e8c060', depth=2)
def sundried(c): [(c.fill(ell(x, y, 10.4, 8.4, r), '#b8301f', depth=5), c.fill(ell(x, y, 7, 5.2, r), '#e0502c', depth=2, line=False), dots(c, ((x - 4, y), (x + 1, y - 2), (x + 2, y + 2)), '#ffd890')) for x, y, r in ((14, 17, -10), (33, 19, 15), (23, 34, 0))]
def volcsalt(c): c.fill(smooth([(4, 40), (10, 28), (24, 22), (39, 30), (45, 40), (24, 44)]), '#5a4a54', depth=7); [c.fill([(x - w, y + h), (x - w, y - h * .3), (x - w * .1, y - h), (x + w, y - h * .4), (x + w, y + h)], k, depth=4) for x, y, w, h, k in ((14, 27, 6, 9, '#ffd8d4'), (33, 28, 6, 9, '#ffc8c0'), (24, 20, 7.4, 14, '#fff0ec'))]; c.dot(20, 14, '#ffffff'); glint(c, (38, 10), (8, 12)); [c.seg(x, 39, x + 4, 40, '#ff8a4a') for x in (12, 24, 34)]
def vilgem(c): c.fill([(24, 2), (40, 20), (24, 46), (8, 20)], '#f0f0f8', depth=8, span=.8); c.fill([(24, 2), (40, 20), (24, 24)], '#ffffff', shade='flat', line=False); c.path([(8, 20), (24, 24), (40, 20)], '#b8b8d0'); c.path([(24, 24), (24, 45)], '#d0d0e0'); c.path([(24, 3), (24, 24)], '#ffffff')

# ================================================================ 礦物、道具、種子
def nugget(c, col, rock='#7a5648', gem=False):
    c.fill(smooth([(4, 34), (8, 20), (18, 12), (32, 11), (42, 21), (45, 35), (34, 43), (14, 43)]), rock, depth=11)
    if gem: [c.fill([(x, y - r * 1.5), (x + r, y - r * .3), (x + r * .6, y + r), (x - r * .6, y + r), (x - r, y - r * .3)], col, depth=r * .7, span=1.2) for x, y, r in ((17, 24, 8), (32, 26, 8.6), (24, 35, 5))]
    else: [c.fill(smooth([(x - r, y), (x - r * .4, y - r * .8), (x + r * .7, y - r * .6), (x + r, y + r * .3), (x, y + r * .8)]), col, depth=r * .7, span=1.2) for x, y, r in ((16, 21, 8), (32, 22, 8), (22, 34, 7), (37, 35, 5))]
    glint(c, (15, 17), (33, 18))
ORE = {'iron': '#a8b8d0', 'copper': '#e88a4a', 'titanium': '#9ae8e0', 'gold': '#ffd23a', 'rare': '#d87af8'}
def gear(c):
    q = c.mask(ell(24, 24, 15)) | np.logical_or.reduce([c.mask([(24 + 20 * math.cos(a + d), 24 + 20 * math.sin(a + d)) if r else (24 + 12 * math.cos(a + d * 1.6), 24 + 12 * math.sin(a + d * 1.6)) for d, r in ((-.2, 1), (.2, 1), (.24, 0), (-.24, 0))]) for a in [math.pi / 4 * i for i in range(8)]]); c.fill(q & ~c.mask(ell(24, 24, 6)), '#e4eaf4', depth=5)
def disk(c): c.fill([(6, 6), (36, 6), (42, 12), (42, 42), (6, 42)], '#e4eaf4', depth=5); c.fill(rrect(14, 6, 32, 18), '#8f9ab4', depth=2); c.fill(rrect(25, 8, 29, 16), '#e4eaf4', depth=1); c.fill(rrect(12, 25, 36, 42), '#ffffff', depth=2); [c.seg(16, y, 32, y, '#8f9ab4') for y in (30, 34, 38)]
def net(c): c.fill([limb([(6, 44), (20, 28)], 4.4)], '#8a5c3c', depth=2); q = c.mask(ell(29, 18, 16, 15, -40)) & ~c.mask(ell(29, 18, 12.6, 11.6, -40)); [c.seg(18 + i * 5, 7, 18 + i * 5, 30, '#6ad8ff') for i in range(5)]; [c.seg(17, 9 + i * 5, 41, 9 + i * 5, '#6ad8ff') for i in range(5)]; c.fill(q, '#ffd24a', depth=2); c.fill([(30, 9), (24, 19), (29, 19), (26, 28), (36, 16), (30, 16)], '#fff27a', depth=2)
def torch(c): c.fill([(20, 22), (28, 22), (26, 46), (22, 46)], '#8a5c3c', depth=3); c.fill(rrect(17, 18, 31, 25, 2), '#5c667e', depth=3); c.fill(smooth([(16, 18), (15, 10), (21, 6), (23, 0), (29, 6), (33, 12), (31, 19), (24, 21)]), '#ff8a2c', depth=5, span=1.2); c.fill(smooth([(20, 17), (21, 11), (25, 7), (28, 13), (27, 18), (24, 19)]), '#fff08a', depth=3, line=False)
def can(c): q = c.mask(ell(20, 19, 13, 12)) & ~c.mask(ell(20, 19, 9.4, 8.4)); c.fill(q, '#2f6fb8', depth=2); c.fill([limb([(30, 34), (42, 17)], 6, 4)], '#3f8ae0', depth=3); c.fill([limb([(38, 14), (46, 20)], 4)], '#5aa8f8', depth=2); c.fill(rrect(7, 21, 33, 43, 4), '#3f8ae0', depth=8); c.fill(ell(20, 22, 11, 3), '#1c3a6a', depth=1); c.fill(rrect(7.4, 34, 32.6, 37), '#ffd24a', shade='cyl', line=False)
def hoe(c): c.fill([limb([(7, 44), (35, 11)], 4.6)], '#a8703c', depth=2); c.fill(smooth([(26, 5), (38, 4), (44, 12), (45, 26), (38, 24), (36, 15), (28, 12)]), '#b8c4d8', depth=4); c.fill(rrect(32, 8, 39, 15, 1), '#7a4e2c', depth=2)
def sprinkler(c): [c.fill([limb([(24, 34), (x, 44)], 3.4)], '#5c667e', depth=1.5) for x in (11, 24, 37)]; c.fill(rrect(19, 18, 29, 38, 3), '#b8c4d8', depth=4); c.fill(rrect(10, 13, 38, 19, 2.6), '#e8a03c', depth=3); [c.fill(smooth([(x, y - 4), (x + 2.6, y + 1), (x, y + 3.4), (x - 2.6, y + 1)]), '#6ac8ff', depth=2) for x, y in ((6, 9), (14, 5), (24, 3), (34, 5), (42, 9))]
def seedbag(c, col, pic): c.fill(smooth([(10, 12), (38, 12), (41, 26), (40, 44), (8, 44), (7, 26)]), '#e8d4a8', depth=7); c.fill([(9, 5), (39, 5), (37, 14), (11, 14)], col, depth=3); c.seg(11, 14, 37, 14, '#8a6a3c'); c.fill(ell(24, 29, 12, 11), '#fff8e8', depth=3); pic()
def potato(c, x=24, y=28, r=9): c.fill(smooth([(x - r, y), (x - r * .7, y - r * .7), (x + r * .3, y - r * .8), (x + r, y - r * .1), (x + r * .7, y + r * .7), (x - r * .4, y + r * .8)]), '#c8904a', depth=r * .8); [c.dot(x + a * r, y + b * r, '#7a5028') for a, b in ((-.5, -.2), (.1, .3), (.5, -.2), (-.1, -.4))]
def wheatear(c, x=24, y=28, s=1.): c.fill([limb([(x, y + 13 * s), (x, y - 9 * s)], 1.8)], '#c8902c', depth=1); [c.fill(ell(x + sx * 3.4 * s, y - 8 * s + i * 4.6 * s, 3.6 * s, 2 * s, sx * -50), '#ffc83a', depth=1.5) for i in range(4) for sx in (-1, 1)]; c.fill(ell(x, y - 12 * s, 2 * s, 3.6 * s), '#ffd86a', depth=1.5)
def tom(c, x=24, y=28, r=8): c.fill(ell(x, y, r, r * .9), '#e8402c', depth=r); c.fill(star(x, y - r * .7, r * .6, r * .2), '#4aa84a', depth=1.5); c.dot(x - r * .4, y - r * .2, '#ffd0b0'); c.dot(x - r * .4 + 1, y - r * .2, '#ffd0b0')
def iceb(c, x=24, y=28, r=6): [c.fill(ell(x + a * r, y + b * r, r * .62), '#4a8af0', depth=r * .5) for a, b in ((-.6, -.4), (.6, -.4), (0, -.1), (-.5, .5), (.5, .5), (0, 1))]; herb(c, x + 2, y - r * 1.1, r * .8, -20)
CROP = {'potato': ('#b8703c', potato), 'wheat': ('#e8a82c', wheatear), 'tomato': ('#e0483c', tom), 'strawberry': ('#f06a8a', lambda c: berry(c, 24, 29, 8)), 'iceberry': ('#5a9af0', lambda c: iceb(c, 24, 28, 7))}

# ================================================================ 作物（四個階段）
def sprout(c, col, n=1):
    for i, x in enumerate((14, 24, 34) if n else (24,)): h = 6 + (i == 1) * 3; c.fill([limb([(x, 46), (x, 46 - h)], 2)], col, depth=1); c.fill(ell(x - 3.4, 44 - h, 4, 2.2, 25), col, depth=2); c.fill(ell(x + 3.4, 44 - h, 4, 2.2, -25), col, depth=2)
def bush(c, col, w, h, fruit=None, dark=None):
    y = 45; r = h * .34; c.fill([limb([(24, y + 1), (24, y - h * .5)], 3)], '#5a7a3a', depth=1); d = dark or mix(col, INK, .25)
    c.fill([ell(24 - w * .3, y - h * .38, w * .3, r), ell(24 + w * .3, y - h * .38, w * .3, r), ell(24, y - h * .62, w * .34, r * 1.06)], d, depth=6)
    for x, a, rr in ((-.36, .3, 20), (.36, .3, -20), (-.22, .56, 35), (.22, .58, -35), (0, .84, 0), (0, .42, 0), (-.42, .5, 10), (.42, .52, -10)): c.fill(ell(24 + w * x, y - h * a, w * .15 + 1.4, w * .08 + 1.2, rr), col, depth=2.4)
    if fruit: [fruit(24 + w * a, y - h * b) for a, b in ((-.34, .3), (.32, .34), (-.05, .56), (.2, .78), (-.24, .74))]
def crop(c, kind, st):
    G = {'potato': '#5aa84a', 'wheat': '#a8b84a', 'tomato': '#4a9a4a', 'strawberry': '#5ab05a', 'iceberry': '#3a9a8a'}[kind]
    if st == 0: return sprout(c, G)
    if kind == 'wheat':
        g = (0, '#8ab84a', '#c8b84a', '#e8b83a')[st]
        for i, x in enumerate((8, 15, 22, 29, 36, 41)):
            h = (0, 18, 30, 33)[st] + (i * 7) % 5; lean = (i - 2.5) * .8; c.fill([limb([(x, 46), (x + lean, 46 - h)], 2)], g, depth=1); c.fill(ell(x + 3, 38 - i % 2 * 5, 4.6, 1.6, -40), g, depth=1)
            if st >= 2: [c.fill(ell(x + lean + sx * 2, 46 - h + j * 3.4, 2.6, 1.6, sx * -50), '#ffd04a' if st == 3 else '#d8c85a', depth=1.5) for j in range(4) for sx in (-1, 1)]
        return
    w, h = ((0, 0), (22, 18), (34, 30), (38, 36))[st]
    fr = None
    if st == 2: fr = lambda x, y: c.fill(ell(x, y, 2.2, 1.8), {'potato': '#ffffff', 'tomato': '#ffe04a', 'strawberry': '#ffffff', 'iceberry': '#d8f0ff'}[kind], depth=1.5)
    if st == 3 and kind == 'tomato': fr = lambda x, y: tom(c, x, y, 4.6)
    if st == 3 and kind == 'strawberry': fr = lambda x, y: berry(c, x, y, 4)
    if st == 3 and kind == 'iceberry': fr = lambda x, y: iceb(c, x, y, 3.8)
    if st == 3 and kind == 'potato': fr = lambda x, y: (c.fill(ell(x, y, 2.6, 2), '#f8f0ff', depth=1.5), c.dot(x, y, '#ffd24a')) if y < 25 else None
    bush(c, G, w, h, fr)
    if st == 3 and kind == 'potato': potato(c, 13, 42, 5.6); potato(c, 34, 42, 6); potato(c, 24, 43.4, 5)
def plant(kind, st): c = Px(48, 48); crop(c, kind, st); return c.image()

ING = dict(canyonfig=canyonfig, claw=claw, cod=cod, icefin=icefin, koi=koi, redcarp=redcarp, trout=trout, corehoney=corehoney, crystal=crystal, crystalherb=crystalherb, eel=eel, frogleg=frogleg, fungus=fungus, glowsilk=glowsilk, jam=jam, pickle=pickle, jellyfin=jellyfin, lakeprawn=lakeprawn, shrimp=shrimp, lizardtail=lizardtail, loin=loin, meat=meat, marsegg=marsegg, marsmilk=marsmilk, microbe=microbe, pearl=pearl, pepper=pepper, scraps=scraps, sundried=sundried, volcsalt=volcsalt, vil_gem=vilgem, icon_gear=gear, icon_save=disk, item_net=net, item_torch=torch, tool_can=can, tool_hoe=hoe, tool_sprinkler=sprinkler)
def build2():
    big = {'crystal': (48, 42), 'fungus': (42, 38), 'crystalherb': (42, 42), 'microbe': (42, 40), 'vil_gem': (40, 48), 'icon_gear': (36, 36), 'icon_save': (36, 36)}
    for n, f in ING.items(): art(auto(f, *big.get(n, (40, 38))), n)
    for n, k in ORE.items(): art(auto(nugget, 40, 34, k, gem=n in ('rare', 'titanium')), 'icon_' + n)
    for n, (k, f) in CROP.items():
        art(auto(lambda c: seedbag(c, k, lambda: f(c)), 40, 42), 'seed_' + n)
        for st in range(4): art(plant(n, st), 'crop_%s_%d' % (n, st))
    # 沒有圖的作物圖示：成熟的果實本身
    for n, (k, f) in CROP.items(): art(auto(f, 40, 38), 'fruit_' + n)
if __name__ == '__main__': build(); build2()
