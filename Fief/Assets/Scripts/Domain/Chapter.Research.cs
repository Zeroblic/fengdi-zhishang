namespace Fief
{
    // 图鉴编号与付点科技的存档索引分开；没有第三套研究点。
    public sealed class EventTech
    {
        public readonly string Name, Source, Action, Summary;
        readonly string effect;
        public string Technology => Target>=0 ? Tech.At(Target).Name : Name;
        public string Detail => Target>=0 ? Tech.At(Target).Detail : effect;
        public readonly int Target;
        public bool Preview => Action.Length==0;
        EventTech(string name,string source,string action,string summary,string detail,int target=-1)
        {
            Name=name; Source=source; Action=action; Summary=summary; effect=detail; Target=target;
        }

        static readonly EventTech[] catalog =
        {
            null,
            new("巡回农学士","农田首次收获","接待农学士","田垄改良","",Tech.Fields),
            new("遗失的水道图","修复河堤","收取水道图","灌溉渠","",Tech.Irrigation),
            new("烽火驿传","守住河湾驿站","接收军需书","军需转运","",Tech.Supply),
            new("雪窖储粮","北路初雪","学习储粮","冬季口粮 −10%","冬季总口粮 −10%"),
            new("河谷工尺","主堡升至Ⅱ","请石匠授课","住宅升级 −15%","住宅升级费 −15%，至少省 1 金"),
            new("渡口拒马","完成两处渡口工事","学习布设拒马","首轮齐射承伤 −30%","守庄时首次齐射承伤 −30%")
        };
        public static int Count => catalog.Length-1;
        public static EventTech At(int id) => catalog[id];
    }

    public sealed partial class Chapter
    {
        // 仅记已提示过哪些见闻；延后不改变领取资格，实际效果仍认 EventTechMask。
        public int TechNotices { get; internal set; }
        public int NextTechGift
        {
            get
            {
                for(int id=1;id<=EventTech.Count;id++)
                    if((TechNotices & (1<<(id-1)))==0 && CanClaimEventTech(id)) return id;
                return 0;
            }
        }
        public bool SpringHarvested { get; private set; }
        public bool CanClaimEventTech(int id)
        {
            if (id<1 || id>EventTech.Count || M.HasEventTech(id) || M.Researched(EventTech.At(id).Target)) return false;
            return id switch
            {
                1 => SpringHarvested,
                2 => LeveeRepaired,
                3 => IsJam ? jam.First.RaidHeld : world.RaidHeld,
                4 => Turn>=7,
                5 => M.Level(0)>=2,
                6 => IsJam ? jam.First.RiverGuard : world.RiverGuard,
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
            TechNotices |= 1<<(id-1);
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
            Message="掌握「"+entry.Technology+"」  ·  未花费科技点";
        }
    }
}
