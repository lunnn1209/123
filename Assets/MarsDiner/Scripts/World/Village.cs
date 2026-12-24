using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MarsDiner
{
    /// <summary>
    /// v0.67 晶語族村落：狀態與資料。
    /// 去村子的兩條路：① 赤岩地底 104 公尺的石門（傍晚順路去，逛完直接回餐館開店） ② 去過一次後，西邊荒地的「咕嚕的密道」（早上也能去）。
    /// 旗標：village_found 去過了、well_&lt;i&gt; 光井點亮了、well_day_&lt;i&gt; 哪天汲過、rune_&lt;i&gt; 符文解開了、
    ///       barter_day／barter_mask 今天換過哪幾格；統計：village_visit、wells、runes、barter。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class Village
    {
        public const string RoomName = "晶語族村落";
        public const int WellCost = 3;
        /// <summary>探勘時走進石門：結束下潛後先去村子（GameManager 用）。</summary>
        public static bool GoEvening;
        /// <summary>現在是「傍晚順路拜訪」：離開村子就回餐館開店。</summary>
        public static bool Evening;
        /// <summary>玩家現在人在村子裡（任務指引用）。</summary>
        public static bool Inside;

        public static bool Found { get { return GameState.Flag("village_found") > 0; } }
        /// <summary>長老歡迎過你了（舊存檔已經過了第 3 章也算）。</summary>
        public static bool Welcomed { get { return Story.IsDone("c3_village"); } }
        /// <summary>v0.72 結局「會下雨的星球」：村子淹在水裡了，村民都搬到地表。</summary>
        public static bool Sunk { get { return Endings.World == Endings.Rain; } }
        public static bool PassageOpen { get { return Found || Welcomed; } }
        /// <summary>地底的石門：接到「晶語族的村子」之後就在。</summary>
        public static bool GateOpen { get { return PassageOpen || Seeking; } }
        /// <summary>正在找村子（結晶會指路）。</summary>
        public static bool Seeking { get { return Story.State == 1 && !Story.AllDone && Story.Current.Id == "c3_village"; } }

        // ---- 光井
        /// <summary>第 7 章：守衛在吃光，井全部熄掉，修好之前都是暗的。</summary>
        public static bool Blackout { get { return !Story.AllDone && Story.Chapter == 7 && GameState.Flag("cs_c7_start") > 0 && !Story.IsDone("c7_village"); } }
        public static bool WellFixed(int i) { return GameState.Flag("well_" + i) > 0 || Story.IsDone("c7_village"); }
        public static bool Lit(int i) { return WellFixed(i) && !Blackout && !Prisms.Dark(i); }
        /// <summary>看起來有沒有在發光。「安靜下來的星球」之後，井都暗了，改由大家搖發電機點燈。</summary>
        public static bool Shining(int i) { return Lit(i) && Endings.World != Endings.Quiet; }
        public static int LitCount { get { int n = 0; for (int i = 0; i < 3; i++) if (Lit(i)) n++; return n; } }
        public static int FixedCount { get { int n = 0; for (int i = 0; i < 3; i++) if (WellFixed(i)) n++; return n; } }

        // ---- 符文
        public static readonly string[] RuneWord = { "光", "水", "心" };
        public static bool Rune(int i) { return GameState.Flag("rune_" + i) > 0; }
        public static int RuneCount { get { int n = 0; for (int i = 0; i < 3; i++) if (Rune(i)) n++; return n; } }
        public static bool RuneLight { get { return Rune(0); } }                       // 地底身上的微光變亮
        public static int EnergyBonus { get { return Rune(1) ? 10 : 0; } }             // 每天早上體力
        public static float OxygenBonus { get { return Rune(2) ? 10f : 0f; } }         // 氧氣上限
        public static readonly string[] RunePerk =
        {
            "地底身上多一圈光，不插火把也看得到周圍", "喝得到光井的水，每天早上體力 +10", "氧氣上限 +10 秒",
        };
        public static readonly string[] RuneMeaning =
        {
            "「光」——我們用光記路。跟著它亮的順序走，就能回家。",
            "「水」——水會往身邊流。你動一個，旁邊的也會跟著動。",
            "「心」——不要追它。等它跳的那一下，再把手放上去。",
        };

        public static void SolveRune(int i)
        {
            GameState.Flags["rune_" + i] = 1;
            Story.MaxStat("runes", RuneCount);
            Goals.AddXp(15);
            Story.Tick();
        }

        // ================================================================ 以物易物

        public class Offer
        {
            public string Give, Get;
            public int GiveN, GetN, FromChapter;
            /// <summary>要換過幾次之後才會出現（交情）。</summary>
            public int Bond;
        }

        static Offer O(string give, int gn, string get, int n, int bond = 0, int ch = 3) { return new Offer { Give = give, GiveN = gn, Get = get, GetN = n, Bond = bond, FromChapter = ch }; }

        // 晶語族想要的是地表長的東西；拿地底的東西來換
        public static readonly Offer[] AllOffers =
        {
            O("potato", 3, "microbe", 3), O("tomato", 3, "microbe", 4), O("wheat", 4, "gold", 1), O("strawberry", 3, "rare", 1),
            O("potato", 5, "titanium", 3), O("tomato", 2, "gold", 1), O("wheat", 3, "ice", 6), O("meat", 4, "titanium", 4),
            O("fungus", 5, "seed:strawberry", 3), O("fungus", 4, "seed:tomato", 3), O("pepper", 2, "pearl", 1), O("iron", 10, "microbe", 4),
            O("jam", 2, "rare", 1), O("sundried", 2, "gold", 2), O("pickle", 2, "pearl", 1), O("redcarp", 2, "pearl", 1), O("trout", 2, "gold", 2),
            O("marsegg", 2, "pearl", 1), O("marsmilk", 2, "gold", 2), O("ice", 6, "torch", 6),
            O("strawberry", 4, "beacon", 1, 5), O("tomato", 5, "rare", 2, 5), O("potato", 4, "net", 3, 5), O("wheat", 6, "pearl", 2, 5),
            O("jam", 3, "rare", 3, 12), O("strawberry", 6, "pearl", 4, 12, 5), O("pepper", 4, "rare", 2, 12, 5),
        };

        public static int Trades { get { return Story.Stat("barter"); } }
        public static int Slots { get { return 3 + (Trades >= 5 ? 1 : 0) + (Trades >= 12 ? 1 : 0); } }
        public static string BondText
        {
            get
            {
                int t = Trades;
                if (t >= 12) return "老朋友（每天 5 格）";
                if (t >= 5) return "熟客（每天 4 格，再換 " + (12 - t) + " 次變老朋友）";
                return "新客人（每天 3 格，再換 " + (5 - t) + " 次變熟客）";
            }
        }

        static bool Known(string id)
        {
            switch (id) // 牧場、魚、加工品：手上拿過才會出現，免得一直抽到換不了的
            {
                case "jam": case "sundried": case "pickle": case "redcarp": case "trout": case "marsegg": case "marsmilk": case "pepper":
                    return Story.Stat("got_" + id) > 0 || Have(id) > 0;
            }
            return true;
        }

        /// <summary>今天的交換（同一天固定）。</summary>
        public static List<Offer> Today()
        {
            var rng = new System.Random(GameState.Day * 131 + 7);
            var pool = AllOffers.Where(o => o.Bond <= Trades0 && Story.Chapter >= o.FromChapter && Known(o.Give)).OrderBy(o => rng.Next()).ToList();
            var list = new List<Offer>();
            foreach (var o in pool)
            {
                if (list.Any(x => x.Give == o.Give || x.Get == o.Get)) continue; // 同一天不重複，換起來比較有變化
                list.Add(o);
                if (list.Count >= Slots0) break;
            }
            return list;
        }

        // 今天開攤時的交情（換到一半升級，今天的清單不要變）
        static int Trades0 { get { EnsureDay(); return GameState.Flag("barter_bond"); } }
        static int Slots0 { get { int t = Trades0; return 3 + (t >= 5 ? 1 : 0) + (t >= 12 ? 1 : 0); } }
        static void EnsureDay()
        {
            if (GameState.Flag("barter_day") == GameState.Day) return;
            GameState.Flags["barter_day"] = GameState.Day;
            GameState.Flags["barter_mask"] = 0;
            GameState.Flags["barter_bond"] = Trades;
        }

        public static bool Used(int i) { EnsureDay(); return (GameState.Flag("barter_mask") & (1 << i)) != 0; }
        public static int Have(string id) { return GameState.IsMineral(id) ? GameState.Minerals[id] : (GameState.Storage.ContainsKey(id) ? GameState.Storage[id] : 0); }
        public static string NameOf(string id)
        {
            if (id.StartsWith("seed:")) return GameState.Crop(id.Substring(5)).SeedName;
            return id == "beacon" ? "中繼信標" : id == "torch" ? "火把" : id == "net" ? "電擊網" : GameState.ItemName(id);
        }

        public static bool CanTrade(int i, Offer o) { return !Used(i) && Have(o.Give) >= o.GiveN; }

        public static void Trade(int i, Offer o)
        {
            if (!CanTrade(i, o)) return;
            if (GameState.IsMineral(o.Give)) GameState.Minerals[o.Give] -= o.GiveN; else GameState.Storage[o.Give] -= o.GiveN;
            if (o.Get.StartsWith("seed:")) GameState.Seeds[o.Get.Substring(5)] += o.GetN;
            else if (o.Get == "beacon") Elevator.Items += o.GetN;
            else if (o.Get == "torch") GameState.Torches += o.GetN;
            else if (o.Get == "net") Kitchen.Nets += o.GetN;
            else if (GameState.IsMineral(o.Get)) GameState.Minerals[o.Get] += o.GetN;
            else { GameState.Storage[o.Get] += o.GetN; Story.AddStat("got_" + o.Get, o.GetN); }
            GameState.Flags["barter_mask"] = GameState.Flag("barter_mask") | (1 << i);
            Story.AddStat("barter");
            Goals.AddXp(5);
            Sfx.Play("coin", 0.8f, 0.8f);
        }

        // ================================================================ 村民

        public class Folk
        {
            public string Id, Sprite;
            public Vector2 Pos;
            /// <summary>第一次說話。</summary>
            public string[] Intro;
            /// <summary>井還沒亮／全亮了／第 7 章熄掉／第 8 章以後。</summary>
            public string[] Dark, Bright, Out, Later;
        }

        public static readonly Folk[] All =
        {
            new Folk { Id = "vil_lulu", Sprite = "Chars/vil_lulu", Pos = new Vector2(12.7f, 6.6f),
                Intro = new[] { "哇！真的是地表的人！你身上有陽光的味道！……咦，陽光是這個味道嗎？", "我是露露，管交換攤的。我們不用錢，用東西換東西。地表種的東西，我全都要！" },
                Dark = new[] { "太暗了啦，我昨天把鈦礦當成馬鈴薯賣掉了。", "番茄！你有沒有番茄！那個紅色的，在黑黑的地方看起來像小燈。" },
                Bright = new[] { "亮了之後，大家才發現我的攤子有多漂亮。嘿嘿。", "跟我換越多次，我就把越好的東西拿出來。做生意要看交情嘛。", "聽說你在上面用「錢」？一張紙可以換一碗麵？……你們是不是被騙了？" },
                Out = new[] { "又暗了……我不敢開燈，怕守衛看到。你還是可以換東西，我用摸的。" },
                Later = new[] { "我上去過了！我看到補給站！那麼大一間，全部都是攤子！我回來哭了一個晚上。", "等我存夠了草莓，我要在你們餐館隔壁開分店。" } },
            new Folk { Id = "vil_shi", Sprite = "Chars/vil_shi", Pos = new Vector2(10.4f, 11.3f),
                Intro = new[] { "……地表的人。腳步聲很重。", "我是石伯，守井的。這三口井，守了六十年。沒看它們全黑過。" },
                Dark = new[] { "光井不燒火。養在裡面的小東西會發光。小東西死了，井就黑了。", "三個。一口井放三個發光微生物，牠們自己會多起來。" },
                Bright = new[] { "……亮了。我活到這把年紀，手還會抖。", "每天汲一次就好。汲太多，牠們會不高興。", "井的水是溫的。心在下面燒著水呢。" },
                Out = new[] { "不是微生物死了。是有東西在吃光。……在神殿下面。" },
                Later = new[] { "你們那個芮塔，扳手拿得不錯。……別跟她說是我說的。", "地表的水是冷的。我不習慣。但是麵，好吃。" } },
            new Folk { Id = "vil_mimi", Sprite = "Chars/vil_mimi", Pos = new Vector2(24.2f, 9.2f),
                Intro = new[] { "你是大人還是小孩？你的頭好大！……那是帽子？可以拿下來嗎？", "我是米米！我長大要去看太陽！咕嚕哥哥說太陽是圓的，可是他也說麵是長的，我不知道要相信哪一個。" },
                Dark = new[] { "我不怕黑喔。……你可以在這裡多站一下嗎？", "那顆大結晶會跳！我數過，要數到七，再多一點點！" },
                Bright = new[] { "我看得到自己的影子了！它一直學我！", "石碑上的字會動，我看過。阿音姐姐說那不是動，是在唱歌。", "上面有小孩嗎？他們也要學寫「光」嗎？" },
                Out = new[] { "影子不見了……它是不是也怕守衛？" },
                Later = new[] { "我認識小豆了！他說要帶我去看夕陽，藍色的！", "太陽真的是圓的！麵也真的是長的！咕嚕哥哥都沒有騙我！" } },
            new Folk { Id = "vil_guang", Sprite = "Chars/vil_guang", Pos = new Vector2(22.2f, 8.4f),
                Intro = new[] { "你、你好。我是光光。……你的頭上有一盞燈。你也是光井嗎？" },
                Dark = new[] { "媽媽說，我的名字是「光」。可是我還沒有看過三口井一起亮。" },
                Bright = new[] { "三口都亮了！現在我的名字，大家都看得到了。", "小石說他不怕黑。可是他都走在我後面。" },
                Out = new[] { "……我把名字借給井，可不可以？" },
                Later = new[] { "學校的窗戶好大。我每次都坐在有太陽的位子。", "我畫了一張地球。小豆說，海要再藍一點。" } },
            new Folk { Id = "vil_stone", Sprite = "Chars/vil_stone", Pos = new Vector2(15.4f, 8.6f),
                Intro = new[] { "我是小石。石伯是我爺爺。……我一點都不怕你喔。" },
                Dark = new[] { "爺爺說井會好的。爺爺說的話都是真的。……大概。" },
                Bright = new[] { "我幫爺爺汲水！一天只能汲一次，多汲會被罵。", "我撿到一顆圓圓的石頭。你要看嗎？只可以看，不可以拿。" },
                Out = new[] { "我沒有哭。是水滴下來。" },
                Later = new[] { "小豆分我一顆彈珠。裡面有一個小小的太陽！", "太陽晒久了，頭頂會燙燙的。好好玩。" } },
            new Folk { Id = "vil_ayin", Sprite = "Chars/vil_ayin", Pos = new Vector2(27.3f, 11.2f),
                Intro = new[] { "……（她哼完最後一個音才睜開眼睛。）", "你好。我是阿音。村子的事情，都放在歌裡。石碑上的字，也是唱出來的。" },
                Dark = new[] { "石碑要靠光井的光才讀得到。井不亮，字也睡著了。", "很久沒有唱亮的歌了。" },
                Bright = new[] { "光的字，記住它亮的順序。慢慢來，它會再唱一次。", "水的字，碰一格，旁邊的也會動。從最上面一排開始想。", "心的字，不要追。跟著它呼吸，圈圈縮到底的時候，再按下去。" },
                Out = new[] { "我唱小聲一點。……太安靜的話，大家會更怕。" },
                Later = new[] { "你們那裡有個叫點唱機的東西。我站在前面，聽了一整個下午。", "我在寫一首新的歌。裡面有湯的聲音。" } },
            new Folk { Id = "vil_hui", Sprite = "Chars/vil_hui", Pos = new Vector2(17.5f, 4.4f),
                Intro = new[] { "站住。……咕嚕帶來的？", "我是灰灰，看門的。村子從來沒有讓地表的人進來過。你是第一個。別亂摸。" },
                Dark = new[] { "別亂走。這麼暗，踩到別人的蘑菇怎麼辦。", "長老在最裡面。走過心晶，往上。" },
                Bright = new[] { "……我收回那句「別亂摸」。你可以摸一點點。", "我每天在這裡站著，聽你們地表的電鑽聲。以前覺得吵。現在，聽得出哪一個是你。" },
                Out = new[] { "門我會守著。你去找那個吃光的東西。……小心。" },
                Later = new[] { "現在來的人太多了，我都不知道要攔誰。", "上次去你的店，我坐在門口那一桌。……習慣了。" } },
        };

        static readonly string[] GurooEvening =
        {
            "我以為你們知道我住在地底，就不會再讓我進餐館了。……謝謝主廚。",
            "這裡的每一條路我都會走。小時候，井還很亮。",
            "慢慢逛。要回去開店的時候，從下面那個出口走，我知道近路。",
        };

        static int talkN;
        public static string Pick(string[] a) { return a[Mathf.Abs(GameState.Day * 3 + talkN++) % a.Length]; }

        public static Line[] TalkLines(string id)
        {
            if (id == "town_alien") return new[] { new Line { Speaker = id, Text = Pick(GurooEvening) } };
            var f = All.First(x => x.Id == id);
            if (GameState.Flag("met_" + id) == 0)
            {
                GameState.Flags["met_" + id] = 1;
                return f.Intro.Select(t => new Line { Speaker = id, Text = t }).ToArray();
            }
            var set = Blackout ? f.Out : (LitCount < 3 ? f.Dark : (Story.IsDone("c7_village") ? f.Later : f.Bright));
            return new[] { new Line { Speaker = id, Text = Pick(set) } };
        }

        /// <summary>長老沒有劇情要講的時候。</summary>
        public static Line ElderChatter()
        {
            string t;
            if (Blackout) t = Pick(new[] { "光被吃掉了。但是，我們經歷過更黑的時候。", "守衛不是壞的。它只是忘了自己在守什麼。" });
            else if (LitCount < 3) t = "井還黑著。一口井，要 " + WellCost + " 個發光的小東西。……拜託你了。";
            else if (RuneCount < 3) t = Pick(new[] { "井亮了，石碑就醒了。去讀讀看，那是我們教孩子的第一課。", "讀不懂也沒關係。問問阿音，她把字都放在歌裡。" });
            else if (Story.IsDone("c7_village")) t = Pick(new[] { "地表的風，吹在臉上會癢。……我喜歡。", "你常來。村子的門，已經忘記怎麼關上了。" });
            else t = Pick(new[] { "心，今天也在跳。很慢，很穩。", "光、水、心。你的湯裡，三樣都有。", "咕嚕小時候，常常偷吃祭壇上的蘑菇。……別說是我告訴你的。" });
            return new Line { Speaker = "elder", Text = t };
        }
    }

    // ================================================================ 村子的房間（執行時建立，不用重建地圖 Prefab）

    /// <summary>把村子蓋在地圖外面（x = 800），井亮幾口，整個村子就亮幾分。</summary>
    public class VillageRoom : MonoBehaviour
    {
        const int W = 38, H = 26;
        static readonly Vector3 Origin = new Vector3(800f, 0f, 0f);
        static readonly Vector2[] WellPos = { new Vector2(6.4f, 12.4f), new Vector2(31.6f, 12.4f), new Vector2(14.6f, 19.6f) };
        static readonly Vector2[] StelePos = { new Vector2(9.2f, 14.6f), new Vector2(28.8f, 14.6f), new Vector2(17.6f, 21.4f) };
        static readonly Vector2[] MuralPos = { new Vector2(11.2f, 20.8f), new Vector2(24.2f, 21.0f), new Vector2(27.5f, 20.8f) };
        static readonly Color DarkTint = GameState.Hex("#5a628c"), Mint = GameState.Hex("#7dffe0"), Pink = GameState.Hex("#ff9acb");

        public Transform Entry;
        public DoorLink Exit;
        /// <summary>岩壁的顏色（鏡頭照到房間外面時的背景，跟著亮度變）。</summary>
        public Color RockColor { get; private set; }
        InteriorRoom room;
        readonly List<SpriteRenderer> dim = new List<SpriteRenderer>();
        readonly SpriteRenderer[] wellGlow = new SpriteRenderer[3];
        SpriteRenderer heartGlow, bigGlow;
        float lit = -1f, t;

        static bool In(float x, float y, float cx, float cy, float rx, float ry)
        {
            float a = (x - cx) / rx, b = (y - cy) / ry;
            return a * a + b * b < 1f + 0.13f * Mathf.Sin(x * 1.7f + y * 2.3f);
        }

        static bool Floor(int cx, int cy)
        {
            if (cx < 1 || cy < 1 || cx > W - 2 || cy > H - 3) return false;
            float x = cx + 0.5f, y = cy + 0.5f;
            if (cx >= 17 && cx <= 20 && cy <= 8) return true;                       // 入口通道
            return In(x, y, 19, 12.3f, 10.5f, 5.6f) || In(x, y, 7, 13, 5.6f, 4.6f) || In(x, y, 31, 13, 5.6f, 4.6f) // 廣場、左右光井
                || In(x, y, 19, 20, 8.6f, 3.6f)                                       // 長老與心之井
                || In(x, y, 9.6f, 6.3f, 6.2f, 3.4f) || In(x, y, 28.4f, 6.3f, 6.2f, 3.4f) // 交換攤、住家
                || In(x, y, 7.6f, 19.4f, 5f, 3f) || In(x, y, 30.4f, 19.4f, 5f, 3f)
                || (cy >= 14 && cy <= 18 && (cx >= 17 && cx <= 20 || cx >= 6 && cx <= 8 || cx >= 29 && cx <= 31))
                || (cy >= 4 && cy <= 6 && cx >= 10 && cx <= 28)                      // 入口通往攤子和住家
                || (cy >= 7 && cy <= 10 && (cx >= 8 && cx <= 11 || cx >= 26 && cx <= 29));
        }

        static bool Path(int cx, int cy)
        {
            if ((cx == 18 || cx == 19) && cy <= 20) return true;
            if (cy == 11 && cx >= 7 && cx <= 31) return true;
            if (cy == 5 && cx >= 9 && cx <= 29) return true;
            float r = Vector2.Distance(new Vector2(cx + 0.5f, (cy + 0.5f - 12f) * 1.35f), new Vector2(19f, 0f));
            return r > 3.2f && r < 4.9f;
        }

        static int Hash(int x, int y) { unchecked { return Mathf.Abs((x * 73856093) ^ (y * 19349663) ^ (x * y * 83492791)) % 997; } }

        static readonly Dictionary<string, Tile> tiles = new Dictionary<string, Tile>();
        static Tile T(string path, bool solid)
        {
            Tile tl;
            if (tiles.TryGetValue(path, out tl) && tl != null && tl.sprite != null) return tl;
            tl = ScriptableObject.CreateInstance<Tile>();
            tl.sprite = WorldArt.Get(path);
            tl.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            tiles[path] = tl;
            return tl;
        }

        public static VillageRoom Build(WorldMap map)
        {
            var root = new GameObject("Room_village");
            root.transform.SetParent(map.transform, false);
            root.transform.position = Origin;
            var v = root.AddComponent<VillageRoom>();
            v.room = root.AddComponent<InteriorRoom>();
            v.room.roomName = Village.RoomName;
            var g = new GameObject("Grid");
            g.transform.SetParent(root.transform, false);
            g.AddComponent<Grid>();
            v.room.floor = Layer(g.transform, "Floor", -5000);
            v.room.walls = Layer(g.transform, "Walls", -4600);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var c = new Vector3Int(x, y, 0);
                    int h = Hash(x, y);
                    if (Floor(x, y)) v.room.floor.SetTile(c, T(Path(x, y) ? "Tiles/vil_path_" + h % 2 : "Tiles/vil_floor_" + h % 4, false));
                    else v.room.walls.SetTile(c, T(Floor(x, y - 1) ? "Tiles/vil_face_" + (h % 5 < 3 ? 0 : 1 + h % 2) : "Tiles/vil_top_" + h % 2, true));
                }
            v.room.walls.gameObject.AddComponent<TilemapCollider2D>();
            v.Populate();
            return v;
        }

        static Tilemap Layer(Transform parent, string name, int order)
        {
            var o = new GameObject(name);
            o.transform.SetParent(parent, false);
            var tm = o.AddComponent<Tilemap>();
            o.AddComponent<TilemapRenderer>().sortingOrder = order;
            return tm;
        }

        SpriteRenderer Put(string name, string sprite, Vector2 p, Vector2 box, bool dims = true)
        {
            var o = new GameObject(name);
            o.transform.SetParent(transform, false);
            o.transform.localPosition = new Vector3(p.x, p.y, 0);
            var sr = o.AddComponent<SpriteRenderer>();
            sr.sprite = WorldArt.Get(sprite);
            if (box.x > 0)
            {
                var c = o.AddComponent<BoxCollider2D>();
                c.size = box;
                c.offset = new Vector2(0, box.y / 2f);
            }
            if (dims) dim.Add(sr);
            return sr;
        }

        /// <summary>v0.71 結局「安靜下來的星球」：廣場上的手搖發電機。</summary>
        public void AddCrank()
        {
            var g = Put("Crank", "Objects/generator", new Vector2(22.6f, 9.6f), new Vector2(1.1f, 0.5f), false);
            Glow(new Vector2(22.6f, 10.4f), 5f, new Color(1f, 0.82f, 0.45f, 0.5f));
            g.gameObject.AddComponent<VillageCrank>().range = 1.8f;
            for (int i = 0; i < 3; i++) // 每口井旁邊一盞搖出來的燈
            {
                Put("CrankLamp_" + i, "Objects/stormlamp_on", WellPos[i] + new Vector2(1.7f, 0.1f), new Vector2(0.4f, 0.3f), false);
                Glow(WellPos[i] + new Vector2(1.7f, 1.2f), 7f, new Color(1f, 0.8f, 0.42f, 0.55f));
            }
        }

        SpriteRenderer Glow(Vector2 p, float size, Color c)
        {
            var sr = Put("Glow", "Objects/vil_glow", p - new Vector2(0, size / 2f), Vector2.zero, false);
            sr.transform.localScale = Vector3.one * (size / 4f); // 圖是 4 格寬
            sr.color = c;
            return sr;
        }

        void Populate()
        {
            Put("Heart", "Objects/vil_heart", new Vector2(19f, 11.2f), new Vector2(2.3f, 1.0f), false);
            heartGlow = Glow(new Vector2(19f, 12.6f), 9f, Pink);
            bigGlow = Glow(new Vector2(19f, 12f), 30f, new Color(1, 1, 1, 0));
            for (int i = 0; i < 3; i++)
            {
                wellGlow[i] = Glow(WellPos[i] + new Vector2(0, 0.8f), 11f, new Color(Mint.r, Mint.g, Mint.b, 0));
                var w = Put("Well_" + i, "Objects/vil_well_off", WellPos[i], new Vector2(1.7f, 0.9f), false).gameObject.AddComponent<LightWell>();
                w.index = i; w.range = 1.7f; w.interactOffset = new Vector2(0, 0.3f);
                var s = Put("Stele_" + i, "Objects/vil_stele_" + i + "_off", StelePos[i], new Vector2(0.9f, 0.4f)).gameObject.AddComponent<RuneStele>();
                s.index = i; s.range = 1.4f; s.interactOffset = new Vector2(0, -0.1f);
            }
            Put("Hut_a", "Objects/vil_hut_a", new Vector2(28.6f, 6.9f), new Vector2(2.7f, 1.1f));
            Put("Hut_b", "Objects/vil_hut_b", new Vector2(7.4f, 19.6f), new Vector2(2.7f, 1.1f));
            Put("Hut_c", "Objects/vil_hut_a", new Vector2(30.6f, 19.6f), new Vector2(2.7f, 1.1f));
            var st = Put("BarterStall", "Objects/vil_stall", new Vector2(9.6f, 6.6f), new Vector2(2.3f, 0.8f)).gameObject.AddComponent<BarterStall>();
            st.range = 1.6f; st.interactOffset = new Vector2(0, -0.1f);

            // 出口：往下走出去
            var ex = new GameObject("VillageExit");
            ex.transform.SetParent(transform, false);
            ex.transform.localPosition = new Vector3(19f, 1.4f, 0);
            Exit = ex.AddComponent<DoorLink>();
            Exit.label = Village.Evening ? "回餐館開店" : "回地表";
            Exit.walkIn = new Vector2(0, -1);
            Exit.autoRadius = 1.6f;
            Exit.range = 1.5f;
            Glow(new Vector2(19f, 1.2f), 5f, new Color(Mint.r, Mint.g, Mint.b, 0.5f));
            Put("ExitCrystal", "Objects/vil_crystal_a", new Vector2(17.45f, 1.15f), Vector2.zero, false);
            Put("ExitCrystal", "Objects/vil_crystal_a", new Vector2(20.55f, 1.15f), Vector2.zero, false);
            var en = new GameObject("VillageEntry").transform;
            en.SetParent(transform, false);
            en.localPosition = new Vector3(19f, 3.1f, 0);
            Entry = en;
            Exit.target = en; // 早上的版本由 WorldPhase 改成密道口

            // v0.70 祖先的畫（第 7 章）
            for (int i = 0; i < 3; i++)
            {
                var m = Put("Mural_" + i, "Objects/vil_mural_" + i + "_off", MuralPos[i], new Vector2(2.4f, 0.5f)).gameObject.AddComponent<Mural>();
                m.index = i; m.range = 1.8f; m.interactOffset = new Vector2(0, -0.1f);
            }

            // 長老（主線 NPC）
            var el = Put("NPC_elder", "Chars/npc_elder_0", new Vector2(21.4f, 19.6f), new Vector2(0.9f, 0.35f), false).gameObject.AddComponent<NpcActor>();
            el.npcId = "elder"; el.fromChapter = 1; el.range = 1.6f;
            foreach (var f in Village.All) AddFolk(f.Id, f.Sprite, f.Pos);
            if (Village.Evening) AddFolk("town_alien", null, new Vector2(20.6f, 4.8f));

            // 採集點
            Forage("vil_forage_a", "fungus", new Vector2(24.5f, 15.4f), 2, 2);
            Forage("vil_forage_b", "microbe", new Vector2(13.4f, 14.9f), 1, 3);
            Forage("vil_forage_c", "fungus", new Vector2(5.2f, 5.6f), 2, 2);

            // 牆邊的結晶和蘑菇
            var taken = new List<Vector2>(WellPos);
            taken.AddRange(StelePos);
            foreach (var m in MuralPos) { taken.Add(m); taken.Add(m + new Vector2(0.8f, 0)); taken.Add(m - new Vector2(0.8f, 0)); }
            taken.AddRange(new[] { new Vector2(28.6f, 6.9f), new Vector2(7.4f, 19.6f), new Vector2(30.6f, 19.6f), new Vector2(9.6f, 6.6f) });
            string[] deco = { "vil_crystal_a", "vil_mushroom_a", "vil_crystal_b", "vil_mushroom_b" };
            for (int y = 2; y < H - 1; y++)
                for (int x = 1; x < W - 1; x++)
                {
                    if (!Floor(x, y) || Path(x, y) || Hash(x + 5, y + 3) % 100 > 38) continue;
                    if (Floor(x, y + 1) && Floor(x - 1, y) && Floor(x + 1, y)) continue; // 只放牆邊
                    var p = new Vector2(x + 0.5f, y + (Floor(x, y + 1) ? 0.2f : 0.5f));
                    if (taken.Any(q => Mathf.Abs(q.x - p.x) < 1.9f && p.y > q.y - 0.9f && p.y < q.y + 1.6f)) continue;
                    taken.Add(p);
                    Put("Deco", "Objects/" + deco[Hash(x, y + 9) % 4], p, Vector2.zero, false);
                }
        }

        void AddFolk(string id, string sprite, Vector2 p)
        {
            var n = Put("Folk_" + id, sprite == null ? "Chars/town_alien" : sprite + "_0", p, new Vector2(0.8f, 0.3f), false).gameObject.AddComponent<VillageNpc>();
            n.folkId = id; n.sprite = sprite; n.range = 1.5f;
        }

        void Forage(string id, string item, Vector2 p, int n, int days)
        {
            var f = Put(id, "Objects/forage_" + item, p, Vector2.zero, false).gameObject.AddComponent<ForageSpot>();
            f.spotId = id; f.itemId = item; f.amount = n; f.respawnDays = days;
            f.fullSprite = WorldArt.Get("Objects/forage_" + item);
            f.emptySprite = WorldArt.Get("Objects/forage_empty");
        }

        void Start()
        {
            foreach (var g in new[] { heartGlow, bigGlow, wellGlow[0], wellGlow[1], wellGlow[2] }) g.sortingOrder = -4550; // 光照在地上，在人物和物件下面
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true)) if (sr.name == "Glow") sr.sortingOrder = -4550;
        }

        void Update()
        {
            t += Time.deltaTime;
            float goal = Village.LitCount / 3f;
            lit = lit < 0 ? goal : Mathf.MoveTowards(lit, goal, Time.deltaTime * 0.35f);
            var c = Color.Lerp(DarkTint, Color.white, lit);
            room.floor.color = c;
            var wc = Color.Lerp(DarkTint, Color.white, lit * 0.85f);
            room.walls.color = wc;
            RockColor = new Color(0.081f * wc.r, 0.100f * wc.g, 0.185f * wc.b);
            foreach (var sr in dim)
            {
                if (sr == null) continue;
                var k = c; k.a = sr.color.a; // 透明度留給「人物走到後面」的效果
                sr.color = k;
            }
            for (int i = 0; i < 3; i++)
            {
                var w = wellGlow[i].color;
                w.a = Mathf.MoveTowards(w.a, Village.Shining(i) ? 0.62f + 0.08f * Mathf.Sin(t * 1.6f + i * 2f) : 0f, Time.deltaTime * 0.7f);
                wellGlow[i].color = w;
            }
            // 心晶：7.3 秒跳一次（咚、咚）
            float p = t % 7.3f;
            float beat = Mathf.Exp(-(p - 0.3f) * (p - 0.3f) / 0.02f) + 0.6f * Mathf.Exp(-(p - 0.72f) * (p - 0.72f) / 0.03f);
            heartGlow.color = new Color(Pink.r, Pink.g, Pink.b, 0.28f + 0.55f * beat + 0.12f * lit);
            bigGlow.color = new Color(0.85f, 0.95f, 1f, 0.16f * lit);
        }
    }

    // ================================================================ 村子裡可以互動的東西

    /// <summary>光井：放 3 個發光微生物點亮，之後每天可以汲一個。</summary>
    public class LightWell : Interactable
    {
        public int index;
        SpriteRenderer sr;
        bool shown, on;

        public override string Prompt
        {
            get
            {
                if (Prisms.Dark(index)) return "轉鏡子，把光引回來"; // v0.71
                if (Village.Blackout) return "看看熄滅的光井";
                if (!Village.WellFixed(index)) return Village.Welcomed ? "點亮光井（發光微生物 " + Village.Have("microbe") + "/" + Village.WellCost + "）" : "看看黑掉的井";
                if (Endings.World == Endings.Quiet) return "看看睡著的光井";
                return Drawn ? "看看光井" : "汲一點光（發光微生物 +1）";
            }
        }

        bool Drawn { get { return GameState.Flag("well_day_" + index) == GameState.Day; } }

        void Update()
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            bool l = Village.Shining(index);
            if (shown && l == on) return;
            shown = true; on = l;
            sr.sprite = WorldArt.Get("Objects/vil_well_" + (l ? "on" : "off"));
        }

        public override void Interact(WorldPhase world)
        {
            world.FacePlayerToward(transform.position);
            if (Prisms.Dark(index)) { Prisms.Fix(world, index, transform.position); return; }
            if (Village.Blackout) { world.ShowMsg("井裡一點光都沒有。微生物還活著，但是光一冒出來就被吃掉了……", 3.5f); return; }
            if (Village.WellFixed(index) && Endings.World == Endings.Quiet) { world.ShowMsg("井睡著了。旁邊的燈亮著，是大家輪流搖出來的。", 3f); return; }
            if (Village.WellFixed(index))
            {
                if (Drawn) { world.ShowMsg("井裡的光暖暖的，在慢慢長回來。明天再汲。", 2.5f); return; }
                GameState.Flags["well_day_" + index] = GameState.Day;
                GameState.Storage["microbe"] += 1;
                Story.AddStat("got_microbe");
                Sfx.Play("water", 0.7f, 1.3f);
                world.Float(transform.position + Vector3.up * 1.6f, "+1 發光微生物", GameState.Item("microbe").Color);
                Story.Tick();
                return;
            }
            if (!Village.Welcomed) { world.ShowMsg("井裡黑黑的，摸起來還有一點溫度。先去跟長老打招呼吧。", 3f); return; }
            if (Village.Have("microbe") < Village.WellCost)
            {
                world.ShowMsg("要 " + Village.WellCost + " 個" + Ui.Y("發光微生物") + "才點得亮（現在有 " + Village.Have("microbe") + " 個）。菌洞層（70 公尺以下）找發綠光的，或跟露露換。", 4f);
                return;
            }
            GameState.Storage["microbe"] -= Village.WellCost;
            GameState.Flags["well_" + index] = 1;
            GameState.Flags["well_day_" + index] = GameState.Day; // 今天先讓牠們適應
            Story.MaxStat("wells", Village.FixedCount);
            Goals.AddXp(10);
            Sfx.Play("levelup", 0.9f, 1.1f);
            world.Float(transform.position + Vector3.up * 1.6f, "光井亮了！", Ui.Cyan);
            int left = 3 - Village.FixedCount;
            world.ShowMsg(left > 0 ? "一圈光從井底慢慢浮上來。村子亮了一點。（還有 " + left + " 口）" : "三口光井都亮了！整個村子亮了起來，有人在歡呼。", 4f);
            Story.Tick();
        }
    }

    /// <summary>符文石碑：旁邊的光井亮了才讀得到，解開小謎題拿永久加成。</summary>
    public class RuneStele : Interactable
    {
        public int index;
        SpriteRenderer sr;
        int shown = -1;

        bool Ready { get { return Village.Lit(index) && Story.IsDone("c3_wells"); } }
        public override string Prompt { get { return Village.Rune(index) ? "讀石碑「" + Village.RuneWord[index] + "」" : (Ready ? "解讀符文" : "看看石碑"); } }

        void Update()
        {
            int s = Village.Rune(index) || (Ready && Mathf.Repeat(Time.time, 1.6f) < 0.8f) ? 1 : 0; // 還沒解的會一閃一閃
            if (s == shown) return;
            shown = s;
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            sr.sprite = WorldArt.Get("Objects/vil_stele_" + index + (s == 1 ? "_on" : "_off"));
        }

        public override void Interact(WorldPhase world)
        {
            world.FacePlayerToward(transform.position);
            if (Village.Rune(index))
            {
                DialogueBox.Play(new[] { new Line { Text = Village.RuneMeaning[index] + "\n\n<color=#8a93a8>" + Village.RunePerk[index] + "</color>" } }, null);
                return;
            }
            if (!Ready)
            {
                world.ShowMsg(Village.Lit(index) ? "符文微微發亮，但是還讀不出來。三口光井都亮了、跟長老說過之後再來。" : "上面刻著符文，太暗了看不清楚。旁邊的光井亮了才讀得到。", 3.5f);
                return;
            }
            RunePuzzle.Open(world.transform, index, () =>
            {
                Village.SolveRune(index);
                Sfx.Play("levelup", 0.9f);
                DialogueBox.Play(new[]
                {
                    new Line { Text = "符文亮了起來。你讀懂了這個字：\n<size=40>" + Ui.C(Village.RuneWord[index]) + "</size>\n" + Village.RuneMeaning[index] },
                    new Line { Text = "【晶語族的祝福】" + Ui.Y(Village.RunePerk[index]) + "\n<color=#8a93a8>（永久有效）</color>" },
                }, null);
            });
        }
    }

    /// <summary>交換攤：按 E 看今天的以物易物。</summary>
    public class BarterStall : Interactable
    {
        public override string Prompt { get { return "看看交換攤"; } }
        public override void Interact(WorldPhase world)
        {
            world.FacePlayerToward(transform.position);
            if (!Village.Welcomed)
            {
                DialogueBox.Play(new[] { new Line { Speaker = "vil_lulu", Text = "等一下等一下！你還沒見過長老吧？先去打招呼，我才可以跟你換東西！他在最裡面，走過那顆大結晶就到了。" } }, null);
                return;
            }
            BarterPanel.Open(world.transform);
        }
    }

    /// <summary>村民：站著、會呼吸，按 E 聊天。</summary>
    public class VillageNpc : Interactable
    {
        public string folkId, sprite;
        SpriteRenderer sr;
        float t;

        bool Sing { get { return folkId == "vil_ayin" && Songs.Now; } } // v0.73
        SpriteRenderer mark;
        public override string Prompt { get { return Sing ? "<color=#ffd24a>■</color> 和阿音一起敲音石" : "和" + Story.NameOf(folkId) + "說話"; } }
        void Start() { t = UnityEngine.Random.value * 2f; sr = GetComponent<SpriteRenderer>(); }
        void Update()
        {
            if (sprite == null) return;
            t += Time.deltaTime;
            var s = WorldArt.Get(sprite + "_" + ((int)(t * 1.5f) % 2));
            if (s != null) sr.sprite = s;
            if (folkId != "vil_ayin" || (mark == null && !Sing)) return;
            if (mark == null)
            {
                var go = new GameObject("TalkMark");
                go.transform.SetParent(transform, false);
                mark = go.AddComponent<SpriteRenderer>();
                mark.sprite = WorldArt.Get("Objects/talk_mark");
                mark.sortingOrder = 32000;
            }
            mark.enabled = Sing;
            mark.transform.localPosition = new Vector3(0, 1.85f + Mathf.Sin(t * 4f) * 0.08f, 0);
        }
        public override void Interact(WorldPhase world)
        {
            world.FacePlayerToward(transform.position);
            if (Sing) { Songs.Next(world); return; }
            DialogueBox.Play(Village.TalkLines(folkId), null);
        }
    }

    /// <summary>會下雨的星球：密道底下已經是湖了。</summary>
    public class SunkPassage : Interactable
    {
        public override string Prompt { get { return "往密道裡面看"; } }
        public override void Interact(WorldPhase world)
        {
            world.FacePlayerToward(transform.position);
            DialogueBox.Play(new[] { new Line { Text = "水已經漲到密道口了，清得看得到底。\n很深的地方，三口光井還亮著。村子的屋頂，在水裡慢慢地發光。" } }, null);
        }
    }

    // ================================================================ 早上世界的接點

    public partial class WorldPhase
    {
        VillageRoom village;

        /// <summary>v0.67：村子（要在收集互動物件、門之前建立）。</summary>
        void AddVillage()
        {
            if (!Village.Evening && !Village.PassageOpen) return;
            if (Village.Sunk && !Village.Evening) { AddVillagePassage(); return; }
            village = VillageRoom.Build(map);
            if (Village.Evening) return;
            var front = AddVillagePassage();
            if (front != null) village.Exit.target = front;
        }

        /// <summary>地表的「咕嚕的密道」：從西門外開始往外找一塊放得下、走得到的空地。</summary>
        Transform AddVillagePassage()
        {
            var start = new Vector2Int(19, 46);
            var ranch = map.GetComponentInChildren<RanchPen>(true);
            var others = map.GetComponentsInChildren<Interactable>(true).Where(i => i.transform.position.x < 100f).ToArray();
            var fur = new HashSet<Vector2Int>();
            foreach (var p in Furniture.List()) foreach (var c in Footprint(p.Def, p.Cell)) fur.Add(c);
            Func<Vector2Int, bool> free = c =>
            {
                if (map.IsWall(c) || fur.Contains(c)) return false;
                if (farmAreas != null) foreach (var a in farmAreas) if (a != null && a.Contains(c)) return false;
                var w = map.CellCenter(c);
                if (ranch != null)
                {
                    var d = w - ranch.transform.position;
                    if (d.x > -1f && d.x < ranch.size.x + 1f && d.y > -1.5f && d.y < ranch.size.y + 1f) return false;
                }
                foreach (var col in Physics2D.OverlapBoxAll(w, new Vector2(0.9f, 0.9f), 0f))
                    if (col != null && !col.isTrigger && col.attachedRigidbody == null) return false;
                return true;
            };
            var seen = new HashSet<Vector2Int> { start };
            var q = new Queue<Vector2Int>();
            q.Enqueue(start);
            while (q.Count > 0 && seen.Count < 2500)
            {
                var c = q.Dequeue();
                bool ok = c.x < 23;
                for (int dy = -2; dy <= 2 && ok; dy++)
                    for (int dx = -2; dx <= 2 && ok; dx++) if (!free(c + new Vector2Int(dx, dy))) ok = false;
                var at = map.CellCenter(c);
                if (ok) foreach (var o in others) if (Vector2.Distance(o.Point, at) < 3.2f) { ok = false; break; }
                if (ok) return BuildPassage(at - new Vector3(0, 0.5f, 0));
                foreach (var d in new[] { Vector2Int.left, Vector2Int.up, Vector2Int.down, Vector2Int.right })
                {
                    var n = c + d;
                    if (seen.Contains(n) || n.x < 3 || n.x > 24 || n.y < 24 || n.y > 60 || map.IsWall(n)) continue;
                    seen.Add(n);
                    q.Enqueue(n);
                }
            }
            Debug.LogWarning("[MarsDiner] 找不到放密道的空地");
            return null;
        }

        Transform BuildPassage(Vector3 pos)
        {
            var go = new GameObject("VillagePassage");
            go.transform.SetParent(map.transform, false);
            go.transform.position = pos;
            go.AddComponent<SpriteRenderer>().sprite = WorldArt.Get("Objects/vil_passage");
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.2f, 0.9f);
            col.offset = new Vector2(0, 0.6f);
            if (Village.Sunk) { go.AddComponent<SunkPassage>().range = 1.8f; return go.transform; }
            var d = go.AddComponent<DoorLink>();
            d.label = "咕嚕的密道（往晶語族村落）";
            d.target = village.Entry;
            d.walkIn = new Vector2(0, 1);
            d.autoRadius = 0.6f;
            var front = new GameObject("PassageFront").transform;
            front.SetParent(go.transform, false);
            front.localPosition = new Vector3(0, -1f, 0);
            return front;
        }

        /// <summary>傍晚拜訪：把玩家放在村口。</summary>
        void PlaceAtVillage()
        {
            player.transform.position = village.Entry.position;
            body.position = village.Entry.position;
            facing = Vector2.up;
        }

        /// <summary>走進村子（UpdateRoom 呼叫）：第一次進來時播一段。</summary>
        void OnEnterVillage()
        {
            bool first = !Village.Found;
            GameState.Flags["village_found"] = 1;
            Story.MaxStat("village_visit", 1);
            Story.Tick();
            if (!first)
            {
                if (Village.Evening) ShowMsg("晶語族村落｜逛完從下面的出口回餐館開店", 4f);
                return;
            }
            var l = new List<Line> { new Line { Text = "通道又窄又長，牆上的結晶一顆一顆跟著你的腳步亮起來。\n走到盡頭，眼前忽然開闊——" } };
            if (Village.Evening) l.Add(new Line { Speaker = "town_alien", Text = "到了。這裡就是我的家。" });
            l.Add(new Line { Text = Village.LitCount == 3 ? "結晶蓋成的屋頂，三口發亮的井，還有好多雙黑溜溜的眼睛，一起看著你。" : "結晶蓋成的屋頂，好多雙黑溜溜的眼睛。可是好暗。三口井都黑著，只有廣場中間的大結晶，隔很久才亮一下。" });
            if (Village.Evening) l.Add(new Line { Speaker = "town_alien", Text = "長老在最裡面，走過那顆「心晶」就看得到。主廚，去跟他打個招呼吧。" });
            DialogueBox.Play(l.ToArray(), null);
        }

        void AskLeaveVillage()
        {
            doorCooldown = 1.2f;
            moveInput = Vector2.zero;
            Dialog.Confirm(canvas.transform, "離開村子，回餐館準備開店？", "回餐館", Depart, null, false);
        }

        /// <summary>除錯：走到村口。</summary>
        public void DebugPlace(string objectName)
        {
            var t = FindDeep(map.transform, objectName);
            if (t == null) { ShowMsg("找不到 " + objectName, 2f); return; }
            player.transform.position = t.position + new Vector3(0, -1.3f, 0);
            UpdateRoom();
        }
    }
}
