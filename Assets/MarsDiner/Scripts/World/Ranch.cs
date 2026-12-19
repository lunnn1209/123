using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>牧場可以養的生物：活捉後帶回來，每天產出一種材料。</summary>
    public class RanchAnimal
    {
        public string Species, Product, ProductName, Sprite, Line;
    }

    /// <summary>
    /// 火星牧場（v0.48，P3）：在補給站蓋「火星牧場」之後，地底用電擊網活捉可以馴養的生物，就會帶回牧場（最多 6 隻）。
    /// 每天早上產出材料，到牧場按 E 收；每天摸摸牠們，開心度 6 以上產量多一半。
    /// 旗標：rn_&lt;id&gt; 隻數、rh_&lt;id&gt; 開心度 0～10、rp_&lt;id&gt; 最後摸摸的日子、rk_&lt;id&gt; 待收的產品。
    /// </summary>
    public static class Ranch
    {
        public const int Capacity = 6;

        public static readonly RanchAnimal[] Animals =
        {
            new RanchAnimal { Species = "crawler", Product = "marsegg", ProductName = "甲殼蟲蛋", Sprite = "crawler", Line = "甲殼蟲在乾草堆裡生了蛋。" },
            new RanchAnimal { Species = "sandmouse", Product = "marsmilk", ProductName = "沙鼠奶", Sprite = "sandmouse", Line = "紅沙鼠喝飽水，擠得出香濃的奶。" },
            new RanchAnimal { Species = "frosthare", Product = "marsmilk", ProductName = "沙鼠奶", Sprite = "frosthare", Line = "霜跳兔的奶冰冰涼涼的。" },
            new RanchAnimal { Species = "glowmoth", Product = "glowsilk", ProductName = "螢光絲", Sprite = "glowmoth", Line = "螢光蛾吐出會發亮的絲。" },
        };

        public static bool Built { get { return GameState.Has("ranch"); } }
        public static RanchAnimal Get(string sp) { return Animals.FirstOrDefault(a => a.Species == sp); }
        public static int Count(string sp) { return GameState.Flag("rn_" + sp); }
        public static int Total { get { return Animals.Sum(a => Count(a.Species)); } }
        public static int Happy(string sp) { return GameState.Flag("rh_" + sp); }
        public static int Pending(string sp) { return GameState.Flag("rk_" + sp); }
        public static int PendingTotal { get { return Animals.Sum(a => Pending(a.Species)); } }
        public static bool PettedToday(string sp) { return GameState.Flag("rp_" + sp) == GameState.Day; }

        /// <summary>活捉之後呼叫：可以養、牧場有空位就帶回去。回傳要顯示的文字（null＝沒帶回去）。</summary>
        public static string TryAdopt(Species sp)
        {
            if (!Built || sp == null) return null;
            var a = Get(sp.Id);
            if (a == null || Total >= Capacity) return null;
            bool first = Count(sp.Id) == 0;
            GameState.Flags["rn_" + sp.Id] = Count(sp.Id) + 1;
            if (first && Happy(sp.Id) == 0) GameState.Flags["rh_" + sp.Id] = 3;
            Story.AddStat("ranch_adopt");
            return sp.Name + "帶回牧場了（" + Total + "/" + Capacity + "）";
        }

        /// <summary>過夜：產出材料（待收最多 3 天份），沒摸摸的開心度 -1。</summary>
        public static void AdvanceDay()
        {
            if (!Built) return;
            foreach (var a in Animals)
            {
                int n = Count(a.Species);
                if (n == 0) continue;
                int make = n + (Happy(a.Species) >= 6 ? (n + 1) / 2 : 0);
                GameState.Flags["rk_" + a.Species] = Mathf.Min(Pending(a.Species) + make, (n + (n + 1) / 2) * 3);
                // 前一天（Day 還沒 +1 之前）沒摸摸就不開心
                if (GameState.Flag("rp_" + a.Species) != GameState.Day)
                    GameState.Flags["rh_" + a.Species] = Mathf.Max(0, Happy(a.Species) - 1);
            }
        }

        /// <summary>放生一隻（牧場滿了、想換別種動物時用）。</summary>
        public static void Release(string sp)
        {
            int n = Count(sp);
            if (n <= 0) return;
            GameState.Flags["rn_" + sp] = n - 1; // 還沒收的產品留著，照樣可以收
        }

        public static void Pet(string sp)
        {
            if (PettedToday(sp)) return;
            GameState.Flags["rp_" + sp] = GameState.Day;
            GameState.Flags["rh_" + sp] = Mathf.Min(10, Happy(sp) + 1);
            Skills.AddXp("farm", 2);
        }

        /// <summary>收全部待收的產品，回傳收到的文字。</summary>
        public static string Collect()
        {
            var got = new Dictionary<string, int>();
            foreach (var a in Animals)
            {
                int k = Pending(a.Species);
                if (k <= 0) continue;
                GameState.Flags["rk_" + a.Species] = 0;
                GameState.Storage[a.Product] += k;
                Story.AddStat("got_" + a.Product, k);
                int v; got.TryGetValue(a.Product, out v); got[a.Product] = v + k;
            }
            if (got.Count == 0) return null;
            Skills.AddXp("farm", 3);
            return string.Join("、", got.Select(kv => GameState.ItemName(kv.Key) + " ×" + kv.Value).ToArray());
        }

        public static string Hearts(int h) { return "<color=#ff8aa8>" + new string('★', h / 2) + "</color><color=#5a5f70>" + new string('☆', 5 - h / 2) + "</color>"; }

        public static bool PendingTip;
    }

    /// <summary>世界地圖上的牧場圍欄：按 E 打開牧場。</summary>
    public class RanchPen : Interactable
    {
        public Vector2Int size = new Vector2Int(6, 4);
        readonly List<GameObject> animals = new List<GameObject>();

        public override string Prompt
        {
            get
            {
                int k = Ranch.PendingTotal;
                return "火星牧場（" + Ranch.Total + "/" + Ranch.Capacity + " 隻）" + (k > 0 ? "　<color=#ffd24a>有 " + k + " 個產品可以收</color>" : "");
            }
        }

        public override void Interact(WorldPhase world) { RanchPanel.Open(world.transform, this); }

        void Start()
        {
            // 圍欄：四邊用柵欄圖拼起來
            var h = WorldArt.Get("Objects/fence_h");
            var v = WorldArt.Get("Objects/fence_v");
            for (int x = 0; x <= size.x; x++)
            {
                Post(h, new Vector2(x, 0), x);
                Post(h, new Vector2(x, size.y), x + 100);
            }
            for (int y = 1; y < size.y; y++)
            {
                Post(v, new Vector2(0, y), y + 200);
                Post(v, new Vector2(size.x, y), y + 300);
            }
            var trough = WorldArt.Get("Objects/trough");
            if (trough != null) Post(trough, new Vector2(size.x - 1.2f, size.y - 1.1f), 400);
            Refresh();
        }

        void Post(Sprite s, Vector2 at, int i)
        {
            if (s == null) return;
            var go = new GameObject("fence" + i);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = WorldArt.Order(go.transform.position.y);
        }

        /// <summary>依目前養的動物重擺。</summary>
        public void Refresh()
        {
            foreach (var g in animals) if (g != null) Destroy(g);
            animals.Clear();
            int i = 0;
            foreach (var a in Ranch.Animals)
                for (int n = 0; n < Ranch.Count(a.Species); n++, i++)
                {
                    var go = new GameObject("animal_" + a.Species);
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(1f + (i % 3) * 1.6f + Random.Range(0f, 0.6f), 1f + (i / 3) * 1.3f, 0);
                    var w = go.AddComponent<RanchWander>();
                    w.sprite = a.Sprite;
                    w.area = new Rect(0.8f, 0.7f, size.x - 1.6f, size.y - 1.5f);
                    animals.Add(go);
                }
        }
    }

    /// <summary>牧場裡的動物：慢慢走來走去，兩張圖輪流換。</summary>
    public class RanchWander : MonoBehaviour
    {
        public string sprite;
        public Rect area;
        SpriteRenderer sr;
        Sprite a, b;
        Vector2 target;
        float t, wait;

        void Start()
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            a = WorldArt.FromArt(sprite + "_a", true);
            b = WorldArt.FromArt(sprite + "_b", true);
            sr.sprite = a;
            target = transform.localPosition;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (wait > 0) { wait -= Time.deltaTime; sr.sprite = a; }
            else
            {
                var p = (Vector2)transform.localPosition;
                var d = target - p;
                if (d.magnitude < 0.05f)
                {
                    target = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
                    wait = Random.Range(0.8f, 3f);
                }
                else
                {
                    transform.localPosition = p + d.normalized * Mathf.Min(d.magnitude, Time.deltaTime * 0.7f);
                    if (Mathf.Abs(d.x) > 0.01f) sr.flipX = d.x < 0;
                    sr.sprite = ((int)(t * 4) % 2 == 0) ? a : b;
                }
            }
            sr.sortingOrder = WorldArt.Order(transform.position.y);
        }
    }

    /// <summary>牧場畫面：收產品、摸摸每一種動物。</summary>
    public class RanchPanel : MonoBehaviour
    {
        public static bool IsOpen;
        RanchPen pen;
        int openFrame;
        GameObject root;
        string msg = "";

        public static void Open(Transform parent, RanchPen pen)
        {
            if (IsOpen) return;
            var go = new GameObject("RanchPanel");
            go.transform.SetParent(parent, false);
            go.AddComponent<RanchPanel>().pen = pen;
        }

        void Start()
        {
            IsOpen = true;
            ShopScreen.WorldOpen = true;
            openFrame = Time.frameCount;
            Build();
        }

        void Build()
        {
            if (root != null) Destroy(root);
            root = new GameObject("ui");
            root.transform.SetParent(transform, false);
            var canvas = Ui.MakeCanvas(root.transform, 45);
            var shade = Ui.Image(canvas.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.9f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            ScrollRect scroll;
            var v = Ui.ScrollPanel(canvas.transform, 780, 640, out scroll, 16, 8);
            var srt = (RectTransform)scroll.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0, 10);
            srt.sizeDelta = new Vector2(780, 640);
            Ui.Header(v.transform, "火星牧場　" + Ranch.Total + "/" + Ranch.Capacity + " 隻", 28);
            if (Ranch.Total == 0)
                Ui.Label(v.transform, "牧場還空空的。\n到地底用" + Ui.Y("電擊網") + "（" + Ui.Key("Q") + "）活捉" + Ui.Y("火星甲殼蟲、紅沙鼠、霜跳兔、螢光蛾") + "，就會自動帶回來。", 18, null, false, TextAnchor.MiddleCenter);
            int k = Ranch.PendingTotal;
            var cb = Ui.Button(v.transform, k > 0 ? "收產品（" + k + " 個）" : "今天的產品收完了", Collect, 22, true);
            Ui.SetInteractable(cb, k > 0);
            if (msg != "") Ui.Label(v.transform, msg, 18, Ui.Yellow, false, TextAnchor.MiddleCenter);
            foreach (var a in Ranch.Animals)
            {
                int n = Ranch.Count(a.Species);
                if (n == 0) continue;
                var sp = Bestiary.Get(a.Species);
                var row = Ui.Row(v.transform, 10);
                var ic = Ui.Image(row.transform, a.Sprite + "_a");
                ic.sprite = Art.IconSprite(a.Sprite + "_a");
                ic.preserveAspect = true;
                Ui.Size(ic.rectTransform, 56, 36);
                int h = Ranch.Happy(a.Species);
                var info = Ui.Label(row.transform, sp.Name + " ×" + n + "　" + Ranch.Hearts(h) +
                    "\n<size=14>每天產出 " + Ui.Y(a.ProductName) + "　" + (h >= 6 ? "<color=#8cff7a>很開心：產量 +50%</color>" : "<color=#8a93a8>開心度 6 以上產量 +50%</color>") + "</size>", 18);
                Ui.Size(info.rectTransform, -1, -1, 1);
                bool petted = Ranch.PettedToday(a.Species);
                string id = a.Species;
                var pb = Ui.Button(row.transform, petted ? "摸過了" : "摸摸", () => { Ranch.Pet(id); Sfx.Play("goal", 0.6f, 1.4f); msg = sp.Name + "開心地蹭了蹭你。"; Build(); }, 18);
                Ui.SetInteractable(pb, !petted);
                Ui.Size(pb, 88, 44);
                var rb = Ui.Button(row.transform, "放生", () => { Ranch.Release(id); Sfx.Play("click", 0.7f, 0.8f); msg = "放生了一隻" + sp.Name + "，牠慢慢走回地底。"; if (pen != null) pen.Refresh(); Build(); }, 16);
                Ui.Size(rb, 72, 44);
            }
            Ui.Label(v.transform, "<size=14><color=#8a93a8>每天摸摸一次開心度 +1，沒摸會 -1。產品放著最多存 3 天。蛋、奶、絲可以做新料理。牧場滿了就不會再帶動物回來，想換別種可以先放生。</color></size>", 14);
            Ui.Button(v.transform, "離開（ESC）", Close, 20, true);
        }

        void Collect()
        {
            var got = Ranch.Collect();
            if (got == null) return;
            Sfx.Play("coin", 0.8f, 1.1f);
            msg = "收到：" + got + "（已放進冷藏庫）";
            Build();
        }

        void Update()
        {
            if (Time.frameCount != openFrame && Keys.EscPressed) Close();
        }

        void Close()
        {
            Menus.ClosedFrame = Time.frameCount;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            IsOpen = false;
            ShopScreen.WorldOpen = false;
        }
    }
}
