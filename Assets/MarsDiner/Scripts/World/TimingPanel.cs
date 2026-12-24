using System;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.69 對準小遊戲（挖零件、修太陽能板、補管線、開空投艙共用）：
    /// 亮條來回跑，跑進綠色區的時候按空白鍵／E／滑鼠左鍵。正中間的金色是「完美」，完美越多獎勵越好。
    /// 沒對準不會失敗，只是那一下要重來；ESC 可以先離開。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class TimingPanel : MonoBehaviour
    {
        public static bool IsOpen;
        const float BarW = 520f, BarH = 46f;

        string title, tip;
        int need, hits, perfect, openFrame;
        float speed, pos, dir = 1f, zone = 0.5f, width = 0.2f, flash, doneT = -1f;
        bool missed;
        Action<int> done;
        RectTransform marker, zoneRt, goldRt;
        Image barBg;
        Text info;

        /// <summary>need＝要對準幾次；done 收到「完美」的次數。</summary>
        public static void Open(Transform parent, string title, string tip, int need, float speed, Action<int> done)
        {
            if (IsOpen) return;
            var go = new GameObject("TimingPanel");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<TimingPanel>();
            p.title = title;
            p.tip = tip;
            p.need = need;
            p.speed = speed;
            p.done = done;
        }

        void Start()
        {
            IsOpen = true;
            openFrame = Time.frameCount;
            ShopScreen.WorldOpen = true;
            Sfx.Play("open", 0.7f);
            var cv = Ui.MakeCanvas(transform, 45);
            var shade = Ui.Image(cv.transform, "ui_white", new Color(0.02f, 0.03f, 0.08f, 0.55f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var v = Ui.CenterPanel(cv.transform, 600);
            Ui.Header(v.transform, title, 26);
            Ui.Label(v.transform, tip, 18, null, true, TextAnchor.MiddleCenter);
            var area = Ui.Image(v.transform, "ui_white", new Color(0, 0, 0, 0));
            Ui.Size(area, -1, 84);
            barBg = Plain(area.transform, GameState.Hex("#141a30"));
            Ui.Place(barBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(BarW, BarH));
            var z = Plain(barBg.transform, new Color(0.3f, 0.9f, 0.45f, 0.75f));
            zoneRt = z.rectTransform;
            var g = Plain(barBg.transform, GameState.Hex("#ffd24a"));
            goldRt = g.rectTransform;
            var m = Plain(barBg.transform, Color.white);
            marker = m.rectTransform;
            Ui.Place(marker, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, BarH + 22));
            info = Ui.Label(v.transform, "", 20, Ui.Yellow, true, TextAnchor.MiddleCenter);
            Ui.Size(info, -1, 28);
            Ui.Label(v.transform, "<color=#8a93a8>" + Ui.Key("空白鍵") + " 或點滑鼠對準　" + Ui.Key("ESC") + " 先離開</color>", 16, null, false, TextAnchor.MiddleCenter);
            NewZone();
            Refresh();
        }

        static Image Plain(Transform parent, Color c)
        {
            var i = Ui.Image(parent, "ui_white", c);
            i.raycastTarget = false;
            return i;
        }

        void NewZone()
        {
            float old = zone;
            for (int k = 0; k < 20 && Mathf.Abs(zone - old) < 0.22f; k++) zone = UnityEngine.Random.Range(0.14f, 0.86f);
            Ui.Place(zoneRt, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(zone * BarW, 0), new Vector2(width * BarW, BarH));
            Ui.Place(goldRt, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(zone * BarW, 0), new Vector2(width * BarW * 0.32f, BarH));
        }

        void Refresh()
        {
            info.text = hits >= need ? "完成！" + (perfect == need ? "全部完美！" : "")
                : (missed ? "<color=#ff8a7a>沒對準，再一次！</color>　" : "") + hits + "／" + need + (perfect > 0 ? "　完美 ×" + perfect : "");
        }

        void Update()
        {
            if (doneT >= 0)
            {
                doneT -= Time.unscaledDeltaTime;
                if (doneT >= 0) return;
                var d = done;
                Close();
                if (d != null) d(perfect);
                return;
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            flash = Mathf.Max(0, flash - dt * 4f);
            barBg.color = Color.Lerp(GameState.Hex("#141a30"), GameState.Hex("#7a2a2a"), flash);
            pos += dir * speed * dt;
            if (pos >= 1f) { pos = 1f; dir = -1f; }
            else if (pos <= 0f) { pos = 0f; dir = 1f; }
            marker.anchoredPosition = new Vector2(pos * BarW, 0);
            if (Time.frameCount == openFrame) return;
            if (Keys.EscPressed) { Close(); return; }
            if (Keys.ActionPressed || Keys.UsePressed || Keys.MouseDown) Press();
        }

        void Press()
        {
            float d = Mathf.Abs(pos - zone);
            if (d > width * 0.5f + 0.008f)
            {
                missed = true;
                flash = 1f;
                Sfx.Play("angry", 0.4f, 1.3f);
                Refresh();
                return;
            }
            missed = false;
            hits++;
            bool gold = d <= width * 0.16f + 0.006f;
            if (gold) perfect++;
            Sfx.Play(gold ? "goal" : "ding", 0.7f, 1f + hits * 0.1f);
            Refresh();
            if (hits >= need) { doneT = 0.45f; return; }
            speed *= 1.16f;
            width = Mathf.Max(0.12f, width * 0.88f);
            NewZone();
        }

        void Close()
        {
            Menus.ClosedFrame = Time.frameCount;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            IsOpen = false;
            ShopScreen.WorldOpen = false;
        }
    }
}
