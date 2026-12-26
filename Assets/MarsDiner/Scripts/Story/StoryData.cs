using System.Linq;
using System.Collections.Generic;

namespace MarsDiner
{
    /// <summary>一句對話。Speaker = null 是旁白（章節標題、敘述）。</summary>
    public class Line
    {
        public string Speaker, Text;
        public string[] Choices; // 有值＝這句要玩家選擇（選到第幾個寫進 Flags[ChoiceFlag]）
        public string ChoiceFlag;
        public string Shot;   // v0.71：有值＝換一張結局大圖（EndingStage）
        public CardSpec Card; // v0.43：有值＝這句改播過場卡片（章節開頭／結尾、心事件）
    }

    /// <summary>任務目標種類。</summary>
    public enum Goal
    {
        Stat,     // 累計數值從接任務起增加 Target（例如：出餐 10 份）
        MaxStat,  // 歷史最高值達到 Target（例如：最深到 60 公尺）
        Rep,      // 接任務後聲望增加 Target（v0.75 以前是「達到」多少，後來聲望漲得比較快，一接就過）
        Build,    // 蓋好某棟建築（Key = 建築 id）
        Money,    // 資金達到 Target
        Have,     // v0.63：倉庫裡有 Target 個 Key（食材或礦物），回報時交出去
    }

    public class QuestDef
    {
        public string Id, Title, Desc;
        public int Chapter;
        public Goal Goal;
        public string Key = ""; // 聲望任務沒有代號，用空字串（v0.68：以前是 null，任務框會出錯）   // 統計 key 或建築 id
        public int Target;
        public int RewardMoney;
        public Dictionary<string, int> RewardItems; // 食材、礦物或 "seed:xxx"
        public Line[] Intro, Done;
        /// <summary>v0.63：要去哪個潛點（出發選單標「★任務」）。</summary>
        public string Site;
        /// <summary>v0.63 特別夜：這個任務進行中，每晚打烊把營收（或出餐數）記進 Key；開店前播 Night 台詞。</summary>
        public bool NightServed;
        public Line[] Night;
        /// <summary>v0.78 特別夜的玩法：ship 接駁艇一船一船來、candle 手搖發電機、cold 大暖爐、calm 不能讓人生氣、sweet 甜的菜、vip 指定口味。</summary>
        public string Rule;
        public string NightRule
        {
            get
            {
                if (Rule != null) return Rule;
                switch (Key)
                {
                    case "shiftnight": return "ship";
                    case "candle": case "coldnight": return Key == "candle" ? "candle" : "cold";
                    case "calmnight": return "calm";
                    case "sweetnight": return "sweet";
                    case "vip": return "vip";
                }
                return "";
            }
        }
    }

    /// <summary>
    /// 主線劇情：10 章（v0.63 補上第 6～10 章）。玩家是從地球派來的新主廚，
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
            "", "第一章　開墾者報到", "第二章　讓殖民地活下去", "第三章　地底的訊號", "第四章　地球來的評論家", "第五章　火星之心",
            "第六章　新航線", "第七章　晶語族的請求", "第八章　奧林帕斯之火", "第九章　沙暴之年", "第十章　兩顆星球的餐桌",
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
            { "elder", new[] { "晶語族長老", "portrait_elder" } },     // v0.43（暫代圖）
            { "vil_lulu", new[] { "晶語族・露露", "World/Portraits/vil_lulu" } }, // v0.67 村民（暫代圖）
            { "vil_shi", new[] { "晶語族・石伯", "World/Portraits/vil_shi" } },
            { "vil_mimi", new[] { "晶語族・米米", "World/Portraits/vil_mimi" } },
            { "vil_ayin", new[] { "晶語族・阿音", "World/Portraits/vil_ayin" } },
            { "vil_hui", new[] { "晶語族・灰灰", "World/Portraits/vil_hui" } },
            { "vil_guang", new[] { "晶語族・光光", "World/Portraits/vil_guang" } }, // v0.72 村子的小孩（暫代圖）
            { "vil_stone", new[] { "晶語族・小石", "World/Portraits/vil_stone" } },
            { "radio", new[] { "地球電台主持人", "World/Objects/console" } },          // v0.69
            { "council", new[] { "地球議會代表", "World/Objects/big_screen" } },
            { "deleg", new[] { "地球代表團・蘇團長", "World/Portraits/deleg" } },     // v0.71（暫代圖）
            { "settler", new[] { "新移民", "cust_settler" } },
            { "survey", new[] { "勘測隊長", "cust_astro" } },                         // v0.75
            { "trader", new[] { "流浪商船船長", "World/Objects/trader_ship" } },
            { "victor", new[] { "Nova Dine 維克多", "portrait_victor" } }, // v0.43（暫代圖）
        };

        static Line L(string sp, string text) { return new Line { Speaker = sp, Text = text }; }
        static Line N(string text) { return new Line { Speaker = null, Text = text }; }
        static Dictionary<string, int> R(params object[] kv)
        {
            var d = new Dictionary<string, int>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = (int)kv[i + 1];
            return d;
        }

        /// <summary>新遊戲第一天早上的開場（v0.36：你是第一個登陸的開墾者）。</summary>
        public static readonly Line[] Opening =
        {
            N("西元 2189 年，火星・赤岩平原。\n地球的「火星移民計畫」要在這裡建立第一個殖民地。"),
            N("你是第一個登陸的人——開墾者，兼殖民地未來的主廚。"),
            L("kettle", "嗶嗶！著陸艙系統正常！我是廚房機器人小鍋，這趟任務的副駕駛兼二廚！"),
            L("kettle", "計畫是這樣的：我們先把基地蓋起來，移民船看到有餐館、有宿舍，才會把人送過來。"),
            L("kettle", "第一步：蓋一間餐館！殖民地中間那個鷹架就是餐館的建地，走過去按 " + Ui.Key("E") + " 就能建造。"),
            L("kettle", "蓋房子要錢和鐵礦。出南門搭接駁探測車到地底氣閘，穿太空衣下去挖——灰色斑點的方塊就是鐵礦！"),
            L("kettle", "還有，軌道站的勘測隊每天晚上會下來補給。餐館一開，他們就是我們的第一批客人！"),
            L("kettle", "要做的事會寫在右上角的「目前任務」，頭上有「!」的人有事找你，走過去按 " + Ui.Key("E") + " 說話。出發吧，主廚！"),
            N("……著陸艙的感測器，每 7.3 秒記到一次極小的震動。"), // v0.43 伏筆
            L("kettle", "嗶？大概是降落的時候撞歪了吧。小鍋晚點再校正！"),
        };

        public static readonly QuestDef[] Quests =
        {
            // ================================================================ 第一章　開墾者報到
            new QuestDef
            {
                Id = "c1_diner", Chapter = 1, Title = "第一間餐館", Desc = "在殖民地中間的建地蓋好「火星餐館」",
                Goal = Goal.Build, Key = "diner", RewardMoney = 40, RewardItems = R("seed:wheat", 4),
                Intro = new[] { L("kettle", "餐館要 $40 和鐵礦 ×3。錢不夠就先去地底挖礦，把用不到的礦拿來賣！") },
                Done = new[] { N("火星上的第一間餐館，亮起了燈。"), L("kettle", "嗶嗶！有爐子、有冷藏庫！小鍋終於可以開始煮了！") },
            },
            new QuestDef
            {
                Id = "c1_serve", Chapter = 1, Title = "開幕夜", Desc = "開幕夜：出餐給軌道站勘測隊等 8 位客人",
                Goal = Goal.Stat, Key = "served", Target = 8, RewardMoney = 60,
                Intro = new[] { L("kettle", "今晚開始營業！客人是軌道站的勘測隊員，他們吃了好幾個月的太空糧，一定很想吃熱的！") },
                Done = new[] { L("kettle", "勘測隊說要把「火星有好吃的餐館」寫進報告裡！移民船那邊應該會聽到喔！") },
                Night = new[] { N("【開幕夜】軌道站的勘測隊員搭著接駁艇降落，排在餐館門口。"), L("kettle", "嗶！第一位客人！點一下客人就會自動煮好送上，出餐 8 份就成功了！") },
            },
            // v0.75 第 1 章加長：開幕夜之後
            new QuestDef
            {
                Id = "c1_dishes", Chapter = 1, Title = "用沙子洗碗", Desc = "在餐館門口的洗碗沙盆，把 3 個盤子磨乾淨",
                Goal = Goal.Stat, Key = "wash", Target = 3, RewardMoney = 40,
                Intro = new[]
                {
                    L("kettle", "嗶嗶！開幕大成功！昨天八位客人，留下了……二十七個盤子。"),
                    L("kettle", "可是火星的水很貴，不能拿來洗碗。小鍋查到了！沙漠裡的人，會用細沙把盤子磨乾淨。"),
                    L("kettle", "我們外面剛好有很多沙子！二十四個小鍋磨好了，剩下三個最難的，交給主廚！"),
                },
                Done = new[]
                {
                    L("kettle", "亮晶晶！看得到小鍋的臉！"),
                    N("你把最後一個盤子翻過來。背面有人刻了兩個很小的字：「好吃」。"),
                    L("kettle", "……嗶。這個盤子不要賣，也不要弄丟。小鍋幫它留一個位子。"),
                },
            },
            // v0.69：地表尋物（荒地、沙地），伏筆接開場的 7.3 秒震動
            new QuestDef
            {
                Id = "c1_signal", Chapter = 1, Title = "先驅者七號", Desc = "在圍牆外的荒地和沙地，找到 4 個探測器零件",
                Goal = Goal.Stat, Key = "probe", Target = 4, RewardMoney = 80, RewardItems = R("iron", 4, "copper", 3),
                Intro = new[]
                {
                    L("kettle", "嗶……主廚，著陸艙一直收到一個很弱的訊號。不是地球的，也不是軌道站的。"),
                    L("kettle", "訊號是從圍牆外面傳來的。小鍋把接收器裝在主廚的頭盔上了：越靠近，畫面上的格數就越多！"),
                },
                Done = new[]
                {
                    L("kettle", "拼起來了……是「先驅者七號」！四十年前送來火星的探測器。資料庫說，它落地三天就失聯了。"),
                    N("黑盒子裡只有一段很長的錄音。每 7.3 秒，咚的一聲。它一直錄到沒電為止。"),
                    L("kettle", "……小鍋把它放在餐館的窗邊好不好？它在外面待太久了。"),
                },
            },
            new QuestDef
            {
                Id = "c1_farm", Chapter = 1, Title = "自己的食材自己種", Desc = "在東門外的建地蓋好「溫室農場」",
                Goal = Goal.Build, Key = "farm", RewardMoney = 50, RewardItems = R("seed:potato", 4),
                Intro = new[] { L("kettle", "光靠地底的食材不夠！東門外有一片可以蓋溫室的空地，蓋起來就能種菜了。") },
                Done = new[] { N("巨大的玻璃圓頂立起來了，裡面是一整片青草地和小池塘。"), L("kettle", "哇……火星上居然有草地！主廚，用鋤頭翻土、播種、澆水吧！星麥 2 天就會熟，池塘邊可以裝水！") },
            },
            new QuestDef
            {
                Id = "c1_supply", Chapter = 1, Title = "補給站", Desc = "在南邊倉庫區蓋好「補給站」",
                Goal = Goal.Build, Key = "supply", RewardMoney = 60, RewardItems = R("copper", 2),
                Intro = new[] { L("kettle", "要升級太空衣和氧氣罐，得先有個補給站。南邊倉庫區有一塊建地。") },
                Done = new[] { L("kettle", "補給站開張！以後升級裝備、買火把、賣礦物，都到這裡來！") },
            },
            new QuestDef
            {
                Id = "c1_gear", Chapter = 1, Title = "比昨天厲害一點", Desc = "在補給站升級一件裝備（氧氣罐、雷射、太空衣或背包）",
                Goal = Goal.MaxStat, Key = "gear", Target = 1, RewardMoney = 80, RewardItems = R("iron", 3),
                Intro = new[]
                {
                    L("kettle", "補給站的第一位客人，一定要是主廚！小鍋連收銀機的聲音都練好了！"),
                    L("kettle", "帶回來的礦可以升級裝備。氧氣罐，可以待久一點。背包，可以裝多一點。雷射和太空衣，可以走深一點。"),
                    L("kettle", "選一個今天最想要的，升一級就好！"),
                },
                Done = new[]
                {
                    L("kettle", "叮！謝謝惠顧！……嗶，小鍋練了好久。"),
                    N("小鍋在牆上畫了一條線，寫上今天的日期：「主廚，比昨天厲害一點」。"),
                    L("kettle", "以後每次升級，小鍋都會畫一條。牆很高，不用擔心！"),
                },
            },
            new QuestDef
            {
                Id = "c1_lamp", Chapter = 1, Title = "晚了七分鐘", Desc = "探勘的時候，在地底插 8 支火把",
                Goal = Goal.Stat, Key = "torch_placed", Target = 8, RewardMoney = 60, RewardItems = R("iron", 4),
                Intro = new[]
                {
                    L("kettle", "主廚昨天從地底回來，比平常晚了七分鐘。"),
                    L("kettle", "小鍋沒有擔心。小鍋只是把湯熱了四次。"),
                    L("kettle", "……今天邊走邊插火把好不好？插 8 支。回頭的時候，跟著火光走，就不會迷路了。"),
                },
                Done = new[]
                {
                    L("kettle", "今天早了兩分鐘！湯只熱了一次！"),
                    N("你的碗旁邊，多了一支沒點的火把。小鍋在上面綁了一條圍裙的帶子。"),
                    L("kettle", "這支是備用的。以後每天都有一支。"),
                },
            },
            new QuestDef
            {
                Id = "c1_crates", Chapter = 1, Title = "散落的行李", Desc = "把基地裡散落的 8 個行李箱，搬到餐館門口",
                Goal = Goal.Stat, Key = "crate", Target = 8, RewardMoney = 60, RewardItems = R("seed:wheat", 6),
                Intro = new[]
                {
                    L("kettle", "溫室有了！可是種子只有幾包。其他的，都在行李箱裡面。行李箱在……啊。"),
                    L("kettle", "降落的時候，貨艙的門沒有關好。八個箱子，現在散在基地的每一個地方。小鍋一直不敢說。"),
                    L("kettle", "火星的重力很小，主廚可以把箱子疊起來一次搬！可是疊得越高越會晃，轉彎太快就會掉喔！"),
                },
                Done = new[]
                {
                    L("kettle", "八個都到齊了！種子、桌布、三包調味料……還有這個小鐵盒，是主廚的嗎？"),
                    N("你沒有看過這個盒子。打開來，裡面是一顆向日葵的種子，還有一張紙條：「幫我種在那邊。」"),
                    N("那是你出發那天，家裡的人偷偷放進去的。"),
                    L("kettle", "嗶。……我們先把菜種好。這一顆，要找最好的位子。"),
                },
            },
            new QuestDef
            {
                Id = "c1_flower", Chapter = 1, Title = "不能吃的那一顆", Desc = "選一個地方，把向日葵的種子種下去",
                Goal = Goal.Stat, Key = "flower", Target = 1, RewardMoney = 50, RewardItems = R("seed:potato", 4),
                Intro = new[]
                {
                    L("kettle", "菜要兩天才會長大。先來種小鐵盒裡的那一顆吧！資料庫說，葵花籽炒過之後非常……"),
                    N("你把盒子蓋起來。"),
                    L("kettle", "嗶！開玩笑的！小鍋找了三個曬得到太陽的地方，主廚選一個。選好了，就不能搬家了喔。"),
                },
                Done = new[]
                {
                    L("kettle", "外面沒有空氣，所以小鍋把最大的玻璃碗倒過來，蓋在上面！裡面剛好有一小團空氣！"),
                    N("碗的側面還貼著價錢的標籤。你沒有把它撕掉。"),
                    L("kettle", "小鍋每天都會去看它。它長高一公分，小鍋就跟主廚報告一公分！"),
                },
            },
            new QuestDef
            {
                Id = "c1_net", Chapter = 1, Title = "有一點焦", Desc = "在地底按 Q 丟電擊網，活捉 2 隻生物",
                Goal = Goal.Stat, Key = "netted", Target = 2, RewardMoney = 60, RewardItems = R("iron", 3),
                Intro = new[]
                {
                    L("kettle", "嗶！勘測隊長寄來一張評分表。馬鈴薯泥，「很好」。小鍋請大家試吃的甲殼肉……「有一點焦」。"),
                    L("kettle", "那是雷射打的！當然會焦！主廚，今天改用電擊網，在地底按 " + Ui.Key("Q") + " 就會朝滑鼠的方向丟出去！"),
                    L("kettle", "活捉的肉是極品，一點都不會焦！抓兩隻回來，讓他改分數！"),
                },
                Done = new[]
                {
                    L("kettle", "主廚快看！隊長把「有一點焦」劃掉了！"),
                    N("旁邊補了一個字：「哇。」"),
                    L("kettle", "小鍋查了字典。「哇」的意思是，請繼續。"),
                },
            },
            new QuestDef
            {
                Id = "c1_harvest", Chapter = 1, Title = "第一次收成", Desc = "在溫室農場收成作物 8 個",
                Goal = Goal.Stat, Key = "harvested", Target = 8, RewardMoney = 30, RewardItems = R("seed:potato", 4),
                Intro = new[] { L("kettle", "主廚！溫室裡的菜，小鍋今天數了三遍，應該快熟了！收成 8 個，就夠大家吃一頓了！") },
                Done = new[] { L("kettle", "長出來了！這是火星上第一株人類種出來的作物耶！") },
            },
            new QuestDef
            {
                Id = "c1_menu", Chapter = 1, Title = "第一份菜單", Desc = "一個晚上端出 4 種不同的菜（馬鈴薯泥也算）",
                Goal = Goal.MaxStat, Key = "menu_kinds", Target = 4, RewardMoney = 100, RewardItems = R("seed:wheat", 4),
                Intro = new[]
                {
                    L("kettle", "勘測隊昨天留言：「餐館很棒，可是每天都是馬鈴薯泥。」……小鍋受到了打擊。"),
                    L("kettle", "現在有自己種的菜，也有地底的食材了！今晚端出 4 種不同的菜給他們看！備菜的時候，每種都排個幾份就對了。"),
                },
                Done = new[] { L("kettle", "勘測隊長把我們的菜單拍下來，貼在軌道站的牆上了！嗶嗶！是貼在牆上喔！") },
            },
            new QuestDef
            {
                Id = "c1_seats", Chapter = 1, Title = "糊掉的訂位表", Desc = "照客人說過的話，把 3 桌的座位排好",
                Goal = Goal.Stat, Key = "seats", Target = 3, RewardMoney = 80,
                Intro = new[]
                {
                    L("kettle", "主廚！我們有人訂位了！第一次！三桌！"),
                    L("kettle", "小鍋太高興，把訂位表放在窗邊看了一整晚。然後……沙子把名字都磨掉了。"),
                    L("kettle", "小鍋只記得大家說過的話。主廚幫小鍋想一想，誰要坐哪裡？"),
                },
                Done = new[]
                {
                    L("kettle", "全部排好了！小鍋重抄了一份，這次收在抽屜裡！"),
                    L("kettle", "多出來的那張椅子，小鍋每天都會擦。……空著也沒關係。"),
                },
            },
            new QuestDef
            {
                Id = "c1_shift", Chapter = 1, Title = "換班日", Desc = "軌道站換班日：客人一船一船來，一晚出餐 14 份",
                Goal = Goal.MaxStat, Key = "shiftnight", Target = 14, NightServed = true, RewardMoney = 160, RewardItems = R("copper", 4),
                Intro = new[]
                {
                    L("kettle", "主廚！緊急狀況！今天是軌道站的換班日！下班的和上班的，都要先來吃飯！"),
                    L("kettle", "接駁艇一次載五個人，會來四趟。五個人一起坐下、一起肚子餓！"),
                    L("kettle", "所以，趁兩船中間的空檔，先把菜煮好放在出餐台上！那是小鍋的必勝法！"),
                },
                Night = new[] { N("【換班日】接駁艇在餐館前面排隊降落，沙子被吹得到處都是。"), L("kettle", "客人一船五個人！還沒到的時候，先在下面的廚房把菜煮好放著！今晚出餐 14 份！") },
                Done = new[]
                {
                    L("kettle", "四船都吃飽了！嗶！……咦？主廚，最後一艘，沒有開走耶。"),
                    N("五個要去上夜班的人，還坐在靠窗的位子，看著外面自己的接駁艇。"),
                    N("隊長說：「五分鐘。再坐五分鐘就好。」你又幫他們倒了一輪熱茶。"),
                },
            },
            new QuestDef
            {
                Id = "c1_beep", Chapter = 1, Title = "小鍋的開機聲", Desc = "到著陸艙外面的檢查器，照順序按燈，找回 3 段聲音",
                Goal = Goal.Stat, Key = "beep", Target = 3, RewardMoney = 80, RewardItems = R("copper", 2),
                Intro = new[]
                {
                    L("kettle", "嗶、嗶嗶？……嗶？不對。主廚，小鍋的開機聲亂掉了。"),
                    L("kettle", "自從聽了先驅者七號的錄音，小鍋腦袋裡就一直有「咚」的聲音，把其他聲音都擠出去了。"),
                    L("kettle", "著陸艙外面有一台檢查器。它閃哪一顆燈，主廚就照順序按哪一顆。拜託了……嗶？"),
                },
                Done = new[]
                {
                    L("kettle", "嗶嗶嗶！全部都回來了！「咚」也還在，不過它坐在最旁邊，很乖。"),
                    N("那天傍晚，你從外面走回餐館。門一開，就聽到了三聲。"),
                    L("kettle", "嗶嗶嗶！……主廚回來了！"),
                },
            },
            // v0.69：第一場沙塵暴 → 修太陽能板 → 燭光之夜
            new QuestDef
            {
                Id = "c1_panels", Chapter = 1, Title = "第一場沙塵暴", Desc = "清掉沙子，修好殖民地裡的 4 塊太陽能板",
                Goal = Goal.Stat, Key = "panel", Target = 4, RewardMoney = 60, RewardItems = R("copper", 2),
                Intro = new[]
                {
                    N("昨天半夜，風聲把你吵醒過一次。整座基地的燈閃了兩下，然後全部熄滅。"),
                    L("kettle", "嗶……嗶……備用電力，剩 12%……沙塵暴把太陽能板蓋住了，線路也斷了……"),
                    L("kettle", "小鍋把壞掉的位置標在地圖上了。清掉沙子、接好線路，拜託了，主廚……"),
                },
                Done = new[]
                {
                    L("kettle", "嗶嗶！四塊都亮了！小鍋活過來了！"),
                    L("kettle", "……可是電池已經空了。要曬一整天太陽才充得滿。"),
                },
            },
            new QuestDef
            {
                Id = "c1_blackout", Chapter = 1, Title = "燭光之夜", Desc = "停電的晚上照常營業：一晚出餐 8 份",
                Goal = Goal.MaxStat, Key = "candle", Target = 8, NightServed = true, RewardMoney = 150, RewardItems = R("copper", 3),
                Intro = new[]
                {
                    L("kettle", "所以今天晚上，餐館沒有電。可是勘測隊已經訂位了……"),
                    L("kettle", "小鍋找到一箱蠟燭，還有一台手搖發電機！發電機每隔一陣子就會熄火，爐子也會跟著停，要趕快把它搖起來！"),
                },
                Night = new[] { N("【燭光之夜】餐館沒有電。你在每張桌上點了一支蠟燭。"), L("kettle", "發電機熄火的時候，連按 " + Ui.Key("E") + "（或一直點畫面中間的按鈕）把它搖起來！今晚出餐 8 份！") },
                Done = new[]
                {
                    N("那天晚上，沒有一個人提早離開。大家圍著燭光，把碗裡的湯喝得一滴不剩。"),
                    L("kettle", "勘測隊長說，這是他來火星以後，吃過最像家的一頓飯。……嗶。小鍋把這句話存進最重要的資料夾了。"),
                },
            },
            new QuestDef
            {
                Id = "c1_sunrise", Chapter = 1, Title = "藍色的日出", Desc = "跟小鍋一起走到南邊沙地，看一次日出",
                Goal = Goal.Stat, Key = "sunrise", Target = 1, RewardMoney = 60,
                Intro = new[]
                {
                    N("停電過後的早上，天還沒亮，就有人在敲你的門。"),
                    L("kettle", "主廚，主廚。昨天晚上太暗了，小鍋睡不著，就一直看窗戶。然後，小鍋發現了一件事。"),
                    L("kettle", "現在說就不好玩了！南邊的沙地有一個好位子。走快一點，還來得及！"),
                },
                Done = new[]
                {
                    L("kettle", "小鍋把那個藍色存起來了。檔名叫做「早安」。"),
                    L("kettle", "以後很暗的時候，小鍋就打開來看一下。"),
                },
            },
            new QuestDef
            {
                Id = "c1_wall", Chapter = 1, Title = "會吹口哨的牆", Desc = "補好 4 棟建築牆上漏氣的洞",
                Goal = Goal.Stat, Key = "wall", Target = 4, RewardMoney = 90, RewardItems = R("copper", 3),
                Intro = new[]
                {
                    L("kettle", "主廚，你有沒有聽到？牆壁在吹口哨。昨天沒有，今天有。"),
                    L("kettle", "是沙塵暴！它把小石頭打進牆裡，打出洞來了！空氣從洞裡跑出去，就會咻咻叫！"),
                    L("kettle", "一共四個洞，每一個音都不一樣。……很好聽。可是空氣要錢，還是補起來吧。"),
                },
                Done = new[]
                {
                    N("最後一個洞補好以後，基地安靜了下來。安靜得有點太安靜。"),
                    L("kettle", "嗶。咻。噓。呼。……小鍋把四個音都學起來了。這樣主廚想聽的時候，小鍋就可以吹給你聽。"),
                },
            },
            new QuestDef
            {
                Id = "c1_mine", Chapter = 1, Title = "宿舍的材料", Desc = "從地底帶回鐵礦 15 個",
                Goal = Goal.Stat, Key = "got_iron", Target = 15, RewardMoney = 40, RewardItems = R("copper", 2),
                Intro = new[] { L("kettle", "移民船的人需要地方住。兩間宿舍要很多鐵，先去地底多挖一點吧！") },
                Done = new[] { L("kettle", "鐵礦夠了！再加上這兩個銅，宿舍的骨架就有著落了。") },
            },
            new QuestDef
            {
                Id = "c1_core", Chapter = 1, Title = "地基下面", Desc = "在紅土層（10～28 公尺）鑽 3 根岩心",
                Goal = Goal.Stat, Key = "got_q_core", Target = 3, RewardMoney = 90, RewardItems = R("copper", 3),
                Intro = new[]
                {
                    L("kettle", "材料有了！不過蓋宿舍之前，要先看地基。房子下面如果是空的，大家睡到一半就會掉下去！"),
                    L("kettle", "主廚帶岩心鑽下去，在紅土層鑽三個洞，看看底下硬不硬。"),
                    L("kettle", "鑽頭會越鑽越燙。燙了就放開，等它涼一點再鑽。跟煎蛋一樣，火不可以一直開著！"),
                },
                Done = new[]
                {
                    L("kettle", "嗶……三根岩心，三根中間都是空的。"),
                    N("你把岩心拿起來，對著燈看。洞的邊緣很光滑，像是有什麼東西，來來回回磨過很多次。"),
                    L("kettle", "主廚。這個洞，跟小鍋一樣寬。"),
                },
            },
            new QuestDef
            {
                Id = "c1_worm", Chapter = 1, Title = "地底的震動", Desc = "打倒紅土層（15～30 公尺）的沙蟲幼體",
                Goal = Goal.Stat, Key = "boss_sandworm", Target = 1, RewardMoney = 120, RewardItems = R("iron", 4),
                Intro = new[]
                {
                    L("kettle", "嗶……主廚，小鍋的感測器一直在跳。地底有很大的東西在動，就在紅土層下半段。"),
                    L("kettle", "宿舍的地基要打在那附近。牠會鑽進土裡，從腳下冒出來——地面在震動的時候趕快走開！"),
                },
                Done = new[]
                {
                    L("kettle", "震動停了！主廚好厲害！……嗶，小鍋量了一下牠的肚子。跟岩心上的洞，剛好一樣寬。"),
                    L("kettle", "原來那些洞，都是牠鑽出來的！小鍋用碎石頭把洞填滿了，敲起來是實心的。現在可以放心蓋宿舍了！"),
                },
            },
            new QuestDef
            {
                Id = "c1_blast", Chapter = 1, Title = "三、二、一", Desc = "在紅土層（10～28 公尺）炸開 3 塊擋住地基的大岩石",
                Goal = Goal.Stat, Key = "got_q_bigrock", Target = 3, RewardMoney = 110, RewardItems = R("iron", 5),
                Intro = new[]
                {
                    L("kettle", "沙蟲打架的時候，把三塊大岩石頂上來了，剛好卡在地基下面。用雷射慢慢磨，要磨到明年。"),
                    N("小鍋把一個紅色的箱子，推到你的面前。"),
                    L("kettle", "炸藥！裝上去，按 " + Ui.Key("E") + "，然後跑！三秒！小鍋會在上面跟主廚一起數！"),
                },
                Done = new[]
                {
                    L("kettle", "三個都清掉了！小鍋數到三的時候，整座基地跳了一下！鍋子也跳了一下！"),
                    L("kettle", "……主廚，箱子裡還剩一個。可以放在小鍋這裡嗎？小鍋沒有要做什麼。"),
                    N("你把箱子帶走了。"),
                },
            },
            new QuestDef
            {
                Id = "c1_vein", Chapter = 1, Title = "地底的汗", Desc = "在紅土層（10～28 公尺）的 4 個潮濕的地方，插上標記",
                Goal = Goal.Stat, Key = "got_q_vein", Target = 4, RewardMoney = 110, RewardItems = R("ice", 3),
                Intro = new[]
                {
                    L("kettle", "主廚，你炸開的那塊石頭，後面是濕的。小鍋用手指摸了三次，三次都是濕的。"),
                    L("kettle", "火星的地底，會流汗嗎？"),
                    L("kettle", "二十三個人來了以後，一定需要水。我們先把濕濕的地方記下來！插四根標記就好！"),
                },
                Done = new[]
                {
                    L("kettle", "四根都插好了！小鍋把它們在地圖上連起來……嗶？它們連成一條線耶。"),
                    N("那條線一直往下，指向還沒有人去過的深處。"),
                    L("kettle", "下面，一定有很大、很大的一塊冰。……小鍋先幫它留一個位子。"),
                },
            },
            new QuestDef
            {
                Id = "c1_antenna", Chapter = 1, Title = "跟地球說早安", Desc = "轉動天線，對準 3 個訊號",
                Goal = Goal.Stat, Key = "antenna", Target = 3, RewardMoney = 80, RewardItems = R("copper", 3, "potato", 6),
                Intro = new[]
                {
                    L("kettle", "主廚，我們跟地球說話，一直都是借軌道站的天線。傳字可以，傳照片就不行了。"),
                    L("kettle", "我們自己有一台大天線！可是它從降落那天，就沒有轉過。"),
                    L("kettle", "地球在動，火星也在動。天線要一直追著它轉，追到訊號滿格才算接上！"),
                },
                Done = new[]
                {
                    L("kettle", "接上了！從今天開始，我們自己就能寄照片給地球了！"),
                    L("kettle", "第一封要寄什麼好呢？小鍋想了好久，最後只寫了兩個字：「早安」。"),
                },
            },
            new QuestDef
            {
                Id = "c1_fries", Chapter = 1, Title = "隊長的生日", Desc = "端出 3 份火星薯條",
                Goal = Goal.Stat, Key = "dish_fries", Target = 3, RewardMoney = 120, RewardItems = R("seed:potato", 4),
                Intro = new[]
                {
                    L("kettle", "嗶！機密情報！這幾天是勘測隊長的生日。他跟大家說「不用準備」。"),
                    L("kettle", "小鍋查過了。人類說「不用準備」，就是要準備的意思！"),
                    L("kettle", "阿嵐偷偷告訴小鍋，隊長小時候過生日，都是吃薯條。今晚隊長、阿嵐和老丁都會來。端 3 份薯條出去，一個人都不要漏掉！"),
                },
                Done = new[]
                {
                    N("隊長把最後一根薯條，用餐巾紙包起來，放進太空衣的口袋。"),
                    L("kettle", "小鍋跟他說，廚房裡還有很多。"),
                    L("survey", "我知道。……這根是要帶回去的。"),
                },
            },
            new QuestDef
            {
                Id = "c1_photo", Chapter = 1, Title = "寄給移民船的照片", Desc = "在地底靠近生物按 P，拍 3 張照片",
                Goal = Goal.Stat, Key = "photos", Target = 3, RewardMoney = 120,
                Intro = new[]
                {
                    L("kettle", "主廚……第一艘移民船飛了七個月，前幾天停在軌道站了。船上有二十三個人。"),
                    L("kettle", "可是願意下來的，只有 3 個。其他人看著窗戶說，下面什麼都沒有。"),
                    L("kettle", "才不是什麼都沒有！下次探勘的時候，靠近地底的生物按 " + Ui.Key("P") + " 拍照，我們傳上去給他們看！"),
                },
                Done = new[]
                {
                    L("kettle", "嗶嗶嗶！願意下來的人，變成二十三個了！全部！"),
                    N("其中一封回信上寫著：「原來那裡有會動的東西。那一定也種得活東西。我想去。」"),
                },
            },
            new QuestDef
            {
                Id = "c1_home", Chapter = 1, Title = "像家的地方", Desc = "按 H 買家具，擺出 3 件（家裡、溫室或戶外）",
                Goal = Goal.Stat, Key = "decor_placed", Target = 3, RewardMoney = 200,
                Intro = new[]
                {
                    L("kettle", "二十三個人要搬來這裡住耶。小鍋看了一下我們的著陸艙……嗯。看起來像倉庫。"),
                    L("kettle", "按 " + Ui.Key("H") + " 打開家具目錄！擺幾張椅子、盆栽，拍照給他們看，讓他們知道這裡是可以住的地方！"),
                },
                Done = new[] { N("小鍋把照片的標題取作「歡迎回家」。"), L("kettle", "雖然他們還沒來過，可是小鍋覺得，這樣寫比較好。") },
            },
            new QuestDef
            {
                Id = "c1_pad", Chapter = 1, Title = "移民船要停哪裡", Desc = "到南邊沙地，把 5 顆大石頭推出白線外面",
                Goal = Goal.Stat, Key = "pad", Target = 5, RewardMoney = 90, RewardItems = R("iron", 4),
                Intro = new[]
                {
                    L("kettle", "主廚，小鍋算了一下。移民船比我們的著陸艙大六倍。照現在的路線，它會停在……餐館上面。"),
                    L("kettle", "所以要做一個停機坪！南邊的沙地有一塊平的，只是有五顆大石頭。"),
                    L("kettle", "不用搬，用推的！在這裡，石頭推一下會自己滑一段。把它們推到白線外面就好！"),
                },
                Done = new[]
                {
                    L("kettle", "停機坪好了！小鍋用剩下的白漆，在中間寫了兩個字！"),
                    N("從地上看，只看得到小鍋跑來跑去的腳印。"),
                    N("要從天上看，才看得出來，那兩個字是「歡迎」。"),
                },
            },
            new QuestDef
            {
                Id = "c1_bread", Chapter = 1, Title = "二十三人份的早餐", Desc = "把星麥 18 個交給小鍋",
                Goal = Goal.Have, Key = "wheat", Target = 18, RewardMoney = 150,
                Intro = new[]
                {
                    L("kettle", "二十三個人，坐了七個月的船。主廚猜，他們下船的第一件事是什麼？"),
                    L("kettle", "肚子餓！一定是肚子餓！所以小鍋要先做麵包。星麥 18 個，都交給小鍋！"),
                },
                Done = new[]
                {
                    L("kettle", "麵團做好了！要慢慢等它長大。小鍋幫它取了名字，叫做大麵團。"),
                    L("kettle", "……不可以取名字嗎？為什麼？"),
                    N("你沒有回答。小鍋把一條乾淨的毛巾，輕輕蓋在大麵團上面。"),
                },
            },
            new QuestDef
            {
                Id = "c1_dorms", Chapter = 1, Title = "等待移民船", Desc = "蓋好 2 間宿舍（宿舍 A、宿舍 B）",
                Goal = Goal.Build, Key = "dorm2", RewardMoney = 80,
                Intro = new[] { L("kettle", "宿舍的建地在殖民地東北角。兩間都蓋好，就能通知軌道站，請移民船下來了！") },
                Done = new[]
                {
                    N("你把殖民地的照片傳回地球：一間餐館、一座溫室、一個補給站、兩間宿舍。"),
                    N("天還沒黑，回覆就來了。"),
                    N("「第一艘移民船已經在軌道站待命。預計明天早上抵達赤岩。」"),
                    L("kettle", "嗶嗶嗶嗶！！有人要來了！小鍋要把餐館擦得亮晶晶！"),
                },
            },
            // ================================================================ 第二章　讓殖民地活下去
            new QuestDef
            {
                Id = "c2_command", Chapter = 2, Title = "殖民地的指揮官", Desc = "蓋好「指揮中心」",
                Goal = Goal.Build, Key = "command", RewardMoney = 200,
                Intro = new[]
                {
                    L("lia", "你就是第一個登陸的開墾者？我是莉亞，地球派來的殖民地指揮官。"),
                    L("lia", "一個人蓋出餐館和宿舍……我看了照片還以為是假的。"),
                    L("lia", "地球議會給了我們一年。一年之內殖民地沒辦法自給自足，移民就會停止。"),
                    L("lia", "接下來的移民會越來越多。我需要一間指揮中心來管理大家——能幫我蓋嗎？"),
                },
                Done = new[] { L("lia", "有了指揮中心，我就能跟地球好好談條件了。以後，有事就來這裡找我。") },
            },
            // v0.69：護送
            new QuestDef
            {
                Id = "c2_lost", Chapter = 2, Title = "走散的移民", Desc = "把荒地和沙地裡迷路的 3 位移民帶回餐館門口",
                Goal = Goal.Stat, Key = "escort", Target = 3, RewardMoney = 300,
                Intro = new[]
                {
                    L("lia", "主廚，出事了。剛剛清點人數，少了三個人。"),
                    L("lia", "他們一早說要去看日出，走出圍牆之後就沒回來。太空衣的氧氣，只撐得了一個上午。"),
                    L("lia", "這裡的路，只有你熟。……拜託你，把他們帶回來。"),
                },
                Done = new[]
                {
                    L("lia", "二十三個。一個都不少。"),
                    L("lia", "……謝謝你。我當指揮官的第一個星期，差點就要寫一封我最不想寫的信。"),
                },
            },
            new QuestDef
            {
                Id = "c2_flag", Chapter = 2, Title = "回家的路標", Desc = "在荒地和沙地插好 5 支路標旗",
                Goal = Goal.Stat, Key = "sign", Target = 5, RewardMoney = 120, RewardItems = R("iron", 3),
                Intro = new[]
                {
                    L("lia", "那三個人說，他們不是貪玩。走著走著，前後左右都長得一樣，就不知道家在哪邊了。"),
                    L("lia", "我在倉庫找到五支測量旗。插在荒地和沙地上，看得到一支，就走得回來。"),
                    L("lia", "今天就去吧。氣象站說有一道寒流要來，到時候外面待不住人。"),
                },
                Done = new[]
                {
                    L("lia", "我從指揮中心的窗戶，看得到最近的那一支。"),
                    N("後來，出門的人經過旗子，都會伸手碰一下。沒有人說好，大家就都這樣做了。"),
                },
            },
            new QuestDef
            {
                Id = "c2_thirst", Chapter = 2, Title = "剩三天的水", Desc = "交出冰晶 14 個，讓大家撐過這幾天",
                Goal = Goal.Have, Key = "ice", Target = 14, RewardMoney = 220,
                Intro = new[]
                {
                    L("lia", "水塔的存量剩三天。二十三個人喝水、洗碗、澆菜，用得比我算的快太多了。"),
                    L("lia", "先跟你的冷藏庫借冰晶，14 個，能撐到我們找到真正的水源。"),
                },
                Done = new[]
                {
                    L("lia", "這樣每個人一天有兩公升。……我把自己的那份排在最後面，你不用說出去。"),
                    L("kettle", "嗶。小鍋聽到了。小鍋每天會幫指揮官多留一杯湯。"),
                },
            },
            new QuestDef
            {
                Id = "c2_leak", Chapter = 2, Title = "水塔在漏", Desc = "修好殖民地裡的 4 個漏水點",
                Goal = Goal.Stat, Key = "leakfix", Target = 4, RewardMoney = 120, RewardItems = R("copper", 3),
                Intro = new[]
                {
                    L("kettle", "嗶！主廚！小鍋昨天晚上聽到滴答聲。不是時鐘，我們沒有時鐘！"),
                    L("kettle", "是水塔在漏！寒流把接頭凍裂了，漏了四個地方。一個晚上漏掉的，比大家喝的還多！"),
                },
                Done = new[]
                {
                    L("kettle", "滴答聲停了！……嗶。現在好安靜。小鍋反而睡不著。"),
                },
            },
            new QuestDef
            {
                Id = "c2_ration", Chapter = 2, Title = "省著喝的湯", Desc = "交出火星馬鈴薯 20 個，煮大鍋湯給大家",
                Goal = Goal.Have, Key = "potato", Target = 20, RewardMoney = 150, RewardItems = R("seed:potato", 6),
                Intro = new[]
                {
                    L("kettle", "指揮官說，這幾天水要省著用。洗碗要水，煮麵要水，連泡茶都要水……"),
                    L("kettle", "小鍋算過了！大家分開煮，要三十碗水。用一個大鍋煮給全部的人，只要十二碗！"),
                    L("kettle", "馬鈴薯 20 個！小鍋要煮一鍋，大家一起喝！"),
                },
                Done = new[]
                {
                    N("那天晚上，二十三個人圍著同一個鍋子。湯很淡，沒有人說出來。"),
                    L("kettle", "指揮官又排在最後面。小鍋有準備！小鍋把最大的一塊馬鈴薯，藏在鍋底！"),
                },
            },
            new QuestDef
            {
                Id = "c2_depth", Chapter = 2, Title = "往更深處", Desc = "探勘到地下 60 公尺",
                Goal = Goal.MaxStat, Key = "maxdepth", Target = 60, RewardMoney = 150, RewardItems = R("ice", 4),
                Intro = new[]
                {
                    L("lia", "地球給的一年，我一條一條算過了。最缺的是水，再來是氧氣。"),
                    L("lia", "淺層沒什麼冰，得往深處去。記得升級氧氣罐。"),
                },
                Done = new[] { L("lia", "六十公尺……以前的探勘無人機從沒下去那麼深過。你是主廚還是探險家啊？") },
            },
            new QuestDef
            {
                Id = "c2_sample", Chapter = 2, Title = "哪一層的冰能喝", Desc = "在冰窟層（40～66 公尺）採 4 份冰樣",
                Goal = Goal.Stat, Key = "got_q_icesample", Target = 4, RewardMoney = 150, RewardItems = R("ice", 4),
                Intro = new[]
                {
                    L("lia", "你帶回來的冰，我請軌道站驗過了。有些鹽太多，喝了會更渴。"),
                    L("lia", "可是冰窟層很厚，每一層的冰都不一樣。幫我從上到下採 4 份，深淺都要有。"),
                    L("lia", "地球說可以寄淨水器過來，六個月後到。……我們等不了六個月。"),
                },
                Done = new[]
                {
                    L("lia", "結果出來了。冰窟的下半段有一條冰脈，比地球的礦泉水還乾淨。"),
                    L("lia", "我倒了一小杯，放在桌上看了很久。……有點捨不得喝。"),
                },
            },
            new QuestDef
            {
                Id = "c2_crab", Chapter = 2, Title = "冰窟的守門員", Desc = "打倒冰窟層（50～70 公尺）的冰甲蟹",
                Goal = Goal.Stat, Key = "boss_icecrab", Target = 1, RewardMoney = 300, RewardItems = R("ice", 6),
                Intro = new[]
                {
                    L("lia", "探勘無人機回報，冰窟下半段有一隻大螃蟹，把通往冰脈的路堵住了。"),
                    L("lia", "牠正面有一層冰甲，雷射打不穿。等牠衝過頭、停下來喘氣的時候，從背後打。"),
                },
                Done = new[] { L("lia", "冰脈打通了。製冰廠的水，就從那裡來。……謝謝你，主廚。") },
            },
            new QuestDef
            {
                Id = "c2_pipe", Chapter = 2, Title = "把水接回來", Desc = "接通 3 段水管，把冰脈的水引到水塔",
                Goal = Goal.Stat, Key = "pipe2", Target = 3, RewardMoney = 180, RewardItems = R("copper", 3),
                Intro = new[]
                {
                    L("lia", "冰脈在地底，水塔在地上。中間還差三段水管。"),
                    L("lia", "工程師還沒來，圖紙我只看得懂一半。主廚，你來轉轉看？"),
                },
                Done = new[]
                {
                    N("水管震了三下，安靜下來。過了好一會兒，水塔裡傳出很小聲的「咚」。"),
                    L("lia", "有水聲了。……接下來，就差一間製冰廠。"),
                    L("kettle", "嗶！宿舍那邊還有幾段沒接！那個簡單，小鍋自己來！"),
                },
            },
            new QuestDef
            {
                Id = "c2_icemaker", Chapter = 2, Title = "水是生命", Desc = "蓋好「製冰廠」",
                Goal = Goal.Build, Key = "icemaker", RewardMoney = 200,
                Intro = new[] { L("lia", "製冰廠能把地底冰晶處理成飲用水，順便供應你的廚房。到補給站的「殖民地建設」蓋吧。") },
                Done = new[] { L("kettle", "嗶！冰晶自動送進廚房了！小鍋可以專心煮拉麵了！") },
            },
            new QuestDef
            {
                Id = "c2_heater", Chapter = 2, Title = "冷到睡不著", Desc = "修好殖民地裡的 4 台暖爐",
                Goal = Goal.Stat, Key = "heater", Target = 4, RewardMoney = 180, RewardItems = R("iron", 4),
                Intro = new[]
                {
                    L("town_farmer", "主廚……早。你昨天有睡嗎？"),
                    L("town_farmer", "寒流來了，晚上零下七十幾度。防護罩裡的暖爐壞了四台，大家都擠在宿舍走廊，靠著同一面牆睡。"),
                    L("town_farmer", "我會修水管，可是暖爐……我一拆開，就多出三顆螺絲。可以請你幫忙嗎？"),
                },
                Done = new[]
                {
                    L("town_farmer", "四台都熱了。……我每一台都摸過了，好溫暖。"),
                    L("town_farmer", "今天晚上，沒有人要睡走廊了。"),
                    L("town_farmer", "可是那三顆螺絲……到現在還在我口袋裡。應該……沒關係吧？"),
                },
            },
            new QuestDef
            {
                Id = "c2_coldnight", Chapter = 2, Title = "寒夜熱湯", Desc = "最冷的一晚照常營業：一晚出餐 18 份",
                Goal = Goal.MaxStat, Key = "coldnight", Target = 18, NightServed = true, RewardMoney = 200, RewardItems = R("ice", 6),
                Intro = new[]
                {
                    L("kettle", "嗶……氣象站說，今天晚上會是最冷的一晚。零下九十度。"),
                    L("kettle", "大家來問小鍋，餐館今天會不會開。小鍋說會！小鍋沒有先問主廚，對不起！"),
                    L("kettle", "小鍋把倉庫的大暖爐搬進來了。它有點老，燒一燒會自己熄掉。熄掉的話，爐子也會跟著凍住，要趕快重新點火！"),
                },
                Night = new[] { N("【寒夜熱湯】門口的溫度計凍住了。客人一個接一個，帶著一身的霜進來。"), L("kettle", "暖爐熄火的時候，連按 " + Ui.Key("E") + "（或一直點畫面中間的按鈕）重新點火！今晚出餐 18 份！") },
                Done = new[]
                {
                    N("那天晚上打烊以後，沒有人起身。椅子併成一排，大家就在餐館裡睡著了。"),
                    L("kettle", "嗶。小鍋把風扇調到最小聲。……二十三個人的呼吸，加起來很好聽。"),
                },
            },
            new QuestDef
            {
                Id = "c2_garden", Chapter = 2, Title = "大家的菜園", Desc = "幫小禾收成作物 24 個",
                Goal = Goal.Stat, Key = "harvested", Target = 24, RewardMoney = 260, RewardItems = R("seed:tomato", 6),
                Intro = new[]
                {
                    L("town_farmer", "那個……主廚。現在有水了，對不對？"),
                    L("town_farmer", "我想幫每個人留一小塊菜園。不用很大。有自己種的東西……就比較不會想家。"),
                    L("town_farmer", "可以請你先收成 24 個作物嗎？我把種子留下來，分給大家。"),
                },
                Done = new[]
                {
                    L("town_farmer", "你看，老喬種的是蔥。他說他太太以前每天早上都切蔥，切得全家都是味道。"),
                    L("town_farmer", "……我第一次看到他笑。謝謝你，主廚。"),
                },
            },
            new QuestDef
            {
                Id = "c2_cover", Chapter = 2, Title = "凍壞的菜苗", Desc = "在溫室農場蓋好 6 塊保溫布",
                Goal = Goal.Stat, Key = "cover", Target = 6, RewardMoney = 160, RewardItems = R("seed:wheat", 6),
                Intro = new[]
                {
                    L("town_farmer", "主廚……溫室的玻璃結了一層霜。結在裡面那一邊。"),
                    L("town_farmer", "老喬的蔥，全部趴下來了。他沒有生氣。他只是蹲在那裡，一根一根把它們扶起來。"),
                    L("town_farmer", "我用大家的舊毯子，縫了六塊保溫布。可以陪我去蓋上嗎？"),
                },
                Done = new[]
                {
                    N("隔天一早，小禾跑來敲餐館的門。"),
                    L("town_farmer", "主廚……有一根蔥站起來了。只有一根。"),
                    L("town_farmer", "老喬叫大家都去看。二十幾個人，圍著一根蔥。……主廚，我覺得我們會沒事的。"),
                },
            },
            new QuestDef
            {
                Id = "c2_rep", Chapter = 2, Title = "口碑", Desc = "接任務後，餐館聲望再增加 40",
                Goal = Goal.Rep, Target = 40, RewardMoney = 250,
                Intro = new[] { L("lia", "地球會看殖民地的士氣報告。餐館的聲望，就是最好的士氣指標。") },
                Done = new[] { L("lia", "士氣報告第一次是綠色的。地球那邊，又有人報名移民了。") },
            },
            new QuestDef
            {
                Id = "c2_queue", Chapter = 2, Title = "排到門口的隊伍", Desc = "接任務後累計出餐 60 份",
                Goal = Goal.Stat, Key = "served", Target = 60, RewardMoney = 200, RewardItems = R("copper", 4),
                Intro = new[]
                {
                    L("lia", "你看過你的門口嗎？隊伍昨天排到水塔那邊了。"),
                    L("lia", "寒流還沒過，大家站在外面跺腳，也不肯走。我問他們，為什麼不回去吃配給。"),
                    L("lia", "他們說，排隊的時候有人可以聊天。……主廚，辛苦你了。這六十份，都讓他們吃到熱的。"),
                },
                Done = new[]
                {
                    L("lia", "今天我也去排了一次。前面的人要讓我先，我說不用。"),
                    L("lia", "……他正好講到一半。我想聽完。"),
                },
            },
            new QuestDef
            {
                Id = "c2_race", Chapter = 2, Title = "低重力運動會", Desc = "從廣場的起點出發，時間內跑完 8 面旗子",
                Goal = Goal.Stat, Key = "race", Target = 1, RewardMoney = 350,
                Intro = new[]
                {
                    L("lia", "士氣報告是綠的，可是大家吃完飯還是各走各的。……我在想，辦一場運動會？"),
                    L("kettle", "嗶！小鍋排好路線了！火星的重力只有地球的三分之一多，跑起來像在飛！主廚來當第一個示範的！"),
                },
                Done = new[]
                {
                    N("那天下午，每個人都跑了一圈。小禾跌倒三次，躺在地上笑到爬不起來。"),
                    L("lia", "……我也跑了。成績不公開。"),
                },
            },
            new QuestDef
            {
                Id = "c2_dorm3", Chapter = 2, Title = "第二艘移民船", Desc = "蓋好「宿舍 C」",
                Goal = Goal.Build, Key = "dorm3", RewardMoney = 250,
                Intro = new[] { L("lia", "第二艘移民船上有一位礦工和一台送餐機器人。宿舍不夠住，再蓋一間吧。"), L("lia", "這次要用到鈦礦。冰窟層就有，三十公尺以下，亮亮的那種。雷射要升到 Lv2 才挖得動。") },
                Done = new[] { L("lia", "好，明天早上移民船就會降落。殖民地越來越像一個小鎮了。") },
            },
            new QuestDef
            {
                Id = "c2_deliver", Chapter = 2, Title = "叮咚的第一趟外送", Desc = "帶著叮咚，趁熱送 5 份便當",
                Goal = Goal.Stat, Key = "deliver2", Target = 5, RewardMoney = 180, RewardItems = R("copper", 4),
                Intro = new[]
                {
                    L("town_bot", "叮咚！送餐機器人叮咚，第一天上班！嗶！"),
                    L("town_bot", "今天的任務：五份便當！可是叮咚的地圖是地球的。叮咚剛剛撞到水塔，兩次。"),
                    L("town_bot", "主廚可以走一次給叮咚看嗎？叮咚會跟在後面，把路全部記起來！"),
                },
                Done = new[]
                {
                    L("town_bot", "嗶嗶！路線已儲存！五個人都說了同一句話：「還是熱的。」"),
                    L("town_bot", "叮咚查過了，這句話不是抱怨。叮咚幫它開了一個新的資料夾。"),
                },
            },
            // v0.69：地底救援（布洛克是這艘移民船來的）
            new QuestDef
            {
                Id = "c2_rescue", Chapter = 2, Title = "坑道救援", Desc = "在冰窟層（40～66 公尺）找到 3 位受困的勘測隊員",
                Goal = Goal.Stat, Key = "got_q_scout", Target = 3, RewardMoney = 500, RewardItems = R("titanium", 3),
                Intro = new[]
                {
                    L("town_miner", "……主廚。"),
                    L("town_miner", "軌道站的勘測隊，昨天下去採冰樣。坑道塌了。三個人，在冰窟層。"),
                    L("town_miner", "以前在地球，我等過一次救援。……沒等到。"),
                    L("town_miner", "這次換我們去。求救訊號，我設進你的頭盔了。"),
                },
                Done = new[]
                {
                    L("town_miner", "……三個。都回來了。"),
                    N("布洛克把安全帽拿下來，抱在胸前，向你點了點頭。過了很久才又戴回去。"),
                },
            },
            new QuestDef
            {
                Id = "c2_brace", Chapter = 2, Title = "撐住坑道", Desc = "在冰窟層（40～66 公尺）裝好 4 個支撐架",
                Goal = Goal.Stat, Key = "got_q_brace", Target = 4, RewardMoney = 200, RewardItems = R("iron", 6),
                Intro = new[]
                {
                    L("town_miner", "……主廚。還有一件事。"),
                    L("town_miner", "那條坑道，還在掉石頭。下一次，不一定有人聽得到。"),
                    L("town_miner", "支撐架，四個。我焊的。……裝的時候按住，不要放手。"),
                },
                Done = new[]
                {
                    L("town_miner", "……我下去敲過了。聲音是實的。"),
                    N("布洛克在每一個支撐架上，都刻了一條短短的線。他說，在地球的礦坑，每平安一天就刻一條。"),
                },
            },
            new QuestDef
            {
                Id = "c2_crate", Chapter = 2, Title = "埋住的補給箱", Desc = "在冰窟層（40～66 公尺）挖回 3 個補給箱",
                Goal = Goal.Stat, Key = "got_q_supply", Target = 3, RewardMoney = 200, RewardItems = R("titanium", 2),
                Intro = new[]
                {
                    L("town_miner", "勘測隊的補給箱，塌下來的時候埋住了。三個。"),
                    L("town_miner", "裡面有濾芯的外殼。指揮官說，蓋氧氣工廠用得到。"),
                    L("town_miner", "……埋在石頭裡面。看著訊號，慢慢挖。"),
                },
                Done = new[]
                {
                    L("town_miner", "……三個。外殼都沒有破。"),
                    L("town_miner", "箱子裡還有這個。一張照片，他們三個人的。……我晚點拿去還。"),
                },
            },
            new QuestDef
            {
                Id = "c2_filter", Chapter = 2, Title = "氧氣濾芯", Desc = "交出鈦礦 6 個，做氧氣濾芯",
                Goal = Goal.Have, Key = "titanium", Target = 6, RewardMoney = 180, RewardItems = R("copper", 4),
                Intro = new[]
                {
                    L("lia", "濾芯的外殼有了，裡面還要鈦。六個就好。"),
                    L("lia", "現在的氧氣，是一瓶一瓶從地球運來的。每次有人開門，我都會在心裡扣掉一格。"),
                },
                Done = new[]
                {
                    L("lia", "濾芯裝好了。測試的時候，機器吸了一口氣，又慢慢吐出來。"),
                    L("lia", "我也跟著吸了一口。……好，去蓋工廠吧。"),
                },
            },
            new QuestDef
            {
                Id = "c2_o2", Chapter = 2, Title = "呼吸的權利", Desc = "蓋好「氧氣工廠」",
                Goal = Goal.Build, Key = "o2plant", RewardMoney = 300, RewardItems = R("titanium", 2),
                Intro = new[] { L("lia", "氧氣工廠也要鈦礦，冰窟層越往下越多。蓋好之後，你出艙的氧氣也會多 20 秒。") },
                Done = new[]
                {
                    N("氧氣工廠開始運轉。防護罩裡的空氣，第一次不用靠地球補給的氧氣瓶。"),
                    L("lia", "我們做到了最重要的一步。地球終於願意派工程師和科學家來了。"),
                    L("lia", "不過他們要工作的地方：工程師要工作坊，科學家要實驗室。"),
                },
            },
            new QuestDef
            {
                Id = "c2_council", Chapter = 2, Title = "地球議會的視訊", Desc = "到指揮中心，用大螢幕和地球議會開會",
                Goal = Goal.Stat, Key = "council", Target = 1, RewardMoney = 300,
                Intro = new[]
                {
                    L("lia", "還有一件事。氧氣工廠的消息傳回去以後，議會說要跟我們視訊。三個問題，決定要不要延長移民計畫。"),
                    L("lia", "他們指名要見的不是我，是你。……別緊張，照你想的回答就好。"),
                },
                Done = new[]
                {
                    L("lia", "他們延長了。三年。"),
                    L("lia", "你剛剛的回答，我全部抄下來了。以後寫報告用得到。"),
                },
            },
            new QuestDef
            {
                Id = "c2_letter", Chapter = 2, Title = "寄回地球的信", Desc = "向移民收 5 封要寄回地球的家書",
                Goal = Goal.Stat, Key = "letter", Target = 5, RewardMoney = 150,
                Intro = new[]
                {
                    L("lia", "議會答應的第一件事：下一艘回地球的船，幫我們載信。"),
                    L("lia", "真的信，紙的那種。大家寫了三天，都不好意思拿來給我。"),
                    L("lia", "他們跟你比較熟。幫我去收，五封。……不要偷看喔。"),
                },
                Done = new[]
                {
                    L("lia", "五封。我數了兩次。"),
                    N("莉亞把信放進金屬盒，停了一下，又從抽屜拿出第六封，壓在最下面。"),
                    L("lia", "……你什麼都沒看到。"),
                },
            },
            new QuestDef
            {
                Id = "c2_stock", Chapter = 2, Title = "慶功宴的食材", Desc = "交出紅土番茄 12 個",
                Goal = Goal.Have, Key = "tomato", Target = 12, RewardMoney = 200, RewardItems = R("seed:tomato", 4),
                Intro = new[]
                {
                    L("kettle", "嗶嗶！信寄出去了！氧氣工廠在呼吸！移民計畫延長了！三件事加起來，等於慶功宴！"),
                    L("kettle", "可是慶功宴不能只有馬鈴薯泥。小鍋要做番茄燉鍋，最大鍋的那種！番茄 12 個！"),
                    L("kettle", "小禾說，番茄是大家的菜園裡第一個變紅的。……用這個煮，才算數。"),
                },
                Done = new[]
                {
                    L("kettle", "十二顆！小鍋每一顆都擦過了！"),
                    L("kettle", "有一顆特別小，小鍋捨不得切。小鍋把它放在窗台上，讓它看大家吃飯。"),
                },
            },
            // ================================================================ 第三章　地底的訊號
            new QuestDef
            {
                Id = "c2_party", Chapter = 2, Title = "慶功宴", Desc = "慶功宴之夜：一晚出餐 22 份，歡迎第一批移民",
                Goal = Goal.MaxStat, Key = "party", Target = 22, NightServed = true, RewardMoney = 400, RewardItems = R("seed:tomato", 4),
                Intro = new[]
                {
                    L("lia", "氧氣有了，移民計畫也延長了。從今天起，殖民地可以自己呼吸了。"),
                    L("lia", "我想辦一場慶功宴，歡迎這幾週搬來的大家。餐館包場，一晚出 22 份——主廚，拜託你了。"),
                    L("kettle", "嗶嗶！包場！小鍋要把最大的鍋子拿出來！"),
                },
                Night = new[] { N("【慶功宴之夜】餐館包場，新來的移民擠滿了每一張桌子。"), L("kettle", "嗶！今晚出餐 22 份！客人會來得比較快，食材多備一點！") },
                Done = new[] { L("lia", "……謝謝你，主廚。大家今晚笑得好開心。") },
            },
            new QuestDef
            {
                Id = "c3_workshop", Chapter = 3, Title = "工程師的家", Desc = "蓋好「工作坊」",
                Goal = Goal.Build, Key = "workshop", RewardMoney = 450,
                Intro = new[] { L("lia", "工程師阿德和芮塔下一班船就到。工作坊的建地在殖民地西邊。") },
                Done = new[] { L("lia", "工作坊蓋好了。明天早上，阿德他們就會到。") },
            },
            // v0.73 接管線小遊戲
            new QuestDef
            {
                Id = "c3_pipes", Chapter = 3, Title = "誰接的管線", Desc = "修好殖民地裡 3 處接錯的水管",
                Goal = Goal.Stat, Key = "pipe", Target = 3, RewardMoney = 360, RewardItems = R("copper", 4),
                Intro = new[]
                {
                    L("town_mechanic", "你就是主廚？我是芮塔。阿德負責講話，我負責修東西。"),
                    L("town_mechanic", "我昨天繞了一圈。這裡的水管是誰接的？有一段接進牆壁裡面，就沒有了。"),
                    L("kettle", "嗶……是小鍋接的。小鍋覺得，牆壁也會口渴。"),
                    L("town_mechanic", "……三個地方，我標在地圖上了。把管子轉一轉，讓水從左邊流到右邊就好。"),
                },
                Done = new[]
                {
                    L("town_mechanic", "水壓正常了。宿舍的熱水，以後不用等二十分鐘。"),
                    N("那天晚上，宿舍的燈比平常晚了一個小時才熄。每個人都去洗了熱水澡。"),
                    L("town_mechanic", "……下次要接管子，先叫我。跟那個機器人也說一聲。"),
                },
            },
            new QuestDef
            {
                Id = "c3_lab", Chapter = 3, Title = "科學家的實驗室", Desc = "蓋好「生物實驗室」",
                Goal = Goal.Build, Key = "lab", RewardMoney = 450,
                Intro = new[]
                {
                    L("ade", "喔！你就是那位開墾者主廚？我是工程師阿德！以後裝備升級找我就對了！"),
                    L("ade", "對了，米拉博士要來研究地底的發光微生物，她說實驗室一定要蓋在北邊。"),
                },
                Done = new[] { L("ade", "實驗室的空調我調好了！米拉明天就到。") },
            },
            new QuestDef
            {
                Id = "c3_microbe", Chapter = 3, Title = "發光的謎", Desc = "帶回發光微生物 12 個",
                Goal = Goal.Stat, Key = "got_microbe", Target = 12, RewardMoney = 300,
                Intro = new[]
                {
                    L("mira", "我是生物學家米拉。在地球上，我一直在研究你傳回來的地底影片。"),
                    L("mira", "奇怪的是——它們發光的節奏，每一隻都一樣。像在……同步。"),
                    L("mira", "能幫我多帶一些樣本回來嗎？當然，剩下的你拿去做星光濃湯也沒關係。"),
                },
                Done = new[] { L("mira", "果然！不管從哪裡採到的，閃爍週期都是 7.3 秒。"), L("kettle", "嗶？！跟先驅者七號的錄音一樣！小鍋就說著陸艙的感測器沒有壞！"), L("mira", "……四十年前就有了？這不是巧合。有什麼東西，一直在發出訊號。") },
            },
            // v0.73 顯微鏡、地震儀，接到「訊號的源頭」
            new QuestDef
            {
                Id = "c3_scope", Chapter = 3, Title = "不合群的三隻", Desc = "用米拉的顯微鏡，找出節奏跟別人不一樣的微生物",
                Goal = Goal.Stat, Key = "scope", Target = 3, RewardMoney = 380, RewardItems = R("microbe", 4),
                Intro = new[]
                {
                    L("mira", "7.3 秒。不管從哪裡採到的，都一樣。……可是今天早上，我發現有幾隻不合群。"),
                    L("mira", "牠們閃的時間，跟別人差了一點點。我看得眼睛都花了，可以幫我找出來嗎？"),
                    L("mira", "顯微鏡我搬到實驗室門口了，外面的光線比較好。"),
                },
                Done = new[]
                {
                    L("mira", "我對過標籤了。不合群的這幾隻，全部是你從比較深的地方帶回來的。"),
                    L("mira", "越深的，閃得越早。訊號不是同時到的，是一層一層，從下面傳上來的。"),
                    L("town_scientist", "所以源頭就在下面！我現在就要下去！……好，我會先穿太空衣。"),
                },
            },
            new QuestDef
            {
                Id = "c3_quake", Chapter = 3, Title = "不要動", Desc = "在圍牆外的荒地和沙地，裝好 4 台地震儀",
                Goal = Goal.Stat, Key = "quake", Target = 4, RewardMoney = 420, RewardItems = R("iron", 4),
                Intro = new[]
                {
                    L("mira", "想知道有多深，要用聽的。阿德幫我做了四台地震儀，要裝在外面的荒地和沙地。"),
                    L("ade", "裝好以後，站著不要動！它很敏感，你一走路，它就以為地震了！"),
                    L("mira", "等 7.3 秒就好。剛好一次訊號的時間。"),
                },
                Done = new[]
                {
                    L("mira", "四台都收到了。時間差是……百分之二秒。給我一個晚上，我算得出位置。"),
                    N("第四台地震儀，多錄到了一個聲音。很輕，很規律。那是你的心跳。"),
                },
            },
            new QuestDef
            {
                Id = "c3_beacon", Chapter = 3, Title = "回得來的路", Desc = "在赤岩地底 50 公尺以下，架好一座中繼信標",
                Goal = Goal.MaxStat, Key = "beacondeep", Target = 1, RewardMoney = 380, RewardItems = R("iron", 5, "copper", 3),
                Intro = new[]
                {
                    L("ade", "主廚，米拉在算位置，我先說一件事。你越挖越深，回來的路就越長。"),
                    L("ade", "補給站有賣「中繼信標」。帶下去，走到喜歡的地方按 " + Ui.Key("T") + " 架起來，以後就能從那裡直接出發，還能補氧氣。"),
                    L("ade", "50 公尺以下架一座就好。我請莉亞算你便宜一點……她說不行。"),
                },
                Done = new[]
                {
                    L("ade", "信標亮了！從地表就看得到訊號！"),
                    L("ade", "以後不管你走多遠，那裡都有一盞燈在等你回來。……這句話是芮塔說的。她叫我不可以講出去。"),
                },
            },
            new QuestDef
            {
                Id = "c3_depth", Chapter = 3, Title = "訊號的源頭", Desc = "探勘到地下 130 公尺",
                Goal = Goal.MaxStat, Key = "maxdepth", Target = 130, RewardMoney = 450, RewardItems = R("seed:strawberry", 3),
                Intro = new[] { L("mira", "我用地震儀定位了訊號，源頭在非常深的地方。至少一百三十公尺以下。"), L("ade", "那裡是熔岩層，熱到連雷射都會過熱……先把採礦雷射和太空衣升級吧。") },
                Done = new[] { L("you", "（在一百三十公尺深的地方，岩壁上的紫色結晶隨著同樣的節奏微微發光。）"), L("mira", "稀土結晶也在閃？它們和微生物是同一個系統的一部分！") },
            },
            new QuestDef
            {
                Id = "c3_spore", Chapter = 3, Title = "菌洞的母巢", Desc = "打倒菌洞層（90～110 公尺）的孢子母巢",
                Goal = Goal.Stat, Key = "boss_sporequeen", Target = 1, RewardMoney = 550, RewardItems = R("microbe", 4),
                Intro = new[]
                {
                    L("mira", "訊號附近的孢子蟲越來越多，全都從同一個方向來——菌洞層下半段有一個母巢。"),
                    L("mira", "母巢本身不會動，但會一直孵出孢子蟲。先清掉小的，再集中打它。"),
                },
                Done = new[] { L("mira", "母巢枯萎之後，訊號更清楚了。……它不是在攻擊我們，它是在保護什麼。") },
            },
            // v0.73 會跟著走的孢子寶寶
            new QuestDef
            {
                Id = "c3_baby", Chapter = 3, Title = "母巢守著的東西", Desc = "從菌洞層（74～108 公尺）把 4 隻孢子寶寶帶回氣閘",
                Goal = Goal.Stat, Key = "got_q_spore", Target = 4, RewardMoney = 560, RewardItems = R("microbe", 6),
                Intro = new[]
                {
                    L("mira", "母巢枯萎的地方，有很小、很小的聲音。……主廚，那裡有孢子寶寶。"),
                    L("mira", "牠們只有拳頭大，看到你的燈就會跟過來。把牠們帶回來好嗎？我準備了保溫箱。"),
                    L("mira", "小心不要被撞到。你一受傷，牠們就會嚇得停在原地。"),
                },
                Done = new[]
                {
                    L("mira", "四隻都到了。我放先驅者七號的錄音給牠們聽，牠們馬上就睡著了。"),
                    L("mira", "原來母巢在保護的，就是牠們。……母巢的根還活著。等牠們長大，我們就把牠們送回去。"),
                },
            },
            new QuestDef
            {
                Id = "c3_rare", Chapter = 3, Title = "紫色結晶", Desc = "帶回稀土結晶 5 個",
                Goal = Goal.Stat, Key = "got_rare", Target = 5, RewardMoney = 600,
                Intro = new[] { L("mira", "稀土結晶通常只出現在最深的地層。能帶幾個回來給我分析嗎？") },
                Done = new[] { L("mira", "結晶裡有液態水的通道……還有微生物住在裡面。\n它們不是礦物，它們是某種生物的「骨架」。") },
            },
            new QuestDef
            {
                Id = "c3_refinery", Chapter = 3, Title = "精煉", Desc = "蓋好「礦石精煉廠」",
                Goal = Goal.Build, Key = "refinery", RewardMoney = 450,
                Intro = new[] { L("ade", "要分析結晶得先有精煉設備。精煉廠蓋好，礦物也能賣更好的價錢！") },
                Done = new[]
                {
                    L("lia", "米拉的報告我看了。這件事先別讓地球知道。"),
                    L("lia", "因為……地球要派人來了。一位美食評論家，兼任議會的視察員。"),
                },
            },
            new QuestDef
            {
                Id = "c3_ear", Chapter = 3, Title = "把耳朵貼在石頭上", Desc = "在菌洞層（74～108 公尺）的 4 個地方，站著不動，聽岩層的聲音",
                Goal = Goal.Stat, Key = "got_q_ear", Target = 4, RewardMoney = 540, RewardItems = R("copper", 6),
                Intro = new[]
                {
                    L("town_miner", "……主廚。精煉廠，要挖新的坑道。"),
                    L("town_miner", "挖之前，要先聽。石頭要塌之前，會說話。很小聲。"),
                    L("town_miner", "儀器聽不到。要用耳朵，貼上去。不要動，不要開雷射。……四個地方。你幫我聽。"),
                },
                Done = new[]
                {
                    L("town_miner", "……第二個地方，不能挖。其他的，可以。"),
                    L("town_miner", "地球的時候，我聽到了。我跟他們說了。……他們說，機器說沒事。"),
                    N("布洛克把手放在岩壁上，拍了兩下，像在拍一個人的肩膀。"),
                    L("town_miner", "這次，有人聽。……謝謝。"),
                },
            },
            new QuestDef
            {
                Id = "c3_ramen", Chapter = 3, Title = "最後一班的晚餐", Desc = "出餐「冰晶拉麵」14 份給晚班的礦工",
                Goal = Goal.Stat, Key = "dish_ramen", Target = 14, RewardMoney = 520, RewardItems = R("meat", 4),
                Intro = new[]
                {
                    L("town_miner", "……主廚。精煉廠開工以後，礦工分三班。最後一班，半夜才下班。"),
                    L("town_miner", "他們沒有說。可是我看到了。他們的晚餐，是冷的能量棒。"),
                    L("town_miner", "拉麵。熱的。十四碗。……可以嗎？"),
                },
                Done = new[]
                {
                    L("town_miner", "最後一班的人，今天沒有直接回宿舍。"),
                    N("他們坐成一排，吃麵的聲音很大。布洛克把自己碗裡的菇，一片一片夾給年紀最小的那個。"),
                    L("town_miner", "……他太瘦了。"),
                },
            },
            // v0.73 咕嚕的家人來吃飯之前的伏筆
            new QuestDef
            {
                Id = "c3_trail", Chapter = 3, Title = "發光的腳印", Desc = "跟著發光的腳印走，看它走到哪裡",
                Goal = Goal.Stat, Key = "print", Target = 8, RewardMoney = 480, RewardItems = R("fungus", 5),
                Intro = new[]
                {
                    L("kettle", "嗶……主廚，冷藏庫少了三顆馬鈴薯。不是沙鼠，沙鼠會掉毛。這個會留下……亮亮的腳印。"),
                    L("kettle", "腳印從餐館旁邊，一直走到圍牆外面。小鍋不敢跟，外面的風好大。……主廚敢嗎？"),
                    L("kettle", "腳印很淡，要走近才看得到喔！"),
                },
                Done = new[]
                {
                    L("kettle", "三顆馬鈴薯都沒有被吃掉？還多了一顆石頭？……嗶。小偷會付錢嗎？"),
                    L("kettle", "石頭摸起來溫溫的。小鍋把它放在收銀機旁邊了。……咕嚕看到它，打翻了一整杯水。"),
                },
            },
            // ================================================================ 第四章　地球來的評論家
            new QuestDef
            {
                Id = "c3_dinner", Chapter = 3, Title = "咕嚕的家人", Desc = "咕嚕的家人來吃飯：一晚出餐 32 份",
                Goal = Goal.MaxStat, Key = "crystaldinner", Target = 32, NightServed = true, RewardMoney = 750, RewardItems = R("fungus", 4),
                Intro = new[]
                {
                    L("kettle", "嗶……主廚，咕嚕今天怪怪的。他訂了一整排的位子，說要帶「從很遠的地方來的家人」來吃飯。"),
                    L("kettle", "他還說，一定要一晚出 32 份，家人才吃得飽。……咕嚕的家到底在哪裡呀？"),
                },
                Night = new[] { N("【咕嚕的家人】一群裹著斗篷、身上微微發光的客人，跟在咕嚕後面走進餐館。"), L("kettle", "嗶？他們的手……在發光？先不管了，今晚出餐 32 份！") },
                Done = new[]
                {
                    L("kettle", "咕嚕的家人都吃得好開心！……可是打烊之後，咕嚕一直坐在角落不說話。"),
                    N("咕嚕把手放在桌上。他的手心，透出淡淡的光。"),
                    L("town_alien", "主廚……咕嚕有一件事，一直沒說。"),
                    L("town_alien", "我不是從星星來的。我的家，在菌洞層那邊的地底。我們叫自己「晶語族」。"),
                    L("town_alien", "以前騙大家，是怕嚇到你們。可是主廚的菜……讓我覺得可以說實話了。"),
                },
            },
            // ---- v0.67 晶語族村落
            new QuestDef
            {
                Id = "c3_village", Chapter = 3, Title = "地底的村子", Desc = "在菌洞層（104 公尺）找到發光的石門，走進晶語族的村子",
                Goal = Goal.MaxStat, Key = "village_visit", Target = 1, RewardMoney = 0, RewardItems = R("microbe", 3),
                Intro = new[]
                {
                    L("kettle", "嗶？！地底下有村子？！小鍋的地圖上什麼都沒有啊！"),
                    L("town_alien", "主廚，你願意來我家看看嗎？……村子最近很暗。長老說，井一口一口在熄。也許你有辦法。"),
                    L("town_alien", "菌洞層 104 公尺，有一扇發光的石門。這塊結晶給你，下去之後，它會指路。"),
                },
                Done = new[]
                {
                    L("elder", "……地表的人。你的手，有火的味道。還有，湯的味道。"),
                    L("elder", "咕嚕說，你給他吃了一碗熱的東西，沒有問他是誰。所以，村子的門為你開。"),
                    L("town_alien", "長老，主廚很厲害的！他連守護巨獸都不怕……大概不怕。"),
                },
            },
            new QuestDef
            {
                Id = "c3_wells", Chapter = 3, Title = "三口光井", Desc = "用發光微生物點亮村子的三口光井（每口 3 個）",
                Goal = Goal.MaxStat, Key = "wells", Target = 3, RewardMoney = 0, RewardItems = R("titanium", 4, "gold", 2),
                Intro = new[]
                {
                    L("elder", "村子靠三口光井照亮。井裡養著會發光的小東西。它們少了，井就黑了。"),
                    L("elder", "一口井，三個。菌洞層裡，發綠光的就是。……我老了，挖不動了。"),
                    L("town_alien", "不夠的話，也可以跟露露的交換攤換！還有，我會挖一條密道通到荒地，明天早上主廚就能走路過來！"),
                },
                Done = new[]
                {
                    L("elder", "……亮了。三口，都亮了。"),
                    N("孩子們追著自己的影子跑。有人摸著牆上的刻字，摸了很久。"),
                    L("elder", "上一次這麼亮，咕嚕還不會走路。"),
                },
            },
            // v0.73 敲音石；最後一段的空白接到第 10 章「祖先的湯」
            new QuestDef
            {
                Id = "c3_song", Chapter = 3, Title = "沒有唱完的歌", Desc = "到村子找阿音，跟她一起敲完 3 段歌",
                Goal = Goal.Stat, Key = "song", Target = 3, RewardMoney = 0, RewardItems = R("microbe", 6, "titanium", 2),
                Intro = new[]
                {
                    L("elder", "井亮了。阿音說，她想唱歌。這是好事。她很久沒有唱了。"),
                    L("elder", "可是一個人唱不起來。要有人照著她的歌，敲三顆音石。……地表的人，手很穩。"),
                    L("vil_ayin", "音符落下來的時候，敲那顆石頭就好。漏掉也沒關係，歌會等人。"),
                },
                Done = new[]
                {
                    L("elder", "……這首歌，我上次聽到的時候，牙齒還在。"),
                    L("vil_ayin", "最後一段，沒有人會唱了。傳到我這裡的時候，就已經是空的。"),
                    L("vil_ayin", "我每次唱到那裡，就會停一下。像是在等誰，把它接完。"),
                },
            },
            new QuestDef
            {
                Id = "c3_runes", Chapter = 3, Title = "光、水、心", Desc = "解讀村子裡的三塊符文石碑",
                Goal = Goal.MaxStat, Key = "runes", Target = 3, RewardMoney = 0, RewardItems = R("rare", 2, "pearl", 2),
                Intro = new[]
                {
                    L("elder", "井亮了，石碑也醒了。每口井旁邊，都有一塊。"),
                    L("elder", "那是我們教孩子的第一課。讀得懂，你就是村子裡的人。"),
                },
                Done = new[]
                {
                    L("elder", "光、水、心。……地表的人，也讀得懂。"),
                    L("elder", "咕嚕說，你的湯裡，這三樣都有。我想親口吃吃看。"),
                    L("town_alien", "長老要上去？！長老從來沒有上去過！……我、我去準備椅子！"),
                },
            },
            new QuestDef
            {
                Id = "c4_expand", Chapter = 4, Title = "迎接貴客", Desc = "蓋好「餐館擴建」",
                Goal = Goal.Build, Key = "expand", RewardMoney = 900,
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
                Id = "c4_parfait", Chapter = 4, Title = "火星的甜點", Desc = "出餐「霜晶草莓聖代」8 份",
                Goal = Goal.Stat, Key = "dish_parfait", Target = 8, RewardMoney = 900,
                Intro = new[] { N("葛雷抵達了殖民地。"), L("gray", "我在地球吃過三千家餐廳。說吧，火星有什麼是地球吃不到的？"), L("kettle", "（小聲）主廚……用農場的霜晶草莓做聖代吧！只有火星的低溫才種得出來！") },
                Done = new[] { L("gray", "……這草莓的口感，像咬碎了一塊會唱歌的冰。\n嗯。繼續。") },
            },
            // v0.73 顧火小遊戲
            new QuestDef
            {
                Id = "c4_stock", Chapter = 4, Title = "顧一鍋湯", Desc = "在餐館門口顧好 3 鍋高湯",
                Goal = Goal.Stat, Key = "pot", Target = 3, RewardMoney = 900, RewardItems = R("microbe", 6, "meat", 6),
                Intro = new[]
                {
                    L("kettle", "嗶！小鍋偷聽到了！葛雷先生跟莉亞說，他下一個想喝湯！"),
                    L("kettle", "好湯要先有高湯，高湯要顧火。可是小鍋的火，只有「開」和「關」……"),
                    L("kettle", "三個爐子都搬到餐館門口了！主廚幫忙顧火！太小沒有味道，太大會燒焦！"),
                },
                Done = new[]
                {
                    L("kettle", "嗶……好香。整條路的人都走過來，問今天是什麼日子。"),
                    L("kettle", "小鍋跟他們說，今天是高湯日。"),
                },
            },
            new QuestDef
            {
                Id = "c4_soup", Chapter = 4, Title = "星光濃湯", Desc = "出餐「星光濃湯」8 份",
                Goal = Goal.Stat, Key = "dish_soup", Target = 8, RewardMoney = 1200,
                Intro = new[] { L("gray", "甜點不錯。但一家餐館的靈魂在湯裡。給我你們最好的湯。") },
                Done = new[] { L("gray", "這湯在發光？……而且喝下去，心跳好像變得很平靜。\n我需要一點時間寫報告。") },
            },
            // v0.73 猜味道順序
            new QuestDef
            {
                Id = "c4_memory", Chapter = 4, Title = "忘不掉的味道", Desc = "猜出葛雷記得的 3 道味道的順序",
                Goal = Goal.Stat, Key = "taste", Target = 3, RewardMoney = 1200, RewardItems = R("strawberry", 6),
                Intro = new[]
                {
                    L("gray", "三千家餐廳，其實我只是為了找一道菜。"),
                    L("gray", "小時候，隔壁的奶奶會煮給我吃。她走了以後，就沒有人會做了。我連菜名都不知道，只記得味道的順序。"),
                    L("gray", "試菜桌擺在餐館門口。你排，我嚐，我會說對了幾樣。……別笑，我是認真的。"),
                },
                Done = new[]
                {
                    L("gray", "……就是這個。順序，一樣都沒有錯。"),
                    N("葛雷看著窗外，很久沒有說話。"),
                    L("gray", "那個奶奶說過，她年輕的時候想來火星。……報告，我會好好寫。"),
                },
            },
            new QuestDef
            {
                Id = "c4_wyrm", Chapter = 4, Title = "熔岩裡的龍", Desc = "打倒熔岩層（125～140 公尺）的熔岩蠕龍",
                Goal = Goal.Stat, Key = "boss_lavawyrm", Target = 1, RewardMoney = 1500, RewardItems = R("pepper", 6),
                Intro = new[]
                {
                    L("ade", "葛雷想吃熔岩辣椒，可是熔岩層下半段住著一隻蠕龍，採集隊都不敢下去。"),
                    L("ade", "牠會吐火球，受傷了還會潛進岩漿換位置。火球用跳的躲開，太空衣記得升到 Lv3！"),
                },
                Done = new[] { L("ade", "蠕龍沉下去了！牠守著的地方長滿了辣椒……葛雷今晚有得吃了。") },
            },
            // v0.73 抱重物
            new QuestDef
            {
                Id = "c4_oven", Chapter = 4, Title = "會記得熱的石頭", Desc = "從熔岩層（112～134 公尺）搬 2 塊火山岩回來",
                Goal = Goal.Stat, Key = "got_q_lavarock", Target = 2, RewardMoney = 1500, RewardItems = R("pepper", 5),
                Intro = new[]
                {
                    L("ade", "蠕龍走了，熔岩層的石頭終於拿得到了！主廚，我想幫你蓋一座石窯！"),
                    L("ade", "那種石頭叫火山岩，燒熱了可以熱一整天。問題是，一顆八十公斤。在火星算輕的啦！"),
                    L("ade", "抱著它，噴射背包會很吃力，返回信標也傳不動。搬到中繼信標的平台，或走回氣閘就好。氧氣要多留一點！"),
                },
                Done = new[]
                {
                    L("ade", "石窯蓋好了！你看，我連煙囪都做成火箭的形狀！"),
                    L("ade", "……芮塔說，像蘿蔔。"),
                },
            },
            new QuestDef
            {
                Id = "c4_spicy", Chapter = 4, Title = "會流眼淚的餅", Desc = "出餐「熔岩烤餅」10 份",
                Goal = Goal.Stat, Key = "dish_flatbread", Target = 10, RewardMoney = 1500, RewardItems = R("seed:strawberry", 4),
                Intro = new[]
                {
                    L("gray", "我聽說有一種辣椒，長在岩漿旁邊。你們還蓋了一座石窯。"),
                    L("gray", "用石窯烤的餅，配那種辣椒。我的醫生說不行。所以，別告訴他。"),
                },
                Done = new[]
                {
                    N("葛雷摘下眼鏡，擦了擦眼睛。"),
                    L("gray", "是辣的，不是感動。……再來一份。"),
                },
            },
            new QuestDef
            {
                Id = "c4_ferry", Chapter = 4, Title = "軌道站的包船", Desc = "軌道站包了 4 艘船來吃石窯烤餅：一晚出餐 20 份",
                Goal = Goal.MaxStat, Key = "ferrynight", Rule = "ship", Target = 20, NightServed = true, RewardMoney = 1500, RewardItems = R("meat", 6),
                Intro = new[]
                {
                    L("kettle", "主廚！軌道站打電話來了！他們在天上，看到我們石窯的煙囪在冒煙！"),
                    L("kettle", "他們問那是什麼。小鍋說是餅。然後電話那邊安靜了三秒，就說要包四艘船下來。"),
                    L("kettle", "跟換班日一樣，一船一船來！可是這次，一船有六個人！"),
                },
                Night = new[] { N("【軌道站的包船】四艘接駁艇排成一排，燈光照得沙地像白天一樣。"), L("kettle", "趁兩船中間的空檔，先把菜煮好放在出餐台！今晚出餐 20 份！") },
                Done = new[]
                {
                    N("最後一艘船起飛的時候，窗戶裡有一排手在揮。每一隻手，都拿著一塊餅。"),
                    L("gray", "……我在軌道站住過三個月。那裡的人，從來不揮手的。"),
                },
            },
            // v0.73 限溫送餐
            new QuestDef
            {
                Id = "c4_deliver", Chapter = 4, Title = "趁熱送到", Desc = "幫叮咚把 5 份便當，趁熱送給走不開的人",
                Goal = Goal.Stat, Key = "deliver", Target = 5, RewardMoney = 1300, RewardItems = R("copper", 6),
                Intro = new[]
                {
                    L("town_bot", "叮咚！緊急事件！叮咚的左邊輪子，卡了一顆石頭！"),
                    L("town_bot", "今天有五份餐，要送給走不開的人。叮咚送不到。叮咚第一次送不到。"),
                    L("town_bot", "請主廚幫忙！重點是，要趁熱！涼掉了，就回餐館換一份！"),
                },
                Done = new[]
                {
                    L("town_bot", "叮咚！五份都到了！平均溫度，六十一度！"),
                    L("town_bot", "輪子修好了。石頭，叮咚留下來了。它是叮咚的第一顆石頭。"),
                },
            },
            new QuestDef
            {
                Id = "c4_rep", Chapter = 4, Title = "全殖民地的餐館", Desc = "接任務後，餐館聲望再增加 150",
                Goal = Goal.Rep, Target = 150, RewardMoney = 1500,
                Intro = new[] { L("gray", "一道菜好吃不算什麼。我想看的是：這裡的每個人，是不是每天都吃得開心。") },
                Done = new[] { L("gray", "我每天晚上都坐在角落看。礦工、工程師、機器人，每個人都在這裡笑。\n這就是我報告的結論。") },
            },
            // v0.73 取景框拍照
            new QuestDef
            {
                Id = "c4_photo", Chapter = 4, Title = "報告裡的照片", Desc = "幫葛雷拍 4 張照片",
                Goal = Goal.Stat, Key = "shot", Target = 4, RewardMoney = 1300, RewardItems = R("gold", 2),
                Intro = new[]
                {
                    L("gray", "議會的人不看字，他們看圖片。可是我拍照不行，每一張都會拍到自己的手指。"),
                    L("gray", "幫我拍四張。你第一天住的地方，種東西的地方，吃飯的地方。"),
                    L("gray", "還有外面。什麼都沒有的，那個外面。"),
                },
                Done = new[]
                {
                    L("gray", "四張都很好。……第四張，你拍到了自己的影子。"),
                    L("gray", "那張，我會放在第一頁。"),
                },
            },
            // v0.73 特別夜：不能讓客人生氣
            new QuestDef
            {
                Id = "c4_secret", Chapter = 4, Title = "不出聲的客人", Desc = "葛雷混在客人裡：一晚出餐 30 份，最多只能讓 1 位客人生氣離開",
                Goal = Goal.MaxStat, Key = "calmnight", Target = 30, NightServed = true, RewardMoney = 1700, RewardItems = R("pearl", 1),
                Intro = new[]
                {
                    L("lia", "葛雷今天問我，餐館哪一天最忙。我說，今天晚上。"),
                    L("lia", "我猜他會換衣服混進來，坐在你看不到的地方。這是評論家的老招。"),
                    L("kettle", "嗶！所以今天晚上，每一個客人都可能是葛雷！一個都不可以讓他等到生氣！"),
                },
                Night = new[]
                {
                    N("【不出聲的客人】今晚的客人裡，有一個是葛雷。不知道是哪一個。"),
                    L("kettle", "嗶！出餐 30 份！最多只能有 1 位客人生氣離開！菜單不要排太難煮的！"),
                },
                Done = new[]
                {
                    L("lia", "昨天晚上，我在角落數過了。沒有人皺著眉頭離開。"),
                    L("lia", "葛雷？他坐在門口那一桌。戴了假鬍子，還戴反了。"),
                },
            },
            new QuestDef
            {
                Id = "c4_vip", Chapter = 4, Title = "葛雷的評鑑夜", Desc = "葛雷的評鑑夜：葛雷會分三次點菜（每次指定口味），三道都要端上桌",
                Goal = Goal.MaxStat, Key = "vip", Target = 3, RewardMoney = 2400, RewardItems = R("pearl", 2),
                Intro = new[]
                {
                    L("gray", "過幾天我就要回地球了。離開之前，我要正式評鑑。"),
                    L("gray", "我會點三道菜，每一道告訴你我想吃什麼口味。讓我等太久，那一道就不算分。"),
                    L("kettle", "（小聲）主廚，菜單要排得多樣一點，辣的、甜的、海味的都放一些！"),
                },
                Night = new[] { N("【葛雷的評鑑夜】地球最挑剔的舌頭，坐在了靠窗的位子。"), L("kettle", "嗶！葛雷會來三次，頭上會說他想吃什麼口味。他來了要優先出餐！") },
                Done = new[] { L("gray", "三道，都到了。……我回去寫報告。結果，你看頭條就知道。") },
            },
            // v0.73 接線（比第 3 章的水管大）
            new QuestDef
            {
                Id = "c4_cable", Chapter = 4, Title = "通到地球的線", Desc = "接好殖民地裡的 4 個接線箱",
                Goal = Goal.Stat, Key = "cable", Target = 4, RewardMoney = 1500, RewardItems = R("gold", 3),
                Intro = new[]
                {
                    L("ade", "報告要發回地球，得先有線！通訊塔的線，要從指揮中心一路接到北邊。"),
                    L("ade", "四個接線箱都標好了。紅色接紅色……算了，全部都是灰色的。轉到通就對了！"),
                },
                Done = new[]
                {
                    L("ade", "通了！我剛剛試著傳了一個字給軌道站。"),
                    L("ade", "他們問我，為什麼要傳「餅」。"),
                },
            },
            new QuestDef
            {
                Id = "c4_tower", Chapter = 4, Title = "給地球的報告", Desc = "蓋好「星際通訊塔」",
                Goal = Goal.Build, Key = "tower", RewardMoney = 1800,
                Intro = new[] { L("ade", "葛雷的報告得用通訊塔發回地球。最後一棟了，需要金礦和稀土！") },
                Done = new[]
                {
                    N("通訊塔把葛雷的報告送回地球。那天傍晚，回覆就來了。"),
                    L("lia", "「赤岩殖民地，准予永久設立。」……我們留下來了。"),
                    L("gray", "我會再來的。下次，我想吃那道會唱歌的聖代。"),
                    L("mira", "主廚……恭喜。但訊號變強了。它好像，在叫我們過去。"),
                    N("通訊塔一開，第一個回話的是停在軌道站的移民船。明天早上，船上有一位主廚和一位太空旅人要搬下來。"),
                },
            },
            // ================================================================ 第五章　火星之心
            new QuestDef
            {
                Id = "c5_school", Chapter = 5, Title = "殖民地的孩子", Desc = "蓋好「生態學校」",
                Goal = Goal.Build, Key = "school", RewardMoney = 2000,
                Intro = new[]
                {
                    L("lia", "學校的建地在殖民地南邊。第一批家庭會跟聯絡官搭同一班船來。"),
                    L("lia", "聯絡官叫韓副官。說是「關心殖民地」，我看沒那麼單純。"),
                },
                Done = new[] { L("lia", "學校蓋好了。明天早上，小豆和韓副官會搭同一班船到。") },
            },
            // v0.73 捉迷藏
            new QuestDef
            {
                Id = "c5_hide", Chapter = 5, Title = "捉迷藏", Desc = "在殖民地裡找到 5 個躲起來的小朋友",
                Goal = Goal.Stat, Key = "hide", Target = 5, RewardMoney = 1700, RewardItems = R("strawberry", 8, "ice", 6),
                Intro = new[]
                {
                    L("town_kid", "你就是主廚！我是小豆！船上有五個小朋友，他們不敢走出宿舍。"),
                    L("town_kid", "所以我跟他們說，我們來玩捉迷藏！現在他們全部躲起來了，可是……我找不到。"),
                    L("town_kid", "你當鬼！他們會偷笑，靠近就聽得到！"),
                    L("town_officer", "……我負責計時。守則沒有說不行。"),
                },
                Done = new[]
                {
                    L("town_kid", "五個都找到了！他們說，明天還要玩！"),
                    L("town_officer", "四分三十七秒。……我是說，這裡的環境，對兒童沒有立即的危險。"),
                },
            },
            // v0.73 特別夜：甜的菜
            new QuestDef
            {
                Id = "c5_sweet", Chapter = 5, Title = "小小客人之夜", Desc = "歡迎晚餐：一晚端出 12 份甜的菜",
                Goal = Goal.MaxStat, Key = "sweetnight", Target = 12, NightServed = true, RewardMoney = 2200, RewardItems = R("seed:strawberry", 4),
                Intro = new[]
                {
                    L("lia", "學校想辦一場歡迎晚餐，讓孩子們坐在最前面。"),
                    L("town_kid", "可以吃甜的嗎？可以全部都吃甜的嗎？"),
                    L("kettle", "嗶！小鍋查過了，草莓聖代、果醬鬆餅、奶布丁都算甜的！一晚 12 份！"),
                },
                Night = new[]
                {
                    N("【小小客人之夜】椅子墊高了三個坐墊。菜單拿反了，也沒有人發現。"),
                    L("kettle", "嗶！今晚端出 12 份甜的菜！小朋友一定點甜的！"),
                },
                Done = new[]
                {
                    L("lia", "孩子們睡著了。一個接一個，像關燈一樣。"),
                    N("莉亞抱著最小的那一個，走得很慢。"),
                    L("lia", "……我以前覺得，帶孩子來火星，太早了。"),
                },
            },
            new QuestDef
            {
                Id = "c5_bottom", Chapter = 5, Title = "最深處", Desc = "探勘到地下 160 公尺（岩床）",
                Goal = Goal.MaxStat, Key = "maxdepth", Target = 160, RewardMoney = 2400,
                Intro = new[]
                {
                    L("mira", "訊號的源頭在一百六十公尺，就在岩床的正上方。"),
                    L("mira", "微生物、結晶、地底的冰……我想它們全部是同一個生命。一個巨大的、很慢很慢的心跳。"),
                    L("lia", "這是你的選擇。但我相信你能平安回來。"),
                },
                Done = new[] { N("岩床上方，一整片紫色結晶在黑暗中跳動。每 7.3 秒一次。"), L("you", "（這就是……火星之心。）") },
            },
            // v0.73 每 7.3 秒一次震波
            new QuestDef
            {
                Id = "c5_wave", Chapter = 5, Title = "放輕的腳步", Desc = "在深淵層（142～164 公尺）裝好 4 個共鳴器",
                Goal = Goal.Stat, Key = "got_q_reso", Target = 4, RewardMoney = 2400, RewardItems = R("rare", 2),
                Intro = new[]
                {
                    L("mira", "它每跳一下，整個深淵都會震。離它越近，震得越大。"),
                    L("mira", "我想知道，那一下有多大力。這裡有四個共鳴器，請你裝在深淵層。"),
                    L("ade", "震波來的時候要站在地上！飛在半空中的話，會像餅一樣被拍到牆上！"),
                },
                Done = new[]
                {
                    L("mira", "數據都回來了。……你看，你靠近的時候，它跳得比較輕。"),
                    L("mira", "它知道有人在那裡。它在放輕腳步。"),
                },
            },
            // v0.73 躲開視線
            new QuestDef
            {
                Id = "c5_sneak", Chapter = 5, Title = "什麼都沒有看到", Desc = "趁韓副官沒看到，把 4 盆結晶樣本搬回實驗室",
                Goal = Goal.Stat, Key = "sneak", Target = 4, RewardMoney = 2000,
                Intro = new[]
                {
                    L("lia", "韓副官今天要視察。他帶了相機，還有一份我沒看過的表格。"),
                    L("mira", "糟了……結晶樣本！我拿出來曬太陽，四盆都還在廣場上！"),
                    L("lia", "火星之心的事，現在還不能讓地球知道。主廚，趁他沒看到，把樣本搬回實驗室。他走路很規律，看他的臉朝哪邊就好。"),
                },
                Done = new[]
                {
                    L("lia", "他的表格，我看到了。第一題：「有無異常」。他寫「無」。"),
                    L("lia", "可是最後一盆，你是從他面前搬過去的。……他明明就看到了。"),
                    N("那天晚上，韓副官一個人坐在餐館角落，把相機裡的照片，一張一張刪掉。"),
                },
            },
            new QuestDef
            {
                Id = "c5_relics", Chapter = 5, Title = "長老的託付", Desc = "在赤岩地底熔岩層以下（110 公尺～）找到 3 件晶語族遺物（發金光）",
                Goal = Goal.Stat, Key = "got_q_ancient", Target = 3, RewardMoney = 2800, RewardItems = R("pearl", 2),
                Intro = new[]
                {
                    L("mira", "主廚，晶語族的長老又上來了。他說，有件事只能拜託地表的人。"),
                    L("elder", "地表的主廚。我們的祖先離開地表的時候，把東西留在了路上。"),
                    L("elder", "熔岩之下、心臟附近，有我們的遺物。帶它們回來，我就告訴你，心臟為什麼會醒。"),
                    L("mira", "遺物會發金色的光，每次下去會出現一兩件。找到的東西會記在「遺物收藏冊」（ESC 暫停選單）。"),
                },
                Done = new[]
                {
                    L("elder", "……燈、碗、地圖。都是我們的。"),
                    L("elder", "一萬年前，天空變薄，河流乾掉。祖先跟著心臟的溫度，一層一層往下走。"),
                    L("elder", "心臟一直替我們保溫。現在它醒了，是因為它聽見了——地表又有人在煮飯了。"),
                    L("mira", "……所以它不是危險。它是在打招呼。"),
                },
            },
            // v0.73 拼圖
            new QuestDef
            {
                Id = "c5_map", Chapter = 5, Title = "拼起來的地圖", Desc = "把長老的三層地圖拼好",
                Goal = Goal.Stat, Key = "jigsaw", Target = 3, RewardMoney = 2200, RewardItems = R("gold", 3),
                Intro = new[]
                {
                    L("mira", "長老說的那張地圖，我仔細看過了。它不是壞掉，是被人拆開的。三層，疊在一起。"),
                    L("mira", "我從小就不會拼圖。桌子放在實驗室門口了，拜託你。"),
                },
                Done = new[]
                {
                    L("mira", "冰、火、心。三層疊起來，剛好是一條往下的路。"),
                    L("mira", "起點的記號，我對了三次。……就是餐館現在的位置。"),
                    L("mira", "一萬年前，他們就是從那裡走下去的。"),
                    L("kettle", "嗶。小鍋選那塊地，是因為地板摸起來，溫溫的。"),
                },
            },
            new QuestDef
            {
                Id = "c5_guardian", Chapter = 5, Title = "心臟的守衛", Desc = "打倒深淵層的守護巨獸",
                Goal = Goal.Stat, Key = "boss", Target = 1, RewardMoney = 3200, RewardItems = R("pearl", 3),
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
                Id = "c5_hum", Chapter = 5, Title = "走音的結晶", Desc = "在深淵層（142～164 公尺）幫 4 根會唱歌的結晶調音",
                Goal = Goal.Stat, Key = "got_q_hum", Target = 4, RewardMoney = 2600, RewardItems = R("rare", 2),
                Intro = new[]
                {
                    L("mira", "主廚，你跟守衛打完以後，深淵的聲音變了。本來很整齊的，現在有四個地方，走音了。"),
                    L("mira", "是結晶。打鬥的時候被撞歪了。……是我們弄的，我們要修好。"),
                    L("mira", "用手扶著它，慢慢轉。轉到它自己停下來，就是對的。"),
                },
                Done = new[]
                {
                    N("第四根結晶停下來的時候，整個深淵響了一聲，很低，很長。"),
                    L("mira", "我錄下來放給阿音聽。她愣住了，然後把手貼在喇叭上，貼了好久。"),
                    L("mira", "她說：「原來那首歌，是跟它學的。」"),
                },
            },
            new QuestDef
            {
                Id = "c5_rare", Chapter = 5, Title = "心跳的碎片", Desc = "帶回稀土結晶 12 個",
                Goal = Goal.Stat, Key = "got_rare", Target = 12, RewardMoney = 2400,
                Intro = new[] { L("mira", "如果結晶是它的一部分，我需要更多樣本才能確定它是不是……有意識的。") },
                Done = new[] { L("mira", "它在保溫。地底的冰沒有完全凍結，是因為它。\n火星的地下水，一直是它在守著。") },
            },
            new QuestDef
            {
                Id = "c5_hotpot", Chapter = 5, Title = "鍋巴的戰帖", Desc = "出餐「極光火鍋」6 份",
                Goal = Goal.Stat, Key = "dish_hotpot", Target = 6, RewardMoney = 2600, RewardItems = R("pearl", 3, "pepper", 4),
                Intro = new[]
                {
                    L("town_chef", "哼，我來這裡這麼多天，每天都在洗馬鈴薯。我在地球，可是有拿過獎的！"),
                    L("town_chef", "深淵珍珠、熔岩辣椒，一鍋煮到底！我的招牌，「極光火鍋」！"),
                    L("town_chef", "你要是賣得出六份，我就承認你是這裡的主廚！"),
                },
                Done = new[]
                {
                    L("town_chef", "……六份都賣完了。連湯都沒有剩。"),
                    L("town_chef", "好啦，我承認。但是湯底的比例是我的！不可以說是你的！"),
                    N("從那天開始，鍋巴洗馬鈴薯的時候，會哼歌。"),
                },
            },
            // v0.73 敲音石，第二輪
            new QuestDef
            {
                Id = "c5_song", Chapter = 5, Title = "大家的歌", Desc = "到村子找阿音，練好慶典的 3 段歌",
                Goal = Goal.Stat, Key = "song", Target = 3, RewardMoney = 2200, RewardItems = R("microbe", 8),
                Intro = new[]
                {
                    L("lia", "在決定怎麼處理這個發現之前，我想辦一場慶典。殖民地的人、還有晶語族，同一張桌子。"),
                    L("lia", "慶典要有歌。……可是我們會唱的，他們不會。他們會唱的，我們也不會。"),
                    L("lia", "阿音說，敲石頭大家都會。你去村子找她，把歌練起來好嗎？"),
                },
                Done = new[]
                {
                    L("lia", "我在指揮中心就聽到了。從地底傳上來的。"),
                    L("lia", "小禾一邊澆水，一邊打拍子。結果澆到自己的鞋子。"),
                },
            },
            new QuestDef
            {
                Id = "c5_feast", Chapter = 5, Title = "火星之心慶典", Desc = "慶典之夜：一晚營收達到 $9500，招待晶語族和殖民地的大家",
                Goal = Goal.MaxStat, Key = "heartfest", Target = 9500, RewardMoney = 4000,
                Intro = new[]
                {
                    L("lia", "歌練好了，桌子也排好了。今天晚上，殖民地的人、還有晶語族，坐同一張桌子。"),
                    L("elder", "上次，是我一個人上來。這次，我帶整個村子一起來。……一萬年來，第一次。"),
                    L("kettle", "嗶嗶嗶！全員出動！小鍋會火力全開！晚上客人會很多喔！"),
                },
                Night = new[] { N("【火星之心慶典】餐館門口掛滿了發光的結晶，晶語族的村民一個一個走上地表。"), L("kettle", "嗶！今晚營收 $9500！晶語族的客人小費很大方喔！") },
                Done = new[] { L("lia", "……謝謝大家。今晚，赤岩是全火星最熱鬧的地方。") },
            },
            // ================================================================ 第六章　新航線（v0.63）
            new QuestDef
            {
                Id = "c6_rover", Chapter = 6, Title = "修好探勘車", Desc = "交給阿德鈦礦 12 個（換探勘車的新軸承）",
                Goal = Goal.Have, Key = "titanium", Target = 12, RewardMoney = 3200,
                Intro = new[]
                {
                    L("ade", "芮塔說得對，軸承一定要換。用鈦礦重新做一組，才撐得過北極的低溫。"),
                    L("ade", "幫我湊 12 個鈦礦。湊齊了來找我，我直接拿去用。"),
                },
                Done = new[]
                {
                    N("新的軸承裝上去，探勘車第一次順順地跑完了測試跑道。"),
                    L("ade", "好了！以後在氣閘出發的時候，可以選要去哪個潛點了！"),
                    L("town_mechanic", "……這次的焊道，還算可以啦。"),
                },
            },
            new QuestDef
            {
                Id = "c6_test", Chapter = 6, Title = "探勘車試駕", Desc = "開著探勘車，在時間內跑完城外的 10 面旗子",
                Goal = Goal.Stat, Key = "rally", Target = 1, RewardMoney = 2000,
                Intro = new[]
                {
                    L("ade", "先別急著去北極！新軸承要磨合，得有人開出去跑一圈。"),
                    L("town_mechanic", "煞車在右邊。轉彎不要太急。……還有，不准撞到我的旗子。"),
                    L("ade", "起點在南門外面！主廚，油門踩下去就對了！"),
                },
                Done = new[]
                {
                    L("town_mechanic", "胎壓正常、溫度正常、螺絲一顆都沒少。……你開得比阿德好。"),
                    L("ade", "喂！我聽得到喔！"),
                },
            },
            new QuestDef
            {
                Id = "c6_lake", Chapter = 6, Title = "北極冰下湖", Desc = "在「北極冰下湖」潛到地下 60 公尺", Site = "icelake",
                Goal = Goal.MaxStat, Key = "depth_icelake", Target = 60, RewardMoney = 3600, RewardItems = R("ice", 6),
                Intro = new[]
                {
                    L("ade", "北極冰冠底下有一座很大的湖，衛星照片看得到冰層下面有空洞。"),
                    L("mira", "那裡整片都是冰窟，寒氣比赤岩重很多。氧氣罐記得升級。"),
                    L("ade", "到氣閘出發的時候，選「北極冰下湖」就對了！"),
                },
                Done = new[] { L("ade", "六十公尺！湖水在冰層下面，居然沒有結凍……"), L("mira", "跟赤岩的地下水一樣。有什麼東西在替它保溫。") },
            },
            new QuestDef
            {
                Id = "c6_swim", Chapter = 6, Title = "跳進湖裡", Desc = "游進冰下湖（84 公尺以下），採 6 瓶湖水樣本", Site = "icelake",
                Goal = Goal.Stat, Key = "got_q_sample", Target = 6, RewardMoney = 2600, RewardItems = R("microbe", 6),
                Intro = new[]
                {
                    L("mira", "主廚，再往下一點，你會碰到湖面。那底下全部都是水。"),
                    L("mira", "太空衣是密封的，可以直接游進去。幫我帶幾瓶樣本回來，越深越好。"),
                    L("mira", "……老實說，我好羨慕你。火星的湖，還沒有人游過呢。"),
                },
                Done = new[]
                {
                    L("mira", "零下五十度的冰底下，水是溫的，而且有氧氣。……這座湖，是有人在照顧的。"),
                    L("mira", "我把第一瓶樣本放在床頭。它晚上會發光。"),
                },
            },
            new QuestDef
            {
                Id = "c6_light", Chapter = 6, Title = "湖底的路燈", Desc = "在冰下湖的水裡（92 公尺以下），裝好 4 盞水中燈", Site = "icelake",
                Goal = Goal.Stat, Key = "got_q_light", Target = 4, RewardMoney = 3000, RewardItems = R("ice", 8),
                Intro = new[]
                {
                    L("ade", "主廚，你昨天在湖裡，是不是有一段時間，分不出哪邊是上面？"),
                    L("ade", "我看你的路線圖，你往下游了三次，以為自己在往上。……我看得手都在抖。"),
                    L("ade", "所以我做了四盞燈！在水裡按住 " + Ui.Key("E") + " 就能裝。燈的箭頭，永遠指著上面！"),
                },
                Done = new[]
                {
                    N("四盞燈在黑色的水裡亮著，一盞比一盞高，像一座慢慢往上走的樓梯。"),
                    L("mira", "監視器拍到，晶蝦都圍到燈旁邊了。牠們大概沒有看過光。……像在看夜景一樣。"),
                    L("ade", "那要收門票才行！"),
                },
            },
            new QuestDef
            {
                Id = "c6_prawn", Chapter = 6, Title = "冰湖的味道", Desc = "從冰下湖帶回冰湖晶蝦 6 隻", Site = "icelake",
                Goal = Goal.Stat, Key = "got_lakeprawn", Target = 6, RewardMoney = 3600,
                Intro = new[]
                {
                    L("kettle", "嗶嗶！維克多的 Nova Dine 下週要在軌道站開分店了！"),
                    L("kettle", "要贏他，一定要有地球吃不到的菜。冰下湖的岩縫裡有會發光的晶蝦，小鍋想試試看！"),
                },
                Done = new[] { L("kettle", "晶蝦配冰晶拉麵的湯頭……嗶！新菜「晶蝦冰湖麵」完成！"), L("kettle", "這道菜，維克多一定做不出來！") },
            },
            new QuestDef
            {
                Id = "c6_taste", Chapter = 6, Title = "試菜大會", Desc = "端出「晶蝦冰湖麵」8 份，看看客人的反應", Site = "icelake",
                Goal = Goal.Stat, Key = "dish_prawnnoodle", Target = 8, RewardMoney = 2800,
                Intro = new[]
                {
                    L("town_chef", "喂，我聽說你有新菜。先別急著拿去跟維克多比。"),
                    L("town_chef", "一道菜好不好，不是廚師說了算。先端 8 碗出去，看客人的碗底。"),
                    L("town_chef", "碗底是乾淨的，才算數。"),
                },
                Done = new[]
                {
                    L("town_chef", "……八個碗，八個都是乾淨的。連湯都喝光了。"),
                    L("town_chef", "哼。下次輪到我出新菜，你也給我好好吃完。"),
                },
            },
            new QuestDef
            {
                Id = "c6_wrench", Chapter = 6, Title = "借放一下", Desc = "在殖民地裡，找回芮塔不見的 5 支扳手",
                Goal = Goal.Stat, Key = "wrench", Target = 5, RewardMoney = 2600, RewardItems = R("titanium", 4),
                Intro = new[]
                {
                    L("town_mechanic", "主廚。工作坊的扳手，少了五支。"),
                    L("town_mechanic", "我問阿德。他說：「我沒有拿啊，我只是借放一下。」"),
                    L("town_mechanic", "借放在哪裡，他自己也不記得了。……你天天在外面跑，幫我看一下。拜託。"),
                },
                Done = new[]
                {
                    N("你把五支扳手放在工作台上。芮塔一支一支擦乾淨，掛回牆上。"),
                    N("擦到最後一支的時候，她停了一下。然後把布重新包好，放回原來的地方。"),
                    L("town_mechanic", "……你只找到四支。知道嗎？"),
                },
            },
            new QuestDef
            {
                Id = "c6_seed", Chapter = 6, Title = "一萬年前的種子", Desc = "在北極冰下湖找到 3 顆冰封的種子", Site = "icelake",
                Goal = Goal.Stat, Key = "got_q_seedpod", Target = 3, RewardMoney = 2400, RewardItems = R("seed:iceberry", 10),
                Intro = new[]
                {
                    L("town_farmer", "米拉博士給我看了湖水的照片。冰裡面……有一個小小的、藍色的東西。"),
                    L("town_farmer", "我覺得，那是種子。"),
                    L("town_farmer", "如果真的是，它已經在冰裡睡了好久好久了。可以……幫我把它們帶回來嗎？"),
                },
                Done = new[]
                {
                    N("小禾把種子放在手心，對著它們哈了一口氣。最小的那一顆，冒出了一點點綠色。"),
                    L("town_farmer", "發、發芽了！主廚！它還活著！一萬年了耶！"),
                    L("town_farmer", "我分了一些給你，趕快種到溫室裡。它不怕冷，什麼季節都可以。……我想叫它「冰莓」。"),
                },
            },
            new QuestDef
            {
                Id = "c6_eel", Chapter = 6, Title = "冰原霜鰻", Desc = "打倒北極冰下湖最深處的冰原霜鰻", Site = "icelake",
                Goal = Goal.Stat, Key = "boss_frosteel", Target = 1, RewardMoney = 4800, RewardItems = R("titanium", 4),
                Intro = new[]
                {
                    L("ade", "探勘車的聲納在湖底掃到一個很大的東西，在繞圈。"),
                    L("town_mechanic", "我把聲納的錄音放慢十倍聽過了。那是牠在呼吸。"),
                    L("ade", "牠一直待在湖最深的地方，好像在守著什麼。小心點，主廚。"),
                },
                Done = new[] { L("ade", "霜鰻沉下去之後，聲納掃到湖底的岩壁……上面有一整面刻痕。"), L("mira", "我想看那些刻痕。等一下，先把料理對決打完。") },
            },
            new QuestDef
            {
                Id = "c6_fish", Chapter = 6, Title = "釣竿與八字鬍", Desc = "在溫室池塘或荒地冰池釣到 4 條魚",
                Goal = Goal.Stat, Key = "fish", Target = 4, RewardMoney = 2200, RewardItems = R("cod", 2, "koi", 1),
                Intro = new[]
                {
                    L("town_traveler", "主廚，你看起來很緊張。是因為下週的對決嗎？"),
                    L("town_traveler", "我在水之星認識一個老漁夫，他說：「手裡拿著刀的時候，心裡要拿著釣竿。」"),
                    L("town_traveler", "去釣個魚吧。釣到四條，再回來想菜單。"),
                },
                Done = new[]
                {
                    L("town_traveler", "怎麼樣？菜單想好了嗎？"),
                    L("you", "……釣到第三條的時候，就忘記要想了。"),
                    L("town_traveler", "那就對了。這兩條晶鱈是我釣的，送你。"),
                },
            },
            new QuestDef
            {
                Id = "c6_berry", Chapter = 6, Title = "第一批冰莓", Desc = "種出冰莓，交 8 個給小鍋做雪酪",
                Goal = Goal.Have, Key = "iceberry", Target = 8, RewardMoney = 3000, RewardItems = R("seed:iceberry", 6),
                Intro = new[]
                {
                    L("kettle", "嗶嗶！對決的菜單還少一樣東西！甜點！"),
                    L("kettle", "小鍋查過了，維克多的菜單上有七種甜點。但是，沒有一種是火星自己長出來的！"),
                    L("kettle", "冰莓！小鍋要 8 個冰莓！種子不夠的話，種子攤現在也有賣了！"),
                },
                Done = new[]
                {
                    N("小鍋把冰莓打成雪酪，裝在小小的玻璃杯裡。藍得像傍晚的天空。"),
                    L("kettle", "新菜「冰莓雪酪」完成！……主廚，小鍋可以先吃一口嗎？小鍋沒有嘴巴，但是小鍋想聞一下。"),
                },
            },
            new QuestDef
            {
                Id = "c6_order", Chapter = 6, Title = "對決的前一晚", Desc = "軌道站的人搭船來吃飯：一晚出餐 26 份",
                Goal = Goal.MaxStat, Key = "ordernight", Rule = "ship", Target = 26, NightServed = true, RewardMoney = 3600, RewardItems = R("lakeprawn", 3),
                Intro = new[]
                {
                    L("kettle", "嗶！主廚，軌道站的人打電話來訂位了！五艘船！"),
                    L("kettle", "小鍋問他們，Nova Dine 就要開在你們樓下了，怎麼不等它開？"),
                    L("kettle", "他們說：「那裡要穿皮鞋。」"),
                    L("kettle", "主廚，這是對決前最好的練習！一船七個人，五艘船，我們全部接下來！"),
                },
                Night = new[] { N("【對決的前一晚】接駁艇一艘接一艘。下船的人，有一半穿著拖鞋。"), L("kettle", "一船七個人！兩船中間的空檔，把出餐台放滿！今晚出餐 26 份！") },
                Done = new[]
                {
                    N("最後一位客人站在門口，回頭看了一眼招牌。"),
                    N("「下次對決，我不能說我支持誰。」他說，「我的房東是 Nova Dine。」"),
                    N("他把外套拉開一點。裡面的衣服上，印著小鍋的臉。"),
                    L("kettle", "……嗶？那是誰做的？小鍋也要一件！"),
                },
            },
            new QuestDef
            {
                Id = "c6_duel", Chapter = 6, Title = "料理對決 #1", Desc = "對決之夜：一晚營收達到 $9000，贏過 Nova Dine",
                Goal = Goal.MaxStat, Key = "duel1", Target = 9000, RewardMoney = 6400,
                Intro = new[]
                {
                    L("lia", "維克多在軌道站下了戰帖。同一個晚上，看哪一邊賺得多。"),
                    L("victor", "Nova Dine 的分店，一晚做將近九千塊。你的小餐館做得到嗎？"),
                    L("lia", "哪一天應戰，由我們決定。菜單和食材都準備好了，再告訴小鍋。輸了的話，要等三天才能再比。"),
                },
                Night = new[] { N("【料理對決之夜】Nova Dine 的分店今晚也開張了。"), L("kettle", "嗶！今晚營收超過 $9000 就贏了！貴的菜多排一點！") },
                Done = new[] { L("lia", "超過九千塊……你真的辦到了。軌道站的人說，Nova Dine 那邊只坐了一半。") },
            },
            // ================================================================ 第七章　晶語族的請求
            new QuestDef
            {
                Id = "c7_temple", Chapter = 7, Title = "神殿的入口", Desc = "在「晶語族古代神殿」潛到地下 100 公尺", Site = "temple",
                Goal = Goal.MaxStat, Key = "depth_temple", Target = 100, RewardMoney = 4000,
                Intro = new[]
                {
                    L("mira", "長老說，神殿就在村子底下。上半是菌洞，越往下越接近結晶的深淵。"),
                    L("elder", "沒有光的地方，守衛會找到你。……走到一百公尺，就是神殿的大門。"),
                    L("mira", "出發時選「晶語族古代神殿」。我會在實驗室聽你的無線電。"),
                },
                Done = new[] { L("mira", "大門上的符文……跟冰下湖的刻痕一模一樣。"), L("elder", "那是我們的字。意思是「家」。") },
            },
            new QuestDef
            {
                Id = "c7_lamp", Chapter = 7, Title = "給晚回來的人", Desc = "點亮古代神殿裡的 6 盞古燈", Site = "temple",
                Goal = Goal.Stat, Key = "got_q_lamp", Target = 6, RewardMoney = 3000, RewardItems = R("rare", 2),
                Intro = new[]
                {
                    L("elder", "大門後面，本來有燈。祖先每天晚上都會點。"),
                    L("elder", "燈是給晚回來的人看的。……已經一萬年，沒有人點了。"),
                    L("elder", "地表的主廚，你願意，替我們點一次嗎？"),
                },
                Done = new[]
                {
                    L("elder", "我在村子裡，看到了。牆縫裡，透出一點一點的光。"),
                    L("elder", "守衛也看到了。它的腳步，慢了一點。"),
                },
            },
            new QuestDef
            {
                Id = "c7_glyph", Chapter = 7, Title = "牆上的字", Desc = "把古代神殿的 4 面刻字拓印回來", Site = "temple",
                Goal = Goal.Stat, Key = "got_q_glyph", Target = 4, RewardMoney = 3400, RewardItems = R("fungus", 6),
                Intro = new[]
                {
                    L("mira", "主廚，你點的燈，照到牆了。牆上全部都是字。好多、好多字。"),
                    L("mira", "我猜是律法，或者是歷史。說不定，是他們離開地表那天的紀錄。"),
                    L("mira", "把紙貼上去，用炭筆慢慢擦，字就會印下來。四面就好。……我今天睡不著了。"),
                },
                Done = new[]
                {
                    L("elder", "我看看。……第一面：「水滾了才放菇。」第二面：「鹽，一點點。真的，一點點。」"),
                    L("mira", "……是食譜？神殿的牆上，刻的是食譜？"),
                    L("elder", "家裡最重要的事，當然要刻在最硬的石頭上。"),
                    N("米拉把四張拓印看了很久。然後，她小心地把它們貼到餐館的廚房，不是實驗室。"),
                },
            },
            new QuestDef
            {
                Id = "c7_relic", Chapter = 7, Title = "祖先的遺物", Desc = "在古代神殿找到 6 件晶語族遺物（發光的金色物品）", Site = "temple",
                Goal = Goal.Stat, Key = "got_q_relic", Target = 6, RewardMoney = 4800, RewardItems = R("rare", 3),
                Intro = new[]
                {
                    L("mira", "長老說，神殿的祭壇上本來放著六件遺物。守衛醒來的時候，全部被震散了。"),
                    L("elder", "遺物回到祭壇，守衛才會想起自己是誰。"),
                    L("mira", "遺物會發金色的光，散在神殿各處。每次下去大概能找到幾件。"),
                },
                Done = new[] { L("mira", "六件都到齊了！主廚，你看祭壇——"), N("六件遺物在祭壇上排成一圈。神殿深處，傳來很重的腳步聲。"), L("elder", "……它聽到了。它要醒過來了。") },
            },
            new QuestDef
            {
                Id = "c7_mech", Chapter = 7, Title = "遺跡守衛機兵", Desc = "打倒古代神殿最深處的遺跡守衛機兵", Site = "temple",
                Goal = Goal.Stat, Key = "boss_templemech", Target = 1, RewardMoney = 6400, RewardItems = R("gold", 4),
                Intro = new[]
                {
                    L("ade", "機兵？那是機器吧？讓我看一下……好，牠的關節是古代合金，雷射打得穿。"),
                    L("elder", "不要怪它。它守了我們一萬年，只是太累了。"),
                    L("ade", "我幫你把雷射再調一次。牠衝過來就跳開，從背後打！"),
                },
                Done = new[] { L("ade", "機兵停下來了！……它把手放在胸口，好像在行禮？"), L("elder", "它想起來了。謝謝你，地表的主廚。") },
            },
            new QuestDef
            {
                Id = "c7_guard", Chapter = 7, Title = "讓它坐下來", Desc = "在古代神殿找回守衛掉落的 3 個零件（埋在石頭裡）", Site = "temple",
                Goal = Goal.Stat, Key = "got_q_gpart", Target = 3, RewardMoney = 3600, RewardItems = R("gold", 3),
                Intro = new[]
                {
                    L("ade", "主廚，那台機兵，我看了一整個晚上。它的膝蓋不見了。兩邊都不見了。"),
                    L("elder", "它站了一萬年。膝蓋，早就掉了。它不知道，還一直站著。"),
                    L("ade", "零件應該還在神殿裡，埋在石頭底下。幫我找回來，我來裝！"),
                    L("ade", "……它守了那麼久，至少要讓它坐下來。"),
                },
                Done = new[]
                {
                    N("阿德裝好最後一個零件，拍了拍它的手臂：「好了，試試看。」"),
                    N("守衛很慢、很慢地彎下膝蓋。一萬年來，它第一次坐了下來。"),
                    N("它背靠著神殿的大門，胸口的光，一點一點暗下去。像是睡著了。"),
                    L("elder", "……辛苦了。換我們，看家。"),
                },
            },
            new QuestDef
            {
                Id = "c7_murals", Chapter = 7, Title = "祖先的畫", Desc = "到晶語族村落，把光引到牆上的 3 幅畫",
                Goal = Goal.MaxStat, Key = "murals", Target = 3, RewardMoney = 3200,
                Intro = new[]
                {
                    L("elder", "守衛睡了。現在，可以看畫了。"),
                    L("elder", "村子的牆上，有三幅畫。光照對了地方，畫才會說話。井還沒修好，先借你的頭燈。"),
                    L("elder", "我的眼睛，已經轉不動那些鏡子了。你來。"),
                },
                Done = new[]
                {
                    L("elder", "河、冰、還有心。……三幅畫，說的是同一件事。"),
                    L("mira", "（無線電）主廚，我把畫抄下來了。第三幅的那顆心……是不是就是火星之心？"),
                    L("elder", "我們不是住在地底的人。我們只是，還沒回家。"),
                },
            },
            new QuestDef
            {
                Id = "c7_village", Chapter = 7, Title = "重建村落", Desc = "交出金礦 10 個，幫晶語族修好村子的光井",
                Goal = Goal.Have, Key = "gold", Target = 10, RewardMoney = 5600,
                Intro = new[]
                {
                    L("ade", "守衛停了，可是村子的光井被震壞了好幾口。"),
                    L("ade", "光井的導光管要用金礦做。湊 10 個金礦給我，我跟芮塔下去修！"),
                },
                Done = new[] { N("一口、兩口、三口……光井一口一口重新亮了起來。"), L("ade", "芮塔說她第一次修到不想吵架。……這是好事吧？") },
            },
            new QuestDef
            {
                Id = "c7_barter", Chapter = 7, Title = "露露的開張大吉", Desc = "光井亮了，去村子的交換攤和露露換 4 次東西",
                Goal = Goal.Stat, Key = "barter", Target = 4, RewardMoney = 2400, RewardItems = R("pearl", 3),
                Intro = new[]
                {
                    L("town_alien", "主廚主廚！露露的攤子重新開了！可是客人都不敢出門，她一個人坐在那裡。"),
                    L("town_alien", "咕嚕去換了三次。……咕嚕的口袋已經空了。"),
                    L("town_alien", "主廚也去幫她捧場好不好？換四次就好！"),
                },
                Done = new[]
                {
                    L("town_alien", "露露說，今天是這個月生意最好的一天！大家看到你去，也都跟著出門了！"),
                    L("town_alien", "她要咕嚕把這三顆珍珠給你。她說：「找零。」"),
                },
            },
            new QuestDef
            {
                Id = "c7_herb", Chapter = 7, Title = "祭典的味道", Desc = "端出「晶語香草烤餅」10 份，練習祭典的主菜", Site = "temple",
                Goal = Goal.Stat, Key = "dish_herbflatbread", Target = 10, RewardMoney = 3200,
                Intro = new[]
                {
                    L("town_scientist", "主廚！我查到了！晶語族的祭典，一定會吃一種餅！"),
                    L("town_scientist", "材料是神殿裡的香草！味道像薄荷，又像剛下過雨——我用儀器量過了，真的像！"),
                    L("town_scientist", "祭典那天才做就太晚了！先端 10 份出去練習！我也要吃！三份！"),
                },
                Done = new[]
                {
                    L("town_scientist", "就是這個味道！我把它錄下來了！……咦，味道不能錄音嗎？"),
                    L("town_alien", "咕嚕小時候，奶奶做的就是這個。……主廚，你怎麼會知道的？"),
                },
            },
            new QuestDef
            {
                Id = "c7_elders", Chapter = 7, Title = "三位老人家", Desc = "三位長輩先上來試菜（每位指定口味），三道都要端上桌",
                Goal = Goal.MaxStat, Key = "vip2", Rule = "vip", Target = 3, RewardMoney = 3800, RewardItems = R("fungus", 10, "crystalherb", 6, "microbe", 6),
                Intro = new[]
                {
                    L("town_alien", "主廚……有一個問題。村子裡最老的三個人，說祭典他們不來。"),
                    L("town_alien", "石伯說，地表的東西太硬。阿音的奶奶說，她嘗不出味道了。長老說……長老說他要陪他們。"),
                    L("kettle", "嗶！那今天晚上，請他們先來試菜！他們想吃什麼，就做什麼！"),
                    L("kettle", "他們走得很慢。所以他們來了，一定要先出他們的菜喔！"),
                },
                Night = new[] { N("【三位老人家】密道的門開著。咕嚕一次扶一個，慢慢地走上來。"), L("kettle", "嗶！三位長輩會分開來，頭上會說想吃什麼口味。他們來了要優先出餐！") },
                Done = new[]
                {
                    N("阿音的奶奶把湯含在嘴裡，很久沒有吞下去。"),
                    N("「……鹹的。」她說，「是鹹的。」旁邊的人，都沒有說話。"),
                    L("vil_shi", "祭典那天，給我留靠門的位子。我走得慢，要早一點出發。"),
                },
            },
            new QuestDef
            {
                Id = "c7_chairs", Chapter = 7, Title = "少了六張椅子", Desc = "祭典的座位不夠，在殖民地借到 6 張椅子",
                Goal = Goal.Stat, Key = "chairs", Target = 6, RewardMoney = 2600, RewardItems = R("microbe", 6),
                Intro = new[]
                {
                    L("kettle", "主廚，小鍋數過了。祭典那天，晶語族會來三十四個人。我們的椅子，少六張。"),
                    L("kettle", "咕嚕說，村子裡沒有椅子。他們都坐在地上。所以，他們也不會說不夠。"),
                    L("kettle", "……就是這樣，小鍋才想準備好。去跟大家借吧！"),
                },
                Done = new[]
                {
                    N("六張椅子，六種高度，排在一起，像一排牙齒。"),
                    L("town_alien", "這個是椅子？要怎麼用？……坐上去？腳會懸空耶！"),
                    N("咕嚕坐在最高的那一張，晃了一個下午的腳。"),
                },
            },
            new QuestDef
            {
                Id = "c7_invite", Chapter = 7, Title = "會發光的請帖", Desc = "把祭典的請帖交給 6 位居民（頭上有「!」）",
                Goal = Goal.Stat, Key = "invite", Target = 6, RewardMoney = 2600,
                Intro = new[]
                {
                    L("lia", "長老送來一疊請帖。上面的字，是用光寫的。"),
                    L("lia", "他說，祭典不是「可以來」，是「請你來」。所以要一張一張，親手交給每個人。"),
                    L("lia", "……我的那一張，我已經收好了。其他人的，就拜託你了。"),
                },
                Done = new[]
                {
                    L("lia", "我剛剛走過廣場。每個人的窗戶上，都貼著一張會發光的請帖。"),
                    L("lia", "以前我總覺得，這裡是一個「據點」。……今天看起來，像一個鎮了。"),
                },
            },
            new QuestDef
            {
                Id = "c7_tour", Chapter = 7, Title = "第一次曬太陽", Desc = "帶 3 個晶語族的孩子，逛一圈白天的殖民地（4 站）",
                Goal = Goal.Stat, Key = "tour", Target = 4, RewardMoney = 2800, RewardItems = R("microbe", 8),
                Intro = new[]
                {
                    L("town_kid", "主廚主廚！咕嚕說，他們村子的小孩從來沒有看過太陽！從來沒有！"),
                    L("town_kid", "今天天氣很好！我們帶他們上來玩嘛！我先去學校占位子！"),
                    L("town_kid", "他們在密道口等你喔！走慢一點，他們腿很短！"),
                },
                Done = new[]
                {
                    L("town_kid", "他們說下次還要來！我把我的彈珠分給小石了，他說那是「小小的太陽」。"),
                    L("town_kid", "……主廚，以後他們可以每天都來上學嗎？"),
                },
            },
            new QuestDef
            {
                Id = "c7_fest", Chapter = 7, Title = "晶語族祭典夜", Desc = "祭典之夜：一晚出餐 40 份，招待上地表的晶語族",
                Goal = Goal.MaxStat, Key = "fest", Target = 40, NightServed = true, RewardMoney = 6400, RewardItems = R("seed:strawberry", 6),
                Intro = new[]
                {
                    L("kettle", "嗶嗶！晶語族的祭典，已經一萬年沒有辦過了！長老說，今年要在我們的餐館辦！"),
                    L("kettle", "村民會一個一個走上來，一晚要出 40 份才夠！食材多準備一點！"),
                },
                Night = new[] { N("【晶語族祭典夜】餐館門口掛滿了發光的結晶。"), L("kettle", "嗶！今晚出餐 40 份！客人會來得比較快喔！") },
                Done = new Line[0],
            },
            // ================================================================ 第八章　奧林帕斯之火
            new QuestDef
            {
                Id = "c8_spice", Chapter = 8, Title = "被換掉的香料", Desc = "冷藏庫存 15 個熔岩辣椒，補回被換成沙子的香料",
                Goal = Goal.Have, Key = "pepper", Target = 15, RewardMoney = 4000,
                Intro = new[]
                {
                    L("kettle", "嗶……香料箱裡全是沙，連一顆辣椒都沒有。"),
                    L("kettle", "小鍋要先把香料補回來。熔岩層的辣椒，幫小鍋帶 15 個回來好不好？"),
                },
                Done = new[] { L("kettle", "辣椒都回來了！……主廚，阿德不會做這種事的，對不對？") },
            },
            new QuestDef
            {
                Id = "c8_clues", Chapter = 8, Title = "現場蒐證", Desc = "在殖民地裡找出 5 個線索",
                Goal = Goal.Stat, Key = "clue", Target = 5, RewardMoney = 2800,
                Intro = new[]
                {
                    L("town_mechanic", "主廚。……我把摔掉的扳手撿回來了。"),
                    L("town_mechanic", "我修機器的時候，從來不先問是誰弄壞的。我先看它是怎麼壞的。"),
                    L("town_mechanic", "幫我一起看。倉庫、工具架、你的餐館……一定有哪裡不對勁。"),
                },
                Done = new[]
                {
                    L("town_mechanic", "切口、圓點、螺絲……。這不是人做的。是一台機器做的。"),
                    L("town_mechanic", "……我知道那個笨蛋不會。我從一開始就知道。"),
                    L("town_mechanic", "這些你收好。總有一天，會需要一個一個拿出來。"),
                },
            },
            new QuestDef
            {
                Id = "c8_dark", Chapter = 8, Title = "又停電了", Desc = "餐館的線被剪斷了，照常營業：一晚出餐 26 份",
                Goal = Goal.MaxStat, Key = "darknight", Rule = "candle", Target = 26, NightServed = true, RewardMoney = 4000, RewardItems = R("copper", 10),
                Intro = new[]
                {
                    N("傍晚，餐館的燈閃了一下，全部熄滅了。只有餐館。"),
                    L("kettle", "嗶……有人把我們的線剪斷了。小鍋去看過了，切口跟我們找到的那個線索，一模一樣。"),
                    L("kettle", "修線的人，平常是阿德。……他現在，不可以碰工具。"),
                    L("kettle", "可是！小鍋沒有把手搖發電機丟掉！蠟燭也還有！主廚，我們開店！"),
                },
                Night = new[] { N("【又停電了】整條街都亮著，只有餐館是暗的。你在每張桌上，點了一支蠟燭。"), L("kettle", "發電機熄火的時候，連按 " + Ui.Key("E") + "（或一直點畫面中間的按鈕）把它搖起來！今晚出餐 26 份！") },
                Done = new[]
                {
                    N("那天晚上，來的人比平常還多。每個人進門的時候，都從口袋裡拿出一支蠟燭。"),
                    L("town_chef", "看什麼？我家剛好蠟燭太多。"),
                    N("你數了一下，桌上一共有四十一支。最小的那支，是用蠟筆改的。"),
                },
            },
            new QuestDef
            {
                Id = "c8_fuse", Chapter = 8, Title = "剛好在自言自語", Desc = "重新接好 3 個被剪斷的接線箱",
                Goal = Goal.Stat, Key = "fuse", Target = 3, RewardMoney = 3200, RewardItems = R("copper", 8),
                Intro = new[]
                {
                    L("town_mechanic", "主廚。被剪斷的箱子，一共三個。我要顧水塔，走不開。"),
                    L("town_mechanic", "接線是那個笨蛋的專長，不是我的。……可是他不能出宿舍。"),
                    L("town_mechanic", "我把無線電放在你的口袋了。頻道，不要轉掉。"),
                },
                Done = new[]
                {
                    L("town_mechanic", "亮了。……接得很整齊。是你接的？"),
                    N("無線電裡有人咳了兩聲。"),
                    L("town_mechanic", "嗯。跟某人接的，一模一樣。"),
                },
            },
            new QuestDef
            {
                Id = "c8_olympus", Chapter = 8, Title = "奧林帕斯熔岩管", Desc = "在「奧林帕斯熔岩管」潛到地下 80 公尺", Site = "lavatube",
                Goal = Goal.MaxStat, Key = "depth_lavatube", Target = 80, RewardMoney = 4800,
                Intro = new[]
                {
                    L("lia", "補給船被破壞那天，軌道雷達拍到一台無人機往奧林帕斯山飛過去。"),
                    L("lia", "如果找得到那台無人機，就能知道是誰幹的。……我想相信阿德。"),
                    L("lia", "熔岩管全程高溫，太空衣一定要 Lv3 以上。出發時選「奧林帕斯熔岩管」。"),
                },
                Done = new[] { L("lia", "八十公尺了。無人機的訊號越來越清楚，就在更深的地方。") },
            },
            new QuestDef
            {
                Id = "c8_shield", Chapter = 8, Title = "擋住一座火山", Desc = "交給芮塔金礦 16 個，做探勘車的隔熱板",
                Goal = Goal.Have, Key = "gold", Target = 16, RewardMoney = 3000,
                Intro = new[]
                {
                    L("town_mechanic", "你昨天開回來的車，底盤的漆整片融掉了。再往下開，連輪子都會化掉。"),
                    L("town_mechanic", "金子可以把熱彈回去。16 個金礦，我敲成一整片隔熱板。"),
                    L("town_mechanic", "這種事平常是阿德在做的。……我會做得比他好，讓他回來的時候嚇一跳。"),
                },
                Done = new[]
                {
                    N("芮塔敲了一整晚。早上，探勘車的肚子金光閃閃的。"),
                    L("town_mechanic", "我在內側刻了他的名字。不要告訴他。"),
                },
            },
            new QuestDef
            {
                Id = "c8_vent", Chapter = 8, Title = "火山的呼吸", Desc = "在奧林帕斯熔岩管的噴氣口，裝上 3 個感測器", Site = "lavatube",
                Goal = Goal.Stat, Key = "got_q_vent", Target = 3, RewardMoney = 3400, RewardItems = R("rare", 3),
                Intro = new[]
                {
                    L("mira", "熔岩管每隔一陣子就會噴一次。抓不準時間，再往下走太危險了。"),
                    L("mira", "這裡有三個感測器。趁噴氣口停下來的空檔，按住 " + Ui.Key("E") + " 裝上去。"),
                    L("mira", "它發抖的時候，就是快要噴了。一定要退開喔。"),
                },
                Done = new[]
                {
                    L("mira", "收到訊號了。……主廚，你看這個間隔。"),
                    L("mira", "7.3 秒的整數倍。連火山，都在跟著它的心跳呼吸。"),
                },
            },
            new QuestDef
            {
                Id = "c8_scrap", Chapter = 8, Title = "四片翅膀", Desc = "在奧林帕斯熔岩管（60 公尺以下）找到無人機掉落的 4 片機翼", Site = "lavatube",
                Goal = Goal.Stat, Key = "got_q_wing", Target = 4, RewardMoney = 4200, RewardItems = R("titanium", 5),
                Intro = new[]
                {
                    L("lia", "米拉的感測器，照到了金屬。不是一個，是四個小的，散在熔岩管裡。"),
                    L("lia", "它掉下去的時候，翅膀先斷了。每一片上面，都會有生產編號。"),
                    L("town_officer", "……公司的機器，編號分成四段，刻在四個地方。這樣拆掉一片，就查不到了。"),
                    L("town_officer", "請把四片都找回來。拜託。"),
                },
                Done = new[]
                {
                    N("四片翅膀排在桌上。零、四、七、三。"),
                    N("韓副官拿出一本很厚的採購紀錄，一頁一頁翻。翻到其中一頁，他停住了。"),
                    L("town_officer", "0473。……採購單上的簽名，我先不說。要等找到機身。"),
                    L("lia", "你的手在抖。"), L("town_officer", "報告。是因為冷。"),
                },
            },
            new QuestDef
            {
                Id = "c8_drone", Chapter = 8, Title = "燒焦的無人機", Desc = "在奧林帕斯熔岩管深處（110 公尺以下）找到墜毀的無人機", Site = "lavatube",
                Goal = Goal.Stat, Key = "got_q_drone", Target = 1, RewardMoney = 5600,
                Intro = new[] { L("lia", "訊號在一百一十公尺以下。它會發光，應該不難找。小心熔岩。") },
                Done = new[]
                {
                    L("lia", "機身找到了。上面……是 Nova Dine 的標誌。"),
                    L("town_officer", "給我看飛行紀錄。……指令是從公司內部發出的。我認得這個簽名。"),
                    L("lia", "證據還不夠。維克多一定會說是無人機自己失控。"),
                },
            },
            new QuestDef
            {
                Id = "c8_salt", Chapter = 8, Title = "加油便當", Desc = "端出「火山鹽烤甲殼」6 份，讓大家打起精神", Site = "lavatube",
                Goal = Goal.Stat, Key = "dish_saltgrill", Target = 6, RewardMoney = 3400,
                Intro = new[]
                {
                    L("kettle", "嗶……最近餐館好安靜。大家都低著頭吃飯，不說話。"),
                    L("kettle", "小鍋想做一道讓人流汗、流完汗會笑出來的菜！用火山鹽！烤到滋滋響！"),
                    L("kettle", "端 6 份出去！然後小鍋要包一份，偷偷放在阿德的門口。"),
                },
                Done = new[]
                {
                    N("那天晚上，餐館又吵了起來。鍋巴和布洛克比誰先流汗，兩個人都輸了。"),
                    L("kettle", "嗶。阿德門口的便當盒，早上是空的。裡面放了一張紙條：「太鹹了。再來一份。」"),
                },
            },
            new QuestDef
            {
                Id = "c8_spy", Chapter = 8, Title = "天上的眼睛", Desc = "抓住 3 台在殖民地偷拍的無人機",
                Goal = Goal.Stat, Key = "spy", Target = 3, RewardMoney = 3200, RewardItems = R("copper", 6),
                Intro = new[]
                {
                    L("town_kid", "主廚，小咻說它看到「別的小咻」。在餐館的屋頂上面，銀色的。"),
                    L("town_officer", "……我查過了。那不是公司登記的機器。"),
                    L("town_officer", "它們停下來對焦的時候，動作會變慢。那時候可以抓得到。這是我個人的建議，不是公司的。"),
                },
                Done = new[]
                {
                    L("town_kid", "小咻！離那些壞無人機遠一點！"),
                    L("town_officer", "照片傳送的對象，是軌道站的 Nova Dine 分店。……主廚，我想，我得重新讀一次守則。"),
                },
            },
            new QuestDef
            {
                Id = "c8_ray", Chapter = 8, Title = "火焰飛鰩", Desc = "打倒奧林帕斯熔岩管最深處的火焰飛鰩", Site = "lavatube",
                Goal = Goal.Stat, Key = "boss_fireray", Target = 1, RewardMoney = 7200, RewardItems = R("rare", 3),
                Intro = new[]
                {
                    L("lia", "阿德從宿舍打無線電過來。……我什麼都沒聽到。你們慢慢講。"),
                    L("ade", "（無線電）主廚，我是阿德。我雖然停職了，但無線電還是可以用。"),
                    L("ade", "無人機的記憶體還缺一塊，掉在飛鰩的巢裡。那傢伙會從熔岩上方俯衝，衝完會停一下，那時候打！"),
                },
                Done = new[] { L("lia", "記憶體讀出來了。阿德也在線上。"), L("ade", "（無線電）裡面有完整的通訊紀錄……維克多，跑不掉了。") },
            },
            new QuestDef
            {
                Id = "c8_names", Chapter = 8, Title = "八個名字", Desc = "公聽會要有人連署：請 8 位居民簽名",
                Goal = Goal.Stat, Key = "petition", Target = 8, RewardMoney = 3600, RewardItems = R("copper", 6),
                Intro = new[]
                {
                    L("lia", "證據夠了。可是地球公司說，停職是「內部事務」，不需要開公聽會。"),
                    L("lia", "規章第四十條：只要有八位居民連署，就一定要開。這一條，從來沒有人用過。"),
                    L("lia", "……我是指揮官，不能出面收集。我只是把一張紙，忘在你的桌上。"),
                },
                Done = new[]
                {
                    N("那張紙上，不只八個名字。背面也寫滿了。有一個是車輪印，有一個會發光。"),
                    L("lia", "我把它傳給地球公司。他們問我，第七個名字是不是污漬。"),
                    L("lia", "我說，不是。那是一個很守規矩的人，這輩子第一次不守規矩。"),
                },
            },
            new QuestDef
            {
                Id = "c8_hearing", Chapter = 8, Title = "公聽會", Desc = "到指揮中心，用找到的證據替阿德說話",
                Goal = Goal.Stat, Key = "hearing", Target = 1, RewardMoney = 4000,
                Intro = new[]
                {
                    L("lia", "地球公司同意開一場公聽會。調查員會在大螢幕上，維克多也會來。"),
                    L("lia", "阿德是當事人，不能說話。能替他說話的，只有你。"),
                    L("lia", "線索都在你的筆記裡了。他說一句，你就拿一個證據回他。……準備好了，就到大螢幕前面。"),
                },
                Done = new[]
                {
                    L("lia", "……我當指揮官這麼多年，第一次在公聽會上想拍手。"),
                    L("lia", "調查員說，阿德的停職會撤銷，公文這幾天就到。"),
                    L("lia", "可是，赤岩的補給航線還在維克多手上。他不肯放。"),
                },
            },
            new QuestDef
            {
                Id = "c8_mask", Chapter = 8, Title = "戴帽子的客人", Desc = "有人偷偷來吃飯：一晚出餐 34 份，最多只能讓 1 位客人生氣離開",
                Goal = Goal.MaxStat, Key = "masknight", Rule = "calm", Target = 34, NightServed = true, RewardMoney = 5200, RewardItems = R("volcsalt", 3),
                Intro = new[]
                {
                    L("kettle", "主廚，今天有一個人來訂位。他把帽子壓得很低，聲音也很低。"),
                    L("kettle", "小鍋問他叫什麼名字。他想了好久，說：「……王先生。」"),
                    L("kettle", "可是，他站在門口的時候，一直在看我們的爐台。看得好仔細。客人不會那樣看的。"),
                    L("kettle", "小鍋覺得，今天晚上，每一桌都要很好、很好才行。"),
                },
                Night = new[] { N("【戴帽子的客人】靠牆角的那張小桌子，放著一張「王先生」的名牌。"), L("kettle", "嗶！今晚出餐 34 份！最多只能讓 1 位客人生氣離開喔！") },
                Done = new[]
                {
                    N("打烊以後，那張小桌子是空的。盤子也是空的，一粒鹽都沒有留下。"),
                    N("餐巾紙上，寫著一行很漂亮的字：「火太大了三秒。」"),
                    N("翻過來，背面還有一行，寫得比較小：「……好吃。」"),
                    L("kettle", "嗶？王先生，也是廚師嗎？"),
                },
            },
            new QuestDef
            {
                Id = "c8_ember", Chapter = 8, Title = "多了三秒", Desc = "在奧林帕斯熔岩管（50 公尺以下）敲下 4 塊慢慢發熱的石頭", Site = "lavatube",
                Goal = Goal.Stat, Key = "got_q_ember", Target = 4, RewardMoney = 4600, RewardItems = R("meat", 8, "volcsalt", 3),
                Intro = new[]
                {
                    L("kettle", "主廚，小鍋把那張餐巾紙，貼在爐台前面了。「火太大了三秒。」小鍋想了一整晚。"),
                    L("kettle", "不是我們的錯！是爐子的錯！它一打開就是大火，關掉就是沒有火！中間，什麼都沒有！"),
                    L("town_mechanic", "熔岩管裡有一種石頭，熱得慢，涼得也慢。墊在爐子底下，火就會聽話。"),
                    L("town_mechanic", "……這是某人在無線電裡「自言自語」的時候說的。去拿四塊。"),
                },
                Done = new[]
                {
                    N("石頭墊好以後，小鍋煎了一顆蛋。它盯著計時器，一動也不動。"),
                    L("kettle", "……剛剛好。一秒都沒有多。"),
                    N("小鍋在餐巾紙的下面，補了一行字：「謝謝王先生。」"),
                },
            },
            new QuestDef
            {
                Id = "c8_duel", Chapter = 8, Title = "料理對決 #2", Desc = "和維克多本人對決：一晚營收達到 $16000",
                Goal = Goal.MaxStat, Key = "duel2", Target = 16000, RewardMoney = 9600,
                Intro = new[]
                {
                    L("lia", "維克多說，要他把補給航線還給我們，可以。但是要再比一次。"),
                    L("victor", "這次我親自下廚。我輸了，航線還你們，我親自去道歉。你輸了，準備好了再來。我等你。"),
                    L("victor", "……我只是想知道，我到底輸在哪裡。"),
                    L("lia", "主廚，哪一天應戰，你來決定。"),
                },
                Night = new[] { N("【料理對決之夜】維克多親自站上了 Nova Dine 的爐台。"), L("kettle", "嗶！今晚營收超過 $16000 就贏了！為了阿德！") },
                Done = new Line[0],
            },
            // ================================================================ 第九章　沙暴之年
            new QuestDef
            {
                Id = "c9_stock", Chapter = 9, Title = "配給的糧食", Desc = "交出星麥 20 個到指揮中心的配給倉庫",
                Goal = Goal.Have, Key = "wheat", Target = 20, RewardMoney = 4800, RewardItems = R("seed:potato", 8),
                Intro = new[]
                {
                    L("lia", "沙暴期間太陽能板發不了電，溫室的產量會掉一半。"),
                    L("lia", "配給倉庫需要 20 個星麥，當作大家的主食。溫室能種多少就種多少。"),
                },
                Done = new[] { L("lia", "倉庫滿了一半。……至少這個月，沒有人會餓。") },
            },
            // v0.71 陣風：把燈點亮，讓大家找得到路
            new QuestDef
            {
                Id = "c9_lamps", Chapter = 9, Title = "風暴裡的燈", Desc = "在殖民地點亮 6 盞防風燈，讓大家找得到路",
                Goal = Goal.Stat, Key = "stormlamp", Target = 6, RewardMoney = 4400, RewardItems = R("copper", 6),
                Intro = new[]
                {
                    L("town_officer", "報告。昨天晚上，有三個人在宿舍和餐館中間迷路。那段路，平常走四十步。"),
                    L("town_officer", "守則裡沒有寫沙暴要怎麼辦。所以我去工作坊，借了六盞防風燈。"),
                    L("town_officer", "位置標在地圖上了。風是一陣一陣的，吹起來會把人推走，也會把火吹熄。……請你小心。"),
                },
                Done = new[]
                {
                    N("六盞燈在風沙裡連成一條線。從宿舍的窗戶看出去，剛好指向餐館。"),
                    N("那天晚上，韓副官站在門口，把每個回宿舍的人數了一遍。"),
                    L("town_officer", "報告。沒有人迷路。守則我加了一條：風大的時候，把燈點亮。"),
                },
            },
            new QuestDef
            {
                Id = "c9_dig", Chapter = 9, Title = "被埋住的門", Desc = "把 4 扇被沙子埋住的門挖開",
                Goal = Goal.Stat, Key = "dig", Target = 4, RewardMoney = 4600, RewardItems = R("iron", 10),
                Intro = new[]
                {
                    L("town_miner", "主廚。……昨天晚上，沙子把門埋住了。四扇。裡面有人。"),
                    N("布洛克已經拿好了兩把鏟子。他的手，握得很緊。"),
                    L("town_miner", "上一次，我在裡面。沒有人來得及。"),
                    L("town_miner", "這一次，我在外面。……走。"),
                },
                Done = new[]
                {
                    L("lia", "四扇門，全部的人都平安。最久的，被關了十一個小時。"),
                    N("布洛克把鏟子放在宿舍門口，沒有收起來。"),
                    L("town_miner", "……放這裡。明天，可能還要用。"),
                    N("第二天早上，那把鏟子旁邊，多了十一把。"),
                },
            },
            new QuestDef
            {
                Id = "c9_canyon", Chapter = 9, Title = "峽谷裡的補給艙", Desc = "在「水手谷峽谷」潛到地下 100 公尺，找到墜落的補給艙", Site = "canyon",
                Goal = Goal.MaxStat, Key = "depth_canyon", Target = 100, RewardMoney = 5600, RewardItems = R("meat", 6, "ice", 6),
                Intro = new[]
                {
                    L("lia", "地球最後一艘補給船，在沙暴裡偏離航道，掉進了水手谷。"),
                    L("lia", "補給艙沉到峽谷底下一百公尺左右。出發時選「水手谷峽谷」。"),
                    L("kettle", "嗶……主廚，峽谷裡有很甜的沙棗喔。小鍋查過資料了！"),
                },
                Done = new[] { L("lia", "補給艙裡的東西還能用！……可是你說，谷底有一團會發光的沙？") },
            },
            // v0.71 峽谷：熱風、一萬年前的日記（會下雨的星球的伏筆）
            new QuestDef
            {
                Id = "c9_slab", Chapter = 9, Title = "石板上的雨", Desc = "在水手谷峽谷找到 4 塊刻著字的石板", Site = "canyon",
                Goal = Goal.Stat, Key = "got_q_slab", Target = 4, RewardMoney = 5200, RewardItems = R("canyonfig", 4),
                Intro = new[]
                {
                    L("mira", "你從補給艙旁邊帶回來的那塊石頭，我清乾淨了。上面有刻痕，是晶語族的字。"),
                    L("mira", "一萬年前，水手谷是一條河，晶語族就住在河邊。底下應該還有別的石板，幫我找 4 塊好嗎？"),
                    L("kettle", "嗶！峽谷裡有往上吹的熱風，站進去會飄起來喔！小鍋也想飄！"),
                },
                Done = new[]
                {
                    L("mira", "四塊都是日記。……他們每天寫的第一件事，都是有沒有下雨。"),
                    L("mira", "火星下雨會是什麼樣子？我算了一個晚上，算不出來。"),
                },
            },
            new QuestDef
            {
                Id = "c9_wind", Chapter = 9, Title = "跟風借一點電", Desc = "在水手谷峽谷裝好 4 座小風車", Site = "canyon",
                Goal = Goal.Stat, Key = "got_q_wind", Target = 4, RewardMoney = 5200, RewardItems = R("copper", 10),
                Intro = new[]
                {
                    L("ade", "主廚！我想到了！太陽能板沒有用，是因為有沙暴。那沙暴有什麼？有風啊！"),
                    L("ade", "我做了四座小風車。峽谷是風最大的地方，裝在那裡，電一定夠！"),
                    L("town_mechanic", "問題是，風大的地方，也最難裝。起風的時候一定要放手，不然螺絲會鬆掉。"),
                    L("town_mechanic", "……風車的葉片是我磨的。所以不會斷。會斷的是他做的底座。"),
                },
                Done = new[]
                {
                    N("那天晚上，指揮中心的燈，全部亮了起來。沙暴還在吹，吹得越大，燈就越亮。"),
                    L("lia", "……我第一次，希望風不要停。"),
                    L("ade", "底座沒有斷！芮塔！底座沒有斷喔！"),
                },
            },
            new QuestDef
            {
                Id = "c9_radio", Chapter = 9, Title = "收不到的訊號", Desc = "在指揮中心調整頻率，找回 3 個失聯的訊號",
                Goal = Goal.Stat, Key = "radio", Target = 3, RewardMoney = 5000,
                Intro = new[]
                {
                    L("lia", "沙暴把通訊塔吹歪了。軌道站、探勘隊，全部失聯。"),
                    L("lia", "到指揮中心的大螢幕來，幫我調頻率。兩條波疊在一起，就接上了。"),
                },
                Done = new[]
                {
                    L("lia", "軌道站平安。南邊沙地有六個人要救，芮塔已經去熱車了。"),
                    L("lia", "第三個訊號，是從地底傳上來的。……我放給米拉聽，她的臉色不太好。"),
                },
            },
            new QuestDef
            {
                Id = "c9_convoy", Chapter = 9, Title = "開進沙暴", Desc = "開探勘車，把南邊沙地的 6 個人載回來",
                Goal = Goal.Stat, Key = "convoy", Target = 6, RewardMoney = 5600, RewardItems = R("iron", 10),
                Intro = new[]
                {
                    L("town_mechanic", "探勘車只有兩個空位。六個人，要跑三趟。"),
                    L("town_mechanic", "沙子會吃電，跑遠了就回來充一下。沒電也推得動，就是慢。別逞強。"),
                },
                Done = new[]
                {
                    L("town_mechanic", "公司的車隊，公司自己沒有來救。……載回來就是我們的人了。叫他們進來喝湯。"),
                    N("六個人披著毯子坐在餐館裡。他們的制服上，都繡著 Nova Dine。"),
                },
            },
            new QuestDef
            {
                Id = "c9_rain", Chapter = 9, Title = "聽雨的位子", Desc = "在水手谷峽谷的 4 個聽雨的位子，坐著不動，聽幾秒", Site = "canyon",
                Goal = Goal.Stat, Key = "got_q_rain", Target = 4, RewardMoney = 5400, RewardItems = R("canyonfig", 3),
                Intro = new[]
                {
                    L("mira", "主廚，石板的背面，還有一張小小的圖。是峽谷，上面畫了四個圈。"),
                    L("mira", "我本來以為是井。長老看了，搖搖頭。"),
                    L("elder", "是聽雨的位子。下雨的時候，大家坐在那裡，什麼都不做。"),
                    L("mira", "……外面沙暴吹成這樣，這件事一點都不急。可是，我好想知道那裡聽得到什麼。"),
                },
                Done = new[]
                {
                    L("mira", "我把四段錄音放給大家聽了。外面是沙暴，餐館裡，放的是一萬年前的位子上的聲音。"),
                    N("沒有雨聲。只有風，從很遠的地方，很輕地吹過來。"),
                    L("town_farmer", "……可是，閉上眼睛的話，有一點像。"),
                    N("那天晚上，很多人閉著眼睛，把湯喝完。"),
                },
            },
            new QuestDef
            {
                Id = "c9_stew", Chapter = 9, Title = "一鍋湯", Desc = "用大家湊出來的食材，端出「沙暴大鍋湯」15 份",
                Goal = Goal.Stat, Key = "dish_stormstew", Target = 15, RewardMoney = 5400, RewardItems = R("seed:potato", 6, "seed:wheat", 6),
                Intro = new[]
                {
                    L("kettle", "嗶……配給剩下的東西都不一樣。布洛克有馬鈴薯，小禾有星麥，叮咚有……一顆螺絲。"),
                    L("kettle", "小鍋想到了！全部煮成一鍋！誰有什麼就放什麼！螺絲不要放！"),
                },
                Done = new[]
                {
                    L("kettle", "全部喝光了！每個人都說，裡面有自己家的味道。明明每一碗都一樣！"),
                    L("town_miner", "……馬鈴薯是我的。"),
                },
            },
            new QuestDef
            {
                Id = "c9_watch", Chapter = 9, Title = "守夜", Desc = "沙暴最冷的一晚，餐館不關燈：一晚出餐 30 份",
                Goal = Goal.MaxStat, Key = "watchnight", Rule = "cold", Target = 30, NightServed = true, RewardMoney = 5400, RewardItems = R("ice", 8),
                Intro = new[]
                {
                    L("town_officer", "報告。今天晚上，防護罩的破洞會讓外面的冷空氣灌進來。預估，零下八十度。"),
                    L("town_officer", "宿舍的暖氣不夠。整個殖民地，最暖的地方，是餐館。"),
                    L("kettle", "小鍋把大暖爐搬出來了！就是剛來的時候，最冷那天晚上用的那台！它還是一樣，會自己熄掉！"),
                    L("town_officer", "我會在門口守夜。……如果可以，請留一碗湯給我。"),
                },
                Night = new[] { N("【守夜】風在外面撞門。裡面，每一張椅子都有人。"), L("kettle", "暖爐熄火的時候，連按 " + Ui.Key("E") + "（或一直點畫面中間的按鈕）重新點火！今晚出餐 30 份！") },
                Done = new[]
                {
                    N("天快亮的時候，你端著湯走到門口。韓副官站得筆直，睫毛上都是霜。"),
                    L("town_officer", "報告。一整夜，沒有異常。"),
                    N("他接過湯，手冷得幾乎握不住碗。"),
                    L("town_officer", "……守則上說，值勤的時候不可以吃東西。"),
                    N("他看了一下手錶。「還有五秒。四、三、二、一。」然後，他把湯一口氣喝光了。"),
                },
            },
            // v0.71 維克多：從對手變成端盤子的人
            new QuestDef
            {
                Id = "c9_victor", Chapter = 9, Title = "端盤子的人", Desc = "維克多來幫忙：一個晚上出餐 34 份",
                Goal = Goal.MaxStat, Key = "helpnight", Target = 34, NightServed = true, RewardMoney = 7000,
                Intro = new[]
                {
                    L("kettle", "嗶。主廚，門口站著一個人。他已經站了十分鐘了。"),
                    L("victor", "……我的船被沙子埋了一半。員工都在你這裡。"),
                    L("victor", "我不習慣欠人。讓我端盤子。"),
                },
                Night = new[]
                {
                    N("【端盤子的人】維克多捲起袖子，綁上了小鍋多出來的圍裙。"),
                    L("kettle", "菜煮好以後，維克多會自己端過去！主廚專心煮就好！"),
                },
                Done = new[]
                {
                    L("kettle", "嗶……小鍋早上起來，碗都洗好了。疊得好整齊。"),
                    L("victor", "我的第一間店，只有四張桌子。……我都忘了那種感覺了。"),
                },
            },
            new QuestDef
            {
                Id = "c9_relief", Chapter = 9, Title = "救災之夜", Desc = "沙暴期間請大家吃飯：出餐 120 份，不收錢",
                Goal = Goal.Stat, Key = "served", Target = 120, RewardMoney = 24000,
                Intro = new[]
                {
                    L("lia", "軌道站、礦場、還有 Nova Dine 的員工……沙暴把所有人都趕進了赤岩。"),
                    L("lia", "餐館是全殖民地唯一有熱食的地方。接下來幾個晚上，請你餵飽他們。總共 120 份。"),
                    L("kettle", "嗶！小鍋把收銀機收起來了！這幾天，全部請客！"),
                    L("lia", "……謝謝你。議會的救災補助一到，我會全部撥給餐館。"),
                },
                Night = new[] { N("【救災之夜】躲沙暴的人擠滿了餐館。今晚不收錢。"), L("kettle", "嗶！每一份都算數！能出多少就出多少！請客的晚上，聲望會漲得比較快喔！") },
                Done = new[]
                {
                    N("一百二十個碗，每一個都是空的。"),
                    L("kettle", "帳本上，這幾天小鍋都寫「請客」。小鍋寫了一百二十次！"),
                    L("lia", "大家都吃飽了。……接下來，該讓這場沙暴停下來了。"),
                },
            },
            new QuestDef
            {
                Id = "c9_eye", Chapter = 9, Title = "沙暴之眼", Desc = "打倒水手谷峽谷最深處的沙暴之眼", Site = "canyon",
                Goal = Goal.MaxStat, Key = "boss_stormeye", Target = 1, RewardMoney = 8000, RewardItems = R("gold", 5),
                Intro = new[]
                {
                    L("mira", "你說過，峽谷底下有一團會發光的沙。我把你傳回來的影像分析完了。它在吸收沙暴的能量。"),
                    L("mira", "它越大，地表的沙暴就越強。打散它，這場沙暴就會停。"),
                    L("mira", "它會跟著你飄。保持距離，雷射不要停。"),
                },
                Done = new[] { L("mira", "氣象站回報：風速一直在降、一直在降……零了！主廚，你打散了一場沙暴！") },
            },
            // ================================================================ 第十章　兩顆星球的餐桌
            // v0.71 結局的三種想法，先從居民口中聽到
            new QuestDef
            {
                Id = "c10_voice", Chapter = 10, Title = "大家怎麼想", Desc = "代表團來之前，聽聽 8 位居民的想法",
                Goal = Goal.Stat, Key = "voice", Target = 8, RewardMoney = 6000,
                Intro = new[]
                {
                    L("lia", "主廚。有件事，我瞞了你很久。"),
                    L("lia", "葛雷的評論登出來那天晚上，地球公司寄了一封信給我。只要我簽字，整座殖民地就賣給他們，每個人都能拿一筆錢回地球。"),
                    L("lia", "我沒有簽，也沒有告訴任何人。……代表團這次來，要問的是同一件事。"),
                    L("lia", "這次我不想一個人決定。大家會跟你說真話，幫我去問問看，他們想要什麼樣的火星。"),
                },
                Done = new[]
                {
                    L("lia", "有人想看下雨。有人想讓它好好睡。有人只想自己作主。"),
                    L("lia", "……都對。所以才難。"),
                },
            },
            new QuestDef
            {
                Id = "c10_core", Chapter = 10, Title = "地心洞窟", Desc = "在「地心洞窟」潛到地下 150 公尺", Site = "core",
                Goal = Goal.MaxStat, Key = "depth_core", Target = 150, RewardMoney = 8000,
                Intro = new[]
                {
                    L("mira", "火星之心的正下方，有一個從來沒人去過的洞窟。影子就是從那裡長出來的。"),
                    L("mira", "它跟赤岩的深度不一樣，是從旁邊的裂縫斜斜地繞下去。高壓又黑暗，太空衣 Lv4、火把帶滿。出發時選「地心洞窟」。"),
                    N("你把每一個潛點帶回來的食材都裝進背包。"),
                    L("town_kid", "主廚！一定要回來喔！晚宴還要喝我的番茄湯！"),
                },
                Done = new[] { L("mira", "一百五十公尺……你的無線電裡，全是那個心跳的聲音。又快又亂。") },
            },
            new QuestDef
            {
                Id = "c10_rope", Chapter = 10, Title = "回來的路", Desc = "在地心洞窟（40～140 公尺）釘好 4 個繩樁", Site = "core",
                Goal = Goal.Stat, Key = "got_q_rope", Target = 4, RewardMoney = 6400, RewardItems = R("iron", 10),
                Intro = new[]
                {
                    L("town_miner", "主廚。你下去的時候，我在上面數。數到六百的時候，無線電斷了。"),
                    L("town_miner", "……數到九百，才接回來。"),
                    L("town_miner", "這是繩子。最粗的。四個樁，釘在牆上。有繩子，就算看不到，手也知道路。"),
                },
                Done = new[]
                {
                    L("town_miner", "繩子的這一頭，我綁在氣閘的柱子上。"),
                    N("他沒有說的是，那天以後，你每次下去，他都坐在那根柱子旁邊，手放在繩子上。"),
                    L("town_miner", "動一下，我就知道。……你還在。"),
                },
            },
            // v0.71 心跳節奏（隱藏結局的伏筆：它餓了）
            new QuestDef
            {
                Id = "c10_echo", Chapter = 10, Title = "跟著它的心跳", Desc = "在地心洞窟裝好 4 個聽診器", Site = "core",
                Goal = Goal.Stat, Key = "got_q_echo", Target = 4, RewardMoney = 9000, RewardItems = R("rare", 3),
                Intro = new[]
                {
                    L("mira", "它跳得太亂，我在上面聽不清楚。我做了四個聽診器，請你裝到洞窟裡。"),
                    L("mira", "要跟它同步才裝得上。光圈縮到最小的那一下，按 " + Ui.Key("E") + "。連續三次。"),
                },
                Done = new[]
                {
                    L("mira", "我把四個點的聲音疊在一起了。影子不是從外面來的，是它自己長出來的。"),
                    L("mira", "就像人太久沒有吃飯，手會發抖一樣。……我亂說的。這一點都不科學。"),
                },
            },
            new QuestDef
            {
                Id = "c10_wells", Chapter = 10, Title = "井又暗了", Desc = "到晶語族村落，把光重新引進 3 口光井",
                Goal = Goal.MaxStat, Key = "prisms", Target = 3, RewardMoney = 8000, RewardItems = R("microbe", 10),
                Intro = new[]
                {
                    L("town_alien", "主廚！！井！井又暗了！影子跑進村子，把鏡子全部弄亂了！"),
                    L("town_alien", "咕嚕轉了一個早上，轉到頭暈，光還是一直照到石伯的屁股！"),
                },
                Done = new[]
                {
                    L("town_alien", "亮了亮了！石伯說謝謝！他的屁股也說謝謝！"),
                    L("elder", "光會回來，是因為有人肯一面一面，慢慢地轉。"),
                },
            },
            new QuestDef
            {
                Id = "c10_shadow", Chapter = 10, Title = "心臟的影子", Desc = "打倒地心洞窟最深處的心臟的影子（三階段）", Site = "core",
                Goal = Goal.Stat, Key = "boss_shadow", Target = 1, RewardMoney = 16000, RewardItems = R("rare", 6),
                Intro = new[]
                {
                    L("mira", "影子有三個階段。每過一個階段，它會變快，還會叫出小影子。"),
                    L("ade", "我把雷射、太空衣、氧氣罐全部檢查過一遍了。主廚，交給你了。"),
                    L("lia", "……活著回來。晚宴少了主廚，就不叫晚宴了。"),
                },
                Done = new[] { N("你爬回氣閘的時候，整個殖民地的人都在等你。"), L("mira", "心跳……回到 7.3 秒了。穩穩的。") },
            },
            new QuestDef
            {
                Id = "c10_small", Chapter = 10, Title = "小小的影子", Desc = "把地心洞窟裡 4 個小小的影子，帶回氣閘", Site = "core",
                Goal = Goal.Stat, Key = "got_q_small", Target = 4, RewardMoney = 8000, RewardItems = R("corehoney", 2),
                Intro = new[]
                {
                    L("mira", "主廚，影子散掉了。可是聽診器裡，還有四個很小的聲音。咕嚕、咕嚕的。"),
                    L("town_alien", "有人叫咕嚕嗎？"),
                    L("mira", "……不是。是肚子餓的聲音。"),
                    L("mira", "它們好小，也沒有要攻擊的樣子。你背包裡不是有麵包嗎？它們說不定，會跟著味道走。"),
                },
                Done = new[]
                {
                    N("四個小小的影子到了氣閘口，看到光，就不敢再往前了。"),
                    L("kettle", "小鍋放了四個碗在門口！最小的那種！裡面是溫的！"),
                    N("第二天早上，四個碗都是空的，疊得整整齊齊。影子不見了。"),
                    L("mira", "洞窟裡的聲音，也沒有了。……主廚，如果很大的那一個，也是餓了呢？"),
                },
            },
            new QuestDef
            {
                Id = "c10_soup", Chapter = 10, Title = "祖先的湯", Desc = "照著晶語族的歌，端出「祖先的湯」8 份", Site = "temple",
                Goal = Goal.Stat, Key = "dish_ancestorsoup", Target = 8, RewardMoney = 9000, RewardItems = R("crystalherb", 4, "strawberry", 8),
                Intro = new[]
                {
                    L("kettle", "嗶！長老把那支湯匙拿來了！離開地表前的最後一晚，全族一起喝的那鍋湯！"),
                    L("elder", "湯匙還在，做法沒有了。只剩下一首歌，唱著有香草、有冰，喝完以後，手會發光。"),
                    L("kettle", "香草、冰、會發光的……小鍋知道了！主廚，先煮 8 碗試試看！"),
                },
                Done = new[]
                {
                    L("kettle", "嗶……長老把碗舔乾淨了。大家都舔了。小鍋今天不用洗碗。"),
                    L("elder", "歌裡唱的，就是這個味道。……歌還唱，那天晚上每個人都有一碗。我一直覺得，好像漏唱了誰。"),
                },
            },
            new QuestDef
            {
                Id = "c10_sweet", Chapter = 10, Title = "七種甜點", Desc = "維克多想做甜點給孩子們吃：一晚端出 14 份甜的菜",
                Goal = Goal.MaxStat, Key = "sweet10", Rule = "sweet", Target = 14, NightServed = true, RewardMoney = 9000, RewardItems = R("seed:strawberry", 6),
                Intro = new[]
                {
                    L("victor", "主廚。借我廚房一個晚上。不……是，請讓我在你的廚房，幫忙一個晚上。"),
                    L("victor", "Nova Dine 的菜單上，有七種甜點。每一種都賣得很好。每一種，我自己都沒有吃過。"),
                    L("town_kid", "你做甜點，可是沒有吃過？那你怎麼知道好不好吃？"),
                    N("維克多張開嘴，又閉上了。"),
                    L("kettle", "嗶！今晚端出 14 份甜的菜！給全部的小朋友！還有給維克多一份！"),
                },
                Night = new[] { N("【七種甜點】最前面的三排，全部換成了小椅子。晶語族的孩子，坐在小豆旁邊。"), L("kettle", "嗶！今晚端出 14 份甜的菜！草莓和冰莓，多備一點！") },
                Done = new[]
                {
                    N("小豆挖了一大匙，舉到維克多面前。湯匙一直在晃。"),
                    L("town_kid", "快點！要掉下去了！"),
                    N("維克多彎下腰，吃了那一口。他就這樣彎著腰，很久沒有站起來。"),
                    L("victor", "……太甜了。"), L("victor", "……再一口。"),
                },
            },
            new QuestDef
            {
                Id = "c10_last", Chapter = 10, Title = "最後一道菜", Desc = "用每個潛點的特產，做出「兩顆星球的餐桌」1 份",
                Goal = Goal.Stat, Key = "dish_planetfeast", Target = 1, RewardMoney = 12000,
                Intro = new[]
                {
                    L("kettle", "嗶……主廚，小鍋想了好久。晚宴的主菜，要用你這一路帶回來的東西做。"),
                    L("kettle", "冰湖晶蝦、晶語香草、火山鹽、峽谷沙棗、地心晶蜜——五個潛點，一盤菜。"),
                    L("kettle", "名字小鍋已經想好了：「兩顆星球的餐桌」。排進菜單，賣出一份就好！"),
                },
                Done = new[] { L("kettle", "嗶……第一個吃到的客人，哭了。小鍋也想哭，可是小鍋沒有眼淚功能。") },
            },
            new QuestDef
            {
                Id = "c10_seat", Chapter = 10, Title = "誰坐誰旁邊", Desc = "照每個人的話，排好晚宴的 3 桌座位",
                Goal = Goal.Stat, Key = "seatplan", Target = 3, RewardMoney = 7000, RewardItems = R("gold", 6),
                Intro = new[]
                {
                    L("lia", "代表團的名單來了。團長姓蘇。還有葛雷，他說他要以「朋友」的身分來。"),
                    L("lia", "座位很重要。坐錯位子，一頓飯就會變成一場會議。我開過太多那種會議了。"),
                    L("kettle", "嗶！小鍋問過每個人想坐哪裡！全部寫下來了！這次，墨水沒有糊掉！"),
                },
                Done = new[]
                {
                    L("lia", "……長老、團長、維克多、小豆，坐同一桌？"),
                    N("莉亞看著座位表，看了很久。然後，她笑了。"),
                    L("lia", "好。就這樣。如果這一桌能好好吃完一頓飯，那就什麼都談得成。"),
                },
            },
            new QuestDef
            {
                Id = "c10_rehearse", Chapter = 10, Title = "晚宴的排練", Desc = "全部的人來排練一次：一晚出餐 42 份，最多只能讓 1 位客人生氣離開",
                Goal = Goal.MaxStat, Key = "rehearsal", Rule = "calm", Target = 42, NightServed = true, RewardMoney = 10000, RewardItems = R("pearl", 2),
                Intro = new[]
                {
                    L("lia", "晚宴之前，我想排練一次。每個人坐在自己的位子上，就當作是真的。"),
                    L("town_officer", "我擬了一份流程，共二十七頁。第一頁是「微笑」。"),
                    L("kettle", "嗶！今天的目標是，沒有人等到生氣！因為排練的時候生氣，正式的時候就會緊張！"),
                },
                Night = new[] { N("【晚宴的排練】布洛克穿了一件有領子的衣服。沒有人敢說話，大家都在忍笑。"), L("kettle", "嗶！今晚出餐 42 份，最多只能讓 1 位客人生氣離開！就當作是真的！") },
                Done = new[]
                {
                    N("照流程，第二十七頁是「散場」。可是沒有人站起來。"),
                    L("town_officer", "……報告。流程已經走完了。大家為什麼不走？"),
                    L("lia", "韓副官。你也還坐著喔。"),
                    N("他低頭看了一下自己。然後，把二十七頁的流程翻過來，在背面寫：「第二十八頁：再坐一下。」"),
                },
            },
            new QuestDef
            {
                Id = "c10_guide", Chapter = 10, Title = "代表團的問題", Desc = "帶地球代表團逛 4 個地方，回答他們的問題",
                Goal = Goal.Stat, Key = "guide", Target = 4, RewardMoney = 10000,
                Intro = new[]
                {
                    L("lia", "代表團提早到了。團長姓蘇，他下船只說了一句話：「我想看看你們平常怎麼過日子。」"),
                    L("lia", "我走不開。主廚，帶他們逛一圈吧。他問什麼，你照實說就好。"),
                },
                Done = new[]
                {
                    L("lia", "蘇團長剛剛問我，餐館還缺不缺人。"),
                    L("lia", "我想他是開玩笑的。……應該是。"),
                },
            },
            new QuestDef
            {
                Id = "c10_photo", Chapter = 10, Title = "還沒有拍過的照片", Desc = "幫蘇團長拍 3 張報告要用的照片",
                Goal = Goal.Stat, Key = "groupshot", Target = 3, RewardMoney = 8000, RewardItems = R("seed:iceberry", 4),
                Intro = new[]
                {
                    L("deleg", "主廚，我的報告，第一頁要放照片。我翻了殖民地全部的檔案，找不到一張合照。"),
                    L("deleg", "有建築的，有礦坑的，有菜的。菜的照片，有兩千多張。……就是沒有大家的。"),
                    L("deleg", "你幫我拍好嗎？工作坊、溫室，還有餐館。我想讓地球看看，住在這裡的，是誰。"),
                },
                Done = new[]
                {
                    L("deleg", "第一張，兩個人在吵架，可是都在笑。第二張，主角是番茄。"),
                    N("他把第三張拿起來，對著光看了很久。"),
                    L("deleg", "第三張，我數過了。……我不用再寫人口統計那一頁了。"),
                },
            },
            new QuestDef
            {
                Id = "c10_bring", Chapter = 10, Title = "一人帶一樣", Desc = "跟 8 位居民，各拿一樣要放上晚宴餐桌的東西",
                Goal = Goal.Stat, Key = "bring", Target = 8, RewardMoney = 7000, RewardItems = R("lakeprawn", 1, "crystalherb", 1, "volcsalt", 1, "canyonfig", 1, "corehoney", 1, "meat", 10),
                Intro = new[]
                {
                    L("town_chef", "喂，主廚。晚宴的桌子很長耶，你一個人擺得滿嗎？"),
                    L("town_chef", "我們村子以前辦桌，每一家都要帶一樣東西來。帶什麼都可以，就是不能空手。"),
                    L("town_chef", "我已經跟大家說好了，每個人都準備好了。你去收就好！"),
                },
                Done = new[]
                {
                    N("你把收來的東西放在長桌上。茶、鹽、一顆螺絲、有缺口的碗、剩兩顆的糖果。"),
                    N("沒有一樣是搭配的。可是放在一起，看起來就像一張有人在等你的桌子。"),
                    L("kettle", "主廚，小鍋也有帶。……是空的杯子。這樣有人口渴的時候，就有杯子了。"),
                },
            },
            new QuestDef
            {
                Id = "c10_banquet", Chapter = 10, Title = "最終晚宴", Desc = "最終晚宴：一晚營收達到 $20000，招待地球代表團",
                Goal = Goal.MaxStat, Key = "banquet", Target = 20000, RewardMoney = 24000,
                Intro = new[]
                {
                    L("lia", "今天晚上就是晚宴了。吃完這頓飯，代表團要帶一個答案回地球。"),
                    L("gray", "我跟代表團一起來的。這次我只是客人，不寫評論。……大概吧。"),
                    L("lia", "主廚，拿出你全部的本事吧。"),
                },
                Night = new[] { N("【最終晚宴】地球代表團、晶語族、殖民地的大家，都坐進了餐館。"), L("kettle", "嗶！今晚營收 $20000！主廚，最後一晚了，加油！") },
                Done = new[] { N("晚宴結束了。可是沒有人想走。") },
            },

        };

        /// <summary>
        /// 任務清單的版本（存在旗標 qver）。每次在中間插入任務就加一版，並把新任務記進 Inserted，
        /// 舊存檔讀檔時照任務 id 換算位置（Story.Migrate）。
        /// 0／1：v0.63 以前　2：v0.64 第 1～4 章 Boss　3：v0.65 長老的託付　4：v0.66 第 2～4 章特別夜　5：v0.67 晶語族村落　6：v0.69 第 1、2 章加料　7：v0.70 第 6～8 章加料　8：v0.71 第 9、10 章加料　9：v0.72 沙暴之眼移到第 9 章最後　10：v0.73 第 3～5 章加長　11：v0.74 第 2 章加長　12：v0.75 第 1 章加長　13：v0.77 第 1 章換順序（溫室 → 補給站 → 升級 → 火把 → 行李 → 向日葵 → 活捉 → 第一次收成）　14：v0.78 主線補到 40 小時（29 個任務）
        /// </summary>
        public const int QuestVersion = 14;
        static readonly Dictionary<int, string[]> Inserted = new Dictionary<int, string[]>
        {
            { 2, new[] { "c1_worm", "c2_crab", "c3_spore", "c4_wyrm" } },
            { 3, new[] { "c5_relics" } },
            { 4, new[] { "c2_party", "c3_dinner", "c4_vip" } },
            { 5, new[] { "c3_village", "c3_wells", "c3_runes" } },
            { 6, new[] { "c1_signal", "c1_menu", "c1_panels", "c1_blackout", "c1_photo", "c1_home", "c2_lost", "c2_thirst", "c2_garden", "c2_race", "c2_rescue", "c2_council" } },
            { 7, new[] { "c6_test", "c6_swim", "c6_taste", "c6_seed", "c6_fish", "c6_berry", "c7_lamp", "c7_murals", "c7_barter", "c7_herb", "c7_invite", "c7_tour", "c8_clues", "c8_shield", "c8_vent", "c8_salt", "c8_spy", "c8_hearing" } },
            { 8, new[] { "c9_lamps", "c9_slab", "c9_radio", "c9_convoy", "c9_stew", "c9_victor", "c10_voice", "c10_echo", "c10_wells", "c10_soup", "c10_guide" } },
            { 10, new[] { "c3_pipes", "c3_scope", "c3_quake", "c3_beacon", "c3_baby", "c3_ramen", "c3_trail", "c3_song", "c4_stock", "c4_memory", "c4_oven", "c4_spicy", "c4_deliver", "c4_photo", "c4_secret", "c4_cable", "c5_hide", "c5_sweet", "c5_wave", "c5_sneak", "c5_map", "c5_hotpot", "c5_song" } },
            { 11, new[] { "c2_flag", "c2_leak", "c2_ration", "c2_sample", "c2_pipe", "c2_heater", "c2_coldnight", "c2_cover", "c2_queue", "c2_deliver", "c2_brace", "c2_crate", "c2_filter", "c2_letter", "c2_stock" } },
            { 12, new[] { "c1_dishes", "c1_net", "c1_crates", "c1_flower", "c1_seats", "c1_shift", "c1_beep", "c1_lamp", "c1_gear", "c1_sunrise", "c1_core", "c1_blast", "c1_antenna", "c1_fries", "c1_pad", "c1_bread" } },
            { 14, new[] { "c1_wall", "c1_vein", "c3_ear", "c4_ferry", "c5_hum", "c6_light", "c6_wrench", "c6_order", "c7_glyph", "c7_guard", "c7_chairs", "c7_elders", "c8_dark", "c8_fuse", "c8_scrap", "c8_names", "c8_mask", "c9_dig", "c9_wind", "c9_watch", "c10_rope", "c10_small", "c10_sweet", "c10_bring", "c10_seat", "c10_rehearse", "c10_photo", "c8_ember", "c9_rain" } },
        };

        /// <summary>某一版存檔看到的任務順序。</summary>
        public static string[] QuestIdsAt(int ver)
        {
            var skip = new HashSet<string>();
            foreach (var kv in Inserted) if (kv.Key > ver) foreach (var id in kv.Value) skip.Add(id);
            var ids = Quests.Where(q => !skip.Contains(q.Id)).Select(q => q.Id).ToList();
            if (ver < 13) // v0.77 以前的第 1 章順序：活捉 → 溫室 → 行李 → 收成 → 向日葵 → 第一份菜單 → 補給站 → 升級……日出 → 火把
            {
                MoveAfter(ids, "c1_net", "c1_signal");
                MoveAfter(ids, "c1_crates", "c1_farm");
                MoveAfter(ids, "c1_flower", "c1_harvest");
                MoveAfter(ids, "c1_supply", ids.Contains("c1_menu") ? "c1_menu" : "c1_harvest");
                MoveAfter(ids, "c1_gear", "c1_supply");
                MoveAfter(ids, "c1_lamp", "c1_sunrise");
            }
            if (ver < 9 && ids.Remove("c9_eye")) // v0.72 以前，沙暴之眼排在「一鍋湯」（更早是「救災之夜」）前面
            {
                int at = ids.IndexOf("c9_stew");
                ids.Insert(at >= 0 ? at : ids.IndexOf("c9_relief"), "c9_eye");
            }
            return ids.ToArray();
        }

        static void MoveAfter(List<string> ids, string id, string after)
        {
            if (!ids.Contains(after) || !ids.Remove(id)) return;
            ids.Insert(ids.IndexOf(after) + 1, id);
        }

        /// <summary>v0.77 換順序：舊存檔做到一半的位置，接到新順序裡第一個還沒做的任務（已經做完的會直接達成）。</summary>
        public static string MovedTo(string id, int ver)
        {
            if (ver >= 13) return id;
            if (id == "c1_net") return "c1_farm";
            if (id == "c1_crates" || id == "c1_harvest" || id == "c1_flower" || id == "c1_menu") return "c1_supply";
            if (id == "c1_lamp") return "c1_mine";
            return id;
        }

        /// <summary>結局名稱（v0.71：台詞、條件、播放都在 Endings）。</summary>
        public static string EndingName(int e) { return "結局　" + Endings.Name(e); }

        // ---------------------------------------------------------------- 閒聊（沒有劇情時和 NPC 說話）

        /// <summary>v0.72：一句閒聊，第幾章到第幾章會講；Need＝還要符合的條件（人來了、東西蓋好了、還沒解決……）。</summary>
        class Chat { public string Npc, Text; public int From, To; public System.Func<bool> Need; }
        static Chat C(string npc, int from, int to, string text, System.Func<bool> need = null) { return new Chat { Npc = npc, From = from, To = to, Text = text, Need = need }; }
        const int End = 11; // 看完結局之後

        static readonly Chat[] chats =
        {
            C("lia", 1, 2, "殖民地的每一份補給都很珍貴。你的廚房，是大家撐下去的理由。"),
            C("lia", 1, 3, "我每天早上都會巡一次小鎮。今天的天空，紅得跟昨天一樣。"),
            C("lia", 3, 5, "地球的回覆越來越客氣了。都是你的功勞。"),
            C("lia", 3, 4, "米拉那邊的研究……老實說，我有點擔心。", () => Colony.Arrived("mira")),
            C("lia", 5, 5, "慶典的事交給我。你只要想菜單就好。"),
            C("lia", 6, 7, "以前，地圖上只有赤岩。現在我每個禮拜都要換一張新的。"),
            C("lia", 6, 7, "Nova Dine 的傳單，我都拿來當便條紙。紙質很好。"),
            C("lia", 8, 8, "阿德的工作，我先頂著。……他的咖啡杯，我放在原來的位子。", () => Story.AdeAway),
            C("lia", 9, 9, "我每天早上都點一次名。一個都沒有少。", () => Story.Storm),
            C("lia", 9, 9, "風聲聽久了，反而睡得著。……騙你的。", () => Story.Storm),
            C("lia", 10, 10, "不管大家怎麼選，我都會站在你旁邊。"),
            C("lia", End, End, "赤岩會一直在這裡。你也是。"),
            C("lia", End, End, "有空來指揮中心喝杯熱可可吧，雖然是粉泡的。"),

            C("ade", 1, 3, "鐵礦、銅礦、鈦礦！有礦就有建築，有建築就有未來！"),
            C("ade", 1, 4, "荒地裡有些廢料堆，撿回來的金屬也能用喔。"),
            C("ade", 3, 5, "精煉廠的爐子我調了三天三夜。你聞得到焦味嗎？那是成功的味道。", () => Story.IsDone("c3_refinery")),
            C("ade", 3, 7, "下次挖到金礦先給我看一眼，就看一眼。"),
            C("ade", 5, 7, "我在想下一棟要蓋什麼……火星遊樂園怎麼樣？"),
            C("ade", 5, 7, "通訊塔現在每天都收到地球的訂位信，好扯。"),
            C("ade", 9, 9, "通訊塔歪了七度。我量過了，剛剛好七度。等風停，我就爬上去扶正它。", () => Story.Storm),
            C("ade", 9, 9, "防護罩的洞，我和芮塔一個一個在補。她說我補得很醜。", () => Story.Storm),
            C("ade", 10, 10, "全殖民地的螺絲，我都檢查過一遍了。……沒事做的時候，我手會癢。"),
            C("ade", End, End, "火星遊樂園的設計圖，我畫好了！莉亞說，先蓋廁所。"),
            C("ade", End, End, "下次挖到金礦先給我看一眼，就看一眼。"),

            C("mira", 3, 4, "地底的微生物會發光，你看過嗎？很漂亮的。"),
            C("mira", 3, 5, "我在實驗室養了一些火星菇，它們長得比地球的快。"),
            C("mira", 3, 7, "7.3 秒……我現在連作夢都在數這個節奏。", () => Story.IsDone("c3_microbe")),
            C("mira", 4, 7, "結晶裡的水，比地表的冰還要乾淨。"),
            C("mira", 6, 8, "我每天都會去確認它的心跳。今天也很平穩。"),
            C("mira", 9, 9, "它今天跳得比昨天快一點點。……希望是我數錯了。"),
            C("mira", 9, 9, "風把實驗室的窗戶吹得一直響。我在算，每兩聲中間隔幾秒。", () => Story.Storm),
            C("mira", 10, 10, "我把錄音放給艾克斯聽。他第一次，什麼話都沒有說。", () => !Story.IsDone("c10_shadow")),
            C("mira", 10, 10, "回到 7.3 秒了。我昨天晚上，終於睡了八個小時。", () => Story.IsDone("c10_shadow")),
            C("mira", End, End, "謝謝你陪我走到最深的地方。"),
            C("mira", End, End, "我在寫一本書。第一句是：「它一直都活著。」"),

            // v0.77：第 1 章只有你和小鍋，話多一點
            C("kettle", 1, 1, "從著陸艙走到餐館，主廚要三十四步。小鍋要九十一步。小鍋數過了！"),
            C("kettle", 1, 1, "今天的沙子也是紅色的。小鍋每天都會確認一次，以防萬一。"),
            C("kettle", 1, 1, "這裡只有主廚和小鍋。可是小鍋還是把「請排隊」的牌子掛好了！"),
            C("kettle", 1, 1, "勘測隊有人問，湯可不可以裝在太空衣裡帶走。小鍋查了說明書。不可以。", () => Story.IsDone("c1_serve")),
            C("kettle", 1, 1, "隊長吃飯的時候都不說話。小鍋去看了他的碗。碗是空的！", () => Story.IsDone("c1_serve")),
            C("kettle", 1, 1, "小鍋現在洗盤子，都會先翻過來看一下背面。", () => Story.IsDone("c1_dishes")),
            C("kettle", 1, 1, "先驅者七號在火星上只說了三天的話。小鍋每天多說一點，把它的份也說完。", () => Story.IsDone("c1_signal")),
            C("kettle", 1, 1, "溫室裡的草，踩下去會自己彈回來。小鍋今天踩了四十次。", () => GameState.Has("farm")),
            C("kettle", 1, 1, "小鐵盒的紙條，小鍋收在抽屜最裡面。那裡不會沾到油。", () => Story.IsDone("c1_crates")),
            C("kettle", 1, 1, "今天的向日葵報告：長高一公分！小鍋蹲下來看，就更高了！", () => Story.IsDone("c1_flower")),
            C("kettle", 1, 1, "嗶嗶嗶。小鍋每天早上都會先叫三聲，確定都還在。", () => Story.IsDone("c1_beep")),
            C("kettle", 1, 1, "昨天晚上，小鍋把「早安」打開來看了一下。只有一下下。", () => Story.IsDone("c1_sunrise")),
            C("kettle", 1, 1, "湯已經熱好了。……小鍋沒有在等主廚。只是剛好。", () => Story.IsDone("c1_lamp")),
            C("kettle", 1, 1, "地球的早安，要好幾分鐘才會到。因為很遠，不是因為不想回！", () => Story.IsDone("c1_antenna")),
            C("kettle", 1, 1, "大麵團今天又長大了。它不會說話，可是很會聽。", () => Story.IsDone("c1_bread")),
            C("kettle", 2, 3, "小鍋現在認得每一個人的腳步聲。小禾的最輕，她怕踩到菜。", () => Colony.Arrived("farmer")),
            C("kettle", 2, 5, "排隊的人變多了！「請排隊」的牌子，終於派上用場了！"),
            C("kettle", 3, 6, "咕嚕會把碗舔得很乾淨。小鍋還是有再洗一次。", () => Colony.Arrived("alien")),
            C("kettle", 4, End, "小鍋想幫大家最喜歡的菜排名。第一名有四十一個。"),
            C("kettle", 6, End, "小鍋每天都會多熱一碗湯。給最晚回來的那個人。"),
            C("kettle", 1, 2, "嗶！今天的菜單是什麼？小鍋已經熱好鍋子了！"),
            C("kettle", 1, 4, "嗶嗶！冷藏庫的食材記得早上確認一下喔！"),
            C("kettle", 2, 6, "小鍋發現，客人吃到喜歡的菜時，聲望會跳得特別高！"),
            C("kettle", 4, 4, "嗶！評論家先生來了之後，小鍋每天擦盤子擦到發亮！", () => Colony.Arrived("gray")),
            C("kettle", 5, End, "嗶嗶～小鍋覺得，火星是全宇宙最好吃的星球！"),
            C("kettle", 7, 7, "晶語族的客人喝湯都沒有聲音。小鍋喜歡有聲音的！可是小鍋很有禮貌，沒有說。"),
            C("kettle", 8, 8, "阿德的位子，小鍋每天都有擦。", () => Story.AdeAway),
            C("kettle", 9, 9, "嗶。外面在吹沙子，鍋子裡在冒泡泡。小鍋比較喜歡泡泡。", () => Story.Storm),
            C("kettle", 10, 10, "晚宴的桌布，小鍋燙好了。燙了四次。"),
            C("kettle", 1, End, "今天也要開店喔，主廚！"),

            C("gray", 4, 4, "一道好菜，是讓人想再回來的菜。"),
            C("gray", 4, 4, "我在地球吃過三千家餐廳。這裡是第一家，讓我忘記拿筆的。"),
            C("gray", 10, 10, "我答應過，會再來的。那道會唱歌的聖代，還在菜單上吧？"),
            C("gray", End, End, "下次來，我還要點那道會唱歌的聖代。"),
            C("gray", End, End, "我的新書書名叫《紅色星球的餐桌》。你是第一章。"),
        };

        public static Line Chatter(string npc, int chapter, int day)
        {
            if (npc == "elder") return Village.ElderChatter(); // v0.67
            if (Story.AllDone && Story.Ending != 0) chapter = End;
            var lines = chats.Where(c => c.Npc == npc && chapter >= c.From && chapter <= c.To && (c.Need == null || c.Need())).ToArray();
            return new Line { Speaker = npc, Text = lines.Length == 0 ? "……" : lines[(day + npc.Length) % lines.Length].Text };
        }

        public static readonly Line[] AfterEnding =
        {
            L("kettle", "嗶！不過殖民地的肚子明天還是會餓的！主廚，明天也要開店喔！"),
            N("遊戲會繼續，你可以繼續種田、探勘、經營餐館。"),
        };
    }
}
