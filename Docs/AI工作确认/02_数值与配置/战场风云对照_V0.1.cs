using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using Fief;

// Offline control. No player files. Deploy equal unmodified forces in each region
// and compare legal choices by replaying real Chapter instances at the same seed.
static class Probe
{
    const int Seeds=512;
    static readonly int[] troops={0,8,10,6,24,13,18,21,15,28};
    static int checks;
    static string folder;
    static void Require(bool ok,string problem) {checks++; if(!ok)throw new Exception(problem);}
    static StreamWriter Open(string name,string header)
    {
        var output=new StreamWriter(Path.Combine(folder,name+".csv"));
        output.WriteLine(header);return output;
    }

    static readonly FieldInfo rolls=typeof(Skirmish).GetField("rolls",BindingFlags.Instance|BindingFlags.NonPublic);
    static readonly PropertyInfo draws=rolls.FieldType.GetProperty("Draws",BindingFlags.NonPublic|BindingFlags.Instance);
    static int Draws(Skirmish fight){return (int)draws.GetValue(rolls.GetValue(fight),null);}

    static Chapter Start(int id,int seed,int skip=0)
    {
        var state=new Chapter(seed).Capture();
        state.Manor.Troops=troops[id];state.CombatDraws=skip;
        if(id>3)
        {
            int via=id<=5?1:id<=7?2:3;
            state.Manor.Holdings=District.At(via).Bit;
            state.Manor.Reclaimed=via==3;
        }
        var c=Chapter.Restore(state);
        Require(c.Attack(id) && c.Fight.Army==c.Fight.Enemy && c.Fight.Penalty==0 && c.Fight.TerrainBonus==0,"deploy");
        Require(c.StartBattle(Order.Attack,0),"start");
        return c;
    }
    static void Tick(Chapter c,Order o)
    {
        var f=c.Fight;
        int k=f.Tick;
        c.SelectOrder(o,k*Skirmish.Step);
        c.AdvanceBattle(f.NextTime);
        Require(f.Tick==k+1 && f.Last==o && f.Tick<500 && f.History[k].Volley==(k%16==7),"clock");
    }
    sealed class Metric { public int n,success,rolls; public double dealt,hurt; }
    static void Distribution()
    {
        using(var mix=Open("first","id,block,samples,event,instances,share,firstSeed"))
        using(var effect=Open("effects","id,block,event,order,samples,meanDealt4,meanTaken4,trickRolls,trickHits"))
        using(var raw=Open("firstRaw","id,block,seed,event,power,enemyPower,draws"))
        foreach(int id in new[]{3,9})
        foreach(bool blocked in new[]{true,false})
        {
            var counts=new SortedDictionary<BattleEvent,int>();
            var exemplar=new Dictionary<BattleEvent,int>();
            var effects=new Dictionary<BattleEvent,Metric[]>();
            for(int seed=1;seed<=Seeds;seed++)
            {
                foreach(Order order in new[]{Order.Attack,Order.Guard,Order.Trick})
                {
                    var c=Start(id,seed);var f=c.Fight;
                    c.AdvanceBattle(3.5);
                    Require(f.Tick==7 && Draws(f)==0,"no early draw");
                    c.SelectOrder(Order.Trick,3.75);
                    c.SelectOrder(blocked?Order.Guard:Order.Attack,3.8);
                    Require(Draws(f)==0 && f.VolleyIn==1,"clicks must not draw");
                    c.AdvanceBattle(4);
                    var ev=f.Situation;
                    int rollsAtVolley=Draws(f);
                    Require(f.Cause==(blocked?BattleCause.Blocked:BattleCause.Hit),"actual volley cause");
#if PREVIOUS
                    Require(ev==(blocked?BattleEvent.Opening:BattleEvent.Brace) && rollsAtVolley==0,"old deterministic branch");
#else
                    Require(rollsAtVolley==1,"exactly one draw at volley");
                    Require(ev!=(blocked?BattleEvent.Brace:BattleEvent.Opening),"opposite aftermath");
#endif
                    if(!counts.ContainsKey(ev))
                    {
                        counts.Add(ev,0);exemplar.Add(ev,seed);effects.Add(ev,new[]{new Metric(),new Metric(),new Metric()});
                    }
                    if(order==Order.Attack)
                    {
                        counts[ev]++;
                        raw.WriteLine("{0},{1},{2},{3},{4:R},{5:R},{6}",id,blocked,seed,ev,f.Power,f.EnemyPower,rollsAtVolley);
                    }
                    var m=effects[ev][(int)order];
                    double a=f.Power,b=f.EnemyPower;
                    for(int n=0;n<4;n++)
                    {
                        Require(f.Situation==ev && f.ResponseBeatsLeft==4-n,"fixed duration");
                        c.SelectOrder(Order.Trick,f.NextTime-.4);
                        c.SelectOrder(order,f.NextTime-.3);
                        Require(f.Situation==ev && Draws(f)==rollsAtVolley+f.TrickRolls,"no reroll");
                        c.AdvanceBattle(f.NextTime);
                        Require(f.History[8+n].Event==ev && f.History[8+n].Used==order,"history");
                        if(f.History[8+n].TrickWorked)m.success++;
                    }
                    Require(f.Intent.HasValue && f.Tick==12,"next-round intent");
                    m.n++;m.rolls+=f.TrickRolls;m.hurt+=a-f.Power;m.dealt+=b-f.EnemyPower;
                }
            }
            foreach(var pair in counts)
            {
                var ev=pair.Key;
                mix.WriteLine("{0},{1},{2},{3},{4},{5:F6},{6}",id,blocked,Seeds,ev,pair.Value,pair.Value/(double)Seeds,exemplar[ev]);
                for(int o=0;o<3;o++)
                {
                    var m=effects[ev][o];
                    Require(m.n==pair.Value,"same starts");
                    effect.WriteLine("{0},{1},{2},{3},{4},{5:F4},{6:F4},{7},{8}",id,blocked,ev,(Order)o,m.n,m.dealt/m.n,m.hurt/m.n,m.rolls,m.success);
                }
            }
        }
    }
    enum Policy { AllAttack, BlockThenRaid, Respond }
    static Order Respond(BattleEvent ev)
    {
#if !PREVIOUS
        if(ev==BattleEvent.Fog || ev==BattleEvent.Flank)return Order.Trick;
        if(ev==BattleEvent.OurLeaderLost || ev==BattleEvent.EnemyReserves)return Order.Guard;
#endif
        if(ev==BattleEvent.Opening)return Order.Trick;
        return Order.Attack;
    }
    static void Battles()
    {
        Console.WriteLine("id,policy,seeds,wins,meanSeconds,meanLosses,meanKilled,totalWindows,adjacentRepeats");
        using(var rows=Open("battles","id,policy,seed,result,seconds,lost,killed,draws,events"))
        for(int id=1;id<=9;id++)
        foreach(Policy mode in Enum.GetValues(typeof(Policy)))
        {
            int wins=0,lost=0,dead=0,ticks=0,windows=0,repeats=0;
            for(int seed=1;seed<=Seeds;seed++)
            {
                var c=Start(id,seed);var f=c.Fight;
                var events=new List<BattleEvent>();
                while(!f.Finished)
                {
                    int phase=f.Tick%16;
                    Order o=Order.Attack;
                    if(phase==8)
                    {
                        if(events.Count>0 && events[events.Count-1]==f.Situation)repeats++;
#if !PREVIOUS
                        Require(repeats==0,"same event repeated");
                        if(f.Situation==BattleEvent.EnemyLeaderLost || f.Situation==BattleEvent.OurLeaderLost)
                            Require(!events.Contains(f.Situation),"duplicate leader death");
#endif
                        events.Add(f.Situation);windows++;
                    }
                    if(mode!=Policy.AllAttack)
                    {
                        if(phase==7)o=Order.Guard;
                        if(phase>=8 && phase<12)o=mode==Policy.BlockThenRaid?Order.Trick:Respond(f.Situation);
                    }
                    Tick(c,o);
                }
                Require(c.M.Troops==f.Army-f.Losses && c.M.Wounded==f.Wounded && c.Capture().DecisionDraws==0,"settlement");
                ticks+=f.Tick;lost+=f.Losses;dead+=f.Killed;if(f.Won)wins++;
                rows.WriteLine("{0},{1},{2},{3},{4},{5},{6},{7},{8}",id,mode,seed,f.Result,f.Tick*Skirmish.Step,f.Losses,f.Killed,Draws(f),string.Join(";",events));
            }
            Console.WriteLine("{0},{1},{2},{3},{4:F4},{5:F4},{6:F4},{7},{8}",id,mode,Seeds,wins,ticks*Skirmish.Step/Seeds,lost/(double)Seeds,dead/(double)Seeds,windows,repeats);
        }
    }
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        folder=args[0];Console.Error.WriteLine(typeof(Chapter).Assembly.Location);
        Distribution();
        Battles();
        Console.Error.WriteLine("PASS checks="+checks);
    }
}
