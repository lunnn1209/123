using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>玩家設定（存在 PlayerPrefs，跟存檔分開）。</summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class Settings
    {
        public static readonly string[] DisplayNames = { "無邊框全螢幕", "視窗", "獨佔全螢幕" };
        static readonly FullScreenMode[] DisplayModes = { FullScreenMode.FullScreenWindow, FullScreenMode.Windowed, FullScreenMode.ExclusiveFullScreen };
        public static readonly int[] FpsOptions = { 30, 60, 120, 144, -1 };
        public static readonly string[] TextSpeedNames = { "慢", "普通", "快", "立即顯示" };
        public static readonly float[] TextSpeeds = { 25f, 45f, 90f, 100000f }; // 每秒字數

        public static int Display, Resolution, Fps, TextSpeed, Volume;
        public static bool VSync, Bloom;

        public static List<Vector2Int> Resolutions()
        {
            var list = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Where(v => v.x >= 960).Distinct().ToList();
            if (list.Count == 0) list.Add(new Vector2Int(1280, 720));
            return list;
        }

        public static float CharsPerSecond { get { return TextSpeeds[Mathf.Clamp(TextSpeed, 0, TextSpeeds.Length - 1)]; } }

        public static void Load()
        {
            Display = PlayerPrefs.GetInt("md_display", 0);
            var res = Resolutions();
            int def = res.FindIndex(v => v.x == Screen.currentResolution.width && v.y == Screen.currentResolution.height);
            Resolution = PlayerPrefs.GetInt("md_res", def < 0 ? res.Count - 1 : def);
            Fps = PlayerPrefs.GetInt("md_fps", 1);
            TextSpeed = PlayerPrefs.GetInt("md_textspeed", 1);
            Volume = PlayerPrefs.GetInt("md_volume", 8);
            VSync = PlayerPrefs.GetInt("md_vsync", 1) == 1;
            Bloom = PlayerPrefs.GetInt("md_bloom", 1) == 1;
            Clamp();
        }

        static void Clamp()
        {
            Display = Mathf.Clamp(Display, 0, DisplayModes.Length - 1);
            Resolution = Mathf.Clamp(Resolution, 0, Resolutions().Count - 1);
            Fps = Mathf.Clamp(Fps, 0, FpsOptions.Length - 1);
            TextSpeed = Mathf.Clamp(TextSpeed, 0, TextSpeeds.Length - 1);
            Volume = Mathf.Clamp(Volume, 0, 10);
        }

        public static void Save()
        {
            Clamp();
            PlayerPrefs.SetInt("md_display", Display);
            PlayerPrefs.SetInt("md_res", Resolution);
            PlayerPrefs.SetInt("md_fps", Fps);
            PlayerPrefs.SetInt("md_textspeed", TextSpeed);
            PlayerPrefs.SetInt("md_volume", Volume);
            PlayerPrefs.SetInt("md_vsync", VSync ? 1 : 0);
            PlayerPrefs.SetInt("md_bloom", Bloom ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>套用到 Unity。displayChanged = false 時不動解析度（避免每次開啟都閃一下）。</summary>
        public static void Apply(bool displayChanged)
        {
            Clamp();
            if (displayChanged && !Application.isEditor)
            {
                var r = Resolutions()[Resolution];
                Screen.SetResolution(r.x, r.y, DisplayModes[Display]);
            }
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = FpsOptions[Fps];
            AudioListener.volume = Volume / 10f;
            if (GameManager.I != null) GameManager.I.SetBloom(Bloom);
        }
    }

    /// <summary>設定面板（主選單與暫停選單共用）。每一列是「＜ 值 ＞」。</summary>
    public class SettingsPanel : MonoBehaviour
    {
        Action onClose;
        readonly List<Action> refreshers = new List<Action>();

        public static SettingsPanel Open(Transform canvas, Action onClose)
        {
            var shade = Ui.Image(canvas, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.75f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var p = shade.gameObject.AddComponent<SettingsPanel>();
            p.onClose = onClose;
            p.Build();
            return p;
        }

        void Build()
        {
            var v = Ui.CenterPanel(transform, 760);
            Ui.Header(v.transform, "設定");
            Row(v.transform, "顯示模式", () => Settings.DisplayNames[Settings.Display], d => { Settings.Display = Wrap(Settings.Display + d, Settings.DisplayNames.Length); Settings.Apply(true); });
            Row(v.transform, "解析度", () => { var r = Settings.Resolutions()[Mathf.Clamp(Settings.Resolution, 0, Settings.Resolutions().Count - 1)]; return r.x + " × " + r.y; },
                d => { Settings.Resolution = Wrap(Settings.Resolution + d, Settings.Resolutions().Count); Settings.Apply(true); });
            Row(v.transform, "垂直同步", () => Settings.VSync ? "開" : "關", d => { Settings.VSync = !Settings.VSync; Settings.Apply(false); });
            Row(v.transform, "畫面更新率上限", () => Settings.FpsOptions[Settings.Fps] < 0 ? "不限制" : Settings.FpsOptions[Settings.Fps] + " FPS",
                d => { Settings.Fps = Wrap(Settings.Fps + d, Settings.FpsOptions.Length); Settings.Apply(false); });
            Row(v.transform, "光暈特效", () => Settings.Bloom ? "開" : "關", d => { Settings.Bloom = !Settings.Bloom; Settings.Apply(false); });
            Row(v.transform, "對話文字速度", () => Settings.TextSpeedNames[Settings.TextSpeed], d => { Settings.TextSpeed = Wrap(Settings.TextSpeed + d, Settings.TextSpeedNames.Length); });
            Row(v.transform, "主音量", () => (Settings.Volume * 10) + "%", d => { Settings.Volume = Mathf.Clamp(Settings.Volume + d, 0, 10); Settings.Apply(false); });
            if (Application.isEditor)
                Ui.Label(v.transform, "<color=#8a93a8>（在 Unity 編輯器裡解析度與顯示模式不會改變，打包後才生效）</color>", 18);
            Ui.Button(v.transform, "完成", Close);
            RefreshAll();
        }

        static int Wrap(int v, int n) { return ((v % n) + n) % n; }

        void Row(Transform parent, string name, Func<string> value, Action<int> change)
        {
            var row = Ui.Row(parent, 10);
            var l = Ui.Label(row.transform, name, 24, null, false, TextAnchor.MiddleLeft);
            Ui.Size(l, 250, 48);
            Ui.Size(Ui.Button(row.transform, "＜", () => { change(-1); Settings.Save(); RefreshAll(); }), 60, 48);
            var val = Ui.Label(row.transform, "", 24, Ui.Yellow, false, TextAnchor.MiddleCenter);
            Ui.Size(val, 280, 48);
            Ui.Size(Ui.Button(row.transform, "＞", () => { change(1); Settings.Save(); RefreshAll(); }), 60, 48);
            refreshers.Add(() => val.text = value());
        }

        void RefreshAll() { foreach (var r in refreshers) r(); }

        void Update()
        {
            if (Keys.EscPressed) Close();
        }

        void Close()
        {
            Menus.ClosedFrame = Time.frameCount;
            Settings.Save();
            Destroy(gameObject);
            if (onClose != null) onClose();
        }
    }
}
