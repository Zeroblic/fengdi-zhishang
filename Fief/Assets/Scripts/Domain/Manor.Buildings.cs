using B = Fief.TrialBalance;

namespace Fief
{
    public sealed partial class Manor
    {
        public const int EastBank = 10;
        static readonly string[] Names =
        {
            "主堡", "天文台", "兵营", "交易所", "普通田", "西住宅", "东住宅", "新住宅", "南田", "肥沃田", "东岸田"
        };
        readonly int[] levels = InitialLevels();
        readonly bool[] farms = InitialUse();
        // 特产田仍占农田岗位，单独保存品种，不改变旧地块的用途或工人。
        int cropMask;
        public bool IsCashCrop(int site) => site >= EastBank && site <= District.LastSite &&
            (cropMask & (1 << site)) != 0;
        internal int LordRank { get; set; }
        internal int LegacyKeep { get; set; }
        static int[] InitialLevels()
        {
            var result=new int[District.LastSite+1];
            for(int i=0;i<=6;i++) result[i]=1;
            return result;
        }
        static bool[] InitialUse()
        {
            var result=new bool[District.LastSite+1];
            result[4]=true;
            for(int i=8;i<result.Length;i++) result[i]=true;
            return result;
        }

        string OutlyingName(int id)
        {
            District area=District.OfSite(id);
            string suffix=area.Plots==1?"":id==area.Site?"甲":"乙";
            return area.ShortName+(IsCashCrop(id)?"商田":farms[id]?"田":"住宅")+suffix;
        }
        public string SiteName(int id) => id switch
        {
            Ford => FordName,
            >= EastBank => OutlyingName(id),
            7 when farms[id] => "新田",
            8 when !farms[id] => "南住宅",
            9 when !farms[id] => "河畔住宅",
            _ => Names[id]
        };
        public int Level(int id) => id == Ford ? (FordOpen ? 1 : 0) : levels[id];
        public int BuildCount { get; private set; }
        public const int MaxLevel = 3;
        public static string Grade(int level) => level switch { 1 => "Ⅰ", 2 => "Ⅱ", 3 => "Ⅲ", _ => "" };

        // 研究只决定是否可以付费升下一级。同一张表用于读取存档。
        static int RequiredTech(int id, bool farm, int target) => id switch
        {
            0 => -1, // 主堡施工只看爵位和金币
            2 => target == 2 ? Tech.Camp : Tech.Supply,
            3 => target == 2 ? Tech.Market : Tech.Escort,
            _ when farm => target == 2 ? Tech.Fields : Tech.Irrigation,
            _ => target == 2 ? Tech.Timber : Tech.Stone
        };

        public int UpgradeTech(int id) => id >= 0 && id < levels.Length && Level(id) > 0 && Level(id) < MaxLevel
            ? RequiredTech(id, farms[id], Level(id) + 1) : -1;

        // 先选能直接升级的建筑。若先学了Ⅲ级而尚无Ⅱ级建筑，仍须从Ⅰ级升起。
        public int UpgradeDestination(int tech, int preferred)
        {
            if (!Tech.UnlocksBuilding(tech)) return -1;
            if (preferred>=0 && UpgradeTech(preferred)==tech) return preferred;
            int fallback=-1;
            for (int site=1; site<levels.Length; site++)
            {
                if (UpgradeTech(site)==tech) return site;
                if (Level(site)==1 && RequiredTech(site,farms[site],3)==tech && (fallback<0 || site==preferred))
                    fallback=site;
            }
            return fallback;
        }

        // 住宅返回住房空间；生产设施返回可用岗位。主堡不提供工作岗位。
        public int Capacity(int id)
        {
            if (Level(id) == 0) return 0;
            return id switch
            {
                Ford => FordLimit,
                1 or 2 => Level(id),
                3 => B.MarketJobs + Level(id) - 1,
                >= 4 when farms[id] => B.FieldJobs + Level(id) - 1,
                >= 4 => Level(id) switch { 1 => B.House, 2 => B.LargeHouse, _ => B.ManorHouse },
                _ => 0
            };
        }

        public int Yield(int id)
        {
            if (id == Ford) return 0;
            int level = Level(id);
            if (level == 0) return 0;
            return id switch
            {
                1 => B.Study + level - 1,
                2 => level == 3 ? 3 : B.Training,
                3 => level switch { 1 => B.Market, 2 => 7, _ => 8 },
                _ when farms[id] => (level == 1 ? B.Field : B.ImprovedField + level - 2) + FarmBonus(id)
                    - (IsCashCrop(id) ? B.CropGrainCost : 0),
                _ => 0
            };
        }

        // 只减住宅。石灰烧制管新建、河谷工尺管升级；优惠额向下取整，至少省 1 金。
        static int HousePrice(int price) =>
            System.Math.Max(1, price - System.Math.Max(1, price * 15 / 100));

        public int Cost(int id, bool? farm = null)
        {
            if (id < 0 || id >= levels.Length || Level(id) >= MaxLevel) return 0;
            if (Level(id) == 0) return !(farm ?? farms[id]) && Researched(Tech.Lime)
                ? HousePrice(B.NewSiteCost) : B.NewSiteCost;
            return UpgradePrice(id, Level(id)+1);
        }

        // 仅估算选中这栋到目标等级的实际施工支出，不包含科技或助手所。
        public int UpgradeBudget(int site, int tech)
        {
            if (site<=0 || site>=levels.Length || Level(site)==0) return 0;
            int total=0;
            for (int grade=Level(site)+1; grade<=MaxLevel; grade++)
            {
                total+=UpgradePrice(site,grade);
                if (RequiredTech(site,farms[site],grade)==tech) return total;
            }
            return 0;
        }

        int UpgradePrice(int id, int target)
        {
            bool second = target == 2;
            int price = id switch
            {
                0 => second ? B.KeepSecond : B.KeepThird,
                1 => second ? B.StudySecond : B.StudyThird,
                2 => second ? B.CampSecond : B.CampThird,
                3 => second ? B.MarketSecond : B.MarketThird,
                _ when farms[id] => second ? B.FieldUpgrade : B.FieldThird,
                _ => second ? B.HouseUpgrade : B.HouseThird
            };
            return id >= 5 && !farms[id] && HasEventTech(5) ? HousePrice(price) : price;
        }

        public string BuildReason(int id, bool? farm = null)
        {
            if (id < 0 || id >= levels.Length) return "本次试玩未开放此处升级";
            if (!OpenLand(id)) return "先收复" + District.OfSite(id).Name;
            if (Level(id) >= MaxLevel) return "已达试玩最高级";
            if (id == 0 && LordRank < Level(0)) return $"需晋升{NobleTitle.Name(Level(0))}";
            int tech = UpgradeTech(id);
            if (tech >= 0 && !Researched(tech)) return "先研究「" + Tech.At(tech).Name + "」";
            int price = Cost(id, farm);
            if (Gold < price) return $"还差 {price - Gold} 金";
            return "";
        }
        public bool CanBuild(int id, bool? farm = null) => BuildReason(id, farm).Length == 0;

        public bool Build(int id, bool farm, bool cashCrop = false)
        {
            if (id < 7 || id > District.LastSite || Level(id) != 0) return Reject("只能在空地上选择建筑");
            if (cashCrop && (!farm || id < EastBank)) return Reject("仅收复的领地可建商田");
            string reason = BuildReason(id, farm);
            if (reason != "") return Reject(reason);
            farms[id] = farm;
            if (cashCrop) cropMask |= 1 << id;
            return Build(id);
        }

        public bool Build(int id)
        {
            string reason = BuildReason(id);
            if (reason != "") return Reject(reason);
            int cost = Cost(id), housed = Housed, harvest = Harvest;
            Gold -= cost;
            levels[id]++;
            BuildCount++;
            Message = SiteName(id) + (Level(id) == 1 ? "建成" : $"升至{Grade(Level(id))}级") + $"，支付 {cost} 金";
            // 升堡奖励按到达顺序排在末尾。只在本次施工成功时发放，不挂在等级读取上。
            if (id == 0) AddPeople(0, 0, 1);
            if (JobOf(id) < 0) HouseQueue();
            if (id == 0) Message += "，贵族 +1" + (people[^1].Housed ? "，已入住，等待派工" : "，暂住帐篷等房");
            else if (Housed > housed) Message += $"，新入住 {Housed - housed} 人";
            if (Harvest != harvest) Message += $"，预计收成 {harvest} → {Harvest}";
            return true;
        }

        public int Displaced(int id)
        {
            if (id < 7 || id > District.LastSite || farms[id] || Level(id) == 0) return 0;
            return KeepResidents(HousingCap - Capacity(id), false);
        }

        // 仅拆住宅按阶层优先保留原住户；同阶按到达顺序。
        // 演示约定：剩余空间不足以容纳当前人时跳过，继续检查下一位。
        int KeepResidents(int space, bool apply)
        {
            int displaced = 0;
            for (int c = 2; c >= 0; c--)
                foreach (var p in people)
                {
                    if (!p.Housed || p.Class != c) continue;
                    if (space >= B.Space[c])
                    {
                        space -= B.Space[c];
                        continue;
                    }
                    displaced++;
                    if (!apply) continue;
                    p.Housed = false;
                    p.Site = -1;
                }
            return displaced;
        }

        public bool Demolish(int id)
        {
            if (id < 7 || id > District.LastSite || Level(id) == 0) return Reject("只能拆除本次试玩中新建的建筑");
            string name = SiteName(id);
            int displaced = 0;
            levels[id] = 0;
            if (farms[id])
            {
                foreach (var p in people)
                {
                    if (p.Site != id) continue;
                    p.Site = -1;
                }
            }
            else
            {
                displaced = KeepResidents(HousingCap, true);
                HouseQueue();
            }
            cropMask &= ~(1 << id);
            farms[id] = id != 7;
            Message = $"拆除{name}，不返还金币";
            if (displaced > 0) Message += $"，{displaced} 人移入帐篷";
            return true;
        }
    }
}
