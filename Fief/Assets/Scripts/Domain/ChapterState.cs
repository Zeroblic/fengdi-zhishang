using System;
using System.IO;

namespace Fief
{
    // Plain data only. Never serialize UI objects, Random internals or a running battle.
    [Serializable]
    public sealed class ChapterState
    {
        public int Seed, DecisionDraws, CombatDraws, TechNotices;
        public bool BattleGuideSeen;
        public bool SpringHarvested, LeveeRepaired;
        public int Turn, EventId, Crisis, Left, Labor, ShortMonths;
        public string News, RiverResult, WinterResult;
        public ManorState Manor;
        public TitleState Titles;
        public WorldState World;
        public bool IsJam;
        public JamState Jam;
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
        public int EventTechMask, CropMask, LegacyKeep;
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
                Seed = seed, TechNotices = TechNotices, DecisionDraws = decisions.Draws, CombatDraws = combat.Draws,
                BattleGuideSeen = BattleGuideSeen,
                SpringHarvested = SpringHarvested, LeveeRepaired = LeveeRepaired,
                Turn = Turn, EventId = EventId, Crisis = Crisis, Left = Left, Labor = Labor,
                ShortMonths = ShortMonths, News = News, RiverResult = RiverResult,
                WinterResult = WinterResult, Manor = M.Capture(), Titles = CaptureTitles(), World = IsJam ? new WorldState() : world.Copy(),
                IsJam = IsJam, Jam = jam?.Copy()
            };
        }

        public const int SaveVersion = 12;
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
                // 只在未处理的八月结算时抽一次；额外保留 v1 三月流民的随机序列位置。
                data.DecisionDraws > (version < 8 ? 2 : 1 + (turn+6)/12))
                throw new InvalidDataException("存档月份与章节进度不符");
            int workLimit = version < 11 ? 4 : WorkNeeded;
            if (version >= 11 && (data.TechNotices < 0 || data.TechNotices >= (1 << EventTech.Count)))
                throw new InvalidDataException("存档科技通知无效");
            bool validCrisis = data.Crisis switch
            {
                0 => data.Left == 0,
                1 => (turn == 2 || turn == 3) && data.Left == 4-turn && data.Labor < workLimit,
                2 => (turn == 8 || turn == 9) && data.Left == 10-turn,
                _ => false
            };
            bool august = version < 8 ? turn == 5 : turn % 12 == 5;
            if (!validCrisis || data.Labor < 0 || data.Labor > workLimit ||
                (data.EventId != 0 && data.EventId != (legacy && turn == 0 ? 1 : august ? 2 : 0)))
                throw new InvalidDataException("存档事件或危机进度无效");

            // 旧档无春耕履历，读档时不能从当前派工倒推。修堤则有付款、出工两种成功记录。
            bool canHaveLevee = turn >= 2 && data.Crisis != 1;
            bool repaired = version >= 8 ? data.LeveeRepaired :
                canHaveLevee && data.RiverResult.EndsWith("修复河堤", StringComparison.Ordinal);
            bool harvested = version >= 8 && data.SpringHarvested;
            if ((harvested && turn == 0) || (repaired && !canHaveLevee))
                throw new InvalidDataException("存档春耕或修堤进度无效");

            // Populate a separate instance. Loading must not replay decisions, rewards,
            // housing assignments, construction or settlement against the live game.
            var chapter = new Chapter(data.Seed)
            {
                Turn = turn, EventId = data.EventId == 1 ? 0 : data.EventId, Crisis = data.Crisis, Left = data.Left,
                BattleGuideSeen = data.BattleGuideSeen,
                SpringHarvested = harvested, LeveeRepaired = repaired,
                TechNotices = version >= 11 ? data.TechNotices : 0,
                // 旧档施工中保留部分进度，不因换算凭空完工；已付费或失守沿用原结果。
                Labor = version >= 11 ? data.Labor :
                    Math.Min((data.Labor + 1) / 2, data.Crisis == 1 ? WorkNeeded - 1 : WorkNeeded),
                ShortMonths = data.ShortMonths, News = data.EventId == 1 ? "三月已改为在地图购买农奴。" : data.News,
                RiverResult = data.RiverResult, WinterResult = data.WinterResult
            };
            chapter.M.LoadState(data.Manor, version);
            var m = chapter.M;
            m.WinterPassed = turn >= 10 || (turn >= 8 && data.Crisis != 2);
            if ((m.HasEventTech(1) && (!harvested || !m.Researched(Tech.Fields))) ||
                (m.HasEventTech(2) && (!repaired || !m.Researched(Tech.Irrigation))) ||
                (m.HasEventTech(4) && turn < 7) ||
                (m.HasEventTech(5) && m.Level(0) < 2))
                throw new InvalidDataException("存档事件科技缺少条件或授予目标");
            chapter.LoadTitles(data.Titles, version);
            if (m.Level(0) > Math.Max(chapter.Rank + 1, m.LegacyKeep))
                throw new InvalidDataException("主堡等级超过爵位许可");
            if (version >= 12 && data.IsJam) chapter.LoadJam(data.Jam);
            else chapter.LoadWorld(data.World, version);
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
            CropMask = cropMask, LegacyKeep = LegacyKeep,
            Levels = (int[])levels.Clone(), AideLevels = (int[])aideLevels.Clone(), Farms = (bool[])farms.Clone(),
            Technologies = (bool[])technologies.Clone(), EventTechMask = EventTechMask,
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
            int techCount = version < 4 ? 2 : version < 8 ? 17 : technologies.Length;
            if (data.Levels?.Length != size || data.Farms?.Length != size ||
                data.Technologies?.Length != techCount ||
                data.People == null || data.People.Length < Population || data.People.Length > 100_000)
                throw new InvalidDataException("存档建筑、科技或人口数据不完整");

            // v1–3 只保存前两项，v4–7 只保存前 17 项。迁移不补发研究或事件奖励。
            EventTechMask = version >= 8 ? data.EventTechMask : 0;
            int allowedEvents = version < 9 ? 0b011011 : 0b111111;
            if ((EventTechMask & ~allowedEvents) != 0)
                throw new InvalidDataException("存档包含未开放的事件科技");
            data.Technologies.CopyTo(technologies, 0);
            for (int id = 0; id < technologies.Length; id++)
            {
                if (!Researched(id)) continue;
                if (Tech.At(id).Unavailable.Length != 0 || IsExcluded(id) ||
                    (version < 9 && (id == Tech.Fortify || id == Tech.Rotation)))
                    throw new InvalidDataException("存档包含未开放或互斥的科技");
                // 水道图只授予灌溉渠，不替代农田Ⅱ的逐级施工条件。
                if (!HasPrerequisites(id) && !(id == Tech.Irrigation && HasEventTech(2)) &&
                    !(id == Tech.Supply && HasEventTech(3)))
                    throw new InvalidDataException("存档科技缺少前置");
            }

            // v6～10 的主堡由木构、石砌解锁。保留既有等级而不开放下一档。
            LegacyKeep = version < 11 ? (data.Levels[0] > 1 ? data.Levels[0] : 0) : data.LegacyKeep;
            if (LegacyKeep < 0 || LegacyKeep == 1 || LegacyKeep > data.Levels[0] ||
                (LegacyKeep >= 2 && !Researched(Tech.Timber)) || (LegacyKeep >= 3 && !Researched(Tech.Stone)))
                throw new InvalidDataException("存档旧堡记录无效");
            cropMask = version < 11 ? 0 : data.CropMask;
            if ((cropMask & ~((1 << (District.LastSite + 1)) - (1 << EastBank))) != 0)
                throw new InvalidDataException("商田不在外围领地");
            int built = 0;
            for (int id = 0; id < size; id++)
            {
                int level = data.Levels[id];
                // v6 直接保存主堡等级与同批领民，旧版主堡固定为Ⅰ；读档绝不重放升级。
                int limit = version < 4 ? (id < 4 ? 1 : 2) : (id == 0 && version < 6 ? 1 : MaxLevel);
                if (level < levels[id] || level > limit ||
                    ((id < 7 || level == 0) && data.Farms[id] != farms[id]) ||
                    (!OpenLand(id) && level != 0))
                    throw new InvalidDataException("存档地块状态或建筑等级无效");
                if (IsCashCrop(id) && (level == 0 || !data.Farms[id]))
                    throw new InvalidDataException("商田必须建在已收复的农田上");
                for (int grade = 2; id != 0 && grade <= level; grade++)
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
            int fordWorkers = 0;
            foreach (var p in data.People)
            {
                // Temporary assignments are not parcels. Chapter validates the
                // matching letter and time window once the world state is loaded.
                if (p.Site == Ford)
                {
                    if (version < 10 || !p.Housed || p.Class < 0 || p.Class > 2 ||
                        (LeveeOpen ? version < 11 : p.Class != 0) ||
                        ++fordWorkers > (LeveeOpen ? FordLimit : FordCapacity))
                        throw new InvalidDataException("存档临时工地派工无效");
                    people.Add(new Person { Class = p.Class, Site = Ford, Housed = true });
                    continue;
                }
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
            if (Level(0) > 1 && Count(2) < TrialBalance.Knights + Level(0) - 1)
                throw new InvalidDataException("存档缺少主堡升级带来的贵族");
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
