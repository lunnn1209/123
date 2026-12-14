using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// 可以走過去按 E 互動的物件（NPC、商店、水箱、採集點、告示牌、氣閘…）的共同基底。
    /// range = 玩家腳底離互動點多近才能互動；interactOffset = 互動點相對物件位置的偏移（例如門口）。
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        public float range = 1.4f;
        public Vector2 interactOffset;

        public Vector2 Point { get { return (Vector2)transform.position + interactOffset; } }
        /// <summary>現在能不能互動（例如採集點今天已經採過了）。</summary>
        public virtual bool Available { get { return isActiveAndEnabled; } }
        /// <summary>顯示在 [E] 後面的提示文字。</summary>
        public abstract string Prompt { get; }
        public abstract void Interact(WorldPhase world);

        protected virtual void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.8f);
            Gizmos.DrawWireSphere(Point, range);
        }
    }
}
