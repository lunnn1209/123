using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MarsDiner.EditorTools
{
    /// <summary>
    /// 開放世界的編輯器工具（選單 Mars Diner → World）：
    ///   Edit World Map           打開世界地圖 Prefab 來編輯
    ///   Rebuild Default World    重新產生預設地圖（會覆蓋你的修改！）
    ///   Rebuild Tiles and Palette 重新產生 Tile 資產與調色盤（新增圖片後用）
    /// 新增地圖磚：把 48×48 PNG（1 格 = 48 像素）放進 Resources/World/Tiles，執行 Rebuild Tiles and Palette。
    /// 檔名以 cliff、ice、fence、wall 開頭的會自動變成「不能走」的牆。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class WorldBuilder
    {
        public const string ArtDir = "Assets/MarsDiner/Resources/World";
        public const string TileDir = "Assets/MarsDiner/World/Tiles";
        public const string PaletteDir = "Assets/MarsDiner/World/Palettes";
        public const string PrefabPath = "Assets/MarsDiner/Resources/World/WorldMap.prefab";
        static readonly string[] WallPrefixes = { "cliff", "ice", "fence", "wall" };

        // ---------------------------------------------------------------- 匯入設定

        public static void ApplySpriteSettings(TextureImporter ti, string path)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            // v0.8.1 起開放世界的圖是 3 倍解析度（1 格 = 48 像素），用平滑縮放顯示細節
            ti.spritePixelsPerUnit = WorldArt.SpritePPU;
            ti.filterMode = FilterMode.Bilinear;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            var st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteAlignment = (int)(path.Contains("/Tiles/") ? SpriteAlignment.Center : SpriteAlignment.BottomCenter);
            ti.SetTextureSettings(st);
        }

        static void EnsureSpriteImports()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                if (ti.textureType != TextureImporterType.Sprite || Math.Abs(ti.spritePixelsPerUnit - WorldArt.SpritePPU) > 0.01f)
                {
                    ApplySpriteSettings(ti, path);
                    ti.SaveAndReimport();
                }
            }
        }

        static Sprite S(string rel)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/" + rel + ".png");
            if (s == null) Debug.LogWarning("[MarsDiner] 找不到圖片 " + rel);
            return s;
        }

        // ---------------------------------------------------------------- 選單

        [MenuItem("Mars Diner/World/Edit World Map", false, 20)]
        public static void EditWorld()
        {
            if (!File.Exists(PrefabPath)) BuildAll(false);
            AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        }

        [MenuItem("Mars Diner/World/Rebuild Tiles and Palette", false, 21)]
        public static void RebuildTiles()
        {
            EnsureSpriteImports();
            var tiles = EnsureTiles();
            CreatePalette(tiles, true);
            Debug.Log("[MarsDiner] 已更新 " + tiles.Count + " 個地圖磚與調色盤（Window → 2D → Tile Palette）。");
        }

        [MenuItem("Mars Diner/World/Rebuild Default World", false, 40)]
        public static void RebuildWorldMenu()
        {
            if (File.Exists(PrefabPath) && !EditorUtility.DisplayDialog("重新產生預設世界",
                    "會用程式重新產生預設地圖，覆蓋你在 WorldMap.prefab 做的所有修改。確定嗎？", "覆蓋", "取消")) return;
            BuildAll(true);
        }

        [MenuItem("Mars Diner/World/Edit World Map", true)]
        [MenuItem("Mars Diner/World/Rebuild Tiles and Palette", true)]
        [MenuItem("Mars Diner/World/Rebuild Default World", true)]
        static bool NotPlaying() { return !EditorApplication.isPlaying; }

        public static void BuildAll(bool openAfter)
        {
            EnsureSpriteImports();
            var tiles = EnsureTiles();
            CreatePalette(tiles, false);
            BuildDefaultWorld(tiles);
            Debug.Log("[MarsDiner] 已產生開放世界地圖 " + PrefabPath + "（選單 Mars Diner → World → Edit World Map 可以編輯）");
            if (openAfter) EditWorld();
        }

        // ---------------------------------------------------------------- Tile 資產

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Dictionary<string, Tile> EnsureTiles()
        {
            EnsureFolder(TileDir);
            var result = new Dictionary<string, Tile>();
            foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { ArtDir + "/Tiles" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) continue;
                string name = Path.GetFileNameWithoutExtension(path);
                string tilePath = TileDir + "/" + name + ".asset";
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                bool isNew = tile == null;
                if (isNew) tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = sprite;
                tile.colliderType = WallPrefixes.Any(w => name.StartsWith(w)) ? Tile.ColliderType.Grid : Tile.ColliderType.None;
                if (isNew) AssetDatabase.CreateAsset(tile, tilePath);
                else EditorUtility.SetDirty(tile);
                result[name] = tile;
            }
            AssetDatabase.SaveAssets();
            return result;
        }

        /// <summary>用 2D Tilemap Editor 套件的 GridPaletteUtility 建立調色盤（用反射，沒裝套件也不會編譯失敗）。</summary>
        static void CreatePalette(Dictionary<string, Tile> tiles, bool force)
        {
            EnsureFolder(PaletteDir);
            string palettePath = PaletteDir + "/MarsWorld.prefab";
            if (File.Exists(palettePath) && !force) return;
            var util = Type.GetType("UnityEditor.Tilemaps.GridPaletteUtility, Unity.2D.Tilemap.Editor");
            var method = util == null ? null : util.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.Name == "CreateNewPalette" && m.GetParameters().Length == 8);
            if (method == null)
            {
                Debug.LogWarning("[MarsDiner] 沒有安裝 2D Tilemap Editor 套件，略過調色盤。（Window → Package Manager 安裝後再執行 Mars Diner → World → Rebuild Tiles and Palette）");
                return;
            }
            if (File.Exists(palettePath)) AssetDatabase.DeleteAsset(palettePath);
            var ps = method.GetParameters();
            var args = new object[]
            {
                PaletteDir, "MarsWorld", GridLayout.CellLayout.Rectangle,
                Enum.Parse(ps[3].ParameterType, "Automatic"), new Vector3(1f, 1f, 0f),
                GridLayout.CellSwizzle.XYZ, TransparencySortMode.Default, new Vector3(0f, 0f, 1f),
            };
            var go = method.Invoke(null, args) as GameObject;
            string path = go != null ? AssetDatabase.GetAssetPath(go) : palettePath;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) { Debug.LogWarning("[MarsDiner] 調色盤建立失敗"); return; }

            var root = PrefabUtility.LoadPrefabContents(path);
            var tm = root.GetComponentInChildren<Tilemap>();
            if (tm != null)
            {
                int i = 0;
                foreach (var kv in tiles.OrderBy(k => k.Key))
                {
                    tm.SetTile(new Vector3Int(i % 6, -(i / 6), 0), kv.Value);
                    i++;
                }
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ---------------------------------------------------------------- 預設地圖
        // 90 × 62 格。左下是農場、東北是殖民地小鎮、西北是荒地、東南是地底氣閘。

        const int W = 90, H = 62;
        static Tilemap ground, decor, walls;
        static Dictionary<string, Tile> T;
        static Transform objects, npcs, areas;

        static Tilemap MakeTilemap(Transform grid, string name, int order, bool collide)
        {
            var go = new GameObject(name);
            go.transform.SetParent(grid, false);
            var tm = go.AddComponent<Tilemap>();
            var r = go.AddComponent<TilemapRenderer>();
            r.sortingOrder = order;
            if (collide) go.AddComponent<TilemapCollider2D>();
            return tm;
        }

        static void Put(Tilemap tm, int x, int y, string tile)
        {
            Tile t;
            if (tile == null) { tm.SetTile(new Vector3Int(x, y, 0), null); return; }
            if (T.TryGetValue(tile, out t)) tm.SetTile(new Vector3Int(x, y, 0), t);
        }

        static void Fill(Tilemap tm, int x0, int y0, int x1, int y1, string tile)
        {
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++) Put(tm, x, y, tile);
        }

        static GameObject Obj(Transform parent, string name, string sprite, float x, float y, Vector2 footprint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, 0);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = S(sprite);
            if (footprint.x > 0)
            {
                var c = go.AddComponent<BoxCollider2D>();
                c.size = footprint;
                c.offset = new Vector2(0, footprint.y / 2f);
            }
            return go;
        }

        static void Sign(Transform parent, string name, float x, float y, string title, string text, string sprite = "Objects/sign", Vector2? footprint = null, Vector2? offset = null)
        {
            var go = Obj(parent, name, sprite, x, y, footprint ?? new Vector2(0.6f, 0.3f));
            var s = go.AddComponent<InfoSign>();
            s.title = title;
            s.text = text;
            if (offset.HasValue) s.interactOffset = offset.Value;
            s.range = 1.3f;
        }

        const float HouseScale = 2.0f;

        static Transform Point(Transform parent, string name, float x, float y)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, 0);
            return go.transform;
        }

        /// <summary>放大的建築＋門（按 E 或往上走進去），門通往 room 的入口；房間出口通回門外。</summary>
        /// <param name="scale">圖片放大倍數（預設 HouseScale）</param>
        /// <param name="doorDx">門相對建築中心的左右偏移（格）</param>
        static void House(string id, string label, string sprite, float x, float y, Vector2 footprint, Room room, float scale = HouseScale, float doorDx = 0f)
        {
            var b = Obj(objects, "House_" + id, sprite, x, y, footprint);
            b.transform.localScale = new Vector3(scale, scale, 1);
            float dx = x + doorDx;
            var outside = Point(objects, "Outside_" + id, dx, y - 0.9f);
            var go = new GameObject("Door_" + id);
            go.transform.SetParent(objects, false);
            go.transform.position = new Vector3(dx, y - 0.15f, 0);
            var door = go.AddComponent<DoorLink>();
            door.label = "進入" + label;
            door.walkIn = new Vector2(0, 1);
            door.range = 1.4f;
            door.autoRadius = 1.0f;
            door.target = room.entry;
            room.exit.target = outside;
        }

        class Room
        {
            public Transform root, entry;
            public DoorLink exit;
            public Tilemap floor, walls;
            public float ox, oy;
            public GameObject Add(string name, string sprite, float fx, float fy, Vector2 footprint)
            {
                return Obj(root, name, sprite, ox + fx, oy + fy, footprint);
            }
        }

        /// <summary>
        /// 室內房間：w×h 格，地板在 1..w-2 × 1..h-3，上面兩排是牆面，左右與下面是深色牆，下方中間是出口。
        /// 房間放在戶外地圖很遠的地方（x ≥ 150），鏡頭只會拍到所在的房間。
        /// </summary>
        static Room MakeRoom(Transform rootParent, string id, string name, float ox, float oy, int w, int h, string floorTile, string wallTile)
        {
            var r = new Room { ox = ox, oy = oy };
            var go = new GameObject("Room_" + id);
            go.transform.SetParent(rootParent, false);
            go.transform.position = new Vector3(ox, oy, 0);
            r.root = go.transform;
            var ir = go.AddComponent<InteriorRoom>();
            ir.roomName = name;
            var g = new GameObject("Grid");
            g.transform.SetParent(go.transform, false);
            g.AddComponent<Grid>();
            r.floor = ir.floor = MakeTilemap(g.transform, "Floor", -5000, false);
            r.walls = ir.walls = MakeTilemap(g.transform, "Walls", -4600, true);
            Fill(r.floor, 1, 1, w - 2, h - 3, floorTile);
            Fill(r.walls, 1, h - 2, w - 2, h - 1, wallTile);
            Fill(r.walls, 0, -1, 0, h - 1, "wall_dark");
            Fill(r.walls, w - 1, -1, w - 1, h - 1, "wall_dark");
            int gap = w / 2;
            for (int x = 1; x < w - 1; x++) if (x != gap - 1 && x != gap) Put(r.walls, x, 0, "wall_dark");
            Fill(r.floor, gap - 1, 0, gap, 0, floorTile);
            Fill(r.walls, gap - 1, -1, gap, -1, "wall_dark");
            Obj(r.root, "DoorMat", "Objects/door_mat", ox + gap, oy + 0.55f, Vector2.zero);
            var ex = new GameObject("Exit");
            ex.transform.SetParent(r.root, false);
            ex.transform.position = new Vector3(ox + gap, oy + 0.55f, 0);
            r.exit = ex.AddComponent<DoorLink>();
            r.exit.label = "出去";
            r.exit.walkIn = new Vector2(0, -1);
            r.exit.range = 1.2f;
            r.exit.autoRadius = 0.7f;
            r.entry = Point(r.root, "Entry", ox + gap, oy + 1.7f);
            return r;
        }

        static void RoomSign(Room r, string name, float fx, float fy, string title, string text, float range = 1.3f, float offY = -0.3f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(r.root, false);
            go.transform.position = new Vector3(r.ox + fx, r.oy + fy, 0);
            var s = go.AddComponent<InfoSign>();
            s.title = title;
            s.text = text;
            s.range = range;
            s.interactOffset = new Vector2(0, offY);
        }

        static void Npc(string id, float x, float y, int fromChapter = 1)
        {
            var go = Obj(npcs, "NPC_" + id, "Chars/npc_" + id + "_0", x, y, new Vector2(0.6f, 0.3f));
            var n = go.AddComponent<NpcActor>();
            n.npcId = id;
            n.fromChapter = fromChapter;
            n.range = 1.5f;
            n.interactOffset = new Vector2(0, 0.3f);
        }

        /// <summary>沙地上的輪胎痕（2 格寬的路剛好兩條）。</summary>
        static void Track(int x0, int y0, int x1, int y1, bool horizontal)
        {
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++) Put(decor, x, y, horizontal ? "track_h" : "track_v");
        }

        /// <summary>鐵板上的黃黑警示線方框。</summary>
        static void HazardBox(int x0, int y0, int x1, int y1)
        {
            for (int x = x0 + 1; x < x1; x++) { Put(decor, x, y0, "haz_h"); Put(decor, x, y1, "haz_h"); }
            for (int y = y0 + 1; y < y1; y++) { Put(decor, x0, y, "haz_v"); Put(decor, x1, y, "haz_v"); }
            Put(decor, x0, y0, "haz_ne"); Put(decor, x1, y0, "haz_nw");
            Put(decor, x0, y1, "haz_se"); Put(decor, x1, y1, "haz_sw");
        }

        static void Folk(Transform parent, string id, float x, float y)
        {
            var go = new GameObject("Town_" + id);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, 0);
            var c = go.AddComponent<BoxCollider2D>();
            c.size = new Vector2(0.55f, 0.3f);
            c.offset = new Vector2(0, 0.15f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            var b = new GameObject("Body");
            b.transform.SetParent(go.transform, false);
            var sr = b.AddComponent<SpriteRenderer>();
            sr.sprite = S("Chars/town_" + id);
            var t = go.AddComponent<MarsDiner.Townsfolk>();
            t.townId = id;
            t.range = 1.5f;
            t.interactOffset = new Vector2(0, 0.3f);
        }

        static void Forage(string item, string sprite, float x, float y, int days, int amount = 1)
        {
            var go = Obj(objects, "Forage_" + item, "Objects/" + sprite, x, y, Vector2.zero);
            var f = go.AddComponent<ForageSpot>();
            f.itemId = item;
            f.amount = amount;
            f.respawnDays = days;
            f.spotId = item + "_" + Mathf.RoundToInt(x * 10) + "_" + Mathf.RoundToInt(y * 10);
            f.fullSprite = S("Objects/" + sprite);
            f.emptySprite = S("Objects/forage_empty");
            f.range = 1.1f;
            f.interactOffset = new Vector2(0, 0.3f);
        }

        static void Zone(string name, float cx, float cy, float w, float h, int priority = 0)
        {
            var go = new GameObject("Area_" + name);
            go.transform.SetParent(areas, false);
            go.transform.position = new Vector3(cx, cy, 0);
            var z = go.AddComponent<AreaZone>();
            z.areaName = name;
            z.size = new Vector2(w, h);
            z.priority = priority;
        }

        static void BuildDefaultWorld(Dictionary<string, Tile> tiles)
        {
            T = tiles;
            var rng = new System.Random(2189);
            var root = new GameObject("WorldMap");
            var wm = root.AddComponent<WorldMap>();
            var gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(root.transform, false);
            wm.grid = gridGo.AddComponent<Grid>();
            wm.ground = ground = MakeTilemap(gridGo.transform, "Ground", -5000, false);
            wm.decor = decor = MakeTilemap(gridGo.transform, "Decor", -4800, false);
            wm.walls = walls = MakeTilemap(gridGo.transform, "Walls", -4600, true);
            objects = new GameObject("Objects").transform; objects.SetParent(root.transform, false);
            npcs = new GameObject("NPCs").transform; npcs.SetParent(root.transform, false);
            areas = new GameObject("Areas").transform; areas.SetParent(root.transform, false);

            // ---- 地面：平滑的火星沙（8×8 格一組無縫圖，照座標拼起來）
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    Put(ground, x, y, "sand_" + (x % 8) + "_" + (y % 8));
            // 農地：深色的土
            for (int x = 9; x <= 26; x++)
                for (int y = 7; y <= 17; y++)
                    Put(ground, x, y, "soil_" + (x % 4) + "_" + (y % 4));
            // 小鎮廣場：鉚釘鐵板，大多乾淨，偶爾生鏽、裂痕、通風口
            for (int x = 37; x <= 87; x++)
                for (int y = 27; y <= 58; y++)
                {
                    double r = rng.NextDouble();
                    string t = r < 0.8 ? "metal_p" + rng.Next(23) : r < 0.92 ? "metal_r" + rng.Next(18) : r < 0.95 ? "metal_c" + rng.Next(3) : r < 0.99 ? "metal_v" + rng.Next(4) : "metal_m0";
                    Put(ground, x, y, t);
                }
            // 沙子吹到廣場邊緣
            for (int x = 37; x <= 87; x++) { Put(decor, x, 27, "drift_s"); Put(decor, x, 58, "drift_n"); }
            for (int y = 28; y <= 57; y++) { Put(decor, 37, y, "drift_w"); Put(decor, 87, y, "drift_e"); }
            // 道路：沙地上的輪胎痕（家門口 → 小鎮；岔路 → 氣閘；農場北門 → 荒地）
            Track(27, 15, 44, 16, true);
            Track(43, 17, 44, 26, false);
            Track(45, 15, 52, 16, true);
            Track(51, 5, 52, 14, false);
            Track(51, 3, 62, 4, true);
            Track(17, 19, 18, 25, false);
            Track(17, 26, 36, 27, true);
            // 警示線：圍出建築區、建地區
            // 小鎮規劃：北邊一排主要建築、西邊工作坊、中間廣場、東邊建地、東南角居住圓頂
            HazardBox(41, 47, 83, 57);   // 主要建築區
            HazardBox(51, 31, 64, 45);   // 中央廣場
            HazardBox(66, 31, 85, 45);   // 建地
            // 管線（餐館和實驗室之間）
            for (int x = 67; x <= 73; x++) Put(decor, x, 46, "pipe_h");

            // ---- 牆：地圖邊緣的懸崖
            Fill(walls, 0, 0, 1, H - 1, "cliff");
            Fill(walls, W - 2, 0, W - 1, H - 1, "cliff");
            Fill(walls, 0, 0, W - 1, 1, "cliff");
            Fill(walls, 0, H - 2, W - 1, H - 1, "cliff");
            // 農場圍欄（上方與右方留出入口）
            for (int x = 8; x <= 27; x++) { if (x != 17 && x != 18) Put(walls, x, 18, "fence_rail_h"); Put(walls, x, 6, "fence_rail_h"); }
            for (int y = 7; y <= 17; y++) { Put(walls, 8, y, "fence_rail_v"); if (y != 15 && y != 16) Put(walls, 27, y, "fence_rail_v"); }
            // 氣閘所在的岩脊
            Fill(walls, 54, 5, 68, 12, "cliff");
            Fill(walls, 59, 5, 62, 7, null);
            // 荒地的冰池與岩塊
            Fill(walls, 12, 38, 15, 40, "ice");
            Fill(walls, 22, 35, 24, 37, "cliff");
            Fill(walls, 30, 44, 33, 46, "cliff");
            Fill(walls, 5, 40, 6, 43, "cliff");
            Fill(walls, 24, 52, 26, 54, "cliff");
            Fill(walls, 9, 55, 11, 56, "ice");

            // 廣場的欄杆（南邊、西邊，留出道路的缺口）
            for (int x = 37; x <= 87; x++) if (x < 42 || x > 45) Put(walls, x, 26, "fence_rail_h");
            for (int y = 29; y <= 58; y++) if (y < 40 || y > 42) Put(walls, 36, y, "fence_rail_v");

            // ---- 地面裝飾：碎石、坑洞、苔蘚（荒地比較多石頭）
            for (int i = 0; i < 140; i++)
            {
                int x = rng.Next(2, W - 2), y = rng.Next(2, H - 2);
                if (x >= 8 && x <= 27 && y >= 6 && y <= 18) continue;   // 農場裡面不放
                if (x >= 36 && y >= 26) continue;                         // 小鎮不放
                if (walls.HasTile(new Vector3Int(x, y, 0)) || decor.HasTile(new Vector3Int(x, y, 0))) continue;
                bool wild = x <= 35 && y >= 27;
                double r = rng.NextDouble();
                if (!wild && r < 0.4) continue;
                Put(decor, x, y, r < (wild ? 0.6 : 0.7) ? "rocks_" + rng.Next(3) : r < 0.88 ? "crater" : "moss");
            }

            // ---- 農場
            var farm = new GameObject("FarmArea");
            farm.transform.SetParent(root.transform, false);
            farm.transform.position = new Vector3(9, 7, 0);
            farm.AddComponent<FarmArea>().size = new Vector2Int(18, 11);

            // ---- 室內房間（放在地圖右邊很遠的地方）
            var interiors = new GameObject("Interiors").transform;
            interiors.SetParent(root.transform, false);

            var home = MakeRoom(interiors, "home", "你的家", 150, 0, 10, 8, "floor_wood", "wall_cream");
            home.Add("Bed", "Objects/bed", 2f, 3.4f, new Vector2(1.1f, 1.5f));
            RoomSign(home, "BedSign", 2f, 3.4f, "你的床", "每天晚上打烊後回到這裡睡覺，早上從這裡出門。\n（存檔在每天早上自動進行）", 1.4f, -0.2f);
            home.Add("Rug", "Objects/rug", 5f, 1.4f, Vector2.zero);
            home.Add("Table", "Objects/table_wood", 6.5f, 3.2f, new Vector2(1.4f, 0.4f));
            home.Add("Chair", "Objects/chair", 5.3f, 3.1f, new Vector2(0.5f, 0.3f));
            home.Add("Chair", "Objects/chair", 7.7f, 3.1f, new Vector2(0.5f, 0.3f));
            home.Add("Chest", "Objects/chest", 8.3f, 5.2f, new Vector2(1.1f, 0.5f));
            home.Add("Shelf", "Objects/shelf", 5f, 5.3f, new Vector2(1.2f, 0.5f));
            home.Add("Plant", "Objects/plant", 1.4f, 5.4f, new Vector2(0.5f, 0.4f));
            home.Add("Window", "Objects/window", 3f, 6.2f, Vector2.zero);
            home.Add("Window", "Objects/window", 7f, 6.2f, Vector2.zero);
            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.SetParent(root.transform, false);
            spawn.transform.position = new Vector3(150 + 3.6f, 3.0f, 0);   // 早上在家裡、床邊醒來
            spawn.AddComponent<PlayerSpawn>();
            // 你的家：HAB-01 居住艙（圖片本身就是 12 格寬，不再放大）
            House("home", "你的家", "Objects/home", 33.5f, 17.4f, new Vector2(11.2f, 1.1f), home, 0.85f, -0.55f);
            Obj(objects, "Lantern", "Objects/lantern", 39.4f, 17.3f, new Vector2(0.3f, 0.2f));

            var tank = Obj(objects, "WaterTank", "Objects/water_tank", 29.5f, 12f, new Vector2(1.2f, 0.7f));
            var wt = tank.AddComponent<WaterTank>();
            wt.range = 1.5f;
            wt.interactOffset = new Vector2(0, -0.2f);
            Sign(objects, "FarmSign", 19.6f, 19.3f, "你的農場",
                Ui.Key("1") + " 鋤頭翻土、" + Ui.Key("3~6") + " 播種、" + Ui.Key("2") + " 澆水。\n作物當天有澆水、過夜才會長大；成熟後用任何工具都能收成。\n水壺沒水了，到圍欄東邊的水箱按 " + Ui.Key("E") + " 補水。");

            // ---- 殖民地小鎮
            // 火星餐館
            var diner = MakeRoom(interiors, "diner", "火星餐館", 210, 0, 16, 10, "floor_check", "wall_red");
            diner.Add("NeonSign", "Objects/neon_sign", 8f, 8.6f, Vector2.zero);
            diner.Add("Kitchen", "Objects/kitchen_counter", 8f, 6.1f, new Vector2(2.9f, 1.0f));
            RoomSign(diner, "KitchenSign", 8f, 6.1f, "廚房", "晚上營業時，小鍋和你會在這裡做菜。\n菜色在探勘回來後的「備菜」畫面決定。", 1.6f);
            float[] tx = { 3f, 6.5f, 10f, 13f };
            for (int i = 0; i < tx.Length; i++)
            {
                float ty = i == 3 ? 4.6f : 3.2f;
                diner.Add("Table", "Objects/diner_table", tx[i], ty, new Vector2(1.0f, 0.4f));
                diner.Add("Stool", "Objects/stool", tx[i] - 1f, ty - 0.2f, new Vector2(0.45f, 0.3f));
                diner.Add("Stool", "Objects/stool", tx[i] + 1f, ty - 0.2f, new Vector2(0.45f, 0.3f));
            }
            diner.Add("Jukebox", "Objects/jukebox", 14.3f, 6.3f, new Vector2(0.8f, 0.4f));
            diner.Add("Plant", "Objects/plant", 1.5f, 6.4f, new Vector2(0.5f, 0.4f));
            diner.Add("Plant", "Objects/plant", 4f, 6.4f, new Vector2(0.5f, 0.4f));

            // 指揮中心
            var cmd = MakeRoom(interiors, "command", "指揮中心", 270, 0, 12, 9, "floor_steel", "wall_metal");
            cmd.Add("BigScreen", "Objects/big_screen", 6f, 6.9f, Vector2.zero);
            var boardGo = new GameObject("ColonyBoard");
            boardGo.transform.SetParent(cmd.root, false);
            boardGo.transform.position = new Vector3(cmd.ox + 6f, cmd.oy + 6.4f, 0);
            var board = boardGo.AddComponent<ColonyBoard>();
            board.range = 2.0f;
            cmd.Add("Console", "Objects/console", 2.8f, 4.6f, new Vector2(1.9f, 0.6f));
            cmd.Add("Console", "Objects/console", 9.2f, 4.6f, new Vector2(1.9f, 0.6f));
            cmd.Add("Plant", "Objects/plant", 1.4f, 6.4f, new Vector2(0.5f, 0.4f));
            cmd.Add("Plant", "Objects/plant", 10.6f, 6.4f, new Vector2(0.5f, 0.4f));
            cmd.Add("Crate", "Objects/crate", 10.2f, 1.4f, new Vector2(0.9f, 0.5f));

            // 工作坊
            var shop = MakeRoom(interiors, "workshop", "工作坊", 330, 0, 12, 9, "floor_concrete", "wall_wood");
            shop.Add("ToolRack", "Objects/tool_rack", 6f, 7.0f, Vector2.zero);
            shop.Add("Workbench", "Objects/workbench", 3.2f, 5.5f, new Vector2(1.9f, 0.5f));
            shop.Add("Workbench", "Objects/workbench", 8.8f, 5.5f, new Vector2(1.9f, 0.5f));
            shop.Add("Crate", "Objects/crate", 9.8f, 1.4f, new Vector2(0.9f, 0.5f));
            shop.Add("Crate", "Objects/crate", 9.8f, 2.4f, new Vector2(0.9f, 0.5f));
            shop.Add("Crate", "Objects/crate", 8.8f, 1.4f, new Vector2(0.9f, 0.5f));
            shop.Add("Rover", "Objects/rover", 2.6f, 1.6f, new Vector2(1.8f, 0.6f));
            RoomSign(shop, "BenchSign", 3.2f, 5.5f, "工作台", "阿德正在組裝新的採礦雷射零件。\n裝備升級在晚上的補給站進行。", 1.5f);

            // 生物實驗室
            var lab = MakeRoom(interiors, "lab", "生物實驗室", 390, 0, 12, 9, "floor_cyan", "wall_white");
            lab.Add("Bench", "Objects/lab_bench", 3.2f, 5.5f, new Vector2(1.9f, 0.5f));
            lab.Add("Bench", "Objects/lab_bench", 8.8f, 5.5f, new Vector2(1.9f, 0.5f));
            lab.Add("Tank", "Objects/specimen_tank", 1.5f, 5.7f, new Vector2(0.8f, 0.4f));
            lab.Add("Tank", "Objects/specimen_tank", 10.5f, 5.7f, new Vector2(0.8f, 0.4f));
            lab.Add("Tank", "Objects/specimen_tank", 10.5f, 2.4f, new Vector2(0.8f, 0.4f));
            lab.Add("Shelf", "Objects/shelf", 6f, 6.3f, new Vector2(1.2f, 0.5f));
            lab.Add("Plant", "Objects/plant", 1.4f, 1.4f, new Vector2(0.5f, 0.4f));
            RoomSign(lab, "TankSign", 10.5f, 2.4f, "培養槽", "地底的發光微生物。\n仔細看，每一隻都用同樣的節奏閃爍。", 1.3f, -0.2f);

            // 建築一排在廣場北邊（y = 48），放大 HouseScale 倍
            // 北邊一排：指揮中心｜火星餐館（正中間）｜生物實驗室；西邊：工作坊
            House("command", "指揮中心", "Objects/command", 46f, 49f, new Vector2(3.4f, 1.0f), cmd);
            House("diner", "火星餐館", "Objects/diner", 62f, 49f, new Vector2(5.0f, 1.0f), diner);
            House("lab", "生物實驗室", "Objects/lab", 78f, 49f, new Vector2(3.1f, 1.0f), lab);
            House("workshop", "工作坊", "Objects/workshop", 45f, 36.5f, new Vector2(3.4f, 1.0f), shop);
            var stall = Obj(objects, "SeedStall", "Objects/seed_stall", 49f, 29.8f, new Vector2(2.2f, 1.0f));
            var ss = stall.AddComponent<SeedShopCounter>();
            ss.range = 1.6f;
            ss.interactOffset = new Vector2(0, -0.3f);
            Sign(objects, "TownSign", 41f, 27.6f, "赤岩殖民地", "地球最遠的家。\n北邊是指揮中心、火星餐館和實驗室，西邊是工作坊，種子攤在入口旁邊。\n晚上打烊後可以在補給站蓋新建築，蓋好會出現在廣場東邊的建地上。");

            string[] bids = { "greenhouse", "icemaker", "o2plant", "refinery", "expand", "tower" };
            float[] bx = { 69f, 75.5f, 82f, 69f, 75.5f, 82f };
            float[] by = { 33.5f, 33.5f, 33.5f, 40f, 40f, 40f };
            for (int i = 0; i < bids.Length; i++)
            {
                var go = Obj(objects, "Building_" + bids[i], "Objects/plot_empty", bx[i], by[i], new Vector2(1.8f, 0.9f));
                var b = go.AddComponent<BuildingSlot>();
                b.buildingId = bids[i];
                b.emptySprite = S("Objects/plot_empty");
                b.builtSprite = S("Objects/bld_" + bids[i]);
                b.range = 1.6f;
                b.interactOffset = new Vector2(0, -0.3f);
            }
            float[] lamps = { 41.5f, 51.5f, 57f, 67f, 73f, 83f };
            foreach (var lx in lamps) Obj(objects, "Lamp", "Objects/lamp", lx, 46f, new Vector2(0.3f, 0.3f));
            // 建築之間的小東西
            Obj(objects, "Dish", "Objects/dish", 51.5f, 49.2f, new Vector2(0.7f, 0.3f));
            Obj(objects, "Bins", "Objects/bins", 54.5f, 49.2f, new Vector2(1.5f, 0.4f));
            Obj(objects, "Generator", "Objects/generator", 69.6f, 49.2f, new Vector2(1.0f, 0.4f));
            Obj(objects, "Capsule", "Objects/capsule", 72.6f, 49.2f, new Vector2(0.7f, 0.4f));
            Obj(objects, "LabDevice", "Objects/lab_device", 84f, 49.3f, new Vector2(0.8f, 0.4f));
            Obj(objects, "Drone", "Objects/drone", 60f, 42.6f, Vector2.zero);
            // 西邊：太陽能板、工作坊旁的貨箱
            Obj(objects, "Solar", "Objects/solar", 39.5f, 45.4f, new Vector2(1.6f, 0.4f));
            Obj(objects, "Solar", "Objects/solar", 39.5f, 42.6f, new Vector2(1.6f, 0.4f));
            Obj(objects, "Crate", "Objects/crate_a", 50f, 37.6f, new Vector2(1.9f, 0.6f));
            Obj(objects, "Crate", "Objects/crate_b", 50f, 34.4f, new Vector2(1.9f, 0.6f));
            // 中央廣場：探勘車
            Obj(objects, "RobotRover", "Objects/robot_rover", 58f, 33.6f, new Vector2(1.6f, 0.6f));
            // 東南角：居住圓頂
            Obj(objects, "HabDomes", "Objects/hab_domes", 81f, 27.9f, new Vector2(7.6f, 1.0f));
            Obj(objects, "Dome", "Objects/dome", 86.1f, 27.8f, new Vector2(2.3f, 1.0f));
            Obj(objects, "Crate", "Objects/crate_b", 85.6f, 46.2f, new Vector2(1.9f, 0.6f));

            // NPC：大家都在自己的地方（室內），葛雷第四章才來、站在廣場上
            Npc("lia", 270 + 6f, 3.6f);
            Npc("kettle", 210 + 5.6f, 5.4f);
            Npc("ade", 330 + 6f, 4.2f);
            Npc("mira", 390 + 6f, 4.0f);
            Npc("gray", 59.5f, 46.2f, 4);

            // 殖民地居民：在家附近隨機走動，個性設定在 TownsfolkData.cs
            var folk = new GameObject("Townsfolk").transform;
            folk.SetParent(root.transform, false);
            Folk(folk, "chef", 62f, 46.3f);       // 餐館門口
            Folk(folk, "miner", 55f, 13.5f);      // 往氣閘的路上
            Folk(folk, "alien", 57.5f, 38.5f);        // 廣場
            Folk(folk, "farmer", 17.5f, 12f);     // 你的農場裡
            Folk(folk, "bot", 66f, 40f);          // 整個廣場跑來跑去
            Folk(folk, "mechanic", 45f, 34.3f);   // 工作坊門口
            Folk(folk, "traveler", 46f, 21f);     // 農場和小鎮之間的沙地
            Folk(folk, "officer", 46f, 46.3f);    // 指揮中心門口巡邏
            Folk(folk, "scientist", 20f, 40f);    // 荒地
            Folk(folk, "kid", 52.5f, 31.8f);        // 種子攤附近
            Point(objects, "GatherPoint", 57.5f, 38.5f);   // 美食節時大家聚集的地方

            // ---- 地底氣閘（東南）
            var air = Obj(objects, "Airlock", "Objects/airlock", 61f, 5f, new Vector2(4.2f, 1.0f));
            var ag = air.AddComponent<AirlockGate>();
            ag.range = 1.8f;
            ag.interactOffset = new Vector2(0, -0.5f);
            Sign(objects, "AirlockSign", 56.5f, 2.6f, "地底探勘氣閘", "穿上太空衣、進入地底探勘。\n氧氣用完會被無人機拖回來，背包的東西會掉一半。\n探勘結束後晚上直接回餐館營業。");
            Obj(objects, "Rover", "Objects/rover", 47.5f, 6f, new Vector2(1.8f, 0.6f));

            // ---- 赤岩荒地（西北）：採集點與大石頭
            Sign(objects, "WildSign", 35.5f, 28.6f, "赤岩荒地", "危險，但資源豐富。\n冰晶、火星菇、廢金屬、發光微生物都可以採集，過幾天會再長出來。");
            Forage("ice", "forage_ice", 11f, 37f, 2, 2);
            Forage("ice", "forage_ice", 16.5f, 41.5f, 2, 2);
            Forage("ice", "forage_ice", 11.5f, 41.6f, 2, 1);
            Forage("fungus", "forage_fungus", 6.5f, 30.5f, 2);
            Forage("fungus", "forage_fungus", 9.5f, 45f, 2);
            Forage("fungus", "forage_fungus", 25f, 47f, 2);
            Forage("iron", "forage_scrap", 29.5f, 33f, 3);
            Forage("iron", "forage_scrap", 19.5f, 30.5f, 3);
            Forage("copper", "forage_scrap", 4.5f, 47.5f, 4);
            Forage("microbe", "forage_microbe", 27.5f, 41.5f, 3);
            Forage("microbe", "forage_microbe", 15f, 46.5f, 3);
            Forage("ice", "forage_ice", 13f, 54.5f, 2, 2);
            Forage("fungus", "forage_fungus", 20f, 56f, 2);
            Forage("microbe", "forage_microbe", 31f, 52f, 3);
            Forage("iron", "forage_scrap", 6f, 57f, 3);
            for (int i = 0; i < 22; i++)
            {
                float x = rng.Next(4, 34) + 0.5f, y = rng.Next(28, 58);
                if (walls.HasTile(new Vector3Int((int)x, (int)y, 0))) continue;
                Obj(objects, "Boulder", "Objects/boulder", x, y, new Vector2(1.3f, 0.6f));
            }
            for (int i = 0; i < 6; i++)
            {
                float x = rng.Next(4, 46) + 0.5f, y = rng.Next(2, 5);
                Obj(objects, "Boulder", "Objects/boulder", x, y, new Vector2(1.3f, 0.6f));
            }

            // ---- 地區名稱
            Zone("農場", 17f, 13f, 32f, 24f, 1);
            Zone("赤岩殖民地", 62f, 43f, 52f, 34f, 1);
            Zone("赤岩荒地", 18.5f, 43.5f, 35f, 33f, 1);
            Zone("地底氣閘", 58f, 8f, 26f, 14f, 2);
            Zone("南方沙地", 45f, 6f, 90f, 12f, 0);

            EnsureFolder(Path.GetDirectoryName(PrefabPath).Replace('\\', '/'));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
        }
    }
}
