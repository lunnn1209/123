namespace MarsDiner
{
    /// <summary>
    /// 補給站建築裡的櫃台（v0.34）：按 E 打開補給站畫面，停在指定分頁。
    /// tab：0＝殖民地建設、1＝餐館經營、2＝料理研發（左欄的裝備升級、火把、信標、賣礦一直都在）。
    /// </summary>
    public class SupplyCounter : Interactable
    {
        public int tab;
        public string label = "補給站櫃台";
        public override string Prompt { get { return label; } }
        public override void Interact(WorldPhase world) { world.OpenSupply(tab); }
    }
}
