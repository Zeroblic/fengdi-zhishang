using System;
using System.Collections.Generic;

namespace Fief
{
    public enum Order { Attack, Guard, Trick }
    public enum BattleEvent
    {
        Clash, Standoff, Volley, Opening, Charge, Rout, Brace, Exposed,
        Ambush, Rush, Bulwark, Encircle, Breakthrough, Barrage,
        EnemyCharge, Divide, EnemyCollapse, OurCollapse,
        EnemyLeaderLost, OurLeaderLost, Reserves, EnemyReserves, Feint, Fog, Flank,
        ShieldGap, SpearLine, LooseRanks
    }
    public enum TraitAlert
    {
        None, ForestRaid, WarCry, Gap, ShieldFlank, Split, Rotation, Overreach, HeavyVolley,
        LakeRush, LakeCenter, LakeFlank
    }
    public enum BattleCause { None, Blocked, Hit, RaidWon, RaidLost, Weakened, Pressed, Regroup, Adapted, Outnumbered }
    public enum Outcome { Preparing, Active, Empty, Victory, Defeat, Withdrawn }

    // District battle trial values, not universal campaign rules. The clock is in absolute
    // unscaled seconds. Orders never move a deadline or consume random draws.
    public sealed class Skirmish
    {
        public const double Step = .5, HoldSeconds = 1;
        const int PerSoldier = 15, Cycle = 16, Volley = 8;
        readonly RandomStream rolls;
        readonly FieldPlan plan;
        public GuardTrait Trait { get; }
        static bool InMelee(BattleEvent e) => e is not (BattleEvent.Volley or BattleEvent.Barrage
            or BattleEvent.EnemyCollapse or BattleEvent.OurCollapse);

        // Preview and history use the same phase gates as damage resolution.
        public bool TraitWindow(BattleEvent e) => Trait switch
        {
            GuardTrait.Loose => e == BattleEvent.LooseRanks,
            GuardTrait.Resolute or GuardTrait.Entrenched => InMelee(e),
            GuardTrait.Encircler => e == BattleEvent.Encircle,
            GuardTrait.Cautious => e == BattleEvent.Bulwark,
            GuardTrait.Rash => e == BattleEvent.Breakthrough,
            GuardTrait.Marksman => e == BattleEvent.Barrage,
            GuardTrait.Versatile => e is BattleEvent.Encircle or BattleEvent.Ambush,
            _ => false
        };
        readonly bool shields, assault, screen, wedge, medicine, recovery;
        public int WarningTicks { get; }
        public int TerrainBonus { get; }
        public bool Stakes { get; }
        public bool RotationTriggered { get; private set; }
        readonly bool rotation;
        double start, heldSince = double.PositiveInfinity;
        public int Army { get; }
        public int Enemy { get; }
        double Ready => StartPower > 0 ? Army * (Power / StartPower) : 0;
        double Defending => Enemy * (EnemyPower / EnemyStartPower);
        public double ArmyFactor => ForceFactor(Ready);
        public double EnemyFactor => ForceFactor(Defending);

        // Fractional effective strength falls every beat. Normalize by the side's
        // own starting power so terrain and shortages aren't counted twice.
        // Wounds and deaths are settled only once, when the fight ends.
        static double ForceFactor(double count)
        {
            if (count <= 0) return 0;
            // Keep the small-army opening. The curve joins at 8 and 26 effective
            // troops, including when casualties carry either army back below them.
            if (count <= 8) return (count + 14.0) / 20;
            return count <= 26 ? (count + 3.0) / 10 : 4.9 - 40.0 / (count - 6);
        }
        public int UpkeepBefore { get; }
        public int Penalty { get; }
        public double StartPower { get; }
        public double EnemyStartPower => Enemy * PerSoldier;
        public double Power { get; private set; }
        public double EnemyPower { get; private set; }
        public int Losses { get; private set; }
        public int EnemyLosses { get; private set; }
        public int Wounded { get; private set; }
        public int Killed => Losses - Wounded;
        public int SavedFromLosses { get; private set; }
        public int SavedFromDeath { get; private set; }
        public int EnemyWounded { get; private set; }
        public int EnemyKilled => EnemyLosses - EnemyWounded;
        public Outcome Result { get; private set; }
        public bool Won => Result == Outcome.Victory;
        public bool Finished => Result != Outcome.Preparing && Result != Outcome.Active;
        public Order Selected { get; internal set; }
        public Order Last => Tick == 0 ? Selected : history[Tick-1].Used;
        public int TrickRolls { get; private set; }
        public int Tick => history.Count;
        public double NextTime => start + Step * (Tick+1);
        public bool Holding => !double.IsPositiveInfinity(heldSince);
        public double HeldFor(double now) => Math.Max(0, now-heldSince);

        public readonly struct Sample
        {
            public readonly double Ours, Theirs;
            public readonly Order Used;
            public readonly BattleEvent Event;
            public readonly TraitAlert Alert;
            public Order AlertOrder => ResponseTo(Alert);
            public readonly BattleCause Cause;
            public bool Volley => Event is BattleEvent.Volley or BattleEvent.Barrage;
            public bool Suppressed => Event == BattleEvent.OurCollapse && Used != Order.Guard;
            public readonly bool TrickWorked;
            internal Sample(Skirmish f, BattleEvent situation, bool worked)
            {
                Ours = f.Power;
                Theirs = f.EnemyPower;
                Used = f.Selected;
                Event = situation;
                Alert = f.Alert;
                Cause = f.Cause;
                TrickWorked = worked;
            }
        }
        readonly List<Sample> history = new List<Sample>();
        public IReadOnlyList<Sample> History => history;

        internal Skirmish(Manor m, District target, RandomStream random, int signalSeed = 0)
        {
            Army = m.Troops;
            Enemy = target.Defenders;
            plan = target.Plan;
            Trait = target.Trait;
            // Keep the plan reproducible across a reload without consuming a combat roll.
            if (Trait is GuardTrait.Ambusher or GuardTrait.Versatile)
                signals = new Random(unchecked(signalSeed ^ (random.Draws * 7919) ^ (target.Id * 104729)));
            shields = m.Researched(Tech.Shields);
            assault = m.Researched(Tech.Assault);
            screen = m.Researched(Tech.Screen);
            wedge = m.Researched(Tech.Wedge);
            medicine = m.Researched(Tech.Medicine);
            recovery = m.Researched(Tech.Recovery);
            WarningTicks = m.Researched(Tech.Scouts) ? 8 : 6;
            Stakes = target.Defense && m.HasEventTech(6);
            rotation = target.Defense && m.Researched(Tech.Rotation);
            TerrainBonus = target.Defense ? (m.Researched(Tech.Fortify) ? 20 : 0)
                : target.Id == 0 ? 0
                : target.Lord ? (m.Researched(Tech.Survey) ? 12 : 0)
                : (m.Researched(Tech.Guides) ? 10 : 0);
            UpkeepBefore = m.Upkeep;
            Penalty = Math.Min(35, (m.FoodShort ? 20 : 0) + (m.GoldShort ? 25 : 0));
            StartPower = Power = Army * PerSoldier * (100-Penalty) / 100.0 * (100+TerrainBonus) / 100.0;
            EnemyPower = EnemyStartPower;
            rolls = random;
            roundStart = plan.First;
            Result = Army == 0 ? Outcome.Empty : Outcome.Preparing;
        }

        internal void Begin(Order order, double now)
        {
            Selected = order;
            start = now;
            Result = Outcome.Active;
            BeginRound();
        }

        internal void Hold(bool held, double now)
        {
            if (held != Holding) heldSince = held ? now : double.PositiveInfinity;
        }

        // Commit once per window. Rendering, changing orders and drilling never reroll a plan.
        int Phase => Tick % Cycle;
        BattleEvent roundStart;
        public BattleEvent? Intent { get; private set; }
        (BattleEvent situation, BattleCause cause) response;
        public BattleCause Cause => Phase switch
        {
            < 4 when roundStart is BattleEvent.OurCollapse or BattleEvent.EnemyCollapse => BattleCause.Outnumbered,
            < 4 when Tick >= Cycle => BattleCause.Adapted,
            < Volley => BattleCause.None,
            _ => response.cause
        };
        public BattleEvent Situation => Phase switch
        {
            < 4 => roundStart,
            < Volley-1 when Trait == GuardTrait.Loose => BattleEvent.LooseRanks,
            < Volley-1 => (Tick/Cycle)%2 == 0 ? plan.Approach : plan.Alternate,
            Volley-1 => plan.Volley,
            _ => response.situation
        };

        // An alert modifies a single existing beat, never adds a hit or replaces the
        // volley / pursuit / next intent. Choose once; reading the UI has no RNG side effects.
        readonly Random signals;
        static readonly int[] raidBeats = { 2, 4, 5, 14, 15, 0 };
        int alertBeat;
        TraitAlert planned;
        public TraitAlert Alert => Result == Outcome.Active && Phase+1 == alertBeat &&
            Situation is not (BattleEvent.EnemyCollapse or BattleEvent.OurCollapse)
            ? planned : TraitAlert.None;
        public Order AlertOrder => ResponseTo(Alert);
        public static Order ResponseTo(TraitAlert alert) => alert switch
        {
            TraitAlert.Gap or TraitAlert.ShieldFlank or TraitAlert.LakeFlank => Order.Trick,
            TraitAlert.Split or TraitAlert.Rotation or TraitAlert.LakeCenter => Order.Attack,
            _ => Order.Guard
        };

        void PlanAlert()
        {
            (alertBeat, planned) = Trait switch
            {
                GuardTrait.Ambusher => (raidBeats[signals.Next(Tick == 0 ? 5 : 6)], TraitAlert.ForestRaid),
                GuardTrait.Resolute => (Tick == 0 ? 3 : 5, TraitAlert.WarCry),
                GuardTrait.Loose => (5, TraitAlert.Gap),
                GuardTrait.Entrenched => (Tick == 0 ? 3 : 5, TraitAlert.ShieldFlank),
                GuardTrait.Encircler => (5, TraitAlert.Split),
                GuardTrait.Cautious => (5, TraitAlert.Rotation),
                GuardTrait.Rash => (5, TraitAlert.Overreach),
                GuardTrait.Marksman => (Volley, TraitAlert.HeavyVolley),
                GuardTrait.Versatile => (5, signals.Next(3) switch
                {
                    0 => TraitAlert.LakeRush, 1 => TraitAlert.LakeCenter, _ => TraitAlert.LakeFlank
                }),
                _ => (0, TraitAlert.None)
            };
        }

        // A slow frame must not resolve an unseen signal. Start its one beat on
        // first paint only; re-paints and changing orders cannot extend that beat.
        int displayed = -1;
        bool requireDisplay;
        public void RequireAlertDisplay() => requireDisplay = true;
        public bool ShowAlert(double now)
        {
            if (Alert == TraitAlert.None || displayed == Tick) return false;
            displayed = Tick;
            if (requireDisplay) start = Math.Max(start, now-Step*Tick);
            return true;
        }

        void BeginRound()
        {
            PlanAlert();
            roundStart = Intent ?? plan.First;
            Intent = null;
            // Use unrounded, live troop equivalents, not raw power or the attack multiplier.
            double ours = Ready, theirs = Defending;
            double strong = Math.Max(ours, theirs), weak = Math.Min(ours, theirs);
            if (strong-weak < 3 || strong < 2*weak) return;
            bool overwhelming = strong >= 3*weak;
            // Only a weaker garrison checks its trait. Never add a second draw.
            int chance = (theirs < ours ? Trait : GuardTrait.None) switch
            {
                GuardTrait.Loose => overwhelming ? 95 : 85,
                GuardTrait.Resolute => overwhelming ? 70 : 50,
                _ => overwhelming ? 90 : 75
            };
            if (rolls.Next(100) < chance)
                roundStart = ours < theirs ? BattleEvent.OurCollapse : BattleEvent.EnemyCollapse;
        }

        // The defender sees committed orders through beat 12, not the player's next click.
        BattleEvent CounterOrder()
        {
            int charge = Defending > Ready ? 2 : 0;
            int wall = Defending < Ready ? 2 : 0;
            int divide = 0;
            for (int i=Tick-12; i<Tick; i++)
            {
                var beat = history[i];
                if (beat.Suppressed) continue;
                switch (beat.Used)
                {
                    case Order.Attack: wall++; break;
                    case Order.Guard: divide++; break;
                    case Order.Trick: charge++; break;
                }
            }
            if (charge >= wall && charge >= divide) return BattleEvent.EnemyCharge;
            if (divide >= wall) return BattleEvent.Divide;
            return BattleEvent.Bulwark;
        }

        // A single committed draw after the volley. Never roll from the UI or
        // retry a duplicate: remove ineligible entries before sampling.
        static readonly (BattleEvent Event, int Blocked, int Hit)[] aftermath =
        {
            (BattleEvent.Opening,         12,  0),
            (BattleEvent.Brace,            0, 24),
            (BattleEvent.ShieldGap,       12,  0),
            (BattleEvent.EnemyLeaderLost,  7,  3),
            (BattleEvent.OurLeaderLost,    3,  7),
            (BattleEvent.Reserves,        16, 10),
            (BattleEvent.EnemyReserves,   10, 16),
            (BattleEvent.Feint,           12, 16),
            (BattleEvent.Fog,              8,  6),
            (BattleEvent.SpearLine,       10,  8),
            (BattleEvent.Flank,           10, 10)
        };
        BattleEvent? lastAftermath;
        bool ourLeaderLost, enemyLeaderLost;

        BattleEvent DrawAftermath(bool blocked)
        {
            int Weight((BattleEvent Event, int Blocked, int Hit) item)
            {
                if (item.Event == lastAftermath ||
                    (item.Event == BattleEvent.OurLeaderLost && ourLeaderLost) ||
                    (item.Event == BattleEvent.EnemyLeaderLost && enemyLeaderLost)) return 0;
                return blocked ? item.Blocked : item.Hit;
            }
            int total = 0;
            foreach (var item in aftermath) total += Weight(item);
            int roll = rolls.Next(total);
            foreach (var item in aftermath)
            {
                roll -= Weight(item);
                if (roll >= 0) continue;
                lastAftermath = item.Event;
                ourLeaderLost |= item.Event == BattleEvent.OurLeaderLost;
                enemyLeaderLost |= item.Event == BattleEvent.EnemyLeaderLost;
                return item.Event;
            }
            throw new InvalidOperationException("Empty battle event pool");
        }

        (BattleEvent, BattleCause) Pursuit()
        {
            int raids = 0, attacks = 0;
            for (int i=Tick-4; i<Tick; i++)
            {
                var beat = history[i];
                if (beat.Used == Order.Trick) raids += beat.TrickWorked ? 1 : -1;
                else if (beat.Used == Order.Attack) attacks++;
            }
            if (raids > 0) return (BattleEvent.Rout, BattleCause.RaidWon);
            if (raids < 0) return (BattleEvent.Exposed, BattleCause.RaidLost);
            if (EnemyPower * 3 <= EnemyStartPower) return (BattleEvent.Rout, BattleCause.Weakened);
            return attacks >= 2 ? (BattleEvent.Charge, BattleCause.Pressed)
                                : (BattleEvent.Standoff, BattleCause.Regroup);
        }

        public bool Opening => Situation == BattleEvent.Opening;
        public int TrickChance => Alert switch
        {
            TraitAlert.ShieldFlank or TraitAlert.LakeFlank => 85,
            TraitAlert.Rotation => 35,
            _ => Situation == BattleEvent.OurCollapse ? 0 : plan.TrickBonus + BaseChance
        };
        int BaseChance => Situation switch
        {
            BattleEvent.Opening => 75,
            BattleEvent.Feint => 15,
            BattleEvent.Fog => 70,
            BattleEvent.Flank => 65,
            BattleEvent.Bulwark => 65,
            BattleEvent.Brace => plan.BraceChance,
            _ => 50
        };
        public int VolleyIn => (Volley-1-Phase+Cycle)%Cycle+1;
        public int ResponseBeatsLeft => Phase >= Volley || Cause != BattleCause.None ? 4 - Phase%4 : 0;
        public Order Formation => Situation switch
        {
            BattleEvent.Opening or BattleEvent.Encircle or BattleEvent.Ambush or BattleEvent.Divide
                or BattleEvent.Feint or BattleEvent.Fog => Order.Trick,
            BattleEvent.Brace or BattleEvent.Standoff or BattleEvent.Volley
                or BattleEvent.Bulwark or BattleEvent.Barrage or BattleEvent.Flank => Order.Guard,
            _ => Order.Attack
        };
        double VolleyFactor => Stakes && Tick == Volley - 1 ? .7 : 1;
        double FrontalCounter => Trait == GuardTrait.Resolute && InMelee(Situation) && Selected == Order.Attack ? .5 : 0;
        bool Fortified => Trait == GuardTrait.Entrenched && InMelee(Situation);
        public double Incoming => EnemyFactor * (Alert switch
        {
            TraitAlert.ForestRaid => 7,
            TraitAlert.WarCry or TraitAlert.LakeRush => 6,
            TraitAlert.Overreach => 5,
            TraitAlert.HeavyVolley => 10,
            _ => FrontalCounter + BaseIncoming
        });
        double BaseIncoming => Situation switch
        {
            BattleEvent.Volley or BattleEvent.Barrage => plan.VolleyHit * VolleyFactor,
            BattleEvent.EnemyCharge or BattleEvent.OurCollapse => 4.5,
            BattleEvent.EnemyCollapse => 0,
            BattleEvent.EnemyLeaderLost => 1,
            BattleEvent.SpearLine when Selected == Order.Attack => 1,
            BattleEvent.EnemyReserves => 4,
            BattleEvent.Fog => 1.5,
            BattleEvent.Feint when Selected == Order.Trick => 4,
            BattleEvent.Divide => 3,
            BattleEvent.Rush => 4,
            BattleEvent.Bulwark => 2.5,
            BattleEvent.Breakthrough => 3.5,
            BattleEvent.Ambush when Selected == Order.Attack => 3,
            BattleEvent.Clash or BattleEvent.Exposed => 3,
            BattleEvent.Rout => 1.5,
            _ => 2
        };
        double AttackDamage => (Alert switch
        {
            TraitAlert.Split => 5,
            TraitAlert.Rotation or TraitAlert.LakeCenter => 6,
            _ => BaseAttack
        }) * (Fortified ? .9 : 1) * (assault ? 1.1 : 1) * (wedge && EnemyPower * 2 < EnemyStartPower ? 1.08 : 1);
        double BaseAttack => Situation switch
        {
            BattleEvent.Clash => 3.5,
            BattleEvent.Charge => plan.ChargeHit,
            BattleEvent.Rush => 4,
            BattleEvent.Bulwark => 2,
            BattleEvent.Divide => 5,
            BattleEvent.Reserves => 5,
            BattleEvent.ShieldGap => 6,
            BattleEvent.SpearLine => 4,
            BattleEvent.EnemyLeaderLost => 4,
            BattleEvent.Fog => 1.5,
            BattleEvent.Flank => 2,
            BattleEvent.Standoff or BattleEvent.LooseRanks or BattleEvent.Ambush or BattleEvent.Encircle or BattleEvent.Breakthrough => 2,
            _ => 3
        };
        public double GuardDamage => (Alert switch
        {
            TraitAlert.ForestRaid or TraitAlert.WarCry or TraitAlert.LakeRush
                or TraitAlert.Overreach or TraitAlert.HeavyVolley => EnemyFactor,
            TraitAlert.Split => 2 * EnemyFactor,
            _ => BaseGuard
        }) * (shields ? .9 : 1);
        double BaseGuard => Situation switch
        {
            BattleEvent.Volley or BattleEvent.Barrage => plan.CoveredHit * EnemyFactor * VolleyFactor,
            BattleEvent.EnemyCharge => 1.5 * EnemyFactor,
            BattleEvent.EnemyReserves => EnemyFactor,
            BattleEvent.Encircle or BattleEvent.Divide => Incoming * .8,
            _ => Incoming * plan.GuardRate
        };

        internal void Advance(double now)
        {
            // A simultaneous tick beats withdrawal. Catch up only to the hold deadline,
            // not to the end of a delayed frame.
            double until = Math.Min(now, heldSince + HoldSeconds);
            while (Result == Outcome.Active && NextTime <= until)
            {
                if (requireDisplay && Alert != TraitAlert.None && displayed != Tick) break;
                Resolve();
            }
            if (Result == Outcome.Active && now >= heldSince + HoldSeconds)
                Finish(Outcome.Withdrawn);
        }

        void Resolve()
        {
            var situation = Situation;
            double taken = Incoming, dealt = AttackDamage;
            bool success = false;
            if (situation == BattleEvent.OurCollapse)
            {
                // The line can still take cover or withdraw, but cannot strike or roll a raid.
                dealt = 0;
                if (Selected == Order.Guard) taken = GuardDamage;
            }
            else switch (Selected)
            {
                case Order.Guard:
                    taken = GuardDamage;
                    dealt = Alert switch
                    {
                        TraitAlert.WarCry or TraitAlert.LakeRush => 3,
                        TraitAlert.Overreach => 4,
                        _ => situation is BattleEvent.Breakthrough or BattleEvent.EnemyCharge or BattleEvent.EnemyReserves ? 2 : 1
                    };
                    break;
                case Order.Trick:
                    TrickRolls++;
                    success = rolls.Next(100) < TrickChance;
                    dealt = !success ? 1 : situation switch
                    {
                        BattleEvent.Bulwark or BattleEvent.Flank or BattleEvent.LooseRanks => 6,
                        BattleEvent.Standoff or BattleEvent.Encircle or BattleEvent.Divide => 3,
                        _ => 5
                    };
                    if (success) dealt = Alert switch
                    {
                        TraitAlert.Gap => 8,
                        TraitAlert.ShieldFlank or TraitAlert.LakeFlank => 7,
                        TraitAlert.Rotation => 3,
                        _ => Fortified ? dealt+1 : dealt
                    };
                    if (!success) taken *= 1.5;
                    if (screen) taken *= .92;
                    break;
            }
            if (situation == BattleEvent.EnemyCollapse) dealt *= 1.5;
            if (situation == BattleEvent.OurLeaderLost) dealt *= .5;
            // Price both hits from the same pre-beat state, never after the
            // opponent's hit. Advance() repeats this for each overdue beat.
            dealt *= ArmyFactor;
            Power = Remaining(Power, taken);
            EnemyPower = Remaining(EnemyPower, dealt);
            if (rotation && !RotationTriggered && Power > 0 && Power * 2 < StartPower)
            {
                RotationTriggered = true;
                Power += StartPower * .08;
            }
            history.Add(new Sample(this, situation, success));
            if (Power == 0) Finish(Outcome.Defeat); // trial tie-break: defender holds
            else if (EnemyPower == 0) Finish(Outcome.Victory);
            else if (Phase == 0 && start+Step*Tick < heldSince+HoldSeconds) BeginRound();
            else if (Phase == Volley && start+Step*Tick < heldSince+HoldSeconds)
            {
                bool blocked = Selected == Order.Guard;
                response = (DrawAftermath(blocked), blocked ? BattleCause.Blocked : BattleCause.Hit);
            }
            else if (Phase == Volley+4)
            {
                response = Pursuit();
                Intent = CounterOrder();
            }
        }

        // A floating-point residue must not grant an extra beat in a draw.
        static double Remaining(double power, double damage) => power-damage <= 1e-9 ? 0 : power-damage;

        // 军力决定胜负。救护只在结算伤亡时生效，乘系数后再取整。
        static int Casualties(int n, double left, double initial, bool treated = false) =>
            (int)Math.Round(n * (initial-left) / initial * (treated ? .8 : 1), MidpointRounding.AwayFromZero);

        // Split the already rounded total once. Do not roll RNG or round fatalities separately.
        static int WoundedCount(int losses, Outcome outcome, bool rescued = false)
        {
            int percent = outcome switch
            {
                Outcome.Victory => 75,
                Outcome.Withdrawn => 50,
                Outcome.Defeat => 25,
                _ => throw new ArgumentOutOfRangeException(nameof(outcome))
            };
            // 战后收容按比例减少阵亡，释放的份额转为受伤。仍只对伤兵数取整。
            if (rescued) percent += (100 - percent) / 5;
            return (losses * percent + 50) / 100;
        }

        void Finish(Outcome result)
        {
            Result = result;
            Intent = null;
            heldSince = double.PositiveInfinity;
            Losses = Casualties(Army, Power, StartPower, medicine);
            SavedFromLosses = medicine ? Casualties(Army, Power, StartPower) - Losses : 0;
            EnemyLosses = Casualties(Enemy, EnemyPower, EnemyStartPower);
            Wounded = WoundedCount(Losses, result, recovery);
            SavedFromDeath = recovery ? Wounded - WoundedCount(Losses, result) : 0;
            // On withdrawal the defenders hold the field. Their losses are report-only.
            EnemyWounded = WoundedCount(EnemyLosses, Won ? Outcome.Defeat : Outcome.Victory);
        }
    }
}
