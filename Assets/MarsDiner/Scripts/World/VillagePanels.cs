using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>v0.67 露露的交換攤：每天幾格以物易物，每格一天換一次。</summary>
    public class BarterPanel : MonoBehaviour
    {
        public static bool IsOpen;
        int openFrame;
        VerticalLayoutGroup v;
        List<Village.Offer> offers;
        string said;

        public static void Open(Transform parent)
        {
            if (IsOpen) return;
            var go = new GameObject("BarterPanel");
            go.transform.SetParent(parent, false);
            go.AddComponent<BarterPanel>();
        }

        void Start()
        {
            IsOpen = true;
            openFrame = Time.frameCount;
            ShopScreen.WorldOpen = true;
            Sfx.Play("open");
            offers = Village.Today();
            said = Village.Blackout ? "「小聲一點……東西都在這裡，用摸的。」" : Village.Trades == 0 ? "「第一次來吧？左邊是我想要的，右邊是我給你的。公平吧！」" : "「來啦來啦！今天的東西，明天就不一樣了喔。」";
            var cv = Ui.MakeCanvas(transform, 45);
            var shade = Ui.Image(cv.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.88f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            v = Ui.CenterPanel(cv.transform, 840);
            Build();
        }

        void Build()
        {
            for (int i = v.transform.childCount - 1; i >= 0; i--)
            {
                var old = v.transform.GetChild(i).gameObject;
                old.SetActive(false); // 這一幀就先不排版
                Destroy(old);
            }
            Ui.Header(v.transform, "露露的交換攤", 28);
            var top = Ui.Row(v.transform, 14);
            var face = Ui.Image(top.transform, "portrait_you", null, false);
            face.sprite = Cinematic.PortraitOf("vil_lulu");
            face.preserveAspect = true;
            Ui.Size(face, 84, 84);
            Ui.Size(Ui.Label(top.transform, said + "\n<size=16><color=#9ab4cc>交情：" + Village.BondText + "　換過 " + Village.Trades + " 次</color></size>", 20), 690, 84);
            for (int i = 0; i < offers.Count; i++)
            {
                int idx = i;
                var o = offers[i];
                bool used = Village.Used(i), can = Village.CanTrade(i, o);
                var row = Ui.Row(v.transform, 10);
                Ui.Size(Ui.Label(row.transform, Ui.Key((i + 1).ToString()), 20, null, false, TextAnchor.MiddleCenter), 40, 52);
                Item(row.transform, o.Give, o.GiveN, "<size=15><color=" + (Village.Have(o.Give) >= o.GiveN ? "#8cff7a" : "#ff9a7a") + ">你有 " + Village.Have(o.Give) + "</color></size>", used);
                Ui.Size(Ui.Label(row.transform, "→", 26, used ? new Color(1, 1, 1, 0.3f) : Ui.Yellow, false, TextAnchor.MiddleCenter), 40, 52);
                Item(row.transform, o.Get, o.GetN, "", used);
                var b = Ui.Button(row.transform, used ? "明天再來" : "交換", () => Trade(idx), 20);
                Ui.Size(b, 130, 52);
                Ui.SetInteractable(b, can);
            }
            if (offers.Count == 0) Ui.Label(v.transform, "今天沒有東西可以換。", 20);
            Ui.Label(v.transform, "<size=14>每格每天換一次，隔天換一批。常來換，露露會拿出更好的東西。</size>", 14, new Color(1, 1, 1, 0.7f), true, TextAnchor.MiddleCenter);
            Ui.Button(v.transform, "離開（ESC）", Close, 20, true);
        }

        static void Item(Transform row, string id, int n, string extra, bool faded)
        {
            var ic = Ui.Image(row, WorldOverlays.IconOf(id), faded ? new Color(1, 1, 1, 0.35f) : (Color?)null, false);
            ic.preserveAspect = true;
            Ui.Size(ic, 44, 44);
            Ui.Size(Ui.Label(row, Village.NameOf(id) + " ×" + n + (extra == "" ? "" : "\n" + extra), 19, faded ? new Color(1, 1, 1, 0.35f) : (Color?)null, false, TextAnchor.MiddleLeft), 200, 52);
        }

        void Trade(int i)
        {
            if (i >= offers.Count) return;
            var o = offers[i];
            if (!Village.CanTrade(i, o)) { Sfx.Play("close", 0.7f, 0.7f); return; }
            int before = Village.Slots;
            Village.Trade(i, o);
            said = Village.Slots > before ? "「欸，你很常來耶！明天開始我多擺一格給你！」" : Village.Pick(new[] { "「成交！" + Village.NameOf(o.Give) + "是我的了！」", "「哇，這個好漂亮！……不可以反悔喔！」", "「你下次還要來喔！」" });
            Build();
        }

        void Update()
        {
            if (Time.frameCount == openFrame) return;
            if (Keys.EscPressed || Keys.UsePressed) { Close(); return; }
            int n = Keys.NumberPressed;
            if (n >= 1 && n <= offers.Count) Trade(n - 1);
        }

        void Close()
        {
            Menus.ClosedFrame = Time.frameCount;
            Sfx.Play("close");
            Destroy(gameObject);
        }

        void OnDestroy() { IsOpen = false; ShopScreen.WorldOpen = false; }
    }

    /// <summary>
    /// v0.67 符文石碑的小謎題：
    /// 0 光＝記住結晶亮的順序（3、4、5 顆） 1 水＝3×3 引水，碰一格上下左右也會變 2 心＝圈圈縮到底的瞬間按下去（1.2 秒一拍）。
    /// 答錯不會失敗，可以一直試；ESC 離開。
    /// </summary>
    public class RunePuzzle : MonoBehaviour
    {
        public static bool IsOpen;
        int kind, openFrame;
        Action solved;
        RectTransform area;
        Text info;
        bool done;

        static readonly string[] Titles = { "光之符文", "水之符文", "心之符文" };
        static readonly string[] Helps =
        {
            "看結晶亮的順序，再照順序點一次。（滑鼠，或數字鍵 1～4）",
            "碰一格，上下左右也會跟著變。讓九格都有水。（滑鼠，或方向鍵＋空白鍵）",
            "外圈縮到和內圈一樣大的瞬間，按空白鍵或滑鼠左鍵。跟上 6 次心跳。",
        };

        public static void Open(Transform parent, int kind, Action solved)
        {
            if (IsOpen) return;
            var go = new GameObject("RunePuzzle");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<RunePuzzle>();
            p.kind = kind;
            p.solved = solved;
        }

        void Start()
        {
            IsOpen = true;
            openFrame = Time.frameCount;
            ShopScreen.WorldOpen = true;
            Sfx.Play("open");
            var cv = Ui.MakeCanvas(transform, 45);
            var shade = Ui.Image(cv.transform, "ui_white", new Color(0.02f, 0.03f, 0.08f, 0.88f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var v = Ui.CenterPanel(cv.transform, 640);
            Ui.Header(v.transform, Titles[kind], 28);
            Ui.Label(v.transform, Helps[kind], 18, null, true, TextAnchor.MiddleCenter);
            var img = Ui.Image(v.transform, "ui_white", GameState.Hex("#141a30"));
            Ui.Size(img, -1, 360);
            area = img.rectTransform;
            info = Ui.Label(v.transform, "", 20, Ui.Yellow, true, TextAnchor.MiddleCenter);
            Ui.Size(info, -1, 30);
            Ui.Button(v.transform, "先離開（ESC）", Close, 18, true);
            if (kind < 2) Pic("rune_" + kind, new Vector2(-250, 130), new Vector2(56, 56), new Color(0.71f, 1f, 0.94f, 0.9f));
            if (kind == 0) StartLight(); else if (kind == 1) StartWater(); else StartHeart();
        }

        Image Pic(string sprite, Vector2 pos, Vector2 size, Color c)
        {
            var i = Ui.Image(area, sprite, c, false);
            i.preserveAspect = false;
            Ui.Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            return i;
        }

        void Update()
        {
            if (done && kind == 1) PaintWater(); // 解開後把最後一格也染上顏色
            if (done || Time.frameCount == openFrame) return;
            if (Keys.EscPressed) { Close(); return; }
            if (kind == 0) UpdateLight(); else if (kind == 1) UpdateWater(); else UpdateHeart();
        }

        void Win()
        {
            if (done) return;
            done = true;
            info.text = "符文亮起來了！";
            Sfx.Play("goal");
            StartCoroutine(WinRoutine());
        }

        System.Collections.IEnumerator WinRoutine()
        {
            yield return new WaitForSeconds(0.9f);
            var s = solved;
            Close();
            if (s != null) s();
        }

        // ---------------------------------------------------------------- 光：記順序
        static readonly string[] LightCols = { "#5fe8d4", "#ff8fc0", "#ffd24a", "#a98bff" };
        static readonly int[] Rounds = { 3, 4, 5 };
        readonly Image[] gem = new Image[4];
        readonly float[] flash = new float[4];
        readonly List<int> seq = new List<int>();
        int round, showAt, inputAt;
        float showT;
        bool showing;

        void StartLight()
        {
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var b = Ui.Button(area, "", () => Press(k));
                Destroy(b.GetComponent<LayoutElement>());
                b.transition = Selectable.Transition.None;
                gem[i] = b.GetComponent<Image>();
                gem[i].sprite = Art.UiSprite("ui_white");
                var rt = gem[i].rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(i == 0 || i == 3 ? (i == 0 ? -170 : 170) : (i == 1 ? -60 : 60), i == 0 || i == 3 ? -20 : 30);
                rt.sizeDelta = new Vector2(78, 78);
                rt.localRotation = Quaternion.Euler(0, 0, 45);
                var n = Ui.Label(area, (i + 1).ToString(), 18, new Color(1, 1, 1, 0.6f), false, TextAnchor.MiddleCenter);
                Ui.Place(n.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), rt.anchoredPosition + new Vector2(0, -78), new Vector2(40, 24));
            }
            NewRound(0);
        }

        void NewRound(int r)
        {
            round = r;
            seq.Clear();
            for (int i = 0; i < Rounds[r]; i++)
            {
                int n = UnityEngine.Random.Range(0, 4);
                if (i > 0 && n == seq[i - 1]) n = (n + 1 + UnityEngine.Random.Range(0, 3)) % 4; // 不連續亮同一顆，比較好認
                seq.Add(n);
            }
            Show();
        }

        void Show() { showing = true; showAt = 0; showT = 0.9f; inputAt = 0; info.text = "第 " + (round + 1) + "／3 段　仔細看……"; }

        void Beep(int i) { flash[i] = 1f; Sfx.Play("ding", 0.6f, 0.6f + i * 0.2f, 0f); }

        void UpdateLight()
        {
            if (showing)
            {
                showT -= Time.deltaTime;
                if (showT <= 0)
                {
                    if (showAt < seq.Count) { Beep(seq[showAt++]); showT = 0.62f; }
                    else { showing = false; info.text = "第 " + (round + 1) + "／3 段　換你了！（0／" + seq.Count + "）"; }
                }
            }
            else
            {
                int n = Keys.NumberPressed;
                if (n >= 1 && n <= 4) Press(n - 1);
            }
            for (int i = 0; i < 4; i++)
            {
                flash[i] = Mathf.Max(0, flash[i] - Time.deltaTime * 2.4f);
                var c = GameState.Hex(LightCols[i]);
                gem[i].color = Color.Lerp(new Color(c.r * 0.32f, c.g * 0.32f, c.b * 0.36f), Color.Lerp(c, Color.white, 0.35f), Mathf.Clamp01(flash[i] * 1.6f));
                gem[i].rectTransform.localScale = Vector3.one * (1f + 0.16f * flash[i]);
            }
        }

        void Press(int i)
        {
            if (showing || done || Time.frameCount == openFrame) return;
            if (seq[inputAt] != i)
            {
                flash[i] = 0.4f;
                Sfx.Play("close", 0.8f, 0.6f);
                Show();
                info.text = "順序不對，再看一次！";
                showT = 1.3f;
                return;
            }
            Beep(i);
            inputAt++;
            info.text = "第 " + (round + 1) + "／3 段　換你了！（" + inputAt + "／" + seq.Count + "）";
            if (inputAt < seq.Count) return;
            if (round + 1 >= Rounds.Length) { Win(); return; }
            NewRound(round + 1);
            showT = 1.4f;
        }

        // ---------------------------------------------------------------- 水：3×3 關燈
        readonly bool[] cell = new bool[9];
        readonly bool[] start = new bool[9];
        readonly Image[] cellImg = new Image[9];
        Image cur;
        int cx = 1, cy = 1, moves;

        void StartWater()
        {
            for (int i = 0; i < 9; i++) cell[i] = true;
            // 從「解開」的盤面往回按 4 格：一定解得開，而且最多 4 步
            foreach (var k in Enumerable.Range(0, 9).OrderBy(x => UnityEngine.Random.value).Take(4)) Flip(k);
            Array.Copy(cell, start, 9);
            cur = Pic("ui_white", Vector2.zero, new Vector2(108, 108), new Color(1, 0.82f, 0.29f, 0.9f));
            for (int i = 0; i < 9; i++)
            {
                int k = i;
                var b = Ui.Button(area, "", () => { cx = k % 3; cy = k / 3; Touch(k); });
                Destroy(b.GetComponent<LayoutElement>());
                b.transition = Selectable.Transition.None;
                cellImg[i] = b.GetComponent<Image>();
                cellImg[i].sprite = Art.UiSprite("ui_white");
                Ui.Place(cellImg[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i % 3 - 1) * 110, (1 - i / 3) * 110), new Vector2(98, 98));
            }
            var r = Ui.Button(area, "重來", () => { Array.Copy(start, cell, 9); moves = 0; Sfx.Play("click"); }, 18);
            Destroy(r.GetComponent<LayoutElement>());
            Ui.Place((RectTransform)r.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-12, 12), new Vector2(90, 44));
        }

        void Flip(int k)
        {
            int x = k % 3, y = k / 3;
            cell[k] = !cell[k];
            if (x > 0) cell[k - 1] = !cell[k - 1];
            if (x < 2) cell[k + 1] = !cell[k + 1];
            if (y > 0) cell[k - 3] = !cell[k - 3];
            if (y < 2) cell[k + 3] = !cell[k + 3];
        }

        void Touch(int k)
        {
            if (done || Time.frameCount == openFrame) return;
            Flip(k);
            moves++;
            Sfx.Play("water", 0.7f, 1.2f);
        }

        bool heldX, heldY;
        void UpdateWater()
        {
            int dx = (Keys.Right ? 1 : 0) - (Keys.Left ? 1 : 0), dy = (Keys.Down ? 1 : 0) - (Keys.Up ? 1 : 0);
            if (dx != 0 && !heldX) cx = Mathf.Clamp(cx + dx, 0, 2);
            if (dy != 0 && !heldY) cy = Mathf.Clamp(cy + dy, 0, 2);
            heldX = dx != 0; heldY = dy != 0;
            if (Keys.ActionPressed) Touch(cy * 3 + cx);
            cur.rectTransform.anchoredPosition = new Vector2((cx - 1) * 110, (1 - cy) * 110);
            PaintWater();
            info.text = "有水的格子 " + cell.Count(c => c) + "／9　　碰了 " + moves + " 次";
            if (cell.All(c => c)) Win();
        }

        void PaintWater()
        {
            for (int i = 0; i < 9; i++)
            {
                var on = Color.Lerp(GameState.Hex("#3fb8ff"), GameState.Hex("#7dffe0"), 0.5f + 0.5f * Mathf.Sin(Time.time * 2f + i));
                cellImg[i].color = Color.Lerp(cellImg[i].color, cell[i] ? on : GameState.Hex("#2a3254"), Time.deltaTime * 12f);
            }
        }

        // ---------------------------------------------------------------- 心：跟上心跳
        const float BEAT = 1.22f, WINDOW = 0.2f; // 7.3 秒的六分之一
        const int NEED = 6;
        Image ring, core;
        readonly Image[] pips = new Image[NEED];
        float beatT = -1f, pop;
        int hits, lastBeat = -1;

        void StartHeart()
        {
            ring = Pic("rune_ring", Vector2.zero, new Vector2(120, 120), Color.white);
            Pic("rune_ring", new Vector2(0, 20), new Vector2(120, 120), new Color(1, 1, 1, 0.55f));
            core = Pic("rune_2", new Vector2(0, 20), new Vector2(76, 76), GameState.Hex("#ff8fc0"));
            for (int i = 0; i < NEED; i++) pips[i] = Pic("ui_white", new Vector2((i - (NEED - 1) / 2f) * 34, -154), new Vector2(22, 12), Color.gray);
            info.text = "先聽一下節奏……";
        }

        void UpdateHeart()
        {
            beatT += Time.deltaTime;
            int b = Mathf.FloorToInt(beatT / BEAT);
            float ph = beatT / BEAT - b; // 0 → 1，1 就是心跳
            int nearest = Mathf.RoundToInt(beatT / BEAT);
            float off = beatT - nearest * BEAT;
            float k = beatT < 0 ? 1f : ph;
            ring.rectTransform.anchoredPosition = new Vector2(0, 20);
            ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(330f, 120f, k);
            ring.color = new Color(1f, 0.82f, 0.29f, Mathf.Lerp(0.15f, 1f, k));
            int beats = Mathf.FloorToInt(beatT / BEAT);
            if (beats != lastBeat && beatT >= 0) { lastBeat = beats; pop = 1f; Sfx.Play("dig", 0.8f, 0.55f, 0f); }
            pop = Mathf.Max(0, pop - Time.deltaTime * 4f);
            core.rectTransform.localScale = Vector3.one * (1f + 0.25f * pop);
            bool press = Keys.ActionPressed || Keys.MouseDown || Keys.UsePressed;
            if (press && nearest >= 1)
            {
                if (Mathf.Abs(off) <= WINDOW)
                {
                    if (nearest != hitBeat) { hitBeat = nearest; hits++; Sfx.Play("ding", 0.6f, 0.8f + hits * 0.08f, 0f); info.text = "對上了！"; }
                }
                else { hits = Mathf.Max(0, hits - 1); Sfx.Play("close", 0.6f, 0.7f); info.text = off < 0 ? "太早了，等它縮到底。" : "太晚了一點點。"; }
            }
            for (int i = 0; i < NEED; i++) pips[i].color = i < hits ? GameState.Hex("#ff8fc0") : new Color(1, 1, 1, 0.18f);
            if (hits >= NEED) Win();
        }
        int hitBeat = -1;

        void Close()
        {
            Menus.ClosedFrame = Time.frameCount;
            Destroy(gameObject);
        }

        void OnDestroy() { IsOpen = false; ShopScreen.WorldOpen = false; }
    }
}
