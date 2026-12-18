"""v0.37 佔位美術：加工品、加工品料理、電擊網、加工機、開墾紀錄牆。之後交給 Gemini 重畫。
用法：python Tools/gen_v37_art.py（在 Assets/MarsDiner 底下執行）"""
from PIL import Image, ImageDraw

OUT = 'Resources/'
K = (26, 28, 36, 255)  # 外框


def grid(w, h):
    return Image.new('RGBA', (w, h), (0, 0, 0, 0))


def rect(im, x0, y0, x1, y1, c):
    ImageDraw.Draw(im).rectangle([x0, y0, x1, y1], fill=c)


def up(im, k):
    return im.resize((im.width * k, im.height * k), Image.NEAREST)


def rgba(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


# ---- 加工品（16×16）
def jar(fill, lid, label=None):
    im = grid(16, 16)
    rect(im, 4, 2, 11, 4, K); rect(im, 5, 3, 10, 3, lid)
    rect(im, 3, 5, 12, 15, K); rect(im, 4, 6, 11, 14, fill)
    rect(im, 5, 7, 6, 12, (255, 255, 255, 90))
    if label: rect(im, 5, 9, 10, 11, label)
    return im


im = jar(rgba('#ff4a7a'), rgba('#ffd24a'), rgba('#fff0d0')); im.save(OUT + 'Art/jam.png')
im = jar(rgba('#b88a3a'), rgba('#8a6a4a'), rgba('#e8d8a8')); rect(im, 6, 7, 9, 8, rgba('#e0b060')); im.save(OUT + 'Art/pickle.png')
im = grid(16, 16)
for (x, y) in [(2, 6), (8, 3), (7, 9)]:
    rect(im, x, y, x + 6, y + 5, K); rect(im, x + 1, y + 1, x + 5, y + 4, rgba('#c0402a')); rect(im, x + 2, y + 1, x + 3, y + 2, rgba('#ff7a5a'))
im.save(OUT + 'Art/sundried.png')

# ---- 料理（16×11，碗／盤）
def plate(top):
    im = grid(16, 11)
    rect(im, 0, 6, 15, 7, K); rect(im, 1, 7, 14, 8, rgba('#e8ecf4')); rect(im, 3, 9, 12, 10, K); rect(im, 2, 8, 13, 8, rgba('#b8c0d0'))
    top(im)
    return im


def pancake(im):
    for i, y in enumerate([4, 2]):
        rect(im, 2 + i, y, 13 - i, y + 1, K); rect(im, 3 + i, y, 12 - i, y + 1, rgba('#e0a050'))
    rect(im, 5, 1, 10, 2, rgba('#ff4a7a')); rect(im, 7, 3, 8, 4, rgba('#ff4a7a'))


def donburi(im):
    rect(im, 2, 3, 13, 6, K); rect(im, 3, 3, 12, 5, rgba('#f4f0e0'))
    rect(im, 4, 2, 7, 3, rgba('#c8a050')); rect(im, 8, 2, 11, 3, rgba('#f2c780')); rect(im, 6, 1, 8, 2, rgba('#e8925a'))


def pizza(im):
    rect(im, 1, 3, 14, 6, K); rect(im, 2, 3, 13, 5, rgba('#f2c97a')); rect(im, 3, 3, 12, 4, rgba('#e04a2a'))
    for x in (4, 8, 11): rect(im, x, 3, x, 3, rgba('#ffd24a'))
    rect(im, 6, 4, 7, 4, rgba('#a0501a'))


bowl = lambda f: plate(f)
plate(pancake).save(OUT + 'Art/dish_pancake.png')
im = grid(16, 11)
rect(im, 1, 2, 14, 3, K); rect(im, 2, 3, 13, 8, K); rect(im, 3, 3, 12, 7, rgba('#5a6070')); rect(im, 5, 9, 10, 10, K)
donburi(im); im.save(OUT + 'Art/dish_donburi.png')
plate(pizza).save(OUT + 'Art/dish_pizza.png')

# ---- 電擊網（12×12）
im = grid(12, 12)
c = rgba('#7ad8ff')
for i in range(1, 11, 3):
    rect(im, i, 1, i, 10, c); rect(im, 1, i, 10, i, c)
rect(im, 5, 5, 6, 6, rgba('#ffffff'))
im.save(OUT + 'Art/item_net.png')

# ---- 加工機（每格 3 像素，跟其他家具一樣粗）
def machine(body, accent, deco):
    im = grid(18, 20)
    rect(im, 1, 4, 16, 19, K); rect(im, 2, 5, 15, 18, body)
    rect(im, 2, 16, 15, 18, tuple(max(0, v - 40) for v in body[:3]) + (255,))
    deco(im, accent)
    return up(im, 3)


def dryer(im, a):
    rect(im, 4, 7, 13, 13, K); rect(im, 5, 8, 12, 12, rgba('#ffb05a'))
    for x in (6, 9): rect(im, x, 9, x + 1, 10, rgba('#c0402a'))
    rect(im, 4, 1, 6, 4, K); rect(im, 11, 1, 13, 4, K); rect(im, 14, 6, 15, 7, a)


def jampot(im, a):
    rect(im, 3, 2, 14, 5, K); rect(im, 4, 3, 13, 4, rgba('#9aa4b8'))
    rect(im, 5, 8, 12, 12, K); rect(im, 6, 9, 11, 11, a); rect(im, 7, 0, 10, 2, rgba('#e8ecf4'))


def pickler(im, a):
    rect(im, 1, 4, 16, 6, K); rect(im, 2, 5, 15, 5, rgba('#6a4a32'))
    for y in (9, 14): rect(im, 1, y, 16, y, rgba('#9aa4b8'))
    rect(im, 7, 1, 10, 4, K); rect(im, 8, 2, 9, 3, a)


machine(rgba('#d8dde8'), rgba('#ff6a4a'), dryer).save(OUT + 'World/Objects/mc_dryer.png')
machine(rgba('#e8c8d0'), rgba('#ff4a7a'), jampot).save(OUT + 'World/Objects/mc_jampot.png')
machine(rgba('#a07850'), rgba('#c8a050'), pickler).save(OUT + 'World/Objects/mc_pickler.png')

# ---- 開墾紀錄牆（掛在牆上的軟木板＋照片）
im = grid(22, 16)
rect(im, 0, 0, 21, 15, K); rect(im, 1, 1, 20, 14, rgba('#b88a5a'))
for (x, y, col) in [(2, 2, '#8cff7a'), (8, 3, '#ffd24a'), (14, 2, '#7ad8ff'), (3, 9, '#ff8ab0'), (9, 9, '#c896ff'), (15, 9, '#ff9a5a')]:
    rect(im, x, y, x + 4, y + 4, rgba('#f4f0e0')); rect(im, x + 1, y + 1, x + 3, y + 3, rgba(col)); rect(im, x + 2, y, x + 2, y, rgba('#e04a2a'))
up(im, 3).save(OUT + 'World/Objects/record_wall.png')
print('ok')
