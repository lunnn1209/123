"""v0.72 暫代圖：晶語族的兩個小孩（光光、小石），第 7 章「第一次曬太陽」用。
之後可以交給 Gemini 重畫：同檔名、同尺寸蓋過去就會生效。"""
import os, colorsys
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
CH = os.path.join(HERE, '..', 'Resources', 'World', 'Chars'); PO = os.path.join(HERE, '..', 'Resources', 'World', 'Portraits')
# 從米米（黃膚、紅衣的小孩）換色：(膚色 h, s 倍, v 倍)、(衣服 h, s 倍, v 倍)、左右反
KIDS = {'guang': ((.53, .75, 1.02), (.12, 1.0, 1.15), True),    # 光光：水藍膚、黃衣
        'stone': ((.33, .45, .88), (.60, .55, .80), False)}      # 小石：灰綠膚、藍灰衣
def recolor(im, skin, cloth):
    im = im.convert('RGBA').copy(); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a == 0: continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if .08 < h < .2 and s > .15 and v > .3: h, s, v = skin[0], min(1, s * skin[1]), min(1, v * skin[2])
            elif (h > .88 or h < .03) and s > .25 and v > .18: h, s, v = cloth[0], min(1, s * cloth[1]), min(1, v * cloth[2])
            r, g, b = colorsys.hsv_to_rgb(h, s, v); px[x, y] = (int(r * 255), int(g * 255), int(b * 255), a)
    return im
for n, (sk, cl, flip) in KIDS.items():
    for d, names in ((CH, ('vil_%s_0', 'vil_%s_1')), (PO, ('vil_%s',))):
        for k in names:
            im = recolor(Image.open(os.path.join(d, (k % 'mimi') + '.png')), sk, cl)
            if flip: im = im.transpose(Image.FLIP_LEFT_RIGHT)
            im.save(os.path.join(d, (k % n) + '.png'))
