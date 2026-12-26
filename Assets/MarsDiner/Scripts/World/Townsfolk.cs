using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// 殖民地居民：在家附近隨機走動，玩家經過會自言自語（頭上冒對話框），按 E 可以聊天。
    /// 走路方式、範圍、多愛講話都由 TownsfolkData 裡的個性決定；
    /// 在 Unity 裡可以拖動物件改「家」的位置，radiusOverride &gt; 0 可以改閒晃範圍。
    /// 每天第一次聊天信任 +1，信任 5 會收到禮物。
    /// </summary>
    public class Townsfolk : Interactable
    {
        public string townId = "chef";
        [Tooltip("大於 0 就覆蓋個性設定的閒晃範圍（格）")]
        public float radiusOverride;

        TownsfolkDef def;
        Rigidbody2D rb;
        SpriteRenderer body;
        Vector2 home, target, gather;
        bool moving, hidden, hasGather;
        float idleT, walkT, barkCd, stuckT, t;
        int patrolAxis;
        readonly RaycastHit2D[] hits = new RaycastHit2D[4];
        ContactFilter2D filter;

        public TownsfolkDef Def { get { return def; } }
        float Radius { get { return radiusOverride > 0 ? radiusOverride : (def != null ? def.Radius : 4f); } }

        public override bool Available { get { return isActiveAndEnabled && def != null && !hidden; } }

        public override string Prompt
        {
            get
            {
                if (def == null) return "";
                if (Invite.Wanted(townId)) return "<color=#ffd24a>■</color> 把請帖交給" + def.Name; // v0.70
                if (Voices.Wanted(townId)) return "<color=#ffd24a>■</color> " + Voices.PromptFor(def.Name); // v0.71、v0.78
                int h = TownsfolkData.Hearts(townId);
                bool hasNews = HasSpecialTalk() || TownsfolkData.HeartDue(townId);
                return (hasNews ? "<color=#ffd24a>■</color> " : "") + "和" + def.Name + "聊天　<size=16><color=#ff8ab0>信任 " + h + "/" + TownsfolkData.MaxHearts + "</color>" +
                       (Calendar.IsBirthday(townId) ? "　<color=#ff8ab0>今天是登陸紀念日！</color>" : "") +
                       (Calendar.Tastes.ContainsKey(townId) ? (Calendar.GaveToday(townId) ? "　<color=#8a93a8>今天請過飯了</color>" : "　" + Ui.Key("Q") + " 請吃飯") : "") + "</size>";
            }
        }

        void Start()
        {
            TownsfolkData.Register();
            def = TownsfolkData.Get(townId);
            if (!Colony.Arrived(townId)) { gameObject.SetActive(false); return; } // v0.36：還沒搬來殖民地
            home = transform.position;
            var g = transform.parent != null ? transform.parent.parent : null;
            var gp = g != null ? g.Find("Objects/GatherPoint") : null;
            if (gp != null) { gather = gp.position; hasGather = true; }
            rb = GetComponent<Rigidbody2D>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            filter = new ContactFilter2D();
            filter.useTriggers = false;
            var b = transform.Find("Body");
            body = b != null ? b.GetComponent<SpriteRenderer>() : GetComponent<SpriteRenderer>();
            if (body != null && def != null) body.sprite = WorldArt.Get("Chars/town_" + def.Id);
            t = Random.value * 10f;
            idleT = Random.Range(0.5f, 3f);
            barkCd = Random.Range(2f, 8f);
            patrolAxis = Random.value < 0.5f ? 0 : 1;

            // 沙塵暴：怕風沙的居民躲在室內；美食節：大家聚到廣場
            hidden = def != null && def.StaysInsideInStorm && DailyEvents.Is("dust_storm");
            // v0.43：有心事件可以看時，頭上冒粉紅愛心
            var hm = new GameObject("HeartMark");
            hm.transform.SetParent(transform, false);
            heartMark = hm.AddComponent<SpriteRenderer>();
            heartMark.sprite = WorldArt.FromArt("ui_heart", false);
            hm.SetActive(false);
            if (DailyEvents.Is("food_festival") && hasGather && def != null && def.Id != "miner")
            {
                home = gather + Random.insideUnitCircle * 4f;
                rb.position = home;
                transform.position = home;
            }
            if (hidden)
            {
                if (body != null) body.enabled = false;
                foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            }
        }

        // ================================================================ 走路

        void FixedUpdate()
        {
            if (def == null || hidden || rb == null) return;
            var world = WorldPhase.Current;
            if (world == null || GameManager.Blocked || !world.HasPlayer) { moving = false; return; }

            Vector2 pos = rb.position;
            Vector2 player = world.PlayerFeet;
            float toPlayer = Vector2.Distance(pos, player);
            bool playerOutdoors = !world.PlayerIndoors;

            // 玩家靠近就停下來看著玩家（方便按 E）
            // 頭上有任務「!」的時候，遠遠看到玩家就站著等，不用追著跑
            bool waiting = talkMark != null && talkMark.enabled;
            if (playerOutdoors && toPlayer < (waiting ? 4f : 1.5f))
            {
                moving = false;
                if (body != null) body.flipX = player.x < pos.x;
                return;
            }

            // 小豆：玩家在附近就跟著跑
            if (def.Follows && playerOutdoors && toPlayer < 6f && toPlayer > 1.8f)
            {
                target = player + (pos - player).normalized * 1.4f;
                moving = true;
            }

            if (!moving)
            {
                idleT -= Time.fixedDeltaTime;
                if (idleT <= 0) PickTarget();
                return;
            }

            Vector2 d = target - pos;
            float dist = d.magnitude;
            if (dist < 0.08f)
            {
                moving = false;
                idleT = Random.Range(def.IdleMin, def.IdleMax);
                return;
            }
            float speed = def.Speed * DailyEvents.WalkMult;
            Vector2 dir = d / dist;
            float step = Mathf.Min(dist, speed * Time.fixedDeltaTime);
            int n = rb.Cast(dir, filter, hits, step + 0.05f);
            bool blocked = false;
            for (int i = 0; i < n; i++)
                if (hits[i].collider != null && !hits[i].collider.isTrigger) { blocked = true; break; }
            if (blocked)
            {
                stuckT += Time.fixedDeltaTime;
                if (stuckT > 0.25f) { moving = false; stuckT = 0; idleT = Random.Range(0.3f, 1f); }
                return;
            }
            stuckT = 0;
            rb.MovePosition(pos + dir * step);
            walkT += Time.fixedDeltaTime;
            if (body != null && Mathf.Abs(dir.x) > 0.2f) body.flipX = dir.x < 0;
        }

        void PickTarget()
        {
            var world = WorldPhase.Current;
            if (world == null) return;
            for (int tries = 0; tries < 12; tries++)
            {
                Vector2 c = home;
                // 饕客常常跑去餐館門口
                if (def.Foodie && Random.value < 0.35f && world.DinerDoor.HasValue) c = world.DinerDoor.Value + new Vector2(0, -1.5f);
                Vector2 p;
                if (def.Patrols)
                {
                    // 巡邏：只走水平或垂直
                    patrolAxis = 1 - patrolAxis;
                    float off = Random.Range(-Radius, Radius);
                    p = patrolAxis == 0 ? new Vector2(home.x + off, rb.position.y) : new Vector2(rb.position.x, home.y + off * 0.5f);
                }
                else p = c + Random.insideUnitCircle * Radius;
                if (!world.Walkable(p)) continue;
                target = p;
                moving = true;
                return;
            }
            idleT = Random.Range(def.IdleMin, def.IdleMax);
        }

        // ================================================================ 動畫、自言自語

        SpriteRenderer heartMark, talkMark;

        /// <summary>v0.69：有主線任務要說時，頭上冒「!」（和主線角色一樣）。</summary>
        void UpdateTalkMark()
        {
            if (heartCheckT <= Time.deltaTime)
            {
                bool talk = !hidden && (Story.HasTalk("town_" + townId) || Invite.Wanted(townId) || Voices.Wanted(townId)); // v0.70 送請帖
                if (talk && talkMark == null)
                {
                    var go = new GameObject("TalkMark");
                    go.transform.SetParent(transform, false);
                    talkMark = go.AddComponent<SpriteRenderer>();
                    talkMark.sprite = WorldArt.Get("Objects/talk_mark");
                    talkMark.sortingOrder = 32000;
                }
                if (talkMark != null) talkMark.enabled = talk;
            }
            if (talkMark != null && talkMark.enabled) talkMark.transform.localPosition = new Vector3(0, 1.85f + Mathf.Sin(Time.time * 4f) * 0.08f, 0);
        }

        float heartCheckT;

        void UpdateHeartMark()
        {
            if (heartMark == null) return;
            UpdateTalkMark();
            heartCheckT -= Time.deltaTime;
            if (heartCheckT <= 0)
            {
                heartCheckT = 0.5f;
                bool due = !hidden && def != null && GameState.Flag("town_met_" + townId) > 0 && TownsfolkData.HeartDue(townId);
                if (heartMark.gameObject.activeSelf != due) heartMark.gameObject.SetActive(due);
            }
            if (!heartMark.gameObject.activeSelf || body == null || body.sprite == null) return;
            float top = body.sprite.bounds.max.y * body.transform.localScale.y + body.transform.localPosition.y;
            heartMark.transform.localPosition = new Vector3(0, top + 0.4f + Mathf.Sin(Time.time * 4f) * 0.08f, 0);
            heartMark.sortingOrder = body.sortingOrder + 5;
        }

        void Update()
        {
            if (def == null || body == null) return;
            UpdateHeartMark();
            if (hidden) return;
            t += Time.deltaTime;
            float bob;
            if (def.Hovers) bob = 0.12f + Mathf.Sin(t * 3f) * 0.06f;
            else bob = moving ? Mathf.Abs(Mathf.Sin(walkT * 11f)) * 0.07f : 0f;
            body.transform.localPosition = new Vector3(0, bob, 0);
            float squash = moving || def.Hovers ? 1f : 1f + Mathf.Sin(t * 2.2f) * 0.012f;   // 站著時微微呼吸
            body.transform.localScale = new Vector3(1f, squash, 1f);
            body.sortingOrder = WorldArt.Order(transform.position.y);

            var world = WorldPhase.Current;
            if (world == null || GameManager.Blocked || world.PlayerIndoors) return;
            barkCd -= Time.deltaTime;
            float toPlayer = Vector2.Distance(transform.position, world.PlayerFeet);
            if (barkCd <= 0 && toPlayer < 3.5f)
            {
                barkCd = Random.Range(10f, 22f);
                if (Random.value < def.Chatty) world.Bark(transform, PickBark(), 3f);
            }
        }

        string PickBark()
        {
            var ev = DailyEvents.Today;
            string s;
            if (ev != null && def.EventBarks.TryGetValue(ev.Id, out s) && Random.value < 0.7f) return s;
            if (def.Follows && GameState.Flag("evt_drone_has") == GameState.Day && GameState.Flag("evt_drone_back") != GameState.Day)
                return "那是……小咻！？";
            return def.Barks[Random.Range(0, def.Barks.Length)];
        }

        // ================================================================ 聊天

        bool HasSpecialTalk()
        {
            if (Story.HasTalk("town_" + townId) || Invite.Wanted(townId) || Voices.Wanted(townId)) return true; // v0.69 主線任務、v0.70 請帖
            if (GameState.Flag("town_met_" + townId) == 0) return true;
            if (townId == "kid" && GameState.Flag("evt_drone_has") == GameState.Day && GameState.Flag("evt_drone_back") != GameState.Day) return true;
            if (townId == "traveler" && DailyEvents.Is("traveler_gift") && GameState.Flag("evt_gift_day") != GameState.Day) return true;
            return false;
        }

        /// <summary>v0.59：打開「請吃飯」選單，吃完播居民的反應。</summary>
        public void OpenGift(WorldPhase world)
        {
            if (def == null || !Calendar.Tastes.ContainsKey(townId)) return;
            if (GameState.Flag("town_met_" + townId) == 0) { Interact(world); return; }
            world.FacePlayerToward(transform.position);
            if (Calendar.GaveToday(townId))
            {
                DialogueBox.Play(new[] { new Line { Speaker = "town_" + townId, Text = "今天已經吃過你做的菜了，好飽！明天再說吧！" } }, null);
                return;
            }
            GiftPanel.Open(world.transform, townId, lines => DialogueBox.Play(lines, null));
        }

        public override void Interact(WorldPhase world)
        {
            world.FacePlayerToward(transform.position);
            if (body != null) body.flipX = world.PlayerFeet.x < transform.position.x;
            moving = false;
            idleT = 2f;
            // v0.69：居民也會交代主線任務
            if (Story.HasTalk("town_" + townId)) { GameState.Flags["town_met_" + townId] = 1; Story.TalkTo("town_" + townId, null); return; }
            string sp = "town_" + townId;
            if (Voices.Wanted(townId))
            {
                DialogueBox.Play(new[] { new Line { Speaker = sp, Text = Voices.Table[townId] } }, () => Voices.Hear(townId));
                return;
            }
            if (Invite.Wanted(townId))
            {
                Invite.Give(townId);
                world.Float(transform.position + Vector3.up * 2.2f, "請帖送到了！", Ui.Cyan);
                DialogueBox.Play(new[] { new Line { Speaker = sp, Text = Invite.Says[townId] } }, null);
                return;
            }
            var lines = new List<Line>();
            var rewards = new List<KeyValuePair<string, int>>();
            int heartsGain = 0;
            List<Line> side;
            int sideHearts;
            HeartEvent hev;

            if (GameState.Flag("town_met_" + townId) == 0)
            {
                GameState.Flags["town_met_" + townId] = 1;
                lines.Add(new Line { Speaker = sp, Text = def.Intro });
                lines.Add(new Line { Speaker = null, Text = "<size=22>" + def.Title + "・" + def.Name + "\n" + def.Personality + "</size>" });
            }
            else if (townId == "kid" && GameState.Flag("evt_drone_has") == GameState.Day && GameState.Flag("evt_drone_back") != GameState.Day)
            {
                GameState.Flags["evt_drone_back"] = GameState.Day;
                lines.Add(new Line { Speaker = sp, Text = "小咻！！是小咻！！主廚你找到它了！！\n謝謝你謝謝你！這是我的零用錢，給你！" });
                GameState.Money += 80;
                rewards.Add(new KeyValuePair<string, int>("$", 80));
                heartsGain += 2;
            }
            else if (townId == "traveler" && DailyEvents.Is("traveler_gift") && GameState.Flag("evt_gift_day") != GameState.Day)
            {
                GameState.Flags["evt_gift_day"] = GameState.Day;
                var crops = GameState.Crops.Where(c => c.Id != "iceberry" || GameState.IceberryKnown).ToArray();
                var rng = new System.Random(GameState.Day);
                var c1 = crops[rng.Next(crops.Length)].Id;
                var c2 = crops[rng.Next(crops.Length)].Id;
                lines.Add(new Line { Speaker = sp, Text = "這些種子跟著我走了好幾顆星球，也該找個地方落地了。\n送你，好好種。" });
                Give("seed:" + c1, 3, rewards);
                Give("seed:" + c2, 3, rewards);
            }
            else if ((hev = TownsfolkData.DueHeartEvent(townId)) != null)
            {
                // v0.43 心事件（2 顆心、8 顆心；5 顆心的在 SideContent）
                GameState.Flags["hev" + hev.Hearts + "_" + townId] = 1;
                lines.Add(Cinematic.HeartCard(def, TownsfolkData.Hearts(townId), hev.Title));
                lines.AddRange(TownsfolkData.EventLines(townId, hev.Lines));
                if (hev.Keepsake != null) lines.Add(new Line { Text = "收到紀念品「" + Ui.Y(hev.Keepsake) + "」，已經掛上開墾紀錄牆。" });
                if (townId == "farmer" && hev.Hearts >= 8) GameState.Flags["ancient_field"] = 1;
                heartsGain += 1;
                Story.AddStat("heart_events");
            }
            else if ((side = SideContent.Talk(townId, sp, out sideHearts, rewards)) != null)
            {
                lines.AddRange(side);
                heartsGain += sideHearts;
            }
            else
            {
                var ev = DailyEvents.Today;
                string s;
                if (ev != null && def.EventTalk.TryGetValue(ev.Id, out s) && GameState.Flag("town_evt_" + townId) != GameState.Day)
                {
                    GameState.Flags["town_evt_" + townId] = GameState.Day;
                    lines.Add(new Line { Speaker = sp, Text = s });
                }
                else
                {
                    var pool = def.Talk[TownsfolkData.Tier(townId)];
                    int k = GameState.Flag("town_line_" + townId) % pool.Length;
                    GameState.Flags["town_line_" + townId] = k + 1;
                    lines.Add(new Line { Speaker = sp, Text = pool[k] });
                }
            }

            // 每天第一次聊天：信任 +1（v0.44：節慶當天再 +1；生日當天會先說一句）
            if (GameState.Flag("town_day_" + townId) != GameState.Day)
            {
                GameState.Flags["town_day_" + townId] = GameState.Day;
                heartsGain += 1;
                var fes = Calendar.Today;
                if (fes != null)
                {
                    heartsGain += 1;
                    lines.Add(new Line { Speaker = sp, Text = fes.Name + "快樂！今天整個殖民地都好熱鬧。" });
                }
                if (Calendar.IsBirthday(townId))
                    lines.Insert(0, new Line { Speaker = sp, Text = "今天是我登陸火星的紀念日。" + (Calendar.GaveToday(townId) ? "謝謝你今天請我吃飯。" : "好想吃點家鄉的味道啊……") });
                // v0.59：信任到 2，會說出自己想念的家鄉菜
                GiftTaste gt;
                if (Calendar.Tastes.TryGetValue(townId, out gt) && GameState.Flag("homehint_" + townId) == 0 && TownsfolkData.Hearts(townId) + heartsGain >= 2)
                {
                    GameState.Flags["homehint_" + townId] = 1;
                    lines.Add(new Line { Speaker = sp, Text = "我的家鄉是" + Calendar.HomeTownOf(townId) + "。……好久沒吃到" + Calendar.HomeDishName(townId) + "了，好想念那個味道。" });
                    lines.Add(new Line { Text = def.Name + "的家鄉菜是" + Ui.Y(Calendar.HomeDishName(townId)) + "！做好之後靠近按 " + Ui.Key("Q") + " 請他吃，信任會大增。" });
                }
            }
            int before = TownsfolkData.Hearts(townId);
            if (heartsGain > 0) TownsfolkData.AddHearts(townId, heartsGain);
            int after = TownsfolkData.Hearts(townId);

            if (after >= TownsfolkData.GiftHearts && GameState.Flag("town_gift_" + townId) == 0)
            {
                GameState.Flags["town_gift_" + townId] = 1;
                lines.Add(new Line { Speaker = sp, Text = def.GiftLine });
                foreach (var kv in def.Gift) Give(kv.Key, kv.Value, rewards);
            }
            if (after > before && (before < 3 && after >= 3 || before < 7 && after >= 7))
                lines.Add(new Line { Speaker = null, Text = "你和" + def.Name + "變得更熟了。（信任 " + after + "/" + TownsfolkData.MaxHearts + "）" });

            Vector3 at = transform.position + Vector3.up * 2.2f;
            DialogueBox.Play(lines.ToArray(), () =>
            {
                if (after > before) world.Float(at, "信任 +" + (after - before), GameState.Hex("#ff8ab0"));
                for (int i = 0; i < rewards.Count; i++)
                {
                    var r = rewards[i];
                    string name = r.Key == "$" ? "資金" : r.Key.StartsWith("seed:") ? GameState.Crop(r.Key.Substring(5)).SeedName : GameState.ItemName(r.Key);
                    world.Float(at + Vector3.up * (0.6f * (i + 1)), "+" + (r.Key == "$" ? "$" + r.Value : r.Value + " " + name), Ui.Yellow);
                }
            });
        }

        static void Give(string id, int n, List<KeyValuePair<string, int>> log)
        {
            if (id.StartsWith("seed:")) GameState.Seeds[id.Substring(5)] += n;
            else if (GameState.IsMineral(id)) GameState.Minerals[id] += n;
            else GameState.Storage[id] += n;
            log.Add(new KeyValuePair<string, int>(id, n));
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            var d = TownsfolkData.Get(townId);
            Gizmos.color = new Color(0.5f, 1f, 0.6f, 0.6f);
            Gizmos.DrawWireSphere(Application.isPlaying ? (Vector3)home : transform.position, radiusOverride > 0 ? radiusOverride : (d != null ? d.Radius : 4f));
        }
    }
}
