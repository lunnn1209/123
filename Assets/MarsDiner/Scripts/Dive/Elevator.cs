using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// 中繼信標（v0.49 加入，v0.61 改版：不再每 25 公尺固定一站）：
    /// 在補給站買「中繼信標」，下潛時在想要的位置按 T 架設（10 公尺以下、最多 4 座），會挖出一個小平台。
    /// 之後在氣閘或任何信標按 T 就能直接過去。地形每天會變，但信標的位置會保留，每次下潛都會重新挖好平台。
    /// 每次下潛，每座信標可以補一次氧氣（補到 60%）。
    /// 旗標：eb_n 架了幾座、eb_&lt;i&gt; 位置（列×1000＋行）、beacon_items 身上有幾個信標。
    /// </summary>
    public static class Elevator
    {
        public const int Max = 4, W = 7; // 最多幾座、平台寬度
        public const int Price = 150;
        public static readonly Dictionary<string, int> Needs = new Dictionary<string, int> { { "iron", 3 }, { "copper", 2 } };
        public static int Count { get { return GameState.Flag("eb_n"); } }
        public static int Items { get { return GameState.Flag("beacon_items"); } set { GameState.Flags["beacon_items"] = value; } }
        public static int Row(int i) { return GameState.Flag("eb_" + i) / 1000; }
        public static int X0(int i) { return GameState.Flag("eb_" + i) % 1000; }
        public static int Depth(int i) { return (Row(i) - DivePhase.SURF) * DivePhase.METERS_PER_TILE; }
        public static bool Has(int i) { return i < Count; }
        public static int Unlocked { get { return Count; } }
        public static int Deepest { get { int d = 0; for (int i = 0; i < Count; i++) d = Mathf.Max(d, Depth(i)); return d; } }
        public static string Name(int i) { return "中繼信標 " + (i + 1) + "（" + Depth(i) + " 公尺・" + DivePhase.LAYERS[DivePhase.LayerAt(Depth(i))].Name + "）"; }

        public static void Add(int row, int x0)
        {
            int n = Count;
            GameState.Flags["eb_" + n] = row * 1000 + x0;
            GameState.Flags["eb_n"] = n + 1;
        }

        /// <summary>舊存檔（v0.49～v0.60 固定中繼站）：啟用過幾站就退幾個信標。</summary>
        public static void Migrate()
        {
            if (GameState.Flag("eb_migrated") > 0) return;
            GameState.Flags["eb_migrated"] = 1;
            int n = 0;
            for (int i = 0; i < 6; i++) if (GameState.Flag("el_" + i) > 0) n++;
            if (n > 0) Items += Mathf.Min(Max, n);
        }

        public static bool CanBuy { get { return GameState.Money >= Price && Needs.All(kv => GameState.Minerals[kv.Key] >= kv.Value); } }
        public static void Buy()
        {
            if (!CanBuy) return;
            GameState.Money -= Price;
            foreach (var kv in Needs) GameState.Minerals[kv.Key] -= kv.Value;
            Items += 1;
        }
    }

    public partial class DivePhase
    {
        readonly HashSet<int> stationRefilled = new HashSet<int>();
        readonly List<Light> stationLights = new List<Light>();
        int lastStation = -2;

        /// <summary>每次下潛：在每座信標的位置挖出平台（3 格高＋金屬地板＋發光面板）。</summary>
        void CarveStations()
        {
            for (int i = 0; i < Elevator.Count; i++) CarveStation(i, false);
        }

        void CarveStation(int i, bool live)
        {
            int r = Elevator.Row(i), x0 = Elevator.X0(i);
            if (r >= ROWS - 2 || r < SURF + 2) return;
            for (int x = x0; x < x0 + Elevator.W && x < COLS - 1; x++)
            {
                for (int y = r - 3; y < r; y++) { grid[y * COLS + x] = EMPTY; if (live) MarkDirty(x, y); }
                grid[r * COLS + x] = BEDROCK;
                if (live) MarkDirty(x, r);
            }
            crawlers.RemoveAll(c =>
            {
                bool inside = c.Pos.x >= x0 - 1 && c.Pos.x <= x0 + Elevator.W && c.Pos.y >= r - 4 && c.Pos.y <= r;
                if (inside && c.Sq != null) Destroy(c.Sq.gameObject);
                return inside;
            });
            pickups.RemoveAll(p => p.Cell.x >= x0 && p.Cell.x < x0 + Elevator.W && p.Cell.y >= r - 3 && p.Cell.y <= r);
            var col = GameState.Hex("#7dffb0");
            var st = new GameObject("beacon_" + i).transform;
            st.SetParent(world, false);
            st.localPosition = new Vector3(x0 + Elevator.W / 2f, -r, 0);
            Art.Box(st, new Vector3(0, 1.4f, 0.9f), new Vector3(1.2f, 1.6f, 0.1f), Art.Solid(GameState.Hex("#3a3f4c"), 0.5f, 0.6f), "panel");
            Art.Box(st, new Vector3(0, 1.6f, 0.84f), new Vector3(0.8f, 0.5f, 0.05f), Art.Glow(null, col, 2.4f, false), "screen");
            Art.Box(st, new Vector3(0, 2.8f, 0.9f), new Vector3(0.12f, 0.9f, 0.12f), Art.Solid(GameState.Hex("#7c8394"), 0.45f, 0.5f), "mast");
            Art.Box(st, new Vector3(0, 3.25f, 0.9f), new Vector3(0.3f, 0.3f, 0.3f), Art.Glow(null, col, 3f, false), "lamp");
            stationLights.Add(Art.PointLight(st, new Vector3(0, 2.2f, -0.8f), col, 5f, 1.2f));
        }

        /// <summary>玩家在哪一座信標的平台上（-1＝不在）。</summary>
        int StationAt()
        {
            var c = pPos + P_SIZE / 2;
            for (int i = 0; i < Elevator.Count; i++)
            {
                int r = Elevator.Row(i), x0 = Elevator.X0(i);
                if (c.x >= x0 && c.x <= x0 + Elevator.W && c.y >= r - 3.2f && c.y <= r) return i;
            }
            return -1;
        }

        void UpdateStations()
        {
            int s = StationAt();
            if (s != lastStation && s >= 0 && !stationRefilled.Contains(s) && oxygen < MaxOxy * 0.6f)
            {
                stationRefilled.Add(s);
                oxygen = MaxOxy * 0.6f;
                Sfx.Play("ding", 0.8f, 1.2f);
                Float(pPos + Vector2.up * 0.2f, "信標補氧 → 60%", Ui.Cyan);
            }
            lastStation = s;
            if (!Keys.ElevatorPressed) return;
            bool atAirlock = InAirlock();
            if (!atAirlock && s < 0) { TryDeployBeacon(); return; }
            if (Elevator.Count == 0) { ShowMsg("還沒有架設任何中繼信標。到補給站買信標，在地底按 " + Ui.Key("T") + " 架設。", 3f); return; }
            ElevatorPanel.Open(transform, atAirlock ? -1 : s, TeleportTo);
        }

        /// <summary>在玩家腳下架設一座信標，挖出平台。</summary>
        void TryDeployBeacon()
        {
            int depthM = Mathf.FloorToInt(pPos.y + P_SIZE.y - SURF) * METERS_PER_TILE;
            if (Elevator.Items <= 0) { ShowMsg("身上沒有中繼信標。到補給站買（$" + Elevator.Price + "＋鐵礦 3、銅礦 2）。", 3f); return; }
            if (depthM < 10) { ShowMsg("太淺了，至少要在地下 10 公尺才能架信標。", 2.5f); return; }
            if (Elevator.Count >= Elevator.Max) { ShowMsg("信標最多架 " + Elevator.Max + " 座。", 2.5f); return; }
            int r = Mathf.FloorToInt(pPos.y + P_SIZE.y + 0.05f);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(pPos.x + P_SIZE.x / 2) - Elevator.W / 2, 1, COLS - 1 - Elevator.W);
            for (int i = 0; i < Elevator.Count; i++)
                if (Mathf.Abs(Elevator.Row(i) - r) < 5 && Mathf.Abs(Elevator.X0(i) - x0) < Elevator.W + 2) { ShowMsg("離其他信標太近了。", 2f); return; }
            Elevator.Items -= 1;
            Elevator.Add(r, x0);
            CarveStation(Elevator.Count - 1, true);
            Story.Tick(); // v0.73「回得來的路」
            pPos = new Vector2(pPos.x, r - P_SIZE.y - 0.01f);
            pVel = Vector2.zero;
            lastStation = StationAt();
            Sfx.Play("levelup", 0.8f);
            Goals.AddXp(10);
            ShowMsg("架好了" + Ui.Y(Elevator.Name(Elevator.Count - 1)) + "！之後在氣閘按 " + Ui.Key("T") + " 就能直接過來。", 4f);
        }

        /// <summary>傳送：-1＝回氣閘，其他＝第 i 座信標。</summary>
        void TeleportTo(int i)
        {
            Sfx.Play("jet", 0.7f, 0.8f);
            if (i < 0) pPos = new Vector2(4f, SURF - P_SIZE.y - 0.01f);
            else pPos = new Vector2(Elevator.X0(i) + Elevator.W / 2f, Elevator.Row(i) - P_SIZE.y - 0.01f);
            pVel = Vector2.zero;
            leftBase = true;
            invuln = 1.5f;
            babyInvuln = invuln; // v0.73 傳送不會嚇到孢子寶寶
            lastStation = StationAt();
            SnapCamera();
            ShowMsg(i < 0 ? "傳送回地表氣閘。" : "抵達" + Elevator.Name(i) + "。" + LAYERS[LayerAt(Elevator.Depth(i))].Warn, 3f);
        }
    }

    /// <summary>電梯選單：選要去哪一站。</summary>
    public class ElevatorPanel : MonoBehaviour
    {
        public static bool IsOpen;
        int from, openFrame;
        Action<int> go;
        readonly List<int> stops = new List<int>();

        public static void Open(Transform parent, int from, Action<int> go)
        {
            if (IsOpen) return;
            var o = new GameObject("ElevatorPanel");
            o.transform.SetParent(parent, false);
            var p = o.AddComponent<ElevatorPanel>();
            p.from = from;
            p.go = go;
        }

        void Start()
        {
            IsOpen = true;
            openFrame = Time.frameCount;
            var cv = Ui.MakeCanvas(transform, 44);
            var shade = Ui.Image(cv.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.85f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            ScrollRect scroll;
            var v = Ui.ScrollPanel(cv.transform, 560, 560, out scroll, 14, 8);
            var srt = (RectTransform)scroll.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = Vector2.zero;
            srt.sizeDelta = new Vector2(560, 560);
            Ui.Header(v.transform, "中繼信標傳送", 28);
            Ui.Label(v.transform, "<size=14>目前位置：" + (from < 0 ? "地表氣閘" : Elevator.Name(from)) + "　｜　按數字鍵或點按鈕</size>", 14, null, false, TextAnchor.MiddleCenter);
            if (from >= 0) stops.Add(-1);
            for (int i = 0; i < Elevator.Count; i++) if (i != from) stops.Add(i);
            for (int k = 0; k < stops.Count; k++)
            {
                int s = stops[k];
                string label = (k + 1) + ". " + (s < 0 ? "地表氣閘" : Elevator.Name(s));
                if (s >= 0)
                {
                    var warn = LayerWarn(DivePhase.LayerAt(Elevator.Depth(s)));
                    if (warn != null) label += "\n<size=13><color=#ff9a7a>" + warn + "</color></size>";
                }
                Ui.Button(v.transform, label, () => Pick(s), 20, true);
            }
            Ui.Button(v.transform, "取消（ESC）", Close, 18, true);
        }

        /// <summary>裝備不夠時的提醒（跟 DivePhase.HazardDrain 的門檻一樣）。</summary>
        static string LayerWarn(int L)
        {
            if (L == 1 && GameState.Lv("tank") < 1) return "寒氣：氧氣罐 Lv2 才能抵抗";
            if (L == 2 && GameState.SuitRating < 30) return "孢子：太空衣 Lv2 才能抵抗，動作會變慢";
            if (L == 3 && GameState.SuitRating < 60) return "高溫：太空衣 Lv3 才能抵抗，氧氣會掉很快";
            if (L == 4 && GameState.SuitRating < 100) return "高壓：太空衣 Lv4 才能抵抗，氧氣會掉很快";
            return null;
        }

        void Pick(int s)
        {
            var g = go;
            Close();
            if (g != null) g(s);
        }

        void Update()
        {
            if (Time.frameCount == openFrame) return;
            if (Keys.EscPressed) { Close(); return; }
            int n = Keys.NumberPressed;
            if (n >= 1 && n <= stops.Count) Pick(stops[n - 1]);
        }

        void Close()
        {
            Menus.ClosedFrame = Time.frameCount;
            Destroy(gameObject);
        }

        void OnDestroy() { IsOpen = false; }
    }
}
