using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.67 菌洞層的石門（赤岩地底、約 104 公尺，位置固定）：
    /// 第一次找它的時候，咕嚕給的結晶會在畫面上方指路；走進去＝結束今天的探勘，先去晶語族村落，再回餐館開店。
    /// 去過之後石門一直都在，可以當成深處的安全出口。
    /// </summary>
    public partial class DivePhase
    {
        const int GATE_W = 7, GATE_ROW = SURF + 104 / METERS_PER_TILE;
        int gateX = -1;
        Text gateLabel;
        GameObject gatePanel;
        Transform gateDoor;
        bool gateTip;

        /// <summary>挖出石門前的平台（在 CarveStations 之後、BuildChunks 之前呼叫）。</summary>
        void CarveGate()
        {
            if (!Village.GateOpen) return;
            foreach (int x in new[] { 84, 66, 100, 48, 30 }) // 避開玩家自己架的信標
            {
                bool clash = false;
                for (int i = 0; i < Elevator.Count; i++)
                    if (Mathf.Abs(Elevator.Row(i) - GATE_ROW) < 7 && Mathf.Abs(Elevator.X0(i) - x) < GATE_W + 3) { clash = true; break; }
                if (!clash) { gateX = x; break; }
            }
            if (gateX < 0) return;
            int r = GATE_ROW, x0 = gateX;
            for (int x = x0; x < x0 + GATE_W; x++)
            {
                for (int y = r - 4; y < r; y++) grid[y * COLS + x] = EMPTY;
                grid[r * COLS + x] = BEDROCK;
            }
            crawlers.RemoveAll(c =>
            {
                bool inside = c.Pos.x >= x0 - 1.5f && c.Pos.x <= x0 + GATE_W + 0.5f && c.Pos.y >= r - 5 && c.Pos.y <= r;
                if (inside && c.Sq != null) Destroy(c.Sq.gameObject);
                return inside;
            });
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                var p = pickups[i];
                if (p.Cell.x < x0 || p.Cell.x >= x0 + GATE_W || p.Cell.y < r - 4 || p.Cell.y > r) continue;
                if (p.Sq != null) Destroy(p.Sq.gameObject);
                pickups.RemoveAt(i);
            }

            Color mint = GameState.Hex("#7dffe0"), stone = GameState.Hex("#4a5686");
            var g = new GameObject("village_gate").transform;
            g.SetParent(world, false);
            g.localPosition = new Vector3(x0 + GATE_W / 2f, -r, 0);
            var sm = Art.Solid(stone, 0.35f, 0.1f);
            var gm = Art.Glow(null, mint, 2.6f, false);
            Art.Box(g, new Vector3(-1.35f, 1.35f, 0.75f), new Vector3(0.6f, 2.7f, 0.5f), sm, "pillar_l");
            Art.Box(g, new Vector3(1.35f, 1.35f, 0.75f), new Vector3(0.6f, 2.7f, 0.5f), sm, "pillar_r");
            Art.Box(g, new Vector3(0, 2.95f, 0.75f), new Vector3(3.7f, 0.55f, 0.55f), sm, "lintel");
            gateDoor = Art.Box(g, new Vector3(0, 1.33f, 0.92f), new Vector3(2.1f, 2.66f, 0.05f), Art.Glow(null, GameState.Hex("#3fd8c0"), 1.5f, false), "door").transform;
            for (int i = -2; i <= 2; i++) // 門楣上的結晶
            {
                var c = Art.Box(g, new Vector3(i * 0.62f, 3.4f - Mathf.Abs(i) * 0.12f, 0.75f), new Vector3(0.24f, 0.75f - Mathf.Abs(i) * 0.16f, 0.24f), gm, "crystal");
                c.transform.localRotation = Quaternion.Euler(0, 0, -i * 11f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var c = Art.Box(g, new Vector3(s * 2.3f, 0.5f, 0.8f), new Vector3(0.3f, 1.1f, 0.3f), gm, "crystal");
                c.transform.localRotation = Quaternion.Euler(0, 0, -s * 14f);
            }
            stationLights.Add(Art.PointLight(g, new Vector3(0, 1.8f, -0.8f), mint, 8f, 1.6f));
            glowSources.Add(new GlowSource { Cell = new Vector2Int(x0 + GATE_W / 2, r - 2), Obj = g.gameObject, Power = 0.95f });
        }

        bool AtGate()
        {
            if (gateX < 0) return false;
            var c = pPos + P_SIZE / 2;
            return c.x >= gateX + 1.5f && c.x <= gateX + GATE_W - 1.5f && c.y >= GATE_ROW - 3.2f && c.y <= GATE_ROW;
        }

        void UpdateGate()
        {
            if (gateX < 0) return;
            if (gateDoor != null) gateDoor.localScale = new Vector3(2.1f * (0.97f + 0.03f * Mathf.Sin(time * 2f)), 2.66f, 0.05f);
            bool seek = Village.Seeking;
            if (seek && gatePanel == null)
            {
                var p = Ui.Panel(canvas.transform, 0, "ui_header", 12, 0);
                Ui.Place((RectTransform)p.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -74), new Vector2(100, 48));
                gateLabel = Ui.Label(p.transform, "", 20, GameState.Hex("#7dffe0"), false);
                gatePanel = p.gameObject;
            }
            if (gatePanel != null)
            {
                gatePanel.SetActive(seek && !InAirlock());
                var c = pPos + P_SIZE / 2;
                int dx = Mathf.RoundToInt(gateX + GATE_W / 2f - c.x), dy = (GATE_ROW - Mathf.FloorToInt(pPos.y + P_SIZE.y)) * METERS_PER_TILE;
                gateLabel.text = "咕嚕的結晶　" + (Mathf.Abs(dx) <= 1 ? "正" + (dy > 0 ? "下方" : "上方") : (dx > 0 ? "→ 右邊 " : "← 左邊 ") + Mathf.Abs(dx) + " 格") +
                                 (dy > 2 ? "　↓ 再往下 " + dy + " 公尺" : dy < -2 ? "　↑ 往上 " + -dy + " 公尺" : "　就在這個深度");
                if (AtGate()) gateLabel.text = "找到了！石門在發光";
            }
            if (!AtGate()) return;
            if (!gateTip) { gateTip = true; Sfx.Play("goal", 0.7f, 0.8f); }
            if (!Keys.UsePressed) return;
            if (Village.Sunk) { ShowMsg("石門後面全是水，推不開了。門縫裡，還透著一點點光。", 3.5f); return; } // v0.72
            Dialog.Confirm(canvas.transform, Village.Found
                ? "走進石門，去晶語族村落？\n今天的探勘會在這裡結束（背包的東西都會帶走），逛完直接回餐館開店。"
                : "石門後面透出溫溫的光。\n走進去？今天的探勘會在這裡結束（背包的東西都會帶走），逛完直接回餐館開店。", "走進去", () =>
                {
                    if (ended) return;
                    Village.GoEvening = true;
                    Sfx.Play("beacon", 0.8f, 0.7f);
                    End(false);
                }, null, false);
        }

        /// <summary>除錯：移到石門前面。</summary>
        public bool DebugWarpToGate()
        {
            if (gateX < 0) return false;
            pPos = new Vector2(gateX + 1.2f, GATE_ROW - P_SIZE.y - 0.01f);
            pVel = Vector2.zero;
            oxygen = MaxOxy;
            invuln = 2f;
            leftBase = true;
            SnapCamera();
            return true;
        }
    }
}
