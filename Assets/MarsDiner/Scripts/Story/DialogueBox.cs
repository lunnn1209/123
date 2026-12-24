using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// 對話框（掛在 GameManager 上，全場共用）。
    /// 打字機效果的速度看「設定 → 對話文字速度」；空白鍵／E／Enter／滑鼠左鍵：顯示整句或下一句。
    /// 旁白（Speaker = null）顯示在畫面中央、沒有頭像。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class DialogueBox : MonoBehaviour
    {
        static DialogueBox inst;
        /// <summary>對話進行中（各階段的輸入會被擋住）。</summary>
        public static bool Active { get { return inst != null && inst.lines != null; } }
        /// <summary>對話剛關掉的那一幀：避免同一下點擊又觸發遊戲裡的動作。</summary>
        public static int ClosedFrame = -1;

        Canvas canvas;
        GameObject shade, box, narr, choiceRoot;
        Image portrait;
        Text nameLabel, textLabel, narrLabel, prompt;
        Line[] lines;
        int idx;
        float shown;
        string full;
        int visibleLen;
        Action onDone;
        GameObject card; // v0.43 過場卡片
        readonly List<Button> choiceButtons = new List<Button>();

        void Awake()
        {
            inst = this;
            canvas = Ui.MakeCanvas(transform, 40);
            canvas.gameObject.name = "DialogueCanvas";

            var s = Ui.Image(canvas.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.45f));
            Ui.Stretch(s.rectTransform);
            s.raycastTarget = true;
            shade = s.gameObject;

            // 一般對話：下方的對話框
            var b = Ui.Image(canvas.transform, "ui_panel");
            Ui.Place(b.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(1180, 196));
            box = b.gameObject;
            var frame = Ui.Image(box.transform, "ui_header");
            Ui.Place(frame.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(164, 164));
            portrait = Ui.Image(frame.transform, "portrait_you", null, false);
            portrait.preserveAspect = true;
            Ui.Stretch(portrait.rectTransform, 10, 10, 10, 10);
            nameLabel = Ui.Label(box.transform, "", 26, Ui.Yellow, false);
            Ui.Place(nameLabel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(200, -14), new Vector2(900, 34));
            textLabel = Ui.Label(box.transform, "", 26);
            Ui.Place(textLabel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(200, -54), new Vector2(950, 130));
            prompt = Ui.Label(box.transform, "▼", 22, Ui.Cyan, false, TextAnchor.MiddleRight);
            Ui.Place(prompt.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 12), new Vector2(200, 28));

            // 旁白：畫面中央
            var n = Ui.Image(canvas.transform, "ui_panel");
            Ui.Place(n.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(900, 220));
            narr = n.gameObject;
            narrLabel = Ui.Label(narr.transform, "", 28, null, true, TextAnchor.MiddleCenter);
            Ui.Stretch(narrLabel.rectTransform, 30, 30, 20, 30);
            var np = Ui.Label(narr.transform, "▼", 22, Ui.Cyan, false, TextAnchor.MiddleRight);
            Ui.Place(np.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 10), new Vector2(200, 28));

            var cr = Ui.Rect(canvas.transform, "choices");
            var v = cr.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 10;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            Ui.Place(cr, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 230), new Vector2(720, 130));
            choiceRoot = cr.gameObject;

            Hide();
        }

        void Hide()
        {
            shade.SetActive(false);
            box.SetActive(false);
            narr.SetActive(false);
            choiceRoot.SetActive(false);
        }

        /// <summary>播放一段對話，結束後呼叫 done。</summary>
        public static void Play(Line[] lines, Action done)
        {
            if (inst == null || lines == null || lines.Length == 0) { if (done != null) done(); return; }
            inst.lines = lines;
            inst.onDone = done;
            inst.Show(0);
        }

        void Show(int i)
        {
            idx = i;
            var l = lines[i];
            if (l.Shot != null) EndingStage.Show(l.Shot); // v0.71 結局大圖
            if (l.Card != null)
            {
                // v0.43：過場卡片自己處理動畫和輸入，播完再接下一句
                shade.SetActive(false);
                box.SetActive(false);
                narr.SetActive(false);
                choiceRoot.SetActive(false);
                full = "";
                visibleLen = 0;
                card = CinematicCard.Spawn(canvas.transform, l.Card, () => { card = null; Next(); });
                return;
            }
            // Unity 的 Text 會優先在空格換行，中文句子裡的「3 個」就會被拆成兩行；換成不斷行空格
            full = (l.Text ?? "").Replace(' ', '\u00A0');
            visibleLen = CountVisible(full);
            shown = 0;
            shade.SetActive(!EndingStage.Active);
            bool narration = l.Speaker == null;
            box.SetActive(!narration);
            narr.SetActive(narration);
            if (narration)
            {
                // 字多的時候框要跟著長高（事件說明常常有四、五行）
                narrLabel.text = full;
                float h = Mathf.Clamp(narrLabel.preferredHeight + 64f, 220f, 460f);
                var nrt = (RectTransform)narr.transform;
                if (EndingStage.Active) Ui.Place(nrt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(1180, 196)); // 有大圖時旁白移到下面，不要擋住畫面
                else Ui.Place(nrt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(900, h));
            }
            if (!narration)
            {
                string[] sp;
                if (!StoryData.Speakers.TryGetValue(l.Speaker, out sp)) sp = new[] { l.Speaker, "portrait_you" };
                nameLabel.text = sp[0];
                portrait.sprite = sp[1].StartsWith("World/") ? WorldArt.Get(sp[1].Substring(6)) : Art.IconSprite(sp[1]);
            }
            foreach (var b in choiceButtons) Destroy(b.gameObject);
            choiceButtons.Clear();
            choiceRoot.SetActive(false);
            Render();
        }

        bool Typing { get { return shown < visibleLen; } }

        void Render()
        {
            var l = lines[idx];
            string t = Typing ? Cut(full, Mathf.FloorToInt(shown)) : full;
            if (l.Speaker == null) narrLabel.text = t; else textLabel.text = t;
            bool waitingChoice = !Typing && l.Choices != null;
            prompt.enabled = !Typing && !waitingChoice && Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f;
            if (waitingChoice && !choiceRoot.activeSelf)
            {
                choiceRoot.SetActive(true);
                ((RectTransform)choiceRoot.transform).sizeDelta = new Vector2(900, l.Choices.Length * 66 - 10); // v0.69：3、4 個選項往上長，不會蓋到對話框
                for (int c = 0; c < l.Choices.Length; c++)
                {
                    int pick = c;
                    var b = Ui.Button(choiceRoot.transform, Ui.Key((c + 1).ToString()) + " " + l.Choices[c], () => Choose(pick), l.Choices[c].Length > 24 ? 20 : 26);
                    Ui.Size(b, -1, 56);
                    choiceButtons.Add(b);
                }
            }
        }

        void Choose(int pick)
        {
            var l = lines[idx];
            if (!string.IsNullOrEmpty(l.ChoiceFlag)) GameState.Flags[l.ChoiceFlag] = pick + 1;
            Next();
        }

        void Next()
        {
            if (idx + 1 < lines.Length) { Show(idx + 1); return; }
            lines = null;
            Hide();
            ClosedFrame = Time.frameCount;
            var d = onDone;
            onDone = null;
            if (d != null) d();
        }

        void Update()
        {
            if (lines == null || card != null) return;
            if (Typing) shown += Settings.CharsPerSecond * Time.unscaledDeltaTime;
            // 選項也可以用數字鍵 1、2 選
            if (!Typing && lines[idx].Choices != null)
            {
                int num = Keys.NumberPressed;
                if (num >= 1 && num <= lines[idx].Choices.Length) { Choose(num - 1); return; }
            }
            bool press = Keys.ActionPressed || Keys.UsePressed || Keys.ConfirmPressed || Keys.MouseDown;
            if (press)
            {
                if (Typing) shown = visibleLen;
                else if (lines[idx].Choices == null) { Next(); return; }
            }
            Render();
        }

        // ---------------------------------------------------------------- 打字機：rich text 標籤不算字數
        static int CountVisible(string s)
        {
            int n = 0;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '<') { int j = s.IndexOf('>', i); if (j > i) { i = j; continue; } }
                n++;
            }
            return n;
        }

        static string Cut(string s, int count)
        {
            var sb = new StringBuilder();
            var open = new Stack<string>();
            int n = 0;
            for (int i = 0; i < s.Length && n < count; i++)
            {
                if (s[i] == '<')
                {
                    int j = s.IndexOf('>', i);
                    if (j > i)
                    {
                        string tag = s.Substring(i, j - i + 1);
                        sb.Append(tag);
                        if (tag.StartsWith("</")) { if (open.Count > 0) open.Pop(); }
                        else open.Push(tag.StartsWith("<size") ? "</size>" : tag.StartsWith("<b") ? "</b>" : "</color>");
                        i = j;
                        continue;
                    }
                }
                sb.Append(s[i]);
                n++;
            }
            while (open.Count > 0) sb.Append(open.Pop());
            return sb.ToString();
        }
    }

    /// <summary>右上角的「目前任務」小面板；任務完成時閃一下提示。</summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class QuestTracker : MonoBehaviour
    {
        /// <summary>目前畫面要不要顯示（農場、探勘、餐館顯示；結算畫面不顯示）。</summary>
        public static bool Show;
        /// <summary>晚上營業時縮到左下角，避免擋住客人的點餐泡泡。</summary>
        public static bool Compact;
        bool compactNow;
        /// <summary>Tab 鍵：把任務框縮成一行（白天不擋農場）。</summary>
        public static bool Collapsed;
        CanvasGroup group;
        RectTransform panelRt;
        Canvas canvas;
        GameObject panel, toast;
        Text head, body, goals, toastLabel;
        float toastT, refreshT;

        void Awake()
        {
            canvas = Ui.MakeCanvas(transform, 30);
            canvas.gameObject.name = "QuestCanvas";
            var v = Ui.Panel(canvas.transform, 340, "ui_panel", 12, 4);
            Ui.Place((RectTransform)v.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-10, -70), new Vector2(340, 100));
            panel = v.gameObject;
            panelRt = (RectTransform)v.transform;
            group = panel.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            head = Ui.Label(v.transform, "", 18, Ui.Cyan, false);
            body = Ui.Label(v.transform, "", 18);
            goals = Ui.Label(v.transform, "", 16); // v0.38：殖民地等級、每日目標、週評鑑

            var t = Ui.Panel(canvas.transform, 0, "ui_header", 14, 0);
            Ui.Place((RectTransform)t.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(100, 50));
            toast = t.gameObject;
            toastLabel = Ui.Label(t.transform, "", 24, Ui.Yellow, false);
            toast.SetActive(false);
        }

        void Update()
        {
            bool vis = GameManager.InGame && Show && !DialogueBox.Active && GameState.Flag("opening") == 1;
            if (Compact != compactNow)
            {
                compactNow = Compact;
                if (Compact) Ui.Place(panelRt, new Vector2(0, 0), new Vector2(0, 0), new Vector2(10, 150), new Vector2(300, 100));
                else Ui.Place(panelRt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-10, -70), new Vector2(340, 100));
            }
            panel.SetActive(vis);
            if (vis && Story.JustCompleted == null && Goals.JustDone != null)
            {
                toastLabel.text = "■ " + Goals.JustDone;
                toastT = 4f;
                Goals.JustDone = null;
            }
            if (Story.JustCompleted != null && vis)
            {
                var q0 = Story.Current;
                toastLabel.text = "■ 任務完成：" + Story.JustCompleted + (q0 != null ? "　（去找" + Story.NameOf(Story.GiverOf(q0, true)) + "回報）" : "");
                toastT = 4f;
                Story.JustCompleted = null;
            }
            toastT -= Time.unscaledDeltaTime;
            toast.SetActive(vis && toastT > 0);
            if (vis && Keys.TabPressed && !Compact) { Collapsed = !Collapsed; refreshT = 0; }
            group.alpha = Compact ? 1f : 0.82f;
            refreshT -= Time.unscaledDeltaTime;
            if (!vis || refreshT > 0) return;
            refreshT = 0.25f;
            Story.Tick();
            Goals.Check();
            // v0.38 目標：收起時只留一行今日進度；晚上縮小時只顯示今日目標
            string g = Collapsed && !Compact ? Goals.DailyLines(true)
                     : Compact ? Goals.DailyLines(true)
                     : DivePhase.Current != null ? Goals.DailyLines(false) // 地底只看今日目標，不擋畫面
                     : Goals.LevelLine() + "\n" + Goals.DailyLines(false) + (Goals.WeekLines(false) != "" ? "\n" + Goals.WeekLines(false) : "");
            goals.text = "<size=10> </size>\n" + g;
            goals.gameObject.SetActive(g != "");
            var q = Story.Current;
            if (q == null)
            {
                head.text = "主線完成";
                body.text = Story.NextTalker() != null ? "去找" + Ui.Y("莉亞指揮官") + "談談" : "自由經營殖民地";
                return;
            }
            head.text = StoryData.ChapterNames[q.Chapter] + (Compact ? "" : "<size=12>　[Tab] " + (Collapsed ? "展開" : "收起") + "</size>");
            body.gameObject.SetActive(!Collapsed || Compact);
            if (Story.State == 2) body.text = Ui.Y(q.Title) + "\n<color=#7dff95>已完成！</color>去找" + Ui.Y(Story.NameOf(Story.GiverOf(q, true))) + "回報";
            else if (Story.State == 0) body.text = "新任務\n去找" + Ui.Y(Story.NameOf(Story.GiverOf(q, false))) + "（頭上有「!」）";
            else body.text = Ui.Y(q.Title) + "\n" + q.Desc + "\n" + Ui.C(Story.ProgressText(q));
            // 任務指引（v0.27）：下一步要去哪、做什麼（晚上縮小時不顯示）
            string step = Compact ? "" : QuestGuide.NextStep();
            if (step != "") body.text += "\n<size=14><color=#ffd24a>下一步：</color>" + step + "</size>";
            body.text = body.text.Replace(' ', '\u00A0'); // 同對話框：不要在「4 種」中間換行
        }
    }
}
