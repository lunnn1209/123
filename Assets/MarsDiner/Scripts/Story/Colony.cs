using System.Collections.Generic;
using System.Linq;

namespace MarsDiner
{
    /// <summary>
    /// 開墾與進駐（v0.36）：一開始只有你和廚房機器人小鍋。完成指定的主線任務後，
    /// 隔天早上移民船會把新的人送來（主線角色與居民）。
    /// 進駐紀錄存在 Flags["arr_&lt;id&gt;"]；舊存檔（colony_legacy）視為所有人都已經在了。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class Colony
    {
        public class Arrival
        {
            public string Id, Name, AfterQuest;
            public bool Visitor; // 來訪的客人（葛雷），不是住民
        }

        /// <summary>誰在什麼任務完成後搬進來。Id：主線角色用 StoryData.Speakers 的 id，居民用 TownsfolkData 的 id。</summary>
        public static readonly Arrival[] Arrivals =
        {
            new Arrival { Id = "kettle", Name = "小鍋", AfterQuest = null },
            new Arrival { Id = "lia", Name = "莉亞指揮官", AfterQuest = "c1_dorms" },
            new Arrival { Id = "farmer", Name = "溫室農夫小禾", AfterQuest = "c1_dorms" },
            new Arrival { Id = "miner", Name = "採礦探勘員布洛克", AfterQuest = "c2_dorm3" },
            new Arrival { Id = "bot", Name = "送餐機器人叮咚", AfterQuest = "c2_dorm3" },
            new Arrival { Id = "ade", Name = "工程師阿德", AfterQuest = "c3_workshop" },
            new Arrival { Id = "mechanic", Name = "機械工程師芮塔", AfterQuest = "c3_workshop" },
            new Arrival { Id = "mira", Name = "米拉博士", AfterQuest = "c3_lab" },
            new Arrival { Id = "scientist", Name = "艾克斯博士", AfterQuest = "c3_lab" },
            new Arrival { Id = "alien", Name = "外星饕客咕嚕", AfterQuest = "c3_depth" },
            new Arrival { Id = "gray", Name = "美食評論家葛雷", AfterQuest = "c4_expand", Visitor = true },
            new Arrival { Id = "chef", Name = "主廚太空人鍋巴", AfterQuest = "c4_tower" },
            new Arrival { Id = "traveler", Name = "太空旅人諾亞", AfterQuest = "c4_tower" },
            new Arrival { Id = "officer", Name = "韓副官", AfterQuest = "c5_school" },
            new Arrival { Id = "kid", Name = "太空小助手小豆", AfterQuest = "c5_school" },
        };

        /// <summary>主線角色住哪一棟（還沒蓋好就先待在著陸艙旁邊）。</summary>
        public static readonly Dictionary<string, string> Homes = new Dictionary<string, string>
        {
            { "kettle", "diner" }, { "lia", "command" }, { "ade", "workshop" }, { "mira", "lab" },
        };

        public static bool Legacy { get { return GameState.Flag("colony_legacy") == 1; } }

        public static bool Arrived(string id)
        {
            if (Legacy) return true;
            var a = Arrivals.FirstOrDefault(x => x.Id == id);
            if (a == null) return true; // 不在名單上的人一直都在
            return a.AfterQuest == null || GameState.Flag("arr_" + id) == 1;
        }

        /// <summary>每天早上：條件達成的人搬進來。回傳這次新來的人（給開場訊息用）。</summary>
        public static List<Arrival> ProcessArrivals()
        {
            var list = new List<Arrival>();
            if (Legacy) return list;
            foreach (var a in Arrivals)
            {
                if (a.AfterQuest == null || GameState.Flag("arr_" + a.Id) == 1) continue;
                if (!Story.IsDone(a.AfterQuest)) continue;
                GameState.Flags["arr_" + a.Id] = 1;
                GameState.Flags["arr_day_" + a.Id] = GameState.Day; // v0.72 登陸紀念日
                list.Add(a);
                Goals.AddXp(20); // v0.38：有人搬來，殖民地經驗 +20
            }
            return list;
        }

        /// <summary>還沒搬來的人什麼時候會來（給任務指引用）。</summary>
        public static string WaitingText(string id)
        {
            if (id.StartsWith("town_")) id = id.Substring(5); // v0.69：居民也會交代主線任務
            var a = Arrivals.FirstOrDefault(x => x.Id == id);
            if (a == null || Arrived(id)) return null;
            return Story.IsDone(a.AfterQuest) ? a.Name + "明天早上會搭移民船抵達" : a.Name + "還沒搬來殖民地";
        }

        /// <summary>
        /// v0.35 以前的存檔：殖民地早就蓋好了、大家都在。把開墾建築全部標成已建成，
        /// 主線進度照任務 id 對到新的任務表。
        /// </summary>
        public static void MigrateLegacy()
        {
            if (GameState.Flags.ContainsKey("colony_v36")) return;
            GameState.Flags["colony_v36"] = 1;
            GameState.Flags["colony_legacy"] = 1;
            foreach (var b in GameState.Buildings)
                if (b.House != null) GameState.Built.Add(b.Id);
            Story.RemapLegacyQuest();
        }
    }
}
