using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.69 晚上的新花樣：
    /// - 停電（第 1 章「燭光之夜」、隨機事件「發電機跳電」）：餐館變暗、桌上點蠟燭；手搖發電機隔一陣子就熄火，
    ///   熄火時爐子停下來，連按 E 或點中間的按鈕 6 下搖起來。
    /// - 寒夜熱湯（v0.74 第 2 章）：大暖爐隔一陣子熄火，玩法跟手搖發電機一樣，畫面會結霜。
    /// - 觀光團：尖峰時段 5 個人一起到、點同一道菜，全部服務到有紅包。
    /// - 今晚端出幾種菜（第 1 章「第一份菜單」、衛生稽查）。
    /// </summary>
    public partial class NightPhase
    {
        /// <summary>上一晚端出幾種不同的菜、觀光團有沒有全部服務到（打烊結算用）。</summary>
        public static int LastKinds, LastSweet;
        int sweet; // v0.73 今晚端出幾份甜的菜
        public static bool LastTourOk;
        /// <summary>v0.77：換班日接駁艇都排滿了，觀光團改天再來。</summary>
        public static bool LastTourMoved;
        readonly HashSet<string> kinds = new HashSet<string>();

        // ---------------------------------------------------------------- 停電
        const int CrankNeed = 6;
        bool candle, cold, powerOut;
        float powerT, crankShake;
        int cranks;
        Image dark, crankFill;
        GameObject crankPanel;
        Text crankText;
        readonly List<Light> flames = new List<Light>();

        void SetupEvents()
        {
            SetupDuel(); // v0.70
            SetupVictor(); // v0.71
            SetupGuest();
            SetupShift(); // v0.75
            var q = Story.NightQuest();
            cold = q != null && q.NightRule == "cold"; // v0.74
            candle = !cold && (DailyEvents.Is("night_blackout") || (q != null && q.NightRule == "candle"));
            if (cold) { SetupCold(); return; }
            if (!candle) return;
            powerT = 16f;
            // 原本的燈全部調暗，桌上點蠟燭
            foreach (var l in world.GetComponentsInChildren<Light>()) l.intensity *= 0.18f;
            GameManager.I.Sun.intensity = 0.05f;
            GameManager.I.SetAmbient(GameState.Hex("#1c1a2a"));
            foreach (var tx in TABLE_X)
            {
                Art.Cylinder(world, new Vector3(tx, 1.12f, TABLE_Z + 0.35f), new Vector3(0.12f, 0.13f, 0.12f), Art.Solid(GameState.Hex("#f4ead8"), 0.3f), "candle");
                Art.Box(world, new Vector3(tx, 1.32f, TABLE_Z + 0.35f), new Vector3(0.07f, 0.13f, 0.07f), Art.Glow(null, GameState.Hex("#ffb04a"), 3.4f, false), "flame");
                flames.Add(Art.PointLight(world, new Vector3(tx, 1.9f, TABLE_Z - 0.4f), GameState.Hex("#ffb060"), 5.5f, 2.4f, false));
            }
            dark = Ui.Image(canvas.transform, "ui_white", new Color(0.01f, 0.02f, 0.06f, 0.25f));
            Ui.Stretch(dark.rectTransform);
            dark.raycastTarget = false;
            dark.transform.SetSiblingIndex(0);
            MakeCrank();
        }

        /// <summary>畫面中間「連按 E」的按鈕（發電機、大暖爐共用）。</summary>
        void MakeCrank()
        {
            var b = Ui.Button(canvas.transform, "", Crank, 24, true);
            Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(460, 92));
            crankText = Ui.ButtonText(b);
            var bar = Ui.Bar(b.transform, Ui.Yellow, out crankFill);
            Ui.Place(bar.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(420, 14));
            crankPanel = b.gameObject;
            crankPanel.SetActive(false);
        }

        void Crank()
        {
            if (!powerOut) return;
            cranks++;
            crankShake = 1f;
            Sfx.Play("click", 0.9f, 0.6f + cranks * 0.08f);
            if (cranks < CrankNeed) return;
            powerOut = false;
            powerT = UnityEngine.Random.Range(17f, 26f);
            crankPanel.SetActive(false);
            Sfx.Play("goal", 0.7f);
            Float(new Vector3(0, 3.4f, 3f), cold ? "暖爐又燒起來了！" : "發電機又轉起來了！", Ui.Yellow);
        }

        void UpdateEvents(float dt)
        {
            UpdateTour(dt);
            UpdateDuel(dt);
            UpdateVictor(dt); // v0.71
            UpdateGuest(dt);
            if (!candle && !cold) return;
            for (int i = 0; i < flames.Count && candle; i++) if (flames[i] != null) flames[i].intensity = 2.2f + Mathf.Sin(tAnim * 9f + i * 2f) * 0.2f + Mathf.Sin(tAnim * 23f + i) * 0.12f;
            if (cold) UpdateCold(dt);
            else dark.color = new Color(0.01f, 0.02f, 0.06f, Mathf.MoveTowards(dark.color.a, powerOut ? 0.62f : 0.25f, dt * 2.5f));
            if (!powerOut)
            {
                powerT -= dt;
                if (powerT > 0 || timeLeft < 8f) return;
                powerOut = true;
                cranks = 0;
                crankPanel.SetActive(true);
                Sfx.Play("angry", 0.8f, 0.6f);
                return;
            }
            crankShake = Mathf.Max(0, crankShake - dt * 6f);
            crankPanel.transform.localScale = Vector3.one * (1f + 0.05f * crankShake);
            crankFill.fillAmount = cranks / (float)CrankNeed;
            crankText.text = (cold ? "暖爐熄火了！連按 " : "發電機熄火了！連按 ") + Ui.Key("E") + " 或點這裡";
            if (Keys.UsePressed || Keys.ActionPressed) Crank();
        }

        // ---------------------------------------------------------------- 觀光團
        int tourTotal, tourLeft, tourServed;
        string tourDish;
        float tourT;

        void StartTour()
        {
            if (!DailyEvents.Is("tour_group") || tourTotal > 0) return;
            // 點今晚剩最多的那道菜，才不會有人沒東西吃
            tourDish = stock.OrderByDescending(kv => kv.Value + counter.Count(x => x == kv.Key) - Pending(kv.Key)).First().Key;
            int have = stock[tourDish] + counter.Count(x => x == tourDish) - Pending(tourDish);
            tourTotal = tourLeft = Mathf.Clamp(have, 0, 5);
            if (tourTotal > 0) Float(new Vector3(DOOR_X - 3f, 3.2f, WALK_Z), "觀光團到了！" + tourTotal + " 個人都要" + GameState.Recipe(tourDish).Name, Ui.Cyan);
        }

        void UpdateTour(float dt)
        {
            if (tourLeft <= 0) return;
            tourT -= dt;
            if (tourT > 0) return;
            tourT = 0.7f;
            var free = Enumerable.Range(0, seatX.Count).Where(i => !seatTaken[i]).ToList();
            if (free.Count == 0) return; // 沒位子就在門口等
            if (stock[tourDish] + counter.Count(x => x == tourDish) - Pending(tourDish) <= 0) { tourTotal -= tourLeft; tourLeft = 0; return; }
            tourLeft--;
            var c = AddCustomer(free[UnityEngine.Random.Range(0, free.Count)], SURVEY, tourDish, false);
            c.Tour = true;
        }

        void TourServed(Customer c)
        {
            tourServed++;
            if (tourServed < tourTotal || tourLeft > 0) { Float(c.Pos + Vector3.up * 3.1f, "觀光團 " + tourServed + "／" + tourTotal, Ui.Cyan); return; }
            int gift = Mathf.Max(EventActions.Scale(60), GameState.DishPrice(GameState.Recipe(tourDish)) * tourTotal);
            GameState.Money += gift;
            GameState.Reputation += 6;
            income += gift;
            tips += gift;
            Sfx.Play("levelup", 0.8f);
            Float(new Vector3(0, 4.2f, 3f), "觀光團全部吃到了！紅包 $" + gift + "，聲望 +6", Ui.Yellow);
        }

        /// <summary>今晚到目前為止的成績（營收／出餐數／菜色數），讓任務框營業中就看得到進度。</summary>
        int LiveResult()
        {
            if (Story.AllDone || Story.State != 1) return 0;
            var q = Story.Current;
            if (q.Key == "menu_kinds") return kinds.Count;
            if (q.Key == "best_night") return income;
            q = Story.NightQuest();
            return q == null || q.Goal != Goal.MaxStat || q.NightRule == "vip" ? 0 : Story.NightScore(q, income, served, lost, sweet);
        }

        /// <summary>上方資訊列多顯示的今晚目標。</summary>
        string EventInfo()
        {
            var q = Story.NightQuest();
            if (duel) return ""; // 計分板已經有了
            if (q != null && q.NightRule == "calm") return "｜出餐 " + Ui.C(served + "／" + q.Target) + (lost > Story.CalmMiss ? "　<color=#ff8a7a>有人生氣走掉了</color>" : lost > 0 ? "　<color=#ffd24a>不能再讓人生氣了</color>" : "　沒有人生氣"); // v0.73
            if (q != null && q.NightRule == "sweet") return "｜甜的菜 " + Ui.C(sweet + "／" + q.Target);
            if (shift) return "｜出餐 " + Ui.C(served + "／" + q.Target) + ShiftInfo(); // v0.75
            if (q != null && q.NightServed) return "｜出餐 " + Ui.C(served + "／" + q.Target);
            if (!Story.AllDone && Story.State == 1 && Story.Current.Key == "menu_kinds") return "｜菜色 " + Ui.C(kinds.Count + "／" + Story.Current.Target + " 種");
            if (DailyEvents.Is("inspection")) return "｜稽查：菜色 " + Ui.C(kinds.Count + "／5 種");
            if (DailyEvents.Is("zero_miss")) return lost > 0 ? "｜<color=#8a93a8>零失誤挑戰失敗</color>" : "｜零失誤 " + Ui.C(served + "／8");
            if (tourTotal > 0) return "｜觀光團 " + Ui.C(tourServed + "／" + tourTotal);
            return "";
        }
    }
}
