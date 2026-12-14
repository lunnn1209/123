"""把「HAB-01 居住艙」參考圖（Tools/art_source/home_hab01.png）去背，做成你家的外觀 Objects/home.png。
用法：python Tools/cut_home.py
需要：opencv-python、Pillow、numpy。
- 門前站著的人會被蓋掉：用門上半段沒被擋住的那幾列往下鋪，補出完整的門。
- 沙地背景用 GrabCut 去掉；人物、提燈、欄杆所在的區域強制當背景。
- 輸出寬 12 格（576 像素），在 WorldBuilder 用 scale = 1 放上去；門在中心左邊 0.65 格。
"""
import pathlib
import cv2, numpy as np
from PIL import Image, ImageFilter

ROOT = pathlib.Path(__file__).resolve().parent.parent
img = cv2.imread(str(ROOT / "Tools/art_source/home_hab01.png"))[:, :, :3].copy()
band = img[490:512, 437:563].copy()
for y in range(512, 601):
    img[y, 437:563] = band[(y - 512) % band.shape[0]]
hsv = cv2.cvtColor(img, cv2.COLOR_BGR2HSV).astype(int)
H, S, V = hsv[..., 0], hsv[..., 1], hsv[..., 2]
mask = np.full(img.shape[:2], cv2.GC_BGD, np.uint8)
mask[12:628, 90:1055] = cv2.GC_PR_FGD
mask[((H >= 3) & (H <= 22) & (S > 110) & (V > 90)) & (mask == cv2.GC_PR_FGD)] = cv2.GC_PR_BGD
core = np.zeros(mask.shape, bool); core[70:595, 140:1000] = True
mask[core & (S < 60) & (V > 70)] = cv2.GC_FGD
for (a, b, c, d) in [(425, 601, 565, 698), (982, 470, 1090, 698), (930, 583, 995, 698), (0, 515, 118, 698)]:
    mask[b:d, a:c] = cv2.GC_BGD
mask[512:601, 437:563] = cv2.GC_FGD
cv2.grabCut(img, mask, None, np.zeros((1, 65)), np.zeros((1, 65)), 6, cv2.GC_INIT_WITH_MASK)
m = np.where((mask == 1) | (mask == 3), 255, 0).astype(np.uint8)
n, lab, st, _ = cv2.connectedComponentsWithStats(m)
m = np.where(lab == 1 + np.argmax(st[1:, 4]), 255, 0).astype(np.uint8)
inv = 255 - m
n2, l2, s2, _ = cv2.connectedComponentsWithStats(inv)
for i in range(1, n2):
    x, y, w, h, a = s2[i]
    if x > 0 and y > 0 and x + w < m.shape[1] and y + h < m.shape[0] and a < 4000: m[l2 == i] = 255
im = Image.fromarray(np.dstack([img[:, :, ::-1], m]), "RGBA")
c = im.crop(im.getbbox())
W = 576
pre = np.array(c).astype(float); pre[..., :3] *= pre[..., 3:4] / 255
r = np.array(Image.fromarray(pre.clip(0, 255).astype(np.uint8), "RGBA").resize((W, round(c.height * W / c.width)), Image.LANCZOS)).astype(float)
ra = r[..., 3:4] / 255
rgb = np.where(ra > 0.01, r[..., :3] / np.maximum(ra, 1e-3), 0).clip(0, 255)
out = Image.fromarray(np.dstack([rgb, np.where(r[..., 3] > 110, 255, 0)]).astype(np.uint8), "RGBA").filter(ImageFilter.UnsharpMask(1, 50, 2))
out.save(ROOT / "Assets/MarsDiner/Resources/World/Objects/home.png")
print("完成", out.size)
