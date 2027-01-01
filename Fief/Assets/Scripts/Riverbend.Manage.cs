using System;
using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        int discharge, housePage;
        void People()
        {
            Rect r=R(346,166,908,560);
            string summary=$"人口 {M.Population}     /     已入住 {M.Housed}";
            if(M.Idle>0) summary+=$"     /     闲置 {M.Idle}";
            if(M.Tents>0) summary+=$"     /     等房 {M.Tents}";
            Head(r,"领民与岗位",summary);
            if(Button(R(380,286,190,43),"领民名册",tab==0)) tab=0;
            if(Button(R(581,286,190,43),"住房安置",tab==1)) tab=1;
            Label(R(800,284,417,46),$"住房空间   {M.HousingUsed} / {M.HousingCap}     全员需 {M.HousingNeeded}",19,muted,Right);
            if(tab==1)
            {
                for(int i=0;i<3;i++)
                {
                    int x=380+284*i, waiting=M.Waiting(i);
                    Rect box=R(x,354,269,176);
                    Fill(box,C(0x213831)); Stroke(box,rule);
                    Label(R(x,363,269,46),ranks[i],28,ivory,Center,true);
                    Label(R(x,411,269,38),$"{M.Count(i)} 人   ·   每人占 {TrialBalance.Space[i]} 空间",18,gold,Center);
                    string housed=$"入住 {M.Count(i)-waiting}"+(waiting>0?$"   /   等房 {waiting}":"");
                    Label(R(x,451,269,66),housed+$"\n消耗 {M.Count(i)*TrialBalance.Ration} 粮 / 月",18,muted,Center);
                }
                int n=0;
                for(int i=5;i<=District.LastSite;i++)
                {
                    if (M.Level(i)==0 || M.JobOf(i)>=0) continue;
                    int pos=n++-housePage*5;
                    if(pos>=0 && pos<5 && Button(R(382+140*pos,554,133,47),M.SiteName(i)+" "+M.Capacity(i),false,true,"查看或升级",16))
                        OpenSite(i);
                }
                if(n>5 && Button(R(1084,554,128,47),$"翻页 {housePage+1}/{(n+4)/5}",false,true,"下一组住宅",17))
                    housePage=(housePage+1)%((n+4)/5);
                for(int i=7;i<=District.LastSite;i++) if(M.Level(i)==0 && M.OpenLand(i))
                {
                    if(Button(R(381,640,246,52),"寻找住宅用地",true)){OpenSite(i);choice=0;}
                    break;
                }
                return;
            }
            for(int c=0;c<3;c++)
            {
                float y=348+c*91;
                Rect row=R(380,y,840,81);
                Fill(row,C(0x203730));
                Icon(c==0?0:c==1?4:6,414,y+41,.96f,gold);
                Label(R(447,y,181,81),$"{ranks[c]}   {M.Count(c)} 人",23,ivory);
                Fill(R(628,y+14,1,53),rule);
                int idle=M.SiteWorkers(-1,c), waiting=M.Waiting(c);
                string status=idle>0?$"待派 {idle} 人":"";
                if(waiting>0) status+=(idle>0?"     ·     ":"")+$"等房 {waiting} 人";
                int temporary=M.SiteWorkers(Manor.Ford,c);
                string where=temporary>0 ? $"{M.FordName} {temporary}" : "";
                for(int i=1;i<=District.LastSite;i++)
                {
                    int n=M.SiteWorkers(i,c);
                    if(n>0) where+=(where==""?"":"    ")+M.SiteName(i)+(Manor.IsAide(i,c)?"助手":"")+" "+n;
                }
                bool split=status!="" && where!="";
                Label(R(653,y+(split?4:0),545,split?36:81),status,19,gold);
                if(where=="") continue;
                Rect jobs=R(653,y+(split?40:0),545,split?35:81);
                Label(jobs,where,18,muted);
                if(text!=null && Over(jobs) && text.CalcHeight(new GUIContent(where),jobs.width)>jobs.height)
                    tooltip=where;
            }
            if(Button(R(380,640,840,51),"返回地图派工",true)) Close();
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
            // 自建地块的拆除确认与原卡等高，点击时不会移动。
            float height=selected switch { 1 or 2 => 539, 3 => 474, >=7 => 435, _ => 347 };
            return R(x,Mathf.Clamp(p.y-height/2,104,765-height),455,height);
        }
        void SitePanel()
        {
            int id=selected, lv=M.Level(id), job=M.JobOf(id);
            Rect r=SiteRect();
            float x=r.x+32,y=r.y;
            string title=lv==0?"选择建筑":M.SiteName(id)+"  "+Manor.Grade(lv);
            if(lv>0 && job>=0 && choice!=2)
            {
                Panel(r);
                Label(R(x,y+20,348,53),title,34,ivory,Left,true);
                Divide(x,y+87,391);
                if(X(r.xMax-61,r.y+22)) { Close(); return; }
            }
            else
            {
                District land=District.OfSite(id);
                string tag=land!=null?land.Name+"   /   "+land.Terrain:id==9?"河岸   /   肥沃地":"农舍区   /   普通地";
                Head(r,title,tag);
            }
            if(lv==0)
            {
                bool frontier=id>=Manor.EastBank;
                float step=frontier?134:202;
                if(Button(R(x,y+126,step-12,51),"住宅",choice==0)) choice=0;
                if(Button(R(x+step,y+126,step-12,51),"农田",choice==1)) choice=1;
                if(frontier && Button(R(x+2*step,y+126,step-12,51),"商田",choice==3)) choice=3;
                bool cash=choice==3, farm=choice==1 || cash;
                string reason=M.BuildReason(id,farm);
                int price=M.Cost(id,farm);
                int food=TrialBalance.Field+M.FarmBonus(id)-FieldPenalty;
                string effect=cash ? $"每岗每月 {food-TrialBalance.CropGrainCost} 粮、{TrialBalance.CropGold} 金。\n比农田少 {TrialBalance.CropGrainCost} 粮，换取稳定金收入。" :
                    farm ? $"新增 1 岗，本月每岗产 {food} 粮。\n可派农奴或自由民。" :
                    $"新增 {TrialBalance.House} 空间，全庄共用。"+(M.Tents>0?$"\n目前等房 {M.Tents} 人，建成即安排入住。":"");
                Label(R(x,y+184,391,92),effect,19,ivory);
                string terrain=M.FarmBonus(id)>0?$"土地肥沃：每岗多产 {M.FarmBonus(id)} 粮。住宅无加成。":"该地块无额外加成。建成后可拆，不退金币。";
                if(cash) terrain="仅限收复地块 · 可派农奴或自由民。";
                if(price<TrialBalance.NewSiteCost) terrain+=$"\n石灰烧制：新建住宅省 {TrialBalance.NewSiteCost-price} 金。";
                Label(R(x,y+270,391,68),terrain,17,gold);
                if(Button(R(x,y+350,391,61),reason==""?$"建造{(cash?"商田":farm?"农田":"住宅")}   ·   {price} 金":reason,true,reason==""))
                { if(M.Build(id,farm,cash)){pending=Cue.Build; changedSite=id; changedAt=Now;} Feedback(); Show(Page.None); }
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
            if(job>=0) MainPosts(id,job,x,y);
            else
            {
                Icon(5,x+19,y+151,.94f,gold);
                Label(R(x+50,y+126,340,50),$"提供 {M.Capacity(id)} 住房空间",22,ivory);
                Label(R(x,y+182,391,46),$"每人占用   农奴 {TrialBalance.Space[0]}  ·  自由民 {TrialBalance.Space[1]}  ·  贵族 {TrialBalance.Space[2]}",18,muted);
            }
            UpgradeButton(id,lv,job,R(x,y+252,391,59));
            if(Manor.HasAideWing(id)) AidePanel(id,x,y+331);
            if(id==1 && Button(R(x,y+458,391,51),"科技树   ›")) Show(Page.Study,Tech.Stone);
            if(id==2 && Button(R(x,y+458,391,51),"军费与裁军   ›")) Show(Page.Army);
            if(id>=7 && Button(R(x,y+348,391,53),"拆除…"))choice=2;
        }

        void MainPosts(int id,int job,float x,float y)
        {
            int count=M.MainWorkers(id);
            Rect posts=R(x,y+105,194,44);
            Label(posts,$"主岗   {count} / {M.Capacity(id)}",22,ivory);
            if(Over(posts))
            {
                int perPost=M.Yield(id)-(job==0?FieldPenalty:0);
                tooltip=$"每个主岗每月 {perPost} {OutputUnit(id)}";
                if(id==1 && M.ScribeBonus>0) tooltip+=$"，学士抄本另加 {M.ScribeBonus} 点";
                if(id==3 && M.TradeBonus>0) tooltip+="，市集衡准另加 1 金";
                if(id==3 && chapter.TradeInterrupted)
                    tooltip=$"每主岗基础 {perPost} 金，塌方后整栋实收三分之一，向下取整。";
                if(M.IsCashCrop(id)) tooltip+=$"、{TrialBalance.CropGold} 金";
                if(job==0 && FieldPenalty>0) tooltip+=$"（已扣减 {FieldPenalty} 粮）";
            }
            ProductionBadge(id,R(x+211,y+105,180,44));
            if(count==0)
            {
                string eligible=job==0?"农奴或自由民":job==2?"贵族":"自由民或贵族";
                Rect empty=R(x,y+162,391,58);
                Fill(empty,C(0x203730));
                Label(empty,"可派   "+eligible,19,muted,Center);
                return;
            }
            int slot=0;
            for(int c=0;c<3;c++)
            {
                int n=M.SiteWorkers(id,c);
                if(n==0 || Manor.IsAide(id,c)) continue;
                Rect move=R(x+202*slot++,y+162,n==count?391:189,58);
                if(Button(move,ranks[c]+" "+n+"  ·  卸下",false,true,"卸下 1 人，Shift 卸下本栋同阶主岗",18))
                    MoveWorker(id,c,-1,Event.current.shift);
            }
        }

        void UpgradeButton(int id,int lv,int job,Rect row)
        {
            int tech=M.UpgradeTech(id);
            if(lv>=Manor.MaxLevel)
            {
                Button(row,"已满级",false,false);
                return;
            }
            string price=$"升至{Manor.Grade(lv+1)}  ·  {M.Cost(id)} 金";
            // 悬停才露出右侧科技链接，灰色升级区始终不响应点击。
            if(tech>=0 && !M.Researched(tech) && Over(row))
            {
                Button(R(row.x,row.y,194,row.height),price,false,false,"",18);
                Rect link=R(row.x+204,row.y,row.width-204,row.height);
                Label(link,$"研究「{Tech.At(tech).Name}」 ›",18,Over(link)?ivory:gold,Center);
                Fill(R(link.x+15,row.yMax-10,link.width-30,1),brass);
                if(Hit(link)) Show(Page.Study,tech);
                return;
            }
            string effectText=id switch
            {
                1 => $"+1 岗，每岗 {M.Yield(id)+1} 点",
                2 => $"+1 岗，容量 +{TrialBalance.CapacityBonus}",
                3 => $"+1 岗，基础 {(lv==1?7:8)} 金/岗",
                _ when job==0 => "+1 岗，每岗 +1 粮",
                _ => lv==1 ? "住房 +6" : "住房 +9"
            };
            bool can=M.CanBuild(id);
            if(Button(row,price+"   /   "+effectText,can,can,can?"":M.BuildReason(id),18))
            {
                if(M.Build(id)){pending=Cue.Upgrade; changedSite=id; changedAt=Now;}
                Feedback();
            }
        }
        // 附属设施与主体共用选中地块，金币操作和派工分开执行。
        void AidePanel(int id,float x,float y)
        {
            int grade=M.AideLevel(id), staff=M.Aides(id);
            string reason=M.AideBuildReason(id);
            Rect box=R(x,y,391,113);
            Fill(box,C(0x213a33)); Stroke(box,rule);
            var help=R(x+10,y+4,132,43);
            Label(help,"助手所 "+Manor.Grade(grade)+"  ›",22,Over(help)?ivory:gold,Center,true);
            if(Hit(help,"如何派助手？对比天文台、兵营与交易所"))
            {
                Show(Page.Help,(int)HelpTopic.Aides);
                return;
            }
            int freeSerfs=M.SiteWorkers(-1,0);
            bool staffed=M.MainWorkers(id)>0, idle=freeSerfs>0;
            int gain=SiteIncome(id,0,1)-SiteIncome(id);
            if(grade>0)
                Label(R(x+253,y+4,123,43),$"农奴  {staff} / {grade}",18,gold,Right);
            if(grade==0)
            {
                string effect=staffed?$"派入 +{gain} {OutputUnit(id)}":"主岗空缺";
                Label(R(x+137,y+4,240,43),$"农奴闲 {freeSerfs} · "+effect,17,idle&&staffed?mint:ivory,Right);
            }
            else if(staff==0)
                Label(R(x+138,y+4,115,43),!staffed?"主岗空缺":!idle?"无闲农奴":$"派入 +{gain}",17,idle&&staffed?mint:coral,Center);
            if(staff>0)
            {
                int bonus=SiteIncome(id)-SiteIncome(id,0,-staff);
                Label(R(x+139,y+4,124,43),staffed?$"+{bonus} {OutputUnit(id)}":"主岗空缺",17,staffed?mint:coral,Center);
            }
            if(Over(R(x+142,y,249,51)))
                tooltip=$"每名助手使主岗基础产出提高 {TrialBalance.AidePercent}%，增量四舍五入。固定奖励不加成。";
            string price=grade==Manor.MaxLevel?"已满级":
                (grade==0?"建造助手所":"升至"+Manor.Grade(grade+1))+$"  ·  {M.AideCost(id)} 金";
            string hint=reason!=""?reason:!staffed?"只开一个农奴岗，主岗空缺时没有加成。":
                !idle?"只开一个岗位。暂无闲置农奴，点「助手所」查找人手。":
                $"只开一个农奴岗，手动派入后每月 +{gain} {OutputUnit(id)}。";
            if(Button(R(x+14,y+53,grade==0?363:155,47),price,idle&&staffed&&staff==grade,reason=="",hint,17))
            {
                if(M.BuildAideWing(id)) pending=grade==0?Cue.Build:Cue.Upgrade;
                Feedback();
            }
            if(grade==0) return;
            string blocked=M.MoveReason(-1,0,id);
            string addHint=blocked==""?staffed?"派入闲置农奴，Shift 补满":"主岗空缺，派入后暂不增产。":
                !idle && staff<grade?"暂无闲置农奴，点「助手所」查找人手。":blocked;
            if(Button(R(x+179,y+53,92,47),"派入",staffed,blocked=="",addHint,17))
                MoveWorker(-1,0,id,Event.current.shift);
            if(Button(R(x+281,y+53,96,47),"卸下",false,staff>0,"卸下 1 人，Shift 卸下本栋所有助手",17))
                MoveWorker(id,0,-1,Event.current.shift);
        }

        void Army()
        {
            int excess=Math.Max(0,M.Roster-M.TroopCap);
            Head(R(486,183,628,540),"军费与裁军",$"在册 {M.Roster} 人    /    容量 {M.TroopCap} 人    /    超编 {excess} 人");
            Label(R(524,296,550,38),$"可战 {M.Troops} 人    /    {ReinforcementForecast}",20,mint,Left,true);
            Label(R(524,334,550,35),$"主堡 +{TrialBalance.BaseRecruits}   兵营训练 +{M.Training}   {(M.Researched(Tech.Muster)?$"点兵册 +{(chapter.ProjectedGold<0?0:M.MusterBonus)}":"")}",18,ivory);
            string savings=M.UpkeepSaved>0?$"（稽核省 {M.UpkeepSaved} 金）":"";
            Label(R(524,377,336,39),$"本月军费 {M.Upkeep} 金"+savings,20,gold);
            Rect upkeep=R(524,416,336,43);
            string rate=$"每 {TrialBalance.TroopsPerGold} 人 1 金";
            Label(upkeep,(M.Researched(Tech.Audit)?"容量内军费 −10%":rate)+"   ·   超编双倍",18,muted);
            if(Over(upkeep)) tooltip=rate+"，合计后向上取整。伤兵占容量，照付军费，缺金也能归队。";
            if(Button(R(873,407,200,51),"返回兵营")) OpenSite(2);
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
