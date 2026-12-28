using System;

namespace Fief
{
    /// <summary>
    /// 河湾试玩：固定十月脚本，不模拟整局局势池或战争胜负。
    /// 从三月到十二月只触发一次，下年沿用庄园继续经营。
    /// </summary>
    public sealed class Chapter
    {
        const int Arrivals = 4, BuyPrice = 6, SellPrice = 5, Cargo = 12;
        const int RepairCost = 6, WorkNeeded = 4, FloodLoss = 12;
        const int ReliefFood = 30, ReliefGold = 18, WinterFine = 18;
        static readonly string[] Refugees = { $"接纳 {Arrivals} 名农奴", "婉拒入庄" };
        static readonly string[] Caravan = { $"付 {BuyPrice} 金买 {Cargo} 粮", $"卖 {Cargo} 粮得 {SellPrice} 金", "不做交易" };

        readonly Random decisions;
        public Manor M { get; }
        public int Turn { get; private set; }
        public bool IsReport => Turn == 10;
        public int EventId { get; private set; } = 1;
        public int Crisis { get; private set; }
        public int Left { get; private set; }
        public int Labor { get; private set; }
        public string News { get; private set; } = "四名农奴在桥边等候答复。";
        public string RiverResult { get; private set; } = "尚未发生";
        public string WinterResult { get; private set; } = "尚未发生";
        public int ShortMonths { get; private set; }
        public int Built => M.BuildCount;

        public Chapter(int seed = 17)
        {
            M = new Manor(seed);
            // 跳过事件的抽取与月末增长各用独立种子；查看预览不消耗随机数。
            decisions = new Random(seed ^ 317);
        }

        public string[] Choices => EventId == 1 ? Refugees : EventId == 2 ? Caravan : Array.Empty<string>();

        public bool CanChoose(int i)
        {
            if (i < 0 || i >= Choices.Length) return false;
            return EventId == 1 || i == 2 || (i == 0 ? M.Gold >= BuyPrice : M.Food >= Cargo);
        }

        public bool Choose(int i)
        {
            if (!CanChoose(i)) return false;
            News = Choices[i];
            if (EventId == 1 && i == 0)
            {
                M.Arrive(Arrivals);
                News = M.Message;
            }
            else if (EventId == 2)
            {
                if (i == 0) M.Reward(Cargo, -BuyPrice);
                if (i == 1) M.Reward(-Cargo, SellPrice);
            }
            EventId = 0;
            return true;
        }

        public bool CanPay(int i) => Crisis switch
        {
            1 => i == 0 && M.Gold >= RepairCost,
            2 => (i == 0 && M.Food >= ReliefFood) || (i == 1 && M.Gold >= ReliefGold),
            _ => false
        };

        public bool Pay(int i)
        {
            if (!CanPay(i)) return false;
            if (Crisis == 1)
            {
                M.Reward(0, -RepairCost);
                News = RiverResult = $"用 {RepairCost} 金修复河堤";
            }
            else if (i == 0)
            {
                M.Reward(-ReliefFood, 0);
                News = WinterResult = $"开仓赈济 {ReliefFood} 粮";
            }
            else
            {
                M.Reward(0, -ReliefGold);
                News = WinterResult = $"用 {ReliefGold} 金外购赈粮";
            }
            Crisis = Left = 0;
            return true;
        }

        // 不猜测尚未选择的小事件。其余按现在的最终在岗状态锁账，交付立即扣，逾期只扣一次。
        public int WinterLoss => Crisis == 2 ? M.Workers(0) : 0;
        int FoodLoss => WinterLoss + (Crisis == 1 && Left == 1 && Labor + M.Idle < WorkNeeded ? FloodLoss : 0);
        int GoldLoss => Crisis == 2 && Left == 1 ? WinterFine : 0;
        public int ProjectedFood => M.Food + M.FoodDelta - FoodLoss;
        public int ProjectedGold => M.Gold + M.GoldDelta - GoldLoss;

        string ResolvePending()
        {
            if (EventId == 0) return "";
            int count = 0;
            for (int i = 0; i < Choices.Length; i++) if (CanChoose(i)) count++;
            int pick = decisions.Next(count);
            for (int i = 0; i < Choices.Length; i++)
            {
                if (!CanChoose(i) || pick-- > 0) continue;
                Choose(i);
                return "代办：" + News + "。";
            }
            return "";
        }

        string CloseCrisisMonth()
        {
            if (Crisis == 0) return "";
            int food = FoodLoss, gold = GoldLoss;
            if (food + gold > 0) M.Reward(-food, -gold);
            Left--;
            if (Crisis == 1)
            {
                Labor += M.Idle;
                if (Labor >= WorkNeeded)
                {
                    Labor = WorkNeeded;
                    RiverResult = $"出工 {Labor} 人月修复河堤";
                }
                else if (Left == 0) RiverResult = $"河堤决口，损失 {FloodLoss} 粮";
                else return $"修堤 {Labor}/{WorkNeeded} 人月。";
                Crisis = Left = 0;
                return RiverResult + "。";
            }

            string frost = food > 0 ? $"霜冻减产 {food} 粮。" : "";
            if (Left > 0) return frost;
            Crisis = 0;
            WinterResult = $"赈济逾期，损失 {WinterFine} 金";
            return frost + WinterResult + "。";
        }

        string OpenNextMonth()
        {
            switch (Turn)
            {
                case 1: return "上游暴雨连日，堤坝开始渗水。";
                case 2:
                    Crisis = 1;
                    Left = 2;
                    return "河堤决口，需出钱或派闲人修堤。";
                case 5:
                    EventId = 2;
                    return "商队到访，可买卖粮食。";
                case 7: return "北路初雪，运粮车迟迟未到。";
                case 8:
                    Crisis = 2;
                    Left = 2;
                    return "严冬封路，需开仓或出钱赈济。";
                default: return "";
            }
        }

        public string EndMonth()
        {
            string actions = ResolvePending() + CloseCrisisMonth();
            string report = M.EndMonth();
            if (M.Food < 0 || M.Gold < 0) ShortMonths++;
            Turn++;
            News = actions + OpenNextMonth() + report;
            return News;
        }
    }
}
