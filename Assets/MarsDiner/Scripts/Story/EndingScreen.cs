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

            bool a = Story.Ending != 2;
            var v = Ui.Panel(canvas.transform, 760, "ui_panel", 28, 12);
            Ui.Place((RectTransform)v.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 100));
            Ui.Label(v.transform, "～ 火星餐館 ～", 20, new Color(1, 1, 1, 0.6f), false, TextAnchor.MiddleCenter);
            Ui.Label(v.transform, a ? "結局Ａ　兩顆星球的餐桌" : "結局Ｂ　守護心跳的人", 40, Ui.Yellow, false, TextAnchor.MiddleCenter);
            Ui.Label(v.transform, a ? "你把火星之心的發現交給了地球。赤岩成了兩顆星球共同的餐桌。"
                                    : "你和殖民地的家人一起守住了火星之心。每晚的濃湯，都閃著它的心跳。",
                     18, null, true, TextAnchor.MiddleCenter);

            int friends = TownsfolkData.All.Count(d => TownsfolkData.Hearts(d.Id) >= 6);
            int recipes = GameState.Recipes.Count(r => r.Unlocked);
            string rec =
                "在火星待了 " + Ui.Y(GameState.Day + " 天") + "　　資金 " + Ui.Y("$" + GameState.Money) + "　　評價 " + Ui.Y(GameState.StarText) + "\n" +
                "出餐 " + Ui.Y(Story.Stat("served") + " 份") + "　　收成 " + Ui.Y(Story.Stat("harvested") + " 個") + "　　最深 " + Ui.Y(Story.Stat("maxdepth") + " 公尺") + "\n" +
                "會做的菜 " + Ui.Y(recipes + "／" + GameState.Recipes.Length) + "　　好朋友（6 顆心）" + Ui.Y(friends + "／" + TownsfolkData.All.Length) +
                "　　完成委託 " + Ui.Y(Story.Stat("requests") + " 件") + "\n" +
                // v0.53：後期內容也列進來
                "生物圖鑑 " + Ui.Y(Bestiary.KnownCount + "／" + Bestiary.All.Length) + "　　Marsgram 追蹤 " + Ui.Y(Marsgram.Followers + "") +
                "　　牧場動物 " + Ui.Y(Ranch.Total + " 隻") + "　　釣到的魚 " + Ui.Y(Story.Stat("fish") + " 條");
            Ui.Label(v.transform, rec, 20, null, true, TextAnchor.MiddleCenter);

            Ui.Label(v.transform, "<size=14>企劃・程式：Claude　｜　美術：Gemini　｜　製作：lunnn</size>\n感謝遊玩！", 18, new Color(1, 1, 1, 0.7f), true, TextAnchor.MiddleCenter);

            var row = Ui.Row(v.transform, 16, true);
            Ui.Size(Ui.Button(row.transform, "繼續經營火星餐館", () => { Destroy(gameObject); if (onContinue != null) onContinue(); }, 22), 280, 54);
            Ui.Size(Ui.Button(row.transform, "回到主選單", () => { Destroy(gameObject); GameManager.I.ShowTitle(); }, 22, true), 200, 54);
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (group != null) group.alpha = Mathf.Clamp01(t / 1.5f);
        }
    }
}
