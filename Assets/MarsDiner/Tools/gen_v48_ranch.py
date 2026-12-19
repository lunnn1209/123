"""v0.48 火星牧場的暫代圖：柵欄、飼料槽、蛋／奶／絲三個產品、4 道料理（舊菜換色）。之後交給 Gemini 重畫。"""
import os, colorsys
from PIL import Image, ImageDraw
D = os.path.dirname(os.path.abspath(__file__))
A = os.path.join(D, '..', 'Resources', 'Art')
O = os.path.join(D, '..', 'Resources', 'World', 'Objects')
def hx(s): s=s.lstrip('#'); return tuple(int(s[i:i+2],16) for i in (0,2,4))+(255,)
def draw(rows, pal, path):
    w=max(len(r) for r in rows); im=Image.new('RGBA',(w,len(rows)))
    for y,r in enumerate(rows):
        for x,c in enumerate(r.ljust(w,'.')):
            if c in pal: im.putpixel((x,y),pal[c])
    im.save(path)
EGG=["................","......oooo......",".....ohhhbo.....","....ohhhbbbo....","....ohbbbbbo....","...obbbsbbbso...","...obbbbbsbbo...","....osbbbbso....",".....oossoo.....","................"]
MILK=["................","......oooo......","......ohho......",".....oobboo.....","....ohhhhhbo....","....ohwwwwbo....","....ohwwwwbo....","....ohwwwwbo....","....ohhhhhbo....",".....oooooo....."]
SILK=["................","....oo....oo....","...ohho..ohho...","..ohbbhoohbbho..","..obbsbhhbsbbo..","..obsbbbbbbsbo..","..ohbbsbbsbbho..","...ohbbbbbbho...","....oohhhhoo....","......oooo......"]
o=hx('#1a1218')
draw(EGG,{'o':o,'h':hx('#fff6dc'),'b':hx('#f0d8a0'),'s':hx('#c8a060')},os.path.join(A,'marsegg.png'))
draw(MILK,{'o':o,'h':hx('#e8f4ff'),'b':hx('#a8c0d8'),'w':hx('#fffaf0')},os.path.join(A,'marsmilk.png'))
draw(SILK,{'o':o,'h':hx('#e0fff0'),'b':hx('#90f0b8'),'s':hx('#50c088')},os.path.join(A,'glowsilk.png'))
# 柵欄：48px＝1 格，底部對齊
wood=hx('#8a5a3a'); dark=hx('#4a2e1e'); light=hx('#b07a50')
im=Image.new('RGBA',(48,48)); d=ImageDraw.Draw(im)
d.rectangle([20,8,28,47],fill=dark); d.rectangle([21,9,27,46],fill=wood); d.rectangle([21,9,22,46],fill=light)
for y in (16,30):
    d.rectangle([0,y,47,y+6],fill=dark); d.rectangle([0,y+1,47,y+5],fill=wood); d.line([0,y+1,47,y+1],fill=light)
im.save(os.path.join(O,'fence_h.png'))
im=Image.new('RGBA',(48,48)); d=ImageDraw.Draw(im)
d.rectangle([18,0,30,47],fill=dark); d.rectangle([19,1,29,46],fill=wood); d.rectangle([19,1,21,46],fill=light)
im.save(os.path.join(O,'fence_v.png'))
im=Image.new('RGBA',(72,40)); d=ImageDraw.Draw(im)
d.rectangle([4,10,67,37],fill=dark); d.rectangle([6,12,65,35],fill=wood)
d.rectangle([9,12,62,20],fill=hx('#e8c860')); d.rectangle([9,12,62,14],fill=hx('#fff0a0'))
d.rectangle([8,35,14,39],fill=dark); d.rectangle([57,35,63,39],fill=dark)
im.save(os.path.join(O,'trough.png'))
def tint(src, dst, hue, sat=1.0, val=1.0):
    im = Image.open(os.path.join(A, src + '.png')).convert('RGBA'); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a == 0: continue
            h, s, v = colorsys.rgb_to_hsv(r/255, g/255, b/255)
            if s > 0.15: h = hue; s = min(1, s*sat); v = min(1, v*val)
            r, g, b = colorsys.hsv_to_rgb(h, s, v); px[x, y] = (int(r*255), int(g*255), int(b*255), a)
    im.save(os.path.join(A, dst + '.png'))
tint('dish_gratin','dish_omelet',0.12,1.1,1.1)
tint('dish_parfait','dish_milkpudding',0.09,0.5,1.15)
tint('dish_pancake','dish_eggmilkcake',0.11,1.0,1.1)
tint('dish_parfait','dish_glowcandy',0.40,0.9,1.15)
print('ok')
