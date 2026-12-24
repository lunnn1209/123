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
        public string[][] Talk;             // 按 E 對話：依信任分 3 段（0~2、3~6、7 以上）
        public Dictionary<string, string> EventTalk = new Dictionary<string, string>();  // 隨機事件當天說的話
        public Dictionary<string, string> EventBarks = new Dictionary<string, string>();
        // ---- 信任 5 顆星時送的禮物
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
                Intro = "哼，你就是第一個在火星開餐館的主廚？我是鍋巴，軌道站第一快鍋鏟，今天搬來了。\n別以為先到就了不起——我們走著瞧。",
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
                    new[] { "咕嚕本來只是偷偷上來看看……但是吃了你的菜，就不想回去了咕嚕。", "咕嚕要把家鄉的朋友都帶來吃咕嚕！一百個！", "就算沒有食物，咕嚕也想跟你說話咕嚕。真的咕嚕。" },
                },
                EventTalk = E(
                    "food_festival", "美食節！！！咕嚕今天要吃遍全部攤位咕嚕！！今晚咕嚕也會去你的店咕嚕！",
                    "fertilizer", "小禾說你的菜菜今晚會長很快咕嚕！咕嚕要第一個吃咕嚕！",
                    "power_outage", "黑黑的……咕嚕怕黑咕嚕……"),
                EventBarks = E("food_festival", "好多好吃的咕嚕！！", "power_outage", "黑黑的咕嚕……"),
                GiftLine = "這是咕嚕忍住沒有吃掉的種子咕嚕！送給主廚種咕嚕！",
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
                Intro = "嗶嗶！抵達火星！正在尋找第一位朋友……找到了！\n你好！我是送餐機器人叮咚！準時率百分之九十九點八！嗶！",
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
                GiftLine = "嗶！信任度達標！特別配送：神秘禮物！",
                Gift = R("iron", 3, "copper", 2),
            },
            new TownsfolkDef
            {
                Id = "mechanic", Name = "芮塔", Title = "機械工程師", Personality = "直率急性子、刀子嘴豆腐心，什麼都修得好",
                Speed = 1.7f, IdleMin = 1.5f, IdleMax = 3.5f, Radius = 4f, Chatty = 0.55f,
                Intro = "你就是一個人先降落的那個主廚？我是芮塔，從今天起，這裡的機器歸我管。\n東西壞了來找我，但別讓我修第二次，聽到沒？",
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
                Id = "officer", Name = "韓副官", Title = "地球公司聯絡官", Personality = "一板一眼、凡事照規矩，其實很怕寂寞",
                Speed = 1.3f, IdleMin = 1.5f, IdleMax = 3f, Radius = 5f, Chatty = 0.35f, Patrols = true,
                Intro = "立正。我是韓副官，地球公司派駐赤岩殖民地的聯絡官。\n公司要我協助莉亞指揮官管理殖民地。請遵守守則第一條：不准在氣閘口奔跑。",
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
                Intro = "喔喔喔！會走路的樣本——不對，是主廚！我是艾克斯，剛搬來研究火星生物的！\n你有看過發光微生物嗎？沒有？太可惜了！我等一下給你看！",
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
                Intro = "哇！你就是第一個來火星的主廚嗎？好帥喔！\n我叫小豆！我坐了好久的船才到的！我要當殖民地的小助手！有什麼要幫忙的都可以叫我！",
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

        // ---- 信任（存在 GameState.Flags，會跟著存檔）
        public static int Hearts(string id) { return GameState.Flag("town_fr_" + id); }
        public static void AddHearts(string id, int n) { GameState.Flags["town_fr_" + id] = UnityEngine.Mathf.Clamp(Hearts(id) + n, 0, MaxHearts); }
        public static int Tier(string id) { int h = Hearts(id); return h >= 7 ? 2 : (h >= 3 ? 1 : 0); }

        // ================================================================ v0.43 心事件（2 顆心、5 顆心、8 顆心）

        /// <summary>5 顆心事件（內容在 SideContent）的標題。</summary>
        public static readonly Dictionary<string, string> FiveTitles = new Dictionary<string, string>
        {
            { "chef", "對手的試吃" }, { "miner", "地球礦坑的事" }, { "alien", "這裡就是家" }, { "farmer", "第一株番茄" },
            { "bot", "壞掉了嗎？" }, { "mechanic", "耐心" }, { "traveler", "走過很多星球的故事" }, { "officer", "下班後的晚餐" },
            { "scientist", "火星活著" }, { "kid", "我畫的大家" },
        };

        static HeartEvent H(int hearts, System.Func<bool> need, string title, string keepsake, params string[] lines)
        {
            return new HeartEvent { Hearts = hearts, Need = need, Title = title, Keepsake = keepsake, Lines = lines };
        }

        /// <summary>
        /// 2 顆心和 8 顆心的事件（照《火星餐館 過場與信任劇情大綱》）。5 顆心的在 SideContent。
        /// Need＝主線走到哪裡才看得到；Keepsake＝送進開墾紀錄牆的紀念品。
        /// 台詞開頭「N:」是旁白、「@說話者:」是別人說的，其他都是這位居民說的。
        /// </summary>
        public static readonly Dictionary<string, HeartEvent[]> HeartEvents = new Dictionary<string, HeartEvent[]>
        {
            { "farmer", new[] {
                H(2, null, "唱給幼苗聽", null,
                    "N:早上，你經過溫室，聽見裡面傳來很小聲的歌。",
                    "N:小禾蹲在一排幼苗前面，一邊澆水一邊唱。她一抬頭看到你，整張臉瞬間紅透。",
                    "你、你聽到了？請不要笑……",
                    "我知道跟植物唱歌很奇怪。可是……",
                    "它們真的長比較快。我量過的，快了百分之三。",
                    "……你要是不信，明天也可以來聽。小聲一點就好。"),
                H(8, () => Story.IsDone("c7_murals"), "荒地的古田", null,
                    "你看過村子牆上的畫了嗎？第一幅，河邊有好多好多的人。",
                    "我一直在想……那麼多人，要吃飯。河邊一定有田吧。那些田，會不會還在？",
                    "N:小禾帶你走到殖民地西邊的荒地，用鏟子挖了很久。紅土底下，露出一條石頭砌成的溝渠。",
                    "是灌溉溝……晶語族的祖先，真的在這裡種過東西。",
                    "地球已經沒有田了。全部都變成了工廠和城市。",
                    "可是這裡曾經有。以後，也可以再有。",
                    "……主廚，要不要跟我一起，把這片荒地種滿？",
                    "N:" + "解鎖「荒地古田」：西邊荒地多了一塊可以耕種的田。"),
            } },
            { "miner", new[] {
                H(2, null, "三成", null,
                    "N:你發現，每次你要下潛，布洛克都剛好站在氣閘旁邊。",
                    "N:今天也是。他一言不發地接過你的氧氣罐，轉了轉閥門，又敲了敲罐身。",
                    "……三成。",
                    "N:你問他三成是什麼意思。",
                    "接頭磨損三成。還能用。……下次換。",
                    "N:他把氧氣罐還給你，轉身就走。走了兩步，又停下來。",
                    "……平安回來。"),
                H(8, () => Story.IsDone("c9_lamps"), "一個都沒留下", "布洛克的舊礦燈",
                    "N:沙暴最猛烈的那一天，坑道塌了。小豆的無人機和一名礦工被困在裡面。",
                    "N:布洛克站在坑口，手在發抖。",
                    "……上一次，我也站在這裡。",
                    "我下不去。腳不聽話。",
                    "N:你什麼都沒說，只是把頭燈遞給他，走在他前面。",
                    "N:三個小時後，你們把礦工和無人機一起帶了出來。",
                    "……這次。",
                    "這次，一個都沒留下。"),
            } },
            { "bot", new[] {
                H(2, null, "百分之九十九點七", null,
                    "嗶嗶！主廚！叮咚要向你報告一個嚴重問題！",
                    "本週的準時率，從百分之九十九點八掉到了九十九點七！嗶！",
                    "叮咚分析了原因：叮咚每次經過廚房，都會停下來看主廚翻鍋。",
                    "叮咚在此鄭重道歉！以後一定改進！嗶！",
                    "N:叮咚說完，又停在原地，看著你翻鍋。",
                    "……嗶。翻得好漂亮。"),
                H(8, () => Story.Chapter >= 5 && !Story.Storm, "藏起來的資料夾", "叮咚的資料夾備份",
                    "嗶……主廚。地球公司寄來了新的命令。",
                    "所有機器人都要重置成標準程式。叮咚的「最重要的資料夾」……也會被刪掉。",
                    "N:你和芮塔在工作坊熬了一整晚，把叮咚的資料夾一點一點搬出來。",
                    "要搬去哪裡？嗶？",
                    "@kettle:搬來小鍋這裡。小鍋的記憶體很大，空著也是空著。",
                    "@kettle:嗶。前輩本來就該照顧後輩。",
                    "嗶嗶……叮咚的資料夾，有一個新家了。謝謝主廚，謝謝小鍋前輩！"),
            } },
            { "mechanic", new[] {
                H(2, () => !Story.AdeAway, "被調過的雷射", null,
                    "N:今天下潛的時候，你發現挖礦雷射比平常好用很多。",
                    "N:有人把聚焦鏡調過了，而且調得非常精準。",
                    "啊？雷射？……那是阿德弄的啦。",
                    "@ade:我？我這禮拜都在修發電機耶。",
                    "……閉嘴，阿德。",
                    "總之不是我。你用得順手就好，不准謝我。"),
                H(8, () => Story.IsDone("c8_clues"), "少一橫的名字", "芮塔的備用扳手",
                    "N:阿德被停職的那一晚，工作坊的燈一直亮到天亮。",
                    "N:芮塔把一疊工具借用紀錄攤在你面前，指著其中一行。",
                    "你看這裡。扳手是出事好幾天前就借出去的，簽的是阿德的名字。",
                    "可是那個笨蛋寫自己的名字，每次都會少一橫。我笑了他三年。",
                    "這個簽名，一橫都沒有少。……不是他寫的。",
                    "N:她把紀錄摺好，收進胸前的口袋。",
                    "我從來沒有開口求過人。可是那天晚上，我第一個想到要找的，就是你。",
                    "……謝謝你，願意相信他。"),
            } },
            { "scientist", new[] {
                H(2, null, "說話還是唱歌", null,
                    "主廚！你來得正好！來當裁判！",
                    "@mira:發光微生物的閃爍是一種語言。它們在說話。",
                    "不對不對！那是旋律！有高有低！它們是在唱歌！",
                    "@mira:說話。",
                    "唱歌！主廚，你說！是說話還是唱歌？",
                    "N:你想了想，說也許兩個都是。兩個人同時安靜了三秒。",
                    "……兩個都是？！這個答案太棒了！我要寫進論文！"),
                H(8, () => Story.IsDone("c7_relic"), "搖籃曲", "搖籃曲的樂譜",
                    "主廚……我解出來了。",
                    "用神殿的符文對照，7.3 秒的訊號是一段旋律。",
                    "那是一首搖籃曲。晶語族的媽媽唱給孩子聽的那種。",
                    "可是……最後一段的音，是在求救。",
                    "我小時候每天晚上都看著星星想：上面有沒有朋友？",
                    "現在我知道了。我的朋友在地底下，一直在唱歌給我們聽。"),
            } },
            { "alien", new[] {
                H(2, null, "發光的手背", null,
                    "N:打烊後，咕嚕吃得太飽，趴在桌上睡著了。",
                    "N:你拿毯子幫他蓋上的時候，發現他的手背在微微發光。",
                    "N:亮一下，暗下來。過了 7.3 秒，又亮一下。",
                    "N:咕嚕突然驚醒，一把將手藏進袖子裡。",
                    "咕、咕嚕什麼都沒有咕嚕！",
                    "咕嚕的手只是……吃太飽了咕嚕！",
                    "N:他抱著毯子，一溜煙跑走了。"),
                H(8, () => Story.IsDone("c7_village"), "讓大家上來吃飯的人", "發光井的水晶",
                    "主廚，跟我來。我想帶你去一個地方。",
                    "N:咕嚕帶你穿過菌洞層，來到一口發著光的古井邊。",
                    "這是我小時候住的地方。每天晚上，我都坐在這裡，聽上面的聲音。",
                    "晶語族會幫重要的人取名字。我想了很久，要幫主廚取什麼名字。",
                    "N:咕嚕用晶語族的話，輕輕唱出一個很長的音。",
                    "意思是——「讓大家上來吃飯的人」。",
                    "以後，不管是誰，都可以上來吃飯。我保證。"),
            } },
            { "chef", new[] {
                H(2, null, "偷聞湯的人", null,
                    "N:打烊前，你在後門抓到鍋巴。他整個人貼在窗戶上，鼻子快碰到你的湯鍋。",
                    "我、我只是路過！",
                    "誰會偷聞對手的湯啊！我才沒有！",
                    "N:他轉身就走。走到一半，又退了回來。",
                    "……你下了什麼香料？",
                    "不是要學！只是好奇！好奇而已！"),
                H(8, () => Story.IsDone("c8_duel"), "撕掉的合約", "撕成兩半的合約",
                    "N:打烊以後，鍋巴走進廚房，把一份合約丟在桌上。",
                    "你跟維克多比第二場的前一天，Nova Dine 來找過我。地球總店的總主廚，薪水是現在的十倍。",
                    "我沒告訴你。怕你分心。",
                    "N:他看著你，然後把合約撕成兩半。",
                    "能打敗你的只有我，輪不到他們。",
                    "N:他把圍裙往肩上一甩，走到水槽旁邊。",
                    "輸的人洗一個月的碗。我賭你會輸。……這次，算你贏。"),
            } },
            { "traveler", new[] {
                H(2, null, "藍色的夕陽", null,
                    "要不要出去走走？東門外，現在剛好。",
                    "N:你們戴上頭盔，走出東門。火星的太陽正在落下，天空是一片淡淡的藍。",
                    "火星的夕陽是藍色的。地球人第一次看到，都會愣住。",
                    "我有一個規則：每到一個地方，就要吃一頓當地的飯。",
                    "在火星，我已經吃過很多頓了。可是這一頓……",
                    "我想吃你做的。今晚，留個位子給我吧。"),
                H(8, () => Story.Reached("c9_stock"), "釘在牆上的船票", "沒用過的船票",
                    "N:沙暴來臨前，最後一班離開火星的船票寄到了諾亞手上。",
                    "你看，這是我的船票。靠窗的位子，很好的位子。",
                    "以前，我每次拿到船票，就會開始收行李。",
                    "這一次，我一件都沒收。",
                    "N:他把船票交給你。",
                    "幫我把它釘在開墾紀錄牆上，好嗎？",
                    "旅人第一次，把路留在一個地方。"),
            } },
            { "officer", new[] {
                H(2, null, "守則沒有禁止", null,
                    "N:午餐時間，你看見韓副官一個人坐在食堂角落，準時地吃著配給。",
                    "N:你端著兩盤菜走過去，在他對面坐下。",
                    "……主廚。守則沒有寫可以和廚師一起吃飯。",
                    "N:他看著你端來的菜，沉默了很久。",
                    "但是，也沒有禁止。",
                    "N:他把配給推到一邊，拿起了叉子。"),
                H(8, () => Story.IsDone("c8_hearing"), "第八十四條", "手寫的第八十四條",
                    "主廚。公聽會之後，公司要我寫一份報告，說那份飛行紀錄是偽造的。",
                    "依照守則，我應該寫。我這輩子都照守則做事。",
                    "N:他翻到守則的最後一頁，拿出筆，寫下一行字。",
                    "「第八十四條：每週要和朋友吃一次飯。」",
                    "報告，我原封不動退回去了。理由欄寫的是「違反守則第八十四條」。",
                    "我選了殖民地。……我選了朋友。"),
            } },
            { "kid", new[] {
                H(2, null, "我只是想幫忙", null,
                    "N:你準備下潛的時候，總覺得身後有腳步聲。",
                    "N:一回頭，小豆正躲在氧氣罐後面，背著一個比他還大的背包。",
                    "主廚主廚！我也要一起下去！我可以幫你拿礦石！",
                    "N:話還沒說完，布洛克從後面一手把他拎了起來。",
                    "@town_miner:……太小。",
                    "我只是想幫忙嘛……",
                    "N:小豆嘟著嘴被拎走了，還一直回頭朝你揮手。"),
                H(8, () => Story.Reached("c10_voice"), "番茄湯", "小豆的第一張食譜",
                    "主廚，地球的代表團要來參加晚宴了，對不對？",
                    "我想……端一道我自己做的菜上去。",
                    "主廚可以教我做番茄湯嗎？就是我第一次跟你要番茄的那個！",
                    "N:你們在廚房練了一整個下午。第七鍋的時候，小豆的湯終於不再燒焦了。",
                    "老師說，代表團裡有一對夫妻……是我的爸爸媽媽。",
                    "我要讓他們知道，我在火星過得很好。"),
            } },
        };

        /// <summary>現在可以看的 2 顆心或 8 顆心事件（沒有就回傳 null）。8 顆心要先看過 5 顆心那段，也要到了章節門檻。</summary>
        public static HeartEvent DueHeartEvent(string id)
        {
            HeartEvent[] evs;
            if (!HeartEvents.TryGetValue(id, out evs) || GameState.Flag("town_met_" + id) == 0) return null;
            int h = Hearts(id);
            foreach (var e in evs)
            {
                if (h < e.Hearts || GameState.Flag("hev" + e.Hearts + "_" + id) > 0) continue;
                if (e.Hearts >= 8 && GameState.Flag("hev_" + id) == 0) continue;
                if (e.Need != null && !e.Need()) continue;
                return e;
            }
            return null;
        }

        /// <summary>這位居民現在有心事件可以看（2／5／8 顆心），頭上冒粉紅愛心。</summary>
        public static bool HeartDue(string id)
        {
            return DueHeartEvent(id) != null || SideContent.HeartEventDue(id);
        }

        /// <summary>把心事件的台詞轉成對話。</summary>
        public static Line[] EventLines(string id, string[] lines)
        {
            var list = new List<Line>();
            foreach (var t in lines)
            {
                if (t.StartsWith("N:")) list.Add(new Line { Speaker = null, Text = t.Substring(2) });
                else if (t.StartsWith("@"))
                {
                    int c = t.IndexOf(':');
                    list.Add(new Line { Speaker = t.Substring(1, c - 1), Text = t.Substring(c + 1) });
                }
                else list.Add(new Line { Speaker = "town_" + id, Text = t });
            }
            return list.ToArray();
        }

        /// <summary>收到的紀念品（掛在開墾紀錄牆）。</summary>
        public static List<string> Keepsakes()
        {
            var list = new List<string>();
            foreach (var kv in HeartEvents)
                foreach (var e in kv.Value)
                    if (e.Keepsake != null && GameState.Flag("hev" + e.Hearts + "_" + kv.Key) > 0)
                        list.Add(Get(kv.Key).Name + "：" + e.Keepsake);
            return list;
        }
    }
}
