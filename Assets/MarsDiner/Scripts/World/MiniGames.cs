using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.73 接管線（第 3 章水管、第 4 章通訊塔的線）：點一下管子轉 90 度，把左邊的入口接到右邊的出口。
    /// 題目是先畫好一條通的路，再把每一節轉亂，所以一定有解。
    /// </summary>
    public class PipePanel : MiniPanel
    {
        const int N = 1, E = 2, S = 4, WW = 8; // 開口：上右下左
        static readonly int[] DX = { 0, 1, 0, -1 }, DY = { -1, 0, 1, 0 };
        /// <summary>0～2＝第 3 章的水管，3～6＝第 4 章的線（比較大），7～9＝v0.74 第 2 章的水管（最小）。</summary>
        public static readonly int[] SizeW = { 5, 6, 6, 7, 7, 8, 8, 4, 4, 5, 6, 7, 7 }, SizeH = { 3, 3, 4, 4, 4, 4, 5, 2, 3, 3, 4, 4, 5 }; // 10～12＝v0.78 第 8 章被剪斷的線

        int w, h, inRow, outRow, cur;
        int[] mask;
        bool[] wet;
        Image[] back;
        Image[][] arms;
        RectTransform[] pivot;
        float[] want;
        readonly List<Vector2> at = new List<Vector2>();
        float cell;
        bool Wire { get { return (kind >= 3 && kind <= 6) || kind >= 10; } }

        protected override string Title { get { return kind >= 10 ? "被剪斷的線　" + (kind - 9) + "／3" : Wire ? "通到地球的線　" + (kind - 2) + "／4" : kind >= 7 ? "把水接回來　" + (kind - 6) + "／3" : "誰接的管線　" + (kind + 1) + "／3"; } }
        protected override string Tip { get { return kind >= 10 ? "剪斷的地方繞過去，讓電從左邊流到右邊的餐館。" : Wire ? "把線從左邊的指揮中心，一路接到右邊的通訊塔。" : kind >= 7 ? "轉一轉管子，讓冰脈的水從左邊流到右邊的水塔。" : "轉一轉管子，讓水從左邊流到右邊。"; } }
        protected override string KeysText { get { return "點管子轉方向，或用方向鍵選、" + Ui.Key("空白鍵") + " 轉"; } }
        protected override float Width { get { return 700f; } }
        protected override float AreaHeight { get { return SizeH[Mathf.Clamp(kind, 0, 12)] * 74f + 26f; } }

        public static void Open(Transform parent, int kind, Action done) { Make<PipePanel>(parent, Mathf.Clamp(kind, 0, 12), done); }

        static int Turn(int m) { return ((m << 1) | (m >> 3)) & 15; }

        /// <summary>先走出一條左到右、不會繞回自己的路，其他格子放接不起來的管子。</summary>
        public static int[] MakeBoard(int seed, int w, int h, out int inRow, out int outRow)
        {
            var rng = new System.Random(seed);
            var m = new int[w * h];
            for (int tries = 0; ; tries++)
            {
                Array.Clear(m, 0, m.Length);
                int x = 0, y = rng.Next(h), from = WW, len = 0;
                inRow = y;
                var seen = new HashSet<int>();
                bool ok = false;
                while (true)
                {
                    seen.Add(y * w + x);
                    len++;
                    var ways = new List<int>();
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + DX[d], ny = y + DY[d];
                        if (nx == w && ny == y) { if (len > w + 1 || tries > 200) ways.Add(d); continue; }
                        if (nx < 0 || nx >= w || ny < 0 || ny >= h || seen.Contains(ny * w + nx)) continue;
                        ways.Add(d);
                        if (d == 0 || d == 2) ways.Add(d); // 多繞一點
                    }
                    if (ways.Count == 0) break;
                    int go = ways[rng.Next(ways.Count)];
                    m[y * w + x] = from | (1 << go);
                    if (x + DX[go] == w) { ok = true; break; }
                    x += DX[go];
                    y += DY[go];
                    from = 1 << ((go + 2) % 4);
                }
                outRow = y;
                if (ok) break;
            }
            for (int i = 0; i < m.Length; i++)
            {
                if (m[i] == 0) m[i] = new[] { N | S, N | E, N | E | S, N | E }[rng.Next(4)];
                for (int k = rng.Next(4); k > 0; k--) m[i] = Turn(m[i]);
            }
            return m;
        }

        /// <summary>從入口流得到的格子；回傳有沒有流到出口。</summary>
        public static bool Flow(int[] m, int w, int h, int inRow, int outRow, bool[] wet)
        {
            Array.Clear(wet, 0, wet.Length);
            if ((m[inRow * w] & WW) == 0) return false;
            var q = new Queue<int>();
            q.Enqueue(inRow * w);
            wet[inRow * w] = true;
            bool ok = false;
            while (q.Count > 0)
            {
                int c = q.Dequeue(), x = c % w, y = c / w;
                for (int d = 0; d < 4; d++)
                {
                    if ((m[c] & (1 << d)) == 0) continue;
                    int nx = x + DX[d], ny = y + DY[d];
                    if (nx == w && y == outRow) { ok = true; continue; }
                    if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                    int n = ny * w + nx;
                    if (wet[n] || (m[n] & (1 << ((d + 2) % 4))) == 0) continue;
                    wet[n] = true;
                    q.Enqueue(n);
                }
            }
            return ok;
        }

        protected override void Build()
        {
            w = SizeW[kind];
            h = SizeH[kind];
            cell = 74f;
            int seed = GameState.Slot * 101 + kind * 17 + 5;
            mask = MakeBoard(seed, w, h, out inRow, out outRow);
            wet = new bool[w * h];
            for (int k = 1; Flow(mask, w, h, inRow, outRow, wet); k++) mask = MakeBoard(seed + k * 1000, w, h, out inRow, out outRow); // 剛好轉好了就換一題
            back = new Image[w * h];
            arms = new Image[w * h][];
            pivot = new RectTransform[w * h];
            want = new float[w * h];
            for (int i = 0; i < mask.Length; i++)
            {
                int idx = i;
                var p = new Vector2((i % w - (w - 1) / 2f) * cell, ((h - 1) / 2f - i / w) * cell);
                at.Add(p);
                back[i] = Pic(area, "ui_white", p, new Vector2(cell - 4, cell - 4), GameState.Hex("#22304e"), true);
                OnClick(back[i], () => { cur = idx; Rotate(idx); });
                pivot[i] = Ui.Rect(back[i].transform, "pipe");
                Ui.Place(pivot[i], new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cell - 4, cell - 4));
                var a = new List<Image>();
                float t = Wire ? 10f : 20f, len = cell / 2f + 1f;
                for (int d = 0; d < 4; d++)
                {
                    if ((mask[i] & (1 << d)) == 0) continue;
                    a.Add(Pic(pivot[i], "ui_white", new Vector2(DX[d], -DY[d]) * (len / 2f), d % 2 == 0 ? new Vector2(t, len) : new Vector2(len, t), Color.white));
                }
                a.Add(Pic(pivot[i], "ui_white", Vector2.zero, new Vector2(t + 4, t + 4), Color.white));
                arms[i] = a.ToArray();
            }
            float ex = w / 2f * cell + 14f;
            Pic(area, "ui_white", new Vector2(-ex, ((h - 1) / 2f - inRow) * cell), new Vector2(28, 26), Ui.Cyan);
            Pic(area, "ui_white", new Vector2(ex, ((h - 1) / 2f - outRow) * cell), new Vector2(28, 26), Ui.Yellow);
            cur = inRow * w;
            Check();
        }

        void Rotate(int i)
        {
            if (Won) return;
            mask[i] = Turn(mask[i]);
            want[i] -= 90f;
            Sfx.Play("click", 0.8f, 0.8f + 0.1f * (i % 4));
            Check();
        }

        void Check()
        {
            bool ok = Flow(mask, w, h, inRow, outRow, wet);
            int n = wet.Count(x => x);
            for (int i = 0; i < mask.Length; i++)
                foreach (var a in arms[i]) a.color = wet[i] ? (Wire ? Ui.Yellow : GameState.Hex("#5fd0ff")) : GameState.Hex("#7a86a4");
            info.text = Wire ? "通電的線　" + n + " 節" : "有水的管子　" + n + " 節";
            if (ok) Win(Wire ? "通電了！" : "水流過去了！");
        }

        protected override void Tick(float dt)
        {
            for (int i = 0; i < mask.Length; i++)
            {
                back[i].color = i == cur ? GameState.Hex("#3f6ea8") : GameState.Hex("#22304e");
                float now = pivot[i].localEulerAngles.z, d = Mathf.DeltaAngle(now, want[i]);
                pivot[i].localRotation = Quaternion.Euler(0, 0, now + Mathf.Clamp(d, -900f * dt, 900f * dt));
            }
            if (Won) return;
            var s = Step();
            if (s != Vector2Int.zero) cur = Nearest(at, cur, s);
            if (Keys.ActionPressed || Keys.UsePressed) Rotate(cur);
        }
    }

    /// <summary>v0.73 不合群的三隻（第 3 章）：一群微生物一起閃，找出節奏不一樣的那幾隻。</summary>
    public class ScopePanel : MiniPanel
    {
        const float BEAT = 1.5f;
        static readonly int[] Many = { 9, 12, 15 }, Odd = { 1, 1, 2 };
        static readonly float[] Off = { 0.5f, 0.36f, 0.3f }; // 慢了幾拍（一拍的比例）：越後面越像

        readonly List<Vector2> at = new List<Vector2>();
        readonly List<Image> body = new List<Image>(), glow = new List<Image>();
        readonly List<float> off = new List<float>();
        readonly HashSet<int> found = new HashSet<int>();
        Image ring;
        int cur;
        float t, wrong;

        protected override string Title { get { return "米拉的顯微鏡　" + (kind + 1) + "／3"; } }
        protected override string Tip { get { return "大家都一起閃。找出節奏跟別人不一樣的那" + (Odd[kind] == 1 ? "一" : "兩") + "隻。"; } }
        protected override string KeysText { get { return "用滑鼠點，或方向鍵選、" + Ui.Key("空白鍵") + " 確定"; } }
        protected override float AreaHeight { get { return 330f; } }

        public static void Open(Transform parent, int kind, Action done) { Make<ScopePanel>(parent, Mathf.Clamp(kind, 0, 2), done); }

        protected override void Build()
        {
            var rng = new System.Random(GameState.Slot * 37 + kind * 11 + GameState.Day);
            area.GetComponent<Image>().color = GameState.Hex("#0b1420");
            for (int k = 0; k < 900 && at.Count < Many[kind]; k++)
            {
                var p = new Vector2((float)rng.NextDouble() * 500f - 250f, (float)rng.NextDouble() * 250f - 125f);
                if (at.Any(o => Vector2.Distance(o, p) < 74f - k * 0.02f)) continue;
                at.Add(p);
            }
            var odd = new HashSet<int>();
            while (odd.Count < Odd[kind]) odd.Add(rng.Next(at.Count));
            for (int i = 0; i < at.Count; i++)
            {
                int idx = i;
                off.Add(odd.Contains(i) ? Off[kind] : 0f);
                glow.Add(Pic(area, "microbe", at[i], new Vector2(64, 60), new Color(0.5f, 1f, 0.65f, 0f)));
                var b = Pic(area, "microbe", at[i], new Vector2(40, 38), Color.white, true);
                OnClick(b, () => { cur = idx; Choose(idx); });
                body.Add(b);
            }
            ring = Pic(area, "rune_ring", at[0], new Vector2(66, 66), Ui.Yellow);
        }

        void Choose(int i)
        {
            if (Won || found.Contains(i)) return;
            if (off[i] <= 0f)
            {
                wrong = 1.2f;
                Sfx.Play("angry", 0.4f, 1.3f);
                return;
            }
            found.Add(i);
            Sfx.Play("ding", 0.8f, 1.2f);
            if (found.Count >= Odd[kind]) Win("找到了！就是牠");
        }

        protected override void Tick(float dt)
        {
            t += dt;
            wrong -= dt;
            for (int i = 0; i < at.Count; i++)
            {
                float ph = Mathf.Repeat(t / BEAT - off[i], 1f), k = Mathf.Pow(1f - ph, 3f);
                bool f = found.Contains(i);
                body[i].color = f ? GameState.Hex("#ffd24a") : Color.Lerp(new Color(0.24f, 0.4f, 0.36f), Color.white, k);
                glow[i].color = new Color(f ? 1f : 0.5f, f ? 0.8f : 1f, f ? 0.3f : 0.65f, 0.55f * k);
                var p = at[i] + new Vector2(Mathf.Sin(t * 0.7f + i * 2f), Mathf.Cos(t * 0.9f + i)) * 4f;
                body[i].rectTransform.anchoredPosition = glow[i].rectTransform.anchoredPosition = p;
                if (i == cur) ring.rectTransform.anchoredPosition = p;
            }
            if (Won) return;
            info.text = wrong > 0 ? "<color=#ff8a7a>牠跟大家一樣。再看一會兒。</color>" : "找到 " + found.Count + "／" + Odd[kind];
            var s = Step();
            if (s != Vector2Int.zero) cur = Nearest(at, cur, s);
            if (Keys.ActionPressed || Keys.UsePressed) Choose(cur);
        }
    }

    /// <summary>
    /// v0.73 敲音石（第 3 章「沒有唱完的歌」、第 5 章「大家的歌」）：三條軌道，音符掉到線上的時候按 A／S／D。
    /// 敲對六成就過；沒過就再來一次，不會失敗。
    /// </summary>
    public class SongPanel : MiniPanel
    {
        /// <summary>每個字是半拍：a s d＝那一顆石頭，-＝休息。</summary>
        static readonly string[] Tunes =
        {
            "a-s-d-s-a-s-d---",
            "a-a-s-d-s-a-d-s-a---",
            "asd-s-a-asd-d-s-a-s-a---",
            "d-s-a-s-d-d-asd-a-s-d-a---",
            "asa-ds-d-asa-ds-a-s-d-s-a---",
            "asdsa-d-s-asdsa-d-s-a-a-sda---",
        };
        static readonly float[] Half = { 0.42f, 0.38f, 0.34f, 0.34f, 0.31f, 0.29f }; // 半拍幾秒
        const float FALL = 1.9f, HitY = -120f, TopY = 150f, WIN = 0.17f;
        static readonly float[] Pitch = { 0.8f, 1f, 1.27f };
        static readonly string[] LaneColor = { "#7fd8ff", "#ffd27a", "#ff9ad0" };

        class Note { public int Lane; public float T; public Image Img; public bool Hit, Gone; }
        readonly List<Note> notes = new List<Note>();
        readonly Image[] stone = new Image[3];
        readonly float[] flash = new float[3];
        readonly bool[] was = new bool[3], click = new bool[3];
        float t, end, sayT;
        int hits;
        string say = "";

        protected override string Title { get { return (kind < 3 ? "沒有唱完的歌　" : "大家的歌　") + (kind % 3 + 1) + "／3"; } }
        protected override string Tip { get { return "音符落到石頭上的時候，敲那一顆石頭。"; } }
        protected override string KeysText { get { return Ui.Key("A") + "　" + Ui.Key("S") + "　" + Ui.Key("D") + " 敲左中右，也可以用滑鼠點石頭"; } }
        protected override float Width { get { return 560f; } }
        protected override float AreaHeight { get { return 350f; } }

        public static void Open(Transform parent, int kind, Action done) { Make<SongPanel>(parent, Mathf.Clamp(kind, 0, Tunes.Length - 1), done); }

        static float X(int lane) { return (lane - 1) * 120f; }

        protected override void Build()
        {
            for (int i = 0; i < 3; i++)
            {
                int lane = i;
                Pic(area, "ui_white", new Vector2(X(i), 0), new Vector2(96, 340), GameState.Hex("#1b2340"));
                stone[i] = Pic(area, "ui_white", new Vector2(X(i), HitY), new Vector2(92, 40), GameState.Hex("#3a4a78"), true);
                OnClick(stone[i], () => click[lane] = true);
                var l = Ui.Label(stone[i].transform, new[] { "A", "S", "D" }[i], 22, Color.white, false, TextAnchor.MiddleCenter);
                Ui.Stretch(l.rectTransform);
            }
            Restart();
        }

        void Restart()
        {
            foreach (var n in notes) if (n.Img != null) Destroy(n.Img.gameObject);
            notes.Clear();
            hits = 0;
            t = -0.6f;
            string s = Tunes[kind];
            for (int i = 0; i < s.Length; i++)
            {
                int lane = "asd".IndexOf(s[i]);
                if (lane < 0) continue;
                var img = Pic(area, "ui_white", new Vector2(X(lane), TopY), new Vector2(74, 20), GameState.Hex(LaneColor[lane]));
                img.gameObject.SetActive(false);
                notes.Add(new Note { Lane = lane, T = FALL + i * Half[kind], Img = img });
            }
            end = notes[notes.Count - 1].T + 0.7f;
            for (int i = 0; i < 3; i++) stone[i].transform.SetAsLastSibling();
        }

        protected override void Tick(float dt)
        {
            for (int i = 0; i < 3; i++)
            {
                flash[i] = Mathf.Max(0, flash[i] - dt * 4f);
                stone[i].color = Color.Lerp(GameState.Hex("#3a4a78"), GameState.Hex(LaneColor[i]), flash[i]);
            }
            if (Won) return;
            t += dt;
            sayT -= dt;
            var now = new[] { Keys.Left, Keys.Down, Keys.Right };
            for (int i = 0; i < 3; i++)
            {
                bool press = (now[i] && !was[i]) || click[i];
                was[i] = now[i];
                click[i] = false;
                if (press) Hit(i);
            }
            foreach (var n in notes)
            {
                if (n.Gone) continue;
                float k = (n.T - t) / FALL;
                if (n.T - t < -WIN) { n.Gone = true; n.Img.gameObject.SetActive(false); say = "<color=#8a93a8>漏了一個，沒關係</color>"; sayT = 0.7f; continue; }
                n.Img.gameObject.SetActive(k < 1f);
                n.Img.rectTransform.anchoredPosition = new Vector2(X(n.Lane), Mathf.LerpUnclamped(HitY, TopY, k));
            }
            info.text = sayT > 0 ? say : t < 0 ? "準備……" : "敲對 " + hits + "／" + notes.Count;
            if (t < end) return;
            if (hits >= Mathf.CeilToInt(notes.Count * 0.6f)) { Win(hits == notes.Count ? "一個都沒漏！" : "敲完了！" + hits + "／" + notes.Count, 1.2f); return; }
            say = "<color=#ffd24a>再一次。歌會等人。</color>";
            sayT = 2.2f;
            Restart();
        }

        void Hit(int lane)
        {
            Sfx.Play("ding", 0.8f, Pitch[lane], 0f);
            flash[lane] = 1f;
            Note best = null;
            foreach (var n in notes) if (!n.Gone && n.Lane == lane && Mathf.Abs(n.T - t) < WIN && (best == null || n.T < best.T)) best = n;
            if (best == null) return;
            best.Gone = best.Hit = true;
            best.Img.gameObject.SetActive(false);
            hits++;
            say = Mathf.Abs(best.T - t) < 0.08f ? "剛剛好！" : "敲到了！";
            sayT = 0.5f;
        }
    }

    /// <summary>v0.73 顧一鍋湯（第 4 章）：按住加熱、放開降溫，讓溫度留在金色的範圍裡。</summary>
    public class HeatPanel : MiniPanel
    {
        static readonly float[] Mid = { 0.72f, 0.5f, 0.32f }, Zone = { 0.24f, 0.21f, 0.18f }, Sway = { 0f, 0.13f, 0.17f };
        static readonly string[] Name = { "第一鍋：大火煮滾", "第二鍋：中火慢熬", "第三鍋：小火收味" };
        const float NEED = 9f, TALL = 260f;

        float heat = 0.2f, vel, mid, good, t;
        RectTransform zone, needle;
        Image fill, pot;

        protected override string Title { get { return Name[kind]; } }
        protected override string Tip { get { return "讓溫度留在金色的範圍裡，湯就會越來越香。"; } }
        protected override string KeysText { get { return "按住 " + Ui.Key("空白鍵") + " 或滑鼠加熱，放開就會降溫"; } }
        protected override float Width { get { return 520f; } }
        protected override float AreaHeight { get { return TALL + 40f; } }

        public static void Open(Transform parent, int kind, Action done) { Make<HeatPanel>(parent, Mathf.Clamp(kind, 0, 2), done); }

        protected override void Build()
        {
            Pic(area, "ui_white", new Vector2(120, 0), new Vector2(54, TALL), GameState.Hex("#24304f"));
            zone = Pic(area, "ui_white", Vector2.zero, new Vector2(54, Zone[kind] * TALL), GameState.Hex("#d8a63a")).rectTransform;
            needle = Pic(area, "ui_white", Vector2.zero, new Vector2(76, 7), Color.white).rectTransform;
            pot = Pic(area, "ui_white", new Vector2(-90, 6), new Vector2(170, 150), Color.white);
            pot.sprite = WorldArt.Get("Objects/stock_pot");
            pot.preserveAspect = true;
            var bar = Ui.Bar(area, GameState.Hex("#ff9a4a"), out fill);
            Ui.Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-90, -TALL / 2f + 14f), new Vector2(220, 20));
            fill.fillAmount = 0f;
            mid = Mid[kind];
        }

        static float Y(float k) { return (k - 0.5f) * TALL; }

        protected override void Tick(float dt)
        {
            if (Won) return;
            t += dt;
            bool on = Keys.Jump || Keys.MouseHeld;
            vel = Mathf.MoveTowards(vel, on ? 0.62f : -0.5f, 2.6f * dt);
            heat = Mathf.Clamp01(heat + vel * dt);
            if (heat <= 0f || heat >= 1f) vel = 0f;
            mid = Mid[kind] + Sway[kind] * Mathf.Sin(t * 0.9f);
            bool ok = Mathf.Abs(heat - mid) <= Zone[kind] / 2f, burn = heat > mid;
            good = Mathf.Clamp(good + (ok ? dt : burn ? -0.5f * dt : -0.15f * dt), 0, NEED);
            zone.anchoredPosition = new Vector2(120, Y(mid));
            needle.anchoredPosition = new Vector2(120, Y(heat));
            needle.GetComponent<Image>().color = ok ? GameState.Hex("#7dff95") : burn ? GameState.Hex("#ff7a5a") : GameState.Hex("#9fd0ff");
            pot.rectTransform.anchoredPosition = new Vector2(-90 + (burn && !ok ? Mathf.Sin(t * 50f) * 2.5f : 0), 6);
            fill.fillAmount = good / NEED;
            if (on) Sfx.Play("torch", 0.16f, 0.8f + heat * 0.5f, 0.35f);
            info.text = ok ? "好香……就是這樣" : burn ? "<color=#ff8a7a>太燙了！快燒焦了</color>" : "<color=#9fd0ff>不夠熱，味道出不來</color>";
            if (good >= NEED) Win("熬好了！");
        }
    }
}
