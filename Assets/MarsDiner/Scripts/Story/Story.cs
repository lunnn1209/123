using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// 主線進度。狀態都存在 GameState.Flags（跟著存檔走）：
    ///   opening = 開場是否播過；quest = 目前任務索引；qstate = 0 還沒介紹 / 1 進行中 / 2 已完成、等回報；
    ///   qb = 接任務時的統計基準值；ending = 1/2 選了哪個結局；stat_* = 各種累計統計。
    /// 劇情只在「安全時機」播放：每天早上的農場、補給站。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class Story
    {
        public static QuestDef[] Quests { get { return StoryData.Quests; } }

        // ---------------------------------------------------------------- 統計
        public static int Stat(string key) { return GameState.Flag("stat_" + key); }
        public static void AddStat(string key, int n = 1) { GameState.Flags["stat_" + key] = Stat(key) + n; }
        public static void MaxStat(string key, int v) { if (v > Stat(key)) GameState.Flags["stat_" + key] = v; }

        static void Set(string k, int v) { GameState.Flags[k] = v; }

        public static int Index { get { return GameState.Flag("quest"); } }
        public static int State { get { return GameState.Flag("qstate"); } }
        public static bool AllDone { get { return Index >= Quests.Length; } }
        public static QuestDef Current { get { return AllDone ? null : Quests[Index]; } }
        /// <summary>第 10 章的結局（v0.71：1 會下雨、2 安靜、3 火星的菜單、4 空著的位子）。第 5 章舊版的結局記在 "ending"，不再用。</summary>
        public static int Ending { get { return GameState.Flag("ending10"); } }
        public static int Chapter { get { return AllDone ? Quests[Quests.Length - 1].Chapter : Current.Chapter; } }

        /// <summary>這個任務是不是已經回報完成了（v0.36，給移民進駐用）。</summary>
        public static bool IsDone(string questId)
        {
            int i = Array.FindIndex(Quests, q => q.Id == questId);
            return i >= 0 && Index > i;
        }

        /// <summary>這個任務已經接到了（或做完了）嗎？</summary>
        public static bool Reached(string questId)
        {
            int i = Array.FindIndex(Quests, q => q.Id == questId);
            return i >= 0 && (Index > i || (Index == i && State > 0));
        }

        // ---------------------------------------------------------------- v0.72 主線造成的「現在是什麼狀況」

        /// <summary>第 9 章的大沙暴：從配給開始，到打散沙暴之眼、跟米拉回報為止。</summary>
        public static bool Storm { get { return Reached("c9_stock") && !IsDone("c9_eye"); } }
        /// <summary>沙暴裡溫室的收成減半（無條件進位，至少 1 個）。</summary>
        public static int StormYield(int n) { return Storm ? Mathf.Max(1, (n + 1) / 2) : n; }
        /// <summary>第 8 章：阿德停職，不在工作坊。</summary>
        public static bool AdeAway { get { return Reached("c8_spice") && !IsDone("c8_duel"); } }
        /// <summary>葛雷寫完報告就回地球了，第 10 章跟著代表團再來。</summary>
        public static bool GrayAway { get { return IsDone("c4_tower") && !Reached("c10_guide"); } }
        /// <summary>救災之夜：今晚請客，不收錢。</summary>
        public static bool FreeNight { get { return !AllDone && State == 1 && Current.Id == "c9_relief"; } }

        // ---------------------------------------------------------------- v0.72 料理對決：哪一天比由你決定，輸了要等 3 天

        public const int DuelRest = 3, DuelPenalty = 40;
        /// <summary>進行中的對決任務（沒有就是 null）。</summary>
        public static QuestDef DuelQuest
        {
            get
            {
                if (GameState.Flag("opening") == 0 || AllDone || State != 1) return null;
                return Current.Key == "duel1" || Current.Key == "duel2" ? Current : null;
            }
        }
        /// <summary>還要等幾天才能再比。</summary>
        public static int DuelWait { get { return Mathf.Max(0, GameState.Flag("duel_wait") - GameState.Day); } }
        public static bool DuelTonight { get { return GameState.Flag("duel_day") == GameState.Day; } }
        public static void AcceptDuel() { Set("duel_day", GameState.Day); }

        // v0.35 以前的任務順序（舊存檔用來對照）
        static readonly string[] LegacyIds =
        {
            "c1_harvest", "c1_serve", "c1_mine", "c1_greenhouse", "c2_depth", "c2_icemaker", "c2_rep", "c2_o2",
            "c3_microbe", "c3_depth", "c3_rare", "c3_refinery", "c4_expand", "c4_parfait", "c4_soup", "c4_rep", "c4_tower",
            "c5_bottom", "c5_guardian", "c5_rare", "c5_feast",
        };

        /// <summary>舊存檔：照任務 id 找到新任務表的位置；新表沒有的任務就跳到同一章第一個任務。</summary>
        public static void RemapLegacyQuest()
        {
            int old = Index;
            if (old >= LegacyIds.Length) { Set("quest", Quests.Length); return; }
            string id = LegacyIds[old];
            int i = Array.FindIndex(Quests, q => q.Id == id);
            if (i < 0)
            {
                int ch = id[1] - '0';
                i = Array.FindIndex(Quests, q => q.Chapter == ch);
                Set("qstate", 0);
            }
            Set("quest", Mathf.Max(0, i));
        }

        /// <summary>v0.73「回得來的路」：中繼信標要架多深。</summary>
        public const int BeaconDeep = 50;

        /// <summary>任務目前的進度數值（已經扣掉接任務時的基準）。</summary>
        public static int Progress(QuestDef q)
        {
            switch (q.Goal)
            {
                case Goal.Stat: return Stat(q.Key) - GameState.Flag("qb");
                case Goal.MaxStat:
                    if (q.Key == "gear") return GameState.Levels.Values.Sum(); // v0.75 升級過幾次裝備
                    if (q.Key == "beacondeep") return Elevator.Deepest >= BeaconDeep || Elevator.Count >= Elevator.Max ? 1 : 0; // v0.73（四座都架滿了也算）
                    return Stat(q.Key);
                case Goal.Rep: return GameState.Reputation - GameState.Flag("qb");
                case Goal.Money: return GameState.Money;
                case Goal.Build: return GameState.Has(q.Key) ? 1 : 0;
                case Goal.Have: return HaveCount(q.Key);
            }
            return 0;
        }

        static int HaveCount(string id)
        {
            if (id == "money") return GameState.Money;
            return GameState.IsMineral(id) ? GameState.Minerals[id] : GameState.Storage[id];
        }

        /// <summary>任務道具（q_ 開頭）現在要不要出現在潛點。</summary>
        public static bool WantsItem(string id)
        {
            return GameState.Flag("opening") > 0 && !AllDone && State == 1 && Current.Key == "got_" + id;
        }

        /// <summary>今晚是不是特別夜（任務進行中、有 Night 設定）。</summary>
        public static QuestDef NightQuest()
        {
            if (GameState.Flag("opening") == 0 || AllDone || State != 1) return null;
            var q = Current;
            if ((q.Key == "duel1" || q.Key == "duel2") && !DuelTonight) return null; // v0.72：今晚沒有應戰
            return q.Night != null || q.NightServed || (q.Goal == Goal.MaxStat && NightKeys.Contains(q.Key)) ? q : null;
        }
        static readonly string[] NightKeys = { "duel1", "duel2", "fest", "banquet", "heartfest", "party", "crystaldinner", "vip", "candle", "helpnight", "calmnight", "sweetnight", "coldnight", "shiftnight", "vip2" };



        /// <summary>打烊後呼叫：特別夜把今晚的成績記進任務。</summary>
        public static void RecordNight(int income, int served, int lost = 0, int sweet = 0)
        {
            var q = NightQuest();
            if (q == null) return;
            if (q.Goal == Goal.MaxStat && q.NightRule != "vip") MaxStat(q.Key, NightScore(q, income, served, lost, sweet)); // vip 在出餐時就記了
            if (q == DuelQuest && income < q.Target) // v0.72：輸了
            {
                Set("duel_wait", GameState.Day + DuelRest);
                GameState.Reputation = Mathf.Max(0, GameState.Reputation - DuelPenalty);
            }
            Tick();
        }

        /// <summary>v0.73：葛雷混在客人裡的那一晚，最多可以讓幾位客人等到生氣。</summary>
        public const int CalmMiss = 1;
        /// <summary>這個特別夜看什麼成績：營收、出餐數、沒讓人生氣的出餐數、甜的菜。</summary>
        public static int NightScore(QuestDef q, int income, int served, int lost, int sweet)
        {
            if (q.NightRule == "calm") return lost > CalmMiss ? 0 : served;
            if (q.NightRule == "sweet") return sweet;
            return q.NightServed ? served : income;
        }

        public static int TargetOf(QuestDef q) { return q.Goal == Goal.Build ? 1 : q.Target; }
        public static bool Met(QuestDef q) { return Progress(q) >= TargetOf(q); }

        /// <summary>營業中：今晚目前的成績（只拿來顯示，打烊才正式記進任務）。</summary>
        public static int LiveNight;

        public static string ProgressText(QuestDef q)
        {
            int p = Progress(q);
            if (LiveNight > p && q == Current) p = LiveNight;
            p = Mathf.Min(p, TargetOf(q));
            switch (q.Goal)
            {
                case Goal.Build: return p >= 1 ? "已完成" : "尚未建造";
                case Goal.Rep: return "聲望 +" + Mathf.Max(0, p) + " / +" + q.Target;
                case Goal.Money: return "$" + p + " / $" + q.Target;
                case Goal.Have: return (q.Key == "money" ? "$" + p + " / $" + q.Target : p + " / " + q.Target);
                case Goal.MaxStat:
                    if (q.Key == "maxdepth") return p + " / " + q.Target + " 公尺";
                    if (q.Key == "best_night" || ((q.Key == "duel1" || q.Key == "duel2" || q.Key == "banquet" || q.Key == "heartfest") && !q.NightServed)) return "$" + p + " / $" + q.Target;
                    if (q.Key.StartsWith("depth_")) return p + " / " + q.Target + " 公尺";
                    return p + " / " + q.Target;
            }
            return p + " / " + q.Target;
        }

        /// <summary>剛完成的任務（給 QuestTracker 顯示提示用）。</summary>
        public static string JustCompleted;

        /// <summary>每次可能影響任務的事件後呼叫：達成就發獎勵、標記為等待回報。</summary>
        public static void Tick()
        {
            if (GameState.Flag("opening") == 0 || AllDone || State != 1) return;
            var q = Current;
            if (!Met(q)) return;
            Complete(q);
        }

        static void Complete(QuestDef q)
        {
            Set("qstate", 2);
            if (q.Goal == Goal.Have)
            {
                if (q.Key == "money") GameState.Money -= q.Target;
                else if (GameState.IsMineral(q.Key)) GameState.Minerals[q.Key] -= q.Target;
                else GameState.Storage[q.Key] -= q.Target;
            }
            GameState.Money += q.RewardMoney;
            if (q.RewardItems != null)
                foreach (var kv in q.RewardItems)
                {
                    if (kv.Key.StartsWith("seed:")) GameState.Seeds[kv.Key.Substring(5)] += kv.Value;
                    else if (GameState.IsMineral(kv.Key)) GameState.Minerals[kv.Key] += kv.Value;
                    else GameState.Storage[kv.Key] += kv.Value;
                }
            JustCompleted = q.Title;
            PlayLog.Event("done " + q.Id); // v0.68
            Sfx.Play("quest");
            Goals.AddXp(15); // v0.38
        }

        public static string RewardText(QuestDef q)
        {
            var parts = new List<string>();
            if (q.RewardMoney > 0) parts.Add("$" + q.RewardMoney);
            if (q.RewardItems != null)
                foreach (var kv in q.RewardItems)
                {
                    string name = kv.Key.StartsWith("seed:") ? GameState.Crop(kv.Key.Substring(5)).SeedName : GameState.ItemName(kv.Key);
                    parts.Add(name + "×" + kv.Value);
                }
            return string.Join("、", parts.ToArray());
        }

        static void Activate(List<Line> lines)
        {
            var q = Current;
            if (Index == 0 || Quests[Index - 1].Chapter != q.Chapter)
                ChapterScenes.AddStart(lines, q.Chapter); // v0.43 章節開頭過場（卡片＋大頭像劇情）
            if (q.Intro != null) lines.AddRange(q.Intro);
            lines.Add(new Line { Text = "【新任務】" + Ui.Y(q.Title) + "\n" + q.Desc + "\n<color=#8a93a8>獎勵：" + RewardText(q) + "</color>" });
            Set("qb", Base(q));
            Set("qstate", 1);
        }
        /// <summary>接任務時記下的起點（從這裡開始算）。</summary>
        static readonly string[] Moved = { "c1_net", "c1_crates", "c1_flower", "c1_lamp" };
        /// <summary>v0.77：第一次收成從頭算（接任務前收的也算）；換過順序的舊存檔，做過的就直接達成。</summary>
        static int Base(QuestDef q) { return q.Id == "c1_harvest" || (GameState.Flag("mv77") > 0 && Moved.Contains(q.Id)) ? 0 : q.Goal == Goal.Stat ? Stat(q.Key) : q.Goal == Goal.Rep ? GameState.Reputation : 0; }

        // ---------------------------------------------------------------- 找 NPC 對話（開放世界）

        /// <summary>任務的委託人：介紹／回報對話裡第一個開口的角色（不算旁白和「你」）。</summary>
        public static string GiverOf(QuestDef q, bool done)
        {
            var lines = done ? q.Done : q.Intro;
            if (lines != null)
                foreach (var l in lines)
                    if (l.Speaker != null && l.Speaker != "you") return l.Speaker;
            if (done) return GiverOf(q, false);
            return "lia";
        }

        public static string NameOf(string npc)
        {
            string[] sp;
            return StoryData.Speakers.TryGetValue(npc, out sp) ? sp[0] : npc;
        }

        /// <summary>要找誰說話才能推進劇情（沒有就回傳 null）。</summary>
        public static string NextTalker()
        {
            if (GameState.Flag("opening") == 0) return null;
            if (AllDone) return GameState.Flag("finale10") == 1 && GameState.Flag("ending10_shown") == 0 ? "lia" : null;
            if (State == 2) return GiverOf(Current, true);
            if (State == 0) return GiverOf(Current, false);
            return null;
        }

        public static bool HasTalk(string npc) { Tick(); return NextTalker() == npc; }

        /// <summary>和 NPC 說話：有劇情就推進劇情，沒有就閒聊。</summary>
        public static void TalkTo(string npc, Action onDone)
        {
            Tick();
            var lines = new List<Line>();
            for (int guard = 0; guard < Quests.Length + 2 && !AllDone; guard++)
            {
                if (State == 2 && GiverOf(Current, true) == npc)
                {
                    var q = Current;
                    if (q.Done != null) lines.AddRange(q.Done);
                    lines.Add(new Line { Text = "【任務完成】" + Ui.Y(q.Title) + "\n<color=#8a93a8>獲得：" + RewardText(q) + "</color>" });
                    Set("quest", Index + 1);
                    Set("qstate", 0);
                    // v0.43 章節結尾過場：這是這一章的最後一個任務
                    if (AllDone || Current.Chapter != q.Chapter) ChapterScenes.AddEnd(lines, q.Chapter);
                    if (AllDone) { Set("finale10", 1); break; }
                    continue;
                }
                if (State == 0 && GiverOf(Current, false) == npc) { Activate(lines); Tick(); continue; }
                break;
            }
            JustCompleted = null;
            bool finale = npc == "lia" && AllDone && GameState.Flag("finale10") == 1 && GameState.Flag("ending10_shown") == 0;
            if (lines.Count == 0 && !finale)
            {
                DialogueBox.Play(new[] { StoryData.Chatter(npc, Chapter, GameState.Day) }, onDone);
                return;
            }
            Action next = () =>
            {
                if (!finale) { if (onDone != null) onDone(); return; }
                PlayFinale(onDone);
            };
            if (lines.Count > 0) DialogueBox.Play(lines.ToArray(), next);
            else next();
        }

        static void PlayFinale(Action onDone) { Endings.Play(onDone); }

        /// <summary>有沒有要播的劇情。</summary>
        public static bool HasPending()
        {
            if (GameState.Flag("opening") == 0) return true;
            if (AllDone) return GameState.Flag("ending10_shown") == 0 && GameState.Flag("finale10") == 1;
            Tick();
            return State != 1;
        }

        /// <summary>在安全時機播放所有待播的劇情（開場、任務回報、新任務、結局）。</summary>
        public static void RunPending(Action onDone)
        {
            Tick();
            var lines = new List<Line>();
            if (GameState.Flag("opening") == 0)
            {
                Set("opening", 1);
                // 開場之後直接介紹第一個任務
                if (State == 0 && !AllDone) { Activate(lines); Tick(); }
                JustCompleted = null;
                // v0.81：先播登陸大圖，關掉大圖再播章節卡片和第一個任務
                DialogueBox.Play(StoryData.Opening, () =>
                {
                    EndingStage.Close();
                    DialogueBox.Play(lines.ToArray(), onDone);
                });
                return;
            }
            // 連續處理：回報完成的任務 → 介紹下一個（如果下一個早就達成，也一起回報）
            for (int guard = 0; guard < Quests.Length + 2 && !AllDone; guard++)
            {
                if (State == 2)
                {
                    var q = Current;
                    if (q.Done != null) lines.AddRange(q.Done);
                    lines.Add(new Line { Text = "【任務完成】" + Ui.Y(q.Title) + "\n<color=#8a93a8>獲得：" + RewardText(q) + "</color>" });
                    Set("quest", Index + 1);
                    Set("qstate", 0);
                    // v0.43 章節結尾過場：這是這一章的最後一個任務
                    if (AllDone || Current.Chapter != q.Chapter) ChapterScenes.AddEnd(lines, q.Chapter);
                    if (AllDone) { Set("finale10", 1); break; }
                    continue;
                }
                if (State == 0) { Activate(lines); Tick(); continue; }
                break;
            }
            JustCompleted = null;

            bool finale = AllDone && GameState.Flag("finale10") == 1 && GameState.Flag("ending10_shown") == 0;
            Action next = () =>
            {
                if (!finale) { if (onDone != null) onDone(); return; }
                PlayFinale(onDone);
            };
            if (lines.Count > 0) DialogueBox.Play(lines.ToArray(), next);
            else next();
        }

        /// <summary>除錯用：直接完成目前的任務（編輯器選單 Mars Diner/Debug）。</summary>
        public static void DebugCompleteCurrent()
        {
            if (GameState.Flag("opening") == 0 || AllDone) return;
            if (State == 1) Complete(Current);
        }

        /// <summary>除錯用：跳到最後一個任務（測試結局用）。</summary>
        public static void DebugJumpToFinal()
        {
            Set("opening", 1);
            Set("quest", Quests.Length - 1);
            Set("qstate", 0);
        }

        /// <summary>
        /// v0.64：任務清單在第 1～4 章插入了 Boss 任務，舊存檔的任務位置照任務 id 換算回來。
        /// 已經走過的章節不補 Boss 任務；Boss 還是會出現在地底，打倒一次就不再出現。
        /// </summary>
        public static void Migrate()
        {
            int ver = GameState.Flag("qver");
            if (ver >= StoryData.QuestVersion) return;
            GameState.Flags["qver"] = StoryData.QuestVersion;
            if (ver < 8) Endings.Migrate(); // v0.71 結局編號換過
            int old = Index;
            if (old <= 0) return;
            if (ver < 13) Set("mv77", 1); // v0.77 換順序前做過的也算
            // 存檔的任務位置是照哪一版的清單存的（拿掉那一版之後才插入的任務）
            var ids = StoryData.QuestIdsAt(ver);
            int now = old >= ids.Length ? Quests.Length : Array.FindIndex(Quests, q => q.Id == StoryData.MovedTo(ids[old], ver));
            if (now >= 0 && now != old) Set("quest", now);
            if (old < ids.Length && StoryData.MovedTo(ids[old], ver) != ids[old]) Set("qstate", 0); // v0.77 換到別的任務：重新找委託人接
        }

        static int debugNight;
        /// <summary>除錯用：直接接下一個特別夜的任務（依序輪流），晚上開店就能測。</summary>
        public static string DebugNextSpecialNight()
        {
            string[] ids = { "c7_elders", "c8_mask", "c8_dark", "c9_watch", "c4_ferry", "c6_order", "c10_sweet", "c10_rehearse", "c1_shift", "c1_serve", "c1_blackout", "c2_coldnight", "c2_party", "c3_dinner", "c4_secret", "c4_vip", "c5_sweet", "c5_feast", "c6_duel", "c7_fest", "c8_duel", "c9_victor", "c9_relief", "c10_banquet" };
            string id = ids[debugNight++ % ids.Length];
            int i = Array.FindIndex(Quests, x => x.Id == id);
            Set("opening", 1);
            Set("quest", i);
            var nq = Quests[i];
            Set("qb", Base(nq));
            Set("qstate", 1);
            Set("duel_wait", 0);
            return nq.Title;
        }

        /// <summary>除錯用：主線標成全部做完、隱藏結局的條件補齊，停在晚宴的選擇之前。</summary>
        public static void DebugFinale()
        {
            Set("opening", 1);
            Set("quest", Quests.Length);
            Set("qstate", 0);
            Set("finale10", 1);
            Set("ending10_shown", 0);
            Set("ending10", 0);
            foreach (var r in RelicBook.All) Set("relic_" + r.Id, 1);
            for (int i = 0; i < 3; i++) Set("mural_" + i, 1);
            foreach (var d in TownsfolkData.All) if (TownsfolkData.Hearts(d.Id) < 8) TownsfolkData.AddHearts(d.Id, 8 - TownsfolkData.Hearts(d.Id));
        }

        /// <summary>除錯用：直接開始某個任務。</summary>
        public static bool DebugStartQuest(string id)
        {
            int i = Array.FindIndex(Quests, x => x.Id == id);
            if (i < 0) return false;
            Set("opening", 1);
            Set("quest", i);
            Set("qb", Base(Quests[i]));
            Set("qstate", 1);
            return true;
        }

        /// <summary>除錯用：跳到下一章的第一個任務（還沒接）。</summary>
        public static void DebugNextChapter()
        {
            Set("opening", 1);
            int ch = AllDone ? 99 : Chapter;
            int i = Array.FindIndex(Quests, q => q.Chapter > ch);
            if (i < 0) return;
            for (int k = Index; k < i; k++) ChapterScenes.Mark(Quests[k].Chapter);
            Set("quest", i);
            Set("qstate", 0);
        }

        /// <summary>暫停選單／任務列表用的說明。</summary>
        public static string Summary()
        {
            if (GameState.Flag("opening") == 0) return "";
            if (AllDone)
                return Ending == 0 ? "最後的抉擇：去找莉亞指揮官" : "主線已完成（" + StoryData.EndingName(Ending) + "）";
            var q = Current;
            string head = StoryData.ChapterNames[q.Chapter] + "\n";
            if (State == 0) return head + "新任務：去找" + NameOf(GiverOf(q, false)) + "（頭上有「!」）";
            if (State == 2) return head + Ui.Y(q.Title) + "　已完成！去找" + NameOf(GiverOf(q, true)) + "回報";
            return head + Ui.Y(q.Title) + "：" + q.Desc + "（" + ProgressText(q) + "）";
        }
    }
}
