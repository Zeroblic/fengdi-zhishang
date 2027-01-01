using System;
using System.Collections.Generic;
using System.Linq;
using B = Fief.TrialBalance;

namespace Fief
{
    /// <summary>单局经营。仅 EndMonth 推进月份或兑现岗位产出。</summary>
    public sealed partial class Manor
    {
        public int Year { get; private set; } = 1;
        public int Month { get; private set; } = 3;
        public int Food { get; private set; } = B.StartingFood;
        public int Gold { get; private set; } = B.StartingGold;
        public int Science { get; private set; }
        // Troops are available to fight now. Wounded soldiers remain on the payroll.
        public int Troops { get; private set; } = B.StartingTroops;
        public int Wounded { get; private set; }
        public int Roster => Troops + Wounded;
        public string Message { get; private set; } = "";

        public Manor()
        {
            AddPeople(B.Serfs, B.Freemen, B.Knights);
            HouseQueue();
            // 只安排入住，首批岗位由玩家决定。
        }

        // 事件立即入账，负数代表支出/损失。主动花费在事件选项处另行校验。
        public void Reward(int food, int gold, int science = 0)
        {
            Food += food;
            Gold += gold;
            Science += science;
            Message = $"粮食 {Signed(food)}，金币 {Signed(gold)}，科技 {Signed(science)}";
        }

        public int Harvest
        {
            get
            {
                int grain = 0;
                for (int id = 4; id <= District.LastSite; id++)
                    if (farms[id]) grain += SiteWorkers(id) * Yield(id);
                return grain;
            }
        }
        public int GranaryPotential => Math.Min(6, Population / 10);
        public int GrainSaved => Researched(Tech.Granary) ? GranaryPotential : 0;
        int AfterGranary => Population * B.Ration - GrainSaved;
        public int SnowSaved => (Month is 12 or 1 or 2) && HasEventTech(4) ? AfterGranary / 10 : 0;
        public int Rations => AfterGranary - SnowSaved;
        public static int WeightsPotential(int merchants) => merchants >= 2 ? 1 : 0;
        int MarketBonus(int staff) => Researched(Tech.Weights) ? WeightsPotential(staff) : 0;
        public int TradeBonus => MarketBonus(MainWorkers(3));
        public int TradeIncome => FacilityOutput(3);
        public int Training => FacilityOutput(2);
        public int FoodDelta => Harvest + Idle * B.IdleFood - Rations;
        // 商田自销，不计入交易所主岗、助手加成或商路塌方损失。
        public int CropIncome
        {
            get
            {
                int gold = 0;
                if (cropMask != 0)
                    for (int id = EastBank; id <= District.LastSite; id++)
                        if (IsCashCrop(id)) gold += SiteWorkers(id) * B.CropGold;
                return gold;
            }
        }
        public int GoldDelta => B.Rent + TradeIncome + CropIncome - Upkeep;
        public int ScienceDelta => FacilityOutput(1);

        public int TroopCap => B.KeepCapacity + B.CampCapacity
            + B.CapacityBonus * (Level(2) - 1 + (Researched(Tech.Camp) ? 1 : 0));
        public int Upkeep => UpkeepFor(Roster);
        public int UpkeepSaved => UpkeepFor(Roster, false) - Upkeep;
        public int UpkeepFor(int roster) => UpkeepFor(roster, Researched(Tech.Audit));
        int UpkeepFor(int roster, bool audit)
        {
            int excess = Math.Max(0, roster - TroopCap);
            // 用十分之一人份计费。只折减容量内部分，加上超编军费后一次向上取整。
            long cost = (roster - excess) * (audit ? 9L : 10L) + excess * 10L * B.ExtraCostFactor;
            const int unit = 10 * B.TroopsPerGold;
            return (int)((cost + unit - 1) / unit);
        }

        // 超容量的补兵小数累存；停补月份既不补发、也不累积。
        double recruitRemainder;
        double RecruitPool => recruitRemainder + (B.BaseRecruits + Training)
            * (double)TroopCap / Math.Max(Roster, TroopCap);
        // 顶栏按常规收入和额外灾损分列，补兵预估与结算均用灾后实际收入。
        internal Func<int> WorldGoldLoss;
        int NetGold => GoldDelta - (WorldGoldLoss?.Invoke() ?? 0);
        bool CanReinforce => Gold + NetGold >= 0 && (!GoldShort || GoldRecovery == 1);
        public int MusterPotential => CanReinforce && Roster * 2 < TroopCap
            ? Math.Clamp(TroopCap - Roster - (int)RecruitPool, 0, 2) : 0;
        public int MusterBonus => Researched(Tech.Muster) ? MusterPotential : 0;
        public int Recruits => CanReinforce ? (int)RecruitPool + MusterBonus : 0;

        internal void ApplyLosses(int casualties, int wounded)
        {
            if (casualties < 0 || casualties > Troops) throw new ArgumentOutOfRangeException(nameof(casualties));
            if (wounded < 0 || wounded > casualties) throw new ArgumentOutOfRangeException(nameof(wounded));
            Troops -= casualties;
            Wounded += wounded;
        }

        public bool Dismiss(int n)
        {
            if (n <= 0 || n > Roster) return Reject("裁减人数不能超过在册兵力");
            int paid = Upkeep;
            int dischargedWounded = Math.Min(n, Wounded);
            Wounded -= dischargedWounded;
            Troops -= n - dischargedWounded;
            Message = $"裁减 {n} 人，本月军费减少 {paid - Upkeep} 金";
            return true;
        }

        sealed class Shortage
        {
            public bool Active;
            public int Recovery;

            public void Settle(int balance)
            {
                if (balance < 0)
                {
                    Active = true;
                    Recovery = 0;
                }
                else if (Active && ++Recovery == 2)
                {
                    Active = false;
                    Recovery = 0;
                }
            }
        }

        readonly Shortage grain = new Shortage(), treasury = new Shortage();
        public bool FoodShort => grain.Active;
        public bool GoldShort => treasury.Active;
        public int FoodRecovery => grain.Recovery;
        public int GoldRecovery => treasury.Recovery;

        public int SerfPrice => Population * B.GrainPerResident;
        public bool CanBuySerf => Food >= SerfPrice;
        public bool BuySerf()
        {
            int cost = SerfPrice;
            if (!CanBuySerf) return Reject($"粮仓还差 {cost - Food} 粮，本月收成尚未入库");
            Food -= cost;
            int before = Housed;
            Arrive(1);
            Message = $"花费 {cost} 粮购入 1 名农奴，" + (Housed > before ? "已入住，等待派工" : "暂住帐篷，需先安置住房");
            return true;
        }

        public string EndMonth()
        {
            // 已购入的领民本月计粮；预计补充的新兵不计入本月军费。
            int food = FoodDelta, gold = NetGold, tech = ScienceDelta;
            int recruited = Recruits;
            if (CanReinforce) recruitRemainder = RecruitPool % 1;

            Food += food;
            Gold += gold;
            Science += tech;
            grain.Settle(Food);
            treasury.Settle(Gold);
            // Service resumes even in a gold shortage. No second payment or recruitment slot.
            int returned = Wounded;
            Troops += returned + recruited;
            Wounded = 0;

            Message = $"{Month} 月结算  粮 {Signed(food)} · 金 {Signed(gold)} · 科技 +{tech}"
                + (returned > 0 ? $" · 伤兵归队 {returned}" : "") + $" · 新兵 {recruited}";
            if (++Month > 12) { Month = 1; Year++; }
            return Message;
        }

        static string Signed(int n) => n.ToString("+0;-0;0");
        bool Reject(string reason)
        {
            Message = reason;
            return false;
        }

        // 始终按入庄先后排列，避免新来的人超过早先因空间不足被跳过的人。
        sealed class Person
        {
            public int Class;
            public int Site = -1;
            public bool Housed;
        }
        readonly List<Person> people = new List<Person>();
        public int Population => people.Count;
        public int Housed => people.Count(p => p.Housed);
        public int Tents => Population - Housed;
        public int Idle => people.Count(p => p.Housed && p.Site < 0);
        public int Count(int c) => people.Count(p => p.Class == c);
        public int Waiting(int c) => people.Count(p => p.Class == c && !p.Housed);
        public int HousingUsed => SpaceNeeded(true);
        public int HousingNeeded => SpaceNeeded(false);
        public int HousingCap
        {
            get
            {
                int space = 0;
                for (int id = 5; id <= District.LastSite; id++)
                    if (!farms[id]) space += Capacity(id);
                return space;
            }
        }

        int SpaceNeeded(bool housedOnly)
        {
            int total = 0;
            foreach (var p in people)
                if (!housedOnly || p.Housed) total += B.Space[p.Class];
            return total;
        }

        void AddPeople(int serfs, int free, int nobles)
        {
            if (serfs < 0 || free < 0 || nobles < 0) throw new ArgumentOutOfRangeException();
            for (int i = 0; i < nobles; i++) people.Add(new Person { Class = 2 });
            for (int i = 0; i < free; i++) people.Add(new Person { Class = 1 });
            for (int i = 0; i < serfs; i++) people.Add(new Person { Class = 0 });
        }

        void HouseQueue()
        {
            int remaining = HousingCap - HousingUsed;
            foreach (var p in people)
            {
                if (p.Housed || B.Space[p.Class] > remaining) continue;
                p.Housed = true;
                remaining -= B.Space[p.Class];
            }
        }

        public void Arrive(int serfs, int free = 0, int nobles = 0)
        {
            int before = Housed;
            AddPeople(serfs, free, nobles);
            HouseQueue();
            Message = $"新来 {serfs + free + nobles} 人，入住 {Housed - before} 人，现有 {Tents} 人等房";
        }
    }
}
