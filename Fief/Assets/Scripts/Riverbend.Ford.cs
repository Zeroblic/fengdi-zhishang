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
            if (chapter.IsJam && !M.LeveeOpen) chapter.SelectJamStage(1);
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

        // 同一栈桥先修堤、后设拒马。只显示最近完工的一项，不注册点击或拖放。
        void DrawFinishedFord()
        {
            if (Event.current.type!=EventType.Repaint) return;
            var pin=FordAnchor();
            if (!mapArea.Contains(pin) || OverMapUI(R(pin.x-5,pin.y-5,10,10))) return;
            var r=FordBadge(pin);
            r.xMin+=16;
            r.xMax-=16;
            if (!VisibleLabel(r)) return;

            float y=r.center.y<pin.y ? r.yMax : r.y;
            Line(r.center.x,y,pin.x,pin.y,deep,3);
            Line(r.center.x,y,pin.x,pin.y,mint,1);
            Jewel(pin.x,pin.y,6,mint);
            Fill(r,C(0x102420,234));
            Fill(R(r.x,r.y,3,r.height),mint);
            Line(r.x+13,r.y+25,r.x+20,r.y+32,mint,3);
            Line(r.x+19,r.y+32,r.x+32,r.y+17,mint,3);
            Label(R(r.x+40,r.y+1,104,28),chapter.FordFortified?"拒马已建成":"河堤已修复",19,ivory);
            Label(R(r.x+40,r.y+27,104,24),"无需派工",16,mint);
        }

        void DrawFord(bool dropping)
        {
            var pin=FordAnchor();
            if(!mapArea.Contains(pin) || OverMapUI(R(pin.x-7,pin.y-7,14,14))) return;
            int count=M.FordWorkers, capacity=M.FordLimit;
            bool valid=!dropping || M.MoveReason(origin,heldRank,Manor.Ford)=="";
            bool hot=(dropping || !block) && OverFord(dropping);
            var tint=!valid ? (hot?coral:muted) : hot ? ivory :
                dropping || count==capacity ? mint : gold;
            var badge=FordBadge(pin);
            if(VisibleLabel(badge))
            {
                float y=badge.center.y<pin.y ? badge.yMax : badge.y;
                Line(badge.center.x,y,pin.x,pin.y,deep,4);
                Line(badge.center.x,y,pin.x,pin.y,tint,1.5f);
                Fill(badge,hot && valid?C(0x355646):C(0x0f2420,248));
                Stroke(badge,tint,hot?2:1);
                Icon(8,badge.x+23,badge.y+26,.76f,tint);
                Label(R(badge.x+43,badge.y+1,90,50),M.FordName,19,tint);
                Label(R(badge.x+123,badge.y+1,43,50),$"{count}/{capacity}",19,tint,Right);
                if(count>0) Fill(R(badge.x+2,badge.yMax-5,(badge.width-4)*count/capacity,3),mint);
            }
            Jewel(pin.x,pin.y,23,deep);
            Jewel(pin.x,pin.y,17,tint);
            Jewel(pin.x,pin.y,9,deep);
            if (!hot || dropping) return;
            string tip=M.LeveeOpen?$"月底可修至 {chapter.Labor+count}/{Chapter.WorkNeeded} 人月，点此派工或卸下":
                count==capacity ? "本月底能封一处浅滩，右键可卸下" : "派两名农奴修拒马，点此调人";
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
            Label(R(947,214,348,36),M.FordName+"    /    临时差事",17,gold);
            Label(R(945,247,390,55),fordTransfers?"从何处调人？":M.LeveeOpen?"抢修河堤":"修建拒马",34,ivory,Left,true);
            Divide(946,311,403);
            if (fordTransfers) { FordSources(); return; }
            if (M.LeveeOpen) { LeveePanel(); return; }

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
            if (Button(R(1154,481,193,55),"卸下一人",false,workers>0))
            {
                MoveWorker(Manor.Ford,0,-1,false);
                return;
            }
            if (Button(R(947,577,400,54),"回庄调度")) Close();
        }

        void LeveePanel()
        {
            int missing=M.FordLimit-M.FordWorkers;
            Label(R(947,323,402,36),$"已修 {chapter.Labor}/{Chapter.WorkNeeded} 人月    ·    在岗 {M.FordWorkers} 人    ·    余 {chapter.Left} 月",19,ivory);
            string status=missing==0?"本月底修复，工人随后回到闲置。":
                chapter.Left==1?$"还差 {missing} 人，逾期损失 {Chapter.FloodLoss} 粮。":
                missing==1?"再派 1 人可提早一个月修复。":"1 人做两个月，或 2 人做一个月。";
            Label(R(947,357,402,34),status,18,missing==0?mint:chapter.Left==1?coral:gold);
            for(int rank=0;rank<ranks.Length;rank++)
            {
                int idle=M.SiteWorkers(-1,rank), working=M.SiteWorkers(Manor.Ford,rank);
                int y=403+54*rank;
                Label(R(947,y,184,46),$"{ranks[rank]}   闲 {idle}  工 {working}",18,ivory);
                if(Button(R(1135,y,99,46),"派入",false,idle>0 && missing>0,"派入一名闲置"+ranks[rank],18))
                { MoveWorker(-1,rank,Manor.Ford,false); return; }
                if(Button(R(1247,y,99,46),"卸下",false,working>0,"卸下一名"+ranks[rank],18))
                { MoveWorker(Manor.Ford,rank,-1,false); return; }
            }
            if(Button(R(947,577,190,54),"从别处调人",M.Idle==0 && missing>0,missing>0 && M.Housed>M.Idle+M.FordWorkers))
            { fordTransfers=true; fordSourcePage=0; return; }
            if(Button(R(1155,577,191,54),"回庄园",missing==0)) Close();
        }

        // Choose an actual source job. Do not silently take a worker from the
        // barracks or make the player close the letter to find a spare hand.
        void FordSources()
        {
            const int pageSize=4;
            int sources=0;
            for (int id=1;id<=District.LastSite;id++)
            for (int rank=0;rank<(M.LeveeOpen?ranks.Length:1);rank++)
            {
                int n=M.SiteWorkers(id,rank);
                if (n==0) continue;
                int row=sources++ - pageSize*fordSourcePage;
                if (row<0 || row>=pageSize) continue;
                bool aide=Manor.IsAide(id,rank);
                int loss=Manor.HasAideWing(id)?SiteIncome(id)-SiteIncome(id,aide?0:-1,aide?-1:0):M.Yield(id)-FieldPenalty;
                string name=M.SiteName(id)+(aide?"助手":"")+(M.LeveeOpen?" · "+ranks[rank]:"");
                string amount=$"−{loss} {OutputUnit(id)}"+(M.IsCashCrop(id)?$" −{TrialBalance.CropGold} 金":"");
                Rect item=R(946,327+59*row,404,52);
                Fill(item,Over(item)?C(0x365649):C(0x203832));
                Label(R(959,item.y,211,52),name,19,ivory);
                Label(R(1165,item.y,169,52),amount+"   ›",18,loss>0?gold:muted,Right);
                if (Hit(item,$"调走 1 名{ranks[rank]}  ·  这里有 {n} 人，右侧为月产损失"))
                {
                    MoveWorker(id,rank,Manor.Ford,false);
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
