using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>一個潛點（v0.63，第 6～10 章）：地形借用某一層的樣子、有自己的特產食材和 Boss。</summary>
    public class SiteDef
    {
        public string Id, Name, Desc;
        public int Chapter;            // 第幾章開放
        public int[] Map;              // 原本 5 層 → 這個潛點每一段深度用哪一層的地形、礦物、生物、危險
        public string Boss;            // 圖鑑裡的 Boss 生物 id
        public int AirX = 112;         // v0.82：氣閘在地圖的哪裡（格）
        public string Special;         // 特產食材（地上撿）
        public float SpecialRate = 0.05f;
        public string Quest;           // 任務道具（q_ 開頭，撿到直接記進統計，不進背包）
        public int QuestCount;         // 每次下潛最多放幾個任務道具
        public string Color = "#4fe3ff";
        public string Ground = "#b5653c"; // v0.83：遠方平原的顏色
        public string Sun = "#ffd9b8", Air = "#8a6a5e"; // v0.83：陽光和環境光的顏色
    }

    /// <summary>
    /// 潛點（v0.63）：在氣閘出發時選。赤岩地底是原本的地圖；第 6 章起每章開放一個新潛點。
    /// 地形用 Map 換掉每段深度的「地層」，所以危險、礦物、生物、洞穴形狀、顏色都會跟著變。
    /// 只有赤岩地底能架中繼信標。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class DiveSite
    {
        public static readonly SiteDef[] All =
        {
            new SiteDef { Id = "main", Name = "赤岩地底", Chapter = 1, Map = new[] { 0, 1, 2, 3, 4 }, Boss = "guardian",
                Desc = "殖民地正下方。紅土、冰窟、菌洞、熔岩、深淵五層，最深處有守護巨獸。" },
            new SiteDef { Id = "icelake", Sun = "#f0f4ff", Air = "#7c8698", Ground = "#c4dcea", AirX = 92, Name = "北極冰下湖", Chapter = 6, Map = new[] { 1, 1, 1, 1, 1 }, Boss = "frosteel",
                Special = "lakeprawn", SpecialRate = 0.07f, Color = "#9fe6ff",
                Desc = "北極冰冠底下的古老湖泊。上半是冰窟，84 公尺以下是湖水，可以游泳。湖底有冰原霜鰻，特產：冰湖晶蝦。" },
            new SiteDef { Id = "temple", Sun = "#f6f0c8", Air = "#6c7c6c", Ground = "#4a7c54", AirX = 136, Name = "晶語族古代神殿", Chapter = 7, Map = new[] { 2, 2, 2, 4, 4 }, Boss = "templemech",
                Special = "crystalherb", SpecialRate = 0.06f, Quest = "q_relic", QuestCount = 3, Color = "#b8ffd0",
                Desc = "晶語族村落下方的神殿。上半是菌洞，下半是結晶深淵。散落著祖先的遺物，深處有遺跡守衛機兵。特產：晶語香草。" },
            new SiteDef { Id = "lavatube", Sun = "#ffc49c", Air = "#80585a", Ground = "#4a2c30", AirX = 116, Name = "奧林帕斯熔岩管", Chapter = 8, Map = new[] { 3, 3, 3, 3, 3 }, Boss = "fireray",
                Special = "volcsalt", SpecialRate = 0.06f, Quest = "q_drone", QuestCount = 1, Color = "#ff8a3a",
                Desc = "太陽系最高的火山底下的熔岩管，全程高溫。深處有火焰飛鰩。特產：火山鹽。" },
            new SiteDef { Id = "canyon", Ground = "#c07040", AirX = 78, Name = "水手谷峽谷", Chapter = 9, Map = new[] { 0, 0, 0, 2, 3 }, Boss = "stormeye",
                Special = "canyonfig", SpecialRate = 0.06f, Color = "#ffcc80",
                Desc = "火星最大的峽谷。紅土又深又長，谷底接到菌洞和熔岩。沙暴之眼在這裡。特產：峽谷沙棗。" },
            new SiteDef { Id = "core", Sun = "#e2ccff", Air = "#76668e", Ground = "#4c3a80", AirX = 124, Name = "地心洞窟", Chapter = 10, Map = new[] { 4, 4, 4, 4, 4 }, Boss = "shadow",
                Special = "corehoney", SpecialRate = 0.06f, Color = "#c896ff",
                Desc = "岩床以下，火星之心的正下方。整片都是深淵，高壓又黑暗。心臟的影子在最深處。特產：地心晶蜜。" },
        };

        static SiteDef current;
        /// <summary>這次下潛的潛點（出發前選好；回到地面後重設成赤岩地底）。</summary>
        public static SiteDef Current { get { return current ?? All[0]; } set { current = value; } }
        public static bool Main { get { return Current.Id == "main"; } }
        public static SiteDef Get(string id) { return All.FirstOrDefault(s => s.Id == id); }

        /// <summary>這個潛點開放了沒（到了那一章，或主線已經走過那一章）。</summary>
        public static bool Open(SiteDef s)
        {
            if (s.Chapter <= 1) return true;
            if (GameState.Flag("site_" + s.Id) > 0) return true;
            if (GameState.Flag("opening") == 0) return false;
            int i = Array.FindIndex(StoryData.Quests, x => x.Chapter == s.Chapter);
            if (i < 0) return false;
            bool open = Story.AllDone || Story.Index > i || (Story.Index == i && Story.State > 0);
            if (open) GameState.Flags["site_" + s.Id] = 1;
            return open;
        }

        public static List<SiteDef> OpenSites() { return All.Where(Open).ToList(); }

        /// <summary>目前任務想要你去哪個潛點（顯示「★任務」用）。</summary>
        public static string QuestSite()
        {
            if (Story.AllDone || Story.State != 1) return null;
            var q = Story.Current;
            return q.Site;
        }

        public static int Layer(int natural) { return Current.Map[Mathf.Clamp(natural, 0, 4)]; }
    }

    /// <summary>出發時選潛點的視窗。</summary>
    public class SitePicker : MonoBehaviour
    {
        public static bool IsOpen;
        Action<SiteDef> onPick;
        Action onCancel;

        public static void Open(Transform parent, Action<SiteDef> pick, Action cancel)
        {
            if (IsOpen) return;
            var go = new GameObject("SitePicker");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<SitePicker>();
            p.onPick = pick;
            p.onCancel = cancel;
        }

        void Start()
        {
            IsOpen = true;
            Dialog.OpenCount++;
            var canvas = Ui.MakeCanvas(transform, 45);
            var shade = Ui.Image(canvas.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.85f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var v = Ui.CenterPanel(canvas.transform, 820);
            Ui.Header(v.transform, "要去哪個潛點？", 30);
            Ui.Label(v.transform, "今天在地面的時間就到這裡。探勘車會送你到選好的潛點。", 18, new Color(1, 1, 1, 0.75f), true, TextAnchor.MiddleCenter);
            string qs = DiveSite.QuestSite();
            foreach (var s in DiveSite.OpenSites())
            {
                var site = s;
                string tag = s.Id == qs ? "<color=#ffd24a>★任務　</color>" : "";
                string best = Story.Stat("depth_" + s.Id) > 0 ? "　最深 " + Story.Stat("depth_" + s.Id) + " 公尺" : (s.Id == "main" ? "" : "　還沒去過");
                var b = Ui.Button(v.transform, tag + "<color=" + s.Color + ">" + s.Name + "</color><size=14><color=#9ab4cc>" + best + "</color>\n" + s.Desc + "</size>",
                                  () => Pick(site), 20);
                Ui.Size(b, -1, 72);
                Ui.ButtonText(b).alignment = TextAnchor.MiddleLeft;
            }
            Ui.Button(v.transform, "取消（ESC）", Cancel, 20, true);
        }

        void Update() { if (Keys.EscPressed) Cancel(); }

        void Pick(SiteDef s) { Close(); if (onPick != null) onPick(s); }
        void Cancel() { Close(); if (onCancel != null) onCancel(); }

        void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Dialog.OpenCount = Mathf.Max(0, Dialog.OpenCount - 1);
            Destroy(gameObject);
        }

        void OnDestroy() { if (IsOpen) { IsOpen = false; Dialog.OpenCount = Mathf.Max(0, Dialog.OpenCount - 1); } }
    }
}

namespace MarsDiner
{
    /// <summary>v0.63：潛點的 Boss、特產與任務道具。</summary>
    public partial class DivePhase
    {
        /// <summary>這隻 Boss 原本的圖鑑資料（換階段時 Sp 會換成加速版，名字、圖都從這裡拿）。</summary>
        static Species BossSp(Crawler c)
        {
            var sp = c.Sp != null ? Bestiary.Get(c.Sp.Id) : null;
            return sp ?? Bestiary.Get("guardian");
        }

        void SpawnBoss()
        {
            var sp = Bestiary.Get(DiveSite.Current.Boss);
            if (sp == null) return;
            // v0.72：劇情還沒講到牠之前不會出現，才不會先打倒了、之後才聽說有這隻
            var bq = System.Array.Find(StoryData.Quests, q => q.Key == "boss_" + sp.Id);
            if (bq != null && !Colony.Legacy && !Story.Reached(bq.Id)) return;
            var size = sp.Move == Move.Fly ? new Vector2(1.6f, 1.0f) : new Vector2(1.6f, 1.05f);
            for (int k = 0; k < 4000; k++)
            {
                int x = rng.Next(4, COLS - 5), y = rng.Next(SURF + 72, ROWS - 2);
                if (Cell(x, y) == EMPTY && Cell(x + 1, y) == EMPTY && Cell(x, y - 1) == EMPTY && Cell(x + 1, y - 1) == EMPTY && Solid(x, y + 1))
                {
                    Arena(x, y); // v0.81
                    var g = new Crawler { Pos = new Vector2(x + 0.1f, y + 1 - size.y - 0.01f), Dir = 1, AiT = 2.5f, Size = size, Boss = true, Hp = sp.Hp, MaxHp = sp.Hp, Damage = sp.Damage, Sp = sp };
                    g.Home = g.Pos + size / 2;
                    g.Sq = Art.SpriteQuad(sp.Sprite + "_a", world);
                    crawlers.Add(g);
                    return;
                }
            }
        }

        /// <summary>
        /// 任務道具（遺物、無人機殘骸）：接到那個任務時出現；v0.65 起，遺物收藏冊還沒找齊時，任務結束後每次下潛也會出現一件。
        /// 赤岩地底的晶語族遺物（q_ancient）在熔岩層以下，古代神殿的遺物（q_relic）在神殿各處。
        /// </summary>
        void PlaceQuestItems()
        {
            if (PlaceTaskItems()) return; // v0.69 坑道救援、v0.70 水樣／種子／古燈／感測器
            var site = DiveSite.Current;
            string id = null; int n = 0, minRow = SURF + 25;
            if (site.Id == "main")
            {
                id = "q_ancient";
                minRow = SURF + LAYERS[3].Top / METERS_PER_TILE;
                if (Story.WantsItem(id)) n = 2;
                else if (RelicBook.Open && RelicBook.Missing("main") > 0) n = 1;
            }
            else if (site.Quest != null)
            {
                id = site.Quest;
                if (Story.WantsItem(id)) n = site.QuestCount;
                else if (id == "q_relic" && RelicBook.Missing("temple") > 0 && Story.IsDone("c7_relic")) n = 1;
                if (site.QuestCount == 1) minRow = SURF + 55;
            }
            if (id == null || n <= 0) return;
            int tries = 0;
            while (n > 0 && tries++ < 6000)
            {
                int x = rng.Next(3, COLS - 3), y = rng.Next(minRow, ROWS - 2);
                if (Cell(x, y) != EMPTY || !Solid(x, y + 1) || Cell(x, y - 1) != EMPTY) continue;
                bool taken = false;
                foreach (var p in pickups) if (Mathf.Abs(p.Cell.x - x) < 8 && Mathf.Abs(p.Cell.y - y) < 4 && p.Type.StartsWith("q_")) { taken = true; break; }
                if (taken) continue;
                AddPickup(x, y, id);
                var pk = pickups[pickups.Count - 1];
                pk.Sq.SetMaterial(Art.Glow(id, Color.white, 1.8f));
                pk.Light = Art.PointLight(world, new Vector3(x + 0.5f, -(y + 0.5f), ZC - 0.2f), GameState.Hex("#ffd24a"), 3.5f, 1.8f);
                n--;
            }
        }

        /// <summary>撿到任務道具：直接記進統計，不佔背包。</summary>
        void TakeQuestItem(string id, Vector2 at)
        {
            Story.AddStat("got_" + id);
            Story.Tick();
            Sfx.Play("chest");
            if (TakeTaskItem(id, at)) return; // v0.69、v0.70
            if (id == "q_drone")
            {
                Float(at, "找到燒焦的無人機！", Ui.Yellow);
                ShowMsg("熔岩裡卡著一台燒焦的無人機……機身上印著 Nova Dine 的標誌。", 4f);
                return;
            }
            // v0.65：遺物收進遺物收藏冊
            var r = RelicBook.Take(id == "q_relic" ? "temple" : "main");
            Float(at, r != null ? "找到「" + r.Name + "」！" : "找到晶語族遺物！", Ui.Yellow);
            ShowMsg(r != null ? "找到晶語族遺物「" + r.Name + "」！已收進遺物收藏冊（" + RelicBook.Count + "／" + RelicBook.All.Length + "，ESC 暫停選單可以看）"
                              : "找到一件晶語族遺物！", 5f);
        }

        void OnBossDown(Crawler c)
        {
            var sp = BossSp(c);
            foreach (var d in sp.Drops) Give(d, c.Pos);
            if (DiveSite.Current.Special != null) { Give(DiveSite.Current.Special, c.Pos); Give(DiveSite.Current.Special, c.Pos); }
            GameState.Flags["boss_kills"] = GameState.Flag("boss_kills") + 1;
            if (Bestiary.Record(sp, false)) DiscoveryCard.Show(transform, sp, false);
            if (sp.Id == "guardian") Story.AddStat("boss");
            Story.AddStat("boss_" + sp.Id);
            Story.Tick();
            ShowMsg(sp.BossDown ?? (sp.Name + "倒下了！"), 4f);
            shake = 0.6f;
        }

        /// <summary>多階段 Boss：血量掉到一定比例就換階段（變快、變痛、叫小怪出來）。</summary>
        void CheckBossStage(Crawler c)
        {
            var sp = BossSp(c);
            if (sp.Phases <= 1 || c.Hp <= 0) return;
            int stage = Mathf.Clamp(Mathf.FloorToInt((1f - c.Hp / Mathf.Max(1f, c.MaxHp)) * sp.Phases), 0, sp.Phases - 1);
            if (stage <= c.Stage) return;
            c.Stage = stage;
            c.Sp = new Species
            {
                Id = sp.Id, Name = sp.Name, Sprite = sp.Sprite, Move = sp.Move, Hp = sp.Hp, Weight = 0, Boss = true, Drops = sp.Drops,
                BossAi = sp.BossAi, Minion = sp.Minion, BossWidth = sp.BossWidth, Phases = sp.Phases,
                Speed = sp.Speed * (1f + 0.4f * stage), Damage = sp.Damage + 4f * stage, LayerMin = sp.LayerMin, LayerMax = sp.LayerMax,
            };
            c.Damage = c.Sp.Damage;
            shake = 0.7f;
            Sfx.Play("angry", 1f, 0.6f);
            ShowMsg(sp.Name + "進入第 " + (stage + 1) + " 階段！" + (sp.Id == "shadow" ? (stage == 1 ? "牠分裂出了小影子！" : "牠瘋狂地衝撞！") : "牠暴怒了，變得更快更痛！"), 3.5f);
            // 叫兩隻這一層的小怪出來
            int cx = Mathf.FloorToInt(c.Pos.x), cy = Mathf.FloorToInt(c.Pos.y);
            int made = 0;
            for (int r = 2; r < 8 && made < 2; r++)
                for (int s = -1; s <= 1 && made < 2; s += 2)
                {
                    var minion = Bestiary.Get(sp.Minion) ?? Bestiary.Get("abysseel");
                    int x = cx + r * s, y = cy;
                    if (x < 1 || x >= COLS - 1 || !CanPlace(minion, x, y)) continue;
                    pendingSpawn.Add(MakeCreature(minion, x, y));
                    made++;
                }
        }
    }
}
