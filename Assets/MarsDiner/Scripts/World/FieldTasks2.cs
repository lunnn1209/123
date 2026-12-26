using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>偷拍無人機（第 8 章）：在殖民地上空飄來飄去，靠近就飛走；飛一段會停下來對焦，那時候才抓得到。</summary>
    public class SpyDrone : MonoBehaviour
    {
        SpriteRenderer sr;
        Vector2 target;
        float runT, focusT, t;

        void Awake() { sr = GetComponent<SpriteRenderer>(); target = transform.position; t = Random.value * 5f; }

        void Update()
        {
            var w = WorldPhase.Current;
            if (w == null || GameManager.Blocked || !w.HasPlayer) return;
            t += Time.deltaTime;
            bool focus = focusT > 0;
            sr.sprite = WorldArt.Get("Objects/spydrone_" + (focus ? 2 : (int)(t * 12f) % 2));
            sr.sortingOrder = WorldArt.Order(transform.position.y) + 40;
            if (focus) { focusT -= Time.deltaTime; return; }
            Vector2 pos = transform.position;
            bool near = !w.PlayerIndoors && Vector2.Distance(pos, w.PlayerFeet) < 4f;
            if (Vector2.Distance(pos, target) < 0.15f || (near && Vector2.Dot(target - pos, w.PlayerFeet - pos) > 0)) Pick(w, near);
            var np = Vector2.MoveTowards(pos, target, (near ? 6.6f : 1.8f) * Time.deltaTime);
            if (Mathf.Abs(np.x - pos.x) > 0.001f) sr.flipX = np.x < pos.x;
            transform.position = np;
            if (!near) { runT = Mathf.Max(0, runT - Time.deltaTime); return; }
            runT += Time.deltaTime;
            if (runT < 1.3f) return;
            runT = 0;
            focusT = 1.5f;
            w.Bark(transform, "喀嚓。", 1.1f);
        }

        /// <summary>會飛，所以不管牆壁；只是不能飛出殖民地，也要停在玩家走得到的格子上。</summary>
        void Pick(WorldPhase w, bool flee)
        {
            Vector2 pos = transform.position, best = pos;
            float bs = -99f;
            for (int k = 0; k < 20; k++)
            {
                var p = pos + Random.insideUnitCircle.normalized * (flee ? 6f : 3.5f);
                if (!FieldTasks.Inside.Contains(p) || !w.Reachable(p)) continue;
                float s = flee ? Vector2.Distance(p, w.PlayerFeet) : Random.value;
                if (s > bs) { bs = s; best = p; }
            }
            target = best;
        }
    }

    public partial class WorldPhase
    {
        /// <summary>這個位置所在的格子，從著陸艙走得到。</summary>
        public bool Reachable(Vector2 p) { return Reach().Contains(map.WorldToCell(p)); }

        // ================================================================ 第 6 章：探勘車試駕

        bool rally;
        SpriteRenderer rallyCar;
        float rallyDust;

        void RallyOn(bool on)
        {
            if (player == null) return;
            if (on && rallyCar == null)
            {
                var go = new GameObject("RallyCar");
                go.transform.SetParent(player.transform, false);
                go.transform.localScale = Vector3.one * 0.85f;
                rallyCar = go.AddComponent<SpriteRenderer>();
                rallyCar.sprite = WorldArt.Get("Objects/rover");
            }
            if (rallyCar != null) rallyCar.gameObject.SetActive(on);
            player.enabled = !on;
        }

        void UpdateRally() { if (rally) UpdateRallyCar(); }

        void UpdateRallyCar()
        {
            if (rallyCar == null || !rallyCar.gameObject.activeSelf) return;
            if (Mathf.Abs(moveInput.x) > 0.1f) rallyCar.flipX = moveInput.x > 0; // 圖是朝左的
            rallyCar.sortingOrder = WorldArt.Order(PlayerFeet.y);
            bool go = moveInput.sqrMagnitude > 0.01f;
            rallyCar.transform.localPosition = new Vector3(0, go ? Mathf.Abs(Mathf.Sin(Time.time * 22f)) * 0.05f : 0, 0);
            rallyDust -= Time.deltaTime;
            if (!go || rallyDust > 0) return;
            rallyDust = 0.11f;
            Juice.Debris(transform, (Vector3)(PlayerFeet - moveInput.normalized * 0.8f), GameState.Hex("#d98452"), 2, 0.14f, 1.6f);
        }

        // ================================================================ 第 7 章：帶晶語族的孩子曬太陽

        static string TourKey { get { var d = FieldTasks.Current; return d != null && d.Key == "guide" ? "guide" : "tour"; } } // v0.71 代表團也走這一套
        static string[] TourFolk { get { return TourKey == "guide" ? GuideFolk : KidFolk; } }
        static readonly string[] KidFolk = { "vil_mimi", "vil_guang", "vil_stone" };
        static readonly string[] TourPlace = { "咕嚕的密道", "溫室農場", "學校", "火星餐館" };

        /// <summary>第 n 站的位置：建築門口附近走得到的格子；那棟沒蓋就在廣場找一格。</summary>
        Vector2 TourPoint(int n)
        {
            return DoorSpot((TourKey == "guide" ? new[] { "RoverShuttle", "Dorm_2", "House_farm", "House_diner" } : new[] { "VillagePassage", "House_farm", "House_greenhouse_b", "House_diner" })[n], n);
        }

        /// <summary>線索放在內容提到的地方：倉庫、補給站、工作坊、餐館門口、水塔的管線。</summary>
        Vector2 CluePoint(int n)
        {
            if (n == 0) return NearestReach(new Vector2(27f, 27f));
            return DoorSpot(new[] { "", "House_supply", "House_workshop", "House_diner", "WaterTank" }[n], n);
        }

        /// <summary>v0.78 牆壁上的東西：貼著建築的門旁邊；那棟沒蓋就跟 DoorSpot 一樣放在廣場。</summary>
        Vector2 WallSpot(string obj, int n)
        {
            var t = FindDeep(map.transform, obj);
            var door = t != null && t.gameObject.activeInHierarchy ? t.GetComponentInChildren<DoorLink>(true) : null;
            var front = DoorSpot(obj, n) + new Vector2(1.9f, 0.4f);
            if (door == null) return NearestReach(front);
            var stand = NearestReach(front); // 站得到的地方
            return new Vector2(stand.x, Mathf.Min(door.Point.y - 0.25f, stand.y + 1.3f)); // 再往上貼到牆邊，手還搆得到
        }

        Vector2 DoorSpot(string obj, int n)
        {
            var t = FindDeep(map.transform, obj);
            Vector2 at = t != null && t.gameObject.activeInHierarchy ? (Vector2)t.position : FieldTasks.Plaza.center + new Vector2(n * 3f - 4f, 0);
            var door = t != null ? t.GetComponentInChildren<DoorLink>(true) : null;
            if (door != null) at = door.Point;
            return NearestReach(at + new Vector2(0, -1.6f));
        }

        Vector2 NearestReach(Vector2 p)
        {
            var c = map.WorldToCell(p);
            foreach (var o in Reach().OrderBy(q => (q - c).sqrMagnitude).Take(1)) return (Vector2)map.CellCenter(o) - new Vector2(0, 0.3f);
            return p;
        }

        int TourStage { get { int n = 0; while (n < 4 && FieldTasks.IsDone(TourKey, n)) n++; return n; } }

        readonly List<GameObject> tourFolk = new List<GameObject>();
        string[] tourNames;

        void AddTourFolk()
        {
            if (tourFolk.Count > 0) return;
            tourNames = TourFolk;
            for (int i = 0; i < tourNames.Length; i++)
            {
                var go = new GameObject("Tour_" + tourNames[i]);
                go.transform.SetParent(fieldRoot != null ? fieldRoot : map.transform, false);
                go.transform.position = PlayerFeet;
                go.AddComponent<SpriteRenderer>().sprite = WorldArt.Get("Chars/" + tourNames[i] + "_0");
                var f = go.AddComponent<Follower>();
                f.slot = i;
                f.sprite = "Chars/" + tourNames[i];
                tourFolk.Add(go);
            }
        }

        void EndTourFolk()
        {
            for (int i = 0; i < tourFolk.Count; i++)
                if (tourFolk[i] != null) StartCoroutine(WalkInside(tourFolk[i], "Chars/" + tourNames[i]));
            tourFolk.Clear();
        }

        static Line L(string sp, string t) { return new Line { Speaker = sp, Text = t }; }
        static Line N(string t) { return new Line { Text = t }; }

        void VisitTourStop(FieldSpot f)
        {
            int n = f.index;
            string key = TourKey; // 做完最後一站任務就變了，先記下來
            System.Action done = () =>
            {
                FieldTasks.MarkDone(key, n);
                Story.AddStat(key);
                Finish(f, true);
                foreach (var o in field) if (o != null && o.kind == FieldSpot.Kind.TourStop) o.gameObject.SetActive(o.index == n + 1);
                RefreshInteractables();
                if (n == 3) EndTourFolk();
                else ShowMsg("下一站：" + Ui.Y((key == "guide" ? GuidePlace : TourPlace)[n + 1]) + "（" + Ui.Key("M") + " 地圖有標）。他們會跟在你後面。", 4f);
            };
            Sfx.Play("ding", 0.8f, 1.2f);
            if (key == "guide") { VisitGuideStop(f, done); return; }
            switch (n)
            {
                case 0:
                    AddTourFolk();
                    DialogueBox.Play(new[]
                    {
                        L("vil_mimi", "主廚！我們準備好了！……上次上來是晚上，什麼都是黑的。"),
                        L("vil_guang", "長老說，白天的地表有一個很亮、很亮的東西，掛在天上。"),
                        L("vil_stone", "……我先說喔，我一點都不怕。我只是走在後面。"),
                        N("三個晶語族的孩子瞇著眼睛，踏出了密道。火星的陽光，第一次照在他們身上。"),
                    }, done);
                    break;
                case 1:
                    EventActions.Ask("vil_mimi", "這個紅紅圓圓的……可以摸嗎？", new[] { "可以，輕輕的", "摘一顆給他們嚐嚐（紅土番茄 -1）", "先教他們澆水" }, c =>
                    {
                        string r;
                        if (c == 2 && GameState.Storage["tomato"] > 0) { GameState.Storage["tomato"]--; GameState.Reputation += 10; r = "是酸的！……後面又甜了！\n<color=#ffd24a>聲望 +10</color>"; }
                        else if (c == 3) { GameState.Seeds["tomato"] += 4; r = "水會跑進土裡，然後變成紅色的！\n<color=#ffd24a>小禾送的番茄種子 ×4</color>"; }
                        else { GameState.Storage["microbe"] += 3; Story.AddStat("got_microbe", 3); r = "暖暖的。……這個送你，我從家裡帶來的光。\n<color=#ffd24a>發光微生物 ×3</color>"; }
                        DialogueBox.Play(new[] { L("vil_mimi", r), L("vil_stone", "……我也要摸。") }, done);
                    }, N("溫室裡一整排的綠葉。三個孩子站在門口，一步都不敢動。"));
                    break;
                case 2:
                    DialogueBox.Play(new[]
                    {
                        L("town_kid", "你們就是地底來的同學嗎！我是小豆！我帶你們看我的位子！"),
                        L("vil_guang", "牆上那個圓圓的、藍色的，是什麼？"),
                        L("town_kid", "是地球！我以前的家。你們以前的家，就是這裡啊！"),
                        N("光光看著窗外的紅色平原，看了很久。"),
                        L("vil_guang", "……原來這裡，是我們的家。"),
                    }, done);
                    break;
                default:
                    DialogueBox.Play(new[]
                    {
                        L("kettle", "嗶嗶！歡迎光臨！小鍋準備了三個小碗！湯已經吹涼了！"),
                        L("vil_stone", "……我跟你說一個祕密。我剛剛其實有一點怕。"),
                        L("vil_stone", "可是太陽好暖。跟光井一樣暖。"),
                        N("三個孩子牽著手，走進了餐館。"),
                    }, done);
                    break;
            }
        }

        // ================================================================ 第 8 章：現場蒐證、偷拍無人機

        void FindClue(FieldSpot f)
        {
            Sfx.Play("ding", 0.8f, 0.9f);
            int i = f.index % CaseFile.Clues.Length;
            FieldTasks.MarkDone("clue", f.index);
            Story.AddStat("clue");
            Finish(f, true);
            int left = 5 - Enumerable.Range(0, 5).Count(k => FieldTasks.IsDone("clue", k));
            DialogueBox.Play(new[]
            {
                N("【線索】" + Ui.Y(CaseFile.Clues[i][0]) + "\n" + CaseFile.Clues[i][1]),
                N(left > 0 ? "記進筆記了。還有 " + left + " 個地方要看（" + Ui.Key("M") + " 地圖有標）。" : "五個線索都記下來了。回去找芮塔吧。"),
            }, null);
        }

        void CatchSpy(FieldSpot f)
        {
            FieldTasks.MarkDone("spy", f.index);
            Story.AddStat("spy");
            Sfx.Play("net");
            Juice.Debris(transform, f.transform.position + Vector3.up * 0.8f, GameState.Hex("#8fd8ff"), 9, 0.12f, 3f);
            GameState.Minerals["copper"] += 3;
            Float(f.transform.position + Vector3.up * 1.4f, "抓到了！拆下 銅礦 ×3", Ui.Yellow);
            int left = 3 - Enumerable.Range(0, 3).Count(k => FieldTasks.IsDone("spy", k));
            Finish(f, true);
            ShowMsg(left > 0 ? "還有 " + left + " 台。追一段路，等它停下來對焦的時候再抓。" : "三台都抓到了！記憶卡裡全是餐館的菜單和客人的照片……", 4f);
        }
    }

    /// <summary>第 7 章「送請帖」：把祭典的請帖交給 6 位居民。</summary>
    public static class Invite
    {
        public static readonly Dictionary<string, string> Says = new Dictionary<string, string>
        {
            { "farmer", "祭、祭典？我可以帶花去嗎？……溫室裡剛好開了一朵。" },
            { "miner", "晶語族的祭典。……好。我會把鞋子擦乾淨再去。" },
            { "bot", "叮咚！已加入行事曆！提醒事項：不可以把貴賓的結晶當成盤子收走！" },
            { "mechanic", "要不要我去把舞台的線路檢查一遍？……我不是期待，我是怕出事。" },
            { "scientist", "停了一萬年的祭典！我要帶三台錄音機！不、五台！" },
            { "alien", "主廚！！咕嚕的族人要跟咕嚕的朋友一起吃飯了！！咕嚕今天開始不吃點心！" },
            { "chef", "哼，那我也要出一道菜。先說好，我的攤子要擺在你隔壁。" },
            { "traveler", "我去過十二顆星球的祭典。這是第一次，有人親手把請帖拿給我。" },
            { "officer", "……公司的守則沒有寫聯絡官可不可以參加祭典。那就是可以。" },
            { "kid", "哇！是真的請帖！上面的字會發光耶！我要裱起來！" },
        };
        public static bool Active { get { return !Story.AllDone && Story.State == 1 && Story.Current.Key == "invite"; } }
        public static bool Wanted(string townId) { return Active && Says.ContainsKey(townId) && !FieldTasks.IsDone("invite_" + townId, 0); }
        public static void Give(string townId)
        {
            FieldTasks.MarkDone("invite_" + townId, 0);
            Story.AddStat("invite");
            Story.Tick();
            Sfx.Play("goal", 0.7f);
        }
    }
}
