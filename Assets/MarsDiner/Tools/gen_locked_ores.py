"""雷射等級不夠時的礦石外觀（變暗＋鎖頭），v0.20。"""
import os
from PIL import Image, ImageDraw
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Resources', 'Art')
for n in ['ore_titanium', 'ore_gold', 'ore_rare']:
    im = Image.open(os.path.join(A, n + '.png')).convert('RGBA')
    w, h = im.size
    px = im.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            px[x, y] = (int(r * .45), int(g * .45), int(b * .5), a)
    k = max(1, w // 16)
    d = ImageDraw.Draw(im)
    # 鎖頭（16 格座標系）
    def R(x0, y0, x1, y1, c): d.rectangle([x0 * k, y0 * k, x1 * k - 1, y1 * k - 1], fill=c)
    R(5, 3, 11, 4, (230, 230, 240, 255)); R(5, 3, 6, 8, (230, 230, 240, 255)); R(10, 3, 11, 8, (230, 230, 240, 255))
    R(4, 7, 12, 13, (255, 210, 74, 255)); R(7, 9, 9, 11, (60, 40, 10, 255))
    im.save(os.path.join(A, n + '_locked.png'))
print('ok', w, h)
