using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.75 第 1 章加長的地表任務：
    /// - 散落的行李：箱子可以疊起來一次搬（最多 4 箱），疊越高越會晃，轉彎太急最上面那箱會掉。
    /// - 移民船要停哪裡：把大石頭推出白線外；石頭推一下會自己滑一段。
    /// - 不能吃的那一顆：三個地方選一個種向日葵，之後每天會長大，一直留在地圖上。
    /// - 藍色的日出：小鍋跟著走到沙地，看日出的過場。
    /// - 洗碗、排座位、檢查器、天線：走過去按 E 開小遊戲（MiniGames3）。
    /// </summary>
    public partial class WorldPhase
    {
        // ================================================================ 放東西

        List<Vector2> PlaceV75(FieldTasks.Def d, int seed)
        {
            switch (d.Key)
            {
                case "wash": return Enumerable.Repeat(NearestReach(DinerFront + new Vector2(-0.3f, -1.9f)), d.Count).ToList();
                case "seats": return Enumerable.Repeat(NearestReach(DinerFront + new Vector2(-0.3f, -1.9f)), d.Count).ToList();
                case "beep": return Enumerable.Repeat(NearestReach(DoorSpot("House_home", 0) + new Vector2(3f, -0.2f)), d.Count).ToList();
                case "antenna":
                    var a = PickSpots(1, seed, 1f, FieldTasks.Plaza);
                    return a.Count == 0 ? a : Enumerable.Repeat(a[0], d.Count).ToList();
                case "crate": return PickSpots(d.Count, seed, 7f, d.Areas);
                case "flower": return new List<Vector2> { FlowerPlace(0) };
                case "sunrise":
                    var rover = FindDeep(map.transform, "RoverShuttle");
                    var from = rover != null ? (Vector2)rover.position : FieldTasks.South.center;
                    return PickSpots(8, seed, 4f, d.Areas).OrderByDescending(p => Vector2.Distance(p, from)).Take(1).ToList(); // 走遠一點，路上才有得聊
                case "pad": return PlacePad(d.Count, seed);
            }
            return null;
        }

        bool AddSpotV75(string key, int i, Vector2 at)
        {
            switch (key)
            {
                case "wash": AddSpot(FieldSpot.Kind.Wash, i, at, "Objects/wash_tub"); break;
                case "seats": AddSpot(FieldSpot.Kind.Seats, i, at, "Objects/book_table"); break;
                case "beep": AddSpot(FieldSpot.Kind.Beep, i, at, "Objects/diag_box"); break;
                case "antenna": AddSpot(FieldSpot.Kind.Antenna, i, at, "Objects/antenna_off"); break;
                case "crate": AddSpot(FieldSpot.Kind.Crate, i, at, "Objects/luggage_" + i % 2); break;
                case "sunrise": AddSpot(FieldSpot.Kind.View, i, at, "Objects/view_rock"); break;
                case "flower": AddSpot(FieldSpot.Kind.Flower, i, at, "Objects/flower_mark"); break;
                case "pad": AddRock(i, at); break;
                default: return false;
            }
            return true;
        }

        void AfterSyncV75(FieldTasks.Def d)
        {
            if (d.Key == "flower") for (int i = 1; i < 3; i++) AddSpotV75("flower", i, FlowerPlace(i)); // 三個地方選一個
            if (d.Key == "pad") AddPadRing(false);
            if (d.Key == "sunrise") AddKettleFollower();
        }

        void EndV75()
        {
            DropStack(false);
            rocks.Clear();
            carryMult = 1f;
            if (padRing != null) { Destroy(padRing); padRing = null; if (GameState.Flag("keep_pad_0") > 0) AddPadRing(true); }
            if (kettleFollow != null) Destroy(kettleFollow);
            kettleFollow = null;
            if (kettleHome != null) kettleHome.SetActive(true);
            kettleHome = null;
        }

        void UpdateV75()
        {
            if (room != null) { if (stack.Count > 0) DropStack(true); return; }
            lastOut = PlayerFeet;
            UpdateCrates();
            UpdatePad();
        }

        // ================================================================ 按 E

        static readonly string[] WashSays =
        {
            "沙沙沙。盤子底下，慢慢露出原本的白色。", "這個湯碗上，留著一整圈的嘴巴印。有人連碗邊都舔過了。", "最後一個也亮了。",
        };

        void UseV75(FieldSpot f)
        {
            var at = f.transform.position + Vector3.up * 1.4f;
            int i = f.index;
            switch (f.kind)
            {
                case FieldSpot.Kind.Wash:
                    WashPanel.Open(transform, i, () =>
                    {
                        Float(at, "亮晶晶！", Ui.Cyan);
                        ShowMsg(WashSays[i % 3], 3.5f);
                        DoneV73(f, "wash", true);
                    });
                    break;
                case FieldSpot.Kind.Seats:
                    SeatPanel.Open(transform, i, () => DoneV73(f, "seats", true, i == 0
                        ? new[] { L("kettle", "第一桌好了！隊長說，他們在軌道站都是飄著吃飯。所以每天下來，第一件事就是找一張椅子，好好坐下。") }
                        : i == 1 ? new[] { L("kettle", "第二桌好了！小鍋去問了老丁那個企鵝的笑話。"), L("kettle", "……小鍋現在懂阿嵐了。") }
                        : new[] { N("最後一桌也排好了。小鍋把椅子數了一遍，又去搬了一張過來。"), L("kettle", "多一張，放旁邊。萬一，還有人要來呢？") }));
                    break;
                case FieldSpot.Kind.Beep:
                    SimonPanel.Open(transform, i, () => DoneV73(f, "beep", true, i == 0
                        ? new[] { L("kettle", "嗶。……是「早安」！這是小鍋出廠的時候，第一個學會的聲音！") }
                        : i == 1 ? new[] { L("kettle", "嗶嗶。這是「水滾了」。教小鍋的人說，聽到這個，家裡的人就會自己走到廚房來。") }
                        : new[] { L("kettle", "嗶嗶嗶。這個是……「有人回來了」。"), N("小鍋停了一下。"), L("kettle", "小鍋學會以後，一直沒有機會用。……今天主廚回來的時候，可以用嗎？") }));
                    break;
                case FieldSpot.Kind.Antenna:
                    TrackPanel.Open(transform, i, () =>
                    {
                        if (i == 2) { var sr = f.GetComponent<SpriteRenderer>(); sr.sprite = WorldArt.Get("Objects/antenna_on"); Keep("antenna", f); }
                        DoneV73(f, "antenna", i < 2, i == 0
                            ? new[] { L("survey", "這裡是軌道站。收到了，很清楚。"), L("survey", "……順便問一下。今天晚上，有什麼好吃的？") }
                            : i == 1 ? new[] { N("十三分鐘以後，喇叭裡傳來一個很遠、很小的聲音。"), N("「……赤岩？真的是赤岩？早安，赤岩。這裡是地球。」"), L("kettle", "嗶！地球說早安！小鍋要把這個錄起來！") }
                            : new[] { N("天線自己滑了一下，對到了地面。喇叭裡，只有一個聲音。"), N("咚。\n\n……過了七秒，又一聲。"), L("kettle", "嗶……小鍋轉錯地方了。對不起。小鍋把它轉回天上。") });
                    });
                    break;
                case FieldSpot.Kind.Crate: LiftCrate(f); break;
                case FieldSpot.Kind.Flower: PlantFlower(f); break;
                case FieldSpot.Kind.View: Sunrise(f); break;
            }
        }

        // ================================================================ 散落的行李：疊起來搬

        const int MaxStack = 4;
        readonly List<FieldSpot> stack = new List<FieldSpot>();
        readonly List<Transform> stackPic = new List<Transform>();
        float tilt, tiltV, carryMult = 1f;
        Vector2 lastMove, lastOut;

        static readonly string[] CrateSays =
        {
            "第 1 箱：桌布。紅白格子的，洗到有一點薄了。", "第 2 箱：星麥種子。袋子上寫著「慢慢來」。", "第 3 箱：三包調味料。鹽、胡椒，還有一包沒有寫字。",
            "第 4 箱：四十八支湯匙。沒有叉子。小鍋說叉子在另外一箱。", "第 5 箱：四十八支湯匙。……也沒有叉子。", "第 6 箱：一本食譜。第一頁夾著一張超市的收據。",
            "第 7 箱：手套、圍裙，和一捲用到一半的膠帶。", "第 8 箱：叉子！還有一個沒看過的小鐵盒。",
        };

        void LiftCrate(FieldSpot f)
        {
            if (stack.Count >= MaxStack) { ShowMsg("再疊上去就看不到路了。先搬到餐館門口。", 2.2f); return; }
            stack.Add(f);
            f.gameObject.SetActive(false);
            var go = new GameObject("Luggage");
            go.transform.SetParent(player.transform, false);
            go.transform.localScale = Vector3.one * 0.72f;
            go.AddComponent<SpriteRenderer>().sprite = WorldArt.Get("Objects/luggage_" + f.index % 2);
            stackPic.Add(go.transform);
            Sfx.Play("pickup", 0.9f, 0.8f + 0.12f * stack.Count);
            tiltV += stack.Count > 1 ? (Random.value < 0.5f ? 1f : -1f) : 0f;
            ShowMsg(stack.Count == 1 ? "搬起來了，好輕！旁邊還有箱子的話，可以疊上去。" : stack.Count < MaxStack ? "疊了 " + stack.Count + " 箱。走路穩一點，轉彎慢一點。" : "疊了 4 箱！已經看不到前面了。不要突然回頭。", 2.6f);
        }

        void UpdateCrates()
        {
            var d = FieldTasks.Current;
            if (d == null || d.Key != "crate") return;
            if (stack.Count == 0) { carryMult = 1f; lastMove = moveInput; return; }
            int n = stack.Count;
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            carryMult = 1f - 0.07f * (n - 1);
            // 起步、停下、轉彎都會晃；疊越高晃越大
            var dv = moveInput - lastMove;
            lastMove = moveInput;
            if (n > 1) tiltV -= (dv.x + dv.y * 0.55f) * 1.85f * Mathf.Pow(n - 1, 0.75f);
            tiltV += (-30f * tilt - 2.6f * tiltV) * dt;
            tilt += tiltV * dt;
            for (int i = 0; i < stackPic.Count; i++)
            {
                var t = stackPic[i];
                t.localPosition = new Vector3(tilt * 0.16f * i * (1f + 0.35f * i), 1.42f + 0.66f * i - 0.05f * Mathf.Abs(tilt) * i, 0);
                t.localRotation = Quaternion.Euler(0, 0, -tilt * 9f * i);
                t.GetComponent<SpriteRenderer>().sortingOrder = WorldArt.Order(PlayerFeet.y) + 3 + i;
            }
            if (n > 1 && Mathf.Abs(tilt) > 1f) { DropTop(); return; }
            if (Vector2.Distance(PlayerFeet, DinerFront) > 2.7f) return;
            // 送到餐館門口：全部放下
            var all = stack.ToList();
            ClearStack();
            int before = Story.Progress(Story.Current);
            foreach (var f in all)
            {
                FieldTasks.MarkDone("crate", f.index);
                Story.AddStat("crate");
                Finish(f, true);
            }
            Sfx.Play("goal", 0.9f);
            bool four = all.Count == MaxStack;
            if (four) GameState.Seeds["wheat"] += 2;
            Float((Vector3)PlayerFeet + Vector3.up * 2f, four ? "一次 4 箱！星麥種子 +2" : "放下 " + all.Count + " 箱", four ? Ui.Yellow : Ui.Cyan);
            ShowMsg(CrateSays[Mathf.Clamp(before + all.Count - 1, 0, 7)], 4.5f);
            RefreshInteractables();
        }

        void DropTop()
        {
            var f = stack[stack.Count - 1];
            Vector2 side = PlayerFeet + new Vector2(Mathf.Sign(tilt) * 1.5f, 0);
            Destroy(stackPic[stackPic.Count - 1].gameObject);
            stack.RemoveAt(stack.Count - 1);
            stackPic.RemoveAt(stackPic.Count - 1);
            PutCrate(f, side);
            tilt *= 0.2f;
            tiltV = 0;
            Sfx.Play("break", 0.8f, 0.8f);
            ShowMsg("最上面那箱掉下來了！裡面的東西沒事。轉彎慢一點。", 2.4f);
        }

        void PutCrate(FieldSpot f, Vector2 at)
        {
            f.transform.position = NearestReach(at);
            WorldArt.Sort(f.GetComponent<SpriteRenderer>());
            f.gameObject.SetActive(true);
        }

        void ClearStack()
        {
            foreach (var t in stackPic) if (t != null) Destroy(t.gameObject);
            stackPic.Clear();
            stack.Clear();
            tilt = tiltV = 0;
            carryMult = 1f;
        }

        /// <summary>走進房子、任務換了：手上的箱子放回外面。</summary>
        void DropStack(bool say)
        {
            var all = stack.Where(f => f != null && !f.done).ToList();
            ClearStack();
            for (int i = 0; i < all.Count; i++) PutCrate(all[i], lastOut + new Vector2(1.2f * i - 1.2f, -0.6f));
            if (say && all.Count > 0) ShowMsg("箱子太大，搬不進去。先放在門口。", 2.2f);
        }

        // ================================================================ 停機坪：推石頭

        const float PadR = 4.6f, RockR = 0.95f;
        class Rock { public FieldSpot F; public Transform Ball; public Vector2 V; public float Roll; }
        readonly List<Rock> rocks = new List<Rock>();
        Vector2 padAt;
        GameObject padRing;

        /// <summary>南邊沙地上最空的一塊圓形空地；石頭放在圓裡面。</summary>
        List<Vector2> PlacePad(int n, int seed)
        {
            var ok = Reach();
            int best = -1;
            for (int x = 9; x <= 43; x++)
                for (int y = 8; y <= 12; y++)
                {
                    if (!ok.Contains(new Vector2Int(x, y))) continue;
                    int s = 0;
                    for (int dx = -6; dx <= 6; dx++)
                        for (int dy = -6; dy <= 6; dy++)
                            if (dx * dx + dy * dy <= 38 && ok.Contains(new Vector2Int(x + dx, y + dy))) s += dx * dx + dy * dy <= 22 ? 3 : 1;
                    if (s <= best) continue;
                    best = s;
                    padAt = (Vector2)map.CellCenter(new Vector2Int(x, y));
                }
            var l = new List<Vector2>();
            if (best < 0) return l;
            var rng = new System.Random(seed);
            for (int t = 0; t < 400 && l.Count < n; t++)
            {
                float a = (l.Count + (float)rng.NextDouble() * 0.7f) * Mathf.PI * 2f / n, r = 1.1f + (float)rng.NextDouble() * 2.1f;
                var p = padAt + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (Blocked(p) || l.Any(o => Vector2.Distance(o, p) < 1.7f)) continue;
                l.Add(p);
            }
            return l;
        }

        /// <summary>石頭能不能到這裡（人不算）。</summary>
        bool Blocked(Vector2 p)
        {
            return p.x < outdoorBounds.min.x + 2.5f || p.x > outdoorBounds.max.x - 2.5f || p.y < outdoorBounds.min.y + 2.5f || p.y > outdoorBounds.max.y - 2.5f || map.IsWall(map.WorldToCell(p)) || Solid(p);
        }

        void AddRock(int i, Vector2 at)
        {
            var f = AddSpot(FieldSpot.Kind.Boulder, i, at, "Objects/pad_rock");
            f.GetComponent<SpriteRenderer>().enabled = false; // 圖畫在會滾的子物件上
            var ball = new GameObject("Ball");
            ball.transform.SetParent(f.transform, false);
            ball.transform.localPosition = new Vector3(0, 0.55f, 0);
            var pic = new GameObject("Pic");
            pic.transform.SetParent(ball.transform, false);
            pic.transform.localPosition = new Vector3(0, -0.55f, 0);
            pic.AddComponent<SpriteRenderer>().sprite = WorldArt.Get("Objects/pad_rock");
            rocks.Add(new Rock { F = f, Ball = ball.transform });
        }

        void AddPadRing(bool finished)
        {
            int v = GameState.Flag("keep_pad_0");
            if (finished && v <= 0) return;
            if (finished) padAt = new Vector2(v / 10000 / 10f, v % 10000 / 10f);
            if (padRing != null) Destroy(padRing);
            padRing = new GameObject("LandingPad");
            padRing.transform.SetParent(map.transform, false);
            padRing.transform.position = padAt;
            var sr = padRing.AddComponent<SpriteRenderer>();
            sr.sprite = WorldArt.Get(finished ? "Objects/pad_done" : "Objects/pad_ring");
            if (sr.sprite != null)
            {
                float k = PadR * 2f / sr.sprite.bounds.size.x;
                padRing.transform.localScale = new Vector3(k, k, 1);
                padRing.transform.position = padAt - new Vector2(0, sr.sprite.bounds.center.y * k);
            }
            sr.sortingOrder = -4550; // 畫在地上，在人和石頭下面
        }

        static readonly string[] PadSays =
        {
            "推出去了！石頭滾到線外面，自己又滾了兩圈。", "第二顆也出去了。原來它的底下，壓著一塊很平的沙地。", "第三顆。你的腳印在圓圈裡繞來繞去，像一朵花。",
            "第四顆出去了！剩下的那一顆，看起來有點寂寞。", "全部都推出去了。圓圈裡面，乾乾淨淨。",
        };

        void UpdatePad()
        {
            var d = FieldTasks.Current;
            if (d == null || d.Key != "pad") return;
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            bool push = false;
            foreach (var r in rocks)
            {
                if (r.F == null) continue;
                Vector2 p = r.F.transform.position, from = p, to = p - PlayerFeet;
                float dist = to.magnitude;
                if (dist < RockR)
                {
                    var n = dist > 0.02f ? to / dist : facing;
                    if (Vector2.Dot(moveInput, n) > 0.2f)
                    {
                        push = true;
                        r.V = Vector2.Lerp(r.V, moveInput * 3.6f, 10f * dt);
                    }
                    var np = PlayerFeet + n * RockR;
                    if (!Blocked(np)) p = np;
                }
                var next = p + r.V * dt;
                if (Blocked(next)) r.V *= -0.25f; else p = next;
                r.V *= Mathf.Exp(-2.4f * dt);
                // 石頭碰石頭：把另一顆撞開
                foreach (var o in rocks)
                {
                    if (o == r || o.F == null) continue;
                    Vector2 q = o.F.transform.position, dd = q - p;
                    float m = dd.magnitude;
                    if (m > 1.05f || m < 0.001f) continue;
                    var nq = p + dd / m * 1.05f;
                    if (!Blocked(nq)) o.F.transform.position = nq;
                    o.V += dd / m * Mathf.Max(0, Vector2.Dot(r.V, dd / m)) * 0.7f;
                    r.V *= 0.6f;
                }
                r.F.transform.position = p;
                if (r.Ball != null)
                {
                    r.Roll -= (p.x - from.x + (p.y - from.y) * 0.5f) * 62f;
                    r.Ball.localRotation = Quaternion.Euler(0, 0, r.Roll);
                    foreach (var sr in r.Ball.GetComponentsInChildren<SpriteRenderer>()) sr.sortingOrder = WorldArt.Order(p.y);
                }
                if (r.F.done || Vector2.Distance(p, padAt) < PadR + 0.45f) continue;
                Sfx.Play("goal", 0.8f);
                Float((Vector3)p + Vector3.up * 1.6f, "推出去了！", Ui.Cyan);
                ShowMsg(PadSays[Nth("pad", 5)], 3.5f);
                if (Nth("pad", 5) == 4) GameState.Flags["keep_pad_0"] = Mathf.RoundToInt(padAt.x * 10f) * 10000 + Mathf.RoundToInt(padAt.y * 10f);
                DoneV73(r.F, "pad", false);
            }
            carryMult = push ? 0.62f : 1f;
            if (push) Sfx.Play("dig", 0.25f, 0.6f, 0.22f);
        }

        // ================================================================ 向日葵

        Vector2 FlowerPlace(int i)
        {
            var p = i == 0 ? DinerFront + new Vector2(-3.0f, 1.1f) : i == 1 ? DoorSpot("House_home", 1) + new Vector2(-3.6f, 0) : DoorSpot("House_farm", 2) + new Vector2(2.8f, 0);
            return NearestReach(p);
        }

        void PlantFlower(FieldSpot f)
        {
            int i = f.index;
            GameState.Flags["keep_flower_0"] = Mathf.RoundToInt(f.transform.position.x * 10f) * 10000 + Mathf.RoundToInt(f.transform.position.y * 10f);
            GameState.Flags["flower_day"] = GameState.Day;
            Sfx.Play("plant");
            foreach (var o in field.ToArray()) if (o != null && o.kind == FieldSpot.Kind.Flower && o != f) { field.Remove(o); Destroy(o.gameObject); }
            Float(f.transform.position + Vector3.up * 1.4f, "種好了", Ui.Yellow);
            DoneV73(f, "flower", true, i == 0 ? L("kettle", "餐館旁邊！這樣每一個客人進門，都會先看到它！") : i == 1 ? L("kettle", "著陸艙旁邊！這樣小鍋晚上從窗戶就看得到它！") : L("kettle", "溫室門口！這樣它每天都能跟裡面的菜打招呼！"));
            AddFlower();
            RefreshInteractables();
        }

        void AddFlower()
        {
            int v = GameState.Flag("keep_flower_0");
            if (v <= 0) return;
            var go = new GameObject("Sunflower");
            go.transform.SetParent(map.transform, false);
            go.transform.position = new Vector3(v / 10000 / 10f, v % 10000 / 10f, 0);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WorldArt.Get("Objects/sunflower_" + Sunflower.Stage);
            WorldArt.Sort(sr);
            go.AddComponent<Sunflower>();
        }

        /// <summary>第一次開花的那天早上（移民船帶來防護罩以後）。</summary>
        void FlowerNews()
        {
            if (GameState.Flag("keep_flower_0") <= 0 || Sunflower.Stage < 3 || GameState.Flag("flower_seen") > 0 || DialogueBox.Active) return;
            GameState.Flags["flower_seen"] = 1;
            DialogueBox.Play(new[]
            {
                L("kettle", "主廚！主廚！快出來看！"),
                N("向日葵開了。玻璃碗已經裝不下它，被它頂了起來，歪在旁邊。"),
                L("kettle", "小鍋算過了。它是離太陽最遠的一朵向日葵。……可是它還是朝著太陽耶。"),
            }, null);
        }

        // ================================================================ 藍色的日出

        GameObject kettleFollow, kettleHome;

        void AddKettleFollower()
        {
            foreach (var n in map.GetComponentsInChildren<NpcActor>(false)) if (n.npcId == "kettle") { kettleHome = n.gameObject; n.gameObject.SetActive(false); }
            kettleFollow = new GameObject("KettleFollow");
            kettleFollow.transform.SetParent(fieldRoot, false);
            kettleFollow.transform.position = PlayerIndoors ? DinerFront : PlayerFeet;
            kettleFollow.AddComponent<SpriteRenderer>().sprite = WorldArt.Get("Chars/npc_kettle_0");
            var f = kettleFollow.AddComponent<Follower>();
            f.slot = 0;
            f.sprite = "Chars/npc_kettle";
        }

        static readonly string[] WhyCome = { "想煮給很遠很遠的人吃。", "因為還沒有人來過。", "想要重新開始。" };

        void Sunrise(FieldSpot f)
        {
            DialogueBox.Play(new[]
            {
                new Line { Text = "你們並排坐在一塊平平的石頭上。天還是黑的，風停了。", Shot = "end_dawn_0|stars" },
                L("kettle", "主廚，小鍋查過地球的資料。地球的天空是藍色的，日出是紅色的。"),
                new Line { Text = "東邊慢慢亮起來。沙塵把整片天空，染成了紅褐色。", Shot = "end_dawn_1" },
                L("kettle", "這裡剛好相反。天空是紅色的，可是日出……"),
                new Line { Text = "太陽露出來了。小小的，白白的，旁邊圍著一圈藍色的光。", Shot = "end_dawn_2|shine" },
                L("kettle", "是藍色的。"),
                N("你們看了很久，誰都沒有說話。"),
                new Line { Speaker = "kettle", Text = "主廚，為什麼要來火星？", Choices = WhyCome, ChoiceFlag = "why" },
            }, () =>
            {
                int w = GameState.Flag("why");
                DialogueBox.Play(new[]
                {
                    L("kettle", w == 1 ? "那主廚來對地方了！這裡是最遠的！" : w == 2 ? "嗶。現在有人來過了。一個人，加一台小鍋。" : "小鍋的紀錄，也是從降落那天開始算的。第一天。……我們是同一天開始的。"),
                    N("太陽升高了一點。藍色慢慢淡掉，天空又變回平常的紅色。"),
                    L("kettle", "明天也有。後天也有。嗶，我們住在一個很好的地方。"),
                }, () =>
                {
                    EndingStage.Close();
                    GameState.Reputation += 5;
                    DoneV73(f, "sunrise", false);
                });
            });
        }

        // ================================================================ 畫面上方、除錯

        string TextV75()
        {
            var d = FieldTasks.Current;
            if (d == null) return "";
            switch (d.Key)
            {
                case "crate":
                    if (stack.Count > 0)
                    {
                        float a = Mathf.Abs(tilt);
                        string sway = stack.Count < 2 ? "" : "　" + (a > 0.72f ? "<color=#ff8a6a>要倒了！</color>" : a > 0.4f ? "<color=#ffd24a>好晃……</color>" : "很穩");
                        return "搬著 " + stack.Count + " 箱" + sway + "　餐館 " + Direction(DinerFront);
                    }
                    var c = NearestSpot(FieldSpot.Kind.Crate);
                    return c == null ? "" : "行李箱　" + Direction(c.transform.position) + "　還有 " + field.Count(f => f != null && f.kind == FieldSpot.Kind.Crate && !f.done) + " 箱";
                case "sunrise":
                    var v = NearestSpot(FieldSpot.Kind.View);
                    return v == null ? "" : "看日出的地方　" + Direction(v.transform.position);
                case "pad":
                    int left = rocks.Count(r => r.F != null && !r.F.done);
                    if (left == 0) return "";
                    return Vector2.Distance(PlayerFeet, padAt) > PadR + 5f ? "停機坪　" + Direction(padAt) : "推到白線外面　還有 " + left + " 顆";
                case "flower":
                    var w = NearestSpot(FieldSpot.Kind.Flower);
                    return w == null ? "" : "種向日葵的地方（三個選一個）　" + Direction(w.transform.position);
            }
            return "";
        }

        /// <summary>除錯：推石頭、搬箱子要去的地方不是「按 E 的物件」。</summary>
        bool DebugWarpV75()
        {
            var d = FieldTasks.Current;
            if (d == null) return false;
            if (d.Key == "crate" && (stack.Count >= MaxStack || (stack.Count > 0 && NearestSpot(FieldSpot.Kind.Crate) == null))) { DebugMove(DinerFront); return true; }
            if (d.Key != "pad") return false;
            var r = rocks.FirstOrDefault(x => x.F != null && !x.F.done);
            if (r == null) return false;
            Vector2 p = r.F.transform.position, o = (p - padAt).sqrMagnitude > 0.01f ? (p - padAt).normalized : Vector2.right;
            o = Mathf.Abs(o.x) > Mathf.Abs(o.y) ? new Vector2(Mathf.Sign(o.x), 0) : new Vector2(0, Mathf.Sign(o.y));
            DebugMove(p - o * 1.3f); // 站在石頭的內側，往外推就好
            return true;
        }
    }

    /// <summary>v0.75 種在外面的向日葵：照種下去的天數長大；移民船帶來防護罩（第 2 章）以後才會開花。</summary>
    public class Sunflower : Interactable
    {
        public static int Stage
        {
            get
            {
                int d = GameState.Day - GameState.Flag("flower_day");
                return d < 2 ? 0 : d < 6 ? 1 : d < 11 || Story.Chapter < 2 ? 2 : 3;
            }
        }

        public override string Prompt { get { return "看看向日葵"; } }

        static readonly string[][] Says =
        {
            new[] { "玻璃碗裡面，土還是平的。碗壁上有一點點水氣。", "什麼都還沒長出來。小鍋說，這叫做「正在準備」。" },
            new[] { "長出兩片葉子了。旁邊插著一支冰棒棍，上面寫著「2 公分」。", "葉子轉到窗戶那一邊了。你把它轉回來，明天它又會轉過去。" },
            new[] { "莖長得很直，頂端有一顆綠色的花苞，快要碰到玻璃碗了。", "花苞緊緊的，像握著一個拳頭。小鍋在旁邊量了三次。" },
            new[] { "向日葵朝著太陽。那個太陽，比地球上看到的小很多。", "花的中間，已經結了一圈種子。明年可以種一整排。", "有人在旁邊放了一張小椅子。坐下來，剛好跟花一樣高。" },
        };

        public override void Interact(WorldPhase world)
        {
            var s = Says[Stage];
            Sfx.Play("click", 0.6f, 1.3f);
            world.ShowMsg(s[GameState.Day % s.Length], 4f);
        }
    }
}
