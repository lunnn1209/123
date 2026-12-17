"""把目前遊戲裡的美術排成「參考表」交給 Gemini 重畫（v0.29）。
每張表是固定格子、洋紅色背景；Gemini 照同樣的格子排回來，之後用 apply_gemini_sheets.py 切回遊戲。
輸出：Tools/gemini_v2/sheet_XX_名稱.png ＋ manifest.json（每格對應哪個檔案、原始尺寸）。
"""
import os, json
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.join(HERE, '..', 'Resources')
OUT = os.path.join(HERE, 'gemini_v2')
FONT = ImageFont.truetype(os.path.join(RES, 'Fonts', 'Cubic11.ttf'), 22)
MAG = (255, 0, 255, 255)

def L(prefix, names): return [prefix + n for n in names]

SHEETS = [
    ('01_dive_characters', 4, 256, L('Art/', ['astro_idle', 'astro_walk1', 'astro_walk2', 'astro_jet', 'chef', 'cust_astro', 'cust_green', 'cust_purple', 'cust_robot', 'crawler_a', 'crawler_b', 'heart_core'])),
    ('02_dishes', 4, 256, L('Art/', ['dish_mash', 'dish_bread', 'dish_fries', 'dish_ramen', 'dish_grill', 'dish_risotto', 'dish_stew', 'dish_soup', 'dish_parfait', 'dish_salad', 'dish_flatbread', 'dish_duo', 'dish_hotpot', 'dish_feast', 'pepper', 'pearl'])),
    ('03_items_icons', 4, 256, L('Art/', ['fungus', 'microbe', 'ice', 'crystal', 'icon_iron', 'icon_copper', 'icon_titanium', 'icon_gold', 'icon_rare', 'seed_wheat', 'seed_potato', 'seed_tomato', 'seed_strawberry', 'tool_hoe', 'tool_can', 'tool_sprinkler'])),
    ('04_ore_blocks', 4, 256, L('Art/', ['ore', 'ore_copper', 'ore_titanium', 'ore_gold', 'ore_rare', 'bedrock', 'metal', 'floor_checker'])),
    ('05_crops', 4, 256, L('Art/', ['crop_wheat_0', 'crop_wheat_1', 'crop_wheat_2', 'crop_wheat_3', 'crop_potato_0', 'crop_potato_1', 'crop_potato_2', 'crop_potato_3', 'crop_tomato_0', 'crop_tomato_1', 'crop_tomato_2', 'crop_tomato_3', 'crop_strawberry_0', 'crop_strawberry_1', 'crop_strawberry_2', 'crop_strawberry_3', 'farm_ground', 'farm_tilled', 'farm_wet', 'porthole'])),
    ('06_story_portraits', 3, 256, L('Art/', ['portrait_you', 'portrait_lia', 'portrait_kettle', 'portrait_ade', 'portrait_mira', 'portrait_gray'])),
    ('07_dive_diner_props', 4, 256, L('Art/', ['pot', 'table', 'shelves', 'solar', 'habitat', 'mesa_0', 'mesa_1', 'mesa_2', 'sign_frame', 'wall_panel', 'upg_tank', 'upg_drill', 'upg_suit', 'upg_bag'])),
    ('08_world_characters', 6, 256, L('World/Chars/', [n[:-4] for n in sorted(os.listdir(os.path.join(RES, 'World', 'Chars'))) if n.endswith('.png')])),
    ('09_world_portraits', 5, 256, L('World/Portraits/', [n[:-4] for n in sorted(os.listdir(os.path.join(RES, 'World', 'Portraits'))) if n.endswith('.png')])),
]
BIG = {'airlock', 'command', 'diner', 'home', 'lab', 'workshop', 'greenhouse_a', 'greenhouse_b', 'hab_domes', 'dome', 'seed_stall',
       'bld_expand', 'bld_greenhouse', 'bld_icemaker', 'bld_o2plant', 'bld_refinery', 'bld_tower'}
objs = sorted(n[:-4] for n in os.listdir(os.path.join(RES, 'World', 'Objects')) if n.endswith('.png'))
SHEETS.append(('10_world_props', 8, 200, L('World/Objects/', [o for o in objs if o not in BIG])))
SHEETS.append(('11_world_buildings', 4, 360, L('World/Objects/', [o for o in objs if o in BIG])))
SINGLES = ['Art/diner_bg', 'Art/sky_bg', 'Art/boss_a', 'Art/boss_b']

def sheet(name, cols, cell, assets):
    rows = (len(assets) + cols - 1) // cols
    lab = 30
    W, H = cols * cell, rows * (cell + lab)
    im = Image.new('RGBA', (W, H), MAG)
    d = ImageDraw.Draw(im)
    cells = []
    for i, a in enumerate(assets):
        src = Image.open(os.path.join(RES, a + '.png')).convert('RGBA')
        cx, cy = (i % cols) * cell, (i // cols) * (cell + lab)
        pad = cell * 0.1
        k = min((cell - 2 * pad) / src.width, (cell - 2 * pad) / src.height)
        # 小圖用最近鄰放大（保留像素感），大圖用平滑縮小
        res = Image.NEAREST if k >= 1 else Image.LANCZOS
        s = src.resize((max(1, round(src.width * k)), max(1, round(src.height * k))), res)
        im.alpha_composite(s, (int(cx + (cell - s.width) / 2), int(cy + (cell - s.height) / 2)))
        # 格線與標籤（標籤在格子下方的黑條）
        d.rectangle([cx, cy, cx + cell - 1, cy + cell - 1], outline=(255, 255, 255, 90))
        d.rectangle([cx, cy + cell, cx + cell - 1, cy + cell + lab - 1], fill=(20, 20, 28, 255))
        label = '%d %s' % (i + 1, a.split('/')[-1])
        d.text((cx + 6, cy + cell + 3), label, font=FONT, fill=(255, 255, 255, 255))
        cells.append({'index': i + 1, 'asset': a, 'size': [src.width, src.height], 'cell': [cx, cy, cell, cell]})
    path = os.path.join(OUT, 'sheet_%s.png' % name)
    im.convert('RGB').save(path)
    return {'sheet': os.path.basename(path), 'cols': cols, 'rows': rows, 'cell': cell, 'label_h': lab, 'width': W, 'height': H, 'cells': cells}

os.makedirs(OUT, exist_ok=True)
manifest = [sheet(*s) for s in SHEETS]
for a in SINGLES:
    src = Image.open(os.path.join(RES, a + '.png')).convert('RGBA')
    bg = Image.new('RGBA', src.size, MAG); bg.alpha_composite(src)
    p = 'single_' + a.split('/')[-1] + '.png'
    k = max(1, 1024 // max(src.size))
    bg.resize((src.width * k, src.height * k), Image.NEAREST).convert('RGB').save(os.path.join(OUT, p))
    manifest.append({'single': p, 'asset': a, 'size': list(src.size)})
json.dump(manifest, open(os.path.join(OUT, 'manifest.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
for m in manifest: print(m.get('sheet', m.get('single')), m.get('width', ''), m.get('height', ''), len(m.get('cells', [])))
