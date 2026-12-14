using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MarsDiner
{
    /// <summary>輸入包裝：新版 Input System 與舊版 Input Manager 都能用。</summary>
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
        public static bool MouseHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool MouseDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static Vector2 MousePos => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        public static bool Left => Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        public static bool Right => Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
        public static bool Jump => Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow);
        public static bool Use => Input.GetKey(KeyCode.E);
        public static bool MouseHeld => Input.GetMouseButton(0);
        public static bool MouseDown => Input.GetMouseButtonDown(0);
        public static Vector2 MousePos => Input.mousePosition;
#endif
    }
}
