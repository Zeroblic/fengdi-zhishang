using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // A temporary job at the existing landing, not a buildable parcel.
        Vector2 FordOffset => InGrove ? grove.LandingOffset(mapArea) :
            new Vector2(-.128f*mapArea.width,-.02f*mapArea.height);
        Vector2 FordAnchor() => mapArea.center+pan+FordOffset*zoom;
        static Rect FordPanelRect => R(910,196,476,478);
        bool fordTransfers;
        int fordSourcePage;

        void OpenFord()
        {
            if (!M.FordOpen) return;
            fordTransfers=false;
            fordSourcePage=0;
            zoom=Mathf.Max(2.5f,zoom);
            MoveMap(new Vector2(557,481)-mapArea.center-FordOffset*zoom);
            pending=Cue.Site;
            Show(Page.Ford);
        }

        Rect FordBadge(Vector2 pin)
        {
            // Leave room below for the fertile field's drag target at 1×.
            float x=Mathf.Clamp(pin.x-144,12,W-189);
            float y=pin.y<mapArea.y+131 ? pin.y+44 : pin.y-126;
            return R(x,y,177,54);
        }
        bool OverFord(bool dropping)
        {
            var p=FordAnchor();
            if (!mapArea.Contains(p)) return false;
            Rect b=FordBadge(p);
            return (VisibleLabel(b) && b.Contains(mouse)) ||
                (Vector2.Distance(p,mouse)<(dropping?34:20) && !OverMapUI(R(p.x-7,p.y-7,14,14)));
        }

        void DrawFord(bool dropping)
        {
            var pin=FordAnchor();
            if(!mapArea.Contains(pin) || OverMapUI(R(pin.x-7,pin.y-7,14,14))) return;
            int count=M.FordWorkers;
            bool valid=!dropping || M.MoveReason(origin,heldRank,Manor.Ford)=="";
            bool hot=(dropping || !block) && OverFord(dropping);
            var tint=!valid ? (hot?coral:muted) : hot ? ivory :
                dropping || count==Manor.FordCapacity ? mint : gold;
            var badge=FordBadge(pin);
            if(VisibleLabel(badge))
            {
                float y=badge.center.y<pin.y ? badge.yMax : badge.y;
                Line(badge.center.x,y,pin.x,pin.y,deep,4);
                Line(badge.center.x,y,pin.x,pin.y,tint,1.5f);
                Fill(badge,hot && valid?C(0x355646):C(0x0f2420,248));
                Stroke(badge,tint,hot?2:1);
                Icon(8,badge.x+23,badge.y+26,.76f,tint);
                Label(R(badge.x+43,badge.y+1,90,50),"渡口工地",19,tint);
                Label(R(badge.x+123,badge.y+1,43,50),$"{count}/{Manor.FordCapacity}",19,tint,Right);
                if(count>0) Fill(R(badge.x+2,badge.yMax-5,(badge.width-4)*count/Manor.FordCapacity,3),mint);
            }
            Jewel(pin.x,pin.y,23,deep);
            Jewel(pin.x,pin.y,17,tint);
            Jewel(pin.x,pin.y,9,deep);
            if (!hot || dropping) return;
            string tip=count==Manor.FordCapacity ? "本月底能封一处浅滩，右键可撤人" : "派两名农奴修拒马，点此调人";
            if (Hit(badge,tip) || Hit(R(pin.x-21,pin.y-21,42,42),tip)) OpenFord();
        }

        void FordPanel()
        {
            if (!M.FordOpen) { Show(Page.None); return; }
            var box=FordPanelRect;
            Panel(box);
            if (X(box.xMax-62,box.y+22)) { Close(); return; }
            int workers=M.FordWorkers, idle=M.SiteWorkers(-1,0);
            bool ready=workers==Manor.FordCapacity;
            Label(R(947,214,348,36),"渡口工地    /    临时差事",17,gold);
            Label(R(945,247,390,55),fordTransfers?"从何处调人？":"修建拒马",34,ivory,Left,true);
            Divide(946,311,403);
            if (fordTransfers) { FordSources(); return; }

            Label(R(947,331,226,44),"修建中的农奴",21,ivory);
            Label(R(1170,331,176,44),$"{workers} / {Manor.FordCapacity} 人",25,ready?mint:gold,Right,true);
            for (int i=0;i<Manor.FordCapacity;i++)
                Fill(R(947+i*205,381,196,5),i<workers?mint:C(0x39504a));
            string status=ready?"人手已齐，月底可封一处浅滩。":
                workers==1?"还缺一人，单人无法立起拒马。":"派两名农奴，每月能封一处浅滩。";
            Label(R(947,401,402,40),status,20,ready?mint:ivory);
            Label(R(947,438,402,33),$"已封浅滩   {chapter.WorldProgress} / 2        闲置农奴   {idle} 人",18,muted);
            bool canTransfer=M.Count(0)-M.Waiting(0)>workers;
            string action=ready?"人手已齐":idle>0?"派入一人":"从别处调人";
            string help=ready?"":!canTransfer?"庄园里没有更多已入住的农奴":
                idle>0?"派入一名闲置农奴":"从原岗抽调一人，可先查看原岗损失";
            if (Button(R(947,481,191,55),action,true,!ready && canTransfer,help))
            {
                if (idle>0) MoveWorker(-1,0,Manor.Ford,false);
                else { fordTransfers=true; fordSourcePage=0; }
                return;
            }
            if (Button(R(1154,481,193,55),"撤回一人",false,workers>0))
            {
                MoveWorker(Manor.Ford,0,-1,false);
                return;
            }
            if (Button(R(947,577,400,54),"回庄调度")) Close();
        }

        // Choose an actual source job. Do not silently take a worker from the
        // barracks or make the player close the letter to find a spare hand.
        void FordSources()
        {
            const int pageSize=4;
            int sources=0;
            for (int id=1;id<=District.LastSite;id++)
            {
                int n=M.SiteWorkers(id,0);
                if (n==0) continue;
                int row=sources++ - pageSize*fordSourcePage;
                if (row<0 || row>=pageSize) continue;
                bool aide=Manor.HasAideWing(id);
                int loss=aide?SiteIncome(id)-SiteIncome(id,0,-1):M.Yield(id)-FieldPenalty;
                string name=M.SiteName(id)+(aide?"助手":"");
                Rect item=R(946,327+59*row,404,52);
                Fill(item,Over(item)?C(0x365649):C(0x203832));
                Label(R(959,item.y,211,52),name,19,ivory);
                Label(R(1165,item.y,169,52),$"−{loss} {OutputUnit(id)}   ›",18,loss>0?gold:muted,Right);
                if (Hit(item,$"调走 1 名农奴  ·  这里有 {n} 人，右侧为月产损失"))
                {
                    MoveWorker(id,0,Manor.Ford,false);
                    fordTransfers=false;
                    return;
                }
            }
            if (sources>pageSize)
            {
                if (Button(R(947,582,110,47),"上一页",false,fordSourcePage>0,"",17)) fordSourcePage--;
                if (Button(R(1064,582,110,47),"下一页",false,(fordSourcePage+1)*pageSize<sources,"",17)) fordSourcePage++;
            }
            if (Button(R(1197,582,150,47),"返回工地")) Close();
        }
    }
}
