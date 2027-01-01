using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // 显示的是选中信件，守庄、失守和通关则始终看全局。切换信件不能推进月份。
        bool JamAlliance => chapter.IsJam && chapter.WorldStage==3 && chapter.JamStageOpen(3);
        int JamActiveCount => (chapter.JamStageOpen(1)?1:0) + (chapter.JamStageOpen(2)?1:0) + (chapter.JamStageOpen(3)?1:0);
        bool JamAwaitingReports => chapter.JamWavesWon==5 && !chapter.WorldWon && !chapter.WorldLost;
        const string JamAfterWaves = "五波已胜，仍有来报待处理。";

        // 只为送达的信留位置。已结来报保留原位，悬停回看，不切换正在处理的信。
        int JamLetterCount => chapter.JamReceived(3)?3:chapter.JamReceived(2)?2:chapter.JamReceived(1)?1:0;
        Rect JamDispatchRect(int stage)
        {
            int count=JamLetterCount;
            if(stage<1 || stage>count) return default;
            return R(684+(2*stage-count-1)*123,201,232,52);
        }

        void JamDispatches()
        {
            Panel(R(400,179,800,463));
            for (int stage=1;stage<=JamLetterCount;stage++)
            {
                bool active=chapter.JamStageOpen(stage);
                bool selected=chapter.WorldStage==stage;
                bool intercept=stage==2 && chapter.JamInterceptWindow;
                string state=!active?"已解":intercept?"本月截击":selected && chapter.Defending?"迎战":selected?"查看中":"来报";
                string hint=!active?chapter.WorldHistory(stage):chapter.Defending?"先打完当前守庄战":
                    intercept?"仅本月可截击前锋":"翻阅来信";
                if (Button(JamDispatchRect(stage),$"{chapter.JamPublicLabel(stage)}  ·  {state}",selected,
                    active && (!chapter.Defending || selected),hint,18) && !selected)
                    chapter.SelectJamStage(stage);
            }
        }

        // 波数和兵力都读决战实际队列，不把本地参战者写死为固定三地。
        void JamAllianceLetter()
        {
            bool battle=chapter.Defending;
            int won=chapter.JamWavesWon;
            string caption=battle ? $"我军可战 {M.Troops} 人，另有 {M.Wounded} 人养伤。五战须连胜，不能撤退。" :
                $"外围出征已停止。还有 {chapter.JamMonthsLeft(3)} 个月整军，须守住以下五波来敌。";
            Label(R(444,364,712,42),caption,20,ivory,Center);
            for (int wave=1;wave<=5;wave++)
            {
                bool repelled=wave<=won, current=battle && wave==won+1;
                Rect r=R(438+146*(wave-1),410,140,74);
                Fill(r,current?C(0x3b3022):deep);
                Stroke(r,current?gold:rule,current?2:1);
                Label(R(r.x,412,r.width,31),chapter.JamWaveName(wave),18,current?ivory:muted,Center);
                Label(R(r.x,441,r.width,39),repelled?"已击退":$"{chapter.JamWaveSize(wave)} 人",
                    22,repelled?mint:current?coral:gold,Center);
            }
            if (chapter.JamLaw)
            {
                string aid=won>0?$"上波归队 {chapter.JamLastReturned} 人":"已颁布";
                Label(R(436,487,728,60),$"紧急法案  ·  {aid}    /    每胜一波，本波新伤兵的 70% 立即归队。",19,mint,Center);
            }
            if (battle) DefenseButtons(M.HasEventTech(6),chapter.CanClaimEventTech(6));
            else WorldRead("回庄园整军");
        }

        void JamEpilogue()
        {
            bool lost=chapter.WorldLost;
            string ending=lost?"最后一面家旗从城头落下。":"“大人，从这里一直到界碑，都是咱们家的旗。”";
            Label(R(440,368,720,53),ending,25,ivory,Center,true);
            Label(R(438,422,724,55),lost?chapter.WorldSummary:
                $"余下三地归降，你已晋升{NobleTitle.Name(chapter.Rank)}。",22,lost?coral:mint,Center);
            Divide(444,486,712);
            string defense=chapter.JamLocked?$"    ·    击退联军 {chapter.JamWavesWon}/5 波":"";
            Label(R(438,491,724,50),
                $"收复 {M.LandCount}/9{defense}    ·    威望 {chapter.Prestige}",
                20,gold,Center);
            if (Button(R(438,553,356,55),"重新开始",lost)) { StartGame(); return; }
            if (Button(R(806,553,356,55),"返回主菜单",!lost))
            {
                cover=true;
                naming=returningToMenu=false;
                Show(Page.None);
            }
        }
    }
}
