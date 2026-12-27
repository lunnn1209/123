using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    public class ItemDef
    {
        public string Id, Name, Icon;
        public Color Color;
        public int Price; // 礦物的基本售價（食材為 0）
    }

    public class RecipeDef
    {
        public string Id, Name, Icon;
        public Dictionary<string, int> Needs;
        public int Price;
        public Color Color;
        /// <summary>解鎖條件（null = 一開始就有）與給玩家看的提示。</summary>
        public System.Func<bool> Unlock;
        public string Hint;
        public bool Unlocked { get { return Unlock == null || Unlock(); } }
    }

    public class StaffDef
    {
        public string Id, Name, Desc;
        public int Wage; // 每晚薪水
    }

    public class DecorDef
    {
        public string Id, Name, Desc;
        public int Cost;
        public Dictionary<string, int> Needs;
    }

    public class UpgradeDef
    {
        public string Id, Name, Desc;
        /// <summary>Lv1~Lv4 的數值文字（顯示用）。</summary>
        public string[] Stat;
        /// <summary>從目前等級升到下一級的費用：Costs[0] = Lv1→Lv2。</summary>
        public int[] Costs;
        public Dictionary<string, int>[] Needs;
    }

    public class CropDef
    {
        public string Id, Name, SeedName;
        public int SeedPrice, Days, Regrow, Yield; // Regrow > 0：收成後隔幾天可以再收
    }

    /// <summary>農場的一格土地。</summary>
    public class FarmTile
    {
        public bool Tilled, Watered, Sprinkler;
        public string Crop; // null = 沒種東西
        public int Growth;  // 已經「有澆水地過夜」的天數
    }

    public class BuildingDef
    {
        public string Id, Name, Desc;
        public int Cost;
        public Dictionary<string, int> Needs; // 需要的礦物
        /// <summary>v0.36 開墾：地圖上對應的建築物件名稱（House_diner、Dorm_1…）；null＝蓋在建地格子上的小建築。</summary>
        public string House;
        /// <summary>第幾章才能蓋。</summary>
        public int Chapter = 1;
        /// <summary>要先蓋好哪一棟。</summary>
        public string Requires;
    }

    /// <summary>全域遊戲狀態：金錢、聲望、食材、礦物、裝備等級、殖民地建築，以及所有平衡數值。</summary>
#if UNITY_6000_5_OR_NEWER
    // 靜態資料都是唯讀或在標題畫面手動重設，不需要 Unity 6.5+ 的自動清除
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class GameState
    {
        public static Color Hex(string hex)
        {
            Color c;
            ColorUtility.TryParseHtmlString(hex, out c);
            return c;
        }

        public static readonly ItemDef[] Items =
        {
            // 食材
            new ItemDef { Id = "ice", Name = "冰晶", Color = Hex("#9fe6ff") },
            new ItemDef { Id = "fungus", Name = "火星菇", Color = Hex("#f2804d") },
            new ItemDef { Id = "microbe", Name = "發光微生物", Color = Hex("#73ff99") },
            new ItemDef { Id = "meat", Name = "甲殼肉", Color = Hex("#f2c780") },
            new ItemDef { Id = "pepper", Name = "熔岩辣椒", Color = Hex("#ff6a2a") },
            new ItemDef { Id = "pearl", Name = "深淵珍珠", Color = Hex("#c896ff") },
            // 農作物（農場種的）
            new ItemDef { Id = "potato", Name = "火星馬鈴薯", Color = Hex("#e0b070") },
            new ItemDef { Id = "wheat", Name = "星麥", Color = Hex("#f2d77a") },
            new ItemDef { Id = "tomato", Name = "紅土番茄", Color = Hex("#ff5a4a") },
            new ItemDef { Id = "strawberry", Name = "霜晶草莓", Color = Hex("#ff8ab0") },
            // 礦物（越深越稀有、越硬、越值錢）
            new ItemDef { Id = "iron", Name = "鐵礦", Icon = "icon_iron", Color = Hex("#b8c2d9"), Price = 8 },
            new ItemDef { Id = "copper", Name = "銅礦", Icon = "icon_copper", Color = Hex("#e8925a"), Price = 12 },
            new ItemDef { Id = "titanium", Name = "鈦礦", Icon = "icon_titanium", Color = Hex("#e6f0ff"), Price = 25 },
            new ItemDef { Id = "gold", Name = "金礦", Icon = "icon_gold", Color = Hex("#ffd24a"), Price = 40 },
            new ItemDef { Id = "rare", Name = "稀土結晶", Icon = "icon_rare", Color = Hex("#d68cff"), Price = 80 },
            // 加工品（v0.37：加工機做的，一定是極品；放在最後面，週訂單用索引存，不能插在中間）
            new ItemDef { Id = "sundried", Name = "番茄乾", Color = Hex("#d0503a") },
            new ItemDef { Id = "jam", Name = "草莓果醬", Color = Hex("#ff6a9a") },
            new ItemDef { Id = "pickle", Name = "醃火星菇", Color = Hex("#c8a050") },
            // v0.42 火星生物食材（圖鑑生物身上取得；同樣只能加在最後面）
            new ItemDef { Id = "loin", Name = "沙鼠里肌", Color = Hex("#f2a070") },
            new ItemDef { Id = "claw", Name = "岩蟹鉗", Color = Hex("#e0603a") },
            new ItemDef { Id = "jellyfin", Name = "水母絲", Color = Hex("#9ae6ff") },
            new ItemDef { Id = "frogleg", Name = "菇蛙腿", Color = Hex("#f2a060") },
            new ItemDef { Id = "lizardtail", Name = "蠑螈尾", Color = Hex("#ff6a3a") },
            new ItemDef { Id = "eel", Name = "深淵鰻肉", Color = Hex("#a080ff") },
            // v0.46 釣魚（溫室池塘、荒地冰池；同樣只能加在最後面）
            new ItemDef { Id = "redcarp", Name = "紅鱗鯉", Color = Hex("#ff6a4a") },
            new ItemDef { Id = "trout", Name = "溫室鱒", Color = Hex("#9ad07a") },
            new ItemDef { Id = "koi", Name = "金鱗錦鯉", Color = Hex("#ffd24a") },
            new ItemDef { Id = "icefin", Name = "冰鰭魚", Color = Hex("#9fe6ff") },
            new ItemDef { Id = "shrimp", Name = "霜蝦", Color = Hex("#ffa0b0") },
            new ItemDef { Id = "cod", Name = "晶鱈", Color = Hex("#c8d8ff") },
            // v0.48 火星牧場的產品（同樣只能加在最後面）
            new ItemDef { Id = "marsegg", Name = "甲殼蟲蛋", Color = Hex("#f4e2b8") },
            new ItemDef { Id = "marsmilk", Name = "沙鼠奶", Color = Hex("#fff6e8") },
            new ItemDef { Id = "glowsilk", Name = "螢光絲", Color = Hex("#b8ffd0") },
            // v0.60 餐館的廚餘（拿去餵地底生態艙的生物）
            new ItemDef { Id = "scraps", Name = "廚餘", Color = Hex("#a08a60") },
            // v0.63 第 6～10 章潛點的特產（同樣只能加在最後面）
            new ItemDef { Id = "lakeprawn", Name = "冰湖晶蝦", Color = Hex("#9fe6ff") },
            new ItemDef { Id = "iceberry", Name = "冰莓", Color = Hex("#7fc4ff") },
            new ItemDef { Id = "crystalherb", Name = "晶語香草", Color = Hex("#b8ffd0") },
            new ItemDef { Id = "volcsalt", Name = "火山鹽", Color = Hex("#ffb08a") },
            new ItemDef { Id = "canyonfig", Name = "峽谷沙棗", Color = Hex("#e0904a") },
            new ItemDef { Id = "corehoney", Name = "地心晶蜜", Color = Hex("#d6a0ff") },
        };

        public static readonly string[] FoodIds = { "ice", "fungus", "microbe", "meat", "pepper", "pearl", "potato", "wheat", "tomato", "strawberry", "sundried", "jam", "pickle", "loin", "claw", "jellyfin", "frogleg", "lizardtail", "eel", "redcarp", "trout", "koi", "icefin", "shrimp", "cod", "marsegg", "marsmilk", "glowsilk", "scraps", "lakeprawn", "crystalherb", "volcsalt", "canyonfig", "corehoney", "iceberry" };
        public static readonly string[] MineralIds = { "iron", "copper", "titanium", "gold", "rare" };

        static Dictionary<string, int> Need(params object[] kv) { return N(kv); }
        static int St(string k) { return Flag("stat_" + k); }
        static int Heart(string id) { return Flag("town_fr_" + id); }

        /// <summary>
        /// 食譜（v0.14）：馬鈴薯泥免費（用補給箱裡的太空馬鈴薯粉沖的）、不佔菜單；其他 13 道要解鎖。
        /// 解鎖來源：採集／打倒甲殼蟲、居民信任、蓋建築、下到更深的地層。
        /// </summary>
        public static readonly RecipeDef[] Recipes =
        {
            new RecipeDef { Id = "mash", Name = "太空馬鈴薯泥", Icon = "dish_mash", Needs = new Dictionary<string, int>(), Price = 5, Color = Hex("#f2e08c") },
            new RecipeDef { Id = "bread", Name = "星麥麵包", Icon = "dish_bread", Needs = Need("wheat", 2), Price = 15, Color = Hex("#f2c97a") },
            new RecipeDef { Id = "fries", Name = "火星薯條", Icon = "dish_fries", Needs = Need("potato", 2), Price = 20, Color = Hex("#ffd24a") },
            new RecipeDef { Id = "ramen", Name = "冰晶拉麵", Icon = "dish_ramen", Needs = Need("ice", 2, "fungus", 1), Price = 25, Color = Hex("#99d9ff") },
            new RecipeDef { Id = "grill", Name = "甲殼燒", Icon = "dish_grill", Needs = Need("meat", 1, "ice", 1), Price = 30, Color = Hex("#f28c4d"),
                Unlock = () => Got("meat"), Hint = "取得甲殼肉" },
            new RecipeDef { Id = "risotto", Name = "菇菇燉飯", Icon = "dish_risotto", Needs = Need("fungus", 2, "wheat", 1), Price = 35, Color = Hex("#e8c890"),
                Unlock = () => Heart("farmer") >= 2, Hint = "小禾信任 2" },
            new RecipeDef { Id = "stew", Name = "番茄甲殼燉", Icon = "dish_stew", Needs = Need("tomato", 1, "meat", 1), Price = 40, Color = Hex("#ff6a4a"),
                Unlock = () => Heart("miner") >= 2, Hint = "布洛克信任 2" },
            new RecipeDef { Id = "soup", Name = "星光濃湯", Icon = "dish_soup", Needs = Need("microbe", 1, "fungus", 1, "meat", 1), Price = 55, Color = Hex("#73ffa6"),
                Unlock = () => Has("greenhouse"), Hint = "蓋好菇菇溫室" },
            new RecipeDef { Id = "parfait", Name = "霜晶草莓聖代", Icon = "dish_parfait", Needs = Need("strawberry", 1, "ice", 1), Price = 60, Color = Hex("#ff9ac0"),
                Unlock = () => Has("icemaker"), Hint = "蓋好製冰廠" },
            new RecipeDef { Id = "salad", Name = "微光沙拉", Icon = "dish_salad", Needs = Need("microbe", 1, "tomato", 1, "potato", 1), Price = 65, Color = Hex("#9dff7a"),
                Unlock = () => Heart("scientist") >= 3, Hint = "艾克斯博士信任 3" },
            new RecipeDef { Id = "flatbread", Name = "熔岩烤餅", Icon = "dish_flatbread", Needs = Need("pepper", 1, "wheat", 2), Price = 80, Color = Hex("#ff8a3a"),
                Unlock = () => Got("pepper"), Hint = "在熔岩層採到熔岩辣椒" },
            new RecipeDef { Id = "duo", Name = "冰火雙拼", Icon = "dish_duo", Needs = Need("pepper", 1, "ice", 2, "meat", 1), Price = 105, Color = Hex("#8ad8ff"),
                Unlock = () => Has("refinery") && Got("pepper"), Hint = "蓋好精煉廠＋採過熔岩辣椒" },
            new RecipeDef { Id = "hotpot", Name = "極光火鍋", Icon = "dish_hotpot", Needs = Need("pearl", 1, "pepper", 1, "meat", 1, "fungus", 1), Price = 190, Color = Hex("#ff5a6a"),
                Unlock = () => Got("pearl"), Hint = "在深淵層採到深淵珍珠" },
            new RecipeDef { Id = "feast", Name = "深淵宴席", Icon = "dish_feast", Needs = Need("pearl", 2, "meat", 2, "strawberry", 1, "tomato", 1), Price = 275, Color = Hex("#c896ff"),
                Unlock = () => Flag("boss_kills") >= 1, Hint = "打倒深淵的守護巨獸" },
            // v0.37 加工品料理（拿到加工機就解鎖）
            new RecipeDef { Id = "pancake", Name = "果醬鬆餅", Icon = "dish_pancake", Needs = Need("jam", 1, "wheat", 1, "ice", 1), Price = 70, Color = Hex("#ff9ab8"),
                Unlock = () => Flag("mc_own_jampot") > 0, Hint = "啟用果醬鍋" },
            new RecipeDef { Id = "donburi", Name = "醃菇甲殼丼", Icon = "dish_donburi", Needs = Need("pickle", 1, "potato", 1, "meat", 1), Price = 85, Color = Hex("#e0b060"),
                Unlock = () => Flag("mc_own_pickler") > 0, Hint = "啟用醃漬桶" },
            new RecipeDef { Id = "pizza", Name = "紅土披薩", Icon = "dish_pizza", Needs = Need("sundried", 1, "wheat", 2, "fungus", 1), Price = 95, Color = Hex("#ff7a4a"),
                Unlock = () => Flag("mc_own_dryer") > 0, Hint = "啟用烘乾機" },
            // v0.42 火星生物料理：拿到那種生物的食材就解鎖，第一次上菜有過場
            new RecipeDef { Id = "skewer", Name = "沙鼠香草串", Icon = "dish_skewer", Needs = Need("loin", 1, "potato", 1), Price = 70, Color = Hex("#f2a070"),
                Unlock = () => Got("loin"), Hint = "用電擊網活捉紅沙鼠或火花鼠" },
            new RecipeDef { Id = "gratin", Name = "岩蟹焗烤", Icon = "dish_gratin", Needs = Need("claw", 1, "potato", 1, "ice", 1), Price = 90, Color = Hex("#e0603a"),
                Unlock = () => Got("claw"), Hint = "打倒岩殼蟹或炭甲蟹" },
            new RecipeDef { Id = "jellysalad", Name = "冰晶水母涼拌", Icon = "dish_jellysalad", Needs = Need("jellyfin", 1, "tomato", 1), Price = 85, Color = Hex("#9ae6ff"),
                Unlock = () => Got("jellyfin"), Hint = "抓到冰晶水母" },
            new RecipeDef { Id = "froglegs", Name = "酥炸菇蛙腿", Icon = "dish_froglegs", Needs = Need("frogleg", 1, "fungus", 1, "wheat", 1), Price = 95, Color = Hex("#f2a060"),
                Unlock = () => Got("frogleg"), Hint = "抓到菇菇蛙" },
            new RecipeDef { Id = "lizardgrill", Name = "熔岩蠑螈燒", Icon = "dish_lizardgrill", Needs = Need("lizardtail", 1, "pepper", 1), Price = 130, Color = Hex("#ff6a3a"),
                Unlock = () => Got("lizardtail"), Hint = "抓到熔岩蠑螈" },
            new RecipeDef { Id = "unagi", Name = "深淵鰻魚飯", Icon = "dish_unagi", Needs = Need("eel", 1, "wheat", 1, "pearl", 1), Price = 210, Color = Hex("#a080ff"),
                Unlock = () => Got("eel"), Hint = "抓到深淵鰻" },
            // v0.46 魚料理：釣到那種魚就解鎖
            new RecipeDef { Id = "grillcarp", Name = "辣烤紅鱗鯉", Icon = "dish_grillcarp", Needs = Need("redcarp", 1, "pepper", 1), Price = 80, Color = Hex("#ff6a4a"),
                Unlock = () => Got("redcarp"), Hint = "在溫室池塘釣到紅鱗鯉" },
            new RecipeDef { Id = "trouttoast", Name = "鱒魚星麥燒", Icon = "dish_trouttoast", Needs = Need("trout", 1, "wheat", 1), Price = 75, Color = Hex("#9ad07a"),
                Unlock = () => Got("trout"), Hint = "在溫室池塘釣到溫室鱒" },
            new RecipeDef { Id = "koisashimi", Name = "金鱗錦鯉刺身", Icon = "dish_koisashimi", Needs = Need("koi", 1, "ice", 1), Price = 220, Color = Hex("#ffd24a"),
                Unlock = () => Got("koi"), Hint = "在溫室池塘釣到金鱗錦鯉（很稀有）" },
            new RecipeDef { Id = "icefinsashimi", Name = "冰鰭生魚片", Icon = "dish_icefinsashimi", Needs = Need("icefin", 1, "ice", 1), Price = 90, Color = Hex("#9fe6ff"),
                Unlock = () => Got("icefin"), Hint = "在荒地冰池釣到冰鰭魚" },
            new RecipeDef { Id = "shrimpsoup", Name = "霜蝦番茄湯", Icon = "dish_shrimpsoup", Needs = Need("shrimp", 1, "tomato", 1), Price = 85, Color = Hex("#ffa0b0"),
                Unlock = () => Got("shrimp"), Hint = "在荒地冰池釣到霜蝦" },
            new RecipeDef { Id = "codpot", Name = "晶鱈雪花鍋", Icon = "dish_codpot", Needs = Need("cod", 1, "potato", 1, "fungus", 1), Price = 230, Color = Hex("#c8d8ff"),
                Unlock = () => Got("cod"), Hint = "在荒地冰池釣到晶鱈（很稀有）" },
            // ---- v0.48 牧場料理
            new RecipeDef { Id = "omelet", Name = "火星番茄歐姆蛋", Icon = "dish_omelet", Needs = Need("marsegg", 1, "tomato", 1), Price = 90, Color = Hex("#ffd27a"),
                Unlock = () => Got("marsegg"), Hint = "在地底生態艙養火星甲殼蟲，收到甲殼蟲蛋" },
            new RecipeDef { Id = "milkpudding", Name = "沙鼠奶布丁", Icon = "dish_milkpudding", Needs = Need("marsmilk", 1, "strawberry", 1), Price = 85, Color = Hex("#fff0d8"),
                Unlock = () => Got("marsmilk"), Hint = "在地底生態艙養紅沙鼠或霜跳兔，收到沙鼠奶" },
            new RecipeDef { Id = "eggmilkcake", Name = "地底蛋奶鬆餅", Icon = "dish_eggmilkcake", Needs = Need("marsegg", 1, "marsmilk", 1, "wheat", 1), Price = 170, Color = Hex("#ffe0a0"),
                Unlock = () => Got("marsegg") && Got("marsmilk"), Hint = "生態艙同時收到甲殼蟲蛋和沙鼠奶" },
            new RecipeDef { Id = "glowcandy", Name = "螢光絲棉花糖", Icon = "dish_glowcandy", Needs = Need("glowsilk", 1, "jam", 1), Price = 140, Color = Hex("#b8ffd0"),
                Unlock = () => Got("glowsilk"), Hint = "在地底生態艙養螢光蛾，收到螢光絲" },
            // ---- v0.63 潛點特產料理
            new RecipeDef { Id = "prawnnoodle", Name = "晶蝦冰湖麵", Icon = "dish_prawnnoodle", Needs = Need("lakeprawn", 1, "wheat", 1, "ice", 1), Price = 150, Color = Hex("#9fe6ff"),
                Unlock = () => Got("lakeprawn"), Hint = "在北極冰下湖撿到冰湖晶蝦" },
            new RecipeDef { Id = "berrysorbet", Name = "冰莓雪酪", Icon = "dish_berrysorbet", Needs = Need("iceberry", 1, "ice", 1), Price = 155, Color = Hex("#7fc4ff"),
                Unlock = () => Got("iceberry"), Hint = "種出冰莓（第 6 章從北極冰下湖帶回種子）" },
            new RecipeDef { Id = "herbflatbread", Name = "晶語香草烤餅", Icon = "dish_herbflatbread", Needs = Need("crystalherb", 1, "wheat", 1, "microbe", 1), Price = 160, Color = Hex("#b8ffd0"),
                Unlock = () => Got("crystalherb"), Hint = "在晶語族古代神殿撿到晶語香草" },
            new RecipeDef { Id = "saltgrill", Name = "火山鹽烤甲殼", Icon = "dish_saltgrill", Needs = Need("volcsalt", 1, "meat", 1, "pepper", 1), Price = 175, Color = Hex("#ff9a6a"),
                Unlock = () => Got("volcsalt"), Hint = "在奧林帕斯熔岩管撿到火山鹽" },
            // v0.71 第 9、10 章
            new RecipeDef { Id = "stormstew", Name = "沙暴大鍋湯", Icon = "dish_stormstew", Needs = Need("potato", 1, "wheat", 1, "ice", 1), Price = 145, Color = Hex("#e8a860"),
                Unlock = () => Story.Reached("c9_stew"), Hint = "第 9 章，沙暴裡大家湊食材的那一天" },
            new RecipeDef { Id = "ancestorsoup", Name = "祖先的湯", Icon = "dish_ancestorsoup", Needs = Need("crystalherb", 1, "microbe", 1, "ice", 1), Price = 240, Color = Hex("#a8f0d8"),
                Unlock = () => Story.Reached("c10_soup"), Hint = "第 10 章，長老帶著那支湯匙來的那一天" },
            new RecipeDef { Id = "figcake", Name = "沙棗蜜糕", Icon = "dish_figcake", Needs = Need("canyonfig", 1, "wheat", 1, "strawberry", 1), Price = 165, Color = Hex("#e0904a"),
                Unlock = () => Got("canyonfig"), Hint = "在水手谷峽谷撿到峽谷沙棗" },
            new RecipeDef { Id = "planetfeast", Name = "兩顆星球的餐桌", Icon = "dish_planetfeast", Needs = Need("lakeprawn", 1, "crystalherb", 1, "volcsalt", 1, "canyonfig", 1, "corehoney", 1), Price = 520, Color = Hex("#ffd24a"),
                Unlock = () => Got("corehoney"), Hint = "在地心洞窟撿到地心晶蜜（要五個潛點的特產）" },
        };

        /// <summary>每晚菜單能放幾道（馬鈴薯泥不算）：4（v0.68，原本 3），蓋餐館擴建 +1，星際通訊塔 +1。</summary>
        public static int MenuSlots { get { return 4 + (Has("expand") ? 1 : 0) + (Has("tower") ? 1 : 0) + Flag("menu_bonus") + Skills.MenuBonus + DailyEvents.MenuBonus; } }

        /// <summary>找出剛解鎖、還沒通知過的食譜，並記下已通知。</summary>
        public static List<RecipeDef> NewRecipes()
        {
            var list = new List<RecipeDef>();
            foreach (var r in Recipes)
            {
                if (r.Unlock == null || !r.Unlocked || Flag("rcp_" + r.Id) > 0) continue;
                Flags["rcp_" + r.Id] = 1;
                list.Add(r);
            }
            return list;
        }

        public const int MashDefault = 6;
        /// <summary>v0.81：免費的馬鈴薯泥只能墊檔，要賺錢就要帶食材回來；要比份數的特別夜會多給 8 份。</summary>
        public static int MashMax { get { var q = Story.NightQuest(); return 8 + (q != null && q.NightServed ? 8 : 0); } }

        // ------------------------------------------------------------ 農場
        public static readonly CropDef[] Crops =
        {
            new CropDef { Id = "wheat", Name = "星麥", SeedName = "星麥種子", SeedPrice = 10, Days = 2, Regrow = 0, Yield = 3 },
            new CropDef { Id = "potato", Name = "火星馬鈴薯", SeedName = "馬鈴薯種子", SeedPrice = 15, Days = 3, Regrow = 0, Yield = 3 },
            new CropDef { Id = "tomato", Name = "紅土番茄", SeedName = "番茄種子", SeedPrice = 30, Days = 4, Regrow = 2, Yield = 2 },
            new CropDef { Id = "strawberry", Name = "霜晶草莓", SeedName = "草莓種子", SeedPrice = 60, Days = 6, Regrow = 3, Yield = 3 },
            new CropDef { Id = "iceberry", Name = "冰莓", SeedName = "冰莓種子", SeedPrice = 90, Days = 3, Regrow = 2, Yield = 2 }, // v0.70 第 6 章
        };
        /// <summary>舊版（v0.6 以前）10×6 農場在新世界地圖上的左下角，讀舊存檔時用。</summary>
        public static readonly Vector2Int LegacyFarmOrigin = new Vector2Int(9, 7);
        public const int LegacyFarmW = 10, LegacyFarmH = 6;

        // v0.12 起農場搬進殖民地東邊，分成兩塊農田
        public static readonly Vector2Int FarmAOrigin = new Vector2Int(56, 32), FarmASize = new Vector2Int(8, 13);
        public static readonly Vector2Int FarmBOrigin = new Vector2Int(65, 52), FarmBSize = new Vector2Int(11, 9);

        // v0.35 起農場搬到東門外的「溫室農場」（世界座標 x 681~734、y 1~36 的一大片草地）
        public static readonly Vector2Int GreenhouseOrigin = new Vector2Int(681, 1);

        /// <summary>舊存檔：把殖民地裡兩塊農田上的土、作物、灑水器原樣搬進溫室農場（只做一次）。</summary>
        public static void MigrateFarmToGreenhouse()
        {
            if (Flag("farm_gh") == 1) return;
            Flags["farm_gh"] = 1;
            var moved = new Dictionary<Vector2Int, FarmTile>();
            foreach (var kv in Farm)
            {
                var c = kv.Key;
                var da = c - FarmAOrigin; var db = c - FarmBOrigin;
                if (da.x >= 0 && da.y >= 0 && da.x < FarmASize.x && da.y < FarmASize.y) c = GreenhouseOrigin + new Vector2Int(3, 8) + da;
                else if (db.x >= 0 && db.y >= 0 && db.x < FarmBSize.x && db.y < FarmBSize.y) c = GreenhouseOrigin + new Vector2Int(13, 8) + db;
                moved[c] = kv.Value;
            }
            Farm = moved;
        }
        // v0.8 ~ v0.11 的農場（18×11，原點 9,7）
        public static readonly Vector2Int OldFarmOrigin = new Vector2Int(9, 7), OldFarmSize = new Vector2Int(18, 11);

        /// <summary>把舊地圖農場上的格子搬到新農田（依序填滿 A 再填 B）。不在舊農場裡的格子原樣回傳。</summary>
        public static Vector2Int MigrateFarmCell(Vector2Int c)
        {
            var d = c - OldFarmOrigin;
            if (d.x < 0 || d.y < 0 || d.x >= OldFarmSize.x || d.y >= OldFarmSize.y) return c;
            int k = d.x + d.y * OldFarmSize.x;
            int na = FarmASize.x * FarmASize.y;
            if (k < na) return FarmAOrigin + new Vector2Int(k % FarmASize.x, k / FarmASize.x);
            k -= na;
            return FarmBOrigin + new Vector2Int(k % FarmBSize.x, Mathf.Min(k / FarmBSize.x, FarmBSize.y - 1));
        }
        public const int MaxEnergy = 100, MaxWater = 20;
        public const int TillCost = 2, WaterCost = 1;
        public const int SprinklerPrice = 40;
        public static readonly Dictionary<string, int> SprinklerNeeds = new Dictionary<string, int> { { "copper", 2 }, { "iron", 1 } };

        /// <summary>農地：只記錄有動過的格子（翻過土、種了東西、放了灑水器）。鍵 = 世界地圖上的格子座標。</summary>
        public static Dictionary<Vector2Int, FarmTile> Farm = new Dictionary<Vector2Int, FarmTile>();

        public static FarmTile FarmAt(Vector2Int c)
        {
            FarmTile t;
            return Farm.TryGetValue(c, out t) ? t : null;
        }

        public static FarmTile FarmAtOrNew(Vector2Int c)
        {
            FarmTile t;
            if (!Farm.TryGetValue(c, out t)) { t = new FarmTile(); Farm[c] = t; }
            return t;
        }

        /// <summary>格子變回空地時移除（存檔比較小）。</summary>
        public static void FarmCleanup(Vector2Int c)
        {
            var t = FarmAt(c);
            if (t != null && !t.Tilled && !t.Sprinkler && t.Crop == null) Farm.Remove(c);
        }
        public static Dictionary<string, int> Seeds = new Dictionary<string, int>();
        public static int Sprinklers; // 背包裡還沒放下的灑水器
        public static int Energy, Water;

        /// <summary>v0.70：冰莓種子已經帶回來了（種子攤開始賣）。</summary>
        public static bool IceberryKnown { get { return Story.IsDone("c6_seed") || (Seeds.ContainsKey("iceberry") && Seeds["iceberry"] > 0); } }
        public static CropDef Crop(string id) { return Crops.First(x => x.Id == id); }

        public static bool IsMature(FarmTile t)
        {
            return t.Crop != null && t.Growth >= Crop(t.Crop).Days;
        }

        /// <summary>作物外觀階段 0~3（3 = 可收成）。</summary>
        public static int Stage(FarmTile t)
        {
            var c = Crop(t.Crop);
            if (t.Growth >= c.Days) return 3;
            if (t.Growth == 0) return 0;
            return t.Growth * 2 < c.Days ? 1 : 2;
        }

        /// <summary>
        /// 過夜：當天有澆水的作物成長一天；水乾掉；早上灑水器幫四周澆水；體力與水壺回滿。
        /// </summary>
        public static void AdvanceFarmDay()
        {
            foreach (var t in Farm.Values)
            {
                if (t.Crop != null && t.Watered && !IsMature(t)) t.Growth++;
                // 隨機事件「小禾的肥料實驗」：有澆水的作物多長一天
                if (t.Crop != null && t.Watered && !IsMature(t) && DailyEvents.FertilizerLastNight) t.Growth++;
                t.Watered = false;
            }
            var dirs = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            foreach (var kv in Farm.ToList())
            {
                if (!kv.Value.Sprinkler) continue;
                foreach (var d in dirs)
                {
                    var n = FarmAt(kv.Key + d);
                    if (n != null && n.Tilled) n.Watered = true;
                }
            }
            Energy = MaxEnergy;
            Water = MaxWater;
        }

        static Dictionary<string, int> N(params object[] kv)
        {
            var d = new Dictionary<string, int>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = (int)kv[i + 1];
            return d;
        }

        /// <summary>裝備升級：4 種 × 4 級（等級存 0~3，顯示成 Lv1~Lv4）。數值偏輕鬆，之後再平衡。</summary>
        public static readonly UpgradeDef[] Upgrades =
        {
            new UpgradeDef { Id = "tank", Name = "氧氣罐", Desc = "氧氣上限；Lv2 起不怕冰窟層的寒氣",
                Stat = Pacing.Oxygen.Select(x => (int)x + " 秒").ToArray(),
                Costs = new[] { 200, 2200, 9000, 14000, 20000, 28000, 38000 },
                Needs = new[] { N("iron", 4), N("copper", 6, "titanium", 3), N("gold", 4, "rare", 2), N("gold", 4, "rare", 2), N("gold", 6, "rare", 3), N("gold", 8, "rare", 4), N("gold", 10, "rare", 6) } },
            new UpgradeDef { Id = "drill", Name = "採礦雷射", Desc = "挖掘與攻擊速度；Lv2 挖得動鈦、Lv3 挖得動金和稀土",
                Stat = new[] { "1 倍", "1.5 倍", "2 倍", "3 倍", "3.5 倍", "4 倍", "4.5 倍", "5 倍" },
                Costs = new[] { 260, 2600, 10000, 15500, 22000, 30000, 40000 },
                Needs = new[] { N("iron", 5, "copper", 2), N("copper", 4, "titanium", 4), N("titanium", 4, "gold", 5), N("gold", 4, "rare", 2), N("gold", 6, "rare", 3), N("gold", 8, "rare", 4), N("gold", 10, "rare", 6) } },
            new UpgradeDef { Id = "suit", Name = "太空衣", Desc = "耐熱／耐壓；Lv2 擋孢子、Lv3 熔岩層、Lv4 深淵層，之後減少受到的傷害",
                Stat = new[] { "0", "30", "60", "100", "130", "160", "200", "250" },
                Costs = new[] { 240, 2800, 11000, 14000, 20000, 28000, 38000 },
                Needs = new[] { N("iron", 3, "copper", 3), N("titanium", 3, "gold", 1), N("gold", 4, "rare", 2), N("gold", 4, "rare", 2), N("gold", 6, "rare", 3), N("gold", 8, "rare", 4), N("gold", 10, "rare", 6) } },
            new UpgradeDef { Id = "bag", Name = "採集背包", Desc = "背包容量",
                Stat = Pacing.Bag.Select(x => x + " 格").ToArray(),
                Costs = new[] { 160, 1500, 6000, 10000, 14000, 19000, 26000 },
                Needs = new[] { N("iron", 3), N("copper", 5), N("titanium", 4, "gold", 2), N("gold", 3, "rare", 1), N("gold", 4, "rare", 2), N("gold", 6, "rare", 3), N("gold", 8, "rare", 4) } },
        };
        public const int MaxLevel = 7;

        /// <summary>殖民地建築：花錢＋礦物蓋，蓋好永久生效，也會出現在地表上。</summary>
        public static readonly BuildingDef[] Buildings =
        {
            // ---- v0.36 開墾：一開始只有著陸艙，下面這些都要自己蓋，蓋好才會出現在地圖上
            new BuildingDef { Id = "diner", Name = "火星餐館", Desc = "晚上開店的地方。蓋好才能營業", Cost = 40, House = "House_diner",
                Needs = new Dictionary<string, int> { { "iron", 3 } } },
            new BuildingDef { Id = "farm", Name = "溫室農場", Desc = "東門外的大溫室，整片草地都能種", Cost = 80, House = "House_farm", Requires = "diner",
                Needs = new Dictionary<string, int> { { "iron", 5 } } },
            new BuildingDef { Id = "supply", Name = "補給站", Desc = "裝備升級、雇員工、研發料理的地方", Cost = 150, House = "House_supply", Requires = "diner",
                Needs = new Dictionary<string, int> { { "iron", 7 }, { "copper", 2 } } },
            new BuildingDef { Id = "dorm1", Name = "宿舍 A", Desc = "給移民住的宿舍艙", Cost = 300, House = "Dorm_1", Requires = "supply",
                Needs = new Dictionary<string, int> { { "iron", 9 }, { "copper", 4 } } },
            new BuildingDef { Id = "dorm2", Name = "宿舍 B", Desc = "兩間宿舍蓋好，移民船就能降落", Cost = 450, House = "Dorm_2", Requires = "dorm1",
                Needs = new Dictionary<string, int> { { "iron", 12 }, { "copper", 6 } } },
            new BuildingDef { Id = "command", Name = "指揮中心", Desc = "莉亞指揮官的辦公室", Cost = 900, House = "House_command", Chapter = 2,
                Needs = new Dictionary<string, int> { { "iron", 14 }, { "copper", 8 } } },
            new BuildingDef { Id = "dorm3", Name = "宿舍 C", Desc = "讓礦工和送餐機器人搬進來", Cost = 1700, House = "Dorm_3", Chapter = 2, Requires = "dorm2",
                Needs = new Dictionary<string, int> { { "iron", 14 }, { "copper", 10 }, { "titanium", 5 } } },
            new BuildingDef { Id = "workshop", Name = "工作坊", Desc = "工程師的工作室", Cost = 2200, House = "House_workshop", Chapter = 3,
                Needs = new Dictionary<string, int> { { "iron", 14 }, { "copper", 12 }, { "titanium", 8 } } },
            new BuildingDef { Id = "lab", Name = "生物實驗室", Desc = "科學家的研究室", Cost = 2800, House = "House_lab", Chapter = 3,
                Needs = new Dictionary<string, int> { { "copper", 14 }, { "titanium", 12 } } },
            new BuildingDef { Id = "hydro", Name = "水耕溫室", Desc = "每天產出隨機作物 ×" + Automation.HydroYield, Cost = 2400, House = "House_greenhouse_a", Chapter = 3,
                Needs = new Dictionary<string, int> { { "iron", 12 }, { "copper", 10 }, { "titanium", 6 } } },
            new BuildingDef { Id = "ranch", Name = "地底生態艙", Desc = "養地底活捉的生物，用餐館的廚餘餵牠們，每天產出蛋、奶、絲", Cost = 2400, Chapter = 3,
                Needs = new Dictionary<string, int> { { "iron", 12 }, { "copper", 10 }, { "titanium", 6 } } },
            new BuildingDef { Id = "school", Name = "生態學校", Desc = "給殖民地孩子上課的圓頂", Cost = 13000, House = "House_greenhouse_b", Chapter = 5,
                Needs = new Dictionary<string, int> { { "titanium", 14 }, { "gold", 14 }, { "rare", 4 } } },
            // ---- 建地格子上的小建築（原本就有）
            new BuildingDef { Id = "greenhouse", Name = "菇菇溫室", Desc = "每天收成火星菇 ×" + Automation.GreenhouseYield, Cost = 600, Chapter = 2,
                Needs = new Dictionary<string, int> { { "iron", 8 }, { "copper", 6 } } },
            new BuildingDef { Id = "icemaker", Name = "製冰廠", Desc = "每天產出冰晶 ×" + Automation.IceYield, Cost = 1200, Chapter = 2,
                Needs = new Dictionary<string, int> { { "iron", 10 }, { "copper", 12 } } },
            new BuildingDef { Id = "o2plant", Name = "氧氣工廠", Desc = "出艙氧氣上限 +20 秒", Cost = 2300, Chapter = 2,
                Needs = new Dictionary<string, int> { { "iron", 12 }, { "copper", 8 }, { "titanium", 8 } } },
            new BuildingDef { Id = "refinery", Name = "礦石精煉廠", Desc = "礦物售價 ×1.5", Cost = 3500, Chapter = 3,
                Needs = new Dictionary<string, int> { { "copper", 14 }, { "titanium", 12 }, { "gold", 2 } } },
            new BuildingDef { Id = "expand", Name = "餐館擴建", Desc = "多一張桌子（座位 6→8），小費 ×1.25", Cost = 6500, Chapter = 4,
                Needs = new Dictionary<string, int> { { "iron", 16 }, { "titanium", 12 }, { "gold", 8 } } },
            new BuildingDef { Id = "tower", Name = "星際通訊塔", Desc = "客人來得更快，出餐聲望 +2", Cost = 10000, Chapter = 4,
                Needs = new Dictionary<string, int> { { "titanium", 14 }, { "gold", 12 }, { "rare", 6 } } },
            // ---- v0.50 自動化後期設備
            new BuildingDef { Id = "harvestbot", Name = "自動收成機器人", Desc = "每天早上收成熟的作物，並幫有種東西的田澆水", Cost = 5000, Chapter = 3,
                Needs = new Dictionary<string, int> { { "iron", 14 }, { "copper", 12 }, { "titanium", 10 } } },
            new BuildingDef { Id = "drone", Name = "採礦無人機", Desc = "每天早上帶回礦物；架得越深的中繼信標，帶回的礦越好", Cost = 7500, Chapter = 4,
                Needs = new Dictionary<string, int> { { "copper", 14 }, { "titanium", 12 }, { "gold", 6 } } },
            new BuildingDef { Id = "servebot", Name = "自動送餐車", Desc = "軌道小車：晚上出餐台有菜就自動送給客人（可以跟服務生一起用）", Cost = 6500, Chapter = 4,
                Needs = new Dictionary<string, int> { { "copper", 14 }, { "titanium", 10 }, { "gold", 5 } } },
        };

        public static int Day = 1;
        public static int Money;
        public static int Reputation;
        public static bool GoalReached;
        public static Dictionary<string, int> Storage = new Dictionary<string, int>();
        public static Dictionary<string, int> Minerals = new Dictionary<string, int>();
        public static Dictionary<string, int> Levels = new Dictionary<string, int>();
        public static HashSet<string> Built = new HashSet<string>();
        /// <summary>目前使用的存檔欄位（0~2）。</summary>
        public static int Slot;
        /// <summary>累計遊玩秒數（暫停時不算）。</summary>
        public static float PlayTime;
        /// <summary>劇情／任務進度旗標（v0.7 起使用）。</summary>
        public static Dictionary<string, int> Flags = new Dictionary<string, int>();
        public static int Flag(string k) { int v; return Flags.TryGetValue(k, out v) ? v : 0; }

        static GameState()
        {
            Reset();
        }

        public static void Reset()
        {
            Day = 1;
            Money = StartMoney;
            Reputation = 0;
            GoalReached = false;
            Storage = new Dictionary<string, int>();
            foreach (var id in FoodIds) Storage[id] = 0;
            Minerals = new Dictionary<string, int>();
            foreach (var id in MineralIds) Minerals[id] = 0;
            Minerals["iron"] = 3; // v0.81：先送到的材料，第一天早上就能蓋餐館
            Levels = new Dictionary<string, int> { { "tank", 0 }, { "drill", 0 }, { "suit", 0 }, { "bag", 0 } };
            Built = new HashSet<string>();
            PlayTime = 0;
            Flags = new Dictionary<string, int> { { "beacons", 2 }, { "torches", 20 }, { "torch_init", 1 }, { "farm_gh", 1 }, { "colony_v36", 1 }, { "nets", 5 }, { "net_init", 1 } }; // 開局送 2 個返回信標、20 支火把
            Farm = new Dictionary<Vector2Int, FarmTile>();
            // 開局送一些種子
            Seeds = new Dictionary<string, int> { { "wheat", 4 }, { "potato", 6 }, { "tomato", 0 }, { "strawberry", 0 }, { "iceberry", 0 } };
            Sprinklers = 0;
            Energy = MaxEnergy;
            Water = MaxWater;
        }

        public static bool Has(string building) { return Built.Contains(building); }
        public static bool IsMineral(string id) { return MineralIds.Contains(id); }

        public static int Lv(string id) { int v; Levels.TryGetValue(id, out v); return Mathf.Clamp(v, 0, MaxLevel); }
        static readonly float[] DRILL = { 1f, 1.5f, 2f, 3f, 3.5f, 4f, 4.5f, 5f };
        static readonly int[] SUIT = { 0, 30, 60, 100, 130, 160, 200, 250 };
        public static float MaxOxygen { get { return Pacing.Oxygen[Lv("tank")] + (Has("o2plant") ? 20f : 0f) + Village.OxygenBonus; } }
        public static float DrillPower { get { return DRILL[Lv("drill")]; } }
        /// <summary>雷射等級 0~3：決定挖得動哪些礦（鈦 1、金與稀土 2）。</summary>
        public static int DrillTier { get { return Lv("drill"); } }
        /// <summary>太空衣耐熱／耐壓值 0 / 30 / 60 / 100。</summary>
        public static int SuitRating { get { return SUIT[Lv("suit")]; } }
        public static int BagCapacity { get { return Pacing.Bag[Lv("bag")]; } }
        // ------------------------------------------------------------ 餐館經營（v0.15）
        public static readonly StaffDef[] Staff =
        {
            new StaffDef { Id = "waiter", Name = "服務生", Desc = "出餐台上有客人點的菜，會自動幫你上菜", Wage = 30 },
            new StaffDef { Id = "cook", Name = "廚助", Desc = "煮得快 35%，快焦的時候幫你起鍋", Wage = 60 },
            new StaffDef { Id = "gatherer", Name = "採集員", Desc = "每天早上帶回 3 份食材", Wage = 50 },
        };

        public static readonly DecorDef[] Decor =
        {
            new DecorDef { Id = "plant", Name = "火星植栽", Desc = "小費 +6%、客人耐心 +8%", Cost = 500, Needs = N("iron", 2) },
            new DecorDef { Id = "lamp", Name = "霓虹燈飾", Desc = "小費 +6%、客人耐心 +8%", Cost = 700, Needs = N("iron", 3, "copper", 2) },
            new DecorDef { Id = "mural", Name = "星空壁畫", Desc = "小費 +6%、客人耐心 +8%", Cost = 1500, Needs = N("copper", 4, "titanium", 1) },
            new DecorDef { Id = "jukebox", Name = "太空點唱機", Desc = "小費 +6%、客人耐心 +8%", Cost = 2500, Needs = N("titanium", 2, "gold", 1) },
            new DecorDef { Id = "tables", Name = "加開一桌", Desc = "座位 +2", Cost = 4000, Needs = N("iron", 8, "titanium", 3) },
            // 豪華裝潢（後期花錢出口，v0.18）
            new DecorDef { Id = "chandelier", Name = "水晶吊燈", Desc = "豪華裝潢：小費 +6%、客人耐心 +8%", Cost = 6000, Needs = N("gold", 3, "rare", 1) },
            new DecorDef { Id = "aquarium", Name = "全息水族箱", Desc = "豪華裝潢：小費 +6%、客人耐心 +8%", Cost = 8000, Needs = N("titanium", 4, "gold", 2) },
            new DecorDef { Id = "pearlbar", Name = "深淵珍珠吧台", Desc = "豪華裝潢：小費 +6%、客人耐心 +8%", Cost = 12000, Needs = N("gold", 4, "rare", 2) },
            new DecorDef { Id = "stage", Name = "星際樂團舞台", Desc = "豪華裝潢：小費 +6%、客人耐心 +8%", Cost = 18000, Needs = N("gold", 5, "rare", 3) },
        };

        // ------------------------------------------------------------ 料理研發與員工進修（v0.18）
        public const int MaxDishLevel = 9; // Lv1 ~ Lv10
        /// <summary>開局資金（v0.19：讓第一天就能買種子）。</summary>
        public const int StartMoney = 100;
        /// <summary>新手保護：前幾天冰窟沒有寒氣、氧氣用完不掉東西。</summary>
        public const int GraceDays = 3;
        public static bool Grace { get { return Day <= GraceDays; } }

        /// <summary>返回信標（v0.23）：地底按 R 直接傳回氣閘，東西不會掉。</summary>
        public const int BeaconPrice = 30;
        public static int Beacons { get { return Flag("beacons"); } set { Flags["beacons"] = Mathf.Max(0, value); } }

        /// <summary>火把（v0.33）：地底一片漆黑，要自己插火把照明。10 支 $10。</summary>
        public const int TorchPrice = 10;
        public static int Torches { get { return Flag("torches"); } set { Flags["torches"] = Mathf.Max(0, value); } }

        /// <summary>東西大概值多少（背包滿時決定丟哪個、訂單報酬都用這個）。</summary>
        public static int ItemValue(string id)
        {
            if (IsMineral(id)) return Item(id).Price;
            switch (id)
            {
                case "pepper": case "iceberry": return 35;
                case "lakeprawn": case "crystalherb": case "volcsalt": case "canyonfig": return 45;
                case "corehoney": return 70;
                case "sundried": return 30;
                case "jam": return 35;
                case "pickle": return 25;
                case "pearl": return 60;
                case "meat": case "microbe": case "strawberry": return 18;
                default: return 10;
            }
        }

        /// <summary>預估今晚會來幾位客人（給備菜畫面、自動配菜用）。</summary>
        public static int ExpectedGuests
        {
            get
            {
                float interval = Pacing.SpawnAvg * Pacing.RushAverage * Pacing.RepSpawn(Reputation) * SpawnMult;
                float n = Mathf.Min(Pacing.NightLength / interval, Seats * Pacing.NightLength / 16f);
                return Mathf.Max(4, Mathf.RoundToInt(n));
            }
        }

        /// <summary>拿到過或現在有這個食材（解鎖食譜用）。</summary>
        static bool Got(string id) { return St("got_" + id) >= 1 || (Storage.ContainsKey(id) && Storage[id] > 0); }
        public static int DishLevel(string id) { return Flag("dish_lv_" + id); }
        /// <summary>研發後的售價：每級 +15%（Lv10 = 2.35 倍）。</summary>
        public static int DishPriceAt(RecipeDef r, int lv) { return Mathf.RoundToInt(r.Price * (1f + 0.15f * lv) * Skills.DishMult); }
        public static int DishPrice(RecipeDef r) { return DishPriceAt(r, DishLevel(r.Id)); }
        /// <summary>研發費用：越高級越貴（約每級 ×1.45），貴的菜研發也貴。</summary>
        public static int ResearchCost(RecipeDef r)
        {
            int lv = DishLevel(r.Id);
            if (lv >= MaxDishLevel) return 0;
            float c = Mathf.Max(150f * Mathf.Pow(1.5f, lv), r.Price * 8f * Mathf.Pow(1.45f, lv));
            return Mathf.RoundToInt(c / 50f) * 50;
        }
        public static bool Research(string id)
        {
            var r = Recipe(id);
            int c = ResearchCost(r);
            if (DishLevel(id) >= MaxDishLevel || Money < c) return false;
            Money -= c;
            Flags["dish_lv_" + id] = DishLevel(id) + 1;
            return true;
        }

        public static readonly Dictionary<string, int> TrainCost = new Dictionary<string, int> { { "waiter", 700 }, { "cook", 900 }, { "gatherer", 800 } };
        public static readonly Dictionary<string, string> TrainDesc = new Dictionary<string, string>
        {
            { "waiter", "上菜間隔 1.5 秒 → 0.9 秒" }, { "cook", "烹飪時間 -35% → -50%" }, { "gatherer", "每天帶回 3 份 → 5 份" },
        };
        public static bool Trained(string id) { return Flag("train_" + id) > 0; }
        public static bool Train(string id)
        {
            if (!Hired(id) || Trained(id) || Money < TrainCost[id]) return false;
            Money -= TrainCost[id];
            Flags["train_" + id] = 1;
            return true;
        }

        public static bool Hired(string id) { return Flag("staff_" + id) > 0; }
        public static int Wages { get { return Staff.Where(x => Hired(x.Id)).Sum(x => x.Wage); } }
        public static bool OwnsDecor(string id) { return Flag("decor_" + id) > 0; }
        public static int DecorCount { get { return Decor.Count(d => d.Id != "tables" && OwnsDecor(d.Id)); } }

        public static bool CanBuyDecor(string id)
        {
            var d = Decor.First(x => x.Id == id);
            if (OwnsDecor(id) || Money < d.Cost) return false;
            return d.Needs.All(kv => Minerals[kv.Key] >= kv.Value);
        }

        public static bool BuyDecor(string id)
        {
            if (!CanBuyDecor(id)) return false;
            var d = Decor.First(x => x.Id == id);
            Money -= d.Cost;
            foreach (var kv in d.Needs) Minerals[kv.Key] -= kv.Value;
            Flags["decor_" + id] = 1;
            return true;
        }

        /// <summary>餐館星等 1~5：用聲望換算（門檻偏輕鬆）。</summary>
        public static readonly int[] StarAt = { 0, 100, 350, 900, 1800 };
        public static int Stars { get { int n = 0; foreach (var t in StarAt) if (Reputation >= t) n++; return Mathf.Max(1, n); } }
        public static string StarText { get { return new string('★', Stars) + new string('☆', 5 - Stars) + (Fame > 0 ? " 名店 " + Fame + " 級" : ""); } }
        /// <summary>v0.72 名店等級：五顆星之後，聲望繼續累積，每升一級菜價 +2%（聲望掉了也會降級）。</summary>
        public static readonly int[] FameAt = { 2600, 3500, 4500, 5600, 6800, 8100, 9500, 11000, 12600, 14300 };
        public static int Fame { get { int n = 0; foreach (var t in FameAt) if (Reputation >= t) n++; return n; } }
        public static int FamePercent { get { return Fame * 2; } }
        /// <summary>下一顆星（滿五顆星之後是下一級名店）要多少聲望；全滿是 -1。</summary>
        public static int NextStarAt { get { return Stars < 5 ? StarAt[Stars] : Fame < FameAt.Length ? FameAt[Fame] : -1; } }
        public static string NextStarName { get { return Stars < 5 ? "下一顆星" : "名店 " + (Fame + 1) + " 級"; } }

        public static int Tables { get { return 3 + (Has("expand") ? 1 : 0) + (OwnsDecor("tables") ? 1 : 0); } }
        public static int Seats { get { return Tables * 2; } }
        public static float TipMult { get { return (Has("expand") ? 1.25f : 1f) * (1f + 0.1f * (Stars - 1)) * (1f + 0.06f * DecorCount) * DailyEvents.TipMult * Skills.TipMult; } }
        public static float PriceMult { get { return (1f + 0.05f * (Stars - 1) + 0.02f * Fame) * DailyEvents.NightPriceMult * Aftermath.PriceMult; } }
        public static float PatienceMult { get { return 1f + 0.08f * DecorCount; } }
        public static float SpawnMult { get { return (Has("tower") ? 0.85f : 1f) * (1f - 0.04f * (Stars - 1)) * (1f - 0.08f * Flag("guest_bonus")) * DailyEvents.SpawnMult * Skills.SpawnMult; } }

        /// <summary>採集員：早上帶回的食材（顯示一次就清掉，不存檔）。</summary>
        public static string LastGather = "";
        public static void MorningGather()
        {
            LastGather = "";
            if (!Hired("gatherer")) return;
            var pool = new[] { "fungus", "ice", "potato", "wheat", "fungus", "ice" };
            var got = new Dictionary<string, int>();
            for (int i = 0; i < (Trained("gatherer") ? 5 : 3); i++)
            {
                var id = pool[Random.Range(0, pool.Length)];
                int n; got.TryGetValue(id, out n); got[id] = n + 1;
                Storage[id] += 1;
            }
            LastGather = ItemsText(got);
        }
        public static int RepPerServe { get { return Has("tower") ? 2 : 1; } }

        public static int SellPrice(string mineral)
        {
            return Mathf.RoundToInt(Item(mineral).Price * (Has("refinery") ? 1.5f : 1f));
        }

        public static UpgradeDef Upgrade(string id) { return Upgrades.First(x => x.Id == id); }

        public static int UpgradeCost(string id)
        {
            int lv = Lv(id);
            return lv >= MaxLevel ? 0 : Upgrade(id).Costs[lv];
        }

        public static Dictionary<string, int> UpgradeNeeds(string id)
        {
            int lv = Lv(id);
            return lv >= MaxLevel ? new Dictionary<string, int>() : Upgrade(id).Needs[lv];
        }

        public static bool CanUpgrade(string id)
        {
            if (Lv(id) >= MaxLevel || Money < UpgradeCost(id)) return false;
            return UpgradeNeeds(id).All(kv => Minerals[kv.Key] >= kv.Value);
        }

        public static bool DoUpgrade(string id)
        {
            if (!CanUpgrade(id)) return false;
            Money -= UpgradeCost(id);
            foreach (var kv in UpgradeNeeds(id)) Minerals[kv.Key] -= kv.Value;
            Levels[id] = Lv(id) + 1;
            return true;
        }

        public static BuildingDef Building(string id) { return Buildings.First(x => x.Id == id); }

        /// <summary>這章能不能蓋（章節到了、前置建築蓋好了）。</summary>
        public static bool BuildUnlocked(string id)
        {
            var b = Building(id);
            if (b.Chapter > Story.Chapter && Flag("colony_legacy") == 0) return false;
            return string.IsNullOrEmpty(b.Requires) || Has(b.Requires);
        }

        /// <summary>v0.45：經營徽章「精打細算」蓋建築 -15%。</summary>
        public static int BuildPrice(BuildingDef b) { return Mathf.RoundToInt(b.Cost * Skills.BuildMult); }

        public static bool CanBuild(string id)
        {
            var b = Building(id);
            if (Has(id) || Money < BuildPrice(b) || !BuildUnlocked(id)) return false;
            return b.Needs.All(kv => Minerals[kv.Key] >= kv.Value);
        }

        public static bool Build(string id)
        {
            if (!CanBuild(id)) return false;
            var b = Building(id);
            Money -= BuildPrice(b);
            foreach (var kv in b.Needs) Minerals[kv.Key] -= kv.Value;
            Built.Add(id);
            Skills.AddXp("manage", 25); // v0.45 經營經驗
            if (Built.Count >= Buildings.Length) GoalReached = true;
            Goals.AddXp(30); // v0.38 殖民地經驗
            Sfx.Play("build");
            return true;
        }

        public static ItemDef Item(string id) { return Items.First(x => x.Id == id); }
        public static string ItemName(string id) { return Item(id).Name; }
        public static RecipeDef Recipe(string id) { return Recipes.First(x => x.Id == id); }

        public static string NeedsText(RecipeDef r)
        {
            if (r.Needs.Count == 0) return "太空馬鈴薯粉（免費）";
            return string.Join("、", r.Needs.Select(kv => ItemName(kv.Key) + "×" + kv.Value).ToArray());
        }

        public static string ItemsText(Dictionary<string, int> d)
        {
            var parts = d.Where(kv => kv.Value > 0).Select(kv => ItemName(kv.Key) + "×" + kv.Value).ToArray();
            return parts.Length == 0 ? "（無）" : string.Join("　", parts);
        }
    }
}
