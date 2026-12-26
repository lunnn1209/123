"""World/Objects 的小擺設。每張圖的大小都不能改（場景的位置和碰撞是照圖的大小排的）。"""
from px import *
import food as F
OBJ = {}
def O(name, w, h, **kw):
    def d(fn): OBJ[name] = (fn, w, h, kw); return fn
    return d
WOOD, DW, ST, DS, BL = '#b0764a', '#7a4a30', '#aab6cc', '#5c667e', '#3a4258'
def box(c, x0, y0, x1, y1, col, r=2, d=5, **k): c.fill(rrect(x0, y0, x1, y1, r), col, depth=d, **k)
def legs(c, xs, y0, y1, w, col): [box(c, x, y0, x + w, y1, col, 1, 2) for x in xs]
def table(c, w, y, h, top=WOOD, leg=DW, th=8, m=6): legs(c, (m, w - m - 7), y + 4, h - 2, 7, leg); box(c, 2, y, w - 2, y + th, top, 2, 4)
def mound(c, cx, y, rx, ry, col='#c0683f'): c.fill(smooth([(cx - rx, y + ry), (cx - rx * .7, y - ry * .3), (cx, y - ry), (cx + rx * .7, y - ry * .2), (cx + rx, y + ry), (cx, y + ry * 1.2)]), col, depth=min(8, ry)); [c.dot(cx + a * rx, y + b * ry, mix(col, INK, .45)) for a, b in ((-.5, .4), (.1, .1), (.5, .6), (-.1, .7))]
def screen(c, x0, y0, x1, y1, col='#5af0c8', kind='wave'):
    box(c, x0, y0, x1, y1, '#16222e', 2, 2); w, m = x1 - x0, (y0 + y1) / 2
    if kind == 'wave': c.path([(x0 + 2 + (w - 5) * i / 6, m + (y1 - y0) * .26 * (0, 0, -1, 1, -.5, 0, 0)[i]) for i in range(7)], col)
    else: [c.seg(x0 + 3, y0 + 3 + i * 3, x0 + 3 + (w - 7) * (.9, .5, .7, .4)[i % 4], y0 + 3 + i * 3, col) for i in range(int((y1 - y0 - 4) // 3))]
def crystals(c, base, L, col='#8a6af0', rock='#4a4a78', rx=0, cx=0):
    for x, w, h, l in L: c.fill([(x - w, base), (x - w + l * .6, base - h * .72), (x + l, base - h), (x + w + l * .6, base - h * .66), (x + w, base)], col, depth=w * .9, span=1.2); c.path([(x - w * .2 + l * .5, base - h * .74), (x - w * .2, base - 3)], ramp(col)[5])
    if rx: c.fill(smooth([(cx - rx, base + 3), (cx - rx * .6, base - 4), (cx, base - 2), (cx + rx * .6, base - 5), (cx + rx, base + 3), (cx, base + 6)]), rock, depth=4)
def puff(c, *P): [c.fill(ell(x, y, r, r * .85), '#d8dce8', depth=r, line=False) for x, y, r in P]
def drop(c, *P): [c.fill(smooth([(x, y - 3.4), (x + 2.2, y + 1), (x, y + 3), (x - 2.2, y + 1)]), '#7ad0ff', depth=2) for x, y in P]
def ring(c, cx, cy, rx, ry, w, col, **k): q = c.mask(ell(cx, cy, rx, ry)) & ~c.mask(ell(cx, cy, rx - w, ry - w * ry / rx)); c.fill(q, col, depth=3, **k)

@O('airdrop', 104, 80)
def _(c): c.fill(smooth([(3, 32), (8, 10), (34, 2), (60, 12), (66, 30), (50, 40), (24, 44)]), '#f4ead8', depth=14); [c.fill(p, '#e8703a', depth=8, clip=smooth([(3, 32), (8, 10), (34, 2), (60, 12), (66, 30), (50, 40), (24, 44)])) for p in ([(16, 0), (28, 0), (28, 50), (10, 50)], [(44, 0), (56, 0), (62, 50), (42, 50)])]; [c.path([(a, 38), (72, 34)], '#e8dcc0') for a in (20, 40, 58)]; box(c, 50, 30, 94, 70, '#7f8ba6', 4, 7); box(c, 48, 27, 96, 38, '#aab6cc', 3, 4); [box(c, x, 28, x + 5, 70, '#5c667e', 1, 2) for x in (58, 81)]; box(c, 66, 44, 78, 56, '#ffc83a', 1, 2); c.text(72, 50, '補', 11, '#7a3a1c'); mound(c, 66, 72, 36, 6)
def antenna(on):
    def f(c):
        [c.fill([limb([(46, 58), (x, 104)], 4)], DS, depth=2) for x in (28, 46, 64)]; c.seg(35, 86, 57, 86, '#8f9ab4'); box(c, 22, 100, 70, 106, DS, 2, 3)
        q = [(10, 14), (24, 8), (62, 48), (54, 62), (30, 58), (12, 38)]; q = q if not on else mirror(q, 46)
        c.fill(smooth(q), '#c8d2e4', depth=9); a = (36, 34) if not on else (56, 34); b = (66, 14) if not on else (28, 12); c.fill([limb([a, b], 2.6)], '#8f9ab4', depth=1); c.fill(ell(*b, 4), '#ff6a4a' if not on else '#6aff8a', depth=4)
        if on: [c.path([(b[0] - r * math.cos(t), b[1] - r * math.sin(t)) for t in (0, .3, .6, .9, 1.2, 1.5)], '#6aff8a') for r in (8, 9, 14, 15)]
    return f
OBJ['antenna_off'] = (antenna(0), 92, 108, {}); OBJ['antenna_on'] = (antenna(1), 92, 108, {})
@O('bed', 54, 84)
def _(c): box(c, 2, 2, 52, 82, WOOD, 4, 5); box(c, 6, 6, 48, 78, '#f4f0ea', 3, 5); box(c, 10, 9, 44, 24, '#ffffff', 6, 6); box(c, 5, 30, 49, 79, '#e0702c', 4, 6); box(c, 5, 30, 49, 38, '#ffc86a', 2, 3); [c.fill(star(x, y, 4, 1.8), '#ffd890', depth=1, line=False) for x, y in ((16, 50), (36, 58), (20, 68))]
@O('bench', 96, 42)
def _(c): legs(c, (10, 78), 22, 40, 8, DS); [box(c, 2, y, 94, y + 8, WOOD, 2, 3) for y in (4, 14)]; box(c, 2, 24, 94, 31, '#c88a58', 2, 3); [c.dot(x, y, '#5a3420') for x in (14, 82) for y in (8, 18, 27)]
@O('big_screen', 144, 78)
def _(c): box(c, 1, 1, 143, 77, BL, 5, 5); box(c, 7, 7, 137, 71, '#10242c', 2, 3); c.fill(ell(42, 39, 21), '#d8703c', depth=20); [c.fill(ell(x, y, r, r * .7), '#a84a30', depth=2, line=False) for x, y, r in ((34, 32, 5), (50, 44, 6), (40, 52, 4))]; ring(c, 42, 39, 28, 28, 1.6, '#ffb04a', line=False); [c.fill(rrect(80, y, 80 + w, y + 3), '#6af0a0', shade='flat', line=False) for y, w in ((18, 46), (28, 30), (38, 50), (48, 36), (58, 44))]; c.dot(130, 64, '#ff5a4a')
@O('bins', 75, 52)
def _(c): [(box(c, x, 14, x + 34, 50, k, 4, 7), box(c, x - 1, 6, x + 35, 16, k, 4, 5, bias=.6), c.fill([(x + 17, 24), (x + 24, 37), (x + 10, 37)], '#f0f4f8', depth=1.5), c.fill([(x + 17, 29), (x + 20.6, 35), (x + 13.4, 35)], k, shade='flat', line=False)) for x, k in ((2, '#4a86a8'), (39, '#6a8a54'))]
@O('book_table', 76, 56)
def _(c): table(c, 76, 26, 56); c.fill([(12, 26), (14, 12), (37, 14), (37, 28)], '#fff4dc', depth=3); c.fill([(38, 28), (38, 14), (62, 12), (64, 26)], '#fff4dc', depth=3); [c.seg(x, y, x + 14, y, '#b89a7a') for x in (18, 43) for y in (17, 20, 23)]; c.fill([limb([(60, 26), (70, 14)], 2.4)], '#ffb03a', depth=1)
@O('boulder', 70, 53)
def _(c): c.fill(smooth([(2, 46), (6, 26), (18, 8), (38, 2), (54, 12), (66, 32), (67, 48), (34, 52)]), '#a85238', depth=17); [c.fill(smooth(p), '#bd6446', depth=4, line=True) for p in ([(16, 14), (30, 6), (38, 12), (28, 20)], [(44, 20), (56, 22), (60, 32), (46, 32)], [(10, 34), (22, 28), (28, 38), (14, 42)])]; c.path([(38, 26), (34, 34), (38, 44)], '#5a241c')
@O('bush', 54, 39)
def _(c): c.fill([ell(14, 25, 12, 11), ell(40, 25, 12, 11), ell(27, 17, 15, 14), ell(27, 29, 20, 8)], '#4a9440', depth=9); [c.fill(ell(x, y, 5, 2.6, r), '#6ab854', depth=2) for x, y, r in ((12, 20, -20), (24, 10, 0), (38, 18, 20), (30, 24, 10), (16, 30, 0), (42, 28, 0))]
def cabbox(cut):
    def f(c):
        legs(c, (9, 32), 48, 62, 7, DS); box(c, 3, 12, 45, 51, ST, 3, 6); box(c, 9, 17, 39, 45, '#1c2438', 2, 3)
        for i, k in enumerate(('#ffc83a', '#ff6a4a', '#5ab0ff')):
            y = 22 + i * 7
            if cut and i != 1: c.path([(11, y), (18, y + 1), (20, y - 2)], k); c.path([(28, y + 3), (30, y), (37, y)], k)
            else: c.path(smooth([(11, y), (20, y + 3), (28, y - 2), (37, y)], False, 4), k)
        if cut: box(c, 21, 1, 27, 13, '#e0483c', 2, 3); F.glint(c, (24, 25), (25, 38))
        else: c.fill([(27, 0), (18, 9), (24, 9), (20, 16), (31, 7), (25, 7)], '#ffe04a', depth=2)
    return f
OBJ['cable_box'] = (cabbox(0), 48, 64, {}); OBJ['cut_box'] = (cabbox(1), 48, 64, {})
@O('capsule', 44, 67)
def _(c): box(c, 6, 14, 38, 54, '#3ac8d0', 4, 12); [c.seg(12, y, 32, y, '#c8fff8') for y in (24, 30, 36, 42)]; c.seg(11, 20, 11, 48, '#e8ffff'); c.fill(smooth([(3, 18), (6, 5), (22, 1), (38, 5), (41, 18), (22, 21)]), '#c8d2e4', depth=8); c.fill(smooth([(2, 52), (22, 48), (42, 52), (40, 63), (22, 66), (4, 63)]), '#c8d2e4', depth=6); box(c, 17, 7, 27, 12, DS, 2, 2); box(c, 16, 55, 28, 60, '#ffb03a', 1, 2)
@O('chair', 30, 36)
def _(c): box(c, 5, 2, 25, 18, WOOD, 2, 4); c.fill(rrect(9, 6, 21, 10, 1), DW, depth=1); legs(c, (5, 21), 22, 35, 4, DW); box(c, 3, 17, 27, 25, '#c88a58', 2, 4)
@O('chest', 54, 42)
def _(c): box(c, 2, 14, 52, 40, WOOD, 3, 6); c.fill(smooth([(2, 18), (4, 5), (27, 1), (50, 5), (52, 18)], False) , '#c08050', depth=8); [box(c, x, 3, x + 5, 40, '#e8b04a', 1, 2) for x in (9, 40)]; box(c, 2, 16, 52, 20, '#e8b04a', 1, 2); box(c, 22, 14, 32, 27, '#ffd86a', 2, 3); c.dot(27, 20, '#5a3010'); c.dot(27, 21, '#5a3010'); c.dot(27, 22, '#5a3010')
@O('cliff_crack', 152, 108)
def _(c):
    c.fill(smooth([(2, 106), (8, 60), (30, 22), (62, 3), (92, 5), (124, 28), (146, 66), (150, 106)]), '#96492f', depth=30); [c.fill(smooth(p), '#aa5a3c', depth=5) for p in ([(18, 58), (34, 34), (50, 40), (44, 64), (26, 72)], [(94, 18), (112, 28), (116, 46), (98, 44)], [(108, 62), (132, 58), (138, 84), (114, 88)], [(22, 84), (48, 80), (52, 98), (26, 100)], [(52, 14), (68, 10), (70, 28), (56, 32)])]
    c.fill([(76, 22), (84, 34), (80, 46), (90, 60), (82, 74), (92, 90), (88, 107), (68, 107), (72, 90), (64, 76), (72, 60), (66, 46), (74, 36)], '#160c12', depth=3); [c.path(p, '#5a241c') for p in ([(66, 46), (54, 50)], [(90, 60), (102, 56)], [(64, 76), (50, 80)], [(92, 90), (106, 96)])]
@O('clue_0', 48, 32)
def _(c): c.fill(smooth([(3, 22), (10, 8), (26, 3), (42, 9), (45, 22), (24, 30)]), '#d0703f', depth=9); [c.fill(ell(x, y, 3.4, 2.6), '#7a3420', depth=2) for x, y in ((14, 12), (30, 9), (38, 18), (22, 20), (11, 22))]
@O('clue_1', 48, 44)
def _(c): box(c, 3, 10, 45, 42, '#b88a5a', 2, 5); box(c, 3, 4, 45, 14, '#c89a68', 2, 3); box(c, 19, 4, 29, 42, '#f0e8d4', 0, 2); c.path(smooth([(18, 13), (24, 17), (30, 12)], False), '#4a3020')
@O('clue_2', 56, 48)
def _(c): box(c, 3, 3, 53, 40, '#8f9ab4', 3, 5); legs(c, (8, 43), 40, 46, 5, DS); [(c.fill(ell(x, 13, 5), '#e4eaf4', depth=3), box(c, x - 2, 13, x + 2, 32, '#e4eaf4', 1, 2)) for x in (15, 41)]; [c.dot(x, y, '#c8a070') for x, y in ((26, 12), (30, 17), (25, 22), (31, 27), (27, 32))]
@O('clue_3', 48, 36)
def _(c): c.fill([(2, 8), (22, 5), (24, 32), (5, 33)], '#fff4dc', depth=3); c.fill([(46, 8), (26, 5), (24, 32), (43, 33)], '#fff4dc', depth=3); [c.seg(x, y, x + 12, y, '#8a7a6a') for x in (8, 28) for y in (12, 16, 20)]; c.seg(28, 26, 38, 26, '#e0483c')
@O('clue_4', 36, 28)
def _(c): c.fill([limb([(10, 20), (22, 10)], 13)], '#e4eaf4', depth=6); c.fill([limb([(24, 8), (30, 3)], 5)], '#8f9ab4', depth=2); c.path(smooth([(8, 25), (16, 27), (30, 24), (34, 18)], False), '#5c667e'); c.fill(ell(14, 17, 2), '#5ab0f0', depth=1)
@O('console', 96, 54)
def _(c): box(c, 2, 12, 94, 53, BL, 4, 6); c.fill([(4, 14), (12, 3), (84, 3), (92, 14)], '#5c667e', depth=4); [box(c, x, 5, x + 10, 11, k, 2, 3) for x, k in ((16, '#6af08a'), (32, '#ff6a5a'), (48, '#5ac8f0'), (64, '#ffc83a'))]; screen(c, 12, 20, 84, 42); [c.dot(x, 47, '#ffc83a') for x in range(16, 82, 6)]
@O('crate', 48, 48)
def _(c): box(c, 1, 1, 47, 47, WOOD, 1, 4); box(c, 6, 13, 42, 42, '#96603a', 0, 2); [c.fill([limb([(a, 15), (b, 40)], 4, 4, False)], '#c08450', depth=2) for a, b in ((8, 40), (40, 8))]; box(c, 1, 1, 47, 12, '#c89058', 1, 3); [c.dot(x, y, '#5a3420') for x in (4, 43) for y in (6, 44)]
def bigcrate(k):
    def f(c, w):
        box(c, 1, 78, w - 1, 88, WOOD, 1, 3); [box(c, x, 74, x + 10, 88, DW, 1, 2) for x in (4, w / 2 - 5, w - 14)]; box(c, 3, 26, w - 3, 76, k, 4, 8); box(c, 1, 14, w - 1, 34, k, 6, 7, bias=.5); [box(c, x, 14, x + 8, 76, DS, 1, 3) for x in (14, w - 22)]
        c.fill([(w / 2, 18), (w / 2 + 12, 40), (w / 2 - 12, 40)], '#ffc83a', depth=3); box(c, w / 2 - 1.4, 25, w / 2 + 1.4, 33, '#2a2030', 0, 1, line=False); c.dot(w / 2 - .5, 36, '#2a2030'); c.dot(w / 2 + .5, 36, '#2a2030'); box(c, w / 2 - 12, 54, w / 2 + 12, 64, '#e8d8a8', 1, 2); c.fill([(w * .3, 0), (w * .66, 0), (w * .7, 15), (w * .27, 15)], '#f0ece0', depth=4)
    return f
OBJ['crate_a'] = (lambda c: bigcrate('#6a7a72')(c, 93), 93, 90, {}); OBJ['crate_b'] = (lambda c: bigcrate('#6a7288')(c, 96), 96, 90, {})
@O('crystal_pot', 40, 56)
def _(c): crystals(c, 38, ((11, 5, 22, -3), (29, 5, 24, 3), (20, 6, 35, 0)), '#b07af0'); c.fill([(8, 36), (32, 36), (29, 54), (11, 54)], '#c8683c', depth=6); box(c, 6, 34, 34, 40, '#d87a48', 1, 3)
@O('diag_box', 56, 72)
def _(c): legs(c, (10, 38), 62, 71, 6, DS); box(c, 4, 8, 48, 65, '#7f8ba6', 4, 8); c.seg(27, 0, 27, 8, '#ff5a4a'); screen(c, 13, 14, 39, 32); [box(c, x, y, x + 6, y + 6, k, 1, 2) for x, y, k in ((23, 37, '#ff6a5a'), (14, 44, '#5ab0ff'), (32, 44, '#ffc83a'), (23, 51, '#6af08a'))]; c.path(smooth([(48, 50), (54, 54), (50, 60), (55, 66)], False), '#2a2c3a')
@O('diner_table', 60, 54)
def _(c): box(c, 26, 26, 34, 48, '#8f9ab4', 1, 3); c.fill(ell(30, 48, 13, 5), DS, depth=3); c.fill(ell(30, 17, 28, 15), '#f4f4fa', depth=5); c.fill(ell(30, 16, 23, 11), '#f06a8a', depth=3); c.fill(ell(30, 16, 15, 7), '#f4f4fa', depth=2); box(c, 27, 9, 33, 17, '#ffc83a', 1, 2)
@O('dish', 50, 69)
def _(c): c.fill([limb([(30, 44), (32, 60)], 6)], DS, depth=3); box(c, 18, 58, 48, 67, '#8f9ab4', 3, 4); c.fill(smooth([(3, 12), (14, 2), (34, 14), (46, 38), (36, 46), (14, 36)]), '#d4dceb', depth=9); c.fill(smooth([(10, 14), (18, 10), (32, 20), (38, 36), (28, 36), (14, 26)]), '#aab6cc', depth=4, line=False); c.fill([limb([(24, 24), (8, 8)], 2)], DS, depth=1); c.fill(ell(7, 7, 3.4), '#ff8a4a', depth=3)
@O('door_mat', 48, 24)
def _(c): box(c, 1, 2, 47, 22, '#a03c34', 2, 4); box(c, 5, 6, 43, 18, '#c0503f', 1, 2); [c.fill(rrect(12, y, 36, y + 2), '#ffc86a', shade='flat', line=False) for y in (9, 13)]
def quad(c, x, y, k=1., st=0, col='#dfe6f2', eye='#4ae0f8', w=16):
    for sx in (-1, 1): c.fill([limb([(x + sx * 8, y), (x + sx * w, y - 7)], 3)], '#8f9ab4', depth=2); box(c, x + sx * w - 2, y - 11, x + sx * w + 2, y - 5, DS, 1, 2); r = 10 if st == 0 else 5; c.fill(ell(x + sx * w, y - 12, r, 1.8), '#8f9ab4', depth=1)
    c.fill(rrect(x - 13, y - 8, x + 13, y + 8, 6), col, depth=7); c.fill(ell(x, y + 3, 5.4), '#1c2438', depth=2); c.fill(ell(x, y + 3, 3.4), eye, depth=3, span=1.2)
@O('drone', 83, 48)
def _(c):
    for sx in (-1, 1):
        for y, w in ((8, 32), (26, 27)): c.fill([limb([(41 + sx * 12, 18), (41 + sx * w, y + 2)], 3.4)], '#8f9ab4', depth=2); box(c, 41 + sx * w - 2, y - 2, 41 + sx * w + 2, y + 5, DS, 1, 2); c.fill(ell(41 + sx * w, y - 2, 10, 2), '#aab6cc', depth=1)
        c.fill([limb([(41 + sx * 9, 26), (41 + sx * 13, 42)], 2.4)], DS, depth=1)
    c.fill(rrect(26, 8, 56, 32, 10), '#eef2f8', depth=10); box(c, 34, 24, 48, 38, '#ffb03a', 2, 4); c.fill(ell(41, 17, 6.4), '#1c2438', depth=2); c.fill(ell(41, 17, 4.2), '#4ae0f8', depth=3)
@O('envelope', 30, 22)
def _(c): box(c, 1, 1, 29, 21, '#fff0d8', 1, 3); c.path([(2, 2), (15, 13), (28, 2)], '#b89878'); c.fill(ell(15, 13, 4), '#d83c38', depth=3)
@O('fence_h', 48, 48)
def _(c): [box(c, 0, y, 48, y + 7, '#a06a40', 1, 3) for y in (18, 32)]; box(c, 20, 10, 28, 47, '#b87c4c', 2, 3)
@O('fence_v', 48, 48)
def _(c): box(c, 19, 0, 29, 48, '#b07446', 1, 4); [c.dot(24, y, '#5a3420') for y in (8, 24, 40)]
def flagpole(c, x, col): box(c, x - 2.4, 4, x + 2.4, 92, '#c8d2e4', 1, 3); box(c, x - 8, 88, x + 8, 95, DS, 2, 3); c.fill(ell(x, 4, 3.4), '#ffc83a', depth=3)
@O('flag', 48, 96)
def _(c): c.fill(smooth([(12, 12), (24, 10), (36, 14), (46, 11), (46, 33), (36, 36), (24, 32), (12, 35)]), '#e0583c', depth=5); c.fill(rrect(12, 20, 46, 25), '#fff4e4', shade='flat', line=False, ao=False, clip=smooth([(12, 12), (24, 10), (36, 14), (46, 11), (46, 33), (36, 36), (24, 32), (12, 35)])); box(c, 28, 16, 38, 29, '#ffc83a', 2, 3); flagpole(c, 11, 0)
@O('mars_flag', 52, 96)
def _(c): c.fill(smooth([(9, 9), (22, 7), (38, 11), (51, 8), (51, 37), (38, 40), (22, 36), (9, 39)]), '#2f4a8a', depth=5); c.fill(ell(30, 24, 11), '#e8703c', depth=9); c.fill([limb([(30, 16), (30, 32)], 2.6)], '#ffe8c8', depth=1, line=False); c.fill(ell(30, 17, 3.4, 2.6), '#ffe8c8', depth=1, line=False); flagpole(c, 8, 0)
@O('flower_mark', 52, 44)
def _(c): mound(c, 26, 33, 22, 8, '#8a4a30'); c.fill(ell(26, 31, 8, 4), '#3a1c16', depth=2); c.fill([(23, 2), (29, 2), (29, 12), (35, 12), (26, 21), (17, 12), (23, 12)], '#ffd24a', depth=3)
@O('forage_empty', 30, 18)
def _(c): mound(c, 15, 11, 13, 6, '#8a4430')
@O('forage_fungus', 48, 45)
def _(c):
    for x, y, r, h in ((12, 18, 11, 20), (37, 21, 10, 18), (25, 11, 14, 28)): c.fill([(x - r * .3, y), (x + r * .3, y), (x + r * .36, y + h), (x - r * .36, y + h)], '#f4e8dc', depth=4); c.fill(smooth([(x - r, y + 3), (x - r * .6, y - r * .6), (x, y - r * .8), (x + r * .6, y - r * .6), (x + r, y + 3), (x, y + 6)]), '#9a4ae0', depth=8); [c.fill(ell(x + a * r, y - b * r, 1.6), '#f0c8ff', depth=1) for a, b in ((-.4, .2), (.3, .35))]
@O('forage_ice', 44, 50)
def _(c): crystals(c, 46, ((9, 6, 26, -2), (35, 6, 24, 3), (28, 6, 34, 1), (18, 7, 43, -1)), '#6ad8f4')
@O('forage_microbe', 30, 29)
def _(c): c.fill(ell(15, 15, 13), '#5a4a44', depth=11); [c.fill(ell(x, y, r), k, depth=2) for x, y, r, k in ((9, 11, 3, '#7affb0'), (18, 9, 2.4, '#b8ffd8'), (20, 17, 3.4, '#7affb0'), (11, 20, 2.4, '#b8ffd8'))]
@O('forage_scrap', 38, 25)
def _(c): c.fill(smooth([(2, 21), (8, 10), (20, 5), (32, 11), (36, 22), (18, 24)]), '#7f8ba6', depth=6); c.fill(star(18, 13, 7, 4.6, 8), '#e8883c', depth=3); c.fill(ell(18, 13, 2.4), '#5a2c1c', depth=1); c.fill([limb([(27, 8), (35, 2)], 3.4)], ST, depth=1)
@O('fountain', 144, 96)
def _(c): box(c, 2, 58, 142, 94, '#aab6cc', 8, 7); c.fill(ell(72, 62, 66, 13), '#c8d2e4', depth=5); c.fill(ell(72, 62, 58, 9.6), '#3f94e0', depth=4); [c.seg(x, y, x + 9, y, '#c8f0ff') for x, y in ((24, 61), (48, 66), (88, 58), (106, 64))]; box(c, 63, 30, 81, 62, '#c8d2e4', 4, 6); c.fill(ell(72, 30, 20, 6), '#aab6cc', depth=4); c.fill(ell(72, 29, 15, 3.6), '#5ab8f0', depth=2); c.fill([limb(smooth([(72, 28), (71, 14), (73, 4)], False), 5, 3, False)], '#8ad8ff', depth=2); [c.fill([limb(smooth([(72, 6), (72 + sx * 14, 8), (72 + sx * 22, 24), (72 + sx * 26, 54)], False), 2.4, 3, False)], '#8ad8ff', depth=1.5) for sx in (-1, 1)]; [c.fill(rrect(x, 76, x + 10, 84, 2), '#8f9ab4', depth=2) for x in range(16, 124, 18)]
@O('frost_sprout', 60, 40)
def _(c): mound(c, 30, 30, 27, 8, '#5a3c30'); [(c.fill([limb(smooth([(x, 28), (x, 16), (x + 7, 12), (x + 10, 17)], False), 2.6, 1.8, False)], '#5a9a5a', depth=1), c.fill(ell(x + 10, 18, 3), '#a8e0c8', depth=2)) for x in (12, 30)]; [c.dot(x, y, '#ffffff') for x, y in ((10, 28), (20, 32), (28, 26), (38, 33), (48, 29), (44, 25), (16, 34), (33, 36))]
@O('gear_part', 40, 40)
def _(c): gear2(c)
def gear2(c, x=20, y=20, R=18, r=12, h=5, col='#ffc83a', n=8):
    q = c.mask(ell(x, y, r)) | np.logical_or.reduce([c.mask([(x + R * math.cos(a - .2), y + R * math.sin(a - .2)), (x + R * math.cos(a + .2), y + R * math.sin(a + .2)), (x + (r - 2) * math.cos(a + .38), y + (r - 2) * math.sin(a + .38)), (x + (r - 2) * math.cos(a - .38), y + (r - 2) * math.sin(a - .38))]) for a in [2 * math.pi * i / n for i in range(n)]]); c.fill(q & ~c.mask(ell(x, y, h)), col, depth=4)
@O('generator', 57, 49)
def _(c): box(c, 2, 4, 55, 47, '#9aa6c0', 4, 7); [box(c, x, 1, x + 8, 48, DS, 2, 3) for x in (6, 43)]; [(box(c, 18, y, 39, y + 13, BL, 3, 3), c.fill(rrect(21, y + 3, 36, y + 10, 2), '#4af0b0', depth=4)) for y in (8, 28)]; [c.seg(2, 24, 55, 24, '#4a5268')]
def heater(on):
    def f(c):
        box(c, 20, 0, 32, 20, DS, 1, 5); legs(c, (8, 38), 62, 71, 6, BL); box(c, 4, 20, 48, 66, '#7a5a58' if on else '#6a6472', 4, 8); box(c, 2, 16, 50, 24, '#96706a' if on else '#8a8494', 3, 4); box(c, 11, 29, 41, 52, '#241420', 2, 3)
        if on: [c.fill(smooth([(x - 4, 51), (x - 3, 41), (x, 33 + d), (x + 3, 41), (x + 4, 51)]), k, depth=3, span=1.2) for x, d, k in ((17, 4, '#ff8a2c'), (26, 0, '#ffb03a'), (35, 3, '#ff8a2c'))]; [c.fill(smooth([(x - 2, 51), (x, 43), (x + 2, 51)]), '#fff2a0', shade='flat', line=False) for x in (18, 26, 34)]
        else: [c.fill([(x, 22), (x + 4, 22), (x + 2, 28 + (x % 3) * 3)], '#c8f0ff', depth=1.5) for x in range(5, 46, 7)]
        [c.seg(x, 29, x, 51, '#4a4454') for x in (18, 26, 34)]; [c.seg(11, y, 40, y, '#4a4454') for y in (36, 44)]; box(c, 17, 56, 35, 60, '#ffb03a' if on else '#4a5268', 1, 2)
    return f
OBJ['heater_on'] = (heater(1), 52, 72, {}); OBJ['heater_off'] = (heater(0), 52, 72, {})
@O('jukebox', 42, 66)
def _(c): c.fill(smooth([(2, 64), (2, 22), (8, 6), (21, 1), (34, 6), (40, 22), (40, 64)]), '#d03a3c', depth=9); c.fill(smooth([(7, 34), (7, 20), (12, 10), (21, 6), (30, 10), (35, 20), (35, 34)]), '#ffd24a', depth=4, span=1.2); box(c, 12, 16, 30, 32, '#2c1c30', 3, 3); c.fill(ell(21, 24, 6), '#e86a8a', depth=2); c.dot(21, 24, '#ffffff'); [box(c, 8, y, 34, y + 3, '#ff9ab0', 1, 2) for y in (41, 47, 53)]; [box(c, x, 36, x + 3, 62, '#7af0ff', 1, 2) for x in (4, 35)]
@O('kitchen_counter', 144, 66)
def _(c):
    box(c, 1, 14, 143, 65, '#c0c8d8', 3, 6); box(c, 1, 2, 143, 24, '#eef2f8', 3, 5); [(c.fill(ell(x, 12, 9, 6.4), BL, depth=3), c.fill(ell(x, 12, 5.4, 3.6), k, depth=2)) for x, k in ((20, '#5c667e'), (46, '#ff8a3a'), (72, '#5c667e'))]; c.fill(rrect(34, 3, 58, 12, 3), '#8f9ab4', depth=4); c.fill(ell(46, 4, 11, 3), '#ffc86a', depth=2); box(c, 96, 6, 134, 19, '#7f8ba6', 3, 3); c.fill(rrect(99, 8, 131, 17, 2), '#6ac8f0', depth=2)
    [(box(c, x, 30, x + 22, 58, '#aab2c4', 2, 3), box(c, x + 5, 34, x + 17, 37, DS, 1, 1)) for x in (7, 34, 61, 88, 115)]
@O('lab_bench', 96, 54)
def _(c): box(c, 1, 14, 95, 53, '#f0f4f8', 3, 5); box(c, 1, 9, 95, 18, '#c8d2e0', 2, 4); [(c.fill([(x - 2, 1), (x + 2, 1), (x + 5, 11), (x - 5, 11)], k, depth=3), c.seg(x - 2, 1, x + 2, 1, '#ffffff')) for x, k in ((18, '#7af08a'), (36, '#5ad8f0'), (54, '#c88af0'))]; screen(c, 66, 22, 88, 40); [box(c, 6 + i * 20, 24, 22 + i * 20, 48, '#e0e8f0', 1, 3) for i in range(3)]; [c.seg(12 + i * 20, 30, 16 + i * 20, 30, '#7a8aa0') for i in range(3)]
@O('lab_device', 52, 74)
def _(c): box(c, 3, 52, 49, 73, '#aab6cc', 4, 6); [c.seg(8, y, 26, y, DS) for y in (58, 62, 66)]; screen(c, 31, 56, 45, 67); c.fill(ell(23, 36, 15, 17), '#c8f0f8', depth=12); c.fill(smooth([(10, 40), (23, 36), (36, 40), (31, 50), (15, 50)]), '#3ad0c0', depth=6, line=False); [c.fill(ell(x, y, 1.6), '#d8fff8', depth=1, line=False) for x, y in ((18, 44), (26, 42), (29, 46))]; box(c, 14, 12, 32, 21, '#8f9ab4', 3, 4); c.path(smooth([(26, 12), (28, 2), (42, 2), (45, 12), (44, 52)], False), '#3ad0c0'); c.path(smooth([(27, 12), (29, 3), (41, 3), (44, 12), (43, 52)], False), '#8af4e4')
@O('lamp', 27, 119)
def _(c): box(c, 6, 108, 21, 118, DS, 3, 4); box(c, 11, 30, 16, 110, '#8f9ab4', 1, 3); [box(c, 9, y, 18, y + 5, DS, 1, 2) for y in (44, 76)]; box(c, 5, 24, 22, 31, DS, 2, 3); c.fill(rrect(6, 6, 21, 26, 6), '#8af4ff', depth=8, span=1.3); c.seg(10, 10, 10, 21, '#ffffff'); c.seg(11, 9, 11, 21, '#ffffff'); c.fill(smooth([(3, 8), (13.5, 1), (24, 8), (22, 10), (5, 10)]), DS, depth=3)
@O('lantern', 21, 39)
def _(c): c.path(smooth([(6, 9), (7, 2), (14, 2), (15, 9)], False), '#8f7a5a'); c.fill([(4, 13), (10.5, 7), (17, 13)], '#7a5a3a', depth=3); box(c, 4, 13, 17, 33, '#ffd86a', 2, 7, span=1.3); [c.seg(x, 13, x, 32, '#7a5a3a') for x in (4, 16)]; box(c, 3, 32, 18, 37, '#7a5a3a', 1, 3)
def luggage(k, e):
    def f(c): box(c, 20, 1, 40, 12, DW, 3, 3); box(c, 25, 5, 35, 12, k, 1, 1); box(c, 2, 8, 58, 46, k, 5, 7); [box(c, x, 8, x + 6, 46, mix(k, INK, .3), 1, 2) for x in (9, 45)]; box(c, 2, 24, 58, 28, mix(k, INK, .3), 0, 2, line=False); [box(c, x, 22, x + 7, 31, '#ffd86a', 1, 2) for x in (17, 36)]; box(c, 22, 12, 38, 20, '#fff4dc', 1, 2); c.fill(e, '#7ae8ff' if k[1] != '3' else '#ff8a6a', depth=2)
    return f
OBJ['luggage_0'] = (luggage('#e0803c', ell(30, 38, 5)), 60, 48, {}); OBJ['luggage_1'] = (luggage('#3a9a9a', [(24, 34), (36, 34), (30, 43)]), 60, 48, {})
@O('map_table', 76, 56)
def _(c): table(c, 76, 27, 56, '#9a7448'); [c.fill(p, k, depth=3) for p, k in (([(10, 13), (30, 12), (32, 30), (12, 31)], '#a8d8ec'), ([(28, 8), (48, 9), (48, 27), (28, 26)], '#f0a878'), ([(46, 15), (66, 16), (68, 32), (48, 31)], '#c8a8ec'))]; [c.path(p, '#6a4a5a') for p in ([(14, 22), (20, 20), (26, 25)], [(33, 14), (38, 18), (44, 15)], [(51, 24), (57, 21), (63, 26)])]
def machine(col, icon, top):
    def f(c): top(c); box(c, 3, 16, 51, 58, col, 4, 7); box(c, 10, 22, 44, 43, '#2c2436', 3, 3); icon(c); box(c, 3, 50, 51, 58, mix(col, INK, .25), 3, 3); c.fill(ell(45, 47, 1.8), '#6af08a', depth=1); c.fill(ell(39, 47, 1.8), '#ffc83a', depth=1)
    return f
OBJ['mc_dryer'] = (machine('#e4e8f2', lambda c: (c.fill(rrect(13, 25, 41, 40, 2), '#ff9a3c', depth=4), F.tomato(c, 21, 33, 5), F.tomato(c, 33, 33, 5)), lambda c: [box(c, x, 4, x + 9, 18, BL, 2, 4) for x in (11, 34)]), 54, 60, {})
OBJ['mc_jampot'] = (machine('#f0c4cc', lambda c: (c.fill(rrect(13, 25, 41, 40, 2), '#e8305a', depth=4), F.berry(c, 27, 32, 5)), lambda c: (box(c, 19, 1, 35, 12, '#f4f4fa', 3, 4), box(c, 11, 9, 43, 18, '#8f9ab4', 2, 4))), 54, 60, {})
@O('mc_pickler', 54, 60)
def _(c): box(c, 23, 2, 31, 14, '#c89a4a', 2, 3); c.fill(smooth([(6, 14), (3, 36), (7, 58), (47, 58), (51, 36), (48, 14)]), '#96683c', depth=12); [c.seg(x, 16, x, 57, '#6a4426') for x in (14, 23, 32, 41)]; [box(c, 3, y, 51, y + 5, '#9aa6c0', 1, 3) for y in (20, 46)]; c.fill(ell(27, 14, 21, 5), '#b8844c', depth=3); c.fill(rrect(17, 28, 37, 42, 2), '#fff4dc', depth=2); F.shroom(c, 27, 34, 5, '#d86a3c')
@O('monument', 96, 144)
def _(c): box(c, 14, 116, 82, 142, '#aab6cc', 3, 6); box(c, 26, 124, 70, 134, '#ffc83a', 1, 3); c.fill([(48, 2), (57, 22), (60, 60), (60, 112), (36, 112), (36, 60), (39, 22)], '#f4f4fa', depth=12); c.fill([(48, 2), (54, 14), (56, 22), (40, 22), (42, 14)], '#e0583c', depth=6); [c.fill([(48 + sx * 12, 78), (48 + sx * 24, 100), (48 + sx * 24, 116), (48 + sx * 12, 112)], '#e0583c', depth=5) for sx in (-1, 1)]; c.fill(ell(48, 46, 6), '#7f8ba6', depth=2); c.fill(ell(48, 46, 4), '#5ad0f0', depth=3); c.fill(rrect(36, 68, 60, 73), '#e0583c', shade='cyl', line=False)
@O('neon_sign', 120, 42)
def _(c): box(c, 1, 1, 119, 41, '#2a1830', 8, 4); [c.fill(c.mask(rrect(4, 4, 116, 38, 6)) & ~c.mask(rrect(6, 6, 114, 36, 5)), '#ff6ab0', shade='flat', line=False)]; c.fill(c.mask(ell(28, 21, 11)) & ~c.mask(ell(28, 21, 9)), '#ffc83a', shade='flat', line=False); c.fill([limb([(12, 27), (28, 21), (45, 13)], 2)], '#ff8a4a', shade='flat', line=False); [c.fill(rrect(x, 10, x + 2, 32), '#6af0ff', shade='flat', line=False) for x in (55, 63)]; c.fill(rrect(53, 10, 59, 18), '#6af0ff', shade='flat', line=False); [c.fill(rrect(74, y, 74 + w, y + 2), k, shade='flat', line=False) for y, w, k in ((12, 32, '#ff6ab0'), (20, 24, '#ffc83a'), (28, 30, '#6af0ff'))]
@O('pad_done', 220, 220)
def _(c): c.fill(ell(110, 110, 104), '#5a3438', depth=5); ring(c, 110, 110, 106, 106, 6, '#f4e8d0'); ring(c, 110, 110, 94, 94, 3, '#e89a48', line=False); [c.fill(ell(110 + 86 * math.cos(a), 110 + 86 * math.sin(a), 3), '#e89a48', depth=2) for a in [i * math.pi / 8 for i in range(16)]]; c.text(110, 110, '歡迎', 66, '#fff4dc', '#2a1418', 3)
@O('pad_ring', 220, 220)
def _(c): q = c.mask(ell(110, 110, 106)) & ~c.mask(ell(110, 110, 101)); m = np.zeros_like(q); [m.__ior__(c.mask([(110, 110), (110 + 130 * math.cos(a), 110 + 130 * math.sin(a)), (110 + 130 * math.cos(a + .16), 110 + 130 * math.sin(a + .16))])) for a in [i * math.pi / 12 for i in range(24)]]; c.fill(q & m, '#f4e8d0', shade='flat', line=False)
@O('pad_rock', 56, 56)
def _(c): c.fill(smooth([(4, 32), (10, 10), (28, 3), (46, 9), (53, 28), (46, 48), (26, 53), (9, 46)]), '#c4683f', depth=20); [c.fill(ell(x, y, r, r * .85), '#8a3f28', depth=3) for x, y, r in ((37, 28, 7), (18, 20, 4), (24, 42, 4), (40, 14, 2.6))]
@O('photo_mark', 56, 48)
def _(c): [c.fill([limb([(28, 28), (x, 46)], 2.8)], '#7f8ba6', depth=1) for x in (14, 28, 42)]; box(c, 10, 7, 46, 30, '#34405c', 4, 6); box(c, 34, 1, 44, 9, '#ffc83a', 1, 3); c.fill(ell(27, 18, 9), '#8f9ab4', depth=3); c.fill(ell(27, 18, 6), '#5ac0f0', depth=4); c.dot(25, 15, '#ffffff'); c.dot(26, 15, '#ffffff')
@O('pipe_box', 56, 48)
def _(c): c.fill(ell(28, 6, 5.4), '#e0483c', depth=4); box(c, 25, 9, 31, 16, DS, 1, 2); [box(c, x, 22, x + 8, 34, '#4a7aa8', 2, 3) for x in (0, 48)]; box(c, 5, 13, 51, 46, '#8f9ab4', 3, 6); box(c, 10, 18, 46, 41, '#1c2c44', 2, 3); [c.fill([limb(p, 4, 4, False)], '#6ab8ec', depth=2) for p in ([(12, 34), (22, 34), (22, 25), (28, 25)], [(34, 20), (34, 32), (44, 32)])]
def pipes(leak):
    def f(c):
        c.fill(rrect(1, 38, 59, 56), '#8f9ab4', shade='hcyl'); [box(c, x, 35, x + 8, 59, DS, 2, 3) for x in (3, 49)]; box(c, 23, 32, 37, 62, '#6a7690', 2, 5); box(c, 27, 20, 33, 34, DS, 1, 2); ring(c, 30, 17, 11, 10, 4, '#e0483c'); c.fill(ell(30, 17, 3.4), '#e0483c', depth=2)
        if leak >= 0: puff(c, (42 + leak * 2, 28, 4), (46 - leak, 18, 6), (43 + leak * 3, 8, 7)); c.path([(40, 40), (43, 36), (45, 41)], '#1c2030')
        else: c.fill(ell(52, 28, 4), '#6af08a', depth=3)
    return f
for i in (0, 1): OBJ['pipe_leak_%d' % i] = (pipes(i), 60, 68, {})
OBJ['pipe_ok'] = (pipes(-1), 60, 68, {})
@O('plant', 36, 54)
def _(c): [c.fill(ell(x, y, 9, 4.6, r), k, depth=3) for x, y, r, k in ((8, 24, 30, '#3f8f44'), (28, 24, -30, '#3f8f44'), (9, 12, 50, '#58b050'), (27, 11, -50, '#58b050'), (18, 7, 90, '#6cc85e'), (18, 22, 90, '#4aa04a'))]; c.fill([(7, 34), (29, 34), (26, 52), (10, 52)], '#d0683c', depth=6); box(c, 5, 31, 31, 38, '#e07c4a', 1, 3)
@O('planter', 96, 54)
def _(c): [(c.fill([limb([(x, 30), (x, 14)], 2)], '#4aa04a', depth=1), c.fill(ell(x + 4, 22, 4, 2, -25), '#6cc85e', depth=1.5), [c.fill(ell(x + a * 3.4, 10 + b * 3.4, 3), k, depth=2, line=False) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))], c.fill(ell(x, 10, 2), '#ffe08a', depth=1, line=False)) for x, k in zip(range(9, 92, 13), ('#ff7ab0', '#ffc83a', '#6ac8ff', '#c08aff', '#ff9a4a', '#7af08a', '#ff7ab0'))]; box(c, 2, 28, 94, 53, '#9aa6c0', 3, 6); box(c, 4, 25, 92, 32, '#5a3428', 2, 3); [box(c, x, 38, x + 12, 46, '#7f8ba6', 2, 2) for x in (12, 42, 72)]
@O('plot_empty', 100, 99)
def _(c): box(c, 4, 44, 96, 96, WOOD, 3, 8); c.fill(smooth([(3, 48), (7, 30), (50, 23), (93, 30), (97, 48)], False), '#c08450', depth=10); [c.seg(6, y, 94, y, '#7a4a2c') for y in (60, 72, 84)]; [box(c, x, 26, x + 8, 96, '#e0a848', 1, 3) for x in (12, 80)]; box(c, 3, 45, 97, 51, '#e0a848', 1, 3); box(c, 42, 42, 58, 62, '#aab6cc', 2, 4); c.fill(ell(50, 52, 2.4), '#2a2030', depth=1); c.fill(smooth([(30, 26), (30, 8), (68, 6), (70, 24)]), '#eef2fa', depth=4); [c.path(p, '#5a8ac8') for p in ([(36, 20), (36, 12), (46, 12), (46, 20)], [(52, 20), (52, 14), (62, 11)], [(36, 16), (46, 16)])]
@O('print_end', 68, 36)
def _(c): c.fill([limb([(8, 22), (46, 22)], 15)], '#d8a058', depth=7); [c.path(smooth([(x, 15), (x + 2, 22), (x, 29)], False), '#8a5a2c') for x in (14, 24, 34)]; [c.dot(x, y, '#8a5a2c') for x, y in ((10, 20), (20, 24), (30, 19), (40, 23))]; c.fill([(48, 22), (57, 6), (66, 20), (60, 33)], '#8af8d8', depth=5, span=1.2)
@O('print_glow', 76, 64)
def _(c): [(c.fill(ell(x, y, 7, 9), '#7af4d4', depth=5, line=False), [c.fill(ell(x + a, y - 13, 1.8, 2.2), '#7af4d4', depth=1, line=False) for a in (-5, 0, 5)]) for x, y in ((25, 42), (50, 22))]
def halfburied(fn):
    def f(c): fn(c); w = c.w; mound(c, w / 2, c.h - 9, w / 2 - 3, 7)
    return f
OBJ['probe_0'] = (halfburied(lambda c: (c.fill([limb([(30, 24), (30, 42)], 5)], DS, depth=2), c.fill(smooth([(3, 12), (12, 26), (30, 32), (46, 24), (44, 14), (22, 20)]), '#c8d2e4', depth=6), c.fill([limb([(28, 20), (36, 6)], 2.4)], DS, depth=1), c.fill(ell(37, 6, 4), '#ff7a3a', depth=3))), 56, 52, {})
OBJ['probe_1'] = (halfburied(lambda c: (c.fill([(14, 4), (62, 8), (54, 36), (6, 32)], '#3a5aa0', depth=4), [c.path(p, '#8ab0ec') for p in ([(30, 5), (22, 33)], [(46, 7), (38, 35)], [(10, 18), (58, 22)])], c.path([(32, 8), (28, 16), (36, 20), (31, 30)], '#ffffff'))), 64, 48, {})
OBJ['probe_2'] = (halfburied(lambda c: gear2(c, 26, 23, 22, 17, 0, '#8f9ab4', 9) or (c.fill(ell(26, 23, 10), DS, depth=4), c.fill(ell(26, 23, 5), '#c8d2e4', depth=4))), 52, 48, {})
OBJ['probe_3'] = (halfburied(lambda c: (c.fill([limb([(38, 12), (38, 4)], 2.4)], DS, depth=1), c.fill(rrect(32, 1, 47, 7, 2), '#5ae0f8', depth=3), box(c, 8, 11, 44, 42, '#e8803c', 3, 6), box(c, 13, 18, 39, 28, '#fff0d8', 1, 2), c.seg(17, 23, 34, 23, '#7a4a30'))), 52, 48, {})
@O('quake_mark', 48, 32)
def _(c): ring(c, 24, 20, 22, 10, 2.4, '#ffc83a', line=False); ring(c, 24, 20, 13, 6, 2, '#ffe08a', line=False); c.fill([(22, 1), (26, 1), (26, 9), (30, 9), (24, 16), (18, 9), (22, 9)], '#ffd24a', depth=2)
@O('quake_on', 48, 56)
def _(c): [c.fill([limb([(24, 34), (x, 54)], 3.4)], '#7f8ba6', depth=2) for x in (6, 24, 42)]; c.seg(24, 0, 24, 6, '#ff5a4a'); c.seg(25, 0, 25, 6, '#ff5a4a'); box(c, 7, 6, 41, 36, '#e4e8f2', 3, 5); screen(c, 11, 11, 37, 28, '#6af08a'); [c.dot(x, 32, k) for x, k in ((14, '#ff6a5a'), (18, '#ffc83a'), (22, '#6af08a'))]
@O('record_wall', 66, 48)
def _(c): box(c, 1, 1, 65, 47, '#b88a54', 2, 4); box(c, 5, 5, 61, 43, '#d8b078', 1, 2); [(box(c, x, y, x + 12, y + 13, '#fff8e8', 1, 2), box(c, x + 2, y + 2, x + 10, y + 9, k, 0, 2, line=False), c.dot(x + 6, y - 1, '#e0483c')) for x, y, k in ((9, 8, '#7ac85a'), (27, 9, '#ffb03a'), (45, 7, '#6ac0f0'), (9, 27, '#ff8ab0'), (27, 26, '#c08af0'), (45, 27, '#ff9a5a'))]
@O('robot_rover', 97, 99)
def _(c):
    for x in (2, 78):
        for y in (40, 74): box(c, x, y, x + 17, y + 24, '#3a3a48', 5, 6); [c.seg(x + 2, y + 4 + i * 5, x + 14, y + 4 + i * 5, '#5c5c6e') for i in range(4)]
    [c.fill([limb([(20, y), (77, y)], 5, 5, False)], DS, depth=2) for y in (52, 84)]; c.fill([limb([(26, 44), (14, 34), (8, 22)], 5)], '#8f9ab4', depth=3); c.fill([limb([(70, 44), (86, 30), (84, 14)], 5)], '#8f9ab4', depth=3); c.fill(ell(8, 20, 7, 6), '#3f86b8', depth=4); q = c.mask(ell(86, 8, 8)) & ~c.mask([(86, 9), (96, -4), (80, -4)]); c.fill(q, '#c8d2e4', depth=3)
    box(c, 44, 20, 52, 36, DS, 1, 3); c.fill([(26, 4), (70, 4), (66, 22), (30, 22)], '#34508a', depth=3); [c.seg(x, 5, x, 20, '#8ab0ec') for x in (37, 48, 58)]; c.seg(29, 13, 67, 13, '#8ab0ec'); c.fill(rrect(20, 32, 77, 90, 16), '#eef2f8', depth=16); c.fill(rrect(26, 54, 71, 74, 9), '#1c2c44', depth=4); c.fill(rrect(29, 57, 68, 71, 7), '#4a9ac8', depth=6); c.fill([(36, 57), (44, 57), (36, 71), (31, 68)], '#c8f0ff', shade='flat', line=False, ao=False); [c.fill(ell(x, 81, 5, 4), '#c8ff9a', depth=3) for x in (32, 65)]; box(c, 38, 40, 59, 48, '#e0803c', 2, 3)
@O('rover', 94, 78)
def _(c):
    c.fill(rrect(4, 30, 88, 66, 8), '#eef2f8', depth=9); c.fill([(4, 46), (18, 26), (60, 26), (60, 46)], '#eef2f8', depth=8); g = [(10, 44), (21, 30), (40, 30), (40, 44)]; c.fill(g, '#4aa0d8', depth=4); c.fill([(20, 32), (26, 30), (18, 44), (13, 44)], '#c8f0ff', shade='flat', line=False, ao=False, clip=g); box(c, 45, 31, 57, 43, '#4aa0d8', 2, 3); c.fill([(60, 14), (92, 12), (88, 30), (62, 32)], '#34508a', depth=3); [c.path(p, '#8ab0ec') for p in ([(71, 14), (70, 31)], [(81, 13), (79, 31)], [(61, 23), (90, 21)])]
    c.fill(rrect(4, 52, 89, 57), '#e8803c', shade='hcyl', line=False); box(c, 62, 40, 84, 50, '#aab6cc', 2, 3); box(c, 88, 46, 92, 54, '#ff5a4a', 1, 2); c.fill([limb([(18, 26), (18, 10), (28, 6)], 3)], DS, depth=2); box(c, 24, 2, 36, 11, '#c8d2e4', 3, 4); c.dot(33, 6, '#4ae0f8'); [(c.fill(ell(x, 67, 10), '#2c2c3a', depth=6), c.fill(ell(x, 67, 5), '#aab6cc', depth=3)) for x in (17, 47, 77)]
@O('rug', 96, 60)
def _(c): box(c, 1, 1, 95, 59, '#3a5aa0', 5, 3); [c.fill(c.mask(rrect(6, 6, 90, 54, 4)) & ~c.mask(rrect(9, 9, 87, 51, 3)), '#ffc86a', shade='flat', line=False)]; c.fill(ell(48, 30, 17, 14), '#e0703c', depth=2); c.fill(ell(48, 30, 11, 9), '#ffc86a', depth=2, line=False); c.fill(ell(48, 30, 6, 5), '#e0703c', depth=2, line=False); [c.fill([(x, 24), (x + 5, 30), (x, 36), (x - 5, 30)], '#ff9a5a', depth=1) for x in (20, 76)]
@O('sand_pile', 80, 52)
def _(c): box(c, 26, 2, 54, 34, DS, 2, 5); box(c, 32, 9, 48, 22, '#ffe08a', 1, 3); mound(c, 40, 34, 37, 15)
@O('scaffold', 96, 78)
def _(c): [c.fill([limb([a, b], 3, 3, False)], '#8f9ab4', depth=2) for a, b in (((12, 8), (44, 34)), ((84, 8), (52, 34)))]; [box(c, x, 4, x + 6, 72, '#aab6cc', 1, 3) for x in (6, 45, 84)]; [box(c, 6, y, 90, y + 5, '#aab6cc', 1, 2) for y in (4, 34)]; box(c, 14, 46, 40, 68, WOOD, 1, 4); box(c, 54, 52, 80, 68, DS, 2, 4); c.fill(rrect(0, 66, 96, 77), '#ffc83a', depth=3); [c.fill([(x, 66), (x + 9, 66), (x + 3, 77), (x - 6, 77)], '#2a2830', shade='flat', line=False, ao=False, clip=rrect(0, 66, 96, 77)) for x in range(4, 100, 18)]
@O('scope_table', 68, 68)
def _(c): table(c, 68, 40, 68, '#b8c4d8', '#7f8ba6'); box(c, 14, 34, 40, 41, BL, 2, 3); c.fill([limb([(34, 36), (38, 22), (28, 12)], 5)], '#e4e8f2', depth=3); c.fill([limb([(16, 6), (28, 22)], 9)], BL, depth=4); box(c, 18, 28, 34, 32, '#6af08a', 1, 2); [c.fill(rrect(x, 25, x + 7, 41, 3), k, depth=3) for x, k in ((46, '#7af08a'), (56, '#6ac8ff'))]
@O('seed_stall', 115, 99)
def _(c):
    [box(c, x, 26, x + 5, 60, DS, 1, 2) for x in (4, 106)]; [c.fill([(2 + i * 14, 6), (16 + i * 14, 6), (16 + i * 14, 24), (9 + i * 14, 30), (2 + i * 14, 24)], '#e8703c' if i % 2 == 0 else '#fff4e4', shade='v') for i in range(8)]; box(c, 1, 2, 114, 9, '#a84428', 2, 3); box(c, 4, 54, 111, 97, WOOD, 3, 7); box(c, 1, 50, 114, 60, '#c89058', 2, 4)
    [(c.fill(smooth([(x, 52), (x + 2, 40), (x + 16, 40), (x + 18, 52)]), '#e8d4a8', depth=4), c.fill(ell(x + 9, 40, 7, 3.4), k, depth=3)) for x, k in ((8, '#c8904a'), (30, '#ffc83a'), (52, '#e8402c'), (74, '#f06a8a'))]; box(c, 97, 38, 108, 52, '#3f8ae0', 2, 4); [(box(c, x, 66, x + 22, 88, '#8a5c38', 1, 3), c.fill(ell(x + 11, 77, 7), '#fff4dc', depth=2)) for x in (10, 46, 82)]; F.potato(c, 21, 77, 5); F.tom(c, 57, 78, 4.6); F.berry(c, 93, 77, 4)
@O('shelf', 60, 60)
def _(c): box(c, 1, 1, 59, 59, '#8a5434', 2, 4); [(c.fill(rrect(5, y, 55, y + 15), '#3a2018', shade='flat'), [box(c, 7 + i * 9.4, y + (i * 5 % 4), 14 + i * 9.4, y + 15, k, 1, 3) for i, k in enumerate(ks)]) for y, ks in ((4, ('#e0483c', '#4a9ae0', '#ffc83a', '#6ac85a', '#b07af0')), (22, ('#6ac85a', '#ff9a4a', '#e0483c', '#b07af0', '#4a9ae0')), (40, ('#4a9ae0', '#ffc83a', '#b07af0', '#e0483c', '#6ac85a')))]
@O('sign', 36, 55)
def _(c): box(c, 15, 2, 21, 54, DW, 1, 3); c.fill(ell(18, 3, 2.6), '#e0483c', depth=2); box(c, 1, 9, 35, 32, '#d8a868', 2, 5); [c.fill(rrect(6, y, 6 + w, y + 2.4), '#8a5a34', shade='flat', line=False) for y, w in ((15, 24), (22, 16))]; [c.dot(x, y, '#6a4024') for x in (3, 32) for y in (12, 29)]
@O('sign_flag', 48, 88)
def _(c): mound(c, 24, 80, 17, 6, '#8a4430'); c.fill([(24, 10), (46, 18), (24, 27)], '#e0483c', depth=4); box(c, 21, 6, 26, 80, '#c8d2e4', 1, 3); c.fill(ell(23.5, 5, 4), '#ffc83a', depth=3); c.fill(smooth([(16, 40), (31, 38), (31, 45), (22, 46), (19, 60), (14, 58)]), '#4a8ae0', depth=3)
@O('sign_mark', 48, 88)
def _(c): mound(c, 24, 79, 17, 7, '#8a4430'); c.fill(ell(24, 77, 7, 4), '#3a1c16', depth=2); c.fill([(21, 48), (27, 48), (27, 56), (33, 56), (24, 66), (15, 56), (21, 56)], '#6ad8ff', depth=3)
def solar(d):
    def f(c):
        c.fill([limb([(45, 40), (45, 52)], 7)], DS, depth=3); box(c, 32, 50, 58, 56, '#8f9ab4', 2, 3) if not d else mound(c, 45, 51, 25, 5); p = [(16, 2), (87, 2), (74, 38), (2, 38)]; c.fill(p, '#b0b8c8' if not d else '#96786c', depth=3); q = [(18, 5), (83, 5), (72, 35), (6, 35)]; c.fill(q, '#2f56a8' if not d else '#7a5a5c', shade='v'); L = '#a8c8f4' if not d else '#b08a7c'
        [c.path([(18 + 65 * t, 5), (6 + 66 * t, 35)], L) for t in (.2, .4, .6, .8)]; [c.path([(18 - 12 * t, 5 + 30 * t), (83 - 11 * t, 5 + 30 * t)], L) for t in (.33, .66)]
        if d: [c.fill(smooth(z), '#c0683f', depth=3, clip=q, line=False) for z in ([(8, 34), (20, 20), (34, 30), (30, 38)], [(50, 6), (70, 4), (66, 16), (54, 14)], [(56, 36), (66, 24), (76, 30)])]; [c.path(z, '#ffffff') for z in ([(34, 6), (28, 15), (36, 20), (30, 31)], [(62, 10), (55, 20), (62, 27)])]
        else: c.fill([(28, 5), (38, 5), (24, 35), (15, 35)], '#8ab4f0', shade='flat', line=False, ao=False, clip=q)
    return f
OBJ['solar'] = (solar(0), 89, 58, {}); OBJ['solar_dusty'] = (solar(1), 89, 58, {})
@O('specimen_tank', 42, 78)
def _(c): box(c, 5, 10, 37, 70, '#5af08a', 5, 14, span=1.2); c.fill(smooth([(14, 60), (13, 44), (18, 34), (25, 32), (29, 44), (27, 60), (20, 63)]), '#c8ff9a', depth=6, line=True); [c.fill(ell(x, 42, 1.6, 2), '#1c4a2c', shade='flat', line=False) for x in (18, 25)]; [c.fill(ell(x, y, 1.7), '#e8ffe8', depth=1, line=False) for x, y in ((12, 26), (28, 22), (31, 50), (20, 18))]; c.seg(9, 16, 9, 62, '#e8ffe8'); c.seg(10, 16, 10, 62, '#e8ffe8'); box(c, 1, 1, 41, 12, '#8f9ab4', 3, 4); box(c, 1, 66, 41, 77, '#8f9ab4', 3, 4); c.fill(ell(33, 72, 1.8), '#ff6a5a', depth=1)
def spy(st):
    def f(c): c.fill(ell(34, 81, 16, 4), '#2c1c24', shade='flat', line=False); quad(c, 34, 22, st=0 if st == 0 else 1 if st == 1 else 0, eye='#4ae0f8' if st < 2 else '#ff4a4a', w=22); [c.fill([limb([(34 + sx * 9, 30), (34 + sx * 11, 41)], 2.4)], DS, depth=1) for sx in (-1, 1)]; box(c, 24, 15, 31, 19, '#e0483c', 1, 2); (F.glint(c, (58, 18), (50, 8)), c.path([(56, 12), (60, 16), (64, 14)], '#ffe04a')) if st == 2 else None
    return f
for i in (0, 1, 2): OBJ['spydrone_%d' % i] = (spy(i), 68, 88, {'outline': True})
@O('stock_pot', 64, 68)
def _(c): box(c, 5, 54, 59, 67, BL, 3, 4); [c.fill(smooth([(x - 3, 61), (x, 50), (x + 3, 61)]), '#ff9a2c', depth=2) for x in range(12, 56, 8)]; [box(c, x, 26, x + 8, 34, DS, 3, 3) for x in (0, 56)]; box(c, 6, 20, 58, 54, '#aab6cc', 8, 11); c.fill(ell(32, 20, 26, 8), '#c8d2e4', depth=4); c.fill(ell(32, 20, 22, 6), '#f0b04a', depth=2); [c.fill(ell(x, y, 3.4, 2), k, depth=2) for x, y, k in ((20, 19, '#e0603a'), (32, 22, '#6ac85a'), (43, 18, '#ffe08a'))]; F.steam(c, (20, 32, 44), 9)
@O('stool', 30, 30)
def _(c): box(c, 12, 12, 18, 25, '#8f9ab4', 1, 3); c.fill(ell(15, 26, 9, 3.4), DS, depth=2); c.fill(ell(15, 8.6, 13.4, 7), '#d83c38', depth=5); c.fill(ell(15, 7, 9, 3.6), '#f0605a', depth=2, line=False)
def slamp(on):
    def f(c): box(c, 6, 56, 26, 63, BL, 3, 4); box(c, 13, 26, 19, 58, DS, 1, 3); c.fill(rrect(7, 7, 25, 27, 4), '#ffe08a' if on else '#4a5068', depth=7, span=1.3 if on else .8); [c.seg(x, 8, x, 26, BL) for x in (12, 19)]; c.fill(smooth([(3, 9), (16, 1), (29, 9), (27, 11), (5, 11)]), DS, depth=3); box(c, 6, 25, 26, 29, DS, 1, 2)
    return f
OBJ['stormlamp_on'] = (slamp(1), 32, 64, {}); OBJ['stormlamp_off'] = (slamp(0), 32, 64, {})
def sunflower(st):
    def f(c):
        c.fill(smooth([(5, 86), (18, 79), (34, 77), (50, 79), (63, 86), (52, 94), (16, 94)]), '#7a4a30', depth=5); x = 34 if st < 3 else 26; top = (82, 66, 48, 20)[st]
        c.fill([limb([(x, 84), (x, top)], 3.4)], '#5aa84a', depth=2)
        if st == 0: c.fill(ell(x, 79, 3, 2.4), '#8ae06a', depth=2)
        if st == 1: [c.fill(ell(x + sx * 8, 64, 8, 3.4, sx * -22), '#7ad060', depth=2) for sx in (-1, 1)]
        if st >= 2: [c.fill(ell(x + sx * 9, y, 9, 3.8, sx * -25), '#6cc054', depth=2) for sx, y in (((-1, 70), (1, 62), (-1, 54)) if st == 3 else ((-1, 70), (1, 62)))]
        if st == 2: c.fill(ell(x, 48, 8, 9), '#7ac85a', depth=6); c.fill([(x - 3, 46), (x, 39), (x + 3, 46), (x, 54)], '#ffd24a', depth=2)
        if st == 3: [c.fill(ell(x + 15 * math.cos(a), 20 + 15 * math.sin(a), 6, 3.6, math.degrees(a)), '#ffc02a', depth=3) for a in [i * math.pi / 7 for i in range(14)]]; c.fill(ell(x, 20, 10), '#7a4424', depth=6); [c.dot(x + a, 20 + b, '#c8884a') for a, b in ((-4, -3), (0, -5), (4, -2), (-2, 2), (3, 3), (-5, 1))]
        g = '#d8f4ff'
        if st < 3: p = smooth([(8, 84), (9, 48), (20, 34), (34, 30), (48, 34), (59, 48), (60, 84)], False); [c.path(p, g), c.path([(a + 1, b) for a, b in p], '#a8d0e4')]; c.path([(16, 52), (16, 70)], '#ffffff'); box(c, 42, 68, 54, 76, '#fff4dc', 1, 2)
        else: p = smooth([(38, 82), (44, 66), (58, 62), (66, 74), (64, 90)], False); c.path(p, g); box(c, 48, 74, 60, 82, '#fff4dc', 1, 2)
    return f
for i in range(4): OBJ['sunflower_%d' % i] = (sunflower(i), 68, 96, {})
@O('sprinkler', 28, 37)
def _(c): [c.fill([limb([(14, 24), (x, 35)], 2.8)], DS, depth=1.5) for x in (5, 14, 23)]; c.fill(ell(14, 20, 8, 9), '#5ab8e8', depth=7); box(c, 8, 9, 20, 14, '#c8d2e4', 2, 3); c.fill(ell(14, 6, 5.4, 4.6), '#e8803c', depth=4)
@O('table_wood', 72, 54)
def _(c): table(c, 72, 12, 54, '#b0744a', th=20); c.seg(6, 20, 64, 20, '#8a5434'); c.fill(ell(36, 15, 10, 4), '#f4f4fa', depth=3); box(c, 31, 6, 41, 15, '#e8703c', 2, 3)
@O('talk_mark', 24, 36)
def _(c): box(c, 1, 1, 23, 35, '#ffc83a', 4, 5); c.fill([(9, 6), (15, 6), (14, 21), (10, 21)], '#4a2418', shade='flat', line=False, ao=False); c.fill(ell(12, 27, 3), '#4a2418', shade='flat', line=False, ao=False)
@O('taste_table', 72, 56)
def _(c): table(c, 72, 24, 56, '#fff4e4', DW, 10); [(c.fill(ell(x, 24, 10, 3.6), '#e4ecf8', depth=2), c.fill(ell(x, 17, 7, 6.4), k, depth=5)) for x, k in ((16, '#e8503c'), (36, '#ffc83a'), (56, '#8ad0f4'))]
@O('tool_rack', 72, 60)
def _(c): box(c, 1, 1, 71, 59, '#6a7488', 3, 4); [c.dot(x, y, '#454e62') for x in range(6, 68, 6) for y in range(6, 56, 6)]; c.fill([limb([(15, 14), (15, 44)], 3)], '#b8c4d8', depth=1); box(c, 8, 9, 22, 19, '#b8c4d8', 2, 3); c.fill([limb([(33, 10), (33, 30)], 4)], '#b8c4d8', depth=2); c.fill([limb([(33, 30), (33, 48)], 6)], '#e8703c', depth=3); c.fill([limb([(52, 10), (52, 38)], 3)], '#d8a868', depth=1); c.fill(smooth([(45, 36), (59, 36), (58, 48), (52, 53), (46, 48)]), '#b8c4d8', depth=3)
@O('tour_mark', 48, 28)
def _(c): ring(c, 24, 14, 22, 12, 4, '#8af8c0', line=False); c.fill(ell(24, 14, 10, 5), '#d8ffe8', depth=2, line=False)
@O('trader_ship', 120, 96)
def _(c):
    [(c.fill([limb([(x, 72), (x + d, 90)], 5)], DS, depth=2), box(c, x + d - 9, 88, x + d + 9, 95, '#8f9ab4', 2, 3)) for x, d in ((34, -8), (80, 6))]; c.fill(smooth([(3, 58), (12, 38), (32, 24), (66, 16), (96, 28), (112, 50), (104, 70), (60, 80), (18, 76)]), '#7a52b8', depth=19); c.fill(smooth([(66, 30), (76, 21), (92, 28), (98, 42), (82, 48), (68, 42)]), '#3ad0e0', depth=8); c.fill(smooth([(72, 30), (78, 26), (80, 38), (74, 40)]), '#d8fff8', shade='flat', line=False)
    c.fill([limb([(34, 24), (32, 10)], 2.6)], DS, depth=1); c.fill(ell(32, 7, 4.6), '#ffc83a', depth=4); [c.fill([(14 + i * 9, 40), (23 + i * 9, 40), (23 + i * 9, 48), (18.5 + i * 9, 52), (14 + i * 9, 48)], '#ff8ab0' if i % 2 == 0 else '#fff4e4', shade='v') for i in range(5)]; box(c, 15, 50, 58, 68, '#2c1c40', 1, 3); [c.fill(ell(x, 63, 4), k, depth=3) for x, k in ((22, '#e8503c'), (32, '#ffc83a'), (42, '#6ac85a'), (51, '#6ac0f0'))]; box(c, 12, 66, 61, 72, WOOD, 1, 3); c.fill(smooth([(104, 46), (118, 52), (116, 62), (104, 64)]), '#ffc83a', depth=4); [c.fill(ell(x, 62, 2.4), '#ffe08a', depth=2) for x in (72, 82, 92)]
def tree(fr):
    def f(c):
        c.fill([(41, 70), (55, 70), (59, 117), (37, 117)], '#8a5636', depth=7); [c.fill([limb([(48, 82), (48 + sx * 15, 68)], 5)], '#8a5636', depth=2) for sx in (-1, 1)]; c.path([(45, 84), (46, 104)], '#5a3420'); c.path([(52, 92), (51, 110)], '#5a3420'); c.fill([ell(26, 54, 23, 19), ell(70, 54, 23, 19), ell(48, 28, 29, 25), ell(48, 60, 26, 17)], '#4a9a42', depth=18)
        [c.fill(ell(x, y, 7, 3.6, r), k, depth=2.4) for x, y, r, k in ((30, 20, -30, '#76c45c'), (46, 10, 0, '#76c45c'), (62, 18, 25, '#5cb04c'), (20, 44, -20, '#76c45c'), (38, 36, 0, '#76c45c'), (58, 36, 15, '#5cb04c'), (76, 46, 20, '#5cb04c'), (30, 62, 0, '#5cb04c'), (52, 58, 0, '#5cb04c'), (68, 66, 10, '#3f8a3c'), (14, 58, 0, '#5cb04c'), (44, 72, 0, '#3f8a3c'))]
        if fr: [(c.fill(ell(x, y, 4.6), '#e8503c', depth=4), c.dot(x - 1, y - 2, '#ffd0b0'), c.dot(x, y - 5, '#5a3420')) for x, y in ((34, 30), (58, 24), (20, 54), (46, 48), (74, 56), (62, 70), (32, 72), (48, 18))]
    return f
OBJ['tree_a'] = (tree(0), 96, 120, {}); OBJ['tree_b'] = (tree(1), 96, 120, {})
@O('trough', 72, 40)
def _(c): legs(c, (7, 57), 30, 39, 8, DW); c.fill([(1, 12), (71, 12), (67, 35), (5, 35)], WOOD, depth=6); c.fill(ell(36, 12, 34, 7), DW, depth=3); c.fill(ell(36, 11, 30, 5), '#e8c860', depth=3); [c.seg(x, y, x + 4, y - 3, '#fff0a8') for x, y in ((12, 11), (24, 13), (36, 9), (46, 12), (56, 10))]; c.seg(5, 24, 66, 24, '#7a4a2c')
@O('vil_crystal_a', 48, 56)
def _(c): crystals(c, 48, ((10, 6, 24, -4), (38, 6, 26, 4), (31, 6, 32, 1), (22, 8, 46, 0)), '#4ad8b8', '#3a3f68', 22, 24)
@O('vil_crystal_b', 56, 48)
def _(c): crystals(c, 40, ((10, 6, 20, -4), (46, 6, 22, 4), (36, 6, 28, 1), (24, 8, 38, 0)), '#9a7af0', '#3a3f68', 26, 28)
@O('vil_heart', 128, 176)
def _(c): crystals(c, 158, ((24, 9, 62, -8), (104, 9, 58, 8), (38, 11, 88, -5), (90, 11, 84, 5), (64, 19, 152, 0)), '#f47ab0'); c.path([(56, 40), (56, 130)], '#ffe0ee'); c.path([(57, 36), (57, 134)], '#ffe0ee'); c.fill(smooth([(4, 164), (16, 152), (36, 157), (64, 152), (92, 157), (112, 152), (124, 164), (100, 174), (28, 174)]), '#3a3f68', depth=8); [c.fill(ell(x, 164, 3), '#ff9ac8', depth=2) for x in (24, 44, 64, 84, 104)]
def vmush(k):
    def f(c): [(c.fill([(x - r * .26, y), (x + r * .26, y), (x + r * .34, 62), (x - r * .34, 62)], '#d8e0f4', depth=4), c.fill(smooth([(x - r, y + 3), (x - r * .7, y - r * .55), (x, y - r * .85), (x + r * .7, y - r * .55), (x + r, y + 3), (x, y + 5)]), k, depth=9, span=1.15), [c.fill(ell(x + a * r, y - b * r, 2), '#ffffff', depth=1, line=False) for a, b in ((-.45, .2), (.1, .5), (.5, .15))]) for x, y, r in ((15, 34, 13), (42, 16, 17))]
    return f
OBJ['vil_mushroom_a'] = (vmush('#4ad0a8'), 60, 64, {}); OBJ['vil_mushroom_b'] = (vmush('#c07af0'), 60, 64, {})
def hut(k, r):
    def f(c):
        crystals(c, 74, ((22, 8, 30, -8), (122, 8, 32, 8), (38, 10, 48, -5), (106, 10, 46, 5), (54, 11, 60, -2), (90, 11, 58, 2), (72, 13, 72, 0)), k); c.fill(smooth([(6, 132), (10, 92), (28, 72), (72, 64), (116, 72), (134, 92), (138, 132), (72, 135)]), r, depth=20); [c.fill(rrect(x, y, x + 17, y + 9, 3), r, depth=3, bias=.4) for x, y in ((18, 88), (112, 86), (14, 114), (116, 116), (40, 76), (90, 76))]
        c.fill(smooth([(52, 134), (52, 100), (60, 86), (72, 82), (84, 86), (92, 100), (92, 134)]), '#2c2c50', depth=4); c.fill(smooth([(57, 134), (57, 102), (64, 91), (72, 88), (80, 91), (87, 102), (87, 134)]), '#ffc86a', depth=6, span=1.1); c.seg(72, 90, 72, 133, '#a8642c'); c.fill(ell(77, 114, 1.8), '#7a4420', depth=1); [(c.fill(ell(x, 100, 9), '#2c2c50', depth=3), c.fill(ell(x, 100, 6.4), '#ffd86a', depth=5, span=1.2)) for x in (31, 113)]; [c.fill(ell(x, 131, 9, 3.6), '#4a5284', depth=3) for x in (12, 40, 104, 132)]
    return f
OBJ['vil_hut_a'] = (hut('#9a7af0', '#5a5a94'), 144, 136, {}); OBJ['vil_hut_b'] = (hut('#4ad8b8', '#4a7084'), 144, 136, {})
def mural(i, on):
    def f(c):
        S0 = '#4a5688' if on else '#3c4570'; c.fill(smooth([(2, 106), (3, 30), (16, 8), (40, 2), (84, 2), (108, 8), (121, 30), (122, 106)]), S0, depth=9); [c.fill(rrect(x, y, x + 12, y + 3, 1), S0, depth=1, bias=-.7, line=False) for x, y in ((14, 24), (96, 30), (50, 12), (20, 92), (92, 94))]; q = lambda k: k if on else '#5a6494'
        if i == 0:
            c.fill(ell(94, 26, 10), q('#ffd24a'), depth=8 if on else 2); [(c.fill(ell(x, 44, 5.4), q('#8af0b8'), depth=4), c.fill(smooth([(x - 7, 64), (x - 4, 51), (x + 4, 51), (x + 7, 64)]), q('#8af0b8'), depth=4)) for x in (30, 50, 70)]; [c.fill([limb(smooth([(12, 76 + d), (34, 70 + d), (56, 80 + d), (84, 72 + d), (112, 80 + d)], False), 5, 5, False)], q(k), depth=2) for d, k in ((0, '#4ac0f4'), (9, '#2f8ad8'))]
        if i == 1:
            c.fill(smooth([(12, 96), (18, 66), (34, 48), (50, 60), (58, 96)]), q('#2c3058'), depth=6); c.fill(smooth([(24, 96), (28, 76), (36, 68), (44, 78), (46, 96)]), q('#12142c') if on else '#444e7c', depth=2); c.fill(star(96, 22, 8, 3, 4), q('#e8f4ff'), depth=3); [(c.fill(ell(x, 70, 4.4), q('#8af0b8'), depth=3), c.fill(smooth([(x - 5, 88), (x - 3, 76), (x + 3, 76), (x + 5, 88)]), q('#8af0b8'), depth=3)) for x in (64, 76, 88, 100)]; c.fill([(108, 60), (114, 68), (108, 76), (102, 68)], q('#ff7ab8'), depth=3)
        if i == 2: c.fill(ell(62, 54, 36), q('#c8603a'), depth=6); ring(c, 62, 54, 26, 26, 4, q('#7a2c28')); c.fill(ell(62, 54, 15), q('#ff7ab8'), depth=10 if on else 2, span=1.2); c.fill(ell(60, 52, 5), q('#ffffff'), depth=3, line=False); [c.fill(ell(62 + 31 * math.cos(a), 54 + 31 * math.sin(a), 2.4), q('#ffe0b8'), depth=1) for a in [k * math.pi / 5 for k in range(10)]]
    return f
for i in range(3): OBJ['vil_mural_%d_off' % i] = (mural(i, 0), 124, 108, {}); OBJ['vil_mural_%d_on' % i] = (mural(i, 1), 124, 108, {})
@O('vil_passage', 112, 112)
def _(c): crystals(c, 50, ((24, 8, 32, -10), (90, 8, 34, 10), (40, 9, 42, -4), (74, 9, 40, 4), (56, 10, 48, 0)), '#4ad8b8'); c.fill(smooth([(2, 109), (6, 62), (24, 36), (56, 26), (88, 36), (106, 62), (110, 109)]), '#7a4838', depth=20); [c.fill(smooth(p), '#96604a', depth=4) for p in ([(12, 66), (22, 50), (30, 60), (22, 76)], [(82, 46), (96, 60), (92, 74), (80, 62)])]; c.fill(smooth([(28, 111), (28, 72), (38, 54), (56, 46), (74, 54), (84, 72), (84, 111)]), '#123038', depth=4); c.fill(smooth([(36, 111), (37, 78), (46, 64), (56, 60), (66, 64), (75, 78), (76, 111)]), '#2fa890', depth=10, span=1.1); c.fill(smooth([(45, 111), (46, 88), (56, 78), (66, 88), (67, 111)]), '#a8ffe8', depth=8, line=False); [crystals(c, 109, L, '#4ad8b8') for L in (((16, 7, 28, -4), (8, 5, 16, -3)), ((96, 7, 26, 4), (104, 5, 14, 3)))]
@O('vil_stall', 120, 108)
def _(c): [box(c, x, 26, x + 7, 100, '#7a6ab8', 2, 3) for x in (7, 105)]; [c.fill([(2 + i * 14.5, 6), (16.5 + i * 14.5, 6), (16.5 + i * 14.5, 26), (9.2 + i * 14.5, 33), (2 + i * 14.5, 26)], '#e87aa8' if i % 2 == 0 else '#fff0f4', shade='v') for i in range(8)]; box(c, 1, 2, 119, 9, '#a84a78', 2, 3); box(c, 6, 64, 114, 106, '#5a6098', 4, 7); [c.fill(ell(x, 57, 7), k, depth=6, span=1.1) for x, k in ((22, '#5ae0c8'), (41, '#ffb04a'), (60, '#ff6a5a'), (79, '#b88af4'), (98, '#8ad86a'))]; box(c, 3, 60, 117, 69, '#7a82c0', 2, 4); [c.fill(star(x, 87, 8, 2.6, 4), '#8af4e4', depth=2) for x in (28, 60, 92)]
def stele(i, on):
    def f(c):
        S0 = '#525c94' if on else '#474f80'; c.fill([(6, 66), (7, 14), (16, 3), (32, 3), (41, 14), (42, 66)], S0, depth=9); box(c, 1, 64, 47, 75, '#38406c', 2, 4); k = '#8affd8' if on else '#2c3460'; P = (([(24, 20), (24, 50)], [(24, 38), (13, 48)], [(24, 38), (35, 48)], [(14, 26), (17, 34)], [(34, 26), (31, 34)]), ([(12, 28), (20, 33), (28, 28), (36, 32)], [(12, 42), (20, 47), (28, 42), (36, 46)]), ([(24, 50), (13, 38), (14, 28), (19, 27), (24, 32), (29, 27), (34, 28), (35, 38), (24, 50)],))[i]
        for p in P: c.fill([limb(p, 2.4, 2.4, False)], k, shade='flat', line=False, ao=False)
        if on: [c.dot(x, y, '#ffffff') for x, y in ((24, 30), (20, 45), (30, 33))]
    return f
for i in range(3): OBJ['vil_stele_%d_off' % i] = (stele(i, 0), 48, 76, {}); OBJ['vil_stele_%d_on' % i] = (stele(i, 1), 48, 76, {})
def well(on):
    def f(c):
        c.fill(smooth([(2, 74), (8, 96), (48, 103), (88, 96), (94, 74)]), '#5a669c', depth=10); [c.fill(rrect(x, y, x + 14, y + 10, 3), '#6c7ab4', depth=3) for x, y in ((8, 80), (24, 86), (41, 88), (58, 86), (74, 80))]; c.fill(ell(48, 70, 46, 20), '#7a86c0', depth=6); c.fill(ell(48, 71, 34, 13), '#0e1430' if not on else '#7af4d8', depth=4, span=1.2)
        if on: c.fill(ell(48, 72, 22, 7), '#e0fff4', depth=3, line=False); [c.dot(x, y, '#c8ffe8') for x, y in ((30, 44), (44, 30), (58, 40), (66, 22), (38, 14), (52, 54), (24, 58), (70, 54), (50, 8))]; [c.fill(ell(x, y, 2), '#a8ffe0', depth=1, line=False) for x, y in ((40, 48), (60, 30), (34, 28), (54, 16))]
    return f
OBJ['vil_well_off'] = (well(0), 96, 104, {}); OBJ['vil_well_on'] = (well(1), 96, 104, {})
@O('view_rock', 88, 40)
def _(c): c.fill(smooth([(2, 28), (8, 12), (28, 5), (60, 4), (80, 12), (86, 28), (70, 38), (18, 38)]), '#9a4c34', depth=13); c.fill(smooth([(12, 14), (30, 8), (58, 7), (76, 14), (60, 19), (28, 19)]), '#b8644a', depth=4, line=False); [c.path(p, '#5a241c') for p in ([(20, 28), (28, 26)], [(48, 30), (58, 29)])]
def wallp(ok):
    def f(c):
        box(c, 2, 2, 38 if ok else 40, 50, '#9aa6c0', 2, 5); [c.dot(x, y, DS) for x in (5, 34) for y in (6, 46)]
        if ok: box(c, 8, 13, 32, 37, '#f0b45c', 1, 3); c.path(smooth([(13, 28), (20, 32), (27, 28)], False), '#7a4420'); [c.fill(ell(x, 21, 1.8), '#7a4420', shade='flat', line=False) for x in (15, 25)]; [c.dot(x, y, '#ffffff') for x in (10, 29) for y in (15, 34)]
        else: c.fill(smooth([(10, 16), (18, 12), (27, 15), (31, 25), (26, 35), (16, 36), (9, 27)]), '#0c0c1a', depth=2); [c.fill(ell(x, y, r), '#e4ecfa', depth=2) for x, y, r in ((38, 20, 4), (45, 24, 4), (39, 30, 3.4), (47, 15, 2.6), (49, 32, 2))]
    return f
OBJ['wall_hole'] = (wallp(0), 52, 52, {}); OBJ['wall_patch'] = (wallp(1), 52, 52, {})
@O('warm_cloth', 60, 40)
def _(c):
    p = smooth([(2, 32), (6, 14), (22, 4), (40, 4), (54, 14), (58, 32), (30, 37)]); c.fill(p, '#e8503c', depth=10); [c.fill(rrect(4 + i * 9, 1 + j * 9, 13 + i * 9, 10 + j * 9), '#ffd890', depth=6, clip=p, line=False, ao=False) for i in range(6) for j in range(4) if (i + j) % 2]; [c.seg(x, 35, x, 38, '#fff0d8') for x in range(6, 56, 5)]
@O('wash_tub', 76, 56)
def _(c): c.fill([(2, 24), (48, 24), (45, 54), (5, 54)], '#a86c40', depth=8); [c.seg(x, 28, x, 53, '#7a4828') for x in (12, 21, 30, 39)]; [c.fill(rrect(2, y, 48, y + 4), '#9aa6c0', shade='cyl', clip=[(2, 24), (48, 24), (45, 54), (5, 54)]) for y in (30, 46)]; c.fill(ell(25, 24, 23, 8), '#6ac0f0', depth=3); [c.fill(ell(x, y, r), '#ffffff', depth=r) for x, y, r in ((12, 21, 5), (22, 17, 7), (33, 20, 6), (41, 23, 4))]; [c.fill(ell(63, 52 - i * 5, 11, 3.6), '#eef2fa', depth=2) for i in range(7)]
def wtower(st):
    def f(c):
        if st >= 0: c.fill(ell(34, 82, 27, 5), '#5ab8f0', depth=2)
        [c.fill([limb([(x, 46), (x + d, 82)], 5)], DS, depth=2) for x, d in ((12, -4), (52, 4))]; c.path([(12, 60), (52, 74)], '#8f9ab4'); c.path([(52, 60), (12, 74)], '#8f9ab4'); box(c, 26, 48, 38, 60, '#8f9ab4', 2, 4); box(c, 5, 13, 59, 52, '#4a86b8', 4, 16); [c.seg(6, y, 58, y, '#2c5a86') for y in (26, 39)]; c.fill([(1, 15), (32, 1), (63, 15), (32, 19)], '#aab6cc', depth=6); box(c, 23, 24, 41, 42, '#e8f4fc', 2, 3); drop(c, (32, 34))
        if st >= 0: drop(c, (16 + st * 2, 60), (47 - st * 3, 58), (13 + st, 70 + st * 3), (52 - st, 69 + st * 4), (32, 68 + st * 4))
        else: c.fill(ell(32, 63, 4), '#6af08a', depth=3)
    return f
for i in (0, 1): OBJ['water_leak_%d' % i] = (wtower(i), 64, 88, {})
OBJ['water_ok'] = (wtower(-1), 64, 88, {})
@O('water_tank', 71, 88)
def _(c): box(c, 3, 10, 60, 84, '#3f78b0', 9, 17); [c.fill(rrect(3, y, 60, y + 5), '#5a94cc', shade='cyl', line=False) for y in (30, 70)]; c.fill(ell(31.5, 11, 29, 9), '#aab6cc', depth=6); c.fill(ell(38, 9, 8, 3), DS, depth=2); box(c, 19, 38, 44, 64, '#e8f4fc', 3, 4); drop(c, (26, 50), (37, 53)); c.fill(smooth([(31, 42), (36, 50), (31, 56), (26, 50)]), '#4aa8f0', depth=4); c.fill([limb([(58, 66), (66, 66), (66, 82)], 6)], '#aab6cc', depth=3); ring(c, 60, 58, 7, 6, 3, '#e0483c')
@O('window', 48, 42)
def _(c): box(c, 1, 1, 47, 41, '#c8d2e4', 3, 4); [(c.fill(rrect(x, 6, x + 17, 36, 1), '#f0a870', shade='v'), c.fill(smooth([(x - 2, 38), (x - 2, 27), (x + 6, 24), (x + 12, 28), (x + 20, 26), (x + 20, 38)]), '#b8603c', depth=3, clip=rrect(x, 6, x + 17, 36, 1), line=False)) for x in (5, 26)]; c.fill(ell(35, 13, 2.6), '#fff4d8', depth=2, line=False)
@O('workbench', 96, 54)
def _(c): legs(c, (8, 80), 28, 53, 9, DW); box(c, 1, 8, 95, 34, WOOD, 2, 5); box(c, 1, 3, 95, 12, '#c89058', 2, 4); box(c, 10, 17, 34, 29, DS, 1, 3); c.fill([limb([(42, 27), (66, 18)], 3.4)], '#b8c4d8', depth=1); c.fill(ell(67, 17, 5), '#b8c4d8', depth=3); c.fill(ell(68, 16, 2), WOOD, depth=1); box(c, 76, 15, 88, 30, '#e8703c', 2, 4); box(c, 16, -1, 30, 6, DS, 2, 3)
@O('wrench_spot', 48, 40)
def _(c): c.fill([limb([(18, 32), (32, 14)], 7)], '#b8c4d8', depth=3); q = c.mask(ell(35, 10, 9)) & ~c.mask([(34, 11), (46, 6), (40, -4)]); c.fill(q, '#b8c4d8', depth=4); mound(c, 24, 32, 22, 6)
def vil_glow():
    y, x = np.mgrid[0:192, 0:192]; d = np.hypot(x - 95.5, y - 95.5) / 96; a = np.clip(1 - d, 0, 1) ** 1.6; b = np.array([[0, 2], [3, 1]])[np.ix_(np.arange(192) // 2 % 2, np.arange(192) // 2 % 2)] / 4.; q = np.floor(a * 9 + b * .9) / 9 * 210; o = np.zeros((192, 192, 4), np.uint8); o[..., :3] = 255; o[..., 3] = np.clip(q, 0, 255); return Image.fromarray(o, 'RGBA')
def cone():
    W, H = 306, 264; y, x = np.mgrid[0:H, 0:W]; d = np.hypot(x - 152.5, y - H + 1); an = np.degrees(np.arctan2(x - 152.5, H - 1 - y)); m = (np.abs(an) < 30) & (d < H - 2); s = np.floor(np.clip(1 - d / H, 0, 1) * 8) / 8; o = np.zeros((H, W, 4), np.uint8); o[..., :3] = 255; o[..., 3] = np.where(m, 60 + s * 170, 0); return Image.fromarray(o, 'RGBA')
def build():
    for n, (fn, w, h, kw) in OBJ.items(): c = Px(w, h); fn(c); obj(c.image(), n)
    obj(vil_glow(), 'vil_glow'); obj(cone(), 'vision_cone')
if __name__ == '__main__': build()
