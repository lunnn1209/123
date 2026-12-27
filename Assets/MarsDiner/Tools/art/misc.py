"""任務道具、地底裝飾、餐館晚上的佈景、小遊戲、介面和標題。"""
from px import *
from props import box, mound, crystals, ring, screen, gear2, puff, drop, ST, DS, BL, WOOD, DW
import food as F, tiles as T, town, random
import numpy as np
Q = {}
def q(name, w, h):
    def d(fn): Q[name] = (fn, w * 3, h * 3); return fn
    return d
# ================================================================ 任務道具（畫布＝舊圖的 3 倍）
def bigrock(on):
    def f(c):
        c.fill(smooth([(3, 70), (6, 38), (22, 14), (48, 3), (68, 16), (80, 44), (81, 70)]), '#74646e', depth=20); [c.fill(smooth(p), '#8a7a84', depth=4) for p in ([(16, 34), (30, 18), (40, 22), (28, 40)], [(58, 18), (68, 28), (70, 44), (58, 40)], [(10, 52), (24, 48), (28, 62), (12, 66)])]
        if on: [c.fill(rrect(30 + i * 9, 30, 38 + i * 9, 58, 2), '#e0483c', shade='cyl') for i in range(3)]; box(c, 28, 40, 60, 46, BL, 1, 2); c.path(smooth([(43, 30), (48, 20), (56, 22), (60, 14)], False), '#ffe8b0'); c.fill(star(61, 13, 6, 2.6), '#ffd24a', depth=2)
        else: [c.fill([limb(p, 4, 4, False)], '#ffc83a', depth=2) for p in ([(32, 34), (52, 54)], [(52, 34), (32, 54)])]
    return f
q('q_bigrock', 28, 24)(bigrock(0)); q('q_bigrock_on', 28, 24)(bigrock(1))
def brace(ok):
    def f(c):
        k = '#e0a84a' if ok else '#8a6240'; [box(c, x, 8, x + 8, 60, k, 1, 3) for x in (6, 40)]; box(c, 1, 2, 53, 12, k, 1, 3); [box(c, x, 58, x + 16, 65, DS, 1, 2) for x in (1, 37)]
        if ok: [c.fill([limb([(27, 14), (x, 34)], 4, 4, False)], '#ffcf70', depth=2) for x in (13, 41)]; c.fill(ell(27, 7, 4.4), '#6af08a', depth=3)
        else: [c.fill([limb(p, 4, 4, False)], '#6a4830', depth=2) for p in ([(16, 60), (30, 34)], [(28, 60), (38, 44)])]; [c.fill(ell(x, y, 3), '#8a7a84', depth=2) for x, y in ((22, 60), (33, 62))]; c.fill(ell(27, 7, 4.4), '#ff5a4a', depth=3)
    return f
q('q_brace', 18, 22)(brace(0)); q('q_brace_ok', 18, 22)(brace(1))
@q('q_core', 18, 22)
def _(c): [c.fill([limb([(27, 26), (x, 64)], 4)], ST, depth=2) for x in (10, 27, 44)]; c.fill([limb([(27, 22), (27, 62)], 5)], DS, depth=2); box(c, 8, 12, 46, 18, ST, 2, 3); box(c, 17, 6, 37, 28, '#ffa83a', 3, 5); c.fill([(24, 60), (30, 60), (27, 65)], ST, depth=1); c.dot(33, 11, '#6af08a')
@q('q_core_ok', 18, 22)
def _(c):
    [c.fill(rrect(15, y, 39, y + h), k, shade='cyl') for y, h, k in ((6, 14, '#e8a878'), (20, 12, '#c8703c'), (32, 14, '#a85030'), (46, 14, '#d88a58'))]; c.fill(ell(27, 7, 12, 4), '#f4c8a0', depth=3); c.fill(smooth([(19, 32), (27, 26), (35, 33), (32, 42), (23, 43)]), '#2a1c28', depth=2); [c.dot(x, y, '#ffe8c8') for x, y in ((20, 14), (32, 17), (22, 50), (33, 54))]
@q('q_ear', 20, 24)
def _(c): c.fill(smooth([(3, 70), (6, 34), (16, 10), (26, 6), (38, 24), (42, 70)]), '#96704a', depth=11); c.fill([limb(smooth([(24, 18), (30, 34), (22, 48), (28, 66)], False), 4, 2.4, False)], '#2a1c18', depth=1); [c.fill([limb(smooth([(46 + i * 5, 22 - i * 4), (51 + i * 5, 36), (46 + i * 5, 50 + i * 4)], False), 2.6, 2.6, False)], '#ffe08a', depth=1) for i in (0, 1)]
@q('q_echo', 16, 18)
def _(c): crystals(c, 50, ((12, 6, 24, -3), (36, 6, 26, 3), (24, 10, 46, 0)), '#c87af0'); F.glint(c, (40, 10), (7, 16))
@q('q_echo_ok', 16, 18)
def _(c): c.fill([limb([(24, 26), (24, 16)], 3)], DS, depth=1); c.fill(ell(24, 10, 8), '#ff9ae0', depth=7, span=1.2); box(c, 6, 24, 42, 52, '#8f9ab4', 6, 6); screen(c, 11, 29, 37, 44, '#ff9ae0'); [c.dot(x, 48, k) for x, k in ((14, '#6af08a'), (19, '#ffc83a'))]
@q('q_ember', 18, 16)
def _(c): c.fill(smooth([(3, 44), (8, 22), (24, 5), (42, 16), (51, 44)]), '#5a2c34', depth=13); [c.fill([limb(p, 3, 2, False)], '#ffa03a', depth=1, line=False) for p in ([(26, 12), (24, 24), (14, 34)], [(24, 24), (36, 28), (42, 40)], [(24, 24), (26, 40)])]; [c.path(smooth([(x, 3), (x + 2, 0)], False), '#ffd86a') for x in (20, 30)]
def glyph(ok):
    def f(c):
        c.fill(rrect(2, 2, 64, 70, 3), '#847a78', depth=6); [c.dot(x, y, '#5a504e') for x, y in ((6, 40), (60, 20), (58, 62), (8, 12))]; k = '#4a3a34' if ok else '#ffd890'
        if ok: box(c, 10, 10, 56, 64, '#fff4dc', 1, 2)
        [c.fill(rrect(x, y, x + w, y + 3), k, shade='flat', line=False, ao=False) for x, y, w in ((17, 18, 13), (35, 18, 14), (17, 27, 13), (35, 27, 14), (17, 36, 13), (35, 36, 14))]; c.fill([limb(smooth([(22, 46), (33, 55), (44, 46)], False), 3, 3, False)], k, shade='flat', line=False, ao=False)
    return f
q('q_glyph', 22, 24)(glyph(0)); q('q_glyph_ok', 22, 24)(glyph(1))
@q('q_gpart', 18, 18)
def _(c): gear2(c, 27, 27, 25, 19, 8, '#e0a84a', 10); [c.dot(27 + 13 * math.cos(a), 27 + 13 * math.sin(a), '#6af0c8') for a in [i * math.pi / 4 for i in range(8)]]; c.fill([limb([(17, 14), (23, 9)], 3)], '#5aa86a', depth=1)
def hum(ok):
    def f(c):
        l = 0 if ok else 7; c.fill([(16, 69), (18, 26), (30 + l, 3), (42 + l * .6, 26), (42, 69)], '#a85af0' if ok else '#6a4498', depth=9, span=1.2); c.path([(27 + l * .8, 12), (25, 60)], '#f0d8ff'); c.path([(28 + l * .8, 12), (26, 60)], '#f0d8ff' if ok else '#9a78c8'); c.fill(smooth([(6, 70), (14, 60), (30, 64), (46, 60), (54, 70)]), '#3a3458', depth=3)
        if ok: [F.glint(c, p) for p in ((8, 16), (52, 24), (47, 48), (10, 44))]
        else: [c.fill([limb(smooth([(8 - i * 4 + 4, 14 + i * 3), (3 + i, 24), (8 - i * 4 + 4, 34 - i * 3)], False), 2, 2, False)], '#ff8a8a', depth=1) for i in (0, 1)]
    return f
q('q_hum', 20, 24)(hum(0)); q('q_hum_ok', 20, 24)(hum(1))
@q('q_icesample', 16, 18)
def _(c): crystals(c, 52, ((13, 9, 38, -1), (34, 11, 47, 2)), '#8adcfa')
def lamp(on):
    def f(c):
        box(c, 11, 34, 37, 58, '#6a7690', 3, 6); box(c, 5, 57, 43, 65, '#5c667e', 2, 4); box(c, 7, 30, 41, 37, '#7f8ba6', 2, 3); c.fill([(24, 4), (34, 18), (31, 31), (17, 31), (14, 18)], '#ffd86a' if on else '#7a86a4', depth=7, span=1.3 if on else .9)
        if on: c.fill([(24, 11), (29, 20), (24, 29), (19, 20)], '#fffbe0', shade='flat', line=False); [F.glint(c, p) for p in ((7, 10), (41, 12), (5, 26), (43, 27))]
    return f
q('q_lamp', 16, 22)(lamp(0)); q('q_lamp_on', 16, 22)(lamp(1))
@q('q_lavarock', 20, 17)
def _(c): c.fill(smooth([(3, 48), (6, 24), (20, 6), (40, 5), (55, 22), (57, 48)]), '#4a3c4c', depth=14); [c.fill([limb(p, 3.4, 2, False)], '#ff9a2c', depth=1, line=False) for p in ([(34, 12), (28, 24), (16, 30), (10, 42)], [(28, 24), (40, 32), (50, 28)], [(40, 32), (38, 46)])]; [c.fill(smooth(p), '#5e5060', depth=3) for p in ([(14, 18), (22, 11), (24, 19), (16, 24)], [(42, 12), (50, 22), (44, 24)])]
def wlight(on):
    def f(c): c.fill([limb([(27, 52), (27, 64)], 3)], ST, depth=1); c.fill([(27, 2), (44, 17), (10, 17)], '#ffd24a' if on else '#6a7690', depth=5); box(c, 12, 16, 42, 48, '#fff0a0' if on else '#3f5c78', 3, 9, span=1.2); c.fill(rrect(17, 21, 24, 42, 2), '#ffffff' if on else '#6a8aa8', shade='flat', line=False); box(c, 8, 46, 46, 54, '#8f9ab4', 2, 3)
    return f
q('q_light', 18, 22)(wlight(0)); q('q_light_ok', 18, 22)(wlight(1))
@q('q_rain', 24, 18)
def _(c): [box(c, x, 32, x + 8, 52, '#7a5c44', 1, 3) for x in (6, 34)]; box(c, 1, 23, 47, 34, '#b0886a', 3, 4); c.fill([(48, 32), (70, 32), (66, 53), (52, 53)], '#96745a', depth=4); c.fill(ell(59, 32, 11, 3.6), '#6ac8f4', depth=2); drop(c, (52, 14), (62, 8), (66, 20))
def reso(ok):
    def f(c):
        if ok: box(c, 6, 44, 42, 52, BL, 2, 3); box(c, 20, 30, 28, 46, ST, 1, 3); c.fill([limb([(24, 32), (12, 26), (12, 5)], 5, 5)], ST, depth=2); c.fill([limb([(24, 32), (36, 26), (36, 5)], 5, 5)], ST, depth=2); c.fill([(24, 6), (31, 15), (24, 25), (17, 15)], '#d08aff', depth=5, span=1.2)
        else: ring(c, 24, 38, 22, 12, 4, '#a87af0'); c.fill([(14, 48), (18, 22), (25, 3), (31, 20), (36, 48)], '#a85af0', depth=7, span=1.2); c.path([(24, 12), (22, 42)], '#f0d8ff')
    return f
q('q_reso', 16, 18)(reso(0)); q('q_reso_ok', 16, 18)(reso(1))
def rope(ok):
    def f(c):
        c.fill(smooth([(2, 70), (6, 48), (20, 38), (40, 38), (54, 50), (58, 70)]), '#75506e', depth=12); [c.dot(x, y, '#4a2c48') for x, y in ((14, 56), (46, 60), (24, 64), (38, 50))]
        if ok: c.fill([limb([(30, 8), (30, 52)], 7)], '#c8d2e4', depth=3); ring(c, 30, 10, 8, 8, 3, '#8f9ab4'); c.fill([limb(smooth([(3, 34), (18, 22), (30, 12), (44, 12), (58, 3)], False), 4, 4, False)], '#e8b878', depth=2)
        else: c.fill(ell(30, 48, 7, 6), '#2a1428', depth=2); c.fill([(27, 6), (33, 6), (33, 22), (40, 22), (30, 34), (20, 22), (27, 22)], '#ffd86a', depth=2)
    return f
q('q_rope', 20, 24)(rope(0)); q('q_rope_ok', 20, 24)(rope(1))
@q('q_sample', 12, 16)
def _(c): box(c, 11, 1, 25, 11, '#c89a64', 2, 3); box(c, 13, 9, 23, 18, '#d8f4fc', 1, 3); c.fill(rrect(4, 15, 32, 46, 8), '#d8f4fc', depth=8); c.fill(rrect(6, 25, 30, 44, 6), '#3ac0f0', depth=6, line=False); [c.fill(ell(x, y, 1.8), '#e4fbff', depth=1, line=False) for x, y in ((12, 34), (21, 30), (24, 38))]; c.seg(9, 20, 9, 36, '#ffffff')
@q('q_scout', 16, 17)
def _(c):
    """等人來救的勘測隊員（坐在地上揮手）。"""
    c.fill([limb([(22, 40), (38, 42), (44, 48)], 10, 7)], '#e4e6ec', depth=4); c.fill(ell(43, 47, 4.4, 3.6), '#3f72b8', depth=3); c.fill(rrect(10, 24, 32, 48, 6), '#e4e6ec', depth=7); c.fill(rrect(10, 38, 32, 41), '#3f72b8', shade='cyl', line=False); c.fill([limb([(29, 28), (38, 20), (41, 9)], 6.4)], '#e4e6ec', depth=3); c.fill(ell(41, 7, 4), '#3f72b8', depth=3)
    c.fill(ell(21, 15, 13.4, 12.6), '#e4e6ec', depth=11); c.fill(ell(22, 16, 9.6, 8.4), '#2c3450', depth=2); c.fill(ell(22, 16.6, 8.4, 7.4), '#e8b48a', depth=6, gain=.6); [(c.dot(x, 16, '#2a1c2c'), c.dot(x, 17, '#2a1c2c')) for x in (19, 26)]; c.seg(21, 21, 24, 21, '#8a3a3a'); c.fill(rrect(11, 3, 31, 6, 1), '#ff5a4a', depth=1)
@q('q_seedpod', 16, 14)
def _(c): c.fill(smooth([(3, 22), (10, 7), (26, 3), (40, 9), (45, 24), (34, 38), (14, 38)]), '#9ae4fc', depth=13); c.fill(smooth([(19, 26), (20, 16), (28, 13), (32, 22), (26, 31)]), '#3f6ae0', depth=5); F.herb(c, 28, 11, 5, -40, '#7ae08a'); c.fill([(11, 12), (19, 7), (14, 20), (9, 20)], '#ffffff', shade='flat', line=False)
@q('q_slab', 18, 13)
def _(c): c.fill([(3, 34), (7, 9), (18, 3), (47, 6), (51, 34)], '#c89864', depth=6); box(c, 2, 31, 52, 37, '#96683c', 1, 2); [c.fill([limb([(x, y), (x + 4, y + 3)], 2.4, 2.4, False)], '#5a3a24', depth=1, line=False) for x, y in ((12, 12), (20, 10), (28, 12), (38, 11), (14, 21), (23, 20), (32, 21), (41, 20))]
@q('q_small', 16, 18)
def _(c): [c.fill([(24 + sx * 9, 14), (24 + sx * 15, 1), (24 + sx * 18, 18)], '#5a3a98', depth=3) for sx in (-1, 1)]; c.fill(smooth([(4, 28), (9, 13), (24, 8), (39, 13), (44, 28), (38, 44), (30, 48), (24, 44), (17, 49), (9, 43)]), '#5a3a98', depth=15); [(c.fill(ell(24 + sx * 8, 26, 6, 7), '#ffffff', depth=4), c.fill(ell(24 + sx * 8, 28, 3, 4), '#1c1030', shade='flat', line=False), c.dot(24 + sx * 8 - 2, 25, '#ffffff')) for sx in (-1, 1)]; c.fill(ell(24, 37, 4, 2.6), '#ff9ac8', depth=2)
@q('q_spore', 18, 18)
def _(c): [c.fill([limb([(27 + 14 * math.cos(a), 27 + 14 * math.sin(a)), (27 + 23 * math.cos(a), 27 + 23 * math.sin(a))], 2.6)], '#7ae89a', depth=1) for a in [i * math.pi / 5 + .3 for i in range(10)]]; [c.fill(ell(27 + 23 * math.cos(a), 27 + 23 * math.sin(a), 2.6), '#d8ffb0', depth=2) for a in [i * math.pi / 5 + .3 for i in range(10)]]; c.fill(ell(27, 27, 18), '#7ae89a', depth=16); [(c.fill(ell(27 + sx * 6, 27, 2.4, 3), '#1c3a2a', shade='flat', line=False), c.dot(27 + sx * 6 - 1, 26, '#ffffff'), c.fill(ell(27 + sx * 11, 32, 2.6, 1.6), '#ff9ab0', shade='flat', line=False)) for sx in (-1, 1)]; c.path(smooth([(24, 32), (27, 34), (30, 32)], False, 4), '#1c3a2a')
@q('q_supply', 18, 15)
def _(c): box(c, 18, 1, 36, 11, DS, 3, 3); box(c, 2, 8, 52, 43, '#e8c868', 5, 7); [box(c, x, 8, x + 6, 43, DS, 1, 2) for x in (9, 39)]; c.fill(ell(27, 25, 9), '#fff8ec', depth=3); c.fill([(25, 19), (29, 19), (29, 23), (33, 23), (33, 27), (29, 27), (29, 31), (25, 31), (25, 27), (21, 27), (21, 23), (25, 23)], '#e0483c', depth=1)
@q('q_vein', 20, 18)
def _(c): c.fill(ell(30, 42, 27, 10), '#3a8ac8', depth=5); c.fill(ell(29, 41, 18, 5.6), '#8ad8f8', depth=3, line=False); [c.fill(smooth([(x, y - 7), (x + 5, y + 2), (x, y + 6), (x - 5, y + 2)]), '#6ac8f8', depth=4) for x, y in ((20, 20), (32, 11), (40, 24))]
@q('q_vein_ok', 16, 24)
def _(c): mound(c, 21, 64, 17, 5, '#7a5444'); c.fill([(20, 9), (44, 18), (20, 28)], '#4aa8f0', depth=4); box(c, 16, 4, 21, 64, '#c8d2e4', 1, 3); drop(c, (28, 18))
def vent(k):
    def f(c):
        H = c.H
        if k == 'b': [c.fill(smooth([(30 - w, y), (30 - w * .7, y - 11), (30, y - 14), (30 + w * .7, y - 11), (30 + w, y), (30, y + 5)]), q_, depth=7) for y, w, q_ in ((20, 26, '#c8a078'), (36, 21, '#d8ac7c'), (51, 17, '#e8b070'), (65, 13, '#f8b45a'), (76, 9, '#ffc85a'))]
        c.fill([(4, H - 2), (22, H - 24), (38, H - 24), (56, H - 2)], '#6a3428', depth=9); c.fill(ell(30, H - 23, 9, 4), '#ffb03a', depth=3, span=1.3)
        if k == 'ok': box(c, 14, H - 44, 46, H - 22, '#8f9ab4', 4, 5); screen(c, 19, H - 40, 41, H - 28, '#6af0a0'); c.fill([limb([(30, H - 44), (30, H - 54)], 3)], DS, depth=1); c.fill(ell(30, H - 57, 5), '#6af08a', depth=4)
        [c.dot(x, H - 8 + (x % 3), '#ff8a3a') for x in (16, 28, 41)]
    return f
q('q_vent', 20, 24)(vent('')); q('q_vent_ok', 20, 24)(vent('ok')); q('q_vent_b', 20, 34)(vent('b'))
def wind(ok):
    def f(c):
        c.fill([(28, 32 if ok else 24), (44, 32 if ok else 24), (50, 82), (22, 82)], '#7f8ba6', depth=8); c.fill(rrect(22, 60, 50, 65), '#ffc83a', shade='cyl', line=False, clip=[(28, 24), (44, 24), (50, 82), (22, 82)])
        if ok: [c.fill(smooth([(36, 26), (36 + 8 * math.cos(a - .5), 26 + 8 * math.sin(a - .5)), (36 + 25 * math.cos(a - .12), 26 + 25 * math.sin(a - .12)), (36 + 24 * math.cos(a + .12), 26 + 24 * math.sin(a + .12))]), '#e8fcf4', depth=3) for a in (-1.4, .69, 2.79)]; c.fill(ell(36, 26, 5), '#ffc83a', depth=4); [c.path(smooth(p, False), '#a8f4dc') for p in ([(6, 40), (4, 24), (14, 8)], [(66, 52), (70, 66), (56, 74)])]
        else: c.fill(ell(36, 23, 7, 5), '#ffc83a', depth=4); [c.fill(p, '#e8fcf4', depth=3) for p in ([(2, 70), (18, 66), (20, 80), (4, 82)], [(52, 74), (70, 70), (70, 82), (54, 83)])]
    return f
q('q_wind', 24, 28)(wind(0)); q('q_wind_ok', 24, 28)(wind(1))
@q('q_wing', 24, 16)
def _(c): c.fill(smooth([(3, 45), (8, 20), (28, 6), (62, 4), (69, 12), (56, 20), (54, 34), (44, 45)], True, 3), '#b8c4d8', depth=7); c.fill([(10, 25), (26, 23), (24, 37), (8, 39)], '#e0483c', depth=2); [c.path(p, '#7f8ba6') for p in ([(30, 8), (26, 43)], [(44, 7), (40, 43)])]; [c.dot(x, y, '#5c667e') for x, y in ((34, 14), (34, 36), (48, 14))]; c.path([(56, 24), (62, 28), (60, 36), (66, 40)], '#ffb04a')
@q('q_drone', 18, 12)
def _(c): c.fill(rrect(12, 11, 42, 30, 6), '#6a6472', depth=7); [(c.fill([limb([(27 + sx * 13, 16), (27 + sx * 20, 9)], 3)], '#5a5462', depth=1), c.fill(ell(27 + sx * 20, 6, 6, 2), '#8a8494', depth=1), c.fill(ell(27 + sx * 6, 19, 2.6), '#ff7a4a', depth=2)) for sx in (-1, 1)]; [c.fill([limb([(x, 29), (x - 2, 34)], 2)], '#5a5462', depth=1) for x in (17, 37)]; c.path([(20, 27), (25, 24), (31, 28)], '#2c2834')
def q_ancient(c): c.fill(ell(24, 24, 19, 18), '#f0b878', depth=5); ring(c, 24, 24, 14, 13, 2, '#a8683c', line=False); c.fill(star(24, 24, 8, 3, 4), '#8a4c2c', depth=1, line=False); [c.dot(x, y, '#8a4c2c') for x, y in ((18, 18), (30, 18), (18, 30), (30, 30))]; F.glint(c, (40, 8))      # 古老的火星餐館代幣
def q_relic(c): c.fill([(24, 4), (36, 14), (40, 32), (24, 44), (8, 32), (12, 14)], '#f0cc5a', depth=9); c.fill([(24, 14), (31, 24), (24, 35), (17, 24)], '#4ae0c0', depth=5, span=1.2); [c.dot(x, y, '#8a6420') for x, y in ((14, 18), (34, 18), (13, 30), (35, 30))]; F.glint(c, (41, 8), (7, 41))

# ================================================================ 裝備升級（商店）
def upg_bag(c): [c.fill([limb(smooth([(x, 14), (x + d, 34), (x, 56)], False), 6)], '#7a4a2c', depth=2) for x, d in ((13, -9), (51, 9))]; c.fill([limb(smooth([(24, 8), (26, 1), (38, 1), (40, 8)], False), 5)], '#7a4a2c', depth=2); box(c, 12, 8, 52, 62, '#b8723c', 10, 11); box(c, 10, 6, 54, 30, '#cc8648', 9, 8); box(c, 16, 38, 48, 58, '#cc8648', 5, 5); box(c, 16, 38, 48, 45, '#dc9a58', 3, 3); [(box(c, x, 24, x + 6, 44, '#7a4a2c', 1, 2), box(c, x - 1, 30, x + 7, 37, '#ffd86a', 1, 2)) for x in (20, 38)]; [c.fill(rrect(x, 32, x + 8, 54, 3), '#5ac8e8', depth=4) for x in (3, 53)]
def upg_drill(c): c.fill([limb([(20, 46), (14, 60)], 9)], '#4a5470', depth=4); c.fill([limb([(12, 48), (42, 22)], 19, 16)], '#aab6cc', depth=8); c.fill([limb([(16, 38), (32, 24)], 5)], '#5ae0f8', depth=3); c.fill([limb([(40, 24), (50, 15)], 12, 9)], '#5c667e', depth=4); c.fill([limb([(50, 15), (62, 4)], 7, 1.4)], '#7af4ff', depth=4, span=1.3); [c.fill([limb([(x, y), (x + 5, y + 6)], 3)], '#5c667e', depth=1) for x, y in ((37, 18), (31, 24))]; c.fill([limb([(26, 48), (34, 54), (42, 40)], 3)], '#5c667e', depth=1); c.fill(ell(17, 44, 4), '#ffc83a', depth=3)
def upg_suit(c): [c.fill(smooth([(32 + sx * 15, 12), (32 + sx * 28, 18), (32 + sx * 31, 32), (32 + sx * 20, 34)]), '#e4e8f2', depth=6) for sx in (-1, 1)]; [c.fill(rrect(32 + sx * 25 - 6, 27, 32 + sx * 25 + 6, 35, 2), '#5c667e', depth=3) for sx in (-1, 1)]; c.fill(smooth([(13, 12), (32, 8), (51, 12), (50, 40), (45, 59), (19, 59), (14, 40)]), '#ee7a30', depth=13); ring(c, 32, 10, 15, 7, 5, '#aab6cc'); c.fill(ell(32, 10, 10, 3.6), '#2c2436', depth=1); box(c, 20, 24, 44, 40, '#5c667e', 3, 4); screen(c, 23, 27, 41, 36, '#6af0a0'); c.fill(rrect(14, 45, 50, 50), '#4a3440', shade='cyl', line=False); box(c, 27, 43, 37, 52, '#ffc83a', 1, 3)
def upg_tank(c): [c.fill(rrect(x, 14, x + 21, 62, 10), k, depth=10) for x, k in ((8, '#d8e0ee'), (31, '#d8e0ee'))]; [c.fill(rrect(x, y, x + 21, y + 5), '#3f86d0', shade='cyl', line=False) for x in (8, 31) for y in (26, 48)]; [box(c, x, 6, x + 9, 15, '#8f9ab4', 2, 3) for x in (14, 37)]; c.fill([limb([(18, 8), (30, 3), (42, 8)], 4)], DS, depth=2); c.fill(ell(30, 8, 7), '#eef2f8', depth=4); c.path([(30, 8), (33, 4)], '#e0483c'); box(c, 5, 35, 55, 42, '#5c667e', 2, 3); c.fill(ell(30, 38.6, 4), '#ffc83a', depth=3)

# ================================================================ 地底裝飾
def deco_crystal(c): c.fill(smooth([(1, 64), (10, 54), (30, 57), (48, 53), (70, 57), (88, 53), (95, 64)]), '#3a2c6a', depth=5); crystals(c, 60, ((10, 5, 24, -4), (86, 5, 26, 4), (32, 6, 32, 5), (64, 6, 34, -4), (20, 8, 54, -2), (76, 8, 50, 3), (48, 6, 22, 0)), '#a878f4')
def deco_icicle(c):
    for x, w, h in ((8, 7, 36), (22, 9, 72), (36, 7, 40), (48, 6, 26), (60, 7, 46), (74, 9, 64), (88, 7, 34)): c.fill([(x - w, 6), (x + w, 6), (x + w * .35, h * .6), (x, h), (x - w * .35, h * .6)], '#7ac8ec', depth=w * .8, span=1.15); c.path([(x - w * .3, 10), (x - w * .1, h * .7)], '#f0fcff')
    c.fill(smooth([(0, 0), (96, 0), (96, 10), (84, 16), (70, 11), (54, 17), (40, 11), (26, 17), (12, 11), (0, 15)], True, 4), '#a8e0f4', depth=6)
def deco_kelp(c): [(c.fill([limb(smooth([(x, 47), (x + d, 34), (x - d, 22), (x + d * .6, h)], False), 7, 3, False)], k, depth=3), c.fill(ell(x + d * .6, h, 3), '#d8fff0', depth=2, span=1.3)) for x, d, h, k in ((9, 3, 12, '#2f9a8a'), (38, -3, 9, '#2f9a8a'), (17, -4, 5, '#3ac8a0'), (30, 4, 14, '#3ac8a0'), (24, 3, 3, '#5ae0b8'))]
def deco_lava(c): c.fill(smooth([(1, 34), (6, 16), (24, 6), (48, 3), (72, 6), (90, 16), (95, 34), (72, 44), (24, 44)]), '#5a3438', depth=9); [c.fill(smooth([(x - w, y + 4), (x - w * .6, y - 3), (x + w * .5, y - 4), (x + w, y + 3), (x, y + 6)]), '#6e4246', depth=4) for x, y, w in ((14, 16, 8), (34, 8, 9), (62, 8, 9), (82, 17, 8), (12, 32, 8), (84, 33, 8), (32, 40, 10), (62, 40, 10))]; c.fill(ell(48, 24, 35, 13), '#ff7a1c', depth=7, span=1.2); [c.fill(ell(x, y, r, r * .55), '#ffd24a', depth=3, line=False) for x, y, r in ((34, 22, 8), (58, 28, 9), (62, 18, 5), (44, 31, 4))]; [c.fill(ell(x, y, 2.6), '#fff2a0', depth=2) for x, y in ((38, 21), (55, 26), (68, 23))]
def deco_spore(c): [(c.fill(ell(x, y, r), '#8ae05a', depth=r * .95, span=1.15), [c.fill(ell(x + a * r, y + b * r, r * .16), '#d8ffa0', depth=2, line=False) for a, b in ((-.5, .3), (.1, -.5), (.5, .2), (0, .5), (-.3, -.3))]) for x, y, r in ((22, 58, 18), (70, 22, 19), (54, 70, 9))]; [c.fill(ell(x, y, 2.4), '#c8ff8a', depth=2) for x, y in ((6, 80), (30, 86), (44, 44), (86, 50), (70, 60), (10, 32), (40, 14), (80, 78))]
def shot(c): c.fill(ell(24, 24, 18), '#ff7a1c', depth=14, span=1.3); c.fill(ell(23, 22, 10), '#ffe06a', depth=8, line=False, span=1.2); c.fill(ell(22, 20, 4), '#fffbe0', shade='flat', line=False)
def heart(c, k='#ff6a9a'): c.fill(smooth([(24, 14), (31, 6), (41, 8), (44, 18), (37, 30), (24, 43), (11, 30), (4, 18), (7, 8), (17, 6)]), k, depth=12); c.fill(ell(14, 15, 4, 3, -40), '#ffe0ec', shade='flat', line=False)

# ================================================================ 天空和遠山
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.
def sky(w, h, stops, steps=14, px=2):
    """像素風的漸層：固定幾個顏色，交界用網點。"""
    W, H = -(-w // px), -(-h // px); y, x = np.mgrid[0:H, 0:W]; t = np.clip(y / max(1, H - 1) * (steps - 1) + BAYER[y % 4, x % 4] - .5, 0, steps - 1); k = np.floor(t + .001).astype(int); cols = []
    for i in range(steps):
        u = i / (steps - 1)
        for (a, ca), (b, cb) in zip(stops, stops[1:]):
            if a <= u <= b + 1e-9: cols.append(mix(ca, cb, (u - a) / max(1e-6, b - a))); break
    a = np.array(cols)[k].astype(np.uint8); return Image.fromarray(a).convert('RGBA').resize((W * px, H * px), 0).crop((0, 0, w, h))
def mesa(w, h, y0, hmax, col, seed, step=60, wrap=False, ground=True, cap=None, span=.7):
    """一排平頂山：有斜坡、一層一層的岩層、亮面和暗面。y0＝山腳。"""
    c = Px(w, h); r = random.Random(seed); x = -30; R = []
    if ground: c.fill(rrect(-4, y0, w + 4, h + 4), col, shade='flat', line=False)
    while x < w + 30:
        ww = r.randrange(step // 2, step * 2); hh = r.randrange(int(hmax * .3), hmax); s = r.randrange(5, 12); t = y0 - hh; ledge = hh * r.uniform(.3, .55); e = r.randrange(4, 12)
        p = [(x - e, y0 + 2), (x + 2, y0 - hh * .35), (x + s * .6, t + ledge), (x + s, t), (x + ww * .5, t - 2), (x + ww - s, t), (x + ww - s * .5, t + ledge), (x + ww - 2, y0 - hh * .35), (x + ww + e, y0 + 2)]; m = c.fill(p, col, depth=min(16, ww * .3), line=False, span=span, ao=False)
        for q_ in np.arange(t + 8, y0 - 4, r.randrange(9, 14)): c.shade(rrect(x - 20, q_, x + ww + 20, q_ + 2), -1, p)
        for _ in range(int(ww // 12)): a = x + s + r.random() * (ww - 2 * s); b = t + r.random() * hh * .5; c.shade([(a, b), (a + 2, b), (a + 3, b + r.randrange(8, 20)), (a + 1, b + 8)], -1, p)
        x += ww + r.randrange(-6, step // 2)
    return c.image(False)
def stars(im, n, ymax, seed=2, big_=True):
    d = im.load(); r = random.Random(seed)
    for i in range(n):
        x, y = r.randrange(2, im.width - 2), r.randrange(2, ymax); k = r.choice(((255, 255, 255), (200, 208, 255), (255, 232, 192))); d[x, y] = k + (255,)
        if big_ and i % 9 == 0: [d.__setitem__((x + a, y + b), tuple(v // 2 + 40 for v in k) + (255,)) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))]
    return im
def ground(w, h, y0, col, seed=1, n=200):
    c = Px(w, h); c.fill(rrect(-4, y0, w + 4, h + 4), col, shade='flat', line=False); r = random.Random(seed)
    for _ in range(n): x, y = r.randrange(w), r.randrange(int(y0) + 2, h); s = 2 + (y - y0) / 24; c.shade(ell(x, y, s * 2.4, max(.8, s * .5)), r.choice((-1, 1)))
    for _ in range(n // 12): x, y = r.randrange(w), r.randrange(int(y0) + 6, h - 2); s = 1.5 + (y - y0) / 40; c.fill(smooth([(x - s * 1.4, y), (x - s * .6, y - s), (x + s * .8, y - s * .8), (x + s * 1.5, y)]), mix(col, '#7a3a28', .5), depth=3)
    return c.image(False)
def sun(c, x, y, r, k='#fff6dc'): c.fill(ell(x, y, r), k, shade='flat', line=False); [c.fill(ell(x, y, r), k, shade='flat', line=False)]
DAY = [(0, '#c06a44'), (.45, '#e09a62'), (.8, '#f2c48a'), (1, '#f6d4a0')]
def scenery():
    # 下潛時地表後面的四層遠景（貼在很大的平面上，所以圖要夠大）
    im = sky(1200, 600, DAY, 16, 4); c = Px(1200, 600); ring(c, 780, 210, 34, 34, 2.4, '#ffe8c0', line=False); c.fill(ell(780, 210, 23), '#fff8e4', shade='flat', line=False); im.alpha_composite(c.image(False)); save(im, 'Art', 'sky_bg')
    for i, (k, y0, hm, st) in enumerate((('#d08a5e', 450, 150, 90), ('#b86c42', 498, 120, 100), ('#96492c', 546, 84, 110))): save(mesa(1200, 600, y0, hm, k, 21 + i * 6, st), 'Art', 'mesa_%d' % i)
    im = titlebg(False).crop((60, 0, 700, 360)); save(im, 'Art', 'canyon_bg')            # 探勘結束、建地選單的背景

# ================================================================ 餐館
def bottle(c, x, y, k, h=16, w=7): c.fill([(x - w * .2, y - h), (x + w * .2, y - h), (x + w * .2, y - h * .72), (x + w / 2, y - h * .58), (x + w / 2, y), (x - w / 2, y), (x - w / 2, y - h * .58), (x - w * .2, y - h * .72)], k, depth=3); c.seg(x - w * .25, y - h * .5, x - w * .25, y - 3, '#ffffff')
BOT = ('#5ab8f0', '#e8703c', '#6ad07a', '#ffc83a', '#d85a8a', '#a87af0')
def shelves(c): c.fill(rrect(-2, -2, 194, 88), '#2c3448', shade='flat', line=False); [c.seg(0, y, 191, y, '#262d40') for y in (20, 62)]; [(bottle(c, 9 + i * 13.4, 35, BOT[(i * 5) % 6], 17 + i * 3 % 7), None) for i in range(14)]; box(c, -3, 35, 195, 42, '#8a94ac', 1, 3); [c.fill([(x - 5, 66), (x + 5, 66), (x + 3.4, 77), (x - 3.4, 77)], k, depth=3) for x, k in [(10 + i * 14, ('#eef2f8', '#eef2f8', '#ffc83a', '#c8d2e4')[i % 4]) for i in range(10)]]; [c.fill(ell(166, 76 - i * 4, 12, 3), '#eef2f8', depth=2) for i in range(5)]; box(c, -3, 77, 195, 86, '#8a94ac', 1, 3)
def porthole(night=False):
    """舷窗：看出去是火星的峽谷。"""
    c = Px(134, 130); c.fill(rrect(1, 1, 133, 129, 22), '#8f9ab4', depth=8); c.fill(rrect(9, 9, 125, 121, 16), '#5c667e', depth=4); im = c.image(); v = sky(114, 110, [(0, '#0c1028'), (.55, '#2a2246'), (1, '#6a3a4a')] if night else DAY, 9, 2); night and stars(v, 26, 60, 3, False); v.alpha_composite(mesa(114, 110, 74, 46, '#5a3448' if night else '#c07a50', 5, 34)); v.alpha_composite(mesa(114, 110, 88, 30, '#40263a' if night else '#9a5230', 12, 40)); m = Px(114, 110); m.fill(rrect(0, 0, 114, 110, 13), '#ffffff', shade='flat'); a = np.array(v); a[..., 3] = np.array(m.image(False))[..., 3]; im.alpha_composite(Image.fromarray(a), (10, 10)); c = Px(134, 130); c.fill([(24, 13), (40, 13), (20, 50), (13, 50), (13, 32)], '#ffe8c8', shade='flat'); [c.fill(ell(x, y, 3), '#5c667e', depth=2) for x, y in ((67, 5), (67, 125), (5, 65), (129, 65))]; im.alpha_composite(c.image(False)); return im
def signframe(c): box(c, 1, 1, 297, 98, '#4a3a5c', 12, 6); box(c, 7, 7, 291, 92, '#1c1226', 9, 3); [c.fill(ell(x, y, 3), '#8f9ab4', depth=2) for x in (14, 284) for y in (14, 85)]
def signglow():
    c = Px(298, 99); k = lambda m, col: c.fill(m, col, shade='flat', line=False, ao=False); k(c.mask(rrect(10, 10, 288, 89, 9)) & ~c.mask(rrect(12.6, 12.6, 285.4, 86.4, 7)), '#ff6aa8'); k(c.mask(rrect(15.6, 15.6, 282.4, 83.4, 6)) & ~c.mask(rrect(16.8, 16.8, 281.2, 82.2, 5)), '#5ae8ff'); c.text(149, 40, '火星餐館', 33, '#ffcf5a'); c.text(149, 74, 'MARS DINER', 22, '#5ae8ff')
    [k(star(x, 41, 8, 3.4), '#ff6aa8') for x in (46, 252)]; return c.image(False)
def dinerbg():
    """餐館室內大圖：準備和打烊畫面的背景。"""
    im = Image.new('RGBA', (640, 360)); W = T.panel('#3a4460', 1, .15); W2 = T.panel('#343e58', 5, .15)
    for i in range(14):
        for j in range(4): im.alpha_composite(W if (i + j) % 2 else W2, (i * 48, j * 48 - 8))
    f = T.checker('#a84a3c', '#6a2e2c')
    for i in range(14):
        for j in range(5): im.alpha_composite(f, (i * 48, 176 + j * 48))
    p = porthole(True).resize((134, 130), 0); [im.alpha_composite(p.crop((0, 0, 134, 130)), (x, 26)) for x in (18, 160)]
    c = Px(640, 360); c.fill(rrect(-4, 0, 644, 12), '#ff7ab0', shade='hcyl'); c.fill(rrect(-4, 160, 644, 178), '#8a3a34', depth=5); s = Px(192, 86); shelves(s); im.alpha_composite(s.image(False), (438, 40)); g = Px(150, 50); g.fill(rrect(1, 1, 149, 49, 8), '#3a2436', depth=5); g.fill(rrect(6, 6, 144, 44, 5), '#1c1226', depth=2); g.text(75, 25, '火星餐館', 22, '#ffcf5a', '#a83a20', 1); im.alpha_composite(g.image(), (290, 26))
    [(c.fill([limb([(x, 0), (x, 22)], 2)], BL, depth=1), c.fill([(x - 14, 30), (x - 6, 20), (x + 6, 20), (x + 14, 30)], '#e0583c', depth=4), c.fill(ell(x, 31, 8, 3.6), '#ffe8a0', depth=3)) for x in (157, 455, 550)]
    for x in (70, 180, 290, 400, 510): box(c, x - 6, 172, x + 6, 210, '#8f9ab4', 2, 4); c.fill(ell(x, 212, 17, 5), DS, depth=3); c.fill(ell(x, 168, 26, 9), '#e04a42', depth=7); c.fill(ell(x, 165, 19, 5), '#f07060', depth=3, line=False)
    im.alpha_composite(c.image(False)); return im

# ================================================================ 小遊戲
def rune(i):
    c = Px(128, 128); P = (([(64, 14), (64, 116)], [(64, 82), (26, 112)], [(64, 82), (102, 112)], [(20, 34), (34, 62)], [(108, 34), (94, 62)]), ([(16, 42), (40, 58), (64, 42), (88, 34), (112, 46)], [(16, 84), (40, 100), (64, 84), (88, 76), (112, 88)]), ([(64, 114), (22, 74), (20, 44), (36, 28), (52, 32), (64, 48), (76, 32), (92, 28), (108, 44), (106, 74), (64, 114)],))[i]
    [c.fill([limb(p, 9, 9, False)], '#ffffff', shade='flat', line=False, ao=False) for p in P]; return c.image(False)
def ringimg(): c = Px(128, 128); c.fill(c.mask(ell(64, 64, 62)) & ~c.mask(ell(64, 64, 54)), '#ffffff', shade='flat', line=False); return c.image(False)
def sonar():
    c = Px(120, 120); c.fill(ell(60, 60, 59), '#3a8a74', depth=5); c.fill(ell(60, 60, 54), '#0e2c30', depth=8, span=.7); [c.fill(c.mask(ell(60, 60, r)) & ~c.mask(ell(60, 60, r - 1.2)), '#2f7a68', shade='flat', line=False, ao=False) for r in (18, 36, 52)]; c.seg(60, 8, 60, 112, '#2f7a68'); c.seg(8, 60, 112, 60, '#2f7a68'); [c.fill(ell(60 + 56 * math.cos(a), 60 + 56 * math.sin(a), 1.6), '#a8f4d8', depth=1) for a in [i * math.pi / 6 for i in range(12)]]; return c.image()
def blipdot():
    """釣魚聲納上的魚：一圈一圈的綠光。"""
    c = Px(40, 40); [c.fill(ell(20, 20, r), k, shade='flat', line=False) for r, k in ((19, '#1f6a4c'), (15, '#2fa06a'), (11, '#5fe090'), (6, '#d8ffe0'))]; a = np.array(c.image(False)); a[..., 3] = np.where(a[..., 3] > 0, np.where(a[..., 1] < 170, 150, 255), 0); return Image.fromarray(a.astype(np.uint8), 'RGBA')
def aim():
    """手把用的游標：黃色準星。"""
    c = Px(36, 36); c.fill(c.mask(ell(18, 18, 12)) & ~c.mask(ell(18, 18, 8.4)), '#ffd24a', shade='flat'); [c.fill(rrect(*q), '#ffd24a', shade='flat') for q in ((16, 1, 20, 9), (16, 27, 20, 35), (1, 16, 9, 20), (27, 16, 35, 20))]; c.fill(ell(18, 18, 2.4), '#ffffff', shade='flat'); return c.image()
def frost():
    W, H = 480, 270; w, h = W // 2, H // 2; y, x = np.mgrid[0:h, 0:w]; e = np.minimum.reduce([x, y * 1., w - 1 - x, h - 1 - y]); v = T.noise(5, 7, w, h) * 5 + T.noise(6, 2, w, h) * 2.4; t = np.clip(1.25 - (e + v) / 26., 0, 1); lv = np.floor(t * 5 + BAYER[y % 4, x % 4] * .9); o = np.zeros((h, w, 4), np.uint8); P = [(200, 228, 244, 0), (178, 212, 236, 70), (196, 226, 244, 120), (214, 238, 250, 170), (232, 247, 255, 215), (250, 254, 255, 245)]; o[:] = np.array(P)[np.clip(lv, 0, 5).astype(int)]
    im = Image.fromarray(o, 'RGBA').resize((W, H), 0); c = Px(W, H); r = random.Random(4)
    for cx, cy, sx, sy in ((0, 0, 1, 1), (W, 0, -1, 1), (0, H, 1, -1), (W, H, -1, -1)):
        for _ in range(6):
            a = r.uniform(.15, 1.4); L = r.uniform(40, 80); p = (cx + sx * L * math.cos(a), cy + sy * L * math.sin(a)); c.seg(cx, cy, *p, '#ffffff')
            for t in (.4, .6, .8): b = (cx + sx * L * t * math.cos(a), cy + sy * L * t * math.sin(a)); [c.seg(*b, b[0] + sx * 11 * math.cos(a + d), b[1] + sy * 11 * math.sin(a + d), '#ffffff') for d in (.8, -.8)]
    im.alpha_composite(c.image(False)); return im
def washdish(k, bowl):
    c = Px(144, 144); c.fill(ell(72, 72, 70), '#eef2fa', depth=9); c.fill(c.mask(ell(72, 72, 61)) & ~c.mask(ell(72, 72, 56)), k, depth=2, line=False)
    if bowl: c.fill(ell(72, 72, 50), '#d0daee', depth=16, bias=-.4); c.fill(ell(72, 76, 33), '#e8eef8', depth=8, line=False)
    else: c.fill(ell(72, 72, 45), '#ffffff', depth=5, bias=-.4); [c.fill(star(72 + 29 * math.cos(a), 72 + 29 * math.sin(a), 5, 2.4), k, depth=1, line=False) for a in [i * math.pi / 3 for i in range(6)]]
    c.fill([limb(smooth([(18, 56), (30, 30), (54, 16)], False), 6, 3, False)], '#ffffff', shade='flat', line=False, ao=False); return c.image()
def grime(c): c.fill(smooth([(3, 22), (8, 7), (22, 4), (40, 9), (46, 22), (38, 35), (18, 37)]), '#8a5a30', depth=8); [c.fill(ell(x, y, r, r * .7), k, depth=2, line=False) for x, y, r, k in ((16, 14, 6, '#6e4424'), (31, 20, 8, '#a87038'), (18, 28, 5, '#6e4424'), (36, 12, 3, '#6e4424'))]
def sponge(c): box(c, 1, 2, 51, 26, '#ffd44a', 6, 7); box(c, 1, 23, 51, 39, '#4ab07a', 5, 5); [c.fill(ell(x, y, r, r * .8), '#d8a02c', depth=1, line=False) for x, y, r in ((10, 9, 2.6), (22, 15, 2), (34, 8, 3), (43, 16, 2.2), (15, 18, 1.6))]; [c.fill(ell(x, y, r), '#f0fcff', depth=r) for x, y, r in ((6, 24, 4), (14, 27, 3), (42, 25, 4))]
def lampw(): c = Px(80, 80); c.fill(ell(40, 40, 38), '#ececec', depth=34); c.fill(ell(28, 25, 10, 6, -35), '#ffffff', shade='flat', line=False); return c.image()
def beepring(): c = Px(96, 96); c.fill(ell(48, 48, 47), '#7f8ba6', depth=6); c.fill(ell(48, 48, 41), '#141c30', depth=4); [c.fill(ell(48 + 44 * math.cos(a), 48 + 44 * math.sin(a), 2), '#c8d2e4', depth=1) for a in (.78, 2.36, 3.93, 5.5)]; return c.image()
def earth(c): c.fill(ell(24, 24, 19), '#3f8ae0', depth=18); [c.fill(smooth(p), '#5ac86a', depth=3, line=False) for p in ([(12, 16), (22, 9), (27, 15), (20, 23), (13, 22)], [(27, 25), (37, 22), (39, 30), (30, 37), (26, 32)])]; [c.path(smooth(p, False), '#ffffff') for p in ([(9, 28), (18, 31), (25, 29)], [(24, 12), (32, 13), (37, 17)])]; F.glint(c, (44, 7))
def station(c): [(c.fill(rrect(x, 17, x + 15, 31, 1), '#2f56a8', shade='v'), [c.seg(x + i, 18, x + i, 29, '#8ab4f0') for i in (5, 10)]) for x in (1, 32)]; c.seg(15, 24, 33, 24, '#c8d2e4'); box(c, 18, 14, 30, 34, '#e4e8f2', 3, 5); c.fill([limb([(24, 14), (24, 5)], 2)], DS, depth=1); c.fill(ell(24, 4, 3), '#ff5a4a', depth=2); c.fill(ell(24, 24, 3), '#5ae0f8', depth=2)
def unknown(c): [c.fill(ell(24, 24, r), k, shade='flat', line=False, ao=False) for r, k in ((22, '#5a2c4c'), (17, '#a8487c'), (12, '#f06aa4'), (7, '#ffb0d0'), (3, '#ffffff'))]
def mapimg(k):
    """三張藏寶圖（拼圖小遊戲用）。"""
    P, K, D = (('#cfe4ec', '#8ac4dc', '#2f5a72'), ('#f0d2a4', '#e07a34', '#7a3420'), ('#dccaec', '#a86ae0', '#4a2a78'))[k]; W, H = 480, 300; a = np.array(ramp(P, .35))[np.clip(np.round(3 + T.noise(k + 3, 12, W // 2, H // 2) * .5), 2, 4).astype(int)].astype(np.uint8); im = Image.fromarray(a).convert('RGBA').resize((W, H), 0); c = Px(W, H); L = lambda p, w=3: c.fill([limb(p, w, w, False)], D, shade='flat', line=False, ao=False); [L(p, 3) for p in ([(5, 5), (474, 5), (474, 294), (5, 294), (5, 5)], [(11, 11), (468, 11), (468, 288), (11, 288), (11, 11)])]
    def trail(p): s = smooth(p, False, 10); [c.fill(rrect(x - 3, y - 3, x + 3, y + 3, 1), D, shade='flat', line=False, ao=False) for x, y in s[::3]]
    r = random.Random(k)
    if k == 0:
        [c.fill([(x, 12), (x + 26, 12), (x + 13, 12 + h)], K, depth=5) for x, h in [(14 + i * 28, r.randrange(20, 52)) for i in range(16)]]; [c.fill([(x, 288), (x + 28, 288), (x + 14, 288 - h)], K, depth=5) for x, h in [(14 + i * 30, r.randrange(18, 46)) for i in range(15)]]; c.fill(ell(380, 206, 68, 34), '#5aa8d4', depth=8); [c.path(smooth([(340 + i * 22, 196 + j * 16), (350 + i * 22, 190 + j * 16), (360 + i * 22, 196 + j * 16)], False), '#e4f8ff') for i in range(3) for j in range(2)]; F.prawn(c, 382, 212, 12, '#8ae4f8'); trail([(66, 90), (110, 146), (190, 150), (290, 126), (290, 180), (230, 220), (200, 280)]); c.fill(ell(64, 78, 26, 20), '#e4eef4', depth=6); c.fill(ell(64, 78, 14, 10), D, depth=3); [c.fill(star(x, y, 13, 4, 6), D, shade='flat', line=False) for x, y in ((210, 72), (360, 92), (424, 128))]; [c.fill([limb([(100 + i * 19, 170), (100 + i * 19, 184)], 3)], D, shade='flat', line=False) for i in range(9)]
    if k == 1:
        c.fill(smooth([(12, 196), (100, 188), (200, 204), (330, 190), (468, 202), (468, 288), (12, 288)], True, 4), K, depth=8); c.fill([limb(smooth([(8, 240), (100, 226), (220, 256), (340, 230), (474, 250)], False), 16, 16, False)], '#f8c070', depth=5); [c.fill(p, '#c87a44', depth=8) for p in ([(20, 196), (42, 120), (70, 196)], [(64, 198), (88, 146), (112, 200)], [(356, 192), (384, 108), (416, 194)], [(400, 196), (430, 138), (460, 200)])]; trail([(190, 14), (160, 80), (160, 150), (250, 176), (330, 160), (330, 230), (310, 284)]); [(box(c, x, 116, x + 36, 146, '#fff0d8', 1, 4), c.fill([(x - 5, 118), (x + 18, 92), (x + 41, 118)], '#e0583c', depth=5), box(c, x + 13, 126, x + 23, 146, D, 1, 2)) for x in (180, 226, 272)]; [(c.fill(smooth([(x, 66), (x + 4, 48), (x + 10, 34), (x + 18, 48), (x + 26, 40), (x + 28, 66)]), '#ff8a3a', depth=5)) for x, y in ((50, 0), (316, 0), (406, 0))]
    if k == 2:
        [c.seg(240 + 70 * math.cos(a), 150 + 70 * math.sin(a), 240 + 210 * math.cos(a), 150 + 130 * math.sin(a), '#bfa4dc') for a in [i * math.pi / 14 for i in range(28)]]; c.fill(ell(240, 150, 70), K, depth=14); c.fill(ell(240, 150, 48), '#d0a0ff', depth=10); c.fill(ell(240, 150, 28), '#fff4ff', depth=10); [c.fill([limb([(240 + 92 * math.cos(a), 146 + 92 * math.sin(a)), (240 + 92 * math.cos(a), 158 + 92 * math.sin(a))], 4)], D, shade='flat', line=False) for a in [i * math.pi / 9 for i in range(18)]]; trail([(316, 14), (380, 50), (372, 110), (332, 130)]); [c.fill([(x, y), (x + 32, y), (x + 16, y + s * 36)], '#8a4ac8', depth=6) for x, y, s in ((20, 26, 1), (74, 22, 1), (428, 24, 1), (30, 280, -1), (70, 282, -1), (404, 280, -1), (440, 276, -1))]; [c.fill(ell(x, y, 5), '#fff4ff', depth=3) for x, y in ((60, 120), (76, 160), (44, 180), (118, 250), (360, 250), (430, 200))]
    im.alpha_composite(c.image(False)); return im

# ================================================================ 介面（大小和九宮格邊寬不變）
def A(a): return Image.fromarray(np.array(a, np.uint8), 'RGBA')
def C4(k, a=255): return tuple(int(v) for v in hx(k)) + (a,)
def frame(w, h, rows, fill, cut=1):
    """一圈一圈往內畫：rows＝[(左上色, 右下色), …]。cut＝角落切掉幾格。"""
    im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); d.rectangle((0, 0, w - 1, h - 1), fill=C4(fill))
    for i, (a, b) in enumerate(rows): d.line([(i, h - 1 - i), (i, i), (w - 1 - i, i)], fill=C4(a)); d.line([(i, h - 1 - i), (w - 1 - i, h - 1 - i), (w - 1 - i, i + 1)], fill=C4(b))
    p = im.load()
    for i in range(cut):
        for j in range(cut - i): [p.__setitem__(q_, (0, 0, 0, 0)) for q_ in ((i, j), (w - 1 - i, j), (i, h - 1 - j), (w - 1 - i, h - 1 - j))]
    return im
def button(fill, hi, lo, ink='#14101e', w=24, h=16, cut=1): im = frame(w, h, [(ink, ink), (hi, lo)], fill, cut); d = ImageDraw.Draw(im); d.line([(2, 2), (w - 3, 2)], fill=C4(mix(fill, hi, .4) if 0 else '#%02x%02x%02x' % tuple(int(v) for v in mix(fill, hi, .35)))); d.line([(2, h - 3), (w - 3, h - 3)], fill=C4('#%02x%02x%02x' % tuple(int(v) for v in mix(fill, lo, .5)))); return im
def danger(fill, hi, lo, st):
    im = button(fill, hi, lo, w=40); d = im.load()
    for x in list(range(3, 11)) + list(range(29, 37)):
        for y in range(3, 13): d[x, y] = C4(st if (x + y) % 6 < 3 else fill)
    return im
def panel(n, b):
    """面板：金屬框、四角橘色鉚釘。"""
    im = frame(n, n, [('#120e1a', '#120e1a'), ('#c8b8a8', '#6a5a62'), ('#94848a', '#4a3e4a'), ('#241c30', '#241c30')], '#1d1c30', 2); d = ImageDraw.Draw(im)
    for x in (0, n - b):
        for y in (0, n - b): d.rectangle((x + 1, y + 1, x + b - 2, y + b - 2), fill=C4('#120e1a')); d.rectangle((x + 2, y + 2, x + b - 3, y + b - 3), fill=C4('#e8743a')); d.line([(x + 2, y + b - 3), (x + 2, y + 2), (x + b - 3, y + 2)], fill=C4('#ffb070')); d.line([(x + 3, y + b - 3), (x + b - 3, y + b - 3), (x + b - 3, y + 3)], fill=C4('#a8442c')); d.rectangle((x + b // 2 - 1, y + b // 2 - 1, x + b // 2, y + b // 2), fill=C4('#ffe8c0'))
    return im
def ui():
    S = lambda im, n: raw(im, 'Art', n); N, L, D = '#33487c', '#7a9ae0', '#1c2850'
    for p in ('ui_btn', 'title_btn'): S(button(N, L, D), p); S(button('#4a68b0', '#ffe08a', '#2c3f78'), p + '_hover'); S(button('#22305c', '#1a2448', '#4a62a4'), p + '_pressed')
    S(button('#2c2a38', '#4a4858', '#201e2a'), 'ui_btn_disabled'); S(button('#c85a2c', '#ffb878', '#7a2c1c'), 'title_btn_main')
    for p in ('ui_btn_danger', 'title_btn_red'): S(danger('#8a2430', '#f07a68', '#4a101c', '#b83c3c'), p); S(danger('#b03440', '#ffe08a', '#6a1824', '#d85450'), p + '_hover')
    im = frame(24, 16, [('#120e1a', '#120e1a'), ('#ff9a4a', '#c8582c'), ('#5a2c30', '#5a2c30')], '#2c1c30', 1); S(im, 'ui_header'); S(panel(32, 8), 'ui_panel'); S(panel(40, 10), 'title_panel'); S(frame(8, 8, [('#5a5470', '#8a84a0')], '#12101c', 1), 'ui_bar_bg'); S(Image.new('RGBA', (4, 4), (255, 255, 255, 255)), 'ui_white'); S(frame(16, 16, [('#2a2030', '#2a2030'), ('#ffffff', '#d8c8b8')], '#fff8ee', 2), 'ui_bubble')
    c = Px(48, 48); [c.fill([limb(p, 4, 4, False)], '#ffd24a', depth=2) for p in ([(4, 15), (4, 4), (15, 4)], [(33, 4), (44, 4), (44, 15)], [(4, 33), (4, 44), (15, 44)], [(33, 44), (44, 44), (44, 33)])]; art(c.image(), 'tile_cursor'); art(auto(heart, 27, 24), 'ui_heart')
def logo():
    from PIL import ImageFont
    f = ImageFont.truetype(os.path.join(RES, 'Fonts', 'Cubic11.ttf'), 33); W = int(f.getlength('火星餐館')) + 4; m = Image.new('1', (W, 38)); ImageDraw.Draw(m).text((1, 1), '火星餐館', font=f, fill=1); a = np.array(m); ys = np.nonzero(a.any(1))[0]; a = np.roll(a, 2 - ys[0], 0); o = np.zeros((38, W, 4), np.uint8); y1 = np.nonzero(a.any(1))[0][-1]; s = np.roll(np.roll(a, 2, 0), 1, 1); ink = nd.binary_dilation(a | s, np.ones((3, 3), bool)); o[ink] = C4('#2a1018'); o[s & ~a] = C4('#8a2c1c'); P = ['#fff2b0', '#ffe07a', '#ffc84a', '#ffae3a', '#f88c34', '#e86c30']
    for y, x in zip(*np.nonzero(a)): o[y, x] = C4(P[min(5, int((y - 2) / (y1 - 1) * 6))])
    top = a & ~np.roll(a, 1, 0); o[top] = C4('#fffbe4'); return Image.fromarray(o, 'RGBA')
def titlebg(people=True):
    """標題：黃昏的峽谷，左邊是餐館和採礦平台（右邊會被選單蓋住）。"""
    W, H = 784, 360; im = sky(W, H, [(0, '#5a2c4a'), (.25, '#a84a48'), (.5, '#e0804c'), (.7, '#f6b868'), (1, '#f8d890')], 18, 2); stars(im, 70, 90, 4); c = Px(W, H); c.fill(ell(438, 150, 30), '#fff0c0', shade='flat'); [c.fill(c.mask(rrect(400, y, 480, y + h)) & c.mask(ell(438, 150, 30)), '#f6b868', shade='flat', line=False) for y, h in ((158, 2), (165, 3), (172, 4))]; c.fill(ell(96, 40, 13), '#e8b0a0', depth=9); c.fill(ell(92, 38, 3), '#c88a80', depth=1, line=False); c.fill(ell(150, 62, 5), '#e8b0a0', depth=4)
    for x, y, w in ((230, 58, 60), (560, 44, 80), (330, 92, 44), (690, 84, 60)): c.fill([ell(x, y, w, 4), ell(x - w * .3, y - 4, w * .4, 5), ell(x + w * .25, y - 3, w * .34, 4)], '#f0a070', shade='v', line=False)
    im.alpha_composite(c.image(False)); [im.alpha_composite(mesa(W, H, *q_)) for q_ in ((206, 90, '#d8785a', 31, 70), (228, 86, '#b8543e', 8, 84), (250, 60, '#8e3a30', 19, 100))]
    im.alpha_composite(ground(W, H, 262, '#7a3028', 3, 320))
    # 峽谷邊的岩壁
    c = Px(W, H); c.fill(smooth([(-10, 372), (-10, 276), (120, 268), (300, 272), (372, 290), (392, 326), (386, 372)], True, 6), '#96442e', depth=20); r = random.Random(6)
    for _ in range(26): x, y = r.randrange(0, 372), r.randrange(292, 356); s = r.randrange(9, 20); c.fill(smooth([(x - s, y), (x - s * .5, y - s * .6), (x + s * .6, y - s * .5), (x + s, y + 2), (x, y + s * .5)]), '#a85238', depth=5, clip=smooth([(-10, 372), (-10, 280), (120, 272), (300, 276), (370, 294), (388, 326), (382, 372)], True, 6))
    for x, y, s in ((36, 344, 1), (140, 330, 1.2), (244, 348, .9), (330, 336, 1.1)): crystals(c, y, ((x - 9 * s, 5 * s, 18 * s, -3), (x + 10 * s, 5 * s, 20 * s, 3), (x, 7 * s, 32 * s, 0)), '#5ac8f4')
    im.alpha_composite(c.image(False)); d = Px(261, 179); town.diner(d); im.alpha_composite(d.image(), (56, 96)); from props import OBJ
    def put(n, x, y): f, w, h, _ = OBJ[n]; q_ = Px(w, h); f(q_); im.alpha_composite(q_.image(), (int(x - w / 2) // 2 * 2, int(y - h) // 2 * 2))
    put('lamp', 34, 280); put('lamp', 330, 280); put('solar', 358, 284); put('crate', 40, 286); import people as P
    if not people: return im.convert('RGB').convert('RGBA')
    for f, x, kw in ((P.make(P.player, 0), 236, {}), (P.make(P.kettle, 0), 276, {})): im.alpha_composite(f, (x - 24, 282 - 74))
    q_ = Px(48, 74); P.lia(q_); im.alpha_composite(q_.image(), (88, 208)); return im.convert('RGB').convert('RGBA')

def build():
    for n, (fn, w, h) in Q.items(): c = Px(w, h, pad=True); fn(c); art(c.image(), n)
    art(auto(q_ancient, 40, 38), 'q_ancient'); art(auto(q_relic, 38, 40), 'q_relic')
    for n, f, w, h in (('upg_bag', upg_bag, 64, 64), ('upg_drill', upg_drill, 64, 64), ('upg_suit', upg_suit, 64, 62), ('upg_tank', upg_tank, 62, 64), ('deco_crystal', deco_crystal, 96, 66), ('deco_icicle', deco_icicle, 96, 74), ('deco_kelp', deco_kelp, 48, 48), ('deco_lava', deco_lava, 96, 46), ('deco_spore', deco_spore, 96, 92)): c = Px(w, h, pad=True); f(c); art(c.image(), n)
    art(auto(shot, 24, 24), 'shot_fire'); S = lambda im, n: save(im, 'Art', n); scenery()
    c = Px(192, 86); shelves(c); art(c.image(False), 'shelves'); art(porthole(), 'porthole'); art(porthole(True), 'porthole_night'); c = Px(298, 99); signframe(c); art(c.image(), 'sign_frame'); art(signglow(), 'sign_glow'); S(dinerbg(), 'diner_bg')
    for i in range(3): S(rune(i), 'rune_%d' % i); save(mapimg(i), 'World', 'Maps', 'map_%d' % i)
    S(ringimg(), 'rune_ring'); S(sonar(), 'fish_sonar'); S(blipdot(), 'fish_blip'); S(aim(), 'ui_cursor'); S(frost(), 'frost_frame'); S(washdish('#e8703c', True), 'wash_bowl'); S(washdish('#4a9ae0', False), 'wash_plate'); S(auto(grime, 48, 40), 'wash_grime'); S(auto(sponge, 52, 40), 'wash_sponge'); S(lampw(), 'beep_lamp'); S(beepring(), 'beep_ring'); S(auto(earth, 48, 44), 'sky_earth'); S(auto(station, 48, 40), 'sky_station'); S(auto(unknown, 44, 44, outline=False), 'sky_unknown'); ui(); raw(logo(), 'Art', 'title_logo'); S(titlebg(), 'title_bg')
if __name__ == '__main__': build()
