using System;
using System.IO;
using Fief;
using UnityEngine;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class FrontierChecks
{
    static int count;
    static void Check(bool ok,string what)
    {
        if(!ok) throw new InvalidOperationException($"[Fief] Frontier #{count}: {what}");
        count++;
    }

    [UnityEditor.MenuItem("Tools/Fief/Check nine territories")]
    public static void Run()
    {
        count=0;
        DistrictTactics();
        DistrictTraitBoundaries();
        DistrictAlerts();
        FreemenRewards();
        var ch=new Chapter();
        var m=ch.M;
        Check(ch.TerritoryGain==0 && ch.Prestige==0 && !m.Unified && !ch.Attack(0) && !ch.Attack(10),"clean map");
        for(int i=1;i<=9;i++)
        {
            District a=District.At(i);
            Check(m.CanAttack(i)==(i<=3) && !m.Owns(i),"start access");
            Check(!m.Build(a.Site,true) && !m.Build(a.Site,false) && m.FarmBonus(a.Site)==0,"no premature land");
            if(a.Extra>=0) Check(!m.Build(a.Extra,true),"secondary site hidden");
            Check(ch.Attack(i)==(i<=3),"no army gate, do require a border");
            if(i<=3) Check(ch.Fight.Result==Outcome.Empty && ch.TerritoryGain==0,"no free land");
            for(int j=1;j<=9;j++) Check(a.Borders(j)==District.At(j).Borders(i),"two-way roads");
        }
        var invalid=ch.Capture();
        invalid.Manor.Holdings=District.At(9).Bit;
        bool rejected=false;
        try { Chapter.Restore(invalid); } catch(InvalidDataException) { rejected=true; }
        Check(rejected,"reject disconnected territory");

        // Test a live retry away from the east bank.
        ch.EndMonth();
        Check(ch.Attack(1) && ch.StartBattle(Order.Attack,0) && !ch.Attack(3),"cannot replace current battle");
        ch.AdvanceBattle(120);
        Check(ch.Fight.Result==Outcome.Defeat && m.LandCount==0 && m.Roster==0 && ch.Attack(1) && ch.Fight.Enemy==8 &&
            ch.Fight.EnemyPower==120 && ch.Fight.Result==Outcome.Empty && ch.Turn==1,"sole soldier killed, no enemy attrition");
        ch.EndMonth();
        Check(m.Troops==1 && ch.Attack(2) && ch.StartBattle(Order.Guard,0),"fresh recruit can change goal");
        ch.HoldRetreat(true,0);
        ch.AdvanceBattle(1);
        Check(ch.Fight.Result==Outcome.Withdrawn && m.LandCount==0 && !m.OpenLand(12),"withdrawal");

        // Take the southern detour before touching the east. No injected resources or soldiers.
        ch=new Chapter();
        DomainChecks.Staff(ch.M);
        Check(ch.M.BuySerf() && ch.M.Build(9,true) && ch.M.Move(-1,0,9),"second field");
        int n=0, prestige=0, monthly=0;
        int[] defenders={0,8,10,6,24,13,18,21,15,28};
        foreach(int id in new[]{2,7,8,6,5,1,4,3,9})
        {
            District a=District.At(id);
            m=ch.M;
            if(id==8) Check(!m.Owns(3) && m.CanAttack(8) && !ch.Attack(9),"south detour, northeast locked");
            if(id==5) Check(!m.Owns(1) && m.CanAttack(5),"reverse western road");
            while(m.Troops<defenders[id] && ch.Turn<70)
            {
                if(ch.EventId==2) ch.Choose(2);
                if(ch.Crisis==1) ch.Pay(0);
                if(ch.Crisis==2) ch.Pay(1);
                Check(ch.PendingRank==0,"no early promotion blocks a normal month");
                int turn=ch.Turn;
                ch.EndMonth();
                Check(ch.Turn==turn+1,"detour not blocked by world crisis");
                if(!m.FoodShort && !m.GoldShort) monthly++;
            }
            int food=m.Food, cash=m.Gold, army=m.Troops, roster=m.Roster, wounded=m.Wounded;
            int population=m.Population, freemen=m.Count(1);
            Check(ch.Attack(id) && ch.Fight.Enemy==defenders[id] && ch.Target==a,"correct defenders");
            Check(ch.StartBattle(Order.Attack,0),"begin");
            // 沿用上版绕行对照：仅在松岭挡箭，不改等兵出发条件。
            if(a.Trait==GuardTrait.Entrenched)
                for(double arrow=4; arrow<=180 && !ch.Fight.Finished; arrow+=8)
                {
                    ch.SelectOrder(Order.Guard,arrow-.1);
                    ch.SelectOrder(Order.Attack,arrow);
                }
            ch.AdvanceBattle(180);
            ch.AdvanceBattle(200);
            n++; prestige+=a.Renown;
            Check(ch.Fight.Won && m.Troops==army-ch.Fight.Losses && !ch.Attack(id) && m.Owns(id),"win once");
            Check(m.Wounded==wounded+ch.Fight.Wounded && m.Roster==roster-ch.Fight.Killed
                && ch.Fight.Losses==ch.Fight.Killed+ch.Fight.Wounded, "wounds stay on payroll after capture");
            Check(m.Food==food+a.Grain && m.Gold==cash+a.Gold && ch.LocalPrestige==prestige && ch.Prestige==prestige+monthly &&
                ch.TerritoryGain==n && m.Unified==(n==9),"award exactly once");
            Check(m.Population==population+a.Freemen && m.Count(1)==freemen+a.Freemen,$"freemen once {id}");
            if(id==8) Check(m.SiteWorkers(-1,1)==1 && m.Waiting(1)==0,"first freeman housed and idle");
            if(id==6) Check(m.SiteWorkers(-1,1)==1 && m.Waiting(1)==1,"second freeman waits for housing");
            Check(ch.RaidLoss==(m.Owns(3)?0:10),"only east ends raid");
            Check(m.OpenLand(a.Site) && m.FarmBonus(a.Site)==a.Fertility,"bonus unlocked");
            if(a.Extra>=0) Check(m.OpenLand(a.Extra) && m.FarmBonus(a.Extra)==a.Fertility,"all plots open");
            var restore=Chapter.Restore(ch.Capture());
            Check(restore.M.Owns(id) && restore.TerritoryGain==n && restore.LocalPrestige==prestige &&
                restore.Prestige==prestige+monthly && !restore.Attack(id),"restore holdings");
            Check(restore.RealmSize==n+1 && restore.Rank==(n==9?1:0) && restore.PendingRank==restore.Rank,
                "only final local victory triggers promotion");
            Check(restore.M.Food==m.Food && restore.M.Population==m.Population && restore.M.Count(1)==m.Count(1)
                && restore.M.Waiting(1)==m.Waiting(1),$"restore rewards without replay {id}");
            ch=restore;
        }
        m=ch.M;
        Check(m.Unified && m.LandCount==9 && ch.LocalPrestige==19 && ch.Prestige==19+monthly && ch.Turn<70,"all nine reachable within capacity");
        Check(ch.ClaimReward(0) && ch.PendingRank==0,"claim before developing new sites");
        Debug.Log($"[Fief:frontier] natural detour complete: months={ch.Turn}, troops={m.Troops}, size={m.LandCount}, prestige={ch.Prestige}");
        // Exercise every new plot as a workplace or home, including the last array index.
        m.Reward(0,200);
        int cap=m.HousingCap, farms=m.Slots(0);
        for(int i=10;i<=District.LastSite;i++)
            Check(m.Build(i,i%2==0),"new construction");
        Check(m.HousingCap==cap+42 && m.Slots(0)==farms+7,"count outer housing and farm slots");
        Check(m.Waiting(1)==0 && m.SiteWorkers(-1,1)==2,"both rewarded freemen can work after building homes");
        Check(m.Move(4,0,22) && m.Yield(22)==15 && m.Harvest==28 && m.SiteWorkers(22)==1,"outer harvest");
        Check(m.Research(0) && m.Build(22) && m.Capacity(22)==2 && m.Yield(22)==16,"outer upgrade");
        string folder=Path.Combine(Path.GetTempPath(),"FiefFrontier-"+Guid.NewGuid().ToString("N"));
        var store=new SaveStore(folder);
        try
        {
            store.Write(2,ch,"九片领地");
            var loaded=store.Read(2).Chapter;
            Check(loaded.M.Unified && loaded.M.SiteWorkers(22,0)==1 && loaded.M.Harvest==29 &&
                JsonUtility.ToJson(loaded.Capture())==JsonUtility.ToJson(ch.Capture()),"complete round trip");
            Check(loaded.M.Demolish(22) && loaded.M.Idle==3 && loaded.M.SiteWorkers(-1,1)==2 &&
                loaded.M.SiteWorkers(-1,0)==1 && loaded.M.Unified && loaded.M.Build(22,false),
                "demolition does not lose territory");
        }
        finally
        {
            if(File.Exists(store.PathFor(2))) File.Delete(store.PathFor(2));
            if(Directory.Exists(folder)) Directory.Delete(folder);
        }
        string v2=Environment.GetEnvironmentVariable("FIEF_V2_REVIEW");
        if(!string.IsNullOrEmpty(v2))
        {
            var old=new SaveStore(v2);
            var june=old.Read(1).Chapter;
            Check(june.M.Reclaimed && june.TerritoryGain==1 && june.M.Level(10)==1 && june.M.Food==20 &&
                june.M.CanAttack(9) && !june.M.CanAttack(4),"v2 east-only victory");
            var may=old.Read(0).Chapter;
            Check(may.M.Month==5 && !may.M.Reclaimed && may.TerritoryGain==0 && may.RaidLoss==10,"v2 open east");
        }
        Debug.Log($"[Fief] PASS: {count} frontier checks.");
    }

    static void DistrictTactics()
    {
        string[] traits={"善于偷袭","士气高涨","部队松散","严阵以待","擅长包抄","行事谨慎","容易冒进","箭术精湛","战术多变"};
        for(int i=0;i<traits.Length;i++)
        {
            var area=District.At(i+1);
            Check(area.Plan.Style==traits[i] && area.Trait!=GuardTrait.None && !string.IsNullOrEmpty(area.Briefing),"district trait and description");
        }
        // 单拍对照：无科技、无短缺。种子 7 前两掷为 3、33，覆盖齐射抽签前、后奇袭得手。
        Skirmish Beat(int id, int beat, BattleEvent expected, Order order, double deal, double take)
        {
            var ch=Start(id,id<=3 ? 10 : 24,7); // 不触发开场溃败，隔离地形。
            ch.SelectOrder(order,(beat-1)*Skirmish.Step);
            var f=ch.Fight;
            double ours=f.Power-take*f.EnemyFactor, theirs=f.EnemyPower-deal*f.ArmyFactor;
            ch.AdvanceBattle(beat*Skirmish.Step);
            Check(f.Tick==beat && f.History[beat-1].Event==expected && Math.Abs(f.Power-ours)<1e-7
                && Math.Abs(f.EnemyPower-theirs)<1e-7, $"district {id} beat {beat} {order} {expected}");
            return f;
        }

        Check(Beat(1,5,BattleEvent.Standoff,Order.Attack,2,7).TrickChance==60,"forest base");
        Beat(1,6,BattleEvent.Standoff,Order.Attack,2,2);
        Beat(1,7,BattleEvent.Standoff,Order.Trick,3,2);
        Check(Beat(1,8,BattleEvent.Volley,Order.Guard,1,2).TrickChance==85
            && Beat(1,8,BattleEvent.Volley,Order.Attack,3,6).TrickChance==45,"forest window bonuses");
        Beat(2,1,BattleEvent.Rush,Order.Attack,4,4.5);
        Beat(2,1,BattleEvent.Rush,Order.Guard,1,2);
        Beat(2,1,BattleEvent.Rush,Order.Trick,5,4);
        Beat(2,3,BattleEvent.Rush,Order.Attack,4,6);
        Beat(2,3,BattleEvent.Rush,Order.Guard,3,1);
        Beat(2,5,BattleEvent.Standoff,Order.Attack,2,2.5);
        Beat(2,8,BattleEvent.Volley,Order.Attack,3,7);
        Beat(2,8,BattleEvent.Volley,Order.Guard,1,7.0/3);
        var loose=Beat(3,5,BattleEvent.LooseRanks,Order.Attack,2,2);
        Check(loose.TrickChance==50 && loose.TraitWindow(loose.Situation) &&
            !loose.TraitWindow(BattleEvent.Standoff),"gap rewards a hit, not the roll; regroup is not a gap");
        Beat(3,5,BattleEvent.LooseRanks,Order.Trick,8,2);
        Beat(3,7,BattleEvent.LooseRanks,Order.Trick,6,2);
        Beat(3,8,BattleEvent.Volley,Order.Trick,5,6);
        Beat(3,9,BattleEvent.Brace,Order.Trick,5,2);
        Check(Beat(4,1,BattleEvent.Bulwark,Order.Attack,1.8,2.5).TrickChance==65,"shield wall exposes a flank");
        Check(Beat(4,2,BattleEvent.Bulwark,Order.Attack,1.8,2.5).TrickChance==85,"shield flank opens briefly");
        Check(Beat(4,3,BattleEvent.Bulwark,Order.Trick,7,2.5).TrickChance==65,"shield flank closes");
        Beat(4,4,BattleEvent.Bulwark,Order.Trick,7,2.5);
        Beat(4,5,BattleEvent.Standoff,Order.Attack,1.8,2);
        Beat(4,5,BattleEvent.Standoff,Order.Trick,4,2);
        Beat(4,8,BattleEvent.Volley,Order.Attack,3,6);
        Beat(4,8,BattleEvent.Volley,Order.Trick,5,6);
        Beat(4,5,BattleEvent.Standoff,Order.Guard,1,.8);
        Beat(4,8,BattleEvent.Volley,Order.Guard,1,2);
        Beat(5,5,BattleEvent.Encircle,Order.Attack,5,2);
        Beat(5,5,BattleEvent.Encircle,Order.Guard,1,2);
        Beat(5,6,BattleEvent.Encircle,Order.Guard,1,1.6);
        Beat(5,5,BattleEvent.Encircle,Order.Trick,3,2);
        Beat(5,13,BattleEvent.Charge,Order.Attack,4,2);
        Check(Beat(6,4,BattleEvent.Clash,Order.Attack,3.5,3).TrickChance==35,"rotation discourages raids");
        Beat(6,5,BattleEvent.Bulwark,Order.Attack,6,2.5);
        Check(Beat(6,5,BattleEvent.Bulwark,Order.Trick,3,2.5).TrickChance==65,"back to ordinary shields");
        Beat(6,6,BattleEvent.Bulwark,Order.Guard,1,1.25);
        Beat(6,7,BattleEvent.Bulwark,Order.Trick,6,2.5);
        Beat(6,13,BattleEvent.Charge,Order.Attack,3.25,2);
        Beat(7,5,BattleEvent.Breakthrough,Order.Attack,2,5);
        Beat(7,5,BattleEvent.Breakthrough,Order.Guard,4,1);
        Beat(7,6,BattleEvent.Breakthrough,Order.Attack,2,3.5);
        Beat(7,7,BattleEvent.Breakthrough,Order.Guard,2,1.75);
        Beat(7,8,BattleEvent.Volley,Order.Guard,1,1.5);
        var hit=Beat(8,8,BattleEvent.Barrage,Order.Attack,3,10);
        var block=Beat(8,8,BattleEvent.Barrage,Order.Guard,1,1);
        Check(hit.History[7].Volley && block.History[7].Volley && hit.Situation==BattleEvent.Brace
            && block.Opening,"barrage preserves volley response");
        Beat(9,6,BattleEvent.Encircle,Order.Guard,1,1.6);
        Beat(9,22,BattleEvent.Ambush,Order.Attack,2,3);
        Check(Beat(9,8,BattleEvent.Volley,Order.Attack,3,6).TrickChance==25,"lake brace");
    }

    static Chapter Start(int id, int army, int seed, Order opening=Order.Attack)
    {
        var state=new Chapter(seed).Capture();
        state.Manor.Troops=army;
        if(id>3)
        {
            int via=id<=5 ? 1 : id<=7 ? 2 : 3;
            state.Manor.Holdings=District.At(via).Bit;
            state.Manor.Reclaimed=via==District.East;
        }
        var ch=Chapter.Restore(state);
        Check(ch.Attack(id) && ch.StartBattle(opening,0),"trait battle "+id);
        return ch;
    }

    static void DistrictTraitBoundaries()
    {
        // 南原首掷依次为 49/50、69/70，只有敌军劣势时才更难溃败。
        Check(Start(2,20,157).Fight.Situation==BattleEvent.EnemyCollapse &&
            Start(2,20,44).Fight.Situation==BattleEvent.Rush,"southern morale at 2x");
        Check(Start(2,30,8).Fight.Situation==BattleEvent.EnemyCollapse &&
            Start(2,30,146).Fight.Situation==BattleEvent.Rush,"southern morale at 3x");
        Check(Start(2,5,14).Fight.Situation==BattleEvent.OurCollapse &&
            Start(2,5,39).Fight.Situation==BattleEvent.Rush,"southern morale leaves our odds alone");

        var forest=Start(1,8,7);
        forest.AdvanceBattle(6);
        Check(forest.Fight.Intent==BattleEvent.Bulwark,"forest counters pressure with shields, not a scheduled ambush");
        forest.SelectOrder(Order.Guard,6);
        forest.AdvanceBattle(10);
        var h=forest.Fight.History;
        Check(h[16].Event==BattleEvent.Bulwark && h[16].Cause==BattleCause.Adapted &&
            h[19].Event==BattleEvent.Bulwark && forest.Fight.Situation==BattleEvent.Standoff &&
            forest.Fight.Cause==BattleCause.None,"forecasted shields followed by the usual standoff");
        var cautious=Start(1,8,7,Order.Guard);
        cautious.AdvanceBattle(6);
        Check(cautious.Fight.Intent==BattleEvent.Divide,"forest still counters repeated guard");

        // 两场守庄沿用原地形和战况，不继承外围敌军的新加成。
        foreach(bool riders in new[]{true,false})
        {
            var state=new Chapter(7).Capture();
            state.Turn=riders?14:40;
            state.Manor.Year=(state.Turn+2)/12+1;
            state.Manor.Month=(state.Turn+2)%12+1;
            state.Manor.Troops=riders?54:342;
            state.World=new WorldState {
                Stage=riders?1:3, Answered=true, Kind=riders?WorldKind.Riders:WorldKind.Famine,
                Start=riders?10:25, Sign=riders?11:32, Outbreak=riders?14:37,
                History=riders?new[]{"","",""}:new[]{"一","二",""}
            };
            var ch=Chapter.Restore(state);
            Check(ch.BeginDefense() && ch.StartBattle(Order.Attack,0),"start borrowed field");
            var f=ch.Fight;
            double hit=(riders?4:3)*f.EnemyFactor;
            ch.AdvanceBattle(2);
            Check(f.Trait==GuardTrait.None && Math.Abs(f.StartPower-f.History[0].Ours-hit)<1e-7 && f.Situation==BattleEvent.Standoff,
                "no district modifier in "+ch.World);
            ch.AdvanceBattle(8);
            foreach(var sample in f.History) Check(sample.Alert==TraitAlert.None,"no district alert in "+ch.World);
        }
    }

    static void DistrictAlerts()
    {
        // 同一拍的事前提示与战报必须一致；两轮之间要重新开放机会。
        foreach(var (id, alert, order) in new[]{
            (2,TraitAlert.WarCry,Order.Guard), (3,TraitAlert.Gap,Order.Trick),
            (4,TraitAlert.ShieldFlank,Order.Trick), (5,TraitAlert.Split,Order.Attack),
            (6,TraitAlert.Rotation,Order.Attack), (7,TraitAlert.Overreach,Order.Guard),
            (8,TraitAlert.HeavyVolley,Order.Guard)})
        {
            var ch=Start(id,id<=3 ? 8 : 20,7,Order.Guard);
            var f=ch.Fight;
            for(int tick=0; tick<24; tick++)
            {
                int beat=id==8 ? 8 : tick<16 && (id==2 || id==4) ? 3 : 5;
                var expected=tick%16+1==beat ? alert : TraitAlert.None;
                Check(f.Alert==expected && (expected==TraitAlert.None || f.AlertOrder==order),
                    $"region {id}: alert before beat {tick+1}");
                ch.AdvanceBattle(f.NextTime);
                var h=f.History[tick];
                Check(h.Alert==expected && (expected==TraitAlert.None || h.AlertOrder==order),
                    $"region {id}: recorded alert on beat {tick+1}");
            }
        }

        // 不预设随机序列。主动出击不依赖玩家进攻；守住和硬扛对照同一时点。
        var seen=new System.Collections.Generic.HashSet<int>();
        bool rush=false, center=false, flank=false;
        for(int seed=0; seed<64; seed++)
        {
            var forest=Start(1,8,seed,Order.Guard);
            var f=forest.Fight;
            forest.AdvanceBattle(8);
            int raids=0;
            for(int i=0; i<16; i++)
            {
                var h=f.History[i];
                if(h.Alert==TraitAlert.None) continue;
                raids++;
                seen.Add(i+1);
                Check(h.Alert==TraitAlert.ForestRaid && h.AlertOrder==Order.Guard && i+1 is 2 or 4 or 5 or 14 or 15,
                    "forest surprise at an eligible beat");
                var replay=Start(1,8,seed,Order.Guard);
                replay.AdvanceBattle(i*Skirmish.Step);
                var r=replay.Fight;
                Check(r.Alert==TraitAlert.ForestRaid && Math.Abs(r.Power-h.Ours-r.EnemyFactor)<1e-7,
                    "holding guard mitigates the raid");
                replay.SelectOrder(Order.Attack,r.NextTime-.01);
                double ours=r.Power-7*r.EnemyFactor;
                replay.AdvanceBattle(r.NextTime);
                Check(Math.Abs(r.Power-ours)<1e-7,"forest raid punishes pressing forward");
            }
            Check(raids==1,"one active forest raid in round one");

            var lake=Start(9,28,seed);
            lake.AdvanceBattle(2);
            var l=lake.Fight;
            var alert=l.Alert;
            var answer=l.AlertOrder;
            Check(l.Situation==BattleEvent.Encircle && (alert,answer) is
                (TraitAlert.LakeRush,Order.Guard) or (TraitAlert.LakeCenter,Order.Attack) or
                (TraitAlert.LakeFlank,Order.Trick),"lake response remains separate from encirclement");
            if(alert==TraitAlert.LakeFlank) Check(l.TrickChance==85,"lake flank raid chance");
            double enemy=l.EnemyPower, force=l.ArmyFactor;
            double before=l.Power, counter=l.EnemyFactor;
            lake.SelectOrder(answer,2.49);
            lake.AdvanceBattle(2.5);
            var s=l.History[4];
            Check(s.Alert==alert && s.AlertOrder==answer && s.Used==answer && l.Alert==TraitAlert.None,
                "lake alert settles once");
            if(alert==TraitAlert.LakeRush) rush=true;
            if(alert==TraitAlert.LakeCenter) center=true;
            if(alert==TraitAlert.LakeFlank && s.TrickWorked) flank=true;
            int deal=answer==Order.Guard ? 3 : answer==Order.Attack ? 6 : s.TrickWorked ? 7 : 1;
            int take=answer==Order.Guard ? 1 : answer==Order.Trick && !s.TrickWorked ? 3 : 2;
            Check(Math.Abs(enemy-l.EnemyPower-deal*force)<1e-7 && Math.Abs(before-l.Power-take*counter)<1e-7,
                "lake response changes actual exchange");
        }
        Check(seen.Count==5 && rush && center && flank,"forest timing and all three lake branches covered");

        // 山道截击借白渡箭雨，但不能叠加外围预警或重箭强化。
        var state=new Chapter(7).Capture();
        state.Turn=21;
        state.Manor.Year=2;
        state.Manor.Month=12;
        state.Manor.Troops=72;
        state.World=new WorldState {Stage=2,Answered=true,Kind=WorldKind.Pass,
            Start=15,Sign=20,Outbreak=24,History=new[]{"一","",""}};
        var pass=Chapter.Restore(state);
        Check(pass.WorldAct(2) && pass.StartBattle(Order.Attack,0),"start interception");
        pass.AdvanceBattle(3.5);
        var battle=pass.Fight;
        double expectedPower=battle.Power-8*battle.EnemyFactor;
        pass.AdvanceBattle(4);
        Check(battle.History[7].Volley && battle.History[7].Alert==TraitAlert.None &&
            Math.Abs(battle.Power-expectedPower)<1e-7,"no heavy volley in interception");
    }

    static void FreemenRewards()
    {
        int[] grain={0,0,10,6,0,0,8,0,7,0}, gold={0,5,0,0,14,8,0,12,0,18};
        for(int id=1;id<=District.Count;id++)
        {
            var area=District.At(id);
            bool grantsFreeman=id==6 || id==8;
            Check(area.Grain==grain[id] && area.Gold==gold[id] && area.Freemen==(grantsFreeman?1:0)
                && area.Spoils.Contains("自由民 +1")==grantsFreeman,$"district rewards {id}");
            if(!grantsFreeman) continue;
            foreach(var result in new[]{Outcome.Defeat, Outcome.Withdrawn})
            {
                var state=new Chapter().Capture();
                state.Manor.Holdings=District.At(id==6?2:3).Bit;
                state.Manor.Reclaimed=id==8;
                state.Manor.Troops=result==Outcome.Defeat?1:28;
                var ch=Chapter.Restore(state);
                int population=ch.M.Population, food=ch.M.Food;
                Check(ch.Attack(id) && ch.StartBattle(Order.Attack,0),$"deploy {id} for {result}");
                if(result==Outcome.Withdrawn) ch.HoldRetreat(true,0);
                ch.AdvanceBattle(180);
                Check(ch.Fight.Result==result && !ch.M.Owns(id) && ch.M.Population==population && ch.M.Food==food,
                    $"no spoils on {result} at {id}");
            }
        }
        // 旧档中已收复的两地只保留原有领民，不补发奖励。
        var old=new Chapter().Capture();
        old.Manor.Holdings=District.At(2).Bit | District.At(3).Bit | District.At(6).Bit | District.At(8).Bit;
        old.Manor.Reclaimed=true;
        var loaded=Chapter.Restore(old);
        Check(loaded.M.Population==4 && loaded.M.Count(1)==2 && loaded.M.Food==old.Manor.Food
            && !loaded.Attack(6) && !loaded.Attack(8),"previous victories do not grant new freemen");
    }
}
