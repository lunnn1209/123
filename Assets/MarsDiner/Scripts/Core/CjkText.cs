using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.81 中文排版：句號、逗號、」不會自己掉到下一行的開頭，「不會留在行尾（避頭尾）。
    /// 另外把文字裡的按鍵（黃色的 [E]）換成玩家改過的鍵或手把按鈕。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class CjkText : Text
    {
        const string NoStart = "，。、！？：；」』）》】…～％%,.!?)]", NoEnd = "「『（《【([";
        static readonly Regex KeyTag = new Regex("<color=#ffd24a>\\[([^\\]<]+)\\]</color>");
        static readonly HashSet<CjkText> Live = new HashSet<CjkText>();
        string raw = "", wrapped, wrapSrc;
        float wrapW;
        int wrapSize;
        bool drawing;

        public override string text
        {
            get { return drawing && wrapped != null ? wrapped : base.text; }
            set { raw = value ?? ""; base.text = Swap(raw); }
        }

        static string Swap(string s)
        {
            if (s.IndexOf('[') < 0 || (!Keys.Custom && s.IndexOf("[起鍋]") < 0)) return s;
            return KeyTag.Replace(s, m => "<color=#ffd24a>[" + Keys.Show(m.Groups[1].Value) + "]</color>");
        }

        public static void RefreshAll()
        {
            foreach (var t in Live) if (t != null && t.raw.IndexOf('[') >= 0) t.text = t.raw;
        }

        protected override void OnEnable() { base.OnEnable(); Live.Add(this); if (raw.IndexOf('[') >= 0) text = raw; }
        protected override void OnDisable() { Live.Remove(this); base.OnDisable(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            wrapped = Wrap(rectTransform.rect.size.x);
            drawing = true;
            try { base.OnPopulateMesh(vh); }
            finally { drawing = false; }
        }

        public override float preferredHeight
        {
            get
            {
                float w = rectTransform.rect.size.x;
                var s = GetGenerationSettings(new Vector2(w, 0f));
                return cachedTextGeneratorForLayout.GetPreferredHeight(Wrap(w), s) / pixelsPerUnit;
            }
        }

        /// <summary>先照 Unity 的方式排一次，行首是標點就把前一個字一起帶下去。</summary>
        string Wrap(float width)
        {
            string s = base.text;
            if (font == null || horizontalOverflow != HorizontalWrapMode.Wrap || resizeTextForBestFit || width < 24f || string.IsNullOrEmpty(s)) return s;
            if (wrapped != null && wrapSrc == s && Mathf.Abs(wrapW - width) < 0.5f && wrapSize == fontSize) return wrapped;
            wrapSrc = s; wrapW = width; wrapSize = fontSize;
            var gen = cachedTextGeneratorForLayout;
            var set = GetGenerationSettings(new Vector2(width, 0f));
            for (int pass = 0; pass < 8; pass++)
            {
                gen.Populate(s, set);
                var lines = gen.lines;
                int cut = -1;
                for (int i = 1; i < lines.Count && cut < 0; i++)
                {
                    int at = lines[i].startCharIdx;
                    if (at <= 1 || at >= s.Length || s[at - 1] == '\n') continue;
                    int first = SkipTags(s, at);
                    if (first >= s.Length) continue;
                    int prev = Back(s, at);
                    if (prev < 0) continue;
                    if (NoStart.IndexOf(s[first]) >= 0)
                    {
                        while (prev > 0 && NoStart.IndexOf(s[prev]) >= 0) { int q = Back(s, prev); if (q < 0) break; prev = q; }
                        int open = Back(s, prev);
                        if (open >= 0 && NoEnd.IndexOf(s[open]) >= 0) prev = open;
                        cut = prev;
                    }
                    else if (NoEnd.IndexOf(s[prev]) >= 0) cut = prev;
                    else if (Word(s[first]) && Word(s[prev]))
                    {
                        // 「×10」不要拆成「×1」「0」
                        while (true) { int q = Back(s, prev); if (q < 0 || !Word(s[q])) break; prev = q; }
                        cut = prev;
                    }
                    if (cut >= 0 && cut <= lines[i - 1].startCharIdx + 1) cut = -1; // 整行都是標點：不動
                }
                if (cut < 0) break;
                s = s.Insert(cut, "\n");
            }
            wrapped = s;
            return s;
        }

        static bool Word(char c) { return (c >= '0' && c <= '9') || c == '×' || c == '$'; }

        static int SkipTags(string s, int i)
        {
            while (i < s.Length && s[i] == '<') { int e = s.IndexOf('>', i); if (e < 0 || e - i > 24) break; i = e + 1; }
            return i;
        }

        /// <summary>前一個看得到的字；中間的 &lt;color&gt; 標籤跳過。遇到換行回傳 -1。</summary>
        static int Back(string s, int i)
        {
            i--;
            while (i >= 0 && s[i] == '>') { int b = s.LastIndexOf('<', i); if (b < 0 || i - b > 24) break; i = b - 1; }
            return i >= 0 && s[i] != '\n' ? i : -1;
        }
    }
}
