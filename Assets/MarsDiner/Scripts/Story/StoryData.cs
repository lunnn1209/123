using System.Collections.Generic;

namespace MarsDiner
{
    /// <summary>一句對話。Speaker = null 是旁白（章節標題、敘述）。</summary>
    public class Line
    {
        public string Speaker, Text;
        public string[] Choices; // 有值＝這句要玩家選擇（選到第幾個寫進 Flags[ChoiceFlag]）
        public string ChoiceFlag;
    }

    /// <summary>任務目標種類。</summary>
    public enum Goal
    {
        Stat,     // 累計數值從接任務起增加 Target（例如：出餐 10 份）
        MaxStat,  // 歷史最高值達到 Target（例如：最深到 60 公尺）
        Rep,      // 聲望達到 Target
        Build,    // 蓋好某棟建築（Key = 建築 id）
        Money,    // 資金達到 Target
    }

    public class QuestDef
    {
        public string Id, Title, Desc;
        public int Chapter;
        public Goal Goal;
        public string Key;   // 統計 key 或建築 id
        public int Target;
        public int RewardMoney;
        public Dictionary<string, int> RewardItems; // 食材、礦物或 "seed:xxx"
        public Line[] Intro, Done;
    }

    /// <summary>
    /// 主線劇情：5 章、20 個任務。玩家是從地球派來的新主廚，
    /// 要讓快被放棄的「赤岩殖民地」自給自足，並解開地底訊號之謎。
    /// 進度推進點：每天早上（農場）與補給站。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class StoryData
    {
        public static readonly string[] ChapterNames =
        {
            "", "第一章　新主廚報到", "第二章　讓殖民地活下去", "第三章　地底的訊號", "第四章　地球來的評論家", "終章　火星之心",
        };

        /// <summary>說話者 → (顯示名稱, 頭像)。</summary>
        public static readonly Dictionary<string, string[]> Speakers = new Dictionary<string, string[]>
        {
            { "lia", new[] { "莉亞指揮官", "portrait_lia" } },
            { "ade", new[] { "工程師阿德", "portrait_ade" } },
            { "mira", new[] { "米拉博士", "portrait_mira" } },
            { "kettle", new[] { "廚房機器人小鍋", "portrait_kettle" } },
            { "gray", new[] { "美食評論家葛雷", "portrait_gray" } },
            { "you", new[] { "你", "portrait_you" } },
        };

        static Line L(string sp, string text) { return new Line { Speaker = sp, Text = text }; }
        static Line N(string text) { return new Line { Speaker = null, Text = text }; }
        static Dictionary<string, int> R(params object[] kv)
        {
            var d = new Dictionary<string, int>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = (int)kv[i + 1];
            return d;
        }

        /// <summary>新遊戲第一天早上的開場。</summary>
        public static readonly Line[] Opening =
        {
            N("西元 2189 年，火星・赤岩殖民地。\n地球的補給船越來越少，殖民地只剩下四十幾個人。"),
            N("你搭最後一班補給船抵達這裡——新的殖民地主廚。"),
            L("lia", "歡迎來到赤岩。我是指揮官莉亞。\n老實說，你來得不是時候。"),
            L("lia", "地球議會在考慮關閉這個殖民地。他們覺得我們永遠無法自給自足。"),
            L("lia", "但只要大家吃得飽、士氣還在，我們就有機會證明他們錯了。這就是你的工作。"),
            L("kettle", "嗶嗶！新主廚！我是廚房機器人小鍋！\n前一任主廚回地球之後，我已經煮了三個月的馬鈴薯泥了！"),
            L("kettle", "出殖民地東門就是溫室農場，整片草地都能種：" + Ui.Key("1") + " 鋤頭翻土、" + Ui.Key("3") + " 種子播種、" + Ui.Key("2") + " 澆水壺澆水。\n作物當天有澆水，過夜才會長大喔！"),
            L("kettle", "你家在殖民地西北角，餐館在正中間，種子攤在南邊的倉庫區；西門外是荒地，可以撿冰晶和火星菇。"),
            L("kettle", "準備好就從南門出去，走到東南邊的「地底氣閘」按 " + Ui.Key("E") + "，穿上太空衣去地底找食材和礦物，晚上回餐館開店！"),
            L("lia", "我會把需要你幫忙的事寫在右上角的「目前任務」。\n頭上有「!」的人有事找你，走過去按 " + Ui.Key("E") + " 說話。去吧，主廚。"),
        };

        public static readonly QuestDef[] Quests =
        {
            // ================================================================ 第一章
            new QuestDef
            {
                Id = "c1_harvest", Chapter = 1, Title = "第一次收成", Desc = "在農場收成作物 4 個",
                Goal = Goal.Stat, Key = "harvested", Target = 4, RewardMoney = 30, RewardItems = R("seed:potato", 4),
                Intro = new[] { L("kettle", "第一個任務：讓農場動起來！星麥 2 天就會熟，記得每天澆水。") },
                Done = new[] { L("kettle", "哇！真的長出東西了！殖民地好久沒看到新鮮作物了！"), L("lia", "幹得好。多送你幾包馬鈴薯種子。") },
            },
            new QuestDef
            {
                Id = "c1_serve", Chapter = 1, Title = "開張營業", Desc = "晚上在餐館出餐給 12 位客人",
                Goal = Goal.Stat, Key = "served", Target = 12, RewardMoney = 60,
                Intro = new[] { L("lia", "殖民地的人吃了三個月的馬鈴薯泥，士氣很低。\n讓他們嚐嚐像樣的菜吧。") },
                Done = new[] { L("ade", "喔！你就是新主廚？我是工程師阿德！\n昨晚那道菜讓我加班修了一整晚的管線都不累了！") },
            },
            new QuestDef
            {
                Id = "c1_mine", Chapter = 1, Title = "工程師的請求", Desc = "從地底帶回鐵礦 6 個",
                Goal = Goal.Stat, Key = "got_iron", Target = 6, RewardMoney = 40, RewardItems = R("copper", 2),
                Intro = new[] { L("ade", "我想幫你蓋一間溫室，但倉庫連鐵都不夠……\n地底灰色斑點的方塊就是鐵礦，用雷射挖下來帶回來給我！") },
                Done = new[] { L("ade", "夠了夠了！再加上這兩個銅，溫室的骨架就有著落了。") },
            },
            new QuestDef
            {
                Id = "c1_greenhouse", Chapter = 1, Title = "殖民地的第一棟新建築", Desc = "在補給站蓋好「溫室」",
                Goal = Goal.Build, Key = "greenhouse", RewardMoney = 80,
                Intro = new[] { L("ade", "去殖民地南邊的補給站，在「殖民地建設」櫃台就能蓋溫室。\n蓋好之後每天都會長出火星菇！") },
                Done = new[] { N("溫室的燈亮起來了。好幾個殖民者跑出來看。"), L("lia", "……很久沒看到大家笑了。謝謝你，主廚。"), N("第一章　完") },
            },
            // ================================================================ 第二章
            new QuestDef
            {
                Id = "c2_depth", Chapter = 2, Title = "往更深處", Desc = "探勘到地下 60 公尺",
                Goal = Goal.MaxStat, Key = "maxdepth", Target = 60, RewardMoney = 80, RewardItems = R("ice", 4),
                Intro = new[]
                {
                    L("lia", "壞消息。地球議會訂了期限：殖民地要在一年內證明能自給自足，不然就撤離。"),
                    L("lia", "我們需要水、氧氣，還有更多資源。淺層的礦快被挖光了，得往深處去。"),
                    L("ade", "記得升級氧氣罐！深層很冷，氧氣用得比較快。"),
                },
                Done = new[] { L("ade", "六十公尺！以前的探勘隊從沒下去那麼深過。你是主廚還是探險家啊？") },
            },
            new QuestDef
            {
                Id = "c2_icemaker", Chapter = 2, Title = "水是生命", Desc = "蓋好「製冰廠」",
                Goal = Goal.Build, Key = "icemaker", RewardMoney = 100,
                Intro = new[] { L("lia", "殖民地的淨水系統撐不久了。製冰廠能把地底冰晶處理成飲用水，順便供應你的廚房。") },
                Done = new[] { L("kettle", "嗶！冰晶自動送進廚房了！小鍋可以專心煮拉麵了！") },
            },
            new QuestDef
            {
                Id = "c2_rep", Chapter = 2, Title = "口碑", Desc = "餐館聲望達到 ★30",
                Goal = Goal.Rep, Target = 30, RewardMoney = 120,
                Intro = new[] { L("lia", "地球那邊會看殖民地的士氣報告。餐館的聲望，就是最好的士氣指標。") },
                Done = new[] { L("lia", "士氣報告第一次是綠色的。議會的回覆語氣變客氣了。") },
            },
            new QuestDef
            {
                Id = "c2_o2", Chapter = 2, Title = "呼吸的權利", Desc = "蓋好「氧氣工廠」",
                Goal = Goal.Build, Key = "o2plant", RewardMoney = 150, RewardItems = R("titanium", 2),
                Intro = new[] { L("ade", "氧氣工廠需要鈦礦，鈦礦大概在 70 公尺以下才有。\n蓋好之後，你出艙的氧氣也會多 20 秒！") },
                Done = new[]
                {
                    N("氧氣工廠開始運轉。殖民地第一次不用靠地球補給的氧氣瓶。"),
                    L("lia", "我們做到了最重要的一步。"),
                    L("mira", "……打擾一下。你就是那位會下到深層的主廚嗎？"),
                    N("第二章　完"),
                },
            },
            // ================================================================ 第三章
            new QuestDef
            {
                Id = "c3_microbe", Chapter = 3, Title = "發光的謎", Desc = "帶回發光微生物 8 個",
                Goal = Goal.Stat, Key = "got_microbe", Target = 8, RewardMoney = 100,
                Intro = new[]
                {
                    L("mira", "我是生物學家米拉。我一直在研究地底的發光微生物。"),
                    L("mira", "奇怪的是——它們發光的節奏，每一隻都一樣。像在……同步。"),
                    L("mira", "能幫我多帶一些樣本回來嗎？當然，剩下的你拿去做星光濃湯也沒關係。"),
                },
                Done = new[] { L("mira", "果然！不管從哪裡採到的，閃爍週期都是 7.3 秒。\n這不是巧合，有什麼東西在發出訊號。") },
            },
            new QuestDef
            {
                Id = "c3_depth", Chapter = 3, Title = "訊號的源頭", Desc = "探勘到地下 130 公尺",
                Goal = Goal.MaxStat, Key = "maxdepth", Target = 130, RewardMoney = 150, RewardItems = R("seed:strawberry", 3),
                Intro = new[] { L("mira", "我用地震儀定位了訊號，源頭在非常深的地方。至少一百三十公尺以下。"), L("ade", "那裡冷到連雷射都會結霜……先把採礦雷射升級吧。") },
                Done = new[] { L("you", "（在一百三十公尺深的地方，岩壁上的紫色結晶隨著同樣的節奏微微發光。）"), L("mira", "稀土結晶也在閃？它們和微生物是同一個系統的一部分！") },
            },
            new QuestDef
            {
                Id = "c3_rare", Chapter = 3, Title = "紫色結晶", Desc = "帶回稀土結晶 3 個",
                Goal = Goal.Stat, Key = "got_rare", Target = 3, RewardMoney = 200,
                Intro = new[] { L("mira", "稀土結晶通常只出現在最深的地層。能帶幾個回來給我分析嗎？") },
                Done = new[] { L("mira", "結晶裡有液態水的通道……還有微生物住在裡面。\n它們不是礦物，它們是某種生物的「骨架」。") },
            },
            new QuestDef
            {
                Id = "c3_refinery", Chapter = 3, Title = "精煉", Desc = "蓋好「礦石精煉廠」",
                Goal = Goal.Build, Key = "refinery", RewardMoney = 150,
                Intro = new[] { L("ade", "要分析結晶得先有精煉設備。精煉廠蓋好，礦物也能賣更好的價錢！") },
                Done = new[]
                {
                    L("lia", "米拉的報告我看了。這件事先別讓地球知道。"),
                    L("lia", "因為……地球要派人來了。一位美食評論家，兼任議會的視察員。"),
                    N("第三章　完"),
                },
            },
            // ================================================================ 第四章
            new QuestDef
            {
                Id = "c4_expand", Chapter = 4, Title = "迎接貴客", Desc = "蓋好「餐館擴建」",
                Goal = Goal.Build, Key = "expand", RewardMoney = 150,
                Intro = new[]
                {
                    L("lia", "視察員叫葛雷，在地球是很有名的美食評論家。他的報告會決定殖民地的未來。"),
                    L("lia", "他說要「親自吃吃看火星人吃的東西」。……壓力很大吧？"),
                    L("ade", "先把餐館擴建！總不能讓評論家跟礦工擠同一張桌子。"),
                },
                Done = new[] { L("kettle", "嗶嗶！多了一張桌子！小鍋也拿到新的圍裙了！") },
            },
            new QuestDef
            {
                Id = "c4_parfait", Chapter = 4, Title = "火星的甜點", Desc = "出餐「霜晶草莓聖代」4 份",
                Goal = Goal.Stat, Key = "dish_parfait", Target = 4, RewardMoney = 150,
                Intro = new[] { N("葛雷抵達了殖民地。"), L("gray", "我在地球吃過三千家餐廳。說吧，火星有什麼是地球吃不到的？"), L("kettle", "（小聲）主廚……用農場的霜晶草莓做聖代吧！只有火星的低溫才種得出來！") },
                Done = new[] { L("gray", "……這草莓的口感，像咬碎了一塊會唱歌的冰。\n嗯。繼續。") },
            },
            new QuestDef
            {
                Id = "c4_soup", Chapter = 4, Title = "星光濃湯", Desc = "出餐「星光濃湯」4 份",
                Goal = Goal.Stat, Key = "dish_soup", Target = 4, RewardMoney = 200,
                Intro = new[] { L("gray", "甜點不錯。但一家餐館的靈魂在湯裡。給我你們最好的湯。") },
                Done = new[] { L("gray", "這湯在發光？……而且喝下去，心跳好像變得很平靜。\n我需要一點時間寫報告。") },
            },
            new QuestDef
            {
                Id = "c4_rep", Chapter = 4, Title = "全殖民地的餐館", Desc = "餐館聲望達到 ★120",
                Goal = Goal.Rep, Target = 120, RewardMoney = 250,
                Intro = new[] { L("gray", "一道菜好吃不算什麼。我想看的是：這裡的每個人，是不是每天都吃得開心。") },
                Done = new[] { L("gray", "我看了三週。礦工、工程師、小孩，每個人晚上都在這裡笑。\n這就是我報告的結論。") },
            },
            new QuestDef
            {
                Id = "c4_tower", Chapter = 4, Title = "給地球的報告", Desc = "蓋好「星際通訊塔」",
                Goal = Goal.Build, Key = "tower", RewardMoney = 300,
                Intro = new[] { L("ade", "葛雷的報告得用通訊塔發回地球。最後一棟了，需要金礦和稀土！") },
                Done = new[]
                {
                    N("通訊塔把葛雷的報告送回地球。三天後，回覆來了。"),
                    L("lia", "「赤岩殖民地，准予永久設立。」……我們留下來了。"),
                    L("gray", "我會再來的。下次，我想吃那道會唱歌的聖代。"),
                    L("mira", "主廚……恭喜。但訊號變強了。它好像，在叫我們過去。"),
                    N("第四章　完"),
                },
            },
            // ================================================================ 終章
            new QuestDef
            {
                Id = "c5_bottom", Chapter = 5, Title = "最深處", Desc = "探勘到地下 160 公尺（岩床）",
                Goal = Goal.MaxStat, Key = "maxdepth", Target = 160, RewardMoney = 300,
                Intro = new[]
                {
                    L("mira", "訊號的源頭在一百六十公尺，就在岩床的正上方。"),
                    L("mira", "微生物、結晶、地底的冰……我想它們全部是同一個生命。一個巨大的、很慢很慢的心跳。"),
                    L("lia", "這是你的選擇。但我相信你能平安回來。"),
                },
                Done = new[] { N("岩床上方，一整片紫色結晶在黑暗中跳動。每 7.3 秒一次。"), L("you", "（這就是……火星之心。）") },
            },
            new QuestDef
            {
                Id = "c5_guardian", Chapter = 5, Title = "心臟的守衛", Desc = "打倒深淵層的守護巨獸",
                Goal = Goal.Stat, Key = "boss", Target = 1, RewardMoney = 400, RewardItems = R("pearl", 3),
                Intro = new[]
                {
                    L("mira", "結晶附近有東西在動。很大……殼是紫色的，跟結晶一樣。"),
                    L("ade", "我把你的雷射又調了一次。牠撞過來就往後退，等牠轉身再打。"),
                    L("lia", "如果太危險就用返回信標。活著回來比什麼都重要。"),
                },
                Done = new[]
                {
                    N("巨獸倒下時，結晶的光暗了一瞬，又慢慢亮回來。"),
                    L("mira", "牠不是敵人……牠是火星之心的白血球。牠只是在保護它。"),
                    L("mira", "現在我們知道了：這顆心臟，一直有人在守著。"),
                },
            },
            new QuestDef
            {
                Id = "c5_rare", Chapter = 5, Title = "心跳的碎片", Desc = "帶回稀土結晶 8 個",
                Goal = Goal.Stat, Key = "got_rare", Target = 8, RewardMoney = 300,
                Intro = new[] { L("mira", "如果結晶是它的一部分，我需要更多樣本才能確定它是不是……有意識的。") },
                Done = new[] { L("mira", "它在保溫。地底的冰沒有完全凍結，是因為它。\n火星的地下水，一直是它在守著。") },
            },
            new QuestDef
            {
                Id = "c5_feast", Chapter = 5, Title = "火星宴會", Desc = "單晚營收達到 $700",
                Goal = Goal.MaxStat, Key = "best_night", Target = 700, RewardMoney = 500,
                Intro = new[] { L("lia", "在決定怎麼處理這個發現之前，我想辦一場宴會。整個殖民地的人都會來。"), L("kettle", "嗶嗶嗶！全員出動！小鍋會火力全開！") },
                Done = new Line[0], // 結局在 Story.cs 裡處理
            },
        };

        /// <summary>結局前的抉擇。選項寫進 Flags["ending"]（1 或 2）。</summary>
        public static readonly Line[] Finale =
        {
            N("宴會結束後，殖民地的人都還沒散去。"),
            L("lia", "主廚，米拉的報告需要一個決定。地球問我們地底到底有什麼。"),
            L("mira", "如果公開，地球會派科學隊來，殖民地會得到更多資源……但它們也可能會開始挖。"),
            L("mira", "如果保密，它會繼續安靜地守著火星的水。只有我們知道。"),
            L("lia", "你帶我們走到這裡。最後這一步，由你決定。"),
            new Line { Speaker = "you", Text = "（要怎麼做？）", Choices = new[] { "公開發現，和地球一起研究它", "守護秘密，讓它繼續安靜地跳動" }, ChoiceFlag = "ending" },
        };

        public static readonly Line[] EndingA =
        {
            N("你把報告傳回了地球。"),
            N("一年後，第一支火星生物科學隊抵達赤岩。殖民地多了實驗室、醫院和學校。"),
            L("mira", "他們答應了，只觀察不開採。我會盯著的。"),
            L("gray", "地球上最熱門的餐廳預約，是一間火星餐館。我可是第一個寫它的人。"),
            L("lia", "主廚，你做的菜，讓兩個星球都記住了這裡。"),
            N("結局Ａ　兩顆星球的餐桌"),
        };

        public static readonly Line[] EndingB =
        {
            N("你們決定保密。報告上只寫著：「地底蘊藏豐富的冰與礦產。」"),
            N("每天晚上，餐館裡的星光濃湯微微發光，閃爍的節奏是 7.3 秒。"),
            L("mira", "它好像知道我們在保護它。最近，冰晶長得特別快。"),
            L("ade", "溫室的作物也是。這是謝禮吧？"),
            L("lia", "這個秘密，就是赤岩殖民地的家人才知道的事。"),
            N("結局Ｂ　守護心跳的人"),
        };

        // ---------------------------------------------------------------- 閒聊（沒有劇情時和 NPC 說話）
        static readonly Dictionary<string, string[][]> chatter = new Dictionary<string, string[][]>
        {
            // 每個角色：[第 1~2 章, 第 3~4 章, 終章以後]
            { "lia", new[]
                {
                    new[] { "殖民地的每一份補給都很珍貴。你的廚房，是大家撐下去的理由。", "我每天早上都會巡一次小鎮。今天的天空，紅得跟昨天一樣。" },
                    new[] { "地球的回覆越來越客氣了。都是你的功勞。", "米拉那邊的研究……老實說，我有點擔心。" },
                    new[] { "赤岩會一直在這裡。你也是。", "有空來指揮中心喝杯熱可可吧，雖然是粉泡的。" },
                } },
            { "ade", new[]
                {
                    new[] { "鐵礦、銅礦、鈦礦！有礦就有建築，有建築就有未來！", "荒地裡有些廢料堆，撿回來的金屬也能用喔。" },
                    new[] { "精煉廠的爐子我調了三天三夜。你聞得到焦味嗎？那是成功的味道。", "下次挖到金礦先給我看一眼，就看一眼。" },
                    new[] { "我在想下一棟要蓋什麼……火星遊樂園怎麼樣？", "通訊塔現在每天都收到地球的訂位信，好扯。" },
                } },
            { "mira", new[]
                {
                    new[] { "地底的微生物會發光，你看過嗎？很漂亮的。", "我在實驗室養了一些火星菇，它們長得比地球的快。" },
                    new[] { "7.3 秒……我現在連作夢都在數這個節奏。", "結晶裡的水，比地表的冰還要乾淨。" },
                    new[] { "我每天都會去確認它的心跳。今天也很平穩。", "謝謝你陪我走到最深的地方。" },
                } },
            { "kettle", new[]
                {
                    new[] { "嗶！今天的菜單是什麼？小鍋已經熱好鍋子了！", "嗶嗶！冷藏庫的食材記得早上確認一下喔！" },
                    new[] { "嗶！評論家先生來了之後，小鍋每天擦盤子擦到發亮！", "小鍋發現，客人吃到喜歡的菜時，聲望會跳得特別高！" },
                    new[] { "嗶嗶～小鍋覺得，火星是全宇宙最好吃的星球！", "今天也要開店喔，主廚！" },
                } },
            { "gray", new[]
                {
                    new[] { "……" },
                    new[] { "一道好菜，是讓人想再回來的菜。", "我在地球吃過三千家餐廳。這裡是第一家讓我想留下來的。" },
                    new[] { "下次來，我要點那道會唱歌的聖代。", "我的新書書名叫《紅色星球的餐桌》。你是第一章。" },
                } },
        };

        public static Line Chatter(string npc, int chapter, int day)
        {
            string[][] sets;
            if (!chatter.TryGetValue(npc, out sets)) return new Line { Speaker = npc, Text = "……" };
            int band = chapter <= 2 ? 0 : (chapter <= 4 ? 1 : 2);
            if (Story.AllDone && Story.Ending != 0) band = 2;
            var lines = sets[band];
            return new Line { Speaker = npc, Text = lines[(day + npc.Length) % lines.Length] };
        }

        public static readonly Line[] AfterEnding =
        {
            L("kettle", "嗶！不過殖民地的肚子明天還是會餓的！主廚，明天也要開店喔！"),
            N("感謝遊玩《火星餐館》。\n遊戲會繼續，你可以繼續種田、探勘、經營餐館。"),
        };
    }
}
