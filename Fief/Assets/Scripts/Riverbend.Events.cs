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
                Label(R(498,641,429,34),chapter.JamLocked?
                    $"外围禁攻，已击退 {chapter.JamWavesWon}/5 波联军。":"收复六地后，余下三地将与外军联合来袭。",17,muted);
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
        enum SpringStep { Off, Zoom, Pan, Assign }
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
            Label(R(447,525,703,44),"按 Home 回到全景。右上角的「？」可以随时查阅庄园手册。",18,muted,Center);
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
                if(LastExpedition) Label(R(470,531,658,33),SixthLandWarning(east),18,gold);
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
        void Help()
        {
            Head(R(403,116,794,668),"庄园手册","河湾庄园    /    管家札记");
            string[] titles={"先安家，再生产","调配人手","积累科技","东岸贼寇","操作","三场局势"};
            string[] tips={
                "花粮购买农奴，人口越多粮价越高。人口不随月份增加。\n等房的人也要吃粮，入住后才能派工。",
                "按住底部领民卡，拖到亮起的建筑松开。Shift 填满本栋。\n点建筑里的「卸下」退回闲人，Shift 卸下同岗同阶。",
                "天文台派贵族，按 T 看科技。按 B 核对每月收支。\n伤兵下月归队，征兵和养兵都要留足军费。",
                "开局无兵，拖自由民或贵族到兵营。四月起贼寇劫粮。\n按 Q 查主线，点相邻据点出征。1 / 2 / 3 换招，长按撤退。",
                "滚轮拉近，左键拖动空白处。Home 复位，P 名册，B 账本。\n绿数是当前产量，灰数是空岗增量，锤子表示可建造。",
                "收复第 1、4 地各来一封信。按 G 查看，两场可同时发生。\n第 6 地后禁攻，备战四个月，连胜五波并解决全部来报。"};
            for(int i=0;i<titles.Length;i++)
            {
                float y=224+76*i;
                Label(R(441,y,187,72),titles[i],20,gold);
                Label(R(617,y,546,72),tips[i],18,ivory);
                if(i+1<titles.Length) Fill(R(440,y+74,719,1),rule);
            }
            if(Button(R(619,693,362,54),cover?"返回标题":"知道了",true))Close();
        }
    }
}
