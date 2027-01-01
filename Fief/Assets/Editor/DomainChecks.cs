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
        Purchases();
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
            Expect(0 <= n && n <= m.Slots(j), $"job capacity {j}");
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
        foreach (int site in new[] { Field, NewHouse, NewField, Fertile, Manor.EastBank })
            harvest += m.SiteWorkers(site) * m.Yield(site);
        Expect(harvest == m.Harvest, "harvest from final sites only");
    }

    // Read the preview twice, then settle. Purchases are already paid; idle workers and tents also consume rations.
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

    // Four residents across four different buildings.
    internal static Manor Staffed()
    {
        var m = new Manor();
        Staff(m);
        return m;
    }

    internal static void Staff(Manor m)
    {
        Expect(m.Move(-1, 0, Field) && m.Move(-1, 1, 2) && m.Move(-1, 1, 3) && m.Move(-1, 2, 1),
            "manual opening jobs");
    }

    static void Arrivals()
    {
        var m = new Manor();
        Expect(m.Population == 4 && m.Count(0) == 1 && m.Count(1) == 2 && m.Count(2) == 1 &&
            m.Housed == 4 && m.Idle == 4 && m.HousingUsed == 10 && m.Troops == 0, "small unstaffed start");
        Expect(m.Slots(Farm) == 1 && m.Slots(Trade) == 1 && m.Slots(Study) == 1 && m.Slots(Drill) == 1, "one each");
        m.Arrive(2, 1, 1);
        Expect(m.Idle == 7 && m.Waiting(2) == 1 && m.HousingUsed == 14 && m.Rations == 16,
            "skip over a knight needing five units");
        m.Arrive(1);
        Expect(m.Tents == 2 && m.SiteWorkers(-1, 0) == 3, "no tent worker on card");
        Expect(m.Build(NewHouse) && m.Tents == 0 && m.HousingUsed == 20 && m.Idle == 9,
            "house the queue, leave jobs empty");
        Settle(m);
    }

    static void Assignments()
    {
        var m = new Manor();
        Expect(!m.Move(-1, 0, 1) && !m.Move(-1, 0, 2) && !m.Move(-1, 0, 3) &&
            !m.Move(-1, 2, Field) && !m.Move(-1, 1, 1), "eligibility");
        Expect(!m.Move(-1, 3, Field) && !m.Move(-1, -1, Field) && !m.Move(-1, 0, 0) &&
            !m.Move(-1, 0, 7) && !m.Move(-1, 0, 99) && !m.Move(9, 0, 4), "invalid targets or source");
        Expect(m.Move(-1, 0, Field) && !m.Move(-1, 1, Field) && m.SiteWorkers(Field, 0) == 1, "no replacement");
        Expect(m.Move(-1, 2, 3) && !m.Move(3, 2, Field) && m.Move(3, 2, 1) &&
            m.SiteWorkers(3) == 0 && m.ScienceDelta == 3, "transfer knight");
        Expect(m.Move(-1, 1, 3) && !m.Move(1, 2, 3) && m.SiteWorkers(1, 2) == 1, "failed drop keeps source");
        Expect(m.Move(3, 1, -1) && !m.Move(3, 1, -1), "withdraw exactly once");
        Settle(m);
        Expect(m.Idle == 2 && m.Workers(Trade) == 0, "no refill");
        m.Reward(0, 0, 6);
        Expect(m.Research(0) && m.Build(Field) && m.SiteWorkers(Field, 0) == 1 && m.Capacity(Field) == 2,
            "upgrade preserves worker and empty new slot");
        Expect(m.Move(Field, 0, -1) && m.Move(-1, 0, Field, true) && m.SiteWorkers(Field) == 1,
            "shift will not borrow a freeman");
        Expect(m.Move(-1, 1, Field, true) && m.SiteWorkers(-1, 1) == 1, "fill until full");
        Expect(m.Move(Field, 0, -1) && m.Move(Field, 1, -1) && m.Move(-1, 1, Field, true) &&
            m.SiteWorkers(Field, 1) == 2 && m.Move(Field, 1, -1, true), "two in and two out");
        Settle(m);
    }

    static void Construction()
    {
        var m = Staffed();
        int cash = m.Gold, fee = m.TechCost(Farm);
        Expect(!m.Build(Field) && !m.Research(Farm) && m.Gold == cash, "no unpaid or locked upgrade");
        m.Reward(0, 0, fee);
        Expect(m.Research(Farm) && m.Science == 0 && !m.Research(Farm)
            && m.Level(Field) == 1 && m.Gold == cash, "research only unlocks");
        int cost = m.Cost(Field), workers = m.Workers(Farm);
        Expect(m.Build(Field) && m.Gold == cash - cost && m.Level(Field) == 2
            && m.Workers(Farm) == workers, "pay once and retain workers on upgrade");
        m.Reward(0, m.Cost(NewHouse) - 1 - m.Gold);
        int left = m.Gold;
        Expect(!m.Build(NewHouse) && m.Gold == left && m.Level(NewHouse) == 0, "no construction on credit");
        m.Reward(0, 1);
        Expect(m.Build(NewHouse) && m.Gold == 0 && m.Level(House) == 1, "exact price is enough");
        Settle(m);

        m = Staffed();
        Expect(m.Troops == 0 && m.Upkeep == 0, "no opening garrison");
        Settle(m);
        int troops = m.Troops, upkeep = m.Upkeep, people = m.Population;
        Expect(m.Dismiss(troops) && m.Troops == 0 && m.Upkeep == 0 && upkeep > 0 && m.Recruits > 0,
            "no fee on anticipated recruits");
        Expect(m.Population == people && !m.Dismiss(1) && m.Troops == 0, "no negative troops or lost civilians");
        Settle(m);
    }

    static void Purchases()
    {
        var m = new Manor();
        Expect(m.SerfPrice == 12 && m.Food == 12 && m.BuySerf() && m.Food == 0 && m.SerfPrice == 15 &&
            m.Population == 5 && m.Idle == 5 && m.Count(0) == 2 && m.Rations == 10, "buy exactly, pay now, do not assign");
        Expect(!m.BuySerf() && m.Food == 0 && m.Population == 5 && m.SerfPrice == 15, "no purchase on credit");
        Expect(m.Move(-1, 0, Field) && !m.BuySerf(), "uncollected harvest cannot be spent");
        m.Reward(100, 0);
        Expect(m.BuySerf() && m.BuySerf() && m.BuySerf() && m.Food == 46 && m.Tents == 0, "15 + 18 + 21");
        Expect(m.BuySerf() && m.Tents == 1 && m.Food == 22 && m.SerfPrice == 27 && m.Rations == 18,
            "price includes tent residents");
        Expect(m.SiteWorkers(-1, 0) == 4 && m.Build(NewHouse) && m.SiteWorkers(-1, 0) == 5, "only after housing");
        m = Staffed();
        for (int i = 0; i < 36; i++)
        {
            Settle(m);
            Expect(m.Population == 4 && m.Count(0) == 1 && m.Count(1) == 2 && m.Count(2) == 1 && m.Idle == 0,
                "no births or automatic reallocation across years");
        }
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
        var m = Staffed();
        Settle(m);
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
        Expect(!m.FoodShort && !m.GoldShort && m.Population == people, "recovery does not change population");
    }

    static void Season()
    {
        var m = Staffed();
        int before = m.Harvest, stock = m.Food;
        Expect(m.Build(Fertile) && m.SiteWorkers(Fertile) == 0 && m.Harvest == before && m.Food == stock,
            "no implicit improvement");
        Expect(m.Move(Field, 0, Fertile) && m.Harvest == before + 3 && m.Food == stock,
            "change yield only on explicit move");
        for (int i = 0; i < 12; i++) Settle(m);
        Expect(m.SiteWorkers(Fertile) == 1 && m.SiteWorkers(Field) == 0 && m.Population == 4, "stay in chosen field");
    }
}
