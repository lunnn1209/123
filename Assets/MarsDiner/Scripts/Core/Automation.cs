using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// 自動化後期設備（v0.50，P3）：在補給站「殖民地建設」蓋。
    /// - 採礦無人機（drone）：每天早上帶回礦物，架得越深的中繼信標，帶回的礦越好。
    /// - 自動收成機器人（harvestbot）：每天早上收成熟的作物，再幫有種東西的田澆水。
    /// - 自動送餐車（servebot，原本叫送餐機器人，跟居民叮咚撞名所以改名）：晚上出餐台有菜就自動送給客人（跟服務生分開算，可以一起用）。
    /// </summary>
    public static class Automation
    {
        public static bool Drone { get { return GameState.Has("drone"); } }
        public static bool HarvestBot { get { return GameState.Has("harvestbot"); } }
        public static bool ServeBot { get { return GameState.Has("servebot"); } }

        /// <summary>今天早上的報告（WorldPhase 顯示一次就清掉，不存檔）。</summary>
        public static string Report = "";

        // v0.68：晚上變長，建築每天產出的食材也變多
        public const int GreenhouseYield = 5, IceYield = 6, HydroYield = 5;

        /// <summary>殖民地建築的每日產出（探勘回來時結算）。回傳要顯示的文字。</summary>
        public static List<string> DailyProduce()
        {
            var lines = new List<string>();
            if (GameState.Has("greenhouse"))
            {
                int y = Story.StormYield(GreenhouseYield);
                GameState.Storage["fungus"] += y;
                lines.Add("菇菇溫室今日收成：火星菇 ×" + y + "（已放進冷藏庫）");
            }
            if (GameState.Has("icemaker"))
            {
                GameState.Storage["ice"] += IceYield;
                lines.Add("製冰廠今日產出：冰晶 ×" + IceYield + "（已放進冷藏庫）");
            }
            if (GameState.Has("hydro"))
            {
                string[] crops = { "potato", "wheat", "tomato", "strawberry" };
                var c = crops[(GameState.Day * 7 + 3) % crops.Length];
                int y = Story.StormYield(HydroYield);
                GameState.Storage[c] += y;
                lines.Add("水耕溫室今日收成：" + GameState.ItemName(c) + " ×" + y + "（已放進冷藏庫）");
            }
            return lines;
        }

        /// <summary>過夜之後（作物已經長完）呼叫。</summary>
        public static void Morning()
        {
            var lines = new List<string>();
            if (Drone)
            {
                var got = new Dictionary<string, int> { { "iron", 3 }, { "copper", 2 } };
                int deep = Elevator.Deepest; // v0.61：看架得最深的中繼信標
                if (deep >= 50) got["titanium"] = 2;
                if (deep >= 100) got["gold"] = 1;
                if (deep >= 125) got["rare"] = 1;
                if (deep >= 150) { got["gold"] = got.ContainsKey("gold") ? got["gold"] + 1 : 1; got["rare"] = got.ContainsKey("rare") ? got["rare"] + 1 : 1; }
                foreach (var kv in got) GameState.Minerals[kv.Key] += kv.Value;
                lines.Add("採礦無人機帶回：" + GameState.ItemsText(got));
            }
            if (HarvestBot)
            {
                var got = new Dictionary<string, int>();
                int watered = 0;
                foreach (var t in GameState.Farm.Values)
                {
                    if (t.Crop == null) continue;
                    if (GameState.IsMature(t))
                    {
                        var c = GameState.Crop(t.Crop);
                        int y = Story.StormYield(c.Yield);
                        GameState.Storage[c.Id] += y;
                        Story.AddStat("harvested", y);
                        int n; got.TryGetValue(c.Id, out n); got[c.Id] = n + y;
                        if (c.Regrow > 0) t.Growth = c.Days - c.Regrow;
                        else { t.Crop = null; t.Growth = 0; continue; }
                    }
                    if (!t.Watered) { t.Watered = true; watered++; }
                }
                if (got.Count > 0) lines.Add("自動收成機器人收成：" + GameState.ItemsText(got) + "（已放進冷藏庫）");
                if (watered > 0) lines.Add("自動收成機器人幫 " + watered + " 格田澆了水");
            }
            Report = string.Join("\n", lines.ToArray());
        }
    }
}
