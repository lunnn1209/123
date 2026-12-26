"""地底的生物（面向右邊）。"""
from px import *
def eye(c, x, y, r=2.2, col='#1c1430'):
    c.fill(ell(x, y, r, r * 1.1), '#ffffff', depth=2); c.fill(ell(x + r * .35, y + .2, r * .55, r * .7), col, shade='flat', line=False)
def frostbeetle(c, st=0):
    for i, x in enumerate((13, 20, 28, 35)): k = (1 if (i + st) % 2 else -1) * 1.5; c.fill([limb([(x, 24), (x - 2 + k, 29), (x - 1 + k, 34)], 3, 2)], '#33486e', depth=2)
    c.fill(ell(41, 21, 7.5, 7), '#4a74ac', depth=6); c.fill([limb([(44, 16), (48, 10), (47, 5)], 1.8, 1.2)], '#33486e', depth=2); c.fill(ell(47, 5, 1.7), '#d8f6ff', depth=2); eye(c, 44, 20)
    c.fill(smooth([(5, 24), (7, 12), (19, 5), (32, 8), (38, 19), (36, 26), (13, 28)]), '#5fb0ea', depth=11, span=1.1)
    c.path(smooth([(21, 6), (23, 16), (21, 27)], False), '#2a5a90')
    for x, y, r in ((12, 15, 2.6), (16, 22, 2), (29, 13, 2.8), (30, 21, 2)): c.fill([(x, y - r * 1.5), (x + r, y), (x, y + r * 1.2), (x - r, y)], '#e4fbff', depth=2)
def rockcrab(c, st=0, R='#a8674a', L='#6a3c30', A='#7d4a38', K='#d8805a', hot=None):
    for i, sx in enumerate((-1, 1)):
        for j in range(3): k = 1.5 if (j + st) % 2 else -1; c.fill([limb([(28 + sx * (8 + j * 3), 25), (28 + sx * (14 + j * 4), 28 + k), (28 + sx * (15 + j * 4), 36)], 3, 1.8)], L, depth=2)
        c.fill([limb([(28 + sx * 15, 22), (28 + sx * 22, 18), (28 + sx * 21, 13)], 4)], A, depth=3)
        q = c.mask(ell(28 + sx * 21, 9 - st, 6, 6.4)) & ~c.mask([(28 + sx * 20, 9 - st), (28 + sx * 26, -2), (28 + sx * 16, -2)]); c.fill(q, K, depth=5)
    c.fill(smooth([(10, 25), (13, 15), (21, 9), (36, 9), (43, 15), (46, 25), (38, 30), (18, 30)]), R, depth=11)
    for p in ([(14, 19), (20, 16), (21, 21), (15, 23)], [(24, 11), (32, 11), (31, 16), (25, 17)], [(36, 17), (42, 20), (40, 24), (35, 22)]): c.fill(p, hot or mix(R, '#d8b090', .35), depth=2.5)
    for sx in (-1, 1): eye(c, 28 + sx * 6, 25, 2.4)
    c.seg(26, 28.4, 30, 28.4, '#4a2420')
def glowmoth(c, st=0):
    for sx in (-1, 1):
        a = ((26 + sx * 3, 18), (26 + sx * 11, 3 + st * 9), (26 + sx * 24, 5 + st * 12), (26 + sx * 22, 17 + st * 7), (26 + sx * 10, 23)); c.fill(smooth(list(a)), '#8ff0c0', depth=5)
        c.fill(smooth([(26 + sx * 3, 22), (26 + sx * 14, 21 + st * 4), (26 + sx * 17, 29 + st * 2), (26 + sx * 9, 33), (26 + sx * 3, 28)]), '#4ac8a0', depth=4)
        c.fill(ell(26 + sx * 15, 11 + st * 9, 3.2), '#fff6a0', depth=3); c.fill(ell(26 + sx * 11, 27 + st, 2), '#fff6a0', depth=2)
        c.fill([limb([(26 + sx * 2, 11), (26 + sx * 5, 6), (26 + sx * 8, 5)], 1.4)], '#2a6a5a', depth=1)
    c.fill(ell(26, 23, 4.2, 10), '#f4ffe0', depth=4); c.path([(23, 24), (29, 24)], '#8ac8a0'); c.path([(23, 28), (29, 28)], '#8ac8a0'); c.fill(ell(26, 14, 5, 4.6), '#d8ffd8', depth=4)
    for sx in (-1, 1): c.fill(ell(26 + sx * 2.4, 14, 1.5, 1.9), '#1c3030', shade='flat', line=False); c.dot(26 + sx * 2.4 - 1, 13, '#ffffff')
def shroomfrog(c, st=0):
    c.dy -= 2 * st
    c.fill(ell(11, 34, 8, 5.5), '#5aa06a', depth=5); c.fill(smooth([(8, 34), (12, 23), (26, 19), (40, 23), (42, 33), (32, 38), (14, 38)]), '#6fc07a', depth=10); c.fill(smooth([(18, 31), (34, 30), (40, 34), (32, 38), (20, 38)]), '#e8f4c0', depth=4, line=False)
    for x in (16, 35): c.fill(rrect(x - 4, 36, x + 4, 40 + st * 2, 1.8), '#4a9060', depth=2)
    c.fill(smooth([(7, 23), (10, 11), (22, 4), (34, 9), (40, 22), (24, 26)]), '#e8583c', depth=10)
    for x, y, r in ((15, 14, 3), (25, 9, 3.4), (32, 17, 2.8), (21, 20, 2.2)): c.fill(ell(x, y, r, r * .85), '#fff4e0', depth=2)
    eye(c, 36, 26, 3); eye(c, 26, 27, 2.6); c.path(smooth([(25, 32), (32, 34), (39, 31)], False, 5), '#2f6040')

def legs6(c, xs, y0, y1, st, col, w=3):
    for i, x in enumerate(xs): k = 1.6 if (i + st) % 2 else -1.6; c.fill([limb([(x, y0), (x + 2 + k, (y0 + y1) / 2), (x + k, y1)], w, w * .6)], col, depth=2)
def crawler(c, st=0, col='#5aa83c', leg='#2f5a2c', glow='#c8ff8a', head='#7ac84a'):
    """圓殼的甲殼蟲。"""
    legs6(c, (11, 18, 26, 33), 25, 35, st, leg); c.fill(ell(40, 23, 8, 7.4), head, depth=6); [c.fill([limb([(43, 17), (46 + d, 11), (45 + d * 2, 6)], 1.6, 1)], leg, depth=1) for d in (0, 3)]; eye(c, 43, 21.6, 2.8); c.path([(41, 27), (46, 26)], leg)
    c.fill(smooth([(4, 26), (6, 14), (18, 5), (31, 8), (37, 19), (35, 28), (18, 30)]), col, depth=12); c.path(smooth([(19, 6), (21, 16), (19, 29)], False), mix(col, INK, .5)); [c.fill(ell(x, y, r, r * .8), glow, depth=2) for x, y, r in ((12, 16, 2.4), (13, 23, 1.8), (27, 14, 2.6), (28, 22, 1.8))]
def sporebug(c, st=0):
    crawler(c, st, '#a8b84a', '#5a5a2c', '#ffb0d8', '#c8d06a')
    for x, y, h in ((11, 9, 9), (20, 5, 12), (28, 8, 9)): c.fill([limb([(x, y), (x, y - h + 4)], 2.4)], '#fff4e0', depth=1); c.fill(smooth([(x - 5, y - h + 5), (x, y - h - 1), (x + 5, y - h + 5)]), '#f07ab8', depth=3)
def mouse(c, st=0, col='#d88a5a', belly='#ffe4c8', spark=False):
    c.fill([limb([(8, 27), (2, 22), (3, 12), (9, 9)] if not spark else [(8, 27), (2, 24), (8, 19), (2, 14), (8, 8)], 2.4, 1.6, not spark)], mix(col, INK, .25), depth=1)
    for i, x in enumerate((13, 19, 29, 35)): k = (3 if (i + st) % 2 else -3); c.fill([limb([(x, 28), (x + k, 35)], 3.4, 3)], mix(col, INK, .2), depth=2)
    c.fill(smooth([(5, 29), (8, 18), (18, 12), (30, 15), (36, 22), (34, 31), (18, 33)]), col, depth=10); c.fill(smooth([(10, 30), (20, 27), (32, 28), (30, 32), (18, 33)]), belly, depth=3, line=False)
    c.fill(ell(31, 9, 5, 6, -10), col, depth=4); c.fill(ell(31, 9.6, 2.8, 3.8, -10), '#ffb0a0', depth=2, line=False); c.fill(smooth([(29, 20), (34, 12), (42, 14), (49, 21), (45, 27), (34, 28)]), col, depth=7); c.fill(ell(37, 9, 4.6, 5.6, 14), col, depth=4); c.fill(ell(37.4, 9.6, 2.4, 3.4, 14), '#ffb0a0', depth=2, line=False)
    c.fill(ell(41, 19, 2, 2.4), '#1c1020', shade='flat', line=False); c.dot(40.4, 18, '#ffffff'); c.fill(ell(48.6, 21, 1.7), '#e0605a', depth=1); c.dot(44, 23, belly); c.dot(46, 25, belly)
    if spark: [c.fill([(x + 2, y - 5), (x - 3, y + 1), (x, y + 1), (x - 2, y + 6), (x + 4, y - 1), (x + 1, y - 1)], '#fff27a', depth=1.5) for x, y in ((14, 18), (24, 19))]; glint(c, (6, 5), (24, 5 + st * 2))
def sandmouse(c, st=0): mouse(c, st)
def sparkmouse(c, st=0): mouse(c, st, '#ffb02c', '#fff4c8', True)
def glint(c, *p):
    for x, y in p: c.dot(x, y, '#ffffff'); [c.dot(x + a, y + b, '#ffe9a0') for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))]
def frosthare(c, st=0):
    if st: c.dy -= 2
    W = '#e4f2ff'; c.fill(ell(6, 27, 4), '#ffffff', depth=3); c.fill([limb([(15, 30), (20 if not st else 8, 36)], 7, 4)], W, depth=3, bias=-1); c.fill([limb([(32, 30), (35 if not st else 40, 36)], 4.6, 3.4)], W, depth=2)
    c.fill(smooth([(6, 28), (10, 17), (22, 14), (33, 19), (36, 27), (30, 33), (14, 34)]), W, depth=10); c.fill([limb([(33, 12), (28, 3), (22, -2)], 5.6, 3.4)], W, depth=3); c.fill([limb([(37, 11), (36, 2), (33, -5)], 5.6, 3.4)], W, depth=3); c.fill([limb([(37, 10), (36, 2), (34, -2)], 2, 1.4)], '#8ac8ff', depth=1, line=False)
    c.fill(ell(37.4, 17, 8.4, 7.6), W, depth=7); c.fill(ell(40.6, 16, 1.9, 2.4), '#2a4a9a', shade='flat', line=False); c.dot(40, 15, '#ffffff'); c.dot(45, 18, '#ff8aa8'); c.dot(44, 18, '#ff8aa8'); [c.fill([(x, y - 3.4), (x + 2, y), (x, y + 2.4), (x - 2, y)], '#8ae0ff', depth=1) for x, y in ((15, 20), (22, 18), (20, 26))]
def jelly(c, st=0, col='#8ae0ff', rim='#c8f6ff', core='#ffffff'):
    h = 2 if st else 0
    for i, x in enumerate((10, 16, 22, 28, 34)): d = 2.6 if (i + st) % 2 else -2.6; c.fill([limb(smooth([(x, 20), (x + d, 27), (x - d, 33), (x + d * .5, 40 - h)], False, 5), 3, 1.4, False)], rim, depth=1.5)
    c.fill(smooth([(3 - h, 21 + h * .5), (7 - h * .5, 8), (22, 1 + h), (37 + h * .5, 8), (41 + h, 21 + h * .5), (32, 24), (22, 22), (12, 24)]), col, depth=13); c.fill(ell(22, 14, 6, 5), core, depth=4, line=False, ao=False); c.fill(ell(12, 10, 3, 2, -40), '#ffffff', shade='flat', line=False); [c.fill(ell(x, 16, 1.6, 2.2), '#1c3050', shade='flat', line=False, ao=False) for x in (27, 34)]
def icejelly(c, st=0): jelly(c, st)
def snowslug(c, st=0):
    d = 2 * st; c.fill(smooth([(2 + d, 33), (8 + d, 26), (20, 22), (34, 20), (44 - d, 24), (46 - d, 33), (24, 36)]), '#a8c8f0', depth=6); c.fill(smooth([(6 + d, 28), (9 + d, 13), (20, 6), (31, 12), (33, 25), (18, 29)]), '#eef8ff', depth=11); [c.fill(star(x, y, 3, 1.2, 6), '#7ac0f0', depth=1) for x, y in ((15, 16), (24, 20), (22, 11))]
    [c.fill([limb([(39 - d, 23), (a - d, b)], 2.6)], '#a8c8f0', depth=1) for a, b in ((38, 12), (44, 13))]; [c.fill(ell(a - d, b, 2.6), '#ffffff', depth=1.5) for a, b in ((38, 11), (44, 12))]; [c.dot(a - d, b, '#1c2040') for a, b in ((38, 11), (39, 11), (44, 12), (45, 12))]; c.path([(41 - d, 29), (45 - d, 28)], '#5a7ab0')
def moth(c, st, wing, wing2, spot, body_, headc):
    glowmoth(c, st)
def dustmoth(c, st=0):
    for sx in (-1, 1):
        c.fill(smooth([(26 + sx * 3, 18), (26 + sx * 12, 4 + st * 9), (26 + sx * 24, 6 + st * 12), (26 + sx * 21, 18 + st * 6), (26 + sx * 10, 23)]), '#e0b080', depth=5); c.fill(smooth([(26 + sx * 3, 22), (26 + sx * 13, 21 + st * 4), (26 + sx * 16, 28 + st * 2), (26 + sx * 9, 32), (26 + sx * 3, 28)]), '#c08a5a', depth=4)
        c.fill(ell(26 + sx * 15, 11 + st * 9, 3.4), '#7a4a34', depth=2); c.fill(ell(26 + sx * 15, 11 + st * 9, 1.6), '#ffd8a0', depth=1, line=False); c.fill([limb([(26 + sx * 2, 11), (26 + sx * 6, 5), (26 + sx * 10, 5)], 2)], '#8a5a3c', depth=1)
    c.fill(ell(26, 23, 4.6, 10), '#fff0d8', depth=4); c.path([(23, 24), (29, 24)], '#c89a70'); c.path([(23, 28), (29, 28)], '#c89a70'); c.fill(ell(26, 15, 6, 5), '#fff0d8', depth=4); [(c.fill(ell(26 + sx * 2.8, 14.6, 1.7, 2.1), '#2c1c20', shade='flat', line=False), c.dot(26 + sx * 2.8 - 1, 13.6, '#ffffff')) for sx in (-1, 1)]
def mimic(c, st=0):
    legs6(c, (12, 20, 28, 36), 30, 40, st, '#8a4a5a'); c.fill(smooth([(15, 20), (33, 20), (36, 34), (12, 34)]), '#f8e8d0', depth=7); [c.fill(ell(x, 25, 2.6, 3), '#1c1020', shade='flat', line=False) for x in (21, 30)]; c.dot(20, 24, '#ffffff'); c.dot(29, 24, '#ffffff'); c.fill(smooth([(18, 29), (24, 30), (31, 29), (28, 33), (21, 33)]), '#7a1c30', shade='flat', line=False); [c.fill([(x, 29.4), (x + 3, 29.4), (x + 1.5, 32)], '#ffffff', shade='flat', line=False, ao=False) for x in (19.6, 26.4)]
    c.fill(smooth([(2, 20), (7, 7), (24, 0), (41, 7), (46, 20), (24, 25)]), '#d86a3c', depth=12); [c.fill(ell(x, y, r, r * .8), '#fff0d0', depth=2) for x, y, r in ((13, 12, 3.4), (25, 7, 4), (37, 14, 3), (24, 17, 2.4))]
def mimic_h(c): import food; food.fungus(c)
def rock_h(c, col='#8a5a44', hot=None):
    c.fill(smooth([(3, 34), (6, 20), (16, 11), (30, 9), (42, 19), (46, 34), (24, 38)]), col, depth=12); [c.fill(p, hot or mix(col, '#ffffff', .15), depth=2) for p in ([(9, 25), (16, 23), (17, 29), (11, 31)], [(20, 13), (28, 12), (30, 18), (23, 19)], [(34, 23), (40, 22), (41, 29), (35, 29)], [(23, 25), (28, 25), (27, 29)])]
def coalcrab(c, st=0): rockcrab(c, st, '#4a4250', '#2c2632', '#3a3240', '#6a5a68', '#ff8a3a')
def lavalizard(c, st=0):
    for i, (x, y) in enumerate(((14, 26), (20, 27), (30, 27), (35, 26))): k = 2.4 if (i + st) % 2 else -2.4; c.fill([limb([(x, y), (x + k - 1, 30), (x + k + 2, 34)], 4, 2.6)], '#a82c20', depth=2)
    c.fill([limb([(16, 24), (7, 25), (1, 19 + st * 2), (4, 10)], 8, 2)], '#e0502a', depth=4); c.fill(smooth([(10, 25), (15, 17), (27, 15), (37, 19), (38, 27), (24, 30)]), '#e0502a', depth=7); c.fill(smooth([(34, 20), (40, 12), (48, 15), (50, 21), (44, 26), (35, 26)]), '#f0643a', depth=6); eye(c, 43, 16.4, 2.6)
    [c.fill([(x - 3, y + 2), (x, y - 6), (x + 3, y + 2)], '#ffc03a', depth=2) for x, y in ((14, 16), (20, 13), (26, 12), (32, 14))]; [c.fill(ell(x, 23, 1.8), '#ffd86a', depth=1, line=False) for x in (17, 24, 31)]; c.path([(44, 22), (49, 21)], '#6a1c18')
def firebat(c, st=0):
    for sx in (-1, 1): y = -8 if st == 0 else 9; c.fill([(26 + sx * 4, 17), (26 + sx * 13, 12 + y), (26 + sx * 26, 14 + y * 1.2), (26 + sx * 22, 24 + y * .7), (26 + sx * 17, 21 + y * .5), (26 + sx * 13, 27 + y * .3), (26 + sx * 9, 22 + y * .2), (26 + sx * 4, 26)], '#c8301f', depth=5); [c.path([(26 + sx * 5, 18), (26 + sx * a, b + y)], '#ff9a4a') for a, b in ((14, 14), (22, 17))]
    c.fill(ell(26, 20, 8, 9), '#e8542a', depth=8); [c.fill([(26 + sx * 2, 13), (26 + sx * 6, 3), (26 + sx * 8, 15)], '#e8542a', depth=3) for sx in (-1, 1)]; [c.fill(ell(26 + sx * 3.4, 18, 2.2, 2.6), '#fff27a', shade='flat', line=False) for sx in (-1, 1)]; [c.fill(ell(26 + sx * 3 + .4, 18.4, .9, 1.6), '#4a1010', shade='flat', line=False, ao=False) for sx in (-1, 1)]
    [c.fill([(26 + sx * 2 - 1.2, 23), (26 + sx * 2 + 1.2, 23), (26 + sx * 2, 26)], '#ffffff', shade='flat', line=False) for sx in (-1, 1)]; c.fill(smooth([(23, 13), (24, 7), (26, 4), (29, 8), (29, 13)]), '#ffc03a', depth=3)
def abysseel(c, st=0, col='#5a3fb0', belly='#c8b0ff', glow='#6af0ff', fin='#8a5ae0'):
    d = 3 if st else -3; P = [(2, 18 + d), (10, 17 - d), (20, 17 + d), (31, 16 - d * .5), (41, 16)]; c.fill(smooth([(6, 14 + d * .5), (14, 6 - d * .6), (24, 8 + d * .6), (34, 5), (38, 12), (22, 16), (10, 18)]), fin, depth=3)
    c.fill([limb(P, 3, 14)], col, depth=6); c.fill([limb([(a, b + 2 + i) for i, (a, b) in enumerate(P)], 1, 4)], belly, depth=2, line=False); c.fill(ell(42, 16, 7.4, 6.6), col, depth=6); eye(c, 44, 14, 2.6, '#c02040'); c.fill([(41, 19), (49, 17.6), (48, 21), (42, 22)], '#2a1040', shade='flat', line=False); [c.fill([(x, 18.6), (x + 1.8, 18.4), (x + .8, 21)], '#ffffff', shade='flat', line=False, ao=False) for x in (42.4, 45.4)]
    [c.fill(ell(a, b - 1, 1.7), glow, depth=1) for a, b in P[1:4]]
def crysturtle(c, st=0):
    for i, x in enumerate((10, 30)): k = 2 if (i + st) % 2 else -2; c.fill(rrect(x + k - 4, 26, x + k + 4, 37, 3), '#7a8ab0', depth=3)
    c.fill([limb([(34, 25), (42, 20), (44, 16)], 7, 7)], '#8a9ac0', depth=4); c.fill(ell(45, 16, 5.6, 5), '#8a9ac0', depth=4); c.fill(ell(47, 15, 1.4, 1.9), '#1c1430', shade='flat', line=False); c.dot(46.4, 14, '#ffffff'); c.path([(46, 19), (50, 18)], '#4a5478')
    [c.fill([(x - w, y), (x - w * .4, y - h), (x + w * .5, y - h * .8), (x + w, y)], k, depth=3, span=1.2) for x, y, w, h, k in ((9, 17, 5, 12, '#a87af0'), (29, 15, 5, 13, '#a87af0'), (19, 13, 6, 18, '#c89aff'))]; c.fill(smooth([(1, 28), (4, 17), (18, 10), (33, 16), (37, 28), (19, 31)]), '#6a4ab8', depth=11); [c.fill([(x, y - 4), (x + 4, y), (x, y + 4), (x - 4, y)], '#b89aff', depth=2) for x, y in ((11, 21), (20, 17), (28, 22), (19, 26))]
def ghostfish(c, st=0):
    d = 3 if st else 0; c.fill([(10, 18), (1, 9 + d), (4, 18), (1, 29 - d)], '#d8c8ff', depth=3); c.fill(smooth([(18, 9), (25, 1), (34, 8)]), '#c8b8ff', depth=2); b = smooth([(8, 18), (16, 8), (32, 6), (45, 16), (40, 27), (22, 29)]); c.fill(b, '#a89af0', depth=10); c.fill(smooth([(14, 22), (28, 22), (42, 20), (34, 28), (20, 28)]), '#e8e0ff', depth=3, clip=b, line=False); [c.fill(smooth([(x, 12), (x + 2, 17), (x, 23)] + [(x + 2.4, 23), (x + 4, 17), (x + 2.4, 12)]), '#7af0ff', shade='flat', line=False, ao=False) for x in (16, 23)]; eye(c, 36, 14.6, 3.6, '#2a1c6a'); c.path([(39, 22), (43, 21)], '#5a4a9a'); c.fill([limb([(38, 6), (42, 0), (47, 3)], 1.4)], '#a89af0', depth=1); c.fill(ell(47.6, 4.4, 2.6), '#fff6a0', depth=2)

# ================================================================ Boss（用 100 單位左右的畫布）
def maw(c, x, y, w, h, teeth=4, col='#3a0c1c'):
    c.fill(smooth([(x - w, y - h * .3), (x, y - h * .5), (x + w, y - h * .6), (x + w * .8, y + h * .5), (x - w * .4, y + h * .5)]), col, shade='flat', line=False)
    for i in range(teeth): t = x - w * .7 + i * w * 1.6 / teeth; c.fill([(t, y - h * .45), (t + w * .32, y - h * .45), (t + w * .16, y)], '#fff8e8', shade='flat', line=False, ao=False)
def guardian(c, st=0, A='#6a4a9a', B='#a88ad0', G='#d890ff', leg='#4a3470', eyec='#ffd24a', mech=False, belly='#8a5a7a'):
    """守護巨獸：背上長滿結晶、六隻腳的大甲獸。"""
    for i, x in enumerate((24, 50, 74)): k = (4 if (i + st) % 2 else -3); c.fill([limb([(x + 6, 46), (x + 10 + k, 58), (x + 8 + k, 72)], 10, 7)], leg, depth=4, bias=-1); c.fill(smooth([(x + 2 + k, 70), (x + 12 + k, 69), (x + 17 + k, 75), (x + 1 + k, 75)]), leg, depth=3, bias=-1)
    c.fill([limb([(26, 44), (10, 44), (-6, 34 + st * 3), (-14, 18 + st * 5)], 22, 4)], A, depth=8); [c.fill([(x - 4, y + 3), (x - 3, y - 7), (x + 5, y + 2)], G, depth=2) for x, y in ((-11, 20 + st * 5), (-2, 28 + st * 3), (10, 32))]
    c.fill(smooth([(12, 52), (20, 40), (50, 36), (82, 42), (88, 54), (60, 62), (26, 62)]), belly, depth=10)
    [c.fill([(x - w, y), (x - w * .5 + l, y - h), (x + w * .3 + l, y - h * .9), (x + w, y)], G, depth=4, span=1.25) for x, y, w, h, l in ((24, 26, 6, 18, -6), (38, 18, 7, 26, -3), (54, 16, 8, 30, 1), (70, 22, 6, 20, 4))]
    for x0, x1, y in ((62, 90, 21), (38, 70, 14), (14, 46, 20)): c.fill(smooth([(x0, 50), (x0 + 1, y + 10), ((x0 + x1) / 2, y), (x1 - 1, y + 10), (x1 + 1, 48), ((x0 + x1) / 2, 53)]), A, depth=13); c.path(smooth([(x0 + 4, y + 12), ((x0 + x1) / 2, y + 4), (x1 - 5, y + 12)], False), B)
    for i, x in enumerate((18, 44, 70)): k = (4 if (i + st) % 2 == 0 else -3); c.fill([limb([(x, 48), (x - 3 + k, 60), (x + 1 + k, 74)], 13, 9)], A, depth=6); c.fill(ell(x - 1 + k * .5, 58, 7, 6), B if mech else A, depth=5); c.fill(smooth([(x - 7 + k, 73), (x + 6 + k, 71), (x + 13 + k, 79), (x - 7 + k, 79)]), leg, depth=4); [c.fill([(x + a + k, 76), (x + a + 5 + k, 77), (x + a + 4 + k, 80.6)], '#f4ead8', depth=1) for a in (2, 8)]
    c.fill(smooth([(80, 44), (82, 28), (96, 22), (112, 28), (122, 42), (112, 52), (94, 56)]), A, depth=13); c.fill(smooth([(94, 48), (108, 48), (120, 46), (116, 58), (100, 61), (92, 56)]), belly, depth=5); maw(c, 108, 49, 12, 8, 5); c.fill([(96, 26), (92, 8), (103, 24)], '#f4ead8', depth=3); c.fill([(108, 28), (112, 12), (115, 31)], '#f4ead8', depth=3); c.fill(smooth([(99, 37), (105, 33), (110, 37), (105, 41)]), '#1c0c20', shade='flat', line=False); c.fill(ell(105.4, 37, 3, 3), eyec, depth=2, line=False); c.fill(ell(106, 37, 1, 2.4), '#1c0c20', shade='flat', line=False, ao=False); c.fill([limb([(97, 33), (111, 33)], 3)], B, depth=2)
def shadow(c, st=0):
    guardian(c, st, '#3a2c58', '#7a5aa8', '#ff5ac8', '#241a3c', '#ff4a6a', belly='#54305a')
    [c.fill([limb(smooth([(x, y), (x - 5, y - 9), (x + 3, y - 16), (x - 3, y - 25 + st * 4)], False, 5), 6, 1.4, False)], '#4a3478', depth=2) for x, y in ((8, 28), (32, 12), (82, 16))]; c.fill(ell(54, 32, 8), '#ff5ac8', depth=7, span=1.3); c.fill(ell(52, 30, 3), '#ffe0f4', shade='flat', line=False)
def templemech(c, st=0):
    """遺跡守衛機兵：石頭和金屬做的四腳機器，胸口有一個凹槽。"""
    M, D, G = '#9a9478', '#6a6450', '#6af0c8'
    for i, x in enumerate((20, 66)): k = 4 if (i + st) % 2 else -3; c.fill([limb([(x + 8, 48), (x + 12 + k, 62)], 9)], D, depth=4, bias=-1); c.fill(rrect(x + 4 + k, 60, x + 22 + k, 78, 3), D, depth=4, bias=-1)
    c.fill(rrect(10, 22, 90, 58, 12), M, depth=14); c.fill(rrect(4, 14, 40, 38, 9), M, depth=9, bias=.3); c.fill(rrect(58, 14, 92, 38, 9), M, depth=9, bias=.3); c.fill(rrect(26, 6, 74, 20, 5), D, depth=5); [c.path(p, G) for p in ([(10, 26), (18, 26), (22, 20), (34, 20)], [(10, 27), (18, 27), (22, 21), (34, 21)], [(62, 26), (72, 26), (76, 20), (86, 20)], [(62, 27), (72, 27), (76, 21), (86, 21)], [(16, 48), (28, 48), (32, 54)], [(16, 49), (28, 49), (32, 55)])]
    c.fill(ell(50, 40, 12), D, depth=5); c.fill(ell(50, 40, 8.4), '#1c2c2c', depth=2); c.fill(star(50, 40, 6.6, 3, 4), G, depth=3, span=1.3)
    for i, x in enumerate((12, 60)): k = 4 if (i + st) % 2 == 0 else -3; c.fill([limb([(x + 6, 48), (x + 4 + k, 62)], 12)], M, depth=5); c.fill(ell(x + 5 + k * .4, 56, 7.4), D, depth=5); c.fill(rrect(x - 5 + k, 62, x + 17 + k, 80, 4), M, depth=6); [c.fill(rrect(x - 4 + k + j * 7, 74, x + 1 + k + j * 7, 81, 1), D, depth=2) for j in range(3)]
    c.fill([limb([(86, 34), (98, 28)], 9)], D, depth=4); c.fill([(92, 14), (112, 12), (124, 22), (122, 38), (104, 44), (92, 38)], M, depth=9); c.fill([(98, 21), (122, 20), (122, 29), (99, 30)], '#1c2c2c', depth=2); c.fill(rrect(107, 21.6, 116, 28.4, 2), '#ff6a3a', depth=3, span=1.3); [c.fill(rrect(x, 32, x + 4, 40, 1), D, depth=1.5) for x in (104, 110, 116)]; c.fill([(98, 13), (92, 0), (104, 11)], '#e8c060', depth=3); c.fill([(108, 12), (110, -3), (115, 13)], '#e8c060', depth=3)
    [c.fill(p, '#5a9a4a', depth=2) for p in (smooth([(30, 8), (38, 4), (46, 7), (40, 12)]), smooth([(6, 34), (12, 32), (14, 40), (8, 42)]))]
def sandworm(c, st=0):
    d = 4 if st else -2; S = '#d89a5a'; P = [(4, 62), (16, 50 + d), (30, 60 - d), (46, 46 + d * .5), (56, 28), (72, 18)]
    for i, (x, y) in enumerate(smooth(P, False, 4)[:-1]): c.fill(ell(x, y, 10 + i * .55, 11 + i * .5), S if i % 2 else '#c0824a', depth=9)
    c.fill(ell(76, 20, 18, 17), S, depth=14); c.fill(ell(84, 22, 12, 13), '#7a2c34', depth=5); c.fill(ell(85, 22, 7.6, 8.6), '#2c0c18', depth=2)
    for i in range(10): a = i * math.pi / 5; x, y = 84 + 11 * math.cos(a), 22 + 12 * math.sin(a); c.fill([(x + 2.4 * math.sin(a), y - 2.4 * math.cos(a)), (x - 2.4 * math.sin(a), y + 2.4 * math.cos(a)), (84 + 5 * math.cos(a), 22 + 5.6 * math.sin(a))], '#fff4dc', depth=1.5)
    [eye(c, x, y, r, '#5a1c1c') for x, y, r in ((68, 9, 3.6), (76, 5, 2.8), (63, 16, 2.6))]; [c.fill([(x - 4, y), (x, y - 9), (x + 4, y)], '#8a5434', depth=2) for x, y in ((14, 40 + d), (30, 48 - d), (44, 34))]; [c.fill(ell(x, 70, 7, 3), '#b8683c', depth=2) for x in (0, 12, 34)]
def icecrab(c, st=0):
    I, D = '#6ac0e8', '#3a6a9a'
    for sx in (-1, 1):
        for j in range(3): k = 3 if (j + st) % 2 else -2; c.fill([limb([(50 + sx * (18 + j * 6), 48), (50 + sx * (32 + j * 7), 52 + k), (50 + sx * (34 + j * 8), 70)], 7, 3)], D, depth=3)
        c.fill([limb([(50 + sx * 30, 42), (50 + sx * 46, 32), (50 + sx * 44, 20)], 9)], D, depth=5); q = c.mask(ell(50 + sx * 45, 11 - st * 2, 14, 15)) & ~c.mask([(50 + sx * 43, 12 - st * 2), (50 + sx * 58, -10), (50 + sx * 34, -10)]); c.fill(q, I, depth=10)
    [c.fill([(x - w, y), (x + l - w * .3, y - h), (x + l + w * .4, y - h * .85), (x + w, y)], '#d8f8ff', depth=4) for x, y, w, h, l in ((26, 24, 6, 18, -5), (40, 18, 7, 26, -2), (57, 17, 7, 28, 2), (73, 24, 6, 19, 5))]
    c.fill(smooth([(12, 48), (18, 26), (36, 14), (64, 14), (82, 26), (88, 48), (68, 60), (32, 60)]), I, depth=20); [c.fill(p, '#c8f0ff', depth=3) for p in ([(28, 26), (42, 20), (46, 30), (34, 36)], [(56, 19), (70, 25), (68, 34), (56, 31)], [(42, 38), (56, 37), (50, 45)])]; [(c.fill([limb([(50 + sx * 9, 50), (50 + sx * 10, 43)], 4)], D, depth=2), eye(c, 50 + sx * 10, 43, 5, '#1c3a8a')) for sx in (-1, 1)]; c.fill([limb([(43, 55), (50, 57), (57, 55)], 3)], D, depth=1)
def sporequeen(c, st=0):
    P, W = '#b84a9a', '#f4e4d8'
    for sx in (-1, 1):
        for j, (a, b) in enumerate(((22, 66), (36, 70), (48, 62))): d = 3 if (j + st) % 2 else -3; c.fill([limb([(50 + sx * 10, 54), (50 + sx * a, 58 + d), (50 + sx * (a + 6), b + 8)], 8, 3)], '#8a5a78', depth=3)
    c.fill(smooth([(32, 40), (68, 40), (74, 68), (62, 78), (38, 78), (26, 68)]), W, depth=16); [eye(c, 50 + sx * 11, 54, 5.4, '#7a1c5a') for sx in (-1, 1)]; maw(c, 50, 66, 10, 8, 5); c.fill(smooth([(2, 40), (10, 16), (50, 0), (90, 16), (98, 40), (74, 46), (50, 42), (26, 46)]), P, depth=24)
    [c.fill(ell(x, y, r, r * .85), k, depth=5) for x, y, r, k in ((26, 22, 7, '#ffc8e8'), (50, 13, 8, '#c8ff8a'), (74, 23, 7, '#ffc8e8'), (38, 34, 5, '#c8ff8a'), (63, 33, 5.4, '#ffc8e8'), (88, 34, 4, '#c8ff8a'), (12, 34, 4, '#c8ff8a'))]; [c.fill(ell(x, y + st * 3, 3), '#c8ff8a', depth=2) for x, y in ((8, 4), (92, 2), (70, -4))]
def lavawyrm(c, st=0):
    d = 4 if st else -2; S = '#7a2c28'; P = [(2, 58), (14, 44 + d), (30, 58 - d), (46, 44 + d * .5), (54, 26), (70, 20)]
    for i, (x, y) in enumerate(smooth(P, False, 4)[:-1]): c.fill(ell(x, y, 9 + i * .5, 10 + i * .46), S if i % 2 else '#ff8a2c', depth=8, span=1 if i % 2 else 1.2)
    [c.fill([(x - 5, y), (x - 2, y - 13), (x + 5, y)], '#ffc03a', depth=2) for x, y in ((12, 34 + d), (28, 46 - d), (43, 34), (52, 14))]; c.fill(smooth([(58, 24), (62, 8), (78, 4), (94, 12), (106, 20), (102, 28), (84, 34), (66, 34)]), S, depth=13); c.fill(smooth([(74, 30), (88, 30), (102, 27), (98, 38), (80, 42), (70, 36)]), '#a83c2c', depth=5); maw(c, 90, 30, 13, 9, 5, '#ffb02c'); [c.fill([(x, y), (x - 14, y - 12), (x + 6, y - 4)], '#f4e0c0', depth=3) for x, y in ((66, 10), (76, 6))]; c.fill(smooth([(80, 15), (87, 12), (92, 17), (86, 20)]), '#fff27a', depth=2); c.fill(ell(87, 16, 1.4, 3), '#4a0c10', shade='flat', line=False, ao=False); [c.fill(ell(x, y, 2.4), '#ffc03a', depth=2) for x, y in ((100, 17), (70, 24), (76, 27))]
def frosteel(c, st=0):
    d = 6 if st else -5; I = '#4aa8e0'; P = [(0, 40 + d), (18, 40 - d), (40, 38 + d), (62, 32 - d * .4), (82, 30)]; c.fill(smooth([(8, 32 + d * .5), (22, 14 - d * .6), (38, 22 + d * .6), (54, 8), (74, 12), (78, 26), (44, 36), (16, 40)]), '#a8e8ff', depth=6); [c.path([(a, b), (a - 3, b - 12)], '#5ab0e0') for a, b in ((24, 32), (38, 34), (54, 26), (68, 24))]
    c.fill([limb(P, 6, 32)], I, depth=13); c.fill([limb([(a, b + 4 + i * 1.8) for i, (a, b) in enumerate(P)], 2, 9)], '#e4f8ff', depth=4, line=False); c.fill(smooth([(74, 30), (78, 16), (94, 12), (110, 22), (116, 32), (104, 42), (84, 46)]), I, depth=13); maw(c, 104, 36, 11, 9, 5, '#12305a'); eye(c, 98, 23, 4.6, '#c02848'); [c.fill([(x - 4, y + 3), (x - 8, y - 14), (x + 4, y)], '#e4fbff', depth=2) for x, y in ((84, 16), (92, 13))]; [c.fill([(x, y - 6), (x + 4, y), (x, y + 5), (x - 4, y)], '#d8f8ff', depth=2) for x, y in ((26, 38), (42, 34), (58, 30), (72, 27))]
def fireray(c, st=0):
    y = -14 if st == 0 else 10
    c.fill([limb([(24, 36), (8, 38), (-8, 34 + y * .3), (-18, 24)], 7, 2)], '#c83a24', depth=3); c.fill([(-20, 26), (-26, 14), (-14, 20)], '#ffc03a', depth=2)
    c.fill(smooth([(30, 30), (34, 16 + y), (52, 2 + y * 1.4), (62, 8 + y), (64, 26)]), '#e0502a', depth=7, bias=-1); c.fill(smooth([(14, 36), (30, 24), (58, 18), (84, 26), (94, 34), (80, 42), (46, 46), (26, 42)]), '#e0502a', depth=12); c.fill(smooth([(26, 34), (22, 48 - y), (38, 66 - y * 1.5), (56, 58 - y), (68, 38)]), '#f0683a', depth=8); [c.path(smooth([(36 + i * 9, 40), (33 + i * 8, 48 - y * .7), (38 + i * 5, 57 - y * 1.1)], False), '#ffc86a') for i in range(3)]
    [c.fill([(x - 4, 26), (x - 6, 12), (x + 5, 24)], '#ffc03a', depth=2) for x in (32, 44, 56, 68)]; [c.fill([limb([(90, 34 + s * 3), (100, 34 + s * 8), (104, 34 + s * 4)], 4, 2)], '#ffc03a', depth=2) for s in (-1, 1)]; eye(c, 82, 30, 3.8, '#5a1010'); c.path(smooth([(84, 38), (90, 38), (93, 35)], False), '#5a1410'); [c.fill(ell(x, z, 2.6), '#ffe08a', depth=2) for x, z in ((38, 34), (50, 32), (62, 31))]
def stormeye(c, st=0):
    S = '#c88a52'
    for i in range(7):
        a = i * math.pi * 2 / 7 + st * .4; x, y = 50 + 34 * math.cos(a), 42 + 30 * math.sin(a); c.fill([limb(smooth([(50 + 20 * math.cos(a - .5), 42 + 18 * math.sin(a - .5)), (x, y), (50 + 44 * math.cos(a + .5), 42 + 38 * math.sin(a + .5)), (50 + 42 * math.cos(a + .95), 42 + 36 * math.sin(a + .95))], False, 6), 17, 2, False)], S if i % 2 else '#e0ac70', depth=6)
    c.fill(ell(50, 42, 27, 25), '#8a5434', depth=8); c.fill(ell(50, 42, 21, 19), '#fff4dc', depth=14); c.fill(ell(53, 42, 12, 13), '#ff8a2c', depth=9, span=1.3); c.fill(ell(54, 42, 4.4, 10), '#2c0c14', shade='flat', line=False); c.fill(ell(47, 35, 4, 3), '#ffffff', shade='flat', line=False); [c.path(smooth(p, False), '#e0605a') for p in ([(31, 36), (36, 38), (40, 37)], [(32, 50), (37, 47), (41, 48)], [(68, 52), (66, 48)])]; [c.fill(ell(x, y, r), '#7a4a34', depth=2) for x, y, r in ((6, 20, 4), (92, 12, 5), (95, 66, 4), (12, 76, 5), (56, -2, 3))]

SMALL = dict(crawler=(48, 34), sandmouse=(48, 33), rockcrab=(48, 34), dustmoth=(48, 34), frostbeetle=(48, 34), frosthare=(46, 38), icejelly=(42, 38), snowslug=(48, 32), sporebug=(48, 40), shroomfrog=(46, 38), glowmoth=(48, 34), mimic=(46, 38), lavalizard=(50, 30), firebat=(50, 34), coalcrab=(48, 34), sparkmouse=(48, 33), abysseel=(54, 27), crysturtle=(50, 36), ghostfish=(48, 32))
BIG = dict(boss=guardian, boss_shadow=shadow, boss_templemech=templemech, boss_sandworm=sandworm, boss_icecrab=icecrab, boss_sporequeen=sporequeen, boss_lavawyrm=lavawyrm, boss_frosteel=frosteel, boss_fireray=fireray, boss_stormeye=stormeye)
def pair(fn, w, h, **kw):
    """兩格動畫用同一個大小和同一條地平線，走路才不會忽大忽小。"""
    big = 200; b = None; ims = []
    for st in (0, 1):
        q = Px(big, big, 1, 50, 60); fn(q, st, **kw); x = q.image().getbbox(); b = x if b is None else (min(b[0], x[0]), min(b[1], x[1]), max(b[2], x[2]), max(b[3], x[3]))
    O = Z; k = min((w - 2.5 * O) / (b[2] - b[0] - 2 * O), (h - 2.5 * O) / (b[3] - b[1] - 2 * O)); W = -(-math.ceil((b[2] - b[0] - 2 * O) * k + 3 * O) // Z) * Z; H = -(-math.ceil((b[3] - b[1] - 2 * O) * k + 2 * O) // Z) * Z
    for st in (0, 1): c = Px(W, H, k, 1.4 * O / k - (b[0] + O - 50), (H - O) / k - (b[3] - O - 60)); fn(c, st, **kw); ims.append(c.image())
    return ims
def build():
    for n, (w, h) in SMALL.items():
        for i, im in zip('ab', pair(globals()[n], w, h)): art(im, n + '_' + i)
    for n, f in BIG.items():
        for i, im in zip('ab', pair(f, 150, 118)): art(im, n + '_' + i)
    art(auto(rock_h, 46, 30), 'rockcrab_h'); art(auto(rock_h, 46, 30, '#443c48', '#ff8a3a'), 'coalcrab_h'); art(auto(mimic_h, 44, 38), 'mimic_h')
if __name__ == '__main__': build()
