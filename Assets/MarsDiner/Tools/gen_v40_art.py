"""v0.40 佔位美術：殖民地成長用的裝飾（旗子、長椅、花台、紀念碑、噴泉）。之後交給 Gemini 重畫。
用法：python Tools/gen_v40_art.py（在 Assets/MarsDiner 底下執行）"""
from PIL import Image, ImageDraw
OUT = 'Resources/World/Objects/'
K = (26, 28, 36, 255)
def rgba(h): h = h.lstrip('#'); return tuple(int(h[i:i+2], 16) for i in (0, 2, 4)) + (255,)
def grid(w, h): return Image.new('RGBA', (w, h), (0, 0, 0, 0))
def rect(im, x0, y0, x1, y1, c): ImageDraw.Draw(im).rectangle([x0, y0, x1, y1], fill=c)
def up(im, k=3): return im.resize((im.width * k, im.height * k), Image.NEAREST)

# 殖民地旗：桿子＋紅白火星旗（16×32 → 48×96）
im = grid(16, 32)
rect(im, 2, 2, 3, 31, K); rect(im, 3, 2, 3, 31, rgba('#c8ccd8'))
rect(im, 4, 3, 14, 11, K); rect(im, 4, 4, 13, 10, rgba('#e0583a'))
rect(im, 4, 7, 13, 7, rgba('#f4f0e0')); rect(im, 9, 5, 11, 9, rgba('#ffd24a'))
rect(im, 1, 30, 5, 31, K)
up(im).save(OUT + 'flag.png')

# 長椅（32×14 → 96×42）
im = grid(32, 14)
rect(im, 1, 3, 30, 6, K); rect(im, 2, 4, 29, 5, rgba('#b87a4a'))
rect(im, 1, 7, 30, 9, K); rect(im, 2, 8, 29, 8, rgba('#a06a3a'))
for x in (3, 27): rect(im, x, 9, x + 2, 13, K)
up(im).save(OUT + 'bench.png')

# 花台（32×18 → 96×54）
im = grid(32, 18)
rect(im, 1, 8, 30, 17, K); rect(im, 2, 9, 29, 16, rgba('#8a93a8')); rect(im, 2, 9, 29, 10, rgba('#5a4030'))
for i, x in enumerate(range(3, 29, 4)):
    col = ['#ff6a9a', '#ffd24a', '#7ad8ff', '#c896ff', '#ff9a5a', '#8cff7a', '#ff6a9a'][i % 7]
    rect(im, x + 1, 4, x + 1, 8, rgba('#4a9a4a')); rect(im, x, 2, x + 2, 4, rgba(col))
up(im).save(OUT + 'planter.png')

# 紀念碑：台座＋火箭（32×48 → 96×144）
im = grid(32, 48)
rect(im, 4, 38, 27, 47, K); rect(im, 5, 39, 26, 46, rgba('#9aa4b8')); rect(im, 8, 41, 23, 43, rgba('#ffd24a'))
rect(im, 13, 6, 18, 37, K); rect(im, 14, 8, 17, 36, rgba('#e8ecf4'))
rect(im, 14, 2, 17, 7, K); rect(im, 15, 3, 16, 6, rgba('#e0583a'))
rect(im, 10, 28, 13, 37, K); rect(im, 18, 28, 21, 37, K); rect(im, 11, 30, 12, 36, rgba('#e0583a')); rect(im, 19, 30, 20, 36, rgba('#e0583a'))
rect(im, 15, 16, 16, 19, rgba('#7ad8ff'))
up(im).save(OUT + 'monument.png')

# 噴泉（48×32 → 144×96）
im = grid(48, 32)
rect(im, 2, 18, 45, 31, K); rect(im, 3, 19, 44, 30, rgba('#9aa4b8')); rect(im, 5, 20, 42, 26, rgba('#3a8ad8')); rect(im, 7, 21, 40, 22, rgba('#7ad8ff'))
rect(im, 20, 8, 27, 20, K); rect(im, 21, 9, 26, 19, rgba('#c8ccd8'))
for x, h in [(17, 5), (23, 1), (29, 5)]:
    rect(im, x, h, x + 1, 9, rgba('#9fe8ff'))
up(im).save(OUT + 'fountain.png')
print('ok')
