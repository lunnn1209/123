using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// 早上的開放世界（正上方俯視）：農場、殖民地小鎮、荒地、地底氣閘。
    /// 地圖本身是 Resources/World/WorldMap.prefab，在 Unity 編輯器裡用 Tilemap 和拖拉物件編輯；
    /// 這個類別只負責：玩家移動、鏡頭、種田、互動（按 E）、HUD。
    /// 世界座標：1 格 = 1 單位，x 往右、y 往上。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public partial class WorldPhase : MonoBehaviour
    {
        public static WorldPhase Current;
        public Action Finished;

        const float SPEED = 5f, REACH = 1.7f;
        static readonly string[] SLOTS = { "hoe", "can", "seed:wheat", "seed:potato", "seed:tomato", "seed:strawberry", "sprinkler", "seed:iceberry" };

        WorldMap map;
        Camera cam;
        Bounds bounds;
        Rigidbody2D body;
        SpriteRenderer player;
        Vector2 facing = Vector2.down, moveInput;
        float walkT, msgT, areaCheckT;
        int slot;
        Vector2Int target;
        bool targetValid, ended;
        string areaName = "";

        Tilemap soil;
        FarmArea[] farmAreas;
        Interactable[] interactables;
        AreaZone[] zones;
        InteriorRoom[] rooms;
        InteriorRoom room;          // 現在在哪個室內（null = 戶外）
        Bounds outdoorBounds;
        DoorLink[] doors;
        float doorCooldown;
        Image fade;
        bool fading;
        Interactable focus;
        readonly Dictionary<Vector2Int, SpriteRenderer> crops = new Dictionary<Vector2Int, SpriteRenderer>();
        readonly Dictionary<Vector2Int, SpriteRenderer> sprinklerObjs = new Dictionary<Vector2Int, SpriteRenderer>();
        SpriteRenderer cursor;

        // 鏡頭原本的設定（離開時還原給其他階段）
        bool camWasOrtho;
        CameraClearFlags camFlags;
        Color camBg;

        Canvas canvas;
        Text infoLabel, hintLabel, msgLabel, promptLabel, areaLabel;
        Image energyFill, waterFill;
        GameObject msgPanel, shopPanel, promptPanel, areaPanel;
        float areaT;
        readonly List<Image> slotBg = new List<Image>();
        readonly List<Text> slotCount = new List<Text>();
        readonly List<KeyValuePair<Text, float>> floats = new List<KeyValuePair<Text, float>>();
        readonly List<Vector3> floatWorld = new List<Vector3>();

        // 居民頭上的對話框
        class BarkUi { public Transform who; public GameObject panel; public Text label; public float t; }
        readonly List<BarkUi> barks = new List<BarkUi>();
        // 隨機事件的畫面效果
        Image eventTint;
        readonly List<RectTransform> dust = new List<RectTransform>();
        DoorLink dinerDoor;
        readonly List<SpriteRenderer> occluders = new List<SpriteRenderer>();

        // ================================================================ 建立

        void Start()
        {
            Current = this;
            cam = GameManager.I.Cam;
            camWasOrtho = cam.orthographic;
            camFlags = cam.clearFlags;
            camBg = cam.backgroundColor;
            cam.orthographic = true;
            cam.transform.rotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = GameState.Hex("#3a1c12");
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            GameManager.I.SetAmbient(Color.white);

            BuildUi();

            var prefab = Resources.Load<GameObject>("World/WorldMap");
            if (prefab == null)
            {
                ShowMsg("找不到世界地圖！請在 Unity 選單執行 Mars Diner → World → Rebuild Default World", 999f);
                return;
            }
            map = Instantiate(prefab, transform).GetComponent<WorldMap>();
            map.name = "WorldMap";
            // v0.40 殖民地成長：先擺裝飾（這時房子都還在，空位才算得準），還沒看過的新階段先藏起來
            var growthGo = new GameObject("ColonyGrowth");
            growthGo.transform.SetParent(map.transform, false);
            growth = growthGo.AddComponent<ColonyGrowth>();
            growth.Build(map, Mathf.Min(Goals.Stage, GameState.Flag("stage_seen")));
            TownsfolkData.Register();
            var arrivals = Village.Evening ? new List<Colony.Arrival>() : Colony.ProcessArrivals();
            ApplyColony();
            if (!Village.Evening) DailyEvents.SetupWorld(map, map.transform);
            bounds = outdoorBounds = map.WorldBounds();
            if (GameState.Flag("ancient_field") > 0) AddAncientField();
            AddIceFishingSpot();
            farmAreas = map.GetComponentsInChildren<FarmArea>(true);
            if (Ranch.Built) AddRanch();
            AddVillage(); // v0.67
            AddAftermath(); // v0.71 結局之後的世界
            farmAreas = map.GetComponentsInChildren<FarmArea>(true);
            interactables = map.GetComponentsInChildren<Interactable>(true);
            SetupEventSpots(); // v0.69 事件物件（空投艙、漏氣管線、商船…）
            if (!Village.Evening) AddKept(); // v0.74 路標旗、修好的暖爐
            foreach (var c in map.GetComponentsInChildren<BoxCollider2D>(true)) if (c.name == "Stool") c.enabled = false; // v0.75 餐館裡的椅子不擋路（從門口直直往上走會卡在椅子邊邊）
            zones = map.GetComponentsInChildren<AreaZone>(true);
            rooms = map.GetComponentsInChildren<InteriorRoom>(true);
            doors = map.GetComponentsInChildren<DoorLink>(false); // 還沒蓋好的建築，門也一起藏起來了
            foreach (var d in doors) if (d != null && d.name == "Door_diner") dinerDoor = d;

            // 地圖上的靜態圖片依 Y 排序（越下面越前面）；Tilemap 已經在編輯器設好 -5000 以下的順序
            foreach (var sr in map.GetComponentsInChildren<SpriteRenderer>(true)) WorldArt.Sort(sr);
            // 高的東西（房子、建好的建築、圓頂…）：人物走到後面時變半透明
            foreach (var sr in map.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.GetComponentInParent<Townsfolk>() == null && sr.GetComponent<NpcActor>() == null && (sr.GetComponentInParent<InteriorRoom>() == null || (sr.GetComponentInParent<VillageRoom>() != null && sr.name != "Glow")))
                    occluders.Add(sr);
            SpawnFurniture(); // v0.52：擺出來的家具（要在上面的排序之後，地毯才會在最下面）
            if (!Village.Evening) AddPadRing(true); // v0.75 停機坪（畫在地上，也要在排序之後）

            // 農地的土（翻土／澆水）疊在地面上
            var sgo = new GameObject("Soil");
            sgo.transform.SetParent(map.grid.transform, false);
            soil = sgo.AddComponent<Tilemap>();
            var str = sgo.AddComponent<TilemapRenderer>();
            str.sortingOrder = -4900;

            BuildPlayer();
            if (Village.Evening && village != null) PlaceAtVillage();
            UpdateRoom();

            var cgo = new GameObject("Cursor");
            cgo.transform.SetParent(transform, false);
            cursor = cgo.AddComponent<SpriteRenderer>();
            cursor.sprite = WorldArt.FromArt("tile_cursor", false);
            cursor.sortingOrder = -4700;

            GameState.MigrateFarmToGreenhouse();
            foreach (var c in GameState.Farm.Keys.ToList()) RefreshTile(c);
            RefreshHotbar();
            SnapCamera(true);
            if (Village.Evening) return; // v0.67：傍晚只逛村子，早上的訊息都不播
            SideContent.EnsureOrder();
            if (SideContent.DayInSeason == 1 && GameState.Day > 1)
                ShowMsg("季節更替：" + SideContent.SeasonNames[SideContent.Season] + "開始了！種子商店換上當季種子。", 5f);
            else
            ShowMsg("第 " + GameState.Day + " 個火星日・早上｜" + (GameState.Has("farm") || Colony.Legacy ? "出門照顧農場、逛逛殖民地" : "到殖民地的鷹架建地蓋房子") + "，準備好就跟著地上的黃色箭頭出南門，搭接駁探測車出發探勘", 5f);

            // 移民船抵達（v0.36）
            if (arrivals.Count > 0)
            {
                var names = string.Join("、", arrivals.Select(a => a.Name).ToArray());
                bool visitor = arrivals.All(a => a.Visitor);
                DialogueBox.Play(new[]
                {
                    new Line { Speaker = null, Text = visitor ? "一艘小型穿梭機降落在殖民地南邊。\n" + names + "來訪了！" : "清晨，移民船降落在殖民地南邊的停機坪。\n" + names + "搬進了赤岩殖民地！" },
                    new Line { Speaker = "kettle", Text = visitor ? "嗶！有貴客！主廚，今晚要拿出真本事了！" : "嗶嗶！殖民地變熱鬧了！新來的人晚上也會來餐館吃飯喔！" },
                }, null);
            }

            // v0.38：地球總部週報（每 7 天）
            if (Goals.PendingReview != null)
            {
                var rv = Goals.PendingReview;
                Goals.PendingReview = null;
                if (DialogueBox.Active) ShowMsg(rv.Replace("\n", "　"), 6f);
                else DialogueBox.Play(new[] { new Line { Speaker = null, Text = rv } }, null);
            }

            // v0.38：第一次看到目標系統時，小鍋說明一次
            if (Goals.PendingTip && !DialogueBox.Active)
            {
                Goals.PendingTip = false;
                DialogueBox.Play(new[]
                {
                    new Line { Speaker = "kettle", Text = "主廚！右上角多了" + Ui.Y("今日目標") + "：每天 3 件小事，全部做完有獎金。" },
                    new Line { Speaker = "kettle", Text = "還有" + Ui.Y("地球總部評鑑") + "：每 7 天看一次殖民地的成績，達標就撥補助金下來！" },
                    new Line { Speaker = "kettle", Text = "蓋房子、居民搬來、完成任務都會讓" + Ui.Y("殖民地等級") + "上升，每升一級都有好東西。一起把赤岩殖民地變成火星第一！" },
                }, null);
            }

            // v0.37：有餐館之後第一次早上，小鍋介紹熱門菜、極品食材、紀錄牆
            if (Kitchen.PendingTip && !DialogueBox.Active)
            {
                Kitchen.PendingTip = false;
                var t = Kitchen.Trend;
                DialogueBox.Play(new[]
                {
                    new Line { Speaker = "kettle", Text = "主廚！殖民地的頻道每天都會推一道「今晚熱門菜」" + (t != null ? "，今天是" + Ui.Y(t.Name) : "") + "。放進菜單的話售價 ×1.5，沒放的話客人會失望喔。" },
                    new Line { Speaker = "kettle", Text = "地底按 " + Ui.Key("Q") + " 丟電擊網，可以活捉生物！活捉的是" + Ui.Y("極品★") + "食材，做成的菜也是 ×1.5。收成時也有機會收到極品。" },
                    new Line { Speaker = "kettle", Text = "還有，家裡牆上的" + Ui.Y("開墾紀錄牆") + "：把收成和礦物交上去，就能拿到加工機、多一格菜單之類的好東西！" },
                }, null);
            }

            // v0.41：火星生物圖鑑介紹
            if (Bestiary.PendingTip && !DialogueBox.Active)
            {
                Bestiary.PendingTip = false;
                DialogueBox.Play(new[]
                {
                    new Line { Speaker = "kettle", Text = "主廚！地球的生物學家傳訊息來：火星地底好像不只有甲殼蟲，每一層都住著不一樣的生物！" },
                    new Line { Speaker = "kettle", Text = "有的會躲起來偽裝成石頭、有的會飛、有的一看到人就逃。那種怕雷射的要用" + Ui.Y("電擊網") + " " + Ui.Key("Q") + " 才抓得到。" },
                    new Line { Speaker = "kettle", Text = "第一次抓到或打倒就會記進" + Ui.Y("火星生物圖鑑") + "，按 " + Ui.Key("G") + " 隨時可以看。收集越多種，地球給的獎勵越多！" },
                }, null);
            }

            // v0.44：節慶早上的說明＋行事曆介紹
            if (GameState.Flag("tip_v44") == 0 && GameState.Flag("opening") > 0 && !DialogueBox.Active)
            {
                GameState.Flags["tip_v44"] = 1;
                DialogueBox.Play(new[]
                {
                    new Line { Speaker = "kettle", Text = "主廚！小鍋做了一本" + Ui.Y("行事曆") + "，按 " + Ui.Key("C") + " 就能看。每一季都有一個節慶！" },
                }, null);
            }
            // v0.76：有居民搬來以後才教請客
            if (GameState.Flag("tip_gift") == 0 && Colony.Arrived("farmer") && !DialogueBox.Active)
            {
                GameState.Flags["tip_gift"] = 1;
                DialogueBox.Play(new[]
                {
                    new Line { Speaker = "kettle", Text = "主廚！有鄰居了！行事曆（" + Ui.Key("C") + "）上，小鍋把大家登陸火星的紀念日都記好了！" },
                    new Line { Speaker = "kettle", Text = "走到居民旁邊按 " + Ui.Key("Q") + " 可以" + Ui.Y("請他吃一道菜") + "。每個人都想念地球的家鄉菜，做對了信任會大增，登陸紀念日還會加倍喔！" },
                }, null);
            }
            if (Calendar.Today != null && Calendar.PendingMorning) StartCoroutine(FestivalIntro());
            // 新遊戲第 1 天資訊已經很多了，第 3 天以後再提醒
            if (GameState.Flag("tip_v52") == 0 && GameState.Flag("opening") > 0 && GameState.Day >= 3)
            {
                GameState.Flags["tip_v52"] = 1;
                Automation.Report = (string.IsNullOrEmpty(Automation.Report) ? "" : Automation.Report + "\n") +
                                    "小提示：按 " + Ui.Key("H") + " 打開家具目錄，買家具擺在家裡、溫室農場或戶外。";
            }
            if (!string.IsNullOrEmpty(Automation.Report)) StartCoroutine(AutoReport());
            // v0.45：技能介紹
            if (GameState.Flag("tip_v45") == 0 && GameState.Flag("opening") > 0 && !DialogueBox.Active)
            {
                GameState.Flags["tip_v45"] = 1;
                DialogueBox.Play(new[]
                {
                    new Line { Speaker = "kettle", Text = "主廚！你的四項" + Ui.Y("技能") + "：農耕、探勘、料理、經營，做越多就越厲害，按 " + Ui.Key("K") + " 可以看。" },
                    new Line { Speaker = "kettle", Text = "升到 4、6、8、10 級會拿到" + Ui.Y("殖民地徽章") + "，裝在徽章欄才有效果，隨時可以換搭配喔！" },
                }, null);
            }

            // 今天有隨機事件：第一次進來時播一段說明
            // v0.69：前面有別的對話就等它播完（以前會直接跳過，看不到事件說明）
            StartCoroutine(EventIntro());

            FlowerNews(); // v0.75 向日葵開花
            // v0.75：電擊網用完了、任務又要用，小鍋補幾張（補給站可能還沒蓋）
            if (!Story.AllDone && Story.State == 1 && Story.Current.Key == "netted" && Kitchen.Nets == 0) { Kitchen.Nets += 3; ShowMsg("小鍋連夜織了 3 張電擊網，放在你的背包裡。", 5f); }

            // v0.67：密道開通（舊存檔過了第 3 章也會看到一次）
            if (GameState.Flag("tip_v67") == 0 && Village.PassageOpen && !DialogueBox.Active)
            {
                GameState.Flags["tip_v67"] = 1;
                DialogueBox.Play(new[]
                {
                    new Line { Speaker = "kettle", Text = "嗶！主廚，咕嚕挖了一整夜，在西門外的荒地開了一條" + Ui.Y("密道") + "，直接通到" + Ui.C("晶語族的村子") + "！" },
                    new Line { Speaker = "kettle", Text = "早上也可以走路去逛囉！村子裡有交換攤，拿農場種的東西就能換地底的寶貝。" + Ui.Key("M") + " 地圖上有標。" },
                }, null);
            }

            // v0.40：殖民地升階演出（等前面的對話都播完）
            if (Goals.Stage > GameState.Flag("stage_seen")) StartCoroutine(StageCeremony());
        }

        // ================================================================ 開墾（v0.36）

        /// <summary>
        /// 還沒蓋的建築藏起來、換成鷹架建地；還沒搬來的人藏起來；
        /// 已經搬來、但家還沒蓋好的主線角色，先待在著陸艙旁邊。
        /// </summary>
        void ApplyColony()
        {
            foreach (var g in map.GetComponentsInChildren<BuildGate>(true)) g.Refresh();
            foreach (var c in map.GetComponentsInChildren<ConstructionSite>(true)) c.Refresh();
            var home = map.transform.Find("Objects/House_home");
            if (home == null) home = FindDeep(map.transform, "House_home");
            Vector3 camp = home != null ? home.position + new Vector3(4.6f, -2.2f, 0) : Vector3.zero;
            int k = 0;
            foreach (var n in map.GetComponentsInChildren<NpcActor>(true))
            {
                if (!Colony.Arrived(n.npcId)) { n.gameObject.SetActive(false); continue; }
                n.gameObject.SetActive(true);
                string b;
                if (Colony.Homes.TryGetValue(n.npcId, out b) && !GameState.Has(b))
                    n.transform.position = camp + new Vector3(1.4f * k++, 0, 0);
            }
        }

        /// <summary>v0.36：房子剛蓋好，還在著陸艙旁邊等的居民馬上搬進去（站到新房子門口）。</summary>
        void MoveHomeIn()
        {
            var home = FindDeep(map.transform, "House_home");
            if (home == null) return;
            Vector3 camp = home.position + new Vector3(4.6f, -2.2f, 0);
            foreach (var n in map.GetComponentsInChildren<NpcActor>(false))
            {
                string b;
                if (!Colony.Homes.TryGetValue(n.npcId, out b) || !GameState.Has(b)) continue;
                if (Vector2.Distance(n.transform.position, camp) > 6f) continue;
                var h = FindDeep(map.transform, GameState.Building(b).House);
                if (h != null) n.transform.position = h.position + new Vector3(1.6f, -1.4f, 0);
            }
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = FindDeep(c, name); if (r != null) return r; }
            return null;
        }

        // ================================================================ 給居民、事件用的查詢

        public bool HasPlayer { get { return player != null; } }
        public Vector2 PlayerFeet { get { return player != null ? Feet : Vector2.zero; } }
        public bool PlayerIndoors { get { return room != null; } }
        public Vector2? DinerDoor { get { return dinerDoor != null ? (Vector2?)dinerDoor.Point : null; } }

        /// <summary>戶外、不是牆、沒有東西擋住的位置（居民挑目的地用）。</summary>
        public bool Walkable(Vector2 p)
        {
            if (map == null) return false;
            if (p.x < outdoorBounds.min.x + 2.5f || p.x > outdoorBounds.max.x - 2.5f || p.y < outdoorBounds.min.y + 2.5f || p.y > outdoorBounds.max.y - 2.5f) return false;
            if (map.IsWall(map.WorldToCell(p))) return false;
            var hit = Physics2D.OverlapBox(p + new Vector2(0, 0.15f), new Vector2(0.8f, 0.5f), 0f);
            return hit == null || hit.isTrigger;
        }

        /// <summary>在某人頭上冒一個對話框。</summary>
        public void Bark(Transform who, string text, float dur)
        {
            if (canvas == null || who == null) return;
            BarkUi b = barks.Find(x => x.who == who);
            if (b == null)
            {
                var p = Ui.Panel(canvas.transform, 0, "ui_panel", 8, 0);
                p.transform.SetSiblingIndex(1);
                b = new BarkUi { who = who, panel = p.gameObject };
                b.label = Ui.Label(p.transform, "", 18, null, false);
                barks.Add(b);
            }
            b.label.text = text;
            b.t = dur;
            b.panel.SetActive(true);
        }

        void UpdateBarks()
        {
            for (int i = barks.Count - 1; i >= 0; i--)
            {
                var b = barks[i];
                if (b.who == null) { Destroy(b.panel); barks.RemoveAt(i); continue; }
                b.t -= Time.deltaTime;
                bool show = b.t > 0 && !GameManager.Blocked && room == null;
                b.panel.SetActive(show);
                if (show) PlaceAtWorld((RectTransform)b.panel.transform, b.who.position + new Vector3(0, 2.15f, 0));
            }
        }

        void UpdateEventFx()
        {
            UpdateRain(); // v0.71
            if (dust.Count == 0) return;
            bool on = room == null;
            float w = ((RectTransform)canvas.transform).rect.width, h = ((RectTransform)canvas.transform).rect.height;
            for (int i = 0; i < dust.Count; i++)
            {
                var d = dust[i];
                d.gameObject.SetActive(on);
                var p = d.anchoredPosition;
                p.x += (260f + (i % 5) * 70f) * Time.deltaTime;
                p.y += Mathf.Sin(Time.time * 2f + i) * 20f * Time.deltaTime;
                if (p.x > w / 2 + 20) { p.x = -w / 2 - 20; p.y = UnityEngine.Random.Range(-h / 2, h / 2); }
                d.anchoredPosition = p;
            }
            if (eventTint != null) eventTint.gameObject.SetActive(on);
        }

        void BuildPlayer()
        {
            var spawn = map.GetComponentInChildren<PlayerSpawn>(true);
            var go = new GameObject("Player");
            go.transform.SetParent(transform, false);
            go.transform.position = spawn != null ? spawn.transform.position : bounds.center;
            player = go.AddComponent<SpriteRenderer>();
            player.sprite = WorldArt.Get("Chars/player_down_0");
            body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.6f, 0.3f);
            col.offset = new Vector2(0f, 0.15f);
        }

        void OnDestroy()
        {
            bool replaced = Current != null && Current != this; // 已經有新的早上接手（例如重新開始早上），相機設定不要還原
            if (Current == this) Current = null;
            if (cam != null && !replaced)
            {
                cam.orthographic = camWasOrtho;
                cam.clearFlags = camFlags;
                cam.backgroundColor = camBg;
            }
        }

        // ================================================================ 主迴圈

        void Update()
        {
            if (ended || map == null) return;
            if (GameManager.Blocked)
            {
                moveInput = Vector2.zero;
                UpdateUi();
                return;
            }

            int num = Keys.NumberPressed;
            if (num >= 1 && num <= SLOTS.Length) SelectSlot(num - 1);

            // 全圖（M）／背包（I）
            if (overlays == null && player != null && map != null)
            {
                overlays = gameObject.AddComponent<WorldOverlays>();
                overlays.map = map;
                overlays.player = player.transform;
                overlays.canvas = canvas.transform;
            }
            if (overlays != null)
            {
                if (overlays.Open) { moveInput = Vector2.zero; UpdateUi(); return; }
                if (!shopPanel.activeSelf && Keys.MapPressed) { overlays.Toggle("map"); return; }
                if (!shopPanel.activeSelf && Keys.InvPressed) { overlays.Toggle("inv"); return; }
            }
            // v0.44 行事曆（C）；v0.59 請吃飯（靠近居民按 Q）
            if (!shopPanel.activeSelf && supply == null && wallScreen == null && !cinematic && !CalendarPanel.IsOpen && !GiftPanel.IsOpen && !RanchPanel.IsOpen && !FurniturePanel.IsOpen && !BarterPanel.IsOpen && !RunePuzzle.IsOpen && !TimingPanel.IsOpen && !LightPuzzle.IsOpen && !MiniPanel.AnyOpen && !RadioPanel.IsOpen && !racing && !driving && placingDef < 0)
            {
                if (Keys.CalendarPressed) { CalendarPanel.Open(transform, true); moveInput = Vector2.zero; return; }
                if (Keys.SkillsPressed && !SkillsPanel.IsOpen) { SkillsPanel.Open(transform, true); moveInput = Vector2.zero; return; }
                var pondTank = focus as WaterTank;
                if (Keys.NetKeyPressed && pondTank != null && pondTank.gameObject.name == "PondWater" && !DialogueBox.Active)
                {
                    StartFishing("pond");
                    moveInput = Vector2.zero;
                    return;
                }
                var tf = focus as Townsfolk;
                if (Keys.NetKeyPressed && tf != null && tf.Available && !DialogueBox.Active)
                {
                    tf.OpenGift(this);
                    moveInput = Vector2.zero;
                    return;
                }
            }
            if (GiftPanel.IsOpen || CalendarPanel.IsOpen || SkillsPanel.IsOpen || FishingGame.IsOpen || RanchPanel.IsOpen || FurniturePanel.IsOpen || BarterPanel.IsOpen || RunePuzzle.IsOpen || TimingPanel.IsOpen || LightPuzzle.IsOpen || MiniPanel.AnyOpen || RadioPanel.IsOpen) { moveInput = Vector2.zero; UpdateUi(); return; }
            // v0.41 火星生物圖鑑（G）
            if (Keys.BookPressed && !shopPanel.activeSelf && supply == null && wallScreen == null && !cinematic && !BestiaryPanel.IsOpen)
            {
                BestiaryPanel.OpenStandalone(transform);
                moveInput = Vector2.zero;
                return;
            }

            if (supply != null || wallScreen != null || cinematic) { moveInput = Vector2.zero; UpdateUi(); return; }

            if (shopPanel.activeSelf)
            {
                moveInput = Vector2.zero;
                if (Keys.UsePressed || Keys.ShopPressed) ToggleShop();
                UpdateUi();
                return;
            }

            moveInput = new Vector2((Keys.Right ? 1 : 0) - (Keys.Left ? 1 : 0), (Keys.Up ? 1 : 0) - (Keys.Down ? 1 : 0));
            if (moveInput.sqrMagnitude > 0.01f)
            {
                moveInput.Normalize();
                facing = Mathf.Abs(moveInput.x) > Mathf.Abs(moveInput.y) ? new Vector2(Mathf.Sign(moveInput.x), 0) : new Vector2(0, Mathf.Sign(moveInput.y));
                walkT += Time.deltaTime;
            }
            else walkT = 0;

            doorCooldown -= Time.deltaTime;
            if (!fading && doorCooldown <= 0 && moveInput.sqrMagnitude > 0.01f)
                foreach (var d in doors)
                    if (d != null && d.Available && Vector2.Dot(moveInput, d.walkIn.normalized) > 0.7f && NearDoor(d))
                    {
                        UseDoor(d);
                        break;
                    }

            // v0.52 自由擺放裝飾：擺放模式時不用工具
            if (placingDef >= 0 && !fading) { UpdatePlacing(); UpdateUi(); return; }
            if (Keys.DecorPressed && !fading)
            {
                if (DecorAreaOk()) { FurniturePanel.Open(this); moveInput = Vector2.zero; return; }
                ShowMsg("家具只能擺在家裡、溫室農場和戶外。", 2f);
            }
            UpdateField(); // v0.69 地表任務、賽跑、護送
            UpdateFocus();
            UpdateTarget();
            if (racing || driving || convoyEnd == Time.frameCount) focus = null;
            if (fading) { UpdateUi(); return; }
            if (Keys.UsePressed && focus != null) focus.Interact(this);
            else
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (Keys.ActionPressed || (Keys.MouseDown && !overUi)) UseTool();
            }
            UpdateUi();
        }

        void FixedUpdate()
        {
            if (body != null) body.linearVelocity = moveInput * SPEED * raceMult * carryMult + (GameManager.Blocked ? Vector2.zero : gustVel); // v0.71 陣風
        }

        void LateUpdate()
        {
            if (map == null || player == null) return;
            string dir = facing.y > 0.5f ? "up" : (facing.y < -0.5f ? "down" : "side");
            int frame = walkT > 0 ? 1 + ((int)(walkT / 0.15f) % 2) : 0;
            var s = WorldArt.Get("Chars/player_" + dir + "_" + frame);
            if (s != null) player.sprite = s;
            player.flipX = dir == "side" && facing.x < 0;
            WorldArt.Sort(player);
            UpdateOccluders();
            if (!cinematic) SnapCamera(false);
            if (village != null && room != null && room.gameObject == village.gameObject) cam.backgroundColor = village.RockColor;
        }

        /// <summary>人物在高物件後面（物件底部以上、圖片範圍內）時，物件變半透明，看得到人物。</summary>
        void UpdateOccluders()
        {
            var b = player.bounds;
            Vector2 feet = player.transform.position;
            for (int i = 0; i < occluders.Count; i++)
            {
                var sr = occluders[i];
                if (sr == null || !sr.enabled || sr.sprite == null) continue;
                var o = sr.bounds;
                if (o.size.y < 1.8f && sr.color.a >= 1f) continue;   // 矮的東西不會擋住人物（建好的建築會變高，所以每次都檢查）
                bool behind = o.size.y >= 1.8f && feet.y > sr.transform.position.y + 0.05f && b.min.y < o.max.y - 0.1f &&
                              b.max.x > o.min.x + 0.2f && b.min.x < o.max.x - 0.2f;
                var c = sr.color;
                float target = behind ? 0.45f : 1f;
                c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 4f);
                sr.color = c;
            }
        }

        /// <summary>鏡頭跟著玩家，像素對齊（整數倍放大），而且不拍到地圖外面。</summary>
        void SnapCamera(bool instant)
        {
            int scale = Mathf.Max(1, Mathf.RoundToInt(Screen.height / 270f));
            float size = Screen.height / (2f * WorldArt.PPU * scale);
            cam.orthographicSize = size;
            float halfW = size * cam.aspect;
            Vector3 p = player.transform.position + new Vector3(0, 0.75f, 0);
            float x = bounds.size.x > halfW * 2 ? Mathf.Clamp(p.x, bounds.min.x + halfW, bounds.max.x - halfW) : bounds.center.x;
            float y = bounds.size.y > size * 2 ? Mathf.Clamp(p.y, bounds.min.y + size, bounds.max.y - size) : bounds.center.y;
            float unit = 1f / (WorldArt.PPU * scale);
            x = Mathf.Round(x / unit) * unit;
            y = Mathf.Round(y / unit) * unit;
            cam.transform.position = new Vector3(x, y, -10f);
        }

        Vector2 Feet { get { return (Vector2)player.transform.position + new Vector2(0, 0.15f); } }

        /// <summary>找出最近、可以互動的物件（顯示 [E] 提示）。</summary>
        void UpdateFocus()
        {
            focus = null;
            float best = float.MaxValue;
            foreach (var it in interactables)
            {
                if (it == null || !it.Available) continue;
                float d = Vector2.Distance(Feet, it.Point);
                // 面向的方向稍微加分，避免兩個東西一樣近時亂跳
                float facingBonus = Vector2.Dot((it.Point - Feet).normalized, facing) * 0.15f;
                if (it is FieldSpot) facingBonus += 0.8f; // v0.71 任務物件優先，旁邊剛好有工地或居民時不會按錯
                if (d <= it.range && d - facingBonus < best)
                {
                    best = d - facingBonus;
                    focus = it;
                }
            }
        }

        public void FacePlayerToward(Vector3 p)
        {
            var d = (Vector2)(p - player.transform.position);
            facing = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2(Mathf.Sign(d.x), 0) : new Vector2(0, Mathf.Sign(d.y));
        }

        // ================================================================ 種田

        /// <summary>v0.46：荒地冰池旁放一個釣魚點。</summary>
        void AddIceFishingSpot()
        {
            var go = new GameObject("IceFishing");
            go.transform.SetParent(map.transform, false);
            go.transform.position = map.CellCenter(new Vector2Int(13, 37)) + new Vector3(0.5f, 0.2f, 0);
            var spot = go.AddComponent<FishingSpot>();
            spot.place = "ice";
            spot.range = 1.8f;
        }

        /// <summary>v0.48：火星牧場——在西邊荒地找一塊 6×4 的空地圍起來（避開古田）。</summary>
        void AddRanch()
        {
            const int W = 6, H = 4;
            for (int y = 58; y >= 30; y--)
                for (int x = 22; x >= 4; x--)
                {
                    bool ok = true;
                    for (int dy = -1; dy <= H + 1 && ok; dy++)
                        for (int dx = -1; dx <= W + 1 && ok; dx++)
                        {
                            var c = new Vector2Int(x + dx, y + dy);
                            if (map.IsWall(c)) { ok = false; break; }
                            if (farmAreas != null) foreach (var a in farmAreas) if (a != null && a.Contains(c)) { ok = false; break; }
                            if (!ok) break;
                            foreach (var col in Physics2D.OverlapBoxAll(map.CellCenter(c), new Vector2(0.9f, 0.9f), 0f))
                                if (col != null && !col.isTrigger && col.attachedRigidbody == null) { ok = false; break; }
                        }
                    if (!ok) continue;
                    var go = new GameObject("RanchPen");
                    go.transform.SetParent(map.transform, false);
                    go.transform.position = map.CellCenter(new Vector2Int(x, y)) - new Vector3(0.5f, 0.5f, 0);
                    var pen = go.AddComponent<RanchPen>();
                    pen.size = new Vector2Int(W, H);
                    pen.interactOffset = new Vector2(W / 2f, -0.3f);
                    pen.range = 1.8f;
                    return;
                }
            Debug.LogWarning("[MarsDiner] 找不到放牧場的空地");
        }

        /// <summary>v0.46：甩竿釣魚，釣到放進冷藏庫。</summary>
        public void StartFishing(string place)
        {
            if (FishingGame.IsOpen) return;
            if (!Spend(Fishing.CastCost)) return;
            var target = Fishing.Roll(place);
            Sfx.Play("water", 0.8f, 0.8f);
            FishingGame.Open(transform, target, f =>
            {
                var at = (Vector3)PlayerFeet + Vector3.up * 1.4f;
                if (f == null) { ShowMsg("魚跑掉了……再試一次吧。", 2f); return; }
                bool first = Story.Stat("got_" + f.Id) == 0;
                GameState.Storage[f.Id] += 1;
                Story.AddStat("got_" + f.Id);
                Story.AddStat("fish");
                Skills.AddXp("explore", 3);
                Sfx.Play("goal", 0.8f, 1.2f);
                Float(at, "+1 " + f.Name, GameState.Item(f.Id).Color);
                ShowMsg("釣到了" + Ui.Y(f.Name) + "！" + (first ? "新的魚料理解鎖了，晚上可以放進菜單。" : "已經放進冷藏庫。"), 3f);
            });
        }

        /// <summary>v0.50：自動化設備的早上報告（等其他對話和過場播完）。</summary>
        IEnumerator AutoReport()
        {
            yield return new WaitForSeconds(1.5f);
            while (DialogueBox.Active || fading || cinematic) yield return null;
            if (string.IsNullOrEmpty(Automation.Report)) yield break;
            ShowMsg(Automation.Report, 6f);
            Sfx.Play("ding", 0.7f, 1.1f);
            Automation.Report = "";
        }

        /// <summary>v0.69：今日事件的說明、選擇題，還有三天前借出去的錢（等其他對話播完）。</summary>
        IEnumerator EventIntro()
        {
            yield return null;
            while (GameManager.Blocked || fading || cinematic) yield return null;
            var back = EventActions.LoanReturn();
            if (back != null)
            {
                DialogueBox.Play(back, null);
                yield return null;
                while (GameManager.Blocked) yield return null;
            }
            var ev = DailyEvents.Today;
            if (ev == null || GameState.Flag("event_seen") == GameState.Day) yield break;
            GameState.Flags["event_seen"] = GameState.Day;
            EventActions.Morning(ev);
        }

        /// <summary>v0.44：節慶早上的說明（等其他對話播完）。</summary>
        IEnumerator FestivalIntro()
        {
            yield return null;
            while (DialogueBox.Active || fading || cinematic) yield return null;
            var fes = Calendar.Today;
            if (fes == null || !Calendar.PendingMorning) yield break;
            Calendar.PendingMorning = false;
            Sfx.Play("levelup", 0.8f);
            DialogueBox.Play(new[]
            {
                new Line { Text = "<size=34>" + fes.Name + "</size>\n\n" + fes.Desc },
                new Line { Speaker = "kettle", Text = Colony.Arrived("lia") ? fes.Morning : fes.Alone ?? fes.Morning }, // v0.75 第 1 章還沒有別人
            }, null);
        }

        /// <summary>v0.43：小禾 8 顆心「荒地的古田」——西邊荒地多一塊 6×4 的田（找一塊沒有牆、沒有石頭的空地）。</summary>
        void AddAncientField()
        {
            const int W = 6, H = 4;
            for (int y = 34; y <= 58; y++)
                for (int x = 4; x <= 20; x++)
                {
                    bool ok = true;
                    for (int dy = -1; dy <= H && ok; dy++)
                        for (int dx = -1; dx <= W && ok; dx++)
                        {
                            var c = new Vector2Int(x + dx, y + dy);
                            if (map.IsWall(c)) { ok = false; break; }
                            foreach (var col in Physics2D.OverlapBoxAll(map.CellCenter(c), new Vector2(0.9f, 0.9f), 0f))
                                if (col != null && !col.isTrigger && col.attachedRigidbody == null) { ok = false; break; }
                        }
                    if (!ok) continue;
                    var go = new GameObject("AncientField");
                    go.transform.SetParent(map.transform, false);
                    go.transform.position = map.CellCenter(new Vector2Int(x, y)) - new Vector3(0.5f, 0.5f, 0);
                    go.AddComponent<FarmArea>().size = new Vector2Int(W, H);
                    // 四個角立一面小旗子當記號
                    var flag = WorldArt.Get("Objects/flag");
                    if (flag != null)
                        foreach (var corner in new[] { new Vector2(-0.6f, -0.4f), new Vector2(W + 0.6f, -0.4f), new Vector2(-0.6f, H + 0.2f), new Vector2(W + 0.6f, H + 0.2f) })
                        {
                            var f = new GameObject("FieldFlag");
                            f.transform.SetParent(go.transform, false);
                            f.transform.localPosition = new Vector3(corner.x, corner.y, 0);
                            var sr = f.AddComponent<SpriteRenderer>();
                            sr.sprite = flag;
                            sr.sortingOrder = WorldArt.Order(f.transform.position.y);
                        }
                    return;
                }
        }

        bool Tillable(Vector2Int c)
        {
            if (map.IsWall(c)) return false;
            bool inFarm = false;
            foreach (var a in farmAreas) if (a != null && a.isActiveAndEnabled && a.Contains(c)) { inFarm = true; break; }
            if (!inFarm) return false;
            // 溫室農場（v0.35）：石板路、池塘、牆、樹和灌木的位置不能翻土
            var w = map.CellCenter(c);
            if (room != null)
            {
                if (room.walls != null && room.walls.HasTile(room.walls.WorldToCell(w))) return false;
                if (room.floor != null)
                {
                    var ft = room.floor.GetTile(room.floor.WorldToCell(w));
                    if (ft != null && ft.name.StartsWith("path")) return false;
                }
            }
            foreach (var col in Physics2D.OverlapPointAll(w))
                if (col != null && !col.isTrigger && col.attachedRigidbody == null) return false;
            return true;
        }

        void UpdateTarget()
        {
            targetValid = false;
            // 滑鼠指到的格子在手搆得到的範圍內就用滑鼠的；否則用面前那一格
            var m = cam.ScreenToWorldPoint(new Vector3(Keys.MousePos.x, Keys.MousePos.y, 10f));
            var mc = map.WorldToCell(m);
            if (Tillable(mc) && Vector2.Distance((Vector2)map.CellCenter(mc), Feet) <= REACH)
            {
                target = mc;
                targetValid = true;
            }
            if (!targetValid)
            {
                var f = map.WorldToCell(Feet + facing * 0.8f);
                if (Tillable(f)) { target = f; targetValid = true; }
            }
            cursor.enabled = targetValid && focus == null;
            if (targetValid) cursor.transform.position = map.CellCenter(target);
        }

        GameObject slotTipPanel, tilePanel;
        Text tileLabel;
        float slotTipT;

        void SelectSlot(int i)
        {
            slot = i;
            RefreshHotbar();
            hintLabel.text = Ui.Y((i + 1) + ". " + SlotName(SLOTS[i])) + "　" + SlotDesc(SLOTS[i]);
            slotTipT = 2.2f;
        }

        string SlotDesc(string s)
        {
            if (s == "hoe") return "在溫室農場的草地上翻土（體力 -" + GameState.TillCost + "）";
            if (s == "can") return "幫翻好的土澆水（剩 " + GameState.Water + "/" + GameState.MaxWater + "，池塘或水箱按 E 補水）";
            if (s == "sprinkler") return "放在田裡，每天早上幫上下左右 4 格澆水（剩 " + GameState.Sprinklers + "）";
            var c = GameState.Crop(s.Substring(5));
            return "播在翻好的土上，" + c.Days + " 天成熟（剩 " + GameState.Seeds[c.Id] + " 包）" + (SideContent.InSeason(c.Id) ? "" : "<color=#ff8a7a>　非當季</color>");
        }

        Vector2Int digCell;
        float digUntil;

        /// <summary>v0.70：用鋤頭挖掉還沒成熟的作物（番茄、草莓、冰莓會一直占著位子）。要按兩次，免得不小心挖掉。</summary>
        void DigUp(FarmTile t)
        {
            var c = GameState.Crop(t.Crop);
            if (digCell != target || Time.time > digUntil)
            {
                digCell = target;
                digUntil = Time.time + 2.5f;
                ShowMsg("要把" + Ui.Y(c.Name) + "挖掉，改種別的嗎？再按一次就挖。", 2.4f);
                Sfx.Play("click", 0.6f, 0.8f);
                return;
            }
            digUntil = 0;
            t.Crop = null;
            t.Growth = 0;
            Sfx.Play("dig", 0.8f);
            Juice.Debris(transform, map.CellCenter(target) + Vector3.up * 0.2f, GameState.Hex("#8a5a3a"), 7, 0.12f, 2.4f);
            RefreshTile(target);
        }

        void UseTool()
        {
            if (!targetValid) return;
            string tool = SLOTS[slot];
            var t = GameState.FarmAt(target) ?? new FarmTile();
            var at = map.CellCenter(target) + Vector3.up * 0.8f;

            // 成熟的作物：用什麼工具都能收成
            if (GameState.IsMature(t))
            {
                var c = GameState.Crop(t.Crop);
                int yield = Story.StormYield(c.Yield) + (UnityEngine.Random.value < Skills.ExtraHarvestChance ? 1 : 0); // v0.45 農耕：收成多 1 個
                GameState.Storage[c.Id] += yield;
                Story.AddStat("harvested", yield);
                Skills.AddXp("farm", 2 * yield);
                int prime = Kitchen.RollHarvestPrime(yield); // v0.37：有機會收到極品
                Kitchen.AddPrime(c.Id, prime);
                Float(at, "+" + yield + " " + c.Name + (prime > 0 ? "（★極品 ×" + prime + "）" : ""), prime > 0 ? Ui.Yellow : GameState.Item(c.Id).Color);
                // v0.39 手感：收成會噴出作物顏色的碎片＋音效
                Sfx.Play("harvest", 1f, prime > 0 ? 1.2f : 1f);
                Juice.Debris(transform, map.CellCenter(target) + Vector3.up * 0.3f, GameState.Item(c.Id).Color, prime > 0 ? 12 : 7, 0.12f, 3f);
                if (c.Regrow > 0) t.Growth = c.Days - c.Regrow;
                else { t.Crop = null; t.Growth = 0; }
                RefreshTile(target);
                return;
            }

            if (tool == "hoe")
            {
                if (t.Crop != null) { DigUp(t); return; } // v0.70
                if (t.Tilled || t.Sprinkler) return;
                if (!Spend(GameState.TillCost)) return;
                t = GameState.FarmAtOrNew(target);
                t.Tilled = true;
                Skills.AddXp("farm", 1);
                Sfx.Play("till");
                Juice.Debris(transform, map.CellCenter(target) + Vector3.up * 0.1f, GameState.Hex("#8a5a3a"), 4, 0.08f, 2f);
            }
            else if (tool == "can")
            {
                if (!t.Tilled || t.Watered) return;
                if (GameState.Water <= 0) { ShowMsg("水壺空了！走到水箱旁按 [E] 補水", 2.5f); return; }
                if (!Spend(GameState.WaterCost)) return;
                GameState.Water--;
                t.Watered = true;
                Skills.AddXp("farm", 1);
                Sfx.Play("water");
            }
            else if (tool.StartsWith("seed:"))
            {
                string id = tool.Substring(5);
                if (!t.Tilled || t.Crop != null || t.Sprinkler) return;
                if (GameState.Seeds[id] <= 0) { ShowMsg("沒有" + GameState.Crop(id).SeedName + "了，到殖民地小鎮的種子攤買", 2.5f); return; }
                GameState.Seeds[id]--;
                Skills.AddXp("farm", 1);
                Sfx.Play("plant");
                t.Crop = id;
                t.Growth = 0;
            }
            else if (tool == "sprinkler")
            {
                if (t.Crop != null || t.Sprinkler) return;
                if (GameState.Sprinklers <= 0) { ShowMsg("沒有灑水器了，種子攤可以用錢＋礦物做", 2.5f); return; }
                GameState.Sprinklers--;
                t = GameState.FarmAtOrNew(target);
                t.Sprinkler = true;
                t.Tilled = false;
                t.Watered = false;
            }
            RefreshTile(target);
            RefreshHotbar();
        }

        bool Spend(int energy)
        {
            energy = Mathf.CeilToInt(energy * Skills.FarmEnergyMult); // v0.45 農耕徽章「省力」
            if (GameState.Energy < energy)
            {
                ShowMsg("太累了⋯⋯體力用完，明天再繼續吧（可以直接去氣閘出發探勘）", 2.5f);
                return false;
            }
            GameState.Energy -= energy;
            return true;
        }

        void RefreshTile(Vector2Int c)
        {
            GameState.FarmCleanup(c);
            var t = GameState.FarmAt(c);
            var cell = new Vector3Int(c.x, c.y, 0);
            soil.SetTile(cell, t == null || !t.Tilled ? null : WorldArt.ArtTile(t.Watered ? "farm_wet" : "farm_tilled"));

            SpriteRenderer cr;
            crops.TryGetValue(c, out cr);
            if (t != null && t.Crop != null)
            {
                if (cr == null)
                {
                    var go = new GameObject("crop");
                    go.transform.SetParent(transform, false);
                    go.transform.position = map.CellCenter(c) + new Vector3(0, -0.45f, 0);
                    cr = go.AddComponent<SpriteRenderer>();
                    crops[c] = cr;
                }
                cr.sprite = WorldArt.FromArt("crop_" + t.Crop + "_" + GameState.Stage(t), true);
                WorldArt.Sort(cr);
            }
            else if (cr != null)
            {
                Destroy(cr.gameObject);
                crops.Remove(c);
            }

            SpriteRenderer sp;
            sprinklerObjs.TryGetValue(c, out sp);
            if (t != null && t.Sprinkler && sp == null)
            {
                var go = new GameObject("sprinkler");
                go.transform.SetParent(transform, false);
                go.transform.position = map.CellCenter(c) + new Vector3(0, -0.45f, 0);
                sp = go.AddComponent<SpriteRenderer>();
                sp.sprite = WorldArt.Get("Objects/sprinkler");
                WorldArt.Sort(sp);
                sprinklerObjs[c] = sp;
            }
        }

        // ================================================================ 門與室內

        /// <summary>腳在門口的範圍內：左右 autoRadius、前後 0.75 格（被門框擋住時也算）。</summary>
        bool NearDoor(DoorLink d)
        {
            var delta = Feet - d.Point;
            return Mathf.Abs(delta.x) <= d.autoRadius && Mathf.Abs(delta.y) <= 0.75f;
        }

        /// <summary>穿過門：畫面淡出 → 傳送到另一邊 → 淡入。</summary>
        public void UseDoor(DoorLink door)
        {
            if (fading || door == null || door.target == null) return;
            if (Village.Evening && door.name == "VillageExit") { AskLeaveVillage(); return; } // v0.67：傍晚離開村子＝回餐館
            Sfx.Play("door");
            StartCoroutine(DoorRoutine(door));
        }

        System.Collections.IEnumerator DoorRoutine(DoorLink door)
        {
            fading = true;
            moveInput = Vector2.zero;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.15f) { SetFade(t); yield return null; }
            SetFade(1f);
            Vector2 to = door.target.position;
            body.position = to;
            player.transform.position = to;
            facing = door.walkIn.y < 0 ? Vector2.down : (door.walkIn.y > 0 ? Vector2.up : facing);
            UpdateRoom();
            SnapCamera(true);
            yield return null;
            for (float t = 1f; t > 0; t -= Time.unscaledDeltaTime / 0.2f) { SetFade(t); yield return null; }
            SetFade(0f);
            doorCooldown = 0.5f;
            fading = false;
        }

        void SetFade(float a)
        {
            if (fade == null) return;
            fade.color = new Color(0.02f, 0.02f, 0.04f, Mathf.Clamp01(a));
            fade.gameObject.SetActive(a > 0.001f);
        }

        /// <summary>測試用：把玩家瞬移到某個互動物件旁邊。</summary>
        public void DebugWarpTo<T>() where T : Interactable
        {
            var it = map != null ? map.GetComponentInChildren<T>() : null;
            if (it == null) { ShowMsg("找不到 " + typeof(T).Name, 2f); return; }
            player.transform.position = (Vector3)(it.Point + Vector2.down * 0.6f);
            UpdateRoom();
        }

        /// <summary>依玩家位置判斷在哪個室內，切換鏡頭範圍與地區名稱。</summary>
        void UpdateRoom()
        {
            var p = (Vector2)player.transform.position;
            InteriorRoom now = null;
            if (rooms != null) foreach (var r in rooms) if (r != null && r.isActiveAndEnabled && r.Contains(p)) { now = r; break; }
            room = now;
            bounds = room != null ? room.RoomBounds() : outdoorBounds;
            bool inVillage = village != null && room != null && room.gameObject == village.gameObject;
            Village.Inside = inVillage;
            if (inVillage) bounds.Expand(new Vector3(16f, 7f, 0)); // v0.67：鏡頭可以多移一點，光井、出口才不會被任務框和工具列擋住
            else cam.backgroundColor = GameState.Hex("#3a1c12");
            if (room != null && areaName != room.roomName)
            {
                areaName = room.roomName;
                areaLabel.text = AreaDisplay(areaName);
                areaT = 1.8f;
                if (inVillage) OnEnterVillage(); // v0.67
            }
            else if (room == null) areaCheckT = 0;
            Sfx.Music(inVillage ? "village" : "farm");
        }

        // ================================================================ 互動物件呼叫的動作

        public void RefillWater()
        {
            GameState.Water = GameState.MaxWater;
            Float(player.transform.position + Vector3.up * 1.6f, "水壺裝滿了！", Ui.Cyan);
            RefreshHotbar();
        }

        public void AskDepart()
        {
            // v0.63：開放了其他潛點，就先選要去哪裡
            if (DiveSite.OpenSites().Count > 1)
            {
                SitePicker.Open(canvas.transform, s => { DiveSite.Current = s; Depart(); }, null);
                return;
            }
            DiveSite.Current = null;
            Dialog.Confirm(canvas.transform, "進入氣閘、出發探勘？\n今天在地面的時間就到這裡。", "出發", Depart, null, false);
        }

        void Depart()
        {
            if (ended) return;
            ended = true;
            moveInput = Vector2.zero;
            if (Finished != null) Finished();
        }

        // ================================================================ UI

        WorldOverlays overlays;

        void BuildUi()
        {
            canvas = Ui.MakeCanvas(transform);

            var info = Ui.Panel(canvas.transform, 470, "ui_panel", 14, 6);
            Ui.Place((RectTransform)info.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -14), new Vector2(470, 100));
            infoLabel = Ui.Label(info.transform, "", 20, null, true);
            Ui.Size(Ui.Bar(info.transform, GameState.Hex("#8cff7a"), out energyFill), -1, 14);
            Ui.Size(Ui.Bar(info.transform, GameState.Hex("#4fb4ff"), out waterFill), -1, 14);

            var m = Ui.Panel(canvas.transform, 0, "ui_panel", 12, 0);
            Ui.Place((RectTransform)m.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 160), new Vector2(100, 50));
            msgLabel = Ui.Label(m.transform, "", 22, null, false);
            msgPanel = m.gameObject;

            var a = Ui.Panel(canvas.transform, 0, "ui_header", 16, 0);
            Ui.Place((RectTransform)a.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(100, 56));
            areaLabel = Ui.Label(a.transform, "", 30, Ui.Yellow, false);
            areaPanel = a.gameObject;
            areaPanel.SetActive(false);

            var p = Ui.Panel(canvas.transform, 0, "ui_panel", 10, 0);
            Ui.Place((RectTransform)p.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 40));
            promptLabel = Ui.Label(p.transform, "", 20, null, false);
            promptPanel = p.gameObject;

            // 工具列
            var bar = Ui.Image(canvas.transform, "ui_panel");
            Ui.Place(bar.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(SLOTS.Length * 84 + 16, 92));
            for (int i = 0; i < SLOTS.Length; i++)
            {
                int idx = i;
                var s = Ui.Image(bar.transform, "ui_btn");
                Ui.Place(s.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12 + i * 84, 0), new Vector2(76, 76));
                var btn = s.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => SelectSlot(idx));
                var icon = Ui.Image(s.transform, SlotIcon(SLOTS[i]), null, false);
                Ui.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(48, 48));
                var k = Ui.Label(s.transform, (i + 1).ToString(), 12, Ui.Yellow, false);
                Ui.Place(k.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -4), new Vector2(20, 16));
                var cnt = Ui.Label(s.transform, "", 18, Color.white, false, TextAnchor.LowerRight);
                Ui.Outline(cnt, new Color(0.05f, 0.06f, 0.1f), 2);
                Ui.Place(cnt.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-6, 2), new Vector2(60, 24));
                slotBg.Add(s);
                slotCount.Add(cnt);
            }

            // v0.35：底部按鍵提示列拿掉了（按鍵說明在 設定 → 按鍵說明）。
            // 這裡改成「選工具時顯示它是什麼」的小提示，顯示 2 秒。
            var h = Ui.Panel(canvas.transform, 0, "ui_panel", 10, 0);
            Ui.Place((RectTransform)h.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(100, 40));
            hintLabel = Ui.Label(h.transform, "", 18, null, false);
            slotTipPanel = h.gameObject;
            slotTipPanel.SetActive(false);

            // 看著作物或灑水器時，在格子上方顯示狀態（幾天成熟、今天澆水了沒）
            var tp = Ui.Panel(canvas.transform, 0, "ui_panel", 8, 0);
            Ui.Place((RectTransform)tp.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 34));
            tileLabel = Ui.Label(tp.transform, "", 16, null, false);
            tilePanel = tp.gameObject;
            tilePanel.SetActive(false);

            BuildShop();

            var ev = DailyEvents.Today;
            if (ev != null && ev.Tint.a > 0)
            {
                eventTint = Ui.Image(canvas.transform, "ui_white", ev.Tint);
                Ui.Stretch(eventTint.rectTransform);
                eventTint.raycastTarget = false;
                eventTint.transform.SetSiblingIndex(0);
            }
            else if (Story.Storm) // v0.72 大沙暴：整個畫面都是沙的顏色
            {
                eventTint = Ui.Image(canvas.transform, "ui_white", new Color(0.72f, 0.36f, 0.14f, 0.16f));
                Ui.Stretch(eventTint.rectTransform);
                eventTint.raycastTarget = false;
                eventTint.transform.SetSiblingIndex(0);
            }
            if (Weather.IsDust)
                for (int i = 0; i < (Story.Storm ? 90 : 60); i++)
                {
                    var d = Ui.Image(canvas.transform, "ui_white", new Color(0.95f, 0.7f, 0.45f, UnityEngine.Random.Range(0.25f, 0.6f)));
                    d.raycastTarget = false;
                    float sz = UnityEngine.Random.Range(3f, 7f);
                    Ui.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(UnityEngine.Random.Range(-700f, 700f), UnityEngine.Random.Range(-380f, 380f)), new Vector2(sz * 2.5f, sz));
                    d.transform.SetSiblingIndex(1);
                    dust.Add(d.rectTransform);
                }

            BuildRain(); // v0.71
            fade = Ui.Image(canvas.transform, "ui_white", new Color(0, 0, 0, 0));
            Ui.Stretch(fade.rectTransform);
            fade.raycastTarget = false;
            fade.gameObject.SetActive(false);
        }

        static string SlotIcon(string s)
        {
            if (s == "hoe") return "tool_hoe";
            if (s == "can") return "tool_can";
            if (s == "sprinkler") return "tool_sprinkler";
            return "seed_" + s.Substring(5);
        }

        string SlotName(string s)
        {
            if (s == "hoe") return "鋤頭";
            if (s == "can") return "澆水壺";
            if (s == "sprinkler") return "自動灑水器";
            return GameState.Crop(s.Substring(5)).SeedName;
        }

        void RefreshHotbar()
        {
            for (int i = 0; i < SLOTS.Length && i < slotBg.Count; i++)
            {
                slotBg[i].sprite = Art.UiSprite(i == slot ? "ui_header" : "ui_btn");
                string s = SLOTS[i];
                if (s == "can") slotCount[i].text = GameState.Water.ToString();
                else if (s == "sprinkler") slotCount[i].text = GameState.Sprinklers.ToString();
                else if (s.StartsWith("seed:")) slotCount[i].text = GameState.Seeds[s.Substring(5)].ToString();
                else slotCount[i].text = "";
            }
        }

        void UpdateUi()
        {
            UpdateBarks();
            UpdateEventFx();
            infoLabel.text = "第 " + GameState.Day + " 個火星日・" + (Village.Evening ? "傍晚" : "早上") + "　" + Ui.C(AreaDisplay(areaName)) +
                             "\n<size=16>" + SideContent.SeasonText + (Calendar.TodayLine() != "" ? "　" + Calendar.TodayLine() : "") + "</size>" +
                             "\n體力 " + Ui.Y(GameState.Energy + "") + "/" + GameState.MaxEnergy +
                             "　水壺 " + Ui.C(GameState.Water + "") + "/" + GameState.MaxWater + "　資金 " + Ui.Y("$" + GameState.Money) +
                             "\n<size=16>" + Weather.HudLine + "</size>" +
                             (DailyEvents.Today != null ? "\n今日事件：" + Ui.Y(DailyEvents.Today.Name) : "") +
                             (Kitchen.Trend != null && (GameState.Has("diner") || Colony.Legacy) ? "\n<size=16>" + Kitchen.TrendLine(true) + "</size>" : "") +
                             (SideContent.OrderDone ? "" : "\n<size=16>週訂單（剩 " + SideContent.DaysLeftInWeek + " 天，交到指揮中心）</size>：" + SideContent.OrderText());
            energyFill.fillAmount = GameState.Energy / (float)GameState.MaxEnergy;
            waterFill.fillAmount = GameState.Water / (float)GameState.MaxWater;
            RefreshHotbar();

            msgT -= Time.deltaTime;
            msgPanel.SetActive(msgT > 0);

            // 地區名稱
            areaCheckT -= Time.deltaTime;
            if (areaCheckT <= 0 && zones != null && player != null && room == null)
            {
                areaCheckT = 0.25f;
                var z = zones.Where(q => q != null && q.isActiveAndEnabled && q.Contains(Feet)).OrderByDescending(q => q.priority).FirstOrDefault();
                string n = z != null ? z.areaName : "";
                if (n != areaName)
                {
                    areaName = n;
                    if (n != "") { areaLabel.text = n; areaT = 2.2f; }
                }
            }
            areaT -= Time.deltaTime;
            areaPanel.SetActive(areaT > 0 && !GameManager.Blocked);

            // [E] 提示：顯示在物件上方
            bool showPrompt = focus != null && !GameManager.Blocked && !shopPanel.activeSelf && supply == null;
            promptPanel.SetActive(showPrompt);
            if (showPrompt)
            {
                promptLabel.text = Ui.Key("E") + " " + focus.Prompt;
                PlaceAtWorld((RectTransform)promptPanel.transform, (Vector3)focus.Point + new Vector3(0, 1.9f, 0));
            }

            slotTipT -= Time.deltaTime;
            slotTipPanel.SetActive(slotTipT > 0 && !GameManager.Blocked);

            // 游標指著作物、灑水器或可以做的事：在格子上方顯示
            string tileInfo = focus == null && targetValid ? ActionHint() : "";
            tilePanel.SetActive(tileInfo != "" && !GameManager.Blocked && supply == null);
            if (tilePanel.activeSelf)
            {
                tileLabel.text = tileInfo;
                PlaceAtWorld((RectTransform)tilePanel.transform, map.CellCenter(target) + new Vector3(0, 1.1f, 0));
            }

            for (int i = floats.Count - 1; i >= 0; i--)
            {
                float t = floats[i].Value - Time.deltaTime;
                var lbl = floats[i].Key;
                floatWorld[i] += Vector3.up * Time.deltaTime * 0.8f;
                if (t <= 0)
                {
                    Destroy(lbl.gameObject);
                    floats.RemoveAt(i);
                    floatWorld.RemoveAt(i);
                    continue;
                }
                floats[i] = new KeyValuePair<Text, float>(lbl, t);
                PlaceAtWorld(lbl.rectTransform, floatWorld[i]);
                var c = lbl.color;
                c.a = Mathf.Clamp01(t / 0.4f);
                lbl.color = c;
            }
        }

        string ActionHint()
        {
            string tool = SLOTS[slot];
            if (!targetValid) return "走到農地上";
            var t = GameState.FarmAt(target) ?? new FarmTile();
            if (GameState.IsMature(t)) return Ui.Y("收成 " + GameState.Crop(t.Crop).Name);
            if (t.Crop != null)
            {
                var c = GameState.Crop(t.Crop);
                string grow = c.Name + "（" + Mathf.Min(t.Growth, c.Days) + "/" + c.Days + " 天）";
                if (tool == "hoe") return grow + "　按兩次挖掉";
                if (!t.Watered) return grow + (tool == "can" ? "　澆水" : "　今天還沒澆水");
                return grow + "　今天已澆水";
            }
            if (t.Sprinkler) return "自動灑水器（每天早上幫上下左右澆水）";
            switch (tool)
            {
                case "hoe": return t.Tilled ? "已經翻好土了" : "翻土（體力 -" + GameState.TillCost + "）";
                case "can": return t.Tilled ? (t.Watered ? "已經澆過水" : "澆水（體力 -" + GameState.WaterCost + "）") : "先用鋤頭翻土";
                case "sprinkler": return "放置灑水器";
                default: return t.Tilled ? "播種" : "先用鋤頭翻土";
            }
        }

        void BuildShop()
        {
            var v = Ui.CenterPanel(canvas.transform, 760);
            shopPanel = v.gameObject;
            Ui.Header(v.transform, "種子商店");
            Ui.Label(v.transform, "<size=18>每種作物要「有澆水地過夜」滿指定天數才會成熟；番茄、草莓收成後會再長。</size>", 18, new Color(1, 1, 1, 0.75f));
            Ui.Label(v.transform, "現在是 " + Ui.Y(SideContent.SeasonText) + "，只賣當季種子（已經種下的不會枯死）。", 18);
            foreach (var c in GameState.Crops)
            {
                var id = c.Id;
                var row = Ui.Row(v.transform, 10);
                Ui.Size(Ui.Image(row.transform, "seed_" + id, null, false), 36, 36);
                if (id == "iceberry" && !GameState.IceberryKnown) continue; // v0.70：第 6 章從冰下湖帶回種子之後才有賣
                if (!SideContent.InSeason(id))
                {
                    var off = Ui.Label(row.transform, c.SeedName + "　<color=#ff7a6a>不是季節</color>\n<size=12>當季：" + SideContent.CropSeasonText(id) + "</size>", 18, new Color(1, 1, 1, 0.55f));
                    Ui.Size(off, -1, -1, 1);
                    continue;
                }
                var l = Ui.Label(row.transform, c.SeedName + "　" + Ui.Y("$" + DailyEvents.SeedPrice(c)) + (DailyEvents.SeedPriceMult < 1f ? " <size=14><color=#8cff7a>補給船折扣</color></size>" : "") + "\n<size=12>" + c.Days + " 天成熟，收成 ×" + c.Yield + (c.Regrow > 0 ? "，之後每 " + c.Regrow + " 天再收一次" : "") + "｜當季：" + SideContent.CropSeasonText(id) + "</size>", 18);
                Ui.Size(l, -1, -1, 1);
                Ui.Size(Ui.Button(row.transform, "買 1", () => BuySeed(id, 1), 18), 90, 40);
                Ui.Size(Ui.Button(row.transform, "買 5", () => BuySeed(id, 5), 18), 90, 40);
            }
            var sr = Ui.Row(v.transform, 10);
            Ui.Size(Ui.Image(sr.transform, "tool_sprinkler", null, false), 36, 36);
            var sl = Ui.Label(sr.transform, "自動灑水器　" + Ui.Y("$" + GameState.SprinklerPrice) + "＋銅礦 2、鐵礦 1\n<size=12>每天早上自動幫上下左右 4 格澆水（礦物從探勘挖）</size>", 18);
            Ui.Size(sl, -1, -1, 1);
            Ui.Size(Ui.Button(sr.transform, "製作", BuySprinkler, 18), 186, 40);
            Ui.Button(v.transform, "關閉 [E]", ToggleShop, 24);
            shopPanel.SetActive(false);
        }

        // ---------------------------------------------------------------- 補給站（v0.34：在殖民地的建築裡）
        ShopScreen supply;

        public void OpenSupply(int tab)
        {
            if (supply != null || wallScreen != null) return;
            var go = new GameObject("Supply");
            go.transform.SetParent(transform, false);
            supply = go.AddComponent<ShopScreen>();
            supply.InWorld = true;
            supply.StartTab = tab;
            supply.NextDay = CloseSupply;
        }

        void CloseSupply()
        {
            if (supply != null) Destroy(supply.gameObject);
            supply = null;
            // 剛蓋好的建築馬上出現在建地上
            if (map != null) foreach (var b in map.GetComponentsInChildren<BuildingSlot>()) b.Refresh();
            // v0.48：剛蓋好的牧場馬上出現
            if (map != null && Ranch.Built && map.GetComponentInChildren<RanchPen>(true) == null)
            {
                AddRanch();
                interactables = map.GetComponentsInChildren<Interactable>(true);
                ShowMsg("地底生態艙蓋好了！在西邊荒地。到地底用電擊網活捉甲殼蟲、紅沙鼠、霜跳兔、螢光蛾，就會帶回生態艙。", 5f);
            }
            // v0.36：剛蓋好的房子馬上從鷹架變成建築，門也能進去
            if (map != null)
            {
                foreach (var g in map.GetComponentsInChildren<BuildGate>(true)) g.Refresh();
                foreach (var c in map.GetComponentsInChildren<ConstructionSite>(true)) c.Refresh();
                doors = map.GetComponentsInChildren<DoorLink>(false);
                foreach (var d in doors) if (d != null && d.name == "Door_diner") dinerDoor = d;
                MoveHomeIn();
            }
            Story.Tick();
        }

        public bool SupplyOpen { get { return supply != null || wallScreen != null; } }

        // ---------------------------------------------------------------- 殖民地升階演出（v0.40）
        ColonyGrowth growth;

        /// <summary>「赤岩殖民地」這個區域名稱跟著成長階段變（赤岩前哨站、赤岩小鎮…）。</summary>
        static string AreaDisplay(string a) { return a == "赤岩殖民地" ? Goals.ColonyName : a; }
        bool cinematic;

        IEnumerator StageCeremony()
        {
            // 在室內（例如早上在自己家醒來）就先等，走到戶外才播，鏡頭才拍得到殖民地
            while (DialogueBox.Active || fading || room != null) yield return null;
            yield return new WaitForSeconds(0.4f);
            while (DialogueBox.Active || fading || room != null) yield return null;
            int from = GameState.Flag("stage_seen"), to = Goals.Stage;
            if (to <= from) yield break;
            GameState.Flags["stage_seen"] = to;
            cinematic = true;
            Vector3 p0 = cam.transform.position;
            float s0 = cam.orthographicSize;
            var center = new Vector3(50.5f, 43f, -10f);
            float s1 = Mathf.Max(s0 * 2.4f, 21f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.4f)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                cam.transform.position = Vector3.Lerp(p0, center, k);
                cam.orthographicSize = Mathf.Lerp(s0, s1, k);
                yield return null;
            }
            // 大標題
            var cv = Ui.MakeCanvas(transform, 45);
            var panel = Ui.Panel(cv.transform, 0, "ui_header", 20, 4);
            Ui.Place((RectTransform)panel.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(100, 80));
            Ui.Label(panel.transform, "殖民地成長！", 22, Ui.Cyan, false);
            Ui.Label(panel.transform, "赤岩" + Goals.StageNames[from] + " → " + Ui.Y("赤岩" + Goals.StageNames[to]), 40, null, false);
            Sfx.Play("levelup");
            for (int st = from + 1; st <= to; st++) yield return growth.RevealStage(st);
            yield return new WaitForSeconds(1.6f);
            Destroy(cv.gameObject);
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.0f)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                cam.transform.position = Vector3.Lerp(center, p0, k);
                cam.orthographicSize = Mathf.Lerp(s1, s0, k);
                yield return null;
            }
            cinematic = false;
            string[] lines =
            {
                "",
                "嗶嗶！路燈和太陽能板裝好了，殖民地正式升級成「前哨站」！地球那邊開始注意我們了！",
                "花台、旗子、長椅……赤岩變成真正的「聚落」了！晚上散步一定很舒服。",
                "樹長出來了，巡邏無人機也上線了！赤岩已經是一座「小鎮」！",
                "紀念碑和噴泉落成……主廚，我們做到了！赤岩現在是火星第一座「火星城」！",
            };
            DialogueBox.Play(new[] { new Line { Speaker = "kettle", Text = lines[to] } }, null);
        }

        // ---------------------------------------------------------------- 開墾紀錄牆（v0.37：你家牆上）
        RecordWallScreen wallScreen;

        public void OpenRecordWall()
        {
            if (wallScreen != null || supply != null) return;
            var go = new GameObject("RecordWall");
            go.transform.SetParent(transform, false);
            wallScreen = go.AddComponent<RecordWallScreen>();
            wallScreen.Closed = () =>
            {
                if (wallScreen != null) Destroy(wallScreen.gameObject);
                wallScreen = null;
                Story.Tick();
            };
        }

        public void ToggleShop()
        {
            shopPanel.SetActive(!shopPanel.activeSelf);
        }

        void BuySeed(string id, int n)
        {
            if (!SideContent.InSeason(id)) { ShowMsg("不是這個作物的季節", 2f); return; }
            int cost = DailyEvents.SeedPrice(GameState.Crop(id)) * n;
            if (GameState.Money < cost) { ShowMsg("錢不夠（需要 $" + cost + "）", 2f); return; }
            GameState.Money -= cost;
            GameState.Seeds[id] += n;
            ShowMsg("買了 " + GameState.Crop(id).SeedName + " ×" + n, 1.5f);
        }

        void BuySprinkler()
        {
            if (GameState.Money < GameState.SprinklerPrice) { ShowMsg("錢不夠（需要 $" + GameState.SprinklerPrice + "）", 2f); return; }
            foreach (var kv in GameState.SprinklerNeeds)
                if (GameState.Minerals[kv.Key] < kv.Value) { ShowMsg(GameState.ItemName(kv.Key) + "不夠（需要 " + kv.Value + "）", 2f); return; }
            GameState.Money -= GameState.SprinklerPrice;
            foreach (var kv in GameState.SprinklerNeeds) GameState.Minerals[kv.Key] -= kv.Value;
            GameState.Sprinklers++;
            ShowMsg("做好一個自動灑水器！在工具列第 7 格", 2f);
        }

        public void ShowMsg(string t, float dur)
        {
            if (msgLabel == null) return;
            msgLabel.text = t;
            msgT = dur;
            msgPanel.SetActive(true);
        }

        public void Float(Vector3 pos, string text, Color color)
        {
            if (canvas == null) return; // 對話還開著就換場景（只有除錯選單會這樣）
            var t = Ui.Label(canvas.transform, text, 22, color, false, TextAnchor.MiddleCenter);
            Ui.Outline(t, new Color(0.05f, 0.06f, 0.1f), 2);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(320, 34);
            floats.Add(new KeyValuePair<Text, float>(t, 1.3f));
            floatWorld.Add(pos);
            PlaceAtWorld(t.rectTransform, pos);
        }

        void PlaceAtWorld(RectTransform rt, Vector3 worldPos)
        {
            var sp = cam.WorldToScreenPoint(worldPos);
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, sp, null, out local);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = local;
        }
    }
}
