using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.71 四個結局。最終晚宴上選，旗標 ending10：1 會下雨的星球、2 安靜下來的星球、3 火星的菜單、4 空著的位子（隱藏）。
    /// 看過的記在 end_seen_1～4；看完可以「回到晚宴」重選。
    /// 結局之後世界會有一點改變（World）：下雨天、村子的發電機、火星護照、空著的位子。
    /// </summary>
    public static class Endings
    {
        public const int Rain = 1, Quiet = 2, Menu = 3, Seat = 4;
        public const int FriendsNeed = 6, FriendHearts = 6;

        /// <summary>結局之後的世界（還沒看完結局就是 0）。</summary>
        public static int World { get { return GameState.Flag("ending10_shown") > 0 ? Story.Ending : 0; } }
        public static bool Seen(int e) { return GameState.Flag("end_seen_" + e) > 0; }
        public static int SeenCount { get { int n = 0; for (int e = 1; e <= 4; e++) if (Seen(e)) n++; return n; } }

        public static string Name(int e)
        {
            return e == Quiet ? "安靜下來的星球" : e == Menu ? "火星的菜單" : e == Seat ? "空著的位子" : "會下雨的星球";
        }

        public static string Epitaph(int e)
        {
            switch (e)
            {
                case Quiet: return "火星之心睡著了。星球還是又冷又紅，村子的燈，由大家輪流點亮。";
                case Menu: return "火星不屬於哪一家公司。守則第一條：在這裡，沒有人會餓著。";
                case Seat: return "一萬年來第一次，有人幫它盛了一碗。空著的位子，不再空著了。";
                default: return "火星之心醒了。水手谷重新有了河，天上下了一萬年來的第一場雨。";
            }
        }

        // ---------------------------------------------------------------- 隱藏結局的條件

        public static int Friends { get { return TownsfolkData.All.Count(d => TownsfolkData.Hearts(d.Id) >= FriendHearts); } }
        public static bool SeatReady { get { return RelicBook.Count >= RelicBook.All.Length && Mural.Count >= 3 && Friends >= FriendsNeed; } }

        /// <summary>結局畫面最下面那行：看過幾個、隱藏結局還差什麼。</summary>
        public static string Progress()
        {
            var l = new List<string>();
            for (int e = 1; e <= 4; e++) l.Add(Seen(e) ? Ui.Y("◆ " + Name(e)) : e == Seat ? "◇ ？？？" : "◇ " + Name(e));
            string s = "看過的結局 " + SeenCount + "／4　　" + string.Join("　", l.ToArray());
            if (Seen(Seat) || SeatReady) return s;
            return s + "\n<size=15><color=#8a93a8>還有一個結局藏著：遺物 " + RelicBook.Count + "／" + RelicBook.All.Length + "　壁畫 " + Mathf.Min(3, Mural.Count) + "／3　信任 " + FriendHearts + " 以上的居民 " + Friends + "／" + FriendsNeed + "</color></size>";
        }

        // ---------------------------------------------------------------- 台詞

        static Line L(string sp, string t, string shot = null) { return new Line { Speaker = sp, Text = t, Shot = shot }; }
        static Line N(string t, string shot = null) { return new Line { Text = t, Shot = shot }; }

        /// <summary>晚宴：選擇之前（回顧過場也用這一段）。</summary>
        public static readonly Line[] Table =
        {
            N("影子散去了。火星之心不再慌亂，只是跳得很慢，像在等什麼。"),
            N("最後一道菜上桌的時候，沒有人說話。\n地球的代表、晶語族的村民、殖民地的大家，第一次坐在同一張桌子旁。"),
            L("mira", "主廚，心現在停在一半。可以讓它醒來，也可以讓它睡。"),
            L("mira", "它醒了，火星會變暖，天上會下雨。可是地底會慢慢淹水。"),
            L("elder", "它睡了，我們的村子就能留下來。可是它再也不會發光了。"),
            L("deleg", "還有一件事。地球公司希望由他們接管火星。今天晚上，我要帶一個答案回去。"),
            L("lia", "……主廚。這張桌子是你擺的。由你先說。"),
        };

        public static Line[] Finale()
        {
            var l = Table.Select((x, i) => i == 0 ? new Line { Speaker = x.Speaker, Text = x.Text, Shot = "end_table|glow" } : x).ToList();
            var ch = new List<string> { "讓它醒來。火星應該有一條河", "讓它好好睡。燈，我們來點", "火星不賣。這裡我們自己作主" };
            if (SeatReady) ch.Add("先別決定。我們還沒有問過它");
            l.Add(new Line { Speaker = "you", Text = "（要怎麼做？）", Choices = ch.ToArray(), ChoiceFlag = "ending10" });
            return l.ToArray();
        }

        static readonly Line[] RainLines =
        {
            L("you", "讓它醒來吧。"),
            N("你們把最後一盞古燈拿到地心，放在它的旁邊。\n它亮了起來，一次比一次亮。", "end_core|wake"),
            N("第一個月，什麼都沒有發生。\n第二個月，北極的冰開始滴水。"),
            L("elder", "水會先淹到神殿，再淹到村子。……走吧。上面有我們的舊家。"),
            N("搬家那天，露露背著整座攤子，咕嚕背著露露。"),
            N("第一百零七天的傍晚，有東西打在餐館的屋頂上。\n一下。兩下。然後就數不清了。", "end_rain|rain"),
            L("town_kid", "下雨了！！水從天上掉下來了！！"),
            L("kettle", "嗶？！屋頂漏水！屋頂漏水！……啊。這是雨。小鍋的資料庫裡有。小鍋不知道，原來是這種聲音。"),
            L("town_farmer", "……溫室的天窗，可以打開了。"),
            N("沒有人有雨傘。大家就站在餐館門口，一直淋到天黑。"),
            L("elder", "今天下雨。"),
            N("長老說完，笑了。\n一萬年來，日記的第一行終於又可以這樣寫。"),
            N("一年後，水手谷有了河。\n村子變成了一座地底的湖。從密道口往下看，還看得到屋頂在發光。", "end_river|shine"),
            N(Ui.Y("結局　會下雨的星球")),
        };

        static readonly Line[] QuietLines =
        {
            L("you", "讓它好好睡吧。"),
            N("米拉把四個聽診器的聲音，慢慢調低。像在哄一個孩子睡覺。", "end_core|sleep"),
            L("mira", "7.3 秒。……8 秒。……10 秒。"),
            L("mira", "它睡著了。"),
            N("布洛克把耳朵貼在岩壁上，貼了很久。"),
            L("town_miner", "……很安靜。"),
            N("村子的光井，一口一口暗了下去。這一次，沒有人害怕。", "end_village|lamps"),
            L("town_officer", "排班表做好了。每天晚上六個人，搖發電機，一個小時。"),
            L("town_mechanic", "發電機我改過了，小孩子也搖得動。"),
            L("town_kid", "今天輪到我！昨天也是我！明天我也要！"),
            L("elder", "以前，是它照顧我們。……現在，換我們照顧它了。"),
            N("火星還是又冷又紅。沒有河，也沒有雨。\n有一天打烊以後，小鍋一個人待在窗邊。", "end_window|stars"),
            L("kettle", "嗶。主廚，小鍋有點不習慣。太安靜了。"),
            N("它按下了先驅者七號的播放鍵。"),
            N("咚。", "end_window|stars,beat"),
            N("…………"),
            N("咚。", "end_window|stars,beat"),
            L("kettle", "晚安。"),
            N(Ui.Y("結局　安靜下來的星球")),
        };

        static readonly Line[] MenuLines =
        {
            L("you", "火星不賣。"),
            N("桌子上安靜了一下。然後，鍋巴第一個把湯匙舉了起來。"),
            L("town_chef", "哼！這句話，我本來要說的！"),
            N("一支，兩支。最後，整間店的湯匙都舉在半空中。"),
            L("deleg", "我明白了。公司會停掉所有補給。從明天開始，什麼都要你們自己來。"),
            L("lia", "我們一直都是自己來的。"),
            N("第二天早上，殖民地在廣場投票。晶語族也有票。\n咕嚕投了兩次，被韓副官抓到。", "end_vote|confetti"),
            L("town_officer", "守則我重寫了。以前的第一條，是「不准在氣閘口奔跑」。"),
            L("town_officer", "現在的第一條是：「在這裡，沒有人會餓著。」"),
            N("補給船真的沒有再來。那一年，大家吃了很多馬鈴薯。"),
            L("victor", "我的船可以借你們。先說好，是借。……晚餐算我一份。"),
            N("第一批火星護照印好了。封面是小豆畫的。\n編號 0001 的那一本，放在餐館的吧台上。", "end_passport|shine"),
            L("lia", "拿好，主廚。職業那一欄，大家討論了五秒鐘。"),
            N(Ui.Y("結局　火星的菜單")),
        };

        static readonly Line[] SeatLines =
        {
            L("you", "先別決定。我們還沒有問過它。"),
            L("mira", "問它？……問誰？"),
            N("你把那支一萬年的湯匙放在桌上。旁邊，是碗底刻著「分」的石碗。"),
            L("elder", "晶語族的每一碗，都是盛給別人的。……離開地表那天，全族一起吃了最後一頓飯。"),
            L("elder", "那一頓，沒有人幫它盛。"),
            N("你把最後一道菜裝進保溫鍋。小鍋拿碗，布洛克扛桌子。\n所有人一起，往地心走。", "end_core|pulse"),
            N("越往下，心跳越快。\n那些散掉的影子跟在隊伍後面，沒有撲過來。"),
            L("town_kid", "它們在排隊耶。"),
            N("你們在它旁邊擺好了桌子。多出來的那一副碗筷，放在離它最近的位子。", "end_feast|pulse"),
            L("kettle", "歡、歡迎光臨！一位嗎？這邊請！"),
            N("你盛了第一碗，放在空著的位子前面。"),
            N("影子一個一個坐了下來，變成了光。", "end_feast|pulse,feast"),
            L("mira", "7.3 秒……它不是在求救。它是在數，還要多久才開飯。"),
            N("那天之後，火星一天比一天暖了一點點。\n不快。剛好跟得上大家搬家的速度。"),
            L("elder", "它說，不急。它現在，不餓了。"),
            N("遺物裡有一個空的搖籃，上面刻著很多名字，一代傳一代。\n最後一個名字的旁邊，一直空著。", "end_cradle|shine"),
            N("長老拿起刻刀，刻了很久。"),
            L("elder", "主廚。「主」這個字，怎麼寫？"),
            N("……", "end_cradle|shine,name"),
            N(Ui.Y("結局　空著的位子")),
        };

        static Line[] LinesOf(int e) { return e == Quiet ? QuietLines : e == Menu ? MenuLines : e == Seat ? SeatLines : RainLines; }

        static string YearLater(int e)
        {
            switch (e)
            {
                case Quiet: return "一年後的火星餐館。\n先驅者七號，還擺在靠窗的位子上。";
                case Menu: return "一年後的火星餐館。\n門口多了一面旗子，是小豆設計的。";
                case Seat: return "一年後的火星餐館。\n靠窗的那個位子，每天晚上都擺著一副碗筷。";
                default: return "一年後的火星餐館。\n門口多了一個傘架。";
            }
        }

        /// <summary>選完之後播的：結局 → 第十章完 → 一年後 → 小鍋的收尾。</summary>
        public static List<Line> Lines()
        {
            int e = Mathf.Clamp(Story.Ending, 1, 4);
            var list = new List<Line>(LinesOf(e));
            list.Add(Cinematic.ChapterEnd(10));
            GameState.Flags["cs_c10_end"] = 1;
            var ep = ChapterScenes.Epilogue();
            ep[0] = N(YearLater(e), e == Rain ? "end_year_rain|rain" : e == Menu ? "end_year_menu|shine" : "end_year|shine");
            list.AddRange(ep);
            list.AddRange(StoryData.AfterEnding);
            return list;
        }

        // ---------------------------------------------------------------- 播放

        /// <summary>晚宴 → 選擇 → 結局 → 結局畫面。</summary>
        public static void Play(Action onDone)
        {
            Sfx.Music("village");
            DialogueBox.Play(Finale(), () =>
            {
                var end = Lines();
                GameState.Flags["ending10_shown"] = 1;
                GameState.Flags["end_seen_" + Mathf.Clamp(Story.Ending, 1, 4)] = 1;
                DialogueBox.Play(end.ToArray(), () => EndingScreen.Show(onDone));
            });
        }

        /// <summary>舊存檔（v0.70 以前）：1 公開、2 守密、3 回到地表 → 3 火星的菜單、2 安靜、1 會下雨。</summary>
        public static void Migrate()
        {
            int e = GameState.Flag("ending10");
            if (e == 0) return;
            e = e == 1 ? Menu : e == 3 ? Rain : Quiet;
            GameState.Flags["ending10"] = e;
            if (GameState.Flag("ending10_shown") > 0) GameState.Flags["end_seen_" + e] = 1;
        }
    }
}
