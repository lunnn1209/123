"""地上的指路箭頭（黃色油漆），v0.20：從你家指到南門／接駁探測車。"""
import os
from PIL import Image, ImageDraw
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Resources', 'World', 'Tiles')
def arrow(rot, name):
    s = 48
    im = Image.new('RGBA', (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    col = (255, 210, 74, 170)
    edge = (120, 90, 20, 140)
    # 朝下的箭頭：兩道 V 形
    for oy in (10, 22):
        pts = [(10, oy), (24, oy + 12), (38, oy), (38, oy + 6), (24, oy + 18), (10, oy + 6)]
        d.polygon(pts, fill=col, outline=edge)
    im.rotate(rot, resample=Image.NEAREST).save(os.path.join(OUT, name + '.png'))
arrow(0, 'guide_d'); arrow(180, 'guide_u'); arrow(-90, 'guide_l'); arrow(90, 'guide_r')
print('ok')
