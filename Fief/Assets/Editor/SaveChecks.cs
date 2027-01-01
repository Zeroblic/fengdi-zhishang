using System;
using System.IO;
using Fief;
using UnityEngine;

// Exercise the real file format without touching any of the player's slots.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class SaveChecks
{
    static int count;

    [UnityEditor.MenuItem("Tools/Fief/Check save and load")]
    public static void Run()
    {
        count = 0;
        string dir = Path.Combine(Path.GetTempPath(), "FiefSaveChecks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var store = new SaveStore(dir);
            Slots(store);
            Continuation(store);
            Research(store);
            EventResearch(store);
            Keep(store);
            Harvest(store);
            Aides(store);
            Wounds(store);
            UpgradeV6(store);
            UpgradeV7(store);
            UpgradeV10(store);
            Debug.Log($"[Fief] PASS: {count} save checks.");
        }
        finally
        {
            foreach (string file in Directory.GetFiles(dir)) File.Delete(file);
            Directory.Delete(dir);
        }
    }

    static void Check(bool pass, string rule)
    {
        count++;
        if (!pass) throw new InvalidOperationException($"[Fief] Save #{count}: {rule}");
    }

    static void Reject(Action attempt, string rule)
    {
        try { attempt(); }
        catch (Exception e) when (e is IOException || e is InvalidDataException ||
                                  e is ArgumentException || e is InvalidOperationException ||
                                  e is FormatException) { Check(true, rule); return; }
        Check(false, rule);
    }

    static string State(Chapter ch) => JsonUtility.ToJson(ch.Capture());

    static void Slots(SaveStore store)
    {
        var ch = new Chapter(73);
        var m = ch.M;
        Reject(() => store.Read(1), "missing slot");
        store.Write(1, ch, "初春");
        Check(m.BuySerf(), "purchase");
        m.Reward(0, 20, 6);
        Check(m.Build(7, true) && m.Build(9, false) && m.Research(0) && m.Build(7), "alternate sites and research");
        Check(m.Move(-1, 0, 7, true) && m.Move(7, 0, 4), "split same class between fields");
        store.Write(2, ch, "东岸庄园");
        var saved = store.Read(2);
        var copy = saved.Chapter.M;
        Check(saved.Name == "东岸庄园" && State(saved.Chapter) == State(ch), "manual slot");
        Check(copy.SiteWorkers(7, 0) == 1 && copy.SiteWorkers(4, 0) == 1 && copy.SerfPrice == 15 && copy.Researched(0)
              && copy.Level(7) == 2 && copy.JobOf(9) == -1 && copy.Tents == 0, "purchase, explicit placements and layout");
        m.Reward(-200, -200);
        ch.EndMonth();
        m.Reward(500, 500);
        ch.EndMonth();
        store.Write(1, ch, "五月Test");
        var may = store.Read(1).Chapter;
        Check(may.M.FoodRecovery == 1 && may.M.GoldRecovery == 1 && may.Crisis == 1 && may.Left == 2
              && State(may) == State(ch), "overwritten slot, shortage recovery and flood");
        string path = store.PathFor(1);
        File.WriteAllText(path, File.ReadAllText(path).Replace("Test", "Edit"));
        Reject(() => store.Read(1), "edited payload fails integrity check");
        File.WriteAllText(path, "{}");
        Reject(() => store.Read(1), "invalid primary");
        store.Write(1, ch, "重建");
        var original = store.Read(1, true);
        Check(original.Name == "初春" && original.Chapter.EventId == 0 && original.Chapter.M.Idle == 4, "previous valid backup");
        Check(State(store.Read(2).Chapter) == State(saved.Chapter), "separate slot and independent instance");
        Reject(() => store.Write(2, ch, ""), "empty name refused");
        Check(store.Read(2).Name == saved.Name, "failed overwrite leaves primary playable");
        var broken = ch.Capture();
        broken.Manor.People[0].Site = 999;
        Reject(() => Chapter.Restore(broken), "invalid resident site");
        broken = ch.Capture();
        broken.Manor.People[1].Site = 4;
        Reject(() => Chapter.Restore(broken), "new saves must reject overcapacity");
        string old = Environment.GetEnvironmentVariable("FIEF_LEGACY_REVIEW");
        if (!string.IsNullOrEmpty(old))
        {
            var legacy = new SaveStore(old).Read(1);
            var converted = legacy.Chapter.M;
            Check(legacy.Legacy && converted.Month == 6 && converted.Reclaimed && converted.Food == 50 &&
                converted.Gold == 19 && converted.Troops == 6 && converted.Population == 12 && converted.Idle == 8, "v1 June fixture");
            Check(converted.Workers(0) == 2 && converted.Workers(1) == 1 && converted.SiteWorkers(10) == 0,
                "v1 overflow idles, never fills another field");
            store.Write(3,legacy.Chapter,legacy.Name);
            Check(!store.Read(3).Legacy && State(store.Read(3).Chapter) == State(legacy.Chapter), "v1 to current");
            Debug.Log($"[Fief:legacy] residents={converted.Population} idle={converted.Idle} troops={converted.Troops} food={converted.Food}");
        }
    }

    static void UpgradeV10(SaveStore store)
    {
        string root=Environment.GetEnvironmentVariable("FIEF_V10_REVIEW");
        if (string.IsNullOrEmpty(root)) return;
        foreach (string sub in new[]{"Saves", "Frontier/Saves", "FullTech/Saves", "World/FordSaves", "World/Saves"})
        {
            var source=new SaveStore(Path.Combine(root,sub));
            for (int slot=0;slot<SaveStore.Slots;slot++)
            {
                if (!File.Exists(source.PathFor(slot))) continue;
                Check(FileVersion(source,slot)==10, "expected v10 fixture");
                var old=source.Read(slot).Chapter;
                Check(old.M.CropIncome==0 && old.TechNotices==0 && old.Labor<=2,
                    "v10 keeps its farms, maps construction progress and preserves assignments");
                store.Write(1,old,"来信旧档");
                var copy=store.Read(1).Chapter;
                Check(State(copy)==State(old) && FileVersion(store,1)==Chapter.SaveVersion,
                    "v10 migration never grants a second noble or resets the ford");
            }
        }
    }

    static void Harvest(SaveStore store)
    {
        var c = new Chapter();
        var m = c.M;
        m.Reward(120,60,30);
        Check(!m.Build(9,true,true) && !m.Build(10,true,true), "商田仅开放在收复地块");
        var state=c.Capture();
        state.Manor.Reclaimed=true;
        state.Manor.Holdings=District.At(District.East).Bit;
        c=Chapter.Restore(state);
        m=c.M;
        int gold=m.Gold;
        Check(!m.Build(10,false,true) && m.Build(10,true,true) && m.Gold==gold-6 &&
            m.CropIncome==0 && m.Move(-1,0,10) && m.Harvest==7 && m.CropIncome==2 &&
            m.TradeIncome==0 && m.Gold==gold-6, "商田每岗少三粮多两金，不预支");
        int projected=c.ProjectedGold;
        c.EndMonth();
        Check(m.Gold==projected && c.NextTechGift==1, "商田预计与实账一致，算首收");
        Check(m.Research(Tech.Fields) && m.Build(10) && m.Move(-1,1,10) &&
            m.Harvest==16 && m.CropIncome==4, "升级扩岗，逐人结算");
        c.EndMonth();
        Check(m.Move(-1,2,Manor.Ford) && m.Idle==1, "修堤前派入贵族");
        c.EndMonth();
        Check(c.Labor==1 && m.FordWorkers==1, "仅在岗者计工");
        store.Write(1,c,"商田河堤");
        var d=store.Read(1).Chapter;
        Check(State(c)==State(d) && d.M.CropIncome==4 && d.M.Yield(10)==8 &&
            d.M.SiteWorkers(Manor.Ford,2)==1, "在岗读回，商田与修堤");
        var invalid=d.Capture();
        invalid.Manor.CropMask |= 1<<9;
        Reject(()=>Chapter.Restore(invalid), "主庄不能伪造商田");
        invalid=d.Capture();
        invalid.Manor.CropMask |= 1<<11;
        Reject(()=>Chapter.Restore(invalid), "未收复空地不能有商田");
        invalid=d.Capture(); invalid.TechNotices=64;
        Reject(()=>Chapter.Restore(invalid), "科技通知仅六位");
        d.EndMonth();
        Check(d.LeveeRepaired && !d.M.FordOpen && d.M.FordWorkers==0 && d.NextTechGift==2,
            "读回后完工释放工人，水道图可领");
        Check(d.M.Demolish(10) && d.M.CropIncome==0 && d.M.Build(10,true) && !d.M.IsCashCrop(10) &&
            d.M.Move(-1,0,10) && d.M.Harvest==10, "拆除商田后改回普通田，无残留收益");
        Check(c.M.FordWorkers==1 && c.M.CropIncome==4, "新旧对象分离");
    }

    static void Keep(SaveStore store)
    {
        var ch=new Chapter();
        ch.M.Reward(0,48,18);
        ch.M.Arrive(1);
        Check(ch.M.Research(Tech.Timber) && ch.M.Research(Tech.Stone), "keep research");
        store.Write(3,ch,"旧堡");
        var copy=store.Read(3).Chapter;
        Check(copy.M.Level(0)==1 && copy.M.Count(2)==1 && !copy.M.Build(0) &&
            copy.AddExternalLand(9) && copy.ClaimReward(1) && copy.M.Build(0), "research alone cannot bypass rank");
        store.Write(3,copy,"石堡");
        var second=store.Read(3).Chapter;
        Check(State(second)==State(copy) && second.M.Waiting(2)==1 && second.M.Build(5) &&
            second.M.Move(-1,2,1) && !second.M.Build(0) && second.AddExternalLand(11) && second.ClaimReward(1) && second.M.Build(0), "grade II save, house one and upgrade to III");
        store.Write(3,second,"主城");
        var third=store.Read(3).Chapter;
        Check(FileVersion(store,3)==Chapter.SaveVersion && State(third)==State(second) && !third.M.Build(0) &&
            third.M.Level(0)==3 && third.M.Count(2)==3 && third.M.Waiting(2)==1 &&
            third.M.SiteWorkers(1,2)==1 && third.M.Gold==0, "grade III round trip, no duplicate grants");
        var bad=second.Capture();
        bad.Titles = copy.Capture().Titles;
        Reject(()=>Chapter.Restore(bad),"keep missing rank");
        bad=second.Capture();
        bad.Manor.Levels[0]=4;
        Reject(()=>Chapter.Restore(bad),"invalid keep level");
        bad=second.Capture();
        bad.Manor.People[bad.Manor.People.Length-1].Class=1;
        Reject(()=>Chapter.Restore(bad),"missing keep noble");
    }

    static void Aides(SaveStore store)
    {
        var ch=new Chapter();
        var m=ch.M;
        m.Reward(100,100,100);
        m.Arrive(3);
        Check(m.Research(Tech.Market) && m.Build(3) && m.BuildAideWing(3) && m.BuildAideWing(3)
            && m.BuildAideWing(1) && m.Move(-1,0,1) && m.Move(-1,0,3,true) && m.Move(-1,1,3),"staff aide wings");
        store.Write(3,ch,"助手");
        var copy=store.Read(3).Chapter;
        Check(State(ch)==State(copy) && copy.M.Aides(1)==1 && copy.M.ScienceDelta==0 &&
            copy.M.TradeIncome==13 && copy.M.AideLevel(3)==2,"active and waiting aide round trip");
        Check(ch.EndMonth()==copy.EndMonth() && State(ch)==State(copy),"no duplicated effects");
        var bad=ch.Capture();
        bad.Manor.AideLevels=null;
        Reject(()=>Chapter.Restore(bad),"missing wing array");
        bad=ch.Capture();
        bad.Manor.AideLevels[0]=2;
        Reject(()=>Chapter.Restore(bad),"tier above host");
        bad=ch.Capture();
        bad.Manor.AideLevels[2]=1;
        Reject(()=>Chapter.Restore(bad),"assistant overflow");
        bad=ch.Capture();
        bad.Manor.AideLevels[0]=0;
        Reject(()=>Chapter.Restore(bad),"no wing with assigned assistant");
        bad=ch.Capture();
        bad.Manor.BuildCount--;
        Reject(()=>Chapter.Restore(bad),"missing construction");
        string dir=Environment.GetEnvironmentVariable("FIEF_V4_REVIEW");
        if (string.IsNullOrEmpty(dir)) return;
        var old=new SaveStore(dir).Read(3).Chapter;
        m=old.M;
        Check(m.Slots(Manor.AideJob)==0 && m.Idle==1 && m.TradeIncome==7 && m.Recruits==3 && m.ScienceDelta==4 &&
            m.Level(1)==2 && m.Level(2)==2 && m.Level(3)==2 && m.Science==42 && m.Gold==86,"v4 unchanged");
        Check(m.BuildAideWing(1) && m.Move(-1,0,1) && m.ScienceDelta==6 && m.Gold==80,"build on old save");
        store.Write(3,old,"旧档新建");
        Check(State(old)==State(store.Read(3).Chapter),"v4 to current");
    }

    [Serializable]
    sealed class Header { public int version = 0; }

    static int FileVersion(SaveStore store, int slot) =>
        JsonUtility.FromJson<Header>(File.ReadAllText(store.PathFor(slot))).version;

    static void Wounds(SaveStore store)
    {
        var data = new Chapter(7).Capture(); // 五人强攻东岸落败，留下 1 伤、4 亡。
        data.Manor.Troops = 5;
        var ch = Chapter.Restore(data);
        Check(ch.Attack() && ch.StartBattle(Order.Attack,0), "wound fixture");
        ch.AdvanceBattle(30);
        store.Write(2,ch,"战后");
        var copy = store.Read(2).Chapter;
        Check(FileVersion(store,2)==Chapter.SaveVersion && copy.M.Troops==0 && copy.M.Wounded==1 && copy.M.Roster==1
            && State(copy)==State(ch), "current save stores ready, wounded and permanent loss");
        Check(copy.Attack() && copy.Fight.Army==0 && copy.Fight.Result==Outcome.Empty && copy.Fight.Enemy==6,
            "load does not heal or weaken enemy");
        copy.CancelDeployment();
        Check(copy.EndMonth()==ch.EndMonth() && copy.M.Troops==2 && copy.M.Wounded==0
            && State(copy)==State(ch), "same one-time recovery after load");
        store.Write(0,copy,"归队");
        var after = store.Read(0).Chapter;
        after.EndMonth();
        Check(after.M.Troops==3 && after.M.Wounded==0, "checkpoint after recovery cannot return wounds again");
        data.Manor.Wounded = -1;
        Reject(()=>Chapter.Restore(data), "negative wounded");
        data.Manor.Wounded = int.MaxValue;
        Reject(()=>Chapter.Restore(data), "invalid roster size");

        // 旧版 Windows 自动走查的六月手动档，含原校验值。写到本检查的临时槽，避免依赖本机旧档。
        File.WriteAllText(store.PathFor(2), JuneV5);
        Check(FileVersion(store,2)==5, "original v5 fixture header");
        var old = store.Read(2).Chapter;
        Check(old.M.Month==6 && old.M.Reclaimed && old.M.Troops==6 && old.M.Wounded==0
            && old.M.Roster==6 && old.M.Gold==10 && old.M.Food==20, "v5 June, no invented wounds");
        store.Write(2,old,"旧战报");
        Check(FileVersion(store,2)==Chapter.SaveVersion && State(old)==State(store.Read(2).Chapter), "v5 to current");
        Debug.Log($"[Fief:v5] read June ready={old.M.Troops} wounded={old.M.Wounded} rewritten={FileVersion(store,2)}");
    }

    const string JuneV5 =
        "{\"version\":5,\"sha256\":\"3Ket2L0g/ZvmiJsDlO0CpenJ1g1UPzd/SMY31IOzD80=\"," +
        "\"payload\":\"{\\\"savedUtc\\\":639342435857778701,\\\"name\\\":\\\"河湾庄园\\\",\\\"reportPending\\\":false,\\\"state\\\":{\\\"Seed\\\":17," +
        "\\\"DecisionDraws\\\":0,\\\"CombatDraws\\\":2,\\\"BattleGuideSeen\\\":true,\\\"Turn\\\":3,\\\"EventId\\\":0,\\\"Crisis\\\":0," +
        "\\\"Left\\\":0,\\\"Labor\\\":0,\\\"ShortMonths\\\":0,\\\"News\\\":\\\"东部丘陵已收复，开放 1 处建造点。主线进度 1 / 9。\\\"," +
        "\\\"RiverResult\\\":\\\"用 6 金修复河堤\\\",\\\"WinterResult\\\":\\\"尚未发生\\\",\\\"Manor\\\":{\\\"Year\\\":1,\\\"Month\\\":6,\\\"Food\\\":20," +
        "\\\"Gold\\\":10,\\\"Science\\\":9,\\\"Troops\\\":6,\\\"RecruitRemainderBits\\\":0,\\\"FoodShort\\\":false,\\\"GoldShort\\\":false," +
        "\\\"FoodRecovery\\\":0,\\\"GoldRecovery\\\":0,\\\"Reclaimed\\\":true,\\\"Holdings\\\":4,\\\"BuildCount\\\":2,\\\"Levels\\\":[1,1,1,1,1," +
        "1,1,0,0,1,1,0,0,0,0,0,0,0,0,0,0,0,0],\\\"AideLevels\\\":[0,0,0],\\\"Farms\\\":[false,false,false,false,true,false," +
        "false,false,true,true,true,true,true,true,true,true,true,true,true,true,true,true,true]," +
        "\\\"Technologies\\\":[false,false,false,false,false,false,false,false,false,false,false,false,false,false,false," +
        "false,false],\\\"People\\\":[{\\\"Class\\\":2,\\\"Site\\\":1,\\\"Housed\\\":true},{\\\"Class\\\":1,\\\"Site\\\":3,\\\"Housed\\\":true}," +
        "{\\\"Class\\\":1,\\\"Site\\\":2,\\\"Housed\\\":true},{\\\"Class\\\":0,\\\"Site\\\":9,\\\"Housed\\\":true},{\\\"Class\\\":0,\\\"Site\\\":4," +
        "\\\"Housed\\\":true}],\\\"Message\\\":\\\"东岸田建成，支付 6 金\\\"}}}\"}";

    static void Research(SaveStore store)
    {
        var ch = new Chapter();
        var m = ch.M;
        m.Reward(0,200,500);
        // 存档顺序不等于研究顺序：商路护卫等待另一棵树上的斥候训练。
        while (m.AvailableResearch>0)
            for (int id=0; id<Tech.Count; id++)
                if (m.CanResearch(id)) Check(m.Research(id,true), "reachable: "+Tech.At(id).Name);
        Check(m.Build(3) && m.Build(3) && !m.NeedsResearch && m.AvailableResearch==0, "full tree and market");
        store.Write(2,ch,"研习");
        var loaded=store.Read(2).Chapter;
        Check(State(loaded)==State(ch) && loaded.M.Researched(Tech.Fortify) && loaded.M.Researched(Tech.Rotation)
            && loaded.M.IsExcluded(Tech.Medicine) && loaded.M.IsExcluded(Tech.Recovery),
            "learned nodes and exclusive choices survive file round trip");
        var broken=ch.Capture();
        broken.Manor.Technologies[Tech.Medicine]=true;
        Reject(()=>Chapter.Restore(broken),"exclusive defense and medicine");
        broken=ch.Capture();
        broken.Manor.Technologies[Tech.Reform]=true;
        Reject(()=>Chapter.Restore(broken),"preview node with all prerequisites");
        broken=ch.Capture();
        broken.Manor.Technologies[Tech.Scouts]=false;
        Reject(()=>Chapter.Restore(broken),"missing cross-tree prerequisite");
        broken=ch.Capture();
        broken.Manor.Technologies[Tech.Escort]=false;
        Reject(()=>Chapter.Restore(broken),"market without grade three technology");
        broken=ch.Capture();
        broken.Manor.Technologies=new bool[2];
        Reject(()=>Chapter.Restore(broken),"truncated technology array");

        string path=Environment.GetEnvironmentVariable("FIEF_V3_REVIEW");
        if (string.IsNullOrEmpty(path)) return;
        var old=new SaveStore(path);
        var june=old.Read(1).Chapter.M;
        Check(june.LandCount==1 && june.Reclaimed && june.SiteWorkers(10)==0 && june.Science==9 && june.Troops==6, "v3 June map");
        var fixture=old.Read(3).Chapter;
        m=fixture.M;
        Check(m.Researched(Tech.Fields) && m.Researched(Tech.Timber) && !m.Researched(Tech.Market)
            && m.Level(4)==2 && m.Level(5)==2 && m.SiteWorkers(4,1)==2 && m.Science==6,"v3 old technology indices and workers");
        Check(m.Research(Tech.Scouts) && m.Science==0,"legacy spends remaining balance");
        store.Write(2,fixture,"接续");
        Check(State(store.Read(2).Chapter)==State(fixture),"v3 to current");
    }

    static void EventResearch(SaveStore store)
    {
        var ch = new Chapter();
        ch.M.Reward(500,500,100);
        Check(ch.M.Move(-1,0,4), "field staffed");
        ch.EndMonth();
        ch.EndMonth();
        Check(ch.Pay(0) && ch.ClaimEventTech(2), "map before field research");
        store.Write(2,ch,"水道图");
        var loaded = store.Read(2).Chapter;
        Check(State(loaded)==State(ch) && loaded.M.HasEventTech(2) && loaded.M.Researched(Tech.Irrigation)
            && !loaded.M.Researched(Tech.Fields) && !loaded.M.CanBuild(4) && loaded.CanClaimEventTech(1),
            "map survives load without granting earlier tech or construction");
        var bad = ch.Capture();
        bad.Manor.EventTechMask=0;
        Reject(()=>Chapter.Restore(bad),"irrigation missing both prerequisite and map");
        bad=ch.Capture();
        bad.LeveeRepaired=false;
        Reject(()=>Chapter.Restore(bad),"map without repairs");
        bad=ch.Capture();
        bad.Manor.Technologies[Tech.Irrigation]=false;
        Reject(()=>Chapter.Restore(bad),"map without target");
        bad=ch.Capture();
        bad.Manor.Levels[4]=3;
        bad.Manor.BuildCount+=2;
        Reject(()=>Chapter.Restore(bad),"map cannot replace grade II construction");
        foreach (int id in new[] {3,4,5,6,7})
        {
            bad=ch.Capture();
            bad.Manor.EventTechMask |= 1<<(id-1);
            Reject(()=>Chapter.Restore(bad),"unavailable or premature event S"+id);
        }

        Check(loaded.ClaimEventTech(1) && loaded.M.Build(4) && loaded.M.Build(4) &&
            loaded.AddExternalLand(9) && loaded.ClaimReward(1) && loaded.M.Build(0) && loaded.ClaimEventTech(5), "field and keep upgrades");
        while (loaded.Turn<7) loaded.EndMonth();
        Check(loaded.ClaimEventTech(4), "first snow");
        store.Write(2,loaded,"雪窖");
        ch=store.Read(2).Chapter;
        Check(State(ch)==State(loaded) && ch.M.EventTechMask==0b011011 && ch.AvailableEvents==0,
            "four awards round trip without replay");
        bad=ch.Capture();
        bad.SpringHarvested=false;
        Reject(()=>Chapter.Restore(bad),"agronomist without harvest");
        bad=ch.Capture();
        bad.Manor.Technologies[Tech.Fields]=false;
        bad.Manor.Levels[4]=1;
        Reject(()=>Chapter.Restore(bad),"agronomist without target");
        ch.EndMonth();
        Check(!Chapter.Restore(ch.Capture()).M.WinterPassed && ch.Pay(0) &&
            Chapter.Restore(ch.Capture()).M.WinterPassed, "winter availability follows relief, not just month");
    }

    static void UpgradeV7(SaveStore store)
    {
        string dir=Environment.GetEnvironmentVariable("FIEF_V7_REVIEW");
        if (string.IsNullOrEmpty(dir)) return;
        var old=new SaveStore(dir);
        var chapter=old.Read(1).Chapter;
        Check(FileVersion(old,1)==7 && chapter.M.Unified && chapter.Rank==1 && chapter.RewardAt(1)==0 &&
            !chapter.RetainerAvailable && chapter.M.Count(2)==2 && chapter.M.EventTechMask==0,
            "v7 keeps land, rank, chosen reward and retainer");
        store.Write(2,chapter,"晋爵接续");
        var copy=store.Read(2).Chapter;
        Check(FileVersion(store,2)==Chapter.SaveVersion && State(chapter)==State(copy) &&
            !copy.ClaimReward(0) && !copy.AcceptRetainer(), "v7 to current without duplicate rewards");
        Debug.Log($"[Fief:v7] title migration to v{Chapter.SaveVersion} rank={copy.Rank} prestige={copy.Prestige}");
    }

    static void UpgradeV6(SaveStore store)
    {
        string dir=Environment.GetEnvironmentVariable("FIEF_V6_REVIEW");
        if (string.IsNullOrEmpty(dir)) return;
        var old=new SaveStore(dir);
        Check(FileVersion(old,1)==6 && FileVersion(old,3)==6 && FileVersion(old,0)==6,"v6 review headers");
        var june=old.Read(1).Chapter;
        Check(june.Turn==3 && june.LeveeRepaired && !june.SpringHarvested && june.CanClaimEventTech(2)
            && june.M.EventTechMask==0 && june.M.Troops==2 && june.M.Wounded==3 && june.M.Science==9,
            "v6 restore paid repairs but do not invent harvest or claim");
        var next=old.Read(3).Chapter;
        Check(next.Turn==12 && next.M.WinterPassed && next.M.Level(3)==3 && next.M.AideLevel(3)==2
            && next.M.Researched(Tech.Market) && next.M.Researched(Tech.Scouts) && next.M.Researched(Tech.Escort)
            && !next.M.Researched(Tech.Caravan) && next.M.Science==13,"v6 keeps old tech indices and aides");
        var may=old.Read(0).Chapter;
        Check(may.Crisis==1 && !may.LeveeRepaired && !may.SpringHarvested,"v6 pending repairs");
        foreach (var chapter in new[] {june,next,may,old.Read(1,true).Chapter,old.Read(0,true).Chapter})
        {
            store.Write(2,chapter,"旧档接续");
            Check(FileVersion(store,2)==Chapter.SaveVersion && State(chapter)==State(store.Read(2).Chapter),
                "v6 to current via separate temporary slot");
        }
        Debug.Log($"[Fief:v6] migrated 3 slots and 2 backups to v{Chapter.SaveVersion}");
    }

    static void Continuation(SaveStore store)
    {
        var ch = new Chapter(93); // 拒单后前两场为洪峰、塌方，跨年存读不被守庄截断。
        ch.M.Reward(2000, 2000);
        ch.M.Move(-1, 1, 2);
        while (ch.Turn < 5) ch.EndMonth(); // caravan pending
        store.Write(3, ch, "东岸");
        Check(ch.Attack(), "deploy");
        Reject(() => store.Write(3, ch, "布阵"), "no deployment save");
        Check(ch.StartBattle(Order.Trick, 0), "start combat");
        ch.HoldRetreat(true, 0);
        Reject(() => store.Write(3, ch, "未结算"), "no mid-fight save");
        ch.AdvanceBattle(1);
        Check(ch.Fight.Result == Outcome.Withdrawn && store.Read(3).Chapter.EventId == 2, "failed write preserved slot");
        store.Write(0, ch, "东岸");
        var restored = store.Read(0).Chapter;
        Check(restored.Fight == null && State(restored) == State(ch), "settled combat without live battle");
        foreach (var run in new[] { ch, restored })
        {
            Check(run.Attack() && run.StartBattle(Order.Trick, 3), "rematch");
            run.SelectOrder(Order.Attack, 6);
            run.AdvanceBattle(50);
            Check(run.Fight.Won && run.M.Build(Manor.EastBank, false), "reclaim and build");
        }
        Check(ch.Fight.Power == restored.Fight.Power && State(ch) == State(restored), "combat random stream");
        while (ch.Turn < 10)
        {
            ch.EndMonth();
            restored.EndMonth();
            Check(State(restored) == State(ch), "continued staffing, delegated trade and winter");
        }
        store.Write(0, ch, "新年");
        var report = store.Read(0);
        Check(report.Chapter.WorldOffer && report.Chapter.FirstNewYear && report.Chapter.M.Reclaimed
              && !report.Chapter.Attack() && State(report.Chapter) == State(ch), "first letter, no repeat reward");
        for (int t=10; t<23; t++)
        {
            if (ch.WorldOffer) Check(ch.ChooseWorld(false), "decline commission");
            ch.EndMonth();
            Check(ch.Turn==t+1, "calendar before long-term save");
        }
        Check(ch.M.Troops > ch.M.TroopCap, "over-cap recruitment");
        store.Write(0, ch, "次年");
        restored = store.Read(0).Chapter;
        for (int i = 0; i < 6; i++)
            Check(ch.EndMonth() == restored.EndMonth() && State(ch) == State(restored), "fractional recruits and fixed population");
        store.Write(0,ch,"三年八月");
        restored=store.Read(0).Chapter;
        Check(restored.Turn==29 && restored.EventId==2 && ch.EndMonth()==restored.EndMonth()
            && State(ch)==State(restored) && ch.Capture().DecisionDraws==3, "annual caravan and random sequence");
        store.Write(0,ch,"三年九月");
        Check(State(store.Read(0).Chapter)==State(ch), "three delegated caravans survive save");
        var bad=ch.Capture();
        bad.DecisionDraws+=2;
        Reject(()=>Chapter.Restore(bad),"too many delegated choices for calendar");
    }
}
