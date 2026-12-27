using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.81 手把支援：左搖桿走路、右搖桿瞄準（或移動游標）、十字鍵在按鈕之間跳、A 按下游標指到的按鈕。
    /// 沒接手把時完全不做事；最後用的是鍵盤滑鼠就自動切回來。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    [DefaultExecutionOrder(-1000)]
    public class Pad : MonoBehaviour
    {
        public static bool Active { get; private set; }
        public static Vector2 Cursor, Stick;
        /// <summary>可以自由走動的這一幀（B＝閃避，不是關視窗）。由地底和地表的移動程式設定。</summary>
        static int movingFrame = -9;
        public static bool Moving { get { return Time.frameCount - movingFrame <= 1; } }
        public static void MarkMoving() { movingFrame = Time.frameCount; }
        /// <summary>地底：右搖桿以玩家為圓心瞄準。</summary>
        public static Vector2? AimFrom;
        public static bool PointHit, PointHeld;

        static readonly HashSet<string> hits = new HashSet<string>(), helds = new HashSet<string>();
        static bool ateA;
        float aimT; // 最近有沒有推右搖桿
        RectTransform dot;
        Canvas canvas;
        Vector3 lastMouse;
        GameObject hovered;
        readonly List<RaycastResult> results = new List<RaycastResult>();

        public static bool Hit(string b) { return hits.Contains(b) && !(b == "A" && ateA); }
        public static bool Held(string b) { return helds.Contains(b) && !(b == "A" && ateA); }

        void Read(string n, ButtonControl c, bool shift)
        {
            // LB 是組合鍵：按著 LB 時其他鍵變成 "L+…"
            if (c.isPressed) helds.Add(shift ? "L+" + n : n);
            if (c.wasPressedThisFrame) hits.Add(shift ? "L+" + n : n);
        }

        void Update()
        {
            hits.Clear(); helds.Clear();
            PointHit = PointHeld = false;
            var g = Gamepad.current;
            if (g == null) { if (Active) Switch(false); Stick = Vector2.zero; return; }

            Stick = g.leftStick.ReadValue();
            var aim = g.rightStick.ReadValue();
            bool shift = g.leftShoulder.isPressed;
            Read("A", g.buttonSouth, shift); Read("B", g.buttonEast, shift); Read("X", g.buttonWest, shift); Read("Y", g.buttonNorth, shift);
            Read("RB", g.rightShoulder, shift); Read("RT", g.rightTrigger, false); Read("LT", g.leftTrigger, false);
            Read("L3", g.leftStickButton, false); Read("R3", g.rightStickButton, shift);
            Read("start", g.startButton, false); Read("select", g.selectButton, false);
            Read("up", g.dpad.up, shift); Read("down", g.dpad.down, shift); Read("left", g.dpad.left, shift); Read("right", g.dpad.right, shift);

            var m = Mouse.current;
            var kb = Keyboard.current;
            Vector3 mp = m != null ? (Vector3)m.position.ReadValue() : lastMouse;
            if (hits.Count > 0 || Stick.magnitude > 0.5f || aim.magnitude > 0.5f) { if (!Active) Switch(true); }
            else if (Active && ((mp - lastMouse).sqrMagnitude > 25f || (kb != null && kb.anyKey.wasPressedThisFrame))) Switch(false);
            lastMouse = mp;
            if (!Active) return;

            if (aim.magnitude > 0.3f) aimT = 1.5f; else aimT -= Time.unscaledDeltaTime;
            // 游標：走動時右搖桿瞄準；選單和餐館裡左右搖桿都能推游標
            float px = Screen.height / 720f;
            if (Moving && AimFrom.HasValue)
            {
                if (aim.magnitude > 0.3f) Cursor = AimFrom.Value + aim.normalized * 190f * px;
                else Cursor = AimFrom.Value + (Cursor - AimFrom.Value).normalized * 190f * px;
            }
            else
            {
                var push = aim.magnitude > 0.2f ? aim : !Moving && Stick.magnitude > 0.25f ? Stick : Vector2.zero;
                Cursor += push * push.magnitude * 900f * px * Time.unscaledDeltaTime;
            }
            if (!Moving)
            {
                if (hits.Contains("up")) Jump(Vector2.up); else if (hits.Contains("down")) Jump(Vector2.down);
                else if (hits.Contains("left")) Jump(Vector2.left); else if (hits.Contains("right")) Jump(Vector2.right);
            }
            Cursor = new Vector2(Mathf.Clamp(Cursor.x, 4, Screen.width - 4), Mathf.Clamp(Cursor.y, 4, Screen.height - 4));

            Hover();
            if (!Moving && aim.magnitude > 0.5f) Scroll(aim.y);
            bool click = hits.Contains("A") || hits.Contains("RT");
            if (click && hovered != null)
            {
                var d = Data();
                ExecuteEvents.Execute(hovered, d, ExecuteEvents.pointerClickHandler);
                hits.Remove("A"); hits.Remove("RT");
                ateA = true;
            }
            else if (!helds.Contains("A") && !hits.Contains("A")) ateA = false;
            // 餐館和選單：A 也當成滑鼠左鍵
            if (!Moving && !ateA) { PointHit = hits.Contains("A"); PointHeld = helds.Contains("A"); }
        }

        void LateUpdate()
        {
            if (dot == null) return;
            bool show = Active && (!Moving || aimT > 0 || AimFrom.HasValue); // 地表走路時不用準星
            if (canvas.enabled != show) canvas.enabled = show;
            if (show) dot.position = Cursor;
        }

        PointerEventData Data()
        {
            return new PointerEventData(EventSystem.current) { position = Cursor, button = PointerEventData.InputButton.Left };
        }

        void Hover()
        {
            GameObject now = null;
            if (EventSystem.current != null)
            {
                results.Clear();
                EventSystem.current.RaycastAll(Data(), results);
                if (results.Count > 0)
                {
                    var s = results[0].gameObject.GetComponentInParent<Selectable>();
                    if (s != null && s.interactable) now = s.gameObject;
                }
            }
            OverUi = results.Count > 0;
            if (now == hovered) return;
            if (hovered != null) ExecuteEvents.Execute(hovered, Data(), ExecuteEvents.pointerExitHandler);
            hovered = now;
            if (hovered != null) ExecuteEvents.Execute(hovered, Data(), ExecuteEvents.pointerEnterHandler);
        }

        static bool OverUi;

        /// <summary>游標（滑鼠或手把）是不是在介面上。</summary>
        public static bool PointerOverUi
        {
            get { return Active ? OverUi : EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(); }
        }

        void Scroll(float y)
        {
            foreach (var r in results)
            {
                var s = r.gameObject.GetComponentInParent<ScrollRect>();
                if (s == null) continue;
                float room = Mathf.Max(1f, s.content.rect.height - s.viewport.rect.height);
                s.verticalNormalizedPosition = Mathf.Clamp01(s.verticalNormalizedPosition + y * 700f * Time.unscaledDeltaTime / room);
                return;
            }
        }

        /// <summary>十字鍵：跳到那個方向最近的按鈕。</summary>
        void Jump(Vector2 dir)
        {
            float best = float.MaxValue; Vector2 at = Cursor;
            foreach (var s in Selectable.allSelectablesArray)
            {
                if (!s.interactable || !(s is Button)) continue;
                Vector2 c = Center(s);
                if (c.x < 0 || c.y < 0 || c.x > Screen.width || c.y > Screen.height) continue;
                var v = c - Cursor;
                float along = Vector2.Dot(v, dir);
                if (along < 6f) continue;
                float side = Mathf.Abs(Vector2.Dot(v, new Vector2(-dir.y, dir.x)));
                float score = along + side * 2.4f;
                if (score >= best || !OnTop(s, c)) continue;
                best = score; at = c;
            }
            Cursor = at;
        }

        static readonly Vector3[] corners = new Vector3[4];
        static Vector2 Center(Selectable s)
        {
            ((RectTransform)s.transform).GetWorldCorners(corners);
            return (corners[0] + corners[2]) / 2f;
        }

        readonly List<RaycastResult> top = new List<RaycastResult>();
        /// <summary>被別的視窗蓋住的按鈕不算。</summary>
        bool OnTop(Selectable s, Vector2 c)
        {
            top.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = c }, top);
            return top.Count > 0 && top[0].gameObject.GetComponentInParent<Selectable>() == s;
        }

        void Switch(bool on)
        {
            Active = on;
            UnityEngine.Cursor.visible = !on;
            if (on)
            {
                if (dot == null) MakeDot();
                if (Cursor == Vector2.zero) Cursor = new Vector2(Screen.width / 2f, Screen.height / 2f);
            }
            CjkText.RefreshAll();
        }

        void MakeDot()
        {
            canvas = Ui.MakeCanvas(transform, 900);
            Destroy(canvas.GetComponent<GraphicRaycaster>());
            var img = Ui.Image(canvas.transform, "ui_cursor", null, false);
            img.raycastTarget = false;
            dot = img.rectTransform;
            dot.sizeDelta = new Vector2(36, 36);
            dot.pivot = new Vector2(0.5f, 0.5f);
        }

        void OnDisable() { UnityEngine.Cursor.visible = true; Active = false; }
    }
}
