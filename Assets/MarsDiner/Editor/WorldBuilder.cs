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
    /// 新增地圖磚：把 96×96 PNG（48×48 的圖用最近點放大 2 倍）放進 Resources/World/Tiles，執行 Rebuild Tiles and Palette。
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
        static readonly string[] WallPrefixes = { "cliff", "ice", "fence", "wall", "water", "glass" };

        // ---------------------------------------------------------------- 匯入設定

        public static void ApplySpriteSettings(TextureImporter ti, string path)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            // v0.79：1 格 = 96 像素（48 個美術像素放大 2 倍），縮小顯示時每個像素都一樣大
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
        // 90 × 66 格。中間是有圍牆的殖民地（家、餐館、農場都在裡面），西邊是荒地，東南是地底氣閘。

        const int W = 90, H = 66;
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
            // 碰撞箱蓋住整棟建築（只留最上面一點點），人物就不會走到房子後面被擋住
            var bsr = b.GetComponent<SpriteRenderer>();
            var bcol = b.GetComponent<BoxCollider2D>();
            if (bsr != null && bsr.sprite != null && bcol != null)
            {
                var sz = bsr.sprite.bounds.size;
                float w = sz.x * 0.97f;
                float h = Mathf.Max(footprint.y, sz.y - 0.5f / scale);
                bcol.size = new Vector2(w, h);
                bcol.offset = new Vector2(0, h / 2f);
            }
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
            go.transform.SetParent(b.transform, true); // 門跟著建築：還沒蓋好（藏起來）就進不去
        }

        /// <summary>
        /// v0.36 開墾：宿舍艙，以及每棟「要自己蓋」的建築都掛 BuildGate（沒蓋就藏起來），
        /// 旁邊放一個鷹架建地（ConstructionSite，按 E 打開建造選單）。
        /// </summary>
        static void GateColony(Transform root)
        {
            float[][] dorms = { new[] { 66.8f, 57.6f }, new[] { 72.6f, 57.6f }, new[] { 66.8f, 52.4f } };
            for (int i = 0; i < dorms.Length; i++)
                Obj(objects, "Dorm_" + (i + 1), "Objects/dorm", dorms[i][0], dorms[i][1], new Vector2(2.8f, 0.9f));
            foreach (var b in GameState.Buildings)
            {
                if (b.House == null) continue;
                var h = FindDeep(root, b.House);
                if (h == null) { Debug.LogWarning("[MarsDiner] 找不到建築 " + b.House); continue; }
                h.gameObject.AddComponent<BuildGate>().buildingId = b.Id;
                var site = Obj(objects, "Site_" + b.Id, "Objects/scaffold", h.position.x, h.position.y, new Vector2(1.8f, 0.5f));
                site.transform.localScale = Vector3.one * 1.8f; // 鷹架放大，遠遠就看得到
                var cs = site.AddComponent<ConstructionSite>();
                cs.buildingId = b.Id;
                cs.range = 3f;
                cs.interactOffset = new Vector2(0, -0.3f);
            }
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = FindDeep(c, name); if (r != null) return r; }
            return null;
        }

        /// <summary>溫室農場（v0.35）：東門外圓頂入口 → 56×40 的大溫室，草地隨意耕種，有池塘、果樹、灌木。</summary>
        static void BuildGreenhouseFarm(Transform interiors)
        {
            const int W2 = 56, H2 = 40;
            var f = MakeRoom(interiors, "farm", "溫室農場", 680, 0, W2, H2, "grass_0", "glass_wall");
            var rng = new System.Random(35);
            // 草地換成幾種花樣
            for (int x = 1; x < W2 - 1; x++)
                for (int y = 1; y < H2 - 2; y++) Put(f.floor, x, y, "grass_" + rng.Next(4));
            // 兩側也是玻璃牆
            for (int y = 1; y < H2 - 2; y++) { Put(f.walls, 0, y, "glass_wall"); Put(f.walls, W2 - 1, y, "glass_wall"); }
            int gap = W2 / 2;
            // 入口的石板路與小廣場
            for (int y = 0; y <= 3; y++) { Put(f.floor, gap - 1, y, "path"); Put(f.floor, gap, y, "path"); }
            for (int x = gap - 3; x <= gap + 2; x++) Put(f.floor, x, 4, "path");
            // 池塘（水擋路，旁邊可以裝水）
            float pcx = 44f, pcy = 27f, prx = 6.5f, pry = 4.2f;
            for (int x = 36; x <= 52; x++)
                for (int y = 21; y <= 33; y++)
                {
                    float ex = (x + 0.5f - pcx) / prx, ey = (y + 0.5f - pcy) / pry;
                    if (ex * ex + ey * ey <= 1f) Put(f.walls, x, y, "water_" + ((x + y) % 2));
                }
            var pond = new GameObject("PondWater");
            pond.transform.SetParent(f.root, false);
            pond.transform.position = new Vector3(680 + pcx, pcy - pry - 0.4f, 0);
            var wt = pond.AddComponent<WaterTank>();
            wt.range = 2.2f;
            // 樹：上緣一排、池塘旁幾棵果樹（腳下有碰撞）
            float[][] trees =
            {
                new[] { 3f, 35.2f, 0 }, new[] { 7.5f, 35.6f, 1 }, new[] { 12f, 35.2f, 0 }, new[] { 17f, 35.6f, 0 }, new[] { 22f, 35.2f, 1 },
                new[] { 33f, 35.4f, 0 }, new[] { 38f, 35.6f, 1 }, new[] { 50.5f, 35.2f, 0 }, new[] { 53f, 31f, 1 },
                new[] { 35f, 30.5f, 1 }, new[] { 52.5f, 22.5f, 0 }, new[] { 2.6f, 14f, 1 }, new[] { 53.2f, 9f, 0 },
            };
            foreach (var t in trees)
                f.Add("Tree", t[2] > 0 ? "Objects/tree_b" : "Objects/tree_a", t[0], t[1], new Vector2(0.9f, 0.5f));
            float[][] bushes = { new[] { 31.5f, 34.6f }, new[] { 45f, 34.8f }, new[] { 40f, 20.6f }, new[] { 48.6f, 20.4f }, new[] { 1.8f, 24f }, new[] { 54f, 16f } };
            foreach (var b in bushes) f.Add("Bush", "Objects/bush", b[0], b[1], new Vector2(0.9f, 0.4f));
            f.Add("Sprinkler", "Objects/sprinkler", gap + 3.2f, 2.4f, new Vector2(0.4f, 0.3f));
            // v0.37 加工機：入口左邊一排（紀錄牆交齊才啟用）
            for (int i = 0; i < Kitchen.Machines.Length; i++)
            {
                var m = Kitchen.Machines[i];
                var mgo = f.Add("Machine_" + m.Id, m.Sprite, gap - 11f + i * 3.2f, 5.6f, new Vector2(1.1f, 0.4f));
                mgo.transform.localScale = Vector3.one * 1.6f; // 跟其他家具差不多大
                var ms = mgo.AddComponent<MachineSpot>();
                ms.machineId = m.Id;
                ms.range = 1.6f;
                ms.interactOffset = new Vector2(0, -0.6f);
            }
            RoomSign(f, "MachineSign", gap - 14.2f, 5.6f, "加工區",
                "烘乾機、果醬鍋、醃漬桶：放原料進去，隔天（醃漬桶 2 天）拿加工品。\n加工品一定是極品★，可以做果醬鬆餅、醃菇甲殼丼、紅土披薩。\n機器要在你家的「開墾紀錄牆」交齊收集包才會啟用。", 1.3f, -0.2f);
            f.Add("ToolRack", "Objects/tool_rack", gap - 4.2f, 1.6f, new Vector2(1.2f, 0.4f));
            RoomSign(f, "FarmSign", gap + 2.6f, 1.6f, "溫室農場",
                "整片草地都能用鋤頭翻土耕種（石板路、樹、池塘除外）。\n池塘邊按 " + Ui.Key("E") + " 可以把水壺裝滿。\n作物當天有澆水、過夜才會長大；成熟後用任何工具都能收成。", 1.4f, -0.2f);
            // 可耕種範圍：整個溫室（Tillable 會排除石板路、水、樹）
            var area = new GameObject("FarmArea");
            area.transform.SetParent(f.root, false);
            area.transform.position = new Vector3(680 + 1, 1, 0);
            area.AddComponent<FarmArea>().size = new Vector2Int(W2 - 2, H2 - 3);
            // 入口：東門外的圓頂
            House("farm", "溫室農場", "Objects/dome", 83.4f, 40.6f, new Vector2(3.6f, 1.0f), f, 1.6f);
            Zone("溫室農場入口", 82f, 39f, 10f, 6f, 2);
        }

        /// <summary>補給站裡的櫃台：家具＋按 E 打開補給站畫面的指定分頁。</summary>
        static void SupplyDesk(Room r, string name, string sprite, float fx, float fy, Vector2 footprint, int tab, string label)
        {
            var go = r.Add(name, sprite, fx, fy, footprint);
            var c = go.AddComponent<MarsDiner.SupplyCounter>();
            c.tab = tab;
            c.label = label;
            c.range = 1.6f;
            c.interactOffset = new Vector2(0, -0.6f);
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

        // 兩塊農田的位置（存檔的舊農場座標會搬到這裡，見 GameState.MigrateFarmCell）
        static readonly Vector2Int FarmA = GameState.FarmAOrigin, FarmASize = GameState.FarmASize;
        static readonly Vector2Int FarmB = GameState.FarmBOrigin, FarmBSize = GameState.FarmBSize;

        /// <summary>殖民地裡的一個區塊：鋪一般鐵板，外圈畫黃黑警示線。</summary>
        static void Block(System.Random rng, int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                {
                    double r = rng.NextDouble();
                    string t = r < 0.8 ? "metal_p" + rng.Next(23) : r < 0.92 ? "metal_r" + rng.Next(18) : r < 0.95 ? "metal_c" + rng.Next(3) : r < 0.99 ? "metal_v" + rng.Next(4) : "metal_m0";
                    Put(ground, x, y, t);
                }
            HazardBox(x0, y0, x1, y1);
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

            // ================================================================
            // 地圖規劃（v0.12，照概念圖）：
            //   中間偏右上是有圍牆的「赤岩殖民地」（x 24~77、y 23~63，右下角缺一塊）。
            //   殖民地裡：西北角你家｜北邊指揮中心、實驗室｜西邊工作坊、工業區｜正中間火星餐館＋露天座位
            //            ｜東邊農場與溫室圓頂｜南邊倉庫區＋種子攤。區塊之間是深色的道路。
            //   西門外是赤岩荒地，南門外往東南走是地底氣閘。
            // ================================================================

            // ---- 地面：平滑的火星沙（8×8 格一組無縫圖，照座標拼起來）
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    Put(ground, x, y, "sand_" + (x % 8) + "_" + (y % 8));

            // ---- 殖民地：先整片鋪道路，再把每個區塊鋪成鐵板、畫警示線
            for (int x = 25; x <= 76; x++)
                for (int y = 24; y <= 62; y++)
                {
                    if (x >= 51 && y <= 30) continue;          // 右下角缺口（殖民地外面）
                    Put(ground, x, y, "road_" + rng.Next(10));
                }
            Block(rng, 25, 54, 60, 62);   // 北：你家、指揮中心、實驗室
            Block(rng, 25, 49, 32, 53);   // 西：工作坊
            Block(rng, 25, 34, 34, 44);   // 西南：工業區（建地）
            Block(rng, 38, 34, 51, 50);   // 中：火星餐館＋露天座位
            Block(rng, 55, 31, 76, 50);   // 東：農場、溫室圓頂
            Block(rng, 64, 51, 76, 62);   // 東北：第二塊農田
            Block(rng, 25, 24, 28, 30);   // 南：倉庫（左）
            Block(rng, 33, 24, 50, 30);   // 南：倉庫（右）、種子攤
            // v0.35：農田搬到東門外的「溫室農場」（獨立區塊），殖民地裡不再有農田
            // 東門到溫室農場入口的小路
            for (int x = 77; x <= 86; x++)
                for (int y = 37; y <= 40; y++) Put(ground, x, y, "road_" + rng.Next(10));
            for (int x = 66; x <= 75; x += 3) Put(decor, x, 38, "guide_r");
            // 管線：你家 → 指揮中心 → 實驗室
            for (int x = 39; x <= 42; x++) Put(decor, x, 58, "pipe_h");
            for (int x = 51; x <= 52; x++) Put(decor, x, 58, "pipe_h");

            // ---- 地上的黃色指路箭頭：你家 → 南門 → 接駁探測車（v0.20）
            for (int y = 52; y >= 33; y -= 3) Put(decor, 36, y, "guide_d");
            for (int x = 35; x >= 32; x -= 3) Put(decor, x, 32, "guide_l");
            for (int y = 30; y >= 24; y -= 3) Put(decor, 30, y, "guide_d");
            for (int x = 31; x <= 33; x += 2) Put(decor, x, 21, "guide_r");

            // ---- 殖民地外面：沙地上的輪胎痕（南門 → 氣閘；西門 → 荒地）
            Track(30, 15, 31, 22, false);
            Track(30, 13, 52, 14, true);
            Track(51, 5, 52, 12, false);
            Track(51, 3, 62, 4, true);
            Track(12, 45, 23, 46, true);

            // ---- 牆：地圖邊緣的懸崖
            Fill(walls, 0, 0, 1, H - 1, "cliff");
            Fill(walls, W - 2, 0, W - 1, H - 1, "cliff");
            Fill(walls, 0, 0, W - 1, 1, "cliff");
            Fill(walls, 0, H - 2, W - 1, H - 1, "cliff");
            // 殖民地圍牆（西門 y 45~48、南門 x 29~32）
            for (int x = 25; x <= 76; x++) Put(walls, x, 63, "wall_c_h");
            for (int x = 25; x <= 50; x++) if (x < 29 || x > 32) Put(walls, x, 23, "wall_c_h");
            for (int x = 52; x <= 76; x++) Put(walls, x, 30, "wall_c_h");
            for (int y = 24; y <= 62; y++) if (y < 45 || y > 48) Put(walls, 24, y, "wall_c_v");
            for (int y = 31; y <= 62; y++) if (y < 37 || y > 40) Put(walls, 77, y, "wall_c_v"); // 東門 y 37~40（往溫室農場）
            for (int y = 24; y <= 29; y++) Put(walls, 51, y, "wall_c_v");
            Put(walls, 24, 63, "wall_c_es"); Put(walls, 77, 63, "wall_c_ws");
            Put(walls, 24, 23, "wall_c_en"); Put(walls, 51, 23, "wall_c_wn");
            Put(walls, 51, 30, "wall_c_es"); Put(walls, 77, 30, "wall_c_wn");
            Put(walls, 24, 44, "wall_c_post_v"); Put(walls, 24, 49, "wall_c_post_v");
            Put(walls, 77, 36, "wall_c_post_v"); Put(walls, 77, 41, "wall_c_post_v");
            Put(walls, 28, 23, "wall_c_post_h"); Put(walls, 33, 23, "wall_c_post_h");
            // 氣閘所在的岩脊
            Fill(walls, 54, 5, 68, 12, "cliff");
            Fill(walls, 59, 5, 62, 7, null);
            // 荒地的冰池與岩塊
            Fill(walls, 12, 38, 15, 40, "ice");
            Fill(walls, 19, 35, 21, 37, "cliff");
            Fill(walls, 5, 40, 6, 43, "cliff");
            Fill(walls, 19, 52, 21, 54, "cliff");
            Fill(walls, 9, 55, 11, 56, "ice");
            Fill(walls, 2, 60, 5, 62, "cliff");

            // ---- 地面裝飾：碎石、坑洞、苔蘚（荒地比較多石頭；殖民地裡面不放）
            for (int i = 0; i < 160; i++)
            {
                int x = rng.Next(2, W - 2), y = rng.Next(2, H - 2);
                if (x >= 23 && x <= 78 && y >= 22 && y <= 64 && !(x >= 52 && y <= 29)) continue;
                if (walls.HasTile(new Vector3Int(x, y, 0)) || decor.HasTile(new Vector3Int(x, y, 0))) continue;
                bool wild = x <= 22 && y >= 24;
                double r = rng.NextDouble();
                if (!wild && r < 0.4) continue;
                Put(decor, x, y, r < (wild ? 0.6 : 0.7) ? "rocks_" + rng.Next(3) : r < 0.88 ? "crater" : "moss");
            }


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
            // v0.37：開墾紀錄牆（收集包），掛在右邊的牆上
            var wall = home.Add("RecordWall", "Objects/record_wall", 7f, 6.0f, Vector2.zero);
            var rw = wall.AddComponent<RecordWall>();
            rw.range = 1.5f;
            rw.interactOffset = new Vector2(0, -1.3f);
            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.SetParent(root.transform, false);
            spawn.transform.position = new Vector3(150 + 3.6f, 3.0f, 0);   // 早上在家裡、床邊醒來
            spawn.AddComponent<PlayerSpawn>();
            // 你的家：HAB-01 居住艙，在殖民地西北角
            House("home", "你的家", "Objects/home", 33.8f, 55.4f, new Vector2(11.2f, 1.1f), home, 0.85f, -0.55f);

            var tank = Obj(objects, "WaterTank", "Objects/water_tank", 57.4f, 46.6f, new Vector2(1.2f, 0.7f));
            var wt = tank.AddComponent<WaterTank>();
            wt.range = 1.5f;
            wt.interactOffset = new Vector2(0, -0.2f);
            Sign(objects, "FarmSign", 74.6f, 41.8f, "往溫室農場 →",
                "出東門就是溫室農場：一整片草地都可以耕種，裡面還有池塘可以裝水。\n" + Ui.Key("1") + " 鋤頭翻土、" + Ui.Key("3~6") + " 播種、" + Ui.Key("2") + " 澆水。作物當天有澆水、過夜才會長大。");

            // ---- 溫室農場（v0.35）：跟村莊分開的一大塊區域，從東門走過去
            BuildGreenhouseFarm(interiors);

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
            RoomSign(shop, "BenchSign", 3.2f, 5.5f, "工作台", "阿德正在組裝新的採礦雷射零件。\n裝備升級在南邊倉庫區的補給站。", 1.5f);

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

            // ---- 殖民地的建築
            House("command", "指揮中心", "Objects/command", 46.6f, 54.4f, new Vector2(3.4f, 1.0f), cmd);
            House("lab", "生物實驗室", "Objects/lab", 56.6f, 54.4f, new Vector2(3.1f, 1.0f), lab);
            House("workshop", "工作坊", "Objects/workshop", 28.8f, 49.4f, new Vector2(3.4f, 1.0f), shop);
            House("diner", "火星餐館", "Objects/diner", 45.1f, 41.4f, new Vector2(5.0f, 1.0f), diner);

            // 南邊倉庫區：種子攤、貨箱
            var stall = Obj(objects, "SeedStall", "Objects/seed_stall", 46.5f, 26.0f, new Vector2(2.2f, 1.0f));
            var ss = stall.AddComponent<SeedShopCounter>();
            ss.range = 1.6f;
            ss.interactOffset = new Vector2(0, -0.3f);
            Sign(objects, "TownSign", 25.8f, 43.4f, "赤岩殖民地", "地球最遠的家。\n西北角是你家，北邊是指揮中心和實驗室，正中間是火星餐館。\n西邊是工作坊和工業區、東邊是農場、南邊倉庫區有種子攤。\n南邊倉庫區的補給站可以升級裝備、蓋新建築，蓋好會出現在各區的建地上。");
            Obj(objects, "Crate", "Objects/crate_b", 26.6f, 27.6f, new Vector2(1.9f, 0.6f));
            Obj(objects, "Crate", "Objects/crate_a", 26.6f, 24.8f, new Vector2(1.9f, 0.6f));
            Obj(objects, "Bins", "Objects/bins", 34.8f, 28.4f, new Vector2(1.5f, 0.4f));
            Obj(objects, "RobotRover", "Objects/robot_rover", 49.4f, 25.4f, new Vector2(1.6f, 0.6f));

            // ---- 補給站（v0.34）：原本打烊後的補給站畫面，改成殖民地南邊倉庫區的一棟建築
            var sup = MakeRoom(interiors, "supply", "殖民地補給站", 600, 0, 16, 10, "floor_concrete", "wall_metal");
            SupplyDesk(sup, "UpgradeDesk", "Objects/workbench", 3.2f, 6.0f, new Vector2(1.9f, 0.5f), 0, "補給站櫃台：裝備升級・火把・信標・賣礦・殖民地建設");
            SupplyDesk(sup, "DinerDesk", "Objects/console", 8f, 6.0f, new Vector2(1.9f, 0.6f), 1, "餐館經營：員工・裝潢・評價");
            SupplyDesk(sup, "ResearchDesk", "Objects/lab_bench", 12.8f, 6.0f, new Vector2(1.9f, 0.5f), 2, "料理研發：提升菜價");
            sup.Add("Crate", "Objects/crate", 1.6f, 1.4f, new Vector2(0.9f, 0.5f));
            sup.Add("Crate", "Objects/crate", 1.6f, 2.4f, new Vector2(0.9f, 0.5f));
            sup.Add("Crate", "Objects/crate", 14.4f, 1.4f, new Vector2(0.9f, 0.5f));
            sup.Add("Shelf", "Objects/shelf", 5.6f, 7.2f, new Vector2(1.2f, 0.5f));
            sup.Add("Shelf", "Objects/shelf", 10.4f, 7.2f, new Vector2(1.2f, 0.5f));
            sup.Add("Plant", "Objects/plant", 14.6f, 7.2f, new Vector2(0.5f, 0.4f));
            House("supply", "補給站", "Objects/hab_domes", 40.4f, 25.6f, new Vector2(8.4f, 1.0f), sup, 1.0f);
            Sign(objects, "SupplySign", 45.4f, 29.4f, "殖民地補給站", "升級裝備、買火把和返回信標、賣礦物、蓋新建築、雇員工、買裝潢、研發料理，都在這裡。\n早上出門探勘前順路來一趟吧！");

            // 建地：工業區（製冰機、精煉廠、通訊塔）、餐館旁（擴建座位）、農場（溫室、製氧機）
            string[] bids = { "greenhouse", "icemaker", "o2plant", "refinery", "expand", "tower" };
            float[] bx = { 60.6f, 27.6f, 74.6f, 27.6f, 41.0f, 31.8f };
            float[] by = { 46.6f, 40.2f, 40.4f, 34.9f, 35.2f, 34.9f };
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
            // 工業區的小東西
            Obj(objects, "Solar", "Objects/solar", 31.8f, 42.4f, new Vector2(1.6f, 0.4f));
            Obj(objects, "Dish", "Objects/dish", 31.0f, 40.0f, new Vector2(0.7f, 0.3f));
            Obj(objects, "Capsule", "Objects/capsule", 33.2f, 40.2f, new Vector2(0.7f, 0.4f));
            // 北邊：建築之間
            Obj(objects, "Solar", "Objects/solar", 27.0f, 60.8f, new Vector2(1.6f, 0.4f));
            Obj(objects, "Generator", "Objects/generator", 40.6f, 55.2f, new Vector2(1.0f, 0.4f));
            Obj(objects, "Bins", "Objects/bins", 51.8f, 55.0f, new Vector2(1.5f, 0.4f));
            // 餐館前的露天座位
            float[,] tables = { { 41.2f, 38.6f }, { 43.0f, 38.6f }, { 47.4f, 38.6f }, { 49.4f, 38.6f }, { 47.4f, 35.8f }, { 49.4f, 35.8f } };
            for (int i = 0; i < tables.GetLength(0); i++)
            {
                Obj(objects, "PatioTable", "Objects/diner_table", tables[i, 0], tables[i, 1], new Vector2(0.9f, 0.4f));
                Obj(objects, "PatioStool", "Objects/stool", tables[i, 0], tables[i, 1] - 0.7f, new Vector2(0.4f, 0.25f));
            }
            float[,] lamps = { { 38.8f, 34.8f }, { 50.8f, 34.8f }, { 38.8f, 41.0f }, { 50.8f, 41.0f }, { 34.6f, 50.6f }, { 61.4f, 50.6f }, { 25.6f, 44.6f }, { 25.6f, 48.8f } };
            for (int i = 0; i < lamps.GetLength(0); i++) Obj(objects, "Lamp", "Objects/lamp", lamps[i, 0], lamps[i, 1], new Vector2(0.3f, 0.3f));
            Obj(objects, "Drone", "Objects/drone", 46.0f, 33.4f, Vector2.zero);
            // 東邊：兩座溫室圓頂（可以進去）
            var gha = MakeRoom(interiors, "greenhouse_a", "水耕溫室", 450, 0, 18, 10, "floor_steel", "wall_white");
            for (int i = 0; i < 7; i++)
            {
                gha.Add("Plant", "Objects/plant", 2f + i * 2.3f, 7.0f, new Vector2(0.5f, 0.4f));
                gha.Add("Plant", "Objects/plant", 2f + i * 2.3f, 4.8f, new Vector2(0.5f, 0.4f));
            }
            gha.Add("Tank", "Objects/specimen_tank", 1.5f, 1.8f, new Vector2(0.8f, 0.4f));
            gha.Add("Tank", "Objects/specimen_tank", 16.5f, 1.8f, new Vector2(0.8f, 0.4f));
            gha.Add("Bench", "Objects/lab_bench", 13.2f, 2.2f, new Vector2(1.9f, 0.5f));
            gha.Add("Bench", "Objects/lab_bench", 4.6f, 2.2f, new Vector2(1.9f, 0.5f));
            RoomSign(gha, "HydroSign", 13.2f, 2.2f, "水耕架", "小禾在這裡用水耕試種火星作物。\n葉子上有一層細細的紅色沙塵——在火星，連空氣都帶著鐵鏽味。", 1.5f);
            House("greenhouse_a", "水耕溫室", "Objects/greenhouse_a", 70.2f, 45.6f, new Vector2(8f, 1.0f), gha, 1.4f, 0f);

            var ghb = MakeRoom(interiors, "greenhouse_b", "生態圓頂", 520, 0, 20, 11, "floor_cyan", "wall_white");
            for (int i = 0; i < 7; i++)
                for (int j = 0; j < 2; j++)
                    ghb.Add("Plant", "Objects/plant", 2f + i * 2.6f, 4.6f + j * 2.8f, new Vector2(0.5f, 0.4f));
            ghb.Add("Tank", "Objects/specimen_tank", 1.5f, 1.8f, new Vector2(0.8f, 0.4f));
            ghb.Add("Tank", "Objects/specimen_tank", 18.5f, 1.8f, new Vector2(0.8f, 0.4f));
            ghb.Add("Shelf", "Objects/shelf", 16.2f, 2.0f, new Vector2(1.2f, 0.5f));
            ghb.Add("Crate", "Objects/crate", 3.4f, 1.6f, new Vector2(0.9f, 0.5f));
            ghb.Add("Crate", "Objects/crate", 4.4f, 1.6f, new Vector2(0.9f, 0.5f));
            RoomSign(ghb, "EcoSign", 10f, 8.3f, "生態圓頂", "四座圓頂連在一起的小型生態圈，旁邊的儲氧罐把植物產生的氧氣送進殖民地。\n這裡的空氣，是整個赤岩最新鮮的。", 1.6f, -1.0f);
            House("greenhouse_b", "生態圓頂", "Objects/greenhouse_b", 70.3f, 32.0f, new Vector2(8.5f, 1.0f), ghb, 1.35f, -0.26f);

            // NPC：大家都在自己的地方（室內），葛雷第四章才來、站在廣場上
            Npc("lia", 270 + 6f, 3.6f);
            Npc("kettle", 210 + 5.6f, 5.4f);
            Npc("ade", 330 + 6f, 4.2f);
            Npc("mira", 390 + 6f, 4.0f);
            Npc("gray", 44.2f, 34.8f, 4);
            GateColony(root.transform);

            // 殖民地居民：在家附近隨機走動，個性設定在 TownsfolkData.cs
            var folk = new GameObject("Townsfolk").transform;
            folk.SetParent(root.transform, false);
            Folk(folk, "chef", 45.1f, 39.8f);     // 餐館門口的露天座位
            Folk(folk, "miner", 50f, 16f);        // 往氣閘的路上
            Folk(folk, "alien", 44f, 37f);        // 露天座位
            Folk(folk, "farmer", 60f, 38f);       // 農場裡
            Folk(folk, "bot", 44f, 52f);          // 整個殖民地跑來跑去
            Folk(folk, "mechanic", 28.8f, 47f);   // 工作坊門口
            Folk(folk, "traveler", 36f, 17f);     // 南門外的沙地
            Folk(folk, "officer", 46.6f, 52.2f);  // 指揮中心門口巡邏
            Folk(folk, "scientist", 12f, 43f);    // 西門外的荒地
            Folk(folk, "kid", 43f, 28.4f);        // 種子攤附近
            Point(objects, "GatherPoint", 45f, 37f);   // 美食節時大家聚集的地方

            // ---- 地底氣閘（東南）
            var air = Obj(objects, "Airlock", "Objects/airlock", 61f, 5f, new Vector2(4.2f, 1.0f));
            var ag = air.AddComponent<AirlockGate>();
            ag.range = 1.8f;
            ag.interactOffset = new Vector2(0, -0.5f);
            Sign(objects, "GateSign", 37.4f, 53.0f, "往南門・出發探勘", "沿著地上的黃色箭頭走：先往南、經過餐館西側，再往西到南門。\n出南門右手邊就是接駁探測車，按 E 就能出發探勘。");
            Sign(objects, "AirlockSign", 56.2f, 7.4f, "地底探勘氣閘", "穿上太空衣、進入地底探勘。\n氧氣用完會被無人機拖回來，背包的東西會掉一半。\n探勘結束後晚上直接回餐館營業。");
            Obj(objects, "Rover", "Objects/rover", 47.5f, 6f, new Vector2(1.8f, 0.6f));

            // ---- 南門外的接駁探測車：不用走到東南邊也能直接出發探勘（v0.19）
            var shuttle = Obj(objects, "RoverShuttle", "Objects/rover", 34.6f, 19.4f, new Vector2(1.8f, 0.6f));
            var sg = shuttle.AddComponent<AirlockGate>();
            sg.prompt = "搭接駁探測車去氣閘，出發探勘";
            sg.range = 2.6f;
            sg.interactOffset = new Vector2(0, -0.4f);

            // ---- 赤岩荒地（西北）：採集點與大石頭
            Sign(objects, "WildSign", 22.2f, 49.6f, "赤岩荒地", "危險，但資源豐富。\n冰晶、火星菇、廢金屬、發光微生物都可以採集，過幾天會再長出來。");
            Forage("ice", "forage_ice", 11f, 37f, 2, 2);
            Forage("ice", "forage_ice", 16.5f, 41.5f, 2, 2);
            Forage("ice", "forage_ice", 11.5f, 41.6f, 2, 1);
            Forage("fungus", "forage_fungus", 6.5f, 30.5f, 2);
            Forage("fungus", "forage_fungus", 9.5f, 45f, 2);
            Forage("fungus", "forage_fungus", 19.5f, 49.5f, 2);
            Forage("iron", "forage_scrap", 17.5f, 32.6f, 3);
            Forage("iron", "forage_scrap", 19.5f, 30.5f, 3);
            Forage("copper", "forage_scrap", 4.5f, 47.5f, 4);
            Forage("microbe", "forage_microbe", 17.5f, 39.5f, 3);
            Forage("microbe", "forage_microbe", 15f, 51f, 3);
            Forage("ice", "forage_ice", 13f, 54.5f, 2, 2);
            Forage("fungus", "forage_fungus", 20f, 56f, 2);
            Forage("microbe", "forage_microbe", 17.5f, 58f, 3);
            Forage("iron", "forage_scrap", 6f, 57f, 3);
            for (int i = 0; i < 24; i++)
            {
                float x = rng.Next(3, 22) + 0.5f, y = rng.Next(26, 62);
                if (walls.HasTile(new Vector3Int((int)x, (int)y, 0))) continue;
                if (y >= 43 && y <= 48 && x >= 11) continue;   // 不要擋住往西門的路
                Obj(objects, "Boulder", "Objects/boulder", x, y, new Vector2(1.3f, 0.6f));
            }
            for (int i = 0; i < 6; i++)
            {
                float x = rng.Next(4, 46) + 0.5f, y = rng.Next(2, 5);
                Obj(objects, "Boulder", "Objects/boulder", x, y, new Vector2(1.3f, 0.6f));
            }

            // ---- 地區名稱
            Zone("赤岩殖民地", 50.5f, 43f, 54f, 41f, 1);
            Zone("殖民地農場", 66f, 46f, 22f, 33f, 2);
            Zone("赤岩荒地", 12f, 45f, 24f, 42f, 1);
            Zone("地底氣閘", 61f, 8f, 26f, 14f, 2);
            Zone("南方沙地", 45f, 11f, 90f, 22f, 0);

            EnsureFolder(Path.GetDirectoryName(PrefabPath).Replace('\\', '/'));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
        }
    }
}
