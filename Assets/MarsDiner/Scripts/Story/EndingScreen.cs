using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// 結局畫面（v0.28）：結局對話播完後淡入，顯示結局名稱、這一路的紀錄和感謝名單。
    /// 可以選「繼續經營」（存檔繼續玩）或「回到主選單」。
    /// </summary>
    public class EndingScreen : MonoBehaviour
    {
        Action onContinue;
        CanvasGroup group;
        float t;

        public static void Show(Action onContinue)
        {
            var go = new GameObject("EndingScreen");
            var es = go.AddComponent<EndingScreen>();
            es.onContinue = onContinue;
            es.Build();
            EndingStage.Close();
            SaveSystem.Save(GameState.Slot);
        }

        void Build()
        {
            var canvas = Ui.MakeCanvas(transform, 50);
            group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var bg = Ui.Image(canvas.transform, "ui_white", new Color(0.02f, 0.01f, 0.04f, 0.94f));
            bg.raycastTarget = true; // 擋住後面的畫面，避免點到底下的按鈕
            Ui.Stretch(bg.rectTransform);

            int e = Story.Ending;
            var v = Ui.Panel(canvas.transform, 820, "ui_panel", 28, 12);
            Ui.Place((RectTransform)v.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 100));
            Ui.Label(v.transform, "～ 火星餐館 ～", 20, new Color(1, 1, 1, 0.6f), false, TextAnchor.MiddleCenter);
            Ui.Label(v.transform, StoryData.EndingName(e), 40, Ui.Yellow, false, TextAnchor.MiddleCenter);
            Ui.Label(v.transform, Endings.Epitaph(e), 18, null, true, TextAnchor.MiddleCenter);

            int friends = TownsfolkData.All.Count(d => TownsfolkData.Hearts(d.Id) >= 6);
            int recipes = GameState.Recipes.Count(r => r.Unlocked);
            string rec =
                "在火星待了 " + Ui.Y(GameState.Day + " 天") + "　　資金 " + Ui.Y("$" + GameState.Money) + "　　評價 " + Ui.Y(GameState.StarText) + "\n" +
                "出餐 " + Ui.Y(Story.Stat("served") + " 份") + "　　收成 " + Ui.Y(Story.Stat("harvested") + " 個") + "　　最深 " + Ui.Y(Story.Stat("maxdepth") + " 公尺") + "\n" +
                "會做的菜 " + Ui.Y(recipes + "／" + GameState.Recipes.Length) + "　　好朋友（信任 6）" + Ui.Y(friends + "／" + TownsfolkData.All.Length) +
                "　　完成委託 " + Ui.Y(Story.Stat("requests") + " 件") + "\n" +
                // v0.53：後期內容也列進來
                "去過的潛點 " + Ui.Y(DiveSite.All.Count(x => Story.Stat("depth_" + x.Id) > 0 || x.Id == "main") + "／" + DiveSite.All.Length) + "　　打倒的 Boss " + Ui.Y(GameState.Flag("boss_kills") + " 次") + "\n" +
                "生物圖鑑 " + Ui.Y(Bestiary.KnownCount + "／" + Bestiary.All.Length) + "　　地球支援度 " + Ui.Y(Marsgram.Followers + "") +
                "　　牧場動物 " + Ui.Y(Ranch.Total + " 隻") + "　　釣到的魚 " + Ui.Y(Story.Stat("fish") + " 條");
            Ui.Label(v.transform, rec, 20, null, true, TextAnchor.MiddleCenter);

            Ui.Label(v.transform, "<size=14>企劃・程式：Claude　｜　美術：Gemini　｜　製作：lunnn</size>\n感謝遊玩！", 18, new Color(1, 1, 1, 0.7f), true, TextAnchor.MiddleCenter);

            Ui.Label(v.transform, Endings.Progress(), 17, null, true, TextAnchor.MiddleCenter);
            var row = Ui.Row(v.transform, 16, true);
            Ui.Size(Ui.Button(row.transform, "繼續經營火星餐館", () => { Destroy(gameObject); if (onContinue != null) onContinue(); }, 22), 280, 54);
            Ui.Size(Ui.Button(row.transform, "回到晚宴，選別的結局", Again, 20), 240, 54);
            Ui.Size(Ui.Button(row.transform, "回到主選單", () => { Destroy(gameObject); GameManager.I.ShowTitle(); }, 22, true), 180, 54);
        }

        /// <summary>v0.71：不用從頭玩，直接回到晚宴再選一次。</summary>
        void Again()
        {
            var done = onContinue;
            Destroy(gameObject);
            GameState.Flags["ending10_shown"] = 0;
            GameState.Flags["ending10"] = 0;
            Endings.Play(done);
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (group != null) group.alpha = Mathf.Clamp01(t / 1.5f);
        }
    }
}
