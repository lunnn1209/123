using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.71 第 9、10 章的地表任務：
    /// - 沙暴的陣風：起風前會先提醒，風來的時候會把人推走、把還沒點好的燈吹熄。
    /// - 風暴裡的燈：按住 E 點 6 盞防風燈。
    /// - 開進沙暴：探勘車一次載 2 個人，把南邊的 6 個人分趟載回南門；沒電會變慢，回起點就充滿。
    /// - 代表團的問題：帶 3 位代表逛 4 站，每一站回答一個問題。
    /// </summary>
    public partial class WorldPhase
    {
        // ================================================================ 陣風

        const float GUST_EVERY = 6.2f, GUST_WARN = 1.1f, GUST_LEN = 1.5f, GUST_PUSH = 2.4f;
        float gustT;
        Vector2 gustVel;
        readonly List<RectTransform> stormFx = new List<RectTransform>();
        Image stormTint;

        /// <summary>現在的任務是在沙暴裡進行的嗎？</summary>
        bool StormQuest { get { var d = FieldTasks.Current; return !Village.Evening && d != null && (d.Key == "stormlamp" || d.Key == "convoy" || d.Key == "dig"); } }
        bool Gusting { get { return gustVel.sqrMagnitude > 0.01f; } }
        bool GustSoon { get { return gustT > GUST_EVERY - GUST_WARN && !Gusting; } }

        void UpdateStorm()
        {
            bool on = StormQuest && room == null;
            BuildStormFx(on);
            if (!on) { gustVel = Vector2.zero; gustT = 0; return; }
            float before = gustT;
            gustT += Time.deltaTime;
            if (before <= GUST_EVERY - GUST_WARN && gustT > GUST_EVERY - GUST_WARN) Sfx.Play("jet", 0.5f, 0.5f);
            if (gustT >= GUST_EVERY + GUST_LEN) gustT = 0;
            // 站在燈旁邊不會被推走（燈會擋風）
            bool shelter = field.Any(f => f != null && f.kind == FieldSpot.Kind.StormLamp && f.done && Vector2.Distance(f.transform.position, PlayerFeet) < 2.2f);
            gustVel = gustT >= GUST_EVERY && !shelter ? new Vector2(GUST_PUSH, -0.5f) * (driving ? 0.7f : lampNow != null ? 0.3f : 1f) : Vector2.zero; // 抓著燈柱就比較站得穩
            float w = ((RectTransform)canvas.transform).rect.width, h = ((RectTransform)canvas.transform).rect.height;
            float sp = gustT >= GUST_EVERY ? 1500f : GustSoon ? 620f : 300f;
            for (int i = 0; i < stormFx.Count; i++)
            {
                var d = stormFx[i];
                var p = d.anchoredPosition;
                p.x += sp * (0.7f + (i % 5) * 0.15f) * Time.deltaTime;
                p.y -= sp * 0.12f * Time.deltaTime;
                if (p.x > w / 2 + 40 || p.y < -h / 2 - 20) p = new Vector2(-w / 2 - Random.Range(20f, 200f), Random.Range(-h / 2, h / 2 + 80f));
                d.anchoredPosition = p;
                d.sizeDelta = new Vector2(gustT >= GUST_EVERY ? 46f : 14f, 3f);
            }
            if (stormTint != null) stormTint.color = new Color(0.62f, 0.3f, 0.12f, gustT >= GUST_EVERY ? 0.40f : 0.27f);
        }

        void BuildStormFx(bool on)
        {
            if (on && stormTint == null)
            {
                stormTint = Ui.Image(canvas.transform, "ui_white", new Color(0.62f, 0.3f, 0.12f, 0.27f));
                Ui.Stretch(stormTint.rectTransform);
                stormTint.raycastTarget = false;
                stormTint.transform.SetSiblingIndex(0);
                for (int i = 0; i < 70; i++)
                {
                    var d = Ui.Image(canvas.transform, "ui_white", new Color(1f, 0.78f, 0.55f, Random.Range(0.25f, 0.6f)));
                    d.raycastTarget = false;
                    Ui.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Random.Range(-700f, 700f), Random.Range(-380f, 380f)), new Vector2(14, 3));
                    d.transform.SetSiblingIndex(1);
                    stormFx.Add(d.rectTransform);
                }
            }
            if (stormTint == null || stormTint.gameObject.activeSelf == on) return;
            stormTint.gameObject.SetActive(on);
            foreach (var d in stormFx) d.gameObject.SetActive(on);
        }

        // ================================================================ 風暴裡的燈

        const float LAMP_NEED = 1.8f;
        float lampT;
        FieldSpot lampNow;

        void UpdateStormLamps()
        {
            var f = focus as FieldSpot;
            if (f == null || f.kind != FieldSpot.Kind.StormLamp || !f.Available || !Keys.Use || GameManager.Blocked) { lampT = 0; lampNow = null; return; }
            if (f != lampNow) { lampNow = f; lampT = 0; }
            moveInput = Vector2.zero;
            if (Gusting)
            {
                if (lampT > 0.3f) { Sfx.Play("angry", 0.4f, 1.3f); ShowMsg("火被風吹熄了！等風停下來再點。", 2f); }
                lampT = 0;
                return;
            }
            lampT += Time.deltaTime;
            Sfx.Play("torch", 0.25f, 1f + lampT * 0.2f, 0.4f);
            if (lampT < LAMP_NEED) return;
            lampT = 0;
            FieldTasks.MarkDone("stormlamp", f.index);
            Story.AddStat("stormlamp");
            f.GetComponent<SpriteRenderer>().sprite = WorldArt.Get("Objects/stormlamp_on");
            AddLampGlow(f.transform);
            Sfx.Play("goal", 0.7f, 1f + f.index * 0.04f);
            Float(f.transform.position + Vector3.up * 1.6f, "點亮了！", Ui.Yellow);
            Finish(f, false);
        }

        /// <summary>讀檔或隔天回來：已經點亮的燈繼續亮著。</summary>
        void RelightLamps(List<Vector2> ps)
        {
            for (int i = 0; i < ps.Count; i++)
            {
                if (!FieldTasks.IsDone("stormlamp", i)) continue;
                var f = AddSpot(FieldSpot.Kind.StormLamp, i, ps[i], "Objects/stormlamp_on");
                f.done = true;
                AddLampGlow(f.transform);
            }
        }

        static void AddLampGlow(Transform lamp)
        {
            var g = new GameObject("Glow");
            g.transform.SetParent(lamp, false);
            g.transform.localPosition = new Vector3(0, -1.5f, 0); // 圖的原點在底部、4 格寬
            g.transform.localScale = Vector3.one * 1.3f;
            var sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = WorldArt.Get("Objects/vil_glow");
            sr.color = new Color(1f, 0.82f, 0.45f, 0.55f);
            sr.sortingOrder = 4000;
        }

        string StormText()
        {
            string wind = Gusting ? "<color=#ff8a6a>起風了！</color>" : GustSoon ? "<color=#ffd24a>要起風了……</color>" : "";
            if (driving) return ConvoyText() + (wind != "" ? "　" + wind : "");
            if (lampT > 0) { int b = Mathf.Clamp(Mathf.FloorToInt(lampT / LAMP_NEED * 6f), 0, 6); return "點燈　" + Ui.Y(new string('■', b)) + "<color=#4a5468>" + new string('□', 6 - b) + "</color>"; }
            var d = FieldTasks.Current;
            if (d == null) return wind;
            if (d.Key == "dig") return TextScript() + (wind != "" ? "　" + wind : ""); // v0.78
            if (d.Key == "convoy") return "上車的地方　" + (carSpot != null ? Direction(carSpot.transform.position) : "") + (wind != "" ? "　" + wind : "");
            var near = field.Where(f => f != null && f.IsQuest && !f.done).OrderBy(f => Vector2.Distance(f.transform.position, PlayerFeet)).FirstOrDefault();
            return (near != null ? "最近的燈　" + Direction(near.transform.position) : "") + (wind != "" ? "　" + wind : "");
        }

        // ================================================================ 開進沙暴：載人

        const int SEATS = 2, CONVOY = 6;
        const float BATTERY = 55f;
        bool driving;
        int convoyEnd = -1;
        float battery;
        FieldSpot carSpot;
        readonly List<FieldSpot> riders = new List<FieldSpot>();

        void AddConvoyCar()
        {
            var at = PickSpots(1, GameState.Slot * 53 + 9, 1f, new Rect(28, 12, 16, 8), FieldTasks.South);
            carSpot = AddSpot(FieldSpot.Kind.RaceStart, 99, at.Count > 0 ? at[0] : PlayerFeet, "Objects/rover");
        }

        void StartConvoy(FieldSpot f)
        {
            driving = true;
            battery = BATTERY;
            riders.Clear();
            RallyOn(true);
            f.GetComponent<SpriteRenderer>().enabled = false;
            Sfx.Play("machine", 0.8f);
            ShowMsg("開車靠近就會有人上車，一次最多 " + SEATS + " 個。坐滿了就載回起點。" + Ui.Key("E") + " 下車。", 5f);
        }

        void EndConvoy()
        {
            driving = false;
            convoyEnd = Time.frameCount; // 同一下 E 不要又上車
            raceMult = 1f;
            RallyOn(false);
            foreach (var r in riders) if (r != null) r.gameObject.SetActive(true); // 沒載到的人留在原地
            riders.Clear();
            if (carSpot != null && carSpot.gameObject != null) carSpot.GetComponent<SpriteRenderer>().enabled = true;
        }

        void UpdateConvoy()
        {
            if (!driving) return;
            if (room != null || carSpot == null || FieldTasks.Current == null || FieldTasks.Current.Key != "convoy") { EndConvoy(); return; }
            focus = null;
            UpdateRallyCar();
            Vector2 home = carSpot.transform.position;
            float dHome = Vector2.Distance(PlayerFeet, home);
            if (moveInput.sqrMagnitude > 0.01f) battery = Mathf.Max(0, battery - Time.deltaTime);
            raceMult = battery > 0 ? 2.1f : 0.9f;
            if (riders.Count < SEATS)
                foreach (var f in field.Where(x => x != null && x.kind == FieldSpot.Kind.Stranded && !x.done && x.gameObject.activeSelf).ToList())
                {
                    if (riders.Count >= SEATS || Vector2.Distance(f.transform.position, PlayerFeet) > 2.0f) continue;
                    riders.Add(f);
                    f.gameObject.SetActive(false);
                    Sfx.Play("ding", 0.8f, 1.1f);
                    Float((Vector3)PlayerFeet + Vector3.up * 2.2f, "上車了！" + riders.Count + "／" + SEATS, Ui.Cyan);
                    ShowMsg(StrandedSays[f.index % StrandedSays.Length], 3f);
                }
            if (dHome < 3.2f)
            {
                if (battery < BATTERY - 2f) { battery = BATTERY; Sfx.Play("machine", 0.6f, 1.3f); Float((Vector3)PlayerFeet + Vector3.up * 2.2f, "充飽電了", Ui.Yellow); }
                if (riders.Count > 0)
                {
                    foreach (var r in riders)
                    {
                        FieldTasks.MarkDone("convoy", r.index);
                        Story.AddStat("convoy");
                        r.done = true;
                        field.Remove(r);
                        Destroy(r.gameObject);
                    }
                    GameState.Reputation += 3 * riders.Count;
                    Float((Vector3)home + Vector3.up * 2.4f, riders.Count + " 個人平安回來了！", Ui.Cyan);
                    riders.Clear();
                    Sfx.Play("goal");
                    if (Enumerable.Range(0, CONVOY).All(i => FieldTasks.IsDone("convoy", i))) { carSpot.done = true; EndConvoy(); }
                    Story.Tick();
                    return;
                }
            }
            if (Keys.UsePressed) EndConvoy();
        }

        static readonly string[] StrandedSays =
        {
            "「你是……對面那間店的？」他愣了一下，還是上了車。",
            "「公司說會派人來。我們等了兩天。」",
            "「車上有股湯的味道。……是你身上的嗎？」",
            "「我的工作證還要戴著嗎？……算了，不戴了。」",
            "「維克多先生也在外面。他把最後一輛車讓給我們了。」",
            "「謝謝。真的。……我以前還投訴過你們的招牌太亮。」",
        };

        string ConvoyText()
        {
            int b = Mathf.CeilToInt(battery / BATTERY * 5f);
            string s = "車上 " + riders.Count + "／" + SEATS + "　電力 " + (battery > 0 ? Ui.C(new string('■', b)) + "<color=#4a5468>" + new string('□', 5 - b) + "</color>" : "<color=#ff8a6a>沒電了，慢慢開</color>");
            var near = field.Where(f => f != null && f.kind == FieldSpot.Kind.Stranded && !f.done && f.gameObject.activeSelf).OrderBy(f => Vector2.Distance(f.transform.position, PlayerFeet)).FirstOrDefault();
            if (riders.Count >= SEATS || near == null) return s + "　" + Ui.Y("載回起點 ") + Direction(carSpot.transform.position);
            return s + "　求救燈 " + Direction(near.transform.position);
        }

        // ================================================================ 代表團的問題

        static readonly string[] GuideFolk = { "deleg_0", "deleg_1", "deleg_2" };
        static readonly string[] GuidePlace = { "接駁探測車", "宿舍", "溫室農場", "火星餐館" };

        void VisitGuideStop(FieldSpot f, System.Action done)
        {
            switch (f.index)
            {
                case 0:
                    AddTourFolk();
                    DialogueBox.Play(new[]
                    {
                        N("三個人站在接駁車旁邊。他們的鞋子很乾淨。"),
                        L("deleg", "你就是主廚？我以為會更高一點。"),
                        L("deleg", "先帶我去看大家睡覺的地方。"),
                    }, done);
                    break;
                case 1:
                    EventActions.Ask("deleg", "他們為什麼不回地球？", new[] { "因為這裡有事要做", "你可以自己問他們", "其實我也常常在想" }, c =>
                    {
                        if (c == 1) { GameState.Reputation += 20; DialogueBox.Play(new[] { L("deleg", "有事要做。……我的辦公室裡，已經很久沒有人這樣說話了。"), N("<color=#ffd24a>聲望 +20</color>") }, done); }
                        else if (c == 2) { GameState.Reputation += 30; DialogueBox.Play(new[] { N("他真的去敲了門。出來的時候，手上多了一袋馬鈴薯。"), L("deleg", "……他們叫我帶回去種。"), N("<color=#ffd24a>聲望 +30</color>") }, done); }
                        else { GameState.Reputation += 20; DialogueBox.Play(new[] { L("deleg", "謝謝你說實話。大部分的人看到我，都會先準備好答案。"), N("<color=#ffd24a>聲望 +20</color>") }, done); }
                    }, N("宿舍的牆壁很薄，聽得到隔壁在唱歌。"), L("deleg", "一個房間住四個人。外面吹了十幾天的沙暴。"));
                    break;
                case 2:
                    EventActions.Ask("deleg", "交給公司管理的話，產量可以變成三倍。你反對嗎？", new[] { "三倍的什麼？我們種的是自己要吃的", "不反對，可是味道會不見", "那小禾要做什麼？" }, c =>
                    {
                        if (c == 1) { GameState.Reputation += 30; DialogueBox.Play(new[] { L("deleg", "……三倍的什麼。這句話我可以寫進報告嗎？"), N("<color=#ffd24a>聲望 +30</color>") }, done); }
                        else if (c == 2) { GameState.Storage["tomato"] += 6; DialogueBox.Play(new[] { N("團長摘了一顆番茄，咬了一口，汁滴在他乾淨的鞋子上。"), L("deleg", "……我懂了。"), N("<color=#ffd24a>紅土番茄 ×6</color>") }, done); }
                        else { GameState.Reputation += 20; DialogueBox.Play(new[] { N("小禾從葉子後面探出頭，發現大家都在看她，又縮了回去。"), L("deleg", "公司的表格裡，沒有「小禾」這一格。……我會加上去。"), N("<color=#ffd24a>聲望 +20</color>") }, done); }
                    }, L("deleg", "玻璃罩外面是紅色的，裡面是綠色的。照片上看不出來是真的。"));
                    break;
                default:
                    EventActions.Ask("deleg", "最後一個問題。這間店，賠過錢嗎？", new[] { "賠過。沙暴那幾天，都沒有收錢", "沒有，我很會算", "我沒有在算" }, c =>
                    {
                        if (c == 1) { GameState.Reputation += 40; DialogueBox.Play(new[] { L("deleg", "我看過你們的帳本。那幾天寫的是「請客」。"), L("deleg", "晚宴我會準時到。……有馬鈴薯泥嗎？"), N("<color=#ffd24a>聲望 +40</color>") }, done); }
                        else if (c == 2) { DialogueBox.Play(new[] { L("kettle", "嗶！主廚說謊！沙暴那幾天都沒有收錢！小鍋的帳本有寫！"), L("deleg", "……晚宴我會準時到。有馬鈴薯泥嗎？"), }, done); }
                        else { GameState.Reputation += 20; DialogueBox.Play(new[] { L("kettle", "嗶。所以都是小鍋在算！"), L("deleg", "晚宴我會準時到。……有馬鈴薯泥嗎？"), N("<color=#ffd24a>聲望 +20</color>") }, done); }
                    }, N("團長在門口停下來，抬頭看了招牌很久。"));
                    break;
            }
        }
    }

    /// <summary>第 10 章「大家怎麼想」：聽 8 位居民說他們想要什麼樣的火星。三種想法剛好對應三個結局。</summary>
    public static class Voices
    {
        public static readonly Dictionary<string, string> Says = new Dictionary<string, string>
        {
            { "farmer", "如果火星變暖，就不用溫室了。種子可以直接種在地上，淋真的雨。……我好想看。" },
            { "kid", "老師說，地球的水會從天上掉下來！火星也可以嗎？可以嗎？" },
            { "miner", "我聽了它這麼久。……它很累。讓它睡吧。" },
            { "scientist", "我應該說「叫醒它」，論文會很精彩。可是錄音我聽了一百遍，它聽起來……像在打瞌睡。" },
            { "chef", "哼，要是給地球公司管，菜單就得先送審。那我寧願去挖礦！" },
            { "traveler", "我看過十二顆星球。只有這一顆，是大家自己一間一間蓋起來的。別交給別人。" },
            { "officer", "公司的立場是接管。……以上是公司的立場。我的立場是，我想在這裡退休。" },
            { "mechanic", "誰來管都可以，只要他修過東西。沒修過東西的人，一來就會說要全部換新的。" },
            { "alien", "長老說家在上面，石伯說家在下面。咕嚕覺得，家在有湯的地方。" },
            { "bot", "叮咚！投票結果：叮咚想留下來！理由：朋友都在這裡！" },
        };
        /// <summary>v0.78：要一個一個找居民說話的任務都走這裡（大家怎麼想、連署、每個人帶一樣）。</summary>
        public static Dictionary<string, string> Table
        {
            get
            {
                if (Story.AllDone || Story.State != 1) return null;
                return Story.Current.Key == "voice" ? Says : MoreTalk.Get(Story.Current.Key);
            }
        }
        public static string PromptFor(string name) { var k = Story.Current == null ? "" : Story.Current.Key; return k == "petition" ? "請" + name + "簽名" : k == "bring" ? "跟" + name + "拿東西" : "聽聽" + name + "怎麼想"; }
        public static bool Active { get { return Table != null; } }
        public static bool Wanted(string townId) { return Active && Table.ContainsKey(townId) && !FieldTasks.IsDone(Story.Current.Key + "_" + townId, 0); }
        public static void Hear(string townId)
        {
            string key = Story.Current.Key;
            FieldTasks.MarkDone(key + "_" + townId, 0);
            Story.AddStat(key);
            Story.Tick();
            Sfx.Play("goal", 0.7f);
        }
    }
}
