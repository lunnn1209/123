"""地表基地、地底設施、夜晚餐館的家具：以前是遊戲用積木拼的，現在每一樣都是像素圖。
大小：1 世界單位＝48 格座標。名字 d_ 開頭是探勘用、n_ 開頭是餐館用。"""
from px import *
from props import box, ring, screen, crystals, mound, OBJ, DS, BL, WOOD, DW
import town
from town import W0, W1, win, panels, mast, bolts
R = {}
def D(n, w, h, big=False):
    def f(fn): R[n] = (fn, w, h, big); return fn
    return f

# ================================================================ 地表
@D('d_hab', 344, 162)
def _(c):
    B = 161; [box(c, x - 5, B - 30, x + 5, B, '#7f8ba6', 2, 3) for x in (32, 142, 204, 290)]; [box(c, x - 9, B - 6, x + 9, B, DS, 2, 3) for x in (32, 142, 204, 290)]
    c.fill(rrect(150, B - 82, 196, B - 40, 4), '#8f9ab4', shade='hcyl'); [c.seg(x, B - 80, x, B - 42, '#5c667e') for x in (160, 170, 180)]
    c.fill(rrect(58, B - 128, 62, B - 100), '#aab6cc', depth=1); box(c, 52, B - 106, 68, B - 98, '#8f9ab4', 2, 3); box(c, 96, B - 114, 130, B - 98, '#aab6cc', 3, 5); [c.seg(100, y, 126, y, DS) for y in (B - 110, B - 106)]
    c.fill(rrect(8, B - 104, 162, B - 24, 20), W0, shade='hcyl'); c.fill(rrect(176, B - 92, 322, B - 24, 18), W0, shade='hcyl')
    for x in (74, 88): c.fill(rrect(x, B - 104, x + 9, B - 24), '#e8703c', shade='hcyl')
    c.fill(rrect(8, B - 46, 162, B - 40), '#d8483c', shade='flat', line=False); c.fill(rrect(178, B - 42, 320, B - 37), '#3f86d0', shade='flat', line=False)
    for x in (24, 56, 110, 142): c.seg(x, B - 98, x, B - 30, '#aab2c6')
    for x in (196, 256): c.seg(x, B - 86, x, B - 30, '#aab2c6')
    for x, y, r in ((40, B - 70, 14), (124, B - 70, 14), (226, B - 62, 13)): c.fill(ell(x, y, r), '#7f8ba6', depth=4); g = ell(x, y, r - 4); c.fill(g, '#59d8f0', shade='v'); c.fill([(x - 6, y + 8), (x - 1, y - 10), (x + 5, y - 10), (x, y + 8)], '#d8fbff', shade='flat', line=False, clip=g)
    box(c, 270, B - 80, 308, B - 24, '#7f8ba6', 6, 4); box(c, 275, B - 75, 303, B - 24, '#4a5574', 4, 4); box(c, 281, B - 69, 297, B - 52, '#8af4ff', 3, 2); c.fill(rrect(283, B - 42, 295, B - 38), '#ffc83a', depth=1); box(c, 312, B - 70, 334, B - 40, '#5c667e', 3, 4); screen(c, 315, B - 66, 331, B - 54, '#7dffb0') if 0 else c.fill(rrect(316, B - 65, 330, B - 54), '#7dffb0', depth=2)
    box(c, 300, B - 8, 340, B, '#8f9ab4', 2, 3)
@D('d_lamp', 14, 14)
def _(c): c.fill(ell(7, 7, 5), '#ff5a4a', depth=4, span=1.3)
@D('d_solar', 54, 58)
def _(c): box(c, 24, 28, 30, 56, '#8f9ab4', 1, 3); box(c, 14, 52, 40, 57, DS, 2, 3); panels(c, 2, 4, 52, 36, 3, 2)
@D('d_plot', 156, 30)
def _(c):
    mound(c, 78, 20, 74, 8, '#a8532f')
    for x in (10, 146): c.fill(rrect(x - 2, 2, x + 2, 24), '#c89058', depth=2); c.fill([(x + 2, 3), (x + 12, 6), (x + 2, 10)], '#ffc83a', depth=1)
    c.seg(14, 14, 142, 14, '#f0e2c0')
def bld(n):
    fn, w, h = town.B['bld_' + n]; R['d_' + n] = (fn, w, h, False)
[bld(n) for n in ('greenhouse', 'icemaker', 'o2plant', 'refinery', 'expand', 'tower')]
@D('d_crate', 42, 36)
def _(c): box(c, 2, 6, 40, 35, '#6b86a4', 3, 6); box(c, 1, 2, 41, 12, '#8aa4c0', 3, 4); [box(c, x, 2, x + 5, 35, '#4a5f7a', 1, 2) for x in (6, 31)]; box(c, 15, 14, 27, 26, '#ffc83a', 2, 3); c.fill(rrect(20, 16, 22, 24), '#7a4a1c', shade='flat', line=False); c.fill(rrect(17, 19, 25, 21), '#7a4a1c', shade='flat', line=False)
@D('d_torch', 14, 30)
def _(c): c.fill([limb([(7, 28), (7, 8)], 4.4)], '#8a5c3c', depth=2); box(c, 2, 4, 12, 11, '#5a4234', 1, 3); mound(c, 7, 27, 6, 3, '#6a4634')
@D('d_flame', 16, 22)
def _(c): c.fill(smooth([(2, 16), (3, 9), (8, 1), (12, 8), (14, 16), (8, 21)]), '#ff8a2c', depth=4, span=1.2); c.fill(smooth([(5, 17), (8, 9), (11, 17), (8, 20)]), '#fff2a0', shade='flat', line=False)
@D('d_beacon', 64, 146)
def _(c):
    c.k *= .85; c.ox = .5; c.oy = 0
    c.fill(rrect(34, 22, 40, 80), '#aab6cc', depth=2); [c.seg(28, y, 46, y, '#8f9ab4') for y in (38, 52)]; c.fill(ell(37, 14, 9), '#5affa0', depth=6, span=1.2); box(c, 29, 22, 45, 28, DS, 2, 3)
    box(c, 6, 72, 68, 148, '#5c667e', 5, 8); box(c, 12, 80, 62, 114, '#122a28', 3, 3); c.path([(16, 100), (26, 100), (31, 88), (37, 108), (42, 96), (47, 100), (58, 100)], '#7dffb0'); [c.fill(ell(x, 126, 3.4), k, depth=2) for x, k in ((20, '#ff6a5a'), (31, '#ffc83a'), (42, '#7dffb0'))]; box(c, 50, 121, 62, 131, '#aab6cc', 1, 2)
    [box(c, x, 144, x + 10, 170, '#7f8ba6', 2, 3) for x in (12, 52)]; box(c, 3, 162, 71, 171, '#ffc83a', 2, 3); [c.fill([(x, 170), (x + 6, 163), (x + 11, 163), (x + 5, 170)], '#2a2436', shade='flat', line=False) for x in (8, 26, 44, 60)]
@D('d_gate_door', 104, 130)
def _(c):
    g = smooth([(2, 129), (2, 40), (16, 12), (52, 1), (88, 12), (102, 40), (102, 129)]); c.fill(g, '#2fae9c', depth=26, line=False); [c.fill(ell(52, 78 + i * 6, 40 - i * 12, 56 - i * 15), k, shade='flat', line=False, clip=g) for i, k in enumerate(('#4fd8c0', '#8af4dc', '#d8fff4'))]
    [c.dot(x, y, '#ffffff') for x, y in ((20, 40), (78, 30), (34, 66), (84, 74), (18, 98), (68, 48), (48, 22))]
@D('d_gate', 250, 200)
def _(c):
    B = 198; S = '#5a689c'; crystals(c, 60, [(125, 11, 58, 0), (98, 9, 46, -8), (152, 9, 46, 8), (72, 8, 34, -12), (178, 8, 34, 12)], '#5af0cc')
    outer = smooth([(36, B), (34, 90), (56, 50), (125, 36), (194, 50), (216, 90), (214, B)]); inner = smooth([(74, B + 4), (74, 102), (88, 76), (125, 66), (162, 76), (176, 102), (176, B + 4)]); q = c.mask(outer) & ~c.mask(inner); c.fill(q, S, depth=14)
    for a, b, d, e in ((36, 90, 72, 94), (36, 128, 72, 128), (36, 164, 72, 164), (178, 94, 214, 90), (178, 128, 214, 128), (178, 164, 214, 164), (60, 54, 84, 76), (190, 54, 166, 76), (104, 40, 108, 66), (146, 40, 142, 66)): c.seg(a, b, d, e, '#34406c')
    for x in (54, 196): c.path([(x, 104), (x - 5, 112), (x, 120), (x + 5, 112), (x, 104)], '#7dffe0'); c.path([(x - 5, 140), (x, 134), (x + 5, 140), (x, 146), (x, 154)], '#7dffe0')
    c.fill(ell(125, 51, 6), '#7dffe0', depth=4, span=1.2); crystals(c, B, [(14, 8, 50, -4), (26, 6, 32, 2)], '#5af0cc', rx=18, cx=20); crystals(c, B, [(236, 8, 50, 4), (224, 6, 32, -2)], '#5af0cc', rx=18, cx=230)
def net():
    n = 128; y, x = np.mgrid[0:n, 0:n].astype(float); x -= n / 2 - .5; y -= n / 2 - .5; d = np.hypot(x, y); m = (d < 62) & ((d > 57) | ((x + y + 200) % 16 < 2.1) | ((x - y + 200) % 16 < 2.1)); o = np.zeros((n, n, 4), np.uint8); o[m] = (90, 190, 255, 255); o[m & (d > 57)] = (210, 245, 255, 255); return Image.fromarray(o, 'RGBA')

def plain():
    """地表的沙地（四邊接得起來）：一條一條被風吹過的紋路，加幾顆小石頭。"""
    n = 96; r = np.random.RandomState(8); y, x = np.mgrid[0:n, 0:n] * 2 * np.pi / n; v = sum(np.cos(a * x + b * y + p) / (1 + .1 * b) for a, b, p in zip(r.randint(1, 4, 14), r.randint(2, 11, 14), r.rand(14) * 6.3)); q = np.digitize(v, np.percentile(v, (22, 74))); K = np.array([[172, 92, 54], [184, 102, 62], [194, 112, 70]], np.uint8); o = K[q]
    for _ in range(16): a, b = r.randint(0, n - 4), r.randint(0, n - 3); o[b, a:a + 3] = (150, 74, 44); o[b + 1, a:a + 3] = (128, 60, 40)
    return Image.fromarray(o, 'RGB').convert('RGBA').resize((n * 2, n * 2), 0)

# ================================================================ 餐館
RD = '#d8403c'
@D('n_booth', 60, 80)
def _(c):
    box(c, 2, 2, 58, 70, RD, 9, 9); c.fill(rrect(3, 2, 57, 11, 5), '#f07860', shade='hcyl'); [c.seg(x, 14, x, 44, '#8f2430') for x in (16, 30, 44)]; [c.dot(x, y, '#ffb090') for x in (16, 30, 44) for y in (18, 32)]
    c.fill(rrect(4, 46, 56, 62, 5), '#e85a4c', shade='hcyl'); box(c, 4, 58, 56, 74, '#a82c34', 2, 5); c.seg(6, 66, 54, 66, '#f4e6d8'); box(c, 6, 73, 54, 79, '#3a3448', 1, 3)
@D('n_table', 82, 62)
def _(c):
    c.fill(ell(41, 56, 17, 4.6), '#8f9ab4', depth=4); c.fill(rrect(37, 22, 45, 55), '#aab6cc', shade='cyl'); c.fill(rrect(2, 14, 80, 26, 8), '#8f9ab4', shade='hcyl'); c.fill(ell(41, 14, 39, 12), '#f0f2f8', depth=8); q = c.mask(ell(41, 13.4, 34, 9.4)) & ~c.mask(ell(41, 13.4, 31, 7.6)); c.fill(q, RD, shade='flat', line=False)
@D('n_lamp', 48, 90)
def _(c): c.fill(rrect(23, 0, 25, 62), '#3a3f58', shade='flat', line=False); c.fill(smooth([(6, 82), (12, 64), (24, 58), (36, 64), (42, 82)], False), RD, depth=8); c.fill(rrect(4, 79, 44, 85, 3), '#f0f2f8', shade='hcyl'); c.fill(ell(24, 86, 8, 4), '#fff2a0', depth=2)
@D('n_pot', 46, 42)
def _(c):
    c.k *= .82; c.ox = c.oy = 0
    [c.fill(rrect(x, 20, x + 9, 26, 2), '#4a5270', depth=2) for x in (0, 47)]; c.fill(smooth([(7, 14), (49, 14), (48, 42), (42, 48), (14, 48), (8, 42)]), '#aab8d0', depth=9); c.fill(rrect(5, 10, 51, 18, 4), '#c8d4e6', shade='hcyl'); c.fill(ell(28, 11, 21, 7), '#8a4a24', depth=3); c.fill(ell(28, 12, 18, 5), '#f0a83a', depth=3); [c.fill(ell(x, y, 2.6, 1.8), k, depth=1, line=False) for x, y, k in ((18, 12, '#e0483c'), (30, 10, '#6ad07a'), (37, 13, '#fff2c0'))]
    c.fill(rrect(12, 34, 44, 37), RD, shade='flat', line=False)
@D('n_pot_empty', 46, 42)
def _(c):
    c.k *= .82; c.ox = c.oy = 0
    [c.fill(rrect(x, 20, x + 9, 26, 2), '#4a5270', depth=2) for x in (0, 47)]; c.fill(smooth([(7, 14), (49, 14), (48, 42), (42, 48), (14, 48), (8, 42)]), '#aab8d0', depth=9); c.fill(rrect(5, 10, 51, 18, 4), '#c8d4e6', shade='hcyl'); c.fill(ell(28, 11, 21, 7), '#5c667e', depth=3); c.fill(ell(28, 12.6, 18, 5), '#3a4256', depth=3, line=False)
    c.fill(rrect(12, 34, 44, 37), RD, shade='flat', line=False)
@D('n_burner', 48, 18)
def _(c): box(c, 2, 8, 46, 17, '#3a3448', 3, 4); [c.fill(smooth([(x - 4, 12), (x, 1 + i % 2 * 3), (x + 4, 12)]), '#59b8ff' if i % 2 else '#ff9a3a', depth=2, line=False) for i, x in enumerate(range(8, 44, 7))]
@D('n_door', 88, 154)
def _(c): box(c, 1, 1, 87, 153, '#7f8ba6', 8, 6); box(c, 9, 9, 79, 153, '#3f5c94', 4, 6); c.seg(44, 10, 44, 152, '#1c2440'); [box(c, x, 22, x + 22, 66, '#8af4ff', 3, 3) for x in (16, 50)]; [box(c, x, 84, x + 4, 108, '#ffd86a', 1, 2) for x in (36, 48)]; box(c, 26, -4, 62, 6, '#5affd0', 2, 3)
@D('n_plant', 60, 112)
def _(c):
    [c.fill(ell(x, y, 17, 7.4, r), k, depth=4) for x, y, r, k in ((14, 56, 35, '#2f7a44'), (46, 56, -35, '#2f7a44'), (12, 34, 52, '#3f9a4c'), (48, 34, -52, '#3f9a4c'), (30, 50, 90, '#3f8f44'), (18, 18, 66, '#58b050'), (42, 18, -66, '#58b050'), (30, 20, 90, '#6cc85e'))]
    [c.fill(ell(x, y, 3.6), '#ff9ad0', depth=2) for x, y in ((14, 24), (44, 30), (30, 8))]; c.fill([(10, 74), (50, 74), (44, 110), (16, 110)], '#d0683c', depth=8); box(c, 6, 68, 54, 80, '#e88a58', 3, 4); [c.seg(x, 92, x + 5, 92, '#f4e6c8') for x in (18, 27, 36)]
@D('n_chandelier', 58, 92)
def _(c):
    c.fill(rrect(28, 0, 30, 50), '#c8d4e6', shade='flat', line=False); box(c, 6, 46, 52, 54, '#aab6cc', 3, 3)
    [c.fill([(x - 5, 54), (x + 5, 54), (x + 3, 54 + h * .7), (x, 54 + h), (x - 3, 54 + h * .7)], '#bfe8ff', depth=4, span=1.2) for x, h in ((11, 20), (47, 20), (20, 28), (38, 28), (29, 37))]
@D('n_aquarium', 112, 116)
def _(c):
    box(c, 6, 84, 106, 115, WOOD, 3, 6); [box(c, x, 92, x + 40, 110, '#c08450', 2, 3) for x in (12, 60)]; box(c, 1, 2, 111, 88, '#5c667e', 5, 5); g = rrect(7, 9, 105, 82, 3); c.fill(g, '#2a7ad8', shade='v'); c.fill(rrect(7, 9, 105, 14), '#8ad8ff', shade='flat', line=False); c.fill(smooth([(6, 84), (6, 74), (30, 70), (60, 76), (90, 70), (106, 74), (106, 84)]), '#e8c07a', depth=4, clip=g)
    for x, h, k in ((20, 34, '#3fae6a'), (28, 22, '#5fce7a'), (92, 40, '#3fae6a')): c.fill([limb([(x, 76), (x + 4, 76 - h * .5), (x - 1, 76 - h)], 5, 3)], k, depth=2, clip=g)
    for x, y, k, f in ((46, 32, '#ff9a3a', 1), (76, 46, '#ff6a8a', -1), (52, 58, '#ffd84a', 1), (82, 26, '#f4f0ff', -1)): c.fill([(x - f * 5, y), (x - f * 13, y - 5), (x - f * 13, y + 5)], k, depth=2); c.fill(ell(x, y, 8, 5), k, depth=3); c.dot(x + f * 4, y - 1, '#1c1830')
    [c.dot(x, y, '#ffffff') for x, y in ((38, 22), (40, 44), (68, 20), (64, 34))]
@D('n_mural', 264, 46)
def _(c):
    box(c, 0, 0, 264, 46, '#c89058', 3, 4); g = rrect(5, 5, 259, 41, 1); c.fill(g, '#26327a', shade='v'); [c.dot(8 + (i * 47) % 250, 7 + (i * 29) % 32, '#d8e4ff') for i in range(40)]
    P = [(24, 30), (44, 14), (66, 24), (90, 12), (108, 30)]; c.path(P, '#7a9af0'); [c.fill(ell(x, y, 2.6), '#fff2a0', depth=1, line=False) for x, y in P]; c.fill(ell(150, 23, 14), '#d8603a', depth=8, clip=g); c.fill(ell(192, 18, 6), '#e8d8c8', depth=4); c.fill(ell(228, 24, 10), '#4a9ae0', depth=6, clip=g); c.fill(ell(226, 22, 4, 3), '#6ad07a', depth=2, line=False)
@D('n_stage', 248, 30)
def _(c): c.fill([(12, 2), (236, 2), (246, 14), (2, 14)], '#7a5ab8', shade='v'); box(c, 1, 12, 247, 29, '#4a3478', 2, 5); [c.fill(ell(x, 21, 3), '#ffe08a', depth=2, span=1.2) for x in range(12, 244, 16)]
@D('n_jukebox', 62, 98)
def _(c): c.k *= 1.46; c.ox = 1; c.oy = 0; OBJ['jukebox'][0](c)
def nheater(on):
    def f(c):
        c.fill(rrect(33, 6, 49, 60), '#6a7288', shade='cyl'); [c.fill(rrect(30, y, 52, y + 5, 1), '#8f9ab4', shade='cyl') for y in (4, 28)]; k, oy = c.k, c.oy; c.k = k * 1.5; c.oy = oy + 46 * k; OBJ['heater_on' if on else 'heater_off'][0](c); c.k, c.oy = k, oy
    return f
R['n_heater_on'] = (nheater(1), 82, 156, False); R['n_heater_off'] = (nheater(0), 82, 156, False)
@D('n_candle', 14, 22)
def _(c): c.fill(ell(7, 19, 6, 2.4), '#c8a040', depth=2); c.fill(rrect(4, 5, 10, 19, 1), '#f8eed8', shade='cyl')
# 會重複貼滿的
def tile(w, h, fn): c = Px(w, h); fn(c); return c.image(False)
def flat(c, x0, y0, x1, y1, k): c.fill(rrect(x0, y0, x1, y1), k, shade='flat', line=False, ao=False)
def counter(c):
    flat(c, -2, -2, 98, 60, '#8f9ab4'); flat(c, -2, -2, 98, 6, '#d4dcea'); flat(c, -2, 6, 98, 10, RD); flat(c, -2, 10, 98, 12, '#7a2430'); flat(c, -2, 44, 98, 60, '#4a5270')
    for x in range(0, 96, 12): flat(c, x, 12, x + 2, 44, '#6a7490'); flat(c, x + 2, 12, x + 4, 44, '#b4bed2')
def ctop(c): flat(c, -2, -2, 98, 60, '#d8dee8'); flat(c, -2, -2, 98, 4, '#f4f6fb'); flat(c, -2, 44, 98, 60, '#a4aec4'); flat(c, 46, 4, 48, 44, '#bcc6d8'); [flat(c, x, y, x + 2, y + 2, k) for x, y, k in ((10, 14, '#eef2f8'), (28, 30, '#c0c8d8'), (66, 12, '#c0c8d8'), (84, 34, '#eef2f8'), (74, 24, '#eef2f8'), (18, 38, '#c0c8d8'))]
def wains(c): flat(c, -2, -2, 50, 50, '#a83a38'); flat(c, -2, -2, 50, 4, '#e0685a'); flat(c, -2, 4, 50, 6, '#5c1c28'); flat(c, 0, 6, 2, 38, '#7a2430'); flat(c, 2, 6, 4, 38, '#c8504a'); flat(c, 8, 12, 42, 32, '#96302f'); flat(c, 8, 12, 42, 14, '#6a1e28'); flat(c, 8, 30, 42, 32, '#c8504a'); flat(c, -2, 38, 50, 50, '#4a1c28')
def passtop(c):
    flat(c, 0, 0, 216, 44, '#5a8ab4'); flat(c, 2, 2, 214, 42, '#a8dcf4'); flat(c, 6, 6, 210, 38, '#7ac0e4')
    for i in range(3): x = 40 + i * 62; [flat(c, a, b, a + w, b + h, '#d8f6ff') for a, b, w, h in ((x - 20, 10, 40, 2), (x - 20, 32, 40, 2), (x - 20, 10, 2, 24), (x + 18, 10, 2, 24))]
def board(c): box(c, 0, 0, 68, 34, '#d8a868', 3, 4); [c.seg(6, y, 60, y, '#b8803c') for y in (10, 18, 26)]; c.fill([(14, 20), (34, 12), (40, 16), (18, 26)], '#d8e2f0', depth=2); c.fill([limb([(38, 14), (52, 9)], 5)], '#5a3428', depth=2)
def pearl(c): flat(c, 0, 0, 154, 48, '#7a5ab8'); flat(c, 2, 2, 152, 46, '#c8a8f4'); [c.fill(ell(12 + (i * 37) % 134, 8 + (i * 17) % 34, 3), '#f4e8ff', depth=2, line=False) for i in range(16)]
def build():
    for n, (fn, w, h, _) in R.items(): c = Px(w, h, pad=True); fn(c); art(c.image(), n)
    for n, o in (('s_rock_a', 'boulder'), ('s_rock_b', 'view_rock'), ('s_flag', 'mars_flag'), ('s_probe', 'probe_0'), ('s_rover', 'rover')): fn, w, h, _ = OBJ[o]; c = Px(w, h, pad=True); fn(c); art(c.image(), n)      # v0.82 地表的石頭、山頂的旗子、以前的探測器
    art(net(), 'd_net'); art(plain(), 'd_plain')
    for n, w, h, fn in (('n_counter', 96, 56, counter), ('n_ctop', 96, 50, ctop), ('n_wains', 48, 44, wains), ('n_pass', 212, 44, passtop), ('n_board', 68, 34, board), ('n_pearl', 154, 48, pearl)): art(tile(w, h, fn), n)
if __name__ == '__main__': build()
