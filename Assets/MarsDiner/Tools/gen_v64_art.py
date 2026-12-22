"""v0.64 第 1～4 章地層 Boss 的暫代圖（從小生物圖換色）＋火球。之後交給 Gemini 重畫。"""
import os, colorsys
from PIL import Image, ImageDraw
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Resources', 'Art')

def tint(src, dst, hue, sat=1.0, val=1.0, all_px=False):
    im = Image.open(os.path.join(A, src + '.png')).convert('RGBA')
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a == 0: continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if s > 0.12 or all_px:
                h = hue; s = min(1, max(s, 0.25 if all_px else s) * sat)
            v = min(1, v * val)
            r, g, b = colorsys.hsv_to_rgb(h, s, v)
            px[x, y] = (int(r * 255), int(g * 255), int(b * 255), a)
    im.save(os.path.join(A, dst + '.png'))


for f in 'ab':
    tint('snowslug_' + f, 'boss_sandworm_' + f, 0.07, 2.2, 0.95, True)
    tint('rockcrab_' + f, 'boss_icecrab_' + f, 0.52, 0.9, 1.15)
    tint('mimic_h', 'boss_sporequeen_' + f, 0.83, 0.9, 1.0 if f == 'a' else 1.15)
    tint('lavalizard_' + f, 'boss_lavawyrm_' + f, 0.0, 1.2, 0.95)
im = Image.new('RGBA', (8, 8), (0, 0, 0, 0))
d = ImageDraw.Draw(im)
d.ellipse((0, 0, 7, 7), fill=(255, 120, 40, 255))
d.ellipse((2, 2, 5, 5), fill=(255, 230, 140, 255))
im.save(os.path.join(A, 'shot_fire.png'))
print('ok')
