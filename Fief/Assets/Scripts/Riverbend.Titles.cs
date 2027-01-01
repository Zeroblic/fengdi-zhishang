using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // 只记本次点亮的卡片。实际晋爵、已选封赏和旧臣归属都以当前存档为准。
        Chapter titleOwner;
        int giftRank, giftChoice = -1;
        static readonly string[] giftTypes = { "经济", "军事", "人才" };
        static readonly string[] titleRights =
            { "经营庄园", "主堡Ⅱ · 旧臣来投", "主堡Ⅲ · 领地大集", "优先征募佣兵", "颁布王令" };

        // A menu-only sandbox: use real progression and payouts but never the player's chapter.
        void BeginTitlePractice()
        {
            prePractice=chapter;
            chapter=new Chapter();
            cover=false;
            chapter.AddExternalLand(9);
            Show(Page.Titles);
        }
        void PracticeHeader()
        {
            Fill(R(0,0,W,78),deep);
            Label(R(50,7,760,60),"晋爵演练    /    模拟外征所得，离开不保存",22,gold,Left,true);
            if(chapter.PendingRank==0 && chapter.Rank<NobleTitle.King)
            {
                int next=chapter.Rank+1;
                int land=Mathf.Max(NobleTitle.Size(next)-chapter.RealmSize,
                    (NobleTitle.Prestige(next)-chapter.Prestige+NobleTitle.PrestigePerManor-1)/NobleTitle.PrestigePerManor);
                if(Button(R(894,13,404,51),$"模拟新增 {land} 规模   ·   升{NobleTitle.Name(next)}  ›",true))
                    chapter.AddExternalLand(land);
            }
            else Label(R(811,9,465,58),chapter.PendingRank==0?"四次封赏均已领取":"请先选择一份封赏",21,mint,Right);
            if(Button(R(1320,13,229,51),"结束演练   Esc")) Close();
        }

        void DrawTitles()
        {
            int due = chapter.PendingRank;
            if (titleOwner != chapter || giftRank != due)
            {
                titleOwner = chapter;
                giftRank = due;
                giftChoice = -1;
            }
            Panel(R(184,99,1232,740));
            Crest(257,154,1.05f);
            Label(R(310,115,520,29),due > 0 ? "家 族 荣 耀    /    晋 爵 封 赏" : "家 族 荣 耀    /    爵 位 簿",17,gold);
            Label(R(308,143,575,51),due > 0 ? "晋升"+NobleTitle.Name(due) : "当前爵位 · "+NobleTitle.Name(chapter.Rank),38,ivory,Left,true);
            Divide(220,207,1160);
            if (due > 0) DrawTitleGifts(due);
            else DrawTitleRecord();
        }

        string GiftAmount(int rank, int pick)
        {
            var g = NobleTitle.Gift(rank,pick);
            if (pick == 0) return $"{g.gold} 金币";
            if (pick == 1) return $"{g.soldiers} 名常规兵";
            return g.nobles > 0 ? $"{g.nobles} 贵族 ＋ {g.freemen} 自由民" : $"{g.freemen} 名自由民";
        }

        void DrawTitleGifts(int rank)
        {
            Label(R(798,123,568,64),$"领地规模  {chapter.RealmSize} / {NobleTitle.Size(rank)}     威望  {chapter.Prestige} / {NobleTitle.Prestige(rank)}",22,mint,Right);
            string intro = rank switch
            {
                1 => "解锁主堡Ⅱ，按 B 升级可得 1 名贵族。另有 1 名旧臣可免费接纳。",
                2 => "解锁主堡Ⅲ，按 B 升级可得 1 名贵族。",
                _ => $"本次晋升{NobleTitle.Name(rank)}，请从以下三份封赏中选一份。"
            };
            Label(R(222,221,1156,50),intro,23,ivory,Center);
            for (int pick=0; pick<3; pick++) DrawGiftCard(rank,pick);

            int more = chapter.Rank-rank;
            string next = more > 0 ? $"    ·    此后还有 {more} 次晋爵封赏" : "";
            Label(R(230,664,1140,41),"三选一，确认后不能更换"+next,20,muted,Center);
            bool chosen = giftChoice >= 0;
            string confirm = chosen ? "领取 · "+NobleTitle.Gift(rank,giftChoice).name : "请先选择一份封赏";
            if (Button(R(635,720,330,63),confirm,true,chosen,"",23) && chapter.ClaimReward(rank,giftChoice))
            {
                pending = Cue.Income;
                giftChoice = -1;
            }
        }

        void DrawGiftCard(int rank,int pick)
        {
            var gift = NobleTitle.Gift(rank,pick);
            float x = 220+400*pick;
            Rect card = R(x,289,360,353);
            if (Hit(card)) giftChoice = pick;
            bool selectedGift = giftChoice == pick;
            bool focus = selectedGift || Over(card);
            Color accent = pick==0 ? gold : pick==1 ? C(0xb1cee1) : mint;
            Fill(card,selectedGift?C(0x31493b):focus?C(0x223c35):C(0x182e2b));
            Stroke(card,focus?gold:rule,selectedGift?2.4f:1.4f);
            if (selectedGift) Stroke(In(card,5),rule);
            Icon(pick==0?1:pick==1?3:4,x+42,332,1.18f,accent);
            Label(R(x+77,309,108,45),giftTypes[pick],21,accent);
            Label(R(x+147,309,186,45),gift.name,22,ivory,Right);
            Label(R(x+10,363,340,60),GiftAmount(rank,pick),32,ivory,Center,true);
            Divide(x+29,436,302);
            string a,b,c;
            bool caution = false;
            if (pick==0)
            {
                a = $"金库   {M.Gold}  →  {M.Gold+gift.gold} 金";
                b = "立即入库，可以自由支配";
                c = $"预计月末 {chapter.ProjectedGold+gift.gold} 金";
                caution = chapter.ProjectedGold + gift.gold < 0;
            }
            else if (pick==1)
            {
                int count = M.Roster + gift.soldiers;
                a = $"可战   {M.Troops}  →  {M.Troops+gift.soldiers} 人";
                b = $"月军费   {M.Upkeep}  →  {M.UpkeepFor(count)} 金";
                caution = count > M.TroopCap;
                c = caution ? $"在册 {count} 人，超编 {count-M.TroopCap} 人" : $"在册 {count} 人，容量 {M.TroopCap}";
            }
            else
            {
                int room = gift.nobles*TrialBalance.Space[2]+gift.freemen*TrialBalance.Space[1];
                int lack = M.HousingNeeded+room-M.HousingCap;
                a = $"需 {room} 住房，现空 {M.HousingCap-M.HousingUsed}";
                b = $"每月基本口粮 +{(gift.nobles+gift.freemen)*TrialBalance.Ration} 粮";
                caution = lack > 0;
                c = caution ? $"全庄还缺 {lack} 住房，有人等房" : "入住后由你派工";
            }
            Label(R(x+13,453,334,36),a,21,ivory,Center);
            Label(R(x+13,493,334,36),b,19,muted,Center);
            Label(R(x+13,533,334,36),c,19,caution?coral:muted,Center);
            Fill(R(x+13,583,334,46),selectedGift?gold:focus?C(0x37544b):ink);
            Label(R(x+13,583,334,46),selectedGift?"已选中":"选择"+giftTypes[pick]+"封赏",20,selectedGift?deep:focus?gold:ivory,Center);
        }

        void DrawTitleRecord()
        {
            if (X(1339,122)) { Close(); return; }
            if (chapter.IsJam)
            {
                Label(R(785,119,520,73),"下一爵位   ·   子爵",25,gold,Right);
                DrawTitleMeter(226,"收复领土",M.LandCount,District.Count,
                    chapter.JamLocked?"已停止主动出征。":"按 Q 查看行军图与相邻领地。",false);
                if(chapter.JamLocked)
                    DrawTitleMeter(824,"击退联军",chapter.JamWavesWon,5,JamAwaitingReports?"已击退外军中军。":
                        $"备战余 {chapter.JamMonthsLeft(3)} 个月，按 G 查看军情。",false);
                else
                    DrawTitleMeter(824,"在册兵力",M.Roster,M.TroopCap,$"可战 {M.Troops} 人    ·    养伤 {M.Wounded} 人",false);
                int letters=JamLetterCount;
                if (letters==0)
                    Label(R(222,438,1156,77),"驿站平安，尚无来报。",22,muted,Center);
                for (int stage=1;stage<=letters;stage++)
                {
                    bool active=chapter.JamStageOpen(stage);
                    string detail=!active?chapter.WorldHistory(stage):stage==2 && chapter.JamInterceptWindow?
                        "前锋落单，仅本月可截击。":"按 G 翻阅来报。";
                    float y=355+(3-letters)*43+(stage-1)*86;
                    Fill(R(222,y,1156,77),C(0x1c332e));
                    Label(R(249,y,205,77),chapter.JamPublicLabel(stage),22,gold);
                    Label(R(478,y,680,77),detail,20,ivory);
                    Label(R(1174,y,167,77),active?"处置中":"已解决",22,active?gold:mint,Right);
                }
                Divide(222,641,1156);
                Label(R(239,657,903,45),chapter.JamLocked?JamCampaignGoal:
                    "收复家族失地，让河湾九区重归一统。",22,ivory);
                Label(R(239,706,903,41),$"现有威望 {chapter.Prestige}   ·   九区统一后，本次旅程结束。",19,muted);
                if (Button(R(1152,683,197,55),"返回",true)) Close();
                return;
            }
            int rank = chapter.Rank, goal = Mathf.Min(NobleTitle.King,rank+1);
            Label(R(785,119,520,73),rank==NobleTitle.King?"已达最高爵位":"下一爵位   ·   "+NobleTitle.Name(goal),25,gold,Right);
            string territory = $"主庄园 1    外围 {chapter.TerritoryGain}    外征 {chapter.ExternalSize}";
            string income = rank==NobleTitle.King ? "称王不等于通关" : chapter.MonthlyPrestige > 0
                ? $"本月预计 +{chapter.MonthlyPrestige} 威望，粮金短缺时暂停"
                : "预计月末仍有短缺，本月不增加威望";
            DrawTitleMeter(226,"领地规模",chapter.RealmSize,NobleTitle.Size(goal),territory,rank==NobleTitle.King);
            DrawTitleMeter(824,"威望",chapter.Prestige,NobleTitle.Prestige(goal),income,rank==NobleTitle.King);

            Label(R(242,329,170,39),"爵位",18,muted);
            Label(R(425,329,108,39),"规模",18,muted,Center);
            Label(R(537,329,108,39),"威望",18,muted,Center);
            Label(R(702,329,245,39),"身份特权",18,muted);
            Label(R(952,329,410,39),"已领封赏",18,muted);
            for (int i=0; i<=NobleTitle.King; i++)
            {
                float y = 371+i*51;
                bool current = i==rank;
                Color textColor = current?gold:i<rank?ivory:muted;
                if (current || i%2==0) Fill(R(222,y,1156,48),current?C(0x33483b):C(0x1c332e));
                Label(R(242,y,180,48),NobleTitle.Name(i)+(current?"   ·   当前":""),20,textColor);
                Label(R(425,y,108,48),NobleTitle.Size(i).ToString(),20,textColor,Center);
                Label(R(537,y,108,48),NobleTitle.Prestige(i).ToString(),20,textColor,Center);
                Label(R(702,y,245,48),titleRights[i]+(i==2?"（待开）":i>2?"（未开放）":""),18,textColor);
                int pick = i==0 ? -1 : chapter.RewardAt(i);
                string record = pick<0 ? i==0?"起始爵位":"—" : NobleTitle.Gift(i,pick).name+"   ·   "+GiftAmount(i,pick);
                Label(R(952,y,410,48),record,19,textColor);
            }
            Divide(222,641,1156);
            if (chapter.RetainerAvailable)
            {
                int free = M.HousingCap-M.HousingUsed;
                int needed = TrialBalance.Space[2];
                Label(R(239,657,800,45),"旧臣来投   ·   可免费接纳 1 名贵族",24,ivory);
                string status = free>=needed ? "接纳后请派工" : "现在接纳会等房，也可稍后再接";
                Label(R(239,706,649,41),$"需 {needed} 住房，现空 {free}    ·    {status}",20,free>=needed?muted:coral);
                if (Button(R(902,691,132,59),titlePractice?"结束演练":"稍后再接")) { Close(); return; }
                if (Button(R(1054,691,294,59),"接纳旧臣",true,true,"接纳后计入口粮，等房期间也要吃粮。",22)
                    && chapter.AcceptRetainer()) pending = Cue.More;
            }
            else
            {
                string message = rank==0 ? "规模与威望同时达标即可晋爵，晋升不扣威望。" : "旧臣已接纳    ·    新领民入住后需手动派工";
                string hint = rank==0 ? "升为子爵可升主堡Ⅱ，另可接纳一名旧臣。" : $"全庄住房 {M.HousingUsed} / {M.HousingCap}    ·    {M.Tents} 人等房";
                Label(R(239,657,903,45),message,22,ivory);
                Label(R(239,706,903,41),hint,19,muted);
                if (Button(R(1152,683,197,55),titlePractice?"结束演练":"返回",true)) Close();
            }
            string footer = titlePractice ? "演练所得仅供体验，不带回正式庄园。结束演练将返回主菜单。"
                : "收复九区（9/9）解锁大地图。外征尚未开放，可在主菜单演练高阶封赏。";
            Label(R(223,774,1154,37),footer,18,muted,Center);
        }

        void DrawTitleMeter(float x,string title,int value,int target,string hint,bool highest)
        {
            Color color = highest || value>=target ? mint : gold;
            Label(R(x,220,180,43),title,22,ivory);
            string count = highest ? value.ToString() : $"{value} / {target}";
            Label(R(x+186,220,357,43),count,25,color,Right);
            Bar(x,269,543,highest?1f:(float)value/target,color);
            Label(R(x,281,543,38),hint,18,muted);
        }
    }
}
