using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.36 開墾：掛在殖民地建築（House_diner、Dorm_1…）上，對應 GameState.Buildings 的 id。
    /// 還沒蓋好就整棟（含門）藏起來，由旁邊的 ConstructionSite 鷹架代替。WorldPhase 每天早上呼叫 Refresh。
    /// </summary>
    public class BuildGate : MonoBehaviour
    {
        public string buildingId;

        public void Refresh() { gameObject.SetActive(GameState.Has(buildingId)); }
    }
}
