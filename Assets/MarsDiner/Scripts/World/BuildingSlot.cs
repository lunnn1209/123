using UnityEngine;

namespace MarsDiner
{
    /// <summary>殖民地建地：蓋好之後顯示建築（在殖民地的補給站建造）。buildingId 對應 GameState.Buildings。</summary>
    public class BuildingSlot : Interactable
    {
        public string buildingId = "greenhouse";
        public Sprite emptySprite, builtSprite;

        public override string Prompt
        {
            get
            {
                var b = GameState.Building(buildingId);
                return GameState.Has(buildingId) ? "查看" + b.Name : "建地：" + b.Name;
            }
        }

        void Start() { Refresh(); }

        public void Refresh()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr == null) return;
            var s = GameState.Has(buildingId) ? builtSprite : emptySprite;
            if (s != null) sr.sprite = s;
        }

        public override void Interact(WorldPhase world)
        {
            var b = GameState.Building(buildingId);
            string text = GameState.Has(buildingId)
                ? b.Name + "\n<color=#8a93a8>" + b.Desc + "</color>"
                : b.Name + "（尚未建造）\n" + b.Desc + "\n<color=#8a93a8>到殖民地的補給站，在「殖民地建設」建造。</color>";
            DialogueBox.Play(new[] { new Line { Text = text } }, null);
        }
    }
}
