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
        Planning();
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

    static void Planning()
    {
        var m=new Manor();
        Check(m.ResearchMonths(Tech.Escort,0)==null && m.UpgradeBudget(3,Tech.Escort)==22
            && m.UpgradeBudget(2,Tech.Supply)==26 && m.UpgradeBudget(1,Tech.Stone)==22
            && m.UpgradeBudget(5,Tech.Stone)==16 && m.UpgradeBudget(4,Tech.Irrigation)==20, "空岗停产，逐栋预算");
        Check(m.Move(-1,2,1) && m.ResearchMonths(Tech.Survey,m.ScienceDelta)==18, "原始研究周期");
        m.EndMonth(); m.EndMonth();
        Check(m.Science==6 && m.ResearchMonths(Tech.Survey,m.ScienceDelta)==16 &&
            m.ResearchMonths(Tech.Survey,m.FacilityOutput(1,0,1))==12 &&
            m.ResearchMonths(Tech.Escort,4)==5 && m.ResearchMonths(Tech.Fields,0)==0 &&
            m.AideLevel(1)==0 && m.ScienceDelta==3, "整条路线扣库存，进位，不实际派工");
        for (int target=0;target<Tech.Count;target++)
        {
            var copy=new Manor();
            int cost=copy.PathCost(target);
            copy.Reward(0,0,cost);
            foreach(int step in Tech.At(target).Route)
            {
                Check(copy.Research(step) && copy.PathCost(target)==copy.Science, "路线无重复且逐步可执行");
            }
            Check(copy.Researched(target) && copy.Science==0 && copy.PathCost(target)==0, "路线恰好够用");
        }
        Check(m.Research(Tech.Market) && m.Build(3) && m.UpgradeBudget(3,Tech.Escort)==14 &&
            m.UpgradeBudget(3,Tech.Market)==0 && m.PathCost(Tech.Escort)==18, "已有二级不重复计费");
        Check(m.GranaryPotential==0 && Manor.WeightsPotential(1)==0 && Manor.WeightsPotential(2)==1 &&
            m.MusterBonus==0 && m.TradeBonus==0, "条件增益预览不兑现");
        m.Arrive(6);
        Check(m.GranaryPotential==1 && m.GrainSaved==0, "公仓只预览");
        var study=new Manor();
        study.Move(-1,2,1);
        study.EndMonth(); study.EndMonth();
        Check(study.ResearchMonths(Tech.Escort,study.ScienceDelta)==6 && study.BuildAideWing(1) &&
            study.Move(-1,0,1) && study.ResearchMonths(Tech.Escort,study.ScienceDelta)==5 &&
            study.ResearchMonths(Tech.Survey,study.ScienceDelta)==12, "月产从三到四：短路线少一个月，长路线少四个月");
        Check(study.Move(1,2,-1) && study.Aides(1)==1 &&
            study.ResearchMonths(Tech.Survey,study.ScienceDelta)==null &&
            study.ResearchMonths(Tech.Camp,study.ScienceDelta)==0, "仅余助手：已有点数仍能花，缺额不显示到期时间");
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

    static Chapter Army(int troops, int seed = 17)
    {
        var state=new Chapter(seed).Capture();
        state.Manor.Troops=troops;
        state.Manor.Science=200;
        return Chapter.Restore(state);
    }

    static void Combat()
    {
        var ch=Army(24,1); // 首掷 99，不触发溃败；单独对照科技倍率。
        var m=ch.M;
        Check(ch.Attack() && ch.Fight.WarningTicks==6 && ch.Fight.StartPower==360, "基础军力和预警");
        ch.CancelDeployment();
        foreach(int id in new[]{Tech.Fields,Tech.Camp,Tech.Supply,Tech.Shields,Tech.Assault,Tech.Scouts,Tech.Guides,Tech.Survey})
            Check(m.Research(id),"准备军事节点");
        Check(ch.Attack() && ch.Fight.WarningTicks==8 && Near(ch.Fight.StartPower,396) && ch.StartBattle(Order.Attack,0), "内圈加成和预警");
        Check(Near(ch.Fight.ArmyFactor,2.7) && Near(ch.Fight.EnemyFactor,1), "地形不重复放大初始兵力倍率");
        ch.SelectOrder(Order.Guard,.5);
        Check(Near(ch.Fight.EnemyPower,90-3.85*2.7) && Near(ch.Fight.ArmyFactor,.3+2.4*393/396),
            "进攻增伤按拍前规模，下一拍按地形修正后初始军力折算");
        ch.AdvanceBattle(4);
        void CheckVolley()
        {
            var before=ch.Fight.History[6];
            double factor=before.Theirs<=120 ? .7+before.Theirs/300 : .3+before.Theirs/150;
            Check(Near(before.Ours-ch.Fight.Power,1.8*factor) && ch.Fight.Tick==8,
                "盾阵挡箭乘敌方当拍规模，齐射节奏不变");
        }
        CheckVolley();
        ch.SelectOrder(Order.Attack,4);
        ch.AdvanceBattle(120);
        Check(ch.Fight.Won && ch.Attack(8) && Near(ch.Fight.StartPower,m.Troops*15*1.12),"外圈加成不叠加");
        Check(ch.StartBattle(Order.Guard,0) && Near(ch.Fight.EnemyFactor,1.8),"白渡守军倍率");
        ch.AdvanceBattle(4);
        CheckVolley();
        double TrickHit(bool screen)
        {
            var battle=Army(8);
            battle.M.Research(Tech.Shields);
            if(screen) battle.M.Research(Tech.Screen);
            Check(battle.Attack(1) && battle.StartBattle(Order.Trick,0), "西林奇袭");
            battle.AdvanceBattle(.5);
            var first=battle.Fight.History[0];
            Check(Near(120-first.Theirs,(first.TrickWorked?5:1)*1.1)
                && Near(120-first.Ours,(first.TrickWorked?3:4.5)*1.1*(screen ? .92 : 1)), "奇袭掩护与双方规模分别生效");
            return battle.Fight.StartPower-battle.Fight.Power;
        }
        Check(Near(TrickHit(false)*.92,TrickHit(true)), "相同随机输入的奇袭减伤");
    }

    static void Recruitment()
    {
        var ledger=Army(28).Capture();
        ledger.Manor.Wounded=12;
        var recovering=Chapter.Restore(ledger);
        var force=recovering.M;
        Check(force.MusterPotential==0,"伤兵计入预览");
        Check(force.Move(-1,1,2) && force.Research(Tech.Camp) && force.Research(Tech.Muster)
            && force.Roster==40 && force.Upkeep==4 && force.MusterBonus==0 && force.Recruits==3,
            "伤兵保留军费和点兵册名额");
        recovering.EndMonth();
        Check(force.Troops==43 && force.Wounded==0, "归队独立于补兵");
        ledger.Manor.Troops=53;
        var over=Chapter.Restore(ledger).M;
        Check(over.Roster==65 && over.TroopCap==60 && over.Upkeep==7 && over.Recruits==0, "伤兵占用超编名额");
        over.EndMonth();
        Check(over.Troops==65 && over.Wounded==0 && over.Recruits==1, "超编归队不损失补兵余数");

        var ch=Army(32);
        var m=ch.M;
        Check(m.Research(Tech.Camp) && m.MusterPotential==2 && m.MusterBonus==0 && m.TroopCap==70 && m.Troops==32 && m.Research(Tech.Muster)
            && m.Recruits==3, "扩容不赠兵，低兵力多补");
        ch.EndMonth();
        Check(m.Troops==35 && m.Recruits==1 && Chapter.Restore(ch.Capture()).M.Recruits==1, "恰好半数无额外补兵，余数正确");
        m.Reward(0,10);
        Check(m.Build(2) && m.TroopCap==80 && m.MusterBonus==2, "兵营扩建改变门槛");
        m.Reward(0,-100);
        Check(m.Recruits==0 && m.MusterBonus==0 && m.MusterPotential==0, "缺金不发");
    }
}
