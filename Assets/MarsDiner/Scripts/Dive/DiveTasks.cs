using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.70 潛點任務（第 6～8 章）：湖水樣本、冰封的種子、神殿古燈、熔岩管感測器。
    /// 畫面上方會指出最近的一個在哪裡；一次沒做完，剩下的下次還在（位置會跟著地形變）。
    /// 另外：北極冰下湖 84 公尺以下是真的湖水，可以往四個方向游。
    /// </summary>
    public partial class DivePhase
    {
        class TaskItem
        {
            public string Type, Site, Track, Color;
            public int PerDive, Lo, Hi;
            public bool Float; // 漂在水中，不用貼著地面
            public bool Bands;  // v0.74：從上到下一層一份（第幾份就放在第幾層）
            public bool Buried; // v0.74：埋在石頭裡面，要挖過去
            // v0.78：之後的任務物件直接寫在表裡（DiveTasks6）
            public string Mode, Verb = "安裝", Ok, Name; // 玩法、按住 E 的動詞、裝好以後的圖、撿到時顯示的名字
            public float Need = 2.4f;
            public bool Lamp;     // 裝好以後會一直亮
            public string[] Says; // 第幾個說哪一句
            public string Hint;   // 任務框的「下一步」
        }

        static readonly TaskItem[] TASK_ITEMS =
        {
            new TaskItem { Type = "q_scout", Site = "main", Track = "求救訊號", Color = "#ff9a7a" }, // 位置由 PlaceScouts 決定
            new TaskItem { Type = "q_sample", Site = "icelake", Track = "水樣反應", Color = "#8af0ff", PerDive = 4, Lo = 92, Hi = 134, Float = true },
            new TaskItem { Type = "q_seedpod", Site = "icelake", Track = "種子訊號", Color = "#c8ffb0", PerDive = 2, Lo = 50, Hi = 134 },
            new TaskItem { Type = "q_lamp", Site = "temple", Track = "古燈", Color = "#ffd27a", PerDive = 4, Lo = 24, Hi = 104 },
            new TaskItem { Type = "q_vent", Site = "lavatube", Track = "噴氣口", Color = "#ffb070", PerDive = 2, Lo = 46, Hi = 118 },
            // v0.75 第 1 章：紅土層
            new TaskItem { Type = "q_core", Site = "main", Track = "鑽探點", Color = "#ffd08a", PerDive = 3, Lo = 10, Hi = 28 },
            new TaskItem { Type = "q_bigrock", Site = "main", Track = "大岩石", Color = "#ff9a7a", PerDive = 3, Lo = 10, Hi = 28 },
            // v0.74 第 2 章：冰窟層
            new TaskItem { Type = "q_icesample", Site = "main", Track = "冰層反應", Color = "#9ae8ff", PerDive = 4, Lo = 40, Hi = 66, Bands = true },
            new TaskItem { Type = "q_brace", Site = "main", Track = "快塌的地方", Color = "#ffc070", PerDive = 2, Lo = 40, Hi = 66 },
            new TaskItem { Type = "q_supply", Site = "main", Track = "補給箱訊號", Color = "#ffe08a", PerDive = 2, Lo = 40, Hi = 66, Buried = true },
            // v0.71
            new TaskItem { Type = "q_slab", Site = "canyon", Track = "石板", Color = "#ffd8a0", PerDive = 2, Lo = 34, Hi = 132 },
            // v0.73
            new TaskItem { Type = "q_spore", Site = "main", Track = "孢子寶寶", Color = "#9dffb0", PerDive = 2, Lo = 74, Hi = 108 },
            new TaskItem { Type = "q_lavarock", Site = "main", Track = "火山岩", Color = "#ffa060", PerDive = 1, Lo = 112, Hi = 134 },
            new TaskItem { Type = "q_reso", Site = "main", Track = "震得最大的地方", Color = "#d8a0ff", PerDive = 2, Lo = 142, Hi = 164 },
            new TaskItem { Type = "q_echo", Site = "core", Track = "心跳最清楚的地方", Color = "#e0a0ff", PerDive = 2, Lo = 40, Hi = 140 },
            // v0.78 主線補到 40 小時（玩法看 Mode，見 DiveTasks6）
            new TaskItem { Type = "q_vein", Site = "main", Track = "潮濕的地方", Color = "#8ad8ff", PerDive = 2, Lo = 10, Hi = 28, Mode = "hold", Verb = "插標記", Ok = "q_vein_ok", Name = "標記", Need = 2f,
                Hint = "下潛到紅土層（10～28 公尺），照畫面上方的方向找潮濕的地方，按住 [E] 插標記",
                Says = new[] { "標記插進去的時候，地底發出「啵」的一聲。", "手套上沾了一層很薄的霜，一下子就化掉了。", "把耳朵貼上去，聽得到很慢、很慢的滴水聲。", "最後一根插好了。下面吹上來的風，是冰的。" } },
            new TaskItem { Type = "q_ear", Site = "main", Track = "會說話的岩壁", Color = "#ffd8a0", PerDive = 2, Lo = 74, Hi = 108, Mode = "still", Name = "聽完了", Need = 5.4f,
                Hint = "下潛到菌洞層（74～108 公尺），照畫面上方的方向找岩壁；站到旁邊，不要動、不要開雷射，聽幾秒",
                Says = new[] { "喀。……喀。很慢。布洛克說過，很慢就是沒事。", "喀、喀、喀。這裡的聲音很急。你在地圖上，畫了一個很大的叉。", "很安靜。安靜到，聽得到自己吞口水。", "岩壁裡有很細的水聲。喀的聲音，一次也沒有。" } },
            new TaskItem { Type = "q_hum", Site = "main", Track = "走音的結晶", Color = "#d8a0ff", PerDive = 2, Lo = 142, Hi = 164, Mode = "hold", Verb = "慢慢轉", Ok = "q_hum_ok", Lamp = true, Name = "調好了", Need = 3f,
                Hint = "到赤岩地底的深淵層（142～164 公尺），照畫面上方的方向找走音的結晶，站在地上按住 [E] 慢慢轉",
                Says = new[] { "嗡——。結晶轉到一半，自己停住了。像是說：就是這裡。", "兩根結晶，隔著黑暗，發出一樣的聲音。", "第三個音加進來了。腳底下的石頭，跟著在震。", "四個音疊在一起，很像有人在很遠的地方，哼一首歌的開頭。" } },
            new TaskItem { Type = "q_light", Site = "icelake", Track = "該有燈的地方", Color = "#a8f0ff", PerDive = 2, Lo = 92, Hi = 134, Float = true, Mode = "hold", Ok = "q_light_ok", Lamp = true, Name = "水中燈", Need = 2.4f,
                Hint = "，游到 92 公尺以下的水裡，照畫面上方的方向找位置，游到旁邊按住 [E] 安裝",
                Says = new[] { "燈亮了。氣泡經過光的前面，一顆一顆，像在排隊。", "一隻晶蝦游過來，碰了一下燈，又嚇得彈開。", "回頭看，上面那盞燈還在。原來，那邊才是上面。", "四盞都亮了。從這裡往上看，像一條有路燈的街。" } },
            new TaskItem { Type = "q_glyph", Site = "temple", Track = "刻字的牆", Color = "#ffe0a0", PerDive = 2, Lo = 24, Hi = 104, Mode = "hold", Verb = "拓印", Ok = "q_glyph_ok", Name = "拓印", Need = 3f,
                Hint = "，照畫面上方的方向找刻字的牆，站到旁邊按住 [E] 拓印",
                Says = new[] { "炭筆擦過去，字一個一個浮上來。第一個字，看起來像一個鍋子。", "這面牆的字，下半部被摸得很光滑。有人常常回來看這一段。", "角落裡多了一行很小的字，跟其他的筆跡不一樣。像是後來的人，自己補上去的。", "最後一面。字的旁邊，刻了一個碗，碗上面有三條彎彎的線。熱的。" } },
            new TaskItem { Type = "q_gpart", Site = "temple", Track = "古代合金", Color = "#ffd27a", PerDive = 2, Lo = 60, Hi = 128, Buried = true, Name = "零件",
                Hint = "，60 公尺以下，零件埋在石頭裡面，照畫面上方的訊號挖過去",
                Says = new[] { "是一個膝蓋的關節。磨得很薄，薄到快要透光了。", "另一邊的膝蓋。上面有一個小小的手印，像是有孩子扶著它走過路。", "最後一塊，是墊在關節中間的。它不是金屬，是一塊摺好的布。" } },
            new TaskItem { Type = "q_wing", Site = "lavatube", Track = "金屬反應", Color = "#ff9a7a", PerDive = 2, Lo = 60, Hi = 122, Name = "機翼",
                Hint = "，60 公尺以下，照畫面上方的金屬反應找機翼；小心噴氣口和熔岩",
                Says = new[] { "第一片機翼。邊緣融掉了，可是看得到一個數字：0。", "第二片。數字是 4。翻過來，有人用指甲刮過，沒有刮掉。", "第三片。數字是 7。", "第四片。數字是 3。……0、4、7、3。" } },
            new TaskItem { Type = "q_ember", Site = "lavatube", Track = "穩定的熱源", Color = "#ffb070", PerDive = 2, Lo = 50, Hi = 122, Mode = "hold", Verb = "敲下來", Name = "熱石", Need = 3f,
                Hint = "，50 公尺以下，照畫面上方的方向找發紅的石頭，站到旁邊按住 [E] 敲下來",
                Says = new[] { "石頭握在手裡，先是溫的。過了很久，才變熱。", "鍋子要的就是這種熱。不急，可是也不會停。", "你把石頭包進圍裙裡，圍裙慢慢變暖了。", "四塊都有了。背包暖得像背著一隻睡著的貓。" } },
            new TaskItem { Type = "q_rain", Site = "canyon", Track = "聽雨的位子", Color = "#9ad0ff", PerDive = 2, Lo = 34, Hi = 132, Mode = "still", Name = "聽到了", Need = 5.4f,
                Hint = "，34 公尺以下，照畫面上方的方向找石頭做的位子；坐到旁邊，不要動、不要開雷射，聽幾秒",
                Says = new[] { "石頭的中間凹下去一塊。坐上去，剛剛好。", "這個位子有兩個凹痕，一個大，一個小。", "風經過這裡的時候，會變小聲。選位子的人，很懂。", "第四個位子前面，有一個接水的石碗。裡面是一碗沙。" } },
            new TaskItem { Type = "q_wind", Site = "canyon", Track = "風最大的地方", Color = "#a8e8c8", PerDive = 2, Lo = 34, Hi = 132, Mode = "gust", Ok = "q_wind_ok", Name = "風車", Need = 5f,
                Hint = "，34 公尺以下，照畫面上方的方向找位置；按住 [E] 安裝，提示起風的時候先放手",
                Says = new[] { "風車轉了半圈，停住，然後呼的一聲轉了起來。", "葉片的背面，刻著很小的字：「阿德的底座，芮塔的葉片」。", "第三座轉得最快。你站在旁邊，頭髮都被吹到同一邊。", "四座風車一起轉。峽谷裡的風，聽起來不像在生氣了。" } },
            new TaskItem { Type = "q_rope", Site = "core", Track = "適合打樁的岩壁", Color = "#ffc88a", PerDive = 2, Lo = 40, Hi = 140, Mode = "hold", Verb = "釘繩樁", Ok = "q_rope_ok", Name = "繩樁", Need = 3.2f,
                Hint = "，40 公尺以下，照畫面上方的方向找岩壁，站到旁邊按住 [E] 釘繩樁",
                Says = new[] { "鏘、鏘、鏘。繩樁進去了。你拉了一下，紋風不動。", "繩子繃緊的時候，上面傳來兩下輕輕的拉扯。有人在另一頭。", "你也拉了兩下。過了一會，又傳回來兩下。", "最後一個。繩子從這裡，一直通到有光的地方。" } },
            new TaskItem { Type = "q_small", Site = "core", Track = "肚子餓的聲音", Color = "#c890ff", PerDive = 2, Lo = 60, Hi = 140, Mode = "follow", Name = "小影子",
                Hint = "，60 公尺以下，照畫面上方的方向找小小的影子，靠近它就會跟著你；帶回氣閘才算，受傷會嚇到它們",
                Says = new[] { "它聞了聞你的背包，慢慢地飄過來。", "它躲在你的影子裡。這樣，就分不出哪個是哪個了。", "它一直看著你手上的麵包屑。你分了一點給它。", "最後一個最小。它追不上，你走慢了一點。" } },
        };
        /// <summary>QuestGuide 用：後來加的任務，下一步的文字寫在表裡。</summary>
        public static string TaskHint(string type) { var t = TaskOf(type); return t == null || t.Hint == null ? null : t.Hint.Replace("[E]", Ui.Key("E")); }
        static TaskItem TaskOf(string type) { foreach (var t in TASK_ITEMS) if (t.Type == type) return t; return null; }

        /// <summary>目前的任務要在這個潛點放東西嗎？有放就回傳 true。</summary>
        bool PlaceTaskItems()
        {
            foreach (var t in TASK_ITEMS)
            {
                if (t.Site != DiveSite.Current.Id || !Story.WantsItem(t.Type)) continue;
                if (t.Type == "q_scout") { PlaceScouts(); return true; }
                int n = Mathf.Min(t.PerDive, Story.Current.Target - Story.Progress(Story.Current)), tries = 0;
                int lo = RowOfMeters(t.Lo), hi = RowOfMeters(t.Hi);
                while (n > 0 && tries++ < 9000)
                {
                    int x = rng.Next(4, COLS - 4), y = rng.Next(lo, hi);
                    if (t.Bands && tries < 7000) // 還差第幾份，就放在那一層
                    {
                        int k = Mathf.Clamp(Story.Current.Target - n, 0, Story.Current.Target - 1);
                        y = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(lo, hi, (k + (float)rng.NextDouble()) / Story.Current.Target)), lo, hi - 1);
                    }
                    if (t.Buried && !Bury(x, y)) continue;
                    if (Cell(x, y) != EMPTY || (!t.Buried && Cell(x, y - 1) != EMPTY)) continue;
                    if (t.Float ? Solid(x, y + 1) || Solid(x - 1, y) || Solid(x + 1, y) : !Solid(x, y + 1)) continue;
                    bool taken = false;
                    float gap = tries < 6000 ? 1f : 0.4f; // 放不下就靠近一點
                    foreach (var p in pickups)
                        if (p.Type == t.Type ? Mathf.Abs(p.Cell.x - x) < 16 * gap && Mathf.Abs(p.Cell.y - y) < 10 * gap : p.Cell.x == x && p.Cell.y == y) { taken = true; break; }
                    if (taken) { if (t.Buried) grid[y * COLS + x] = buriedWas; continue; }
                    AddPickup(x, y, t.Type);
                    var pk = pickups[pickups.Count - 1];
                    pk.Sq.SetMaterial(Art.Glow(t.Type, Color.white, 1.5f));
                    pk.Light = Art.PointLight(world, new Vector3(x + 0.5f, -(y + 0.4f), ZC - 0.3f), GameState.Hex(t.Color), 4.5f, 2f);
                    n--;
                }
                return true;
            }
            return false;
        }

        static readonly string[] SampleSays =
        {
            "水是溫的。零下五十度的冰底下，水居然是溫的。", "樣本裡有很小的光點，在慢慢游。", "儀器嗶了一聲：含氧量，剛好是人可以呼吸的比例。",
            "水聲裡夾著很輕的震動。7.3 秒一次。", "湖水喝起來……不行，米拉說過不可以喝樣本。", "最後一瓶也裝滿了。瓶子在手裡微微發亮。",
        };
        static readonly string[] SeedSays = { "冰塊裡包著一顆藍色的種子，像睡著了一樣。", "種子的殼上，有手指摸過的痕跡。是有人把它們收在這裡的。", "三顆都找到了！帶回去給小禾看看吧。" };
        static readonly string[] LampSays =
        {
            "古燈亮了。火光碰到牆壁，照出一排小小的手印。", "燈座底下刻著字：「給晚回來的人。」", "燈亮的瞬間，遠處好像有人鬆了一口氣。",
            "這盞燈很矮，剛好是小孩子搆得到的高度。", "燈芯是結晶做的，一萬年了，還點得著。", "六盞燈都亮了。黑暗裡，第一次看得見神殿有多大。",
        };
        static readonly string[] VentSays = { "感測器裝好了。數字往上跳了一下，又慢慢穩定下來。", "裝好了！阿德要是在的話，一定會說線要再拉直一點。", "三個都裝好了！熔岩什麼時候會噴，現在提早知道了。" };

        static readonly string[] SlabSays =
        {
            "石板上刻著：「今天下雨。魚很多。」", "石板上刻著：「今天下雨。孩子在河裡玩，叫不回來。」",
            "石板上刻著：「今天沒有下雨。」", "石板上刻著：「很久沒有下雨了。河還記得我們嗎？」",
        };
        static readonly string[] EchoSays =
        {
            "裝好了。聽診器裡傳來很深的一聲：咚。", "這裡的牆壁是溫的，像有人剛剛把手放在上面。",
            "心跳停了一下。像是在聽你。", "四個都裝好了。心跳裡面，好像還有別的聲音……像是肚子在叫。",
        };

        static readonly string[] ResoSays =
        {
            "共鳴器輕輕響了一聲，像是在回答。", "刻度往上跳，又慢慢掉下來。掉下來的速度，像是有人把手放輕了。",
            "這一次的震波，好像比剛才小一點。", "四個都裝好了。下一次震波來的時候，連頭燈都沒有晃。",
        };

        /// <summary>撿到／裝好任務物件。不是這裡管的就回傳 false。</summary>
        bool TakeTaskItem(string id, Vector2 at)
        {
            if (TaskOf(id) == null) return false;
            if (id == "q_scout") { RescueScout(at); return true; }
            int target = Story.Current.Target, got = Story.State == 2 ? target : Mathf.Clamp(Story.Stat("got_" + id) - GameState.Flag("qb"), 1, target);
            string n = " " + got + "／" + target;
            switch (id)
            {
                case "q_sample": Float(at, "湖水樣本" + n, Ui.Cyan); ShowMsg(SampleSays[(got - 1) % SampleSays.Length], 4f); break;
                case "q_seedpod": Float(at, "冰封的種子" + n, GameState.Hex("#c8ffb0")); ShowMsg(SeedSays[(got - 1) % SeedSays.Length], 4.5f); break;
                case "q_lamp":
                    Float(at, "點亮古燈" + n, Ui.Yellow);
                    ShowMsg(LampSays[(got - 1) % LampSays.Length], 4f);
                    int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y);
                    AddDecor(x, y, x, y + 1, "q_lamp_on", 0.8f, false, true); // 留在原地，一直照亮附近
                    glowSources[glowSources.Count - 1].Power = 1f;
                    Art.PointLight(world, new Vector3(x + 0.5f, -(y + 0.3f), ZC - 0.4f), GameState.Hex("#ffc060"), 7f, 2.6f);
                    break;
                case "q_slab": Float(at, "石板" + n, GameState.Hex("#ffd8a0")); ShowMsg(SlabSays[(got - 1) % SlabSays.Length], 5.5f); break;
                case "q_icesample": Float(at, "冰樣" + n, GameState.Hex("#9ae8ff")); ShowMsg(IceSays[(got - 1) % IceSays.Length], 4.5f); break; // v0.74
                case "q_brace": Float(at, "支撐架" + n, GameState.Hex("#ffc070")); ShowMsg(BraceSays[(got - 1) % BraceSays.Length], 4.5f); break;
                case "q_supply": Float(at, "補給箱" + n, Ui.Yellow); ShowMsg(SupplySays[(got - 1) % SupplySays.Length], 4.5f); break;
                case "q_core": Float(at, "岩心" + n, GameState.Hex("#ffd08a")); ShowMsg(CoreSays[(got - 1) % CoreSays.Length], 4.5f); break; // v0.75
                case "q_bigrock": Float(at, "炸開了" + n, Ui.Yellow); ShowMsg(RockSays[(got - 1) % RockSays.Length], 4.5f); break;
                case "q_reso": Float(at, "共鳴器" + n, GameState.Hex("#d8a0ff")); ShowMsg(ResoSays[(got - 1) % ResoSays.Length], 5f); break;
                case "q_echo": Float(at, "聽診器" + n, GameState.Hex("#e0a0ff")); ShowMsg(EchoSays[(got - 1) % EchoSays.Length], 5f); break;
                default:
                    var ti = TaskOf(id);
                    if (ti.Says != null) { Float(at, ti.Name + n, GameState.Hex(ti.Color)); ShowMsg(ti.Says[(got - 1) % ti.Says.Length], 6f); break; } // v0.78
                    Float(at, "感測器" + n, Ui.Yellow); ShowMsg(VentSays[(got - 1) % VentSays.Length], 4f); break;
            }
            return true;
        }

        // ================================================================ 噴氣口：趁沒噴的時候按住 E 裝感測器

        const float VENT_CYCLE = 4.4f, VENT_BLOW = 3.0f, VENT_NEED = 2.4f;
        readonly Dictionary<Pickup, float> ventWork = new Dictionary<Pickup, float>();
        string ventHint = "";

        void UpdateVents(float dt)
        {
            ventHint = "";
            Pickup finished = null;
            var pr = new Rect(pPos, P_SIZE);
            foreach (var pk in pickups)
            {
                if (pk.Type != "q_vent") continue;
                float phase = Mathf.Repeat(time + pk.Cell.x * 0.7f, VENT_CYCLE);
                bool blow = phase > VENT_BLOW, warn = phase > VENT_BLOW - 0.6f;
                string tex = blow ? "q_vent_b" : "q_vent";
                pk.Sq.Set(tex, false);
                pk.Sq.SetMaterial(Art.Glow(tex, warn ? GameState.Hex("#ffb0a0") : Color.white, blow ? 2.4f : 1.5f));
                pk.Sq.transform.localPosition = new Vector3(pk.Cell.x + 0.5f + (warn && !blow ? Mathf.Sin(time * 60f) * 0.05f : 0f), -(pk.Cell.y + 1), ZC + 0.3f);
                if (pk.Light != null) pk.Light.intensity = blow ? 5f : warn ? 3f : 1.6f;
                if (!pr.Overlaps(new Rect(pk.Cell.x - 0.5f, pk.Cell.y - 0.6f, 2f, 1.6f)))
                {
                    if (pr.Overlaps(new Rect(pk.Cell.x - 1.6f, pk.Cell.y - 0.6f, 4.2f, 1.6f))) ventHint = blow ? "<color=#ff8a6a>噴氣中！等它停</color>" : "再靠近噴氣口一點";
                    continue;
                }
                float work;
                ventWork.TryGetValue(pk, out work);
                if (blow)
                {
                    ventHint = "<color=#ff8a6a>噴氣中！先退開</color>";
                    if (invuln > 0 || !pr.Overlaps(new Rect(pk.Cell.x - 0.1f, pk.Cell.y - 1.5f, 1.2f, 2.5f))) continue;
                    oxygen -= 6f;
                    invuln = 1f;
                    pVel = new Vector2(pPos.x + P_SIZE.x / 2 < pk.Cell.x + 0.5f ? -7f : 7f, -5f);
                    Sfx.Play("hurt");
                    Float(pPos, "-6 氧氣", GameState.Hex("#ff6a5a"));
                    ShowMsg("噴氣口噴發了！等它停下來再靠近，發抖就是快要噴了。", 3f);
                    continue;
                }
                if (Keys.Use)
                {
                    work += dt;
                    ventWork[pk] = work;
                    Sfx.Play("click", 0.3f, 1f + work * 0.3f, 0.2f);
                    if (work >= VENT_NEED) finished = pk;
                }
                int bars = Mathf.Clamp(Mathf.FloorToInt(work / VENT_NEED * 6f), 0, 6);
                ventHint = "按住 " + Ui.Key("E") + " 安裝　" + Ui.C(new string('■', bars)) + "<color=#4a5468>" + new string('□', 6 - bars) + "</color>" + (warn ? "　<color=#ff8a6a>快噴了！</color>" : "");
            }
            if (finished == null) return;
            var at = new Vector2(finished.Cell.x + 0.2f, finished.Cell.y + 0.25f);
            pickups.Remove(finished);
            Destroy(finished.Sq.gameObject);
            if (finished.Light != null) Destroy(finished.Light.gameObject);
            AddDecor(finished.Cell.x, finished.Cell.y, finished.Cell.x, finished.Cell.y + 1, "q_vent_ok", 0.9f, false, true);
            TakeQuestItem("q_vent", at);
        }

        // ================================================================ 指路

        GameObject taskPanel;
        Text taskLabel;

        void UpdateTaskHud()
        {
            Pickup best = null;
            float bd = 1e9f;
            var c = pPos + P_SIZE / 2;
            foreach (var p in pickups)
            {
                if (TaskOf(p.Type) == null) continue;
                float d = Vector2.Distance(new Vector2(p.Cell.x + 0.5f, p.Cell.y + 0.5f), c);
                if (d < bd) { bd = d; best = p; }
            }
            string carry = babies.Count > 0 ? (babyType == "q_small" ? "小小的影子 " : "孢子寶寶 ") + babies.Count + " 隻跟著你　帶回氣閘" : Heavy ? "抱著火山岩　搬到中繼信標或氣閘　" + Ui.Key("X") + " 放下" : "";
            if (best == null && carry == "") { if (taskPanel != null) taskPanel.SetActive(false); return; }
            if (taskPanel == null)
            {
                var p = Ui.Panel(canvas.transform, 0, "ui_header", 12, 0);
                Ui.Place((RectTransform)p.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -74), new Vector2(100, 48));
                taskLabel = Ui.Label(p.transform, "", 20, null, false);
                taskPanel = p.gameObject;
            }
            taskPanel.SetActive(!InAirlock());
            if (best == null || Heavy) { taskLabel.color = Color.white; taskLabel.text = carry; return; } // v0.73
            var t = TaskOf(best.Type);
            taskLabel.color = GameState.Hex(t.Color);
            if ((best.Type == "q_vent" || best.Type == "q_echo" || best.Type == "q_reso" || best.Type == "q_brace" || best.Type == "q_core" || best.Type == "q_bigrock" || ModeItem(best.Type)) && ventHint != "") { taskLabel.text = ventHint; return; }
            int dx = best.Cell.x - Mathf.FloorToInt(c.x), dy = (best.Cell.y - Mathf.FloorToInt(pPos.y + P_SIZE.y - 0.1f)) * METERS_PER_TILE;
            taskLabel.text = t.Track + "　" + (Mathf.Abs(dx) <= 1 ? (Mathf.Abs(dy) <= 2 ? "就在旁邊" : "正" + (dy > 0 ? "下方" : "上方")) : (dx > 0 ? "→ 右邊 " : "← 左邊 ") + Mathf.Abs(dx) + " 格") +
                             (dy > 2 ? "　↓ 再往下 " + dy + " 公尺" : dy < -2 ? "　↑ 往上 " + -dy + " 公尺" : "") + (babies.Count > 0 ? "　　" + babies.Count + " 隻跟著你" : "");
        }

        /// <summary>除錯：瞬移到下一個任務物件左邊兩格。</summary>
        public void DebugWarpTask()
        {
            var p = pickups.Find(q => q.Type.StartsWith("q_"));
            if (p == null) { ShowMsg("（除錯）這次沒有任務物件。", 2f); return; }
            for (int x = p.Cell.x - 3; x < p.Cell.x; x++)
            {
                if (x < 1 || grid[p.Cell.y * COLS + x] == BEDROCK) continue;
                for (int y = p.Cell.y - 1; y <= p.Cell.y; y++) { grid[y * COLS + x] = EMPTY; RemoveDecor(x, y); MarkDirty(x, y); }
            }
            leftBase = true;
            pPos = new Vector2(p.Cell.x - (ModeItem(p.Type) && TaskOf(p.Type).Mode != "follow" ? 0f : 2.4f), // 要停下來做事的，直接站在旁邊
                 p.Cell.y + 1 - P_SIZE.y - 0.01f);
            pVel = Vector2.zero;
        }

        // ================================================================ 冰下湖：游泳

        const int WATER_M = 84;
        static bool Lake { get { return DiveSite.Current.Id == "icelake"; } }
        int WaterRow { get { return RowOfMeters(WATER_M); } }
        bool inWater;
        float bubbleT;
        class Bubble { public Transform T; public float Life, Phase; }
        readonly List<Bubble> bubbles = new List<Bubble>();

        /// <summary>湖面以下把岩石挖空一大半，留下一座一座的水中岩島。</summary>
        void CarveLake()
        {
            float ox = Rand() * 1000f, oy = Rand() * 1000f;
            int top = WaterRow, bot = RowOfMeters(138);
            for (int y = top; y <= bot; y++)
                for (int x = 2; x < COLS - 2; x++)
                    if (Mathf.PerlinNoise(ox + x * 0.075f, oy + y * 0.13f) > (y < top + 3 ? 0.22f : 0.44f)) Carve(x, y);
        }

        void BuildWater()
        {
            if (!Lake) return;
            int W = COLS + DARK_PAD * 2, H = ROWS - WaterRow;
            var go = new GameObject("Water", typeof(RectTransform));
            go.transform.SetParent(world, false);
            var cv = go.AddComponent<Canvas>();
            cv.renderMode = RenderMode.WorldSpace;
            cv.worldCamera = cam;
            cv.sortingOrder = -1; // 在黑暗的後面
            var rt = (RectTransform)go.transform;
            rt.pivot = Vector2.zero;
            rt.sizeDelta = new Vector2(W, H);
            rt.localScale = Vector3.one;
            rt.localPosition = new Vector3(-DARK_PAD, -ROWS, TerrainChunk.FRONT - 0.04f);
            var body = Ui.Image(go.transform, "ui_white", new Color(0.12f, 0.45f, 0.85f, 0.30f));
            body.raycastTarget = false;
            Ui.Stretch(body.rectTransform);
            var top = Ui.Image(go.transform, "ui_white", new Color(0.6f, 0.95f, 1f, 0.75f));
            top.raycastTarget = false;
            Ui.Place(top.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(W, 0.10f));
        }

        /// <summary>在水裡：W／空白往上、S 往下、A／D 左右，不用噴射背包。回傳 true＝這一幀由游泳處理。</summary>
        bool Swim(float dir, float dt)
        {
            bool was = inWater;
            float mid = pPos.y + P_SIZE.y * 0.5f;
            inWater = Lake && mid >= WaterRow;
            if (inWater != was) Sfx.Play("water", 0.9f, inWater ? 0.8f : 1.2f);
            if (inWater && !was && GameState.Flag("tut_swim") == 0)
            {
                GameState.Flags["tut_swim"] = 1;
                ShowMsg("噗通！湖水是溫的。" + Ui.Key("W") + " 往上游、" + Ui.Key("S") + " 往下潛，在水裡不用噴射背包。", 6f);
            }
            if (!inWater) return false;
            jetting = false;
            jumpHold = 0f;
            jumpPrev = Keys.Jump;
            float sp = 4.8f * Skills.DiveSpeedMult, vy = Keys.Jump ? -sp : Keys.Down ? sp : 0.5f;
            pVel.x = Mathf.MoveTowards(pVel.x, dir * sp, 16f * dt);
            pVel.y = Mathf.MoveTowards(pVel.y, vy, 18f * dt);
            if (Keys.Jump && mid - WaterRow < 0.4f) pVel.y = -8.5f; // 浮出水面時往上一跳
            bool wall;
            MoveBox(ref pPos, P_SIZE, ref pVel, dt, out pFloor, out wall);
            return true;
        }

        void UpdateBubbles(float dt)
        {
            if (!Lake) return;
            bubbleT -= dt;
            if (inWater && bubbleT <= 0)
            {
                bubbleT = 0.28f + UnityEngine.Random.value * 0.3f;
                var s = Art.SpriteQuad("ui_white", world, false);
                s.SetMaterial(Art.Glow(null, GameState.Hex("#c8f4ff"), 1.1f, false));
                s.transform.localPosition = new Vector3(pPos.x + P_SIZE.x / 2 + facing * 0.25f, -(pPos.y + 0.3f), ZC - 0.05f);
                s.transform.localScale = Vector3.one * (0.35f + UnityEngine.Random.value * 0.35f);
                bubbles.Add(new Bubble { T = s.transform, Life = 2.4f, Phase = UnityEngine.Random.value * 6f });
            }
            for (int i = bubbles.Count - 1; i >= 0; i--)
            {
                var b = bubbles[i];
                b.Life -= dt;
                b.T.localPosition += new Vector3(Mathf.Sin(time * 5f + b.Phase) * 0.35f, 1.5f, 0) * dt;
                if (b.Life > 0 && -b.T.localPosition.y > WaterRow) continue;
                Destroy(b.T.gameObject);
                bubbles.RemoveAt(i);
            }
        }
    }
}
