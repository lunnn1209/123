using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.74 第 2 章加長的地表任務：插路標旗、修漏水的水塔、修暖爐、收家書（地圖上走過去按 E），
    /// 保溫布（在溫室農場裡面）、叮咚跟在後面學送便當。水管和送便當的玩法跟第 3、4 章共用（FieldTasks4）。
    /// </summary>
    public partial class WorldPhase
    {
        // ================================================================ 放東西

        List<Vector2> PlaceV74(FieldTasks.Def d, int seed)
        {
            switch (d.Key)
            {
                case "sign": return PickSpots(d.Count, seed, 12f, d.Areas);
                case "leakfix": return PickSpots(d.Count, seed, 12f, d.Areas);
                case "pipe2": return PickSpots(d.Count, seed, 13f, d.Areas);
                case "heater": return PickSpots(d.Count, seed, 12f, d.Areas);
                case "deliver2": return PickSpots(d.Count, seed, 11f, d.Areas);
                case "letter": return PickSpots(d.Count, seed, 9f, d.Areas);
                case "cover": return PickFarmSpots(d.Count, seed);
            }
            return null;
        }

        bool AddSpotV74(string key, int i, Vector2 at)
        {
            switch (key)
            {
                case "sign": AddSpot(FieldSpot.Kind.Sign, i, at, "Objects/sign_mark"); break;
                case "leakfix": AddSpot(FieldSpot.Kind.WaterLeak, i, at, "Objects/water_leak_0"); break;
                case "heater": AddSpot(FieldSpot.Kind.Heater, i, at, "Objects/heater_off"); break;
                case "cover": AddSpot(FieldSpot.Kind.Cover, i, at, "Objects/frost_sprout"); break;
                case "letter":
                    var f = AddSpot(FieldSpot.Kind.Letter, i, at, "Chars/player_down_0");
                    f.GetComponent<SpriteRenderer>().color = FieldSpot.SettlerTints[i % 3];
                    AddEnvelope(f.transform);
                    break;
                default: return false;
            }
            return true;
        }

        static void AddEnvelope(Transform who)
        {
            var go = new GameObject("Envelope");
            go.transform.SetParent(who, false);
            go.transform.localPosition = new Vector3(0, 1.85f, 0);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WorldArt.Get("Objects/envelope");
            sr.sortingOrder = 4000; // 永遠在人的上面，遠遠就看得到
        }

        /// <summary>溫室農場裡面的空地：不在田、樹、水、石板路旁邊。</summary>
        List<Vector2> PickFarmSpots(int n, int seed)
        {
            var rng = new System.Random(seed);
            var list = new List<Vector2>();
            var o = GameState.GreenhouseOrigin;
            for (int t = 0; t < 4000 && list.Count < n; t++)
            {
                var c = new Vector2Int(o.x + rng.Next(3, 50), o.y + rng.Next(7, 31));
                if (Mathf.Abs(c.x - (o.x + 27)) < 4 && c.y < o.y + 6) continue; // 門口的石板路
                bool ok = true;
                for (int dx = -1; dx <= 1 && ok; dx++)
                    for (int dy = -1; dy <= 1 && ok; dy++)
                    {
                        var k = c + new Vector2Int(dx, dy);
                        FarmTile ft;
                        ok = !map.IsWall(k) && !Solid(map.CellCenter(k)) && !(GameState.Farm.TryGetValue(k, out ft) && ft.Tilled);
                    }
                var p = (Vector2)map.CellCenter(c) - new Vector2(0, 0.3f);
                float gap = t < 2500 ? 8f : 4f;
                if (!ok || list.Any(q => Vector2.Distance(p, q) < gap)) continue;
                list.Add(p);
            }
            return list;
        }

        // ---------------------------------------------------------------- 留在地圖上的東西（路標旗、修好的暖爐）

        static void Keep(string key, FieldSpot f)
        {
            GameState.Flags["keep_" + key + "_" + f.index] = Mathf.RoundToInt(f.transform.position.x * 10f) * 10000 + Mathf.RoundToInt(f.transform.position.y * 10f);
        }

        /// <summary>每天早上：之前插好的路標旗、修好的暖爐還在原地。</summary>
        void AddKept()
        {
            foreach (var kv in new[] { new[] { "sign", "Objects/sign_flag" }, new[] { "heater", "Objects/heater_on" }, new[] { "antenna", "Objects/antenna_on" } })
                for (int i = 0; i < 5; i++)
                {
                    int v = GameState.Flag("keep_" + kv[0] + "_" + i);
                    if (v <= 0) continue;
                    var go = new GameObject("Kept_" + kv[0] + "_" + i);
                    go.transform.SetParent(map.transform, false);
                    go.transform.position = new Vector3(v / 10000 / 10f, v % 10000 / 10f, 0);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = WorldArt.Get(kv[1]);
                    WorldArt.Sort(sr);
                    if (kv[0] == "heater") AddLampGlow(go.transform);
                }
            if (GameState.Flag("keep_flower_0") > 0) { AddFlower(); RefreshInteractables(); } // v0.75
        }

        // ================================================================ 按 E

        /// <summary>這是第幾個完成的（從 0 算）：「最後一個」的台詞要照完成的順序，不是照編號。</summary>
        static int Nth(string key, int count) { int n = 0; for (int i = 0; i < count; i++) if (FieldTasks.IsDone(key, i)) n++; return Mathf.Clamp(n, 0, count - 1); }

        static readonly string[] SignSays =
        {
            "插穩了。從這裡回頭，剛好看得到水塔。", "插穩了。旗子被風拉直，像在指路。", "插穩了。旁邊有三個人的腳印，繞了好幾圈。",
            "插穩了。你在旗桿上綁了一小包乾糧。", "最後一支也插穩了。五支旗子，連成一條回家的線。",
        };
        static readonly string[] LeakSays =
        {
            "鎖緊了。地上那一灘水，已經結成薄薄的冰。", "鎖緊了。有人在下面放了一個碗，接了半碗。", "鎖緊了。接頭上，貼著一張小鍋畫的叉叉。", "最後一個也不漏了。",
        };
        static readonly string[] HeaterSays =
        {
            "暖爐亮了。走廊的人，一個一個探出頭來。", "爐子裡掉出一隻襪子。……難怪。", "點著了！有人把手伸過來，又不好意思地縮回去。", "四台都熱了。窗戶上的霜，慢慢往下流。",
        };
        static readonly string[] CoverSays =
        {
            "這一塊原本是小禾的棉被，上面有一朵褪色的花。", "這一塊有咖啡漬，是水塔管理員的。", "這一塊是軌道站的隔熱布，摸起來會沙沙響。",
            "這一塊繡著名字，可是被剪掉一半了。", "這一塊是莉亞指揮官的圍巾。她說她不冷。", "六塊都蓋好了。布底下，暖暖的。",
        };
        static readonly string[] FirstPipeSays =
        {
            "水走得很慢。你把耳朵貼在管子上，聽得到它一格一格爬上來。", "管子外面馬上結了一層白霜。……是真的冰脈水。", "三段都接通了。水塔的水位，往上跳了一格。",
        };
        static readonly string[] FirstGuestSays =
        {
            "「送到門口來？……地球的我家，都沒有這麼好。」", "「我值夜班，每次醒來餐館都打烊了。今天第一次吃到熱的。」", "「後面那台小機器人是你的徒弟嗎？它一直在鞠躬。」",
            "「我的腳凍傷了，走不過去。……謝謝你走過來。」", "「等一下！碗我洗好再還你！……叮咚？它叫叮咚嗎？」",
        };

        static Line[] LetterSays(int i)
        {
            switch (i)
            {
                case 0: return new[] { L("settler", "這封是給我媽的。我跟她說，這裡很暖。"), L("settler", "寫的時候是騙她的。後來暖爐修好了……就不算騙了。") };
                case 1: return new[] { L("settler", "可以幫我看一下信封嗎？我太久沒寫字了。"), N("寄件地址寫著「火星，餐館旁邊」。你跟他說，這樣就找得到了。") };
                case 2: return new[] { L("settler", "裡面我放了一小撮紅色的沙子。規定說不行……"), L("settler", "你可以假裝，沒有聽到沙沙的聲音嗎？") };
                case 3: return new[] { L("settler", "我寫了七張，最後只剩一句話。"), L("settler", "「這裡的湯很好喝。」……你不要笑，我想了三天。") };
                default: return new[] { N("老喬把信封壓平，又壓平了一次。"), L("settler", "收信人是我太太。地址，是我們以前住的地方。"), L("settler", "……沒有人會收。沒關係。你幫我放進去就好。") };
            }
        }

        void UseV74(FieldSpot f)
        {
            var at = f.transform.position + Vector3.up * 1.4f;
            int i = f.index;
            var sr = f.GetComponent<SpriteRenderer>();
            switch (f.kind)
            {
                case FieldSpot.Kind.Sign:
                    TimingPanel.Open(transform, "插路標旗", "風會把旗桿吹歪。亮條跑進綠色區的時候，用力插下去。", 2, 0.8f, gold =>
                    {
                        sr.sprite = WorldArt.Get("Objects/sign_flag");
                        sr.color = Color.white;
                        Float(at, gold == 2 ? "插得好直！" : "插好了！", gold == 2 ? Ui.Yellow : Ui.Cyan);
                        ShowMsg(SignSays[Nth("sign", 5)], 4f);
                        Keep("sign", f);
                        DoneV73(f, "sign", false);
                    });
                    break;
                case FieldSpot.Kind.WaterLeak:
                    TimingPanel.Open(transform, "修漏水的接頭", "趁水壓掉下來的瞬間，把接頭鎖緊。", 2, 0.85f, gold =>
                    {
                        sr.sprite = WorldArt.Get("Objects/water_ok");
                        if (gold == 2) { GameState.Storage["ice"] += 2; Float(at, "完美！接到的水凍成冰晶 +2", Ui.Yellow); }
                        else Float(at, "不漏了！", Ui.Cyan);
                        ShowMsg(LeakSays[Nth("leakfix", 4)], 4f);
                        DoneV73(f, "leakfix", false);
                    });
                    break;
                case FieldSpot.Kind.Heater:
                    TimingPanel.Open(transform, "修暖爐", "三個零件都對上，火才點得起來。", 3, 0.8f, gold =>
                    {
                        sr.sprite = WorldArt.Get("Objects/heater_on");
                        AddLampGlow(f.transform);
                        if (gold == 3) { GameState.Reputation += 3; Float(at, "完美！聲望 +3", Ui.Yellow); }
                        else Float(at, "暖起來了！", Ui.Yellow);
                        ShowMsg(HeaterSays[Nth("heater", 4)], 4f);
                        Keep("heater", f);
                        DoneV73(f, "heater", false);
                    });
                    break;
                case FieldSpot.Kind.Cover:
                    sr.sprite = WorldArt.Get("Objects/warm_cloth");
                    Sfx.Play("pickup", 0.9f, 0.7f);
                    Float(at, "蓋好了", Ui.Cyan);
                    ShowMsg(CoverSays[Nth("cover", 6)], 4f);
                    DoneV73(f, "cover", false);
                    break;
                case FieldSpot.Kind.Letter:
                    var e = f.transform.Find("Envelope");
                    if (e != null) Destroy(e.gameObject);
                    Sfx.Play("pickup");
                    Float(at, "收到一封信", Ui.Yellow);
                    DoneV73(f, "letter", false, LetterSays(i));
                    break;
            }
        }

        /// <summary>在溫室農場裡：菜苗在哪個方向。</summary>
        string CoverText()
        {
            var d = FieldTasks.Current;
            if (d == null || d.Key != "cover" || !InFarm) return "";
            var c = NearestSpot(FieldSpot.Kind.Cover);
            if (c == null) return "";
            return "趴下來的菜苗　" + Direction(c.transform.position) + "　還有 " + field.Count(f => f != null && f.kind == FieldSpot.Kind.Cover && !f.done) + " 處";
        }
        bool InFarm { get { var p = PlayerFeet - new Vector2(GameState.GreenhouseOrigin.x, GameState.GreenhouseOrigin.y); return p.x > -2 && p.y > -2 && p.x < 58 && p.y < 42; } }

        void DebugCover()
        {
            var c = NearestSpot(FieldSpot.Kind.Cover);
            if (c != null) DebugMove((Vector2)c.transform.position + new Vector2(0.9f, 0));
        }

        // ================================================================ 叮咚跟在後面

        Townsfolk botHome;
        GameObject botFollow;

        void AddBotFollower()
        {
            foreach (var t in map.GetComponentsInChildren<Townsfolk>(true)) if (t.townId == "bot" && t.gameObject.activeSelf) { botHome = t; t.gameObject.SetActive(false); }
            botFollow = new GameObject("BotFollow");
            botFollow.transform.SetParent(fieldRoot, false);
            botFollow.transform.position = PlayerIndoors ? DinerFront : PlayerFeet;
            botFollow.AddComponent<SpriteRenderer>().sprite = WorldArt.Get("Chars/town_bot");
            var f = botFollow.AddComponent<Follower>();
            f.slot = 0;
            f.sprite = "Chars/town_bot";
            f.still = true;
        }

        void EndBotFollower()
        {
            if (botFollow != null)
            {
                if (botHome != null) botHome.transform.position = botFollow.transform.position; // 從現在的位置繼續逛
                Destroy(botFollow);
            }
            botFollow = null;
            if (botHome != null) botHome.gameObject.SetActive(true);
            botHome = null;
        }
    }
}
