using System.Linq;

namespace MarsDiner
{
    /// <summary>你家牆上的開墾紀錄牆（v0.37）：按 E 打開收集包畫面。</summary>
    public class RecordWall : Interactable
    {
        public override string Prompt
        {
            get
            {
                bool any = Kitchen.Bundles.Any(Kitchen.CanDeliver);
                return "開墾紀錄牆（" + Kitchen.BundlesDone + "/" + Kitchen.Bundles.Length + "）" + (any ? "　<color=#8cff7a>有可以交的！</color>" : "");
            }
        }
        public override void Interact(WorldPhase world) { world.OpenRecordWall(); }
    }
}
