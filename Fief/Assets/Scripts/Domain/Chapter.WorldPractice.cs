using System;

namespace Fief
{
    public sealed partial class Chapter
    {
        // Title-screen exercises start on the first actionable report. No save is read,
        // no progress is granted to another estate. All subsequent actions use normal rules.
        internal static Chapter WorldPractice(WorldKind kind)
        {
            if ((int)kind < 1 || (int)kind > 6) throw new ArgumentOutOfRangeException(nameof(kind));
            int stage = ((int)kind+1)/2;
            int turn = stage == 1 ? 12 : stage == 2 ? 21 : 33;
            var c = new Chapter(4500+(int)kind) { Turn=turn, BattleGuideSeen=true };
            var m = c.M;
            m.Reward(600,600,300);
            for (int i=0; i<turn; i++) m.EndMonth();
            m.WinterPassed = true;
            m.Reclaim(District.At(District.East));
            void Check(bool ok)
            {
                if (!ok) throw new InvalidOperationException("演练布置失败：" + m.Message);
            }
            void Learn(params int[] ids)
            {
                foreach (int id in ids) Check(m.Research(id));
            }

            Learn(Tech.Market,Tech.Scouts,Tech.Escort);
            Check(m.Build(3) && m.Build(3) && m.Build(9,true) && m.Build(10,true));
            Check(m.BuildAideWing(1) && m.BuildAideWing(2) && m.BuildAideWing(3));
            m.Arrive(4);
            Check(m.Move(-1,0,4) && m.Move(-1,0,9) && m.Move(-1,0,1) && m.Move(-1,0,2) && m.Move(-1,0,3));
            Check(m.Move(-1,1,2) && m.Move(-1,1,3) && m.Move(-1,2,1));
            if (stage >= 2)
            {
                Learn(Tech.Timber,Tech.Camp,Tech.Shields,Tech.Assault,Tech.Screen);
                // 演练只需第二名贵族参加经商，不伪造晋爵、地产或绕过升堡门槛。
                Check(m.Build(5));
                m.Arrive(0,0,1);
                Check(m.Move(-1,2,3));
                m.Arrive(1);
                Check(m.Build(2) && m.BuildAideWing(3) && m.Move(-1,0,3));
            }
            if (kind == WorldKind.Trade)
            {
                // Overextended, but not broke: restoring market staffing or feeding
                // the detour beats using this second pair to keep recruiting.
                Check(m.BuildAideWing(2) && m.Move(3,2,2) && m.Move(3,0,2));
            }
            if (stage == 3)
            {
                Learn(Tech.Fields,Tech.Supply);
                Check(m.Build(2) && m.BuildAideWing(2) && m.Move(1,2,2) && m.Move(1,0,2));
            }
            (int army,int food,int gold,int science) = kind switch
            {
                WorldKind.Pass => (70,28,80,12),
                WorldKind.Trade => (109,22,30,12),
                WorldKind.Siege => (145,40,130,24),
                WorldKind.Famine => (145,40,110,24),
                _ => (33,24,11,13)
            };
            m.EnlistGift(army-m.Troops);
            m.Reward(food-m.Food,gold-m.Gold,science-m.Science);
            c.StartStage(stage);
            c.world.Answered = true;
            c.world.Start = turn-1-thresholds[stage].first;
            c.world.Kind = kind;
            c.world.Sign = turn-1;
            c.world.Outbreak = turn+stage+1;
            for (int i=0; i<stage-1; i++) c.world.History[i] = "演练 · 无往事记录";
            c.situations.Restore(stage*2);
            c.Observe();
            c.News = c.world.Summary = "演练 · 收到急信，请尽快查阅。";
            return c;
        }
    }
}
