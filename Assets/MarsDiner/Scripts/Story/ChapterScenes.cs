using System.Collections.Generic;

namespace MarsDiner
{
    /// <summary>
    /// 章節開頭／結尾的大頭像過場（v0.43，照《火星餐館 過場與信任劇情大綱》）。
    /// 開頭：進入這章第一個任務前播（在章節卡片後面）。結尾：回報這章最後一個任務後播（結尾卡片「第 N 章　完」放在最後）。
    /// 播過的記在 Flags（cs_c&lt;N&gt;_start／cs_c&lt;N&gt;_end），讀檔不重播；暫停選單的「回顧過場」可以重看。
    /// v0.63：第 6～10 章的任務接上了；第 10 章結尾就是選結局（Endings）。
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
                    N("船員放下四根銀色的柱子。嗡的一聲，一層淡淡的光，罩住了整座殖民地。"),
                    L("kettle", "嗶！是防護罩！裡面有空氣，不用戴頭盔也可以走路！可是出了圍牆就沒有喔！"),
                    N("一個抱著種子箱的女孩第一個跳下來，蹲下去摸了摸紅土。"),
                    L("town_farmer", "……可以種。這裡的土，可以種。"),
                    N("走在最後面的女人站在餐館前面，看了很久。"),
                    N("然後，她朝你走了過來。"),
                } },
            { 3, new[]
                {
                    N("指揮中心的螢幕亮了。訊號從地球傳來，畫面有一點延遲。"),
                    L("mira", "莉亞指揮官、主廚，我是米拉，地球的生物學家。你們傳回來的地底影片，我看了一整個晚上。"),
                    L("mira", "那些發光的微生物，一閃一閃的……我總覺得太整齊了。可是影片太模糊，我數不出來。"),
                    L("lia", "整齊？……布洛克也說過，岩層的震動很規律。"),
                    L("mira", "連岩層也是？我想親自去火星看看。"),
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
                    N("一大早，咕嚕衝進餐館，跑到鞋子都掉了一隻。長老扶著門框，跟在他後面。"),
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
                    N("地球的補給中斷了。太陽能板蓋滿了沙。風太大，防護罩破了好幾個洞。"),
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
                    L("kettle", "嗶……主廚，我們要下去嗎？"),
                    L("lia", "要。可是在那之前，有一件事，我得先跟你說。"),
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
                    L("kettle", "……嗶。跟先驅者七號錄到的一樣。小鍋明天再查一次。晚安，主廚！"),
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
                    N("那天晚上，咕嚕扶著長老，一步一步走進了餐館。整間店都安靜了下來。"),
                    L("kettle", "歡、歡迎光臨！小鍋幫您把椅子擦過三遍了！"),
                    L("town_alien", "長老，這個是番茄，紅色的那個。這個是湯，要吹一吹。"),
                    L("elder", "……地表的食物。奶奶的奶奶，唱歌給我聽過。原來，是這個味道。"),
                    N("長老吃完最後一口，把手掌貼在桌面上，閉上眼睛。"),
                    L("elder", "心，在跳。"),
                } },
            { 4, new[]
                {
                    N("葛雷的報導，登上了地球的頭條。"),
                    N("標題是《紅色星球的餐桌》。評分欄只有兩個字：三星。"),
                    L("kettle", "三、三星？！小鍋要把這份報紙裱起來，掛在廚房！"),
                    N("那天深夜，指揮中心只剩莉亞一個人。"),
                    N("她收到一封加密郵件。寄件人是地球的一家公司。"),
                    N("莉亞讀完，把螢幕關掉，在黑暗裡坐了很久。"),
                } },
            { 5, new[]
                {
                    N("火星之心慶典那一晚，餐館的門一直開著。"),
                    N("晶語族的村民把斗篷掛在門口，和殖民地的人坐在同一張長桌。這一次，沒有人把發光的手藏起來。"),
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
                    L("mira", "長老說的是真的……他們的祖先，從這裡走過。而且，不只赤岩。整顆火星，到處都有他們的家。"),
                } },
            { 7, new[]
                {
                    N("祭典的火光，照在牆上那三幅畫上面。河、冰，還有心。"),
                    N("很久很久以前，晶語族住在地表。火星變冷之後，他們跟著心的溫度，躲進了地底。"),
                    L("elder", "祖先說，心會睡很久、很久。它醒來的時候，星球會重新變暖。"),
                    L("mira", "所以那個 7.3 秒的訊號……是火星在慢慢醒過來。"),
                    N("祭典結束了，晶語族的村民沒有急著回去。他們坐在廣場上，一直等到太陽升起來。"),
                    L("town_alien", "主廚，歡迎我們回家，好嗎？"),
                } },
            { 8, new[]
                {
                    N("最後一位客人離開的時候，計分板停在你這一邊。維克多解下圍裙，摺得整整齊齊，放在吧台上。旁邊，是補給航線的合約。"),
                    L("victor", "……火山鹽。我吃得出來。我年輕的時候，也想做這種菜。"),
                    L("victor", "我會去道歉。親自去。"),
                    L("town_officer", "主廚，那份飛行紀錄，是我交給調查員的正本。"),
                    L("town_officer", "依照守則，我應該站在公司那一邊。但守則裡沒有一條，要我出賣朋友。"),
                    N("第二天早上，撤銷停職的公文到了。"),
                    L("ade", "我回來了！工作坊的扳手都還在吧？芮塔，你沒把它們弄亂吧？"),
                    L("town_mechanic", "……笨蛋。歡迎回來。"),
                } },
            { 9, new[]
                {
                    N("沙暴，終於散了。"),
                    N("大家從餐館走出來，抬頭看了很久。連 Nova Dine 的員工，也捧著沒喝完的湯，站在門口。"),
                    L("town_traveler", "……你看。藍色的夕陽。"),
                    L("town_traveler", "我好像，不走了。"),
                    N("那天夜裡，布洛克又把耳朵貼在岩壁上。"),
                    L("town_miner", "……不對。不是 7.3 秒了。又快，又亂。"),
                    L("mira", "火星之心……出事了。"),
                } },
            { 10, Endings.Table }, // v0.71：選擇和四個結局在 Endings
        };

        // ---------------------------------------------------------------- 尾聲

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
            { "officer", "韓副官的守則，現在有九十條了。後面那幾條，全部跟吃飯有關。" },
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
            if (ch == 10) return; // v0.63：第 10 章結尾就是結局選擇，選完才放「第十章　完」（Endings.Lines）
            Line[] s;
            if (!Seen(ch, true) && End.TryGetValue(ch, out s))
            {
                lines.AddRange(s);
                var why = WhyLine();
                if (ch == 1 && why != null) lines.Insert(lines.Count - 2, why);
            }
            lines.Add(Cinematic.ChapterEnd(ch));
            GameState.Flags["cs_c" + ch + "_end"] = 1;
        }

        /// <summary>v0.75：看日出那天說過的「為什麼要來火星」（沒說過就沒有這一句）。</summary>
        static Line WhyLine()
        {
            switch (GameState.Flag("why"))
            {
                case 1: return L("kettle", "主廚說過，想煮給很遠很遠的人吃。明天，很遠的人就要來吃飯了！");
                case 2: return L("kettle", "主廚說過，是因為還沒有人來過。明天就會有二十三個人了。……主廚會不會覺得有點擠？");
                case 3: return L("kettle", "主廚說過，想要重新開始。小鍋覺得，主廚早就已經開始了。");
            }
            return null;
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
