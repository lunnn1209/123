namespace MarsDiner
{
    /// <summary>水箱：補滿澆水壺。</summary>
    public class WaterTank : Interactable
    {
        public override string Prompt { get { return "補滿水壺" + (gameObject.name == "PondWater" ? "　<size=16>" + Ui.Key("Q") + " 釣魚（體力 -" + Fishing.CastCost + "）</size>" : ""); } }
        public override void Interact(WorldPhase world) { world.RefillWater(); }
    }
}
