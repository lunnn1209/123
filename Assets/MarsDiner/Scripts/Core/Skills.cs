using System;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    public class SkillDef
    {
        public string Id, Name, Gains, PerLevel;
        public string[] Spec5Names, Spec5Desc, Spec10Names, Spec10Desc;
    }

    /// <summary>
    /// 技能等級（v0.45）＋殖民地徽章（v0.58，取代原本 5、10 級二選一的永久專精）：
    /// 農耕、探勘、料理、經營四項，各 Lv1～10，每級有小加成。
    /// 每項技能有 4 枚徽章，在 Lv.4、6、8、10 解鎖；徽章裝在「徽章欄」才有效果，隨時可以換。
    /// 徽章欄一開始 1 格，四項技能等級加起來到 12、20、28 各多 1 格（最多 4 格）。
    /// 旗標：skx_&lt;id&gt; 經驗、bdg_&lt;id&gt;_&lt;n&gt;＝1 裝著第 n 枚徽章、bdg_seen 看過的徽章數。
    /// 舊存檔選過的專精（sk_&lt;id&gt;_5／10）第一次讀檔時自動換成徽章裝上。
    /// </summary>
    public static class Skills
    {
        public static readonly SkillDef[] All =
        {
            new SkillDef { Id = "farm", Name = "農耕", Gains = "翻土、澆水、播種、收成", PerLevel = "每級收成多 1 個的機率 +3%",
                Spec5Names = new[] { "豐收", "省力" }, Spec5Desc = new[] { "收成多 1 個的機率再 +25%", "翻土、澆水的體力消耗減半" },
                Spec10Names = new[] { "極品農夫", "種子行家" }, Spec10Desc = new[] { "收成是極品的機率 +15%", "種子價格 -30%" } },
            new SkillDef { Id = "explore", Name = "探勘", Gains = "挖到礦物、打倒或活捉生物", PerLevel = "每級氧氣 +3 秒",
                Spec5Names = new[] { "礦工", "深潛" }, Spec5Desc = new[] { "挖礦時 25% 機率多掉 1 個礦物", "氧氣再 +20 秒" },
                Spec10Names = new[] { "獵人", "潛航者" }, Spec10Desc = new[] { "電擊網範圍 +50%", "地底移動速度 +15%" } },
            new SkillDef { Id = "cook", Name = "料理", Gains = "晚上出餐", PerLevel = "每級菜價 +2%",
                Spec5Names = new[] { "大廚", "快手" }, Spec5Desc = new[] { "菜價再 +10%", "每晚菜單多 1 格" },
                Spec10Names = new[] { "名廚", "宴會主廚" }, Spec10Desc = new[] { "第一次上菜的話題獎金 ×2、星星 +1", "小費 +15%" } },
            new SkillDef { Id = "manage", Name = "經營", Gains = "蓋建築、晚上營收", PerLevel = "每級小費 +2%",
                Spec5Names = new[] { "招牌", "精打細算" }, Spec5Desc = new[] { "晚上客人多 10%", "蓋建築的資金 -15%" },
                Spec10Names = new[] { "名店", "投資家" }, Spec10Desc = new[] { "每晚打烊聲望額外 +3", "每週評鑑補助金 ×1.5" } },
        };

        /// <summary>升到每一級要的累計經驗（index = 等級）。</summary>
        public static readonly int[] XpAt = { 0, 0, 30, 80, 150, 250, 380, 540, 740, 980, 1260 };
        public const int MaxLevel = 10;

        public static SkillDef Get(string id) { return Array.Find(All, s => s.Id == id); }
        public static int Xp(string id) { return GameState.Flag("skx_" + id); }
        public static int Level(string id)
        {
            int xp = Xp(id), lv = 1;
            while (lv < MaxLevel && xp >= XpAt[lv + 1]) lv++;
            return lv;
        }
        // ---- 徽章：每項技能 4 枚＝原本的 Lv5 二選一（第 1、2 枚）＋ Lv10 二選一（第 3、4 枚）
        public static readonly int[] BadgeLevel = { 4, 6, 8, 10 };
        public static string BadgeName(SkillDef s, int n) { return n < 2 ? s.Spec5Names[n] : s.Spec10Names[n - 2]; }
        public static string BadgeDesc(SkillDef s, int n) { return n < 2 ? s.Spec5Desc[n] : s.Spec10Desc[n - 2]; }
        public static bool Unlocked(string id, int n) { return Level(id) >= BadgeLevel[n]; }
        public static bool Equipped(string id, int n) { return GameState.Flag("bdg_" + id + "_" + n) > 0; }
        public static int TotalLevel { get { int t = 0; foreach (var s in All) t += Level(s.Id); return t; } }
        public static int Slots { get { int t = TotalLevel; return 1 + (t >= 12 ? 1 : 0) + (t >= 20 ? 1 : 0) + (t >= 28 ? 1 : 0); } }
        public static int UsedSlots { get { int u = 0; foreach (var s in All) for (int n = 0; n < 4; n++) if (Equipped(s.Id, n)) u++; return u; } }
        public static int UnlockedCount { get { int u = 0; foreach (var s in All) for (int n = 0; n < 4; n++) if (Unlocked(s.Id, n)) u++; return u; } }

        public static bool Toggle(string id, int n)
        {
            if (!Unlocked(id, n)) return false;
            if (Equipped(id, n)) { GameState.Flags.Remove("bdg_" + id + "_" + n); return true; }
            if (UsedSlots >= Slots) return false;
            GameState.Flags["bdg_" + id + "_" + n] = 1;
            return true;
        }

        /// <summary>舊存檔：選過的專精換成徽章裝上（裝得下的話）。</summary>
        public static void Migrate()
        {
            if (GameState.Flag("bdg_migrated") > 0) return;
            GameState.Flags["bdg_migrated"] = 1;
            foreach (var s in All)
                foreach (var tier in new[] { 5, 10 })
                {
                    int pick = GameState.Flag("sk_" + s.Id + "_" + tier);
                    if (pick <= 0) continue;
                    int n = (tier == 5 ? 0 : 2) + pick - 1;
                    if (Unlocked(s.Id, n) && UsedSlots < Slots) GameState.Flags["bdg_" + s.Id + "_" + n] = 1;
                }
        }

        /// <summary>舊的介面：tier 5／10、choice 1／2 對應到第幾枚徽章，回傳有沒有裝著。</summary>
        public static bool Has(string id, int tier, int choice) { return Equipped(id, (tier == 5 ? 0 : 2) + choice - 1); }

        /// <summary>有新解鎖、還沒去看的徽章（沒有就回傳 null）。</summary>
        public static string PendingChoice()
        {
            return UnlockedCount > GameState.Flag("bdg_seen") ? "badge" : null;
        }

        public static void AddXp(string id, int n)
        {
            if (n <= 0) return;
            int before = Level(id);
            GameState.Flags["skx_" + id] = Xp(id) + n;
            int after = Level(id);
            if (after > before)
            {
                var s = Get(id);
                int nb = Array.IndexOf(BadgeLevel, after);
                Goals.JustDone = "技能升級：" + s.Name + " Lv." + after + (nb >= 0 ? "！解鎖徽章「" + BadgeName(s, nb) + "」，按 " + Ui.Key("K") + " 裝備" : "！");
                Sfx.Play("levelup", 0.8f, 1.1f);
            }
        }

        // ================================================================ 效果

        public static float ExtraHarvestChance { get { return 0.03f * Level("farm") + (Has("farm", 5, 1) ? 0.25f : 0f); } }
        public static float FarmEnergyMult { get { return Has("farm", 5, 2) ? 0.5f : 1f; } }
        public static float PrimeBonus { get { return Has("farm", 10, 1) ? 0.15f : 0f; } }
        public static float SeedMult { get { return Has("farm", 10, 2) ? 0.7f : 1f; } }

        public static float OxygenBonus { get { return 3f * Level("explore") + (Has("explore", 5, 2) ? 20f : 0f); } }
        public static float ExtraOreChance { get { return Has("explore", 5, 1) ? 0.25f : 0f; } }
        public static float NetMult { get { return Has("explore", 10, 1) ? 1.5f : 1f; } }
        public static float DiveSpeedMult { get { return Has("explore", 10, 2) ? 1.15f : 1f; } }

        public static float DishMult { get { return 1f + 0.02f * (Level("cook") - 1) + (Has("cook", 5, 1) ? 0.1f : 0f); } }
        public static int MenuBonus { get { return Has("cook", 5, 2) ? 1 : 0; } }
        public static bool StarChef { get { return Has("cook", 10, 1); } }

        public static float TipMult { get { return 1f + 0.02f * (Level("manage") - 1) + (Has("cook", 10, 2) ? 0.15f : 0f); } }
        public static float SpawnMult { get { return Has("manage", 5, 1) ? 0.9f : 1f; } }
        public static float BuildMult { get { return Has("manage", 5, 2) ? 0.85f : 1f; } }
        public static int NightRepBonus { get { return Has("manage", 10, 1) ? 3 : 0; } }
        public static float GrantMult { get { return Has("manage", 10, 2) ? 1.5f : 1f; } }

        public static bool PendingTip;
    }

    /// <summary>技能畫面（K 鍵或暫停選單）。到 5、10 級時在這裡選專精。</summary>
    public class SkillsPanel : MonoBehaviour
    {
        public static bool IsOpen;
        bool pausedHere;
        int openFrame;
        GameObject root;
        Canvas canvas;

        public static void Open(Transform parent, bool pause)
        {
            if (IsOpen) return;
            var go = new GameObject("Skills");
            go.transform.SetParent(parent, false);
            go.AddComponent<SkillsPanel>().pausedHere = pause;
        }

        void Start()
        {
            IsOpen = true;
            openFrame = Time.frameCount;
            ShopScreen.WorldOpen = true;
            if (pausedHere) { GameManager.Paused = true; Time.timeScale = 0f; }
            canvas = Ui.MakeCanvas(transform, 46);
            Build();
        }

        void Build()
        {
            if (root != null) Destroy(root);
            var shade = Ui.Image(canvas.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.92f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            root = shade.gameObject;
            ScrollRect scroll;
            var v = Ui.ScrollPanel(root.transform, 1000, 660, out scroll, 16, 8);
            var srt = (RectTransform)scroll.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0, 10);
            srt.sizeDelta = new Vector2(1000, 660);
            Ui.Header(v.transform, "技能與殖民地徽章", 30);
            GameState.Flags["bdg_seen"] = Skills.UnlockedCount;
            Ui.Label(v.transform, "徽章欄 " + Ui.Y(Skills.UsedSlots + "／" + Skills.Slots) +
                "　<size=15><color=#8a93a8>技能升到 Lv.4／6／8／10 解鎖徽章，裝上才有效果，隨時可以換搭配。四項技能等級加起來到 12、20、28 各多 1 格徽章欄（現在合計 Lv." + Skills.TotalLevel + "）。</color></size>", 20);
            foreach (var s in Skills.All)
            {
                var sk = s;
                int lv = Skills.Level(s.Id), xp = Skills.Xp(s.Id);
                string bar = lv >= Skills.MaxLevel ? "已滿級" : (xp - Skills.XpAt[lv]) + "/" + (Skills.XpAt[lv + 1] - Skills.XpAt[lv]);
                var card = Ui.Image(v.transform, "ui_btn");
                var cv = card.gameObject.AddComponent<VerticalLayoutGroup>();
                cv.padding = new RectOffset(12, 12, 8, 8);
                cv.childControlWidth = cv.childControlHeight = true;
                cv.childForceExpandWidth = true;
                cv.childForceExpandHeight = false;
                cv.spacing = 4;
                Ui.Label(card.transform, Ui.Y(s.Name + " Lv." + lv) + "　<size=16>經驗 " + bar + "　｜　" + s.PerLevel + "　｜　來源：" + s.Gains + "</size>", 20);
                var row = Ui.Row(card.transform, 8, true);
                for (int n = 0; n < 4; n++)
                {
                    int nn = n;
                    bool un = Skills.Unlocked(s.Id, n), eq = Skills.Equipped(s.Id, n);
                    string label = un
                        ? (eq ? "<color=#8cff7a>■ </color>" : "□ ") + Skills.BadgeName(s, n) + "\n<size=12>" + Skills.BadgeDesc(s, n) + "</size>"
                        : "<color=#6a7488>Lv." + Skills.BadgeLevel[n] + " 解鎖\n<size=12>" + Skills.BadgeName(s, n) + "：" + Skills.BadgeDesc(s, n) + "</size></color>";
                    var b = Ui.Button(row.transform, label, () =>
                    {
                        if (Skills.Toggle(sk.Id, nn)) Sfx.Play("goal", 0.7f, 1.2f);
                        else Sfx.Play("angry", 0.4f, 1.2f);
                        Build();
                    }, 15);
                    Ui.ButtonText(b).horizontalOverflow = HorizontalWrapMode.Wrap; // v0.81：說明太長會換行，不會被切掉
                    Ui.Size(b, -1, 80);
                    if (!un) Ui.SetInteractable(b, false);
                }
            }
            Ui.Label(v.transform, "<color=#8a93a8>" + Ui.Key("K") + " / " + Ui.Key("ESC") + " 關閉　點徽章裝上或卸下（徽章欄滿了要先卸下一個）</color>", 16, null, false, TextAnchor.MiddleCenter);
        }

        void Update()
        {
            if (Time.frameCount == openFrame) return;
            if (Keys.EscPressed || Keys.SkillsPressed)
            {
                Menus.ClosedFrame = Time.frameCount;
                Destroy(gameObject);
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
