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
        Text storageLabel, limitLabel;

        void Start()
        {
            foreach (var r in GameState.Recipes) plan[r.Id] = 0;
            plan["mash"] = 6;

            var fresh = GameState.NewRecipes();

            var canvas = Ui.MakeCanvas(transform);
            Ui.Backdrop(canvas.transform, "diner_bg", 0.45f);
            var v = Ui.Panel(canvas.transform, 1180, "ui_panel", 14, 4);
            Ui.Place((RectTransform)v.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180, 100));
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
            var grid = Ui.ScrollPanel(v.transform, 1150, Mathf.Min(rowsN * 44 + 26, 290), out dishScroll, 6, 6);
            Ui.Size(dishScroll, -1, Mathf.Min(rowsN * 44 + 26, 290));
            for (int i = 0; i < open.Count; i += cols)
            {
                var row = Ui.Row(grid.transform, cols == 3 ? 10 : 16);
                for (int k = i; k < Mathf.Min(i + cols, open.Count); k++)
                {
                    var r = open[k];
                    var id = r.Id;
                    var cell = Ui.Row(row.transform, 4);
                    Ui.Size(cell, cellW);
                    Ui.Size(Ui.Image(cell.transform, r.Icon, null, false), 36, 26);
                    Ui.Size(Ui.Label(cell.transform, (Kitchen.IsTrend(r.Id) ? "<color=#ff8a5a>熱門</color> " : "") + r.Name + (GameState.DishLevel(r.Id) > 0 ? " Lv" + (GameState.DishLevel(r.Id) + 1) : "") + "　" + Ui.Y("$" + GameState.DishPrice(r)) + "\n<size=11>" + GameState.NeedsText(r) + "</size>", nameSize, r.Color, false), nameW);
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
                Ui.Label(v.transform, "<size=12>未解鎖（" + locked.Count + "）：" +
                    string.Join("　", locked.Select(r => r.Name + "＝" + r.Hint).ToArray()) + "</size>", 18, new Color(1, 1, 1, .55f));

            limitLabel = Ui.Label(v.transform, "", 18, Ui.Cyan);
            var btns = Ui.Row(v.transform, 12, true);
            Ui.Button(btns.transform, "自動配菜（熱門菜優先）", AutoFill);
            Ui.Button(btns.transform, "開店！", Confirm);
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
            foreach (var r in GameState.Recipes) if (r.Id != "mash") plan[r.Id] = 0;
            // 照預估客人數配（多 2 份備用）：挑貴的前幾道（菜單上限），輪流各加一份，
            // 讓菜單有變化（客人點的菜不會全部一樣，「出餐某道菜」的任務也做得到）
            int budget = GameState.ExpectedGuests + 2;
            var picks = GameState.Recipes.Where(x => x.Unlocked && x.Id != "mash" && CanAdd(x.Id))
                                         .OrderByDescending(x => Kitchen.IsTrend(x.Id) ? 1 : 0).ThenByDescending(x => GameState.DishPrice(x))
                                         .Take(GameState.MenuSlots).ToList(); // 熱門菜一定排第一（做得出來的話），其餘先排貴的
            bool added = true;
            while (budget > 0 && added)
            {
                added = false;
                foreach (var r in picks)
                {
                    if (budget <= 0) break;
                    if (!CanAdd(r.Id)) continue;
                    plan[r.Id]++; budget--; added = true;
                }
            }
            Refresh();
        }

        void Refresh()
        {
            storageLabel.text = "冷藏庫剩餘：" + Ui.Y(GameState.ItemsText(Remaining()));
            int total = plan.Where(kv => kv.Key != "mash").Sum(kv => kv.Value);
            limitLabel.text = "預計今晚約 " + Ui.Y(GameState.ExpectedGuests + " 位") + "客人，已準備 " + Ui.Y(total + " 份") + "（不含馬鈴薯泥）。菜單 " +
                              Ui.Y(DishCount() + "/" + GameState.MenuSlots) + " 道，沒煮完的會退回冷藏庫。";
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
