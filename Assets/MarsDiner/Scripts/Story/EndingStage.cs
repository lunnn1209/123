using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.71 結局的大圖過場：畫在對話框後面。台詞帶 Shot（「圖片|效果,效果」）就換一張。
    /// 圖片在 Resources/Art/end_*.png（640×360，暫代圖，Gemini 之後可以重畫：同檔名蓋過去就好）。
    /// 效果：rain 下雨、shine 光點、stars 星星、glow 燈光、lamps 村子的燈、wake／sleep／pulse 心跳、feast 影子變成光、
    /// confetti 彩紙、beat 咚一聲、name 搖籃上的名字慢慢浮現。
    /// </summary>
    public class EndingStage : MonoBehaviour
    {
        static EndingStage inst;
        public static bool Active { get { return inst != null; } }

        RectTransform root, fxRoot;
        Image now, before;
        CanvasGroup fade;
        float shotT, t, rainSnd;
        string image = "", fx = "";
        readonly List<RectTransform> bits = new List<RectTransform>();
        readonly List<Image> bitImg = new List<Image>();
        readonly List<Vector4> bitV = new List<Vector4>(); // 速度 x、y、相位、大小
        readonly List<Image> glows = new List<Image>();
        readonly List<Vector3> glowV = new List<Vector3>();  // 相位、速度、強度
        Image heart, flash;
        Text nameLabel;
        float beatT = 99f;

        public static void Show(string shot)
        {
            if (string.IsNullOrEmpty(shot)) return;
            if (inst == null)
            {
                var go = new GameObject("EndingStage");
                inst = go.AddComponent<EndingStage>();
                inst.Build();
            }
            inst.Shot(shot);
        }

        public static void Close() { if (inst != null) { Destroy(inst.gameObject); inst = null; } }

        void OnDestroy() { if (inst == this) inst = null; }

        void Build()
        {
            var cv = Ui.MakeCanvas(transform, 38); // 對話框是 40
            var bg = Ui.Image(cv.transform, "ui_white", Color.black);
            Ui.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            fade = cv.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0;
            root = Ui.Rect(cv.transform, "stage");
            Ui.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1280, 720));
            before = Pic();
            now = Pic();
            fxRoot = Ui.Rect(root, "fx");
            Ui.Place(fxRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1280, 720));
            flash = Ui.Image(cv.transform, "ui_white", new Color(1, 0.8f, 0.95f, 0));
            Ui.Stretch(flash.rectTransform);
            flash.raycastTarget = false;
        }

        Image Pic()
        {
            var i = Ui.Image(root, "ui_white", new Color(1, 1, 1, 0), false);
            i.raycastTarget = false;
            i.preserveAspect = false;
            Ui.Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1280, 720));
            return i;
        }

        bool Fx(string id) { return ("," + fx + ",").Contains("," + id + ","); }

        void Shot(string shot)
        {
            int b = shot.IndexOf('|');
            string img = b < 0 ? shot : shot.Substring(0, b);
            fx = b < 0 ? "" : shot.Substring(b + 1);
            if (img != image)
            {
                before.sprite = now.sprite;
                before.color = image == "" ? new Color(1, 1, 1, 0) : Color.white;
                now.sprite = Art.IconSprite(img);
                now.color = new Color(1, 1, 1, 0);
                shotT = 0;
                image = img;
                BuildFx();
            }
            else if (Fx("feast") || Fx("name")) BuildFx();
            if (Fx("beat")) { beatT = 0; Sfx.Play("heartbeat", 1f); }
        }

        // ---------------------------------------------------------------- 效果

        Image Bit(Color c, Vector2 pos, Vector2 size, Vector4 v)
        {
            var i = Ui.Image(fxRoot, "ui_white", c, false);
            i.raycastTarget = false;
            i.preserveAspect = false; // 不然細長的雨絲會縮成一個小點
            Ui.Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            bits.Add(i.rectTransform);
            bitImg.Add(i);
            bitV.Add(v);
            return i;
        }

        /// <summary>光暈：座標用圖片上的像素（左上角是 0,0，640×360）。</summary>
        Image Glow(float x, float y, float size, Color c, float phase, float speed, float power)
        {
            var i = Ui.Image(fxRoot, "ui_white", c, false);
            i.sprite = WorldArt.Get("Objects/vil_glow");
            i.raycastTarget = false;
            i.preserveAspect = false;
            Ui.Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x * 2 - 640, 360 - y * 2), new Vector2(size * 2, size * 2));
            glows.Add(i);
            glowV.Add(new Vector3(phase, speed, power));
            return i;
        }

        static float R(float a, float b) { return Random.Range(a, b); }

        void BuildFx()
        {
            foreach (var b in bits) Destroy(b.gameObject);
            foreach (var g in glows) Destroy(g.gameObject);
            bits.Clear(); bitImg.Clear(); bitV.Clear(); glows.Clear(); glowV.Clear();
            heart = null;
            if (nameLabel != null) { Destroy(nameLabel.gameObject); nameLabel = null; }
            if (Fx("rain")) for (int i = 0; i < 130; i++) Bit(new Color(0.78f, 0.9f, 1f, R(0.3f, 0.7f)), new Vector2(R(-680, 680), R(-380, 380)), new Vector2(3, R(18, 34)), new Vector4(-90f, -R(760, 1050), 0, 0));
            if (Fx("shine")) for (int i = 0; i < 34; i++) Bit(new Color(1f, 0.95f, 0.75f, 0.6f), new Vector2(R(-640, 640), R(-300, 300)), Vector2.one * 4, new Vector4(R(-6, 6), R(6, 20), R(0, 6.28f), 1));
            if (Fx("stars")) for (int i = 0; i < 40; i++) Bit(Color.white, new Vector2(R(-640, 640), R(60, 350)), Vector2.one * R(2, 5), new Vector4(0, 0, R(0, 6.28f), 1));
            if (Fx("confetti")) for (int i = 0; i < 70; i++) Bit(Color.HSVToRGB(R(0f, 1f), 0.55f, 1f), new Vector2(R(-640, 640), R(-360, 380)), new Vector2(7, 5), new Vector4(R(-30, 30), -R(50, 120), R(0, 6.28f), 0));
            if (Fx("glow")) foreach (var x in new[] { 110f, 320f, 530f }) Glow(x, 44, 150, new Color(1f, 0.78f, 0.45f), x, 1.2f, 0.32f);
            if (Fx("lamps")) for (int i = 0; i < 6; i++) Glow(70 + i * 100, 126 + (i % 2) * 34, 92, new Color(1f, 0.8f, 0.42f), i * 1.1f, 2.1f, 0.6f);
            if (Fx("wake") || Fx("sleep") || Fx("pulse")) heart = Glow(320, 82, 300, new Color(1f, 0.55f, 0.88f), 0, 0, 1f);
            if (Fx("feast")) for (int i = 0; i < 26; i++) Bit(new Color(1f, 0.85f, 0.97f, 0.9f), new Vector2(R(-560, 560), R(-330, -80)), Vector2.one * R(5, 11), new Vector4(R(-10, 10), R(24, 64), R(0, 6.28f), 1));
            if (Fx("name"))
            {
                nameLabel = Ui.Label(fxRoot, "主廚", 46, GameState.Hex("#ffe9a0"), false, TextAnchor.MiddleCenter);
                Ui.Place(nameLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 360 - 188 * 2), new Vector2(300, 70));
                nameLabel.color = new Color(1, 0.91f, 0.63f, 0);
                t = 0;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            shotT += dt;
            beatT += dt;
            fade.alpha = Mathf.MoveTowards(fade.alpha, 1f, dt * 1.6f);
            float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(shotT / 1.1f));
            now.color = new Color(1, 1, 1, k);
            if (shotT > 1.2f) before.color = new Color(1, 1, 1, 0);
            // 填滿整個畫面（多的切掉），再慢慢推近一點點
            var cr = ((RectTransform)root.parent).rect;
            root.localScale = Vector3.one * Mathf.Max(cr.width / 1280f, cr.height / 720f) * (1f + 0.035f * Mathf.Clamp01(shotT / 18f));

            bool confetti = Fx("confetti"), rain = Fx("rain"), feast = Fx("feast");
            for (int i = 0; i < bits.Count; i++)
            {
                var v = bitV[i];
                var p = bits[i].anchoredPosition;
                p += new Vector2(v.x, v.y) * dt;
                if (confetti) { p.x += Mathf.Sin(t * 2f + v.z) * 26f * dt; bits[i].localRotation = Quaternion.Euler(0, 0, t * 120f + v.z * 57f); }
                if (p.y < -380) p = new Vector2(R(-660, 740), 380);
                if (p.y > 390) p = new Vector2(R(-640, 640), feast ? -330 : -200);
                bits[i].anchoredPosition = p;
                if (v.w > 0) { var c = bitImg[i].color; c.a = (feast ? 0.5f : 0.35f) + 0.35f * Mathf.Sin(t * 1.8f + v.z); bitImg[i].color = c; }
            }
            for (int i = 0; i < glows.Count; i++)
            {
                var g = glowV[i];
                if (glows[i] == heart) continue;
                var c = glows[i].color;
                c.a = g.z * (0.8f + 0.2f * Mathf.Sin(t * g.y + g.x)) * k;
                glows[i].color = c;
            }
            if (heart != null)
            {
                // 醒來：越跳越亮；睡著：越跳越慢、越來越暗；開飯：穩穩地跳
                float beat = Fx("sleep") ? 1.6f + shotT * 0.22f : 1.6f, ph = Mathf.Repeat(shotT, beat) / beat;
                float power = Fx("wake") ? Mathf.Clamp01(0.35f + shotT * 0.05f) : Fx("sleep") ? Mathf.Clamp01(0.85f - shotT * 0.045f) : 0.75f;
                heart.color = new Color(1f, Fx("wake") ? 0.75f : 0.55f, 0.88f, power * (0.45f + 0.55f * Mathf.Exp(-ph * 4f)) * k);
                heart.rectTransform.localScale = Vector3.one * (1f + 0.10f * Mathf.Exp(-ph * 5f));
            }
            flash.color = new Color(1, 0.8f, 0.95f, 0.35f * Mathf.Exp(-beatT * 3f));
            if (nameLabel != null) nameLabel.color = new Color(1, 0.91f, 0.63f, Mathf.Clamp01((t - 0.6f) / 2.2f));
            if (rain) { rainSnd -= dt; if (rainSnd <= 0) { rainSnd = 1.3f; Sfx.Play("rain", 0.5f); } }
        }
    }
}
