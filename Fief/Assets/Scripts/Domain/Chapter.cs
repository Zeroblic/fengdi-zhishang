using System;

namespace Fief
{
    /// <summary>
    /// 首年十个月的教学及每年八月商队。参赛三场见 Chapter.Jam，旧版见 Chapter.World。
    /// </summary>
    public sealed partial class Chapter
    {
        const int BuyPrice = 6, SellPrice = 5, Cargo = 12;
        public const int RepairCost = 6, WorkNeeded = 2, FloodLoss = 12;
        public const int ReliefFood = 30, ReliefGold = 18, WinterFine = 24;
        public const int FrostPerWorker = 2;
        static readonly int ExtraCargo = Math.Min(5, Cargo / 10);
        static readonly string[] Caravan = Offers(Cargo), CaravanWithBonus = Offers(Cargo + ExtraCargo);
        static string[] Offers(int grain) => new[] { $"付 {BuyPrice} 金买 {grain} 粮", $"卖 {Cargo} 粮得 {SellPrice} 金", "不做交易" };

        readonly RandomStream decisions;
        public Manor M { get; }
        public int Turn { get; private set; }
        public District Target { get; private set; } = District.At(District.East);
        public string Estimate => Region(District.East).Estimate;
        public bool Threat => Turn >= 1 && !M.Reclaimed;
        public int RaidLoss => Threat ? 10 : 0;

        readonly RandomStream combat;
        public int LocalPrestige
        {
            get
            {
                int n=0;
                for(int i=1;i<=District.Count;i++) if(M.Owns(i)) n+=District.At(i).Renown;
                return n;
            }
        }
        public int TerritoryGain => M.LandCount;
        public Skirmish Fight { get; private set; }

        public bool Attack(int region = District.East)
        {
            if (WorldBlocked || PendingRank != 0 || !CanAttack(region) || (Fight != null && !Fight.Finished)) return false;
            Target = Region(region);
            JamCoalitionFight = false;
            Fight = new Skirmish(M, Target, combat, seed);
            return true;
        }

        public void CancelDeployment()
        {
            if (!DefenseFight && Fight?.Result == Outcome.Preparing) Fight = null;
        }

        public bool StartBattle(Order order, double now)
        {
            if (Fight?.Result != Outcome.Preparing) return false;
            if (InterceptFight) world.Tried = true;
            Fight.Begin(order, now);
            return true;
        }

        public void SelectOrder(Order order, double now)
        {
            AdvanceBattle(now);
            if (Fight?.Result == Outcome.Active) Fight.Selected = order;
        }

        public void HoldRetreat(bool held, double now)
        {
            AdvanceBattle(now);
            if (!DefenseFight && Fight?.Result == Outcome.Active) Fight.Hold(held, now);
        }

        public void AdvanceBattle(double now)
        {
            if (Fight?.Result != Outcome.Active) return;
            Fight.Advance(now);
            if (!Fight.Finished) return;
            if (IsJam && DefenseFight)
            {
                if (!JamCoalitionFight) M.ApplyLosses(Fight.Losses, Fight.Wounded);
                ResolveJamDefense();
                return;
            }
            M.ApplyLosses(Fight.Losses, Fight.Wounded);
            if (DefenseFight || InterceptFight)
            {
                ResolveWorldBattle();
                return;
            }
            if (Fight.Won)
            {
                M.Reclaim(Target);
                M.Reward(Target.Grain, Target.Gold);
                if (IsJam) { JamVictory(); return; }
                if (Target.Freemen > 0) M.Arrive(0, Target.Freemen);
                Promote();
                News = M.Unified ? "主线完成 · 统一完整领土。九片领土已全部收复！" :
                    $"{Target.Name}已收复，开放 {Target.Plots} 处建造点。主线进度 {TerritoryGain} / {District.Count}。";
                if (Target.Freemen > 0 && !M.Unified)
                    News = $"{Target.ShortName}已收复，{Target.Freemen} 名自由民归附。" + Settlement;
            }
            else News = $"收兵回庄，可战 {M.Troops} 人，伤兵 {M.Wounded} 人下月归队。{Target.Holder}已恢复。";
        }

        // New arrivals join the back of the housing queue. If a freeman is
        // still waiting, the single newcomer cannot have overtaken them.
        public string Settlement => M.Waiting(1) > 0 ? "暂住帐篷，入住后可派工。" : "已入住，可立即派工。";

        public bool FirstNewYear => Turn == 10;
        public int EventId { get; private set; }
        public int Crisis { get; private set; }
        public int Left { get; private set; }
        public int Labor { get; private set; }
        public bool LeveeRepaired { get; private set; }
        public string News { get; private set; } = "领民已入住，等候派工。";
        public string RiverResult { get; private set; } = "尚未发生";
        public string WinterResult { get; private set; } = "尚未发生";
        public int ShortMonths { get; private set; }
        public int Built => M.BuildCount;

        public Chapter(int seed = 17)
        {
            this.seed = seed;
            M = new Manor();
            // 逾期罚金会在 CloseCrisisMonth 先扣库；清除危机后回调不再重复扣款。
            M.WorldGoldLoss = () => WorldGoldLoss + GoldLoss;
            M.LeveeRemaining = () => Crisis == 1 ? WorkNeeded - Labor : 0;
            M.FordAvailable = () => IsJam ? JamFord : World == WorldKind.Riders && WorldIntel && WorldProgress < 2;
            // 跳过事件的抽取与战斗各用独立种子；查看预览不消耗随机数。
            decisions = new RandomStream(seed ^ 317);
            combat = new RandomStream(seed ^ 771);
            situations = new RandomStream(seed ^ 9271);
        }

        // 八月商队当月只能交易一次。卖粮和外购赈粮不享受加成。
        public int CaravanBonus => EventId == 2 && M.Researched(Tech.Caravan) ? ExtraCargo : 0;
        public string[] Choices => EventId != 2 ? Array.Empty<string>() : CaravanBonus > 0 ? CaravanWithBonus : Caravan;

        public bool CanChoose(int i)
        {
            if (i < 0 || i >= Choices.Length) return false;
            return i == 2 || (i == 0 ? M.Gold >= BuyPrice : M.Food >= Cargo);
        }

        public bool Choose(int i)
        {
            if (!CanChoose(i)) return false;
            News = Choices[i];
            if (i == 0) M.Reward(Cargo + CaravanBonus, -BuyPrice);
            if (i == 1) M.Reward(-Cargo, SellPrice);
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
                M.ReleaseFord();
                LeveeRepaired = true;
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
            if (Crisis == 2) M.WinterPassed = true;
            Crisis = Left = 0;
            return true;
        }

        // 不猜测尚未选择的小事件。其余按现在的最终在岗状态锁账，交付立即扣，逾期只扣一次。
        // 抵减实际霜损而非增产：赈济解决危机后不再计算抵扣。
        public int WinterLossPerWorker => Crisis != 2 ? 0 :
            Math.Max(0, FrostPerWorker - (M.Researched(Tech.WinterSeed) ? 2 : 0));
        public int WinterLoss => M.Workers(0) * WinterLossPerWorker;
        public int WinterSaved => Crisis == 2 ? M.Workers(0) * (FrostPerWorker - WinterLossPerWorker) : 0;
        int FoodLoss => WinterLoss + (Crisis == 1 && Left == 1 && Labor + M.FordWorkers < WorkNeeded ? FloodLoss : 0);
        // 首年十二月到期。结算十一月时 Left 会先减为 1，此时不能提前扣到十二月的罚金。
        int GoldLoss => Crisis == 2 && M.Month == 12 ? WinterFine : 0;
        public int ProjectedFood => M.Food + M.FoodDelta - FoodLoss - RaidLoss - WorldFoodLoss;
        public int ProjectedGold => M.Gold + M.GoldDelta - GoldLoss - WorldGoldLoss;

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
                Labor += M.FordWorkers;
                if (Labor >= WorkNeeded)
                {
                    Labor = WorkNeeded;
                    LeveeRepaired = true;
                    RiverResult = $"出工 {Labor} 人月修复河堤";
                }
                else if (Left == 0) RiverResult = $"河堤决口，损失 {FloodLoss} 粮";
                else return $"修堤 {Labor}/{WorkNeeded} 人月。";
                Crisis = Left = 0;
                return RiverResult + "。";
            }

            string frost = food > 0 ? $"霜冻减产 {food} 粮。" : "";
            if (WinterSaved > 0) frost += $"耐寒麦种抵消霜损 {WinterSaved} 粮。";
            if (Left > 0) return frost;
            M.WinterPassed = true;
            Crisis = 0;
            WinterResult = $"赈济逾期，损失 {WinterFine} 金";
            return frost + WinterResult + "。";
        }

        string OpenNextMonth()
        {
            if (M.Month == 8)
            {
                EventId = 2;
                return "商队到访，可买卖粮食。";
            }
            switch (Turn)
            {
                case 1: return "东岸贼寇开始劫粮。上游暴雨连日，堤坝开始渗水。";
                case 2:
                    Crisis = 1;
                    Left = 2;
                    return "河堤决口，需出钱或派人到河堤工地。";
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
            if (WorldBlocked || PendingRank != 0 || (Fight != null && !Fight.Finished)) return News;
            bool repairing = Crisis == 1;
            string actions = ResolvePending() + CloseCrisisMonth() + (IsJam ? CloseJamMonth() : CloseWorldMonth());
            if (RaidLoss > 0)
            {
                actions += $"贼寇劫走 {RaidLoss} 粮。";
                M.Reward(-RaidLoss, 0);
            }
            if (M.Workers(0) > 0) SpringHarvested = true;
            string report = M.EndMonth();
            // 工人结完当月口粮再卸下，不能在完工或逾期当月多得一次闲置自给。
            if (repairing && Crisis == 0) M.ReleaseFord();
            // 按本次结算后的短缺状态、晋升前的爵位发一次，不再重算当月收入。
            if (!M.FoodShort && !M.GoldShort)
                earnedPrestige += NobleTitle.Monthly(Rank);
            Promote();
            if (M.Food < 0 || M.Gold < 0) ShortMonths++;
            Turn++;
            News = actions + OpenNextMonth() + (IsJam ? OpenJamMonth() : OpenWorldMonth()) + report;
            return News;
        }
    }
}
