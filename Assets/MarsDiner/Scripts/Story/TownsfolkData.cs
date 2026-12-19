using System.Collections.Generic;

namespace MarsDiner
{
    /// <summary>
    /// 一位殖民地居民的設定：個性決定他怎麼走路、多愛講話、跟誰親近，以及他說的話。
    /// 新增居民：在 All 加一筆、把圖放進 Resources/World/Chars/town_&lt;id&gt;.png 與 Portraits/town_&lt;id&gt;.png，
    /// 再到地圖上放一個 Townsfolk 物件（townId = id）。
    /// </summary>
    public class TownsfolkDef
    {
        public string Id, Name, Title, Personality;
        // ---- 個性 → 行為
        public float Speed = 1.4f;          // 走路速度（格/秒）
        public float IdleMin = 1.5f, IdleMax = 4f; // 每次停下來發呆幾秒
        public float Radius = 5f;           // 在家附近多遠的範圍閒晃
        public float Chatty = 0.5f;         // 玩家經過時自言自語的機率（0~1）
        public bool Follows;                // 會跟在玩家後面跑
        public bool Patrols;                // 只走直線（像在巡邏）
        public bool Hovers;                 // 飄在空中（機器人）
        public bool Foodie;                 // 常常跑去餐館門口
        public bool StaysInsideInStorm;     // 沙塵暴時躲在室內
        // ---- 台詞
        public string Intro;                // 第一次說話
        public string[] Barks;              // 玩家經過時頭上冒出的話
        public string[][] Talk;             // 按 E 對話：依好感分 3 段（0~2、3~6、7 以上）
        public Dictionary<string, string> EventTalk = new Dictionary<string, string>();  // 隨機事件當天說的話
        public Dictionary<string, string> EventBarks = new Dictionary<string, string>();
        // ---- 好感 5 顆星時送的禮物
        public string GiftLine;
        public Dictionary<string, int> Gift;
    }

#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class TownsfolkData
    {
        public const int MaxHearts = 10, GiftHearts = 5;

        static Dictionary<string, int> R(params object[] kv)
        {
            var d = new Dictionary<string, int>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = (int)kv[i + 1];
            return d;
        }

        static Dictionary<string, string> E(params string[] kv)
        {
            var d = new Dictionary<string, string>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[kv[i]] = kv[i + 1];
            return d;
        }

        public static readonly TownsfolkDef[] All =
        {
            new TownsfolkDef
            {
                Id = "chef", Name = "鍋巴", Title = "主廚太空人", Personality = "好勝又自戀，把你當廚藝上的頭號對手",
                Speed = 1.5f, IdleMin = 2f, IdleMax = 4f, Radius = 5f, Chatty = 0.7f,
                Intro = "哼，你就是地球派來的新主廚？我是鍋巴，殖民地第一快鍋鏟。\n別以為有間餐館就了不起——我們走著瞧。",
                Barks = new[] { "火候！火候才是一切！", "今天的鍋鏟也很閃亮。", "哼，聞起來還行嘛。", "我才是第一名主廚。" },
                Talk = new[]
                {
                    new[] { "你的菜我吃過了……還、還行啦。只是還行喔！", "做菜要快、狠、準。像我這樣。", "別擋路，我在構思新菜色。" },
                    new[] { "上次你那道菜……我偷偷學了一下。只學一點點。", "火星菇要先煎到出水再下鹽，這是秘訣。算我送你的。", "有對手的感覺，其實不壞。" },
                    new[] { "說真的，有你在，這個殖民地才有了廚房的味道。", "哪天我們來辦一場廚藝對決吧。輸的人洗一個月的碗！", "……謝謝你一直來找我說話。這句話只說一次。" },
                },
                EventTalk = E(
                    "food_festival", "美食節！今天我一定要讓全殖民地知道誰才是第一主廚！你也來比一場吧！",
                    "dust_storm", "沙塵暴天就該在家燉一鍋湯。可惡，我的鍋鏟進沙了。",
                    "supply_ship", "補給船來了！地球的香料！我要把整箱都搶下來！"),
                EventBarks = E("food_festival", "今天我要拿下美食節冠軍！"),
                GiftLine = "拿去，這是我珍藏的食材。……不是送你的，是借你的。哼。",
                Gift = R("fungus", 3, "meat", 2),
            },
            new TownsfolkDef
            {
                Id = "miner", Name = "布洛克", Title = "採礦探勘員", Personality = "沉默寡言、外表粗獷，其實很會照顧人",
                Speed = 1.0f, IdleMin = 4f, IdleMax = 8f, Radius = 6f, Chatty = 0.25f,
                Intro = "……布洛克。挖礦的。\n下去地底的話，記得氧氣留三成。……就這樣。",
                Barks = new[] { "……嗯。", "岩層在響。", "……好礦。", "……今天不錯。" },
                Talk = new[]
                {
                    new[] { "……", "地底很安靜。我喜歡。", "鐵礦在淺層，銅在更深一點。……自己去看。" },
                    new[] { "你下去的次數不少了。……很好。", "硬的岩石要從裂縫下手。跟人一樣。", "……你的菜，我吃了兩碗。" },
                    new[] { "我以前在地球是礦工。礦坑塌了，只有我一個出來。\n……所以我來了火星。", "你下去的時候我都會守在氣閘。……別跟別人說。", "……你是朋友。" },
                },
                EventTalk = E(
                    "meteor_shower", "……隕石。裡面有好東西。在荒地那邊，你去撿吧。",
                    "dust_storm", "……風大。礦坑口我封起來了。",
                    "power_outage", "停電。地底的燈也滅了。……我習慣了。"),
                EventBarks = E("meteor_shower", "……天上掉礦下來了。"),
                GiftLine = "……這給你。我在深處挖到的。",
                Gift = R("copper", 3, "titanium", 1),
            },
            new TownsfolkDef
            {
                Id = "alien", Name = "咕嚕", Title = "外星饕客", Personality = "天真貪吃、講話怪腔怪調，最愛你的餐館",
                Speed = 1.2f, IdleMin = 2f, IdleMax = 5f, Radius = 7f, Chatty = 0.8f, Foodie = true,
                Intro = "咕嚕！你身上有好香的味道咕嚕！\n咕嚕是從很遠很遠的星星來吃東西的咕嚕。你就是做菜的人咕嚕？",
                Barks = new[] { "肚子餓了咕嚕……", "麵麵好好吃咕嚕！", "那是什麼味道咕嚕？", "咕嚕咕嚕～" },
                Talk = new[]
                {
                    new[] { "地球人的食物，好奇怪又好好吃咕嚕。", "咕嚕的肚子有三個，所以要吃三份咕嚕。", "你今天晚上會開店嗎咕嚕？" },
                    new[] { "咕嚕把你的拉麵寫進了星際美食筆記咕嚕！", "咕嚕的家鄉沒有番茄，番茄是紅色的奇蹟咕嚕。", "你是咕嚕在火星最喜歡的人類第一名咕嚕。" },
                    new[] { "咕嚕本來只是路過……但是吃了你的菜，就不想走了咕嚕。", "咕嚕要把家鄉的朋友都帶來吃咕嚕！一百個！", "就算沒有食物，咕嚕也想跟你說話咕嚕。真的咕嚕。" },
                },
                EventTalk = E(
                    "food_festival", "美食節！！！咕嚕今天要吃遍全部攤位咕嚕！！今晚咕嚕也會去你的店咕嚕！",
                    "fertilizer", "小禾說你的菜菜今晚會長很快咕嚕！咕嚕要第一個吃咕嚕！",
                    "power_outage", "黑黑的……咕嚕怕黑咕嚕……"),
                EventBarks = E("food_festival", "好多好吃的咕嚕！！", "power_outage", "黑黑的咕嚕……"),
                GiftLine = "這是咕嚕家鄉的種子咕嚕！在火星也能種咕嚕！",
                Gift = R("seed:strawberry", 3, "seed:tomato", 3),
            },
            new TownsfolkDef
            {
                Id = "farmer", Name = "小禾", Title = "溫室農夫", Personality = "溫柔慢條斯理，跟植物說話比跟人說話自在",
                Speed = 0.9f, IdleMin = 3f, IdleMax = 7f, Radius = 5f, Chatty = 0.45f,
                Intro = "啊，你好……我是小禾，在溫室種菜的。\n你的田我有偷偷看過，土翻得很用心呢。",
                Barks = new[] { "今天的土很鬆軟呢。", "要好好長大喔……", "嗯，有澆水的味道。", "葉子很精神。" },
                Talk = new[]
                {
                    new[] { "作物要有澆水地過夜才會長，跟人要好好睡覺一樣。", "番茄和草莓收成以後還會再長，很划算喔。", "不好意思，我比較習慣跟植物說話……" },
                    new[] { "我發現對著幼苗唱歌，它們好像長得比較快。不要笑我喔。", "灑水器真的很方便，可以多留點力氣給別的事。", "你的田越來越漂亮了，我很開心。" },
                    new[] { "地球的家已經沒有田了。所以看到火星的土冒出綠芽，我每次都想哭。", "謝謝你讓這片紅土地變綠。", "以後我們一起把整個荒地都種滿，好不好？" },
                },
                EventTalk = E(
                    "fertilizer", "嘿嘿……我調了新肥料，偷偷灑在你的田裡了。今晚有澆水的作物會多長一天喔。",
                    "dust_storm", "沙塵暴……溫室的玻璃要擦好久。你的田還好嗎？",
                    "supply_ship", "補給船有帶新的種子！快去種子攤看看，今天打七折喔。"),
                EventBarks = E("fertilizer", "長快一點喔……"),
                GiftLine = "這些是我自己留的種子，送給你。好好照顧它們喔。",
                Gift = R("seed:wheat", 5, "seed:potato", 5),
            },
            new TownsfolkDef
            {
                Id = "bot", Name = "叮咚", Title = "送餐機器人", Personality = "熱情過頭、停不下來，講話帶著嗶嗶聲",
                Speed = 2.4f, IdleMin = 0.6f, IdleMax = 1.8f, Radius = 12f, Chatty = 0.9f, Hovers = true, StaysInsideInStorm = true,
                Intro = "嗶嗶！新面孔！登錄中……登錄完成！\n你好！我是送餐機器人叮咚！準時率百分之九十九點八！嗶！",
                Barks = new[] { "嗶嗶！送餐中！", "借過借過～嗶！", "準時率百分之九十九點八！", "叮咚！" },
                Talk = new[]
                {
                    new[] { "嗶！今天也是送餐的好日子！", "我的零點二是那次撞到圍欄。不要提。嗶。", "需要外送嗎？目前只限殖民地內！嗶嗶！" },
                    new[] { "嗶……我把你加進了「喜歡的人類」資料夾！", "小鍋是我的前輩！它做的湯有標準的六十五度！", "我一天可以跑殖民地四百圈！要比賽嗎？嗶！" },
                    new[] { "嗶……偵測到：跟你說話時，我的核心溫度上升了零點三度。這是什麼？", "就算哪天我舊了，也想一直在這裡送餐。嗶。", "叮咚！你是我的第一號貴賓！永久有效！" },
                },
                EventTalk = E(
                    "food_festival", "嗶嗶嗶！美食節訂單爆量！今晚你的餐館會擠滿人！準備好！",
                    "power_outage", "嗶……電量……百分之……十二……我要省電……",
                    "supply_ship", "補給船！我幫忙搬了兩百箱！嗶！"),
                EventBarks = E("food_festival", "訂單爆量！嗶嗶嗶！", "power_outage", "省電模式……嗶……"),
                GiftLine = "嗶！好感度達標！特別配送：神秘禮物！",
                Gift = R("iron", 3, "copper", 2),
            },
            new TownsfolkDef
            {
                Id = "mechanic", Name = "芮塔", Title = "機械工程師", Personality = "直率急性子、刀子嘴豆腐心，什麼都修得好",
                Speed = 1.7f, IdleMin = 1.5f, IdleMax = 3.5f, Radius = 4f, Chatty = 0.55f,
                Intro = "新來的？我是芮塔，管殖民地的機器。\n東西壞了來找我，但別讓我修第二次，聽到沒？",
                Barks = new[] { "又是誰把扳手亂放！", "這個螺絲鬆了。", "嘖，進沙了。", "修好了，下一個！" },
                Talk = new[]
                {
                    new[] { "灑水器要銅跟鐵，礦要自己去挖。別指望我送你。", "我很忙，有話快說。", "阿德那傢伙又把我的工具借走了。" },
                    new[] { "你做的灑水器我看過，接頭鎖得不錯。……還算可以。", "機器很誠實，壞了就是壞了。人比較麻煩。", "累了就去吃點東西，別硬撐。……我是說你。" },
                    new[] { "我以前修過太空站的主引擎。但我最喜歡的，還是修大家每天用的小東西。", "你的餐館要是哪裡壞了，第一個叫我。免費。只限你。", "……謝啦，常來找我聊。" },
                },
                EventTalk = E(
                    "power_outage", "太陽閃焰把電網燒了一段！我正在搶修，別煩我！……好啦，晚上前會修好。",
                    "dust_storm", "沙塵暴！所有通風口都要清！我的扳手都不夠用了！",
                    "lost_drone", "小豆的無人機？那是我幫他組的。訊號最後出現在荒地那邊。"),
                EventBarks = E("power_outage", "電網！電網！", "dust_storm", "沙子到處都是！"),
                GiftLine = "拿去。我多做的零件，你挖礦的時候用得上。",
                Gift = R("iron", 4, "titanium", 1),
            },
            new TownsfolkDef
            {
                Id = "traveler", Name = "諾亞", Title = "太空旅人", Personality = "浪漫愛講故事，從不在同一個地方待太久",
                Speed = 1.0f, IdleMin = 5f, IdleMax = 10f, Radius = 14f, Chatty = 0.5f,
                Intro = "喲。我是諾亞，一個走過十二顆星球的旅人。\n火星的夕陽是藍色的，你知道嗎？這是我留下來的理由之一。",
                Barks = new[] { "風裡有故事的味道。", "下一站去哪呢……", "這片紅色，真美。", "旅行就是不斷的道別。" },
                Talk = new[]
                {
                    new[] { "我在木衛二看過冰下的海。很冷，但很安靜。", "旅人的規則：每到一個地方，就吃一頓當地的飯。", "火星的重力只有地球的三分之一，走路都像在跳舞。" },
                    new[] { "你的餐館是我這幾年吃過最像「家」的味道。", "我水壺裡裝的是土星環的冰融化的水。……騙你的。", "有些人一直在走，是因為還沒找到想停下來的地方。" },
                    new[] { "我好像……開始不想離開了。這種感覺很陌生。", "如果哪天我又出發了，記得我曾經在這裡，吃過你做的菜。", "謝謝你，朋友。這兩個字我很久沒說了。" },
                },
                EventTalk = E(
                    "dust_storm", "沙塵暴啊……在旅人的眼裡，這也是一種風景。",
                    "meteor_shower", "昨晚的流星雨，像是有人在天上撒了一把鹽。你許願了嗎？",
                    "food_festival", "美食節！每一顆星球的節慶，都和食物有關。這是宇宙的真理。"),
                EventBarks = E("meteor_shower", "昨晚的星星掉下來了。"),
                GiftLine = "這是我在旅途上收集的東西，送你。帶著它，就像帶著一段路。",
                Gift = R("rare", 1, "ice", 3),
            },
            new TownsfolkDef
            {
                Id = "officer", Name = "韓副官", Title = "基地指揮官", Personality = "一板一眼、凡事照規矩，其實很怕寂寞",
                Speed = 1.3f, IdleMin = 1.5f, IdleMax = 3f, Radius = 5f, Chatty = 0.35f, Patrols = true,
                Intro = "立正。我是韓副官，協助莉亞指揮官管理基地。\n請遵守殖民地守則第一條：不准在氣閘口奔跑。",
                Barks = new[] { "巡邏中。一切正常。", "守則第七條：保持通道淨空。", "時間到了，換班。", "……今天也沒有人跟我說話。" },
                Talk = new[]
                {
                    new[] { "殖民地守則共有八十三條。你要聽嗎？", "例行報告：今天的氧氣存量正常。", "請不要在工作時間閒聊。……你還有事嗎？" },
                    new[] { "守則裡沒有寫「可以跟廚師聊天」。……但也沒有禁止。", "莉亞指揮官太辛苦了。我想多分擔一點。", "你的菜……符合營養標準。而且，很好吃。這不是正式評語。" },
                    new[] { "我在想，要不要在守則加一條：「每週要和朋友吃一次飯」。", "以前我覺得規則能保護大家。現在覺得，是人在保護大家。", "謝謝你。……這句話可以列入紀錄。" },
                },
                EventTalk = E(
                    "power_outage", "全員注意：電力不穩，非必要設備一律關閉。種子攤今天暫停營業。",
                    "supply_ship", "補給船已依規定完成卸貨。種子攤今天折扣，請有序購買。",
                    "meteor_shower", "流星雨過後，荒地有隕石殘骸。拾取時請注意安全。"),
                EventBarks = E("power_outage", "電力管制中，請配合。"),
                GiftLine = "這是基地的配給品。依規定……我可以私下多給你一份。",
                Gift = R("meat", 3, "ice", 3),
            },
            new TownsfolkDef
            {
                Id = "scientist", Name = "艾克斯博士", Title = "異星科學家", Personality = "好奇亢奮、講話超快，看到新東西就停不下來",
                Speed = 1.6f, IdleMin = 1f, IdleMax = 3f, Radius = 9f, Chatty = 0.75f,
                Intro = "喔喔喔！新的樣本——不對，新的人！我是艾克斯，研究火星生物的！\n你有看過發光微生物嗎？沒有？太可惜了！我等一下給你看！",
                Barks = new[] { "有意思！太有意思了！", "這塊石頭在發光？！", "樣本！我需要樣本！", "假設成立！……應該！" },
                Talk = new[]
                {
                    new[] { "發光微生物會照固定節奏閃爍！固定！你懂這代表什麼嗎？我也不懂！", "冰晶裡面可能有遠古的空氣！我要分析！", "你身上有荒地的土！可以給我一點嗎？" },
                    new[] { "我跟米拉博士在吵：微生物到底是在說話，還是在唱歌。", "你的冰晶樣本純度很高！你是天才採集者！", "科學就是：不知道，然後很想知道！" },
                    new[] { "其實我小時候，只是想知道星星上有沒有朋友。現在我找到了。", "你是我遇過最好的研究夥伴。下次一起去荒地探險吧！", "謝謝你聽我講那麼多。大部分的人聽到第三句就跑了。" },
                },
                EventTalk = E(
                    "meteor_shower", "隕石！！！是隕石！！！快去荒地撿！裡面有稀有礦物！幫我留一小塊就好！",
                    "dust_storm", "沙塵暴的粒子大小平均零點零三毫米！我剛剛量的！咳咳！",
                    "lost_drone", "小豆的無人機？我的感測器在荒地偵測到微弱訊號！"),
                EventBarks = E("meteor_shower", "隕石樣本！！", "dust_storm", "咳咳！粒子好細！"),
                GiftLine = "這是我實驗室的特級樣本！你拿去做菜……呃，或研究也行！",
                Gift = R("microbe", 4, "rare", 1),
            },
            new TownsfolkDef
            {
                Id = "kid", Name = "小豆", Title = "太空小助手", Personality = "活潑好動、崇拜你，喜歡跟在你後面跑",
                Speed = 2.0f, IdleMin = 0.8f, IdleMax = 2.5f, Radius = 6f, Chatty = 0.85f, Follows = true, StaysInsideInStorm = true,
                Intro = "哇！你就是新來的主廚嗎？好帥喔！\n我叫小豆！我是殖民地的小助手！有什麼要幫忙的都可以叫我！",
                Barks = new[] { "等等我～！", "主廚主廚！", "我也要幫忙！", "今天要做什麼呀？" },
                Talk = new[]
                {
                    new[] { "我長大也要當主廚！不對，當探勘員！不對，兩個都要！", "我的無人機叫小咻！它會飛喔！", "你今天要去地底嗎？好厲害喔！" },
                    new[] { "我跟咕嚕打賭誰吃得比較多，我輸了。肚子好痛。", "芮塔姐姐說我很會鎖螺絲！", "主廚，你教我做菜好不好？" },
                    new[] { "爸爸媽媽在地球的時候，我每天都很想他們。現在有你們在，我比較不怕了。", "你是我最崇拜的人！第一名！", "長大以後我要開一間跟你一樣棒的餐館！" },
                },
                EventTalk = E(
                    "lost_drone", "嗚嗚……小咻昨天晚上飛走了……芮塔姐姐說它可能掉在荒地……主廚，你可以幫我找嗎？",
                    "food_festival", "美食節耶！我要吃咕嚕說的那個好好吃的麵！",
                    "meteor_shower", "昨天晚上有流星耶！我許願希望你的餐館客人變很多！"),
                EventBarks = E("lost_drone", "小咻你在哪裡……", "food_festival", "美食節！美食節！"),
                GiftLine = "這是我存了好久的寶貝……送給主廚！",
                Gift = R("gold", 1, "seed:strawberry", 2),
            },
        };

        static Dictionary<string, TownsfolkDef> byId;
        static bool registered;

        public static TownsfolkDef Get(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, TownsfolkDef>();
                foreach (var d in All) byId[d.Id] = d;
            }
            TownsfolkDef def;
            return byId.TryGetValue(id, out def) ? def : null;
        }

        /// <summary>把居民加進對話系統的說話者表（名字＋頭像）。</summary>
        public static void Register()
        {
            if (registered) return;
            registered = true;
            foreach (var d in All)
                StoryData.Speakers["town_" + d.Id] = new[] { d.Title + "・" + d.Name, "World/Portraits/town_" + d.Id };
        }

        // ---- 好感（存在 GameState.Flags，會跟著存檔）
        public static int Hearts(string id) { return GameState.Flag("town_fr_" + id); }
        public static void AddHearts(string id, int n) { GameState.Flags["town_fr_" + id] = UnityEngine.Mathf.Clamp(Hearts(id) + n, 0, MaxHearts); }
        public static int Tier(string id) { int h = Hearts(id); return h >= 7 ? 2 : (h >= 3 ? 1 : 0); }

        // ================================================================ v0.43 心事件（2 顆心、6 顆心、9 顆心）

        /// <summary>6 顆心事件（內容在 SideContent）的標題。</summary>
        public static readonly Dictionary<string, string> SixTitles = new Dictionary<string, string>
        {
            { "chef", "對手的試吃" }, { "miner", "沉默的理由" }, { "alien", "咕嚕的祕密" }, { "farmer", "第一株番茄" },
            { "bot", "壞掉了嗎？" }, { "mechanic", "耐心" }, { "traveler", "第四十八顆星球" }, { "officer", "下班後的晚餐" },
            { "scientist", "火星活著" }, { "kid", "我畫的大家" },
        };

        static HeartEvent H(int hearts, string title, int money, params string[] lines)
        {
            return new HeartEvent { Hearts = hearts, Title = title, Money = money, Lines = lines };
        }

        /// <summary>2 顆心和 9 顆心的事件。9 顆心要先看過 6 顆心那段。</summary>
        public static readonly Dictionary<string, HeartEvent[]> HeartEvents = new Dictionary<string, HeartEvent[]>
        {
            { "chef", new[] {
                H(2, "鍋鏟的名字", 0,
                    "喂！你有沒有看到我的鍋鏟？銀色的、柄上刻著字的那支！",
                    "N:你在餐館後門的箱子上找到了它。柄上刻著一行小字：「給小巴，生日快樂——媽媽」。",
                    "……你看到了？那是我媽送的。她在地球開了一間小麵館，一開就是三十年。",
                    "我會當主廚，都是因為她。……哼，這件事你知道就好，不准笑！"),
                H(9, "廚藝對決", 200,
                    "主廚！今天打烊以後，廚房借我。我們來一場真正的對決！",
                    "N:那天晚上，你和鍋巴各做了一道菜，讓全殖民地的人投票。開票結果——平手。",
                    "平、平手？！……哈哈哈哈！好吧，我認了。你是我在火星上最強的對手。",
                    "不對。你是我最好的朋友。……這句話我也只說一次！"),
            } },
            { "miner", new[] {
                H(2, "多一份便當", 0,
                    "N:你看到布洛克坐在坑道口，對著一個空便當盒發呆。",
                    "……以前，隊上有人每天幫我多帶一份便當。",
                    "後來他回地球了。……你的菜，跟他的味道有點像。",
                    "……明天，也會開店吧？"),
                H(9, "一排礦燈", 200,
                    "……跟我來。",
                    "N:布洛克帶你走到殖民地邊緣的一處岩壁。上面掛著一排舊礦燈，每一盞都擦得發亮。",
                    "一盞，是一個我救出來的人。最後那盞……是我沒能救出來的那個。",
                    "我以為我會一直一個人待在下面。……謝謝你，把我拉回地面上。"),
            } },
            { "alien", new[] {
                H(2, "咕嚕的名字", 0,
                    "主廚！咕嚕的名字，在咕嚕的星球上，意思是「肚子在叫」咕嚕！",
                    "所以咕嚕每天都在叫自己的名字！咕嚕咕嚕！",
                    "N:咕嚕的肚子真的叫了。很大聲。",
                    "……主廚今天有開店嗎？咕嚕要當第一個客人！"),
                H(9, "回家的訊號", 200,
                    "主廚……咕嚕的星球傳訊息來了。他們找到咕嚕了，說可以來接咕嚕回家。",
                    "咕嚕想了很久很久。然後咕嚕跟他們說：咕嚕的家，在這裡。",
                    "因為這裡有主廚的菜、有大家、還有主廚。咕嚕哪裡都不去！",
                    "N:咕嚕一把抱住你，力氣大得差點把你舉起來。"),
            } },
            { "farmer", new[] {
                H(2, "植物的名字", 0,
                    "啊……你聽到了嗎？我剛剛在跟番茄說話……",
                    "每一株我都有取名字喔。這是小紅、這是阿圓……長得最慢的那株叫「主廚」。",
                    "因、因為它雖然慢，可是每天都很努力……不、不是在說你慢啦！"),
                H(9, "第一朵花", 200,
                    "你可以來溫室一下嗎？……有東西想給你看。",
                    "N:溫室的角落，一株小小的植物開出了淡藍色的花。這是火星上第一朵用紅土種出來的花。",
                    "我一直在想，第一朵花開的時候，要讓最重要的人第一個看到。",
                    "所以……你是第一個。"),
            } },
            { "bot", new[] {
                H(2, "送餐紀錄的異常", 0,
                    "嗶嗶！叮咚發現一個異常！",
                    "叮咚的送餐紀錄裡，經過主廚身邊的次數，比最佳路線多了 47 次！嗶！",
                    "叮咚檢查了好久，找不到程式錯誤……大概是叮咚的輪子自己想去吧？嗶嗶？"),
                H(9, "最重要的資料夾", 200,
                    "嗶……主廚，叮咚的記憶體快滿了。工程師說要刪掉一些舊資料。",
                    "叮咚刪掉了效率報表、刪掉了路線最佳化……可是有一個資料夾，叮咚怎麼樣都不想刪。",
                    "N:那個資料夾叫做「朋友」。裡面全是你和叮咚在殖民地的照片。",
                    "嗶嗶！叮咚決定了：記憶體不夠，就再買一塊！這個資料夾要永遠留著！"),
            } },
            { "mechanic", new[] {
                H(2, "老扳手", 0,
                    "喂！別碰那支扳手！",
                    "……那是我爸的。他以前在月球基地當維修員，每台機器都被他修得跟新的一樣。",
                    "我來火星，就是想做到跟他一樣好。……幹嘛那樣看我？去做你的菜啦！"),
                H(9, "修不好的事", 200,
                    "……你有沒有什麼東西，是怎麼樣都修不好的？",
                    "我爸走的時候，我在火星，趕不回去。那是我這輩子唯一修不好的事。",
                    "可是這陣子，每天吃你的菜、跟大家吵吵鬧鬧……心裡那個洞，好像被補起來一點了。",
                    "……謝了。你是我在這裡最信任的人。不准哭。我、我也沒哭。"),
            } },
            { "traveler", new[] {
                H(2, "寄給下一站的明信片", 0,
                    "我在每一顆星球都會寫一張明信片。寄給誰？……寄給下一站的自己。",
                    "這張是火星的。上面寫：「這裡的餐館很好吃，主廚是個有趣的人。」",
                    "要寄出去了嗎……嗯，再等等吧。"),
                H(9, "退掉的船票", 200,
                    "今天，下一班星際船要開了。我的票早就買好了。",
                    "N:諾亞望著遠方的發射台，看了很久很久。",
                    "……可是我發現，我想念的不是下一顆星球，是明天晚上你餐館裡的菜。",
                    "票，我退了。我想留在這裡，寫一個不會結束的故事。"),
            } },
            { "officer", new[] {
                H(2, "守則第零條", 0,
                    "主廚，我在擬定殖民地守則。你有什麼建議嗎？",
                    "……「每天至少好好吃一頓飯」？這、這種東西怎麼能寫進守則。",
                    "N:隔天，守則的第一頁多了一行手寫的字：「第零條：每天至少好好吃一頓飯。」"),
                H(9, "第一次請假", 200,
                    "主廚。今天……我請假了。這是我來火星以後的第一次。",
                    "我不知道放假要做什麼。所以我想來你的餐館，什麼都不做，就只是吃飯。",
                    "以前我覺得，只要守好規矩，就不需要朋友。……原來是我錯了。",
                    "謝謝你。這不是正式的感謝，是我個人的。"),
            } },
            { "scientist", new[] {
                H(2, "失敗萬歲", 0,
                    "主廚！我的實驗爆炸了！不是比喻，是真的爆炸了！",
                    "可是你看！爆炸以後，培養皿裡的菇長得更大了！失敗萬歲！",
                    "所以我決定了，以後每次實驗失敗，都要來你這裡吃一頓慶祝！"),
                H(9, "共同作者", 200,
                    "主廚！我的火星生命論文，被地球最大的期刊接受了！",
                    "共同作者那一欄，我寫了你的名字。",
                    "沒有你帶回來的樣本、沒有你那些奇怪的料理，我永遠想不到火星的生命這麼豐富。",
                    "你不只是主廚，你是火星第一位美食生物學家！哈哈哈哈！"),
            } },
            { "kid", new[] {
                H(2, "小幫手徽章", 0,
                    "主廚主廚！我做了一個徽章！",
                    "N:那是一個用瓶蓋做的徽章，上面歪歪扭扭地寫著「主廚小幫手」。",
                    "戴著這個，我就是你的正式助手了！你要什麼我都幫你拿！"),
                H(9, "我的夢想", 200,
                    "主廚，學校今天的作文題目是「我的夢想」。",
                    "我寫了：我要跟主廚一樣，做出讓大家笑的菜，還要開一間比火星餐館還大的餐館！",
                    "……然後請主廚當我的第一個客人！你一定要來喔！打勾勾！",
                    "N:你和小豆打了勾勾。"),
            } },
        };

        /// <summary>現在可以看的心事件（2 顆心、9 顆心；沒有就回傳 null）。</summary>
        public static HeartEvent DueHeartEvent(string id)
        {
            HeartEvent[] evs;
            if (!HeartEvents.TryGetValue(id, out evs) || GameState.Flag("town_met_" + id) == 0) return null;
            int h = Hearts(id);
            foreach (var e in evs)
            {
                if (h < e.Hearts || GameState.Flag("hev" + e.Hearts + "_" + id) > 0) continue;
                if (e.Hearts >= 9 && GameState.Flag("hev_" + id) == 0) continue; // 先看 6 顆心那段
                return e;
            }
            return null;
        }
    }
}
