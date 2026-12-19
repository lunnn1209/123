using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.36 開墾：還沒蓋的建築位置上的鷹架。按 E 打開建造選單（補給站畫面的「殖民地建設」頁）。
    /// 還沒到解鎖的章節就只顯示「之後才能蓋」。
    /// </summary>
    public class ConstructionSite : Interactable
    {
        public string buildingId;

        BuildingDef Def { get { return GameState.Buildings.FirstOrDefault(b => b.Id == buildingId); } }

        public void Refresh() { gameObject.SetActive(!GameState.Has(buildingId)); }

        public override string Prompt
        {
            get
            {
                var d = Def;
                if (d == null) return "建地";
                if (!GameState.BuildUnlocked(buildingId))
                {
                    if (!string.IsNullOrEmpty(d.Requires) && !GameState.Has(d.Requires) && d.Chapter <= Story.Chapter)
                        return "建地：" + d.Name + "<color=#8a93a8>（要先蓋好" + GameState.Building(d.Requires).Name + "）</color>";
                    return "建地：" + d.Name + "<color=#8a93a8>（第 " + d.Chapter + " 章才能蓋）</color>";
                }
                return "建地：" + d.Name + "　建造（$" + GameState.BuildPrice(d) + "・" + string.Join("、", d.Needs.Select(kv => GameState.ItemName(kv.Key) + "×" + kv.Value).ToArray()) + "）";
            }
        }

        public override void Interact(WorldPhase world)
        {
            if (!GameState.BuildUnlocked(buildingId)) { world.ShowMsg(Prompt, 2.5f); return; }
            world.OpenSupply(0);
        }
    }
}
