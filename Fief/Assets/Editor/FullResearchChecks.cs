using System;
using System.Collections.Generic;
using System.Linq;
using Fief;

// 科技树 V0.5：只通过正式领域接口获得研究、事件及施工效果，不向存档填充已掌握标志。
public static class FullResearchChecks
{
    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("完整科技树：" + message);
    }

    public static void Run()
    {
        CatalogueAndRoutes();
        Choices();
        FarmEvents();
        HousingAndScribes();
        Winter();
        Caravan();
    }

    static Chapter Estate(int seed=17)
    {
        var ch = new Chapter(seed);
        ch.M.Reward(2000, 500, 500);
        return ch;
    }

    static Chapter Reload(Chapter ch) => Chapter.Restore(ch.Capture());

    static void Advance(Chapter ch, int turn)
    {
        for (int t=ch.Turn; t<turn; t++)
        {
            if (ch.WorldOffer) Check(ch.ChooseWorld(false), "婉拒局势来信");
            if (ch.WorldDisaster && ch.World==WorldKind.Famine) Check(ch.WorldAct(0), "如期发粮");
            ch.EndMonth();
        }
        Check(ch.Turn==turn, $"推进到第 {turn} 次月结");
    }

    static void Learn(Manor m, params int[] steps)
    {
        foreach (int id in steps) Check(m.Research(id), "研究 "+Tech.At(id).Code);
    }

    static void CatalogueAndRoutes()
    {
        string[] legacy="E1 E3 E2 E4 E5 E6 E11 E12 M1 M2 M3 M4 M5 M12 M10 M11 M15".Split(' ');
        var blocked=new HashSet<string>("E7 E8 E9 E10 E17 E18 E19 E20 M6 M9 M16 M17 M18".Split(' '));
        var codes=new HashSet<string>();
        Check(Tech.Count==40 && EventTech.Count==6, "经济、军事各 20 项，事件 6 项");
        for (int i=1; i<=EventTech.Count; i++)
            Check(!EventTech.At(i).Preview, $"S{i} 开放状态");
        for (int id=0; id<Tech.Count; id++)
        {
            var node=Tech.At(id);
            string code=node.Code;
            Check(codes.Add(code) && Tech.Military(id)==code.StartsWith("M") &&
                (id>=legacy.Length || legacy[id]==code), code+" 编号唯一，旧档下标不变");
            var m=new Manor();
            var route=m.ResearchRoute(id);
            Check(route.Last()==id && route.Distinct().Count()==route.Count, code+" 目标在末尾，共享前置只列一次");
            if (blocked.Contains(code))
            {
                m.Reward(0,0,500);
                Check(m.ResearchLock(id)!="" && !m.CanResearch(id) && m.ResearchMonths(id,10)==null &&
                    !m.Research(id,true) && m.Science==500 && !m.Researched(id), code+" 待开放不扣点");
                continue;
            }
            m.Reward(0,0,m.PathCost(id));
            foreach (int step in route)
                Check(m.Research(step,true) && m.Science==m.PathCost(id), code+" 逐项执行后剩余预算");
            Check(m.Researched(id) && m.Science==0, code+" 路线可完整执行");
        }
        for (int i=1; i<=20; i++) Check(codes.Contains("E"+i) && codes.Contains("M"+i), "缺少第 "+i+" 项");
    }

    static void Choices()
    {
        var ch=Estate();
        var m=ch.M;
        Check(m.PathCost(Tech.Despot)==60 && !m.ResearchRoute(Tech.Despot).Contains(Tech.Escort),
            "经济任二初始选灌溉与石砌");
        Learn(m,Tech.Market,Tech.Scouts,Tech.Escort);
        Check(m.PathCost(Tech.Despot)==42 && m.ResearchRoute(Tech.Despot).Contains(Tech.Escort),
            "任二路线随已有进度变化");
        Learn(m,Tech.Timber,Tech.Stone);
        int points=m.Science;
        Check(m.HasPrerequisites(Tech.Despot) && m.PathCost(Tech.Despot)==24 &&
            !m.Research(Tech.Despot,true) && !m.Research(Tech.Freemen,true) && !m.Research(Tech.Reform,true) &&
            m.Science==points && m.BuySerf() && m.Count(0)==2, "满足前置仍不开放制度、晋升，购人不变");
        Check(m.PathCost(Tech.Medicine)==66 && !m.ResearchRoute(Tech.Medicine).Contains(Tech.Guild),
            "军事任二不经佣兵站");
        Learn(m,Tech.Fields,Tech.Camp,Tech.Supply);
        Check(!m.CanResearch(Tech.Medicine), "只掌握一项进阶科技");
        Learn(m,Tech.Shields,Tech.Assault);
        points=m.Science;
        Check(m.CanResearch(Tech.Medicine) && !m.Research(Tech.Medicine) && !m.IsExcluded(Tech.Fortify) &&
            m.Science==points && m.Research(Tech.Medicine,true) && m.Science==points-24,
            "救护二次确认前不扣点也不锁路线");
        m=Reload(ch).M;
        Check(m.IsExcluded(Tech.Fortify) && m.IsExcluded(Tech.Rotation) && !m.Research(Tech.Fortify,true) &&
            !m.Research(Tech.Rotation,true) && !m.Research(Tech.Medicine,true) && m.Science==points-24,
            "确认后读档仍排斥本土设防与城门轮防");
        Learn(m,Tech.Muster,Tech.Recovery);
    }

    // 条件达成后先存读一次，再领、重复领、再读。事件按钮和领域接口都必须阻止重领。
    static Chapter Claim(Chapter ch, int id)
    {
        ch=Reload(ch);
        int points=ch.M.Science, gold=ch.M.Gold;
        Check(ch.CanClaimEventTech(id) && ch.ClaimEventTech(id) && ch.M.HasEventTech(id) &&
            !ch.CanClaimEventTech(id) && !ch.ClaimEventTech(id), $"S{id} 首领与重复");
        ch=Reload(ch);
        Check(ch.M.HasEventTech(id) && !ch.ClaimEventTech(id) && ch.M.Science==points && ch.M.Gold==gold,
            $"S{id} 读档不重领、不扣点、不退金");
        return ch;
    }

    static void FarmEvents()
    {
        var ch=new Chapter();
        for (int i=0; i<=7; i++) Check(!ch.ClaimEventTech(i), "开局不可领 S"+i);
        ch.EndMonth();
        Check(!ch.SpringHarvested && ch.M.Move(-1,0,4) && !ch.CanClaimEventTech(1), "派工不是收成");
        ch.EndMonth();
        Check(ch.SpringHarvested && ch.M.Move(4,0,-1), "首次收获后撤岗仍可领取");
        ch=Claim(ch,1);
        Check(ch.M.Researched(Tech.Fields) && ch.M.Science==0 && ch.M.CanBuild(4), "农学士免费授予基础科技");

        var failed=Estate();
        Check(failed.M.Move(-1,0,4) && failed.M.Move(-1,1,3) && failed.M.Move(-1,2,1), "仅留一人闲置");
        Advance(failed,4);
        Check(!failed.LeveeRepaired && !failed.ClaimEventTech(2), "决口失败不授图");
        var labor=Estate();
        Advance(labor,2);
        Check(labor.M.Move(-1,1,Manor.Ford,true) && labor.M.FordWorkers==2, "派两名自由民修堤");
        Advance(labor,3);
        Check(labor.LeveeRepaired && labor.ClaimEventTech(2), "两名工人一个月修复河堤取图");

        ch=Estate();
        Advance(ch,2);
        Check(!ch.CanClaimEventTech(2) && ch.Pay(0) && ch.LeveeRepaired, "付金修堤达成条件");
        ch=Claim(ch,2);
        var m=ch.M;
        Check(m.Researched(Tech.Irrigation) && !m.Researched(Tech.Fields) && m.PathCost(Tech.Irrigation)==0 &&
            !m.ResearchRoute(Tech.Irrigation).Contains(Tech.Fields) && !m.Build(4), "越级只授 E4，不补 E1，不跳施工");
        Learn(m,Tech.Camp);
        Check(!m.Research(Tech.Supply) && m.PathCost(Tech.Supply)==18, "越级不代替军需转运的 E1");
        Learn(m,Tech.Fields);
        int gold=m.Gold;
        Check(m.Build(4) && m.Level(4)==2 && m.Gold==gold-8 && m.Build(4) && m.Gold==gold-20 &&
            Reload(ch).M.Level(4)==3, "补学后逐级付费升到农田Ⅲ");

        var known=Estate();
        Learn(known.M,Tech.Fields,Tech.Irrigation);
        Check(known.M.Move(-1,0,4), "已有农业科技时派工");
        Advance(known,2);
        Check(known.Pay(0) && !known.CanClaimEventTech(1) && !known.CanClaimEventTech(2) &&
            known.AvailableEvents==0, "已学目标不重复发放");
    }

    static void HousingAndScribes()
    {
        var poor=new Manor();
        poor.Reward(0,-7,15);
        Learn(poor,Tech.Timber,Tech.Lime);
        Check(poor.Gold==5 && poor.Cost(7,true)==6 && !poor.CanBuild(7,true) && !poor.Build(7,true) &&
            poor.Cost(8,false)==5 && poor.CanBuild(8,false) && poor.Build(8,false) && poor.Gold==0 &&
            poor.Cost(8)==6, "按选择而非空地默认用途计价，石灰只减新建住宅");
        poor.Reward(0,6);
        Check(poor.Build(7,true) && poor.Gold==0, "农田仍付 6 金");

        var ch=Estate();
        Learn(ch.M,Tech.Timber);
        Check(ch.AddExternalLand(9) && ch.ClaimReward(1), "晋爵后可升主堡Ⅱ");
        Check(ch.M.Build(5) && !ch.CanClaimEventTech(5) && ch.M.Build(0), "主堡Ⅱ才可请石匠");
        ch=Claim(ch,5);
        var m=ch.M;
        int gold=m.Gold;
        Check(m.Cost(7,false)==6 && m.Cost(1)==8 && m.UpgradeBudget(6,Tech.Stone)==14 && m.Cost(6)==5 &&
            m.Build(6) && m.Cost(6)==9 && !m.Build(6) && m.Gold==gold-5, "工尺只减住宅升级，仍需石砌营造");
        Learn(m,Tech.Lime,Tech.Stone,Tech.Scribes);
        Check(m.Build(6) && m.Gold==gold-14 && m.Build(1) && m.BuildAideWing(1) && m.Move(-1,0,1),
            "住宅Ⅲ实付 9 金，准备天文台Ⅱ与助手");
        Check(m.ScribeBonus==0 && m.ScienceDelta==0 && m.FacilityOutput(1,1)==7 &&
            m.Move(-1,2,1,true) && m.MainWorkers(1)==2 && m.AideBonus(1)==3 &&
            m.ScribeBonus==1 && m.ScienceDelta==12, "学士抄本每栋一次，不参与助手加成");
        int points=m.Science;
        ch.EndMonth();
        Check(m.Science==points+12 && Reload(ch).M.ScienceDelta==12 && m.Move(1,2,-1,true) &&
            m.ScienceDelta==0, "抄本实际入账、读档、撤空");
    }

    static void Winter()
    {
        var ch=Estate();
        ch.M.Arrive(6);
        Learn(ch.M,Tech.Fields,Tech.Granary,Tech.Irrigation);
        Check(ch.M.Build(4) && ch.M.Move(-1,0,4) && ch.M.Move(-1,1,4), "两个农田主岗");
        Advance(ch,6);
        Check(!ch.CanClaimEventTech(4), "初雪前不可学储粮");
        ch.EndMonth();
        ch=Claim(ch,4);
        var m=ch.M;
        Check(m.SnowSaved==0 && m.Rations==19, "十月无雪窖减免");
        ch.EndMonth();
        var paid=Reload(ch);
        Check(paid.Pay(1) && Reload(paid).M.WinterPassed && !paid.M.Research(Tech.WinterSeed),
            "赈济后不能再购买当年霜损科技");
        var expired=Reload(ch);
        Advance(expired,10);
        Check(expired.M.WinterPassed && !expired.M.Research(Tech.WinterSeed), "逾期结束也关闭耐寒麦种");
        int forecast=ch.ProjectedFood;
        Check(ch.WinterLoss==4 && m.Research(Tech.WinterSeed) && ch.WinterSaved==4 &&
            ch.WinterLoss==0 && ch.ProjectedFood==forecast+4, "每岗只抵实际 2 粮霜损，不能净增产");
        ch.EndMonth();
        Check(m.Food==forecast+4 && ch.WinterSaved==4 && ch.Pay(0) && ch.WinterSaved==0, "实收与抵损预测一致，赈济后不再减免");
        foreach (int month in new[]{12,1,2})
        {
            Check(m.Month==month && m.Tents==2 && m.GrainSaved==1 && m.SnowSaved==1 && m.Rations==18,
                $"{month} 月含帐篷人口，先公仓后雪窖，20→19→18");
            int food=ch.ProjectedFood;
            ch.EndMonth();
            Check(m.Food==food, "冬粮预览与结算一致");
        }
        Check(m.Month==3 && m.SnowSaved==0 && m.Rations==19 && !ch.ClaimEventTech(3) && !ch.ClaimEventTech(6),
            "开春恢复，未守住驿站或封两处浅滩前不授科技");
    }

    static void Caravan()
    {
        // 固定三灾路线。既验证连续八月，也要覆盖灾中、通关后的代办。
        var ch=Estate(93);
        Advance(ch,5);
        var basic=Reload(ch);
        int food=ch.M.Food, gold=ch.M.Gold;
        Check(basic.Choose(0) && basic.M.Food==food+12 && basic.M.Gold==gold-6, "原商队 6 金买 12 粮");
        Learn(ch.M,Tech.Market,Tech.Weights,Tech.Scouts,Tech.Escort,Tech.Caravan);
        var sell=Reload(ch);
        Check(sell.Choose(1) && sell.M.Food==food-12 && sell.M.Gold==gold+5, "卖粮无购粮加成");
        for (int year=1; year<=2; year++)
        {
            Advance(ch,5+12*(year-1));
            ch=Reload(ch);
            food=ch.M.Food;
            gold=ch.M.Gold;
            Check(ch.M.Month==8 && ch.M.Year==year && ch.CaravanBonus==1 && ch.Choose(0) &&
                ch.M.Food==food+13 && ch.M.Gold==gold-6 && !ch.Choose(0) && !Reload(ch).Choose(0),
                $"第 {year} 年八月 6 金买 13 粮，只能成交一次");
            if (year==1)
            {
                Advance(ch,8);
                food=ch.M.Food;
                Check(ch.Pay(1) && ch.M.Food==food, "外购赈粮不发额外库存");
            }
        }
        for (int i=0; i<3; i++)
        {
            Advance(ch,29+12*i);
            if (i==2) Check(ch.WorldWon && ch.ContinueFree() && ch.EventId==2, "饥荒结束恰逢八月，进入自由经营后商队仍在");
            var copy=Reload(ch);
            Check(ch.EventId==2 && ch.EndMonth()==copy.EndMonth() && ch.EventId==0 &&
                ch.M.Food==copy.M.Food && ch.M.Gold==copy.M.Gold && ch.Capture().DecisionDraws==i+1,
                "商队代办按年抽取，读档不重抽");
            ch=Reload(ch);
        }
        Check(ch.FreePlay, "三灾结束后商队仍运作");
    }
}
