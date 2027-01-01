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
        AlertDeadlines();
        VolleyAndRematch();
        VolleyConsequences();
        VolleyIncidents();
        CounterOrders();
        ArmyScale();
        BattleEconomy();
        WoundRecovery();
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
            Check(m.Troops == 0 && ch.Attack() && ch.Fight.Result == Outcome.Empty && ch.Fight.ArmyFactor == 0 && !m.Reclaimed, "March empty sortie");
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
            int before = ch.ProjectedFood, stock = m.Food, population = m.Population, prestige = ch.Prestige;
            Check(ch.Attack() && !m.Reclaimed && ch.StartBattle(Order.Attack, 0), "no instant capture");
            ch.AdvanceBattle(20);
            Check(ch.Fight.Won && ch.Fight.Tick == (early ? 35 : 32) && ch.Fight.EnemyFactor == 0
                && ch.Fight.Losses == 5 && ch.Fight.EnemyLosses == 6, "victory and direct casualties");
            Check(ch.Fight.Wounded == 4 && ch.Fight.Killed == 1 && ch.Fight.EnemyWounded == 2
                && ch.Fight.EnemyKilled == 4, "winner and loser split; half a wound rounds up");
            ch.AdvanceBattle(60);
            Check(!ch.Attack() && ch.RaidLoss == 0 && ch.ProjectedFood == before + 16 && m.Food == stock + 6
                && ch.LocalPrestige == 1 && ch.Prestige == prestige + 1 && ch.TerritoryGain == 1, "single reward and immediate end to raids");
            Check(m.Population == population && m.Troops == ch.Fight.Army - 5 && m.Wounded == 4
                && m.Roster == ch.Fight.Army - 1, "pay casualties once, not from residents");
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
        int prestige = ch.Prestige;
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
        Check(f.History[7].Volley && f.Situation == BattleEvent.Brace && f.TrickChance == 35, "unguarded volley rolled brace");
        ch.AdvanceBattle(120);
        Check(f.Result == Outcome.Withdrawn && f.Tick == 10 && f.History.Count == 10, "tick before retreat, no extra ticks");
        Check(f.Losses == 2 && f.Wounded == 1 && f.Killed == 1 && ch.M.Troops == 4 && ch.M.Wounded == 1
            && ch.Threat && ch.M.Food == food
            && ch.LocalPrestige == 0 && ch.Prestige == prestige && ch.TerritoryGain == 0, "retreat costs troops, pays no reward");
    }

    static void AlertDeadlines()
    {
        // 同一开场模拟长帧：第 5 拍等到真正展示再计时，重绘不能续期。
        foreach(bool onTime in new[]{true,false})
        {
            var ch = East(6,7);
            var f = ch.Fight;
            f.RequireAlertDisplay();
            Check(!f.ShowAlert(0), "no warning in the opening clash");
            ch.AdvanceBattle(6);
            Check(f.Tick == 4 && f.Alert == TraitAlert.Gap && f.AlertOrder == Order.Trick,
                "catch-up stops before an unseen gap");
            ch.AdvanceBattle(6.25);
            Check(f.Tick == 4 && f.ShowAlert(6.25) && !f.ShowAlert(6.5) && Near(f.NextTime,6.75),
                "one full beat from the first displayed frame");
            double power = f.EnemyPower, scale = f.ArmyFactor;
            ch.SelectOrder(Order.Trick,onTime ? 6.749 : 6.751);
            Check(f.Tick == (onTime ? 4 : 5), "deadline is resolved before accepting late input");
            ch.AdvanceBattle(6.8);
            var sample = f.History[4];
            Check(f.Tick == 5 && sample.Alert == TraitAlert.Gap && sample.AlertOrder == Order.Trick
                && sample.Used == (onTime ? Order.Trick : Order.Attack) && sample.TrickWorked == onTime
                && Near(power-sample.Theirs,(onTime ? 8 : 2)*scale) && f.Alert == TraitAlert.None,
                "gap settles once, with the committed order");
        }
        // 正常的无界面推演不等渲染；挑选正确战术也不保证得手。
        var miss = East(6,39);
        miss.SelectOrder(Order.Trick,2);
        var battle = miss.Fight;
        double enemy = battle.EnemyPower-battle.ArmyFactor, ours = battle.Power-3*battle.EnemyFactor;
        miss.AdvanceBattle(2.5);
        Check(battle.Tick == 5 && battle.History[4].Alert == TraitAlert.Gap && !battle.History[4].TrickWorked &&
            Near(battle.EnemyPower,enemy) && Near(battle.Power,ours), "missed gap keeps raid risk");
    }

    static void VolleyAndRematch()
    {
        // 双方均无军力修正，低于拐点：本拍倍率 = 0.7 + 上拍剩余军力 / 300。
        double Scale(double power) => .7 + power/300;
        // 相同种子，先对照强攻失败和应时换招后的险胜。
        var ch = At(2,seed:7);
        Check(ch.M.Dismiss(1) && ch.Attack() && ch.StartBattle(Order.Attack, 0), "five attackers");
        ch.AdvanceBattle(30);
        var f = ch.Fight;
        Check(f.Result == Outcome.Defeat && f.ArmyFactor == 0 && Near(f.EnemyPower,14.1190210665) && f.Tick == 33,
            "five attackers fall short at east bank");
        var h = f.History;
        Check(h[0].Event == BattleEvent.Clash && Near(h[0].Theirs,90-3.5*.95) && h[0].Ours == 72, "clash strengthens both attacks");
        Check(Near(h[0].Theirs-h[1].Theirs,3.5*.94) && Near(h[0].Ours-h[1].Ours,3*Scale(86.675)),
            "both sides weaken from the same pre-hit snapshot");
        Check(h[4].Event == BattleEvent.LooseRanks && Near(h[3].Theirs-h[4].Theirs,2*Scale(h[3].Ours))
            && Near(h[3].Ours-h[4].Ours,2*Scale(h[3].Theirs)), "loose ranks keep the old frontal exchange");
        Check(h[7].Volley && Near(h[6].Ours-h[7].Ours,6*Scale(h[6].Theirs)) && h[8].Event == BattleEvent.Brace, "volley and brace recorded");
        Check(h[12].Event == BattleEvent.Charge && Near(h[11].Theirs-h[12].Theirs,3.5*Scale(h[11].Ours)), "charge strengthens attack");
        Check(h[28].Event == BattleEvent.Rout && h[28].Cause == BattleCause.Weakened
            && Near(h[27].Ours-h[28].Ours,1.5*Scale(h[27].Theirs)) && h[28].Theirs > 0, "local rout weakens counterattack without instant victory");
        Check(f.Losses == 5 && f.Wounded == 1 && f.Killed == 4 && f.EnemyWounded == 4 && f.EnemyKilled == 1,
            "defeated and defending forces use opposite wound shares");
        Check(ch.M.Troops == 0 && ch.M.Wounded == 1 && ch.M.Roster == 1 && !ch.M.CanBuild(Manor.EastBank) && ch.Attack() && ch.Turn == 2
            && ch.Fight.Result == Outcome.Empty && !ch.StartBattle(Order.Attack,0) && ch.Fight.EnemyPower == 90,
            "defeat leaves no ready soldiers, enemy restored");
        Settle(ch);
        Check(ch.M.Troops == 4 && ch.M.Wounded == 0 && ch.Attack() && Near(ch.Fight.ArmyFactor,.9),
            "one wounded plus three recruits can return next month");

        ch = At(2,seed:7);
        Check(ch.M.Dismiss(1) && ch.Attack() && ch.StartBattle(Order.Attack, 0), "repeat with same force");
        foreach (int second in new[] { 4, 12 })
        {
            ch.SelectOrder(Order.Guard, second - 0.1);
            double power = ch.Fight.Power, damage = 2*Scale(ch.Fight.EnemyPower);
            ch.SelectOrder(Order.Attack, second);
            Check(Near(ch.Fight.Power,power-damage) && ch.Fight.Last == Order.Guard, "terrain protects against volley");
            if (second == 4)
            {
                ch.SelectOrder(Order.Trick,8);
                Check(ch.Fight.Situation == BattleEvent.Bulwark, "raid into enemy shields");
                ch.SelectOrder(Order.Attack,9.5);
            }
        }
        ch.AdvanceBattle(30);
        Check(ch.Fight.Won && ch.Fight.Tick == 40 && Near(ch.Fight.Power,1.3345370620), "timed guard and raids win");
        Check(ch.M.Reclaimed && ch.Fight.Losses == 5 && ch.M.Troops == 0 && ch.M.Wounded == 4,
            "rounding can exhaust a victorious force without reversing victory");

        ch = At(2,seed:4);
        Check(ch.M.Dismiss(1) && ch.Attack() && ch.StartBattle(Order.Attack, 0), "guard only beats three to eight");
        ch.SelectOrder(Order.Guard, 1);
        ch.SelectOrder(Order.Attack, 4);
        ch.AdvanceBattle(30);
        f = ch.Fight;
        Check(f.Result == Outcome.Defeat && f.Power == 0 && f.EnemyPower == 0 && f.Tick == 40
            && !ch.M.Reclaimed, "simultaneous collapse goes to defender");
    }

    static bool Near(double a, double b) => Math.Abs(a-b) < 1e-7;

    static void VolleyConsequences()
    {
        // 首次战况抽到 9，保留破绽 / 重整分支；接下来的四次奇袭掷值为 90、28、66、40。
        var state = At(2,seed:204).Capture();
        Skirmish RunWindow(bool block, int tricks, bool step = false)
        {
            var ch = Chapter.Restore(state);
            Check(ch.Attack() && ch.StartBattle(Order.Attack,0), "volley comparison");
            var f = ch.Fight;
            ch.SelectOrder(block ? Order.Guard : Order.Attack,3.5);
            ch.SelectOrder(Order.Trick,4);
            Check(f.Opening == block && f.TrickChance == (block ? 75 : 35), "opening and brace retain distinct raid chances");
            if (step) for (int i=9; i<=8+tricks; i++) ch.AdvanceBattle(i*.5);
            ch.SelectOrder(Order.Attack,4+tricks*.5);
            if (step) for (int i=9+tricks; i<=16; i++) ch.AdvanceBattle(i*.5);
            ch.SelectOrder(Order.Guard,8);
            var h = f.History;
            var pursuit = tricks == 2 ? BattleEvent.Charge : block ? BattleEvent.Rout : BattleEvent.Exposed;
            var cause = tricks == 2 ? BattleCause.Pressed : block ? BattleCause.RaidWon : BattleCause.RaidLost;
            for (int i=8; i<12; i++)
                Check(h[i].Event == (block ? BattleEvent.Opening : BattleEvent.Brace)
                    && h[i].Cause == (block ? BattleCause.Blocked : BattleCause.Hit)
                    && h[i+4].Event == pursuit && h[i+4].Cause == cause, "both four-beat windows locked");
            Check(!h[8].TrickWorked && h[9].TrickWorked && f.TrickRolls == tricks, "balanced pair before fallback");
            // 第二轮不挡箭，窗口全防；无上轮奇袭遗留。第 29 拍后即使跨过三分之一也不改判。
            ch.SelectOrder(Order.Attack,11.5);
            ch.SelectOrder(Order.Guard,12);
            ch.SelectOrder(Order.Attack,14);
            ch.AdvanceBattle(16);
            Check(h[24].Event == BattleEvent.Feint && h[24].Cause == BattleCause.Hit
                && h[27].Theirs > 30 && h[28].Event == BattleEvent.Standoff
                && h[31].Event == BattleEvent.Standoff && h[31].Cause == BattleCause.Regroup
                && f.Cause == BattleCause.Adapted, "reset at next volley and lock standoff");
            return f;
        }
        var good = RunWindow(true,4);
        var bad = RunWindow(false,4);
        RunWindow(true,2); // 一成一败，其余两拍进攻，恰好触发冲锋。
        var replay = RunWindow(true,4,true);
        Check(good.History[15].Ours > bad.History[15].Ours && good.History[15].Theirs < bad.History[15].Theirs,
            "guarded ambush reverses the trade");
        var b = bad.History;
        Check(Near(b[11].Ours-b[12].Ours,3*(.7+b[11].Theirs/300))
            && Near(b[11].Theirs-b[12].Theirs,3*(.7+b[11].Ours/300)), "exposed increases incoming only");
        Check(good.Power == replay.Power && good.EnemyPower == replay.EnemyPower && good.TrickRolls == replay.TrickRolls,
            "frame catch-up matches per-beat input");
        UnityEngine.Debug.Log($"[Fief] East 6v6 at 8s (ours/enemy): guard {good.History[15].Ours:F2}/{good.History[15].Theirs:F2}, attack {b[15].Ours:F2}/{b[15].Theirs:F2}");
    }

    static Chapter East(int n, int seed, Order order = Order.Attack)
    {
        var state = new Chapter(seed).Capture();
        state.Manor.Troops = n;
        var ch = Chapter.Restore(state);
        Check(ch.Attack() && ch.StartBattle(order,0), "start odds fixture");
        return ch;
    }

    static void VolleyIncidents()
    {
        // 不使用待测权重表推算命中；以第九拍真实军力变化验证事件效果。
        void Sample(int seed, bool blocked, BattleEvent expected, Order order, int chance, double dealt, double taken)
        {
            var ch = East(6,seed);
            var f = ch.Fight;
            ch.SelectOrder(blocked ? Order.Guard : Order.Attack,3.5);
            ch.AdvanceBattle(4);
            Check(f.Situation == expected && f.TrickChance == chance && f.ResponseBeatsLeft == 4, $"incident {expected}");
            double ours = f.Power-taken*f.EnemyFactor, theirs = f.EnemyPower-dealt*f.ArmyFactor;
            ch.SelectOrder(Order.Trick,4);
            ch.SelectOrder(order,4.1);
            ch.AdvanceBattle(4.5);
            Check(Near(f.Power,ours) && Near(f.EnemyPower,theirs), $"{expected} effect on {order}");
            ch.HoldRetreat(true,5);
            ch.AdvanceBattle(20);
            for (int i=8; i<12; i++)
                Check(f.History[i].Event == expected && f.History[i].Cause == (blocked ? BattleCause.Blocked : BattleCause.Hit),
                    "incident is locked for four beats");
            int raids = order == Order.Trick ? 4 : 0;
            Check(f.Result == Outcome.Withdrawn && f.Tick == 12 && f.TrickRolls == raids
                && ch.Capture().CombatDraws == 1+raids, "one draw per incident, not per click or frame");
        }
        // 相同首掷 30：挡箭和硬扛会改变指挥官遇险的一方。
        Sample(19,true, BattleEvent.EnemyLeaderLost,Order.Attack,50,4,1);
        Sample(19,false,BattleEvent.OurLeaderLost,Order.Attack,50,1.5,2);
        Sample(36,true, BattleEvent.OurLeaderLost,Order.Guard,50,.5,1);
        Sample(21,true, BattleEvent.Reserves,Order.Attack,50,5,2);
        Sample(21,false,BattleEvent.EnemyReserves,Order.Attack,50,3,4);
        Sample(0, true, BattleEvent.EnemyReserves,Order.Guard,50,2,1);
        Sample(4, true, BattleEvent.Feint,Order.Trick,15,1,6);
        Sample(12,true, BattleEvent.Fog,Order.Attack,70,1.5,1.5);
        Sample(3, true, BattleEvent.Flank,Order.Trick,65,6,2);
        Sample(9, true, BattleEvent.ShieldGap,Order.Attack,50,6,2);
        Sample(9, false,BattleEvent.Brace,Order.Attack,35,3,2);
        Sample(16,true, BattleEvent.SpearLine,Order.Attack,50,4,1);
        Sample(16,true, BattleEvent.SpearLine,Order.Guard,50,1,1);
        Sample(16,false,BattleEvent.SpearLine,Order.Trick,50,1,3);

        var leaving = East(6,17);
        leaving.HoldRetreat(true,3);
        leaving.AdvanceBattle(10);
        Check(leaving.Fight.Tick == 8 && leaving.Fight.History[7].Volley && leaving.Fight.Result == Outcome.Withdrawn
            && leaving.Capture().CombatDraws == 0, "withdrawal at volley still takes the hit without rolling an unused incident");

        var repeat = East(6,227); // 97、88 均落在原侧翼事件区间，第二次先移除上次事件。
        repeat.HoldRetreat(true,13);
        repeat.AdvanceBattle(14);
        Check(repeat.Fight.History[8].Event == BattleEvent.Flank && repeat.Fight.History[24].Event == BattleEvent.Fog
            && repeat.Capture().CombatDraws == 2, "adjacent incidents differ without a reroll");

        // 暮湖连续三次齐射。前两次各阵亡一位指挥官，即使再抽到原区间也不重复。
        foreach (int seed in new[]{774,1705})
        {
            var state = new Chapter(seed).Capture();
            state.Manor.Troops = 28;
            state.Manor.Holdings = District.At(District.East).Bit;
            state.Manor.Reclaimed = true;
            var ch = Chapter.Restore(state);
            Check(ch.Attack(9) && ch.StartBattle(Order.Attack,0), "start long incident sequence");
            ch.HoldRetreat(true,21);
            ch.AdvanceBattle(60);
            var h = ch.Fight.History;
            Check(h[8].Event == (seed == 774 ? BattleEvent.OurLeaderLost : BattleEvent.EnemyLeaderLost)
                && h[24].Event == (seed == 774 ? BattleEvent.EnemyLeaderLost : BattleEvent.OurLeaderLost)
                && h[40].Event == (seed == 774 ? BattleEvent.Brace : BattleEvent.Reserves)
                && ch.Capture().CombatDraws == 3, "leaders lost only once each, removed before next draw");
        }
    }

    static void CounterOrders()
    {
        // 东岸守军是弱方时，首掷 84/85、94/95；换成我军处于劣势，仍用 74/75、89/90。
        Check(East(11,43).Fight.Situation == BattleEvent.Clash && East(12,43).Fight.Situation == BattleEvent.EnemyCollapse
            && East(12,173).Fight.Situation == BattleEvent.Clash, "loose ranks: 2x odds, 85 percent");
        Check(East(18,3).Fight.Situation == BattleEvent.EnemyCollapse && East(18,64).Fight.Situation == BattleEvent.Clash,
            "loose ranks: 3x odds, 95 percent");
        Check(East(3,14).Fight.Situation == BattleEvent.OurCollapse && East(3,39).Fight.Situation == BattleEvent.Clash,
            "loose ranks do not affect our 2x odds");
        Check(East(3,41).Fight.Situation == BattleEvent.Clash && East(2,41).Fight.Situation == BattleEvent.OurCollapse
            && East(2,66).Fight.Situation == BattleEvent.Clash, "3x odds and probability boundary");

        var strong = East(12,14);
        strong.AdvanceBattle(2);
        var f = strong.Fight;
        Check(f.Power == f.StartPower && Near(f.EnemyPower,90-4*4.5*1.5) && f.Situation == BattleEvent.LooseRanks
            && f.History[3].Cause == BattleCause.Outnumbered, "four pursuit hits then terrain resumes");
        var weak = East(3,14,Order.Trick);
        weak.SelectOrder(Order.Guard,.5);
        weak.HoldRetreat(true,.5);
        weak.AdvanceBattle(1.5);
        f = weak.Fight;
        Check(f.Result == Outcome.Withdrawn && f.TrickRolls == 0 && f.EnemyPower == 90
            && Near(f.History[0].Ours-f.History[1].Ours,2.25) && weak.Capture().CombatDraws == 1,
            "collapse: no trick roll, guard still mitigates, retreat works");

        // 第 16 拍双方有效兵力已超过两倍，但 8 人局的差额还不到 3 人。
        var close = East(8,7);
        close.AdvanceBattle(8);
        f = close.Fight;
        Check(f.Power > 2*f.EnemyPower && f.Power-f.EnemyPower < 45 && f.Situation == BattleEvent.Bulwark,
            "twofold lead below gap threshold does not trigger collapse");
        close.HoldRetreat(true,8);
        close.AdvanceBattle(9);
        Check(close.Capture().CombatDraws == 1, "one incident but no ineligible collapse roll");
        var lead = East(9,17);
        lead.AdvanceBattle(6);
        Check(lead.Fight.Intent == BattleEvent.Bulwark, "announced shield wall");
        lead.AdvanceBattle(8);
        Check(lead.Fight.Situation == BattleEvent.EnemyCollapse && !lead.Fight.Intent.HasValue
            && lead.Fight.Cause == BattleCause.Outnumbered, "live strength overrides announced plan");
        var leaving = East(9,17);
        leaving.HoldRetreat(true,7);
        leaving.AdvanceBattle(9);
        Check(leaving.Fight.Result == Outcome.Withdrawn && leaving.Fight.Tick == 16 && leaving.Capture().CombatDraws == 1,
            "withdraw at boundary avoids unused collapse roll");

        void Counter(Order opening, BattleEvent expected, Order response, double dealt, double taken)
        {
            var ch = East(6,7,opening);
            var fight = ch.Fight;
            ch.AdvanceBattle(5.5);
            Check(!fight.Intent.HasValue, "no early forecast");
            ch.AdvanceBattle(6);
            Check(fight.Intent == expected, "forecast from first twelve beats: "+expected);
            ch.AdvanceBattle(7.5);
            Check(fight.Intent == expected, "forecast locked through beat sixteen");
            ch.SelectOrder(response,8);
            Check(!fight.Intent.HasValue && fight.Situation == expected && fight.Cause == BattleCause.Adapted,
                "enemy executes forecast: "+expected);
            double ours = fight.Power-taken*fight.EnemyFactor, theirs = fight.EnemyPower-dealt*fight.ArmyFactor;
            ch.AdvanceBattle(10);
            Check(Near(fight.History[16].Ours,ours) && Near(fight.History[16].Theirs,theirs)
                && fight.History[19].Event == expected && fight.Situation == BattleEvent.LooseRanks,
                "counter and terrain: "+expected);
        }
        Counter(Order.Attack,BattleEvent.Bulwark,Order.Trick,6,2.5);
        Counter(Order.Guard,BattleEvent.Divide,Order.Attack,5,3);
        Counter(Order.Trick,BattleEvent.EnemyCharge,Order.Guard,2,1.5);
    }

    static void ArmyScale()
    {
        // 独立的东岸已收复存档；固定暮湖守军 28，无短缺和科技。
        Chapter Sortie(int troops, Order order)
        {
            var state = new Chapter().Capture();
            state.Manor.Troops = troops;
            state.Manor.Holdings = District.At(District.East).Bit;
            state.Manor.Reclaimed = true;
            var ch = Chapter.Restore(state);
            Check(ch.Attack(9) && ch.StartBattle(order,0), "deploy at lake");
            return ch;
        }

        // 满编跨过两处拐点；不通过待测公式本身生成预期值。
        foreach (var (count, expected) in new[] { (7,1.05), (8,1.1), (9,1.2), (25,2.8),
            (26,2.9), (27,2.995238095), (28,3.081818182), (40,3.723529412) })
            Check(Near(Sortie(count,Order.Attack).Fight.ArmyFactor,expected), $"strength curve at {count}");

        const double defender = 4.9-40.0/22;
        // 无修正，每 15 军力代表一名有效兵力。检查前十六拍（双方都高于 8 人）。
        double LakeFactor(double power) => power > 390 ? 4.9-600/(power-90) : .3+power/150;
        Skirmish Race(int troops, double factor, int ticks, bool win = true)
        {
            var ch = Sortie(troops,Order.Attack);
            var f = ch.Fight;
            Check(Near(f.ArmyFactor,factor) && Near(f.EnemyFactor,defender)
                && f.StartPower == troops*15 && f.EnemyStartPower == 420, "independent factors, unchanged power");
            ch.AdvanceBattle(120);
            var h = f.History;
            Check(f.Result == (win ? Outcome.Victory : Outcome.Defeat) && f.Tick == ticks && Near(420-h[0].Theirs,3.5*factor)
                && Near(h[6].Ours-h[7].Ours,6*LakeFactor(h[6].Theirs)), "scaled attack, incoming volley and duration");
            return f;
        }
        // 种子 17 前三轮均是暮湖强袭。27 人只攻会败，按预警换招则可取胜。
        Race(27,4.9-40.0/21,93,false);
        var respond=Sortie(27,Order.Attack);
        var fight=respond.Fight;
        while (!fight.Finished && fight.Tick<240)
        {
            respond.SelectOrder(fight.Alert==TraitAlert.None ? Order.Attack : fight.AlertOrder, fight.NextTime-.1);
            respond.AdvanceBattle(fight.NextTime);
        }
        Check(fight.Won && fight.Tick==82 && fight.Losses==20,"27v28: responding to alerts reverses defeat");
        var equal = Race(28,defender,97);
        var larger = Race(40,4.9-40.0/34,36);
        Check(equal.Losses == 26 && larger.Losses == 10 && larger.Tick < equal.Tick, "faster win with fewer casualties");
        Check(equal.Wounded == 20 && equal.Killed == 6 && equal.EnemyWounded == 7 && equal.EnemyKilled == 21,
            "26 winner casualties split 20/6, 28 loser casualties split 7/21");
        var first = equal.History[0];
        var second = equal.History[1];
        Check(Near(first.Ours-second.Ours,3*LakeFactor(first.Theirs))
            && Near(first.Theirs-second.Theirs,3.5*LakeFactor(first.Ours)), "both large armies weaken on next beat");
        UnityEngine.Debug.Log($"[Fief] Lake attack only: 28v28 {equal.Tick*Skirmish.Step}s, 40v28 {larger.Tick*Skirmish.Step}s");

        var rush = Sortie(26,Order.Attack);
        var timed = Sortie(26,Order.Attack);
        rush.AdvanceBattle(120);
        for (int secondAt=4; secondAt<=120 && !timed.Fight.Finished; secondAt+=8)
        {
            timed.SelectOrder(Order.Guard,secondAt-.1);
            timed.SelectOrder(Order.Attack,secondAt);
        }
        Check(rush.Fight.Result==Outcome.Defeat && rush.Fight.Tick==79 && rush.Fight.Losses==26
            && timed.Fight.Won && timed.Fight.Tick==107 && timed.Fight.Losses==26
            && timed.Fight.History[40].Event==BattleEvent.ShieldGap, "26v28: guarding volleys opens a gap and reverses defeat");
        var retreat = Sortie(28,Order.Attack);
        retreat.HoldRetreat(true,15);
        retreat.AdvanceBattle(16);
        var r = retreat.Fight;
        Check(r.Result == Outcome.Withdrawn && r.Losses == (int)Math.Round(28*(1-r.Power/r.StartPower),MidpointRounding.AwayFromZero)
            && r.EnemyLosses == (int)Math.Round(28*(1-r.EnemyPower/r.EnemyStartPower),MidpointRounding.AwayFromZero)
            && r.Wounded == (r.Losses+1)/2
            && r.EnemyWounded == (3*r.EnemyLosses+2)/4 && r.EnemyKilled+r.EnemyWounded == r.EnemyLosses
            && retreat.M.Roster == 28-r.Killed && !retreat.M.Owns(9), "withdrawal split and defenders hold");

        var guard = Sortie(26,Order.Guard);
        guard.AdvanceBattle(4);
        var samples = guard.Fight.History;
        Check(Near(390-samples[0].Ours,1.5*defender) && Near(samples[6].Ours-samples[7].Ours,2*LakeFactor(samples[6].Theirs))
            && Near(samples[6].Theirs-samples[7].Theirs,LakeFactor(samples[6].Ours)), "scaled guard, covered volley and counterattacks");

        var trick = Sortie(26,Order.Trick);
        trick.AdvanceBattle(8);
        bool hit=false, miss=false;
        double previous=420, ours=390;
        foreach (var sample in trick.Fight.History)
        {
            hit |= sample.TrickWorked;
            miss |= !sample.TrickWorked;
            int dealt = !sample.TrickWorked ? 1 : sample.Event is BattleEvent.Encircle or BattleEvent.Standoff ? 3 : 5;
            Check(Near(previous-sample.Theirs,dealt*LakeFactor(ours)), "scaled trick damage on success and failure");
            previous = sample.Theirs;
            ours = sample.Ours;
        }
        Check(hit && miss, "both trick outcomes exercised");
    }

    static void BattleEconomy()
    {
        var ch = At(4, reserve: 30);
        Check(ch.M.Upkeep == 2 && ch.Attack() && ch.StartBattle(Order.Attack, 0), "twelve soldiers");
        ch.AdvanceBattle(20);
        Check(ch.Fight.Won && ch.Fight.UpkeepBefore == 2 && ch.M.Troops == 10 && ch.M.Wounded == 2 && ch.M.Upkeep == 2, "wounded remain on payroll");
        Check(ch.M.Dismiss(2) && ch.M.Wounded == 0 && ch.M.Troops == 10 && ch.M.Upkeep == 1,
            "dismissing the wounded crosses upkeep threshold");
        ch = At(4, reserve: 30, seed:7);
        Check(ch.M.Dismiss(1) && ch.Attack() && ch.StartBattle(Order.Attack, 0), "eleven soldiers");
        ch.AdvanceBattle(30);
        Check(ch.Fight.Won && ch.Fight.UpkeepBefore == 2 && ch.M.Troops == 8 && ch.M.Wounded == 2
            && ch.M.Upkeep == 1, "only deaths reduce the billed roster");
        ch = At(2);
        SetStock(ch, -100, -100);
        Settle(ch);
        Check(ch.M.FoodShort && ch.M.GoldShort && ch.Attack()
            && ch.Fight.Penalty == 35 && ch.Fight.StartPower == 58.5, "shortage penalty capped");
    }

    static void WoundRecovery()
    {
        // 连撤三次仍能同月出征；伤兵逐战累加，敌人每战满员。
        var data = new Chapter().Capture();
        data.Manor.Troops = 10;
        data.Manor.Holdings = District.At(District.East).Bit;
        data.Manor.Reclaimed = true;
        var ch = Chapter.Restore(data);
        int wounded = 0;
        foreach (int ready in new[]{10,9,8})
        {
            Check(ch.Attack(8) && ch.Fight.Army == ready && ch.Fight.Enemy == 15
                && ch.StartBattle(Order.Attack,0), "no monthly retry limit");
            ch.HoldRetreat(true,0);
            ch.AdvanceBattle(1);
            wounded++;
            Check(ch.Fight.Result == Outcome.Withdrawn && ch.Fight.Losses == 1 && ch.Fight.Wounded == 1 && ch.M.Wounded == wounded
                && ch.Turn == 0, "new wounds accumulate, no time passes");
        }
        Check(ch.M.Troops == 7 && ch.M.Roster == 10 && ch.Attack(1) && ch.Fight.Army == 7, "changing target does not heal");
        ch.CancelDeployment();
        var dismiss = Chapter.Restore(ch.Capture()).M;
        Check(!dismiss.Dismiss(11) && dismiss.Dismiss(8) && dismiss.Troops == 2 && dismiss.Wounded == 0,
            "dismiss across both pools, never beyond roster");
        Settle(ch);
        Check(ch.M.Troops == 11 && ch.M.Wounded == 0, "only the wounded return plus one recruit");
        Settle(ch);
        Check(ch.M.Troops == 12, "no second return");

        ch = At(9,reserve:200);
        SetStock(ch,100,-100);
        Check(ch.M.Dismiss(ch.M.Troops-6) && ch.Attack() && ch.StartBattle(Order.Attack,0), "December sortie");
        ch.AdvanceBattle(30);
        Check(ch.Fight.Won && ch.M.Wounded == 4 && ch.M.Recruits == 0, "no new recruits in deficit");
        Settle(ch);
        Check(ch.FirstNewYear && ch.M.Year == 2 && ch.M.GoldShort && ch.M.Wounded == 0 && ch.M.Troops == 5,
            "wounds heal across year end even with no gold");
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
    static Chapter At(int turn, int reserve = 0, int seed = 17)
    {
        var ch = new Chapter(seed);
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
        Check(ch.M.Food == 13 && ch.M.Gold == 12 && ch.News.Contains("暴雨"), "productive route");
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
        const int site = Manor.Ford;
        var ch = At(2);
        Check(ch.Crisis == 1 && ch.Left == 2 && ch.Labor == 0 && ch.M.LeveeOpen &&
            ch.M.Capacity(site) == 2 && ch.M.FordWorkers == 0, "river opens");
        SetStock(ch, 20, 5);
        Check(ch.M.Move(4,0,site) && !ch.Pay(0) && ch.M.Gold == 5 && ch.M.FordWorkers == 1,
            "cannot spend expected income; no premature release");
        ch.M.Reward(0, 1);
        Check(ch.Pay(0) && ch.M.Gold == 0 && !ch.Pay(0) && ch.Left == 0 && !ch.M.FordOpen &&
            ch.M.FordWorkers == 0 && ch.M.SiteWorkers(-1,0) == 1, "hire workers: release immediately, pay once");
        Settle(ch);
        Settle(ch);
        Check(ch.Crisis == 0, "no repeat crisis");

        ch = At(2);
        Check(ch.M.Move(1, 2, -1) && ch.M.Move(2, 1, -1), "two idle residents");
        Settle(ch);
        Check(ch.Labor == 0 && ch.Left == 1 && ch.ProjectedFood == ch.M.Food + ch.M.FoodDelta - ch.RaidLoss - 12,
            "idle residents no longer repair automatically");
        Check(ch.M.Move(-1,2,site) && ch.M.Move(-1,1,site) && !ch.M.Move(4,0,site) &&
            ch.M.Idle == 0 && ch.ProjectedFood == ch.M.Food + ch.M.FoodDelta - ch.RaidLoss, "2 hands save crop");
        ch = Chapter.Restore(ch.Capture());
        Check(ch.M.FordWorkers == 2 && ch.M.SiteWorkers(site,2) == 1 && ch.M.SiteWorkers(site,1) == 1,
            "mixed crew restored by class");
        Settle(ch);
        Check(!ch.M.FordOpen && ch.M.Idle == 2 && ch.Labor == 2 && ch.LeveeRepaired && ch.ClaimEventTech(2),
            "labor route releases both and enables irrigation");

        ch = At(2);
        Check(ch.M.Move(3,1,site), "transfer direct from market");
        Settle(ch);
        ch = Chapter.Restore(ch.Capture());
        Check(ch.Labor == 1 && ch.Left == 1 && ch.M.Capacity(site) == 1 && ch.M.FordWorkers == 1 &&
            !ch.M.Move(4,0,site), "one more month; cannot overstaff");
        var expired = Chapter.Restore(ch.Capture());
        Check(expired.M.Move(site,1,-1), "unload before deadline");
        Settle(expired);
        Check(!expired.LeveeRepaired && !expired.M.FordOpen && expired.Labor == 1 && !expired.CanClaimEventTech(2),
            "dismissed hand cannot finish job");
        Settle(ch);
        Check(ch.Crisis == 0 && ch.Labor == 2 && ch.M.Idle == 1 && ch.LeveeRepaired, "single worker for two months");

        ch = At(2, reserve: 10);
        Settle(ch);
        Check(ch.M.Move(3,1,site) && ch.ProjectedFood == ch.M.Food + ch.M.FoodDelta - ch.RaidLoss - 12, "flood forecast");
        SetStock(ch, 0, 0);
        Settle(ch);
        Check(ch.M.FoodShort && ch.ShortMonths == 1 && ch.Crisis == 0 && !ch.M.FordOpen &&
            ch.M.SiteWorkers(-1,1) == 1, "loss affects this balance and workers return");
        Check(ch.ProjectedFood == ch.M.Food + ch.M.FoodDelta - ch.RaidLoss, "loss is one-shot");
    }

    static void Winter()
    {
        var ch = At(7);
        Check(ch.Crisis == 0 && ch.News.Contains("初雪"), "early winter warning");
        Settle(ch);
        Check(ch.Crisis == 2 && ch.Left == 2 && ch.WinterLoss == 2 * ch.M.Workers(0), "winter begins");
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
        SetStock(ch, 10, 0); // 10 收成 - 8 口粮 - 2 霜冻 - 10 劫粮，月底恰好 0 粮。
        int troops = ch.M.Troops, previous = ch.ShortMonths;
        Check(ch.ProjectedGold == ch.M.GoldDelta - 24 && ch.M.Recruits == 0, "winter deadline and recruitment forecast");
        Settle(ch);
        Check(ch.M.Troops == troops && ch.M.GoldShort && !ch.M.FoodShort, "gold shortage, no reinforcements");
        Check(ch.ShortMonths == previous + 1 && ch.FirstNewYear && ch.M.Year == 2 && ch.M.Month == 1, "report not defeat");
    }

    static void Extensions()
    {
        // Keep the calendar and preview check independent of the compulsory battle.
        var ch = At(10, seed:93);
        Check(ch.FirstNewYear && ch.Left == 0 && ch.Crisis == 0 && ch.WorldOffer, "ten-turn checkpoint");
        for (int i = 0; i < 14; i++)
        {
            if (ch.WorldOffer) Check(ch.ChooseWorld(false), "decline commission before taking forecast");
            Settle(ch);
            Check(!ch.FirstNewYear && ch.Crisis == 0 && ch.EventId == (ch.M.Month==8 ? 2 : 0),
                "annual caravan, no repeating tutorial");
            if (ch.EventId==2) Check(ch.Choose(2), "second-year caravan can be declined");
        }
        Check(ch.WorldStage==2 && ch.WorldHistory(1).Length>0, "flood passed while calendar kept running");
    }
}
