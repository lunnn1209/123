using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    public class ItemDef
    {
        public string Id, Name;
        public Color Color;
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

    /// <summary>全域遊戲狀態：金錢、聲望、冷藏庫食材、裝備等級、食譜與升級資料。</summary>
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
            new ItemDef { Id = "ice", Name = "冰晶", Color = Hex("#9fe6ff") },
            new ItemDef { Id = "fungus", Name = "火星菇", Color = Hex("#f2804d") },
            new ItemDef { Id = "microbe", Name = "發光微生物", Color = Hex("#73ff99") },
            new ItemDef { Id = "meat", Name = "甲殼肉", Color = Hex("#f2c780") },
            new ItemDef { Id = "ore", Name = "鐵礦", Color = Hex("#b3b3cc") },
        };

        public static readonly string[] FoodIds = { "ice", "fungus", "microbe", "meat" };
        public const int OrePrice = 8;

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
            new UpgradeDef { Id = "drill", Name = "採礦雷射", Desc = "挖掘與攻擊速度提升", BaseCost = 80 },
            new UpgradeDef { Id = "bag", Name = "採集背包", Desc = "背包容量 +5", BaseCost = 50 },
        };
        public const int MaxLevel = 3;
        public const int ColonyGoal = 800;

        public static int Day = 1;
        public static int Money;
        public static int Reputation;
        public static bool GoalReached;
        public static Dictionary<string, int> Storage = new Dictionary<string, int>();
        public static Dictionary<string, int> Levels = new Dictionary<string, int>();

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
            Levels = new Dictionary<string, int> { { "tank", 0 }, { "drill", 0 }, { "bag", 0 } };
        }

        public static float MaxOxygen { get { return 60f + 25f * Levels["tank"]; } }
        public static float DrillPower { get { return 1f + 0.6f * Levels["drill"]; } }
        public static int BagCapacity { get { return 12 + 5 * Levels["bag"]; } }

        public static int UpgradeCost(string id)
        {
            var u = Upgrades.First(x => x.Id == id);
            return u.BaseCost * (Levels[id] + 1);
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
