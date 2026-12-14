"""v0.11 畫面風格：照 Tools/art_source/style_v3/reference.png 的樣子產生地圖磚與道具。
用法：python Tools/gen_style_v3.py
需要：Pillow、numpy、scipy。輸出到 Assets/MarsDiner/Resources/World/（覆蓋同名檔）。

- 金屬地板（metal_*）：直接從參考圖切下一塊塊鉚釘鐵板（每塊鐵板 = 1 格），分成乾淨、生鏽、裂痕、通風口、網格。
- 黃黑警示線（haz_h/v/ne/nw/se/sw）：疊在鐵板上的裝飾磚，可以畫出區塊框線。
- 沙地（sand_x_y 8×8、soil_x_y 4×4）：用參考圖取色、程式畫出無縫的平滑沙地（不再是像素雜訊）。
- 輪胎痕（track_h/v）、沙子吹上鐵板的邊（drift_n/s/e/w）、碎石（rocks_*）、管線（pipe_h/v）、欄杆（fence_rail_h/v）。
- 道具：貨箱（crate_a/b）、回收桶（bins）是從參考圖去背切下來的。
"""
import json, math, pathlib
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage

ROOT = pathlib.Path(__file__).resolve().parent.parent
SRC = ROOT / "Tools/art_source/style_v3"
OUT = ROOT / "Assets/MarsDiner/Resources/World"
T = 48                     # 1 格 = 48 像素
REF_PLATE = 34             # 參考圖上 1 塊鐵板的像素
rng = np.random.RandomState(7)

ref = Image.open(SRC / "reference.png").convert("RGB")
refa = np.array(ref).astype(float)
plates = json.load(open(SRC / "plates.json"))


def save(img, name):
    p = OUT / (name + ".png")
    p.parent.mkdir(parents=True, exist_ok=True)
    img.save(p)


def plate_img(box):
    x0, y0, x1, y1 = box
    return ref.crop((x0, y0, x1, y1)).resize((T, T), Image.LANCZOS).filter(ImageFilter.UnsharpMask(1, 40, 2))


def aligned_plate(x, y):
    """參考圖上 (x, y) 附近的一塊鐵板，自動對齊左邊與上面的接縫。"""
    g = refa.mean(2)
    X0, Y0 = x - 5, y - 5
    w = g[Y0:Y0 + 44, X0:X0 + 44]
    col = w[8:36].mean(0); row = w[:, 8:36].mean(1)
    l = int(np.argmin(col[0:10])); r = 34 + int(np.argmin(col[34:44]))
    t = int(np.argmin(row[0:10])); b = 34 + int(np.argmin(row[34:44]))
    return [X0 + l, Y0 + t, X0 + r, Y0 + b]


# ---------------------------------------------------------------- 金屬地板
for k, key in (("p", "plain"), ("r", "rust"), ("c", "crack"), ("m", "mesh")):
    for i, box in enumerate(plates[key]):
        save(plate_img(box), "Tiles/metal_%s%d" % (k, i))
for i, (x, y) in enumerate(plates["vent_approx"]):
    save(plate_img(aligned_plate(x, y)), "Tiles/metal_v%d" % i)
# 警示線（疊在鐵板上的裝飾磚）：黃黑斜紋帶，穿過格子中間
def hazard_strip(n, k, length_px):
    """回傳一條橫的警示帶（寬 length_px、高 n 像素，4 倍大）。"""
    im = Image.new("RGBA", (length_px * k, n * k), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, length_px * k, n * k], fill=(38, 34, 30, 255))
    step = 8 * k
    for x in range(-n * k, length_px * k + n * k, step):
        d.polygon([(x, n * k - k), (x + step // 2, n * k - k), (x + step // 2 + (n - 2) * k, k), (x + (n - 2) * k, k)], fill=(222, 176, 58, 255))
    d.rectangle([0, 0, length_px * k, k], fill=(28, 24, 22, 255))
    d.rectangle([0, n * k - k, length_px * k, n * k], fill=(28, 24, 22, 255))
    return im


def hazard(kind):
    k = 4; band = 12
    im = Image.new("RGBA", (T * k, T * k), (0, 0, 0, 0))
    c = (T - band) // 2
    if kind in ("h", "v"):
        im.alpha_composite(hazard_strip(band, k, T), (0, c * k))
        if kind == "v": im = im.rotate(90)
    else:
        # 轉角：橫的半條＋直的半條（kind = ne / nw / se / sw：線往哪兩個方向延伸）
        h = hazard_strip(band, k, T // 2 + band // 2 + 1)
        x0 = 0 if "w" in kind else c * k
        im.alpha_composite(h, (x0, c * k))
        v = hazard_strip(band, k, T // 2 + band // 2 + 1).rotate(90, expand=True)
        y0 = 0 if "n" in kind else c * k
        im.alpha_composite(v, (c * k, y0))
    return im.resize((T, T), Image.LANCZOS)


for kd in ("h", "v", "ne", "nw", "se", "sw"):
    save(hazard(kd), "Tiles/haz_" + kd)


# ---------------------------------------------------------------- 沙地（無縫）
def periodic_noise(n, scale, seed, aniso=1.0):
    """n×n 的無縫雜訊：隨機頻譜只留低頻。aniso > 1 = 橫向拉長（風吹的紋路）。"""
    r = np.random.RandomState(seed)
    f = np.fft.fftfreq(n)
    fx, fy = np.meshgrid(f, f)
    rad = np.sqrt((fx / aniso) ** 2 + (fy * aniso) ** 2) + 1e-6
    amp = np.exp(-(rad * n / scale) ** 2)
    ph = r.uniform(0, 2 * np.pi, (n, n))
    z = np.real(np.fft.ifft2(amp * np.exp(1j * ph)))
    z -= z.mean(); z /= (np.abs(z).max() + 1e-6)
    return z


def sand_block(base, seed, rocks=0.0, rows=False, size=4):
    n = T * size
    img = np.zeros((n, n, 3)) + np.array(base, float)
    big = periodic_noise(n, 3 * size / 4, seed)              # 大塊明暗
    mid = periodic_noise(n, 9 * size / 4, seed + 1)
    streak = periodic_noise(n, 10 * size / 4, seed + 2, aniso=2.2)  # 風紋
    fine = periodic_noise(n, 60 * size / 4, seed + 3)
    shade = big * 20 + mid * 13 + streak * 3.5 + fine * 2.5
    img += shade[..., None] * np.array([1.0, 0.82, 0.62])
    if rows:
        y = np.arange(n)
        wave = np.sin(y / n * 2 * np.pi * 4 * size)[:, None]
        img += (wave * 9)[..., None] * np.array([1.0, 0.8, 0.6])
    r = np.random.RandomState(seed + 9)
    # 細小的亮點、暗點
    for _ in range(int(n * n * 0.0008)):
        x, y = r.randint(n), r.randint(n)
        c = r.choice([-1, 1]) * r.uniform(10, 22)
        img[y, x] += np.array([1.0, 0.8, 0.6]) * c
    out = Image.fromarray(img.clip(0, 255).astype(np.uint8))
    out = out.filter(ImageFilter.GaussianBlur(0.6))
    if rocks > 0:
        d = ImageDraw.Draw(out)
        for _ in range(int(rocks)):
            x, y = r.randint(8, n - 8), r.randint(8, n - 8)
            s = r.uniform(1.5, 3.2)
            dark = tuple(int(v * 0.62) for v in base)
            lite = tuple(int(min(255, v * 1.12)) for v in base)
            d.ellipse([x - s, y - s * 0.75, x + s, y + s * 0.75], fill=dark)
            d.ellipse([x - s * 0.6, y - s * 0.7, x + s * 0.3, y], fill=lite)
    return out


def split_block(img, prefix):
    size = img.width // T
    for bx in range(size):
        for by in range(size):
            # Unity 的格子 y 往上，圖的 y 往下：讓 (x%size, y%size) 拼起來剛好是整張圖
            tile = img.crop((bx * T, (size - 1 - by) * T, bx * T + T, (size - 1 - by) * T + T))
            save(tile, "Tiles/%s_%d_%d" % (prefix, bx, by))


SAND = (194, 108, 68)
sand = sand_block(SAND, 11, rocks=30, size=8)
split_block(sand, "sand")
split_block(sand_block((112, 62, 44), 21, rows=True), "soil")       # 農地：深色的土
# 舊的 sand_0~3 也換成新沙地（給舊存檔或手動畫的地圖用）
for i in range(4):
    save(sand.crop((i * T, 0, i * T + T, T)), "Tiles/sand_%d" % i)


# ---------------------------------------------------------------- 用 4 倍大小畫、再縮小（反鋸齒）
def canvas(w=T, h=T, k=4):
    im = Image.new("RGBA", (w * k, h * k), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im), k


def shrink(im, w=T, h=T):
    return im.resize((w, h), Image.LANCZOS)


# 輪胎痕：一條有橫紋的深色帶（兩格寬的路剛好兩條）
def track(horizontal):
    im, d, k = canvas()
    n = T * k
    band = 12 * k
    c0 = n // 2
    if horizontal:
        d.rectangle([0, c0 - band // 2, n, c0 + band // 2], fill=(120, 58, 34, 95))
        for x in range(0, n, 5 * k):
            d.polygon([(x, c0 - band // 2 + k), (x + 2 * k, c0 - band // 2 + k), (x + 4 * k, c0), (x + 2 * k, c0 + band // 2 - k), (x, c0 + band // 2 - k), (x + 2 * k, c0)], fill=(100, 46, 26, 95))
    else:
        d.rectangle([c0 - band // 2, 0, c0 + band // 2, n], fill=(120, 58, 34, 95))
        for y in range(0, n, 5 * k):
            d.polygon([(c0 - band // 2 + k, y), (c0 - band // 2 + k, y + 2 * k), (c0, y + 4 * k), (c0 + band // 2 - k, y + 2 * k), (c0 + band // 2 - k, y), (c0, y + 2 * k)], fill=(100, 46, 26, 95))
    return shrink(im.filter(ImageFilter.GaussianBlur(k * 0.5)))


save(track(True), "Tiles/track_h")
save(track(False), "Tiles/track_v")


# 沙子吹到鐵板上（鐵板地圖邊緣用）：從一邊往內漸淡、邊緣不規則
def drift(side, seed):
    n = T
    a = np.zeros((n, n))
    z = periodic_noise(64, 3, seed)[:n, :n] * 0.7 + periodic_noise(64, 10, seed + 5)[:n, :n] * 0.3
    for y in range(n):
        for x in range(n):
            dist = {"s": y, "n": n - 1 - y, "w": n - 1 - x, "e": x}[side]   # 圖片座標：s = 下緣
            edge = n * 0.5 + z[y, x] * n * 0.3
            a[y, x] = np.clip((edge - (n - 1 - dist)) / (n * 0.5), 0, 1) ** 1.3
    rgb = np.array(sand.crop((0, 0, n, n))).astype(float)
    img = np.dstack([rgb, a * 235]).astype(np.uint8)
    return Image.fromarray(img, "RGBA").filter(ImageFilter.GaussianBlur(2.4))


for s, sd in (("s", 1), ("n", 2), ("w", 3), ("e", 4)):
    save(drift(s, sd), "Tiles/drift_" + s)


# 碎石（地面裝飾）
def rocks(seed, count):
    im, d, k = canvas()
    r = np.random.RandomState(seed)
    for _ in range(count):
        x, y = r.uniform(8, T - 8) * k, r.uniform(10, T - 8) * k
        s = r.uniform(2.5, 5.5) * k
        d.ellipse([x - s, y - s * 0.4, x + s * 1.1, y + s * 0.8], fill=(70, 34, 22, 110))     # 影子
        d.ellipse([x - s, y - s * 0.75, x + s, y + s * 0.55], fill=(126, 62, 40, 255), outline=(66, 30, 20, 255), width=k)
        d.ellipse([x - s * 0.6, y - s * 0.6, x + s * 0.2, y - s * 0.05], fill=(168, 92, 60, 255))
    return shrink(im)


for i in range(3):
    save(rocks(30 + i, 2 + i), "Tiles/rocks_%d" % i)


# 管線：一根灰、一根鐵鏽紅，跟參考圖一樣並排
def pipe(horizontal):
    im, d, k = canvas()
    n = T * k
    specs = [(-6, (140, 146, 152), (196, 202, 208), (70, 74, 80)), (6, (150, 74, 58), (200, 118, 96), (84, 36, 28))]
    for off, base, hi, lo in specs:
        c = n // 2 + off * k
        w = 5 * k
        if horizontal:
            d.rectangle([0, c - w, n, c + w], fill=lo)
            d.rectangle([0, c - w + k, n, c + w - k], fill=base)
            d.rectangle([0, c - w + 2 * k, n, c - w + 4 * k], fill=hi)
            d.rectangle([n // 2 - 3 * k, c - w - k, n // 2 + 3 * k, c + w + k], fill=(110, 114, 120), outline=(60, 62, 68), width=k)
        else:
            d.rectangle([c - w, 0, c + w, n], fill=lo)
            d.rectangle([c - w + k, 0, c + w - k, n], fill=base)
            d.rectangle([c - w + 2 * k, 0, c - w + 4 * k, n], fill=hi)
            d.rectangle([c - w - k, n // 2 - 3 * k, c + w + k, n // 2 + 3 * k], fill=(110, 114, 120), outline=(60, 62, 68), width=k)
    # 影子
    sh = Image.new("RGBA", im.size, (0, 0, 0, 0))
    a = np.array(im)[..., 3]
    shadow = np.zeros_like(np.array(im)); shadow[..., 3] = (a > 0) * 70
    shadow = Image.fromarray(shadow).transform(im.size, Image.AFFINE, (1, 0, -3 * k, 0, 1, -4 * k))
    sh.alpha_composite(shadow); sh.alpha_composite(im)
    return shrink(sh)


save(pipe(True), "Tiles/pipe_h")
save(pipe(False), "Tiles/pipe_v")


# 欄杆（地圖磚，有碰撞：名字開頭是 fence）
def rail(horizontal):
    im, d, k = canvas()
    n = T * k
    light, mid, dark = (214, 218, 222), (160, 166, 172), (58, 62, 68)
    if horizontal:
        for x in (3, 27):
            d.ellipse([(x - 2) * k, 36 * k, (x + 9) * k, 42 * k], fill=(40, 26, 20, 80))
        for y in (16, 27):
            d.rounded_rectangle([0, y * k, n, (y + 6) * k], radius=3 * k, fill=mid, outline=dark, width=k)
            d.rectangle([0, (y + 1) * k + k, n, (y + 3) * k], fill=light)
        for x in (3, 27):
            d.rounded_rectangle([x * k, 12 * k, (x + 7) * k, 40 * k], radius=3 * k, fill=mid, outline=dark, width=k)
            d.rectangle([(x + 2) * k, 14 * k, (x + 3) * k, 38 * k], fill=light)
    else:
        for x in (17, 26):
            d.rounded_rectangle([x * k, 0, (x + 6) * k, n], radius=3 * k, fill=mid, outline=dark, width=k)
            d.rectangle([(x + 2) * k, 0, (x + 3) * k, n], fill=light)
        for y in (6, 30):
            d.rounded_rectangle([14 * k, y * k, 35 * k, (y + 8) * k], radius=3 * k, fill=mid, outline=dark, width=k)
            d.rectangle([16 * k, (y + 2) * k, 33 * k, (y + 3) * k], fill=light)
    return shrink(im)


save(rail(True), "Tiles/fence_rail_h")
save(rail(False), "Tiles/fence_rail_v")

# ---------------------------------------------------------------- 道具（參考圖去背）
for name in ("crate_a", "crate_b", "bins"):
    p = Image.open(SRC / ("prop_" + name + ".png")).convert("RGBA")
    bb = p.getbbox()
    p = p.crop(bb)
    p = p.resize((round(p.width * T / REF_PLATE), round(p.height * T / REF_PLATE)), Image.LANCZOS)
    a = np.array(p)
    a[..., 3] = np.where(a[..., 3] > 110, 255, 0)
    save(Image.fromarray(a).filter(ImageFilter.UnsharpMask(1, 50, 2)), "Objects/" + name)


# ---------------------------------------------------------------- 殖民地圍牆、道路（v0.12 小鎮規劃）
# 道路：比一般鐵板暗一點、偏藍的鐵板
for i, box in enumerate(plates["plain"][:10]):
    a = np.array(plate_img(box)).astype(float)
    a = a * 0.68 + np.array([4, 6, 10])
    save(Image.fromarray(a.clip(0, 255).astype(np.uint8)), "Tiles/road_%d" % i)


def wall_piece(arms, post=False):
    """俯視的圍牆：中間一條厚厚的鐵牆，arms = 往哪些方向延伸（n/e/s/w）。"""
    k = 4; n = T * k
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    half = 13 * k                     # 牆厚 26 像素
    c = n // 2
    top, side, dark, lite = (168, 172, 176), (112, 116, 122), (52, 54, 60), (206, 210, 214)
    rects = [(c - half, c - half, c + half, c + half)]
    if "n" in arms: rects.append((c - half, 0, c + half, c))
    if "s" in arms: rects.append((c - half, c, c + half, n))
    if "w" in arms: rects.append((0, c - half, c, c + half))
    if "e" in arms: rects.append((c, c - half, n, c + half))
    # 影子（往右下）
    sh = Image.new("RGBA", (n, n), (0, 0, 0, 0)); sd = ImageDraw.Draw(sh)
    for r in rects: sd.rectangle([r[0] + 3 * k, r[1] + 4 * k, r[2] + 3 * k, r[3] + 4 * k], fill=(30, 18, 14, 90))
    im.alpha_composite(sh)
    for r in rects: d.rectangle(r, fill=dark)
    for r in rects: d.rectangle([r[0] + k, r[1] + k, r[2] - k, r[3] - k], fill=side)
    # 牆頂（亮面）
    for r in rects: d.rectangle([r[0] + 3 * k, r[1] + 3 * k, r[2] - 3 * k, r[3] - 6 * k], fill=top)
    for r in rects: d.rectangle([r[0] + 3 * k, r[1] + 3 * k, r[2] - 3 * k, r[1] + 4 * k], fill=lite)
    # 鉚釘
    for r in rects:
        w = r[2] - r[0]; h = r[3] - r[1]
        if w >= h:
            for x in range(r[0] + 6 * k, r[2] - 2 * k, 12 * k):
                d.ellipse([x - k, r[1] + 6 * k, x + k, r[1] + 8 * k], fill=dark)
        else:
            for y in range(r[1] + 6 * k, r[3] - 2 * k, 12 * k):
                d.ellipse([r[0] + 6 * k, y - k, r[0] + 8 * k, y + k], fill=dark)
    if post:
        p0 = c - half - 2 * k; p1 = c + half + 2 * k
        d.rectangle([p0, p0, p1, p1], fill=dark)
        d.rectangle([p0 + k, p0 + k, p1 - k, p1 - k], fill=(128, 132, 138))
        d.rectangle([p0 + 3 * k, p0 + 3 * k, p1 - 3 * k, p1 - 5 * k], fill=(186, 190, 194))
        d.ellipse([c - 4 * k, c - 5 * k, c + 4 * k, c + 3 * k], fill=(255, 196, 80), outline=dark, width=k)
    return im.resize((T, T), Image.LANCZOS)


for name, arms in (("h", "ew"), ("v", "ns"), ("es", "es"), ("ws", "ws"), ("en", "en"), ("wn", "wn")):
    save(wall_piece(arms), "Tiles/wall_c_" + name)
for name, arms in (("post_h", "ew"), ("post_v", "ns")):
    save(wall_piece(arms, post=True), "Tiles/wall_c_" + name)

print("完成")
