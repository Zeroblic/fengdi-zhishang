using System;
using System.IO;

namespace Fief
{
    public enum WorldKind { None, Riders, Flood, Pass, Trade, Siege, Famine }

    // No live combat or references to UI. Dates use the same absolute, zero-based turn as Chapter.
    [Serializable]
    public sealed class WorldState
    {
        public int Stage, Start, Sign, Outbreak;
        public WorldKind Kind;
        public int PeoplePeak, CapacityPeak, StudyPeak, LandPeak;
        public bool Answered, Accepted, Closed, Lost, Free;
        public bool SaveGold, Tried, Intercepted, PaidGold, PaidFood, Bought, Used;
        public int Progress;
        public bool RaidHeld, RiverGuard; // unlocked event technologies, not automatically claimed
        public string Summary = "";
        public string[] History = { "", "", "" };

        internal WorldState Copy()
        {
            var copy = (WorldState)MemberwiseClone();
            copy.History = (string[])History.Clone();
            return copy;
        }
    }

    public sealed partial class Chapter
    {
        readonly RandomStream situations;
        WorldState world = new WorldState();
        static readonly (int first, int last, int people, int capacity, int studies, int land)[] thresholds =
        {
            default, (1,4,8,70,3,3), (5,8,10,80,6,6), (7,11,12,90,9,9)
        };

        public int WorldStage => world.Stage;
        public WorldKind World => world.Kind;
        public string WorldName => IsJam && WorldStage > 0 ? JamPublicLabel(WorldStage) : World switch
        {
            WorldKind.Riders => "渡口夜骑",
            WorldKind.Flood => "洪峰分流",
            WorldKind.Pass => "山道会师",
            WorldKind.Trade => "驿路塌方",
            WorldKind.Siege => "诸侯围城",
            WorldKind.Famine => "北境大饥荒",
            _ => "庄园来信"
        };

        public string WorldHistory(int stage) => IsJam ? JamAt(stage)?.Summary ?? "" :
            stage >= 1 && stage <= 3 ? world.History[stage-1] : "";
        public string WorldSummary => world.Summary;
        public bool WorldLost => IsJam ? jam.Lost : world.Lost;
        public bool FreePlay => world.Free;
        public bool WorldWon => IsJam ? jam.Won : world.Closed && WorldStage == 3 && !WorldLost && !FreePlay;
        public bool WorldClosed => world.Closed && !FreePlay;
        public bool WorldOffer => WorldStage > 0 && !world.Answered && Turn == world.Start;
        public int WorldOfferGold => WorldStage switch { 1 => 6, 2 => 8, 3 => 12, _ => 0 };
        public string WorldOfferName => WorldStage switch
        {
            1 => "代购军马", 2 => "接下矿队运单", 3 => "替诸侯存放军械", _ => ""
        };

        bool Announced => World != WorldKind.None && !world.Closed;
        public bool WorldSign => Announced && (IsJam ? Turn <= world.Sign : Turn == world.Sign);
        public bool WorldIntel => Announced && Turn > world.Sign && Turn < world.Outbreak;
        public bool WorldFirstIntel => WorldIntel && Turn == world.Sign+1;
        // Last guaranteed month of preparation and any extra time. Never reveal which window was drawn.
        public bool WorldUrgent => WorldIntel && (IsJam ? Turn == world.Outbreak - 1 : Turn >= world.Sign + WorldStage + 1);
        public int WorldProgress => world.Progress;
        // 两处浅滩都封住才算完工。切换来信、领取科技或守庄结束都不改变工事。
        public bool FordFortified => IsJam ? jam.First.RiverGuard : world.RiverGuard;
        public bool WorldUsed => world.Used;
        public bool WorldBought => world.Bought;
        public bool WorldPaidFood => world.PaidFood;
        public bool WorldPaidGold => world.PaidGold;
        public bool WorldSaveGold => world.SaveGold;
        public bool WorldIntercepted => world.Intercepted;
        public bool WorldTried => world.Tried;
        int Duration => World switch { WorldKind.Flood => 2, WorldKind.Trade or WorldKind.Famine => 3, _ => 0 };
        public bool WorldDisaster => Announced && Turn >= world.Outbreak && Turn < world.Outbreak + Duration;
        public int WorldLeft => WorldDisaster ? world.Outbreak + Duration - Turn : 0;
        public bool Defending => IsJam ? JamDefense > 0 : Announced && Turn == world.Outbreak + Duration &&
            World is WorldKind.Riders or WorldKind.Pass or WorldKind.Siege or WorldKind.Famine;
        public bool WorldAlarm => IsJam ? Defending || WorldWon || WorldLost || JamNotice(1) ||
            JamNotice(2) || JamNotice(3) : WorldOffer || WorldSign || WorldFirstIntel ||
            (WorldDisaster && Turn == world.Outbreak) || Defending || WorldWon || WorldLost;

        public bool DefenseFight => Fight != null && Target.Defense;
        public bool InterceptFight => Fight != null && Target.Id == 0 && !Target.Defense;
        bool WorldBlocked => Defending || WorldWon || WorldLost;
        bool CanIssueOrder => PendingRank == 0 && !WorldBlocked && (Fight == null || Fight.Finished);

        public int WorldEnemy => World switch
        {
            WorldKind.Riders => IsJam ? 38 - 6 * WorldProgress : 54 - 5 * WorldProgress,
            WorldKind.Pass => IsJam ? (WorldIntercepted ? 64 : 100 - 16 * WorldProgress) :
                WorldIntercepted ? 88 : 160 - 27 * WorldProgress,
            WorldKind.Siege => IsJam ? JamWaveSize(jam.WavesWon+1) : 340 - 50 * WorldProgress,
            WorldKind.Famine => WorldProgress == 3 ? 0 : 342 - 42 * WorldProgress,
            _ => 0
        };

        // Projected losses are dynamic. Reassigning a worker before month end changes them immediately.
        public int WorldFoodLoss => IsJam ? (JamFlood && jam.First.SaveGold ? 15 : 0) : !WorldDisaster ? 0 : World switch
        {
            WorldKind.Flood when M.Idle < 4 && WorldSaveGold => 18,
            WorldKind.Famine => 2 * M.Workers(0), // 粮田和兼产田都只按在岗农夫计一次
            _ => 0
        };
        public int WorldGoldLoss => IsJam ? FloodGoldDamage + TradeDamage : !WorldDisaster ? 0 : World switch
        {
            WorldKind.Flood when M.Idle < 4 && !WorldSaveGold => 12,
            WorldKind.Trade => M.TradeIncome - M.TradeIncome / 3,
            _ => 0
        };

        public bool ChooseWorld(bool accept)
        {
            if (!WorldOffer || !CanIssueOrder) return false;
            world.Answered = true;
            world.Accepted = accept;
            if (accept) M.Reward(0,WorldOfferGold);
            News = world.Summary = accept ? $"{WorldOfferName}，收入 {WorldOfferGold} 金" : "已回信婉拒委托";
            return true;
        }

        // Index 0: grain / save grain. 1: gold / save gold. 2: one offensive interception.
        public string WorldReason(int i)
        {
            if (!CanIssueOrder || (IsJam && WorldStage == 3)) return "暂时无法下令";
            if (WorldIntel && World == WorldKind.Pass)
            {
                if (world.Intercepted) return "前锋已被打散";
                if (i == 2)
                {
                    if (world.Tried) return "已出兵截击";
                    if (!WorldFirstIntel) return "错过截击机会";
                    return M.Troops > 0 ? "" : "无可战士兵";
                }
                if (i != 0) return "无法执行";
                if (WorldFirstIntel) return "下月可封路";
                if (world.Progress >= 2) return "两条小路已封";
                if (world.Used) return "本月已封一路";
                return NeedFood(IsJam ? 15 : 30);
            }
            if (i < 0 || i > 1) return "无法执行";
            if (WorldIntel && World == WorldKind.Siege)
            {
                if (i == 0 ? world.PaidFood : world.PaidGold) return "该营已经撤离";
                if (world.Used) return "本月已遣走一营";
                return i == 0 ? NeedFood(66) : NeedGold(100);
            }
            if (!WorldDisaster) return "当前无需行动";
            if (World == WorldKind.Flood) return world.SaveGold == (i == 1) ? "当前渡船去向" : "";
            if (World == WorldKind.Trade) return i == 0 ? NeedFood(30) : "无法执行";
            if (world.Used) return "本月已发车";
            if (i == 1 && world.Bought) return "外购机会已用";
            return i == 0 ? NeedFood(36) : NeedGold(75);
        }

        string NeedFood(int cost) => M.Food >= cost ? "" : $"还差 {cost-M.Food} 粮";
        string NeedGold(int cost) => M.Gold >= cost ? "" : $"还差 {cost-M.Gold} 金";
        public bool CanWorldAct(int i) => WorldReason(i).Length == 0;

        public bool WorldAct(int i)
        {
            if (!CanWorldAct(i)) return false;
            switch (World)
            {
                case WorldKind.Flood:
                    world.SaveGold = i == 1;
                    world.Summary = WorldSaveGold ? "渡船改往商栈" : "渡船改往粮仓";
                    break;
                case WorldKind.Pass:
                    if (i == 2)
                    {
                        // Cancelling deployment costs no attempt. Committed in StartBattle.
                        Target = District.WorldBattle("山道截击","山道前锋","山口滩地","河堤",IsJam ? 36 : 72,Region(8).Plan,false);
                        JamCoalitionFight = false;
                        Fight = new Skirmish(M,Target,combat);
                        return true;
                    }
                    M.Reward(IsJam ? -15 : -30,0);
                    world.Used = true;
                    world.Progress++;
                    world.Summary = $"送出 {(IsJam ? 15 : 30)} 粮，拦回 {(IsJam ? 16 : 27)} 人，余敌 {WorldEnemy} 人";
                    break;
                case WorldKind.Trade:
                    M.Reward(-30,0);
                    FinishWorld("交付 30 粮，商队绕行复市");
                    if (IsJam) { TryJamFinish(); JamRefresh(); return true; }
                    break;
                case WorldKind.Siege:
                    if (i == 0) { M.Reward(-66,0); world.PaidFood = true; }
                    else { M.Reward(0,-100); world.PaidGold = true; }
                    world.Used = true;
                    world.Progress++;
                    world.Summary = (i == 0 ? "庄户带粮返乡" : "雇军领饷撤走") + $"，余敌 {WorldEnemy} 人";
                    break;
                case WorldKind.Famine:
                    if (i == 0) M.Reward(-36,0);
                    else { M.Reward(0,-75); world.Bought = true; }
                    world.Used = true;
                    world.Progress++;
                    world.Summary = $"本月粮车已发，累计赈济 {WorldProgress}/3 批";
                    break;
                default: return false;
            }
            News = world.Summary;
            return true;
        }

        public bool BeginDefense()
        {
            if (!Defending || (Fight != null && !Fight.Finished)) return false;
            if (M.Troops == 0)
            {
                if (IsJam) jam.Lost = true;
                FinishWorld("无兵守庄，主庄园沦陷",true);
                News = WorldSummary;
                return false;
            }
            JamCoalitionFight = IsJam && WorldStage == 3;
            Target = JamCoalitionFight ? CoalitionEnemy() : World switch
            {
                WorldKind.Riders => District.WorldBattle(WorldName,"北路骑手","河湾驿站","拒马",WorldEnemy,District.At(2).Plan,true),
                WorldKind.Pass => District.WorldBattle(WorldName,"山道联军","河湾北门","城垛",WorldEnemy,District.At(9).Plan,true),
                WorldKind.Siege => District.WorldBattle(WorldName,"诸侯联军","河湾城门","城垛",WorldEnemy,
                    new FieldPlan("骑射合围","重箭齐射前，包抄和冒进交替出现。","城门下侧面受压，注意防住重箭",
                        first:BattleEvent.Rush,approach:BattleEvent.Encircle,alternate:BattleEvent.Breakthrough,
                        volley:BattleEvent.Barrage,volleyHit:10,coveredHit:3,guardRate:.55),true),
                WorldKind.Famine => District.WorldBattle("饥军索粮","北境饥军","河湾粮仓","栅栏",WorldEnemy,District.At(3).Plan,true),
                _ => throw new InvalidOperationException("当前无守庄战")
            };
            Fight = new Skirmish(M,Target,combat);
            return true;
        }

        void ResolveWorldBattle()
        {
            if (InterceptFight)
            {
                world.Intercepted = Fight.Won;
                News = world.Summary = Fight.Won ? $"山道前锋已散，剩 {WorldEnemy} 人来袭" : "未能打散前锋，下月仍可送粮封路";
                return;
            }
            if (Fight.Won && World == WorldKind.Riders) world.RaidHeld = true;
            FinishWorld(Fight.Won ? $"守住主庄园，击退 {WorldEnemy} 人" : "主庄园沦陷", !Fight.Won);
            News = WorldSummary;
        }

        void FinishWorld(string result, bool defeat = false)
        {
            world.Lost = defeat;
            world.Closed = true;
            world.History[WorldStage-1] = world.Summary = WorldName + " · " + result;
        }

        public bool ContinueFree()
        {
            if (IsJam || !WorldWon) return false;
            world.Free = true;
            News = "庄园重归安宁，可继续经营。";
            return true;
        }

        void StartStage(int stage)
        {
            var old = world;
            world = new WorldState
            {
                Stage=stage, Start=Turn, History=old.History,
                PeoplePeak=old.PeoplePeak, CapacityPeak=old.CapacityPeak,
                StudyPeak=old.StudyPeak, LandPeak=old.LandPeak,
                RaidHeld=old.RaidHeld, RiverGuard=old.RiverGuard,
                Summary=stage == 1 ? "管家送来一封委托信。" : old.History[stage-2]
            };
        }

        int PeakCount()
        {
            var t = thresholds[WorldStage];
            return (world.PeoplePeak >= t.people ? 1 : 0) + (world.CapacityPeak >= t.capacity ? 1 : 0)
                + (world.StudyPeak >= t.studies ? 1 : 0) + (world.LandPeak >= t.land ? 1 : 0);
        }

        void Observe()
        {
            int learned = 0;
            for (int i = 0; i < Tech.Count; i++) if (M.Researched(i)) learned++;
            world.StudyPeak = Math.Max(world.StudyPeak,learned);
            world.PeoplePeak = Math.Max(world.PeoplePeak,M.Housed);
            world.CapacityPeak = Math.Max(world.CapacityPeak,M.TroopCap);
            world.LandPeak = Math.Max(world.LandPeak,M.LandCount);
        }

        void TryLock()
        {
            int month = Turn-world.Start+1;
            var t = thresholds[WorldStage];
            if (month < t.first || (month < t.last && PeakCount() < 2)) return;
            int warWeight = world.Accepted && WorldStage != 2 ? 4 : 2;
            bool war = situations.Next(world.Accepted ? 6 : 4) < warWeight;
            world.Kind = WorldStage switch
            {
                1 => war ? WorldKind.Riders : WorldKind.Flood,
                2 => war ? WorldKind.Pass : WorldKind.Trade,
                _ => war ? WorldKind.Siege : WorldKind.Famine
            };
            world.Sign = Turn+1;
            world.Outbreak = Turn+2 + WorldStage+1 + situations.Next(2);
        }

        string CloseWorldMonth()
        {
            if (WorldStage == 0 || FreePlay) return "";
            Observe();
            if (WorldClosed) return "";
            string report = "";
            if (WorldOffer)
            {
                // One deterministic draw per unresolved commission, independent of caravan and battle streams.
                ChooseWorld(new Random(seed ^ (WorldStage*34019)).Next(2) == 0);
                report = "代办：" + WorldSummary + "。";
            }
            if (World == WorldKind.None)
            {
                TryLock();
                return report;
            }
            if (M.FordOpen && M.FordWorkers == Manor.FordCapacity)
            {
                world.Progress++;
                world.RiverGuard = WorldProgress == 2;
                world.Summary = $"浅滩已封 {WorldProgress}/2，余敌 {WorldEnemy} 骑";
                return WorldSummary + "。";
            }
            if (!WorldDisaster) return "";
            // Food is debited here, while gold is applied once via Manor.NetGold so recruitment
            // and the treasury see identical income, including the last disaster month.
            int food = WorldFoodLoss, gold = WorldGoldLoss;
            if (food > 0) M.Reward(-food,0);
            world.Summary = World switch
            {
                WorldKind.Flood => food > 0 ? "商栈得救，损失 18 粮" : gold > 0 ? "保住粮仓，损失 12 金" : "两岸货物全部救回",
                WorldKind.Trade => $"驿路塌方，少收 {gold} 金",
                _ => $"荒年减产 {food} 粮，" + (world.Used ? "已发粮车" : "本月未能赈济")
            };
            return world.Summary + "。";
        }

        string OpenWorldMonth()
        {
            if (Turn < 10 || FreePlay) return "";
            // Release only after Manor.EndMonth: workers earn no idle grain on the
            // month they finish the second barrier or the enemy reaches the ford.
            if (World == WorldKind.Riders && !M.FordOpen) M.ReleaseFord();
            if (DefenseFight || InterceptFight) Fight = null;
            if (Turn == 10) StartStage(1);
            else if (WorldClosed) StartStage(WorldStage+1);
            else if (Announced && Duration > 0 && Turn == world.Outbreak + Duration)
            {
                if (World == WorldKind.Famine)
                {
                    if (WorldProgress == 3) FinishWorld("三批赈齐，驻军交械");
                }
                else
                {
                    FinishWorld(World == WorldKind.Trade ? "封路结束，商道恢复" : "洪峰退去，渡船归港");
                    StartStage(WorldStage+1);
                }
            }
            world.Used = false;
            if (WorldWon) return WorldSummary + "。";
            if (Defending)
            {
                if (M.Troops == 0) FinishWorld("无兵守庄，主庄园沦陷",true);
                else world.Summary = $"来敌 {WorldEnemy} 人，立即守庄！";
                return WorldSummary;
            }
            if (WorldOffer) return WorldOfferName + "，等待答复。";
            if (WorldSign) return "驿卒送来一封信。";
            if (WorldFirstIntel) return "收到急信，请尽快查阅。";
            if (WorldDisaster && Turn == world.Outbreak) return WorldName + "，灾情已至。";
            return "";
        }

        void LoadWorld(WorldState state,int version)
        {
            if (version < 9)
            {
                // Older saves keep the current operating month. Never collect missed stages retroactively.
                if (Turn >= 10) StartStage(1);
                return;
            }
            if (state == null || state.Stage < 0 || state.Stage > 3 || state.History?.Length != 3 ||
                state.Summary == null || Array.Exists(state.History,x => x == null))
                throw new InvalidDataException("世界局势记录不完整");
            world = state.Copy();
            if (!ValidWorld()) throw new InvalidDataException("局势进度与月份不符");
            if (M.FordWorkers > 0 && !M.FordOpen) throw new InvalidDataException("临时工地已关闭，不能留人");
            if (version == 9)
            {
                // Old captures also store the steward's last line independently of the letter.
                News = LegacyLetter(News);
                world.Summary = LegacyLetter(world.Summary);
            }
            situations.Restore(2 * (WorldStage == 0 ? 0 : WorldStage - (World == WorldKind.None ? 1 : 0)));
        }

        static string LegacyLetter(string text) => text
            .Replace("婉拒委托，两种局势机会均等","已回信婉拒委托")
            .Replace("有新征兆，请查看局势。","驿卒送来一封信。")
            .Replace("首年教学结束，新局势尚未明朗","管家送来一封委托信。")
            .Replace("进入自由经营，不再发生重大局势。","庄园重归安宁，可继续经营。");

        bool ValidWorld()
        {
            if ((Turn < 10) != (WorldStage == 0)) return false;
            for (int s=1; s<=3; s++)
                if ((WorldHistory(s).Length > 0) != (s < WorldStage || (s == WorldStage && world.Closed))) return false;
            if ((M.HasEventTech(3) && (!world.RaidHeld || !M.Researched(Tech.Supply))) ||
                (M.HasEventTech(6) && !world.RiverGuard)) return false;
            if (Turn < 10) return World == WorldKind.None && !world.Closed && !world.Lost && !FreePlay &&
                !world.RiverGuard && !world.RaidHeld && world.Start == 0 && world.Outbreak == 0;
            if (world.Start < 10 || world.Start > Turn || (world.Accepted && !world.Answered) ||
                (Turn > world.Start && !world.Answered) || world.PeoplePeak < 0 || world.CapacityPeak < 0 ||
                world.StudyPeak < 0 || world.StudyPeak > Tech.Count || world.LandPeak < 0 || world.LandPeak > District.Count ||
                (FreePlay && (WorldStage != 3 || !world.Closed || WorldLost)) || (WorldLost && !world.Closed)) return false;
            if (WorldStage == 1 && (world.RaidHeld != (World == WorldKind.Riders && world.Closed && !WorldLost)
                || world.RiverGuard != (World == WorldKind.Riders && WorldProgress == 2))) return false;
            if (WorldProgress < 0 || WorldProgress > (World == WorldKind.Famine ? 3 : 2) ||
                (world.Bought && (World != WorldKind.Famine || WorldProgress == 0)) ||
                (world.Tried && World != WorldKind.Pass) || (world.Intercepted && (!world.Tried || WorldProgress > 0)) ||
                (world.SaveGold && World != WorldKind.Flood) || (world.Used && WorldProgress == 0)) return false;
            if (World == WorldKind.Siege)
            {
                if (WorldProgress != (world.PaidGold ? 1 : 0) + (world.PaidFood ? 1 : 0)) return false;
            }
            else if (world.PaidGold || world.PaidFood) return false;
            var limit = thresholds[WorldStage];
            if (World == WorldKind.None) return !world.Closed && world.Sign == 0 && world.Outbreak == 0 &&
                Turn - world.Start < limit.last && WorldProgress == 0;
            int locked = world.Sign - world.Start;
            int extra = world.Outbreak - world.Sign - WorldStage - 2;
            if ((int)World < WorldStage*2-1 || (int)World > WorldStage*2 || locked < limit.first || locked > limit.last ||
                world.Sign > Turn || extra < 0 || extra > 1) return false;
            if (World is WorldKind.Flood or WorldKind.Trade && WorldProgress != 0) return false;
            if (World == WorldKind.Riders && (world.Used || WorldProgress > Math.Max(0,Turn-world.Sign-1))) return false;
            if (World == WorldKind.Famine && WorldProgress > Math.Max(0,Turn-world.Outbreak+1)) return false;
            if (!FreePlay && Turn > world.Outbreak + Duration) return false;
            if (WorldLost && (World is WorldKind.Trade or WorldKind.Flood || Turn != world.Outbreak + Duration)) return false;
            if (world.Closed && !FreePlay && (Turn < world.Outbreak || (World == WorldKind.Famine && Turn != world.Outbreak+3)))
                return false;
            if (!world.Closed && Turn == world.Outbreak + Duration && (!Defending || M.Troops == 0 ||
                (World == WorldKind.Famine && WorldProgress == 3))) return false;
            return true;
        }
    }
}
