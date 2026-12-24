namespace MarsDiner
{
    /// <summary>
    /// 任務指引（v0.27）：告訴玩家主線任務的「下一步」要去哪、做什麼，
    /// 並給全圖（M）一個要標星號的目標物件。
    /// </summary>
    public static class QuestGuide
    {
        /// <summary>NPC 在哪棟建築裡（室內的 NPC 在全圖上標建築本身）。</summary>
        static string WhereIs(string npc)
        {
            // v0.36：家還沒蓋好的主線角色待在著陸艙旁邊
            string b;
            if (Colony.Homes.TryGetValue(npc, out b) && !GameState.Has(b)) return "House_home";
            switch (npc)
            {
                case "lia": return "House_command";
                case "kettle": return "House_diner";
                case "ade": return "House_workshop";
                case "mira": return "House_lab";
                case "gray": return "NPC_gray";
                case "elder": return "VillagePassage"; // v0.67 村子要從密道進去
                default: return npc.StartsWith("town_") ? "Town_" + npc.Substring(5) : null; // v0.69 居民
            }
        }

        static string PlaceName(string npc)
        {
            string b;
            if (Colony.Homes.TryGetValue(npc, out b) && !GameState.Has(b)) return "著陸艙旁邊";
            switch (npc)
            {
                case "lia": return "指揮中心";
                case "kettle": return "火星餐館";
                case "ade": return "工作坊";
                case "mira": return "生物實驗室";
                case "elder": return "晶語族村落";
                default: return "殖民地";
            }
        }

        /// <summary>地圖上要標星號的物件名稱（沒有就回傳 null）。</summary>
        public static string TargetObject()
        {
            var talker = Story.NextTalker();
            if (talker != null) return WhereIs(talker);
            var q = Story.Current;
            if (q == null) return null;
            switch (Kind(q))
            {
                case "farm": return "House_farm";
                case "dive": return "RoverShuttle";
                case "diner": return "House_diner";
                case "build": return "Site_" + q.Key; // 鷹架建地
                case "village": return "VillagePassage";
                case "council": return "House_command"; // v0.69
                case "home": return "House_home";
                default: return null; // 地表任務的東西由地圖自己標（FieldSpot.MapLabel）
            }
        }

        static string Kind(QuestDef q)
        {
            if (q.Goal == Goal.Build) return "build";
            if (FieldTasks.ForQuest(q) != null) return "field"; // v0.69
            if (q.Site != null || q.Key.StartsWith("boss_")) return "dive"; // v0.63 潛點任務、v0.64 地層 Boss
            switch (q.Key)
            {
                case "harvested": return "farm";
                case "maxdepth":
                case "got_iron": case "got_copper": case "got_titanium": case "got_gold":
                case "got_rare": case "got_microbe": case "got_fungus": case "got_meat": case "boss": case "got_q_ancient": case "village_visit": case "got_q_scout": case "photos": return "dive";
                case "council": return "council"; // v0.69
                case "decor_placed": return "home";
                case "wells": case "runes": return "village"; // v0.67
                default: return "diner";
            }
        }

        /// <summary>任務框裡「下一步」那一行。</summary>
        public static string NextStep()
        {
            var talker = Story.NextTalker();
            if (talker != null)
            {
                var wait = Colony.WaitingText(talker);
                if (wait != null) return wait;
                if (talker == "elder") return Village.Inside ? "走過廣場中間的心晶，往上走到底，找長老說話" : "到晶語族村落找長老：西門外荒地的「咕嚕的密道」（" + Ui.Key("M") + " 地圖有標）";
                return "到" + PlaceName(talker) + "找" + Story.NameOf(talker) + "（" + Ui.Key("M") + " 地圖有標）";
            }
            var q = Story.Current;
            if (q == null || Story.State != 1) return "";
            if (FieldTasks.ForQuest(q) != null) return FieldTasks.Hint(q); // v0.69 地表任務
            switch (q.Key)
            {
                case "menu_kinds": return "備菜時排 4 種以上的菜，每種放 3 份左右；食材可以自己種，也可以去地底找";
                case "candle": return "今晚照常開店；發電機熄火時連按 " + Ui.Key("E") + " 把它搖起來";
                case "photos": return "探勘時靠近生物按 " + Ui.Key("P") + "；同一隻拍過就換別種，靠越近星星越多";
                case "decor_placed": return "在家裡、溫室或戶外按 " + Ui.Key("H") + " 打開家具目錄，買好拿出來擺（小圓凳 $40 最便宜）";
                case "council": return "到指揮中心裡面，走到大螢幕前按 " + Ui.Key("E");
                case "got_q_scout": return "下潛到冰窟層（40～66 公尺），畫面上方的求救訊號會指方向；救一個人會分給他 10 秒氧氣";
                case "harvested": return "出東門到溫室農場：鋤頭翻土 → 種子 → 澆水，等幾天就能收成";
                case "maxdepth":
                    if (q.Target >= 140) return "需要太空衣 Lv4 抵抗高壓，帶好返回信標再往下挖";
                    if (q.Target >= 110) return "熔岩層很燙：先把太空衣升到 Lv3 再下去";
                    return "出南門搭接駁探測車，用滑鼠左鍵對準腳下一路往下挖";
                case "got_iron": return "紅土層（0～30 公尺）鐵礦最多";
                case "got_microbe": return "菌洞層（70 公尺以下）找發綠光的微生物";
                case "got_rare": return "熔岩層偶爾有、深淵層（140 公尺以下）最多；雷射要 Lv3";
                case "boss": return "深淵層（140 公尺以下）找守護巨獸；牠撞過來就退開，記得帶返回信標";
                case "got_q_ancient": return "出南門搭接駁探測車到赤岩地底，在熔岩層以下（110 公尺～）找發金光的遺物，每次下去會出現一兩件";
                case "village_visit": return "下潛到菌洞層 104 公尺，畫面上方咕嚕的結晶會指出石門的方向；走到門前按 " + Ui.Key("E");
                case "wells":
                    int need = (3 - Village.FixedCount) * Village.WellCost, have = Village.Have("microbe");
                    if (have >= need) return "發光微生物夠了（現有 " + have + "）：" + (Village.Inside ? "" : "從荒地的「咕嚕的密道」到村子，") + "走到黑掉的井旁邊按 " + Ui.Key("E");
                    return "在菌洞層（70 公尺以下）撿發光微生物（還要 " + need + " 個，現有 " + have + "），" + (Village.Inside ? "" : "從荒地的「咕嚕的密道」") + "到村子的光井前按 " + Ui.Key("E");
                case "runes": return (Village.Inside ? "" : "從荒地的「咕嚕的密道」到村子，") + "走到光井旁邊會閃的石碑按 " + Ui.Key("E") + "；看不懂可以問阿音";
                case "served": return "探勘完就會開店，點一下客人就會自動煮好送上";
                case "best_night": return "上貴的菜、蓋擴建多放菜、雇服務生，一晚多賺一點";
            }
            if (q.Key.StartsWith("dish_")) return "備菜時把這道菜排進今晚菜單";
            // v0.63 第 6～10 章
            if (q.Site != null)
            {
                var site = DiveSite.Get(q.Site);
                string go = "到氣閘出發時選「" + site.Name + "」";
                if (q.Key.StartsWith("boss_")) return go + "，Boss 在最深處（140 公尺以下）";
                if (q.Key == "got_q_relic") return go + "，找發金光的遺物（每次下潛會出現幾件）";
                if (q.Key == "got_q_drone") return go + "，無人機在 110 公尺以下，會發光";
                if (q.Key.StartsWith("got_")) return go + "，地上撿" + GameState.ItemName(q.Key.Substring(4));
                return go + "，一路往下挖";
            }
            if (q.Key.StartsWith("boss_"))
            {
                var b = Bestiary.Get(q.Key.Substring(5));
                return "出南門搭接駁探測車到赤岩地底，" + q.Desc.Replace("打倒", "找到").Replace("的" + b.Name, "") + "的" + b.Name + "。" + b.BossTip;
            }
            if (q.Goal == Goal.Have) return "把" + (q.Key == "money" ? "錢" : GameState.ItemName(q.Key)) + "湊到 " + q.Target + " 個就完成（會直接交出去）";
            if (q.Key == "vip") return "晚上開店，菜單放辣、甜、海味、肉等不同口味的菜；葛雷頭上會說想吃什麼，他來了優先出餐";
            if (q.Night != null || q.NightServed || q.Key == "duel1" || q.Key == "duel2" || q.Key == "banquet")
                return q.NightServed ? "晚上開店，一晚出餐越多越好；食材多備一點" : "晚上開店，排貴的菜、多備料，一晚營收要夠高";
            if (q.Goal == Goal.Build)
            {
                var d = GameState.Building(q.Key);
                if (!string.IsNullOrEmpty(d.Requires) && !GameState.Has(d.Requires)) return "先蓋好" + GameState.Building(d.Requires).Name + "，才能蓋" + d.Name;
                return d.House != null
                    ? "走到地圖上標的鷹架建地按 " + Ui.Key("E") + " 建造（缺的材料去地底挖）"
                    : "到補給站的「殖民地建設」櫃台建造（缺的材料去地底挖）";
            }
            if (q.Goal == Goal.Rep) return "多出餐、別讓客人等到生氣，聲望就會上升";
            return "";
        }
    }
}
