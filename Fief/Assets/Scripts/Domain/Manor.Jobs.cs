using System;

namespace Fief
{
    public sealed partial class Manor
    {
        public const int AideJob = 4, FordJob = 5;
        // A work assignment, not a land parcel. Only the resident's Site is saved.
        public const int Ford = District.LastSite + 1, FordCapacity = 2;
        // 首年修堤和次年拒马不重叠，共用同一个临时岗位编号和地图落点。
        internal Func<bool> FordAvailable;
        internal Func<int> LeveeRemaining;
        public bool LeveeOpen => LeveeRemaining?.Invoke() > 0;
        public bool FordOpen => LeveeOpen || FordAvailable?.Invoke() == true;
        public string FordName => LeveeOpen ? "河堤工地" : "渡口工地";
        public int FordLimit => LeveeOpen ? LeveeRemaining() : FordCapacity;
        public int FordWorkers => SiteWorkers(Ford);

        internal void ReleaseFord()
        {
            foreach (var p in people)
                if (p.Site == Ford) p.Site = -1;
        }

        // 岗位按资源汇总：0 粮、1 金、2 研究、3 驻营、4 助手、5 临时工地；阶层 0 农奴、1 自由民、2 贵族。
        public int JobOf(int id) => id switch
        {
            Ford => FordJob,
            4 or >= 7 and <= District.LastSite => farms[id] ? 0 : -1, 3 => 1, 1 => 2, 2 => 3, _ => -1
        };

        bool Qualified(int j, int c) => j switch
        {
            0 => c == 0 || c == 1,
            1 or 3 => c == 1 || c == 2,
            2 => c == 2,
            AideJob => c == 0,
            FordJob => c == 0 || (LeveeOpen && (c == 1 || c == 2)),
            _ => false
        };

        // -1 是已入住的闲人，不含帐篷人口。指定来源、阶层、目标，绝不跨栋择岗。
        public int SiteWorkers(int id, int rank = -1)
        {
            int count = 0;
            foreach (var p in people)
                if (p.Housed && p.Site == id && (rank < 0 || p.Class == rank)) count++;
            return count;
        }

        public string MoveReason(int from, int rank, int to)
        {
            if (rank < 0 || rank > 2 || from < -1 || from > Ford || SiteWorkers(from, rank) == 0)
                return "没有可派的领民";
            if (from == to) return "仍在原处";
            if (to == -1) return "";
            if (to == Ford)
            {
                if (!FordOpen) return "临时工地已关闭";
                if (!Qualified(FordJob, rank)) return "渡口工地只收已入住的农奴";
                return FordWorkers >= FordLimit ? FordName + "人手已足" : "";
            }
            if (to < 0 || to > District.LastSite || Level(to) == 0 || JobOf(to) < 0) return "这里没有岗位";
            if (IsAide(to,rank))
            {
                if (AideLevel(to)==0) return $"先在{SiteName(to)}建造助手所";
                if (Vacancies(to,rank)==0) return "助手岗位已满";
            }
            else
            {
                if (!Qualified(JobOf(to), rank)) return "该阶层不能在这里工作";
                if (Vacancies(to,rank)==0) return "主岗位已满";
            }
            return "";
        }

        public bool Move(int from, int rank, int to, bool fill = false)
        {
            string reason = MoveReason(from, rank, to);
            if (reason != "") return Reject(reason);
            int limit = !fill ? 1 : to == -1 ? SiteWorkers(from, rank) : Vacancies(to,rank);
            int moved = 0;
            foreach (var p in people)
            {
                if (!p.Housed || p.Site != from || p.Class != rank) continue;
                p.Site = to;
                if (++moved == limit) break;
            }
            Message = to == -1 ? $"从{SiteName(from)}撤回 {moved} 人，现已闲置" :
                to == Ford ? $"{FordName} · 在岗 {FordWorkers} / {FordLimit} 人" :
                IsAide(to,rank) ? $"{SiteName(to)}助手 {Aides(to)} / {AideLevel(to)} 人" +
                    (MainWorkers(to)==0 ? "，主岗空缺，暂无加成" : $"，效率 +{Aides(to)*TrialBalance.AidePercent}%") :
                $"{moved} 人已前往{SiteName(to)}，主岗 {MainWorkers(to)} / {Capacity(to)} 人";
            return true;
        }

        public int Slots(int j)
        {
            if (j == FordJob) return Capacity(Ford);
            int count = 0;
            for (int site=1;site<=District.LastSite;site++)
                if (j == AideJob) count += AideLevel(site);
                else if (JobOf(site) == j) count += Capacity(site);
            return count;
        }

        public int Workers(int j) => AtJob(j, -1);
        public int AtJob(int j, int c)
        {
            int count = 0;
            foreach (var p in people)
                if ((IsAide(p.Site,p.Class) ? AideJob : JobOf(p.Site)) == j && (c < 0 || p.Class == c)) count++;
            return count;
        }

        public int Available(int j)
        {
            int count = 0;
            foreach (var p in people)
                if (p.Housed && p.Site < 0 && Qualified(j, p.Class)) count++;
            return Math.Min(Slots(j) - Workers(j), count);
        }
    }
}
