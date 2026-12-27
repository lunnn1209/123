using System;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// 用程式建立 uGUI（深藍金屬面板主題，參考概念圖）。
    /// 參考解析度 1280x720；字型是 12px 像素字，字級用 12 的倍數最清楚。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    // 靜態資料都是唯讀或在標題畫面手動重設，不需要 Unity 6.5+ 的自動清除
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class Ui
    {
        public static readonly Color Yellow = GameState.Hex("#ffd24a");
        public static readonly Color Cyan = GameState.Hex("#4fe3ff");
        public static readonly Color Navy = GameState.Hex("#121827");

        public static string Y(string s) { return "<color=#ffd24a>" + s + "</color>"; }
        public static string C(string s) { return "<color=#4fe3ff>" + s + "</color>"; }
        public static string Key(string k) { return "<color=#ffd24a>[" + k + "]</color>"; }

        static readonly System.Collections.Generic.List<CanvasScaler> Scalers = new System.Collections.Generic.List<CanvasScaler>();

        static void ScaleOne(CanvasScaler s)
        {
            float k = Settings.UiScale;
            s.referenceResolution = new Vector2(1280f / k, 720f / k);
        }

        /// <summary>把「介面大小」設定套用到目前所有畫布（v0.30）。</summary>
        public static void ApplyUiScale()
        {
            Scalers.RemoveAll(x => x == null);
            foreach (var s in Scalers) ScaleOne(s);
        }

        public static Canvas MakeCanvas(Transform parent, int order = 10)
        {
            var go = new GameObject("Canvas", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            c.pixelPerfect = false;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1280, 720);
            s.matchWidthOrHeight = 0.5f;
            s.referencePixelsPerUnit = 100;
            Scalers.Add(s);
            ScaleOne(s);
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static RectTransform Rect(Transform parent, string name = "ui")
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static void Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static Image Image(Transform parent, string sprite, Color? color = null, bool sliced = true)
        {
            var rt = Rect(parent, sprite);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sliced ? Art.UiSprite(sprite) : Art.IconSprite(sprite);
            img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = color ?? Color.white;
            if (!sliced) img.preserveAspect = true;
            return img;
        }

        /// <summary>面板＋垂直排版，高度自動貼合內容。</summary>
        public static VerticalLayoutGroup Panel(Transform parent, float width, string sprite = "ui_panel", int pad = 18, float spacing = 12)
        {
            var img = Image(parent, sprite);
            img.rectTransform.sizeDelta = new Vector2(width, 100);
            var v = img.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.spacing = spacing;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            var f = img.gameObject.AddComponent<ContentSizeFitter>();
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            if (width <= 0)
            {
                f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                v.childForceExpandWidth = false;
            }
            return v;
        }

        /// <summary>固定高度、內容太長可以用滾輪／拖曳捲動的面板（右側有捲軸）。回傳放內容的排版。</summary>
        public static VerticalLayoutGroup ScrollPanel(Transform parent, float width, float height, out ScrollRect scroll, int pad = 16, float spacing = 8)
        {
            var img = Image(parent, "ui_panel");
            img.rectTransform.sizeDelta = new Vector2(width, height);
            Fit(img);
            scroll = img.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            var vp = Rect(img.transform, "viewport");
            Stretch(vp, 4, 18, 4, 4);
            vp.gameObject.AddComponent<RectMask2D>();
            var hit = vp.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);

            var content = Rect(vp, "content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(pad, pad - 6, pad, pad);
            v.spacing = spacing;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            var f = content.gameObject.AddComponent<ContentSizeFitter>();
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 捲軸
            var bar = Rect(img.transform, "scrollbar");
            bar.anchorMin = new Vector2(1, 0);
            bar.anchorMax = new Vector2(1, 1);
            bar.pivot = new Vector2(1, 0.5f);
            bar.offsetMin = new Vector2(-14, 10);
            bar.offsetMax = new Vector2(-4, -10);
            var track = bar.gameObject.AddComponent<Image>();
            track.color = new Color(1, 1, 1, 0.08f);
            var area = Rect(bar, "area");
            Stretch(area);
            var handle = Rect(area, "handle");
            Stretch(handle);
            var hImg = handle.gameObject.AddComponent<Image>();
            hImg.color = new Color(0.31f, 0.89f, 1f, 0.6f);
            var sb = bar.gameObject.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            sb.handleRect = handle;
            sb.targetGraphic = hImg;

            scroll.viewport = vp;
            scroll.content = content;
            scroll.verticalScrollbar = sb;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return v;
        }

        /// <summary>畫面正中央的面板。</summary>
        public static VerticalLayoutGroup CenterPanel(Transform canvas, float width)
        {
            var v = Panel(canvas, width);
            Place((RectTransform)v.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 100));
            Fit(v);
            return v;
        }

        public static HorizontalLayoutGroup Row(Transform parent, float spacing = 12, bool expand = false)
        {
            var rt = Rect(parent, "row");
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = expand;
            h.childForceExpandHeight = false;
            h.childAlignment = TextAnchor.MiddleLeft;
            return h;
        }

        public static Text Label(Transform parent, string text, int size = 24, Color? color = null, bool wrap = true, TextAnchor align = TextAnchor.UpperLeft)
        {
            var rt = Rect(parent, "label");
            var t = rt.gameObject.AddComponent<CjkText>();
            t.font = Art.Font;
            t.fontSize = size;
            t.color = color ?? Color.white;
            t.supportRichText = true;
            t.alignment = align;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.15f;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        public static void Outline(Graphic g, Color c, float dist = 2f)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = c;
            o.effectDistance = new Vector2(dist, -dist);
        }

        public static LayoutElement Size(Component c, float w = -1, float h = -1, float flexW = -1)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (w >= 0) { le.preferredWidth = w; le.minWidth = w; }
            if (h >= 0) { le.preferredHeight = h; le.minHeight = h; }
            if (flexW >= 0) le.flexibleWidth = flexW;
            return le;
        }

        /// <summary>v0.81：面板太高（矮視窗、超寬螢幕、介面放大）時自動縮小到放得下。fixedSize＝不跟著「介面大小」放大。</summary>
        public static void Fit(Component panel, bool fixedSize = false)
        {
            var f = panel.GetComponent<FitScreen>();
            if (f == null) f = panel.gameObject.AddComponent<FitScreen>();
            f.FixedSize = fixedSize;
        }

        public static Button Button(Transform parent, string text, Action onClick, int size = 24, bool danger = false)
        {
            var img = Image(parent, danger ? "ui_btn_danger" : "ui_btn");
            var b = img.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => Sfx.Play("click", 0.7f)); // v0.39：所有按鈕都有點擊聲
            b.transition = Selectable.Transition.SpriteSwap;
            var st = new SpriteState();
            st.highlightedSprite = Art.UiSprite(danger ? "ui_btn_danger_hover" : "ui_btn_hover");
            st.selectedSprite = Art.UiSprite(danger ? "ui_btn_danger" : "ui_btn");
            st.pressedSprite = Art.UiSprite("ui_btn_pressed");
            st.disabledSprite = Art.UiSprite("ui_btn_disabled");
            b.spriteState = st;
            var nav = new Navigation();
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            var t = Label(img.transform, text, size, Color.white, false, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, 8, 8, 4, 4);
            if (onClick != null) b.onClick.AddListener(() => onClick());
            Size(b, -1, 52);
            return b;
        }

        public static Text ButtonText(Button b)
        {
            return b.GetComponentInChildren<Text>();
        }

        public static void SetInteractable(Button b, bool on)
        {
            b.interactable = on;
            ButtonText(b).color = on ? Color.white : new Color(1, 1, 1, 0.35f);
        }

        /// <summary>概念圖風格的標題列。</summary>
        public static Text Header(Transform parent, string text, int size = 36)
        {
            var img = Image(parent, "ui_header");
            var t = Label(img.transform, text, size, Yellow, false, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, 10, 10, 6, 6);
            Size(img, -1, size + 28);
            return t;
        }

        /// <summary>全螢幕背景圖（變暗）。</summary>
        public static Image Backdrop(Transform canvas, string sprite, float dim)
        {
            var bg = Image(canvas, "ui_white", Navy, true);
            Stretch(bg.rectTransform);
            var img = Image(canvas, sprite, new Color(dim, dim, dim * 1.08f, 1f), false);
            img.preserveAspect = false;
            Stretch(img.rectTransform);
            return img;
        }

        public static Image Bar(Transform parent, Color fill, out Image fillImage)
        {
            var bg = Image(parent, "ui_bar_bg");
            var f = Image(bg.transform, "ui_white", fill, false);
            f.preserveAspect = false;
            f.type = UnityEngine.UI.Image.Type.Filled;
            f.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            Stretch(f.rectTransform, 3, 3, 3, 3);
            fillImage = f;
            return bg;
        }
    }
}
