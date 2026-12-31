using System;
using System.IO;
using Fief;
// Offline Chapter fixtures. No access to user saves or Unity JsonUtility.
class Probe
{
    static int checks;
    static void Check(bool x,string reason){++checks;if(!x)throw new Exception(reason);}
#if PREVIOUS
    static readonly int[] grain={0,0,10,6,0,0,16,0,14,0};
    const int added=0;
#else
    static readonly int[] grain={0,0,10,6,0,0,8,0,7,0};
    const int added=1;
#endif
    static readonly int[] gold={0,5,0,0,14,8,0,12,0,18};
    static readonly int[] prestige={0,1,1,1,3,2,2,3,2,4};
    static Chapter Ready(int id,int n)
    {
        var s=new Chapter(17).Capture();s.Manor.Troops=n;
        if(id>3){int via=id<=5?1:id<=7?2:3;s.Manor.Holdings=District.At(via).Bit;s.Manor.Reclaimed=via==3;}
        var c=Chapter.Restore(s);
        return c;
    }
    static void Battle(Chapter c,int id,Outcome outcome)
    {
        Check(c.Attack(id) && c.StartBattle(Order.Attack,0),"deploy");
        if(outcome==Outcome.Withdrawn)c.HoldRetreat(true,.1);
        c.AdvanceBattle(180);Check(c.Fight.Result==outcome,"result "+id);
    }
    static void Observe(int id,Outcome outcome)
    {
        var c=Ready(id,outcome==Outcome.Defeat?1:52);var m=c.M;
        int x=m.Food,y=m.Gold,z=c.Prestige,p=m.Population,f=m.Count(1),r=m.Rations,t=m.Tents;
        Battle(c,id,outcome);
        var b=Chapter.Restore(c.Capture());
        bool won=outcome==Outcome.Victory;
        int free=won && (id==6||id==8)?added:0;
        Check(m.Food==x+(won?grain[id]:0) && m.Gold==y+(won?gold[id]:0) && c.Prestige==z+(won?prestige[id]:0),"resources "+id);
        Check(m.Population==p+free && m.Count(1)==f+free && m.Rations==r+2*free && m.Tents==t,"population "+id);
        Check(b.M.Owns(id)==won && b.M.Population==m.Population && b.M.Count(1)==m.Count(1)
            && b.M.Food==m.Food && b.M.Gold==m.Gold && b.Prestige==c.Prestige,"snapshot");
        if(won)
        {
            c.AdvanceBattle(360);
            Check(!c.Attack(id) && !b.Attack(id) && b.M.Population==m.Population && b.M.Food==m.Food,"already claimed");
        }
        Console.WriteLine("{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11}",id,outcome,m.Food-x,m.Gold-y,c.Prestige-z,m.Population-p,m.Count(1)-f,m.Rations-r,m.Tents-t,b.M.Population,b.M.Owns(id),c.Target.Spoils);
    }
    static void Jobs(StreamWriter log,int id,int target,int space)
    {
        var c=Ready(id,52);var m=c.M;
        // All starting freemen assigned elsewhere so the one on the new job must be the recruit.
        Check(m.Move(-1,1,4) && m.Move(-1,1,target==2?3:2) && m.SiteWorkers(-1,1)==0,"assign existing freemen");
        m.Arrive(m.HousingCap-m.HousingUsed-space);
        Check(m.HousingCap-m.HousingUsed==space && m.Tents==0,"space");
        int use=m.HousingUsed,need=m.HousingNeeded,p=m.Population,f=m.Count(1),r=m.Rations,net=m.FoodDelta,idle=m.Idle;
        int housed=space>=2?added:0;
        Battle(c,id,Outcome.Victory);
        Check(m.HousingUsed==use+2*housed && m.HousingNeeded==need+2*added && m.Population==p+added && m.Count(1)==f+added,"housing");
        Check(m.Rations==r+added*2 && m.Idle==idle+housed && m.FoodDelta==net+housed-added*2,"rations");
        Check(m.Tents==added-housed && m.Waiting(1)==added-housed && m.SiteWorkers(-1,1)==housed,"tents");
        var reload=Chapter.Restore(c.Capture());
        Check(reload.M.Tents==m.Tents && reload.M.HousingUsed==m.HousingUsed && reload.M.SiteWorkers(-1,1)==housed,"reload housing");
        int beforeTents=m.Tents,beforeNet=m.FoodDelta,output=target==2?m.Training:m.TradeIncome;
        bool immediate=m.Move(-1,1,target);
        Check(immediate==(housed==1),"immediate job");
        if(added-housed==1)
        {
            Check(m.Build(District.At(id).Site,false) && m.Waiting(1)==0 && m.Tents==0 && m.Move(-1,1,target),"house then assign");
        }
        int gain=(target==2?m.Training:m.TradeIncome)-output;
        Check(gain==(target==2?2:5)*added && m.SiteWorkers(target,1)==added && m.FoodDelta==net-added*2,"assigned");
        int food=m.Food,delta=m.FoodDelta;
        var read=Chapter.Restore(c.Capture());c.EndMonth();read.EndMonth();
        Check(read.M.Food==food+delta && read.M.Food==m.Food && read.M.Population==p+added
            && read.M.Count(1)==f+added && read.M.SiteWorkers(target,1)==added && !read.Attack(id),"month and reread");
        log.WriteLine(string.Join(",",id,target,space,p,m.Population,r,m.Rations,beforeTents,net,beforeNet,immediate,gain,food,delta,m.Food,read.M.SiteWorkers(target,1)));
    }
    static void Twice(StreamWriter log,int first)
    {
        int second=first==6?8:6;
        var state=Ready(first,52).Capture();
        state.Manor.Holdings=District.At(2).Bit|District.At(3).Bit;
        state.Manor.Reclaimed=true;
        var c=Chapter.Restore(state);
        Battle(c,first,Outcome.Victory);
        c=Chapter.Restore(c.Capture());Battle(c,second,Outcome.Victory);
        var b=Chapter.Restore(c.Capture());
        Check(!b.Attack(first) && !b.Attack(second) && b.M.Count(1)==2+2*added && b.M.Population==4+2*added && b.M.Food==12+grain[6]+grain[8] && b.M.HousingUsed==10+4*added,"two wins");
        log.WriteLine(string.Join(",",first,second,b.M.Month,b.M.Food,b.M.Population,b.M.Count(1),b.M.HousingUsed,b.M.Rations,b.M.Tents,b.M.LandCount));
    }
    static void Main(string[] args)
    {
        Console.Error.WriteLine(typeof(Chapter).Assembly.Location);
        Console.WriteLine("id,result,grain,gold,renown,popDelta,freeDelta,rationsDelta,tentDelta,reloadedPop,held,spoils");
        for(int id=1;id<=9;id++) Observe(id,Outcome.Victory);
        foreach(int id in new[]{6,8})foreach(var result in new[]{Outcome.Defeat,Outcome.Withdrawn})Observe(id,result);
        using(var log=new StreamWriter(Path.Combine(args[0],"jobs.csv")))
        {
            log.WriteLine("id,site,spaceBefore,popBefore,popAfter,rationsBefore,rationsAfter,tentsAfter,netBefore,netAfter,immediate,outputGain,grainBeforeClose,netAtClose,grainAfterClose,reloadedWorker");
            foreach(int id in new[]{6,8})foreach(int site in new[]{2,3})foreach(int space in new[]{4,2,1,0})Jobs(log,id,site,space);
        }
        using(var log=new StreamWriter(Path.Combine(args[0],"both.csv")))
        {
            log.WriteLine("first,second,month,food,population,freemen,housingUsed,rations,tents,held");
            Twice(log,6);Twice(log,8);
        }
        Console.Error.WriteLine("PASS checks="+checks);
    }
}
