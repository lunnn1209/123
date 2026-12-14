using System.Collections.Generic;
using UnityEngine;

namespace MarsDiner
{
    public class EventDef
    {
        public string Id, Name, Desc;
        public int Weight = 10;
        public Color Tint = new Color(0, 0, 0, 0);   // 畫面濾鏡（透明 = 沒有）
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
        public const float Chance = 0.6f;

        public static readonly EventDef[] All =
        {
            new EventDef { Id = "dust_storm", Name = "沙塵暴", Weight = 12, Tint = new Color(0.85f, 0.45f, 0.15f, 0.22f),
                Desc = "一陣沙塵暴正掃過赤岩殖民地。視線變差、大家走路都慢吞吞的，小豆和叮咚躲在室內。\n不過風把地底的東西吹了出來：今天的採集點每次多採 1 個。" },
            new EventDef { Id = "supply_ship", Name = "補給船抵達", Weight = 10,
                Desc = "地球的補給船昨晚降落了！\n種子攤今天所有種子打七折。" },
            new EventDef { Id = "meteor_shower", Name = "流星雨", Weight = 10,
                Desc = "昨晚下了一場流星雨，荒地和沙地上多了幾塊還在冒煙的隕石。\n找到它們按 E 撿起來，裡面有礦物。" },
            new EventDef { Id = "food_festival", Name = "殖民地美食節", Weight = 8,
                Desc = "今天是殖民地美食節！居民都聚到廣場上。\n今晚餐館的客人會更多，小費 ×1.5。" },
            new EventDef { Id = "lost_drone", Name = "走失的無人機", Weight = 8,
                Desc = "小豆的無人機「小咻」昨晚飛走了，可能掉在荒地某處。\n找到它，帶回去給小豆。" },
            new EventDef { Id = "traveler_gift", Name = "旅人的行囊", Weight = 8,
                Desc = "太空旅人諾亞今天背著一大包東西在鎮上閒晃，聽說他想把多帶的種子送人。\n去找他聊聊吧。" },
            new EventDef { Id = "power_outage", Name = "電力不穩", Weight = 7, Tint = new Color(0.05f, 0.08f, 0.25f, 0.3f),
                Desc = "太陽閃焰干擾了電網，整個殖民地暗暗的。\n種子攤今天停電休息。" },
            new EventDef { Id = "fertilizer", Name = "小禾的肥料實驗", Weight = 9,
                Desc = "溫室農夫小禾調了一批新肥料，偷偷灑在你的田裡。\n今晚有澆水的作物會多長一天！" },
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
            var rng = new System.Random(day * 7919 + GameState.Slot * 104729 + GameState.Money);
            if (rng.NextDouble() > Chance) return;
            int total = 0;
            for (int i = 0; i < All.Length; i++) if (i + 1 != prev) total += All[i].Weight;
            int pick = rng.Next(total);
            for (int i = 0; i < All.Length; i++)
            {
                if (i + 1 == prev) continue;
                pick -= All[i].Weight;
                if (pick < 0) { Force(i); return; }
            }
        }

        /// <summary>直接指定今天的事件（測試用；index = -1 取消）。</summary>
        public static void Force(int index)
        {
            GameState.Flags["event_rolled"] = GameState.Day;
            GameState.Flags["event_day"] = index >= 0 ? GameState.Day : 0;
            GameState.Flags["event_id"] = index + 1;
        }

        // ---- 事件效果（其他系統查詢用）
        public static float SeedPriceMult { get { return Is("supply_ship") ? 0.7f : 1f; } }
        public static int SeedPrice(CropDef c) { return Mathf.Max(1, Mathf.RoundToInt(c.SeedPrice * SeedPriceMult)); }
        public static float TipMult { get { return Is("food_festival") ? 1.5f : 1f; } }
        public static float SpawnMult { get { return Is("food_festival") ? 0.7f : 1f; } }
        public static int ForageBonus { get { return Is("dust_storm") ? 1 : 0; } }
        public static float WalkMult { get { return Is("dust_storm") ? 0.6f : 1f; } }
        public static bool ShopClosed { get { return Is("power_outage"); } }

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
