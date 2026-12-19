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
    /// 技能等級＋專精（v0.45，P2）：農耕、探勘、料理、經營四項，各 Lv1～10。
    /// 每級有小加成；升到 5 級和 10 級時，兩個專精二選一（按 K 打開技能畫面選）。
    /// 旗標：skx_&lt;id&gt; 經驗、sk_&lt;id&gt;_5／sk_&lt;id&gt;_10 選了哪個專精（1 或 2）。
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
        public static int Spec(string id, int tier) { return GameState.Flag("sk_" + id + "_" + tier); }
        public static bool Has(string id, int tier, int choice) { return Spec(id, tier) == choice; }

        /// <summary>還沒選的專精（沒有就回傳 null）。</summary>
        public static string PendingChoice()
        {
            foreach (var s in All)
            {
                int lv = Level(s.Id);
                if (lv >= 5 && Spec(s.Id, 5) == 0) return s.Id;
                if (lv >= 10 && Spec(s.Id, 10) == 0) return s.Id;
            }
            return null;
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
                Goals.JustDone = "技能升級：" + s.Name + " Lv." + after + (after == 5 || after == 10 ? "！按 " + Ui.Key("K") + " 選專精" : "！");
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
            Ui.Header(v.transform, "技能", 30);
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
                foreach (var tier in new[] { 5, 10 })
                {
                    int t = tier;
                    var names = tier == 5 ? s.Spec5Names : s.Spec10Names;
                    var descs = tier == 5 ? s.Spec5Desc : s.Spec10Desc;
                    int pick = Skills.Spec(s.Id, tier);
                    if (pick > 0)
                    {
                        Ui.Label(card.transform, "<size=16>Lv." + tier + " 專精：" + Ui.C(names[pick - 1]) + "（" + descs[pick - 1] + "）</size>", 16);
                        continue;
                    }
                    if (lv < tier)
                    {
                        Ui.Label(card.transform, "<size=16><color=#8a93a8>Lv." + tier + " 專精二選一：" + names[0] + "（" + descs[0] + "）或 " + names[1] + "（" + descs[1] + "）</color></size>", 16);
                        continue;
                    }
                    var row = Ui.Row(card.transform, 10);
                    Ui.Label(row.transform, "<color=#ffd24a>選 Lv." + tier + " 專精：</color>", 18);
                    for (int c = 1; c <= 2; c++)
                    {
                        int ch = c;
                        var b = Ui.Button(row.transform, names[c - 1] + "：" + descs[c - 1], () =>
                        {
                            GameState.Flags["sk_" + sk.Id + "_" + t] = ch;
                            Sfx.Play("goal");
                            Build();
                        }, 16);
                        Ui.Size(b, 380, 40);
                    }
                }
            }
            Ui.Label(v.transform, "<color=#8a93a8>" + Ui.Key("K") + " / " + Ui.Key("ESC") + " 關閉　專精選了就不能改</color>", 16, null, false, TextAnchor.MiddleCenter);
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
