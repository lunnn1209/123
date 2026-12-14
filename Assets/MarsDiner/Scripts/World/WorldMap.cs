using UnityEngine;
using UnityEngine.Tilemaps;

namespace MarsDiner
{
    /// <summary>
    /// 開放世界地圖的根物件（Resources/World/WorldMap.prefab）。
    /// 在 Unity 編輯器裡打開 Prefab 就能編輯：
    ///   Ground = 地面（可以走）、Decor = 地面裝飾（可以走）、Walls = 牆／懸崖／圍欄（不能走，自動有碰撞）。
    ///   物件（建築、NPC、採集點、告示牌…）直接拖進 Objects 底下，加上對應元件即可。
    /// </summary>
    public class WorldMap : MonoBehaviour
    {
        public Grid grid;
        public Tilemap ground, decor, walls;

        public Vector3 CellCenter(Vector2Int c) { return grid.CellToWorld(new Vector3Int(c.x, c.y, 0)) + new Vector3(0.5f, 0.5f, 0); }
        public Vector2Int WorldToCell(Vector2 p) { var c = grid.WorldToCell(p); return new Vector2Int(c.x, c.y); }
        public bool IsWall(Vector2Int c) { return walls != null && walls.HasTile(new Vector3Int(c.x, c.y, 0)); }

        /// <summary>地圖範圍（世界座標），鏡頭用來限制不要拍到外面。</summary>
        public Bounds WorldBounds()
        {
            var tm = ground != null ? ground : walls;
            tm.CompressBounds();
            var cb = tm.cellBounds;
            var min = grid.CellToWorld(cb.min);
            var max = grid.CellToWorld(cb.max);
            var b = new Bounds();
            b.SetMinMax(new Vector3(min.x, min.y, 0), new Vector3(max.x, max.y, 0));
            return b;
        }
    }
}
