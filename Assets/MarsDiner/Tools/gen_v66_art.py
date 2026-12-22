"""v0.66 第 1～4 章特別夜的客人：新移民、葛雷（暫代圖，從舊客人圖換色）。之後交給 Gemini 重畫。"""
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
            if s > 0.12: h = hue; s = min(1, s * sat)
            v = min(1, v * val)
            r, g, b = colorsys.hsv_to_rgb(h, s, v)
            px[x, y] = (int(r * 255), int(g * 255), int(b * 255), a)
    im.save(os.path.join(A, dst + '.png'))

tint('cust_astro', 'cust_settler', 0.08, 1.0, 1.05)
tint('cust_purple', 'cust_gray', 0.6, 0.35, 0.95)
print('ok')
