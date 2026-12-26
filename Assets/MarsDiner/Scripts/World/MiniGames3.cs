using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>v0.75 用沙子洗碗（第 1 章）：拿海綿把盤子上的髒汙磨掉。滑鼠按住拖、或用方向鍵移動。</summary>
    public class WashPanel : MiniPanel
    {
        static readonly int[] Many = { 14, 20, 26 };
        static readonly float[] Tough = { 0.9f, 1.15f, 1.35f }; // 越後面越難磨
        static readonly string[] Dish = { "wash_plate", "wash_bowl", "wash_plate" };
        const float R = 118f;

        readonly List<Image> dirt = new List<Image>();
        readonly List<float> left = new List<float>();
        Image plate, sponge, shine;
        Text carve;
        Vector2 at, mouse;
        bool held; // 按鍵要在面板打開以後才按下去才算（打開面板的那一下不算）
        float t, scrub;
        int total;

        protected override string Title { get { return "用沙子洗碗　" + (kind + 1) + "／3"; } }
        protected override string Tip { get { return kind == 2 ? "最後一個黏得最緊。翻到背面，慢慢磨。" : "沾一點細沙，把髒的地方磨掉。"; } }
        protected override string KeysText { get { return "按住滑鼠左鍵來回磨，或用方向鍵移動海綿"; } }
        protected override float AreaHeight { get { return 330f; } }

        public static void Open(Transform parent, int kind, Action done) { Make<WashPanel>(parent, Mathf.Clamp(kind, 0, 2), done); }

        protected override void Build()
        {
            var rng = new System.Random(GameState.Slot * 41 + kind * 9 + 2);
            area.GetComponent<Image>().color = GameState.Hex("#8a4a30"); // 沙盆
            for (int i = 0; i < 90; i++) Pic(area, "ui_white", new Vector2((float)rng.NextDouble() * 600f - 300f, (float)rng.NextDouble() * 316f - 158f), Vector2.one * rng.Next(3, 7), i % 3 == 0 ? GameState.Hex("#a86040") : GameState.Hex("#743c28"));
            plate = Pic(area, Dish[kind], Vector2.zero, new Vector2(286, 286), Color.white);
            if (kind == 2)
            {
                carve = Ui.Label(plate.transform, "好吃", 40, new Color(0.45f, 0.5f, 0.6f, 0f), false, TextAnchor.MiddleCenter);
                Ui.Place(carve.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(160, 60));
            }
            for (int k = 0; k < 600 && dirt.Count < Many[kind]; k++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rng.NextDouble()) * R;
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (dirt.Any(o => Vector2.Distance(o.rectTransform.anchoredPosition, p) < 34f - k * 0.05f)) continue;
                float s = 38f + (float)rng.NextDouble() * 26f;
                var d = Pic(area, "wash_grime", p, new Vector2(s, s * 0.86f), new Color(1, 1, 1, 0.95f));
                d.rectTransform.localRotation = Quaternion.Euler(0, 0, rng.Next(360));
                dirt.Add(d);
                left.Add(Tough[kind]);
            }
            total = dirt.Count;
            shine = Pic(area, "ui_white", new Vector2(-400, 0), new Vector2(30, 216), new Color(1, 1, 1, 0));
            shine.rectTransform.localRotation = Quaternion.Euler(0, 0, -20);
            sponge = Pic(area, "wash_sponge", new Vector2(180, -90), new Vector2(76, 58), Color.white);
            at = new Vector2(180, -90);
            mouse = Keys.MousePos;
        }

        protected override void Tick(float dt)
        {
            t += dt;
            if (Won)
            {
                shine.rectTransform.anchoredPosition += new Vector2(760f * dt, 0);
                shine.color = new Color(1, 1, 1, Mathf.Clamp01(1.3f - Mathf.Abs(shine.rectTransform.anchoredPosition.x) / 130f) * 0.45f); // 只在盤子上發亮
                if (carve != null) carve.color = new Color(0.45f, 0.5f, 0.6f, 1f);
                return;
            }
            var from = at;
            bool rub = false;
            if (Keys.MouseDown) held = true;
            else if (!Keys.MouseHeld) held = false;
            var arrow = new Vector2((Keys.Right ? 1 : 0) - (Keys.Left ? 1 : 0), (Keys.Up ? 1 : 0) - (Keys.Down ? 1 : 0));
            if (arrow.sqrMagnitude > 0.01f) { at += arrow.normalized * 340f * dt; rub = true; mouse = Keys.MousePos; }
            else if (held || (Keys.MousePos - mouse).sqrMagnitude > 4f)
            {
                Vector2 p;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, Keys.MousePos, null, out p)) at = p - area.rect.center;
                rub = held;
                mouse = new Vector2(-9999, 0); // 用過滑鼠就一直跟著滑鼠
            }
            at = new Vector2(Mathf.Clamp(at.x, -280, 280), Mathf.Clamp(at.y, -145, 145));
            float moved = Mathf.Min(Vector2.Distance(from, at), 60f);
            sponge.rectTransform.anchoredPosition = at;
            sponge.rectTransform.localScale = Vector3.one * (rub ? 0.94f : 1.04f);
            sponge.rectTransform.localRotation = Quaternion.Euler(0, 0, rub ? Mathf.Sin(t * 22f) * 5f : 0);
            if (rub && moved > 0.4f)
            {
                scrub -= dt;
                bool hit = false;
                for (int i = 0; i < dirt.Count; i++)
                {
                    if (left[i] <= 0) continue;
                    float d = DistToPath(dirt[i].rectTransform.anchoredPosition, from, at);
                    if (d > 46f) continue;
                    hit = true;
                    left[i] -= moved * 0.0085f;
                    dirt[i].color = new Color(1, 1, 1, Mathf.Clamp01(left[i] / Tough[kind]) * 0.95f);
                    if (left[i] <= 0) { dirt[i].gameObject.SetActive(false); Sfx.Play("pickup", 0.35f, 1.2f + 0.02f * (total - left.Count(x => x > 0)), 0.03f); }
                }
                if (scrub <= 0) { scrub = 0.14f; Sfx.Play("till", hit ? 0.45f : 0.2f, hit ? 1.5f : 1.9f); }
            }
            int n = left.Count(x => x > 0);
            if (carve != null) carve.color = new Color(0.45f, 0.5f, 0.6f, 0.8f * (1f - n / (float)total));
            info.text = "還有 " + n + " 個地方";
            if (n == 0) Win("亮晶晶！", 1.2f);
        }

        static float DistToPath(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float k = ab.sqrMagnitude < 0.01f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * k);
        }
    }

    /// <summary>v0.75 小鍋的檢查器（第 1 章）：四顆燈照順序亮，照著按回去。每一段兩輪，第二輪多一個。</summary>
    public class SimonPanel : MiniPanel
    {
        static readonly int[] First = { 3, 4, 5 };
        static readonly string[] Color4 = { "#ff7a6a", "#ffd24a", "#7dff95", "#6ab8ff" };
        static readonly float[] Pitch = { 1.5f, 1.25f, 0.84f, 1f };
        static readonly Vector2[] Pos = { new Vector2(0, 88), new Vector2(118, 0), new Vector2(0, -88), new Vector2(-118, 0) }; // 上右下左

        readonly Image[] lamp = new Image[4];
        readonly float[] lit = new float[4];
        readonly List<int> seq = new List<int>();
        Image face;
        int len, step, shown, miss;
        float wait;
        bool showing;

        protected override string Title { get { return "小鍋的檢查器　第 " + (kind + 1) + " 段聲音"; } }
        protected override string Tip { get { return "看燈亮的順序，再照順序按一次。"; } }
        protected override string KeysText { get { return "用滑鼠點燈，或用方向鍵按上、右、下、左"; } }
        protected override float AreaHeight { get { return 320f; } }

        public static void Open(Transform parent, int kind, Action done) { Make<SimonPanel>(parent, Mathf.Clamp(kind, 0, 2), done); }

        protected override void Build()
        {
            area.GetComponent<Image>().color = GameState.Hex("#1a2134");
            face = Pic(area, "portrait_kettle", Vector2.zero, new Vector2(96, 96), Color.white);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                Pic(area, "beep_ring", Pos[i], new Vector2(96, 96), Color.white);
                lamp[i] = Pic(area, "beep_lamp", Pos[i], new Vector2(80, 80), Dim(i), true);
                OnClick(lamp[i], () => Press(k));
            }
            var rng = new System.Random(GameState.Slot * 59 + kind * 23 + GameState.Day);
            for (int i = 0; i < First[kind] + 1; i++)
            {
                int c = rng.Next(4);
                if (i > 1 && c == seq[i - 1] && c == seq[i - 2]) c = (c + 1) % 4; // 不要連三次一樣
                seq.Add(c);
            }
            len = First[kind];
            Replay(1f);
        }

        static Color Dim(int i) { return Color.Lerp(GameState.Hex(Color4[i]), Color.black, 0.68f); }

        void Replay(float delay) { showing = true; shown = 0; step = 0; wait = delay; }

        void Flash(int i, float dur)
        {
            lit[i] = dur;
            Sfx.Play("ding", 0.6f, Pitch[i]);
        }

        void Press(int i)
        {
            if (Won || showing) return;
            Flash(i, 0.28f);
            if (seq[step] != i)
            {
                miss++;
                Sfx.Play("angry", 0.4f, 1.4f);
                Replay(1.1f);
                info.text = "<color=#ff8a7a>嗶？不是這個。再看一次。</color>";
                return;
            }
            step++;
            if (step < len) return;
            if (len >= seq.Count) { Win(miss == 0 ? "一次就對！嗶嗶嗶！" : "找回來了！", 1.2f); return; }
            len = seq.Count;
            info.text = "對了！再長一點。";
            Replay(1.2f);
        }

        protected override void Tick(float dt)
        {
            for (int i = 0; i < 4; i++)
            {
                lit[i] -= dt;
                bool on = lit[i] > 0;
                lamp[i].color = on ? GameState.Hex(Color4[i]) : Dim(i);
                lamp[i].rectTransform.localScale = Vector3.one * (on ? 1.1f : 1f);
            }
            face.rectTransform.anchoredPosition = new Vector2(0, lit.Any(x => x > 0) ? 5 : 0);
            if (Won) return;
            if (showing)
            {
                wait -= dt;
                if (wait > 0) return;
                if (shown >= len) { showing = false; info.text = "換你了"; return; }
                if (shown == 0) info.text = "看好了……";
                Flash(seq[shown], 0.42f);
                shown++;
                wait = shown >= len ? 0.6f : 0.62f;
                return;
            }
            if (step > 0) info.text = "按對 " + step + "／" + len;
            var s = Step();
            if (s.y > 0) Press(0);
            else if (s.x > 0) Press(1);
            else if (s.y < 0) Press(2);
            else if (s.x < 0) Press(3);
        }
    }

    /// <summary>v0.75 糊掉的訂位表（第 1 章）：照每個人說過的話排座位。點兩張椅子就會換人坐。</summary>
    public class SeatPanel : MiniPanel
    {
        // 0～2＝第 1 章的訂位表，3～5＝v0.78 第 10 章的晚宴座位
        static readonly string[][] AllNames =
        {
            new[] { "隊長", "阿嵐", "小伍", "老丁", "莎莎" },
            new[] { "蘇團長", "長老", "維克多", "小豆" },
            new[] { "葛雷", "鍋巴", "露露", "韓副官", "石伯" },
            new[] { "莉亞", "阿德", "芮塔", "布洛克", "咕嚕" },
        };
        static readonly string[][] AllPics =
        {
            null,
            new[] { "World/Portraits/deleg", "portrait_elder", "portrait_victor", "World/Portraits/town_kid" },
            new[] { "portrait_gray", "World/Portraits/town_chef", "World/Portraits/vil_lulu", "World/Portraits/town_officer", "World/Portraits/vil_shi" },
            new[] { "portrait_lia", "portrait_ade", "World/Portraits/town_mechanic", "World/Portraits/town_miner", "World/Portraits/town_alien" },
        };
        string[] Names { get { return AllNames[kind < 3 ? 0 : kind - 2]; } }
        string[] Pics { get { return AllPics[kind < 3 ? 0 : kind - 2]; } }
        static readonly string[] Tint = { "#ffffff", "#9fe6ff", "#ffe08a", "#ffb08a", "#e0b8ff" };

        /// <summary>一句話和它的條件（s[人]＝坐第幾張，0 是門口；n＝幾張椅子）。</summary>
        public class Clue { public int Who; public string Text; public Func<int[], int, bool> Ok; }
        static Clue C(int who, string text, Func<int[], int, bool> ok) { return new Clue { Who = who, Text = text, Ok = ok }; }

        public static readonly int[] People = { 3, 4, 5, 4, 5, 5 };
        public static readonly Clue[][] Clues =
        {
            new[]
            {
                C(1, "我要靠窗。軌道站的窗戶，只有盤子那麼大。", (s, n) => s[1] == n - 1),
                C(0, "門口會冷，我不坐。", (s, n) => s[0] != 0),
                C(2, "我坐哪裡都可以！真的都可以！", (s, n) => true),
            },
            new[]
            {
                C(2, "我最後才到，坐門口就好。", (s, n) => s[2] == 0),
                C(3, "我的兩邊都要有人，這樣講笑話才有人聽。", (s, n) => s[3] > 0 && s[3] < n - 1),
                C(0, "我坐老丁旁邊。他講太久，我會踢他。", (s, n) => Mathf.Abs(s[0] - s[3]) == 1),
                C(1, "不要坐老丁旁邊。他昨天講了四個企鵝的笑話。", (s, n) => Mathf.Abs(s[1] - s[3]) > 1),
            },
            new[]
            {
                C(2, "我要坐正中間，兩邊講話我都聽得到。", (s, n) => s[2] == n / 2),
                C(1, "離老丁越遠越好。拜託。", (s, n) => Mathf.Abs(s[1] - s[3]) == n - 1),
                C(4, "我跟阿嵐同一間寢室，坐她旁邊就好。", (s, n) => Mathf.Abs(s[4] - s[1]) == 1),
                C(3, "我坐門口，先跟每個進來的人打招呼。", (s, n) => s[3] == 0),
                C(0, "……剩下的那張給我。", (s, n) => true),
            },
            // v0.78 晚宴
            new[]
            {
                C(1, "我的眼睛，怕窗邊的光。", (s, n) => s[1] != n - 1),
                C(3, "我要坐長老旁邊！我要幫長老吹湯！", (s, n) => Mathf.Abs(s[3] - s[1]) == 1),
                C(0, "我坐能看見整間店的位子。門口就好。", (s, n) => s[0] == 0),
                C(2, "不要排在團長旁邊。我以前，跟他報告過數字。", (s, n) => Mathf.Abs(s[2] - s[0]) > 1),
                C(1, "那個廚師，坐我旁邊。他的手，在發抖。", (s, n) => Mathf.Abs(s[1] - s[2]) == 1),
            },
            new[]
            {
                C(1, "我要坐葛雷旁邊！我要看他寫什麼！", (s, n) => Mathf.Abs(s[1] - s[0]) == 1),
                C(0, "……離廚房近一點。最靠窗的那張。", (s, n) => s[0] == n - 1),
                C(4, "我走得慢。門口，不用走。", (s, n) => s[4] == 0),
                C(2, "石伯的攤位費，還欠我。我坐他旁邊。", (s, n) => Mathf.Abs(s[2] - s[4]) == 1),
                C(3, "依照守則，我坐哪裡都可以。……是我自己加的。", (s, n) => true),
            },
            new[]
            {
                C(2, "不要跟阿德坐一起。他會拿我的麵包。", (s, n) => Mathf.Abs(s[2] - s[1]) > 1),
                C(1, "我要坐芮塔的……對面？沒有對面？那隔一個人就好。", (s, n) => Mathf.Abs(s[1] - s[2]) == 2),
                C(3, "……最邊邊。哪一邊都行。", (s, n) => s[3] == 0 || s[3] == n - 1),
                C(4, "咕嚕要坐正中間！兩邊的菜都聞得到！", (s, n) => s[4] == n / 2),
                C(0, "我坐門口。有事的話，我先站起來。", (s, n) => s[0] == 0),
            },
        };

        int n, cur, pick = -1;
        int[] who; // 第 i 張椅子坐誰
        readonly List<Vector2> at = new List<Vector2>();
        Image[] chair, body;
        Text[] label, clueText;

        protected override string Title { get { return kind >= 3 ? "晚宴的座位　第 " + (kind - 2) + " 桌" : "糊掉的訂位表　第 " + (kind + 1) + " 桌"; } }
        protected override string Tip { get { return "左邊靠門口，右邊靠窗。照大家說的話，把座位換好。"; } }
        protected override string KeysText { get { return "點兩張椅子就換人坐，或用方向鍵選、" + Ui.Key("空白鍵") + " 拿起來／放下"; } }
        protected override float Width { get { return 760f; } }
        protected override float AreaHeight { get { return 190f + Mathf.Max(People[Mathf.Clamp(kind, 0, 5)], Clues[Mathf.Clamp(kind, 0, 5)].Length) * 32f; } }

        public static void Open(Transform parent, int kind, Action done) { Make<SeatPanel>(parent, Mathf.Clamp(kind, 0, 5), done); }

        /// <summary>椅子上的人 → 每個人坐第幾張。</summary>
        static int[] SeatOf(int[] who) { var s = new int[who.Length]; for (int i = 0; i < who.Length; i++) s[who[i]] = i; return s; }
        public static bool Solved(int kind, int[] who) { var s = SeatOf(who); return Clues[kind].All(c => c.Ok(s, who.Length)); }

        protected override void Build()
        {
            n = People[kind];
            var rng = new System.Random(GameState.Slot * 17 + kind * 5 + 3);
            who = Enumerable.Range(0, n).ToArray();
            // 開始的時候，成立的條件越少越好（至少要換兩次）
            for (int t = 0, best = 99; t < 60; t++)
            {
                var o = Enumerable.Range(0, n).OrderBy(x => rng.Next()).ToArray();
                var s = SeatOf(o);
                int ok = Clues[kind].Count(c => c.Ok(s, n));
                if (Solved(kind, o) || ok >= best) continue;
                best = ok;
                who = o;
            }
            float h = AreaHeight, gap = 132f, top = h / 2f - 92f;
            chair = new Image[n]; body = new Image[n]; label = new Text[n];
            for (int i = 0; i < n; i++)
            {
                int k = i;
                var p = new Vector2((i - (n - 1) / 2f) * gap, top);
                at.Add(p);
                chair[i] = Pic(area, "ui_white", p, new Vector2(118, 128), GameState.Hex("#22304e"), true);
                OnClick(chair[i], () => { cur = k; Touch(k); });
                body[i] = Pic(chair[i].transform, "cust_astro", new Vector2(0, 12), Pics == null ? new Vector2(60, 90) : new Vector2(84, 84), Color.white);
                label[i] = Ui.Label(chair[i].transform, "", 20, Color.white, false, TextAnchor.MiddleCenter);
                Ui.Place(label[i].rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(116, 26));
            }
            foreach (var e in new[] { 0, n - 1 })
            {
                var l = Ui.Label(area, e == 0 ? "門口" : "窗邊", 17, GameState.Hex("#8a93a8"), false, TextAnchor.MiddleCenter);
                Ui.Place(l.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at[e] + new Vector2(0, 78), new Vector2(110, 24));
            }
            clueText = new Text[Clues[kind].Length];
            for (int i = 0; i < clueText.Length; i++)
            {
                clueText[i] = Ui.Label(area, "", 19, Color.white, false, TextAnchor.MiddleLeft);
                Ui.Place(clueText[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, top - 92 - i * 32), new Vector2(690, 30));
            }
            Refresh();
        }

        void Refresh()
        {
            var s = SeatOf(who);
            int ok = 0;
            for (int i = 0; i < n; i++)
            {
                if (Pics == null) body[i].color = GameState.Hex(Tint[who[i]]);
                else Face(body[i], Pics[who[i]]);
                label[i].text = Names[who[i]];
            }
            for (int i = 0; i < clueText.Length; i++)
            {
                var c = Clues[kind][i];
                bool y = c.Ok(s, n);
                if (y) ok++;
                clueText[i].text = (y ? "<color=#7dff95>■</color> " : "<color=#5a6480>□</color> ") + "<color=" + Tint[c.Who] + ">" + Names[c.Who] + "</color>：「" + c.Text + "」";
            }
            info.text = ok + "／" + clueText.Length + " 個人滿意";
            if (ok == clueText.Length) Win("大家都坐好了！", 1.4f);
        }

        static void Face(Image img, string path)
        {
            var s = path.StartsWith("World/") ? WorldArt.Get(path.Substring(6)) : Art.IconSprite(path);
            if (s != null) img.sprite = s;
            img.preserveAspect = true;
        }

        void Touch(int i)
        {
            if (Won) return;
            if (pick < 0) { pick = i; Sfx.Play("click", 0.7f, 1.2f); return; }
            if (pick != i)
            {
                int o = who[i];
                who[i] = who[pick];
                who[pick] = o;
                Sfx.Play("click", 0.9f, 0.8f);
            }
            pick = -1;
            Refresh();
        }

        protected override void Tick(float dt)
        {
            for (int i = 0; i < n; i++)
            {
                chair[i].color = i == pick ? GameState.Hex("#8a7430") : i == cur && !Won ? GameState.Hex("#3f6ea8") : GameState.Hex("#22304e");
                body[i].rectTransform.anchoredPosition = new Vector2(0, i == pick ? 22 : 12);
            }
            if (Won) return;
            var s = Step();
            if (s != Vector2Int.zero) cur = Nearest(at, cur, s);
            if (Keys.ActionPressed || Keys.UsePressed) Touch(cur);
        }
    }

    /// <summary>v0.75 跟地球說早安（第 1 章）：訊號一直在動，讓圓圈追著它，追到訊號滿格。追丟了只會慢慢掉，不會失敗。</summary>
    public class TrackPanel : MiniPanel
    {
        static readonly string[] Who = { "軌道站", "地球", "？？？" };
        static readonly string[] Icon = { "sky_station", "sky_earth", "sky_unknown" };
        static readonly float[] Need = { 5f, 6f, 7.3f }, Catch = { 48f, 42f, 40f };

        Image dot, ring;
        Vector2 at, mouse;
        float t, got, lost;
        readonly List<Image> star = new List<Image>();

        protected override string Title { get { return "大天線　對準" + Who[kind]; } }
        protected override string Tip { get { return kind == 0 ? "軌道站飛得很快，不過離我們很近。" : kind == 1 ? "地球很遠，只有一個小點。慢慢追。" : "……這個訊號，不是從天上來的。"; } }
        protected override string KeysText { get { return "用滑鼠，或用方向鍵移動圓圈"; } }
        protected override float AreaHeight { get { return 330f; } }

        public static void Open(Transform parent, int kind, Action done) { Make<TrackPanel>(parent, Mathf.Clamp(kind, 0, 2), done); }

        protected override void Build()
        {
            var rng = new System.Random(77 + kind);
            area.GetComponent<Image>().color = GameState.Hex(kind == 2 ? "#1c0e10" : "#0a0f1e");
            for (int i = 0; i < 46; i++)
            {
                var c = kind == 2 ? GameState.Hex(i % 3 == 0 ? "#5a2c22" : "#3a1c1a") : new Color(0.8f, 0.88f, 1f, 0.15f + (float)rng.NextDouble() * 0.5f);
                star.Add(Pic(area, "ui_white", new Vector2((float)rng.NextDouble() * 600f - 300f, (float)rng.NextDouble() * 310f - 155f), Vector2.one * (kind == 2 ? rng.Next(4, 12) : rng.Next(2, 5)), c));
            }
            dot = Pic(area, Icon[kind], Path(0), new Vector2(40, 40), Color.white);
            ring = Pic(area, "rune_ring", Vector2.zero, Vector2.one * Catch[kind] * 2f, Ui.Cyan);
            mouse = Keys.MousePos;
        }

        /// <summary>訊號走的路：軌道站來回飛、地球畫八字、第三個往下沉，每 7.3 秒震一下。</summary>
        Vector2 Path(float s)
        {
            if (kind == 0) return new Vector2(Mathf.Sin(s * 0.95f) * 225f, 40f + Mathf.Sin(s * 1.9f + 0.6f) * 52f);
            if (kind == 1) return new Vector2(Mathf.Sin(s * 0.62f) * 205f + Mathf.Sin(s * 1.7f) * 34f, Mathf.Sin(s * 1.24f) * 88f);
            float beat = Mathf.Repeat(s, 2.43f);
            return new Vector2(Mathf.Sin(s * 0.8f) * 130f + Mathf.Sin(s * 40f) * 9f * Mathf.Exp(-beat * 5f), 90f - (190f - Mathf.Abs(Mathf.Repeat(s * 34f, 380f) - 190f)));
        }

        protected override void Tick(float dt)
        {
            t += dt;
            var p = Path(t);
            dot.rectTransform.anchoredPosition = p;
            if (kind == 2)
            {
                float b = Mathf.Repeat(t, 2.43f);
                if (b < dt && !Won) Sfx.Play("heartbeat", 0.8f);
                dot.rectTransform.localScale = Vector3.one * (1f + 0.5f * Mathf.Exp(-b * 4f));
            }
            var arrow = new Vector2((Keys.Right ? 1 : 0) - (Keys.Left ? 1 : 0), (Keys.Up ? 1 : 0) - (Keys.Down ? 1 : 0));
            if (arrow.sqrMagnitude > 0.01f) { at += arrow.normalized * 330f * dt; mouse = Keys.MousePos; }
            else if ((Keys.MousePos - mouse).sqrMagnitude > 4f)
            {
                Vector2 m;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, Keys.MousePos, null, out m)) at = Vector2.MoveTowards(at, m - area.rect.center, 620f * dt);
                mouse = new Vector2(-9999, 0);
            }
            at = new Vector2(Mathf.Clamp(at.x, -290, 290), Mathf.Clamp(at.y, -150, 150));
            ring.rectTransform.anchoredPosition = at;
            if (Won) return;
            bool ok = Vector2.Distance(at, p) < Catch[kind];
            lost = ok ? 0 : lost + dt;
            got = Mathf.Clamp(got + (ok ? dt : lost > 0.35f ? -dt * 0.5f : 0), 0, Need[kind]);
            if (ok) Sfx.Play("click", 0.25f, 0.9f + got / Need[kind], 0.16f);
            ring.color = ok ? GameState.Hex("#7dff95") : Ui.Cyan;
            info.text = "訊號 " + Bars(got / Need[kind], 10) + (ok ? "　對準了，跟著它！" : "　把圓圈移到訊號上");
            if (got >= Need[kind]) Win(kind == 2 ? "……咚。" : "接上了！", 1.2f);
        }
    }
}
