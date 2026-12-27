using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.81：白天走進餐館，看到的要跟晚上營業是同一間店——紅色卡座、白桌子、吊燈、護牆板、圓窗和同一塊霓虹招牌。
    /// 地圖還是原本的 WorldMap，這裡只在載入時換掉圖片、補上牆上的東西。
    /// </summary>
    public partial class WorldPhase
    {
        void MatchDiner()
        {
            var r = map.GetComponentsInChildren<InteriorRoom>(true).FirstOrDefault(x => x.name == "Room_diner");
            if (r == null) return;
            var o = r.transform.position;
            var all = r.GetComponentsInChildren<SpriteRenderer>(true);
            // 桌子排成左右兩排，中間留走道；卡座放在每張桌子兩邊，桌子畫在前面
            var stools = all.Where(x => x.name == "Stool").ToList();
            var tables = all.Where(x => x.name == "Table").ToList();
            Vector2[] at = { new Vector2(3.7f, 2.3f), new Vector2(12.3f, 2.3f), new Vector2(3.7f, 4.7f), new Vector2(12.3f, 4.7f) };
            for (int i = 0; i < tables.Count && i < at.Length; i++)
            {
                var tb = tables[i];
                tb.sprite = WorldArt.FromArt("n_table", true);
                tb.transform.position = o + (Vector3)at[i];
                WorldArt.Sort(tb);
                for (int k = 0; k < 2 && stools.Count > 0; k++)
                {
                    var st = stools[0];
                    stools.RemoveAt(0);
                    st.sprite = WorldArt.FromArt("n_booth", true);
                    st.transform.position = o + new Vector3(at[i].x + (k == 0 ? -1.12f : 1.12f), at[i].y + 0.22f, 0);
                    WorldArt.Sort(st);
                }
            }
            foreach (var sr in all)
            {
                if (sr.name == "Plant") { sr.transform.position += new Vector3(0, 0.6f, 0); WorldArt.Sort(sr); }
                if (sr.name != "NeonSign") continue;
                sr.sprite = WorldArt.FromArt("sign_frame", true);
                sr.transform.localScale = new Vector3(0.62f, 0.62f, 1);
                sr.transform.position = o + new Vector3(8f, 8.55f, 0);
                Piece(r.transform, "sign_glow", sr.transform.position, 0.62f).sortingOrder = WorldArt.Order(sr.transform.position.y) + 1;
            }
            for (int x = 1; x < 15; x++) Piece(r.transform, "n_wains", o + new Vector3(x + 0.5f, 8f, 0), 1f).sortingOrder = -4500;
            foreach (float x in new[] { 2.4f, 5f, 11f, 13.6f }) { var w = Piece(r.transform, "porthole", o + new Vector3(x, 8.75f, 0), 0.42f); w.sortingOrder = -4490; }
            foreach (float x in new[] { 3.7f, 12.3f }) Piece(r.transform, "n_lamp", o + new Vector3(x, 8.6f, 0), 0.75f).sortingOrder = -4480;
        }

        static SpriteRenderer Piece(Transform parent, string art, Vector3 pos, float k)
        {
            var go = new GameObject(art);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(k, k, 1);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WorldArt.FromArt(art, true);
            return sr;
        }
    }
}
