using System;
using Fief;
using UnityEngine;

// Editor-only. Run with -executeMethod DomainChecks.Run or from the Tools menu.
// This checks the playable fixture, not the balance of the design examples.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class DomainChecks
{
    const int Farm = 0, Trade = 1, Study = 2, Drill = 3;
    const int Field = 4, House = 5, NewHouse = 7, NewField = 8, Fertile = 9;
    static int checks;

    [UnityEditor.MenuItem("Tools/Fief/Check monthly simulation")]
    public static void Run()
    {
        checks = 0;
        Arrivals();
        Assignments();
        Construction();
        Growth();
        Recovery();
        Season();
        Debug.Log($"[Fief] PASS: {checks} domain checks.");
    }

    static void Expect(bool ok, string rule)
    {
        if (!ok) throw new InvalidOperationException($"[Fief] Failed #{checks + 1}: {rule}");
        checks++;
    }

    static void Invariants(Manor m)
    {
        int working = 0;
        for (int j = Farm; j <= Drill; j++)
        {
            int n = m.Workers(j);
            Expect(0 <= m.Locked(j) && m.Locked(j) <= n && n <= m.Slots(j), $"job capacity {j}");
            working += n;
        }
        Expect(m.Idle + working == m.Housed && m.Housed + m.Tents == m.Population, "resident accounting");
        Expect(m.AtJob(Farm, 2) == 0 && m.AtJob(Trade, 0) == 0 && m.AtJob(Drill, 0) == 0
            && m.AtJob(Study, 2) == m.Workers(Study), "class eligibility");
        int space = m.Count(0) + 2 * m.Count(1) + 5 * m.Count(2);
        int waiting = m.Waiting(0) + 2 * m.Waiting(1) + 5 * m.Waiting(2);
        Expect(space == m.HousingNeeded && space - waiting == m.HousingUsed
            && m.HousingUsed <= m.HousingCap, "shared housing by class");
        int harvest = 0;
        foreach (int site in new[] { Field, NewField, Fertile })
            harvest += m.SiteWorkers(site) * m.Yield(site);
        Expect(harvest == m.Harvest, "harvest from final sites only");
    }

    // Read the preview twice, then settle. New arrivals at month end cannot eat retroactively.
    static void Settle(Manor m)
    {
        Invariants(m);
        int month = m.Month, food = m.Food, gold = m.Gold, points = m.Science;
        int df = m.FoodDelta, dg = m.GoldDelta, ds = m.ScienceDelta, army = m.Troops + m.Recruits;
        Expect(df == m.FoodDelta && dg == m.GoldDelta && ds == m.ScienceDelta
            && food == m.Food && gold == m.Gold && points == m.Science, "read-only preview");
        m.EndMonth();
        Expect(m.Month == month % 12 + 1, "advance one month");
        Expect(m.Food == food + df && m.Gold == gold + dg && m.Science == points + ds && m.Troops == army,
            $"month {month}: preview equals ledger, no double charges");
    }

    static void Arrivals()
    {
        var declined = new Manor();
        var accepted = new Manor();
        int residents = declined.Population;
        accepted.Arrive(4);
        Expect(accepted.Population == residents + 4 && accepted.Count(0) == declined.Count(0) + 4,
            "refugees are serfs");
        Expect(accepted.Tents > 0 && accepted.Idle > 0 && accepted.Harvest == declined.Harvest,
            "acceptance is not a farm assignment");
        Expect(accepted.Rations * residents == declined.Rations * accepted.Population,
            "everyone eats, including tents");
        Settle(declined);
        Settle(accepted);
        Expect(accepted.Food < declined.Food, "unassigned arrivals cost food");
        Debug.Log($"[Fief] First close (no construction), food: declined {declined.Food}, accepted {accepted.Food}.");

        // One free space: skip the noble and freeman. Seven new spaces: revisit both before the last serf.
        var q = new Manor();
        q.Arrive(2, 1, 1);
        Expect(q.Waiting(2) == 1 && q.Waiting(1) == 1 && q.Waiting(0) == 1, "skip, do not evict");
        Expect(q.Build(NewHouse) && q.Waiting(2) == 0 && q.Waiting(1) == 0 && q.Waiting(0) == 1,
            "preserve mixed-batch order on rehousing");
        Invariants(q);
    }

    static void Assignments()
    {
        var m = new Manor();
        m.SetAuto(false);
        int original = m.Workers(Farm);
        m.Assign(Farm, original - 1);
        m.Assign(Study, 1);
        Expect(m.Workers(Study) == 0, "a serf cannot work in the observatory");
        m.SetHigh(Farm, true);
        m.SetAuto(true);
        Expect(m.Workers(Farm) == original - 1 && m.Idle == 1, "manual withdrawal beats auto-fill");
        Settle(m);
        Expect(m.Held == 1 && m.Idle >= 1, "manual withdrawal survives a month");

        m = new Manor();
        m.Assign(Farm, original - 1);
        m.Fill();
        Expect(m.Workers(Farm) == original && m.Held == 0 && !m.Auto, "one-off fill can reuse withdrawn workers");
        m.Assign(Trade, m.Workers(Trade) - 1);
        m.Assign(Study, 1);
        Expect(m.Workers(Study) == 1 && m.ScienceDelta > 0, "knight can leave trade for research");
        Settle(m);

        m = new Manor();
        Expect(m.Build(NewHouse) && m.Build(NewField), "create room for flexible workers");
        m.Assign(Farm, m.Slots(Farm));
        m.Assign(Trade, m.Workers(Trade) - 1);
        m.Arrive(0, 1);
        Expect(m.Workers(Farm) == original, "unmet manual requests do not turn into targets");
        m.SetHigh(Trade, true);
        m.SetAuto(true);
        Expect(m.Workers(Trade) == m.Slots(Trade) && m.Workers(Farm) == original && m.Held == 1,
            "new freeman takes priority trade vacancy, withdrawn knight remains idle");
    }

    static void Construction()
    {
        var m = new Manor();
        int cash = m.Gold, fee = m.TechCost(Farm);
        Expect(!m.Build(Field) && !m.Research(Farm) && m.Gold == cash, "no unpaid or locked upgrade");
        m.Reward(0, 0, fee);
        Expect(m.Research(Farm) && m.Science == 0 && !m.Research(Farm)
            && m.Level(Field) == 1 && m.Gold == cash, "research only unlocks");
        int cost = m.Cost(Field), workers = m.Workers(Farm);
        Expect(m.Build(Field) && m.Gold == cash - cost && m.Level(Field) == 2
            && m.Workers(Farm) == workers, "pay once and reassign on upgrade");
        m.Reward(0, m.Cost(NewHouse) - 1 - m.Gold);
        int left = m.Gold;
        Expect(!m.Build(NewHouse) && m.Gold == left && m.Level(NewHouse) == 0, "no construction on credit");
        m.Reward(0, 1);
        Expect(m.Build(NewHouse) && m.Gold == 0 && m.Level(House) == 1, "exact price is enough");
        Settle(m);

        m = new Manor();
        int troops = m.Troops, upkeep = m.Upkeep, people = m.Population;
        Expect(m.Dismiss(troops) && m.Troops == 0 && m.Upkeep == 0 && upkeep > 0 && m.Recruits > 0,
            "no fee on anticipated recruits");
        Expect(m.Population == people && !m.Dismiss(1) && m.Troops == 0, "no negative troops or lost civilians");
        Settle(m);
    }

    static void Growth()
    {
        // Same seed and same housed population. Test a second village with extra tents:
        // its new shortage must not cancel this month's growth or use the tents as a growth base.
        int added = 0;
        for (int seed = 1; seed <= 12; seed++)
        {
            var housed = new Manor(seed);
            var crowded = new Manor(seed);
            housed.Arrive(1);
            crowded.Arrive(101);
            int initial = housed.Population;
            housed.EndMonth();
            crowded.EndMonth();
            Expect(!housed.FoodShort && crowded.FoodShort && crowded.Population == housed.Population + 100,
                "identical growth despite tents and a new shortage");
            added += housed.Population - initial;
        }
        Expect(added > 0, "seeded villages have some natural growth");
    }

    // Inject event adjustments to hit exact boundaries without depending on trial balance parameters.
    static void CloseAt(Manor m, int food, int gold)
    {
        m.Reward(food - m.FoodDelta - m.Food, gold - m.GoldDelta - m.Gold);
        Settle(m);
        Expect(m.Food == food && m.Gold == gold, "carry exact balances, including debt");
    }

    static void Recovery()
    {
        var m = new Manor();
        CloseAt(m, -2, -2);
        Expect(m.FoodShort && m.GoldShort && m.Upkeep > 0, "both penalties, no free army");
        int people = m.Population, troops = m.Troops;
        CloseAt(m, 0, -1);
        Expect(m.FoodShort && m.GoldShort && m.Population == people && m.Troops == troops,
            "first nonnegative month is not recovery");
        CloseAt(m, -1, 0);
        Expect(m.FoodShort && m.GoldShort, "relapse resets only food");
        CloseAt(m, 0, 0);
        Expect(m.FoodShort && !m.GoldShort, "gold recovers independently");
        CloseAt(m, 0, 0);
        Expect(!m.FoodShort && !m.GoldShort && m.Population == people, "growth resumes only next month");
    }

    static void Season()
    {
        var m = new Manor(17);
        m.SetAuto(false);
        m.Arrive(4);
        Expect(m.Build(NewHouse) && m.Tents == 0, "rehouse in the same turn");
        int original = m.Workers(Farm);
        m.Assign(Farm, original - 1);
        m.Assign(Farm, original);
        int locked = m.Locked(Farm), before = m.Harvest, stock = m.Food;
        Expect(locked > 0 && m.Build(Fertile), "manually locked farm workers and a better site");
        Expect(m.SiteWorkers(Fertile) > 0 && m.Workers(Farm) == original && m.Harvest > before
            && m.Locked(Farm) == locked && m.Food == stock, "move to higher yield, preserve lock and stock");
        Debug.Log($"[Fief] With auto-fill off: {original} farmers, {locked} locked; regular/river " +
            $"{m.SiteWorkers(Field)}/{m.SiteWorkers(Fertile)}, yield {before}->{m.Harvest}, stock {m.Food}.");
        m.Assign(Farm, m.Slots(Farm));
        int employed = m.Workers(Farm), residents = m.Population;
        Expect(employed > original, "newly housed workers can work today");
        m.SetHigh(Trade, true);
        m.SetAuto(true);
        Settle(m);
        Expect(m.Locked(Farm) > 0 && m.Workers(Farm) >= employed, "cross-month resource lock");
        m.Unlock(Farm);
        Expect(m.Locked(Farm) == 0 && m.Workers(Farm) >= employed, "unlock does not withdraw");
        for (int i = 1; i < 6; i++) Settle(m);
        Invariants(m);
        Expect(m.Month == 9 && m.Population >= residents && !m.FoodShort && !m.GoldShort,
            "play March through August without a shortage");
        Debug.Log($"[Fief] After six months: residents {residents}->{m.Population}, food {m.Food}, gold {m.Gold}, troops {m.Troops}.");
    }
}
