using System;
using System.IO;
using System.Globalization;
using Fief;

// 用 Unity Mono 编译，引用实际 Windows 包的 Assembly-CSharp.dll。参数：空的日志目录。
// 仅在内存中建立实验快照，不调用 SaveStore。所有交战/伤亡/收入/补兵由游戏结算。
// 目标不是模拟真人打法：固定种子、无科技、无奇袭，以便区分战术时点与版本差异。
// 复用第四阶段 844 个独立分支与 10 条新局路线，另加跨月追踪及伤兵在册专项。
// 对旧包传 -define:PREVIOUS，旧版 permanent 表示战后直接从实兵移除，不把旧伤亡捏造为阵亡。
// 路线止于统一或第 120 次月结；统一后的最后一批伤兵仍在册，不能算作当月可战。
static class WoundProbe
{
    static StreamWriter battles, months, routes;
#if PREVIOUS
    static int W(Manor m) { return 0; }
    static int R(Manor m) { return m.Troops; }
    static int W(Skirmish f) { return 0; }
    static int EnemyW(Skirmish f) { return 0; }
#else
    static int W(Manor m) { return m.Wounded; }
    static int R(Manor m) { return m.Roster; }
    static int W(Skirmish f) { return f.Wounded; }
    static int EnemyW(Skirmish f) { return f.EnemyWounded; }
#endif
    static void CheckBooks(Manor m,string key)
    {
        int total=R(m);
        int cost=(total+Math.Max(0,total-m.TroopCap)+9)/10;
        Check(W(m)>=0 && m.Troops>=0 && total==m.Troops+W(m) && cost==m.Upkeep,"Roster/upkeep "+key);
    }
    static readonly int[] garrison = {0,8,10,6,24,13,18,21,15,28};
    static readonly int[] sequence = {3,1,2,5,8,6,7,4,9};
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    static StreamWriter Open(string dir,string name,string header)
    {
        var file = new StreamWriter(Path.Combine(dir,name+".csv"));
        file.WriteLine(header);
        return file;
    }
    static Chapter Opening()
    {
        var c = new Chapter(17);
        var m = c.M;
        Check(m.Build(9,true) && m.Move(-1,0,4) && m.Move(-1,1,9) &&
              m.Move(-1,1,2) && m.Move(-1,2,3), "Manual staff");
        Check(m.Training==2 && m.TradeIncome==5 && m.Harvest==21 && m.Rations==8, "Opening economy");
        return c;
    }
    // 独立实验：第二年一月，无待办危机，粮金 60，四位原始领民，均为一级建筑。
    // 西林和暮湖已收复东岸；东岸试验本身保留劫粮压力。无月内补给或改兵。
    static Chapter Snapshot(int id,int soldiers,bool train,double fraction)
    {
        var original = Opening();
        if (!train) Check(original.M.Move(2,1,-1), "Vacate barracks");
        var s = original.Capture();
        s.Turn=10; s.Manor.Year=2; s.Manor.Month=1;
        s.Manor.Gold=s.Manor.Food=60;
        s.Manor.Troops=soldiers;
        s.Manor.RecruitRemainderBits=BitConverter.DoubleToInt64Bits(fraction);
        if (id!=3) { s.Manor.Holdings=District.At(3).Bit; s.Manor.Reclaimed=true; }
        var c=Chapter.Restore(s);
        Check(c.M.Troops==soldiers && c.M.Training==(train?2:0) && Remainder(c)==fraction, "Bad snapshot");
        return c;
    }
    static double Remainder(Chapter c)
    {
        return BitConverter.Int64BitsToDouble(c.Capture().Manor.RecruitRemainderBits);
    }
    // rush 全攻；brace 仅第 8 拍防守；退兵方案都全攻，在指定时间前 1 秒按住。
    // 若已溃退或胜利，保留实际结果；不强改结局。
    static Skirmish Fight(Chapter c,int id,string tactic,string key,int number)
    {
        int turn=c.Turn, n=c.M.Troops, gold=c.M.Gold, food=c.M.Food, upkeep=c.M.Upkeep;
        double r=Remainder(c);
        int prior=W(c.M), enlisted=R(c.M);
        CheckBooks(c.M,key);
        Check(c.Attack(id) && c.StartBattle(Order.Attack,0), "Deploy "+key);
        var f=c.Fight;
        Check(f.Army==n && f.Enemy==garrison[id] && f.Penalty==0 && f.TerrainBonus==0 &&
              f.EnemyPower==f.EnemyStartPower && f.Power==f.StartPower, "Strength "+key);
        while (!f.Finished)
        {
            double t=f.Tick*Skirmish.Step;
            if ((tactic=="exit2" && t==1) || (tactic=="exit4" && t==3))
                c.HoldRetreat(true,t);
            c.SelectOrder(tactic=="brace" && f.Tick%16==7 ? Order.Guard : Order.Attack,t);
            c.AdvanceBattle(f.NextTime);
            Check(f.Tick<2000,"Timeout "+key);
        }
        c.AdvanceBattle(10000);
        Check(c.Turn==turn && c.M.Troops==n-f.Losses && c.M.Owns(id)==f.Won &&
              c.M.Gold==gold+(f.Won?c.Target.Gold:0) && c.M.Food==food+(f.Won?c.Target.Grain:0) &&
              Remainder(c)==r, "Settlement "+key);
        CheckBooks(c.M,key);
        Check(W(c.M)==prior+W(f) && R(c.M)==enlisted-f.Losses+W(f),"Aggregate "+key);
#if !PREVIOUS
        int shares=f.Won ? 3 : f.Result==Outcome.Withdrawn ? 2 : 1;
        Check(f.Wounded==(f.Losses*shares+2)/4 && f.Killed==f.Losses-f.Wounded &&
              f.EnemyWounded==(f.EnemyLosses*(f.Won?1:3)+2)/4 && f.EnemyKilled==f.EnemyLosses-f.EnemyWounded,
              "Casualties "+key);
#endif
        battles.WriteLine(string.Join(",",key,number,turn,id,tactic,n,f.Enemy,f.Result,f.Tick*Skirmish.Step,
            f.Losses,c.M.Troops,upkeep,c.M.Upkeep,c.M.Recruits,r.ToString("R"),c.M.Food,c.M.Gold,
            prior,W(f),f.Losses-W(f),W(c.M),R(c.M),f.EnemyLosses,EnemyW(f),f.EnemyLosses-EnemyW(f)));
        return f;
    }
    // 原型脚本：付金修堤，商队不交易，开仓赈济。独立实验从第二年开始，无此三项。
    static int Settle(Chapter c,string key)
    {
        var m=c.M;
        int turn=c.Turn, food=m.Food, gold=m.Gold;
        if(c.Crisis!=0) Check(c.Pay(0),"Relief "+key);
        if(c.EventId!=0) Check(c.Choose(2),"Caravan "+key);
        int n=m.Troops, due=m.Upkeep, recruits=m.Recruits, raid=c.RaidLoss;
        int returned=W(m), enlisted=R(m), year=m.Year, month=m.Month;
        CheckBooks(m,key);
        int fp=c.ProjectedFood, gp=c.ProjectedGold;
        double r=Remainder(c);
        c.EndMonth();
        Check(c.Turn==turn+1 && fp==m.Food && gp==m.Gold && enlisted+recruits==m.Troops &&
              W(m)==0 &&
              !m.GoldShort && !m.FoodShort && m.Gold>=0 && m.Food>=0, "Settlement or supply "+key);
        CheckBooks(m,key);
        months.WriteLine(string.Join(",",key,turn,n,due,recruits,m.Troops,r.ToString("R"),
            Remainder(c).ToString("R"),raid,food,m.Food,gold,m.Gold,returned,enlisted,year,month));
        return due;
    }
    static void Sample(int id,int n,string tactic,bool train,double fraction,bool retry)
    {
        string key=string.Join("_",id,n,tactic,train?"staff":"idle",fraction,retry?"retry":"rest");
        var c=Snapshot(id,n,train,fraction);
        var first=Fight(c,id,tactic,key,1);
        int left=c.M.Troops;
        string again="none";
        if(retry && !first.Won && left>0)
        {
            var second=Fight(c,id,"brace",key,2);
            Check(second.Army==left && c.Turn==10,"Rematch "+key);
            again=second.Result.ToString();
        }
        int remaining=c.M.Troops, due=c.M.Upkeep, recruit=c.M.Recruits;
        int gold=0, raids=0, totalW=W(c.M), before=R(c.M);
        // 从内存快照还原首场或再战后的状态，再推进月份；无文件存档。
        c=Chapter.Restore(c.Capture());
        Check(W(c.M)==totalW && c.M.Troops==remaining && R(c.M)==before, "Readback "+key);
        while(c.M.Troops<n)
        {
            raids+=c.RaidLoss;
            gold+=Settle(c,key);
            Check(c.Turn<=70,"Recovery cap "+key);
        }
        Console.WriteLine(string.Join(",",key,id,n,tactic,train?1:0,fraction,first.Result,first.Tick*Skirmish.Step,
            first.Losses,again,remaining,n-remaining,due,recruit,c.Turn-10,gold,raids,c.M.Troops,Remainder(c).ToString("R"),totalW,n-before,before));
        // 连续观察前三个月，后续月份不计入恢复截止成本。
        if(id==9 && train && fraction==0 && (n==21 || n==28))
            while(c.Turn<13) Settle(c,key+"_follow");
    }
    // 从新局三月按实际月结推进。只为路线对照使用确切驻军人数作为出战线，不代表玩家知道该值。
    // 达线即进攻，赢了有余力可同月继续；若败则先月结。120 个月止，记录未完成而非强制胜利。
    static void Route(string tactic,int threshold)
    {
        string key="route_"+tactic+"_"+threshold;
        var c=Opening();
        int i=0, count=0, lost=0, paid=0, raids=0, trained=0;
        double seconds=0;
        int permanent=0, returned=0;
        while(i<sequence.Length && c.Turn<120)
        {
            int id=sequence[i];
            if(c.M.Troops*100>=garrison[id]*threshold)
            {
                var f=Fight(c,id,tactic,key,++count);
                lost+=f.Losses;
                permanent+=f.Losses-W(f);
                seconds+=f.Tick*Skirmish.Step;
                if(f.Won) { i++; continue; }
            }
            raids+=c.RaidLoss;
            int before=R(c.M);
            returned+=W(c.M);
            paid+=Settle(c,key);
            trained+=c.M.Troops-before;
        }
        Check(c.M.Unified==(i==9) && trained-permanent==R(c.M) &&
              returned+W(c.M)==lost-permanent,"Route "+key);
        routes.WriteLine(string.Join(",",key,i,c.Turn,count,count-i,lost,trained,c.M.Troops,paid,raids,seconds,c.M.Food,c.M.Gold,permanent,returned,W(c.M),R(c.M)));
    }
#if !PREVIOUS
    // 下列为特定边界构造，不把指定的在册人数、伤兵数等同于某一场战斗的实际战损。
    static void Edges()
    {
        var s=Snapshot(9,28,true,0).Capture();
        s.Manor.Wounded=12;
        s.Manor.Technologies[Tech.Camp]=s.Manor.Technologies[Tech.Muster]=true;
        var c=Chapter.Restore(s);
        Check(c.M.TroopCap==70 && R(c.M)==40 && c.M.Upkeep==4 && c.M.MusterBonus==0 && c.M.Recruits==3,"Muster gate");
        Settle(c,"edge_muster");
        Check(c.M.Troops==43,"40 registered plus 3");
        c=Chapter.Restore(s);
        Check(c.M.Dismiss(5) && c.M.Troops==28 && W(c.M)==7 && R(c.M)==35,"Wounded first");
        Check(c.M.Dismiss(8) && c.M.Troops==27 && W(c.M)==0 && R(c.M)==27,"Dismiss past wounds");
        Settle(c,"edge_dismiss");
        Check(c.M.Troops==32,"Never restore dismissed");
        s=Snapshot(9,55,true,.75).Capture();
        s.Manor.Wounded=15;
        c=Chapter.Restore(s);
        Check(c.M.Upkeep==8 && c.M.Recruits==3,"Over cap fee and recruits");
        Settle(c,"edge_excess");
        Check(Math.Abs(Remainder(c)-(.75+180.0/70-3))<1e-9 && c.M.Troops==73,"Over cap carry");
        s=Snapshot(9,0,true,.75).Capture();
        s.Manor.Wounded=6;
        s.Turn=21; s.Manor.Month=12; s.Manor.Year=2;
        s.Manor.GoldShort=true; s.Manor.GoldRecovery=0;
        c=Chapter.Restore(s);
        Check(c.Attack(9) && c.Fight.Result==Outcome.Empty && c.M.Recruits==0,"No deploy or recruitment");
        c.EndMonth();
        Check(c.M.Year==3 && c.M.Month==1 && c.M.Troops==6 && W(c.M)==0 &&
              c.M.GoldShort && Remainder(c)==.75,"Recovery in shortage");
        Settle(c,"edge_after_shortage");
        Check(c.M.Troops==9 && W(c.M)==0,"No duplicate recovery");
        Console.Error.WriteLine("PASS: muster 28+12+3=43; dismiss 5 then 8 leaves 27 active; overcap 55+15+3=73; Dec blocked recruitment 0+6=6 then 9");
    }
#endif
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Console.Error.WriteLine(typeof(Chapter).Assembly.Location);
        Console.WriteLine("key,district,start,tactic,staff,fraction,first,seconds,firstLoss,retry,remaining,totalLoss,dueNext,recruitNext,monthsToRestore,upkeepPaid,foodRaided,restored,endFraction,wounded,permanent,roster");
        using(battles=Open(args[0],"battles","key,attempt,turn,district,tactic,start,enemy,outcome,seconds,lost,left,upkeepBefore,upkeepAfter,recruitNext,fraction,food,gold,priorWounded,newWounded,permanent,wounded,roster,enemyLost,enemyWounded,enemyPermanent"))
        using(months=Open(args[0],"months","key,turn,start,paid,recruits,end,fractionBefore,fractionAfter,raid,foodBefore,foodAfter,goldBefore,goldAfter,returned,rosterBefore,year,month"))
        using(routes=Open(args[0],"routes","key,lands,months,battles,defeats,lost,trained,left,upkeep,raid,seconds,food,gold,permanent,returned,wounded,roster"))
        {
            foreach(int id in new[]{3,1,9})
            {
                int low=id==9?15:1, high=id==9?38:14;
                for(int n=low;n<=high;n++)
                foreach(string tactic in new[]{"rush","brace","exit2","exit4"})
                foreach(bool train in new[]{true,false})
                {
                    Sample(id,n,tactic,train,0,false);
                    Sample(id,n,tactic,train,0,true);
                }
            }
            // 超编压力单列；同兵数和打法，以不同起始余数比较，不混入常规组。
            foreach(int n in new[]{65,70})
            foreach(double r in new[]{0.0,0.75})
            foreach(string tactic in new[]{"rush","brace","exit4"})
                Sample(9,n,tactic,true,r,false);
            foreach(string tactic in new[]{"rush","brace"})
            foreach(int pct in new[]{90,100,110,120,140})
                Route(tactic,pct);
#if !PREVIOUS
            Edges();
#endif
        }
    }
}
