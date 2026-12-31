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
        Check(m.Move(4,0,22) && m.Yield(22)==13 && m.Harvest==24 && m.SiteWorkers(22)==1,"outer harvest");
        Check(m.Research(0) && m.Build(22) && m.Capacity(22)==2 && m.Yield(22)==14,"outer upgrade");
        string folder=Path.Combine(Path.GetTempPath(),"FiefFrontier-"+Guid.NewGuid().ToString("N"));
        var store=new SaveStore(folder);
        try
        {
            store.Write(2,ch,"九片领地");
            var loaded=store.Read(2).Chapter;
            Check(loaded.M.Unified && loaded.M.SiteWorkers(22,0)==1 && loaded.M.Harvest==25 &&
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
            var plan=District.At(i+1).Plan;
            Check(plan.Style==traits[i] && !string.IsNullOrEmpty(plan.Tactic),"district trait and description");
        }
        // 单拍对照：无科技、无短缺。种子 7 前两掷为 3、33，覆盖齐射抽签前、后奇袭得手。
        Skirmish Beat(int id, int beat, BattleEvent expected, Order order, double deal, double take)
        {
            var state=new Chapter(7).Capture();
            state.Manor.Troops=id<=3 ? 10 : 24; // 不触发开场溃败，隔离地形。
            if(id>3)
            {
                int via=id<=5 ? 1 : id<=7 ? 2 : 3;
                state.Manor.Holdings=District.At(via).Bit;
                state.Manor.Reclaimed=via==District.East;
            }
            var ch=Chapter.Restore(state);
            Check(ch.Attack(id) && ch.StartBattle(Order.Attack,0), $"deploy {id}");
            ch.SelectOrder(order,(beat-1)*Skirmish.Step);
            var f=ch.Fight;
            double ours=f.Power-take*f.EnemyFactor, theirs=f.EnemyPower-deal*f.ArmyFactor;
            ch.AdvanceBattle(beat*Skirmish.Step);
            Check(f.Tick==beat && f.History[beat-1].Event==expected && Math.Abs(f.Power-ours)<1e-7
                && Math.Abs(f.EnemyPower-theirs)<1e-7, $"district {id} beat {beat} {order} {expected}");
            return f;
        }

        Check(Beat(1,5,BattleEvent.Ambush,Order.Attack,2,3).TrickChance==60,"forest base");
        Beat(1,7,BattleEvent.Ambush,Order.Trick,5,2);
        Check(Beat(1,8,BattleEvent.Volley,Order.Guard,1,2).TrickChance==85
            && Beat(1,8,BattleEvent.Volley,Order.Attack,3,6).TrickChance==45,"forest window bonuses");
        Beat(2,1,BattleEvent.Rush,Order.Attack,4,4);
        Beat(2,8,BattleEvent.Volley,Order.Attack,3,7);
        Beat(2,8,BattleEvent.Volley,Order.Guard,1,7.0/3);
        Beat(3,5,BattleEvent.Standoff,Order.Attack,2,2);
        Beat(3,5,BattleEvent.Standoff,Order.Trick,3,2);
        Beat(3,9,BattleEvent.Brace,Order.Trick,5,2);
        Check(Beat(4,1,BattleEvent.Bulwark,Order.Attack,2,2.5).TrickChance==65,"shield wall exposes a flank");
        Beat(4,4,BattleEvent.Bulwark,Order.Trick,6,2.5);
        Beat(4,5,BattleEvent.Standoff,Order.Guard,1,.8);
        Beat(4,8,BattleEvent.Volley,Order.Guard,1,2);
        Beat(5,5,BattleEvent.Encircle,Order.Guard,1,1.6);
        Beat(5,5,BattleEvent.Encircle,Order.Trick,3,2);
        Beat(5,13,BattleEvent.Charge,Order.Attack,4,2);
        Beat(6,5,BattleEvent.Bulwark,Order.Attack,2,2.5);
        Beat(6,6,BattleEvent.Bulwark,Order.Guard,1,1.25);
        Beat(6,7,BattleEvent.Bulwark,Order.Trick,6,2.5);
        Beat(6,13,BattleEvent.Charge,Order.Attack,3.25,2);
        Beat(7,5,BattleEvent.Breakthrough,Order.Attack,2,3.5);
        Beat(7,7,BattleEvent.Breakthrough,Order.Guard,2,1.75);
        Beat(7,8,BattleEvent.Volley,Order.Guard,1,1.5);
        var hit=Beat(8,8,BattleEvent.Barrage,Order.Attack,3,8);
        var block=Beat(8,8,BattleEvent.Barrage,Order.Guard,1,2);
        Check(hit.History[7].Volley && block.History[7].Volley && hit.Situation==BattleEvent.Brace
            && block.Opening,"barrage preserves volley response");
        Beat(9,5,BattleEvent.Encircle,Order.Guard,1,1.6);
        Beat(9,21,BattleEvent.Ambush,Order.Attack,2,3);
        Check(Beat(9,8,BattleEvent.Volley,Order.Attack,3,6).TrickChance==25,"lake brace");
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
