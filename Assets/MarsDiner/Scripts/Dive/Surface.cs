using System.Collections.Generic;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.82 出氣閘後的地表：氣閘在地圖中間，左右兩邊各有一串地形（高山、平頂山、峽谷、丘陵、石柱群、天然石橋），每天不一樣。
    /// 高山和平頂山裡有穿山的山洞，可以走過去，也可以爬到山頂。
    /// surfTop[x]＝那一直排從上面數來第一格地面；比它高的是露天，比它低的挖開以後是洞穴（後面有岩壁）。
    /// </summary>
    public partial class DivePhase
    {
        /// <summary>氣閘的位置（格）。每個潛點不一樣，都不在地圖邊邊。</summary>
        static int OX { get { return DiveSite.Current.AirX; } }
        static int AIRLOCK_LEFT { get { return OX + 1; } }
        static int AIRLOCK_RIGHT { get { return OX + 9; } }
        const int FLAT_L = 13, FLAT_R = 25; // 氣閘左右兩邊留平地（後面看得到殖民地的建築）

        int[] surfTop;
        bool[] outdoor;    // 露天的格子（石橋底下也算）
        readonly List<RectInt> dens = new List<RectInt>(); // 山洞的大廳：放東西用
        readonly List<Vector2Int> summits = new List<Vector2Int>();
        readonly List<Vector2Int> props = new List<Vector2Int>();

        bool Outdoor(int x, int y)
        {
            if (y < 0) return true;
            if (x < 0 || x >= COLS || y >= ROWS) return false;
            return outdoor[y * COLS + x];
        }

        /// <summary>洞穴後面要不要畫岩壁。</summary>
        public bool HasWall(int x, int y) { return y >= SURF || !Outdoor(x, y); }

        enum Land { Mountain, Mesa, Valley, Hills, Spires, Arch, Volcano }

        static Land[] LandBag()
        {
            switch (DiveSite.Current.Id)
            {
                case "icelake": return new[] { Land.Mountain, Land.Hills, Land.Valley, Land.Hills, Land.Mountain, Land.Arch };
                case "temple": return new[] { Land.Mesa, Land.Spires, Land.Arch, Land.Mesa, Land.Mountain, Land.Spires };
                case "lavatube": return new[] { Land.Volcano, Land.Hills, Land.Valley, Land.Volcano, Land.Spires, Land.Mesa };
                case "canyon": return new[] { Land.Valley, Land.Mesa, Land.Arch, Land.Valley, Land.Mesa, Land.Mountain };
                case "core": return new[] { Land.Spires, Land.Valley, Land.Mountain, Land.Spires, Land.Arch, Land.Mesa };
                default: return new[] { Land.Mountain, Land.Mesa, Land.Valley, Land.Arch, Land.Spires, Land.Hills };
            }
        }

        struct Tunnel { public int X0, X1; public bool High; public int Peak, Base; }
        readonly List<Tunnel> tunnels = new List<Tunnel>();
        readonly List<RectInt> arches = new List<RectInt>(), legs = new List<RectInt>();

        /// <summary>決定每一直排的地面高度。</summary>
        void ShapeSurface()
        {
            surfTop = new int[COLS];
            outdoor = new bool[COLS * ROWS];
            var e = new float[COLS]; // 高度（格），正的是山、負的是谷
            tunnels.Clear(); arches.Clear(); legs.Clear(); dens.Clear(); summits.Clear(); props.Clear();
            Side(e, OX + FLAT_R, 1);
            Side(e, OX - FLAT_L, -1);
            // 地圖最邊邊：高聳的岩壁，看得出來走到底了
            for (int i = 0; i < 9; i++)
            {
                float h = 22f - i * 2.3f + Rand();
                e[i] = Mathf.Max(e[i], h); e[COLS - 1 - i] = Mathf.Max(e[COLS - 1 - i], h);
            }
            for (int x = 0; x < COLS; x++) surfTop[x] = Mathf.Clamp(SURF - Mathf.RoundToInt(e[x]), 3, SURF + 13);
            for (int x = 0; x < COLS; x++) for (int y = 0; y < surfTop[x]; y++) outdoor[y * COLS + x] = true;
            foreach (var a in arches)
                for (int x = a.x; x < a.xMax; x++) for (int y = a.y; y < a.yMax; y++) outdoor[y * COLS + x] = true;
        }

        void Side(float[] e, int from, int dir)
        {
            var bag = new List<Land>(LandBag());
            for (int i = bag.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = bag[i]; bag[i] = bag[j]; bag[j] = t; }
            // 第一、二塊一定有一座山，出門不用走太遠就看得到
            int m = bag.FindIndex(l => l == Land.Mountain || l == Land.Volcano);
            if (m > 1) { int k = rng.Next(2); var t = bag[k]; bag[k] = bag[m]; bag[m] = t; }
            int at = from, n = 0, lv = 0; // lv：這一段的地面高低，兩段之間用緩坡接起來
            while (at > 3 && at < COLS - 4 && n < 12)
            {
                var land = bag[n++ % bag.Count];
                int w = Width(land), room = dir > 0 ? COLS - 5 - at : at - 4;
                if (room < 12) break;
                if (w > room) { land = Land.Hills; w = Mathf.Min(room, 18); }
                int x0 = dir > 0 ? at : at - w + 1;
                Build(e, land, x0, w, lv);
                at += dir * w;
                int gap = 4 + rng.Next(4), next = Mathf.Clamp(lv + rng.Next(-2, 4), -2, 5);
                for (int k = 0; k < gap; k++, at += dir)
                    if (at > 0 && at < COLS - 1) e[at] = Mathf.Lerp(lv, next, (k + 1f) / (gap + 1f)) + (Rand() < 0.25f ? 1 : 0);
                lv = next;
            }
        }

        int Width(Land l)
        {
            switch (l)
            {
                case Land.Mountain: return 36 + rng.Next(14);
                case Land.Volcano: return 40 + rng.Next(8);
                case Land.Mesa: return 20 + rng.Next(10);
                case Land.Valley: return 20 + rng.Next(12);
                case Land.Spires: return 18 + rng.Next(6);
                case Land.Arch: return 20 + rng.Next(6);
                default: return 16 + rng.Next(8);
            }
        }

        void Build(float[] e, Land land, int x0, int w, int lv)
        {
            float seed = Rand() * 1000f;
            int x1 = x0 + w - 1, mid = x0 + w / 2;
            switch (land)
            {
                case Land.Mountain:
                case Land.Volcano:
                {
                    bool vol = land == Land.Volcano;
                    float h = (vol ? 21f : 16f) + Rand() * (vol ? 5f : 10f), lean = 0.38f + Rand() * 0.24f, side = 0.2f + Rand() * 0.6f, sh = h * (0.45f + Rand() * 0.2f);
                    float peak = 0; int px = mid;
                    for (int i = 0; i < w; i++)
                    {
                        float u = i / (float)(w - 1);
                        float a = u < lean ? u / lean : (1f - u) / (1f - lean);              // 主峰
                        float b = Mathf.Clamp01(1f - Mathf.Abs(u - side) / 0.22f);           // 旁邊的小山頭
                        float v = Mathf.Max(h * Mathf.Pow(a, 1.15f), sh * b) + (Mathf.PerlinNoise(seed + i * 0.35f, 3.3f) - 0.5f) * 3.2f * Mathf.Min(1f, a * 3f);
                        if (vol && a > 0.82f) v = h * 0.82f - (a - 0.82f) * h * 1.1f;         // 火山口
                        v = Mathf.Max(0, v);
                        e[x0 + i] = v;
                        if (v > peak) { peak = v; px = x0 + i; }
                    }
                    tunnels.Add(new Tunnel { X0 = x0, X1 = x1, High = peak > 14f, Peak = px, Base = lv });
                    summits.Add(new Vector2Int(px, 0));
                    break;
                }
                case Land.Mesa:
                {
                    float h = 8f + rng.Next(6);
                    for (int i = 0; i < w; i++)
                    {
                        int edge = Mathf.Min(i, w - 1 - i);
                        float v = edge == 0 ? h * 0.25f : edge == 1 ? h * 0.5f : edge == 2 ? h * 0.78f : h;  // 一階一階的峭壁
                        e[x0 + i] = v + (edge > 3 && Mathf.PerlinNoise(seed + i * 0.3f, 8f) > 0.62f ? 1f : 0f);
                    }
                    tunnels.Add(new Tunnel { X0 = x0, X1 = x1, High = false, Peak = mid, Base = lv });
                    if (rng.Next(2) == 0) summits.Add(new Vector2Int(x0 + 5 + rng.Next(w - 10), 0));
                    break;
                }
                case Land.Valley:
                {
                    float h = DiveSite.Current.Id == "canyon" ? 10f + rng.Next(3) : 6f + rng.Next(5);
                    for (int i = 0; i < w; i++)
                    {
                        int edge = Mathf.Min(i, w - 1 - i);
                        float v = Mathf.Min(h, 1f + (edge / 2) * 2f); // 兩格寬、兩格高的階梯，跳得上來
                        e[x0 + i] = -v - (v >= h && Mathf.PerlinNoise(seed + i * 0.4f, 5f) > 0.6f ? 1f : 0f);
                    }
                    props.Add(new Vector2Int(mid + rng.Next(-3, 4), 2));
                    break;
                }
                case Land.Spires:
                    for (int x = x0 + 1; x + 3 < x1;)
                    {
                        // 石柱兩邊矮、中間高，像階梯，用跳的就翻得過去
                        int pw = 3 + rng.Next(2); float h = 4f + rng.Next(3);
                        for (int k = 0; k < pw && x + k <= x1; k++) e[x + k] = k == 0 || k == pw - 1 ? Mathf.Max(1f, h - 3f) : h;
                        x += pw + 3 + rng.Next(3);
                    }
                    break;
                case Land.Arch:
                {
                    int h = 7 + rng.Next(3), hole = h - 2 - rng.Next(2);
                    for (int i = 0; i < w; i++)
                    {
                        int edge = Mathf.Min(i, w - 1 - i);
                        e[x0 + i] = edge == 0 ? h * 0.35f : edge == 1 ? h * 0.7f : h + (Mathf.PerlinNoise(seed + i * 0.3f, 2f) > 0.6f ? 1f : 0f);
                    }
                    // 橋洞：上面兩個角缺一塊，看起來是圓的
                    arches.Add(new RectInt(x0 + 5, SURF - lv - hole + 1, w - 10, hole - 1));
                    arches.Add(new RectInt(x0 + 7, SURF - lv - hole, w - 14, 1));
                    legs.Add(new RectInt(x0 - 1, SURF - lv - 3, w + 2, 3)); // 兩隻橋腳底下也走得過去
                    props.Add(new Vector2Int(mid, 100 + SURF - lv));
                    break;
                }
                default:
                    for (int i = 0; i < w; i++)
                    {
                        float env = Mathf.Sin(Mathf.PI * i / (w - 1f));
                        e[x0 + i] = env * (1.5f + 3.2f * Mathf.PerlinNoise(seed + i * 0.22f, 1f));
                    }
                    props.Add(new Vector2Int(mid + rng.Next(-4, 5), 0));
                    break;
            }
            for (int x = x0; x <= x1; x++) e[x] += lv;
        }

        // ---------------------------------------------------------------- 挖山洞
        void Dig(int x, int y)
        {
            if (x < 1 || x >= COLS - 1 || y < 2 || y >= ROWS - 1) return;
            if (x >= AIRLOCK_LEFT - 2 && x <= AIRLOCK_RIGHT + 2) return;
            grid[y * COLS + x] = EMPTY;
        }

        /// <summary>
        /// 山洞：從山腳這一邊穿到另一邊，中間一個大廳；高的山裡還有一條往上爬的路，通到半山腰的洞口；
        /// 大廳底下常常有豎井通到地底。
        /// </summary>
        void CarveMountains()
        {
            foreach (var t in tunnels)
            {
                int G = SURF - t.Base; // 這座山腳下的地面
                float ph = Rand() * 6.28f;
                int cx = (t.X0 + t.X1) / 2 + rng.Next(-3, 4);
                for (int x = t.X0 - 1; x <= t.X1 + 1; x++)
                {
                    // 洞口貼著地面，裡面高高低低
                    float inside = Mathf.Clamp01(Mathf.Min(x - t.X0, t.X1 - x) / 6f);
                    int floor = G - 1 + Mathf.RoundToInt(Mathf.Sin(ph + x * 0.4f) * 1.6f * inside);
                    int tall = Mathf.PerlinNoise(x * 0.3f, ph) > 0.6f ? 4 : 3;
                    for (int k = 0; k < tall; k++) Dig(x, floor - k);
                }
                int roof = G - surfTop[cx], rx = Mathf.Clamp((t.X1 - t.X0) / 7, 3, 6), ry = roof > 13 ? 3 : 2;
                for (int x = cx - rx; x <= cx + rx; x++)
                    for (int y = G - 1 - ry * 2; y <= G; y++)
                    {
                        float ex = (x - cx) / (float)rx, ey = (y - (G - ry)) / (float)ry;
                        if (ex * ex + ey * ey <= 1.05f && y > surfTop[x] + 2) Dig(x, y);
                    }
                dens.Add(new RectInt(cx - rx, G - ry * 2, rx * 2 + 1, ry * 2 + 2));
                if (rng.Next(3) > 0) // 通往地底的豎井
                {
                    int sx = cx + rng.Next(-2, 2);
                    for (int y = G - 1; y < SURF + 9; y++) { Dig(sx, y); Dig(sx + 1, y); }
                }
                if (!t.High) continue;
                // 半山腰的洞口
                int dir = rng.Next(2) == 0 ? 1 : -1, row = G - Mathf.RoundToInt((G - surfTop[t.Peak]) * 0.58f), hx = t.Peak;
                while (hx > t.X0 && hx < t.X1 && surfTop[hx] < row) hx += dir; // 從山頂往外找到這個高度的山坡
                int deep = Mathf.Clamp(Mathf.Abs(hx - t.Peak), 5, 10);
                for (int k = -1; k < deep; k++) for (int y = row - 2; y <= row; y++) Dig(hx - dir * k, y);
                int ex0 = hx - dir * (deep - 1);
                dens.Add(new RectInt(Mathf.Min(ex0, ex0 + dir * 4), row - 2, 5, 4));
                // 大廳到半山腰：彎彎曲曲往上的坑道
                float wx = cx, wy = G - ry * 2, tx = ex0;
                for (int i = 0; i < 60 && (Mathf.Abs(wx - tx) > 1f || wy > row); i++)
                {
                    if (rng.Next(2) == 0 || wy <= row) wx += Mathf.Clamp(tx - wx, -1f, 1f); else wx += rng.Next(-1, 2) * 0.8f;
                    if (wy > row) wy -= 0.7f;
                    int ix = Mathf.RoundToInt(wx), iy = Mathf.RoundToInt(wy);
                    for (int dx = 0; dx < 2; dx++) for (int dy = 0; dy < 3; dy++) if (iy - dy > surfTop[Mathf.Clamp(ix + dx, 0, COLS - 1)] + 1) Dig(ix + dx, iy - dy);
                }
            }
            foreach (var r in legs) for (int x = r.x; x < r.xMax; x++) for (int y = r.y; y < r.yMax; y++) Dig(x, y);
            // 山谷底下也開一個洞，斜斜通到地底
            foreach (var p in props)
            {
                if (p.y != 2) continue;
                int x = p.x, y0 = surfTop[p.x], d = rng.Next(2) == 0 ? 1 : -1;
                for (int k = 0; k < 5; k++) { Dig(x, y0 + k); Dig(x + 1, y0 + k); } // 先往下，才不會把谷壁的階梯挖掉
                for (int k = 0; k < 14; k++) { int y = y0 + 4 + k / 2; for (int h = 0; h < 2; h++) if (y - h > surfTop[Mathf.Clamp(x, 0, COLS - 1)] + 2) Dig(x, y - h); x += d; }
            }
        }

        int warpAt = -1;
        /// <summary>除錯：輪流跳到每一座山洞的大廳、山頂、山谷。</summary>
        public void DebugWarpLand()
        {
            var at = new List<Vector2Int>();
            foreach (var s in summits) at.Add(new Vector2Int(s.x, surfTop[s.x] - 1));
            foreach (var r in dens) { int x = r.x + r.width / 2, y = FloorAt(x, r.y, r.height + 2); if (y > 0) at.Add(new Vector2Int(x, y)); }
            foreach (var p in props) if (p.y == 2 || p.y >= 100) at.Add(new Vector2Int(p.x - 3, (p.y == 2 ? surfTop[p.x - 3] : p.y - 100) - 1));
            if (at.Count == 0) return;
            warpAt = (warpAt + 1) % at.Count;
            pPos = new Vector2(at[warpAt].x + 0.2f, at[warpAt].y + 1 - P_SIZE.y - 0.01f);
            pVel = Vector2.zero;
            oxygen = MaxOxy;
            leftBase = true;
            SnapCamera();
        }

        int FloorAt(int x, int y, int max)
        {
            for (int k = 0; k <= max; k++) if (Cell(x, y + k) == EMPTY && Solid(x, y + k + 1)) return y + k;
            return -1;
        }

        /// <summary>山洞、山頂、山谷裡的東西：水晶、香菇、發光微生物、補給箱、生物。</summary>
        void FillSurface()
        {
            foreach (var r in dens)
            {
                bool big = r.width > 6, crate = big ? rng.Next(3) > 0 : true;
                for (int x = r.x; x < r.xMax; x++)
                {
                    if (x < 1 || x >= COLS - 1) continue;
                    int y = FloorAt(x, r.y, r.height + 2);
                    if (y < 0 || Outdoor(x, y)) continue;
                    float q = Rand();
                    if (crate && Mathf.Abs(x - (r.x + r.width / 2)) <= 1) { AddCrate(x, y); crate = false; }
                    else if (q < 0.14f) AddPickup(x, y, "fungus");
                    else if (q < 0.20f) AddPickup(x, y, "microbe");
                    else if (q < 0.34f) AddDecor(x, y, x, y + 1, "deco_crystal", 0.9f, false, true);
                    else if (q < 0.41f && (GameState.Day > 1 || big))
                    {
                        var sp = PickSpecies(LayerAt(0));
                        if (CanPlace(sp, x, y)) crawlers.Add(MakeCreature(sp, x, y));
                    }
                }
            }
            for (int i = 0; i < summits.Count; i++)
            {
                int x = Mathf.Clamp(summits[i].x, 2, COLS - 3), y = surfTop[x] - 1;
                AddDecor(x, y, x, y + 1, "s_flag", 1.1f, false, false);
                int cx = !Solid(x + 1, surfTop[x + 1] - 1) && Mathf.Abs(surfTop[x + 1] - surfTop[x]) < 3 ? x + 1 : x - 1;
                AddCrate(cx, surfTop[cx] - 1);
            }
            foreach (var p in props)
            {
                int x = Mathf.Clamp(p.x, 2, COLS - 3), y = p.y >= 100 ? p.y - 101 : surfTop[x] - 1;
                if (Solid(x, y) || !Solid(x, y + 1)) continue;
                string[] art = { "s_probe", "s_rover", "s_rock_a" };
                AddDecor(x, y, x, y + 1, art[rng.Next(art.Length)], 1.9f, false, false);
            }
            // 石頭散在地上
            for (int x = 3; x < COLS - 3; x++)
            {
                if (x > OX - 4 && x < OX + 17) continue;
                int y = surfTop[x] - 1;
                if (surfTop[x + 1] != surfTop[x] || Solid(x, y) || !Solid(x, y + 1) || Rand() > 0.10f) continue;
                AddDecor(x, y, x, y + 1, rng.Next(2) == 0 ? "s_rock_a" : "s_rock_b", 0.8f + Rand() * 0.6f, false, false);
            }
        }

        /// <summary>地表的一格是什麼：山頂有雪、地面下混著石頭和一點礦。</summary>
        byte SurfaceCell(int x, int y)
        {
            int below = y - surfTop[x], high = SURF - y;
            bool ice = DiveSite.Current.Id == "icelake";
            bool hot = DiveSite.Current.Id == "lavatube"; // v0.83：火山區太熱，山頂不積雪
            if (below <= (ice ? 1 : 0) && (ice || high >= 14 + Hash(x, 7) % 3) && !hot) return SNOW;
            if (!ice && !hot && below == 1 && high >= 17) return SNOW;
            float r = Rand() / (DailyEvents.OreMult * 0.8f);
            if (below > 2 && r < 0.025f) return COPPER;
            if (below > 2 && r < 0.085f) return ORE;
            if (below > 2 && r < 0.11f) return ICE;
            return Rand() < 0.3f ? ROCK : SOIL;
        }

        /// <summary>左上角：離氣閘多遠、往哪邊。</summary>
        string WayHome()
        {
            float dx = OX + 5f - (pPos.x + P_SIZE.x / 2);
            int m = Mathf.RoundToInt(Mathf.Abs(dx)) * METERS_PER_TILE;
            return m < 12 ? "" : "氣閘：" + (dx < 0 ? "← " : "→ ") + Ui.C(m + "") + " 公尺";
        }
    }
}
