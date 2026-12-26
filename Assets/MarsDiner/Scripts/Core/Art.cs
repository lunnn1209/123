using System.Collections.Generic;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// 載入像素圖（Resources/Art）、建立材質與像素立牌。
    /// v0.79：全部的圖由 Tools/art 的程式畫。列在 art_hd.txt 的圖 1 世界單位 = 96 像素
    /// （48 個美術像素，存檔前先放大 2 倍），用雙線性縮小，每個像素都一樣大；其他的 16 像素、點取樣。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    // 靜態資料都是唯讀或在標題畫面手動重設，不需要 Unity 6.5+ 的自動清除
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class Art
    {
        public const float PPU = 16f;
        public const float HdPPU = 96f;
        static HashSet<string> hd;

        /// <summary>v0.79：這張圖幾個像素算 1 世界單位（清單在 Resources/art_hd.txt）。</summary>
        public static float Ppu(string name) { return IsHd(name) ? HdPPU : PPU; }

        static bool IsHd(string name)
        {
            if (hd == null)
            {
                hd = new HashSet<string>();
                var t = Resources.Load<TextAsset>("art_hd");
                if (t != null) foreach (var s in t.text.Split('\n')) if (s.Trim() != "") hd.Add(s.Trim());
            }
            return hd.Contains(name);
        }

        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static Font font;

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.Load<Font>("Fonts/Cubic11");
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Texture2D Tex(string name, bool repeat = false)
        {
            Texture2D t;
            if (!textures.TryGetValue(name, out t) || t == null)
            {
                t = Resources.Load<Texture2D>("Art/" + name);
                if (t == null)
                {
                    Debug.LogError("[MarsDiner] 找不到圖片 Resources/Art/" + name);
                    t = Texture2D.whiteTexture;
                }
                else
                {
                    t.filterMode = IsHd(name) && !name.StartsWith("portrait_") ? FilterMode.Bilinear : FilterMode.Point; // 頭像只會放大，用銳利的
                    t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                }
                textures[name] = t;
            }
            else if (repeat && t != Texture2D.whiteTexture && t.wrapMode != TextureWrapMode.Repeat)
            {
                t.wrapMode = TextureWrapMode.Repeat;
            }
            return t;
        }

        /// <summary>UI 用的九宮格圖：PPU 50，在 1280x720 畫布上邊框是 2 倍像素。</summary>
        /// <summary>v0.56：新風格 UI 圖的九宮格邊寬（左、下、右、上），沒列的用呼叫時給的 border。</summary>
        static readonly Dictionary<string, Vector4> UiBorders = new Dictionary<string, Vector4>
        {
            { "ui_panel", new Vector4(8, 8, 8, 8) },
            { "ui_btn_danger", new Vector4(11, 3, 11, 3) },
            { "ui_btn_danger_hover", new Vector4(11, 3, 11, 3) },
        };

        public static Sprite UiSprite(string name, int border = 4)
        {
            Sprite s;
            if (sprites.TryGetValue(name, out s) && s != null) return s;
            var t = Tex(name);
            Vector4 b4;
            if (border == 0 || !UiBorders.TryGetValue(name, out b4)) b4 = new Vector4(border, border, border, border);
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 50f, 0,
                SpriteMeshType.FullRect, b4);
            sprites[name] = s;
            return s;
        }

        /// <summary>一般圖示用（不切九宮格），PPU 8 = 2 倍像素。</summary>
        public static Sprite IconSprite(string name)
        {
            return UiSprite(name, 0);
        }

        // ------------------------------------------------------------ 材質

        static Shader FindShader(string urpName, string fallback)
        {
            var s = Shader.Find(urpName);
            if (s == null) s = Shader.Find(fallback);
            return s;
        }

        static Material BaseLit()
        {
            var m = Resources.Load<Material>("Materials/MD_Lit");
            return m != null ? new Material(m) : new Material(FindShader("Universal Render Pipeline/Lit", "Standard"));
        }

        static Material BaseUnlit()
        {
            var m = Resources.Load<Material>("Materials/MD_Unlit");
            return m != null ? new Material(m) : new Material(FindShader("Universal Render Pipeline/Unlit", "Unlit/Texture"));
        }

        public static void MakeCutout(Material m)
        {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = 2450;
        }

        static void SetTex(Material m, Texture2D t, Color c)
        {
            m.SetTexture("_BaseMap", t);
            m.SetColor("_BaseColor", c);
            m.mainTexture = t;
            m.color = c;
        }

        /// <summary>受光照的像素圖材質（去背）。</summary>
        public static Material Lit(string tex, bool cutout = true, bool repeat = false)
        {
            var key = "lit:" + tex + cutout + repeat;
            Material m;
            if (materials.TryGetValue(key, out m) && m != null) return m;
            m = BaseLit();
            SetTex(m, Tex(tex, repeat), Color.white);
            m.SetFloat("_Smoothness", 0.08f);
            m.SetFloat("_Metallic", 0f);
            if (cutout) MakeCutout(m);
            materials[key] = m;
            return m;
        }

        /// <summary>單色受光材質（3D 道具用）。</summary>
        public static Material Solid(Color c, float smooth = 0.25f, float metal = 0f)
        {
            var key = "solid:" + ColorUtility.ToHtmlStringRGBA(c) + smooth + metal;
            Material m;
            if (materials.TryGetValue(key, out m) && m != null) return m;
            m = BaseLit();
            SetTex(m, Texture2D.whiteTexture, c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            materials[key] = m;
            return m;
        }

        /// <summary>不受光照的材質；intensity &gt; 1 會在 Bloom 下發光（霓虹、雷射）。</summary>
        public static Material Glow(string tex, Color c, float intensity, bool cutout = true)
        {
            var key = "glow:" + tex + ColorUtility.ToHtmlStringRGBA(c) + intensity + cutout;
            Material m;
            if (materials.TryGetValue(key, out m) && m != null) return m;
            m = BaseUnlit();
            var t = tex == null ? Texture2D.whiteTexture : Tex(tex);
            SetTex(m, t, new Color(c.r * intensity, c.g * intensity, c.b * intensity, c.a));
            if (cutout) MakeCutout(m);
            materials[key] = m;
            return m;
        }

        // ------------------------------------------------------------ 像素立牌

        /// <summary>底部置中的四邊形，正面朝向 -Z（鏡頭方向）。</summary>
        public static Mesh Quad(float w, float h, bool flip, float pivotY = 0f)
        {
            var key = w + "x" + h + flip + pivotY;
            Mesh m;
            if (meshes.TryGetValue(key, out m) && m != null) return m;
            m = new Mesh();
            float y0 = -h * pivotY, y1 = h * (1f - pivotY);
            m.vertices = new[] { new Vector3(-w / 2, y0, 0), new Vector3(-w / 2, y1, 0), new Vector3(w / 2, y1, 0), new Vector3(w / 2, y0, 0) };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            float u0 = flip ? 1f : 0f, u1 = flip ? 0f : 1f;
            m.uv = new[] { new Vector2(u0, 0), new Vector2(u0, 1), new Vector2(u1, 1), new Vector2(u1, 0) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            meshes[key] = m;
            return m;
        }

        /// <summary>建立一張像素立牌（尺寸依圖片像素和 Ppu），腳底在物件原點。</summary>
        public static SpriteQuad SpriteQuad(string tex, Transform parent, bool castShadow = true)
        {
            var go = new GameObject("sprite_" + tex);
            go.transform.SetParent(parent, false);
            var sq = go.AddComponent<SpriteQuad>();
            sq.Init(tex, castShadow);
            return sq;
        }

        /// <summary>v0.80：把一張圖立在場景裡（腳底在 pos）。glow &gt; 0 的不受光照，暗的地方也看得清楚。</summary>
        public static SpriteQuad Stand(string tex, Transform parent, Vector3 pos, float glow = 0f)
        {
            var s = SpriteQuad(tex, parent, false);
            s.transform.localPosition = pos;
            if (glow > 0f) s.SetMaterial(Glow(tex, Color.white, glow));
            return s;
        }

        public static GameObject Box(Transform parent, Vector3 center, Vector3 size, Material mat, string name = "box")
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static GameObject Cylinder(Transform parent, Vector3 center, Vector3 size, Material mat, string name = "cyl")
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static Light PointLight(Transform parent, Vector3 pos, Color c, float range, float intensity, bool shadows = false)
        {
            var go = new GameObject("light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }
    }

}
