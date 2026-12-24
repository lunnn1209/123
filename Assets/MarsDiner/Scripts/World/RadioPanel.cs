using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.71 收不到的訊號（第 9 章）：調整頻率和強度，讓自己的波（黃色）跟訊號（藍色）疊在一起，維持一下就接上了。
    /// A／D（←／→）調頻率、W／S（↑／↓）調強度；沒有時間限制，也不會失敗。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class RadioPanel : MonoBehaviour
    {
        public static bool IsOpen;
        const int N = 72;
        const float WIDTH = 560f, HEIGHT = 200f, HOLD = 0.9f;

        static readonly float[] WantF = { 2.4f, 3.7f, 1.15f }, WantA = { 0.7f, 0.42f, 0.95f };
        static readonly string[] From = { "軌道站", "南邊沙地", "？？？" };

        int kind, openFrame;
        float f = 1.8f, a = 0.55f, hold, t, doneT = -1f;
        Action done;
        readonly RectTransform[] want = new RectTransform[N], mine = new RectTransform[N];
        readonly Image[] mineImg = new Image[N];
        Image holdFill;
        Text info;

        public static bool Now { get { return !Story.AllDone && Story.State == 1 && Story.Current.Key == "radio"; } }

        public static void Open(Transform parent, int kind, Action done)
        {
            if (IsOpen) return;
            var go = new GameObject("RadioPanel");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<RadioPanel>();
            p.kind = Mathf.Clamp(kind, 0, WantF.Length - 1);
            p.done = done;
        }

        void Start()
        {
            IsOpen = true;
            openFrame = Time.frameCount;
            ShopScreen.WorldOpen = true;
            if (kind == 1) { f = 2.4f; a = 0.7f; } // 從上一個訊號的位置開始
            if (kind == 2) { f = 3.2f; a = 0.42f; }
            Sfx.Play("open");
            var cv = Ui.MakeCanvas(transform, 45);
            var shade = Ui.Image(cv.transform, "ui_white", new Color(0.02f, 0.03f, 0.08f, 0.88f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var v = Ui.CenterPanel(cv.transform, 660);
            Ui.Header(v.transform, "收不到的訊號　" + (kind + 1) + "／" + WantF.Length, 28);
            Ui.Label(v.transform, "讓黃色的波，跟藍色的訊號疊在一起。", 18, null, true, TextAnchor.MiddleCenter);
            var screen = Ui.Image(v.transform, "ui_white", GameState.Hex("#0d1626"));
            Ui.Size(screen, -1, HEIGHT + 30);
            for (int i = 0; i < N; i++) want[i] = Dot(screen.rectTransform, GameState.Hex("#3f8fd8"), 9f, i).rectTransform;
            for (int i = 0; i < N; i++) { mineImg[i] = Dot(screen.rectTransform, Ui.Yellow, 6f, i); mine[i] = mineImg[i].rectTransform; }
            var bar = Ui.Bar(v.transform, Ui.Cyan, out holdFill);
            Ui.Size(bar, -1, 16);
            info = Ui.Label(v.transform, "", 20, Ui.Yellow, true, TextAnchor.MiddleCenter);
            Ui.Size(info, -1, 28);
            var row = Ui.Row(v.transform, 10, true);
            Btn(row.transform, "← 頻率", () => f -= 0.08f);
            Btn(row.transform, "頻率 →", () => f += 0.08f);
            Btn(row.transform, "強度 ＋", () => a += 0.05f);
            Btn(row.transform, "強度 －", () => a -= 0.05f);
            Ui.Label(v.transform, "<color=#8a93a8>" + Ui.Key("A/D") + " 調頻率　" + Ui.Key("W/S") + " 調強度　" + Ui.Key("ESC") + " 先離開</color>", 16, null, false, TextAnchor.MiddleCenter);
            Draw();
        }

        void Btn(Transform row, string text, Action act) { Ui.Size(Ui.Button(row, text, () => { if (doneT < 0) act(); }, 18), 140, 44); }

        static Image Dot(Transform parent, Color c, float size, int i)
        {
            var d = Ui.Image(parent, "ui_white", c, false);
            d.raycastTarget = false;
            Ui.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - (N - 1) / 2f) * WIDTH / N, 0), new Vector2(size, size));
            return d;
        }

        bool Close2 { get { return Mathf.Abs(f - WantF[kind]) < 0.075f && Mathf.Abs(a - WantA[kind]) < 0.075f; } }

        void Draw()
        {
            float noise = Mathf.Clamp01(Mathf.Abs(f - WantF[kind]) * 0.5f + Mathf.Abs(a - WantA[kind])) * 12f;
            for (int i = 0; i < N; i++)
            {
                float x = i / (float)(N - 1) * Mathf.PI * 2f;
                want[i].anchoredPosition = new Vector2(want[i].anchoredPosition.x, Mathf.Sin(x * WantF[kind] - t * 2.2f) * WantA[kind] * HEIGHT * 0.5f + (Mathf.PerlinNoise(i * 0.7f, t * 9f) - 0.5f) * noise);
                mine[i].anchoredPosition = new Vector2(mine[i].anchoredPosition.x, Mathf.Sin(x * f - t * 2.2f) * a * HEIGHT * 0.5f);
                mineImg[i].color = Close2 ? GameState.Hex("#7dff95") : Ui.Yellow;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            if (doneT >= 0)
            {
                Draw();
                doneT -= dt;
                if (doneT >= 0) return;
                var d = done;
                Close();
                if (d != null) d();
                return;
            }
            if (Time.frameCount == openFrame) return;
            if (Keys.EscPressed) { Close(); return; }
            float fine = Mathf.Abs(f - WantF[kind]) < 0.25f ? 0.45f : 1f; // 快對上的時候轉慢一點
            f = Mathf.Clamp(f + ((Keys.Right ? 1 : 0) - (Keys.Left ? 1 : 0)) * 0.85f * fine * dt, 0.6f, 4.6f);
            a = Mathf.Clamp(a + ((Keys.Up ? 1 : 0) - (Keys.Down ? 1 : 0)) * 0.42f * dt, 0.1f, 1f);
            Draw();
            hold = Close2 ? hold + dt : Mathf.Max(0, hold - dt * 2f);
            holdFill.fillAmount = Mathf.Clamp01(hold / HOLD);
            bool fOk = Mathf.Abs(f - WantF[kind]) < 0.075f, aOk = Mathf.Abs(a - WantA[kind]) < 0.075f;
            info.text = Close2 ? "疊在一起了，不要動……" : fOk ? "頻率對了，再調強度" : aOk ? "強度對了，再調頻率" : "沙沙沙……";
            if (hold < HOLD) return;
            info.text = "接上了！　" + From[kind];
            Sfx.Play("goal");
            doneT = 0.9f;
        }

        void Close()
        {
            Menus.ClosedFrame = Time.frameCount;
            Destroy(gameObject);
        }

        void OnDestroy() { IsOpen = false; ShopScreen.WorldOpen = false; }

        // ---------------------------------------------------------------- 指揮中心的大螢幕

        /// <summary>接下一個還沒找到的訊號；接到以後播那邊傳來的話。</summary>
        public static void Next(WorldPhase world)
        {
            int n = 0;
            while (n < 3 && FieldTasks.IsDone("radio", n)) n++;
            if (n >= 3) return;
            Open(world.transform, n, () =>
            {
                FieldTasks.MarkDone("radio", n);
                DialogueBox.Play(Says[n], () => { Story.AddStat("radio"); Story.Tick(); });
            });
        }

        static Line N0(string t) { return new Line { Text = t }; }

        static readonly Line[][] Says =
        {
            new[] { N0("【軌道站】\n「……聽得到嗎？這裡是軌道站！我們沒事！\n可是我們聞得到你們那邊的味道。\n開玩笑的。……快餓死了。」") },
            new[] { N0("【南邊沙地】\n「這裡是 Nova Dine 三號車隊。車子全部拋錨，我們有六個人。\n公司的頻道沒有人接。……有誰聽得到嗎？」") },
            new[] { N0("沒有人說話。只有很低、很慢的聲音。\n咚。……咚。"), N0("你數了一下。七秒。\n不是 7.3 秒。它變快了。") },
        };
    }
}
