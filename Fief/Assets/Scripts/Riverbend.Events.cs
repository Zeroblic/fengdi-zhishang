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
            "上游的雨还没停。请留几个人随时上堤抢修。要是田里实在抽不出人，也得留些金币雇工。");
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
            int flood=M.FoodDelta-FoodNet-chapter.RaidLoss-chapter.WinterLoss;
            string sources=M.Harvest>0?$"农田收获 {M.Harvest} 粮":"农田暂无收成";
            if(self>0) sources+=$"，闲人自给 {self} 粮";
            string uses=$"口粮 {M.Rations} 粮";
            if(M.GrainSaved>0) uses+=$"（公仓已省 {M.GrainSaved}）";
            if(flood>0) uses+=$"，决口损失 {flood} 粮";
            if(chapter.WinterLoss>0) uses+=$"，霜冻减产 {chapter.WinterLoss} 粮";
            if(chapter.RaidLoss>0) uses+=$"，贼寇劫走 {chapter.RaidLoss} 粮";
            return sources+"。\n"+uses+"。";
        }

        string GoldDetails()
        {
            int trade=M.TradeIncome, overdue=M.GoldDelta-GoldNet;
            string income=M.TradeBonus>0?$"经商 {trade} 金（含衡准 +1），":trade>0?$"经商赚得 {trade} 金，":"";
            if(M.AideBonus(3)>0) income=$"经商 {trade} 金（助手 +{M.AideBonus(3)}"+(M.TradeBonus>0?"、衡准 +1":"")+"），";
            string costs=M.Upkeep>0?$"在册 {M.Roster} 人，军费 {M.Upkeep} 金":"本月无需支付军费";
            if(overdue>0) costs+=$"，赈济逾期损失 {overdue} 金";
            return income+$"收取庄租 {TrialBalance.Rent} 金。\n"+costs+"。";
        }

        void Ledger()
        {
            Head(R(396,116,808,677),"月度账本",Date+"    /    主堡");
            for(int i=0;i<3;i++)
            {
                int n=i==0?M.Food:i==1?M.Gold:M.Science;
                int delta=i==0?FoodNet:i==1?GoldNet:M.ScienceDelta;
                string detail=i==0?GrainDetails():i==1?GoldDetails():
                    M.Workers(2)==0?(M.Aides(1)>0?"天文台缺少贵族，助手暂不产生科技点。":"天文台暂无人研究。"):
                    $"天文台 {M.MainWorkers(1)} 名贵族，科技 +{M.ScienceDelta} 点"+(M.Aides(1)>0?$"（含助手 +{M.AideBonus(1)}）。":"。");
                float y=235+128*i;
                Fill(R(430,y,740,118),C(0x203630));
                Icon(i,463,y+59,1,gold);
                Label(R(498,y,105,118),i==0?"粮食":i==1?"金币":"科技点",22,ivory);
                Label(R(603,y,126,118),"现有  "+n,19,n<0?coral:muted);
                Fill(R(722,y+19,1,80),rule);
                Label(R(747,y+10,403,38),"本月净收入   "+Signed(delta),21,delta<0?coral:mint);
                Label(R(747,y+46,408,61),detail,17,muted);
            }
            string status=(M.FoodShort?$"缺粮：战力下降，恢复 {M.FoodRecovery}/2":"粮食正常")+
                "     /     "+(M.GoldShort?$"缺金：停补兵，恢复 {M.GoldRecovery}/2":"金币正常");
            Label(R(432,619,740,39),status,18,M.GoldShort||M.FoodShort?coral:mint);
            Divide(431,677,739);
            if(Button(R(432,703,214,53),"回地图派工")) Close();
            if(Button(R(658,703,214,53),"查看军费")) Show(Page.Army);
            if(Button(R(886,703,282,53),"结束本月",true)) RequestClose();
        }
        void Introduction()
        {
            Head(R(401,165,798,522),"春耕与人手",manorName+"   /   老骑士");
            Label(R(446,282,704,95),$"大人，庄里有 {M.Count(0)} 名农奴、{M.Count(1)} 名自由民，另有 {M.Count(2)} 名贵族。把农奴卡拖到亮起的农田上，这个月就能收粮。",23,ivory);
            Divide(447,397,703);
            Label(R(446,407,704,105),$"想多开一块田？花 {M.SerfPrice} 粮就能再买一名农奴。庄里人越多，买人就越贵。新来的人也要吃饭，先给他备好住处和岗位。",21,gold);
            Label(R(447,520,703,59),"等庄里站稳脚跟，按 Q 查看行军图。收复外围九片领土，统一封地。",18,muted);
            if(Button(R(639,594,322,56),"回庄安排春耕",true)) Close();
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
            Label(R(207,513,539,64),$"粮仓 {M.Food} 粮     /     金库 {M.Gold} 金",18,muted);
            var options=chapter.Choices;
            for(int i=0;i<options.Length;i++)
            {
                if(Button(R(206+i*182,601,172,59),options[i],i==0,chapter.CanChoose(i),chapter.CanChoose(i)?"":"现有库存不足",17))
                {
                    if (chapter.Choose(i) && i < 2) pending = i == 0 ? Cue.Expense : Cue.Income;
                    Note(chapter.News); Show(Page.None);return;
                }
            }
            if(Hit(R(208,676,531,51),"月底仍未答复，将从可行选项中随机代办"))Close();
            Label(R(208,676,531,51),"稍后处理",18,Over(R(208,676,531,51))?gold:muted,Center);
        }
        void Camp()
        {
            if (campId!=District.East || M.Owns(campId)) { DistrictIntel(District.At(campId)); return; }
            Head(R(432,176,736,540),chapter.Threat?"贼寇拦下了运粮车":"东岸林间的炊烟","管家来报   /   东岸贼寇营地");
            if (chapter.Threat)
                Label(R(470,292,660,80),$"负面效果：每月粮食-{chapter.RaidLoss}",22,C(0xff554c));
            else
                Label(R(470,292,660,80),"大人，东岸有一群贼寇扎营，暂未出动。可提前练兵。",22,ivory);
            Label(R(470,383,660,48),$"敌军{chapter.Estimate}    /    可战 {M.Troops} 人    /    {ReinforcementForecast}",19,gold);
            string hint=M.MainWorkers(2)>0?"兵营已有人练兵。":
                M.Available(3)>0?"把底部的自由民或贵族卡拖到兵营，就能练兵。":
                "从有人工作的建筑，把自由民或贵族直接拖到兵营。";
            FieldBrief(District.At(District.East),433);
            Label(R(470,511,490,69),hint,19,ivory);
            Label(R(960,511,168,69),"建造点   1 处",18,muted,Right);
            Divide(470,582,658);
            if(Button(R(470,612,190,57),"稍后处理")) Close();
            if(Button(R(680,612,208,57),"定位兵营",false))
            { Show(Page.None); FocusSite(2); Note(hint); }
            if(Button(R(908,612,220,57),"出征布阵",true)) Deploy();
        }
        void Danger()
        {
            bool flood=chapter.Crisis==1;
            Head(R(460,168,680,566),flood?"河堤决口":"严冬封路",$"领地急报   /   含本月还剩 {chapter.Left} 个月");
            Label(R(496,292,605,118),flood?
                "河水冲垮了西堤。可以出钱雇人加固，也可留出人手。每到月底，一名已入住的闲人能修一人月，仍有自给粮。":
                "霜冻损坏田里的作物，山村派人来求粮。每名农夫每月少产 1 粮。现在赈济，本月就能免除减产。",22,ivory);
            string msg=flood?$"已修 {chapter.Labor} / 4 人月，本月另有 {M.Idle} 名闲人。":$"粮仓 {M.Food} 粮    /    金库 {M.Gold} 金    /    本月减产 {chapter.WinterLoss} 粮";
            Label(R(496,417,612,52),msg,20,gold);
            if(flood)Bar(497,479,604,(chapter.Labor+M.Idle)/4f,mint);
            Label(R(496,497,609,54),flood?"到期不足 4 人月，会一次损失 12 粮。":"到期未能赈济，将损失 18 金。",19,coral);
            if(Button(R(496,577,295,58),flood?"花 6 金修堤":"交付 30 粮",true,chapter.CanPay(0),chapter.CanPay(0)?"":"库存不足"))
            {if(chapter.Pay(0) && flood) pending=Cue.Expense; Note(chapter.News); Show(Page.None);return;}
            if(Button(R(808,577,295,58),flood?"调配闲人":"花 18 金外购",false,flood||chapter.CanPay(1),""))
            {
                if(flood) { Close(); Note("右键建筑撤回人手，月末每名闲人可修一人月"); }
                else {if(chapter.Pay(1)) pending=Cue.Expense; Note(chapter.News);Show(Page.None);}
                return;
            }
            if(Button(R(497,651,606,46),"先回庄园"))Close();
        }
        void Confirm()
        {
            bool eventOpen=chapter.EventId>0;
            Head(R(486,232,628,439),"确认结束本月",Date);
            string msg=eventOpen ? "尚有来信未答复。确认后将随机执行当时可行的选项，实际收支可能改变。\n" : "";
            msg+=$"当前预计月底：{chapter.ProjectedFood} 粮、{chapter.ProjectedGold} 金。";
            if(chapter.ProjectedFood<0)msg+="\n缺粮会降低战斗力。";
            if(chapter.ProjectedGold<0)msg+=M.Wounded>0?"\n缺金停招新兵，伤兵仍会归队。":"\n缺金会暂停招新。";
            Label(R(522,349,556,192),msg,21,ivory);
            if(Button(R(522,574,259,56),eventOpen?"返回处理":"返回调整")) Show(eventOpen?Page.Decision:Page.None);
            if(Button(R(797,574,281,56),eventOpen?"代办并结算":"仍然结算",true)) Settle();
        }
        void Report()
        {
            Head(R(408,117,784,664),"岁末手记",""+manorName+"    /    初春至岁末");
            Label(R(445,237,709,68),chapter.ShortMonths==0?"整整十个月，账本上一次赤字也没有。":$"十个月里，有 {chapter.ShortMonths} 次月末出现赤字。",26,gold,Center,true);
            string[] name={"领民","库存","主线","河堤","严冬"};
            string[] detail={$"全庄 {M.Population} 人     ·     {M.Tents} 人等房",$"{M.Food} 粮     /     {M.Gold} 金     /     {M.Science} 科技点",
                $"统一完整领土   {chapter.TerritoryGain}/9   ·   威望 +{chapter.Prestige}    建设 {chapter.Built} 次",chapter.RiverResult,chapter.WinterResult};
            for(int i=0;i<5;i++)
            {
                float y=310+56*i; Fill(R(445,y,710,50),C(0x213831));
                Label(R(466,y,129,50),name[i],18,muted);
                Label(R(614,y,516,50),detail[i],20,ivory,Right);
            }
            Label(R(445,598,710,66),"岁末不结束主线。继续经营，已收复的领土仍归你所有。",18,muted,Center);
            if(Button(R(445,689,332,55),"重新开始"))StartGame();
            if(Button(R(797,689,358,55),"继续经营",true))Close();
        }
    bool returningToMenu;
        void Pause()
        {
            Head(R(548,164,504,581),""+manorName+"","封地之上    /    试玩 0.1");
            if(Button(R(585,285,430,51),"返回庄园",true))Close();
            if(Button(R(585,345,208,51),"保存游戏")) OpenFiles(true);
            if(Button(R(807,345,208,51),"读取存档")) OpenFiles(false);
            if(Button(R(585,405,208,51),"玩法说明"))Show(Page.Help);
            if(Button(R(807,405,208,51),"重新开始")) { returningToMenu = false; Show(Page.Reset); }
            if(Button(R(585,465,208,51),"返回主菜单")) { returningToMenu = true; Show(Page.Reset); }
            if(Button(R(807,465,208,51),"退出试玩")) Show(Page.QuitCheck);
            AudioButtons(585,539,430);
            Label(R(585,614,430,91),saveWarning!=""?saveWarning+"\n请尝试手动保存。":"每月结算后自动保存。\n本月操作请在退出前手动保存。",17,saveWarning!=""?coral:muted,Center);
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
            Head(R(403,116,794,668),"庄园手册","三月  —  十二月   /   经营试玩");
            string[] titles={"先安家，再生产","调配人手","积累科技","东岸贼寇","操作"};
            string[] tips={
                "花粮购买农奴，人口越多粮价越高。人口不随月份增加。\n等房的人也要吃粮，入住后才能派工。",
                "拖底部卡片到建筑，Shift 填满本栋。右键建筑撤回一人。\n从建筑直接拖走换岗，两种人同楼时点开选择。",
                "派贵族到天文台，按 T 查看经济与军事科技。\n建筑升级需另付金币。三处设施可建助手所，派农奴增效。",
                "开局无兵，拖自由民或贵族到兵营。四月起贼寇劫粮。\n按 Q 查主线，点相邻据点出征。1 / 2 / 3 换招，长按撤退。",
                "滚轮缩放：1 倍纹章，1.5 倍地名，2 倍岗位，4 倍近景。\n拖动平移，Home 复位。P 名册，B 查账，T 研究，回车月结。"};
            for(int i=0;i<5;i++)
            {
                float y=231+90*i;
                Label(R(441,y,187,72),titles[i],20,gold);
                Label(R(617,y,546,72),tips[i],18,ivory);
                if(i<4) Fill(R(440,y+80,719,1),rule);
            }
            if(Button(R(619,693,362,54),cover?"返回标题":"知道了",true))Close();
        }
    }
}
