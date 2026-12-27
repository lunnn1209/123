"""地磚：地底的五層土石、礦石、殖民地地面、室內地板和牆（48×48，四邊都接得起來）。"""
from px import *
import food as F
N = 48
def noise(seed, sig, w=N, h=None):
    h = h or w; v = nd.gaussian_filter(np.random.default_rng(seed).normal(size=(h, w)), sig, mode='wrap'); return v / v.std()
_y, _x = np.mgrid[0:N, 0:N]
EDGE = np.clip((np.minimum.reduce([_x, _y, N - 1 - _x, N - 1 - _y]) - 3) / 7., 0, 1)         # 0＝邊緣（所有變體都一樣）、1＝中間
def two(seed, var, sig): m = EDGE; v = noise(seed, sig) * (1 - m) + noise(seed + 97 * var + 1, sig) * m; return v / np.sqrt((1 - m) ** 2 + m ** 2)
def img(i, pal): return Image.fromarray(np.array(pal)[np.clip(i, 0, len(pal) - 1)].astype(np.uint8)).convert('RGBA')
def grid(seed, var, base, amp=.75, sig=5, strata=.0):
    """鬆軟的土：大塊明暗＋細顆粒，回傳色階編號。"""
    v = two(seed, var, sig) * .7 + two(seed + 5, var, 1.5) * .38
    if strata: v += strata * np.sin((_y + noise(seed + 9, 9) * 2.4) * 2 * np.pi / 16)
    return np.clip(np.round(2.6 + v * amp), 1, 4).astype(int)
def stones(seed, var, n=4, gap=1.3, R=4.6, jit=.62, amp=5):
    """一塊一塊卡在一起的石頭。回傳（色階, 縫隙）。"""
    r0, r1 = np.random.default_rng(seed), np.random.default_rng(seed * 31 + var); s = N / n; P = []
    for j in range(n):
        for i in range(n):
            a, b = r0.uniform(-.5, .5, 2), r1.uniform(-.5, .5, 2); inner = 0 < i < n - 1 and 0 < j < n - 1; q = b if inner else a; P.append(((i + .5 + q[0] * jit + (j % 2) * .3) * s, (j + .5 + q[1] * jit) * s))
    P = np.array(P); X, Y = np.meshgrid((np.arange(N * 2) + .5) / 2, (np.arange(N * 2) + .5) / 2); D = []
    for x, y in P: dx = np.abs(X - x % N); dy = np.abs(Y - y % N); D.append(np.hypot(np.minimum(dx, N - dx), np.minimum(dy, N - dy)))
    D = np.array(D); o = np.sort(D, 0); e = (o[1] - o[0]) * .8; k = D.argmin(0)
    q = np.clip(e - gap * .5, 0, R); H = np.sqrt(np.maximum(R * R - (R - q) ** 2, 0)); H = nd.gaussian_filter(H, 1.2, mode='wrap'); gy = (np.roll(H, -1, 0) - np.roll(H, 1, 0)); gx = (np.roll(H, -1, 1) - np.roll(H, 1, 1))
    nz = 1 / np.sqrt(gx * gx + gy * gy + 1); L = Px.LIGHT; v = (-gx * L[0] - gy * L[1] + L[2]) * nz - L[2]
    f = lambda a: a.reshape(N, 2, N, 2).mean((1, 3)); t = 3 + f(v) * amp; tint = np.random.default_rng(seed + 3).choice([-.6, 0, 0, .5], len(P))[k][::2, ::2]
    t = t + tint + two(seed + 8, var, 1.3) * .22; return np.clip(np.round(t), 0, 5).astype(int), f(e) < gap * .55
def bits(im, seed, n, fn, m=7):
    """在中間（不碰到邊）灑幾個小東西。"""
    r = np.random.default_rng(seed); d = im.load()
    for _ in range(n): x, y = r.integers(m, N - m, 2); fn(d, int(x), int(y), r)
    return im
T = lambda k: tuple(int(v) for v in (hx(k) if isinstance(k, str) else k)) + (255,)
def pebble(base):
    R = ramp(base)
    def f(d, x, y, r):
        w = int(r.integers(2, 5))
        for a in range(w): d[x + a, y] = T(R[4]); d[x + a, y + 1] = T(R[2])
        d[x + w, y + 1] = T(R[1]); [d.__setitem__((x + a, y + 2), T(R[0])) for a in range(1, w + 1)]
    return f
def plus(c1, c2):
    def f(d, x, y, r): d[x, y] = T(c1); [d.__setitem__((x + a, y + b), T(c2)) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))]
    return f
def soil(L, v):
    B = ('#b05630', '#86bcd2', '#2f6a4c', '#4e2f30', '#40306c')[L]; i = grid(10 + L, v, B, (.72, .7, .8, .75, .75)[L], 5, .45 if L == 0 else 0); im = img(i, ramp(B, .62))
    if L == 0: bits(im, v, 3, pebble('#c87a50'))
    if L == 1: bits(im, v, 3, plus('#ffffff', '#c8ecf8')); d = ImageDraw.Draw(im); r = np.random.default_rng(v + 3); [d.line([(x, y), (x + 6, y - 5), (x + 9, y - 4)], fill=T('#d8f4ff')) for x, y in r.integers(12, 34, (2, 2))]
    if L == 2:
        def sh(d, x, y, r):
            for a, b, k in ((-2, 0, '#8ad84a'), (-1, 0, '#a8f05a'), (0, 0, '#a8f05a'), (1, 0, '#6ab83a'), (-1, -1, '#d8ff9a'), (0, -1, '#a8f05a'), (0, 1, '#e8f4c8'), (0, 2, '#b8c898')): d[x + a, y + b] = T(k)
        bits(im, v, 2, sh); bits(im, v + 40, 3, plus('#c8ff7a', '#5aa83c'))
    if L == 3: bits(im, v, 3, plus('#ffd86a', '#e0602a')); bits(im, v + 9, 2, pebble('#5e4246'))
    if L == 4: bits(im, v, 2, plus('#e8c8ff', '#8a5ae0')); bits(im, v + 9, 2, pebble('#54428a'))
    return im
def rock(L, v):
    B = ('#8a5a48', '#5c9cc4', '#2f5a54', '#443a48', '#33285e')[L]; G = ('#4a2620', '#2c5c86', '#143430', '#ff7a1c', '#160f34')[L]; i, g = stones(20 + L, v, 4 if L != 1 else 3); a = np.array(ramp(B, .95))[i]; a[g] = hx(G)
    if L == 1: a[(i >= 5) & ~g] = hx('#e8faff')
    if L == 2: up = g & ~np.roll(g, 1, 0); q = np.roll(g, 1, 0) & ~g; a[q & (noise(77 + v, 2) > -.1)] = hx('#6ab84a'); q2 = np.roll(g, 2, 0) & ~g & ~q; a[q2 & (noise(77 + v, 2) > .5)] = hx('#4a9040')
    if L == 3: n = nd.binary_dilation(g, iterations=1) & ~g; a[g & (noise(50, 4) > .3)] = hx('#ffc84a'); a[n & (i < 3)] = hx('#8a3420')
    im = Image.fromarray(a.astype(np.uint8)).convert('RGBA')
    if L == 4: bits(im, v, 2, plus('#ffffff', '#a87aff'), 9)
    return im
def wall(L, v):
    B = ('#5a2c20', '#22485a', '#17342e', '#2a1e24', '#1c1438')[L]; i, g = stones(40 + L, v, 3, R=3.4, amp=3); a = np.array(ramp(B, .6))[i]; a[g] = ramp(B, .6)[0]; im = Image.fromarray(a.astype(np.uint8)).convert('RGBA')
    if L == 3: bits(im, v, 2, plus('#d8602a', '#5a2420'))
    if L == 2: bits(im, v, 2, plus('#8ae06a', '#2c5a3a'))
    if L == 4: bits(im, v, 2, plus('#8a6ad8', '#34286a'))
    if L == 1: bits(im, v, 2, plus('#6ab0cc', '#2c5c74'))
    return im
def snow(v):
    """山頂的霜雪（v0.82）。"""
    i = grid(30, v, '#e8f2ff', .5, 5, 0); im = img(i, ramp('#e4f0ff', .28)); bits(im, v + 5, 4, plus('#ffffff', '#f4faff')); return im
def sunwall(L, v):
    """露天峽谷的岩壁（v0.82）：一層一層的岩層，曬得到太陽，比洞穴亮。"""
    B = ('#c49472', '#b8d6e2', '#7ea88e', '#8c7270', '#8a7cb6')[L]; R = ramp(B, .5); n = noise(130 + L, (9, 3)); y = np.arange(N)[:, None]; i = np.clip(np.round(2.8 + np.sin(y * 2 * np.pi / 16 + n * .7) * .9 + noise(140 + v, 3) * .35), 1, 5).astype(int); return img(i, R)
def orebase(): i, g = stones(61, 0, 3); a = np.array(ramp('#6e5148', .8))[i]; a[g] = hx('#36241f'); return Image.fromarray(a.astype(np.uint8)).convert('RGBA')
def ore(col, gem=False, lock=False, base=None):
    im = base or orebase(); c = Px(N, N)
    for x, y, r in ((13, 14, 7), (34, 12, 6), (25, 27, 8), (10, 35, 5.4), (38, 35, 7)):
        if gem: c.fill([(x, y - r * 1.2), (x + r * .8, y - r * .2), (x + r * .5, y + r * .9), (x - r * .5, y + r * .9), (x - r * .8, y - r * .2)], col, depth=r * .7, span=1.2); c.seg(x - 1, y - r * .7, x - 1, y + r * .3, '#ffffff')
        else: c.fill(smooth([(x - r, y), (x - r * .3, y - r * .85), (x + r * .8, y - r * .5), (x + r * .9, y + r * .5), (x - r * .1, y + r * .85)]), col, depth=r * .7, span=1.15); c.dot(x - r * .4, y - r * .4, '#ffffff'); c.dot(x - r * .4 + 1, y - r * .4, '#ffffff')
    im.alpha_composite(c.image())
    if lock:
        a = np.array(im).astype(float); a[..., :3] = a[..., :3] * .46 + np.array([16, 12, 26]); im = Image.fromarray(a.astype(np.uint8), 'RGBA'); c = Px(N, N); q = c.mask(rrect(15, 9, 33, 34, 9)) & ~c.mask(rrect(19.6, 13.6, 28.4, 34, 4.4)); c.fill(q, '#c8d2e4', depth=2); c.fill(rrect(11, 22, 37, 41, 3), '#ffc83a', depth=5); c.fill(ell(24, 29.4, 3), '#4a3010', shade='flat', line=False); c.fill(rrect(22.8, 30, 25.2, 36), '#4a3010', shade='flat', line=False); im.alpha_composite(c.image())
    return im
def icetile(): im = soil(1, 0); c = Px(N, N); F.crystal(c); im.alpha_composite(auto(F.crystal, 40, 42), (4, 4)); return im
def metal():
    c = Px(N, N); c.fill(rrect(0, 0, N, N), '#a8b4c8', depth=4, line=False); c.fill(rrect(5, 5, 43, 43, 3), '#a8b4c8', depth=3); [c.fill(ell(x, y, 2.2), '#6a7590', depth=2) for x in (10, 38) for y in (10, 38)]; [c.fill([(x, 46), (x + 6, 46), (x + 12, 40), (x + 6, 40)], '#e8a82c', shade='flat', line=False, ao=False, clip=rrect(14, 40, 34, 44)) for x in range(4, 40, 12)]; return c.image(False)
def bedrock(): i, g = stones(66, 0, 3, R=5.4); a = np.array(ramp('#3a3240', .8))[i]; a[g] = hx('#120c18'); return Image.fromarray(a.astype(np.uint8)).convert('RGBA')

# ---------------------------------------------------------------- 殖民地
def sandsheet(n=8, seed=4):
    W = N * n; f = lambda s, sig: noise(seed + s, sig, W); yy, xx = np.mgrid[0:W, 0:W]; v = f(1, 24) * .62 + f(2, 8) * .34
    v = v + np.sin((yy + f(3, 13) * 3.2 + 6 * np.sin(xx * 2 * np.pi / W * 3)) * 2 * np.pi / 16) * .42 * (f(4, 18) > .35)
    pal = [hx(k) for k in ('#ac5836', '#b55e39', '#bd643c', '#c56b40', '#cd7446')]; im = Image.fromarray(np.array(pal)[np.clip(np.round(2 + v * .95), 0, 4).astype(int)].astype(np.uint8)).convert('RGBA'); d = im.load(); r = np.random.default_rng(seed); P = pebble('#a85a3c')
    for _ in range(n * n): x, y = r.integers(4, W - 10, 2); P(d, int(x), int(y), r)
    return im
def rockbits(k):
    c = Px(N, N)
    for x, y, r in (((14, 32, 5), (34, 18, 3.6)), ((30, 34, 6), (12, 15, 3), (20, 12, 2.4)), ((12, 34, 4.4), (22, 14, 3.4), (36, 22, 4), (38, 37, 5)))[k]: c.fill(smooth([(x - r, y + r * .5), (x - r * .7, y - r * .5), (x + r * .1, y - r * .8), (x + r, y - r * .1), (x + r * .8, y + r * .6)]), '#a85c44', depth=r * .8); c.fill(ell(x, y + r * .8, r, 1), '#7a3a28', shade='flat', line=False, ao=False) if 0 else None
    return c.image()
def crater():
    c = Px(N, N); c.fill(ell(24, 26, 19, 13), '#c8704a', depth=5); c.fill(ell(24, 26, 14, 8.6), '#7a3a2c', depth=4, bias=-.3); c.fill(ell(25, 29, 10, 5), '#92482f', depth=3, line=False); [c.fill(ell(x, y, 2, 1.6), '#a85c44', depth=1.5) for x, y in ((6, 38), (42, 40), (44, 14))]; return c.image()
def moss():
    c = Px(N, N)
    for x, h, k in ((10, 16, '#6ac85a'), (18, 24, '#8ae06a'), (27, 14, '#5ab84a'), (36, 22, '#8ae06a'), (42, 12, '#6ac85a')): c.fill([limb([(x, 42), (x, 42 - h)], 5, 4)], k, depth=3); c.fill(ell(x, 41 - h, 3.2, 2.8), '#fff6a8', depth=2)
    return c.image()
def pebbles(): c = Px(N, N); [c.fill(smooth([(x - r, y + r * .3), (x - r * .5, y - r * .6), (x + r * .5, y - r * .6), (x + r, y + r * .2), (x, y + r * .7)]), '#9a4c38', depth=r * .7) for x, y, r in ((16, 32, 11), (37, 14, 7), (38, 38, 4), (12, 11, 3.4))]; return c.image()
def drift(dr):
    v = noise(31, 6) * .16 + noise(32, 2) * .06; g = {'e': _x, 'w': N - 1 - _x, 's': _y, 'n': N - 1 - _y}[dr] / N; t = g + v; a = np.zeros((N, N, 4)); a[..., :3] = hx('#bd643c'); a[t > .86, :3] = hx('#c56b40'); dith = (_x + _y) % 2 == 0; a[..., 3] = np.where((t > .72) | ((t > .56) & dith) | ((t > .46) & (_x % 4 == 0) & (_y % 4 == 0)), 255, 0); return Image.fromarray(a.astype(np.uint8), 'RGBA')
def panel(b, seed=0, amp=.2, bolts=True, edge=True):
    i = np.clip(np.round(3 + noise(seed + 200, 7) * amp), 2, 4).astype(int); R = ramp(b, .7); a = np.array(R)[i]
    if edge: a[0] = R[5]; a[:, 0] = R[5]; a[1] = R[4]; a[:, 1] = R[4]; a[-1] = R[0]; a[:, -1] = R[0]; a[-2, 1:] = R[2]; a[1:, -2] = R[2]
    im = Image.fromarray(a.astype(np.uint8)).convert('RGBA'); d = im.load()
    if bolts:
        for x in (6, 40):
            for y in (6, 40): [d.__setitem__((x + p, y + q), T(R[k])) for p, q, k in ((0, 0, 4), (1, 0, 1), (0, 1, 1), (1, 1, 0))]
    return im
MB, RB = '#a3a2a8', '#5a6074'
def scratch(im, seed, b, n=2):
    d = ImageDraw.Draw(im); r = np.random.default_rng(seed + 5); R = ramp(b, .7)
    for _ in range(n): x, y = r.integers(10, 32, 2); l = int(r.integers(3, 9)); d.line([(int(x), int(y)), (int(x) + l, int(y) - l // 2)], fill=T(R[int(r.choice([1, 5]))]))
    return im
def rust(seed):
    im = scratch(panel(MB, seed), seed, MB); a = np.array(im); v = noise(seed + 300, 5) + np.clip((10 - np.minimum.reduce([_x, _y, N - 1 - _x, N - 1 - _y])) / 8., 0, 1.4) - .5; e = (_x > 1) & (_y > 1) & (_x < N - 2) & (_y < N - 2)
    for t, k in ((1.1, '#a88a7c'), (1.5, '#b07050'), (2.0, '#c8783c')): a[(v > t) & e, :3] = hx(k)
    return Image.fromarray(a)
def crack(seed):
    im = panel(MB, seed); d = ImageDraw.Draw(im); r = np.random.default_rng(seed); x, y = 24, 24; R = ramp(MB, .7)
    for ang in r.uniform(0, 6.3, 3):
        p = [(x, y)]
        for _ in range(4): ang += r.uniform(-.7, .7); p.append((int(np.clip(p[-1][0] + 6 * math.cos(ang), 3, 44)), int(np.clip(p[-1][1] + 6 * math.sin(ang), 3, 44))))
        d.line([(a + 1, b + 1) for a, b in p], fill=T(R[5])); d.line(p, fill=T(R[0]))
    return im
def vent(seed): im = panel(MB, seed); c = Px(N, N); c.fill(rrect(8, 9, 40, 39, 3), '#6a6c78', depth=2); [(c.fill(rrect(11, y, 37, y + 3), '#23222c', shade='flat', line=False), c.seg(11, y + 3, 36, y + 3, '#b8b8c4')) for y in range(12, 36, 5)]; im.alpha_composite(c.image(False)); return im
def mesh(): im = panel(MB, 3); d = im.load(); R = ramp(MB, .7); [d.__setitem__((x, y), T(R[0 if (x + y) % 6 in (0, 1) else 5 if (x + y) % 6 == 2 else 2])) for x in range(9, 39) for y in range(9, 39) if (x % 6 < 4)]; return im
def haz(shape):
    """黃黑警示線；ne＝左上角那種轉角（往右、往下）…名字照原本的方向。"""
    m = np.zeros((N, N), bool); h = (_y >= 18) & (_y < 29); v = (_x >= 18) & (_x < 29)
    if shape == 'h': m = h
    elif shape == 'v': m = v
    else:
        up = shape[0] == 'n'; right = shape[1] == 'e'; m = (h & ((_x >= 18) if right else (_x < 29))) | (v & ((_y < 29) if up else (_y >= 18)))
    s = ((_x + _y) % 12) < 6; a = np.zeros((N, N, 4)); a[m & s] = [*hx('#e8b02c'), 255]; a[m & ~s] = [*hx('#2a2830'), 255]; e = m & ~nd.binary_erosion(m, border_value=1); a[e & s, :3] = hx('#b8842c'); a[e & ~s, :3] = hx('#1a1820'); return Image.fromarray(a.astype(np.uint8), 'RGBA')
def guide(k):
    c = Px(N, N)
    for o in (-8, 4):
        p = [(12, 14 + o + 8), (24, 24 + o + 8), (36, 14 + o + 8), (36, 20 + o + 8), (24, 30 + o + 8), (12, 20 + o + 8)]; p = {'d': p, 'u': [(x, N - y) for x, y in p], 'r': [(y, x) for x, y in p], 'l': [(N - y, x) for x, y in p]}[k]; c.fill(p, '#e0b040', depth=2, line=False)
    return c.image(False)
def track(hz):
    a = np.zeros((N, N, 4)); y = _y if hz else _x; x = _x if hz else _y; m = (y >= 17) & (y < 31); t = (x + np.abs(y - 24)) % 8; a[m & (t < 4)] = [*hx('#96492c'), 255]; a[m & (t == 4)] = [*hx('#cd7446'), 255]; a[m & (t > 4) & ((_x + _y) % 2 == 0)] = [*hx('#a55434'), 255]; return Image.fromarray(a.astype(np.uint8), 'RGBA')
def pipe(hz):
    c = Px(N, N); f = (lambda a, b, d, e: rrect(a, b, d, e)) if hz else (lambda a, b, d, e: rrect(N - e, a, N - b, d)); s = 'hcyl' if hz else 'cyl'
    c.fill(f(-1, 10, 49, 22), '#b8c4d8', shade=s); c.fill(f(-1, 24, 49, 36), '#d0583c', shade=s); c.fill(f(20, 7, 29, 39), '#5c667e', shade=s); return c.image()
def grass(v):
    B = '#5aa040'; i = np.clip(np.round(2.7 + two(70, v, 5) * .6), 1, 4).astype(int); im = img(i, ramp(B, .6)); r = np.random.default_rng(v + 60); d = im.load(); R = ramp(B, 1.)
    for _ in range(15): x, y = (int(q) for q in r.integers(3, 43, 2)); [d.__setitem__((x + a, y + b), T(R[k])) for a, b, k in ((0, 0, 4), (0, 1, 3), (0, 2, 1), (2, 1, 5), (2, 2, 1), (1, 2, 2))]
    return im
def flowers(k):
    c = Px(N, N)
    for x, y, q in (((10, 34, '#ffd24a'), (32, 14, '#ff7aa0'), (30, 32, '#c88aff')), ((22, 13, '#ffffff'), (37, 32, '#ff9a4a'), (12, 34, '#7ac8ff'), (24, 38, '#ff7aa0')))[k]: c.fill([limb([(x, y + 8), (x, y + 2)], 1.6)], '#3a8a3a', depth=1); [c.fill(ell(x + a * 2.8, y + b * 2.8, 2.4), q, depth=2, line=False) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))]; c.fill(ell(x, y, 1.6), '#ffe08a' if q != '#ffd24a' else '#c87a2c', depth=1.5, line=False)
    return c.image()
def gravel(): i, g = stones(81, 0, 7, gap=1, R=2.4); a = np.array(ramp('#a85a40', .8))[i]; a[g] = hx('#6a3026'); return Image.fromarray(a.astype(np.uint8)).convert('RGBA')
def cliff(): i, g = stones(93, 0, 2, gap=1.6, R=11, amp=6.4, jit=.8); a = np.array(ramp('#924a36', 1.05))[i]; a[g] = hx('#42201c'); return Image.fromarray(a.astype(np.uint8)).convert('RGBA')
def bricks(col, gap, w=24, h=12, v=0, span=.8, seed=5):
    c = np.zeros((N, N, 3)); r = np.random.default_rng(seed + v); R = ramp(col, span)
    for j in range(N // h):
        o = (j % 2) * w // 2
        for i in range(-1, N // w + 1):
            t = int(np.random.default_rng(seed + v * 9 + j * 7 + (i % (N // w)) * 3).choice([2, 3, 3, 4])); x0 = i * w + o; xs = [(x % N) for x in range(x0, x0 + w)]
            for y in range(j * h, j * h + h):
                for n, x in enumerate(xs): e = n == w - 1 or y == j * h + h - 1; c[y, x] = hx(gap) if e else R[min(5, t + 1)] if (y == j * h or n == 0) else R[max(0, t - 1)] if (y == j * h + h - 2 or n == w - 2) else R[t]
    return Image.fromarray(c.astype(np.uint8)).convert('RGBA')
def path(): i, g = stones(91, 0, 3, R=3.6, amp=4); a = np.array(ramp('#d89a68', .8))[i]; a[g] = hx('#8a5434'); return Image.fromarray(a.astype(np.uint8)).convert('RGBA')
def furrow(seed, B, n=4, var=0):
    p = N // n; t = (_y % p) / p; v = 3.4 - 2.6 * np.abs(t - .3) / .7 + two(seed, var, 1.4) * .4; return img(np.clip(np.round(v), 0, 5).astype(int), ramp(B, .8))
def furrowsheet():
    W = N * 4; yy = np.mgrid[0:W, 0:W][0]; t = (yy % 12) / 12; v = 3.3 - 2.4 * np.abs(t - .3) / .7 + noise(9, 1.4, W) * .3 + noise(8, 14, W) * .4; return img(np.clip(np.round(v), 0, 5).astype(int), ramp('#7a4430', .8))
def planks(col='#b87a44', v=0):
    R = ramp(col, .8); a = np.zeros((N, N, 3))
    for j in range(4):
        o = (0, 30, 14, 38)[j]
        for y in range(12):
            for x in range(N): e = y == 11 or (x == o); g = (int(noise_s[(j * 12 + y) % N, x] > 1)); a[j * 12 + y, x] = R[0] if e else R[5] if y == 0 else R[(3, 4, 3, 2)[j] - g]
    im = Image.fromarray(a.astype(np.uint8)).convert('RGBA'); d = im.load(); [[d.__setitem__(((o + q) % N, j * 12 + 5), T(R[0])) for q in (3, -3)] for j, o in enumerate((0, 30, 14, 38))]; return im
noise_s = nd.gaussian_filter(np.random.default_rng(6).normal(size=(N, N)), (.5, 6), mode='wrap'); noise_s = noise_s / noise_s.std()
def checker(a='#f2ece0', b='#34303e', n=2):
    s = N // n; im = Image.new('RGBA', (N, N))
    for i in range(n):
        for j in range(n): t = panel(a if (i + j) % 2 == 0 else b, i + j * 3, .3, False).resize((N, N)); c = Px(s, s); c.fill(rrect(-4, -4, s + 4, s + 4), a if (i + j) % 2 == 0 else b, shade='flat', line=False); im.alpha_composite(c.image(False), (i * s, j * s)); R = ramp(a if (i + j) % 2 == 0 else b); d = ImageDraw.Draw(im); d.line([(i * s, j * s), (i * s + s - 1, j * s)], fill=T(R[4])); d.line([(i * s, j * s), (i * s, j * s + s - 1)], fill=T(R[4])); d.line([(i * s, j * s + s - 1), (i * s + s - 1, j * s + s - 1)], fill=T(R[1])); d.line([(i * s + s - 1, j * s), (i * s + s - 1, j * s + s - 1)], fill=T(R[1])); d.line([(i * s + 4, j * s + 8), (i * s + 9, j * s + 3)], fill=T(R[5]))
    return im
def floor(kind):
    if kind == 'concrete': return scratch(img(np.clip(np.round(3 + noise(12, 6) * .4 + noise(13, 1.2) * .3), 1, 5).astype(int), ramp('#9a98a0', .5)), 3, '#9a98a0', 3)
    if kind == 'plate': return panel('#66718c', 2)
    if kind == 'grate':
        im = panel('#66718c', 3, bolts=False); c = Px(N, N)
        for x in (3, 26):
            for y in (3, 26): c.fill(rrect(x, y, x + 19, y + 19, 2), '#3a4258', depth=2); [c.seg(x + 3 + i * 4, y + 3, x + 3 + i * 4, y + 15, '#8a96b4') for i in range(4)]; [c.seg(x + 3, y + 3 + i * 4, x + 15, y + 3 + i * 4, '#6a7694') for i in range(4)]
        im.alpha_composite(c.image(False)); return im
    if kind == 'lab':
        im = checker('#e8f0f4', '#dce8ee'); return im
    if kind in ('cyan', 'orange'):
        k = '#5ae0e8' if kind == 'cyan' else '#ff9a3c'; im = panel('#a8b0c4' if kind == 'cyan' else '#5a6480', 4, bolts=False, edge=False); c = Px(N, N); g = [c.fill(p, '#6c7690', depth=2) for p in (rrect(20, -1, 28, 49), rrect(-1, 20, 49, 28))]; [c.fill(p, k, shade='flat', line=False, ao=False) for p in (rrect(23, -1, 25, 49), rrect(-1, 23, 49, 25))]; c.fill(ell(24, 24, 9), '#8a94ac', depth=4); c.fill(ell(24, 24, 4), k, depth=3); im.alpha_composite(c.image(False)); return im
    if kind == 'pipe': im = panel('#5a6480', 6); c = Px(N, N); c.fill([limb([(49, 12), (22, 14), (14, 22), (12, 49)], 9)], '#8a94ac', depth=4); c.fill([limb([(49, 26), (32, 28), (28, 32), (26, 49)], 7)], '#c8704a', depth=3); im.alpha_composite(c.image(False)); return im
    if kind == 'solar': im = panel('#34508a', 5, bolts=False); c = Px(N, N); [c.fill(rrect(x, y, x + 21, y + 21, 1), '#2f5aa8', shade='v') for x in (2, 25) for y in (2, 25)]; [(c.seg(x, 2, x, 45, '#7aa8e8'), c.seg(2, x, 45, x, '#7aa8e8')) for x in (9, 16, 32, 39)]; im.alpha_composite(c.image(False)); return im
    if kind == 'steel': im = panel('#9aa4ba', 7); c = Px(N, N); c.fill(rrect(12, 12, 36, 36, 5), '#aab4c8', depth=3); c.fill(rrect(17, 21, 31, 27, 1), '#6a7590', depth=2); [c.fill(rrect(x, y, x + 6, y + 3), '#6a7590', depth=1) for x, y in ((21, 3), (21, 42))]; im.alpha_composite(c.image(False)); return im
    if kind == 'wood': return planks()
    if kind == 'check': return checker('#f2ece0', '#c8483c')
def inwall(col, base, cap):
    c = Px(N, N); c.fill(rrect(-2, 0, 50, 48), col, shade='flat', line=False); c.fill(rrect(-2, -1, 50, 9), cap, shade='hcyl', line=False); [c.fill(rrect(x, 9, x + 1, 39), col, shade='flat', bias=-1, line=False, ao=False) for x in (0, 16, 32)]; [c.fill(rrect(x + 1, 9, x + 2, 39), col, shade='flat', bias=1, line=False, ao=False) for x in (0, 16, 32)]; c.fill(rrect(-2, 9, 50, 12), col, shade='flat', bias=-1.4, line=False, ao=False); c.fill(rrect(-2, 38, 50, 49), base, shade='hcyl', line=False); return c.image(False)
def glasswall():
    c = Px(N, N); c.fill(rrect(-2, -2, 50, 50), '#7f9ab4', depth=4, line=False); [(c.fill(rrect(x, 6, x + 19, 40, 1), '#a8e4f4', shade='v'), c.fill([(x + 4, 6), (x + 9, 6), (x + 2, 24), (x, 24), (x, 16)], '#e8fcff', shade='flat', line=False, ao=False, clip=rrect(x, 6, x + 19, 40, 1)), c.fill([(x + 14, 6), (x + 16, 6), (x + 5, 40), (x + 3, 40)], '#c8f4ff', shade='flat', line=False, ao=False)) for x in (3, 26)]; return c.image(False)
def fence(): c = Px(N, N); [c.fill(rrect(-1, y, 49, y + 5), '#b8c4d8', shade='hcyl') for y in (16, 30)]; [c.fill(rrect(x, 8, x + 7, 44, 2), '#8a94ac', depth=3) for x in (4, 37)]; return c.image()
def rail(hz):
    c = Px(N, N); f = (lambda a, b, d, e: rrect(a, b, d, e)) if hz else (lambda a, b, d, e: rrect(b, a, e, d)); s = 'hcyl' if hz else 'cyl'; [c.fill(f(-1, y, 49, y + 5), '#b8c4d8', shade=s) for y in (18, 28)]; [c.fill(rrect(x, 13, x + 7, 39, 2) if hz else rrect(13, x, 39, x + 7, 2), '#8a94ac', depth=3) for x in (9, 32)]; return c.image()
def cwall(kind):
    """殖民地外牆（矮鐵牆）。"""
    c = Px(N, N); M, D = '#b4bcca', '#7a8498'
    U, B_, L_, R_ = rrect(12, -2, 36, 30), rrect(12, 11, 36, 50), rrect(-2, 11, 30, 35), rrect(18, 11, 50, 35); parts = {'h': [rrect(-2, 11, 50, 35)], 'v': [rrect(12, -2, 36, 50)], 'en': [U, R_], 'es': [B_, R_], 'wn': [U, L_], 'ws': [B_, L_], 'post_h': [rrect(-2, 11, 50, 35)], 'post_v': [rrect(12, -2, 36, 50)]}[kind]
    if kind != 'v' and kind != 'post_v' and kind != 'es' and kind != 'ws': c.fill([[(x, y + 7) for x, y in p] for p in parts if p is not U], D, shade='flat', bias=-.6)
    c.fill(parts, M, depth=5); [c.fill(ell(x, y, 1.6), '#6a7488', depth=1) for x, y in ((18, 16), (30, 16), (18, 30), (30, 30))]
    if kind in ('h', 'post_h'): [c.fill(ell(x, y, 1.6), '#6a7488', depth=1) for x, y in ((5, 16), (43, 16), (5, 30), (43, 30))]
    if 'post' in kind: c.fill(rrect(9, 9, 39, 41, 3), D, depth=4); c.fill(rrect(9, 5, 39, 34, 3), M, depth=5); c.fill(ell(24, 19.6, 6), '#5c667e', depth=2); c.fill(ell(24, 19.6, 4), '#ffc83a', depth=3, span=1.2)
    return c.image()
def water(v): i = np.clip(np.round(2.8 + noise(55 + v, (2.4, 6)) * .7), 1, 5).astype(int); im = img(i, ramp('#3a86d0', .8)); d = ImageDraw.Draw(im); [d.line([(x, y), (x + l, y)], fill=T('#c8f0ff')) for x, y, l in (((8, 10, 9), (28, 22, 7), (14, 38, 8)), ((26, 8, 8), (6, 26, 7), (30, 40, 9)))[v]]; return im
def vfloor(v): i, g = stones(101, v, 4, gap=1, R=2.6, amp=2.6); a = np.array(ramp('#46548a', .6))[i]; a[g] = hx('#2c3460'); return bits(Image.fromarray(a.astype(np.uint8)).convert('RGBA'), v, 1, plus('#c8f4ff', '#6a8ad8'), 10)
def vface(v):
    c = Px(N, N); c.fill(rrect(-2, -2, 50, 50), '#3a4478', shade='flat', line=False); [c.fill([(x, 9), (x + w * .5, 5), (x + w, 9), (x + w, 49), (x, 49)], k, shade='cyl', line=True) for x, w, k in ((-3, 11, '#5464a4'), (8, 8, '#46548e'), (16, 12, '#6072b4'), (28, 7, '#46548e'), (35, 16, '#5464a4'))]; c.fill(rrect(-2, 40, 50, 50), '#28305c', shade='v', line=False)
    if v: p = ([(30, 13), (34, 19), (31, 25), (35, 30), (32, 36)], [(24, 12), (20, 18), (24, 24), (19, 30), (22, 36)])[v - 1]; [c.path([(x + o, y) for x, y in p], k) for o, k in ((-1, '#3aa8c0'), (2, '#3aa8c0'), (0, '#8affea'), (1, '#e8fffa'))]
    return c.image(False)
def vtop(v): i = np.clip(np.round(2.6 + two(120, v, 4) * .6), 1, 4).astype(int); return img(i, ramp('#1c2348', .6))

def build():
    A = art; W = lambda im, n: save(im, 'World', 'Tiles', n)
    for L in range(5):
        for v in range(4): A(soil(L, v), 'L%d_soil_%d' % (L, v)); A(rock(L, v), 'L%d_rock_%d' % (L, v)); A(wall(L, v), 'L%d_wall_%d' % (L, v)); A(sunwall(L, v), 'L%d_cliff_%d' % (L, v))
    for v in (0, 1): A(snow(v), 'snow_%d' % v)      # v0.82 山頂的霜雪
    A(ore(F.ORE['iron']), 'ore'); A(ore(F.ORE['copper']), 'ore_copper'); A(icetile(), 'ice'); A(metal(), 'metal'); A(bedrock(), 'bedrock')
    for n, g in (('titanium', True), ('gold', False), ('rare', True)): b = rock(4, 1) if n == 'rare' else None; A(ore(F.ORE[n], g, False, b), 'ore_' + n); A(ore(F.ORE[n], g, True, rock(4, 1) if n == 'rare' else None), 'ore_%s_locked' % n)
    art(furrow(130, '#8a4e36'), 'farm_tilled'); art(furrow(130, '#54302a'), 'farm_wet'); A(checker('#8a4638', '#5e2e2a'), 'floor_checker')
    p = Image.new('RGBA', (96, 96)); q = panel('#3a4258', 1); q2 = panel('#343c52', 5); [p.alpha_composite(q if (i + j) % 2 == 0 else q2, (i * 48, j * 48)) for i in (0, 1) for j in (0, 1)]; A(p, 'wall_panel')
    s = sandsheet(); [W(s.crop((x * 48, (7 - y) * 48, x * 48 + 48, (7 - y) * 48 + 48)), 'sand_%d_%d' % (x, y)) for x in range(8) for y in range(8)]; [W(s.crop((x * 48, 0, x * 48 + 48, 48)), 'sand_%d' % x) for x in range(4)]
    s = furrowsheet(); [W(s.crop((x * 48, (3 - y) * 48, x * 48 + 48, (3 - y) * 48 + 48)), 'soil_%d_%d' % (x, y)) for x in range(4) for y in range(4)]
    W(cliff(), 'cliff'); W(crater(), 'crater'); W(moss(), 'moss'); W(pebbles(), 'pebbles'); W(gravel(), 'gravel'); W(path(), 'path'); W(furrow(131, '#8a4e36'), 'farmland'); W(icetile(), 'ice'); W(panel('#8f9cb8', 1), 'metal'); W(glasswall(), 'glass_wall'); W(fence(), 'fence'); W(rail(True), 'fence_rail_h'); W(rail(False), 'fence_rail_v'); W(mesh(), 'metal_m0')
    for d in 'ensw': W(drift(d), 'drift_' + d)
    for k in 'dlru': W(guide(k), 'guide_' + k)
    for k in ('h', 'v', 'ne', 'nw', 'se', 'sw'): W(haz(k), 'haz_' + k)
    for i in range(23): W(scratch(panel(MB, i), i, MB, i % 3), 'metal_p%d' % i)
    for i in range(18): W(rust(i + 30), 'metal_r%d' % i)
    for i in range(3): W(crack(i + 60), 'metal_c%d' % i); W(rockbits(i), 'rocks_%d' % i); W(vface(i), 'vil_face_%d' % i)
    for i in range(4): W(vent(i + 70), 'metal_v%d' % i); W(grass(i), 'grass_%d' % i); W(vfloor(i), 'vil_floor_%d' % i)
    for i in range(10): W(scratch(panel(RB, i + 80), i, RB, i % 3), 'road_%d' % i)
    for i in range(2): W(flowers(i), 'flowers_%d' % i); W(water(i), 'water_%d' % i); W(vtop(i), 'vil_top_%d' % i); W(bricks('#6a7ab8', '#38427a', 24, 24, i), 'vil_path_%d' % i)
    for k in 'check concrete cyan grate lab orange pipe plate solar steel wood'.split(): W(floor(k), 'floor_' + k)
    W(track(True), 'track_h'); W(track(False), 'track_v'); W(pipe(True), 'pipe_h'); W(pipe(False), 'pipe_v')
    for k in ('h', 'v', 'en', 'es', 'wn', 'ws', 'post_h', 'post_v'): W(cwall(k), 'wall_c_' + k)
    for n, a, b, k in (('cream', '#efe4c8', '#a8683c', '#5a3c2c'), ('metal', '#aab2c6', '#5c667e', '#3a4258'), ('red', '#d0483e', '#7a2c2c', '#4a1c24'), ('white', '#f0f4f8', '#3aa88a', '#3a5460'), ('wood', '#c08a54', '#6a4228', '#4a2c1c')): W(inwall(a, b, k), 'wall_' + n)
    W(checker('#8a4638', '#5e2e2a'), 'floor_check'); W(panel('#3a4258', 1), 'wall_red')      # v0.81：白天的餐館跟晚上同一種地板和牆
    W(img(np.full((N, N), 3), ramp('#1e1620')), 'wall_dark')
if __name__ == '__main__': build()
