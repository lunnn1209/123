using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    [Serializable] public class SaveKV { public string k; public int v; }

    [Serializable]
    public class SaveTile
    {
        public int x, y; // v2 起：世界地圖上的格子座標
        public bool tilled, watered, sprinkler;
        public string crop;
        public int growth;
    }

    /// <summary>存檔內容（JsonUtility 不支援 Dictionary，所以都轉成清單）。</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 3; // 1 = 固定 10×6 農場；2 = 開放世界（格子座標）；3 = 農場搬進殖民地
        public string savedAt;   // ISO 時間，用來找「最近的存檔」
        public float playTime;
        public int day, money, reputation, sprinklers, energy, water;
        public bool goalReached;
        public List<SaveKV> storage = new List<SaveKV>();
        public List<SaveKV> minerals = new List<SaveKV>();
        public List<SaveKV> levels = new List<SaveKV>();
        public List<SaveKV> seeds = new List<SaveKV>();
        public List<SaveKV> flags = new List<SaveKV>();
        public List<string> built = new List<string>();
        public List<SaveTile> farm = new List<SaveTile>();
    }

    /// <summary>
    /// 3 個存檔欄位，存在 Application.persistentDataPath/save_0~2.json。
    /// 每天早上到農場時自動存檔（星露谷式：一天開始時存）。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class SaveSystem
    {
        public const int SlotCount = 3;

        static string PathOf(int slot) { return Path.Combine(Application.persistentDataPath, "save_" + slot + ".json"); }

        public static bool Exists(int slot) { return File.Exists(PathOf(slot)); }

        static List<SaveKV> ToList(Dictionary<string, int> d)
        {
            return d.Select(kv => new SaveKV { k = kv.Key, v = kv.Value }).ToList();
        }

        /// <summary>讀回時以目前的預設清單為準，新版本加的道具不會因舊存檔而缺 key。</summary>
        static void Fill(Dictionary<string, int> d, List<SaveKV> list)
        {
            if (list == null) return;
            foreach (var kv in list) if (kv != null && kv.k != null) d[kv.k] = kv.v;
        }

        public static void Save(int slot)
        {
            var s = new SaveData
            {
                savedAt = DateTime.Now.ToString("o"),
                playTime = GameState.PlayTime,
                day = GameState.Day,
                money = GameState.Money,
                reputation = GameState.Reputation,
                sprinklers = GameState.Sprinklers,
                energy = GameState.Energy,
                water = GameState.Water,
                goalReached = GameState.GoalReached,
                storage = ToList(GameState.Storage),
                minerals = ToList(GameState.Minerals),
                levels = ToList(GameState.Levels),
                seeds = ToList(GameState.Seeds),
                flags = ToList(GameState.Flags),
                built = GameState.Built.ToList(),
            };
            foreach (var kv in GameState.Farm)
            {
                var t = kv.Value;
                s.farm.Add(new SaveTile { x = kv.Key.x, y = kv.Key.y, tilled = t.Tilled, watered = t.Watered, sprinkler = t.Sprinkler, crop = string.IsNullOrEmpty(t.Crop) ? "" : t.Crop, growth = t.Growth });
            }
            try
            {
                // 先寫暫存檔再換名，避免寫到一半當機把存檔弄壞
                string path = PathOf(slot), tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(s, true));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MarsDiner] 存檔失敗：" + e.Message);
            }
        }

        public static SaveData Peek(int slot)
        {
            if (!Exists(slot)) return null;
            try { return JsonUtility.FromJson<SaveData>(File.ReadAllText(PathOf(slot))); }
            catch (Exception e) { Debug.LogWarning("[MarsDiner] 存檔 " + (slot + 1) + " 損毀：" + e.Message); return null; }
        }

        public static bool Load(int slot)
        {
            var s = Peek(slot);
            if (s == null) return false;
            GameState.Reset();
            GameState.Slot = slot;
            GameState.PlayTime = s.playTime;
            GameState.Day = Mathf.Max(1, s.day);
            GameState.Money = s.money;
            GameState.Reputation = s.reputation;
            GameState.Sprinklers = s.sprinklers;
            GameState.Energy = s.energy;
            GameState.Water = s.water;
            GameState.GoalReached = s.goalReached;
            Fill(GameState.Storage, s.storage);
            Fill(GameState.Minerals, s.minerals);
            Fill(GameState.Levels, s.levels);
            Fill(GameState.Seeds, s.seeds);
            // 新遊戲才有的預設旗標先拿掉，舊存檔才會跑搬家（溫室農場 v0.35、開墾 v0.36）
            GameState.Flags.Remove("farm_gh");
            GameState.Flags.Remove("colony_v36");
            Fill(GameState.Flags, s.flags);
            if (s.built != null) foreach (var b in s.built) GameState.Built.Add(b);
            if (s.farm != null)
            {
                bool legacy = s.version < 2;
                for (int i = 0; i < s.farm.Count; i++)
                {
                    var st = s.farm[i];
                    if (st == null) continue;
                    if (!st.tilled && !st.sprinkler && string.IsNullOrEmpty(st.crop)) continue;
                    // 舊存檔：10×6 的第 i 格，放到新地圖農場的左下角
                    var c = legacy
                        ? GameState.LegacyFarmOrigin + new Vector2Int(i % GameState.LegacyFarmW, i / GameState.LegacyFarmW)
                        : new Vector2Int(st.x, st.y);
                    // v0.12 以前的存檔：農場在地圖左下角，搬到殖民地裡的新農田
                    if (s.version < 3) c = GameState.MigrateFarmCell(c);
                    var t = GameState.FarmAtOrNew(c);
                    t.Tilled = st.tilled;
                    t.Watered = st.watered;
                    t.Sprinkler = st.sprinkler;
                    t.Crop = string.IsNullOrEmpty(st.crop) ? null : st.crop;
                    t.Growth = st.growth;
                }
            }
            Colony.MigrateLegacy(); // v0.35 以前的存檔：殖民地早就蓋好、大家都在
            return true;
        }

        public static void Delete(int slot)
        {
            try { if (Exists(slot)) File.Delete(PathOf(slot)); } catch (Exception) { }
        }

        /// <summary>最近存過的欄位，沒有存檔回傳 -1。</summary>
        public static int Latest()
        {
            int best = -1;
            DateTime bestT = DateTime.MinValue;
            for (int i = 0; i < SlotCount; i++)
            {
                var s = Peek(i);
                if (s == null) continue;
                DateTime t;
                if (!DateTime.TryParse(s.savedAt, null, System.Globalization.DateTimeStyles.RoundtripKind, out t)) t = DateTime.MinValue;
                if (best < 0 || t > bestT) { best = i; bestT = t; }
            }
            return best;
        }

        public static string FormatTime(float sec)
        {
            int m = Mathf.FloorToInt(sec / 60f);
            return (m / 60) + " 小時 " + (m % 60) + " 分";
        }

        /// <summary>存檔欄位的一行摘要。</summary>
        static string StarsOf(int rep)
        {
            int n = 0;
            foreach (var t in GameState.StarAt) if (rep >= t) n++;
            n = Mathf.Clamp(n, 1, 5);
            return new string('★', n) + new string('☆', 5 - n);
        }

        public static string Summary(int slot)
        {
            var s = Peek(slot);
            if (s == null) return Exists(slot) ? "<color=#ff6a5a>（存檔損毀）</color>" : "<color=#8a93a8>（空的存檔欄位）</color>";
            DateTime t;
            string when = DateTime.TryParse(s.savedAt, null, System.Globalization.DateTimeStyles.RoundtripKind, out t) ? t.ToString("yyyy/MM/dd HH:mm") : "";
            return "第 " + Ui.Y(s.day + "") + " 個火星日　資金 " + Ui.Y("$" + s.money) + "　評價 " + Ui.Y(StarsOf(s.reputation)) +
                   "\n<color=#8a93a8>遊玩 " + FormatTime(s.playTime) + "　" + when + "</color>";
        }
    }
}
