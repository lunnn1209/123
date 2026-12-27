using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    public enum CardKind { ChapterStart, ChapterEnd, Heart }

    /// <summary>對話裡的一張過場卡片（Line.Card 有值時，對話框改播這張卡片）。</summary>
    public class CardSpec
    {
        public CardKind Kind;
        public int Chapter, Hearts;
        public string Kicker, Title, Sub, Footer;
        public string[] Speakers;
    }

    /// <summary>一段居民心事件。Lines 裡開頭是「N:」的是旁白，其他都是那位居民說的話。</summary>
    public class HeartEvent
    {
        public int Hearts;
        /// <summary>v0.72：什麼時候才看得到（null＝隨時）。照任務進度，不照章節，才不會提早講出還沒發生的事。</summary>
        public System.Func<bool> Need;
        public string Title, Keepsake;
        public string[] Lines;
    }

    /// <summary>
    /// 章節過場＋居民心事件（v0.43，吸引力改造第 5 項）。
    /// 章節開頭：黑邊電影框、章名、一句引子、這章登場人物的大頭像一個個滑上來。
    /// 章節結尾：「第 N 章　完」、這章的回顧、下一章預告。
    /// 心事件：居民信任 2／5／8 顆心各一段劇情，開頭有粉紅色的心事件卡片。
    /// </summary>
    public static class Cinematic
    {
        public static readonly string[] Taglines =
        {
            "",
            "赤岩平原上，只有你和一台廚房機器人。",
            "人來了。接下來，要讓大家活下去。",
            "地底深處，有什麼東西在呼喚。",
            "全太陽系最挑剔的舌頭，要來了。",
            "岩床之下，有一顆跳動的心。",
            "地平線的另一頭，還有別的地方。",
            "我們不是火星唯一的住民。",
            "太陽系最高的火山，正在甦醒。",
            "聽說，這場沙暴會吹上一整個火星年。",
            "地球和火星，終於坐上同一張桌子。",
        };

        static readonly string[] Numerals = { "零", "一", "二", "三", "四", "五", "六", "七", "八", "九", "十" };

        public static Sprite PortraitOf(string speaker)
        {
            string[] sp;
            if (speaker == null || !StoryData.Speakers.TryGetValue(speaker, out sp)) return Art.IconSprite("portrait_you");
            return sp[1].StartsWith("World/") ? WorldArt.Get(sp[1].Substring(6)) : Art.IconSprite(sp[1]);
        }

        /// <summary>這章登場的角色（任務對話裡說過話的人，最多 4 位）。</summary>
        static string[] CastOf(int ch)
        {
            var list = new List<string>();
            if (ch == 1) list.Add("you");
            foreach (var q in StoryData.Quests.Where(x => x.Chapter == ch))
                foreach (var arr in new[] { q.Intro, q.Done })
                    if (arr != null)
                        foreach (var l in arr)
                            if (l.Speaker != null && l.Speaker != "you" && !list.Contains(l.Speaker) && !Walkon(l.Speaker)) list.Add(l.Speaker); // v0.81：路人客人不上主角卡
            return list.Take(4).ToArray();
        }

        static bool Walkon(string s) { string[] v; return StoryData.Speakers.TryGetValue(s, out v) && v[1].StartsWith("cust_"); }

        static string ChapterTitle(int ch)
        {
            var n = StoryData.ChapterNames[ch];
            int sp = n.IndexOf('　');
            return sp >= 0 ? n.Substring(sp + 1) : n;
        }

        public static Line ChapterStart(int ch)
        {
            return new Line
            {
                Card = new CardSpec
                {
                    Kind = CardKind.ChapterStart, Chapter = ch,
                    Kicker = "第" + Numerals[Mathf.Clamp(ch, 0, 10)] + "章",
                    Title = ChapterTitle(ch),
                    Sub = ch < Taglines.Length ? Taglines[ch] : "",
                    Speakers = CastOf(ch),
                },
            };
        }

        public static Line ChapterEnd(int ch)
        {
            int next = ch + 1;
            bool hasNext = next < StoryData.ChapterNames.Length && StoryData.Quests.Any(q => q.Chapter == next);
            int residents = TownsfolkData.All.Count(d => GameState.Flag("town_met_" + d.Id) > 0);
            return new Line
            {
                Card = new CardSpec
                {
                    Kind = CardKind.ChapterEnd, Chapter = ch,
                    Kicker = "第" + Numerals[Mathf.Clamp(ch, 0, 10)] + "章　完",
                    Title = ChapterTitle(ch),
                    Sub = "第 " + GameState.Day + " 個火星日　｜　" + Goals.ColonyName + " Lv." + Goals.Level + "　｜　認識的居民 " + residents + " 人　｜　生物圖鑑 " + Bestiary.KnownCount + "/" + Bestiary.All.Length,
                    Footer = hasNext ? "下一章：" + ChapterTitle(next) + "　—　" + Taglines[Mathf.Min(next, Taglines.Length - 1)] : "",
                    Speakers = CastOf(ch),
                },
            };
        }

        public static Line HeartCard(TownsfolkDef def, int hearts, string title)
        {
            return new Line
            {
                Card = new CardSpec
                {
                    Kind = CardKind.Heart, Hearts = hearts,
                    Kicker = "信任事件　信任 " + hearts,
                    Title = "〈" + title + "〉",
                    Sub = def.Title + "・" + def.Name,
                    Speakers = new[] { "town_" + def.Id },
                },
            };
        }
    }

    /// <summary>播放一張過場卡片：動畫播完後按空白鍵／點一下繼續。</summary>
    public class CinematicCard : MonoBehaviour
    {
        CardSpec spec;
        Action done;
        bool canClose, closing;
        float opened;

        public static GameObject Spawn(Transform parent, CardSpec spec, Action done)
        {
            var go = new GameObject("CinematicCard", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Ui.Stretch((RectTransform)go.transform);
            var c = go.AddComponent<CinematicCard>();
            c.spec = spec;
            c.done = done;
            return go;
        }

        void Start()
        {
            opened = Time.unscaledTime;
            StartCoroutine(spec.Kind == CardKind.Heart ? PlayHeart() : PlayChapter());
        }

        Image Solid(Color c)
        {
            var img = Ui.Image(transform, "ui_white", c);
            img.sprite = null;
            img.raycastTarget = true;
            return img;
        }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }

        static float Ease(float k) { k = Mathf.Clamp01(k); return 1f - (1f - k) * (1f - k) * (1f - k); }

        Text Label(string text, int size, Color c, Vector2 pos, Vector2 sizeBox)
        {
            var l = Ui.Label(transform, text, size, c, false, TextAnchor.MiddleCenter);
            Ui.Place(l.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, sizeBox);
            l.color = new Color(c.r, c.g, c.b, 0);
            return l;
        }

        static IEnumerator FadeIn(Graphic g, float dur, float alpha = 1f)
        {
            var c = g.color;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime) { g.color = new Color(c.r, c.g, c.b, alpha * t / dur); yield return null; }
            g.color = new Color(c.r, c.g, c.b, alpha);
        }

        RectTransform Portrait(string speaker, Vector2 pos, float size)
        {
            var frame = Ui.Image(transform, "ui_header");
            Ui.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var p = Ui.Image(frame.transform, "portrait_you", null, false);
            p.sprite = Cinematic.PortraitOf(speaker);
            p.preserveAspect = true;
            Ui.Stretch(p.rectTransform, 8, 8, 8, 8);
            return frame.rectTransform;
        }

        IEnumerator PlayChapter()
        {
            bool end = spec.Kind == CardKind.ChapterEnd;
            var bg = Solid(new Color(0.02f, 0.02f, 0.05f, 0));
            Ui.Stretch(bg.rectTransform);
            // 電影黑邊
            var top = Solid(Color.black);
            var bot = Solid(Color.black);
            Ui.Place(top.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 90), new Vector2(3000, 90));
            Ui.Place(bot.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -90), new Vector2(3000, 90));
            Sfx.Play(end ? "levelup" : "open", 0.9f);
            for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                float k = Ease(t / 0.5f);
                bg.color = new Color(0.02f, 0.02f, 0.05f, 0.985f * k);
                top.rectTransform.anchoredPosition = new Vector2(0, Mathf.Lerp(90, 0, k));
                bot.rectTransform.anchoredPosition = new Vector2(0, Mathf.Lerp(-90, 0, k));
                yield return null;
            }
            // 一條橫線往兩邊展開
            var line = Solid(new Color(Ui.Cyan.r, Ui.Cyan.g, Ui.Cyan.b, 0.8f));
            line.raycastTarget = false;
            Ui.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(0, 3));
            var kick = Label(spec.Kicker, 30, end ? Ui.Yellow : Ui.Cyan, new Vector2(0, 160), new Vector2(900, 50));
            for (float t = 0; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                line.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(0, 760, Ease(t / 0.4f)), 3);
                kick.color = new Color(kick.color.r, kick.color.g, kick.color.b, t / 0.4f);
                yield return null;
            }
            var title = Label(spec.Title, 64, end ? Color.white : Ui.Yellow, new Vector2(0, 70), new Vector2(1100, 90));
            Ui.Outline(title, Color.black, 3);
            yield return FadeIn(title, 0.5f);
            Sfx.Play("quest", 0.7f);
            var sub = Label(spec.Sub, end ? 20 : 26, new Color(1, 1, 1, 1), new Vector2(0, 5), new Vector2(1180, 40));
            yield return FadeIn(sub, 0.5f, 0.85f);

            // 這章的人物一個個滑上來
            var cast = spec.Speakers ?? new string[0];
            float size = 138, gap = 22;
            float x0 = -(cast.Length - 1) * (size + gap) / 2f;
            for (int i = 0; i < cast.Length; i++)
            {
                var rt = Portrait(cast[i], new Vector2(x0 + i * (size + gap), -260), size);
                var target = new Vector2(x0 + i * (size + gap), -120);
                Sfx.Play("click", 0.6f, 1f + i * 0.1f);
                for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
                {
                    rt.anchoredPosition = Vector2.Lerp(new Vector2(target.x, -260), target, Ease(t / 0.3f));
                    yield return null;
                }
                rt.anchoredPosition = target;
                yield return Wait(0.08f);
            }
            if (!string.IsNullOrEmpty(spec.Footer))
            {
                var foot = Label(spec.Footer, 20, Ui.Cyan, new Vector2(0, -228), new Vector2(1180, 34));
                yield return FadeIn(foot, 0.4f);
            }
            Hint();
        }

        IEnumerator PlayHeart()
        {
            var bg = Solid(new Color(0.12f, 0.03f, 0.08f, 0));
            Ui.Stretch(bg.rectTransform);
            for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime) { bg.color = new Color(0.12f, 0.03f, 0.08f, 0.985f * t / 0.35f); yield return null; }
            bg.color = new Color(0.12f, 0.03f, 0.08f, 0.985f);
            Sfx.Play("goal", 0.8f, 1.1f);

            var who = spec.Speakers != null && spec.Speakers.Length > 0 ? spec.Speakers[0] : null;
            var rt = Portrait(who, new Vector2(-640, 20), 300);
            for (float t = 0; t < 0.45f; t += Time.unscaledDeltaTime)
            {
                rt.anchoredPosition = Vector2.Lerp(new Vector2(-640, 20), new Vector2(-300, 20), Ease(t / 0.45f));
                yield return null;
            }
            rt.anchoredPosition = new Vector2(-300, 20);

            var pink = new Color(1f, 0.55f, 0.72f);
            var kick = Label(spec.Kicker, 26, pink, new Vector2(170, 120), new Vector2(560, 40));
            yield return FadeIn(kick, 0.3f);
            var title = Label(spec.Title, 50, Ui.Yellow, new Vector2(170, 60), new Vector2(620, 70));
            Ui.Outline(title, Color.black, 3);
            yield return FadeIn(title, 0.4f);
            var sub = Label(spec.Sub, 22, Color.white, new Vector2(170, 10), new Vector2(560, 34));
            yield return FadeIn(sub, 0.3f, 0.85f);

            // 心形：這次的信任數一顆顆亮起
            var hearts = new List<Image>();
            const int max = TownsfolkData.MaxHearts;
            float w = 34, g2 = 8, hx0 = 170 - (max - 1) * (w + g2) / 2f;
            for (int i = 0; i < max; i++)
            {
                var h = Ui.Image(transform, "ui_heart", new Color(1, 1, 1, 0.18f), false);
                Ui.Place(h.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(hx0 + i * (w + g2), -50), new Vector2(w, w * 8f / 9f));
                hearts.Add(h);
            }
            for (int i = 0; i < Mathf.Min(spec.Hearts, max); i++)
            {
                yield return Wait(0.09f);
                hearts[i].color = Color.white;
                hearts[i].rectTransform.localScale = Vector3.one * 1.3f;
                StartCoroutine(Shrink(hearts[i].rectTransform));
                Sfx.Play("coin", 0.5f, 1f + i * 0.06f);
            }
            Hint();
        }

        static IEnumerator Shrink(RectTransform rt)
        {
            for (float t = 0; t < 0.2f; t += Time.unscaledDeltaTime) { rt.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, t / 0.2f); yield return null; }
            rt.localScale = Vector3.one;
        }

        void Hint()
        {
            var l = Ui.Label(transform, "<color=#8a93a8>" + Ui.Key("空白鍵") + " 或點一下繼續</color>", 16, null, false, TextAnchor.MiddleCenter);
            Ui.Place(l.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(600, 30));
            canClose = true;
        }

        void Update()
        {
            if (closing || Time.unscaledTime - opened < 0.3f) return;
            bool press = Keys.ActionPressed || Keys.UsePressed || Keys.ConfirmPressed || Keys.MouseDown;
            if (!press) return;
            if (!canClose) return;
            closing = true;
            var d = done;
            Destroy(gameObject);
            if (d != null) d();
        }
    }
}
