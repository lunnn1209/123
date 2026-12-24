using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// v0.39 音效與音樂：全部用程式即時合成（不需要音檔），之後可以換成正式素材。
    /// Sfx.Play("dig") 播音效；Sfx.Music("farm") 切換背景音樂（會淡入淡出）。
    /// 音量：設定裡的主音量（AudioListener）× 音效／音樂音量。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class Sfx : MonoBehaviour
    {
        const int SR = 22050;
        static Sfx inst;
        AudioSource[] pool;
        AudioSource musicA, musicB;
        int next;
        string musicId = "";
        float fade = 1f;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> lastPlay = new Dictionary<string, float>();

        public static float SfxVol { get { return Settings.SfxVolume / 10f; } }
        public static float MusicVol { get { return Settings.MusicVolume / 10f * 0.55f; } }

        static Sfx I
        {
            get
            {
                if (inst == null)
                {
                    var go = new GameObject("Sfx");
                    DontDestroyOnLoad(go);
                    inst = go.AddComponent<Sfx>();
                    // 場景的相機是程式建的、沒有 AudioListener：這裡放一個常駐的，聲音才聽得到
                    if (FindAnyObjectByType<AudioListener>() == null) go.AddComponent<AudioListener>();
                    inst.pool = new AudioSource[12];
                    for (int i = 0; i < inst.pool.Length; i++) { inst.pool[i] = go.AddComponent<AudioSource>(); inst.pool[i].playOnAwake = false; }
                    inst.musicA = go.AddComponent<AudioSource>(); inst.musicA.loop = true; inst.musicA.playOnAwake = false;
                    inst.musicB = go.AddComponent<AudioSource>(); inst.musicB.loop = true; inst.musicB.playOnAwake = false;
                }
                return inst;
            }
        }

        /// <summary>播一個音效。minGap：同一個音效最短間隔（避免一幀疊十次）。</summary>
        public static void Play(string id, float vol = 1f, float pitch = 1f, float minGap = 0.04f)
        {
            if (SfxVol <= 0f) return;
            float now = Time.unscaledTime, last;
            if (lastPlay.TryGetValue(id, out last) && now - last < minGap) return;
            lastPlay[id] = now;
            var clip = Clip(id);
            if (clip == null) return;
            var s = I.pool[I.next];
            I.next = (I.next + 1) % I.pool.Length;
            s.pitch = pitch * UnityEngine.Random.Range(0.95f, 1.05f);
            s.PlayOneShot(clip, vol * SfxVol);
        }

        /// <summary>切換背景音樂（同一首不會重播）。null／"" 是安靜。</summary>
        public static void Music(string id)
        {
            id = id ?? "";
            if (I.musicId == id) return;
            I.musicId = id;
            var tmp = I.musicA; I.musicA = I.musicB; I.musicB = tmp; // A＝新的、B＝淡出舊的
            I.musicA.clip = id == "" ? null : Clip("m_" + id);
            I.musicA.volume = 0f;
            if (I.musicA.clip != null) I.musicA.Play();
            I.fade = 0f;
        }

        void Update()
        {
            fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / 1.2f);
            musicA.volume = fade * MusicVol;
            musicB.volume = (1f - fade) * MusicVol;
            if (fade >= 1f && musicB.isPlaying) musicB.Stop();
        }

        // ================================================================ 合成

        static AudioClip Clip(string id)
        {
            AudioClip c;
            if (clips.TryGetValue(id, out c)) return c;
            float[] d = Make(id);
            if (d == null) { clips[id] = null; return null; }
            c = AudioClip.Create(id, d.Length, 1, SR, false);
            c.SetData(d, 0);
            clips[id] = c;
            return c;
        }

        static System.Random rng = new System.Random(7);
        static float Noise() { return (float)(rng.NextDouble() * 2 - 1); }

        /// <summary>一段聲音：頻率從 f0 滑到 f1，wave 0＝正弦 1＝方波 2＝鋸齒 3＝三角；音量包絡 attack／decay。</summary>
        static void Tone(float[] buf, float start, float dur, float f0, float f1, int wave, float amp, float attack = 0.005f)
        {
            int s0 = (int)(start * SR), n = (int)(dur * SR);
            double ph = 0;
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(f0, f1, t);
                ph += f / SR;
                float p = (float)(ph - Math.Floor(ph));
                float v;
                switch (wave)
                {
                    case 1: v = p < 0.5f ? 0.6f : -0.6f; break;
                    case 2: v = (p * 2 - 1) * 0.7f; break;
                    case 3: v = (p < 0.5f ? p * 4 - 1 : 3 - p * 4); break;
                    default: v = Mathf.Sin(p * Mathf.PI * 2); break;
                }
                float env = Mathf.Min(1f, i / (attack * SR + 1)) * (1 - t) * (1 - t);
                buf[s0 + i] += v * amp * env;
            }
        }

        /// <summary>一段雜音（lp：越小越悶；越大越亮），可以用來做爆破、沙沙聲、嘶嘶聲。</summary>
        static void Hiss(float[] buf, float start, float dur, float amp, float lp, float lpEnd = -1, bool swell = false)
        {
            if (lpEnd < 0) lpEnd = lp;
            int s0 = (int)(start * SR), n = (int)(dur * SR);
            float y = 0;
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float t = i / (float)n;
                float k = Mathf.Lerp(lp, lpEnd, t);
                y += (Noise() - y) * k;
                float env = swell ? Mathf.Sin(t * Mathf.PI) : (1 - t) * (1 - t);
                buf[s0 + i] += y * amp * env;
            }
        }

        static float[] Buf(float sec) { return new float[(int)(sec * SR)]; }

        static float Note(int semi) { return 261.63f * Mathf.Pow(2f, semi / 12f); } // 0＝C4

        static float[] Make(string id)
        {
            float[] b;
            switch (id)
            {
                // ---- 地底
                case "dig": b = Buf(0.07f); Hiss(b, 0, 0.07f, 0.5f, 0.35f); Tone(b, 0, 0.05f, 180, 120, 0, 0.3f); return b;
                case "break": b = Buf(0.25f); Hiss(b, 0, 0.22f, 0.8f, 0.5f, 0.08f); Tone(b, 0, 0.12f, 160, 60, 1, 0.25f); return b;
                case "ore": b = Buf(0.35f); Hiss(b, 0, 0.15f, 0.5f, 0.4f, 0.1f); Tone(b, 0.04f, 0.18f, 1568, 1568, 0, 0.25f); Tone(b, 0.11f, 0.22f, 2093, 2093, 0, 0.22f); return b;
                case "pickup": b = Buf(0.12f); Tone(b, 0, 0.11f, 660, 1100, 1, 0.22f); return b;
                case "hit": b = Buf(0.06f); Hiss(b, 0, 0.05f, 0.4f, 0.6f); Tone(b, 0, 0.05f, 420, 260, 1, 0.2f); return b;
                case "kill": b = Buf(0.35f); Hiss(b, 0, 0.3f, 0.7f, 0.3f, 0.05f); Tone(b, 0, 0.25f, 320, 70, 2, 0.35f); return b;
                case "hurt": b = Buf(0.3f); Tone(b, 0, 0.25f, 170, 70, 1, 0.4f); Hiss(b, 0, 0.12f, 0.4f, 0.2f); return b;
                case "jump": b = Buf(0.12f); Tone(b, 0, 0.11f, 280, 620, 1, 0.18f); return b;
                case "jet": b = Buf(0.1f); Hiss(b, 0, 0.1f, 0.25f, 0.15f, 0.15f, true); return b;
                case "torch": b = Buf(0.35f); Hiss(b, 0, 0.32f, 0.45f, 0.05f, 0.4f, true); Tone(b, 0.05f, 0.2f, 300, 500, 0, 0.12f); return b;
                case "net": b = Buf(0.35f);
                    for (int k = 0; k < 5; k++) Tone(b, k * 0.05f, 0.08f, 1400 - k * 180, 700 - k * 80, 2, 0.18f);
                    Hiss(b, 0, 0.3f, 0.3f, 0.8f); return b;
                case "beacon": b = Buf(0.8f); Tone(b, 0, 0.75f, 300, 1600, 3, 0.3f, 0.05f); Tone(b, 0, 0.75f, 450, 2400, 0, 0.15f, 0.05f); return b;
                case "alarm": b = Buf(0.5f); Tone(b, 0, 0.22f, 880, 880, 1, 0.2f); Tone(b, 0.25f, 0.22f, 660, 660, 1, 0.2f); return b;
                case "chest": b = Buf(0.5f); Tone(b, 0, 0.15f, Note(7), Note(7), 3, 0.3f); Tone(b, 0.12f, 0.3f, Note(12), Note(12), 3, 0.3f); Tone(b, 0.12f, 0.3f, Note(16), Note(16), 0, 0.15f); return b;
                // ---- 農場、殖民地
                case "till": b = Buf(0.14f); Hiss(b, 0, 0.12f, 0.6f, 0.12f); Tone(b, 0, 0.08f, 140, 90, 0, 0.35f); return b;
                case "water": b = Buf(0.35f); Hiss(b, 0, 0.32f, 0.35f, 0.5f, 0.2f, true); Tone(b, 0.05f, 0.1f, 900, 600, 0, 0.08f); Tone(b, 0.15f, 0.1f, 1100, 700, 0, 0.06f); return b;
                case "plant": b = Buf(0.1f); Tone(b, 0, 0.09f, 520, 780, 3, 0.25f); return b;
                case "harvest": b = Buf(0.35f); Tone(b, 0, 0.1f, 400, 900, 0, 0.35f); Tone(b, 0.08f, 0.2f, Note(16), Note(16), 3, 0.2f); Tone(b, 0.14f, 0.2f, Note(19), Note(19), 3, 0.2f); return b;
                case "door": b = Buf(0.3f); Hiss(b, 0, 0.28f, 0.3f, 0.06f, 0.2f, true); Tone(b, 0, 0.12f, 220, 180, 0, 0.15f); return b;
                case "build": b = Buf(0.6f);
                    for (int k = 0; k < 3; k++) { Hiss(b, k * 0.15f, 0.1f, 0.6f, 0.25f); Tone(b, k * 0.15f, 0.1f, 160, 100, 1, 0.25f); }
                    Tone(b, 0.45f, 0.15f, Note(12), Note(12), 3, 0.25f); return b;
                case "machine": b = Buf(0.4f); Tone(b, 0, 0.35f, 110, 140, 2, 0.15f, 0.05f); Hiss(b, 0, 0.35f, 0.2f, 0.1f, 0.1f, true); return b;
                // ---- 餐館
                case "cook": b = Buf(0.6f); Hiss(b, 0, 0.6f, 0.3f, 0.9f, 0.7f, true); return b;
                case "ding": b = Buf(0.6f); Tone(b, 0, 0.55f, 1568, 1568, 0, 0.3f); Tone(b, 0, 0.55f, 2093, 2093, 0, 0.12f); return b;
                case "coin": b = Buf(0.35f); Tone(b, 0, 0.08f, 1319, 1319, 1, 0.15f); Tone(b, 0.07f, 0.25f, 1760, 1760, 1, 0.15f); return b;
                case "angry": b = Buf(0.4f); Tone(b, 0, 0.35f, 240, 150, 2, 0.25f); return b;
                case "door_bell": b = Buf(0.5f); Tone(b, 0, 0.25f, Note(16), Note(16), 0, 0.25f); Tone(b, 0.2f, 0.3f, Note(12), Note(12), 0, 0.25f); return b;
                // ---- 介面
                case "click": b = Buf(0.04f); Tone(b, 0, 0.035f, 1500, 1200, 3, 0.18f); return b;
                case "open": b = Buf(0.12f); Tone(b, 0, 0.1f, 500, 900, 3, 0.18f); return b;
                case "close": b = Buf(0.12f); Tone(b, 0, 0.1f, 900, 500, 3, 0.18f); return b;
                case "heartbeat": b = Buf(0.55f); Tone(b, 0, 0.2f, 70, 42, 0, 0.75f, 0.01f); Tone(b, 0.2f, 0.3f, 62, 36, 0, 0.55f, 0.01f); return b; // v0.71
                case "rain": b = Buf(1.6f); Hiss(b, 0, 1.6f, 0.16f, 0.5f, 0.45f, true); return b;
                case "goal": b = Buf(0.5f); Tone(b, 0, 0.12f, Note(12), Note(12), 1, 0.15f); Tone(b, 0.1f, 0.3f, Note(19), Note(19), 1, 0.15f); return b;
                case "quest": b = Buf(1.0f);
                    { int[] m = { 7, 12, 16, 19 }; for (int k = 0; k < 4; k++) Tone(b, k * 0.1f, k == 3 ? 0.6f : 0.15f, Note(m[k]), Note(m[k]), 1, 0.15f); Tone(b, 0.3f, 0.6f, Note(0), Note(0), 3, 0.2f); }
                    return b;
                case "levelup": b = Buf(1.3f);
                    { int[] m = { 0, 4, 7, 12, 16, 19, 24 }; for (int k = 0; k < m.Length; k++) Tone(b, k * 0.07f, k == m.Length - 1 ? 0.8f : 0.14f, Note(m[k]), Note(m[k]), 1, 0.13f); Tone(b, 0.45f, 0.8f, Note(-12), Note(-12), 3, 0.25f); }
                    return b;
                // ---- 音樂（循環）
                case "m_farm": return MusicFarm();
                case "m_dive": return MusicDive();
                case "m_night": return MusicNight();
                case "m_title": return MusicTitle();
                case "m_village": return MusicVillage();
            }
            return null;
        }

        // ---------------------------------------------------------------- 音樂（16 秒左右的循環，程式產生）

        /// <summary>早上：輕快的五聲音階琶音＋暖暖的和弦墊（C–Am–F–G）。</summary>
        static float[] MusicFarm()
        {
            float beat = 60f / 96f;
            int bars = 8;
            var b = Buf(bars * 4 * beat);
            int[][] chords = { new[] { 0, 4, 7 }, new[] { -3, 0, 4 }, new[] { -7, -3, 0 }, new[] { -5, -1, 2 } };
            int[] penta = { 0, 2, 4, 7, 9, 12, 14, 16 };
            var r = new System.Random(3);
            for (int bar = 0; bar < bars; bar++)
            {
                var ch = chords[bar % 4];
                float t0 = bar * 4 * beat;
                foreach (var n in ch) Tone(b, t0, 4 * beat, Note(n - 12), Note(n - 12), 0, 0.07f, 0.3f);
                Tone(b, t0, 2 * beat, Note(ch[0] - 24), Note(ch[0] - 24), 3, 0.12f, 0.02f);
                Tone(b, t0 + 2 * beat, 2 * beat, Note(ch[0] - 24 + 7), Note(ch[0] - 24 + 7), 3, 0.1f, 0.02f);
                for (int s = 0; s < 8; s++)
                {
                    if (r.NextDouble() < 0.25) continue;
                    int n = penta[r.Next(penta.Length)];
                    Tone(b, t0 + s * beat / 2, beat * 0.9f, Note(n), Note(n), 3, 0.07f, 0.005f);
                }
            }
            return Normalize(b, 0.8f);
        }

        /// <summary>地底：低沉的嗡嗡聲＋偶爾滴落的水滴聲（小調、空曠）。</summary>
        static float[] MusicDive()
        {
            var b = Buf(18f);
            Tone(b, 0, 18f, 55f, 55f, 0, 0.18f, 3f);
            Tone(b, 0, 18f, 82.4f, 82.4f, 0, 0.1f, 4f);
            Hiss(b, 0, 18f, 0.05f, 0.01f, 0.01f, true);
            int[] minor = { 0, 3, 7, 10, 12, 15 };
            var r = new System.Random(11);
            for (int k = 0; k < 14; k++)
            {
                float t = (float)r.NextDouble() * 17f;
                int n = minor[r.Next(minor.Length)] + 12;
                Tone(b, t, 0.9f, Note(n), Note(n), 0, 0.06f, 0.002f);
                Tone(b, t + 0.3f, 0.9f, Note(n), Note(n), 0, 0.025f, 0.002f); // 回音
            }
            // 首尾淡入淡出，循環時才不會啪一聲
            Edge(b, 0.6f);
            return Normalize(b, 0.7f);
        }

        /// <summary>晚上：爵士感的走路貝斯＋七和弦＋輕輕的鈸。</summary>
        static float[] MusicNight()
        {
            float beat = 60f / 112f;
            int bars = 8;
            var b = Buf(bars * 4 * beat);
            int[][] chords = { new[] { 5, 9, 12, 16 }, new[] { 4, 7, 11, 14 }, new[] { 2, 5, 9, 12 }, new[] { 0, 4, 7, 11 } }; // Fmaj7 Em7 Dm7 Cmaj7
            var r = new System.Random(5);
            for (int bar = 0; bar < bars; bar++)
            {
                var ch = chords[bar % 4];
                float t0 = bar * 4 * beat;
                for (int q = 0; q < 4; q++)
                {
                    int bn = ch[r.Next(ch.Length)] - 24;
                    Tone(b, t0 + q * beat, beat * 0.95f, Note(bn), Note(bn), 3, 0.16f, 0.005f);
                    Hiss(b, t0 + q * beat + beat / 2, 0.05f, 0.05f, 0.9f);
                }
                foreach (var n in ch)
                {
                    Tone(b, t0 + beat * 1.5f, beat * 0.6f, Note(n - 12), Note(n - 12), 3, 0.05f, 0.01f);
                    Tone(b, t0 + beat * 3f, beat * 0.4f, Note(n - 12), Note(n - 12), 3, 0.04f, 0.01f);
                }
            }
            return Normalize(b, 0.8f);
        }

        /// <summary>標題：慢慢起伏的和弦墊。</summary>
        static float[] MusicTitle()
        {
            var b = Buf(16f);
            int[][] chords = { new[] { 0, 7, 16 }, new[] { -3, 4, 12 }, new[] { -7, 0, 9 }, new[] { -5, 2, 11 } };
            for (int k = 0; k < 4; k++)
                foreach (var n in chords[k]) Tone(b, k * 4f, 4.6f, Note(n - 12), Note(n - 12), 0, 0.08f, 1.2f);
            Edge(b, 0.8f);
            return Normalize(b, 0.7f);
        }

        /// <summary>v0.67 晶語族村落：像敲結晶的清脆琶音＋很低的心跳，空曠、溫柔（利地亞調）。</summary>
        static float[] MusicVillage()
        {
            float beat = 60f / 66f;
            int bars = 6;
            var b = Buf(bars * 4 * beat);
            int[][] chords = { new[] { 0, 7, 14, 18 }, new[] { 2, 9, 14, 21 }, new[] { -3, 4, 12, 19 }, new[] { 0, 7, 11, 18 }, new[] { -5, 2, 11, 14 }, new[] { 2, 6, 14, 21 } };
            int[] scale = { 12, 14, 16, 18, 19, 21, 23, 24, 26 };
            var r = new System.Random(67);
            for (int bar = 0; bar < bars; bar++)
            {
                float t0 = bar * 4 * beat;
                foreach (var n in chords[bar]) Tone(b, t0, 4.3f * beat, Note(n - 12), Note(n - 12), 0, 0.055f, 0.9f);
                Tone(b, t0, 0.35f, 62f, 44f, 0, 0.3f, 0.01f);          // 咚
                Tone(b, t0 + 0.42f, 0.3f, 58f, 42f, 0, 0.18f, 0.01f);  // 咚
                for (int s = 0; s < 8; s++)
                {
                    if (r.NextDouble() < 0.42) continue;
                    int n = r.NextDouble() < 0.5 ? chords[bar][r.Next(4)] + 12 : scale[r.Next(scale.Length)];
                    float t = t0 + s * beat / 2;
                    Tone(b, t, 1.3f, Note(n), Note(n), 0, 0.085f, 0.002f);
                    Tone(b, t, 0.5f, Note(n + 12) * 1.003f, Note(n + 12) * 1.003f, 0, 0.03f, 0.002f); // 泛音
                    Tone(b, t + beat * 0.75f, 1.1f, Note(n), Note(n), 0, 0.03f, 0.002f);                // 回音
                }
            }
            Edge(b, 0.5f);
            return Normalize(b, 0.7f);
        }

        static void Edge(float[] b, float sec)
        {
            int n = Mathf.Min((int)(sec * SR), b.Length / 2);
            for (int i = 0; i < n; i++) { float k = i / (float)n; b[i] *= k; b[b.Length - 1 - i] *= k; }
        }

        static float[] Normalize(float[] b, float peak)
        {
            float m = 0.0001f;
            foreach (var v in b) m = Mathf.Max(m, Mathf.Abs(v));
            float k = peak / m;
            for (int i = 0; i < b.Length; i++) b[i] *= k;
            return b;
        }
    }

    /// <summary>v0.39 手感：打擊停頓（hit stop）、碎片噴發。</summary>
    public static class Juice
    {
        static float stopUntil;

        /// <summary>畫面停頓一下下（打中、擊倒時更有力）。</summary>
        public static void HitStop(float sec)
        {
            if (Time.timeScale < 0.99f && !Stopping) return; // 暫停中（timeScale 0）就不動
            stopUntil = Time.unscaledTime + sec;
            Time.timeScale = 0.05f;
            HitStopRunner.Ensure();
        }

        public static bool Stopping { get { return Time.unscaledTime < stopUntil; } }

        static readonly Dictionary<int, Material> mats = new Dictionary<int, Material>();

        /// <summary>碎片：n 個小方塊從 pos 噴出、受重力掉落、縮小消失。</summary>
        public static void Debris(Transform parent, Vector3 pos, Color c, int n = 6, float size = 0.12f, float speed = 3f)
        {
            int key = ((int)(c.r * 15) << 8) | ((int)(c.g * 15) << 4) | (int)(c.b * 15);
            Material m;
            if (!mats.TryGetValue(key, out m)) { m = Art.Solid(c, 0.1f); mats[key] = m; }
            for (int i = 0; i < n; i++)
            {
                float sz = size * UnityEngine.Random.Range(0.6f, 1.3f);
                var go = Art.Box(parent, pos, new Vector3(sz, sz, sz), m, "debris");
                var col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.Destroy(col);
                var d = go.AddComponent<DebrisBit>();
                float a = UnityEngine.Random.Range(0.2f, Mathf.PI - 0.2f);
                d.vel = new Vector3(Mathf.Cos(a), Mathf.Sin(a), UnityEngine.Random.Range(-0.5f, 0.5f)) * speed * UnityEngine.Random.Range(0.5f, 1.2f);
                d.size = sz;
            }
        }
    }

    public class HitStopRunner : MonoBehaviour
    {
        static HitStopRunner inst;
        public static void Ensure()
        {
            if (inst != null) return;
            var go = new GameObject("HitStop");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<HitStopRunner>();
        }
        void Update()
        {
            if (!Juice.Stopping && Mathf.Approximately(Time.timeScale, 0.05f)) Time.timeScale = 1f;
        }
    }

    public class DebrisBit : MonoBehaviour
    {
        public Vector3 vel;
        public float size;
        float t;
        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            vel.y -= 12f * dt;
            transform.position += vel * dt;
            transform.localScale = Vector3.one * size * Mathf.Clamp01(1f - t / 0.55f);
            if (t > 0.55f) Destroy(gameObject);
        }
    }
}
