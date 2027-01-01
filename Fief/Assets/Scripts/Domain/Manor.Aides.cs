using B = Fief.TrialBalance;

namespace Fief
{
    public sealed partial class Manor
    {
        // 三栋固定设施原先都不允许农奴任主岗，故“设施编号 + 阶层”可唯一确定岗位。
        // 助手仍为 people 中的同一人，无需在地块表增设虚拟建筑或复制人数。
        readonly int[] aideLevels = new int[3];
        public static bool HasAideWing(int id) => id is 1 or 2 or 3;
        public static bool IsAide(int id, int rank) => rank == 0 && HasAideWing(id);
        public int AideLevel(int id) => HasAideWing(id) ? aideLevels[id-1] : 0;
        public int Aides(int id) => HasAideWing(id) ? SiteWorkers(id,0) : 0;
        public int MainWorkers(int id) => SiteWorkers(id) - Aides(id);
        public int Vacancies(int id, int rank) => id == Ford && (!FordOpen || !Qualified(FordJob,rank)) ? 0 : IsAide(id,rank)
            ? AideLevel(id) - Aides(id) : Capacity(id) - MainWorkers(id);

        public int AideCost(int id) => HasAideWing(id) && AideLevel(id)<MaxLevel
            ? B.AideCosts[AideLevel(id)] : 0;

        public string AideBuildReason(int id)
        {
            if (!HasAideWing(id)) return "这里不能设助手所";
            int grade = AideLevel(id);
            if (grade >= MaxLevel) return "助手所已满级";
            if (grade >= Level(id)) return $"先升{SiteName(id)}{Grade(grade+1)}";
            if (Gold < AideCost(id)) return $"还差 {AideCost(id)-Gold} 金";
            return "";
        }

        public bool BuildAideWing(int id)
        {
            string reason = AideBuildReason(id);
            if (reason != "") return Reject(reason);
            int cost = AideCost(id);
            Gold -= cost;
            int grade = ++aideLevels[id-1];
            BuildCount++;
            Message = $"{SiteName(id)}助手所{Grade(grade)} · 支付 {cost} 金，新增 1 个农奴岗";
            return true;
        }

        // 只在整栋合计后四舍五入一次。预览和月结使用同一条路径。
        static int Boost(int output, int aides) => (output * B.AidePercent * aides + 50) / 100;
        public int AideBonus(int id) => HasAideWing(id) ? Boost(MainWorkers(id)*Yield(id), Aides(id)) : 0;
        int ScribesAt(int workers) => workers > 0 && Researched(Tech.Scribes) ? 1 : 0;
        public int ScribeBonus => ScribesAt(MainWorkers(1));

        public int FacilityOutput(int id, int addMain = 0, int addAides = 0)
        {
            int workers = MainWorkers(id) + addMain;
            int output = workers * Yield(id);
            int fixedBonus = id == 1 ? ScribesAt(workers) : id == 3 ? MarketBonus(workers) : 0;
            return output + Boost(output, Aides(id)+addAides) + fixedBonus;
        }
    }
}
