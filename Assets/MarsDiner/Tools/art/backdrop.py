"""出氣閘後的遠景（v0.83）：先做出立體的高度圖，再從斜上方看過去，所以山有稜線、溝、岩層和影子。

每個潛點一套：bg_<潛點>_sky 天空、_cloud 會飄的雲、_0 最遠～_2 最近的山、_3 平原上的沙丘和石頭。
每張圖左右接得起來。這裡一個像素就是一個大像素，不再放大。"""
from px import *
W, H = 2048, 512
BAY = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16. - .47

# ---------------------------------------------------------------- 雜訊（x 方向會循環）
def pn(X, Y, per, seed):
    """梯度雜訊。X 的單位是格子，每 per 格循環一次。"""
    r = np.random.default_rng(seed); g = r.uniform(0, 2 * np.pi, (256, per)); xi, yi = np.floor(X).astype(int), np.floor(Y).astype(int); u, v = X - xi, Y - yi
    def d(i, j): a = g[(yi + j) % 256, (xi + i) % per]; return np.cos(a) * (u - i) + np.sin(a) * (v - j)
    f = lambda t: t * t * t * (t * (t * 6 - 15) + 10); a = f(u); b = f(v)
    return ((d(0, 0) * (1 - a) + d(1, 0) * a) * (1 - b) + (d(0, 1) * (1 - a) + d(1, 1) * a) * b) * 1.5
def fbm(X, Z, size, seed, o=5, ridge=False, gain=.5):
    """size＝最大的起伏大約幾個像素寬。"""
    per = max(1, round(W / size)); s = 0; a = 1.; t = 0; w = 1.
    for i in range(o):
        p = per * 2 ** i; n = pn(X * p / W, Z * p / W + i * 17.3, p, seed + i)
        if ridge: n = (1 - np.abs(n) * 1.55).clip(0, 1) ** 2; s = s + a * n * w; w = (n * 1.6).clip(0, 1)
        else: s = s + a * n
        t += a; a *= gain
    return s / t
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def wrapd(X, c): return (X - c + W / 2) % W - W / 2
def terrace(h, step, k=5):
    """平台和懸崖：k 越大懸崖越陡。"""
    q = h / step; f = np.floor(q); return step * (f + ss(.5 - .5 / k, .5 + .5 / k, q - f) * .9 + (q - f) * .1)

# ---------------------------------------------------------------- 地形
class Land:
    def __init__(s, depth, seed): s.D = depth; s.seed = seed; s.X, s.Z = np.meshgrid(np.arange(W, dtype=float), np.arange(depth, dtype=float)); s.h = np.zeros((depth, W)); s.mat = np.zeros((depth, W), int); s.glow = np.zeros((depth, W), bool)
    def warp(s, k=26, size=150): return s.X + fbm(s.X, s.Z, size, s.seed + 900, 3) * k, s.Z + fbm(s.X, s.Z, size, s.seed + 950, 3) * k
    def ground(s, amp=5, size=90): s.h += (fbm(s.X, s.Z, size, s.seed + 1, 4) + .3) * amp
    def dunes(s, amp=5, wl=34, seed=3):
        """新月形的沙丘：迎風面緩、背風面陡。"""
        x, z = s.warp(40, 200); q = (x * round(W / wl) / W + z * .035) % 1; s.h += amp * np.where(q < .72, q / .72, (1 - q) / .28) * ss(-.25, .35, fbm(s.X, s.Z, 260, s.seed + seed, 2))
    def range(s, z0, wid, amp, size=170, seed=10, cover=.0, o=6, pw=1.25):
        """一整排山脈。cover 越小、山和山之間的缺口越多。"""
        x, z = s.warp(size * .22, size); r = fbm(x, z * 1.1, size, s.seed + seed, o, True); e = np.exp(-((s.Z - z0 - fbm(s.X, s.Z * 0, 300, s.seed + seed + 5, 2) * wid * .5) / wid) ** 2)
        m = ss(-.42 + cover, .38 + cover, fbm(s.X, s.Z * .2, size * 2.2, s.seed + seed + 7, 3) + .12); s.h = np.maximum(s.h, amp * (r ** pw * 1.25 + .12) * e * (.22 + .78 * m) + s.h * .4)
    def mesas(s, z0, wid, amp, size=190, seed=30, cut=.02, step=None, k=6):
        """平頂山：雜訊切出平台，邊緣有溝，一層一層往下。"""
        x, z = s.warp(size * .16, size * .5); n = fbm(x, z * 1.6, size, s.seed + seed, 3) + fbm(s.X, s.Z, 26, s.seed + seed + 3, 3, True) * .10 - np.abs(s.Z - z0) / wid * .55
        var = .62 + .5 * ss(-.4, .4, fbm(s.X, s.Z * 0 + 3, size * 1.1, s.seed + seed + 9, 2)); c = ss(cut, cut + .075, n) * .55 + ss(cut + .10, cut + .15, n) * .45; talus = ss(cut - .2, cut + .02, n) * .24
        s.h = np.maximum(s.h, amp * var * (c * .8 + talus) + s.h * .5 + fbm(s.X, s.Z, 40, s.seed + seed + 20, 3) * 2 * c)
    def spires(s, n, z0, z1, h0, h1, w=9, seed=50):
        r = np.random.default_rng(s.seed + seed)
        for _ in range(n):
            cx, cz, a, b = r.uniform(0, W), r.uniform(z0, z1), r.uniform(h0, h1), r.uniform(.6, 1.4) * w; d = np.hypot(wrapd(s.X, cx), (s.Z - cz) * 1.4) / b + fbm(s.X, s.Z, 18, s.seed + seed + 5, 2) * .5; s.h = np.maximum(s.h, a * (ss(1.05, .55, d) * .62 + ss(.75, .2, d) * .38) + ss(2.6, .9, d) * a * .16)
    def volcano(s, cx, cz, r, h, cal=.13, lava=0, gully=.1):
        dx, dz = wrapd(s.X, cx), (s.Z - cz) * 1.5; d = np.hypot(dx, dz) / r; a = np.arctan2(dz, dx); g = np.abs(np.sin(a * 11 + fbm(s.X, s.Z, 70, s.seed + 71, 3) * 5)) * gully * ss(.1, .4, d) * ss(1.05, .7, d)
        v = h * (np.clip(1 - d, 0, 1) ** 1.55 * 1.25 - g * .5) ; rim = h * (1 - cal) ** 1.55 * 1.25; v = np.where(d < cal, rim - h * .14 * ss(cal, cal * .4, d), v); s.h = np.maximum(s.h, v)
        if lava:
            for i in range(lava): b = -np.pi / 2 + (i - (lava - 1) / 2) * .62 + .1; q = np.abs((a - b - np.sin(d * 9 + i * 2) * .16 + np.pi) % (2 * np.pi) - np.pi) * d * r; m = (q < 2.6 - d * 1.6) & (d < .55 + .14 * (i % 3)) & (d > cal * .7); s.glow |= m
            s.glow |= d < cal * .62
    def craters(s, n, z0, z1, r0, r1, seed=60):
        r = np.random.default_rng(s.seed + seed)
        for _ in range(n): cx, cz, R = r.uniform(0, W), r.uniform(z0, z1), r.uniform(r0, r1); d = np.hypot(wrapd(s.X, cx), (s.Z - cz) * 1.0) / R; s.h += R * (.22 * np.exp(-((d - 1) / .22) ** 2) - .30 * ss(1, .45, d))
    def prisms(s, n, z0, z1, h0, h1, w, seed=80, mat=1, clump=1):
        """水晶柱：六角、有斜頂。"""
        r = np.random.default_rng(s.seed + seed)
        for _ in range(n):
            cx, cz = r.uniform(0, W), r.uniform(z0, z1)
            for j in range(clump):
                a = r.uniform(h0, h1) * (1 if j == 0 else r.uniform(.3, .75)); b = w * (.55 + .45 * a / h1); x0 = cx + (r.uniform(-1, 1) * w * 2.3 if j else 0); z0_ = cz + (r.uniform(-6, 6) if j else 0); dx, dz = wrapd(s.X, x0), (s.Z - z0_) * 1.1; d = np.maximum(np.abs(dx), np.abs(dx) * .5 + np.abs(dz) * .87) / b; k = r.choice((-1, 1)) * .22; v = s.h * 0 + a * (1 - np.clip(d - .35, 0, 1) * .42 + dx / b * k); m = d < 1; m &= v > s.h; s.h = np.where(m, v, s.h); s.mat[m] = mat + (dx[m] > b * .12)
    def pyramid(s, cx, cz, w, h, steps=6, mat=3):
        d = np.maximum(np.abs(wrapd(s.X, cx)), np.abs(s.Z - cz) * 1.2) / w; v = h * np.ceil(np.clip(1.08 - d, 0, 1) * steps) / steps; m = (d < 1.02) & (v > s.h); s.h = np.where(m, v, s.h); s.mat[m] = mat
    def tower(s, cx, cz, w, h, mat=3, top=.7):
        d = np.maximum(np.abs(wrapd(s.X, cx)), np.abs(s.Z - cz)) / w
        for q, a in ((1.35, .12), (1., .74), (top, .9), (top * .5, 1.)): m = (d < q) & (h * a > s.h); s.h = np.where(m, h * a, s.h); s.mat[m] = mat

def render(L, y0, tilt, pal, strata=(9, .9), snow=None, amb=.0, contrast=3.6, haze=None, hazes=(0., .0), fog=0, light=(-.62, .62, .48), shadow=.55, mats=None, glow=None, dith=.55, floor=None):
    """把高度圖變成圖。pal＝最暗到最亮的顏色；haze＝空氣的顏色，hazes＝近、遠各混多少；fog＝山腳的霧有幾個像素高。"""
    h = nd.gaussian_filter(L.h, .7, mode=('nearest', 'wrap')); D = L.D; yt = y0 - np.arange(D)[:, None] * tilt - h; cum = np.minimum.accumulate(yt, 0)
    hs = nd.gaussian_filter(L.h, 1.1, mode=('nearest', 'wrap')); gx = (np.roll(hs, -1, 1) - np.roll(hs, 1, 1)) / 2; gz = np.gradient(hs, axis=0); n = np.sqrt(gx * gx + gz * gz + 1); lx, ly, lz = np.array(light) / np.linalg.norm(light); lam = (-gx * lx + ly + gz * lz) / n      # z 往遠處增加，面向我們的坡 gz > 0
    sh = np.zeros_like(h, bool); sl = ly / abs(lx) * .62
    for d in list(range(2, 40, 2)) + list(range(40, 200, 6)): sh |= np.roll(h, d if lx < 0 else -d, 1) - d * sl > h + 1.2
    occ = np.clip((nd.gaussian_filter(h, 9, mode=('nearest', 'wrap')) - h) / 16, -.5, 1)      # 凹的地方暗一點
    Y = np.arange(H); idx = np.empty((H, W), int)
    for x in range(W): idx[:, x] = np.searchsorted(-cum[:, x], -Y, 'left')
    ok = idx < D; I = np.minimum(idx, D - 1); X = np.broadcast_to(np.arange(W), (H, W)); hh = y0 - I * tilt - Y[:, None]; hh = np.minimum(hh, L.h[I, X])       # 這個像素實際的高度
    t = .5 + (lam[I, X] - ly) * 1.05; t = np.where(sh[I, X], np.minimum(t, .5) - shadow * .33, t) - np.clip(occ[I, X], -.3, .8) * .28 + amb
    if strata: p, k = strata; q = hh + fbm(X, Y[:, None] * 1., 120, L.seed + 400, 2) * 9; r = np.random.default_rng(L.seed); B = r.uniform(-1, 1, 256); b = B[np.floor(q / p * 2.7).astype(int) % 256] * .6 + np.sin(q * 2 * np.pi / p / 2.3) * .4; st = ss(.5, 1.6, np.hypot(gx, gz)[I, X]); t = t + b * k * .13 * (.25 + .75 * st)
    n_ = len(pal); f = t * contrast + (n_ - 1) / 2 - contrast / 2 + BAY[Y[:, None] % 4, X % 4] * dith; k = np.clip(np.round(f), 0, n_ - 1).astype(int)
    m3 = nd.median_filter(k, 3, mode='wrap'); lone = np.abs(k - m3) > 1; k = np.where(lone, m3, k)       # 去掉孤單的雜點
    P = np.array([hx(c) for c in pal]); o = P[k]
    if snow:
        lvl, SP = snow; SP = np.array([hx(c) for c in SP]); g = np.hypot(gx, gz)[I, X]; s_ = (hh + fbm(X * 1., Y[:, None] * 1., 60, L.seed + 500, 3) * 26 - lvl) / 14 - np.clip(g - 1.1, 0, 2) * 1.4 > 0; j = np.clip(np.round(t * 3.4 + BAY[Y[:, None] % 4, X % 4] * .4), 0, len(SP) - 1).astype(int); o = np.where((s_ & (L.mat[I, X] == 0))[..., None], SP[j], o)
    if mats:
        M = np.where(L.mat[I, X] > 0, L.mat[I, X], np.where(L.h[np.minimum(I + 2, D - 1), X] - L.h[I, X] > 4, L.mat[np.minimum(I + 2, D - 1), X], 0))
        for a, p in mats.items(): p = np.array([hx(c) for c in p]); j = np.clip(np.round(t * (len(p) - 1) + .2), 0, len(p) - 1).astype(int); o = np.where((M == a)[..., None], p[j], o)
    zf = I / max(1, D - 1)
    if haze is not None:
        q = hazes[0] + (hazes[1] - hazes[0]) * zf
        if fog: q = q + (1 - q) * .75 * np.clip(1 - np.maximum(hh, 0) / fog, 0, 1) * ss(.12, .5, zf)
        q = np.clip(np.floor(q * 10 + BAY[Y[:, None] % 4, X % 4] + .5) / 10, 0, .95)[..., None]; o = o * (1 - q) + hx(haze) * q
    if glow:
        g = L.glow[I, X]; e = nd.binary_dilation(g, iterations=2) & ~g; o = np.where(g[..., None], np.array([hx(c) for c in glow])[np.clip(np.round(1 + fbm(X * 1., Y[:, None] * 1., 16, 5, 2) * 2.4), 0, 2).astype(int)], o); o = np.where((e & ok)[..., None], o * .55 + hx(glow[0]) * .45, o)
    if floor:       # 最靠近我們的地面慢慢變成平原的顏色，接縫才不會是一條直線
        c, px = floor; q = np.clip((1 - I / px) * 1.5, 0, 1) * ss(9, 2, hh); q = np.clip(np.floor(q * 8 + BAY[Y[:, None] % 4, X % 4] + .5) / 8, 0, 1)[..., None]; o = o * (1 - q) + np.array(c) * q
    im = np.zeros((H, W, 4), np.uint8); im[..., :3] = np.clip(o, 0, 255); im[..., 3] = np.where(ok, 255, 0); return Image.fromarray(im, 'RGBA')

# ---------------------------------------------------------------- 天空
def sky(stops, steps=26, stars=0, seed=1, ymax=300):
    y, x = np.mgrid[0:H, 0:W]; b = BAY[y % 4, x % 4]; t = np.clip(np.round(y / (H - 1) * steps + b * 1.0) / steps, 0, 1); lut = []
    for i in range(steps + 1):
        q = i / steps
        for (a, c0), (z, c1) in zip(stops, stops[1:]):
            if a <= q <= z: lut.append(mix(c0, c1, (q - a) / (z - a))); break
    o = np.zeros((H, W, 4), np.uint8); o[..., 3] = 255; o[..., :3] = np.array(lut)[np.round(t * steps).astype(int)]
    r = np.random.default_rng(seed)
    for _ in range(stars):
        sx, sy = int(r.integers(2, W - 2)), int(r.integers(0, ymax) * r.random() ** .5); c = hx(r.choice(('#ffffff', '#ffe8d0', '#c8dcff'))); f = 1 - sy / ymax; base = o[sy, sx, :3].astype(float); o[sy, sx, :3] = base + (c - base) * f
        if r.random() < .12: 
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if 0 <= sy + dy < H: o[sy + dy, sx + dx, :3] = base + (c - base) * f * .45
    return o
def add(o, m, col): m = np.clip(m, 0, 1)[..., None]; o[..., :3] = np.clip(o[..., :3] * (1 - m) + hx(col) * m, 0, 255)
def halo(o, cx, cy, r, col, a=.6, n=7):
    y, x = np.mgrid[0:H, 0:W]; d = np.hypot(wrapd(x, cx), y - cy) / r; add(o, np.clip(np.floor((1 - d) * n + BAY[y % 4, x % 4] + .47), 0, n) / n * a, col)
def disc(o, cx, cy, r, col): y, x = np.mgrid[0:H, 0:W]; add(o, np.hypot(wrapd(x, cx), y - cy) < r, col)
def moon(o, cx, cy, r, pal, seed=1, squash=1.):
    """有坑洞的月亮，左上受光。"""
    y, x = np.mgrid[-int(r) - 2:int(r) + 3, -int(r) - 2:int(r) + 3] / 1.; q = np.hypot(x, y / squash) / r + fbm(x + 40, y + 40, 14, seed, 2) * .16 * (squash < 1); z = np.sqrt(np.clip(1 - q * q, 0, 1)); t = (-x / r * .6 - y / r * .55 + z * .55); R = np.random.default_rng(seed)
    for _ in range(int(r * .7)): a, b, c = R.uniform(-.8, .8) * r, R.uniform(-.8, .8) * r, R.uniform(.08, .24) * r; d = np.hypot(x - a, y - b) / c; t = t + np.where(d < 1, ((x - a) + (y - b)) / c * .28 - .10, 0)
    k = np.clip(np.round(t * (len(pal) - 1) + BAY[y.astype(int) % 4, x.astype(int) % 4] * .5), 0, len(pal) - 1).astype(int); P = np.array([hx(c) for c in pal])[k]; ys, xs = np.nonzero(q < 1); o[ys + int(cy) - int(r) - 2, (xs + int(cx) - int(r) - 2) % W, :3] = P[ys, xs]
def clouds(pal, seed, dens=.0, y0=40, y1=300, stretch=5.5, size=230, puff=.0, alpha=(120, 190, 235)):
    """拉長的薄雲：上緣亮、下緣暗。"""
    y, x = np.mgrid[0:H, 0:W] * 1.; n = fbm(x, y * stretch, size, seed, 6) + puff * fbm(x, y * 1.8, 60, seed + 9, 4); e = ss(y0, y0 + 60, y) * ss(y1, y1 - 90, y); v = n * 1.5 + dens - (1 - e) * .9; up = nd.shift(v, (4, 0), mode='nearest'); lit = np.clip((v - up) * 5 + .45, 0, 1); lv = np.floor(np.clip(v * 6, 0, 3) + BAY[(y % 4).astype(int), (x % 4).astype(int)] * .8 + .3); k = np.clip(np.round(lit * (len(pal) - 1) + BAY[(y % 4).astype(int), (x % 4).astype(int)] * .6), 0, len(pal) - 1).astype(int)
    o = np.zeros((H, W, 4), np.uint8); o[..., :3] = np.array([hx(c) for c in pal])[k]; o[..., 3] = np.array((0,) + tuple(alpha))[np.clip(lv, 0, 3).astype(int)]; return o

def out(im, n):
    im = Image.fromarray(im, 'RGBA') if isinstance(im, np.ndarray) else im; save(im, 'Art', n, fine=True)
def cut(im, h): return im.crop((0, H - h, W, H))

# ---------------------------------------------------------------- 六個潛點
U = (.28, .245, .215, .125)              # 每一層一個像素是幾個世界單位（跟 DivePhase.BuildBackdrop 一樣）
B = (72, 57, 42, 4)                     # 每一層的地面在圖裡離下緣幾個像素
def rp(c, span=1., n=8, dark=None, light=None):
    """從一個顏色長出一條 n 階的色階。"""
    R = ramp(c, span * 6 / n * 1.15, n); k = n // 2 - 3
    return ['#%02x%02x%02x' % tuple(int(v) for v in (mix(R[i], dark, .5 * (1 - i / 3)) if dark and i < 3 else mix(R[i], light, .5 * (i - n + 4) / 3) if light and i > n - 4 else R[i])) for i in range(n)]
FLOOR = dict(main=(183, 102, 62), icelake=(193, 218, 232), temple=(72, 122, 84), lavatube=(72, 42, 47), canyon=(189, 111, 67), core=(76, 56, 124))      # 每張 d_plain 的平均色
NOW = 'main'
def layer(L, i, pal, tilt=.13, **kw): return render(L, H - B[i], tilt, pal, floor=(FLOOR[NOW], (0, 0, 110, 40)[i]) if i > 1 else None, **kw)

def main_():
    s = sky([(0, '#6e3a52'), (.22, '#a8544e'), (.45, '#d8845a'), (.68, '#f2b67c'), (.86, '#fbdcae'), (1, '#fbdcae')], 30, 60, 3, 150); cx, cy = 1180, 292
    halo(s, cx, cy, 190, '#ffe6b8', .42, 9); halo(s, cx, cy, 74, '#cfe4f4', .55, 6); disc(s, cx, cy, 13, '#fffaf0'); moon(s, 560, 150, 19, ('#a86a68', '#c88a7c', '#e4ae94', '#f6d0b0'), 3, .82); moon(s, 1640, 96, 7, ('#a86a68', '#d89a88', '#f0c4a8'), 5, .9)
    c = clouds(('#c86e5c', '#e89a74', '#f8c698', '#ffe8c4'), 11, -.12, 60, 330)
    L = Land(330, 100); L.ground(6, 160); L.volcano(330, 215, 300, 150, .12); L.range(170, 70, 92, 230, 12, .12); L.range(70, 40, 46, 150, 14, -.05); a = layer(L, 0, rp('#c87a5c', .8, 8, '#8a4a60', '#ffd8a0'), haze='#f0b482', hazes=(.42, .70), fog=16, contrast=5, strata=(11, .7))
    L = Land(300, 200); L.ground(6, 130); L.range(190, 60, 98, 190, 10, .0); L.mesas(110, 90, 66, 240, 30, .06); b = layer(L, 1, rp('#b45c3c', .95, 8, '#5a2440', '#ffc078'), haze='#e89c6c', hazes=(.16, .46), fog=14, contrast=5.4, strata=(8, 1.))
    L = Land(260, 300); L.ground(5, 110); L.dunes(3, 40); L.mesas(150, 95, 66, 210, 30, .13); L.spires(13, 40, 150, 26, 58, 9); L.craters(9, 20, 110, 9, 20); d = layer(L, 2, rp('#a0452a', 1.05, 8, '#3c1430', '#ffb060'), haze='#d8875a', hazes=(.10, .34), fog=10, contrast=5.6, strata=(6, 1.2))
    return s, c, a, b, d, near(400, '#b05a34', '#4a1c2c', '#f4b070')
def near(seed, base, dark, light, extra=None, **kw):
    L = Land(110, seed); L.ground(3, 90); L.dunes(9, 95, 4); r = np.random.default_rng(seed)
    for _ in range(70): cx, cz, R = r.uniform(0, W), r.uniform(6, 90), r.uniform(1.5, 7) ** 1.0; dd = np.hypot(wrapd(L.X, cx), (L.Z - cz) * 1.6) / R + fbm(L.X, L.Z, 12, seed + 3, 2) * .4; L.h = np.maximum(L.h, L.h * (dd >= 1) + (dd < 1) * (L.h + R * 1.1 * np.sqrt(np.clip(1 - dd * dd, 0, 1))))
    L.h *= ss(0, 14, L.Z) * ss(110, 80, L.Z)
    if extra: extra(L)
    return layer(L, 3, rp(base, .9, 8, dark, light), .10, contrast=5, strata=None, **kw)
def aurora(o, y0, h, cols, seed, a=.5):
    y, x = np.mgrid[0:H, 0:W] * 1.
    for i, c in enumerate(cols): m = y0 + i * h * .45 + fbm(x, x * 0 + i * 7, 420, seed + i, 3) * h * .9; d = (y - m) / h; v = np.where(d < 0, ss(-1.1, 0, d), ss(.16, 0, d)) * ss(-.25, .35, fbm(x, x * 0 + 9, 300, seed + 20 + i, 2)) * (.72 + .5 * fbm(x, y * .05, 26, seed + 30 + i, 2)); add(o, np.floor(np.clip(v, 0, 1) * 7 + BAY[y.astype(int) % 4, x.astype(int) % 4] + .47) / 7 * a, c)
def icelake():
    s = sky([(0, '#1c2c5c'), (.25, '#3a5c94'), (.5, '#7aa8cc'), (.7, '#bcdce6'), (.86, '#f6e4d4'), (1, '#f6e4d4')], 30, 150, 5, 230); aurora(s, 120, 90, ('#6af0c0', '#8ab8ff'), 7, .55); halo(s, 700, 300, 170, '#fff0dc', .5, 9); disc(s, 700, 300, 11, '#ffffff'); moon(s, 1480, 110, 16, ('#6a7ca4', '#93a6c8', '#c4d2e4', '#eef4fa'), 3, .85)
    c = clouds(('#8ab0d0', '#b4d2e4', '#dcecf4', '#ffffff'), 21, -.10, 80, 335); SN = ('#6f9cc8', '#a4c8e2', '#d2e8f4', '#f2fafe', '#ffffff')
    L = Land(330, 110); L.ground(6, 160); L.range(190, 80, 118, 210, 12, .16); L.range(80, 46, 60, 140, 14, .0); a = layer(L, 0, rp('#7896b8', .8, 8, '#4a5c94', '#e8f4fc'), haze='#c4dce8', hazes=(.34, .62), fog=18, contrast=5, strata=(12, .5), snow=(30, SN))
    L = Land(300, 210); L.ground(6, 130); L.range(200, 66, 116, 200, 10, .02); L.range(100, 40, 52, 120, 16, -.12); b = layer(L, 1, rp('#54789e', .95, 8, '#2a3a70', '#cfe6f4'), haze='#aecde0', hazes=(.12, .42), fog=14, contrast=5.4, strata=(9, .8), snow=(34, SN))
    L = Land(260, 310); L.ground(5, 110); L.dunes(3, 60); L.mesas(150, 92, 56, 200, 30, .11); L.spires(16, 30, 150, 14, 40, 10); d = layer(L, 2, rp('#6fb4d8', 1.05, 8, '#1f4a86', '#e8fbff'), haze='#b8dcea', hazes=(.06, .32), fog=10, contrast=5.4, strata=(5, 1.3), snow=(40, SN))
    return s, c, a, b, d, near(410, '#c4dcea', '#7aa0c8', '#ffffff')
def temple():
    s = sky([(0, '#10283c'), (.25, '#1f5058'), (.5, '#4c8c78'), (.72, '#a4c890'), (.88, '#eee8b0'), (1, '#eee8b0')], 30, 120, 6, 210); halo(s, 1300, 285, 210, '#fff4b8', .5, 9); disc(s, 1300, 285, 14, '#fffde8'); moon(s, 420, 120, 24, ('#3e6a68', '#64988a', '#9cc8a4', '#d8ecc0'), 4, .86); c = clouds(('#5c9484', '#8cbc98', '#c4dca8', '#f4f4c8'), 31, -.10, 70, 335)
    ST = ('#1c3c40', '#2c5a54', '#47806a', '#74a882', '#b0cf98', '#e8efb8'); CR = ('#1f6a78', '#38a89c', '#7ce4bc', '#d8ffe0'); CD = ('#144a5c', '#1f7480', '#38a89c', '#7ce4bc')
    L = Land(330, 120); L.ground(6, 160); L.range(200, 70, 88, 220, 12, .06); L.pyramid(760, 140, 120, 128, 9); L.pyramid(1640, 170, 90, 96, 8); L.tower(1000, 120, 15, 128); L.tower(1420, 130, 13, 104); a = layer(L, 0, rp('#6c9c80', .8, 8, '#2c5a68', '#e4ecb0'), haze='#b4d098', hazes=(.40, .66), fog=18, contrast=5, strata=(11, .6), mats={3: ST})
    L = Land(300, 220); L.ground(6, 130); L.range(210, 60, 84, 180, 10, -.04); L.mesas(120, 80, 50, 220, 30, .10); L.pyramid(300, 110, 76, 92, 8); L.tower(180, 80, 11, 96); L.tower(420, 74, 11, 80); L.tower(1180, 90, 13, 118); L.tower(1250, 84, 9, 66); L.prisms(9, 40, 170, 40, 78, 9, 81, 1, 3); b = layer(L, 1, rp('#3e7a5c', .95, 8, '#123c48', '#c8dc90'), haze='#8cba8c', hazes=(.16, .42), fog=14, contrast=5.4, strata=(8, .9), mats={3: ST, 1: CR, 2: CD})
    L = Land(260, 320); L.ground(5, 110); L.dunes(2, 50); L.mesas(170, 80, 46, 200, 30, .14); r = np.random.default_rng(5); [L.tower(x, 60 + 60 * r.random(), 7 + 3 * r.random(), 26 + 40 * r.random(), 3, .9) for x in r.uniform(0, W, 15)]; [L.pyramid(x, 90, 44, 46, 6) for x in (560, 1540)]; L.prisms(13, 24, 150, 22, 58, 8, 82, 1, 4); d = layer(L, 2, rp('#2c6048', 1.05, 8, '#0c2c3a', '#a4d078'), haze='#6ca484', hazes=(.10, .32), fog=10, contrast=5.4, strata=(6, 1.), mats={3: ('#143034', '#23504a', '#3c7460', '#649c78', '#a0c88c', '#dcecb0'), 1: CR, 2: CD})
    return s, c, a, b, d, near(420, '#4a7c54', '#1c4448', '#c0dc8c', lambda L: L.prisms(8, 20, 80, 8, 18, 4, 83, 1, 3), mats={1: CR, 2: CD})
def lavatube():
    s = sky([(0, '#120c1c'), (.25, '#32142a'), (.5, '#6c2230'), (.7, '#b84430'), (.86, '#f08a3c'), (1, '#f8a848')], 30, 70, 7, 170); LV = ('#ff5a1c', '#ffa030', '#fff0a0')
    for x, y, r_ in ((620, 214, 150), (1570, 262, 100)): halo(s, x, y, r_, '#ff8a3a', .6, 8)
    c = clouds(('#24141e', '#4a2028', '#843030', '#d86038'), 41, .02, 30, 320, 3.6, 260, .5)
    L = Land(330, 130); L.ground(6, 160); L.volcano(620, 190, 330, 196, .11, 5, .14); L.volcano(1570, 210, 250, 138, .13, 3, .14); L.range(80, 44, 48, 150, 14, .0); a = layer(L, 0, rp('#7a3c3c', .85, 8, '#2a1428', '#f09050'), haze='#a8443a', hazes=(.26, .5), fog=22, contrast=5, strata=(12, .4), glow=LV)
    L = Land(300, 230); L.ground(6, 130); L.range(200, 60, 92, 170, 10, -.04); L.volcano(1080, 130, 170, 104, .15, 3, .16); L.glow |= (np.abs(fbm(L.X, L.Z * 1.5, 170, 77, 3)) < .022) & (L.h < 12); b = layer(L, 1, rp('#54303a', .95, 8, '#180c1c', '#e0703c'), haze='#803038', hazes=(.12, .38), fog=16, contrast=5.4, strata=(8, .7), glow=LV)
    L = Land(260, 330); L.ground(5, 110); L.mesas(165, 80, 50, 180, 30, .12, k=9); L.spires(30, 30, 150, 16, 58, 7); L.glow |= (np.abs(fbm(L.X, L.Z * 1.6, 150, 78, 3)) < .026) & (L.h < 10); d = layer(L, 2, rp('#40282f', 1.05, 8, '#100814', '#c85a34'), haze='#5c2430', hazes=(.05, .28), fog=8, contrast=5.4, strata=(5, .8), glow=LV)
    return s, c, a, b, d, near(430, '#4a2c30', '#180c18', '#a85038', lambda L: L.glow.__ior__((np.abs(fbm(L.X, L.Z * 1.6, 120, 79, 3)) < .03) & (L.h < 5) & (L.Z > 12)), glow=LV)
def canyon():
    s = sky([(0, '#3c5c84'), (.22, '#7898a4'), (.45, '#c8c0a0'), (.68, '#f6d490'), (.86, '#fff0c0'), (1, '#fff0c0')], 30, 0, 8); halo(s, 420, 270, 240, '#fff8d8', .6, 10); disc(s, 420, 270, 15, '#ffffff'); moon(s, 1240, 90, 13, ('#8aa0a8', '#b4c0b4', '#e0dcc0'), 5, .85); c = clouds(('#d8a878', '#f0c890', '#fce4b4', '#fffae0'), 51, -.04, 60, 340)
    L = Land(330, 140); L.ground(6, 160); L.mesas(170, 150, 128, 330, 30, -.02, k=5); a = layer(L, 0, rp('#d89868', .8, 8, '#a06070', '#ffe8b0'), haze='#fadca0', hazes=(.42, .72), fog=34, contrast=5, strata=(14, 1.))
    L = Land(300, 240); L.ground(6, 130); L.mesas(150, 120, 112, 280, 30, .03, k=6); L.spires(9, 40, 110, 40, 80, 10); b = layer(L, 1, rp('#c87440', .95, 8, '#70304c', '#ffd08a'), haze='#f2c484', hazes=(.16, .5), fog=30, contrast=5.4, strata=(10, 1.4))
    L = Land(260, 340); L.ground(5, 110); L.dunes(3, 44); L.mesas(165, 90, 84, 230, 30, .09, k=7); L.spires(34, 26, 150, 22, 66, 8); d = layer(L, 2, rp('#b4562c', 1.05, 8, '#481834', '#ffbc6c'), haze='#e8a868', hazes=(.08, .36), fog=16, contrast=5.6, strata=(7, 1.7))
    return s, c, a, b, d, near(440, '#c07040', '#5a2434', '#ffd08c')
def core():
    s = sky([(0, '#0a0820'), (.3, '#1c1244'), (.55, '#40226c'), (.75, '#7c3c90'), (.88, '#c470a4'), (1, '#e498b0')], 30, 420, 9, 330); aurora(s, 150, 110, ('#a060ff', '#50c0ff'), 17, .42); halo(s, 980, 190, 160, '#c8a0ff', .4, 8); moon(s, 980, 190, 58, ('#3c2a6c', '#5c4292', '#8668b8', '#b498d8', '#e0ccf4', '#fff4ff'), 6); moon(s, 1500, 90, 12, ('#5c4a80', '#947cb0', '#d0bce0'), 7, .84)
    c = clouds(('#4a2c78', '#74449c', '#a868b8', '#e8a0cc'), 61, -.14, 90, 335); C1 = ('#5a2c9c', '#8c50d8', '#c490f8', '#f8e4ff'); C2 = ('#3a1c78', '#5a2c9c', '#8c50d8', '#c490f8'); 
    L = Land(330, 150); L.ground(6, 160); L.range(200, 74, 104, 190, 12, .04); L.prisms(9, 60, 200, 80, 150, 16, 81, 1, 4); a = layer(L, 0, rp('#684c94', .85, 8, '#2c1c5c', '#e0a8dc'), haze='#9c5ca4', hazes=(.34, .6), fog=20, contrast=5, strata=(12, .5), mats={1: C1, 2: C2})
    L = Land(300, 250); L.ground(6, 130); L.range(205, 60, 100, 160, 10, -.02); L.prisms(12, 40, 170, 50, 104, 11, 82, 1, 5); b = layer(L, 1, rp('#4c3878', .95, 8, '#1a1044', '#c888d0'), haze='#744490', hazes=(.14, .42), fog=14, contrast=5.4, strata=(8, .7), mats={1: C1, 2: C2})
    L = Land(260, 350); L.ground(5, 110); L.mesas(170, 84, 48, 190, 30, .12); L.spires(12, 30, 150, 20, 50, 8); L.prisms(20, 22, 150, 24, 66, 8, 83, 1, 5); d = layer(L, 2, rp('#3a2c64', 1.05, 8, '#100a30', '#a868c0'), haze='#54347c', hazes=(.08, .32), fog=10, contrast=5.4, strata=(5, .9), mats={1: ('#2c6cc0', '#4ca8f0', '#98e0ff', '#f0fcff'), 2: ('#2048a0', '#2c6cc0', '#4ca8f0', '#98e0ff')})
    return s, c, a, b, d, near(450, '#4c3a80', '#1c1444', '#b080d0', lambda L: L.prisms(9, 20, 80, 8, 20, 4, 84, 1, 3), mats={1: C1, 2: C2})
SITES = dict(main=main_, icelake=icelake, temple=temple, lavatube=lavatube, canyon=canyon, core=core)
PLAIN = dict(icelake='#c4dcea', temple='#4a7c54', lavatube='#4a2c30', canyon='#c07040', core='#4c3a80')
def plains(n):
    """每個潛點的沙地：跟赤岩同一張花紋，換顏色。"""
    import rooms; a = np.array(rooms.plain().convert('RGB')).astype(int); u, inv = np.unique(a.reshape(-1, 3), axis=0, return_inverse=True); l = u @ np.array([.3, .59, .11]); l0 = np.median((a @ np.array([.3, .59, .11])).ravel()); P = ramp(PLAIN[n], .8); k = np.clip(3 + (l - l0) / 14, 0, 5); q = np.array([P[int(round(v))] for v in k]); art(Image.fromarray(q[inv.ravel()].reshape(a.shape).astype(np.uint8)).convert('RGBA'), 'd_plain_' + n)
def build(names=None):
    global NOW
    for n in names or SITES:
        NOW = n
        if n in PLAIN: plains(n)
        s, c, *ls = SITES[n](); out(s, 'bg_%s_sky' % n); out(c[:340], 'bg_%s_cloud' % n)
        for i, im in enumerate(ls): top = im.getbbox()[1]; h = min(H, -(-(H - top + 4) // 32) * 32); out(cut(im, h), 'bg_%s_%d' % (n, i))
if __name__ == '__main__':
    import sys; build(sys.argv[1:])
