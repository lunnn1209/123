using UnityEngine;

namespace MarsDiner
{
    /// <summary>地區範圍：玩家走進去時畫面上方會顯示地區名稱（物件位置 = 中心，size = 寬高，單位是格）。</summary>
    public class AreaZone : MonoBehaviour
    {
        public string areaName = "新地區";
        public Vector2 size = new Vector2(10, 10);
        [Tooltip("數字越大越優先（地區重疊時）")]
        public int priority;

        public bool Contains(Vector2 p)
        {
            var c = (Vector2)transform.position;
            return Mathf.Abs(p.x - c.x) <= size.x / 2f && Mathf.Abs(p.y - c.y) <= size.y / 2f;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.6f);
            Gizmos.DrawWireCube(transform.position, new Vector3(size.x, size.y, 0));
        }
    }
}
