using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Fief;
using UnityEngine;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class TitleChecks
{
    static int count;
    static void Check(bool pass, string rule)
    {
        count++;
        if (!pass) throw new InvalidOperationException($"[Fief] Title #{count}: {rule}");
    }

    [UnityEditor.MenuItem("Tools/Fief/Check promotions and gifts")]
    public static void Run()
    {
        count = 0;
        string folder = Path.Combine(Path.GetTempPath(), "FiefTitles-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var store = new SaveStore(folder);
            Thresholds();
            Shortages();
            Gifts(store);
            Legacy(store);
            InvalidStates();
            Debug.Log($"[Fief] PASS: {count} title checks (4 ranks, 12 gifts, v1-6 migration, v{Chapter.SaveVersion} round trips).");
        }
        finally
        {
            foreach (var file in Directory.GetFiles(folder)) File.Delete(file);
            Directory.Delete(folder);
        }
    }

    static Chapter RoundTrip(SaveStore store, Chapter chapter)
    {
        string before = JsonUtility.ToJson(chapter.Capture());
        store.Write(1, chapter, "封赏测试");
        var copy = store.Read(1).Chapter;
        Check(JsonUtility.ToJson(copy.Capture()) == before, "store preserves the entire state without replay");
        return copy;
    }

    static void Thresholds()
    {
        var ch = new Chapter();
        ch.M.Reward(1000, 1000);
        Check(ch.RealmSize == 1 && ch.Prestige == 0 && ch.Rank == 0 && ch.PendingRank == 0 &&
            !ch.ClaimReward(0) && !ch.AcceptRetainer(), "baron starts with no award");
        Check(!ch.AddExternalLand(-1) && !ch.AddExternalLand(0) && !ch.SpendPrestige(1), "reject invalid changes");
        Check(ch.AddExternalLand(8) && ch.RealmSize == 9 && ch.ExternalSize == 8 &&
            ch.Prestige == 24 && ch.Rank == 0 && ch.TerritoryGain == 0, "prestige alone cannot promote");
        Check(ch.SpendPrestige(10) && ch.AddExternalLand(1) && ch.Prestige == 17, "one short of viscount");
        int[] size = { 1, 10, 20, 40, 80 }, goal = { 0, 18, 60, 140, 300 };
        for (int r = 1; r <= 4; r++)
        {
            if (r > 1) Check(ch.AddExternalLand(size[r] - size[r-1]), "grow to next size");
            int gain = 1 << (r-1);
            Check(ch.RealmSize == size[r] && ch.Prestige < goal[r] && ch.Rank == r-1, "size alone insufficient");
            // Input deficits 1,12,20,40: reach each exact threshold by monthly income.
            for (int i = 0; i < 6 && ch.Rank < r; i++)
            {
                int before = ch.Prestige;
                if (ch.EventId == 2) ch.Choose(2);
                Check(ch.MonthlyPrestige == gain, "projected gain at old rank");
                ch.EndMonth();
                Check(ch.Prestige == before + gain, "promotion does not double-count monthly income");
            }
            Check(ch.Rank == r && ch.Prestige == goal[r] && ch.PendingRank == r, "exact dual gate " + r);
            Check(ch.ClaimReward(0) && ch.PendingRank == 0, "one choice per rank");
        }
        Check(ch.SpendPrestige(300) && ch.Prestige == 0 && !ch.SpendPrestige(1), "spend only available balance");
        var restored = Chapter.Restore(ch.Capture());
        Check(restored.Rank == 4 && restored.PendingRank == 0 && !restored.ClaimReward(0), "no demotion or replay");
    }

    static void Shortages()
    {
        foreach (bool grain in new[] { true, false })
        {
            var ch = new Chapter();
            ch.M.Reward(grain ? -200 : 500, grain ? 500 : -200);
            Check(ch.MonthlyPrestige == 0, "preview shortage");
            ch.EndMonth();
            Check(ch.Prestige == 0 && (grain ? ch.M.FoodShort : ch.M.GoldShort), "shortfall stops prestige");
            ch.M.Reward(500, 500);
            ch.EndMonth();
            Check(ch.Prestige == 0 && ch.MonthlyPrestige == 1, "second clean close needed");
            ch.EndMonth();
            Check(ch.Prestige == 1 && !ch.M.FoodShort && !ch.M.GoldShort, "prestige resumes on recovery");
        }
    }

    static void Gifts(SaveStore store)
    {
        int[] coin = { 0, 16, 32, 60, 100 }, army = { 0, 5, 10, 18, 30 };
        int[] nobles = { 0, 0, 0, 1, 2 }, free = { 0, 1, 2, 2, 4 };
        for (int pick = 0; pick < 3; pick++)
        {
            var state = new Chapter().Capture();
            state.Manor.Troops = 58;
            state.Manor.Wounded = 2;
            var c = Chapter.Restore(state);
            Check(c.AddExternalLand(100) && c.Rank == 4 && c.Prestige == 300, "cross four gates in one grant");
            for (int r = 1; r <= 4; r++)
            {
                c = RoundTrip(store, c);
                var m = c.M;
                Check(c.PendingRank == r && c.RewardAt(r) == -1 && !c.ClaimReward(-1) &&
                    !c.ClaimReward(3), "unclaimed gifts resolve in order");
                int turn = c.Turn;
                c.EndMonth();
                Check(c.Turn == turn && !c.Attack() && !c.AcceptRetainer() && !c.SpendPrestige(1) &&
                    !c.AddExternalLand(1), "cannot bank an award through another action");
                int gold = m.Gold, troops = m.Troops, knights = m.Count(2), citizens = m.Count(1);
                int housing = m.HousingNeeded, food = m.Rations, price = m.SerfPrice;
                Check(c.ClaimReward(r, pick) && c.RewardAt(r) == pick && !c.ClaimReward(r, pick),
                    $"claim {r}/{pick} once; stale input cannot claim the next rank");
                Check(m.Gold == gold + (pick == 0 ? coin[r] : 0) && m.Troops == troops + (pick == 1 ? army[r] : 0)
                    && m.Wounded == 2 && m.TroopCap == 60, "coins or ready troops; no healing or capacity");
                if (pick == 1 && r == 1) Check(m.Roster == 65 && m.Upkeep == 7, "over-cap payroll");
                int n = pick == 2 ? nobles[r] : 0, f = pick == 2 ? free[r] : 0;
                Check(m.Count(2) == knights+n && m.Count(1) == citizens+f && m.HousingNeeded == housing+5*n+2*f &&
                    m.Rations == food+2*(n+f) && m.SerfPrice == price+3*(n+f) && m.Housed == m.Idle,
                    "arrival affects housing, food, purchase quotes, but never auto-staffs");
            }
            c = RoundTrip(store, c);
            Check(c.PendingRank == 0 && !c.ClaimReward(pick) && c.RetainerAvailable, "no fifth grant; old knight independent");
            int before = c.M.Count(2);
            Check(c.AcceptRetainer() && c.M.Count(2) == before+1 && c.M.Waiting(2) > 0, "retainer joins queue");
            c = RoundTrip(store, c);
            Check(!c.RetainerAvailable && !c.AcceptRetainer() && !c.ClaimReward(1) && c.M.Count(2) == before+1,
                "no duplication after reload");
        }
    }

    [Serializable]
    sealed class Envelope { public int version; public string payload, sha256; }

    // Synthetic pre-title headers and layouts, not copies of user slots.
    static void Legacy(SaveStore store)
    {
        for (int version = 1; version <= 6; version++)
        {
            var m = new Chapter().Capture().Manor;
            m.Month = 9;
            m.Reclaimed = true;
            if (version < 3)
            {
                Array.Resize(ref m.Farms, Manor.EastBank+1);
                Array.Resize(ref m.Levels, Manor.EastBank+1);
            }
            else m.Holdings = District.All;
            Array.Resize(ref m.Technologies, version < 4 ? 2 : 17);
            if (version < 5) m.AideLevels = null;
            string payload = "{\"name\":\"旧河湾\",\"savedUtc\":639342435857778701,\"state\":{" +
                "\"Turn\":6,\"News\":\"旧闻\",\"RiverResult\":\"平安\",\"WinterResult\":\"未至\",\"Manor\":" +
                JsonUtility.ToJson(m) + "}}";
            using var sha = SHA256.Create();
            var header = new Envelope { version = version, payload = payload,
                sha256 = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) };
            File.WriteAllText(store.PathFor(2), JsonUtility.ToJson(header));
            var c = store.Read(2).Chapter;
            Check(c.Turn == 6 && c.ExternalSize == 0 && c.Prestige == (version < 3 ? 1 : 19) &&
                c.PendingRank == (version < 3 ? 0 : 1) && c.M.Population == 4 && c.M.Gold == m.Gold,
                "v" + version + " military renown only; no invented months or auto-grants");
            c = RoundTrip(store, c);
            if (version < 3) continue;
            Check(c.ClaimReward(0) && c.M.Gold == m.Gold+16 && c.M.Build(7, false), "fund housing");
            c = RoundTrip(store, c);
            Check(!c.ClaimReward(0) && c.AcceptRetainer() && c.M.Waiting(2) == 0 &&
                c.M.SiteWorkers(-1, 2) == 2, "delayed retainer housed but not assigned");
        }
    }

    static void InvalidStates()
    {
        void Reject(Action<ChapterState> damage)
        {
            var state = new Chapter().Capture();
            damage(state);
            try { Chapter.Restore(state); }
            catch (InvalidDataException) { Check(true, "invalid title rejected"); return; }
            Check(false, "accepted malformed title state");
        }
        Reject(s => s.Titles = null);
        Reject(s => s.Titles.ExternalSize = -1);
        Reject(s => s.Titles.Rank = 1);
        Reject(s => s.Titles.Choices[0] = 2);
        Reject(s => s.Titles.RetainerTaken = true);
        Reject(s => s.Titles.Choices = new int[3]);
    }
}
