using System;
using System.IO;

namespace Fief
{
    // Independent clocks; the selected letter is a view, never the source of monthly totals.
    [Serializable]
    public sealed class JamState
    {
        public WorldState First = new WorldState(), Second = new WorldState(), Third = new WorldState();
        public int Selected, Start = -1, WavesWon, LastReturned;
        public bool Law, Lost, Won;
        public string Summary = "";

        internal JamState Copy()
        {
            var copy = (JamState)MemberwiseClone();
            copy.First = First.Copy();
            copy.Second = Second.Copy();
            copy.Third = Third.Copy();
            return copy;
        }
    }

    public sealed partial class Chapter
    {
        JamState jam;
        public static Chapter NewJam(int seed = 17) => new Chapter(seed) {
            jam = new JamState(), Target = District.JamAt(District.East)
        };
        public bool IsJam => jam != null;
        public bool JamLaw => IsJam && jam.Law;
        public int JamWavesWon => jam?.WavesWon ?? 0;
        public int JamLastReturned => jam?.LastReturned ?? 0;
        public bool JamLocked => IsJam && jam.Start >= 0;
        public bool JamCoalitionFight { get; private set; }
        public string JamBattleReport { get; private set; } = "";
        public District Region(int id) => IsJam ? District.JamAt(id) : District.At(id);
        public bool CanAttack(int region) => !JamLocked && M.CanAttack(region);
        public int RewardSerfs(int id) => IsJam && (id == 1 || id == 8) ? 1 : 0;
        public int RewardFreemen(District district, bool afterVictory = false) =>
            district.Freemen + (IsJam && M.LandCount == (afterVictory ? 1 : 0) ? 1 : 0);
        public string Spoils(District district, bool afterVictory = false) =>
            district.Spoils + (IsJam && M.LandCount == (afterVictory ? 1 : 0) ? "   首胜自由民 +1" : "")
            + (RewardSerfs(district.Id) > 0 ? "   农奴 +1" : "");

        WorldState JamAt(int stage) => stage switch {
            1 => jam.First, 2 => jam.Second, 3 => jam.Third, _ => null
        };
        // A received letter can be shown in the journal, even after it closes.
        // Its actual outcome stays internal until the scouts confirm it.
        public bool JamReceived(int stage) => IsJam && stage > 0 && JamAt(stage)?.Stage == stage;
        public bool JamStageOpen(int stage) => JamReceived(stage) && !jam.Lost && !jam.Won && !JamAt(stage).Closed;
        public string JamPublicLabel(int stage)
        {
            if (!JamReceived(stage)) return "";
            if (stage == 3 || Turn > JamAt(stage).Sign) return JamLabel(stage);
            return stage == 1 ? "河湾来报" : "山道来报";
        }
        public bool JamInterceptWindow => JamStageOpen(2) && jam.Second.Kind == WorldKind.Pass &&
            Turn == jam.Second.Sign + 1 && !jam.Second.Tried && !Defending;
        public int JamMonthsLeft(int stage) => JamStageOpen(stage) ? Math.Max(0, JamAt(stage).Outbreak - Turn) : 0;
        public string JamLabel(int stage) => !IsJam ? "" : JamAt(stage)?.Kind switch {
            WorldKind.Riders => "渡口夜骑", WorldKind.Flood => "洪峰分流",
            WorldKind.Pass => "山道会师", WorldKind.Trade => "驿路塌方",
            WorldKind.Siege => "联军轮攻", _ => ""
        };

        bool JamDue(int stage) => JamStageOpen(stage) && Turn >= JamAt(stage).Outbreak;
        int JamDefense => JamDue(1) && jam.First.Kind == WorldKind.Riders ? 1 :
            JamDue(2) && jam.Second.Kind == WorldKind.Pass ? 2 : JamDue(3) ? 3 : 0;
        bool JamFord => JamStageOpen(1) && jam.First.Kind == WorldKind.Riders &&
            Turn > jam.First.Sign && Turn < jam.First.Outbreak && jam.First.Progress < 2;
        bool JamFlood => JamDue(1) && jam.First.Kind == WorldKind.Flood && M.Idle < 4;
        public bool TradeInterrupted => IsJam ? JamDue(2) && jam.Second.Kind == WorldKind.Trade :
            WorldDisaster && World == WorldKind.Trade;
        public int TradeDamage => TradeInterrupted ? M.TradeIncome - M.TradeIncome / 3 : 0;
        public int FloodGoldDamage => IsJam ? (JamFlood && !jam.First.SaveGold ? 8 : 0) :
            (World == WorldKind.Flood ? WorldGoldLoss : 0);

        void FocusJam(int stage)
        {
            jam.Selected = stage;
            world = JamAt(stage);
        }
        public bool SelectJamStage(int stage)
        {
            if (!JamStageOpen(stage) || Defending || (Fight != null && !Fight.Finished)) return false;
            FocusJam(stage);
            return true;
        }

        // The first two letters are confirmed the month AFTER Sign. Count
        // playable months from confirmation; the coalition assembles immediately.
        static int JamOutbreak(WorldKind kind, int sign) => kind switch
        {
            WorldKind.Siege => sign + 4,
            WorldKind.Trade => sign + 1 + 4,
            _ => sign + 1 + 5  // riders, flood or mountain pass
        };

        // v0.3.0–1 saved their exact deadlines in v12. Never reschedule a
        // received letter on load; future letters always use the new window.
        static bool ValidJamDeadline(WorldState s) =>
            s.Outbreak == JamOutbreak(s.Kind, s.Sign) ||
            (s.Kind != WorldKind.Siege && s.Outbreak == s.Sign + (s.Kind == WorldKind.Pass ? 4 : 3));

        void StartJamStage(int stage)
        {
            var s = JamAt(stage);
            s.Stage = stage;
            s.Start = Turn;
            s.Sign = Turn;
            s.Answered = true;
            if (stage == 3)
            {
                jam.Start = Turn;
                jam.Law = true;
                s.Kind = WorldKind.Siege;
            }
            else
            {
                bool war = situations.Next(2) == 0;
                s.Kind = stage == 1 ? (war ? WorldKind.Riders : WorldKind.Flood)
                                    : (war ? WorldKind.Pass : WorldKind.Trade);
                // The levee and ford share a worksite. July is the first safe construction month.
                if (s.Kind == WorldKind.Riders) s.Sign = Math.Max(Turn, 3);
            }
            s.Outbreak = JamOutbreak(s.Kind, s.Sign);
            s.Summary = stage == 3 ? "联军集结，停止出征。紧急法案已颁布。" : "新的来报已送达。";
            FocusJam(stage);
        }

        void JamVictory()
        {
            int count = M.LandCount;
            int free = RewardFreemen(Target, true), serfs = RewardSerfs(Target.Id);
            if (free > 0) M.Arrive(0, free);
            if (serfs > 0) M.Arrive(serfs);
            Promote();
            if (count == 1) StartJamStage(1);
            if (count == 4) StartJamStage(2);
            if (count == 6) StartJamStage(3);
            News = $"{Target.ShortName}已收复  {count}/9   " + Spoils(Target, true);
        }

        bool JamNotice(int stage)
        {
            if (!JamStageOpen(stage)) return false;
            var s = JamAt(stage);
            return Turn == s.Start || Turn == s.Sign+1 || Turn == s.Outbreak;
        }

        void JamRefresh()
        {
            if (jam.Lost || jam.Won) return;
            int due = JamDefense;
            if (due > 0)
            {
                FocusJam(due);
                if (M.Troops == 0)
                {
                    jam.Lost = true;
                    world.Lost = world.Closed = true;
                    jam.Summary = world.Summary = "无兵守庄，主庄园沦陷。";
                }
                return;
            }
            for (int i=1; i<=3; i++) if (JamNotice(i)) { FocusJam(i); return; }
            if (JamStageOpen(jam.Selected)) return;
            for (int i=1; i<=3; i++) if (JamStageOpen(i)) { FocusJam(i); return; }
        }

        void LoadJam(JamState data)
        {
            const string invalid = "参赛存档与收复进度不符";
            int land = M.LandCount;
            if (data == null || data.First == null || data.Second == null || data.Third == null ||
                data.Selected < 0 || data.Selected > 3 || data.Summary == null ||
                data.WavesWon < 0 || data.WavesWon > 5 || data.LastReturned < 0 ||
                data.Law != (land >= 6) || data.Start != (land >= 6 ? data.Third.Start : -1) ||
                data.Won != (land == 9) || (land > 6 && !data.Won) || Rank != (data.Won ? 1 : 0) ||
                data.Won && (data.Lost || data.WavesWon != 5 || !data.First.Closed || !data.Second.Closed) ||
                data.WavesWon > 0 && (land < 6 || Turn < data.Start + 4) ||
                data.LastReturned > 0 && data.WavesWon == 0 || (land == 0) != (data.Selected == 0))
                throw new InvalidDataException(invalid);
            int previous = 0;
            for (int i=1; i<=3; i++)
            {
                WorldState s = i==1 ? data.First : i==2 ? data.Second : data.Third;
                bool started = land >= (i==1 ? 1 : i==2 ? 4 : 6);
                if (s.History?.Length != 3 || s.Summary == null || s.Stage != (started ? i : 0) ||
                    s.Free || s.Progress < 0 || s.Progress > 2 || s.Lost && (!s.Closed || !data.Lost))
                    throw new InvalidDataException(invalid);
                if (!started)
                {
                    if (s.Kind != WorldKind.None || s.Closed || data.Selected == i || s.Progress != 0)
                        throw new InvalidDataException(invalid);
                    continue;
                }
                bool kind = i==1 ? s.Kind == WorldKind.Riders || s.Kind == WorldKind.Flood :
                    i==2 ? s.Kind == WorldKind.Pass || s.Kind == WorldKind.Trade : s.Kind == WorldKind.Siege;
                int sign = s.Kind == WorldKind.Riders ? Math.Max(3,s.Start) : s.Start;
                int duration = s.Kind == WorldKind.Trade ? 3 : s.Kind == WorldKind.Flood ? 2 : 0;
                if (!kind || s.Start < previous || s.Start > Turn || !s.Answered || s.Sign != sign ||
                    !ValidJamDeadline(s) ||
                    s.Closed && Turn < s.Outbreak || !s.Closed && Turn > s.Outbreak + duration ||
                    !s.Closed && duration > 0 && Turn == s.Outbreak + duration ||
                    duration > 0 && s.Progress != 0 ||
                    s.Intercepted && (!s.Tried || s.Progress != 0) ||
                    s.Kind != WorldKind.Pass && (s.Tried || s.Intercepted || s.Used) ||
                    s.Kind != WorldKind.Flood && s.SaveGold ||
                    i==3 && s.Closed != (data.WavesWon == 5 || s.Lost))
                    throw new InvalidDataException(invalid);
                previous = s.Start;
            }
            jam = data.Copy();
            if (jam.Selected != 0) FocusJam(jam.Selected);
            // Exactly one event draw on each of the first two thresholds.
            situations.Restore(land >= 4 ? 2 : land >= 1 ? 1 : 0);
            if (JamDefense != 0 && JamDefense != jam.Selected || M.FordWorkers > 0 && !M.FordOpen ||
                M.HasEventTech(3) && !jam.First.RaidHeld || M.HasEventTech(6) && !jam.First.RiverGuard)
                throw new InvalidDataException(invalid);
        }

        void TryJamFinish()
        {
            if (jam.Lost || jam.Won || jam.WavesWon != 5 || !jam.First.Closed || !jam.Second.Closed) return;
            jam.Won = true;
            FocusJam(3);
            CrownJam();
        }

        void ResolveJamDefense()
        {
            if (WorldStage == 3)
            {
                ResolveCoalitionBattle();
                world.Summary = jam.Summary;
                world.Lost = jam.Lost;
                world.Closed = jam.Lost || jam.WavesWon == 5;
                JamBattleReport = jam.Summary;
            }
            else
            {
                if (Fight.Won && World == WorldKind.Riders) world.RaidHeld = true;
                jam.Lost = world.Lost = !Fight.Won;
                world.Closed = true;
                world.Summary = Fight.Won ? $"守住主庄园，击退 {Fight.Enemy} 人" : "主庄园沦陷";
                JamBattleReport = WorldName + " · " + world.Summary;
                if (jam.Lost) jam.Summary = JamBattleReport;
            }
            News = JamBattleReport;
            TryJamFinish();
            JamRefresh();
        }

        string CloseJamMonth()
        {
            string report = "";
            if (JamFord && M.FordWorkers == Manor.FordCapacity)
            {
                var s = jam.First;
                s.Progress++;
                s.RiverGuard = s.Progress == 2;
                report = s.Summary = $"浅滩已封 {s.Progress}/2，余敌 {38-6*s.Progress} 骑。";
            }
            if (JamDue(1) && jam.First.Kind == WorldKind.Flood)
            {
                int food = WorldFoodLoss;
                if (food > 0) M.Reward(-food, 0);
                report += jam.First.Summary = food > 0 ? "保住商栈，损失 15 粮。" :
                    FloodGoldDamage > 0 ? "保住粮仓，损失 8 金。" : "两岸货物全部救回。";
            }
            // Gold is debited exactly once by Manor.NetGold, including simultaneous losses.
            if (TradeInterrupted) report += jam.Second.Summary = $"驿路塌方，少收 {TradeDamage} 金。";
            return report;
        }

        string OpenJamMonth()
        {
            if (!M.FordOpen && M.FordWorkers > 0) M.ReleaseFord();
            if (DefenseFight || InterceptFight) Fight = null;
            for (int i=1; i<=2; i++)
            {
                if (!JamStageOpen(i)) continue;
                var s = JamAt(i);
                s.Used = false;
                if (s.Kind == WorldKind.Flood && Turn >= s.Outbreak+2 ||
                    s.Kind == WorldKind.Trade && Turn >= s.Outbreak+3)
                {
                    s.Closed = true;
                    s.Summary = s.Kind == WorldKind.Flood ? "洪峰退去，渡船归港。" : "封路结束，商道恢复。";
                }
            }
            TryJamFinish();
            JamRefresh();
            if (jam.Won || jam.Lost) return jam.Summary;
            if (Defending) return $"{WorldName}，来敌 {WorldEnemy} 人，立即布阵！";
            return JamNotice(WorldStage) ? "请查阅新来报。" : "";
        }
    }
}
