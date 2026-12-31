namespace Fief
{
    // 图鉴编号与付点科技的存档索引分开；没有第三套研究点。
    public sealed class EventTech
    {
        public readonly string Name, Source, Action, Summary, Detail;
        public readonly int Target;
        public bool Preview => Action.Length==0;
        EventTech(string name,string source,string action,string summary,string detail,int target=-1)
        {
            Name=name; Source=source; Action=action; Summary=summary; Detail=detail; Target=target;
        }

        static readonly EventTech[] catalog =
        {
            null,
            new("巡回农学士","农田首次收获","接待农学士","田垄改良","掌握田垄改良，解锁农田Ⅱ\n主岗数 +1，每岗基础粮食产量 +1",Tech.Fields),
            new("遗失的水道图","修复河堤","收取水道图","越级掌握灌溉渠","掌握灌溉渠，解锁农田Ⅲ\n主岗数 +1，每岗基础粮食产量 +1\n不补授田垄改良，农田仍须先升至Ⅱ。",Tech.Irrigation),
            new("烽火驿传","守住河湾驿站","接收军需书","越级掌握军需转运","掌握军需转运，解锁兵营Ⅲ\n不补授营地规划或田垄改良。",Tech.Supply),
            new("雪窖储粮","北路初雪","学习储粮","冬季口粮 −10%","每年 12、1、2 月，总口粮 −10%\n先扣公仓减免，节省量向下取整。"),
            new("河谷工尺","主堡升至Ⅱ","请石匠授课","住宅升级 −15%","住宅升级费 −15%，至少省 1 金\n升至Ⅱ需 5 金，升至Ⅲ需 9 金。"),
            new("渡口拒马","完成两处渡口工事","学习布设拒马","首轮齐射承伤 −30%","守庄时，敌军首次齐射伤害 −30%")
        };
        public static int Count => catalog.Length-1;
        public static EventTech At(int id) => catalog[id];
    }

    public sealed partial class Chapter
    {
        public bool SpringHarvested { get; private set; }
        public bool CanClaimEventTech(int id)
        {
            if (id<1 || id>EventTech.Count || M.HasEventTech(id) || M.Researched(EventTech.At(id).Target)) return false;
            return id switch
            {
                1 => SpringHarvested,
                2 => LeveeRepaired,
                3 => world.RaidHeld,
                4 => Turn>=7,
                5 => M.Level(0)>=2,
                6 => world.RiverGuard,
                _ => false
            };
        }
        public int AvailableEvents
        {
            get
            {
                int count=0;
                for(int id=1;id<=EventTech.Count;id++) if(CanClaimEventTech(id)) count++;
                return count;
            }
        }

        public bool ClaimEventTech(int id)
        {
            if (!CanClaimEventTech(id)) return false;
            M.ReceiveEventTech(id);
            return true;
        }
    }

    public sealed partial class Manor
    {
        public int EventTechMask { get; internal set; }
        public bool HasEventTech(int id) => id>=1 && id<=EventTech.Count && (EventTechMask & (1<<(id-1)))!=0;
        internal void ReceiveEventTech(int id)
        {
            var entry=EventTech.At(id);
            if(entry.Preview || HasEventTech(id)) return;
            EventTechMask |= 1<<(id-1);
            if(entry.Target>=0) technologies[entry.Target]=true;
            Message="掌握「"+(entry.Target>=0?Tech.At(entry.Target).Name:entry.Name)+"」  ·  未花费科技点";
        }
    }
}
