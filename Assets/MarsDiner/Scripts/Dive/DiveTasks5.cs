using System.Collections.Generic;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.75 第 1 章加長的地底目標（都在紅土層 10～28 公尺，位置由 PlaceTaskItems 決定）：
    /// - 岩心（q_core）：按住 E 鑽，鑽頭會越來越燙；放開會降溫，燙過頭要等它涼，還會退回一點進度。
    /// - 大岩石（q_bigrock）：按 E 裝炸藥，三秒後爆炸，把四周炸出一個洞；站太近會扣氧氣。
    /// - 插火把（torch_placed）：任務進行中插的火把才算，收回來就扣掉。
    /// </summary>
    public partial class DivePhase
    {
        static readonly string[] CoreSays =
        {
            "鑽到一半，手上突然輕了。中間是空的。", "又是空的。岩心的斷面很光滑，像杯子的裡面。", "第三根也是空的。你把耳朵貼在洞口，裡面有很小的沙沙聲。",
        };
        static readonly string[] RockSays =
        {
            "轟！頭盔裡傳來小鍋的聲音：「三！……啊，小鍋數慢了！」", "轟！灰塵散掉以後，石頭不見了，只剩下一個圓圓的洞。", "轟！三塊都清掉了。小鍋在頭盔裡拍手，聲音像兩個鍋蓋。",
        };

        void TorchCount(int d)
        {
            if (Story.AllDone || Story.State != 1 || Story.Current.Key != "torch_placed") return;
            if (d < 0 && Story.Progress(Story.Current) <= 0) return;
            Story.AddStat("torch_placed", d);
            int p = Mathf.Min(Story.Progress(Story.Current), Story.Current.Target);
            if (d > 0) Float(pPos, "火把 " + p + "／" + Story.Current.Target, GameState.Hex("#ffb35a"));
            Story.Tick();
        }

        static string HeatBars(float k, int n, string on)
        {
            int b = Mathf.Clamp(Mathf.CeilToInt(k * n - 0.01f), 0, n);
            return "<color=" + on + ">" + new string('■', b) + "</color><color=#4a5468>" + new string('□', n - b) + "</color>";
        }

        // ================================================================ 岩心鑽

        const float CORE_NEED = 3.8f, CORE_HOT = 1.9f;
        Pickup coreAt;
        float coreWork, coreHeat, coreLock;

        void UpdateCore(float dt)
        {
            if (!Story.WantsItem("q_core")) return;
            var pr = new Rect(pPos, P_SIZE);
            Pickup near = null;
            foreach (var pk in pickups) if (pk.Type == "q_core" && pr.Overlaps(new Rect(pk.Cell.x - 0.5f, pk.Cell.y - 0.6f, 2f, 1.6f))) near = pk;
            if (near != coreAt) { coreAt = near; coreWork = 0; }
            coreLock -= dt;
            bool on = near != null && Keys.Use && pFloor && coreLock <= 0;
            coreHeat = Mathf.Clamp01(coreHeat + (on ? dt / CORE_HOT : -dt * 0.85f));
            if (near == null) return;
            if (on)
            {
                coreWork += dt;
                shake = Mathf.Max(shake, 0.05f + 0.05f * coreHeat);
                Sfx.Play("dig", 0.5f, 0.7f + coreHeat * 0.7f, 0.1f);
                if (coreHeat >= 1f)
                {
                    coreLock = 1.6f;
                    coreWork = Mathf.Max(0, coreWork - 0.9f);
                    Sfx.Play("angry", 0.6f, 1.3f);
                    Float(new Vector2(near.Cell.x, near.Cell.y - 0.4f), "滋——！", GameState.Hex("#ff8a5a"));
                    ShowMsg("鑽頭太燙了！在變紅之前先放開 " + Ui.Key("E") + "，涼一點再鑽。", 2.6f);
                }
            }
            near.Sq.SetMaterial(Art.Glow("q_core", Color.Lerp(Color.white, GameState.Hex("#ff7040"), coreHeat), 1.5f + coreHeat));
            ventHint = !pFloor ? "站到地上再鑽" : coreLock > 0 ? "<color=#ff8a6a>太燙了，等它涼……</color>　溫度 " + HeatBars(coreHeat, 6, "#ff6a4a")
                : "按住 " + Ui.Key("E") + " 鑽　" + HeatBars(coreWork / CORE_NEED, 6, "#7de8ff") + "　溫度 " + HeatBars(coreHeat, 6, coreHeat > 0.7f ? "#ff6a4a" : "#ffc070");
            if (coreWork < CORE_NEED) return;
            coreWork = 0;
            coreAt = null;
            var at = new Vector2(near.Cell.x + 0.2f, near.Cell.y + 0.25f);
            RemovePickup(near);
            AddDecor(near.Cell.x, near.Cell.y, near.Cell.x, near.Cell.y + 1, "q_core_ok", 0.9f, false, true);
            TakeQuestItem("q_core", at);
        }

        void RemovePickup(Pickup pk)
        {
            pickups.Remove(pk);
            Destroy(pk.Sq.gameObject);
            if (pk.Light != null) Destroy(pk.Light.gameObject);
        }

        // ================================================================ 炸藥

        const float FUSE = 3f, BLAST_R = 3.3f, BLAST_HURT = 4.2f;
        readonly Dictionary<Pickup, float> fuse = new Dictionary<Pickup, float>();
        Light blastLight;
        float blastT;

        void UpdateBlast(float dt)
        {
            if (blastLight != null)
            {
                blastT -= dt;
                blastLight.intensity = Mathf.Max(0, blastT / 0.4f) * 14f;
                if (blastT <= 0) { Destroy(blastLight.gameObject); blastLight = null; }
            }
            if (fuse.Count == 0 && !Story.WantsItem("q_bigrock")) return;
            var pr = new Rect(pPos, P_SIZE);
            var c = pPos + P_SIZE / 2;
            foreach (var pk in pickups.ToArray())
            {
                if (pk.Type != "q_bigrock") continue;
                var mid = new Vector2(pk.Cell.x + 0.5f, pk.Cell.y + 0.4f);
                float t;
                if (fuse.TryGetValue(pk, out t))
                {
                    int before = Mathf.CeilToInt(t);
                    t -= dt;
                    fuse[pk] = t;
                    bool lit = Mathf.Repeat(t * (t < 1f ? 8f : 4f), 1f) > 0.5f;
                    pk.Sq.SetMaterial(Art.Glow("q_bigrock_on", lit ? Color.white : GameState.Hex("#ff9080"), lit ? 2.6f : 1.4f));
                    if (Mathf.CeilToInt(t) != before && t > 0) { Float(mid, Mathf.CeilToInt(t) + "", Ui.Yellow); Sfx.Play("ding", 0.8f, 1.5f); }
                    float far = Vector2.Distance(mid, c);
                    ventHint = far < BLAST_HURT ? "<color=#ff8a6a>快跑！　" + Mathf.CeilToInt(Mathf.Max(0, t)) + "</color>" : Ui.C("這裡夠遠了　") + Mathf.CeilToInt(Mathf.Max(0, t));
                    if (t <= 0) { fuse.Remove(pk); Boom(pk, mid); }
                    continue;
                }
                if (!pr.Overlaps(new Rect(pk.Cell.x - 0.7f, pk.Cell.y - 0.9f, 2.4f, 2f))) continue;
                if (fuse.Count > 0) continue; // 一次一塊
                ventHint = "按 " + Ui.Key("E") + " 裝炸藥，然後跑遠一點";
                if (!Keys.UsePressed) continue;
                fuse[pk] = FUSE;
                pk.Sq.Set("q_bigrock_on", false);
                Sfx.Play("alarm", 0.7f);
                Float(mid, "3", Ui.Yellow);
                ShowMsg("裝好了！三秒，快跑！", 2f);
            }
        }

        void Boom(Pickup pk, Vector2 mid)
        {
            int cx = pk.Cell.x, cy = pk.Cell.y, r = Mathf.CeilToInt(BLAST_R), gave = 0;
            RemovePickup(pk);
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 1 || x >= COLS - 1 || y <= SURF + 3 || y >= ROWS - 1) continue;
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), mid);
                    byte t = Cell(x, y);
                    if (d > BLAST_R || t == EMPTY || t == BEDROCK) continue;
                    grid[y * COLS + x] = EMPTY;
                    mineProgress.Remove(y * COLS + x);
                    RemoveDecor(x, y);
                    MarkDirty(x, y);
                    if (rng.Next(3) == 0) Juice.Debris(world, new Vector3(x + 0.5f, -(y + 0.5f), ZC - 0.2f), GameState.Hex("#b0603a"), 5, 0.15f, 5f);
                    string drop;
                    int need;
                    if (gave < 5 && DROPS.TryGetValue(t, out drop) && !(DRILL_TIER.TryGetValue(t, out need) && GameState.DrillTier < need) && Give(drop, new Vector2Int(x, y))) gave++;
                }
            Sfx.Play("kill", 1f, 0.5f);
            Sfx.Play("break", 1f, 0.5f);
            Juice.HitStop(0.08f);
            shake = Mathf.Max(shake, 0.75f);
            if (blastLight != null) Destroy(blastLight.gameObject);
            blastLight = Art.PointLight(world, new Vector3(mid.x, -mid.y, ZC - 0.8f), GameState.Hex("#ffb060"), 14f, 14f);
            blastT = 0.4f;
            var c = pPos + P_SIZE / 2;
            float far = Vector2.Distance(c, mid);
            if (far < BLAST_HURT && invuln <= 0)
            {
                oxygen -= 12f;
                invuln = 1f;
                pVel = (c - mid).normalized * 9f + new Vector2(0, -3f);
                Sfx.Play("hurt");
                Float(pPos, "站太近了！-12 氧氣", GameState.Hex("#ff6a5a"));
            }
            TakeQuestItem("q_bigrock", mid);
        }
    }
}
