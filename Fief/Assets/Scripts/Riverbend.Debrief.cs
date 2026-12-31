using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        bool detailOpen;
        int detailPage;

        void Debrief(Skirmish f)
        {
            Panel(R(246,56,1108,780));
            string result = f.Won ? (M.Unified ? "主线完成  ·  统一完整领土" : "胜利  ·  收复"+chapter.Target.Name) :
                f.Result == Outcome.Withdrawn ? "主动撤退" : "我军溃退";
            if (chapter.DefenseFight) result=f.Won?"守住了主庄园":"主庄园沦陷";
            if (chapter.InterceptFight) result=f.Won?"截击得手  ·  前锋溃散":f.Result==Outcome.Withdrawn?"截击撤回":"截击失利";
            Label(R(304,91,295,38),chapter.Target.Battlefield+"   /   战报",20,gold);
            Label(R(304,130,680,56),result,41,f.Won?mint:ivory,Left,true);
            Label(R(930,103,366,40),Date,20,muted,Right);
            Label(R(930,147,366,34),$"交锋 {f.Tick} 次   /   每次 {Skirmish.Step:0.0} 秒",18,gold,Right);
            Divide(304,200,992);

            if (detailOpen) DebriefHistory(f);
            else DebriefTotals(f);

            Divide(304,704,992);
            if (Button(R(361,737,278,58),detailOpen?"返回战报":"军力曲线与战术记录"))
                detailOpen = !detailOpen;
            if (WorldBattle)
            {
                string next=chapter.WorldLost || chapter.WorldWon?"查看结局":"返回局势";
                if (Button(R(961,737,278,58),next,true)) BattleBack();
                return;
            }
            if (Button(R(661,737,278,58),f.Won?(M.Unified?"查看统一全图":"返回庄园"):"返回敌情"))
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
            Label(R(344,229,200,42),"参战部队",18,muted);
            Label(R(505,229,110,42),"出战",18,muted,Center);
            Label(R(615,229,110,42),"受伤",18,gold,Center);
            Label(R(725,229,110,42),"阵亡",18,coral,Center);
            Label(R(835,229,110,42),"未伤",18,muted,Center);
            Label(R(957,229,300,42),"军力变化",18,muted,Center);
            Row(283,"我方常规军",mint,f.Army,f.Wounded,f.Killed,f.StartPower,f.Power);
            Row(367,chapter.Target.Holder,coral,f.Enemy,f.EnemyWounded,f.EnemyKilled,f.EnemyStartPower,f.EnemyPower);
            Label(R(311,458,970,43),$"本月可战 {M.Troops} 人    /    {ReinforcementForecast}",22,mint,Left,true);
            string rescue=M.Researched(Tech.Medicine) ? $"救护减伤亡 {f.SavedFromLosses} 人" : "";
            if(M.Researched(Tech.Recovery)) rescue+=$"    收容转伤 {f.SavedFromDeath} 人";
            if(rescue.Length>0) Label(R(916,458,372,43),rescue,18,gold,Right);
            Label(R(311,507,650,40),$"在册 {M.Roster} 人，含伤兵 {M.Wounded} 人。伤兵照付军费，仍占容量。",18,muted);
            Label(R(980,507,308,40),$"本月军费   {f.UpkeepBefore} → {M.Upkeep} 金",19,ivory,Right);
            bool arrivals=f.Won && chapter.Target.Freemen>0;
            int y=arrivals?554:570, height=arrivals?135:108;
            Fill(R(304,y,992,height),C(0x0e201e));
            Fill(R(304,y,4,height),brass);
            if (WorldBattle)
            {
                Label(R(333,y+8,935,42),chapter.WorldSummary,22,gold);
                string line=chapter.InterceptFight?"本月不能再截击。军队伤亡已计入庄园，未占领新领地。":
                    chapter.WorldLost?"城门失守，河湾庄园的历程到此结束。":
                    chapter.WorldWon?"围城已解，河湾重归平静。":"敌军退走了，趁机整顿守军。";
                if (f.RotationTriggered) line+="    ·    城门轮防回复 8% 军力";
                Label(R(333,627,935,37),line,19,ivory);
                return;
            }
            Label(R(333,y+8,935,42),f.Won ?
                chapter.Target.Spoils + $"     ·     统一完整领土   {chapter.TerritoryGain}/9" :
                $"未取得{chapter.Target.Name}，本次没有奖励。",22,gold);
            if (arrivals)
                Label(R(333,600,935,37),"当地自由民归附，"+chapter.Settlement,20,M.Waiting(1)>0?gold:mint);
            Label(R(333,arrivals?640:627,935,37),f.Won ?
                (campId==District.East?"本月起停止劫粮。":"")+$"新建造点 {chapter.Target.Plots} 处   /   {chapter.Target.Terrain}。免开垦费，建造仍需金币。" :
                M.Troops>0 ? "敌军已恢复。可用未受伤的士兵再战。" :
                M.Wounded>0 ? "敌军已恢复。我方无人可战，伤兵下月归队。" :
                "敌军已恢复。我方无人可战，可回庄安排练兵。",19,ivory);

            void Row(float y,string name,Color tint,int entered,int wounded,int killed,double start,double end)
            {
                Fill(R(304,y,992,76),C(0x213832));
                Jewel(331,y+38,9,tint);
                Label(R(351,y,154,76),name,22,tint);
                Label(R(505,y,110,76),$"{entered} 人",22,ivory,Center);
                Label(R(615,y,110,76),$"{wounded} 人",22,wounded>0?gold:muted,Center);
                Label(R(725,y,110,76),$"{killed} 人",22,killed>0?coral:muted,Center);
                Label(R(835,y,110,76),$"{entered-wounded-killed} 人",22,ivory,Center);
                Label(R(957,y,300,76),$"{start:0.##} → {end:0.##}",22,tint,Center);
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
                var info=EventInfo(sample.Event);
                Label(R(649,y,360,33),info.name,17,info.color);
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
