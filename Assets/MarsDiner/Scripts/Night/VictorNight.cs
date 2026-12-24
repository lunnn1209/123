using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.71 晚上：
    /// - 第 9 章「端盤子的人」：維克多來幫忙，菜煮好他會自己端給等最久的客人。
    /// - 結局「空著的位子」之後：每晚尖峰時段，空著的位子會亮一下，當晚小費變多。
    /// </summary>
    public partial class NightPhase
    {
        const float VICTOR_EVERY = 2.2f;
        bool victorHere;
        float victorT, victorX, victorGoal, victorSayT;
        SpriteQuad victor;
        static readonly string[] VictorSays = { "小心燙。", "……請慢用。", "這桌先來的，先上。", "二十年了，手還記得。", "看什麼看，趁熱吃。", "盤子不要疊，我來收。" };
        int victorSaid;

        void SetupVictor()
        {
            var q = Story.NightQuest();
            victorHere = q != null && q.Key == "helpnight";
            if (!victorHere) return;
            victor = Art.SpriteQuad("cust_victor", world, false);
            victorX = victorGoal = -5f;
            victor.transform.localPosition = new Vector3(victorX, 0.3f, WALK_Z);
        }

        void UpdateVictor(float dt)
        {
            if (!victorHere) return;
            victorX = Mathf.MoveTowards(victorX, victorGoal, 7f * dt);
            bool go = Mathf.Abs(victorX - victorGoal) > 0.05f;
            victor.transform.localPosition = new Vector3(victorX, 0.3f + (go ? Mathf.Abs(Mathf.Sin(tAnim * 11f)) * 0.08f : 0f), WALK_Z);
            victorSayT -= dt;
            victorT -= dt;
            if (victorT > 0) return;
            var c = customers.Where(x => x.State == State.Waiting && counter.Contains(x.Order)).OrderBy(x => x.Patience / x.Max).FirstOrDefault();
            if (c == null) { victorT = 0.4f; return; }
            victorT = VICTOR_EVERY;
            victorGoal = c.Pos.x;
            Serve(c, true);
            if (victorSayT > 0) return;
            victorSayT = 14f;
            Float(new Vector3(c.Pos.x, 3.9f, WALK_Z), "維克多：「" + VictorSays[victorSaid++ % VictorSays.Length] + "」", GameState.Hex("#c8d4ff"));
        }

        // ---------------------------------------------------------------- 空著的位子（結局之後）

        bool guestSeat, guestCame;
        Light guestLight;
        float guestT;

        void SetupGuest()
        {
            guestSeat = Endings.World == Endings.Seat;
            if (!guestSeat) return;
            guestLight = Art.PointLight(world, new Vector3(TABLE_X[TABLE_X.Length / 2], 1.6f, TABLE_Z - 0.4f), GameState.Hex("#ff9ad8"), 4.5f, 0f);
        }

        void UpdateGuest(float dt)
        {
            if (!guestSeat) return;
            if (!guestCame && rushSaid)
            {
                guestCame = true;
                Sfx.Play("heartbeat");
                GameState.Reputation += 5;
                Float(new Vector3(0, 2.2f, 3f), "空著的位子亮了一下。今晚的小費 ×1.2", GameState.Hex("#ffb0e0"));
            }
            if (!guestCame) return;
            guestT += dt;
            float k = Mathf.Repeat(guestT, 7.3f); // 7.3 秒一次
            guestLight.intensity = 0.8f + 3.2f * Mathf.Exp(-k * 1.6f);
        }
        float GuestTip { get { return guestCame ? 1.2f : 1f; } }
    }
}
