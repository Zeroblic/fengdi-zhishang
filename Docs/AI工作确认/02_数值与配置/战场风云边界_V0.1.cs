using System;
using System.Collections.Generic;
using System.Reflection;
using Fief;

// Independent event weights and stream-position checks; no live saves or UI.
static class Boundary
{
    static int checks=0;
    static void Test(bool ok,string issue){++checks;if(!ok)throw new Exception(issue);}
    static readonly BattleEvent[] pool={
        BattleEvent.Opening,BattleEvent.Brace,BattleEvent.EnemyLeaderLost,BattleEvent.OurLeaderLost,
        BattleEvent.Reserves,BattleEvent.EnemyReserves,BattleEvent.Feint,BattleEvent.Fog,BattleEvent.Flank};
    static readonly int[][] weights={
        new[]{24,0,7,3,16,10,12,12,16},
        new[]{0,24,3,7,10,16,16,12,12}};
    static Chapter Ready(int seed)
    {
        var state=new Chapter(seed).Capture();
        state.Manor.Troops=28;
        state.Manor.Reclaimed=true;
        state.Manor.Holdings=District.At(3).Bit;
        var ch=Chapter.Restore(state);
        Test(ch.Attack(9) && ch.StartBattle(Order.Guard,0),"initial battle");
        return ch;
    }
    static readonly FieldInfo field=typeof(Skirmish).GetField("rolls",BindingFlags.NonPublic|BindingFlags.Instance);
    static readonly PropertyInfo prop=field.FieldType.GetProperty("Draws",BindingFlags.NonPublic|BindingFlags.Instance);
    static int Draws(Skirmish f){return (int)prop.GetValue(field.GetValue(f),null);}
    static void Boundaries()
    {
        foreach(double leave in new[]{2.99,3,3.01})
        {
            var c=Ready(9);
            c.HoldRetreat(true,leave);
            c.AdvanceBattle(90);
            var s=c.Capture();
            Test(c.Fight.Result==Outcome.Withdrawn && s.CombatDraws==(leave>3?1:0),"withdraw draw");
            Console.WriteLine("withdraw hold={0} ticks={1} draws={2}",leave,c.Fight.Tick,s.CombatDraws);
        }
        foreach(string side in new[]{"Power","EnemyPower"})
        {
            // Isolate a final blow delivered exactly on the volley.
            var c=Ready(1);c.AdvanceBattle(3.5);
            typeof(Skirmish).GetProperty(side).GetSetMethod(true).Invoke(c.Fight,new object[]{.01});
            c.AdvanceBattle(8);
            Test(c.Fight.Tick==8 && c.Fight.Won==(side=="EnemyPower") && c.Capture().CombatDraws==0,"terminal volley");
            Console.WriteLine("terminal volley: {0} no unused draw",c.Fight.Result);
        }
    }
    static void Main()
    {
        Console.WriteLine("loaded "+typeof(Skirmish).Assembly.Location);
        Boundaries();
        int window=0;
        for(int seed=1;seed<=512;seed++)
        {
            var random=new Random(seed^771);
            var c=Ready(seed);
            var f=c.Fight;
            var dead=new HashSet<BattleEvent>();
            BattleEvent? last=null;
            int initialDraw=0;
            while(!f.Finished)
            {
                int phase=f.Tick%16;
                bool block=(seed+f.Tick/16)%2==0;
                Order order=phase==7 && !block?Order.Attack:Order.Guard;
                int n=Draws(f);
                c.SelectOrder(order,f.NextTime-.1);c.AdvanceBattle(f.NextTime);
                int draw=Draws(f);
                if(phase==7 && !f.Finished)
                {
                    Test(draw==n+1 && f.Cause==(block?BattleCause.Blocked:BattleCause.Hit),"one draw per live volley");
                    while(initialDraw<n){random.Next(100);initialDraw++;}
                    var entries=new List<BattleEvent>(100);
                    for(int j=0;j<pool.Length;j++)
                        if(last!=pool[j] && !dead.Contains(pool[j]))
                            for(int k=0;k<weights[block?0:1][j];k++)entries.Add(pool[j]);
                    var expected=entries[random.Next(entries.Count)];initialDraw++;
                    Test(f.Situation==expected,"eligible weights and seed");
                    if(expected==BattleEvent.EnemyLeaderLost || expected==BattleEvent.OurLeaderLost)
                        Test(dead.Add(expected),"leader twice");
                    last=expected;window++;
                }
                else if(phase!=15)Test(draw==n,"unexpected draw");
            }
            var lazy=Ready(seed);lazy.AdvanceBattle(800);
            var direct=Ready(seed);
            while(!direct.Fight.Finished)direct.AdvanceBattle(direct.Fight.NextTime);
            var a=lazy.Fight;var b=direct.Fight;
            Test(a.Tick==b.Tick && a.Power==b.Power && a.EnemyPower==b.EnemyPower && Draws(a)==Draws(b),"catch-up differs");
            for(int k=0;k<a.Tick;k++)Test(a.History[k].Event==b.History[k].Event,"event history differs");
        }
        Console.WriteLine("PASS checks={0} mixedWindows={1}, matched guard catch-ups=512",checks,window);
    }
}
