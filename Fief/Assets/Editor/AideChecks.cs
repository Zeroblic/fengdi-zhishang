using System;
using Fief;
using UnityEngine;

// 独立庄园，验证附属岗位不会进入主岗、替代正常劳力或重复兑现。
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class AideChecks
{
    static int count;
    static void Check(bool ok,string name)
    {
        count++;
        if (!ok) throw new InvalidOperationException($"Aide #{count}: {name}");
    }

    [UnityEditor.MenuItem("Tools/Fief/Check aide wings")]
    public static void Run()
    {
        count=0;
        var m=new Manor();
        int cash=m.Gold;
        foreach(int i in new[]{-1,0,4,7,Manor.EastBank,23})
            Check(!m.BuildAideWing(i) && m.Gold==cash,"no other buildings");
        for (int id=1;id<=3;id++) Check(!m.Move(-1,0,id),"no wing");
        m.Reward(0,-7);
        Check(!m.BuildAideWing(3) && m.Gold==5 && m.BuildCount==0,"insufficient funds");
        m.Reward(0,1);
        Check(m.BuildAideWing(3) && m.Gold==0 && m.Idle==4 && m.Aides(3)==0,"exact price, no auto-fill");
        Check(m.Move(-1,0,3) && m.Workers(1)==0 && m.Workers(Manor.AideJob)==1 && m.TradeIncome==0 &&
            m.SiteWorkers(3)==1 && m.MainWorkers(3)==0 && m.Idle==3 && m.Rations==8, "aides cannot work alone");
        Check(!m.Move(3,0,1) && m.Aides(3)==1,"failed transfer preserves assignment");
        Check(m.Move(-1,1,3) && !m.Move(-1,2,3) && m.TradeIncome==7 && m.Gold==0, "separate caps, no prepayment");
        Check(m.Move(3,1,-1) && m.Aides(3)==1 && m.GoldDelta==1,"vacant main stops boost");
        Check(m.Move(3,0,4) && m.Harvest==10 && m.Aides(3)==0,"transfer to field");
        m.Arrive(5);
        Check(m.Tents==1 && m.Move(-1,0,3,true) && m.Aides(3)==1 && m.Waiting(0)==1,"tents never staffed");

        m=new Manor();
        m.Reward(0,500,200);
        m.Arrive(3);
        foreach(int tech in new[]{Tech.Camp,Tech.Fields,Tech.Supply,Tech.Market,Tech.Weights,Tech.Scouts,Tech.Escort,Tech.Timber,Tech.Stone})
            Check(m.Research(tech),"prepare upgrades");
        for(int id=1;id<=3;id++)
        {
            int rank=id==1?2:1;
            Check(m.BuildAideWing(id) && m.Move(-1,0,id) && m.Move(-1,rank,id),"staff both types");
            cash=m.Gold;
            Check(!m.BuildAideWing(id) && m.Gold==cash && m.AideLevel(id)==1,"host level gates");
            Check(m.Build(id) && m.AideLevel(id)==1 && m.Aides(id)==1 && m.MainWorkers(id)==1,"upgrade host alone");
            cash=m.Gold;
            Check(m.BuildAideWing(id) && m.Gold==cash-10 && m.Aides(id)==1,"tier II");
            Check(m.Build(id) && m.BuildAideWing(id) && m.Gold==cash-10-(id==2?16:14)-16,"tier III");
            Check(!m.BuildAideWing(id) && m.Move(-1,0,id,true) && m.Aides(id)==3 && m.SiteWorkers(-1,0)==1,"shift fill not overflow");
            int expected=id==1?11:id==2?7:18;
            Check(m.FacilityOutput(id)==expected && m.AideBonus(id)==expected-m.Yield(id),"one rounding on full base");
            Check(m.Move(id,0,-1,true) && m.Move(id,rank,-1) && m.Idle==7,"shift withdrawal");
        }
        Check(m.Move(-1,0,3,true) && m.Move(-1,1,3) && m.TradeBonus==0,"aides are not traders");
        Check(m.Move(-1,1,3) && m.TradeBonus==1 && m.TradeIncome==36,"16 + round(19.2) + 1");
        Check(m.Move(3,0,2,true) && m.TradeIncome==17 && m.Training==0 && m.Recruits==1,"base recruits unchanged");
        Check(m.Move(3,1,2) && m.Recruits==8 && m.Research(Tech.Muster) && m.Recruits==10,"muster not multiplied");
        m.Reward(0,-1000);
        Check(m.Recruits==0,"shortage pauses camp");

        var ch=new Chapter();
        m=ch.M;
        m.Reward(100,60);
        m.Arrive(3);
        for(int i=1;i<=3;i++)
            Check(m.BuildAideWing(i) && m.Move(-1,0,i) && m.Move(-1,i==1?2:1,i),"three hosts");
        Check(m.Move(-1,0,4) && m.Harvest==10 && m.Rations==14 && m.Idle==0 && m.HousingUsed==13 &&
            m.Workers(0)==1 && m.Workers(1)==1 && m.Workers(2)==1 && m.Workers(3)==1 && m.Workers(Manor.AideJob)==3, "population and job accounting");
        cash=m.Gold;
        Check(m.TradeIncome==7 && m.ScienceDelta==4 && m.Training==3 && m.Recruits==4 &&
            ch.ProjectedFood==108 && ch.ProjectedGold==cash+8,"preview");
        for(int i=0;i<5;i++) Check(m.Move(1,0,-1) && m.Move(-1,0,1) && m.Science==0 && m.Gold==cash,"no repeat income");
        ch.EndMonth();
        Check(m.Science==4 && m.Food==108 && m.Gold==cash+8 && m.Troops==4,"month-end once");
        Debug.Log($"[Fief] PASS: {count} aide checks.");
    }
}
