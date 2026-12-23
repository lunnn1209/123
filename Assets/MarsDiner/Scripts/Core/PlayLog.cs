using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.68 遊玩計時：記錄每一天每個階段花了幾秒、哪一天哪一分鐘完成哪個任務，拿來調整步調。
    /// 在 Unity 編輯器裡寫到專案資料夾的 PlayLogs/slot&lt;n&gt;.csv，正式版寫到存檔資料夾。暫停和切出視窗的時間不算。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class PlayLog
    {
        /// <summary>欄位順序（也是 CSV 的欄位）。talk＝對話和過場，不算進各階段。</summary>
        public static readonly string[] Cols = { "World", "Dive", "Village", "Prep", "Night", "Result", "Talk" };
        static readonly float[] sec = new float[7];
        static int day = -1, slot = -1;

        static int IndexOf(string phase)
        {
            if (phase == "DiveResult" || phase == "NightResult") return 5;
            for (int i = 0; i < 5; i++) if (Cols[i] == phase) return i;
            return -1;
        }

        public static float Total { get { float t = 0; foreach (var s in sec) t += s; return t; } }

        public static void Tick(string phase, float dt)
        {
            if (day != GameState.Day || slot != GameState.Slot) Clear();
            int i = DialogueBox.Active ? 6 : IndexOf(phase);
            if (i >= 0) sec[i] += Mathf.Min(dt, 0.25f);
        }

        static void Clear()
        {
            day = GameState.Day;
            slot = GameState.Slot;
            for (int i = 0; i < sec.Length; i++) sec[i] = 0;
        }

        static string F(float v) { return v.ToString("0", CultureInfo.InvariantCulture); }

        /// <summary>一天結束（換日之前）。</summary>
        public static void EndDay()
        {
            var sb = new StringBuilder("day," + GameState.Day);
            foreach (var s in sec) sb.Append(',').Append(F(s));
            sb.Append(',').Append(F(Total)).Append(',').Append(F(GameState.PlayTime));
            sb.Append(',').Append(GameState.Money).Append(',').Append(GameState.Reputation);
            sb.Append(',').Append(GameState.Energy).Append(',').Append(Story.AllDone ? "-" : Story.Current.Id);
            Write(sb.ToString());
            Clear();
        }

        /// <summary>里程碑：接任務、完成任務。</summary>
        public static void Event(string what)
        {
            Write("event," + GameState.Day + "," + F(GameState.PlayTime) + "," + what + "," + GameState.Money + "," + GameState.Reputation);
        }

        public static string Folder
        {
            get
            {
#if UNITY_EDITOR
                return Path.Combine(Path.GetDirectoryName(Application.dataPath), "PlayLogs");
#else
                return Path.Combine(Application.persistentDataPath, "PlayLogs");
#endif
            }
        }

        static void Write(string line)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                var f = Path.Combine(Folder, "slot" + (GameState.Slot + 1) + ".csv");
                if (!File.Exists(f)) File.WriteAllText(f, "# day,<day>," + string.Join(",", Cols) + ",total,playtime,money,rep,energy,quest\n# event,<day>,<playtime>,<what>,money,rep\n");
                File.AppendAllText(f, line + "\n");
            }
            catch (System.Exception e) { Debug.LogWarning("[MarsDiner] 遊玩紀錄寫不進去：" + e.Message); }
        }
    }
}
