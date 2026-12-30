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
        int[] CurrentTree => Tech.Military(studyId) ? military : economy;

        void BeginStudy(int target)
        {
            noteTime = -10;
            studySite = page == Page.Site ? selected : -1;
            if (studySite>0 && M.UpgradeTech(studySite)>=0) target=M.UpgradeTech(studySite);
            if (studySite<0 && !M.CanResearch(target))
            {
                for (int i=0; i<Tech.Count; i++)
                    if (M.CanResearch(i)) { target=i; break; }
            }
            studyGoal = studyId = target;
        }

        static Rect NodeRect(int pos) => R(164 + pos%3*292, 265 + pos/3*139, 246, 103);

        void TreeTab(Rect rect, string title, int[] ids)
        {
            int learned = 0, ready = 0;
            foreach (int id in ids)
            {
                if (M.Researched(id)) learned++;
                else if (M.CanResearch(id)) ready++;
            }
            if (Button(rect, $"{title}   {learned} / {ids.Length}", ids == CurrentTree, true,
                $"已掌握 {learned} 项，当前可研究 {ready} 项"))
            {
                studyGoal = studyId = ids[0];
                foreach (int id in ids)
                    if (M.CanResearch(id)) { studyGoal = studyId = id; break; }
            }
        }

        void Study()
        {
            Panel(R(98,102,1404,688));
            Icon(2,155,151,1.17f,gold);
            Label(R(189,120,218,62),"科技树",36,ivory,Left,true);
            TreeTab(R(417,128,182,48),"经济",economy);
            TreeTab(R(612,128,182,48),"军事",military);
            Label(R(809,125,154,52),M.NeedsResearch?$"共 {M.AvailableResearch} 项可研究":"全部掌握",17,mint,Center);
            Label(R(984,123,226,54),$"科技点   {M.Science}",26,gold);
            Label(R(1192,126,219,48),$"每月 +{M.ScienceDelta}   ·   两树共用",18,muted,Right);
            if (X(1430,129)) { Close(); return; }
            Divide(132,197,1336);

            var tree = CurrentTree;
            for (int col=0; col<3; col++)
            {
                int branch = col + (tree == military ? 3 : 0);
                float x = NodeRect(col).center.x;
                Icon(symbols[branch],x-47,231,.8f,gold);
                Label(R(x-23,208,112,46),branches[branch],22,gold,Left,true);
            }
            for (int i=0; i<tree.Length; i++) StudyLines(tree,i);
            for (int i=0; i<tree.Length; i++)
                if (StudyNode(tree[i],NodeRect(i))) studyGoal = studyId = tree[i];

            if (tree == economy)
            {
                var r = NodeRect(8);
                Divide(r.x+15,r.y+6,r.width-30);
                Label(R(r.x,r.y+15,r.width,79),"研究解锁等级后\n到对应建筑付金币升级",18,muted,Center);
            }
            StudyDetail();
            Divide(132,677,1336);
            Label(R(140,694,530,33),$"天文台 {Manor.Grade(M.Level(1))}    贵族 {M.MainWorkers(1)}/{M.Capacity(1)}    助手 {M.Aides(1)}/{M.AideLevel(1)}    每月 +{M.ScienceDelta} 点",20,ivory);
            Label(R(140,730,640,32),M.MainWorkers(1)==0 ? "把贵族拖到天文台，月末才能获得科技点。" :
                M.Aides(1)>0?$"助手贡献 +{M.AideBonus(1)} 点，已计入月末产出。":
                M.AideLevel(1)>0?"助手所有空岗，可派农奴协助研究。":"可建助手所，派农奴协助贵族研究。",17,muted);
            if (Button(R(811,701,180,51),"回地图派工"))
            {
                Show(Page.None);
                FocusSite(1);
            }
            if (Button(R(1007,701,205,51),"天文台与助手所")) OpenSite(1);
            string back = studySite>0 ? "返回"+M.SiteName(studySite) : "返回庄园";
            if (Button(R(1228,701,235,51),back)) Close();
        }

        void StudyLines(int[] tree, int pos)
        {
            Rect end = NodeRect(pos);
            foreach (int parent in Tech.At(tree[pos]).Needs)
            {
                int from = System.Array.IndexOf(tree,parent);
                if (from < 0) continue; // 跨树项在卡片上点名，右侧可直达。
                Rect start = NodeRect(from);
                Color color = M.Researched(parent) ? mint : tree[pos]==studyId ? gold : brass;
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

        bool StudyNode(int id, Rect r)
        {
            var node = Tech.At(id);
            bool active = studyId == id, over = Over(r), known = M.Researched(id);
            bool open = M.HasPrerequisites(id), ready = M.CanResearch(id);
            bool parent = false;
            foreach (int p in Tech.At(studyId).Needs) if (p == id) parent = true;
            Color rim = active || over ? gold : known ? mint : parent ? gold : ready ? brass : C(0x52665e);
            Fill(r, over ? C(0x415544) : active ? C(0x423e29) : known ? C(0x22473b) : open ? C(0x213832) : C(0x152725));
            Stroke(r,rim,active?3:1.4f);
            if (active) Stroke(In(r,5),rule,1);
            float x = r.x+16, y = r.y;
            Label(R(x,y+6,150,39),node.Name,25,active||ready||known?ivory:muted,Left,true);
            Label(R(x+138,y+8,75,34),known?"已掌握":node.Cost+" 点",17,known?mint:gold,Right);
            Label(R(x,y+42,217,25),node.Summary,17,ivory);
            string state = known?(Tech.UnlocksBuilding(id)?"已开放升级":"已生效"):!open?"待解锁":ready?"可研究":$"差 {node.Cost-M.Science} 点";
            foreach (int p in node.Needs)
                if (Tech.Military(p)!=Tech.Military(id) && !M.Researched(p))
                    state = "还需"+(Tech.Military(p)?"军事":"经济")+" · "+Tech.At(p).Name;
            Color tint = known ? mint : ready ? gold : muted;
            Jewel(x+5,y+82,7,tint,!known && !ready);
            Label(R(x+18,y+68,198,27),state,16,tint);
            return Hit(r);
        }

        string StudyStatus(int id, int site)
        {
            if (site>0) return "升级资格已开放，建筑还需另付金币。";
            return id switch
            {
                Tech.Granary => $"本月 {M.Population} 人计粮，公仓节省 {M.GrainSaved} 粮。",
                Tech.Weights => $"交易所主岗 {M.MainWorkers(3)} 人，本月额外 +{M.TradeBonus} 金。",
                Tech.Muster => $"实兵 {M.Troops} 人，本月额外补兵 {(chapter.ProjectedGold<0?0:M.MusterBonus)} 人。",
                Tech.Scouts => "齐射预警已提前至 4 秒。",
                Tech.Guides or Tech.Survey => "对应地形的军力加成已生效。",
                Tech.Assault or Tech.Screen or Tech.Shields => "使用对应战术时自动生效。",
                _ => "已开放升级。新建建筑仍从Ⅰ级开始。"
            };
        }

        void StudyDetail()
        {
            int id = studyId;
            var node = Tech.At(id);
            bool known = M.Researched(id), can = M.CanResearch(id);
            int total = M.PathCost(id), gap = Mathf.Max(0,total-M.Science);
            Rect r=R(1034,219,430,432);
            Fill(r,C(0x0d1d1b)); Stroke(r,rule);
            const int x=1058, w=382;
            Label(R(x,235,254,49),node.Name,32,gold,Left,true);
            Label(R(x+248,238,134,44),known?"已掌握":$"本项 {node.Cost} 点",19,known?mint:ivory,Right);
            Label(R(x,291,w,89),node.Detail,19,ivory);
            Divide(x,388,w);
            Label(R(x,399,w,32),node.Needs.Count==0?"基础科技   ·   无需前置":"研究前置   ·   点击查看",17,muted);
            int k=0;
            foreach (int p in node.Needs)
            {
                string prefix = M.Researched(p) ? "已学" : Tech.Military(p) ? "军事" : "经济";
                if (Button(R(x+(k++)*196,439,186,43),prefix+" · "+Tech.At(p).Name,!M.Researched(p),true,
                    M.Researched(p)?"查看已掌握的科技":"查看前置，不会自动研究",17))
                    studyId=p;
            }
            if (node.Needs.Count==0)
            {
                string next="";
                for(int child=0;child<Tech.Count;child++)
                    foreach(int p in Tech.At(child).Needs)
                        if (p==id) next+=(next==""?"通往 ":"、")+Tech.At(child).Name;
                Label(R(x,435,w,46),next,17,muted);
            }
            int site=known && Tech.UnlocksBuilding(id) ? M.UpgradeDestination(id,studySite) : -1;
            string cost;
            if (known) cost=StudyStatus(id,site);
            else if (node.Needs.Count==0)
                cost=gap>0 ? $"当前有 {M.Science} 点   ·   还差 {gap} 点" : $"研究后剩余 {M.Science-total} 点";
            else cost=$"含未学前置共 {total} 点   ·   "+(gap==0 ? "点数足够" : $"还差 {gap} 点");
            Label(R(x,492,w,34),cost,18,gap==0?mint:ivory);
            if (studyGoal!=id)
            {
                if (Button(R(x,532,w,36),"返回目标  ·  "+Tech.At(studyGoal).Name,false,true,"",17))
                    studyId=studyGoal;
            }
            else
            {
                string hint = gap==0 ? (known?"":can?"研究立即完成，不会推进月份。":"点亮的前置可以直接查看。") :
                    M.ScienceDelta==0?"天文台无人，先回地图派工。" : $"按当前产出，还需 {(gap+M.ScienceDelta-1)/M.ScienceDelta} 次月结。";
                Label(R(x,529,w,38),hint,17,muted);
            }
            if (site>0)
            {
                string link=$"前往{M.SiteName(site)}   ·   升{Manor.Grade(M.Level(site)+1)}需 {M.Cost(site)} 金";
                if (Button(R(x,579,w,51),link,false,true,"查看建筑，不会自动扣费",18)) OpenSite(site);
                return;
            }
            if (known && studyGoal!=id)
            {
                Label(R(x,579,w,51),M.CanResearch(studyGoal)?"目标已可研究":"可返回查看剩余前置和点数",18,mint,Center);
                return;
            }
            string action = can ? $"研究「{node.Name}」  ·  {node.Cost} 点" :
                known ? "已掌握" : !M.HasPrerequisites(id) ? "请先研究上方前置" : M.ResearchReason(id);
            if (Button(R(x,579,w,51),action,can,can))
            {
                if (M.Research(id)) pending=Cue.Research;
                Feedback();
            }
        }
    }
}
