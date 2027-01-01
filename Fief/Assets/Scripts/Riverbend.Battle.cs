using System;
using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        static string OrderName(Order o) => o switch
        {
            Order.Attack => "进攻", Order.Guard => "防守", _ => "奇袭"
        };
        static string OrderResult(Skirmish.Sample beat) => OrderName(beat.Used) +
            (beat.Suppressed ? "受阻" : beat.Used!=Order.Trick ? "" : beat.TrickWorked ? "奏效" : "失手");
        (string name, Color color, string effect) EventInfo(BattleEvent e) => e switch
        {
            BattleEvent.EnemyCharge => ("敌军冲锋",C(0xff7373),"防守迎击，借势反击"),
            BattleEvent.Divide => ("敌军分兵",C(0x77eb96),"中路空虚，正面进攻"),
            BattleEvent.EnemyCollapse => ("敌军溃败",C(0x77eb96),"敌军无力还击，趁势追击"),
            BattleEvent.OurCollapse => ("我军溃败",C(0xff7373),chapter.DefenseFight?"无力还击，切换防守稳住阵脚":"无力还击，切换防守或长按撤退"),
            BattleEvent.Rout => ("敌军局部溃逃",C(0x77eb96),"敌军反击减弱"),
            BattleEvent.Charge => ("我军高呼冲锋",C(0x77eb96),"进攻更有力"),
            BattleEvent.Opening => ("敌方阵脚不稳",C(0x77eb96),"奇袭更易得手"),
            BattleEvent.Brace => ("敌军重整阵形",C(0xff7373),"奇袭更易失手"),
            BattleEvent.EnemyLeaderLost => ("敌军指挥官阵亡",C(0x77eb96),"敌军反击减弱，正面进攻更有力"),
            BattleEvent.OurLeaderLost => ("我军指挥官阵亡",C(0xff7373),"我军攻势减弱，先防守稳住阵脚"),
            BattleEvent.Reserves => ("我军援兵赶到",C(0x77eb96),"后队压上，正面进攻更有力"),
            BattleEvent.ShieldGap => ("敌军盾阵脱节",C(0x77eb96),"正面进攻，重创中军"),
            BattleEvent.SpearLine => ("我军枪阵齐进",C(0x77eb96),"进攻可压制反击，减少伤亡"),
            BattleEvent.EnemyReserves => ("敌军援兵赶到",C(0xff7373),"来势凶猛，可防守反击"),
            BattleEvent.Feint => ("敌军佯退",C(0xff7373),"两翼藏有伏兵，奇袭容易中计"),
            BattleEvent.Fog => ("浓雾骤起",gold,"双方正面攻势放缓，奇袭更易得手"),
            BattleEvent.Flank => ("敌军侧翼空虚",C(0x77eb96),"正面难攻，奇袭得手可重创敌军"),
            BattleEvent.Exposed => ("我军阵脚不稳",C(0xff7373),"敌军反击更猛"),
            BattleEvent.Volley => ("敌军齐射",C(0xff7373),"箭雨将至"),
            BattleEvent.Ambush => ("敌军设伏",C(0xff7373),"正面进攻会遭伏击"),
            BattleEvent.Rush => ("敌军猛冲",gold,"短兵相接，双方攻势猛烈"),
            BattleEvent.Bulwark => ("敌军列盾",C(0xff7373),"正面难破，可奇袭侧翼"),
            BattleEvent.Encircle => ("敌军包抄",C(0xff7373),"侧翼受压，防守减弱，奇袭难以重创敌军"),
            BattleEvent.Breakthrough => ("敌军突袭",C(0xff7373),"来势凶猛，防守反击更强"),
            BattleEvent.Barrage => ("密集齐射",C(0xff7373),$"借{chapter.Target.Cover}挡箭"),
            BattleEvent.LooseRanks => ("敌阵散开",C(0x77eb96),"奇袭得手可重创敌军，箭落前记得回防"),
            BattleEvent.Standoff => ("两军对峙",gold,"双方攻势放缓，奇袭难以重创敌军"),
            _ => ("怒吼对砍",gold,"双方攻势加剧")
        };

        // The field, cards and report use one vocabulary. The order and outcome
        // come from the model: taking a chance is not the same as winning it.
        static (string name, string effect, string hit, string missed) AlertInfo(TraitAlert alert) => alert switch
        {
            TraitAlert.ForestRaid => ("林中异动！","挡住侧翼偷袭","挡住偷袭","侧翼遇袭"),
            TraitAlert.WarCry => ("敌军战吼！","迎击猛冲，借势反击","反击猛冲","猛冲命中"),
            TraitAlert.Gap => ("敌阵露缺口","得手可重创散兵","击穿散阵","错过缺口"),
            TraitAlert.ShieldFlank => ("盾墙露侧翼","绕过重盾，重创侧翼","绕过重盾","错过侧翼"),
            TraitAlert.Split => ("两翼包抄！","攻其中路，防守难护两翼","击穿中路","未破包抄"),
            TraitAlert.Rotation => ("敌军换盾","新盾未立，正面突破","抢攻破盾","错过换盾"),
            TraitAlert.Overreach => ("先锋冒进！","挡住冲势，重创先锋","重创先锋","先锋突入"),
            TraitAlert.HeavyVolley => ("重箭齐射！","借掩体挡下重箭","挡住重箭","重箭命中"),
            TraitAlert.LakeRush => ("湖军猛冲！","迎击猛冲，借势反击","反击猛冲","猛冲命中"),
            TraitAlert.LakeCenter => ("湖军中路空虚","正面直取中军","击穿中路","错过中路"),
            TraitAlert.LakeFlank => ("湖军侧翼暴露","绕后重创侧翼","重创侧翼","错过侧翼"),
            _ => ("","","","")
        };

        static (string text, Color color) AlertResult(Skirmish.Sample beat)
        {
            var info=AlertInfo(beat.Alert);
            if (beat.Used!=beat.AlertOrder) return (info.missed,coral);
            return beat.Used==Order.Trick && !beat.TrickWorked ? ("奇袭失手",coral) : (info.hit,mint);
        }

        static Color AlertTint(Order order) => order switch
        {
            Order.Guard => C(0xff8980), Order.Attack => C(0xffd077), _ => C(0x92f1be)
        };

        static string CauseName(BattleCause cause) => cause switch
        {
            BattleCause.Blocked => "挡住齐射",
            BattleCause.Hit => "未挡住齐射",
            BattleCause.RaidWon => "奇袭占优",
            BattleCause.RaidLost => "奇袭受挫",
            BattleCause.Weakened => "敌军势弱",
            BattleCause.Pressed => "正面压制",
            BattleCause.Regroup => "双方收势",
            BattleCause.Adapted => "敌军变招",
            BattleCause.Outnumbered => "兵力悬殊",
            _ => ""
        };

        Order? openingOrder;
        int drillStep = -1;
        bool drillRetry;
        int soundedTick = -1;
        double openingSoundAt = double.PositiveInfinity;
        float formationAt;
        double BattleTime => Time.unscaledTimeAsDouble;

        void Deploy()
        {
            if (!chapter.Attack(campId)) return;
            EnterBattle();
        }

        bool WorldBattle => chapter.DefenseFight || chapter.InterceptFight;
        // One entry for all battlefields. A province, an interception and a siege
        // share the clock and tactics, but only the first can award land.
        void EnterBattle()
        {
            if (chapter.WorldLost) { Checkpoint(); Show(Page.World); return; }
            openingOrder = null;
            drillStep = chapter.Fight.Result == Outcome.Preparing && !chapter.BattleGuideSeen ? 0 : -1;
            drillRetry = false;
            detailOpen = false;
            detailPage = 0;
            soundedTick = -1;
            openingSoundAt = double.PositiveInfinity;
            pending = Cue.Map;
            Show(Page.Battle);
        }

        void BattleBack()
        {
            if (chapter.Fight.Result == Outcome.Active) return;
            if (WorldBattle)
            {
                if (chapter.DefenseFight && !chapter.Fight.Finished)
                {
                    if (drillStep>=0) FinishDrill();
                    return;
                }
                if (!chapter.Fight.Finished) chapter.CancelDeployment();
                else SaveBattleOutcome();
                detailOpen=false;
                Show(Page.World);
                return;
            }
            chapter.CancelDeployment();
            if (M.Owns(campId)) ReturnFromVictory(false);
            else Show(Page.Camp,campId);
        }

        // A report may be dismissed in the same frame as the last beat.
        Skirmish savedOutcome;
        void SaveBattleOutcome()
        {
            if ((!WorldBattle && !(chapter.IsJam && chapter.Fight.Won)) || !chapter.Fight.Finished || chapter.Fight==savedOutcome) return;
            Checkpoint();
            savedOutcome=chapter.Fight;
        }

        void PickOrder(Order order)
        {
            if (drillStep >= 0)
            {
                // Rehearse inputs only. Never start the clock or roll combat RNG.
                drillRetry = (int)order != drillStep;
                if (!drillRetry && ++drillStep == 3) FinishDrill();
            }
            else if (chapter.Fight.Result == Outcome.Preparing) openingOrder = order;
            else if (chapter.Fight.Result == Outcome.Active)
            {
                if (order != chapter.Fight.Selected) formationAt = Now;
                chapter.SelectOrder(order, BattleTime);
            }
            else return;
            pending = Cue.Click;
        }

        void BattleKeys(Event e)
        {
            switch (e.keyCode)
            {
                case KeyCode.Alpha1: case KeyCode.Keypad1: PickOrder(Order.Attack); break;
                case KeyCode.Alpha2: case KeyCode.Keypad2: PickOrder(Order.Guard); break;
                case KeyCode.Alpha3: case KeyCode.Keypad3: PickOrder(Order.Trick); break;
                default: return;
            }
            e.Use();
        }

        // Independent of IMGUI repaint count. The model also flushes any due ticks
        // before accepting an order, including when several inputs share a frame.
        void LateUpdate()
        {
            if(InGrove) grove.Present(M,!cover && page!=Page.Battle && page!=Page.Prologue,mapArea,zoom,pan);
            if (page != Page.Battle || soundedTick < 0) return;
            var f = chapter.Fight;
            if (f.Result == Outcome.Active) chapter.AdvanceBattle(BattleTime);

            // SelectOrder and HoldRetreat can also resolve a tick or finish a fight.
            if (f.Finished)
            {
                soundedTick = -1;
                openingSoundAt = double.PositiveInfinity;
                SaveBattleOutcome();
                Signal(f.Won ? (!WorldBattle && M.Unified ? Cue.Unify : Cue.Victory) :
                    f.Result == Outcome.Withdrawn ? Cue.Withdraw : Cue.Defeat);
                return;
            }
            if (soundedTick != f.Tick)
            {
                soundedTick = f.Tick;
                var last = f.History[f.Tick - 1];
                if (last.Volley)
                {
                    Signal(last.Used == Order.Guard ? Cue.Block : Cue.Arrows);
                    openingSoundAt = f.Opening ? BattleTime + .24 : double.PositiveInfinity;
                }
                else if (f.Alert == TraitAlert.None && f.VolleyIn == f.WarningTicks) Signal(Cue.WarDrum);
                else if (f.VolleyIn == 3) Signal(Cue.Bow);
            }
            if (BattleTime >= openingSoundAt)
            {
                openingSoundAt = double.PositiveInfinity;
                if (f.Opening) Signal(Cue.Opening);
            }
        }

        void Battlefield()
        {
            var f = chapter.Fight;
            Pic(R(0,0,W,H),valley,Color.white);
            Fill(R(0,0,W,H),C(0x061715,f.Result == Outcome.Active ? 106 : 177));
            if (f.Result == Outcome.Empty)
            {
                Head(R(460,260,680,380),"无人应召",chapter.Target.Name+"   /   未接敌");
                Label(R(500,384,600,112),M.Wounded>0
                    ? $"目前无人可战。在册 {M.Wounded} 人都在养伤，下月全部归队。"
                    : "目前没有常规兵。可在兵营派自由民或贵族练兵，月末补兵后再来。此次没有战损，也未消耗月份。",22,ivory);
                if (Button(R(500,533,600,60),"返回敌情",true)) BattleBack();
                return;
            }
            if (f.Finished) { Debrief(f); return; }
            if (f.Result == Outcome.Preparing)
            {
                if (drillStep >= 0) BattleDrill(f);
                else PrepareField(f);
                return;
            }

            if (Event.current.type==EventType.Repaint && f.ShowAlert(BattleTime))
            {
                Signal(f.AlertOrder==Order.Guard ? Cue.Urgent : Cue.Opening);
                if(evidence!=null)
                    Debug.Log($"[Fief:alert] area={chapter.Target.Id} tick={f.Tick} alert={f.Alert} selected={f.Selected} remaining={f.NextTime-BattleTime:F4}");
            }
            float next = Mathf.Clamp((float)(f.NextTime-BattleTime),0,(float)Skirmish.Step);
            Fill(R(0,0,W,165),C(0x081c1c,245));
            Fill(R(0,162,W,2),brass);
            StrengthBar(64,manorName,f.Power,f.StartPower,mint,false);
            StrengthBar(944,chapter.Target.Holder,f.EnemyPower,f.EnemyStartPower,coral,true);
            Label(R(662,28,276,50),chapter.Target.Battlefield,32,gold,Center,true);
            Label(R(662,80,276,38),$"交锋   {f.Tick*.5:0.0} 秒",20,ivory,Center);
            if (f.Trait != GuardTrait.None) TraitBanner(f);
            DrawEngagement(f,next);

            Fill(R(0,580,W,320),C(0x071917,247));
            Fill(R(0,580,W,2),brass);
            string previous="尚未接敌";
            if(f.Tick>0)
            {
                var h=f.History;
                var v=h[f.Tick-1];
                previous=$"上次：{OrderResult(v)}";
                var lastEvent=EventInfo(v.Event);
                var (summary,tint)=v.Alert==TraitAlert.None ? (lastEvent.name,lastEvent.color) : AlertResult(v);
                Label(R(335,596,405,47),summary,21,tint);
            }
            Label(R(65,596,265,47),previous,21,ivory);
            Label(R(765,596,408,47),$"当前：{OrderName(f.Selected)}    下次 {next:0.0} 秒",21,gold,Right);
            Bar(65,650,1106,1-next*2,gold);
            OrderCards(f,65,681,354);
            if (chapter.DefenseFight)
            {
                Fill(R(1218,681,317,115),C(0x203630));
                Label(R(1220,692,313,50),"坚守庄园",25,gold,Center,true);
                Label(R(1220,739,313,41),f.RotationTriggered?"城门轮防已生效":"守庄不可撤退",18,ivory,Center);
            }
            else HoldButton(f);
        }

        // Keep the scouting badge beside the enemy, separate from the volley timer.
        void TraitBanner(Skirmish f)
        {
            bool active=f.Alert!=TraitAlert.None || f.TraitWindow(f.Situation);
            var badge=R(944,115,102,34);
            Fill(badge,active?gold:C(0x233c34));
            Label(badge,chapter.Target.Plan.Style,19,active?deep:gold,Center);
            if (!active) return;
            string effect=f.Alert!=TraitAlert.None ? AlertInfo(f.Alert).effect : f.Trait switch
            {
                GuardTrait.Loose => "奇袭得手伤害提高",
                GuardTrait.Resolute => "正面强攻会遭猛烈反击",
                GuardTrait.Entrenched => "正面减伤，侧翼易受重创",
                GuardTrait.Encircler => "防守难护两翼",
                GuardTrait.Cautious => "正面有盾，侧翼可袭",
                GuardTrait.Rash => "防守反击更强",
                GuardTrait.Marksman => "重箭齐射",
                GuardTrait.Versatile when f.Situation==BattleEvent.Ambush => "设伏，避开正面",
                GuardTrait.Versatile => "包抄，防守减弱",
                _ => ""
            };
            Label(R(1061,114,356,36),effect,18,ivory);
        }

        void StrengthBar(float x,string title,double value,double max,Color color,bool enemy)
        {
            Label(R(x,22,592,49),title,30,ivory,enemy?Right:Left,true);
            Label(R(x,26,592,44),"军力",22,color,enemy?Left:Right);
            Fill(R(x,87,592,21),C(0x344541));
            float width=(float)(592*value/max);
            Fill(R(x+(enemy?592-width:0),87,width,21),color);
            for(int i=1;i<5;i++) Fill(R(x+118.4f*i,87,2,21),deep);
            Label(R(x,115,592,31),enemy?(WorldBattle?"来犯敌军":"当地守军"):"常规军",16,muted,enemy?Right:Left);
        }

        void FinishDrill()
        {
            chapter.BattleGuideSeen = true;
            drillStep = -1;
        }

        void BattleDrill(Skirmish f)
        {
            Panel(R(176,155,1248,636));
            Label(R(235,176,1100,62),"战前演练",34,ivory);
            if(X(1363,188)) { Close(); return; }
            Divide(235,254,1128);
            string title = drillStep switch
            {
                0 => "正面进攻",
                1 => "防守挡箭",
                _ => "奇袭侧翼"
            };
            Label(R(235,280,1128,60),title,26,gold,Center);
            OrderCards(f,235,432,360);
            Label(R(235,607,1128,52),"实战每半秒交锋一次，指令持续生效，不用连点。",19,muted);
            if(!chapter.DefenseFight && Button(R(235,699,258,56),chapter.InterceptFight?"返回局势":"返回敌情")) { BattleBack(); return; }
            if(Button(R(1000,699,363,56),"跳过演练")) FinishDrill();
        }

        void PrepareField(Skirmish f)
        {
            Head(R(176,105,1248,690),chapter.Target.Battlefield,chapter.DefenseFight?"战前布阵    /    主庄园防御":chapter.InterceptFight?"战前布阵    /    截击前锋":"战前布阵");
            var plan=chapter.Target.Plan;
            Label(R(235,218,600,44),$"我军 {f.Army} 人    /    敌军{(WorldBattle?" "+f.Enemy+" 人":chapter.Target.Estimate)}",23,ivory);
            string penalty=f.Penalty==0?"补给正常":(M.FoodShort?"缺粮 ":"")+(M.GoldShort?"缺金 ":"")+$"军力 −{f.Penalty}%";
            if (f.TerrainBonus > 0) penalty += $"    /    {(chapter.DefenseFight?"本土设防":chapter.Target.Lord?"领界测绘":"山地向导")} +{f.TerrainBonus}%";
            Label(R(835,218,528,44),penalty,19,f.Penalty>0?coral:mint,Right);
            Fill(R(235,268,1128,66),C(0x213832));
            Fill(R(235,268,4,66),gold);
            Label(R(255,268,133,66),chapter.Target.Holder,19,gold);
            var badge=R(392,284,102,34);
            Fill(badge,gold);
            Label(badge,plan.Style,19,deep,Center);
            Label(R(511,268,370,66),chapter.Target.Briefing,19,ivory);
            Fill(R(892,282,1,38),brass);
            Label(R(916,268,430,66),chapter.DefenseFight?$"掩体    {chapter.Target.Cover}    /    {(f.Stakes?"首轮箭伤 −30%":"防守可挡箭")}":$"地形    {plan.Ground}",19,ivory);
            Divide(235,348,1128);
            Label(R(235,362,1128,62),"选择开场战术",24,ivory);
            if (!WorldBattle && chapter.IsJam)
                ArrivalPreview(R(422,362,626,62),chapter.Target);
            else if (chapter.Target.Freemen>0) ArrivalPreview(R(466,362,531,62),chapter.Target);
            if (M.Wounded>0) Label(R(1060,362,303,62),$"另有 {M.Wounded} 名伤兵下月归队",19,gold,Right);
            OrderCards(f,235,432,360);
            if (!WorldBattle && LastExpedition)
                Label(R(235,604,1128,42),"第六地   /   "+SixthLandWarning(chapter.Target),20,gold);
            else Label(R(235,604,1128,42),"敌军会针对你常用的战术变招。兵力悬殊时，弱方可能短暂溃败，无法还击。",19,muted);
            Label(R(235,646,1128,42),chapter.DefenseFight?
                "按 1 / 2 / 3 换招。守庄不能暂停或撤退。"+(M.Researched(Tech.Rotation)?"首次跌破半数未溃退，轮防回复 8% 军力。":""):
                "每半秒交锋，点击或按 1 / 2 / 3 换招。"+(WorldBattle?"":"特质提示只亮半秒，已选对就保持。")+"不可暂停，长按 1 秒撤退。",19,muted);
            if(!chapter.DefenseFight && Button(R(235,699,258,56),chapter.InterceptFight?"返回局势":"返回敌情")) { BattleBack(); return; }
            if(Button(R(520,699,258,56),"重温演练"))
            {
                drillStep=0;
                drillRetry=false;
                return;
            }
            if(Button(R(1000,699,363,56),"开始交锋",true,openingOrder.HasValue) &&
                chapter.StartBattle(openingOrder.Value,BattleTime))
            {
                // Scripted campaign checks fast-forward the clock without rendering.
                if (!WorldBattle && (evidence==null || Array.IndexOf(Environment.GetCommandLineArgs(),"-fief-signal-review")>=0))
                    f.RequireAlertDisplay();
                formationAt=Now;
                // With scouts the first warning coincides with the opening horn.
                soundedTick = 0;
                pending=Cue.StartHorn;
            }
        }

        void DrillFocus(Rect r, int step)
        {
            Color bright=C(0xffda66);
            Rect frame=R(r.x-8,r.y-8,r.width+16,r.height+16);
            Stroke(R(r.x-11,r.y-11,r.width+22,r.height+22),C(0xffc03b,85),5);
            Stroke(frame,bright,5);
            Rect tab=R(r.center.x-145,frame.y-48,290,49);
            Fill(tab,bright);
            Label(tab,$"{(drillRetry?"再试一次":"点击这里")}  /  按 {step+1}",22,deep,Center);
        }

        void OrderCards(Skirmish f,float x,float y,float width)
        {
            bool preparing=f.Result==Outcome.Preparing;
            int step=drillStep;
            Order? selected=step>=0?null:preparing?openingOrder:f.Selected;
            for(int i=0;i<3;i++)
            {
                var o=(Order)i;
                bool chosen=selected==o;
                Rect r=R(x+i*(width+22),y,width,115);
                Fill(r,i==step?C(0x366354):chosen?C(0xe0bd7e):Over(r)?C(0x39584d):C(0x203a34));
                Stroke(r,chosen?ivory:Over(r)?gold:brass,chosen?2:1);
                if(i==step) DrillFocus(r,step);
                Label(R(r.x+20,y+9,width-38,48),$"{i+1}    {OrderName(o)}",26,chosen?deep:ivory);
                if(chosen) Jewel(r.xMax-31,y+33,10,deep);
                string summary=i==0?"正面施压，稳步削弱敌军":i==1?"稳住阵形，减轻伤亡":"冒险突袭，抓住敌军破绽";
                bool advised=f.Alert!=TraitAlert.None && o==f.AlertOrder;
                bool gap=!preparing && i==2 && f.Situation==BattleEvent.LooseRanks;
                if(advised)
                {
                    var tint=AlertTint(o);
                    Stroke(In(r,-5),tint,4);
                    summary=AlertInfo(f.Alert).effect;
                    Label(R(r.x+168,y+10,width-220,44),chosen?"保持":"换招",20,chosen?deep:tint,Right);
                }
                else if(gap)
                {
                    summary="敌阵散开，得手可重创";
                    if(!chosen) Stroke(r,mint,2);
                }
                Label(R(r.x+20,y+60,width-35,41),summary,19,chosen?ink:advised?AlertTint(o):gap?mint:muted);
                if(step>=0 && i!=step) Fill(r,C(0x020d0c,135));
                if(Hit(i==step?R(r.x-8,y-56,width+16,r.height+64):r)) PickOrder(o);
            }
            int hover=-1;
            for(int i=0;i<3;i++) if(Over(R(x+i*(width+22),y,width,115))) hover=i;
            string help=hover switch
            {
                _ when f.Alert==TraitAlert.Gap => "这次奇袭得手伤害更高，但并不更容易成功。箭落前记得回防。",
                _ when f.Alert is TraitAlert.ShieldFlank or TraitAlert.LakeFlank => "侧翼暂时失守，奇袭更易得手，失手仍会多受伤害。",
                _ when f.Alert!=TraitAlert.None => $"这一拍建议{OrderName(f.AlertOrder)}。已选对就保持，结算后按战况换招。",
                _ when f.Situation==BattleEvent.OurCollapse => chapter.DefenseFight?"我军溃败，切换防守减少损失，稳住阵脚后再反击。":"我军溃败时只能防守减伤或长按撤退。稳住阵脚后，当前战术会继续生效。",
                _ when f.Situation==BattleEvent.EnemyCollapse => "敌军正在溃败，追击更有力。趁敌人无法还击，进攻压低敌军军力。",
                0 when f.Situation==BattleEvent.Ambush => "进攻  /  伏兵正在等你强攻。可先稳守，或从侧翼奇袭。",
                0 when f.Situation==BattleEvent.Divide => "进攻  /  敌军分往两翼，正面进攻能重创中军。",
                0 when f.Situation==BattleEvent.ShieldGap => "进攻  /  盾阵裂开，趁机直击中军。",
                0 when f.Situation==BattleEvent.SpearLine => "进攻  /  随枪阵压上，既能重创敌人，又能压制反击。",
                0 when f.Situation==BattleEvent.Bulwark => "进攻  /  敌方盾阵挡住正面攻势，可尝试奇袭侧翼。",
                0 => "进攻  /  正面施压。齐射后持续进攻可带动冲锋，但挡不住反击。",
                1 when f.Situation is BattleEvent.EnemyCharge or BattleEvent.Breakthrough or BattleEvent.EnemyReserves => "防守  /  迎击来敌，既能减少损失，又能加强反击。",
                1 when f.Situation is BattleEvent.Encircle or BattleEvent.Divide => "防守  /  盾阵难护两翼。留意接下来的齐射。",
                1 => $"防守  /  借{chapter.Target.Cover}挡箭可减少损失。箭落后留意战况，敌军不一定露出破绽。",
                2 when f.Situation==BattleEvent.LooseRanks => "奇袭  /  敌军队形松散，得手伤害更高，但并不更容易成功。别错过挡箭。",
                2 when f.Situation==BattleEvent.Feint => "奇袭  /  敌军正在引你入伏。稳步进攻，不要贸然绕后。",
                2 when f.Situation is BattleEvent.Bulwark or BattleEvent.Flank => "奇袭  /  绕过正面，得手可重创侧翼，失手仍会遭到反击。",
                2 when f.Situation is BattleEvent.Standoff or BattleEvent.Encircle or BattleEvent.Divide => "奇袭  /  此时得手也只能小胜。可等敌军露出破绽再出手。",
                2 => "奇袭  /  齐射后得手多于失手，可打散敌军。失手更多则我军阵脚不稳。",
                _ => step>=0?"按金框提示练习换招。悬停可查看战术详情。":preparing?"悬停查看详情。开战后沿用当前指令，连点不会增加攻击次数。":"点击或按 1 / 2 / 3 换招，指令持续生效。悬停查看详情。"
            };
            Label(R(x,y+125,3*width+44,46),help,preparing?19:18,preparing||hover<0?muted:gold);
        }

        void HoldButton(Skirmish f)
        {
            Rect r=R(1218,681,317,115);
            var e=Event.current;
            if (f.Holding && (e.rawType==EventType.MouseUp || !r.Contains(mouse)))
                chapter.HoldRetreat(false,BattleTime);
            if (Hit(r)) chapter.HoldRetreat(true,BattleTime);
            Fill(r,Over(r)?C(0x633c32):C(0x362923));
            Stroke(r,coral);
            Label(r,f.Holding?"正在撤退…":"长按 1 秒撤退",23,coral,Center);
            Bar(r.x,r.yMax-7,r.width,(float)(f.HeldFor(BattleTime)/Skirmish.HoldSeconds),coral);
            Label(R(r.x,806,r.width,46),"松开取消",17,muted,Center);
        }
    }
}
