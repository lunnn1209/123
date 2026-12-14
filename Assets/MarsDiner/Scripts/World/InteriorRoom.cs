using UnityEngine;
using UnityEngine.Tilemaps;

namespace MarsDiner
{
    /// <summary>
    /// 室內房間（放在 WorldMap 裡、離戶外地圖很遠的地方）。
    /// 子物件要有自己的 Grid，底下 Floor（地板）、Walls（牆，自動碰撞）兩層 Tilemap；家具、NPC、出口門都放在房間底下。
    /// 玩家在房間範圍內時，鏡頭只拍這個房間、畫面上方顯示 roomName。
    /// </summary>
    public class InteriorRoom : MonoBehaviour
    {
        public string roomName = "房間";
        public Tilemap floor, walls;

        public Bounds RoomBounds()
        {
            var tm = floor != null ? floor : walls;
            tm.CompressBounds();
            var cb = tm.cellBounds;
            var grid = tm.layoutGrid;
            var min = grid.CellToWorld(cb.min);
            var max = grid.CellToWorld(cb.max);
            if (walls != null)
            {
                walls.CompressBounds();
                var wb = walls.cellBounds;
                var wmin = grid.CellToWorld(wb.min); var wmax = grid.CellToWorld(wb.max);
                min = Vector3.Min(min, wmin); max = Vector3.Max(max, wmax);
            }
            var b = new Bounds();
            b.SetMinMax(new Vector3(min.x, min.y, 0), new Vector3(max.x, max.y, 0));
            return b;
        }

        public bool Contains(Vector2 p)
        {
            var b = RoomBounds();
            return p.x >= b.min.x - 0.5f && p.x <= b.max.x + 0.5f && p.y >= b.min.y - 1.5f && p.y <= b.max.y + 0.5f;
        }
    }
}
