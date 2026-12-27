// v0.68 步調模擬器：用遊戲真正的任務、建築、作物、食譜、聲望、每日目標、事件，一天一天玩到指定章節結束。
// 只有「走路、挖礦、上菜」是照遊戲數值推算的真人速度（看得懂提示、不趕時間的玩家）。
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace MarsDiner
{
    public static class Sim
    {
        static System.Random rng;
        static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
        static bool verbose;
        class DayRow { public int Day, Ch, Money, Rep, Depth, Served, Income, Lost, BagUsed; public float Idle, World, Dive, Village, Prep, Night, Result, Talk; public string Done = "", Event; public string DiveEnd; public float Total { get { return World + Dive + Village + Prep + Night + Result + Talk; } } }
        static DayRow row;
        /// <summary>每個特別夜：場次、成績（第一筆＝第一次挑戰）。</summary>
        static readonly Dictionary<string, List<int[]>> nights = new Dictionary<string, List<int[]>>();

        static readonly float[] LayerHard = { 1f, 1.3f, 1.7f, 2.2f, 2.8f };
        static readonly int[] LayerTop = { 0, 30, 70, 110, 140, 168 };
        static int LayerAt(int m) { for (int i = 4; i > 0; i--) if (m >= LayerTop[i]) return i; return 0; }

        // 每層大概會撿到什麼（依 DivePhase 的礦脈、零星礦、採集物、生物掉落的比例整理）
        static readonly string[][] Loot =
        {
            new[] { "iron:44", "copper:24", "meat:14", "ice:6", "claw:4", "iron:8" },
            new[] { "copper:22", "ice:26", "titanium:18", "iron:6", "fungus:14", "meat:10", "jellyfin:4" },
            new[] { "titanium:26", "iron:16", "gold:14", "fungus:18", "microbe:12", "meat:10", "frogleg:4" },
            new[] { "gold:34", "titanium:18", "rare:14", "pepper:14", "microbe:8", "fungus:6", "lizardtail:6" },
            new[] { "gold:30", "rare:32", "pearl:18", "microbe:8", "eel:6", "fungus:6" },
        };
        static readonly Dictionary<string, float> Hard = new Dictionary<string, float> { { "iron", 1.3f }, { "copper", 1.1f }, { "titanium", 2.4f }, { "gold", 2f }, { "rare", 3f }, { "ice", 0.8f } };
        static int Tier(string id) { return id == "titanium" ? 1 : id == "gold" || id == "rare" ? 2 : 0; }

        static void Stat(string k, int n) { Story.AddStat(k, n); }

        // ------------------------------------------------------------ 早上
        static bool HouseReady(string npc)
        {
            string id = npc.StartsWith("town_") ? npc.Substring(5) : npc;
            return Colony.Arrived(id);
        }

        static void TalkQuests()
        {
            if (GameState.Flag("opening") == 0) Story.RunPending(null);
            for (int i = 0; i < 6; i++)
            {
                var n = Story.NextTalker();
                if (n == null || Story.AllDone) return; // 結局畫面不模擬
                if (!HouseReady(n)) return;
                if (n == "elder") { if (!Village.PassageOpen) return; if (!inVillage) { row.World += 20f; row.Village += 25f; } }
                int before = Story.Index * 10 + Story.State;
                string id = Story.Current.Id; bool reporting = Story.State == 2;
                row.World += 9f; // 走過去
                Story.TalkTo(n, null);
                if (reporting && Story.Index * 10 > before - 5) row.Done += (row.Done == "" ? "" : ", ") + id;
                if (Story.Index * 10 + Story.State == before) return;
            }
        }
        static bool inVillage;

        static List<string> QuestBuilds()
        {
            var l = new List<string>();
            if (Story.AllDone) return l;
            var q = Story.Current;
            if (q.Goal != Goal.Build || Story.State != 1) return l;
            var id = q.Key;
            while (id != null && !GameState.Has(id)) { l.Insert(0, id); id = GameState.Building(id).Requires; }
            return l;
        }

        /// <summary>目前任務需要的裝備（真人看到「雷射太弱」「高溫」提示會去存錢升級）。</summary>
        static Dictionary<string, int> Gear()
        {
            var d = new Dictionary<string, int>();
            if (Story.AllDone || !GameState.Has("supply")) return d;
            Action<string, int> min = (k, v) => { int o; if (GameState.Lv(k) < v && (!d.TryGetValue(k, out o) || o < v)) d[k] = v; };
            var q = Story.Current; string key = q.Key ?? "";
            Action<string> forOre = id => { if (id == "titanium") min("drill", 1); if (id == "gold" || id == "rare") { min("drill", 2); min("tank", 1); } };
            foreach (var b in QuestBuilds()) foreach (var kv in GameState.Building(b).Needs) if (GameState.Minerals[kv.Key] < kv.Value) forOre(kv.Key);
            if (key.StartsWith("got_")) forOre(key.Substring(4));
            int depth = key == "maxdepth" ? q.Target : key == "got_microbe" || key == "wells" ? 85 : key == "village_visit" || key == "boss_sporequeen" ? 104 : key == "boss_icecrab" || key == "got_q_scout" || key == "got_q_icesample" || key == "got_q_brace" || key == "got_q_supply" ? 60 : key == "boss_lavawyrm" || key == "got_q_ancient" ? 130 : key == "boss" ? 160 : key == "got_rare" ? 120 : key == "got_q_spore" ? 104 : key == "got_q_lavarock" ? 130 : key == "got_q_reso" || key == "got_q_hum" ? 160 : key == "got_q_ear" ? 104 : key == "beacondeep" ? 60 : 0;
            if (depth >= 60) min("tank", 1);
            if (depth >= 80) min("suit", 1);
            if (depth >= 120) { min("tank", 2); min("suit", 2); }
            if (depth >= 155) { min("tank", 3); min("suit", 3); }
            if (key == "gear" && Story.State == 1) min("bag", 1); // v0.75 升級任何一件都算，背包最便宜
            if (key == "boss_lavawyrm" || key == "boss") min("drill", 2);
            if (q.Chapter >= 6 && (key.StartsWith("depth_") || key.StartsWith("boss_") || key.StartsWith("got_"))) { min("tank", 3); min("suit", 3); min("drill", q.Chapter >= 8 ? 4 : 3); }
            return d;
        }

        /// <summary>接下來要存的礦：任務建築＋任務需要的下一級裝備。</summary>
        static Dictionary<string, int> Focus(out int money)
        {
            var d = new Dictionary<string, int>(); money = 0;
            Action<Dictionary<string, int>> add = n => { foreach (var kv in n) { int o; d.TryGetValue(kv.Key, out o); d[kv.Key] = o + kv.Value; } };
            var b = QuestBuilds().FirstOrDefault();
            if (b != null) { money += GameState.BuildPrice(GameState.Building(b)); add(GameState.Building(b).Needs); }
            if (!Story.AllDone && Story.State == 1 && Story.Current.Key == "beacondeep" && Elevator.Items == 0) { money += Elevator.Price; add(Elevator.Needs); }
            foreach (var g in Gear()) { money += GameState.UpgradeCost(g.Key); add(GameState.UpgradeNeeds(g.Key)); }
            return d;
        }

        static void Spend()
        {
            bool built = true;
            while (built)
            {
                built = false;
                foreach (var id in QuestBuilds())
                    if (GameState.Build(id)) { row.World += 14f; built = true; Story.Tick(); TalkQuests(); break; }
            }
            if (!GameState.Has("supply")) return;
            bool visited = false;
            Action<string> buy = up => { if (!visited) { row.World += 18f; visited = true; } GameState.DoUpgrade(up); row.World += 6f; };
            foreach (var g in Gear().Keys.ToList()) if (GameState.CanUpgrade(g)) buy(g);
            if (!Story.AllDone && Story.State == 1 && Story.Current.Key == "beacondeep" && Elevator.Items == 0 && Elevator.CanBuy) { row.World += 20f; Elevator.Buy(); }
            int reserve; var hold = Focus(out reserve);
            Func<Dictionary<string, int>, bool> spare = n => n.All(kv => { int h; hold.TryGetValue(kv.Key, out h); return GameState.Minerals[kv.Key] - kv.Value >= h; });
            foreach (var up in new[] { "tank", "bag", "drill", "suit" }.OrderBy(u => GameState.Lv(u)))
                if (GameState.Lv(up) < 5 && GameState.CanUpgrade(up) && GameState.Money - GameState.UpgradeCost(up) >= reserve + 60 && spare(GameState.UpgradeNeeds(up))) buy(up);
            foreach (var st in new[] { "waiter", "cook" })
                if (!GameState.Hired(st) && GameState.Money > reserve + 900 && GameState.Day > 14) { GameState.Flags["staff_" + st] = 1; row.World += 8f; }
            foreach (var b in GameState.Buildings) // 選蓋的（菇菇溫室、水耕、生態艙…）
                if (!GameState.Has(b.Id) && GameState.CanBuild(b.Id) && GameState.Money - GameState.BuildPrice(b) > reserve + 250 && spare(b.Needs)) { GameState.Build(b.Id); row.World += 14f; break; }
            foreach (var d in GameState.Decor)
                if (GameState.CanBuyDecor(d.Id) && GameState.Money - d.Cost > reserve + 700 && spare(d.Needs)) { GameState.BuyDecor(d.Id); row.World += 8f; break; }
            if (GameState.Money > reserve + 1500)
            {
                var r = GameState.Recipes.Where(x => x.Unlocked && x.Id != "mash" && GameState.ResearchCost(x) > 0 && GameState.ResearchCost(x) < GameState.Money - reserve - 1000).OrderByDescending(x => x.Price).FirstOrDefault();
                if (r != null) { GameState.Research(r.Id); row.World += 8f; }
            }
        }
        static int NeedOf(string b, string mineral) { int n; return b != null && GameState.Building(b).Needs.TryGetValue(mineral, out n) ? n : 0; }

        static void Farm()
        {
            if (!GameState.Has("farm")) return;
            row.World += 24f; // 來回溫室
            int tiles = Math.Min(8 + GameState.Day / 2, 28);
            if (!Story.AllDone && Story.State == 1 && Story.Current.Goal == Goal.Have && GameState.Crops.Any(x => x.Id == Story.Current.Key)) tiles += 12; // 任務要的作物：多開一塊田
            // 會一直長的作物（番茄、草莓、冰莓）最多占三分之一，才有地方輪種
            int keep = 0; for (int i = 0; i < tiles; i++) { var k = GameState.FarmAtOrNew(GameState.GreenhouseOrigin + new Vector2Int(5 + i % 8, 5 + i / 8)); if (k.Crop != null && GameState.Crop(k.Crop).Regrow > 0) keep++; }
            // v0.74：任務種太多番茄之類會一直長的作物，之後用鋤頭挖掉一些，換別的種（遊戲裡按兩次就能挖）
            foreach (var kind in new[] { "tomato", "strawberry", "iceberry" })
            {
                if (GameState.Storage[kind] < 12 || (!Story.AllDone && Story.State == 1 && Story.Current.Key == kind)) continue;
                var mine = Enumerable.Range(0, tiles).Select(i => GameState.FarmAtOrNew(GameState.GreenhouseOrigin + new Vector2Int(5 + i % 8, 5 + i / 8))).Where(k => k.Crop == kind).ToList();
                foreach (var k in mine.Skip(Math.Max(3, tiles / 6))) { k.Crop = null; k.Growth = 0; keep--; row.World += 1.2f; }
            }
            Func<string, bool> room = id => GameState.Crop(id).Regrow == 0 || keep < tiles / 3 + (!Story.AllDone && Story.Current.Key == id ? 6 : 0);
            for (int i = 0; i < tiles; i++)
            {
                var c = GameState.GreenhouseOrigin + new Vector2Int(5 + i % 8, 5 + i / 8);
                var t = GameState.FarmAtOrNew(c);
                if (GameState.IsMature(t))
                {
                    var cr = GameState.Crop(t.Crop);
                    int y = cr.Yield + (R(0, 1) < Skills.ExtraHarvestChance ? 1 : 0);
                    GameState.Storage[cr.Id] += y; Stat("harvested", y); Skills.AddXp("farm", 2 * y);
                    Kitchen.AddPrime(cr.Id, Kitchen.RollHarvestPrime(y));
                    if (cr.Regrow > 0) t.Growth = cr.Days - cr.Regrow; else { t.Crop = null; t.Growth = 0; }
                    row.World += 0.6f;
                }
                if (!t.Tilled && GameState.Energy >= 2) { t.Tilled = true; GameState.Energy -= 2; row.World += 0.6f; }
                if (t.Tilled && t.Crop == null)
                {
                    // 輪流種；沒種子就買
                    var order = new[] { "potato", "wheat", "tomato", "strawberry", "iceberry" };
                    string must = !Story.AllDone && Story.State == 1 && Story.Current.Goal == Goal.Have && order.Contains(Story.Current.Key) ? Story.Current.Key : null; // 任務要交的就先種那個
                    if (must != null) order = new[] { must };
                    string pick = order.Where(id => GameState.Seeds[id] > 0 && room(id)).OrderBy(id => GameState.Storage[id]).FirstOrDefault();
                    if (pick == null)
                    {
                        foreach (var id in order.OrderBy(id => GameState.Storage[id] + rng.Next(4)))
                        {
                            var def = GameState.Crop(id);
                            if (!room(id)) continue;
                            if (id == "iceberry" && !GameState.IceberryKnown) continue;
                            if (id == "strawberry" && GameState.Money < 400 || id == "tomato" && GameState.Money < 200) continue;
                            int p = DailyEvents.SeedPrice(def);
                            if (!DailyEvents.ShopClosed && GameState.Money > p * 4 + 60) { GameState.Money -= p * 4; GameState.Seeds[id] += 4; pick = id; row.World += 6f; break; }
                        }
                    }
                    if (pick != null) { GameState.Seeds[pick]--; t.Crop = pick; t.Growth = 0; row.World += 0.6f; if (GameState.Crop(pick).Regrow > 0) keep++; }
                }
                if (t.Tilled && t.Crop != null && !t.Watered && GameState.Energy >= 1)
                {
                    if (GameState.Water <= 0) { GameState.Water = GameState.MaxWater; row.World += 6f; }
                    GameState.Water--; GameState.Energy--; t.Watered = true; row.World += 0.6f;
                }
            }
        }

        // ------------------------------------------------------------ v0.69 地表任務和今日事件
        static int barterDay;
        static bool FieldWork()
        {
            if (Story.AllDone || Story.State != 1) return false;
            var q = Story.Current;
            switch (q.Key)
            {
                case "probe": for (int i = 0; i < 4; i++) { row.World += R(16f, 36f) + 5f; Stat("probe", 1); DialogueBox.ReadSeconds += 3f; } break;
                case "panel": for (int i = 0; i < 4; i++) { row.World += R(9f, 17f) + 6f; Stat("panel", 1); } break;
                case "escort": for (int i = 0; i < 3; i++) { row.World += R(14f, 28f); DialogueBox.ReadSeconds += 7f; Stat("escort", 1); } row.World += 18f; GameState.Reputation += 6; break;
                // v0.75 第 1 章
                case "wash": row.World += 10f; for (int i = 0; i < 3; i++) { row.World += R(16f, 30f); Stat("wash", 1); } break;
                case "crate": row.World += R(105f, 170f); Stat("crate", 8); break;
                case "flower": row.World += R(14f, 40f); GameState.Flags["flower_day"] = GameState.Day; Stat("flower", 1); break;
                case "seats": row.World += 10f; for (int i = 0; i < 3; i++) { row.World += new[] { R(14f, 30f), R(30f, 65f), R(40f, 90f) }[i]; DialogueBox.ReadSeconds += 7f; Stat("seats", 1); } break;
                case "beep": row.World += 14f; for (int i = 0; i < 3; i++) { do row.World += R(18f, 26f) + i * 4f; while (rng.NextDouble() < 0.2 + i * 0.1); DialogueBox.ReadSeconds += 8f; Stat("beep", 1); } break;
                case "sunrise": row.World += R(22f, 34f); DialogueBox.ReadSeconds += 48f; GameState.Flags["why"] = 1 + rng.Next(3); GameState.Reputation += 5; Stat("sunrise", 1); break;
                case "antenna": row.World += 14f; for (int i = 0; i < 3; i++) { row.World += R(11f, 22f) + i * 2f; DialogueBox.ReadSeconds += 9f; Stat("antenna", 1); } break;
                case "pad": row.World += 20f; for (int i = 0; i < 5; i++) { row.World += R(8f, 18f); Stat("pad", 1); } break;
                // v0.74 第 2 章
                case "sign": row.World += 14f; for (int i = 0; i < 5; i++) { row.World += R(13f, 28f) + 5f; Stat("sign", 1); } break;
                case "leakfix": for (int i = 0; i < 4; i++) { row.World += R(9f, 17f) + 5f; Stat("leakfix", 1); } break;
                case "pipe2": for (int i = 0; i < 3; i++) { row.World += R(11f, 20f) + R(14f, 32f); Stat("pipe2", 1); } break;
                case "heater": for (int i = 0; i < 4; i++) { row.World += R(9f, 17f) + 7f; Stat("heater", 1); } break;
                case "cover": if (!GameState.Has("farm")) return false; row.World += 24f; for (int i = 0; i < 6; i++) { row.World += R(6f, 13f); Stat("cover", 1); } break;
                case "deliver2": row.World += R(80f, 140f); GameState.Reputation += 18; Stat("deliver2", 5); break;
                case "letter": for (int i = 0; i < 5; i++) { row.World += R(9f, 17f); DialogueBox.ReadSeconds += 8f; Stat("letter", 1); } break;
                // v0.73 第 3～5 章
                case "pipe": for (int i = 0; i < 3; i++) { row.World += R(11f, 20f) + R(28f, 60f); Stat("pipe", 1); } break;
                case "scope": row.World += 12f; for (int i = 0; i < 3; i++) { row.World += R(12f, 30f); DialogueBox.ReadSeconds += 5f; Stat("scope", 1); } break;
                case "quake": for (int i = 0; i < 4; i++) { do row.World += 9f; while (rng.NextDouble() < 0.25); row.World += R(14f, 30f); Stat("quake", 1); } break;
                case "print": for (int i = 0; i < 8; i++) { row.World += R(4f, 10f); Stat("print", 1); } DialogueBox.ReadSeconds += 10f; break;
                case "song": if (!Village.PassageOpen) return false; row.World += 40f; row.Village += 15f; for (int i = 0; i < 3; i++) { do row.Village += R(18f, 24f); while (rng.NextDouble() < 0.25); DialogueBox.ReadSeconds += 6f; Stat("song", 1); } break;
                case "pot": row.World += 12f; for (int i = 0; i < 3; i++) { row.World += R(16f, 30f); DialogueBox.ReadSeconds += 3f; Stat("pot", 1); } break;
                case "taste": row.World += 12f; for (int i = 0; i < 3; i++) { row.World += R(45f, 95f) * (i == 2 ? 1.5f : 1f); DialogueBox.ReadSeconds += 6f; Stat("taste", 1); } GameState.Reputation += 40; break;
                case "deliver": row.World += R(75f, 130f); GameState.Reputation += 18; Stat("deliver", 5); break;
                case "shot": for (int i = 0; i < 4; i++) { row.World += R(12f, 26f) + R(9f, 18f); DialogueBox.ReadSeconds += 5f; Stat("shot", 1); } break;
                case "cable": for (int i = 0; i < 4; i++) { row.World += R(11f, 20f) + R(45f, 90f); Stat("cable", 1); } break;
                case "hide": for (int i = 0; i < 5; i++) { row.World += R(14f, 30f); Stat("hide", 1); } break;
                case "sneak": for (int i = 0; i < 4; i++) { do row.World += R(16f, 32f); while (rng.NextDouble() < 0.3); Stat("sneak", 1); } break;
                case "jigsaw": row.World += 14f; for (int i = 0; i < 3; i++) { row.World += new[] { R(25f, 50f), R(35f, 70f), R(60f, 120f) }[i]; DialogueBox.ReadSeconds += 6f; Stat("jigsaw", 1); } break;
                case "race": row.World += 12f; do row.World += R(32f, 46f); while (rng.NextDouble() < 0.35); Stat("race", 1); break;
                case "council": row.World += 14f; EventActions.Council(); break;
                // v0.70
                // v0.78
                case "wall": row.World += 8f; for (int i = 0; i < 4; i++) { row.World += R(9f, 17f) + 6f; DialogueBox.ReadSeconds += 5f; Stat("wall", 1); } break;
                case "wrench": for (int i = 0; i < 5; i++) { row.World += R(10f, 20f); DialogueBox.ReadSeconds += 5f; Stat("wrench", 1); } break;
                case "chairs": for (int i = 0; i < 6; i++) { row.World += R(10f, 20f); DialogueBox.ReadSeconds += 5f; Stat("chairs", 1); } break;
                case "fuse": for (int i = 0; i < 3; i++) { row.World += R(11f, 20f) + R(40f, 85f); DialogueBox.ReadSeconds += 8f; Stat("fuse", 1); } break;
                case "dig": for (int i = 0; i < 4; i++) { row.World += R(12f, 22f) + 8f; DialogueBox.ReadSeconds += 6f; Stat("dig", 1); } break;
                case "seatplan": row.World += 10f; for (int i = 0; i < 3; i++) { row.World += R(40f, 95f); DialogueBox.ReadSeconds += 6f; Stat("seatplan", 1); } break;
                case "groupshot": for (int i = 0; i < 3; i++) { row.World += R(12f, 24f) + R(9f, 18f); DialogueBox.ReadSeconds += 8f; Stat("groupshot", 1); } break;
                case "petition": case "bring": { string k = Story.Current.Key; for (int i = 0; i < 8; i++) { row.World += R(8f, 16f); DialogueBox.ReadSeconds += 6f; Stat(k, 1); } } break;
                case "rally": row.World += 14f; do row.World += R(48f, 75f); while (rng.NextDouble() < 0.4); Stat("rally", 1); break;
                case "clue": for (int i = 0; i < 5; i++) { row.World += R(9f, 17f); DialogueBox.ReadSeconds += 8f; Stat("clue", 1); } break;
                case "spy": for (int i = 0; i < 3; i++) { row.World += R(16f, 38f); Stat("spy", 1); } break;
                case "tour": for (int i = 0; i < 4; i++) { row.World += R(14f, 26f); DialogueBox.ReadSeconds += 18f; Stat("tour", 1); } break;
                case "invite": for (int i = 0; i < 6; i++) { row.World += R(8f, 16f); DialogueBox.ReadSeconds += 4f; Stat("invite", 1); } break;
                // v0.71 第 9、10 章
                case "stormlamp": for (int i = 0; i < 6; i++) { row.World += R(9f, 17f) + R(2f, 6f); Stat("stormlamp", 1); } break;
                case "convoy": row.World += 18f; for (int i = 0; i < 3; i++) { row.World += R(22f, 40f); Stat("convoy", 2); } break;
                case "guide": for (int i = 0; i < 4; i++) { row.World += R(14f, 26f); DialogueBox.ReadSeconds += 20f; Stat("guide", 1); } break;
                case "voice": for (int i = 0; i < 8; i++) { row.World += R(8f, 16f); DialogueBox.ReadSeconds += 6f; Stat("voice", 1); } break;
                case "radio": row.World += 14f; for (int i = 0; i < 3; i++) { row.World += R(9f, 22f); DialogueBox.ReadSeconds += 9f; Stat("radio", 1); } break;
                case "prisms": row.World += 40f; row.Village += 20f; for (int i = 0; i < 3; i++) { row.Village += R(35f, 75f) * (1f + i * 0.2f); DialogueBox.ReadSeconds += 5f; } Story.MaxStat("prisms", 3); break;
                case "hearing": row.World += 14f; CaseFile.Hearing(); break;
                case "murals": row.World += 40f; row.Village += 20f; for (int i = 0; i < 3; i++) { row.Village += R(22f, 40f) * (1f + i * 0.5f); DialogueBox.ReadSeconds += 9f; } Story.MaxStat("murals", 3); break;
                case "barter": if (barterDay == GameState.Day) return false; barterDay = GameState.Day; row.World += 40f; row.Village += 25f; { int n = 0; var of = Village.Today(); for (int i = 0; i < of.Count; i++) if (Village.CanTrade(i, of[i])) { Village.Trade(i, of[i]); row.Village += 5f; n++; } if (n == 0) return false; } break;
                case "fish": if (GameState.Energy < 4) return false; row.World += R(30f, 55f); GameState.Energy -= 2; if (rng.NextDouble() < 0.8) { Stat("fish", 1); GameState.Storage[new[] { "redcarp", "trout", "icefin", "shrimp" }[rng.Next(4)]]++; } break;
                case "decor_placed":
                    if (GameState.Money < 40) return false;
                    GameState.Money -= 40; Stat("decor_placed", 1); row.World += 9f; break;
                default: return false;
            }
            return true;
        }

        static void Events()
        {
            var ev = DailyEvents.Today; row.Event = ev != null ? ev.Id : null;
            var back = EventActions.LoanReturn(); if (back != null) DialogueBox.Play(back, null);
            if (ev == null) return;
            EventActions.Morning(ev);
            switch (ev.Id)
            {
                case "airdrop": row.World += R(22f, 46f) + 6f; EventActions.OpenAirdrop(rng.Next(4)); break;
                case "leak": for (int i = 0; i < 4; i++) { row.World += R(8f, 15f) + 3f; FieldTasks.MarkEvent("leak", i); } EventActions.LeaksDone(); break;
                case "thief": row.World += R(18f, 45f); EventActions.CatchThief(); break;
                case "kettle_sick": for (int i = 0; i < 3; i++) { row.World += R(6f, 12f); FieldTasks.MarkEvent("gear", i); } break;
                case "trader": row.World += 16f; EventActions.Trade(null); break;
                case "meteor_shower": row.World += 40f; break;
            }
        }

        static void Forage()
        {
            row.World += 14f;
            GameState.Storage["ice"] += 1 + rng.Next(3); GameState.Storage["fungus"] += rng.Next(3);
            Stat("got_ice", 1); Stat("got_fungus", 1);
            if (GameState.Day % 3 == 0) { GameState.Minerals["iron"] += 1; Stat("got_iron", 1); GameState.Storage["microbe"] += 1; Stat("got_microbe", 1); }
        }

        // ------------------------------------------------------------ 探勘
        static float Hazard(int L)
        {
            switch (L) { case 1: return GameState.Lv("tank") >= 1 || GameState.Grace ? 0f : 0.4f; case 3: return GameState.SuitRating >= 60 ? 0f : 1.5f; case 4: return GameState.SuitRating >= 100 ? 0f : 2f; } return 0f;
        }

        static void Dive()
        {
            float power = GameState.DrillPower, max = GameState.MaxOxygen * DailyEvents.OxygenMult + Skills.OxygenBonus, ox = max, t = 0;
            int cap = GameState.BagCapacity, used = 0;
            var bag = new Dictionary<string, int>();
            var q = Story.AllDone || Story.State != 1 ? null : Story.Current;
            string qk = q == null || q.Key == null ? "" : q.Key; // 聲望任務沒有 Key
            // 決定今天去多深：任務 → 缺的礦 → 舒服的深度
            // 端菜任務：特產夠了、缺別的（甲殼肉、微生物…）就回赤岩找
            bool dishOther = false;
            if (q != null && qk.StartsWith("dish_") && q.Site != null)
            {
                int left = q.Target - Story.Progress(q); var need = GameState.Recipe(qk.Substring(5)).Needs; string sp0 = DiveSite.Get(q.Site).Special;
                dishOther = GameState.Storage[sp0] >= Math.Min(left, 5) && need.Any(kv => kv.Key != sp0 && GameState.Storage[kv.Key] < kv.Value * left);
            }
            string boss = null; QuestDef site = null; // 第 6 章以後的新潛點
            // 平常：輪流去撿食材和礦，去得了多深就去多深
            int comfy = GameState.Lv("tank") == 0 ? 26 : GameState.Lv("suit") == 0 ? 50 : GameState.Lv("suit") == 1 ? 88 : 122;
            int goal = new[] { comfy, Math.Min(comfy, 48), Math.Min(comfy, 88) }[GameState.Day % 3];
            string[] order = { "rare", "gold", "titanium", "copper", "iron" };
            int[] at = { 122, 90, 48, 24, 20 };
            int cash; var want = Focus(out cash);
            if (q != null && qk != null && qk.StartsWith("got_") && GameState.IsMineral(qk.Substring(4))) want[qk.Substring(4)] = GameState.Minerals[qk.Substring(4)] + 9;
            for (int i = 0; i < order.Length; i++) { int n; if (want.TryGetValue(order[i], out n) && n > GameState.Minerals[order[i]] && GameState.DrillTier >= Tier(order[i])) { goal = at[i]; break; } }
            if (q != null)
            {
                bool ready = Gear().Count == 0; // 裝備還沒好就先去撿材料
                if (qk == "maxdepth" && ready) goal = q.Target + 2;
                if (qk.StartsWith("depth_") && ready) goal = q.Target + 2;
                if (q.Chapter >= 6 && qk.StartsWith("got_") && ready) goal = 110;
                if (qk.StartsWith("dish_") && q.Site != null && ready) goal = dishOther ? (GameState.Storage["pepper"] < 5 && qk == "dish_saltgrill" ? 122 : 60) : 100;
                if ((qk == "got_q_scout" || qk == "got_q_icesample" || qk == "got_q_brace" || qk == "got_q_supply") && ready) goal = 60;
                if (qk == "got_q_core" || qk == "got_q_bigrock" || qk == "got_q_vein") goal = 26; // v0.75
                if (qk == "got_microbe" && ready) goal = 85;
                if ((qk == "got_q_spore" || qk == "got_q_ear") && ready) goal = 94;
                if (qk == "got_q_hum" && ready) goal = 154;
                if (qk == "got_q_lavarock" && ready) goal = 122;
                if (qk == "got_q_reso" && ready) goal = 154;
                if (qk == "beacondeep" && Elevator.Items > 0) goal = 56;
                if (qk == "wells" && Village.Have("microbe") < (3 - Village.FixedCount) * 3) goal = 85;
                if (qk == "village_visit" && ready) goal = 104;
                if (qk == "got_q_ancient" && ready) goal = 125;
                if (qk.StartsWith("boss_") && ready) { boss = qk.Substring(5); goal = q.Chapter >= 6 ? 150 : new Dictionary<string, int> { { "sandworm", 24 }, { "icecrab", 60 }, { "sporequeen", 100 }, { "lavawyrm", 132 } }[boss]; }
                if (q.Goal == Goal.Have && qk == "pepper") goal = 125; // 熔岩層才有辣椒
                if (qk == "boss" && ready) { boss = "guardian"; goal = 160; }
                if (q.Chapter >= 6 && ready && (qk.StartsWith("depth_") || qk.StartsWith("boss_") || qk.StartsWith("got_") || (qk.StartsWith("dish_") && (q.Site != null ? !dishOther : qk == "dish_planetfeast")))) site = q;
            }
            // 有架中繼信標（每 40 公尺一個）就直接從那裡開始
            int start = 0;
            if (GameState.Built.Count >= 6) start = Math.Min(Story.Stat("maxdepth"), goal) / 40 * 40;
            t += 12; // 換裝、走到坑道口
            int m = start, best = start;
            Func<int, float> up = d => Math.Max(0, d - start) / 2f / 4.2f + 6f;                 // 飛回去幾秒
            Func<int, float> reserve = d => up(d) * (1f + Pacing.JetDrain * 0.8f) + 8f;       // 飛回去要幾秒氧氣
            Action<float> pass = s => { t += s; ox -= s * (1f + 0.12f * Pacing.JetDrain + Hazard(LayerAt(m)) + Weather.DiveDrain) + s / 60f * (GameState.Day > 3 ? 9f : 4f) * (1f + LayerAt(m) * 0.25f); };
            Action<string> give = id => { if (used >= cap) return; int n; bag.TryGetValue(id, out n); bag[id] = n + 1; used++; };
            Func<int, float> grab = L =>
            {
                var pool = Loot[L].Select(x => x.Split(':')).Where(x => Tier(x[0]) <= GameState.DrillTier).ToArray();
                int tot = pool.Sum(x => int.Parse(x[1])), k = rng.Next(tot); string id = pool[0][0];
                foreach (var x in pool) { k -= int.Parse(x[1]); if (k < 0) { id = x[0]; break; } }
                float h; float dig = Hard.TryGetValue(id, out h) ? h * LayerHard[L] / power : 1.2f;
                give(id);
                return dig + R(2.2f, 5.2f) / Skills.DiveSpeedMult; // 走過去、插火把、看一下
            };
            string end = "背包滿";
            // 往下挖（路上順手撿）
            while (m < goal)
            {
                int L = LayerAt(m);
                float tile = 0.55f * (0.6f * (1 - m / 180f * 0.75f) + 1.7f * (m / 180f * 0.75f + 0.1f)) * LayerHard[L] / power + 0.45f;
                pass(tile); m += 2;
                if (used < cap * 0.7f && rng.NextDouble() < 0.10) pass(grab(L));
                if (ox < reserve(m)) { end = "氧氣"; break; }
            }
            best = Math.Max(best, m);
            if (boss != null && m >= goal)
            {
                var sp = Bestiary.Get(boss);
                float fight = sp.Hp / (2.2f * power) / 0.45f + 8f, hurt = sp.Damage * (1f - Mathf.Clamp01((GameState.SuitRating - 100) / 300f)) * 3f;
                if (ox > fight * 1.2f + hurt + reserve(m)) { pass(fight); ox -= hurt; Stat(boss == "guardian" ? "boss" : "boss_" + boss, 1); }
            }
            if (q != null && qk == "got_q_scout" && m >= 44) while (Story.Progress(q) < q.Target && ox > reserve(m) + 25f) { pass(R(9f, 20f)); ox -= 10f; Stat("got_q_scout", 1); }
            // v0.75 岩心、大岩石（一次最多 3 個）、電擊網（3 次中 2 次）、插火把
            if (q != null && (qk == "got_q_core" || qk == "got_q_bigrock") && m >= 12) for (int i = 0; i < 3 && Story.Progress(q) < q.Target && ox > reserve(m) + 20f; i++) { pass(R(14f, 28f)); Stat(qk, 1); }
            if (q != null && qk == "netted") { if (Kitchen.Nets == 0) Kitchen.Nets += 3; while (Kitchen.Nets > 0 && Story.Progress(q) < q.Target && ox > reserve(m) + 14f) { pass(R(8f, 18f)); Kitchen.Nets--; if (rng.NextDouble() < 0.67) { Stat("netted", 1); give("meat"); give("meat"); } } }
            if (q != null && qk == "torch_placed") { int n = Math.Min(q.Target, GameState.Torches); pass(n * 2f); GameState.Torches -= n; Stat("torch_placed", n); if (GameState.Torches < 10) { GameState.Torches += 10; GameState.Money -= Math.Min(GameState.Money, GameState.TorchPrice); } }
            // v0.74 冰樣（一層一份，一次最多 4 份）、支撐架（按住不放）、埋在石頭裡的補給箱
            if (q != null && qk == "got_q_icesample" && m >= 44) for (int i = 0; i < 4 && Story.Progress(q) < q.Target && ox > reserve(m) + 16f; i++) { pass(R(9f, 20f)); Stat("got_q_icesample", 1); }
            if (q != null && qk == "got_q_brace" && m >= 44) for (int i = 0; i < 2 && Story.Progress(q) < q.Target && ox > reserve(m) + 22f; i++) { do pass(R(11f, 22f)); while (rng.NextDouble() < 0.15); Stat("got_q_brace", 1); }
            if (q != null && qk == "got_q_supply" && m >= 44) for (int i = 0; i < 2 && Story.Progress(q) < q.Target && ox > reserve(m) + 26f; i++) { pass(R(14f, 30f)); Stat("got_q_supply", 1); }
            // v0.73 孢子寶寶（帶回來才算，偶爾嚇到走散）、火山岩（抱著飛回去很慢）、共鳴器、架中繼信標
            if (q != null && qk == "got_q_spore" && m >= 76) for (int i = 0; i < 2 && Story.Progress(q) < q.Target && ox > reserve(m) + 22f; i++) { pass(R(10f, 22f) + (rng.NextDouble() < 0.3 ? 10f : 0f)); if (rng.NextDouble() < 0.92) Stat("got_q_spore", 1); }
            if (q != null && qk == "got_q_lavarock" && m >= 112 && ox > reserve(m) * 1.5f + 18f) { pass(R(8f, 20f)); if (ox > reserve(m) * 1.4f) { pass(up(m) * 0.6f); Stat("got_q_lavarock", 1); } }
            if (q != null && qk == "got_q_reso" && m >= 142) for (int i = 0; i < 2 && Story.Progress(q) < q.Target && ox > reserve(m) + 26f; i++) { pass(R(14f, 28f)); if (rng.NextDouble() < 0.35) ox -= 7f; Stat("got_q_reso", 1); }
            // v0.78 潮濕的地方、聽岩壁、調音（一次最多 2 個）
            if (q != null && ((qk == "got_q_vein" && m >= 12) || (qk == "got_q_ear" && m >= 76) || (qk == "got_q_hum" && m >= 142))) for (int i = 0; i < 2 && Story.Progress(q) < q.Target && ox > reserve(m) + 20f; i++) { pass(R(11f, 24f)); Stat(qk, 1); }
            if (q != null && qk == "beacondeep" && m >= Story.BeaconDeep && Elevator.Items > 0) { pass(4f); Elevator.Items -= 1; Elevator.Add(DivePhase.SURF + m / DivePhase.METERS_PER_TILE, 20); }
            if (q != null && qk == "photos") for (int i = 0; i < 3 && Story.Progress(q) < q.Target && ox > reserve(m) + 8f; i++) { pass(R(4f, 9f)); if (rng.NextDouble() < 0.85) Stat("photos", 1); }
            bool village = Village.Seeking && m >= 104;
            if (q != null && qk == "got_q_ancient" && m >= 110) { int n = 1 + rng.Next(2); pass(n * 14f); Stat("got_q_ancient", n); }
            if (site != null)
            {
                if (site.Key.StartsWith("depth_")) Story.MaxStat(site.Key, m);
                else if (site.Key.StartsWith("got_q_") && site.Id != "c7_relic" && site.Id != "c8_drone") // v0.70 水樣、種子、古燈、感測器
                {
                    int per = site.Key == "got_q_seedpod" || site.Key == "got_q_vent" || site.Key == "got_q_slab" || site.Key == "got_q_echo" || new[] { "got_q_light", "got_q_glyph", "got_q_gpart", "got_q_wing", "got_q_wind", "got_q_rope", "got_q_small", "got_q_ember", "got_q_rain" }.Contains(site.Key) ? 2 : 4;
                    for (int i = 0; i < per && Story.Progress(site) < site.Target && ox > reserve(m) + 20f; i++) { pass(R(11f, 24f) + (site.Key == "got_q_vent" || site.Key == "got_q_echo" || site.Key == "got_q_gpart" || site.Key == "got_q_wind" ? 6f : 0f)); Stat(site.Key, 1); }
                }
                else if (site.Key.StartsWith("got_")) { int n = site.Target <= 1 ? 1 : 2 + rng.Next(3); pass(n * 12f); Stat(site.Key, n); }
                else if (site.Key == "dish_planetfeast") { foreach (var id in new[] { "lakeprawn", "crystalherb", "volcsalt", "canyonfig", "corehoney" }) if (GameState.Storage[id] == 0) { GameState.Storage[id] += 1 + rng.Next(3); break; } }
            }
            // v0.70：任務要端的菜用到潛點特產
            if (site != null && site.Site != null && DiveSite.Get(site.Site).Special != null)
            {
                string sp = DiveSite.Get(site.Site).Special; int n = site.Key.StartsWith("dish_") ? 5 + rng.Next(4) : rng.Next(3);
                for (int i = 0; i < n && ox > reserve(m); i++) { pass(R(5f, 10f)); give(sp); }
            }
            while (used < cap && ox > reserve(m)) { pass(grab(LayerAt(m))); }
            if (used < cap) end = "氧氣";
            if (!village) t += up(m);
            row.Dive += t; row.Depth = best; row.BagUsed = used; row.DiveEnd = end;

            // 結算（跟 GameManager.OnDiveFinished 一樣記帳）
            foreach (var kv in bag)
            {
                if (GameState.IsMineral(kv.Key)) { GameState.Minerals[kv.Key] += kv.Value; Stat("ore", kv.Value); }
                else GameState.Storage[kv.Key] += kv.Value;
                Stat("got_" + kv.Key, kv.Value);
                if (GameState.IsMineral(kv.Key)) Skills.AddXp("explore", kv.Value);
            }
            Story.MaxStat("maxdepth", best);
            GameState.Flags["today_depth"] = Math.Max(GameState.Flag("today_depth"), best);
            Goals.AddXp(best / 20);
            Automation.DailyProduce();
            Story.Tick(); Goals.Check();
            row.Result += 9f;
            if (village) VisitVillage();
        }

        static void VisitVillage()
        {
            inVillage = true;
            GameState.Flags["village_found"] = 1;
            Story.MaxStat("village_visit", 1); Story.Tick();
            row.Village += 45f; TalkQuests(); DoVillage();
            inVillage = false;
        }

        static void DoVillage()
        {
            if (Story.AllDone) return;
            for (int guard = 0; guard < 3; guard++)
            {
                if (Story.Current.Id == "c3_wells" && Story.State == 1)
                    for (int i = 0; i < 3; i++)
                        if (!Village.WellFixed(i) && Village.Have("microbe") >= 3) { GameState.Storage["microbe"] -= 3; GameState.Flags["well_" + i] = 1; Story.MaxStat("wells", Village.FixedCount); row.Village += 10f; }
                if (Story.Current.Id == "c3_runes" && Story.State == 1)
                    for (int i = 0; i < 3; i++) if (!Village.Rune(i)) { Village.SolveRune(i); row.Village += 45f; }
                Story.Tick(); TalkQuests();
            }
        }

        // ------------------------------------------------------------ 晚上
        class P { public C For; public string Dish = ""; public float T; }
        class C { public int Mood; public bool Tour; public string Dish; public float Pat, Max, T, Tip; public int State; public bool Asked; }
        static void Night()
        {
            row.Prep += 25f;
            if (Story.DuelQuest != null && Story.DuelWait == 0) Story.AcceptDuel(); // v0.72：準備好就應戰
            var sq = Story.NightQuest(); bool free = Story.FreeNight;
            var q = Story.AllDone || Story.State != 1 ? null : Story.Current;
            var plan = Kitchen.AutoPlan(q != null && q.Key != null && q.Key.StartsWith("dish_") ? q.Key.Substring(5) : null);
            var rem = new Dictionary<string, int>(GameState.Storage);
            foreach (var r in GameState.Recipes) foreach (var kv in r.Needs) rem[kv.Key] -= kv.Value * plan[r.Id];
            Kitchen.AllocatePrime(plan); GameState.Storage = rem; Kitchen.ClampAll();
            var stock = new Dictionary<string, int>(plan);

            float nightLen = Pacing.NightLength, left = nightLen, spawnT = 1.2f, cook = 0, dt = 0.1f, clickCd = 0;
            var pots = new[] { new P(), new P(), new P() }; int run = 0; bool firstN = Story.Stat("best_night") == 0; int income = 0,  served = 0, lost = 0, vip = 0, spawned = 0, sweet = 0;
            var cs = new List<C>();
            float cookTime = Pacing.CookTime * DailyEvents.CookMult * (GameState.Hired("cook") ? (GameState.Trained("cook") ? 0.5f : 0.65f) : 1f);
            bool special = Story.NightQuest() != null && Story.NightQuest().Goal == Goal.MaxStat;
            // v0.69 停電（發電機熄火約 3 秒搖得回來）、觀光團、菜色
            bool candle = DailyEvents.Is("night_blackout") || (q != null && (q.NightRule == "candle" || q.NightRule == "cold")); float powerT = 16f, outT = 0; var kinds = new HashSet<string>(); int tour = 0, tourOk = 0; bool toured = false;
            bool shift = q != null && q.NightRule == "ship"; int ship = 0, ships = q != null && q.Id == "c6_order" ? 5 : 4, perShip = !shift || q.Id == "c1_shift" ? 5 : Math.Min(q.Id == "c6_order" ? 7 : 6, Math.Max(5, GameState.Seats - 1)); float shipT = 4f; // v0.75 換班日：一船五個人，四趟
            while (left > 0)
            {
                if (candle) { if (outT > 0) outT -= dt; else { powerT -= dt; if (powerT <= 0) { outT = R(2f, 4f); powerT = R(17f, 26f); } } }
                if (!toured && Pacing.IsRush(1f - left / nightLen) && DailyEvents.Is("tour_group"))
                {
                    toured = true; var td = stock.OrderByDescending(kv => kv.Value).First();
                    tour = Math.Min(5, Math.Min(td.Value, GameState.Seats - cs.Count(c => c.State < 3)));
                    for (int i = 0; i < tour; i++) cs.Add(new C { Dish = td.Key, Pat = 32f * GameState.PatienceMult, Max = 32f * GameState.PatienceMult, T = R(2f, 6f), Tip = 1.5f, Tour = true });
                }
                left -= dt; spawnT -= dt; clickCd -= dt;
                if (cs.All(c => c.State == 3) && !stock.Any(kv => kv.Value > 0)) row.Idle += dt;
                if (shift && ship < ships)
                {
                    spawnT = 6f; shipT -= dt;
                    if (ship > 0 && shipT > 10f && cs.All(c => c.State == 3)) shipT = 10f;
                    if (shipT <= 0)
                    {
                        ship++; shipT = Math.Max(18f, (left - 22f) / (ships - ship + 1));
                        for (int i = 0; i < perShip && cs.Count(c => c.State < 3) < GameState.Seats; i++)
                        {
                            var opt = new List<string>(); foreach (var kv in stock) for (int k = 0; k < kv.Value - cs.Count(c => c.State < 2 && c.Dish == kv.Key); k++) opt.Add(kv.Key);
                            if (opt.Count > 0) cs.Add(new C { Dish = opt[rng.Next(opt.Count)], Pat = 32f * GameState.PatienceMult, Max = 32f * GameState.PatienceMult, T = R(2f, 4.2f) + i * 0.5f, Tip = 1.5f });
                        }
                    }
                }
                if (spawnT <= 0)
                {
                    spawnT = R(Pacing.SpawnMin, Pacing.SpawnMax) * Pacing.RushMult(1f - left / nightLen) * Pacing.RepSpawn(GameState.Reputation) * GameState.SpawnMult * (special ? 0.8f : 1f);
                    if (cs.Count(c => c.State < 3) < GameState.Seats)
                    {
                        var opt = new List<string>();
                        foreach (var kv in stock) { int av = kv.Value - cs.Count(c => c.State < 2 && c.Dish == kv.Key && !ReferenceEquals(c, null)); for (int k = 0; k < av * (Kitchen.IsTrend(kv.Key) ? 3 : 1); k++) opt.Add(kv.Key); }
                        if (opt.Count > 0)
                        {
                            spawned++;
                            float p = new[] { 22f, 16f, 19f, 30f }[rng.Next(4)] * GameState.PatienceMult;
                            var sw = q != null && q.NightRule == "sweet" && rng.NextDouble() < 0.72 ? opt.Where(o => Calendar.Flavors(GameState.Recipe(o)).Contains("甜")).ToList() : null; // v0.73 小朋友點甜的
                            var c = new C { Dish = sw != null && sw.Count > 0 ? sw[rng.Next(sw.Count)] : opt[rng.Next(opt.Count)], Pat = p, Max = p, T = R(2f, 4.2f), Tip = R(0.5f, 1.6f) };
                            if (!firstN) { double md = rng.NextDouble(); c.Mood = md < 0.14 ? 1 : md < 0.28 ? 2 : 0; if (c.Mood == 1) c.Pat = c.Max = c.Max * 0.65f; } // v0.81
                            cs.Add(c);
                        }
                    }
                }
                foreach (var c in cs)
                {
                    if (c.State == 0) { c.T -= dt; if (c.T <= 0) { c.State = 1; c.T = R(0.6f, 2.2f); } }          // 走到座位 → 等（玩家看到要一下）
                    else if (c.State == 1) { c.Pat -= dt; c.T -= dt; if (!c.Asked && c.T <= 0 && clickCd <= 0) { c.Asked = true; clickCd = 0.5f; } if (c.Pat <= 0) { c.State = 3; lost++; } }
                    else if (c.State == 2) { c.T -= dt; if (c.T <= 0) c.State = 3; }
                }
                // v0.81 三個爐子：接單就下鍋；起鍋的時機 45% 完美、50% 普通、5% 焦掉
                foreach (var p in pots)
                {
                    if (p.Dish == "")
                    {
                        var next = cs.FirstOrDefault(c => c.State == 1 && c.Asked && stock[c.Dish] > 0 && pots.All(o => o.For != c));
                        if (next != null) { p.For = next; p.Dish = next.Dish; stock[p.Dish]--; p.T = cookTime * (p.Dish == "mash" ? 0.7f : 1f) + R(0.2f, 1.6f); }
                        continue;
                    }
                    if (outT <= 0) p.T -= dt;
                    if (p.T > 0) continue;
                    var target = p.For; if (target == null || target.State != 1) target = cs.FirstOrDefault(c => c.State == 1 && c.Dish == p.Dish && pots.All(o => o == p || o.For != c));
                    if (target == null) continue; // 放在鍋子裡等下一個點這道的人
                    {
                        var r = GameState.Recipe(p.Dish); p.Dish = ""; p.For = null;
                        double ql = rng.NextDouble(); int qy = ql < 0.45 ? 2 : ql < 0.95 ? 1 : 0; run = qy == 2 ? run + 1 : 0;
                        bool prime = Kitchen.TakePrime(r.Id), hot = Kitchen.IsTrend(r.Id);
                        float mult = (hot ? Kitchen.TrendPriceMult : 1f) * (prime ? 1.5f : 1f) * (qy == 2 ? 1.25f * (1f + 0.04f * Math.Max(0, Math.Min(run - 1, 5))) : qy == 1 ? 1f : 0.5f);
                        float tipm = (qy == 2 ? 1.5f : qy == 1 ? 1f : 0f) * (target.Mood == 1 ? 2f : target.Mood == 2 ? (qy == 2 ? 3f : 0f) : 1f);
                        int price = Mathf.RoundToInt(GameState.DishPrice(r) * GameState.PriceMult * mult), tip = Mathf.RoundToInt(GameState.DishPrice(r) * 0.4f * target.Tip * (target.Pat / target.Max) * GameState.TipMult * mult * tipm);
                        if (free) price = tip = 0;
                        if (Calendar.Flavors(r).Contains("甜")) sweet++;
                        kinds.Add(r.Id); if (target.Tour && ++tourOk == tour) { int g = Math.Max(EventActions.Scale(60), GameState.DishPrice(r) * tour); GameState.Money += g; income += g; GameState.Reputation += 6; }
                        income += price + tip; served++; GameState.Money += price + tip;
                        if (prime) Stat("prime_served", 1);
                        Stat("served", 1); Stat("dish_" + r.Id, 1); Skills.AddXp("cook", 2);
                        GameState.Reputation += r.Id == "mash" || qy == 0 ? 0 : GameState.RepPerServe + (prime ? 1 : 0) + (target.Mood == 2 && qy == 2 ? 1 : 0);
                        if (free) GameState.Reputation += 2;
                        if (q != null && q.NightRule == "vip" && vip < 3 && served >= 2 + vip * 4) { vip++; Story.MaxStat(q.Key, vip); }
                        target.State = 2; target.T = Pacing.EatTime;
                    }
                }
            }
            foreach (var kv in stock) if (kv.Key != "mash") foreach (var n in GameState.Recipe(kv.Key).Needs) GameState.Storage[n.Key] += n.Value * kv.Value; // 沒煮完的退回
            Kitchen.ReturnPrime();
            row.Night += nightLen; row.Served = served; row.Income = income; row.Lost = lost;
            if (q != null && q.Key == "menu_kinds") Story.MaxStat("menu_kinds", kinds.Count);
            EventActions.NightReport(served, lost, kinds.Count, tour > 0 && tourOk >= tour);
            if (sq != null && sq.Goal == Goal.MaxStat && sq.NightRule != "vip")
            {
                List<int[]> l; if (!nights.TryGetValue(sq.Id, out l)) nights[sq.Id] = l = new List<int[]>();
                l.Add(new[] { GameState.Slot, Story.NightScore(sq, income, served, lost, sweet) });
            }
            Story.MaxStat("best_night", income); Story.RecordNight(income, served, lost, sweet); Goals.NoteIncome(income); Stat("income", income);
            Goals.AddXp(served / 3); Skills.AddXp("manage", income / 25);
            GameState.Money = Math.Max(0, GameState.Money - GameState.Wages);
            Story.Tick(); Goals.Check(); row.Result += 9f;
        }

        // ------------------------------------------------------------ 一整天
        static int orders;
        static readonly List<string> stuckAt = new List<string>();
        static List<DayRow> Play(int seed, int untilChapter, int maxDays)
        {
            rng = new System.Random(seed); UnityEngine.Random.R = new System.Random(seed * 7 + 1);
            GameState.Reset(); GameState.Slot = seed; GameState.Flags["ending10_shown"] = 1; // 不播結局畫面
            var log = new List<DayRow>();
            while (GameState.Day <= maxDays && !Story.AllDone && Story.Current.Chapter <= untilChapter)
            {
                row = new DayRow { Day = GameState.Day, Ch = Story.Current.Chapter }; log.Add(row);
                DialogueBox.ReadSeconds = 0; inVillage = false;
                Kitchen.EnsureInit(); Story.Migrate(); if (GameState.Flag("trend") == 0) Kitchen.RollTrend();
                Goals.Morning(); Calendar.Morning(); Skills.Migrate(); var w = Weather.Today;
                row.World += 14f;
                int arr = Colony.ProcessArrivals().Count; row.World += arr * 9f;
                Events();
                TalkQuests();
                for (int k = 0; k < 24; k++) { Spend(); TalkQuests(); if (!FieldWork()) break; Story.Tick(); TalkQuests(); }
                if (Village.PassageOpen && !Story.AllDone && (Story.Current.Id == "c3_wells" || Story.Current.Id == "c3_runes") && (Story.Current.Id == "c3_runes" || Village.Have("microbe") >= 3)) { inVillage = true; row.World += 20f; row.Village += 20f; DoVillage(); inVillage = false; }
                Farm(); Forage();
                if (SideContent.CanDeliverOrder && !(Story.State == 1 && Story.Current.Goal == Goal.Have)) { SideContent.DeliverOrder(); row.World += 12f; orders++; } // v0.72 週訂單
                Story.Tick(); TalkQuests(); Spend();
                foreach (var k in GameState.FoodIds) if (GameState.Storage[k] > 0) { }
                if (GameState.Day > 6) row.World += 25f; // 聊天、送禮、逛街
                row.World += 16f; // 走去南門
                Dive();
                if (GameState.Has("diner")) Night();
                row.Money = GameState.Money; row.Rep = GameState.Reputation; row.Talk = DialogueBox.ReadSeconds;
                Ranch.AdvanceDay(); GameState.Day += 1; GameState.AdvanceFarmDay(); GameState.MorningGather(); Automation.Morning(); DailyEvents.Roll(); Kitchen.AdvanceDay(); Kitchen.RollTrend(); Story.Tick();
            }
            if (!Story.AllDone && GameState.Day > maxDays) stuckAt.Add(Story.Current.Id + " 狀態" + Story.State + " 進度" + Story.Progress(Story.Current) + " 背包" + string.Join(",", GameState.Minerals.Select(kv => kv.Key + kv.Value).ToArray()) + " 裝備" + string.Join(",", new[] { "tank", "suit", "drill", "bag" }.Select(k => k + GameState.Lv(k)).ToArray()));
            return log;
        }

        public static void Main(string[] a)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            int until = a.Length > 0 ? int.Parse(a[0]) : 4, runs = a.Length > 1 ? int.Parse(a[1]) : 30;
            verbose = a.Length > 2;
            var all = new List<List<DayRow>>();
            int only; if (int.TryParse(Environment.GetEnvironmentVariable("SEED"), out only)) all.Add(Play(only, until, 230)); // 只跑一場：SEED=17 run.sh 11 1 v
            else for (int s = 1; s <= runs; s++) all.Add(Play(s, until, 230));
            if (verbose) Console.WriteLine("天數最多的場次：" + string.Join("　", all.Select((l, i) => new { i, n = l.Count }).OrderByDescending(x => x.n).Take(5).Select(x => (x.i + 1) + "（" + x.n + " 天）").ToArray()));
            Func<IEnumerable<float>, float> med = xs => { var l = xs.OrderBy(x => x).ToList(); return l.Count == 0 ? 0 : l[l.Count / 2]; };
            Console.WriteLine("章 | 天數(中位) 最少~最多 | 小時 | 一天平均分鐘 | 早上 探勘 村子 備菜 晚上 結算 對話 (秒/天) | 章末資金 聲望 | 客人/晚 營收/晚 生氣/晚 賣完空等秒 | 背包先滿%");
            for (int ch = 1; ch <= until; ch++)
            {
                var per = all.Select(l => l.Where(r => r.Ch == ch).ToList()).Where(l => l.Count > 0).ToList();
                if (per.Count == 0) continue;
                var rows = per.SelectMany(x => x).ToList(); var nights = rows.Where(r => r.Night > 0).ToList();
                Console.WriteLine("{0} | {1} ({2}~{3}) | {4:0.0} h | {5:0.0} 分 | {6:0} {7:0} {8:0} {9:0} {10:0} {11:0} {12:0} | ${13:0} ★{14:0} | {15:0.0} ${16:0} {17:0.0} {19:0} | {18:0}%", ch, med(per.Select(l => (float)l.Count)), per.Min(l => l.Count), per.Max(l => l.Count), med(per.Select(l => l.Sum(r => r.Total) / 3600f)), rows.Average(r => r.Total) / 60f,
                    rows.Average(r => r.World), rows.Average(r => r.Dive), rows.Average(r => r.Village), rows.Average(r => r.Prep), rows.Average(r => r.Night), rows.Average(r => r.Result), rows.Average(r => r.Talk), med(per.Select(l => (float)l.Last().Money)), med(per.Select(l => (float)l.Last().Rep)),
                    nights.Count == 0 ? 0 : nights.Average(r => r.Served), nights.Count == 0 ? 0 : nights.Average(r => r.Income), nights.Count == 0 ? 0 : nights.Average(r => r.Lost), 100f * rows.Count(r => r.DiveEnd == "背包滿") / rows.Count, nights.Count == 0 ? 0 : nights.Average(r => r.Idle));
            }
            Console.WriteLine("合計 {0:0} 天、{1:0.0} 小時；沒打完的場次 {2}/{3}", med(all.Select(l => (float)l.Count)), med(all.Select(l => l.Sum(r => r.Total) / 3600f)), all.Count(l => l.Count >= 230), runs);
            var stuck = stuckAt.GroupBy(x => x).Select(g => g.Key + " ×" + g.Count()).ToArray(); if (stuck.Length > 0) Console.WriteLine("卡在：" + string.Join("　", stuck));
            // 每個任務花幾天：中位／最多（最多很大＝可能會卡人）
            var span = new Dictionary<string, List<int>>();
            foreach (var l in all) { int prev = 0; foreach (var r in l) foreach (var id in r.Done.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries)) { List<int> x; if (!span.TryGetValue(id, out x)) span[id] = x = new List<int>(); x.Add(r.Day - prev); prev = r.Day; } }
            Console.WriteLine("任務天數（中位/最多）：" + string.Join("　", StoryData.Quests.Where(q => span.ContainsKey(q.Id)).Select(q => q.Id + " " + span[q.Id].OrderBy(x => x).ElementAt(span[q.Id].Count / 2) + "/" + span[q.Id].Max()).ToArray()));
            Console.WriteLine("特別夜（目標｜第一次成績 最差 1/4 位 中位｜第一次就過｜平均挑戰次數）：");
            foreach (var q in StoryData.Quests.Where(q => nights.ContainsKey(q.Id)))
            {
                var first = nights[q.Id].GroupBy(x => x[0]).Select(g => g.First()[1]).OrderBy(x => x).ToList();
                Console.WriteLine("  {0} {1}：{2}｜{6} {7} {3}｜{4:0}%｜{5:0.0}", q.Id, q.Title, q.Target, first[first.Count / 2], 100f * first.Count(x => x >= q.Target) / first.Count, nights[q.Id].Count / (float)first.Count, first[0], first[first.Count / 4]);
            }
            Console.WriteLine("週訂單平均一場交 {0:0.0} 張", orders / (float)runs);
            if (!verbose) return;
            var evs = new Dictionary<string, int>(); foreach (var l in all) foreach (var r in l) if (r.Event != null) { int n; evs.TryGetValue(r.Event, out n); evs[r.Event] = n + 1; }
            Console.WriteLine("事件次數：" + string.Join("　", evs.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + " " + kv.Value).ToArray()));
            foreach (var r in all[0]) Console.WriteLine("第{0,3}天 ch{1} {2,4:0.0}分 | 早{3,3:0} 探{4,3:0}({5}m,{6}件,{7}) 晚{8,3:0} 話{9,3:0} | 客{10,2} ${11,4} | 存${12,5} ★{13,3} | {14}", r.Day, r.Ch, r.Total / 60f, r.World, r.Dive, r.Depth, r.BagUsed, r.DiveEnd, r.Night, r.Talk, r.Served, r.Income, r.Money, r.Rep, r.Done);
        }
    }
}
