using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    public class FishDef
    {
        public string Id, Name, Place;
        public float Weight = 1f, Speed = 1f; // Speed＝魚亂跑的速度（越快越難）
    }

    /// <summary>
    /// 釣魚（v0.46，P2）：溫室池塘（池塘邊按 Q）和荒地冰池（按 E）。
    /// 小遊戲：按住空白鍵或滑鼠讓綠色框往上，放開就往下，把魚框在裡面，進度條滿了就釣到。
    /// 每次甩竿體力 -2；釣到給探勘經驗 +3。魚是新的食材，可以做 6 道魚料理，也可以送禮。
    /// </summary>
    public static class Fishing
    {
        public static readonly FishDef[] Fish =
        {
            new FishDef { Id = "redcarp", Name = "紅鱗鯉", Place = "pond", Weight = 3f, Speed = 0.8f },
            new FishDef { Id = "trout", Name = "溫室鱒", Place = "pond", Weight = 2f, Speed = 1.1f },
            new FishDef { Id = "koi", Name = "金鱗錦鯉", Place = "pond", Weight = 0.5f, Speed = 1.7f },
            new FishDef { Id = "icefin", Name = "冰鰭魚", Place = "ice", Weight = 3f, Speed = 1.0f },
            new FishDef { Id = "shrimp", Name = "霜蝦", Place = "ice", Weight = 2f, Speed = 1.3f },
            new FishDef { Id = "cod", Name = "晶鱈", Place = "ice", Weight = 0.5f, Speed = 1.9f },
        };

        public const int CastCost = 2;

        public static FishDef Roll(string place)
        {
            var list = Fish.Where(f => f.Place == place).ToList();
            float total = list.Sum(f => f.Weight), r = UnityEngine.Random.value * total;
            foreach (var f in list) { r -= f.Weight; if (r <= 0) return f; }
            return list[0];
        }

        public static string PlaceName(string place) { return place == "ice" ? "荒地冰池" : "溫室池塘"; }
    }

    /// <summary>荒地冰池的釣魚點（執行時放在冰池旁）。</summary>
    public class FishingSpot : Interactable
    {
        public string place = "ice";
        public override string Prompt { get { return "在" + Fishing.PlaceName(place) + "釣魚　<size=16>（體力 -" + Fishing.CastCost + "）</size>"; } }
        public override void Interact(WorldPhase world) { world.StartFishing(place); }
    }

    /// <summary>釣魚小遊戲。</summary>
    public class FishingGame : MonoBehaviour
    {
        public static bool IsOpen;
        public FishDef Target;
        public Action<FishDef> Done; // null＝跑掉了

        RectTransform zone, fish;
        Image progFill;
        Text status;
        float zonePos = 0.36f, zoneVel, fishPos = 0.5f, fishTarget = 0.5f, fishT, progress = 0.4f, bite;
        const float ZoneSize = 0.32f, BarH = 420f;
        bool hooked, finished;

        public static void Open(Transform parent, FishDef target, Action<FishDef> done)
        {
            var go = new GameObject("FishingGame");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<FishingGame>();
            g.Target = target;
            g.Done = done;
        }

        void Start()
        {
            IsOpen = true;
            ShopScreen.WorldOpen = true;
            bite = UnityEngine.Random.Range(0.8f, 2.2f);
            var cv = Ui.MakeCanvas(transform, 45);
            var panel = Ui.Image(cv.transform, "ui_panel");
            Ui.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(330, 0), new Vector2(240, 560));
            var bar = Ui.Image(panel.transform, "ui_white", new Color(0.1f, 0.25f, 0.45f, 1f));
            bar.sprite = null;
            Ui.Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-30, 10), new Vector2(70, BarH));
            var z = Ui.Image(bar.transform, "ui_white", new Color(0.4f, 1f, 0.5f, 0.55f));
            z.sprite = null;
            zone = z.rectTransform;
            zone.anchorMin = zone.anchorMax = new Vector2(0.5f, 0f);
            zone.pivot = new Vector2(0.5f, 0f);
            zone.sizeDelta = new Vector2(70, BarH * ZoneSize);
            var f = Ui.Image(bar.transform, Target.Id, null, false);
            fish = f.rectTransform;
            fish.anchorMin = fish.anchorMax = new Vector2(0.5f, 0f);
            fish.pivot = new Vector2(0.5f, 0.5f);
            fish.sizeDelta = new Vector2(54, 36);
            var pbg = Ui.Image(panel.transform, "ui_white", new Color(0, 0, 0, 0.6f));
            pbg.sprite = null;
            Ui.Place(pbg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(50, 10), new Vector2(22, BarH));
            progFill = Ui.Image(pbg.transform, "ui_white", new Color(1f, 0.82f, 0.3f, 1f));
            progFill.sprite = null;
            var pr = progFill.rectTransform;
            pr.anchorMin = new Vector2(0, 0); pr.anchorMax = new Vector2(1, 0); pr.pivot = new Vector2(0.5f, 0);
            pr.sizeDelta = new Vector2(0, 0);
            status = Ui.Label(panel.transform, "等魚上鉤……", 18, Ui.Cyan, true, TextAnchor.MiddleCenter);
            Ui.Place(status.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(220, 50));
            var tip = Ui.Label(panel.transform, "按住 " + Ui.Key("空白鍵") + " 或滑鼠\n框框往上", 14, new Color(1, 1, 1, 0.7f), true, TextAnchor.MiddleCenter);
            Ui.Place(tip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(220, 44));
            zone.gameObject.SetActive(false);
            fish.gameObject.SetActive(false);
            Sfx.Play("jump", 0.6f, 0.8f);
        }

        void Update()
        {
            if (finished) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            if (Keys.EscPressed) { Finish(false); return; }
            if (!hooked)
            {
                bite -= dt;
                if (bite <= 0)
                {
                    hooked = true;
                    zone.gameObject.SetActive(true);
                    fish.gameObject.SetActive(true);
                    status.text = Ui.Y("上鉤了！");
                    Sfx.Play("ding", 0.9f, 1.3f);
                }
                return;
            }
            // 魚：每隔一段時間換一個目標位置，速度看魚種
            fishT -= dt;
            if (fishT <= 0)
            {
                fishT = UnityEngine.Random.Range(0.4f, 1.3f) / Target.Speed;
                fishTarget = Mathf.Clamp01(fishPos + UnityEngine.Random.Range(-0.45f, 0.45f) * Target.Speed);
            }
            fishPos = Mathf.MoveTowards(fishPos, fishTarget, dt * 0.55f * Target.Speed);
            // 框框：按住往上、放開往下
            bool hold = Keys.Jump || Keys.MouseHeld;
            zoneVel += (hold ? 2.4f : -2.0f) * dt;
            zoneVel = Mathf.Clamp(zoneVel, -1.4f, 1.4f);
            zonePos += zoneVel * dt;
            if (zonePos < 0) { zonePos = 0; zoneVel = Mathf.Max(0, zoneVel) * 0.3f; }
            if (zonePos > 1 - ZoneSize) { zonePos = 1 - ZoneSize; zoneVel = Mathf.Min(0, zoneVel) * 0.3f; }
            bool inside = fishPos >= zonePos && fishPos <= zonePos + ZoneSize;
            progress += (inside ? 0.34f : -0.16f) * dt; // 框住就漲、跑掉就慢慢掉
            zone.anchoredPosition = new Vector2(0, zonePos * BarH);
            fish.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 9f) * 3f, fishPos * BarH);
            progFill.rectTransform.sizeDelta = new Vector2(0, Mathf.Clamp01(progress) * BarH);
            status.text = inside ? Ui.Y("拉住它！") : "<color=#ff8a7a>快跑掉了！</color>";
            if (progress >= 1f) Finish(true);
            else if (progress <= 0f) Finish(false);
        }

        void Finish(bool caught)
        {
            finished = true;
            var d = Done;
            var t = Target;
            Menus.ClosedFrame = Time.frameCount;
            Destroy(gameObject);
            if (d != null) d(caught ? t : null);
        }

        void OnDestroy() { IsOpen = false; ShopScreen.WorldOpen = false; }
    }
}
