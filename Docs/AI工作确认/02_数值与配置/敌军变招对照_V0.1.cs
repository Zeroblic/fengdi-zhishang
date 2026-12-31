using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using Fief;

// Offline rule probes, never opens a player save. Current and previous assemblies
// run separately. The real Chapter resolves all actions, rolls and settlements.
static class Probe
{
    static readonly int[] troop={0,8,10,6,24,13,18,21,15,28};
    static string dir;
    static int checks;
    static void Test(bool ok,string why) { ++checks; if(!ok) throw new Exception(why); }
    static bool Near(double x,double y) {return Math.Abs(x-y)<1e-7;}
    static Chapter Ready(int district,int n,int seed)
    {
        var s=new Chapter(seed).Capture();
        s.Manor.Troops=n;
        if(district>3)
        {
            int via=district<=5?1:district<=7?2:3;
            s.Manor.Holdings=District.At(via).Bit;
            s.Manor.Reclaimed=via==3;
        }
        var c=Chapter.Restore(s);
        Test(c.Attack(district) && c.Fight.Enemy==troop[district],"deployment");
        return c;
    }
    static void Step(Chapter c,Order pick)
    {
        var f=c.Fight;
        int t=f.Tick;
        c.SelectOrder(pick,t*Skirmish.Step);
        c.AdvanceBattle(f.NextTime);
        Test(f.Tick==t+1 && f.Last==pick && t<1000,"beat");
    }
    static int Draws(Skirmish f)
    {
        object rolls=typeof(Skirmish).GetField("rolls",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(f);
        return (int)rolls.GetType().GetProperty("Draws",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(rolls,null);
    }
    static void Equal(bool respond)
    {
        using(var log=new StreamWriter(Path.Combine(dir,respond?"respond.csv":"attack.csv")))
        {
            log.WriteLine("district,seed,result,seconds,lost,killed,adaptedBeats,collapseBeats,rolls");
            for(int id=1;id<=9;id++)
            {
                int wins=0,ticks=0,losses=0,deaths=0,totalChanges=0;
                const int runs=32;
                for(int seed=1;seed<=runs;seed++)
                {
                    var c=Ready(id,troop[id],seed);
                    var f=c.Fight;
                    Test(c.StartBattle(Order.Attack,0),"start");
                    int adapted=0,collapse=0,changes=0;
                    while(!f.Finished)
                    {
                        var pick=Order.Attack;
#if !PREVIOUS
                        if(f.Cause==BattleCause.Adapted)
                        {
                            Test(f.Tick>=16 && f.Tick%16<4,"adapted window");
                            adapted++;
                            if(respond)
                            {
                                if(f.Situation==BattleEvent.Bulwark) pick=Order.Trick;
                                else if(f.Situation==BattleEvent.EnemyCharge) pick=Order.Guard;
                                if(pick!=Order.Attack)changes++;
                            }
                        }
                        if(f.Cause==BattleCause.Outnumbered)collapse++;
#endif
                        Step(c,pick);
                        if(f.Tick%16==8)Test(f.History[f.Tick-1].Volley,"missing volley");
                    }
                    Test(c.M.Troops==f.Army-f.Losses && c.M.Wounded==f.Wounded,"losses");
                    ticks+=f.Tick; losses+=f.Losses; deaths+=f.Killed; if(f.Won)wins++;totalChanges+=changes;
                    log.WriteLine(string.Join(",",id,seed,f.Result,f.Tick*Skirmish.Step,f.Losses,f.Killed,adapted,collapse,Draws(f)));
                }
                Console.WriteLine("equal,{0},{1},{2},{3},{4:F2},{5:F2},{6:F2},{7}",respond?"respond":"attack",id,runs,wins,
                    ticks*Skirmish.Step/runs,losses/(double)runs,deaths/(double)runs,totalChanges);
            }
        }
    }
#if !PREVIOUS
    // Test-only power snapshots to separate the ratio and gap thresholds.
    static void Inject(Skirmish f,double ours,double enemy)
    {
        typeof(Skirmish).GetProperty("Power").GetSetMethod(true).Invoke(f,new object[]{ours*15});
        typeof(Skirmish).GetProperty("EnemyPower").GetSetMethod(true).Invoke(f,new object[]{enemy*15});
    }
    static void Odds(StreamWriter log,int n,double ours,double enemy,int expected,bool snapshot)
    {
        const int N=512;
        int hits=0,draws=0;
        for(int seed=1;seed<=N;seed++)
        {
            var c=Ready(3,n,seed);var f=c.Fight;
            if(snapshot)Inject(f,ours,enemy);
            Test(Draws(f)==0 && c.StartBattle(Order.Attack,0),"before start");
            bool hit=f.Situation==(ours<enemy?BattleEvent.OurCollapse:BattleEvent.EnemyCollapse);
            if(hit)hits++;
            Test(hit || f.Situation==BattleEvent.Clash,"wrong side");
            Test(hit==(new Random(seed^771).Next(100)<expected),"seed or odds "+ours+"/"+enemy+" #"+seed);
            int count=Draws(f);
            Test(count==(expected==0?0:1),"draw count");
            draws+=count;
            for(int i=0;i<3;i++) c.SelectOrder((Order)i,0);
            Test(count==Draws(f),"click reroll");
        }
        log.WriteLine(string.Join(",",snapshot?"injected":"natural",ours,enemy,expected,N,hits,draws));
    }
    static void Windows(StreamWriter log)
    {
        int seed=1;
        while(new Random(seed^771).Next(100)>=75)seed++;
        foreach(int n in new[]{3,12})
        foreach(Order order in new[]{Order.Attack,Order.Guard,Order.Trick})
        {
            var c=Ready(3,n,seed);var f=c.Fight;
            Test(c.StartBattle(order,0),"collapse start");
            var ev=n==3?BattleEvent.OurCollapse:BattleEvent.EnemyCollapse;
            for(int t=0;t<4;t++)
            {
                Test(f.Situation==ev && f.Cause==BattleCause.Outnumbered,"collapse four beats");
                double a=f.Power,b=f.EnemyPower,x=f.ArmyFactor,y=f.EnemyFactor;
                Step(c,order);
                if(n==3)
                {
                    Test(Near(b,f.EnemyPower) && f.Power<a && f.TrickRolls==0 && Draws(f)==1,"weak side suppressed");
                    if(order!=Order.Trick) Test(Near(a-f.Power,(order==Order.Guard?2.25:4.5)*y),"pursuit hit");
                }
                else
                {
                    Test(Near(a,f.Power) && f.EnemyPower<b,"enemy suppressed");
                    if(order==Order.Attack)Test(Near(b-f.EnemyPower,4.5*x),"pursuit hit ours");
                }
            }
            Test(f.Situation==BattleEvent.Standoff,"expires");
            Step(c,Order.Attack);
            Test(f.Power<f.History[3].Ours && f.EnemyPower<f.History[3].Theirs,"resume attacks");
            log.WriteLine(string.Join(",",ev,order,seed,f.History[3].Ours,f.History[3].Theirs,f.TrickRolls,f.History[4].Event));
        }
        var r=Ready(3,3,seed);
        Test(r.StartBattle(Order.Guard,0),"hold start");r.HoldRetreat(true,0);r.AdvanceBattle(1);
        Test(r.Fight.Tick==2 && r.Fight.Result==Outcome.Withdrawn,"hold during collapse");
        for(int sign=0;sign<=1;sign++)
        {
            var c=Ready(3,6,seed);var f=c.Fight;
            Test(c.StartBattle(Order.Attack,0),"late collapse start");
            for(int t=0;t<15;t++)Step(c,Order.Attack);
            Test(f.Intent.HasValue && Draws(f)==0,"preview is free");
            Inject(f,sign==0?6:2,sign==0?2:6);
            Step(c,Order.Attack);
            Test(f.Situation==(sign==0?BattleEvent.EnemyCollapse:BattleEvent.OurCollapse) &&
                f.Cause==BattleCause.Outnumbered && Draws(f)==1 && !f.Intent.HasValue,"collapse overrides intent");
        }
    }
    static void Reactions(StreamWriter log)
    {
        foreach(Order profile in new[]{Order.Attack,Order.Guard,Order.Trick})
        foreach(Order response in new[]{Order.Attack,Order.Guard,Order.Trick})
        {
            var c=Ready(9,28,7);var f=c.Fight;
            Test(c.StartBattle(profile,0),"profile");
            var pred=profile==Order.Attack?BattleEvent.Bulwark:profile==Order.Guard?BattleEvent.Divide:BattleEvent.EnemyCharge;
            for(int i=0;i<16;i++)
            {
                Test(i<12?!f.Intent.HasValue:f.Intent==pred,"intent timing "+i);
                if(i>=4 && i<=6)Test(f.Situation==BattleEvent.Encircle,"lake odd");
                if(i==7)Test(f.Situation==BattleEvent.Volley,"volley");
                c.SelectOrder(Order.Guard,i*.5); c.SelectOrder(Order.Trick,i*.5);
                Step(c,i<12?profile:Order.Attack);
            }
            var a=f.Power;var b=f.EnemyPower;
            var x=f.ArmyFactor;var y=f.EnemyFactor;
            for(int i=0;i<4;i++)
            {
                Test(!f.Intent.HasValue && f.Cause==BattleCause.Adapted && f.Situation==pred,"preview match");
                if(pred==BattleEvent.Bulwark) Test(f.TrickChance==65,"shield chance");
                Step(c,response);
            }
            var first=f.History[16];
            double attack=(b-first.Theirs)/x, hit=(a-first.Ours)/y;
            if(response==Order.Attack)
            {
                Test(Near(attack,profile==Order.Attack?2:profile==Order.Guard?5:3),"attack value");
                Test(Near(hit,profile==Order.Attack?2.5:profile==Order.Guard?3:4.5),"incoming value");
            }
            if(response==Order.Guard && pred==BattleEvent.EnemyCharge)Test(Near(hit,1.5)&&Near(attack,2),"charge counter");
            if(response==Order.Guard && pred==BattleEvent.Divide)Test(Near(hit,2.4),"flank guard");
            Test(Draws(f)==f.TrickRolls,"no other rolls for matched sides");
            log.WriteLine(string.Join(",",profile,pred,response,Math.Round(attack,4),Math.Round(hit,4),b-f.EnemyPower,a-f.Power));
            Test(f.Situation==BattleEvent.Ambush,"lake even");
            for(int i=0;i<4;i++)Step(c,Order.Guard);
            Test(f.History[23].Volley && f.Opening,"second volley");
        }
    }
#endif
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        dir=args[0];
        Console.Error.WriteLine(typeof(Chapter).Assembly.Location);
        Console.WriteLine("kind,choice,district,seeds,wins,avgSeconds,avgLoss,avgKilled,changedBeats");
        Equal(false);
#if !PREVIOUS
        Equal(true);
        using(var log=new StreamWriter(Path.Combine(dir,"probability.csv")))
        {
            log.WriteLine("kind,ourEffective,enemyEffective,expectedPct,seeds,hits,draws");
            foreach(int n in new[]{2,3,4,6,11,12,17,18})
                Odds(log,n,n,6,n==2||n>=18?90:n==3||n>=12?75:0,false);
            foreach(bool reverse in new[]{false,true})
            {
                Odds(log,6,reverse?2:4,reverse?4:2,0,true);
                Odds(log,6,reverse?1.5:4.5,reverse?4.5:1.5,90,true);
                Odds(log,6,reverse?1.49:4.47,reverse?4.47:1.49,0,true);
            }
        }
        using(var log=new StreamWriter(Path.Combine(dir,"window.csv")))
        {
            log.WriteLine("event,order,seed,oursAfter4,enemyAfter4,trickRolls,next");Windows(log);
        }
        using(var log=new StreamWriter(Path.Combine(dir,"reactions.csv")))
        {
            log.WriteLine("profile,intent,response,firstDealtBase,firstTakenBase,dealt4,taken4");Reactions(log);
        }
#endif
        Console.Error.WriteLine("PASS checks="+checks);
    }
}
