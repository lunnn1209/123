using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MarsDiner
{
    /// <summary>輸入包裝：新版 Input System 與舊版 Input Manager 都能用。</summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class Keys
    {
#if ENABLE_INPUT_SYSTEM
        static bool K(Key k)
        {
            var kb = Keyboard.current;
            return kb != null && kb[k].isPressed;
        }

        public static bool Left => K(Key.A) || K(Key.LeftArrow);
        public static bool Right => K(Key.D) || K(Key.RightArrow);
        public static bool Jump => K(Key.W) || K(Key.Space) || K(Key.UpArrow);
        public static bool Use => K(Key.E);
        static bool P(Key k)
        {
            var kb = Keyboard.current;
            return kb != null && kb[k].wasPressedThisFrame;
        }

        public static bool Up => K(Key.W) || K(Key.UpArrow);
        public static bool Down => K(Key.S) || K(Key.DownArrow);
        public static bool ActionPressed => P(Key.Space);
        public static bool UsePressed => P(Key.E);
        public static bool ShopPressed => P(Key.B);
        public static bool TabPressed => P(Key.Tab);
        public static bool BeaconPressed => P(Key.R);
        public static bool MapPressed => P(Key.M);
        public static bool InvPressed => P(Key.I);
        public static bool EscPressed => P(Key.Escape);
        public static bool ConfirmPressed => P(Key.Enter) || P(Key.NumpadEnter);
        static readonly Key[] Digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        public static int NumberPressed
        {
            get
            {
                for (int i = 0; i < Digits.Length; i++) if (P(Digits[i])) return i + 1;
                return 0;
            }
        }
        public static bool MouseHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool MouseDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool RightMouseDown => Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        public static bool TorchKeyPressed => P(Key.F);
        public static bool NetKeyPressed => P(Key.Q);
        public static bool BookPressed => P(Key.G);
        public static bool CalendarPressed => P(Key.C);
        public static bool SkillsPressed => P(Key.K);
        public static bool PhotoPressed => P(Key.P);
        public static bool ElevatorPressed => P(Key.T);
        public static bool DecorPressed => P(Key.H);
        public static bool PickUpPressed => P(Key.X);
        public static Vector2 MousePos => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        public static bool Left => Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        public static bool Right => Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
        public static bool Jump => Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow);
        public static bool Use => Input.GetKey(KeyCode.E);
        public static bool Up => Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        public static bool Down => Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
        public static bool ActionPressed => Input.GetKeyDown(KeyCode.Space);
        public static bool UsePressed => Input.GetKeyDown(KeyCode.E);
        public static bool ShopPressed => Input.GetKeyDown(KeyCode.B);
        public static bool TabPressed => Input.GetKeyDown(KeyCode.Tab);
        public static bool BeaconPressed => Input.GetKeyDown(KeyCode.R);
        public static bool MapPressed => Input.GetKeyDown(KeyCode.M);
        public static bool InvPressed => Input.GetKeyDown(KeyCode.I);
        public static bool EscPressed => Input.GetKeyDown(KeyCode.Escape);
        public static bool ConfirmPressed => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        public static int NumberPressed
        {
            get
            {
                for (int i = 0; i < 9; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) return i + 1;
                return 0;
            }
        }
        public static bool MouseHeld => Input.GetMouseButton(0);
        public static bool MouseDown => Input.GetMouseButtonDown(0);
        public static bool RightMouseDown => Input.GetMouseButtonDown(1);
        public static bool TorchKeyPressed => Input.GetKeyDown(KeyCode.F);
        public static bool NetKeyPressed => Input.GetKeyDown(KeyCode.Q);
        public static bool BookPressed => Input.GetKeyDown(KeyCode.G);
        public static bool CalendarPressed => Input.GetKeyDown(KeyCode.C);
        public static bool SkillsPressed => Input.GetKeyDown(KeyCode.K);
        public static bool PhotoPressed => Input.GetKeyDown(KeyCode.P);
        public static bool ElevatorPressed => Input.GetKeyDown(KeyCode.T);
        public static bool DecorPressed => Input.GetKeyDown(KeyCode.H);
        public static bool PickUpPressed => Input.GetKeyDown(KeyCode.X);
        public static Vector2 MousePos => Input.mousePosition;
#endif
    }
}
