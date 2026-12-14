using UnityEngine;

namespace MarsDiner
{
    /// <summary>告示牌：按 E 顯示一段文字（可以多行）。</summary>
    public class InfoSign : Interactable
    {
        public string title = "告示牌";
        [TextArea(2, 6)] public string text = "這裡還沒寫字。";

        public override string Prompt { get { return "查看" + title; } }
        public override void Interact(WorldPhase world)
        {
            DialogueBox.Play(new[] { new Line { Text = "<color=#ffd24a>" + title + "</color>\n" + text } }, null);
        }
    }
}
