using System;

namespace Fief
{
    public sealed partial class Manor
    {
        // 岗位按资源汇总：0 粮、1 金、2 研究、3 驻营；阶层 0 农奴、1 自由民、2 贵族。
        static readonly string[] Jobs = { "务农", "经商", "研究", "驻营" };
        static readonly int[][] Sites = { new[] { 4, 7, 8, 9 }, new[] { 3 }, new[] { 1 }, new[] { 2 } };
        // 同一优先级先安排仅贵族能做的研究，再安置商业与驻员，最后安排农田。
        static readonly int[] TieOrder = { 2, 1, 3, 0 };
        readonly bool[] high = new bool[4];
        public bool Auto { get; private set; }
        public bool High(int j) => high[j];
        public int JobOf(int id) => id switch
        {
            4 or 7 or 8 or 9 => farms[id] ? 0 : -1, 3 => 1, 1 => 2, 2 => 3, _ => -1
        };

        static bool Qualified(int j, int c) => j switch
        {
            0 => c == 0 || c == 1,
            1 or 3 => c == 1 || c == 2,
            2 => c == 2,
            _ => false
        };

        public int SiteWorkers(int id)
        {
            int count = 0;
            foreach (var p in people)
                if (p.Site == id) count++;
            return count;
        }

        public int Slots(int j)
        {
            int count = 0;
            foreach (int site in Sites[j])
                if (JobOf(site) == j) count += Capacity(site);
            return count;
        }

        public int Workers(int j) => JobCount(j, -1, false);
        public int Locked(int j) => JobCount(j, -1, true);
        public int AtJob(int j, int c) => JobCount(j, c, false);
        int JobCount(int j, int c, bool locked)
        {
            int count = 0;
            foreach (var p in people)
                if (JobOf(p.Site) == j && (c < 0 || p.Class == c) && (!locked || p.Locked)) count++;
            return count;
        }

        public int Available(int j)
        {
            int count = 0;
            foreach (var p in people)
                if (p.Housed && p.Site < 0 && Qualified(j, p.Class)) count++;
            return Math.Min(Slots(j) - Workers(j), count);
        }

        int BestSite(int j)
        {
            int best = -1;
            foreach (int site in Sites[j])
                if (JobOf(site) == j && SiteWorkers(site) < Capacity(site)
                    && (best < 0 || Yield(site) > Yield(best)))
                    best = site;
            return best;
        }

        Person Candidate(int j, bool manual)
        {
            Person best = null;
            foreach (var p in people)
            {
                if (!p.Housed || p.Site >= 0 || (p.Held && !manual) || !Qualified(j, p.Class)) continue;
                if (best == null || p.Class < best.Class) best = p;
            }
            return best;
        }

        Person ToRelease(int j)
        {
            Person best = null;
            foreach (var p in people)
            {
                if (JobOf(p.Site) != j) continue;
                if (best == null || (best.Locked && !p.Locked)
                    || (p.Locked == best.Locked && p.Class > best.Class))
                    best = p;
            }
            return best;
        }

        // 高产换岗不改变人数、不离开资源方向，也不改变手动锁。
        int Improve(int j)
        {
            int moved = 0;
            while (true)
            {
                int destination = BestSite(j);
                if (destination < 0) break;
                Person candidate = null;
                foreach (var p in people)
                {
                    if (JobOf(p.Site) != j || Yield(p.Site) >= Yield(destination)) continue;
                    if (candidate == null || Yield(p.Site) < Yield(candidate.Site)) candidate = p;
                }
                if (candidate == null) break;
                candidate.Site = destination;
                moved++;
            }
            return moved;
        }

        public bool Assign(int j, int target)
        {
            if (j < 0 || j >= Jobs.Length || target < 0) return Reject("请输入有效在岗人数");
            int initial = Workers(j);
            int actual = Math.Min(target, initial + Available(j));
            int lastSite = -1;
            for (int i = initial; i < actual; i++)
            {
                Person p = Candidate(j, true);
                p.Site = lastSite = BestSite(j);
                p.Locked = true;
                p.Held = false;
            }
            for (int i = initial; i > actual; i--)
            {
                Person p = ToRelease(j);
                p.Site = -1;
                p.Locked = false;
                p.Held = true;
            }
            if (actual < initial) Improve(j);
            if (initial == actual && target > actual)
            {
                if (Slots(j) == actual) return Reject(Jobs[j] + "岗位已满");
                return Reject(j == 2 ? "需要闲置贵族，可先从交易所撤回老骑士"
                    : j == 0 ? "需要已入住的闲置农奴或自由民" : "需要已入住的闲置自由民或贵族");
            }
            Message = $"{Jobs[j]} {initial} → {actual} 人";
            if (actual < target) Message += "，已达可派上限";
            else if (actual < initial) Message += "，撤下者保留闲置";
            else if (actual == initial + 1) Message += "，已前往" + SiteName(lastSite);
            return true;
        }

        void FillIdle()
        {
            for (int pass = 0; pass < 2; pass++)
                foreach (int j in TieOrder)
                {
                    if (high[j] != (pass == 0)) continue;
                    int site;
                    while ((site = BestSite(j)) >= 0)
                    {
                        Person p = Candidate(j, false);
                        if (p == null) break;
                        p.Site = site;
                    }
                }
        }

        public void SetHigh(int j, bool value)
        {
            high[j] = value;
            if (Auto) FillIdle();
            Message = Jobs[j] + (value ? "优先补岗" : "恢复普通顺序");
        }

        public void SetAuto(bool value)
        {
            Auto = value;
            if (value) FillIdle();
            Message = value ? "已开启自动填岗，手动撤下者仍闲置" : "已暂停自动填岗，高产换岗仍生效";
        }

        public void Fill()
        {
            int before = Idle;
            foreach (var p in people) p.Held = false;
            FillIdle();
            Message = $"补入 {before - Idle} 人，还有 {Idle} 人闲置";
        }

        public void Unlock(int j = -1)
        {
            foreach (var p in people)
                if (j == -1 || JobOf(p.Site) == j) p.Locked = false;
            Message = "已解除" + (j == -1 ? "全部" : Jobs[j]) + "锁定，当前岗位不变";
        }
    }
}
