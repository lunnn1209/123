using System.Collections.Generic;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// 把一塊 16x16 的格子做成 3D 網格：實心方塊往後擠出（Z 從 FRONT 到 BACK），
    /// 洞穴裡的空格在最後面放背牆，所以洞穴看起來是凹進去的立體隧道。
    /// 每種貼圖一個 submesh。
    /// </summary>
    public class TerrainChunk : MonoBehaviour
    {
        public const int SIZE = 16;
        public const float FRONT = -0.5f;
        public const float BACK = 1.5f;

        DivePhase dive;
        int cx, cy;
        MeshFilter mf;
        MeshRenderer mr;
        Mesh mesh;

        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> norms = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly Dictionary<string, List<int>> tris = new Dictionary<string, List<int>>();

        public void Init(DivePhase d, int chunkX, int chunkY)
        {
            dive = d;
            cx = chunkX;
            cy = chunkY;
            mf = gameObject.AddComponent<MeshFilter>();
            mr = gameObject.AddComponent<MeshRenderer>();
            mesh = new Mesh();
            mesh.MarkDynamic();
            mf.sharedMesh = mesh;
        }

        void Face(string tex, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            // Unity 的正面是順時針；用法線決定頂點順序
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0)
            {
                var t = b; b = d; d = t;
                var tu = ub; ub = ud; ud = tu;
            }
            List<int> list;
            if (!tris.TryGetValue(tex, out list))
            {
                list = new List<int>();
                tris[tex] = list;
            }
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            norms.Add(normal); norms.Add(normal); norms.Add(normal); norms.Add(normal);
            uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
            list.Add(i); list.Add(i + 1); list.Add(i + 2);
            list.Add(i); list.Add(i + 2); list.Add(i + 3);
        }

        public void Rebuild()
        {
            verts.Clear();
            norms.Clear();
            uvs.Clear();
            foreach (var l in tris.Values) l.Clear();

            float d = BACK - FRONT;
            for (int gy = cy * SIZE; gy < Mathf.Min((cy + 1) * SIZE, DivePhase.ROWS); gy++)
            {
                for (int gx = cx * SIZE; gx < Mathf.Min((cx + 1) * SIZE, DivePhase.COLS); gx++)
                {
                    float x0 = gx, x1 = gx + 1, y0 = -(gy + 1), y1 = -gy;
                    byte t = dive.Cell(gx, gy);
                    if (t == DivePhase.EMPTY)
                    {
                        if (gy >= DivePhase.SURF)
                        {
                            var wall = dive.WallTex(gx, gy);
                            Face(wall, new Vector3(x0, y0, BACK), new Vector3(x0, y1, BACK), new Vector3(x1, y1, BACK), new Vector3(x1, y0, BACK), Vector3.back,
                                new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                        }
                        continue;
                    }
                    var tex = dive.TileTex(t, gx, gy);
                    // 正面
                    Face(tex, new Vector3(x0, y0, FRONT), new Vector3(x0, y1, FRONT), new Vector3(x1, y1, FRONT), new Vector3(x1, y0, FRONT), Vector3.back,
                        new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                    // 上面（地表、洞穴地板）
                    if (!dive.Solid(gx, gy - 1))
                        Face(tex, new Vector3(x0, y1, FRONT), new Vector3(x0, y1, BACK), new Vector3(x1, y1, BACK), new Vector3(x1, y1, FRONT), Vector3.up,
                            new Vector2(0, 0), new Vector2(0, d), new Vector2(1, d), new Vector2(1, 0));
                    // 下面（洞穴天花板）
                    if (!dive.Solid(gx, gy + 1))
                        Face(tex, new Vector3(x0, y0, FRONT), new Vector3(x0, y0, BACK), new Vector3(x1, y0, BACK), new Vector3(x1, y0, FRONT), Vector3.down,
                            new Vector2(0, 0), new Vector2(0, d), new Vector2(1, d), new Vector2(1, 0));
                    // 左右側壁
                    if (!dive.Solid(gx - 1, gy))
                        Face(tex, new Vector3(x0, y0, FRONT), new Vector3(x0, y1, FRONT), new Vector3(x0, y1, BACK), new Vector3(x0, y0, BACK), Vector3.left,
                            new Vector2(0, 0), new Vector2(0, 1), new Vector2(d, 1), new Vector2(d, 0));
                    if (!dive.Solid(gx + 1, gy))
                        Face(tex, new Vector3(x1, y0, FRONT), new Vector3(x1, y1, FRONT), new Vector3(x1, y1, BACK), new Vector3(x1, y0, BACK), Vector3.right,
                            new Vector2(0, 0), new Vector2(0, 1), new Vector2(d, 1), new Vector2(d, 0));
                }
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            var keys = new List<string>();
            foreach (var kv in tris) if (kv.Value.Count > 0) keys.Add(kv.Key);
            mesh.subMeshCount = keys.Count;
            var mats = new Material[keys.Count];
            for (int i = 0; i < keys.Count; i++)
            {
                mesh.SetTriangles(tris[keys[i]], i);
                // 稀土結晶會發光
                if (keys[i] == "ore_rare") Art.Tex("ore_rare", true);
                mats[i] = keys[i] == "ore_rare" ? Art.Glow("ore_rare", Color.white, 1.5f, false) : Art.Lit(keys[i], false, true);
            }
            mesh.RecalculateBounds();
            mr.sharedMaterials = mats;
        }
    }
}
