"""火星餐館 經濟模擬（粗估）：一個「認真但不刷」的玩家照章節玩 52 天，看錢、星等、升級的進度。
數值照 v0.16 的程式；玩家行為是假設（見 ASSUME）。用法：python3 econ_sim.py [--tuned]
"""
import sys, random
TUNED = '--tuned' in sys.argv
random.seed(7)

# ---------- 遊戲數值（照程式）
MIN_PRICE = dict(iron=8, copper=12, titanium=25, gold=40, rare=80)
OXY = [110, 170, 240, 330]; DRILL = [1, 1.5, 2, 3]; SUIT = [0, 30, 60, 100]; BAG = [12, 18, 26, 36]
UPG = {  # 升到下一級：(錢, 礦)
 'tank':  [(140, dict(iron=4)), (650, dict(copper=6, titanium=3)), (2400, dict(gold=4, rare=2))],
 'drill': [(180, dict(iron=5, copper=2)), (750, dict(copper=4, titanium=4)), (2800, dict(titanium=4, gold=5))],
 'suit':  [(160, dict(iron=3, copper=3)), (850, dict(titanium=3, gold=1)), (3000, dict(gold=4, rare=2))],
 'bag':   [(100, dict(iron=3)), (420, dict(copper=5)), (1400, dict(titanium=4, gold=2))],
}
BUILD = dict(greenhouse=(120, dict(iron=4, copper=2)), icemaker=(150, dict(iron=3, copper=4)),
             o2plant=(200, dict(iron=5, titanium=2)), refinery=(250, dict(copper=4, titanium=3)),
             expand=(320, dict(iron=6, titanium=2, gold=2)), tower=(400, dict(titanium=3, gold=2, rare=2)))
DECOR = dict(plant=(250, dict(iron=2)), lamp=(300, dict(iron=3, copper=2)), mural=(600, dict(copper=4, titanium=1)),
             jukebox=(900, dict(titanium=2, gold=1)), tables=(1200, dict(iron=8, titanium=3)))
RECIPES = [  # id, price, needs, 解鎖檢查
 ('bread', 30, dict(wheat=2)), ('fries', 35, dict(potato=2)), ('ramen', 45, dict(ice=2, fungus=1)),
 ('grill', 55, dict(meat=1, ice=1)), ('risotto', 65, dict(fungus=2, wheat=1)), ('stew', 75, dict(tomato=1, meat=1)),
 ('soup', 110, dict(microbe=1, fungus=1, meat=1)), ('parfait', 120, dict(strawberry=1, ice=1)),
 ('salad', 130, dict(microbe=1, tomato=1, potato=1)), ('flatbread', 160, dict(pepper=1, wheat=2)),
 ('duo', 210, dict(pepper=1, ice=2, meat=1)), ('hotpot', 380, dict(pearl=1, pepper=1, meat=1, fungus=1)),
 ('feast', 550, dict(pearl=2, meat=2, strawberry=1, tomato=1))]
STAR_AT = [0, 30, 80, 160, 300]
PRICE_SCALE = 1.0
if TUNED:
    STAR_AT = [0, 60, 200, 450, 900]
    PRICE_SCALE = float(next((a.split('=')[1] for a in sys.argv if a.startswith('--ps=')), 0.5))
# 地層：(頂部 m, 礦機率 {礦: 權重})
LAYERS = [(0, dict(copper=.045, iron=.095)), (30, dict(titanium=.03, copper=.05, iron=.04)),
          (70, dict(gold=.02, titanium=.045, iron=.03)), (110, dict(gold=.045, titanium=.025, rare=.012)), (140, dict(rare=.03, gold=.035))]
HARD = dict(iron=1.3, copper=1.1, titanium=2.4, gold=2.0, rare=3.0)

# ---------- 玩家假設
ASSUME = dict(mine_fraction=0.45,   # 氧氣時間裡真正在挖礦的比例（其他是移動、找礦、回程）
              ore_aim=0.55,          # 挖的方塊裡有多少是礦（玩家會瞄準礦）
              plots=[6, 10, 14, 18, 20],  # 各章農地數
              serve_cap=20)          # 一晚 80 秒最多能出幾道（手速上限）
CH_DAYS = [8, 18, 30, 42, 52]

S = dict(money=0, rep=0, lv=dict(tank=0, drill=0, suit=0, bag=0), built=set(), decor=set(), boss=0,
         m=dict(iron=0, copper=0, titanium=0, gold=0, rare=0), food={}, got_pepper=0, got_pearl=0, got_meat=0, staff=set())
def stars(): return max(1, sum(1 for t in STAR_AT if S['rep'] >= t))
def chapter(d): return next(i for i, e in enumerate(CH_DAYS) if d <= e)

def unlocked(rid):
    b = S['built']
    return {'bread': 1, 'fries': 1, 'ramen': 1, 'grill': S['got_meat'], 'risotto': S['day'] > 6, 'stew': S['day'] > 8,
            'soup': 'greenhouse' in b, 'parfait': 'icemaker' in b, 'salad': S['day'] > 14, 'flatbread': S['got_pepper'],
            'duo': 'refinery' in b and S['got_pepper'], 'hotpot': S['got_pearl'], 'feast': S['boss']}[rid]

def deepest_safe():
    L = 0
    if S['lv']['drill'] >= 1: L = 1
    if S['lv']['drill'] >= 1 and S['lv']['tank'] >= 1: L = 2  # 冰窟沒寒氣
    if S['lv']['drill'] >= 2 and S['lv']['suit'] >= 1: L = 2
    if S['lv']['drill'] >= 2 and SUIT[S['lv']['suit']] >= 60: L = 3
    if SUIT[S['lv']['suit']] >= 100 and S['lv']['drill'] >= 2: L = 4
    return L

def dive():
    L = deepest_safe()
    T = OXY[S['lv']['tank']] + (20 if 'o2plant' in S['built'] else 0)
    power = DRILL[S['lv']['drill']]
    depth = LAYERS[L][0] + 10
    travel = depth / 2 * 0.7 / power + depth / 2 / 5  # 往下挖＋噴射回來
    mt = max(10, (T - travel) * ASSUME['mine_fraction'])
    w = LAYERS[L][1]; tot = sum(w.values())
    blocks = 0; ores = {}
    t = mt; bag = BAG[S['lv']['bag']]
    got = 0
    while t > 0 and got < bag:
        if random.random() < ASSUME['ore_aim']:
            r = random.random() * tot
            for k, p in w.items():
                r -= p
                if r <= 0: break
            t -= HARD[k] / power; ores[k] = ores.get(k, 0) + 1; got += 1
        else:
            t -= 0.8 / power
    # 往下挖的路上也會順手挖到上面幾層的礦（約 3 成）
    for k in list(ores):
        moved = int(ores[k] * 0.3)
        if moved and L > 0:
            ores[k] -= moved
            up = LAYERS[random.randrange(L)][1]
            kk = max(up, key=lambda x: up[x] * random.random())
            ores[kk] = ores.get(kk, 0) + moved
    for k, n in ores.items(): S['m'][k] += n
    pk = dict(fungus=3 if L >= 1 else 0, microbe=2 if L >= 2 else 0, meat=2 if L >= 1 else 0,
              pepper=2 if L == 3 else 0, pearl=2 if L == 4 else 0, ice=2 if L >= 1 else 1)
    for k, n in pk.items(): S['food'][k] = S['food'].get(k, 0) + n
    if pk['meat']: S['got_meat'] = 1
    if pk['pepper']: S['got_pepper'] = 1
    if pk['pearl']: S['got_pearl'] = 1
    if L == 4 and power >= 2 and not S['boss'] and random.random() < 0.5: S['boss'] = 1
    return L, ores

def farm(d):
    plots = ASSUME['plots'][chapter(d)]
    season = ((d - 1) // 14) % 4
    crops = {0: ['wheat', 'potato'], 1: ['tomato', 'potato'], 2: ['wheat', 'tomato'], 3: ['strawberry']}[season]
    for c in crops:
        per = {'wheat': 2 / 2, 'potato': 2 / 3, 'tomato': 1 / 2, 'strawberry': 2 / 3}[c]  # 每格每天
        S['food'][c] = S['food'].get(c, 0) + plots / len(crops) * per
    S['money'] -= plots * 3  # 種子
    if 'greenhouse' in S['built']: S['food']['fungus'] = S['food'].get('fungus', 0) + 2
    if 'icemaker' in S['built']: S['food']['ice'] = S['food'].get('ice', 0) + 3

def night():
    st = stars()
    seats = (3 + ('expand' in S['built']) + ('tables' in S['decor'])) * 2
    spawn = 4.25 * max(0.55, 1 - S['rep'] * 0.02) * (0.75 if 'tower' in S['built'] else 1) * (1 - 0.07 * (st - 1))
    arrivals = min(80 / spawn, seats * 80 / 14)
    cap = min(arrivals, ASSUME['serve_cap'] + (4 if 'waiter' in S['staff'] else 0))
    slots = 3 + ('expand' in S['built']) + ('tower' in S['built'])
    menu = sorted([r for r in RECIPES if unlocked(r[0])], key=lambda r: -r[1])
    served = 0; income = 0; picked = 0
    for rid, price, needs in menu:
        if picked >= slots or served >= cap: break
        can = int(min(S['food'].get(k, 0) // n for k, n in needs.items()))
        n = min(can, int(cap - served))
        if n <= 0: continue
        picked += 1
        for k, q in needs.items(): S['food'][k] -= q * n
        served += n; income += n * round(price * PRICE_SCALE)
    mash = max(0, int(cap - served)); mash = min(mash, 12)
    served += mash; income += mash * 10
    tipm = (1.25 if 'expand' in S['built'] else 1) * (1 + 0.1 * (st - 1)) * (1 + 0.06 * len(S['decor'] - {'tables'}))
    total = income * (1 + 0.05 * (st - 1)) + income * 0.4 * 0.7 * tipm
    S['money'] += total
    S['rep'] += served * (2 if 'tower' in S['built'] else 1)
    return served, total

def afford(cost, need):
    return S['money'] >= cost and all(S['m'][k] >= v for k, v in need.items())
def pay(cost, need):
    S['money'] -= cost
    for k, v in need.items(): S['m'][k] -= v

PRIO = ['greenhouse', ('drill', 0), ('tank', 0), ('bag', 0), 'icemaker', ('suit', 0), 'o2plant', ('drill', 1), 'refinery',
        ('bag', 1), ('suit', 1), ('tank', 1), 'expand', 'plant', 'lamp', 'tower', ('suit', 2), ('drill', 2), ('tank', 2), 'mural', ('bag', 2), 'jukebox', 'tables']
def shop():
    for it in PRIO:
        if isinstance(it, tuple):
            k, lv = it
            if S['lv'][k] != lv: continue
            c, n = UPG[k][lv]
            if afford(c, n): pay(c, n); S['lv'][k] += 1
        elif it in BUILD and it not in S['built']:
            if afford(*BUILD[it]): pay(*BUILD[it]); S['built'].add(it)
        elif it in DECOR and it not in S['decor']:
            if afford(*DECOR[it]): pay(*DECOR[it]); S['decor'].add(it)
    # 多的礦賣掉一半（留著升級用）
    rm = 1.5 if 'refinery' in S['built'] else 1
    for k in ['iron', 'copper']:
        if S['m'][k] > 12:
            n = S['m'][k] - 12; S['m'][k] -= n; S['money'] += n * MIN_PRICE[k] * rm

rows = []
for d in range(1, 53):
    S['day'] = d
    farm(d)
    L, ores = dive()
    served, inc = night()
    if d % 7 == 0: S['money'] += 90 + 40 * chapter(d); S['rep'] += 3  # 每週訂單
    shop()
    rows.append((d, chapter(d) + 1, L, served, round(inc), round(S['money']), S['rep'], stars(), dict(S['lv']), len(S['built'])))

print('天 章 層 出餐 當晚收入 資金 聲望 星 裝備 建築')
for r in rows:
    if r[0] in CH_DAYS or r[0] % 4 == 0:
        print(*r[:8], ''.join(str(v + 1) for v in r[8].values()), r[9])
print('\n章末對照（目標：單晚 / 資產）')
target = [(120, 400), (250, 1500), (400, 4000), (550, 9000), (750, 15000)]
for i, e in enumerate(CH_DAYS):
    r = rows[e - 1]
    print('第%d章 day%d  單晚 $%d（目標 %d）  資金 $%d（目標 %d）  星 %d  裝備Lv %s' % (i + 1, e, r[4], target[i][0], r[5], target[i][1], r[7], ''.join(str(v + 1) for v in r[8].values())))
