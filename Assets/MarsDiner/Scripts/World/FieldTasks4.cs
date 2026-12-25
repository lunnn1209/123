using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.73 第 3～5 章加長：地表上的新玩法。
    /// - 不要動：裝好地震儀以後站著 7.3 秒，走一步就重來。
    /// - 發光的腳印：很淡，走近才看得到；踩到一個，下一個才會出現。
    /// - 趁熱送到：在餐館拿便當，溫度歸零之前送到。
    /// - 捉迷藏：小朋友偶爾探頭偷笑，第一次被找到會逃走。
    /// - 什麼都沒有看到：趁韓副官看別的地方，把樣本搬回實驗室。
    /// - 接管線、顯微鏡、顧火、試菜、拍照、拼地圖：走過去按 E 開小遊戲（MiniGames）。
    /// </summary>
    public partial class WorldPhase
    {
        static readonly string[] StageKeys = { "scope", "taste", "jigsaw", "print", "wash", "seats", "beep", "antenna" };
        /// <summary>同一個地方做好幾輪的任務，現在做到第幾輪。</summary>
        static int StageV73(string key, int n) { int k = 0; while (k < n && FieldTasks.IsDone(key, k)) k++; return k; }

        // ================================================================ 放東西

        List<Vector2> PlaceV73(FieldTasks.Def d, int seed)
        {
            switch (d.Key)
            {
                case "pipe": return PickSpots(d.Count, seed, 13f, d.Areas);
                case "cable": return PickSpots(d.Count, seed + 31, 13f, d.Areas);
                case "deliver": return PickSpots(d.Count, seed, 11f, d.Areas);
                case "hide": return PickSpots(d.Count, seed + GameState.Day, 9f, d.Areas);
                case "scope": case "jigsaw": return Enumerable.Repeat(NearestReach(LabDoor + new Vector2(2.8f, 0)), d.Count).ToList();
                case "taste": return Enumerable.Repeat(NearestReach(DinerFront + new Vector2(3.4f, -0.4f)), d.Count).ToList();
                case "pot":
                    var front = DinerFront;
                    var near = PickSpots(d.Count, seed, 2.6f, new Rect(front.x - 8f, front.y - 4f, 16f, 4.5f));
                    return near.Count >= d.Count ? near : PickSpots(d.Count, seed, 2.6f, d.Areas); // 門口放不下就用整個廣場
                case "print": return PrintTrail(d.Count, seed);
                case "shot":
                    var l = new List<Vector2> { DoorSpot("House_home", 0), DoorSpot("House_farm", 1), NearestReach(DinerFront + new Vector2(-2f, -3f)) };
                    l.AddRange(PickSpots(1, seed, 1f, FieldTasks.Wild));
                    return l;
                case "sneak":
                    var lab = LabDoor;
                    return PickSpots(d.Count + 5, seed, 5.5f, d.Areas).OrderBy(p => Vector2.Distance(p, lab) < 9f ? 1 : 0).Take(d.Count).ToList();
            }
            return null;
        }

        Vector2? labDoor, dinerFront; // 每一幀都會用到，算一次就好（任務換了再重算）
        Vector2 LabDoor { get { if (!labDoor.HasValue) labDoor = DoorSpot("House_lab", 0); return labDoor.Value; } }
        Vector2 DinerFront { get { if (!dinerFront.HasValue) dinerFront = DoorSpot("House_diner", 1); return dinerFront.Value; } }

        bool AddSpotV73(string key, int i, Vector2 at)
        {
            switch (key)
            {
                case "pipe": case "pipe2": AddSpot(FieldSpot.Kind.Pipe, i, at, "Objects/pipe_box"); break;
                case "cable": AddSpot(FieldSpot.Kind.Pipe, i, at, "Objects/cable_box"); break;
                case "scope": AddSpot(FieldSpot.Kind.Scope, i, at, "Objects/scope_table"); break;
                case "jigsaw": AddSpot(FieldSpot.Kind.Jigsaw, i, at, "Objects/map_table"); break;
                case "taste": AddSpot(FieldSpot.Kind.Taste, i, at, "Objects/taste_table"); break;
                case "quake": AddSpot(FieldSpot.Kind.Quake, i, at, "Objects/quake_mark"); break;
                case "pot": AddSpot(FieldSpot.Kind.Pot, i, at, "Objects/stock_pot"); break;
                case "shot": AddSpot(FieldSpot.Kind.Shot, i, at, "Objects/photo_mark"); break;
                case "sneak": AddSpot(FieldSpot.Kind.Sample, i, at, "Objects/crystal_pot"); break;
                case "print": AddSpot(FieldSpot.Kind.Print, i, at, i < 7 ? "Objects/print_glow" : "Objects/print_end"); break;
                case "deliver": case "deliver2": AddSpot(FieldSpot.Kind.Guest, i, at, "Chars/player_down_0").GetComponent<SpriteRenderer>().color = FieldSpot.SettlerTints[i % 3]; break;
                case "hide":
                    var k = AddSpot(FieldSpot.Kind.Hider, i, at, "Chars/town_kid", 0.92f);
                    k.gameObject.AddComponent<HideKid>().tint = Color.Lerp(Color.white, FieldSpot.SettlerTints[i % 3], 0.7f);
                    break;
                default: return false;
            }
            return true;
        }

        void AfterSyncV73(FieldTasks.Def d)
        {
            ShowStageV73(d.Key);
            if (d.Key == "print") AddCliff();
            if (d.Key == "deliver2") AddBotFollower(); // v0.74
            if (d.Key != "sneak") return;
            foreach (var t in map.GetComponentsInChildren<Townsfolk>(true)) if (t.townId == "officer") { officerHome = t; t.gameObject.SetActive(false); }
            var go = new GameObject("OfficerPatrol");
            go.transform.SetParent(fieldRoot, false);
            go.transform.position = NearestReach(FieldTasks.Plaza.center);
            go.AddComponent<SpriteRenderer>().sprite = WorldArt.Get("Chars/town_officer");
            officer = go.AddComponent<OfficerPatrol>();
        }

        /// <summary>腳印的終點：一面有裂縫的岩壁（留到隔天早上）。</summary>
        void AddCliff()
        {
            var last = field.FirstOrDefault(f => f != null && f.kind == FieldSpot.Kind.Print && f.index == 7);
            if (last == null || fieldRoot.Find("TrailCliff") != null) return;
            var go = new GameObject("TrailCliff");
            go.transform.SetParent(fieldRoot, false);
            go.transform.position = last.transform.position + new Vector3(0, 0.75f, 0);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WorldArt.Get("Objects/cliff_crack");
            WorldArt.Sort(sr);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(3.4f, 0.8f);
            box.offset = new Vector2(0, 0.55f);
        }

        void ShowStageV73(string key)
        {
            if (!StageKeys.Contains(key)) return;
            int n = StageV73(key, 99);
            foreach (var f in field)
                if (f != null && !f.done && (f.kind == FieldSpot.Kind.Scope || f.kind == FieldSpot.Kind.Taste || f.kind == FieldSpot.Kind.Jigsaw || f.kind == FieldSpot.Kind.Print
                    || f.kind == FieldSpot.Kind.Wash || f.kind == FieldSpot.Kind.Seats || f.kind == FieldSpot.Kind.Beep || f.kind == FieldSpot.Kind.Antenna)) f.gameObject.SetActive(f.index == n);
        }

        /// <summary>任務換了：把這裡臨時加的東西收掉。</summary>
        void EndV73()
        {
            quakeNow = null;
            labDoor = dinerFront = null;
            boxes = 0;
            heat = 0;
            PutDown();
            if (officer != null) Destroy(officer.gameObject);
            officer = null;
            if (officerHome != null) officerHome.gameObject.SetActive(true);
            officerHome = null;
            EndBotFollower();
        }

        // ================================================================ 按 E

        void DoneV73(FieldSpot f, string key, bool remove, params Line[] after)
        {
            FieldTasks.MarkDone(key, f.index);
            Story.AddStat(key);
            Finish(f, remove);
            ShowStageV73(key);
            RefreshInteractables();
            if (after.Length > 0) DialogueBox.Play(after, null);
        }

        static readonly string[] PipeSays =
        {
            "嘩啦。水來了。管子裡先沖出來一顆馬鈴薯，才沖出水。",
            "水聲在牆壁裡跑了一圈。樓上有人喊：「熱的！」",
            "最後一段接好了。芮塔把小鍋接到牆壁裡的那截管子，掛起來當作紀念。",
        };
        static readonly string[] CableSays =
        {
            "燈閃了一下，亮了。指揮中心那頭，通了。",
            "線裡有很輕的嗡嗡聲，像是有人在哼歌。",
            "這個箱子裡有一張紙條：「給以後打開的人：辛苦了。阿德」。日期是昨天。",
            "四個都通了。從這裡到地球，剩下的路是用飛的。",
        };
        static readonly string[] QuakeSays =
        {
            "咚。……很深的地方，有什麼動了一下。",
            "咚。腳邊的沙子，輕輕跳了一下。",
            "咚。跟先驅者七號的錄音，一模一樣。",
            "咚。……這一次，剛好跟你的心跳一起。",
        };

        void UseV73(FieldSpot f)
        {
            var at = f.transform.position + Vector3.up * 1.4f;
            int i = f.index;
            switch (f.kind)
            {
                case FieldSpot.Kind.Pipe:
                    string pk = FieldTasks.Current != null ? FieldTasks.Current.Key : "pipe";
                    bool wire = pk == "cable", first = pk == "pipe2"; // v0.74 第 2 章的水管
                    PipePanel.Open(transform, wire ? 3 + i : first ? 7 + i : i, () =>
                    {
                        Float(at, wire ? "通電了！" : "水通了！", Ui.Cyan);
                        ShowMsg((wire ? CableSays : first ? FirstPipeSays : PipeSays)[Nth(pk, wire ? 4 : 3)], 5f);
                        DoneV73(f, pk, false);
                    });
                    break;
                case FieldSpot.Kind.Scope:
                    ScopePanel.Open(transform, i, () => DoneV73(f, "scope", true, i == 0
                        ? L("mira", "這隻的標籤是……一百公尺。其他的，都是七十公尺帶回來的。")
                        : i == 1 ? L("mira", "又是一百公尺的。……等一下，我去把窗簾拉上，再看一次。")
                        : L("mira", "兩隻都是。主廚，牠們不是亂閃。是訊號先到牠們那裡。")));
                    break;
                case FieldSpot.Kind.Quake:
                    if (quakeNow == f) break;
                    quakeNow = f;
                    f.busy = true; // 等的時候不要再出現「裝地震儀」
                    quakeT = 0;
                    quakeTease = Random.Range(2.5f, 5f);
                    f.GetComponent<SpriteRenderer>().sprite = WorldArt.Get("Objects/quake_on");
                    f.GetComponent<SpriteRenderer>().color = Color.white;
                    Sfx.Play("click", 0.8f, 0.7f);
                    ShowMsg("裝好了！站著不要動。", 2f);
                    break;
                case FieldSpot.Kind.Pot:
                    HeatPanel.Open(transform, i, () =>
                    {
                        Float(at, "好香！", Ui.Yellow);
                        GameState.Reputation += 4;
                        DoneV73(f, "pot", false, L("kettle", i == 0 ? "嗶！大火是叫大家起床！" : i == 1 ? "嗶！中火是讓大家變成好朋友！" : "嗶……小火，是哄大家睡覺。"));
                    });
                    break;
                case FieldSpot.Kind.Taste:
                    TastePanel.Open(transform, i, tries =>
                    {
                        int rep = tries <= 3 ? 20 : tries <= 5 ? 12 : 6;
                        GameState.Reputation += rep;
                        Float(at, "試了 " + tries + " 次　聲望 +" + rep, Ui.Yellow);
                        DoneV73(f, "taste", true, i == 0
                            ? L("gray", "對，第一口就是這樣。她每次都會先問我，今天有沒有跌倒。")
                            : i == 1 ? L("gray", "第二口。……她的廚房很小，兩個人站進去就滿了。")
                            : N("葛雷把湯匙放下來。這一次，他沒有拿出筆記本。"));
                    });
                    break;
                case FieldSpot.Kind.Shot:
                    PhotoPanel.Open(transform, i, () => DoneV73(f, "shot", true, i == 0
                        ? N("著陸艙旁邊，還留著你第一天踩的腳印。防護罩裡沒有風，所以一直都在。")
                        : i == 1 ? L("gray", "她在跟葉子說話。……這張不用修。")
                        : i == 2 ? L("gray", "他吃完了還坐著。我數過，每個人都會多坐十分鐘。")
                        : L("gray", "這張我來當比例尺。不然議會的人不會知道，這裡有多大。")));
                    break;
                case FieldSpot.Kind.Jigsaw:
                    JigsawPanel.Open(transform, i, () => DoneV73(f, "jigsaw", true, i == 0
                        ? L("mira", "第一層，冰。你看這裡，畫了一排小小的人。手牽著手。")
                        : i == 1 ? L("mira", "第二層，火。走到這裡，人變少了。……有些人停在半路，蓋了房子。")
                        : L("mira", "第三層，心。最後畫的是一個圓。圓的旁邊，全部都是人。")));
                    break;
                case FieldSpot.Kind.Sample: PickSample(f); break;
            }
        }

        // ================================================================ 每一幀

        void UpdateV73()
        {
            if (room != null) { if (quakeNow != null) BreakQuake("走開了"); return; }
            UpdateQuake();
            UpdatePrints();
            UpdateDelivery();
            UpdateSneak();
        }

        // ---------------------------------------------------------------- 不要動

        const float QUAKE = 7.3f;
        FieldSpot quakeNow;
        float quakeT, quakeTease;

        void UpdateQuake()
        {
            if (quakeNow == null) return;
            if (moveInput.sqrMagnitude > 0.01f)
            {
                if (quakeT < 0.6f) quakeT = 0; // 剛裝好、還沒站定：等停下來才開始算
                else { BreakQuake("你的腳步聲"); return; }
            }
            float before = quakeT;
            quakeT += Time.deltaTime;
            if (before < quakeTease && quakeT >= quakeTease)
            {
                Sfx.Play("debris", 0.7f);
                ShowMsg(new[] { "（後面的沙子裡，好像有東西在動……）", "（有一顆小石頭，滾過來碰到你的腳。）", "（遠遠的，好像聞到馬鈴薯的味道。）", "（鼻子有點癢。）" }[quakeNow.index % 4], 2.2f);
            }
            if (quakeT < QUAKE) return;
            var f = quakeNow;
            quakeNow = null;
            Sfx.Play("heartbeat", 1f);
            Float(f.transform.position + Vector3.up * 1.6f, "咚。", Ui.Cyan);
            ShowMsg(QuakeSays[f.index % 4], 4.5f);
            DoneV73(f, "quake", false);
        }

        void BreakQuake(string why)
        {
            var f = quakeNow;
            quakeNow = null;
            if (f != null) f.busy = false;
            if (f == null || f.done) return;
            f.GetComponent<SpriteRenderer>().sprite = WorldArt.Get("Objects/quake_mark");
            Sfx.Play("angry", 0.4f, 1.3f);
            ShowMsg("地震儀錄到" + why + "了！再裝一次，這次不要動。", 2.6f);
        }

        // ---------------------------------------------------------------- 發光的腳印

        /// <summary>從餐館旁邊走到荒地的岩壁，沿路留下腳印（照真的走得到的路）。</summary>
        List<Vector2> PrintTrail(int n, int seed)
        {
            var ok = Reach();
            var a = map.WorldToCell(NearestReach(DinerFront + new Vector2(2.4f, -0.6f)));
            var ends = PickSpots(1, seed, 1f, new Rect(5, 32, 9, 22), FieldTasks.Wild);
            if (ends.Count == 0 || !ok.Contains(a)) return new List<Vector2>();
            var b = map.WorldToCell(ends[0]);
            var from = new Dictionary<Vector2Int, Vector2Int> { { a, a } };
            var q = new Queue<Vector2Int>();
            q.Enqueue(a);
            while (q.Count > 0 && !from.ContainsKey(b))
            {
                var c = q.Dequeue();
                foreach (var d in new[] { Vector2Int.left, Vector2Int.up, Vector2Int.down, Vector2Int.right })
                {
                    if (from.ContainsKey(c + d) || !ok.Contains(c + d)) continue;
                    from[c + d] = c;
                    q.Enqueue(c + d);
                }
            }
            if (!from.ContainsKey(b)) return new List<Vector2>();
            var path = new List<Vector2Int>();
            for (var c = b; c != a; c = from[c]) path.Add(c);
            path.Reverse();
            var l = new List<Vector2>();
            for (int i = 0; i < n; i++) l.Add((Vector2)map.CellCenter(path[Mathf.Clamp((i + 1) * path.Count / n - 1, 0, path.Count - 1)]) - new Vector2(0, 0.3f));
            return l;
        }

        void UpdatePrints()
        {
            foreach (var f in field.ToArray())
            {
                if (f == null || f.kind != FieldSpot.Kind.Print || f.done || !f.gameObject.activeSelf) continue;
                float d = Vector2.Distance(f.transform.position, PlayerFeet);
                f.GetComponent<SpriteRenderer>().color = new Color(1, 1, 1, Mathf.Clamp01((6.5f - d) / 2.5f) * (0.75f + 0.25f * Mathf.Sin(Time.time * 4f)));
                if (d > 1.3f) return;
                bool last = f.index >= 7;
                Sfx.Play("ding", 0.6f, 1.1f + f.index * 0.05f);
                if (!last) { DoneV73(f, "print", true); return; }
                f.GetComponent<SpriteRenderer>().color = Color.white;
                DoneV73(f, "print", false,
                    N("腳印走到一面岩壁前面，就不見了。岩壁上有一條很窄的縫，吹出來的風是溫的。"),
                    N("地上放著三顆馬鈴薯，排得整整齊齊。旁邊有一顆會發光的小石頭，像是在付錢。"));
                return;
            }
        }

        // ---------------------------------------------------------------- 趁熱送到

        /// <summary>便當幾秒會涼掉（第 2 章帶叮咚走第一趟，給久一點）。</summary>
        static float HEAT { get { return FieldTasks.Current != null && FieldTasks.Current.Key == "deliver2" ? 52f : 38f; } }
        static bool IsDelivery(string key) { return key == "deliver" || key == "deliver2"; }
        const int BOXES = 3;
        int boxes;
        float heat;

        static readonly string[] GuestSays =
        {
            "「機器不能沒有人顧。你把晚餐送來了……機器說謝謝。」",
            "「我還以為今天又是能量棒。……還在冒煙耶。」",
            "「醫生說我還不能出門。聞到味道，我就知道是你。」",
            "「信寫到一半，不知道要寫什麼。現在知道了。」",
            "「叮咚每次都會多放一張紙條。今天沒有？……那你幫我寫一張。」",
        };

        void UpdateDelivery()
        {
            var d = FieldTasks.Current;
            if (d == null || !IsDelivery(d.Key)) return;
            var left = field.Where(f => f != null && f.kind == FieldSpot.Kind.Guest && !f.done).ToList();
            int want = Mathf.Min(BOXES, left.Count);
            if (Vector2.Distance(PlayerFeet, DinerFront) < 2.8f && (boxes < want || (boxes > 0 && heat < HEAT - 3f)))
            {
                boxes = want;
                heat = HEAT;
                Sfx.Play("pickup");
                Float((Vector3)PlayerFeet + Vector3.up * 2f, "拿到 " + boxes + " 個熱便當", Ui.Yellow);
            }
            if (boxes <= 0) return;
            heat -= Time.deltaTime;
            if (heat <= 0)
            {
                boxes = 0;
                Sfx.Play("angry", 0.5f, 1.1f);
                ShowMsg("便當涼掉了！回餐館門口換熱的。", 3f);
                return;
            }
            foreach (var f in left)
            {
                if (Vector2.Distance(f.transform.position, PlayerFeet) > 1.6f) continue;
                boxes--;
                bool hot = heat > HEAT * 0.55f;
                if (hot) GameState.Reputation += 6;
                Sfx.Play("goal", 0.8f);
                Float(f.transform.position + Vector3.up * 1.8f, hot ? "還燙燙的！聲望 +6" : "送到了！", hot ? Ui.Yellow : Ui.Cyan);
                ShowMsg((d.Key == "deliver2" ? FirstGuestSays : GuestSays)[f.index % GuestSays.Length], 4f);
                DoneV73(f, d.Key, false);
                return;
            }
        }

        // ---------------------------------------------------------------- 捉迷藏

        static readonly string[] KidSays =
        {
            "「你怎麼找到我的！……是不是我笑太大聲？」",
            "「我以為外面很可怕。躲起來以後，就忘記要怕了。」",
            "「噓！我可以再躲一下嗎？一下下就好！」",
            "「有一個好大的機器人走過去！它跟我說叮咚！」",
            "「明天也可以玩嗎？那後天呢？」",
        };

        /// <summary>視線會不會被牆或建築擋住（人不算）。</summary>
        public bool BlocksView(Vector2 p) { return map.IsWall(map.WorldToCell(p)) || Solid(p); }

        /// <summary>第一次被找到：往旁邊找一個跑得過去的地方。</summary>
        public Vector2? HideSpot(Vector2 from)
        {
            for (int k = 0; k < 24; k++)
            {
                var p = from + Random.insideUnitCircle.normalized * Random.Range(5f, 8f);
                if (!FieldTasks.Inside.Contains(p) || !Reachable(p) || Vector2.Distance(p, PlayerFeet) < 5f) continue;
                bool clear = true;
                for (float t = 0.2f; t < 1f && clear; t += 0.2f) clear = Walkable(Vector2.Lerp(from, p, t));
                if (clear) return p;
            }
            return null;
        }

        public void CatchKid(FieldSpot f)
        {
            if (f.done) return;
            Sfx.Play("goal", 0.8f, 1.15f);
            f.GetComponent<SpriteRenderer>().color = Color.white;
            Float(f.transform.position + Vector3.up * 1.8f, "抓到了！", Ui.Yellow);
            ShowMsg(KidSays[f.index % KidSays.Length], 4f);
            DoneV73(f, "hide", false);
        }

        // ---------------------------------------------------------------- 什麼都沒有看到

        OfficerPatrol officer;
        Townsfolk officerHome;
        FieldSpot sample;
        GameObject sampleIcon;

        /// <summary>手上抱著樣本嗎？（韓副官用）</summary>
        public bool CarryingSample { get { return sample != null; } }

        void PickSample(FieldSpot f)
        {
            if (sample != null) { ShowMsg("一次只抱得動一盆。先搬回實驗室。", 2f); return; }
            sample = f;
            f.gameObject.SetActive(false);
            sampleIcon = new GameObject("Sample");
            sampleIcon.transform.SetParent(player.transform, false);
            sampleIcon.transform.localPosition = new Vector3(0, 1.45f, 0);
            sampleIcon.transform.localScale = Vector3.one * 0.8f;
            sampleIcon.AddComponent<SpriteRenderer>().sprite = WorldArt.Get("Objects/crystal_pot");
            Sfx.Play("pickup");
            ShowMsg("抱起來了。不要走進韓副官的視線。", 2.5f);
        }

        void PutDown()
        {
            if (sampleIcon != null) Destroy(sampleIcon);
            sampleIcon = null;
            if (sample != null && !sample.done) sample.gameObject.SetActive(true);
            sample = null;
        }

        public void SampleSeen()
        {
            if (sample == null) return;
            PutDown();
            Sfx.Play("angry", 0.6f);
            ShowMsg("你把手藏到背後，樣本留在原地。……等他看別的地方，再搬一次。", 3.5f);
        }

        void UpdateSneak()
        {
            if (sample == null) return;
            if (sampleIcon != null) sampleIcon.GetComponent<SpriteRenderer>().sortingOrder = WorldArt.Order(PlayerFeet.y) + 3;
            if (Vector2.Distance(PlayerFeet, LabDoor) > 2.7f) return;
            var f = sample;
            f.done = true;
            PutDown();
            sample = null;
            Sfx.Play("goal", 0.9f);
            Float((Vector3)PlayerFeet + Vector3.up * 2f, "藏好了！", Ui.Cyan);
            DoneV73(f, "sneak", true);
            int left = field.Count(x => x != null && x.kind == FieldSpot.Kind.Sample && !x.done);
            ShowMsg(left > 0 ? "米拉從門縫裡把樣本接過去。還有 " + left + " 盆。" : "米拉關上門，靠著門，慢慢坐到地上。四盆都回來了。", 3.5f);
        }

        // ================================================================ 畫面上方

        static string BarsV73(float k, int n = 6)
        {
            int b = Mathf.Clamp(Mathf.CeilToInt(k * n), 0, n);
            return Ui.C(new string('■', b)) + "<color=#4a5468>" + new string('□', n - b) + "</color>";
        }

        FieldSpot NearestSpot(FieldSpot.Kind k)
        {
            return field.Where(f => f != null && f.kind == k && !f.done && f.gameObject.activeSelf).OrderBy(f => Vector2.Distance(f.transform.position, PlayerFeet)).FirstOrDefault();
        }

        string TextV73()
        {
            var d = FieldTasks.Current;
            if (d == null) return "";
            switch (d.Key)
            {
                case "quake":
                    if (quakeNow != null) return Ui.Y("不要動……") + "　" + BarsV73(quakeT / QUAKE, 7);
                    var q = NearestSpot(FieldSpot.Kind.Quake);
                    return q == null ? "" : "要裝地震儀的地方　" + Direction(q.transform.position);
                case "print":
                    var p = NearestSpot(FieldSpot.Kind.Print);
                    if (p == null) return "";
                    string dir = Direction(p.transform.position);
                    int cut = dir.IndexOf("邊 ");
                    return "發光的腳印 " + p.index + "／8　" + (cut > 0 ? "往" + dir.Substring(0, cut + 1).Replace("↑ ", "").Replace("↓ ", "").Replace("← ", "").Replace("→ ", "") + "去了" : "就在旁邊");
                case "deliver": case "deliver2":
                    if (boxes <= 0) return Ui.Y("到餐館門口拿便當") + "　" + Direction(DinerFront);
                    var g = NearestSpot(FieldSpot.Kind.Guest);
                    return "便當 " + boxes + " 個　溫度 " + BarsV73(heat / HEAT) + (g != null ? "　" + Direction(g.transform.position) : "");
                case "hide":
                    var h = NearestSpot(FieldSpot.Kind.Hider);
                    if (h == null) return "";
                    float s = Vector2.Distance(h.transform.position, PlayerFeet);
                    int left = field.Count(f => f != null && f.kind == FieldSpot.Kind.Hider && !f.done);
                    return "笑聲　" + BarsV73(s < 3f ? 1f : s < 6f ? 0.83f : s < 10f ? 0.66f : s < 15f ? 0.5f : s < 22f ? 0.33f : 0.16f) + "　還有 " + left + " 個小朋友";
                case "sneak":
                    if (sample != null) return "抱著樣本　實驗室 " + Direction(LabDoor);
                    var c = NearestSpot(FieldSpot.Kind.Sample);
                    return c == null ? "" : "樣本　" + Direction(c.transform.position);
            }
            return "";
        }

        /// <summary>除錯：這幾種任務要去的地方不是「按 E 的物件」。</summary>
        bool debugSeen;
        bool DebugWarpV73()
        {
            if (Songs.Now) { Songs.Next(this); return true; }
            var d = FieldTasks.Current;
            if (d == null) return false;
            if (d.Key == "cover") { DebugCover(); return true; }
            if (IsDelivery(d.Key) && boxes <= 0) { DebugMove(DinerFront); return true; }
            if (d.Key == "sneak" && sample != null)
            {
                bool first = officer != null && field.Count(x => x != null && x.kind == FieldSpot.Kind.Sample && !x.done) == 4 && !debugSeen;
                debugSeen = true;
                DebugMove(first ? (Vector2)officer.transform.position + officer.Look * 2.5f : LabDoor); // 第一盆先給韓副官看到一次
                return true;
            }
            var k = d.Key == "print" ? FieldSpot.Kind.Print : d.Key == "hide" ? FieldSpot.Kind.Hider : IsDelivery(d.Key) ? FieldSpot.Kind.Guest : FieldSpot.Kind.Thief;
            if (k == FieldSpot.Kind.Thief) return false;
            var f = NearestSpot(k);
            if (f == null) return false;
            DebugMove((Vector2)f.transform.position + new Vector2(0.9f, 0));
            return true;
        }
    }

    /// <summary>捉迷藏的小朋友：平常看不到，隔幾秒探頭偷笑；第一次被碰到會跑到別的地方躲。</summary>
    public class HideKid : MonoBehaviour
    {
        public Color tint = Color.white;
        SpriteRenderer sr;
        FieldSpot spot;
        float t, alpha;
        bool fled;
        Vector2? run;

        void Awake() { sr = GetComponent<SpriteRenderer>(); t = Random.value * 3f; }

        void Update()
        {
            var w = WorldPhase.Current;
            if (spot == null) spot = GetComponent<FieldSpot>();
            if (w == null || spot == null || GameManager.Blocked || !w.HasPlayer) return;
            if (spot.done) { sr.color = tint; enabled = false; return; }
            float d = w.PlayerIndoors ? 99f : Vector2.Distance(transform.position, w.PlayerFeet);
            if (run.HasValue)
            {
                var np = Vector2.MoveTowards(transform.position, run.Value, 6.4f * Time.deltaTime);
                sr.flipX = np.x > transform.position.x;
                transform.position = np;
                alpha = 1f;
                if (Vector2.Distance(np, run.Value) < 0.05f) { run = null; t = 1.4f; }
            }
            else
            {
                float before = t;
                t += Time.deltaTime;
                if (t > 3.6f) { t = 0; if (d < 11f) { w.Bark(transform, "嘻嘻。", 1f); Sfx.Play("ding", 0.25f, 1.9f); } }
                alpha = Mathf.MoveTowards(alpha, t < 1.2f && before < 1.2f ? 1f : d < 2.2f ? 0.5f : 0f, Time.deltaTime * 5f);
            }
            sr.color = new Color(tint.r, tint.g, tint.b, alpha);
            WorldArt.Sort(sr);
            if (d > 1.3f) return;
            if (!fled)
            {
                fled = true;
                run = w.HideSpot(transform.position);
                if (run.HasValue) { w.Bark(transform, "哇！快跑！", 1.2f); Sfx.Play("jump", 0.6f, 1.4f); return; }
            }
            if (run.HasValue && d > 0.9f) return;
            w.CatchKid(spot);
        }
    }

    /// <summary>視察中的韓副官：只走直線，走到底會停一下、先轉頭再走。抱著樣本走進他的視線就會被看到。</summary>
    public class OfficerPatrol : MonoBehaviour
    {
        const float SEE = 5.4f, HALF = 30f;
        SpriteRenderer sr, cone;
        Vector2 look = Vector2.down, target;
        public Vector2 Look { get { return look; } }
        float wait = 1f, walkT;
        bool turned;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            target = transform.position;
            var go = new GameObject("Cone");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0, 0.5f, 0);
            cone = go.AddComponent<SpriteRenderer>();
            cone.sprite = WorldArt.Get("Objects/vision_cone");
        }

        void Update()
        {
            var w = WorldPhase.Current;
            if (w == null || GameManager.Blocked || !w.HasPlayer) return;
            Vector2 pos = transform.position;
            if (wait > 0)
            {
                wait -= Time.deltaTime;
                if (wait < 0.9f && !turned) { turned = true; Pick(w); }
            }
            else if (Vector2.Distance(pos, target) < 0.05f) { wait = 1.7f; turned = false; }
            else
            {
                pos = Vector2.MoveTowards(pos, target, 2.1f * Time.deltaTime);
                walkT += Time.deltaTime;
            }
            transform.position = pos;
            if (Mathf.Abs(look.x) > 0.1f) sr.flipX = look.x < 0;
            WorldArt.Sort(sr);
            cone.sortingOrder = sr.sortingOrder - 2;
            cone.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(look.y, look.x) * Mathf.Rad2Deg - 90f);
            bool danger = Sees(w);
            cone.color = danger ? new Color(1f, 0.55f, 0.4f, 0.6f) : new Color(1f, 0.95f, 0.6f, 0.34f);
            if (!danger || !w.CarryingSample) return;
            w.Bark(transform, "……那是什麼？", 2f);
            w.SampleSeen();
            wait = 2.4f;
            turned = false;
        }

        bool Sees(WorldPhase w)
        {
            if (w.PlayerIndoors) return false;
            Vector2 pos = transform.position, d = w.PlayerFeet - pos;
            if (d.magnitude > SEE || (d.magnitude > 0.8f && Vector2.Angle(d, look) > HALF)) return false;
            for (float t = 0.25f; t < 0.95f; t += 0.25f) if (w.BlocksView(pos + d * t)) return false; // 被建築擋住
            return true;
        }

        /// <summary>往上下左右挑一條最長、走得過去的路。</summary>
        void Pick(WorldPhase w)
        {
            Vector2 pos = transform.position;
            Vector2 best = pos, dir = look;
            float bs = 0;
            foreach (var d in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
            {
                float n = 0, max = Random.Range(6f, 13f);
                while (n < max && FieldTasks.Plaza.Contains(pos + d * (n + 1f)) && w.Walkable(pos + d * (n + 0.5f)) && w.Walkable(pos + d * (n + 1f))) n += 0.5f;
                float s = n * Random.Range(0.6f, 1f) * (Vector2.Dot(d, look) < -0.5f ? 0.6f : 1f);
                if (n < 1f || s <= bs) continue;
                bs = s;
                best = pos + d * n;
                dir = d;
            }
            target = best;
            look = dir;
        }
    }

    /// <summary>跟阿音一起敲音石：第 3 章三段、第 5 章三段。到村子找她說話就開始。</summary>
    public static class Songs
    {
        public static bool Now { get { return !Story.AllDone && Story.State == 1 && Story.Current.Key == "song"; } }
        static bool Festival { get { return Story.Current != null && Story.Current.Id == "c5_song"; } }
        static string Key { get { return Festival ? "song5" : "song3"; } }

        static Line A(string t) { return new Line { Speaker = "vil_ayin", Text = t }; }
        static Line N(string t) { return new Line { Text = t }; }

        static readonly Line[][] First =
        {
            new[] { A("嗯。第一段是早上的歌。以前的人，唱這個叫孩子起床。") },
            new[] { A("第二段，是走路的歌。要走很遠、很遠的時候唱的。") },
            new[] { N("她敲完最後一下，手停在半空中，沒有放下來。"), A("……後面，應該還有一段。") },
        };
        static readonly Line[][] Fest =
        {
            new[] { A("你們的拍子好快。……像是趕著要去吃飯。") },
            new[] { N("咕嚕負責最低的那顆石頭。他每敲一下，肚子就跟著叫一聲。"), A("剛好在拍子上。留著。") },
            new[] { A("最後一段，我們空著。"), A("慶典那天，讓大家自己唱。") },
        };

        public static void Next(WorldPhase world)
        {
            string key = Key;
            int n = 0;
            while (n < 3 && FieldTasks.IsDone(key, n)) n++;
            if (n >= 3) return;
            var says = (Festival ? Fest : First)[n];
            SongPanel.Open(world.transform, (Festival ? 3 : 0) + n, () =>
            {
                FieldTasks.MarkDone(key, n);
                DialogueBox.Play(says, () => { Story.AddStat("song"); Story.Tick(); });
            });
        }
    }
}
