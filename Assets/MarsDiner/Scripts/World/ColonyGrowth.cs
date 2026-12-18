using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MarsDiner
{
    /// <summary>
    /// v0.40 看得見的殖民地成長：殖民地等級分 5 個階段（著陸點 → 前哨站 → 聚落 → 小鎮 → 火星城），
    /// 每升一階，殖民地裡就多一批裝飾（燈、太陽能板、花台、旗子、樹、長椅、無人機、紀念碑、噴泉）。
    /// 裝飾在執行時自動找空位擺（只擺在鐵板區塊上、不擋路），同一個存檔每次位置都一樣。
    /// 升階後第一個早上：鏡頭拉遠看殖民地全景、新裝飾一個個冒出來、播升級音樂。
    /// </summary>
    public class ColonyGrowth : MonoBehaviour
    {
        class Deco { public int Stage; public string Sprite; public float Scale = 1f; public bool Solid = true; public bool Bob; }

        // 每一階新增的裝飾（依序填進空位）
        static readonly Deco[] Plan = BuildPlan();

        static Deco[] BuildPlan()
        {
            var l = new List<Deco>();
            System.Action<int, string, int, float, bool, bool> add = (st, sp, n, sc, solid, bob) =>
            {
                for (int i = 0; i < n; i++) l.Add(new Deco { Stage = st, Sprite = sp, Scale = sc, Solid = solid, Bob = bob });
            };
            // 1 前哨站：照明、太陽能、物資
            add(1, "Objects/lantern", 5, 1f, true, false);
            add(1, "Objects/solar", 2, 0.8f, true, false);
            add(1, "Objects/crate_a", 2, 0.55f, true, false);
            add(1, "Objects/crate_b", 2, 0.55f, true, false);
            // 2 聚落：花台、灌木、旗子、長椅
            add(2, "Objects/planter", 4, 1f, true, false);
            add(2, "Objects/bush", 3, 1f, true, false);
            add(2, "Objects/flag", 4, 1f, true, false);
            add(2, "Objects/bench", 3, 1f, true, false);
            // 3 小鎮：樹、更多燈、巡邏無人機
            add(3, "Objects/tree_a", 3, 0.8f, true, false);
            add(3, "Objects/tree_b", 3, 0.8f, true, false);
            add(3, "Objects/lamp", 4, 1f, true, false);
            add(3, "Objects/drone", 3, 0.7f, false, true);
            // 4 火星城：紀念碑、噴泉、滿街旗子與花
            add(4, "Objects/monument", 1, 1f, true, false);
            add(4, "Objects/fountain", 1, 1f, true, false);
            add(4, "Objects/flag", 4, 1f, true, false);
            add(4, "Objects/planter", 3, 1f, true, false);
            add(4, "Objects/bench", 2, 1f, true, false);
            return l.ToArray();
        }

        readonly List<GameObject> placed = new List<GameObject>();
        readonly List<int> placedStage = new List<int>();
        WorldMap map;

        /// <summary>地圖載入後呼叫：擺好目前階段以下的所有裝飾。</summary>
        public void Build(WorldMap m, int stage)
        {
            map = m;
            Physics2D.SyncTransforms();
            var spots = FindSpots();
            for (int i = 0; i < Plan.Length && i < spots.Count; i++)
            {
                var d = Plan[i];
                var go = new GameObject("Growth_" + d.Stage + "_" + i);
                go.transform.SetParent(transform, false);
                go.transform.position = spots[i];
                go.transform.localScale = Vector3.one * d.Scale;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = WorldArt.Get(d.Sprite);
                WorldArt.Sort(sr);
                if (d.Solid)
                {
                    var c = go.AddComponent<BoxCollider2D>();
                    c.size = new Vector2(0.7f, 0.3f) / d.Scale;
                    c.offset = new Vector2(0, 0.15f / d.Scale);
                }
                if (d.Bob) go.AddComponent<Bobber>();
                go.SetActive(d.Stage <= stage);
                placed.Add(go);
                placedStage.Add(d.Stage);
            }
        }

        /// <summary>殖民地裡可以擺裝飾的空位：鐵板區塊、不是牆、附近沒有東西，彼此隔開。</summary>
        List<Vector3> FindSpots()
        {
            var cand = new List<Vector2Int>();
            for (int x = 26; x <= 75; x++)
                for (int y = 25; y <= 61; y++)
                {
                    var t = map.ground.GetTile(new Vector3Int(x, y, 0));
                    if (t == null || !t.name.StartsWith("metal_p")) continue;
                    if (map.IsWall(new Vector2Int(x, y))) continue;
                    cand.Add(new Vector2Int(x, y));
                }
            // 固定亂數：同一張地圖每次都一樣
            var rng = new System.Random(4242);
            for (int i = cand.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var tmp = cand[i]; cand[i] = cand[j]; cand[j] = tmp; }

            var doors = map.GetComponentsInChildren<DoorLink>(true);
            var spots = new List<Vector3>();
            foreach (var c in cand)
            {
                var p = map.CellCenter(c) - new Vector3(0, 0.4f, 0);
                // 會走動的人（有 Rigidbody）不算障礙，只看房子、家具這些固定的東西
                bool ok = true;
                foreach (var hit in Physics2D.OverlapBoxAll((Vector2)p + new Vector2(0, 0.5f), new Vector2(1.6f, 1.4f), 0f))
                    if (hit != null && hit.attachedRigidbody == null) { ok = false; break; }
                if (!ok) continue;
                foreach (var s in spots) if ((s - p).sqrMagnitude < 3.2f * 3.2f) { ok = false; break; }
                if (!ok) continue;
                foreach (var d in doors) if (d != null && ((Vector2)d.transform.position - (Vector2)p).sqrMagnitude < 3f * 3f) { ok = false; break; }
                if (!ok) continue;
                spots.Add(p);
                if (spots.Count >= Plan.Length) break;
            }
            return spots;
        }

        /// <summary>升階演出：新階段的裝飾一個個彈出來。</summary>
        public IEnumerator RevealStage(int stage)
        {
            for (int i = 0; i < placed.Count; i++)
            {
                if (placedStage[i] != stage) continue;
                var go = placed[i];
                go.SetActive(true);
                StartCoroutine(Pop(go.transform));
                Sfx.Play("plant", 0.6f, 1f + i % 5 * 0.08f, 0.01f);
                yield return new WaitForSeconds(0.12f);
            }
        }

        static IEnumerator Pop(Transform t)
        {
            var target = t.localScale;
            float k = 0;
            while (k < 1f)
            {
                k += Time.deltaTime * 4f;
                float s = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI * 0.5f) * (1f + 0.25f * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI));
                t.localScale = target * s;
                yield return null;
            }
            t.localScale = target;
        }
    }

    /// <summary>無人機：上下飄。</summary>
    public class Bobber : MonoBehaviour
    {
        Vector3 basePos;
        float phase;
        void Start() { basePos = transform.position; phase = Random.value * 6f; }
        void Update() { transform.position = basePos + new Vector3(0, Mathf.Sin(Time.time * 2f + phase) * 0.12f + 0.6f, 0); }
    }
}
