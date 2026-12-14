namespace MarsDiner
{
    /// <summary>種子攤：打開種子商店（買種子、做自動灑水器）。</summary>
    public class SeedShopCounter : Interactable
    {
        public override string Prompt { get { return DailyEvents.ShopClosed ? "種子商店（停電休息中）" : "種子商店"; } }
        public override void Interact(WorldPhase world)
        {
            if (DailyEvents.ShopClosed) { world.ShowMsg("停電了，種子攤今天休息。明天再來吧！", 2.5f); return; }
            world.ToggleShop();
        }
    }
}
