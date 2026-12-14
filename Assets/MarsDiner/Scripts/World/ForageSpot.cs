using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// 地表採集點：按 E 採集，過 respawnDays 天會再長出來。
    /// itemId 可以是食材（ice、fungus、microbe…）或礦物（iron、copper…）。
    /// spotId 要唯一（用來記錄哪天採過）；留空會用位置自動產生。
    /// </summary>
    public class ForageSpot : Interactable
    {
        public string itemId = "ice";
        public int amount = 1;
        public int respawnDays = 2;
        public string spotId;
        public Sprite fullSprite, emptySprite;

        SpriteRenderer sr;

        string Key { get { return "forage_" + (string.IsNullOrEmpty(spotId) ? Mathf.RoundToInt(transform.position.x * 10) + "_" + Mathf.RoundToInt(transform.position.y * 10) : spotId); } }

        public override bool Available
        {
            get
            {
                if (!isActiveAndEnabled) return false;
                int last = GameState.Flag(Key);
                return last == 0 || GameState.Day - last >= respawnDays;
            }
        }

        public override string Prompt { get { return "採集 " + GameState.ItemName(itemId) + " ×" + amount; } }

        void Start()
        {
            sr = GetComponent<SpriteRenderer>();
            Refresh();
        }

        public void Refresh()
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (sr == null) return;
            var s = Available ? fullSprite : emptySprite;
            if (s != null) sr.sprite = s;
        }

        public override void Interact(WorldPhase world)
        {
            if (!Available) return;
            if (GameState.IsMineral(itemId)) GameState.Minerals[itemId] += amount;
            else GameState.Storage[itemId] += amount;
            Story.AddStat("got_" + itemId, amount);
            Story.AddStat("foraged", amount);
            GameState.Flags[Key] = GameState.Day;
            world.Float(transform.position + Vector3.up, "+" + amount + " " + GameState.ItemName(itemId), GameState.Item(itemId).Color);
            Refresh();
        }
    }
}
