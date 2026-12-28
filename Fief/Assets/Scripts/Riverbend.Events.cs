using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        void Ledger()
        {
            Head(R(396,116,808,677),"月度账本",Date+"    /    主堡");
            for(int i=0;i<3;i++)
            {
                int n=i==0?M.Food:i==1?M.Gold:M.Science;
                int delta=i==0?FoodNet:i==1?GoldNet:M.ScienceDelta;
                float y=234+76*i;
                Fill(R(430,y,740,67),C(0x203630));
                Icon(i,463,y+33,1,gold);
                Label(R(498,y+10,138,47),i==0?"粮食":i==1?"金币":"科技点",22,ivory);
                Label(R(606,y+10,150,47),"现有  "+n,19,muted);
                Label(R(773,y+10,148,47),"净计  "+Signed(delta),19,delta<0?coral:mint);
                Label(R(938,y+10,201,47),"月末  "+(n+delta),23,n+delta<0?coral:gold,Right);
            }
            string food=$"田产 {M.Harvest}  +  闲人自给 {M.Idle}  −  口粮 {M.Rations}  −  灾损 {M.FoodDelta-FoodNet}";
            string coin=$"经商 {M.Workers(1)*M.Yield(3)}  +  庄租 1  −  军费 {M.Upkeep}  −  灾损 {M.GoldDelta-GoldNet}";
            Label(R(432,468,740,78),food+"\n"+coin,20,ivory);
            string status=(M.FoodShort?$"缺粮：停增长，恢复 {M.FoodRecovery}/2":"粮食正常")+
                "     /     "+(M.GoldShort?$"缺金：停补兵，恢复 {M.GoldRecovery}/2":"金币正常");
            Label(R(432,552,740,39),status,18,M.GoldShort||M.FoodShort?coral:mint);
            Label(R(432,592,737,75),"已付费用不重复计算。预览不含待答复的来信。负数会结转，连续两个\n月末不为负，下一月才解除对应惩罚。",17,muted);
            Divide(431,677,739);
            if(Button(R(432,703,214,53),"调配人手")) Show(Page.People);
            if(Button(R(658,703,214,53),"查看军费")) Show(Page.Army);
            if(Button(R(886,703,282,53),"结束本月",true)) RequestClose();
        }
        int introStep = -1;
        Rect IntroFocus() => introStep == 1 ? R(300,105,510,295) : introStep == 2 ? R(590,405,700,345) : R(1433,101,140,51);
        void Introduction()
        {
            if (introStep == 0) { var matrix=GUI.matrix; int oldTab=tab; bool oldBlock=block; tab=1; block=true; GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(-195,20,0),Quaternion.identity,new Vector3(.78f,.78f,1)); People(); GUI.matrix=matrix; tab=oldTab; block=oldBlock; }
            if (introStep == 1 || introStep == 2 || introStep == 3) { Rect focus = IntroFocus(); Stroke(focus,C(0xe1b969,220)); Stroke(R(focus.x+3,focus.y+3,focus.width-6,focus.height-6),C(0xe1b969,110)); }
            Rect card=introStep==0?R(840,190,650,445):introStep==1?R(915,480,600,295):introStep==2?R(70,110,540,325):introStep==3?R(790,205,610,350):R(475,225,650,360);
            Panel(card);
            Label(R(card.x+32,card.y+24,card.width-64,42),"老骑士",30,ivory,Left,true);
            Label(R(card.x+32,card.y+68,card.width-64,28),$"领地见闻  ·  {(introStep==4?1:introStep+2)} / 5",18,gold);
            string body=introStep==0?$"大人，请看这份名册。庄园如今有农奴 {M.Count(0)} 人、自由民 {M.Count(1)} 人，还有贵族 {M.Count(2)} 人——我也在其中。\n\n农奴耕作田地；自由民可务农、经商或驻军；贵族还可研究。住房已占 {M.HousingUsed}/{M.HousingCap}。":introStep==1?"大人，先看看城堡这一带。这里是庄园的中心，周围的设施与农区都在同一片领地上。":introStep==2?"再看田地与房舍。住房安置领民，农田供给粮食。若要添置建筑，可在建造点先开垦，再选建；建成后还需安排合适的人手。":"放眼望去，城堡与农区连在一起。您可打开封地全景远眺；回到庄园后，点选地图上的地点便可查看和管理。眼下这些，便是领地的大致情形。";
            if (introStep == 4) body = $"大人，您已接掌{manorName}，是这片封地的新领主。我是留在庄园里的老骑士，今后会在您身边帮衬。\n\n让我先带您看看这里的情形。";
            Label(R(card.x+32,card.y+104,card.width-64,card.height-175),body,22,ivory);
            if (introStep != 4 && Button(R(card.x+32,card.y+card.height-56,142,38),"上一页")) introStep=introStep==0?4:introStep-1;
            if (Button(R(card.x+card.width-174,card.y+card.height-56,142,38),introStep==3?"继续":"下一页",true)) introStep=introStep==4?0:introStep==3?-1:introStep+1;
                    }
                void Decision()
        {
            if (introStep >= 0) { Introduction(); return; }
            bool first=chapter.EventId==1;
            Rect r=R(168,147,613,610);
            Panel(r);
            var strip=R(181,160,587,176);
            GUI.DrawTextureWithTexCoords(strip,first?manor:valley,first?R(0,.108f,.58f,.309f):R(.09f,.36f,.65f,.346f));
            Pic(strip,shade,C(0x081514,214));
            Label(R(207,268,525,53),first?"桥头的叩门声":"远道而来的商队",37,ivory,Left,true,true);
            Label(R(208,351,520,37),Date+"    /    "+(first?"城门来信":"商路来信"),17,gold);
            Label(R(207,396,543,111),first?
                "“大人，让我们留下吧。只要有一块田，\n我们就能养活自己。”\n四名农奴等在桥头，每人每月要吃 2 粮。":
                "山路还未封冻，商队愿做一笔买卖。\n用余粮换钱，还是趁现在储备些冬粮？",21,ivory);
            int space=M.HousingCap-M.HousingUsed;
            Label(R(207,513,539,64),first?$"现有 {space} 个空位。住进帐篷的人不能上岗。\n新住宅与农田各需 6 金。":$"粮仓 {M.Food} 粮     /     金库 {M.Gold} 金",18,muted);
            var options=chapter.Choices;
            float w=first?257:172;
            for(int i=0;i<options.Length;i++)
            {
                if(Button(R(206+i*(w+(first?22:10)),601,w,59),options[i],i==0,chapter.CanChoose(i),chapter.CanChoose(i)?"":"现有库存不足",first?21:17))
                {
                    if (chapter.Choose(i) && !first && i < 2) pending = i == 0 ? Cue.Expense : Cue.Income;
                    Note(chapter.News); Show(Page.None);return;
                }
            }
            if(Hit(R(208,676,531,51),"月底仍未答复，将从可行选项中随机代办"))Close();
            Label(R(208,676,531,51),"稍后处理",18,Over(R(208,676,531,51))?gold:muted,Center);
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
                if(flood) Show(Page.People);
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
            if(chapter.ProjectedFood<0)msg+="\n缺粮会暂停自然增长。";
            if(chapter.ProjectedGold<0)msg+="\n缺金会暂停补兵。";
            Label(R(522,349,556,192),msg,21,ivory);
            if(Button(R(522,574,259,56),eventOpen?"返回处理":"返回调整")) Show(eventOpen?Page.Decision:Page.None);
            if(Button(R(797,574,281,56),eventOpen?"代办并结算":"仍然结算",true)) Settle();
        }
        void Report()
        {
            Head(R(408,117,784,664),"岁末手记",""+manorName+"    /    初春至岁末");
            Label(R(445,237,709,68),chapter.ShortMonths==0?"整整十个月，账本上一次赤字也没有。":$"十个月里，有 {chapter.ShortMonths} 次月末出现赤字。",26,gold,Center,true);
            string[] name={"领民","库存","建设","河堤","严冬"};
            string[] detail={$"7 人  →  {M.Population} 人     ·     {M.Tents} 人等房",$"{M.Food} 粮     /     {M.Gold} 金     /     {M.Science} 科技点",
                $"建造与升级共 {chapter.Built} 次",chapter.RiverResult,chapter.WinterResult};
            for(int i=0;i<5;i++)
            {
                float y=310+56*i; Fill(R(445,y,710,50),C(0x213831));
                Label(R(466,y,129,50),name[i],18,muted);
                Label(R(614,y,516,50),detail[i],20,ivory,Right);
            }
            Label(R(445,598,710,66),"试玩章节到此结束。可留下继续经营，也可重开，对比另一种安排。",18,muted,Center);
            if(Button(R(445,689,332,55),"重新开始"))StartGame();
            if(Button(R(797,689,358,55),"继续经营",true))Close();
        }
    bool returningToMenu;
        void Pause()
        {
            Head(R(548,164,504,581),""+manorName+"","封地之上    /    试玩 0.1");
            if(Button(R(585,293,430,59),"返回庄园",true))Close();
            if(Button(R(585,369,430,59),"玩法说明"))Show(Page.Help);
            if(Button(R(585,445,430,59),"重新开始")) { returningToMenu = false; Show(Page.Reset); }
            if(Button(R(585,521,207,59),"返回主菜单")) { returningToMenu = true; Show(Page.Reset); }
            if(Button(R(808,521,207,59),"退出试玩")) Quit();
            AudioButtons(585,599,430);
            Label(R(585,650,430,72),"本版暂不存档，退出后进度不保留。\n试玩数值与事件不代表正式规则。",17,muted,Center);
        }
        void ResetPrompt()
        {
            if (returningToMenu) { MenuPrompt(); return; }
            Head(R(506,277,588,334),"要重新开始吗？",""+manorName+"    /    重新开始");
            Label(R(547,401,518,85),"本局的建设、库存和事件进度都将清空。",20,ivory);
            if(Button(R(546,516,237,55),"保留本局"))Close();
            if(Button(R(798,516,259,55),"重新开始",true))StartGame();
        }
        void MenuPrompt() { Head(R(505,277,588,334),"返回主菜单？",""+manorName+" / 返回主菜单"); Label(R(547,401,518,85),"本局进度不会保存。",20,ivory); if(Button(R(546,516,237,55),"返回游戏")) { returningToMenu = false; Show(Page.None); } if(Button(R(798,516,250,55),"返回主菜单",true)) { returningToMenu = false; naming = false; cover = true; Show(Page.None); } }
        void Help()
        {
            Head(R(403,116,794,668),"庄园手册","三月  —  十二月   /   经营试玩");
            string[] titles={"先安家，再生产","调配人手","积累科技","防备灾害","操作"};
            string[] tips={
                "点击地图上的空地。住宅安置领民，农田提供岗位。\n住房不够的人暂居帐篷，仍会消耗口粮。",
                "点人口调整岗位。手动撤下的人不会自动补岗，\n想一起安排闲人，可点「一键分配」。",
                "从交易所撤回老骑士，让他去天文台研究。\n掌握技术后，仍须在建筑旁支付升级费用。",
                "备好人手修堤，留些粮食过冬。负数会结转。\n十二月结算后，可以回顾十个月的得失。",
                "拖动平移，滚轮缩放，Home 复位。右键或 Esc 返回。\nP 调配岗位，B 查账，T 研究，回车结束本月。"};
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
