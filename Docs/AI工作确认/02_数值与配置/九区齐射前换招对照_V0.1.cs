using System;
using System.Globalization;
using System.IO;
using Fief;

// 离线对照，不读写存档。分别引用两个 Windows 包内的 Assembly-CSharp.dll。
// 每轮第 5～7 拍用指定战术，第 8 拍挡箭，其他拍进攻。不另外实现伤害公式。
static class FieldComparison
{
    static Skirmish Run(int id, int troops, Order choice, int seed)
    {
        var state = new Chapter(seed).Capture();
        state.Manor.Troops = troops;
        if (id > 3)
        {
            int via = id <= 5 ? 1 : id <= 7 ? 2 : 3;
            state.Manor.Holdings = District.At(via).Bit;
            state.Manor.Reclaimed = via == District.East;
        }
        var ch = Chapter.Restore(state);
        if (!ch.Attack(id) || !ch.StartBattle(Order.Attack, 0)) throw new Exception("Deploy");
        var fight = ch.Fight;
        if (fight.Army != fight.Enemy || fight.Penalty != 0 || fight.TerrainBonus != 0)
            throw new Exception("Expected equal armies without modifiers");
        while (!fight.Finished)
        {
            int beat = fight.Tick % 16 + 1;
            var order = beat == 8 ? Order.Guard : beat >= 5 && beat <= 7 ? choice : Order.Attack;
            ch.SelectOrder(order, fight.Tick * Skirmish.Step);
            ch.AdvanceBattle(fight.NextTime);
            if (fight.Tick > 2000) throw new Exception("Timeout");
        }
        if (fight.Tick < 16 || ch.M.Troops != troops - fight.Losses) throw new Exception("Settlement");
        return fight;
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        int[] strength = {0, 8, 10, 6, 24, 13, 18, 21, 15, 28};
        Console.Error.WriteLine(typeof(Chapter).Assembly.Location);
        Console.WriteLine("district,troops,order,samples,wins,meanSeconds,meanLost,meanPowerLeadAt8s");
        using (var raw = new StreamWriter(args[0]))
        {
            raw.WriteLine("district,troops,order,seed,outcome,ticks,lost,ourPowerAt8s,enemyPowerAt8s");
            for (int id = 1; id <= 9; ++id)
            foreach (var choice in new[] { Order.Attack, Order.Guard, Order.Trick })
            {
                int n = choice == Order.Trick ? 256 : 1;
                int wins = 0, ticks = 0, lost = 0;
                double lead = 0;
                for (int seed = 1; seed <= n; ++seed)
                {
                    var f = Run(id, strength[id], choice, seed);
                    var end = f.History[15];
                    raw.WriteLine("{0},{1},{2},{3},{4},{5},{6},{7:R},{8:R}",
                        id, strength[id], choice, seed, f.Result, f.Tick, f.Losses, end.Ours, end.Theirs);
                    wins += f.Won ? 1 : 0;
                    ticks += f.Tick;
                    lost += f.Losses;
                    lead += end.Ours - end.Theirs;
                }
                Console.WriteLine("{0},{1},{2},{3},{4},{5:F2},{6:F2},{7:F2}",
                    id, strength[id], choice, n, wins, ticks * Skirmish.Step / n, (double)lost / n, lead / n);
            }
        }
    }
}
