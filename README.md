# 火星餐館 Mars Diner — v0.9.1（Unity）

早上種田、白天出艙探勘、晚上經營殖民地餐館的 2.5D 遊戲。玩法參考《潛水員戴夫》與《星露谷物語》，舞台換到火星。
畫面是 **3D 場景＋2D 像素角色**：地層是往後擠出的 3D 方塊，洞穴是凹進去的立體隧道，有即時光影；太空人、甲殼蟲、客人、廚師都是站在 3D 世界裡的像素立牌。

- 引擎：Unity 6（6000.0 LTS 或更新）＋ URP
- 目標平台：Steam（Windows / macOS）

> 已在 Unity 6.7（6000.7.0f1）實際執行：匯入與執行 0 錯誤、0 警告。

## 怎麼開

1. 安裝 [Unity Hub](https://unity.com/download)，再用 Hub 安裝 **Unity 6**。
2. Unity Hub → **New project** → 選 **Universal 3D** 範本 → 專案名稱填 `mars-diver` → Create。
3. 等 Unity 開好後關掉，把這個 repo 的 `Assets/MarsDiner` 資料夾整個複製到剛建立專案的 `Assets/` 底下。
   - 也可以在專案資料夾裡用 git 直接接上這個 repo：
     ```
     git init
     git remote add origin https://github.com/lunnn1209/123.git
     git fetch origin
     git checkout -f -b main origin/main
     ```
4. 在專案的 `Packages/manifest.json` 的 `dependencies` 加一行 `"com.unity.2d.tilemap": "1.0.0",`（2D Tilemap Editor，用來畫開放世界地圖）。
5. 重新打開專案。第一次匯入時會**自動**：
   - 把 `Resources/Art` 的像素圖設成點取樣、不壓縮；`Resources/World` 的圖設成 16 像素／格的 Sprite
   - 產生開放世界地圖 `Resources/World/WorldMap.prefab`、地圖磚與調色盤（`Assets/MarsDiner/World/`）
   - 建立 URP 材質（`Resources/Materials`）
   - 建立並打開遊戲場景 `Assets/MarsDiner/Scenes/MarsDiner.unity`
6. 按 **Play**。

如果場景沒有自動打開：選單 **Mars Diner → Play Game**（直接開始）或 **Open Scene**。像素圖看起來模糊：**Mars Diner → Reimport Art**。

## 開放世界（v0.8）

早上的農場變成可以自由走動的俯視開放世界（像星露谷），72×52 格，有四個區域：

| 區域 | 位置 | 有什麼 |
|---|---|---|
| 農場 | 西南 | 你的家（可以進去，每天早上在家裡醒來）、18×11 格農地、水箱、告示牌 |
| 赤岩殖民地 | 北邊 | 指揮中心、火星餐館、工作坊、生物實驗室、種子攤、6 塊建地（蓋好的建築會出現在這裡）、所有 NPC |
| 赤岩荒地 | 西北 | 可以採集的冰晶、火星菇、廢金屬（鐵／銅）、發光微生物，採完過 2～4 天會再長；冰池與岩塊 |
| 地底氣閘 | 東南 | 走進去按 E 出發探勘（取代原本的「出發探勘」按鈕） |

- **NPC 都站在地圖上**：頭上有「!」代表有劇情或任務要找你，走過去按 **E** 說話；沒有劇情時會閒聊。
  任務完成後要去找委託人回報才會拿到下一個任務（右上角的任務面板會寫要找誰）。
- 種子商店改成在**殖民地的種子攤**按 E 打開。
- 舊存檔可以直接讀：原本 10×6 的田會放到新農地的左下角。

### 可以進去的房子（v0.9）

v0.9.1 起建築放大成 **2.2 倍**（`WorldBuilder.HouseScale`），地圖擴大到 90×62：指揮中心、火星餐館、工作坊、生物實驗室排成一排在廣場北邊，建地在廣場中間，東南角有太陽能板、居住圓頂與探勘車。**走到門口往上走（或按 E）就會進去**，往下走出門口的地墊就出來。每天早上在**自己家裡的床邊**醒來。

| 室內 | 有什麼 |
|---|---|
| 你的家 | 床、餐桌、書架、收納箱、地毯 |
| 火星餐館 | 黑白格地板、圓桌、廚房（小鍋在這裡） |
| 指揮中心 | 控制台、牆上大螢幕（按 E 看殖民地現況：天數、資金、聲望、建設、最深紀錄）；莉亞指揮官在這裡 |
| 工作坊 | 工作台、工具架、木箱、探勘車；阿德在這裡 |
| 生物實驗室 | 實驗桌、發光的培養槽；米拉博士在這裡 |

室內房間放在地圖的右邊很遠的地方（`WorldMap` → `Interiors`），鏡頭進門後只會拍那個房間。

**新增一間可以進去的房子**：
1. 在 `Interiors` 底下複製一個 `Room_xxx`，拖到沒用到的地方（跟其他房間隔 60 格以上），改 `InteriorRoom` 的 `roomName`，用 Tile Palette 在它自己的 `Floor`／`Walls` 畫地板和牆。
2. 戶外放好建築圖片後，複製一個 `Door_xxx`（`DoorLink`）放在門口，`target` 拖成房間裡的 `Entry`。
3. 房間裡的 `Exit`（`DoorLink`）的 `target` 拖成門外的 `Outside_xxx` 點。

### 怎麼擴充世界（後期更新用）

打開地圖：選單 **Mars Diner → World → Edit World Map**（就是 `Resources/World/WorldMap.prefab`）。

| 想做的事 | 做法 |
|---|---|
| 畫地面、路、牆 | **Window → 2D → Tile Palette** 選 `MarsWorld` 調色盤，在 `Ground`（地面）、`Decor`（地面裝飾）、`Walls`（不能走，自動有碰撞）圖層上畫 |
| 擴大地圖 | 直接在 `Ground` 往外畫，鏡頭範圍會自動跟著地面的大小 |
| 新增農地 | 複製 `FarmArea` 物件拖到別處，改 `size`（場景會畫綠框） |
| 新增建築／裝飾 | 在 `Objects` 底下新增物件，加 `SpriteRenderer`（圖放 `Resources/World/Objects`）和 `BoxCollider2D`（擋路範圍） |
| 新增 NPC | 複製一個 `NPC_xxx`，改 `NpcActor` 的 `npcId`；`fromChapter` = 第幾章開始出現 |
| 新增採集點 | 複製 `Forage_xxx`，改 `itemId`（ice、fungus、microbe、iron、copper…）、數量、幾天長回來，`spotId` 要唯一 |
| 告示牌／可查看的東西 | 加 `InfoSign`，填標題和內容 |
| 新地區名稱 | 新增物件加 `AreaZone`，填名稱和範圍 |
| 新的房子／室內 | 見上面「可以進去的房子」 |
| 新的互動物件 | 寫一個繼承 `Interactable` 的元件（實作 `Prompt` 和 `Interact`），掛到物件上就能按 E 互動 |
| 新增地圖磚 | 48×48 PNG 放進 `Resources/World/Tiles`，執行 **Mars Diner → World → Rebuild Tiles and Palette**；檔名以 `cliff`、`ice`、`fence`、`wall` 開頭的會自動變成牆 |

> **Rebuild Default World** 會用程式重新產生預設地圖，**覆蓋你所有的修改**（會先跳確認）。改過地圖之後就不要再按。
> 目前 GitHub repo 沒有存 `.meta` 檔，所以你在編輯器改過的地圖不會跟著上傳。想把地圖也放進版本控制，要把整個 Unity 專案（含 `.meta`）放進 git。

## 劇情與主線（v0.7）

你是從地球派來「赤岩殖民地」的新主廚。地球議會打算關閉這個殖民地，你要用餐館和建設證明大家能自給自足，同時解開地底發光微生物的同步訊號之謎。

| 章節 | 內容 | 任務數 |
|---|---|---|
| 第一章　新主廚報到 | 第一次收成、開張營業、挖鐵礦、蓋溫室 | 4 |
| 第二章　讓殖民地活下去 | 下到 60 公尺、製冰廠、聲望 ★30、氧氣工廠 | 4 |
| 第三章　地底的訊號 | 發光微生物、下到 130 公尺、稀土結晶、精煉廠 | 4 |
| 第四章　地球來的評論家 | 餐館擴建、端出聖代與星光濃湯、聲望 ★120、通訊塔 | 5 |
| 終章　火星之心 | 下到岩床（160 公尺）、稀土結晶、火星宴會（單晚 $700） | 3 |

- 角色：莉亞指揮官、工程師阿德、米拉博士、廚房機器人小鍋、美食評論家葛雷（都有像素頭像）。
- **右上角**顯示目前任務與進度；達成時會跳出「任務完成」提示，獎勵（金錢、種子、礦物）立刻入帳。
- 開場劇情在新遊戲的第一天早上自動播放；之後的劇情都要**走去找 NPC 按 E**（v0.8 起）。空白鍵／E／Enter／滑鼠左鍵：顯示整句或下一句。
- 終章最後有**抉擇**（數字鍵 1、2 或點選），兩個結局。看完結局後遊戲會繼續，可以自由經營。
- 暫停選單會顯示目前章節與任務。
- 舊存檔可以直接讀：第一次讀取時會從開場劇情開始。

**測試用除錯選單**（只在編輯器 Play 中有效）：**Mars Diner → Debug** → Complete Current Quest（直接完成目前任務）、Add Money and Minerals、Jump to Final Quest（跳到最後一個任務看結局）。
完成任務後一樣要去找委託人回報。用過除錯功能後，如果不想影響存檔，從暫停選單回主選單即可（遊戲只在早上存檔）。

## 主選單、存檔與設定（v0.6）

- **主選單**：繼續遊戲（自動找最近的存檔）、新遊戲、讀取存檔、設定、離開遊戲。
- **存檔**：3 個存檔欄位，**每天早上到農場時自動存檔**（跟星露谷一樣，一天開始時存）。可以在讀檔畫面刪除存檔；新遊戲選到有進度的欄位會先確認是否覆蓋。
  存檔位置：`Application.persistentDataPath/save_0~2.json`（Windows 在 `%USERPROFILE%\AppData\LocalLow\<公司名>\<產品名>\`）。
- **設定**（存在 PlayerPrefs，跟存檔分開）：顯示模式、解析度、垂直同步、畫面更新率上限、光暈特效、對話文字速度、主音量（之後加音效時生效）。
  在 Unity 編輯器裡解析度與顯示模式不會改變，打包後才生效。
- **暫停選單**：遊戲中按 **ESC**。可以繼續、改設定、回主選單或離開（今天早上之後的進度不會保留）。暫停時時間與氧氣都會停住。

## 操作

| 按鍵 | 動作 |
|---|---|
| A / D 或方向鍵 | 移動 |
| W / 空白鍵 | 跳躍（火星重力低）；在空中按住＝噴射背包，耗氧 ×4 |
| 滑鼠左鍵（按住） | 採礦雷射：朝滑鼠方向挖掘、攻擊甲殼蟲 |
| E | 在居住艙氣閘門口返回基地 |
| ESC | 暫停選單 |
| 滑鼠點擊 | 晚上：按廚房按鈕烹飪、點客人出餐 |

**早上的開放世界**

| 按鍵 | 動作 |
|---|---|
| WASD／方向鍵 | 走動（可斜走） |
| E | 和附近的人事物互動：NPC 說話、種子攤、水箱補水、採集、告示牌、氣閘出發 |
| 1～7 | 切換工具：鋤頭、澆水壺、4 種種子、自動灑水器 |
| 空白鍵／滑鼠左鍵 | 對黃色框框那一格使用工具；成熟的作物用任何工具都能收成 |

鍵盤滑鼠支援新版 Input System 與舊版 Input Manager。

## 一天的循環

0. **早上的開放世界**（星露谷式）：在農場翻土 → 播種 → 澆水，當天有澆水的作物過夜才會長大，熟了就收成（進冷藏庫）。
   逛殖民地找 NPC 說話、到荒地採集，準備好就走到東南邊的氣閘出發。翻土、澆水會花體力；水壺沒水了到水箱旁補。番茄、草莓收成後會再長。自動灑水器（$40＋銅 2、鐵 1）每天早上幫上下左右 4 格澆水。
1. **白天探勘**：地形每個火星日都不同（沙塵暴）。氧氣就是生命值兼時間限制，越深越暗、頭燈越亮，深層是極寒區耗氧更快。
   冰晶和礦物用雷射挖；火星菇、發光微生物走過去撿；甲殼蟲打倒會掉甲殼肉。氧氣歸零會被救援無人機拖回，背包掉一半。
2. **探勘結算**：食材放進冷藏庫，礦物放進礦物倉庫；蓋好的溫室、製冰廠會在這時產出食材。
3. **備菜**：8 道菜裡挑最多 6 道上架，決定每道準備幾份。
4. **晚上餐館**（80 秒）：客人入座點餐 → 廚房煮（一次一道）→ 出餐台 → 點客人出餐。等越久小費越少，等太久會生氣離開、扣聲望。
5. **補給站**：升級氧氣罐、採礦雷射、採集背包；出售礦物換錢；花錢＋礦物蓋殖民地建築。蓋完全部 6 棟＝切片目標。

## 作物與新菜

| 作物 | 種子 | 成熟天數 | 收成 | 能做的菜 |
|---|---|---|---|---|
| 星麥 | $10 | 2 天 | ×2 | 星麥麵包（星麥×2，$28） |
| 火星馬鈴薯 | $15 | 3 天 | ×2 | 火星薯條（馬鈴薯×2，$32） |
| 紅土番茄 | $30 | 4 天，之後每 2 天再收 | ×1 | 番茄甲殼燉（番茄＋甲殼肉，$70） |
| 霜晶草莓 | $60 | 6 天，之後每 3 天再收 | ×2 | 霜晶草莓聖代（草莓＋冰晶，$88） |

開局送星麥種子 ×4、馬鈴薯種子 ×6。

## 礦物（越深越稀有、越硬、越值錢）

| 礦物 | 出現深度 | 硬度 | 基本售價 |
|---|---|---|---|
| 銅礦 | 淺層～中層 | 低 | $12 |
| 鐵礦 | 全部深度 | 中 | $8 |
| 鈦礦 | 中層以下 | 高（建議升級雷射） | $25 |
| 金礦 | 深層 | 高 | $40 |
| 稀土結晶（會發光） | 最深處 | 最高 | $80 |

## 殖民地建築（花錢＋礦物，蓋好永久生效，會出現在地表平原上）

| 建築 | 費用 | 效果 |
|---|---|---|
| 溫室 | $120＋鐵 4、銅 2 | 每天早上收成火星菇 ×2 |
| 製冰廠 | $150＋鐵 3、銅 4 | 每天早上產出冰晶 ×3 |
| 氧氣工廠 | $200＋鐵 5、鈦 2 | 出艙氧氣上限 +20 秒 |
| 礦石精煉廠 | $250＋銅 4、鈦 3 | 礦物售價 ×1.5 |
| 餐館擴建 | $320＋鐵 6、鈦 2、金 2 | 多一張桌子（6→8 座），小費 ×1.25 |
| 星際通訊塔 | $400＋鈦 3、金 2、稀土 2 | 客人來得更快，出餐聲望 +2 |

## 程式結構

```
Assets/MarsDiner/
  Scripts/Core/
    GameManager.cs     流程控制；建立鏡頭、太陽光、後處理（Bloom/Vignette）、EventSystem
    GameState.cs       金錢、聲望、食材、裝備等級、食譜、升級價格（平衡數值在這裡）
    Art.cs             載入像素圖、建立 URP 材質、3D 道具小工具
    SpriteQuad.cs      站在 3D 世界裡的像素立牌（2.5D 的「2D」那一半）
    Ui.cs              用程式建立 uGUI（深藍金屬面板主題）
    Keys.cs            輸入包裝（新舊 Input 都能用）
  Scripts/Dive/
    DivePhase.cs       白天探勘：地形生成、格子物理、雷射、甲殼蟲、氧氣、HUD；也當主選單背景
    TerrainChunk.cs    把 16x16 格子做成 3D 擠出網格（正面＋側壁＋凹進去的背牆）
    Blinker.cs         天線燈閃爍
  Scripts/World/
    WorldPhase.cs      早上的開放世界：俯視鏡頭（像素對齊）、玩家移動（2D 物理）、種田、按 E 互動、HUD、種子商店
    WorldMap.cs        地圖 Prefab 的根：Grid 與 Ground／Decor／Walls 三層 Tilemap
    FarmArea.cs        可以耕作的範圍
    Interactable.cs    可以按 E 互動的物件的基底
    NpcActor.cs, SeedShopCounter.cs, WaterTank.cs, AirlockGate.cs, ForageSpot.cs, InfoSign.cs, BuildingSlot.cs
    InteriorRoom.cs    室內房間（鏡頭範圍、名稱）
    DoorLink.cs        門：按 E 或走進門口就傳送到另一邊（淡出淡入）
    ColonyBoard.cs     指揮中心的殖民地現況大螢幕
    AreaZone.cs, PlayerSpawn.cs, WorldArt.cs
  Resources/World/     開放世界的圖（Tiles 地圖磚、Objects 建築物件、Chars 角色）與 WorldMap.prefab
  World/               地圖磚 Tile 資產與 MarsWorld 調色盤（編輯器自動產生）
  Scripts/Night/
    NightPhase.cs      晚上餐館：3D 房間、卡座、霓虹招牌、廚房、客人、點擊出餐
  Scripts/Screens/     結算、備菜、補給站畫面
  Scripts/Save/
    SaveSystem.cs      3 個存檔欄位（JSON），每天早上自動存檔、讀檔、刪除
    Settings.cs        玩家設定（PlayerPrefs）與設定面板
  Scripts/Menu/
    Menus.cs           主選單、存檔欄位選擇、確認視窗、ESC 暫停選單
  Scripts/Story/
    StoryData.cs       全部劇情文字：開場、5 章 20 個任務（目標、獎勵、對話）、抉擇與兩個結局
    Story.cs           主線進度、統計（出餐數、最深深度、收成數…）、任務判定與獎勵
    DialogueBox.cs     對話框（打字機效果、頭像、旁白、選項）與右上角任務面板
  Editor/
    MarsDinerSetup.cs  像素圖匯入設定、建立材質與場景、Mars Diner 選單
    WorldBuilder.cs    Mars Diner → World 選單：產生預設地圖、地圖磚與調色盤
  Resources/Art/       像素圖（Tools/gen_art.py 產生的佔位美術）
  Resources/Fonts/     俐方體 11 號（Cubic 11，SIL OFL 授權）
Tools/gen_art.py       重新產生全部佔位像素圖（需要 Pillow）
Tools/gen_world_art.py 重新產生開放世界的佔位像素圖（會覆蓋重繪版，一般不用再跑）
Tools/slice_world_sheet.py 把整張美術總表切成開放世界的個別圖（v2：slice_world_sheet_v2.py 用手動框）
Tools/gen_interior_art.py  產生室內的地板、牆壁、家具佔位圖
```

> 編輯器腳本會把 Unity 的 **Script Changes While Playing** 設成「停止 Play 後才重新編譯」，避免遊戲進行中改程式造成狀態被清空。

除了開放世界地圖（Prefab，用編輯器編輯）之外，所有場景物件都由程式建立，場景檔裡只有一個掛著 `GameManager` 的物件。

## 平衡數值在哪裡調

- 食譜、售價、升級價格、礦物售價、建築費用與效果、作物天數與種子價格、體力、水壺容量、背包容量、氧氣上限：`GameState.cs`
- 重力、跳躍、噴射、雷射距離、方塊硬度、礦脈深度與機率、地圖大小、鏡頭距離：`DivePhase.cs`
- 營業時間、烹飪時間、客人耐心與小費、餐館鏡頭角度：`NightPhase.cs`

## 開放世界美術（v0.9.1）

`Resources/World` 的圖已換成第二版重繪總表（`Tools/art_source/world_sheet_v2.png`），解析度是 **1 格 = 48 像素**，平滑縮放顯示。
這張總表的排列跟原本不同，所以改用「手動框」切圖：每張圖在總表上的位置寫在 `Tools/art_source/world_sheet_v2_boxes.json`。

- 新增圖：`hab_domes`（連通圓頂）、`dish`、`drone`、`robot_rover`、`capsule`、`generator`、`lab_device`、`lantern`，以及 6 種科幻地板磚 `floor_solar/grate/cyan/steel/orange/pipe`（指揮中心用 steel、實驗室用 cyan）。
- 總表上阿德、米拉、葛雷的兩個動畫影格不一致，所以阿德、米拉兩格用同一張；對話提示「!」（`Objects/talk_mark`）與室內家具保留原本的圖。

**之後要換美術**：
- 新總表：在 `world_sheet_v2_boxes.json` 填上每張圖的框 `[x, y, w, h]` 與 `px_per_art_pixel`（總表上 1 個原始像素 = 幾個像素），執行 `python Tools/slice_world_sheet_v2.py 總表.png 框.json`。
- 舊排列的總表仍可用 `python Tools/slice_world_sheet.py` 自動對位。
- 也可以直接替換單張 PNG（建築／角色的支點在底部中央）。

換完回 Unity 執行 **Mars Diner → World → Rebuild Tiles and Palette**；改了建築大小或位置要再執行 **Rebuild Default World**（會覆蓋手動改過的地圖）。

## 換成正式美術

`Resources/Art` 裡的圖都是程式畫的佔位像素圖，用同樣檔名與尺寸覆蓋即可。3D 道具（居住艙、卡座、桌子、廚房檯）目前是 Unity 基本幾何體，之後可換成模型。

## 授權

- 字型：俐方體 11 號（Cubic 11）by ACh-K，SIL Open Font License 1.1（見 `Resources/Fonts/LICENSE-Cubic11.txt`）
