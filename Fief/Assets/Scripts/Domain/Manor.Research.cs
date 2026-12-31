using System;
using System.Collections.Generic;

namespace Fief
{
    // Code 是策划编号。存档只用数组索引，旧版 0～16 不重排。
    public sealed class Tech
    {
        public const int Fields = 0, Timber = 1, Market = 2, Irrigation = 3, Escort = 4,
            Stone = 5, Granary = 6, Weights = 7, Camp = 8, Shields = 9, Scouts = 10,
            Supply = 11, Assault = 12, Guides = 13, Muster = 14, Screen = 15, Survey = 16,
            Despot = 17, Freemen = 18, Abolition = 19, Reform = 20, Lime = 21,
            WinterSeed = 22, Caravan = 23, Scribes = 24, Charter = 25, Taxes = 26, Demesne = 27,
            Academy = 28, Guild = 29, Fortify = 30, Medicine = 31, Knights = 32, Audit = 33,
            Wedge = 34, Contract = 35, Train = 36, Tutors = 37, Rotation = 38, Recovery = 39;

        public readonly string Code, Name, Summary, Detail, Unavailable;
        public readonly int Cost;
        public readonly bool AnyTwo;
        public static bool UnlocksBuilding(int id) => id is Fields or Timber or Market or Irrigation or Escort or Stone or Camp or Supply;
        public readonly IReadOnlyList<int> Needs, Excludes;
        public int RequiredCount => AnyTwo ? 2 : Needs.Count;

        Tech(string code, string name, int cost, string summary, string detail,
             int[] needs=null, string unavailable="", int[] excludes=null, bool anyTwo=false)
        {
            Code = code;
            Name = name;
            Cost = cost;
            Summary = summary;
            Detail = detail;
            Needs = Array.AsReadOnly(needs ?? Array.Empty<int>());
            Unavailable = unavailable;
            Excludes = Array.AsReadOnly(excludes ?? Array.Empty<int>());
            AnyTwo = anyTwo;
        }

        static readonly Tech[] nodes =
        {
            new("E1","田垄改良", 6, "农田Ⅱ  +1 岗  +1 粮/岗", "解锁农田Ⅱ\n主岗数 +1，每岗基础粮食产量 +1"),
            new("E3","木构工艺", 6, "主堡Ⅱ · 住宅Ⅱ · 天文台Ⅱ", "解锁主堡Ⅱ：升级时贵族 +1\n解锁住宅Ⅱ：住房空间 +6\n解锁天文台Ⅱ：主岗数 +1，每岗科技点 +1"),
            new("E2","集市特许", 6, "交易所Ⅱ  +1 岗  +2 金/岗", "解锁交易所Ⅱ\n主岗数 +1，每岗基础金币收入 +2"),
            new("E4","灌溉渠", 12, "农田Ⅲ  +1 岗  +1 粮/岗", "解锁农田Ⅲ\n主岗数 +1，每岗基础粮食产量 +1", new[] { Fields }),
            new("E5","商路护卫", 12, "交易所Ⅲ  +1 岗  +1 金/岗", "解锁交易所Ⅲ\n主岗数 +1，每岗基础金币收入 +1", new[] { Market, Scouts }),
            new("E6","石砌营造", 12, "主堡Ⅲ · 住宅Ⅲ · 天文台Ⅲ", "解锁主堡Ⅲ：升级时贵族 +1\n解锁住宅Ⅲ：住房空间 +9\n解锁天文台Ⅲ：主岗数 +1，每岗科技点 +1", new[] { Timber }),
            new("E11","公仓保藏", 9, "每 10 人  口粮 −1", "总人口每满 10 人，月耗粮 −1\n每月最多节省 6 粮", new[] { Fields }),
            new("E12","市集衡准", 9, "经商满 2 人  +1 金/月", "交易所主岗满 2 人，每月金币收入 +1", new[] { Market }),

            new("M1","营地规划", 6, "常规军容量 +10  ·  兵营Ⅱ", "研究后常规军容量 +10\n解锁兵营Ⅱ：主岗数 +1，容量再 +10"),
            new("M2","盾阵", 6, "防守承伤 −10%", "防守时，所受军力伤害 −10%"),
            new("M3","斥候训练", 6, "齐射预警 +1 秒", "敌军齐射预警时长 +1 秒\n佣兵站Ⅱ待佣兵系统开放"),
            new("M4","军需转运", 12, "兵营Ⅲ  ·  容量 +10", "解锁兵营Ⅲ：常规军容量 +10\n主岗数 +1，每岗训练人数 +1", new[] { Camp, Fields }),
            new("M5","合击训练", 12, "进攻伤害 +10%", "进攻时，造成的军力伤害 +10%", new[] { Shields }),
            new("M12","山地向导", 9, "内圈初始军力 +10%", "进攻西林、南原、东岸时，初始军力 +10%", new[] { Scouts }),
            new("M10","点兵册", 9, "在册不足半编  补兵 +2", "在册兵力低于容量的 50% 时\n每月补兵 +2，额外补兵不超容量", new[] { Camp }),
            new("M11","散兵掩护", 9, "奇袭承伤 −8%", "奇袭时，所受军力伤害 −8%", new[] { Shields }),
            new("M15","领界测绘", 15, "外圈初始军力 +12%", "进攻外圈六位领主时，初始军力 +12%", new[] { Guides, Supply }),

            new("E7","加强专制",24,"入住贵族  +3 金/人","每名已入住贵族，每月庄租 +3 金",
                new[] { Irrigation, Escort, Stone }, "经济制度待开放", new[] { Freemen, Abolition, Academy }, anyTwo:true),
            new("E8","扶持自由民",24,"在岗自由民  +1 金/人","每名在岗自由民，月收入 +1 金",
                new[] { Irrigation, Escort, Stone }, "经济制度待开放", new[] { Despot, Demesne }, anyTwo:true),
            new("E9","废除农奴制",24,"农奴转自由民  +1 粮/岗","全体农奴转为自由民，需足够住房\n农田每岗产量 +1 粮",
                new[] { Freemen }, "经济制度待开放", new[] { Despot, Demesne }),
            new("E10","身份改革",12,"农奴 → 自由民","解锁农奴晋升自由民",
                new[] { Market }, "阶层转化待开放"),
            new("E13","石灰烧制",9,"新建住宅 −15%","新建住宅费用 −15%，至少省 1 金", new[] { Timber }),
            new("E14","耐寒麦种",15,"霜损最多 −2 粮/岗","严冬期间，每个在岗农田岗位\n每月最多抵消 2 粮霜损", new[] { Granary, Irrigation }),
            new("E15","驿站商队",15,"首笔购粮 +10%","每月首笔对外购粮 +10%\n最多额外获得 5 粮", new[] { Weights, Escort }),
            new("E16","学士抄本",15,"天文台 +1 科技点/月","有贵族在岗的天文台\n每月额外产出 1 科技点", new[] { Lime, Stone }),
            new("E17","领民契书",12,"晋升费用 −1 金/人","每月前 3 名农奴晋升各少付 1 金\n废奴后，每月首位新入住自由民 +1 金",
                new[] { Reform }, "阶层转化待开放"),
            new("E18","封邑账房",18,"每 10 金附庸税 +1 金","每月附庸税每满 10 金，收入 +1 金\n每月最多增加 6 金",
                new[] { Weights, Supply }, "附庸税收待开放"),
            new("E19","领主直辖田",24,"贵族增产  +1 粮/岗","每名已入住贵族支援 2 名农夫\n每名受援农夫产粮 +1",
                new[] { Despot, Granary }, "经济制度待开放", new[] { Freemen, Abolition, Academy }),
            new("E20","行会学舍",24,"每 4 人 +1 科技点","每 4 名在岗自由民，月科技点 +1\n每月最多增加 3 点",
                new[] { Freemen, Weights }, "经济制度待开放", new[] { Despot, Demesne }),

            new("M6","佣兵行会",12,"佣兵站Ⅲ","解锁佣兵站Ⅲ", new[] { Scouts }, "佣兵站待开放"),
            new("M7","本土设防",24,"守庄初始军力 +20%","保卫主庄园时，初始军力 +20%",
                new[] { Supply, Assault, Guild }, excludes:new[] { Medicine, Recovery }, anyTwo:true),
            new("M8","战地救护",24,"战后伤亡 −20%","战后我方总伤亡 −20%\n永久锁定本土设防与城门轮防",
                new[] { Supply, Assault, Guild }, excludes:new[] { Fortify, Rotation }, anyTwo:true),
            new("M9","骑士册封",12,"自由民 ↔ 贵族","解锁自由民晋升贵族及贵族退阶",
                new[] { Camp, Reform }, "阶层转化待开放"),
            new("M13","军饷稽核",15,"容量内军费 −10%","容量内常规军费 −10%", new[] { Muster, Market }),
            new("M14","破阵楔形",15,"敌军力 <50%  进攻 +8%","敌军军力低于初始值的 50% 时\n进攻伤害额外 +8%", new[] { Screen, Assault }),
            new("M16","短契议价",12,"佣兵报价 −10%","新签佣兵合同报价 −10%",
                new[] { Guild }, "佣兵雇用待开放"),
            new("M17","行军辎车",18,"远征初始军力 +10%","世界地图主动远征时\n初始军力 +10%",
                new[] { Supply, Granary }, "世界地图远征待开放"),
            new("M18","骑士教导队",18,"贵族驻营  补兵 +1","上月末有贵族驻守的兵营各补兵 +1\n最多 +3，不超过容量",
                new[] { Knights, Muster }, "骑士册封待开放"),
            new("M19","城门轮防",24,"守庄军力回复 8%","守庄时军力首次跌破一半且未溃退\n恢复初始军力的 8%",
                new[] { Fortify, Screen }, excludes:new[] { Medicine, Recovery }),
            new("M20","战后收容",24,"阵亡率 −20%","阵亡率 −20%，获救者转为伤兵\n胜／撤／败：20%／40%／60%",
                new[] { Medicine, Muster }, excludes:new[] { Fortify, Rotation })
        };

        // Route 为零进度时的参考顺序；局内面板和计价使用 Manor.ResearchRoute。
        public IReadOnlyList<int> Route { get; private set; }
        public IReadOnlyList<int> LeadsTo { get; private set; }
        static Tech()
        {
            for (int i=0; i<nodes.Length; i++)
            {
                nodes[i].Route = Plan(i,null);
                var next = new List<int>();
                for (int child=0; child<nodes.Length; child++)
                    foreach (int parent in nodes[child].Needs)
                        if (parent==i) next.Add(child);
                nodes[i].LeadsTo = next.AsReadOnly();
            }
        }

        // V0.5 每条路径至多经过一处三选二。比较完整路线而非单项成本，
        // 因为深化节点与前置可能共用一项科技。优先绕开未开放的佣兵站。
        internal static IReadOnlyList<int> Plan(int target,bool[] known)
        {
            List<int> best = null;
            int leastLocked = int.MaxValue, leastCost = int.MaxValue;
            for (int omit=2; omit>=0; omit--)
            {
                var steps = new List<int>();
                bool hasChoice = AddStep(target,steps,known,omit);
                if (!hasChoice) return steps.AsReadOnly();
                int locked=0, cost=0;
                foreach (int step in steps)
                {
                    if (known!=null && known[step]) continue;
                    if (nodes[step].Unavailable.Length!=0) locked++;
                    cost += nodes[step].Cost;
                }
                if (locked<leastLocked || (locked==leastLocked && cost<leastCost))
                {
                    best=steps;
                    leastLocked=locked;
                    leastCost=cost;
                }
            }
            return best.AsReadOnly();
        }

        static bool AddStep(int id,List<int> steps,bool[] known,int omit)
        {
            if (steps.Contains(id)) return false;
            var node=nodes[id];
            bool choice=node.AnyTwo;
            for (int i=0;i<node.Needs.Count;i++)
            {
                if (node.AnyTwo && i==omit) continue;
                int p=node.Needs[i];
                // 越级授予只取得目标，不能把未学前置补进后续研究账单。
                if (known!=null && known[id] && !known[p]) continue;
                choice |= AddStep(p,steps,known,omit);
            }
            steps.Add(id);
            return choice;
        }

        public static int Count => nodes.Length;
        public static Tech At(int id) => nodes[id];
        public static bool Military(int id) => id>=0 && id<nodes.Length && nodes[id].Code[0]=='M';
    }

    public sealed partial class Manor
    {
        readonly bool[] technologies = new bool[Tech.Count];
        public bool WinterPassed { get; internal set; }
        public bool Researched(int id) => id >= 0 && id < technologies.Length && technologies[id];
        public int TechCost(int id) => Tech.At(id).Cost;

        public bool HasPrerequisites(int id)
        {
            var node=Tech.At(id);
            int learned=0;
            for (int i=0;i<node.Needs.Count;i++)
                if (Researched(node.Needs[i])) learned++;
            return learned>=node.RequiredCount;
        }

        int ExcludedBy(int id)
        {
            var bans=Tech.At(id).Excludes;
            for (int i=0;i<bans.Count;i++)
                if (Researched(bans[i])) return bans[i];
            return -1;
        }

        public bool IsExcluded(int id) => ExcludedBy(id)>=0;

        // 与预算、前置分开，待开放和永久互斥的项目可查阅但不会消耗点数。
        public string ResearchLock(int id)
        {
            if (id<0 || id>=technologies.Length) return "没有这项研究";
            if (Researched(id)) return "";
            int conflict=ExcludedBy(id);
            if (conflict>=0) return "已选择「"+Tech.At(conflict).Name+"」";
            if (id==Tech.WinterSeed && (WinterPassed || Year>1)) return "严冬已结束";
            return Tech.At(id).Unavailable;
        }

        public bool CanResearch(int id) => !Researched(id) && ResearchLock(id).Length==0 &&
            Science>=TechCost(id) && HasPrerequisites(id);

        public bool NeedsResearch
        {
            get
            {
                for (int id=0;id<technologies.Length;id++)
                    if (!Researched(id) && ResearchLock(id).Length==0) return true;
                return false;
            }
        }

        public int AvailableResearch
        {
            get
            {
                int count = 0;
                for (int id = 0; id < technologies.Length; id++) if (CanResearch(id)) count++;
                return count;
            }
        }

        // IMGUI 每帧会查询多次；事件授予、研究或读入旧档后按实际进度重算。
        readonly bool[] routeSnapshot = new bool[Tech.Count];
        readonly IReadOnlyList<int>[] routes = new IReadOnlyList<int>[Tech.Count];
        public IReadOnlyList<int> ResearchRoute(int id)
        {
            for (int i=0;i<technologies.Length;i++)
            {
                if (routeSnapshot[i]==technologies[i]) continue;
                technologies.CopyTo(routeSnapshot,0);
                Array.Clear(routes,0,routes.Length);
                break;
            }
            return routes[id] ??= Tech.Plan(id,technologies);
        }

        public int PathCost(int id)
        {
            var steps = ResearchRoute(id);
            int total = 0;
            for (int i=0; i<steps.Count; i++)
                if (!Researched(steps[i])) total += TechCost(steps[i]);
            return total;
        }

        // 按当前库存及给定的月产估算，不预支月结，也不实际研究。
        public int? ResearchMonths(int target, int monthly)
        {
            if (ResearchLock(target).Length!=0) return null;
            int gap = PathCost(target) - Science;
            if (gap <= 0) return 0;
            if (monthly <= 0) return null;
            return 1 + (gap-1)/monthly;
        }

        public string ResearchReason(int id)
        {
            if (Researched(id)) return "已完成研究";
            string unavailable=ResearchLock(id);
            if (unavailable.Length!=0) return unavailable;
            var node=Tech.At(id);
            if (!HasPrerequisites(id))
            {
                if (node.AnyTwo) return "须掌握任意两项进阶前置";
                string missing = "";
                foreach (int parent in node.Needs)
                    if (!Researched(parent)) missing += (missing == "" ? "" : "、") + Tech.At(parent).Name;
                return "先研究" + missing;
            }
            if (Science < TechCost(id)) return $"还差 {TechCost(id) - Science} 科技点";
            return "";
        }

        public bool Research(int id) => Research(id,false);
        public bool Research(int id,bool confirmed)
        {
            if (!CanResearch(id)) return Reject(ResearchReason(id));
            if (id==Tech.Medicine && !confirmed) return Reject("请确认永久锁定本土设防与城门轮防");
            if (id==Tech.Fortify && !confirmed) return Reject("请确认永久锁定战地救护与战后收容");
            Science -= TechCost(id);
            technologies[id] = true;
            Message = $"掌握「{Tech.At(id).Name}」  ·  花费 {TechCost(id)} 点，剩余 {Science} 点";
            return true;
        }
    }
}
