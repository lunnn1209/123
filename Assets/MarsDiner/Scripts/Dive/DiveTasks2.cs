using System.Collections.Generic;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.71 第 9、10 章的潛點玩法：
    /// - 水手谷峽谷：谷底往上吹的熱風。站進去會自己飄上去、不用噴射背包；按住 S 可以往下沉。
    /// - 地心洞窟「跟著它的心跳」：光圈縮到最小的那一下按 E，連續對準 3 次就裝好聽診器。
    /// </summary>
    public partial class DivePhase
    {
        // ================================================================ 峽谷熱風

        static bool Canyon { get { return DiveSite.Current.Id == "canyon"; } }
        readonly List<RectInt> drafts = new List<RectInt>();
        class Mote { public Transform T; public RectInt R; public float X, Y, V; }
        readonly List<Mote> motes = new List<Mote>();
        bool inDraft;

        void CarveDrafts()
        {
            drafts.Clear();
            int tries = 0;
            while (drafts.Count < 7 && tries++ < 400)
            {
                int h = 9 + rng.Next(9), x = rng.Next(18, COLS - 9), y = rng.Next(RowOfMeters(16), RowOfMeters(128) - h);
                var r = new RectInt(x, y, 3, h);
                bool near = false;
                foreach (var o in drafts) if (Mathf.Abs(o.x - x) < 13 && y < o.yMax + 4 && y + h > o.y - 4) { near = true; break; }
                if (near) continue;
                for (int cy = y; cy < y + h; cy++) for (int cx = x; cx < x + 3; cx++) Carve(cx, cy);
                for (int cx = x - 3; cx < x + 6; cx++) { Carve(cx, y); Carve(cx, y + 1); } // 上面留出口
                drafts.Add(r);
            }
        }

        void BuildDrafts()
        {
            if (!Canyon) return;
            foreach (var r in drafts)
            {
                for (int i = 0; i < 16; i++)
                {
                    var s = Art.SpriteQuad("ui_white", world, false);
                    s.SetMaterial(Art.Glow(null, GameState.Hex("#ffcf9a"), 1.2f, false));
                    s.transform.localScale = new Vector3(0.26f, 1.25f, 1f);
                    motes.Add(new Mote { T = s.transform, R = r, X = r.x + 0.2f + (float)rng.NextDouble() * 2.6f, Y = r.y + (float)rng.NextDouble() * r.height, V = 5f + (float)rng.NextDouble() * 4f });
                }
                Art.PointLight(world, new Vector3(r.x + 1.5f, -(r.yMax - 1f), ZC - 0.4f), GameState.Hex("#ffb070"), 5f, 1.5f);
                glowSources.Add(new GlowSource { Cell = new Vector2Int(r.x + 1, r.yMax - 2), Obj = motes[motes.Count - 1].T.gameObject, Power = 0.55f });
            }
        }

        void UpdateDrafts(float dt)
        {
            foreach (var m in motes)
            {
                m.Y -= m.V * dt;
                if (m.Y < m.R.y - 1f) m.Y = m.R.yMax - 0.2f;
                m.T.localPosition = new Vector3(m.X + Mathf.Sin(time * 3f + m.V * 7f) * 0.12f, -m.Y, ZC + 0.05f);
            }
        }

        /// <summary>站在熱風裡：慢慢加速往上；按住 S 就往下沉。</summary>
        void Draft(float dt)
        {
            bool was = inDraft;
            inDraft = false;
            if (drafts.Count == 0) return;
            var c = pPos + P_SIZE / 2;
            foreach (var r in drafts) if (c.x > r.x - 0.1f && c.x < r.xMax + 0.1f && c.y > r.y - 0.5f && c.y < r.yMax) { inDraft = true; break; }
            if (!inDraft) return;
            if (!was)
            {
                Sfx.Play("jet", 0.5f, 0.6f);
                if (GameState.Flag("tut_draft") == 0) { GameState.Flags["tut_draft"] = 1; ShowMsg("熱風！站進去會自己飄上去，不用噴射背包。按住 " + Ui.Key("S") + " 可以往下沉。", 6f); }
            }
            pVel.y = Mathf.MoveTowards(pVel.y, Keys.Down ? 4.5f : -6.5f, (GRAVITY + 26f) * dt);
            jetting = false;
        }

        // ================================================================ 地心洞窟：跟著它的心跳

        const float BEAT = 1.35f, BEAT_OK = 0.2f;
        const int BEATS_NEED = 3;
        Pickup echoAt;
        int echoHits, echoBeat = -99;
        float echoFlash;
        SpriteQuad echoRing;

        void UpdateEcho(float dt)
        {
            Pickup near = null, done = null;
            var c = pPos + P_SIZE / 2;
            foreach (var pk in pickups)
            {
                if (pk.Type != "q_echo") continue;
                float ph = Mathf.Repeat(time, BEAT) / BEAT;
                if (pk.Light != null) pk.Light.intensity = 1.2f + 3.5f * Mathf.Pow(1f - ph, 4f);
                if (Vector2.Distance(new Vector2(pk.Cell.x + 0.5f, pk.Cell.y + 0.5f), c) < 2.3f) near = pk;
            }
            echoFlash -= dt;
            if (near != echoAt) { echoAt = near; echoHits = 0; echoBeat = -99; }
            if (echoRing != null) echoRing.gameObject.SetActive(near != null);
            if (near == null) return;
            if (echoRing == null)
            {
                echoRing = Art.SpriteQuad("rune_ring", world, false);
                echoRing.SetMaterial(Art.Glow("rune_ring", GameState.Hex("#e8b0ff"), 2.2f));
            }
            float t = Mathf.Repeat(time, BEAT), k = t / BEAT;
            float d = Mathf.Lerp(3.4f, 0.9f, k); // 光圈的直徑（格）；圖的原點在底邊中間
            echoRing.transform.localScale = Vector3.one * (d / echoRing.Width);
            echoRing.transform.localPosition = new Vector3(near.Cell.x + 0.5f, -(near.Cell.y + 0.5f) - d / 2f, TerrainChunk.FRONT - 0.1f);
            int beat = Mathf.RoundToInt(time / BEAT);
            if (Mathf.FloorToInt((time - dt) / BEAT) != Mathf.FloorToInt(time / BEAT)) Sfx.Play("heartbeat", 0.8f);
            if (Keys.UsePressed && beat != echoBeat)
            {
                echoBeat = beat;
                float err = Mathf.Min(t, BEAT - t);
                if (err <= BEAT_OK)
                {
                    echoHits++;
                    Sfx.Play("ding", 0.8f, 1f + echoHits * 0.12f);
                    Float(pPos, echoHits < BEATS_NEED ? "對了！" : "同步了！", Ui.Cyan);
                    if (echoHits >= BEATS_NEED) done = near;
                }
                else { echoHits = 0; echoFlash = 1.1f; Sfx.Play("angry", 0.4f, 1.2f); }
            }
            ventHint = echoFlash > 0 ? "<color=#ff8a6a>" + "亂掉了，等光圈縮到最小再按" + "</color>"
                     : "光圈縮到最小時按 " + Ui.Key("E") + "（光圈裡很安全）　" + Ui.C(new string('■', echoHits)) + "<color=#4a5468>" + new string('□', BEATS_NEED - echoHits) + "</color>";
            if (done == null) return;
            var at = new Vector2(done.Cell.x + 0.2f, done.Cell.y + 0.25f);
            pickups.Remove(done);
            Destroy(done.Sq.gameObject);
            if (done.Light != null) Destroy(done.Light.gameObject);
            echoRing.gameObject.SetActive(false);
            echoAt = null;
            AddDecor(done.Cell.x, done.Cell.y, done.Cell.x, done.Cell.y + 1, "q_echo_ok", 0.9f, false, true);
            TakeQuestItem("q_echo", at);
        }
    }
}
