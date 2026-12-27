using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.81 親手做菜：三個爐子同時煮，指針走到金色的時候起鍋就是「完美」。
    /// 點客人＝接單（有空的爐子就下鍋），點鍋子或按空白鍵＝起鍋，煮好的菜會端給接單的那位客人；
    /// 也可以先用下面的按鈕（或數字鍵）把菜煮起來放在出餐台。
    /// 設定裡打開「廚房自動起鍋」，或雇了廚師，就不用自己顧火候（但拿不到完美）。
    /// </summary>
    public partial class NightPhase
    {
        /// <summary>火候：0 焦了、1 剛好可以、2 完美。</summary>
        const float EARLY = 0.8f, PERFECT = 1.3f, LATE = 3.2f;
        const int BURNT = 0, GOOD = 1, BEST = 2;

        class Pot
        {
            public int I;
            public string Dish = "";
            public float T, Time;
            public Customer For;
            public bool Warned;
            public SpriteQuad Body, Fire;
            public RectTransform Root;
            public Image Icon, Needle, Zone, Ready;
            public Text Label;
            public float Total { get { return Time + PERFECT + LATE; } }
            public int Quality { get { return T < Time ? GOOD : T < Time + PERFECT ? BEST : T < Total ? GOOD : BURNT; } }
        }

        readonly Pot[] pots = { new Pot { I = 0 }, new Pot { I = 1 }, new Pot { I = 2 } };
        readonly List<int> counterQ = new List<int>(); // 出餐台每一盤的火候，跟 counter 對齊
        int run, perfects, burnts; // 連續完美、今晚完美幾次、焦掉幾次
        /// <summary>上一晚完美起鍋幾次、焦掉幾次、最長連續（打烊結算用）。</summary>
        public static int LastPerfect, LastBurnt, LastRun;
        bool firstNight;
        int lifted;

        bool AnyCooking { get { return pots.Any(p => p.Dish != ""); } }
        /// <summary>已經煮好或正在煮的份數。</summary>
        int Made(string id) { return counter.Count(x => x == id) + pots.Count(p => p.Dish == id); }
        /// <summary>還能賣給新客人的份數。</summary>
        int Avail(string id) { return stock[id] + Made(id) - Pending(id); }
        static bool Helper { get { return Settings.AutoCook || GameState.Hired("cook"); } }

        void BuildPots()
        {
            firstNight = Story.Stat("best_night") == 0;
            foreach (var p in pots)
            {
                var pos = new Vector3(POT_X[p.I], COUNTER_TOP, COUNTER_Z);
                p.Body = Art.Stand("n_pot_empty", world, pos + new Vector3(0, 0.14f, -0.02f));
                p.Fire = Art.Stand("n_burner", world, pos + new Vector3(0, 0.02f, -0.04f), 1.4f);
                p.Fire.gameObject.SetActive(false);
            }
        }

        void BuildPotUi()
        {
            foreach (var p in pots)
            {
                var pot = p;
                // 整個鍋子都可以點
                var b = Ui.Button(canvas.transform, "", () => Lift(pot), 18);
                var rt = (RectTransform)b.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(138, 128);
                var bg = b.GetComponent<Image>();
                bg.sprite = null;
                bg.color = new Color(0, 0, 0, 0.004f); // 看不到，但是點得到
                b.transition = Selectable.Transition.None;
                p.Root = rt;

                var panel = Ui.Image(b.transform, "ui_bubble");
                panel.raycastTarget = false;
                Ui.Place(panel.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(138, 46));
                p.Icon = Ui.Image(panel.transform, "dish_mash", null, false);
                Ui.Place(p.Icon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(36, 34));
                var bar = Ui.Image(panel.transform, "ui_white", GameState.Hex("#2a2440"));
                bar.raycastTarget = false;
                Ui.Place(bar.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(43, -7), new Vector2(88, 14));
                var ok = Zone(bar.transform, GameState.Hex("#5a9a4a"));
                p.Ready = ok;
                p.Zone = Zone(bar.transform, GameState.Hex("#ffd24a"));
                p.Needle = Zone(bar.transform, Color.white);
                p.Label = Ui.Label(panel.transform, "", 14, GameState.Hex("#1a1c24"), false, TextAnchor.MiddleLeft);
                Ui.Place(p.Label.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(43, 10), new Vector2(92, 18));
                PlaceAtWorld(rt, new Vector3(POT_X[p.I], COUNTER_TOP - 0.05f, COUNTER_Z));
                b.gameObject.SetActive(false);
            }
        }

        static Image Zone(Transform bar, Color c)
        {
            var z = Ui.Image(bar, "ui_white", c);
            z.raycastTarget = false;
            z.rectTransform.offsetMin = z.rectTransform.offsetMax = Vector2.zero;
            return z;
        }

        static void SetZone(Image z, float a, float b)
        {
            z.rectTransform.anchorMin = new Vector2(Mathf.Clamp01(a), 0);
            z.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(b), 1);
            z.rectTransform.offsetMin = z.rectTransform.offsetMax = Vector2.zero;
        }

        /// <summary>下鍋。沒有空的爐子、或沒有食材就回傳 false。</summary>
        bool Cook(string id, Customer c = null)
        {
            if (ended || stock[id] <= 0) return false;
            var p = pots.FirstOrDefault(x => x.Dish == "");
            if (p == null) { if (c == null) Float(new Vector3(POT_X[1], COUNTER_TOP + 1.6f, COUNTER_Z), "三個爐子都在用", Ui.Yellow); return false; }
            stock[id] -= 1;
            p.Dish = id;
            p.T = 0;
            p.Time = CookTime * (id == "mash" ? 0.7f : 1f);
            p.For = c;
            p.Warned = false;
            p.Icon.sprite = Art.IconSprite(GameState.Recipe(id).Icon);
            SetZone(p.Ready, p.Time * EARLY / p.Total, 1f);
            SetZone(p.Zone, p.Time / p.Total, (p.Time + PERFECT) / p.Total);
            p.Body.Set("n_pot", false);
            p.Fire.gameObject.SetActive(true);
            p.Root.gameObject.SetActive(true);
            chefGoal = POT_X[p.I];
            Sfx.Play("cook", 0.6f);
            return true;
        }

        void UpdatePots(float dt)
        {
            foreach (var p in pots)
            {
                if (p.Dish == "") continue;
                PlaceAtWorld(p.Root, new Vector3(POT_X[p.I], COUNTER_TOP - 0.05f, COUNTER_Z));
                if (powerOut) { p.Label.text = "熄火了"; continue; }
                p.T += dt;
                float a = Mathf.Clamp01(p.T / p.Total);
                SetZone(p.Needle, a - 0.03f, a + 0.03f);
                bool best = p.T >= p.Time && p.T < p.Time + PERFECT;
                if (best && !p.Warned) { p.Warned = true; Sfx.Play("ding", 0.45f, 1.3f); }
                p.Label.text = p.T < p.Time * EARLY ? "煮…" : best ? "起鍋！" : p.T < p.Time ? "快好了" : p.T < p.Total ? "要過火了" : "焦了！";
                p.Root.localScale = Vector3.one * (best ? 1.06f + 0.03f * Mathf.Sin(tAnim * 14f) : 1f);
                // 有人幫忙顧火：快過火的時候自動起鍋（自己抓時機才有完美）
                if (Helper && p.T >= p.Time + PERFECT + 0.4f) Lift(p, true);
            }
            if (!powerOut && Keys.LiftPressed)
            {
                var p = pots.Where(x => x.Dish != "" && x.T >= x.Time * EARLY).OrderByDescending(x => x.T - x.Time).FirstOrDefault();
                if (p != null) Lift(p);
            }
            int n = Keys.NumberPressed;
            if (n > 0 && n <= menuIds.Count) Cook(menuIds[n - 1]);

            // 接了單、還沒下鍋的客人：爐子空了就輪到他
            if (pots.Any(p => p.Dish == ""))
            {
                var next = customers.FirstOrDefault(x => x.AutoServe && x.State == State.Waiting && stock[x.Order] > 0 && !counter.Contains(x.Order) && pots.All(p => p.For != x));
                if (next != null) Cook(next.Order, next);
            }
        }

        /// <summary>起鍋：看指針停在哪裡決定火候，再端給接單的客人或放上出餐台。</summary>
        void Lift(Pot p, bool auto = false)
        {
            if (ended || powerOut || p.Dish == "") return;
            var at = new Vector3(POT_X[p.I], COUNTER_TOP + 1.7f, COUNTER_Z);
            if (p.T < p.Time * EARLY) { Float(at, "還沒熟！", Ui.Yellow); return; }
            int q = p.Quality;
            var c = p.For != null && p.For.State == State.Waiting ? p.For
                : customers.Where(x => x.AutoServe && x.State == State.Waiting && x.Order == p.Dish && pots.All(o => o == p || o.For != x)).OrderBy(x => x.Patience / x.Max).FirstOrDefault();
            if (c == null && counter.Count >= COUNTER_MAX) { if (!auto) Float(at, "出餐台滿了，先端走一盤", Ui.Yellow); return; }
            string dish = p.Dish;
            p.Dish = "";
            p.For = null;
            p.Root.gameObject.SetActive(false);
            p.Fire.gameObject.SetActive(false);
            p.Body.Set("n_pot_empty", false);
            chefGoal = POT_X[p.I];
            lifted++;
            if (q == BEST)
            {
                run++; perfects++;
                LastRun = Mathf.Max(LastRun, run);
                Story.AddStat("perfect");
                Sfx.Play("goal", 0.5f, 1f + Mathf.Min(run, 6) * 0.06f);
                Float(at, run >= 2 ? "完美 ×" + run + "！" : "完美！", Ui.Yellow);
            }
            else
            {
                run = 0;
                if (q == BURNT) { burnts++; Sfx.Play("angry", 0.5f, 0.8f); Float(at, "焦了……只能賣半價", GameState.Hex("#ff7a6a")); }
                else Sfx.Play("ding", 0.6f);
            }
            counter.Add(dish);
            counterQ.Add(q);
            if (c != null) Serve(c);
            else RefreshPlates();
        }

        /// <summary>出餐台上這道菜火候最好的那盤（沒有就 -1）。</summary>
        int BestPlate(string id)
        {
            int at = -1;
            for (int i = 0; i < counter.Count; i++) if (counter[i] == id && (at < 0 || counterQ[i] > counterQ[at])) at = i;
            return at;
        }

        static float QualityPrice(int q) { return q == BEST ? 1.25f : q == GOOD ? 1f : 0.5f; }
        static float QualityTip(int q) { return q == BEST ? 1.5f : q == GOOD ? 1f : 0f; }
        /// <summary>連續完美：每多一次菜價 +4%，最多 +20%。</summary>
        float RunBonus { get { return 1f + 0.04f * Mathf.Clamp(run - 1, 0, 5); } }

        // ---------------------------------------------------------------- 客人的要求
        const int RUSH = 1, PICKY = 2;

        /// <summary>有些客人有要求：趕時間（等不久，小費 ×2）、講究的（一定要完美，小費 ×3，不然沒小費）。</summary>
        void GiveMood(Customer c)
        {
            if (firstNight || c.Type.Special != null || c.Tour || shift || c.Type == KID) return;
            float r = UnityEngine.Random.value;
            c.Mood = r < 0.14f ? RUSH : r < 0.28f && !Settings.AutoCook ? PICKY : 0;
            if (c.Mood == RUSH) c.Patience = c.Max = c.Max * 0.65f;
        }

        void MoodTag(Customer c, Transform bubble)
        {
            if (c.Mood == 0) return;
            var tag = Ui.Image(bubble, "ui_white", GameState.Hex(c.Mood == RUSH ? "#e0483c" : "#7a4ab8"));
            tag.raycastTarget = false;
            Ui.Place(tag.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(4, 12), new Vector2(c.Mood == RUSH ? 112 : 112, 20));
            Ui.Stretch(Ui.Label(tag.transform, c.Mood == RUSH ? "趕時間 小費×2" : "要完美 小費×3", 14, Color.white, false, TextAnchor.MiddleCenter).rectTransform);
        }

        // ---------------------------------------------------------------- 提示
        /// <summary>第一次開店：一步一步說；之後只在沒人動作的時候提醒。</summary>
        string KitchenHint()
        {
            bool waiting = customers.Any(c => c.State == State.Waiting && !c.AutoServe);
            if (!firstNight) return waiting && !AnyCooking && counter.Count == 0 ? "點等餐的客人接單，再看好火候起鍋" : "";
            if (perfects >= 3) return "";
            var p = pots.FirstOrDefault(x => x.Dish != "");
            if (p != null) return Helper ? "煮好會自動起鍋" : "指針走到金色，馬上點鍋子起鍋！（" + Ui.Key("起鍋") + "）";
            if (waiting) return lifted == 0 ? "點一下等餐的客人，接他的單" : "還有客人在等：點他接單";
            return "";
        }
    }
}
