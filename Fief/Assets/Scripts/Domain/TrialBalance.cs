namespace Fief
{
    // 试玩专用参数，不是正式定价。起点取建筑参数 V0.1，增长取第三阶段草案，
    // 军费合计后向上取整；科技只试解锁和付费升级，不整套采用待审科技树。
    internal static class TrialBalance
    {
        internal const int StartingFood = 4, StartingGold = 12, StartingTroops = 40;
        internal const int Serfs = 4, Freemen = 2, Knights = 1;

        internal const int Ration = 2, IdleFood = 1, Rent = 1;
        internal static readonly int[] Space = { 1, 2, 5 };
        // 每千人比率：0.18 + 1.4% × 同阶入住人数，依此类推。
        internal static readonly int[] BaseGrowth = { 180, 85, 8 };
        internal static readonly int[] GrowthRate = { 14, 12, 2 };

        internal const int House = 7, LargeHouse = 13, FieldJobs = 4;
        internal const int Field = 4, ImprovedField = 5, Fertility = 1;
        internal const int MarketJobs = 2, Market = 5, Study = 3;
        internal const int NewSiteCost = 6, HouseUpgrade = 6, FieldUpgrade = 8;
        internal const int FieldTech = 6, HouseTech = 6;

        internal const int KeepCapacity = 40, CampCapacity = 20;
        internal const int BaseRecruits = 1, Training = 2;
        internal const int TroopsPerGold = 10, ExtraCostFactor = 2;
    }
}
