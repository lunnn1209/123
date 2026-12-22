using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    public class RelicDef
    {
        public string Id, Name, Lore, From; // From：main（赤岩地底熔岩層以下）或 temple（古代神殿）
    }

    /// <summary>
    /// 遺物收藏冊（v0.65，第 5 章）：晶語族祖先留下的 12 件遺物。
    /// 6 件散落在赤岩地底的熔岩層、深淵層（第 5 章「長老的託付」之後出現），6 件在古代神殿（第 7 章）。
    /// 每找到一件就解開一段晶語族的歷史；收集到 4／8／12 件有獎勵。
    /// 旗標：relic_&lt;id&gt; 找到了、relic_rw4／8／12 領過獎勵。
    /// </summary>
    public static class RelicBook
    {
        public static readonly RelicDef[] All =
        {
            new RelicDef { Id = "lamp", From = "main", Name = "熄滅的光井燈",
                Lore = "晶語族的燈不用火，用的是結晶裡的微生物。這一盞已經暗了很久，但放在手心，還是溫的。" },
            new RelicDef { Id = "bowl", From = "main", Name = "刻著符文的石碗",
                Lore = "碗底刻著一個字：「分」。長老說，晶語族吃飯從來不用自己的碗，每一碗都是給別人的。" },
            new RelicDef { Id = "map", From = "main", Name = "地表的石刻地圖",
                Lore = "一片刻著河流的石板。河流的位置，正好是現在的水手谷——一萬年前，那裡流著水。" },
            new RelicDef { Id = "seed", From = "main", Name = "封在結晶裡的種子",
                Lore = "一顆被結晶包住的種子，還活著。米拉說，它屬於一種火星上已經消失的植物。" },
            new RelicDef { Id = "drum", From = "main", Name = "心跳的鼓",
                Lore = "敲一下，結晶就亮一下，每 7.3 秒一次。晶語族用它跟火星之心說話。" },
            new RelicDef { Id = "cradle", From = "main", Name = "空的搖籃",
                Lore = "搖籃上刻著好多個名字，一代傳一代。最後一個名字的旁邊，還留著空位。" },
            new RelicDef { Id = "crown", From = "temple", Name = "祭司的結晶冠",
                Lore = "戴上它的人，可以聽見結晶裡的聲音。長老年輕時戴過一次，之後就不敢再戴了。" },
            new RelicDef { Id = "key", From = "temple", Name = "守衛的鑰匙",
                Lore = "守衛機兵胸口的那個凹槽，形狀跟它一模一樣。造機兵的人，原本就打算有一天讓它休息。" },
            new RelicDef { Id = "scroll", From = "temple", Name = "遷徙的石卷",
                Lore = "記載著晶語族離開地表的那一年：天空變薄，河流乾掉，大家跟著火星之心的溫度往下走。" },
            new RelicDef { Id = "spoon", From = "temple", Name = "最後一道菜的湯匙",
                Lore = "離開地表前的最後一晚，全族一起吃了一頓飯。這支湯匙，是那一鍋湯的。" },
            new RelicDef { Id = "star", From = "temple", Name = "看星星的石盤",
                Lore = "石盤上畫著天上的星。其中一顆被圈了好幾圈——是地球。他們一直知道那裡有人。" },
            new RelicDef { Id = "heart", From = "temple", Name = "小小的心臟結晶",
                Lore = "一塊會自己跳動的結晶，跟火星之心同一個節奏。長老說：「這是它送給我們的。現在，送給你。」" },
        };

        public static bool Has(RelicDef r) { return GameState.Flag("relic_" + r.Id) > 0; }
        public static int Count { get { return All.Count(Has); } }
        public static int Missing(string from) { return All.Count(r => r.From == from && !Has(r)); }

        /// <summary>撿到一件遺物：解開這個地方還沒找到的下一件。全部找到了就回傳 null。</summary>
        public static RelicDef Take(string from)
        {
            var r = All.FirstOrDefault(x => x.From == from && !Has(x));
            if (r == null) return null;
            GameState.Flags["relic_" + r.Id] = 1;
            GameState.Flags["relic_new"] = 1;
            GiveRewards();
            return r;
        }

        static void GiveRewards()
        {
            int n = Count;
            if (n >= 4 && GameState.Flag("relic_rw4") == 0) { GameState.Flags["relic_rw4"] = 1; GameState.Money += 300; }
            if (n >= 8 && GameState.Flag("relic_rw8") == 0) { GameState.Flags["relic_rw8"] = 1; GameState.Minerals["rare"] += 4; }
            if (n >= 12 && GameState.Flag("relic_rw12") == 0) { GameState.Flags["relic_rw12"] = 1; GameState.Money += 1500; }
        }

        /// <summary>收藏冊開放了沒（第 5 章「長老的託付」接到之後）。</summary>
        public static bool Open
        {
            get
            {
                if (Count > 0) return true;
                int i = Array.FindIndex(StoryData.Quests, q => q.Id == "c5_relics");
                return i >= 0 && (Story.AllDone || Story.Index > i || (Story.Index == i && Story.State > 0));
            }
        }
    }

    /// <summary>遺物收藏冊的畫面（暫停選單）。</summary>
    public class RelicPanel : MonoBehaviour
    {
        public static bool IsOpen;

        /// <summary>開成最上層的獨立畫面（不掛在暫停選單底下，免得變成巢狀畫布被擠在中間）。</summary>
        public static void Open(Transform parent)
        {
            if (IsOpen) return;
            var go = new GameObject("RelicPanel");
            go.AddComponent<RelicPanel>();
        }

        int openFrame;
        void Start()
        {
            openFrame = Time.frameCount;
            GameState.Flags["relic_new"] = 0;
            IsOpen = true;
            var canvas = Ui.MakeCanvas(transform, 70);
            var shade = Ui.Image(canvas.transform, "ui_white", new Color(0.02f, 0.03f, 0.06f, 0.92f));
            Ui.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            ScrollRect scroll;
            var v = Ui.ScrollPanel(canvas.transform, 900, 620, out scroll);
            Ui.Header(v.transform, "遺物收藏冊　" + RelicBook.Count + "／" + RelicBook.All.Length, 28);
            Ui.Label(v.transform, "晶語族祖先留下的東西。前 6 件在赤岩地底的熔岩層、深淵層，後 6 件在古代神殿。\n收集 4 件：$300　8 件：稀土結晶 ×4　12 件：$1500",
                     16, new Color(1, 1, 1, 0.7f), true, TextAnchor.MiddleCenter);
            foreach (var r in RelicBook.All)
            {
                bool has = RelicBook.Has(r);
                string where = r.From == "main" ? "赤岩地底（熔岩層以下）" : "晶語族古代神殿";
                Ui.Label(v.transform, has ? "<color=#ffd24a>◆ " + r.Name + "</color>\n<size=15>" + r.Lore + "</size>"
                                          : "<color=#6a7488>◇ ？？？</color>\n<size=15><color=#6a7488>出處：" + where + "</color></size>",
                         19, null, true);
            }
            var close = Ui.Button(canvas.transform, "關閉（ESC）", Close, 20, true);
            Ui.Place((RectTransform)close.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(300, 56));
        }

        void Update() { if (Time.frameCount != openFrame && Keys.EscPressed) Close(); }
        void Close() { Menus.ClosedFrame = Time.frameCount; Destroy(gameObject); }
        void OnDestroy() { IsOpen = false; }
    }
}
