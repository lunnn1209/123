"""對話頭像（96×96）。"""
from px import *
from people import SK
def back(c, a, b):
    c.fill(rrect(0, 0, 96, 96), a, shade='flat', line=False)
    for i in range(6): c.fill([(-10 + i * 24, 96), (6 + i * 24, 96), (46 + i * 24, 0), (30 + i * 24, 0)], b, shade='flat', line=False, ao=False)
def eyes(c, cy, dx, iris, skin, lash='#2a1820', r=6.4, brow=None, by=0, lid=0):
    for sx in (-1, 1):
        x = 48 + sx * dx; e = ell(x, cy, r * .86, r); c.fill(e, '#ffffff', shade='flat', line=False)
        c.fill(ell(x + .3, cy + .8, r * .62, r * .8), iris, depth=4, clip=e, line=False, bias=-.6); c.fill(ell(x + .3, cy + 1, r * .32, r * .46), '#1a1020', shade='flat', clip=e, line=False)
        c.fill(ell(x - 1.6, cy - 2.4, 1.7), '#ffffff', shade='flat', line=False); c.dot(x + 2, cy + 3.4, '#ffffff')
        u = smooth([(x - r - .6, cy - r * .35 + lid), (x - r * .5, cy - r + lid), (x + r * .5, cy - r + lid), (x + r + .6, cy - r * .35 + lid)], False, 6); c.fill([limb(u, 2, 2, False)], lash, shade='flat', line=False)
        if brow: c.fill([limb([(x - r - (1 if sx < 0 else -1), cy - r * 1.75 + (by if sx > 0 else 0) - (by if sx < 0 else 0) * 0), (x, cy - r * 2 - .4), (x + r + (1 if sx > 0 else -1), cy - r * 1.75)], 2.6, 2.2)], brow, shade='flat', line=False)
def p_lia():
    c = Px(96, 96); back(c, '#2c4470', '#345084'); H = '#6b3f2c'; U = '#2f4f8f'; s = SK['tan']
    c.fill(smooth([(18, 46), (24, 16), (48, 6), (72, 16), (78, 46), (80, 78), (66, 86), (30, 86), (16, 78)]), H, depth=18)
    c.fill(smooth([(6, 99), (12, 82), (32, 74), (64, 74), (84, 82), (90, 99)]), U, depth=12); c.fill(rrect(39, 62, 57, 80, 5), s, depth=7, bias=-.8)
    c.fill([(33, 75), (40, 72), (48, 84), (56, 72), (63, 75), (52, 99), (44, 99)], '#f4f0e8', depth=4); c.fill([(45, 83), (51, 83), (53, 99), (43, 99)], '#c8453c', depth=3)
    for sx in (-1, 1): c.fill(smooth([(48 + sx * 22, 79), (48 + sx * 38, 84), (48 + sx * 38, 89), (48 + sx * 22, 85)]), '#f2c14e', depth=3); c.fill(ell(48 + sx * 25, 47, 4, 6), s, depth=3)
    c.fill(smooth([(25, 42), (28, 22), (48, 14), (68, 22), (71, 42), (65, 60), (48, 71), (31, 60)]), s, depth=20, gain=.55)
    eyes(c, 46, 11.5, '#6a4a2a', s, brow='#4a2a20'); c.path(smooth([(48, 51), (50, 55), (47, 56)], False, 5), mix(s, '#7a3020', .5)); c.fill([limb(smooth([(42, 60.6), (48, 63.6), (54, 60.6)], False, 6), 1.7, 1.7, False)], '#a8443e', shade='flat', line=False, ao=False)
    for sx in (-1, 1): c.fill(ell(48 + sx * 17, 55, 4, 2), mix(s, '#f0705a', .45), shade='flat', line=False)
    c.fill(smooth([(20, 50), (21, 24), (36, 9), (58, 8), (74, 22), (76, 50), (71, 36), (62, 27), (50, 24), (40, 30), (30, 31), (26, 40)]), H, depth=11)
    c.path(smooth([(34, 17), (44, 12), (56, 13)], False, 6), '#b07850'); c.path(smooth([(33, 19), (44, 14), (57, 15)], False, 6), '#b07850')
    return c.image(False)
def p_kettle():
    c = Px(96, 96); back(c, '#7a3f34', '#8a4a3c'); M = '#c3cee2'
    c.fill(smooth([(4, 99), (10, 80), (86, 80), (92, 99)]), M, depth=12); c.fill([(26, 80), (70, 80), (74, 99), (22, 99)], '#f4f0e6', depth=5); c.fill(rrect(12, 74, 84, 82, 4), '#9fadc8', depth=4)
    for sx in (-1, 1): c.fill(rrect(48 + sx * 37 - 6, 34, 48 + sx * 37 + 6, 60, 5), '#7d8bab', depth=5); c.fill(ell(48 + sx * 40, 47, 3.4, 7), '#f08a4c', depth=3)
    c.fill(rrect(13, 16, 83, 76, 23), M, depth=22); c.fill(rrect(21, 27, 75, 67, 15), '#1a2240', depth=5, hi=3)
    c.fill([(28, 30), (42, 30), (30, 62), (24, 56), (24, 38)], '#2b3660', shade='flat', line=False)
    for x in (36, 60):
        c.flat(ell(x, 45, 6.4, 8.6), '#2ab8d8'); c.flat(ell(x, 45, 5, 7.2), '#7af4ff'); c.flat(ell(x - 1.8, 41.6, 1.8, 2.4), '#ffffff')
    c.fill([limb([(42, 57), (48, 60.4), (54, 57)], 2.4)], '#7af4ff', shade='flat', line=False)
    for x in (28, 68): c.flat(ell(x, 56, 3.4, 2), '#ff9ab0')
    c.fill(rrect(30, 11, 66, 19, 4), '#9fadc8', depth=4); c.fill(rrect(46, 5, 50, 13), '#7d8bab', depth=2); c.fill(ell(48, 5.5, 5), '#ff7a4a', depth=5)
    for x, y in ((18, 30), (78, 30), (18, 64), (78, 64)): c.fill(ell(x, y, 1.6), '#7d8bab', depth=1.5)
    return c.image(False)
def p_folk(body='#7fd060', cloak='#6a4a9a', tip='#d8ffb0', trim='#f2c14e', bg=('#2a4a3c', '#315646'), old=False):
    c = Px(96, 96); back(c, *bg)
    c.fill(smooth([(4, 99), (10, 80), (30, 70), (66, 70), (86, 80), (92, 99)]), cloak, depth=13); c.fill(rrect(40, 62, 56, 80, 5), body, depth=7, bias=-1); c.fill(smooth([(22, 74), (48, 82), (74, 74), (70, 86), (48, 94), (26, 86)]), cloak, depth=6, bias=.6); c.fill(ell(48, 88, 4.6), trim, depth=4)
    for x, y, l, h, w in ((23, 30, -11, 18, 10), (34, 20, -5, 18, 11), (47, 17, 1, 15, 12), (60, 20, 6, 18, 11), (72, 31, 11, 17, 9.5)):
        c.fill([(x - w / 2, y + 4), (x - w / 2 + l * .55, y - h * .55), (x + l, y - h), (x + w / 2 + l * .6, y - h * .5), (x + w / 2, y + 6)], tip, depth=5); c.seg(x + l * .2, y, x + l * .85, y - h * .75, '#ffffff'); c.seg(x + l * .2 + 1, y, x + l * .85 + 1, y - h * .7, '#ffffff')
    c.fill(smooth([(18, 42), (23, 24), (48, 14), (73, 24), (78, 42), (69, 61), (48, 74), (27, 61)]), body, depth=22, gain=.75)
    for sx in (-1, 1):
        x = 48 + sx * 13.5; e = ell(x, 45, 8.6, 11.4, sx * 16); c.fill(e, '#1f1838', depth=5, line=True); c.fill(ell(x + 1, 52, 5, 3.6), '#6a56c8', shade='flat', clip=e, line=False); c.fill(ell(x + 1.4, 53, 3, 1.8), '#b0a0ff', shade='flat', clip=e, line=False)
        c.fill(ell(x - 3, 39, 2.9, 3.3), '#ffffff', shade='flat', line=False); c.dot(x + 3, 42, '#ffffff'); c.dot(x + 4, 42, '#ffffff'); c.dot(x + 3, 43, '#ffffff')
    k = mix(body, INK, .55); c.path(smooth([(41, 63), (48, 66), (55, 63)], False, 6), k); c.path(smooth([(42, 64), (48, 67), (54, 64)], False, 6), k); c.dot(46, 58, k); c.dot(50, 58, k)
    for x, y in ((30, 57), (28, 54), (66, 57), (68, 54), (33, 60)): c.fill(ell(x, y, 1.4), tip, shade='flat', line=False)
    return c.image(False)
def p_miner():
    c = Px(96, 96); back(c, '#3c3440', '#463d4a'); O = '#e07a2c'
    c.fill(smooth([(0, 99), (4, 76), (24, 66), (72, 66), (92, 76), (96, 99)]), O, depth=15); c.fill(rrect(32, 76, 64, 99, 5), '#4a4658', depth=5); c.fill(ell(48, 88, 6), '#ffd24a', depth=5)
    for sx in (-1, 1): c.fill(ell(48 + sx * 38, 80, 13, 12), O, depth=10, bias=.4); c.fill(ell(48 + sx * 31, 42, 6, 10), '#4a4658', depth=5)
    c.fill(smooth([(18, 46), (20, 22), (36, 8), (60, 8), (76, 22), (78, 46), (72, 66), (48, 74), (24, 66)]), O, depth=20)
    v = smooth([(25, 40), (30, 30), (66, 30), (71, 40), (67, 54), (48, 59), (29, 54)]); c.fill(v, '#3a3040', depth=3); v2 = smooth([(28, 40), (32, 33), (64, 33), (68, 40), (64.5, 51), (48, 55.6), (31.5, 51)]); c.fill(v2, '#ffc23a', depth=9, span=1.2)
    c.fill([(34, 33), (43, 33), (35, 52), (30, 48)], '#fff2b0', shade='flat', clip=v2, line=False)
    for sx in (-1, 1): c.fill(ell(48 + sx * 8, 43, 2.6, 3.6), '#5a2a1c', shade='flat', line=False)
    c.fill(rrect(39, 57, 57, 70, 5), '#4a4658', depth=5)
    for x in (43, 48, 53): c.seg(x, 60, x, 66, '#1c1824')
    c.fill(ell(48, 15, 7, 5.6), '#4a4658', depth=4); c.fill(ell(48, 15, 4.8, 3.8), '#fff6c8', depth=4)
    for x, y in ((28, 24), (68, 24), (70, 60), (26, 60)): c.fill(ell(x, y, 1.7), '#ffc890', depth=1.5)
    return c.image(False)

# ================================================================ 其他人
def body(c, col, neck, w=1.):
    c.fill(smooth([(6, 99), (12, 82), (32, 74), (64, 74), (84, 82), (90, 99)]), col, depth=12); c.fill(rrect(39, 62, 57, 80, 5), neck, depth=7, bias=-.8)
def shirt(c, col='#f4f0e8', tie=None):
    c.fill([(33, 75), (40, 72), (48, 84), (56, 72), (63, 75), (52, 99), (44, 99)], col, depth=4)
    if tie: c.fill([(45, 83), (51, 83), (53, 99), (43, 99)], tie, depth=3)
def face(c, s, mouth='smile', nose=True, cheeks=True, ears=True, lip='#a8443e'):
    if ears:
        for sx in (-1, 1): c.fill(ell(48 + sx * 24, 47, 4, 6), s, depth=3)
    c.fill(smooth([(25, 42), (28, 22), (48, 14), (68, 22), (71, 42), (65, 60), (48, 71), (31, 60)]), s, depth=20, gain=.55)
    if nose: c.path(smooth([(48, 51), (50, 55), (47, 56)], False, 5), mix(s, '#7a3020', .5))
    if mouth == 'smile': c.fill([limb(smooth([(42, 60.6), (48, 63.6), (54, 60.6)], False, 6), 1.7, 1.7, False)], lip, shade='flat', line=False, ao=False)
    elif mouth == 'flat': c.fill([limb([(43, 61.6), (53, 61.6)], 1.7, 1.7, False)], lip, shade='flat', line=False, ao=False)
    elif mouth == 'grin': c.fill(smooth([(39.6, 59.4), (48, 60.6), (56.4, 59.4), (53, 65), (48, 66.6), (43, 65)]), '#7a2430', shade='flat', line=False, ao=False); c.fill(smooth([(40.4, 59.6), (48, 60.8), (55.6, 59.6), (54, 62.4), (48, 63), (42, 62.4)]), '#ffffff', shade='flat', line=False, ao=False)
    if cheeks:
        for sx in (-1, 1): c.fill(ell(48 + sx * 17, 55, 4, 2), mix(s, '#f0705a', .45), shade='flat', line=False)
def bangs(c, H, pts=None): c.fill(smooth(pts or [(20, 50), (21, 24), (36, 9), (58, 8), (74, 22), (76, 50), (71, 36), (62, 27), (50, 24), (40, 30), (30, 31), (26, 40)]), H, depth=11)
def short(c, H): bangs(c, H, [(21, 44), (21, 24), (34, 10), (56, 7), (73, 19), (75, 44), (70, 33), (62, 25), (48, 28), (34, 24), (27, 33)])
def rim(c, x, y, r, col, w=1.6):
    m = c.mask(ell(x, y, r, r * .94)) & ~c.mask(ell(x, y, r - w, (r - w) * .94)); c.fill(m, col, shade='flat', line=False, ao=False)
def glasses(c, col, y=46, dx=11.5, r=9): [rim(c, 48 + sx * dx, y, r, col) for sx in (-1, 1)]; c.seg(46, y - 1, 49, y - 1, col); c.seg(46, y, 49, y, col)
def p_ade():
    c = Px(96, 96); back(c, '#7a5224', '#8c602c'); s = SK['dark']; body(c, '#d8c8a8', s); shirt(c, '#efe4cc')
    for sx in (-1, 1): c.fill([(48 + sx * 17, 75), (48 + sx * 33, 80), (48 + sx * 36, 99), (48 + sx * 12, 99)], '#ff9a2c', depth=5); c.fill([(48 + sx * 22, 77), (48 + sx * 27, 78.6), (48 + sx * 27, 99), (48 + sx * 20, 99)], '#fff27a', depth=2, line=False)
    face(c, s, 'grin'); eyes(c, 46, 11.5, '#5a3420', s, brow='#22140e')
    c.fill(smooth([(20, 32), (22, 14), (36, 4), (60, 4), (74, 14), (76, 32), (48, 27)]), '#ffc22e', depth=16); c.fill(rrect(43, 2, 53, 22, 4), '#ffc22e', depth=4, bias=.5); c.fill(smooth([(14, 32), (30, 27), (48, 26), (66, 27), (82, 32), (66, 35), (48, 33.6), (30, 35)]), '#f0a81e', depth=4)
    c.fill(rrect(22, 17, 74, 23, 2), '#3a3040', shade='cyl')
    for sx in (-1, 1): c.fill(ell(48 + sx * 12, 19.6, 10, 7.6), '#5c667e', depth=4); c.fill(ell(48 + sx * 12, 19.6, 7.4, 5.4), '#4ac0ea', depth=5); c.fill(ell(48 + sx * 12 - 2, 17.4, 2.6, 1.6, -20), '#ffffff', shade='flat', line=False)
    return c.image(False)
def p_mira():
    c = Px(96, 96); back(c, '#24585a', '#2c686a'); s = SK['pale']; H = '#e0492c'
    c.fill(ell(66, 11, 13, 11), H, depth=10); c.path(smooth([(58, 12), (64, 6), (72, 8), (74, 14)], False, 5), '#ffa070'); body(c, '#f4f6fa', s); shirt(c, '#3aa88a')
    for sx in (-1, 1): c.fill([(48 + sx * 9, 73), (48 + sx * 17, 75), (48 + sx * 20, 88), (48 + sx * 5, 99), (48 + sx * 4, 90)], '#ffffff', depth=4)
    c.fill(rrect(66, 86, 80, 99, 2), '#e4e8f0', depth=2); c.fill(rrect(69, 82, 71.6, 91), '#e0483c', depth=1); c.fill(rrect(73.4, 82, 76, 91), '#3f72b8', depth=1)
    face(c, s); eyes(c, 46, 11.5, '#2f8a5a', s, brow='#a03420'); bangs(c, H, [(21, 48), (20, 24), (34, 9), (56, 7), (74, 20), (75, 48), (71, 33), (60, 24), (56, 32), (44, 24), (32, 33), (26, 38)]); c.path(smooth([(32, 18), (44, 12), (58, 13)], False, 6), '#ff9a6a'); glasses(c, '#3a2838')
    return c.image(False)
def p_gray(fake=False):
    c = Px(96, 96); back(c, '#4a3c58', '#564868'); s = SK['light']; body(c, '#3c3a4e', s); shirt(c, '#f4f4f8', '#c8353c')
    for sx in (-1, 1): c.fill([(48 + sx * 12, 73), (48 + sx * 22, 77), (48 + sx * 20, 90), (48 + sx * 4, 99), (48 + sx * 5, 92)], '#4a485e', depth=4)
    c.fill([(68, 90), (77, 87), (77, 91), (68, 94)], '#f4f4f8', depth=1)
    face(c, s, 'flat', cheeks=False); eyes(c, 46, 11.5, '#5a6a7a', s, brow='#9aa0b0', lid=1.4); c.path([(33, 57), (35, 61)], '#c89078'); c.path([(63, 57), (61, 61)], '#c89078')
    bangs(c, '#aab0c0', [(21, 46), (20, 24), (32, 9), (58, 7), (74, 20), (75, 46), (71, 33), (66, 22), (48, 20), (36, 24), (28, 28), (25, 36)]); c.path(smooth([(34, 13), (48, 10), (62, 14)], False, 6), '#e4e8f2'); c.path(smooth([(32, 17), (48, 14), (64, 18)], False, 6), '#e4e8f2')
    rim(c, 59.5, 46, 10, '#e8c060', 2); c.path(smooth([(69, 50), (72, 60), (70, 74), (66, 82)], False, 8), '#e8c060'); return c.image(False)
def p_victor():
    c = Px(96, 96); back(c, '#2a2438', '#362e46'); s = SK['light']; body(c, '#f0f0f4', s); shirt(c, '#ffffff'); c.fill([(24, 99), (28, 86), (68, 86), (72, 99)], '#262a3a', depth=5); c.fill(smooth([(38, 74), (48, 79), (58, 74), (56, 82), (48, 85), (40, 82)]), '#d8a03c', depth=3)
    face(c, s, 'smile', cheeks=False); eyes(c, 46, 11.5, '#4a3a8a', s, brow='#1c1824', lid=1.6); bangs(c, '#26243a', [(22, 46), (20, 22), (34, 8), (58, 6), (75, 20), (75, 46), (71, 32), (66, 22), (52, 19), (38, 18), (27, 28)])
    for d in (0, 3, 6): c.path(smooth([(30 + d, 18 + d * .3), (44 + d, 10 + d), (62 + d * .6, 13 + d)], False, 6), '#5a5a84')
    return c.image(False)
def p_you():
    c = Px(96, 96); back(c, '#2c3a5c', '#35466e'); W, O = '#eceff5', '#f08a3c'
    c.fill(smooth([(4, 99), (10, 80), (30, 72), (66, 72), (86, 80), (92, 99)]), W, depth=13); c.fill(rrect(33, 85, 63, 99, 3), '#8f9ab4', depth=3)
    for x, k in ((40, '#ff6a5a'), (48, '#ffd24a'), (56, '#7dffb0')): c.fill(ell(x, 92, 2.4), k, depth=2)
    c.fill(rrect(26, 66, 70, 78, 5), O, depth=5)
    for sx in (-1, 1): c.fill(ell(48 + sx * 37, 42, 6, 10), O, depth=5)
    c.fill(ell(48, 40, 38, 36), W, depth=30); c.fill(smooth([(17, 40), (22, 22), (48, 15), (74, 22), (79, 40), (71, 58), (48, 65), (25, 58)]), '#39405c', depth=4); v = smooth([(20, 40), (25, 25), (48, 18.4), (71, 25), (76, 40), (68.6, 55), (48, 61.6), (27.4, 55)]); c.fill(v, '#f0a030', depth=17, span=1.25)
    c.fill([(30, 26), (42, 22), (34, 50), (27, 44)], '#ffe8b0', shade='flat', clip=v, line=False, ao=False); c.fill([(46, 21), (50, 20.6), (41, 54), (37.6, 52)], '#ffd080', shade='flat', clip=v, line=False, ao=False); c.fill(rrect(36, 6, 60, 12, 2.4), O, depth=3); return c.image(False)
def p_elder(body_='#a8c4e0', cloak='#2f6a64', tip='#e8f8ff', bg=('#34385a', '#3e436a')):
    im = p_folk(body_, cloak, tip, bg=bg); c = Px(96, 96)
    c.fill(smooth([(30, 60), (40, 58.6), (48, 61), (56, 58.6), (66, 60), (62, 78), (52, 94), (48, 98), (44, 94), (34, 78)]), '#f2f6fa', depth=9)
    for x in (41, 48, 55): c.path(smooth([(x, 66), (x + (48 - x) * .2, 78), (x + (48 - x) * .5, 90)], False, 6), '#b8c8dc')
    for sx in (-1, 1): c.fill([limb(smooth([(48 + sx * 5, 31), (48 + sx * 14, 28), (48 + sx * 24, 33)], False, 5), 4, 2.4, False)], '#f2f6fa', depth=2)
    im.alpha_composite(c.image()); return im
def p_chef():
    c = Px(96, 96); back(c, '#6a2c2c', '#7c3634'); s = SK['tan']; body(c, '#e8553a', s); c.fill([(30, 75), (40, 72), (48, 80), (56, 72), (66, 75), (54, 88), (48, 94), (42, 88)], '#2f5a9a', depth=5)
    face(c, s, 'grin'); eyes(c, 46, 11.5, '#4a2a1a', s, brow='#2a1a16', by=2); c.fill(smooth([(31, 60), (38, 55.6), (48, 57.4), (58, 55.6), (65, 60), (58, 62), (48, 60.4), (38, 62)]), '#2a1a16', depth=3)
    for sx in (-1, 1): c.fill([limb([(48 + sx * 5.6, 35.4), (48 + sx * 19, 33)], 4.4, 3)], '#2a1a16', shade='flat', line=False)
    c.fill(smooth([(21, 44), (22, 28), (74, 28), (75, 44), (70, 32), (26, 32)]), '#3a2620', depth=4); c.fill([ell(28, 12, 15, 12), ell(48, 6, 17, 13), ell(68, 12, 15, 12), rrect(25, 10, 71, 28)], '#fbfaf6', depth=13); c.fill(rrect(22, 21, 74, 31, 3), '#ece8de', shade='cyl'); return c.image(False)
def p_farmer():
    c = Px(96, 96); back(c, '#3a5a34', '#456a3e'); s = SK['pale']; H = '#4a3024'
    for sx in (-1, 1): c.fill([limb([(48 + sx * 24, 50), (48 + sx * 29, 68), (48 + sx * 26, 90)], 11, 7)], H, depth=5); c.fill(ell(48 + sx * 27, 82, 5.6, 3.6), '#ffb0a0', depth=3)
    body(c, '#f6e6b8', s); c.fill([(30, 88), (66, 88), (70, 99), (26, 99)], '#5a7a4a', depth=4); [c.fill([limb([(48 + sx * 15, 90), (48 + sx * 19, 76)], 5)], '#5a7a4a', depth=2) for sx in (-1, 1)]
    face(c, s, 'smile'); eyes(c, 46, 11.5, '#4a7a3a', s, brow='#4a3024'); bangs(c, H, [(22, 50), (22, 26), (48, 16), (74, 26), (75, 50), (70, 34), (58, 36), (48, 28), (38, 36), (27, 34)])
    c.fill(ell(48, 23, 45, 8.6), '#e8c068', depth=6); c.fill(smooth([(24, 22), (28, 6), (48, 0), (68, 6), (72, 22), (48, 26)]), '#f0cc78', depth=13); c.fill(smooth([(25, 16), (48, 20), (71, 16), (72, 22), (48, 26.6), (24, 22)]), '#d85a4a', depth=3, line=False)
    for i in range(7): c.path([(10 + i * 12, 27), (13 + i * 12, 24)], '#b88a3c')
    c.fill(ell(65, 14, 4.4), '#fff6d8', depth=3); c.fill(ell(65, 14, 1.8), '#ffb03a', depth=1); return c.image(False)
def p_kid():
    c = Px(96, 96); back(c, '#2c5a7a', '#366a8e'); s = SK['light']; body(c, '#ffd24a', s); c.fill([(14, 88), (82, 88), (86, 95), (10, 95)], '#ffffff', shade='cyl', line=False)
    for sx in (-1, 1): c.fill([limb([(48 + sx * 20, 74), (48 + sx * 24, 99)], 8)], '#4a86c8', depth=4)
    face(c, s, 'grin'); eyes(c, 47, 12, '#5a3a20', s, brow='#6a3a22', r=7.4)
    for x, y in ((30, 53), (33, 56), (66, 53), (63, 56)): c.dot(x, y, '#c87858')
    c.fill(smooth([(21, 48), (22, 28), (74, 28), (75, 48), (69, 34), (58, 38), (46, 32), (34, 38), (27, 35)]), '#7a4428', depth=6); c.fill(smooth([(19, 30), (22, 11), (48, 2), (74, 11), (77, 30), (48, 25)]), '#2aa79a', depth=16); c.fill(smooth([(26, 27), (48, 23), (78, 25), (90, 32), (74, 34), (48, 31), (28, 32)]), '#1f8a86', depth=5); c.fill(ell(48, 14, 8), '#ffffff', depth=4); c.fill(star(48, 14, 5.4, 2.4), '#ffb03a', depth=2); return c.image(False)
def p_mechanic():
    c = Px(96, 96); back(c, '#5a3e2c', '#6a4a36'); s = SK['light']; H = '#5a3a2c'; c.fill([limb([(66, 20), (86, 26), (88, 52)], 13, 5)], H, depth=6); body(c, '#4f6a86', s); shirt(c, '#f0ece4')
    for sx in (-1, 1): c.fill([(48 + sx * 10, 73), (48 + sx * 20, 76), (48 + sx * 16, 90)], '#5f7c98', depth=3)
    c.fill(ell(27, 90, 5), '#e0483c', depth=3); face(c, s, 'flat'); eyes(c, 46, 11.5, '#3a6a8a', s, brow='#4a2e22', by=1); c.fill(ell(65, 57, 4, 1.6, -20), '#8a7a78', shade='flat', line=False, ao=False)
    short(c, H); c.fill(rrect(20, 16, 76, 24, 2), '#3a3440', shade='cyl')
    for sx in (-1, 1): c.fill(ell(48 + sx * 13, 19, 11, 8.6), '#c89a4a', depth=4); c.fill(ell(48 + sx * 13, 19, 8, 6), '#8ae0f0', depth=5); c.fill(ell(48 + sx * 13 - 2, 17, 2.8, 1.6, -20), '#ffffff', shade='flat', line=False)
    return c.image(False)
def p_officer():
    c = Px(96, 96); back(c, '#3a4458', '#465268'); s = SK['pale']; U = '#34508a'; body(c, U, s); shirt(c, '#f4f4f8', '#1f2a48'); [c.fill([(48 + sx * 10, 73), (48 + sx * 20, 76), (48 + sx * 17, 90), (48 + sx * 5, 97)], U, depth=3, bias=.6) for sx in (-1, 1)]
    for sx in (-1, 1): c.fill(smooth([(48 + sx * 23, 79), (48 + sx * 38, 84), (48 + sx * 38, 89), (48 + sx * 23, 85)]), '#f2c14e', depth=3)
    c.fill(rrect(62, 90, 76, 94, 1), '#e0483c', depth=1); face(c, s, 'flat', cheeks=False); eyes(c, 47, 11.5, '#3a3444', s, brow='#1c1820', lid=1.4); c.fill(smooth([(21, 46), (22, 26), (74, 26), (75, 46), (70, 34), (26, 34)]), '#26222e', depth=5)
    c.fill(smooth([(13, 20), (20, 6), (48, 0), (76, 6), (83, 20), (48, 22)]), U, depth=12); c.fill(rrect(21, 18, 75, 28, 2), '#263254', shade='cyl'); c.fill(smooth([(22, 27), (48, 25), (74, 27), (70, 33), (48, 36), (26, 33)]), '#1c1c28', depth=4); c.fill(star(48, 13, 7, 3), '#f2c14e', depth=3); return c.image(False)
def p_scientist():
    c = Px(96, 96); back(c, '#2a3c5c', '#34486c'); W, T = '#eef4f6', '#2fb8b0'; c.fill(smooth([(4, 99), (10, 80), (30, 72), (66, 72), (86, 80), (92, 99)]), W, depth=13); c.fill(rrect(42, 76, 54, 99), T, depth=4); c.fill(rrect(27, 67, 69, 78, 5), T, depth=5)
    c.fill(ell(48, 41, 37, 35), W, depth=28)
    for sx in (-1, 1): c.fill(ell(48 + sx * 37, 43, 6, 10), T, depth=5)
    c.fill(smooth([(18, 42), (23, 23), (48, 16), (73, 23), (78, 42), (69, 60), (48, 66), (27, 60)]), '#24424e', depth=4); v = smooth([(21, 42), (26, 26), (48, 19.4), (70, 26), (75, 42), (66.6, 57), (48, 62.6), (29.4, 57)]); c.fill(v, '#38c8c0', depth=16)
    for sx in (-1, 1): x = 48 + sx * 12; c.fill(ell(x, 42, 6.6, 8.6), '#eaffff', shade='flat', line=False, ao=False); c.fill(ell(x + 1, 43.4, 3.6, 5), '#14303a', shade='flat', line=False, ao=False); c.fill(ell(x - .6, 40.6, 1.6), '#ffffff', shade='flat', line=False, ao=False)
    c.fill([limb(smooth([(42, 54), (48, 57), (54, 54)], False, 6), 1.8, 1.8, False)], '#14403f', shade='flat', line=False, ao=False); c.fill([(28, 30), (38, 24), (31, 48), (26, 42)], '#d8ffff', shade='flat', clip=v, line=False, ao=False); c.fill(rrect(38, 7, 58, 12, 2), T, depth=3)
    c.fill(rrect(70, 78, 90, 99, 5), '#9ae8ff', depth=5); c.fill(smooth([(75, 97), (76, 86), (80, 82), (84, 88), (85, 97)]), '#5aff9a', depth=3, line=False); c.fill(rrect(72, 72, 88, 79, 2), '#8f9ab4', depth=3); return c.image(False)
def p_traveler():
    c = Px(96, 96); back(c, '#5a4a2c', '#6a5836'); s = SK['tan']; H = '#6a4228'; c.fill(rrect(8, 66, 88, 82, 7), '#c8a868', depth=7); body(c, '#8a5a36', s); face(c, s, 'smile'); eyes(c, 46, 11.5, '#5a7a3a', s, brow='#4a2e1e')
    c.fill(smooth([(30, 58), (38, 66), (48, 67), (58, 66), (66, 58), (62, 68), (48, 74), (34, 68)]), H, depth=4, line=False); c.fill(smooth([(26, 72), (48, 80), (70, 72), (74, 84), (48, 92), (22, 84)]), '#d8553c', depth=7); c.fill([(58, 84), (70, 82), (74, 99), (62, 99)], '#d8553c', depth=5); [c.seg(63 + i * 3, 94, 63 + i * 3, 99, '#ffb090') for i in range(3)]
    short(c, H); c.fill(smooth([(40, 10), (44, -2), (52, 3), (60, -3), (62, 10), (50, 14)]), H, depth=5, line=False); c.path(smooth([(34, 16), (46, 11), (58, 12)], False, 6), '#a87048'); return c.image(False)
def p_bot():
    c = Px(96, 96); back(c, '#7a4a24', '#8c582c'); W, O = '#f4f6fa', '#ff8a3c'
    for sx in (-1, 1): c.fill([limb([(48 + sx * 36, 70), (48 + sx * 43, 52), (48 + sx * 38, 28)], 6)], '#7d8bab', depth=3)
    c.fill(rrect(12, 32, 84, 104, 22), W, depth=20); c.fill(rrect(12.6, 86, 83.4, 94), O, shade='cyl', line=False); c.fill(rrect(21, 42, 75, 78, 12), '#1c2440', depth=5, hi=3)
    for x in (36, 60): c.fill([limb(smooth([(x - 7, 60), (x, 51), (x + 7, 60)], False, 6), 3.2, 3.2, False)], '#7af4ff', shade='flat', line=False)
    c.fill(smooth([(41, 65), (48, 66.6), (55, 65), (52, 71), (48, 72), (44, 71)]), '#7af4ff', shade='flat', line=False); [c.flat(ell(x, 67, 3.6, 2), '#ff9ab0') for x in (28, 68)]
    c.fill(ell(48, 27, 42, 6.6), '#c8d2e4', depth=5); c.fill(rrect(18, 8, 46, 25, 4), O, depth=6); c.fill(rrect(16, 4, 48, 12, 3), W, depth=4); c.fill(rrect(56, 8, 74, 25, 3), '#f4ead0', depth=5); c.fill(rrect(55, 5, 75, 10, 2), '#e0483c', depth=2); return c.image(False)
def p_deleg():
    c = Px(96, 96); back(c, '#3c4450', '#48525e'); s = SK['pale']; U = '#7c8294'; body(c, U, s); shirt(c, '#f4f4f8', '#34508a'); [c.fill([(48 + sx * 11, 73), (48 + sx * 21, 77), (48 + sx * 18, 90), (48 + sx * 5, 97)], U, depth=3, bias=.6) for sx in (-1, 1)]
    c.fill(ell(26, 90, 5.6), '#59b0f0', depth=4); c.fill(smooth([(23, 88), (26, 86), (28, 90), (25, 92)]), '#6ac86a', depth=1, line=False)
    for sx in (-1, 1): c.fill(smooth([(48 + sx * 24, 79), (48 + sx * 38, 84), (48 + sx * 38, 88), (48 + sx * 24, 84)]), '#e8c060', depth=3)
    face(c, s, 'smile', cheeks=False); eyes(c, 46, 11.5, '#4a6a8a', s, brow='#b8bcc8', lid=1); c.path([(32, 56), (35, 61)], '#d8a888'); c.path([(64, 56), (61, 61)], '#d8a888'); short(c, '#d4d8e2'); c.path(smooth([(32, 17), (46, 11), (60, 13)], False, 6), '#ffffff'); return c.image(False)
def build():
    for n, f in (('lia', p_lia), ('ade', p_ade), ('mira', p_mira), ('kettle', p_kettle), ('gray', p_gray), ('victor', p_victor), ('you', p_you), ('elder', p_elder)): art(f(), 'portrait_' + n)
    from people import FOLK
    P = lambda im, n: save(im, 'World', 'Portraits', n)
    for n, f in (('deleg', p_deleg), ('town_alien', p_folk), ('town_bot', p_bot), ('town_chef', p_chef), ('town_farmer', p_farmer), ('town_kid', p_kid), ('town_mechanic', p_mechanic), ('town_miner', p_miner), ('town_officer', p_officer), ('town_scientist', p_scientist), ('town_traveler', p_traveler)): P(f(), n)
    B = {'lulu': ('#5a2c44', '#6a3650'), 'mimi': ('#5a4a24', '#6a582e'), 'ayin': ('#33306a', '#3e3a7c'), 'hui': ('#34383c', '#3f4448'), 'guang': ('#24505c', '#2c606e'), 'stone': ('#34503c', '#3e5e48')}
    for n, bg in B.items(): f = {k: v for k, v in FOLK[n].items() if k != 'old'}; P(p_folk(bg=bg, **f), 'vil_' + n)
    f = FOLK['shi']; P(p_elder(f['body'], f['cloak'], f['tip'], ('#403a34', '#4c4640')), 'vil_shi')
if __name__ == '__main__': build()
