using System;
using System.IO;
using Fief;
using UnityEngine;
using K = Fief.WorldKind;

// Fund only the initial stock and roster. Captures, crisis draws, orders,
// casualties, deadlines, surrenders and promotion go through the player API.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class JamChecks
{
    static int count;

    static void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException($"[Fief] Jam #{count}: {label}");
        count++;
    }

    [UnityEditor.MenuItem("Tools/Fief/Check Game Jam campaign")]
    public static void Run()
    {
        count=0;
        string folder=Path.Combine(Path.GetTempPath(),"FiefJam-"+Guid.NewGuid().ToString("N"));
        var store=new SaveStore(folder);
        try
        {
            Check(!new Chapter().IsJam,"original campaign still available");
            var empty=Reload(Chapter.NewJam(1),store);
            empty.Attack(3);
            Check(empty.M.LandCount==0 && empty.M.Population==4 && !empty.JamStageOpen(1),"no free first prize");
            int wars=0, disasters=0;
            for (int seed=1; seed<=128 && (wars==0 || disasters==0); seed++)
            {
                var c=Four(seed);
                c.SelectJamStage(1);
                K first=c.World;
                c.SelectJamStage(2);
                if (first==K.Riders && c.World==K.Pass) wars=seed;
                if (first==K.Flood && c.World==K.Trade) disasters=seed;
            }
            Check(wars>0 && disasters>0,"draws reach paired wars and paired disasters");
            MixedRoad(store);
            DoubleDefense(wars,store);
            DisasterOverlap(disasters,store);
            Debug.Log($"[Fief] PASS: {count} Game Jam checks (war seed {wars}, disaster seed {disasters}; " +
                $"same-month defense, five waves, defeat, 9/9, v{Chapter.SaveVersion} saves).");
        }
        finally
        {
            // Never touch the normal slot directory.
            if (Directory.Exists(folder))
            {
                foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
                Directory.Delete(folder);
            }
        }
    }

    static Chapter Reload(Chapter c, SaveStore store)
    {
        string snapshot=JsonUtility.ToJson(c.Capture());
        store.Write(1,c,"河湾演练");
        var copy=store.Read(1).Chapter;
        Check(copy.IsJam && JsonUtility.ToJson(copy.Capture())==snapshot,"lossless jam save, turn "+c.Turn);
        return copy;
    }

    static void Next(Chapter c)
    {
        if (c.Crisis>0) Check(c.Pay(0),"pay teaching event");
        if (c.EventId==2) Check(c.Choose(2),"decline caravan");
        int turn=c.Turn, food=c.ProjectedFood, gold=c.ProjectedGold;
        c.EndMonth();
        Check(c.Turn==turn+1 && c.M.Food==food && c.M.Gold==gold,"month/forecast "+turn);
    }

    static Skirmish Fight(Chapter c,int enemy)
    {
        var f=c.Fight;
        Check(f.Enemy==enemy && f.Army==c.M.Troops && c.StartBattle(Order.Attack,0),"deploy vs "+enemy);
        c.AdvanceBattle(10000);
        Check(f.Finished,"battle resolved");
        return f;
    }

    static void Take(Chapter c,int id,int army,int grain,int gold,int serfs,int free)
    {
        var m=c.M;
        int a=m.Count(0), b=m.Count(1), food=m.Food, cash=m.Gold, land=m.LandCount;
        Check(c.Attack(id) && Fight(c,army).Won,"capture "+id);
        c.AdvanceBattle(10001);
        Check(m.Owns(id) && m.LandCount==land+1 && !c.Attack(id),"claim once "+id);
        Check(m.Count(0)==a+serfs && m.Count(1)==b+free && m.Food==food+grain && m.Gold==cash+gold,
            "separate first prize and site spoils "+id);
    }

    static Chapter Funded(int seed)
    {
        var state=Chapter.NewJam(seed).Capture();
        state.Manor.Troops=320;
        var c=Chapter.Restore(state);
        c.M.Reward(2000,8000);
        Next(c); Next(c);
        Check(c.Pay(0),"repair before campaigns");
        return c;
    }

    static Chapter Four(int seed)
    {
        var c=Funded(seed);
        Take(c,1,10,0,6,1,1);
        Check(c.M.HousingUsed==13 && c.JamStageOpen(1),"Xilin double award");
        Take(c,3,6,10,0,0,0);
        Take(c,2,16,15,0,0,0);
        Check(!c.JamStageOpen(2),"no early second stage");
        Take(c,5,25,0,10,0,0);
        Check(c.JamStageOpen(1) && c.JamStageOpen(2) && !c.JamStageOpen(3),"simultaneous stage start");
        return c;
    }

    static void MixedRoad(SaveStore store)
    {
        // The fourth capture is a different district on this route. Saving after
        // the first draw must not restart the random stream for the second one.
        for (int seed=1;seed<=16;seed++)
        {
            var original=Funded(seed);
            Take(original,3,6,10,0,0,1);
            var loaded=Reload(original,store);
            foreach (var c in new[]{original,loaded})
            {
                Take(c,8,40,14,0,1,0);
                Take(c,2,16,15,0,0,0);
                Take(c,6,60,10,0,0,1);
                Check(c.JamStageOpen(2) && c.M.Count(0)==2,"early ford, no Xilin award");
            }
            Check(original.JamLabel(2)==loaded.JamLabel(2) &&
                JsonUtility.ToJson(original.Capture())==JsonUtility.ToJson(loaded.Capture()),
                "same combat results and second draw after disk reload "+seed);
            if (seed!=1) continue;
            Take(loaded,5,25,0,10,0,0);
            Take(loaded,7,90,0,16,0,0);
            loaded=Reload(loaded,store);
            Check(loaded.JamWaveSize(2)==4 && loaded.JamWaveSize(3)==54 && loaded.JamWaveSize(4)==80 &&
                !loaded.Attack(1),"remaining Xilin instead of Blue Valley");
        }
    }

    static void Lock(Chapter c)
    {
        Take(c,8,40,14,0,1,0);
        Check(!c.JamStageOpen(3),"no coalition at 5/9");
        Take(c,6,60,10,0,0,1);
        Check(c.JamStageOpen(3) && c.JamMonthsLeft(3)==4 && c.JamLaw && !c.Attack(7) && !c.Attack(9),
            "four-month lock, no seventh siege, automatic law");
        var invalid=c.Capture();
        invalid.Jam.WavesWon=1;
        bool rejected=false;
        try { Chapter.Restore(invalid); }
        catch (InvalidDataException) { rejected=true; }
        Check(rejected && c.JamWavesWon==0,"reject skipped waves before deadline");
    }

    static void Defend(Chapter c,K kind,int enemy,int wave=0)
    {
        int turn=c.Turn, before=c.M.Troops, old=c.M.Wounded;
        c.EndMonth();
        Check(c.Turn==turn && c.Defending && c.World==kind && c.WorldEnemy==enemy && c.BeginDefense(),
            "forced defense "+kind+" vs "+enemy);
        var f=Fight(c,enemy);
        int returned=wave>0?(f.Wounded*70+50)/100:0;
        c.AdvanceBattle(10001);
        Check(f.Won && f.Wounded>0 && f.Army==before && c.Turn==turn,"win, no month gap "+kind);
        Check(c.M.Troops==before-f.Losses+returned && c.M.Wounded==old+f.Wounded-returned,
            "only new coalition wounds receive immediate relief");
        if (wave>0) Check(c.JamWavesWon==wave && c.JamLastReturned==returned,"wave settled once "+wave);
    }

    static Chapter Waves(Chapter c,SaveStore store)
    {
        int[] enemies={40,36,54,80,70};
        for (int i=0; i<enemies.Length; i++)
        {
            Check(!c.WorldWon && !c.WorldLost && c.M.LandCount==6 && c.Rank==0,"no early surrender "+i);
            if (i==2)
            {
                var lost=Chapter.Restore(c.Capture());
                Check(lost.M.Dismiss(lost.M.Roster-1) && lost.BeginDefense(),"last defender");
                Check(!Fight(lost,enemies[i]).Won && lost.WorldLost && !lost.WorldWon &&
                    lost.M.LandCount==6 && lost.Rank==0,"one lost wave ends campaign");
                lost=Reload(lost,store);
                Check(lost.WorldLost && !lost.BeginDefense() && !lost.Attack(7),"lost save cannot retry wave");
            }
            int population=c.M.Population, food=c.M.Food, gold=c.M.Gold;
            Defend(c,K.Siege,enemies[i],i+1);
            Check(c.M.Population==population && c.M.Food==food && c.M.Gold==gold,
                "neither defense nor surrender grants capture prizes");
            c=Reload(c,store);
        }
        return c;
    }

    static void Victory(Chapter c)
    {
        Check(c.WorldWon && !c.WorldLost && c.M.Unified && c.M.LandCount==9 && c.Rank==1 &&
            c.PendingRank==0 && !c.ContinueFree(),"victory grants viscount, no gift or free play");
        int t=c.Turn, people=c.M.Population;
        c.EndMonth();
        Check(c.Turn==t && c.M.Population==people && !c.BeginDefense(),"terminal, no duplicate settlement");
    }

    static void DoubleDefense(int seed, SaveStore store)
    {
        var c=Reload(Four(seed),store);
        Lock(c);
        Next(c);
        c.SelectJamStage(2);
        Check(c.WorldFirstIntel && c.WorldEnemy==100,"pass opens despite riders");
        var branch=Chapter.Restore(c.Capture());
        Check(branch.WorldAct(2) && branch.InterceptFight && Fight(branch,36).Won,"intercept");
        Next(branch);
        branch.SelectJamStage(2);
        Check(branch.WorldIntercepted && branch.WorldEnemy==64 && !branch.WorldAct(0),"intercept excludes payments");
        Next(c);
        Check(c.M.Move(-1,0,Manor.Ford,true) && c.M.FordWorkers==2,"staff two stakes workers");
        for (int i=1; i<=2; i++)
        {
            c.SelectJamStage(2);
            int food=c.M.Food;
            Check(c.WorldAct(0) && !c.WorldAct(0) && c.M.Food==food-15 && c.WorldEnemy==100-16*i,
                "one roadblock per month");
            c=Reload(c,store);
            Next(c);
            Check(c.Capture().Jam.First.Progress==i,"unselected ford advances alongside roadblocks");
        }
        Check(c.Turn==6 && c.M.FordWorkers==0,"defense and coalition due together");
        Defend(c,K.Riders,26);
        c=Reload(c,store);
        Defend(c,K.Pass,68);
        Check(c.M.Wounded>0 && c.Defending && c.JamWavesWon==0,"no reset before first coalition wave");
        Victory(Waves(c,store));
    }

    static void DisasterOverlap(int seed, SaveStore store)
    {
        var c=Four(seed);
        Lock(c);
        var m=c.M;
        Check(m.Move(-1,1,3) && m.Move(-1,1,2) && m.Move(-1,0,4) && m.Move(-1,2,1) &&
            m.Idle<4 && m.TradeIncome>0,"trade and flood exposed");
        Next(c); Next(c); Next(c);
        c.SelectJamStage(1);
        int tradeLoss=m.TradeIncome-m.TradeIncome/3;
        Check(c.WorldDisaster && c.WorldGoldLoss==8+tradeLoss && c.WorldAct(1) &&
            c.WorldGoldLoss==tradeLoss && c.WorldFoodLoss==15,"both losses apply to same treasury");
        c=Reload(c,store);
        var branch=Chapter.Restore(c.Capture());
        branch.SelectJamStage(2);
        int food=branch.M.Food;
        Check(branch.WorldAct(0) && branch.M.Food==food-30 && branch.WorldGoldLoss==0 &&
            branch.WorldFoodLoss==15 && branch.JamStageOpen(1) && !branch.JamStageOpen(2),
            "trade recovers without closing flood");
        Next(c);
        Check(c.Turn==6 && c.Defending && c.JamStageOpen(1) && c.JamStageOpen(2),
            "unresolved disasters cannot postpone coalition");
        c=Waves(c,store);
        Check(!c.WorldWon && !c.M.Unified && !c.Defending,"unresolved crises still required");
        Next(c); Next(c);
        Victory(Reload(c,store));
    }
}
