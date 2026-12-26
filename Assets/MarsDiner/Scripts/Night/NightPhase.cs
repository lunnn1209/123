using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// 晚上餐館（2.5D）：3D 房間、卡座、霓虹招牌、廚房檯，客人與廚師是像素立牌。
    /// 客人入座點餐 → 按廚房按鈕烹飪 → 菜放上出餐台 → 點客人出餐收錢。
    /// 客人等越久小費越少，等太久會生氣離開、扣聲望。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    // 靜態資料都是唯讀或在標題畫面手動重設，不需要 Unity 6.5+ 的自動清除
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public partial class NightPhase : MonoBehaviour
    {
        const int COUNTER_MAX = 3;
        float[] TABLE_X; // 擴建後 4 張桌子
        const float TABLE_Z = 2.6f, WALK_Z = 0.6f, DOOR_X = 10.4f, SEAT_Y = 0.42f;
        static readonly float[] POT_X = { -2.6f, -1.2f, 0.2f };
        const float COUNTER_Z = -2.6f, COUNTER_TOP = 1.15f, PASS_X = 3.6f;

        class CustType
        {
            public string Name, Sprite, Special;
            public float Patience, Tip, PriceMult = 1f;
        }

        static readonly CustType[] TYPES =
        {
            new CustType { Name = "太空礦工", Sprite = "cust_astro", Patience = 22f, Tip = 1.0f },
            new CustType { Name = "綠星科學家", Sprite = "cust_green", Patience = 16f, Tip = 1.6f },
            new CustType { Name = "紫星觀光客", Sprite = "cust_purple", Patience = 19f, Tip = 1.3f },
            new CustType { Name = "服務機器人", Sprite = "cust_robot", Patience = 30f, Tip = 0.5f },
        };

        /// <summary>特殊客人（3 星起偶爾出現）。</summary>
        /// <summary>v0.77 第 1 章還沒有別人：客人都是從軌道站下來的勘測隊（耐心和小費跟 TYPES 一樣）。</summary>
        static readonly CustType[] CREW =
        {
            new CustType { Name = "勘測隊員", Sprite = "cust_astro", Patience = 22f, Tip = 1.0f },
            new CustType { Name = "軌道站工程師", Sprite = "cust_astro", Patience = 16f, Tip = 1.6f },
            new CustType { Name = "接駁艇駕駛員", Sprite = "cust_astro", Patience = 19f, Tip = 1.3f },
            new CustType { Name = "搬運機器人", Sprite = "cust_robot", Patience = 30f, Tip = 0.5f },
        };
        static readonly CustType CAPTAIN = new CustType { Name = "勘測隊長", Sprite = "cust_astro", Special = "captain", Patience = 24f, Tip = 2.5f };
        static bool CrewOnly { get { return !Colony.Legacy && !Colony.Arrived("lia"); } }
        bool captainCame;

        static readonly CustType[] SPECIALS =
        {
            new CustType { Name = "美食評論家", Sprite = "cust_purple", Special = "critic", Patience = 15f, Tip = 1.0f },
            new CustType { Name = "礦工隊長", Sprite = "cust_astro", Special = "captain", Patience = 24f, Tip = 2.5f },
            new CustType { Name = "星際商人", Sprite = "cust_green", Special = "merchant", Patience = 18f, Tip = 1.2f, PriceMult = 2f },
        };

        /// <summary>v0.65 慶典夜的晶語族村民：很有耐心、小費大方。</summary>
        static readonly CustType CRYSTAL = new CustType { Name = "晶語族村民", Sprite = "cust_crystal", Patience = 28f, Tip = 1.8f };
        // v0.66 第 1～4 章的特別夜
        static readonly CustType SURVEY = new CustType { Name = "軌道站勘測隊員", Sprite = "cust_astro", Patience = 32f, Tip = 1.5f };
        static readonly CustType SETTLER = new CustType { Name = "新移民", Sprite = "cust_settler", Patience = 30f, Tip = 1.4f };
        static readonly CustType GUROO_FAMILY = new CustType { Name = "咕嚕的家人", Sprite = "cust_crystal", Patience = 28f, Tip = 1.6f };
        /// <summary>葛雷的 VIP 評鑑夜：一晚點 3 道菜，每道指定口味。</summary>
        static readonly CustType VIP = new CustType { Name = "美食評論家葛雷", Sprite = "cust_gray", Special = "vip", Patience = 30f, Tip = 2.0f };

        // v0.73 小小客人之夜的小朋友（一定點甜的）、戴著假鬍子的葛雷
        static readonly CustType KID = new CustType { Name = "小小客人", Sprite = "cust_kid", Patience = 27f, Tip = 1.2f };
        // v0.78
        static readonly CustType HAT = new CustType { Name = "戴帽子的客人", Sprite = "cust_hat", Patience = 26f, Tip = 2.4f };
        static readonly CustType STORMFOLK = new CustType { Name = "躲沙暴的人", Sprite = "cust_settler", Patience = 28f, Tip = 1.3f };
        static readonly CustType[] ELDERS =
        {
            new CustType { Name = "石伯", Sprite = "cust_elder", Special = "vip", Patience = 32f, Tip = 2.0f },
            new CustType { Name = "阿音的奶奶", Sprite = "cust_elder", Special = "vip", Patience = 32f, Tip = 2.0f },
            new CustType { Name = "長老", Sprite = "cust_elder", Special = "vip", Patience = 34f, Tip = 2.0f },
        };
        static readonly CustType MUSTACHE = new CustType { Name = "留鬍子的客人", Sprite = "cust_mustache", Patience = 26f, Tip = 2.2f };

        /// <summary>今晚的特別客人（依進行中的主線任務）與出現機率。</summary>
        static CustType NightGuest(out float rate)
        {
            rate = 0.5f;
            var q = Story.NightQuest();
            if (q == null && DailyEvents.Is("crystal_song")) { rate = 0.6f; return CRYSTAL; } // v0.69
            if (q == null) return null;
            switch (q.Id)
            {
                case "c1_blackout": rate = 0.7f; return SURVEY;
                case "c1_serve": rate = 0.7f; return SURVEY;
                case "c1_shift": rate = 1f; return SURVEY; // v0.75
                case "c2_coldnight": rate = 0.65f; return SETTLER; // v0.74
                case "c2_party": return SETTLER;
                case "c3_dinner": return GUROO_FAMILY;
                case "c5_sweet": case "c10_sweet": rate = 0.75f; return KID;
                case "c4_ferry": case "c6_order": rate = 1f; return SURVEY; // v0.78
                case "c7_elders": rate = 0.4f; return CRYSTAL;
                case "c9_watch": rate = 0.65f; return STORMFOLK;
                case "c10_rehearse": rate = 0.3f; return CRYSTAL;
                case "c5_feast": case "c7_fest": return CRYSTAL;
            }
            return null;
        }

        int vipCount, vipServed;
        string vipFlavor;
        /// <summary>VIP 評鑑夜：葛雷這一晚端上桌了幾道（打烊時記進任務）。</summary>
        public static int LastVipServed;

        enum State { Walking, Waiting, Eating, Leaving }
        int spawnCount;
        bool criticBooked;

        class Customer
        {
            public int Seat;
            public bool AutoServe; // 點過這位客人：菜煮好會自動送過去（v0.24）
            public bool Tour;      // v0.69：觀光團的人
            public bool Wanted;    // v0.37：想吃今晚熱門菜，但菜單上沒有（小費減半）
            public CustType Type;
            public string Order;
            public float Patience, Max, T;
            public State State;
            public Vector3 Pos;
            public SpriteQuad Sq;
            public GameObject Plate;
            public RectTransform Bubble;
            public Image BubbleImg, PatienceFill;
        }

        Action<int, int, int, int, bool> finished;
        Dictionary<string, int> stock;
        readonly List<string> counter = new List<string>();
        readonly List<GameObject> counterPlates = new List<GameObject>();
        string cooking = "";
        float nightLength = 150f; // v0.68：每章不同，Setup 時決定
        bool rushSaid;
        float cookingT, timeLeft = 150f, spawnT = 1.2f, tAnim, waiterT = 1.5f;
        float CookTime { get { return Pacing.CookTime * DailyEvents.CookMult * (GameState.Hired("cook") ? (GameState.Trained("cook") ? 0.5f : 0.65f) : 1f); } }
        int income, tips, served, lost;
        bool ended;
        readonly List<Customer> customers = new List<Customer>();
        readonly List<float> seatX = new List<float>();
        readonly List<bool> seatTaken = new List<bool>();
        Customer hover;

        Transform world;
        Camera cam;
        SpriteQuad chef;
        float chefX = -3.6f;
        readonly List<Transform> steam = new List<Transform>();
        Material signGlow;

        Canvas canvas;
        Text info, passLabel;
        GameObject hint;
        bool freeNight; // v0.72 救災之夜：今晚不收錢
        public static bool LastFree;
        readonly Dictionary<string, Button> dishButtons = new Dictionary<string, Button>();
        readonly List<KeyValuePair<RectTransform, float>> floats = new List<KeyValuePair<RectTransform, float>>();
        readonly List<Vector3> floatWorld = new List<Vector3>();

        public void Setup(Dictionary<string, int> plan, Action<int, int, int, int, bool> onFinished)
        {
            stock = new Dictionary<string, int>(plan);
            finished = onFinished;
            nightLength = timeLeft = Pacing.NightLength;
            LastFree = freeNight = Story.FreeNight;
        }

        // ================================================================ 建立

        void Start()
        {
            QuestTracker.Compact = true;
            cam = GameManager.I.Cam;
            cam.orthographic = false; // 連續兩個早晨場景交接時，早晨可能沒有把鏡頭改回來
            cam.fieldOfView = 40f;
            cam.transform.position = new Vector3(0, 6.0f, -10.5f);
            cam.transform.rotation = Quaternion.Euler(21f, 0, 0);
            GameManager.I.Sun.intensity = 0.15f;
            GameManager.I.SetAmbient(GameState.Hex("#3a3448"));

            int nt = GameState.Tables;
            TABLE_X = nt >= 5 ? new[] { -8f, -4f, 0f, 4f, 8f } : (nt == 4 ? new[] { -7.2f, -2.4f, 2.4f, 7.2f } : new[] { -6f, 0f, 6f });
            world = new GameObject("Diner").transform;
            world.SetParent(transform, false);
            BuildRoom();
            foreach (var tx in TABLE_X)
                foreach (var side in new[] { -1, 1 })
                {
                    seatX.Add(tx + side * 1.45f);
                    seatTaken.Add(false);
                }
            BuildUi();
            SetupEvents(); // v0.69 停電、觀光團
            // v0.63 特別夜：開店前先播一段說明（對決、祭典、救災、最終晚宴）
            var nq = Story.NightQuest();
            if (nq != null && nq.Night != null) DialogueBox.Play(nq.Night, null);
        }

        Material Tiled(string tex, Vector2 scale)
        {
            var m = new Material(Art.Lit(tex, false, true));
            m.SetTextureScale("_BaseMap", scale);
            m.mainTextureScale = scale;
            return m;
        }

        GameObject Plane(string name, Vector3 pos, Vector3 euler, float w, float h, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = Art.Quad(w, h, false, 0.5f);
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        void BuildRoom()
        {
            // 地板、後牆、天花板燈條
            Plane("floor", new Vector3(0, 0, 1f), new Vector3(90, 0, 0), 22f, 11f, Tiled("floor_checker", new Vector2(14, 7)));
            Plane("wall", new Vector3(0, 3.5f, 6f), Vector3.zero, 22f, 7f, Tiled("wall_panel", new Vector2(11, 3.5f)));
            Art.Box(world, new Vector3(0, 0.45f, 5.9f), new Vector3(22f, 0.9f, 0.2f), Art.Solid(GameState.Hex("#8f3d36"), 0.3f), "wainscot");
            Art.Box(world, new Vector3(0, 6.7f, 5.8f), new Vector3(22f, 0.08f, 0.08f), Art.Glow(null, Ui.Cyan, 3.5f, false), "neon_strip");
            Plane("side_left", new Vector3(-11f, 3.5f, 1f), new Vector3(0, -90, 0), 10f, 7f, Tiled("wall_panel", new Vector2(5, 3.5f)));

            // 圓窗（看得到外面的火星）、酒架
            foreach (var x in new[] { -7.6f, -4.1f, 4.4f })
                Plane("porthole", new Vector3(x, 3.3f, 5.94f), Vector3.zero, 2.8f, 2.7f, Art.Glow("porthole", Color.white, 1.15f));
            Plane("shelves", new Vector3(8.2f, 3.5f, 5.94f), Vector3.zero, 4f, 1.8f, Art.Lit("shelves", false));

            // 霓虹招牌
            Plane("sign_frame", new Vector3(0, 4.0f, 5.92f), Vector3.zero, 6.2f, 2.07f, Art.Lit("sign_frame"));
            signGlow = new Material(Art.Glow("sign_glow", Color.white, 3.2f));
            Plane("sign_glow", new Vector3(0, 4.0f, 5.9f), Vector3.zero, 6.2f, 2.07f, signGlow);
            Art.PointLight(world, new Vector3(0, 3.6f, 4.8f), GameState.Hex("#ff6a9a"), 6f, 2.2f);

            // 門
            Art.Box(world, new Vector3(DOOR_X + 0.4f, 1.6f, 1.2f), new Vector3(0.2f, 3.2f, 1.8f), Art.Solid(GameState.Hex("#3a3f4c"), 0.4f, 0.5f), "door");
            Art.Box(world, new Vector3(DOOR_X + 0.3f, 3.3f, 1.2f), new Vector3(0.1f, 0.12f, 1.8f), Art.Glow(null, Ui.Cyan, 3f, false), "door_neon");

            // 卡座與桌子
            var red = Art.Solid(GameState.Hex("#c43a40"), 0.45f);
            var redDark = Art.Solid(GameState.Hex("#9a2a30"), 0.3f);
            var tableTop = Art.Solid(GameState.Hex("#e3e6ee"), 0.6f);
            var steel = Art.Solid(GameState.Hex("#7c8394"), 0.5f, 0.6f);
            foreach (var tx in TABLE_X)
            {
                Art.Box(world, new Vector3(tx, 0.95f, TABLE_Z), new Vector3(1.5f, 0.1f, 1.2f), tableTop, "table_top");
                Art.Cylinder(world, new Vector3(tx, 0.45f, TABLE_Z), new Vector3(0.18f, 0.45f, 0.18f), steel, "table_leg");
                foreach (var side in new[] { -1, 1 })
                {
                    float sx = tx + side * 1.45f;
                    Art.Box(world, new Vector3(sx, 0.22f, TABLE_Z), new Vector3(0.95f, 0.44f, 1.15f), red, "seat");
                    Art.Box(world, new Vector3(sx + side * 0.58f, 0.75f, TABLE_Z), new Vector3(0.22f, 1.5f, 1.15f), redDark, "backrest");
                }
                // 吊燈
                Art.Cylinder(world, new Vector3(tx, 5.9f, TABLE_Z), new Vector3(0.03f, 0.8f, 0.03f), steel, "cord");
                Art.Cylinder(world, new Vector3(tx, 5.05f, TABLE_Z), new Vector3(0.7f, 0.12f, 0.7f), Art.Solid(GameState.Hex("#3a3f4c"), 0.5f, 0.5f), "lamp");
                Art.Cylinder(world, new Vector3(tx, 4.96f, TABLE_Z), new Vector3(0.5f, 0.02f, 0.5f), Art.Glow(null, GameState.Hex("#ffe9a8"), 3f, false), "bulb");
                Art.PointLight(world, new Vector3(tx, 4.6f, TABLE_Z), GameState.Hex("#ffd9a0"), 7f, 2.6f, false);
            }

            // 廚房前檯（靠近鏡頭）
            var counterGo = Art.Box(world, new Vector3(0, COUNTER_TOP / 2, COUNTER_Z), new Vector3(22f, COUNTER_TOP, 1.0f), steel, "counter");
            counterGo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Art.Box(world, new Vector3(0, COUNTER_TOP + 0.04f, COUNTER_Z), new Vector3(22f, 0.08f, 1.05f), tableTop, "counter_top");
            Art.Box(world, new Vector3(0, 0.15f, COUNTER_Z - 0.52f), new Vector3(22f, 0.06f, 0.04f), Art.Glow(null, Ui.Cyan, 3f, false), "counter_neon");
            Art.Box(world, new Vector3(-5f, COUNTER_TOP + 0.1f, COUNTER_Z), new Vector3(1.4f, 0.06f, 0.7f), Art.Solid(GameState.Hex("#c99a5a"), 0.2f), "board");
            Art.Box(world, new Vector3(PASS_X + 1.6f, COUNTER_TOP + 0.09f, COUNTER_Z), new Vector3(4.4f, 0.04f, 0.9f), Art.Glow(null, GameState.Hex("#9fd8ff"), 0.9f, false), "pass");
            foreach (var px in POT_X)
            {
                Art.Cylinder(world, new Vector3(px, COUNTER_TOP + 0.1f, COUNTER_Z), new Vector3(0.75f, 0.03f, 0.75f), Art.Glow(null, GameState.Hex("#ff6a2a"), 2f, false), "burner");
                Art.Cylinder(world, new Vector3(px, COUNTER_TOP + 0.38f, COUNTER_Z), new Vector3(0.62f, 0.28f, 0.62f), Art.Solid(GameState.Hex("#b9bdca"), 0.7f, 0.8f), "pot");
                Art.Cylinder(world, new Vector3(px, COUNTER_TOP + 0.665f, COUNTER_Z), new Vector3(0.56f, 0.01f, 0.56f), Art.Solid(GameState.Hex("#f2c44a"), 0.6f), "soup");
            }
            Art.Box(world, new Vector3(0, 0.15f, COUNTER_Z + 0.9f), new Vector3(22f, 0.3f, 0.7f), Art.Solid(GameState.Hex("#2c303c"), 0.2f), "chef_step");
            chef = Art.SpriteQuad("chef", world);
            BuildDecor();
        }

        /// <summary>補給站買的裝潢（先用簡單幾何體，正式圖之後交給 Gemini）。</summary>
        void BuildDecor()
        {
            if (GameState.OwnsDecor("plant"))
                foreach (var x in new[] { -10.2f, 9.6f })
                {
                    Art.Cylinder(world, new Vector3(x, 0.35f, 5.2f), new Vector3(0.6f, 0.35f, 0.6f), Art.Solid(GameState.Hex("#b5653a"), 0.3f), "planter");
                    Art.Cylinder(world, new Vector3(x, 1.3f, 5.2f), new Vector3(0.8f, 0.6f, 0.8f), Art.Solid(GameState.Hex("#3fae5a"), 0.2f), "leaves");
                    Art.Cylinder(world, new Vector3(x, 1.9f, 5.2f), new Vector3(0.45f, 0.3f, 0.45f), Art.Glow(null, GameState.Hex("#8cff7a"), 1.2f, false), "bloom");
                }
            if (GameState.OwnsDecor("lamp"))
            {
                Art.Box(world, new Vector3(0, 6.2f, 5.8f), new Vector3(22f, 0.06f, 0.06f), Art.Glow(null, GameState.Hex("#ff6ad5"), 3f, false), "neon_pink");
                Art.Box(world, new Vector3(-10.9f, 3.5f, 1f), new Vector3(0.06f, 5f, 0.06f), Art.Glow(null, GameState.Hex("#ff6ad5"), 3f, false), "neon_side");
                Art.PointLight(world, new Vector3(-6f, 5.5f, 4.5f), GameState.Hex("#ff6ad5"), 6f, 1.4f, false);
            }
            if (GameState.OwnsDecor("mural"))
            {
                Art.Box(world, new Vector3(-0.2f, 5.6f, 5.95f), new Vector3(5.5f, 0.9f, 0.05f), Art.Glow(null, GameState.Hex("#4a5cff"), 1.1f, false), "mural");
                for (int i = 0; i < 9; i++)
                    Art.Box(world, new Vector3(-2.6f + i * 0.6f, 5.4f + (i % 3) * 0.2f, 5.9f), new Vector3(0.07f, 0.07f, 0.02f), Art.Glow(null, Color.white, 3f, false), "star");
            }
            if (GameState.OwnsDecor("chandelier"))
                foreach (var x in new[] { -5f, 5f })
                {
                    Art.Box(world, new Vector3(x, 6.0f, 2.6f), new Vector3(0.04f, 0.8f, 0.04f), Art.Solid(GameState.Hex("#c8c8d8"), 0.6f), "chain");
                    Art.Cylinder(world, new Vector3(x, 5.5f, 2.6f), new Vector3(0.9f, 0.25f, 0.9f), Art.Glow(null, GameState.Hex("#bfe8ff"), 2.2f, false), "crystal");
                    Art.PointLight(world, new Vector3(x, 5.2f, 2.6f), GameState.Hex("#bfe8ff"), 5f, 1.2f, false);
                }
            if (GameState.OwnsDecor("aquarium"))
            {
                Art.Box(world, new Vector3(-10.3f, 1.6f, 3.2f), new Vector3(0.7f, 2.2f, 2.6f), Art.Glow(null, GameState.Hex("#2a8cff"), 1.2f, false), "aquarium");
                for (int i = 0; i < 4; i++)
                    Art.Box(world, new Vector3(-9.9f, 1.0f + i * 0.45f, 2.4f + i * 0.5f), new Vector3(0.05f, 0.14f, 0.3f), Art.Glow(null, GameState.Hex("#ffb24a"), 2f, false), "fish");
            }
            if (GameState.OwnsDecor("pearlbar"))
                Art.Box(world, new Vector3(-PASS_X - 2.5f, COUNTER_TOP + 0.03f, COUNTER_Z), new Vector3(3.2f, 0.06f, 1.0f), Art.Glow(null, GameState.Hex("#c896ff"), 1.8f, false), "pearl_top");
            if (GameState.OwnsDecor("stage"))
            {
                Art.Box(world, new Vector3(0, 0.15f, 5.4f), new Vector3(5f, 0.3f, 1.1f), Art.Solid(GameState.Hex("#3a2a5a"), 0.5f), "stage");
                foreach (var x in new[] { -2.2f, 0f, 2.2f })
                    Art.PointLight(world, new Vector3(x, 3.5f, 5f), GameState.Hex(x == 0 ? "#ffd24a" : "#ff6ad5"), 4f, 1.3f, false);
            }
            if (GameState.OwnsDecor("jukebox"))
            {
                Art.Box(world, new Vector3(10.0f, 1.0f, 4.8f), new Vector3(1.1f, 2f, 0.8f), Art.Solid(GameState.Hex("#7a2a8a"), 0.5f), "jukebox");
                Art.Box(world, new Vector3(10.0f, 1.4f, 4.38f), new Vector3(0.8f, 0.8f, 0.05f), Art.Glow(null, GameState.Hex("#ffd24a"), 2f, false), "jukebox_glow");
            }
        }

        void BuildUi()
        {
            canvas = Ui.MakeCanvas(transform);

            // 上方資訊列
            var top = Ui.Image(canvas.transform, "ui_panel");
            top.rectTransform.anchorMin = new Vector2(0, 1);
            top.rectTransform.anchorMax = new Vector2(1, 1);
            top.rectTransform.pivot = new Vector2(0.5f, 1);
            top.rectTransform.offsetMin = new Vector2(8, -62);
            top.rectTransform.offsetMax = new Vector2(-8, -6);
            info = Ui.Label(top.transform, "", 24, null, false, TextAnchor.MiddleLeft);
            Ui.Stretch(info.rectTransform, 16, 170, 11, 11);
            // 特別活動時字會變多：放不下就自動縮小，不要蓋到「提早打烊」
            info.horizontalOverflow = HorizontalWrapMode.Wrap;
            info.verticalOverflow = VerticalWrapMode.Truncate;
            info.resizeTextForBestFit = true;
            info.resizeTextMinSize = 14;
            info.resizeTextMaxSize = 24;
            var close = Ui.Button(top.transform, "提早打烊", End, 24, true);
            Ui.Place((RectTransform)close.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(150, 44));

            var hp = Ui.Panel(canvas.transform, 0, "ui_panel", 10, 0);
            Ui.Place((RectTransform)hp.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -72), new Vector2(100, 40));
            Ui.Label(hp.transform, "點一下等餐的客人：會自動煮好送上（也可以先在下方廚房煮）", 18, Ui.Yellow, false);
            hint = hp.gameObject;

            // 下方廚房列
            var bottom = Ui.Image(canvas.transform, "ui_panel");
            bottom.rectTransform.anchorMin = new Vector2(0, 0);
            bottom.rectTransform.anchorMax = new Vector2(1, 0);
            bottom.rectTransform.pivot = new Vector2(0.5f, 0);
            bottom.rectTransform.offsetMin = new Vector2(8, 6);
            bottom.rectTransform.offsetMax = new Vector2(-8, 104);
            var row = Ui.Row(bottom.transform, 8);
            row.childAlignment = TextAnchor.MiddleCenter;
            row.padding = new RectOffset(10, 10, 10, 10);
            Ui.Stretch((RectTransform)row.transform);
            // 廚房列只放今晚菜單上的菜（最多 6 道）
            var menu = GameState.Recipes.Where(r => stock[r.Id] > 0).ToList();
            if (menu.Count <= 4) Ui.Size(Ui.Label(row.transform, "廚房\n（一次煮一道）", 18, null, false, TextAnchor.MiddleCenter), 140);
            foreach (var r in menu)
            {
                var id = r.Id;
                var b = Ui.Button(row.transform, "", () => Cook(id), 18);
                Ui.Size(b, menu.Count > 4 ? 166 : 196, 76);
                dishButtons[id] = b;
            }
            passLabel = Ui.Label(row.transform, "", 18, null, false, TextAnchor.MiddleLeft);
            Ui.Size(passLabel, 200);
        }

        // ================================================================ 主迴圈

        void OnDestroy() { QuestTracker.Compact = false; Story.LiveNight = 0; }

        void Update()
        {
            if (ended || GameManager.Blocked || FirstDishScene.Open || Menus.ClosedFrame == Time.frameCount) return;
            float dt = Time.deltaTime;
            tAnim += dt;
            timeLeft -= dt;
            if (timeLeft <= 0) { End(); return; }
            if (!rushSaid && !shift && Pacing.IsRush(1f - timeLeft / nightLength))
            {
                rushSaid = true; // v0.68 尖峰時段：中段客人變多
                Sfx.Play("goal", 0.8f);
                Float(new Vector3(DOOR_X - 3f, 2.6f, WALK_Z), "尖峰時段！客人一口氣湧進來了", Ui.Yellow);
                spawnT = Mathf.Min(spawnT, 0.3f);
                StartTour(); // v0.69
            }
            UpdateEvents(dt); // v0.69

            if (cooking != "" && !powerOut)
            {
                cookingT += dt;
                if (cookingT >= CookTime)
                {
                    counter.Add(cooking);
                    cooking = "";
                    Sfx.Play("ding", 0.7f);
                    RefreshPlates();
                    // 有預約的客人：直接送過去
                    var w = customers.FirstOrDefault(x => x.AutoServe && x.State == State.Waiting && counter.Contains(x.Order));
                    if (w != null) Serve(w);
                }
            }
            // 預約排隊：鍋子空了就煮下一位預約客人點的菜
            if (cooking == "" && counter.Count < COUNTER_MAX)
            {
                var next = customers.FirstOrDefault(x => x.AutoServe && x.State == State.Waiting && !counter.Contains(x.Order) && stock[x.Order] > 0);
                if (next != null) Cook(next.Order);
            }
            chefX = Mathf.MoveTowards(chefX, cooking != "" ? POT_X[1] : -3.6f, 6f * dt);
            chef.transform.localPosition = new Vector3(chefX, 0.3f + (cooking != "" ? Mathf.Abs(Mathf.Sin(tAnim * 10f)) * 0.05f : 0f), COUNTER_Z + 0.85f);

            spawnT -= dt;
            if (UpdateShift(dt)) { } // v0.75 換班日：一船一船來
            else if (spawnT <= 0)
            {
                TrySpawn();
                spawnT = UnityEngine.Random.Range(Pacing.SpawnMin, Pacing.SpawnMax) * Pacing.RushMult(1f - timeLeft / nightLength) * Pacing.RepSpawn(GameState.Reputation) * GameState.SpawnMult * (Story.NightQuest() != null && Story.NightQuest().Goal == Goal.MaxStat ? 0.8f : 1f);
            }

            UpdateCustomers(dt);
            UpdateWaiter(dt);
            UpdateServeBot(dt);
            UpdateHover();
            UpdateSteam(dt);
            UpdateFloats(dt);

            // 招牌偶爾閃一下
            float flick = (tAnim % 7f) > 0.12f ? 3.2f : 0.8f;
            signGlow.SetColor("_BaseColor", new Color(flick, flick, flick, 1));

            hint.SetActive(!duel && counter.Count == 0 && cooking == "" && customers.Any(c => c.State == State.Waiting && !c.AutoServe));
            RefreshUi();
        }

        Vector3 SeatPos(int seat)
        {
            return new Vector3(seatX[seat], SEAT_Y, TABLE_Z);
        }

        void UpdateCustomers(float dt)
        {
            for (int i = customers.Count - 1; i >= 0; i--)
            {
                var c = customers[i];
                var seat = SeatPos(c.Seat);
                switch (c.State)
                {
                    case State.Walking:
                        if (Mathf.Abs(c.Pos.x - seat.x) > 0.02f)
                            c.Pos = Vector3.MoveTowards(c.Pos, new Vector3(seat.x, 0, WALK_Z), 4.5f * dt);
                        else
                        {
                            c.Pos = Vector3.MoveTowards(c.Pos, seat, 3f * dt);
                            if (Vector3.Distance(c.Pos, seat) < 0.01f) c.State = State.Waiting;
                        }
                        break;
                    case State.Waiting:
                        c.Patience -= dt * (powerOut ? 0.5f : 1f); // v0.69：停電時大家比較體諒
                        if (c.Patience <= 0)
                        {
                            c.State = State.Leaving;
                            seatTaken[c.Seat] = false;
                            lost++;
                            combo = 0;
                            int pen = c.Type.Special == "critic" || c.Type.Special == "vip" ? 4 : 1;
                            GameState.Reputation = Mathf.Max(0, GameState.Reputation - pen);
                            Sfx.Play("angry");
                            Float(c.Pos + Vector3.up * 2.2f, (c.Type.Special == "vip" ? c.Type == VIP ? "葛雷皺著眉頭走了……這道沒分數。" : c.Type.Name + "慢慢站起來，走了……" : c.Type.Special == "critic" ? "評論家氣走了！" : "生氣離開！") + "聲望 -" + pen, GameState.Hex("#ff6a5a"));
                        }
                        break;
                    case State.Eating:
                        c.T -= dt;
                        if (c.T <= 0)
                        {
                            c.State = State.Leaving;
                            seatTaken[c.Seat] = false;
                            if (c.Plate != null) Destroy(c.Plate);
                        }
                        break;
                    case State.Leaving:
                        if (c.Pos.z > WALK_Z + 0.01f)
                            c.Pos = Vector3.MoveTowards(c.Pos, new Vector3(c.Pos.x, 0, WALK_Z), 3f * dt);
                        else
                            c.Pos = Vector3.MoveTowards(c.Pos, new Vector3(DOOR_X + 1f, 0, WALK_Z), 5.5f * dt);
                        break;
                }
                bool moving = c.State == State.Walking || c.State == State.Leaving;
                float bob = moving && ((tAnim * 6f + c.Pos.x) % 2f) < 1f ? 0.06f : 0f;
                c.Sq.transform.localPosition = c.Pos + Vector3.up * bob;

                bool waiting = c.State == State.Waiting;
                c.Bubble.gameObject.SetActive(waiting);
                if (waiting)
                {
                    var head = c.Pos + new Vector3(0, c.Sq.Height + 0.25f + (c.Seat % 2 == 0 ? 0.55f : 0f), 0);
                    PlaceAtWorld(c.Bubble, head);
                    float ratio = c.Patience / c.Max;
                    c.PatienceFill.fillAmount = ratio;
                    c.PatienceFill.color = Color.Lerp(GameState.Hex("#ff4a3a"), GameState.Hex("#4cd964"), ratio);
                    c.BubbleImg.color = c == hover ? Ui.Yellow : Color.white;
                }

                if (c.State == State.Leaving && c.Pos.x >= DOOR_X + 0.99f)
                {
                    Destroy(c.Sq.gameObject);
                    Destroy(c.Bubble.gameObject);
                    customers.RemoveAt(i);
                }
            }
        }

        /// <summary>服務生：出餐台上有客人點的菜，就幫最急的客人上菜。</summary>
        void UpdateWaiter(float dt)
        {
            if (!GameState.Hired("waiter")) return;
            waiterT -= dt;
            if (waiterT > 0) return;
            waiterT = GameState.Trained("waiter") ? 0.9f : 1.5f;
            var c = customers.Where(x => x.State == State.Waiting && counter.Contains(x.Order))
                             .OrderBy(x => x.Patience / x.Max).FirstOrDefault();
            if (c != null) Serve(c, true);
        }

        float servebotT = 1.2f;

        /// <summary>v0.50 自動送餐車：跟服務生一樣，但是另外算時間。</summary>
        void UpdateServeBot(float dt)
        {
            if (!Automation.ServeBot) return;
            servebotT -= dt;
            if (servebotT > 0) return;
            servebotT = 1.2f;
            var c = customers.Where(x => x.State == State.Waiting && counter.Contains(x.Order))
                             .OrderBy(x => x.Patience / x.Max).FirstOrDefault();
            if (c != null) Serve(c, true);
        }

        void UpdateHover()
        {
            hover = null;
            var ray = cam.ScreenPointToRay(Keys.MousePos);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 60f))
            {
                foreach (var c in customers)
                    if (c.State == State.Waiting && hit.collider.gameObject == c.Sq.gameObject) hover = c;
            }
            foreach (var c in customers)
                c.Sq.SetMaterial(c == hover ? Art.Glow(c.Type.Sprite, Color.white, 1.3f)
                    : (c.Type.Special != null ? Art.Glow(c.Type.Sprite, GameState.Hex("#ffe08a"), 1.15f) : Art.Lit(c.Type.Sprite)));
            if (hover != null && Keys.MouseDown) Serve(hover);
        }

        void UpdateSteam(float dt)
        {
            if (UnityEngine.Random.value < (cooking != "" ? 0.35f : 0.05f))
            {
                var s = Art.SpriteQuad("ui_white", world, false);
                s.SetMaterial(Art.Glow(null, Color.white, 1.2f, false));
                float px = POT_X[cooking != "" ? 1 : UnityEngine.Random.Range(0, 3)];
                s.transform.localPosition = new Vector3(px + UnityEngine.Random.Range(-0.2f, 0.2f), COUNTER_TOP + 0.7f, COUNTER_Z);
                s.transform.localScale = Vector3.one * 0.5f;
                steam.Add(s.transform);
            }
            for (int i = steam.Count - 1; i >= 0; i--)
            {
                var t = steam[i];
                t.localPosition += new Vector3(Mathf.Sin(tAnim * 3f + i) * 0.2f, 0.9f, 0) * dt;
                t.localScale -= Vector3.one * 0.4f * dt;
                if (t.localScale.x <= 0.02f)
                {
                    Destroy(t.gameObject);
                    steam.RemoveAt(i);
                }
            }
        }

        int Pending(string id)
        {
            return customers.Count(c => c.Order == id && (c.State == State.Walking || c.State == State.Waiting));
        }

        void TrySpawn()
        {
            var free = Enumerable.Range(0, seatX.Count).Where(i => !seatTaken[i]).ToList();
            if (free.Count == 0) return;
            var options = new List<string>();
            foreach (var r in GameState.Recipes)
            {
                int avail = stock[r.Id] + counter.Count(x => x == r.Id) - Pending(r.Id);
                // v0.37：今晚熱門菜比較會被點（權重 ×3）
                int w = Kitchen.IsTrend(r.Id) ? 3 : 1;
                for (int k = 0; k < avail * w; k++) options.Add(r.Id);
            }
            // 熱門菜沒放進菜單（或賣完了）：有些客人本來想吃，只好改點別的
            var trend = Kitchen.Trend;
            bool wanted = trend != null && stock.ContainsKey(trend.Id) && stock[trend.Id] + counter.Count(x => x == trend.Id) - Pending(trend.Id) <= 0
                          && UnityEngine.Random.value < 0.35f;
            if (options.Count == 0) return;
            int seat = free[UnityEngine.Random.Range(0, free.Count)];
            var tp = CrewOnly ? CREW[UnityEngine.Random.Range(0, CREW.Length)] : TYPES[UnityEngine.Random.Range(0, TYPES.Length)];
            bool special = GameState.Stars >= 3 && UnityEngine.Random.value < 0.15f && !customers.Any(x => x.Type.Special != null && x.State != State.Leaving);
            if (special && CrewOnly) // v0.77 隊長一晚只來一次
            {
                if (captainCame) special = false;
                else { tp = CAPTAIN; captainCame = true; }
            }
            else if (special) tp = SPECIALS[UnityEngine.Random.Range(0, SPECIALS.Length)];
            // 「評論家訂位」事件：第 3 位客人一定是美食評論家（不管幾星）
            spawnCount++;
            if (DailyEvents.CriticTonight && !criticBooked && spawnCount >= 3) { tp = SPECIALS[0]; criticBooked = true; }
            // v0.65／v0.66：特別夜的客人（勘測隊、新移民、咕嚕的家人、晶語族村民）
            float guestRate;
            var guest = NightGuest(out guestRate);
            if (guest != null && tp.Special == null && UnityEngine.Random.value < guestRate) tp = guest;
            // v0.66 VIP 評鑑夜：葛雷分三次來，一次點一道（第 2、6、10 位客人左右）
            string vipOrder = null;
            var nq = Story.NightQuest();
            if (nq != null && nq.NightRule == "vip" && vipCount < 3 && spawnCount >= 2 + vipCount * 4
                && !customers.Any(x => x.Type.Special == "vip" && x.State != State.Leaving))
            {
                tp = nq.Id == "c7_elders" ? ELDERS[vipCount] : VIP;
                vipCount++;
                vipOrder = PickVipOrder(options);
            }
            if (tp == KID) // 小朋友一定點甜的
            {
                var sweets = options.Where(o => Calendar.Flavors(GameState.Recipe(o)).Contains("甜")).ToList();
                if (sweets.Count > 0) vipOrder = sweets[UnityEngine.Random.Range(0, sweets.Count)];
            }
            if (nq != null && nq.Id == "c4_secret" && spawnCount == 7) tp = MUSTACHE;
            if (nq != null && nq.Id == "c8_mask" && spawnCount == 9) tp = HAT;
            // 礦工隊長一定點菜單上最貴的
            var c = AddCustomer(seat, tp, vipOrder ?? (tp.Special == "captain" ? options.OrderByDescending(o => GameState.DishPrice(GameState.Recipe(o))).First() : options[UnityEngine.Random.Range(0, options.Count)]), wanted);
            if (tp.Special == "vip" && tp != VIP) Float(c.Pos + Vector3.up * 2.6f, tp.Name + "：「" + (vipFlavor != null ? "我想吃「" + vipFlavor + "」的。" : "你決定。") + "」", Ui.Cyan); // v0.78
            else if (tp == VIP) Float(c.Pos + Vector3.up * 2.6f, "葛雷（第 " + vipCount + "／3 道）：「今晚想吃點" + (vipFlavor != null ? "「" + vipFlavor + "」" : "特別") + "的。」", Ui.Cyan);
            else if (tp == HAT) Float(c.Pos + Vector3.up * 2.6f, "「……隨便。你們最拿手的就好。」", Ui.Cyan);
            else if (tp == MUSTACHE) Float(c.Pos + Vector3.up * 2.6f, "「……靠門口的位子，謝謝。」", Ui.Cyan);
            else if (special) Float(c.Pos + Vector3.up * 2.6f, "特別客人：" + tp.Name + "！", Ui.Yellow);
            else if (wanted) Float(c.Pos + Vector3.up * 2.6f, "好想吃" + trend.Name + "……只好點別的", GameState.Hex("#ff9a7a"));
        }

        /// <summary>有客人進門：佔位子、走過去、頭上掛點餐泡泡。</summary>
        Customer AddCustomer(int seat, CustType tp, string order, bool wanted)
        {
            seatTaken[seat] = true;
            var c = new Customer
            {
                Seat = seat,
                Type = tp,
                Order = order,
                Patience = tp.Patience * GameState.PatienceMult,
                Max = tp.Patience * GameState.PatienceMult,
                State = State.Walking,
                Pos = new Vector3(DOOR_X + 0.8f, 0, WALK_Z),
                Wanted = wanted,
            };
            c.Sq = Art.SpriteQuad(tp.Sprite, world);
            var col = c.Sq.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, c.Sq.Height / 2, 0);
            col.size = new Vector3(c.Sq.Width, c.Sq.Height, 0.3f);
            BuildBubble(c);
            customers.Add(c);
            return c;
        }

        /// <summary>葛雷點菜：先挑一個今晚菜單上有的口味，再從那個口味的菜裡挑一道（每道都不重複，盡量）。</summary>
        string PickVipOrder(List<string> options)
        {
            vipFlavor = null;
            var flavors = options.Distinct().SelectMany(o => Calendar.Flavors(GameState.Recipe(o))).Distinct().ToList();
            if (flavors.Count == 0) return null;
            vipFlavor = flavors[UnityEngine.Random.Range(0, flavors.Count)];
            var match = options.Distinct().Where(o => Calendar.Flavors(GameState.Recipe(o)).Contains(vipFlavor)).ToList();
            return match.Count > 0 ? match[UnityEngine.Random.Range(0, match.Count)] : null;
        }

        void BuildBubble(Customer c)
        {
            var r = GameState.Recipe(c.Order);
            var img = Ui.Image(canvas.transform, "ui_bubble");
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.rectTransform.pivot = new Vector2(0.5f, 0);
            img.rectTransform.sizeDelta = new Vector2(196, 56);
            var icon = Ui.Image(img.transform, r.Icon, null, false);
            Ui.Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 4), new Vector2(40, 28));
            var name = Ui.Label(img.transform, r.Name, 18, GameState.Hex("#1a1c24"), false, TextAnchor.MiddleLeft);
            Ui.Place(name.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(54, 6), new Vector2(140, 28));
            Image fill;
            var bar = Ui.Bar(img.transform, Color.green, out fill);
            Ui.Place(bar.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(180, 10));
            c.Bubble = img.rectTransform;
            c.BubbleImg = img;
            c.PatienceFill = fill;
            img.gameObject.SetActive(false);
        }

        void Cook(string id)
        {
            if (ended || cooking != "" || stock[id] <= 0 || counter.Count >= COUNTER_MAX) return;
            stock[id] -= 1;
            cooking = id;
            Sfx.Play("cook", 0.6f);
            cookingT = 0;
        }

        void Serve(Customer c, bool byWaiter = false)
        {
            var r = GameState.Recipe(c.Order);
            int i = counter.IndexOf(c.Order);
            if (i < 0)
            {
                // 一鍵上菜（v0.24）：出餐台沒有就預約，鍋子空了自動煮、煮好自動送
                if (!byWaiter && c.State == State.Waiting)
                {
                    if (stock[c.Order] <= 0) { Float(c.Pos + Vector3.up * 2.4f, r.Name + "賣完了", GameState.Hex("#ff7a6a")); return; }
                    if (!c.AutoServe)
                    {
                        c.AutoServe = true;
                        Float(c.Pos + Vector3.up * 2.4f, "好的！馬上做" + r.Name, Ui.Cyan);
                    }
                    return;
                }
                Float(c.Pos + Vector3.up * 2.4f, "出餐台上還沒有" + r.Name, Ui.Yellow);
                return;
            }
            counter.RemoveAt(i);
            RefreshPlates();
            float ratio = c.Patience / c.Max;
            // v0.37：今晚熱門菜 ×1.5、極品料理（用到極品食材）×1.5、想吃熱門菜沒吃到的客人小費減半
            bool prime = Kitchen.TakePrime(r.Id);
            bool hot = Kitchen.IsTrend(r.Id);
            float mult = (hot ? Kitchen.TrendPriceMult : 1f) * (prime ? 1.5f : 1f) * CheerMult;
            int price = Mathf.RoundToInt(GameState.DishPrice(r) * GameState.PriceMult * c.Type.PriceMult * mult);
            int tip = Mathf.RoundToInt(GameState.DishPrice(r) * 0.4f * c.Type.Tip * ratio * GameState.TipMult * GuestTip * mult * (c.Wanted ? 0.5f : 1f));
            if (freeNight) price = tip = 0; // v0.72 救災之夜：請客
            if (prime) Story.AddStat("prime_served");
            income += price + tip;
            tips += tip;
            served++;
            combo++; // v0.70 對決的拿手菜
            kinds.Add(r.Id); // v0.69
            if (Calendar.Flavors(r).Contains("甜")) sweet++; // v0.73
            if (c.Tour) TourServed(c);
            Story.AddStat("served");
            Sfx.Play("coin", 0.8f, prime ? 1.15f : 1f);
            bool firstTime = Story.Stat("dish_" + r.Id) == 0; // v0.42：這道菜第一次上桌
            Story.AddStat("dish_" + r.Id);
            Skills.AddXp("cook", 2); // v0.45 料理經驗
            GameState.Money += price + tip;
            int rep = GameState.RepPerServe + (prime ? 1 : 0) + (freeNight ? 2 : 0);
            if (c.Type.Special == "critic" || c.Type.Special == "vip") rep += ratio > 0.4f ? 5 : 1;
            int starsBefore = GameState.Stars, fameBefore = GameState.Fame;
            GameState.Reputation += rep;
            if (c.Type.Special == "critic") Float(c.Pos + Vector3.up * 2.7f, "評論家：「" + (ratio > 0.4f ? "了不起的一餐。" : "還可以。") + "」聲望 +" + rep, Ui.Cyan);
            if (c.Type.Special == "vip")
            {
                vipServed++;
                LastVipServed = vipServed;
                var vq = Story.NightQuest();
                Story.MaxStat(vq != null && vq.NightRule == "vip" ? vq.Key : "vip", vipServed);
                Story.Tick();
                if (c.Type != VIP) Float(c.Pos + Vector3.up * 2.7f, c.Type.Name + "：「" + (vipServed == 1 ? "……軟軟的。好。" : vipServed == 2 ? "舌頭，醒過來了。" : "再一碗。小孩子不要看。") + "」　" + vipServed + "／3", Ui.Cyan);
                else
                {
                string[] says = { "嗯。這個口味，我記下了。", "……再來一道。", "好。我知道要怎麼寫了。" };
                Float(c.Pos + Vector3.up * 2.7f, "葛雷：「" + says[Mathf.Clamp(vipServed - 1, 0, 2)] + "」評鑑 " + vipServed + "／3", Ui.Cyan);
                }
            }
            if (GameState.Stars > starsBefore) Float(new Vector3(0, 4.5f, 3f), "餐館升到 " + GameState.StarText + "！", Ui.Yellow);
            else if (GameState.Fame > fameBefore) { Sfx.Play("levelup", 0.8f); Float(new Vector3(0, 4.5f, 3f), "升到「名店 " + GameState.Fame + " 級」！菜價 +" + GameState.FamePercent + "%", Ui.Yellow); }
            c.State = State.Eating;
            c.T = Pacing.EatTime;
            var plate = Art.SpriteQuad(r.Icon, world, false);
            float side = Mathf.Sign(TABLE_X[c.Seat / 2] - seatX[c.Seat]);
            plate.transform.localPosition = new Vector3(seatX[c.Seat] + side * 0.95f, 1.0f, TABLE_Z - 0.2f);
            c.Plate = plate.gameObject;
            if (firstTime) FirstDishScene.Show(transform, r, c.Type.Name, c.Type.Sprite, ratio, prime, hot, c.Type.Sprite == "cust_robot");
            Float(c.Pos + Vector3.up * 2.2f, (byWaiter ? "服務生上菜 " : "") + (prime ? "★極品 " : "") + (hot ? "熱門 " : "") + (freeNight ? "請客！" : "+$" + (price + tip)), prime ? Ui.Yellow : GameState.Hex("#8cff7a"));
        }

        void RefreshPlates()
        {
            foreach (var p in counterPlates) Destroy(p);
            counterPlates.Clear();
            for (int i = 0; i < counter.Count; i++)
            {
                var p = Art.SpriteQuad(GameState.Recipe(counter[i]).Icon, world, false);
                p.transform.localPosition = new Vector3(PASS_X + 0.4f + i * 1.3f, COUNTER_TOP + 0.12f, COUNTER_Z - 0.1f);
                counterPlates.Add(p.gameObject);
            }
        }

        void RefreshUi()
        {
            Story.LiveNight = LiveResult();
            info.text = (Pacing.IsRush(1f - timeLeft / nightLength) ? "<color=#ff8a5a>尖峰時段！</color>｜剩 " : "營業中｜剩 ") + Ui.Y(Mathf.CeilToInt(timeLeft) + "秒") + (freeNight ? "　　今晚請客 " + Ui.Y(served + " 份") : "　　今晚營收 " + Ui.Y("$" + income)) +
                        EventInfo() + "｜" + Ui.Y(GameState.StarText) + " 聲望 " + GameState.Reputation + "｜資金 " + Ui.Y("$" + GameState.Money);
            foreach (var r in GameState.Recipes)
            {
                Button b;
                if (!dishButtons.TryGetValue(r.Id, out b)) continue;
                int pr;
                Kitchen.TonightPrime.TryGetValue(r.Id, out pr);
                Ui.ButtonText(b).text = (Kitchen.IsTrend(r.Id) ? "<color=#ff8a5a>熱門</color> " : "") + r.Name + "\n（剩" + stock[r.Id] + "份" + (pr > 0 ? "，★" + pr : "") + "）｜" + Ui.Y(freeNight ? "請客" : "$" + GameState.DishPrice(r));
                Ui.SetInteractable(b, cooking == "" && stock[r.Id] > 0 && counter.Count < COUNTER_MAX);
            }
            string ck = cooking != "" ? Ui.C(GameState.Recipe(cooking).Name) + " " + Mathf.RoundToInt(cookingT / CookTime * 100) + "%" : "—";
            passLabel.text = "出餐台（" + counter.Count + "/" + COUNTER_MAX + "盤）\n烹飪中：" + ck;
        }

        void PlaceAtWorld(RectTransform rt, Vector3 worldPos)
        {
            var sp = cam.WorldToScreenPoint(worldPos);
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, sp, null, out local);
            rt.anchoredPosition = local;
        }

        void Float(Vector3 worldPos, string text, Color color)
        {
            var t = Ui.Label(canvas.transform, text, 24, color, false, TextAnchor.MiddleCenter);
            Ui.Outline(t, new Color(0.05f, 0.06f, 0.1f), 2);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(400, 34);
            floats.Add(new KeyValuePair<RectTransform, float>(t.rectTransform, 1.4f));
            floatWorld.Add(worldPos);
        }

        void UpdateFloats(float dt)
        {
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                float t = floats[i].Value - dt;
                var rt = floats[i].Key;
                floatWorld[i] += Vector3.up * dt * 0.8f;
                if (t <= 0)
                {
                    Destroy(rt.gameObject);
                    floats.RemoveAt(i);
                    floatWorld.RemoveAt(i);
                    continue;
                }
                floats[i] = new KeyValuePair<RectTransform, float>(rt, t);
                PlaceAtWorld(rt, floatWorld[i]);
                var txt = rt.GetComponent<Text>();
                var c = txt.color;
                c.a = Mathf.Clamp01(t / 0.4f);
                txt.color = c;
            }
        }

        void End()
        {
            if (ended) return;
            ended = true;
            bool refunded = false;
            foreach (var kv in stock)
            {
                if (kv.Value <= 0) continue;
                foreach (var need in GameState.Recipe(kv.Key).Needs)
                {
                    GameState.Storage[need.Key] += need.Value * kv.Value;
                    refunded = true;
                }
            }
            Kitchen.ReturnPrime();
            EndDuel(); // v0.70
            LastSweet = sweet;
            LastKinds = kinds.Count; // v0.69
            LastTourOk = tourTotal > 0 && tourServed >= tourTotal;
            LastTourMoved = shift && DailyEvents.Is("tour_group"); // v0.77
            // v0.60：每出 3 份菜留下 1 份廚餘，給地底生態艙的生物吃
            if (served > 0) GameState.Storage["scraps"] += Mathf.Max(1, served / 3);
            if (finished != null) finished(income, tips, served, lost, refunded);
        }
    }
}
