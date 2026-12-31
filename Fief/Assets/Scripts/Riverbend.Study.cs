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
        static readonly string[] branches = { "农 耕", "商 贸", "营 造", "军 备", "侦 察", "战 术" };
        static readonly int[] symbols = { 0, 1, 5, 6, 7, 3 };
        int studyId, studyGoal, studySite;
        Manor studyOwner;
        int[] CurrentTree => Tech.Military(studyId) ? military : economy;
        static string TreeName(int id) => Tech.Military(id) ? "军事" : "经济";
        static bool OnRoute(int goal,int item)
        {
            var route=Tech.At(goal).Route;
            for(int i=0;i<route.Count;i++) if(route[i]==item) return true;
            return false;
        }

        // 同一局只记住未完成的查阅目标；重开、读档、换目标不会继承其他局的定位。
        void BeginStudy(int target)
        {
            noteTime = -10;
            studyPlan=false;
            studySite = page == Page.Site ? selected : -1;
            if (studySite>0)
            {
                int needed=M.UpgradeTech(studySite);
                if(needed>=0) target=needed;
            }
            else if (studyOwner==M && !M.Researched(studyGoal)) target=studyGoal;
            else if (!M.CanResearch(target))
            {
                target=FirstStudy(economy);
                int alternative=FirstStudy(military);
                if (M.Researched(target) || (!M.CanResearch(target) && M.CanResearch(alternative)))
                    target=alternative;
            }
            studyOwner=M;
            studyGoal = studyId = target;
        }

        int FirstStudy(int[] ids)
        {
            foreach(int id in ids) if(M.CanResearch(id)) return id;
            foreach(int id in ids) if(!M.Researched(id) && M.HasPrerequisites(id)) return id;
            foreach(int id in ids) if(!M.Researched(id)) return id;
            return ids[0];
        }

        // 总览用于选科技，路线页用于拆解目标。两者共用右侧的研究操作。
        bool studyPlan;
        static Rect NodeRect(int pos) => R(142 + pos%3*292, 251 + pos/3*145, 250, 103);

        void TreeTab(Rect rect, string title, int[] ids)
        {
            bool current=ids==CurrentTree;
            if(current) Fill(R(rect.x+20,180,rect.width-40,4),gold);
            Label(rect,title,26,current||Over(rect)?gold:muted,Center);
            if(Over(rect))
            {
                int learned=0,ready=0;
                foreach(int id in ids)
                {
                    if(M.Researched(id)) learned++;
                    else if(M.CanResearch(id)) ready++;
                }
                tooltip=$"已掌握 {learned}/{ids.Length} 项，当前可研究 {ready} 项";
            }
            if(!Hit(rect)) return;
            studyPlan=false;
            if(current) return;
            if(Tech.Military(studyGoal)==(ids==military)) { studyId=studyGoal; return; }
            foreach(int id in ids)
                if(!M.Researched(id) && OnRoute(studyGoal,id)) { studyId=id; return; }
            studyGoal=studyId=FirstStudy(ids);
        }

        void Study()
        {
            Panel(R(78,93,1444,705));
            Icon(2,146,139,1.1f,gold);
            Label(R(180,108,170,62),"科技树",36,ivory,Left,true);
            Fill(R(116,182,1368,1),rule);
            TreeTab(R(358,109,168,64),"经济",economy);
            TreeTab(R(560,109,168,64),"军事",military);
            float pointsX=1254-M.Science.ToString().Length*22;
            Label(R(pointsX-104,112,90,56),"科技点",21,muted,Right);
            Label(R(pointsX,108,1260-pointsX,62),M.Science.ToString(),36,gold);
            Label(R(1282,112,125,56),M.ScienceDelta==0?"缺少贵族":$"+{M.ScienceDelta} / 月",22,M.ScienceDelta==0?coral:mint);
            if(Over(R(pointsX-104,108,1500-pointsX,60))) tooltip=$"双树共用，本月不花点数则下月有 {M.Science+M.ScienceDelta} 点";
            if (X(1430,121)) { Close(); return; }

            if(studyPlan) StudyPlan();
            else StudyBoard();
            StudyDetail();

            Fill(R(116,683,1368,1),rule);
            if(StudyLink(R(126,706,200,56),"天文台与助手所")) OpenSite(1);
            if(StudyLink(R(346,706,156,56),"回地图派工"))
            {
                Show(Page.None);
                FocusSite(1);
            }
            string back=studySite>0?"返回"+M.SiteName(studySite):"返回庄园";
            if(Button(R(1230,708,231,52),back)) Close();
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
            var tree=CurrentTree;
            for(int col=0;col<3;col++)
            {
                int branch=col+(tree==military?3:0);
                float x=NodeRect(col).center.x;
                Icon(symbols[branch],x-47,221,.78f,gold);
                Label(R(x-23,198,112,46),branches[branch],22,gold,Left,true);
            }
            for(int i=0;i<tree.Length;i++) StudyLines(tree,i);
            for(int i=0;i<tree.Length;i++)
                if(StudyNode(tree[i],NodeRect(i)) && studyId!=tree[i]) studyGoal=studyId=tree[i];
        }

        void StudyPlan()
        {
            var goal=Tech.At(studyGoal);
            Label(R(144,209,550,51),"研究路线  ·  "+goal.Name,28,ivory,Left,true);
            if(StudyLink(R(780,208,190,53),"返回科技树")) { studyPlan=false; return; }
            var steps=goal.Route;
            for(int i=0;i<steps.Count;i++) PlanRow(steps[i],i);
            if(steps.Count==1 && goal.LeadsTo.Count>0)
            {
                Label(R(145,343,300,44),"后续可解锁",19,muted);
                for(int i=0;i<goal.LeadsTo.Count;i++) PlanRow(goal.LeadsTo[i],i+2,true);
            }

            int total=M.PathCost(studyGoal), gap=Mathf.Max(0,total-M.Science);
            const int x=594,w=378;
            Fill(R(561,280,1,365),rule);
            Label(R(x,271,w,36),"未学项目合计",19,muted);
            Label(R(x,313,w,40),total==0?"路线已完成":$"{total} 点   ·   "+(gap>0?$"还差 {gap} 点":$"学完余 {M.Science-total} 点"),24,ivory);
            if(total>0) Bar(x,366,w,M.Science/(float)total,gap==0?mint:gold);
            int rate=M.ScienceDelta, aides=M.Aides(1), slots=M.AideLevel(1);
            int? months=M.ResearchMonths(studyGoal,rate);
            string wait=gap==0?"":months.HasValue?$"预计还需 {months} 次月结":"缺贵族，月末不产点数";
            Label(R(x,383,w,37),wait,20,rate==0?coral:gold);
            Label(R(x,451,w,40),$"天文台 {Manor.Grade(M.Level(1))}    贵族 {M.MainWorkers(1)}/{M.Capacity(1)}    助手 {aides}/{slots}",19,muted);
            string help;
            if(rate==0) help=aides>0?$"{aides} 名助手留岗，需派贵族才能恢复研究产出。":"先把一名贵族派到天文台。";
            else if(aides==M.Level(1))
                help=$"主岗每月 +{rate-M.AideBonus(1)} 点，助手 +{M.AideBonus(1)} 点。"+(aides==Manor.MaxLevel?"助手已满。":"升级天文台后可扩建助手所。");
            else
            {
                int boosted=M.FacilityOutput(1,0,1);
                int? after=M.ResearchMonths(studyGoal,boosted);
                string saving=gap==0?"现有点数足够。":after==months?"所需月数不变。":$"预计提前 {months-after} 个月。";
                string cost=aides<slots?"已有空岗":(slots==0?"建所":"扩建")+$"需 {M.AideCost(1)} 金";
                help=$"加派 1 名助手：每月 {rate} → {boosted} 点\n{saving}\n{cost}，"+(M.SiteWorkers(-1,0)>0?"有闲置农奴。":"暂无闲置农奴。");
            }
            Label(R(x,495,w,116),help,20,rate==0?coral:ivory,TextAnchor.UpperLeft);
            Label(R(x,610,w,46),"按人手不变、不另花点数估算",17,muted);
        }

        void PlanRow(int id,int pos,bool child=false)
        {
            Rect r=R(143,279+pos*62,391,54);
            bool here=id==studyId,known=M.Researched(id);
            var node=Tech.At(id);
            Fill(r,Over(r)?C(0x375149):here?C(0x433d29):ink);
            if(here) Stroke(r,gold,2);
            Label(R(r.x+15,r.y,62,r.height),TreeName(id),18,muted);
            Label(R(r.x+84,r.y,166,r.height),node.Name,22,here?gold:ivory);
            string status=known?"已掌握":(M.CanResearch(id)?"可学  ":"")+node.Cost+" 点";
            Label(R(r.x+244,r.y,130,r.height),status,18,M.CanResearch(id)?mint:muted,Right);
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
                Color color = tree[pos]==studyId ? gold : M.Researched(parent) ? C(0x648875) : C(0x445751);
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

        bool StudyNode(int id,Rect r)
        {
            var node=Tech.At(id);
            bool active=studyId==id,over=Over(r),known=M.Researched(id);
            bool open=M.HasPrerequisites(id),ready=M.CanResearch(id);
            Fill(r,over?C(0x354d43):active?C(0x423c29):known?C(0x1c342e):ready?C(0x23453a):open?C(0x1f3530):C(0x142422));
            if(active || over) Stroke(r,gold,active?2.5f:1);
            else if(ready) Fill(R(r.x,r.y,4,r.height),mint);
            else if(!open) Stroke(r,C(0x30423e),1);
            float x=r.x+17,y=r.y;
            Label(R(x,y+10,135,41),node.Name,26,active||open||over?ivory:muted,Left,true);
            string mark=known?"已掌握":open?(ready?"可学  ":"")+node.Cost+" 点":"";
            Label(R(x+114,y+12,101,37),mark,17,ready?mint:muted,Right);
            Label(R(x,y+53,222,35),node.Summary,18,open||active?ivory:muted);
            return Hit(r);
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
            if (site>0)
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
                case Tech.Scouts: return "只提前预警，不改变敌军的齐射节奏";
                case Tech.Shields: return "防守时生效，不会自动切换战术";
                case Tech.Screen: return "奇袭失败时也能减伤";
                default: return "仅在选择进攻时生效";
            }
        }

        void SiteLink(Rect rect,int site)
        {
            string price=$"升{Manor.Grade(M.Level(site)+1)}需 {M.Cost(site)} 金";
            string link=(rect.width>300?"前往":"")+M.SiteName(site)+" · "+price;
            if(Button(rect,link,false,true,"查看建筑，不会自动扣费",rect.width>300?18:16)) OpenSite(site);
        }

        void StudyDetail()
        {
            int id=studyId;
            var node=Tech.At(id);
            bool known=M.Researched(id), can=M.CanResearch(id), locked=!known && !M.HasPrerequisites(id);
            int site=Tech.UnlocksBuilding(id)?M.UpgradeDestination(id,studySite):-1;
            int house=-1;
            if((id is Tech.Timber or Tech.Stone) && M.UpgradeBudget(1,id)>0)
            {
                if(site>1) house=site;
                else for(int i=5;i<=District.LastSite;i++)
                    if(M.UpgradeBudget(i,id)>0) { house=i; break; }
            }

            const int x=1045,w=405;
            Fill(R(1015,211,465,449),deep);
            Label(R(x,235,267,52),node.Name,35,gold,Left,true);
            Label(R(x+265,239,w-265,46),known?"已掌握":can?"":$"本项 {node.Cost} 点",20,known?mint:muted,Right);
            Label(R(x,297,w,85),node.Detail,20,ivory,TextAnchor.UpperLeft);
            Fill(R(x,385,w,1),rule);

            if(locked && !studyPlan)
            {
                Label(R(x,397,w,34),"前置科技",18,muted);
                int k=0;
                foreach(int p in node.Needs)
                {
                    string prefix=M.Researched(p)?"已学":TreeName(p);
                    if(Button(R(x+k++*208,439,197,48),prefix+" · "+Tech.At(p).Name,false,true,"",18))
                        studyId=p;
                }
            }
            else if(studyPlan || site<=0)
            {
                bool conditional=id is Tech.Granary or Tech.Weights or Tech.Muster;
                string effect=house>0?$"天文台 {M.UpgradeBudget(1,id)} 金  /  {M.SiteName(house)} {M.UpgradeBudget(house,id)} 金":AppliedEffect(id,site);
                Label(R(x,403,w,31),site>0?"施工预算":conditional?"本月收益":"生效条件",18,muted);
                Label(R(x,435,w,64),effect,19,site>0?gold:conditional && Bonus(id)==0?coral:ivory);
            }
            else
            {
                Label(R(x,405,w,34),known?"可前往施工":"研究后另付金币升级",18,muted);
                string next=house>0?"天文台、住宅":M.SiteName(site);
                Label(R(x,443,w,49),known?$"现有 {M.Gold} 金":next,22,ivory);
            }

            if(studyGoal!=id)
            {
                if(Button(R(x,514,w,49),"返回目标  ·  "+Tech.At(studyGoal).Name,false,true,"",19))
                    studyId=studyGoal;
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
                if(StudyLink(R(x+72,509,w-144,51),site>0?"查看路线与预算":"查看研究路线")) studyPlan=true;
            }

            var action=R(x,577,w,60);
            if(can)
            {
                if(Button(action,$"研究  ·  {node.Cost} 点",true) && M.Research(id))
                {
                    pending=Cue.Research;
                    Feedback();
                }
            }
            else if(known && site>0)
            {
                if(house>0)
                {
                    SiteLink(R(x,577,196,60),1);
                    SiteLink(R(x+209,577,196,60),house);
                }
                else SiteLink(action,site);
            }
            else if(studyGoal!=id && known)
                Label(action,M.CanResearch(studyGoal)?"目标已可研究":"这项前置已完成",20,mint,Center);
            else if(!known && !studyPlan)
            {
                if(Button(action,"查看研究路线",true)) studyPlan=true;
            }
            else if(!known)
                Label(action,locked?"在左侧选择前置科技":M.ScienceDelta==0?"先派贵族到天文台":"等待下次月结或调配人手",20,muted,Center);
        }
    }
}
