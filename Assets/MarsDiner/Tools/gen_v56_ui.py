"""v0.56 全遊戲 UI 換成主選單（v0.55 設計圖）同一套風格：面板、按鈕、標題列。
覆蓋 Resources/Art/ui_*.png；每張圖的九宮格邊寬寫在 Art.UiBorders。"""
import os
from PIL import Image, ImageDraw
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Resources', 'Art')
def save(img, name): img.save(os.path.join(A, name + '.png'))

# ---- 面板 32×32（邊 8）：金屬框＋四角小螺絲板＋青色內框，比主選單的薄一點，小面板也放得下
p = Image.new('RGBA', (32, 32), (0, 0, 0, 0)); g = ImageDraw.Draw(p)
g.rectangle([0, 0, 31, 31], fill=(16, 26, 42, 236))
g.rectangle([0, 0, 31, 31], outline=(24, 28, 36, 255))
g.rectangle([1, 1, 30, 30], outline=(92, 102, 118, 255))
g.rectangle([2, 2, 29, 29], outline=(52, 60, 74, 255))
g.rectangle([4, 4, 27, 27], outline=(63, 208, 255, 150))
for cx, cy in [(0, 0), (25, 0), (0, 25), (25, 25)]:
    g.rectangle([cx, cy, cx + 6, cy + 6], fill=(110, 120, 136, 255), outline=(30, 34, 42, 255))
    g.rectangle([cx + 2, cy + 2, cx + 4, cy + 4], fill=(90, 230, 255, 255))
save(p, 'ui_panel')

# ---- 按鈕 24×16（邊 4）
def button(fill, border, tick, name, inner=None):
    b = Image.new('RGBA', (24, 16), (0, 0, 0, 0)); g = ImageDraw.Draw(b)
    g.rectangle([0, 0, 23, 15], fill=fill, outline=border)
    if inner: g.rectangle([1, 1, 22, 14], outline=inner)
    for (x, y, dx, dy) in [(2, 2, 1, 1), (21, 2, -1, 1), (2, 13, 1, -1), (21, 13, -1, -1)]:
        g.point([(x, y), (x + dx, y), (x, y + dy)], fill=tick)
    save(b, name)
button((22, 40, 66, 245), (72, 112, 150, 255), (150, 192, 222, 255), 'ui_btn')
button((32, 66, 104, 250), (110, 220, 255, 255), (210, 245, 255, 255), 'ui_btn_hover', (46, 150, 200, 255))
button((14, 28, 48, 250), (60, 100, 140, 255), (110, 150, 180, 255), 'ui_btn_pressed')
button((22, 28, 38, 235), (52, 60, 72, 255), (70, 78, 92, 255), 'ui_btn_disabled')

# ---- 紅色按鈕 40×16（左右邊 11、上下 3，兩端斜紋）
def red(border, name):
    b = Image.new('RGBA', (40, 16), (0, 0, 0, 0)); g = ImageDraw.Draw(b)
    g.rectangle([0, 0, 39, 15], fill=(128, 30, 30, 245), outline=border)
    for zx in (2, 29):
        for x in range(zx, zx + 9):
            for y in range(2, 14):
                b.putpixel((x, y), (190, 58, 44, 255) if ((x + y) // 2) % 2 == 0 else (96, 20, 20, 255))
    save(b, name)
red((236, 96, 78, 255), 'ui_btn_danger')
red((255, 175, 155, 255), 'ui_btn_danger_hover')

# ---- 標題列 24×16（邊 4）：深藍底、上下青色線、四角亮點
h = Image.new('RGBA', (24, 16), (0, 0, 0, 0)); g = ImageDraw.Draw(h)
g.rectangle([0, 0, 23, 15], fill=(14, 30, 52, 245))
g.line([(0, 0), (23, 0)], fill=(63, 208, 255, 255)); g.line([(0, 15), (23, 15)], fill=(63, 208, 255, 255))
g.line([(0, 1), (23, 1)], fill=(30, 90, 130, 255)); g.line([(0, 14), (23, 14)], fill=(30, 90, 130, 255))
for x in (0, 23):
    g.line([(x, 0), (x, 15)], fill=(72, 112, 150, 255))
for (x, y) in [(0, 0), (23, 0), (0, 15), (23, 15)]:
    h.putpixel((x, y), (210, 250, 255, 255))
save(h, 'ui_header')
print('ok')
