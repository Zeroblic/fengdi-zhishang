using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        static readonly Rect deck = new Rect(28,782,1262,99);
        static readonly Rect purchase = new Rect(1058,782,232,99);
        static readonly string[] skills = { "耕种 · 去助手所帮工增产", "耕种 · 经商 · 驻营", "经商 · 驻营 · 研究" };
        static readonly Vector2[] workOffsets = {
            default, new(16,-86), new(136,-58), new(210,9), new(97,90),
            default, default, new(-121,-56), new(0,90), new(-127,35), new(28,-76)
        };

        // Work labels are 138 x 48 HUD points. Fan the seven village jobs
        // out around the small central cluster; keep the southern row above
        // the hand and give every secondary field its own label and leader.
        static readonly Vector2[] groveWorkOffsets = {
            default,new(-62,-81),new(74,-85),new(-67,103),new(69,80),default,default,
            new(-109,55),new(122,-18),new(-105,-39),new(12,-86),new(-20,-74),new(0,-67),
            new(71,57),new(5,73),new(-25,-110),new(16,-91),new(6,70),new(32,83),
            new(-84,83),new(24,-71),new(-31,-78),new(-82,63)
        };

        int heldRank = -1, origin;
        Vector2 pressAt;
        bool moved, picked, bulk;
        bool Holding => heldRank >= 0;
        bool Placing => Holding && (origin == -1 || moved || picked);
        bool OverStaffDeck => deck.Contains(mouse) && !purchase.Contains(mouse);
        Rect Card(int rank)
        {
            const float gap=13;
            float first=deck.x+148+gap;
            float step=(purchase.x-first)/ranks.Length;
            return R(first+rank*step,deck.y,step-gap,deck.height);
        }

        void CancelCard()
        {
            heldRank = -1;
            picked = moved = bulk = false;
        }
        void Pick(int from, int rank, bool shift, bool sticky = false)
        {
            Show(Page.None);
            origin = from;
            heldRank = rank;
            pressAt = mouse;
            picked = sticky;
            bulk = shift;
        }

        // 借用派工回执介绍增产途径。每栋只举一次例子，不要求先学科技或实际建造。
        Manor aideHintOwner;
        int aideHints;
        void MoveWorker(int from, int rank, int to, bool fill)
        {
            bool ok = M.Move(from, rank, to, fill);
            pending = !ok ? Cue.Unavailable : to < 0 ? Cue.Less : Cue.More;
            if(!ok || !chapter.IsJam || rank==0 || !Manor.HasAideWing(to) || M.AideLevel(to)>0)
            { Feedback(); return; }
            if(aideHintOwner!=M) { aideHintOwner=M; aideHints=0; }
            int bit=1<<to;
            if((aideHints & bit)!=0) { Feedback(); return; }
            aideHints|=bit;
            string output=to==1?"科技":to==2?"训练":"收入";
            string unit=to==1?"点":to==2?"人":"金";
            Note(M.Message+$"\n点{M.SiteName(to)}建助手所，再派农奴：每月{output} {SiteIncome(to)} → {SiteIncome(to,0,1)} {unit}");
        }

        // Labels are also real drop targets. Spread them out when the village is small.
        Rect DropLabel(int id)
        {
            Vector2 at = NamePosition(id);
            if (!ManageZoom)
            {
                if (InGrove) at=Anchor(id)+groveWorkOffsets[id];
                else if (id<Manor.EastBank) at=Anchor(id)+workOffsets[id];
                else
                {
                    var area=District.OfSite(id);
                    at=BannerRect(area).center;
                    // Pair plots vertically, away from the top/bottom HUD.
                    if (area.Extra==id) at.y+=at.y<H/2 ? 54 : -54;
                }
            }
            return R(at.x-69,at.y-24,138,48);
        }
        bool VisibleLabel(Rect r) => mapArea.Contains(r.min) && mapArea.Contains(r.max) && !OverMapUI(r);
        bool WorkSite(int id) => M.Level(id)>0 && M.JobOf(id)>=0 && mapArea.Contains(Anchor(id));

        int WorkAt(bool drop)
        {
            if (!mapArea.Contains(mouse) || OverMapUI(R(mouse.x,mouse.y,1,1))) return -2;
            if (M.FordOpen && OverFord(drop)) return Manor.Ford;
            if (!drop)
            {
                int site=LabelAtPointer();
                if (site>=0) return WorkSite(site) ? site : -2;
            }
            int closest=-2;
            float distance = drop ? 43 : ManageZoom ? 22 : 14;
            for(int i=1;i<points.Length;i++)
            {
                if (!WorkSite(i)) continue;
                if (drop)
                {
                    Rect label=DropLabel(i);
                    if (label.Contains(mouse) && VisibleLabel(label)) return i;
                }
                float d=Vector2.Distance(mouse,Anchor(i));
                if (d<distance) { closest=i; distance=d; }
            }
            if(InGrove && distance>(ManageZoom?22:14) && drop){
                // At high zoom an entire field can be far wider than its pin.
                int surface=GroveBodyAt(true);
                if(surface>=0) return surface;
            }
            return closest<0 && InGrove && !drop ? GroveBodyAt(false) : closest;
        }

        void Drop()
        {
            int to = origin>=0 && OverStaffDeck ? -1 : WorkAt(true);
            if (to == -2) Note("已取消派工，人员未变");
            else MoveWorker(origin,heldRank,to,bulk);
            CancelCard();
        }

        // Pressing a pin delays inspection until release, so dragging cannot also
        // open a building, move the map, or press an unrelated button on drop.
        bool StaffPointer(EventType type,int button,bool shift)
        {
            if (cover || Modal) return false;
            bool down=type==EventType.MouseDown;
            if (Holding)
            {
                bulk |= shift;
                if (down && button==1) { CancelCard(); return true; }
                if (picked && down && button==0) { Drop(); return true; }
                if (type==EventType.MouseDrag || type==EventType.MouseUp)
                    moved |= (mouse-pressAt).sqrMagnitude>36;
                if (type==EventType.MouseUp && button==0 && !picked)
                {
                    if (moved) Drop();
                    else if (origin>=0) { int site=origin; CancelCard(); InspectFromMap(site); }
                    else picked=true;
                }
                return type==EventType.MouseUp || down || type==EventType.MouseDrag || type==EventType.ScrollWheel;
            }
            if (!down || button>1 || (page==Page.Site && SiteRect().Contains(mouse)) ||
                (page==Page.Ford && FordPanelRect.Contains(mouse))) return false;
            if (button==0 && OverStaffDeck)
            {
                for (int c=0;c<ranks.Length;c++)
                {
                    if (!Card(c).Contains(mouse)) continue;
                    if (M.SiteWorkers(-1,c)==0) Note("暂无闲置"+ranks[c]+"，可从建筑直接拖人换岗");
                    else Pick(-1,c,shift);
                    return true;
                }
                return true;
            }
            int id=WorkAt(false);
            if (id<0 || M.SiteWorkers(id)==0) return false;
            for (int c=0;c<3;c++)
            {
                int n=M.SiteWorkers(id,c);
                if (n==0) continue;
                if (n!=M.SiteWorkers(id))
                {
                    if (Manor.HasAideWing(id)) OpenSite(id);
                    else InspectFromMap(id);
                    Note("本栋有不同阶层，请选择要卸下的领民");
                }
                else if (button==1) MoveWorker(id,c,-1,shift);
                else Pick(id,c,shift);
                return true;
            }
            return false;
        }

        void StaffInput()
        {
            var e=Event.current;
            if (Holding && e.type==EventType.KeyDown)
            {
                if (e.keyCode==KeyCode.Escape) CancelCard();
                else if (e.shift) bulk=true;
                e.Use();
            }
            else if (StaffPointer(e.type,e.button,e.shift))
            {
                pointerUsed=e.type==EventType.MouseDown;
                e.Use();
            }
        }

        void Cards()
        {
            bool back=Placing && origin>=0;
            Fill(R(deck.x,782,148,99),C(0x0d211e,235));
            Stroke(R(deck.x,782,148,99),back?mint:rule);
            Label(R(deck.x,792,148,40),back?"拖回闲置":"领民派工",23,back?mint:ivory,Center,true);
            Label(R(deck.x,834,148,33),back?"松开撤回":"拖卡到建筑",17,gold,Center);
            for (int c=0;c<ranks.Length;c++)
            {
                Rect a=Card(c);
                int n=M.SiteWorkers(-1,c), total=M.Count(c)-M.Waiting(c);
                bool active=heldRank==c || (n>0 && Over(a));
                Color accent=c==0?gold:c==1?mint:C(0xbaccef);
                Fill(a,active?C(0x325748):C(0x102721,245));
                Stroke(a,active?ivory:accent,active?2:1);
                if(page==Page.None && !Placing && ((lesson==SpringStep.Assign && c==FarmRank) || (c==2 && TeachNoble)))
                    Stroke(In(a,-4),gold,2);
                Fill(R(a.x+1,a.y+1,4,97),accent);
                Icon(c==0?0:c==1?4:6,a.x+27,a.y+31,.83f,accent);
                Label(R(a.x+47,a.y+9,79,42),ranks[c],23,accent,Left,true);
                Label(R(a.x+127,a.y+10,a.width-144,41),$"闲 {n}/{total}",19,n>0?ivory:muted,Right);
                string jobs=c==0 && M.LeveeOpen ? "耕种 · 助手增产 · 修堤" :
                    c==0 && M.FordOpen ? "耕种 · 助手增产 · 修拒马" :
                    M.LeveeOpen ? skills[c]+" · 修堤" : skills[c];
                Label(R(a.x+17,a.y+54,a.width-34,33),jobs,17,muted);
                if (Over(a) && !Holding)
                    tooltip=$"{ranks[c]}共 {M.Count(c)} 人 · 在岗 {total-n} · 拖 1 人，Shift 填满本栋";
            }
            bool can=M.CanBuySerf, room=M.HousingUsed<M.HousingCap;
            Fill(purchase,can?(Over(purchase)?C(0x654c2c):C(0x44331f,250)):C(0x1a2825,247));
            Stroke(purchase,can?gold:rule,1.5f);
            Icon(0,1087,813,.89f,can?gold:muted);
            Label(R(1108,790,174,45),$"买农奴   {M.SerfPrice} 粮",21,can?gold:muted);
            Label(R(1060,835,228,33),!can?$"还差 {M.SerfPrice-M.Food} 粮":room?"购入 1 人 · 等候派工":"住房已满 · 将住帐篷",17,!can?muted:room?ivory:coral,Center);
            if (Hit(purchase,$"每有 1 人，粮价增加 {TrialBalance.GrainPerResident} 粮。每人每月消耗 {TrialBalance.Ration} 粮。",can))
            {
                if (M.BuySerf()) pending=Cue.Expense;
                Show(Page.None);
                Feedback();
            }
        }

        static string OutputUnit(int id) => id switch { 1=>"科技点", 2=>"训练", 3=>"金", _=>"粮" };

        // 只预览本次换岗直接影响的产出，不挪人、不预支月结。
        string OutputPreview(int id,int change)
        {
            if (id==Manor.Ford) return $"{M.FordName}  {M.FordWorkers} → {M.FordWorkers+change} 人";
            if (id<0) return $"闲人自给 {Signed(change*TrialBalance.IdleFood)} 粮";
            if (!Manor.HasAideWing(id))
                return $"{M.SiteName(id)} {Signed(change*(M.Yield(id)-FieldPenalty))} 粮"+
                    (M.IsCashCrop(id)?$" {Signed(change*TrialBalance.CropGold)} 金":"");
            bool aide=Manor.IsAide(id,heldRank);
            if (aide && M.MainWorkers(id)==0) return $"{M.SiteName(id)}主岗空缺，暂无加成";
            int after=SiteIncome(id,aide?0:change,aide?change:0);
            return $"{M.SiteName(id)} {SiteIncome(id)} → {after} {OutputUnit(id)}";
        }

        void WorkTargets()
        {
            int hover=WorkAt(true);
            int amount=bulk ? M.SiteWorkers(origin,heldRank) : 1;
            for(int i=1;i<points.Length;i++)
            {
                if (!WorkSite(i)) continue;
                Vector2 pin=Anchor(i);
                Rect a=DropLabel(i);
                bool allowed=M.MoveReason(origin,heldRank,i)=="";
                bool hot=hover==i;
                Color tint=allowed?(hot?ivory:mint):hot?coral:muted;
                if (VisibleLabel(a))
                {
                    if (!ManageZoom)
                    {
                        Line(pin.x,pin.y,a.center.x,a.center.y,deep,4);
                        Line(pin.x,pin.y,a.center.x,a.center.y,tint,1.6f);
                    }
                    Fill(a,allowed?(hot?C(0x276046):C(0x15392d)):C(0x1c2625,245));
                    Stroke(a,tint,hot?3:1.4f);
                    if(allowed && ((lesson==SpringStep.Assign && i==4) || (i==1 && heldRank==2 && TeachNoble)))
                        Stroke(In(a,-4),gold,2);
                    bool aide=Manor.IsAide(i,heldRank);
                    string state=allowed?(aide?"助手 ":"空 ")+M.Vacancies(i,heldRank):origin==i?"原岗":
                        aide?(M.AideLevel(i)==0?"无助手所":"助手已满"):M.Vacancies(i,heldRank)==0?"满岗":"不符";
                    Label(a,M.SiteName(i)+"  "+state,aide?16:18,tint,Center);
                }
                if (ManageZoom || OverMapUI(R(pin.x-10,pin.y-10,20,20))) continue;
                // Barracks and market are only 24 points apart at 1x. Scale
                // their artwork, not the actual WorkAt distance or drop area.
                float scale=InGrove && (i==2 || i==3) ? Mathf.Min(1,zoom*.4f) : 1;
                Jewel(pin.x,pin.y,(allowed?28:18)*scale,deep);
                Jewel(pin.x,pin.y,(allowed?22:12)*scale,tint);
            }
            if (M.FordOpen) DrawFord(true);
            string action=origin<0?"拖到亮起的建筑":"拖到建筑换岗，拖回底部撤回";
            string info=hover<0?action:M.MoveReason(origin,heldRank,hover);
            bool preview=info=="";
            if (preview) amount=Mathf.Min(amount,M.Vacancies(hover,heldRank));
            Rect prompt=R(438,mouse.y<210?671:103,724,preview?82:52);
            Fill(prompt,C(0x0b1d1c,246)); Stroke(prompt,brass);
            if (preview)
            {
                string role=hover==Manor.Ford?(M.LeveeOpen?"抢修河堤":"修建拒马"):Manor.IsAide(hover,heldRank)?"助手":M.JobOf(hover)==0?"耕种":"主岗";
                Label(R(prompt.x,prompt.y+5,724,32),$"{ranks[heldRank]} × {amount}   /   {role}     ·     派工预览     ·     Esc 取消",18,gold,Center);
                Label(R(prompt.x,prompt.y+36,724,38),OutputPreview(origin,-amount)+"     /     "+OutputPreview(hover,amount),21,ivory,Center);
            }
            else Label(prompt,ranks[heldRank]+"   /   "+(bulk?"同阶填满":"1 人")+"     "+info+"     ·     Esc 取消",20,ivory,Center);
            Rect token=R(Mathf.Clamp(mouse.x+19,4,W-117),Mathf.Clamp(mouse.y-57,80,H-50),110,41);
            Fill(token,gold); Stroke(In(token,3),brass);
            Label(token,ranks[heldRank]+" × "+amount,18,deep,Center);
        }
    }
}
