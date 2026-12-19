"""v0.46 釣魚的暫代圖：6 種魚（同一個魚形換色）＋6 道魚料理（舊菜換色）。之後交給 Gemini 重畫。"""
import os, colorsys
from PIL import Image
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Resources', 'Art')
FISH = [
"................",
"......oooo......",
"....oohhhhoo....",
"o..ohhhhhhhho...",
"oaoobbbbbbbbeoo.",
"oaobbbbbbbbbbbo.",
"oaoosssssssssoo.",
"o...oossssooo...",
"......oooo......",
]
SHRIMP = [
"................",
"..........aa....",
"......oooooa....",
"....oohhhhhoo...",
"..oohhbbbbbeoa..",
".ohbbsbbsbbbo.a.",
"oasssssssssoo...",
".o.o.o.o.o......",
"................",
]
def hx(s): s=s.lstrip('#'); return tuple(int(s[i:i+2],16) for i in (0,2,4))+(255,)
def draw(rows, pal, name):
    w=max(len(r) for r in rows); im=Image.new('RGBA',(w,len(rows)))
    for y,r in enumerate(rows):
        for x,c in enumerate(r.ljust(w,'.')):
            if c in pal: im.putpixel((x,y),pal[c])
    im.save(os.path.join(A,name+'.png'))
fish = {
 'redcarp': ('#e04a3a','#ff8a6a','#8a2a20','#ffd0a0'),
 'trout':   ('#7ab05a','#b8e08a','#3a6a2a','#e0f0a0'),
 'koi':     ('#ffb020','#ffe070','#c06a10','#ffffff'),
 'icefin':  ('#5aa8e0','#b0e8ff','#2a5a8a','#ffffff'),
 'cod':     ('#a8b8e8','#f0f4ff','#6a78a8','#d0f0ff'),
}
for k,(b,h,s,a) in fish.items():
    draw(FISH, {'o':hx('#120a10'),'b':hx(b),'h':hx(h),'s':hx(s),'a':hx(a),'e':hx('#120a10')}, k)
draw(SHRIMP, {'o':hx('#120a10'),'b':hx('#ff8aa0'),'h':hx('#ffc8d0'),'s':hx('#c04a6a'),'a':hx('#ffe0e8'),'e':hx('#120a10')}, 'shrimp')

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
tint('dish_grill','dish_grillcarp',0.02,1.2,1.0)
tint('dish_flatbread','dish_trouttoast',0.25,0.8,1.0)
tint('dish_salad','dish_koisashimi',0.12,1.1,1.1)
tint('dish_jellysalad','dish_icefinsashimi',0.57,1.0,1.05)
tint('dish_soup','dish_shrimpsoup',0.96,0.9,1.05)
tint('dish_hotpot','dish_codpot',0.62,0.5,1.1)
print('ok')
