using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.75 換班日（第 1 章）：客人不是一個一個來，是一艘接駁艇載五個人一起進門，一共四趟。
    /// 上一船的人都走了，下一船就提早到；中間的空檔先把菜煮好放在出餐台上。四趟都載完就恢復平常的客人。
    /// </summary>
    public partial class NightPhase
    {
        int SHIPS = 4, PER_SHIP = 5; // v0.78：後面的章節船更多、載更多人
        bool shift;
        int ship, shipLeft, shipTry;
        float shipT, exitT;

        void SetupShift()
        {
            var q = Story.NightQuest();
            shift = q != null && q.NightRule == "ship";
            if (shift && q.Id != "c1_shift") { SHIPS = q.Id == "c6_order" ? 5 : 4; PER_SHIP = Mathf.Min(q.Id == "c6_order" ? 7 : 6, Mathf.Max(5, seatX.Count - 1)); }
            shipT = 4f;
        }

        /// <summary>回傳 true＝現在由接駁艇決定客人什麼時候來。</summary>
        bool UpdateShift(float dt)
        {
            if (!shift || (ship >= SHIPS && shipLeft <= 0)) return false;
            if (shipLeft > 0) // 一個一個走下接駁艇
            {
                exitT -= dt;
                if (exitT > 0) return true;
                exitT = 0.5f;
                int before = customers.Count;
                TrySpawn();
                if (customers.Count > before) { shipLeft--; shipTry = 0; }
                else if (++shipTry > 24) shipLeft = 0; // 沒有菜可以點了
                if (shipLeft <= 0 && ship >= SHIPS) spawnT = 8f;
                return true;
            }
            shipT -= dt;
            if (ship > 0 && shipT > 10f && !customers.Any(c => c.State != State.Leaving)) shipT = 10f;
            if (shipT > 0) return true;
            ship++;
            shipLeft = PER_SHIP;
            shipTry = 0;
            exitT = 0;
            shipT = Mathf.Max(18f, (timeLeft - 22f) / (SHIPS - ship + 1));
            Sfx.Play("door_bell", 0.9f);
            Float(new Vector3(DOOR_X - 3f, 3.2f, WALK_Z), ship == SHIPS ? "最後一艘接駁艇！" : "第 " + ship + " 艘接駁艇到了！", Ui.Cyan);
            return true;
        }

        string ShiftInfo()
        {
            if (ship >= SHIPS || shipLeft > 0) return "　第 " + ship + "／" + SHIPS + " 船";
            return "　第 " + (ship + 1) + " 船 " + Ui.Y(Mathf.CeilToInt(Mathf.Max(0, shipT)) + "") + " 秒後到";
        }
    }
}
