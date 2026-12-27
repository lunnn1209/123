using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>備菜：決定今晚每道菜準備幾份，按「開店」時從冷藏庫扣除食材。</summary>
    public class PrepScreen : MonoBehaviour
    {
        public Action<Dictionary<string, int>> Confirmed;

        readonly Dictionary<string, int> plan = new Dictionary<string, int>();
        readonly Dictionary<string, Text> counts = new Dictionary<string, Text>();
        readonly Dictionary<string, Button> plus = new Dictionary<string, Button>();
        readonly Dictionary<string, Button> minus = new Dictionary<string, Button>();
        Text storageLabel, limitLabel, duelLabel;

        void Start()
        {
            foreach (var r in GameState.Recipes) plan[r.Id] = 0;
            plan["mash"] = GameState.MashDefault;

            var fresh = GameState.NewRecipes();

            var canvas = Ui.MakeCanvas(transform);
            Ui.Backdrop(canvas.transform, "diner_bg", 0.45f);
            var v = Ui.Panel(canvas.transform, 1180, "ui_panel", 14, 4);
            Ui.Place((RectTransform)v.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180, 100));
            Ui.Fit(v);
            Ui.Header(v.transform, "準備今晚的菜單｜第 " + GameState.Day + " 個火星日", 30);
            if (fresh.Count > 0)
                Ui.Label(v.transform, "新食譜解鎖！" + Ui.Y(string.Join("、", fresh.Select(r => r.Name).ToArray())), 18, GameState.Hex("#8cff7a"));
            if (GameState.LastGather != "")
            {
                Ui.Label(v.transform, "採集員今天帶回：" + Ui.Y(GameState.LastGather), 18, GameState.Hex("#8cff7a"));
                GameState.LastGather = "";
            }
            if (Kitchen.Trend != null) Ui.Label(v.transform, Kitchen.TrendLine() + "<size=14>　沒放進菜單的話，有些客人會失望（小費減半）</size>", 18);
            var primes = Kitchen.PrimeText();
            Ui.Label(v.transform, primes == "" ? "<size=14>極品食材：（無）　電擊網活捉甲殼蟲、收成、加工機都能拿到★，做成的菜售價 ×1.5</size>"
                                              : "極品食材 " + Ui.Y(primes) + "<size=14>　會自動用在最貴的菜上，售價 ×1.5</size>", 18);
            storageLabel = Ui.Label(v.transform, "", 18);

            // 已解鎖的菜：兩欄排列
            var open = GameState.Recipes.Where(r => r.Unlocked).ToList();
            // v0.42：菜變多了（超過 14 道）就改成三欄，畫面才放得下
            int cols = open.Count > 14 ? 3 : 2;
            float cellW = cols == 3 ? 360 : 550, nameW = cols == 3 ? 190 : 320;
            int nameSize = cols == 3 ? 16 : 18;
            // v0.53：菜超過 30 道，整個畫面會超出螢幕（看不到「開店」）→ 菜單放進可以捲動的區域
            int rowsN = (open.Count + cols - 1) / cols;
            ScrollRect dishScroll;
            var grid = Ui.ScrollPanel(v.transform, 1150, Mathf.Min(rowsN * 48 + 26, 310), out dishScroll, 6, 6);
            Ui.Size(dishScroll, -1, Mathf.Min(rowsN * 48 + 26, 310));
            for (int i = 0; i < open.Count; i += cols)
            {
                var row = Ui.Row(grid.transform, cols == 3 ? 10 : 16);
                for (int k = i; k < Mathf.Min(i + cols, open.Count); k++)
                {
                    var r = open[k];
                    var id = r.Id;
                    var cell = Ui.Row(row.transform, 4);
                    Ui.Size(cell, cellW);
                    Ui.Size(Ui.Image(cell.transform, r.Icon, null, false), 36, 36);
                    Ui.Size(Ui.Label(cell.transform, (Kitchen.IsTrend(r.Id) ? "<color=#ff8a5a>熱門</color> " : "") + r.Name + (GameState.DishLevel(r.Id) > 0 ? " Lv" + (GameState.DishLevel(r.Id) + 1) : "") + "　" + Ui.Y("$" + GameState.DishPrice(r)) + "\n<size=" + (cols == 3 ? 11 : 13) + ">" + GameState.NeedsText(r) + "</size>", nameSize, r.Color, false), nameW);
                    minus[id] = Ui.Button(cell.transform, "－", () => Change(id, -1), 18);
                    Ui.Size(minus[id], 44, 34);
                    counts[id] = Ui.Label(cell.transform, "0", 24, null, false, TextAnchor.MiddleCenter);
                    Ui.Size(counts[id], 44);
                    plus[id] = Ui.Button(cell.transform, "＋", () => Change(id, 1), 18);
                    Ui.Size(plus[id], 44, 34);
                }
            }
            var locked = GameState.Recipes.Where(r => !r.Unlocked).ToList();
            if (locked.Count > 0)
                Ui.Label(v.transform, "還有 " + locked.Count + " 道菜沒學會。下一道：" + string.Join("　", locked.OrderBy(r => r.Hint != null && r.Hint.Contains("信任") ? 1 : 0).Take(2).Select(r => Ui.Y(r.Name) + "（" + r.Hint + "）").ToArray()), 16, new Color(1, 1, 1, .6f)); // v0.81：只提示最近的兩道

            limitLabel = Ui.Label(v.transform, "", 18, Ui.Cyan);
            if (Story.FreeNight) Ui.Label(v.transform, Ui.Y("救災之夜") + "：今晚全部請客，不收錢。挑食材多、做得出很多份的菜就好；請客的晚上，聲望漲得比較快。", 18);
            var duel = Story.DuelQuest; // v0.72：哪一天比由你決定
            if (duel != null) duelLabel = Ui.Label(v.transform, "", 18);
            var btns = Ui.Row(v.transform, 12, true);
            Ui.Button(btns.transform, Story.FreeNight ? "自動配菜（今晚份數最多）" : "自動配菜（今晚賣最多錢）", AutoFill);
            Ui.Button(btns.transform, duel != null && Story.DuelWait == 0 ? "今天先不比，正常開店" : "開店！", Confirm);
            if (duel != null && Story.DuelWait == 0) Ui.Button(btns.transform, "應戰！今晚料理對決", () => { Story.AcceptDuel(); Confirm(); }, 24, true);
            Refresh();
        }

        Dictionary<string, int> Remaining()
        {
            var rem = new Dictionary<string, int>(GameState.Storage);
            foreach (var r in GameState.Recipes)
                foreach (var kv in r.Needs)
                    rem[kv.Key] -= kv.Value * plan[r.Id];
            return rem;
        }

        int DishCount()
        {
            return plan.Count(kv => kv.Key != "mash" && kv.Value > 0);
        }

        bool CanAdd(string id)
        {
            // 每晚最多上架 6 道菜
            // 每晚菜單有上限（馬鈴薯泥不算）
            if (id != "mash" && plan[id] == 0 && DishCount() >= GameState.MenuSlots) return false;
            if (!GameState.Recipe(id).Unlocked) return false;
            if (id == "mash") return plan["mash"] < GameState.MashMax;
            var rem = Remaining();
            return GameState.Recipe(id).Needs.All(kv => rem[kv.Key] >= kv.Value);
        }

        void Change(string id, int d)
        {
            if (d > 0 && !CanAdd(id)) return;
            plan[id] = Mathf.Max(0, plan[id] + d);
            Refresh();
        }

        void AutoFill()
        {
            var auto = Kitchen.AutoPlan();
            foreach (var r in GameState.Recipes) plan[r.Id] = auto[r.Id];
            Refresh();
        }

        void Refresh()
        {
            storageLabel.text = "冷藏庫剩餘：" + Ui.Y(GameState.ItemsText(Remaining()));
            int total = plan.Where(kv => kv.Key != "mash").Sum(kv => kv.Value);
            limitLabel.text = "預計今晚約 " + Ui.Y(GameState.ExpectedGuests + " 位") + "客人，已準備 " + Ui.Y(total + " 份") + "（不含馬鈴薯泥）。菜單 " +
                              Ui.Y(DishCount() + "/" + GameState.MenuSlots) + " 道，沒煮完的會退回冷藏庫。";
            if (duelLabel != null && Story.DuelQuest != null)
            {
                int all = Mathf.RoundToInt(plan.Sum(kv => kv.Value * GameState.DishPrice(GameState.Recipe(kv.Key))) * GameState.PriceMult / 10f) * 10;
                duelLabel.text = Story.DuelWait > 0
                    ? "<color=#ff9a7a>料理對決：上次輸了，還要休息 " + Story.DuelWait + " 天才能再比。先把菜色練好！</color>"
                    : Ui.Y("料理對決") + "：一晚營收要超過 " + Ui.Y("$" + Story.DuelQuest.Target) + "。這份菜單全部賣完約 " + Ui.C("$" + all) + "（不含小費）。輸了聲望 -" + Story.DuelPenalty + "，要等 " + Story.DuelRest + " 天才能再比。";
            }
            foreach (var id in counts.Keys)
            {
                counts[id].text = plan[id].ToString();
                Ui.SetInteractable(plus[id], CanAdd(id));
                Ui.SetInteractable(minus[id], plan[id] > 0);
            }
        }

        void Confirm()
        {
            Kitchen.AllocatePrime(plan); // v0.37：先分配極品（這時冷藏庫還沒扣）
            GameState.Storage = Remaining();
            Kitchen.ClampAll();
            if (Confirmed != null) Confirmed(new Dictionary<string, int>(plan));
        }
    }
}
