using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.81 戰鬥重做：
    /// - 閃避（左 Shift）：往前衝一小段，途中不會受傷。
    /// - 會咬人的地面生物：先蹲低蓄力（頭上「！」）→ 撲過來 → 撲空會喘一下。蓄力時用雷射打牠會打斷，喘氣時傷害 ×2。
    /// - Boss：平常皮很厚（傷害 ×0.35），露出破綻的時候傷害 ×2。站著不動一直按雷射打不贏。
    /// </summary>
    public partial class DivePhase
    {
        const float DODGE_TIME = 0.24f, DODGE_SPEED = 14.5f, DODGE_CD = 0.85f, DODGE_AIR = 1.5f;
        float dodgeT, dodgeCd, dodgeDir, ghostT, farT;
        const float TOUGH = 0.35f, WEAK = 2f;

        /// <summary>閃避中：這段時間不受傷。</summary>
        bool Dodging { get { return dodgeT > 0; } }

        /// <summary>按下閃避就衝出去。回傳 true＝這一幀的水平速度由閃避決定。</summary>
        bool UpdateDodge(float dir, float dt)
        {
            dodgeCd -= dt;
            if (dodgeT <= 0 && dodgeCd <= 0 && Keys.DodgePressed && !Heavy && !InAirlock())
            {
                dodgeDir = dir != 0 ? Mathf.Sign(dir) : facing;
                dodgeT = DODGE_TIME;
                dodgeCd = DODGE_CD;
                invuln = Mathf.Max(invuln, DODGE_TIME + 0.12f);
                oxygen = Mathf.Max(1f, oxygen - DODGE_AIR);
                Sfx.Play("jump", 0.7f, 1.5f);
                GameState.Flags["tut_dodge"] = 1;
            }
            if (dodgeT <= 0) return false;
            dodgeT -= dt;
            pVel.x = dodgeDir * DODGE_SPEED;
            pVel.y = Mathf.Min(pVel.y, 0.5f);
            ghostT -= dt;
            if (ghostT <= 0)
            {
                ghostT = 0.045f;
                var g = Art.SpriteQuad("astro_walk1", world, false);
                g.Set("astro_walk1", dodgeDir < 0);
                g.SetMaterial(Art.Glow("astro_walk1", GameState.Hex("#59d8f0"), 0.9f));
                g.transform.localPosition = new Vector3(pPos.x + P_SIZE.x / 2, -(pPos.y + P_SIZE.y), ZC + 0.05f);
                Destroy(g.gameObject, 0.14f);
            }
            if (dodgeT <= 0) pVel.x = dodgeDir * MOVE_SPEED * 0.8f;
            return true;
        }

        /// <summary>走路撞到一格高的土堆：自動小跳一下上去，不用每次都按跳。</summary>
        void AutoStep(float dir, bool wall)
        {
            if (!wall || !pFloor || dir == 0 || Dodging) return;
            var up = new Vector2(pPos.x, pPos.y - 1.02f);
            var over = new Vector2(pPos.x + Mathf.Sign(dir) * 0.25f, pPos.y - 1.02f);
            if (BoxHits(up, P_SIZE) || BoxHits(over, P_SIZE)) return;
            pVel.y = -6.5f;
        }

        /// <summary>站在一格高的地道裡：身體壓低一點，頭才不會穿過天花板。</summary>
        float Crouch()
        {
            return !Demo && !inWater && BoxHits(new Vector2(pPos.x, pPos.y - 0.2f), P_SIZE) ? 0.8f : 1f;
        }

        /// <summary>雷射打不到那麼遠：提醒一下，不要讓人一直按著不知道為什麼。</summary>
        void TooFar(Vector2 target, bool hit, float dt)
        {
            if (hit || Outdoor(Mathf.FloorToInt(target.x), Mathf.FloorToInt(target.y))) { farT = 0; return; }
            float d = Vector2.Distance(target, pPos + P_SIZE / 2);
            farT = d > LASER_RANGE + 0.6f ? farT + dt : 0;
            if (farT < 0.45f) return;
            farT = -4f;
            Float(laserEnd, "太遠了，靠近一點", Ui.Yellow);
        }

        // ---------------------------------------------------------------- 地面生物
        const float WIND = 0.5f, LUNGE = 0.42f, TIRED = 1.1f;

        /// <summary>蓄力 → 撲 → 喘。回傳 true＝這一幀由這裡控制移動。</summary>
        bool Attack(Crawler c, Species sp, float dx, float dy, int toward, float dt, out float speed)
        {
            speed = 0;
            c.AiT -= dt;
            switch (c.AiState)
            {
                case 0:
                    if (Mathf.Abs(dx) > 2.8f || Mathf.Abs(dy) > 1.3f || c.AiT > 0 || c.Damage <= 0) return false;
                    c.AiState = 1; c.AiT = WIND; c.Dir = toward; c.ShotT = 0;
                    Float(c.Pos + Vector2.up * 0.2f, "！", GameState.Hex("#ff6a5a"));
                    Sfx.Play("angry", 0.5f, 1.5f);
                    return true;
                case 1: // 蓄力：抖一下，被雷射打到會中斷
                    if (c.Hurt > 0) c.ShotT += dt;
                    if (c.ShotT > 0.16f)
                    {
                        c.AiState = 3; c.AiT = TIRED;
                        Float(c.Pos, "打斷了！", Ui.Yellow);
                        Sfx.Play("ding", 0.6f, 1.4f);
                        return true;
                    }
                    if (c.AiT <= 0) { c.AiState = 2; c.AiT = LUNGE; c.Vel.y = -4.2f; }
                    return true;
                case 2:
                    speed = Mathf.Max(5.5f, sp.Speed * 4.5f);
                    if (c.AiT <= 0) { c.AiState = 3; c.AiT = TIRED; }
                    return true;
                default: // 喘氣
                    if (c.AiT <= 0) { c.AiState = 0; c.AiT = 0.9f + Rand() * 0.8f; }
                    return true;
            }
        }

        bool Winding(Crawler c) { return !c.Boss && c.AiState == 1; }
        bool Open(Crawler c) { return !c.Boss && c.AiState == 3; }

        // ---------------------------------------------------------------- Boss
        /// <summary>沒有專屬行為的 Boss（守護巨獸、機兵、影子、會飛的）：逼近 → 蓄力 → 衝撞 → 喘氣。</summary>
        void ChargeAi(Crawler c, Species sp, float dt, float dist, int toward, Vector2 to)
        {
            bool fly = sp.Move == Move.Fly;
            switch (c.AiState)
            {
                case 0:
                    c.Dir = toward;
                    if (fly) FlyBoss(c, dist < 3.5f ? Vector2.zero : to.normalized * sp.Speed * 1.2f, dt);
                    else WalkBoss(c, dist < 2.6f ? 0f : sp.Speed * 1.1f, dt);
                    if (c.AiT > 0 || dist > 10f) break;
                    c.AiState = 1; c.AiT = 0.75f - 0.12f * c.Stage;
                    c.Target = to.normalized;
                    Float(c.Pos, "蓄力中……閃開！", GameState.Hex("#ff6a5a"));
                    Sfx.Play("angry", 1f, 0.8f);
                    break;
                case 1:
                    if (fly) FlyBoss(c, -c.Target * 0.8f, dt); else WalkBoss(c, 0f, dt);
                    if (c.AiT <= 0) { c.AiState = 2; c.AiT = 0.85f; shake = Mathf.Max(shake, 0.25f); }
                    break;
                case 2:
                    if (fly) FlyBoss(c, c.Target * (7.5f + sp.Speed), dt); else WalkBoss(c, 6.5f + sp.Speed * 1.5f, dt);
                    if (c.AiT <= 0) Expose(c);
                    break;
                default:
                    if (fly) FlyBoss(c, Vector2.zero, dt); else WalkBoss(c, 0f, dt);
                    if (c.AiT <= 0) { c.AiState = 0; c.AiT = 2.2f - 0.4f * c.Stage; }
                    break;
            }
        }

        void Expose(Crawler c)
        {
            c.AiState = 3; c.AiT = 1.9f - 0.25f * c.Stage;
            shake = Mathf.Max(shake, 0.3f);
            Float(c.Pos, "破綻！快打！", Ui.Yellow);
            Sfx.Play("ding", 0.8f, 0.8f);
        }

        void FlyBoss(Crawler c, Vector2 v, float dt)
        {
            bool floor, wall;
            c.Vel = Vector2.MoveTowards(c.Vel, v, 26f * dt);
            if (Mathf.Abs(c.Vel.x) > 0.3f) c.Dir = c.Vel.x > 0 ? 1 : -1;
            MoveBox(ref c.Pos, c.Size, ref c.Vel, dt, out floor, out wall);
            if (wall && c.AiState == 2) Expose(c);
        }

        /// <summary>Boss 現在有沒有破綻（血條會變金色，傷害 ×2）。</summary>
        bool Exposed(Crawler c)
        {
            switch (BossSp(c).BossAi)
            {
                case "burrow": case "lava": return c.AiState == 0 && c.Phase > 0;
                case "shield": return c.AiState == 2;
                case "summon": return MinionsNear(c) == 0;
                default: return c.AiState == 3;
            }
        }

        int MinionsNear(Crawler c)
        {
            int n = 0;
            foreach (var o in crawlers) if (!o.Boss && !o.Hidden && Vector2.Distance(o.Pos, c.Pos) < 9f && o.Damage > 0) n++;
            return n;
        }

        /// <summary>撞到人之後先退開，不要整隻疊在人身上。</summary>
        bool BackOff(Crawler c, int toward, float dt)
        {
            if (c.Recoil <= 0) return false;
            c.Recoil -= dt;
            if (BossSp(c).Move == Move.Fly) FlyBoss(c, new Vector2(-toward * 5f, -2f), dt);
            else { c.Dir = -toward; if (BossSp(c).Speed > 0) WalkBoss(c, 4.5f, dt); else WalkBoss(c, 0f, dt); c.Dir = toward; }
            return true;
        }
    }
}
