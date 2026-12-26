using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.69 地表任務：第 1、2 章主線和隨機事件要在地圖上找、修、帶回來的東西，全部走這一套。
    /// - 位置用同一個種子抽，讀檔或隔天都在同一個地方；只放在「從著陸艙走得到」的格子上，不會卡關。
    /// - 主線任務做到一半的進度記在 Flags["ft_&lt;key&gt;_&lt;n&gt;"]，隨機事件的記在 Flags["ev_&lt;key&gt;_&lt;n&gt;"] = 當天。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class FieldTasks
    {
        public class Def
        {
            public string Quest, Key;
            public int Count;
            public Rect[] Areas;
        }

        public static readonly Rect Wild = new Rect(3, 25, 19, 35), South = new Rect(3, 3, 46, 15), Inside = new Rect(26, 25, 50, 36), Plaza = new Rect(34, 28, 30, 24);

        /// <summary>主線任務 → 地圖上要放什麼。</summary>
        public static readonly Def[] All =
        {
            new Def { Quest = "c1_signal", Key = "probe", Count = 4, Areas = new[] { Wild, South } },
            new Def { Quest = "c1_panels", Key = "panel", Count = 4, Areas = new[] { Inside } },
            new Def { Quest = "c2_lost", Key = "escort", Count = 3, Areas = new[] { Wild, South } },
            new Def { Quest = "c2_race", Key = "race", Count = 1, Areas = new[] { Plaza } },
            // v0.74 第 2 章加長（cover 放在溫室農場裡，見 FieldTasks5）
            new Def { Quest = "c2_flag", Key = "sign", Count = 5, Areas = new[] { Wild, South } },
            new Def { Quest = "c2_leak", Key = "leakfix", Count = 4, Areas = new[] { Inside } },
            new Def { Quest = "c2_pipe", Key = "pipe2", Count = 3, Areas = new[] { Inside } },
            new Def { Quest = "c2_heater", Key = "heater", Count = 4, Areas = new[] { Inside } },
            new Def { Quest = "c2_cover", Key = "cover", Count = 6, Areas = new[] { Inside } },
            new Def { Quest = "c2_deliver", Key = "deliver2", Count = 5, Areas = new[] { Inside } },
            new Def { Quest = "c2_letter", Key = "letter", Count = 5, Areas = new[] { Inside } },
            // v0.75 第 1 章加長（FieldTasks6）
            new Def { Quest = "c1_dishes", Key = "wash", Count = 3, Areas = new[] { Plaza } },
            new Def { Quest = "c1_crates", Key = "crate", Count = 8, Areas = new[] { Inside } },
            new Def { Quest = "c1_flower", Key = "flower", Count = 1, Areas = new[] { Plaza } },
            new Def { Quest = "c1_seats", Key = "seats", Count = 3, Areas = new[] { Plaza } },
            new Def { Quest = "c1_beep", Key = "beep", Count = 3, Areas = new[] { Plaza } },
            new Def { Quest = "c1_sunrise", Key = "sunrise", Count = 1, Areas = new[] { South } },
            new Def { Quest = "c1_antenna", Key = "antenna", Count = 3, Areas = new[] { Plaza } },
            new Def { Quest = "c1_pad", Key = "pad", Count = 5, Areas = new[] { South } },
            // v0.70
            new Def { Quest = "c6_test", Key = "rally", Count = 1, Areas = new[] { new Rect(28, 12, 16, 8), South } },
            new Def { Quest = "c7_tour", Key = "tour", Count = 4, Areas = new[] { Plaza } },
            new Def { Quest = "c8_clues", Key = "clue", Count = 5, Areas = new[] { Inside } },
            new Def { Quest = "c8_spy", Key = "spy", Count = 3, Areas = new[] { Inside } },
            // v0.71
            new Def { Quest = "c9_lamps", Key = "stormlamp", Count = 6, Areas = new[] { Inside } },
            new Def { Quest = "c9_convoy", Key = "convoy", Count = 6, Areas = new[] { South } },
            new Def { Quest = "c10_guide", Key = "guide", Count = 4, Areas = new[] { Plaza } },
            // v0.73 第 3～5 章
            new Def { Quest = "c3_pipes", Key = "pipe", Count = 3, Areas = new[] { Inside } },
            new Def { Quest = "c3_scope", Key = "scope", Count = 3, Areas = new[] { Plaza } },
            new Def { Quest = "c3_quake", Key = "quake", Count = 4, Areas = new[] { Wild, South } },
            new Def { Quest = "c3_trail", Key = "print", Count = 8, Areas = new[] { Wild } },
            new Def { Quest = "c4_stock", Key = "pot", Count = 3, Areas = new[] { Plaza } },
            new Def { Quest = "c4_memory", Key = "taste", Count = 3, Areas = new[] { Plaza } },
            new Def { Quest = "c4_deliver", Key = "deliver", Count = 5, Areas = new[] { Inside } },
            new Def { Quest = "c4_photo", Key = "shot", Count = 4, Areas = new[] { Plaza } },
            new Def { Quest = "c4_cable", Key = "cable", Count = 4, Areas = new[] { Inside } },
            new Def { Quest = "c5_hide", Key = "hide", Count = 5, Areas = new[] { Inside } },
            new Def { Quest = "c5_sneak", Key = "sneak", Count = 4, Areas = new[] { Plaza } },
            new Def { Quest = "c5_map", Key = "jigsaw", Count = 3, Areas = new[] { Plaza } },
        };

        public static Def ForQuest(QuestDef q) { return q == null ? null : All.FirstOrDefault(d => d.Quest == q.Id) ?? FieldScript.DefOf(q); }
        /// <summary>現在進行中的地表任務（沒有就 null）。</summary>
        public static Def Current { get { return Story.AllDone || Story.State != 1 || GameState.Flag("opening") == 0 ? null : ForQuest(Story.Current); } }

        public static bool IsDone(string key, int i) { return GameState.Flag("ft_" + key + "_" + i) > 0; }
        public static void MarkDone(string key, int i) { GameState.Flags["ft_" + key + "_" + i] = 1; }

        // ---------------------------------------------------------------- 當天的事件物件
        public static bool EventDone(string key, int i) { return GameState.Flag("ev_" + key + "_" + i) == GameState.Day; }
        public static void MarkEvent(string key, int i) { GameState.Flags["ev_" + key + "_" + i] = GameState.Day; }
        public static int EventCount(string key, int n) { int c = 0; for (int i = 0; i < n; i++) if (EventDone(key, i)) c++; return c; }

        public const int Leaks = 4, Gears = 3;
        public static bool LeaksFixed { get { return EventCount("leak", Leaks) >= Leaks; } }
        public static bool KettleFixed { get { return EventCount("gear", Gears) >= Gears; } }

        /// <summary>任務框「下一步」。</summary>
        public static string Hint(QuestDef q)
        {
            switch (q.Id)
            {
                case "c1_signal": return "在西門外荒地和南邊沙地走走看：越靠近零件，畫面上方的訊號格數越多" + (ShowProbes ? "。小鍋算出位置了，" + Ui.Key("M") + " 地圖有標" : "");
                case "c1_panels": return "太陽能板的位置標在 " + Ui.Key("M") + " 地圖上，走過去按 " + Ui.Key("E") + " 清沙子、接線路";
                case "c2_lost": return "從西門出去，照畫面上方的呼救聲方向找人，找到按 " + Ui.Key("E") + "，再帶他們走回餐館門口";
                case "c2_race": return "到廣場的起點（" + Ui.Key("M") + " 地圖有標）按 " + Ui.Key("E") + " 開跑，照順序碰 " + RaceFlags + " 面旗子";
                // v0.75
                case "c1_dishes": return "到餐館門口的洗碗沙盆（" + Ui.Key("M") + " 地圖有標）按 " + Ui.Key("E") + "，按住滑鼠把髒的地方磨掉";
                case "c1_crates": return "走到行李箱旁邊按 " + Ui.Key("E") + " 搬起來，可以疊著搬（最多 4 箱），送到餐館門口";
                case "c1_flower": return "三個地方選一個（" + Ui.Key("M") + " 地圖有標），走過去按 " + Ui.Key("E") + " 種下去";
                case "c1_seats": return "到餐館門口的訂位表（" + Ui.Key("M") + " 地圖有標）按 " + Ui.Key("E") + "，照大家說的話排座位";
                case "c1_beep": return "到著陸艙旁邊的檢查器（" + Ui.Key("M") + " 地圖有標）按 " + Ui.Key("E") + "，照閃燈的順序按";
                case "c1_sunrise": return "跟小鍋一起出南門，到沙地上看日出的石頭（" + Ui.Key("M") + " 地圖有標）按 " + Ui.Key("E");
                case "c1_antenna": return "到大天線旁邊（" + Ui.Key("M") + " 地圖有標）按 " + Ui.Key("E") + "，讓圓圈一直追著訊號";
                case "c1_pad": return "出南門到沙地上的白圈（" + Ui.Key("M") + " 地圖有標），對著石頭一直走，把石頭推到白線外面";
                // v0.74
                case "c2_flag": return "到圍牆外的荒地和沙地（" + Ui.Key("M") + " 地圖有標）按 " + Ui.Key("E") + " 把路標旗插好";
                case "c2_leak": return "漏水的地方標在 " + Ui.Key("M") + " 地圖上，走過去按 " + Ui.Key("E") + "，把接頭鎖緊";
                case "c2_pipe": return "水管的位置標在 " + Ui.Key("M") + " 地圖上，走過去按 " + Ui.Key("E") + "，把管子轉到通";
                case "c2_heater": return "暖爐的位置標在 " + Ui.Key("M") + " 地圖上，走過去按 " + Ui.Key("E") + " 修理";
                case "c2_cover": return "出東門到溫室農場，照畫面上方的方向找趴下來的菜苗，按 " + Ui.Key("E") + " 蓋上保溫布";
                case "c2_deliver": return "先到餐館門口拿便當，再照畫面上方的方向趁熱送過去；叮咚會跟在後面。涼掉了就回餐館換";
                case "c2_letter": return "寫好信的移民標在 " + Ui.Key("M") + " 地圖上，走過去按 " + Ui.Key("E") + " 收信";
                case "c6_test": return "到南門外的起點（" + Ui.Key("M") + " 地圖有標）按 " + Ui.Key("E") + " 上車，照順序碰 " + RallyFlags + " 面旗子";
                case "c7_tour": return "照 " + Ui.Key("M") + " 地圖上的星號走：先到咕嚕的密道接人，再帶他們去溫室農場、學校、餐館，每一站按 " + Ui.Key("E");
                case "c8_clues": return "在殖民地裡找 5 個可疑的地方（" + Ui.Key("M") + " 地圖有標），走過去按 " + Ui.Key("E");
                case "c8_spy": return "偷拍無人機在殖民地上空飛（" + Ui.Key("M") + " 地圖有標）。追著它跑一小段，它停下來對焦時按 " + Ui.Key("E");
                case "c9_lamps": return "走到防風燈旁邊（" + Ui.Key("M") + " 地圖有標）按住 " + Ui.Key("E") + " 點火；起風時火會熄，等風停再點";
                case "c9_convoy": return "到南門外的探勘車（" + Ui.Key("M") + " 地圖有標）按 " + Ui.Key("E") + " 上車，靠近求救燈就會有人上車，坐滿 2 個就載回起點";
                // v0.73
                case "c3_pipes": return "水管的位置標在 " + Ui.Key("M") + " 地圖上，走過去按 " + Ui.Key("E") + "，把管子轉到通";
                case "c3_scope": return "到生物實驗室門口的顯微鏡（" + Ui.Key("M") + " 地圖有標）按 " + Ui.Key("E") + "，找出節奏不一樣的微生物";
                case "c3_quake": return "到外面的荒地和沙地（" + Ui.Key("M") + " 地圖有標）按 " + Ui.Key("E") + " 裝地震儀，裝好以後 7.3 秒不要動";
                case "c3_trail": return "從餐館旁邊開始，照畫面上方的方向找發光的腳印；腳印很淡，走近才看得到";
                case "c4_stock": return "餐館門口的三個爐子（" + Ui.Key("M") + " 地圖有標），走過去按 " + Ui.Key("E") + " 顧火";
                case "c4_memory": return "到餐館門口的試菜桌（" + Ui.Key("M") + " 地圖有標）按 " + Ui.Key("E") + "，照葛雷的提示排出食材的順序";
                case "c4_deliver": return "先到餐館門口拿便當，再照畫面上方的方向趁熱送過去；涼掉了就回餐館換";
                case "c4_photo": return "照片的地點標在 " + Ui.Key("M") + " 地圖上，走過去按 " + Ui.Key("E") + " 拿出相機";
                case "c4_cable": return "接線箱的位置標在 " + Ui.Key("M") + " 地圖上，走過去按 " + Ui.Key("E") + "，把線轉到通";
                case "c5_hide": return "在殖民地裡走走看：越靠近，笑聲越大。看到探出頭的小朋友就追過去";
                case "c5_sneak": return "趁韓副官沒看到，走到樣本旁邊（" + Ui.Key("M") + " 地圖有標）按 " + Ui.Key("E") + " 抱起來，搬到生物實驗室門口";
                case "c5_map": return "到生物實驗室門口的桌子（" + Ui.Key("M") + " 地圖有標）按 " + Ui.Key("E") + "，把三層地圖拼好";
                case "c10_guide": return "照 " + Ui.Key("M") + " 地圖上的星號走：先到接駁探測車接人，再去宿舍、溫室農場、餐館，每一站按 " + Ui.Key("E");
            }
            var fs = FieldScript.Get(q.Key); // v0.78
            return fs != null ? fs.Hint : "";
        }
        public const int RaceFlags = 8, RallyFlags = 10;

        /// <summary>找探測器零件：接到任務的隔天起，小鍋會把位置標在地圖上（找不到的人也過得去）。</summary>
        public static bool ShowProbes { get { return GameState.Flag("ft_probe_day") > 0 && GameState.Day > GameState.Flag("ft_probe_day"); } }
    }

    /// <summary>地圖上可以互動的任務／事件物件。</summary>
    public class FieldSpot : Interactable
    {
        public enum Kind { Probe, Panel, Settler, TourStop, Clue, Spy, StormLamp, Stranded, Pipe, Scope, Quake, Print, Pot, Taste, Guest, Shot, Hider, Sample, Jigsaw, Sign, WaterLeak, Heater, Cover, Letter, Wash, Crate, Flower, Seats, Beep, View, Antenna, Boulder, Script, RaceStart, Airdrop, Leak, Gear, Trader, Thief }
        public Kind kind;
        public int index;
        public bool done;         // 已經處理過（零件撿走、板子修好…）
        public bool busy;         // 正在用（等地震儀）：先不要出現按 E 的提示
        public Follower follower; // 走散的移民：正在跟著玩家
        SpriteRenderer sr;
        float t;

        public static readonly string[] SettlerNames = { "阿梅", "老喬", "小艾" };
        public static readonly Color[] SettlerTints = { new Color(0.72f, 0.95f, 1f), new Color(1f, 0.84f, 0.62f), new Color(0.88f, 0.78f, 1f) };

        void Awake() { sr = GetComponent<SpriteRenderer>(); }

        public override bool Available { get { return isActiveAndEnabled && !done && !busy && follower == null && kind != Kind.Stranded && kind != Kind.Print && kind != Kind.Guest && kind != Kind.Hider && kind != Kind.Boulder; } } // 這幾種靠近就會自己觸發

        public override string Prompt
        {
            get
            {
                switch (kind)
                {
                    case Kind.Probe: return "挖出探測器零件";
                    case Kind.Panel: return "清沙子、接線路";
                    case Kind.Settler: return "找到走散的移民";
                    case Kind.TourStop: return index > 0 ? "帶他們看看這裡" : Story.Current != null && Story.Current.Key == "guide" ? "迎接地球代表團" : "接晶語族的孩子";
                    case Kind.StormLamp: return "按住　點亮防風燈";
                    case Kind.Stranded: return "要開車才載得走";
                    case Kind.Clue: return "仔細看看";
                    case Kind.Pipe: return Story.Current != null && Story.Current.Key == "cable" ? "打開接線箱" : "看看水管";
                    case Kind.Scope: return "用顯微鏡看";
                    case Kind.Quake: return "裝地震儀";
                    case Kind.Pot: return "顧火";
                    case Kind.Taste: return "請葛雷試菜";
                    case Kind.Shot: return "拍照";
                    case Kind.Sample: return "抱起結晶樣本";
                    case Kind.Jigsaw: return "拼地圖";
                    case Kind.Sign: return "插路標旗";
                    case Kind.WaterLeak: return "修漏水的接頭";
                    case Kind.Heater: return "修暖爐";
                    case Kind.Cover: return "蓋上保溫布";
                    case Kind.Letter: return "收信";
                    case Kind.Wash: return "用沙子洗碗";
                    case Kind.Crate: return "搬起行李箱";
                    case Kind.Flower: return "把向日葵種在這裡";
                    case Kind.Seats: return "排座位";
                    case Kind.Beep: return "打開檢查器";
                    case Kind.View: return "坐下來看日出";
                    case Kind.Antenna: return "轉動天線";
                    case Kind.Script: return FieldScript.PromptOf(index);
                    case Kind.Spy: return "抓住無人機！";
                    case Kind.RaceStart: return Story.Current == null ? "" : Story.Current.Key == "convoy" ? "開車去接人" : Story.Current.Key == "rally" ? "開始試駕探勘車" : "開始低重力賽跑";
                    case Kind.Airdrop: return "打開空投艙";
                    case Kind.Leak: return "修補漏氣的管線";
                    case Kind.Gear: return "撿起小鍋的齒輪";
                    case Kind.Trader: return "看看流浪商船";
                    default: return "抓住小偷！";
                }
            }
        }

        /// <summary>地圖（M）上的標籤；null＝不標。</summary>
        public string MapLabel
        {
            get
            {
                if (done || follower != null) return null;
                switch (kind)
                {
                    case Kind.Probe: return FieldTasks.ShowProbes ? "★ 零件" : null;
                    case Kind.Panel: return "★ 太陽能板";
                    case Kind.Settler: return "★ 呼救聲";
                    case Kind.TourStop: return index == 0 ? "★ 接人" : "★ 下一站";
                    case Kind.StormLamp: return "★ 防風燈";
                    case Kind.Stranded: return "★ 求救燈";
                    case Kind.Clue: return "★ 可疑的地方";
                    case Kind.Pipe: return Story.Current != null && Story.Current.Key == "cable" ? "★ 接線箱" : "★ 水管";
                    case Kind.Scope: return "★ 顯微鏡";
                    case Kind.Quake: return "★ 地震儀";
                    case Kind.Pot: return "★ 爐子";
                    case Kind.Taste: return "★ 試菜桌";
                    case Kind.Guest: return "★ 送餐";
                    case Kind.Shot: return "★ 拍照";
                    case Kind.Sample: return "★ 樣本";
                    case Kind.Jigsaw: return "★ 地圖桌";
                    case Kind.Sign: return "★ 插路標";
                    case Kind.WaterLeak: return "★ 漏水";
                    case Kind.Heater: return "★ 暖爐";
                    case Kind.Letter: return "★ 收信";
                    case Kind.Wash: return "★ 洗碗";
                    case Kind.Crate: return "★ 行李箱";
                    case Kind.Flower: return "★ 種向日葵";
                    case Kind.Seats: return "★ 訂位表";
                    case Kind.Beep: return "★ 檢查器";
                    case Kind.View: return "★ 看日出";
                    case Kind.Antenna: return "★ 天線";
                    case Kind.Boulder: return index == 0 ? "★ 停機坪" : null;
                    case Kind.Cover: return null; // 在溫室農場裡，地圖標的是溫室
                    case Kind.Print: case Kind.Hider: return null; // 要自己找
                    case Kind.Script: return FieldScript.Now == null ? null : "★ " + FieldScript.Now.Map;
                    case Kind.Spy: return "★ 無人機";
                    case Kind.RaceStart: return Story.Current != null && Story.Current.Key == "convoy" ? "★ 探勘車" : "★ 起點";
                    case Kind.Airdrop: return "空投艙";
                    case Kind.Leak: return "漏氣";
                    case Kind.Gear: return "齒輪";
                    case Kind.Trader: return "流浪商船";
                    default: return null;
                }
            }
        }
        public bool IsQuest { get { return kind <= Kind.RaceStart; } }

        void Update()
        {
            t += Time.deltaTime;
            if (sr == null) return;
            if (kind == Kind.Leak && !done) sr.sprite = WorldArt.Get("Objects/pipe_leak_" + ((int)(t * 6f + index) % 2));
            else if (kind == Kind.WaterLeak && !done) sr.sprite = WorldArt.Get("Objects/water_leak_" + ((int)(t * 5f + index) % 2)); // v0.74
            else if (kind == Kind.Gear && !done) transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 3f + index) * 12f);
            else if ((kind == Kind.Clue || kind == Kind.TourStop || kind == Kind.Quake || kind == Kind.Shot || kind == Kind.Sign || kind == Kind.Flower) && !done) sr.color = new Color(1, 1, 1, 0.72f + 0.28f * Mathf.Sin(t * 4f + index));
            else if (kind == Kind.Stranded) sr.flipX = Mathf.Sin(t * 1.7f + index * 2f) > 0;
            else if (kind == Kind.Settler && follower == null && !done) sr.flipX = Mathf.Sin(t * 1.3f + index * 2f) > 0;
        }

        public override void Interact(WorldPhase world)
        {
            if (!Available) return;
            world.FacePlayerToward(transform.position);
            world.UseFieldSpot(this);
        }
    }

    /// <summary>跟著玩家走的人（走散的移民）：照玩家走過的路排成一列，不會卡在牆上。</summary>
    public class Follower : MonoBehaviour
    {
        public int slot;
        public string sprite; // v0.70：有值＝用這組圖（_0、_1 兩格），沒有就用太空衣走路圖
        public bool still;    // v0.74：只有一張圖的人（叮咚），走路的時候上下晃一點
        SpriteRenderer sr;
        float walkT;

        void Awake() { sr = GetComponent<SpriteRenderer>(); }

        void Update()
        {
            var w = WorldPhase.Current;
            if (w == null || GameManager.Blocked || w.PlayerIndoors) return;
            Vector2 pos = transform.position, to = w.TrailPoint((slot + 1) * 5);
            float d = Vector2.Distance(pos, to);
            if (d < 0.05f) { walkT = 0; Pose(Vector2.down, 0); return; }
            var np = Vector2.MoveTowards(pos, to, (d > 6f ? 10f : 5.6f) * Time.deltaTime);
            transform.position = np;
            walkT += Time.deltaTime;
            Pose(to - pos, 1 + (int)(walkT / 0.15f) % 2);
        }

        void Pose(Vector2 dir, int frame)
        {
            if (sr == null) return;
            if (sprite != null)
            {
                sr.sprite = WorldArt.Get(still ? sprite : sprite + "_" + frame % 2);
                if (still) transform.localScale = new Vector3(1f, 1f + 0.05f * (frame % 2), 1f);
                if (Mathf.Abs(dir.x) > 0.05f) sr.flipX = dir.x < 0;
                WorldArt.Sort(sr);
                return;
            }
            bool side = Mathf.Abs(dir.x) > Mathf.Abs(dir.y);
            var s = WorldArt.Get("Chars/player_" + (side ? "side" : dir.y > 0 ? "up" : "down") + "_" + frame);
            if (s != null) sr.sprite = s;
            sr.flipX = side && dir.x < 0;
            WorldArt.Sort(sr);
        }
    }

    /// <summary>沙鼠小偷（隨機事件）：靠近就跑，跑一段會喘，喘氣的時候才抓得到。</summary>
    public class ThiefMouse : MonoBehaviour
    {
        SpriteRenderer sr;
        Vector2 target;
        float runT, tiredT, t;

        void Awake() { sr = GetComponent<SpriteRenderer>(); target = transform.position; }

        public bool Tired { get { return tiredT > 0; } }

        void Update()
        {
            var w = WorldPhase.Current;
            if (w == null || GameManager.Blocked || !w.HasPlayer) return;
            t += Time.deltaTime;
            sr.sprite = WorldArt.FromArt((int)(t * (Tired ? 3f : 9f)) % 2 == 0 ? "sandmouse_a" : "sandmouse_b", true);
            WorldArt.Sort(sr);
            if (tiredT > 0) { tiredT -= Time.deltaTime; return; }
            Vector2 pos = transform.position;
            bool near = !w.PlayerIndoors && Vector2.Distance(pos, w.PlayerFeet) < 3.6f;
            if (Vector2.Distance(pos, target) < 0.1f || (near && Vector2.Dot(target - pos, w.PlayerFeet - pos) > 0)) Pick(w, near);
            var np = Vector2.MoveTowards(pos, target, (near ? 6.2f : 1.6f) * Time.deltaTime);
            // 貼著箱子時腳下就算「不能走」，這時要讓牠走得出來，不然會卡在原地
            if (!w.Walkable(np + Vector2.up * 0.1f) && w.Walkable(pos + Vector2.up * 0.1f)) { target = pos; return; }
            if (Mathf.Abs(np.x - pos.x) > 0.001f) sr.flipX = np.x < pos.x; // 圖是朝右的
            transform.position = np;
            if (!near) { runT = Mathf.Max(0, runT - Time.deltaTime); return; }
            runT += Time.deltaTime;
            if (runT < 1.5f) return;
            runT = 0;
            tiredT = 1.3f;
            w.Bark(transform, "呼……呼……", 1.2f);
        }

        void Pick(WorldPhase w, bool flee)
        {
            Vector2 pos = transform.position, best = pos;
            float bs = -99f;
            for (int k = 0; k < 14; k++)
            {
                var p = pos + UnityEngine.Random.insideUnitCircle.normalized * (flee ? 4.5f : 2.5f);
                if (!FieldTasks.Inside.Contains(p) || !w.Walkable(p) || !w.Walkable((p + pos) / 2f)) continue;
                float s = flee ? Vector2.Distance(p, w.PlayerFeet) : UnityEngine.Random.value;
                if (s > bs) { bs = s; best = p; }
            }
            target = best;
        }
    }

    public partial class WorldPhase
    {
        readonly List<FieldSpot> field = new List<FieldSpot>();
        string fieldQuest = "";
        float fieldT, raceMult = 1f;
        Transform fieldRoot;
        GameObject fieldPanel;
        Text fieldLabel;
        HashSet<Vector2Int> reach;

        /// <summary>地圖要標的任務／事件物件（給 WorldOverlays 用）。</summary>
        public IEnumerable<FieldSpot> FieldSpots { get { return field.Where(f => f != null && f.isActiveAndEnabled && f.MapLabel != null); } }

        // ================================================================ 走得到的格子

        static bool Solid(Vector2 p)
        {
            foreach (var c in Physics2D.OverlapBoxAll(p, new Vector2(0.8f, 0.7f), 0f))
                if (c != null && !c.isTrigger && c.attachedRigidbody == null) return true;
            return false;
        }

        /// <summary>從接駁探測車旁邊開始一格一格走，走得到的格子（只算一次）。</summary>
        HashSet<Vector2Int> Reach()
        {
            if (reach != null) return reach;
            reach = new HashSet<Vector2Int>();
            Physics2D.SyncTransforms();
            Vector2Int lo = map.WorldToCell(outdoorBounds.min), hi = map.WorldToCell(outdoorBounds.max);
            var rover = FindDeep(map.transform, "RoverShuttle");
            var from = map.WorldToCell(rover != null ? (Vector2)rover.position + new Vector2(0, -1.5f) : (Vector2)outdoorBounds.center);
            var free = new Dictionary<Vector2Int, bool>();
            System.Func<Vector2Int, bool> ok = c =>
            {
                bool f;
                if (free.TryGetValue(c, out f)) return f;
                f = c.x > lo.x + 2 && c.x < hi.x - 3 && c.y > lo.y + 2 && c.y < hi.y - 3 && !map.IsWall(c) && !Solid(map.CellCenter(c));
                free[c] = f;
                return f;
            };
            var q = new Queue<Vector2Int>();
            for (int r = 0; r < 6 && q.Count == 0; r++) // 起點剛好有東西擋著就找旁邊的
                for (int dx = -r; dx <= r && q.Count == 0; dx++)
                    for (int dy = -r; dy <= r; dy++)
                        if (ok(from + new Vector2Int(dx, dy))) { q.Enqueue(from + new Vector2Int(dx, dy)); reach.Add(from + new Vector2Int(dx, dy)); break; }
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                {
                    var n = c + d;
                    if (reach.Contains(n) || !ok(n)) continue;
                    reach.Add(n);
                    q.Enqueue(n);
                }
            }
            return reach;
        }

        /// <summary>挑 n 個走得到、四周也空著、彼此有距離的位置。同一個種子每次都一樣。</summary>
        List<Vector2> PickSpots(int n, int seed, float gap, params Rect[] areas)
        {
            var rng = new System.Random(seed);
            var ok = Reach();
            var list = new List<Vector2>();
            for (int pass = 0; pass < 3 && list.Count < n; pass++) // 放不下就放寬距離
            {
                float g = gap / (1 + pass);
                for (int t = 0; t < 900 && list.Count < n; t++)
                {
                    var a = areas[(list.Count + (t > 300 ? rng.Next(areas.Length) : 0)) % areas.Length];
                    var c = new Vector2Int(rng.Next((int)a.xMin, (int)a.xMax + 1), rng.Next((int)a.yMin, (int)a.yMax + 1));
                    if (!ok.Contains(c) || !ok.Contains(c + Vector2Int.up) || !ok.Contains(c + Vector2Int.down) || !ok.Contains(c + Vector2Int.left) || !ok.Contains(c + Vector2Int.right)) continue;
                    var p = (Vector2)map.CellCenter(c) - new Vector2(0, 0.3f);
                    if (list.Any(o => Vector2.Distance(o, p) < g)) continue;
                    if (interactables != null && interactables.Any(i => i != null && i.isActiveAndEnabled && !(i is FieldSpot) && !(i is Townsfolk) && Vector2.Distance(i.Point, p) < 2.4f / (1 + pass))) continue;
                    list.Add(p);
                }
            }
            return list;
        }

        FieldSpot AddSpot(FieldSpot.Kind kind, int index, Vector2 at, string sprite, float scale = 1f)
        {
            if (fieldRoot == null)
            {
                fieldRoot = new GameObject("FieldTasks").transform;
                fieldRoot.SetParent(map.transform, false);
            }
            var go = new GameObject("Field_" + kind + "_" + index);
            go.transform.SetParent(fieldRoot, false);
            go.transform.position = at;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WorldArt.Get(sprite);
            WorldArt.Sort(sr);
            var f = go.AddComponent<FieldSpot>();
            f.kind = kind;
            f.index = index;
            f.range = kind == FieldSpot.Kind.Trader ? 2.2f : 1.6f;
            field.Add(f);
            return f;
        }

        void RefreshInteractables() { interactables = map.GetComponentsInChildren<Interactable>(true); }

        // ================================================================ 每天早上、接到任務時放上去

        /// <summary>隨機事件要放在地圖上的東西（空投艙、漏氣管線、齒輪、商船、小偷）。</summary>
        void SetupEventSpots()
        {
            var ev = DailyEvents.Today;
            if (ev == null || Village.Evening) return;
            int seed = GameState.Day * 131 + GameState.Slot * 17 + 5;
            switch (ev.Id)
            {
                case "airdrop":
                    if (!FieldTasks.EventDone("airdrop", 0))
                        foreach (var p in PickSpots(1, seed, 1f, seed % 2 == 0 ? FieldTasks.Wild : FieldTasks.South)) AddSpot(FieldSpot.Kind.Airdrop, 0, p, "Objects/airdrop");
                    break;
                case "leak": PlaceMany(FieldSpot.Kind.Leak, "leak", FieldTasks.Leaks, seed, 9f, FieldTasks.Inside, "Objects/pipe_leak_0"); break;
                case "kettle_sick": PlaceMany(FieldSpot.Kind.Gear, "gear", FieldTasks.Gears, seed, 5f, FieldTasks.Plaza, "Objects/gear_part"); break;
                case "trader":
                    foreach (var p in PickSpots(1, seed, 1f, new Rect(28, 14, 14, 6), FieldTasks.South)) AddSpot(FieldSpot.Kind.Trader, 0, p, "Objects/trader_ship");
                    break;
                case "thief":
                    if (!FieldTasks.EventDone("thief", 0))
                        foreach (var p in PickSpots(1, seed, 1f, FieldTasks.Plaza))
                        {
                            var f = AddSpot(FieldSpot.Kind.Thief, 0, p, "Objects/gear_part");
                            f.gameObject.AddComponent<ThiefMouse>();
                            f.range = 1.2f;
                        }
                    break;
            }
            if (field.Count > 0) RefreshInteractables();
        }

        void PlaceMany(FieldSpot.Kind kind, string key, int n, int seed, float gap, Rect area, string sprite)
        {
            var ps = PickSpots(n, seed, gap, area);
            for (int i = 0; i < ps.Count; i++)
                if (!FieldTasks.EventDone(key, i)) AddSpot(kind, i, ps[i], sprite);
            for (int i = ps.Count; i < n; i++) FieldTasks.MarkEvent(key, i); // 位置不夠就當成已經處理好
        }

        /// <summary>主線地表任務：接到任務的當下就把東西放上去；任務結束就收掉。</summary>
        void SyncQuestSpots()
        {
            var d = Village.Evening ? null : FieldTasks.Current;
            string id = d != null ? d.Quest : "";
            if (id == fieldQuest) return;
            fieldQuest = id;
            EndV73();
            EndV75();
            EndScript();
            foreach (var f in field.ToArray())
                if (f != null && f.IsQuest && !f.done) { field.Remove(f); if (f.follower == null) Destroy(f.gameObject); }
            if (d == null) return;
            int seed = GameState.Slot * 7919 + d.Quest.Length * 31 + d.Key[0] * 7 + 3;
            var ps = PlaceScript(d, seed) ?? PlaceV75(d, seed) ?? PlaceV74(d, seed) ?? PlaceV73(d, seed) ?? (d.Key == "tour" || d.Key == "guide" ? Enumerable.Range(0, 4).Select(TourPoint).ToList() : d.Key == "clue" ? Enumerable.Range(0, d.Count).Select(CluePoint).ToList() : PickSpots(d.Count, seed, d.Key == "stormlamp" ? 13f : 10f, d.Areas));
            if (d.Key == "convoy") // 求救的人要離停車的地方遠一點，不然一上車就到了
            {
                AddConvoyCar();
                var far = PickSpots(d.Count + 6, seed, 7f, d.Areas);
                ps = far.OrderBy(p => Vector2.Distance(p, carSpot.transform.position) < 9f ? 1 : 0).Take(d.Count).ToList();
            }
            for (int i = 0; i < d.Count; i++)
            {
                if (FieldTasks.IsDone(d.Key, i)) continue;
                if (i < ps.Count && (AddScriptSpot(d.Key, i, ps[i]) || AddSpotV75(d.Key, i, ps[i]) || AddSpotV74(d.Key, i, ps[i]) || AddSpotV73(d.Key, i, ps[i]))) continue;
                if (i >= ps.Count) { FieldTasks.MarkDone(d.Key, i); if (d.Key != "race" && d.Key != "rally") Story.AddStat(d.Key); continue; } // 地圖被改到放不下：直接算完成，不卡關
                switch (d.Key)
                {
                    case "probe": AddSpot(FieldSpot.Kind.Probe, i, ps[i], "Objects/probe_" + i); break;
                    case "panel": AddSpot(FieldSpot.Kind.Panel, i, ps[i], "Objects/solar_dusty"); break;
                    case "tour": case "guide": AddSpot(FieldSpot.Kind.TourStop, i, ps[i], "Objects/tour_mark").gameObject.SetActive(i == TourStage); break;
                    case "clue": AddSpot(FieldSpot.Kind.Clue, i, ps[i], "Objects/clue_" + i); break;
                    case "spy": AddSpot(FieldSpot.Kind.Spy, i, ps[i], "Objects/spydrone_0").gameObject.AddComponent<SpyDrone>(); break;
                    case "stormlamp": AddSpot(FieldSpot.Kind.StormLamp, i, ps[i], "Objects/stormlamp_off"); break;
                    case "convoy": AddSpot(FieldSpot.Kind.Stranded, i, ps[i], "Chars/player_down_0").GetComponent<SpriteRenderer>().color = new Color(0.8f, 0.86f, 1f); break;
                    case "race": case "rally":
                        AddSpot(FieldSpot.Kind.RaceStart, i, ps[i], "Objects/flag", 1.15f).GetComponent<SpriteRenderer>().color = new Color(0.6f, 1f, 0.9f);
                        break;
                    default:
                        AddSpot(FieldSpot.Kind.Settler, i, ps[i], "Chars/player_down_0").GetComponent<SpriteRenderer>().color = FieldSpot.SettlerTints[i % 3];
                        break;
                }
            }
            if (d.Key == "stormlamp") RelightLamps(ps);
            AfterSyncV73(d);
            AfterSyncV75(d);
            if ((d.Key == "tour" || d.Key == "guide") && TourStage > 0) AddTourFolk(); // 讀檔回來，孩子們還跟著
            if (d.Key == "probe" && GameState.Flag("ft_probe_day") == 0) GameState.Flags["ft_probe_day"] = GameState.Day;
            Story.Tick();
            RefreshInteractables();
        }

        // ================================================================ 每一幀

        readonly List<Vector2> trail = new List<Vector2>();
        /// <summary>玩家走過的路，往回數第 n 點（跟隨的人用）。</summary>
        public Vector2 TrailPoint(int n)
        {
            if (trail.Count == 0) return PlayerFeet;
            int i = trail.Count - 1 - n;
            return i >= 0 ? trail[i] : trail[0] + new Vector2(0.17f * i, 0); // 還沒走幾步：先在旁邊排開，不要全部疊在一起
        }

        void UpdateField()
        {
            fieldT -= Time.deltaTime;
            if (fieldT <= 0) { fieldT = 0.4f; SyncQuestSpots(); }
            if (room == null)
            {
                var p = PlayerFeet;
                if (trail.Count > 0 && Vector2.Distance(trail[trail.Count - 1], p) > 4f) trail.Clear(); // 剛從房子裡出來
                if (trail.Count == 0 || Vector2.Distance(trail[trail.Count - 1], p) > 0.22f) trail.Add(p);
                if (trail.Count > 200) trail.RemoveRange(0, 100);
            }
            UpdateRace();
            UpdateStorm(); // v0.71
            UpdateStormLamps();
            UpdateConvoy();
            UpdateV73();
            UpdateV75();
            DeliverSettlers();
            UpdateFieldHud();
        }

        void UpdateFieldHud()
        {
            string s = racing ? RaceText() : room == null && (StormQuest || driving) ? StormText() : room == null ? TextV73() : CoverText();
            if (s == "" && room == null) s = TextV75();
            if (s == "" && room == null) s = TextScript(); // v0.78
            if (s == "" && room == null)
            {
                var left = field.Where(f => f != null && f.IsQuest && !f.done && f.follower == null).ToList();
                int with = field.Count(f => f != null && f.follower != null);
                var near = left.OrderBy(f => Vector2.Distance(f.transform.position, PlayerFeet)).FirstOrDefault();
                if (near != null && near.kind == FieldSpot.Kind.Probe)
                {
                    float d = Vector2.Distance(near.transform.position, PlayerFeet);
                    int bars = d < 3f ? 6 : d < 6.5f ? 5 : d < 11f ? 4 : d < 17f ? 3 : d < 25f ? 2 : d < 36f ? 1 : 0;
                    s = "殘骸訊號　" + Ui.C(new string('■', bars)) + "<color=#4a5468>" + new string('□', 6 - bars) + "</color>" + (bars >= 6 ? "　就在旁邊！" : "") + "　還有 " + left.Count + " 個";
                }
                else if (near != null && near.kind == FieldSpot.Kind.Settler)
                    s = "呼救聲　" + Direction(near.transform.position) + (with > 0 ? "　" + with + " 人跟著你" : "");
                else if (near == null && with > 0) s = Ui.Y("帶他們回餐館門口") + "　" + (DinerDoor.HasValue ? Direction(DinerDoor.Value) : "") + "　" + with + " 人跟著你";
            }
            if (s != "" && fieldPanel == null)
            {
                var p = Ui.Panel(canvas.transform, 0, "ui_header", 12, 0);
                Ui.Place((RectTransform)p.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(72, -14), new Vector2(100, 46)); // 左邊的資訊欄比右邊的任務欄寬，往右讓一點
                fieldLabel = Ui.Label(p.transform, "", 18, null, false);
                fieldPanel = p.gameObject;
            }
            if (fieldPanel == null) return;
            fieldPanel.SetActive(s != "" && !GameManager.Blocked && supply == null);
            fieldLabel.text = s;
        }

        /// <summary>「← 西邊 12 步」：八個方向＋距離。</summary>
        string Direction(Vector2 to)
        {
            var d = to - PlayerFeet;
            string ns = d.y > 2f ? "北" : d.y < -2f ? "南" : "", ew = d.x > 2f ? "東" : d.x < -2f ? "西" : "";
            if (ns == "" && ew == "") return "就在旁邊";
            string arrow = ew == "" ? (ns == "北" ? "↑" : "↓") : ns == "" || Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (ew == "東" ? "→" : "←") : ns == "北" ? "↑" : "↓";
            return arrow + " " + ew + ns + "邊 " + Mathf.RoundToInt(d.magnitude) + " 步";
        }

        // ================================================================ 互動

        static readonly string[] ProbeLore =
        {
            "天線的底座上刻著字：「PIONEER 7」。……先驅者七號？",
            "太陽能翼被沙子磨得發亮。它在這裡躺了很久很久。",
            "輪子的紋路裡，還卡著一點地球的泥土。",
            "是黑盒子！它居然還有一點電，一直在重播同一段錄音……咚。……咚。",
        };

        public void UseFieldSpot(FieldSpot f)
        {
            moveInput = Vector2.zero;
            var at = f.transform.position + Vector3.up * 1.2f;
            switch (f.kind)
            {
                case FieldSpot.Kind.Probe:
                    TimingPanel.Open(transform, "挖出零件", "亮條跑進綠色區的時候按下去，把沙子撥開。", 2, 0.62f, gold =>
                    {
                        FieldTasks.MarkDone("probe", f.index);
                        Story.AddStat("probe");
                        if (gold == 2) { GameState.Minerals["copper"] += 1; Float(at, "+1 銅礦（完美）", Ui.Yellow); }
                        else Float(at, "挖出來了！", Ui.Cyan);
                        Finish(f, true);
                        DialogueBox.Play(new[] { new Line { Text = ProbeLore[f.index % 4] } }, null);
                    });
                    break;
                case FieldSpot.Kind.Panel:
                    TimingPanel.Open(transform, "修太陽能板", "三條線路都接好就會重新發電。", 3, 0.7f, gold =>
                    {
                        FieldTasks.MarkDone("panel", f.index);
                        Story.AddStat("panel");
                        f.GetComponent<SpriteRenderer>().sprite = WorldArt.Get("Objects/solar");
                        if (gold == 3) { GameState.Minerals["iron"] += 2; Float(at, "完美！拆下的舊零件：+2 鐵礦", Ui.Yellow); }
                        else Float(at, "發電了！", Ui.Cyan);
                        Finish(f, false);
                    });
                    break;
                case FieldSpot.Kind.Settler: MeetSettler(f); break;
                case FieldSpot.Kind.TourStop: VisitTourStop(f); break;
                case FieldSpot.Kind.Clue: FindClue(f); break;
                case FieldSpot.Kind.Spy: CatchSpy(f); break;
                case FieldSpot.Kind.StormLamp: break; // 按住 E（UpdateStormLamps）
                case FieldSpot.Kind.Pipe: case FieldSpot.Kind.Scope: case FieldSpot.Kind.Quake: case FieldSpot.Kind.Pot: case FieldSpot.Kind.Taste:
                case FieldSpot.Kind.Shot: case FieldSpot.Kind.Sample: case FieldSpot.Kind.Jigsaw: UseV73(f); break;
                case FieldSpot.Kind.Sign: case FieldSpot.Kind.WaterLeak: case FieldSpot.Kind.Heater: case FieldSpot.Kind.Cover: case FieldSpot.Kind.Letter: UseV74(f); break;
                case FieldSpot.Kind.Wash: case FieldSpot.Kind.Crate: case FieldSpot.Kind.Flower: case FieldSpot.Kind.Seats: case FieldSpot.Kind.Beep: case FieldSpot.Kind.View: case FieldSpot.Kind.Antenna: UseV75(f); break;
                case FieldSpot.Kind.Script: UseScript(f); break; // v0.78
                case FieldSpot.Kind.RaceStart: if (Story.Current.Key == "convoy") StartConvoy(f); else StartRace(f); break;
                case FieldSpot.Kind.Airdrop:
                    TimingPanel.Open(transform, "解開空投艙的鎖", "三道鎖。對得越準，裡面的東西摔壞得越少。", 3, 0.78f, gold =>
                    {
                        FieldTasks.MarkEvent("airdrop", 0);
                        string got = EventActions.OpenAirdrop(gold);
                        Finish(f, true);
                        Sfx.Play("chest");
                        DialogueBox.Play(new[] { new Line { Text = "空投艙打開了！" + (gold == 3 ? Ui.Y("裡面的東西一個都沒壞。") : "") + "\n\n" + got } }, null);
                    });
                    break;
                case FieldSpot.Kind.Leak:
                    TimingPanel.Open(transform, "修補管線", "趁蒸氣停下來的瞬間，把閥門鎖緊。", 1, 0.95f, gold =>
                    {
                        FieldTasks.MarkEvent("leak", f.index);
                        f.GetComponent<SpriteRenderer>().sprite = WorldArt.Get("Objects/pipe_ok");
                        Finish(f, false);
                        int left = FieldTasks.Leaks - FieldTasks.EventCount("leak", FieldTasks.Leaks);
                        Float(at, "修好了！", Ui.Cyan);
                        ShowMsg(left > 0 ? "還有 " + left + " 個地方在漏氣（" + Ui.Key("M") + " 地圖有標）" : EventActions.LeaksDone(), left > 0 ? 2.5f : 4f);
                    });
                    break;
                case FieldSpot.Kind.Gear:
                    FieldTasks.MarkEvent("gear", f.index);
                    Sfx.Play("pickup");
                    int g = FieldTasks.EventCount("gear", FieldTasks.Gears);
                    Float(at, "齒輪 " + g + "／" + FieldTasks.Gears, Ui.Yellow);
                    Finish(f, true);
                    if (FieldTasks.KettleFixed)
                    {
                        Sfx.Play("goal");
                        DialogueBox.Play(new[] { new Line { Speaker = "kettle", Text = "嗶……嗶嗶嗶！小鍋活過來了！謝謝主廚！小鍋順便幫自己上了油，今晚煮菜會" + Ui.Y("比平常還快") + "！" } }, null);
                    }
                    break;
                case FieldSpot.Kind.Trader: EventActions.Trade(this); break;
                case FieldSpot.Kind.Thief:
                    FieldTasks.MarkEvent("thief", 0);
                    Sfx.Play("net");
                    string back = EventActions.CatchThief();
                    Finish(f, true);
                    DialogueBox.Play(new[]
                    {
                        new Line { Text = "抓到了！是一隻肚子圓滾滾的紅沙鼠。\n" + back },
                        new Line { Speaker = "kettle", Text = "嗶！牠把別人家的存糧也搬來了……嗯，這些就當作是賠償吧。" },
                    }, null);
                    break;
            }
        }

        void Finish(FieldSpot f, bool remove)
        {
            f.done = true;
            Story.Tick();
            if (!remove) return;
            field.Remove(f);
            Destroy(f.gameObject);
        }

        /// <summary>除錯：瞬移到下一個任務／事件點旁邊；都處理完但還有人跟著，就移到餐館門口。</summary>
        public void DebugWarpField()
        {
            if (MiniPanel.DebugWin()) return;
            if (CaseFile.HearingNow) { CaseFile.Hearing(); return; }
            if (RadioPanel.Now) { RadioPanel.Next(this); return; }
            if (Prisms.Now) { for (int i = 0; i < 3; i++) if (Prisms.Dark(i)) { Prisms.Fix(this, i, player.transform.position); return; } }
            if (Voices.Active)
                foreach (var tf in map.GetComponentsInChildren<Townsfolk>())
                    if (Voices.Wanted(tf.townId) && tf.Available) { DebugMove((Vector2)tf.transform.position + new Vector2(0.9f, 0)); return; }
            if (driving)
            {
                var st = field.FirstOrDefault(x => x != null && x.kind == FieldSpot.Kind.Stranded && !x.done && x.gameObject.activeSelf);
                DebugMove(riders.Count >= SEATS || st == null ? (Vector2)carSpot.transform.position : (Vector2)st.transform.position);
                return;
            }
            if (DebugWarpV73() || DebugWarpV75()) return;
            var f = field.FirstOrDefault(x => x != null && x.Available);
            Vector2 to = f != null ? (f.kind == FieldSpot.Kind.Spy ? (Vector2)f.transform.position : (Vector2)f.transform.position + new Vector2(0.7f, -0.35f)) : DinerDoor.HasValue ? DinerDoor.Value + new Vector2(0, -2.5f) : PlayerFeet;
            if (racing) to = raceWay[raceAt];
            DebugMove(to);
        }

        void DebugMove(Vector2 to)
        {
            body.position = to;
            player.transform.position = to;
            UpdateRoom();
            SnapCamera(true);
        }

        // ================================================================ 走散的移民

        static readonly string[] SettlerLines =
        {
            "有、有人！……對不起，我只是想看一眼火星的日出。太漂亮了，走著走著就回不去了。",
            "哎呀，小兄弟，你來啦？我開了三十年卡車，從來沒迷路過。……這裡連一塊路牌都沒有嘛。",
            "你就是那個主廚？！我、我是來當學徒的！……雖然第一天就走丟了……",
        };

        void MeetSettler(FieldSpot f)
        {
            int slot = field.Count(x => x != null && x.follower != null);
            string name = FieldSpot.SettlerNames[f.index % 3];
            DialogueBox.Play(new[]
            {
                new Line { Text = "<color=#ffd24a>" + name + "</color>\n「" + SettlerLines[f.index % 3] + "」" },
                new Line { Text = name + "跟在你後面。帶他們走回" + Ui.Y("餐館門口") + "吧。" },
            }, null);
            f.follower = f.gameObject.AddComponent<Follower>();
            f.follower.slot = slot;
            Sfx.Play("ding", 0.8f, 1.2f);
        }

        void DeliverSettlers()
        {
            if (room != null || !DinerDoor.HasValue) return;
            if (Vector2.Distance(PlayerFeet, DinerDoor.Value) > 4.5f) return;
            var home = field.Where(f => f != null && f.follower != null).ToList();
            if (home.Count == 0) return;
            foreach (var f in home)
            {
                FieldTasks.MarkDone("escort", f.index);
                Story.AddStat("escort");
                f.done = true;
                Float(f.transform.position + Vector3.up * 1.6f, FieldSpot.SettlerNames[f.index % 3] + "平安回來了！", Ui.Cyan);
                field.Remove(f);
                StartCoroutine(WalkInside(f.gameObject));
            }
            GameState.Reputation += 2 * home.Count;
            Sfx.Play("goal");
            Story.Tick();
        }

        IEnumerator WalkInside(GameObject go, string sprite = null)
        {
            Destroy(go.GetComponent<Follower>());
            var sr = go.GetComponent<SpriteRenderer>();
            Vector2 door = DinerDoor.Value;
            for (float t = 0; t < 4f && go != null && Vector2.Distance(go.transform.position, door) > 0.15f; t += Time.deltaTime)
            {
                go.transform.position = Vector2.MoveTowards(go.transform.position, door, 3.4f * Time.deltaTime);
                sr.sprite = WorldArt.Get(sprite != null ? sprite + "_" + (int)(t / 0.15f) % 2 : "Chars/player_up_" + (1 + (int)(t / 0.15f) % 2));
                WorldArt.Sort(sr);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        // ================================================================ 低重力賽跑

        bool racing;
        float raceT, raceLimit, raceCount;
        int raceAt;
        readonly List<Vector2> raceWay = new List<Vector2>();
        readonly List<SpriteRenderer> raceFlag = new List<SpriteRenderer>();

        void StartRace(FieldSpot start)
        {
            raceWay.Clear();
            rally = Story.Current != null && Story.Current.Key == "rally"; // v0.70 探勘車試駕：在城外、比較遠、比較快
            int flags = rally ? FieldTasks.RallyFlags : FieldTasks.RaceFlags;
            float near = rally ? 11f : 9f, far = rally ? 22f : 17f;
            // 旗子一面接一面：離上一面 9～17 格，繞殖民地一圈
            var ok = Reach();
            var rng = new System.Random(GameState.Slot * 31 + (rally ? 177 : 99));
            Vector2 last = start.transform.position;
            float len = 0;
            for (int i = 0; i < flags; i++)
            {
                Vector2 best = last;
                float bs = -1f;
                for (int t = 0; t < 260; t++)
                {
                    var a = rally ? (i < 6 ? FieldTasks.South : FieldTasks.Wild) : FieldTasks.Inside;
                    var c = new Vector2Int(rng.Next((int)a.xMin, (int)a.xMax + 1), rng.Next((int)a.yMin, (int)a.yMax + 1));
                    if (!ok.Contains(c) || !ok.Contains(c + Vector2Int.left) || !ok.Contains(c + Vector2Int.right)) continue;
                    var p = (Vector2)map.CellCenter(c) - new Vector2(0, 0.3f);
                    float d = Vector2.Distance(p, last);
                    if (d < near || d > far) continue;
                    float s = raceWay.Count == 0 ? 1f + (float)rng.NextDouble() : raceWay.Min(o => Vector2.Distance(o, p));
                    if (s > bs) { bs = s; best = p; }
                }
                if (bs < 0) break;
                raceWay.Add(best);
                len += Vector2.Distance(last, best);
                last = best;
            }
            if (raceWay.Count == 0) { WinRace(); return; }
            raceMult = rally ? 2.3f : 1.5f;
            if (rally) RallyOn(true);
            raceLimit = Mathf.Ceil(len / (SPEED * raceMult) * (rally ? 2.4f : 2.1f) + 8f); // 走直線的兩倍多：會繞路、會看錯方向也來得及
            raceT = raceLimit;
            raceAt = 0;
            raceCount = 3f;
            racing = true;
            foreach (var p in raceWay)
            {
                var go = new GameObject("RaceFlag");
                go.transform.SetParent(fieldRoot, false);
                go.transform.position = p;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = WorldArt.Get("Objects/flag");
                WorldArt.Sort(sr);
                raceFlag.Add(sr);
            }
            Sfx.Play("ding");
            ShowMsg((rally ? "探勘車試駕！" : "低重力賽跑！") + raceLimit + " 秒內照順序碰完 " + raceWay.Count + " 面旗子。亮黃色的是下一面。", 3f);
        }

        string RaceText()
        {
            if (raceCount > 0) return Ui.Y("準備……" + Mathf.CeilToInt(raceCount));
            return "第 " + (raceAt + 1) + "／" + raceWay.Count + " 面旗子　" + Direction(raceWay[raceAt]) + "　剩 " + Ui.Y(Mathf.CeilToInt(raceT) + "") + " 秒";
        }

        void UpdateRace()
        {
            if (!racing) return;
            UpdateRally();
            if (raceCount > 0)
            {
                float before = raceCount;
                raceCount -= Time.deltaTime;
                moveInput = Vector2.zero;
                if (Mathf.CeilToInt(before) != Mathf.CeilToInt(raceCount)) Sfx.Play(raceCount <= 0 ? "goal" : "ding");
                return;
            }
            raceT -= Time.deltaTime;
            for (int i = 0; i < raceFlag.Count; i++)
                if (raceFlag[i] != null)
                {
                    raceFlag[i].color = i == raceAt ? Color.Lerp(Color.white, GameState.Hex("#ffe14a"), 0.5f + 0.5f * Mathf.Sin(Time.time * 8f)) : new Color(1, 1, 1, i < raceAt ? 0f : 0.45f);
                    raceFlag[i].transform.localScale = Vector3.one * (i == raceAt ? 1.25f : 0.9f);
                }
            if (room != null || raceT <= 0)
            {
                EndRace();
                Sfx.Play("angry");
                ShowMsg("時間到！回到起點可以再跑一次。", 3f);
                return;
            }
            if (Vector2.Distance(PlayerFeet, raceWay[raceAt]) > 1.5f) return;
            raceAt++;
            Sfx.Play("ding", 0.8f, 1f + raceAt * 0.06f);
            if (raceAt >= raceWay.Count) { float used = raceLimit - raceT; EndRace(); WinRace(used); }
        }

        void EndRace()
        {
            racing = false;
            raceMult = 1f;
            if (rally) RallyOn(false);
            foreach (var f in raceFlag) if (f != null) Destroy(f.gameObject);
            raceFlag.Clear();
        }

        void WinRace(float used = 0)
        {
            string key = rally ? "rally" : "race";
            int best = GameState.Flag(key + "_best"), now = Mathf.CeilToInt(used);
            if (now > 0 && (best == 0 || now < best)) GameState.Flags[key + "_best"] = now;
            foreach (var f in field) if (f != null && f.kind == FieldSpot.Kind.RaceStart) f.done = true;
            FieldTasks.MarkDone(key, 0);
            Story.AddStat(key);
            Story.Tick();
            Sfx.Play("levelup");
            Float((Vector3)PlayerFeet + Vector3.up * 2f, "完賽！" + (now > 0 ? now + " 秒" : ""), Ui.Yellow);
        }
    }
}
