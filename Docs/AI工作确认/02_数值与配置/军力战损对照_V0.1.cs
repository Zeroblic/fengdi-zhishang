using System;
using System.Globalization;
using System.Reflection;
using Fief;

// "input" rows: give the actual Skirmish.Finish method the displayed powers.
// "play" rows: run every combat beat, the real chapter settlement and two monthly transitions.
// Temporary in-memory snapshots only, no file saves, no seeded random tactics.
static class Probe
{
    static void Require(bool ok,string why) { if(!ok) throw new Exception(why); }
    static Chapter Start(int id,int n)
    {
        var c=new Chapter(17);
        var m=c.M;
        Require(m.Build(9,true) && m.Move(-1,0,4) && m.Move(-1,1,9) &&
            m.Move(-1,1,2) && m.Move(-1,2,3),"staff");
        var d=c.Capture();
        d.Turn=10; d.Manor.Year=2; d.Manor.Month=1;
        d.Manor.Troops=n; d.Manor.Food=d.Manor.Gold=60;
        if(id!=3) {d.Manor.Holdings=District.At(3).Bit;d.Manor.Reclaimed=true;}
        c=Chapter.Restore(d);
        Require(c.Attack(id) && c.StartBattle(Order.Attack,0) && c.Fight.Penalty==0 && c.Fight.TerrainBonus==0,"deploy");
        return c;
    }
    static void Verify(Skirmish f)
    {
        int share=f.Won?3:f.Result==Outcome.Withdrawn?2:1;
        Require(f.Wounded==(f.Losses*share+2)/4 && f.Killed==f.Losses-f.Wounded &&
            f.EnemyWounded==(f.EnemyLosses*(f.Won?1:3)+2)/4 && f.EnemyKilled==f.EnemyLosses-f.EnemyWounded,"split");
    }
    static string Row(string kind,string label,Skirmish f)
    {
        Verify(f);
        return string.Join(",",kind,label,f.Result,f.Army,f.StartPower,f.Power.ToString("R"),f.Losses,f.Wounded,f.Killed,
            f.Army-f.Losses,f.Enemy,f.EnemyStartPower,f.EnemyPower.ToString("R"),f.EnemyLosses,f.EnemyWounded,f.EnemyKilled,f.Enemy-f.EnemyLosses);
    }
    static void Input(string label,int id,int n,double end,Outcome result,int oldLoss,int newLoss)
    {
        var f=Start(id,n).Fight;
        double other=result==Outcome.Victory?0:f.EnemyStartPower/2;
        typeof(Skirmish).GetProperty("Power").GetSetMethod(true).Invoke(f,new object[]{end});
        typeof(Skirmish).GetProperty("EnemyPower").GetSetMethod(true).Invoke(f,new object[]{other});
        typeof(Skirmish).GetMethod("Finish",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,new object[]{result});
        Console.WriteLine(Row("input",label,f)+",,,,,,,,");
#if PREVIOUS
        Require(f.Losses==oldLoss,label+" old");
#else
        Require(f.Losses==newLoss && (other!=0 || f.EnemyLosses==f.Enemy),label+" direct");
#endif
    }
    static void Play(string label,int id,int n,bool withdraw=false,bool freeze=false)
    {
        var c=Start(id,n); var f=c.Fight;
        while(!f.Finished)
        {
            if(withdraw && f.Tick==6)c.HoldRetreat(true,3);
            c.AdvanceBattle(f.NextTime);
            Require(f.Tick<1000,"timeout");
        }
        Require(c.M.Troops==n-f.Losses && c.M.Wounded==f.Wounded && c.M.Roster==n-f.Killed,"settle");
        if(label=="south9" || label=="lake21") Require(f.Result==Outcome.Defeat,label);
        if(label=="lake28") Require(f.Won,label);
        if(withdraw)Require(f.Result==Outcome.Withdrawn && f.Tick==8,"retreat");
#if !PREVIOUS
        if(f.Result==Outcome.Defeat) Require(c.M.Troops==0,"empty");
#endif
        // Recreate only shortage state after combat to isolate the recruiting gate.
        var s=c.Capture();
        if(freeze) { s.Manor.GoldShort=true; s.Manor.GoldRecovery=0; s.Manor.Gold=0; }
        c=Chapter.Restore(s);
        var m=c.M;
        int due=m.Upkeep, recruit=m.Recruits, gold=c.ProjectedGold;
        if(freeze) Require(recruit==0,"pause");
        c.EndMonth();
        int first=m.Troops, next=m.Recruits;
        Require(first==n-f.Killed+recruit && m.Wounded==0 && m.Gold==gold,"month1");
        c.EndMonth();
        Require(m.Troops==first+next && m.Wounded==0,"month2");
        Console.WriteLine(Row("play",label,f)+","+string.Join(",",f.Tick*Skirmish.Step,n-f.Killed,due,recruit,first,next,m.Troops,freeze));
    }
    static void Main()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Console.Error.WriteLine(typeof(Chapter).Assembly.Location);
        Console.WriteLine("mode,case,outcome,start,initialPower,endPower,loss,wounded,killed,available,enemy,enemyInitial,enemyEnd,enemyLoss,enemyWounded,enemyKilled,enemyReady,seconds,roster,upkeep,recruits1,month1,recruits2,month2,shortage");
        Input("west12",1,12,91.85,Outcome.Victory,2,6);
        Input("east7",3,7,42.35,Outcome.Victory,1,4);
        Input("roundHalf",1,12,97.5,Outcome.Withdrawn,2,6);
        Input("belowHalf",1,12,97.51,Outcome.Withdrawn,2,5);
        Play("west12",1,12);
        Play("east7",3,7);
        Play("south9",2,9);
        Play("lake21",9,21);
        Play("lake28",9,28);
        Play("lakeRetreat",9,28,true);
        Play("lakeShort",9,28,false,true);
    }
}
