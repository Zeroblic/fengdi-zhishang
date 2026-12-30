using System;
using Fief;

// 试玩脚本回归，不是正式胜负条件或经济平衡标准。
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class ChapterChecks
{
    static int count;

    [UnityEditor.MenuItem("Tools/Fief/Check playable chapter")]
    public static void Run()
    {
        count = 0;
        EastBank();
        OrdersAndRetreat();
        VolleyAndRematch();
        BattleEconomy();
        FlexibleSites();
        Demolitions();
        PurchasesAndTrade();
        River();
        Winter();
        Extensions();
        UnityEngine.Debug.Log($"[Fief] PASS: {count} chapter checks.");
    }

    static void EastBank()
    {
        const int site = Manor.EastBank;
        foreach (bool early in new[] { true, false })
        {
            var ch = new Chapter();
            var m = ch.M;
            Check(m.Idle == 4 && m.Harvest == 0 && !ch.Threat && ch.RaidLoss == 0, "manual start");
            Check(!m.Build(site) && !m.Build(site, false) && m.Gold == 12, "locked east bank");
            Check(m.Troops == 0 && ch.Attack() && ch.Fight.Result == Outcome.Empty && !m.Reclaimed, "March empty sortie");
            m.Move(-1, 0, 4);
            m.Move(-1, 1, 3);
            if (early) m.Move(-1, 1, 2);
            Settle(ch);
            Check(ch.Threat && ch.RaidLoss == 10, "April threat");
            if (!early) m.Move(-1, 1, 2);
            int food = m.Food + m.FoodDelta;
            Settle(ch);
            Check(m.Food == food - 10 && ch.Crisis == 1 && ch.News.Contains("贼寇劫走 10 粮"), "raid alongside flood");
            Check(ch.ProjectedFood == m.Food + m.FoodDelta - 10, "ongoing raid preview");
            if (!early)
            {
                Check(m.Troops == 4 && !m.Reclaimed, "four trained by May");
                ch.Pay(0);
                Settle(ch);
            }
            Check(m.Month == (early ? 5 : 6) && m.Troops == (early ? 6 : 7), "training pace");
            int before = ch.ProjectedFood, stock = m.Food, population = m.Population;
            Check(ch.Attack() && !m.Reclaimed && ch.StartBattle(Order.Attack, 0), "no instant capture");
            ch.AdvanceBattle(15);
            Check(ch.Fight.Won && ch.Fight.Losses == 2 && ch.Fight.EnemyLosses == 2, "victory and casualties");
            ch.AdvanceBattle(60);
            Check(!ch.Attack() && ch.RaidLoss == 0 && ch.ProjectedFood == before + 16 && m.Food == stock + 6
                && ch.Prestige == 1 && ch.TerritoryGain == 1, "single reward and immediate end to raids");
            Check(m.Population == population && m.Troops == ch.Fight.Army - 2, "pay casualties once, not from residents");
            Check(m.Build(site, true) && m.Slots(0) == 2 && m.Demolish(site), "new field");
            Check(m.Build(site, false) && m.HousingCap == 21, "rebuild as house");
            int postVictory = m.Food + m.FoodDelta;
            Settle(ch);
            Check(!ch.Threat && m.Reclaimed && m.Food == postVictory && !ch.News.Contains("贼寇劫走"),
                "no further deduction in the month of victory");
        }
    }

    static void OrdersAndRetreat()
    {
        var ch = At(2);
        int food = ch.M.Food;
        Check(ch.Attack(), "deploy");
        ch.CancelDeployment();
        Check(ch.Fight == null && ch.M.Troops == 6, "cancel before combat");
        Check(ch.Attack() && !ch.Attack(), "one sortie at a time");
        var f = ch.Fight;
        ch.AdvanceBattle(80);
        Check(f.Result == Outcome.Preparing && f.Tick == 0 && ch.StartBattle(Order.Attack, 100), "wait for opening order");
        ch.EndMonth();
        ch.CancelDeployment();
        Check(ch.Turn == 2 && ch.Fight == f && !ch.StartBattle(Order.Guard, 100), "calendar locked, no instant exit or restart");
        ch.SelectOrder(Order.Trick, 100.2);
        ch.SelectOrder(Order.Guard, 100.49);
        Check(f.Tick == 0 && f.TrickRolls == 0, "switching is not a strike");
        ch.SelectOrder(Order.Trick, 100.5);
        Check(f.Tick == 1 && f.Last == Order.Guard && f.Selected == Order.Trick
            && f.Power == 88.5 && f.EnemyPower == 89, "tick precedes coincident input");
        ch.AdvanceBattle(101.5);
        Check(f.Tick == 3 && f.TrickRolls == 2, "persist order and roll once per active tick");
        ch.SelectOrder(Order.Attack, 101.6);
        ch.HoldRetreat(true, 102);
        ch.HoldRetreat(false, 102.99);
        ch.AdvanceBattle(103);
        Check(!f.Finished && f.Tick == 6, "release cancels without pausing combat");
        Check(f.VolleyIn == 2 && f.TrickChance == 50, "upcoming volley");
        ch.HoldRetreat(true, 104);
        Check(f.History[7].Volley && f.Opening && f.TrickChance == 75, "volley followed by opening");
        ch.AdvanceBattle(120);
        Check(f.Result == Outcome.Withdrawn && f.Tick == 10 && f.History.Count == 10, "tick before retreat, no extra ticks");
        Check(f.Losses == 1 && ch.M.Troops == 5 && ch.Threat && ch.M.Food == food
            && ch.Prestige == 0 && ch.TerritoryGain == 0, "retreat costs troops, pays no reward");
    }

    static void VolleyAndRematch()
    {
        // 同一支五人队：全程进攻时双方同时归零；仅在两轮齐射时防守可翻盘。
        var ch = At(2);
        Check(ch.M.Dismiss(1) && ch.Attack() && ch.StartBattle(Order.Attack, 0), "five attackers");
        ch.AdvanceBattle(30);
        var f = ch.Fight;
        Check(f.Result == Outcome.Defeat && f.Power == 0 && f.EnemyPower == 0 && f.Tick == 30,
            "simultaneous collapse goes to defender");
        var h = f.History;
        Check(h[0].Event == BattleEvent.Clash && h[0].Theirs == 86.5 && h[0].Ours == 72, "clash strengthens both attacks");
        Check(h[4].Event == BattleEvent.Standoff && h[3].Theirs-h[4].Theirs == 2 && h[3].Ours-h[4].Ours == 2, "standoff slows both");
        Check(h[7].Volley && h[6].Ours-h[7].Ours == 6 && h[8].Event == BattleEvent.Opening, "volley and opening recorded");
        Check(h[12].Event == BattleEvent.Charge && h[11].Theirs-h[12].Theirs == 3.5, "charge strengthens attack");
        Check(h[28].Event == BattleEvent.Rout && h[27].Ours-h[28].Ours == 1.5 && h[28].Theirs > 0, "local rout weakens counterattack without instant victory");
        Check(ch.M.Troops == 3 && !ch.M.CanBuild(Manor.EastBank) && ch.Attack() && ch.Turn == 2
            && ch.Fight.Army == 3 && ch.Fight.EnemyPower == 90, "same-month rematch: losses kept, enemy restored");

        ch = At(2);
        Check(ch.M.Dismiss(1) && ch.Attack() && ch.StartBattle(Order.Attack, 0), "repeat with same force");
        foreach (int second in new[] { 4, 12 })
        {
            ch.SelectOrder(Order.Guard, second - 0.1);
            double power = ch.Fight.Power;
            ch.SelectOrder(Order.Attack, second);
            Check(ch.Fight.Power == power - 2 && ch.Fight.Last == Order.Guard, "terrain protects against volley");
        }
        ch.AdvanceBattle(30);
        Check(ch.Fight.Won && ch.Fight.Tick == 32 && ch.Fight.Power == 5, "timed guard wins");
    }

    static void BattleEconomy()
    {
        var ch = At(4, reserve: 30);
        Check(ch.M.Upkeep == 2 && ch.Attack() && ch.StartBattle(Order.Attack, 0), "twelve soldiers");
        ch.AdvanceBattle(20);
        Check(ch.Fight.UpkeepBefore == 2 && ch.M.Troops == 10 && ch.M.Upkeep == 1, "upkeep follows survivors");
        ch = At(2);
        SetStock(ch, -100, -100);
        Settle(ch);
        Check(ch.M.FoodShort && ch.M.GoldShort && ch.Attack()
            && ch.Fight.Penalty == 35 && ch.Fight.StartPower == 58.5, "shortage penalty capped");
    }

    static void Demolitions()
    {
        var m = DomainChecks.Staffed();
        Check(!m.Demolish(0) && !m.Demolish(1) && !m.Demolish(9), "protected or empty site");
        Check(m.Build(9) && m.SiteWorkers(9) == 0 && m.Move(4, 0, 9), "manually occupy new field");
        Check(m.Demolish(9) && m.Workers(0) == 0 && m.Idle == 1 && m.Gold == 6, "no refund, stays idle");
        Check(m.Build(9) && m.SiteWorkers(9) == 0 && m.Demolish(9) && m.Gold == 0, "no refill on rebuild");
        Check(!m.Demolish(9) && m.BuildCount == 2, "no repeat demolition");

        m = DomainChecks.Staffed();
        m.Arrive(7);
        m.Build(7);
        m.Build(8);
        Check(m.Move(-1, 0, 8) && m.Displaced(7) == 3 && m.Tents == 0 && m.Housed == 11, "displacement preview");
        Check(m.Demolish(7) && m.Tents == 3 && m.Waiting(0) == 3 && m.Workers(0) == 2, "earliest arrivals retain jobs");
        Check(m.SiteWorkers(4) == 1 && m.Rations == 22, "tents still eat");
        m.Reward(0, 6);
        Check(m.Build(7) && m.Tents == 0 && m.Idle == 6, "rebuild restores housing, not jobs");

        m = DomainChecks.Staffed();
        m.Build(7);
        m.Arrive(2, 0, 1);
        Check(m.Displaced(7) == 3 && m.Demolish(7), "newer knights outrank earlier serfs");
        Check(m.Waiting(2) == 0 && m.Waiting(1) == 0 && m.Waiting(0) == 3 && m.HousingUsed == 14
            && m.SiteWorkers(4) == 0 && !m.Move(-1, 0, 4), "lost home vacates job, cannot hire tents");
    }

    static void FlexibleSites()
    {
        var m = DomainChecks.Staffed();
        m.Arrive(4);
        Check(m.Build(7, true) && m.JobOf(7) == 0 && m.Slots(0) == 2 && m.HousingCap == 14, "house plot as farm");
        Check(m.Build(8, false) && m.JobOf(8) == -1 && m.Slots(0) == 2 && m.HousingCap == 21, "farm plot as housing");
        Check(m.Tents == 0 && m.Move(-1, 0, 7) && m.SiteWorkers(7) == 1 && m.Harvest == 20, "reversed layout produces");
        Check(!m.Build(9, false) && m.JobOf(9) == 0, "unaffordable choice leaves no override");
        m.Reward(0, 20, 12);
        Check(!m.Build(7, false) && !m.CanBuild(7) && !m.CanBuild(8), "occupied plot or missing tech");
        Check(m.Research(0) && m.Build(7) && m.Harvest == 21 && m.Slots(0) == 3 && !m.CanBuild(8), "reversed field upgrade");
        Check(m.Research(1) && m.Build(8) && m.HousingCap == 27, "reversed house upgrade");
        Check(m.Build(9, false) && m.Yield(9) == 0 && m.HousingCap == 34 && m.Slots(0) == 3, "fertility never benefits houses");
        Check(m.Gold == 0 && m.Science == 0, "construction paid once");
    }

    static void Check(bool value, string rule)
    {
        count++;
        if (!value) throw new InvalidOperationException($"[Fief] Chapter #{count}: {rule}");
    }

    static void SetStock(Chapter ch, int food, int gold)
    {
        ch.M.Reward(food - ch.M.Food, gold - ch.M.Gold);
    }

    static void Settle(Chapter ch)
    {
        int food = ch.ProjectedFood, gold = ch.ProjectedGold;
        int turn = ch.Turn;
        string news = ch.EndMonth();
        Check(ch.M.Food == food && ch.M.Gold == gold, $"preview at {turn}");
        Check(ch.Turn == turn + 1 && news == ch.News && news.Length > 0, "news and turn");
    }

    // 可复现地走到目标月份；在之前的月份不买农奴、结清工程、放弃交易。
    static Chapter At(int turn, int reserve = 0)
    {
        var ch = new Chapter();
        // 仅给需要隔离粮食短缺的测试补库存，正常开局和劫粮用例不补。
        if (reserve > 0) ch.M.Reward(reserve, 0);
        DomainChecks.Staff(ch.M);
        while (ch.Turn < turn)
        {
            if (ch.EventId == 2) ch.Choose(2);
            if (ch.Crisis == 1) ch.Pay(0);
            Settle(ch);
        }
        return ch;
    }

    static void PurchasesAndTrade()
    {
        var ch = new Chapter();
        DomainChecks.Staff(ch.M);
        Check(ch.EventId == 0 && ch.Choices.Length == 0 && !ch.CanChoose(0), "no March auto decision");
        Check(ch.M.BuySerf() && ch.M.Population == 5 && ch.M.Tents == 0, "paid arrival");
        Check(ch.M.Build(9) && ch.M.Workers(0) == 1 && ch.M.Move(-1, 0, 9), "second farm");
        Settle(ch);
        Check(ch.M.Food == 11 && ch.M.Gold == 12 && ch.News.Contains("暴雨"), "productive route");
        ch = At(5);
        Check(ch.M.Month == 8 && ch.EventId == 2 && ch.Choices.Length == 3, "caravan");
        SetStock(ch, 0, 6);
        Check(!ch.CanChoose(1) && ch.Choose(0) && ch.M.Food == 12 && ch.M.Gold == 0, "buy");
        Check(!ch.Choose(1), "one trade only");
        ch = At(5);
        SetStock(ch, 12, 0);
        Check(!ch.Choose(0) && ch.Choose(1) && ch.M.Food == 0 && ch.M.Gold == 5, "sell");
        ch = At(5);
        SetStock(ch, 0, 0);
        Check(!ch.CanChoose(0) && !ch.CanChoose(1) && ch.CanChoose(2), "trade eligibility");
        Settle(ch);
        Check(ch.EventId == 0 && ch.News.Contains("不做交易"), "skip only uses current eligible choices");
        var first = new Chapter(27);
        var again = new Chapter(27);
        Check(first.EndMonth() == again.EndMonth() && first.EventId == 0, "repeatable random choice");
    }

    static void River()
    {
        var ch = At(2);
        Check(ch.Crisis == 1 && ch.Left == 2 && ch.Labor == 0, "river opens");
        SetStock(ch, 20, 5);
        Check(!ch.Pay(0) && ch.M.Gold == 5, "cannot spend expected income");
        ch.M.Reward(0, 1);
        Check(ch.Pay(0) && ch.M.Gold == 0 && !ch.Pay(0) && ch.Left == 0, "pay exactly once");
        Settle(ch);
        Settle(ch);
        Check(ch.Crisis == 0, "no repeat crisis");

        ch = At(2);
        ch.M.Move(1, 2, -1);
        Check(ch.M.Idle == 1, "one worker");
        Settle(ch);
        Check(ch.Labor == 1 && ch.Left == 1, "progress kept");
        ch.M.Move(2, 1, -1);
        ch.M.Move(3, 1, -1);
        Check(ch.M.Idle == 3 && ch.ProjectedFood == ch.M.Food + ch.M.FoodDelta - ch.RaidLoss, "last month 1+3 saves crop");
        Settle(ch);
        Check(ch.Crisis == 0 && ch.Labor == 4, "labor route");

        ch = At(2, reserve: 10);
        Settle(ch);
        Check(ch.Labor + ch.M.Idle < 4 && ch.ProjectedFood == ch.M.Food + ch.M.FoodDelta - ch.RaidLoss - 12, "flood forecast");
        SetStock(ch, 0, 0);
        Settle(ch);
        Check(ch.M.FoodShort && ch.ShortMonths == 1 && ch.Crisis == 0, "loss affects this balance");
        Check(ch.ProjectedFood == ch.M.Food + ch.M.FoodDelta - ch.RaidLoss, "loss is one-shot");
    }

    static void Winter()
    {
        var ch = At(7);
        Check(ch.Crisis == 0 && ch.News.Contains("初雪"), "early winter warning");
        Settle(ch);
        Check(ch.Crisis == 2 && ch.Left == 2 && ch.WinterLoss == ch.M.Workers(0), "winter begins");
        SetStock(ch, 30, 17);
        Check(!ch.Pay(1) && ch.Pay(0) && ch.M.Food == 0 && ch.WinterLoss == 0, "relief in kind");
        Settle(ch);
        ch = At(8);
        Settle(ch);
        SetStock(ch, 29, 18);
        Check(!ch.CanPay(0) && ch.Pay(1) && ch.M.Gold == 0 && !ch.Pay(1), "last-month purchase");
        Settle(ch);
        ch = At(8, reserve: 90);
        Settle(ch);
        SetStock(ch, 9, 0); // 10 收成 - 8 口粮 - 1 霜冻 - 10 劫粮，月底恰好 0 粮。
        int troops = ch.M.Troops, previous = ch.ShortMonths;
        Check(ch.ProjectedGold == ch.M.GoldDelta - 18, "winter deadline");
        Settle(ch);
        Check(ch.M.Troops == troops && ch.M.GoldShort && !ch.M.FoodShort, "gold shortage, no reinforcements");
        Check(ch.ShortMonths == previous + 1 && ch.IsReport && ch.M.Year == 2 && ch.M.Month == 1, "report not defeat");
    }

    static void Extensions()
    {
        var ch = At(10);
        Check(ch.IsReport && ch.Left == 0 && ch.Crisis == 0, "ten-turn checkpoint");
        for (int i = 0; i < 14; i++)
        {
            Settle(ch);
            Check(!ch.IsReport && ch.Crisis == 0 && ch.EventId == 0, "no repeat next year");
        }
    }
}
