using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.73 忘不掉的味道（第 4 章）：葛雷只記得味道的順序。排出幾樣食材讓他嚐，他會說對了幾樣、其中幾樣順序也對。
    /// 沒有次數限制；試越少次聲望越多，試太多次他會想起第一樣是什麼。
    /// </summary>
    public class TastePanel : MiniPanel
    {
        static readonly string[] Foods = { "tomato", "potato", "wheat", "fungus", "strawberry", "ice" };
        static readonly int[] Slots = { 3, 3, 4 }, Kinds = { 4, 6, 6 };
        static readonly string[] Name = { "第一口", "第二口", "最後一口" };
        const int Rows = 5;

        string[] secret;
        readonly List<string> guess = new List<string>();
        readonly List<Image> slot = new List<Image>();
        readonly Image[,] past = new Image[Rows, 4];
        readonly Text[] says = new Text[Rows];
        readonly List<KeyValuePair<string[], string>> log = new List<KeyValuePair<string[], string>>();
        int tries;
        Action<int> scored;

        protected override string Title { get { return "忘不掉的味道　" + Name[kind]; } }
        protected override string Tip { get { return "排出 " + Slots[kind] + " 樣食材的順序。葛雷會告訴你，對了幾樣、順序對了幾樣。"; } }
        protected override string KeysText { get { return "點食材放進去，點上面的格子拿掉"; } }
        protected override float Width { get { return 680f; } }
        protected override float AreaHeight { get { return 236f; } }

        public static void Open(Transform parent, int kind, Action<int> done)
        {
            TastePanel p = null;
            p = Make<TastePanel>(parent, Mathf.Clamp(kind, 0, 2), () => p.scored(p.tries));
            if (p != null) p.scored = done;
        }

        /// <summary>對了幾樣、順序也對幾樣（同一樣食材不會重複出現）。</summary>
        public static void Judge(IList<string> secret, IList<string> g, out int right, out int place)
        {
            right = g.Count(x => secret.Contains(x));
            place = 0;
            for (int i = 0; i < g.Count; i++) if (g[i] == secret[i]) place++;
        }

        protected override void Build()
        {
            var rng = new System.Random(GameState.Slot * 211 + kind * 29 + 3);
            secret = Foods.Take(Kinds[kind]).OrderBy(x => rng.Next()).Take(Slots[kind]).ToArray();
            for (int r = 0; r < Rows; r++)
            {
                float y = 94f - r * 44f;
                for (int i = 0; i < Slots[kind]; i++) past[r, i] = Pic(area, "ui_white", new Vector2(-280 + i * 46, y), new Vector2(38, 38), Color.clear);
                says[r] = Ui.Label(area, "", 19, null, false, TextAnchor.MiddleLeft);
                Ui.Place(says[r].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(-82, y), new Vector2(390, 38));
            }
            var row = Ui.Row(box.transform, 10);
            row.childAlignment = TextAnchor.MiddleCenter;
            for (int i = 0; i < Slots[kind]; i++)
            {
                int k = i;
                var cellBg = Ui.Image(row.transform, "ui_white", GameState.Hex("#2a3a60"));
                Ui.Size(cellBg, 62, 62);
                OnClick(cellBg, () => { if (!Won && k < guess.Count) { guess.RemoveAt(k); Sfx.Play("click", 0.6f, 0.8f); Refresh(); } });
                slot.Add(Pic(cellBg.transform, "ui_white", Vector2.zero, new Vector2(50, 50), Color.clear));
            }
            Ui.Size(Ui.Button(row.transform, "請他嚐嚐", Taste, 20), 150, 52);
            var foods = Ui.Row(box.transform, 10);
            foods.childAlignment = TextAnchor.MiddleCenter;
            foreach (var id in Foods.Take(Kinds[kind]))
            {
                var f = id;
                var b = Ui.Button(foods.transform, "", () => Add(f), 16);
                Ui.Size(b, 76, 76);
                Pic(b.transform, WorldOverlays.IconOf(f), new Vector2(0, 8), new Vector2(40, 40), Color.white).preserveAspect = true;
                var l = Ui.Label(b.transform, GameState.ItemName(f).Replace("火星", "").Replace("紅土", "").Replace("霜晶", "").Replace("地底", ""), 14, null, false, TextAnchor.MiddleCenter);
                Ui.Place(l.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 5), new Vector2(74, 18));
            }
            Refresh();
        }

        void Add(string id)
        {
            if (Won || guess.Contains(id) || guess.Count >= Slots[kind]) return;
            guess.Add(id);
            Refresh();
        }

        void Show(Image i, string id)
        {
            i.sprite = Art.IconSprite(WorldOverlays.IconOf(id));
            i.preserveAspect = true;
            i.color = Color.white;
        }

        void Refresh()
        {
            for (int i = 0; i < slot.Count; i++)
                if (i < guess.Count) Show(slot[i], guess[i]); else slot[i].color = Color.clear;
            for (int r = 0; r < Rows; r++)
            {
                int k = log.Count - 1 - r;
                for (int i = 0; i < Slots[kind]; i++)
                    if (k >= 0) Show(past[r, i], log[k].Key[i]); else past[r, i].color = Color.clear;
                says[r].text = k >= 0 ? log[k].Value : "";
            }
            if (!Won) info.text = tries >= 7 ? "葛雷：「我想起來了……第一口，是" + GameState.ItemName(secret[0]) + "。」" : guess.Count < Slots[kind] ? "還差 " + (Slots[kind] - guess.Count) + " 樣" : "排好了，請他嚐嚐看";
        }

        void Taste()
        {
            if (Won || guess.Count < Slots[kind]) return;
            tries++;
            int right, place;
            Judge(secret, guess, out right, out place);
            log.Add(new KeyValuePair<string[], string>(guess.ToArray(), "對了 " + Ui.Y(right + "") + " 樣，順序對 " + Ui.C(place + "") + " 樣"));
            bool ok = place == Slots[kind];
            guess.Clear();
            Refresh();
            if (ok) { Win("「……就是這個。」", 1.3f); return; }
            Sfx.Play("cook", 0.7f, 1f + right * 0.08f);
        }

        protected override void Tick(float dt)
        {
            if (Won) return;
            int n = Keys.NumberPressed;
            if (n >= 1 && n <= Kinds[kind]) Add(Foods[n - 1]);
            if (Keys.ActionPressed) Taste();
        }
    }

    /// <summary>v0.73 報告裡的照片（第 4 章）：移動取景框，把走來走去的人框在正中間按快門。</summary>
    public class PhotoPanel : MiniPanel
    {
        const float WIDE = 600f, TALL = 300f, FW = 190f, FH = 150f;
        static readonly string[] Name = { "第一天住的地方", "種東西的地方", "吃飯的地方", "什麼都沒有的外面", "工作坊前面的兩個人", "溫室裡的三個人", "餐館門口的所有人" }; // 4～6＝v0.78 第 10 章的合照
        static readonly string[] Sky = { "#6a3a4a", "#5a4658", "#6a4038", "#8a4a3a", "#5a4048", "#48585a", "#6a3848" }, Sand = { "#a8583a", "#9a5236", "#a4563a", "#b86440", "#985038", "#8a5a3a", "#a4563a" };
        static readonly string[] Build2 = { "Objects/home", "Objects/greenhouse_a", "Objects/diner", null, "Objects/workshop", "Objects/greenhouse_a", "Objects/diner" };
        static readonly string[] Who = { "Chars/npc_lia_0", "Chars/town_farmer", "Chars/town_miner", "Chars/npc_gray_0", "Chars/town_mechanic", "Chars/town_kid", "Chars/npc_lia_0" };
        /// <summary>v0.78 合照：跟在主角旁邊一起走的人。</summary>
        static readonly string[][] With = { null, null, null, null, new[] { "Chars/npc_ade_0" }, new[] { "Chars/town_farmer", "Chars/npc_mira_0" }, new[] { "Chars/npc_kettle_0", "Chars/town_miner", "Chars/npc_elder_0", "Chars/town_alien" } };
        static readonly float[] Off = { -42f, 42f, -84f, 84f };
        RectTransform[] others = new RectTransform[0];
        static readonly float[] Speed = { 70f, 95f, 120f, 150f, 110f, 165f, 130f };

        RectTransform man, frame;
        readonly Image[] edge = new Image[4];
        Image shutter;
        Vector2 at = new Vector2(-150, 30);
        float mx, dir = 1f, idle, t, flash, msgT;
        string msg = "";

        protected override string Title { get { return kind >= 4 ? "還沒有拍過的照片　" + (kind - 3) + "／3" : "報告裡的照片　" + (kind + 1) + "／4"; } }
        protected override string Tip { get { return Name[kind] + "。等人走到框框中間，再按快門。"; } }
        protected override string KeysText { get { return Ui.Key("WASD") + " 移動框框　" + Ui.Key("空白鍵") + " 按快門"; } }
        protected override float Width { get { return 660f; } }
        protected override float AreaHeight { get { return TALL; } }

        public static void Open(Transform parent, int kind, Action done) { Make<PhotoPanel>(parent, Mathf.Clamp(kind, 0, 6), done); }

        Image World(string path, Vector2 feet, float scale)
        {
            var s = WorldArt.Get(path);
            var i = Pic(area, "ui_white", Vector2.zero, Vector2.one, Color.white);
            i.sprite = s;
            float w = s != null ? s.rect.width : 48, h = s != null ? s.rect.height : 48;
            Ui.Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), feet, new Vector2(w, h) * scale);
            return i;
        }

        protected override void Build()
        {
            Pic(area, "ui_white", Vector2.zero, new Vector2(WIDE + 24, TALL), GameState.Hex(Sky[kind]));
            Pic(area, "ui_white", new Vector2(0, 40), new Vector2(WIDE + 24, 90), Color.Lerp(GameState.Hex(Sky[kind]), GameState.Hex("#ffb070"), 0.35f));
            if (kind == 3) Pic(area, "ui_white", new Vector2(170, 78), new Vector2(26, 26), GameState.Hex("#d8ecff")); // 火星的太陽，小小的、藍白色
            Pic(area, "ui_white", new Vector2(0, -92), new Vector2(WIDE + 24, 130), GameState.Hex(Sand[kind]));
            if (Build2[kind] != null)
            {
                var s = WorldArt.Get(Build2[kind]);
                World(Build2[kind], new Vector2(20, -48), s == null ? 1f : Mathf.Min(1.05f, 340f / s.rect.width, 180f / s.rect.height));
            }
            else for (int i = 0; i < 3; i++) World("Objects/boulder", new Vector2(-220 + i * 190, -40 - i * 12), 0.8f);
            if (With[kind] != null) { others = new RectTransform[With[kind].Length]; for (int i = 0; i < others.Length; i++) others[i] = World(With[kind][i], new Vector2(-200 + Off[i], -90), 1.2f).rectTransform; }
            man = World(Who[kind], new Vector2(-200, -96), 1.35f).rectTransform;
            frame = Ui.Rect(area, "frame");
            Ui.Place(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, new Vector2(FW, FH));
            edge[0] = Pic(frame, "ui_white", new Vector2(0, FH / 2), new Vector2(FW, 4), Color.white);
            edge[1] = Pic(frame, "ui_white", new Vector2(0, -FH / 2), new Vector2(FW, 4), Color.white);
            edge[2] = Pic(frame, "ui_white", new Vector2(-FW / 2, 0), new Vector2(4, FH), Color.white);
            edge[3] = Pic(frame, "ui_white", new Vector2(FW / 2, 0), new Vector2(4, FH), Color.white);
            shutter = Pic(area, "ui_white", Vector2.zero, new Vector2(WIDE + 24, TALL), Color.clear);
            mx = -200;
        }

        /// <summary>框框中心離人多遠（橫的比較重要）。</summary>
        float Miss { get { var c = new Vector2(mx, -96 + 50); return Mathf.Max(Mathf.Abs(at.x - c.x), Mathf.Abs(at.y - c.y) * 0.7f); } }

        protected override void Tick(float dt)
        {
            flash = Mathf.Max(0, flash - dt * 3f);
            shutter.color = new Color(1, 1, 1, flash);
            if (Won) return;
            t += dt;
            msgT -= dt;
            if (idle > 0) idle -= dt;
            else
            {
                mx += dir * Speed[kind] * dt;
                if (Mathf.Abs(mx) > 235f) { mx = Mathf.Clamp(mx, -235f, 235f); dir = -dir; idle = 0.5f; }
                else if (Mathf.Sin(t * 1.7f) > 0.995f) { idle = 0.7f; if (Mathf.Sin(t * 5f) > 0) dir = -dir; }
            }
            man.anchoredPosition = new Vector2(mx, -96 + (idle > 0 ? 0 : Mathf.Abs(Mathf.Sin(t * 9f)) * 5f));
            man.localScale = new Vector3(dir < 0 ? -1 : 1, 1, 1);
            for (int i = 0; i < others.Length; i++)
            {
                others[i].anchoredPosition = new Vector2(mx + Off[i], -90 + (idle > 0 ? 0 : Mathf.Abs(Mathf.Sin(t * 9f + 1f + i)) * 5f));
                others[i].localScale = man.localScale;
            }
            float v = 230f * dt;
            at += new Vector2((Keys.Right ? v : 0) - (Keys.Left ? v : 0), (Keys.Up ? v : 0) - (Keys.Down ? v : 0));
            at = new Vector2(Mathf.Clamp(at.x, -220, 220), Mathf.Clamp(at.y, -75, 75));
            frame.anchoredPosition = at + new Vector2(Mathf.Sin(t * 2.3f), Mathf.Cos(t * 1.9f)) * 3f; // 手會抖
            bool ok = Miss < 34f;
            foreach (var e in edge) e.color = ok ? GameState.Hex("#7dff95") : Color.white;
            info.text = msgT > 0 ? msg : ok ? "就是現在！" : "把人框進來";
            if (!Keys.ActionPressed && !Keys.UsePressed) return;
            flash = 0.9f;
            Sfx.Play("click", 1f, 1.6f);
            if (ok) { Win(Miss < 14f ? "拍得真好！" : "拍到了！", 1.1f); return; }
            msg = Miss < 90f ? "<color=#ff8a7a>差一點，切到半個人了</color>" : "<color=#ff8a7a>拍到一根手指……再一張</color>";
            msgT = 1.6f;
        }
    }

    /// <summary>v0.73 拼起來的地圖（第 5 章）：點兩塊就交換位置，把長老的三層地圖拼好。</summary>
    public class JigsawPanel : MiniPanel
    {
        static readonly int[] PW = { 3, 4, 4 }, PH = { 2, 2, 3 };
        static readonly string[] Name = { "冰", "火", "心" };
        const float WIDE = 480f, TALL = 300f;

        int w, h, cur, pick = -1;
        int[] order; // 第 i 格現在放的是第幾塊
        RawImage[] piece;
        Image[] frame;
        readonly List<Vector2> at = new List<Vector2>();

        protected override string Title { get { return "拼起來的地圖　第 " + (kind + 1) + " 層「" + Name[kind] + "」"; } }
        protected override string Tip { get { return "點兩塊，就會交換位置。"; } }
        protected override string KeysText { get { return "用滑鼠點，或方向鍵選、" + Ui.Key("空白鍵") + " 拿起來／放下"; } }
        protected override float Width { get { return 580f; } }
        protected override float AreaHeight { get { return TALL + 24f; } }

        public static void Open(Transform parent, int kind, Action done) { Make<JigsawPanel>(parent, Mathf.Clamp(kind, 0, 2), done); }

        protected override void Build()
        {
            w = PW[kind];
            h = PH[kind];
            int n = w * h;
            var rng = new System.Random(GameState.Slot * 13 + kind * 7 + 1);
            order = Enumerable.Range(0, n).OrderBy(x => rng.Next()).ToArray();
            for (int i = 0; i < n; i++) if (order[i] == i) { int j = (i + 1) % n, o = order[i]; order[i] = order[j]; order[j] = o; } // 每一塊都要動到
            var tex = Resources.Load<Texture2D>("World/Maps/map_" + kind);
            piece = new RawImage[n];
            frame = new Image[n];
            var size = new Vector2(WIDE / w, TALL / h);
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                at.Add(new Vector2((i % w - (w - 1) / 2f) * size.x, ((h - 1) / 2f - i / w) * size.y));
                frame[i] = Pic(area, "ui_white", at[i], size, GameState.Hex("#22304e"), true);
                OnClick(frame[i], () => { cur = idx; Touch(idx); });
                var rt = Ui.Rect(frame[i].transform, "piece");
                Ui.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(5, 5));
                piece[i] = rt.gameObject.AddComponent<RawImage>();
                piece[i].texture = tex;
                piece[i].raycastTarget = false;
            }
            Refresh();
        }

        void Refresh()
        {
            int ok = 0;
            for (int i = 0; i < order.Length; i++)
            {
                int p = order[i];
                piece[i].uvRect = new Rect((p % w) / (float)w, 1f - (p / w + 1) / (float)h, 1f / w, 1f / h);
                if (p == i) ok++;
            }
            info.text = "拼對 " + ok + "／" + order.Length;
            if (ok == order.Length) { foreach (var p in piece) p.rectTransform.sizeDelta = new Vector2(WIDE / w, TALL / h); Win("拼好了！", 1.6f); }
        }

        void Touch(int i)
        {
            if (Won) return;
            if (pick < 0) { pick = i; Sfx.Play("click", 0.7f, 1.2f); return; }
            if (pick != i) { int o = order[i]; order[i] = order[pick]; order[pick] = o; Sfx.Play("click", 0.9f, 0.8f); }
            pick = -1;
            Refresh();
        }

        protected override void Tick(float dt)
        {
            for (int i = 0; i < frame.Length; i++) frame[i].color = i == pick ? Ui.Yellow : i == cur && !Won ? GameState.Hex("#4f8fd0") : GameState.Hex("#22304e");
            if (Won) return;
            var s = Step();
            if (s != Vector2Int.zero) cur = Nearest(at, cur, s);
            if (Keys.ActionPressed || Keys.UsePressed) Touch(cur);
        }
    }
}
