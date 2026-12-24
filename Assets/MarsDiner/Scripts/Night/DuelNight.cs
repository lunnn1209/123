using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.70 料理對決之夜（第 6、8 章）：上方多一塊計分板，Nova Dine 的營收會跟著時間一直往上跳，
    /// 維克多中途會出招；連續服務 6 位客人不讓人生氣，就可以按 Q 使出「拿手菜」（12 秒內菜價 ×1.5）。
    /// 贏的條件跟以前一樣：打烊時營收達到任務目標（對手最後剛好差一點）。
    /// </summary>
    public partial class NightPhase
    {
        const int CHEER_NEED = 6;
        const float CHEER_TIME = 12f;
        /// <summary>打烊結算多寫的一行（沒有對決就是 null）。</summary>
        public static string LastDuel;

        bool duel;
        int duelGoal, combo, moveAt;
        float rival, rivalPush, cheerT;
        Image myFill, rivalFill;
        Text myLabel, rivalLabel, cheerText;
        Button cheerBtn;

        float CheerMult { get { return duel && cheerT > 0 ? 1.5f : 1f; } }

        static readonly float[] MOVE_TIME = { 0.22f, 0.46f, 0.70f };
        static readonly string[][] MOVES =
        {
            new[] { "維克多端出了金箔龍蝦塔！", "Nova Dine 打出半價廣告！", "維克多請來了樂團現場演奏！" },
            new[] { "維克多親自下廚：流心星球蛋糕！", "Nova Dine 送每桌一瓶氣泡水！", "維克多把整隻軌道鮭魚搬上桌！" },
        };

        void SetupDuel()
        {
            LastDuel = null;
            var q = Story.NightQuest();
            duel = q != null && (q.Key == "duel1" || q.Key == "duel2");
            if (!duel) return;
            duelGoal = q.Target;
            var p = Ui.Image(canvas.transform, "ui_header");
            Ui.Place(p.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -68), new Vector2(620, 84));
            myFill = Row(p.transform, 0, "火星餐館", Ui.Cyan, out myLabel);
            rivalFill = Row(p.transform, 1, "Nova Dine", GameState.Hex("#ff7a5a"), out rivalLabel);
            cheerBtn = Ui.Button(canvas.transform, "", Cheer, 18, true);
            Ui.Place((RectTransform)cheerBtn.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -68), new Vector2(250, 60));
            cheerText = Ui.ButtonText(cheerBtn);
            hint.SetActive(false);
            UpdateDuel(0); // 開場對話的時候就先顯示 $0
        }

        static Image Row(Transform parent, int i, string name, Color c, out Text label)
        {
            var n = Ui.Label(parent, name, 18, c, false, TextAnchor.MiddleLeft);
            Ui.Place(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -10 - i * 32), new Vector2(110, 30));
            Image fill;
            var bar = Ui.Bar(parent, c, out fill);
            Ui.Place(bar.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(130, -15 - i * 32), new Vector2(370, 20));
            label = Ui.Label(parent, "", 18, null, false, TextAnchor.MiddleRight);
            Ui.Place(label.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -10 - i * 32), new Vector2(92, 30));
            return fill;
        }

        /// <summary>對手的營收：一開始慢、尖峰時段快，最後停在目標的 98%。</summary>
        float RivalCurve(float p) { return duelGoal * 0.98f * (0.72f * p + 0.28f * Mathf.SmoothStep(0f, 1f, p)); }

        void UpdateDuel(float dt)
        {
            if (!duel) return;
            float p = 1f - timeLeft / nightLength;
            if (moveAt < MOVE_TIME.Length && p >= MOVE_TIME[moveAt])
            {
                Sfx.Play("angry", 0.6f, 1.2f);
                Float(new Vector3(0, 3.0f, 3f), MOVES[duelGoal > 9000 ? 1 : 0][moveAt], GameState.Hex("#ff9a7a"));
                rivalPush += duelGoal * 0.035f; // 出招時往上跳一截，之後被曲線追平
                moveAt++;
            }
            rivalPush = Mathf.MoveTowards(rivalPush, 0, duelGoal * 0.0035f * dt);
            rival = Mathf.Max(rival, Mathf.Min(duelGoal * 0.98f, RivalCurve(p) + rivalPush));
            if (cheerT > 0) cheerT -= dt;
            else if (Keys.NetKeyPressed) Cheer();
            myFill.fillAmount = Mathf.Clamp01(income / (float)duelGoal);
            rivalFill.fillAmount = Mathf.Clamp01(rival / duelGoal);
            myLabel.text = "$" + income;
            rivalLabel.text = "$" + Mathf.RoundToInt(rival / 10f) * 10;
            myLabel.color = income >= rival ? Ui.Yellow : Color.white;
            bool ready = combo >= CHEER_NEED && cheerT <= 0;
            cheerText.text = cheerT > 0 ? "拿手菜！菜價 ×1.5\n" + Ui.Y(Mathf.CeilToInt(cheerT) + " 秒") : ready ? Ui.Key("Q") + " 拿手菜！\n12 秒內菜價 ×1.5" : "拿手菜　連續服務 " + combo + "／" + CHEER_NEED;
            Ui.SetInteractable(cheerBtn, ready);
            cheerBtn.transform.localScale = Vector3.one * (ready ? 1f + 0.03f * Mathf.Sin(tAnim * 8f) : 1f);
        }

        void Cheer()
        {
            if (!duel || cheerT > 0 || combo < CHEER_NEED) return;
            combo = 0;
            cheerT = CHEER_TIME;
            Sfx.Play("levelup", 0.9f, 1.1f);
            Float(new Vector3(0, 2.7f, 3f), "主廚的拿手菜時間！菜價 ×1.5", Ui.Yellow);
        }

        /// <summary>除錯：拿手菜直接可以用。</summary>
        public void DebugCombo() { combo = CHEER_NEED; }

        void EndDuel()
        {
            if (!duel) return;
            int r = Mathf.RoundToInt(Mathf.Min(RivalCurve(1f), Mathf.Max(rival, duelGoal * 0.9f)) / 10f) * 10;
            LastDuel = income >= duelGoal
                ? Ui.Y("■ 料理對決：你 $" + income + "　Nova Dine $" + r + "　贏了！")
                : "料理對決：你 $" + income + "　Nova Dine $" + Mathf.Max(r, income + 20) + (income >= duelGoal * 0.75f ? "　差一點！聲望 -" + Story.DuelPenalty + "，" + Story.DuelRest + " 天後可以再比。" : "　輸了……聲望 -" + Story.DuelPenalty + "。準備貴一點的菜，" + Story.DuelRest + " 天後再比。");
        }
    }
}
