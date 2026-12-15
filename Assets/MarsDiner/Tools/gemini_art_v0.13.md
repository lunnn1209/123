# 美術需求清單 v0.13：地底分層與裝備（交給 Gemini）

**共通規格**（每張都要附上）
- 像素風格，和目前遊戲一致：火星紅褐色調，輪廓清楚，2.5D 側視。
- 背景要透明（PNG）。如果做不到透明，就用純洋紅色 #FF00FF 當背景，我會自己去背。
- 方塊貼圖的正面是 48×48，必須能無縫重複拼接。一張圖裡放 4 種變化，排成 2×2，整張 96×96。

---

## 1. 地層方塊貼圖（5 張）

一層一張，每張是 2×2 排列的 4 種土石變化。

1. **紅土層 0–30m**：`Pixel art seamless tileable 48x48 rock tile, Mars red clay soil, rusty orange-brown, small pebbles, 2x2 sheet of 4 variations, side-view mining game, crisp outline, no background`
2. **冰窟層 30–70m**：`Pixel art seamless tileable 48x48 tile, frozen Martian rock with blue ice veins and frost crystals, cold cyan and slate gray, 2x2 sheet of 4 variations, side-view mining game`
3. **菌洞層 70–110m**：`Pixel art seamless tileable 48x48 tile, damp cave rock covered in glowing green fungus spores and mycelium threads, dark teal and lime highlights, 2x2 sheet of 4 variations, side-view mining game`
4. **熔岩層 110–140m**：`Pixel art seamless tileable 48x48 tile, black basalt rock with glowing orange lava cracks, heat glow, 2x2 sheet of 4 variations, side-view mining game`
5. **深淵層 140m–**：`Pixel art seamless tileable 48x48 tile, deep abyss rock, dark violet and indigo, faint purple crystal glints, high-pressure compressed strata, 2x2 sheet of 4 variations, side-view mining game`

## 2. 各層的洞穴背牆（5 張）

每張 96×96，同樣要能無縫拼接，但顏色要比上面的方塊暗大約 50%，看起來像凹進去的洞壁。提示詞直接用上面 5 段，把 `rock tile` 換成 `dark recessed cave back wall, low contrast`。

## 3. 守護巨獸（深淵層 Boss）

- 大小約 96×64。要兩格走路動畫，左右並排成一張 192×64。
- `Pixel art side-view giant armored Martian crawler beast, boss monster, dark purple chitin shell with glowing violet crystal spikes on its back, six legs, menacing glowing eyes, 2-frame walk cycle side by side, transparent background`

## 4. 地層氣氛元素（小圖，可選）

每項都是 48×48，透明背景。
- 冰窟層：從天花板垂下的冰柱 ×2。
- 菌洞層：飄浮的孢子團 ×2，會發光。
- 熔岩層：地面上的小熔岩池 ×1，表面冒泡。
- 深淵層：發紫光的晶簇 ×2。

## 5. 補給站的裝備圖示（4 個）

每個 48×48，透明背景，畫成同一套圖示的風格。
- 氧氣罐：`pixel art icon, sci-fi oxygen tank canister, blue stripes`
- 採礦雷射：`pixel art icon, handheld mining laser drill, cyan beam tip`
- 太空衣：`pixel art icon, orange Mars spacesuit chest plate with heat shield panels`
- 採集背包：`pixel art icon, rugged sci-fi backpack with ore pouches`

---

**交回來的方式**：把圖直接貼回對話就可以，我負責切圖和匯入 Unity。檔名或順序不用特別整理，每張註明是第幾項就好。

---

# v0.14 追加：新菜與新食材（目前是換色的暫代圖）

規格和上面一樣：像素風格，背景透明，或用純洋紅色 #FF00FF。

## 6. 新菜圖示（6 道）

每道 64×44，盤子側視，風格要和現有的菜色圖示一致。
- 菇菇燉飯：`pixel art dish icon, mushroom risotto in a white bowl, creamy beige with orange Martian mushrooms`
- 微光沙拉：`pixel art dish icon, glowing green bioluminescent salad with tomato and potato cubes`
- 熔岩烤餅：`pixel art dish icon, crispy flatbread with glowing orange lava chili flakes`
- 冰火雙拼：`pixel art dish icon, split plate half icy blue frozen meat half fiery orange grilled, sci-fi diner`
- 極光火鍋：`pixel art dish icon, bubbling hotpot with red broth and aurora-colored steam, purple pearls floating`
- 深淵宴席：`pixel art dish icon, luxurious feast platter, purple glowing pearls, roasted crab meat, strawberries, tomatoes`

## 7. 新食材（2 種，在地底撿）

每個 48×48。
- 熔岩辣椒：`pixel art item, glowing orange-red alien chili pepper with molten cracks`
- 深淵珍珠：`pixel art item, luminous violet deep-sea style pearl with dark shell edge`
