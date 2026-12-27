using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// 白天探勘（2.5D）：3D 擠出的火星地層＋像素立牌角色。
    /// 遊戲邏輯是 2D 格子物理（座標：x 往右、y 往下，1 格 = 1 單位），畫面才轉成 3D（世界 y = -格子 y）。
    /// Demo = true 時當作主選單背景（不能操作，只顯示地表；選單由 MainMenu 建立）。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    // 靜態資料都是唯讀或在標題畫面手動重設，不需要 Unity 6.5+ 的自動清除
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public partial class DivePhase : MonoBehaviour
    {
        public const int COLS = 240; // v0.33 加寬到 120、v0.82 再加倍
        public const int ROWS = 118;
        public const int SURF = 34;  // 地面（深度 0）那一列；上面的空間給高山（v0.82，原本 6）
        public const int METERS_PER_TILE = 2;
        public const byte EMPTY = 0, SOIL = 1, ROCK = 2, ORE = 3, ICE = 4, BEDROCK = 5, COPPER = 6, TITANIUM = 7, GOLD = 8, RARE = 9, SNOW = 10;

        // 火星重力低：跳得高、落得慢（數值與 Godot 版相同，換算成 1 格 = 1 單位）
        const float GRAVITY = 16.25f, MOVE_SPEED = 5.3f, JUMP_V = -11.25f, JET_ACCEL = 29.7f, JET_MAX_UP = -5.94f, MAX_FALL = 15f;
        const float LASER_RANGE = 4f;
        const float ZC = 0.2f; // 角色站的深度（在隧道裡）
        static readonly Vector2 P_SIZE = new Vector2(0.625f, 0.96f); // v0.81：不到一格高，挖一格高的地道就走得過去（之前 1.125 會卡住）
        static readonly Vector2 CR_SIZE = new Vector2(0.75f, 0.5f);
        static readonly Dictionary<byte, float> HARDNESS = new Dictionary<byte, float>
        {
            { SOIL, 0.55f }, { SNOW, 0.35f }, { ROCK, 1.7f }, { ORE, 1.3f }, { ICE, 0.8f },
            { COPPER, 1.1f }, { TITANIUM, 2.4f }, { GOLD, 2.0f }, { RARE, 3.0f },
        };
        /// <summary>需要的雷射等級（0~3）：鈦 1、金與稀土 2（第 3 章任務就要稀土）。</summary>
        static readonly Dictionary<byte, int> DRILL_TIER = new Dictionary<byte, int>
        {
            { TITANIUM, 1 }, { GOLD, 2 }, { RARE, 2 },
        };

        /// <summary>各地層的硬度倍率（土石與礦都會乘上）。</summary>
        static readonly float[] LAYER_HARD = { 1f, 1.3f, 1.7f, 2.2f, 2.8f };

        /// <summary>地底分層（v0.13）：每層有自己的礦物、危險與需要的裝備。</summary>
        public class LayerDef
        {
            public string Name, Hazard, Warn;
            public int Top; // 公尺
            public Color Dark;
        }
        public static readonly LayerDef[] LAYERS =
        {
            new LayerDef { Name = "紅土層", Top = 0, Hazard = "", Warn = "鐵、銅礦很多，小心甲殼蟲。", Dark = GameState.Hex("#1c1418") },
            new LayerDef { Name = "冰窟層", Top = 30, Hazard = "寒氣・地滑", Warn = "地面很滑，寒氣會多耗氧氣（氧氣罐 Lv2 可抵抗）。", Dark = GameState.Hex("#122036") },
            new LayerDef { Name = "菌洞層", Top = 70, Hazard = "孢子", Warn = "孢子會讓動作變慢（太空衣 Lv2 可抵抗），甲殼蟲很多。", Dark = GameState.Hex("#10261a") },
            new LayerDef { Name = "熔岩層", Top = 110, Hazard = "高溫", Warn = "高溫會快速消耗氧氣（太空衣 Lv3 可抵抗）。偶爾有稀土。", Dark = GameState.Hex("#34140a") },
            new LayerDef { Name = "深淵層", Top = 140, Hazard = "高壓・巨獸", Warn = "高壓會快速消耗氧氣（太空衣 Lv4 可抵抗），守護巨獸在這裡。", Dark = GameState.Hex("#170f2a") },
        };
        /// <summary>這個深度用哪一層的地形（v0.63：依潛點換層）。</summary>
        public static int LayerAt(int meters) { return DiveSite.Layer(NaturalLayer(meters)); }
        /// <summary>原本的深度分段（不看潛點）。</summary>
        public static int NaturalLayer(int meters)
        {
            for (int i = LAYERS.Length - 1; i > 0; i--) if (meters >= LAYERS[i].Top) return i;
            return 0;
        }

        /// <summary>挖掉方塊會得到的東西（ORE = 鐵礦）。</summary>
        static readonly Dictionary<byte, string> DROPS = new Dictionary<byte, string>
        {
            { ORE, "iron" }, { ICE, "ice" }, { COPPER, "copper" }, { TITANIUM, "titanium" }, { GOLD, "gold" }, { RARE, "rare" },
        };

        public bool Demo;
        public Action<Dictionary<string, int>, bool, int> Finished;

        class Crawler
        {
            public Vector2 Pos, Vel;
            public int Dir;
            public float Hp = 3f, Hurt, Damage = 8f;
            public Vector2 Size = CR_SIZE;
            public bool Boss;
            public float MaxHp;
            public int Stage;
            public SpriteQuad Sq;
            // v0.41 圖鑑：種類與行動狀態
            public Species Sp;
            public bool Hidden;
            public float T, Scared, Phase;
            public Vector2 Home;
            // v0.64 Boss 行為
            public bool Burrowed, Seen;
            public float AiT, ShotT, ShotT2;
            public int AiState;
            public Vector2 Target;
            public float Recoil; // v0.81：Boss 撞到人之後退開的時間
        }

        /// <summary>v0.41：依種類做一隻生物，放在格子 (x, y)（地面型站在下一格上，飛行型浮在格子中間）。</summary>
        Crawler MakeCreature(Species sp, int x, int y)
        {
            Vector2 size = CR_SIZE;
            if (sp.Id != "crawler")
            {
                var tex = Art.Tex(sp.Sprite + "_a");
                float ppu = Art.Ppu(sp.Sprite + "_a");
                size = new Vector2(tex.width / ppu * 0.85f, tex.height / ppu * 0.85f);
            }
            var c = new Crawler { Sp = sp, Size = size, Hp = sp.Hp, Damage = sp.Damage, Dir = Rand() < 0.5f ? 1 : -1, Phase = Rand() * 6.28f, T = Rand() * 1.5f };
            if (sp.Move == Move.Fly) c.Pos = new Vector2(x + 0.5f - size.x / 2, y + 0.5f - size.y / 2);
            else c.Pos = new Vector2(x + 0.5f - size.x / 2, y + 1 - size.y - 0.01f);
            c.Home = c.Pos + size / 2;
            c.Hidden = sp.Move == Move.Hide;
            c.Sq = Art.SpriteQuad(c.Hidden ? sp.Sprite + "_h" : sp.Sprite + "_a", world);
            return c;
        }

        /// <summary>依地層抽一種生物（權重）。</summary>
        Species PickSpecies(int layer)
        {
            var list = new List<Species>();
            float total = 0;
            foreach (var sp in Bestiary.All)
                if (!sp.Boss && layer >= sp.LayerMin && layer <= sp.LayerMax) { list.Add(sp); total += sp.Weight; }
            float r = Rand() * total;
            foreach (var sp in list) { r -= sp.Weight; if (r <= 0) return sp; }
            return list.Count > 0 ? list[list.Count - 1] : Bestiary.Get("crawler");
        }

        bool CanPlace(Species sp, int x, int y)
        {
            if (Cell(x, y) != EMPTY) return false;
            if (sp.Move == Move.Fly) return Cell(x, y - 1) == EMPTY && Cell(x, y + 1) == EMPTY;
            return Solid(x, y + 1);
        }

        class Pickup
        {
            public Vector2Int Cell;
            public string Type;
            public SpriteQuad Sq;
            public Light Light;
            public GameObject Obj; // 補給箱用 3D 方塊
        }

        class FloatText
        {
            public Vector3 World;
            public Text Label;
            public float T;
        }

        byte[] grid;
        readonly Dictionary<int, float> mineProgress = new Dictionary<int, float>();

        // ---- 挖礦進度條（v0.21）：雷射打著的方塊前面顯示一條進度
        GameObject mineBar, mineBarFill;
        float mineBarRatio = -1f; // 這一幀有在挖才 >= 0
        Vector2Int mineBarCell;
        const float BAR_W = 0.84f, BAR_H = 0.13f;

        void BuildMineBar()
        {
            mineBar = Art.Box(world, Vector3.zero, new Vector3(BAR_W + 0.06f, BAR_H + 0.06f, 0.02f), Art.Solid(new Color(0.05f, 0.05f, 0.08f), 0f), "mine_bar");
            mineBarFill = Art.Box(mineBar.transform, Vector3.zero, Vector3.one, Art.Glow(null, GameState.Hex("#8cff7a"), 2.2f, false), "mine_bar_fill");
            mineBar.SetActive(false);
        }

        void UpdateMineBar()
        {
            if (mineBar == null) return;
            bool show = mineBarRatio >= 0f;
            if (mineBar.activeSelf != show) mineBar.SetActive(show);
            if (!show) return;
            // 方塊前面、靠下方的位置
            mineBar.transform.localPosition = new Vector3(mineBarCell.x + 0.5f, -mineBarCell.y - 0.82f, TerrainChunk.FRONT - 0.06f);
            float r = Mathf.Clamp01(mineBarRatio);
            // 子物件的縮放是相對於底框（底框本身有縮放），換算回單位
            var ps = new Vector3(BAR_W + 0.06f, BAR_H + 0.06f, 0.02f);
            mineBarFill.transform.localScale = new Vector3(BAR_W * r / ps.x, BAR_H / ps.y, 1.2f);
            mineBarFill.transform.localPosition = new Vector3((-BAR_W / 2 + BAR_W * r / 2) / ps.x, 0, -0.6f);
            mineBarRatio = -1f; // 下一幀沒在挖就藏起來
        }
        readonly List<Pickup> pickups = new List<Pickup>();
        readonly List<Crawler> crawlers = new List<Crawler>();
        readonly List<FloatText> floats = new List<FloatText>();
        TerrainChunk[,] chunks;
        readonly HashSet<TerrainChunk> dirty = new HashSet<TerrainChunk>();
        System.Random rng;

        Vector2 pPos, pVel;
        bool pFloor, jetting, jumpPrev, leftBase, lasering, ended;
        int facing = 1;
        float jumpHold, invuln, oxygen, time, walkT, msgT;
        int maxDepth, layer = -1;
        int primeCaught; // v0.37：電擊網活捉的極品甲殼肉
        Text trendLabel;
        readonly Dictionary<string, int> bag = new Dictionary<string, int>();

        Transform world;
        SpriteQuad player;
        Light headlamp, laserLight;
        LineRenderer laser;
        GameObject jetFlame;
        Camera cam;
        Vector3 camVel;

        Canvas canvas;
        Text oxyLabel, depthLabel, bagLabel, bagItems, msgLabel, hintLabel;
        Image oxyFill;
        GameObject msgPanel;

        // ================================================================ 建立

        /// <summary>目前的下潛場景（除錯用）。</summary>
        public static DivePhase Current;
        Vector2 laserEnd = new Vector2(-999, -999);
        /// <summary>今天的氧氣上限（含隨機事件加成）。</summary>
        static float MaxOxy { get { return GameState.MaxOxygen * DailyEvents.OxygenMult + Skills.OxygenBonus; } }
        void OnDestroy()
        {
            if (Current == this) Current = null;
            Goals.LiveExtra = null;
            if (darkTex != null) Destroy(darkTex);
        }

        /// <summary>除錯：瞬移到守護巨獸左邊，清出一塊空地並補滿氧氣。</summary>
        /// <summary>測試用：在主角附近的地面放一隻甲殼蟲（測電擊網）。</summary>
        public void DebugSpawnCrawler()
        {
            int px = Mathf.RoundToInt(pPos.x), py = Mathf.RoundToInt(pPos.y);
            for (int r = 2; r < 12; r++)
                for (int s = -1; s <= 1; s += 2)
                    for (int dy = -3; dy <= 3; dy++)
                    {
                        int x = px + r * s, y = py + dy;
                        if (x < 1 || x >= COLS - 1 || y < 1 || y >= ROWS - 1) continue;
                        if (y <= SURF + 1 && x >= AIRLOCK_LEFT - 1 && x <= AIRLOCK_RIGHT + 1) continue; // 不要放在氣閘裡（氣閘裡不能丟網）
                        // v0.41：放一隻這一層還沒發現的生物（都發現了就隨機）
                        int L = LayerAt(Mathf.Max(0, py - SURF) * METERS_PER_TILE);
                        Species sp = null;
                        foreach (var q in Bestiary.All)
                            if (!q.Boss && L >= q.LayerMin && L <= q.LayerMax && !Bestiary.Known(q.Id)) { sp = q; break; }
                        if (sp == null) sp = PickSpecies(L);
                        if (!CanPlace(sp, x, y)) continue;
                        var c = MakeCreature(sp, x, y);
                        c.Dir = -s;
                        crawlers.Add(c);
                        return;
                    }
        }

        public void DebugWarpToBoss()
        {
            Crawler boss = NextBossForWarp();
            if (boss == null) { ShowMsg("（除錯）這次沒有生成 Boss。", 2f); return; }
            int bx = Mathf.FloorToInt(boss.Pos.x), by = Mathf.FloorToInt(boss.Pos.y + boss.Size.y);
            for (int x = bx - 6; x <= bx - 1; x++)
                for (int y = by - 3; y < by; y++)
                {
                    if (x < 1 || x >= COLS - 1 || y <= 2 || y >= ROWS - 1) continue;
                    if (grid[y * COLS + x] == BEDROCK) continue;
                    grid[y * COLS + x] = EMPTY;
                    RemoveDecor(x, y);
                    MarkDirty(x, y);
                }
            pPos = new Vector2(bx - 3.6f, by - P_SIZE.y - 0.01f);
            pVel = Vector2.zero;
            oxygen = MaxOxy;
            invuln = 2f;
            leftBase = true;
            SnapCamera();
        }

        void Start()
        {
            Current = this;
            // 舊存檔沒有火把：第一次下潛送 20 支
            if (GameState.Flag("torch_init") == 0) { GameState.Flags["torch_init"] = 1; GameState.Torches += 20; }
            cam = GameManager.I.Cam;
            rng = new System.Random(GameState.Day * 7919 + 17 + DiveSite.Current.Id.GetHashCode() % 1000);
            world = new GameObject("World").transform;
            world.SetParent(transform, false);

            Generate();
            if (DiveSite.Main) CarveStations(); // v0.48+：地底中繼站（只有赤岩地底）
            if (DiveSite.Main) CarveGate();     // v0.67：晶語族村落的石門
            PlaceDecor();
            BuildChunks();
            BuildBackdrop();
            BuildHabitat();
            BuildColony();
            BuildWater(); // v0.70 冰下湖
            BuildDrafts(); // v0.71 峽谷熱風

            oxygen = MaxOxy;
            pPos = new Vector2(OX + 4f, SURF - P_SIZE.y - 0.01f);
            player = Art.SpriteQuad("astro_idle", world);
            headlamp = Art.PointLight(player.transform, new Vector3(0, 0.9f, -0.6f), GameState.Hex("#b8ecff"), 7f, 0f, false);
            jetFlame = new GameObject("jet");
            jetFlame.transform.SetParent(player.transform, false);
            var flame = Art.SpriteQuad("ui_white", jetFlame.transform, false);
            flame.SetMaterial(Art.Glow(null, GameState.Hex("#ff9a3a"), 3f, false));
            flame.transform.localScale = new Vector3(0.6f, 1.2f, 1);
            flame.transform.localPosition = new Vector3(0, -0.35f, 0.01f);
            jetFlame.SetActive(false);

            BuildMineBar();
            var lgo = new GameObject("laser");
            lgo.transform.SetParent(world, false);
            laser = lgo.AddComponent<LineRenderer>();
            laser.positionCount = 2;
            laser.startWidth = laser.endWidth = 0.08f;
            laser.sharedMaterial = Art.Glow(null, GameState.Hex("#8ff4ff"), 4f, false);
            laser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            laser.enabled = false;
            laserLight = Art.PointLight(world, Vector3.zero, GameState.Hex("#6fe8ff"), 2.5f, 2f);
            laserLight.enabled = false;

            cam.orthographic = false;
            cam.farClipPlane = 400f; // v0.81：地表場景把它改成 100，天空就不見了（看起來像半夜）
            cam.fieldOfView = 35f;
            cam.transform.rotation = Quaternion.Euler(5f, 0, 0);
            GameManager.I.Sun.intensity = 1.25f;
            SnapCamera();

            canvas = Ui.MakeCanvas(transform);
            if (!Demo)
            {
                BuildDarkness();
                BuildHud();
                ShowMsg("第 " + GameState.Day + " 個火星日｜沙塵暴過後，地形改變了。氧氣用完前回到氣閘！" +
                        (Weather.IsDust ? "\n<color=#ffa060>今天颳沙塵暴：地底礦和生物變多，但是風沙會多耗氧氣。</color>" : ""), 4.5f);
            }
            UpdateVisuals();
        }

        public byte Cell(int x, int y)
        {
            return grid[y * COLS + x];
        }

        public bool Solid(int x, int y)
        {
            if (x < 0 || x >= COLS || y >= ROWS) return true;
            if (y < 0) return false;
            return grid[y * COLS + x] != EMPTY;
        }

        static int Hash(int x, int y)
        {
            return Mathf.Abs((x * 73856093) ^ (y * 19349663)) % 1000;
        }

        public string TileTex(byte t, int x, int y)
        {
            int h = Hash(x, y);
            switch (t)
            {
                case SOIL: return "L" + LayerAt((y - SURF) * METERS_PER_TILE) + "_soil_" + (h % 4);
                case ROCK: return "L" + LayerAt((y - SURF) * METERS_PER_TILE) + "_rock_" + (h % 4);
                case SNOW: return "snow_" + (h % 2);
                case ORE: return "ore";
                case ICE: return "ice";
                case COPPER: return "ore_copper";
                case TITANIUM: return GameState.DrillTier >= DRILL_TIER[TITANIUM] ? "ore_titanium" : "ore_titanium_locked";
                case GOLD: return GameState.DrillTier >= DRILL_TIER[GOLD] ? "ore_gold" : "ore_gold_locked";
                case RARE: return GameState.DrillTier >= DRILL_TIER[RARE] ? "ore_rare" : "ore_rare_locked";
                default: return y == SURF ? "metal" : "bedrock";
            }
        }

        public string WallTex(int x, int y)
        {
            return "L" + LayerAt((y - SURF) * METERS_PER_TILE) + (outdoor != null && Outdoor(x, y) ? "_cliff_" : "_wall_") + (Hash(x, y) % 4); // v0.82：露天的峽谷用曬得到太陽的岩壁
        }

        float Rand() { return (float)rng.NextDouble(); }

        /// <summary>地圖比原本寬幾倍（生成數量跟著放大）。</summary>
        const float WIDTH_K = COLS / 64f;

        // 每層洞穴雜訊的頻率（x, y）與門檻（越低洞越多）
        static readonly Vector2[] CAVE_FREQ = { new Vector2(0.12f, 0.15f), new Vector2(0.06f, 0.19f), new Vector2(0.09f, 0.09f), new Vector2(0.17f, 0.055f), new Vector2(0.065f, 0.07f) };
        static readonly float[] CAVE_THRESH = { 0.36f, 0.32f, 0.28f, 0.33f, 0.22f };

        bool Carvable(int x, int y)
        {
            if (x < 1 || x >= COLS - 1 || y <= SURF + 3 || y >= ROWS - 1) return false;
            if (x >= AIRLOCK_LEFT - 1 && x <= AIRLOCK_RIGHT + 1 && y < SURF + 5) return false;
            if (y <= surfTop[x] + 2) return false; // 不要把山谷的地面挖穿
            int L = LayerAt((y - SURF) * METERS_PER_TILE);
            int m = (y - SURF) * METERS_PER_TILE;
            return !(L >= 1 && m - LAYERS[L].Top < 4); // 不挖穿地層交界的岩盤帶
        }

        void Carve(int x, int y) { if (Carvable(x, y)) grid[y * COLS + x] = EMPTY; }

        int RowOfMeters(int m) { return SURF + m / METERS_PER_TILE; }

        /// <summary>地形特色（v0.32）：蜿蜒坑道、大洞室、直立豎井、深淵石柱，每天都不一樣。</summary>
        void CarveFeatures()
        {
            // 1) 蜿蜒坑道：每層 1～3 條
            for (int L = 0; L < LAYERS.Length; L++)
            {
                int top = RowOfMeters(LAYERS[L].Top) + 2;
                int bot = L + 1 < LAYERS.Length ? RowOfMeters(LAYERS[L + 1].Top) - 1 : ROWS - 3;
                if (bot <= top) continue;
                int worms = 4 + rng.Next(5);
                for (int w = 0; w < worms; w++)
                {
                    float x = rng.Next(4, COLS - 4), y = rng.Next(top, bot);
                    float ang = (float)(rng.NextDouble() * Mathf.PI * 2f);
                    int len = 25 + rng.Next(35);
                    float rad = L == 1 ? 1.2f : (L >= 3 ? 1.0f : 0.8f);
                    for (int i = 0; i < len; i++)
                    {
                        for (int dx = -2; dx <= 2; dx++)
                            for (int dy = -2; dy <= 2; dy++)
                                if (dx * dx + dy * dy <= rad * rad + 0.5f) Carve(Mathf.RoundToInt(x) + dx, Mathf.RoundToInt(y) + dy);
                        ang += (float)(rng.NextDouble() - 0.5) * 0.7f;
                        // 冰窟層偏橫向、熔岩層偏直向
                        float vx = Mathf.Cos(ang), vy = Mathf.Sin(ang);
                        if (L == 1) vy *= 0.35f;
                        if (L == 3) vx *= 0.4f;
                        x = Mathf.Clamp(x + vx, 2, COLS - 3);
                        y = Mathf.Clamp(y + vy, top, bot);
                    }
                }
            }

            // 2) 大洞室：菌洞層、深淵層比較多
            int rooms = 16 + rng.Next(11);
            for (int k = 0; k < rooms; k++)
            {
                int cy = rng.Next(SURF + 10, ROWS - 4), cx = rng.Next(6, COLS - 6);
                int L = LayerAt((cy - SURF) * METERS_PER_TILE);
                if (L < 2 && rng.Next(2) == 0) continue;
                float rx = 3 + rng.Next(L >= 2 ? 5 : 3), ry = 2 + rng.Next(L == 4 ? 4 : 2);
                for (int x = cx - (int)rx; x <= cx + rx; x++)
                    for (int y = cy - (int)ry; y <= cy + ry; y++)
                    {
                        float ex = (x - cx) / rx, ey = (y - cy) / ry;
                        // 邊緣抖一點，不要太圓
                        if (ex * ex + ey * ey <= 1f - (float)rng.NextDouble() * 0.25f) Carve(x, y);
                    }
                // 深淵層的洞室留下幾根石柱
                if (L == 4)
                    for (int p = 0; p < 2; p++)
                    {
                        int px = cx + rng.Next(-(int)rx + 1, (int)rx);
                        for (int y = cy - (int)ry; y <= cy + ry; y++)
                            if (px > 0 && px < COLS - 1 && y > SURF && y < ROWS - 1) grid[y * COLS + px] = ROCK;
                    }
            }

            // 3) 豎井：熔岩層的直立裂谷，紅土層偶爾一條往下的捷徑
            int shafts = 4 + rng.Next(7);
            for (int k = 0; k < shafts; k++)
            {
                int L = rng.Next(2) == 0 ? 3 : 0;
                int top = RowOfMeters(LAYERS[L].Top) + 2;
                int len = 6 + rng.Next(10);
                int sx = rng.Next(4, COLS - 5);
                if (sx >= OX + 10 && sx <= OX + 16) sx += 8; // 避開起始坑道
                for (int y = top; y < top + len; y++)
                {
                    Carve(sx, y); Carve(sx + 1, y);
                    if (rng.Next(4) == 0) sx = Mathf.Clamp(sx + (rng.Next(2) == 0 ? -1 : 1), 2, COLS - 4);
                }
            }
        }

        // 每層礦脈會出現的礦（越前面越常見）
        static readonly byte[][] VEIN_ORES =
        {
            new[] { ORE, ORE, COPPER },
            new[] { COPPER, ICE, TITANIUM },
            new[] { TITANIUM, ORE, GOLD },
            new[] { GOLD, TITANIUM, GOLD, RARE },
            new[] { GOLD, RARE, RARE },
        };

        /// <summary>成串礦脈（v0.32）：從一格往外長 3～8 格同種礦，看到一塊礦常常旁邊還有。</summary>
        void AddVeins()
        {
            int veins = Mathf.RoundToInt((14 + rng.Next(6)) * WIDTH_K * DailyEvents.OreMult);
            for (int v = 0; v < veins; v++)
            {
                int x = rng.Next(2, COLS - 2), y = rng.Next(SURF + 5, ROWS - 2);
                int L = LayerAt((y - SURF) * METERS_PER_TILE);
                var pool = VEIN_ORES[L];
                byte ore = pool[rng.Next(pool.Length)];
                int size = 3 + rng.Next(6);
                for (int i = 0; i < size; i++)
                {
                    byte c = grid[y * COLS + x];
                    if (c == SOIL || c == ROCK) grid[y * COLS + x] = ore;
                    int dir = rng.Next(4);
                    x = Mathf.Clamp(x + (dir == 0 ? 1 : dir == 1 ? -1 : 0), 1, COLS - 2);
                    y = Mathf.Clamp(y + (dir == 2 ? 1 : dir == 3 ? -1 : 0), SURF + 5, ROWS - 2);
                }
            }
        }

        void Generate()
        {
            GenerateGrid();
            Populate();
        }

        void GenerateGrid()
        {
            grid = new byte[COLS * ROWS];
            ShapeSurface(); // v0.82
            float ox1 = Rand() * 1000f, oy1 = Rand() * 1000f, ox2 = Rand() * 1000f, oy2 = Rand() * 1000f;
            for (int y = 0; y < ROWS; y++)
                for (int x = 0; x < COLS; x++)
                {
                    byte t = EMPTY;
                    if (y == ROWS - 1 || ((x == 0 || x == COLS - 1) && y >= surfTop[x])) t = BEDROCK;
                    else if (Outdoor(x, y)) t = EMPTY;
                    else if (y < SURF + 3) t = SurfaceCell(x, y); // v0.82 山和地面
                    else
                    {
                        float d = (y - SURF) / (float)(ROWS - SURF);
                        // Perlin 雜訊挖洞穴：每層形狀不同（v0.32）
                        //  紅土＝細小坑道、冰窟＝扁長的橫向冰洞、菌洞＝圓圓的大洞室、熔岩＝直立裂谷、深淵＝巨大空洞
                        int LL = LayerAt((y - SURF) * METERS_PER_TILE);
                        Vector2 f = CAVE_FREQ[LL];
                        float n = (Mathf.PerlinNoise(ox1 + x * f.x, oy1 + y * f.y) - 0.5f) * 2f
                                  + (Mathf.PerlinNoise(ox2 + x * 0.05f, oy2 + y * 0.05f) - 0.5f);
                        if (y > SURF + 3 && y > surfTop[x] + 2 && n > CAVE_THRESH[LL] - d * 0.2f) t = EMPTY;
                        else
                        {
                            t = Rand() < 0.1f + d * 0.75f ? ROCK : SOIL;
                            float r = Rand() / (DailyEvents.OreMult * 0.7f); // 零星礦（另外有成串礦脈）；「地底震動」事件：礦脈變多
                            int L = LayerAt((y - SURF) * METERS_PER_TILE);
                            // 地層交界：一層很硬的岩盤帶（2 格厚），要多花點時間才挖得過去
                            int m = (y - SURF) * METERS_PER_TILE;
                            int NL = NaturalLayer(m);
                            bool band = NL >= 1 && m - LAYERS[NL].Top < 4;
                            if (band) t = Rand() < 0.88f ? ROCK : SOIL;
                            // 礦脈依地層分布：紅土＝鐵銅、冰窟＝銅鈦冰、菌洞＝鈦金、熔岩＝金、深淵＝稀土
                            if (!band && y > SURF + 4)
                            {
                                switch (L)
                                {
                                    case 0: if (r < 0.045f) t = COPPER; else if (r < 0.14f) t = ORE; else if (r < 0.175f) t = ICE; break;
                                    case 1: if (r < 0.03f) t = TITANIUM; else if (r < 0.08f) t = COPPER; else if (r < 0.12f) t = ORE; else if (r < 0.2f) t = ICE; break;
                                    case 2: if (r < 0.02f) t = GOLD; else if (r < 0.065f) t = TITANIUM; else if (r < 0.095f) t = ORE; break;
                                    case 3: if (r < 0.012f) t = RARE; else if (r < 0.057f) t = GOLD; else if (r < 0.082f) t = TITANIUM; break;
                                    default: if (r < 0.03f) t = RARE; else if (r < 0.065f) t = GOLD; break;
                                }
                            }
                            else if (y > SURF + 2 && r > 1.25f) t = ICE;
                        }
                    }
                    grid[y * COLS + x] = t;
                }
            CarveFeatures();
            if (Lake) CarveLake(); // v0.70 湖水
            if (Canyon) CarveDrafts(); // v0.71 熱風
            AddVeins();
            CarveMountains(); // v0.82 山洞
            for (int x = AIRLOCK_LEFT; x <= AIRLOCK_RIGHT; x++) grid[SURF * COLS + x] = BEDROCK; // 居住艙金屬地基
            for (int y = SURF; y < SURF + 9; y++)
                for (int x = OX + 12; x < OX + 15; x++) grid[y * COLS + x] = EMPTY; // 起始坑道

        }

        void Populate()
        {
            for (int y = SURF + 6; y < ROWS - 1; y++)
                for (int x = 1; x < COLS - 1; x++)
                {
                    if (Cell(x, y) != EMPTY || !Solid(x, y + 1) || Solid(x, y - 1)) continue;
                    int L = LayerAt((y - SURF) * METERS_PER_TILE);
                    float r = Rand();
                    var site = DiveSite.Current;
                    if (site.Special != null && r < site.SpecialRate) { AddPickup(x, y, site.Special); continue; }
                    if (site.Special != null) r = (r - site.SpecialRate) / (1f - site.SpecialRate);
                    if (L == 3 && r < 0.07f) AddPickup(x, y, "pepper");        // 熔岩層：熔岩辣椒
                    else if (L == 4 && r < 0.07f) AddPickup(x, y, "pearl");    // 深淵層：深淵珍珠
                    else if (L >= 2 && r < 0.06f * DailyEvents.GlowMult) AddPickup(x, y, "microbe"); // v0.69 發光潮
                    else if (L >= 1 && r < (L == 2 ? 0.16f : 0.08f) * DailyEvents.GlowMult) AddPickup(x, y, "fungus");
                }

            // v0.41 圖鑑：每一層有自己的生物（紅土層也有，但比較少）
            int count = Mathf.RoundToInt(Mathf.Min(7 + GameState.Day, 24) * WIDTH_K * DailyEvents.CrawlerMult), tries = 0;
            while (crawlers.Count < count && tries++ < 8000)
            {
                int x = rng.Next(2, COLS - 2), y = rng.Next(SURF + 5, ROWS - 2);
                int L = LayerAt((y - SURF) * METERS_PER_TILE);
                if (L == 0 && rng.Next(3) > 0) continue; // 紅土層少一點，剛下去比較安全
                var sp = PickSpecies(L);
                if (CanPlace(sp, x, y)) crawlers.Add(MakeCreature(sp, x, y));
            }

            FillSurface(); // v0.82 山洞和山頂的東西

            // 最深處的 Boss（v0.63：每個潛點不同）
            SpawnBoss();
            SpawnLayerBosses(); // v0.64 第 1～4 章
            PlaceQuestItems();

            // 遺落的補給箱（v0.33）：藏在洞穴地上，碰到就打開
            int crates = 8 + rng.Next(5), ctries = 0;
            while (crates > 0 && ctries++ < 4000)
            {
                int x = rng.Next(3, COLS - 3), y = rng.Next(SURF + 10, ROWS - 2);
                if (Cell(x, y) != EMPTY || !Solid(x, y + 1) || Cell(x, y - 1) != EMPTY) continue;
                bool taken = false;
                foreach (var p in pickups) if (p.Cell.x == x && p.Cell.y == y) { taken = true; break; }
                if (taken) continue;
                AddCrate(x, y);
                crates--;
            }
        }

        /// <summary>地層氣氛裝飾（冰柱、孢子、熔岩池、晶簇）；依附的方塊被挖掉時一起消失。</summary>
        readonly Dictionary<int, List<GameObject>> decor = new Dictionary<int, List<GameObject>>();
        readonly List<Transform> spores = new List<Transform>();

        void AddDecor(int x, int y, int anchorX, int anchorY, string tex, float width, bool hang, bool glow)
        {
            var sq = Art.SpriteQuad(tex, world, false);
            float k = width / Mathf.Max(0.01f, sq.Width);
            sq.transform.localScale = new Vector3(k, k, 1);
            float h = sq.Height * k;
            float top = -y;                      // 格子上緣（世界座標）
            float yPos = hang ? top - h : top - 1f; // 冰柱貼天花板；其他站在地板上
            sq.transform.localPosition = new Vector3(x + 0.5f, yPos, ZC + 0.8f);
            if (glow) sq.SetMaterial(Art.Glow(tex, Color.white, 1.6f));
            int key = anchorY * COLS + anchorX;
            List<GameObject> list;
            if (!decor.TryGetValue(key, out list)) decor[key] = list = new List<GameObject>();
            list.Add(sq.gameObject);
            if (tex == "deco_spore") spores.Add(sq.transform);
            if (glow) glowSources.Add(new GlowSource { Cell = new Vector2Int(x, y), Obj = sq.gameObject, Power = tex == "deco_lava" ? 0.8f : tex == "deco_crystal" ? 0.6f : 0.4f });
        }

        class GlowSource { public Vector2Int Cell; public GameObject Obj; public float Power; }
        readonly List<GlowSource> glowSources = new List<GlowSource>();

        void RemoveDecor(int x, int y)
        {
            List<GameObject> list;
            if (!decor.TryGetValue(y * COLS + x, out list)) return;
            foreach (var g in list) { if (g != null) { spores.Remove(g.transform); Destroy(g); } }
            decor.Remove(y * COLS + x);
        }

        void PlaceDecor()
        {
            for (int y = SURF + 4; y < ROWS - 1; y++)
                for (int x = 1; x < COLS - 1; x++)
                {
                    if (Cell(x, y) != EMPTY) continue;
                    int L = LayerAt((y - SURF) * METERS_PER_TILE);
                    float r = Rand();
                    if (Lake && y >= WaterRow) { if (Solid(x, y + 1) && !Solid(x, y - 1) && r < 0.13f) AddDecor(x, y, x, y + 1, "deco_kelp", 0.9f, false, true); } // v0.70 湖底的發光水草
                    else if (L == 1 && Solid(x, y - 1) && !Solid(x, y + 1) && r < 0.14f) AddDecor(x, y, x, y - 1, "deco_icicle", 0.95f, true, false);
                    else if (L == 2 && !Solid(x, y + 1) && r < 0.025f) AddDecor(x, y, -1, -1, "deco_spore", 0.7f, true, true);
                    else if (L == 3 && Solid(x, y + 1) && !Solid(x, y - 1) && r < 0.09f) AddDecor(x, y, x, y + 1, "deco_lava", 1f, false, true);
                    else if (L == 4 && Solid(x, y + 1) && r < 0.1f) AddDecor(x, y, x, y + 1, "deco_crystal", 0.9f, false, true);
                }
        }

        void AddPickup(int x, int y, string type)
        {
            var p = new Pickup { Cell = new Vector2Int(x, y), Type = type };
            p.Sq = Art.SpriteQuad(type, world);
            p.Sq.transform.localPosition = new Vector3(x + 0.5f, -(y + 1), ZC + 0.3f);
            if (type == "microbe")
            {
                p.Sq.SetMaterial(Art.Glow("microbe", Color.white, 2.2f));
                p.Light = Art.PointLight(world, new Vector3(x + 0.5f, -(y + 0.5f), ZC - 0.2f), GameState.Hex("#6dff92"), 3f, 1.6f);
            }
            pickups.Add(p);
        }

        void AddCrate(int x, int y)
        {
            var p = new Pickup { Cell = new Vector2Int(x, y), Type = "crate" };
            var root = new GameObject("crate");
            root.transform.SetParent(world, false);
            root.transform.localPosition = new Vector3(x + 0.5f, -(y + 1), ZC + 0.3f);
            Art.Stand("d_crate", root.transform, Vector3.zero);
            p.Obj = root;
            pickups.Add(p);
        }

        /// <summary>打開補給箱：隨機給錢、火把、返回信標或礦物。</summary>
        void OpenCrate(Vector2 at)
        {
            Sfx.Play("chest");
            int roll = rng.Next(100);
            if (roll < 35)
            {
                int m = 20 + rng.Next(5) * 10;
                GameState.Money += m;
                Float(at, "補給箱：+$" + m, Ui.Yellow);
            }
            else if (roll < 65)
            {
                int t = 5 + rng.Next(6);
                GameState.Torches += t;
                Float(at, "補給箱：火把 +" + t, GameState.Hex("#ffb35a"));
            }
            else if (roll < 80)
            {
                GameState.Beacons += 1;
                Float(at, "補給箱：返回信標 +1", Ui.Cyan);
            }
            else
            {
                string[] ores = { "iron", "copper", "titanium", "gold" };
                var id = ores[rng.Next(ores.Length)];
                GameState.Minerals[id] += 2;
                Float(at, "補給箱：" + GameState.ItemName(id) + " ×2（已送回倉庫）", GameState.Item(id).Color);
            }
            shake = Mathf.Max(shake, 0.15f);
        }

        void BuildChunks()
        {
            int nx = Mathf.CeilToInt(COLS / (float)TerrainChunk.SIZE), ny = Mathf.CeilToInt(ROWS / (float)TerrainChunk.SIZE);
            chunks = new TerrainChunk[nx, ny];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    var go = new GameObject("chunk_" + i + "_" + j);
                    go.transform.SetParent(world, false);
                    var c = go.AddComponent<TerrainChunk>();
                    c.Init(this, i, j);
                    c.Rebuild();
                    chunks[i, j] = c;
                }
        }

        void MarkDirty(int x, int y)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    int gx = x + dx, gy = y + dy;
                    if (gx < 0 || gy < 0 || gx >= COLS || gy >= ROWS) continue;
                    dirty.Add(chunks[gx / TerrainChunk.SIZE, gy / TerrainChunk.SIZE]);
                }
        }

        /// <summary>遠景：天空與三層平頂山，放在不同深度，透視自然產生視差。</summary>
        void BuildBackdrop()
        {
            var bg = new GameObject("backdrop").transform;
            bg.SetParent(world, false);
            Layer(bg, "sky_bg", 60f + FAR, 220f, 110f, -SURF - 30f, false);
            Layer(bg, "mesa_0", 45f + FAR, 180f, 90f, -SURF - 22.5f, true);
            Layer(bg, "mesa_1", 30f + FAR, 140f, 70f, -SURF - 12f, true);
            Layer(bg, "mesa_2", 16f + FAR, 110f, 55f, -SURF - 5f, true);
        }

        const float FAR = 56f; // 遠景離多遠（跟地圖寬度無關）

        void Layer(Transform parent, string tex, float z, float w, float h, float bottom, bool cutout)
        {
            for (int i = -2; i <= 2; i++) // v0.80：左右各接一張鏡射的，飛高、走到最邊邊才不會看到山被切掉
            {
                var go = new GameObject(tex);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(COLS / 2f + i * w, bottom, z);
                go.AddComponent<MeshFilter>().sharedMesh = Art.Quad(w, h, i % 2 != 0);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Art.Glow(tex, Color.white, 1f, cutout);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        /// <summary>地表的居住艙、太陽能板（v0.80：改成像素圖）。</summary>
        void BuildHabitat()
        {
            var h = new GameObject("habitat").transform;
            h.SetParent(world, false);
            h.localPosition = new Vector3(OX, -SURF, 1.35f);
            Art.Stand("d_hab", h, new Vector3(4.78f, 0, 0));
            Art.Stand("d_lamp", h, new Vector3(2.45f, 2.6f, -0.02f), 2.6f).gameObject.AddComponent<Blinker>();
            for (int i = 0; i < 2; i++) Art.Stand("d_solar", h, new Vector3(9.1f + i * 1.15f, 0, 0.2f));
        }

        /// <summary>
        /// 地表後方的平原與殖民地建築（補給站蓋好的才會出現；沒蓋的顯示成空建地）。
        /// 建築是像素圖（v0.80），放在地形後面，形成 2.5D 的景深。
        /// </summary>
        void BuildColony()
        {
            var col = new GameObject("colony").transform;
            col.SetParent(world, false);
            float deep = FAR + 16f; // 平原一路鋪到最近的山腳，中間不留縫
            Art.Box(col, new Vector3(COLS / 2f, -SURF - 0.5f, TerrainChunk.BACK + 0.08f + deep / 2f), new Vector3(COLS + 220f, 1f, deep),
                Art.Solid(GameState.Hex("#b5653c"), 0.1f), "plain");
            float wide = COLS + 220f; // 上面鋪一層沙地的像素紋路（一張圖 4 格）
            var sand = new Material(Art.Lit("d_plain", false, true));
            sand.SetTextureScale("_BaseMap", new Vector2(wide / 4f, deep / 4f));
            sand.mainTextureScale = new Vector2(wide / 4f, deep / 4f);
            var top = new GameObject("plain_top");
            top.transform.SetParent(col, false);
            top.transform.localPosition = new Vector3(COLS / 2f, -SURF + 0.01f, TerrainChunk.BACK + deep / 2f);
            top.transform.localRotation = Quaternion.Euler(90, 0, 0);
            top.AddComponent<MeshFilter>().sharedMesh = Art.Quad(wide, deep, false, 0.5f);
            top.AddComponent<MeshRenderer>().sharedMaterial = sand;
            string[] order = { "greenhouse", "icemaker", "o2plant", "refinery", "expand", "tower" };
            for (int i = 0; i < order.Length; i++)
            {
                var site = new GameObject("site_" + order[i]).transform;
                site.SetParent(col, false);
                site.localPosition = new Vector3(OX + SITE_X[i], -SURF, 6f);
                if (GameState.Has(order[i])) BuildBuilding(order[i], site);
                else Art.Stand("d_plot", site, Vector3.zero);
            }
        }

        static readonly float[] SITE_X = { 18f, 25f, -5f, -12f, 32f, -19f }; // 分在氣閘左右兩邊

        void BuildBuilding(string id, Transform s)
        {
            Art.Stand("d_" + id, s, Vector3.zero);
            if (id == "greenhouse") Art.PointLight(s, new Vector3(0, 1.2f, -1.6f), GameState.Hex("#9dffb8"), 4f, 1.2f);
        }

        // ================================================================ 格子物理

        bool BoxHits(Vector2 p, Vector2 s)
        {
            int x0 = Mathf.FloorToInt(p.x), x1 = Mathf.FloorToInt(p.x + s.x - 0.001f);
            int y0 = Mathf.FloorToInt(p.y), y1 = Mathf.FloorToInt(p.y + s.y - 0.001f);
            for (int cy = y0; cy <= y1; cy++)
                for (int cx = x0; cx <= x1; cx++)
                    if (Solid(cx, cy)) return true;
            return false;
        }

        void MoveBox(ref Vector2 p, Vector2 s, ref Vector2 v, float dt, out bool onFloor, out bool hitWall)
        {
            onFloor = false;
            hitWall = false;
            var total = v * dt;
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(total.x), Mathf.Abs(total.y)) * 32f));
            var step = total / n;
            for (int i = 0; i < n; i++)
            {
                if (step.x != 0f)
                {
                    var nx = p + new Vector2(step.x, 0);
                    if (BoxHits(nx, s)) { step.x = 0; v.x = 0; hitWall = true; }
                    else p = nx;
                }
                if (step.y != 0f)
                {
                    var ny = p + new Vector2(0, step.y);
                    if (BoxHits(ny, s))
                    {
                        if (step.y > 0) onFloor = true;
                        step.y = 0; v.y = 0;
                    }
                    else p = ny;
                }
            }
            if (!onFloor && BoxHits(p + new Vector2(0, 0.03f), s)) onFloor = true;
        }

        // ================================================================ 主迴圈

        void Update()
        {
            if (Demo)
            {
                time += Time.deltaTime;
                UpdateVisuals();
                FollowCamera(new Vector3(OX + 9f, -SURF + 2.2f, 0), true);
                return;
            }
            if (ended || GameManager.Blocked || DiscoveryCard.Open || BestiaryPanel.IsOpen || ElevatorPanel.IsOpen) return;
            if (Keys.BookPressed) { BestiaryPanel.OpenStandalone(transform); return; }
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            time += dt;
            if (!siteMsg && !Demo && time > 1.2f)
            {
                siteMsg = true;
                if (!DiveSite.Main) ShowMsg("抵達" + Ui.C(DiveSite.Current.Name) + "。" + DiveSite.Current.Desc, 5f);
            }
            UpdatePlayer(dt);
            UpdateLaser(dt);
            UpdateMineBar();
            UpdateCrawlers(dt);
            UpdateShots(dt);
            UpdateBossUi();
            CollectPickups();
            foreach (var c in dirty) c.Rebuild();
            dirty.Clear();

            var center = pPos + P_SIZE / 2;
            int depthCells = Mathf.FloorToInt(pPos.y + P_SIZE.y) - SURF;
            int depthM = Mathf.Max(0, depthCells) * METERS_PER_TILE;
            maxDepth = Mathf.Max(maxDepth, depthM);
            // v0.38：每日目標即時顯示背包裡已經撿到的東西、今天最深
            if (Goals.LiveExtra == null)
                Goals.LiveExtra = key =>
                {
                    int n;
                    if (key == "depth") return maxDepth;
                    if (key == "ore") return bag.Where(kv => GameState.IsMineral(kv.Key)).Sum(kv => kv.Value);
                    if (key.StartsWith("got_") && bag.TryGetValue(key.Substring(4), out n)) return n;
                    return 0;
                };
            UpdateTutorial(depthM);
            if (center.x > AIRLOCK_RIGHT + 2 || center.x < AIRLOCK_LEFT - 1 || depthCells > 0) leftBase = true;

            float drain = 1f;
            float depthRatio = Mathf.Clamp01(depthCells / (float)(ROWS - SURF));
            int L = depthCells > 0 ? LayerAt(depthM) : 0;
            if (L != layer)
            {
                if (layer >= 0 && L > layer) ShowMsg("進入" + LAYERS[L].Name + "：" + LAYERS[L].Warn, 3.5f);
                layer = L;
            }
            if (!inWater) drain += HazardDrain(L); // 湖水是溫的：在水裡不會冷
            if (depthCells > 0) drain += Weather.DiveDrain; // v0.51 沙塵暴天：風沙灌進坑道
            if (jetting) drain += Pacing.JetDrain * DailyEvents.JetMult * (Heavy ? 1.7f : 1f);
            if (InAirlock()) drain = 0f;
            oxygen -= drain * dt;
            if (oxygen <= 0f) { oxygen = 0f; End(true); return; }
            if (InAirlock() && leftBase && Keys.Use) { End(false); return; }
            if (Keys.BeaconPressed && leftBase && !InAirlock())
            {
                if (Heavy) { ShowMsg("火山岩太重了，返回信標傳不動。先按 " + Ui.Key("X") + " 放下。", 2.5f); }
                else if (GameState.Beacons > 0)
                {
                    GameState.Beacons -= 1;
                    Sfx.Play("beacon");
                    ShowMsg("返回信標啟動！傳送回氣閘。", 2f);
                    End(false);
                    return;
                }
                else ShowMsg("沒有返回信標了。到補給站買（$" + GameState.BeaconPrice + "／個）。", 2f);
            }

            UpdateTorchInput();
            UpdateNetInput();
            UpdatePhotoInput();
            UpdateVents(dt);
            UpdateEcho(dt); // v0.71
            UpdateReso(dt); // v0.73
            UpdateBrace(dt); // v0.74
            UpdateModeTask(dt); // v0.78
            UpdateCore(dt); // v0.75
            UpdateBlast(dt);
            UpdateBabies(dt);
            UpdateRock();
            UpdateDrafts(dt);
            UpdateTaskHud();
            if (DiveSite.Main) { UpdateStations(); UpdateGate(); }
            else if (Keys.ElevatorPressed) ShowMsg("中繼信標只能架在赤岩地底。", 2f);
            bool sky = Outdoor(Mathf.FloorToInt(center.x), Mathf.FloorToInt(center.y));
            if (!torchTip && !sky && depthCells >= -6 && light[Idx(Mathf.Clamp(Mathf.FloorToInt(center.x), 0, COLS - 1), Mathf.Clamp(Mathf.FloorToInt(center.y), 0, ROWS - 1))] < 0.65f && torches.Count == 0)
            {
                torchTip = true;
                ShowMsg("好暗！用" + Ui.Key("滑鼠右鍵") + "（或 " + Ui.Key("F") + "）插火把照亮洞穴。火把可以在補給站買。", 4.5f);
            }

            // 越深越暗、頭燈越亮
            float dk = sky ? 0f : Mathf.Clamp01(depthCells / 18f);
            // 黑暗改由光照圖處理；環境光只稍微偏向該層色調，火把照到的地方才看得清楚
            GameManager.I.SetAmbient(Color.Lerp(GameState.Hex("#8a6a5e"), Color.Lerp(LAYERS[Mathf.Max(layer, 0)].Dark, GameState.Hex("#a89aa0"), 0.55f), dk));
            headlamp.intensity = Mathf.MoveTowards(headlamp.intensity, inWater ? 1.6f : 0f, dt * 3f); // v0.33：主角沒有光源，要靠火把；v0.70：湖水會發微光
            invuln -= dt;

            UpdateVisuals();
            FollowCamera(new Vector3(center.x, -center.y, 0), false);
            UpdateDarkness(depthCells);
            UpdateHud(depthM, depthRatio);
        }

        /// <summary>這層的危險額外耗氧（秒／秒）；裝備夠就是 0。</summary>
        static float HazardDrain(int L)
        {
            switch (L)
            {
                case 1: return GameState.Lv("tank") >= 1 || GameState.Grace ? 0f : 0.4f;
                case 3: return GameState.SuitRating >= 60 ? 0f : 1.5f;
                case 4: return GameState.SuitRating >= 100 ? 0f : 2f;
                default: return 0f;
            }
        }

        bool InAirlock()
        {
            var c = pPos + P_SIZE / 2;
            return c.x >= AIRLOCK_LEFT && c.x <= AIRLOCK_RIGHT + 1 && c.y < SURF;
        }

        void UpdatePlayer(float dt)
        {
            Pad.MarkMoving();
            if (Pad.Active) Pad.AimFrom = (Vector2)cam.WorldToScreenPoint(new Vector3(pPos.x + P_SIZE.x / 2, -(pPos.y + P_SIZE.y / 2), ZC)); // 手把右搖桿：以玩家為圓心瞄準
            float dir = 0;
            if (Keys.Left) dir -= 1;
            if (Keys.Right) dir += 1;
            if (dir != 0) { facing = (int)Mathf.Sign(dir); walkT += dt; }
            else walkT = 0;
            if (Swim(dir, dt)) return; // v0.70 冰下湖
            float speed = MOVE_SPEED * Skills.DiveSpeedMult, accel = 40f;
            if (layer == 1 && pFloor) accel = 9f;                                // 冰窟層：地面很滑
            if (layer == 2 && GameState.SuitRating < 30) speed *= 0.75f;         // 菌洞層：孢子讓動作變慢
            if (Heavy) speed *= 0.72f;                                           // v0.73 抱著火山岩
            bool dodge = UpdateDodge(dir, dt); // v0.81
            if (!dodge) pVel.x = Mathf.MoveTowards(pVel.x, dir * speed, accel * dt);

            bool jump = Keys.Jump && !dodge;
            jumpHold = jump ? jumpHold + dt : 0f;
            jetting = false;
            if (pFloor && jump && !jumpPrev) { pVel.y = JUMP_V; Sfx.Play("jump", 0.6f); }
            else if (!pFloor && jump && jumpHold > 0.18f)
            {
                jetting = true;
                Sfx.Play("jet", 0.35f, 1f, 0.09f);
                pVel.y = Mathf.Max(pVel.y - JET_ACCEL * dt, JET_MAX_UP * (Heavy ? 0.68f : 1f));
            }
            jumpPrev = jump;
            pVel.y = Mathf.Min(pVel.y + GRAVITY * dt, MAX_FALL);
            Draft(dt); // v0.71
            bool wall;
            MoveBox(ref pPos, P_SIZE, ref pVel, dt, out pFloor, out wall);
            AutoStep(dir, wall); // v0.81
        }

        Vector2 MouseGrid()
        {
            var ray = cam.ScreenPointToRay(Keys.MousePos);
            if (Mathf.Abs(ray.direction.z) < 1e-4f) return pPos;
            float t = (ZC - ray.origin.z) / ray.direction.z;
            var p = ray.origin + ray.direction * t;
            return new Vector2(p.x, -p.y);
        }

        void UpdateLaser(float dt)
        {
            bool overUi = Pad.PointerOverUi;
            lasering = Keys.MouseHeld && !overUi;
            laser.enabled = laserLight.enabled = lasering;
            laserEnd = new Vector2(-999, -999);
            if (!lasering) return;
            var target = MouseGrid();
            facing = target.x >= pPos.x + P_SIZE.x / 2 ? 1 : -1;
            var origin = new Vector2(pPos.x + P_SIZE.x / 2 + facing * 0.3f, pPos.y + 0.46f);
            var dv = target - origin;
            if (dv.magnitude < 0.01f) return;
            dv.Normalize();

            float d = 0;
            Vector2Int hitCell = new Vector2Int(-1, -1);
            Crawler hitCr = null;
            while (d < LASER_RANGE)
            {
                var pt = origin + dv * d;
                foreach (var c in crawlers)
                {
                    if (c.Burrowed) continue; // 鑽進土裡的 Boss 打不到
                    var r = new Rect(c.Pos - new Vector2(0.1f, 0.1f), c.Size + new Vector2(0.2f, 0.2f));
                    if (r.Contains(pt)) { hitCr = c; break; }
                }
                if (hitCr != null) break;
                int cx = Mathf.FloorToInt(pt.x), cy = Mathf.FloorToInt(pt.y);
                if (cy >= 0 && Solid(cx, cy)) { hitCell = new Vector2Int(cx, cy); break; }
                d += 0.125f;
            }
            var end = origin + dv * d;
            laserEnd = end;
            TooFar(target, hitCr != null || hitCell.x >= 0, dt); // v0.81
            laser.SetPosition(0, new Vector3(origin.x, -origin.y, ZC - 0.05f));
            laser.SetPosition(1, new Vector3(end.x, -end.y, ZC - 0.05f));
            laserLight.transform.localPosition = new Vector3(end.x, -end.y, ZC - 0.4f);

            float power = GameState.DrillPower;
            if (hitCr != null)
            {
                hitCr.Hp -= power * 2.2f * dt * (hitCr.Boss ? BossDamageMul(hitCr, origin) : Open(hitCr) ? 2f : 1f);
                if (hitCr.Boss) CheckBossStage(hitCr);
                hitCr.Hurt = 0.1f;
                hitCr.Hidden = false;
                if (hitCr.Sp != null && hitCr.Sp.NetOnly) hitCr.Scared = 2.5f;
                Sfx.Play("hit", 0.5f, hitCr.Boss ? 0.7f : 1f, 0.12f);
                if (hitCr.Hp <= 0 && hitCr.Sp != null && hitCr.Sp.NetOnly)
                {
                    // v0.41：怕雷射的生物不會被打倒，而是逃進岩縫
                    crawlers.Remove(hitCr);
                    Destroy(hitCr.Sq.gameObject);
                    Juice.Debris(world, new Vector3(hitCr.Pos.x + hitCr.Size.x / 2, -(hitCr.Pos.y + hitCr.Size.y / 2), ZC - 0.2f), new Color(0.8f, 0.7f, 0.6f), 6, 0.1f, 2.5f);
                    Sfx.Play("jump", 0.6f, 1.4f);
                    Float(hitCr.Pos, (Bestiary.Known(hitCr.Sp.Id) ? hitCr.Sp.Name : "牠") + "逃進岩縫了…", new Color(1, 1, 1, 0.8f));
                    ShowMsg("雷射會把牠嚇跑！要用電擊網 " + Ui.Key("Q") + " 才抓得到。", 3f);
                }
                else if (hitCr.Hp <= 0 && !hitCr.Boss && hitCr.Sp != null)
                {
                    crawlers.Remove(hitCr);
                    Destroy(hitCr.Sq.gameObject);
                    Sfx.Play("kill");
                    Juice.HitStop(0.06f);
                    Juice.Debris(world, new Vector3(hitCr.Pos.x + hitCr.Size.x / 2, -(hitCr.Pos.y + hitCr.Size.y / 2), ZC - 0.2f), GameState.Hex("#8fd06a"), 8, 0.12f, 3.5f);
                    shake = Mathf.Max(shake, 0.15f);
                    Float(hitCr.Pos, "擊倒" + hitCr.Sp.Name, GameState.Hex("#ffcc80"));
                    foreach (var dropId in hitCr.Sp.Drops) Give(dropId, hitCr.Pos);
                    if (System.Array.IndexOf(hitCr.Sp.Drops, "meat") >= 0)
                        for (int b = 0; b < DailyEvents.MeatBonus; b++) Give("meat", hitCr.Pos);
                    if (Bestiary.Record(hitCr.Sp, false)) DiscoveryCard.Show(transform, hitCr.Sp, false);
                }
                else if (hitCr.Hp <= 0)
                {
                    crawlers.Remove(hitCr);
                    Destroy(hitCr.Sq.gameObject);
                    // v0.39 手感：擊倒的停頓、碎片、音效
                    Sfx.Play("kill", 1f, hitCr.Boss ? 0.6f : 1f);
                    Juice.HitStop(hitCr.Boss ? 0.18f : 0.06f);
                    Juice.Debris(world, new Vector3(hitCr.Pos.x + hitCr.Size.x / 2, -(hitCr.Pos.y + hitCr.Size.y / 2), ZC - 0.2f), GameState.Hex("#8fd06a"), hitCr.Boss ? 18 : 8, 0.12f, 3.5f);
                    shake = Mathf.Max(shake, 0.15f);
                    Float(hitCr.Pos, hitCr.Boss ? "擊倒" + BossSp(hitCr).Name + "！" : "擊倒甲殼蟲", GameState.Hex("#ffcc80"));
                    Give("meat", hitCr.Pos);
                    for (int b = 0; b < DailyEvents.MeatBonus; b++) Give("meat", hitCr.Pos);
                    if (hitCr.Boss)
                    {
                        OnBossDown(hitCr);
                    }
                }
            }
            else if (hitCell.x >= 0 && hitCell.x < COLS && hitCell.y < ROWS)
            {
                int i = hitCell.y * COLS + hitCell.x;
                byte t = grid[i];
                if (t == BEDROCK || t == EMPTY) return;
                int need;
                if (DRILL_TIER.TryGetValue(t, out need) && GameState.DrillTier < need)
                {
                    if (msgT <= 0) ShowMsg("雷射太弱！要 Lv" + (need + 1) + " 採礦雷射才挖得動" + GameState.ItemName(DROPS[t]) + "。", 2f);
                    return;
                }
                float prog;
                mineProgress.TryGetValue(i, out prog);
                prog += power * dt;
                Sfx.Play("dig", 0.45f, 0.9f + mineBarRatio * 0.3f, 0.11f);
                // 越深的地層越硬（v0.20）：升級雷射後也不會一路秒穿到底
                int L = LayerAt((hitCell.y - SURF) * METERS_PER_TILE);
                float hardNeed = HARDNESS[t] * LAYER_HARD[L];
                mineBarCell = hitCell;
                mineBarRatio = prog / hardNeed;
                if (prog >= hardNeed)
                {
                    grid[i] = EMPTY;
                    mineProgress.Remove(i);
                    // v0.39 手感：方塊碎掉的碎片與音效
                    string dropId;
                    DROPS.TryGetValue(t, out dropId);
                    Color chip = dropId != null ? GameState.Item(dropId).Color : GameState.Hex("#b0603a");
                    Juice.Debris(world, new Vector3(hitCell.x + 0.5f, -(hitCell.y + 0.5f), ZC - 0.2f), chip, 7, 0.13f, 3f);
                    Sfx.Play("break", 0.8f);
                    shake = Mathf.Max(shake, 0.06f);
                    RemoveDecor(hitCell.x, hitCell.y);
                    MarkDirty(hitCell.x, hitCell.y);
                    string drop;
                    if (DROPS.TryGetValue(t, out drop))
                    {
                        Give(drop, hitCell);
                        if (GameState.IsMineral(drop))
                        {
                            Skills.AddXp("explore", 1); // v0.45 探勘經驗
                            if (Rand() < Skills.ExtraOreChance) Give(drop, hitCell); // 探勘徽章「礦工」
                        }
                    }
                }
                else mineProgress[i] = prog;
            }
        }

        void UpdateCrawlers(float dt)
        {
            FlushPendingSpawns();
            var pc = pPos + P_SIZE / 2;
            foreach (var c in crawlers)
            {
                var sp = c.Sp ?? Bestiary.Get("crawler");
                var cc = c.Pos + c.Size / 2;
                float dx = pc.x - cc.x, dy = pc.y - cc.y;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                int toward = dx > 0 ? 1 : -1;
                c.Scared -= dt;
                c.T -= dt;
                bool floor, wall;
                if (c.Boss) { if (!BackOff(c, toward, dt)) { if (BossSp(c).BossAi != null) BossMove(c, dt, dist, dx, toward); else { c.AiT -= dt; ChargeAi(c, sp, dt, dist, toward, new Vector2(dx, dy)); } } } // v0.64、v0.81
                else switch (sp.Move)
                {
                    case Move.Fly:
                    {
                        // 飛行型：不受重力，在家附近繞圈；會咬人的看到人就飛過來，不咬人的會躲開
                        Vector2 target;
                        if (c.Scared > 0 || (sp.Damage <= 0 && dist < 4f)) target = cc - new Vector2(dx, dy).normalized * 3f;
                        else if (sp.Damage > 0 && dist < 5.5f) target = pc;
                        else target = c.Home + new Vector2(Mathf.Sin(time * 0.7f + c.Phase) * 2.2f, Mathf.Cos(time * 1.1f + c.Phase) * 0.9f);
                        var to = target - cc;
                        float sp2 = sp.Speed * (c.Scared > 0 ? 2f : (sp.Damage > 0 && dist < 5.5f ? 1.5f : 1f));
                        c.Vel = to.magnitude > 0.1f ? to.normalized * Mathf.Min(sp2, to.magnitude * 3f) : Vector2.zero;
                        MoveBox(ref c.Pos, c.Size, ref c.Vel, dt, out floor, out wall);
                        if (Mathf.Abs(c.Vel.x) > 0.05f) c.Dir = c.Vel.x > 0 ? 1 : -1;
                        break;
                    }
                    case Move.Hop:
                    {
                        c.Vel.y = Mathf.Min(c.Vel.y + GRAVITY * dt, MAX_FALL);
                        MoveBox(ref c.Pos, c.Size, ref c.Vel, dt, out floor, out wall);
                        if (wall) { c.Dir = -c.Dir; c.Vel.x = -c.Vel.x * 0.5f; }
                        if (floor)
                        {
                            c.Vel.x = 0;
                            if (c.T <= 0)
                            {
                                bool scared = c.Scared > 0 || (sp.Damage <= 0 && dist < 5f);
                                if (scared) c.Dir = -toward;
                                else if (sp.Damage > 0 && dist < 6f && Mathf.Abs(dy) < 3f) c.Dir = toward;
                                else if (Rand() < 0.4f) c.Dir = -c.Dir;
                                c.T = scared ? 0.35f : 0.9f + Rand() * 0.9f;
                                c.Vel = new Vector2(c.Dir * sp.Speed * (scared ? 2.4f : 1.6f), scared ? -8.5f : -7f);
                            }
                        }
                        break;
                    }
                    default:
                    {
                        float speed = sp.Speed, atk; // v0.81：蓄力 → 撲 → 喘
                        if (sp.Move != Move.Flee && !c.Hidden && Attack(c, sp, dx, dy, toward, dt, out atk)) speed = atk;
                        else if (sp.Move == Move.Hide)
                        {
                            // 偽裝型：不動，人靠近才跳出來追，追累了又縮回去
                            if (c.Hidden)
                            {
                                speed = 0;
                                if (dist < 2.6f)
                                {
                                    c.Hidden = false;
                                    c.T = 5f;
                                    c.Vel.y = -5f;
                                    Sfx.Play("angry", 0.8f, 1.3f);
                                    Float(c.Pos + Vector2.up * 0.3f, "！", Ui.Yellow);
                                }
                            }
                            else
                            {
                                c.Dir = toward;
                                speed = sp.Speed * 1.6f;
                                if (dist < 4f) c.T = Mathf.Max(c.T, 1.5f);
                                if (c.T <= 0 && dist > 5f) c.Hidden = true;
                            }
                        }
                        else if (sp.Move == Move.Flee)
                        {
                            // 逃跑型：人靠近就往反方向跑，被雷射照過跑更快
                            if (c.Scared > 0 || dist < 6f) { c.Dir = -toward; speed = sp.Speed * (c.Scared > 0 ? 2.2f : 1.6f); }
                            else speed = sp.Speed * 0.5f;
                        }
                        else if (Mathf.Abs(dx) < 5 && Mathf.Abs(dy) < 1.5f)
                        {
                            c.Dir = toward;
                            speed = sp.Speed * 1.8f;
                        }
                        c.Vel.x = c.Dir * speed;
                        c.Vel.y = Mathf.Min(c.Vel.y + GRAVITY * dt, MAX_FALL);
                        MoveBox(ref c.Pos, c.Size, ref c.Vel, dt, out floor, out wall);
                        if (wall) c.Dir = -c.Dir;
                        else if (floor && sp.Move != Move.Flee && speed > 0 && c.AiState != 2)
                        {
                            float ax = c.Pos.x + (c.Dir > 0 ? c.Size.x + 0.06f : -0.06f);
                            if (!Solid(Mathf.FloorToInt(ax), Mathf.FloorToInt(c.Pos.y + c.Size.y + 0.06f))) c.Dir = -c.Dir;
                        }
                        break;
                    }
                }
                c.Hurt -= dt;
                if (c.Damage > 0 && !c.Hidden && !c.Burrowed && invuln <= 0 && !(c.Boss && Exposed(c) && BossSp(c).BossAi != "summon") /* v0.81 頭暈的時候撞不痛 */ && !Open(c) && echoAt == null /* 心跳的光圈裡很安全 */ && new Rect(c.Pos, c.Size).Overlaps(new Rect(pPos, P_SIZE)))
                {
                    // 太空衣 Lv5 以上（耐性 >100）會減少受到的傷害
                    float dmg = c.Damage * (1f - Mathf.Clamp01((GameState.SuitRating - 100) / 300f));
                    oxygen -= dmg;
                    Sfx.Play("hurt");
                    Juice.HitStop(0.05f);
                    invuln = 1.1f;
                    if (c.Boss) c.Recoil = 0.7f; // v0.81：撞到就先退開
                    if (!c.Boss && sp.Move == Move.Fly) c.Scared = 2.4f; // 咬到一口就先飛開，不會黏著人一直咬
                    pVel = new Vector2(Mathf.Sign(pc.x - cc.x) * 8f, -6f);
                    Float(pPos, "-" + Mathf.CeilToInt(dmg) + " 氧氣", GameState.Hex("#ff6a5a"));
                    ShowMsg(c.Boss ? BossSp(c).Name + "撞到你了！看到蓄力就按 " + Ui.Key(Keys.Name("dodge")) + " 閃開，等牠露出破綻再打。" : "太空衣被" + (Bestiary.Known(sp.Id) ? sp.Name : "地底生物") + "咬破了！牠頭上出現「！」的時候用雷射打斷牠，或按 " + Ui.Key(Keys.Name("dodge")) + " 閃開。", 3f);
                }
            }
        }

        void CollectPickups()
        {
            var pr = new Rect(pPos, P_SIZE);
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                var pk = pickups[i];
                var r = new Rect(pk.Cell.x + 0.2f, pk.Cell.y + 0.25f, 0.6f, 0.75f);
                if (pk.Type == "q_supply" || pk.Type == "q_gpart") r = new Rect(pk.Cell.x - 0.3f, pk.Cell.y - 0.3f, 1.6f, 1.6f); // v0.74：洞只有一格高，挖到旁邊就拿得到
                if (pk.Type == "crate")
                {
                    if (!pr.Overlaps(r)) continue;
                    OpenCrate(r.position);
                    Destroy(pk.Obj);
                    pickups.RemoveAt(i);
                    continue;
                }
                if (pk.Type == "q_vent" || pk.Type == "q_echo") continue; // 要按住 E 安裝（UpdateVents）
                bool took;
                if (CollectV73(pk, pr.Overlaps(r), out took)) // v0.73 孢子寶寶、火山岩、共鳴器
                {
                    if (!took) continue;
                    Destroy(pk.Sq.gameObject);
                    if (pk.Light != null) Destroy(pk.Light.gameObject);
                    pickups.RemoveAt(i);
                    continue;
                }
                if (pk.Type.StartsWith("q_"))
                {
                    if (!pr.Overlaps(r)) continue;
                    TakeQuestItem(pk.Type, r.position);
                    Destroy(pk.Sq.gameObject);
                    if (pk.Light != null) Destroy(pk.Light.gameObject);
                    pickups.RemoveAt(i);
                    continue;
                }
                if (pr.Overlaps(r) && Give(pk.Type, r.position))
                {
                    Destroy(pk.Sq.gameObject);
                    if (pk.Light != null) Destroy(pk.Light.gameObject);
                    pickups.RemoveAt(i);
                }
            }
        }

        int BagCount()
        {
            int n = 0;
            foreach (var v in bag.Values) n += v;
            return n;
        }

        bool Give(string id, Vector2 at)
        {
            if (BagCount() >= GameState.BagCapacity)
            {
                // 背包滿了：撿到比較值錢的，就自動丟掉背包裡最便宜的一個
                string cheap = null;
                foreach (var kv in bag)
                    if (kv.Value > 0 && (cheap == null || GameState.ItemValue(kv.Key) < GameState.ItemValue(cheap))) cheap = kv.Key;
                if (cheap == null || GameState.ItemValue(cheap) >= GameState.ItemValue(id))
                {
                    if (msgT <= 0) ShowMsg("背包滿了！回氣閘卸貨，或到補給站升級背包。", 2f);
                    return false;
                }
                bag[cheap] -= 1;
                Float(at + Vector2.up * 0.6f, "丟掉 " + GameState.ItemName(cheap), new Color(1, 1, 1, 0.6f));
            }
            int n;
            bag.TryGetValue(id, out n);
            bag[id] = n + 1;
            Float(at, "+1 " + GameState.ItemName(id), GameState.Item(id).Color);
            Sfx.Play(GameState.IsMineral(id) ? "ore" : "pickup", 0.7f, 1f, 0.06f);
            return true;
        }

        bool Give(string id, Vector2Int cell)
        {
            return Give(id, new Vector2(cell.x, cell.y));
        }

        void End(bool blackout)
        {
            ended = true;
            if (tutPanel != null && GameState.Flag("tut_dive") >= 5) GameState.Flags["tut_dive"] = TUT_DONE; // 回到基地就算學會了
            laser.enabled = laserLight.enabled = false;
            SettleV73(blackout); // v0.73 孢子寶寶
            var b = new Dictionary<string, int>(bag);
            // v0.61：氧氣用完不再掉東西，改成付救援費＋隔天體力變少（在 GameManager 結算）
            int meatBack;
            b.TryGetValue("meat", out meatBack);
            Kitchen.DivePrime = Mathf.Min(primeCaught, meatBack);
            Goals.LiveExtra = null; // 結算時才正式加進統計，避免重複算
            if (Finished != null) Finished(b, blackout, maxDepth);
        }

        // ================================================================ 畫面

        void UpdateVisuals()
        {
            // 太空人
            string key = "astro_idle";
            if (jetting) key = "astro_jet";
            else if (inWater) key = (time % 0.7f) < 0.35f ? "astro_walk1" : "astro_walk2"; // 踢水
            else if (!pFloor && !Demo) key = "astro_walk1";
            else if (walkT > 0) key = (walkT % 0.3f) < 0.15f ? "astro_walk1" : "astro_walk2";
            player.Set(key, facing < 0);
            player.transform.localPosition = new Vector3(pPos.x + P_SIZE.x / 2, -(pPos.y + P_SIZE.y), ZC);
            player.transform.localScale = new Vector3(1f, Crouch(), 1f); // v0.81
            player.SetVisible(Dodging || !(invuln > 0 && (time % 0.16f) < 0.08f));
            UpdateBubbles(Time.deltaTime);
            jetFlame.SetActive(jetting);
            if (jetting) jetFlame.transform.localScale = new Vector3(1, 0.8f + UnityEngine.Random.value * 0.5f, 1);

            foreach (var c in crawlers)
            {
                bool frameA = ((time * 6f + c.Pos.x) % 2f) < 1f;
                if (c.Boss)
                {
                    // v0.63：每隻 Boss 自己的圖和大小；v0.79：所有生物的圖都朝右
                    var bsp = BossSp(c);
                    c.Sq.gameObject.SetActive(!c.Burrowed);
                    string bt = bsp.Sprite + (frameA ? "_a" : "_b");
                    c.Sq.Set(bt, c.Dir < 0);
                    float bk = bsp.BossWidth / Mathf.Max(0.01f, c.Sq.Width);
                    c.Sq.transform.localScale = new Vector3(bk, bk, 1f);
                    c.Sq.transform.localPosition = new Vector3(c.Pos.x + c.Size.x / 2, -(c.Pos.y + c.Size.y) - 0.06f, ZC + 0.1f);
                    // v0.81：蓄力時發紅光、露出破綻時發金光
                    bool wind = BossSp(c).BossAi == null && c.AiState == 1;
                    c.Sq.SetMaterial(c.Hurt > 0 ? Art.Glow(bt, GameState.Hex("#ff9090"), 1.5f) : wind && (time % 0.2f) < 0.1f ? Art.Glow(bt, GameState.Hex("#ff7a5a"), 1.4f) : Exposed(c) ? Art.Glow(bt, GameState.Hex("#ffe08a"), 1.15f) : Art.Glow(bt, Color.white, 0.8f));
                    continue;
                }
                // v0.41：每種生物自己的圖；偽裝中用偽裝圖，飛行型拍翅比較快，跳躍型在空中用第二格
                var csp = c.Sp ?? Bestiary.Get("crawler");
                bool fa = csp.Move == Move.Fly ? ((time * 9f + c.Phase) % 2f) < 1f : frameA;
                if (csp.Move == Move.Hop) fa = Mathf.Abs(c.Vel.y) < 0.5f;
                string ck = c.Hidden ? csp.Sprite + "_h" : csp.Sprite + (fa ? "_a" : "_b");
                c.Sq.Set(ck, c.Dir < 0);
                float yOff = csp.Move == Move.Fly ? Mathf.Sin(time * 3f + c.Phase) * 0.05f : 0f;
                c.Sq.transform.localPosition = new Vector3(c.Pos.x + c.Size.x / 2, -(c.Pos.y + c.Size.y) - 0.06f + yOff, ZC + 0.1f);
                c.Sq.SetMaterial(c.Hurt > 0 ? Art.Glow(ck, GameState.Hex("#ff9090"), 1.5f) : Winding(c) && (time % 0.16f) < 0.08f ? Art.Glow(ck, GameState.Hex("#ff6a5a"), 1.5f) : Open(c) ? Art.Glow(ck, GameState.Hex("#ffe08a"), 1.1f) : Art.Lit(ck));
            }

            for (int i = 0; i < spores.Count; i++)
            {
                var t = spores[i];
                var lp = t.localPosition;
                lp.y += Mathf.Sin(time * 1.3f + i * 1.7f) * Time.deltaTime * 0.25f;
                t.localPosition = lp;
            }

            foreach (var pk in pickups)
            {
                if (pk.Type != "microbe") continue;
                float bob = Mathf.Round(Mathf.Sin(time * 3f + pk.Cell.x)) * 0.06f;
                pk.Sq.transform.localPosition = new Vector3(pk.Cell.x + 0.5f, -(pk.Cell.y + 1) + bob, ZC + 0.3f);
                if (pk.Light != null) pk.Light.intensity = 1.4f + Mathf.Sin(time * 4f + pk.Cell.x) * 0.4f;
            }

            for (int i = floats.Count - 1; i >= 0; i--)
            {
                var f = floats[i];
                f.T -= Time.deltaTime;
                f.World += Vector3.up * Time.deltaTime * 0.9f;
                if (f.T <= 0) { Destroy(f.Label.gameObject); floats.RemoveAt(i); continue; }
                PlaceAtWorld(f.Label.rectTransform, f.World);
                var col = f.Label.color;
                col.a = Mathf.Clamp01(f.T / 0.4f);
                f.Label.color = col;
            }
        }

        void SnapCamera()
        {
            var c = Demo ? new Vector3(OX + 9f, -SURF + 2.2f, 0) : new Vector3(pPos.x, -pPos.y, 0);
            cam.transform.position = CamTarget(c);
        }

        Vector3 CamTarget(Vector3 focus)
        {
            // 鏡頭距離 22：看得到約 14 格高；左右限制在地圖內
            float dist = 22f;
            float halfW = dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect;
            float x = Mathf.Clamp(focus.x, halfW - 0.5f, COLS - halfW + 0.5f);
            float y = Mathf.Clamp(focus.y + 1.6f, -ROWS + 7f, 3f);
            return new Vector3(x, y, TerrainChunk.FRONT - dist);
        }

        void FollowCamera(Vector3 focus, bool instant)
        {
            var target = CamTarget(focus);
            cam.transform.position = instant ? target : Vector3.SmoothDamp(cam.transform.position, target, ref camVel, 0.12f);
            if (shake > 0)
            {
                shake -= Time.deltaTime;
                if (Settings.Shake) cam.transform.position += (Vector3)(UnityEngine.Random.insideUnitCircle * 0.25f * Mathf.Clamp01(shake * 2f));
            }
        }

        void PlaceAtWorld(RectTransform rt, Vector3 world)
        {
            var sp = cam.WorldToScreenPoint(world);
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, sp, null, out local);
            rt.anchoredPosition = local;
        }

        void Float(Vector2 gridPos, string text, Color color)
        {
            if (Demo) return;
            var t = Ui.Label(canvas.transform, text, 18, color, false, TextAnchor.MiddleCenter);
            Ui.Outline(t, new Color(0.05f, 0.06f, 0.1f), 2);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(300, 30);
            var f = new FloatText { World = new Vector3(gridPos.x + 0.3f, -gridPos.y + 0.3f, ZC), Label = t, T = 1.2f };
            floats.Add(f);
            PlaceAtWorld(t.rectTransform, f.World);
        }

        // ================================================================ HUD

        // ================================================================ 黑暗與火把（v0.33，像泰拉瑞亞）
        // 地底本身全黑；v0.81 起主角身上的燈照得比較遠，走過的地方會留下淡淡的輪廓。其他光來自：地表的日光（從洞口往下照）、自己插的火把、
        // 熔岩池／晶簇／孢子／發光微生物、雷射打到的地方。用格子光照圖算亮度，
        // 再用一張貼在地形前面的半透明黑圖蓋住暗的地方（雙線性過濾，邊緣柔和）。

        /// <summary>除錯：關掉黑幕看整個地形（只在這次下潛有效）。</summary>
        public static bool DebugNoDark;

        const int DARK_PAD = 4;              // 地圖左右多蓋幾格
        const float DECAY_AIR = 0.075f;      // 光經過空氣每格衰減（火把約照 12 格）
        const float DECAY_SOLID = 0.22f;     // 光照進方塊每格衰減（看得到洞壁 2～3 格）
        const float TORCH_REACH = 5.5f;      // 插火把的最遠距離（格）

        float[] light;
        float[] seen; // v0.81：走過、照到過的地方會留下淡淡的輪廓
        Color32[] darkPx;
        Texture2D darkTex;
        GameObject darkRoot;
        readonly Dictionary<int, GameObject> torches = new Dictionary<int, GameObject>();
        bool torchTip;

        void BuildDarkness()
        {
            DebugNoDark = false;
            light = new float[COLS * ROWS];
            seen = new float[COLS * ROWS];
            int W = COLS + DARK_PAD * 2;
            darkPx = new Color32[W * ROWS];
            darkTex = new Texture2D(W, ROWS, TextureFormat.RGBA32, false);
            darkTex.wrapMode = TextureWrapMode.Clamp;
            darkTex.filterMode = FilterMode.Bilinear;

            darkRoot = new GameObject("Darkness", typeof(RectTransform));
            darkRoot.transform.SetParent(world, false);
            var cv = darkRoot.AddComponent<Canvas>();
            cv.renderMode = RenderMode.WorldSpace;
            cv.worldCamera = cam;
            var rt = (RectTransform)darkRoot.transform;
            rt.pivot = Vector2.zero;
            rt.sizeDelta = new Vector2(W, ROWS);
            rt.localScale = Vector3.one;
            rt.localPosition = new Vector3(-DARK_PAD, -ROWS, TerrainChunk.FRONT - 0.08f);
            var img = new GameObject("dark", typeof(RectTransform));
            img.transform.SetParent(darkRoot.transform, false);
            var ri = img.AddComponent<RawImage>();
            ri.texture = darkTex;
            ri.raycastTarget = false;
            Ui.Stretch(ri.rectTransform);
        }

        int Idx(int x, int y) { return y * COLS + x; }

        void AddLight(int x, int y, float v)
        {
            if (x < 0 || x >= COLS || y < 0 || y >= ROWS) return;
            int i = Idx(x, y);
            if (v > light[i]) light[i] = v;
        }

        void Relax(int i, int j, float mult)
        {
            float c = (grid[i] == EMPTY ? DECAY_AIR : DECAY_SOLID) * mult;
            float v = light[j] - c;
            if (v > light[i]) light[i] = v;
        }

        int lx0, lx1, ly0, ly1;

        void ComputeLight()
        {
            // v0.82：地圖變大了，只算玩家附近（畫面看得到的範圍再多一圈）
            int pcx = Mathf.FloorToInt(pPos.x), pcy = Mathf.FloorToInt(pPos.y);
            lx0 = Mathf.Clamp(pcx - 46, 0, COLS - 1); lx1 = Mathf.Clamp(pcx + 46, 0, COLS - 1);
            ly0 = Mathf.Clamp(pcy - 28, 0, ROWS - 1); ly1 = Mathf.Clamp(pcy + 28, 0, ROWS - 1);
            for (int y = ly0; y <= ly1; y++) System.Array.Clear(light, y * COLS + lx0, lx1 - lx0 + 1);
            // 日光：露天的地方全亮，從洞口往下照，越深越弱（約 12 格後就照不到）
            for (int x = lx0; x <= lx1; x++)
            {
                for (int y = ly0; y <= ly1; y++) if (outdoor[Idx(x, y)]) light[Idx(x, y)] = 1f;
                for (int y = surfTop[x]; y <= ly1; y++)
                {
                    if (grid[Idx(x, y)] != EMPTY) break;
                    float sun = 1f - (y - surfTop[x] + 1) * 0.08f;
                    if (sun <= 0f) break;
                    if (y >= ly0) light[Idx(x, y)] = sun;
                }
            }
            foreach (var kv in torches) AddLight(kv.Key % COLS, kv.Key / COLS, 1f);
            if (Lake) // v0.70：湖水自己會發一點微光，遠處的岩島看得到輪廓
                for (int y = Mathf.Max(WaterRow, ly0); y <= ly1; y++) for (int x = lx0; x <= lx1; x++) { int i = Idx(x, y); if (grid[i] == EMPTY) light[i] = Mathf.Max(light[i], 0.2f); }
            for (int k = glowSources.Count - 1; k >= 0; k--)
            {
                var g = glowSources[k];
                if (g.Obj == null) { glowSources.RemoveAt(k); continue; }
                AddLight(g.Cell.x, g.Cell.y, g.Power);
            }
            foreach (var pk in pickups) if (pk.Type == "microbe") AddLight(pk.Cell.x, pk.Cell.y, 0.55f);
            if (lasering && laserEnd.x > -900) AddLight(Mathf.FloorToInt(laserEnd.x), Mathf.FloorToInt(laserEnd.y), 0.5f);
            // 主角身上只有一點點微光，剛好看得到自己的輪廓
            AddLight(Mathf.FloorToInt(pPos.x + P_SIZE.x / 2), Mathf.FloorToInt(pPos.y + P_SIZE.y / 2), Village.RuneLight || inWater ? 0.76f : 0.6f); // v0.67 光之符文：身上多一圈光

            // 兩輪「正掃＋反掃」把光往四周擴散（8 方向，斜角衰減 ×1.41）
            for (int it = 0; it < 2; it++)
            {
                for (int y = ly0; y <= ly1; y++)
                    for (int x = lx0; x <= lx1; x++)
                    {
                        int i = Idx(x, y);
                        if (x > 0) Relax(i, i - 1, 1f);
                        if (y > 0)
                        {
                            Relax(i, i - COLS, 1f);
                            if (x > 0) Relax(i, i - COLS - 1, 1.41f);
                            if (x < COLS - 1) Relax(i, i - COLS + 1, 1.41f);
                        }
                    }
                for (int y = ly1; y >= ly0; y--)
                    for (int x = lx1; x >= lx0; x--)
                    {
                        int i = Idx(x, y);
                        if (x < COLS - 1) Relax(i, i + 1, 1f);
                        if (y < ROWS - 1)
                        {
                            Relax(i, i + COLS, 1f);
                            if (x < COLS - 1) Relax(i, i + COLS + 1, 1.41f);
                            if (x > 0) Relax(i, i + COLS - 1, 1.41f);
                        }
                    }
            }
        }

        void UpdateDarkness(int depthCells)
        {
            if (darkRoot == null) return;
            darkRoot.SetActive(!DebugNoDark);
            if (DebugNoDark) return;
            ComputeLight();
            int W = COLS + DARK_PAD * 2;
            for (int py = 0; py < ROWS; py++)
            {
                int y = ROWS - 1 - py; // 貼圖由下往上，格子由上往下
                if (y < ly0 || y > ly1) continue;
                for (int px = 0; px < W; px++)
                {
                    int x = px - DARK_PAD;
                    if (x >= 0 && x < COLS && (x < lx0 || x > lx1)) continue;
                    float l = x >= 0 && x < COLS ? light[Idx(x, y)] : (y < SURF - 18 ? 1f : 0f);
                    if (x >= 0 && x < COLS)
                    {
                        int si = Idx(x, y);
                        if (l > 0.3f) seen[si] = 0.24f;
                        if (seen[si] > l) l = seen[si];
                        if (y < SURF && l < 0.62f && grid[si] != EMPTY) l = 0.62f; // 山的外形遠遠就看得到，洞裡才是暗的
                    }
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(l / 0.8f));
                    darkPx[py * W + px] = new Color32(4, 2, 8, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            darkTex.SetPixels32(darkPx);
            darkTex.Apply();
        }

        // ---------------------------------------------------------------- 電擊網（v0.37）

        /// <summary>Q：朝滑鼠方向丟電擊網，範圍內的甲殼蟲（守護巨獸除外）直接活捉，變成 2 塊極品甲殼肉。</summary>
        float photoCd;

        /// <summary>v0.47 Marsgram：P 拍下附近最近的生物。</summary>
        void UpdatePhotoInput()
        {
            photoCd -= Time.deltaTime;
            if (!Keys.PhotoPressed || ended || Demo || photoCd > 0) return;
            photoCd = 0.8f;
            PhotoFlash.Fire();
            Sfx.Play("click", 1f, 0.7f);
            var pc = pPos + P_SIZE / 2;
            Crawler best = null;
            float bd = 7f;
            foreach (var c in crawlers)
            {
                if (c.Hidden || c.Sp == null) continue;
                float d = Vector2.Distance(c.Pos + c.Size / 2, pc);
                if (d < bd) { bd = d; best = c; }
            }
            if (best == null) { ShowMsg("鏡頭裡沒有生物……靠近一點再按 " + Ui.Key("P") + "。", 2f); return; }
            ShowMsg(Marsgram.TakePhoto(best.Sp, bd), 2.5f);
            Float(best.Pos + Vector2.up * 0.4f, "喀嚓！", Ui.Cyan);
        }

        void UpdateNetInput()
        {
            if (!Keys.NetKeyPressed || ended || Demo || InAirlock()) return;
            if (Kitchen.Nets <= 0) { ShowMsg("沒有電擊網了！補給站有賣（5 張 $" + Kitchen.NetPrice + "）。", 2f); return; }
            var c = pPos + P_SIZE / 2;
            var m = MouseGrid();
            var dir = m - c;
            if (dir.magnitude > Kitchen.NetRange) m = c + dir.normalized * Kitchen.NetRange;
            Kitchen.Nets -= 1;
            Sfx.Play("net");
            var fx = new GameObject("netfx");
            fx.transform.SetParent(world, false);
            fx.transform.localPosition = new Vector3(m.x, -m.y, ZC - 0.3f);
            Art.Stand("d_net", fx.transform, new Vector3(0, -1.33f, 0), 1.6f);
            fx.AddComponent<NetFlash>().Max = Skills.NetMult;
            int caught = 0;
            Species firstNet = null, lastNet = null;
            foreach (var cr in crawlers.ToArray())
            {
                if (cr.Boss) continue;
                if (Vector2.Distance(cr.Pos + cr.Size / 2, m) > Kitchen.NetRadius * Skills.NetMult + 0.3f) continue;
                crawlers.Remove(cr);
                Destroy(cr.Sq.gameObject);
                // v0.41：活捉拿到這種生物的全部材料，肉是極品（兩份）
                var sp = cr.Sp ?? Bestiary.Get("crawler");
                for (int di = 0; di < sp.Drops.Length; di++)
                {
                    var dropId = sp.Drops[di];
                    if (dropId == "meat") { for (int k = 0; k < 2; k++) if (Give("meat", cr.Pos)) primeCaught++; }
                    else { Give(dropId, cr.Pos); if (di == 0) Give(dropId, cr.Pos); } // 主要食材活捉也是兩份
                }
                if (Bestiary.Record(sp, true) && firstNet == null) firstNet = sp;
                var adopt = Ranch.TryAdopt(sp); // v0.48：可以養的帶回牧場
                if (adopt != null) { Float(cr.Pos + Vector2.up * 1.4f, "→ 生態艙", Ui.Cyan); ShowMsg(adopt, 2.5f); }
                lastNet = sp;
                caught++;
            }
            if (firstNet != null) DiscoveryCard.Show(transform, firstNet, true);
            if (caught > 0)
            {
                Float(m + Vector2.up * 0.8f, "活捉成功！" + (caught == 1 ? lastNet.Name : caught + " 隻") + " ★", Ui.Yellow);
                Story.AddStat("netted", caught);
            }
            else Float(m, "沒抓到", new Color(1, 1, 1, 0.7f));
        }

        // ---------------------------------------------------------------- 火把

        void UpdateTorchInput()
        {
            if (!(Keys.RightMouseDown || Keys.TorchKeyPressed)) return;
            Vector2Int cell;
            if (Keys.RightMouseDown)
            {
                var m = MouseGrid();
                cell = new Vector2Int(Mathf.FloorToInt(m.x), Mathf.FloorToInt(m.y));
            }
            else cell = new Vector2Int(Mathf.FloorToInt(pPos.x + P_SIZE.x / 2), Mathf.FloorToInt(pPos.y + P_SIZE.y / 2)); // F：插在腳邊
            if (cell.x < 1 || cell.x >= COLS - 1 || cell.y < 1 || cell.y >= ROWS - 1 || Outdoor(cell.x, cell.y)) return;
            int key = Idx(cell.x, cell.y);
            GameObject t;
            if (torches.TryGetValue(key, out t))
            {
                Destroy(t);
                torches.Remove(key);
                GameState.Torches += 1;
                TorchCount(-1); // v0.75
                Float(new Vector2(cell.x, cell.y), "收回火把", GameState.Hex("#ffb35a"));
                return;
            }
            var c = pPos + P_SIZE / 2;
            if (Vector2.Distance(c, new Vector2(cell.x + 0.5f, cell.y + 0.5f)) > TORCH_REACH) { ShowMsg("太遠了，靠近一點再插火把。", 1.5f); return; }
            if (grid[key] != EMPTY) { ShowMsg("火把要插在空的地方（洞壁旁邊）。", 1.5f); return; }
            if (GameState.Torches <= 0) { ShowMsg("沒有火把了！到補給站買（10 支 $" + GameState.TorchPrice + "）。", 2f); return; }
            GameState.Torches -= 1;
            Sfx.Play("torch", 0.7f);
            torches[key] = MakeTorch(cell);
            TorchCount(1); // v0.75
        }

        GameObject MakeTorch(Vector2Int cell)
        {
            var root = new GameObject("torch");
            root.transform.SetParent(world, false);
            root.transform.localPosition = new Vector3(cell.x + 0.5f, -(cell.y + 1), ZC + 0.25f);
            Art.Stand("d_torch", root.transform, Vector3.zero);
            Art.Stand("d_flame", root.transform, new Vector3(0, 0.46f, -0.02f), 2.2f).gameObject.AddComponent<TorchFlicker>();
            return root;
        }

        void BuildHud()
        {
            var v = Ui.Panel(canvas.transform, 340, "ui_panel", 14, 6);
            Ui.Place((RectTransform)v.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -14), new Vector2(340, 100));
            oxyLabel = Ui.Label(v.transform, "", 24, null, false);
            var bar = Ui.Bar(v.transform, GameState.Hex("#4fb4ff"), out oxyFill);
            Ui.Size(bar, -1, 18);
            depthLabel = Ui.Label(v.transform, "", 24, null, false);
            bagLabel = Ui.Label(v.transform, "", 24, null, false);
            bagItems = Ui.Label(v.transform, "", 12, new Color(1, 1, 1, 0.8f));
            trendLabel = Ui.Label(v.transform, "", 14, new Color(1, 1, 1, 0.9f));

            var m = Ui.Panel(canvas.transform, 0, "ui_panel", 12, 0);
            Ui.Place((RectTransform)m.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(372, -14), new Vector2(100, 50));
            msgLabel = Ui.Label(m.transform, "", 24, null, false);
            msgPanel = m.gameObject;

            var h = Ui.Panel(canvas.transform, 0, "ui_panel", 12, 0);
            Ui.Place((RectTransform)h.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(100, 50));
            hintLabel = Ui.Label(h.transform, "", 24, null, false);

            // 第一次探勘教學（v0.25）：畫面上方一步一步提示，做完就不再出現
            if (!Demo && Settings.Tutorials && GameState.Flag("tut_dive") < TUT_DONE && GameState.Day <= 5)
            {
                var tp = Ui.Panel(canvas.transform, 0, "ui_header", 16, 0);
                Ui.Place((RectTransform)tp.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(100, 56));
                tutLabel = Ui.Label(tp.transform, "", 22, Ui.Yellow, false);
                tutPanel = tp.gameObject;
            }
        }

        // ---------------------------------------------------------------- 守護巨獸演出（v0.28）
        float shake;
        bool bossSeen, siteMsg;
        GameObject bossPanel;
        Image bossFill;
        Text bossName;

        void UpdateBossUi()
        {
            Crawler boss = NearestBoss();
            bool near = boss != null && Vector2.Distance(boss.Pos, pPos) < 10f;
            if (near && !boss.Seen)
            {
                boss.Seen = true;
                shake = 0.8f;
                ShowMsg("！！ " + BossSp(boss).Name + "出現 ！！　" + BossSp(boss).BossTip, 4f);
            }
            if (near && bossPanel == null)
            {
                var p = Ui.Panel(canvas.transform, 520, "ui_header", 12, 4);
                Ui.Place((RectTransform)p.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 96), new Vector2(520, 60)); // v0.64：移到下方，不擋住頭頂的 Boss
                bossName = Ui.Label(p.transform, BossSp(boss).Name, 20, GameState.Hex("#c896ff"), false, TextAnchor.MiddleCenter);
                Ui.Size(Ui.Bar(p.transform, GameState.Hex("#c896ff"), out bossFill), -1, 16);
                bossPanel = p.gameObject;
            }
            if (bossPanel != null)
            {
                bossPanel.SetActive(near);
                bool open = near && Exposed(boss);
                if (near) { bossFill.fillAmount = Mathf.Clamp01(boss.Hp / Mathf.Max(1f, boss.MaxHp)); bossFill.color = open ? Ui.Yellow : GameState.Hex("#c896ff"); }
                if (near && bossName != null) bossName.text = BossSp(boss).Name + (BossSp(boss).Phases > 1 ? "　第 " + (boss.Stage + 1) + "／" + BossSp(boss).Phases + " 階段" : "") + (open ? "　" + Ui.Y("破綻！快打！") : "");
                if (boss == null) { Destroy(bossPanel); bossPanel = null; }
            }
        }

        // ---------------------------------------------------------------- 第一次探勘教學
        const int TUT_DONE = 9;
        Text tutLabel;
        GameObject tutPanel;
        float tutT;

        void UpdateTutorial(int depthM)
        {
            if (tutPanel == null) return;
            int st = GameState.Flag("tut_dive");
            // v0.81：條件改成跟實際狀況一樣。洞就在旁邊，跳下去也算；東西夠了、或氧氣剩不多，才叫人回去
            int food = bag.Where(kv => !GameState.IsMineral(kv.Key)).Sum(kv => kv.Value), ore = BagCount() - food;
            bool enough = food >= 5 || oxygen < MaxOxy * 0.45f || BagCount() >= GameState.BagCapacity;
            if (st == 0 && leftBase) st = 1;
            else if (st == 1 && depthM >= 6) st = 2;
            else if (st == 2 && BagCount() > 0) st = 3;
            else if (st == 3 && (food >= 3 || enough)) { st = 4; tutT = 6f; }
            else if (st == 4) { tutT -= Time.deltaTime; if (tutT <= 0 && enough) st = 5; }
            GameState.Flags["tut_dive"] = st;
            string goal = "今晚的食材 " + Ui.C(food + "／5") + (ore > 0 ? "　礦 " + Ui.C(ore + "") : "");
            string[] text =
            {
                "往左或往右走出氣閘　" + Ui.Key(Keys.Name("left")) + Ui.Key(Keys.Name("right")),
                "跳進旁邊的洞，或按住 " + Ui.Key(Keys.Name("fire")) + " 自己往下挖",
                "按住 " + Ui.Key(Keys.Name("fire")) + " 對準方塊：灰點是鐵礦、藍白色是冰晶",
                "撿香菇、挖冰晶，都是今晚的菜！　" + goal,
                tutT > 0 ? "左上角是氧氣，用完要付救援費" : "繼續找食材　" + goal,
                "東西夠了！回氣閘按 " + Ui.Key(Keys.Name("use")) + "，或按 " + Ui.Key(Keys.Name("beacon")) + " 用信標直接回去",
            };
            tutLabel.text = st < text.Length ? text[st] : "";
            tutPanel.SetActive(st < text.Length);
        }

        void ShowMsg(string t, float dur)
        {
            if (msgLabel == null) return;
            msgLabel.text = t;
            msgT = dur;
        }

        void UpdateHud(int depthM, float depthRatio)
        {
            float mx = MaxOxy;
            oxyFill.fillAmount = oxygen / mx;
            oxyLabel.text = "氧氣 " + Ui.Y(Mathf.CeilToInt(oxygen) + "") + " / " + (int)mx + " 秒";
            bool low = oxygen < mx * 0.25f;
            oxyFill.color = low ? ((time % 0.5f) < 0.25f ? GameState.Hex("#ff5a4a") : GameState.Hex("#ff9a3a")) : GameState.Hex("#4fb4ff");
            int up = SURF - Mathf.FloorToInt(pPos.y + P_SIZE.y + 0.05f);
            string zone = depthM > 0 ? LAYERS[Mathf.Max(layer, 0)].Name : (DiveSite.Main ? "地表" : (DiveSite.Current.Name.Length > 5 ? "\n" : "") + DiveSite.Current.Name); // 名字太長就換行
            var under = pPos + P_SIZE / 2;
            bool open = Outdoor(Mathf.FloorToInt(under.x), Mathf.FloorToInt(under.y));
            if (up > 1) zone = open ? "地表" : "山洞裡"; // 高度那行比較長，潛點名字會超出面板
            else if (depthM > 0 && open) zone = "峽谷";
            if (inWater) zone = "湖水裡";
            if (!inWater && depthM > 0 && layer > 0 && (HazardDrain(layer) > 0 || (layer == 2 && GameState.SuitRating < 30)))
                zone += "\n" + Ui.C("！危險：" + LAYERS[layer].Hazard);
            depthLabel.text = (up > 1 ? "高度：+" + Ui.Y(up * METERS_PER_TILE + "") : "深度：" + Ui.Y(depthM + "")) + "公尺" + (zone.StartsWith("\n") ? "" : "｜") + zone;
            string way = WayHome();
            if (way != "") depthLabel.text += "\n<size=18>" + way + "</size>"; // v0.82：氣閘在中間，左右都要找得到路
            bagLabel.text = "背包：" + Ui.Y(BagCount() + "") + "/" + GameState.BagCapacity;
            bagItems.text = bag.Count > 0 ? GameState.ItemsText(bag) : "";
            bagItems.gameObject.SetActive(bag.Count > 0);
            if (primeCaught > 0) bagItems.text += "　" + Ui.Y("★極品甲殼肉×" + primeCaught);
            // v0.37：今晚熱門菜還缺什麼（扣掉背包裡已經撿到的）
            var trend = Kitchen.Trend;
            if (trend != null && !Demo && (GameState.Has("diner") || Colony.Legacy))
            {
                var miss = new List<string>();
                foreach (var kv in trend.Needs)
                {
                    int have = GameState.Storage[kv.Key];
                    int inBag;
                    bag.TryGetValue(kv.Key, out inBag);
                    int lack = kv.Value * 3 - have - inBag;
                    if (lack > 0) miss.Add(GameState.ItemName(kv.Key) + "×" + lack);
                }
                trendLabel.text = "今晚熱門：" + Ui.Y(trend.Name) + (miss.Count == 0 ? "　<color=#8cff7a>食材夠了</color>" : "\n還缺：<color=#ff9a7a>" + string.Join("、", miss.ToArray()) + "</color>");
                trendLabel.gameObject.SetActive(true);
            }
            else trendLabel.gameObject.SetActive(false);

            msgT -= Time.deltaTime;
            msgPanel.SetActive(msgT > 0);
            if (low && msgT <= 0 && !InAirlock()) { ShowMsg("氧氣不足！快回氣閘！", 1.5f); Sfx.Play("alarm", 0.6f, 1f, 3f); }

            if (InAirlock())
                hintLabel.text = (leftBase ? Ui.Key("E") + " 返回基地，結束今天的探勘" : "← 走出氣閘，兩邊都可以探勘 →　" + Ui.Key("A/D") + " 移動") +
                                 (Elevator.Count > 0 && DiveSite.Main ? "｜" + Ui.Key("T") + " 信標傳送" : "");
            else if (AtGate())
                hintLabel.text = Ui.Key("E") + " 走進石門，去晶語族村落（結束今天的探勘）";
            else if (DiveSite.Main && StationAt() >= 0)
                hintLabel.text = Ui.Key("T") + " 傳送（回氣閘或其他信標）";
            else if (inWater)
                hintLabel.text = Ui.Key("W/空白") + " 往上游｜" + Ui.Key("S") + " 往下潛｜" + Ui.Key("A/D") + " 左右｜" + Ui.Key("左鍵") + " 採集｜" + Ui.Key("R") + " 信標 " + GameState.Beacons + "｜" + Ui.Key("右鍵/F") + " 火把 " + GameState.Torches;
            else if (jetting)
                hintLabel.text = "噴射背包啟動中（耗氧 ×4）";
            else
                // v0.81：教學時只提操作，之後只留會用完的東西
                hintLabel.text = tutPanel.activeSelf
                    ? Ui.Key("W/空白") + " 跳，空中按住噴射｜" + Ui.Key("Shift") + " 閃避｜" + Ui.Key("F") + " 火把 " + GameState.Torches
                    : Ui.Key("R") + " 信標 " + GameState.Beacons + "｜" + Ui.Key("F") + " 火把 " + GameState.Torches + "｜" + Ui.Key("Q") + " 電擊網 " + Kitchen.Nets + "｜" + Ui.Key("Shift") + " 閃避";
        }
    }

    /// <summary>電擊網的閃光：放大後消失。</summary>
    public class NetFlash : MonoBehaviour
    {
        public float Max = 1f; // 圖的半徑就是電擊網的範圍，張到最大剛好等於抓得到的範圍
        float t;
        void Update()
        {
            t += Time.deltaTime;
            float k = Max * Mathf.Min(1f, 0.45f + t * 3.5f);
            transform.localScale = new Vector3(k, k, 1f);
            if (t > 0.3f) Destroy(gameObject);
        }
    }

    /// <summary>火把火焰輕輕跳動。</summary>
    public class TorchFlicker : MonoBehaviour
    {
        float seed;
        void Awake() { seed = UnityEngine.Random.value * 10f; }
        void Update()
        {
            float k = 1f + Mathf.Sin(Time.time * 11f + seed) * 0.08f + Mathf.Sin(Time.time * 17f + seed * 2f) * 0.06f;
            transform.localScale = new Vector3(1f, k, 1f);
        }
    }
}
