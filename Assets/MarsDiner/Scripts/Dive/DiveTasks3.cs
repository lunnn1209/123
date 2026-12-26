using System.Collections.Generic;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.73 第 3～5 章的探勘玩法：
    /// - 孢子寶寶（q_spore）：碰到就跟在後面飄，帶回氣閘才算數；你受傷的時候會嚇到，停在原地等。
    /// - 火山岩（q_lavarock）：抱著走得慢、噴射背包很吃力，返回信標也傳不動；搬到中繼信標的平台或氣閘就好。按 X 放下。
    /// - 共鳴器（q_reso）：深淵層每 7.3 秒一次震波，那一下要站在地上；中間的空檔按住 E 安裝。
    /// </summary>
    public partial class DivePhase
    {
        // ================================================================ 孢子寶寶

        class Baby { public SpriteQuad Sq; public Light Light; public Vector2 Pos; public float Phase; }
        readonly List<Baby> babies = new List<Baby>();
        readonly List<Vector2> diveTrail = new List<Vector2>();
        float babyInvuln;
        string babyType = "q_spore"; // v0.78：小小的影子（第 10 章）也會跟著走
        Color BabyGlow { get { return GameState.Hex(babyType == "q_small" ? "#c890ff" : "#9dffb0"); } }

        static readonly string[] SporeSays =
        {
            "孢子寶寶貼到你的頭盔上，暖暖的。", "牠停在你的肩膀旁邊，跟著你的呼吸一起亮、一起暗。",
            "這一隻飛得歪歪的，每飛幾下就要休息。", "最後一隻躲在石頭後面，看了你好久，才飄過來。",
        };

        /// <summary>帶回來幾隻（含跟在後面還沒送到的）。</summary>
        int BabyNo { get { return Mathf.Clamp(Story.Stat("got_" + babyType) - GameState.Flag("qb") + babies.Count, 1, 4); } }

        void FollowMe(Pickup pk)
        {
            babyType = pk.Type;
            var b = new Baby { Pos = new Vector2(pk.Cell.x + 0.5f, pk.Cell.y + 0.5f), Phase = (float)rng.NextDouble() * 6f };
            b.Sq = Art.SpriteQuad(babyType, world);
            b.Sq.SetMaterial(Art.Glow(babyType, Color.white, 1.7f));
            b.Light = Art.PointLight(world, new Vector3(b.Pos.x, -b.Pos.y, ZC - 0.3f), BabyGlow, 4f, 1.7f);
            babies.Add(b);
            Sfx.Play("pickup", 0.9f, 1.5f);
            Float(b.Pos, "跟上來了！", BabyGlow);
            if (babyType == "q_small") ShowMsg(TaskOf(babyType).Says[(BabyNo - 1) % 4], 5f);
            else ShowMsg(SporeSays[(BabyNo - 1) % SporeSays.Length] + " 帶牠回氣閘吧。", 4f);
        }

        void UpdateBabies(float dt)
        {
            var c = pPos + P_SIZE / 2;
            if (diveTrail.Count == 0 || Vector2.Distance(diveTrail[diveTrail.Count - 1], c) > 0.3f) diveTrail.Add(c);
            if (diveTrail.Count > 160) diveTrail.RemoveRange(0, 80);
            if (babies.Count == 0) { babyInvuln = invuln; return; }
            // 剛被撞到：嚇得停在原地，要回去接
            if (invuln > 0.7f && babyInvuln <= 0.05f && oxygen > 0) Scatter();
            babyInvuln = invuln;
            for (int i = 0; i < babies.Count; i++)
            {
                var b = babies[i];
                int k = diveTrail.Count - 1 - (i + 1) * 4;
                var to = (k >= 0 ? diveTrail[k] : c) + new Vector2(0, Mathf.Sin(time * 3f + b.Phase) * 0.18f - 0.2f);
                b.Pos = Vector2.MoveTowards(b.Pos, to, (Vector2.Distance(b.Pos, to) > 4f ? 11f : 6.4f) * dt);
                b.Sq.transform.localPosition = new Vector3(b.Pos.x, -b.Pos.y - 0.3f, ZC - 0.1f);
                if (b.Light != null) { b.Light.transform.localPosition = new Vector3(b.Pos.x, -b.Pos.y, ZC - 0.4f); b.Light.intensity = 1.5f + 0.5f * Mathf.Sin(time * 2.2f + b.Phase); }
            }
            if (InAirlock()) DeliverBabies();
        }

        void Scatter()
        {
            foreach (var b in babies)
            {
                // 停在附近的空格
                int x = Mathf.FloorToInt(b.Pos.x), y = Mathf.FloorToInt(b.Pos.y);
                for (int r = 0; r < 4 && Cell(x, y) != EMPTY; r++) { x = Mathf.FloorToInt(pPos.x + 0.3f) + (r % 2 == 0 ? r : -r); y = Mathf.FloorToInt(pPos.y + 0.6f); }
                AddPickup(x, y, babyType);
                var pk = pickups[pickups.Count - 1];
                pk.Sq.SetMaterial(Art.Glow(babyType, Color.white, 1.5f));
                pk.Light = Art.PointLight(world, new Vector3(x + 0.5f, -(y + 0.4f), ZC - 0.3f), BabyGlow, 4.5f, 2f);
                scaredT[pk] = 1.2f;
                Drop(b);
            }
            babies.Clear();
            ShowMsg(babyType == "q_small" ? "小小的影子嚇到了，縮成一團。回去接它們！" : "孢子寶寶嚇到了，停在原地發抖。回去接牠們！", 3f);
        }
        /// <summary>剛嚇到的寶寶、剛放下的石頭：過一下才能再撿。</summary>
        readonly Dictionary<Pickup, float> scaredT = new Dictionary<Pickup, float>();

        void Drop(Baby b)
        {
            Destroy(b.Sq.gameObject);
            if (b.Light != null) Destroy(b.Light.gameObject);
        }

        void DeliverBabies()
        {
            if (babies.Count == 0) return;
            int n = babies.Count;
            foreach (var b in babies) Drop(b);
            babies.Clear();
            Story.AddStat("got_" + babyType, n);
            Story.Tick();
            Sfx.Play("goal");
            Float(pPos, babyType == "q_small" ? n + " 個小小的影子，聞到了麵包的味道" : n + " 隻孢子寶寶平安到家了！", Ui.Yellow);
        }

        // ================================================================ 火山岩

        SpriteQuad rock;
        bool Heavy { get { return rock != null; } }

        void LiftRock()
        {
            rock = Art.SpriteQuad("q_lavarock", world);
            rock.SetMaterial(Art.Glow("q_lavarock", Color.white, 1.4f));
            Sfx.Play("dig", 0.8f, 0.6f);
            Float(pPos, "好重！", Ui.Yellow);
            ShowMsg("抱起來了。搬到中繼信標的平台，或是走回氣閘。" + Ui.Key("X") + " 先放下。", 5f);
        }

        void UpdateRock()
        {
            if (rock == null) return;
            rock.transform.localPosition = new Vector3(pPos.x + P_SIZE.x / 2, -(pPos.y + 0.02f), ZC - 0.05f);
            int st = DiveSite.Main ? StationAt() : -1;
            if (InAirlock() || st >= 0)
            {
                Destroy(rock.gameObject);
                rock = null;
                int left = Story.Current.Target - (Story.Progress(Story.Current) + 1);
                Story.AddStat("got_q_lavarock");
                Story.Tick();
                Sfx.Play("goal");
                Float(pPos, st >= 0 ? "信標把石頭送上去了！" : "搬到了！", Ui.Yellow);
                ShowMsg(left > 0 ? "還要 " + left + " 塊。石頭摸起來還溫溫的。" : "都搬到了！回去找阿德吧。", 4f);
                return;
            }
            if (!Keys.PickUpPressed) return;
            int x = Mathf.FloorToInt(pPos.x + P_SIZE.x / 2), y = Mathf.FloorToInt(pPos.y + P_SIZE.y - 0.1f);
            while (y < ROWS - 2 && Cell(x, y + 1) == EMPTY) y++; // 掉到地上
            Destroy(rock.gameObject);
            rock = null;
            AddPickup(x, y, "q_lavarock");
            var pk = pickups[pickups.Count - 1];
            pk.Sq.SetMaterial(Art.Glow("q_lavarock", Color.white, 1.4f));
            pk.Light = Art.PointLight(world, new Vector3(x + 0.5f, -(y + 0.4f), ZC - 0.3f), GameState.Hex("#ff9a5a"), 4.5f, 2f);
            scaredT[pk] = 1.2f;
            Sfx.Play("break", 0.6f, 0.7f);
        }

        /// <summary>孢子寶寶、火山岩、共鳴器：不是碰到就算數。回傳 true＝這裡處理了（留在原地或已經拿走）。</summary>
        bool CollectV73(Pickup pk, bool touching, out bool taken)
        {
            taken = false;
            if (pk.Type == "q_reso" || pk.Type == "q_brace" || pk.Type == "q_core" || pk.Type == "q_bigrock" || (ModeItem(pk.Type) && TaskOf(pk.Type).Mode != "follow")) return true; // 按住 E 安裝（UpdateReso、UpdateBrace）
            if (pk.Type != "q_spore" && pk.Type != "q_small" && pk.Type != "q_lavarock") return false;
            float t;
            if (scaredT.TryGetValue(pk, out t))
            {
                t -= Time.deltaTime;
                if (t > 0) { scaredT[pk] = t; return true; }
                scaredT.Remove(pk);
            }
            if (!touching || (pk.Type == "q_lavarock" && Heavy)) return true;
            taken = true;
            if (pk.Type == "q_lavarock") LiftRock(); else FollowMe(pk);
            return true;
        }

        /// <summary>收工之前：信標傳得動孢子寶寶，傳不動石頭。</summary>
        void SettleV73(bool blackout)
        {
            if (!blackout) DeliverBabies();
        }

        // ================================================================ 共鳴器：站穩了

        const float WAVE = 7.3f, WAVE_WARN = 1.4f, RESO_NEED = 1.7f;
        float waveT, resoWork;
        Pickup resoAt;
        SpriteQuad waveRing;
        float waveShow = -1f;

        void UpdateReso(float dt)
        {
            if (!Story.WantsItem("q_reso") && waveShow < 0) return;
            int depthM = Mathf.FloorToInt(pPos.y + P_SIZE.y - SURF) * METERS_PER_TILE;
            if (waveShow >= 0)
            {
                waveShow += dt;
                float d = 2f + waveShow * 26f;
                if (waveRing != null)
                {
                    waveRing.transform.localScale = Vector3.one * (d / waveRing.Width);
                    waveRing.transform.localPosition = new Vector3(waveAt.x, -waveAt.y - d / 2f, TerrainChunk.FRONT - 0.1f);
                }
                if (waveShow > 0.9f) { waveShow = -1f; if (waveRing != null) waveRing.gameObject.SetActive(false); }
            }
            if (!Story.WantsItem("q_reso") || depthM < 134) { waveT = 0; resoWork = 0; return; }
            waveT += dt;
            bool warn = waveT > WAVE - WAVE_WARN;
            if (waveT >= WAVE)
            {
                waveT = 0;
                Wave();
            }
            // 安裝
            var pr = new Rect(pPos, P_SIZE);
            Pickup near = null;
            foreach (var pk in pickups) if (pk.Type == "q_reso" && pr.Overlaps(new Rect(pk.Cell.x - 0.5f, pk.Cell.y - 0.6f, 2f, 1.6f))) near = pk;
            if (near != resoAt) { resoAt = near; resoWork = 0; }
            string beat = warn ? "<color=#ff8a6a>要震了！站在地上不要動</color>" : pFloor ? "" : "<color=#ffd24a>震波來之前記得落地</color>";
            if (near == null) { if (warn) ventHint = beat; return; } // 平常要看得到方向
            if (Keys.Use && pFloor)
            {
                resoWork += dt;
                Sfx.Play("click", 0.3f, 1f + resoWork * 0.3f, 0.2f);
            }
            int bars = Mathf.Clamp(Mathf.FloorToInt(resoWork / RESO_NEED * 6f), 0, 6);
            ventHint = "按住 " + Ui.Key("E") + " 安裝　" + Ui.C(new string('■', bars)) + "<color=#4a5468>" + new string('□', 6 - bars) + "</color>" + (warn ? "　" + beat : "");
            if (resoWork < RESO_NEED) return;
            resoWork = 0;
            var at = new Vector2(near.Cell.x + 0.2f, near.Cell.y + 0.25f);
            pickups.Remove(near);
            Destroy(near.Sq.gameObject);
            if (near.Light != null) Destroy(near.Light.gameObject);
            AddDecor(near.Cell.x, near.Cell.y, near.Cell.x, near.Cell.y + 1, "q_reso_ok", 0.9f, false, true);
            resoAt = null;
            TakeQuestItem("q_reso", at);
        }

        Vector2 waveAt;

        void Wave()
        {
            Sfx.Play("heartbeat", 1f, 0.8f);
            shake = Mathf.Max(shake, 0.35f);
            waveAt = new Vector2(pPos.x + P_SIZE.x / 2, pPos.y + 9f);
            waveShow = 0;
            if (waveRing == null)
            {
                waveRing = Art.SpriteQuad("rune_ring", world, false);
                waveRing.SetMaterial(Art.Glow("rune_ring", GameState.Hex("#d890ff"), 1.6f));
            }
            waveRing.gameObject.SetActive(true);
            if (pFloor || InAirlock() || StationAt() >= 0) { Float(pPos, "站穩了", Ui.Cyan); return; }
            resoWork = 0;
            if (invuln > 0) return;
            oxygen -= 7f;
            invuln = 1f;
            pVel = new Vector2(rng.Next(2) == 0 ? -9f : 9f, -4f);
            Sfx.Play("hurt");
            Float(pPos, "-7 氧氣", GameState.Hex("#ff6a5a"));
            ShowMsg("被震波彈飛了！每 7.3 秒一次，那一下要站在地上。", 3f);
        }
    }
}
