using System;
using System.IO;
using Fief;
using UnityEngine;
using K = Fief.WorldKind;

// Isolated fixtures. Only the treasury and starting roster are funded; timing,
// draws, jobs, research, deliveries and battle losses use normal Chapter calls.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class WorldChecks
{
    static int count;
    static void Check(bool ok, string label)
    {
        count++;
        if (!ok) throw new InvalidOperationException($"[Fief] World #{count}: {label}");
    }

    [UnityEditor.MenuItem("Tools/Fief/Check three world crises")]
    public static void Run()
    {
        count=0;
        var path=Path.Combine(Path.GetTempPath(),"FiefWorld-"+Guid.NewGuid().ToString("N"));
        var save=new SaveStore(path);
        try
        {
            Directory.CreateDirectory(path);
            VersionNine(save);
            Timing(save);
            Invasions(save);
            Disasters(save);
            Debug.Log($"[Fief] PASS: {count} world checks (six crises, both finales, free play, defeat, v{Chapter.SaveVersion} saves).");
        }
        finally
        {
            if (Directory.Exists(path))
            {
                foreach (string f in Directory.GetFiles(path)) File.Delete(f);
                Directory.Delete(path);
            }
        }
    }

    static Chapter Reload(Chapter c, SaveStore store)
    {
        var json=JsonUtility.ToJson(c.Capture());
        store.Write(1,c,"世界局势");
        var copy=store.Read(1).Chapter;
        Check(JsonUtility.ToJson(copy.Capture())==json,"save/load is lossless "+c.World+" "+c.Turn);
        return copy;
    }

    static void Next(Chapter c)
    {
        if (c.EventId==2) Check(c.Choose(2),"annual caravan");
        if (c.WorldOffer) Check(c.ChooseWorld(false),"decline commission");
        int t=c.Turn, food=c.ProjectedFood, gold=c.ProjectedGold;
        c.EndMonth();
        Check(c.Turn==t+1 && c.M.Food==food && c.M.Gold==gold,"forecast vs actual turn "+t);
    }

    static Chapter January(int seed, bool built=true)
    {
        var state=new Chapter(seed).Capture();
        state.Manor.Troops=540;
        var c=Chapter.Restore(state);
        c.M.Reward(2000,8000,500);
        Check(c.M.Move(-1,0,4) && c.M.Move(-1,1,3) && c.M.Idle==2,"two hands free");
        if (built)
        {
            foreach (int id in new[]{Tech.Fields,Tech.Camp,Tech.Supply,Tech.Shields,Tech.Assault,
                Tech.Scouts,Tech.Guides,Tech.Screen,Tech.Survey})
                Check(c.M.Research(id),"tech "+id);
            Check(c.M.Build(2) && c.M.Build(2) && c.M.TroopCap==90,"largest training capacity");
        }
        for(int i=0;i<10;i++)
        {
            Check(c.WorldStage==0 && !c.WorldOffer && c.World==K.None,"first year only "+i);
            if(i==2 || i==8) Check(c.Crisis==(i==2?1:2) && c.Pay(0),"tutorial "+i);
            Next(c);
        }
        Check(c.M.Year==2 && c.M.Month==1 && c.WorldStage==1 && c.WorldOffer && !c.Defending,
              "report opens world sequence; no 9/9 prerequisite");
        return c;
    }

    [Serializable]
    sealed class Envelope { public int version; public string payload, sha256; }

    static Chapter Import(ChapterState state, int version, SaveStore save)
    {
        string payload="{\"name\":\"旧河湾\",\"savedUtc\":639342435857778701,\"state\":"+JsonUtility.ToJson(state)+"}";
        using var sha=System.Security.Cryptography.SHA256.Create();
        var header=new Envelope { version=version,payload=payload,
            sha256=Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(payload))) };
        File.WriteAllText(save.PathFor(2),JsonUtility.ToJson(header));
        return save.Read(2).Chapter;
    }

    // The five originals are from the packaged Windows v9 world review.
    // Never resave them in place; round trips go into the temporary test slots.
    static void VersionNine(SaveStore save)
    {
        string folder=Environment.GetEnvironmentVariable("FIEF_V9_REVIEW");
        if(string.IsNullOrEmpty(folder)) return;
        var old=new SaveStore(folder);
        for(int i=0;i<5;i++)
        {
            int slot=i%4;
            string path=old.PathFor(slot)+(i==4?".bak":"");
            Check(JsonUtility.FromJson<Envelope>(File.ReadAllText(path)).version==9,"original v9 header "+i);
            var c=old.Read(slot,i==4).Chapter;
            Check(!c.M.FordOpen && c.M.FordWorkers==0 && c.WorldStage==3 && c.WorldHistory(1)!="",
                "v9 retains history without assigning labour "+i);
            if(i<3)
                Check(c.World==K.Siege && c.WorldEnemy==240 && c.M.HasEventTech(6) && c.WorldLost==(i==0) &&
                    c.Defending==(i==1) && c.WorldWon==(i==2),"v9 siege outcome and S6 "+i);
            else
                Check(c.World==K.Famine && c.WorldBought && c.WorldProgress==(i==3?1:3) &&
                    c.WorldWon==(i==4) && !c.CanWorldAct(1),"v9 famine and external cart "+i);
            Reload(c,save);
            Check(JsonUtility.FromJson<Envelope>(File.ReadAllText(save.PathFor(1))).version==Chapter.SaveVersion,
                "migrated header "+i);
        }
        Debug.Log($"[Fief:v9] read four slots and one backup, rewrote separate v{Chapter.SaveVersion} copies.");
    }

    static void Legacy(Chapter source, SaveStore save)
    {
        // A synthetic v8 chapter with no world record: importing an established manor
        // must never backdate an attack, rerun the first winter, or charge a missed stage.
        var state=source.Capture();
        state.World=null;
        var migrated=Import(state,8,save);
        Check(migrated.Turn==source.Turn && migrated.M.Gold==source.M.Gold && migrated.M.Food==source.M.Food &&
              migrated.WorldStage==1 && migrated.World==K.None && migrated.WorldOffer && !migrated.Defending,
              "v8 starts at stage one this month");
        Next(Reload(migrated,save));
    }

    static void InvalidFord(ChapterState state, SaveStore save, string reason, int version=Chapter.SaveVersion)
    {
        bool rejected=false;
        try { Import(state,version,save); }
        catch(InvalidDataException) { rejected=true; }
        Check(rejected,"reject invalid ford: "+reason);
    }

    static void FordCases(Chapter c, SaveStore save)
    {
        const int ford=Manor.Ford;
        var m=c.M;
        Check(c.WorldFirstIntel && m.FordOpen && m.FordWorkers==0 && m.JobOf(ford)==Manor.FordJob &&
            m.Capacity(ford)==2 && m.Yield(ford)==0 && m.Slots(Manor.FordJob)==2,"temporary worksite");
        Check(!m.CanBuild(ford) && !m.Demolish(ford) && !m.Build(ford,true) && m.HousingCap==14,
            "worksite is neither a permanent structure nor housing");
        Check(!m.Move(-1,1,ford) && !m.Move(-1,2,ford) && !m.Move(3,1,ford) && m.FordWorkers==0,
            "freemen and nobles cannot build stakes");
        Check(m.BuySerf() && m.BuySerf() && m.SiteWorkers(-1,0)==2,"hire two actual serfs");
        var idle=Chapter.Restore(c.Capture());
        Next(idle); Next(idle);
        Check(idle.WorldProgress==0 && idle.Defending && idle.WorldEnemy==54 && idle.M.SiteWorkers(-1,0)==2 &&
            !idle.M.FordOpen && !idle.M.Move(-1,0,ford),"two idle serfs give no automatic progress");
        var bad=idle.Capture();
        bad.Manor.People[^1].Site=ford;
        InvalidFord(bad,save,"expired site");
        bad=c.Capture();
        bad.Manor.People[0].Site=ford;
        InvalidFord(bad,save,"noble");
        var waiting=Chapter.Restore(c.Capture());
        waiting.M.Arrive(3);
        bad=waiting.Capture();
        Check(waiting.M.Waiting(0)==1 && !bad.Manor.People[^1].Housed,"last serf is in a tent");
        bad.Manor.People[^1].Site=ford;
        InvalidFord(bad,save,"serf in tent");
        var single=Chapter.Restore(c.Capture());
        Check(single.M.Move(-1,0,ford),"one serf");
        single=Reload(single,save);
        Next(single);
        Check(single.WorldProgress==0 && single.M.FordWorkers==1,"one remains but does not build");
        Next(single);
        Check(single.Defending && single.WorldEnemy==54 && !single.M.FordOpen &&
            single.M.FordWorkers==0 && single.M.SiteWorkers(-1,0)==2,"two single shifts never combine");
        var mixed=Chapter.Restore(c.Capture());
        Check(mixed.M.Move(4,0,ford) && mixed.M.Harvest==0 && mixed.M.Move(ford,0,4) &&
            mixed.M.Harvest==m.Harvest,"reassign a farmer without duplicating yield");
        int food=m.FoodDelta;
        Check(m.Move(-1,0,ford,true) && m.FordWorkers==2 && m.FoodDelta==food-2 && !m.Move(4,0,ford),
            "two slots, no idle food or overfill");
        bad=c.Capture();
        InvalidFord(bad,save,"not a valid site in v9",9);
        bad.Manor.People[3].Site=ford;
        InvalidFord(bad,save,"third serf");
        var partial=Reload(c,save);
        Next(partial);
        Check(partial.WorldProgress==1 && partial.M.FordWorkers==2 &&
            partial.M.Move(ford,0,-1,true) && partial.M.FordWorkers==0,"crew stays until withdrawn");
        var previous=Import(partial.Capture(),9,save); // old idle rule could leave one completed barrier
        Check(previous.WorldProgress==1 && previous.M.FordOpen && previous.M.FordWorkers==0 &&
            previous.M.SiteWorkers(-1,0)==2,"v9 progress remains but no crew invented");
        Next(previous);
        Check(previous.WorldEnemy==49 && previous.Defending && !previous.CanClaimEventTech(6),
            "migrated save needs explicit staffing");
        Check(partial.M.Move(-1,0,ford),"one serf returns");
        Next(partial);
        Check(partial.WorldProgress==1 && partial.Defending && partial.M.FordWorkers==0 &&
            partial.M.SiteWorkers(-1,0)==2,"arrival releases an incomplete crew");
        Check(!partial.FordFortified,"an expired job with one barrier is not complete");
    }

    static void Timing(SaveStore save)
    {
        var slow=January(4,false);
        for(int i=0;i<4;i++)
        {
            Check(!slow.WorldSign && !slow.WorldIntel,"weak manor delayed");
            Next(slow);
        }
        Check(slow.WorldSign && slow.Turn==14,"latest lock after April");
        Next(slow);
        int first=slow.Turn;
        Check(slow.M.BuySerf() && slow.M.BuySerf() && slow.M.Move(-1,0,Manor.Ford,true),"long-window crew");
        Check(!slow.WorldUrgent,"classic first intel is not urgent");
        Next(slow);
        Check(slow.WorldUrgent,"classic alarm does not reveal a bonus month");
        Next(slow);
        Check(slow.WorldUrgent && slow.WorldIntel && slow.WorldProgress==2 && !slow.M.FordOpen && slow.M.FordWorkers==0 &&
            slow.M.SiteWorkers(-1,0)==2 && !slow.M.Move(-1,0,Manor.Ford),"early completion releases workers");
        var invalid=slow.Capture();
        invalid.Manor.People[^1].Site=Manor.Ford;
        InvalidFord(invalid,save,"already finished both barriers");
        slow=Reload(slow,save);
        Check(slow.FordFortified,"completed barriers are visible before claiming their technology");
        Next(slow);
        Check(slow.Turn-first==3 && slow.Defending,"long window");
        Check(!slow.CanClaimEventTech(3),"no premature S3 award");
        Legacy(slow,save);
        Fight(slow,44);
        int science=slow.M.Science;
        Check(slow.ClaimEventTech(3) && !slow.ClaimEventTech(3) && slow.M.Science==science,"claim S3 once free");
        slow=Reload(slow,save);
        Check(slow.M.Researched(Tech.Supply) && !slow.M.Researched(Tech.Camp) && !slow.M.Researched(Tech.Fields),
            "S3 offers no backfilled prerequisites");
        var a=January(136);
        var b=Chapter.Restore(a.Capture());
        var declined=Chapter.Restore(a.Capture());
        Check(declined.ChooseWorld(false),"decline old commission");
        var old=declined.Capture();
        old.News=old.World.Summary="婉拒委托，两种局势机会均等";
        var migrated=Import(old,9,save);
        Check(!migrated.WorldOffer && migrated.News==declined.News && migrated.WorldSummary==declined.WorldSummary &&
            !migrated.News.Contains("机会均等") && migrated.M.Gold==declined.M.Gold,"legacy letter cannot leak odds or pay twice");
        int gold=a.M.Gold;
        Check(a.WorldOfferGold==6 && a.ChooseWorld(true) && !a.ChooseWorld(true) && a.M.Gold==gold+6,
            "tax paid once");
        b.EndMonth();
        Check(!b.WorldOffer && b.WorldSign && b.Turn==11,"unanswered commission settled before lock");
        Next(a);
        Check(a.WorldSign && !a.WorldIntel && !a.CanWorldAct(0) && !a.M.FordOpen &&
            !a.M.Move(4,0,Manor.Ford),"sign before action");
        var copy=Chapter.Restore(a.Capture());
        Next(a); Next(copy);
        Check(a.WorldFirstIntel && copy.World==a.World && a.World==K.Riders,"load cannot reroll");
        Check(a.M.Move(-1,2,1) && a.M.Idle==1,"one hand left");
        Next(a); Next(a);
        Check(a.Defending && a.WorldProgress==0 && a.WorldEnemy==54,"single hands don't accumulate");
    }

    static void Fight(Chapter c, int enemy, bool intercept=false)
    {
        int land=c.TerritoryGain, gold=c.M.Gold, food=c.M.Food, t=c.Turn;
        if(intercept) Check(c.WorldAct(2) && c.InterceptFight,"intercept");
        else Check(c.Defending && !c.Attack() && c.BeginDefense() && c.DefenseFight,"must defend");
        var f=c.Fight;
        Check(f.Result==Outcome.Preparing && f.Enemy==enemy && f.TerrainBonus==0,"no frontier bonuses "+enemy);
        if (!intercept)
        {
            c.CancelDeployment();
            Check(c.Fight==f && c.Defending,"cannot cancel defense");
        }
        Check(c.StartBattle(Order.Attack,0),"start battle");
        if(!intercept)
        {
            c.HoldRetreat(true,0);
            Check(!f.Holding,"no retreat while defending");
        }
        c.AdvanceBattle(10000);
        int survivors=c.M.Roster;
        c.AdvanceBattle(10001);
        Check(f.Won && c.M.Roster==survivors && c.Turn==t && c.TerritoryGain==land &&
            c.M.Gold==gold && c.M.Food==food,"no duplicate settlement or spoils "+enemy);
    }

    static void Reach(Chapter c,K kind,bool disaster)
    {
        for(int i=0;i<22;i++)
        {
            if(c.World==kind && (disaster?c.WorldDisaster:c.WorldFirstIntel)) return;
            Next(c);
        }
        throw new InvalidOperationException($"Failed to reach {kind}: turn={c.Turn} world={c.World}");
    }

    static void Invasions(SaveStore save)
    {
        // Seed 136, decline commissions: three wars on the short warning windows.
        var c=January(136);
        Reach(c,K.Riders,false);
        Check(c.Turn==12 && c.WorldEnemy==54,"rider intelligence in March");
        FordCases(c,save);
        Next(c);
        Check(c.WorldProgress==1 && c.WorldEnemy==49 && c.M.FordWorkers==2,"first ford");
        c=Reload(c,save);
        Next(c);
        Check(c.Defending && c.Turn==14 && c.WorldEnemy==44 && !c.M.FordOpen &&
            c.M.SiteWorkers(-1,0)==2 && c.M.FordWorkers==0,"second ford");
        c=Reload(c,save);
        var wall=Chapter.Restore(c.Capture());
        Check(wall.ClaimEventTech(6) && !wall.ClaimEventTech(6),"completed stakes unlock S6 once");
        Check(!wall.M.Research(Tech.Fortify) && wall.M.Research(Tech.Fortify,true) &&
              wall.M.Research(Tech.Rotation,true) && !wall.M.CanResearch(Tech.Medicine),"fortification choice");
        Check(wall.M.Dismiss(wall.M.Roster-20) && wall.BeginDefense() && wall.Fight.Stakes &&
            wall.Fight.TerrainBonus==20 && wall.StartBattle(Order.Attack,0),"M7 and S6 in home defense");
        wall.AdvanceBattle(10000);
        Check(wall.Fight.RotationTriggered,"rotation restores strength below half");
        var doomed=Chapter.Restore(c.Capture());
        Check(doomed.M.Dismiss(doomed.M.Roster-1) && doomed.BeginDefense() &&
              doomed.StartBattle(Order.Attack,0),"one last defender");
        doomed.AdvanceBattle(10000);
        Check(doomed.WorldLost && !doomed.WorldWon,"only a fallen manor ends the game");
        doomed=Reload(doomed,save);
        int frozen=doomed.Turn;
        doomed.EndMonth();
        Check(doomed.Turn==frozen && !doomed.ContinueFree(),"defeat is final");
        Fight(c,44);
        Check(c.WorldClosed && !c.WorldLost && c.WorldStage==1,"riders repelled");
        int wounded=c.M.Wounded;
        Next(c);
        Check(c.WorldStage==2 && c.WorldOffer && c.WorldOfferGold==8 && wounded>0 && c.M.Wounded==0,
            "second stage begins after wounds heal");
        Reach(c,K.Pass,false);
        Check(c.Turn==21 && c.WorldEnemy==160 && !c.CanWorldAct(0),"vanguard opportunity");
        var supply=Chapter.Restore(c.Capture());
        Check(supply.WorldAct(2),"preview interception");
        supply.CancelDeployment();
        Check(supply.Fight==null && !supply.WorldTried && supply.CanWorldAct(2),"preview costs no attempt");
        Check(supply.WorldAct(2) && supply.StartBattle(Order.Guard,0),"intercept can start");
        supply.HoldRetreat(true,0);
        supply.AdvanceBattle(2);
        Check(supply.Fight.Result==Outcome.Withdrawn && !supply.WorldLost && !supply.CanWorldAct(2),
              "withdrawal consumes opportunity but not the game");
        supply=Reload(supply,save);
        for(int i=1;i<=2;i++)
        {
            Next(supply);
            int food=supply.M.Food;
            Check(supply.WorldAct(0) && !supply.WorldAct(0) && supply.M.Food==food-30 &&
                supply.WorldEnemy==160-27*i,"close one route per month");
        }
        Next(supply);
        Fight(supply,106);
        Fight(c,72,true);
        Check(c.WorldIntercepted && !c.WorldClosed && c.WorldEnemy==88 && !c.CanWorldAct(2),"vanguard gone");
        c=Reload(c,save);
        Next(c);
        Check(!c.CanWorldAct(0),"do not stack roadblocks and interception");
        Next(c); Next(c);
        Check(c.Defending && c.Turn==24,"main force arrives");
        Fight(c,88);
        Next(c);
        Check(c.WorldStage==3 && c.WorldOffer && c.WorldOfferGold==12,"last commission");
        Reach(c,K.Siege,false);
        Check(c.Turn==33 && c.WorldEnemy==340,"coalition");
        int gold=c.M.Gold;
        Check(c.WorldAct(1) && c.M.Gold==gold-100 && c.WorldEnemy==290 && !c.CanWorldAct(0),"one payment per month");
        c=Reload(c,save);
        Next(c);
        int oldFood=c.M.Food;
        Check(!c.CanWorldAct(1) && c.WorldAct(0) && c.M.Food==oldFood-66 && c.WorldEnemy==240,"two independent banners");
        Next(c); Next(c); Next(c);
        Check(c.Turn==37 && c.Defending,"last battle begins");
        Fight(c,240);
        Check(c.WorldWon && !c.WorldLost,"military victory");
        Free(Reload(c,save),save);
    }

    static void Free(Chapter c,SaveStore store)
    {
        int t=c.Turn;
        c.EndMonth();
        Check(c.Turn==t && c.ContinueFree() && c.FreePlay && !c.ContinueFree(),"only explicit free play resumes");
        c=Reload(c,store);
        for(int i=0;i<36;i++)
        {
            Next(c);
            Check(!c.WorldOffer && !c.WorldAlarm && !c.Defending && c.FreePlay,"no fourth crisis");
        }
    }

    static void Disasters(SaveStore save)
    {
        // Seed 93, decline commissions: flood -> trade -> famine.
        var c=January(93);
        Reach(c,K.Flood,true);
        Check(c.WorldLeft==2 && c.WorldGoldLoss==12 && c.WorldFoodLoss==0,"ferry starts on grain side");
        Check(c.WorldAct(1) && c.WorldSaveGold && c.WorldFoodLoss==18 && c.WorldGoldLoss==0,"protect merchants");
        Next(c);
        c=Reload(c,save);
        Check(c.WorldLeft==1 && c.WorldSaveGold && c.WorldFoodLoss==18,"ferry choice persists");
        Check(c.M.Move(4,0,-1) && c.M.Move(3,1,-1) && c.M.Idle==4 && c.WorldFoodLoss+c.WorldGoldLoss==0,"second raft");
        Next(c);
        Check(c.WorldStage==2 && !c.WorldLost && c.M.Move(-1,0,4) && c.M.Move(-1,1,3),"flood ended");
        Reach(c,K.Trade,true);
        Check(c.WorldLeft==3 && c.M.TradeIncome==5 && c.WorldGoldLoss==4,"one third of market only");
        var poor=Chapter.Restore(c.Capture());
        poor.M.Reward(0,-poor.M.Gold);
        Check(poor.M.Dismiss(poor.M.Roster-35) && poor.M.GoldDelta==2 && poor.ProjectedGold==-2 &&
            poor.M.Recruits==0,"lost income stops recruitment");
        Next(poor);
        Check(poor.M.GoldShort && poor.M.Roster==35 && !poor.WorldLost,"shortage is not loss");
        var wait=Chapter.Restore(c.Capture());
        Next(wait); Next(wait); Next(wait);
        Check(wait.WorldStage==3 && wait.WorldGoldLoss==0 && !wait.WorldLost,"embargo expires exactly once");
        int grain=c.M.Food;
        Check(c.WorldAct(0) && !c.WorldAct(0) && c.M.Food==grain-30 && c.WorldGoldLoss==0,"same-month detour");
        Next(c);
        Reach(c,K.Famine,true);
        Check(c.WorldLeft==3 && c.WorldFoodLoss==2,"famine hits occupied farm");
        var state=c.Capture();
        var low=Chapter.Restore(state);
        low.M.Reward(35-low.M.Food,74-low.M.Gold);
        Check(!low.WorldAct(0) && !low.WorldAct(1),"no borrowing from this harvest");
        for(int shipments=0;shipments<=3;shipments++)
        {
            var trial=Chapter.Restore(state);
            for(int j=0;j<3;j++)
            {
                if (j<shipments)
                {
                    int pay=j==0?1:0;
                    int before=pay==0?trial.M.Food:trial.M.Gold;
                    Check(trial.WorldAct(pay) && !trial.WorldAct(0) && !trial.WorldAct(1),"one cart per month");
                    Check(pay==0?trial.M.Food==before-36:trial.M.Gold==before-75,"delivery cost");
                    trial=Reload(trial,save);
                }
                if (j>0 && shipments>0) Check(!trial.CanWorldAct(1),"one imported cart per famine");
                Next(trial);
            }
            if(shipments<3)
            {
                Check(!trial.WorldLost && !trial.WorldWon && trial.WorldStage==3 && trial.Defending,"same final crisis");
                Fight(trial,342-42*shipments);
                Check(trial.WorldWon,"survive the famine's aftermath");
            }
            else
            {
                Check(trial.WorldWon && !trial.Defending,"all three carts disarm the garrison");
                Free(Reload(trial,save),save);
            }
        }
    }
}
