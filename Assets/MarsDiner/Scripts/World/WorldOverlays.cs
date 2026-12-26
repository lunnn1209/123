using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// 白天的兩個全螢幕面板（v0.26）：
    /// M＝殖民地全圖（地點、你在哪、居民在哪、任務目標），I＝背包／倉庫一覽。
    /// 打開時角色不能動；再按一次同一個鍵或 Esc 關閉。
    /// </summary>
    public class WorldOverlays : MonoBehaviour
    {
        public WorldMap map;
        public Transform player;
        public Transform canvas;

        GameObject panel;
        string mode = "";
        RectTransform playerDot;
        readonly List<KeyValuePair<Transform, RectTransform>> folkDots = new List<KeyValuePair<Transform, RectTransform>>();
        Vector2 mapMin, mapSize;
        float scale;
        float blink;

        public bool Open { get { return panel != null; } }

        // 地圖上的地點：物件名稱（找得到就用實際位置）＋顯示名稱
        static readonly string[][] Places =
        {
            new[] { "House_home", "著陸艙（你家）" }, new[] { "House_diner", "火星餐館" }, new[] { "House_command", "指揮中心" },
            new[] { "House_lab", "生物實驗室" }, new[] { "House_workshop", "工作坊" }, new[] { "House_greenhouse_a", "水耕溫室" },
            new[] { "House_greenhouse_b", "生態圓頂" }, new[] { "House_farm", "溫室農場" }, new[] { "SeedStall", "種子攤" }, new[] { "House_supply", "補給站" },
            new[] { "WaterTank", "水塔" }, new[] { "RoverShuttle", "接駁探測車" }, new[] { "Airlock", "探勘氣閘" },
            new[] { "WildSign", "荒地入口" }, new[] { "VillagePassage", "咕嚕的密道" }, new[] { "Dorm_1", "宿舍 A" }, new[] { "Dorm_2", "宿舍 B" }, new[] { "Dorm_3", "宿舍 C" },
        };

        // 區塊（格子座標）：x0, y0, x1, y1, 顏色
        static readonly object[][] Blocks =
        {
            new object[] { 25, 23, 77, 63, "#5a5048" },  // 殖民地圍牆內
            new object[] { 25, 54, 60, 62, "#7a7a86" },  // 北區
            new object[] { 25, 49, 32, 53, "#7a7a86" },  // 工坊
            new object[] { 25, 34, 34, 44, "#6f6f7a" },  // 工業區
            new object[] { 38, 34, 51, 50, "#8a6a5a" },  // 餐館
            new object[] { 55, 31, 76, 50, "#7a7a86" },  // 東區：水耕溫室、生態圓頂（農場搬到東門外）
            new object[] { 64, 51, 76, 62, "#7a7a86" },
            new object[] { 78, 37, 86, 40, "#5a5048" },  // 往溫室農場的小路
            new object[] { 25, 24, 28, 30, "#6f6f7a" },  // 倉庫
            new object[] { 33, 24, 50, 30, "#6f6f7a" },
            new object[] { 3, 25, 22, 58, "#8a4a30" },   // 荒地
        };

        void Update()
        {
            if (panel != null && Time.frameCount != openedFrame)
            {
                if (Keys.EscPressed || (mode == "map" && Keys.MapPressed) || (mode == "inv" && Keys.InvPressed)) { Close(); return; }
                if (mode == "map" && Keys.InvPressed) { Close(); Show("inv"); return; }
                if (mode == "inv" && Keys.MapPressed) { Close(); Show("map"); return; }
                if (mode == "map") UpdateDots();
                return;
            }
        }

        public void Toggle(string m)
        {
            if (panel != null) { bool same = mode == m; Close(); if (same) return; }
            Show(m);
        }

        public void Close()
        {
            if (panel != null) Destroy(panel);
            panel = null;
            mode = "";
            folkDots.Clear();
        }

        int openedFrame = -1;

        void Show(string m)
        {
            openedFrame = Time.frameCount; // 同一幀按下的鍵不要馬上又把它關掉
            mode = m;
            // 自己一個畫布、排在最上層，蓋過任務框和資訊欄
            var cv = Ui.MakeCanvas(transform, 40);
            panel = cv.gameObject;
            var bg = Ui.Image(cv.transform, "ui_white", new Color(0, 0, 0, 0.6f));
            Ui.Stretch(bg.rectTransform);
            bg.transform.SetParent(cv.transform, false);
            if (m == "map") BuildMap(); else BuildInventory();
        }

        // ================================================================ 全圖
        Vector2 ToUi(Vector2 world)
        {
            return new Vector2((world.x - mapMin.x) * scale, (world.y - mapMin.y) * scale);
        }

        void BuildMap()
        {
            var b = map.WorldBounds();
            mapMin = b.min;
            mapSize = b.size;
            scale = Mathf.Min(1000f / mapSize.x, 470f / mapSize.y);
            var frame = Ui.Image(panel.transform, "ui_panel");
            var fr = frame.rectTransform;
            fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 0.5f);
            fr.sizeDelta = new Vector2(mapSize.x * scale + 40, mapSize.y * scale + 96);
            fr.anchoredPosition = Vector2.zero;

            var title = Ui.Label(frame.transform, "殖民地全圖　<size=16>" + Ui.Key("M") + " 關閉｜" + Ui.Key("I") + " 背包</size>", 24, Ui.Yellow, false);
            var trt = title.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1);
            trt.pivot = new Vector2(0.5f, 1);
            trt.anchoredPosition = new Vector2(0, -12);
            trt.sizeDelta = new Vector2(fr.sizeDelta.x - 40, 36);

            var area = Ui.Rect(frame.transform, "area");
            area.anchorMin = area.anchorMax = new Vector2(0.5f, 0);
            area.pivot = new Vector2(0.5f, 0);
            area.sizeDelta = new Vector2(mapSize.x * scale, mapSize.y * scale);
            area.anchoredPosition = new Vector2(0, 20);
            var sand = area.gameObject.AddComponent<Image>();
            sand.color = GameState.Hex("#b4643c");

            foreach (var bk in Blocks)
            {
                var p0 = (Vector2)map.grid.CellToWorld(new Vector3Int((int)bk[0], (int)bk[1], 0));
                var p1 = (Vector2)map.grid.CellToWorld(new Vector3Int((int)bk[2] + 1, (int)bk[3] + 1, 0));
                Box(area, ToUi(p0), ToUi(p1) - ToUi(p0), GameState.Hex((string)bk[4]));
            }

            var objs = map.GetComponentsInChildren<Transform>(true);
            foreach (var pl in Places)
            {
                var t = objs.FirstOrDefault(o => o.name == pl[0]);
                if (t == null) continue;
                var u = ToUi(t.position);
                bool built = t.gameObject.activeInHierarchy; // v0.36：還沒蓋好的建築標成灰色「建地」
                if (!built && !Colony.Legacy)
                {
                    // 之後章節才開放的建地先不標，地圖才不會擠成一團
                    var def = GameState.Buildings.FirstOrDefault(bd => bd.House == pl[0]);
                    if (def != null && def.Chapter > Story.Chapter) continue;
                }
                var col = built ? Color.white : new Color(0.6f, 0.62f, 0.7f);
                Dot(area, u, 10, col);
                // 靠太近的幾個地點，名字改標在點的下面，免得疊在一起
                Vector2 off;
                if (!LabelOffsets.TryGetValue(pl[0], out off)) off = new Vector2(0, 8);
                Tag(area, u + off, built ? pl[1] : pl[1] + "（建地）", 15, col);
            }

            // 任務目標（指引用的地點名稱）
            var goal = QuestGuide.TargetObject();
            if (goal != null)
            {
                var t = objs.FirstOrDefault(o => o.name == goal);
                if (t != null)
                {
                    var u = ToUi(t.position);
                    Dot(area, u, 18, Ui.Yellow);
                    Tag(area, u + new Vector2(0, -26), "★ 任務目標", 15, Ui.Yellow);
                }
            }

            // v0.69：地表任務、隨機事件要去的地方
            if (WorldPhase.Current != null)
                foreach (var s in WorldPhase.Current.FieldSpots)
                {
                    var c = s.IsQuest ? Ui.Yellow : GameState.Hex("#ff9ad0");
                    var u = ToUi(s.transform.position);
                    Dot(area, u, 13, c);
                    Tag(area, u + new Vector2(0, 8), s.MapLabel, 14, c);
                }

            foreach (var f in map.GetComponentsInChildren<Townsfolk>())
            {
                var d = Dot(area, ToUi(f.transform.position), 8, GameState.Hex("#4fe3ff"));
                folkDots.Add(new KeyValuePair<Transform, RectTransform>(f.transform, d));
                var def = TownsfolkData.Get(f.townId);
                if (def != null) Tag(d, new Vector2(0, -16), def.Name, 12, GameState.Hex("#9feeff"), true);
            }

            playerDot = Dot(area, ToUi(player.position), 14, GameState.Hex("#ffd24a"));
            Tag(playerDot, new Vector2(0, 10), "你", 16, GameState.Hex("#ffd24a"), true);

            var legend = Ui.Label(frame.transform, "<color=#ffd24a>●</color> 你　<color=#4fe3ff>●</color> 居民　● 地點　<color=#ffd24a>★</color> 任務目標　<color=#ff9ad0>●</color> 今日事件", 14, null, false);
            var lrt = legend.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0, 0);
            lrt.pivot = new Vector2(0, 0);
            lrt.anchoredPosition = new Vector2(24, 24);
            lrt.sizeDelta = new Vector2(500, 24);
        }

        void UpdateDots()
        {
            blink += Time.unscaledDeltaTime;
            if (playerDot != null)
            {
                playerDot.anchoredPosition = ToUi(player.position);
                playerDot.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(blink * 6f));
            }
            foreach (var kv in folkDots)
                if (kv.Key != null) kv.Value.anchoredPosition = ToUi(kv.Key.position);
        }

        static void Box(RectTransform parent, Vector2 pos, Vector2 size, Color c)
        {
            var r = Ui.Rect(parent, "block");
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = Vector2.zero;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            r.gameObject.AddComponent<Image>().color = c;
        }

        static RectTransform Dot(RectTransform parent, Vector2 pos, float size, Color c)
        {
            var r = Ui.Rect(parent, "dot");
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(size, size);
            var img = r.gameObject.AddComponent<Image>();
            img.color = c;
            return r;
        }

        static void Tag(RectTransform parent, Vector2 pos, string text, int size, Color c, bool local = false)
        {
            var l = Ui.Label(parent, text, size, c, false, TextAnchor.LowerCenter);
            var r = l.rectTransform;
            if (local) { r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); }
            else { r.anchorMin = r.anchorMax = Vector2.zero; }
            r.pivot = new Vector2(0.5f, 0);
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(160, size + 6);
            var o = l.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0, 0, 0, 0.8f);
        }

        // ================================================================ 背包／倉庫
        // ================================================================ 背包（v0.35 改成格子＋分類＋說明）

        static readonly string[] InvTabs = { "全部", "食材", "作物", "礦物", "種子", "道具" };
        int invTab;
        string invSel;
        Transform invGrid;
        Text invDetail;
        readonly List<Image> invTabBg = new List<Image>();

        struct InvItem { public string Id, Name, Icon, Cat; public int Count; public Color Color; }

        static readonly string[] FoodIds = { "ice", "fungus", "microbe", "meat", "pepper", "pearl", "sundried", "jam", "pickle", "loin", "claw", "jellyfin", "frogleg", "lizardtail", "eel", "redcarp", "trout", "koi", "icefin", "shrimp", "cod", "marsegg", "marsmilk", "glowsilk", "scraps", "lakeprawn", "crystalherb", "volcsalt", "canyonfig", "corehoney" };
        static readonly string[] CropIds = { "potato", "wheat", "tomato", "strawberry", "iceberry" };
        static readonly string[] OreIds = { "iron", "copper", "titanium", "gold", "rare" };

        /// <summary>靠太近的地點，名字往旁邊或下面挪（預設在點的正上方）。</summary>
        static readonly Dictionary<string, Vector2> LabelOffsets = new Dictionary<string, Vector2>
        {
            { "Dorm_1", new Vector2(-34, 8) },
            { "VillagePassage", new Vector2(-62, -10) }, // v0.67：放左邊，不要跟「荒地入口」疊在一起
            { "Dorm_2", new Vector2(38, 8) },
            { "Dorm_3", new Vector2(-34, -26) },
            { "House_supply", new Vector2(-44, 8) },
            { "House_lab", new Vector2(0, -26) },
            { "House_workshop", new Vector2(0, -26) },
        };

        static readonly Dictionary<string, string> ItemInfo = new Dictionary<string, string>
        {
            { "ice", "冰晶：地底冰窟層、殖民地製冰廠都拿得到。做湯、甜點會用到。" },
            { "fungus", "火星菇：菌洞層和荒地採得到。燉菜、燉飯的主角。" },
            { "microbe", "發光微生物：地底會發光的小東西，靠近就撿起來。做沙拉、湯。" },
            { "meat", "甲殼肉：打倒地底的甲殼蟲掉的。燒烤、火鍋必備。" },
            { "pepper", "熔岩辣椒：只在熔岩層找得到，讓料理變辣。" },
            { "pearl", "深淵珍珠：深淵層的稀有食材，做最高級的料理。" },
            { "potato", "火星馬鈴薯：溫室農場種的，3 天成熟。薯泥、薯條。" },
            { "wheat", "星麥：溫室農場種的，2 天成熟。麵包、拉麵。" },
            { "tomato", "紅土番茄：溫室農場種的，4 天成熟，之後每 2 天能再收。" },
            { "strawberry", "霜晶草莓：溫室農場種的，可以一直收成。做甜點。" },
            { "iceberry", "冰莓：一萬年前的種子種出來的，3 天成熟，之後每 2 天能再收。做冰莓雪酪。" },
            { "iron", "鐵礦：紅土層最常見。蓋建築、升級裝備，也能在補給站賣錢。" },
            { "copper", "銅礦：紅土層到冰窟層。蓋建築、升級裝備。" },
            { "titanium", "鈦礦：冰窟層以下，鑽頭 Lv2 才挖得動。" },
            { "gold", "金礦：菌洞層以下，鑽頭 Lv3 才挖得動，很值錢。" },
            { "rare", "稀土結晶：熔岩層和深淵層，最高級的礦物。" },
            { "beacon", "返回信標：在地底按 R 馬上回基地。補給站有賣。" },
            { "torch", "火把：地底很暗，按滑鼠右鍵或 F 插火把照明，再按一次收回。補給站有賣。" },
            { "sprinkler", "自動灑水器：放在田裡，每天早上幫上下左右 4 格澆水。種子攤可以做。" },
            { "sundried", "番茄乾：溫室農場的烘乾機做的（番茄×2 → 1 個），一定是極品★。" },
            { "jam", "草莓果醬：溫室農場的果醬鍋做的（草莓×2 → 1 個），一定是極品★。" },
            { "pickle", "醃火星菇：溫室農場的醃漬桶做的（火星菇×3 → 2 個），一定是極品★。" },
            { "loin", "沙鼠里肌：紅沙鼠、火花鼠身上的嫩肉，要用電擊網活捉。做沙鼠香草串。" },
            { "claw", "岩蟹鉗：岩殼蟹、炭甲蟹的大鉗子。做岩蟹焗烤。" },
            { "jellyfin", "水母絲：冰晶水母的觸手，冰冰脆脆。做冰晶水母涼拌。" },
            { "frogleg", "菇蛙腿：菇菇蛙的後腿，很有嚼勁。做酥炸菇蛙腿。" },
            { "lizardtail", "蠑螈尾：熔岩蠑螈的尾巴，帶著辣味。做熔岩蠑螈燒。" },
            { "eel", "深淵鰻肉：深淵鰻的肉，油脂豐富。做深淵鰻魚飯。" },
            { "redcarp", "紅鱗鯉：溫室池塘最常見的魚。做辣烤紅鱗鯉。" },
            { "trout", "溫室鱒：在溫室池塘游得很快。做鱒魚星麥燒。" },
            { "koi", "金鱗錦鯉：溫室池塘很稀有的金色鯉魚。做金鱗錦鯉刺身。" },
            { "icefin", "冰鰭魚：荒地冰池裡耐寒的魚。做冰鰭生魚片。" },
            { "shrimp", "霜蝦：躲在冰池底下的小蝦。做霜蝦番茄湯。" },
            { "cod", "晶鱈：冰池深處很稀有的透明鱈魚。做晶鱈雪花鍋。" },
            { "marsegg", "甲殼蟲蛋：牧場的火星甲殼蟲每天生的蛋。做歐姆蛋、蛋奶鬆餅。" },
            { "marsmilk", "沙鼠奶：牧場的紅沙鼠、霜跳兔擠的奶。做奶布丁、蛋奶鬆餅。" },
            { "scraps", "廚餘：晚上營業剩下的邊角料。拿去地底生態艙餵生物，牠們最愛吃。" },
            { "glowsilk", "螢光絲：牧場的螢光蛾吐的絲，會微微發光。做螢光絲棉花糖。" },
            { "lakeprawn", "冰湖晶蝦：北極冰下湖的岩縫裡撿的，殼是半透明的冰晶。做晶蝦冰湖麵。" },
            { "crystalherb", "晶語香草：晶語族神殿裡長的香草，聞起來像薄荷加一點點雷雨。做晶語香草烤餅。" },
            { "volcsalt", "火山鹽：奧林帕斯熔岩管壁上結的鹽，帶一點煙燻味。做火山鹽烤甲殼。" },
            { "canyonfig", "峽谷沙棗：水手谷的岩縫裡長的小果子，甜得像蜜。做沙棗蜜糕。" },
            { "corehoney", "地心晶蜜：地心洞窟的結晶滲出來的蜜，會隨著心跳微微發光。做「兩顆星球的餐桌」。" },
            { "net", "電擊網：地底按 Q 朝滑鼠方向丟，活捉甲殼蟲＝2 塊極品甲殼肉。補給站有賣。" },
        };

        public static string IconOf(string id)
        {
            if (id.StartsWith("seed:")) return "seed_" + id.Substring(5);
            switch (id)
            {
                case "meat": return "meat";
                case "ice": return "crystal";
                case "beacon": return "upg_tank";
                case "torch": return "item_torch";
                case "net": return "item_net";
                case "sprinkler": return "tool_sprinkler";
            }
            if (CropIds.Contains(id)) return "fruit_" + id; // v0.79：背包裡看到的是果實，不是整株
            var it = GameState.Items.FirstOrDefault(x => x.Id == id);
            if (it != null && !string.IsNullOrEmpty(it.Icon)) return it.Icon;
            return id;
        }

        List<InvItem> InvItems()
        {
            var list = new List<InvItem>();
            foreach (var id in FoodIds) list.Add(Make(id, "食材", GameState.Storage.ContainsKey(id) ? GameState.Storage[id] : 0));
            foreach (var id in CropIds) list.Add(Make(id, "作物", GameState.Storage.ContainsKey(id) ? GameState.Storage[id] : 0));
            foreach (var id in OreIds) list.Add(Make(id, "礦物", GameState.Minerals.ContainsKey(id) ? GameState.Minerals[id] : 0));
            foreach (var c in GameState.Crops)
                list.Add(new InvItem { Id = "seed:" + c.Id, Name = c.SeedName, Icon = "seed_" + c.Id, Cat = "種子", Count = GameState.Seeds[c.Id], Color = GameState.Item(c.Id).Color });
            list.Add(new InvItem { Id = "beacon", Name = "返回信標", Icon = IconOf("beacon"), Cat = "道具", Count = GameState.Beacons, Color = Ui.Cyan });
            list.Add(new InvItem { Id = "torch", Name = "火把", Icon = IconOf("torch"), Cat = "道具", Count = GameState.Torches, Color = GameState.Hex("#ffb35a") });
            list.Add(new InvItem { Id = "net", Name = "電擊網", Icon = IconOf("net"), Cat = "道具", Count = Kitchen.Nets, Color = Ui.Cyan });
            list.Add(new InvItem { Id = "sprinkler", Name = "自動灑水器", Icon = IconOf("sprinkler"), Cat = "道具", Count = GameState.Sprinklers, Color = Ui.Cyan });
            return list;
        }

        static InvItem Make(string id, string cat, int n)
        {
            var it = GameState.Item(id);
            return new InvItem { Id = id, Name = it.Name, Icon = IconOf(id), Cat = cat, Count = n, Color = it.Color };
        }

        void BuildInventory()
        {
            var v = Ui.Panel(panel.transform, 900, "ui_panel", 20, 8);
            Ui.Place((RectTransform)v.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 100));
            Ui.Header(v.transform, "背包與倉庫　<size=16>" + Ui.Key("I") + " 關閉｜" + Ui.Key("M") + " 地圖</size>", 26);
            Ui.Label(v.transform, "資金 " + Ui.Y("$" + GameState.Money) + "　評價 " + Ui.Y(GameState.StarText) +
                     "　體力 " + GameState.Energy + "/" + GameState.MaxEnergy + "　水壺 " + GameState.Water + "/" + GameState.MaxWater, 18);

            // 分類按鈕
            var tabs = Ui.Row(v.transform, 6, true);
            invTabBg.Clear();
            for (int i = 0; i < InvTabs.Length; i++)
            {
                int k = i;
                var b = Ui.Button(tabs.transform, InvTabs[i], () => { invTab = k; RefreshInventory(); }, 18);
                Ui.Size(b, -1, 38);
                invTabBg.Add(b.GetComponent<Image>());
            }

            // 格子
            var gridGo = new GameObject("Grid", typeof(RectTransform));
            gridGo.transform.SetParent(v.transform, false);
            var g = gridGo.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(92, 92);
            g.spacing = new Vector2(8, 8);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 9;
            var fit = gridGo.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            invGrid = gridGo.transform;

            // 說明
            var d = Ui.Panel(v.transform, 860, "ui_btn", 12, 4);
            invDetail = Ui.Label(d.transform, "", 18);

            Ui.Label(v.transform, Ui.C("■ 進行中") + "　居民委託：" + SideContent.ActiveRequestsText() +
                     (SideContent.OrdersActive && !SideContent.OrderDone ? "\n本週訂單（剩 " + SideContent.DaysLeftInWeek + " 天）：" + SideContent.OrderText() : ""), 16);
            RefreshInventory();
        }

        void RefreshInventory()
        {
            for (int i = 0; i < invTabBg.Count; i++) invTabBg[i].sprite = Art.UiSprite(i == invTab ? "ui_header" : "ui_btn");
            foreach (Transform c in invGrid) Destroy(c.gameObject);
            var items = InvItems().Where(x => invTab == 0 ? x.Count > 0 || x.Cat == "道具" : x.Cat == InvTabs[invTab]).ToList();
            if (items.Count > 0 && (invSel == null || !items.Any(x => x.Id == invSel))) invSel = items[0].Id;
            foreach (var it in items)
            {
                var item = it;
                var cell = Ui.Image(invGrid, item.Id == invSel ? "ui_header" : "ui_btn");
                var btn = cell.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => { invSel = item.Id; RefreshInventory(); });
                var icon = Ui.Image(cell.transform, item.Icon, null, false);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                if (item.Count <= 0) icon.color = new Color(1, 1, 1, 0.3f);
                Ui.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(54, 54));
                var n = Ui.Label(cell.transform, item.Count.ToString(), 18, item.Count > 0 ? Color.white : new Color(0.55f, 0.58f, 0.66f), false, TextAnchor.LowerRight);
                Ui.Outline(n, new Color(0.05f, 0.06f, 0.1f), 2);
                Ui.Place(n.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-6, 2), new Vector2(70, 24));
                n.raycastTarget = false;
            }
            var sel = items.FirstOrDefault(x => x.Id == invSel);
            if (sel.Id == null) { invDetail.text = "<color=#8a93a8>這一類還沒有東西。</color>"; return; }
            string info;
            string key = sel.Id.StartsWith("seed:") ? sel.Id.Substring(5) : sel.Id;
            if (sel.Id.StartsWith("seed:"))
            {
                var c = GameState.Crop(key);
                info = sel.Name + "：種在溫室農場翻好的土上，" + c.Days + " 天成熟、一次收 " + c.Yield + " 個" + (c.Regrow > 0 ? "，之後每 " + c.Regrow + " 天能再收" : "") +
                       "。" + (SideContent.InSeason(key) ? "" : "<color=#ff8a7a>（現在不是當季）</color>") + "種子攤有賣。";
            }
            else ItemInfo.TryGetValue(sel.Id, out info);
            string uses = "";
            var it2 = GameState.Items.FirstOrDefault(x => x.Id == key);
            if (it2 != null)
            {
                var rs = GameState.Recipes.Where(r => r.Needs.ContainsKey(key)).Select(r => r.Name).Take(5).ToArray();
                if (rs.Length > 0) uses = "\n<color=#8a93a8>會用到它的料理：</color>" + string.Join("、", rs);
                if (it2.Price > 0) uses += "\n<color=#8a93a8>補給站收購價：</color>" + Ui.Y("$" + it2.Price) + " / 個";
            }
            int prime = GameState.FoodIds.Contains(key) ? Kitchen.Prime(key) : 0;
            invDetail.text = Ui.Y(sel.Name) + "　×" + sel.Count + (prime > 0 ? "　" + Ui.Y("（其中★極品 " + prime + "）") : "") + "　<color=#8a93a8>" + sel.Cat + "</color>\n" + (info ?? "") + uses;
        }
    }
}
