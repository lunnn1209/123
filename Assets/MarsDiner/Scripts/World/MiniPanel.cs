using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.73 小遊戲共用的面板：半透明底、標題、說明、中間的遊戲區、一行提示。
    /// 子類別只要畫遊戲區（Build）和每一幀的玩法（Tick），完成時呼叫 Win。ESC 都可以先離開。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public abstract class MiniPanel : MonoBehaviour
    {
        public static bool AnyOpen;
        static MiniPanel open;

        /// <summary>（除錯）直接過關：選單的 Warp To Next Field Spot 會用。</summary>
        public static bool DebugWin()
        {
            if (!AnyOpen || open == null) return false;
            open.Win("（除錯）過關");
            return true;
        }

        protected VerticalLayoutGroup box;
        protected RectTransform area;
        protected Text info;
        protected int kind;
        Action done;
        int openFrame;
        float doneT = -1f;

        protected abstract string Title { get; }
        protected abstract string Tip { get; }
        protected abstract string KeysText { get; }
        protected virtual float Width { get { return 640f; } }
        protected abstract float AreaHeight { get; }
        protected abstract void Build();
        protected abstract void Tick(float dt);
        protected bool Won { get { return doneT >= 0; } }

        /// <summary>開一個小遊戲；setup 在開始前把題目塞進去。</summary>
        protected static T Make<T>(Transform parent, int kind, Action done) where T : MiniPanel
        {
            if (AnyOpen) return null;
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<T>();
            p.kind = kind;
            p.done = done;
            AnyOpen = true;
            open = p;
            return p;
        }

        void Start()
        {
            openFrame = Time.frameCount;
            ShopScreen.WorldOpen = true;
            Sfx.Play("open", 0.8f);
            var cv = Ui.MakeCanvas(transform, 45);
            var shade = Ui.Image(cv.transform, "ui_white", new Color(0.02f, 0.03f, 0.08f, 0.85f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            box = Ui.CenterPanel(cv.transform, Width);
            box.spacing = 9f;
            Ui.Header(box.transform, Title, 26);
            Ui.Label(box.transform, Tip, 18, null, true, TextAnchor.MiddleCenter);
            var img = Ui.Image(box.transform, "ui_white", GameState.Hex("#141a30"));
            Ui.Size(img, -1, AreaHeight);
            area = img.rectTransform;
            info = Ui.Label(box.transform, "", 20, Ui.Yellow, true, TextAnchor.MiddleCenter);
            Ui.Size(info, -1, 28);
            Build();
            Ui.Label(box.transform, "<color=#8a93a8>" + KeysText + "　" + Ui.Key("ESC") + " 先離開</color>", 16, null, false, TextAnchor.MiddleCenter);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            if (doneT >= 0)
            {
                Tick(dt);
                doneT -= dt;
                if (doneT >= 0) return;
                var d = done;
                Close();
                if (d != null) d();
                return;
            }
            if (Time.frameCount == openFrame) return;
            if (Keys.EscPressed) { Close(); return; }
            Tick(dt);
        }

        protected void Win(string msg, float wait = 1f)
        {
            if (doneT >= 0) return;
            info.text = msg;
            Sfx.Play("goal");
            doneT = wait;
        }

        void Close()
        {
            Menus.ClosedFrame = Time.frameCount;
            Destroy(gameObject);
        }

        void OnDestroy() { AnyOpen = false; ShopScreen.WorldOpen = false; }

        // ---------------------------------------------------------------- 畫圖

        /// <summary>遊戲區裡的一張圖（座標從正中間算）。</summary>
        protected Image Pic(Transform parent, string sprite, Vector2 pos, Vector2 size, Color c, bool click = false)
        {
            var i = Ui.Image(parent, sprite, c, false);
            i.preserveAspect = false;
            i.raycastTarget = click;
            Ui.Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            return i;
        }

        protected static void OnClick(Image i, Action act)
        {
            i.raycastTarget = true;
            var b = i.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            var nav = new Navigation();
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            b.onClick.AddListener(() => act());
        }

        // ---------------------------------------------------------------- 方向鍵選東西

        bool held;
        /// <summary>按下方向鍵的那一下（放開之前只算一次）；沒有就是 (0,0)。</summary>
        protected Vector2Int Step()
        {
            int x = (Keys.Right ? 1 : 0) - (Keys.Left ? 1 : 0), y = (Keys.Up ? 1 : 0) - (Keys.Down ? 1 : 0);
            if (x == 0 && y == 0) { held = false; return Vector2Int.zero; }
            if (held) return Vector2Int.zero;
            held = true;
            return x != 0 ? new Vector2Int(x, 0) : new Vector2Int(0, y);
        }

        /// <summary>往那個方向找最近的一個（找不到就留在原地）。</summary>
        protected static int Nearest(IList<Vector2> at, int cur, Vector2Int dir, Func<int, bool> ok = null)
        {
            int best = cur;
            float bs = 1e9f;
            for (int i = 0; i < at.Count; i++)
            {
                if (i == cur || (ok != null && !ok(i))) continue;
                var d = at[i] - at[cur];
                float along = d.x * dir.x + d.y * dir.y;
                if (along <= 1f) continue;
                float s = along + 2.2f * Mathf.Abs(dir.x != 0 ? d.y : d.x);
                if (s < bs) { bs = s; best = i; }
            }
            if (best != cur) Sfx.Play("click", 0.4f, 1.5f);
            return best;
        }

        protected static string Bars(float k, int n = 6)
        {
            int b = Mathf.Clamp(Mathf.FloorToInt(k * n), 0, n);
            return Ui.C(new string('■', b)) + "<color=#4a5468>" + new string('□', n - b) + "</color>";
        }
    }
}
