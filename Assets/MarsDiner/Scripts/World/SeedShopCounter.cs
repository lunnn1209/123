namespace MarsDiner
{
    /// <summary>種子攤：打開種子商店（買種子、做自動灑水器）。</summary>
    public class SeedShopCounter : Interactable
    {
        public override string Prompt { get { return "種子商店"; } }
        public override void Interact(WorldPhase world) { world.ToggleShop(); }
    }
}
