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
            DropMapCam();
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
            scale = Mathf.Min(1180f / mapSize.x, 570f / mapSize.y); // v0.81：放大到幾乎整個畫面
            var frame = Ui.Image(panel.transform, "ui_panel");
            var fr = frame.rectTransform;
            fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 0.5f);
            fr.sizeDelta = new Vector2(mapSize.x * scale + 40, mapSize.y * scale + 96);
            fr.anchoredPosition = Vector2.zero;
            Ui.Fit(frame, true); // 介面放大或視窗太扁時縮到放得下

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
            // v0.81：真的把殖民地拍下來當地圖，不是色塊
            var shot = Ui.Rect(area, "photo");
            Ui.Stretch(shot);
            shot.gameObject.AddComponent<RawImage>().texture = MapCam(b);
            taken.Clear();

            var objs = map.GetComponentsInChildren<Transform>(true);
            // 先放最重要的名字（任務目標、今天的事件），再放地點、居民；放不下的居民只留一個點
            var selfAt = PlayerSpot(objs);
            var self = ToUi(selfAt);
            taken.Add(new Rect(self.x - 16, self.y - 10, 32, 40));
            var goal = QuestGuide.TargetObject();
            Transform goalT = goal != null ? objs.FirstOrDefault(o => o.name == goal) : null;
            string goalName = null;
            if (goalT != null)
            {
                foreach (var pl in Places)
                {
                    var pt = objs.FirstOrDefault(o => o.name == pl[0]);
                    if (pt != null && Vector2.Distance(pt.position, goalT.position) < 3f) { goalName = pl[1]; break; }
                }
                var u = ToUi(goalT.position);
                Dot(area, u, 18, Ui.Yellow);
                Name(area, u, "★ " + (goalName ?? "任務目標"), 17, Ui.Yellow, true);
            }
            // v0.69：地表任務、隨機事件要去的地方
            if (WorldPhase.Current != null)
                foreach (var s in WorldPhase.Current.FieldSpots)
                {
                    var c = s.IsQuest ? Ui.Yellow : GameState.Hex("#ff9ad0");
                    var u = ToUi(s.transform.position);
                    Dot(area, u, 13, c);
                    Name(area, u, s.MapLabel, 15, c, true);
                }
            foreach (var pl in Places)
            {
                if (pl[1] == goalName) continue;
                var t = objs.FirstOrDefault(o => o.name == pl[0]);
                if (t == null) continue;
                bool built = t.gameObject.activeInHierarchy; // v0.36：還沒蓋好的建築標成灰色「建地」
                if (!built && !Colony.Legacy)
                {
                    // 之後章節才開放的建地先不標，地圖才不會擠成一團
                    var def = GameState.Buildings.FirstOrDefault(bd => bd.House == pl[0]);
                    if (def != null && def.Chapter > Story.Chapter) continue;
                }
                var col = built ? Color.white : new Color(0.72f, 0.75f, 0.84f);
                var u = ToUi(t.position);
                Dot(area, u, 9, col);
                Name(area, u, built ? pl[1] : pl[1] + "（建地）", 15, col, true);
            }
            foreach (var f in map.GetComponentsInChildren<Townsfolk>())
            {
                var u = ToUi(f.transform.position);
                if (u.x < 0 || u.y < 0 || u.x > mapSize.x * scale || u.y > mapSize.y * scale) continue; // 在室內
                var d = Dot(area, u, 8, GameState.Hex("#4fe3ff"));
                folkDots.Add(new KeyValuePair<Transform, RectTransform>(f.transform, d));
                var def = TownsfolkData.Get(f.townId);
                if (def != null) Name(area, u, def.Name, 13, GameState.Hex("#9feeff"), false, d);
            }

            playerDot = Dot(area, self, 14, GameState.Hex("#ffd24a"));
            Tag(playerDot, new Vector2(0, 10), "你", 16, GameState.Hex("#ffd24a"), true);

            var legend = Ui.Label(frame.transform, "<color=#ffd24a>●</color> 你　<color=#4fe3ff>●</color> 居民　● 地點　<color=#ffd24a>★</color> 任務目標　<color=#ff9ad0>●</color> 今日事件", 14, null, false);
            var lrt = legend.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0, 0);
            lrt.pivot = new Vector2(0, 0);
            lrt.anchoredPosition = new Vector2(24, 24);
            lrt.sizeDelta = new Vector2(500, 24);
        }

        /// <summary>在室內時，把「你」標在那棟房子上。</summary>
        Vector2 PlayerSpot(Transform[] objs)
        {
            var room = map.GetComponentsInChildren<InteriorRoom>(true).FirstOrDefault(r => r.Contains(player.position));
            if (room == null) return player.position;
            var house = objs.FirstOrDefault(o => o.name == room.name.Replace("Room_", "House_"));
            return house != null ? (Vector2)house.position + new Vector2(0, 1f) : (Vector2)player.position;
        }

        void UpdateDots()
        {
            blink += Time.unscaledDeltaTime;
            if (playerDot != null)
            {
                                playerDot.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(blink * 6f));
            }
            foreach (var kv in folkDots)
                if (kv.Key != null) kv.Value.anchoredPosition = ToUi(kv.Key.position);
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

        // ---- v0.81：地圖照片和不重疊的名字
        Camera mapCam;
        RenderTexture mapTex;
        readonly List<Rect> taken = new List<Rect>();

        Texture MapCam(Bounds b)
        {
            float k = Mathf.Max(1f, Screen.height / 720f) * scale;
            mapTex = new RenderTexture(Mathf.RoundToInt(b.size.x * k), Mathf.RoundToInt(b.size.y * k), 16);
            mapTex.filterMode = FilterMode.Bilinear;
            var go = new GameObject("MapCam");
            go.transform.SetParent(transform, false);
            mapCam = go.AddComponent<Camera>();
            mapCam.orthographic = true;
            mapCam.orthographicSize = b.size.y / 2f;
            mapCam.aspect = b.size.x / b.size.y;
            mapCam.transform.position = new Vector3(b.center.x, b.center.y, -10f);
            mapCam.clearFlags = CameraClearFlags.SolidColor;
            mapCam.backgroundColor = GameState.Hex("#b4643c");
            mapCam.targetTexture = mapTex;
            return mapTex;
        }

        void DropMapCam()
        {
            if (mapCam != null) { mapCam.targetTexture = null; Destroy(mapCam.gameObject); }
            if (mapTex != null) { mapTex.Release(); Destroy(mapTex); }
            mapCam = null; mapTex = null;
        }

        void OnDestroy() { DropMapCam(); }

        static float TextW(string s, int size) { float w = 0; foreach (var c in s) w += c < 256 ? 0.55f : 1f; return w * size; }

        /// <summary>在點的上、下、左、右找一個不會疊到別人的位置放名字。must＝放不下也要放（挑重疊最少的）。</summary>
        void Name(RectTransform area, Vector2 u, string text, int size, Color c, bool must, RectTransform follow = null)
        {
            float w = TextW(text, size) + 10, h = size + 6, W = mapSize.x * scale, H = mapSize.y * scale;
            var tries = new[]
            {
                new Vector2(-w / 2, 7), new Vector2(-w / 2, -7 - h), new Vector2(9, -h / 2), new Vector2(-9 - w, -h / 2),
                new Vector2(4, 9), new Vector2(-4 - w, 9), new Vector2(4, -9 - h), new Vector2(-4 - w, -9 - h),
                new Vector2(-w / 2, 9 + h), new Vector2(-w / 2, -9 - h * 2), new Vector2(-w / 2, 11 + h * 2), new Vector2(-w / 2, -11 - h * 3),
            };
            float best = float.MaxValue; Rect at = new Rect();
            foreach (var o in tries)
            {
                var r = new Rect(Mathf.Clamp(u.x + o.x, 0, W - w), Mathf.Clamp(u.y + o.y, 0, H - h), w, h);
                float hit = 0;
                foreach (var q in taken)
                    hit += Mathf.Max(0, Mathf.Min(r.xMax, q.xMax) - Mathf.Max(r.xMin, q.xMin)) * Mathf.Max(0, Mathf.Min(r.yMax, q.yMax) - Mathf.Max(r.yMin, q.yMin));
                if (hit < best) { best = hit; at = r; }
                if (hit <= 0) break;
            }
            if (best > 0 && !must) return;
            taken.Add(at);
            var box = Ui.Rect(follow != null ? follow : area, "name");
            if (follow != null) { box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f); box.pivot = Vector2.zero; box.anchoredPosition = at.position - u; }
            else { box.anchorMin = box.anchorMax = box.pivot = Vector2.zero; box.anchoredPosition = at.position; }
            box.sizeDelta = new Vector2(w, h);
            box.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.06f, 0.11f, 0.78f);
            Ui.Stretch(Ui.Label(box, text, size, c, false, TextAnchor.MiddleCenter).rectTransform);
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
            { "beacon", "返回信標：在地底按 " + Ui.Key("R") + " 馬上回基地。補給站有賣。" },
            { "torch", "火把：地底很暗，按滑鼠右鍵或 " + Ui.Key("F") + " 插火把照明，再按一次收回。補給站有賣。" },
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
            { "net", "電擊網：地底按 " + Ui.Key("Q") + " 朝滑鼠方向丟，活捉甲殼蟲＝2 塊極品甲殼肉。補給站有賣。" },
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
            Ui.Fit(v);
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
            g.cellSize = new Vector2(88, 88); // 9 格 88＋間距 8＝856，剛好放進 860 的框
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
