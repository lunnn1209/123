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
        // 72 × 52 格。左下是農場、北邊是殖民地小鎮、西北是荒地、東南是地底氣閘。

        const int W = 72, H = 52;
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

        static void Npc(string id, float x, float y, int fromChapter = 1)
        {
            var go = Obj(npcs, "NPC_" + id, "Chars/npc_" + id + "_0", x, y, new Vector2(0.6f, 0.3f));
            var n = go.AddComponent<NpcActor>();
            n.npcId = id;
            n.fromChapter = fromChapter;
            n.range = 1.5f;
            n.interactOffset = new Vector2(0, 0.3f);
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

            // ---- 地面：火星沙
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    double r = rng.NextDouble();
                    Put(ground, x, y, r < 0.7 ? "sand_0" : r < 0.8 ? "sand_1" : r < 0.9 ? "sand_2" : "sand_3");
                }
            // 荒地（西北）多碎石
            for (int x = 2; x <= 35; x++)
                for (int y = 27; y <= 49; y++)
                    if (rng.NextDouble() < 0.35) Put(ground, x, y, "gravel");
            // 農地
            Fill(ground, 9, 7, 26, 17, "farmland");
            // 小鎮廣場（金屬地板）
            Fill(ground, 37, 27, 68, 48, "metal");
            // 道路：家門口 → 小鎮；岔路 → 氣閘
            Fill(ground, 27, 15, 44, 16, "path");
            Fill(ground, 43, 15, 44, 27, "path");
            Fill(ground, 44, 15, 52, 16, "path");
            Fill(ground, 51, 3, 52, 16, "path");
            Fill(ground, 51, 3, 62, 4, "path");
            Fill(ground, 17, 18, 18, 22, "path");
            Fill(ground, 17, 21, 31, 22, "path");

            // ---- 牆：地圖邊緣的懸崖
            Fill(walls, 0, 0, 1, H - 1, "cliff");
            Fill(walls, W - 2, 0, W - 1, H - 1, "cliff");
            Fill(walls, 0, 0, W - 1, 1, "cliff");
            Fill(walls, 0, H - 2, W - 1, H - 1, "cliff");
            // 農場圍欄（上方與右方留出入口）
            for (int x = 8; x <= 27; x++) { if (x != 17 && x != 18) Put(walls, x, 18, "fence"); Put(walls, x, 6, "fence"); }
            for (int y = 6; y <= 18; y++) { Put(walls, 8, y, "fence"); if (y != 15 && y != 16) Put(walls, 27, y, "fence"); }
            // 氣閘所在的岩脊
            Fill(walls, 54, 5, 68, 12, "cliff");
            Fill(walls, 59, 5, 62, 7, null);
            // 荒地的冰池與岩塊
            Fill(walls, 12, 38, 15, 40, "ice");
            Fill(walls, 22, 35, 24, 37, "cliff");
            Fill(walls, 30, 44, 33, 46, "cliff");
            Fill(walls, 5, 40, 6, 43, "cliff");

            // ---- 地面裝飾
            for (int i = 0; i < 70; i++)
            {
                int x = rng.Next(2, W - 2), y = rng.Next(2, H - 2);
                if (x >= 8 && x <= 27 && y >= 6 && y <= 18) continue;   // 農場裡面不放
                if (x >= 37 && y >= 27) continue;                         // 小鎮不放
                if (walls.HasTile(new Vector3Int(x, y, 0))) continue;
                double r = rng.NextDouble();
                Put(decor, x, y, r < 0.5 ? "pebbles" : r < 0.75 ? "crater" : "moss");
            }

            // ---- 農場
            var farm = new GameObject("FarmArea");
            farm.transform.SetParent(root.transform, false);
            farm.transform.position = new Vector3(9, 7, 0);
            farm.AddComponent<FarmArea>().size = new Vector2Int(18, 11);

            Sign(objects, "Home", 30.5f, 18.2f, "你的家", "火星主廚的小屋。每天早上從這裡出門。\n門前就是農場，往東走是通往小鎮和氣閘的路。",
                "Objects/home", new Vector2(2.7f, 1.4f), new Vector2(0, -0.4f));
            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.SetParent(root.transform, false);
            spawn.transform.position = new Vector3(30.5f, 16.6f, 0);
            spawn.AddComponent<PlayerSpawn>();

            var tank = Obj(objects, "WaterTank", "Objects/water_tank", 29.5f, 12f, new Vector2(1.2f, 0.7f));
            var wt = tank.AddComponent<WaterTank>();
            wt.range = 1.5f;
            wt.interactOffset = new Vector2(0, -0.2f);
            Sign(objects, "FarmSign", 19.6f, 19.3f, "你的農場",
                Ui.Key("1") + " 鋤頭翻土、" + Ui.Key("3~6") + " 播種、" + Ui.Key("2") + " 澆水。\n作物當天有澆水、過夜才會長大；成熟後用任何工具都能收成。\n水壺沒水了，到圍欄東邊的水箱按 " + Ui.Key("E") + " 補水。");

            // ---- 殖民地小鎮
            Sign(objects, "CommandCenter", 43.5f, 41f, "指揮中心", "赤岩殖民地的指揮中心。莉亞指揮官通常在門口。",
                "Objects/command", new Vector2(3.3f, 1.4f), new Vector2(0, -0.4f));
            Sign(objects, "Diner", 54.5f, 41f, "火星餐館", "你的餐館。每天探勘回來之後，晚上在這裡營業。",
                "Objects/diner", new Vector2(4.8f, 1.6f), new Vector2(0, -0.4f));
            Sign(objects, "Workshop", 64.5f, 41f, "工作坊", "工程師阿德的工作坊，到處都是零件。",
                "Objects/workshop", new Vector2(3.3f, 1.4f), new Vector2(0, -0.4f));
            Sign(objects, "Lab", 64.5f, 29.6f, "生物實驗室", "米拉博士的實驗室。窗邊的培養皿在發光。",
                "Objects/lab", new Vector2(2.8f, 1.4f), new Vector2(0, -0.4f));
            var stall = Obj(objects, "SeedStall", "Objects/seed_stall", 47.5f, 29.6f, new Vector2(2.2f, 1.0f));
            var ss = stall.AddComponent<SeedShopCounter>();
            ss.range = 1.6f;
            ss.interactOffset = new Vector2(0, -0.3f);
            Sign(objects, "TownSign", 41f, 27.6f, "赤岩殖民地", "地球最遠的家。\n種子攤在廣場南邊；晚上打烊後可以在補給站蓋新建築，蓋好會出現在廣場中央的建地上。");

            string[] bids = { "greenhouse", "icemaker", "o2plant", "refinery", "expand", "tower" };
            float[] bx = { 39.5f, 44.5f, 49.5f, 54.5f, 59.5f, 66.5f };
            for (int i = 0; i < bids.Length; i++)
            {
                var go = Obj(objects, "Building_" + bids[i], "Objects/plot_empty", bx[i], 33f, new Vector2(1.8f, 0.9f));
                var b = go.AddComponent<BuildingSlot>();
                b.buildingId = bids[i];
                b.emptySprite = S("Objects/plot_empty");
                b.builtSprite = S("Objects/bld_" + bids[i]);
                b.range = 1.6f;
                b.interactOffset = new Vector2(0, -0.3f);
            }
            for (int i = 0; i < 6; i++) Obj(objects, "Lamp", "Objects/lamp", 38f + i * 6f, 37.2f, new Vector2(0.3f, 0.3f));
            Obj(objects, "Solar", "Objects/solar", 39.5f, 46f, new Vector2(1.8f, 0.5f));
            Obj(objects, "Solar", "Objects/solar", 42.5f, 46f, new Vector2(1.8f, 0.5f));
            Obj(objects, "Dome", "Objects/dome", 61.5f, 45.5f, new Vector2(2.4f, 1.2f));
            Obj(objects, "Dome", "Objects/dome", 66f, 45.5f, new Vector2(2.4f, 1.2f));

            Npc("lia", 43.5f, 39.6f);
            Npc("kettle", 56.6f, 39.6f);
            Npc("ade", 62.2f, 39.6f);
            Npc("mira", 61.5f, 30.2f);
            Npc("gray", 51f, 37.8f, 4);

            // ---- 地底氣閘（東南）
            var air = Obj(objects, "Airlock", "Objects/airlock", 61f, 5f, new Vector2(4.2f, 1.0f));
            var ag = air.AddComponent<AirlockGate>();
            ag.range = 1.8f;
            ag.interactOffset = new Vector2(0, -0.5f);
            Sign(objects, "AirlockSign", 56.5f, 2.6f, "地底探勘氣閘", "穿上太空衣、進入地底探勘。\n氧氣用完會被無人機拖回來，背包的東西會掉一半。\n探勘結束後晚上直接回餐館營業。");
            Obj(objects, "Rover", "Objects/rover", 47.5f, 6f, new Vector2(1.8f, 0.6f));

            // ---- 赤岩荒地（西北）：採集點與大石頭
            Sign(objects, "WildSign", 34.5f, 26.4f, "赤岩荒地", "危險，但資源豐富。\n冰晶、火星菇、廢金屬、發光微生物都可以採集，過幾天會再長出來。");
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
            for (int i = 0; i < 16; i++)
            {
                float x = rng.Next(4, 34) + 0.5f, y = rng.Next(28, 48);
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
            Zone("赤岩殖民地", 53f, 38f, 34f, 24f, 1);
            Zone("赤岩荒地", 18f, 38.5f, 34f, 23f, 1);
            Zone("地底氣閘", 58f, 8f, 26f, 14f, 2);
            Zone("南方沙地", 36f, 6f, 72f, 12f, 0);

            EnsureFolder(Path.GetDirectoryName(PrefabPath).Replace('\\', '/'));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
        }
    }
}
