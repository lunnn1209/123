using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.69 隨機事件的內容：早上的選擇題、電台問答、流浪商船、空投艙、小偷、借錢給移民、地球議會視訊。
    /// 選了什麼記在 Flags["evc"]／["evc_day"]，效果由 DailyEvents 查詢。
    /// </summary>
    public static class EventActions
    {
        static Line L(string sp, string t) { return new Line { Speaker = sp, Text = t }; }
        static Line N(string t) { return new Line { Text = t }; }

        /// <summary>問一題，選完再繼續（then 收到 1、2、3）。</summary>
        public static void Ask(string speaker, string text, string[] choices, Action<int> then, params Line[] before)
        {
            var l = new List<Line>(before);
            l.Add(new Line { Speaker = speaker, Text = text, Choices = choices, ChoiceFlag = "ask_tmp" });
            DialogueBox.Play(l.ToArray(), () => then(Mathf.Clamp(GameState.Flag("ask_tmp"), 1, choices.Length)));
        }

        static void Pick(int c) { GameState.Flags["evc"] = c; GameState.Flags["evc_day"] = GameState.Day; }

        /// <summary>金額跟著進度走：第 1 章 1 倍，之後每章多一些。</summary>
        public static int Scale(int n) { return Mathf.RoundToInt(n * new[] { 1f, 1f, 2f, 3.5f, 5.5f, 7f, 8f, 9f, 10f, 11f, 12f }[Mathf.Clamp(Story.Chapter, 0, 10)] / 10f) * 10; }

        // ================================================================ 早上播事件說明

        public static void Morning(EventDef ev)
        {
            var intro = N("【今日事件】" + ev.Name + "\n\n" + ev.Desc);
            switch (ev.Id)
            {
                case "thief": DialogueBox.Play(new[] { intro, L("kettle", "嗶！被偷走的是" + StolenText() + "！主廚，快追！") }, null); return;
                case "radio_quiz": DialogueBox.Play(new[] { intro }, Quiz); return;
                case "fridge_broken":
                    int cost = Scale(120);
                    Ask("kettle", "主廚，怎麼辦？", new[] { "花 $" + cost + " 換新零件，保住食材", "今晚清冰箱大特賣！（菜單多 2 格、菜價 ×0.85，剩下的食材會壞掉一些）" }, c =>
                    {
                        if (c == 1 && GameState.Money < cost) { DialogueBox.Play(new[] { L("kettle", "嗶……錢不夠。那就只能清冰箱了！") }, null); c = 2; }
                        else if (c == 1) { GameState.Money -= cost; Sfx.Play("coin"); DialogueBox.Play(new[] { L("kettle", "換好了！咻——冷風回來了。食材都沒事！") }, null); }
                        else DialogueBox.Play(new[] { L("kettle", "清冰箱大特賣！小鍋去寫招牌！今晚能煮的全部煮掉！") }, null);
                        Pick(c);
                    }, intro);
                    return;
                case "loan":
                    int amt = Scale(100);
                    Ask("settler", "「我想在廣場擺一個修鞋攤……可是還差 $" + amt + " 的材料費。主廚，你願意借我嗎？」", new[] { "借他 $" + amt, "不借錢，但教他怎麼跟客人說話", "對不起，現在幫不上忙" }, c =>
                    {
                        if (c == 1 && GameState.Money < amt) c = 2;
                        Pick(c);
                        if (c == 1)
                        {
                            GameState.Money -= amt;
                            GameState.Flags["loan_amt"] = amt;
                            GameState.Flags["loan_due"] = GameState.Day + 3;
                            DialogueBox.Play(new[] { N("他把錢數了兩遍，小心地收進胸前的口袋。\n「三天！三天以後我一定來還！」") }, null);
                        }
                        else if (c == 2) { GameState.Reputation += 6; DialogueBox.Play(new[] { N("你教他先笑、再問鞋子要走多遠的路。他練習了一整個早上。\n聲望 +6") }, null); }
                        else DialogueBox.Play(new[] { N("他點點頭，把設計圖捲起來。\n「沒關係，我再想想辦法。謝謝你聽我說。」") }, null);
                    }, intro);
                    return;
                case "rival_flyer":
                    int treat = Scale(40);
                    Ask("kettle", "嗶嗶！主廚，要怎麼應戰？", new[] { "我們也打折！（客人變多，菜價 ×0.85）", "不理他，照平常做菜（客人變少，聲望 +8）", "請維克多來吃一頓（花 $" + treat + "，聲望 +20）" }, c =>
                    {
                        if (c == 3 && GameState.Money < treat) c = 2;
                        Pick(c);
                        if (c == 1) DialogueBox.Play(new[] { L("kettle", "好！小鍋把招牌的字寫得比他們大兩倍！") }, null);
                        else if (c == 2) { GameState.Reputation += 8; DialogueBox.Play(new[] { L("kettle", "……說得對。好吃的東西，不用大聲喊。") }, null); }
                        else
                        {
                            GameState.Money -= treat;
                            GameState.Reputation += 20;
                            DialogueBox.Play(new[] { L("victor", "……你請我吃飯？"), N("他坐在吧台最角落的位子，一句話也沒說，把整盤吃得乾乾淨淨。"), L("victor", "傳單我會叫人撕掉。……只有今天。") }, null);
                        }
                    }, intro);
                    return;
                default: DialogueBox.Play(new[] { intro }, null); return;
            }
        }

        /// <summary>三天前借出去的錢，今天有沒有還。沒有就回傳 null。</summary>
        public static Line[] LoanReturn()
        {
            if (GameState.Flag("loan_amt") <= 0 || GameState.Day < GameState.Flag("loan_due")) return null;
            int amt = GameState.Flag("loan_amt");
            GameState.Flags["loan_amt"] = 0;
            bool good = new System.Random(GameState.Day * 613 + GameState.Slot).NextDouble() < 0.75;
            int back = Mathf.RoundToInt(amt * (good ? 1.7f : 0.5f));
            GameState.Money += back;
            GameState.Reputation += good ? 5 : 12;
            Sfx.Play("coin");
            return good
                ? new[] { N("修鞋攤的老闆一早就等在門口，鞋油還沾在臉上。\n「主廚！我、我賺錢了！這是本金，這是你的那一份！」\n<color=#ffd24a>收到 $" + back + "，聲望 +5</color>") }
                : new[] { N("修鞋攤的老闆低著頭站在門口。\n「生意沒有我想的好……我先還一半。剩下的，我幫大家免費補鞋補到還完為止。」\n<color=#ffd24a>收到 $" + back + "，聲望 +12</color>") };
        }

        // ================================================================ 地球電台問答

        // 第一個選項是正確答案，出題時會打亂
        static readonly string[][] Questions =
        {
            new[] { "火星的一天有多長？", "24 小時又 40 分鐘左右", "10 小時左右", "48 小時左右" },
            new[] { "太陽系最高的火山在火星上，它叫什麼名字？", "奧林帕斯山", "富士山", "維蘇威火山" },
            new[] { "火星有幾顆衛星？", "2 顆", "1 顆", "12 顆" },
            new[] { "火星為什麼是紅色的？", "地表有很多氧化鐵，也就是鐵鏽", "地底的岩漿把它烤紅了", "長滿了紅色的苔蘚" },
            new[] { "火星的重力大約是地球的多少？", "三分之一多一點", "跟地球一樣", "地球的兩倍" },
            new[] { "火星的大氣主要是什麼氣體？", "二氧化碳", "氧氣", "氫氣" },
            new[] { "火星繞太陽一圈，大約要幾個地球日？", "687 天", "365 天", "88 天" },
            new[] { "第一輛在火星上行駛的探測車叫什麼名字？", "旅居者號", "好奇號", "毅力號" },
            new[] { "火星上最大的峽谷叫什麼名字？", "水手谷", "大峽谷", "太魯閣" },
            new[] { "從太陽數過來，火星是第幾顆行星？", "第 4 顆", "第 3 顆", "第 5 顆" },
            new[] { "第一架在火星上飛行的直升機叫什麼名字？", "機智號", "精神號", "洞察號" },
            new[] { "在火星上看日落，太陽旁邊的天空是什麼顏色？", "藍色", "綠色", "粉紅色" },
        };

        static void Quiz()
        {
            var rng = new System.Random(GameState.Day * 379 + GameState.Slot);
            var qs = Enumerable.Range(0, Questions.Length).OrderBy(x => rng.Next()).Take(3).ToArray();
            NextQuestion(qs, 0, 0, rng);
        }

        static void NextQuestion(int[] qs, int i, int right, System.Random rng)
        {
            if (i >= qs.Length)
            {
                int money = Scale(30) * right, fans = 15 * right;
                GameState.Money += money;
                Marsgram.AddFollowers(fans);
                if (right == 3) GameState.Reputation += 8;
                if (right > 0) Sfx.Play("goal");
                DialogueBox.Play(new[]
                {
                    L("radio", right == 3 ? "全部答對！不愧是真的住在火星上的人！" : right > 0 ? "答對 " + right + " 題！謝謝主廚陪我們玩！" : "哈哈哈，一題都沒中！沒關係，你做的菜一定比較厲害！"),
                    N(right > 0 ? "通告費 $" + money + "，地球支援度 +" + fans + (right == 3 ? "，聲望 +8" : "") : "節目組寄來一張簽名照。小鍋把它貼在冰箱上。"),
                }, null);
                return;
            }
            var q = Questions[qs[i]];
            var order = new[] { 1, 2, 3 }.OrderBy(x => rng.Next()).ToArray();
            var before = i == 0 ? new[] { L("radio", "各位聽眾晚安！今天的來賓，是全宇宙唯一一位火星餐館主廚！準備好了嗎？") } : new Line[0];
            Ask("radio", "第 " + (i + 1) + " 題：" + q[0], order.Select(k => q[k]).ToArray(), c =>
            {
                bool ok = order[c - 1] == 1;
                Sfx.Play(ok ? "ding" : "angry", 0.7f);
                DialogueBox.Play(new[] { L("radio", ok ? "叮咚！答對了！" : "可惜！正確答案是「" + q[1] + "」。") }, () => NextQuestion(qs, i + 1, right + (ok ? 1 : 0), rng));
            }, before);
        }

        // ================================================================ 小偷、空投艙、漏氣

        /// <summary>抽到「冷藏庫小偷」時：偷走最多的那種食材（任務要交的不偷）。</summary>
        public static void ThiefSteals()
        {
            if (GameState.Flag("thief_day") == GameState.Day) return;
            GameState.Flags["thief_day"] = GameState.Day;
            string keep = Story.AllDone || Story.Current.Goal != Goal.Have ? "" : Story.Current.Key;
            var id = GameState.FoodIds.Where(k => k != keep && k != "scraps").OrderByDescending(k => GameState.Storage[k]).First();
            int n = Mathf.Clamp(GameState.Storage[id] / 2, 0, 6);
            GameState.Storage[id] -= n;
            GameState.Flags["thief_item"] = Array.FindIndex(GameState.Items, x => x.Id == id);
            GameState.Flags["thief_n"] = n;
        }

        static string StolenText() { var it = GameState.Items[Mathf.Clamp(GameState.Flag("thief_item"), 0, GameState.Items.Length - 1)]; return Ui.Y(it.Name + " ×" + GameState.Flag("thief_n")); }

        public static string CatchThief()
        {
            var id = GameState.Items[Mathf.Clamp(GameState.Flag("thief_item"), 0, GameState.Items.Length - 1)].Id;
            int n = GameState.Flag("thief_n") * 2;
            GameState.Storage[id] += n;
            return "拿回 " + Ui.Y(GameState.ItemName(id) + " ×" + n) + "（比被偷的還多一倍）";
        }

        public static string OpenAirdrop(int gold)
        {
            int ch = Mathf.Clamp(Story.Chapter, 1, 10);
            var got = new Dictionary<string, int>();
            got["iron"] = 3 + gold * 2;
            got["copper"] = 2 + gold;
            if (ch >= 2) got["titanium"] = 1 + gold;
            if (ch >= 4) got["gold"] = 1 + gold;
            if (ch >= 6) got["rare"] = gold;
            foreach (var kv in got.ToArray()) { if (kv.Value <= 0) { got.Remove(kv.Key); continue; } GameState.Minerals[kv.Key] += kv.Value; }
            string s = "獲得：" + GameState.ItemsText(got);
            if (gold >= 1) { GameState.Beacons += 1; s += "、返回信標 ×1"; }
            if (gold >= 3) { int m = Scale(60); GameState.Money += m; s += "、$" + m; }
            return s;
        }

        /// <summary>4 個漏氣的地方都補好了。</summary>
        public static string LeaksDone()
        {
            int m = Scale(80);
            GameState.Money += m;
            GameState.Reputation += 6;
            Sfx.Play("goal");
            return "全部補好了！殖民地獎金 $" + m + "，聲望 +6";
        }

        // ================================================================ 流浪商船

        public static void Trade(WorldPhase w)
        {
            int ch = Mathf.Clamp(Story.Chapter, 1, 10);
            string ore = ch >= 6 ? "rare" : ch >= 4 ? "gold" : ch >= 2 ? "titanium" : "copper";
            int oreN = ch >= 6 ? 4 : 6, orePrice = Mathf.RoundToInt(GameState.ItemValue(ore) * oreN * 0.7f);
            string food = new[] { "potato", "tomato", "strawberry", "meat" }[GameState.Day % 4];
            int foodN = 8, foodPrice = Mathf.Max(30, Mathf.RoundToInt(GameState.ItemValue(food) * foodN * 0.6f)), boxPrice = Scale(50);
            Func<int, bool> sold = i => FieldTasks.EventDone("trade", i);
            Func<int, string, string> name = (i, s) => sold(i) ? "<color=#8a93a8>（賣完了）</color>" : s;
            Ask("trader", "隨便看看！這些東西在別的星球可買不到喔。　<size=20>（資金 $" + GameState.Money + "）</size>", new[]
            {
                name(0, GameState.ItemName(ore) + " ×" + oreN + "　$" + orePrice),
                name(1, GameState.ItemName(food) + " ×" + foodN + "　$" + foodPrice),
                name(2, "神秘箱　$" + boxPrice),
                "不用了，謝謝",
            }, c =>
            {
                if (c == 4) return;
                int i = c - 1, price = new[] { orePrice, foodPrice, boxPrice }[i];
                if (sold(i)) { Trade(w); return; }
                if (GameState.Money < price) { DialogueBox.Play(new[] { L("trader", "哎呀，錢不夠喔。火星的朋友，做生意不能賒帳的。") }, () => Trade(w)); return; }
                GameState.Money -= price;
                FieldTasks.MarkEvent("trade", i);
                Sfx.Play("coin");
                string got;
                if (i == 0) { GameState.Minerals[ore] += oreN; got = GameState.ItemName(ore) + " ×" + oreN; }
                else if (i == 1) { GameState.Storage[food] += foodN; got = GameState.ItemName(food) + " ×" + foodN; }
                else got = MysteryBox(boxPrice);
                DialogueBox.Play(new[] { N("獲得 " + Ui.Y(got) + "！") }, () => Trade(w));
            });
        }

        static string MysteryBox(int price)
        {
            var rng = new System.Random(GameState.Day * 41 + GameState.Slot);
            switch (rng.Next(5))
            {
                case 0: GameState.Money += price * 2; return "一袋舊地球硬幣（值 $" + price * 2 + "）";
                case 1: GameState.Beacons += 2; return "返回信標 ×2";
                case 2: Kitchen.Nets += 6; return "電擊網 ×6";
                case 3: GameState.Seeds["strawberry"] += 6; GameState.Seeds["tomato"] += 6; return "霜晶草莓種子 ×6、番茄種子 ×6";
                default: GameState.Reputation += 10; return "一張簽了 12 顆星球名字的美食地圖（掛在店裡，聲望 +10）";
            }
        }

        // ================================================================ 打烊後

        /// <summary>打烊結算多寫的幾行（挑戰、稽查、觀光團、冷藏庫），並發獎勵。</summary>
        public static List<string> NightReport(int served, int lost, int kinds, bool tourOk)
        {
            var l = new List<string>();
            if (NightPhase.LastDuel != null) { l.Add(NightPhase.LastDuel); NightPhase.LastDuel = null; } // v0.70 料理對決
            if (!Story.AllDone && Story.Current.Key == "calmnight") // v0.73（葛雷）
                l.Add(lost > Story.CalmMiss ? "今晚有 " + lost + " 位客人等到生氣。小鍋：「葛雷先生不在裡面！……應該不在吧？」明天晚上可以再試一次。" : served < Story.Current.Target ? "沒有人皺著眉頭離開。可是客人還不夠多，明天晚上再試一次。" : "");
            if (l.Count > 0 && l[l.Count - 1] == "") l.RemoveAt(l.Count - 1);
            if (!Story.AllDone && Story.Current.NightRule == "calm" && Story.Current.Key != "calmnight" && Story.State == 1) // v0.78
                l.Add(lost > Story.CalmMiss ? "今晚有 " + lost + " 位客人等到生氣。小鍋：「沒關係！明天晚上再一次！」" : served < Story.Current.Target ? "沒有人皺著眉頭離開。可是客人還不夠多，明天晚上再試一次。" : "今晚，沒有人皺著眉頭離開。");
            if (DailyEvents.Is("zero_miss"))
            {
                if (served >= 8 && lost == 0) { int m = Scale(90); GameState.Money += m; GameState.Reputation += 5; l.Add(Ui.Y("■ 零失誤挑戰成功！") + "小鍋的獎金 $" + m + "，聲望 +5"); }
                else l.Add("零失誤挑戰沒有成功" + (lost > 0 ? "（有 " + lost + " 位客人等太久）" : "（出餐不到 8 份）") + "。小鍋：「下次一定！」");
            }
            if (DailyEvents.Is("inspection"))
            {
                if (kinds >= 5) { int m = Scale(70); GameState.Money += m; GameState.Reputation += 12; l.Add(Ui.Y("■ 衛生稽查：優良！") + "今晚端出 " + kinds + " 種菜，獎金 $" + m + "，聲望 +12"); }
                else l.Add("衛生稽查：普通（今晚端出 " + kinds + " 種菜，要 5 種才有優良標章）");
            }
            if (NightPhase.LastTourMoved)
            {
                NightPhase.LastTourMoved = false;
                GameState.Flags["evl_tour_group"] = 0; // 過幾天還會再抽到
                l.Add("今天是換班日，接駁艇都排滿了。觀光團留言：「改天再來！」");
            }
            else if (DailyEvents.Is("tour_group") && !tourOk) l.Add("觀光團沒有全部吃到飯，紅包就這樣飛走了……");
            if (DailyEvents.FridgeSale)
            {
                string keep = Story.AllDone || Story.Current.Goal != Goal.Have ? "" : Story.Current.Key;
                int bad = 0;
                foreach (var k in GameState.FoodIds)
                {
                    if (k == keep || k == "scraps") continue;
                    int n = GameState.Storage[k] / 3;
                    GameState.Storage[k] -= n;
                    bad += n;
                }
                Kitchen.ClampAll();
                l.Add(bad > 0 ? "冷藏庫不冷了，壞掉 " + bad + " 份食材。明天早上會修好。" : "食材全部煮光光，冷藏庫壞了也沒關係！");
            }
            return l;
        }

        // ================================================================ 第 2 章：地球議會的視訊（指揮中心大螢幕）

        public static void Council()
        {
            Ask("council", "第一題。赤岩殖民地下一季的重點是什麼？", new[] { "讓大家住得更好", "種更多食物", "往更深的地底找答案" }, a =>
            {
                string r1;
                if (a == 1) { GameState.Money += 600; r1 = "了解。住房補助會撥下去。\n<color=#ffd24a>資金 +$600</color>"; }
                else if (a == 2) { GameState.Seeds["potato"] += 6; GameState.Seeds["wheat"] += 6; GameState.Seeds["tomato"] += 4; r1 = "糧食自主，很務實。我們會寄一批種子過去。\n<color=#ffd24a>馬鈴薯種子 ×6、星麥種子 ×6、番茄種子 ×4</color>"; }
                else { GameState.Minerals["titanium"] += 6; r1 = "……冒險，但是有價值。勘測器材會隨下一班船送到。\n<color=#ffd24a>鈦礦 +6</color>"; }
                GameState.Flags["cn_1"] = a;
                Ask("council", "第二題。有議員主張，餐館的營收應該上繳一成。你的看法？", new[] { "可以，殖民地是大家的", "不行，這些錢要留在火星", "請那位議員先來吃一頓再說" }, b =>
                {
                    string r2;
                    if (b == 1) { int pay = Mathf.Min(300, GameState.Money); GameState.Money -= pay; Marsgram.AddFollowers(150); r2 = "謝謝。地球的民眾會記得這件事。\n<color=#ffd24a>資金 -$" + pay + "，地球支援度 +150</color>"; }
                    else if (b == 2) { Goals.AddXp(40); GameState.Reputation += 10; r2 = "（螢幕那頭安靜了幾秒）……你很直接。我們會記錄下來。\n<color=#ffd24a>殖民地經驗 +40，聲望 +10</color>"; }
                    else { GameState.Reputation += 20; r2 = "（有人在鏡頭外面笑了出來）……那位議員說，他考慮一下。\n<color=#ffd24a>聲望 +20</color>"; }
                    GameState.Flags["cn_2"] = b;
                    Ask("council", "最後一題。如果明天開始補給船全部停飛，你們撐得住嗎？", new[] { "老實說，還撐不了太久", "撐得住。我們有水、有氧氣、有飯吃", "你可以問問昨晚來吃飯的人" }, c =>
                    {
                        string r3;
                        if (c == 1) { GameState.Storage["ice"] += 10; GameState.Minerals["iron"] += 10; GameState.Minerals["copper"] += 8; r3 = "謝謝你沒有騙我們。下一班船會多載一批物資。\n<color=#ffd24a>冰晶 ×10、鐵礦 ×10、銅礦 ×8</color>"; }
                        else if (c == 2) { GameState.Reputation += 25; r3 = "……幾十個人，在火星上，說得出這句話。了不起。\n<color=#ffd24a>聲望 +25</color>"; }
                        else { int m = Mathf.Clamp(Story.Stat("served") * 4, 200, 1200); GameState.Money += m; r3 = "（代表低頭看了資料）你到今天為止，端出了 " + Story.Stat("served") + " 份晚餐。……我沒有問題了。\n<color=#ffd24a>資金 +$" + m + "</color>"; }
                        GameState.Flags["cn_3"] = c;
                        DialogueBox.Play(new[] { L("council", r3), N("螢幕暗了下來。莉亞在旁邊，輕輕吐了一口氣。") }, () => { Story.AddStat("council"); Story.Tick(); });
                    }, L("council", r2));
                }, L("council", r1));
            }, N("指揮中心的大螢幕亮了。畫面有一點延遲，裡面坐著一排穿西裝的人。"), L("council", "赤岩殖民地的主廚，你好。我們有三個問題。"));
        }
    }
}
