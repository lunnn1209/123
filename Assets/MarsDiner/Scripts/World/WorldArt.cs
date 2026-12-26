using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MarsDiner
{
    /// <summary>開放世界用的圖片工具：讀 Resources/World 的 Sprite、把舊的 Art 貼圖轉成 Sprite／Tile、依 Y 排序。</summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class WorldArt
    {
        /// <summary>世界的「像素格」：1 格 = 16 個遊戲像素（鏡頭對齊、舊 Art 貼圖用）。</summary>
        public const float PPU = 16f;
        /// <summary>Resources/World 的圖：1 格 = 96 像素（48 個美術像素，先放大 2 倍，縮小顯示時像素才不會有寬有窄）。</summary>
        public const float SpritePPU = 96f;
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Tile> tiles = new Dictionary<string, Tile>();

        /// <summary>Resources/World 底下的 Sprite，例如 "Chars/player_down_0"。</summary>
        public static Sprite Get(string path)
        {
            Sprite s;
            if (sprites.TryGetValue(path, out s) && s != null) return s;
            s = Resources.Load<Sprite>("World/" + path);
            if (s == null)
            {
                // 匯入設定還沒變成 Sprite 時的備案：用貼圖現做一個
                var tex = Resources.Load<Texture2D>("World/" + path);
                if (tex != null)
                {
                    tex.filterMode = FilterMode.Bilinear;
                    bool tile = path.StartsWith("Tiles/");
                    s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), tile ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f), SpritePPU);
                }
            }
            if (s != null && path.StartsWith("Portraits/")) s.texture.filterMode = FilterMode.Point; // v0.80：頭像只會放大，用銳利的
            sprites[path] = s;
            return s;
        }

        /// <summary>Resources/Art 的舊貼圖（作物、田土）轉成 Sprite（一張圖＝一格）。</summary>
        public static Sprite FromArt(string tex, bool bottomPivot)
        {
            string key = "art:" + tex + bottomPivot;
            Sprite s;
            if (sprites.TryGetValue(key, out s) && s != null) return s;
            var t = Art.Tex(tex);
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), bottomPivot ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f), Art.Ppu(tex));
            sprites[key] = s;
            return s;
        }

        public static Tile ArtTile(string tex)
        {
            Tile t;
            if (tiles.TryGetValue(tex, out t) && t != null) return t;
            t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = FromArt(tex, false);
            t.colliderType = Tile.ColliderType.None;
            tiles[tex] = t;
            return t;
        }

        /// <summary>越下面（y 越小）畫在越前面。地圖磚用 -5000 以下的順序。</summary>
        public static int Order(float y) { return Mathf.RoundToInt(-y * 16f); }

        public static void Sort(SpriteRenderer sr, float yOffset = 0f)
        {
            if (sr != null) sr.sortingOrder = Order(sr.transform.position.y + yOffset);
        }
    }
}
