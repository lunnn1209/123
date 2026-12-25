using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    public class FestivalDef
    {
        public string Id, Name, Desc, Morning, Alone; // Alone：第 1 章只有你和小鍋的時候講的
        public int Season, Day;
    }

    /// <summary>一位居民的登陸紀念日（v0.72 起是真的搬來那天，這裡的日期只給舊存檔用）、家鄉菜和口味（v0.59，取代原本的生日與送禮喜好）。</summary>
    public class GiftTaste
    {
        public int Season, Day;           // 登陸火星紀念日
        public string HomeDish, HomeTown; // 家鄉菜（料理 id）、家鄉
        public string Fav, Dislike;       // 喜歡／不合的口味
        public string LoveLine, LikeLine, NeutralLine, DislikeLine; // 家鄉菜／喜歡／普通／不合口味時說的話
    }

    /// <summary>
    /// 行事曆（v0.44）：每季一個固定節慶、居民的登陸紀念日。
    /// 節慶當天沒有隨機事件，有自己的效果；和居民第一次聊天信任多 +1。
    /// 家鄉菜（v0.59）：靠近居民按 Q 請他吃一道菜（用冷藏庫的食材現做），每人每天一次。
    /// 每位居民都有一道想念的地球家鄉菜（+3）、喜歡的口味（+2）、不合的口味（0），其他 +1；登陸紀念日加倍。
    /// 旗標：fes_got_&lt;day&gt; 節慶禮物領過、gift_day_&lt;id&gt; 今天請過、fk_&lt;id&gt;_&lt;口味&gt; 知道的口味、home_&lt;id&gt; 吃過家鄉菜。
    /// </summary>
    public static class Calendar
    {
        public static readonly FestivalDef[] Festivals =
        {
            new FestivalDef { Id = "sowing", Name = "地球連線日", Season = 0, Day = 8,
                Desc = "種子攤半價，早上送一包當季種子；晚上客人多 25%。",
                Morning = "嗶嗶！今天是「地球連線日」！大家會跟地球的家人視訊。地球也寄來了種子：種子攤半價，小鍋還幫你領了一包當季種子！",
                Alone = "嗶嗶！今天是「地球連線日」！軌道站把天線借給我們，可以跟地球的家人視訊。地球也寄來了種子：種子攤半價，小鍋還幫你領了一包當季種子！" },
            new FestivalDef { Id = "feast", Name = "火星年慶典", Season = 1, Day = 10,
                Desc = "晚上小費 ×1.5、客人多 30%。",
                Morning = "嗶嗶！今天是一年一度的「火星年慶典」！全殖民地都在慶祝，這個火星年快要平安過完了。晚上客人會變多，小費也特別大方。主廚，火力全開吧！" },
            new FestivalDef { Id = "lantern", Name = "沙塵暴祭", Season = 2, Day = 13,
                Desc = "早上送 5 支火把；晚上菜價 ×1.3。",
                Morning = "嗶……今天是「沙塵暴祭」。大家會在窗邊點燈，祈求沙暴早點過去，晚上再一起吃頓熱的。小鍋幫你領了 5 支火把！",
                Alone = "嗶……今天是「沙塵暴祭」。勘測隊說，軌道站每年這一天都會在窗邊點燈，祈求沙暴早點過去。小鍋也在餐館的窗邊點了一盞！還幫你領了 5 支火把！" },
            new FestivalDef { Id = "icelight", Name = "雙月夜", Season = 3, Day = 12,
                Desc = "早上送 6 個冰晶；晚上小費 ×1.3。",
                Morning = "嗶嗶！今天是「雙月夜」！火衛一和火衛二會一起掛在天上，大家會用冰晶做燈籠來賞月。小鍋領到 6 個冰晶，晚上客人的小費也會比較多喔！",
                Alone = "嗶嗶！今天是「雙月夜」！火衛一和火衛二會一起掛在天上。勘測隊說晚上要來餐館賞月，小鍋領到 6 個冰晶做燈籠，今晚的小費也會比較多喔！" },
        };

        public static FestivalDef FestivalOn(int season, int day) { return Festivals.FirstOrDefault(f => f.Season == season && f.Day == day); }
        public static FestivalDef Today
        {
            get
            {
                var f = FestivalOn(SideContent.Season, SideContent.DayInSeason);
                return f != null && Held(f) ? f : null;
            }
        }
        /// <summary>v0.76：現在辦不辦這個節慶。大沙暴的時候都停辦；還沒遇過第一場沙塵暴，就沒有沙塵暴祭。</summary>
        public static bool Held(FestivalDef f) { return !Story.Storm && (f.Id != "lantern" || Colony.Legacy || Story.Reached("c1_panels")); }
        public static bool Is(string id) { var f = Today; return f != null && f.Id == id; }

        // ---- 節慶效果（DailyEvents 的倍率會乘上這些）
        public static float SeedPriceMult { get { return Is("sowing") ? 0.5f : 1f; } }
        public static float TipMult { get { return Is("feast") ? 1.5f : Is("icelight") ? 1.3f : 1f; } }
        public static float SpawnMult { get { return Is("feast") ? 0.7f : Is("sowing") ? 0.8f : 1f; } }
        public static float PriceMult { get { return Is("lantern") ? 1.3f : 1f; } }

        public static bool PendingMorning;

        /// <summary>早上呼叫：節慶禮物（同一天只發一次）。</summary>
        public static void Morning()
        {
            var f = Today;
            if (f == null || GameState.Flag("fes_got") == GameState.Day) return;
            GameState.Flags["fes_got"] = GameState.Day;
            PendingMorning = true;
            switch (f.Id)
            {
                case "sowing":
                    var crops = GameState.Crops.Where(c => SideContent.InSeason(c.Id)).ToList();
                    if (crops.Count == 0) crops = GameState.Crops.ToList();
                    foreach (var c in crops.Take(2)) GameState.Seeds[c.Id] = (GameState.Seeds.ContainsKey(c.Id) ? GameState.Seeds[c.Id] : 0) + 3;
                    break;
                case "lantern": GameState.Torches += 5; break;
                case "icelight": GameState.Storage["ice"] += 6; break;
            }
        }

        // ================================================================ 家鄉菜與登陸紀念日（v0.59）

        static GiftTaste T(int season, int day, string home, string town, string fav, string dislike, string homeLine, string favLine, string neutral, string dislikeLine)
        {
            return new GiftTaste
            {
                Season = season, Day = day, HomeDish = home, HomeTown = town, Fav = fav, Dislike = dislike,
                LoveLine = homeLine, LikeLine = favLine, NeutralLine = neutral, DislikeLine = dislikeLine,
            };
        }

        public static readonly Dictionary<string, GiftTaste> Tastes = new Dictionary<string, GiftTaste>
        {
            { "chef", T(1, 5, "hotpot", "地球・重慶", "辣", "甜",
                "……這味道。麻、辣、燙，跟我老家巷口那鍋一模一樣。可惡，眼睛進沙了。……謝了。", "夠辣！你這手藝，可以來我的廚房幫忙。", "嗯，能吃。廚師請廚師吃飯，有意思。", "甜的……我的舌頭只認得辣。") },
            { "miner", T(3, 3, "stew", "地球・魯爾礦區", "肉", "甜",
                "……番茄燉肉。我爸下礦前，我媽都煮這個。……謝了。", "……有肉。好。", "……嗯。吃飽了。", "……太甜。") },
            { "alien", T(2, 11, "parfait", "咕嚕星（……大概）", "冰涼", "辣",
                "咕嚕咕嚕咕嚕！！冰冰甜甜的！跟夏天喝到的井水一樣！咕嚕要跳舞了咕嚕！", "冰涼的咕嚕！好吃咕嚕！", "咕嚕？咕嚕吃完了咕嚕。", "辣辣辣辣——！咕嚕的舌頭著火了咕嚕！") },
            { "farmer", T(0, 4, "risotto", "地球・台東池上", "田園", "肉",
                "這是……菇菇燉飯。小時候，阿嬤收割完都會煮。我……我好想她。謝謝你。", "是溫室的味道！好溫柔。", "謝謝你，很好吃。", "肉……我還是比較喜歡蔬菜。對不起。") },
            { "bot", T(0, 12, "bread", "地球・橫濱機器人工廠", "冰涼", "辣",
                "嗶嗶嗶！原廠測試用的星麥麵包！叮咚出廠第一天就是端這道！懷舊指數破表！嗶！", "嗶！冰冰的，散熱效果良好！", "嗶？已記錄：好吃。", "嗶……核心溫度上升！辣度超出規格！") },
            { "mechanic", T(2, 2, "fries", "地球・底特律", "肉", "冰涼",
                "薯條！工廠午休的味道。你怎麼知道的？……算你厲害。", "有肉，有力氣。謝了。", "……喔。吃了。", "冰的？我的手已經夠冷了。") },
            { "traveler", T(1, 13, "ramen", "地球・札幌", "海味", "辣",
                "拉麵……雪夜裡的那一碗。我走過好多星球，還是這碗最好吃。謝謝你，朋友。", "海的味道。旅人最喜歡了。", "謝謝，我會記得這一餐。", "好辣……旅人的胃有點受不了呢。") },
            { "officer", T(3, 9, "donburi", "地球・釜山", "肉", "甜",
                "……醃菇丼。我母親的醃菜就是這個味道。依規定我必須保持冷靜。……謝謝你。", "蛋白質充足。收到。", "已用餐，已登記。", "這個……不在我的營養標準裡。") },
            { "scientist", T(1, 2, "soup", "地球・日內瓦", "海味", "田園",
                "星光濃湯！我在實驗室熬夜時，媽媽寄來的湯就是這個顏色！我要把它寫進論文致謝！", "有意思！這是什麼生物的味道？我要分析！", "嗯嗯，謝謝！", "馬鈴薯……蔬菜沒有什麼好研究的啦。") },
            { "kid", T(0, 10, "pancake", "地球・高雄", "甜", "辣",
                "果醬鬆餅！每次我生日，媽媽都會做這個！主廚最好了！", "甜甜的！謝謝主廚！", "嗯？謝謝……", "嗚……好辣……我不要啦！") },
        };

        /// <summary>料理的口味（看食材）：辣、甜、海味、肉、冰涼、田園。</summary>
        public static List<string> Flavors(RecipeDef r)
        {
            var f = new List<string>();
            foreach (var k in r.Needs.Keys)
            {
                string t = null;
                switch (k)
                {
                    case "pepper": case "lizardtail": t = "辣"; break;
                    case "jam": case "strawberry": case "iceberry": case "marsmilk": case "glowsilk": case "canyonfig": case "corehoney": t = "甜"; break;
                    case "volcsalt": t = "辣"; break;
                    case "pearl": case "jellyfin": case "eel": case "claw":
                    case "redcarp": case "trout": case "koi": case "icefin": case "shrimp": case "cod": case "lakeprawn": t = "海味"; break;
                    case "meat": case "loin": case "frogleg": case "marsegg": t = "肉"; break;
                    case "ice": t = "冰涼"; break;
                    default: t = "田園"; break;
                }
                if (!f.Contains(t)) f.Add(t);
            }
            if (f.Count == 0) f.Add("田園");
            return f;
        }

        public static RecipeDef Recipe(string id) { return GameState.Recipes.FirstOrDefault(r => r.Id == id); }
        public static string HomeDishName(string id) { var r = Recipe(Tastes[id].HomeDish); return r != null ? r.Name : "？"; }

        public const int YearLen = SideContent.SeasonLen * 4;
        /// <summary>v0.72：他／她搬來火星那一天。舊存檔沒有記，就用原本表上的日期（當作第一年）。</summary>
        public static int LandingDay(string id)
        {
            int d = GameState.Flag("arr_day_" + id);
            GiftTaste t;
            if (d > 0) return d;
            return Tastes.TryGetValue(id, out t) ? (t.Season - SideContent.FirstSeason + 4) % 4 * SideContent.SeasonLen + t.Day : 0;
        }

        /// <summary>登陸紀念日：搬來之後，每個火星年的同一天。搬來的當天不算。</summary>
        public static bool IsBirthday(string id)
        {
            int d = LandingDay(id);
            return d > 0 && GameState.Day > d && (GameState.Day - d) % YearLen == 0;
        }

        /// <summary>家鄉。咕嚕說出自己是晶語族之前，只會說「咕嚕星」。</summary>
        public static string HomeTownOf(string id) { return id == "alien" && Story.IsDone("c3_dinner") ? "火星・地底的晶語族村落" : Tastes[id].HomeTown; }

        public static string BirthdayText(string id)
        {
            int d = LandingDay(id) - 1;
            return d < 0 ? "" : SideContent.SeasonNames[SideContent.SeasonOf(d + 1)] + " 第 " + (d % SideContent.SeasonLen + 1) + " 天";
        }

        public static string[] BirthdaysOn(int season, int day)
        {
            int at = season * SideContent.SeasonLen + day, now = GameState.Day - SideContent.Season * SideContent.SeasonLen - SideContent.DayInSeason; // 今年的第 at 天
            return Tastes.Keys.Where(id => { int d = LandingDay(id); return d > 0 && now + at > d && (now + at - d) % YearLen == 0; }).ToArray();
        }

        public static bool GaveToday(string id) { return GameState.Flag("gift_day_" + id) == GameState.Day; }

        public static bool CanCook(RecipeDef r)
        {
            return r.Needs.Count > 0 && r.Needs.All(kv => GameState.Storage[kv.Key] >= kv.Value);
        }

        /// <summary>請居民吃一道菜：扣食材、加信任、記住口味，回傳要播的對話。</summary>
        public static Line[] Give(string id, string recipeId)
        {
            var r = Recipe(recipeId);
            foreach (var kv in r.Needs) GameState.Storage[kv.Key] -= kv.Value;
            GameState.Flags["gift_day_" + id] = GameState.Day;
            var t = Tastes[id];
            var fl = Flavors(r);
            bool home = recipeId == t.HomeDish;
            bool fav = fl.Contains(t.Fav), bad = fl.Contains(t.Dislike);
            foreach (var x in fl) if (x == t.Fav || x == t.Dislike) GameState.Flags["fk_" + id + "_" + x] = x == t.Fav ? 1 : 3;
            int delta = home ? 3 : bad ? 0 : fav ? 2 : 1;
            bool anniv = IsBirthday(id);
            if (anniv) delta *= 2;
            int before = TownsfolkData.Hearts(id);
            TownsfolkData.AddHearts(id, delta);
            Story.AddStat("gifts");
            if (home && GameState.Flag("home_" + id) == 0) { GameState.Flags["home_" + id] = 1; Story.AddStat("homedish"); }
            var def = TownsfolkData.Get(id);
            var lines = new List<Line>();
            string sp = "town_" + id;
            if (anniv) lines.Add(new Line { Speaker = sp, Text = "今天是我登陸火星的紀念日……你特地做飯給我？" });
            lines.Add(new Line { Speaker = sp, Text = home ? t.LoveLine : bad ? t.DislikeLine : fav ? t.LikeLine : t.NeutralLine });
            string tag = home ? "<color=#ffd24a>家鄉菜！</color>" : bad ? "<color=#ff7a6a>不合口味</color>" : fav ? Ui.C("喜歡的口味") : "普通";
            int after = TownsfolkData.Hearts(id);
            lines.Add(new Line { Text = "請" + def.Name + "吃了" + r.Name + "（" + tag + "）　信任 " + before + " → " + after + (anniv ? "　<color=#ff8ab0>登陸紀念日加倍！</color>" : "") });
            Sfx.Play(home ? "levelup" : fav ? "goal" : bad ? "angry" : "coin");
            return lines.ToArray();
        }

        /// <summary>已經知道的口味（請吃過才知道）。</summary>
        public static string KnownTastes(string id)
        {
            var t = Tastes[id];
            string fav = GameState.Flag("fk_" + id + "_" + t.Fav) > 0 ? Ui.C("愛吃" + t.Fav) : "<color=#8a93a8>愛吃？</color>";
            string bad = GameState.Flag("fk_" + id + "_" + t.Dislike) > 0 ? "<color=#ff7a6a>怕" + t.Dislike + "</color>" : "<color=#8a93a8>怕？</color>";
            string home = GameState.Flag("home_" + id) > 0 ? Ui.Y("家鄉菜：" + HomeDishName(id)) : "<color=#8a93a8>家鄉菜：多聊聊就知道</color>";
            return fav + "　" + bad + "　" + home;
        }

        /// <summary>家鄉菜什麼時候會講出來：信任 2 以上就會在聊天時提到。</summary>
        public static bool HomeRevealed(string id) { return GameState.Flag("home_" + id) > 0 || TownsfolkData.Hearts(id) >= 2; }

        /// <summary>今天的節慶／登陸紀念日一行字（給畫面左上角）。</summary>
        public static string TodayLine()
        {
            var parts = new List<string>();
            var f = Today;
            if (f != null) parts.Add("<color=#ffd24a>節慶：" + f.Name + "</color>");
            foreach (var id in BirthdaysOn(SideContent.Season, SideContent.DayInSeason))
            {
                var d = TownsfolkData.Get(id);
                if (d != null && Colony.Arrived(id)) parts.Add("<color=#ff8ab0>" + d.Name + "登陸紀念日</color>");
            }
            return string.Join("　", parts.ToArray());
        }
    }

    /// <summary>請吃飯選單：列出現在食材夠做的料理（家鄉菜排最前面）。</summary>
    public class GiftPanel : MonoBehaviour

    {
        public static bool IsOpen;
        string townId;
        Action<Line[]> onGive;
        int openFrame;

        public static void Open(Transform parent, string id, Action<Line[]> given)
        {
            if (IsOpen) return;
            var go = new GameObject("GiftPanel");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<GiftPanel>();
            p.townId = id;
            p.onGive = given;
        }

        void Start()
        {
            IsOpen = true;
            openFrame = Time.frameCount;
            ShopScreen.WorldOpen = true;
            var canvas = Ui.MakeCanvas(transform, 45);
            var shade = Ui.Image(canvas.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.9f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var def = TownsfolkData.Get(townId);
            ScrollRect scroll;
            var v = Ui.ScrollPanel(canvas.transform, 900, 600, out scroll, 16, 8);
            var srt = (RectTransform)scroll.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0, 10);
            srt.sizeDelta = new Vector2(900, 600);
            var t = Calendar.Tastes[townId];
            Ui.Header(v.transform, "請" + def.Name + "吃一道菜" + (Calendar.IsBirthday(townId) ? "　<color=#ff8ab0>今天是登陸紀念日！信任加倍</color>" : ""), 28);
            Ui.Label(v.transform, "信任 " + TownsfolkData.Hearts(townId) + "/" + TownsfolkData.MaxHearts + "　家鄉：" + Calendar.HomeTownOf(townId) + "\n" + Calendar.KnownTastes(townId) +
                                  "\n<size=14>家鄉菜 +3、喜歡的口味 +2、普通 +1、不合口味 0；每人每天請一次，會用掉冷藏庫的食材。</size>", 18);
            var dishes = GameState.Recipes.Where(r => r.Unlocked && Calendar.CanCook(r))
                .OrderByDescending(r => r.Id == t.HomeDish && Calendar.HomeRevealed(townId)).ThenByDescending(r => r.Price).ToList();
            if (dishes.Count == 0) Ui.Label(v.transform, "冷藏庫的食材不夠做任何一道菜。", 20, Ui.Cyan);
            for (int i = 0; i < dishes.Count; i += 3)
            {
                var row = Ui.Row(v.transform, 10);
                for (int k = i; k < Mathf.Min(i + 3, dishes.Count); k++)
                {
                    var r = dishes[k];
                    bool home = r.Id == t.HomeDish && Calendar.HomeRevealed(townId);
                    var b = Ui.Button(row.transform, (home ? "<color=#ffd24a>★家鄉菜 </color>" : "") + r.Name +
                                      "\n<size=13><color=#9ab4cc>" + string.Join("・", Calendar.Flavors(r).ToArray()) + "</color></size>", () =>
                    {
                        var lines = Calendar.Give(townId, r.Id);
                        Close();
                        if (onGive != null) onGive(lines);
                    }, 17);
                    Ui.Size(b, 280, 56);
                }
            }
            Ui.Button(v.transform, "下次再說（ESC）", Close, 20, true);
        }

        void Update()
        {
            if (Time.frameCount != openFrame && Keys.EscPressed) Close();
        }

        void Close()
        {
            Menus.ClosedFrame = Time.frameCount;
            Destroy(gameObject);
        }

        void OnDestroy() { IsOpen = false; ShopScreen.WorldOpen = false; }
    }

    /// <summary>行事曆畫面（C 鍵或暫停選單）：這一季 14 天，標出節慶和登陸紀念日；下面列四季節慶和居民的家鄉菜線索。</summary>
    public class CalendarPanel : MonoBehaviour
    {
        public static bool IsOpen;
        bool pausedHere;
        int openFrame;

        public static void Open(Transform parent, bool pause)
        {
            if (IsOpen) return;
            var go = new GameObject("Calendar");
            go.transform.SetParent(parent, false);
            go.AddComponent<CalendarPanel>().pausedHere = pause;
        }

        void Start()
        {
            IsOpen = true;
            openFrame = Time.frameCount;
            ShopScreen.WorldOpen = true;
            if (pausedHere) { GameManager.Paused = true; Time.timeScale = 0f; }
            var canvas = Ui.MakeCanvas(transform, 46);
            var shade = Ui.Image(canvas.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.92f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            ScrollRect scroll;
            var v = Ui.ScrollPanel(canvas.transform, 1000, 660, out scroll, 16, 8);
            var srt = (RectTransform)scroll.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0, 10);
            srt.sizeDelta = new Vector2(1000, 660);

            int season = SideContent.Season, today = SideContent.DayInSeason;
            Ui.Header(v.transform, "行事曆　" + SideContent.SeasonNames[season], 30);
            for (int w = 0; w < 2; w++)
            {
                var row = Ui.Row(v.transform, 6);
                for (int d = 1 + w * 7; d <= 7 + w * 7; d++)
                {
                    var f = Calendar.FestivalOn(season, d);
                    var bd = Calendar.BirthdaysOn(season, d).Where(id => Colony.Arrived(id)).ToArray();
                    var cell = Ui.Image(row.transform, d == today ? "ui_header" : "ui_btn");
                    Ui.Size(cell, 132, 96);
                    var cl = cell.gameObject.AddComponent<VerticalLayoutGroup>();
                    cl.padding = new RectOffset(6, 6, 4, 4);
                    cl.childControlWidth = cl.childControlHeight = true;
                    cl.childForceExpandWidth = true;
                    cl.childForceExpandHeight = false;
                    Ui.Label(cell.transform, d == today ? "<color=#ffd24a>" + d + "　今天</color>" : (d < today ? "<color=#8a93a8>" + d + "</color>" : d + ""), 18);
                    string body = "";
                    if (f != null && (Calendar.Held(f) || d > today && !Story.Storm)) body += "<color=#ffd24a>" + f.Name + "</color>\n";
                    else if (f != null && Story.Storm) body += "<color=#8a93a8>" + f.Name + "\n沙暴停辦</color>\n";
                    foreach (var id in bd) body += "<color=#ff8ab0>" + TownsfolkData.Get(id).Name + "登陸日</color>\n";
                    Ui.Label(cell.transform, "<size=14>" + body.TrimEnd('\n') + "</size>", 14);
                }
            }

            Ui.Label(v.transform, "四季節慶", 22, Ui.Yellow);
            foreach (var f in Calendar.Festivals)
                Ui.Label(v.transform, SideContent.SeasonNames[f.Season] + " 第 " + f.Day + " 天　" + Ui.Y(f.Name) + "　<size=16>" + f.Desc + "</size>", 18);
            if (TownsfolkData.All.Any(d => Colony.Arrived(d.Id))) Ui.Label(v.transform, "居民的登陸紀念日與口味（靠近居民按 " + Ui.Key("Q") + " 請他吃一道菜，登陸紀念日當天信任加倍）", 22, Ui.Yellow);
            foreach (var d in TownsfolkData.All)
            {
                if (!Colony.Arrived(d.Id)) continue;
                Ui.Label(v.transform, d.Name + "　<size=16>登陸紀念日 " + Calendar.BirthdayText(d.Id) + "　家鄉：" + Calendar.HomeTownOf(d.Id) + "　" + Calendar.KnownTastes(d.Id) + "</size>", 18);
            }
            Ui.Label(v.transform, "<color=#8a93a8>" + Ui.Key("C") + " / " + Ui.Key("ESC") + " 關閉</color>", 16, null, false, TextAnchor.MiddleCenter);
        }

        void Update()
        {
            if (Time.frameCount == openFrame) return;
            if (Keys.EscPressed || Keys.CalendarPressed)
            {
                Menus.ClosedFrame = Time.frameCount;
                Destroy(gameObject);
            }
        }

        void OnDestroy()
        {
            IsOpen = false;
            ShopScreen.WorldOpen = false;
            if (pausedHere) { GameManager.Paused = false; Time.timeScale = 1f; }
        }
    }
}
