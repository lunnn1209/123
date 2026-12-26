using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.78 主線補到 40 小時：後來加的地表任務都寫在這張表，不用再每個任務各寫一種 FieldSpot。
    /// Game＝走過去按 E 之後要做什麼：talk 直接看、timing 對準、wire 接線、photo 拍照、seat 排座位。
    /// Stage＝同一個地方做好幾輪；Doors＝放在哪些建築門口（沒寫就在 Areas 裡隨機挑）。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class FieldScript
    {
        public string Quest, Key, Map, Hint, Game = "talk", Sprite, Ok, Panel, PanelTip, Cheer;
        public string[] Prompts, Sprites, Doors;
        public int Count, Rounds = 3, First; // First＝小遊戲從第幾題開始
        public float Speed = 0.9f, Gap = 9f;
        public bool Stage, Keep, ByPlace;    // Keep＝處理完留在原地（換成 Ok 的圖）；ByPlace＝台詞跟著地點，不是跟著順序
        public Rect[] Areas = { FieldTasks.Inside };
        public Line[][] Says;
        FieldTasks.Def def;

        static Line L(string sp, string text) { return new Line { Speaker = sp, Text = text }; }
        static Line N(string text) { return new Line { Speaker = null, Text = text }; }
        static Line[] S(params Line[] l) { return l; }

        public static readonly FieldScript[] All =
        {
            // ---------------------------------------------------------------- 第 1 章
            new FieldScript
            {
                Quest = "c1_wall", Key = "wall", Count = 4, Game = "timing", Map = "漏氣的洞", Cheer = "補好了！", Sprite = "Objects/wall_hole", Ok = "Objects/wall_patch", Keep = true,
                Doors = new[] { "House_home", "House_diner", "House_farm", "House_supply" }, Prompts = new[] { "補牆壁的洞" },
                Panel = "會吹口哨的牆", PanelTip = "補片要壓在洞的正中間，才不會漏氣。", Rounds = 3, Speed = 0.8f, ByPlace = true,
                Hint = "照地圖上的標記，到四棟建築的門口找漏氣的洞，按 " + Ui.Key("E") + " 補起來",
                Says = new[]
                {
                    S(L("kettle", "著陸艙的洞，是「嗶」的音。……是小鍋的音耶。可以留一點點嗎？"), N("你搖搖頭。小鍋把那個音錄起來，才讓你補。")),
                    S(L("kettle", "餐館的洞在廚房後面！難怪昨天的湯，表面一直有波浪！")),
                    S(N("溫室的洞只有一根手指大。洞的旁邊，有一片葉子伸過去，剛好貼在上面。"), L("kettle", "……它在幫忙堵耶。小鍋要給它多澆一點水。")),
                    S(N("洞從補給站的外牆，一直穿到裡面的貨架。架上的罐頭，被打中了一罐。"), L("kettle", "是鳳梨罐頭！小鍋宣布，這一罐今天一定要吃掉！")),
                },
            },
            // ---------------------------------------------------------------- 第 6 章
            new FieldScript
            {
                Quest = "c6_wrench", Key = "wrench", Count = 5, Map = "芮塔的扳手", Sprite = "Objects/wrench_spot", Gap = 8f, Prompts = new[] { "撿起扳手" },
                Hint = "照地圖上的標記，在殖民地裡找 5 支扳手，按 " + Ui.Key("E") + " 撿起來",
                Says = new[]
                {
                    S(N("扳手下面壓著一張紙條：「借放一下。阿德」。日期是上個月。")),
                    S(N("這一支被拿來撐窗戶。紙條寫著：「借放一下，真的。阿德」。")),
                    S(N("這一支插在花盆裡。旁邊的番茄，靠著它長得很直。"), N("沒有紙條。花盆上貼著一張笑臉。")),
                    S(N("這一支上面綁了一條彩帶。"), L("town_kid", "那是我們的火箭！……阿德哥哥說可以的！")),
                    S(N("最後一支，用布包得好好的，藏在工具箱的最底層。"), N("布上寫著：「芮塔的生日。還沒刻完，不要偷看。」"), N("扳手的握柄上，刻了一半的字：「給全火星最」。")),
                },
            },
            // ---------------------------------------------------------------- 第 7 章
            new FieldScript
            {
                Quest = "c7_chairs", Key = "chairs", Count = 6, Map = "可以借的椅子", Gap = 8f, Prompts = new[] { "借這張椅子" }, Sprites = new[] { "Objects/chair", "Objects/stool" },
                Hint = "照地圖上的標記，在殖民地裡借 6 張椅子，按 " + Ui.Key("E") + " 搬走",
                Says = new[]
                {
                    S(N("椅背上刻著「3 號床」。是第一批移民從船上拆下來的。")),
                    S(L("town_miner", "……這張。我每天坐著等交班。借你們。要還。")),
                    S(N("椅子上放著一本數學課本。你把課本拿起來，裡面掉出一張咕嚕的畫像。")),
                    S(L("town_officer", "這張是公司的財產。……不過守則說，財產要「有效利用」。請用。")),
                    S(N("這張椅子有一隻腳比較短。下面墊著一張摺起來的紙。"), N("攤開來，是維克多那份收購合約。")),
                    S(L("town_traveler", "我的椅子？拿去吧。旅行的人，本來就不需要椅子。"), L("town_traveler", "……用完放回來。同一個位子。")),
                },
            },
            // ---------------------------------------------------------------- 第 8 章
            new FieldScript
            {
                Quest = "c8_fuse", Key = "fuse", Count = 3, Game = "wire", First = 10, Map = "被剪斷的線", Cheer = "通電了！", Sprite = "Objects/cut_box", Ok = "Objects/cable_box", Keep = true, Gap = 9f, Prompts = new[] { "打開接線箱" },
                Hint = "照地圖上的標記，找到 3 個被剪斷的接線箱，按 " + Ui.Key("E") + " 重新接線",
                Says = new[]
                {
                    S(L("ade", "（無線電）喂喂，聽得到嗎？我沒有在工作喔。我只是剛好在自言自語。"), L("ade", "（無線電）……如果有人在接線的話，紅色的要先接。只是如果。")),
                    S(L("ade", "（無線電）切口很平？平的，就不是用剪刀，是用雷射。"), L("ade", "（無線電）我的雷射筆上個月就壞了。芮塔知道。她罵了我三天。")),
                    S(N("三個箱子都亮了。餐館那邊，傳來小鍋的歡呼聲。"), L("ade", "（無線電）……謝謝。我從宿舍的窗戶看得到。招牌亮了。")),
                },
            },
            // ---------------------------------------------------------------- 第 9 章
            new FieldScript
            {
                Quest = "c9_dig", Key = "dig", Count = 4, Game = "timing", Map = "被埋住的門", Cheer = "挖開了！", Sprite = "Objects/sand_pile",
                Doors = new[] { "House_farm", "House_lab", "House_workshop", "Dorm_2" }, Prompts = new[] { "把沙子挖開" },
                Panel = "被埋住的門", PanelTip = "看準風停的那一下再下鏟，不然沙子又會滑下來。", Rounds = 4, Speed = 1.0f, ByPlace = true,
                Hint = "照地圖上的標記，把 4 扇被沙子埋住的門挖開；風是一陣一陣的，吹起來會把人推走",
                Says = new[]
                {
                    S(L("town_farmer", "啊，有光！……我不怕喔。我在跟菜苗講故事。講到第九個了。")),
                    S(L("mira", "咦？門被埋住了？……我沒有發現。現在是星期幾？")),
                    S(L("ade", "你看！我就說會有人來挖！"), L("town_mechanic", "……我沒有說不會。我是說你不要一直敲門，很吵。")),
                    S(N("最後一扇門後面，坐著七個人。他們把毯子讓給了離門最近的那一個。"), L("town_miner", "……七個。都在。"), N("布洛克又數了一次。然後，他靠著門框坐了下來，很久沒有說話。")),
                },
            },
            // ---------------------------------------------------------------- 第 10 章
            new FieldScript
            {
                Quest = "c10_seat", Key = "seatplan", Count = 3, Game = "seat", First = 3, Stage = true, Map = "晚宴的座位", Sprite = "Objects/book_table", Doors = new[] { "*front" }, Prompts = new[] { "排晚宴的座位" },
                Hint = "到餐館門口的桌子按 " + Ui.Key("E") + "，照每個人的話，把 3 桌的座位排好",
                Says = new[]
                {
                    S(L("kettle", "第一桌好了！團長、廚師、長老、小豆！嗶……這一桌，會聊什麼呢？"), L("kettle", "小鍋猜，會聊湯。")),
                    S(L("kettle", "第二桌也好了！葛雷旁邊坐了鍋巴。……主廚，盤子要多準備幾個嗎？")),
                    S(L("kettle", "第三桌好了！全部都是每天來的人！小鍋不用看名牌也知道！"), N("小鍋把一張空椅子，放在最靠近廚房的地方。"), L("kettle", "這張是主廚的。每次晚宴，主廚都站著。這次，至少要坐五分鐘。")),
                },
            },
            new FieldScript
            {
                Quest = "c10_photo", Key = "groupshot", Count = 3, Game = "photo", First = 4, Map = "拍照的地方", Sprite = "Objects/photo_mark", Doors = new[] { "House_workshop", "House_farm", "*wide" }, Prompts = new[] { "拍照" }, ByPlace = true,
                Hint = "照地圖上的標記，到工作坊、溫室和餐館門口，按 " + Ui.Key("E") + " 拍照",
                Says = new[]
                {
                    S(L("ade", "拍好了？我有笑嗎？"), L("town_mechanic", "你什麼時候沒在笑。"), N("照片裡，芮塔也在笑。她自己不知道。")),
                    S(L("town_farmer", "那個……可以把這株番茄也拍進去嗎？它是第一株。"), N("小豆蹲在番茄旁邊，比了一個勝利的手勢。番茄看起來，也很得意。")),
                    S(N("所有人都擠到餐館門口。晶語族站在左邊，礦工站在右邊，後來就分不出來了。"), L("deleg", "主廚，你怎麼站在相機後面？"), N("蘇團長把相機拿走，把你推進人群裡。"), L("kettle", "嗶！小鍋來數！三、二、一——")),
                },
            },
        };

        public static FieldScript Get(string key) { foreach (var s in All) if (s.Key == key) return s; return null; }
        public static FieldScript Now { get { return Story.AllDone || Story.State != 1 ? null : Get(Story.Current.Key); } }
        public static FieldTasks.Def DefOf(QuestDef q)
        {
            var s = All.FirstOrDefault(x => x.Quest == q.Id);
            if (s == null) return null;
            return s.def ?? (s.def = new FieldTasks.Def { Quest = s.Quest, Key = s.Key, Count = s.Count, Areas = s.Areas });
        }
        public static string PromptOf(int i) { var s = Now; return s == null ? "" : s.Prompts[i % s.Prompts.Length]; }
    }

    public partial class WorldPhase
    {
        readonly List<GameObject> scriptLeft = new List<GameObject>(); // 處理完留在原地的東西

        List<Vector2> PlaceScript(FieldTasks.Def d, int seed)
        {
            var s = FieldScript.Get(d.Key);
            if (s == null) return null;
            if (s.Doors == null) return PickSpots(d.Count, seed, s.Gap, s.Areas);
            var l = new List<Vector2>();
            for (int i = 0; i < d.Count; i++)
            {
                string at = s.Doors[i % s.Doors.Length];
                l.Add(at == "*front" ? NearestReach(DinerFront + new Vector2(-0.3f, -1.9f)) : at == "*wide" ? NearestReach(DinerFront + new Vector2(-2f, -3f))
                    : s.Key == "wall" ? WallSpot(at, i)
                    : NearestReach(DoorSpot(at, i) + (s.Key == "dig" ? new Vector2(0, 0.4f) : s.Game == "photo" ? new Vector2(0, -1.4f) : Vector2.zero))); // 沙堆擋在門口
            }
            return l;
        }

        bool AddScriptSpot(string key, int i, Vector2 at)
        {
            var s = FieldScript.Get(key);
            if (s == null) return false;
            var f = AddSpot(FieldSpot.Kind.Script, i, at, s.Sprites != null ? s.Sprites[i % s.Sprites.Length] : s.Sprite);
            if (s.Stage) f.gameObject.SetActive(i == ScriptStage(s));
            return true;
        }

        static int ScriptStage(FieldScript s) { for (int i = 0; i < s.Count; i++) if (!FieldTasks.IsDone(s.Key, i)) return i; return s.Count; }

        void EndScript()
        {
            foreach (var g in scriptLeft) if (g != null) Destroy(g);
            scriptLeft.Clear();
        }

        void UseScript(FieldSpot f)
        {
            var s = FieldScript.Now;
            if (s == null) return;
            int i = f.index;
            System.Action done = () => ScriptDone(s, f);
            switch (s.Game)
            {
                case "timing": TimingPanel.Open(transform, s.Panel, s.PanelTip, s.Rounds, s.Speed + i * 0.08f, gold => { if (gold >= s.Rounds) GameState.Reputation += 1; done(); }); break;
                case "wire": PipePanel.Open(transform, s.First + i, done); break;
                case "photo": PhotoPanel.Open(transform, s.First + i, done); break;
                case "seat": SeatPanel.Open(transform, s.First + i, done); break;
                default: Sfx.Play("pickup", 0.8f); done(); break;
            }
        }

        void ScriptDone(FieldScript s, FieldSpot f)
        {
            Vector2 at = f.transform.position;
            if (s.Cheer != null) Float(at, s.Cheer, Ui.Cyan);
            if (s.Keep)
            {
                f.GetComponent<SpriteRenderer>().sprite = WorldArt.Get(s.Ok);
                scriptLeft.Add(f.gameObject);
            }
            int n = s.ByPlace ? f.index : Nth(s.Key, s.Count);
            DoneV73(f, s.Key, !s.Keep, s.Says[Mathf.Clamp(n, 0, s.Says.Length - 1)]);
            if (!s.Stage) return;
            int next = ScriptStage(s);
            foreach (var x in field) if (x != null && x.kind == FieldSpot.Kind.Script && !x.done) x.gameObject.SetActive(x.index == next);
            RefreshInteractables();
        }

        /// <summary>畫面上方：最近的一個在哪裡、還有幾個。</summary>
        string TextScript()
        {
            var s = FieldScript.Now;
            var near = s == null ? null : NearestSpot(FieldSpot.Kind.Script);
            if (near == null) return "";
            int left = s.Count - Story.Progress(Story.Current);
            return s.Map + "　" + Direction(near.transform.position) + (left > 1 ? "　還有 " + left + (s.Stage ? " 桌" : " 個") : "");
        }
    }

    /// <summary>v0.78 要一個一個找居民說話的任務（跟「大家怎麼想」同一套，見 Voices）。</summary>
    public static class MoreTalk
    {
        /// <summary>第 8 章「八個名字」：替阿德連署。</summary>
        static readonly Dictionary<string, string> Petition = new Dictionary<string, string>
        {
            { "farmer", "我……我的字很小，這樣看得到嗎？我再寫一次大的。溫室的燈，是阿德修的。他修了三次，都沒有收錢。" },
            { "miner", "……筆。給我。" },
            { "bot", "叮咚！叮咚沒有手！叮咚用輪子蓋章！啪！……啊，蓋到桌子了！" },
            { "chef", "他每次來都說我的炒飯太油，然後吃三盤。這種人會去破壞補給？寫！我寫兩次！" },
            { "scientist", "我用三種顏色簽！這樣就不會有人說是假的！……咦，這樣更像假的嗎？" },
            { "traveler", "我的名字，在很多星球都寫過。通常是寫在帳單上。這次，不一樣。" },
            { "officer", "我不能簽。守則第九條。\n……不過，我剛剛把筆掉在你的紙上，掉了三次。看起來有點像我的名字。" },
            { "mechanic", "我早就簽了。最上面那一個。……看什麼看，我只是剛好排第一個。" },
            { "alien", "咕嚕也可以簽嗎？咕嚕不是殖民地的人耶。……可以？那咕嚕要簽最漂亮的字！會發光的那種！" },
            { "kid", "我會寫我的名字！老師說我的「豆」少一橫，可是阿德哥哥說，少一橫比較輕，可以飛。" },
        };
        /// <summary>第 10 章「一人帶一樣」：晚宴的桌子，由大家一起擺滿。</summary>
        static readonly Dictionary<string, string> Bring = new Dictionary<string, string>
        {
            { "farmer", "這個，是第一季的種子曬的茶。我一直捨不得喝。……今天，可以打開了。" },
            { "miner", "……馬鈴薯。最大的。我挑了一個早上。" },
            { "bot", "叮咚！叮咚帶了螺絲！最亮的一顆！知道！不可以放進鍋子裡！放在桌子上，當裝飾！" },
            { "chef", "我的獨門辣油。拿去。配方？配方寫在瓶子底下。……反正你遲早會問。" },
            { "scientist", "我帶了十二種蘑菇！其中十一種可以吃！我有貼標籤！……等一下，標籤掉了一張，我馬上查！" },
            { "traveler", "一小包鹽。水之星的。我帶著它走了七顆星球，一直沒有遇到值得撒的菜。" },
            { "officer", "這是公司發的咖啡，一人一年一包。我存了三年。……請不要登記。" },
            { "mechanic", "鍋鏟。我焊的。握起來順不順手？不順手我再磨。……順手就好。" },
            { "alien", "咕嚕帶了奶奶的碗！奶奶的奶奶用過的！有一個缺口，喝湯的時候，要從另外一邊喝喔！" },
            { "kid", "我帶了糖果！本來有五顆。……走過來的路上，剩兩顆了。" },
        };
        public static Dictionary<string, string> Get(string key) { return key == "petition" ? Petition : key == "bring" ? Bring : null; }
    }
}
