using System.Collections.Generic;
using UnityEngine;

namespace MarsDiner
{
    public class EventDef
    {
        public string Id, Name, Desc;
        public int Weight = 10;
        public Color Tint = new Color(0, 0, 0, 0);   // 畫面濾鏡（透明 = 沒有）
        public System.Func<bool> Ok;                 // v0.69：現在會不會發生（null = 隨時）。人還沒搬來、設施還沒蓋好的事件不會抽到
    }

    /// <summary>
    /// 隨機事件：每天早上（第 2 天起）有機會發生一件事，影響當天的地表、居民和晚上的餐館。
    /// 事件存在 GameState.Flags（event_day / event_id），所以讀檔不會重抽。
    /// 新增事件：在 All 加一筆，再到用得到的地方判斷 DailyEvents.Is("id")。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class DailyEvents
    {
        public const float Chance = 0.7f; // v0.69：事件變多，0.6 → 0.7

        /// <summary>v0.72：大沙暴的時候不會發生的事（船降落不了、通訊斷了、沒有人在外面走）。</summary>
        static readonly HashSet<string> NotInStorm = new HashSet<string>
        {
            "dust_storm", "supply_ship", "meteor_shower", "food_festival", "traveler_gift", "critic_booking", "aurora_night",
            "airdrop", "trader", "radio_quiz", "rival_flyer", "tour_group", "inspection", "lost_drone",
        };
        /// <summary>要跟地球打交道的事：「火星的菜單」之後就沒有了。</summary>
        static readonly HashSet<string> NeedEarth = new HashSet<string> { "supply_ship", "inspection", "rival_flyer" };
        static bool Fits(string id) { return !(Story.Storm && NotInStorm.Contains(id)) && !(Endings.World == Endings.Menu && NeedEarth.Contains(id)); }

        static bool Diner { get { return GameState.Has("diner") || Colony.Legacy; } }
        static int Food { get { int n = 0; foreach (var k in GameState.FoodIds) n += GameState.Storage[k]; return n; } }

        public static readonly EventDef[] All =
        {
            new EventDef { Id = "dust_storm", Ok = () => Colony.Legacy || Story.Reached("c1_panels"), Name = "沙塵暴", Weight = 12, Tint = new Color(0.85f, 0.45f, 0.15f, 0.22f),
                Desc = "一陣沙塵暴正掃過赤岩殖民地。視線變差、大家走路都慢吞吞的，怕風的人都躲在室內。\n不過風把地底的東西吹了出來：今天的採集點每次多採 1 個。" },
            new EventDef { Id = "supply_ship", Name = "補給船抵達", Weight = 10,
                Desc = "地球的補給船昨晚降落了！\n種子攤今天所有種子打七折。" },
            new EventDef { Id = "meteor_shower", Name = "流星雨", Weight = 10,
                Desc = "昨晚下了一場流星雨，荒地和沙地上多了幾塊還在冒煙的隕石。\n找到它們按 E 撿起來，裡面有礦物。" },
            new EventDef { Id = "food_festival", Ok = () => Diner && Colony.Arrived("lia"), Name = "殖民地美食節", Weight = 8,
                Desc = "今天是殖民地美食節！居民都聚到廣場上。\n今晚餐館的客人會更多，小費 ×1.5。" },
            new EventDef { Id = "lost_drone", Ok = () => Colony.Arrived("kid"), Name = "走失的無人機", Weight = 8,
                Desc = "小豆的無人機「小咻」昨晚飛走了，可能掉在荒地某處。\n找到它，帶回去給小豆。" },
            new EventDef { Id = "traveler_gift", Ok = () => Colony.Arrived("traveler"), Name = "旅人的行囊", Weight = 8,
                Desc = "太空旅人諾亞今天背著一大包東西在鎮上閒晃，聽說他想把多帶的種子送人。\n去找他聊聊吧。" },
            new EventDef { Id = "power_outage", Ok = () => GameState.Day > 3, Name = "電力不穩", Weight = 7, Tint = new Color(0.05f, 0.08f, 0.25f, 0.3f),
                Desc = "太陽閃焰干擾了電網，整個殖民地暗暗的。\n種子攤今天停電休息。" },
            new EventDef { Id = "fertilizer", Ok = () => Colony.Arrived("farmer") && (GameState.Has("farm") || Colony.Legacy), Name = "小禾的肥料實驗", Weight = 9,
                Desc = "溫室農夫小禾調了一批新肥料，偷偷灑在你的田裡。\n今晚有澆水的作物會多長一天！" },
            // ---- v0.31 新增：影響地底探勘與晚上餐館的事件
            new EventDef { Id = "ore_tremor", Name = "地底震動", Weight = 9,
                Desc = "半夜一陣小地震，地底的岩層裂開了。\n今天地底的礦脈特別多（約 1.6 倍）。" },
            new EventDef { Id = "bug_migration", Name = "甲殼蟲大遷徙", Weight = 7,
                Desc = "地底的火星甲殼蟲正在搬家，數量多了一倍！\n小心被咬，不過打倒牠們會掉 2 塊甲殼肉。" },
            new EventDef { Id = "oxygen_boost", Ok = () => GameState.Has("o2plant"), Name = "氧氣工廠滿載", Weight = 8,
                Desc = "氧氣工廠昨晚超額生產，多的氧氣全灌進你的氧氣罐。\n今天下潛的氧氣上限 +25%。" },
            new EventDef { Id = "critic_booking", Ok = () => Diner && Story.Chapter >= 2, Name = "評論家訂位", Weight = 6,
                Desc = "有位美食評論家打電話來訂位，今晚一定會來餐館！\n好好招待他，聲望會大漲。" },
            new EventDef { Id = "aurora_night", Ok = () => Diner, Name = "火星極光", Weight = 7,
                Desc = "氣象站預報今晚會有罕見的藍色極光，大家都想邊看極光邊吃飯。\n今晚菜價 ×1.2。" },
            new EventDef { Id = "neighbor_gift", Ok = () => Diner && Colony.Arrived("lia"), Name = "鄰居送菜", Weight = 8,
                Desc = "早上開門，門口放著一籃食材和一張紙條：「謝謝你的餐館！」\n籃子裡的食材已經放進冷藏庫了。" },
            // ---- v0.69 新增 16 個：地圖上要處理的、要做選擇的、影響地底和晚上的（處理在 EventActions、FieldTasks、NightEvents）
            new EventDef { Id = "airdrop", Weight = 10, Name = "偏離航道的空投艙",
                Desc = "軌道站的空投艙昨晚偏離航道，掉在殖民地外面的沙地上。\n去找找看（地圖有標），打開它！" },
            new EventDef { Id = "leak", Weight = 9, Ok = () => GameState.Built.Count >= 4, Name = "管線漏氣",
                Desc = "早上一出門就聽到「嘶——」的聲音。殖民地有 4 個地方的管線在漏氣！\n全部補好有獎金；放著不管，今晚的客人會變少。" },
            new EventDef { Id = "thief", Weight = 9, Ok = () => Diner && Food >= 8, Name = "冷藏庫小偷",
                Desc = "冷藏庫的門開著，地上有一排小小的腳印……有東西偷走了食材！\n腳印往廣場去了。牠跑得很快，不過跑一段就會喘，趁牠喘氣的時候抓住牠！" },
            new EventDef { Id = "kettle_sick", Weight = 8, Ok = () => Diner, Name = "小鍋故障了",
                Desc = "小鍋早上起床的時候打了個噴嚏，3 個齒輪從肚子裡噴了出去。\n在今晚開店前把齒輪找回來（地圖有標），不然煮菜會變得很慢。" },
            new EventDef { Id = "trader", Weight = 9, Ok = () => GameState.Day >= 4, Name = "流浪商船",
                Desc = "一艘掛著彩色遮陽棚的小船降落在南門外面。船長說他只停一個早上。\n去看看他賣什麼吧（地圖有標）。" },
            new EventDef { Id = "radio_quiz", Weight = 9, Name = "地球電台連線",
                Desc = "地球的廣播節目《今晚誰在火星》想跟你連線，順便考你 3 題火星知識。" },
            new EventDef { Id = "fridge_broken", Weight = 7, Ok = () => Diner && Food >= 10, Name = "冷藏庫故障",
                Desc = "冷藏庫的壓縮機發出怪聲，溫度一直往上升。食材撐不過明天早上。" },
            new EventDef { Id = "loan", Weight = 7, Ok = () => Story.Chapter >= 2 && GameState.Money >= 400 && GameState.Flag("loan_due") <= GameState.Day, Name = "移民的創業夢",
                Desc = "一位新移民紅著臉站在餐館門口，手裡抱著一張畫得很仔細的攤位設計圖。" },
            new EventDef { Id = "rival_flyer", Weight = 9, Ok = () => Diner && Story.Chapter >= 6 && Story.Chapter <= 9, Name = "Nova Dine 的傳單",
                Desc = "整個殖民地貼滿了 Nova Dine 的傳單：「開幕特價！第二份半價！」\n今晚的客人可能會被搶走。" },
            new EventDef { Id = "mag_storm", Weight = 8, Name = "磁場異常",
                Desc = "地底的磁場亂掉了，太空衣一直輕飄飄的往上浮。\n今天噴射背包不會多耗氧氣，盡量飛吧！" },
            new EventDef { Id = "glow_tide", Weight = 8, Ok = () => GameState.Lv("tank") >= 1, Name = "發光潮",
                Desc = "感測器顯示，地底的發光微生物一夜之間多了好幾倍。\n今天地底的微生物和火星菇特別多。" },
            new EventDef { Id = "tour_group", Weight = 9, Ok = () => Diner && Story.Stat("served") >= 8 && !(Story.Reached("c1_shift") && !Story.IsDone("c1_shift")), Name = "軌道站觀光團",
                Desc = "軌道站的輪休人員包了一艘接駁艇，今晚要來吃飯。\n尖峰時段會有 5 個人一起到，而且全部點同一道菜。5 個人都服務到，他們會包一個大紅包！" },
            new EventDef { Id = "zero_miss", Weight = 9, Ok = () => Diner && Story.Stat("served") >= 8, Name = "小鍋的零失誤挑戰",
                Desc = "小鍋在廚房貼了一張海報：「今晚目標：零客訴！」\n今晚出餐 8 份以上，而且沒有任何客人等到生氣，就有獎金。" },
            new EventDef { Id = "night_blackout", Weight = 7, Ok = () => Diner && Story.IsDone("c1_blackout"), Name = "發電機跳電",
                Desc = "電網要到明天才修得好，今晚只能靠手搖發電機和蠟燭營業。\n發電機熄火時爐子會停，要趕快搖起來。不過燭光晚餐的小費 ×1.5。" },
            new EventDef { Id = "crystal_song", Weight = 7, Ok = () => Diner && Story.IsDone("c3_village"), Name = "晶語族的歌聲",
                Desc = "地底傳來很輕很輕的歌聲。咕嚕說，村民們今晚想一起上來吃飯。\n今晚會有很多晶語族客人，小費 ×1.3。" },
            new EventDef { Id = "inspection", Weight = 7, Ok = () => Diner && Story.Chapter >= 2, Name = "地球衛生稽查",
                Desc = "地球的衛生稽查員今晚會透過攝影機看你營業，評分重點是「菜色豐富」。\n今晚端出 5 種不同的菜（馬鈴薯泥也算）就能拿到優良標章。" },
        };

        /// <summary>某一天的事件 id（沒有事件回傳 null）。</summary>
        public static string IdOn(int day)
        {
            if (GameState.Flag("event_day") != day) return null;
            int i = GameState.Flag("event_id") - 1;
            return i >= 0 && i < All.Length ? All[i].Id : null;
        }

        public static EventDef Today
        {
            get
            {
                if (GameState.Flag("event_day") != GameState.Day) return null;
                int i = GameState.Flag("event_id") - 1;
                return i >= 0 && i < All.Length ? All[i] : null;
            }
        }

        public static bool Is(string id) { var t = Today; return t != null && t.Id == id; }

        /// <summary>新的一天開始時呼叫：抽今天的事件（同一天只抽一次）。</summary>
        public static void Roll()
        {
            int day = GameState.Day;
            if (GameState.Flag("event_rolled") == day) return;
            int prev = GameState.Flag("event_day") == day - 1 ? GameState.Flag("event_id") : 0;
            GameState.Flags["event_rolled"] = day;
            GameState.Flags["event_day"] = 0;
            GameState.Flags["event_id"] = 0;
            if (day <= 1) return;
            if (Calendar.Today != null) return; // v0.44：節慶當天沒有隨機事件
            var rng = new System.Random(day * 7919 + GameState.Slot * 104729 + GameState.Money);
            if (rng.NextDouble() > Chance) return;
            // v0.69：照進度抽；最近 6 天發生過的不重複；還沒看過的比較容易抽到
            var w = new int[All.Length];
            int total = 0;
            for (int i = 0; i < All.Length; i++)
            {
                int last = GameState.Flag("evl_" + All[i].Id);
                if (i + 1 == prev || (last > 0 && day - last <= 6) || (All[i].Ok != null && !All[i].Ok()) || !Fits(All[i].Id)) continue;
                w[i] = All[i].Weight * (last == 0 ? 2 : 1);
                total += w[i];
            }
            if (total <= 0) return;
            int pick = rng.Next(total);
            for (int i = 0; i < All.Length; i++)
            {
                pick -= w[i];
                if (pick < 0) { Force(i); return; }
            }
        }

        /// <summary>直接指定今天的事件（測試用；index = -1 取消）。</summary>
        public static void Force(int index)
        {
            GameState.Flags["event_rolled"] = GameState.Day;
            GameState.Flags["event_day"] = index >= 0 ? GameState.Day : 0;
            GameState.Flags["event_id"] = index + 1;
            if (index >= 0) GameState.Flags["evl_" + All[index].Id] = GameState.Day;
            GiveNeighborGift();
            if (Is("thief")) EventActions.ThiefSteals();
        }

        /// <summary>鄰居送菜：當天第一次觸發時，把 3 種食材各 2 份放進冷藏庫。</summary>
        static void GiveNeighborGift()
        {
            if (!Is("neighbor_gift") || GameState.Flag("evt_basket_day") == GameState.Day) return;
            GameState.Flags["evt_basket_day"] = GameState.Day;
            string[] pool = { "potato", "wheat", "tomato", "strawberry", "fungus", "ice" };
            var rng = new System.Random(GameState.Day * 977 + 3);
            for (int k = 0; k < 3; k++)
            {
                var id = pool[rng.Next(pool.Length)];
                GameState.Storage[id] = (GameState.Storage.ContainsKey(id) ? GameState.Storage[id] : 0) + 2;
            }
        }

        // ---- 事件效果（其他系統查詢用）
        public static float SeedPriceMult { get { return (Is("supply_ship") ? 0.7f : 1f) * Calendar.SeedPriceMult; } }
        public static int SeedPrice(CropDef c) { return Mathf.Max(1, Mathf.RoundToInt(c.SeedPrice * SeedPriceMult * Skills.SeedMult)); }
        public static float TipMult { get { return (Is("food_festival") || Is("night_blackout") ? 1.5f : Is("crystal_song") ? 1.3f : 1f) * Calendar.TipMult * Weather.TipMult; } }
        public static float SpawnMult { get { return (Is("food_festival") ? 0.7f : Is("leak") && !FieldTasks.LeaksFixed ? 1.25f : RivalChoice == 1 ? 0.85f : RivalChoice == 2 ? 1.25f : 1f) * Calendar.SpawnMult * Weather.SpawnMult; } }
        public static int ForageBonus { get { return Is("dust_storm") ? 1 : 0; } }
        public static float WalkMult { get { return Is("dust_storm") ? 0.6f : Story.Storm ? 0.8f : 1f; } }
        public static bool ShopClosed { get { return Is("power_outage"); } }
        public static float OreMult { get { return (Is("ore_tremor") ? 1.6f : 1f) * Weather.OreMult; } }
        public static float CrawlerMult { get { return (Is("bug_migration") ? 2f : 1f) * Weather.CrawlerMult; } }
        public static int MeatBonus { get { return Is("bug_migration") ? 1 : 0; } }
        public static float OxygenMult { get { return Is("oxygen_boost") ? 1.25f : 1f; } }
        public static float NightPriceMult { get { return (Is("aurora_night") ? 1.2f : FridgeSale || RivalChoice == 1 ? 0.85f : 1f) * Calendar.PriceMult; } }
        public static bool CriticTonight { get { return Is("critic_booking"); } }

        // ---- v0.69
        /// <summary>今天的事件選了第幾個選項（1 開始；0 = 還沒選或沒得選）。</summary>
        public static int Choice { get { return GameState.Flag("evc_day") == GameState.Day ? GameState.Flag("evc") : 0; } }
        static int RivalChoice { get { return Is("rival_flyer") ? Choice : 0; } }
        /// <summary>冷藏庫故障 → 選了「今晚清冰箱」：菜單多 2 格、菜價 ×0.85，打烊後剩的食材會壞掉一些。</summary>
        public static bool FridgeSale { get { return Is("fridge_broken") && Choice == 2; } }
        public static int MenuBonus { get { return FridgeSale ? 2 : 0; } }
        public static float JetMult { get { return Is("mag_storm") ? 0f : 1f; } }
        public static float GlowMult { get { return Is("glow_tide") ? 2.2f : 1f; } }
        /// <summary>小鍋的齒輪：沒找回來煮很慢，找回來反而比平常快。</summary>
        public static float CookMult { get { return !Is("kettle_sick") ? 1f : FieldTasks.KettleFixed ? 0.8f : 1.6f; } }

        /// <summary>過夜時呼叫：肥料實驗讓有澆水的作物多長一天。</summary>
        public static bool FertilizerLastNight { get { return IdOn(GameState.Day - 1) == "fertilizer"; } }

        // ================================================================ 地表上的事件物件

        /// <summary>WorldPhase 載入地圖後呼叫：依今天的事件在地圖上放東西。</summary>
        public static void SetupWorld(WorldMap map, Transform parent)
        {
            var ev = Today;
            if (ev == null) return;
            var rng = new System.Random(GameState.Day * 31 + 7);
            if (ev.Id == "meteor_shower")
            {
                for (int i = 0; i < 5; i++)
                {
                    Vector2 p;
                    // 一半在西邊荒地、一半在南邊沙地（殖民地圍牆外）
                    var area = i % 2 == 0 ? new Rect(3, 25, 18, 36) : new Rect(3, 3, 46, 16);
                    if (!FindSpot(map, rng, area, out p)) continue;
                    var pk = MakePickup(parent, "Meteor", "Objects/boulder", p, new Color(0.55f, 0.45f, 0.75f), 0.6f);
                    pk.key = "evt_meteor_" + i;
                    pk.label = "撿起隕石";
                    pk.kind = EventPickup.Kind.Meteor;
                    pk.seed = GameState.Day * 13 + i;
                }
            }
            else if (ev.Id == "lost_drone")
            {
                Vector2 p;
                if (FindSpot(map, rng, new Rect(3, 28, 18, 32), out p))
                {
                    var pk = MakePickup(parent, "LostDrone", "Objects/drone", p, Color.white, 0.55f);
                    pk.key = "evt_drone_found";
                    pk.label = "撿起小豆的無人機";
                    pk.kind = EventPickup.Kind.Drone;
                }
            }
        }

        static bool FindSpot(WorldMap map, System.Random rng, Rect area, out Vector2 p)
        {
            for (int t = 0; t < 60; t++)
            {
                p = new Vector2(area.xMin + (float)rng.NextDouble() * area.width, area.yMin + (float)rng.NextDouble() * area.height);
                if (map.IsWall(map.WorldToCell(p))) continue;
                if (Physics2D.OverlapBox(p + new Vector2(0, 0.3f), new Vector2(1.2f, 0.8f), 0f) != null) continue;
                return true;
            }
            p = Vector2.zero;
            return false;
        }

        static EventPickup MakePickup(Transform parent, string name, string sprite, Vector2 pos, Color tint, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WorldArt.Get(sprite);
            sr.color = tint;
            WorldArt.Sort(sr);
            var pk = go.AddComponent<EventPickup>();
            pk.range = 1.2f;
            pk.interactOffset = new Vector2(0, 0.2f);
            return pk;
        }
    }
}
