using System.Linq;

namespace MarsDiner
{
    /// <summary>指揮中心的大螢幕：顯示殖民地現況（天數、資金、聲望、建築、主線章節）。</summary>
    public class ColonyBoard : Interactable
    {
        public override string Prompt { get { return RadioPanel.Now ? "調整通訊頻率" : CaseFile.HearingNow ? "開始公聽會" : CouncilNow ? "和地球議會視訊" : SideContent.CanDeliverOrder ? "交付補給船訂單" : "查看殖民地現況／每週訂單"; } }

        static bool CouncilNow { get { return !Story.AllDone && Story.State == 1 && Story.Current.Key == "council"; } } // v0.69

        public override void Interact(WorldPhase world)
        {
            if (CouncilNow) { EventActions.Council(); return; }
            if (CaseFile.HearingNow) { CaseFile.Hearing(); return; } // v0.70
            if (RadioPanel.Now) { RadioPanel.Next(world); return; } // v0.71
            int built = GameState.Buildings.Count(b => GameState.Has(b.Id));
            string chapter = Story.AllDone ? "主線已完成" : StoryData.ChapterNames[Story.Chapter];
            // 每週補給船訂單：東西夠就直接交
            string orderLine;
            if (Story.Storm) orderLine = "補給船訂單：<color=#ff9a7a>大沙暴，船降落不了。</color>風停了就會有新的訂單。";
            else if (!SideContent.OrdersActive) orderLine = "補給船訂單：第 8 天起每週一張，交貨可以拿錢和聲望。";
            else if (SideContent.OrderDone) orderLine = "本週" + SideContent.OrderName + "：<color=#8cff7a>已完成</color>（下週有新訂單）";
            else if (SideContent.CanDeliverOrder)
            {
                int money = SideContent.DeliverOrder();
                orderLine = "<color=#8cff7a>本週" + SideContent.OrderName + "交貨完成！</color>　獲得 $" + money + "、聲望 +" + SideContent.OrderRep;
            }
            else orderLine = "本週" + SideContent.OrderName + "（剩 " + SideContent.DaysLeftInWeek + " 天，報酬 $" + SideContent.OrderReward + "）：\n" + SideContent.OrderText();
            string text = "<color=#ffd24a>" + Goals.ColonyName + "　現況報告</color>\n" +
                          "第 " + GameState.Day + " 個火星日（" + SideContent.SeasonText + "）　資金 $" + GameState.Money + "　評價 " + GameState.StarText + "\n" +
                          "殖民地建設 " + built + " / " + GameState.Buildings.Length + "　出餐總數 " + Story.Stat("served") + "　最深紀錄 " + Story.Stat("maxdepth") + " 公尺\n" +
                          "<color=#8a93a8>" + chapter + "</color>\n\n" + orderLine +
                          "\n居民委託：" + SideContent.ActiveRequestsText();
            DialogueBox.Play(new[] { new Line { Text = text } }, null);
        }
    }
}
