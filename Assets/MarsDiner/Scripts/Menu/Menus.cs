using System;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>是 / 否 確認視窗。</summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class Dialog
    {
        /// <summary>目前開著的確認視窗數量（開著時擋住遊戲操作）。</summary>
        public static int OpenCount;

        public static GameObject Confirm(Transform canvas, string text, string yes, Action onYes, Action onNo = null, bool danger = true)
        {
            var shade = Ui.Image(canvas, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.8f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var go = shade.gameObject;
            var v = Ui.CenterPanel(shade.transform, 620);
            Ui.Label(v.transform, text, 24, null, true, TextAnchor.MiddleCenter);
            var row = Ui.Row(v.transform, 14, true);
            OpenCount++;
            Ui.Button(row.transform, yes, () => { OpenCount = Mathf.Max(0, OpenCount - 1); Destroy(go); if (onYes != null) onYes(); }, 24, danger);
            Ui.Button(row.transform, "取消", () => { OpenCount = Mathf.Max(0, OpenCount - 1); Destroy(go); if (onNo != null) onNo(); });
            return go;
        }

        static void Destroy(GameObject g) { UnityEngine.Object.Destroy(g); }
    }

    /// <summary>選存檔欄位：新遊戲（可覆蓋）或讀取存檔（可刪除）。</summary>
    public class SlotPanel : MonoBehaviour
    {
        bool forNewGame;
        Action<int> onPick;
        Action onClose;
        Transform canvas;

        public static SlotPanel Open(Transform canvas, bool forNewGame, Action<int> onPick, Action onClose)
        {
            var shade = Ui.Image(canvas, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.75f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var p = shade.gameObject.AddComponent<SlotPanel>();
            p.canvas = canvas;
            p.forNewGame = forNewGame;
            p.onPick = onPick;
            p.onClose = onClose;
            p.Build();
            return p;
        }

        void Build()
        {
            foreach (Transform c in transform) Destroy(c.gameObject);
            var v = Ui.CenterPanel(transform, 820);
            Ui.Header(v.transform, forNewGame ? "新遊戲｜選擇存檔欄位" : "讀取存檔");
            for (int i = 0; i < SaveSystem.SlotCount; i++)
            {
                int slot = i;
                bool exists = SaveSystem.Exists(slot);
                var row = Ui.Row(v.transform, 10);
                var b = Ui.Button(row.transform, "", () => Pick(slot), 24);
                var t = Ui.ButtonText(b);
                t.text = Ui.C("存檔 " + (slot + 1)) + "　" + SaveSystem.Summary(slot);
                t.alignment = TextAnchor.MiddleLeft;
                t.fontSize = 22;
                Ui.Size(b, 600, 84, 1);
                if (!forNewGame && SaveSystem.Peek(slot) == null) Ui.SetInteractable(b, false);
                if (exists)
                {
                    var d = Ui.Button(row.transform, "刪除", () => AskDelete(slot), 22, true);
                    Ui.Size(d, 110, 84);
                }
            }
            if (forNewGame) Ui.Label(v.transform, "<color=#8a93a8>每天早上到農場時會自動存檔到這個欄位。</color>", 18);
            Ui.Button(v.transform, "返回", Close);
        }

        void Pick(int slot)
        {
            if (forNewGame && SaveSystem.Exists(slot))
            {
                Dialog.Confirm(canvas, "存檔 " + (slot + 1) + " 已經有進度了。\n要覆蓋它、開始新遊戲嗎？", "覆蓋並開始", () => Done(slot));
                return;
            }
            Done(slot);
        }

        void AskDelete(int slot)
        {
            Dialog.Confirm(canvas, "確定要刪除存檔 " + (slot + 1) + " 嗎？\n刪除後無法復原。", "刪除", () => { SaveSystem.Delete(slot); Build(); });
        }

        void Done(int slot)
        {
            Destroy(gameObject);
            if (onPick != null) onPick(slot);
        }

        void Update()
        {
            if (Keys.EscPressed) Close();
        }

        void Close()
        {
            Menus.ClosedFrame = Time.frameCount;
            Destroy(gameObject);
            if (onClose != null) onClose();
        }
    }

#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class Menus
    {
        public const string Version = "v0.78";
        /// <summary>子視窗用 ESC 關閉的那一幀，避免同一個 ESC 又把暫停選單關掉。</summary>
        public static int ClosedFrame = -1;
    }

    /// <summary>讓背景圖蓋滿整個畫面（保持比例，多的裁掉）。</summary>
    public class CoverBackdrop : MonoBehaviour
    {
        RectTransform rt, parent;
        Image img;

        void Start()
        {
            rt = (RectTransform)transform;
            parent = (RectTransform)transform.parent;
            img = GetComponent<Image>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
        }

        void LateUpdate()
        {
            if (img == null || img.sprite == null || parent == null) return;
            float iw = img.sprite.rect.width, ih = img.sprite.rect.height;
            float pw = parent.rect.width, ph = parent.rect.height;
            float k = Mathf.Max(pw / iw, ph / ih);
            rt.sizeDelta = new Vector2(iw * k, ih * k);
        }
    }

    /// <summary>主選單（v0.55 起背景是手繪的火星峽谷，前面是設計圖風格的面板）。</summary>
    public class MainMenu : MonoBehaviour
    {
        public Action<int> NewGame;
        public Action<int> LoadGame;
        Canvas canvas;
        GameObject panel;

        void Start()
        {
            canvas = Ui.MakeCanvas(transform, 20);
            // v0.55：照新設計圖，背景換成手繪的火星峽谷（蓋住後面的 3D 地表）
            var bg = Ui.Image(canvas.transform, "title_bg", null, false);
            bg.preserveAspect = false;
            bg.raycastTarget = false;
            Art.Tex("title_bg").filterMode = FilterMode.Bilinear;
            bg.gameObject.AddComponent<CoverBackdrop>();
            bg.transform.SetAsFirstSibling();
            Build();
        }

        static readonly System.Collections.Generic.Dictionary<string, Sprite> sliced = new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>主選單用的九宮格圖（每邊寬度不一樣，Art.UiSprite 只能設一樣的）。</summary>
        static Sprite Sliced(string name, float l, float b, float r, float t, float ppu = 50f)
        {
            Sprite sp;
            if (sliced.TryGetValue(name, out sp) && sp != null) return sp;
            var tex = Art.Tex(name);
            tex.filterMode = FilterMode.Point;
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, new Vector4(l, b, r, t));
            sliced[name] = sp;
            return sp;
        }

        /// <summary>把一般按鈕換成主選單風格。</summary>
        static Button Style(Button b, string normal, string hover, Vector4 border, Sprite icon = null, float textRight = 50)
        {
            var img = b.GetComponent<Image>();
            img.sprite = Sliced(normal, border.x, border.y, border.z, border.w);
            img.type = Image.Type.Sliced;
            var st = new SpriteState();
            st.highlightedSprite = Sliced(hover, border.x, border.y, border.z, border.w);
            st.selectedSprite = img.sprite;
            st.pressedSprite = Sliced("title_btn_pressed", 4, 4, 4, 4);
            st.disabledSprite = Sliced("title_btn_pressed", 4, 4, 4, 4);
            b.spriteState = st;
            if (icon != null)
            {
                var ic = Ui.Image(b.transform, "ui_white", Color.white, false);
                ic.sprite = icon;
                ic.raycastTarget = false;
                Ui.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(24, 24));
                Ui.Stretch(Ui.ButtonText(b).rectTransform, 50, textRight, 4, 4); // 文字往右讓出圖示的位置
            }
            return b;
        }

        void Build()
        {
            if (panel != null) Destroy(panel);
            var v = Ui.Panel(canvas.transform, 540, "ui_panel", 26, 10);
            var pimg = v.GetComponent<Image>();
            pimg.sprite = Sliced("title_panel", 10, 10, 10, 10, 25f); // 4 倍像素：金屬邊框和四角的板子比較粗，接近設計圖
            pimg.type = Image.Type.Sliced;
            v.padding = new RectOffset(40, 40, 36, 30);
            panel = v.gameObject;
            Ui.Place((RectTransform)v.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -34), new Vector2(540, 100));

            // 標題字（設計圖上的橘色發光字）
            var trow = Ui.Row(v.transform, 0);
            var logo = Ui.Image(trow.transform, "title_logo", null, false);
            logo.raycastTarget = false;
            Ui.Size(logo, 268, 77);
            Ui.Size(Ui.Rect(trow.transform, "spacer"), -1, -1, 1);
            Ui.Label(v.transform, "MARS DINER <color=#3d7da0>━━━ ‥‥</color>", 24, GameState.Hex("#5fd6ff"), false);
            Ui.Label(v.transform, "早上種田，白天出艙探勘挖礦，晚上經營殖民地餐館。", 22);
            Ui.Size(Ui.Rect(v.transform, "gap"), -1, 4);

            var btn = new Vector4(4, 4, 4, 4);
            int latest = SaveSystem.Latest();
            if (latest >= 0)
            {
                var s = SaveSystem.Peek(latest);
                var c = Ui.Button(v.transform, "繼續遊戲（存檔 " + (latest + 1) + "・第 " + s.day + " 天）", () => LoadGame(latest), 28);
                Style(c, "title_btn_main", "title_btn_hover", btn, Art.IconSprite("icon_save"), 12);
                Ui.Size(c, -1, 58);
            }
            Ui.Size(Style(Ui.Button(v.transform, "新遊戲", () => SlotPanel.Open(canvas.transform, true, NewGame, Build), 28), "title_btn", "title_btn_hover", btn), -1, 52);
            var load = Style(Ui.Button(v.transform, "讀取存檔", () => SlotPanel.Open(canvas.transform, false, LoadGame, Build), 28), "title_btn", "title_btn_hover", btn);
            Ui.Size(load, -1, 52);
            if (latest < 0) Ui.SetInteractable(load, false);
            Ui.Size(Style(Ui.Button(v.transform, "設定", () => SettingsPanel.Open(canvas.transform, null), 28), "title_btn", "title_btn_hover", btn, Art.IconSprite("icon_gear")), -1, 52);
            var quit = Style(Ui.Button(v.transform, "離開遊戲", Quit, 28, true), "title_btn_red", "title_btn_red_hover", new Vector4(11, 3, 11, 3));
            Ui.ButtonText(quit).color = GameState.Hex("#ffd8cc");
            Ui.Size(quit, -1, 52);
            Ui.Label(v.transform, "<color=#a8b2c4>" + Menus.Version + "（Unity）</color>", 18, null, false, TextAnchor.MiddleRight);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    /// <summary>遊戲中按 ESC 的暫停選單。</summary>
    public class PauseMenu : MonoBehaviour
    {
        Canvas canvas;
        GameObject root;

        void Awake()
        {
            canvas = Ui.MakeCanvas(transform, 50);
            canvas.gameObject.name = "PauseCanvas";
        }

        public bool IsOpen { get { return root != null; } }

        void Update()
        {
            if (!GameManager.InGame) { if (IsOpen) Close(); return; }
            if (!Keys.EscPressed || Menus.ClosedFrame == Time.frameCount || DialogueBox.Active || ShopScreen.WorldOpen || RelicPanel.IsOpen) return;
            if (IsOpen)
            {
                // 子視窗（設定、確認）開著時，ESC 交給它們處理
                if (root.transform.childCount > 1) return;
                Close();
            }
            else Open();
        }

        void Open()
        {
            GameManager.Paused = true;
            Time.timeScale = 0f;
            var shade = Ui.Image(canvas.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.7f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            root = shade.gameObject;
            var v = Ui.CenterPanel(root.transform, 580);
            Ui.Header(v.transform, "暫停");
            Ui.Label(v.transform, "第 " + Ui.Y(GameState.Day + "") + " 個火星日　存檔 " + (GameState.Slot + 1) +
                                  "　遊玩時間 " + SaveSystem.FormatTime(GameState.PlayTime), 22, null, true, TextAnchor.MiddleCenter);
            var sum = Story.Summary();
            if (sum != "") Ui.Label(v.transform, sum, 18, Ui.Cyan, true, TextAnchor.MiddleCenter);
            Ui.Button(v.transform, "繼續遊戲", Close, 28);
            // v0.47：功能按鈕兩個一排；v0.56：其餘按鈕也兩個一排，新邊框比較粗，整個選單才放得進畫面
            var r1 = Ui.Row(v.transform, 8, true);
            Ui.Button(r1.transform, "生物圖鑑 " + Bestiary.KnownCount + "/" + Bestiary.All.Length, () => BestiaryPanel.OpenStandalone(root.transform, false), 22);
            Ui.Button(r1.transform, "地球研究院 " + Marsgram.Followers, () => MarsgramPanel.Open(root.transform), 22);
            var r2 = Ui.Row(v.transform, 8, true);
            Ui.Button(r2.transform, "行事曆", () => CalendarPanel.Open(root.transform, false), 22);
            Ui.Button(r2.transform, "技能" + (Skills.PendingChoice() != null ? "<color=#ffd24a>（新徽章）</color>" : ""), () => SkillsPanel.Open(root.transform, false), 22);
            var r3 = Ui.Row(v.transform, 8, true);
            if (RelicBook.Open) Ui.Button(r3.transform, "遺物 " + RelicBook.Count + "/" + RelicBook.All.Length + (GameState.Flag("relic_new") > 0 ? "<color=#ffd24a>！</color>" : ""), () => RelicPanel.Open(root.transform), 22); // v0.65
            if (ChapterScenes.CanReplay(1, false)) Ui.Button(r3.transform, "回顧過場", OpenReplays, 22);
            Ui.Button(r3.transform, "設定", () => SettingsPanel.Open(root.transform, () => Menus.ClosedFrame = Time.frameCount), 22);
            var r4 = Ui.Row(v.transform, 8, true);
            Ui.Button(r4.transform, "回到主選單", () => Dialog.Confirm(root.transform,
                "回到主選單？\n遊戲會在每天早上自動存檔，今天早上之後的進度不會保留。", "回到主選單", () => { Close(); GameManager.I.ShowTitle(); }), 22);
            Ui.Button(r4.transform, "離開遊戲", () => Dialog.Confirm(root.transform,
                "離開遊戲？\n今天早上之後的進度不會保留。", "離開", MainMenu.Quit), 22, true);
            Ui.Label(v.transform, "<color=#8a93a8>" + Ui.Key("ESC") + " 繼續</color>", 18, null, false, TextAnchor.MiddleCenter);
        }

        /// <summary>v0.43：回顧看過的章節過場。</summary>
        void OpenReplays()
        {
            var shade = Ui.Image(root.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.9f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var go = shade.gameObject;
            var v = Ui.CenterPanel(go.transform, 560);
            Ui.Header(v.transform, "回顧過場");
            for (int ch = 1; ch <= 10; ch++)
            {
                foreach (var end in new[] { false, true })
                {
                    if (!ChapterScenes.CanReplay(ch, end)) continue;
                    int c = ch; bool e = end;
                    string name = StoryData.ChapterNames[ch] + (end ? "　結尾" : "　開頭");
                    Ui.Button(v.transform, name, () =>
                    {
                        Close();
                        DialogueBox.Play(ChapterScenes.Replay(c, e), null);
                    }, 22);
                }
            }
            Ui.Button(v.transform, "返回", () => { Destroy(go); Menus.ClosedFrame = Time.frameCount; }, 22, true);
        }

        public void Close()
        {
            if (root != null) Destroy(root);
            root = null;
            GameManager.Paused = false;
            Time.timeScale = 1f;
        }
    }
}
