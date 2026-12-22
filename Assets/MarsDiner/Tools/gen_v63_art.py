"""v0.63 第 6～10 章：5 隻潛點 Boss、5 種特產、5 道新菜、2 種任務道具的暫代圖（從舊圖換色）。之後交給 Gemini 重畫。"""
import os, colorsys
from PIL import Image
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

# Boss（兩格動畫）
for f in 'ab':
    tint('abysseel_' + f, 'boss_frosteel_' + f, 0.53, 0.8, 1.15)
    tint('boss_' + f, 'boss_templemech_' + f, 0.12, 0.45, 0.95)
    tint('firebat_' + f, 'boss_fireray_' + f, 0.03, 1.3, 1.1)
    tint('icejelly_' + f, 'boss_stormeye_' + f, 0.09, 1.1, 1.0, True)
    tint('boss_' + f, 'boss_shadow_' + f, 0.78, 0.9, 0.5)
# 特產食材
tint('shrimp', 'lakeprawn', 0.52, 0.9, 1.15)
tint('fungus', 'crystalherb', 0.38, 0.9, 1.1)
tint('icon_rare', 'volcsalt', 0.04, 0.45, 1.25)
tint('pearl', 'canyonfig', 0.07, 1.2, 1.0)
tint('pearl', 'corehoney', 0.12, 1.1, 1.15)
# 新菜
tint('dish_ramen', 'dish_prawnnoodle', 0.52, 0.9, 1.1)
tint('dish_flatbread', 'dish_herbflatbread', 0.36, 0.9, 1.05)
tint('dish_grill', 'dish_saltgrill', 0.04, 1.1, 1.0)
tint('dish_pancake', 'dish_figcake', 0.08, 1.1, 1.0)
tint('dish_feast', 'dish_planetfeast', 0.13, 1.2, 1.15)
# 任務道具：遺物（金色結晶）、燒焦的無人機
tint('icon_rare', 'q_relic', 0.13, 1.2, 1.2)
D = [
"..............",
".oo........oo.",
"o##o......o##o",
".oo.oooooo.oo.",
"...ossssssso..",
"..osrsssssrso.",
"..ossssssssso.",
"...oo.oo.oo...",
"..o..........o",
]
pal = {'o': (30, 28, 34, 255), '#': (90, 90, 96, 255), 's': (110, 104, 100, 255), 'r': (255, 120, 60, 255), '.': (0, 0, 0, 0)}
im = Image.new('RGBA', (14, 9))
for y, row in enumerate(D):
    for x, ch in enumerate(row): im.putpixel((x, y), pal[ch])
im.save(os.path.join(A, 'q_drone.png'))
print('ok')
