using System;
using System.Collections.Generic;

namespace MarsDiner
{
    /// <summary>
    /// v0.70 第 8 章的案子：阿德被陷害。
    /// 先在殖民地找 5 個線索（FieldSpot.Clue），最後到指揮中心開公聽會：維克多說一句，選一個證據反駁。
    /// 選錯不會失敗，可以重選；一次都沒選錯，聲望加比較多。
    /// </summary>
    public static class CaseFile
    {
        /// <summary>[名稱, 內容]</summary>
        public static readonly string[][] Clues =
        {
            new[] { "沙地上的四個圓點", "倉庫門口的沙地上，沒有任何鞋印。只有四個小小的圓點，排成正方形。\n……像是什麼東西，停在這裡過。" },
            new[] { "封條的切口", "補給站外面的香料箱，封條斷了。切口平平整整，邊緣有一點焦。\n扳手，切不出這種痕跡。" },
            new[] { "積灰的工具架", "工作坊的工具架少了一把扳手。可是空出來的那一格，也積了一層厚厚的灰。\n補給船出事的好幾天前，扳手就已經不在這裡了。" },
            new[] { "餐館的訂位本", "補給船被動手腳的那個晚上，阿德的名字寫在吧台那一格。\n旁邊是小鍋的字：「冰晶拉麵 ×3，坐到打烊。一直在講探勘車的事。」" },
            new[] { "銀色的小螺絲", "水塔的管線後面，掉了一顆很小的螺絲，亮得像鏡子。殖民地沒有這種尺寸。\n螺絲頭上刻著兩個字母：「ND」。" },
        };

        public static bool HearingNow { get { return !Story.AllDone && Story.State == 1 && Story.Current.Key == "hearing"; } }

        class Round { public string Claim; public string[] Options; public int Right; public string Win, Miss; }

        static readonly Round[] Rounds =
        {
            new Round
            {
                Claim = "現場找到他的扳手，上面還刻著名字。……還需要討論什麼嗎？",
                Options = new[] { "封條的切口", "積灰的工具架", "銀色的小螺絲", "沙地上的四個圓點" }, Right = 2,
                Win = "空格上也積了灰。扳手在出事的好幾天前，就已經被人拿走了。",
                Miss = "那能說明扳手是誰放的嗎？……看來你還沒想清楚，主廚。",
            },
            new Round
            {
                Claim = "就算是這樣。那天晚上，有人看到他在哪裡嗎？",
                Options = new[] { "餐館的訂位本", "封條的切口", "銀色的小螺絲", "積灰的工具架" }, Right = 1,
                Win = "他整晚都坐在餐館的吧台，吃了三碗拉麵。小鍋、鍋巴、還有半間店的客人，都看到了。",
                Miss = "我問的是，他那天晚上人在哪裡。",
            },
            new Round
            {
                Claim = "好吧，不是他。但也不會是外面的人——倉庫門口，連一個陌生的腳印都沒有。",
                Options = new[] { "積灰的工具架", "餐館的訂位本", "沙地上的四個圓點", "封條的切口" }, Right = 3,
                Win = "沒有腳印，是因為來的不是人。四個圓點，是無人機降落架的痕跡。",
                Miss = "……沒有腳印的理由，你還是沒有回答。",
            },
            new Round
            {
                Claim = "無人機？這顆星球上到處都是無人機。你怎麼證明，跟 Nova Dine 有關？",
                Options = new[] { "封條的切口", "餐館的訂位本", "沙地上的四個圓點", "飛鰩巢裡的記憶體" }, Right = 4,
                Win = "記憶體裡有完整的飛行紀錄。起飛的地點，是 Nova Dine 的船。下指令的人——維克多，是你。",
                Miss = "這跟我的公司，一點關係都沒有。",
            },
        };

        /// <summary>指揮中心大螢幕：公聽會。</summary>
        public static void Hearing()
        {
            int miss = 0;
            Action<int, Line> ask = null;
            ask = (i, before) =>
            {
                if (i >= Rounds.Length) { Finish(miss, before); return; }
                var r = Rounds[i];
                EventActions.Ask("victor", r.Claim, r.Options, c =>
                {
                    if (c != r.Right) { miss++; ask(i, L("victor", r.Miss)); return; }
                    Sfx.Play("goal", 0.8f, 1f + i * 0.08f);
                    ask(i + 1, L("you", r.Win));
                }, before);
            };
            ask(0, N("指揮中心擠滿了人。大螢幕上是地球公司的調查員。維克多坐在對面，翹著腳。\n<color=#8a93a8>聽他說的話，選一個能反駁他的證據。</color>"));
        }

        static void Finish(int miss, Line before)
        {
            int rep = miss == 0 ? 60 : miss <= 2 ? 40 : 25;
            GameState.Reputation += rep;
            var l = new List<Line>
            {
                before,
                N("整個指揮中心，安靜得聽得到換氣扇的聲音。"),
                L("town_officer", "……紀錄是真的。我用我的職位擔保。"),
                L("victor", "（他把腿放了下來。）……你比我想的，還要麻煩一點。"),
                N((miss == 0 ? Ui.Y("四個證據，一次都沒有選錯！") + "\n" : "") + "<color=#ffd24a>聲望 +" + rep + "</color>"),
            };
            DialogueBox.Play(l.ToArray(), () => { Story.AddStat("hearing"); Story.Tick(); });
        }

        static Line L(string sp, string t) { return new Line { Speaker = sp, Text = t }; }
        static Line N(string t) { return new Line { Text = t }; }
    }
}
