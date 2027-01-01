using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        bool detailOpen;
        int detailPage;

        void Debrief(Skirmish f)
        {
            Panel(R(246,87,1108,749));
            string result = f.Won ? (M.Unified ? "主线完成  ·  统一完整领土" : "胜利  ·  收复"+chapter.Target.Name) :
                f.Result == Outcome.Withdrawn ? "主动撤退" : "我军溃退";
            if (chapter.DefenseFight) result=f.Won?"守住了主庄园":"主庄园沦陷";
            if (chapter.InterceptFight) result=f.Won?"截击得手":f.Result==Outcome.Withdrawn?"截击撤回":"截击失利";
            Label(R(304,112,652,64),result,34,f.Won?mint:ivory);
            Label(R(964,112,332,64),detailOpen?$"交锋 {f.Tick} 次    /    {f.Tick*Skirmish.Step:0.#} 秒":
                chapter.Target.Battlefield+"    /    战报",20,muted,Right);
            Divide(304,193,992);

            if (detailOpen) DebriefHistory(f);
            else DebriefTotals(f);

            Divide(304,704,992);
            if (Button(R(361,737,278,58),detailOpen?"返回战报":"战斗详情",false,true,detailOpen?"":"军力曲线与战术记录"))
                detailOpen = !detailOpen;
            if (WorldBattle)
            {
                string next=chapter.WorldLost || chapter.WorldWon?"查看结局":chapter.Defending?"继续迎战":"返回局势";
                if (Button(R(961,737,278,58),next,true)) BattleBack();
                return;
            }
            if (Button(R(661,737,278,58),f.Won?(NewJamDispatch?"查看来报":M.Unified?"查看统一全图":"返回庄园"):"返回敌情"))
            {
                detailOpen = false;
                if (f.Won) ReturnFromVictory(false);
                else BattleBack();
            }
            if (Button(R(961,737,278,58),f.Won?"查看新地块":M.Troops>0?"立即再战":"返回庄园",true))
            {
                if (f.Won) ReturnFromVictory(true);
                else if (M.Troops>0) Deploy();
                else Show(Page.None);
            }
        }

        void DebriefTotals(Skirmish f)
        {
            Label(R(340,215,310,45),"本战伤亡",21,muted);
            Label(R(668,215,300,45),"受伤",21,gold,Center);
            Label(R(968,215,300,45),"阵亡",21,coral,Center);
            Row(272,"我军",f.Wounded,f.Killed);
            Row(363,chapter.Target.Holder,f.EnemyWounded,f.EnemyKilled);

            // 只报本次实际结算。科技减损已含在人数里，细项放在悬停提示。
            string rescue = M.Researched(Tech.Medicine) ? $"救护减伤亡 {f.SavedFromLosses} 人" : "";
            if(M.Researched(Tech.Recovery)) rescue+=$"   收容转伤 {f.SavedFromDeath} 人";
            if(Over(R(304,272,992,82)))
                tooltip=$"出战 {f.Army} 人   未伤 {f.Army-f.Losses} 人"+(rescue.Length>0?"\n"+rescue:"");
            if(Over(R(304,363,992,82)))
                tooltip=$"出战 {f.Enemy} 人   未伤 {f.Enemy-f.EnemyLosses} 人";

            Label(R(304,481,992,44),WorldBattle?"战果":"本战收获",21,muted);
            Fill(R(304,536,992,134),C(0x0e201e));
            Fill(R(304,536,4,134),brass);
            string gain, note;
            if(WorldBattle)
            {
                gain=chapter.IsJam && chapter.DefenseFight ? chapter.JamBattleReport : chapter.WorldSummary;
                note=chapter.InterceptFight?"本月不能再截击。":
                    chapter.WorldLost?"主庄园失守，经营结束。":
                    chapter.WorldWon?"围城已解，河湾重归平静。":"敌军退走了，趁机整顿守军。";
                if(chapter.IsJam && chapter.DefenseFight && f.Won)
                {
                    note=chapter.JamCoalitionFight?$"紧急法案：新伤 {f.Wounded} 人，立即归队 {chapter.JamLastReturned} 人，可战 {M.Troops} 人。":
                        chapter.Defending?$"同月连战，伤兵不恢复。下一战：{chapter.WorldName}。":"来敌已退，伤兵下月归队。";
                    if(chapter.JamCoalitionFight)
                        gain=$"联军第 {chapter.JamWavesWon} 波  ·  击退{chapter.Target.Holder}"+
                            (chapter.JamWavesWon==5 ? chapter.WorldWon?"，九区统一！":"，尚有来报待解决。" : "");
                }
                if(f.RotationTriggered) note+="    ·    城门轮防回复 8% 军力";
            }
            else if(f.Won)
            {
                gain=chapter.Spoils(chapter.Target,true);
                note=$"新增建造点 {chapter.Target.Plots} 处    /    {chapter.Target.Terrain}";
                if(campId==District.East) note+="    ·    本月起停止劫粮";
                if(chapter.RewardFreemen(chapter.Target,true)>0) note+=M.Waiting(1)>0?"  ·  自由民等房":"  ·  自由民入住";
                if(chapter.RewardSerfs(campId)>0) note+=M.Waiting(0)>0?"  ·  农奴等房":"  ·  农奴入住";
                if(NewJamDispatch) note+=chapter.JamLocked?"  ·  停止出征，联军集结":"  ·  新来报  G";
            }
            else
            {
                gain="未取得"+chapter.Target.Name+"，无奖励";
                note=M.Troops>0 ? $"敌军已恢复。我军还有 {M.Troops} 人可战。" :
                    M.Wounded>0 ? "我方无人可战，伤兵下月归队。" : "我方无人可战，可回庄安排练兵。";
            }
            Label(R(340,546,925,58),gain,24,f.Won?gold:ivory);
            Label(R(340,604,925,54),note,20,muted);

            void Row(float y,string name,int wounded,int killed)
            {
                Fill(R(304,y,992,82),C(0x213832));
                Label(R(340,y,310,82),name,24,ivory);
                Label(R(668,y,300,82),$"{wounded} 人",28,wounded>0?gold:muted,Center);
                Label(R(968,y,300,82),$"{killed} 人",28,killed>0?coral:muted,Center);
            }
        }

        void DebriefHistory(Skirmish f)
        {
            const int rows = 5;
            int pages = Mathf.Max(1,(f.Tick+rows-1)/rows);
            Label(R(308,212,320,36),"军力随时间变化",20,gold);
            Label(R(874,212,198,36),"我军  ·  实线",17,mint,Right);
            Label(R(1072,212,216,36),"敌军  ·  虚线",17,coral,Right);
            PowerPlot(f);
            Label(R(310,471,210,40),"战术记录",20,gold);
            if (Button(R(935,471,102,39),"上一页",false,detailPage>0,"",17)) detailPage--;
            Label(R(1041,471,114,39),$"{detailPage+1} / {pages}",17,ivory,Center);
            if (Button(R(1159,471,126,39),"下一页",false,detailPage+1<pages,"",17)) detailPage++;
            for (int j=0;j<rows;j++)
            {
                int i = detailPage*rows+j;
                if (i>=f.Tick) break;
                var sample = f.History[i];
                float y = 521+33*j;
                if (j%2==0) Fill(R(304,y,992,33),C(0x213832));
                Label(R(324,y,130,33),$"{(i+1)*Skirmish.Step:0.0} 秒",17,muted);
                Label(R(476,y,170,33),OrderResult(sample),18,ivory);
                if(sample.Alert!=TraitAlert.None)
                {
                    var result=AlertResult(sample);
                    Label(R(649,y,360,33),$"{chapter.Target.Plan.Style}  /  {AlertInfo(sample.Alert).name}",17,AlertTint(sample.AlertOrder));
                    Label(R(1015,y,245,33),result.text,17,result.color,Right);
                    continue;
                }
                var info=EventInfo(sample.Event);
                string eventName=f.TraitWindow(sample.Event) ? $"{chapter.Target.Plan.Style}  /  {info.name}" : info.name;
                Label(R(649,y,360,33),eventName,17,info.color);
                if(sample.Volley)
                    Label(R(1015,y,245,33),sample.Used==Order.Guard?"借掩体挡箭":"箭雨命中",17,ivory,Right);
                else if(sample.Cause!=BattleCause.None && (j==0 || f.History[i-1].Cause!=sample.Cause))
                    Label(R(1015,y,245,33),CauseName(sample.Cause),17,ivory,Right);
            }
        }

        void PowerPlot(Skirmish f)
        {
            if (Event.current.type!=EventType.Repaint || f.Tick==0) return;
            const float left=396, width=836, bottom=410, height=148;
            float peak = Mathf.Ceil(Mathf.Max((float)f.StartPower,(float)f.EnemyStartPower)/10)*10;
            float XAt(int i) => left+width*i/f.Tick;
            float YAt(double n) => bottom-height*(float)n/peak;
            for (int i=0;i<=2;i++)
            {
                float mark = peak*i/2;
                float y = YAt(mark);
                Fill(R(left,y,width,1),rule);
                Label(R(300,y-15,78,30),mark.ToString("0"),16,muted,Right);
            }
            int stride = Mathf.CeilToInt(f.Tick/4f);
            for (int i=0;i<=f.Tick;i++)
            {
                if (i!=f.Tick && (i%stride!=0 || f.Tick-i<stride*.5f)) continue;
                Label(R(XAt(i)-60,bottom+6,120,32),$"{i*Skirmish.Step:0.#} 秒",16,muted,Center);
            }

            // Draw the dashed line last so both colours remain visible on shared segments.
            Series(true,mint);
            Series(false,coral);
            void Series(bool ours,Color tint)
            {
                float y = YAt(ours ? f.StartPower : f.EnemyStartPower);
                Jewel(left,y,7,tint);
                for (int i=0;i<f.Tick;i++)
                {
                    var sample = f.History[i];
                    float next = YAt(ours ? sample.Ours : sample.Theirs);
                    float x = XAt(i), end = XAt(i+1);
                    if (ours) Line(x,y,end,next,tint,3);
                    else
                    {
                        int dashes = Mathf.CeilToInt((end-x)/20);
                        for (int j=0;j<dashes;j++)
                        {
                            float a=(float)j/dashes, b=(j+.58f)/dashes;
                            Line(Mathf.Lerp(x,end,a),Mathf.Lerp(y,next,a),
                                Mathf.Lerp(x,end,b),Mathf.Lerp(y,next,b),tint,3);
                        }
                    }
                    y = next;
                }
                Jewel(left+width,y,8,tint);
            }
        }
    }
}
