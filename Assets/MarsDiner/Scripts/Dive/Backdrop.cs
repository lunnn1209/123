using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// 出氣閘後的遠景（v0.83）：每個潛點一套圖（Tools/art/backdrop.py 畫的）。
    /// 天空、會飄的雲、三層山、平原上的沙丘，放在不同深度，走動時自然產生視差。
    /// </summary>
    public partial class DivePhase
    {
        const float FAR = 56f; // 遠景離多遠（跟地圖寬度無關）

        // 每一層：離多遠、一個像素幾個世界單位（跟 backdrop.py 的 U、B 要一樣）、地面離圖的下緣幾個像素
        static readonly float[] BG_Z = { 101f, 86f, 73f, 36f };
        static readonly float[] BG_U = { 0.28f, 0.245f, 0.215f, 0.125f };
        static readonly float[] BG_B = { 72f, 57f, 42f, 4f };

        /// <summary>沙塵暴天整片遠景比較濁。</summary>
        static Color BackTint { get { return Weather.IsDust ? new Color(0.90f, 0.76f, 0.64f) : Color.white; } }

        void BuildBackdrop()
        {
            var bg = new GameObject("backdrop").transform;
            bg.SetParent(world, false);
            string id = "bg_" + DiveSite.Current.Id + "_";
            var tint = BackTint;
            Layer(bg, id + "sky", 116f, 0.30f, -44f, tint, false);
            for (int i = 0; i < 4; i++) Layer(bg, id + i, BG_Z[i], BG_U[i], -BG_B[i] * BG_U[i], tint, true);

            // 雲是半透明的，用 SpriteRenderer；慢慢往右飄，飄出去就從另一邊回來
            var t = Art.Tex(id + "cloud");
            var sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0f), 1f / 0.29f, 0, SpriteMeshType.FullRect);
            var drift = new GameObject("clouds");
            drift.transform.SetParent(bg, false);
            drift.transform.localPosition = new Vector3(COLS / 2f, -SURF + 14f, 112f);
            for (int i = -2; i <= 2; i++)
            {
                var go = new GameObject("cloud_" + i);
                go.transform.SetParent(drift.transform, false);
                go.transform.localPosition = new Vector3(i * t.width * 0.29f, 0, 0);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.color = tint;
            }
            var cd = drift.AddComponent<CloudDrift>();
            cd.Width = t.width * 0.29f;
            cd.Speed = Weather.IsDust ? 3.2f : 0.9f;
        }

        /// <summary>一層遠景；圖左右接得起來，直接排過去。bottom＝比地面高多少。</summary>
        void Layer(Transform parent, string tex, float z, float unit, float bottom, Color tint, bool cutout)
        {
            var t = Art.Tex(tex);
            float w = t.width * unit, h = t.height * unit;
            for (int i = -1; i <= 1; i++)
            {
                var go = new GameObject(tex);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(COLS / 2f + i * w, -SURF + bottom, z);
                go.AddComponent<MeshFilter>().sharedMesh = Art.Quad(w, h, false);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Art.Glow(tex, tint, 1f, cutout);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }
    }

    /// <summary>雲慢慢飄。</summary>
    public class CloudDrift : MonoBehaviour
    {
        public float Width = 100f, Speed = 1f;
        float x0, t;

        void Start() { x0 = transform.localPosition.x; }

        void Update()
        {
            t = Mathf.Repeat(t + Time.deltaTime * Speed, Width);
            var p = transform.localPosition;
            transform.localPosition = new Vector3(x0 + t, p.y, p.z);
        }
    }
}
