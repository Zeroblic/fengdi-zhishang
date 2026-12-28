using System;
using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        int edit = -1, slide=-1, discharge;
        string number = "";
        void SetJob(int j,int target)
        {
            edit = -1;
            int before = M.Workers(j);
            M.Assign(j,target);
            int after = M.Workers(j);
            if (after != before) pending = after > before ? Cue.More : Cue.Less;
            else if (target != before) pending = Cue.Unavailable;
            Feedback();
        }
        void EditNumber(Event e)
        {
            if(e.keyCode==KeyCode.Backspace && number.Length>0) number=number.Substring(0,number.Length-1);
            else if(e.keyCode==KeyCode.Return || e.keyCode==KeyCode.KeypadEnter)
            {
                if(int.TryParse(number,out int n)) SetJob(edit,n);
                edit=-1;
            }
            else if(e.character>='0' && e.character<='9' && number.Length<3) number+=e.character;
            e.Use();
        }
        void Stepper(float x,float y,int j)
        {
            int n=M.Workers(j);
            if(Button(R(x,y,42,41),"−",false,n>0,"撤下一人，保持闲置",24))SetJob(j,n-1);
            Rect input=R(x+48,y,88,41); Fill(input,deep); Stroke(input,edit==j?gold:rule);
            Label(input,edit==j?number+"|":$"{n} / {M.Slots(j)}",21,ivory,Center);
            if(Hit(input,"输入人数，回车确认")) {edit=j;number="";}
            if(Button(R(x+142,y,42,41),"+",false,true,M.Available(j)>0?$"可再派 {M.Available(j)} 人":"尝试增派，查看限制",24)) SetJob(j,n+1);
        }
        void Slider(float x,float y,int j)
        {
            int cap=M.Slots(j);
            Rect r=R(x,y,172,26);
            float p=(float)M.Workers(j)/cap;
            Bar(x,y+10,172,p,brass); Jewel(x+p*172,y+12,12,gold);
            if(Hit(r,"拖动改变实际在岗人数")) slide=j;
            if(slide==j && (pointerUsed || Event.current.type==EventType.MouseDrag))
            {
                int n=Mathf.RoundToInt(Mathf.Clamp01((mouse.x-x)/172)*cap);
                if(n!=M.Workers(j)) SetJob(j,n);
            }
            if(Event.current.rawType==EventType.MouseUp)slide=-1;
        }
        void People()
        {
            Rect r=R(346,120,908,671);
            Head(r,"领民与岗位",$"人口 {M.Population}     /     已入住 {M.Housed}     /     闲置 {M.Idle}     /     帐篷 {M.Tents}");
            if(Button(R(380,239,190,43),"岗位调配",tab==0)) tab=0;
            if(Button(R(581,239,190,43),"住房安置",tab==1)) { tab=1; edit=-1; }
            Label(R(800,237,417,46),$"住房空间   {M.HousingUsed} / {M.HousingCap}     全员需 {M.HousingNeeded}",19,muted,Right);
            if(tab==1)
            {
                for(int i=0;i<3;i++)
                {
                    int x=380+284*i;
                    Fill(R(x,308,269,187),C(0x213831)); Stroke(R(x,308,269,187),rule);
                    Label(R(x,317,269,46),ranks[i],28,ivory,Center,true);
                    Label(R(x,365,269,38),$"{M.Count(i)} 人   ·   每人占 {TrialBalance.Space[i]} 空间",18,gold,Center);
                    Label(R(x,408,269,66),$"入住 {M.Count(i)-M.Waiting(i)}   /   帐篷 {M.Waiting(i)}\n消耗 {M.Count(i)*TrialBalance.Ration} 粮 / 月",18,muted,Center);
                }
                Label(R(382,508,823,69),"住房全庄共用。先来先住，暂时住不下的人保留顺序。\n帐篷里的人仍消耗口粮，入住后才能上岗。",20,ivory);
                int n=0;
                for(int i=5;i<=9;i++)
                {
                    if(M.Level(i)>0 && M.JobOf(i)<0)
                    {
                        if(Button(R(382+167*n++,608,156,47),M.SiteName(i)+"  "+M.Capacity(i),false,true,"查看或升级",17))OpenSite(i);
                    }
                }
                for(int i=7;i<=9;i++) if(M.Level(i)==0)
                {
                    if(Button(R(381,700,246,52),"寻找住宅用地",true)){OpenSite(i);choice=0;}
                    break;
                }
                Label(R(660,701,555,48),M.FoodShort?"缺粮生效：全庄暂停自然增长":"自然增长只看已入住人数，新生儿从下月计粮",18,M.FoodShort?coral:muted,Right);
                return;
            }
            for(int j=0;j<4;j++)
            {
                int y=293+j*86;
                Fill(R(380,y,840,79),C(j%2==0?0x213932:0x1c302b));
                Icon(j,409,y+38,.94f,gold);
                Label(R(438,y+4,210,37),jobs[j],22,ivory);
                string who=j==0?"农奴 / 自由民":j==2?"贵族":"自由民 / 贵族";
                Label(R(438,y+36,181,35),who,16,muted);
                Stepper(596,y+6,j);
                Slider(602,y+48,j);
                string detail="";
                for(int c=0;c<3;c++)if(M.AtJob(j,c)>0)detail+=ranks[c]+M.AtJob(j,c)+" ";
                Label(R(801,y+5,205,32),detail==""?"无人":detail,16,ivory);
                string rate=j==0?$"收成 {M.Harvest-chapter.WinterLoss} 粮":j==1?$"收入 {M.Workers(j)*M.Yield(3)} 金":j==2?$"研究 {M.ScienceDelta} 点":$"训练 +{M.Workers(3)*M.Yield(2)}";
                Label(R(801,y+38,185,30),rate,17,gold);
                if(Button(R(993,y+17,99,43),M.High(j)?"优先":"普通",M.High(j),true,"仅影响自动补缺顺序",17)) {M.SetHigh(j,!M.High(j));Feedback();}
                if(Button(R(1100,y+17,108,43),"解锁 "+M.Locked(j),false,M.Locked(j)>0,"解除手动锁，不改变当前工作",17)) {M.Unlock(j); Feedback();}
            }
            Label(R(380,643,841,43),$"手动撤下的 {M.Held} 人保留闲置；一键分配会重新安排。手动上岗锁定资源，不锁定建筑。",17,muted);
            if(Button(R(380,704,211,54),"自动填岗："+(M.Auto?"开":"关"),M.Auto)) { M.SetAuto(!M.Auto); pending=Cue.Auto; Feedback(); }
            if(Button(R(603,704,173,54),"全部解锁")){M.Unlock();Feedback();}
            if(Button(R(788,704,211,54),"一键分配",true)){M.Fill(); pending=Cue.Auto; Feedback();}
            if(Button(R(1011,704,209,54),"返回庄园")) Close();
        }
        void OpenSite(int id) { overview=false;ResetMap();Show(Page.Site,id); }
        Rect SiteRect()
        {
            var p=Anchor(selected);
            return R(p.x<810 ? Mathf.Min(p.x+112,1123) : Mathf.Max(35,p.x-566), Mathf.Clamp(p.y-225,115,340),455,447);
        }
        void SitePanel()
        {
            int id=selected, lv=M.Level(id), job=M.JobOf(id);
            Rect r=SiteRect();
            float x=r.x+32,y=r.y;
            string tag=id==9?"河岸   /   肥沃地":"农舍区   /   普通地";
            Head(r,lv==0?"选择建筑":M.SiteName(id)+(lv==2?"  Ⅱ":"  Ⅰ"),tag);
            if(lv==0)
            {
                if(Button(R(x,y+126,188,51),"住宅",choice==0))choice=0;
                if(Button(R(x+202,y+126,188,51),"农田",choice==1))choice=1;
                string effect=choice==0?$"新增 7 空间，全庄共用。\n目前等房 {M.Tents} 人，建成即安排入住。":
                    $"新增 4 岗，每人产 {(id==9?5:4)} 粮 / 月。\n农奴、自由民可耕种，优先转入高产田。";
                Label(R(x,y+184,391,92),effect,19,ivory);
                Label(R(x,y+270,391,68),id==9?"河岸肥沃：每岗多产 1 粮。住宅无加成。":"该地块无额外加成。建成后可拆，不退金币。",17,gold);
                if(Button(R(x,y+350,391,61),M.CanBuild(id)?$"建造{(choice==0?"住宅":"农田")}   ·   {M.Cost(id)} 金":M.BuildReason(id),true,M.CanBuild(id)))
                { if(M.Build(id,choice==1)){pending=Cue.Build; changedSite=id; changedAt=Now;} Feedback(); Show(Page.None); }
                return;
            }
            if(choice==2)
            {
                string loss=job<0?$"减少 {M.Capacity(id)} 住房空间，{M.Displaced(id)} 名住户会迁入帐篷。":
                    $"失去 {M.Capacity(id)} 个岗位，{M.SiteWorkers(id)} 名农夫将离岗。";
                Label(R(x,y+115,391,175),loss+"\n本次拆除不退金币。\n自动填岗"+(M.Auto?"开启，合格的闲人会重新分配。":"关闭，撤下的工作人员会闲置。"),20,ivory);
                if(Button(R(x,y+330,175,58),"取消"))choice=job==0?1:0;
                if(Button(R(x+192,y+330,198,58),"确认拆除",true)){M.Demolish(id);Feedback();Show(Page.None);}
                return;
            }
            if(job>=0)
            {
                int count=M.SiteWorkers(id);
                int yield=M.Yield(id)-(job==0 && chapter.Crisis==2?1:0);
                Label(R(x,y+108,396,50),$"本栋 {count} / {M.Capacity(id)} 人  ·  每人 {yield} {(job==0?"粮":"金")}  ·  共 {count*yield}",19,ivory);
                Label(R(x,y+166,186,41),"全庄"+jobs[job]+"人数",19,gold);
                Stepper(x+204,y+166,job);
                Label(R(x,y+215,391,43),job==0?"增派到全庄最高产的合格空岗":"自由民或贵族可经商",17,muted);
            }
            else
            {
                Label(R(x,y+116,391,88),$"提供 {M.Capacity(id)} 住房空间\n全庄占用 {M.HousingUsed} / {M.HousingCap}，{M.Tents} 人还在等房。",21,ivory);
                Label(R(x,y+213,391,39),"农奴占 1 空间，自由民占 2，贵族占 5。",17,muted);
            }
            if(id>=4)
            {
                bool tech=lv==1 && !M.Researched(job==0?0:1);
                string caption=M.CanBuild(id)?$"升级   ·   {M.Cost(id)} 金   /   "+(job==0?"每岗 +1 粮":"住房 +6"):M.BuildReason(id);
                if(Button(R(x,y+263,391,54),caption,M.CanBuild(id),M.CanBuild(id)||tech,"",19))
                {
                    if(tech)Show(Page.Study);
                    else {if(M.Build(id)){pending=Cue.Upgrade; changedSite=id; changedAt=Now;} Feedback();}
                }
            }
            if(Button(R(x,y+348,id>=7?232:391,53),job>=0?"调配全庄岗位":"查看住房安置"))Show(Page.People,job<0?1:0);
            if(id>=7 && Button(R(x+246,y+348,145,53),"拆除…"))choice=2;
        }
        void Study()
        {
            Head(R(441,159,718,580),"天文台",$"科技点   {M.Science}   /   每月 +{M.ScienceDelta}");
            Label(R(476,277,512,65),"研究需要一名贵族。老骑士若在经商，\n先在调配页撤下一人，再派去研究。",18,ivory);
            if(Button(R(974,281,149,49),"调配岗位"))Show(Page.People);
            for(int i=0;i<2;i++)
            {
                float y=361+i*134;
                Fill(R(475,y,650,119),C(0x20352f)); Stroke(R(475,y,650,119),rule);
                Icon(i==0?0:5,514,y+56,1.12f,gold);
                Label(R(552,y+13,369,45),i==0?"田垄改良":"木构工艺",26,ivory,Left,true);
                Label(R(552,y+56,378,45),i==0?"解锁农田Ⅱ · 每岗多产 1 粮":"解锁住宅Ⅱ · 每栋多 6 空间",18,muted);
                bool can=M.CanResearch(i);
                if(Button(R(913,y+31,191,55),can?$"研究 · {M.TechCost(i)} 点":M.ResearchReason(i),can,can,"",18)){if(M.Research(i)) pending=Cue.Research; Feedback();}
            }
            Label(R(475,639,650,58),"研究后，到相应建筑花金币升级。当月即可生效。",19,gold,Center);
        }
        void Army()
        {
            Head(R(486,183,628,540),"兵营   /   常规军",$"现役 {M.Troops} 人    /    容量 {M.TroopCap} 人");
            Label(R(524,301,541,84),$"本月军费  {M.Upkeep} 金      预计下月补充  {NextTroops} 人\n驻员 {M.SiteWorkers(2)} / 1       超编 {Math.Max(0,M.Troops-M.TroopCap)} 人",22,ivory);
            Label(R(524,392,549,82),"超编部分按双倍计费，合计每 10 人收 1 金，不足向上取整。缺金时停补，已有兵力仍需维护。",18,muted);
            Divide(522,482,556);
            Label(R(525,508,201,47),"本次裁减",20,gold);
            if(Button(R(760,508,52,47),"−",false,discharge>1)) discharge--;
            Label(R(819,508,91,47),discharge+" 人",21,ivory,Center);
            if(Button(R(917,508,52,47),"+",false,discharge<M.Troops)) discharge++;
            if(Button(R(984,508,90,47),"+10",false,discharge<M.Troops))discharge=Math.Min(discharge+10,M.Troops);
            int after=M.Troops-discharge;
            Label(R(524,562,548,44),$"裁后 {after} 人，本月节省 {M.Upkeep-(after+Math.Max(0,after-M.TroopCap)+9)/10} 金。",18,muted);
            if(Button(R(522,630,167,51),"调配驻员"))Show(Page.People);
            if(Button(R(702,630,177,51),"选中超编",false,M.Troops>M.TroopCap))discharge=M.Troops-M.TroopCap;
            if(Button(R(893,630,182,51),"确认裁军",true,discharge>0)) { M.Dismiss(discharge); Feedback(); discharge=Math.Min(discharge,M.Troops); }
        }
    }
}
