using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // A forecast is a report, not a decision: opening it never resolves an event.
        sealed class Dispatch
        {
            public readonly string Title, Summary, From, Story, Advice;

            public Dispatch(string title, string summary, string from, string story, string advice)
            {
                Title=title; Summary=summary; From=from; Story=story; Advice=advice;
            }
        }
        static readonly Dispatch rain=new Dispatch(
            "上游连日暴雨","堤岸渗水，留些金币或人手","西堤巡守",
            "大人，昨夜我在西堤打了根木桩，记下水位。今早去看，河水已经没过了桩顶。堤脚那片草地上，有几处正往外冒浑水。",
            "上游的雨还没停。若是决口，得派人上堤抢修。要是田里实在抽不出人，也得留些金币雇工。");
        static readonly Dispatch snow=new Dispatch(
            "北路初雪","车队迟迟未到，先备好冬粮","粮仓管事",
            "大人，北边落了头一场雪。说好昨日进庄的运粮车，到今早也没见踪影。刚从山口回来的马夫说，坡道已经结了冰，满载的车根本爬不上来。",
            "我担心大雪一封山，山里的村子就得来借粮。先把庄里的冬粮留足吧。若有余钱，也好去别处购粮救急。");
        Dispatch CurrentPrelude => chapter.Turn switch { 1=>rain, 7=>snow, _=>null };

        void Prelude()
        {
            var letter=CurrentPrelude;
            Head(R(411,185,778,530),letter.Title,Date+"    /    "+letter.From+"来报");
            Label(R(456,302,688,154),letter.Story,24,ivory);
            Divide(456,467,688);
            Label(R(456,481,688,116),letter.Advice,21,gold);
            if(Button(R(648,623,304,55),"知道了",true)) Close();
        }

        string GrainDetails()
        {
            int self=M.Idle*TrialBalance.IdleFood;
            int flood=M.FoodDelta-FoodNet-chapter.RaidLoss-chapter.WinterLoss-chapter.WorldFoodLoss;
            string sources=M.Harvest>0?$"农田收获 {M.Harvest} 粮":"农田暂无收成";
            if(self>0) sources+=$"，闲人自给 {self} 粮";
            string uses=$"口粮 {M.Rations} 粮";
            if(M.GrainSaved>0) uses+=$"，公仓省 {M.GrainSaved}";
            if(M.SnowSaved>0) uses+=$"，雪窖省 {M.SnowSaved}";
            string events="";
            if(flood>0) events=$"决口损失 {flood} 粮";
            if(chapter.WinterLoss>0) events+=(events==""?"":"，")+$"霜冻减产 {chapter.WinterLoss} 粮";
            if(chapter.WinterSaved>0) events+=(events==""?"":"，")+$"耐寒麦种抵消霜损 {chapter.WinterSaved} 粮";
            if(chapter.WorldFoodLoss>0) events+=(events==""?"":"，")+(chapter.World==WorldKind.Famine?"荒年减产":"洪水冲走")+$" {chapter.WorldFoodLoss} 粮";
            if(chapter.RaidLoss>0) events+=(events==""?"":"，")+$"贼寇劫走 {chapter.RaidLoss} 粮";
            return sources+"。\n"+uses+"。"+(events==""?"":"\n"+events+"。");
        }

        string GoldDetails()
        {
            int trade=M.TradeIncome, overdue=M.GoldDelta-GoldNet-chapter.WorldGoldLoss;
            string income=M.TradeBonus>0?$"经商 {trade} 金（含衡准 +1），":trade>0?$"经商赚得 {trade} 金，":"";
            if(M.AideBonus(3)>0) income=$"经商 {trade} 金（助手 +{M.AideBonus(3)}"+(M.TradeBonus>0?"、衡准 +1":"")+"），";
            string costs=M.Upkeep>0?$"在册 {M.Roster} 人，军费 {M.Upkeep} 金":"本月无需支付军费";
            if(M.UpkeepSaved>0) costs+=$"（稽核省 {M.UpkeepSaved} 金）";
            if(overdue>0) costs+=$"。\n赈济逾期损失 {overdue} 金";
            if(chapter.TradeInterrupted) income=$"路阻，货款 {trade} 金实收 {trade-chapter.TradeDamage} 金，";
            if(chapter.FloodGoldDamage>0) costs+=$"。\n商栈受淹损失 {chapter.FloodGoldDamage} 金";
            if(M.CropIncome>0) income+=$"商田 {M.CropIncome} 金，";
            return income+$"收取庄租 {TrialBalance.Rent} 金。\n"+costs+"。";
        }

        string ScienceDetails()
        {
            if(M.MainWorkers(1)==0)
                return M.Aides(1)>0?"天文台缺少贵族，助手暂不产生科技点。":"天文台暂无人研究。";
            string detail=$"天文台 {M.MainWorkers(1)} 名贵族，科技 +{M.ScienceDelta} 点。";
            if(M.Aides(1)>0) detail+=$"\n含助手 +{M.AideBonus(1)} 点";
            if(M.ScribeBonus>0) detail+=(M.Aides(1)>0?"，":"\n含")+$"学士抄本 +{M.ScribeBonus} 点";
            return detail;
        }

        void Ledger()
        {
            Head(R(396,116,808,677),"月度账本",Date+"    /    主堡 "+Manor.Grade(M.Level(0)));
            for(int i=0;i<3;i++)
            {
                int n=i==0?M.Food:i==1?M.Gold:M.Science;
                int delta=i==0?FoodNet:i==1?GoldNet:M.ScienceDelta;
                string detail=i==0?GrainDetails():i==1?GoldDetails():ScienceDetails();
                float y=231+109*i;
                Fill(R(430,y,740,102),C(0x203630));
                Icon(i,463,y+51,1,gold);
                Label(R(498,y,105,102),i==0?"粮食":i==1?"金币":"科技点",22,ivory);
                Label(R(603,y,126,102),"现有  "+n,19,n<0?coral:muted);
                Fill(R(722,y+15,1,72),rule);
                Label(R(747,y+4,403,34),"本月净收入   "+Signed(delta),21,delta<0?coral:mint);
                bool threeLines=detail.LastIndexOf('\n')>detail.IndexOf('\n');
                Label(R(747,y+35,413,66),detail,threeLines?16:17,muted);
            }
            string status=(M.FoodShort?$"缺粮：战力下降，恢复 {M.FoodRecovery}/2":"粮食正常")+
                "     /     "+(M.GoldShort?$"缺金：停招、战力下降，恢复 {M.GoldRecovery}/2":"金币正常");
            Label(R(432,553,740,39),status,18,M.GoldShort||M.FoodShort?coral:mint);
            KeepUpgrade();
            if(Button(R(432,703,214,53),"回地图派工")) Close();
            if(Button(R(658,703,214,53),"查看军费")) Show(Page.Army);
            if(Button(R(886,703,282,53),"结束本月",true)) RequestClose();
        }
        void KeepUpgrade()
        {
            int level=M.Level(0);
            string title="主堡 "+Manor.Grade(level);
            Fill(R(430,598,740,86),C(0x302f22));
            Stroke(R(430,598,740,86),rule);
            Icon(6,463,641,1.12f,gold);
            var action=R(938,613,218,56);
            if(chapter.IsJam)
            {
                Label(R(498,606,429,36),$"{title}   ·   已收复 {M.LandCount}/9",21,gold);
                Label(R(498,641,429,34),JamAwaitingReports?JamAfterWaves:chapter.JamLocked?
                    $"外围禁攻，已击退 {chapter.JamWavesWon}/5 波联军。":"在行军图查看相邻领地和出征路线。",17,muted);
                if(Button(action,chapter.JamLocked?"查看来报  G":"查看行军图  Q")) Show(chapter.JamLocked?Page.World:Page.Frontier);
                return;
            }
            if(level>=Manor.MaxLevel)
            {
                Label(R(498,606,429,36),$"{title}    ·    贵族 {M.Count(2)} 人，{M.Waiting(2)} 人等房",21,gold);
                Label(R(498,641,429,34),"入住后可派往天文台、兵营或交易所。",17,muted);
                Button(action,"已满级",false,false);
                return;
            }
            int free=M.HousingCap-M.HousingUsed, need=TrialBalance.Space[2];
            string next=Manor.Grade(level+1);
            Label(R(498,606,429,36),$"{title} → {next}    ·    {M.Cost(0)} 金    ·    贵族 +1",21,gold);
            string settling=free>=need?"可入住，等候派工":"先住帐篷，暂不能派工";
            Label(R(498,641,429,34),$"住房余 {free}，需 {need}    ·    {settling}",17,free>=need?mint:coral);
            if(chapter.Rank<level)
            {
                if(Button(action,M.BuildReason(0)+"  ›",false,true,"查看爵位和威望条件",18))
                    Show(Page.Titles);
                return;
            }
            bool ready=M.CanBuild(0);
            if(Button(action,ready?"升级主堡":M.BuildReason(0),ready,ready,
                $"新贵族每月需 {TrialBalance.Ration} 粮，住帐篷也消耗口粮") && M.Build(0))
            {
                pending=Cue.Upgrade;
                changedSite=0; changedAt=Now;
                Show(Page.None);
                if(InGrove) zoom=Mathf.Max(4,zoom);
                FocusSite(0);
                Feedback();
            }
        }
        // 一次开局的操作提示，不写进存档，也不代替玩家派工。
        enum SpringStep { Off, Zoom, Pan, Assign, Study, Aides }
        SpringStep lesson;
        int FarmRank => M.SiteWorkers(-1,0)>0 ? 0 : 1;
        bool CanTeachFarm => chapter.Turn==0 && M.SiteWorkers(4)==0 && M.Available(0)>0;

        void Introduction()
        {
            Head(R(401,197,798,490),"春耕第一课",manorName+"   /   老骑士");
            Label(R(446,317,704,55),"大人，先找一找庄园里的普通田，派一名领民去耕种。",23,ivory);
            Label(R(446,393,135,43),"移动视野",21,gold);
            Label(R(583,393,565,43),"向上滚动滚轮拉近，按住鼠标左键拖动地图空白处。",20,ivory);
            Label(R(446,449,135,43),"派人上岗",21,gold);
            Label(R(583,449,565,43),$"把底部的{ranks[FarmRank]}卡拖到普通田，松开左键。",20,ivory);
            Divide(447,514,703);
            Label(R(447,525,703,44),chapter.IsJam?"天文台、兵营和交易所可建助手所。主岗有人时，派农奴帮工就能增产。":
                "按 Home 回到全景。右上角的「？」可以随时查阅庄园手册。",18,muted,Center);
            if(Button(R(639,594,322,56),"跟着做",true))
            {
                Close();
                lesson=zoom>1 ? SpringStep.Pan : SpringStep.Zoom;
            }
            if(Button(R(992,594,155,56),"跳过教学")) Close();
        }

        void SpringTask()
        {
            Rect r=R(28,112,303,91);
            Fill(r,C(0x0e211f,243)); Stroke(r,brass);
            Fill(R(r.x,r.y,4,r.height),gold);
            string title,action;
            if(lesson==SpringStep.Zoom)
            {
                title="1/3   拉近视野";
                action="在地图上向上滚动滚轮";
            }
            else if(lesson==SpringStep.Pan)
            {
                title="2/3   移动视野";
                action="按住左键，拖动地图空白处";
            }
            else
            {
                title="3/3   拖卡派工";
                string rank=ranks[FarmRank];
                Rect field=MarkerRect(4,SiteTitle(4));
                bool visible=WorkSite(4) && VisibleLabel(DropLabel(4)) && (Tier==MapTier.Detail || VisibleLabel(field));
                if(!visible)
                    action="点击这里，找回普通田  ›";
                else if(Placing && origin<0 && M.MoveReason(origin,heldRank,4)=="")
                    action=picked ? "点击亮起的普通田" : "拖到普通田，松开左键";
                else
                    action=$"把底部{rank}卡拖到普通田";
                if(!Placing && visible && Tier!=MapTier.Detail) Stroke(In(field,-4),gold,2);
            }
            Label(R(46,120,194,37),title,22,gold);
            Label(R(46,157,275,34),action,18,ivory);
            if(Button(R(251,123,66,32),"跳过",false,true,"结束春耕教学",16))
                lesson=SpringStep.Off;
            else if(lesson==SpringStep.Assign && Hit(r,"定位普通田"))
            {
                zoom=LabelZoom;
                FocusSite(4);
            }
        }

        // 春耕后只借用首月的事务卡，不自动打开窗口，不代派人或消费。
        bool TeachNoble => lesson==SpringStep.Study && M.MainWorkers(1)==0 && M.SiteWorkers(-1,2)>0;
        void StudyTask()
        {
            Rect r=R(28,112,303,91);
            bool compare=lesson==SpringStep.Aides;
            bool locate=TeachNoble;
            string title=compare?"助手所能增产":locate?"选学 · 天文台":"选学 · 科技树";
            string action=compare?"主岗有人，再派农奴帮工  ›":
                locate?"拖贵族到天文台 · 点此定位  ›":
                M.ScienceDelta==0?"贵族不在岗 · 查看调配方法  ›":$"月底 +{M.ScienceDelta} 点 · 查看科技树  ›";
            Fill(r,C(0x0e211f,Over(r)?255:243)); Stroke(r,brass);
            Fill(R(r.x,r.y,4,r.height),gold);
            Label(R(46,120,194,37),title,22,gold);
            Label(R(46,157,275,34),action,18,Over(r)?gold:ivory);
            if(Button(R(251,123,66,32),"跳过",false,true,"结束教学，仍可在「？」重看",16))
                lesson=SpringStep.Off;
            else if(Hit(r))
            {
                if(compare) Show(Page.Help,(int)HelpTopic.Aides);
                else if(locate) { zoom=LabelZoom; FocusSite(1); }
                else if(M.ScienceDelta==0) Show(Page.Help,(int)HelpTopic.Study);
                else Show(Page.Study);
            }
            if(locate && NamesVisible && !Placing)
            {
                Rect target=MarkerRect(1,SiteTitle(1));
                if(VisibleLabel(target)) Stroke(In(target,-4),gold,2);
            }
        }

        void Decision()
        {
            Rect r=R(168,147,613,610);
            Panel(r);
            var strip=R(181,160,587,176);
            GUI.DrawTextureWithTexCoords(strip,valley,R(.09f,.36f,.65f,.346f));
            Pic(strip,shade,C(0x081514,214));
            Label(R(207,268,525,53),"远道而来的商队",37,ivory,Left,true,true);
            Label(R(208,351,520,37),Date+"    /    商路来信",17,gold);
            Label(R(207,396,543,111),"山路还未封冻，商队愿做一笔买卖。\n用余粮换钱，还是趁现在储备些冬粮？",21,ivory);
            string bonus=chapter.CaravanBonus>0?$"     /     驿站商队：买粮多得 {chapter.CaravanBonus} 粮":"";
            Label(R(207,513,539,64),$"粮仓 {M.Food} 粮     /     金库 {M.Gold} 金"+bonus,18,muted);
            var options=chapter.Choices;
            for(int i=0;i<options.Length;i++)
            {
                if(Button(R(206+i*182,601,172,59),options[i],i==0,chapter.CanChoose(i),chapter.CanChoose(i)?"":"现有库存不足",17))
                {
                    if (chapter.Choose(i) && i < 2) pending = i == 0 ? Cue.Expense : Cue.Income;
                    Note(chapter.News); Show(WorldPending?Page.World:Page.None);return;
                }
            }
            if(Hit(R(208,676,531,51),"月底仍未回信，管家会代为答复"))Close();
            Label(R(208,676,531,51),"稍后决定",18,Over(R(208,676,531,51))?gold:muted,Center);
        }
        void Camp()
        {
            var east=chapter.Region(campId);
            if (campId!=District.East || !chapter.CanAttack(campId)) { DistrictIntel(east); return; }
            Head(R(432,282,736,407),chapter.Threat?"贼寇拦下了运粮车":"东岸林间的炊烟","管家来报   /   东岸贼寇营地");
            Label(R(470,chapter.IsJam?391:407,660,58),chapter.Threat?$"每月粮食 −{chapter.RaidLoss}":"东岸贼寇已扎营，尚未出动。",24,chapter.Threat?coral:ivory);
            int y=chapter.IsJam?440:482;
            Label(R(470,y,462,62),$"敌军{east.Estimate}    /    我军 {M.Troops} 人",22,ivory);
            Label(R(932,y,196,62),$"建造点 {east.Plots} 处",20,muted,Right);
            if(chapter.IsJam)
            {
                ArrivalPreview(R(470,501,658,63),east);
                if(LastExpedition) Label(R(470,531,658,33),SixthLandWarning,18,gold);
            }
            Divide(470,570,658);
            if(Button(R(470,599,318,57),"稍后处理")) Close();
            if(Button(R(810,599,318,57),"出征布阵",true)) Deploy();
        }
        void Danger()
        {
            bool flood=chapter.Crisis==1;
            Head(R(460,168,680,566),flood?"河堤决口":"严冬封路",$"领地急报   /   含本月还剩 {chapter.Left} 个月");
            Label(R(496,292,605,118),flood?
                $"河水冲垮了西堤。派 {Chapter.WorkNeeded} 人做一个月，或派 1 人做两个月。只有在工地过月底才算出工。":
                chapter.WinterLossPerWorker==0?
                "山村派人来求粮。耐寒麦种已抵消霜冻减产，赈济期限不变。":
                $"山村派人来求粮。霜冻使每名农夫每月少产 {chapter.WinterLossPerWorker} 粮，赈济后当月恢复。",22,ivory);
            string msg=flood?$"已修 {chapter.Labor} / {Chapter.WorkNeeded} 人月    /    工地在岗 {M.FordWorkers} 人":$"粮仓 {M.Food} 粮    /    金库 {M.Gold} 金    /    本月减产 {chapter.WinterLoss} 粮";
            Label(R(496,417,612,52),msg,20,gold);
            bool ready=flood && M.FordWorkers==M.FordLimit;
            if(flood)Bar(497,479,604,(float)chapter.Labor/Chapter.WorkNeeded,mint);
            Label(R(496,497,609,54),ready?"本月底可修复，工人随后自动卸下。":
                flood?$"到期未修复，损失 {Chapter.FloodLoss} 粮。":$"到期未赈济，损失 {Chapter.WinterFine} 金。",19,ready?mint:coral);
            if(Button(R(496,577,295,58),flood?$"花 {Chapter.RepairCost} 金修堤":$"交付 {Chapter.ReliefFood} 粮",!flood,chapter.CanPay(0),chapter.CanPay(0)?"":"库存不足"))
            {if(chapter.Pay(0) && flood) pending=Cue.Expense; Note(chapter.News); Show(Page.None);return;}
            if(Button(R(808,577,295,58),flood?"前往河堤工地":$"花 {Chapter.ReliefGold} 金外购",flood,flood||chapter.CanPay(1),""))
            {
                if(flood) OpenFord();
                else {if(chapter.Pay(1)) pending=Cue.Expense; Note(chapter.News);Show(Page.None);}
                return;
            }
            if(Button(R(497,651,606,46),"先回庄园"))Close();
        }
        void Confirm()
        {
            bool eventOpen=chapter.EventId>0 || WorldPending;
            Head(R(486,232,628,439),"确认结束本月",Date);
            string msg=eventOpen ? (WorldPending && chapter.EventId>0?"还有两封来信未回。":"还有一封来信未回。")+
                "若就此结算，管家会代为答复。\n" : "";
            msg+=$"预计月底：{chapter.ProjectedFood} 粮、{chapter.ProjectedGold} 金。";
            if(chapter.ProjectedFood<0)msg+="\n缺粮会降低战斗力。";
            if(chapter.ProjectedGold<0)msg+="\n缺金会削弱战力并停招新兵。"+(M.Wounded>0?"伤兵仍会归队。":"");
            Label(R(522,349,556,192),msg,21,ivory);
            if(Button(R(522,574,259,56),eventOpen?"返回处理":"返回调整")) Show(WorldPending?Page.World:eventOpen?Page.Decision:Page.None);
            if(Button(R(797,574,281,56),eventOpen?"代办并结算":"仍然结算",true)) Settle();
        }
        bool returningToMenu;
        void Pause()
        {
            Head(R(548,164,504,581),manorName,$"封地之上    /    试玩 v{Application.version}");
            if(Button(R(585,285,430,51),"返回庄园",true))Close();
            if(Button(R(585,345,208,51),"保存游戏",false,!worldPractice,worldPractice?"演练不写入存档":"")) OpenFiles(true);
            if(Button(R(807,345,208,51),"读取存档",false,!worldPractice,worldPractice?"请先退出演练":"")) OpenFiles(false);
            if(Button(R(585,405,208,51),"玩法说明"))Show(Page.Help);
            if(Button(R(807,405,208,51),"重新开始",false,!worldPractice)) { returningToMenu = false; Show(Page.Reset); }
            if(Button(R(585,465,208,51),worldPractice?"结束演练":"返回主菜单"))
            {
                if(worldPractice) { LeaveWorldPractice(); return; }
                returningToMenu = true; Show(Page.Reset);
            }
            if(Button(R(807,465,208,51),"退出试玩")) Show(Page.QuitCheck);
            AudioButtons(585,539,430);
            Label(R(585,614,430,91),worldPractice?"局势演练不保存。\n结束演练可重新挑选局势。":saveWarning!=""?saveWarning+"\n请尝试手动保存。":"每月结算后自动保存。\n本月操作请在退出前手动保存。",17,saveWarning!=""?coral:muted,Center);
        }
        void ResetPrompt()
        {
            if (returningToMenu) { MenuPrompt(); return; }
            Head(R(506,277,588,334),"要重新开始吗？",""+manorName+"    /    重新开始");
            Label(R(547,401,518,85),"未保存的操作将丢失，手动存档会保留。",20,ivory);
            if(Button(R(546,516,237,55),"保留本局"))Close();
            if(Button(R(798,516,259,55),"重新开始",true))StartGame();
        }
        void MenuPrompt() { Head(R(505,277,588,334),"返回主菜单？",""+manorName+" / 返回主菜单"); Label(R(547,401,518,85),"未保存的操作将丢失，已有存档会保留。",20,ivory); if(Button(R(546,516,237,55),"返回游戏")) { returningToMenu = false; Show(Page.None); } if(Button(R(798,516,250,55),"返回主菜单",true)) { returningToMenu = false; naming = false; cover = true; Show(Page.None); } }
        enum HelpTopic { Basics, Study, Aides }
        HelpTopic helpTopic;
        static readonly string[] helpTabs={"庄园入门","科技树","助手所"};
        static readonly string[] helpTitles={"先安家，再生产","调配人手","研究与助手","东岸贼寇","操作","驿站来报"};
        static readonly string[] helpTips={
                "花粮购买农奴，人口越多粮价越高。人口不随月份增加。\n等房的人也要吃粮，入住后才能派工。",
                "按住底部领民卡，拖到亮起的建筑松开。Shift 填满本栋。\n点建筑里的「卸下」退回闲人，Shift 卸下同岗同阶。",
                "按 T 看经济和军事科技，派贵族到天文台积攒点数。\n天文台、兵营和交易所能建助手所，派农奴帮工可增产。",
                "开局无兵，拖自由民或贵族到兵营。四月起贼寇劫粮。\n按 Q 查路线，点相邻据点出征。1 / 2 / 3 换招，长按撤退。",
                "滚轮拉近，左键拖动空白处。Home 复位，P 名册，B 账本。\n绿数是当前产量，灰数是空岗增量，锤子表示可建造。",
                "按 G 翻阅已收到的来信。留意信中的线索，等候确报。\n来信多时，点上方信签切换，悬停已结信签可看回报。"};

        void SelectHelp(HelpTopic topic)
        {
            helpTopic=topic;
            if(topic==HelpTopic.Aides && lesson==SpringStep.Aides) lesson=SpringStep.Off;
        }

        void Help()
        {
            Panel(R(300,90,1000,710));
            Label(R(344,109,300,62),"庄园手册",36,ivory,Left,true);
            Label(R(690,117,501,48),cover?"河湾庄园    /    管家札记":Date,18,muted,Right);
            if(X(1228,118)) { Close(); return; }
            for(int i=0;i<helpTabs.Length;i++)
            {
                var topic=(HelpTopic)i;
                var tab=R(344+308*i,185,296,55);
                if(Hit(tab)) SelectHelp(topic);
                bool active=topic==helpTopic;
                Fill(tab,Over(tab)?C(0x385348):active?C(0x293e35):deep);
                if(active) Fill(R(tab.x,tab.yMax-3,tab.width,3),gold);
                Label(tab,helpTabs[i],23,active?gold:ivory,Center);
            }
            if(helpTopic==HelpTopic.Study) StudyHelp();
            else if(helpTopic==HelpTopic.Aides) AideHelp();
            else for(int i=0;i<helpTitles.Length;i++)
            {
                float y=250+71*i;
                Label(R(359,y,210,70),helpTitles[i],21,gold);
                Label(R(577,y,675,70),helpTips[i],20,ivory);
                if(i+1<helpTitles.Length) Fill(R(344,y+70,912,1),rule);
            }
            string back=cover?"返回标题":returnPage==Page.Study?"返回科技树":
                returnPage==Page.Site?"返回"+M.SiteName(selected):returnPage==Page.Pause?"返回菜单":"返回庄园";
            // 入门页沿用原来的中央返回位置；专题页下方为操作链接留位。
            Rect backRect=helpTopic==HelpTopic.Basics ? R(619,697,362,58) : R(344,697,268,58);
            if(Button(backRect,back)) Close();
        }

        // 名册只找人，不替玩家撤岗。工地也可能占用贵族或农奴。
        int AssignedSite(int rank)
        {
            for(int id=1;id<=Manor.Ford;id++) if(M.SiteWorkers(id,rank)>0) return id;
            return -1;
        }

        void HelpSiteLink(Rect r,int id,string caption)
        {
            if(!Button(r,caption+"  ›",false,true,"只查看岗位，不调人或花费金币",19)) return;
            if(id==Manor.Ford) OpenFord();
            else OpenSite(id);
        }

        void StudyHelp()
        {
            int source=cover || M.ScienceDelta>0 || M.SiteWorkers(-1,2)>0 ? -1 : AssignedSite(2);
            string staff=cover?"把底部的贵族卡拖到天文台，月底才会得到科技点。":
                M.ScienceDelta>0?$"现有 {M.Science} 点，天文台每月产 {M.ScienceDelta} 点。不花点数，月底将有 {M.Science+M.ScienceDelta} 点。":
                source>=0?$"天文台缺贵族。可从{M.SiteName(source)}卸下贵族，再拖到天文台。":
                M.SiteWorkers(-1,2)>0?"把底部的贵族卡拖到天文台，月底才会得到科技点。":"贵族要先入住，再到天文台工作。按 P 查看住房。";
            void Step(int i,string title,string tip)
            {
                int y=252+i*97;
                Label(R(358,y,195,95),title,22,gold);
                Label(R(552,y,694,95),tip,20,ivory);
                if(i<2) Fill(R(344,y+96,912,1),rule);
            }
            Step(0,"一   积攒点数",staff+"\n在地图按 T 打开科技树。经济和军事共用同一笔点数。");
            Step(1,"二   规划路线","滚轮向下看更多科技。选卡只看效果，点「查看研究路线」查前置。\n白框是正在查看的科技，金底是已掌握的科技。");
            Step(2,"三   决定投入","先看「事件图鉴」能否免费领取。点「研究」才会花点数。\n解锁建筑后，还要去该建筑花金币升级。互斥路线确认后不能反悔。");

            Fill(R(344,555,912,114),C(0x203630));
            Label(R(364,565,870,42),"路线示例   /   商路护卫需要「集市特许」（经济）和「斥候训练」（军事）",21,gold);
            int? months=M.ResearchMonths(Tech.Escort,M.ScienceDelta);
            string estimate=cover?"前置和目标分开研究。查看路线不会自动研究或扣点。":
                M.Researched(Tech.Escort)?"本局已掌握商路护卫。可回看前置，或换一个研究目标。":
                $"本局未学合计 {M.PathCost(Tech.Escort)} 点   ·   "+(months==null?"派贵族上岗后可估算月数。":
                    months==0?"点数已足够，按顺序研究即可。":$"按当前月产，还需 {months} 次月结。");
            Label(R(364,609,870,43),estimate,20,ivory);
            if(cover) return;
            HelpSiteLink(R(635,697,270,58),source>=0?source:1,source>=0?"查看"+M.SiteName(source):"查看天文台");
            if(Button(R(928,697,328,58),"查看示例路线",true,true,"查看商路护卫，不花科技点"))
            {
                Close();
                if(page!=Page.Study) Show(Page.Study);
                studyEvents=false;
                studyPlan=true;
                studyGoal=studyId=Tech.Escort;
                RevealStudy(studyId);
            }
        }

        void AideHelp()
        {
            Label(R(353,251,900,48),"助手所能提高产量。主岗有人后，点「派入」或拖农奴来帮工。",23,ivory);
            Label(R(353,303,900,42),$"每人加主岗基础产出的 {TrialBalance.AidePercent}%，整栋四舍五入，不放大固定奖励。主岗空了，助手留岗。",19,muted);
            Label(R(353,345,900,38),cover?
                $"每级开一个助手岗，依次花 {string.Join(" / ",TrialBalance.AideCosts)} 金，不能超过主体等级。":
                $"现有 {M.Gold} 金    /    闲置农奴 {M.SiteWorkers(-1,0)} 人    /    每级开一岗，不高于主体等级。",19,gold);
            for(int id=1;id<=3;id++)
            {
                int y=390+(id-1)*96;
                Fill(R(344,y,912,86),C(0x203630));
                Icon(id==1?2:id==2?3:1,378,y+42,.88f,gold);
                Label(R(408,y,114,86),M.SiteName(id),23,ivory,Left,true);
                string worker=id==1?"贵族":"自由民或贵族";
                if(cover)
                {
                    Label(R(540,y,672,86),"主岗派"+worker+"    /    助手提高"+(id==1?"科技点月产":id==2?"兵营训练量":"经商收入"),21,ivory);
                    continue;
                }
                int grade=M.AideLevel(id), staff=M.Aides(id);
                bool main=M.MainWorkers(id)>0, full=staff==Manor.MaxLevel;
                string cost=staff<grade?"已有空岗":full?"助手已满":grade==M.Level(id)?"先升级主体":
                    (grade==0?"建所":"扩建")+$" {M.AideCost(id)} 金";
                // 空楼按补齐一个主岗试算；已有留岗助手时不把它算作新派的人。
                string unit=id==2?"人":OutputUnit(id);
                string output=id==2?"训练 ":"";
                string change;
                if(!main && staff>0)
                    change=$"助手留岗，补 1 个主岗：{output}0 → {SiteIncome(id,1)} {unit} / 月";
                else
                {
                    int extraMain=main?0:1;
                    change=full?$"已满岗 · {output}{SiteIncome(id)} {unit} / 月":
                        (main?"加 1 名助手":$"先派{worker}，再加助手")+
                        $"：{output}{SiteIncome(id,extraMain)} → {SiteIncome(id,extraMain,1)} {unit} / 月";
                }
                Label(R(540,y+5,492,38),change,20,main?mint:ivory);
                Label(R(540,y+43,492,36),$"主岗 {M.MainWorkers(id)} 人    助手 {staff}/{grade}    ·    {cost}",18,muted);
                HelpSiteLink(R(1040,y+18,194,50),id,"查看"+M.SiteName(id));
            }
            if(cover) return;
            int source=M.SiteWorkers(-1,0)>0?-1:AssignedSite(0);
            string hint;
            if(source>=0 && M.JobOf(source)==0)
            {
                int food=M.Yield(source)-FieldPenalty;
                string loss=$"调走 1 人，田里少收 {food} 粮"+(M.IsCashCrop(source)?$"、{TrialBalance.CropGold} 金":"")+"。";
                hint=loss+"\n"+(M.SiteWorkers(-1,1)>0?"可派闲置自由民接手。":"暂无闲置自由民接手。");
            }
            else if(source>=0) hint="可先卸下在岗农奴，原岗会少一人。";
            else hint=M.SiteWorkers(-1,0)>0?"选一栋查看岗位，也可让农奴种田。":"暂无闲置农奴。可按 P 查住房，买人会消耗粮食。";
            Label(R(638,685,source>=0?330:610,80),hint,18,ivory);
            if(source>=0) HelpSiteLink(R(980,697,276,58),source,"找人 · "+M.SiteName(source));
        }
    }
}
