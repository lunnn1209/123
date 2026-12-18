"""v0.42 火星生物料理的暫代圖：6 道新菜（從舊菜圖示換色）＋6 種生物食材圖示（先用生物本身的圖）。之後交給 Gemini 重畫。"""
import os, colorsys, shutil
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
            if s > 0.15:
                h = hue; s = min(1, s * sat); v = min(1, v * val)
            r, g, b = colorsys.hsv_to_rgb(h, s, v)
            px[x, y] = (int(r * 255), int(g * 255), int(b * 255), a)
    im.save(os.path.join(A, dst + '.png'))

tint('dish_grill', 'dish_skewer', 0.07, 1.0, 1.05)
tint('dish_pizza', 'dish_gratin', 0.03, 1.1, 1.0)
tint('dish_salad', 'dish_jellysalad', 0.54, 0.8, 1.1)
tint('dish_fries', 'dish_froglegs', 0.08, 1.0, 0.95)
tint('dish_flatbread', 'dish_lizardgrill', 0.01, 1.3, 1.0)
tint('dish_donburi', 'dish_unagi', 0.75, 0.9, 1.0)

for item, crit in [("loin", "sandmouse"), ("claw", "rockcrab"), ("jellyfin", "icejelly"),
                   ("frogleg", "shroomfrog"), ("lizardtail", "lavalizard"), ("eel", "abysseel")]:
    shutil.copy(os.path.join(A, crit + '_a.png'), os.path.join(A, item + '.png'))
print("ok")
