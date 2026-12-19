"""v0.55 主選單照新設計圖重做：背景（把設計圖的面板區域補成風景）、標題字、面板與按鈕的九宮格圖、存檔／齒輪小圖示。
用法：python gen_v55_title.py 設計圖.png"""
import os, sys
from PIL import Image, ImageDraw
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Resources', 'Art')
src_path = sys.argv[1]
im = Image.open(src_path).convert('RGBA')

# ---- 背景：面板區域用左邊峽谷來回鏡射補起來
bg = im.convert('RGB'); W, H = bg.size; s = bg.load(); out = bg.copy(); d = out.load()
X0, X1, Y0, Y1 = 688, 1150, 28, 506
L = 450; P = X0 - L
def sx(x):
    t = (x - X0) % (2 * P)
    return X0 - t if t <= P else L + (t - P)
for y in range(Y0, Y1):
    for x in range(X0, X1):
        d[x, y] = s[sx(x), y]
def blend(o, m, a): return tuple(int(o[i] * a + m[i] * (1 - a)) for i in range(3))
for y in range(Y0, Y1):
    for k in range(10):
        x = X1 + k
        if x < W: d[x, y] = blend(s[x, y], d[X1 - 1, y], k / 10)
for x in range(X0, min(W, X1 + 10)):
    for k in range(6):
        y = Y1 + k
        if y < H: d[x, y] = blend(s[x, y], d[x, Y1 - 1], k / 6)
out.crop((3, 3, W - 3, H - 3)).save(os.path.join(A, 'title_bg.png'))

# ---- 標題字：去掉後面的面板顏色
t = im.crop((712, 56, 935, 120)); px = t.load()
for y in range(t.height):
    for x in range(t.width):
        r, g, b, a = px[x, y]
        if not (r > b + 28 and r > 70): px[x, y] = (0, 0, 0, 0)
t.save(os.path.join(A, 'title_logo.png'))

def save(img, name): img.save(os.path.join(A, name + '.png'))

# ---- 面板（40×40，九宮格邊 10）
p = Image.new('RGBA', (40, 40), (0, 0, 0, 0)); g = ImageDraw.Draw(p)
g.rectangle([0, 0, 39, 39], fill=(16, 26, 42, 228))
g.rectangle([0, 0, 39, 39], outline=(24, 28, 36, 255))
g.rectangle([1, 1, 38, 38], outline=(92, 102, 118, 255))
g.rectangle([2, 2, 37, 37], outline=(56, 64, 78, 255))
g.rectangle([5, 5, 34, 34], outline=(63, 208, 255, 170))
for cx, cy in [(0, 0), (31, 0), (0, 31), (31, 31)]:   # 四角金屬板＋青色燈
    g.rectangle([cx, cy, cx + 8, cy + 8], fill=(110, 120, 136, 255), outline=(30, 34, 42, 255))
    g.rectangle([cx + 3, cy + 3, cx + 5, cy + 5], fill=(90, 230, 255, 255))
save(p, 'title_panel')

# ---- 一般按鈕（24×16，邊 4）
def button(fill, border, tick, name, glow=None):
    b = Image.new('RGBA', (24, 16), (0, 0, 0, 0)); g = ImageDraw.Draw(b)
    g.rectangle([0, 0, 23, 15], fill=fill, outline=border)
    if glow: g.rectangle([1, 1, 22, 14], outline=glow)
    for (x, y, dx, dy) in [(2, 2, 1, 1), (21, 2, -1, 1), (2, 13, 1, -1), (21, 13, -1, -1)]:
        g.point([(x, y), (x + dx, y), (x, y + dy)], fill=tick)
    save(b, name)
button((22, 40, 66, 240), (72, 112, 150, 255), (150, 192, 222, 255), 'title_btn')
button((32, 62, 98, 245), (120, 210, 245, 255), (200, 240, 255, 255), 'title_btn_hover')
button((14, 28, 48, 245), (60, 100, 140, 255), (110, 150, 180, 255), 'title_btn_pressed')

# ---- 「繼續遊戲」的發光按鈕（24×16，邊 4）
b = Image.new('RGBA', (24, 16), (0, 0, 0, 0)); g = ImageDraw.Draw(b)
g.rectangle([0, 0, 23, 15], fill=(26, 66, 100, 245), outline=(90, 228, 255, 255))
g.rectangle([1, 1, 22, 14], outline=(46, 150, 200, 255))
for (x, y, dx, dy) in [(0, 0, 1, 1), (23, 0, -1, 1), (0, 15, 1, -1), (23, 15, -1, -1)]:
    g.point([(x, y), (x + dx, y), (x + 2 * dx, y), (x, y + dy), (x, y + 2 * dy)], fill=(210, 250, 255, 255))
save(b, 'title_btn_main')

# ---- 紅色「離開遊戲」按鈕（40×16，左右邊 10 有斜紋）
b = Image.new('RGBA', (40, 16), (0, 0, 0, 0)); g = ImageDraw.Draw(b)
g.rectangle([0, 0, 39, 15], fill=(128, 30, 30, 245), outline=(236, 96, 78, 255))
for zx in (2, 29):
    for x in range(zx, zx + 9):
        for y in range(2, 14):
            if ((x + y) // 2) % 2 == 0: b.putpixel((x, y), (190, 58, 44, 255))
            else: b.putpixel((x, y), (96, 20, 20, 255))
save(b, 'title_btn_red')
b2 = b.copy(); g = ImageDraw.Draw(b2); g.rectangle([0, 0, 39, 15], outline=(255, 170, 150, 255)); save(b2, 'title_btn_red_hover')

# ---- 小圖示（10×10）
icon = Image.new('RGBA', (10, 10), (0, 0, 0, 0)); g = ImageDraw.Draw(icon)
w = (220, 235, 245, 255)
g.rectangle([1, 1, 8, 8], outline=w); g.rectangle([3, 1, 6, 3], fill=w); g.rectangle([3, 6, 6, 8], outline=w)
save(icon, 'icon_save')
icon = Image.new('RGBA', (10, 10), (0, 0, 0, 0)); g = ImageDraw.Draw(icon)
g.ellipse([2, 2, 7, 7], outline=w)
for (x, y) in [(4, 0), (5, 0), (4, 9), (5, 9), (0, 4), (0, 5), (9, 4), (9, 5), (1, 1), (8, 1), (1, 8), (8, 8)]: icon.putpixel((x, y), w)
icon.putpixel((4, 4), w); icon.putpixel((5, 5), w)
save(icon, 'icon_gear')
print('ok')
