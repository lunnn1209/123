using UnityEngine;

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
            if (q.Id == "c2_cover") return "House_farm"; // v0.74 菜苗在溫室農場裡面
            switch (Kind(q))
            {
                case "farm": return "House_farm";
                case "dive": return "RoverShuttle";
                case "diner": return "House_diner";
                case "build": return "Site_" + q.Key; // 鷹架建地
                case "village": return "VillagePassage";
                case "council": return "House_command"; // v0.69
                case "home": return "House_home";
                case "supply": return "House_supply";
                default: return null; // 地表任務的東西由地圖自己標（FieldSpot.MapLabel）
            }
        }

        static string Kind(QuestDef q)
        {
            if (q.Goal == Goal.Build) return "build";
            if (FieldTasks.ForQuest(q) != null) return "field"; // v0.69
            if (q.Key.StartsWith("dish_")) return q.Site != null && !DishReady(q) ? "dive" : "diner"; // v0.70 端菜任務：食材不夠先去找食材
            if (q.Site != null || q.Key.StartsWith("boss_")) return "dive"; // v0.63 潛點任務、v0.64 地層 Boss
            switch (q.Key)
            {
                case "harvested": return "farm";
                case "maxdepth":
                case "got_iron": case "got_copper": case "got_titanium": case "got_gold":
                case "got_rare": case "got_microbe": case "got_fungus": case "got_meat": case "boss": case "got_q_spore": case "got_q_lavarock": case "got_q_reso": case "got_q_icesample": case "got_q_brace": case "got_q_supply": case "got_q_core": case "got_q_bigrock": case "netted": case "torch_placed": case "beacondeep": case "got_q_ancient": case "village_visit": case "got_q_scout": case "photos": return "dive";
                case "council": return "council"; // v0.69
                case "decor_placed": return "home";
                case "gear": return "supply"; // v0.75
                case "wells": case "runes": case "murals": case "barter": case "prisms": case "song": return "village"; // v0.67、v0.70
                case "hearing": case "radio": return "council"; // v0.70、v0.71
                case "fish": case "iceberry": return "farm";
                case "invite": case "voice": return "people";
                default: return MoreTalk.Get(q.Key) != null ? "people" : q.Key.StartsWith("got_q_") ? "dive" : "diner"; // v0.78
            }
        }

        /// <summary>端菜任務：還沒端出去的份數，食材都夠了嗎？</summary>
        static bool DishReady(QuestDef q)
        {
            int left = Story.TargetOf(q) - Story.Progress(q);
            foreach (var kv in GameState.Recipe(q.Key.Substring(5)).Needs) if (GameState.Storage[kv.Key] < kv.Value * left) return false;
            return true;
        }

        static string DishHint(QuestDef q)
        {
            var r = GameState.Recipe(q.Key.Substring(5));
            int left = Mathf.Max(0, Story.TargetOf(q) - Story.Progress(q));
            var lack = new System.Collections.Generic.List<string>();
            foreach (var kv in r.Needs)
            {
                int n = kv.Value * left - GameState.Storage[kv.Key];
                if (n > 0) lack.Add(GameState.ItemName(kv.Key) + "×" + n);
            }
            if (lack.Count == 0) return "食材夠了！備菜時把「" + r.Name + "」排進今晚菜單";
            return "備菜時排「" + r.Name + "」。還缺 " + string.Join("、", lack.ToArray()) + (q.Site != null ? "（" + DiveSite.Get(q.Site).Name + "找得到" + GameState.ItemName(DiveSite.Get(q.Site).Special) + "）" : "");
        }

        /// <summary>v0.78 之後加的任務：居民、地底目標、特別夜。</summary>
        static string MoreHint(QuestDef q)
        {
            if (MoreTalk.Get(q.Key) != null) return "找頭上有「!」的居民按 " + Ui.Key("E") + "（" + Ui.Key("M") + " 地圖上藍點是居民）";
            if (q.Key.StartsWith("got_q_"))
            {
                var h = DivePhase.TaskHint(q.Key.Substring(4));
                return h == null ? null : q.Site == null ? h : "到氣閘出發時選「" + DiveSite.Get(q.Site).Name + "」" + h;
            }
            switch (q.Rule)
            {
                case "ship": return "今晚照常開店；客人一船一船來，兩船中間的空檔，先按下面的菜把出餐台放滿";
                case "candle": return "今晚照常開店；發電機熄火時連按 " + Ui.Key("E") + " 把它搖起來";
                case "cold": return "今晚照常開店；大暖爐熄火時連按 " + Ui.Key("E") + " 重新點火";
                case "calm": return "晚上開店，排煮得快的菜、食材多備一點；先點快要生氣的客人，最多只能讓 " + Story.CalmMiss + " 位生氣離開";
                case "vip": return "晚上開店，菜單放辣、甜、海味、肉等不同口味的菜；三位長輩頭上會說想吃什麼，他們來了優先出餐";
                case "sweet": int sw = Kitchen.SweetReady();
                    return sw >= q.Target ? "甜的食材夠了（做得出 " + sw + " 份）！備菜時把甜的菜排滿 " + q.Target + " 份以上"
                                          : "一晚要端出 " + q.Target + " 份甜的菜。現在的食材做得出 " + sw + " 份，草莓、冰莓和冰晶先存著，湊夠再一次上菜";
            }
            return null;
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
            var more = MoreHint(q);
            if (more != null) return more;
            switch (q.Key)
            {
                case "menu_kinds": return "備菜時排 4 種以上的菜，每種放 3 份左右；食材可以自己種，也可以去地底找";
                // v0.75
                case "netted": return "探勘時靠近生物，按 " + Ui.Key("Q") + " 朝滑鼠方向丟電擊網（還有 " + Kitchen.Nets + " 張）；一網可以抓到好幾隻";
                case "torch_placed": return "探勘時按" + Ui.Key("滑鼠右鍵") + "插在滑鼠的位置，或按 " + Ui.Key("F") + " 插在腳邊（還有 " + GameState.Torches + " 支）";
                case "gear": return "走進補給站的「裝備升級」櫃台，選一件升級（最便宜的是背包 $160＋鐵礦 3）";
                case "shiftnight": return "今晚照常開店；兩船中間的空檔，先按下面的菜把出餐台放滿";
                case "got_q_core": return "下潛到紅土層（10～28 公尺），照畫面上方的方向找鑽探點，按住 " + Ui.Key("E") + " 鑽；太燙就放開，等它涼";
                case "got_q_bigrock": return "下潛到紅土層（10～28 公尺），照畫面上方的方向找大岩石，按 " + Ui.Key("E") + " 裝炸藥，然後跑遠一點";
                // v0.74
                case "coldnight": return "今晚照常開店；大暖爐熄火時連按 " + Ui.Key("E") + " 重新點火";
                case "got_q_icesample": return "下潛到冰窟層（40～66 公尺），照畫面上方的冰層反應找發光的冰柱；越深的那一份越乾淨";
                case "got_q_brace": return "下潛到冰窟層（40～66 公尺），照畫面上方的方向找快塌的地方，站在地上按住 " + Ui.Key("E") + " 不放，一次裝好";
                case "got_q_supply": return "下潛到冰窟層（40～66 公尺），補給箱埋在石頭裡面，照畫面上方的訊號挖過去";
                case "candle": return "今晚照常開店；發電機熄火時連按 " + Ui.Key("E") + " 把它搖起來";
                case "photos": return "探勘時靠近生物按 " + Ui.Key("P") + "；同一隻拍過就換別種，靠越近星星越多";
                case "decor_placed": return "在家裡、溫室或戶外按 " + Ui.Key("H") + " 打開家具目錄，買好拿出來擺（小圓凳 $40 最便宜）";
                case "council": return "到指揮中心裡面，走到大螢幕前按 " + Ui.Key("E");
                case "hearing": return "到指揮中心裡面，走到大螢幕前按 " + Ui.Key("E") + "；答錯了可以重選";
                case "murals": return (Village.Inside ? "" : "從荒地的「咕嚕的密道」到村子，") + "走到上面牆邊的三幅畫前按 " + Ui.Key("E") + "，轉鏡子讓光照到每一顆結晶";
                case "barter": return (Village.Inside ? "" : "從荒地的「咕嚕的密道」到村子，") + "到左下角露露的攤子按 " + Ui.Key("E") + "；一天有 " + Village.Slots + " 格可以換，換不完明天再來";
                case "fish": return "溫室池塘旁按 " + Ui.Key("Q") + "，或荒地冰池旁按 " + Ui.Key("E") + " 放下聲納釣";
                case "invite": return "找頭上有「!」的居民按 " + Ui.Key("E") + "，把請帖交給他（" + Ui.Key("M") + " 地圖上藍點是居民）";
                case "iceberry": return "冰莓種子種在溫室農場，3 天成熟、之後每 2 天能再收（現有 " + GameState.Storage["iceberry"] + " 個、種子 " + GameState.Seeds["iceberry"] + " 包）";
                // v0.71
                case "radio": return "到指揮中心裡面，走到大螢幕前按 " + Ui.Key("E") + "；調到黃色和藍色的波疊在一起";
                case "voice": return "找頭上有「!」的居民按 " + Ui.Key("E") + "（" + Ui.Key("M") + " 地圖上藍點是居民）";
                case "prisms": return (Village.Inside ? "" : "從荒地的「咕嚕的密道」到村子，") + "走到三口光井旁邊按 " + Ui.Key("E") + "，轉鏡子讓光照到每一顆結晶";
                // v0.73
                case "song": return (Village.Inside ? "" : "從荒地的「咕嚕的密道」到村子，") + "找右上角的阿音說話，照節奏敲音石";
                case "beacondeep":
                    return Elevator.Items <= 0 ? "到補給站買「中繼信標」（$" + Elevator.Price + "＋鐵礦 3、銅礦 2），帶到 " + Story.BeaconDeep + " 公尺以下架設"
                                               : "身上有中繼信標了！下潛到 " + Story.BeaconDeep + " 公尺以下，按 " + Ui.Key("T") + " 架起來";
                case "got_q_spore": return "出南門搭接駁探測車到赤岩地底，菌洞層（74～108 公尺）照畫面上方的方向找孢子寶寶，碰到牠就會跟著你，帶回氣閘";
                case "got_q_lavarock": return "到赤岩地底的熔岩層（112～134 公尺）找火山岩，抱起來搬到" + (Elevator.Count > 0 ? "最近的中繼信標" : "氣閘") + "；噴射背包會很吃力，氧氣留多一點";
                case "got_q_reso": return "到赤岩地底的深淵層（142～164 公尺），照畫面上方的方向找發光的位置，站在地上按住 " + Ui.Key("E") + " 安裝；震波來的時候不要飛";
                case "calmnight": return "晚上開店，排煮得快的菜、食材多備一點；先點快要生氣的客人，最多只能讓 " + Story.CalmMiss + " 位生氣離開";
                case "sweetnight": int sw = Kitchen.SweetReady();
                    return sw >= q.Target ? "甜的食材夠了（做得出 " + sw + " 份）！備菜時把甜的菜排滿 " + q.Target + " 份以上"
                                          : "一晚要端出 " + q.Target + " 份甜的菜（草莓聖代、果醬鬆餅、奶布丁）。現在的食材做得出 " + sw + " 份，草莓和冰晶先存著，湊夠再一次上菜";
                case "helpnight": return "晚上開店，多備一點料；菜煮好維克多會自己端給客人";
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
            if (q.Key.StartsWith("dish_")) return DishHint(q);
            // v0.63 第 6～10 章
            if (q.Site != null)
            {
                var site = DiveSite.Get(q.Site);
                string go = "到氣閘出發時選「" + site.Name + "」";
                if (q.Key.StartsWith("boss_")) return go + "，Boss 在最深處（140 公尺以下）";
                switch (q.Key) // v0.70
                {
                    case "got_q_sample": return go + "，游到湖面（84 公尺）以下，照畫面上方的水樣反應找發光的瓶子；水裡按 " + Ui.Key("W/S") + " 上下游";
                    case "got_q_seedpod": return go + "，50 公尺以下，照畫面上方的種子訊號找";
                    case "got_q_lamp": return go + "，照畫面上方的指示走，碰到古燈就會點亮（會一直亮著）";
                    case "got_q_slab": return go + "，34 公尺以下，照畫面上方的指示找石板；熱風可以帶你往上飄，按住 " + Ui.Key("S") + " 往下沉";
                    case "got_q_echo": return go + "，40 公尺以下，照畫面上方的指示走；站到旁邊，光圈縮到最小時按 " + Ui.Key("E") + "，連續 3 次";
                    case "got_q_vent": return go + "，46 公尺以下找噴氣口；沒在噴的時候按住 " + Ui.Key("E") + " 安裝，發抖就退開";
                }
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
            if (q.Key == "duel1" || q.Key == "duel2")
                return Story.DuelWait > 0 ? "還要休息 " + Story.DuelWait + " 天才能再比。先研發料理、多備貴的菜"
                    : "菜單和食材準備好之後，晚上備菜時選「應戰」。輸了要等 " + Story.DuelRest + " 天才能再比";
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
