using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.68 步調：一天有多長，全部集中在這裡調。改完用 Tools/pacing/run.sh 模擬，看第 1～4 章會變成幾天、幾小時。
    /// 目標：開局幾天 7～8 分鐘（好上手），之後慢慢長到一天 12～15 分鐘。
    /// </summary>
    public static class Pacing
    {
        // ---------------------------------------------------------------- 晚上
        /// <summary>晚上營業幾秒：第一次開店 110 秒，第 1 章 150 秒，之後每章 +15 秒，最多 195 秒。</summary>
        public static float NightLength { get { return NightLengthAt(Story.Chapter, Story.Stat("best_night") == 0); } }
        public static float NightLengthAt(int chapter, bool first) { return first ? 110f : Mathf.Min(150f + 15f * (chapter - 1), 195f); }

        /// <summary>客人來的間隔（秒，還會乘上聲望、星等、天氣、尖峰時段等倍率）。</summary>
        public const float SpawnMin = 7f, SpawnMax = 11f;
        public static float SpawnAvg { get { return (SpawnMin + SpawnMax) / 2f; } }
        /// <summary>聲望越高客人來得越快：★0 是 1 倍，★200 以上 0.8 倍。</summary>
        public static float RepSpawn(int rep) { return Mathf.Max(0.8f, 1f - rep * 0.001f); }

        /// <summary>尖峰時段：開店先暖場，中段客人變多，最後慢慢收。t＝營業進度 0～1。</summary>
        public const float RushFrom = 0.35f, RushTo = 0.65f;
        public static bool IsRush(float t) { return t >= RushFrom && t < RushTo; }
        public static float RushMult(float t) { return IsRush(t) ? 0.6f : 1.2f; }
        /// <summary>整晚平均下來，間隔要乘多少（預估客人數用）。</summary>
        public static float RushAverage { get { return 1f / ((RushTo - RushFrom) / 0.6f + (1f - RushTo + RushFrom) / 1.2f); } }

        /// <summary>煮一道菜幾秒（v0.81：三個爐子可以同時煮，之前是一個爐子 2 秒）。</summary>
        public const float CookTime = 4.5f;
        /// <summary>客人吃幾秒。</summary>
        public const float EatTime = 6f;

        // ---------------------------------------------------------------- 探勘
        /// <summary>氧氣上限（秒），氧氣罐 Lv1～Lv8。</summary>
        public static readonly float[] Oxygen = { 160f, 240f, 330f, 430f, 510f, 590f, 670f, 750f };
        /// <summary>背包格數，背包 Lv1～Lv8。</summary>
        public static readonly int[] Bag = { 16, 28, 42, 58, 68, 78, 88, 100 };
        /// <summary>噴射背包每秒多耗幾秒氧氣。</summary>
        public const float JetDrain = 2f;
    }
}
