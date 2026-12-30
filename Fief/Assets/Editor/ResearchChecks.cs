using System;
using Fief;

// 每组使用独立庄园。额外资源及兵力只用来隔离科技效果，不是关卡流程。
public static class ResearchChecks
{
    static void Check(bool result, string message)
    {
        if (!result) throw new InvalidOperationException("科技树：" + message);
    }

    static bool Near(double a, double b) => Math.Abs(a-b)<1e-7;

    [UnityEditor.MenuItem("Tools/Fief/Check research trees")]
    public static void Run()
    {
        Paths();
        Buildings();
        Economy();
        Combat();
        Recruitment();
        UnityEngine.Debug.Log("[Fief] PASS: research paths, upgrades, income, combat and recruitment.");
    }

    static void Paths()
    {
        var m=new Manor();
        Check(!m.Research(-1) && !m.Research(Tech.Count) && !m.Research(Tech.Fields), "无效节点与余额不足");
        Check(m.Move(-1,2,1) && m.Science==0 && m.ScienceDelta==3, "未结算不能预支");
        m.EndMonth(); m.EndMonth();
        Check(m.Science==6 && m.AvailableResearch==6 && m.PathCost(Tech.Survey)==54, "第一笔研究与完整路径");
        Check(m.Research(Tech.Scouts) && !m.CanResearch(Tech.Fields) && m.Science==0, "共用点数");
        m.Reward(0,0,66);
        Check(!m.Research(Tech.Escort) && !m.Research(Tech.Scouts) && m.Science==66, "缺本树前置或重复不扣点");
        Check(m.Research(Tech.Market) && m.Research(Tech.Escort) && m.PathCost(Tech.Escort)==0, "同月连续研究");
        Check(m.Research(Tech.Camp) && !m.Research(Tech.Supply) && m.PathCost(Tech.Supply)==18, "缺跨树前置");
        Check(m.Research(Tech.Fields) && m.Research(Tech.Supply) && !m.Research(Tech.Survey) &&
              m.Research(Tech.Guides) && m.Research(Tech.Survey) && m.Science==0, "交汇分支与精确扣点");
    }

    static void Buildings()
    {
        int[] second={ -1,Tech.Timber,Tech.Camp,Tech.Market,Tech.Fields,Tech.Timber };
        int[] third={ -1,Tech.Stone,Tech.Supply,Tech.Escort,Tech.Irrigation,Tech.Stone };
        int[] prices={0,8,10,8,8,6}, higher={0,14,16,14,12,10}, yields={0,5,3,8,12,0};
        for(int i=1;i<=5;i++)
        {
            var ch=new Chapter();
            var m=ch.M;
            m.Reward(0,100,100);
            if(i<5) Check(m.Move(-1,i==1?2:i==4?0:1,i), "初始岗位");
            int gold=m.Gold;
            Check(!m.Build(i) && m.UpgradeTech(i)==second[i] && m.Research(second[i]) && m.Gold==gold && m.Level(i)==1, "研究不代替升级");
            Check(m.UpgradeDestination(second[i],i)==i,"从建筑返回");
            Check(m.Build(i) && m.Level(i)==2 && m.Gold==gold-prices[i] && !m.Build(i) && m.UpgradeTech(i)==third[i], "不能跳过Ⅲ级科技");
            if(i==2) m.Research(Tech.Fields);
            if(i==3) m.Research(Tech.Scouts);
            Check(m.Research(third[i]) && m.Build(i) && m.Gold==gold-prices[i]-higher[i] && !m.Build(i), "逐级消耗与上限");
            var copy=Chapter.Restore(ch.Capture()).M;
            Check(copy.Level(i)==3 && copy.Capacity(i)==(i==5?22:3) && copy.Yield(i)==yields[i] &&
                copy.SiteWorkers(i)==(i==5?0:1), "Ⅲ级数值、留岗、空岗与读档");
        }
        var poor=new Manor();
        poor.Reward(0,-12,18);
        Check(poor.Research(Tech.Fields) && poor.Research(Tech.Irrigation) && !poor.Build(4) && poor.Level(4)==1,"没钱不能升");
        Check(poor.UpgradeDestination(Tech.Irrigation,-1)==4,"Ⅲ级引导先升Ⅱ");
        poor.Reward(0,8);
        Check(poor.Build(4) && poor.Level(4)==2 && !poor.Build(4), "学完Ⅲ也要先升Ⅱ");
    }

    static void Economy()
    {
        var m=new Manor();
        m.Reward(0,100,100);
        Check(m.Move(-1,2,1) && m.Research(Tech.Timber) && m.Build(1) && m.ScienceDelta==4,"天文台按实际在岗");
        Check(m.Research(Tech.Market) && m.Research(Tech.Weights) && m.Build(3) && m.Move(-1,1,3,true)
              && m.TradeIncome==15 && m.GoldDelta==16, "交易所双岗衡准一次");
        Check(m.Research(Tech.Fields) && m.Research(Tech.Granary) && m.GrainSaved==0,"公仓不足十人");
        m.Arrive(6);
        Check(m.Population==10 && m.Tents==2 && m.Rations==19, "公仓计入帐篷人口");
        int gold=m.Gold, food=m.Food, points=m.Science, net=m.FoodDelta;
        m.EndMonth();
        Check(m.Gold==gold+16 && m.Food==food+net && m.Science==points+4, "两种加成实际入账");
        Check(m.Move(3,1,-1) && m.TradeIncome==7 && m.Move(1,2,-1) && m.ScienceDelta==0,"撤人即时失去增益");
        m.Arrive(65);
        Check(m.GrainSaved==6,"公仓上限");
    }

    static Chapter Army(int troops)
    {
        var state=new Chapter().Capture();
        state.Manor.Troops=troops;
        state.Manor.Science=200;
        return Chapter.Restore(state);
    }

    static void Combat()
    {
        var ch=Army(24);
        var m=ch.M;
        Check(ch.Attack() && ch.Fight.WarningTicks==6 && ch.Fight.StartPower==360, "基础军力和预警");
        ch.CancelDeployment();
        foreach(int id in new[]{Tech.Fields,Tech.Camp,Tech.Supply,Tech.Shields,Tech.Assault,Tech.Scouts,Tech.Guides,Tech.Survey})
            Check(m.Research(id),"准备军事节点");
        Check(ch.Attack() && ch.Fight.WarningTicks==8 && Near(ch.Fight.StartPower,396) && ch.StartBattle(Order.Attack,0), "内圈加成和预警");
        ch.SelectOrder(Order.Guard,.5);
        Check(Near(ch.Fight.EnemyPower,90-3.85), "进攻增伤");
        ch.AdvanceBattle(4);
        Check(Near(ch.Fight.History[6].Ours-ch.Fight.Power,1.8) && ch.Fight.Tick==8, "盾阵挡箭与原有节奏");
        ch.SelectOrder(Order.Attack,4);
        ch.AdvanceBattle(120);
        Check(ch.Fight.Won && ch.Attack(8) && Near(ch.Fight.StartPower,m.Troops*15*1.12),"外圈加成不叠加");
        double TrickHit(bool screen)
        {
            var battle=Army(8);
            battle.M.Research(Tech.Shields);
            if(screen) battle.M.Research(Tech.Screen);
            battle.Attack();
            battle.StartBattle(Order.Trick,0);
            battle.AdvanceBattle(.5);
            return battle.Fight.StartPower-battle.Fight.Power;
        }
        Check(Near(TrickHit(false)*.92,TrickHit(true)), "相同随机输入的奇袭减伤");
    }

    static void Recruitment()
    {
        var ch=Army(32);
        var m=ch.M;
        Check(m.Research(Tech.Camp) && m.TroopCap==70 && m.Troops==32 && m.Research(Tech.Muster)
            && m.Recruits==3, "扩容不赠兵，低兵力多补");
        ch.EndMonth();
        Check(m.Troops==35 && m.Recruits==1 && Chapter.Restore(ch.Capture()).M.Recruits==1, "恰好半数无额外补兵，余数正确");
        m.Reward(0,10);
        Check(m.Build(2) && m.TroopCap==80 && m.MusterBonus==2, "兵营扩建改变门槛");
        m.Reward(0,-100);
        Check(m.Recruits==0 && m.MusterBonus==0, "缺金不发");
    }
}
