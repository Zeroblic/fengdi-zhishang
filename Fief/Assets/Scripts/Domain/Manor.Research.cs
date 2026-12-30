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
            new("田垄改良", 6, "农田 Ⅱ", "解锁农田Ⅱ。每块田增加一个空岗，每岗多收 1 粮。原有农夫留岗。"),
            new("木构工艺", 6, "住宅、天文台 Ⅱ", "解锁住宅Ⅱ（13 空间）和天文台Ⅱ（每岗每月 4 科技点）。"),
            new("集市特许", 6, "交易所 Ⅱ", "解锁交易所Ⅱ。可派 2 人经商，每人每月赚 7 金。"),
            new("灌溉渠", 12, "农田 Ⅲ", "解锁农田Ⅲ。可派 3 人耕种，每人每月产 12 粮，另计沃土加成。", Fields),
            new("商路护卫", 12, "交易所 Ⅲ", "解锁交易所Ⅲ。可派 3 人经商，每人每月赚 8 金。", Market, Scouts),
            new("石砌营造", 12, "住宅、天文台 Ⅲ", "解锁住宅Ⅲ（22 空间）和天文台Ⅲ（每岗每月 5 科技点）。", Timber),
            new("公仓保藏", 9, "节省口粮", "每 10 名领民每月节省 1 粮，最多节省 6 粮。帐篷人口也计入。", Fields),
            new("市集衡准", 9, "多人经商增收", "交易所至少有 2 人在主岗经商时，每月额外收入 1 金。助手不计入人数。", Market),

            new("营地规划", 6, "扩军、兵营 Ⅱ", "常规军容量立即增加 10 人。另可升级兵营至Ⅱ，提供 2 岗，每岗训练 2 人。"),
            new("盾阵", 6, "防守减伤", "防守时所受军力伤害降低 10%，也能抵挡齐射。不影响进攻和奇袭。"),
            new("斥候训练", 6, "齐射预警提前", "每轮齐射提前 4 秒预警，比原来早 1 秒。敌军仍按原有节奏行动。"),
            new("军需转运", 12, "兵营 Ⅲ", "解锁兵营Ⅲ。可派 3 人驻营，每岗训练 3 人。军费与超编减速照常计算。", Camp, Fields),
            new("合击训练", 12, "进攻增伤", "进攻造成的军力伤害提高 10%。不改变防守反击和奇袭的伤害。", Shields),
            new("山地向导", 9, "内圈作战", "攻打西部林地、南部荒地、东部丘陵时，初始军力提高 10%。不增加实兵。", Scouts),
            new("点兵册", 9, "低兵力补充", "月末补兵前，实兵不足容量一半时额外补 2 人。额外部分不超容量，缺金停补时无效。", Camp),
            new("散兵掩护", 9, "奇袭减伤", "奇袭时所受军力伤害降低 8%，失手时也生效。不改变奇袭成功率。", Shields),
            new("领界测绘", 15, "外圈作战", "对阵外围六位领主时，初始军力提高 12%。不与山地向导叠加。", Guides, Supply)
        };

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

        // 同一项即使出现在多条分支上也只计一次。已掌握的节点不再追溯。
        public int PathCost(int id)
        {
            var seen = new HashSet<int>();
            int Visit(int key)
            {
                if (Researched(key) || !seen.Add(key)) return 0;
                int total = TechCost(key);
                foreach (int parent in Tech.At(key).Needs) total += Visit(parent);
                return total;
            }
            return Visit(id);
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
