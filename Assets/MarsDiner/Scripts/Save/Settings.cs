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
        public static bool VSync = true, Bloom = true, Shake = true, Tutorials = true, AutoCook = false; // v0.81 AutoCook：廚房自動起鍋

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
            AutoCook = PlayerPrefs.GetInt("md_autocook", 0) == 1;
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
            VSync = true; Bloom = true; Shake = true; Tutorials = true; AutoCook = false;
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
            PlayerPrefs.SetInt("md_autocook", AutoCook ? 1 : 0);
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
        static void Unscale(Transform t) { Ui.Fit(t, true); }

        void Build()
        {
            foreach (Transform c in transform) Destroy(c.gameObject);
            refreshers.Clear();
            // v0.81：兩欄，寬螢幕和矮視窗都放得下
            var v = Ui.CenterPanel(transform, 1120);
            v.spacing = 8;
            mainPanel = v.transform;
            Ui.Header(v.transform, "設定", 30);
            var cols = Ui.Row(v.transform, 26, true);
            cols.childAlignment = TextAnchor.UpperLeft;
            var a = Column(cols.transform, "畫面與聲音");
            var b = Column(cols.transform, "遊玩");
            Row(a, "顯示模式", () => Settings.DisplayNames[Settings.Display], d => { Settings.Display = Wrap(Settings.Display + d, Settings.DisplayNames.Length); Settings.Apply(true); });
            Row(a, "解析度", () => { var r = Settings.Resolutions()[Mathf.Clamp(Settings.Resolution, 0, Settings.Resolutions().Count - 1)]; return r.x + " × " + r.y; },
                d => { Settings.Resolution = Wrap(Settings.Resolution + d, Settings.Resolutions().Count); Settings.Apply(true); });
            Row(a, "垂直同步", () => Settings.VSync ? "開" : "關", d => { Settings.VSync = !Settings.VSync; Settings.Apply(false); });
            Row(a, "更新率上限", () => Settings.FpsOptions[Settings.Fps] < 0 ? "不限制" : Settings.FpsOptions[Settings.Fps] + " FPS",
                d => { Settings.Fps = Wrap(Settings.Fps + d, Settings.FpsOptions.Length); Settings.Apply(false); });
            Row(a, "主音量", () => (Settings.Volume * 10) + "%", d => { Settings.Volume = Mathf.Clamp(Settings.Volume + d, 0, 10); Settings.Apply(false); });
            Row(a, "音效", () => (Settings.SfxVolume * 10) + "%", d => { Settings.SfxVolume = Mathf.Clamp(Settings.SfxVolume + d, 0, 10); Settings.Apply(false); Sfx.Play("click"); });
            Row(a, "音樂", () => (Settings.MusicVolume * 10) + "%", d => { Settings.MusicVolume = Mathf.Clamp(Settings.MusicVolume + d, 0, 10); Settings.Apply(false); });
            Row(b, "介面大小", () => Mathf.RoundToInt(Settings.UiScale * 100) + "%", d => { Settings.UiScaleIdx = Mathf.Clamp(Settings.UiScaleIdx + d, 0, Settings.UiScales.Length - 1); Settings.Apply(false); });
            Row(b, "對話速度", () => Settings.TextSpeedNames[Settings.TextSpeed], d => { Settings.TextSpeed = Wrap(Settings.TextSpeed + d, Settings.TextSpeedNames.Length); });
            Row(b, "新手教學", () => Settings.Tutorials ? "顯示" : "隱藏", d => { Settings.Tutorials = !Settings.Tutorials; });
            Row(b, "自動起鍋", () => Settings.AutoCook ? "開" : "關", d => { Settings.AutoCook = !Settings.AutoCook; });
            Row(b, "光暈特效", () => Settings.Bloom ? "開" : "關", d => { Settings.Bloom = !Settings.Bloom; Settings.Apply(false); });
            Row(b, "畫面震動", () => Settings.Shake ? "開" : "關", d => { Settings.Shake = !Settings.Shake; });
            Ui.Label(b, "<color=#8a93a8>自動起鍋：煮好會自己端，不會焦，但是沒有「完美」加成。</color>", 16);
            if (Application.isEditor)
                Ui.Label(v.transform, "<color=#8a93a8>（在 Unity 編輯器裡解析度與顯示模式不會改變，打包後才生效）</color>", 16);
            var btns = Ui.Row(v.transform, 10, true);
            Ui.Size(Ui.Button(btns.transform, "按鍵與手把", OpenHelp, 22), -1, 46);
            Ui.Size(Ui.Button(btns.transform, "恢復預設", () => { Settings.ResetDefaults(); Settings.Apply(false); Settings.Save(); RefreshAll(); }, 22), -1, 46);
            Ui.Size(Ui.Button(btns.transform, "完成", Close, 22), -1, 46);
            RefreshAll();
        }

        static Transform Column(Transform row, string title)
        {
            var rt = Ui.Rect(row, "col");
            var l = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            l.spacing = 5;
            l.childControlWidth = l.childControlHeight = l.childForceExpandWidth = true;
            l.childForceExpandHeight = false;
            Ui.Size(rt, 520);
            Ui.Label(rt, Ui.Y(title), 20, null, false, TextAnchor.MiddleLeft);
            return rt;
        }

        Keys.Bind waiting;       // 正在等玩家按新的鍵
        Button waitingBtn;
        Text helpTip;
        readonly List<Action> keyRefresh = new List<Action>();

        /// <summary>按鍵與手把（v0.81）：點一下動作、再按新的鍵就改好了。</summary>
        void OpenHelp()
        {
            if (helpPanel != null) return;
            keyRefresh.Clear();
            waiting = null;
            var shade = Ui.Image(transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.95f)); // 幾乎不透明，後面的設定選單不會透出來
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            helpPanel = shade.gameObject;
            var v = Ui.CenterPanel(shade.transform, 1160);
            v.spacing = 6;
            Unscale(v.transform);
            Ui.Header(v.transform, "按鍵與手把", 28);
            helpTip = Ui.Label(v.transform, "", 18, null, false, TextAnchor.MiddleCenter);
            Ui.Size(helpTip, -1, 26);
            var cols = Ui.Row(v.transform, 20, true);
            cols.childAlignment = TextAnchor.UpperLeft;
            var side = new[] { Column(cols.transform, "動作　　　　　　　　　　　鍵盤　　　　　手把"), Column(cols.transform, "動作　　　　　　　　　　　鍵盤　　　　　手把") };
            int half = (Keys.All.Length + 1) / 2;
            for (int i = 0; i < Keys.All.Length; i++) KeyRow(side[i < half ? 0 : 1], Keys.All[i]);
            Ui.Label(side[1], "<color=#8ff4ff>滑鼠左鍵（RT）</color>　雷射、點客人、使用工具\n<color=#8ff4ff>滑鼠右鍵（LT）</color>　插火把\n<color=#8ff4ff>1～9</color>　選工具、選對話、餐館先煮菜（手把 RB 換工具）", 16);
            Ui.Label(v.transform, "<color=#8a93a8>手把：左搖桿走路、右搖桿瞄準；選單裡用十字鍵選按鈕、A 確定、B 返回、Start 暫停。方向鍵固定可以走路。</color>", 16, null, true, TextAnchor.MiddleCenter);
            var btns = Ui.Row(v.transform, 10, true);
            Ui.Size(Ui.Button(btns.transform, "按鍵恢復預設", () => { waiting = null; Keys.ResetAll(); RefreshKeys(); }, 22), -1, 44);
            Ui.Size(Ui.Button(btns.transform, "返回", CloseHelp, 22), -1, 44);
            RefreshKeys();
        }

        void KeyRow(Transform parent, Keys.Bind b)
        {
            var row = Ui.Row(parent, 8);
            Ui.Size(Ui.Label(row.transform, b.Label, 19, null, false, TextAnchor.MiddleLeft), 250, 34);
            Button btn = null;
            btn = Ui.Button(row.transform, "", () => { waiting = b; waitingBtn = btn; RefreshKeys(); }, 19);
            Ui.Size(btn, 120, 34);
            Ui.Size(Ui.Label(row.transform, "<color=#8ff4ff>" + b.PadLabel + "</color>", 16, null, false, TextAnchor.MiddleLeft), 130, 34);
            keyRefresh.Add(() => { var tx = Ui.ButtonText(btn); tx.text = waiting == b ? "按新的鍵…" : Keys.KeyName(b.Now); tx.color = waiting == b ? Ui.Yellow : b.Now != b.Def ? Ui.Cyan : Color.white; });
        }

        void RefreshKeys()
        {
            foreach (var r in keyRefresh) r();
            if (helpTip != null) helpTip.text = waiting != null ? "按下「" + waiting.Label + "」要用的新按鍵　（" + "ESC 取消）" : "點鍵盤那一格就可以改鍵；跟別的動作重複時會互換";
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
            Ui.Size(l, 150, 38);
            Ui.Size(Ui.Button(row.transform, "＜", () => { change(-1); Settings.Save(); RefreshAll(); }), 60, 38);
            var val = Ui.Label(row.transform, "", 24, Ui.Yellow, false, TextAnchor.MiddleCenter);
            Ui.Size(val, 210, 38);
            Ui.Size(Ui.Button(row.transform, "＞", () => { change(1); Settings.Save(); RefreshAll(); }), 60, 38);
            refreshers.Add(() => val.text = value());
        }

        void RefreshAll()
        {
            foreach (var r in refreshers) r();
            if (mainPanel != null) Unscale(mainPanel);
            if (helpPanel == null) return;
            foreach (Transform c in helpPanel.transform) Unscale(c);
        }

        void Update()
        {
            if (waiting != null)
            {
                if (Keys.EscPressed) { waiting = null; Menus.ClosedFrame = Time.frameCount; RefreshKeys(); return; }
                var k = Keys.AnyPressed();
                if (k == UnityEngine.InputSystem.Key.None) return;
                if (Keys.Fixed(k)) { helpTip.text = Ui.Y("這個鍵有固定用途，換一個"); return; }
                Keys.Set(waiting, k);
                waiting = null;
                Sfx.Play("ding", 0.6f);
                RefreshKeys();
                return;
            }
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
