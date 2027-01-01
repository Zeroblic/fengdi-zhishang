namespace Fief
{
    // 试玩专用参数，不是正式定价。每次只购买一名农奴，按买前总人数定价。
    // 军费合计后向上取整。科技节点和点数见 Manor.Research。
    internal static class TrialBalance
    {
        internal const int StartingFood = 12, StartingGold = 12, StartingTroops = 0;
        internal const int Serfs = 1, Freemen = 2, Knights = 1;

        internal const int Ration = 2, IdleFood = 1, Rent = 1;
        internal static readonly int[] Space = { 1, 2, 5 };
        internal const int GrainPerResident = 3;

        internal const int House = 7, LargeHouse = 13, FieldJobs = 1;
        internal const int Field = 10, ImprovedField = 11, Fertility = 3;
        internal const int CropGrainCost = 3, CropGold = 2;
        internal const int MarketJobs = 1, Market = 5, Study = 3;
        internal const int NewSiteCost = 6, HouseUpgrade = 6, FieldUpgrade = 8;
        internal const int FieldThird = 12, HouseThird = 10, ManorHouse = 22;
        internal const int MarketSecond = 8, MarketThird = 14;
        internal const int StudySecond = 8, StudyThird = 14;
        internal const int CampSecond = 10, CampThird = 16;
        internal const int KeepSecond = 18, KeepThird = 36;
        internal const int CapacityBonus = 10;
        // 试玩：按整栋主岗的基础产出计算，不把科技固定奖励和主堡补兵一起放大。
        internal const int AidePercent = 40;
        internal static readonly int[] AideCosts = { 6, 10, 16 };

        internal const int KeepCapacity = 40, CampCapacity = 20;
        internal const int BaseRecruits = 1, Training = 2;
        // 守军被动试配。Chance 和 Penalty 用百分点，Taken / Damage 是最终倍率。
        internal const int WestRaidChance = 40, CautiousTrickPenalty = 10;
        internal const int ResoluteCollapseChance = 50, ResoluteOverwhelmedChance = 70;
        internal const double LooseTaken = 1.10, EntrenchedFrontalTaken = .90;
        internal const double EncirclerBypass = .20, RashCounterHit = 3, MarksmanDamage = 1.25;
        internal const double AdaptedTaken = .85, ResilientTaken = .95;

        internal const int TroopsPerGold = 10, ExtraCostFactor = 2;
    }
}
