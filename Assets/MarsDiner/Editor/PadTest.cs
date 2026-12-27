#if ENABLE_INPUT_SYSTEM
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MarsDiner.EditorTools
{
    /// <summary>v0.81 手把測試：沒有真的手把時，裝一支虛擬手把，照順序按一遍（地表）。每一步 3 秒，方便看畫面。</summary>
    public static class PadTest
    {
        static Gamepad pad;
        static double start;
        static int step = -1;
        static readonly string[] Names = { "往右走", "地圖（LB＋A）", "關閉（B）", "暫停（Start）", "往下選（十字鍵下）", "再往下", "關閉（B）", "背包（LB＋B）", "關閉（B）", "結束" };

        [MenuItem("Mars Diner/Debug/Virtual Gamepad Demo", false, 140)]
        static void Run()
        {
            if (!Application.isPlaying) return;
            if (pad == null || !pad.added) pad = InputSystem.AddDevice<Gamepad>("MarsDinerPad");
            start = EditorApplication.timeSinceStartup;
            step = -1;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            double t = EditorApplication.timeSinceStartup - start;
            int s = (int)(t / 3.0);
            if (!Application.isPlaying || s >= Names.Length)
            {
                EditorApplication.update -= Tick;
                if (pad != null && pad.added) InputSystem.RemoveDevice(pad);
                pad = null;
                return;
            }
            if (s != step) { step = s; Debug.Log("[手把測試] " + Names[s]); }
            bool down = t - s * 3.0 < 0.15;
            var st = new GamepadState();
            switch (s)
            {
                case 0: if (t < 1.2) st.leftStick = Vector2.right; break;
                case 1: st = Btn(down, GamepadButton.LeftShoulder, GamepadButton.South); break;
                case 2: case 6: case 8: st = Btn(down, GamepadButton.East); break;
                case 3: st = Btn(down, GamepadButton.Start); break;
                case 4: case 5: st = Btn(down, GamepadButton.DpadDown); break;
                case 7: st = Btn(down, GamepadButton.LeftShoulder, GamepadButton.East); break;
            }
            InputSystem.QueueStateEvent(pad, st);
        }

        static GamepadState Btn(bool on, params GamepadButton[] b)
        {
            var s = new GamepadState();
            if (on) foreach (var x in b) s = s.WithButton(x);
            return s;
        }
    }
}
#endif
