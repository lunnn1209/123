using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>地底生物的行動方式。</summary>
    public enum Move { Walk, Flee, Hide, Fly, Hop }

    public class Species
    {
        public string Id, Name, Desc, Sprite;
        public int LayerMin, LayerMax;
        public Move Move;
        public float Hp = 3f, Damage = 8f, Speed = 1.4f, Weight = 1f;
        public string[] Drops = { "meat" };
        public bool NetOnly, Boss;
        // v0.63 Boss 用
        public float BossWidth = 2.8f;
        public int Phases = 1;
        public string BossTip = "牠撞過來時往後退，等牠轉身再用雷射打", BossDown;
        // v0.64 第 1～4 章的地層 Boss
        public string BossAi;      // burrow 鑽地、shield 冰甲、summon 召喚、lava 噴火＋潛岩漿；null = 一般走路／飛行
        public string Quest;       // 由哪個主線任務帶出來（接到任務才會出現，打倒一次就不再出現）
        public string Minion = "abysseel"; // 換階段或召喚時叫出來的小怪
        public bool FacesRight;    // 原圖朝右（從小生物圖放大的 Boss）
    }

    /// <summary>
    /// 火星生物圖鑑（v0.41，吸引力改造第 3 項）：地底 5 層共 20 種生物，各有自己的行動方式。
    /// 第一次擊倒或活捉會跳出「新發現」卡片，圖鑑收集到 5／10／15／20 種有獎勵。
    /// 旗標：bx_&lt;id&gt; 擊倒數、bn_&lt;id&gt; 活捉數、bk_&lt;n&gt; 收集獎勵領過。
    /// </summary>
    public static class Bestiary
    {
        public static readonly string[] MoveNames = { "會追人", "一靠近就逃", "偽裝埋伏", "在空中飛", "跳來跳去" };

        public static readonly Species[] All =
        {
            // ---- 紅土層
            new Species { Id = "crawler", Name = "火星甲殼蟲", Sprite = "crawler", LayerMin = 0, LayerMax = 2, Move = Move.Walk, Weight = 3f,
                Desc = "最常見的地底居民。看到人就衝過來咬太空衣，但殼下的肉烤起來香得不得了。" },
            new Species { Id = "sandmouse", Name = "紅沙鼠", Sprite = "sandmouse", LayerMin = 0, LayerMax = 0, Move = Move.Flee, Damage = 0, Speed = 2.2f, Hp = 1.5f, NetOnly = true, Drops = new[] { "loin" }, Weight = 1.4f,
                Desc = "膽小又跑得快，雷射一照就鑽進岩縫。肉質細嫩，只能用電擊網活捉。" },
            new Species { Id = "rockcrab", Name = "岩殼蟹", Sprite = "rockcrab", LayerMin = 0, LayerMax = 1, Move = Move.Hide, Damage = 10f, Speed = 1.6f, Hp = 4f, Drops = new[] { "claw", "iron" }, Weight = 1.2f,
                Desc = "平常縮成一顆紅色石頭，等人走近才突然跳出來夾。殼裡常卡著鐵礦。" },
            new Species { Id = "dustmoth", Name = "塵蛾", Sprite = "dustmoth", LayerMin = 0, LayerMax = 1, Move = Move.Fly, Damage = 0, Speed = 1.5f, Hp = 1.5f, Drops = new[] { "microbe" }, Weight = 1f,
                Desc = "在洞穴裡慢慢飄的蛾，翅膀上的粉會微微發光。不咬人，抓到能刮下發光微生物。" },
            // ---- 冰窟層
            new Species { Id = "frostbeetle", Name = "霜殼甲蟲", Sprite = "frostbeetle", LayerMin = 1, LayerMax = 1, Move = Move.Walk, Damage = 10f, Speed = 1.5f, Hp = 4.5f, Drops = new[] { "meat", "ice" }, Weight = 1.5f,
                Desc = "甲殼蟲的冰窟親戚，殼上結著一層冰。比較硬，咬得也比較痛。" },
            new Species { Id = "frosthare", Name = "霜跳兔", Sprite = "frosthare", LayerMin = 1, LayerMax = 1, Move = Move.Hop, Damage = 0, Speed = 2f, Hp = 1.5f, NetOnly = true, Weight = 1f,
                Desc = "在冰面上一蹦一蹦。一受驚就跳得老遠，只能用電擊網活捉。" },
            new Species { Id = "icejelly", Name = "冰晶水母", Sprite = "icejelly", LayerMin = 1, LayerMax = 2, Move = Move.Fly, Damage = 6f, Speed = 0.9f, Hp = 2.5f, Drops = new[] { "jellyfin", "ice" }, Weight = 1f,
                Desc = "在冷空氣裡漂浮的透明水母，觸手碰到會凍傷。身體是冰晶和發光微生物。" },
            new Species { Id = "snowslug", Name = "雪蛞蝓", Sprite = "snowslug", LayerMin = 1, LayerMax = 1, Move = Move.Walk, Damage = 4f, Speed = 0.6f, Hp = 3f, Weight = 0.8f,
                Desc = "慢吞吞的大蛞蝓，爬過的地方會結霜。不太危險，肉吃起來像干貝。" },
            // ---- 菌洞層
            new Species { Id = "sporebug", Name = "孢子蟲", Sprite = "sporebug", LayerMin = 2, LayerMax = 2, Move = Move.Walk, Damage = 9f, Speed = 1.7f, Hp = 3f, Drops = new[] { "meat", "fungus" }, Weight = 1.6f,
                Desc = "背上長著火星菇的甲蟲。跑得比甲殼蟲快，擊倒會掉下菇。" },
            new Species { Id = "shroomfrog", Name = "菇菇蛙", Sprite = "shroomfrog", LayerMin = 2, LayerMax = 2, Move = Move.Hop, Damage = 7f, Speed = 1.8f, Hp = 3f, Drops = new[] { "frogleg", "fungus" }, Weight = 1f,
                Desc = "頭頂一朵菇的青蛙，會朝人跳過來撞。腿肉很有嚼勁。" },
            new Species { Id = "glowmoth", Name = "螢光蛾", Sprite = "glowmoth", LayerMin = 2, LayerMax = 3, Move = Move.Fly, Damage = 0, Speed = 1.8f, Hp = 1.5f, NetOnly = true, Drops = new[] { "microbe", "microbe" }, Weight = 0.9f,
                Desc = "整隻都在發光的蛾。雷射一照就飛走，用電擊網才抓得到，身上全是發光微生物。" },
            new Species { Id = "mimic", Name = "擬菇怪", Sprite = "mimic", LayerMin = 2, LayerMax = 2, Move = Move.Hide, Damage = 12f, Speed = 2f, Hp = 4f, Drops = new[] { "meat", "fungus", "fungus" }, Weight = 0.8f,
                Desc = "偽裝成一朵大火星菇。想採菇的人一靠近，牠就張開大鉗子撲上來。" },
            // ---- 熔岩層
            new Species { Id = "lavalizard", Name = "熔岩蠑螈", Sprite = "lavalizard", LayerMin = 3, LayerMax = 3, Move = Move.Walk, Damage = 12f, Speed = 2f, Hp = 5f, Drops = new[] { "lizardtail", "pepper" }, Weight = 1.5f,
                Desc = "在熔岩邊曬太陽的蠑螈，跑起來很快。肉帶著辣味，常含著熔岩辣椒的種子。" },
            new Species { Id = "firebat", Name = "火焰蝠", Sprite = "firebat", LayerMin = 3, LayerMax = 4, Move = Move.Fly, Damage = 10f, Speed = 2.2f, Hp = 3f, Weight = 1.1f,
                Desc = "翅膀邊緣燒得通紅的蝙蝠，會從上面俯衝下來。" },
            new Species { Id = "coalcrab", Name = "炭甲蟹", Sprite = "coalcrab", LayerMin = 3, LayerMax = 3, Move = Move.Hide, Damage = 14f, Speed = 1.8f, Hp = 6f, Drops = new[] { "claw", "pepper" }, Weight = 1f,
                Desc = "看起來就是一塊燒黑的石頭。踩到旁邊才會醒來，殼燙得像炭火。" },
            new Species { Id = "sparkmouse", Name = "火花鼠", Sprite = "sparkmouse", LayerMin = 3, LayerMax = 3, Move = Move.Flee, Damage = 0, Speed = 2.6f, Hp = 1.5f, NetOnly = true, Drops = new[] { "loin", "pepper" }, Weight = 0.8f,
                Desc = "跑起來會冒火花的小鼠，速度極快。只能用電擊網活捉。" },
            // ---- 深淵層
            new Species { Id = "abysseel", Name = "深淵鰻", Sprite = "abysseel", LayerMin = 4, LayerMax = 4, Move = Move.Fly, Damage = 13f, Speed = 1.6f, Hp = 5f, Drops = new[] { "eel", "pearl" }, Weight = 1.3f,
                Desc = "在高壓的空氣裡游泳的鰻魚。看到光就纏過來。" },
            new Species { Id = "crysturtle", Name = "晶殼龜", Sprite = "crysturtle", LayerMin = 4, LayerMax = 4, Move = Move.Walk, Damage = 8f, Speed = 0.5f, Hp = 10f, Drops = new[] { "meat", "pearl", "rare" }, Weight = 0.9f,
                Desc = "背殼長滿結晶的老龜，很硬但很慢。殼上的結晶是稀土。" },
            new Species { Id = "ghostfish", Name = "幽光魚", Sprite = "ghostfish", LayerMin = 4, LayerMax = 4, Move = Move.Flee, Damage = 0, Speed = 2.4f, Hp = 1.5f, NetOnly = true, Drops = new[] { "meat", "pearl" }, Weight = 0.8f,
                Desc = "在深淵的地面上滑行的半透明魚。一有動靜就溜走，只能用電擊網活捉。" },
            new Species { Id = "guardian", Name = "守護巨獸", Sprite = "boss", LayerMin = 4, LayerMax = 4, Move = Move.Walk, Damage = 15f, Speed = 1f, Hp = 30f, Weight = 0f, Boss = true, Drops = new[] { "meat", "meat", "meat", "rare", "rare" },
                Phases = 2, BossTip = "牠撞過來時往後退，等牠轉身再用雷射打。血量剩一半會暴怒",
                BossDown = "守護巨獸倒下了……結晶的光暗了一瞬，又亮了回來。",
                Desc = "守在深淵結晶旁的巨大生物。牠到底在守護什麼？" },
            // ---- v0.64 第 1～4 章：赤岩地底每一層的 Boss（接到任務才出現，打倒一次就不再出現）
            new Species { Id = "sandworm", Name = "沙蟲幼體", Sprite = "boss_sandworm", LayerMin = 0, LayerMax = 0, Move = Move.Walk, Damage = 8f, Speed = 1.2f, Hp = 14f, Weight = 0f, Boss = true, BossWidth = 2.6f,
                BossAi = "burrow", Quest = "c1_worm", FacesRight = true, Drops = new[] { "meat", "meat", "iron", "iron", "copper" },
                BossTip = "牠會鑽進土裡，從你腳下冒出來。地面在震動時趕快走開",
                BossDown = "沙蟲幼體縮回地底，不敢再出來了。宿舍的地基，可以放心打了。",
                Desc = "紅土層的巨大沙蟲幼蟲。會鑽進土裡，從獵物腳下突然冒出來。" },
            new Species { Id = "icecrab", Name = "冰甲蟹", Sprite = "boss_icecrab", LayerMin = 1, LayerMax = 1, Move = Move.Walk, Damage = 10f, Speed = 1.0f, Hp = 20f, Weight = 0f, Boss = true, BossWidth = 2.4f,
                BossAi = "shield", Quest = "c2_crab", FacesRight = true, Drops = new[] { "ice", "ice", "ice", "copper", "titanium" },
                BossTip = "正面的冰甲打不穿。等牠衝過頭、停下來喘氣時，從背後打",
                BossDown = "冰甲蟹的殼裂開了。冰窟深處的水管，終於可以接過去了。",
                Desc = "冰窟層的大螃蟹，正面有一層厚厚的冰甲。衝撞之後會累得停下來。" },
            new Species { Id = "sporequeen", Name = "孢子母巢", Sprite = "boss_sporequeen", LayerMin = 2, LayerMax = 2, Move = Move.Walk, Damage = 9f, Speed = 0f, Hp = 24f, Weight = 0f, Boss = true, BossWidth = 2.6f,
                BossAi = "summon", Quest = "c3_spore", FacesRight = true, Minion = "sporebug", Drops = new[] { "fungus", "fungus", "fungus", "microbe", "microbe" },
                BossTip = "母巢不會動，但會一直噴出孢子蟲。先清小怪，再集中打本體",
                BossDown = "母巢枯萎了。菌洞裡的綠光，第一次安靜下來。",
                Desc = "菌洞層深處的巨大菌巢，會不停孵出孢子蟲來保護自己。" },
            new Species { Id = "lavawyrm", Name = "熔岩蠕龍", Sprite = "boss_lavawyrm", LayerMin = 3, LayerMax = 3, Move = Move.Walk, Damage = 12f, Speed = 1.3f, Hp = 28f, Weight = 0f, Boss = true, BossWidth = 3.0f,
                BossAi = "lava", Quest = "c4_wyrm", FacesRight = true, Drops = new[] { "pepper", "pepper", "pepper", "gold", "gold" },
                BossTip = "牠會噴火球，還會潛進岩漿換位置。火球用跳的躲開",
                BossDown = "蠕龍沉進岩漿，再也沒有浮上來。牠守著的地方，長滿了熔岩辣椒。",
                Desc = "熔岩層的火龍，會吐出火球，受傷時潛進岩漿換個地方冒出來。" },
            // ---- v0.63 第 6～10 章潛點的 Boss
            new Species { FacesRight = true, Id = "frosteel", Name = "冰原霜鰻", Sprite = "boss_frosteel", LayerMin = 1, LayerMax = 1, Move = Move.Fly, Damage = 15f, Speed = 1.5f, Hp = 34f, Weight = 0f, Boss = true, BossWidth = 3.2f,
                Drops = new[] { "eel", "eel", "ice", "ice", "titanium" }, BossTip = "牠會在冰湖裡繞圈再衝過來，躲開之後趁牠游走時打",
                BossDown = "霜鰻沉進了冰湖。湖底的岩壁上，好像刻著什麼符號……",
                Desc = "北極冰下湖的主人，身長十幾公尺的鰻魚。在零下的湖水和冷空氣之間來回游。" },
            new Species { Id = "templemech", Name = "遺跡守衛機兵", Sprite = "boss_templemech", LayerMin = 4, LayerMax = 4, Move = Move.Walk, Damage = 17f, Speed = 1.2f, Hp = 42f, Weight = 0f, Boss = true, BossWidth = 2.9f,
                Drops = new[] { "rare", "rare", "gold", "gold", "microbe" }, BossTip = "機兵很硬，衝過來時跳開，從背後打",
                BossDown = "機兵的眼睛暗了下來。神殿深處，傳來一聲很輕的嘆息。",
                Desc = "晶語族祖先造的守衛。醒來之後失去控制，開始吸走村子的光。" },
            new Species { FacesRight = true, Id = "fireray", Name = "火焰飛鰩", Sprite = "boss_fireray", LayerMin = 3, LayerMax = 3, Move = Move.Fly, Damage = 18f, Speed = 1.8f, Hp = 40f, Weight = 0f, Boss = true, BossWidth = 3.2f,
                Drops = new[] { "pepper", "pepper", "pepper", "gold", "rare" }, BossTip = "牠從熔岩上方俯衝，衝完會停一下，那時候打",
                BossDown = "飛鰩落進熔岩，濺起一大片火花。牠剛剛守著的岩縫裡，好像卡著什麼東西。",
                Desc = "在奧林帕斯熔岩管裡滑翔的巨大鰩魚，翅膀邊緣燒得通紅。" },
            new Species { FacesRight = true, Id = "stormeye", Name = "沙暴之眼", Sprite = "boss_stormeye", LayerMin = 3, LayerMax = 3, Move = Move.Fly, Damage = 16f, Speed = 1.7f, Hp = 46f, Weight = 0f, Boss = true, BossWidth = 3.0f,
                Drops = new[] { "gold", "gold", "rare", "rare", "copper" }, BossTip = "牠會跟著你飄，保持距離，雷射別停",
                BossDown = "沙暴之眼散成了一團細沙。峽谷外的風，好像小了一點。",
                Desc = "水手谷底一團會發光的沙旋風。全球沙暴的時候，牠會變得特別大。" },
            new Species { Id = "shadow", Name = "心臟的影子", Sprite = "boss_shadow", LayerMin = 4, LayerMax = 4, Move = Move.Walk, Damage = 18f, Speed = 1.3f, Hp = 60f, Weight = 0f, Boss = true, BossWidth = 3.3f, Phases = 3,
                Drops = new[] { "rare", "rare", "rare", "pearl", "pearl" }, BossTip = "三個階段，每過一階段會變快並叫出小影子。先清小怪，再打本體",
                BossDown = "影子散去了。頭頂上，火星之心的光，穩穩地亮著。",
                Desc = "火星之心醒來前長出的影子。不趕走它，整顆星球的地底都會塌下去。" },
        };

        public static Species Get(string id) { return All.FirstOrDefault(s => s.Id == id); }
        public static int Defeated(string id) { return GameState.Flag("bx_" + id); }
        public static int Netted(string id) { return GameState.Flag("bn_" + id); }
        public static bool Known(string id) { return Defeated(id) + Netted(id) > 0; }
        public static int KnownCount { get { return All.Count(s => Known(s.Id)); } }

        public static readonly int[] Milestones = { 5, 10, 15, 20 };
        public static string MilestoneReward(int i)
        {
            switch (i)
            {
                case 0: return "$300＋電擊網 ×5";
                case 1: return "$800＋殖民地經驗 100";
                case 2: return "$1500＋返回信標 ×3";
                default: return "$3000＋稱號「火星生物學家」";
            }
        }

        public static bool PendingTip;

        /// <summary>剛發現的生物（給畫面跳卡片用）。</summary>
        public static Species JustFound;
        public static string JustMilestone;

        /// <summary>記錄一次擊倒或活捉。第一次遇到回傳 true。</summary>
        public static bool Record(Species sp, bool net)
        {
            if (sp == null) return false;
            bool first = !Known(sp.Id);
            Skills.AddXp("explore", sp.Boss ? 30 : 3); // v0.45 探勘經驗
            string k = (net ? "bn_" : "bx_") + sp.Id;
            GameState.Flags[k] = GameState.Flag(k) + 1;
            if (!first) return false;
            JustFound = sp;
            Goals.AddXp(10);
            GameState.Money += 30;
            int n = KnownCount;
            for (int i = 0; i < Milestones.Length; i++)
            {
                if (n < Milestones[i] || GameState.Flag("bk_" + i) > 0) continue;
                GameState.Flags["bk_" + i] = 1;
                switch (i)
                {
                    case 0: GameState.Money += 300; Kitchen.Nets += 5; break;
                    case 1: GameState.Money += 800; Goals.AddXp(100); break;
                    case 2: GameState.Money += 1500; GameState.Beacons += 3; break;
                    default: GameState.Money += 3000; GameState.Flags["biologist"] = 1; break;
                }
                JustMilestone = "圖鑑收集 " + Milestones[i] + " 種！獎勵：" + MilestoneReward(i);
            }
            return true;
        }

        public static string LayerName(Species s)
        {
            string a = DivePhase.LAYERS[s.LayerMin].Name;
            return s.LayerMax > s.LayerMin ? a + "～" + DivePhase.LAYERS[s.LayerMax].Name : a;
        }

        public static string DropText(Species s)
        {
            return string.Join("、", s.Drops.Distinct().Select(GameState.ItemName));
        }
    }

    /// <summary>第一次擊倒或活捉時跳出的「新發現」卡片。開著時地底的時間停住。</summary>
    public class DiscoveryCard : MonoBehaviour
    {
        public static bool Open;
        public Species Sp;
        public string Milestone;
        public bool Net;
        float opened;

        void Start()
        {
            Open = true;
            opened = Time.unscaledTime;
            var cv = Ui.MakeCanvas(transform, 48);
            var shade = Ui.Image(cv.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.6f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var v = Ui.CenterPanel(cv.transform, 560);
            v.childAlignment = TextAnchor.UpperCenter;
            Ui.Label(v.transform, "新發現！", 22, Ui.Cyan, false, TextAnchor.MiddleCenter);
            Ui.Header(v.transform, Sp.Name, 40);
            var img = Ui.Image(v.transform, Sp.Sprite + "_a", null, false);
            Ui.Size(img, 360, 200);
            Ui.Label(v.transform, Sp.Desc, 20, null, true, TextAnchor.MiddleCenter);
            Ui.Label(v.transform, "出沒：" + Bestiary.LayerName(Sp) + "　｜　" + Bestiary.MoveNames[(int)Sp.Move] +
                                  "\n可以取得：" + Ui.Y(Bestiary.DropText(Sp)) + (Sp.NetOnly ? "\n" + Ui.C("只能用電擊網活捉") : ""), 18, new Color(1, 1, 1, 0.8f), true, TextAnchor.MiddleCenter);
            Ui.Label(v.transform, (Net ? "活捉成功" : "擊倒") + "　圖鑑 " + Ui.Y(Bestiary.KnownCount + " / " + Bestiary.All.Length) + "　殖民地經驗 +10　$30", 18, null, false, TextAnchor.MiddleCenter);
            if (!string.IsNullOrEmpty(Milestone)) Ui.Label(v.transform, Milestone, 20, Ui.Yellow, true, TextAnchor.MiddleCenter);
            Ui.Label(v.transform, "<color=#8a93a8>" + Ui.Key("空白鍵") + " 或點一下繼續</color>", 16, null, false, TextAnchor.MiddleCenter);
            Sfx.Play("quest");
        }

        void Update()
        {
            if (Time.unscaledTime - opened < 0.5f) return;
            if (Keys.ActionPressed || Keys.UsePressed || Keys.ConfirmPressed || Keys.MouseDown || Keys.EscPressed)
            {
                Menus.ClosedFrame = Time.frameCount;
                Destroy(gameObject);
            }
        }

        void OnDestroy() { Open = false; }

        public static void Show(Transform parent, Species sp, bool net)
        {
            var go = new GameObject("Discovery");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<DiscoveryCard>();
            c.Sp = sp;
            c.Net = net;
            c.Milestone = Bestiary.JustMilestone;
            Bestiary.JustFound = null;
            Bestiary.JustMilestone = null;
        }
    }

    /// <summary>圖鑑畫面：5 層 × 4 種，沒發現的只顯示剪影和出沒地層。</summary>
    public class BestiaryPanel : MonoBehaviour
    {
        public static bool IsOpen;
        public Action Closed;
        Canvas canvas;
        Text detail;
        int openFrame;
        bool pausedHere;

        /// <summary>單獨開啟（G 鍵）：暫停遊戲，關掉時恢復。</summary>
        public static void OpenStandalone(Transform parent, bool pause = true)
        {
            if (IsOpen) return;
            var go = new GameObject("Bestiary");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<BestiaryPanel>();
            p.pausedHere = pause;
            p.Closed = () => Destroy(go);
        }

        void Start()
        {
            IsOpen = true;
            openFrame = Time.frameCount;
            ShopScreen.WorldOpen = true;
            if (pausedHere) { GameManager.Paused = true; Time.timeScale = 0f; }
            canvas = Ui.MakeCanvas(transform, 46);
            var shade = Ui.Image(canvas.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.88f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;

            ScrollRect scroll;
            var v = Ui.ScrollPanel(canvas.transform, 1000, 660, out scroll, 16, 8);
            var srt = (RectTransform)scroll.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0, 10);
            srt.sizeDelta = new Vector2(1000, 660);

            Ui.Header(v.transform, "火星生物圖鑑　" + Bestiary.KnownCount + " / " + Bestiary.All.Length, 30);
            string ms = "";
            for (int i = 0; i < Bestiary.Milestones.Length; i++)
            {
                bool got = GameState.Flag("bk_" + i) > 0;
                ms += (i > 0 ? "　" : "") + (got ? "<color=#8cff7a>已領 " : "<color=#8a93a8>") + Bestiary.Milestones[i] + " 種：" + Bestiary.MilestoneReward(i) + "</color>";
            }
            Ui.Label(v.transform, ms, 16);
            detail = Ui.Label(v.transform, "點一張卡片看詳細資料。", 18, Ui.Cyan);

            for (int L = 0; L < DivePhase.LAYERS.Length; L++)
            {
                Ui.Label(v.transform, DivePhase.LAYERS[L].Name + "（" + DivePhase.LAYERS[L].Top + " 公尺～）", 20, Ui.Yellow);
                var row = Ui.Row(v.transform, 10);
                foreach (var s in Bestiary.All.Where(x => x.LayerMin == L))
                {
                    var sp = s;
                    bool known = Bestiary.Known(s.Id);
                    var card = Ui.Image(row.transform, known ? "ui_header" : "ui_btn");
                    Ui.Size(card, 230, 150);
                    var cl = card.gameObject.AddComponent<VerticalLayoutGroup>();
                    cl.padding = new RectOffset(8, 8, 8, 8);
                    cl.childAlignment = TextAnchor.UpperCenter;
                    cl.childControlWidth = cl.childControlHeight = true;
                    cl.childForceExpandWidth = true;
                    cl.childForceExpandHeight = false;
                    var pic = Ui.Image(card.transform, s.Sprite + "_a", known ? Color.white : new Color(0, 0, 0, 0.85f), false);
                    Ui.Size(pic, -1, 70);
                    Ui.Label(card.transform, known ? s.Name : "？？？", 20, known ? null : (Color?)new Color(1, 1, 1, 0.5f), false, TextAnchor.MiddleCenter);
                    Ui.Label(card.transform, known ? "擊倒 " + Bestiary.Defeated(s.Id) + "　活捉 " + Bestiary.Netted(s.Id) + (Marsgram.PhotoStars(s.Id) > 0 ? "　照片 " + new string('★', Marsgram.PhotoStars(s.Id)) : "") : (s.NetOnly ? "要用電擊網" : " "), 15,
                             new Color(1, 1, 1, 0.65f), false, TextAnchor.MiddleCenter);
                    var btn = card.gameObject.AddComponent<Button>();
                    btn.targetGraphic = card;
                    btn.onClick.AddListener(() => ShowDetail(sp));
                }
            }
            Ui.Label(v.transform, "<color=#8a93a8>" + Ui.Key("G") + " / " + Ui.Key("ESC") + " 關閉</color>", 16, null, false, TextAnchor.MiddleCenter);
        }

        void ShowDetail(Species s)
        {
            Sfx.Play("click");
            if (!Bestiary.Known(s.Id))
            {
                detail.text = "？？？ — 出沒：" + Bestiary.LayerName(s) + (s.NetOnly ? "。聽說雷射一照就會逃走，要用電擊網。" : "。還沒遇過。");
                return;
            }
            detail.text = Ui.Y(s.Name) + "（" + Bestiary.LayerName(s) + "・" + Bestiary.MoveNames[(int)s.Move] + "）" + s.Desc +
                          "\n可以取得：" + Bestiary.DropText(s) + (s.NetOnly ? "　" + Ui.C("只能用電擊網活捉") : "") +
                          (s.Damage > 0 ? "　會咬人" : "　不會攻擊");
        }

        void Update()
        {
            if (Time.frameCount == openFrame) return;
            if (Keys.EscPressed || Keys.BookPressed)
            {
                Menus.ClosedFrame = Time.frameCount;
                if (Closed != null) Closed();
            }
        }

        void OnDestroy()
        {
            IsOpen = false;
            ShopScreen.WorldOpen = false;
            if (pausedHere) { GameManager.Paused = false; Time.timeScale = 1f; }
        }
    }
}
