using UnityEngine;

namespace MarsDiner
{
    /// <summary>每天早上玩家出現的位置（通常放在家門口）。</summary>
    public class PlayerSpawn : MonoBehaviour
    {
        void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, 0.4f);
        }
    }
}
