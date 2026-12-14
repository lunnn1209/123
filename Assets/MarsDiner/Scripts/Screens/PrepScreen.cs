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

            var canvas = Ui.MakeCanvas(transform);
            Ui.Backdrop(canvas.transform, "diner_bg", 0.45f);
            var v = Ui.Panel(canvas.transform, 1040, "ui_panel", 14, 6);
            Ui.Place((RectTransform)v.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040, 100));
            Ui.Header(v.transform, "準備今晚的菜單｜第 " + GameState.Day + " 個火星日");
            storageLabel = Ui.Label(v.transform, "", 24);

            var head = Ui.Row(v.transform);
            Ui.Size(Ui.Label(head.transform, "", 18, null, false), 52);
            Ui.Size(Ui.Label(head.transform, "菜色", 18, new Color(1, 1, 1, .55f), false), 200);
            Ui.Size(Ui.Label(head.transform, "需要食材（每份）", 18, new Color(1, 1, 1, .55f), false), 380);
            Ui.Size(Ui.Label(head.transform, "售價", 18, new Color(1, 1, 1, .55f), false), 80);
            Ui.Size(Ui.Label(head.transform, "份數", 18, new Color(1, 1, 1, .55f), false, TextAnchor.UpperCenter), 170);

            foreach (var r in GameState.Recipes)
            {
                var id = r.Id;
                var row = Ui.Row(v.transform);
                Ui.Size(Ui.Image(row.transform, r.Icon, null, false), 52, 36);
                Ui.Size(Ui.Label(row.transform, r.Name, 24, r.Color, false), 200);
                Ui.Size(Ui.Label(row.transform, GameState.NeedsText(r), 18, null, true), 380);
                Ui.Size(Ui.Label(row.transform, "$" + r.Price, 24, Ui.Yellow, false), 80);
                minus[id] = Ui.Button(row.transform, "－", () => Change(id, -1));
                Ui.Size(minus[id], 52, 40);
                counts[id] = Ui.Label(row.transform, "0", 24, null, false, TextAnchor.MiddleCenter);
                Ui.Size(counts[id], 56);
                plus[id] = Ui.Button(row.transform, "＋", () => Change(id, 1));
                Ui.Size(plus[id], 52, 40);
            }

            limitLabel = Ui.Label(v.transform, "", 18, Ui.Cyan);
            var btns = Ui.Row(v.transform, 12, true);
            Ui.Button(btns.transform, "自動配菜（先排貴的）", AutoFill);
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
            return plan.Count(kv => kv.Value > 0);
        }

        bool CanAdd(string id)
        {
            // 每晚最多上架 6 道菜
            if (plan[id] == 0 && DishCount() >= GameState.MaxDishesPerNight) return false;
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
            foreach (var r in GameState.Recipes.OrderByDescending(x => x.Price))
            {
                if (r.Id == "mash") continue;
                while (CanAdd(r.Id)) plan[r.Id]++;
            }
            Refresh();
        }

        void Refresh()
        {
            storageLabel.text = "冷藏庫剩餘：" + Ui.Y(GameState.ItemsText(Remaining()));
            limitLabel.text = "今晚菜單 " + Ui.Y(DishCount() + "/" + GameState.MaxDishesPerNight) + " 道　貴的菜賺得多，但食材要去更深處找或在農場種。沒煮完的份量會退回冷藏庫。";
            foreach (var id in counts.Keys)
            {
                counts[id].text = plan[id].ToString();
                Ui.SetInteractable(plus[id], CanAdd(id));
                Ui.SetInteractable(minus[id], plan[id] > 0);
            }
        }

        void Confirm()
        {
            GameState.Storage = Remaining();
            if (Confirmed != null) Confirmed(new Dictionary<string, int>(plan));
        }
    }
}
