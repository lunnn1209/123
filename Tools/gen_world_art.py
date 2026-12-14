"""開放世界（俯視）用的佔位像素美術。
用法：python Tools/gen_world_art.py   （需要 Pillow）
輸出到 Assets/MarsDiner/Resources/World/{Tiles,Objects,Chars}，16 像素 = 1 格。
Tiles 的支點在中心；Objects / Chars 的支點在底部中央（Unity 匯入設定由編輯器腳本自動處理）。
換正式美術時，用同樣檔名、同樣尺寸覆蓋即可。
"""
import pathlib, random
from PIL import Image, ImageDraw

ROOT = pathlib.Path(__file__).resolve().parent.parent
BASE = ROOT / "Assets" / "MarsDiner" / "Resources" / "World"
for sub in ("Tiles", "Objects", "Chars"):
    (BASE / sub).mkdir(parents=True, exist_ok=True)


def hx(s, a=255):
    s = s.lstrip("#")
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)


def shade(c, t):
    """t > 0 變亮、t < 0 變暗。"""
    if t >= 0:
        return tuple(int(c[i] + (255 - c[i]) * t) for i in range(3)) + (c[3],)
    return tuple(int(c[i] * (1 + t)) for i in range(3)) + (c[3],)


def save(img, sub, name):
    img.save(BASE / sub / f"{name}.png")


K = hx("#1a1c24")

# ================================================================ 地面磚 16x16


def noise_tile(base, seed, specks, dark=-0.12, light=0.1):
    rng = random.Random(seed)
    img = Image.new("RGBA", (16, 16), hx(base))
    px = img.load()
    for _ in range(specks):
        x, y = rng.randrange(16), rng.randrange(16)
        px[x, y] = shade(hx(base), dark if rng.random() < 0.6 else light)
    return img


for i in range(4):
    save(noise_tile("#c4693d", 10 + i, 22 + i * 4), "Tiles", f"sand_{i}")
save(noise_tile("#8e4a30", 20, 40, -0.2, 0.12), "Tiles", "gravel")
save(noise_tile("#d68a55", 21, 14, -0.08, 0.08), "Tiles", "path")

# 農地底土
img = noise_tile("#7a3e26", 22, 30, -0.18, 0.08)
save(img, "Tiles", "farmland")

# 殖民地金屬地板
img = Image.new("RGBA", (16, 16), hx("#7d8494"))
d = ImageDraw.Draw(img)
d.line([(0, 0), (15, 0)], fill=hx("#9aa1b0")); d.line([(0, 0), (0, 15)], fill=hx("#9aa1b0"))
d.line([(0, 15), (15, 15)], fill=hx("#5d6372")); d.line([(15, 0), (15, 15)], fill=hx("#5d6372"))
for p in ((2, 2), (13, 2), (2, 13), (13, 13)):
    d.point(p, fill=hx("#4d5260"))
save(img, "Tiles", "metal")

# 懸崖（不能走）：上面是岩頂、下面一條陰影
img = noise_tile("#5e2f1f", 23, 26, -0.2, 0.15)
d = ImageDraw.Draw(img)
d.line([(0, 0), (15, 0)], fill=hx("#8a4a32"))
d.rectangle([0, 12, 15, 15], fill=hx("#3a1c12"))
d.line([(0, 12), (15, 12)], fill=hx("#2a120c"))
save(img, "Tiles", "cliff")

# 冰池（不能走）
img = Image.new("RGBA", (16, 16), hx("#8fd8f0"))
d = ImageDraw.Draw(img)
d.line([(2, 4), (7, 4)], fill=hx("#e8fbff")); d.line([(9, 10), (13, 10)], fill=hx("#e8fbff"))
d.point((5, 12), fill=hx("#5fb4d8")); d.point((12, 3), fill=hx("#5fb4d8"))
save(img, "Tiles", "ice")

# 圍欄（不能走）：水平
img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.rectangle([0, 6, 15, 7], fill=hx("#b9bdca")); d.rectangle([0, 10, 15, 11], fill=hx("#9aa0ae"))
d.rectangle([1, 3, 3, 14], fill=hx("#8d93a3"), outline=K)
d.rectangle([12, 3, 14, 14], fill=hx("#8d93a3"), outline=K)
save(img, "Tiles", "fence")

# 裝飾：小石頭、隕石坑、草、碎晶
img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.ellipse([3, 8, 8, 12], fill=hx("#9a5236"), outline=hx("#5e2f1f")); d.ellipse([9, 4, 12, 7], fill=hx("#a85a3a"), outline=hx("#5e2f1f"))
save(img, "Tiles", "pebbles")
img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.ellipse([1, 3, 14, 13], fill=hx("#a85230")); d.ellipse([3, 5, 12, 12], fill=hx("#7a3a22")); d.arc([1, 3, 14, 13], 180, 360, fill=hx("#e08a58"))
save(img, "Tiles", "crater")
img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
for x, h in ((4, 5), (7, 7), (10, 4), (12, 6)):
    d.line([(x, 13), (x, 13 - h)], fill=hx("#9acb5a")); d.point((x, 13 - h), fill=hx("#d8ff8a"))
save(img, "Tiles", "moss")

# ================================================================ 物件（支點在底部中央）


def building(w, h, wall, roof, sign_color=None, door=True, windows=2, name=None):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    roof_h = h // 2
    # 牆
    d.rectangle([1, roof_h - 2, w - 2, h - 2], fill=hx(wall), outline=K)
    d.line([(2, h - 3), (w - 3, h - 3)], fill=shade(hx(wall), -0.25))
    # 屋頂（俯視的 3/4 視角：看得到屋頂）
    d.rounded_rectangle([0, 1, w - 1, roof_h + 1], radius=4, fill=hx(roof), outline=K)
    for y in range(4, roof_h, 4):
        d.line([(3, y), (w - 4, y)], fill=shade(hx(roof), -0.12))
    d.line([(3, 3), (w - 4, 3)], fill=shade(hx(roof), 0.25))
    # 門
    if door:
        dw = 8
        dx = w // 2 - dw // 2
        d.rectangle([dx, h - 12, dx + dw, h - 2], fill=hx("#2f3440"), outline=K)
        d.line([(dx + dw // 2, h - 11), (dx + dw // 2, h - 3)], fill=hx("#4fe3ff"))
    # 窗
    for i in range(windows):
        wx = 5 + i * ((w - 18) // max(1, windows - 1)) if windows > 1 else 5
        if abs(wx + 3 - w // 2) < 8:
            continue
        d.rectangle([wx, roof_h + 3, wx + 6, roof_h + 8], fill=hx("#7fd0ff"), outline=K)
        d.point((wx + 1, roof_h + 4), fill=hx("#e8fbff"))
    if sign_color:
        d.rectangle([w // 2 - 10, roof_h - 1, w // 2 + 10, roof_h + 2], fill=hx(sign_color), outline=K)
    return img, d


img, d = building(48, 40, "#e3e6ee", "#d8743a", windows=2)
save(img, "Objects", "home")
img, d = building(80, 56, "#e3e6ee", "#c8302a", sign_color="#ff5fae", windows=4)
d.rectangle([20, 12, 60, 20], fill=hx("#2a1020"), outline=hx("#ff5fae"))
d.line([(24, 16), (56, 16)], fill=hx("#ffd24a"))
save(img, "Objects", "diner")
img, d = building(56, 48, "#c3c8d4", "#3f5f9a", sign_color="#ffd24a", windows=3)
d.line([(44, 1), (44, -6)], fill=K)
save(img, "Objects", "command")
img, d = building(56, 44, "#b9a58a", "#e08a2a", windows=2)
d.rectangle([4, 30, 14, 40], fill=hx("#5a5f70"), outline=K)  # 工具箱
save(img, "Objects", "workshop")
img, d = building(48, 44, "#eef2f6", "#2f8a6a", windows=2)
d.ellipse([34, 6, 44, 16], fill=hx("#73ff99"), outline=K)
save(img, "Objects", "lab")

# 種子攤
img = Image.new("RGBA", (40, 36), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.rectangle([3, 16, 36, 34], fill=hx("#e3e6ee"), outline=K)
d.rectangle([6, 20, 33, 26], fill=hx("#8cff7a"), outline=K)
for i in range(5):
    d.rectangle([i * 8, 4, i * 8 + 7, 14], fill=hx("#e0622a" if i % 2 == 0 else "#f4f4f6"), outline=K)
d.line([(4, 15), (4, 34)], fill=K); d.line([(35, 15), (35, 34)], fill=K)
for i, c in enumerate(("#ffd24a", "#c98a5e", "#e0402a", "#ff6a9a")):
    d.rectangle([8 + i * 6, 28, 11 + i * 6, 31], fill=hx(c))
save(img, "Objects", "seed_stall")

# 水箱
img = Image.new("RGBA", (24, 28), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.rounded_rectangle([2, 6, 21, 26], radius=4, fill=hx("#3f6fa0"), outline=K)
d.ellipse([2, 1, 21, 11], fill=hx("#9aa1b4"), outline=K)
d.rectangle([8, 14, 15, 20], fill=hx("#7fd0ff"), outline=K)
d.line([(5, 9), (5, 24)], fill=hx("#5a8ac0"))
save(img, "Objects", "water_tank")

# 氣閘（通往地底）
img = Image.new("RGBA", (64, 48), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.rounded_rectangle([0, 2, 63, 46], radius=8, fill=hx("#6e3a26"), outline=K)
d.rectangle([12, 14, 51, 46], fill=hx("#8d93a3"), outline=K)
d.rectangle([18, 20, 45, 46], fill=hx("#2a2e38"), outline=K)
for y in range(22, 46, 4):
    d.line([(19, y), (44, y)], fill=hx("#ffd24a" if (y // 4) % 2 else "#1a1c24"))
d.rectangle([26, 8, 37, 13], fill=hx("#ff6a2a"), outline=K)
d.point((14, 17), fill=hx("#7dff95")); d.point((49, 17), fill=hx("#ff4a3a"))
save(img, "Objects", "airlock")

# 建地與六種建築
img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.rectangle([1, 8, 30, 30], fill=hx("#8e4a30"), outline=hx("#5e2f1f"))
for x in range(2, 30, 4):
    d.point((x, 8), fill=hx("#ffd24a")); d.point((x, 30), fill=hx("#ffd24a"))
d.rectangle([13, 2, 15, 16], fill=hx("#8d93a3"))
d.rectangle([9, 2, 22, 8], fill=hx("#e3e6ee"), outline=K)
save(img, "Objects", "plot_empty")


def bld(name, w, h, body, top, extra=None):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([1, h // 3, w - 2, h - 2], radius=3, fill=hx(body), outline=K)
    d.rounded_rectangle([0, 1, w - 1, h // 3 + 3], radius=5, fill=hx(top), outline=K)
    if extra:
        extra(d, w, h)
    save(img, "Objects", "bld_" + name)


bld("greenhouse", 40, 36, "#9ad8c0", "#c8fff0", lambda d, w, h: [d.line([(x, 3), (x, h - 3)], fill=hx("#5fb48a")) for x in range(6, w - 4, 7)] + [d.ellipse([10, 20, 16, 26], fill=hx("#5cc84a")), d.ellipse([22, 22, 28, 28], fill=hx("#5cc84a"))])
bld("icemaker", 36, 36, "#c3c8d4", "#7fd0ff", lambda d, w, h: [d.rectangle([10, 18, 25, 30], fill=hx("#e8fbff"), outline=K)])
bld("o2plant", 36, 40, "#e3e6ee", "#4fb4ff", lambda d, w, h: [d.ellipse([8, 18, 27, 34], fill=hx("#4fe3ff"), outline=K), d.text((14, 21), "O2", fill=hx("#14303c"))])
bld("refinery", 40, 40, "#8d93a3", "#e08a2a", lambda d, w, h: [d.rectangle([28, 0, 34, 14], fill=hx("#5d6372"), outline=K), d.rectangle([8, 20, 30, 30], fill=hx("#ff8a3a"), outline=K)])
bld("expand", 48, 36, "#e3e6ee", "#c8302a", lambda d, w, h: [d.rectangle([8, 18, 40, 28], fill=hx("#ffd24a"), outline=K)])
bld("tower", 28, 64, "#a3aaba", "#c3c8d4", lambda d, w, h: [d.line([(14, 2), (14, 40)], fill=K), d.ellipse([6, 4, 22, 14], outline=hx("#4fe3ff")), d.point((14, 2), fill=hx("#ff4a3a"))])

# 採集點
img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
for x0, h in ((3, 9), (7, 13), (11, 8)):
    d.polygon([(x0, 15), (x0 + 3, 15), (x0 + 1, 15 - h)], fill=hx("#9ff0ff"), outline=hx("#3fa0c8"))
save(img, "Objects", "forage_ice")
img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
for cx, cy, r in ((5, 10, 4), (11, 11, 3), (8, 6, 3)):
    d.rectangle([cx - 1, cy, cx, cy + 4], fill=hx("#e8dcc8"))
    d.pieslice([cx - r, cy - r, cx + r, cy + r], 180, 360, fill=hx("#b86cff"), outline=hx("#6a2aa0"))
save(img, "Objects", "forage_fungus")
img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.polygon([(1, 15), (5, 7), (10, 9), (15, 15)], fill=hx("#8d93a3"), outline=K)
d.rectangle([6, 10, 9, 13], fill=hx("#c98a4e")); d.point((11, 11), fill=hx("#e3e6ee"))
save(img, "Objects", "forage_scrap")
img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.ellipse([3, 6, 13, 15], fill=hx("#3a1c12"), outline=K)
for p in ((6, 9), (9, 11), (8, 8)):
    d.point(p, fill=hx("#73ff99"))
save(img, "Objects", "forage_microbe")
img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))   # 採完之後的痕跡
d = ImageDraw.Draw(img)
d.ellipse([4, 11, 12, 15], fill=hx("#8e4a30"))
save(img, "Objects", "forage_empty")

# 大石頭、告示牌、路燈、太陽能板、探勘車、小圓頂
img = Image.new("RGBA", (24, 20), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.polygon([(1, 19), (3, 7), (10, 2), (19, 4), (23, 14), (21, 19)], fill=hx("#8a4630"), outline=K)
d.line([(5, 8), (10, 4), (17, 6)], fill=hx("#b8683e"))
save(img, "Objects", "boulder")
img = Image.new("RGBA", (12, 16), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.rectangle([5, 8, 6, 15], fill=hx("#7a5a3a")); d.rectangle([0, 1, 11, 9], fill=hx("#d8b07a"), outline=K)
d.line([(2, 4), (9, 4)], fill=hx("#7a5a3a")); d.line([(2, 6), (7, 6)], fill=hx("#7a5a3a"))
save(img, "Objects", "sign")
img = Image.new("RGBA", (8, 28), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.rectangle([3, 6, 4, 27], fill=hx("#5d6372")); d.rectangle([1, 1, 6, 6], fill=hx("#ffe2b8"), outline=K)
save(img, "Objects", "lamp")
img = Image.new("RGBA", (32, 20), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.polygon([(2, 14), (8, 2), (30, 2), (26, 14)], fill=hx("#2a3a6a"), outline=K)
for x in range(10, 30, 5):
    d.line([(x, 3), (x - 4, 13)], fill=hx("#4f6fb0"))
d.rectangle([14, 14, 16, 19], fill=hx("#5d6372"))
save(img, "Objects", "solar")
img = Image.new("RGBA", (32, 24), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.rounded_rectangle([2, 4, 29, 17], radius=3, fill=hx("#e3e6ee"), outline=K)
d.rectangle([6, 6, 14, 11], fill=hx("#7fd0ff"), outline=K)
for x in (6, 16, 25):
    d.ellipse([x - 3, 15, x + 3, 21], fill=hx("#2a2e38"), outline=K)
save(img, "Objects", "rover")
img = Image.new("RGBA", (40, 32), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.pieslice([0, 2, 39, 50], 180, 360, fill=hx("#e6e9f0"), outline=K)
d.rectangle([0, 26, 39, 31], fill=hx("#c3c8d4"), outline=K)
d.arc([6, 8, 33, 44], 200, 340, fill=hx("#9aa1b4"))
save(img, "Objects", "dome")

# 灑水器（俯視）、對話提示「!」
img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.ellipse([3, 6, 12, 15], fill=hx("#b9bdca"), outline=K)
d.ellipse([5, 3, 10, 8], fill=hx("#e0a050"), outline=K)
d.point((7, 5), fill=hx("#7fd0ff"))
save(img, "Objects", "sprinkler")
img = Image.new("RGBA", (8, 12), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.rounded_rectangle([0, 0, 7, 11], radius=2, fill=hx("#ffd24a"), outline=K)
d.rectangle([3, 2, 4, 6], fill=K); d.rectangle([3, 8, 4, 9], fill=K)
save(img, "Objects", "talk_mark")

# ================================================================ 角色 16x24（四方向、三格：站、走 1、走 2）


def person(view, frame, suit, visor, accent, helmet=True, hair=None, skin="#c98a5e", hat=None):
    img = Image.new("RGBA", (16, 24), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    S = hx(suit)
    leg = [0, 0]
    if frame == 1: leg = [-1, 1]
    if frame == 2: leg = [1, -1]
    # 腳
    d.rectangle([4, 19 + min(0, leg[0]), 6, 23 + min(0, leg[0])], fill=shade(S, -0.35), outline=K)
    d.rectangle([9, 19 + min(0, leg[1]), 11, 23 + min(0, leg[1])], fill=shade(S, -0.35), outline=K)
    # 身體
    d.rounded_rectangle([3, 11, 12, 20], radius=2, fill=S, outline=K)
    d.line([(4, 15), (11, 15)], fill=hx(accent))
    if view == "up":
        d.rectangle([5, 12, 10, 17], fill=shade(S, -0.15), outline=K)  # 背包
    # 頭
    if helmet:
        d.ellipse([2, 1, 13, 12], fill=hx("#f2f2f4"), outline=K)
        if view == "down":
            d.rounded_rectangle([4, 4, 11, 9], radius=2, fill=hx(visor), outline=K)
            d.point((9, 5), fill=hx("#ffe28a"))
        elif view == "side":
            d.rounded_rectangle([7, 4, 13, 9], radius=2, fill=hx(visor), outline=K)
    else:
        d.ellipse([3, 2, 12, 12], fill=hx(skin), outline=K)
        if hair:
            if view == "up":
                d.ellipse([3, 1, 12, 11], fill=hx(hair), outline=K)
            else:
                d.pieslice([3, 1, 12, 9], 180, 360, fill=hx(hair), outline=K)
        if view == "down":
            d.point((6, 7), fill=K); d.point((9, 7), fill=K)
        elif view == "side":
            d.point((10, 7), fill=K)
        if hat:
            hat(d)
    return img


# 玩家（太空衣主廚）
for view in ("down", "up", "side"):
    for f in range(3):
        save(person(view, f, "#eceef2", "#e8972c", "#e0622a"), "Chars", f"player_{view}_{f}")

# NPC：兩格（站、輕微晃動）
NPCS = {
    "lia": dict(suit="#3f5f9a", visor="#000000", accent="#ffd24a", helmet=False, hair="#2a1a14", skin="#c98a5e"),
    "ade": dict(suit="#e08a2a", visor="#000000", accent="#5a5f70", helmet=False, hair="#1a1a1a", skin="#8a5a3a",
                hat=lambda d: d.rectangle([3, 4, 12, 5], fill=hx("#ffd24a"))),
    "mira": dict(suit="#eef2f6", visor="#000000", accent="#73ff99", helmet=False, hair="#d84a3a", skin="#f0c8a0"),
    "gray": dict(suit="#2a2a34", visor="#000000", accent="#c43a40", helmet=False, hair="#c8c8d0", skin="#e8c0a0"),
}
for nid, kw in NPCS.items():
    for f in range(2):
        img = person("down", 0, **kw)
        if f == 1:
            img = img.transform(img.size, Image.AFFINE, (1, 0, 0, 0, 1, 1))  # 往下 1 像素：呼吸感
        save(img, "Chars", f"npc_{nid}_{f}")
# 小鍋：圓滾滾的機器人
for f in range(2):
    img = Image.new("RGBA", (16, 24), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    o = f
    d.rounded_rectangle([2, 8 + o, 13, 22], radius=4, fill=hx("#c3c8d4"), outline=K)
    d.rounded_rectangle([4, 11 + o, 11, 16 + o], radius=2, fill=hx("#14161e"))
    d.rectangle([5, 13 + o, 6, 14 + o], fill=hx("#4fe3ff")); d.rectangle([9, 13 + o, 10, 14 + o], fill=hx("#4fe3ff"))
    d.ellipse([5, 3 + o, 10, 8 + o], fill=hx("#a3aaba"), outline=K)
    d.rectangle([7, 0 + o, 8, 3 + o], fill=hx("#ff6a2a"))
    save(img, "Chars", f"npc_kettle_{f}")

print("world art done:", sum(1 for _ in BASE.rglob("*.png")), "png")
