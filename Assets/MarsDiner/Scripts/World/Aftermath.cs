using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.71 結局之後的世界：
    /// - 會下雨的星球：有些日子會下雨，溫室開天窗、不用澆水；村子變成地底的湖，晶語族都搬上來，露露的攤子也在廣場。
    /// - 安靜下來的星球：村子廣場有手搖發電機，每天可以搖一次，大家會分你一點光。
    /// - 火星的菜單：餐館前面立了旗子，可以看自己的護照；火星自己的菜價 +10%。
    /// - 空著的位子：晚上空著的位子會亮（VictorNight.cs），晶語族也會到廣場走動。
    /// </summary>
    public static class Aftermath
    {
        /// <summary>早上抽完天氣之後：下雨天把翻好的土都澆濕。</summary>
        public static void Morning()
        {
            if (!Weather.IsRain) return;
            foreach (var t in GameState.Farm.Values) if (t.Tilled) t.Watered = true;
        }

        public static float PriceMult { get { return Endings.World == Endings.Menu ? 1.1f : 1f; } }
    }

    /// <summary>餐館前面的火星旗：看護照。</summary>
    public class MarsFlag : Interactable
    {
        public override string Prompt { get { return "看看你的火星護照"; } }

        public override void Interact(WorldPhase world)
        {
            world.FacePlayerToward(transform.position);
            DialogueBox.Play(new[]
            {
                new Line { Text = Ui.Y("火星護照　編號 0001") + "\n姓名：主廚　　職業：主廚\n居住地：火星・" + Goals.ColonyName + "　　在火星的日子：" + GameState.Day + " 天\n備註：請準時開飯。" },
            }, null);
        }
    }

    /// <summary>到地表走動的晶語族（會下雨的星球、空著的位子）。</summary>
    public class Visitor : Interactable
    {
        public string id;
        static readonly Dictionary<string, string[]> Says = new Dictionary<string, string[]>
        {
            { "vil_mimi", new[] { "太陽，今天也是暖的！", "主廚，地上的土，聞起來跟地底的不一樣。" } },
            { "vil_shi", new[] { "我以為這輩子都看不到天空。……天空，比歌裡唱的還要大。", "我的屁股現在曬得到太陽了。" } },
            { "elder", new[] { "今天，也寫日記了。第一行是：晴。", "風、雨、太陽。……歌裡唱的，都是真的。" } },
            { "vil_ayin", new[] { "雨打在屋頂上，每一間的聲音都不一樣。我正在記。" } },
            { "vil_hui", new[] { "這裡沒有門，我不知道要守哪裡。……就站在這裡好了。" } },
            { "vil_lulu", new[] { "攤子下次要不要搬上來呢？可是搬家好累喔。", "地表的人，都不會殺價耶。" } },
        };

        SpriteRenderer sr;
        float t;
        public static string Sprite(string id) { return id == "elder" ? "npc_elder" : id; }
        void Awake() { sr = GetComponent<SpriteRenderer>(); t = Random.value * 5f; }
        void Update() { t += Time.deltaTime; if (sr != null) sr.sprite = WorldArt.Get("Chars/" + Sprite(id) + "_" + (int)(t * 1.6f) % 2); }

        public override string Prompt { get { return id == "vil_lulu" && Village.Sunk ? "看看露露的交換攤" : "和" + StoryData.Speakers[id][0].Replace("晶語族・", "") + "聊天"; } }

        public override void Interact(WorldPhase world)
        {
            world.FacePlayerToward(transform.position);
            if (id == "vil_lulu" && Village.Sunk) { BarterPanel.Open(world.transform); return; } // 攤子搬上來了
            string[] s = Says[id];
            DialogueBox.Play(new[] { new Line { Speaker = id, Text = s[GameState.Day % s.Length] } }, null);
        }
    }

    /// <summary>村子廣場的手搖發電機（安靜下來的星球）：一天搖一次。</summary>
    public class VillageCrank : Interactable
    {
        bool Done { get { return GameState.Flag("crank_day") == GameState.Day; } }
        public override string Prompt { get { return Done ? "看看發電機" : "輪到你搖發電機了"; } }

        public override void Interact(WorldPhase world)
        {
            world.FacePlayerToward(transform.position);
            if (Done) { world.ShowMsg("今天搖過了。燈亮著，明天再換你。", 2.5f); return; }
            TimingPanel.Open(world.transform, "搖發電機", "跟著節奏搖，搖三下，今天的燈就夠用了。", 3, 0.75f, gold =>
            {
                GameState.Flags["crank_day"] = GameState.Day;
                GameState.Storage["microbe"] += 3;
                Story.AddStat("got_microbe", 3);
                GameState.Reputation += 5 + gold * 2;
                world.Float(transform.position + Vector3.up * 1.6f, "燈亮了。發光微生物 +3　聲望 +" + (5 + gold * 2), Ui.Cyan);
            });
        }
    }

    public partial class WorldPhase
    {
        void AddAftermath()
        {
            int w = Endings.World;
            if (w == 0) return;
            if (w == Endings.Quiet && village != null) village.AddCrank();
            if (Village.Evening) return;
            var diner = FindDeep(map.transform, "House_diner");
            if (diner == null) return;
            var door = diner.GetComponentInChildren<DoorLink>(true);
            Vector2 at = door != null ? door.Point : (Vector2)diner.position;
            if (w == Endings.Menu) Stand("MarsFlag", "Objects/mars_flag", NearestReach(at + new Vector2(3.2f, -0.6f))).gameObject.AddComponent<MarsFlag>().range = 1.7f;
            if (w == Endings.Rain || w == Endings.Seat)
            {
                var ids = w == Endings.Rain ? new[] { "vil_mimi", "vil_shi", "vil_lulu", "elder", "vil_ayin", "vil_hui" } : new[] { "vil_mimi", "vil_shi", "vil_lulu" };
                for (int i = 0; i < ids.Length; i++)
                {
                    var v = Stand("Visitor_" + ids[i], "Chars/" + Visitor.Sprite(ids[i]) + "_0", NearestReach(at + new Vector2(-6f + i % 3 * 5.5f + i / 3 * 2.7f, -7.5f - (i % 2) * 2f - i / 3 * 3.5f))).gameObject.AddComponent<Visitor>();
                    v.id = ids[i];
                    v.range = 1.6f;
                }
            }
        }

        SpriteRenderer Stand(string name, string sprite, Vector2 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(map.transform, false);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WorldArt.Get(sprite);
            WorldArt.Sort(sr);
            return sr;
        }

        // ---------------------------------------------------------------- 下雨天

        readonly List<RectTransform> rainFx = new List<RectTransform>();
        float rainSnd;

        void BuildRain()
        {
            if (!Weather.IsRain || Village.Evening) return;
            var tint = Ui.Image(canvas.transform, "ui_white", new Color(0.12f, 0.22f, 0.42f, 0.22f));
            Ui.Stretch(tint.rectTransform);
            tint.raycastTarget = false;
            tint.transform.SetSiblingIndex(0);
            rainFx.Add(tint.rectTransform);
            for (int i = 0; i < 140; i++)
            {
                var d = Ui.Image(canvas.transform, "ui_white", new Color(0.75f, 0.88f, 1f, Random.Range(0.28f, 0.6f)));
                d.raycastTarget = false;
                Ui.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Random.Range(-700f, 700f), Random.Range(-380f, 380f)), new Vector2(2, Random.Range(14f, 24f)));
                d.transform.SetSiblingIndex(1);
                rainFx.Add(d.rectTransform);
            }
        }

        void UpdateRain()
        {
            if (rainFx.Count == 0) return;
            bool on = room == null;
            float w = ((RectTransform)canvas.transform).rect.width, h = ((RectTransform)canvas.transform).rect.height;
            for (int i = 0; i < rainFx.Count; i++)
            {
                rainFx[i].gameObject.SetActive(on);
                if (i == 0 || !on) continue;
                var p = rainFx[i].anchoredPosition;
                p += new Vector2(-70f, -820f - (i % 6) * 40f) * Time.deltaTime;
                if (p.y < -h / 2 - 20) p = new Vector2(Random.Range(-w / 2, w / 2 + 60), h / 2 + 20);
                rainFx[i].anchoredPosition = p;
            }
            rainSnd -= Time.deltaTime;
            if (on && rainSnd <= 0) { rainSnd = 1.3f; Sfx.Play("rain", 0.35f); }
        }
    }
}
