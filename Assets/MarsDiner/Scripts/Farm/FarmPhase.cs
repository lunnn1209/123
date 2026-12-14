using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// 早上的農場（星露谷式，2.5D 斜俯視）：
    /// 鋤頭翻土 → 播種 → 澆水（水壺沒水到水箱補）→ 有澆水的作物過夜長大 → 成熟後收成。
    /// 有體力限制；番茄、草莓收成後會再長；自動灑水器每天早上幫上下左右 4 格澆水。
    /// 農場格子在 XZ 平面，1 格 = 1 單位，格子 (x, z) 的中心在 (x + 0.5, 0, z + 0.5)。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class FarmPhase : MonoBehaviour
    {
        public Action Finished;

        const float SPEED = 4.2f, REACH = 1.9f, SPRITE_TILT = 35f;
        static readonly Vector3 TANK_POS = new Vector3(-1.7f, 0, 1.2f);
        static readonly Vector3 SHOP_POS = new Vector3(12.2f, 0, 4f);
        static readonly string[] SLOTS = { "hoe", "can", "seed:wheat", "seed:potato", "seed:tomato", "seed:strawberry", "sprinkler" };

        Transform world;
        Camera cam;
        SpriteQuad player;
        Vector3 pPos = new Vector3(4.5f, 0, -1.2f);
        Vector2 facing = new Vector2(0, 1);
        float walkT, time, msgT;
        int slot;
        Vector2Int target;
        bool targetValid, ended;

        MeshRenderer[,] ground;
        SpriteQuad[,] crops;
        GameObject[,] sprinklers;
        Transform cursor;

        Canvas canvas;
        Text infoLabel, hintLabel, msgLabel;
        Image energyFill, waterFill;
        GameObject msgPanel, shopPanel;
        readonly List<Image> slotBg = new List<Image>();
        readonly List<Text> slotCount = new List<Text>();
        readonly List<KeyValuePair<Text, Vector3>> worldLabels = new List<KeyValuePair<Text, Vector3>>();
        readonly List<KeyValuePair<Text, float>> floats = new List<KeyValuePair<Text, float>>();
        readonly List<Vector3> floatWorld = new List<Vector3>();

        // ================================================================ 建立

        void Start()
        {
            cam = GameManager.I.Cam;
            cam.fieldOfView = 42f;
            cam.transform.position = new Vector3(5.2f, 9.6f, -7.2f);
            cam.transform.rotation = Quaternion.Euler(50f, 0, 0);
            GameManager.I.Sun.intensity = 1.15f;
            GameManager.I.SetAmbient(GameState.Hex("#9a7a6a"));

            world = new GameObject("Farm").transform;
            world.SetParent(transform, false);
            BuildSurroundings();
            BuildTiles();

            player = Art.SpriteQuad("astro_idle", world);
            player.transform.localRotation = Quaternion.Euler(SPRITE_TILT, 0, 0);

            var cgo = new GameObject("cursor");
            cgo.transform.SetParent(world, false);
            cgo.AddComponent<MeshFilter>().sharedMesh = Art.Quad(1f, 1f, false, 0.5f);
            var cmr = cgo.AddComponent<MeshRenderer>();
            cmr.sharedMaterial = Art.Glow("tile_cursor", Color.white, 2f);
            cmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cgo.transform.localRotation = Quaternion.Euler(90, 0, 0);
            cursor = cgo.transform;

            BuildUi();
            ShowMsg("第 " + GameState.Day + " 個火星日・早上｜先照顧農場，準備好再出發探勘", 4f);
            RefreshAll();
        }

        GameObject Flat(string name, Vector3 center, float w, float h, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(90, 0, 0);
            go.AddComponent<MeshFilter>().sharedMesh = Art.Quad(w, h, false, 0.5f);
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        void BuildSurroundings()
        {
            int W = GameState.FarmW, H = GameState.FarmH;
            Flat("plain", new Vector3(W / 2f, -0.01f, H / 2f + 4f), 60f, 40f, Art.Solid(GameState.Hex("#b5653c"), 0.1f));
            // 遠景
            Layer("sky_bg", new Vector3(W / 2f, -6f, 46f), 170f, 85f, false);
            Layer("mesa_0", new Vector3(W / 2f, -8f, 40f), 150f, 75f, true);
            Layer("mesa_1", new Vector3(W / 2f, -6f, 32f), 120f, 60f, true);

            // 田地的金屬框與圍欄
            var metal = Art.Solid(GameState.Hex("#8d93a3"), 0.5f, 0.6f);
            Art.Box(world, new Vector3(W / 2f, 0.04f, -0.1f), new Vector3(W + 0.4f, 0.08f, 0.2f), metal, "frame");
            Art.Box(world, new Vector3(W / 2f, 0.04f, H + 0.1f), new Vector3(W + 0.4f, 0.08f, 0.2f), metal, "frame");
            Art.Box(world, new Vector3(-0.1f, 0.04f, H / 2f), new Vector3(0.2f, 0.08f, H + 0.4f), metal, "frame");
            Art.Box(world, new Vector3(W + 0.1f, 0.04f, H / 2f), new Vector3(0.2f, 0.08f, H + 0.4f), metal, "frame");
            for (int i = 0; i <= W; i += 2)
                Art.Box(world, new Vector3(i, 0.35f, H + 0.6f), new Vector3(0.12f, 0.7f, 0.12f), metal, "post");

            // 植物燈
            for (int i = 0; i < 3; i++)
                Art.PointLight(world, new Vector3(1.7f + i * 3.3f, 3.2f, H / 2f), GameState.Hex("#ffe2b8"), 6f, 1.4f);

            // 水箱
            Art.Cylinder(world, TANK_POS + new Vector3(0, 0.6f, 0), new Vector3(1.1f, 0.6f, 1.1f), Art.Solid(GameState.Hex("#3f6fa0"), 0.7f, 0.5f), "tank");
            Art.Box(world, TANK_POS + new Vector3(0, 0.75f, -0.56f), new Vector3(0.5f, 0.35f, 0.04f), Art.Glow(null, GameState.Hex("#7fd0ff"), 2f, false), "tank_gauge");
            Art.Cylinder(world, TANK_POS + new Vector3(0, 1.25f, 0), new Vector3(1.15f, 0.06f, 1.15f), Art.Solid(GameState.Hex("#9aa1b4"), 0.5f, 0.6f), "tank_lid");

            // 種子商店亭
            Art.Box(world, SHOP_POS + new Vector3(0, 0.7f, 0), new Vector3(1.6f, 1.4f, 1.2f), Art.Solid(GameState.Hex("#e3e6ee"), 0.5f), "shop");
            Art.Box(world, SHOP_POS + new Vector3(0, 1.55f, -0.2f), new Vector3(1.9f, 0.12f, 1.5f), Art.Solid(GameState.Hex("#e0622a"), 0.4f), "awning");
            Art.Box(world, SHOP_POS + new Vector3(0, 0.95f, -0.61f), new Vector3(1.0f, 0.5f, 0.04f), Art.Glow(null, GameState.Hex("#8cff7a"), 1.8f, false), "screen");

            // 背景的居住艙
            var white = Art.Solid(GameState.Hex("#e6e9f0"), 0.55f);
            var a = Art.Cylinder(world, new Vector3(3f, 1.1f, 11f), new Vector3(2f, 2f, 2f), white, "hab");
            a.transform.localRotation = Quaternion.Euler(0, 0, 90);
            var b = Art.Cylinder(world, new Vector3(7.4f, 0.95f, 11f), new Vector3(1.7f, 1.6f, 1.7f), white, "hab2");
            b.transform.localRotation = Quaternion.Euler(0, 0, 90);
            Art.Box(world, new Vector3(3f, 1.2f, 9.98f), new Vector3(0.6f, 0.6f, 0.05f), Art.Glow(null, GameState.Hex("#7fd0ff"), 1.6f, false), "win");

            AddWorldLabel("水箱", TANK_POS + new Vector3(0, 1.8f, 0));
            AddWorldLabel("種子商店 [E]", SHOP_POS + new Vector3(0, 2.1f, 0));
        }

        void Layer(string tex, Vector3 bottom, float w, float h, bool cutout)
        {
            var go = new GameObject(tex);
            go.transform.SetParent(world, false);
            go.transform.localPosition = bottom;
            go.AddComponent<MeshFilter>().sharedMesh = Art.Quad(w, h, false);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Art.Glow(tex, Color.white, 1f, cutout);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void BuildTiles()
        {
            int W = GameState.FarmW, H = GameState.FarmH;
            ground = new MeshRenderer[W, H];
            crops = new SpriteQuad[W, H];
            sprinklers = new GameObject[W, H];
            for (int x = 0; x < W; x++)
                for (int z = 0; z < H; z++)
                    ground[x, z] = Flat("tile", new Vector3(x + 0.5f, 0.01f, z + 0.5f), 1f, 1f, Art.Lit("farm_ground", false)).GetComponent<MeshRenderer>();
        }

        void RefreshTile(int x, int z)
        {
            var t = GameState.Farm[x, z];
            ground[x, z].sharedMaterial = Art.Lit(t.Watered ? "farm_wet" : (t.Tilled ? "farm_tilled" : "farm_ground"), false);

            if (t.Crop != null)
            {
                string tex = "crop_" + t.Crop + "_" + GameState.Stage(t);
                if (crops[x, z] == null)
                {
                    crops[x, z] = Art.SpriteQuad(tex, world);
                    crops[x, z].transform.localPosition = new Vector3(x + 0.5f, 0.02f, z + 0.45f);
                    crops[x, z].transform.localRotation = Quaternion.Euler(SPRITE_TILT, 0, 0);
                }
                crops[x, z].Set(tex, false);
            }
            else if (crops[x, z] != null)
            {
                Destroy(crops[x, z].gameObject);
                crops[x, z] = null;
            }

            if (t.Sprinkler && sprinklers[x, z] == null)
            {
                var s = new GameObject("sprinkler").transform;
                s.SetParent(world, false);
                s.localPosition = new Vector3(x + 0.5f, 0, z + 0.5f);
                Art.Cylinder(s, new Vector3(0, 0.2f, 0), new Vector3(0.25f, 0.2f, 0.25f), Art.Solid(GameState.Hex("#b9bdca"), 0.6f, 0.7f), "body");
                Art.Cylinder(s, new Vector3(0, 0.45f, 0), new Vector3(0.4f, 0.05f, 0.4f), Art.Solid(GameState.Hex("#e0a050"), 0.5f), "head");
                Art.Cylinder(s, new Vector3(0, 0.5f, 0), new Vector3(0.12f, 0.04f, 0.12f), Art.Glow(null, GameState.Hex("#7fd0ff"), 2.5f, false), "light");
                sprinklers[x, z] = s.gameObject;
            }
        }

        void RefreshAll()
        {
            for (int x = 0; x < GameState.FarmW; x++)
                for (int z = 0; z < GameState.FarmH; z++) RefreshTile(x, z);
            RefreshHotbar();
        }

        // ================================================================ 主迴圈

        void Update()
        {
            if (ended) return;
            if (GameManager.Blocked)
            {
                // 對話或暫停中：不吃輸入，但畫面（角色位置、HUD、地上標籤）照常更新
                player.transform.localPosition = pPos;
                UpdateUi();
                return;
            }
            float dt = Time.deltaTime;
            time += dt;

            int num = Keys.NumberPressed;
            if (num >= 1 && num <= SLOTS.Length) SelectSlot(num - 1);
            if (Keys.ShopPressed || (Keys.UsePressed && Near(SHOP_POS, 2.2f))) ToggleShop();

            if (shopPanel.activeSelf)
            {
                UpdateUi();
                return;
            }

            // 移動（WASD／方向鍵，可斜走）
            var mv = new Vector2((Keys.Right ? 1 : 0) - (Keys.Left ? 1 : 0), (Keys.Up ? 1 : 0) - (Keys.Down ? 1 : 0));
            if (mv.sqrMagnitude > 0.01f)
            {
                mv.Normalize();
                facing = mv;
                walkT += dt;
                pPos += new Vector3(mv.x, 0, mv.y) * SPEED * dt;
                pPos.x = Mathf.Clamp(pPos.x, -2.6f, GameState.FarmW + 2.8f);
                pPos.z = Mathf.Clamp(pPos.z, -2.4f, GameState.FarmH + 0.3f);
            }
            else walkT = 0;

            string key = walkT > 0 ? ((walkT % 0.3f) < 0.15f ? "astro_walk1" : "astro_walk2") : "astro_idle";
            player.Set(key, facing.x < -0.1f);
            player.transform.localPosition = pPos;

            UpdateTarget();
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (Keys.ActionPressed || (Keys.MouseDown && !overUi)) UseTool();

            UpdateUi();
        }

        bool Near(Vector3 p, float r)
        {
            return new Vector2(pPos.x - p.x, pPos.z - p.z).magnitude < r;
        }

        void UpdateTarget()
        {
            targetValid = false;
            // 滑鼠指到的格子在手搆得到的範圍內，就用滑鼠的；否則用面前那一格
            var ray = cam.ScreenPointToRay(Keys.MousePos);
            if (Mathf.Abs(ray.direction.y) > 1e-4f)
            {
                float t = -ray.origin.y / ray.direction.y;
                var m = ray.origin + ray.direction * t;
                var mt = new Vector2Int(Mathf.FloorToInt(m.x), Mathf.FloorToInt(m.z));
                if (InFarm(mt) && new Vector2(mt.x + 0.5f - pPos.x, mt.y + 0.5f - pPos.z).magnitude <= REACH)
                {
                    target = mt;
                    targetValid = true;
                }
            }
            if (!targetValid)
            {
                var f = new Vector2Int(Mathf.FloorToInt(pPos.x + facing.x * 0.75f), Mathf.FloorToInt(pPos.z + facing.y * 0.75f));
                if (InFarm(f))
                {
                    target = f;
                    targetValid = true;
                }
            }
            cursor.gameObject.SetActive(targetValid);
            if (targetValid) cursor.localPosition = new Vector3(target.x + 0.5f, 0.03f, target.y + 0.5f);
        }

        static bool InFarm(Vector2Int c)
        {
            return c.x >= 0 && c.y >= 0 && c.x < GameState.FarmW && c.y < GameState.FarmH;
        }

        // ================================================================ 工具

        void SelectSlot(int i)
        {
            slot = i;
            RefreshHotbar();
        }

        void UseTool()
        {
            string tool = SLOTS[slot];
            // 水壺在水箱旁邊：補水
            if (tool == "can" && Near(TANK_POS, 1.8f))
            {
                GameState.Water = GameState.MaxWater;
                Float(pPos + Vector3.up * 1.5f, "水壺裝滿了！", Ui.Cyan);
                return;
            }
            if (!targetValid) return;
            var t = GameState.Farm[target.x, target.y];
            var at = new Vector3(target.x + 0.5f, 1.0f, target.y + 0.5f);

            // 成熟的作物：用什麼工具都能收成（跟星露谷一樣）
            if (GameState.IsMature(t))
            {
                var c = GameState.Crop(t.Crop);
                GameState.Storage[c.Id] += c.Yield;
                Story.AddStat("harvested", c.Yield);
                Float(at, "+" + c.Yield + " " + c.Name, GameState.Item(c.Id).Color);
                if (c.Regrow > 0) t.Growth = c.Days - c.Regrow;
                else
                {
                    t.Crop = null;
                    t.Growth = 0;
                }
                RefreshTile(target.x, target.y);
                return;
            }

            if (tool == "hoe")
            {
                if (t.Tilled || t.Sprinkler) return;
                if (!Spend(GameState.TillCost)) return;
                t.Tilled = true;
            }
            else if (tool == "can")
            {
                if (!t.Tilled || t.Watered) return;
                if (GameState.Water <= 0)
                {
                    ShowMsg("水壺空了！走到左邊的水箱旁按 [空白鍵] 補水", 2.5f);
                    return;
                }
                if (!Spend(GameState.WaterCost)) return;
                GameState.Water--;
                t.Watered = true;
            }
            else if (tool.StartsWith("seed:"))
            {
                string id = tool.Substring(5);
                if (!t.Tilled || t.Crop != null || t.Sprinkler) return;
                if (GameState.Seeds[id] <= 0)
                {
                    ShowMsg("沒有" + GameState.Crop(id).SeedName + "了，到右邊的種子商店買", 2.5f);
                    return;
                }
                GameState.Seeds[id]--;
                t.Crop = id;
                t.Growth = 0;
            }
            else if (tool == "sprinkler")
            {
                if (t.Crop != null || t.Sprinkler) return;
                if (GameState.Sprinklers <= 0)
                {
                    ShowMsg("沒有灑水器了，種子商店可以用錢＋礦物做", 2.5f);
                    return;
                }
                GameState.Sprinklers--;
                t.Sprinkler = true;
                t.Tilled = false;
                t.Watered = false;
            }
            RefreshTile(target.x, target.y);
            RefreshHotbar();
        }

        bool Spend(int energy)
        {
            if (GameState.Energy < energy)
            {
                ShowMsg("太累了⋯⋯體力用完，明天再繼續吧（可以直接出發探勘）", 2.5f);
                return false;
            }
            GameState.Energy -= energy;
            return true;
        }

        // ================================================================ UI

        void BuildUi()
        {
            if (canvas == null) canvas = Ui.MakeCanvas(transform);

            var info = Ui.Panel(canvas.transform, 360, "ui_panel", 14, 6);
            Ui.Place((RectTransform)info.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -14), new Vector2(360, 100));
            infoLabel = Ui.Label(info.transform, "", 24, null, false);
            var eb = Ui.Bar(info.transform, GameState.Hex("#8cff7a"), out energyFill);
            Ui.Size(eb, -1, 14);
            var wb = Ui.Bar(info.transform, GameState.Hex("#4fb4ff"), out waterFill);
            Ui.Size(wb, -1, 14);

            var top = Ui.Row(canvas.transform, 10);
            Ui.Place((RectTransform)top.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -14), new Vector2(520, 52));
            top.childAlignment = TextAnchor.MiddleRight;
            Ui.Size(Ui.Button(top.transform, "種子商店 [B]", ToggleShop, 24), 220, 52);
            Ui.Size(Ui.Button(top.transform, "出發探勘 →", Depart, 24), 220, 52);

            var m = Ui.Panel(canvas.transform, 0, "ui_panel", 12, 0);
            Ui.Place((RectTransform)m.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(100, 50));
            msgLabel = Ui.Label(m.transform, "", 24, null, false);
            msgPanel = m.gameObject;

            // 工具列
            var bar = Ui.Image(canvas.transform, "ui_panel");
            Ui.Place(bar.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(SLOTS.Length * 84 + 16, 92));
            for (int i = 0; i < SLOTS.Length; i++)
            {
                int idx = i;
                var s = Ui.Image(bar.transform, "ui_btn");
                Ui.Place(s.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12 + i * 84, 0), new Vector2(76, 76));
                var btn = s.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => SelectSlot(idx));
                var icon = Ui.Image(s.transform, SlotIcon(SLOTS[i]), null, false);
                Ui.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(48, 48));
                var k = Ui.Label(s.transform, (i + 1).ToString(), 12, Ui.Yellow, false);
                Ui.Place(k.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -4), new Vector2(20, 16));
                var cnt = Ui.Label(s.transform, "", 18, Color.white, false, TextAnchor.LowerRight);
                Ui.Outline(cnt, new Color(0.05f, 0.06f, 0.1f), 2);
                Ui.Place(cnt.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-6, 2), new Vector2(60, 24));
                slotBg.Add(s);
                slotCount.Add(cnt);
            }

            var h = Ui.Panel(canvas.transform, 0, "ui_panel", 10, 0);
            Ui.Place((RectTransform)h.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(100, 40));
            hintLabel = Ui.Label(h.transform, "", 18, null, false);

            BuildShop();
        }

        static string SlotIcon(string s)
        {
            if (s == "hoe") return "tool_hoe";
            if (s == "can") return "tool_can";
            if (s == "sprinkler") return "tool_sprinkler";
            return "seed_" + s.Substring(5);
        }

        string SlotName(string s)
        {
            if (s == "hoe") return "鋤頭";
            if (s == "can") return "澆水壺";
            if (s == "sprinkler") return "自動灑水器";
            return GameState.Crop(s.Substring(5)).SeedName;
        }

        void RefreshHotbar()
        {
            for (int i = 0; i < SLOTS.Length; i++)
            {
                slotBg[i].sprite = Art.UiSprite(i == slot ? "ui_header" : "ui_btn");
                string s = SLOTS[i];
                if (s == "can") slotCount[i].text = GameState.Water.ToString();
                else if (s == "sprinkler") slotCount[i].text = GameState.Sprinklers.ToString();
                else if (s.StartsWith("seed:")) slotCount[i].text = GameState.Seeds[s.Substring(5)].ToString();
                else slotCount[i].text = "";
            }
        }

        void UpdateUi()
        {
            infoLabel.text = "第 " + GameState.Day + " 個火星日・早上的農場\n體力 " + Ui.Y(GameState.Energy + "") + "/" + GameState.MaxEnergy +
                             "　水壺 " + Ui.C(GameState.Water + "") + "/" + GameState.MaxWater + "　資金 " + Ui.Y("$" + GameState.Money);
            energyFill.fillAmount = GameState.Energy / (float)GameState.MaxEnergy;
            waterFill.fillAmount = GameState.Water / (float)GameState.MaxWater;
            RefreshHotbar();

            msgT -= Time.deltaTime;
            msgPanel.SetActive(msgT > 0);

            hintLabel.text = Ui.Key("WASD") + " 移動　" + Ui.Key("1~7") + " 換工具　" + Ui.Key("空白鍵/左鍵") + " " + SlotName(SLOTS[slot]) + "：" + ActionHint();

            for (int i = 0; i < worldLabels.Count; i++) PlaceAtWorld(worldLabels[i].Key.rectTransform, worldLabels[i].Value);
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                float t = floats[i].Value - Time.deltaTime;
                var lbl = floats[i].Key;
                floatWorld[i] += Vector3.up * Time.deltaTime * 0.8f;
                if (t <= 0)
                {
                    Destroy(lbl.gameObject);
                    floats.RemoveAt(i);
                    floatWorld.RemoveAt(i);
                    continue;
                }
                floats[i] = new KeyValuePair<Text, float>(lbl, t);
                PlaceAtWorld(lbl.rectTransform, floatWorld[i]);
                var c = lbl.color;
                c.a = Mathf.Clamp01(t / 0.4f);
                lbl.color = c;
            }
        }

        string ActionHint()
        {
            string tool = SLOTS[slot];
            if (tool == "can" && Near(TANK_POS, 1.8f)) return "補滿水壺";
            if (!targetValid) return "走到田邊";
            var t = GameState.Farm[target.x, target.y];
            if (GameState.IsMature(t)) return Ui.Y("收成 " + GameState.Crop(t.Crop).Name);
            if (t.Crop != null)
            {
                var c = GameState.Crop(t.Crop);
                string grow = c.Name + "（" + Mathf.Min(t.Growth, c.Days) + "/" + c.Days + " 天）";
                if (!t.Watered) return grow + (tool == "can" ? "　澆水" : "　今天還沒澆水");
                return grow + "　今天已澆水";
            }
            if (t.Sprinkler) return "自動灑水器（每天早上幫上下左右澆水）";
            switch (tool)
            {
                case "hoe": return t.Tilled ? "已經翻好土了" : "翻土（體力 -" + GameState.TillCost + "）";
                case "can": return t.Tilled ? (t.Watered ? "已經澆過水" : "澆水（體力 -" + GameState.WaterCost + "）") : "先用鋤頭翻土";
                case "sprinkler": return "放置灑水器";
                default: return t.Tilled ? "播種" : "先用鋤頭翻土";
            }
        }

        void BuildShop()
        {
            var v = Ui.CenterPanel(canvas.transform, 760);
            shopPanel = v.gameObject;
            Ui.Header(v.transform, "種子商店");
            Ui.Label(v.transform, "<size=18>每種作物要「有澆水地過夜」滿指定天數才會成熟；番茄、草莓收成後會再長。</size>", 18, new Color(1, 1, 1, 0.75f));
            foreach (var c in GameState.Crops)
            {
                var id = c.Id;
                var row = Ui.Row(v.transform, 10);
                Ui.Size(Ui.Image(row.transform, "seed_" + id, null, false), 36, 36);
                var l = Ui.Label(row.transform, c.SeedName + "　" + Ui.Y("$" + c.SeedPrice) + "\n<size=12>" + c.Days + " 天成熟，收成 ×" + c.Yield + (c.Regrow > 0 ? "，之後每 " + c.Regrow + " 天再收一次" : "") + "</size>", 18);
                Ui.Size(l, -1, -1, 1);
                Ui.Size(Ui.Button(row.transform, "買 1", () => BuySeed(id, 1), 18), 90, 40);
                Ui.Size(Ui.Button(row.transform, "買 5", () => BuySeed(id, 5), 18), 90, 40);
            }
            var sr = Ui.Row(v.transform, 10);
            Ui.Size(Ui.Image(sr.transform, "tool_sprinkler", null, false), 36, 36);
            var sl = Ui.Label(sr.transform, "自動灑水器　" + Ui.Y("$" + GameState.SprinklerPrice) + "＋銅礦 2、鐵礦 1\n<size=12>每天早上自動幫上下左右 4 格澆水（礦物從探勘挖）</size>", 18);
            Ui.Size(sl, -1, -1, 1);
            Ui.Size(Ui.Button(sr.transform, "製作", BuySprinkler, 18), 186, 40);
            Ui.Button(v.transform, "關閉 [B]", ToggleShop, 24);
            shopPanel.SetActive(false);
        }

        void ToggleShop()
        {
            shopPanel.SetActive(!shopPanel.activeSelf);
        }

        void BuySeed(string id, int n)
        {
            int cost = GameState.Crop(id).SeedPrice * n;
            if (GameState.Money < cost)
            {
                ShowMsg("錢不夠（需要 $" + cost + "）", 2f);
                return;
            }
            GameState.Money -= cost;
            GameState.Seeds[id] += n;
            ShowMsg("買了 " + GameState.Crop(id).SeedName + " ×" + n, 1.5f);
        }

        void BuySprinkler()
        {
            if (GameState.Money < GameState.SprinklerPrice)
            {
                ShowMsg("錢不夠（需要 $" + GameState.SprinklerPrice + "）", 2f);
                return;
            }
            foreach (var kv in GameState.SprinklerNeeds)
                if (GameState.Minerals[kv.Key] < kv.Value)
                {
                    ShowMsg(GameState.ItemName(kv.Key) + "不夠（需要 " + kv.Value + "）", 2f);
                    return;
                }
            GameState.Money -= GameState.SprinklerPrice;
            foreach (var kv in GameState.SprinklerNeeds) GameState.Minerals[kv.Key] -= kv.Value;
            GameState.Sprinklers++;
            ShowMsg("做好一個自動灑水器！在工具列第 7 格", 2f);
        }

        void Depart()
        {
            if (ended) return;
            ended = true;
            if (Finished != null) Finished();
        }

        void ShowMsg(string t, float dur)
        {
            if (msgLabel == null) return;
            msgLabel.text = t;
            msgT = dur;
            msgPanel.SetActive(true);
        }

        void AddWorldLabel(string text, Vector3 pos)
        {
            if (canvas == null) canvas = Ui.MakeCanvas(transform);
            var t = Ui.Label(canvas.transform, text, 18, Color.white, false, TextAnchor.MiddleCenter);
            Ui.Outline(t, new Color(0.05f, 0.06f, 0.1f), 2);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(240, 30);
            worldLabels.Add(new KeyValuePair<Text, Vector3>(t, pos));
        }

        void Float(Vector3 pos, string text, Color color)
        {
            var t = Ui.Label(canvas.transform, text, 24, color, false, TextAnchor.MiddleCenter);
            Ui.Outline(t, new Color(0.05f, 0.06f, 0.1f), 2);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(320, 34);
            floats.Add(new KeyValuePair<Text, float>(t, 1.3f));
            floatWorld.Add(pos);
            PlaceAtWorld(t.rectTransform, pos);
        }

        void PlaceAtWorld(RectTransform rt, Vector3 worldPos)
        {
            var sp = cam.WorldToScreenPoint(worldPos);
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, sp, null, out local);
            rt.anchoredPosition = local;
        }
    }
}
