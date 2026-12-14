using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>殖民地補給站：升級探勘裝備，然後出發迎接下一個火星日。</summary>
    public class ShopScreen : MonoBehaviour
    {
        public Action NextDay;
        Canvas canvas;
        GameObject panel;

        void Start()
        {
            canvas = Ui.MakeCanvas(transform);
            Ui.Backdrop(canvas.transform, "sky_bg", 0.5f);
            Build();
        }

        void Build()
        {
            if (panel != null) Destroy(panel);
            var v = Ui.CenterPanel(canvas.transform, 880);
            panel = v.gameObject;
            Ui.Header(v.transform, "殖民地補給站");
            Ui.Label(v.transform, "資金 " + Ui.Y("$" + GameState.Money) + "　　餐館聲望 " + Ui.Y("★" + GameState.Reputation), 24);
            Ui.Label(v.transform, "冷藏庫：" + GameState.ItemsText(GameState.Storage), 18, new Color(1, 1, 1, .8f));

            foreach (var u in GameState.Upgrades)
            {
                var id = u.Id;
                int lv = GameState.Levels[id];
                var row = Ui.Row(v.transform, 14);
                var stars = new string('■', lv) + new string('□', GameState.MaxLevel - lv);
                var l = Ui.Label(row.transform, u.Name + "　" + Ui.C(stars) + "\n<size=18>" + u.Desc + "</size>", 24);
                Ui.Size(l, -1, -1, 1);
                Button b;
                if (lv >= GameState.MaxLevel)
                {
                    b = Ui.Button(row.transform, "已滿級", null);
                    Ui.SetInteractable(b, false);
                }
                else
                {
                    int cost = GameState.UpgradeCost(id);
                    b = Ui.Button(row.transform, "升級　$" + cost, () => Buy(id));
                    Ui.SetInteractable(b, GameState.Money >= cost);
                }
                Ui.Size(b, 210, 56);
            }

            if (GameState.Money >= GameState.ColonyGoal) GameState.GoalReached = true;
            if (GameState.GoalReached)
            {
                Ui.Label(v.transform, "殖民地擴建完成！新的客人與更深的區域會在正式版開放。（垂直切片到此結束，可以繼續玩）", 18, GameState.Hex("#8cff7a"));
            }
            else
            {
                Ui.Label(v.transform, "殖民地擴建目標：資金 " + Ui.Y("$" + GameState.Money) + " / $" + GameState.ColonyGoal, 18);
                Image fill;
                var bar = Ui.Bar(v.transform, GameState.Hex("#4fb4ff"), out fill);
                Ui.Size(bar, -1, 16);
                fill.fillAmount = Mathf.Clamp01(GameState.Money / (float)GameState.ColonyGoal);
            }
            Ui.Button(v.transform, "出發：第 " + (GameState.Day + 1) + " 個火星日", () => { if (NextDay != null) NextDay(); });
        }

        void Buy(string id)
        {
            int cost = GameState.UpgradeCost(id);
            if (GameState.Money < cost || GameState.Levels[id] >= GameState.MaxLevel) return;
            GameState.Money -= cost;
            GameState.Levels[id] += 1;
            Build();
        }
    }
}
