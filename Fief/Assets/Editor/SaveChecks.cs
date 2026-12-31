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
            Aides(store);
            Wounds(store);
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
        Check(saved.Name == "东岸庄园" && !saved.ReportPending && State(saved.Chapter) == State(ch), "manual slot");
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
        Reject(() => store.Write(2, ch, "提前复盘", true), "invalid checkpoint refused");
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
        var data = new Chapter().Capture();
        data.Manor.Troops = 5;
        var ch = Chapter.Restore(data);
        Check(ch.Attack() && ch.StartBattle(Order.Attack,0), "wound fixture");
        ch.AdvanceBattle(30);
        store.Write(2,ch,"战后");
        var copy = store.Read(2).Chapter;
        Check(FileVersion(store,2)==6 && copy.M.Troops==0 && copy.M.Wounded==1 && copy.M.Roster==1
            && State(copy)==State(ch), "v6 stores ready, wounded and permanent loss");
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
        Check(FileVersion(store,2)==6 && State(old)==State(store.Read(2).Chapter), "v5 to v6");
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
                if (m.CanResearch(id)) Check(m.Research(id), "reachable: "+Tech.At(id).Name);
        Check(m.Build(3) && m.Build(3) && !m.NeedsResearch && m.AvailableResearch==0, "full tree and market");
        store.Write(2,ch,"研习");
        Check(State(store.Read(2).Chapter)==State(ch), "all nodes survive file round trip");
        var broken=ch.Capture();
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

    static void Continuation(SaveStore store)
    {
        var ch = new Chapter(29);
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
        store.Write(0, ch, "岁末", true);
        var report = store.Read(0);
        Check(report.ReportPending && report.Chapter.IsReport && report.Chapter.M.Reclaimed
              && !report.Chapter.Attack() && State(report.Chapter) == State(ch), "yearly report, no repeat reward");
        while (ch.Turn < 23) ch.EndMonth();
        Check(ch.M.Troops > ch.M.TroopCap, "over-cap recruitment");
        store.Write(0, ch, "次年");
        restored = store.Read(0).Chapter;
        for (int i = 0; i < 6; i++)
            Check(ch.EndMonth() == restored.EndMonth() && State(ch) == State(restored), "fractional recruits and fixed population");
    }
}
