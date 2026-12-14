namespace MarsDiner
{
    /// <summary>水箱：補滿澆水壺。</summary>
    public class WaterTank : Interactable
    {
        public override string Prompt { get { return "補滿水壺"; } }
        public override void Interact(WorldPhase world) { world.RefillWater(); }
    }
}
