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

        public static readonly float[] UiScales = { 0.9f, 1f, 1.1f, 1.2f };

        public static int Display, Resolution, Fps = 1, TextSpeed = 1, Volume = 8, UiScaleIdx = 1, SfxVolume = 8, MusicVolume = 6;
        public static bool VSync = true, Bloom = true, Shake = true, Tutorials = true;

        /// <summary>介面大小倍率（v0.30）。</summary>
        public static float UiScale { get { return UiScales[Mathf.Clamp(UiScaleIdx, 0, UiScales.Length - 1)]; } }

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
            SfxVolume = Mathf.Clamp(PlayerPrefs.GetInt("md_sfx", 8), 0, 10);
            MusicVolume = Mathf.Clamp(PlayerPrefs.GetInt("md_music", 6), 0, 10);
            VSync = PlayerPrefs.GetInt("md_vsync", 1) == 1;
            Bloom = PlayerPrefs.GetInt("md_bloom", 1) == 1;
            Shake = PlayerPrefs.GetInt("md_shake", 1) == 1;
            Tutorials = PlayerPrefs.GetInt("md_tutorials", 1) == 1;
            UiScaleIdx = PlayerPrefs.GetInt("md_uiscale", 1);
            Clamp();
        }

        static void Clamp()
        {
            Display = Mathf.Clamp(Display, 0, DisplayModes.Length - 1);
            Resolution = Mathf.Clamp(Resolution, 0, Resolutions().Count - 1);
            Fps = Mathf.Clamp(Fps, 0, FpsOptions.Length - 1);
            TextSpeed = Mathf.Clamp(TextSpeed, 0, TextSpeeds.Length - 1);
            Volume = Mathf.Clamp(Volume, 0, 10);
            UiScaleIdx = Mathf.Clamp(UiScaleIdx, 0, UiScales.Length - 1);
        }

        /// <summary>全部恢復預設值（不動解析度）。</summary>
        public static void ResetDefaults()
        {
            Display = 0; Fps = 1; TextSpeed = 1; Volume = 8; UiScaleIdx = 1; SfxVolume = 8; MusicVolume = 6;
            VSync = true; Bloom = true; Shake = true; Tutorials = true;
        }

        public static void Save()
        {
            Clamp();
            PlayerPrefs.SetInt("md_display", Display);
            PlayerPrefs.SetInt("md_res", Resolution);
            PlayerPrefs.SetInt("md_fps", Fps);
            PlayerPrefs.SetInt("md_textspeed", TextSpeed);
            PlayerPrefs.SetInt("md_volume", Volume);
            PlayerPrefs.SetInt("md_sfx", SfxVolume);
            PlayerPrefs.SetInt("md_music", MusicVolume);
            PlayerPrefs.SetInt("md_vsync", VSync ? 1 : 0);
            PlayerPrefs.SetInt("md_bloom", Bloom ? 1 : 0);
            PlayerPrefs.SetInt("md_shake", Shake ? 1 : 0);
            PlayerPrefs.SetInt("md_tutorials", Tutorials ? 1 : 0);
            PlayerPrefs.SetInt("md_uiscale", UiScaleIdx);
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
            Ui.ApplyUiScale();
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

        GameObject helpPanel;
        Transform mainPanel;

        /// <summary>設定面板本身不跟著「介面大小」縮放，避免放大後超出畫面。</summary>
        static void Unscale(Transform t) { float k = 1f / Settings.UiScale; t.localScale = new Vector3(k, k, 1); }

        void Build()
        {
            foreach (Transform c in transform) Destroy(c.gameObject);
            refreshers.Clear();
            var v = Ui.CenterPanel(transform, 760);
            v.spacing = 5;
            mainPanel = v.transform;
            Ui.Header(v.transform, "設定", 32);
            Row(v.transform, "顯示模式", () => Settings.DisplayNames[Settings.Display], d => { Settings.Display = Wrap(Settings.Display + d, Settings.DisplayNames.Length); Settings.Apply(true); });
            Row(v.transform, "解析度", () => { var r = Settings.Resolutions()[Mathf.Clamp(Settings.Resolution, 0, Settings.Resolutions().Count - 1)]; return r.x + " × " + r.y; },
                d => { Settings.Resolution = Wrap(Settings.Resolution + d, Settings.Resolutions().Count); Settings.Apply(true); });
            Row(v.transform, "垂直同步", () => Settings.VSync ? "開" : "關", d => { Settings.VSync = !Settings.VSync; Settings.Apply(false); });
            Row(v.transform, "畫面更新率上限", () => Settings.FpsOptions[Settings.Fps] < 0 ? "不限制" : Settings.FpsOptions[Settings.Fps] + " FPS",
                d => { Settings.Fps = Wrap(Settings.Fps + d, Settings.FpsOptions.Length); Settings.Apply(false); });
            Row(v.transform, "光暈特效", () => Settings.Bloom ? "開" : "關", d => { Settings.Bloom = !Settings.Bloom; Settings.Apply(false); });
            Row(v.transform, "畫面震動", () => Settings.Shake ? "開" : "關", d => { Settings.Shake = !Settings.Shake; });
            Row(v.transform, "介面大小", () => Mathf.RoundToInt(Settings.UiScale * 100) + "%", d => { Settings.UiScaleIdx = Mathf.Clamp(Settings.UiScaleIdx + d, 0, Settings.UiScales.Length - 1); Settings.Apply(false); });
            Row(v.transform, "新手教學提示", () => Settings.Tutorials ? "顯示" : "隱藏", d => { Settings.Tutorials = !Settings.Tutorials; });
            Row(v.transform, "對話文字速度", () => Settings.TextSpeedNames[Settings.TextSpeed], d => { Settings.TextSpeed = Wrap(Settings.TextSpeed + d, Settings.TextSpeedNames.Length); });
            Row(v.transform, "主音量", () => (Settings.Volume * 10) + "%", d => { Settings.Volume = Mathf.Clamp(Settings.Volume + d, 0, 10); Settings.Apply(false); });
            Row(v.transform, "音效", () => (Settings.SfxVolume * 10) + "%", d => { Settings.SfxVolume = Mathf.Clamp(Settings.SfxVolume + d, 0, 10); Settings.Apply(false); Sfx.Play("click"); });
            Row(v.transform, "音樂", () => (Settings.MusicVolume * 10) + "%", d => { Settings.MusicVolume = Mathf.Clamp(Settings.MusicVolume + d, 0, 10); Settings.Apply(false); });
            if (Application.isEditor)
                Ui.Label(v.transform, "<color=#8a93a8>（在 Unity 編輯器裡解析度與顯示模式不會改變，打包後才生效）</color>", 16);
            var btns = Ui.Row(v.transform, 10, true);
            Ui.Size(Ui.Button(btns.transform, "按鍵說明", OpenHelp, 22), -1, 46);
            Ui.Size(Ui.Button(btns.transform, "恢復預設", () => { Settings.ResetDefaults(); Settings.Apply(false); Settings.Save(); RefreshAll(); }, 22), -1, 46);
            Ui.Size(Ui.Button(btns.transform, "完成", Close, 22), -1, 46);
            RefreshAll();
        }

        static readonly string[][] HelpLines =
        {
            new[] { "早上・殖民地與溫室農場", "" },
            new[] { "WASD", "移動（出東門就是溫室農場）" },
            new[] { "1 ~ 7 / 點工具欄", "切換工具，會顯示它是什麼" },
            new[] { "空白鍵 / 滑鼠左鍵", "使用工具（翻土、澆水、播種、收成）" },
            new[] { "E", "互動、對話、進門；池塘或水箱補水" },
            new[] { "M / I", "地圖 / 背包" },
            new[] { "Tab", "收合任務欄" },
            new[] { "白天・地底探勘", "" },
            new[] { "滑鼠左鍵（按住）", "朝游標方向採集、攻擊甲殼蟲" },
            new[] { "A / D", "左右移動" },
            new[] { "W / 空白鍵", "跳躍；空中按住噴射" },
            new[] { "R", "使用返回信標，馬上回基地" },
            new[] { "滑鼠右鍵 / F", "插火把照亮洞穴；對火把再按一次收回" },
            new[] { "Q", "丟電擊網：活捉甲殼蟲，拿到極品★甲殼肉" },
            new[] { "晚上・餐館", "" },
            new[] { "滑鼠左鍵", "點等餐的客人：自動煮好送上" },
            new[] { "共通", "" },
            new[] { "ESC", "暫停選單 / 關閉視窗" },
        };

        void OpenHelp()
        {
            if (helpPanel != null) return;
            var shade = Ui.Image(transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.95f)); // 幾乎不透明，後面的設定選單不會透出來
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            helpPanel = shade.gameObject;
            var v = Ui.CenterPanel(shade.transform, 720);
            v.spacing = 2;
            Unscale(v.transform);
            Ui.Header(v.transform, "按鍵說明", 30);
            foreach (var line in HelpLines)
            {
                if (line[1] == "")
                {
                    Ui.Label(v.transform, "<color=#ffcc66>" + line[0] + "</color>", 20, null, false, TextAnchor.MiddleLeft);
                    continue;
                }
                var row = Ui.Row(v.transform, 10);
                var k = Ui.Label(row.transform, line[0], 19, GameState.Hex("#8ff4ff"), false, TextAnchor.MiddleLeft);
                Ui.Size(k, 230, 28);
                var d = Ui.Label(row.transform, line[1], 19, null, false, TextAnchor.MiddleLeft);
                Ui.Size(d, 440, 28);
            }
            Ui.Size(Ui.Button(v.transform, "返回", CloseHelp, 22), -1, 46);
        }

        void CloseHelp()
        {
            if (helpPanel != null) Destroy(helpPanel);
            helpPanel = null;
            Menus.ClosedFrame = Time.frameCount;
        }

        static int Wrap(int v, int n) { return ((v % n) + n) % n; }

        void Row(Transform parent, string name, Func<string> value, Action<int> change)
        {
            var row = Ui.Row(parent, 10);
            var l = Ui.Label(row.transform, name, 24, null, false, TextAnchor.MiddleLeft);
            Ui.Size(l, 250, 38);
            Ui.Size(Ui.Button(row.transform, "＜", () => { change(-1); Settings.Save(); RefreshAll(); }), 60, 38);
            var val = Ui.Label(row.transform, "", 24, Ui.Yellow, false, TextAnchor.MiddleCenter);
            Ui.Size(val, 280, 38);
            Ui.Size(Ui.Button(row.transform, "＞", () => { change(1); Settings.Save(); RefreshAll(); }), 60, 38);
            refreshers.Add(() => val.text = value());
        }

        void RefreshAll()
        {
            foreach (var r in refreshers) r();
            if (mainPanel != null) Unscale(mainPanel);
        }

        void Update()
        {
            if (!Keys.EscPressed || Time.frameCount == Menus.ClosedFrame) return;
            if (helpPanel != null) CloseHelp(); else Close();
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
