using System.Collections.Generic;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.64 第 1～4 章的地層 Boss：沙蟲幼體（鑽地突襲）、冰甲蟹（正面冰甲）、孢子母巢（召喚孢子蟲）、熔岩蠕龍（火球＋潛岩漿）。
    /// 只在赤岩地底出現；接到那一章的 Boss 任務後才會生出來，打倒一次就不再出現。
    /// </summary>
    public partial class DivePhase
    {
        /// <summary>火球之類的 Boss 子彈。</summary>
        class Shot
        {
            public Vector2 Pos, Vel;
            public float Life, Damage;
            public SpriteQuad Sq;
            public Light Light;
        }
        readonly List<Shot> shots = new List<Shot>();
        /// <summary>在生物迴圈裡要新增的小怪先排隊，迴圈外才加進去。</summary>
        readonly List<Crawler> pendingSpawn = new List<Crawler>();

        // ---------------------------------------------------------------- 生成
        void SpawnLayerBosses()
        {
            if (!DiveSite.Main) return;
            foreach (var sp in Bestiary.All)
            {
                if (!sp.Boss || sp.Quest == null) continue;
                if (Story.Stat("boss_" + sp.Id) > 0) continue; // 打倒過了
                int qi = System.Array.FindIndex(StoryData.Quests, q => q.Id == sp.Quest);
                if (qi < 0) continue;
                bool reached = Story.AllDone || Story.Index > qi || (Story.Index == qi && Story.State > 0);
                if (!reached) continue;
                PlaceLayerBoss(sp);
            }
        }

        void PlaceLayerBoss(Species sp)
        {
            int L = sp.LayerMin;
            int top = LAYERS[L].Top, bottom = L + 1 < LAYERS.Length ? LAYERS[L + 1].Top : (ROWS - SURF - 2) * METERS_PER_TILE;
            int y0 = SURF + (top + (bottom - top) / 2) / METERS_PER_TILE;
            int y1 = SURF + (bottom - 6) / METERS_PER_TILE;
            var size = new Vector2(1.6f, 1.05f);
            for (int k = 0; k < 5000; k++)
            {
                int x = rng.Next(4, COLS - 6), y = rng.Next(y0, Mathf.Max(y0 + 1, y1));
                if (Cell(x, y) == EMPTY && Cell(x + 1, y) == EMPTY && Cell(x, y - 1) == EMPTY && Cell(x + 1, y - 1) == EMPTY && Solid(x, y + 1) && Solid(x + 1, y + 1))
                {
                    Arena(x, y); // v0.81
                    AddLayerBoss(sp, x, y, size);
                    return;
                }
            }
            // 找不到洞穴就自己挖一間小石室
            int cx = rng.Next(6, COLS - 10), cy = rng.Next(y0, Mathf.Max(y0 + 1, y1));
            for (int x = cx - 2; x <= cx + 3; x++)
                for (int y = cy - 2; y <= cy; y++)
                    if (grid[y * COLS + x] != BEDROCK) { grid[y * COLS + x] = EMPTY; RemoveDecor(x, y); }
            for (int x = cx - 2; x <= cx + 3; x++) if (grid[(cy + 1) * COLS + x] == EMPTY) grid[(cy + 1) * COLS + x] = Ore(L);
            Arena(cx, cy);
            AddLayerBoss(sp, cx, cy, size);
        }

        /// <summary>v0.81：Boss 的房間挖大一點、地板補平、兩邊擺發光的水晶，才有地方閃、也看得清楚。</summary>
        void Arena(int cx, int cy)
        {
            int x0 = Mathf.Max(2, cx - 6), x1 = Mathf.Min(COLS - 3, cx + 7), y0 = Mathf.Max(SURF + 3, cy - 3);
            for (int x = x0; x <= x1; x++)
            {
                for (int y = y0; y <= cy; y++)
                {
                    if ((x == x0 || x == x1) && y == y0) continue; // 角落留圓一點
                    if (Cell(x, y) == BEDROCK || Cell(x, y) == EMPTY) continue;
                    grid[y * COLS + x] = EMPTY;
                    RemoveDecor(x, y);
                }
                if (cy + 1 < ROWS && Cell(x, cy + 1) == EMPTY) grid[(cy + 1) * COLS + x] = Ore(LayerAt((cy + 1 - SURF) * METERS_PER_TILE));
            }
            foreach (int x in new[] { x0, x1, (x0 + x1) / 2 })
            {
                bool roof = x != x0 && x != x1;
                AddDecor(x, roof ? y0 : cy, x, roof ? y0 - 1 : cy + 1, "deco_crystal", 0.9f, roof, true);
                glowSources[glowSources.Count - 1].Power = 0.95f;
            }
        }

        /// <summary>補一格實心土（挖石室時當地板用）。</summary>
        static byte Ore(int L) { return L == 0 ? SOIL : ROCK; }

        void AddLayerBoss(Species sp, int x, int y, Vector2 size)
        {
            var g = new Crawler { Pos = new Vector2(x + 0.1f, y + 1 - size.y - 0.01f), Dir = 1, Size = size, Boss = true, Hp = sp.Hp, MaxHp = sp.Hp, Damage = sp.Damage, Sp = sp, AiT = 3f };
            g.Home = g.Pos + size / 2;
            g.Sq = Art.SpriteQuad(sp.Sprite + "_a", world);
            crawlers.Add(g);
        }

        void FlushPendingSpawns()
        {
            if (pendingSpawn.Count == 0) return;
            crawlers.AddRange(pendingSpawn);
            pendingSpawn.Clear();
        }

        // ---------------------------------------------------------------- 行為
        void WalkBoss(Crawler c, float speed, float dt)
        {
            bool floor, wall;
            c.Vel.x = c.Dir * speed;
            c.Vel.y = Mathf.Min(c.Vel.y + GRAVITY * dt, MAX_FALL);
            MoveBox(ref c.Pos, c.Size, ref c.Vel, dt, out floor, out wall);
            if (wall && speed > 0)
            {
                c.Dir = -c.Dir;
                if (c.AiState == 1 && BossSp(c).BossAi == "shield") { c.AiState = 2; c.AiT = 2.4f; }
                else if (c.AiState == 2 && BossSp(c).BossAi == null) Expose(c); // v0.81：撞牆就露出破綻
            }
        }

        void BossMove(Crawler c, float dt, float dist, float dx, int toward)
        {
            var sp = BossSp(c);
            var now = c.Sp ?? sp; // 換階段後的加速版
            c.AiT -= dt;
            switch (sp.BossAi)
            {
                case "burrow": BurrowAi(c, now, dt, dist, toward, false); break;
                case "lava": BurrowAi(c, now, dt, dist, toward, true); break;
                case "shield": ShieldAi(c, now, dt, dist, toward); break;
                case "summon": SummonAi(c, now, dt, dist, toward); break;
                default: WalkBoss(c, now.Speed, dt); break;
            }
        }

        /// <summary>沙蟲：地面追人 → 鑽進土裡 → 地面震動預告 → 從人腳下冒出來。蠕龍：同樣，但會噴火球、冒出來的地方離人遠一點。</summary>
        void BurrowAi(Crawler c, Species sp, float dt, float dist, int toward, bool lava)
        {
            switch (c.AiState)
            {
                case 0: // 地面
                {
                    if (c.Phase > 0) { c.Phase -= dt; WalkBoss(c, 0f, dt); break; } // 剛冒出來，頭暈一下（打牠的好機會）
                    if (dist < 9f) c.Dir = toward;
                    WalkBoss(c, dist < 9f ? sp.Speed * 1.3f : sp.Speed * 0.6f, dt);
                    if (lava)
                    {
                        c.ShotT -= dt;
                        if (c.ShotT <= 0 && dist < 10f) { c.ShotT = 2.6f - 0.6f * c.Stage; SpitFire(c); }
                    }
                    if (c.AiT <= 0 && dist < 12f)
                    {
                        c.AiState = 1;
                        c.AiT = lava ? 1.4f : 1.8f;
                        c.Burrowed = true;
                        var cc = c.Pos + c.Size / 2;
                        Juice.Debris(world, new Vector3(cc.x, -cc.y, ZC - 0.2f), lava ? GameState.Hex("#ff8a3a") : GameState.Hex("#c07040"), 12, 0.14f, 4f);
                        Sfx.Play("dig", 1f, 0.6f);
                        Float(c.Pos, lava ? "潛進岩漿了！" : "鑽進土裡了！", Ui.Yellow);
                    }
                    break;
                }
                case 1: // 地底
                    if (c.AiT <= 0)
                    {
                        Vector2 spot;
                        if (FindEmergeSpot(c, lava ? 4 : 0, out spot))
                        {
                            c.Target = spot;
                            c.AiState = 2;
                            c.AiT = 0.9f;
                            Float(spot + new Vector2(0.4f, 0.2f), "地面在震動……", GameState.Hex("#ff6a5a"));
                            shake = Mathf.Max(shake, 0.35f);
                        }
                        else { c.AiState = 0; c.AiT = 3f; c.Burrowed = false; }
                    }
                    break;
                case 2: // 預告後冒出來
                    if (c.AiT <= 0)
                    {
                        c.Pos = c.Target;
                        c.Vel = new Vector2(0, -9f);
                        c.Burrowed = false;
                        c.AiState = 0;
                        c.AiT = (lava ? 6f : 4.5f) - c.Stage;
                        c.Phase = lava ? 1.4f : 1.9f;
                        var cc = c.Pos + c.Size / 2;
                        Juice.Debris(world, new Vector3(cc.x, -cc.y, ZC - 0.2f), lava ? GameState.Hex("#ff8a3a") : GameState.Hex("#c07040"), 16, 0.16f, 5f);
                        Sfx.Play("angry", 1f, 0.7f);
                        shake = Mathf.Max(shake, 0.5f);
                        Float(c.Pos + new Vector2(0, -0.6f), "頭暈了！快打！", Ui.Yellow);
                        if (lava) for (int i = -1; i <= 1; i++) SpitFire(c, new Vector2(i * 3f, -7f));
                    }
                    break;
            }
        }

        /// <summary>找一個能冒出來的地方：人腳下（沙蟲）或離人幾格遠（蠕龍）。</summary>
        bool FindEmergeSpot(Crawler c, int away, out Vector2 spot)
        {
            spot = c.Pos;
            int py = Mathf.FloorToInt(pPos.y + P_SIZE.y - 0.01f);
            int px = Mathf.FloorToInt(pPos.x + P_SIZE.x / 2);
            int[] offs = away == 0 ? new[] { 0, -1, 1, -2, 2 } : new[] { away, -away, away + 1, -away - 1, away - 1, -away + 1 };
            for (int dy = 0; dy <= 2; dy++)
                foreach (int o in offs)
                {
                    int x = px + o - 1, y = py + dy;
                    if (x < 2 || x >= COLS - 3 || y <= SURF || y >= ROWS - 2) continue;
                    if (Cell(x, y) == EMPTY && Cell(x + 1, y) == EMPTY && Cell(x, y - 1) == EMPTY && Cell(x + 1, y - 1) == EMPTY && (Solid(x, y + 1) || Solid(x + 1, y + 1)))
                    {
                        spot = new Vector2(x + 0.1f, y + 1 - c.Size.y - 0.01f);
                        return true;
                    }
                }
            return false;
        }

        /// <summary>冰甲蟹：守著（正面冰甲）→ 衝撞 → 累了停下來喘氣（這時被打很痛）。</summary>
        void ShieldAi(Crawler c, Species sp, float dt, float dist, int toward)
        {
            switch (c.AiState)
            {
                case 0: // 防守：面向人慢慢靠近
                    c.Dir = toward;
                    WalkBoss(c, dist < 3f ? 0f : sp.Speed * 0.4f, dt);
                    if (c.AiT <= 0 && dist < 10f)
                    {
                        c.AiState = 1;
                        c.AiT = 1.6f;
                        Float(c.Pos, "衝過來了！", Ui.Yellow);
                        Sfx.Play("angry", 0.9f, 0.8f);
                    }
                    break;
                case 1: // 衝撞（方向固定）
                    WalkBoss(c, sp.Speed * 3.4f, dt);
                    if (c.AiT <= 0) { c.AiState = 2; c.AiT = 2.4f; }
                    break;
                case 2: // 喘氣
                    WalkBoss(c, 0f, dt);
                    if (c.Phase <= 0) { Float(c.Pos, "喘氣中……背後沒有冰甲！", GameState.Hex("#9fe6ff")); c.Phase = 1; }
                    if (c.AiT <= 0) { c.AiState = 0; c.AiT = 3f - 0.8f * c.Stage; c.Phase = 0; }
                    break;
            }
        }

        /// <summary>孢子母巢：不會動，一直孵出孢子蟲；血越少孵越快。</summary>
        void SummonAi(Crawler c, Species sp, float dt, float dist, int toward)
        {
            c.Dir = toward;
            WalkBoss(c, 0f, dt);
            if (c.AiT > 0 || dist > 12f) return;
            float hp = Mathf.Clamp01(c.Hp / Mathf.Max(1f, c.MaxHp));
            c.AiT = 2.5f + 2.5f * hp;
            var minion = Bestiary.Get(BossSp(c).Minion) ?? Bestiary.Get("sporebug");
            int near = 0;
            foreach (var o in crawlers) if (!o.Boss && o.Sp == minion && Vector2.Distance(o.Pos, c.Pos) < 10f) near++;
            if (near + pendingSpawn.Count >= 4) return;
            int cx = Mathf.FloorToInt(c.Pos.x + c.Size.x / 2), cy = Mathf.FloorToInt(c.Pos.y + c.Size.y - 0.01f);
            for (int tries = 0; tries < 24; tries++)
            {
                int r = 2 + tries / 4;
                int x = cx + (UnityEngine.Random.value < 0.5f ? -r : r), y = cy + UnityEngine.Random.Range(-2, 3);
                if (x < 1 || x >= COLS - 1 || y <= SURF || y >= ROWS - 1 || !CanPlace(minion, x, y)) continue;
                pendingSpawn.Add(MakeCreature(minion, x, y));
                Float(c.Pos, "噴出孢子蟲！", GameState.Hex("#8fd06a"));
                Juice.Debris(world, new Vector3(x + 0.5f, -(y + 0.5f), ZC - 0.2f), GameState.Hex("#8fd06a"), 8, 0.1f, 3f);
                Sfx.Play("angry", 0.6f, 1.4f);
                break;
            }
        }

        /// <summary>雷射打到 Boss 的傷害倍率（v0.81）：平常 35%，露出破綻 200%；冰甲蟹正面只吃 15%；母巢身邊有小蟲護著時 35%。</summary>
        float BossDamageMul(Crawler c, Vector2 laserFrom)
        {
            var sp = BossSp(c);
            if (sp.BossAi != "shield")
            {
                if (sp.BossAi == "summon") return Exposed(c) ? 1.2f : TOUGH;
                if (Exposed(c)) return WEAK;
                c.ShotT2 -= Time.deltaTime;
                if (c.ShotT2 <= 0) { c.ShotT2 = 2.5f; Float(c.Pos, "皮好厚！等牠露出破綻", GameState.Hex("#c8d4ff")); }
                return TOUGH;
            }
            if (c.AiState == 2) return WEAK;
            float side = Mathf.Sign(laserFrom.x - (c.Pos.x + c.Size.x / 2));
            if (c.AiState == 0 && side == c.Dir)
            {
                c.ShotT -= Time.deltaTime;
                if (c.ShotT <= 0) { c.ShotT = 1.2f; Float(c.Pos, "冰甲擋住了！", GameState.Hex("#9fe6ff")); }
                return 0.15f;
            }
            return 0.6f;
        }

        // ---------------------------------------------------------------- 火球
        void SpitFire(Crawler c, Vector2? vel = null)
        {
            var from = c.Pos + new Vector2(c.Size.x / 2 + c.Dir * 0.7f, 0.3f);
            var to = pPos + P_SIZE / 2;
            var v = vel ?? (to - from).normalized * 7f;
            var s = new Shot { Pos = from, Vel = v, Life = 3f, Damage = 8f + 2f * c.Stage };
            s.Sq = Art.SpriteQuad("shot_fire", world, false);
            s.Sq.SetMaterial(Art.Glow("shot_fire", Color.white, 2f));
            float k = 0.55f / Mathf.Max(0.01f, s.Sq.Width);
            s.Sq.transform.localScale = new Vector3(k, k, 1);
            s.Light = Art.PointLight(world, new Vector3(from.x, -from.y, ZC - 0.3f), GameState.Hex("#ff8a3a"), 2.5f, 1.6f);
            shots.Add(s);
            Sfx.Play("hit", 0.6f, 0.6f);
        }

        void UpdateShots(float dt)
        {
            var pr = new Rect(pPos + new Vector2(0.1f, 0.1f), P_SIZE - new Vector2(0.2f, 0.2f));
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                // 噴出來的火球有一點重力，往上噴的會落下來
                if (s.Vel.y < 0 || Mathf.Abs(s.Vel.x) < 4f) s.Vel.y += 9f * dt;
                s.Pos += s.Vel * dt;
                s.Life -= dt;
                bool hit = false;
                if (invuln <= 0 && pr.Contains(s.Pos))
                {
                    float dmg = s.Damage * (1f - Mathf.Clamp01((GameState.SuitRating - 100) / 300f));
                    oxygen -= dmg;
                    invuln = 0.8f;
                    Sfx.Play("hurt");
                    Float(pPos, "-" + Mathf.CeilToInt(dmg) + " 氧氣", GameState.Hex("#ff6a5a"));
                    ShowMsg("被火球燙到了！跳起來躲開。", 2f);
                    hit = true;
                }
                int cx = Mathf.FloorToInt(s.Pos.x), cy = Mathf.FloorToInt(s.Pos.y);
                if (hit || s.Life <= 0 || cy < 0 || cx < 0 || cx >= COLS || cy >= ROWS || Solid(cx, cy))
                {
                    Juice.Debris(world, new Vector3(s.Pos.x, -s.Pos.y, ZC - 0.2f), GameState.Hex("#ff8a3a"), 6, 0.08f, 2.5f);
                    Destroy(s.Sq.gameObject);
                    if (s.Light != null) Destroy(s.Light.gameObject);
                    shots.RemoveAt(i);
                    continue;
                }
                s.Sq.transform.localPosition = new Vector3(s.Pos.x, -s.Pos.y - 0.27f, ZC - 0.15f);
                if (s.Light != null) s.Light.transform.localPosition = new Vector3(s.Pos.x, -s.Pos.y, ZC - 0.3f);
            }
        }

        // ---------------------------------------------------------------- 除錯
        static int warpCycle;
        /// <summary>除錯傳送：每按一次換下一隻 Boss。</summary>
        Crawler NextBossForWarp()
        {
            var bosses = crawlers.FindAll(c => c.Boss);
            if (bosses.Count == 0) return null;
            warpCycle = (warpCycle + 1) % bosses.Count;
            return bosses[warpCycle];
        }

        /// <summary>離玩家最近的 Boss（Boss 血條用）。</summary>
        Crawler NearestBoss()
        {
            Crawler best = null;
            float bd = float.MaxValue;
            foreach (var c in crawlers)
            {
                if (!c.Boss) continue;
                float d = Vector2.Distance(c.Pos, pPos);
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }
    }
}
