"""把「居民」總表（10 個角色站在圓台上，2 排 × 5 個）切成開放世界的居民圖與對話頭像。
用法：python Tools/slice_townsfolk.py [總表.png]
預設 Tools/art_source/townsfolk_sheet.png。輸出：
  Assets/MarsDiner/Resources/World/Chars/town_<id>.png      地圖上的角色（腳底在下緣中央）
  Assets/MarsDiner/Resources/World/Portraits/town_<id>.png  對話頭像（96x96）
會自動去掉黑底、左上角的編號和腳下的圓台。
"""
import sys, pathlib
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

ROOT = pathlib.Path(__file__).resolve().parent.parent
SHEET = sys.argv[1] if len(sys.argv) > 1 else str(ROOT / "Tools/art_source/townsfolk_sheet.png")
OUT = ROOT / "Assets/MarsDiner/Resources/World"
IDS = ["chef", "miner", "alien", "farmer", "bot", "mechanic", "traveler", "officer", "scientist", "kid"]
SCALE = 80 / 225.0       # 總表像素 → 遊戲圖像素（1 格 = 48；角色約 1.6 格高）
PORTRAIT_TOP = {"chef": 0.13, "kid": 0.1, "bot": 0.04}
DARK = 240               # 外框（深色）門檻：RGB 加總小於這個值
PED_H = {"miner": 22, "kid": 16}   # 圓台上緣到腳底的高度（偵測不到時用）
COLOR_CUT = {"miner": 40, "kid": 40}
BAND = 60                # 圓台可能出現的下緣高度（總表像素）
# 每個角色腳底（或噴射火焰底部）在總表上的 y；以下全部是圓台
FOOT = {"chef": 278, "miner": 281, "alien": 279, "farmer": 278, "bot": 252,
        "mechanic": 591, "traveler": 593, "officer": 593, "scientist": 591, "kid": 591}

src = np.array(Image.open(SHEET).convert("RGB")).astype(float)
H, W = src.shape[:2]
q = (src // 4).astype(int).reshape(-1, 3)
v, c = np.unique(q, axis=0, return_counts=True)
bg = v[c.argmax()] * 4 + 2.0
sx, sy = W / 1171.0, H / 664.0


def save(arr, alpha, path, size=None, scale=None):
    pre = Image.fromarray(np.dstack([arr * alpha[..., None], alpha * 255]).clip(0, 255).astype(np.uint8), "RGBA")
    if scale: size = (max(1, round(pre.width * scale)), max(1, round(pre.height * scale)))
    r = np.array(pre.resize(size, Image.LANCZOS)).astype(float)
    ra = r[..., 3:4] / 255
    rgb = np.where(ra > 0.01, r[..., :3] / np.maximum(ra, 1e-3), 0).clip(0, 255)
    out = Image.fromarray(np.dstack([rgb, np.where(r[..., 3] > 110, 255, 0)]).astype(np.uint8), "RGBA")
    out = out.filter(ImageFilter.UnsharpMask(radius=1, percent=60, threshold=2))
    path.parent.mkdir(parents=True, exist_ok=True)
    out.save(path)


for k, cid in enumerate(IDS):
    x0 = int((35 + 224 * (k % 5)) * sx); y0 = int((45 if k < 5 else 360) * sy)
    x1 = x0 + int(215 * sx); y1 = y0 + int(250 * sy)
    crop = src[y0:y1, x0:x1].copy()
    h, w = crop.shape[:2]
    # 背景：從邊緣灌水
    l1, _ = ndimage.label((np.abs(crop - bg).sum(2) < 26) | (crop.sum(2) < 36))
    border = set(np.unique(np.concatenate([l1[0], l1[-1], l1[:, 0], l1[:, -1]]))) - {0}
    alpha = (~np.isin(l1, list(border))).astype(float)
    alpha[:int(36 * sy), :int(55 * sx)] = 0           # 左上角編號

    # 圓台：從下緣那段往下找「突然變很寬」的那一列，那列以下才是圓台；
    # 圓台那幾列只保留腿的範圍裡、而且顏色跟圓台兩端不像的像素
    band0 = h - int(BAND * sy)
    rows = [np.where(alpha[r] > 0)[0] for r in range(h)]
    def span(r): return (rows[r].max() - rows[r].min()) if len(rows[r]) else 0
    leg = rows[band0 - 1]
    legw = span(band0 - 1)
    ped0 = h
    for r in range(band0, h):
        if span(r) > legw + 14: ped0 = r; break
    ped0 = min(ped0, int((FOOT[cid] - PED_H.get(cid, 30)) * sy) - y0)
    leg = rows[ped0 - 1]
    if ped0 < h and len(leg):
        # 腳有深色外框，圓台沒有：從圓台左右兩端灌水（不穿過深色像素），灌到的就是圓台
        sub = alpha[ped0:] > 0
        dark = crop[ped0:].sum(2) < DARK
        lab, n = ndimage.label(sub & ~dark)
        seeds = set()
        for r in range(sub.shape[0]):
            xs = np.where(sub[r])[0]
            if len(xs):
                for x in (xs[0], xs[0] + 1, xs[-1], xs[-1] - 1):
                    if lab[r, x]: seeds.add(lab[r, x])
        ped = np.isin(lab, list(seeds))
        keep = sub & ~ped
        # 只剩深色、旁邊沒有保留下來的腳的像素 → 圓台的陰影，也去掉
        dl, dn = ndimage.label(keep & dark, structure=np.ones((3, 3)))
        body = ndimage.binary_dilation(keep & ~dark, structure=np.ones((3, 3)))
        up = np.zeros_like(keep); up[0] = True   # 跟上面的腿連在一起的也算
        for i2 in range(1, dn + 1):
            comp = dl == i2
            if not (comp & (body | up)).any(): keep[comp] = False
        lo, hi = max(0, leg.min() - 10), min(w, leg.max() + 11)
        keep[:, :lo] = False; keep[:, hi:] = False
        if cid in COLOR_CUT:
            # 這幾個的圓台邊緣有深色，灌水進不去：再用顏色把圓台去掉
            side = []
            for r in range(ped0, h):
                xs = rows[r]
                if len(xs) > 20: side += [crop[r, xs[:5]], crop[r, xs[-5:]]]
            pal = np.concatenate(side)
            pal = pal[np.random.RandomState(1).choice(len(pal), min(len(pal), 400), replace=False)]
            d = np.abs(crop[ped0:].reshape(-1, 1, 3) - pal[None]).sum(2).min(1).reshape(h - ped0, w)
            keep &= d >= COLOR_CUT[cid]
            keep = ndimage.binary_opening(keep, structure=np.ones((2, 2))) | (keep & ~ndimage.binary_erosion(sub))
        alpha[ped0:] = keep.astype(float)
    alpha[int(FOOT[cid] * sy) - y0 + 2:] = 0
    # 被包住的黑底（例如兩腿之間）也去掉
    hole, hn = ndimage.label((np.abs(crop - bg).sum(2) < 30) & (alpha > 0))
    hs = ndimage.sum(np.ones_like(alpha), hole, range(1, hn + 1))
    for i3, sz in enumerate(hs):
        if sz >= 12: alpha[hole == i3 + 1] = 0

    # 去小碎塊
    l2, n2 = ndimage.label(alpha > 0)
    sizes = ndimage.sum(alpha > 0, l2, range(1, n2 + 1))
    big = sizes.max() if n2 else 1
    for i, s in enumerate(sizes):
        if s < 0.02 * big: alpha[l2 == i + 1] = 0
    ys, xs = np.where(alpha > 0)
    crop, alpha = crop[ys.min():ys.max() + 1, xs.min():xs.max() + 1], alpha[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    save(crop, alpha, OUT / "Chars" / ("town_" + cid + ".png"), scale=SCALE / sx)

    # 頭像：以臉那幾列的中心為準，取正方形
    ch = crop.shape[0]; side_len = int(ch * 0.44)
    oy = int(ch * PORTRAIT_TOP.get(cid, 0.02))
    mid = alpha[int(ch * 0.18):int(ch * 0.4)]
    cols = np.where(mid > 0)[1]
    cx = int(np.median(cols)) if len(cols) else crop.shape[1] // 2
    half = side_len // 2
    pc = np.zeros((side_len, side_len, 3)); pa = np.zeros((side_len, side_len))
    for yy in range(side_len):
        syy = oy + yy
        if syy >= ch: break
        for xx in range(side_len):
            sxx = cx - half + xx
            if 0 <= sxx < crop.shape[1]:
                pc[yy, xx] = crop[syy, sxx]; pa[yy, xx] = alpha[syy, sxx]
    save(pc, pa, OUT / "Portraits" / ("town_" + cid + ".png"), size=(96, 96))
print("完成：", len(IDS), "個居民")
