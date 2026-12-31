using System;
using System.IO;

namespace Fief
{
    // Plain data only. Never serialize UI objects, Random internals or a running battle.
    [Serializable]
    public sealed class ChapterState
    {
        public int Seed, DecisionDraws, CombatDraws;
        public bool BattleGuideSeen;
        public int Turn, EventId, Crisis, Left, Labor, ShortMonths;
        public string News, RiverResult, WinterResult;
        public ManorState Manor;
    }

    [Serializable]
    public sealed class ManorState
    {
        public int Year, Month, Food, Gold, Science, Troops, Wounded;
        public long RecruitRemainderBits;
        public bool FoodShort, GoldShort;
        public int FoodRecovery, GoldRecovery;
        public bool Reclaimed; // 旧档只有东岸字段
        public int Holdings;
        public int BuildCount;
        public int[] Levels, AideLevels;
        public bool[] Farms, Technologies;
        public ResidentState[] People;
        public string Message;
    }

    [Serializable]
    public struct ResidentState
    {
        public int Class, Site;
        public bool Housed;
    }

    // Both seeded streams use Next(max), one sample per call on the player runtime.
    // Bound replay work before reading an untrusted counter from disk.
    internal sealed class RandomStream
    {
        readonly Random source;
        internal int Draws { get; private set; }
        internal RandomStream(int seed) => source = new Random(seed);
        internal int Next(int max)
        {
            int result = source.Next(max);
            Draws++;
            return result;
        }

        internal void Restore(int count)
        {
            if (count < 0 || count > 3_000_000) throw new InvalidDataException("随机序列位置无效");
            while (Draws < count) Next(1000);
        }
    }

    public sealed partial class Chapter
    {
        readonly int seed;
        public bool BattleGuideSeen { get; set; }

        public ChapterState Capture()
        {
            if (Fight != null && !Fight.Finished) throw new InvalidOperationException("布阵及交锋期间不能存档");
            return new ChapterState
            {
                Seed = seed, DecisionDraws = decisions.Draws, CombatDraws = combat.Draws,
                BattleGuideSeen = BattleGuideSeen,
                Turn = Turn, EventId = EventId, Crisis = Crisis, Left = Left, Labor = Labor,
                ShortMonths = ShortMonths, News = News, RiverResult = RiverResult,
                WinterResult = WinterResult, Manor = M.Capture()
            };
        }

        public const int SaveVersion = 6;
        public static Chapter Restore(ChapterState data) => Restore(data, SaveVersion);

        internal static Chapter Restore(ChapterState data, int version)
        {
            bool legacy=version==1;
            if (data == null || data.Manor == null || data.News == null ||
                data.RiverResult == null || data.WinterResult == null)
                throw new InvalidDataException("存档缺少章节或庄园数据");
            int turn = data.Turn;
            if (turn < 0 || turn > 1_000_000 || data.Manor.Year != (turn+2)/12+1 ||
                data.Manor.Month != (turn+2)%12+1 || data.ShortMonths < 0 || data.ShortMonths > turn ||
                data.DecisionDraws > 2)
                throw new InvalidDataException("存档月份与章节进度不符");
            bool validCrisis = data.Crisis switch
            {
                0 => data.Left == 0,
                1 => (turn == 2 || turn == 3) && data.Left == 4-turn && data.Labor < WorkNeeded,
                2 => (turn == 8 || turn == 9) && data.Left == 10-turn,
                _ => false
            };
            if (!validCrisis || data.Labor < 0 || data.Labor > WorkNeeded ||
                (data.EventId != 0 && data.EventId != (legacy && turn == 0 ? 1 : turn == 5 ? 2 : 0)))
                throw new InvalidDataException("存档事件或危机进度无效");

            // Populate a separate instance. Loading must not replay decisions, rewards,
            // housing assignments, construction or settlement against the live game.
            var chapter = new Chapter(data.Seed)
            {
                Turn = turn, EventId = data.EventId == 1 ? 0 : data.EventId, Crisis = data.Crisis, Left = data.Left,
                BattleGuideSeen = data.BattleGuideSeen,
                Labor = data.Labor, ShortMonths = data.ShortMonths, News = data.EventId == 1 ? "三月已改为在地图购买农奴。" : data.News,
                RiverResult = data.RiverResult, WinterResult = data.WinterResult
            };
            chapter.M.LoadState(data.Manor, version);
            chapter.decisions.Restore(data.DecisionDraws);
            chapter.combat.Restore(data.CombatDraws);
            return chapter;
        }
    }

    public sealed partial class Manor
    {
        internal ManorState Capture() => new ManorState
        {
            Year = Year, Month = Month, Food = Food, Gold = Gold, Science = Science, Troops = Troops, Wounded = Wounded,
            RecruitRemainderBits = BitConverter.DoubleToInt64Bits(recruitRemainder),
            FoodShort = FoodShort, GoldShort = GoldShort, FoodRecovery = FoodRecovery, GoldRecovery = GoldRecovery,
            Reclaimed = Reclaimed, Holdings = holdings, BuildCount = BuildCount, Message = Message,
            Levels = (int[])levels.Clone(), AideLevels = (int[])aideLevels.Clone(), Farms = (bool[])farms.Clone(),
            Technologies = (bool[])technologies.Clone(),
            People = people.ConvertAll(p => new ResidentState
            {
                Class = p.Class, Site = p.Site, Housed = p.Housed
            }).ToArray()
        };

        internal void LoadState(ManorState data, int version)
        {
            bool legacy=version==1;
            int size=version<3 ? EastBank+1 : District.LastSite+1;
            holdings=version<3 ? (data.Reclaimed ? District.At(District.East).Bit : 0) : data.Holdings;
            if (!District.ValidHoldings(holdings) || data.Reclaimed!=Reclaimed)
                throw new InvalidDataException("存档外围领地不相连或与东岸状态不符");
            // Use raw IEEE bits so a JSON number round-off cannot move a recruit across a month.
            double remainder = BitConverter.Int64BitsToDouble(data.RecruitRemainderBits);
            // v1–5 already deducted all battle losses; never recreate them on import.
            int wounded = version < 6 ? 0 : data.Wounded;
            if (!(remainder >= 0 && remainder < 1) || data.Troops < 0 || data.Troops > 1_000_000 ||
                wounded < 0 || wounded > 1_000_000 - data.Troops ||
                data.Science < 0 || data.BuildCount < 0 || data.Message == null ||
                data.FoodRecovery < 0 || data.FoodRecovery > (data.FoodShort ? 1 : 0) ||
                data.GoldRecovery < 0 || data.GoldRecovery > (data.GoldShort ? 1 : 0))
                throw new InvalidDataException("存档资源、兵力或短缺状态无效");
            if (data.Levels?.Length != size || data.Farms?.Length != size ||
                data.Technologies?.Length != (version < 4 ? 2 : technologies.Length) ||
                data.People == null || data.People.Length < Population || data.People.Length > 100_000)
                throw new InvalidDataException("存档建筑、科技或人口数据不完整");

            // v1–3 只保存前两项。旧档不补发额外研究，旧建筑仍按原上限核对。
            data.Technologies.CopyTo(technologies, 0);
            for (int id = 0; id < technologies.Length; id++)
                if (Researched(id) && !HasPrerequisites(id))
                    throw new InvalidDataException("存档科技缺少前置");

            int built = 0;
            for (int id = 0; id < size; id++)
            {
                int level = data.Levels[id];
                if (level < levels[id] || level > (version < 4 ? (id < 4 ? 1 : 2) : id == 0 ? 1 : MaxLevel) ||
                    ((id < 7 || level == 0) && data.Farms[id] != farms[id]) ||
                    (!OpenLand(id) && level != 0))
                    throw new InvalidDataException("存档地块状态或建筑等级无效");
                for (int grade = 2; grade <= level; grade++)
                    if (!Researched(RequiredTech(id, data.Farms[id], grade)))
                        throw new InvalidDataException("存档建筑缺少逐级研究");
                built += level - levels[id];
            }
            // v1～v4 没有助手所，不补建、不扣金，也不改原岗位。
            if (version >= 5)
            {
                if (data.AideLevels?.Length != aideLevels.Length)
                    throw new InvalidDataException("助手所数据缺失");
                for (int i=0; i<aideLevels.Length; i++)
                {
                    int grade=data.AideLevels[i];
                    if (grade<0 || grade>data.Levels[i+1])
                        throw new InvalidDataException("助手所超过主体等级");
                    aideLevels[i]=grade;
                    built+=grade;
                }
            }
            if (data.BuildCount < built) throw new InvalidDataException("存档建设次数无效");
            data.Levels.CopyTo(levels, 0);
            data.Farms.CopyTo(farms, 0);

            people.Clear();
            var workers = new int[levels.Length];
            var aides = new int[aideLevels.Length];
            foreach (var p in data.People)
            {
                if (p.Class < 0 || p.Class > 2 || p.Site < -1 || p.Site >= size ||
                    (p.Site >= 0 && (!p.Housed || Level(p.Site) == 0 || (!IsAide(p.Site,p.Class) && !Qualified(JobOf(p.Site), p.Class)))))
                    throw new InvalidDataException("存档领民阶层或派工无效");
                int site = p.Site;
                if (IsAide(site,p.Class))
                {
                    if (++aides[site-1]>AideLevel(site)) throw new InvalidDataException("助手所未建或人员超额");
                }
                else if (site >= 0)
                {
                    int oldLimit = JobOf(site) switch { 0 => 4, 1 => 2, _ => 1 };
                    int count = ++workers[site];
                    if (count > (legacy ? oldLimit : Capacity(site)))
                        throw new InvalidDataException("存档岗位超额");
                    // v1 按入庄顺序留在原栋，只把超出新容量的工人退回闲置。
                    if (count > Capacity(site)) site = -1;
                }
                people.Add(new Person { Class = p.Class, Site = site, Housed = p.Housed });
            }
            if (HousingUsed > HousingCap) throw new InvalidDataException("存档入住人数超出住房容量");
            Year = data.Year; Month = data.Month;
            Food = data.Food; Gold = data.Gold; Science = data.Science; Troops = data.Troops;
            Wounded = wounded;
            recruitRemainder = remainder;
            grain.Active = data.FoodShort; grain.Recovery = data.FoodRecovery;
            treasury.Active = data.GoldShort; treasury.Recovery = data.GoldRecovery;
            BuildCount = data.BuildCount;
            Message = data.Message;
        }
    }
}
