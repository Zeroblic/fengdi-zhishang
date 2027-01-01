using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        int giftId;
        Page giftReturn;

        // 等战报、教学和必须回复的信件处理完，才在空闲地图逐条提示。
        void PromptTechGift()
        {
            if(cover || page!=Page.None || dragging || Holding || lesson!=SpringStep.Off ||
               titlePractice || worldPractice || WorldPending || WorldMustStay || chapter.PendingRank!=0) return;
            int id=chapter.NextTechGift;
            if(id==0) return;
            giftId=id;
            giftReturn=Page.None;
            Show(Page.TechGift);
        }

        // 可从主动提示、图鉴或守庄军令领取；确认后回到同一页，不重置研究目标。
        bool AcceptTechGift(int id)
        {
            if(!chapter.ClaimEventTech(id)) return false;
            if(page!=Page.TechGift) giftReturn=page;
            giftId=id;
            pending=Cue.Research;
            Show(Page.TechGift);
            return true;
        }

        void CloseTechGift()
        {
            if(!M.HasEventTech(giftId))
            {
                chapter.TechNotices |= 1<<(giftId-1);
                Note("可在科技树的事件图鉴领取。");
            }
            page=giftReturn;
        }

        void TechGift()
        {
            var gift=EventTech.At(giftId);
            bool received=M.HasEventTech(giftId);
            Panel(R(478,269,644,362));
            Label(R(535,302,530,38),received?"已获得科技":"事件科技  ·  "+gift.Name,20,received?mint:gold,Center);
            Label(R(535,348,530,59),gift.Technology,39,ivory,Center,true);
            Label(R(524,412,552,79),gift.Detail,22,ivory,Center);
            if(X(1054,292)) { CloseTechGift(); return; }
            if(received)
            {
                if(Button(R(665,521,270,56),"知道了",true)) CloseTechGift();
                return;
            }
            if(Button(R(533,521,251,56),"稍后领取",false,true,"稍后可在「科技树 · 事件图鉴」领取")) { CloseTechGift(); return; }
            if(Button(R(816,521,251,56),"免费领取",true)) AcceptTechGift(giftId);
        }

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
                return;
            }
            Label(R(x,235,w,52),item.Technology,35,gold,Left,true);
            Label(R(x,297,w,85),item.Detail,20,ivory,TextAnchor.UpperLeft);
            Fill(R(x,385,w,1),rule);
            Label(R(x,405,w,39),"触发条件",18,muted);
            Label(R(x,448,w,48),item.Source,22,can?mint:ivory);
            if(item.Target>=0 && StudyLink(R(x,507,w,53),"在科技树中查看"))
            {
                studyEvents=false;
                studyGoal=studyId=item.Target;
                RevealStudy(studyId);
                return;
            }
            var action=R(x,577,w,60);
            if(can)
            {
                if(Button(action,item.Action,true)) AcceptTechGift(eventId);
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
