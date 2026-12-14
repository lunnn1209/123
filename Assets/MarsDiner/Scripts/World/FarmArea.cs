using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// 可以耕作的範圍。物件的位置 = 左下角那一格，size = 幾格寬、幾格高。
    /// 想要更多田，複製一個 FarmArea 拖到別的地方就好（場景視窗會畫出綠框）。
    /// </summary>
    public class FarmArea : MonoBehaviour
    {
        public Vector2Int size = new Vector2Int(10, 6);

        public Vector2Int Origin { get { return new Vector2Int(Mathf.FloorToInt(transform.position.x + 0.001f), Mathf.FloorToInt(transform.position.y + 0.001f)); } }

        public bool Contains(Vector2Int c)
        {
            var o = Origin;
            return c.x >= o.x && c.y >= o.y && c.x < o.x + size.x && c.y < o.y + size.y;
        }

        void OnDrawGizmos()
        {
            var o = Origin;
            Gizmos.color = new Color(0.5f, 1f, 0.4f, 0.9f);
            Gizmos.DrawWireCube(new Vector3(o.x + size.x / 2f, o.y + size.y / 2f, 0), new Vector3(size.x, size.y, 0));
        }
    }
}
