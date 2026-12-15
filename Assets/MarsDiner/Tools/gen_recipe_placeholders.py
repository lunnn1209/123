"""v0.14 暫代圖：新食材（熔岩辣椒、深淵珍珠）與 6 道新菜的圖示（從舊菜圖示換色），之後由 Gemini 換正式圖。"""
import os, colorsys
from PIL import Image
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Resources', 'Art')

def tint(src, dst, hue, sat=1.0, val=1.0):
    im = Image.open(os.path.join(A, src + '.png')).convert('RGBA')
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a == 0: continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if s > 0.15:  # 只換菜的顏色，盤子（灰白）不動
                h = hue; s = min(1, s * sat); v = min(1, v * val)
            r, g, b = colorsys.hsv_to_rgb(h, s, v)
            px[x, y] = (int(r * 255), int(g * 255), int(b * 255), a)
    im.save(os.path.join(A, dst + '.png'))

tint('dish_stew', 'dish_risotto', 0.11, 0.6, 1.1)
tint('dish_soup', 'dish_salad', 0.33, 1.0, 1.0)
tint('dish_bread', 'dish_flatbread', 0.05, 1.2, 1.0)
tint('dish_grill', 'dish_duo', 0.55, 1.0, 1.05)
tint('dish_soup', 'dish_hotpot', 0.0, 1.2, 1.0)
tint('dish_grill', 'dish_feast', 0.78, 0.9, 1.0)

def sprite(name, rows, pal):
    h, w = len(rows), len(rows[0])
    im = Image.new('RGBA', (w, h))
    for y, row in enumerate(rows):
        for x, c in enumerate(row):
            if c != '.': im.putpixel((x, y), pal[c])
    im.save(os.path.join(A, name + '.png'))

sprite('pepper', [
    '......gg....',
    '.....gg.....',
    '....ooo.....',
    '...oyyoo....',
    '..oyoooro...',
    '..ooooorr...',
    '..oooorrr...',
    '...oorrrk...',
    '....rrrk....',
    '.....rk.....',
], {'g': (90, 200, 90, 255), 'o': (255, 120, 30, 255), 'y': (255, 230, 120, 255), 'r': (220, 40, 30, 255), 'k': (120, 20, 20, 255)})
sprite('pearl', [
    '....kkkk....',
    '..kkppppkk..',
    '.kpwwppppvk.',
    '.kpwppppvvk.',
    'kpppppppvvvk',
    'kppppppvvvvk',
    '.kpppvvvvvk.',
    '.kkvvvvvvkk.',
    '...kkkkkk...',
], {'k': (40, 20, 70, 255), 'p': (200, 150, 255, 255), 'w': (255, 255, 255, 255), 'v': (130, 80, 210, 255)})
print('ok')
