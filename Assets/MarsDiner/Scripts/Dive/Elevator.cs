using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// 地底電梯／中繼站（v0.49，P3）：每 25 公尺有一座古老的中繼站（25～150 公尺共 6 座）。
    /// 挖到中繼站裡面就啟用（旗標 el_&lt;i&gt;），之後在氣閘或任何已啟用的中繼站按 T 就能直接搭電梯過去，深層不用從頭挖。
    /// 每次下潛，每座中繼站可以補一次氧氣（補到 60%）。
    /// </summary>
    public static class Elevator
    {
        public const int Count = 6;
        public const int X0 = 3, X1 = 9; // 中繼站的橫向範圍（格）
        public static int Depth(int i) { return 25 * (i + 1); }
        public static int Row(int i) { return DivePhase.SURF + Depth(i) / DivePhase.METERS_PER_TILE; }
        public static bool Has(int i) { return GameState.Flag("el_" + i) > 0; }
        public static int Unlocked { get { int n = 0; for (int i = 0; i < Count; i++) if (Has(i)) n++; return n; } }
        public static string Name(int i) { return "中繼站 " + Depth(i) + " 公尺（" + DivePhase.LAYERS[DivePhase.LayerAt(Depth(i))].Name + "）"; }
    }

    public partial class DivePhase
    {
        readonly HashSet<int> stationRefilled = new HashSet<int>();
        readonly List<Light> stationLights = new List<Light>();
        int lastStation = -2;

        /// <summary>挖出 6 座中繼站：3 格高的空間＋金屬地板，牆上一塊會發光的電梯面板。</summary>
        void CarveStations()
        {
            for (int i = 0; i < Elevator.Count; i++)
            {
                int r = Elevator.Row(i);
                if (r >= ROWS - 2) continue;
                for (int x = Elevator.X0; x <= Elevator.X1; x++)
                {
                    for (int y = r - 3; y < r; y++) grid[y * COLS + x] = EMPTY;
                    grid[r * COLS + x] = BEDROCK;
                }
                crawlers.RemoveAll(c =>
                {
                    bool inside = c.Pos.x >= Elevator.X0 - 1 && c.Pos.x <= Elevator.X1 + 1 && c.Pos.y >= r - 4 && c.Pos.y <= r;
                    if (inside && c.Sq != null) Destroy(c.Sq.gameObject);
                    return inside;
                });
                pickups.RemoveAll(p => p.Cell.x >= Elevator.X0 && p.Cell.x <= Elevator.X1 && p.Cell.y >= r - 3 && p.Cell.y <= r);
                var on = Elevator.Has(i);
                var col = on ? GameState.Hex("#7dffb0") : GameState.Hex("#6a7088");
                var st = new GameObject("station_" + i).transform;
                st.SetParent(world, false);
                st.localPosition = new Vector3((Elevator.X0 + Elevator.X1 + 1) / 2f, -r, 0);
                Art.Box(st, new Vector3(0, 1.4f, 0.9f), new Vector3(1.2f, 1.6f, 0.1f), Art.Solid(GameState.Hex("#3a3f4c"), 0.5f, 0.6f), "panel");
                Art.Box(st, new Vector3(0, 1.6f, 0.84f), new Vector3(0.8f, 0.5f, 0.05f), Art.Glow(null, col, on ? 2.4f : 0.6f, false), "screen");
                Art.Box(st, new Vector3(-2.6f, 1.5f, 0.9f), new Vector3(0.15f, 3f, 0.15f), Art.Solid(GameState.Hex("#7c8394"), 0.45f, 0.5f), "rail_l");
                Art.Box(st, new Vector3(2.6f, 1.5f, 0.9f), new Vector3(0.15f, 3f, 0.15f), Art.Solid(GameState.Hex("#7c8394"), 0.45f, 0.5f), "rail_r");
                stationLights.Add(Art.PointLight(st, new Vector3(0, 2.2f, -0.8f), col, on ? 5f : 1.5f, 1.2f));
            }
        }

        /// <summary>玩家在哪一座中繼站裡（-1＝不在）。</summary>
        int StationAt()
        {
            var c = pPos + P_SIZE / 2;
            if (c.x < Elevator.X0 || c.x > Elevator.X1 + 1) return -1;
            for (int i = 0; i < Elevator.Count; i++)
            {
                int r = Elevator.Row(i);
                if (c.y >= r - 3.2f && c.y <= r) return i;
            }
            return -1;
        }

        void UpdateStations()
        {
            int s = StationAt();
            if (s != lastStation && s >= 0)
            {
                if (!Elevator.Has(s))
                {
                    GameState.Flags["el_" + s] = 1;
                    Sfx.Play("levelup", 0.8f);
                    ShowMsg("啟用了" + Ui.Y(Elevator.Name(s)) + "！之後在氣閘按 " + Ui.Key("T") + " 就能直接搭電梯下來。", 4f);
                    Goals.AddXp(15);
                    if (s < stationLights.Count && stationLights[s] != null) { stationLights[s].color = GameState.Hex("#7dffb0"); stationLights[s].intensity = 5f; }
                }
                if (!stationRefilled.Contains(s) && oxygen < MaxOxy * 0.6f)
                {
                    stationRefilled.Add(s);
                    oxygen = MaxOxy * 0.6f;
                    Sfx.Play("ding", 0.8f, 1.2f);
                    Float(pPos + Vector2.up * 0.2f, "中繼站補氧 → 60%", Ui.Cyan);
                }
            }
            lastStation = s;
            if (!Keys.ElevatorPressed) return;
            bool atAirlock = InAirlock();
            if (!atAirlock && s < 0) return;
            if (Elevator.Unlocked == 0) { ShowMsg("還沒有啟用任何中繼站。往下挖，每 25 公尺有一座。", 2.5f); return; }
            ElevatorPanel.Open(transform, atAirlock ? -1 : s, TeleportTo);
        }

        /// <summary>搭電梯：-1＝回氣閘，其他＝第 i 座中繼站。</summary>
        void TeleportTo(int i)
        {
            Sfx.Play("jet", 0.7f, 0.8f);
            if (i < 0) pPos = new Vector2(4f, SURF - P_SIZE.y - 0.01f);
            else pPos = new Vector2((Elevator.X0 + Elevator.X1) / 2f, Elevator.Row(i) - P_SIZE.y - 0.01f);
            pVel = Vector2.zero;
            leftBase = true;
            invuln = 1.5f;
            lastStation = StationAt();
            SnapCamera();
            ShowMsg(i < 0 ? "電梯回到地表氣閘。" : "抵達" + Elevator.Name(i) + "。" + LAYERS[LayerAt(Elevator.Depth(i))].Warn, 3f);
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
            Ui.Header(v.transform, "地底電梯", 28);
            Ui.Label(v.transform, "<size=14>目前位置：" + (from < 0 ? "地表氣閘" : Elevator.Name(from)) + "　｜　按數字鍵或點按鈕</size>", 14, null, false, TextAnchor.MiddleCenter);
            if (from >= 0) stops.Add(-1);
            for (int i = 0; i < Elevator.Count; i++) if (Elevator.Has(i) && i != from) stops.Add(i);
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
