using B = Fief.TrialBalance;

namespace Fief
{
    public sealed partial class Manor
    {
        static readonly string[] Names =
        {
            "主堡", "天文台", "兵营", "交易所", "普通田", "西住宅", "东住宅", "新住宅", "南田", "肥沃田"
        };
        static readonly string[] Technologies = { "田垄改良", "木构工艺" };
        readonly int[] levels = { 1, 1, 1, 1, 1, 1, 1, 0, 0, 0 };
        readonly bool[] technologies = new bool[2];
        // 7、8、9 是固定位置，空地上只记录界面默认推荐，不锁定建筑种类。
        readonly bool[] farms = { false, false, false, false, true, false, false, false, true, true };

        public string SiteName(int id) => id switch
        {
            7 when farms[id] => "新田",
            8 when !farms[id] => "南住宅",
            9 when !farms[id] => "河畔住宅",
            _ => Names[id]
        };
        public int Level(int id) => levels[id];
        public int BuildCount { get; private set; }
        public bool Researched(int j) => technologies[j];
        public int TechCost(int j) => j == 0 ? B.FieldTech : B.HouseTech;
        public string ResearchReason(int j)
        {
            if (j < 0 || j >= technologies.Length) return "没有这项研究";
            if (Researched(j)) return "已完成研究";
            if (Science < TechCost(j)) return $"还差 {TechCost(j) - Science} 科技点";
            return "";
        }
        public bool CanResearch(int j) => ResearchReason(j).Length == 0;
        public bool Research(int j)
        {
            string reason = ResearchReason(j);
            if (reason != "") return Reject(reason);
            Science -= TechCost(j);
            technologies[j] = true;
            Message = Technologies[j] + "完成，可花金币升级" + (j == 0 ? "农田" : "住宅");
            return true;
        }

        // 住宅返回住房空间；生产设施返回可用岗位。主堡不提供工作岗位。
        public int Capacity(int id)
        {
            if (Level(id) == 0) return 0;
            return id switch
            {
                1 or 2 => 1,
                3 => B.MarketJobs,
                4 or 5 or 6 or 7 or 8 or 9 => farms[id] ? B.FieldJobs : Level(id) == 1 ? B.House : B.LargeHouse,
                _ => 0
            };
        }

        public int Yield(int id)
        {
            if (Level(id) == 0) return 0;
            return id switch
            {
                1 => B.Study,
                2 => B.Training,
                3 => B.Market,
                _ when farms[id] => (Level(id) == 1 ? B.Field : B.ImprovedField) + (id == 9 ? B.Fertility : 0),
                _ => 0
            };
        }

        public int Cost(int id)
        {
            if (id < 4 || Level(id) >= 2) return 0;
            if (Level(id) == 0) return B.NewSiteCost;
            return JobOf(id) == 0 ? B.FieldUpgrade : B.HouseUpgrade;
        }

        public string BuildReason(int id)
        {
            if (id < 4 || id >= levels.Length) return "本次试玩未开放此处升级";
            if (Level(id) >= 2) return "已达试玩最高级";
            int tech = JobOf(id) == 0 ? 0 : 1;
            if (Level(id) == 1 && !Researched(tech)) return "先在天文台研究" + Technologies[tech];
            if (Gold < Cost(id)) return $"还差 {Cost(id) - Gold} 金";
            return "";
        }
        public bool CanBuild(int id) => BuildReason(id).Length == 0;

        public bool Build(int id, bool farm)
        {
            if (id < 7 || id > 9 || Level(id) != 0) return Reject("只能在空地上选择建筑");
            string reason = BuildReason(id);
            if (reason != "") return Reject(reason);
            farms[id] = farm;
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
            Message = SiteName(id) + (Level(id) == 1 ? "建成" : "升至Ⅱ级") + $"，支付 {cost} 金";
            if (JobOf(id) == 0)
            {
                if (Level(id) == 2) ReassignUpgraded(id);
                int moved = Improve(0);
                if (moved > 0) Message += $"，{moved} 人转入高产田";
            }
            else HouseQueue();
            if (Auto) FillIdle();
            if (Housed > housed) Message += $"，新入住 {Housed - housed} 人";
            if (Harvest != harvest) Message += $"，预计收成 {harvest} → {Harvest}";
            return true;
        }

        public int Displaced(int id)
        {
            if (id < 7 || id > 9 || farms[id] || Level(id) == 0) return 0;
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
                    p.Locked = false;
                }
            return displaced;
        }

        public bool Demolish(int id)
        {
            if (id < 7 || id > 9 || Level(id) == 0) return Reject("只能拆除本次试玩中新建的建筑");
            string name = SiteName(id);
            int displaced = 0;
            levels[id] = 0;
            if (farms[id])
            {
                foreach (var p in people)
                {
                    if (p.Site != id) continue;
                    p.Site = -1;
                    p.Locked = false;
                }
            }
            else
            {
                displaced = KeepResidents(HousingCap, true);
                HouseQueue();
                Improve(0);
            }
            farms[id] = id != 7;
            if (Auto) FillIdle();
            Message = $"拆除{name}，不返还金币";
            if (displaced > 0) Message += $"，{displaced} 人移入帐篷";
            return true;
        }

        // 升级只重分本栋原工作人员，独立于自动补缺开关；其余在岗者只做同资源高产换岗。
        void ReassignUpgraded(int id)
        {
            var original = people.FindAll(p => p.Site == id);
            foreach (var p in original)
            {
                p.Site = -1;
                p.Locked = false;
            }
            foreach (var p in original)
            {
                for (int pass = 0; pass < 2 && p.Site < 0; pass++)
                    foreach (int j in TieOrder)
                    {
                        if (high[j] != (pass == 0) || !Qualified(j, p.Class)) continue;
                        p.Site = BestSite(j);
                        if (p.Site >= 0) break;
                    }
            }
        }
    }
}
