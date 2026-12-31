using System;
using System.Collections.Generic;

namespace Fief
{
    // 试玩节点。存档索引只能追加；0、1 沿用旧版的农田和住宅研究。
    public sealed class Tech
    {
        public const int Fields = 0, Timber = 1, Market = 2, Irrigation = 3, Escort = 4,
            Stone = 5, Granary = 6, Weights = 7, Camp = 8, Shields = 9, Scouts = 10,
            Supply = 11, Assault = 12, Guides = 13, Muster = 14, Screen = 15, Survey = 16;

        public readonly string Name, Summary, Detail;
        public readonly int Cost;
        public static bool UnlocksBuilding(int id) => id is Fields or Timber or Market or Irrigation or Escort or Stone or Camp or Supply;
        public readonly IReadOnlyList<int> Needs;

        Tech(string name, int cost, string summary, string detail, params int[] needs)
        {
            Name = name;
            Cost = cost;
            Summary = summary;
            Detail = detail;
            Needs = Array.AsReadOnly(needs);
        }

        static readonly Tech[] nodes =
        {
            new("田垄改良", 6, "农田Ⅱ  ·  每岗多收 1 粮", "农田升至Ⅱ级后多 1 岗。每岗多收 1 粮，新岗要自行派人。"),
            new("木构工艺", 6, "住宅、天文台 Ⅱ", "解锁住宅Ⅱ（13 空间）和天文台Ⅱ（每岗每月 4 科技点）。"),
            new("集市特许", 6, "交易所Ⅱ  ·  每岗 7 金", "交易所Ⅱ有 2 个主岗。每名商人每月赚 7 金，新增岗位要自行派人。"),
            new("灌溉渠", 12, "农田Ⅲ  ·  3 岗", "解锁农田Ⅲ。可派 3 人耕种，每人每月产 12 粮，另计沃土加成。", Fields),
            new("商路护卫", 12, "交易所Ⅲ  ·  每岗 8 金", "交易所Ⅲ有 3 个主岗。每名商人每月赚 8 金，新增岗位要自行派人。", Market, Scouts),
            new("石砌营造", 12, "住宅、天文台 Ⅲ", "解锁住宅Ⅲ（22 空间）和天文台Ⅲ（每岗每月 5 科技点）。", Timber),
            new("公仓保藏", 9, "每 10 人省 1 粮", "每 10 名领民每月节省 1 粮，最多节省 6 粮。帐篷人口也计入。", Fields),
            new("市集衡准", 9, "双人经商多收 1 金", "交易所至少有 2 人在主岗经商时，每月额外收入 1 金。助手不计入人数。", Market),

            new("营地规划", 6, "扩军、兵营 Ⅱ", "常规军容量立即增加 10 人。另可升级兵营至Ⅱ，提供 2 岗，每岗训练 2 人。"),
            new("盾阵", 6, "防守减伤 10%", "防守时所受军力伤害降低 10%，也能抵挡齐射。不影响进攻和奇袭。"),
            new("斥候训练", 6, "齐射提前 4 秒预警", "齐射预警从 3 秒延长到 4 秒，多留 1 秒切换防守。"),
            new("军需转运", 12, "兵营Ⅲ  ·  每岗练 3 人", "解锁兵营Ⅲ。可派 3 人驻营，每岗训练 3 人。军费与超编减速照常计算。", Camp, Fields),
            new("合击训练", 12, "进攻增伤 10%", "进攻造成的军力伤害提高 10%。不改变防守反击和奇袭的伤害。", Shields),
            new("山地向导", 9, "内圈初始军力 +10%", "攻打西部林地、南部荒地、东部丘陵时，初始军力提高 10%。不增加实兵。", Scouts),
            new("点兵册", 9, "低兵力额外补 2 人", "在册含伤兵。低于容量一半时额外补 2 人，不超容量。停补时无效。", Camp),
            new("散兵掩护", 9, "奇袭减伤 8%", "奇袭时所受军力伤害降低 8%，不改变奇袭成功率。", Shields),
            new("领界测绘", 15, "外圈初始军力 +12%", "对阵外围六位领主时，初始军力提高 12%。不与山地向导叠加。", Guides, Supply)
        };

        // 可选顺序之一，并非额外的依赖。共用前置只列一次，面板和计价共用。
        public IReadOnlyList<int> Route { get; private set; }
        public IReadOnlyList<int> LeadsTo { get; private set; }
        static Tech()
        {
            for (int i=0; i<nodes.Length; i++)
            {
                var steps = new List<int>();
                AddStep(i,steps);
                nodes[i].Route = steps.AsReadOnly();
                var next = new List<int>();
                for (int child=0; child<nodes.Length; child++)
                    foreach (int parent in nodes[child].Needs)
                        if (parent==i) next.Add(child);
                nodes[i].LeadsTo = next.AsReadOnly();
            }
        }

        static void AddStep(int id,List<int> steps)
        {
            if (steps.Contains(id)) return;
            foreach (int p in nodes[id].Needs) AddStep(p,steps);
            steps.Add(id);
        }

        public static int Count => nodes.Length;
        public static Tech At(int id) => nodes[id];
        public static bool Military(int id) => id >= Camp;
    }

    public sealed partial class Manor
    {
        readonly bool[] technologies = new bool[Tech.Count];
        public bool Researched(int id) => id >= 0 && id < technologies.Length && technologies[id];
        public int TechCost(int id) => Tech.At(id).Cost;

        public bool HasPrerequisites(int id)
        {
            var needs = Tech.At(id).Needs;
            for (int i = 0; i < needs.Count; i++)
                if (!Researched(needs[i])) return false;
            return true;
        }

        public bool CanResearch(int id) => id >= 0 && id < technologies.Length &&
            !Researched(id) && Science >= TechCost(id) && HasPrerequisites(id);

        public bool NeedsResearch => Array.IndexOf(technologies, false) >= 0;
        public int AvailableResearch
        {
            get
            {
                int count = 0;
                for (int id = 0; id < technologies.Length; id++) if (CanResearch(id)) count++;
                return count;
            }
        }

        public int PathCost(int id)
        {
            var steps = Tech.At(id).Route;
            int total = 0;
            for (int i=0; i<steps.Count; i++)
                if (!Researched(steps[i])) total += TechCost(steps[i]);
            return total;
        }

        // 按当前库存及给定的月产估算，不预支月结，也不实际研究。
        public int? ResearchMonths(int target, int monthly)
        {
            int gap = PathCost(target) - Science;
            if (gap <= 0) return 0;
            if (monthly <= 0) return null;
            return 1 + (gap-1)/monthly;
        }

        public string ResearchReason(int id)
        {
            if (id < 0 || id >= technologies.Length) return "没有这项研究";
            if (Researched(id)) return "已完成研究";
            string missing = "";
            foreach (int parent in Tech.At(id).Needs)
                if (!Researched(parent)) missing += (missing == "" ? "" : "、") + Tech.At(parent).Name;
            if (missing != "") return "先研究" + missing;
            if (Science < TechCost(id)) return $"还差 {TechCost(id) - Science} 科技点";
            return "";
        }

        public bool Research(int id)
        {
            if (!CanResearch(id)) return Reject(ResearchReason(id));
            Science -= TechCost(id);
            technologies[id] = true;
            Message = $"掌握「{Tech.At(id).Name}」  ·  花费 {TechCost(id)} 点，剩余 {Science} 点";
            return true;
        }
    }
}
