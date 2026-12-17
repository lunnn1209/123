namespace MarsDiner
{
    /// <summary>地底探勘氣閘：進去就出發探勘（結束今天的地面活動）。</summary>
    public class AirlockGate : Interactable
    {
        public string prompt = "進入氣閘，出發探勘";
        public override string Prompt { get { return prompt; } }
        public override void Interact(WorldPhase world) { world.AskDepart(); }
    }
}
