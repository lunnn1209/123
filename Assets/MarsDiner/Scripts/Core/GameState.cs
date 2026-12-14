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
    }

    public class UpgradeDef
    {
        public string Id, Name, Desc;
        public int BaseCost;
    }

    public class BuildingDef
    {
        public string Id, Name, Desc;
        public int Cost;
        public Dictionary<string, int> Needs; // 需要的礦物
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
            // 礦物（越深越稀有、越硬、越值錢）
            new ItemDef { Id = "iron", Name = "鐵礦", Icon = "icon_iron", Color = Hex("#b8c2d9"), Price = 8 },
            new ItemDef { Id = "copper", Name = "銅礦", Icon = "icon_copper", Color = Hex("#e8925a"), Price = 12 },
            new ItemDef { Id = "titanium", Name = "鈦礦", Icon = "icon_titanium", Color = Hex("#e6f0ff"), Price = 25 },
            new ItemDef { Id = "gold", Name = "金礦", Icon = "icon_gold", Color = Hex("#ffd24a"), Price = 40 },
            new ItemDef { Id = "rare", Name = "稀土結晶", Icon = "icon_rare", Color = Hex("#d68cff"), Price = 80 },
        };

        public static readonly string[] FoodIds = { "ice", "fungus", "microbe", "meat" };
        public static readonly string[] MineralIds = { "iron", "copper", "titanium", "gold", "rare" };

        /// <summary>溫室馬鈴薯泥免費、無限，讓餐館每晚都能開。</summary>
        public static readonly RecipeDef[] Recipes =
        {
            new RecipeDef { Id = "mash", Name = "溫室馬鈴薯泥", Icon = "dish_mash", Needs = new Dictionary<string, int>(), Price = 10, Color = Hex("#f2e08c") },
            new RecipeDef { Id = "ramen", Name = "冰晶拉麵", Icon = "dish_ramen", Needs = new Dictionary<string, int> { { "ice", 2 }, { "fungus", 1 } }, Price = 35, Color = Hex("#99d9ff") },
            new RecipeDef { Id = "grill", Name = "甲殼燒", Icon = "dish_grill", Needs = new Dictionary<string, int> { { "meat", 1 }, { "ice", 1 } }, Price = 50, Color = Hex("#f28c4d") },
            new RecipeDef { Id = "soup", Name = "星光濃湯", Icon = "dish_soup", Needs = new Dictionary<string, int> { { "microbe", 1 }, { "fungus", 1 }, { "meat", 1 } }, Price = 95, Color = Hex("#73ffa6") },
        };
        public const int MashMax = 12;

        public static readonly UpgradeDef[] Upgrades =
        {
            new UpgradeDef { Id = "tank", Name = "氧氣罐", Desc = "氧氣上限 +25 秒", BaseCost = 60 },
            new UpgradeDef { Id = "drill", Name = "採礦雷射", Desc = "挖掘與攻擊速度提升（硬礦更好挖）", BaseCost = 80 },
            new UpgradeDef { Id = "bag", Name = "採集背包", Desc = "背包容量 +5", BaseCost = 50 },
        };
        public const int MaxLevel = 3;

        /// <summary>殖民地建築：花錢＋礦物蓋，蓋好永久生效，也會出現在地表上。</summary>
        public static readonly BuildingDef[] Buildings =
        {
            new BuildingDef { Id = "greenhouse", Name = "溫室", Desc = "每天早上收成火星菇 ×2", Cost = 120,
                Needs = new Dictionary<string, int> { { "iron", 4 }, { "copper", 2 } } },
            new BuildingDef { Id = "icemaker", Name = "製冰廠", Desc = "每天早上產出冰晶 ×3", Cost = 150,
                Needs = new Dictionary<string, int> { { "iron", 3 }, { "copper", 4 } } },
            new BuildingDef { Id = "o2plant", Name = "氧氣工廠", Desc = "出艙氧氣上限 +20 秒", Cost = 200,
                Needs = new Dictionary<string, int> { { "iron", 5 }, { "titanium", 2 } } },
            new BuildingDef { Id = "refinery", Name = "礦石精煉廠", Desc = "礦物售價 ×1.5", Cost = 250,
                Needs = new Dictionary<string, int> { { "copper", 4 }, { "titanium", 3 } } },
            new BuildingDef { Id = "expand", Name = "餐館擴建", Desc = "多一張桌子（座位 6→8），小費 ×1.25", Cost = 320,
                Needs = new Dictionary<string, int> { { "iron", 6 }, { "titanium", 2 }, { "gold", 2 } } },
            new BuildingDef { Id = "tower", Name = "星際通訊塔", Desc = "客人來得更快，出餐聲望 +2", Cost = 400,
                Needs = new Dictionary<string, int> { { "titanium", 3 }, { "gold", 2 }, { "rare", 2 } } },
        };

        public static int Day = 1;
        public static int Money;
        public static int Reputation;
        public static bool GoalReached;
        public static Dictionary<string, int> Storage = new Dictionary<string, int>();
        public static Dictionary<string, int> Minerals = new Dictionary<string, int>();
        public static Dictionary<string, int> Levels = new Dictionary<string, int>();
        public static HashSet<string> Built = new HashSet<string>();

        static GameState()
        {
            Reset();
        }

        public static void Reset()
        {
            Day = 1;
            Money = 0;
            Reputation = 0;
            GoalReached = false;
            Storage = new Dictionary<string, int>();
            foreach (var id in FoodIds) Storage[id] = 0;
            Minerals = new Dictionary<string, int>();
            foreach (var id in MineralIds) Minerals[id] = 0;
            Levels = new Dictionary<string, int> { { "tank", 0 }, { "drill", 0 }, { "bag", 0 } };
            Built = new HashSet<string>();
        }

        public static bool Has(string building) { return Built.Contains(building); }
        public static bool IsMineral(string id) { return MineralIds.Contains(id); }

        public static float MaxOxygen { get { return 60f + 25f * Levels["tank"] + (Has("o2plant") ? 20f : 0f); } }
        public static float DrillPower { get { return 1f + 0.6f * Levels["drill"]; } }
        public static int BagCapacity { get { return 12 + 5 * Levels["bag"]; } }
        public static int Seats { get { return Has("expand") ? 8 : 6; } }
        public static float TipMult { get { return Has("expand") ? 1.25f : 1f; } }
        public static float SpawnMult { get { return Has("tower") ? 0.75f : 1f; } }
        public static int RepPerServe { get { return Has("tower") ? 2 : 1; } }

        public static int SellPrice(string mineral)
        {
            return Mathf.RoundToInt(Item(mineral).Price * (Has("refinery") ? 1.5f : 1f));
        }

        public static int UpgradeCost(string id)
        {
            var u = Upgrades.First(x => x.Id == id);
            return u.BaseCost * (Levels[id] + 1);
        }

        public static BuildingDef Building(string id) { return Buildings.First(x => x.Id == id); }

        public static bool CanBuild(string id)
        {
            var b = Building(id);
            if (Has(id) || Money < b.Cost) return false;
            return b.Needs.All(kv => Minerals[kv.Key] >= kv.Value);
        }

        public static bool Build(string id)
        {
            if (!CanBuild(id)) return false;
            var b = Building(id);
            Money -= b.Cost;
            foreach (var kv in b.Needs) Minerals[kv.Key] -= kv.Value;
            Built.Add(id);
            if (Built.Count >= Buildings.Length) GoalReached = true;
            return true;
        }

        public static ItemDef Item(string id) { return Items.First(x => x.Id == id); }
        public static string ItemName(string id) { return Item(id).Name; }
        public static RecipeDef Recipe(string id) { return Recipes.First(x => x.Id == id); }

        public static string NeedsText(RecipeDef r)
        {
            if (r.Needs.Count == 0) return "溫室供應（免費）";
            return string.Join("、", r.Needs.Select(kv => ItemName(kv.Key) + "×" + kv.Value).ToArray());
        }

        public static string ItemsText(Dictionary<string, int> d)
        {
            var parts = d.Where(kv => kv.Value > 0).Select(kv => ItemName(kv.Key) + "×" + kv.Value).ToArray();
            return parts.Length == 0 ? "（無）" : string.Join("　", parts);
        }
    }
}
