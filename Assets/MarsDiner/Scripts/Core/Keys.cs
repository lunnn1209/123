using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MarsDiner
{
    /// <summary>
    /// 輸入包裝（v0.81 重寫）：鍵盤可以改鍵、支援手把。
    /// 遊戲裡的文字都寫預設鍵（例如 Ui.Key("E")），顯示時由 CjkText 換成玩家目前的按鍵或手把按鈕。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class Keys
    {
        public class Bind
        {
            public string Id, Label, Token, PadLabel;
            public Key Def, Now;
            public Key Alt = Key.None; // 固定的第二個鍵（方向鍵），不能改
        }

        static Bind B(string id, string label, string token, Key def, string pad, Key alt = Key.None)
        {
            return new Bind { Id = id, Label = label, Token = token, Def = def, Now = def, PadLabel = pad, Alt = alt };
        }

        /// <summary>可以改的按鍵，順序就是設定畫面的順序。Token＝文字裡寫的預設鍵名。</summary>
        public static readonly Bind[] All =
        {
            B("up", "往上走／跳躍", "W", Key.W, "左搖桿", Key.UpArrow), B("down", "往下走", "S", Key.S, "左搖桿", Key.DownArrow),
            B("left", "往左走", "A", Key.A, "左搖桿", Key.LeftArrow), B("right", "往右走", "D", Key.D, "左搖桿", Key.RightArrow),
            B("action", "使用工具／跳躍／起鍋", "空白鍵", Key.Space, "A"), B("use", "互動、對話、進門", "E", Key.E, "X"),
            B("dodge", "閃避（地底）", "Shift", Key.LeftShift, "B"), B("torch", "插火把（地底）", "F", Key.F, "LT"),
            B("net", "電擊網／請吃飯", "Q", Key.Q, "RB"), B("beacon", "返回信標（地底）", "R", Key.R, "右搖桿按下"),
            B("lift", "電梯（地底）", "T", Key.T, "LB＋RB"), B("photo", "拍照（地底）", "P", Key.P, "LB＋右搖桿按下"),
            B("map", "地圖", "M", Key.M, "LB＋A"), B("inv", "背包", "I", Key.I, "LB＋B"),
            B("book", "圖鑑", "G", Key.G, "LB＋X"), B("skills", "技能", "K", Key.K, "LB＋Y"),
            B("calendar", "行事曆", "C", Key.C, "LB＋左"), B("decor", "擺放家具", "H", Key.H, "LB＋右"),
            B("pickup", "收起家具", "X", Key.X, "左搖桿按下"), B("shop", "商店", "B", Key.B, "LB＋下"),
            B("tab", "任務欄", "Tab", Key.Tab, "Y"),
        };

        static readonly Dictionary<string, Bind> ById = All.ToDictionary(b => b.Id);
        static readonly Dictionary<string, Bind> ByToken = All.ToDictionary(b => b.Token);

        /// <summary>有改過鍵、或正在用手把：文字裡的按鍵要換掉。</summary>
        public static bool Custom { get { return Pad.Active || changed; } }
        static bool changed;

        public static string Name(string id)
        {
            if (id == "fire") return "左鍵";
            Bind b;
            return ById.TryGetValue(id, out b) ? b.Token : id;
        }

        public static void Load()
        {
            foreach (var b in All) b.Now = (Key)PlayerPrefs.GetInt("md_key_" + b.Id, (int)b.Def);
            changed = All.Any(b => b.Now != b.Def);
        }

        /// <summary>改鍵；新的鍵已經被別的動作用了就互換。</summary>
        public static void Set(Bind b, Key k)
        {
            var other = All.FirstOrDefault(o => o != b && o.Now == k);
            if (other != null) other.Now = b.Now;
            b.Now = k;
            Store();
        }

        public static void ResetAll()
        {
            foreach (var b in All) b.Now = b.Def;
            Store();
        }

        static void Store()
        {
            foreach (var b in All) PlayerPrefs.SetInt("md_key_" + b.Id, (int)b.Now);
            PlayerPrefs.Save();
            changed = All.Any(b => b.Now != b.Def);
            CjkText.RefreshAll();
        }

        /// <summary>這一幀剛按下的鍵（改鍵畫面用）。</summary>
        public static Key AnyPressed()
        {
            var kb = Keyboard.current;
            if (kb == null) return Key.None;
            foreach (var k in kb.allKeys) if (k != null && k.wasPressedThisFrame) return k.keyCode;
            return Key.None;
        }

        public static bool Fixed(Key k)
        {
            return k == Key.None || k == Key.Escape || k == Key.Enter || k == Key.NumpadEnter || k == Key.UpArrow || k == Key.DownArrow || k == Key.LeftArrow || k == Key.RightArrow ||
                   (k >= Key.Digit1 && k <= Key.Digit0);
        }

        public static string KeyName(Key k)
        {
            switch (k)
            {
                case Key.Space: return "空白鍵";
                case Key.LeftShift: return "Shift";
                case Key.RightShift: return "右 Shift";
                case Key.LeftCtrl: return "Ctrl";
                case Key.RightCtrl: return "右 Ctrl";
                case Key.LeftAlt: return "Alt";
                case Key.RightAlt: return "右 Alt";
                case Key.Backspace: return "退格鍵";
                case Key.CapsLock: return "Caps";
                default: return k.ToString();
            }
        }

        /// <summary>把文字裡寫的按鍵（"E"、"W/空白"、"左鍵/E"）換成現在實際要按的。</summary>
        public static string Show(string token)
        {
            if (!Custom) return token == "起鍋" ? "空白鍵" : token;
            var parts = new List<string>();
            foreach (var raw in token.Split('/'))
            {
                string p = One(raw);
                if (!parts.Contains(p)) parts.Add(p);
            }
            return string.Join("/", parts.ToArray());
        }

        static string One(string t)
        {
            if (t == "空白") t = "空白鍵";
            Bind b;
            if (ByToken.TryGetValue(t, out b)) return Pad.Active ? b.PadLabel : KeyName(b.Now);
            if (t == "起鍋") return Pad.Active ? "X" : KeyName(ById["action"].Now);
            if (t == "WASD") return Pad.Active ? "左搖桿" : KeyName(ById["up"].Now) + KeyName(ById["left"].Now) + KeyName(ById["down"].Now) + KeyName(ById["right"].Now);
            if (Pad.Active)
            {
                if (t == "左鍵" || t == "滑鼠左鍵") return "RT";
                if (t == "右鍵" || t == "滑鼠右鍵") return "LT";
                if (t == "ESC") return "B";
            }
            return t;
        }

        // ---------------------------------------------------------------- 讀按鍵
        static bool K(Key k)
        {
            var kb = Keyboard.current;
            return kb != null && k != Key.None && kb[k].isPressed;
        }

        static bool P(Key k)
        {
            var kb = Keyboard.current;
            return kb != null && k != Key.None && kb[k].wasPressedThisFrame;
        }

        static bool Held(string id) { var b = ById[id]; return K(b.Now) || K(b.Alt); }
        static bool Hit(string id) { var b = ById[id]; return P(b.Now) || P(b.Alt); }

        public static bool Left => Held("left") || Pad.Stick.x < -0.4f;
        public static bool Right => Held("right") || Pad.Stick.x > 0.4f;
        public static bool Up => Held("up") || Pad.Stick.y > 0.4f;
        public static bool Down => Held("down") || Pad.Stick.y < -0.4f;
        public static bool Jump => Held("up") || Held("action") || Pad.Held("A");
        public static bool Use => Held("use") || Pad.Held("X");
        public static bool ActionPressed => Hit("action") || Pad.Hit("A");
        /// <summary>餐館起鍋：手把用 X（A 是點客人）。</summary>
        public static bool LiftPressed => Hit("action") || Pad.Hit("X");
        public static bool UsePressed => Hit("use") || Pad.Hit("X");
        public static bool DodgePressed => Hit("dodge") || Pad.Hit("B");
        public static bool ShopPressed => Hit("shop") || Pad.Hit("L+down");
        public static bool TabPressed => Hit("tab") || Pad.Hit("Y");
        public static bool BeaconPressed => Hit("beacon") || Pad.Hit("R3");
        public static bool MapPressed => Hit("map") || Pad.Hit("L+A") || Pad.Hit("select");
        public static bool InvPressed => Hit("inv") || Pad.Hit("L+B");
        public static bool TorchKeyPressed => Hit("torch") || Pad.Hit("LT");
        public static bool NetKeyPressed => Hit("net") || Pad.Hit("RB");
        public static bool BookPressed => Hit("book") || Pad.Hit("L+X");
        public static bool CalendarPressed => Hit("calendar") || Pad.Hit("L+left");
        public static bool SkillsPressed => Hit("skills") || Pad.Hit("L+Y");
        public static bool PhotoPressed => Hit("photo") || Pad.Hit("L+R3");
        public static bool ElevatorPressed => Hit("lift") || Pad.Hit("L+RB");
        public static bool DecorPressed => Hit("decor") || Pad.Hit("L+right");
        public static bool PickUpPressed => Hit("pickup") || Pad.Hit("L3");
        public static bool ToolNextPressed => Pad.Hit("RB");

        /// <summary>關視窗：ESC、手把 B 或 Start。</summary>
        public static bool EscPressed => P(Key.Escape) || Pad.Hit("start") || (Pad.Hit("B") && !Pad.Moving);
        /// <summary>打開暫停選單：只有 ESC 和 Start（手把 B 不會）。</summary>
        public static bool PausePressed => P(Key.Escape) || Pad.Hit("start");
        public static bool ConfirmPressed => P(Key.Enter) || P(Key.NumpadEnter);

        static readonly Key[] Digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        public static int NumberPressed
        {
            get
            {
                for (int i = 0; i < Digits.Length; i++) if (P(Digits[i])) return i + 1;
                return 0;
            }
        }

        public static bool MouseHeld => (Mouse.current != null && Mouse.current.leftButton.isPressed) || Pad.Held("RT") || Pad.PointHeld;
        public static bool MouseDown => (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) || Pad.Hit("RT") || Pad.PointHit;
        public static bool RightMouseDown => Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        public static Vector2 MousePos => Pad.Active ? Pad.Cursor : Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
    }
}
