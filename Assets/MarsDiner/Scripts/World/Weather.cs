namespace MarsDiner
{
    /// <summary>
    /// 天氣（v0.51，P3）：每天一種——多雲、晴天、沙塵暴。
    /// - 晴天：晚上客人多 15%、小費 +10%。盛夏季比較常出太陽。
    /// - 沙塵暴：地底礦變多（×1.5）、生物變多（×1.4），但是風沙會多耗氧氣；地表走路變慢、採集點多採 1 個（原本的沙塵暴事件）。沙暴季比較常颳。
    /// - 多雲：沒有特別效果。
    /// - 下雨（v0.71 結局之後）：溫室會打開天窗，翻好的土全部自動澆水。
    /// - 大沙暴（v0.72 第 9 章，Story.Storm）：每天都是沙暴，一直到打散沙暴之眼；溫室收成減半、走路稍慢，補給船和觀光團都不會來。
    /// 當天抽到隨機事件「沙塵暴」就是沙塵暴天；沒有事件時也可能颳起沙塵暴（會一起觸發沙塵暴事件的效果）。
    /// 旗標：wx 今天的天氣（0 多雲、1 晴天、2 沙塵暴）、wx_day 是哪一天抽的。
    /// </summary>
    public static class Weather
    {
        public const int Cloudy = 0, Sunny = 1, Dust = 2, Rainy = 3;
        static readonly string[] Names = { "多雲", "晴天", "沙塵暴", "下雨" }; // v0.71：下雨只有在結局「會下雨的星球」之後才有

        public static int Today
        {
            get
            {
                if (GameState.Flag("wx_day") != GameState.Day) Roll();
                if (Story.Storm) return Dust;
                int w = GameState.Flag("wx");
                return w == Rainy && Endings.World != Endings.Rain ? Cloudy : w; // 回到晚宴改選別的結局，雨就停了
            }
        }

        public static bool IsSunny { get { return Today == Sunny; } }
        public static bool IsDust { get { return Today == Dust; } }
        public static bool IsRain { get { return Today == Rainy; } }
        public static string Name { get { return Names[Today]; } }

        /// <summary>新的一天（隨機事件抽完之後）呼叫；同一天只抽一次。</summary>
        public static void Roll()
        {
            int day = GameState.Day;
            GameState.Flags["wx_day"] = day;
            int w = Cloudy;
            if (DailyEvents.Is("dust_storm")) w = Dust;
            else if (Story.Storm) w = Cloudy; // 沙暴停的那一天，天空還灰灰的
            else if (Calendar.Today != null) w = Calendar.Today.Id == "lantern" ? Dust : Sunny; // 節慶：沙塵暴祭颳風，其他放晴
            else
            {
                var rng = new System.Random(day * 6151 + GameState.Slot * 337 + 11);
                double r = rng.NextDouble();
                int season = SideContent.Season;
                double sun = season == 1 ? 0.45 : season == 3 ? 0.2 : 0.3;
                double dust = season == 2 ? 0.2 : 0.05;
                if ((Colony.Legacy || Story.Reached("c1_panels")) && DailyEvents.Today == null && r < dust) { w = Dust; DailyEvents.Force(0); } // All[0] 是沙塵暴事件
                else if (Endings.World == Endings.Rain && r < dust + 0.35) w = Rainy; // v0.71
                else if (r < dust + sun) w = Sunny;
            }
            GameState.Flags["wx"] = w;
        }

        // ---- 效果（其他系統查詢用）
        public static float SpawnMult { get { return IsSunny ? 0.85f : 1f; } }
        public static float TipMult { get { return IsSunny ? 1.1f : 1f; } }
        public static float OreMult { get { return IsDust ? 1.5f : 1f; } }
        public static float CrawlerMult { get { return IsDust && !GameState.Grace ? 1.4f : 1f; } } // 新手保護期不加難度
        /// <summary>地底每秒多耗的氧氣（氣閘裡不算）。</summary>
        public static float DiveDrain { get { return IsDust && !GameState.Grace ? 0.35f : 0f; } }

        public static string HudLine
        {
            get
            {
                switch (Today)
                {
                    case Sunny: return "天氣：" + Ui.Y("晴天") + (GameState.Has("diner") || Colony.Legacy ? "<size=14>（晚上客人多、小費 +10%）</size>" : "");
                    case Dust: return Story.Storm ? "天氣：<color=#ff9050>大沙暴</color><size=14>（溫室收成減半；地底礦多，但更耗氧氣）</size>" : "天氣：<color=#ffa060>沙塵暴</color><size=14>（地底礦多" + (GameState.Grace ? "）" : "，但更耗氧氣）") + "</size>";
                    case Rainy: return "天氣：<color=#8fd0ff>下雨</color><size=14>（溫室開了天窗，今天不用澆水）</size>";
                    default: return "天氣：多雲";
                }
            }
        }
    }
}
