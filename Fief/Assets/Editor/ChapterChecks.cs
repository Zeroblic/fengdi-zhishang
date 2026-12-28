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
        FlexibleSites();
        Demolitions();
        RefugeesAndTrade();
        River();
        Winter();
        Extensions();
        UnityEngine.Debug.Log($"[Fief] PASS: {count} chapter checks.");
    }

    static void Demolitions()
    {
        var m = new Manor();
        Check(!m.Demolish(0) && !m.Demolish(1) && !m.Demolish(9), "protected or empty site");
        m.Build(9);
        Check(m.SiteWorkers(9) == 4 && m.Displaced(9) == 0, "productive plot");
        Check(m.Demolish(9) && m.Workers(0) == 0 && m.Idle == 4 && m.Gold == 6, "no refund, manual staffing");
        m.SetAuto(true);
        m.Build(9);
        Check(m.Demolish(9) && m.Workers(0) == 4 && m.Idle == 0 && m.Gold == 0, "automatic reassignment");
        Check(!m.Demolish(9) && m.BuildCount == 2, "no repeat demolition");

        m = new Manor();
        m.Arrive(4);
        m.Build(7);
        m.Build(8);
        m.Assign(0, 8);
        Check(m.Displaced(7) == 3 && m.Tents == 0 && m.Housed == 11, "non-mutating displacement preview");
        Check(m.Demolish(7) && m.Tents == 3 && m.Waiting(0) == 3 && m.Workers(0) == 5, "lose housing and jobs");
        Check(m.SiteWorkers(4) == 4 && m.Locked(0) == 1 && m.Rations == 22, "first arrivals retain jobs; tents still eat");
        m.Reward(0, 6);
        Check(m.Build(7) && m.Tents == 0 && m.Idle == 3, "rebuild restores housing, not jobs");

        m = new Manor();
        m.Build(7);
        m.Arrive(2, 0, 1);
        Check(m.Displaced(7) == 6 && m.Demolish(7), "newer knights outrank earlier serfs");
        Check(m.Waiting(2) == 0 && m.Waiting(1) == 0 && m.Waiting(0) == 6 && m.HousingUsed == 14, "retention order");
    }

    static void FlexibleSites()
    {
        var m = new Manor();
        m.Arrive(4);
        Check(m.Build(7, true) && m.JobOf(7) == 0 && m.Slots(0) == 8 && m.HousingCap == 14, "house plot as farm");
        Check(m.Build(8, false) && m.JobOf(8) == -1 && m.Slots(0) == 8 && m.HousingCap == 21, "farm plot as housing");
        Check(m.Tents == 0 && m.Assign(0, 8) && m.SiteWorkers(7) == 4 && m.Harvest == 32, "reversed layout produces");
        Check(!m.Build(9, false) && m.JobOf(9) == 0, "unaffordable choice leaves no override");
        m.Reward(0, 20, 12);
        Check(!m.Build(7, false) && !m.CanBuild(7) && !m.CanBuild(8), "occupied plot or missing tech");
        Check(m.Research(0) && m.Build(7) && m.Harvest == 36 && !m.CanBuild(8), "reversed field upgrade");
        Check(m.Research(1) && m.Build(8) && m.HousingCap == 27, "reversed house upgrade");
        Check(m.Build(9, false) && m.Yield(9) == 0 && m.HousingCap == 34 && m.Slots(0) == 8, "fertility never benefits houses");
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

    // 可复现地走到目标月份；在之前的月份拒收难民、结清工程、放弃交易。
    static Chapter At(int turn)
    {
        var ch = new Chapter();
        while (ch.Turn < turn)
        {
            if (ch.EventId == 1) ch.Choose(1);
            if (ch.EventId == 2) ch.Choose(2);
            if (ch.Crisis == 1) ch.Pay(0);
            Settle(ch);
        }
        return ch;
    }

    static void RefugeesAndTrade()
    {
        var ch = new Chapter();
        Check(ch.EventId == 1 && ch.Choices.Length == 2 && !ch.CanChoose(-1), "refugee options");
        Check(ch.Choose(0) && ch.M.Population == 11 && ch.M.Tents == 3, "refugees accepted");
        Check(!ch.Choose(0) && ch.M.Population == 11, "no double arrival");
        Check(ch.M.Build(7) && ch.M.Build(9) && ch.Built == 2, "two constructions");
        ch.M.Fill();
        Settle(ch);
        Check(ch.M.Food == 18 && ch.M.Gold == 7 && ch.News.Contains("暴雨"), "productive route");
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
        ch.M.Assign(0, 4 - (1 - ch.M.Idle));
        Check(ch.M.Idle == 1, "one worker");
        Settle(ch);
        Check(ch.Labor == 1 && ch.Left == 1, "progress kept");
        ch.M.Assign(0, ch.M.Workers(0) - (3 - ch.M.Idle));
        Check(ch.M.Idle == 3 && ch.ProjectedFood == ch.M.Food + ch.M.FoodDelta, "last month 1+3 saves crop");
        Settle(ch);
        Check(ch.Crisis == 0 && ch.Labor == 4, "labor route");

        ch = At(2);
        Settle(ch);
        Check(ch.Labor + ch.M.Idle < 4 && ch.ProjectedFood == ch.M.Food + ch.M.FoodDelta - 12, "flood forecast");
        SetStock(ch, 0, 0);
        Settle(ch);
        Check(ch.M.FoodShort && ch.ShortMonths == 1 && ch.Crisis == 0, "loss affects this balance");
        Check(ch.ProjectedFood == ch.M.Food + ch.M.FoodDelta, "loss is one-shot");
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
        ch = At(8);
        Settle(ch);
        SetStock(ch, 0, 0);
        int troops = ch.M.Troops, previous = ch.ShortMonths;
        Check(ch.ProjectedGold == ch.M.GoldDelta - 18, "winter deadline");
        Settle(ch);
        Check(ch.M.Troops == troops && ch.M.GoldShort && ch.M.FoodShort, "both shortages, no reinforcements");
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
