using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.70 祖先的畫（第 7 章）：轉動結晶鏡，把一束光引到畫上的每一顆結晶。
    /// 7×5 格：/ 和 \ 是鏡子（點一下換方向），o 是要點亮的結晶（光會穿過去），# 是岩石。
    /// 三題都用程式驗證過有解；沒有步數限制，ESC 可以先離開（鏡子會記得）。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class LightPuzzle : MonoBehaviour
    {
        public static bool IsOpen;
        const int W = 7, H = 5;
        const float C = 70f;

        /// <summary>光從左邊第幾列進來、盤面（由上往下）。</summary>
        static readonly int[] SourceRow = { 4, 1, 4, 2, 2, 0 };
        static readonly string[][] Boards =
        {
            new[] { @".....#.", @"#.\../.", @"..o...#", @".......", @"..\..o." },
            new[] { @"...#...", @"..o./#.", @"....//.", @"/#....#", @"o...o\." },
            new[] { @"..#\../", @"o....o\", @"/../o/.", @"##..#..", @"..o..\." },
            // v0.71 第 10 章「井又暗了」：鏡子比較多，每題只有一個解
            new[] { @".\..o\o", @"..##\/o", @".\..\.\", @"#......", @"......." },
            new[] { @"#.\.o\.", @"...\/..", @"../\oo.", @"..o#\\.", @".....#." },
            new[] { @"...\..#", @"..../o/", @".#.oo\\", @"..#\\/.", @"..o.\.." },
        };

        int kind, openFrame, cur;
        Action solved;
        readonly char[] cells = new char[W * H];
        readonly Image[] back = new Image[W * H], gem = new Image[W * H];
        readonly RectTransform[] mirror = new RectTransform[W * H];
        readonly List<Image> beam = new List<Image>();
        RectTransform area;
        Text info;
        float doneT = -1f;

        public static void Open(Transform parent, int kind, Action solved)
        {
            if (IsOpen) return;
            var go = new GameObject("LightPuzzle");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<LightPuzzle>();
            p.kind = kind;
            p.solved = solved;
        }

        void Start()
        {
            IsOpen = true;
            openFrame = Time.frameCount;
            ShopScreen.WorldOpen = true;
            Sfx.Play("open");
            int mask = GameState.Flag("mural_m" + kind), bit = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = Boards[kind][i / W][i % W];
                if (!IsMirror(i)) continue;
                if ((mask & (1 << bit)) != 0) cells[i] = Flip(cells[i]); // 上次轉到一半的
                bit++;
            }
            var cv = Ui.MakeCanvas(transform, 45);
            var shade = Ui.Image(cv.transform, "ui_white", new Color(0.02f, 0.03f, 0.08f, 0.88f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var v = Ui.CenterPanel(cv.transform, 640);
            Ui.Header(v.transform, kind < 3 ? "祖先的畫　" + (kind + 1) + "／3" : "井又暗了　" + (kind - 2) + "／3", 28);
            Ui.Label(v.transform, "轉動鏡子，把左邊的光引到每一顆結晶。", 18, null, true, TextAnchor.MiddleCenter);
            var img = Ui.Image(v.transform, "ui_white", GameState.Hex("#141a30"));
            Ui.Size(img, -1, H * C + 24);
            area = img.rectTransform;
            for (int i = 0; i < cells.Length; i++)
            {
                int idx = i;
                char ch = cells[i];
                back[i] = Pic("ui_white", Pos(i % W, i / W), new Vector2(C - 4, C - 4), Color.white);
                if (ch == '#') { back[i].color = GameState.Hex("#3a4160"); continue; }
                if (ch == 'o') gem[i] = Pic("vil_gem", Pos(i % W, i / W), new Vector2(44, 44), Color.white);
                if (!IsMirror(i)) continue;
                var bar = Pic("ui_white", Pos(i % W, i / W), new Vector2(C * 0.98f, 9f), GameState.Hex("#cfe8ff"));
                mirror[i] = bar.rectTransform;
                back[i].raycastTarget = true;
                var b = back[i].gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { cur = idx; Turn(idx); });
            }
            cur = Array.FindIndex(cells, c => c == '/' || c == '\\');
            info = Ui.Label(v.transform, "", 20, Ui.Yellow, true, TextAnchor.MiddleCenter);
            Ui.Size(info, -1, 28);
            Ui.Label(v.transform, "<color=#8a93a8>點鏡子轉方向，或用方向鍵選、" + Ui.Key("空白鍵") + " 轉　" + Ui.Key("ESC") + " 先離開</color>", 16, null, false, TextAnchor.MiddleCenter);
            Trace();
        }

        bool IsMirror(int i) { return cells[i] == '/' || cells[i] == '\\'; }
        static char Flip(char c) { return c == '/' ? '\\' : '/'; }
        static Vector2 Pos(float x, float y) { return new Vector2((x - (W - 1) / 2f) * C, ((H - 1) / 2f - y) * C); }

        Image Pic(string sprite, Vector2 pos, Vector2 size, Color c)
        {
            var i = Ui.Image(area, sprite, c, false);
            i.preserveAspect = false;
            i.raycastTarget = false;
            Ui.Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            return i;
        }

        void Turn(int i)
        {
            if (doneT >= 0 || !IsMirror(i)) return;
            cells[i] = Flip(cells[i]);
            int mask = 0, bit = 0;
            for (int k = 0; k < cells.Length; k++)
            {
                char o = Boards[kind][k / W][k % W];
                if (o != '/' && o != '\\') continue;
                if (cells[k] != o) mask |= 1 << bit;
                bit++;
            }
            GameState.Flags["mural_m" + kind] = mask;
            Sfx.Play("click", 0.8f, 1.1f);
            Trace();
        }

        /// <summary>從左邊開始走，遇到鏡子就轉彎；畫出光線、算點亮幾顆。</summary>
        void Trace()
        {
            foreach (var b in beam) Destroy(b.gameObject);
            beam.Clear();
            int x = 0, y = SourceRow[kind], dx = 1, dy = 0, lit = 0, total = 0;
            var on = new HashSet<int>();
            var seen = new HashSet<int>();
            Vector2 from = Pos(-0.75f, y);
            while (x >= 0 && x < W && y >= 0 && y < H)
            {
                int i = y * W + x;
                if (cells[i] == '#' || !seen.Add(i * 9 + (dx + 1) * 3 + dy + 1)) break;
                if (cells[i] == 'o') on.Add(i);
                if (IsMirror(i))
                {
                    Beam(from, Pos(x, y));
                    from = Pos(x, y);
                    int ox = dx;
                    if (cells[i] == '/') { dx = -dy; dy = -ox; } else { dx = dy; dy = ox; }
                }
                x += dx;
                y += dy;
            }
            Beam(from, Pos(x - dx * 0.5f, y - dy * 0.5f));
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] != 'o') continue;
                total++;
                bool l = on.Contains(i);
                if (l) lit++;
                gem[i].color = l ? GameState.Hex("#ffe9a0") : GameState.Hex("#5a6488");
                gem[i].transform.SetAsLastSibling();
            }
            foreach (var m in mirror) if (m != null) m.SetAsLastSibling();
            info.text = lit >= total ? (kind < 3 ? "畫亮起來了！" : "井亮起來了！") : "點亮 " + lit + "／" + total;
            if (lit < total) return;
            Sfx.Play("goal");
            doneT = 1.1f;
        }

        void Beam(Vector2 a, Vector2 b)
        {
            float len = Vector2.Distance(a, b);
            if (len < 1f) return;
            bool flat = Mathf.Abs(a.x - b.x) > Mathf.Abs(a.y - b.y);
            beam.Add(Pic("ui_white", (a + b) / 2f, flat ? new Vector2(len + 7, 7) : new Vector2(7, len + 7), GameState.Hex("#fff2a8")));
        }

        void Update()
        {
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] == '#') continue;
                back[i].color = IsMirror(i) ? (i == cur ? GameState.Hex("#3f6ea8") : GameState.Hex("#29406a")) : GameState.Hex("#1b2340");
                if (mirror[i] != null)
                {
                    float want = cells[i] == '/' ? 45f : -45f, now = mirror[i].localEulerAngles.z;
                    if (now > 180f) now -= 360f;
                    mirror[i].localRotation = Quaternion.Euler(0, 0, Mathf.MoveTowards(now, want, 720f * Time.unscaledDeltaTime));
                }
            }
            if (doneT >= 0)
            {
                doneT -= Time.unscaledDeltaTime;
                if (doneT >= 0) return;
                var s = solved;
                Close();
                if (s != null) s();
                return;
            }
            if (Time.frameCount == openFrame) return;
            if (Keys.EscPressed) { Close(); return; }
            if (Keys.ActionPressed || Keys.UsePressed) { Turn(cur); return; }
            int mx = (Keys.Right ? 1 : 0) - (Keys.Left ? 1 : 0), my = (Keys.Down ? 1 : 0) - (Keys.Up ? 1 : 0);
            if (mx == 0 && my == 0) { held = false; return; }
            if (held) return;
            held = true;
            Pick(mx, my);
        }
        bool held;

        /// <summary>方向鍵：往那個方向找最近的一面鏡子。</summary>
        void Pick(int mx, int my)
        {
            int best = cur;
            float bs = 1e9f;
            for (int i = 0; i < cells.Length; i++)
            {
                if (i == cur || !IsMirror(i)) continue;
                int ox = i % W - cur % W, oy = i / W - cur / W;
                int along = ox * mx + oy * my;
                if (along <= 0) continue;
                float s = along + 2.2f * Mathf.Abs(mx != 0 ? oy : ox);
                if (s < bs) { bs = s; best = i; }
            }
            if (best == cur) return;
            cur = best;
            Sfx.Play("click", 0.4f, 1.5f);
        }

        void Close()
        {
            Menus.ClosedFrame = Time.frameCount;
            Destroy(gameObject);
        }

        void OnDestroy() { IsOpen = false; ShopScreen.WorldOpen = false; }
    }

    /// <summary>v0.71 第 10 章「井又暗了」：影子把三口光井的鏡子弄亂，要重新把光引進去。</summary>
    public static class Prisms
    {
        public static bool Now { get { return !Story.AllDone && Story.State == 1 && Story.Current.Id == "c10_wells"; } }
        /// <summary>這口井現在是暗的嗎？（任務進行中、還沒轉好）</summary>
        public static bool Dark(int i) { return Now && GameState.Flag("prism_" + i) == 0; }
        public static int Count { get { int n = 0; for (int i = 0; i < 3; i++) if (GameState.Flag("prism_" + i) > 0) n++; return n; } }

        static readonly string[] Says =
        {
            "光從井底湧上來。一個孩子的影子，從牆上慢慢退走了。",
            "井亮了。井邊有一排小小的腳印，是剛剛躲在這裡的人留下來的。",
            "最後一口井也亮了。整個村子，同時鬆了一口氣。",
        };

        public static void Fix(WorldPhase world, int i, Vector3 at)
        {
            LightPuzzle.Open(world.transform, 3 + i, () =>
            {
                GameState.Flags["prism_" + i] = 1;
                Sfx.Play("levelup", 0.9f);
                Goals.AddXp(20);
                world.Float(at + Vector3.up * 1.8f, "光回來了！", Ui.Cyan);
                DialogueBox.Play(new[] { new Line { Text = Says[Mathf.Clamp(Count - 1, 0, 2)] } }, () => { Story.MaxStat("prisms", Count); Story.Tick(); });
            });
        }
    }

    /// <summary>村子牆上的三幅畫：守衛停下來之後（第 7 章）才讀得到。</summary>
    public class Mural : Interactable
    {
        public int index;
        SpriteRenderer sr;
        int shown = -1;

        public static bool Done(int i) { return GameState.Flag("mural_" + i) > 0; }
        public static int Count { get { int n = 0; for (int i = 0; i < 3; i++) if (Done(i)) n++; return n; } }
        static bool Ready { get { return Story.IsDone("c7_murals") || (!Story.AllDone && Story.Current.Id == "c7_murals" && Story.State >= 1); } }

        static readonly string[][] Tales =
        {
            new[] { "【第一幅】", "畫上有藍色的天空，還有很寬很寬的河。晶語族的人站在河邊，影子拖得很長。\n……火星，以前是有河的。" },
            new[] { "【第二幅】", "太陽變小了，河結成了冰。所有人排成一長排，走進地底的洞口。\n走在最後面的人，提著一盞粉紅色的燈，照著後面的路。" },
            new[] { "【第三幅】", "星球的最深處，有一顆心。八個小小的光點，圍在它的旁邊。\n下面刻著一行字：「它睡著的時候，我們陪它。等它醒來，我們就回家。」" },
        };

        public override string Prompt { get { return Done(index) ? "看祖先的畫" : Ready ? "把光引到畫上" : "看看牆上的畫"; } }

        void Update()
        {
            int s = Done(index) ? 1 : 0;
            if (s == shown) return;
            shown = s;
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            sr.sprite = WorldArt.Get("Objects/vil_mural_" + index + (s == 1 ? "_on" : "_off"));
        }

        public override void Interact(WorldPhase world)
        {
            world.FacePlayerToward(transform.position);
            if (Done(index)) { Tell(null); return; }
            if (!Ready) { world.ShowMsg("牆上好像畫著什麼，可是太暗了，看不清楚。", 2.5f); return; }
            LightPuzzle.Open(world.transform, index, () =>
            {
                GameState.Flags["mural_" + index] = 1;
                Sfx.Play("levelup", 0.9f);
                Goals.AddXp(20);
                Tell(() => { Story.MaxStat("murals", Count); Story.Tick(); });
            });
        }

        void Tell(Action done) { DialogueBox.Play(new[] { new Line { Text = "<color=#ffd24a>" + Tales[index][0] + "</color>\n" + Tales[index][1] } }, done); }
    }
}
