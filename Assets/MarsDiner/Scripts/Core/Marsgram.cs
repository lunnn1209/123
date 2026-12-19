using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// Marsgram（v0.47，P2）：火星的社群 App。
    /// 地底按 P 拍下附近的生物，第一次拍到某種生物會發文、得到追蹤數（越近、越稀有越多）。
    /// 第一次上菜的過場也會發文。追蹤數到 100／500／1500／4000 有獎勵（客人變多、聲望、資金）。
    /// 旗標：mg_f 追蹤數、ph_&lt;id&gt; 這種生物拍過的最好照片（1～3 星）、mg_r&lt;n&gt; 獎勵領過。
    /// </summary>
    public static class Marsgram
    {
        public static int Followers { get { return GameState.Flag("mg_f"); } }

        public static readonly int[] Milestones = { 100, 500, 1500, 4000 };
        public static readonly string[] MilestoneText =
        {
            "$200＋殖民地經驗 30",
            "晚上客人多 8%（永久）",
            "$1000＋聲望 +15",
            "晚上客人再多 8%＋$3000",
        };

        public static string JustMilestone;

        public static void AddFollowers(int n)
        {
            if (n <= 0) return;
            GameState.Flags["mg_f"] = Followers + n;
            for (int i = 0; i < Milestones.Length; i++)
            {
                if (Followers < Milestones[i] || GameState.Flag("mg_r" + i) > 0) continue;
                GameState.Flags["mg_r" + i] = 1;
                switch (i)
                {
                    case 0: GameState.Money += 200; Goals.AddXp(30); break;
                    case 1: GameState.Flags["guest_bonus"] = GameState.Flag("guest_bonus") + 1; break;
                    case 2: GameState.Money += 1000; GameState.Reputation += 15; break;
                    default: GameState.Flags["guest_bonus"] = GameState.Flag("guest_bonus") + 1; GameState.Money += 3000; break;
                }
                JustMilestone = "Marsgram 追蹤數突破 " + Milestones[i] + "！獎勵：" + MilestoneText[i];
                Goals.JustDone = JustMilestone;
            }
        }

        public static int PhotoStars(string id) { return GameState.Flag("ph_" + id); }
        public static int PhotoCount { get { return Bestiary.All.Count(s => PhotoStars(s.Id) > 0); } }

        /// <summary>拍一張照片。回傳要顯示的文字。</summary>
        public static string TakePhoto(Species sp, float dist)
        {
            int stars = dist < 2.5f ? 3 : dist < 4.5f ? 2 : 1;
            int prev = PhotoStars(sp.Id);
            int gain;
            string msg;
            if (prev == 0)
            {
                gain = 20 + stars * 15 + (sp.Weight < 1f ? 30 : 0) + (sp.Boss ? 150 : 0);
                msg = "發文：「在地底遇到了" + sp.Name + "！」";
            }
            else if (stars > prev)
            {
                gain = (stars - prev) * 15;
                msg = "更清楚的" + sp.Name + "照片！";
            }
            else if (GameState.Flag("ph_day_" + sp.Id) != GameState.Day)
            {
                gain = 3;
                msg = sp.Name + "又入鏡了。";
            }
            else return "這張跟剛剛拍的差不多……換一隻拍吧。";
            GameState.Flags["ph_day_" + sp.Id] = GameState.Day;
            if (stars > prev) GameState.Flags["ph_" + sp.Id] = stars;
            AddFollowers(gain);
            Story.AddStat("photos");
            return msg + "　" + new string('★', stars) + "　追蹤 +" + gain;
        }

        /// <summary>動態牆：拍過的生物＋上過菜的料理。</summary>
        public static List<string> Feed()
        {
            var list = new List<string>();
            foreach (var r in GameState.Recipes)
                if (Story.Stat("dish_" + r.Id) > 0) list.Add("<color=#ffd24a>主廚的新菜</color>　" + r.Name + "　<size=14>讚 " + (40 + Story.Stat("dish_" + r.Id) * 7) + "</size>");
            foreach (var s in Bestiary.All)
            {
                int st = PhotoStars(s.Id);
                if (st > 0) list.Add("<color=#73e6ff>地底探險</color>　" + s.Name + "　" + new string('★', st) + "　<size=14>讚 " + (st * 30 + (s.Weight < 1f ? 40 : 0)) + "</size>");
            }
            return list;
        }

        public static bool PendingTip;
    }

    /// <summary>拍照時畫面閃一下白光。</summary>
    public class PhotoFlash : MonoBehaviour
    {
        Image img;
        float t;

        public static void Fire()
        {
            var go = new GameObject("PhotoFlash");
            go.AddComponent<PhotoFlash>();
        }

        void Start()
        {
            var cv = Ui.MakeCanvas(transform, 44);
            img = Ui.Image(cv.transform, "ui_white", new Color(1, 1, 1, 0.8f));
            img.sprite = null;
            Ui.Stretch(img.rectTransform);
            img.raycastTarget = false;
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (img != null) img.color = new Color(1, 1, 1, Mathf.Lerp(0.8f, 0f, t / 0.25f));
            if (t > 0.25f) Destroy(gameObject);
        }
    }

    /// <summary>Marsgram App（暫停選單）：追蹤數、獎勵、動態牆。</summary>
    public class MarsgramPanel : MonoBehaviour
    {
        public static bool IsOpen;
        int openFrame;

        public static void Open(Transform parent)
        {
            if (IsOpen) return;
            var go = new GameObject("Marsgram");
            go.transform.SetParent(parent, false);
            go.AddComponent<MarsgramPanel>();
        }

        void Start()
        {
            IsOpen = true;
            openFrame = Time.frameCount;
            var canvas = Ui.MakeCanvas(transform, 46);
            var shade = Ui.Image(canvas.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.92f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            ScrollRect scroll;
            var v = Ui.ScrollPanel(canvas.transform, 640, 660, out scroll, 16, 8);
            var srt = (RectTransform)scroll.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0, 10);
            srt.sizeDelta = new Vector2(640, 660);
            Ui.Header(v.transform, "Marsgram　@赤岩火星餐館", 28);
            Ui.Label(v.transform, "追蹤 " + Ui.Y(Marsgram.Followers + "") + "　｜　生物照片 " + Marsgram.PhotoCount + "/" + Bestiary.All.Length, 20, null, false, TextAnchor.MiddleCenter);
            Ui.Label(v.transform, "<size=14>地底按 " + Ui.Key("P") + " 拍附近的生物：第一次拍到發文最多追蹤，靠越近照片越好（最多 ★★★）。第一次上菜也會自動發文。</size>", 14, new Color(1, 1, 1, 0.75f));
            string ms = "";
            for (int i = 0; i < Marsgram.Milestones.Length; i++)
            {
                bool got = GameState.Flag("mg_r" + i) > 0;
                ms += (got ? "<color=#8cff7a>已領 " : "<color=#8a93a8>") + Marsgram.Milestones[i] + " 追蹤：" + Marsgram.MilestoneText[i] + "</color>\n";
            }
            Ui.Label(v.transform, ms.TrimEnd('\n'), 16);
            Ui.Label(v.transform, "動態牆", 22, Ui.Yellow);
            var feed = Marsgram.Feed();
            if (feed.Count == 0) Ui.Label(v.transform, "<color=#8a93a8>還沒有貼文。去地底拍照，或晚上做一道新菜吧！</color>", 18);
            foreach (var f in feed) Ui.Label(v.transform, f, 18);
            Ui.Button(v.transform, "關閉（ESC）", Close, 20, true);
        }

        void Update()
        {
            if (Time.frameCount != openFrame && Keys.EscPressed) Close();
        }

        void Close()
        {
            Menus.ClosedFrame = Time.frameCount;
            Destroy(gameObject);
        }

        void OnDestroy() { IsOpen = false; }
    }
}
