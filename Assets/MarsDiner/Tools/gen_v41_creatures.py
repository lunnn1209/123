"""v0.41 火星生物圖鑑：19 種新生物的暫代像素圖（之後交給 Gemini 重畫）。
每種輸出 <id>_a.png / <id>_b.png（兩格動畫），躲藏型多一張 <id>_h.png（偽裝成石頭或菇）。
用法：python3 gen_v41_creatures.py <Resources/Art 資料夾>
"""
import sys, os
from PIL import Image

OUT = sys.argv[1] if len(sys.argv) > 1 else "."

def hx(s):
    s = s.lstrip("#"); return tuple(int(s[i:i+2], 16) for i in (0, 2, 4)) + (255,)

T = {}
T["beetle"] = ([
"................",
".....oooooo.....",
"...oohhhhhhoo...",
"..ohhbbbbbbhhoo.",
".obbbbbbbbbbbbeo",
".osbsbsbsbsbsbao",
"..osssssssssso..",
"...o.o..o.o..o..",
"..o..o.o...o.o..",
],[
"................",
".....oooooo.....",
"...oohhhhhhoo...",
"..ohhbbbbbbhhoo.",
".obbbbbbbbbbbbeo",
".osbsbsbsbsbsbao",
"..osssssssssso..",
"..o.o..o.o..o...",
"...o..o...o..o..",
])
T["crab"] = ([
".oo..........oo.",
"oaao........oaao",
".oao........oao.",
"..oo.oooooo.oo..",
"...obhhhhhhbo...",
"..obbebbbbebbo..",
"..obbbbbbbbbbo..",
"...osssssssso...",
"...o.o.o..o.o...",
"..o..o.o..o..o..",
],[
"................",
".oo..........oo.",
"oaao........oaao",
".oaooooooooooao.",
"...obhhhhhhbo...",
"..obbebbbbebbo..",
"..obbbbbbbbbbo..",
"...osssssssso...",
"..o.o.o..o.o.o..",
"...o..o..o..o...",
])
T["rock"] = ([
"................",
"................",
"................",
"................",
".....oooooo.....",
"...oosshssssoo..",
"..ossssshsssso..",
"..osshsssssssso.",
"..osssssssshsso.",
"..oooooooooooo..",
],)
T["mouse"] = ([
"................",
"..........oo....",
".........ohao...",
"....oooooohho...",
"...ohhhhhbbbeo..",
"oo.obbbbbbbbbbao",
".oobbbbbbbbbbo..",
"...ossssssso....",
"....o.o..o.o....",
],[
"................",
"..........oo....",
".........ohao...",
"....oooooohho...",
"oo.ohhhhhbbbeo..",
".oobbbbbbbbbbbao",
"...obbbbbbbbbo..",
"...ossssssso....",
"...o..o.o..o....",
])
T["moth"] = ([
".oooo......oooo.",
"ohhhho....ohhhho",
"ohaahho..ohhaaho",
"ohhhhhoaaohhhhho",
".ohhhhobbohhhhho",
"..ooooobeooooo..",
".....obbbbo.....",
"......osso......",
".......oo.......",
],[
"................",
"................",
".oooo..aa..oooo.",
"ohaahooaaoohaaho",
"ohhhhhobbohhhhho",
".ooooobbeooooo..",
".....obbbbo.....",
"......osso......",
".......oo.......",
])
T["jelly"] = ([
"....oooooo......",
"..oohhhhhhoo....",
".ohhhaahhhhho...",
".obhhhhhhhhbo...",
".obbebbbbebbo...",
".ossssssssssso..",
"..a.a..a..a.....",
"..a..a.a.a......",
".a...a..a.a.....",
"................",
],[
"................",
"....oooooo......",
"..oohhhhhhoo....",
".ohhhaahhhhho...",
".obhhhhhhhhbo...",
".obbebbbbebbo...",
".ossssssssssso..",
"...a.a.a..a.....",
"..a.a..a.a......",
"..a.a...a.a.....",
])
T["hopper"] = ([
"................",
".........oo.oo..",
"........ohhohho.",
".....oooohhhheo.",
"...oohhhbbbbbbo.",
"..obbbbbbbbbbao.",
"..obbbbbbbbbbo..",
"..ossobbbbsso...",
"..oaao.oo.oao...",
],[
"..........oo.oo.",
".........ohhohho",
"......oooohhhheo",
"....oohhhbbbbbbo",
"...obbbbbbbbbbao",
"..obbbbbbbbbbbo.",
".ossoobbbbbo....",
"oaao...oaao.....",
"oo......oo......",
])
T["slug"] = ([
"................",
"............o.o.",
"...........oaoao",
"......ooooooeoeo",
"....oohhhhhhhbo.",
"..oohbbbbbbbbbo.",
".obbbbbbbbbbbbo.",
"osssssssssssssso",
"................",
],[
"................",
"................",
"............o.o.",
"......oooooaoaoo",
"...oohhhhhhheoe.",
".oohbbbbbbbbbbo.",
"obbbbbbbbbbbbbo.",
"osssssssssssssso",
"................",
])
T["lizard"] = ([
"................",
"................",
"..........oooo..",
".oo....ooohhheo.",
"oaaooohhbbbbbbao",
".ooobbbbbbbbboo.",
"....osssssssso..",
"....o.o....o.o..",
"...o...o..o...o.",
],[
"................",
"................",
"..........oooo..",
"oo.....ooohhheo.",
".aaooohhbbbbbbao",
".oo.obbbbbbbboo.",
"....osssssssso..",
".....o.o..o.o...",
"....o...oo...o..",
])
T["bat"] = ([
"o..............o",
"oo....o..o....oo",
"ohho..oooo..ohho",
"ohhhoobbbboohhho",
".ohhhbebbebhhho.",
"..oohbbbbbbhoo..",
"....oossssoo....",
"......oaao......",
"................",
],[
"................",
"......o..o......",
"......oooo......",
"..oooobbbboooo..",
".ohhhbebbebhhho.",
"ohhhhbbbbbbhhhho",
"ohoo.ossssooo.ho",
"o.....oaao.....o",
"................",
])
T["eel"] = ([
"................",
"................",
"..........ooooo.",
"..ooo....ohhhheo",
".ohhhooooobbbbao",
"oabbbhhhhbbbboo.",
".oossssssssooo..",
"...ooooooooo....",
],[
"................",
"..ooo...........",
".ohhho....ooooo.",
"oabbbhooohhhheo.",
".oossbbbbbbbbbao",
"...oossssbbbboo.",
".....oooossooo..",
"........ooo.....",
])
T["turtle"] = ([
"................",
".....oooooo.....",
"...oohahhahoo...",
"..ohhhhahhhhhoo.",
".ohahhhhhahhhhoo",
".obbbbbbbbbbbbeo",
"..osssssssssssoo",
"..oo.oo...oo.oo.",
],[
"................",
".....oooooo.....",
"...oohahhahoo...",
"..ohhhhahhhhhoo.",
".ohahhhhhahhhhoe",
".obbbbbbbbbbbboo",
"..osssssssssssoo",
"...oo.oo.oo.oo..",
])
T["fish"] = ([
"................",
"......oooo......",
"....oohhhhoo....",
"oo.ohhhhhhheo...",
"oaobbbbbbbbbbo..",
"oaossbbbbbbbao..",
"oo..oosssssoo...",
"......oooo......",
],[
"................",
"......oooo......",
"o...oohhhhoo....",
"ooaohhhhhhheo...",
".oaobbbbbbbbbo..",
"ooaossbbbbbbao..",
"o...oosssssoo...",
"......oooo......",
])
T["shroom"] = ([
"................",
"....oooooooo....",
"..oohhahhahhoo..",
".ohhahhhhhhahho.",
".oooooooooooooo.",
".....obbbbo.....",
".....obbbbo.....",
"....osssssso....",
],)

def draw(rows, pal, flip=False):
    w = max(len(r) for r in rows); h = len(rows)
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    for y, r in enumerate(rows):
        for x, ch in enumerate(r.ljust(w, ".")):
            if ch in pal: px[x, y] = pal[ch]
    return im

# id: (樣板, 本體, 亮部, 陰影, 點綴, 眼睛, 偽裝樣板)
SPECIES = {
    "sandmouse":   ("mouse",  "#d8784a", "#f2a070", "#8a4028", "#ffd0b0", "#1a0c0c", None),
    "rockcrab":    ("crab",   "#a86a4a", "#c98a62", "#6a3c2a", "#e0a080", "#ffe060", "rock"),
    "dustmoth":    ("moth",   "#c8a080", "#e8c8a0", "#8a6a50", "#ff8a4a", "#1a0c0c", None),
    "frostbeetle": ("beetle", "#5aa8e0", "#a8e0ff", "#2a5a8a", "#ffffff", "#ffffff", None),
    "frosthare":   ("hopper", "#e8f2ff", "#ffffff", "#9ab0c8", "#ff9ab0", "#2a3a5a", None),
    "icejelly":    ("jelly",  "#8ad8ff", "#d8f6ff", "#4a90c0", "#c8f0ff", "#ffffff", None),
    "snowslug":    ("slug",   "#c8d8f0", "#f0f6ff", "#7a8aa8", "#9ad8ff", "#2a3a5a", None),
    "sporebug":    ("beetle", "#7ac84a", "#c8f07a", "#3a7a2a", "#f2e070", "#ff5050", None),
    "shroomfrog":  ("hopper", "#d86a3a", "#f2a060", "#7a3020", "#fff0c0", "#1a0c0c", None),
    "glowmoth":    ("moth",   "#4ae0a0", "#b0ffd8", "#1a8a5a", "#ffffa0", "#ffffff", None),
    "mimic":       ("crab",   "#f2804d", "#ffb080", "#8a3a20", "#fff0c0", "#ff3030", "shroom"),
    "lavalizard":  ("lizard", "#e04a2a", "#ff9a4a", "#7a1a10", "#ffe060", "#ffff80", None),
    "firebat":     ("bat",    "#5a2a2a", "#ff6a2a", "#2a1010", "#ffc040", "#ffff60", None),
    "coalcrab":    ("crab",   "#3a3030", "#ff6a2a", "#1a1414", "#ffa040", "#ffe060", "rock"),
    "sparkmouse":  ("mouse",  "#ffc040", "#fff0a0", "#c06a10", "#ff6a2a", "#3a1a0a", None),
    "abysseel":    ("eel",    "#5a3a9a", "#a080ff", "#2a1a5a", "#ff80e0", "#80ffff", None),
    "crysturtle":  ("turtle", "#6a5a8a", "#c896ff", "#3a2a5a", "#ffffff", "#80ffff", None),
    "ghostfish":   ("fish",   "#b0a0ff", "#f0e8ff", "#6a5ab0", "#ffffff", "#2a1a5a", None),
}

os.makedirs(OUT, exist_ok=True)
for sid, (tpl, b, h, s, a, e, hide) in SPECIES.items():
    pal = {"o": hx("#120a10"), "b": hx(b), "h": hx(h), "s": hx(s), "a": hx(a), "e": hx(e)}
    frames = T[tpl]
    draw(frames[0], pal).save(os.path.join(OUT, sid + "_a.png"))
    draw(frames[1] if len(frames) > 1 else frames[0], pal).save(os.path.join(OUT, sid + "_b.png"))
    if hide:
        hp = dict(pal)
        if hide == "rock":
            hp.update({"s": hx("#6a4a3a") if sid == "rockcrab" else hx("#2a2424"), "h": hx("#8a6a50") if sid == "rockcrab" else hx("#4a3a34")})
        draw(T[hide][0], hp).save(os.path.join(OUT, sid + "_h.png"))
print("ok", len(SPECIES))
