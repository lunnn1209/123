"""產生溫室農場（v0.35）用的佔位美術：草地、水、玻璃牆、花、樹、灌木。
之後可以交給 Gemini 重畫，檔名與尺寸不變即可。
用法：python3 gen_greenhouse_farm.py <MarsDiner 資料夾>
"""
import random
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[1]
TILES = ROOT / "Resources/World/Tiles"
OBJS = ROOT / "Resources/World/Objects"
S = 3  # 先畫 16px 再放大 3 倍 = 48px，跟其他像素圖一樣粗


def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def up(im):
    return im.resize((im.width * S, im.height * S), Image.NEAREST)


def grass(seed):
    rnd = random.Random(seed)
    im = Image.new("RGBA", (16, 16), hexc("#5d9a3c"))
    px = im.load()
    for _ in range(26):
        x, y = rnd.randrange(16), rnd.randrange(16)
        px[x, y] = hexc(rnd.choice(["#6fb046", "#4f8a33", "#79bd4e", "#558f37"]))
    for _ in range(5):  # 小草葉
        x, y = rnd.randrange(16), rnd.randrange(1, 16)
        px[x, y] = hexc("#8fd35c")
        px[x, y - 1] = hexc("#a6e06c")
    return up(im)


def water(seed):
    rnd = random.Random(seed)
    im = Image.new("RGBA", (16, 16), hexc("#2f78c2"))
    px = im.load()
    for _ in range(20):
        x, y = rnd.randrange(16), rnd.randrange(16)
        px[x, y] = hexc(rnd.choice(["#2a6cb0", "#3584d2"]))
    for _ in range(3):  # 波光
        x, y = rnd.randrange(1, 14), rnd.randrange(16)
        for k in range(3):
            px[x + k, y] = hexc("#9fd8ff")
    return up(im)


def glass_wall():
    im = Image.new("RGBA", (16, 16), hexc("#9ed6e6"))
    px = im.load()
    for x in range(16):
        for y in range(16):
            if x in (0, 15) or y in (0, 1, 15):
                px[x, y] = hexc("#5b6b80")
            elif x == 8:
                px[x, y] = hexc("#71839a")
            elif (x - y) % 9 in (0, 1) and y < 12:
                px[x, y] = hexc("#e6fbff")
            elif y > 11:
                px[x, y] = hexc("#7fb8cc")
    return up(im)


def flowers(seed, cols):
    rnd = random.Random(seed)
    im = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    px = im.load()
    for _ in range(4):
        x, y = rnd.randrange(2, 14), rnd.randrange(3, 14)
        c = hexc(rnd.choice(cols))
        px[x, y] = hexc("#fff3a8")
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            px[x + dx, y + dy] = c
        px[x, y + 2] = hexc("#3f7a2a")
    return up(im)


def tree(kind):
    """kind a：圓圓的綠樹；b：結紅果的果樹。大小 32x40 → 96x120。"""
    w, h = 32, 40
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    rnd = random.Random(7 if kind == "a" else 11)
    out = hexc("#1b2a1c")
    # 樹幹
    for y in range(26, 39):
        for x in range(13, 19):
            px[x, y] = hexc("#7a4f2e" if x < 17 else "#5e3b22")
    for x in range(12, 20):
        px[x, 39] = out
    # 樹冠：幾個圓疊在一起
    blobs = [(16, 14, 11), (9, 18, 7), (23, 18, 7), (16, 8, 8)]
    base = hexc("#3e8a35" if kind == "a" else "#4a9a3a")
    light = hexc("#62b84a" if kind == "a" else "#72c656")
    dark = hexc("#2c6a29")
    for y in range(h):
        for x in range(w):
            inside = False
            for cx, cy, r in blobs:
                if (x - cx) ** 2 + (y - cy) ** 2 <= r * r:
                    inside = True
                    break
            if not inside:
                continue
            c = base
            if y < 12 and (x + y) % 5 == 0:
                c = light
            elif y > 20:
                c = dark
            elif rnd.random() < 0.12:
                c = light
            px[x, y] = c
    # 外框
    pts = [(x, y) for y in range(h) for x in range(w) if px[x, y][3] > 0]
    edge = set()
    for x, y in pts:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < w and 0 <= ny < h and px[nx, ny][3] == 0:
                edge.add((nx, ny))
    for x, y in edge:
        px[x, y] = out
    if kind == "b":
        for _ in range(9):
            while True:
                x, y = rnd.randrange(6, 26), rnd.randrange(4, 22)
                if px[x, y][3] and px[x, y] != out:
                    break
            px[x, y] = hexc("#e8453c")
            if px[x + 1, y][3] and px[x + 1, y] != out:
                px[x + 1, y] = hexc("#ff7a5a")
    return up(im)


def bush():
    w, h = 18, 13
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    for y in range(h):
        for x in range(w):
            if ((x - 6) ** 2) / 36 + ((y - 7) ** 2) / 30 <= 1 or ((x - 12) ** 2) / 30 + ((y - 7) ** 2) / 30 <= 1:
                px[x, y] = hexc("#4a9a3a" if y < 6 else "#367a2e")
    for x in range(w):
        for y in range(h):
            if px[x, y][3] and (y == 0 or not px[x, y - 1][3]):
                px[x, y] = hexc("#1b2a1c")
    for x in range(2, 16):
        if px[x, h - 1][3]:
            px[x, h - 1] = hexc("#1b2a1c")
    return up(im)


def main():
    TILES.mkdir(parents=True, exist_ok=True)
    for i in range(4):
        grass(100 + i).convert("RGB").save(TILES / f"grass_{i}.png")
    for i in range(2):
        water(200 + i).convert("RGB").save(TILES / f"water_{i}.png")
    glass_wall().convert("RGB").save(TILES / "glass_wall.png")
    flowers(300, ["#ff6f91", "#ffd166", "#c08bff"]).save(TILES / "flowers_0.png")
    flowers(301, ["#ffffff", "#7fd1ff", "#ff9f5a"]).save(TILES / "flowers_1.png")
    tree("a").save(OBJS / "tree_a.png")
    tree("b").save(OBJS / "tree_b.png")
    bush().save(OBJS / "bush.png")
    print("done")


if __name__ == "__main__":
    main()


# ---- v0.36：開墾用的宿舍艙與建地鷹架 ------------------------------------
def dorm():
    """宿舍艙：48x34 → 144x102。"""
    w, h = 48, 34
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    out = hexc("#1d2230")
    for y in range(8, 32):
        for x in range(3, 45):
            px[x, y] = hexc("#d8dde6" if y < 20 else "#b9c0cc")
    for x in range(5, 43):  # 半圓屋頂
        for y in range(2, 9):
            if ((x - 24) / 19.5) ** 2 + ((y - 9) / 7) ** 2 <= 1:
                px[x, y] = hexc("#e9edf3")
    for x in range(3, 45):
        px[x, 20] = hexc("#e8453c")  # 紅色腰帶
    for wx in (9, 33):  # 圓窗
        for y in range(11, 17):
            for x in range(wx, wx + 6):
                if ((x - wx - 2.5) ** 2 + (y - 13.5) ** 2) <= 7:
                    px[x, y] = hexc("#4ab8e8")
    for y in range(22, 32):  # 門
        for x in range(21, 27):
            px[x, y] = hexc("#5b6b80")
    px[25, 27] = hexc("#ffd166")
    pts = [(x, y) for y in range(h) for x in range(w) if px[x, y][3] > 0]
    edge = set()
    for x, y in pts:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < w and 0 <= ny < h and px[nx, ny][3] == 0:
                edge.add((x, y))
    for x, y in edge:
        px[x, y] = out
    return up(im)


def scaffold():
    """建地：鷹架＋材料箱＋黃黑警示條，32x26 → 96x78。"""
    w, h = 32, 26
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    pole = hexc("#8a94a6")
    for x in (2, 15, 29):
        for y in range(2, 24):
            px[x, y] = pole
    for y in (2, 12):
        for x in range(2, 30):
            px[x, y] = pole
    for i in range(10):  # 斜撐
        px[3 + i, 3 + i] = pole
        px[28 - i, 3 + i] = pole
    for x in range(0, 32):  # 警示條
        for y in range(22, 25):
            px[x, y] = hexc("#ffcc33" if (x // 3) % 2 == 0 else "#2a2a2a")
    for y in range(15, 22):  # 材料箱
        for x in range(5, 13):
            px[x, y] = hexc("#b5793e" if y != 15 else "#8a5a2e")
    for y in range(17, 22):
        for x in range(18, 26):
            px[x, y] = hexc("#6b7b8c" if y != 17 else "#4a5666")
    return up(im)


if __name__ == "__main__":
    dorm().save(OBJS / "dorm.png")
    scaffold().save(OBJS / "scaffold.png")
    print("dorm + scaffold done")
