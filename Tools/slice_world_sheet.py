"""把一整張「開放世界美術總表」切回個別圖檔（v0.8.1 用來匯入重繪過的美術）。
用法：python Tools/slice_world_sheet.py [總表.png]   （需要 Pillow、numpy、scipy）
預設讀 Tools/art_source/world_sheet.png，輸出到 Assets/MarsDiner/Resources/World/（覆蓋）。

總表的排列要跟 Tools/art_source/world_sheet_layout.json 一樣（就是 gen_world_art.py 產生的那張預覽總表），
可以整張等比例放大縮小、加外框，程式會自動對位。輸出是原始像素的 3 倍（1 格 = 48 像素）。
背景要是單一深色；角色、建築內部的深色不會被挖空（從邊緣往內填）。
Objects/talk_mark（對話提示「!」）保留原本的圖。
"""
import json, os, sys, pathlib
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

ROOT = pathlib.Path(__file__).resolve().parent.parent
SHEET = sys.argv[1] if len(sys.argv) > 1 else str(ROOT / "Tools/art_source/world_sheet.png")
OUT = ROOT / "Assets/MarsDiner/Resources/World"
B = json.load(open(ROOT / "Tools/art_source/world_sheet_layout.json"))
K = 3
FULL_TILES = {"Tiles/sand_0", "Tiles/sand_1", "Tiles/sand_2", "Tiles/sand_3", "Tiles/gravel", "Tiles/path",
              "Tiles/farmland", "Tiles/metal", "Tiles/cliff", "Tiles/ice"}
KEEP_ORIGINAL = {"Objects/talk_mark"}

src = np.array(Image.open(SHEET).convert("RGB")).astype(float)
# 背景色：取最常見的顏色
q = (src // 4).astype(int).reshape(-1, 3)
vals, cnt = np.unique(q, axis=0, return_counts=True)
bg = vals[cnt.argmax()] * 4 + 2.0

# 偵測物件、對位（縮放 s 與位移 ox, oy）
mask = (np.abs(src - bg).sum(2) > 40) & (src.sum(2) > 40)
lab, n = ndimage.label(ndimage.binary_closing(mask, iterations=2))
C = [(o[1].start, o[0].start, o[1].stop - o[1].start, o[0].stop - o[0].start) for o in ndimage.find_objects(lab)
     if (o[1].stop - o[1].start) * (o[0].stop - o[0].start) > 60]
cc = np.array([[c[0] + c[2] / 2, c[1] + c[3] / 2] for c in C])
bc = np.array([[b["x"] + b["w"] / 2, b["y"] + b["h"] / 2] for b in B])
lw = max(b["x"] + b["w"] for b in B)
cols = np.where(src.sum(2).max(0) > 40)[0]          # 去掉外框黑邊後的內容寬度
s, ox, oy = (cols[-1] - cols[0]) / lw, float(cols[0]), 0.0
for _ in range(10):
    pred = bc * s + [ox, oy]
    A, y = [], []
    for i, p in enumerate(pred):
        d = np.linalg.norm(cc - p, axis=1); j = d.argmin()
        if d[j] < 25:
            A += [[bc[i, 0], 1, 0], [bc[i, 1], 0, 1]]; y += [cc[j, 0], cc[j, 1]]
    s, ox, oy = np.linalg.lstsq(np.array(A), np.array(y), rcond=None)[0]
print(f"對位：縮放 {s:.4f}、位移 ({ox:.1f}, {oy:.1f})")
ppx = 4 * s

for b in B:
    name = b["f"][:-4]
    x0, y0 = b["x"] * s + ox, b["y"] * s + oy
    x1, y1 = (b["x"] + b["w"]) * s + ox, (b["y"] + b["h"]) * s + oy
    if name in KEEP_ORIGINAL:
        continue
    if name.startswith("Tiles/"):
        cx0, cy0, cx1, cy1 = x0 + 1.5, y0 + 1.5, x1 - 1.5, y1 - 2.5
    elif name.startswith("Chars/"):
        cx0, cy0, cx1, cy1 = x0 - 3, y0 - 3, x1 + 3, y1 + 2
    else:
        m = 8
        inside = [c for c in C if x0 - m <= c[0] + c[2] / 2 <= x1 + m and y0 - m <= c[1] + c[3] / 2 <= y1 + m]
        ux0 = min([x0] + [c[0] for c in inside]); uy0 = min([y0] + [c[1] for c in inside])
        ux1 = max([x1] + [c[0] + c[2] for c in inside]); uy1 = max([y1] + [c[1] + c[3] for c in inside])
        cx = (x0 + x1) / 2; half = max(cx - ux0, ux1 - cx) + 2
        cx0, cx1, cy0, cy1 = cx - half, cx + half, uy0 - 2, uy1 + 1
    cx0, cy0 = max(0, int(round(cx0))), max(0, int(round(cy0)))
    cx1, cy1 = int(round(cx1)), int(round(cy1))
    if name in FULL_TILES:
        # 地面磚：找出實際的磚塊邊界，再往內縮 2px，去掉邊緣的亮線／陰影，鋪起來才不會有接縫
        X0, Y0 = max(0, int(x0) - 4), max(0, int(y0) - 4)
        reg = src[Y0:int(y1) + 4, X0:int(x1) + 4].sum(2)
        thr_t = bg.sum() + 30
        def longest_run(mask):
            # 最長的連續區段（避免把旁邊那塊磚也算進來）
            best, cur, start = (0, 0), 0, 0
            for i, v in enumerate(mask):
                if v:
                    if cur == 0: start = i
                    cur += 1
                    if cur > best[1] - best[0]: best = (start, i + 1)
                else:
                    cur = 0
            return np.arange(best[0], best[1])
        rows = longest_run(reg.mean(1) > thr_t); cols = longest_run(reg.mean(0) > thr_t)
        cx0, cx1 = X0 + cols[0] + 2, X0 + cols[-1] - 1
        cy0, cy1 = Y0 + rows[0] + 2, Y0 + rows[-1] - 1
    crop = src[cy0:cy1, cx0:cx1]
    if name in FULL_TILES:
        alpha = np.ones(crop.shape[:2])
    else:
        thr = 22 if name.startswith("Chars/") else 45
        # 背景色或截圖外框的近黑色都算背景
        l1, _ = ndimage.label((np.abs(crop - bg).sum(2) < thr) | (crop.sum(2) < 30))
        border = set(np.unique(np.concatenate([l1[0], l1[-1], l1[:, 0], l1[:, -1]]))) - {0}
        alpha = (~np.isin(l1, list(border))).astype(float)
        l2, n2 = ndimage.label(alpha > 0)
        tot = (alpha > 0).sum()
        for k in range(1, n2 + 1):
            reg = l2 == k
            ys, xs = np.where(reg)
            touches = reg[:, 0].any() or reg[:, -1].any() or reg[0].any()
            thin = (xs.max() - xs.min() <= 5) or (ys.max() - ys.min() <= 5)
            if (touches and reg.sum() < 0.15 * tot) or (thin and reg.sum() < 0.06 * tot):
                alpha[reg] = 0
    if name.startswith("Tiles/"):
        tw, th = b["ow"] * K, b["oh"] * K
    else:
        tw, th = max(1, round((cx1 - cx0) / ppx * K)), max(1, round((cy1 - cy0) / ppx * K))
    pre = Image.fromarray(np.dstack([crop * alpha[..., None], alpha * 255]).clip(0, 255).astype(np.uint8), "RGBA")
    r = np.array(pre.resize((tw, th), Image.LANCZOS)).astype(float)
    ra = r[..., 3:4] / 255
    rgb = np.where(ra > 0.01, r[..., :3] / np.maximum(ra, 1e-3), 0).clip(0, 255)
    out = Image.fromarray(np.dstack([rgb, np.where(r[..., 3] > 110, 255, 0)]).astype(np.uint8), "RGBA")
    out = out.filter(ImageFilter.UnsharpMask(radius=1, percent=60, threshold=2))
    (OUT / os.path.dirname(name)).mkdir(parents=True, exist_ok=True)
    out.save(OUT / (name + ".png"))
print("完成：", len(B), "張")
