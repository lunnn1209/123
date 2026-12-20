# 火星餐館｜全部美術重畫：給 Gemini 的提示詞（v0.29）

**怎麼用：** 一次上傳一張 `sheet_XX_….png` 給 Gemini，貼上「共同規則」加上那張表自己的提示詞（英文直接複製）。Gemini 畫好後把圖存下來，檔名維持 `sheet_XX_….png`，全部傳回給我，我會照格子切回遊戲。

**重點：** 每張表都是固定格子，Gemini 一定要**照原本的格子位置、順序、數量**畫回來，我才切得回去。如果某張沒照格子排，請它「同樣的格子重新排一次」。

---

## 共同規則（每一張都要貼在前面）

```
You are redrawing game sprites for "Mars Diner", a cozy 2.5D management game set in a Mars colony
(cozy Mars colony life sim: greenhouse farming, underground exploration, and a night diner). I am attaching a reference SPRITE SHEET.

STRICT LAYOUT RULES:
- Output ONE image with EXACTLY the same grid as the reference: same number of columns and rows,
  same cell size ratio, same order. Each sprite stays in its own cell, centered, filling about 80% of the cell.
- Background must be flat solid magenta #FF00FF everywhere (no gradients, no shadows on the background,
  no checkerboard). The dark label strip under each cell may be kept or left magenta.
- Do NOT add, remove, merge or reorder items. Do NOT add text inside the cells.
- Keep each sprite's pose, facing direction, silhouette and proportions recognizable — this is an upgrade,
  not a redesign. Animation frames in the same row must stay consistent with each other (same size, same character).

STYLE:
- High-quality detailed pixel art, crisp 1-pixel dark outlines, soft 3-tone shading, light from the top-left.
- Warm Mars palette: rusty red, ochre, sand, with clean sci-fi whites, teal and cyan accents.
- Cute, readable, cozy; consistent across all sheets.
```

---

## sheet_01_dive_characters（地底與餐館的人物、蟲、火星之心）

```
Sheet: 4 columns x 3 rows, side view (2.5D platformer), characters face RIGHT.
1-4: the player astronaut miner — idle, walk frame 1, walk frame 2, jetpack flying (add a small jet flame under the backpack).
     White spacesuit, orange visor, small backpack, mining laser gun in hand.
5: the diner chef robot-human (white chef hat, red apron).
6-9: diner customers: an astronaut colonist, a green alien, a purple alien, a boxy service robot. Half-body seated pose.
10-11: "Mars crawler" bug enemy, 2-frame walk cycle (green chitin shell, six small legs, red eye).
12: the "Heart of Mars" — a glowing purple crystal core with floating spore particles.
```

## sheet_02_dishes（14 道菜＋2 種新食材）

```
Sheet: 4 columns x 4 rows. Restaurant dish icons, 3/4 top view on a plate or bowl, appetizing, glossy highlights.
1 mashed potato, 2 star-wheat bread, 3 Mars fries, 4 ice-crystal ramen, 5 grilled crab meat with ice,
6 mushroom risotto, 7 tomato crab stew, 8 starlight soup (glowing green), 9 frost strawberry parfait,
10 glowing microbe salad, 11 lava flatbread with chili flakes, 12 ice-and-fire duo platter (half icy blue, half fiery),
13 aurora hotpot (red broth, colorful steam, purple pearls), 14 abyss feast platter (luxury, purple pearls, strawberries).
15 lava chili pepper (ingredient, glowing orange-red), 16 abyss pearl (ingredient, luminous violet).
```

## sheet_03_items_icons（採集物、礦物圖示、種子、工具）

```
Sheet: 4 columns x 4 rows. Inventory icons, centered, bold and readable at small size.
1 Mars mushroom, 2 glowing green microbe blob, 3 ice crystal, 4 purple crystal shard,
5 iron ore, 6 copper ore, 7 titanium ore (silver-white), 8 gold ore, 9 rare-earth crystal (purple),
10 wheat seed packet, 11 potato seed packet, 12 tomato seed packet, 13 strawberry seed packet,
14 hoe, 15 watering can, 16 sprinkler.
```

## sheet_04_ore_blocks（地底方塊）

```
Sheet: 4 columns x 2 rows. Each cell is ONE square block face texture that must TILE SEAMLESSLY with itself
(edges match left-right and top-bottom). Flat front view, no perspective, no drop shadow, fill the whole square.
1 plain Mars rock with iron ore specks, 2 rock with copper ore veins, 3 rock with silver titanium ore,
4 rock with gold nuggets, 5 rock with glowing purple rare-earth crystals, 6 unbreakable dark bedrock,
7 riveted sci-fi metal panel, 8 black-and-white diner floor checker tile.
```

## sheet_05_crops（作物四階段＋農地）

```
Sheet: 4 columns x 5 rows, top-down 3/4 view, cozy pixel-art crops.
Row 1: wheat growth stages 0-3 (seedling -> golden ripe wheat). Row 2: potato stages 0-3.
Row 3: tomato stages 0-3 (last one with red tomatoes). Row 4: strawberry stages 0-3 (last one with frost-sparkle strawberries).
Row 5: 17 dry Mars soil tile, 18 tilled soil tile, 19 watered (darker, wet) tilled soil tile, 20 round habitat porthole window.
Soil tiles (17-19) must fill the cell and tile seamlessly.
```

## sheet_06_story_portraits（主線角色頭像）

```
Sheet: 3 columns x 2 rows. Dialogue portraits, head-and-shoulders, facing slightly right, expressive and friendly.
1 the player (astronaut chef, helmet off, short hair), 2 Commander Lia (calm female colony commander, uniform),
3 Kettle (a cheerful little cooking robot), 4 Ade (engineer with goggles and grease marks),
5 Mira (enthusiastic biologist with lab coat and glasses), 6 Gray (traveling food critic from Earth, stylish coat).
Keep each character's current colors and look, just more detailed.
```

## sheet_07_dive_diner_props（餐館道具、地表景物、裝備圖示）

```
Sheet: 4 columns x 4 rows (last 2 cells empty — keep them empty magenta).
1 cooking pot, 2 diner table, 3 kitchen shelves with jars, 4 solar panel, 5 white habitat module,
6-8 three red Mars mesa rock formations (background scenery), 9 neon sign frame, 10 sci-fi wall panel,
11 oxygen tank upgrade icon, 12 mining laser upgrade icon, 13 spacesuit upgrade icon, 14 backpack upgrade icon.
```

## sheet_08_world_characters（開放世界的人物，俯視）

```
Sheet: 6 columns x 5 rows. Top-down RPG characters (cozy pixel-art style, 3/4 view), full body, standing on the cell bottom.
Keep EXACTLY the same character, outfit colors and frame order as the reference; walking frames must line up
(same height, feet at the same baseline). Labels: npc_*_0/1 are 2-frame idle animations; player_down/side/up_0-2
are 3-frame walk cycles facing down / right / up; town_* are 10 colony residents (chef, miner, alien, farmer, bot,
mechanic, traveler, officer, scientist, kid).
```

## sheet_09_world_portraits（居民頭像）

```
Sheet: 5 columns x 2 rows. Dialogue portraits of the 10 colony residents, matching their full-body sprites
(same colors and outfits): alien, bot, chef, farmer, kid, mechanic, miner, officer, scientist, traveler.
Head-and-shoulders, friendly expressions, soft background-free cutout on magenta.
```

## sheet_10_world_props（開放世界的小道具，俯視）

```
Sheet: 8 columns x 6 rows. Top-down 3/4 view props for a Mars colony town, cozy pixel-art style.
Redraw every prop in its cell with the same object type, footprint and orientation (furniture, crates, lamps,
plants, rover, drone, signs, forage items, tool rack, water tank, etc. — see the labels).
Objects stand on the cell bottom; keep a consistent top-left light and a small contact shadow ON the object, not on the background.
```

## sheet_11_world_buildings（開放世界的建築，俯視）

```
Sheet: 4 columns x 5 rows. Top-down 3/4 view Mars colony buildings (habitat, diner, command center, lab, workshop,
greenhouses, airlock, seed stall, domes, and the 6 buildable upgrades: expansion, greenhouse, ice maker, oxygen plant,
refinery, comm tower). Keep each building's shape, door position and proportions the same — doors must stay where they are.
Clean white sci-fi panels, rusty Mars accents, warm window lights.
```

## 單張圖（不用格子，直接重畫）

- **single_diner_bg：** `Redraw this as a cozy Mars diner interior background (side view, 16:9): warm neon, big windows showing the red Mars landscape, kitchen counter area on the left. Keep the same layout. No characters.`
- **single_sky_bg：** `Redraw this as a Mars surface sky background (wide, seamless left-right): dusty pink-orange sky, distant mesas, two small moons. Pixel art.`
- **single_boss_a / single_boss_b：** `Redraw this giant armored Martian crawler boss (side view, facing LEFT), dark purple chitin with glowing violet crystal spikes, six legs. Keep pose; boss_a and boss_b are two walk frames and must match each other. Magenta #FF00FF background.`

---

## 交回來的方式

- 每張圖存成 PNG，檔名跟原本一樣（例如 `sheet_02_dishes.png`），全部打包傳給我。
- 解析度越大越好（至少跟原圖一樣大），我會自己縮。
- 某一格不滿意可以只重畫那一張表，其他不用動。
