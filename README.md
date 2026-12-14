# 火星餐館 Mars Diner — 2.5D 垂直切片 v0.4（Unity）

白天出艙探勘、晚上經營殖民地餐館的 2.5D 遊戲。玩法參考《潛水員戴夫》，舞台換到火星。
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
4. 重新打開專案。第一次匯入時會**自動**：
   - 把 `Resources/Art` 的像素圖設成點取樣、不壓縮
   - 建立 URP 材質（`Resources/Materials`）
   - 建立並打開遊戲場景 `Assets/MarsDiner/Scenes/MarsDiner.unity`
5. 按 **Play**。

如果場景沒有自動打開：選單 **Mars Diner → Play Game**（直接開始）或 **Open Scene**。像素圖看起來模糊：**Mars Diner → Reimport Art**。

## 操作

| 按鍵 | 動作 |
|---|---|
| A / D 或方向鍵 | 移動 |
| W / 空白鍵 | 跳躍（火星重力低）；在空中按住＝噴射背包，耗氧 ×4 |
| 滑鼠左鍵（按住） | 採礦雷射：朝滑鼠方向挖掘、攻擊甲殼蟲 |
| E | 在居住艙氣閘門口返回基地 |
| 滑鼠點擊 | 晚上：按廚房按鈕烹飪、點客人出餐 |

鍵盤滑鼠支援新版 Input System 與舊版 Input Manager。

## 一天的循環

1. **白天探勘**：地形每個火星日都不同（沙塵暴）。氧氣就是生命值兼時間限制，越深越暗、頭燈越亮，深層是極寒區耗氧更快。
   冰晶和礦物用雷射挖；火星菇、發光微生物走過去撿；甲殼蟲打倒會掉甲殼肉。氧氣歸零會被救援無人機拖回，背包掉一半。
2. **探勘結算**：食材放進冷藏庫，礦物放進礦物倉庫；蓋好的溫室、製冰廠會在這時產出食材。
3. **備菜**：決定今晚每道菜準備幾份。
4. **晚上餐館**（80 秒）：客人入座點餐 → 廚房煮（一次一道）→ 出餐台 → 點客人出餐。等越久小費越少，等太久會生氣離開、扣聲望。
5. **補給站**：升級氧氣罐、採礦雷射、採集背包；出售礦物換錢；花錢＋礦物蓋殖民地建築。蓋完全部 6 棟＝切片目標。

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
    DivePhase.cs       白天探勘：地形生成、格子物理、雷射、甲殼蟲、氧氣、HUD；也當標題畫面背景
    TerrainChunk.cs    把 16x16 格子做成 3D 擠出網格（正面＋側壁＋凹進去的背牆）
    Blinker.cs         天線燈閃爍
  Scripts/Night/
    NightPhase.cs      晚上餐館：3D 房間、卡座、霓虹招牌、廚房、客人、點擊出餐
  Scripts/Screens/     結算、備菜、補給站畫面
  Editor/
    MarsDinerSetup.cs  像素圖匯入設定、建立材質與場景、Mars Diner 選單
  Resources/Art/       像素圖（Tools/gen_art.py 產生的佔位美術）
  Resources/Fonts/     俐方體 11 號（Cubic 11，SIL OFL 授權）
Tools/gen_art.py       重新產生全部佔位像素圖（需要 Pillow）
```

所有場景物件都由程式建立，場景檔裡只有一個掛著 `GameManager` 的物件，方便之後替換美術與調整。

## 平衡數值在哪裡調

- 食譜、售價、升級價格、礦物售價、建築費用與效果、背包容量、氧氣上限：`GameState.cs`
- 重力、跳躍、噴射、雷射距離、方塊硬度、礦脈深度與機率、地圖大小、鏡頭距離：`DivePhase.cs`
- 營業時間、烹飪時間、客人耐心與小費、餐館鏡頭角度：`NightPhase.cs`

## 換成正式美術

`Resources/Art` 裡的圖都是程式畫的佔位像素圖，用同樣檔名與尺寸覆蓋即可。3D 道具（居住艙、卡座、桌子、廚房檯）目前是 Unity 基本幾何體，之後可換成模型。

## 授權

- 字型：俐方體 11 號（Cubic 11）by ACh-K，SIL Open Font License 1.1（見 `Resources/Fonts/LICENSE-Cubic11.txt`）
