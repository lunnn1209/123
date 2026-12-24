// 模擬器用的替身：對話改成累計閱讀時間，音效不發聲
using System;
using System.Text.RegularExpressions;
namespace MarsDiner
{
    public class DialogueBox : UnityEngine.MonoBehaviour
    {
        public static float ReadSeconds;
        public static bool Active { get { return false; } }
        public static int ClosedFrame = -1;
        public static void Play(Line[] lines, Action onDone)
        {
            foreach (var l in lines)
            {
                if (l.Card != null) { ReadSeconds += 6f; continue; }
                int n = Regex.Replace(l.Text ?? "", "<[^>]+>", "").Length;
                ReadSeconds += 0.7f + n * 0.09f; // 約每秒 11 個字＋按一下
                if (l.Choices != null) { ReadSeconds += 6f; if (l.ChoiceFlag != null) GameState.Flags[l.ChoiceFlag] = 1 + UnityEngine.Random.Range(0, l.Choices.Length); }
            }
            if (onDone != null) onDone();
        }
    }
    public class Sfx
    {
        public static void Play(string id, float vol = 1f, float pitch = 1f, float gap = 0f) { }
        public static void Music(string id) { }
        public static void ApplyMusicVolume() { }
    }
}
