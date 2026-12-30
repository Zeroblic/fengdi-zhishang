using System;
using System.Collections.Generic;

namespace Fief
{
    public enum Order { Attack, Guard, Trick }
    public enum BattleEvent { Clash, Standoff, Volley, Opening, Charge, Rout }
    public enum Outcome { Preparing, Active, Empty, Victory, Defeat, Withdrawn }

    // East bank trial values, not universal campaign rules. The clock is in absolute
    // unscaled seconds. Orders never move a deadline or consume random draws.
    public sealed class Skirmish
    {
        public const double Step = .5, HoldSeconds = 1;
        const int PerSoldier = 15, Cycle = 16, Volley = 8;
        const double CasualtyRate = .30;
        readonly RandomStream rolls;
        readonly bool shields, assault, screen;
        public int WarningTicks { get; }
        public int TerrainBonus { get; }
        double start, heldSince = double.PositiveInfinity;
        public int Army { get; }
        public int Enemy { get; }
        public int UpkeepBefore { get; }
        public int Penalty { get; }
        public double StartPower { get; }
        public double EnemyStartPower => Enemy * PerSoldier;
        public double Power { get; private set; }
        public double EnemyPower { get; private set; }
        public int Losses { get; private set; }
        public int EnemyLosses { get; private set; }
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
            public bool Volley => Event == BattleEvent.Volley;
            public readonly bool TrickWorked;
            internal Sample(Skirmish f, BattleEvent situation, bool worked)
            {
                Ours = f.Power;
                Theirs = f.EnemyPower;
                Used = f.Selected;
                Event = situation;
                TrickWorked = worked;
            }
        }
        readonly List<Sample> history = new List<Sample>();
        public IReadOnlyList<Sample> History => history;

        internal Skirmish(Manor m, District target, RandomStream random)
        {
            Army = m.Troops;
            Enemy = target.Defenders;
            shields = m.Researched(Tech.Shields);
            assault = m.Researched(Tech.Assault);
            screen = m.Researched(Tech.Screen);
            WarningTicks = m.Researched(Tech.Scouts) ? 8 : 6;
            TerrainBonus = target.Lord ? (m.Researched(Tech.Survey) ? 12 : 0)
                : (m.Researched(Tech.Guides) ? 10 : 0);
            UpkeepBefore = m.Upkeep;
            Penalty = Math.Min(35, (m.FoodShort ? 20 : 0) + (m.GoldShort ? 25 : 0));
            StartPower = Power = Army * PerSoldier * (100-Penalty) / 100.0 * (100+TerrainBonus) / 100.0;
            EnemyPower = EnemyStartPower;
            rolls = random;
            Result = Army == 0 ? Outcome.Empty : Outcome.Preparing;
        }

        internal void Begin(Order order, double now)
        {
            Selected = order;
            start = now;
            Result = Outcome.Active;
        }

        internal void Hold(bool held, double now)
        {
            if (held != Holding) heldSince = held ? now : double.PositiveInfinity;
        }

        // The eight-second pattern repeats on retries. The first four beats press
        // forward, shields close for the volley, then the flanks open for two seconds.
        int Phase => Tick % Cycle;
        // Lock the pursuit event at the boundary, not on each hit.
        public BattleEvent Situation => Phase switch
        {
            < 4 => BattleEvent.Clash,
            < Volley-1 => BattleEvent.Standoff,
            Volley-1 => BattleEvent.Volley,
            < Volley+4 => BattleEvent.Opening,
            Volley+4 => EnemyPower * 3 <= EnemyStartPower ? BattleEvent.Rout : BattleEvent.Charge,
            _ => history[Tick-1].Event
        };
        public bool Opening => Situation == BattleEvent.Opening;
        public int TrickChance => Opening ? 75 : 50;
        public int VolleyIn => (Volley-1-Phase+Cycle)%Cycle+1;
        public int OpeningEndsIn => Volley+4-Phase;
        public Order Formation => Opening ? Order.Trick : Phase >= 4 && Phase < Volley ? Order.Guard : Order.Attack;
        public double Incoming => Situation switch
        {
            BattleEvent.Volley => 6,
            BattleEvent.Clash => 3,
            BattleEvent.Rout => 1.5,
            _ => 2
        };
        double AttackDamage => (Situation switch
        {
            BattleEvent.Clash or BattleEvent.Charge => 3.5,
            BattleEvent.Standoff => 2,
            _ => 3
        }) * (assault ? 1.1 : 1);
        public double GuardDamage => (VolleyIn == 1 ? 2 : Incoming * .5) * (shields ? .9 : 1);

        internal void Advance(double now)
        {
            // A simultaneous tick beats withdrawal. Catch up only to the hold deadline,
            // not to the end of a delayed frame.
            double until = Math.Min(now, heldSince + HoldSeconds);
            while (Result == Outcome.Active && NextTime <= until) Resolve();
            if (Result == Outcome.Active && now >= heldSince + HoldSeconds)
                Finish(Outcome.Withdrawn);
        }

        void Resolve()
        {
            var situation = Situation;
            double taken = Incoming, dealt = AttackDamage;
            bool success = false;
            switch (Selected)
            {
                case Order.Guard:
                    taken = GuardDamage; // stone bridge shelters the line during a volley
                    dealt = 1;
                    break;
                case Order.Trick:
                    TrickRolls++;
                    success = rolls.Next(100) < TrickChance;
                    dealt = success ? 5 : 1;
                    if (!success) taken *= 1.5;
                    if (screen) taken *= .92;
                    break;
            }
            Power = Math.Max(0, Power-taken);
            EnemyPower = Math.Max(0, EnemyPower-dealt);
            history.Add(new Sample(this, situation, success));
            if (Power == 0) Finish(Outcome.Defeat); // trial tie-break: defender holds
            else if (EnemyPower == 0) Finish(Outcome.Victory);
        }

        static int Casualties(int n, double left, double initial) =>
            (int)Math.Round(n * (initial-left) * CasualtyRate / initial, MidpointRounding.AwayFromZero);

        void Finish(Outcome result)
        {
            Result = result;
            heldSince = double.PositiveInfinity;
            Losses = Casualties(Army, Power, StartPower);
            EnemyLosses = Casualties(Enemy, EnemyPower, EnemyStartPower);
        }
    }
}
