using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.38 目標系統：讓玩家每天、每週、長期都知道自己在追什麼。
    /// 1. 每日 3 個小目標：早上抽，做完全部有獎勵。
    /// 2. 地球總部每週評鑑：每 7 天結算一次，達標拿補助金。
    /// 3. 殖民地等級：蓋房子、居民搬來、交收集包、完成任務都加經驗，每升一級有獎勵。
    /// 全部存在 GameState.Flags，舊存檔不用轉換。
    /// </summary>
    public static class Goals
    {
        static int F(string k) { return GameState.Flag(k); }
        static void Set(string k, int v) { GameState.Flags[k] = v; }

        /// <summary>剛完成的事（右上任務框會閃一下）。</summary>
        public static string JustDone;
        /// <summary>今天早上要播的地球總部週報（null＝沒有）。</summary>
        public static string PendingReview;
        /// <summary>今天早上要播目標系統介紹（旗標已經在存檔前設好）。</summary>
        public static bool PendingTip;

        static bool Diner { get { return GameState.Has("diner") || Colony.Legacy; } }
        static bool Farm { get { return GameState.Has("farm") || Colony.Legacy; } }

        // ================================================================ 殖民地等級

        public const int MaxLevel = 10;

        /// <summary>升到 lv 級需要的總經驗（Lv1＝0、Lv2＝100、Lv3＝250、Lv4＝450…）。</summary>
        public static int XpFor(int lv) { return lv <= 1 ? 0 : 25 * (lv - 1) * (lv + 2); }

        public static int Xp { get { return F("cxp"); } }
        public static int Level
        {
            get
            {
                int lv = 1;
                while (lv < MaxLevel && Xp >= XpFor(lv + 1)) lv++;
                return lv;
            }
        }

        static readonly string[] LevelRewardText =
        {
            "", "",
            "電擊網 ×5＋$200",          // Lv2
            "菜單格 +1",                // Lv3
            "$500＋返回信標 ×2",         // Lv4
            "每晚客人變多",              // Lv5
            "菜單格 +1",                // Lv6
            "$1000＋灑水器 ×4",          // Lv7
            "每晚客人再變多",            // Lv8
            "熱門菜售價 ×1.5 → ×1.75",   // Lv9
            "$3000＋殖民地紀念碑",       // Lv10
        };

        // ---- v0.40 殖民地成長階段（每 2 級一階：Lv1-2 著陸點、3-4 前哨站、5-6 聚落、7-8 小鎮、9-10 火星城）
        public static readonly string[] StageNames = { "著陸點", "前哨站", "聚落", "小鎮", "火星城" };
        public static int Stage { get { return Mathf.Clamp((Level - 1) / 2, 0, 4); } }
        public static string ColonyName { get { return "赤岩" + StageNames[Stage]; } }
        public static string NextStageText { get { int s = Stage; return s >= 4 ? "" : "Lv." + (s * 2 + 3) + " 升級為「" + StageNames[s + 1] + "」"; } }

        public static string NextReward { get { int lv = Level; return lv >= MaxLevel ? "" : LevelRewardText[lv + 1]; } }

        static void GiveLevelReward(int lv)
        {
            switch (lv)
            {
                case 2: Kitchen.Nets += 5; GameState.Money += 200; break;
                case 3: Set("menu_bonus", F("menu_bonus") + 1); break;
                case 4: GameState.Money += 500; GameState.Beacons += 2; break;
                case 5: Set("guest_bonus", F("guest_bonus") + 1); break;
                case 6: Set("menu_bonus", F("menu_bonus") + 1); break;
                case 7: GameState.Money += 1000; GameState.Sprinklers += 4; break;
                case 8: Set("guest_bonus", F("guest_bonus") + 1); break;
                case 9: Set("trend_up", 1); break;
                case 10: GameState.Money += 3000; Set("monument", 1); break;
            }
        }

        /// <summary>加殖民地經驗；升級就發獎勵、閃提示。</summary>
        public static void AddXp(int n, string why = null)
        {
            if (n <= 0) return;
            int before = Level;
            Set("cxp", Xp + n);
            int after = Level;
            for (int lv = before + 1; lv <= after; lv++)
            {
                GiveLevelReward(lv);
                Sfx.Play("levelup");
                JustDone = "殖民地升到 Lv." + lv + "！獎勵：" + LevelRewardText[lv];
            }
        }

        public static string LevelLine()
        {
            int lv = Level;
            if (lv >= MaxLevel) return ColonyName + " " + Ui.Y("Lv." + lv) + "（最高級）";
            int cur = Xp - XpFor(lv), need = XpFor(lv + 1) - XpFor(lv);
            int bars = Mathf.Clamp(cur * 8 / Mathf.Max(1, need), 0, 8);
            return ColonyName + " " + Ui.Y("Lv." + lv) + " <color=#7ad8ff>" + new string('■', bars) + "</color><color=#3a4258>" + new string('■', 8 - bars) + "</color> " +
                   cur + "/" + need + "\n<size=13><color=#8a93a8>下一級：</color>" + NextReward +
                   ((lv + 1) % 2 == 1 ? "＋升級為「" + StageNames[Mathf.Min(4, lv / 2)] + "」" : "") + "</size>";
        }

        // ================================================================ 每日 3 個小目標

        class Daily
        {
            public string Stat;            // 用哪個統計值的「今天增加量」算進度（"depth" 特別：今天最深）
            public string Text;            // {0}＝數量
            public int Min, Max;
            public System.Func<bool> Ok;
        }

        static readonly Daily[] Dailies =
        {
            new Daily { Stat = "served", Text = "出餐 {0} 份", Min = 10, Max = 34, Ok = () => Diner },
            new Daily { Stat = "trend", Text = "賣出 {0} 份今晚熱門菜", Min = 3, Max = 10, Ok = () => Diner && Kitchen.Trend != null },
            new Daily { Stat = "prime_served", Text = "端出 {0} 份極品★料理", Min = 2, Max = 4, Ok = () => Diner },
            new Daily { Stat = "netted", Text = "用電擊網活捉 {0} 隻生物", Min = 1, Max = 3, Ok = () => Kitchen.Nets > 0 },
            new Daily { Stat = "harvested", Text = "收成 {0} 個作物", Min = 6, Max = 24, Ok = () => Farm && Story.Stat("harvested") > 0 },
            new Daily { Stat = "ore", Text = "帶回 {0} 個礦物", Min = 8, Max = 26, Ok = () => true },
            new Daily { Stat = "got_ice", Text = "帶回 {0} 個冰晶", Min = 3, Max = 6, Ok = () => true },
            new Daily { Stat = "got_fungus", Text = "帶回 {0} 個火星菇", Min = 3, Max = 6, Ok = () => true },
            new Daily { Stat = "depth", Text = "下潛到地下 {0} 公尺", Min = 30, Max = 90, Ok = () => true },
            new Daily { Stat = "income", Text = "今晚營收 ${0}", Min = 300, Max = 5000, Ok = () => Diner && RecentIncome > 0 },
        };

        /// <summary>某個統計值現在的數字（"trend" 是今晚熱門菜賣出數、"depth" 是今天最深）。</summary>
        static int StatNow(string stat)
        {
            if (stat == "trend") { var t = Kitchen.Trend; return t == null ? 0 : Story.Stat("dish_" + t.Id); }
            if (stat == "depth") return Mathf.Max(F("today_depth"), LiveExtra != null ? LiveExtra("depth") : 0);
            return Story.Stat(stat) + (LiveExtra != null ? LiveExtra(stat) : 0);
        }

        /// <summary>下潛中：背包裡還沒結算的東西（讓每日目標即時更新）。結算時清掉。</summary>
        public static System.Func<string, int> LiveExtra;

        public static int GoalCount { get { return Enumerable.Range(0, 3).Count(i => F("dg_t" + i) > 0); } }

        /// <summary>早上抽今天的 3 個目標（目標數量隨天數慢慢變難）。</summary>
        public static void RollDaily()
        {
            Set("dg_day", GameState.Day);
            Set("today_depth", 0);
            Set("dg_all", 0);
            var open = Enumerable.Range(0, Dailies.Length).Where(i => Dailies[i].Ok()).ToList();
            float k = Mathf.Clamp01((GameState.Day - 1) / 40f);
            for (int g = 0; g < 3; g++)
            {
                Set("dg_c" + g, 0);
                if (open.Count == 0) { Set("dg_t" + g, 0); continue; }
                int pick = open[Random.Range(0, open.Count)];
                open.Remove(pick);
                var d = Dailies[pick];
                int n = Mathf.RoundToInt(Mathf.Lerp(d.Min, d.Max, Mathf.Clamp01(k + Random.Range(-0.15f, 0.15f))));
                if (d.Stat == "depth") n = Mathf.Min(n, Mathf.Max(20, Story.Stat("maxdepth") + 10)) / 5 * 5;
                if (d.Stat == "income") { int step = RecentIncome >= 4000 ? 500 : RecentIncome >= 1000 ? 100 : 50; n = Mathf.Max(100, Mathf.RoundToInt(RecentIncome * Random.Range(0.75f, 1.05f)) / step * step); } // v0.77 看最近幾晚賺多少
                Set("dg_t" + g, pick + 1);
                Set("dg_n" + g, Mathf.Max(1, n));
                Set("dg_b" + g, d.Stat == "depth" ? 0 : StatNow(d.Stat));
            }
        }

        static int Progress(int g)
        {
            int t = F("dg_t" + g) - 1;
            if (t < 0) return 0;
            var d = Dailies[t];
            return Mathf.Max(0, StatNow(d.Stat) - F("dg_b" + g));
        }

        /// <summary>v0.77 最近幾晚的平均營收（越近的晚上算越重；舊存檔先用全部的平均）。</summary>
        public static int RecentIncome { get { int a = F("inc_avg"); return a > 0 ? a : Story.Stat("income") / Mathf.Max(1, GameState.Day - 1); } }
        /// <summary>打烊時記一次。請客的晚上沒有營收，不算。</summary>
        public static void NoteIncome(int income) { if (income > 0) Set("inc_avg", F("inc_avg") > 0 ? (F("inc_avg") * 2 + income) / 3 : (RecentIncome > 0 ? (RecentIncome * 2 + income) / 3 : income)); }

        static bool DoneGoal(int g) { return F("dg_t" + g) > 0 && Progress(g) >= F("dg_n" + g); }

        public static int DailyReward { get { return Mathf.Min(60 + GameState.Day * 25, 2000); } }

        public static string DailyLines(bool compact)
        {
            int n = GoalCount;
            if (n == 0) return "";
            int done = Enumerable.Range(0, 3).Count(DoneGoal);
            var sb = new System.Text.StringBuilder();
            sb.Append("<color=#ffd24a>今日目標 " + done + "/" + n + "</color>");
            if (F("dg_all") > 0) { sb.Append("　<color=#7dff95>全部完成！</color>"); return sb.ToString(); }
            sb.Append("<size=13><color=#8a93a8>　全部完成：$" + DailyReward + "＋殖民地經驗 20</color></size>");
            if (compact) return sb.ToString();
            for (int g = 0; g < 3; g++)
            {
                int t = F("dg_t" + g) - 1;
                if (t < 0) continue;
                int need = F("dg_n" + g), have = Mathf.Min(Progress(g), need);
                bool ok = have >= need;
                string txt = string.Format(Dailies[t].Text, need);
                string prog = Dailies[t].Stat == "income" ? "$" + have + "/$" + need : have + "/" + need;
                sb.Append("\n<size=15>" + (ok ? "<color=#7dff95>■ " + txt + "</color>" : "□ " + txt + "　" + Ui.C(prog)) + "</size>");
            }
            return sb.ToString();
        }

        // ================================================================ 地球總部每週評鑑

        /// <summary>「火星的菜單」之後，改由殖民地自己的議會評鑑。</summary>
        static string ReviewBy { get { return Endings.World == Endings.Menu ? "殖民地議會" : "地球總部"; } }
        public static int Week { get { return (GameState.Day - 1) / 7; } }                 // 第幾週（0 起算）
        public static int DaysLeft { get { return 7 - (GameState.Day - 1) % 7; } }        // 這週還剩幾天（含今天）

        public static int WeekXpTarget { get { return 60 + 25 * Mathf.Min(Week, 12); } }
        public static int WeekIncomeTarget { get { return F("wk_diner") > 0 ? 1200 + 3000 * Mathf.Min(Week, 10) : 0; } }
        public static int WeekGrant { get { return Mathf.RoundToInt((300 + 700 * Mathf.Min(Week, 10)) * Skills.GrantMult); } }

        static int WeekXp { get { return Xp - F("wk_bxp"); } }
        static int WeekIncome { get { return Story.Stat("income") - F("wk_binc"); } }

        static void StartWeek()
        {
            Set("wk_idx", Week + 1);
            Set("wk_bxp", Xp);
            Set("wk_binc", Story.Stat("income"));
            Set("wk_diner", Diner ? 1 : 0);
        }

        public static string WeekLines(bool compact)
        {
            if (F("wk_idx") == 0) return "";
            if (Story.Storm) return "<color=#7ad8ff>地球總部評鑑</color>　<color=#ff9a7a>通訊中斷，沙暴停了再算</color>";
            string s = "<color=#7ad8ff>" + ReviewBy + "評鑑</color>　第 " + (Week + 1) + " 週・還剩 " + Ui.Y(DaysLeft + "") + " 天";
            if (compact) return s;
            s += "\n<size=14>" + Mark(WeekXp >= WeekXpTarget) + "殖民地經驗 " + Mathf.Min(WeekXp, WeekXpTarget) + "/" + WeekXpTarget;
            if (WeekIncomeTarget > 0) s += "　" + Mark(WeekIncome >= WeekIncomeTarget) + "營收 $" + Mathf.Min(WeekIncome, WeekIncomeTarget) + "/$" + WeekIncomeTarget;
            s += "\n<color=#8a93a8>達標補助金：$" + WeekGrant + "</color></size>";
            return s;
        }

        static string Mark(bool ok) { return ok ? "<color=#7dff95>■</color>" : "□"; }

        // ================================================================ 每天早上（存檔前呼叫）

        /// <summary>早上：週一（每 7 天）先結算上一週，再開新的一週；然後抽今天的目標。</summary>
        public static void Morning()
        {
            if (F("goals_v38") == 0)
            {
                Set("goals_v38", 1);
                // 舊存檔：照已經蓋的房子、已經搬來的人先給一些經驗，等級才不會從 1 開始
                int xp = GameState.Built.Count * 30 + Kitchen.BundlesDone * 40 + Story.Index * 15;
                Set("cxp", Mathf.Max(Xp, xp));
                StartWeek();
            }
            else if (F("wk_idx") != Week + 1 && Story.Storm) StartWeek(); // v0.72：大沙暴，跟地球斷訊，不評鑑
            else if (F("wk_idx") != Week + 1)
            {
                // 新的一週：結算上一週
                bool xpOk = WeekXp >= PrevXpTarget();
                int incTarget = PrevIncomeTarget();
                bool incOk = incTarget == 0 || WeekIncome >= incTarget;
                int grant = Mathf.RoundToInt((300 + 700 * Mathf.Min(F("wk_idx") - 1, 10)) * Skills.GrantMult);
                var sb = new System.Text.StringBuilder();
                sb.Append("【" + ReviewBy + "週報・第 " + F("wk_idx") + " 週】\n");
                sb.Append((xpOk ? "■" : "□") + " 殖民地經驗 " + WeekXp + "/" + PrevXpTarget());
                if (incTarget > 0) sb.Append("　" + (incOk ? "■" : "□") + " 營收 $" + WeekIncome + "/$" + incTarget);
                if (xpOk && incOk)
                {
                    GameState.Money += grant;
                    Story.AddStat("reviews_passed");
                    sb.Append("\n\n評鑑通過！撥下補助金 " + Ui.Y("$" + grant) + "，殖民地經驗 +50。");
                    AddXp(50);
                }
                else sb.Append("\n\n這週沒達標，補助金先保留。下週繼續加油！");
                PendingReview = sb.ToString();
                StartWeek();
            }
            if (F("dg_day") != GameState.Day) RollDaily(); // 讀檔重進同一天不會重抽
        }

        static int PrevXpTarget() { return 60 + 25 * Mathf.Min(F("wk_idx") - 1, 12); }
        static int PrevIncomeTarget() { return F("wk_diner") > 0 ? 1200 + 3000 * Mathf.Min(F("wk_idx") - 1, 10) : 0; }

        // ================================================================ 隨時檢查

        /// <summary>檢查每日目標有沒有完成（完成的會發獎勵）。回傳要提示的文字，沒有就 null。</summary>
        public static string Check()
        {
            string msg = null;
            if (LiveExtra != null) return null; // 地底還沒結算，回到地面再發獎勵（昏倒會掉東西）
            for (int g = 0; g < 3; g++)
            {
                if (F("dg_c" + g) > 0 || !DoneGoal(g)) continue;
                Set("dg_c" + g, 1);
                Sfx.Play("goal");
                AddXp(5);
                msg = "今日目標完成：" + string.Format(Dailies[F("dg_t" + g) - 1].Text, F("dg_n" + g));
            }
            int n = GoalCount;
            if (n > 0 && F("dg_all") == 0 && Enumerable.Range(0, 3).Count(DoneGoal) == n)
            {
                Set("dg_all", 1);
                GameState.Money += DailyReward;
                AddXp(20);
                Story.AddStat("daily_all");
                msg = "今日目標全部完成！+$" + DailyReward + "、殖民地經驗 +20";
            }
            if (msg != null && JustDone == null) JustDone = msg;
            return msg;
        }
    }
}
