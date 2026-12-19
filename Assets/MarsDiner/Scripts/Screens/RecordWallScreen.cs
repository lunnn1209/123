using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// 開墾紀錄牆（v0.37，像星露谷的社區中心）：在你家牆上。
    /// 每一組列出要交的東西（綠＝夠、紅＝不夠），交齊就拿獎勵（加工機、菜單格、道具、錢）。
    /// </summary>
    public class RecordWallScreen : MonoBehaviour
    {
        public Action Closed;
        Canvas canvas;
        GameObject root;
        int openFrame;
        string toast = "";

        void Start()
        {
            canvas = Ui.MakeCanvas(transform, 35);
            var shade = Ui.Image(canvas.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.82f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            ShopScreen.WorldOpen = true; // 擋住暫停選單的 ESC
            openFrame = Time.frameCount;
            Build();
        }

        void OnDestroy() { ShopScreen.WorldOpen = false; }

        void Update()
        {
            if (Time.frameCount != openFrame && !GameManager.Blocked && (Keys.EscPressed || Keys.UsePressed)) Close();
        }

        void Close()
        {
            Menus.ClosedFrame = Time.frameCount;
            if (Closed != null) Closed();
        }

        static string Need(string item, int n)
        {
            int have = Kitchen.Have(item);
            return "<color=" + (have >= n ? "#8cff7a" : "#ff7a6a") + ">" + GameState.ItemName(item) + " " + Mathf.Min(have, n) + "/" + n + "</color>";
        }

        void Build()
        {
            if (root != null) Destroy(root);
            var rt = Ui.Rect(canvas.transform, "wall");
            Ui.Stretch(rt);
            root = rt.gameObject;

            ScrollRect scroll;
            var v = Ui.ScrollPanel(rt, 900, 600, out scroll, 16, 10);
            var srt = (RectTransform)scroll.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0, 30);
            srt.sizeDelta = new Vector2(900, 600);

            Ui.Header(v.transform, "開墾紀錄牆　" + Kitchen.BundlesDone + " / " + Kitchen.Bundles.Length, 30);
            Ui.Label(v.transform, "把殖民地第一次收成、挖到、做出來的東西掛上紀錄牆，給地球的開墾報告。每交齊一組就有獎勵；全部交齊再加 $1000。", 18, new Color(1, 1, 1, 0.75f));
            if (toast != "") Ui.Label(v.transform, toast, 20, Ui.Yellow);

            foreach (var b in Kitchen.Bundles)
            {
                var bd = b;
                bool done = Kitchen.BundleDone(b.Id);
                var card = Ui.Image(v.transform, done ? "ui_header" : "ui_btn");
                var cv = card.gameObject.AddComponent<VerticalLayoutGroup>();
                cv.padding = new RectOffset(12, 12, 8, 8);
                cv.childControlWidth = cv.childControlHeight = true;
                cv.childForceExpandWidth = true;
                cv.childForceExpandHeight = false;
                var row = Ui.Row(card.transform, 10);
                var info = Ui.Rect(row.transform, "info");
                var iv = info.gameObject.AddComponent<VerticalLayoutGroup>();
                iv.childControlWidth = iv.childControlHeight = true;
                iv.childForceExpandWidth = true;
                iv.childForceExpandHeight = false;
                iv.spacing = 2;
                Ui.Size(info, -1, -1, 1);
                Ui.Label(info, (done ? Ui.C("■ ") : "") + b.Name + "<size=12>　" + b.Desc + "</size>", 20);
                if (!done) Ui.Label(info, string.Join("　", b.Needs.Select(kv => Need(kv.Key, kv.Value)).ToArray()), 16);
                Ui.Label(info, "<size=14>獎勵：" + Ui.Y(b.RewardText) + "</size>", 16);
                Button btn;
                if (done) { btn = Ui.Button(row.transform, "已完成", null, 18); Ui.SetInteractable(btn, false); }
                else
                {
                    btn = Ui.Button(row.transform, "交出", () =>
                    {
                        Kitchen.Deliver(bd);
                        toast = "「" + bd.Name + "」完成！獲得 " + bd.RewardText + (Kitchen.BundlesDone == Kitchen.Bundles.Length ? "　全部完成，再加 $1000！" : "");
                        Build();
                    }, 18);
                    Ui.SetInteractable(btn, Kitchen.CanDeliver(b));
                }
                Ui.Size(btn, 110, 44);
            }

            // v0.43：居民 8 顆心事件送的紀念品
            var keeps = TownsfolkData.Keepsakes();
            Ui.Header(v.transform, "居民的紀念品　" + keeps.Count + " / 9", 24);
            Ui.Label(v.transform, keeps.Count == 0 ? "<color=#8a93a8>和居民的好感到 8 顆心，會收到可以掛在牆上的紀念品。</color>"
                                                  : string.Join("\n", keeps.ToArray()), 18);

            var go = Ui.Button(rt, "離開 [E]", Close, 24);
            Ui.Place((RectTransform)go.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(420, 50));
        }
    }
}
