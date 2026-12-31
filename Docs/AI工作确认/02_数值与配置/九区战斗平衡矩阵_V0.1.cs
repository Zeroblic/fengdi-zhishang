using System;
using System.Globalization;
using System.IO;
using Fief;

// 只用 Chapter 的公开接口推进真实战斗。独立测试快照不读写玩家存档。
// 参数：输出目录、随机策略种子数（默认128）。各组从同一段种子开始。
static class BattleMatrix
{
    enum Policy { Attack, Guard, Raid, Block, Early, Before, After, Both, Adapt }
    static readonly int[] enemies = { 0, 8, 10, 6, 24, 13, 18, 21, 15, 28 };
    static readonly int[] percent = { 75, 90, 100, 125, 150, 200 };
    static readonly string[] tech = { "none", "shield", "offense", "full" };

    static Order Choose(Policy key, Skirmish f)
    {
        if (key == Policy.Attack) return Order.Attack;
        if (key == Policy.Guard) return Order.Guard;
        if (key == Policy.Raid) return Order.Trick;
        if (f.VolleyIn == 1) return Order.Guard;

        // Adapt 只看公开事件：遇突袭提前防守，遇盾、伏兵则奇袭，破绽时奇袭两拍。
        if (key == Policy.Adapt)
        {
            if (f.Situation == BattleEvent.Breakthrough) return Order.Guard;
            if (f.Situation == BattleEvent.Ambush || f.Situation == BattleEvent.Bulwark ||
                (f.Opening && f.ResponseBeatsLeft > 2)) return Order.Trick;
        }
        if (f.VolleyIn <= 4)
        {
            if (key == Policy.Early) return Order.Guard;
            if (key == Policy.Before || key == Policy.Both) return Order.Trick;
        }
        if (f.Opening && (key == Policy.After || key == Policy.Both)) return Order.Trick;
        return Order.Attack;
    }

    static Skirmish Run(int id, int troops, int tier, Policy key, int seed)
    {
        var data = new Chapter(seed).Capture();
        var m = data.Manor;
        m.Troops = troops;
        if (id > 3)
        {
            int via = id <= 5 ? 1 : id <= 7 ? 2 : 3;
            m.Holdings = District.At(via).Bit;
            m.Reclaimed = via == District.East;
        }
        if (tier >= 1) m.Technologies[Tech.Shields] = true;
        if (tier >= 2) m.Technologies[Tech.Assault] = true;
        if (tier >= 3)
        {
            m.Technologies[Tech.Fields] = true;
            for (int i=Tech.Camp; i<Tech.Count; i++) m.Technologies[i] = true;
        }
        var ch = Chapter.Restore(data);
        if (!ch.Attack(id) || !ch.StartBattle(Choose(key,ch.Fight),0)) throw new Exception("Deploy");
        var f = ch.Fight;
        if (f.Enemy != enemies[id] || f.Army != troops || f.Penalty != 0) throw new Exception("Setup");
        while (!f.Finished)
        {
            var at = f.NextTime;
            ch.SelectOrder(Choose(key,f), at - Skirmish.Step);
            ch.AdvanceBattle(at);
            if (f.Tick > 2000) throw new Exception("Timeout");
        }
        if (ch.M.Troops != troops-f.Losses || ch.M.Owns(id)!=f.Won) throw new Exception("Settlement");
        return f;
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string dir = args[0];
        int reps = args.Length > 1 ? int.Parse(args[1]) : 128;
        if (reps < 1) throw new ArgumentException("seeds");
        Console.WriteLine(typeof(Chapter).Assembly.Location);
        int battles=0, groups=0;
        using (var summary = new StreamWriter(Path.Combine(dir, "summary.csv")))
        using (var raw = new StreamWriter(Path.Combine(dir, "raw.csv")))
        {
            summary.WriteLine("id,pct,army,enemy,tech,policy,n,wins,winPct,seconds,loss,winSeconds,winLoss,p90Loss");
            raw.WriteLine("id,pct,army,enemy,tech,policy,seed,win,ticks,loss,rolls");
            var choices = (Policy[])Enum.GetValues(typeof(Policy));
            for (int id=1; id<=9; id++)
            foreach (int pct in percent)
            for (int tier=0; tier<tech.Length; tier++)
            foreach (Policy key in choices)
            {
                int army = (enemies[id]*pct+50)/100;
                // 低兵力下 90% 会四舍五入；结果保留实际参战人数。
                int n = (key==Policy.Raid || key>=Policy.Before) ? reps : 1;
                int wins=0, ticks=0, losses=0, winTicks=0, winLoss=0;
                int[] spread = new int[n];
                string input = string.Join(",", id,pct,army,enemies[id],tech[tier],key);
                for (int seed=1; seed<=n; seed++)
                {
                    var f=Run(id,army,tier,key,seed);
                    if (n==1 && reps>1 && f.TrickRolls!=0) throw new Exception("unpaired random run");
                    raw.WriteLine("{0},{1},{2},{3},{4},{5}",input,seed,f.Won ? 1 : 0,f.Tick,f.Losses,f.TrickRolls);
                    if (f.Won) { wins++; winTicks+=f.Tick; winLoss+=f.Losses; }
                    ticks+=f.Tick; losses+=f.Losses; spread[seed-1]=f.Losses;
                }
                Array.Sort(spread);
                summary.WriteLine("{0},{1},{2},{3:F2},{4:F3},{5:F3},{6},{7},{8}",input,n,wins,
                    100.0*wins/n,Skirmish.Step*ticks/n,(double)losses/n,
                    wins==0?"":(Skirmish.Step*winTicks/wins).ToString("F3"),
                    wins==0?"":((double)winLoss/wins).ToString("F3"),spread[(9*n-1)/10]);
                battles+=n; groups++;
            }
        }
        Console.WriteLine("groups={0} battles={1} seeds=1..{2}", groups, battles, reps);
    }
}
