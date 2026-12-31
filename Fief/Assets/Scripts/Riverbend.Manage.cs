using System;
using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        int discharge, housePage;
        void People()
        {
            Rect r=R(346,120,908,671);
            Head(r,"领民与岗位",$"人口 {M.Population}     /     已入住 {M.Housed}     /     闲置 {M.Idle}     /     帐篷 {M.Tents}");
            if(Button(R(380,239,190,43),"领民名册",tab==0)) tab=0;
            if(Button(R(581,239,190,43),"住房安置",tab==1)) { tab=1; }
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
                for(int i=5;i<=District.LastSite;i++)
                {
                    if (M.Level(i)==0 || M.JobOf(i)>=0) continue;
                    int pos=n++-housePage*5;
                    if(pos>=0 && pos<5 && Button(R(382+140*pos,608,133,47),M.SiteName(i)+" "+M.Capacity(i),false,true,"查看或升级",16))
                        OpenSite(i);
                }
                if(n>5 && Button(R(1084,608,128,47),$"翻页 {housePage+1}/{(n+4)/5}",false,true,"下一组住宅",17))
                    housePage=(housePage+1)%((n+4)/5);
                for(int i=7;i<=District.LastSite;i++) if(M.Level(i)==0 && M.OpenLand(i))
                {
                    if(Button(R(381,700,246,52),"寻找住宅用地",true)){OpenSite(i);choice=0;}
                    break;
                }
                Label(R(660,701,555,48),$"每人每月 {TrialBalance.Ration} 粮，已入住的闲人可自给 {TrialBalance.IdleFood} 粮",18,muted,Right);
                return;
            }
            for (int c=0;c<3;c++)
            {
                float y=307+c*104;
                Fill(R(380,y,840,94),C(0x203730));
                Icon(c==0?0:c==1?4:6,414,y+45,1,gold);
                Label(R(447,y+6,258,42),$"{ranks[c]}   {M.Count(c)} 人",23,ivory);
                Label(R(447,y+47,265,38),skills[c],18,muted);
                Label(R(713,y+6,480,42),$"待派 {M.SiteWorkers(-1,c)} 人     ·     等房 {M.Waiting(c)} 人",19,gold);
                string where="";
                for (int i=1;i<=District.LastSite;i++)
                {
                    int n=M.SiteWorkers(i,c);
                    if (n>0) where+=M.SiteName(i)+(Manor.IsAide(i,c)?"助手":"")+" "+n+"   ";
                }
                if (where.Length>50 && Over(R(713,y+45,495,43))) tooltip=where;
                Label(R(713,y+45,495,43),where==""?"尚未上岗":where.Length>50?where.Substring(0,45)+"…":where,16,muted);
            }
            Label(R(380,623,841,66),"在地图底部拖卡派工。按住 Shift 可用同阶领民填满一栋建筑。\n从有人工作的建筑拖到另一栋即可换岗；右键撤回一人。",19,ivory);
            if(Button(R(380,705,840,51),"返回地图派工",true)) Close();
        }
        void OpenSite(int id)
        {
            FocusSite(id);
            Show(Page.Site,id);
        }
        Rect SiteRect()
        {
            var p=NamePosition(selected);
            float x=p.x<810 ? Mathf.Min(p.x+112,1123) : Mathf.Max(35,p.x-566);
            return Manor.HasAideWing(selected) ? R(x,Mathf.Clamp(p.y-310,102,146),455,620)
                : R(x,Mathf.Clamp(p.y-225,115,322),455,447);
        }
        void SitePanel()
        {
            int id=selected, lv=M.Level(id), job=M.JobOf(id);
            Rect r=SiteRect();
            float x=r.x+32,y=r.y;
            District land=District.OfSite(id);
            string tag=id<3?"城堡区   /   设施管理":id==3?"农舍区   /   商贸":land!=null?land.Name+"   /   "+land.Terrain:id==9?"河岸   /   肥沃地":"农舍区   /   普通地";
            Head(r,lv==0?"选择建筑":M.SiteName(id)+"  "+Manor.Grade(lv),tag);
            if(lv==0)
            {
                if(Button(R(x,y+126,188,51),"住宅",choice==0))choice=0;
                if(Button(R(x+202,y+126,188,51),"农田",choice==1))choice=1;
                string effect=choice==0?$"新增 {TrialBalance.House} 空间，全庄共用。\n目前等房 {M.Tents} 人，建成即安排入住。":
                    $"新增 1 岗，每人产 {TrialBalance.Field+M.FarmBonus(id)} 粮 / 月。\n建好后请拖入农奴或自由民。";
                Label(R(x,y+184,391,92),effect,19,ivory);
                Label(R(x,y+270,391,68),M.FarmBonus(id)>0?$"土地肥沃：每岗多产 {M.FarmBonus(id)} 粮。住宅无加成。":"该地块无额外加成。建成后可拆，不退金币。",17,gold);
                if(Button(R(x,y+350,391,61),M.CanBuild(id)?$"建造{(choice==0?"住宅":"农田")}   ·   {M.Cost(id)} 金":M.BuildReason(id),true,M.CanBuild(id)))
                { if(M.Build(id,choice==1)){pending=Cue.Build; changedSite=id; changedAt=Now;} Feedback(); Show(Page.None); }
                return;
            }
            if(choice==2)
            {
                string loss=job<0?$"减少 {M.Capacity(id)} 住房空间，{M.Displaced(id)} 名住户会迁入帐篷。":
                    $"失去 {M.Capacity(id)} 个岗位，{M.SiteWorkers(id)} 名农夫将离岗。";
                Label(R(x,y+115,391,175),loss+"\n本次拆除不退金币。\n离岗者不会被派往其他建筑。",20,ivory);
                if(Button(R(x,y+330,175,58),"取消"))choice=job==0?1:0;
                if(Button(R(x+192,y+330,198,58),"确认拆除",true)){M.Demolish(id);Feedback();Show(Page.None);}
                return;
            }
            if(job>=0)
            {
                int count=M.MainWorkers(id);
                int yield=M.Yield(id)-(job==0 && chapter.Crisis==2?1:0);
                string unit=job switch { 0=>"粮", 1=>"金", 2=>"科技点", _=>"训练" };
                int total=Manor.HasAideWing(id)?M.FacilityOutput(id):count*yield;
                Label(R(x,y+108,396,50),$"主岗 {count}/{M.Capacity(id)}   ·   每人 {yield} {unit}   ·   共 {total}",19,ivory);
                int k=0;
                for(int c=0;c<3;c++)
                {
                    int n=M.SiteWorkers(id,c);
                    if(n==0 || Manor.IsAide(id,c)) continue;
                    if(Button(R(x+196*k++,y+165,187,43),ranks[c]+" "+n+"  ·  调动",false,true,"选择一人，再点建筑或底部卡片",18))
                        Pick(id,c,Event.current.shift,true);
                }
                if (count==0)
                {
                    string eligible=job==0?"农奴或自由民":job==2?"贵族":"自由民或贵族";
                    Label(R(x,y+160,391,53),"拖入"+eligible+"填补主岗",19,gold);
                }
                string info=Manor.HasAideWing(id)?$"基础 {count*yield}   +   助手 {M.AideBonus(id)}"+
                    (id==3 && M.TradeBonus>0?"   +   衡准 1":"")+$"   =   {total} {unit} / 月":
                    count==0?"拖底部卡片到本栋即可上岗":"点调动后，选另一栋或点底部撤回";
                Label(R(x,y+211,391,44),info,17,muted);
            }
            else
            {
                Label(R(x,y+116,391,88),$"提供 {M.Capacity(id)} 住房空间\n全庄占用 {M.HousingUsed} / {M.HousingCap}，{M.Tents} 人还在等房。",21,ivory);
                Label(R(x,y+213,391,39),"农奴占 1 空间，自由民占 2，贵族占 5。",17,muted);
            }
            int tech=M.UpgradeTech(id);
            bool locked=tech>=0 && !M.Researched(tech);
            string effectText=id switch
            {
                1 => $"+1 岗，每岗 {M.Yield(id)+1} 点",
                2 => $"+1 岗，容量 +{TrialBalance.CapacityBonus}",
                3 => $"+1 岗，每岗 {(lv==1?7:8)} 金",
                _ when job==0 => "+1 岗，每岗 +1 粮",
                _ => lv==1 ? "住房 +6" : "住房 +9"
            };
            bool can=M.CanBuild(id);
            string caption=can?$"升至{Manor.Grade(lv+1)}  ·  {M.Cost(id)} 金  /  "+effectText:M.BuildReason(id)+(locked?"   ›":"");
            if(Button(R(x,y+263,391,54),caption,can,can||locked,tech<0?"":$"升级需 {M.Cost(id)} 金 · {effectText}",18))
            {
                if(locked)Show(Page.Study,tech);
                else {if(M.Build(id)){pending=Cue.Upgrade; changedSite=id; changedAt=Now;} Feedback();}
            }
            if(Manor.HasAideWing(id)) AidePanel(id,x,y+335);
            string link=id==1?"查看科技树":id==2?"查看常规军":job>=0?"查看领民名册":"查看住房安置";
            if(Button(R(x,y+(Manor.HasAideWing(id)?540:348),id>=7?232:391,53),link))
            {
                if (id==1) Show(Page.Study,tech<0?Tech.Stone:tech);
                else if (id==2) Show(Page.Army);
                else Show(Page.People,job<0?1:0);
            }
            if(id>=7 && Button(R(x+246,y+348,145,53),"拆除…"))choice=2;
        }
        // 附属设施与主体共用选中地块，金币操作和派工分开执行。
        void AidePanel(int id,float x,float y)
        {
            int grade=M.AideLevel(id), staff=M.Aides(id), primary=M.MainWorkers(id);
            int cost=M.AideCost(id), rate=TrialBalance.AidePercent;
            string reason=M.AideBuildReason(id);
            Rect box=R(x,y,391,187);
            Fill(box,C(0x213a33)); Stroke(box,rule);
            Icon(4,x+26,y+29,.86f,gold);
            Label(R(x+50,y+6,185,45),"助手所  "+(grade==0?"":Manor.Grade(grade)),25,ivory,Left,true);
            Label(R(x+195,y+7,178,42),grade==0?"尚未建造":$"农奴  {staff} / {grade}",18,gold,Right);
            string hint=primary==0 ? (staff>0?"主岗空缺：助手留岗，暂无加成。":"主岗空缺，派入助手也不会增产。"):
                grade==0?$"新增 1 个空岗，派人后每月 +{M.FacilityOutput(id,0,1)-M.FacilityOutput(id)} {OutputUnit(id)}":
                staff==0?"从底部拖入农奴，或点「派入」。":
                $"当前效率 +{staff*rate}%   ·   助手贡献 +{M.AideBonus(id)} {OutputUnit(id)}";
            Label(R(x+16,y+51,365,30),$"每名助手使主岗基础产出提高 {rate}%",18,ivory);
            Label(R(x+16,y+83,365,30),hint,17,primary==0 && staff>0 ? coral:staff>0?mint:muted);

            if(Over(R(x+12,y+49,367,64)))
                tooltip="按本栋主岗基础产出合计，增量四舍五入。固定奖励不加成。";
            string price=(grade==0?"建造助手所":"升"+Manor.Grade(grade+1))+$"  ·  {cost} 金";
            string caption=reason==""?price:grade==0?price+"  /  "+reason:
                grade<M.Level(id) ? "升"+Manor.Grade(grade+1)+" · "+reason : reason;
            if(Button(R(x+14,y+124,grade==0?363:155,47),caption,
                reason=="",reason=="",grade==Manor.MaxLevel?"":price+"，每级增加 1 个空岗，不超过主体等级。",16))
            {
                if(M.BuildAideWing(id)) pending=grade==0?Cue.Build:Cue.Upgrade;
                Feedback();
            }
            if(grade==0) return;
            string blocked=M.MoveReason(-1,0,id);
            if(Button(R(x+179,y+124,92,47),"派入",false,blocked=="",blocked==""?"派入闲置农奴，Shift 补满":blocked,17))
                MoveWorker(-1,0,id,Event.current.shift);
            if(Button(R(x+281,y+124,96,47),"调动",false,staff>0,"再点另一栋换岗，点下方卡片撤回",17))
                Pick(id,0,Event.current.shift,true);
        }

        void Army()
        {
            int excess=Math.Max(0,M.Roster-M.TroopCap);
            Head(R(486,183,628,540),$"兵营 {Manor.Grade(M.Level(2))}   /   常规军",$"在册 {M.Roster} 人    /    容量 {M.TroopCap} 人    /    超编 {excess} 人");
            Label(R(524,296,550,38),$"可战 {M.Troops} 人    /    {ReinforcementForecast}",20,mint,Left,true);
            Label(R(524,334,550,35),$"主岗 {M.MainWorkers(2)}/{M.Capacity(2)}   助手 {M.Aides(2)}/{M.AideLevel(2)}   训练 +{M.Training}   {(M.Researched(Tech.Muster)?$"点兵册 +{(chapter.ProjectedGold<0?0:M.MusterBonus)}":"")}",18,ivory);
            Label(R(524,368,334,34),$"本月军费 {M.Upkeep} 金，含伤兵 {M.Wounded} 人",18,gold);
            Label(R(524,402,337,74),"伤兵占容量，缺金也归队。超编双倍计费，每 10 人收 1 金，向上取整。",17,muted);
            if(Button(R(873,407,200,51),"兵营与助手所")) OpenSite(2);
            Divide(522,482,556);
            Label(R(525,508,226,47),M.Wounded>0?"裁减（先裁伤兵）":"本次裁减",20,gold);
            if(Button(R(760,508,52,47),"−",false,discharge>1)) discharge--;
            Label(R(819,508,91,47),discharge+" 人",21,ivory,Center);
            if(Button(R(917,508,52,47),"+",false,discharge<M.Roster)) discharge++;
            if(Button(R(984,508,90,47),"+10",false,discharge<M.Roster))discharge=Math.Min(discharge+10,M.Roster);
            int after=M.Roster-discharge, remainingWounded=Math.Max(0,M.Wounded-discharge);
            Label(R(524,562,548,44),$"裁后可战 {after-remainingWounded} 人，伤兵 {remainingWounded} 人，本月节省 {M.Upkeep-M.UpkeepFor(after)} 金。",18,muted);
            bool empty=M.MainWorkers(2)==0;
            if(Button(R(522,630,167,51),"回地图派工",empty))
            {
                Show(Page.None);
                FocusSite(2);
                Note($"把自由民或贵族拖到兵营，每岗训练 {M.Yield(2)} 人");
            }
            if(Button(R(702,630,177,51),"选中超编",false,excess>0))discharge=excess;
            if(Button(R(893,630,182,51),"确认裁军",true,discharge>0)) { M.Dismiss(discharge); Feedback(); discharge=Math.Min(discharge,M.Roster); }
        }
    }
}
