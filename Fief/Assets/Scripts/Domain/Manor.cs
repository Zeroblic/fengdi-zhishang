using System;
using System.Collections.Generic;
using System.Linq;
using B = Fief.TrialBalance;

namespace Fief
{
    /// <summary>单局经营。仅 EndMonth 推进月份、消耗随机数或兑现岗位产出。</summary>
    public sealed partial class Manor
    {
        readonly Random random;
        public int Year { get; private set; } = 1;
        public int Month { get; private set; } = 3;
        public int Food { get; private set; } = B.StartingFood;
        public int Gold { get; private set; } = B.StartingGold;
        public int Science { get; private set; }
        public int Troops { get; private set; } = B.StartingTroops;
        public string Message { get; private set; } = "";

        public Manor(int seed = 17)
        {
            random = new Random(seed);
            AddPeople(B.Serfs, B.Freemen, B.Knights);
            HouseQueue();
            // 初始安排不是一次手动指派；老骑士先在交易所，另一名自由民驻营。
            foreach (var person in people)
            {
                if (person.Class == 0) person.Site = 4;
                else if (SiteWorkers(3) < Capacity(3)) person.Site = 3;
                else person.Site = 2;
            }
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
                foreach (int id in Sites[0])
                    if (farms[id]) grain += SiteWorkers(id) * Yield(id);
                return grain;
            }
        }
        public int Rations => Population * B.Ration;
        public int FoodDelta => Harvest + Idle * B.IdleFood - Rations;
        public int GoldDelta => B.Rent + SiteWorkers(3) * Yield(3) - Upkeep;
        public int ScienceDelta => SiteWorkers(1) * Yield(1);

        public int TroopCap => B.KeepCapacity + B.CampCapacity;
        public int Upkeep
        {
            get
            {
                int excess = Math.Max(0, Troops - TroopCap);
                int cost = Troops - excess + excess * B.ExtraCostFactor;
                return (cost + B.TroopsPerGold - 1) / B.TroopsPerGold;
            }
        }

        // 超容量的补兵小数累存；停补月份既不补发、也不累积。
        double recruitRemainder;
        double RecruitPool => recruitRemainder + (B.BaseRecruits + SiteWorkers(2) * Yield(2))
            * (double)TroopCap / Math.Max(Troops, TroopCap);
        bool CanReinforce => Gold + GoldDelta >= 0 && (!GoldShort || GoldRecovery == 1);
        public int Recruits => CanReinforce ? (int)RecruitPool : 0;

        public bool Dismiss(int n)
        {
            if (n <= 0 || n > Troops) return Reject("裁减人数须在现有兵力范围内");
            int paid = Upkeep;
            Troops -= n;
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

        int Growth(int c)
        {
            int housed = Count(c) - Waiting(c);
            if (housed == 0 || FoodShort) return 0;
            int amount = B.BaseGrowth[c] + B.GrowthRate[c] * housed;
            return amount / 1000 + (amount % 1000 > 0 && random.Next(1000) < amount % 1000 ? 1 : 0);
        }

        public string EndMonth()
        {
            // 使用本月生效的增长条件；未来新成员与新兵不计入本月收支。
            int food = FoodDelta, gold = GoldDelta, tech = ScienceDelta;
            int serfs = Growth(0), free = Growth(1), nobles = Growth(2);
            int recruited = Recruits;
            if (CanReinforce) recruitRemainder = RecruitPool - recruited;

            Food += food;
            Gold += gold;
            Science += tech;
            grain.Settle(Food);
            treasury.Settle(Gold);
            Troops += recruited;
            if (serfs + free + nobles > 0) Arrive(serfs, free, nobles);

            Message = $"{Month} 月结算  粮 {Signed(food)} · 金 {Signed(gold)} · 科技 +{tech}"
                + $" · 新生 {serfs + free + nobles} 人 · 补兵 {recruited}";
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
            public bool Housed, Locked, Held;
        }
        readonly List<Person> people = new List<Person>();
        public int Population => people.Count;
        public int Housed => people.Count(p => p.Housed);
        public int Tents => Population - Housed;
        public int Idle => people.Count(p => p.Housed && p.Site < 0);
        public int Held => people.Count(p => p.Housed && p.Held);
        public int Count(int c) => people.Count(p => p.Class == c);
        public int Waiting(int c) => people.Count(p => p.Class == c && !p.Housed);
        public int HousingUsed => SpaceNeeded(true);
        public int HousingNeeded => SpaceNeeded(false);
        public int HousingCap
        {
            get
            {
                int space = 0;
                for (int id = 5; id <= 9; id++)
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
            if (Auto) FillIdle();
            Message = $"新来 {serfs + free + nobles} 人，入住 {Housed - before} 人，现有 {Tents} 人等房";
        }
    }
}
