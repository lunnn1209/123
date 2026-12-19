using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    public class FestivalDef
    {
        public string Id, Name, Desc, Morning;
        public int Season, Day;
    }

    /// <summary>一位居民的生日與送禮喜好。</summary>
    public class GiftTaste
    {
        public int Season, Day;
        public string[] Loves, Likes, Dislikes;
        public string LoveLine, LikeLine, NeutralLine, DislikeLine;
    }

    /// <summary>
    /// 行事曆（v0.44，P2）：每季一個固定節慶、居民生日、送禮。
    /// 節慶當天沒有隨機事件，有自己的效果；和居民第一次聊天好感多 +1。
    /// 送禮：靠近居民按 Q，每人每天一次。最愛 +2、喜歡 +1、普通 0、討厭 -1；生日當天加倍。
    /// 旗標：fes_got_&lt;day&gt; 節慶禮物領過、gift_day_&lt;id&gt; 今天送過、gk_&lt;id&gt;_&lt;item&gt; 知道的喜好（1 最愛／2 喜歡／3 討厭）。
    /// </summary>
    public static class Calendar
    {
        public static readonly FestivalDef[] Festivals =
        {
            new FestivalDef { Id = "sowing", Name = "地球連線日", Season = 0, Day = 8,
                Desc = "種子攤半價，早上送一包當季種子；晚上客人多 25%。",
                Morning = "嗶嗶！今天是「地球連線日」！大家會跟地球的家人視訊。地球也寄來了種子：種子攤半價，小鍋還幫你領了一包當季種子！" },
            new FestivalDef { Id = "feast", Name = "火星年慶典", Season = 1, Day = 10,
                Desc = "晚上小費 ×1.5、客人多 30%。",
                Morning = "嗶嗶！今天是一年一度的「火星年慶典」！全殖民地都在慶祝又撐過了一個火星年。晚上客人會變多，小費也特別大方。主廚，火力全開吧！" },
            new FestivalDef { Id = "lantern", Name = "沙塵暴祭", Season = 2, Day = 7,
                Desc = "早上送 5 支火把；晚上菜價 ×1.3。",
                Morning = "嗶……今天是「沙塵暴祭」。大家會在窗邊點燈，祈求沙暴早點過去，晚上再一起吃頓熱的。小鍋幫你領了 5 支火把！" },
            new FestivalDef { Id = "icelight", Name = "雙月夜", Season = 3, Day = 12,
                Desc = "早上送 6 個冰晶；晚上小費 ×1.3。",
                Morning = "嗶嗶！今天是「雙月夜」！火衛一和火衛二會一起掛在天上，大家會用冰晶做燈籠來賞月。小鍋領到 6 個冰晶，晚上客人的小費也會比較多喔！" },
        };

        public static FestivalDef FestivalOn(int season, int day) { return Festivals.FirstOrDefault(f => f.Season == season && f.Day == day); }
        public static FestivalDef Today { get { return FestivalOn(SideContent.Season, SideContent.DayInSeason); } }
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

        // ================================================================ 生日與送禮

        static GiftTaste T(int season, int day, string loves, string likes, string dislikes, string love, string like, string neutral, string dislike)
        {
            return new GiftTaste
            {
                Season = season, Day = day,
                Loves = loves.Split(' '), Likes = likes.Split(' '), Dislikes = dislikes.Split(' '),
                LoveLine = love, LikeLine = like, NeutralLine = neutral, DislikeLine = dislike,
            };
        }

        public static readonly Dictionary<string, GiftTaste> Tastes = new Dictionary<string, GiftTaste>
        {
            { "chef", T(1, 5, "fungus pepper sundried", "meat wheat jam pickle", "iron copper",
                "這、這是……頂級食材！哼，我會好好用的。……謝了。", "還不錯嘛。我收下了。", "喔。……放那邊吧。", "給廚師礦石？你是要我炒石頭嗎？") },
            { "miner", T(3, 3, "gold meat", "copper titanium potato", "strawberry jam",
                "……好東西。謝了。", "……嗯。用得到。", "……嗯。", "……太甜了。") },
            { "alien", T(2, 11, "ice jam strawberry", "potato tomato wheat meat fungus", "pepper",
                "咕嚕咕嚕咕嚕！！這是咕嚕最最最喜歡的！咕嚕要跳舞了咕嚕！", "好吃的咕嚕！謝謝主廚咕嚕！", "咕嚕？咕嚕收下了咕嚕。", "辣辣辣辣——！咕嚕的舌頭著火了咕嚕！") },
            { "farmer", T(0, 4, "strawberry tomato pickle", "wheat potato microbe", "meat iron",
                "哇……好漂亮。我會好好珍惜的，謝謝你。", "謝謝你，我很喜歡。", "謝謝。你人真好。", "啊……這個，我可能用不太到……對不起。") },
            { "bot", T(0, 12, "copper iron titanium", "rare gold", "ice jam",
                "嗶嗶嗶嗶！！新零件！叮咚的開心值破表了！嗶！", "嗶！謝謝主廚！叮咚收下了！", "嗶？叮咚會把它好好歸檔的。", "嗶……黏黏的、冰冰的……叮咚的齒輪不喜歡。") },
            { "mechanic", T(2, 2, "titanium rare", "copper iron gold", "strawberry jam",
                "……你怎麼知道我正缺這個？算你識貨。", "嗯，用得上。謝了。", "……喔。收下了。", "甜的？我又不是小孩子。") },
            { "traveler", T(1, 13, "strawberry rare pearl", "tomato sundried ice", "iron",
                "這個……讓我想起一個很遠的地方。謝謝你，朋友。", "謝謝。旅人收到禮物，總是很開心的。", "謝謝，我會帶著它。", "鐵礦啊……背在身上有點重呢。") },
            { "officer", T(3, 9, "meat potato", "wheat ice", "pepper jam",
                "……這份禮物完全符合我的喜好。依規定我必須說：謝謝你。", "收到。這不算違規。", "已登記。", "這個……不在我的營養標準裡。") },
            { "scientist", T(1, 2, "microbe pearl rare", "fungus ice jellyfin", "potato",
                "太棒了太棒了！這是樣本！完美的樣本！我愛你主廚！不對，我愛這個樣本！", "有意思！我拿去分析看看！", "嗯嗯，謝謝！", "馬鈴薯……馬鈴薯沒有什麼好研究的啦。") },
            { "kid", T(0, 10, "tomato jam strawberry copper", "ice wheat", "pepper pickle",
                "哇啊啊啊！是我最喜歡的！主廚最好了！", "謝謝主廚！", "嗯？謝謝……", "嗚……好辣好酸……我不要啦！") },
        };

        public static bool IsBirthday(string id)
        {
            GiftTaste t;
            return Tastes.TryGetValue(id, out t) && t.Season == SideContent.Season && t.Day == SideContent.DayInSeason;
        }

        public static string BirthdayText(string id)
        {
            GiftTaste t;
            return Tastes.TryGetValue(id, out t) ? SideContent.SeasonNames[t.Season] + " 第 " + t.Day + " 天" : "";
        }

        public static string[] BirthdaysOn(int season, int day)
        {
            return Tastes.Where(kv => kv.Value.Season == season && kv.Value.Day == day).Select(kv => kv.Key).ToArray();
        }

        public static bool GaveToday(string id) { return GameState.Flag("gift_day_" + id) == GameState.Day; }

        /// <summary>1 最愛、2 喜歡、3 討厭、0 普通。</summary>
        public static int TasteOf(string id, string item)
        {
            GiftTaste t;
            if (!Tastes.TryGetValue(id, out t)) return 0;
            if (t.Loves.Contains(item)) return 1;
            if (t.Likes.Contains(item)) return 2;
            if (t.Dislikes.Contains(item)) return 3;
            return 0;
        }

        /// <summary>送一個禮物：扣東西、加好感、記住喜好，回傳要播的對話。</summary>
        public static Line[] Give(string id, string item)
        {
            if (GameState.IsMineral(item)) GameState.Minerals[item] -= 1; else GameState.Storage[item] -= 1;
            GameState.Flags["gift_day_" + id] = GameState.Day;
            int taste = TasteOf(id, item);
            if (taste > 0) GameState.Flags["gk_" + id + "_" + item] = taste;
            int delta = taste == 1 ? 2 : taste == 2 ? 1 : taste == 3 ? -1 : 0;
            bool bday = IsBirthday(id);
            if (bday) delta *= 2;
            int before = TownsfolkData.Hearts(id);
            TownsfolkData.AddHearts(id, delta);
            Story.AddStat("gifts");
            var t = Tastes[id];
            var def = TownsfolkData.Get(id);
            var lines = new List<Line>();
            string sp = "town_" + id;
            if (bday) lines.Add(new Line { Speaker = sp, Text = "這是……生日禮物？你記得今天是我的生日！" });
            lines.Add(new Line { Speaker = sp, Text = taste == 1 ? t.LoveLine : taste == 2 ? t.LikeLine : taste == 3 ? t.DislikeLine : t.NeutralLine });
            string tag = taste == 1 ? Ui.Y("最愛") : taste == 2 ? Ui.C("喜歡") : taste == 3 ? "<color=#ff7a6a>討厭</color>" : "普通";
            int after = TownsfolkData.Hearts(id);
            lines.Add(new Line { Text = "送給" + def.Name + "：" + GameState.ItemName(item) + "（" + tag + "）　好感 " + before + " → " + after + (bday ? "　<color=#ff8ab0>生日加倍！</color>" : "") });
            Sfx.Play(taste == 1 ? "goal" : taste == 3 ? "angry" : "coin");
            return lines.ToArray();
        }

        /// <summary>已經知道的喜好（送過才知道）。</summary>
        public static string KnownTastes(string id)
        {
            var parts = new List<string>();
            foreach (var it in GameState.Items)
            {
                int k = GameState.Flag("gk_" + id + "_" + it.Id);
                if (k == 1) parts.Add(Ui.Y(it.Name));
                else if (k == 2) parts.Add(Ui.C(it.Name));
                else if (k == 3) parts.Add("<color=#ff7a6a>" + it.Name + "</color>");
            }
            return parts.Count == 0 ? "<color=#8a93a8>（還不知道）</color>" : string.Join("、", parts.ToArray());
        }

        /// <summary>今天的節慶／生日一行字（給畫面左上角）。</summary>
        public static string TodayLine()
        {
            var parts = new List<string>();
            var f = Today;
            if (f != null) parts.Add("<color=#ffd24a>節慶：" + f.Name + "</color>");
            foreach (var id in BirthdaysOn(SideContent.Season, SideContent.DayInSeason))
            {
                var d = TownsfolkData.Get(id);
                if (d != null && Colony.Arrived(id)) parts.Add("<color=#ff8ab0>" + d.Name + "生日</color>");
            }
            return string.Join("　", parts.ToArray());
        }
    }

    /// <summary>送禮選單：列出冷藏庫和礦物倉庫裡有的東西。</summary>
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
            Ui.Header(v.transform, "送禮給" + def.Name + (Calendar.IsBirthday(townId) ? "　<color=#ff8ab0>今天生日！好感加倍</color>" : ""), 28);
            Ui.Label(v.transform, "好感 " + TownsfolkData.Hearts(townId) + "/" + TownsfolkData.MaxHearts + "　已知喜好：" + Calendar.KnownTastes(townId) +
                                  "\n<size=14>最愛 +2、喜歡 +1、普通 0、討厭 -1；每人每天可以送一次。</size>", 18);
            var items = GameState.Items.Where(it => SideContent.Have(it.Id) > 0).ToList();
            if (items.Count == 0) Ui.Label(v.transform, "冷藏庫和礦物倉庫都是空的。", 20, Ui.Cyan);
            for (int i = 0; i < items.Count; i += 3)
            {
                var row = Ui.Row(v.transform, 10);
                for (int k = i; k < Mathf.Min(i + 3, items.Count); k++)
                {
                    var it = items[k];
                    int known = GameState.Flag("gk_" + townId + "_" + it.Id);
                    var b = Ui.Button(row.transform, it.Name + " ×" + SideContent.Have(it.Id) +
                                      (known == 1 ? "　<color=#ffd24a>最愛</color>" : known == 2 ? "　<color=#73e6ff>喜歡</color>" : known == 3 ? "　<color=#ff7a6a>討厭</color>" : ""), () =>
                    {
                        var lines = Calendar.Give(townId, it.Id);
                        Close();
                        if (onGive != null) onGive(lines);
                    }, 18);
                    Ui.Size(b, 280, 46);
                }
            }
            Ui.Button(v.transform, "不送了（ESC）", Close, 20, true);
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

    /// <summary>行事曆畫面（C 鍵或暫停選單）：這一季 14 天，標出節慶和生日；下面列四季節慶和居民的生日、已知喜好。</summary>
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
                    if (f != null) body += "<color=#ffd24a>" + f.Name + "</color>\n";
                    foreach (var id in bd) body += "<color=#ff8ab0>" + TownsfolkData.Get(id).Name + "生日</color>\n";
                    Ui.Label(cell.transform, "<size=14>" + body.TrimEnd('\n') + "</size>", 14);
                }
            }

            Ui.Label(v.transform, "四季節慶", 22, Ui.Yellow);
            foreach (var f in Calendar.Festivals)
                Ui.Label(v.transform, SideContent.SeasonNames[f.Season] + " 第 " + f.Day + " 天　" + Ui.Y(f.Name) + "　<size=16>" + f.Desc + "</size>", 18);
            Ui.Label(v.transform, "居民的生日與喜好（靠近居民按 " + Ui.Key("Q") + " 送禮，生日當天好感加倍）", 22, Ui.Yellow);
            foreach (var d in TownsfolkData.All)
            {
                if (!Colony.Arrived(d.Id)) continue;
                Ui.Label(v.transform, d.Name + "　<size=16>生日 " + Calendar.BirthdayText(d.Id) + "　已知喜好：" + Calendar.KnownTastes(d.Id) + "</size>", 18);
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
