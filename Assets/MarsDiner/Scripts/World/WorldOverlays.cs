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
            new[] { "House_home", "你家" }, new[] { "House_diner", "火星餐館" }, new[] { "House_command", "指揮中心" },
            new[] { "House_lab", "生物實驗室" }, new[] { "House_workshop", "工作坊" }, new[] { "House_greenhouse_a", "水耕溫室" },
            new[] { "House_greenhouse_b", "生態圓頂" }, new[] { "FarmSign", "農場" }, new[] { "SeedStall", "種子攤" }, new[] { "House_supply", "補給站" },
            new[] { "WaterTank", "水塔" }, new[] { "RoverShuttle", "接駁探測車" }, new[] { "Airlock", "探勘氣閘" },
            new[] { "WildSign", "荒地入口" },
        };

        // 區塊（格子座標）：x0, y0, x1, y1, 顏色
        static readonly object[][] Blocks =
        {
            new object[] { 25, 23, 77, 63, "#5a5048" },  // 殖民地圍牆內
            new object[] { 25, 54, 60, 62, "#7a7a86" },  // 北區
            new object[] { 25, 49, 32, 53, "#7a7a86" },  // 工坊
            new object[] { 25, 34, 34, 44, "#6f6f7a" },  // 工業區
            new object[] { 38, 34, 51, 50, "#8a6a5a" },  // 餐館
            new object[] { 55, 31, 76, 50, "#6a5236" },  // 農場
            new object[] { 64, 51, 76, 62, "#6a5236" },  // 農場 B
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
            var bg = Ui.Image(cv.transform, "ui_white", new Color(0, 0, 0, 0.6f), false);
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
                Dot(area, u, 10, Color.white);
                Tag(area, u + new Vector2(0, 8), pl[1], 15, Color.white);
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

            foreach (var f in map.GetComponentsInChildren<Townsfolk>())
            {
                var d = Dot(area, ToUi(f.transform.position), 8, GameState.Hex("#4fe3ff"));
                folkDots.Add(new KeyValuePair<Transform, RectTransform>(f.transform, d));
                var def = TownsfolkData.Get(f.townId);
                if (def != null) Tag(d, new Vector2(0, -16), def.Name, 12, GameState.Hex("#9feeff"), true);
            }

            playerDot = Dot(area, ToUi(player.position), 14, GameState.Hex("#ffd24a"));
            Tag(playerDot, new Vector2(0, 10), "你", 16, GameState.Hex("#ffd24a"), true);

            var legend = Ui.Label(frame.transform, "<color=#ffd24a>●</color> 你　<color=#4fe3ff>●</color> 居民　● 地點　<color=#ffd24a>★</color> 任務目標", 14, null, false);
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
        void BuildInventory()
        {
            var v = Ui.Panel(panel.transform, 860, "ui_panel", 20, 8);
            Ui.Place((RectTransform)v.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 100));
            Ui.Header(v.transform, "背包與倉庫　<size=16>" + Ui.Key("I") + " 關閉｜" + Ui.Key("M") + " 地圖</size>", 26);
            Ui.Label(v.transform, "資金 " + Ui.Y("$" + GameState.Money) + "　評價 " + Ui.Y(GameState.StarText) + "　返回信標 " + Ui.Y(GameState.Beacons + " 個") +
                     "　體力 " + GameState.Energy + "／水壺 " + GameState.Water, 18);

            Section(v.transform, "冷藏庫（食材）", GameState.Storage);
            Section(v.transform, "礦物倉庫", GameState.Minerals);
            var seeds = GameState.Seeds.ToDictionary(kv => kv.Key, kv => kv.Value);
            var line = string.Join("　", GameState.Crops.Select(c => c.SeedName + " " + Ui.Y(seeds[c.Id] + "") +
                (SideContent.InSeason(c.Id) ? "" : "<color=#8a93a8>（非當季）</color>")).ToArray());
            Ui.Label(v.transform, Ui.C("■ 種子") + "\n" + line, 18);

            Ui.Label(v.transform, Ui.C("■ 進行中") + "\n居民委託：" + SideContent.ActiveRequestsText() +
                     (SideContent.OrdersActive && !SideContent.OrderDone ? "\n本週訂單（剩 " + SideContent.DaysLeftInWeek + " 天）：" + SideContent.OrderText() : ""), 18);
        }

        static void Section(Transform p, string title, Dictionary<string, int> items)
        {
            var have = items.Where(kv => kv.Value > 0).Select(kv => GameState.ItemName(kv.Key) + " " + Ui.Y(kv.Value + "")).ToArray();
            Ui.Label(p, Ui.C("■ " + title) + "\n" + (have.Length == 0 ? "<color=#8a93a8>（空的）</color>" : string.Join("　", have)), 18);
        }
    }
}
