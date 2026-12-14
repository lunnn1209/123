"""用「手動框」把美術總表切成個別圖（排列跟原本不一樣、有新增物件時用這個）。
用法：python Tools/slice_world_sheet_v2.py [總表.png] [框.json]
預設：Tools/art_source/world_sheet_v2.png 與 world_sheet_v2_boxes.json。輸出到 Assets/MarsDiner/Resources/World/（覆蓋）。
框的格式：「圖檔名」: [x, y, w, h]（總表上的像素）。地面磚會自動找邊界、內縮、縮成 48x48；
其他圖以 px_per_art_pixel（總表上 1 個原始像素 = 幾個像素）換算成 1 格 = 48 像素，保留總表裡的相對大小。
"""
import json, sys, pathlib
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

ROOT = pathlib.Path(__file__).resolve().parent.parent
SHEET = sys.argv[1] if len(sys.argv) > 1 else str(ROOT / "Tools/art_source/world_sheet_v2.png")
BOXES = sys.argv[2] if len(sys.argv) > 2 else str(ROOT / "Tools/art_source/world_sheet_v2_boxes.json")
OUT = ROOT / "Assets/MarsDiner/Resources/World"
cfg = json.load(open(BOXES, encoding="utf-8"))
K = 3
f = K / cfg["px_per_art_pixel"]
FULL = set(cfg["full_tiles"])

src = np.array(Image.open(SHEET).convert("RGB")).astype(float)
q = (src // 4).astype(int).reshape(-1, 3)
vals, cnt = np.unique(q, axis=0, return_counts=True)
bg = vals[cnt.argmax()] * 4 + 2.0


def longest_run(mask):
    best, cur, start = (0, 0), 0, 0
    for i, v in enumerate(mask):
        if v:
            if cur == 0: start = i
            cur += 1
            if cur > best[1] - best[0]: best = (start, i + 1)
        else:
            cur = 0
    return np.arange(best[0], best[1])


for name, (x, y, w, h) in cfg["boxes"].items():
    if name in FULL:
        X0, Y0 = max(0, x - 3), max(0, y - 3)
        reg = src[Y0:y + h + 3, X0:x + w + 3].sum(2)
        thr = bg.sum() + 30
        rows = longest_run(reg.mean(1) > thr); cols = longest_run(reg.mean(0) > thr)
        cx0, cx1 = X0 + cols[0] + 2, X0 + cols[-1] - 1
        cy0, cy1 = Y0 + rows[0] + 2, Y0 + rows[-1] - 1
        crop = src[cy0:cy1, cx0:cx1]
        alpha = np.ones(crop.shape[:2])
        tw, th = 48, 48
    else:
        crop = src[y:y + h, x:x + w]
        thr = 22 if name.startswith("Chars/") else 40
        l1, _ = ndimage.label((np.abs(crop - bg).sum(2) < thr) | (crop.sum(2) < 30))
        border = set(np.unique(np.concatenate([l1[0], l1[-1], l1[:, 0], l1[:, -1]]))) - {0}
        alpha = (~np.isin(l1, list(border))).astype(float)
        l2, n2 = ndimage.label(alpha > 0)
        tot = max(1, (alpha > 0).sum())
        for k in range(1, n2 + 1):
            reg = l2 == k
            ys, xs = np.where(reg)
            touches = reg[:, 0].any() or reg[:, -1].any() or reg[0].any() or reg[-1].any()
            thin = (xs.max() - xs.min() <= 5) or (ys.max() - ys.min() <= 5)
            if (touches and reg.sum() < 0.12 * tot) or (thin and reg.sum() < 0.06 * tot) or reg.sum() < 0.004 * tot:
                alpha[reg] = 0
        # 裁掉透明邊
        ys, xs = np.where(alpha > 0)
        crop, alpha = crop[ys.min():ys.max() + 1, xs.min():xs.max() + 1], alpha[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
        tw, th = max(1, round(crop.shape[1] * f)), max(1, round(crop.shape[0] * f))
    pre = Image.fromarray(np.dstack([crop * alpha[..., None], alpha * 255]).clip(0, 255).astype(np.uint8), "RGBA")
    r = np.array(pre.resize((tw, th), Image.LANCZOS)).astype(float)
    ra = r[..., 3:4] / 255
    rgb = np.where(ra > 0.01, r[..., :3] / np.maximum(ra, 1e-3), 0).clip(0, 255)
    out = Image.fromarray(np.dstack([rgb, np.where(r[..., 3] > 110, 255, 0)]).astype(np.uint8), "RGBA")
    out = out.filter(ImageFilter.UnsharpMask(radius=1, percent=60, threshold=2))
    p = OUT / (name + ".png")
    p.parent.mkdir(parents=True, exist_ok=True)
    out.save(p)
print("完成：", len(cfg["boxes"]), "張")
