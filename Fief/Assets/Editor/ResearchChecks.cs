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
        Keep();
        Economy();
        Combat();
        Recruitment();
        MilitaryBranches();
        FullResearchChecks.Run();
        UnityEngine.Debug.Log("[Fief] PASS: research paths, upgrades, income, combat and recruitment. Keep: grades, nobles and housing.");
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
        // 原 17 项均为固定前置；新增的任二、互斥、待开放节点另测。
        for (int target=0;target<=Tech.Survey;target++)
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

    static void Keep()
    {
        var ch=new Chapter();
        var m=ch.M;
        Check(m.Level(0)==1 && m.UpgradeTech(0)==-1 && m.UpgradeBudget(0,Tech.Timber)==0 &&
            m.UpgradeDestination(Tech.Timber,0)==1 && m.UpgradeDestination(Tech.Stone,0)==1,
            "主堡不再是木构、石砌的科技目标");
        m.Reward(0,5,18);
        Check(!m.Build(0) && ch.AddExternalLand(9) && ch.ClaimReward(1) && !m.Build(0) &&
            m.Gold==17 && m.Count(2)==1 && m.BuildCount==0, "晋爵只解锁，余额不足不施工");
        m.Reward(0,1);
        int food=m.FoodDelta;
        Check(m.Build(0) && m.Level(0)==2 && m.Gold==0 && m.Count(2)==2 && m.Waiting(2)==1 &&
            m.HousingUsed==10 && m.HousingCap==14 && m.SerfPrice==15 && m.FoodDelta==food-2,
            "主堡Ⅱ：新增贵族占五空间，四空位暂等房，照计口粮和购人价");
        m.Reward(0,36);
        Check(!m.Build(0) && m.Research(Tech.Timber) && m.Research(Tech.Stone) &&
            !m.Build(0) && ch.AddExternalLand(11) && ch.ClaimReward(1), "仅伯爵可升Ⅲ，科技不绕过爵位");
        Check(m.Build(0) && m.Level(0)==3 && !m.Build(0) && !m.Demolish(0) && !m.Build(0,false) &&
            m.Cost(0)==0 && m.Gold==0 && m.BuildCount==2 && m.Count(2)==3 && m.Waiting(2)==2 &&
            m.TroopCap==60 && m.Troops==15 && m.Capacity(0)==0 && m.JobOf(0)<0, "主堡Ⅲ封顶，不加容量、兵或岗位");
        m.Reward(0,12);
        m.Arrive(1); // 农奴先用掉 1 空间，首栋住宅扩建后仅余 9 空间。
        Check(m.Move(-1,2,1) && !m.Move(-1,2,2) && m.Build(5) && m.Waiting(2)==1 &&
            m.SiteWorkers(-1,2)==1 && m.Build(6) && m.Waiting(2)==0 && m.SiteWorkers(-1,2)==2 &&
            m.SiteWorkers(1,2)==1 && m.Move(-1,2,2), "扩房后依次入住，不自动调岗");

        var other=new Chapter();
        var full=other.M;
        Check(other.AddExternalLand(9) && other.ClaimReward(1), "子爵主堡许可");
        full.Reward(0,12,18);
        full.Arrive(6);
        Check(full.Build(7,false) && full.HousingCap-full.HousingUsed==5 && full.Research(Tech.Timber) &&
            full.Research(Tech.Stone) && full.Build(0) && full.Level(0)==2 && full.HousingUsed==full.HousingCap &&
            full.Count(2)==2 && full.SiteWorkers(-1,2)==2, "科技已全学仍逐级施工，五空位恰好入住");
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
        Check(Near(ch.Fight.EnemyPower,90-3.5*1.1*1.1*2.7) && Near(ch.Fight.ArmyFactor,.3+2.4*393/396),
            "进攻增伤和东岸易伤按拍前规模各乘一次，下一拍按地形修正后初始军力折算");
        ch.AdvanceBattle(4);
        void CheckVolley(double covered)
        {
            var before=ch.Fight.History[6];
            double factor=before.Theirs<=120 ? .7+before.Theirs/300 : .3+before.Theirs/150;
            Check(Near(before.Ours-ch.Fight.Power,covered*.9*factor) && ch.Fight.Tick==8,
                "盾阵挡箭乘敌方当拍规模，齐射节奏不变");
        }
        CheckVolley(2);
        ch.SelectOrder(Order.Attack,4);
        ch.AdvanceBattle(120);
        Check(ch.Fight.Won && ch.Attack(8) && Near(ch.Fight.StartPower,m.Troops*15*1.12),"外圈加成不叠加");
        Check(ch.StartBattle(Order.Guard,0) && Near(ch.Fight.EnemyFactor,1.8),"白渡守军倍率");
        ch.AdvanceBattle(4);
        CheckVolley(2.5); // 白渡掩体基础 2 × 箭术 1.25，仍受盾阵减伤。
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

    static void MilitaryBranches()
    {
        var account=Army(9).Capture();
        account.Manor.Wounded=2;
        var m=Chapter.Restore(account).M;
        Check(m.Upkeep==2 && m.UpkeepSaved==0 && m.Research(Tech.Camp) && m.Research(Tech.Muster)
            && m.Research(Tech.Market) && m.Research(Tech.Audit), "军饷稽核跨树研究");
        Check(m.Upkeep==1 && m.UpkeepSaved==1 && m.UpkeepFor(72)==7 && m.UpkeepFor(79)==9,
            "伤兵计费，容量内九折，超编原价，合计向上取整");
        int gold=m.Gold;
        m.EndMonth();
        Check(m.Gold==gold, "11 名在册实扣 1 金，与庄租抵消");

        var plain=Army(12,1);
        var wedge=Army(12,1);
        foreach(var ch in new[]{plain,wedge})
        {
            Check(ch.M.Research(Tech.Shields) && ch.M.Research(Tech.Assault) && ch.M.Research(Tech.Screen)
                && (ch!=wedge || ch.M.Research(Tech.Wedge)) && ch.Attack() && ch.StartBattle(Order.Attack,0),
                "破阵楔形同种子对照");
        }
        // 跨过半血的那拍未加成，下一拍在合击训练之后乘 1.08。
        while(!plain.Fight.Finished && plain.Fight.EnemyPower*2>=plain.Fight.EnemyStartPower)
        {
            double next=plain.Fight.NextTime;
            plain.AdvanceBattle(next);
            wedge.AdvanceBattle(next);
            Check(Near(plain.Fight.EnemyPower,wedge.Fight.EnemyPower), "敌军半血以上不加成");
        }
        double hp=plain.Fight.EnemyPower;
        plain.AdvanceBattle(plain.Fight.NextTime);
        wedge.AdvanceBattle(wedge.Fight.NextTime);
        Check(hp>plain.Fight.EnemyPower && Near((hp-plain.Fight.EnemyPower)*1.08,hp-wedge.Fight.EnemyPower),
            "按拍前敌军军力判定破阵");

        Chapter Fight(int troops,bool medicine,bool recovery,bool withdraw=false)
        {
            var state=Army(troops).Capture();
            state.Manor.Reclaimed=true;
            state.Manor.Holdings=District.At(3).Bit|District.At(8).Bit;
            var ch=Chapter.Restore(state);
            foreach(int id in new[]{Tech.Fields,Tech.Camp,Tech.Supply,Tech.Shields,Tech.Assault,Tech.Muster})
                Check(ch.M.Research(id),"救护研究路径");
            if(medicine) Check(ch.M.Research(Tech.Medicine,true),"确认战地救护");
            if(recovery) Check(ch.M.Research(Tech.Recovery),"收容研究路径");
            Check(ch.Attack(9) && ch.StartBattle(Order.Attack,0),"暮湖战损对照");
            if(withdraw) ch.HoldRetreat(true,5);
            ch.AdvanceBattle(240);
            return ch;
        }
        var old=Fight(5,false,false).Fight;
        var aid=Fight(5,true,false).Fight;
        var rescued=Fight(5,true,true);
        var saved=rescued.Fight;
        Check(old.Result==Outcome.Defeat && old.Losses==5 && aid.Losses==4 && aid.SavedFromLosses==1
            && aid.Killed==3 && saved.Losses==4 && saved.Wounded==2 && saved.Killed==2 && saved.SavedFromDeath==1
            && saved.Result==old.Result && Near(saved.EnemyPower,old.EnemyPower) && saved.EnemyLosses==old.EnemyLosses,
            "救护先减总伤亡，战后收容只将阵亡转伤，不改变胜负与敌损");
        var restored=Chapter.Restore(rescued.Capture());
        int recruits=restored.M.Recruits;
        Check(restored.M.Troops==1 && restored.M.Wounded==2 && recruits==3,"读档保留未伤和伤兵，收容不赠兵");
        restored.EndMonth();
        Check(restored.M.Troops==3+recruits && restored.M.Wounded==0,"收容伤兵照常归队");
        var retreat=Fight(24,true,true,true).Fight;
        Check(retreat.Result==Outcome.Withdrawn && retreat.Losses>0 && retreat.Wounded==(retreat.Losses*60+50)/100
            && retreat.Losses==(int)Math.Round(24*(retreat.StartPower-retreat.Power)/retreat.StartPower*.8,MidpointRounding.AwayFromZero),
            "撤退救护取整前减伤亡，伤兵占六成");
        var victory=Fight(90,true,true).Fight;
        Check(victory.Won && victory.Wounded==(victory.Losses*80+50)/100, "胜利收容伤兵占八成");
    }
}
