"""室內用的佔位像素美術（家、餐館、指揮中心、工作坊、實驗室）。
用法：python Tools/gen_interior_art.py   （需要 Pillow）
先用 16 像素／格畫，再放大 3 倍（最近鄰）存成 48 像素／格，跟開放世界其他圖一致。
地板、牆壁放 Resources/World/Tiles（檔名 wall_ 開頭的會自動變成牆）；家具放 Resources/World/Objects（支點在底部中央）。
"""
import pathlib, random
from PIL import Image, ImageDraw

ROOT = pathlib.Path(__file__).resolve().parent.parent
BASE = ROOT / "Assets" / "MarsDiner" / "Resources" / "World"
K = 3


def hx(s, a=255):
    s = s.lstrip("#")
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)


def shade(c, t):
    if t >= 0:
        return tuple(int(c[i] + (255 - c[i]) * t) for i in range(3)) + (c[3],)
    return tuple(int(c[i] * (1 + t)) for i in range(3)) + (c[3],)


def save(img, sub, name):
    img.resize((img.width * K, img.height * K), Image.NEAREST).save(BASE / sub / f"{name}.png")


O = hx("#1a1c24")

# ================================================================ 地板 16x16
img = Image.new("RGBA", (16, 16), hx("#a8693a"))
d = ImageDraw.Draw(img)
for y in (0, 4, 8, 12):
    d.line([(0, y), (15, y)], fill=hx("#7a4626"))
    off = 6 if (y // 4) % 2 else 11
    d.line([(off, y + 1), (off, y + 3)], fill=hx("#7a4626"))
    d.point((off - 3, y + 2), fill=hx("#c08050"))
save(img, "Tiles", "floor_wood")

img = Image.new("RGBA", (16, 16), hx("#f2efe8"))
d = ImageDraw.Draw(img)
d.rectangle([0, 0, 7, 7], fill=hx("#2a2a34")); d.rectangle([8, 8, 15, 15], fill=hx("#2a2a34"))
save(img, "Tiles", "floor_check")

img = Image.new("RGBA", (16, 16), hx("#dfe8ec"))
d = ImageDraw.Draw(img)
d.line([(0, 0), (15, 0)], fill=hx("#b8c6cc")); d.line([(0, 0), (0, 15)], fill=hx("#b8c6cc"))
d.line([(0, 8), (15, 8)], fill=hx("#c8d4d8")); d.line([(8, 0), (8, 15)], fill=hx("#c8d4d8"))
save(img, "Tiles", "floor_lab")

rng = random.Random(5)
img = Image.new("RGBA", (16, 16), hx("#8a8f99"))
px = img.load()
for _ in range(20):
    px[rng.randrange(16), rng.randrange(16)] = hx(rng.choice(["#7a7f89", "#9aa0aa"]))
d = ImageDraw.Draw(img)
d.line([(0, 15), (15, 15)], fill=hx("#6f7480"))
save(img, "Tiles", "floor_concrete")

img = Image.new("RGBA", (16, 16), hx("#5a6070"))
d = ImageDraw.Draw(img)
d.rectangle([1, 1, 14, 14], outline=hx("#6c7384"))
d.line([(2, 8), (13, 8)], fill=hx("#4c5260"))
for p in ((2, 2), (13, 2), (2, 13), (13, 13)):
    d.point(p, fill=hx("#3a3f4c"))
save(img, "Tiles", "floor_plate")

# ================================================================ 牆（會自動有碰撞）


def wall(name, face, trim, top="#3a2a2a"):
    img = Image.new("RGBA", (16, 16), hx(face))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, 15, 2], fill=hx(top))
    d.line([(0, 3), (15, 3)], fill=shade(hx(face), 0.25))
    for x in (5, 11):
        d.line([(x, 4), (x, 12)], fill=shade(hx(face), -0.08))
    d.rectangle([0, 13, 15, 15], fill=hx(trim))
    d.line([(0, 13), (15, 13)], fill=shade(hx(trim), 0.3))
    save(img, "Tiles", name)


wall("wall_cream", "#e8dcc0", "#8a5a3a")
wall("wall_red", "#c8443a", "#5a2420")
wall("wall_metal", "#a3aaba", "#4f5562", top="#2a2e38")
wall("wall_white", "#eef2f6", "#2f8a6a", top="#2a3440")
wall("wall_wood", "#b9875a", "#5a3a22")
img = Image.new("RGBA", (16, 16), hx("#20161c"))
d = ImageDraw.Draw(img)
d.line([(0, 0), (15, 0)], fill=hx("#3a2a30"))
save(img, "Tiles", "wall_dark")

# ================================================================ 家具（支點在底部中央）


def obj(w, h):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


img, d = obj(18, 28)          # 床（俯視：枕頭在上）
d.rounded_rectangle([0, 0, 17, 27], radius=3, fill=hx("#7a4626"), outline=O)
d.rectangle([2, 2, 15, 25], fill=hx("#f2efe8"))
d.rounded_rectangle([3, 3, 14, 8], radius=2, fill=hx("#ffffff"), outline=hx("#c8c8d0"))
d.rectangle([2, 11, 15, 25], fill=hx("#e0622a"))
d.line([(2, 11), (15, 11)], fill=hx("#ffd24a"))
save(img, "Objects", "bed")

img, d = obj(24, 18)          # 木桌
d.rectangle([1, 1, 22, 11], fill=hx("#a8693a"), outline=O)
d.line([(2, 2), (21, 2)], fill=hx("#c88a5a"))
d.rectangle([2, 12, 4, 17], fill=hx("#6a3a20")); d.rectangle([19, 12, 21, 17], fill=hx("#6a3a20"))
d.ellipse([9, 3, 14, 7], fill=hx("#e3e6ee"), outline=O)
save(img, "Objects", "table_wood")

img, d = obj(10, 12)          # 椅子
d.rectangle([1, 0, 8, 4], fill=hx("#8a5030"), outline=O)
d.rectangle([1, 5, 8, 8], fill=hx("#a8693a"), outline=O)
d.line([(2, 9), (2, 11)], fill=O); d.line([(7, 9), (7, 11)], fill=O)
save(img, "Objects", "chair")

img, d = obj(18, 14)          # 寶箱／收納箱
d.rectangle([0, 3, 17, 13], fill=hx("#8a5a30"), outline=O)
d.rectangle([0, 0, 17, 5], fill=hx("#a8703a"), outline=O)
d.rectangle([7, 4, 10, 8], fill=hx("#ffd24a"), outline=O)
save(img, "Objects", "chest")

img, d = obj(12, 18)          # 盆栽
d.polygon([(2, 10), (9, 10), (8, 17), (3, 17)], fill=hx("#c8643a"), outline=O)
for cx, cy in ((5, 5), (8, 3), (3, 7), (8, 8), (6, 2)):
    d.ellipse([cx - 2, cy - 2, cx + 2, cy + 2], fill=hx("#5cc84a"), outline=hx("#2f7a2a"))
save(img, "Objects", "plant")

img, d = obj(32, 20)          # 地毯（可以走過去）
d.rounded_rectangle([0, 0, 31, 19], radius=4, fill=hx("#3f5f9a"), outline=hx("#2a3f6a"))
d.rounded_rectangle([3, 3, 28, 16], radius=3, outline=hx("#ffd24a"))
d.ellipse([12, 6, 19, 13], outline=hx("#e0622a"))
save(img, "Objects", "rug")

img, d = obj(20, 20)          # 書架
d.rectangle([0, 0, 19, 19], fill=hx("#7a4626"), outline=O)
for y in (2, 8, 14):
    d.rectangle([2, y, 17, y + 4], fill=hx("#3a2010"))
    for i, x in enumerate(range(3, 17, 3)):
        d.rectangle([x, y + 1, x + 1, y + 4], fill=hx(["#e0402a", "#4fb4ff", "#ffd24a", "#7dff95", "#d68cff"][i % 5]))
save(img, "Objects", "shelf")

img, d = obj(16, 14)          # 窗戶（掛在牆上，看得到火星）
d.rectangle([0, 0, 15, 13], fill=hx("#8d93a3"), outline=O)
d.rectangle([2, 2, 13, 11], fill=hx("#e8945a"))
d.rectangle([2, 8, 13, 11], fill=hx("#b85a32"))
d.line([(8, 2), (8, 11)], fill=hx("#8d93a3"))
save(img, "Objects", "window")

img, d = obj(16, 8)           # 出口地墊
d.rounded_rectangle([0, 0, 15, 7], radius=2, fill=hx("#8a3a2a"), outline=hx("#5a2418"))
d.line([(3, 3), (12, 3)], fill=hx("#ffd24a")); d.line([(3, 5), (12, 5)], fill=hx("#ffd24a"))
save(img, "Objects", "door_mat")

# 餐館：圓桌、櫃台＋爐子、霓虹招牌、點唱機
img, d = obj(20, 18)
d.ellipse([1, 0, 18, 11], fill=hx("#e3e6ee"), outline=O)
d.ellipse([6, 3, 13, 8], fill=hx("#ff6a9a"))
d.rectangle([8, 11, 11, 17], fill=hx("#8d93a3"), outline=O)
save(img, "Objects", "diner_table")
img, d = obj(10, 10)
d.ellipse([0, 0, 9, 7], fill=hx("#c8302a"), outline=O)
d.rectangle([4, 7, 5, 9], fill=hx("#8d93a3"))
save(img, "Objects", "stool")
img, d = obj(48, 22)
d.rectangle([0, 6, 47, 21], fill=hx("#c3c8d4"), outline=O)
d.rectangle([0, 0, 47, 7], fill=hx("#e3e6ee"), outline=O)
for i, x in enumerate((4, 16, 28)):
    d.ellipse([x, 1, x + 8, 6], fill=hx("#2a2e38"), outline=O)
    d.ellipse([x + 2, 2, x + 6, 5], fill=hx("#ff6a2a" if i == 1 else "#5a5f70"))
d.rectangle([38, 1, 45, 6], fill=hx("#7fd0ff"), outline=O)
d.rectangle([3, 10, 44, 18], fill=hx("#a3aaba"))
for x in range(6, 44, 8):
    d.rectangle([x, 12, x + 4, 16], fill=hx("#5d6372"))
save(img, "Objects", "kitchen_counter")
img, d = obj(40, 14)
d.rounded_rectangle([0, 0, 39, 13], radius=3, fill=hx("#2a1020"), outline=hx("#ff5fae"))
d.ellipse([4, 2, 13, 11], outline=hx("#ffd24a"))            # 霓虹行星
d.line([(2, 8), (15, 5)], fill=hx("#ff5fae"))
d.line([(19, 3), (19, 10)], fill=hx("#4fe3ff"))              # 叉子
for x in (17, 19, 21):
    d.line([(x, 3), (x, 5)], fill=hx("#4fe3ff"))
d.line([(25, 4), (36, 4)], fill=hx("#ffd24a")); d.line([(25, 7), (33, 7)], fill=hx("#ff5fae")); d.line([(25, 10), (35, 10)], fill=hx("#4fe3ff"))
save(img, "Objects", "neon_sign")
img, d = obj(14, 22)
d.rounded_rectangle([0, 0, 13, 21], radius=5, fill=hx("#c8302a"), outline=O)
d.rectangle([2, 6, 11, 13], fill=hx("#ffd24a"), outline=O)
for y in (15, 17, 19):
    d.line([(2, y), (11, y)], fill=hx("#ff8aa8"))
save(img, "Objects", "jukebox")

# 指揮中心：控制台、大螢幕
img, d = obj(32, 18)
d.rectangle([0, 4, 31, 17], fill=hx("#5d6372"), outline=O)
d.polygon([(2, 4), (29, 4), (27, 0), (4, 0)], fill=hx("#3a3f4c"), outline=O)
for i, x in enumerate(range(4, 28, 6)):
    d.rectangle([x, 1, x + 3, 3], fill=hx(["#7dff95", "#ff4a3a", "#4fe3ff", "#ffd24a"][i % 4]))
d.rectangle([4, 7, 27, 13], fill=hx("#14303c"), outline=O)
d.line([(6, 10), (12, 8), (18, 11), (25, 9)], fill=hx("#4fe3ff"))
save(img, "Objects", "console")
img, d = obj(48, 26)
d.rectangle([0, 0, 47, 25], fill=hx("#2a2e38"), outline=O)
d.rectangle([3, 3, 44, 22], fill=hx("#14303c"))
d.ellipse([6, 6, 22, 20], outline=hx("#e8945a"))
d.ellipse([10, 9, 18, 17], fill=hx("#c8643a"))
for y, w in ((7, 16), (11, 12), (15, 18), (19, 9)):
    d.line([(26, y), (26 + w, y)], fill=hx("#7dff95"))
save(img, "Objects", "big_screen")

# 工作坊：工作台、木箱、工具架
img, d = obj(32, 18)
d.rectangle([0, 0, 31, 11], fill=hx("#8a5a30"), outline=O)
d.line([(1, 1), (30, 1)], fill=hx("#b9875a"))
d.rectangle([3, 3, 10, 7], fill=hx("#5d6372"), outline=O)
d.line([(14, 5), (22, 3)], fill=hx("#c3c8d4")); d.rectangle([24, 3, 28, 8], fill=hx("#e0622a"), outline=O)
d.rectangle([2, 12, 4, 17], fill=hx("#5a3a22")); d.rectangle([27, 12, 29, 17], fill=hx("#5a3a22"))
save(img, "Objects", "workbench")
img, d = obj(16, 16)
d.rectangle([0, 2, 15, 15], fill=hx("#b9875a"), outline=O)
d.rectangle([0, 0, 15, 4], fill=hx("#d0a070"), outline=O)
d.line([(1, 6), (14, 14)], fill=hx("#8a5a30")); d.line([(14, 6), (1, 14)], fill=hx("#8a5a30"))
save(img, "Objects", "crate")
img, d = obj(24, 20)
d.rectangle([0, 0, 23, 19], fill=hx("#5d6372"), outline=O)
for x in range(2, 22, 2):
    d.point((x, 2), fill=hx("#3a3f4c"))
d.line([(4, 3), (4, 14)], fill=hx("#c3c8d4")); d.rectangle([3, 3, 6, 6], fill=hx("#8d93a3"))
d.line([(10, 3), (10, 15)], fill=hx("#e0622a")); d.line([(16, 3), (16, 12)], fill=hx("#ffd24a"))
d.rectangle([14, 12, 19, 16], fill=hx("#c3c8d4"), outline=O)
save(img, "Objects", "tool_rack")

# 實驗室：實驗桌、培養槽
img, d = obj(32, 18)
d.rectangle([0, 2, 31, 17], fill=hx("#eef2f6"), outline=O)
d.rectangle([0, 0, 31, 4], fill=hx("#c8d4d8"), outline=O)
for x, c in ((4, "#73ff99"), (10, "#4fe3ff"), (16, "#d68cff")):
    d.rectangle([x, 0, x + 2, 3], fill=hx(c))
d.rectangle([22, 6, 29, 12], fill=hx("#14303c"), outline=O)
d.point((25, 9), fill=hx("#73ff99"))
save(img, "Objects", "lab_bench")
img, d = obj(14, 26)
d.rectangle([1, 20, 12, 25], fill=hx("#5d6372"), outline=O)
d.rounded_rectangle([1, 2, 12, 21], radius=4, fill=hx("#2a6a5a"), outline=O)
d.rounded_rectangle([3, 4, 10, 19], radius=3, fill=hx("#73ff99"))
for p in ((5, 7), (8, 11), (6, 15), (8, 6)):
    d.point(p, fill=hx("#eaffef"))
d.rectangle([1, 0, 12, 3], fill=hx("#8d93a3"), outline=O)
save(img, "Objects", "specimen_tank")

print("interior art done")
