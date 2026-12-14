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
        };

        public static readonly string[] FoodIds = { "ice", "fungus", "microbe", "meat", "potato", "wheat", "tomato", "strawberry" };
        public static readonly string[] MineralIds = { "iron", "copper", "titanium", "gold", "rare" };

        /// <summary>溫室馬鈴薯泥免費、無限，讓餐館每晚都能開。</summary>
        public static readonly RecipeDef[] Recipes =
        {
            new RecipeDef { Id = "mash", Name = "溫室馬鈴薯泥", Icon = "dish_mash", Needs = new Dictionary<string, int>(), Price = 10, Color = Hex("#f2e08c") },
            new RecipeDef { Id = "ramen", Name = "冰晶拉麵", Icon = "dish_ramen", Needs = new Dictionary<string, int> { { "ice", 2 }, { "fungus", 1 } }, Price = 35, Color = Hex("#99d9ff") },
            new RecipeDef { Id = "grill", Name = "甲殼燒", Icon = "dish_grill", Needs = new Dictionary<string, int> { { "meat", 1 }, { "ice", 1 } }, Price = 50, Color = Hex("#f28c4d") },
            new RecipeDef { Id = "soup", Name = "星光濃湯", Icon = "dish_soup", Needs = new Dictionary<string, int> { { "microbe", 1 }, { "fungus", 1 }, { "meat", 1 } }, Price = 95, Color = Hex("#73ffa6") },
            // 農場作物做的菜
            new RecipeDef { Id = "bread", Name = "星麥麵包", Icon = "dish_bread", Needs = new Dictionary<string, int> { { "wheat", 2 } }, Price = 28, Color = Hex("#f2c97a") },
            new RecipeDef { Id = "fries", Name = "火星薯條", Icon = "dish_fries", Needs = new Dictionary<string, int> { { "potato", 2 } }, Price = 32, Color = Hex("#ffd24a") },
            new RecipeDef { Id = "stew", Name = "番茄甲殼燉", Icon = "dish_stew", Needs = new Dictionary<string, int> { { "tomato", 1 }, { "meat", 1 } }, Price = 70, Color = Hex("#ff6a4a") },
            new RecipeDef { Id = "parfait", Name = "霜晶草莓聖代", Icon = "dish_parfait", Needs = new Dictionary<string, int> { { "strawberry", 1 }, { "ice", 1 } }, Price = 88, Color = Hex("#ff9ac0") },
        };
        public const int MashMax = 12;
        public const int MaxDishesPerNight = 6;

        // ------------------------------------------------------------ 農場（星露谷式）
        public static readonly CropDef[] Crops =
        {
            new CropDef { Id = "wheat", Name = "星麥", SeedName = "星麥種子", SeedPrice = 10, Days = 2, Regrow = 0, Yield = 2 },
            new CropDef { Id = "potato", Name = "火星馬鈴薯", SeedName = "馬鈴薯種子", SeedPrice = 15, Days = 3, Regrow = 0, Yield = 2 },
            new CropDef { Id = "tomato", Name = "紅土番茄", SeedName = "番茄種子", SeedPrice = 30, Days = 4, Regrow = 2, Yield = 1 },
            new CropDef { Id = "strawberry", Name = "霜晶草莓", SeedName = "草莓種子", SeedPrice = 60, Days = 6, Regrow = 3, Yield = 2 },
        };
        /// <summary>舊版（v0.6 以前）10×6 農場在新世界地圖上的左下角，讀舊存檔時用。</summary>
        public static readonly Vector2Int LegacyFarmOrigin = new Vector2Int(9, 7);
        public const int LegacyFarmW = 10, LegacyFarmH = 6;

        // v0.12 起農場搬進殖民地東邊，分成兩塊農田
        public static readonly Vector2Int FarmAOrigin = new Vector2Int(56, 32), FarmASize = new Vector2Int(8, 13);
        public static readonly Vector2Int FarmBOrigin = new Vector2Int(65, 52), FarmBSize = new Vector2Int(11, 9);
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
            Money = 0;
            Reputation = 0;
            GoalReached = false;
            Storage = new Dictionary<string, int>();
            foreach (var id in FoodIds) Storage[id] = 0;
            Minerals = new Dictionary<string, int>();
            foreach (var id in MineralIds) Minerals[id] = 0;
            Levels = new Dictionary<string, int> { { "tank", 0 }, { "drill", 0 }, { "bag", 0 } };
            Built = new HashSet<string>();
            PlayTime = 0;
            Flags = new Dictionary<string, int>();
            Farm = new Dictionary<Vector2Int, FarmTile>();
            // 像星露谷一樣，開局送一些種子
            Seeds = new Dictionary<string, int> { { "wheat", 4 }, { "potato", 6 }, { "tomato", 0 }, { "strawberry", 0 } };
            Sprinklers = 0;
            Energy = MaxEnergy;
            Water = MaxWater;
        }

        public static bool Has(string building) { return Built.Contains(building); }
        public static bool IsMineral(string id) { return MineralIds.Contains(id); }

        public static float MaxOxygen { get { return 60f + 25f * Levels["tank"] + (Has("o2plant") ? 20f : 0f); } }
        public static float DrillPower { get { return 1f + 0.6f * Levels["drill"]; } }
        public static int BagCapacity { get { return 12 + 5 * Levels["bag"]; } }
        public static int Seats { get { return Has("expand") ? 8 : 6; } }
        public static float TipMult { get { return (Has("expand") ? 1.25f : 1f) * DailyEvents.TipMult; } }
        public static float SpawnMult { get { return (Has("tower") ? 0.75f : 1f) * DailyEvents.SpawnMult; } }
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
