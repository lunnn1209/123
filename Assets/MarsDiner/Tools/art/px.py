"""火星餐館的畫圖工具（v0.79）：全部的美術圖都由 Tools/art 的程式畫出來，畫風才會一致。

畫法：每一塊形狀先當成「鼓起來的面」算出受光（光從左上方來），再壓成幾個固定色階，最後描邊。
座標單位＝成品像素，可以用小數。1 格＝48 像素。
"""
import math, os
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.join(HERE, '..', '..', 'Resources')
S = 4                                   # 遮罩用 4 倍大畫，邊緣才準
Z = 2                                   # 一個像素佔幾格座標。座標永遠是 1 格＝48，Z＝2 就是 1 格 24 個像素；Z 越大像素越粗
G = 1. / Z
INK = np.array([22, 16, 30.])           # 最深的描邊色

# ---------------------------------------------------------------- 顏色
def hx(s):
    s = s.lstrip('#'); return np.array([int(s[i:i + 2], 16) for i in (0, 2, 4)], float)
def _lin(c): c = np.asarray(c, float) / 255; return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def _srgb(c): c = np.clip(c, 0, 1); return np.clip(np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055) * 255, 0, 255)
_M1 = np.array([[.4122214708, .5363325363, .0514459929], [.2119034982, .6806995451, .1073969566], [.0883024619, .2817188376, .6299787005]])
_M2 = np.array([[.2104542553, .7936177850, -.0040720468], [1.9779984951, -2.4285922050, .4505937099], [.0259040371, .7827717662, -.8086757660]])
def lab(c): return _M2 @ np.cbrt(_M1 @ _lin(c))
def unlab(l): return _srgb(np.linalg.inv(_M1) @ (np.linalg.inv(_M2) @ l) ** 3)
def mix(a, b, t):
    a = hx(a) if isinstance(a, str) else a; b = hx(b) if isinstance(b, str) else b
    return unlab(lab(a) * (1 - t) + lab(b) * t)
_cache = {}
def ramp(base, span=1., n=6):
    """六階色：第 0 階最暗、第 3 階是原色、第 5 階最亮。暗部偏紫、亮部偏黃，比單純加黑加白有顏色。"""
    if isinstance(base, list): return base
    if not isinstance(base, str): base = '#%02x%02x%02x' % tuple(int(round(v)) for v in base)
    k = (base, span, n)
    if k in _cache: return _cache[k]
    L = lab(hx(base)); C, H = math.hypot(L[1], L[2]), math.atan2(L[2], L[1]); out = []
    for i in range(n):
        d = i - 3
        l = L[0] + (d * .085 if d < 0 else d * .062) * span
        c = C * (1 + (.10 * d if d < 0 else -.10 * d)) + (.010 * -d if d < 0 else 0)
        tgt = math.radians(300 if d < 0 else 95); dh = (tgt - H + math.pi) % (2 * math.pi) - math.pi
        h = H + dh * abs(d) * (.055 if d < 0 else .05) if C > .015 else (tgt if d < 0 else H)
        out.append(unlab(np.array([min(max(l, .1), .985), c * math.cos(h), c * math.sin(h)])))
    _cache[k] = out; return out

# ---------------------------------------------------------------- 形狀（回傳點）
def ell(cx, cy, rx, ry=None, rot=0, n=48):
    ry = rx if ry is None else ry; a = math.radians(rot); r = []
    for i in range(n):
        t = 2 * math.pi * i / n; x, y = rx * math.cos(t), ry * math.sin(t)
        r.append((cx + x * math.cos(a) - y * math.sin(a), cy + x * math.sin(a) + y * math.cos(a)))
    return r
def rrect(x0, y0, x1, y1, r=0):
    r = min(r, (x1 - x0) / 2, (y1 - y0) / 2)
    if r <= 0: return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
    p = []
    for cx, cy, a in ((x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)):
        for i in range(7): t = math.radians(a + 15 * i); p.append((cx + r * math.cos(t), cy + r * math.sin(t)))
    return p
def smooth(pts, closed=True, k=8):
    """把幾個控制點連成圓滑的曲線。"""
    n = len(pts); out = []
    for i in range(n if closed else n - 1):
        g = (lambda j: pts[j % n]) if closed else (lambda j: pts[min(max(j, 0), n - 1)])
        p0, p1, p2, p3 = g(i - 1), g(i), g(i + 1), g(i + 2)
        for s in range(k):
            t = s / k
            out.append(tuple(.5 * (2 * p1[a] + (p2[a] - p0[a]) * t + (2 * p0[a] - 5 * p1[a] + 4 * p2[a] - p3[a]) * t * t + (3 * p1[a] - p0[a] - 3 * p2[a] + p3[a]) * t ** 3) for a in (0, 1)))
    if not closed: out.append(tuple(pts[-1]))
    return out
def limb(pts, w0, w1=None, curve=True):
    """有粗細的線：手臂、觸手、管子。"""
    w1 = w0 if w1 is None else w1; p = smooth(pts, False) if curve and len(pts) > 2 else list(pts)
    n = len(p); shapes = []
    for i, (x, y) in enumerate(p): shapes.append((x, y, (w0 + (w1 - w0) * i / max(1, n - 1)) / 2))
    return ('limb', shapes)
def star(cx, cy, r, r2, n=5, rot=-90):
    return [(cx + (r if i % 2 == 0 else r2) * math.cos(math.radians(rot + 180 * i / n)), cy + (r if i % 2 == 0 else r2) * math.sin(math.radians(rot + 180 * i / n))) for i in range(2 * n)]
def mirror(pts, cx): return [(2 * cx - x, y) for x, y in pts]

class Px:
    LIGHT = np.array([-.52, -.68, .60]); LIGHT = LIGHT / np.linalg.norm(LIGHT)
    def __init__(s, w, h, k=1., dx=0, dy=0, pad=False):
        """pad：東西畫到離邊 1 格的時候，縮一點點讓描邊放得下（貼齊下緣）。"""
        s.W, s.H = w, h; w, h = -int(-w * G // 1), -int(-h * G // 1); s.w, s.h, s.k = w, h, k * G; s.ox = s.oy = 0.
        if pad and Z > 1: f = min((w - 2) / (s.W - 2), (h - 2) / (s.H - 2)) / G; s.k *= f; s.ox = w / 2 - s.W / 2 * G * f; s.oy = h - 1 - (s.H - 1) * G * f
        s.rid = -np.ones((h, w), int); s.idx = np.zeros((h, w), int); s.ramps = []; s.ov = {}; s.dx, s.dy = dx, dy
        s.noline = np.zeros((h, w), bool)
    # ---- 遮罩
    def mask(s, shp):
        """形狀 → S 倍大的布林遮罩。shp 可以是點、limb、遮罩，或一串形狀（聯集）。"""
        if isinstance(shp, np.ndarray): return shp
        im = Image.new('L', (s.w * S, s.h * S)); d = ImageDraw.Draw(im); s._draw(d, shp); return np.array(im) > 0
    def _draw(s, d, shp):
        f = lambda x, y: (((x + s.dx) * s.k + s.ox) * S - .5, ((y + s.dy) * s.k + s.oy) * S - .5)
        if isinstance(shp, tuple) and shp[0] == 'limb':
            q = shp[1]
            for i, (x, y, r) in enumerate(q):
                X, Y = f(x, y); R = max(r * s.k, .56 if Z > 1 else 0) * S; d.ellipse((X - R, Y - R, X + R, Y + R), fill=255)
                if i:
                    x0, y0, r0 = q[i - 1]; a = math.atan2(y - y0, x - x0) + math.pi / 2; c_, s_ = math.cos(a), math.sin(a); mn = .56 / s.k if Z > 1 else 0; r0, r = max(r0, mn), max(r, mn)
                    d.polygon([f(x0 + c_ * r0, y0 + s_ * r0), f(x + c_ * r, y + s_ * r), f(x - c_ * r, y - s_ * r), f(x0 - c_ * r0, y0 - s_ * r0)], fill=255)
        elif shp and isinstance(shp[0], (int, float)): d.ellipse([v for p in (f(shp[0] - shp[2], shp[1] - shp[3]), f(shp[0] + shp[2], shp[1] + shp[3])) for v in p], fill=255)
        elif shp and isinstance(shp[0], tuple) and isinstance(shp[0][0], (int, float)): d.polygon([f(*p) for p in shp], fill=255)
        else:
            for q in shp: s._draw(d, q)
    @staticmethod
    def cover(m): h, w = m.shape; return m.reshape(h // S, S, w // S, S).mean((1, 3))
    # ---- 上色
    def fill(s, shp, base, shade='round', depth=6., bias=0., line=True, ao=True, clip=None, span=1., lo=0, hi=5, soft=.8, thr=.5 if Z == 1 else .44, gain=1.):
        """shade：round 鼓起來、flat 平的、v 上亮下暗、cyl 直的圓柱、hcyl 橫的圓柱。bias＋1＝整塊亮一階。clip＝只畫在這個形狀裡面。"""
        m = s.mask(shp)
        if clip is not None: m = m & s.mask(clip)
        r_, c_ = np.flatnonzero(m.any(1)), np.flatnonzero(m.any(0))
        if len(r_) == 0: return m
        # 只算這一塊附近，大張的圖才不會慢
        y0, y1 = max(0, r_[0] // S - 2), min(s.h, r_[-1] // S + 3); x0, x1 = max(0, c_[0] // S - 2), min(s.w, c_[-1] // S + 3); h, w = y1 - y0, x1 - x0; q_ = m[y0 * S:y1 * S, x0 * S:x1 * S]
        M = s.cover(q_) >= thr; RID, IDX = s.rid[y0:y1, x0:x1], s.idx[y0:y1, x0:x1]
        if not M.any(): return m
        r = ramp(base, span); rid = len(s.ramps); s.ramps.append(r)
        ys, xs = np.nonzero(M)
        if shade == 'flat': t = np.full(M.shape, 3.)
        elif shade == 'v':
            g = (np.arange(h) - ys.min()) / max(1, ys.max() - ys.min()); t = np.repeat((4.3 - 2.6 * g)[:, None], w, 1)
        elif shade in ('cyl', 'hcyl'):
            ax = 0 if shade == 'cyl' else 1; P, a0, a1 = (np.arange(w), xs.min(), xs.max()) if ax == 0 else (np.arange(h), ys.min(), ys.max())
            g = np.clip((P - a0 + .5) / max(1, a1 - a0 + 1), 0, 1); f = 4.6 - 4.4 * np.abs(g - .30) ** 1.15 / .62; t = np.repeat(f[None, :], h, 0) if ax == 0 else np.repeat(f[:, None], w, 1)
        else:
            pad = np.pad(q_, S * 2); d = nd.distance_transform_edt(pad) / S; R = min(depth * s.k, d.max()); q = np.clip(d, 0, R)
            H = np.sqrt(np.maximum(R * R - (R - q) ** 2, 0)); H = nd.gaussian_filter(H, soft * S)
            gy, gx = np.gradient(H, 1 / S); nz = 1 / np.sqrt(gx * gx + gy * gy + 1); v = (-gx * s.LIGHT[0] - gy * s.LIGHT[1] + s.LIGHT[2]) * nz
            v = v[S * 2:-S * 2, S * 2:-S * 2]; v = v.reshape(h, S, w, S).mean((1, 3)); t = 3 + (v - s.LIGHT[2]) * 5.2 * gain
        i = np.clip(np.round(t + bias), lo, hi).astype(int)
        if ao:                                   # 蓋在別人上面的時候，下緣投一格影子
            sh = np.zeros_like(M); sh[1:] = M[:-1]; sh &= ~M & (RID >= 0); IDX[sh] = np.maximum(IDX[sh] - 1, 0)
        if line:                                 # 跟別塊顏色交界的地方描深
            e = M & ~nd.binary_erosion(M, border_value=1); nb = nd.binary_dilation((RID >= 0) & ~M); i = np.where(e & nb, np.minimum(i, 1), i)
        RID[M] = rid; IDX[M] = i[M]
        if s.ov: 
            for p in [p for p in s.ov if y0 <= p[1] < y1 and x0 <= p[0] < x1 and M[p[1] - y0, p[0] - x0]]: del s.ov[p]
        return m
    def shade(s, shp, d=-1, clip=None):
        """把這一塊底下原本的顏色加深（d<0）或加亮。"""
        m = s.mask(shp); m = m if clip is None else m & s.mask(clip)
        M = (s.cover(m) >= .5) & (s.rid >= 0); s.idx[M] = np.clip(s.idx[M] + d, 0, 5)
    def flat(s, shp, color, clip=None, thr=.5):
        """單一顏色，不算光。"""
        m = s.mask(shp); m = m if clip is None else m & s.mask(clip); M = s.cover(m) >= thr
        c = hx(color) if isinstance(color, str) else np.asarray(color, float); s.ramps.append([mix(c, INK, .55)] + [c] * 5); s.rid[M] = len(s.ramps) - 1; s.idx[M] = 3
        for p in [p for p in s.ov if M[p[1], p[0]]]: del s.ov[p]
    def dot(s, x, y, color, a=255):
        c = hx(color) if isinstance(color, str) else color
        if s.k == 1 and not s.ox: xs, ys = [int(math.floor(x + s.dx))], [int(math.floor(y + s.dy))]
        else:                                    # 放大縮小時一格對應到幾格，才不會斷線
            f = lambda v, d, o: (lambda a, b: range(a, max(b, a + 1)))(int(math.floor((math.floor(v) + d) * s.k + o + (.5 if s.k > 1 else 0))), int(math.floor((math.floor(v) + 1 + d) * s.k + o + (.5 if s.k > 1 else 0))))
            xs, ys = f(x, s.dx, s.ox), f(y, s.dy, s.oy)
        for X in xs:
            for Y in ys:
                if 0 <= X < s.w and 0 <= Y < s.h: s.ov[(X, Y)] = (c, a)
    def at(s, x, y): return int(math.floor((x + s.dx) * s.k + s.ox + .5)), int(math.floor((y + s.dy) * s.k + s.oy + .5))
    def pix(s, x, y, color):
        """直接點一個大像素（x、y 是像素編號，不是座標）。"""
        if 0 <= x < s.w and 0 <= y < s.h: s.ov[(x, y)] = (hx(color) if isinstance(color, str) else color, 255)
    def seg(s, x0, y0, x1, y1, color):
        n = int(max(abs(x1 - x0), abs(y1 - y0)) * max(1, s.k)) + 1
        for i in range(n): t = i / max(1, n - 1); s.dot(x0 + (x1 - x0) * t + .001, y0 + (y1 - y0) * t + .001, color)
    def path(s, pts, color):
        for a, b in zip(pts, pts[1:]): s.seg(*a, *b, color)
    def text(s, x, y, t, size=11, color='#ffffff', shadow=None, up=1):
        """像素字（Cubic11，11 的倍數最清楚）。x、y＝字的中心。"""
        from PIL import ImageFont
        size = max(11, round(size * s.k / 11) * 11); f = ImageFont.truetype(os.path.join(RES, 'Fonts', 'Cubic11.ttf'), size); b = f.getbbox(t); im = Image.new('1', (b[2] + 2, b[3] + 2)); ImageDraw.Draw(im).text((0, 0), t, font=f, fill=1); a = np.array(im); ys, xs = np.nonzero(a); a = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
        x, y = (x + s.dx) * s.k + s.ox, (y + s.dy) * s.k + s.oy; up = max(1, round(up * G))
        for o, k in (((up, up), shadow), ((0, 0), color)):
            if k:
                for q, p in zip(*np.nonzero(a)):
                    X, Y = int(round(x - a.shape[1] / 2)) + p + o[0], int(round(y - a.shape[0] / 2)) + q + o[1]
                    if 0 <= X < s.w and 0 <= Y < s.h: s.ov[(X, Y)] = (hx(k), 255)
    # ---- 輸出
    def image(s, outline=True, alpha=None):
        o = np.zeros((s.h, s.w, 4)); M = s.rid >= 0
        for k, r in enumerate(s.ramps):
            q = s.rid == k
            if q.any(): o[q, :3] = np.array(r)[s.idx[q]]
        o[M, 3] = 255
        for (x, y), (c, a) in s.ov.items(): o[y, x, :3] = c; o[y, x, 3] = max(o[y, x, 3], a)
        F = o[..., 3] > 0
        if outline:
            acc = np.zeros((s.h, s.w, 3)); n = np.zeros((s.h, s.w))
            for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
                sf = np.zeros_like(F); sc = np.zeros_like(acc)
                ys = slice(max(dy, 0), s.h + min(dy, 0)); yt = slice(max(-dy, 0), s.h + min(-dy, 0)); xs = slice(max(dx, 0), s.w + min(dx, 0)); xt = slice(max(-dx, 0), s.w + min(-dx, 0))
                sf[yt, xt] = F[ys, xs]; sc[yt, xt] = o[ys, xs, :3]; acc[sf] += sc[sf]; n[sf] += 1
            E = ~F & (n > 0)
            P = (acc[E] / n[E][:, None]).round(-1); u, inv = np.unique(P, axis=0, return_inverse=True)
            if len(u): o[E, :3] = np.array([mix(q, INK, .78) for q in u])[inv.ravel()]; o[E, 3] = 255
        im = Image.fromarray(np.clip(o, 0, 255).astype(np.uint8), 'RGBA')
        return im if Z == 1 else im.resize((s.w * Z, s.h * Z), 0).crop((0, 0, s.W, s.H))

# 遊戲裡一格會顯示成 64、96… 個螢幕像素，不一定是 48 的整數倍。圖先用最近點放大 2 倍再存，
# 遊戲端用雙線性縮小：每個像素還是方方正正的，不會有的寬有的窄。
UP = 2
def up2(im): return im.resize((im.width * UP, im.height * UP), Image.NEAREST)
def art(im, name): HD.append(name); return save(up2(snap(im)), 'Art', name, fine=True)      # 高解析度的圖（名字記進 art_hd.txt）
def obj(im, name): return save(im, 'World', 'Objects', name)
HD = []
def snap(im):
    """把整張圖對齊到 Z×Z 的大像素：每一塊取最多的顏色，一樣多就取最深的（線才不會斷）。"""
    if Z == 1: return im
    W, H = im.size; w, h = -(-W // Z), -(-H // Z); a = np.array(im.convert('RGBA')); a = np.pad(a, ((0, h * Z - H), (0, w * Z - W), (0, 0)), mode='edge'); b = a.reshape(h, Z, w, Z, 4).transpose(0, 2, 1, 3, 4).reshape(h, w, Z * Z, 4).astype(int)
    key = (b * np.array([1, 256, 65536, 16777216])).sum(-1); cnt = (key[..., None] == key[..., None, :]).sum(-1); lum = b[..., :3] @ np.array([3, 6, 1]); score = cnt * 100000 - lum - (b[..., 3] < 128) * 50000; i = score.argmax(-1); o = np.take_along_axis(b, i[..., None, None], 2)[:, :, 0].astype(np.uint8)
    return Image.fromarray(o, 'RGBA').resize((w * Z, h * Z), 0).crop((0, 0, W, H))
def raw(im, *path): return save(im, *path, fine=True)         # 介面：本來就是粗像素，不用再對齊
def save(im, *path, fine=False):
    if not fine: im = snap(im)
    if path[0] == 'World' and path[1] != 'Maps': im = up2(im)
    p = os.path.join(RES, *path) + '.png'; os.makedirs(os.path.dirname(p), exist_ok=True); im.save(p); return im
def fit(im, w, h, bottom=True):
    """裁掉空白，放進 w×h 的畫布（貼齊下緣、左右置中）。"""
    b = im.getbbox(); im = im.crop(b)
    if im.width > w or im.height > h: raise ValueError('太大 %s > %s' % (im.size, (w, h)))
    o = Image.new('RGBA', (w, h)); o.alpha_composite(im, ((w - im.width) // 2 // Z * Z, (h - im.height if bottom else (h - im.height) // 2) // Z * Z)); return o
def auto(fn, w, h, *a, pad=1, big=96, bottom=True, outline=True, grow=9, **kw):
    """先畫一次量大小，再用剛好塞滿 w×h 的倍率重畫一次（線永遠是一個像素粗，不是把圖拉大）。"""
    q = Px(big, big, 1, 24, 24); fn(q, *a, **kw); b = q.image(outline).getbbox(); O = outline * Z; bw, bh = b[2] - b[0] - 2 * O, b[3] - b[1] - 2 * O
    e = 2 * O; k = min((w - e) / bw, (h - e) / bh, grow)
    for _ in range(12):
        x0, y0 = b[0] + O - 24, b[1] + O - 24; c = Px(w + 8, h + 8, k, (w + 8) / 2 / k - x0 - bw / 2, 4 / k - y0); fn(c, *a, **kw); im = c.image(outline); g = im.getbbox()
        if g[2] - g[0] <= w and g[3] - g[1] <= h: return fit(im, w, h, bottom)
        k *= .985
    raise ValueError(fn)
def show(ims, out, k=4, bg=(70, 52, 60), cols=8, names=None):
    W = max(i.width for i in ims) * k + 10; H = max(i.height for i in ims) * k + 18; rows = -(-len(ims) // cols)
    sh = Image.new('RGBA', (W * min(cols, len(ims)), H * rows), bg + (255,)); d = ImageDraw.Draw(sh)
    for n, i in enumerate(ims):
        b = i.resize((i.width * k, i.height * k), 0); x, y = n % cols * W + 5, n // cols * H + 4; sh.alpha_composite(b, (x, y))
        if names: d.text((x, y + H - 16), names[n], fill='white')
    sh.save(out)
