using System;
using System.IO;
using Fief;
using UnityEngine;
using K = Fief.WorldKind;

// Fund only the initial stock and roster. Captures, crisis draws, orders,
// casualties, deadlines, surrenders and promotion go through the player API.
// Legacy and malformed-save fixtures edit only the dates or fields under test.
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
            for(int i=1;i<=3;i++)
                Check(!empty.JamReceived(i) && empty.JamPublicLabel(i)=="" && !empty.SelectJamStage(i),
                    "no undispatched letter "+i);
            Check(!empty.JamInterceptWindow,"no interception before dispatch");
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
            ClockCompatibility(wars,disasters,store);
            DoubleDefense(wars,store,false);
            DoubleDefense(wars,store,true);
            EarlyCoalition(wars,store);
            DisasterOverlap(disasters,store,false);
            DisasterOverlap(disasters,store,true);
            Debug.Log($"[Fief] PASS: {count} Game Jam checks (war seed {wars}, disaster seed {disasters}; " +
                $"dispatch clocks, same-month defense, five waves, defeat, 9/9, v{Chapter.SaveVersion} saves).");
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

    static Chapter Three(int seed)
    {
        var c=Funded(seed);
        Take(c,1,10,0,6,1,1);
        Check(c.M.HousingUsed==13 && c.JamStageOpen(1),"Xilin double award");
        Take(c,3,6,10,0,0,0);
        Take(c,2,16,15,0,0,0);
        Check(!c.JamStageOpen(2) && !c.JamReceived(2) && c.JamPublicLabel(2)=="","no early second stage");
        return c;
    }

    static Chapter Four(int seed,bool delayed=false)
    {
        var c=Three(seed);
        if (delayed) Next(c);
        Take(c,5,25,0,10,0,0);
        Check(c.JamStageOpen(1) && c.JamStageOpen(2) && !c.JamStageOpen(3),"simultaneous stage start");
        Check(c.JamReceived(1) && c.JamPublicLabel(1)=="河湾来报" && c.JamReceived(2) &&
            c.JamPublicLabel(2)=="山道来报" && !c.JamInterceptWindow,"only clues before confirmation");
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
        Check(!c.JamStageOpen(3) && !c.JamReceived(3) && c.JamPublicLabel(3)=="","no coalition at 5/9");
        for(int wave=1;wave<=5;wave++)
            Check(c.JamWaveName(wave)=="" && c.JamWaveSize(wave)==0,"hidden wave "+wave);
        Take(c,6,60,10,0,0,1);
        Check(c.JamStageOpen(3) && c.JamMonthsLeft(3)==4 && c.JamLaw && !c.Attack(7) && !c.Attack(9),
            "four-month lock, no seventh siege, automatic law");
        Check(c.JamReceived(3) && c.JamPublicLabel(3)=="联军轮攻" &&
            c.JamWaveName(1)=="先锋" && c.JamWaveSize(1)==40 && c.JamWaveName(5)=="中军" && c.JamWaveSize(5)==70,
            "known coalition after sixth capture");
        RejectClock(c,3,3,5,6);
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
        var expected=wave==5 ? GuardTrait.Resilient : GuardTrait.None;
        Check(c.Target.Trait==expected && c.Fight.Trait==expected,"only the final army is resilient: "+kind+" "+wave);
        var f=Fight(c,enemy);
        int returned=wave>0?(f.Wounded*70+50)/100:0;
        c.AdvanceBattle(10001);
        Check(f.Won && f.Wounded>0 && f.Army==before && c.Turn==turn,"win, no month gap "+kind);
        Check(c.M.Troops==before-f.Losses+returned && c.M.Wounded==old+f.Wounded-returned,
            "only new coalition wounds receive immediate relief");
        if (wave>0) Check(c.JamWavesWon==wave && c.JamLastReturned==returned,"wave settled once "+wave);
    }

    static void FinalArmy(Chapter c)
    {
        // 从相同波次存档各打一拍，双方 70 人，不触发溃败；不动原档的兵力或抽签。
        foreach(var order in new[]{Order.Attack,Order.Guard,Order.Trick})
        {
            var copy=Chapter.Restore(c.Capture());
            Check(copy.M.Dismiss(copy.M.Roster-70) && copy.M.Troops==70 && copy.BeginDefense()
                && copy.Target.TraitName=="坚韧" && copy.StartBattle(order,0),"deploy against resilient final army");
            var f=copy.Fight;
            double scale=f.ArmyFactor;
            copy.AdvanceBattle(.5);
            int hit=order==Order.Attack ? 4 : order==Order.Guard ? 1 : f.History[0].TrickWorked ? 5 : 1;
            Check(f.History[0].Event==BattleEvent.Rush && Math.Abs(1050-f.EnemyPower-hit*.95*scale)<1e-7,
                "final army damage reduction on "+order);
        }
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
            if (i==4) FinalArmy(c);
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

    static void RejectClock(Chapter c,int stage,params int[] offsets)
    {
        foreach(int offset in offsets)
        {
            var save=c.Capture();
            var s=stage==1 ? save.Jam.First : stage==2 ? save.Jam.Second : save.Jam.Third;
            s.Outbreak=s.Sign+offset;
            bool rejected=false;
            try { Chapter.Restore(save); }
            catch (InvalidDataException) { rejected=true; }
            Check(rejected,$"reject {s.Kind} at sign + {offset}");
        }
    }

    static Chapter OldDates(Chapter c,SaveStore store)
    {
        var save=c.Capture();
        var a=save.Jam.First;
        var b=save.Jam.Second;
        a.Outbreak=a.Sign+3;
        if(b.Stage==2) b.Outbreak=b.Sign+(b.Kind==K.Pass ? 4 : 3);
        var copy=Reload(Chapter.Restore(save),store);
        var after=copy.Capture().Jam;
        Check(after.First.Outbreak==a.Outbreak && after.Second.Outbreak==b.Outbreak,"keep already drawn old dates");
        return copy;
    }

    static void ClockCompatibility(int wars,int disasters,SaveStore store)
    {
        foreach(int seed in new[]{wars,disasters})
        {
            var c=Four(seed);
            var j=c.Capture().Jam;
            int second=seed==wars ? 6 : 5;
            Check(j.First.Sign==(seed==wars ? 3 : 2) && j.First.Outbreak==j.First.Sign+6 &&
                j.Second.Sign==2 && j.Second.Outbreak==2+second,"new clocks and July ford floor");
            Check(c.SelectJamStage(1) && c.WorldSign && c.WorldName=="河湾来报" &&
                c.SelectJamStage(2) && c.WorldSign && c.WorldName=="山道来报","journal titles do not reveal the draw");
            RejectClock(c,1,2,4,5,7);
            if(seed==wars) RejectClock(c,2,3,5,7);
            else RejectClock(c,2,2,4,6);

            Next(c);
            c=Reload(c,store);
            Check(c.SelectJamStage(2) && c.WorldFirstIntel && c.WorldName==(seed==wars ? "山道会师" : "驿路塌方") &&
                c.JamPublicLabel(2)==c.WorldName && c.JamInterceptWindow==(seed==wars),"second dispatch confirmed on its own clock");
            if(seed==wars)
            {
                Check(c.SelectJamStage(1) && c.WorldSign && c.WorldName=="河湾来报" && !c.M.FordOpen,
                    "early riders report remains a clue until July");
                Next(c);
            }
            Check(c.SelectJamStage(1) && c.WorldFirstIntel && c.WorldName==(seed==wars ? "渡口夜骑" : "洪峰分流") &&
                c.JamPublicLabel(1)==c.WorldName && !c.WorldUrgent,"first dispatch confirmed on its own clock");

            var mixed=OldDates(Three(seed),store);
            Take(mixed,5,25,0,10,0,0);
            var clocks=Reload(mixed,store).Capture().Jam;
            Check(clocks.First.Outbreak==clocks.First.Sign+3 && clocks.Second.Outbreak==clocks.Second.Sign+second,
                "an old first dispatch does not shorten the newly generated second one");
        }

        // 收第四地次月恰逢夜骑守庄，击退后仍可在同月截击山道前锋。
        var late=Three(wars);
        while(late.Turn<8) Next(late);
        Take(late,5,25,0,10,0,0);
        Next(late);
        Check(late.Defending && !late.JamInterceptWindow,"mandatory defense before interception");
        Defend(late,K.Riders,38);
        Check(late.JamInterceptWindow && late.SelectJamStage(2) && late.CanWorldAct(2),"same-month interception restored");
    }

    static void DoubleDefense(int seed, SaveStore store,bool legacy)
    {
        // 新局第 3 回合拿第四地，第 5 回合拿第六地；旧局三封信都在第 2 回合发出。
        var c=Reload(Four(seed,!legacy),store);
        if (legacy) { c=OldDates(c,store); Lock(c); }
        Next(c);
        Check(c.SelectJamStage(1) && c.JamInterceptWindow,"unselected pass still shows its one-month opportunity");
        Check(c.SelectJamStage(2) && c.WorldFirstIntel && c.WorldEnemy==100 && !c.WorldUrgent &&
            c.JamPublicLabel(2)=="山道会师" && !c.WorldAct(0),"pass opens despite riders");
        var branch=Chapter.Restore(c.Capture());
        Check(branch.WorldAct(2) && branch.InterceptFight,"intercept deployment");
        branch.CancelDeployment();
        Check(branch.JamInterceptWindow && branch.WorldAct(2) && Fight(branch,36).Won && !branch.JamInterceptWindow,
            "intercept consumes the opportunity");
        Next(branch);
        branch.SelectJamStage(2);
        Check(branch.WorldIntercepted && branch.WorldEnemy==64 && !branch.WorldAct(0),"intercept excludes payments");
        Next(c);
        Check(!c.JamInterceptWindow && c.SelectJamStage(2) && !c.WorldAct(2),"missed interception does not reopen");
        if (!legacy) Lock(c);
        Check(c.M.Move(-1,0,Manor.Ford,true) && c.M.FordWorkers==2,"staff two stakes workers");
        Check(!c.FordFortified,"a full crew is not a completed barricade");
        for (int i=1; i<=2; i++)
        {
            c.SelectJamStage(2);
            int food=c.M.Food;
            Check(c.WorldAct(0) && !c.WorldAct(0) && c.M.Food==food-15 && c.WorldEnemy==100-16*i,
                "one roadblock per month");
            c=Reload(c,store);
            Next(c);
            Check(c.Capture().Jam.First.Progress==i,"unselected ford advances alongside roadblocks");
            Check(c.FordFortified==(i==2),"only the second shoal completes the ford");
        }
        if(!legacy)
        {
            Check(c.M.FordWorkers==0 && c.SelectJamStage(2) && !c.WorldAct(0) && !c.WorldUrgent,
                "longer deadline gives no extra roadblocks");
            Next(c);
            Check(c.SelectJamStage(1) && c.WorldUrgent && c.SelectJamStage(2) && c.WorldUrgent,
                "both letters urgent in final preparation month");
            Next(c);
        }
        Check(c.Turn==(legacy ? 6 : 9) && c.M.FordWorkers==0 && c.Defending,"defense and coalition due together");
        Defend(c,K.Riders,26);
        c=Reload(c,store);
        Check(c.FordFortified && !c.M.FordOpen && !c.M.Move(-1,0,Manor.Ford),
            "finished ford stays closed on the next letter after reload");
        Defend(c,K.Pass,68);
        Check(c.M.Wounded>0 && c.Defending && c.JamWavesWon==0,"no reset before first coalition wave");
        Victory(Waves(c,store));
    }

    static void EarlyCoalition(int seed,SaveStore store)
    {
        // 同月连收六地时，五波第 6 回合先到，会师第 8 回合、夜骑第 9 回合。
        var c=Four(seed);
        Lock(c);
        for(int turn=3;turn<=5;turn++)
        {
            Next(c);
            Check(!c.Defending && c.SelectJamStage(1) && !c.WorldUrgent && c.SelectJamStage(2) && !c.WorldUrgent,
                "no premature warning");
        }
        Next(c);
        Check(c.Turn==6 && c.World==K.Siege && c.Defending,"coalition arrives first");
        c=Waves(c,store);
        Check(c.JamWavesWon==5 && !c.WorldWon && c.M.LandCount==6 && c.Rank==0 &&
            c.JamStageOpen(1) && c.JamStageOpen(2) && !c.JamStageOpen(3) && !c.Attack(7),
            "five waves do not replace either unresolved defense");
        Next(c);
        Check(c.SelectJamStage(1) && !c.WorldUrgent && c.SelectJamStage(2) && c.WorldUrgent,
            "only pass urgent");
        Next(c);
        var lost=Reload(c,store);
        Check(lost.M.Dismiss(lost.M.Roster-1) && lost.BeginDefense() && !Fight(lost,100).Won,
            "lose to the pass after winning all five waves");
        lost=Reload(lost,store);
        Check(lost.WorldLost && !lost.WorldWon && lost.M.LandCount==6 && lost.Rank==0,"no posthumous promotion");
        Defend(c,K.Pass,100);
        Check(!c.WorldWon && c.SelectJamStage(1) && c.WorldUrgent && !c.JamStageOpen(2) &&
            c.JamReceived(2) && c.JamPublicLabel(2)=="山道会师","past letter kept, riders still pending");
        Next(c);
        Defend(c,K.Riders,38);
        Victory(Reload(c,store));
    }

    static void DisasterOverlap(int seed, SaveStore store,bool legacy)
    {
        var c=Four(seed);
        if (legacy) c=OldDates(c,store);
        Lock(c);
        var m=c.M;
        Check(m.Move(-1,1,3) && m.Move(-1,1,2) && m.Move(-1,0,4) && m.Move(-1,2,1) &&
            m.Idle<4 && m.TradeIncome>0,"trade and flood exposed");
        for(int t=3;t<=5;t++)
        {
            Next(c);
            if (legacy && t==5) break;
            Check(c.SelectJamStage(1) && c.WorldIntel && c.WorldUrgent==(legacy && t==4) &&
                c.SelectJamStage(2) && c.WorldIntel && c.WorldUrgent==(legacy && t==4) &&
                c.WorldGoldLoss==0 && c.WorldFoodLoss==0,"no extra disaster costs during preparation");
        }
        if(!legacy)
        {
            Next(c);
            Check(c.Turn==6 && c.Defending && c.World==K.Siege,"coalition deadline unchanged before disasters");
            c=Waves(c,store);
            m=c.M;
            Check(!c.WorldWon && c.SelectJamStage(2) && c.WorldUrgent && c.SelectJamStage(1) && !c.WorldUrgent,
                "last month for trade, no early flood alarm");
            Next(c);
            Check(c.SelectJamStage(2) && c.WorldLeft==3 && !c.WorldUrgent && c.SelectJamStage(1) &&
                c.WorldUrgent && c.WorldGoldLoss==c.TradeDamage && c.TradeDamage>0,"trade starts alone");
            Next(c);
        }
        Check(c.SelectJamStage(1) && c.WorldLeft==2 && !c.WorldUrgent,"two flood months only");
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
        if (legacy)
        {
            Check(c.Turn==6 && c.Defending && c.JamStageOpen(1) && c.JamStageOpen(2),
                "unresolved disasters cannot postpone coalition");
            c=Waves(c,store);
        }
        Check(!c.WorldWon && !c.M.Unified && !c.Defending && c.SelectJamStage(1) && c.WorldLeft==1 &&
            c.SelectJamStage(2) && c.WorldLeft==(legacy ? 2 : 1),"unresolved crises still required");
        Next(c);
        if (legacy) Next(c);
        Check(c.Turn==(legacy ? 8 : 10) && !c.TradeInterrupted && c.WorldFoodLoss==0,"no extended disaster penalties");
        Victory(Reload(c,store));
    }
}
