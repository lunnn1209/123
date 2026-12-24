using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.69 坑道救援（第 2 章，布洛克委託）：冰窟層裡有 3 位受困的勘測隊員，碰到就救起來，分給他 10 秒氧氣。
    /// 畫面上方的求救訊號會指向最近的一位。一次沒救完，剩下的人下次還在（位置會跟著地形變）。
    /// </summary>
    public partial class DivePhase
    {
        const float ScoutOxygen = 10f;
        static readonly string[] ScoutSays = { "「你、你是那個主廚？……我是不是在作夢？」", "「氣瓶剩 4%……你再晚一點就……謝謝你。」", "「我就說會有人來吧！我就說！」" };
        GameObject scoutPanel;
        Text scoutLabel;

        void PlaceScouts()
        {
            int n = 3 - (Story.Stat("got_q_scout") - GameState.Flag("qb")), tries = 0;
            int lo = RowOfMeters(40), hi = RowOfMeters(66);
            while (n > 0 && tries++ < 8000)
            {
                int x = rng.Next(4, COLS - 4), y = rng.Next(lo, hi);
                if (Cell(x, y) != EMPTY || !Solid(x, y + 1) || Cell(x, y - 1) != EMPTY) continue;
                bool taken = false;
                foreach (var p in pickups) if (p.Type == "q_scout" ? Mathf.Abs(p.Cell.x - x) < 14 : p.Cell.x == x && p.Cell.y == y) { taken = true; break; }
                if (taken && tries < 6000) continue;
                AddPickup(x, y, "q_scout");
                var pk = pickups[pickups.Count - 1];
                pk.Sq.SetMaterial(Art.Glow("q_scout", Color.white, 1.4f));
                pk.Light = Art.PointLight(world, new Vector3(x + 0.5f, -(y + 0.4f), ZC - 0.3f), GameState.Hex("#ff7a5a"), 5f, 2.2f);
                n--;
            }
        }

        void RescueScout(Vector2 at)
        {
            int got = Story.State == 2 ? 3 : Mathf.Clamp(Story.Stat("got_q_scout") - GameState.Flag("qb"), 1, 3);
            oxygen = Mathf.Max(5f, oxygen - ScoutOxygen);
            Sfx.Play("goal", 0.9f);
            Float(at, (got >= 3 ? "三個人都救到了！" : "救到人了！ " + got + "／3") + "　氧氣 -10 秒", Ui.Yellow);
            ShowMsg(ScoutSays[(got - 1) % 3], 5f); // 要短：太長會被左右兩邊的資訊框蓋住
        }

        /// <summary>除錯：瞬移到下一位受困隊員左邊兩格。</summary>
        public void DebugWarpScout()
        {
            var p = pickups.Find(q => q.Type == "q_scout");
            if (p == null) { ShowMsg("（除錯）沒有受困的隊員。", 2f); return; }
            for (int x = p.Cell.x - 3; x < p.Cell.x; x++)
            {
                if (x < 1 || grid[p.Cell.y * COLS + x] == BEDROCK) continue;
                for (int y = p.Cell.y - 1; y <= p.Cell.y; y++) { grid[y * COLS + x] = EMPTY; RemoveDecor(x, y); MarkDirty(x, y); }
            }
            pPos = new Vector2(p.Cell.x - 2.4f, p.Cell.y + 1 - P_SIZE.y - 0.01f);
            pVel = Vector2.zero;
        }

        void UpdateScoutHud()
        {
            Pickup best = null;
            float bd = 1e9f;
            var c = pPos + P_SIZE / 2;
            foreach (var p in pickups)
            {
                if (p.Type != "q_scout") continue;
                float d = Vector2.Distance(new Vector2(p.Cell.x + 0.5f, p.Cell.y + 0.5f), c);
                if (d < bd) { bd = d; best = p; }
            }
            if (best == null) { if (scoutPanel != null) scoutPanel.SetActive(false); return; }
            if (scoutPanel == null)
            {
                var p = Ui.Panel(canvas.transform, 0, "ui_header", 12, 0);
                Ui.Place((RectTransform)p.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -74), new Vector2(100, 48));
                scoutLabel = Ui.Label(p.transform, "", 20, GameState.Hex("#ff9a7a"), false);
                scoutPanel = p.gameObject;
            }
            scoutPanel.SetActive(!InAirlock());
            int dx = best.Cell.x - Mathf.FloorToInt(c.x), dy = (best.Cell.y - Mathf.FloorToInt(pPos.y + P_SIZE.y - 0.1f)) * METERS_PER_TILE;
            scoutLabel.text = "求救訊號　" + (Mathf.Abs(dx) <= 1 ? "正" + (dy > 0 ? "下方" : dy < 0 ? "上方" : "前方") : (dx > 0 ? "→ 右邊 " : "← 左邊 ") + Mathf.Abs(dx) + " 格") +
                              (dy > 2 ? "　↓ 再往下 " + dy + " 公尺" : dy < -2 ? "　↑ 往上 " + -dy + " 公尺" : "　就在這個深度");
        }
    }
}
