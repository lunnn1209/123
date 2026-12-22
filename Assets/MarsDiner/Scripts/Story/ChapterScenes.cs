using System.Collections.Generic;

namespace MarsDiner
{
    /// <summary>
    /// 章節開頭／結尾的大頭像過場（v0.43，照《火星餐館 過場與信任劇情大綱》）。
    /// 開頭：進入這章第一個任務前播（在章節卡片後面）。結尾：回報這章最後一個任務後播（結尾卡片「第 N 章　完」放在最後）。
    /// 播過的記在 Flags（cs_c&lt;N&gt;_start／cs_c&lt;N&gt;_end），讀檔不重播；暫停選單的「回顧過場」可以重看。
    /// v0.63：第 6～10 章的任務接上了；第 10 章結尾就是結局三選一（Story 的 finale）。
    /// </summary>
    public static class ChapterScenes
    {
        static Line L(string sp, string text) { return new Line { Speaker = sp, Text = text }; }
        static Line N(string text) { return new Line { Speaker = null, Text = text }; }

        /// <summary>第 1 章開頭沿用 StoryData.Opening（最後補了 7.3 秒震動的伏筆），所以這裡是空的。</summary>
        public static readonly Dictionary<int, Line[]> Start = new Dictionary<int, Line[]>
        {
            { 1, new Line[0] },
            { 2, new[]
                {
                    N("清晨，第一艘移民船降落在赤岩。艙門打開，紅色的沙被吹了起來。"),
                    L("kettle", "嗶嗶嗶！來了來了！小鍋數到……二十三個人！"),
                    N("一個抱著種子箱的女孩第一個跳下來，蹲下去摸了摸紅土。"),
                    L("town_farmer", "……可以種。這裡的土，可以種。"),
                    N("走在最後面的女人站在餐館前面，看了很久。"),
                    N("然後，她朝你走了過來。"),
                } },
            { 3, new[]
                {
                    N("指揮中心的螢幕亮了。訊號從地球傳來，畫面有一點延遲。"),
                    L("mira", "莉亞指揮官、主廚，我是米拉，地球的生物學家。你們寄回來的發光微生物，我分析完了。"),
                    L("mira", "不同地點採到的樣本……閃爍的週期全部都是 7.3 秒。一秒都不差。"),
                    L("lia", "7.3 秒……布洛克說，岩層的震動也是這個節奏。"),
                    L("mira", "有什麼東西，在發出訊號。我想親自去火星看看。"),
                    L("lia", "那就來吧。我們會準備好實驗室——還有工程師要用的工作坊。"),
                } },
            { 4, new[]
                {
                    N("地球的新聞頻道，第一次提到了火星。"),
                    N("「……據悉，火星赤岩殖民地有一間餐館，每晚座無虛席。」"),
                    L("kettle", "嗶嗶！主廚！我們上新聞了！小鍋的圍裙有入鏡嗎？！"),
                    N("同一天，一封印著金色餐叉的信寄到了餐館。"),
                    L("lia", "是葛雷的訂位信。……地球最挑剔的舌頭，要來了。"),
                    L("kettle", "嗶……小鍋要開始練習擺盤了。"),
                } },
            { 5, new[]
                {
                    N("葛雷的報導出來以後，報名移民火星的人多了十倍。"),
                    L("lia", "第一批家庭要來了。有孩子，就得有學校。"),
                    L("lia", "還有……地球公司要派一位「聯絡官」過來。說是協助管理。"),
                    L("kettle", "嗶？協助管理？小鍋的廚房也要被管理嗎？"),
                    L("lia", "我也不知道他們想要什麼。……總之，先把學校蓋起來吧。"),
                    N("莉亞說完，把一封沒回覆的加密郵件，拖進了資料夾最底下。"),
                } },
            { 6, new[]
                {
                    N("芮塔和阿德吵了三天，探勘車終於修好了。"),
                    L("town_mechanic", "我說了要換軸承，你偏要焊！……算了，能動就好。"),
                    L("ade", "北極冰冠！主廚，地圖上第一次多了一塊新的地方！"),
                    N("同一天下午，一艘銀色的太空船降落在殖民地外。船身上寫著「Nova Dine」。"),
                    L("victor", "你就是那間火星餐館的主廚？我是維克多，Nova Dine 的負責人。"),
                    N("他把一份合約放在吧台上，推到你面前。"),
                    L("victor", "收購。開個價吧。"),
                    N("你沒有看合約，把它推了回去。"),
                } },
            { 7, new[]
                {
                    N("咕嚕第一次在大白天衝上地表，身後跟著長老。"),
                    L("town_alien", "主廚！主廚！村子的井……一口一口熄掉了！"),
                    L("elder", "神殿下面的守衛，醒了。它在吃掉光。"),
                    L("elder", "沒有光，晶語族活不下去。地表的主廚——請你幫我們。"),
                    L("lia", "主廚，殖民地這邊我顧著。去吧。"),
                    L("kettle", "嗶！小鍋幫你把便當裝好了！"),
                } },
            { 8, new[]
                {
                    N("補給船到了。打開香料箱，裡面裝的全是沙子。"),
                    N("現場找到一把工作坊的扳手，上面刻著阿德的名字。"),
                    L("lia", "地球公司要求阿德停職調查。……我只能照辦。"),
                    L("town_mechanic", "開什麼玩笑！他連一顆螺絲都捨不得亂丟，怎麼可能去破壞補給！"),
                    L("ade", "……沒關係，芮塔。我相信主廚會查清楚的。"),
                    N("芮塔把扳手摔在地上，頭也不回地走了。"),
                } },
            { 9, new[]
                {
                    N("氣象站響起了全球沙暴警報。這一次，沙暴會吹上一整個火星年。"),
                    N("地球的補給中斷了。太陽能板蓋滿了沙。"),
                    L("lia", "所有人到指揮中心集合。從今天開始，實施配給制度。"),
                    L("lia", "……主廚。餐館撐得住嗎？"),
                    L("kettle", "嗶。冷藏庫的庫存，小鍋全部算過了。"),
                    L("kettle", "只要主廚還在，大家就不會餓。"),
                } },
            { 10, new[]
                {
                    L("lia", "地球的代表團下個月抵達。他們要親自來決定殖民地的未來。"),
                    L("elder", "心醒過來之前，會先長出「影子」。"),
                    L("elder", "不把影子趕走，整顆星球的地底，都會塌下去。"),
                    L("kettle", "嗶……主廚，你要下去嗎？"),
                    N("你把每一個潛點帶回來的食材都裝進背包，朝岩床以下走去。"),
                    L("town_kid", "主廚！一定要回來喔！晚宴還要吃我的番茄湯！"),
                } },
        };

        public static readonly Dictionary<int, Line[]> End = new Dictionary<int, Line[]>
        {
            { 1, new[]
                {
                    N("夜深了。你站在餐館門口，回頭看著這片紅色的平原。"),
                    N("一間餐館、一座溫室、一個補給站、兩間宿舍——五棟建築，孤零零地亮著燈。"),
                    L("kettle", "主廚，你知道嗎？小鍋的資料庫裡，從來沒有人在火星開過餐館。"),
                    L("kettle", "所以我們是第一個！明天開始，這裡就不只有我們兩個了！"),
                    N("著陸艙的感測器又跳了一下。7.3 秒一次，規律得像心跳。"),
                    L("kettle", "……嗶？一定是感測器壞了。小鍋明天修。晚安，主廚！"),
                } },
            { 2, new[]
                {
                    N("那天晚上，殖民地辦了第一場慶功宴。餐館裡擠滿了人。"),
                    L("kettle", "嗶！地球美食頻道說，第一場轉播破一百人在看了！大家都在看火星的晚餐！"),
                    L("lia", "主廚。殖民地的事交給我，你專心當主廚就好。"),
                    L("lia", "……謝謝你。在我來之前，你一個人把這裡撐起來了。"),
                    N("深夜，所有人都睡了。只有布洛克蹲在氣閘口，把耳朵貼在岩壁上。"),
                    L("town_miner", "……岩層在響。"),
                    L("town_miner", "很規律。……不像是地震。"),
                } },
            { 3, new[]
                {
                    N("那天晚上，咕嚕沒有像平常一樣大聲點菜。他一個人坐在角落，很久都沒說話。"),
                    L("town_alien", "主廚……咕嚕有一件事，一直沒說。"),
                    L("town_alien", "我不是從星星來的。我的家，在菌洞層更下面。我們叫自己「晶語族」。"),
                    L("town_alien", "以前騙大家，是怕嚇到你們。可是主廚的菜……讓我覺得可以說實話了。"),
                    N("第二天晚上，咕嚕帶著一位很老很老的晶語族，走進了餐館。"),
                    L("elder", "……地表的食物。很久很久，沒有吃過了。"),
                    N("長老吃完最後一口，把手掌貼在桌面上，閉上眼睛。"),
                    L("elder", "心，在跳。"),
                } },
            { 4, new[]
                {
                    N("一週後，葛雷的報導登上了地球的頭條。"),
                    N("標題是《紅色星球的餐桌》。評分欄只有兩個字：三星。"),
                    L("kettle", "三、三星？！小鍋要把這份報紙裱起來，掛在廚房！"),
                    N("那天深夜，指揮中心只剩莉亞一個人。"),
                    N("她收到一封加密郵件。寄件人是地球的一家公司。"),
                    N("莉亞讀完，把螢幕關掉，在黑暗裡坐了很久。"),
                } },
            { 5, new[]
                {
                    N("火星之心慶典那一晚，餐館的門一直開著。"),
                    N("晶語族的村民第一次走上地表，和殖民地的人坐在同一張長桌。"),
                    N("你把從深淵帶回來的心跳碎片，放在桌子的正中央。"),
                    N("碎片亮了一下。過了 7.3 秒，又亮了一下。"),
                    L("elder", "它在醒來。"),
                    L("town_alien", "長老說，很久以前，心也是這樣亮著的。那時候，我們住在地表。"),
                    N("宴會散場後，通訊室的燈還亮著。"),
                    N("韓副官把碎片的照片傳進地球公司的頻道。他的手指停在送出鍵上很久，才按下去。"),
                } },
            { 6, new[]
                {
                    L("victor", "……有意思。這次算你贏。"),
                    L("victor", "不過 Nova Dine 從來不只來一次。我們還會再見的，主廚。"),
                    L("kettle", "嗶！小鍋把他的合約拿去墊桌腳了！"),
                    N("那天夜裡，探勘隊從冰下湖回來。芮塔遞給你一張照片。"),
                    L("town_mechanic", "湖底的岩壁上刻著東西。你看——跟咕嚕村子裡的符文，一模一樣。"),
                    L("mira", "晶語族……以前也住在地表？"),
                } },
            { 7, new[]
                {
                    N("六件遺物歸位，守衛機兵停了下來。神殿的壁畫，一格一格亮起。"),
                    N("很久很久以前，晶語族住在地表。火星變冷之後，他們才躲進了地底。"),
                    L("elder", "火星之心，是祖先留下來的。它醒來的時候，星球會重新變暖。"),
                    L("mira", "所以那個 7.3 秒的訊號……是火星在慢慢醒過來。"),
                    N("祭典的那一夜之後，晶語族的村民第一次結伴爬上地表，走進了殖民地。"),
                    L("town_alien", "主廚，歡迎我們回家，好嗎？"),
                } },
            { 8, new[]
                {
                    N("熔岩管深處，你找到一台燒焦的無人機。機身上印著 Nova Dine 的標誌。"),
                    N("飛行紀錄裡，清清楚楚地寫著它破壞補給船的時間。"),
                    L("town_officer", "……這是公司內部的通訊紀錄。指令是維克多下的。"),
                    L("town_officer", "依照守則，我應該站在公司那一邊。但守則裡沒有一條，要我出賣朋友。"),
                    N("料理對決，你贏了維克多本人。"),
                    L("ade", "我回來了！工作坊的扳手都還在吧？芮塔，你沒把它們弄亂吧？"),
                    L("town_mechanic", "……笨蛋。歡迎回來。"),
                } },
            { 9, new[]
                {
                    N("第十四天，沙暴終於散了。"),
                    N("救災之夜，餐館餵飽了八十個人。連困在殖民地外的 Nova Dine 員工，也被請進來吃了一碗熱湯。"),
                    L("town_traveler", "……你看。藍色的夕陽。"),
                    L("town_traveler", "我好像，不走了。"),
                    N("那天夜裡，布洛克又把耳朵貼在岩壁上。"),
                    L("town_miner", "……不對。不是 7.3 秒了。又快，又亂。"),
                    L("mira", "火星之心……出事了。"),
                } },
            { 10, new[]
                {
                    N("影子散去了。火星之心穩穩地亮著，不再慌亂。"),
                    N("那天晚上，你用每一個潛點的食材，做出了最後一道菜。"),
                    N("地球的代表、晶語族的村民、殖民地的大家——第一次坐在同一張桌子旁。"),
                    L("lia", "主廚，地球在問：火星的地底，到底有什麼。"),
                    L("elder", "地表的主廚，你為我們做了這麼多。這一次，由你決定。"),
                    new Line { Speaker = "you", Text = "（要怎麼做？）", Choices = new[] { "公開：向地球公開晶語族和火星之心", "守密：把祕密留在火星", "回到地表：讓晶語族搬回地表一起生活" }, ChoiceFlag = "ending10" },
                } },
        };

        // ---------------------------------------------------------------- 第 10 章結局（v0.63 接上）

        public static readonly Line[] Ending10A =
        {
            N("你向地球公開了晶語族和火星之心。"),
            N("一年後，第一班「地球—火星」的定期航線開通了。"),
            L("gray", "我的新書第二集，寫的是晶語族的料理。賣得比第一集還好。"),
            L("lia", "兩顆星球，現在是鄰居了。"),
            N("結局Ａ　兩顆星球的餐桌"),
        };

        public static readonly Line[] Ending10B =
        {
            N("你們決定把祕密留在火星。報告上只寫著：「地底蘊藏豐富的冰與礦產。」"),
            N("晶語族繼續安靜地生活在地底。每週一次，他們會走上地表，到餐館吃一頓飯。"),
            L("elder", "謝謝你，守住了我們。"),
            L("lia", "這是赤岩的家人才知道的事。"),
            N("結局Ｂ　守護心跳的人"),
        };

        public static readonly Line[] Ending10C =
        {
            N("晶語族決定搬回地表。"),
            N("一年後，赤岩殖民地旁邊多了一座發著微光的新村子。荒地上，古老的灌溉溝重新流進了水。"),
            L("town_alien", "主廚！從今天開始，我每天都可以曬太陽了！"),
            L("elder", "祖先離開的地方，我們回來了。"),
            N("結局Ｃ　回到地表的人"),
        };

        /// <summary>尾聲：一年後的餐館。信任 8 顆心以上的居民各有一句近況。</summary>
        public static readonly Dictionary<string, string> EpilogueLines = new Dictionary<string, string>
        {
            { "chef", "鍋巴在隔壁開了第二間餐館。每週一次，他還是會來找你比賽。" },
            { "miner", "布洛克收了兩個徒弟。他教他們的第一件事是：一個都不能留下。" },
            { "alien", "咕嚕每天都是餐館的第一個客人。今天也是。" },
            { "farmer", "小禾的荒地古田，今年長出了第一片麥浪。" },
            { "bot", "叮咚的「朋友」資料夾，又多了三百張照片。" },
            { "mechanic", "芮塔和阿德還是每天在吵架。工作坊的機器，從來沒有壞過。" },
            { "traveler", "諾亞的旅行日記停在火星那一頁。他說，這是最長的一章。" },
            { "officer", "韓副官的守則現在有八十四條。最後一條是他自己寫的。" },
            { "scientist", "艾克斯博士在學校教晶語族的搖籃曲。全班都唱得很好。" },
            { "kid", "小豆的番茄湯，成了餐館菜單上的固定菜色。" },
        };

        public static Line[] Epilogue()
        {
            var list = new List<Line> { N("一年後的火星餐館。") };
            foreach (var kv in EpilogueLines)
                if (TownsfolkData.Hearts(kv.Key) >= 8) list.Add(N(kv.Value));
            list.Add(N("感謝遊玩《火星餐館》。"));
            return list.ToArray();
        }

        // ---------------------------------------------------------------- 播放與回顧

        /// <summary>除錯跳章：把跳過的章節標成看過。</summary>
        public static void Mark(int ch) { GameState.Flags["cs_c" + ch + "_start"] = 1; GameState.Flags["cs_c" + ch + "_end"] = 1; }

        public static bool Seen(int ch, bool end) { return GameState.Flag("cs_c" + ch + (end ? "_end" : "_start")) > 0; }

        /// <summary>回顧清單：看過的，或舊存檔已經走過的章節（目前這章的開頭、之前各章的開頭和結尾）。只列有任務的章節。</summary>
        public static bool CanReplay(int ch, bool end)
        {
            if (!System.Array.Exists(StoryData.Quests, q => q.Chapter == ch)) return false;
            if (Seen(ch, end)) return true;
            if (GameState.Flag("opening") == 0) return false;
            int cur = Story.AllDone ? 99 : Story.Chapter;
            return end ? ch < cur : ch <= cur;
        }

        /// <summary>章節開頭：卡片＋過場台詞（沒播過才加台詞）。</summary>
        public static void AddStart(List<Line> lines, int ch)
        {
            lines.Add(Cinematic.ChapterStart(ch));
            Line[] s;
            if (!Seen(ch, false) && Start.TryGetValue(ch, out s)) lines.AddRange(s);
            GameState.Flags["cs_c" + ch + "_start"] = 1;
        }

        /// <summary>章節結尾：過場台詞（沒播過才加）＋「第 N 章　完」卡片。</summary>
        public static void AddEnd(List<Line> lines, int ch)
        {
            if (ch == 10) return; // v0.63：第 10 章結尾就是結局選擇，選完才放「第十章　完」（StoryData.EndingLines）
            Line[] s;
            if (!Seen(ch, true) && End.TryGetValue(ch, out s)) lines.AddRange(s);
            lines.Add(Cinematic.ChapterEnd(ch));
            GameState.Flags["cs_c" + ch + "_end"] = 1;
        }

        /// <summary>回顧用：整段（卡片＋台詞）。</summary>
        public static Line[] Replay(int ch, bool end)
        {
            var list = new List<Line>();
            Line[] s;
            if (end)
            {
                if (End.TryGetValue(ch, out s)) list.AddRange(System.Array.FindAll(s, l => l.Choices == null));
                list.Add(Cinematic.ChapterEnd(ch));
            }
            else
            {
                list.Add(Cinematic.ChapterStart(ch));
                if (ch == 1) list.AddRange(StoryData.Opening);
                else if (Start.TryGetValue(ch, out s)) list.AddRange(s);
            }
            return list.ToArray();
        }
    }
}
