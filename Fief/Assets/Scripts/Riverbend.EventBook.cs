using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        void OpenEvents(int id=0)
        {
            studyEvents=true;
            studyPlan=false;
            if(id==0)
                for(int i=1;i<=EventTech.Count;i++)
                    if(chapter.CanClaimEventTech(i)) { id=i; break; }
            eventId=id>0?id:1;
        }

        void EventTab()
        {
            Rect r=R(762,109,238,64);
            if(studyEvents) Fill(R(r.x+18,180,r.width-36,4),gold);
            int ready=chapter.AvailableEvents;
            Label(R(r.x+24,r.y,120,r.height),"事件图鉴",26,studyEvents||Over(r)?gold:muted,Center);
            if(ready>0) Label(R(r.x+145,r.y+2,86,r.height),$"可领 {ready}",18,mint,Center);
            if(Hit(r,"事件授予  ·  不消耗科技点") && !studyEvents) OpenEvents();
        }

        // The journal must not reveal an upcoming raid or how to trigger one.
        bool SealedEntry(int id) => (id==3 || id==6) && !M.HasEventTech(id) && !chapter.CanClaimEventTech(id);

        void EventBook()
        {
            Label(R(142,201,824,38),"领地见闻   /   不消耗科技点",20,muted);
            for(int i=1;i<=EventTech.Count;i++)
            {
                var entry=EventTech.At(i);
                Rect r=R(142+(i-1)%3*292,255+(i-1)/3*196,250,165);
                bool ready=chapter.CanClaimEventTech(i);
                if (SealedEntry(i))
                {
                    StudySurface(r,false,i==eventId,ink);
                    Label(R(r.x+18,r.y+47,215,61),"尚无记载",23,muted,Center);
                    if(Hit(r)) eventId=i;
                    continue;
                }
                bool known=M.HasEventTech(i) || (!entry.Preview && M.Researched(entry.Target));
                bool active=i==eventId;
                StudySurface(r,known,active,ready?C(0x23453a):ink);
                Color status=known?gold:ready?mint:muted;
                string mark=known?"已掌握":ready?"可领取":entry.Preview?"待开放":"未触发";
                Label(R(r.x+18,r.y+13,120,32),i==1?"常规":i<=3?"越级":"独有",17,muted);
                Label(R(r.x+132,r.y+13,99,32),mark,17,status,Right);
                Label(R(r.x+18,r.y+50,219,47),entry.Name,26,known?gold:ivory,Left,true);
                Label(R(r.x+18,r.y+98,222,44),entry.Summary,19,known||ready?ivory:muted);
                if(Hit(r)) eventId=i;
            }

            var item=EventTech.At(eventId);
            bool taken=M.HasEventTech(eventId), learned=!item.Preview && M.Researched(item.Target);
            bool can=chapter.CanClaimEventTech(eventId);
            const int x=1045,w=405;
            Fill(R(1015,211,465,449),deep);
            if (SealedEntry(eventId))
            {
                Label(R(x,296,w,70),"尚无记载",30,gold,Center,true);
                Label(R(x,384,w,60),"若有新见闻，书记官会在此记下。",19,muted,Center);
                return;
            }
            Label(R(x,235,w,52),item.Name,35,gold,Left,true);
            Label(R(x,297,w,85),item.Detail,20,ivory,TextAnchor.UpperLeft);
            Fill(R(x,385,w,1),rule);
            Label(R(x,405,w,39),"触发条件",18,muted);
            Label(R(x,448,w,48),item.Source,22,can?mint:ivory);
            if(item.Target>=0 && StudyLink(R(x,507,w,53),"查看"+Tech.At(item.Target).Name))
            {
                studyEvents=false;
                studyGoal=studyId=item.Target;
                return;
            }
            var action=R(x,577,w,60);
            if(can)
            {
                if(Button(action,item.Action,true) && chapter.ClaimEventTech(eventId))
                {
                    pending=Cue.Research;
                    Feedback();
                }
            }
            else
            {
                string reason=taken?"已获得":learned?"目标科技已掌握":item.Preview?
                    "待开放":
                    eventId==2 && chapter.Turn>=4?"河堤失修，已错过":"尚未触发";
                Label(action,reason,21,taken||learned?gold:muted,Center);
            }
        }
    }
}
