using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>居民委託（信任 3 顆心觸發）＋信任事件（6 顆心觸發）。</summary>
    public class ResidentQuest
    {
        public string Item;
        public int Count, Money;
        public string Ask, Remind, Thanks;
        public string Seed;  // 額外送的種子（可為 null）
        public int SeedN;
        public string[] Event; // 信任事件的對話（說話者都是本人）
        public string EventReward; // 信任事件的禮物（物品 id，"$" = 資金）
        public int EventRewardN;
    }

    /// <summary>
    /// v0.16 支線內容：火星季節、每週補給船訂單、居民委託與信任事件。
    /// 進度全部存在 GameState.Flags，所以存檔格式不用改。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class SideContent
    {
        // ================================================================ 季節
        public const int SeasonLen = 14;
        public static readonly string[] SeasonNames = { "春分季", "盛夏季", "沙暴季", "寒霜季" };
        /// <summary>v0.76：你在沙暴季降落（第 1 章的第一場沙塵暴、第 2 章的寒流才對得上季節）。</summary>
        public const int FirstSeason = 2;
        /// <summary>第 day 天是哪一季。</summary>
        public static int SeasonOf(int day) { return ((day - 1) / SeasonLen + FirstSeason) % 4; }
        public static int Season { get { return SeasonOf(GameState.Day); } }
        public static int DayInSeason { get { return (GameState.Day - 1) % SeasonLen + 1; } }
        public static string SeasonText { get { return SeasonNames[Season] + " 第 " + DayInSeason + " 天"; } }

        /// <summary>每種作物可以種的季節（種子商店只賣當季的；已經種下的不會枯死）。</summary>
        static readonly Dictionary<string, int[]> CropSeasons = new Dictionary<string, int[]>
        {
            { "wheat", new[] { 0, 2 } },
            { "tomato", new[] { 1, 2 } },
            { "strawberry", new[] { 3, 0 } },
            { "iceberry", new[] { 0, 1, 2, 3 } }, // v0.70：耐寒，一年四季都能種
        };
        public static bool InSeason(string crop)
        {
            int[] s;
            if (QuestNeeds(crop)) return true; // v0.69：主線要用的作物，不管季節都買得到種子
            return !CropSeasons.TryGetValue(crop, out s) || s.Contains(Season);
        }
        /// <summary>現在的主線任務要用這種作物（交貨、出指定的菜、小小客人之夜的甜點）。</summary>
        static bool QuestNeeds(string crop)
        {
            if (Story.AllDone || Story.State != 1) return false;
            var q = Story.Current;
            if (q.Goal == Goal.Have) return q.Key == crop;
            if (q.NightRule == "sweet") return crop == "strawberry";
            if (!q.Key.StartsWith("dish_")) return false;
            var r = GameState.Recipe(q.Key.Substring(5));
            return r != null && r.Needs.ContainsKey(crop);
        }
        public static string CropSeasonText(string crop)
        {
            int[] s;
            if (!CropSeasons.TryGetValue(crop, out s)) return "全年";
            return string.Join("、", s.Select(i => SeasonNames[i]).ToArray());
        }

        // ================================================================ 每週訂單
        public static int Week { get { return (GameState.Day - 1) / 7; } }
        public static int DaysLeftInWeek { get { return 7 - (GameState.Day - 1) % 7; } }

        static readonly string[][] OrderPools =
        {
            new[] { "wheat", "potato", "iron", "ice" },
            new[] { "copper", "fungus", "tomato", "iron", "ice" },
            new[] { "titanium", "microbe", "strawberry", "fungus", "copper" },
            new[] { "gold", "titanium", "meat", "strawberry", "microbe" },
            new[] { "rare", "gold", "pepper", "meat" },
            new[] { "rare", "pearl", "pepper", "gold" },
            // v0.72 第 7～10 章：前面潛點的特產
            new[] { "lakeprawn", "iceberry", "rare", "gold" },
            new[] { "crystalherb", "lakeprawn", "pearl", "gold" },
            new[] { "volcsalt", "crystalherb", "rare", "pepper" },
            new[] { "canyonfig", "volcsalt", "rare", "crystalherb" },
        };
        /// <summary>v0.72：訂單報酬跟著進度走，大約是一晚營收的六成。</summary>
        static readonly float[] OrderPay = { 1f, 1f, 3.2f, 4.2f, 6.2f, 6f, 4.5f, 5.5f, 6f, 6f, 7f };
        /// <summary>第 6 章起，一次要的數量加倍。</summary>
        static int OrderSize { get { return Story.Chapter >= 6 ? 2 : 1; } }

        static int ItemValue(string id) { return GameState.ItemValue(id); }

        /// <summary>這週的訂單；第一天自動產生。</summary>
        /// <summary>第 2 週（第 8 天）起才有訂單，讓第一週專心熟悉遊戲。</summary>
        public static bool OrdersActive { get { return Week >= 1 && !Story.Storm; } } // v0.72：大沙暴的時候沒有船
        /// <summary>「火星的菜單」之後，地球的補給船不來了，改成維克多的船。</summary>
        public static string OrderName { get { return Endings.World == Endings.Menu ? "維克多的船訂單" : "補給船訂單"; } }

        public static void EnsureOrder()
        {
            if (!OrdersActive || GameState.Flag("ord_week") == Week + 1) return;
            var F = GameState.Flags;
            F["ord_week"] = Week + 1;
            F["ord_done"] = 0;
            var rng = new System.Random(Week * 977 + 31);
            var pool = OrderPools[Mathf.Clamp(Story.Chapter - 1, 0, OrderPools.Length - 1)];
            var picks = pool.OrderBy(x => rng.Next()).Take(Story.Chapter >= 3 ? 3 : 2).ToArray();
            F["ord_lines"] = picks.Length;
            for (int i = 0; i < picks.Length; i++)
            {
                F["ord_k" + i] = System.Array.IndexOf(AllIds, picks[i]);
                int value = ItemValue(picks[i]);
                F["ord_n" + i] = Mathf.Clamp(Mathf.RoundToInt(60f / value) + rng.Next(0, 3), 2, 8) * OrderSize;
            }
        }

        static string[] AllIds { get { return GameState.Items.Select(x => x.Id).ToArray(); } }

        public static List<KeyValuePair<string, int>> OrderLines()
        {
            EnsureOrder();
            var list = new List<KeyValuePair<string, int>>();
            for (int i = 0; i < GameState.Flag("ord_lines"); i++)
            {
                int k = GameState.Flag("ord_k" + i);
                if (k < 0 || k >= AllIds.Length) continue;
                list.Add(new KeyValuePair<string, int>(AllIds[k], GameState.Flag("ord_n" + i)));
            }
            return list;
        }

        /// <summary>沒有進行中的訂單（第一週、或本週已交）。</summary>
        public static bool OrderDone { get { EnsureOrder(); return !OrdersActive || GameState.Flag("ord_done") > 0; } }
        public static int OrderReward { get { return Mathf.RoundToInt((OrderLines().Sum(kv => kv.Value * ItemValue(kv.Key)) * 1.6f + 40) * OrderPay[Mathf.Clamp(Story.Chapter, 0, 10)] / 10f) * 10; } }

        public static int OrderRep { get { return 3 + 2 * Mathf.Max(0, Story.Chapter - 2); } }

        public static int Have(string id) { return GameState.IsMineral(id) ? GameState.Minerals[id] : GameState.Storage[id]; }
        static void Take(string id, int n)
        {
            if (GameState.IsMineral(id)) GameState.Minerals[id] -= n; else GameState.Storage[id] -= n;
        }

        public static string OrderText()
        {
            var parts = OrderLines().Select(kv =>
                "<color=" + (Have(kv.Key) >= kv.Value ? "#8cff7a" : "#ff7a6a") + ">" + GameState.ItemName(kv.Key) + " " + Have(kv.Key) + "/" + kv.Value + "</color>");
            return string.Join("　", parts.ToArray());
        }

        public static bool CanDeliverOrder { get { return OrdersActive && !OrderDone && OrderLines().All(kv => Have(kv.Key) >= kv.Value); } }

        /// <summary>交訂單：扣東西、給錢和聲望。回傳拿到的錢。</summary>
        public static int DeliverOrder()
        {
            if (!CanDeliverOrder) return 0;
            foreach (var kv in OrderLines()) Take(kv.Key, kv.Value);
            int money = OrderReward;
            GameState.Money += money;
            GameState.Reputation += OrderRep;
            GameState.Flags["ord_done"] = 1;
            Story.AddStat("orders");
            return money;
        }

        // ================================================================ 居民委託與信任事件
        public const int QuestHearts = 3, EventHearts = 5; // v0.43：心事件改成 2／5／8 顆心，原本 6 顆心那段提前到 5 顆心

        static ResidentQuest Q(string item, int n, int money, string ask, string remind, string thanks, string[] ev, string evReward, int evN, string seed = null, int seedN = 0)
        {
            return new ResidentQuest { Item = item, Count = n, Money = money, Ask = ask, Remind = remind, Thanks = thanks, Event = ev, EventReward = evReward, EventRewardN = evN, Seed = seed, SeedN = seedN };
        }

        public static readonly Dictionary<string, ResidentQuest> Quests = new Dictionary<string, ResidentQuest>
        {
            { "chef", Q("fungus", 4, 120,
                "哼，別以為你的菜比較好吃。我在研究一道新的菇類料理……\n幫我弄 4 個火星菇來，讓你見識一下真正的手藝！",
                "火星菇呢？4 個！菌洞層多得是，快去！",
                "很好！……這、這不是在謝你喔！這是對手之間的公平交易！拿去！",
                new[] { "喂，你有空嗎？……我做了一道菜，想讓你試吃。", "……好吃？真的嗎？哈！我就知道！\n其實……能遇到你這種對手，我覺得在火星也不算太孤單。", "這是我的祕方香料，給你。別告訴別人是我給的！" },
                "meat", 3) },
            { "miner", Q("copper", 5, 150,
                "……支架快撐不住了。\n銅礦，5 個。可以的話。",
                "銅礦。紅土層和冰窟層都有。",
                "……謝了。你下去的時候，坑道會更安全。",
                new[] { "……坐。", "以前在地球，礦坑塌了。整班的人……只有我一個出來。\n後來就不太說話了。說話會想起他們。", "這塊金礦是我第一天在火星挖到的。……給你。下面很危險，平安回來。" },
                "gold", 2) },
            { "alien", Q("ice", 3, 100,
                "咕嚕咕嚕！今天的太陽好大好大，曬得咕嚕頭暈暈，好想吃冰冰！\n主廚可以給咕嚕 3 個冰晶嗎？",
                "冰冰……咕嚕在等冰冰……（肚子咕嚕叫）",
                "冰冰！！咕嚕最喜歡主廚了！這個亮亮的給你！",
                new[] { "咕嚕想跟主廚說一個祕密。", "村子裡的大家都說地表很可怕。可是有一天，風把主廚的菜香吹到了地底下。\n咕嚕忍不住，成了第一個敢爬上地表的族人。", "這裡有好吃的，有朋友。咕嚕覺得，這裡也是家。\n這是咕嚕家鄉的珍珠，咕嚕只有一顆……給主廚！" },
                "pearl", 1) },
            { "farmer", Q("wheat", 4, 110,
                "那個……如果不麻煩的話……\n我想用星麥做堆肥實驗，可以給我 4 份星麥嗎？",
                "星麥……慢慢來沒關係的。植物也是慢慢長的。",
                "謝謝你……這些草莓種子是我培育的，送給你。",
                new[] { "你看，這株番茄……是我在火星種活的第一株。", "剛來的時候，大家都說紅土種不出東西。\n我每天跟它說話，它就慢慢長大了。……你也是這樣，每天都很努力呢。", "這是我特別調的肥料。種的時候用，會長得很好喔。" },
                "$", 150, "strawberry", 3) },
            { "bot", Q("iron", 6, 120,
                "嗶嗶！叮咚的輪子快磨壞了！嗶！\n需要 6 個鐵礦換新零件！嗶嗶嗶！",
                "嗶！鐵礦 6 個！叮咚在等！嗶嗶！",
                "嗶嗶嗶！！新輪子！叮咚可以送更快了！謝謝主廚！嗶！",
                new[] { "嗶……叮咚有一個問題。", "叮咚的程式說「送餐機器人要有效率」。可是叮咚喜歡停下來跟大家聊天。\n這樣……是壞掉了嗎？嗶？", "……主廚說這叫做「朋友」？嗶嗶！叮咚把這個詞存進最重要的資料夾了！這個給你！" },
                "$", 200) },
            { "mechanic", Q("titanium", 3, 200,
                "喂，你。氣閘的密封圈快裂了，我需要 3 個鈦礦。\n別拖，拖到漏氣大家一起完蛋。",
                "鈦礦 3 個。冰窟層以下才有。雷射要先升級，懂？",
                "……修好了。哼，算你動作快。這些錢拿去，別亂花。",
                new[] { "……你那支雷射我順手幫你調了一下。不用謝。", "我爸以前說，修東西的人最重要的不是手，是耐心。\n我一直學不會。但看你每天一點一點把餐館弄起來……好像懂了一點。", "這個鈦礦是多的。拿去升級裝備。……不准說我人很好。" },
                "titanium", 3) },
            { "traveler", Q("strawberry", 2, 180,
                "我在某顆星球吃過一種很甜的紅色果實……\n聽說小禾種的霜晶草莓很像。能幫我弄 2 顆嗎？",
                "霜晶草莓……寒霜季和春分季才種得出來喔。",
                "就是這個味道……謝謝你。讓我想起一個很久以前的朋友。",
                new[] { "要聽個故事嗎？", "我去過十二顆星球。每一顆我都只待到想念它之前就離開。\n可是火星……我已經在這裡待太久了。大概是因為你的餐館吧。", "這些是我從各個星球收集的種子。種下去，就像我把旅途留在這裡了。" },
                "$", 250, "tomato", 4) },
            { "officer", Q("meat", 3, 160,
                "主廚。基地的緊急口糧不足。\n依規定，我需要 3 份甲殼肉入庫。",
                "甲殼肉，3 份。這是正式請求。",
                "入庫完成。感謝你的配合。……這是正式的報酬。",
                new[] { "……主廚，下班後，能陪我吃頓飯嗎？", "我每天照規矩做事，因為只要規矩對，大家就安全。\n可是有時候……規矩沒辦法讓人不寂寞。你的餐館可以。", "這是基地的特別補給金。我簽核的。……完全合規。" },
                "$", 300) },
            { "scientist", Q("microbe", 3, 220,
                "主廚主廚主廚！我需要發光微生物！3 個！現在！\n它們的發光機制可能改寫整個火星生物學！",
                "微生物！菌洞層！會發綠光的那種！快快快！",
                "太棒了太棒了！看這個螢光光譜！你是天才！不對我是天才！我們都是天才！",
                new[] { "主廚！我發現了！我發現了！", "地底的微生物和深淵的珍珠，好像是同一種生命在不同深度的樣子！\n火星不是死的星球，它一直都活著！", "這是我的研究補助，分你一半！沒有你的樣本就沒有這個發現！" },
                "$", 350) },
            { "kid", Q("tomato", 2, 90,
                "主廚主廚！我想學做番茄湯！\n可以給我 2 顆番茄嗎？拜託拜託！",
                "番茄！紅紅的那個！農場就有！",
                "哇！！我會好好學的！以後我也要當主廚！這是我的存錢筒！",
                new[] { "主廚，你看我畫的！", "這是你，這是餐館，這是大家！\n我長大要跟你一樣，讓大家吃到好吃的東西就會笑！", "這個送你！是我撿到最漂亮的礦石！" },
                "copper", 4) },
        };

        public static bool QuestActive(string id) { return GameState.Flag("req_" + id) == 1; }

        /// <summary>5 顆心事件可以看了（委託做完、信任夠、還沒看過）。</summary>
        public static bool HeartEventDue(string id)
        {
            return Quests.ContainsKey(id) && GameState.Flag("req_" + id) == 2 && TownsfolkData.Hearts(id) >= EventHearts && GameState.Flag("hev_" + id) == 0 && FiveOk(id);
        }
        /// <summary>咕嚕在第 3 章才說出自己是晶語族（v0.72）。</summary>
        static bool FiveOk(string id) { return id != "alien" || Story.IsDone("c3_dinner"); }

        /// <summary>
        /// 對話時呼叫：回傳要插入的台詞（沒有就回傳 null）。會處理接委託、交委託、信任事件。
        /// </summary>
        public static List<Line> Talk(string id, string speaker, out int hearts, List<KeyValuePair<string, int>> rewards)
        {
            hearts = 0;
            ResidentQuest q;
            if (!Quests.TryGetValue(id, out q)) return null;
            var F = GameState.Flags;
            int h = TownsfolkData.Hearts(id);
            var lines = new List<Line>();
            int st = GameState.Flag("req_" + id);
            if (st == 1)
            {
                if (Have(q.Item) >= q.Count)
                {
                    Take(q.Item, q.Count);
                    F["req_" + id] = 2;
                    int pay = Mathf.Max(q.Money, GameState.Flag("req_pay_" + id));
                    GameState.Money += pay;
                    rewards.Add(new KeyValuePair<string, int>("$", pay));
                    if (q.Seed != null) { GameState.Seeds[q.Seed] += q.SeedN; rewards.Add(new KeyValuePair<string, int>("seed:" + q.Seed, q.SeedN)); }
                    hearts = 2;
                    Story.AddStat("requests");
                    lines.Add(new Line { Speaker = speaker, Text = q.Thanks });
                    lines.Add(new Line { Text = "委託完成！（交出 " + GameState.ItemName(q.Item) + " ×" + q.Count + "）" });
                }
                else lines.Add(new Line { Speaker = speaker, Text = q.Remind + "\n<size=18>（" + GameState.ItemName(q.Item) + " " + Have(q.Item) + "/" + q.Count + "）</size>" });
                return lines;
            }
            if (st == 0 && h >= QuestHearts)
            {
                F["req_" + id] = 1;
                F["req_pay_" + id] = EventActions.Scale(q.Money); // v0.72：報酬跟著進度走，接的時候就說好
                lines.Add(new Line { Speaker = speaker, Text = q.Ask });
                lines.Add(new Line { Text = "接到委託：交給" + TownsfolkData.Get(id).Name + " " + GameState.ItemName(q.Item) + " ×" + q.Count + "（報酬 $" + F["req_pay_" + id] + "）" });
                return lines;
            }
            if (HeartEventDue(id))
            {
                F["hev_" + id] = 1;
                string t6;
                lines.Add(Cinematic.HeartCard(TownsfolkData.Get(id), h, TownsfolkData.FiveTitles.TryGetValue(id, out t6) ? t6 : "心裡話"));
                foreach (var t in q.Event) lines.Add(new Line { Speaker = speaker, Text = t });
                int evN = q.EventReward == "$" ? EventActions.Scale(q.EventRewardN) : q.EventRewardN;
                if (q.EventReward == "$") GameState.Money += evN;
                else if (GameState.IsMineral(q.EventReward)) GameState.Minerals[q.EventReward] += q.EventRewardN;
                else GameState.Storage[q.EventReward] += q.EventRewardN;
                rewards.Add(new KeyValuePair<string, int>(q.EventReward, evN));
                hearts = 1;
                Story.AddStat("heart_events");
                return lines;
            }
            return null;
        }

        /// <summary>還沒完成的居民委託（給指揮中心看板用）。</summary>
        public static string ActiveRequestsText()
        {
            var parts = Quests.Where(kv => QuestActive(kv.Key)).Select(kv =>
                TownsfolkData.Get(kv.Key).Name + "：" + GameState.ItemName(kv.Value.Item) + " " + Have(kv.Value.Item) + "/" + kv.Value.Count).ToArray();
            return parts.Length == 0 ? "（沒有）" : string.Join("　", parts);
        }
    }
}
