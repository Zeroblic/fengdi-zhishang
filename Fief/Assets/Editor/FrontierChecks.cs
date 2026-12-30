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
        Check(ch.Fight.Result==Outcome.Defeat && m.LandCount==0 && ch.Attack(1) && ch.Fight.Enemy==8 &&
            ch.Fight.EnemyPower==120 && ch.Turn==1,"retry same area, no enemy attrition");
        ch.CancelDeployment();
        Check(ch.Attack(2) && ch.StartBattle(Order.Guard,0),"change goal after cancel");
        ch.HoldRetreat(true,0);
        ch.AdvanceBattle(1);
        Check(ch.Fight.Result==Outcome.Withdrawn && m.LandCount==0 && !m.OpenLand(12),"withdrawal");

        // Take the southern detour before touching the east. No injected resources or soldiers.
        ch=new Chapter();
        DomainChecks.Staff(ch.M);
        Check(ch.M.BuySerf() && ch.M.Build(9,true) && ch.M.Move(-1,0,9),"second field");
        int n=0, prestige=0;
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
                ch.EndMonth();
            }
            int food=m.Food, cash=m.Gold, army=m.Troops;
            Check(ch.Attack(id) && ch.Fight.Enemy==defenders[id] && ch.Target==a,"correct defenders");
            Check(ch.StartBattle(Order.Attack,0),"begin");
            ch.AdvanceBattle(180);
            ch.AdvanceBattle(200);
            n++; prestige+=a.Renown;
            Check(ch.Fight.Won && m.Troops==army-ch.Fight.Losses && !ch.Attack(id) && m.Owns(id),"win once");
            Check(m.Food==food+a.Grain && m.Gold==cash+a.Gold && ch.Prestige==prestige &&
                ch.TerritoryGain==n && m.Unified==(n==9),"award exactly once");
            Check(ch.RaidLoss==(m.Owns(3)?0:10),"only east ends raid");
            Check(m.OpenLand(a.Site) && m.FarmBonus(a.Site)==a.Fertility,"bonus unlocked");
            if(a.Extra>=0) Check(m.OpenLand(a.Extra) && m.FarmBonus(a.Extra)==a.Fertility,"all plots open");
            var restore=Chapter.Restore(ch.Capture());
            Check(restore.M.Owns(id) && restore.TerritoryGain==n && restore.Prestige==prestige && !restore.Attack(id),"restore holdings");
            ch=restore;
        }
        m=ch.M;
        Check(m.Unified && m.LandCount==9 && ch.Prestige==19 && ch.Turn<70,"all nine reachable within capacity");
        Debug.Log($"[Fief:frontier] natural detour complete: months={ch.Turn}, troops={m.Troops}, size={m.LandCount}, prestige={ch.Prestige}");
        // Exercise every new plot as a workplace or home, including the last array index.
        m.Reward(0,200);
        int cap=m.HousingCap, farms=m.Slots(0);
        for(int i=10;i<=District.LastSite;i++)
            Check(m.Build(i,i%2==0),"new construction");
        Check(m.HousingCap==cap+42 && m.Slots(0)==farms+7,"count outer housing and farm slots");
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
            Check(loaded.M.Demolish(22) && loaded.M.Idle==1 && loaded.M.Unified && loaded.M.Build(22,false),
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
}
