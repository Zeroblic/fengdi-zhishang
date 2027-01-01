using System;
using System.Linq;

namespace Fief
{
    public sealed partial class Chapter
    {
        // 六地封锁后，归降前持有的地区不变。读档与预览沿用同一出场顺序。
        static readonly District[] coalitionOrder = Enumerable.Range(1, District.Count)
            .Select(District.JamAt).OrderBy(d => d.Defenders).ToArray();

        District CoalitionDistrict(int wave)
        {
            if (wave < 2 || wave > 4 || M.LandCount != 6) return null;
            int remaining = wave - 1;
            foreach (var area in coalitionOrder)
                if (!M.Owns(area.Id) && --remaining == 0) return area;
            return null;
        }

        // 波次从 1 开始。集结前，外军和地方军的编制均不向界面公开。
        public int JamWaveSize(int wave)
        {
            if (!JamLocked) return 0;
            if (wave == 1) return 40;
            if (wave == 5) return 70;
            var area = CoalitionDistrict(wave);
            return area == null ? 0 : (area.Defenders * 40 + 50) / 100;
        }

        public string JamWaveName(int wave)
        {
            if (!JamLocked) return "";
            if (wave == 1) return "先锋";
            if (wave == 5) return "中军";
            return CoalitionDistrict(wave)?.ShortName ?? "";
        }

        internal District CoalitionEnemy()
        {
            int wave = jam.WavesWon + 1;
            int size = JamWaveSize(wave);
            if (size == 0) throw new InvalidOperationException("没有待迎战的联军");
            string name = $"联军轮攻 · 第 {wave} 波";
            if (wave == 1)
                return District.WorldBattle(name,"外军先锋","河湾北门","城垛",size,District.JamAt(8).Plan,true);
            if (wave == 5)
                return District.WorldBattle(name,"外军中军","河湾城门","城垛",size,
                    new FieldPlan("骑射合围","重箭齐射前，包抄和冒进交替出现。","城门下侧面受压，注意防住重箭",
                        first:BattleEvent.Rush,approach:BattleEvent.Encircle,alternate:BattleEvent.Breakthrough,
                        volley:BattleEvent.Barrage,volleyHit:10,coveredHit:3,guardRate:.55),true,GuardTrait.Resilient);
            var area = CoalitionDistrict(wave);
            return District.WorldBattle(name,area.ShortName + "守军","河湾城门","城垛",size,area.Plan,true);
        }

        internal void ResolveCoalitionBattle()
        {
            // 只救本波新伤。一次扣除净损失，既不再次处理旧伤，也不改变阵亡数。
            jam.LastReturned = Fight.Won && jam.Law ? (Fight.Wounded * 70 + 50) / 100 : 0;
            M.ApplyLosses(Fight.Losses - jam.LastReturned, Fight.Wounded - jam.LastReturned);
            if (!Fight.Won)
            {
                jam.Lost = true;
                News = jam.Summary = $"第 {jam.WavesWon + 1} 波未能挡住{Target.Holder}，主庄沦陷";
                return;
            }

            jam.WavesWon++;
            News = jam.Summary = $"击退{Target.Holder} · 新伤 {Fight.Wounded}，立即归队 {jam.LastReturned}，可战 {M.Troops}";
            if (jam.WavesWon == 5) TryJamFinish();
        }

        internal void CrownJam()
        {
            if (!jam.Won || jam.Lost || jam.WavesWon != 5 || M.Unified) return;
            // 先收紧邻主庄的 1～3，再收外围。只移交领地，不走主动出击的战利品逻辑。
            for (int id = 1; id <= District.Count; id++)
                if (!M.Owns(id)) M.Reclaim(District.JamAt(id));
            Rank = 1;
            M.LordRank = Rank;
            News = jam.Summary = "五战全胜，余下三地归降。九区统一，晋升子爵！";
        }
    }
}
