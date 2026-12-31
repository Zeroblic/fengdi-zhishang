using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // 只在这里排版；费用、连线、定位、校验都读同一份节点表。
        static readonly int[] economy =
        {
            Tech.Fields, Tech.Market, Tech.Timber,
            Tech.Irrigation, Tech.Escort, Tech.Stone,
            Tech.Granary, Tech.Weights
        };
        static readonly int[] military =
        {
            Tech.Camp, Tech.Scouts, Tech.Shields,
            Tech.Supply, Tech.Guides, Tech.Assault,
            Tech.Muster, Tech.Survey, Tech.Screen
        };

        static readonly int[][][] volumes =
        {
            new[] { economy,
                new[] { Tech.Lime, Tech.WinterSeed, Tech.Caravan, Tech.Scribes, Tech.Taxes },
                new[] { Tech.Despot, Tech.Freemen, Tech.Reform, Tech.Demesne, Tech.Abolition, Tech.Charter, -1, Tech.Academy } },
            new[] { military,
                new[] { Tech.Guild, Tech.Audit, Tech.Wedge, Tech.Contract, Tech.Train },
                new[] { Tech.Fortify, Tech.Medicine, Tech.Knights, Tech.Rotation, Tech.Recovery, Tech.Tutors } }
        };
        int studyId, studyGoal, studySite, eventId;
        bool studyEvents, studyConfirm;
        Manor studyOwner;
        int[][] CurrentTree => volumes[Tech.Military(studyId)?1:0];
        static string TreeName(int id) => Tech.Military(id) ? "军事" : "经济";

        // 同一局只记住未完成的查阅目标；重开、读档、换目标不会继承其他局的定位。
        void BeginStudy(int target)
        {
            noteTime = -10;
            studyPlan=studyEvents=studyConfirm=false;
            studySite = page == Page.Site ? selected : page == Page.Ledger ? 0 : -1;
            if (studySite>=0)
            {
                int needed=M.UpgradeTech(studySite);
                if(needed>=0) target=needed;
            }
            else if (studyOwner==M && !M.Researched(studyGoal)) target=studyGoal;
            else if (!M.CanResearch(target))
            {
                target=FirstStudy(volumes[0]);
                int alternative=FirstStudy(volumes[1]);
                if (M.Researched(target) || (!M.CanResearch(target) && M.CanResearch(alternative)))
                    target=alternative;
            }
            studyOwner=M;
            studyGoal = studyId = target;
        }

        int FirstStudy(int[][] tree)
        {
            foreach(var sheet in tree)
                foreach(int id in sheet) if(id>=0 && M.CanResearch(id)) return id;
            foreach(var sheet in tree)
                foreach(int id in sheet)
                    if(id>=0 && !M.Researched(id) && M.HasPrerequisites(id) && M.ResearchLock(id)=="") return id;
            return tree[0][0];
        }

        // 总览用于选科技，路线页用于拆解目标。两者共用右侧的研究操作。
        bool studyPlan;
        static Rect NodeRect(int pos) => R(142 + pos%3*292, 251 + pos/3*145, 250, 103);

        void TreeTab(Rect rect,string title,int[][] tree)
        {
            bool current=!studyEvents && tree==CurrentTree;
            if(current) Fill(R(rect.x+20,180,rect.width-40,4),gold);
            int learned=0, count=0, ready=0;
            foreach(var sheet in tree)
                foreach(int id in sheet)
                {
                    if(id<0) continue;
                    count++;
                    if(M.Researched(id)) learned++;
                    else if(M.CanResearch(id)) ready++;
                }
            Label(R(rect.x+8,rect.y,77,rect.height),title,26,current||Over(rect)?gold:muted,Center);
            Label(R(rect.x+86,rect.y+2,70,rect.height),$"{learned} / {count}",18,current?ivory:muted,Center);
            if(!Hit(rect,$"已掌握 {learned}/{count} 项，当前可研究 {ready} 项")) return;
            studyEvents=studyPlan=false;
            if(tree==CurrentTree) return;
            if(Tech.Military(studyGoal)==(tree==volumes[1])) { studyId=studyGoal; return; }
            foreach(int id in M.ResearchRoute(studyGoal))
                if(Tech.Military(id)==(tree==volumes[1]) && !M.Researched(id)) { studyId=id; return; }
            studyGoal=studyId=FirstStudy(tree);
        }

        void Study()
        {
            block=studyConfirm;
            Panel(R(78,93,1444,735));
            Icon(2,146,139,1.1f,gold);
            Label(R(180,108,170,62),"科技树",36,ivory,Left,true);
            Fill(R(116,182,1368,1),rule);
            TreeTab(R(358,109,168,64),"经济",volumes[0]);
            TreeTab(R(560,109,168,64),"军事",volumes[1]);
            EventTab();
            float pointsX=1254-M.Science.ToString().Length*22;
            Label(R(pointsX-104,112,90,56),"科技点",21,muted,Right);
            Label(R(pointsX,108,1260-pointsX,62),M.Science.ToString(),36,gold);
            Label(R(1282,112,125,56),M.ScienceDelta==0?"缺少贵族":$"+{M.ScienceDelta} / 月",22,M.ScienceDelta==0?coral:mint);
            if(Over(R(pointsX-104,108,1500-pointsX,60))) tooltip=$"双树共用，本月不花点数则下月有 {M.Science+M.ScienceDelta} 点";
            if (X(1430,121)) { Close(); return; }

            if(studyEvents) EventBook();
            else
            {
                if(studyPlan) StudyPlan();
                else StudyBoard();
                StudyDetail();
            }

            Fill(R(116,683,1368,1),rule);
            AidePanel(1,126,694);
            if(StudyLink(R(600,706,200,56),"管理天文台")) OpenSite(1);
            if(StudyLink(R(820,706,156,56),"回地图派工"))
            {
                Show(Page.None);
                FocusSite(1);
            }
            string back=studySite>=0?"返回"+M.SiteName(studySite):"返回庄园";
            if(Button(R(1230,708,231,52),back)) Close();
            block=false;
            if(studyConfirm) ConfirmMilitaryBranch();
        }

        void ConfirmMilitaryBranch()
        {
            int id=studyId;
            var node=Tech.At(id);
            string locks=$"永久锁定「{Tech.At(node.Excludes[0]).Name}」和「{Tech.At(node.Excludes[1]).Name}」。";
            tooltip="";
            Fill(R(0,0,W,H),C(0x06120f,199));
            Panel(R(499,286,602,322));
            Label(R(550,320,500,56),$"确认选择{node.Name}？",34,gold,Center,true);
            Label(R(540,390,520,42),id==Tech.Fortify?"保卫主庄园时，初始军力 +20%。":"我方战后总伤亡 −20%。",22,ivory,Center);
            Label(R(530,435,540,43),locks,22,coral,Center);
            if(Button(R(558,508,226,56),"取消")) studyConfirm=false;
            if(Button(R(816,508,226,56),$"确认  ·  {M.TechCost(id)} 点",true))
            {
                studyConfirm=false;
                if(M.Research(id,true)) pending=Cue.Research;
                Feedback();
            }
        }

        bool StudyLink(Rect rect,string title)
        {
            bool over=Over(rect);
            Label(rect,title+"  ›",20,over?gold:muted,Center);
            if(over) Fill(R(rect.x+16,rect.yMax-6,rect.width-32,1),gold);
            return Hit(rect);
        }

        void StudyBoard()
        {
            var sheets=CurrentTree;
            var tree=sheets[0];
            for(int col=0;col<sheets.Length;col++)
            {
                var sheet=sheets[col];
                bool active=System.Array.IndexOf(sheet,studyId)>=0;
                if(active) tree=sheet;
                var tabRect=R(NodeRect(col).x,196,250,43);
                int count=0,ready=0;
                foreach(int id in sheet)
                {
                    if(id<0) continue;
                    count++;
                    if(M.CanResearch(id)) ready++;
                }
                string name=col==0?"基础":col==1?"拓展":Tech.Military(studyId)?"军事方针":"制度与身份";
                if(active || Over(tabRect)) Fill(tabRect,C(0x233b34));
                if(active) Fill(R(tabRect.x,237,250,2),gold);
                Label(tabRect,$"{name}  ·  {count}",21,active||Over(tabRect)?gold:muted,Center,true);
                if(ready>0) Jewel(tabRect.x+221,218,7,mint);
                if(Hit(tabRect,$"{name}  ·  {ready} 项可研究") && !active)
                {
                    int target=sheet[0];
                    foreach(int id in sheet) if(id>=0 && M.CanResearch(id)) { target=id; break; }
                    studyGoal=studyId=target;
                    return;
                }
            }
            for(int i=0;i<tree.Length;i++) if(tree[i]>=0) StudyLines(tree,i);
            for(int i=0;i<tree.Length;i++)
                if(tree[i]>=0 && StudyNode(tree[i],NodeRect(i)) && studyId!=tree[i]) studyGoal=studyId=tree[i];
            if(tree==sheets[2])
            {
                // 互斥方针不是前置关系，单独标在两列之间。
                Label(R(392,277,42,52),"或",18,gold,Center);
            }
        }

        void StudyPlan()
        {
            var goal=Tech.At(studyGoal);
            Label(R(144,209,550,51),"研究路线  ·  "+goal.Name,28,ivory,Left,true);
            if(StudyLink(R(780,208,190,53),"返回科技树")) { studyPlan=false; return; }
            var steps=M.ResearchRoute(studyGoal);
            int stride=Mathf.Min(62,390/steps.Count);
            for(int i=0;i<steps.Count;i++) PlanRow(steps[i],i,stride);
            if(steps.Count==1 && goal.LeadsTo.Count>0)
            {
                Label(R(145,343,300,44),"后续可解锁",19,muted);
                for(int i=0;i<goal.LeadsTo.Count;i++) PlanRow(goal.LeadsTo[i],i+2,62,true);
            }

            int total=M.PathCost(studyGoal), gap=Mathf.Max(0,total-M.Science);
            const int x=594,w=378;
            Fill(R(561,280,1,365),rule);
            string reason=M.ResearchLock(studyGoal);
            Label(R(x,271,w,36),reason!=""?"路线预览  ·  未学合计":goal.AnyTwo?"任二前置  ·  未学合计":"未学项目合计",19,muted);
            Label(R(x,313,w,40),reason!=""?$"{total} 点":total==0?"路线已完成":$"{total} 点   ·   "+(gap>0?$"还差 {gap} 点":$"学完余 {M.Science-total} 点"),24,ivory);
            if(total>0 && reason=="") Bar(x,366,w,M.Science/(float)total,gap==0?mint:gold);
            int rate=M.ScienceDelta, aides=M.Aides(1), slots=M.AideLevel(1);
            int? months=M.ResearchMonths(studyGoal,rate);
            string wait=reason!=""?reason:gap==0?"":months.HasValue?$"预计还需 {months} 次月结":"缺贵族，月末不产点数";
            Label(R(x,383,w,37),wait,20,rate==0?coral:gold);
            Label(R(x,451,w,40),$"天文台 {Manor.Grade(M.Level(1))}    贵族 {M.MainWorkers(1)}/{M.Capacity(1)}    助手 {aides}/{slots}",19,muted);
            string help;
            if(reason!="")
            {
                help=goal.AnyTwo?"前置任选两项。":"";
                if(goal.Excludes.Count>0)
                {
                    string names="";
                    foreach(int id in goal.Excludes) names+=(names.Length==0?"":"、")+Tech.At(id).Name;
                    help+=(help.Length==0?"":"\n")+"互斥："+names;
                }
            }
            else if(rate==0) help=aides>0?$"{aides} 名助手留岗，需派贵族才能恢复研究产出。":"先把一名贵族派到天文台。";
            else if(aides==M.Level(1))
                help=$"主岗每月 +{rate-M.AideBonus(1)-M.ScribeBonus} 点，助手 +{M.AideBonus(1)} 点。"+(M.ScribeBonus>0?"抄本 +1 点。":"")+(aides==Manor.MaxLevel?"助手已满。":"升级天文台后可扩建助手所。");
            else
            {
                int boosted=M.FacilityOutput(1,0,1);
                int? after=M.ResearchMonths(studyGoal,boosted);
                string saving=gap==0?"现有点数足够。":after==months?"所需月数不变。":$"预计提前 {months-after} 个月。";
                string cost=aides<slots?"已有空岗":(slots==0?"建所":"扩建")+$"需 {M.AideCost(1)} 金";
                help=$"加派 1 名助手：每月 {rate} → {boosted} 点\n{saving}\n{cost}，"+(M.SiteWorkers(-1,0)>0?"有闲置农奴。":"暂无闲置农奴。");
            }
            Label(R(x,495,w,116),help,20,rate==0?coral:ivory,TextAnchor.UpperLeft);
            Label(R(x,610,w,46),reason!=""?"仅供查阅":"按人手不变、不另花点数估算",17,muted);
        }

        // 金色表示已掌握；当前查看的项目只加亮边，悬停不覆盖掌握状态。
        void StudySurface(Rect r,bool known,bool active,Color normal)
        {
            bool over=Over(r);
            Color face=known ? (over?C(0x594829):C(0x433720))
                             : (over?C(0x375149):active?C(0x2b4540):normal);
            Fill(r,face);
            if(active) Stroke(r,ivory,2.5f);
            else if(known || over) Stroke(r,known?gold:muted,1.3f);
        }

        void PlanRow(int id,int pos,int stride,bool child=false)
        {
            Rect r=R(143,279+pos*stride,391,stride-7);
            bool here=id==studyId,known=M.Researched(id);
            var node=Tech.At(id);
            StudySurface(r,known,here,ink);
            Label(R(r.x+15,r.y,62,r.height),TreeName(id),18,muted);
            Label(R(r.x+84,r.y,166,r.height),node.Name,22,known?gold:ivory);
            string status=known?"已掌握":M.ResearchLock(id)!=""?LockTag(id):(M.CanResearch(id)?"可学  ":"")+node.Cost+" 点";
            Label(R(r.x+244,r.y,130,r.height),status,18,known?gold:M.CanResearch(id)?mint:muted,Right);
            if(!Hit(r)) return;
            studyId=id;
            if(child) studyGoal=id;
        }

        void StudyLines(int[] tree, int pos)
        {
            Rect end = NodeRect(pos);
            foreach (int parent in Tech.At(tree[pos]).Needs)
            {
                int from = System.Array.IndexOf(tree,parent);
                if (from < 0) continue; // 跨树项在右侧前置中点名，可直接查看。
                Rect start = NodeRect(from);
                Color color = M.Researched(tree[pos]) ? gold : tree[pos]==studyId ? ivory : M.Researched(parent) ? C(0x648875) : C(0x445751);
                if (pos/3-from/3==2 && from%3!=pos%3) continue;
                if (pos-from==6)
                {
                    // 同一基础科技的另一条支线，不经过中间的节点。
                    float x = start.x-20;
                    Line(start.x,start.center.y,x,start.center.y,color);
                    Line(x,start.center.y,x,end.center.y,color);
                    Line(x,end.center.y,end.x,end.center.y,color);
                    Jewel(end.x-4,end.center.y,7,color);
                }
                else
                {
                    float mid=(start.yMax+end.y)/2;
                    float dest=end.center.x+(from%3!=pos%3 ? -56 : 0);
                    Line(start.center.x,start.yMax,start.center.x,mid,color);
                    if (dest!=start.center.x) Line(start.center.x,mid,dest,mid,color);
                    Line(dest,mid,dest,end.y,color);
                    Jewel(dest,end.y-5,7,color);
                }
            }
        }

        string LockTag(int id) => M.IsExcluded(id)?"已锁定":id==Tech.WinterSeed?"已结束":"待开放";

        bool StudyNode(int id,Rect r)
        {
            var node=Tech.At(id);
            bool active=studyId==id,over=Over(r),known=M.Researched(id);
            bool held=M.ResearchLock(id)!="";
            bool open=!held && M.HasPrerequisites(id),ready=M.CanResearch(id);
            StudySurface(r,known,active,ready?C(0x23453a):open?C(0x1f3530):C(0x142422));
            if(!active && !over && !known)
            {
                if(ready) Fill(R(r.x,r.y,4,r.height),mint);
                else if(!open) Stroke(r,C(0x30423e),1);
            }
            float x=r.x+17,y=r.y;
            Label(R(x,y+10,135,41),node.Name,node.Name.Length>4?23:26,known?gold:active||open||over?ivory:muted,Left,true);
            string mark=known?"已掌握":held?LockTag(id):open?(ready?"可学  ":"")+node.Cost+" 点":node.Cost+" 点";
            Label(R(x+114,y+12,101,37),mark,17,known?gold:ready?mint:muted,Right);
            Label(R(x,y+53,222,35),node.Summary,18,known||open||active?ivory:muted);
            return Hit(r,held?M.ResearchLock(id):"");
        }

        // 未学先按当前人手算潜在收益；月结仍由庄园执行原判定。
        int Bonus(int id) => id switch
        {
            Tech.Granary => M.GranaryPotential,
            Tech.Weights => Manor.WeightsPotential(M.MainWorkers(3)),
            Tech.Muster when chapter.ProjectedGold>=0 && M.Researched(Tech.Camp) => M.MusterPotential,
            _ => 0
        };

        string AppliedEffect(int id,int site)
        {
            if (site>=0)
            {
                int price=M.UpgradeBudget(site,id);
                string grade=Manor.Grade(M.UpgradeTech(site)==id?M.Level(site)+1:3);
                string funds=M.Gold<price ? $"还差 {price-M.Gold} 金" : $"现有 {M.Gold} 金";
                return $"{M.SiteName(site)} {Manor.Grade(M.Level(site))} → {grade}  共 {price} 金  ·  {funds}";
            }
            if(Tech.UnlocksBuilding(id)) return "目前没有待升到该级的建筑";
            int bonus=Bonus(id);
            string prefix=M.Researched(id)?"本月":"按现状";
            switch(id)
            {
                case Tech.Granary:
                    return $"{M.Population} 名领民  ·  {prefix}省 {bonus} 粮"+(bonus==0?$"，还差 {10-M.Population} 人":"");
                case Tech.Weights:
                    int traders=M.MainWorkers(3);
                    return $"经商主岗 {traders} 人  ·  {prefix} +{bonus} 金"+(bonus==0?$"，还差 {2-traders} 人":"");
                case Tech.Muster:
                    if(!M.Researched(Tech.Camp)) return "先学营地规划，再按新容量核算补兵";
                    if(chapter.ProjectedGold<0 || (M.GoldShort && M.GoldRecovery==0)) return "预计缺金停补，本月额外补兵 0 人";
                    return $"在册 {M.Roster} / {M.TroopCap}  ·  {prefix}额外补 {bonus} 人";
                case Tech.Caravan: return "每年八月到访  ·  6 金买 13 粮";
                case Tech.Scribes: return M.MainWorkers(1)>0?"贵族在岗  ·  +1 点 / 月":"贵族未在岗";
                case Tech.Lime: return "新建住宅  6 → 5 金";
                case Tech.WinterSeed:
                    return chapter.Crisis==2?$"严冬霜损  ·  当前可抵消 {M.Workers(0)} 粮":"仅在严冬封路期间生效";
                case Tech.Audit: return M.Researched(id)?$"本月军费 {M.Upkeep} 金  ·  节省 {M.UpkeepSaved} 金":"超编部分照常计费，军费总额向上取整。";
                case Tech.Wedge: return "与合击训练叠加，进攻伤害再乘 1.08";
                case Tech.Recovery: return "伤兵下月归队，仍占编制，照付军费。";
                case Tech.Guides:
                case Tech.Survey:
                    int left=0, accessible=0;
                    for(int region=1;region<=District.Count;region++)
                    {
                        if(District.At(region).Lord!=(id==Tech.Survey) || M.Owns(region)) continue;
                        left++;
                        if(M.CanAttack(region)) accessible++;
                    }
                    return left==0?"适用的领土均已收复":$"适用地区尚余 {left} 处  ·  已接壤 {accessible} 处";
                default: return "";
            }
        }

        void SiteLink(Rect rect,int site)
        {
            string price=$"升{Manor.Grade(M.Level(site)+1)}需 {M.Cost(site)} 金";
            string link=(rect.width>300?"前往":"")+M.SiteName(site)+(rect.width<180?"\n":" · ")+price;
            if(!Button(rect,link,false,true,"查看建筑，不会自动扣费",rect.width>300?18:16)) return;
            if(site==0) Show(Page.Ledger);
            else OpenSite(site);
        }

        // 营造科技同时开放三个去处。每类只展示一栋；住宅优先当前选中或可直接升到目标级的那栋。
        readonly int[] studySites=new int[3];
        int StudySites(int id)
        {
            if(!Tech.UnlocksBuilding(id)) return 0;
            int site=M.UpgradeDestination(id,studySite);
            if(site<0) return 0;
            if(id!=Tech.Timber && id!=Tech.Stone)
            {
                studySites[0]=site;
                return 1;
            }
            int n=0;
            if(M.UpgradeBudget(1,id)>0) studySites[n++]=1;
            if(M.UpgradeBudget(0,id)>0) studySites[n++]=0;
            int house=-1;
            for(int i=5;i<=District.LastSite;i++)
            {
                if(M.UpgradeBudget(i,id)==0) continue;
                if(i==studySite) { house=i; break; }
                if(house<0 || M.Level(i)>M.Level(house)) house=i;
            }
            if(house>=0) studySites[n++]=house;
            return n;
        }

        void StudyDetail()
        {
            int id=studyId;
            var node=Tech.At(id);
            bool known=M.Researched(id), can=M.CanResearch(id), locked=!known && !M.HasPrerequisites(id);
            string reason=M.ResearchLock(id);
            bool preview=reason.Length!=0;
            int gift=id==Tech.Fields?1:id==Tech.Irrigation?2:0;
            bool free=chapter.CanClaimEventTech(gift);
            int count=StudySites(id);

            const int x=1045,w=405;
            Fill(R(1015,211,465,449),deep);
            Label(R(x,235,267,52),node.Name,35,gold,Left,true);
            Label(R(x+265,239,w-265,46),known?"已掌握":can?"":$"本项 {node.Cost} 点",20,known?gold:muted,Right);
            Label(R(x,297,w,85),node.Detail,20,ivory,TextAnchor.UpperLeft);
            Fill(R(x,385,w,1),rule);

            if((locked || node.AnyTwo || preview) && !studyPlan)
            {
                int learned=0;
                foreach(int parent in node.Needs) if(M.Researched(parent)) learned++;
                string title=node.AnyTwo?$"前置任选两项  ·  已掌握 {learned} 项":"前置科技";
                Label(R(x,397,w,34),title,18,muted);
                int k=0;
                float width=(w-10f*(node.Needs.Count-1))/node.Needs.Count;
                foreach(int p in node.Needs)
                {
                    Rect button=R(x+k++*(width+10),439,width,48);
                    bool shortName=node.Needs.Count>=3;
                    string caption=(shortName?"":M.Researched(p)?"已掌握 · ":TreeName(p)+" · ")+Tech.At(p).Name;
                    if(M.Researched(p))
                    {
                        StudySurface(button,true,false,ink);
                        Label(button,caption,18,gold,Center);
                        if(Hit(button)) studyId=p;
                    }
                    else if(Button(button,caption,false,true,"",18)) studyId=p;
                }
            }
            else if(studyPlan || count==0)
            {
                bool conditional=id is Tech.Granary or Tech.Weights or Tech.Muster;
                string effect="";
                if(count<2) effect=AppliedEffect(id,count==0?-1:studySites[0]);
                else for(int i=0;i<count;i++)
                {
                    int site=studySites[i];
                    effect+=(i==0?"":"  /  ")+$"{M.SiteName(site)} {M.UpgradeBudget(site,id)} 金";
                }
                if(preview) effect=reason;
                if(effect.Length>0)
                {
                    string label=preview?"当前限制":count>0?"升至目标等级的施工预算":conditional?"本月收益":
                        Tech.UnlocksBuilding(id)?"建筑现状":id is Tech.Guides or Tech.Survey?"适用地区":"效果";
                    Label(R(x,403,w,31),label,18,muted);
                    Label(R(x,435,w,64),effect,count>2?17:19,count>0?gold:conditional && Bonus(id)==0?coral:ivory);
                }
            }
            else
            {
                Label(R(x,405,w,34),known?"升级预算":"升级建筑（另付金币）",18,muted);
                string next=M.SiteName(studySites[0]);
                for(int i=1;i<count;i++) next+="、"+M.SiteName(studySites[i]);
                Label(R(x,443,w,49),known?$"现有 {M.Gold} 金":next,22,ivory);
            }

            if(studyGoal!=id)
            {
                if(Button(R(x,514,w,49),"返回目标  ·  "+Tech.At(studyGoal).Name,false,true,"",19))
                    studyId=studyGoal;
            }
            else if(preview && !studyPlan)
            {
                string why=reason;
                if(!M.IsExcluded(id) && node.Excludes.Count>0)
                    why+="  ·  与"+Tech.At(node.Excludes[0]).Name+"互斥";
                Label(R(x,509,w,55),why,18,M.IsExcluded(id)?coral:gold);
            }
            else if(!known && !can && !studyPlan)
            {
                int gap=M.PathCost(id)-M.Science;
                int? months=M.ResearchMonths(id,M.ScienceDelta);
                string time=gap<=0?"点数足够，先学前置":months==null?(M.Aides(1)>0?"助手留岗，缺贵族停产":"请派贵族到天文台")+ $"  ·  差 {gap} 点":
                    (locked?"整条路线":"")+$"还差 {gap} 点  ·  约 {months} 个月";
                Label(R(x,512,w,49),time,20,gap<=0?mint:ivory);
            }
            else if(!studyPlan)
            {
                if(StudyLink(R(x+72,509,w-144,51),count>0?"查看路线与预算":"查看研究路线")) studyPlan=true;
            }

            var action=R(x,577,w,60);
            if(free && StudyLink(R(1020,183,455,42),"事件图鉴可免费获得")) OpenEvents(gift);
            if(can)
            {
                if(Button(action,$"研究  ·  {node.Cost} 点",true))
                {
                    if(id is Tech.Medicine or Tech.Fortify) studyConfirm=true;
                    else if(M.Research(id))
                    {
                        pending=Cue.Research;
                        Feedback();
                    }
                }
            }
            else if(known && count>0)
            {
                float width=(w-9f*(count-1))/count;
                for(int i=0;i<count;i++) SiteLink(R(x+i*(width+9),577,width,60),studySites[i]);
            }
            else if(studyGoal!=id && known)
                Label(action,M.CanResearch(studyGoal)?"目标已可研究":"前置已掌握",20,M.CanResearch(studyGoal)?mint:gold,Center);
            else if(!known && !studyPlan)
            {
                if(Button(action,"查看研究路线",true)) studyPlan=true;
            }
            else if(!known)
                Label(action,preview?"仅供查阅":locked?"在左侧选择前置科技":M.ScienceDelta==0?"先派贵族到天文台":"等待下次月结或调配人手",20,muted,Center);
        }
    }
}
