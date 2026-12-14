"""產生《火星餐館》的佔位像素美術。
用法：python tools/gen_art.py   （需要 Pillow）
所有圖都以 1 像素 = 1 美術像素輸出，遊戲裡以 2 倍整數縮放顯示。
之後換成正式美術時，只要用同樣的檔名與尺寸覆蓋 art/ 裡的 PNG 即可。
"""
import pathlib, random
from PIL import Image, ImageDraw

ROOT = pathlib.Path(__file__).resolve().parent.parent
OUT = ROOT / "Assets" / "MarsDiner" / "Resources" / "Art"
OUT.mkdir(parents=True, exist_ok=True)


def hx(s, a=255):
    s = s.lstrip("#")
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)


def save(img, name):
    img.save(OUT / f"{name}.png")


def from_ascii(rows, pal):
    h = len(rows)
    w = max(len(r) for r in rows)
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = img.load()
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch in pal:
                px[x, y] = pal[ch]
    return img


def mix(c1, c2, t):
    return tuple(int(c1[i] + (c2[i] - c1[i]) * t) for i in range(3)) + (255,)


# ------------------------------------------------------------------ 太空人（玩家）
ASTRO_PAL = {
    "k": hx("#22232e"), "w": hx("#f2f2f4"), "g": hx("#b9bdca"), "d": hx("#80869a"),
    "o": hx("#e8972c"), "y": hx("#ffe28a"), "r": hx("#e0622a"), "b": hx("#9aa1b4"),
    "m": hx("#555c70"),
}
ASTRO_TOP = [
    ".....kkkkkk.....",
    "...kkwwwwwwkk...",
    "..kwwwwwwwwwwk..",
    "..kwwwwkkkkkkk..",
    "..kwwwkoooooyyk.",
    "..kwwwkooooooyk.",
    "..kwwwkoooooook.",
    "..kwwwwkkkkkkk..",
    "...kwwwwwwwwk...",
    "..kbkkggggkk....",
    ".kbbkwwwwwwkkkk.",
    ".kbbkwwrrwwwmmmk",
    ".kbbkwwwwwkwmmk.",
    ".kbbkrrrrrrkkk..",
    "..kkkwwwwwwk....",
]
ASTRO_LEGS = {
    "idle": ["....kwwkkwwk....", "....kwwk.kwwk...", "....kggk.kggk...", "...kddk...kddk..", "...kkkk...kkkk.."],
    "walk1": ["....kwwkkwwk....", "...kwwk..kwwk...", "..kggk....kggk..", "..kddk....kddk..", "..kkk......kkk.."],
    "walk2": ["....kwwwwwk.....", ".....kwwwk......", ".....kggk.......", "....kddk........", "....kkkk........"],
    "jet": ["....kwwkkwwk....", "....kwwkkwwk....", "....kggkkggk....", "....kddkkddk....", "....kkkkkkkk...."],
}
for name, legs in ASTRO_LEGS.items():
    save(from_ascii(ASTRO_TOP + legs, ASTRO_PAL), f"astro_{name}")

# ------------------------------------------------------------------ 火星甲殼蟲
CR_PAL = {"k": hx("#1c2a14"), "g": hx("#6cc04a"), "G": hx("#3d7a2a"), "l": hx("#b4e88a"), "r": hx("#ff4a3a")}
CR_BODY = [
    "....kkkkkk....",
    "..kkglllggkk..",
    ".kgglllllgggk.",
    "kgggggggggggrk",
    "kGgGgGgGgGgggk",
    ".kGGGGGGGGGGk.",
]
save(from_ascii(CR_BODY + ["..k.k.k.k.k...", ".k.k.k.k.k....", ".............."], CR_PAL), "crawler_a")
save(from_ascii(CR_BODY + ["...k.k.k.k.k..", "....k.k.k.k.k.", ".............."], CR_PAL), "crawler_b")

# ------------------------------------------------------------------ 火星菇、發光微生物
MUSH = from_ascii([
    "....kkkkkk....",
    "..kkccwcccckk.",
    ".kccwwcccccwck",
    ".kcccccccwccck",
    ".kddddddddddk.",
    "..kkkssskkkk..",
    ".....kssk.....",
    "..kk.kssk.....",
    ".kcck.ssk.....",
    ".kddkksssk....",
    "..ksk.kkkk....",
    "..kkk.........",
], {"k": hx("#3a2c1c"), "c": hx("#dce6a2"), "w": hx("#ffffff"), "d": hx("#97a75c"), "s": hx("#f1e6c6")})
save(MUSH, "fungus")

MICROBE = from_ascii([
    "..ooo.........",
    ".owwo....ooo..",
    ".owwo...owwo..",
    "..oo....owwo..",
    "..v......oo...",
    "..v......v....",
    "...v....v.....",
    "...v...v..ooo.",
    "....v.v..owwo.",
    "....vvv...oo..",
    ".....v...v....",
    "....vvvvv.....",
    "...vvVVVvv....",
], {"o": hx("#7dff95"), "w": hx("#e6fff0"), "v": hx("#38a24e"), "V": hx("#246e34")})
save(MICROBE, "microbe")

# ------------------------------------------------------------------ 地形方塊 16x16
rnd = random.Random(7)
SOIL = hx("#a9572f"); SOIL_L = hx("#c06b3c"); SOIL_D = hx("#86411f")
ROCK = hx("#8c5a48"); ROCK_L = hx("#a8735e"); ROCK_D = hx("#653a2c")
WALL = hx("#3f1d13"); WALL_L = hx("#4a2418"); WALL_D = hx("#32160e")


def speckled(base, light, dark, seed, n_light=10, n_dark=8, pebbles=2):
    r = random.Random(seed)
    img = Image.new("RGBA", (16, 16), base)
    d = ImageDraw.Draw(img)
    for _ in range(pebbles):
        x, y = r.randint(1, 12), r.randint(1, 12)
        d.rectangle([x, y, x + 2, y + 1], fill=dark)
        d.point([(x, y), (x + 1, y)], fill=light)
    for _ in range(n_light):
        d.point((r.randint(0, 15), r.randint(0, 15)), fill=light)
    for _ in range(n_dark):
        d.point((r.randint(0, 15), r.randint(0, 15)), fill=dark)
    return img


for i in range(4):
    save(speckled(SOIL, SOIL_L, SOIL_D, 10 + i), f"soil_{i}")
for i in range(3):
    img = speckled(ROCK, ROCK_L, ROCK_D, 30 + i, 6, 10, 1)
    d = ImageDraw.Draw(img)
    r = random.Random(50 + i)
    x, y = r.randint(2, 8), r.randint(2, 8)
    d.line([(x, y), (x + 3, y + 2), (x + 5, y + 2), (x + 7, y + 5)], fill=ROCK_D)
    d.line([(0, 0), (15, 0)], fill=ROCK_L); d.line([(0, 0), (0, 15)], fill=ROCK_L)
    d.line([(0, 15), (15, 15)], fill=ROCK_D); d.line([(15, 0), (15, 15)], fill=ROCK_D)
    save(img, f"rock_{i}")
for i in range(4):
    save(speckled(WALL, WALL_L, WALL_D, 70 + i, 6, 6, 1), f"wall_{i}")

ore = speckled(ROCK, ROCK_L, ROCK_D, 90, 4, 6, 0)
d = ImageDraw.Draw(ore)
for (x, y) in [(3, 3), (10, 5), (5, 10), (11, 11)]:
    d.rectangle([x, y, x + 2, y + 2], fill=hx("#9fb3d6"))
    d.point((x, y), fill=hx("#eef4ff"))
    d.point((x + 2, y + 2), fill=hx("#5d6c8e"))
save(ore, "ore")

bed = speckled(hx("#2a1712"), hx("#35201a"), hx("#1c0e0a"), 95, 5, 5, 1)
save(bed, "bedrock")

metal = Image.new("RGBA", (16, 16), hx("#8d93a3"))
d = ImageDraw.Draw(metal)
d.rectangle([0, 0, 15, 1], fill=hx("#c3c8d4"))
d.rectangle([0, 14, 15, 15], fill=hx("#5d6272"))
for x in (2, 13):
    d.point((x, 4), fill=hx("#4a4f5c")); d.point((x, 10), fill=hx("#4a4f5c"))
save(metal, "metal")

CRY = {"k": hx("#1b3b72"), "a": hx("#effcff"), "b": hx("#a6e8ff"), "c": hx("#5cbcf2"), "d": hx("#2d78c4")}
crystal = from_ascii([
    "......k.........",
    ".....kak........",
    ".....kabk...k...",
    "..k..kabk..kak..",
    ".kak.kabck.kabk.",
    ".kabkkabcckkabk.",
    ".kabckabcckabck.",
    "..kbckabccdkbck.",
    "..kbcdkbcdkbcdk.",
    "..kbcdkbcdkbcd..",
    "...kcdkbcdkcdk..",
    "...kcdkbcdkcdk..",
    "....kkkkkkkkk...",
], CRY)
ice = speckled(SOIL, SOIL_L, SOIL_D, 99)
ice.alpha_composite(crystal, (0, 2))
save(ice, "ice")
save(crystal, "crystal")

# 洞穴邊緣（凹凸的亮色土緣＋深色輪廓）
RIM = hx("#cf7a45"); RIM_L = hx("#e39558"); OUTL = hx("#33150c")


def edge(seed, side):
    r = random.Random(seed)
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    px = img.load()
    prev = 3
    for i in range(16):
        h = max(2, min(5, prev + r.choice([-1, 0, 0, 1])))
        prev = h
        for j in range(h + 1):
            if side == "top":
                x, y = i, j
            elif side == "bottom":
                x, y = i, 15 - j
            elif side == "left":
                x, y = j, i
            else:
                x, y = 15 - j, i
            if j == 0:
                col = OUTL
            elif j == 1 and side == "top":
                col = RIM_L
            elif j == h:
                col = mix(RIM, SOIL_D, 0.5)
            else:
                col = RIM if side in ("top", "left", "right") else mix(RIM, SOIL_D, 0.45)
            px[x, y] = col
    if side == "bottom":
        for _ in range(2):
            x = r.randint(2, 13)
            px[x, 15] = OUTL
    return img


for side in ("top", "bottom", "left", "right"):
    for i in range(3):
        save(edge(200 + i * 13 + len(side), side), f"edge_{side}_{i}")

# ------------------------------------------------------------------ 地表天空（視差背景）
W, H = 400, 200
sky = Image.new("RGBA", (W, H))
d = ImageDraw.Draw(sky)
top, hor = hx("#e8a476"), hx("#f6c595")
for y in range(H):
    d.line([(0, y), (W, y)], fill=mix(top, hor, y / H))
d.ellipse([300, 26, 318, 44], fill=hx("#fff2da"))
d.ellipse([296, 22, 322, 48], outline=hx("#ffe6c4"))


def mesa_layer(img, seed, base_y, color, rough):
    r = random.Random(seed)
    d = ImageDraw.Draw(img)
    x = -10
    pts = [(-10, H)]
    y = base_y
    while x < W + 20:
        if r.random() < 0.25:
            w = r.randint(20, 50)
            hgt = r.randint(12, 30)
            pts += [(x, y), (x + 4, y - hgt), (x + w - 4, y - hgt), (x + w, y)]
            x += w
        else:
            x += r.randint(6, 14)
            y = base_y + r.randint(-rough, rough)
            pts.append((x, y))
    pts.append((W + 20, H))
    d.polygon(pts, fill=color)


mesa_layer(sky, 1, 140, hx("#d58a5e"), 4)
mesa_layer(sky, 2, 160, hx("#c0703f"), 5)
mesa_layer(sky, 3, 180, hx("#a85a32"), 3)
save(sky, "sky")

# ------------------------------------------------------------------ 殖民地居住艙＋太陽能板
hab = Image.new("RGBA", (120, 56), (0, 0, 0, 0))
d = ImageDraw.Draw(hab)
K = hx("#2b2d36"); B1 = hx("#e3e6ee"); B2 = hx("#b6bcca"); B3 = hx("#868d9e"); OR = hx("#e0622a"); WIN = hx("#7fd0ff")


def module(x0, y0, x1, y1):
    d.rounded_rectangle([x0, y0, x1, y1], radius=8, fill=B1, outline=K)
    d.rectangle([x0 + 2, y1 - 6, x1 - 2, y1 - 2], fill=B2)
    d.rectangle([x0 + 2, y0 + 3, x1 - 2, y0 + 4], fill=hx("#ffffff"))
    for x in range(x0 + 10, x1 - 6, 14):
        d.line([(x, y0 + 1), (x, y1 - 1)], fill=B2)


module(4, 14, 62, 46)
module(58, 20, 112, 46)
d.rectangle([20, 8, 44, 16], fill=B2, outline=K)
d.line([(32, 0), (32, 8)], fill=K)
d.rectangle([31, 0, 33, 1], fill=OR)
d.ellipse([12, 24, 22, 34], fill=WIN, outline=K)
d.ellipse([30, 24, 40, 34], fill=WIN, outline=K)
d.rounded_rectangle([86, 24, 104, 46], radius=4, fill=hx("#4a5062"), outline=K)
d.ellipse([90, 27, 100, 37], fill=WIN, outline=K)
d.rectangle([4, 36, 112, 37], fill=OR)
for x in (10, 50, 70, 104):
    d.rectangle([x, 46, x + 3, 53], fill=B3, outline=K)
d.rectangle([6, 53, 110, 55], fill=hx("#5d6272"))
save(hab, "habitat")

sol = Image.new("RGBA", (30, 22), (0, 0, 0, 0))
d = ImageDraw.Draw(sol)
d.polygon([(2, 10), (24, 2), (28, 8), (6, 16)], fill=hx("#2f4f9a"), outline=hx("#1a2440"))
for t in (0.33, 0.66):
    d.line([(2 + 22 * t, 10 - 8 * t), (6 + 22 * t, 16 - 8 * t)], fill=hx("#6f9ae0"))
d.line([(4, 13), (26, 5)], fill=hx("#6f9ae0"))
d.rectangle([14, 12, 15, 21], fill=hx("#868d9e"))
d.rectangle([10, 20, 19, 21], fill=hx("#5d6272"))
save(sol, "solar")

# ------------------------------------------------------------------ 餐館內景 640x360
W, H = 640, 360
bg = Image.new("RGBA", (W, H), hx("#2c303c"))
d = ImageDraw.Draw(bg)
d.rectangle([0, 0, W, 34], fill=hx("#1d2029"))
d.rectangle([0, 34, W, 36], fill=hx("#4fe3ff"))
d.rectangle([0, 37, W, 38], fill=hx("#1f7d93"))
for x in range(0, W, 32):
    d.line([(x, 39), (x, 170)], fill=hx("#262a35"))
d.rectangle([0, 104, W, 106], fill=hx("#3b404e"))
# 牆腳的護板
d.rectangle([0, 160, W, 176], fill=hx("#6a2d2a"))
d.rectangle([0, 160, W, 161], fill=hx("#8f3d36"))


def porthole(x0, y0, x1, y1):
    d.rounded_rectangle([x0 - 4, y0 - 4, x1 + 4, y1 + 4], radius=14, fill=hx("#555b6c"), outline=hx("#1a1c24"))
    d.rounded_rectangle([x0, y0, x1, y1], radius=10, fill=hx("#e59a6a"))
    view = Image.new("RGBA", (x1 - x0, y1 - y0))
    vd = ImageDraw.Draw(view)
    for y in range(y1 - y0):
        vd.line([(0, y), (x1 - x0, y)], fill=mix(hx("#e89a68"), hx("#f4bd8c"), y / (y1 - y0)))
    vd.polygon([(0, 40), (14, 34), (20, 26), (44, 26), (50, 34), (x1 - x0, 30), (x1 - x0, 80), (0, 80)], fill=hx("#b45f34"))
    vd.polygon([(0, 52), (30, 46), (x1 - x0, 50), (x1 - x0, 80), (0, 80)], fill=hx("#8f4524"))
    mask = Image.new("L", view.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, view.size[0] - 1, view.size[1] - 1], radius=10, fill=255)
    bg.paste(view, (x0, y0), mask)
    d.rounded_rectangle([x0, y0, x1, y1], radius=10, outline=hx("#9ba3b6"))
    d.line([(x0 + 6, y0 + 6), (x0 + 16, y0 + 4)], fill=hx("#ffffff"))


porthole(24, 62, 104, 140)
porthole(130, 62, 206, 140)
porthole(426, 70, 480, 140)
# 霓虹招牌底板
d.rounded_rectangle([232, 42, 408, 98], radius=6, fill=hx("#14161e"), outline=hx("#3fd4f5"))
d.rounded_rectangle([235, 45, 405, 95], radius=5, outline=hx("#1f7d93"))
# 吊燈
for x in (117, 218, 453, 590):
    d.line([(x, 38), (x, 52)], fill=hx("#14161e"))
    d.polygon([(x - 7, 58), (x + 7, 58), (x + 4, 52), (x - 4, 52)], fill=hx("#3a3f4c"), outline=hx("#14161e"))
    d.rectangle([x - 3, 58, x + 3, 59], fill=hx("#ffe9a8"))
# 右側吧台牆架
d.rectangle([494, 64, 620, 70], fill=hx("#555b6c"))
d.rectangle([494, 100, 620, 106], fill=hx("#555b6c"))
r = random.Random(4)
for x in range(498, 616, 9):
    c = r.choice(["#e0622a", "#7fd0ff", "#ffd24a", "#7dff95", "#d24a6a"])
    d.rectangle([x, 52, x + 5, 63], fill=hx(c), outline=hx("#14161e"))
    d.rectangle([x + 1, 88, x + 6, 99], fill=hx(r.choice(["#b9bdca", "#e3e6ee", "#ffd24a"])), outline=hx("#14161e"))
d.rectangle([500, 120, 540, 150], fill=hx("#3a3f4c"), outline=hx("#14161e"))
d.rectangle([505, 125, 535, 135], fill=hx("#7fd0ff"))
# 地板（棋盤格）
for y in range(176, H, 12):
    for x in range(0, W, 24):
        c = "#6b3a30" if ((x // 24) + (y // 12)) % 2 == 0 else "#5b2f27"
        d.rectangle([x, y, x + 23, y + 11], fill=hx(c))
d.rectangle([0, 176, W, 178], fill=hx("#3a1d18"))
# 門（右）
d.rectangle([606, 110, 638, 178], fill=hx("#3a3f4c"), outline=hx("#14161e"))
d.rectangle([611, 116, 633, 136], fill=hx("#7fd0ff"))
d.rectangle([606, 104, 638, 109], fill=hx("#4fe3ff"))
# 卡座椅背（三組，桌子中心 x=150, 310, 470，每組左右各一個座位）
for cx in (150, 310, 470):
    for side in (-1, 1):
        bx = cx + side * 42
        d.rounded_rectangle([bx - 16, 138, bx + 16, 196], radius=6, fill=hx("#b8343a"), outline=hx("#3a1016"))
        d.rounded_rectangle([bx - 12, 142, bx + 12, 186], radius=4, fill=hx("#d24a4e"))
        for yy in (152, 166):
            d.line([(bx - 10, yy), (bx + 10, yy)], fill=hx("#a52e34"))
save(bg, "diner_bg")

# 桌子（畫在客人前面）
table = Image.new("RGBA", (64, 34), (0, 0, 0, 0))
d = ImageDraw.Draw(table)
d.rectangle([2, 0, 61, 7], fill=hx("#d9dde6"), outline=hx("#1a1c24"))
d.rectangle([3, 1, 60, 2], fill=hx("#ffffff"))
d.rectangle([4, 8, 59, 10], fill=hx("#9aa1b4"))
d.rectangle([28, 10, 35, 30], fill=hx("#6f7586"), outline=hx("#1a1c24"))
d.rectangle([20, 30, 43, 33], fill=hx("#4a4f5c"), outline=hx("#1a1c24"))
d.rectangle([8, 0, 10, 0], fill=hx("#e0622a"))
save(table, "table")

# 廚房前檯（畫在廚師前面）
kit = Image.new("RGBA", (640, 66), (0, 0, 0, 0))
d = ImageDraw.Draw(kit)
d.rectangle([0, 8, 640, 66], fill=hx("#7c8394"))
d.rectangle([0, 0, 640, 9], fill=hx("#cfd4de"), outline=hx("#1a1c24"))
d.rectangle([0, 1, 640, 2], fill=hx("#ffffff"))
for x in range(0, 640, 40):
    d.line([(x, 10), (x, 66)], fill=hx("#6a7182"))
# 爐台
for sx in (196, 244, 292):
    d.ellipse([sx, 1, sx + 30, 7], fill=hx("#2a2d36"))
    d.ellipse([sx + 6, 2, sx + 24, 6], outline=hx("#e0622a"))
# 砧板、微波爐
d.rectangle([110, 0, 160, 5], fill=hx("#c99a5a"), outline=hx("#5a3a1a"))
d.rectangle([24, -2, 70, 8], fill=hx("#3a3f4c"), outline=hx("#1a1c24"))
d.rectangle([28, 0, 54, 6], fill=hx("#1a1c24"))
# 出餐台區
d.rectangle([420, 0, 636, 9], fill=hx("#e3e6ee"), outline=hx("#1a1c24"))
d.rectangle([420, 9, 636, 12], fill=hx("#4fe3ff"))
save(kit, "kitchen")

# 鍋子
pot = Image.new("RGBA", (24, 16), (0, 0, 0, 0))
d = ImageDraw.Draw(pot)
d.rectangle([3, 3, 20, 14], fill=hx("#b9bdca"), outline=hx("#1a1c24"))
d.rectangle([4, 4, 19, 6], fill=hx("#f2c44a"))
d.rectangle([0, 6, 3, 8], fill=hx("#555b6c")); d.rectangle([20, 6, 23, 8], fill=hx("#555b6c"))
d.rectangle([5, 8, 6, 12], fill=hx("#e3e6ee"))
save(pot, "pot")

# ------------------------------------------------------------------ 客人與廚師 20x30


def person(kind):
    img = Image.new("RGBA", (20, 30), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    K = hx("#1a1c24")
    if kind == "astro":
        d.rounded_rectangle([3, 14, 16, 29], radius=3, fill=hx("#eceef2"), outline=K)
        d.rectangle([4, 19, 15, 20], fill=hx("#e0622a"))
        d.ellipse([2, 1, 17, 15], fill=hx("#f2f2f4"), outline=K)
        d.rounded_rectangle([5, 5, 15, 12], radius=3, fill=hx("#e8972c"), outline=K)
        d.rectangle([12, 6, 13, 7], fill=hx("#ffe28a"))
    elif kind in ("green", "purple"):
        skin = hx("#78d05a") if kind == "green" else hx("#9a6ad8")
        dark = hx("#4f9a3a") if kind == "green" else hx("#6a42a6")
        shirt = hx("#3f6fd0") if kind == "green" else hx("#e0a23a")
        d.rounded_rectangle([4, 16, 15, 29], radius=3, fill=shirt, outline=K)
        d.rectangle([9, 16, 10, 29], fill=mix(shirt, (0, 0, 0, 255), 0.25))
        d.rectangle([8, 13, 11, 16], fill=dark)
        d.ellipse([1, 0, 18, 15], fill=skin, outline=K)
        d.ellipse([3, 2, 8, 5], fill=mix(skin, (255, 255, 255, 255), 0.35))
        d.ellipse([4, 5, 8, 11], fill=K)
        d.ellipse([11, 5, 15, 11], fill=K)
        d.point((5, 6), fill=hx("#ffffff")); d.point((12, 6), fill=hx("#ffffff"))
        d.line([(8, 13), (11, 13)], fill=dark)
        if kind == "purple":
            d.line([(6, 0), (4, -3)], fill=dark)
            d.line([(13, 0), (15, -3)], fill=dark)
    elif kind == "robot":
        d.rectangle([3, 15, 16, 29], fill=hx("#a3aaba"), outline=K)
        d.rectangle([6, 19, 13, 24], fill=hx("#6f7586"), outline=K)
        d.point((8, 21), fill=hx("#ff4a3a")); d.point((11, 21), fill=hx("#7dff95"))
        d.rectangle([4, 4, 15, 14], fill=hx("#c3c8d4"), outline=K)
        d.rectangle([6, 7, 13, 10], fill=hx("#14161e"))
        d.rectangle([7, 8, 8, 9], fill=hx("#4fe3ff")); d.rectangle([11, 8, 12, 9], fill=hx("#4fe3ff"))
        d.line([(10, 4), (10, 1)], fill=K)
        d.rectangle([9, 0, 11, 1], fill=hx("#ff4a3a"))
    elif kind == "chef":
        d.rounded_rectangle([3, 15, 16, 29], radius=3, fill=hx("#f4f4f6"), outline=K)
        d.rectangle([4, 21, 15, 29], fill=hx("#d24a4e"))
        d.point((9, 17), fill=K); d.point((9, 19), fill=K)
        d.ellipse([5, 6, 14, 15], fill=hx("#c98a5e"), outline=K)
        d.point((8, 10), fill=K); d.point((11, 10), fill=K)
        d.line([(8, 13), (11, 13)], fill=hx("#7a4a2e"))
        d.rounded_rectangle([4, 0, 15, 7], radius=3, fill=hx("#ffffff"), outline=K)
        d.rectangle([5, 5, 14, 7], fill=hx("#e6e6ea"), outline=K)
    return img


for k in ("astro", "green", "purple", "robot", "chef"):
    save(person(k), f"cust_{k}" if k != "chef" else "chef")

# ------------------------------------------------------------------ 菜色 16x11


def dish(kind):
    img = Image.new("RGBA", (16, 11), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    K = hx("#1a1c24")
    if kind == "mash":
        d.ellipse([0, 5, 15, 10], fill=hx("#f2f2f4"), outline=K)
        d.ellipse([3, 2, 12, 8], fill=hx("#f6dc7a"), outline=hx("#b89a3a"))
        d.point((7, 3), fill=hx("#fff4c4"))
        d.point((9, 5), fill=hx("#7dbb4a"))
    elif kind == "ramen":
        d.pieslice([0, -2, 15, 10], 0, 180, fill=hx("#e3e6ee"), outline=K)
        d.rectangle([1, 3, 14, 4], fill=hx("#f2c44a"))
        d.line([(3, 3), (6, 4), (9, 3), (12, 4)], fill=hx("#fff4c4"))
        d.point((5, 2), fill=hx("#a6e8ff")); d.point((10, 2), fill=hx("#a6e8ff"))
        d.rectangle([4, 7, 11, 7], fill=hx("#3fa0e0"))
    elif kind == "grill":
        d.ellipse([0, 5, 15, 10], fill=hx("#f2f2f4"), outline=K)
        d.line([(1, 3), (14, 6)], fill=hx("#8a5a2a"))
        for x in (4, 7, 10):
            d.rectangle([x, 3 + (x - 4) // 3, x + 2, 5 + (x - 4) // 3], fill=hx("#e0622a"), outline=hx("#7a2a10"))
    elif kind == "soup":
        d.pieslice([0, -2, 15, 10], 0, 180, fill=hx("#3a3f4c"), outline=K)
        d.rectangle([1, 3, 14, 4], fill=hx("#7dff95"))
        d.point((5, 3), fill=hx("#e6fff0")); d.point((10, 4), fill=hx("#e6fff0"))
        d.rectangle([4, 7, 11, 7], fill=hx("#7dff95"))
    return img


for k in ("mash", "ramen", "grill", "soup"):
    save(dish(k), f"dish_{k}")

print("art written to", OUT)


# ================================================================== Unity 版額外素材
from PIL import ImageFont

FONT = str(ROOT / "Assets" / "MarsDiner" / "Resources" / "Fonts" / "Cubic11.ttf")


def ui_box(fill, border, name, size=16, bw=2):
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rectangle([1, 0, size - 2, size - 1], fill=border)
    d.rectangle([0, 1, size - 1, size - 2], fill=border)
    d.rectangle([bw, bw, size - 1 - bw, size - 1 - bw], fill=fill)
    save(img, name)


ui_box(hx("#121827", 240), hx("#7088a8"), "ui_panel")
ui_box(hx("#1a2338"), hx("#a9c4e6"), "ui_header")
ui_box(hx("#1c2640"), hx("#5c7398"), "ui_btn")
ui_box(hx("#2a3858"), hx("#a9c4e6"), "ui_btn_hover")
ui_box(hx("#10172a"), hx("#4fe3ff"), "ui_btn_pressed")
ui_box(hx("#151a27"), hx("#323c50"), "ui_btn_disabled")
ui_box(hx("#9c2a32"), hx("#ff8a8a"), "ui_btn_danger")
ui_box(hx("#b8343c"), hx("#ffc0c0"), "ui_btn_danger_hover")
ui_box(hx("#f4f4f6"), hx("#1a1c24"), "ui_bubble")
ui_box(hx("#0b1020"), hx("#5c7398"), "ui_bar_bg", 8, 1)
save(Image.new("RGBA", (4, 4), (255, 255, 255, 255)), "ui_white")

# 霓虹招牌：外框（不發光）與字（發光，分開兩張）
frame = Image.new("RGBA", (180, 60), (0, 0, 0, 0))
d = ImageDraw.Draw(frame)
d.rounded_rectangle([0, 0, 179, 59], radius=6, fill=hx("#14161e"), outline=hx("#3fd4f5"), width=2)
d.rounded_rectangle([4, 4, 175, 55], radius=5, outline=hx("#1f7d93"))
save(frame, "sign_frame")
glow = Image.new("RGBA", (180, 60), (0, 0, 0, 0))
d = ImageDraw.Draw(glow)
f24 = ImageFont.truetype(FONT, 24)
f12 = ImageFont.truetype(FONT, 12)
tw = d.textlength("火星餐館", font=f24)
d.text(((180 - tw) / 2, 6), "火星餐館", font=f24, fill=hx("#ff6a9a"))
tw = d.textlength("MARS DINER", font=f12)
d.text(((180 - tw) / 2, 38), "MARS DINER", font=f12, fill=hx("#ffb14a"))
d.rounded_rectangle([0, 0, 179, 59], radius=6, outline=hx("#4fe3ff"), width=1)
# 去掉字型反鋸齒的半透明邊，維持像素感
px = glow.load()
for yy in range(glow.height):
    for xx in range(glow.width):
        r_, g_, b_, a_ = px[xx, yy]
        px[xx, yy] = (r_, g_, b_, 255 if a_ > 110 else 0)
save(glow, "sign_glow")

# 地板棋盤格、金屬牆板
fl = Image.new("RGBA", (24, 24))
d = ImageDraw.Draw(fl)
for i in range(2):
    for j in range(2):
        d.rectangle([i * 12, j * 12, i * 12 + 11, j * 12 + 11], fill=hx("#6b3a30" if (i + j) % 2 == 0 else "#5b2f27"))
save(fl, "floor_checker")
wp = Image.new("RGBA", (32, 32), hx("#2c303c"))
d = ImageDraw.Draw(wp)
d.line([(0, 0), (31, 0)], fill=hx("#3b404e"))
d.line([(0, 0), (0, 31)], fill=hx("#262a35"))
for (x, y) in [(3, 3), (28, 3), (3, 28), (28, 28)]:
    d.point((x, y), fill=hx("#4a4f5c"))
save(wp, "wall_panel")

# 從餐館背景裁出圓窗與酒架
src = Image.open(OUT / "diner_bg.png")
ph = src.crop((20, 58, 109, 145)).copy()
mask = Image.new("L", ph.size, 0)
ImageDraw.Draw(mask).rounded_rectangle([0, 0, ph.size[0] - 1, ph.size[1] - 1], radius=16, fill=255)
ph.putalpha(mask)
save(ph, "porthole")
save(src.crop((494, 50, 622, 108)), "shelves")

# 遠景分層（3D 視差用）
W, H = 400, 200
sk = Image.new("RGBA", (W, H))
d = ImageDraw.Draw(sk)
for y in range(H):
    d.line([(0, y), (W, y)], fill=mix(hx("#e8a476"), hx("#f6c595"), y / H))
d.ellipse([300, 26, 318, 44], fill=hx("#fff2da"))
save(sk, "sky_bg")
for i, (seed, base_y, col, rough) in enumerate([(1, 140, "#d58a5e", 4), (2, 160, "#c0703f", 5), (3, 180, "#a85a32", 3)]):
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    mesa_layer(layer, seed, base_y, hx(col), rough)
    save(layer, f"mesa_{i}")

print("unity extras done")


# ================================================================== v0.4：更多礦物（礦脈方塊＋背包圖示）
def ore_tile(name, base, light, dark, chunks, glow=False):
    img = speckled(base, light, dark, sum(map(ord, name)), 4, 6, 0)
    d = ImageDraw.Draw(img)
    r = random.Random(len(name) * 31)
    spots = [(3, 3), (10, 4), (5, 10), (11, 11), (7, 7)]
    for (x, y) in spots[: 4 + (1 if glow else 0)]:
        x += r.randint(-1, 1); y += r.randint(-1, 1)
        c0, c1, c2 = chunks
        d.rectangle([x, y, x + 2, y + 2], fill=c1)
        d.point((x, y), fill=c0); d.point((x + 1, y), fill=c0)
        d.point((x + 2, y + 2), fill=c2)
        if glow:
            d.point((x + 1, y - 1), fill=c0); d.point((x - 1, y + 1), fill=c0)
    save(img, name)


ROCKB = (ROCK, ROCK_L, ROCK_D)
ore_tile("ore_copper", SOIL, SOIL_L, SOIL_D, (hx("#ffc48a"), hx("#d9733a"), hx("#3fae8c")))
ore_tile("ore_titanium", *ROCKB, (hx("#ffffff"), hx("#d6e2f2"), hx("#7f8ba3")))
ore_tile("ore_gold", *ROCKB, (hx("#fff4b0"), hx("#ffcc33"), hx("#b07a12")))
ore_tile("ore_rare", hx("#4a2a4a"), hx("#5e3560"), hx("#341c36"), (hx("#ffe0ff"), hx("#d68cff"), hx("#7a3fb0")), glow=True)


def icon(name, light, mid, dark):
    img = Image.new("RGBA", (12, 10), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    K = hx("#1a1c24")
    d.polygon([(2, 8), (1, 5), (3, 2), (6, 1), (9, 2), (11, 5), (10, 8)], fill=mid, outline=K)
    d.polygon([(3, 3), (6, 2), (7, 4), (4, 5)], fill=light)
    d.line([(4, 7), (9, 7)], fill=dark)
    save(img, name)


icon("icon_iron", hx("#eef4ff"), hx("#9fb3d6"), hx("#5d6c8e"))
icon("icon_copper", hx("#ffc48a"), hx("#d9733a"), hx("#7a3a14"))
icon("icon_titanium", hx("#ffffff"), hx("#d6e2f2"), hx("#7f8ba3"))
icon("icon_gold", hx("#fff4b0"), hx("#ffcc33"), hx("#b07a12"))
icon("icon_rare", hx("#ffe0ff"), hx("#d68cff"), hx("#7a3fb0"))
print("v0.4 minerals done")


# ================================================================== v0.5：農場（星露谷式）
K = hx("#1a1c24")
# 土地三態
g = speckled(hx("#b8693e"), hx("#c97a4a"), hx("#9c5531"), 501, 10, 8, 2)
save(g, "farm_ground")
tl = Image.new("RGBA", (16, 16), hx("#7a4026"))
d = ImageDraw.Draw(tl)
for y in (1, 5, 9, 13):
    d.line([(0, y), (15, y)], fill=hx("#5e2f1b"))
    d.line([(0, y + 1), (15, y + 1)], fill=hx("#8f4f30"))
save(tl, "farm_tilled")
wt = Image.new("RGBA", (16, 16), hx("#4a2617"))
d = ImageDraw.Draw(wt)
for y in (1, 5, 9, 13):
    d.line([(0, y), (15, y)], fill=hx("#36190e"))
    d.line([(0, y + 1), (15, y + 1)], fill=hx("#5c3120"))
for (x, y) in [(3, 3), (11, 7), (6, 12)]:
    d.point((x, y), fill=hx("#7aa8c8"))
save(wt, "farm_wet")
cur = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
d = ImageDraw.Draw(cur)
Y = hx("#ffd24a")
for (a, b) in [((0, 0), (4, 0)), ((0, 0), (0, 4)), ((11, 0), (15, 0)), ((15, 0), (15, 4)), ((0, 15), (4, 15)), ((0, 11), (0, 15)), ((11, 15), (15, 15)), ((15, 11), (15, 15))]:
    d.line([a, b], fill=Y)
save(cur, "tile_cursor")

LEAF = hx("#5cc84a"); LEAF_D = hx("#2f7a2a"); STEM = hx("#3f9a3a")


def plant(stage, kind):
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    if stage == 0:
        d.line([(7, 15), (7, 12)], fill=STEM)
        d.point((6, 12), fill=LEAF); d.point((8, 11), fill=LEAF); d.point((5, 11), fill=LEAF)
        return img
    if kind == "wheat":
        h = {1: 8, 2: 12, 3: 14}[stage]
        col = LEAF if stage < 3 else hx("#e8c24a")
        for x in (4, 7, 10, 12):
            d.line([(x, 15), (x + (1 if x > 7 else 0), 15 - h)], fill=col)
            if stage == 3:
                d.rectangle([x - 1, 15 - h, x + 1, 15 - h + 3], fill=hx("#f6dc7a"), outline=hx("#b08a2a"))
        return img
    # 一般植物：莖＋葉片
    h = {1: 6, 2: 10, 3: 12}[stage]
    d.line([(7, 15), (7, 15 - h)], fill=STEM)
    for i in range(1, h, 3):
        d.polygon([(7, 15 - i), (3, 13 - i), (5, 15 - i)], fill=LEAF, outline=LEAF_D)
        d.polygon([(8, 15 - i), (12, 13 - i), (10, 15 - i)], fill=LEAF, outline=LEAF_D)
    if kind == "potato":
        d.ellipse([3, 15 - h - 3, 11, 15 - h + 2], fill=LEAF, outline=LEAF_D)
        if stage == 3:
            for x in (3, 9):
                d.ellipse([x, 12, x + 4, 15], fill=hx("#e0b070"), outline=hx("#7a5a2a"))
            d.point((6, 3), fill=hx("#f2f2f4")); d.point((8, 4), fill=hx("#f2f2f4"))
    elif kind == "tomato":
        if stage >= 2:
            d.point((4, 8), fill=hx("#ffe28a")); d.point((10, 6), fill=hx("#ffe28a"))
        if stage == 3:
            for (x, y) in [(2, 7), (10, 5), (5, 3), (9, 10)]:
                d.ellipse([x, y, x + 3, y + 3], fill=hx("#ff4a3a"), outline=hx("#8a1a12"))
                d.point((x + 1, y), fill=hx("#ffb0a0"))
    elif kind == "strawberry":
        if stage == 3:
            for (x, y) in [(2, 9), (10, 8), (6, 4)]:
                d.polygon([(x, y), (x + 3, y), (x + 1, y + 4)], fill=hx("#ff6a9a"), outline=hx("#8a1a3a"))
                d.point((x + 1, y + 1), fill=hx("#e6fbff"))
    return img


for kind in ("wheat", "potato", "tomato", "strawberry"):
    for st in range(4):
        save(plant(st, kind), f"crop_{kind}_{st}")


def packet(name, col, dot):
    img = Image.new("RGBA", (12, 12), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rectangle([2, 1, 9, 11], fill=hx("#efe6cf"), outline=K)
    d.rectangle([3, 4, 8, 9], fill=col)
    d.point((5, 6), fill=dot); d.point((6, 7), fill=dot)
    d.line([(3, 2), (8, 2)], fill=hx("#c9b98f"))
    save(img, name)


packet("seed_wheat", hx("#e8c24a"), hx("#fff4b0"))
packet("seed_potato", hx("#b07a3a"), hx("#e0b070"))
packet("seed_tomato", hx("#ff4a3a"), hx("#5cc84a"))
packet("seed_strawberry", hx("#ff6a9a"), hx("#e6fbff"))

hoe = Image.new("RGBA", (12, 12), (0, 0, 0, 0))
d = ImageDraw.Draw(hoe)
d.line([(2, 11), (8, 3)], fill=hx("#a0703a"), width=2)
d.polygon([(7, 1), (11, 1), (11, 4), (8, 4)], fill=hx("#b9bdca"), outline=K)
save(hoe, "tool_hoe")
can = Image.new("RGBA", (12, 12), (0, 0, 0, 0))
d = ImageDraw.Draw(can)
d.rectangle([2, 4, 8, 10], fill=hx("#3f8fe0"), outline=K)
d.line([(8, 6), (11, 3)], fill=hx("#3f8fe0"), width=2)
d.arc([3, 1, 8, 6], 180, 360, fill=K)
d.point((11, 2), fill=hx("#7fd0ff"))
save(can, "tool_can")
spr = Image.new("RGBA", (12, 12), (0, 0, 0, 0))
d = ImageDraw.Draw(spr)
d.rectangle([4, 6, 7, 11], fill=hx("#b9bdca"), outline=K)
d.ellipse([3, 2, 8, 6], fill=hx("#e0a050"), outline=K)
for (x, y) in [(1, 2), (10, 2), (1, 7), (10, 7)]:
    d.point((x, y), fill=hx("#7fd0ff"))
save(spr, "tool_sprinkler")


def dish2(kind):
    img = Image.new("RGBA", (16, 11), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    if kind == "bread":
        d.ellipse([0, 6, 15, 10], fill=hx("#f2f2f4"), outline=K)
        d.ellipse([2, 2, 13, 8], fill=hx("#d9973a"), outline=hx("#7a4a12"))
        for x in (5, 8, 11):
            d.line([(x, 3), (x - 1, 6)], fill=hx("#f2c97a"))
    elif kind == "fries":
        d.polygon([(4, 10), (12, 10), (13, 4), (3, 4)], fill=hx("#e0402a"), outline=K)
        for x in (4, 6, 8, 10, 12):
            d.line([(x, 4), (x, 0 + (x % 3))], fill=hx("#ffd24a"))
    elif kind == "stew":
        d.pieslice([0, -2, 15, 10], 0, 180, fill=hx("#5d6272"), outline=K)
        d.rectangle([1, 3, 14, 4], fill=hx("#e0402a"))
        d.point((5, 3), fill=hx("#f2c780")); d.point((9, 4), fill=hx("#5cc84a"))
    elif kind == "parfait":
        d.polygon([(4, 3), (12, 3), (10, 9), (6, 9)], fill=hx("#e6fbff"), outline=K)
        d.rectangle([5, 5, 11, 6], fill=hx("#ff6a9a"))
        d.ellipse([6, 0, 10, 4], fill=hx("#ff4a7a"), outline=hx("#8a1a3a"))
        d.line([(7, 9), (7, 10)], fill=K); d.line([(5, 10), (10, 10)], fill=K)
    return img


for k in ("bread", "fries", "stew", "parfait"):
    save(dish2(k), f"dish_{k}")
print("v0.5 farm art done")

# ------------------------------------------------------------------ v0.7 劇情角色頭像 32x32


def portrait(kind):
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    K = hx("#1a1c24")
    bgc = {"lia": "#2a3a5a", "ade": "#5a3a22", "mira": "#1f4a3a", "kettle": "#3a3f4c", "gray": "#4a2a3a", "you": "#5a2418"}[kind]
    d.rectangle([0, 0, 31, 31], fill=hx(bgc))
    for y in range(0, 32, 4):
        d.line([(0, y), (31, y)], fill=mix(hx(bgc), (0, 0, 0, 255), 0.18))
    if kind == "kettle":
        # 廚房機器人「小鍋」：圓滾滾的鍋子身體
        d.rounded_rectangle([5, 9, 26, 31], radius=6, fill=hx("#c3c8d4"), outline=K)
        d.rectangle([3, 14, 5, 17], fill=hx("#8a90a0"), outline=K)
        d.rectangle([26, 14, 28, 17], fill=hx("#8a90a0"), outline=K)
        d.rounded_rectangle([8, 13, 23, 22], radius=3, fill=hx("#14161e"))
        d.rectangle([10, 16, 13, 19], fill=hx("#4fe3ff")); d.rectangle([18, 16, 21, 19], fill=hx("#4fe3ff"))
        d.line([(13, 24), (18, 24)], fill=K)
        d.ellipse([11, 3, 20, 10], fill=hx("#a3aaba"), outline=K)
        d.rectangle([14, 0, 17, 3], fill=hx("#ff6a2a"), outline=K)
        d.point((9, 27), fill=hx("#ff4a3a")); d.point((22, 27), fill=hx("#7dff95"))
        return img
    skin = {"lia": "#c98a5e", "ade": "#8a5a3a", "mira": "#f0c8a0", "gray": "#e8c0a0", "you": "#d8a070"}[kind]
    S = hx(skin); SD = mix(S, (0, 0, 0, 255), 0.25)
    # 肩膀與衣服
    cloth = {"lia": "#3f5f9a", "ade": "#e08a2a", "mira": "#eef2f6", "gray": "#2a2a34", "you": "#f4f4f6"}[kind]
    C = hx(cloth)
    d.rounded_rectangle([3, 24, 28, 35], radius=5, fill=C, outline=K)
    d.rectangle([13, 21, 18, 25], fill=SD)
    # 臉
    d.ellipse([8, 7, 23, 24], fill=S, outline=K)
    hair = {"lia": "#2a1a14", "ade": "#1a1a1a", "mira": "#d84a3a", "gray": "#c8c8d0", "you": "#3a2414"}[kind]
    H = hx(hair)
    if kind == "lia":
        d.pieslice([7, 4, 24, 20], 180, 360, fill=H, outline=K)
        d.rectangle([7, 12, 9, 22], fill=H)
        d.rectangle([22, 12, 24, 22], fill=H)
        d.rectangle([5, 25, 26, 27], fill=hx("#ffd24a"))           # 指揮官肩章
        d.point((15, 29), fill=hx("#ffd24a")); d.point((16, 29), fill=hx("#ffd24a"))
    elif kind == "ade":
        d.pieslice([8, 5, 23, 17], 180, 360, fill=H, outline=K)
        d.rectangle([7, 9, 24, 11], fill=hx("#ffd24a"), outline=K)  # 護目鏡帶
        d.rectangle([10, 8, 14, 12], fill=hx("#4fe3ff"), outline=K)
        d.rectangle([17, 8, 21, 12], fill=hx("#4fe3ff"), outline=K)
        d.rectangle([12, 26, 19, 31], fill=hx("#5a5f70"))           # 工具帶
    elif kind == "mira":
        d.pieslice([7, 4, 24, 22], 180, 360, fill=H, outline=K)
        d.ellipse([20, 3, 27, 10], fill=H, outline=K)               # 丸子頭
        d.rectangle([7, 12, 9, 18], fill=H)
        d.rectangle([11, 14, 14, 17], outline=K); d.rectangle([17, 14, 20, 17], outline=K)  # 眼鏡
        d.line([(14, 15), (17, 15)], fill=K)
        d.point((8, 28), fill=hx("#73ff99")); d.point((9, 29), fill=hx("#73ff99"))  # 發光試管
    elif kind == "gray":
        d.pieslice([8, 5, 23, 18], 180, 360, fill=H, outline=K)
        d.line([(11, 21), (20, 21)], fill=H); d.line([(12, 22), (19, 22)], fill=H)  # 鬍子
        d.polygon([(14, 25), (17, 25), (15, 31)], fill=hx("#c43a40"))   # 領帶
        d.rectangle([13, 25, 18, 26], fill=hx("#f4f4f6"))
    elif kind == "you":
        d.rounded_rectangle([8, 1, 23, 10], radius=4, fill=hx("#ffffff"), outline=K)  # 廚師帽
        d.rectangle([9, 8, 22, 10], fill=hx("#e6e6ea"), outline=K)
        d.rectangle([5, 28, 26, 31], fill=hx("#d24a4e"))
    if kind not in ("mira",):
        d.rectangle([12, 15, 13, 16], fill=K); d.rectangle([18, 15, 19, 16], fill=K)
    else:
        d.point((12, 15), fill=K); d.point((19, 15), fill=K)
    d.line([(14, 20), (17, 20)], fill=mix(SD, (0, 0, 0, 255), 0.3))
    d.point((10, 18), fill=mix(S, hx("#ff6a6a"), 0.4)); d.point((21, 18), fill=mix(S, hx("#ff6a6a"), 0.4))
    return img


for k in ("lia", "ade", "mira", "kettle", "gray", "you"):
    save(portrait(k), f"portrait_{k}")

# 結局用：地底的「火星之心」
heart = Image.new("RGBA", (64, 48), (0, 0, 0, 0))
d = ImageDraw.Draw(heart)
rng = random.Random(77)
for i in range(60):
    x, y = rng.randint(2, 61), rng.randint(2, 45)
    r = rng.randint(1, 3)
    d.ellipse([x - r, y - r, x + r, y + r], fill=hx(rng.choice(["#73ff99", "#4fe3ff", "#d68cff"]), rng.randint(90, 200)))
d.polygon([(32, 4), (46, 20), (40, 42), (24, 42), (18, 20)], fill=hx("#b86cff"), outline=hx("#f2d8ff"))
d.polygon([(32, 8), (42, 20), (32, 38)], fill=hx("#d9a6ff"))
d.polygon([(32, 8), (22, 20), (32, 38)], fill=hx("#8a3ae0"))
save(heart, "heart_core")
print("v0.7 story art done")
