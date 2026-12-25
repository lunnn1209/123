using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.74 第 2 章加長的地底目標（都在冰窟層 40～66 公尺，位置由 PlaceTaskItems 決定）：
    /// - 冰樣（q_icesample）：從上到下一層一份，碰到就採。
    /// - 支撐架（q_brace）：站在地上按住 E 不放，裝到一半會掉小石頭；放手就要重來。
    /// - 補給箱（q_supply）：埋在石頭裡，照訊號挖過去。
    /// </summary>
    public partial class DivePhase
    {
        static readonly string[] IceSays =
        {
            "最上面這一份是灰的，裡面全是沙子。", "這一份有鐵鏽味。……是感測器說的，不是你舔的。", "這一份白白的，鹽太多。拿來醃菜剛好。", "這一份是透明的！頭燈照過去，看得見另一邊的岩壁。",
        };
        static readonly string[] BraceSays =
        {
            "架好了。頭頂上的聲音，變小了一點。", "架好了。你用手敲了敲，聲音很扎實。", "架好了。支架的背面，有布洛克焊的一個小小的笑臉。", "四個都架好了。坑道安靜下來，連小石頭都不掉了。",
        };
        static readonly string[] SupplySays =
        {
            "挖到了！箱子凹了一角，鎖還是好的。", "挖到了！箱子上有人用筆寫著：「別壓到餅乾」。", "三個都挖到了！最後一個特別輕，裡面好像是照片。",
        };

        // ---------------------------------------------------------------- 埋在石頭裡

        byte buriedWas;
        /// <summary>找一格四面都是石頭的地方，挖成剛好放得下箱子的小洞。</summary>
        bool Bury(int x, int y)
        {
            byte c = Cell(x, y);
            if (c == EMPTY || c == BEDROCK || !Solid(x, y) || !Solid(x - 1, y) || !Solid(x + 1, y) || !Solid(x, y - 1) || !Solid(x, y + 1)) return false;
            buriedWas = c;
            grid[y * COLS + x] = EMPTY;
            return true;
        }

        // ---------------------------------------------------------------- 支撐架

        const float BRACE_NEED = 2.4f;
        Pickup braceAt;
        float braceWork, braceDust;

        void UpdateBrace(float dt)
        {
            if (!Story.WantsItem("q_brace")) return;
            var pr = new Rect(pPos, P_SIZE);
            Pickup near = null;
            foreach (var pk in pickups) if (pk.Type == "q_brace" && pr.Overlaps(new Rect(pk.Cell.x - 0.5f, pk.Cell.y - 0.6f, 2f, 1.6f))) near = pk;
            if (near != braceAt) { braceAt = near; braceWork = 0; }
            if (near == null) return;
            if (Keys.Use && pFloor)
            {
                braceWork += dt;
                Sfx.Play("click", 0.3f, 0.8f + braceWork * 0.2f, 0.2f);
                braceDust -= dt;
                if (braceDust <= 0) // 頭上一直掉小石頭
                {
                    braceDust = 0.55f;
                    shake = Mathf.Max(shake, 0.12f);
                    Sfx.Play("debris", 0.5f, 0.9f + 0.2f * (float)rng.NextDouble());
                    Float(pPos + new Vector2((float)rng.NextDouble() * 1.6f - 0.8f, -1f), "喀啦", GameState.Hex("#c8a080"));
                }
            }
            else
            {
                if (braceWork > 0.3f) { ShowMsg("支架滑下來了！要按住不放，一次裝好。", 2f); Sfx.Play("angry", 0.4f, 1.2f); }
                braceWork = 0;
            }
            int bars = Mathf.Clamp(Mathf.FloorToInt(braceWork / BRACE_NEED * 6f), 0, 6);
            ventHint = !pFloor ? "站到地上再裝" : "按住 " + Ui.Key("E") + " 撐住　" + Ui.C(new string('■', bars)) + "<color=#4a5468>" + new string('□', 6 - bars) + "</color>" + (braceWork > 0.4f ? "　不要放手！" : "");
            if (braceWork < BRACE_NEED) return;
            braceWork = 0;
            var at = new Vector2(near.Cell.x + 0.2f, near.Cell.y + 0.25f);
            pickups.Remove(near);
            Destroy(near.Sq.gameObject);
            if (near.Light != null) Destroy(near.Light.gameObject);
            AddDecor(near.Cell.x, near.Cell.y, near.Cell.x, near.Cell.y + 1, "q_brace_ok", 0.9f, false, true);
            braceAt = null;
            TakeQuestItem("q_brace", at);
        }
    }
}
