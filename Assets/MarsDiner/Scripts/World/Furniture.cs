using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MarsDiner
{
    public class FurnitureDef
    {
        public string Id, Name, Sprite;
        public int Price, Comfort;
        public Dictionary<string, int> Needs; // 另外要的材料（礦物或螢光絲）
        public bool Flat; // 地毯之類：不擋路、畫在最下面
    }

    /// <summary>
    /// 自由擺放裝飾（v0.52，P3）：按 H 打開家具目錄，買家具、拿出來擺在家裡、溫室農場或戶外。
    /// 擺放模式：滑鼠或面前那一格是位置，左鍵／E 放下，右鍵／X 收回，Q 換下一件，H／ESC 結束。
    /// 所有擺出來的家具加總「舒適度」：每 10 點，每天早上多 10 體力（最多 +30）。
    /// 旗標：fo_&lt;id&gt; 收在倉庫的數量、fp_&lt;n&gt; 擺出來的第 n 件（家具編號×10^8＋(x+1000)×10^4＋(y+1000)）、fp_count 件數。
    /// </summary>
    public static class Furniture
    {
        static Dictionary<string, int> N(params object[] kv)
        {
            var d = new Dictionary<string, int>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = (int)kv[i + 1];
            return d;
        }

        public static readonly FurnitureDef[] All =
        {
            new FurnitureDef { Id = "plant", Name = "火星盆栽", Sprite = "plant", Price = 60, Comfort = 1 },
            new FurnitureDef { Id = "bush", Name = "紅土灌木", Sprite = "bush", Price = 50, Comfort = 1 },
            new FurnitureDef { Id = "stool", Name = "小圓凳", Sprite = "stool", Price = 40, Comfort = 1 },
            new FurnitureDef { Id = "chair", Name = "木椅", Sprite = "chair", Price = 60, Comfort = 1 },
            new FurnitureDef { Id = "table", Name = "木桌", Sprite = "table_wood", Price = 120, Comfort = 2 },
            new FurnitureDef { Id = "shelf", Name = "書架", Sprite = "shelf", Price = 160, Comfort = 2 },
            new FurnitureDef { Id = "bench", Name = "長椅", Sprite = "bench", Price = 140, Comfort = 2 },
            new FurnitureDef { Id = "planter", Name = "花台", Sprite = "planter", Price = 180, Comfort = 2 },
            new FurnitureDef { Id = "lantern", Name = "螢光提燈", Sprite = "lantern", Price = 80, Comfort = 2, Needs = N("glowsilk", 1) },
            new FurnitureDef { Id = "rug", Name = "螢光絲地毯", Sprite = "rug", Price = 150, Comfort = 3, Needs = N("glowsilk", 2), Flat = true },
            new FurnitureDef { Id = "lamp", Name = "路燈", Sprite = "lamp", Price = 150, Comfort = 2, Needs = N("iron", 2) },
            new FurnitureDef { Id = "tree", Name = "火星樹", Sprite = "tree_a", Price = 300, Comfort = 3 },
            new FurnitureDef { Id = "jukebox", Name = "點唱機", Sprite = "jukebox", Price = 500, Comfort = 4, Needs = N("copper", 2, "gold", 1) },
            new FurnitureDef { Id = "fountain", Name = "噴水池", Sprite = "fountain", Price = 800, Comfort = 5, Needs = N("titanium", 3) },
            new FurnitureDef { Id = "monument", Name = "紀念碑", Sprite = "monument", Price = 1200, Comfort = 5, Needs = N("gold", 2, "rare", 1) },
        };

        public static int Index(string id) { for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i; return -1; }
        public static int Owned(string id) { return GameState.Flag("fo_" + id); }
        public static int Width(FurnitureDef d)
        {
            var s = WorldArt.Get("Objects/" + d.Sprite);
            return s == null ? 1 : Mathf.Max(1, Mathf.CeilToInt(s.bounds.size.x - 0.15f));
        }

        public struct Placed { public int Def; public Vector2Int Cell; }

        public static List<Placed> List()
        {
            var l = new List<Placed>();
            int n = GameState.Flag("fp_count");
            for (int i = 0; i < n; i++)
            {
                int v = GameState.Flag("fp_" + i);
                int d = v / 100000000, x = (v / 10000) % 10000 - 1000, y = v % 10000 - 1000;
                if (d >= 0 && d < All.Length) l.Add(new Placed { Def = d, Cell = new Vector2Int(x, y) });
            }
            return l;
        }

        public static void Save(List<Placed> l)
        {
            int old = GameState.Flag("fp_count");
            for (int i = 0; i < old; i++) GameState.Flags.Remove("fp_" + i);
            for (int i = 0; i < l.Count; i++)
                GameState.Flags["fp_" + i] = l[i].Def * 100000000 + (l[i].Cell.x + 1000) * 10000 + (l[i].Cell.y + 1000);
            GameState.Flags["fp_count"] = l.Count;
        }

        public static int Comfort { get { return List().Sum(p => All[p.Def].Comfort); } }
        public static int EnergyBonus { get { return Mathf.Min(30, Comfort / 10 * 10); } }

        public static bool CanBuy(FurnitureDef d)
        {
            if (GameState.Money < d.Price) return false;
            if (d.Needs != null)
                foreach (var kv in d.Needs)
                {
                    int have = GameState.IsMineral(kv.Key) ? GameState.Minerals[kv.Key] : GameState.Storage[kv.Key];
                    if (have < kv.Value) return false;
                }
            return true;
        }

        public static void Buy(FurnitureDef d)
        {
            if (!CanBuy(d)) return;
            GameState.Money -= d.Price;
            if (d.Needs != null)
                foreach (var kv in d.Needs)
                {
                    if (GameState.IsMineral(kv.Key)) GameState.Minerals[kv.Key] -= kv.Value;
                    else GameState.Storage[kv.Key] -= kv.Value;
                }
            GameState.Flags["fo_" + d.Id] = Owned(d.Id) + 1;
        }

        public static string CostText(FurnitureDef d)
        {
            string s = "$" + d.Price;
            if (d.Needs != null) s += "＋" + GameState.ItemsText(d.Needs);
            return s;
        }
    }

    public partial class WorldPhase
    {
        Transform furnitureRoot;
        readonly Dictionary<int, GameObject> furnitureObjs = new Dictionary<int, GameObject>();
        SpriteRenderer ghost;
        int placingDef = -1;
        Vector2Int placeCell;
        bool placeOk;

        /// <summary>讀檔後把擺出來的家具都放回地圖上。</summary>
        void SpawnFurniture()
        {
            var go = new GameObject("Furniture");
            go.transform.SetParent(map.transform, false);
            furnitureRoot = go.transform;
            RebuildFurniture();
        }

        void RebuildFurniture()
        {
            foreach (var o in furnitureObjs.Values) if (o != null) Destroy(o);
            furnitureObjs.Clear();
            var list = Furniture.List();
            for (int i = 0; i < list.Count; i++) furnitureObjs[i] = MakeFurniture(list[i].Def, list[i].Cell, false);
        }

        GameObject MakeFurniture(int def, Vector2Int cell, bool isGhost)
        {
            var d = Furniture.All[def];
            var go = new GameObject("furn_" + d.Id);
            go.transform.SetParent(furnitureRoot, false);
            int w = Furniture.Width(d);
            go.transform.position = map.CellCenter(cell) + new Vector3((w - 1) % 2 == 0 ? 0 : 0.5f, -0.5f, 0);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WorldArt.Get("Objects/" + d.Sprite);
            if (d.Flat) sr.sortingOrder = -4900;
            else WorldArt.Sort(sr);
            if (!isGhost && !d.Flat)
            {
                var col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(w * 0.9f, 0.5f);
                col.offset = new Vector2(0, 0.3f);
            }
            if (!isGhost && !d.Flat && sr.sprite != null && sr.sprite.bounds.size.y >= 1.8f) occluders.Add(sr);
            return go;
        }

        IEnumerable<Vector2Int> Footprint(int def, Vector2Int cell)
        {
            int w = Furniture.Width(Furniture.All[def]);
            int left = cell.x - (w - 1) / 2;
            for (int x = left; x < left + w; x++) yield return new Vector2Int(x, cell.y);
        }

        bool DecorAreaOk()
        {
            return room == null || room.roomName == "你的家" || room.roomName == "溫室農場";
        }

        bool CanPlace(int def, Vector2Int cell)
        {
            if (!DecorAreaOk()) return false;
            var list = Furniture.List();
            foreach (var c in Footprint(def, cell))
            {
                if (map.IsWall(c)) return false;
                var w = map.CellCenter(c);
                if (room != null)
                {
                    if (room.walls != null && room.walls.HasTile(room.walls.WorldToCell(w))) return false;
                    if (room.floor != null && room.floor.GetTile(room.floor.WorldToCell(w)) == null) return false;
                    if (!room.Contains(w)) return false;
                }
                var ft = GameState.FarmAt(c);
                if (ft != null && (ft.Tilled || ft.Crop != null || ft.Sprinkler)) return false;
                if (Vector2.Distance(w, Feet) < 0.75f && !Furniture.All[def].Flat) return false;
                // v0.53：不能擋住門口、告示牌、水箱這些互動點（不然可能把自己關在家裡）
                if (!Furniture.All[def].Flat && interactables != null)
                    foreach (var it in interactables)
                        if (it != null && it.isActiveAndEnabled && Vector2.Distance(w, it.Point) < (it is DoorLink ? 1.6f : 1.1f)) return false;
                foreach (var p in list) foreach (var pc in Footprint(p.Def, p.Cell)) if (pc == c) return false;
                if (!Furniture.All[def].Flat)
                    foreach (var col in Physics2D.OverlapBoxAll(w, new Vector2(0.8f, 0.8f), 0f))
                        if (col != null && !col.isTrigger && col.attachedRigidbody == null) return false;
            }
            return true;
        }

        int FurnitureAt(Vector2Int cell)
        {
            var list = Furniture.List();
            for (int i = list.Count - 1; i >= 0; i--)
                foreach (var c in Footprint(list[i].Def, list[i].Cell)) if (c == cell) return i;
            return -1;
        }

        public void StartPlacing(string id)
        {
            int def = Furniture.Index(id);
            if (def < 0 || Furniture.Owned(id) <= 0) return;
            placingDef = def;
            if (ghost != null) Destroy(ghost.gameObject);
            ghost = MakeFurniture(def, map.WorldToCell(Feet), true).GetComponent<SpriteRenderer>();
            ShowMsg("擺放模式：" + Ui.Y(Furniture.All[def].Name) + "　" + Ui.Key("左鍵/E") + " 放下｜" + Ui.Key("右鍵/X") + " 收回｜" + Ui.Key("Q") + " 換一件｜" + Ui.Key("H") + " 結束", 4f);
        }

        void StopPlacing()
        {
            placingDef = -1;
            if (ghost != null) Destroy(ghost.gameObject);
            ghost = null;
        }

        /// <summary>擺放模式每一幀（可以邊走邊擺）。回傳 true＝這一幀用掉了輸入。</summary>
        bool UpdatePlacing()
        {
            if (placingDef < 0) return false;
            if (Keys.EscPressed || Keys.DecorPressed || !DecorAreaOk()) { StopPlacing(); if (!DecorAreaOk()) ShowMsg("這裡不能擺家具（只能擺在家裡、溫室農場和戶外）。", 2.5f); return true; }
            // 位置：滑鼠指到的格子（手搆得到）或面前那一格
            var m = cam.ScreenToWorldPoint(new Vector3(Keys.MousePos.x, Keys.MousePos.y, 10f));
            var mc = map.WorldToCell(m);
            placeCell = Vector2.Distance((Vector2)map.CellCenter(mc), Feet) <= 3f ? mc : map.WorldToCell(Feet + facing * 1.1f);
            placeOk = CanPlace(placingDef, placeCell);
            var d = Furniture.All[placingDef];
            int w = Furniture.Width(d);
            ghost.transform.position = map.CellCenter(placeCell) + new Vector3((w - 1) % 2 == 0 ? 0 : 0.5f, -0.5f, 0);
            ghost.color = placeOk ? new Color(0.7f, 1f, 0.7f, 0.65f) : new Color(1f, 0.45f, 0.4f, 0.55f);
            ghost.sortingOrder = 30000;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (Keys.NetKeyPressed)
            {
                // 換下一件有庫存的家具
                for (int k = 1; k <= Furniture.All.Length; k++)
                {
                    int n = (placingDef + k) % Furniture.All.Length;
                    if (Furniture.Owned(Furniture.All[n].Id) > 0) { StartPlacing(Furniture.All[n].Id); break; }
                }
                return true;
            }
            if (Keys.RightMouseDown || Keys.PickUpPressed)
            {
                int i = FurnitureAt(placeCell);
                if (i < 0) i = FurnitureAt(map.WorldToCell(Feet + facing * 1.1f));
                if (i >= 0)
                {
                    var list = Furniture.List();
                    var p = list[i];
                    list.RemoveAt(i);
                    Furniture.Save(list);
                    GameState.Flags["fo_" + Furniture.All[p.Def].Id] = Furniture.Owned(Furniture.All[p.Def].Id) + 1;
                    RebuildFurniture();
                    Sfx.Play("click", 0.8f, 0.9f);
                    ShowMsg("收回了" + Furniture.All[p.Def].Name + "。舒適度 " + Furniture.Comfort, 2f);
                }
                return true;
            }
            if (Keys.UsePressed || (Keys.MouseDown && !overUi))
            {
                if (!placeOk) { Sfx.Play("angry", 0.4f, 1.2f); return true; }
                var list = Furniture.List();
                list.Add(new Furniture.Placed { Def = placingDef, Cell = placeCell });
                Furniture.Save(list);
                GameState.Flags["fo_" + d.Id] = Furniture.Owned(d.Id) - 1;
                RebuildFurniture();
                Sfx.Play("plant", 0.9f, 1f);
                Juice.Debris(transform, map.CellCenter(placeCell), GameState.Hex("#ffd27a"), 6, 0.08f, 2f);
                Story.AddStat("decor_placed");
                ShowMsg("擺好了" + d.Name + "！舒適度 " + Furniture.Comfort + (Furniture.EnergyBonus > 0 ? "（每天早上體力 +" + Furniture.EnergyBonus + "）" : "（每 10 點，早上體力 +10）"), 2.5f);
                if (Furniture.Owned(d.Id) <= 0)
                {
                    int next = -1;
                    for (int k = 1; k <= Furniture.All.Length && next < 0; k++)
                    {
                        int n = (placingDef + k) % Furniture.All.Length;
                        if (Furniture.Owned(Furniture.All[n].Id) > 0) next = n;
                    }
                    if (next >= 0) StartPlacing(Furniture.All[next].Id); else StopPlacing();
                }
                return true;
            }
            return false;
        }
    }

    /// <summary>家具目錄：買家具、選要擺哪一件。</summary>
    public class FurniturePanel : MonoBehaviour
    {
        public static bool IsOpen;
        WorldPhase world;
        int openFrame;
        GameObject root;

        public static void Open(WorldPhase w)
        {
            if (IsOpen) return;
            var go = new GameObject("FurniturePanel");
            go.transform.SetParent(w.transform, false);
            go.AddComponent<FurniturePanel>().world = w;
        }

        void Start()
        {
            IsOpen = true;
            ShopScreen.WorldOpen = true;
            openFrame = Time.frameCount;
            Build();
        }

        void Build()
        {
            if (root != null) Destroy(root);
            root = new GameObject("ui");
            root.transform.SetParent(transform, false);
            var canvas = Ui.MakeCanvas(root.transform, 45);
            var shade = Ui.Image(canvas.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.9f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            ScrollRect scroll;
            var v = Ui.ScrollPanel(canvas.transform, 760, 660, out scroll, 12, 6);
            var srt = (RectTransform)scroll.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0, 10);
            srt.sizeDelta = new Vector2(760, 660);
            Ui.Header(v.transform, "家具目錄　舒適度 " + Furniture.Comfort, 28);
            Ui.Label(v.transform, "<size=14>買好的家具按「擺放」，就能擺在" + Ui.Y("家裡、溫室農場或戶外") + "。舒適度每 10 點，每天早上體力 +10（最多 +30）。資金 " + Ui.Y("$" + GameState.Money) + "</size>", 14);
            foreach (var d in Furniture.All)
            {
                var row = Ui.Row(v.transform, 8);
                var ic = Ui.Image(row.transform, "ui_white");
                ic.sprite = WorldArt.Get("Objects/" + d.Sprite);
                ic.color = Color.white;
                ic.preserveAspect = true;
                Ui.Size(ic.rectTransform, 56, 48);
                int owned = Furniture.Owned(d.Id);
                var info = Ui.Label(row.transform, d.Name + "　<size=14><color=#ff8aa8>舒適 +" + d.Comfort + "</color>　" + Furniture.CostText(d) + (owned > 0 ? "　" + Ui.C("倉庫 ×" + owned) : "") + "</size>", 18);
                Ui.Size(info.rectTransform, -1, -1, 1);
                var dd = d;
                var bb = Ui.Button(row.transform, "買", () => { Furniture.Buy(dd); Sfx.Play("coin", 0.8f); Build(); }, 18);
                Ui.SetInteractable(bb, Furniture.CanBuy(d));
                Ui.Size(bb, 70, 40);
                var pb = Ui.Button(row.transform, "擺放", () => { Close(); world.StartPlacing(dd.Id); }, 18);
                Ui.SetInteractable(pb, owned > 0);
                Ui.Size(pb, 90, 40);
            }
            Ui.Button(v.transform, "關閉（H／ESC）", Close, 20, true);
        }

        void Update()
        {
            if (Time.frameCount != openFrame && (Keys.EscPressed || Keys.DecorPressed)) Close();
        }

        void Close()
        {
            Menus.ClosedFrame = Time.frameCount;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            IsOpen = false;
            ShopScreen.WorldOpen = false;
        }
    }
}
