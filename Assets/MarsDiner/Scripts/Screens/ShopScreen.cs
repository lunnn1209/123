using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// 殖民地補給站（兩欄）。v0.34 起不再是打烊後的獨立畫面，而是殖民地裡「補給站」建築的櫃台，
    /// 早上在開放世界走進去、對櫃台按 E 打開（InWorld = true），按 E／ESC 或下方按鈕離開。
    /// 左：裝備升級、礦物倉庫（出售礦物換錢）
    /// 右：殖民地建設（花錢＋礦物蓋建築，蓋好永久生效，也會出現在地表上）
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    // 靜態資料都是唯讀或在標題畫面手動重設，不需要 Unity 6.5+ 的自動清除
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class ShopScreen : MonoBehaviour
    {
        public Action NextDay;
        /// <summary>在殖民地的補給站建築裡打開（v0.34）：蓋在世界畫面上，下方按鈕變成「離開」。</summary>
        public bool InWorld;
        public int StartTab;
        /// <summary>補給站畫面開著（擋住暫停選單的 ESC）。</summary>
        public static bool WorldOpen;
        int openFrame;
        Canvas canvas;
        GameObject root;
        int tab, lastTab;
        ScrollRect leftScroll, rightScroll;
        float leftPos = 1f, rightPos = 1f;

        static readonly Color Dim = new Color(1, 1, 1, 0.7f);

        void Start()
        {
            canvas = Ui.MakeCanvas(transform, InWorld ? 35 : 10); // 蓋過任務框（30），在全圖（40）底下
            if (InWorld)
            {
                var shade = Ui.Image(canvas.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.82f));
                Ui.Stretch(shade.rectTransform);
                shade.raycastTarget = true;
                WorldOpen = true;
                tab = lastTab = StartTab;
            }
            else Ui.Backdrop(canvas.transform, GameState.Has("diner") || Colony.Legacy ? "canyon_bg" : "canyon_wild", 0.5f);
            openFrame = Time.frameCount;
            Build();
        }

        void OnDestroy() { if (InWorld) WorldOpen = false; }

        void Leave()
        {
            Menus.ClosedFrame = Time.frameCount;
            if (NextDay != null) NextDay();
        }

        // ---------------------------------------------------------- 購買回饋：畫面中間跳一行字
        Text toast;
        float toastT;

        void Toast(string msg)
        {
            if (toast == null)
            {
                var t = Ui.Panel(canvas.transform, 0, "ui_header", 14, 0);
                Ui.Place((RectTransform)t.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(100, 50));
                toast = Ui.Label(t.transform, "", 26, Ui.Yellow, false);
                t.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            }
            toast.text = msg;
            toast.transform.parent.SetAsLastSibling();
            toastT = 1.6f;
        }

        void Update()
        {
            if (InWorld && Time.frameCount != openFrame && !GameManager.Blocked && (Keys.EscPressed || Keys.UsePressed)) { Leave(); return; }
            if (toast == null) return;
            toastT -= Time.unscaledDeltaTime;
            var g = toast.transform.parent.GetComponent<CanvasGroup>();
            g.alpha = Mathf.Clamp01(toastT / 0.4f);
            var rt = (RectTransform)toast.transform.parent;
            rt.anchoredPosition = new Vector2(0, 40 + (1.6f - Mathf.Max(0, toastT)) * 30f);
        }

        void Build()
        {
            // 重建畫面時保留捲動位置（買東西不會跳回最上面）
            if (leftScroll != null) leftPos = leftScroll.verticalNormalizedPosition;
            if (rightScroll != null) rightPos = tab == lastTab ? rightScroll.verticalNormalizedPosition : 1f;
            lastTab = tab;
            if (root != null) Destroy(root);
            var rt = Ui.Rect(canvas.transform, "shop");
            Ui.Stretch(rt);
            root = rt.gameObject;

            // ---------------------------------------------------------- 左欄
            var left = Ui.ScrollPanel(rt, 560, 600, out leftScroll, 16, 8);
            Column((RectTransform)leftScroll.transform, true, 560, 12);
            // v0.36：補給站還沒蓋好前，只有著陸艙的臨時終端（賣礦、買火把）
            bool depot = GameState.Has("supply") || Colony.Legacy;
            bool diner = GameState.Has("diner") || Colony.Legacy;
            if (!diner && tab != 0) tab = lastTab = 0;
            Ui.Header(left.transform, depot ? "殖民地補給站" : "著陸艙終端（臨時）", 30);
            Ui.Label(left.transform, "資金 " + Ui.Y("$" + GameState.Money) + "　　評價 " + Ui.Y(GameState.StarText), 24);
            Ui.Label(left.transform, "冷藏庫：" + GameState.ItemsText(GameState.Storage), 18, Dim);

            if (!depot)
                Ui.Label(left.transform, "<size=12>蓋好「補給站」之後才能升級裝備、買返回信標。</size>", 18, GameState.Hex("#ffb070"));
            else Ui.Label(left.transform, Ui.C("■ 裝備升級"), 18);
            if (depot) foreach (var u in GameState.Upgrades)
            {
                var id = u.Id;
                int lv = GameState.Lv(id);
                var row = Ui.Row(left.transform, 10);
                Ui.Size(Ui.Image(row.transform, "upg_" + id, null, false), 44, 44);
                string stat = "Lv" + (lv + 1) + "：" + u.Stat[lv];
                if (lv < GameState.MaxLevel) stat += " → Lv" + (lv + 2) + "：" + Ui.Y(u.Stat[lv + 1]);
                string info = u.Name + "　" + stat + "\n<size=12>" + u.Desc + "</size>";
                if (lv < GameState.MaxLevel) info += "\n<size=12>" + NeedText(GameState.UpgradeCost(id), GameState.UpgradeNeeds(id)) + "</size>";
                var l = Ui.Label(row.transform, info, 18);
                Ui.Size(l, -1, -1, 1);
                Button b;
                if (lv >= GameState.MaxLevel)
                {
                    b = Ui.Button(row.transform, "已滿級", null, 18);
                    Ui.SetInteractable(b, false);
                }
                else
                {
                    b = Ui.Button(row.transform, "升級", () => BuyUpgrade(id), 18);
                    Ui.SetInteractable(b, GameState.CanUpgrade(id));
                }
                Ui.Size(b, 110, 40);
            }

            // 返回信標（消耗品）
            if (depot)
            {
                var row = Ui.Row(left.transform, 8);
                var l = Ui.Label(row.transform, "返回信標　" + Ui.Y("$" + GameState.BeaconPrice) + "　持有 " + Ui.Y(GameState.Beacons + "") +
                                 "\n<size=12>地底按 R 直接傳回氣閘，背包的東西不會掉</size>", 18);
                Ui.Size(l, -1, -1, 1);
                foreach (var n in new[] { 1, 5 })
                {
                    int k = n;
                    var b = Ui.Button(row.transform, "買 " + k, () =>
                    {
                        if (GameState.Money < GameState.BeaconPrice * k) return;
                        GameState.Money -= GameState.BeaconPrice * k;
                        GameState.Beacons += k;
                        Build();
                        Toast("買了返回信標 ×" + k);
                    }, 16);
                    Ui.SetInteractable(b, GameState.Money >= GameState.BeaconPrice * k);
                    Ui.Size(b, 70, 36);
                }
            }

            // 火把（消耗品，v0.33）
            {
                var row = Ui.Row(left.transform, 8);
                var l = Ui.Label(row.transform, "火把 10 支　" + Ui.Y("$" + GameState.TorchPrice) + "　持有 " + Ui.Y(GameState.Torches + "") +
                                 "\n<size=12>地底很暗：滑鼠右鍵插火把照亮周圍，再按一次收回</size>", 18);
                Ui.Size(l, -1, -1, 1);
                foreach (var n in new[] { 1, 5 })
                {
                    int k = n;
                    var b = Ui.Button(row.transform, k == 1 ? "買 10" : "買 50", () =>
                    {
                        if (GameState.Money < GameState.TorchPrice * k) return;
                        GameState.Money -= GameState.TorchPrice * k;
                        GameState.Torches += 10 * k;
                        Build();
                        Toast("買了火把 ×" + (10 * k));
                    }, 16);
                    Ui.SetInteractable(b, GameState.Money >= GameState.TorchPrice * k);
                    Ui.Size(b, 70, 36);
                }
            }

            // 中繼信標（v0.61）：在地底架設，之後可以直接傳送過去
            if (depot)
            {
                var row = Ui.Row(left.transform, 8);
                var l = Ui.Label(row.transform, "中繼信標　" + Ui.Y("$" + Elevator.Price) + "＋鐵礦 3、銅礦 2　持有 " + Ui.Y(Elevator.Items + "") + "　已架 " + Elevator.Count + "/" + Elevator.Max +
                                 "\n<size=12>地底按 T 架在腳下（10 公尺以下），之後在氣閘按 T 就能直接傳送過去</size>", 18);
                Ui.Size(l, -1, -1, 1);
                var b = Ui.Button(row.transform, "買 1", () =>
                {
                    if (!Elevator.CanBuy) return;
                    Elevator.Buy();
                    Build();
                    Toast("買了中繼信標 ×1");
                }, 16);
                Ui.SetInteractable(b, Elevator.CanBuy && Elevator.Items + Elevator.Count < Elevator.Max);
                Ui.Size(b, 70, 36);
            }

            // 電擊網（消耗品，v0.37）
            if (depot)
            {
                var row = Ui.Row(left.transform, 8);
                var l = Ui.Label(row.transform, "電擊網 5 張　" + Ui.Y("$" + Kitchen.NetPrice) + "　持有 " + Ui.Y(Kitchen.Nets + "") +
                                 "\n<size=12>地底按 Q 丟網，活捉甲殼蟲＝2 塊極品甲殼肉（料理售價 ×1.5）</size>", 18);
                Ui.Size(l, -1, -1, 1);
                foreach (var n in new[] { 1, 4 })
                {
                    int k = n;
                    var b = Ui.Button(row.transform, "買 " + (5 * k), () =>
                    {
                        if (GameState.Money < Kitchen.NetPrice * k) return;
                        GameState.Money -= Kitchen.NetPrice * k;
                        Kitchen.Nets += 5 * k;
                        Build();
                        Toast("買了電擊網 ×" + (5 * k));
                    }, 16);
                    Ui.SetInteractable(b, GameState.Money >= Kitchen.NetPrice * k);
                    Ui.Size(b, 70, 36);
                }
            }

            Ui.Label(left.transform, Ui.C("■ 礦物倉庫") + "<size=12>　蓋建築要用，用不到的可以賣" + (GameState.Has("refinery") ? "（精煉廠：售價 ×1.5）" : "") + "</size>", 18);
            foreach (var mid in GameState.MineralIds)
            {
                var id = mid;
                var item = GameState.Item(id);
                int have = GameState.Minerals[id];
                var row = Ui.Row(left.transform, 8);
                Ui.Size(Ui.Image(row.transform, item.Icon, null, false), 34, 32);
                var l = Ui.Label(row.transform, item.Name + " ×" + Ui.Y(have + "") + "<size=12>　$" + GameState.SellPrice(id) + "/個</size>", 18, null, false);
                Ui.Size(l, -1, -1, 1);
                var s1 = Ui.Button(row.transform, "賣 1", () => Sell(id, 1), 18);
                Ui.Size(s1, 80, 32);
                Ui.SetInteractable(s1, have > 0);
                var sa = Ui.Button(row.transform, "全賣", () => Sell(id, GameState.Minerals[id]), 18);
                Ui.Size(sa, 80, 32);
                Ui.SetInteractable(sa, have > 0);
            }

            // ---------------------------------------------------------- 右欄（分頁：殖民地建設／餐館經營）
            // 分頁按鈕固定在右欄上方，內容可以捲動
            var tabs = Ui.Row(rt, 8, true);
            Ui.Place((RectTransform)tabs.transform, new Vector2(0.5f, 1), new Vector2(0, 1), new Vector2(6, -12), new Vector2(620, 40));
            var right = Ui.ScrollPanel(rt, 620, 552, out rightScroll, 16, 8);
            Column((RectTransform)rightScroll.transform, false, 620, 60);
            var t0 = Ui.Button(tabs.transform, "殖民地建設 " + GameState.Built.Count + "/" + GameState.Buildings.Length, () => { tab = 0; Build(); }, 18);
            var t1 = Ui.Button(tabs.transform, "餐館經營 " + GameState.StarText, () => { tab = 1; Build(); }, 18);
            var t2 = Ui.Button(tabs.transform, "料理研發", () => { tab = 2; Build(); }, 18);
            Ui.SetInteractable(tab == 0 ? t0 : tab == 1 ? t1 : t2, false);
            if (!diner) { Ui.SetInteractable(t1, false); Ui.SetInteractable(t2, false); }
            if (tab == 1) { BuildDiner(right.transform); }
            else if (tab == 2) { BuildResearch(right.transform); }
            else
            {
                int later = 0;
                foreach (var bd in GameState.Buildings)
                {
                    var id = bd.Id;
                    // v0.36：之後章節才能蓋的先不列出來
                    if (!GameState.Has(id) && bd.Chapter > Story.Chapter && !Colony.Legacy) { later++; continue; }
                    bool built = GameState.Has(id);
                    var card = Ui.Image(right.transform, built ? "ui_header" : "ui_btn");
                    var cv = card.gameObject.AddComponent<VerticalLayoutGroup>();
                    cv.padding = new RectOffset(10, 10, 6, 6);
                    cv.childControlWidth = cv.childControlHeight = true;
                    cv.childForceExpandWidth = true;
                    cv.childForceExpandHeight = false;
                    var row = Ui.Row(card.transform, 10);
                    var info = Ui.Rect(row.transform, "info");
                    var iv = info.gameObject.AddComponent<VerticalLayoutGroup>();
                    iv.childControlWidth = iv.childControlHeight = true;
                    iv.childForceExpandWidth = true;
                    iv.childForceExpandHeight = false;
                    iv.spacing = 2;
                    Ui.Size(info, -1, -1, 1);
                    Ui.Label(info, (built ? Ui.C("■ ") : "") + bd.Name + "<size=12>　" + bd.Desc + "</size>", 18);
                    if (!built) Ui.Label(info, CostText(bd) + (!string.IsNullOrEmpty(bd.Requires) && !GameState.Has(bd.Requires) ? "　<color=#ff8a7a>要先蓋好" + GameState.Building(bd.Requires).Name + "</color>" : ""), 12);
                    Button b;
                    if (built)
                    {
                        b = Ui.Button(row.transform, "已建成", null, 18);
                        Ui.SetInteractable(b, false);
                    }
                    else
                    {
                        b = Ui.Button(row.transform, "建造", () => BuildIt(id), 18);
                        Ui.SetInteractable(b, GameState.CanBuild(id));
                    }
                    Ui.Size(b, 110, 44);
                }
                if (GameState.GoalReached)
                    Ui.Label(right.transform, "所有建築完成，赤岩殖民地蓋好了！", 18, GameState.Hex("#8cff7a"));
                else
                    Ui.Label(right.transform, "<size=12>蓋好的建築會出現在殖民地的鷹架建地上（地底生態艙在西邊荒地；機器人和無人機每天早上自動工作）。" + (later > 0 ? "還有 " + later + " 棟會在之後的章節解鎖。" : "") + "</size>", 18, Dim);
            }

            // ---------------------------------------------------------- 出發
            var go = Ui.Button(rt, InWorld ? ((depot ? "離開補給站 " : "離開 ") + Ui.Key("E")) : "出發：第 " + (GameState.Day + 1) + " 個火星日", Leave, 24);
            Ui.Place((RectTransform)go.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(420, 50));

            Canvas.ForceUpdateCanvases();
            leftScroll.verticalNormalizedPosition = leftPos;
            rightScroll.verticalNormalizedPosition = rightPos;
        }

        /// <summary>餐館經營分頁：評價、員工、裝潢。</summary>
        void BuildDiner(Transform p)
        {
            int next = GameState.NextStarAt;
            Ui.Label(p, "評價 " + Ui.Y(GameState.StarText) + "　聲望 " + GameState.Reputation + (next > 0 ? "／" + GameState.NextStarName + " " + next : "（最高）") +
                "\n<size=12>星越多：客人來得越快、菜價與小費越高；3 星起會有特殊客人。滿 5 星之後變「名店」，每升一級菜價 +2%。</size>", 18);

            Ui.Label(p, Ui.C("■ 員工") + "<size=12>　每晚打烊時付薪水，可以隨時解僱</size>", 18);
            foreach (var st in GameState.Staff)
            {
                var id = st.Id;
                bool hired = GameState.Hired(id);
                var row = Ui.Row(p, 10);
                var l = Ui.Label(row.transform, (hired ? Ui.C("■ ") : "") + st.Name + "　" + Ui.Y("$" + st.Wage + "／晚") + "\n<size=12>" + st.Desc + "</size>", 18);
                Ui.Size(l, -1, -1, 1);
                var b = Ui.Button(row.transform, hired ? "解僱" : "雇用", () => { GameState.Flags["staff_" + id] = hired ? 0 : 1; Build(); Toast(hired ? "已解僱" + st.Name : "雇用了" + st.Name + "！"); }, 18, hired);
                Ui.Size(b, 90, 40);
                // 員工進修（一次性）
                var tb = Ui.Button(row.transform, GameState.Trained(id) ? "已進修" : "進修 $" + GameState.TrainCost[id], () => { if (GameState.Train(id)) { Build(); Toast("進修完成！" + st.Name); } }, 14);
                Ui.SetInteractable(tb, hired && !GameState.Trained(id) && GameState.Money >= GameState.TrainCost[id]);
                Ui.Size(tb, 110, 40);
            }
            Ui.Label(p, "<size=12>進修：服務生 " + GameState.TrainDesc["waiter"] + "；廚助 " + GameState.TrainDesc["cook"] + "；採集員 " + GameState.TrainDesc["gatherer"] + "</size>", 18, Dim);

            Ui.Label(p, Ui.C("■ 裝潢") + "<size=12>　買了永久生效，晚上餐館裡看得到</size>", 18);
            foreach (var d in GameState.Decor)
            {
                var id = d.Id;
                bool own = GameState.OwnsDecor(id);
                var row = Ui.Row(p, 10);
                string info = (own ? Ui.C("■ ") : "") + d.Name + "<size=12>　" + d.Desc + "</size>";
                if (!own) info += "\n<size=12>" + NeedText(d.Cost, d.Needs) + "</size>";
                var l = Ui.Label(row.transform, info, 18);
                Ui.Size(l, -1, -1, 1);
                Button b;
                if (own) { b = Ui.Button(row.transform, "已擁有", null, 18); Ui.SetInteractable(b, false); }
                else { b = Ui.Button(row.transform, "購買", () => { if (GameState.BuyDecor(id)) { Build(); Toast("買好了！" + d.Name + "（今晚就看得到）"); } }, 18); Ui.SetInteractable(b, GameState.CanBuyDecor(id)); }
                Ui.Size(b, 110, 40);
            }
        }

        /// <summary>左右欄：上緣固定、下緣停在「出發」按鈕上方，任何螢幕比例都不會被擋住。</summary>
        static void Column(RectTransform rt, bool left, float width, float top)
        {
            rt.anchorMin = new Vector2(0.5f, 0);
            rt.anchorMax = new Vector2(0.5f, 1);
            rt.pivot = new Vector2(left ? 1 : 0, 1);
            float x0 = left ? -6 - width : 6;
            rt.offsetMin = new Vector2(x0, 68);
            rt.offsetMax = new Vector2(x0 + width, -top);
        }

        /// <summary>料理研發分頁：花錢讓菜每級售價 +20%（最多 Lv4）。</summary>
        void BuildResearch(Transform p)
        {
            Ui.Label(p, "研發讓菜的售價每級 +15%（最高 Lv10），小費也跟著漲。只能研發已解鎖的菜。", 18);
            foreach (var r in GameState.Recipes.Where(x => x.Id != "mash" && x.Unlocked))
            {
                var id = r.Id;
                int lv = GameState.DishLevel(id);
                var row = Ui.Row(p, 8);
                Ui.Size(Ui.Image(row.transform, r.Icon, null, false), 40, 38);
                string info = r.Name + "　Lv" + (lv + 1) + "　" + Ui.Y("$" + GameState.DishPrice(r));
                if (lv < GameState.MaxDishLevel) info += " → $" + GameState.DishPriceAt(r, lv + 1);
                var l = Ui.Label(row.transform, info, 16);
                Ui.Size(l, -1, -1, 1);
                Button b;
                if (lv >= GameState.MaxDishLevel) { b = Ui.Button(row.transform, "已滿級", null, 16); Ui.SetInteractable(b, false); }
                else
                {
                    int c = GameState.ResearchCost(r);
                    b = Ui.Button(row.transform, "研發 $" + c, () => { if (GameState.Research(id)) { Build(); Toast("研發成功！" + r.Name + " Lv" + (GameState.DishLevel(id) + 1)); } }, 16);
                    Ui.SetInteractable(b, GameState.Money >= c);
                }
                Ui.Size(b, 130, 30);
            }
            int locked = GameState.Recipes.Count(x => !x.Unlocked);
            if (locked > 0) Ui.Label(p, "<size=12>還有 " + locked + " 道菜沒解鎖。</size>", 18, Dim);
        }

        /// <summary>費用一行：夠的綠色、不夠的紅色。</summary>
        static string CostText(BuildingDef b)
        {
            return NeedText(GameState.BuildPrice(b), b.Needs);
        }

        static string NeedText(int cost, System.Collections.Generic.Dictionary<string, int> needs)
        {
            var parts = new System.Collections.Generic.List<string>();
            parts.Add(Col(GameState.Money >= cost, "$" + cost));
            foreach (var kv in needs)
                parts.Add(Col(GameState.Minerals[kv.Key] >= kv.Value, GameState.ItemName(kv.Key) + " " + GameState.Minerals[kv.Key] + "/" + kv.Value));
            return "需要：" + string.Join("　", parts.ToArray());
        }

        static string Col(bool ok, string s)
        {
            return "<color=" + (ok ? "#8cff7a" : "#ff7a6a") + ">" + s + "</color>";
        }

        void BuyUpgrade(string id)
        {
            if (GameState.DoUpgrade(id))
            {
                Build();
                Toast("升級完成！" + GameState.Upgrade(id).Name + " Lv" + (GameState.Lv(id) + 1));
            }
        }

        void Sell(string id, int n)
        {
            n = Mathf.Min(n, GameState.Minerals[id]);
            if (n <= 0) return;
            GameState.Minerals[id] -= n;
            GameState.Money += n * GameState.SellPrice(id);
            Build();
            Toast("賣出 " + GameState.ItemName(id) + " ×" + n + "　+$" + n * GameState.SellPrice(id));
        }

        void BuildIt(string id)
        {
            if (GameState.Build(id))
            {
                Build();
                Story.Tick(); // 蓋好建築可能完成任務（明天早上去找委託人回報）
                Toast("建造完成！" + GameState.Buildings.First(b => b.Id == id).Name);
                if (InWorld) { WorldPhase.JustBuilt = id; Leave(); } // v0.81：直接看落成
            }
        }
    }
}
