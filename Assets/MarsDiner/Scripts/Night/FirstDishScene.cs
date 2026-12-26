using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// 第一道料理過場（v0.42，吸引力改造第 4 項）：
    /// 一道菜第一次端上桌，畫面停住 → 料理彈出特寫 → 客人誇張反應 → 星星一顆顆亮起 → 地球美食頻道轉播、拿話題獎金。
    /// 開著時晚上的時間停住。用統計 dish_&lt;id&gt; 判斷是不是第一次，所以舊存檔賣過的菜不會再播。
    /// </summary>
    public class FirstDishScene : MonoBehaviour
    {
        public static bool Open;

        public RecipeDef Dish;
        public string CustName, CustSprite;
        public int Stars, Likes, Bonus;
        public bool Robot;

        RectTransform dishRt, custRt;
        bool canClose;
        float opened;

        static readonly string[] Reactions =
        {
            "這、這是什麼味道……！我的舌頭在火星上著陸了！",
            "嗚哇——！好吃到太空衣都要爆開了！",
            "我在地球吃了三十年的飯，原來一直都在吃空氣！",
            "服務生！請讓我跟主廚握手！不，請讓我跟主廚合照！",
            "我要把這道菜寫進日記、寫進遺囑、寫進教科書！",
            "一口下去，眼前出現了整片銀河……",
        };
        /// <summary>v0.74：小朋友不會說「吃了三十年的飯」。</summary>
        static readonly string[] KidReactions =
        {
            "我可以吃十碗嗎？真的十碗！", "這個比我生日那天吃的還好吃！", "我決定了！我長大也要當主廚！", "……好吃。我不想吃完。吃完就沒有了。",
        };
        static readonly string[] RobotReactions =
        {
            "嗶——味覺感測器超出量測範圍。系統……好幸福。",
            "錯誤代碼 404：找不到比這更好吃的東西。",
        };

        /// <summary>生物料理有自己的台詞。</summary>
        static string DishLine(string id)
        {
            switch (id)
            {
                case "skewer": return "沙鼠肉竟然這麼嫩？！牠們跑那麼快，原來是在練肌肉給我吃！";
                case "gratin": return "岩蟹鉗烤得金黃酥脆……我好像聽見牠最後喊了一聲「值得」！";
                case "jellysalad": return "冰冰脆脆、在嘴裡發光！我的牙齒現在是一顆顆小星星！";
                case "froglegs": return "外酥內嫩的蛙腿配上菇香……這隻青蛙跳進我心裡了！";
                case "lizardgrill": return "好辣好辣好辣——！可是停不下來！給我再一盤！再一盤！";
                case "unagi": return "濃郁的醬汁、入口即化的鰻魚……深淵的味道原來這麼溫柔。";
            }
            return null;
        }

        public static void Show(Transform parent, RecipeDef dish, string custName, string custSprite, float ratio, bool prime, bool hot, bool robot)
        {
            var go = new GameObject("FirstDish");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<FirstDishScene>();
            s.Dish = dish;
            s.CustName = custName;
            s.CustSprite = custSprite;
            s.Robot = robot;
            s.Stars = Mathf.Clamp(3 + (ratio > 0.5f ? 1 : 0) + (prime || hot ? 1 : 0) + (Skills.StarChef ? 1 : 0), 3, 5);
            s.Likes = s.Stars * 37 + Random.Range(5, 60) + GameState.Stars * 20;
            s.Bonus = Story.Storm ? 0 : (s.Stars * 10 + dish.Price / 4) * (Skills.StarChef ? 2 : 1); // v0.45 料理徽章「名廚」
            GameState.Money += s.Bonus;
            GameState.Reputation += s.Stars >= 5 ? 2 : 1;
            if (!Story.Storm) Marsgram.AddFollowers(s.Likes / 8); // v0.62：美食頻道轉播也會漲地球支援度
            Goals.AddXp(5);
        }

        void Start()
        {
            Open = true;
            opened = Time.unscaledTime;
            Sharp(FilterMode.Point);
            StartCoroutine(Play());
        }

        void OnDestroy() { Open = false; Sharp(FilterMode.Bilinear); }

        /// <summary>v0.80：特寫會把圖放很大，這段時間改用銳利的放大，像素邊緣才不會糊。</summary>
        void Sharp(FilterMode m)
        {
            foreach (var n in new[] { Dish.Icon, CustSprite }) if (!string.IsNullOrEmpty(n) && Art.Ppu(n) > Art.PPU) Art.Tex(n).filterMode = m;
        }

        IEnumerator Play()
        {
            var cv = Ui.MakeCanvas(transform, 47);
            var shade = Ui.Image(cv.transform, "ui_white", new Color(0.01f, 0.01f, 0.03f, 0f));
            shade.sprite = null; // 純色，才暗得下去
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;

            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                shade.color = new Color(0.01f, 0.01f, 0.03f, Mathf.Lerp(0, 0.985f, t / 0.3f));
                yield return null;
            }
            shade.color = new Color(0.01f, 0.01f, 0.03f, 0.985f);

            var top = Ui.Label(cv.transform, "首次上菜！", 30, Ui.Cyan, false, TextAnchor.MiddleCenter);
            Ui.Place(top.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(800, 50));
            Sfx.Play("ding");

            // 料理特寫：從小彈到大
            var dish = Ui.Image(cv.transform, Dish.Icon, null, false);
            dishRt = dish.rectTransform;
            Ui.Place(dishRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-170, 60), new Vector2(360, 250));
            var name = Ui.Label(cv.transform, Dish.Name, 44, Ui.Yellow, false, TextAnchor.MiddleCenter);
            Ui.Outline(name, Color.black, 3);
            Ui.Place(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-170, -95), new Vector2(560, 60));
            for (float t = 0; t < 0.45f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.45f;
                float sc = k < 0.7f ? Mathf.Lerp(0.2f, 1.2f, k / 0.7f) : Mathf.Lerp(1.2f, 1f, (k - 0.7f) / 0.3f);
                dishRt.localScale = Vector3.one * sc;
                dishRt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * 12f) * 8f * (1 - k));
                yield return null;
            }
            dishRt.localScale = Vector3.one;
            dishRt.localRotation = Quaternion.identity;
            yield return Wait(0.35f);

            // 客人誇張反應
            var cust = Ui.Image(cv.transform, CustSprite, null, false);
            custRt = cust.rectTransform;
            Ui.Place(custRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(260, 90), new Vector2(200, 220));
            var bang = Ui.Label(cv.transform, "！！", 56, Ui.Yellow, false, TextAnchor.MiddleCenter);
            Ui.Outline(bang, Color.black, 3);
            Ui.Place(bang.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(350, 210), new Vector2(120, 70));
            Sfx.Play("levelup", 0.8f, 1.2f);
            string line = Robot ? RobotReactions[Random.Range(0, RobotReactions.Length)] : CustSprite == "cust_kid" ? KidReactions[Random.Range(0, KidReactions.Length)] : (DishLine(Dish.Id) ?? Reactions[Random.Range(0, Reactions.Length)]);
            var bubble = Ui.Panel(cv.transform, 460, "ui_panel", 14, 4);
            Ui.Place((RectTransform)bubble.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(260, -40), new Vector2(460, 100));
            Ui.Label(bubble.transform, CustName, 18, Ui.Cyan, false);
            Ui.Label(bubble.transform, "「" + line + "」", 22);
            for (float t = 0; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                // 客人跳起來、抖一抖
                float k = t / 0.8f;
                custRt.anchoredPosition = new Vector2(260 + Mathf.Sin(t * 60f) * 6f * (1 - k), 90 + Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2f)) * 40f * (1 - k));
                bang.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(t * 20f) * 0.1f);
                yield return null;
            }
            custRt.anchoredPosition = new Vector2(260, 90);

            // 星星評分一顆顆亮起
            var row = Ui.Row(cv.transform, 8);
            Ui.Place((RectTransform)row.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -178), new Vector2(420, 60));
            row.childAlignment = TextAnchor.MiddleCenter;
            var stars = new Text[5];
            for (int i = 0; i < 5; i++)
            {
                stars[i] = Ui.Label(row.transform, "★", 52, new Color(1, 1, 1, 0.15f), false, TextAnchor.MiddleCenter);
                Ui.Size(stars[i], 60, 60);
            }
            for (int i = 0; i < Stars; i++)
            {
                yield return Wait(0.25f);
                stars[i].color = Ui.Yellow;
                Ui.Outline(stars[i], new Color(0.5f, 0.3f, 0f), 2);
                Sfx.Play("coin", 0.7f, 1f + i * 0.12f);
            }
            yield return Wait(0.3f);

            var post = Ui.Label(cv.transform, Story.Storm ? "通訊中斷，沒有轉播。小鍋先錄下來，等風停了再寄！　聲望 +" + (Stars >= 5 ? 2 : 1) : "地球美食頻道轉播！　觀看 " + Ui.Y("+" + Likes) + "　地球支援度 +" + (Likes / 8) + "　話題獎金 " + Ui.Y("$" + Bonus) + "　聲望 +" + (Stars >= 5 ? 2 : 1),
                                22, null, false, TextAnchor.MiddleCenter);
            Ui.Place(post.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -240), new Vector2(1100, 40));
            Sfx.Play("goal");
            var hint = Ui.Label(cv.transform, "<color=#8a93a8>" + Ui.Key("空白鍵") + " 或點一下繼續</color>", 16, null, false, TextAnchor.MiddleCenter);
            Ui.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(600, 30));
            canClose = true;
        }

        IEnumerator Wait(float s)
        {
            for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null;
        }

        void Update()
        {
            bool press = Keys.ActionPressed || Keys.ConfirmPressed || Keys.MouseDown || Keys.EscPressed;
            if (!press || Time.unscaledTime - opened < 0.4f) return;
            if (!canClose) return; // 動畫播完才能關
            Menus.ClosedFrame = Time.frameCount;
            Destroy(gameObject);
        }
    }
}
