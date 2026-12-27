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
    /// <summary>
    /// 冰層聲納釣（v0.57，取代原本「框框追魚」的釣魚小遊戲）：
    /// 1. 聲納定位：掃描線一圈一圈轉，魚的光點出現時按空白鍵放鉤（對準了才會上鉤，失手 3 次魚就游走）。
    /// 2. 張力收線：按住空白鍵收線，進度只有在張力落在綠色安全區時才會漲；
    ///    魚會突然衝刺讓張力暴增，超過頂端線就斷；放太鬆太久魚會脫鉤。
    /// </summary>
    public class FishingGame : MonoBehaviour
    {
        public static bool IsOpen;
        public FishDef Target;
        public Action<FishDef> Done; // null＝跑掉了

        // 聲納
        RectTransform sweep, blip;
        Image blipDot;
        float sweepAngle, blipAngle, blipShow;
        int misses;
        // 張力
        RectTransform tensionMark, fishIcon;
        Image progFill, safeBand;
        GameObject sonarGo, reelGo;
        Text status;
        float tension = 0.45f, progress, slack, surge, surgeT = 1.5f;
        const float SafeLo = 0.35f, SafeHi = 0.78f, GaugeH = 360f;
        bool hooked, finished;

        public static void Open(Transform parent, FishDef target, Action<FishDef> done)
        {
            var go = new GameObject("FishingGame");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<FishingGame>();
            g.Target = target;
            g.Done = done;
        }

        static Image Plain(Transform p, Color c)
        {
            var im = Ui.Image(p, "ui_white", c);
            im.sprite = null;
            im.raycastTarget = false;
            return im;
        }

        void Start()
        {
            IsOpen = true;
            ShopScreen.WorldOpen = true;
            var cv = Ui.MakeCanvas(transform, 45);
            var panel = Ui.Image(cv.transform, "ui_panel");
            Ui.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(330, 0), new Vector2(300, 560));
            status = Ui.Label(panel.transform, "", 18, Ui.Cyan, true, TextAnchor.MiddleCenter);
            Ui.Place(status.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(270, 54));
            var title = Ui.Label(panel.transform, "冰層聲納釣", 20, Ui.Yellow, false, TextAnchor.MiddleCenter);
            Ui.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(260, 30));

            // ---- 第 1 段：聲納（圓形螢幕＋旋轉掃描線＋魚的光點）
            sonarGo = new GameObject("sonar", typeof(RectTransform));
            sonarGo.transform.SetParent(panel.transform, false);
            var disc = Ui.Image(sonarGo.transform, "fish_sonar", null, false);
            disc.raycastTarget = false;
            Ui.Place(disc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(240, 240));
            var sw = Plain(disc.transform, new Color(0.45f, 1f, 0.75f, 0.85f));
            sweep = sw.rectTransform;
            sweep.anchorMin = sweep.anchorMax = new Vector2(0.5f, 0.5f);
            sweep.pivot = new Vector2(0.5f, 0f);
            sweep.sizeDelta = new Vector2(4, 112);
            var bp = Ui.Image(disc.transform, Target.Id, null, false);
            bp.raycastTarget = false;
            blip = bp.rectTransform;
            blip.anchorMin = blip.anchorMax = new Vector2(0.5f, 0.5f);
            blip.sizeDelta = new Vector2(48, 32);
            // v0.81：魚底下加一個綠色光點，掃過之後也看得到大概在哪
            var dt = Ui.Image(blip, "fish_blip", null, false);
            dt.raycastTarget = false;
            Ui.Place(dt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60));
            blipDot = dt;
            var stip = Ui.Label(sonarGo.transform, "掃描線掃到魚的時候按 " + Ui.Key("空白鍵") + " 放鉤", 15, new Color(1, 1, 1, 0.8f), true, TextAnchor.MiddleCenter);
            Ui.Place(stip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(260, 40));
            NewBlip();

            // ---- 第 2 段：張力計（直的）＋收線進度（橫的）
            reelGo = new GameObject("reel", typeof(RectTransform));
            reelGo.transform.SetParent(panel.transform, false);
            var gauge = Plain(reelGo.transform, new Color(0.08f, 0.12f, 0.2f, 1f));
            Ui.Place(gauge.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-60, 20), new Vector2(46, GaugeH));
            var danger = Plain(gauge.transform, new Color(0.9f, 0.25f, 0.2f, 0.75f));
            Ui.Place(danger.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(46, GaugeH * 0.1f));
            safeBand = Plain(gauge.transform, new Color(0.35f, 0.95f, 0.5f, 0.45f));
            Ui.Place(safeBand.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, GaugeH * SafeLo), new Vector2(46, GaugeH * (SafeHi - SafeLo)));
            var tm = Plain(gauge.transform, Color.white);
            tensionMark = tm.rectTransform;
            tensionMark.anchorMin = tensionMark.anchorMax = new Vector2(0.5f, 0f);
            tensionMark.sizeDelta = new Vector2(62, 6);
            var gl = Ui.Label(reelGo.transform, "張力", 15, new Color(1, 1, 1, 0.8f), false, TextAnchor.MiddleCenter);
            Ui.Place(gl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-60, -175), new Vector2(80, 24));
            var pbg = Plain(reelGo.transform, new Color(0, 0, 0, 0.6f));
            Ui.Place(pbg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(50, 20), new Vector2(28, GaugeH));
            progFill = Plain(pbg.transform, new Color(1f, 0.82f, 0.3f, 1f));
            var pr = progFill.rectTransform;
            pr.anchorMin = new Vector2(0, 0); pr.anchorMax = new Vector2(1, 0); pr.pivot = new Vector2(0.5f, 0);
            pr.sizeDelta = Vector2.zero;
            var fi = Ui.Image(reelGo.transform, Target.Id, null, false);
            fi.raycastTarget = false;
            fishIcon = fi.rectTransform;
            Ui.Place(fishIcon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(50, 220), new Vector2(54, 36));
            var rtip = Ui.Label(reelGo.transform, "按住 " + Ui.Key("空白鍵") + " 收線\n張力在綠色區才收得動", 14, new Color(1, 1, 1, 0.8f), true, TextAnchor.MiddleCenter);
            Ui.Place(rtip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -205), new Vector2(270, 40));
            reelGo.SetActive(false);
            status.text = "聲納搜尋中……";
            Sfx.Play("jump", 0.6f, 0.8f);
        }

        void NewBlip()
        {
            blipAngle = UnityEngine.Random.Range(0f, 360f);
            float r = UnityEngine.Random.Range(45f, 95f);
            float a = blipAngle * Mathf.Deg2Rad;
            blip.anchoredPosition = new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r); // 0 度＝正上方，順時針
            blipShow = 0;
        }

        float age;
        void Update()
        {
            if (finished) return;
            age += Time.unscaledDeltaTime;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            if (Keys.EscPressed) { Finish(false); return; }
            if (!hooked) { UpdateSonar(dt); return; }
            UpdateReel(dt);
        }

        void UpdateSonar(float dt)
        {
            sweepAngle = (sweepAngle + dt * (120f + 30f * Target.Speed)) % 360f;
            sweep.localRotation = Quaternion.Euler(0, 0, -sweepAngle);
            float diff = Mathf.Abs(Mathf.DeltaAngle(sweepAngle, blipAngle));
            if (diff < 6f) blipShow = 1f; // 掃到才亮，之後慢慢暗掉
            blipShow = Mathf.Max(0, blipShow - dt * 0.9f);
            blip.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.15f + 0.85f * blipShow);
            blipDot.color = new Color(1f, 1f, 1f, 0.45f + 0.55f * blipShow);
            blipDot.transform.localScale = Vector3.one * (diff < 40f ? 1.25f : 0.9f + 0.1f * Mathf.Sin(age * 6f)); // 快掃到了：光點變大
            bool press = (Keys.ActionPressed || Keys.MouseDown) && age > 0.35f; // 開啟那一下的按鍵不算
            if (!press) return;
            float window = 28f - Target.Speed * 5f; // 越快的魚越難對準
            if (diff <= window)
            {
                hooked = true;
                sonarGo.SetActive(false);
                reelGo.SetActive(true);
                status.text = Ui.Y("上鉤了！") + "按住收線";
                Sfx.Play("ding", 0.9f, 1.3f);
                return;
            }
            misses++;
            Sfx.Play("angry", 0.4f, 1.3f);
            if (misses >= 3) { status.text = "<color=#ff8a7a>魚被驚動游走了……</color>"; Finish(false); return; }
            status.text = "<color=#ff8a7a>沒對準！</color>還有 " + (3 - misses) + " 次機會";
            NewBlip();
        }

        void UpdateReel(float dt)
        {
            bool hold = Keys.Jump || Keys.MouseHeld;
            // 魚的衝刺：每隔一段時間猛拉一下
            surgeT -= dt;
            if (surgeT <= 0)
            {
                surge = UnityEngine.Random.Range(0.18f, 0.38f) * Target.Speed;
                surgeT = UnityEngine.Random.Range(1.0f, 2.4f) / Target.Speed;
            }
            float pull = surge * dt * 2.2f;
            surge = Mathf.Max(0, surge - pull);
            tension += pull + (hold ? 0.5f : -0.85f) * dt;
            tension = Mathf.Max(0, tension);
            bool safe = tension >= SafeLo && tension <= SafeHi;
            if (hold && safe) progress += 0.24f * dt;
            else if (hold) progress += 0.05f * dt;
            slack = tension < 0.15f ? slack + dt : 0;
            tensionMark.anchoredPosition = new Vector2(0, Mathf.Clamp01(tension) * GaugeH);
            progFill.rectTransform.sizeDelta = new Vector2(0, Mathf.Clamp01(progress) * GaugeH);
            fishIcon.anchoredPosition = new Vector2(50 + Mathf.Sin(Time.unscaledTime * 18f) * surge * 10f, 220);
            if (tension >= 1f) { status.text = "<color=#ff8a7a>線斷了！</color>"; Finish(false); return; }
            if (slack > 1.6f) { status.text = "<color=#ff8a7a>線太鬆，魚脫鉤了……</color>"; Finish(false); return; }
            status.text = tension > SafeHi ? "<color=#ff8a7a>太緊了！放鬆一下</color>" : tension < SafeLo ? "<color=#9ad8ff>太鬆了，收線！</color>" : Ui.Y("就是這樣，慢慢收！");
            if (progress >= 1f) Finish(true);
        }

        void Finish(bool caught)
        {
            finished = true;
            var d = Done;
            var t = Target;
            Menus.ClosedFrame = Time.frameCount;
            if (!caught) // v0.81：失敗的原因用大字寫清楚，多停一下
            {
                Sfx.Play("angry", 0.6f, 0.8f);
                var shade = Ui.Image(status.transform.parent, "ui_header");
                Ui.Place(shade.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(284, 120));
                Ui.Stretch(Ui.Label(shade.transform, "魚跑掉了\n<size=18>" + (status.text == "" ? "再試一次吧" : status.text) + "</size>", 28, Ui.Yellow, true, TextAnchor.MiddleCenter).rectTransform, 10, 10, 8, 8);
                status.text = "";
            }
            Destroy(gameObject, caught ? 0f : 1.8f);
            if (d != null) d(caught ? t : null);
        }

        void OnDestroy() { IsOpen = false; ShopScreen.WorldOpen = false; }
    }
}
