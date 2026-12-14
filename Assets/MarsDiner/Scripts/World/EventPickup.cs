using UnityEngine;

namespace MarsDiner
{
    /// <summary>隨機事件放在地上的東西（隕石、走失的無人機）。撿過就記在 Flags[key] = 當天。</summary>
    public class EventPickup : Interactable
    {
        public enum Kind { Meteor, Drone }
        public Kind kind;
        public string key, label = "撿起來";
        public int seed;
        float t;

        public override bool Available { get { return isActiveAndEnabled && GameState.Flag(key) != GameState.Day; } }
        public override string Prompt { get { return label; } }

        void Update()
        {
            t += Time.deltaTime;
            var sr = GetComponent<SpriteRenderer>();
            if (sr == null) return;
            sr.enabled = Available;
            if (kind == Kind.Meteor)
            {
                // 冒煙的感覺：微微發亮
                float g = 0.85f + Mathf.Sin(t * 3f + seed) * 0.15f;
                sr.color = new Color(0.55f * g + 0.3f, 0.45f * g, 0.75f * g);
            }
        }

        public override void Interact(WorldPhase world)
        {
            if (!Available) return;
            GameState.Flags[key] = GameState.Day;
            var at = transform.position + Vector3.up;
            if (kind == Kind.Meteor)
            {
                var rng = new System.Random(seed);
                string[] pool = { "iron", "iron", "copper", "copper", "titanium", "gold", "rare" };
                string id = pool[rng.Next(pool.Length)];
                int n = id == "iron" || id == "copper" ? 2 + rng.Next(2) : 1;
                GameState.Minerals[id] += n;
                Story.AddStat("got_" + id, n);
                world.Float(at, "+" + n + " " + GameState.ItemName(id), GameState.Item(id).Color);
            }
            else
            {
                GameState.Flags["evt_drone_has"] = GameState.Day;
                world.Float(at, "找到小咻了！", Ui.Cyan);
                world.ShowMsg("找到小豆的無人機「小咻」！拿去給小豆吧（他通常在種子攤附近）", 4f);
            }
        }
    }
}
