using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.78 主線補到 40 小時：後來加的地底目標都寫在 TASK_ITEMS（DiveTasks）那張表，用 Mode 選玩法，不用再各寫一套。
    /// - hold ：站穩、按住 E 安裝（在湖水裡可以浮著裝）。放開不會重來。
    /// - still：走到旁邊，人不要動、雷射不要開，聽幾秒。一動就要重新聽。
    /// - gust ：按住 E 安裝，可是風一陣一陣的。快起風的時候要放手，不然零件會被吹鬆（倒退一大半）。
    /// - follow：碰到就跟在後面飄，帶回氣閘才算數（跟孢子寶寶一樣，受傷會嚇到停在原地）。
    /// </summary>
    public partial class DivePhase
    {
        const float GUST_EVERY = 4.6f, GUST_WARN = 1.3f;
        Pickup modeAt;
        float modeWork, gustT, stillX, stillY;

        static bool ModeItem(string type) { var t = TaskOf(type); return t != null && t.Mode != null; }

        void UpdateModeTask(float dt)
        {
            if (Story.AllDone || Story.State != 1 || !Story.Current.Key.StartsWith("got_q_")) { modeAt = null; return; }
            var t = TaskOf(Story.Current.Key.Substring(4));
            if (t == null || t.Mode == null || t.Mode == "follow") { modeAt = null; return; }
            gustT += dt;
            if (gustT >= GUST_EVERY) gustT = 0;
            var pr = new Rect(pPos, P_SIZE);
            Pickup near = null;
            foreach (var pk in pickups) if (pk.Type == t.Type && pr.Overlaps(new Rect(pk.Cell.x - 0.6f, pk.Cell.y - 0.7f, 2.2f, 1.8f))) near = pk;
            if (near != modeAt) { modeAt = near; modeWork = 0; stillX = pPos.x; stillY = pPos.y; gustT = 0; }
            if (near == null) return;
            bool stand = pFloor || inWater;
            if (inWater && Keys.Use && t.Mode == "hold") pVel = Vector2.zero; // 在水裡：一隻手抓著，不會往下沉
            string bar;
            switch (t.Mode)
            {
                case "still":
                    bool moved = Mathf.Abs(pPos.x - stillX) > 0.06f || Mathf.Abs(pPos.y - stillY) > 0.06f || lasering;
                    stillX = pPos.x; stillY = pPos.y;
                    if (moved || !stand)
                    {
                        if (modeWork > 0.6f) Float(pPos, "聽不清楚了……", GameState.Hex("#ff9a7a"));
                        modeWork = 0;
                    }
                    else
                    {
                        float was = modeWork;
                        modeWork += dt;
                        if (Mathf.FloorToInt(was / 0.9f) != Mathf.FloorToInt(modeWork / 0.9f)) Sfx.Play("heartbeat", 0.35f, 1.5f);
                    }
                    ventHint = !stand ? "站到地上再聽" : lasering ? "先把雷射關掉，才聽得到" : "站著不要動，慢慢聽　" + ModeBar(t);
                    break;
                case "gust":
                    bool warn = gustT > GUST_EVERY - GUST_WARN;
                    if (Keys.Use && stand)
                    {
                        modeWork += dt;
                        Sfx.Play("click", 0.3f, 0.9f + modeWork * 0.25f, 0.2f);
                    }
                    if (gustT == 0 && modeWork > 0.2f)
                    {
                        shake = Mathf.Max(shake, 0.2f);
                        Sfx.Play("debris", 0.6f, 0.7f);
                        if (Keys.Use) { modeWork *= 0.3f; Float(pPos, "被風吹鬆了！", GameState.Hex("#ff9a7a")); }
                        else Float(pPos, "撐住了", Ui.Cyan);
                    }
                    ventHint = !stand ? "站到地上再裝" : warn ? "<color=#ff8a6a>起風了，先放手！</color>　" + ModeBar(t) : "按住 " + Ui.Key("E") + " 安裝　" + ModeBar(t);
                    break;
                default:
                    if (Keys.Use && stand)
                    {
                        modeWork += dt;
                        Sfx.Play("click", 0.3f, 0.9f + modeWork * 0.25f, 0.2f);
                    }
                    ventHint = !stand ? "站到地上再裝" : "按住 " + Ui.Key("E") + " " + t.Verb + "　" + ModeBar(t);
                    break;
            }
            if (modeWork < t.Need) return;
            modeWork = 0;
            modeAt = null;
            var at = new Vector2(near.Cell.x + 0.2f, near.Cell.y + 0.25f);
            pickups.Remove(near);
            Destroy(near.Sq.gameObject);
            if (near.Light != null) Destroy(near.Light.gameObject);
            if (t.Ok != null)
            {
                AddDecor(near.Cell.x, near.Cell.y, near.Cell.x, near.Cell.y + 1, t.Ok, 0.9f, false, true);
                if (t.Lamp) Art.PointLight(world, new Vector3(near.Cell.x + 0.5f, -(near.Cell.y + 0.3f), ZC - 0.4f), GameState.Hex(t.Color), 7f, 2.4f);
            }
            TakeQuestItem(t.Type, at);
        }

        string ModeBar(TaskItem t)
        {
            int bars = Mathf.Clamp(Mathf.FloorToInt(modeWork / t.Need * 6f), 0, 6);
            return Ui.C(new string('■', bars)) + "<color=#4a5468>" + new string('□', 6 - bars) + "</color>";
        }
    }
}
