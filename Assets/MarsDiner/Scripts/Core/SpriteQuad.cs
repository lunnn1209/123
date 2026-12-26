using UnityEngine;

namespace MarsDiner
{
    /// <summary>站在 3D 世界裡的像素圖（2.5D 的「2D」那一半）。</summary>
    public class SpriteQuad : MonoBehaviour
    {
        MeshFilter mf;
        MeshRenderer mr;
        string current;
        bool flipped;
        public float Width, Height;

        public void Init(string tex, bool castShadow)
        {
            mf = gameObject.AddComponent<MeshFilter>();
            mr = gameObject.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = castShadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            Set(tex, false);
        }

        public void Set(string tex, bool flip)
        {
            if (tex == current && flip == flipped) return;
            current = tex;
            flipped = flip;
            var t = Art.Tex(tex);
            float ppu = Art.Ppu(tex);
            Width = t.width / ppu;
            Height = t.height / ppu;
            mf.sharedMesh = Art.Quad(Width, Height, flip);
            mr.sharedMaterial = Art.Lit(tex);
        }

        public void SetMaterial(Material m)
        {
            mr.sharedMaterial = m;
        }

        public void SetVisible(bool v)
        {
            mr.enabled = v;
        }
    }
}
