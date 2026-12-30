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
        static (string name, Color color, string effect) EventInfo(BattleEvent e) => e switch
        {
            BattleEvent.Rout => ("敌军局部溃逃",C(0x77eb96),"敌军反击减弱"),
            BattleEvent.Charge => ("我军高呼冲锋",C(0x77eb96),"进攻更有力"),
            BattleEvent.Opening => ("敌方阵脚不稳",C(0x77eb96),"奇袭更易得手"),
            BattleEvent.Volley => ("敌军齐射",C(0xff7373),"箭雨将至"),
            BattleEvent.Standoff => ("两军对峙",gold,"双方攻势放缓"),
            _ => ("怒吼对砍",gold,"双方攻势加剧")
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
            chapter.CancelDeployment();
            if (M.Owns(campId)) ReturnFromVictory(false);
            else Show(Page.Camp,campId);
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
            if (page != Page.Battle || soundedTick < 0) return;
            var f = chapter.Fight;
            if (f.Result == Outcome.Active) chapter.AdvanceBattle(BattleTime);

            // SelectOrder and HoldRetreat can also resolve a tick or finish a fight.
            if (f.Finished)
            {
                soundedTick = -1;
                openingSoundAt = double.PositiveInfinity;
                Signal(f.Won ? (M.Unified ? Cue.Unify : Cue.Victory) :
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
                    openingSoundAt = BattleTime + .24;
                }
                else if (f.VolleyIn == f.WarningTicks) Signal(Cue.WarDrum);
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
                Label(R(500,384,600,112),"目前没有常规兵。可在兵营派自由民或贵族练兵，月末补兵后再来。此次没有战损，也未消耗月份。",22,ivory);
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

            float next = Mathf.Clamp((float)(f.NextTime-BattleTime),0,.5f);
            float volley = (f.VolleyIn-1)*.5f+next;
            Fill(R(0,0,W,165),C(0x081c1c,245));
            Fill(R(0,162,W,2),brass);
            StrengthBar(64,manorName,f.Power,f.StartPower,mint,false);
            StrengthBar(944,chapter.Target.Holder,f.EnemyPower,f.EnemyStartPower,coral,true);
            Label(R(662,28,276,50),chapter.Target.Battlefield,32,gold,Center,true);
            Label(R(662,80,276,38),$"交锋   {f.Tick*.5:0.0} 秒",20,ivory,Center);
            float seam = 800 + (float)(f.Power/f.StartPower-f.EnemyPower/f.EnemyStartPower)*155;
            float pulse = Mathf.Clamp01((next-.29f)*5);
            // Abstract map formations: a wedge, a compact line or two flanks.
            // The enemy order is never printed. Marks show bands of power, not people.
            Formation(seam,1,f.Selected,f.Power/f.StartPower,mint,pulse,Mathf.Clamp01((Now-formationAt)*5));
            Formation(seam,-1,f.Formation,f.EnemyPower/f.EnemyStartPower,coral,pulse,1);
            Line(seam,334,seam,547,C(0xffdda4,130),2);
            Jewel(seam,440,12+pulse*18,gold,true);

            Fill(R(347,194,906,108),C(0x081c1a,237));
            var info=EventInfo(f.Situation);
            Stroke(R(347,194,906,108),info.color);
            Label(R(365,199,870,45),info.name,26,info.color,Center,true);
            Label(R(365,245,870,44),f.Situation==BattleEvent.Volley?$"{info.effect}   {volley:0.0} 秒":info.effect,20,ivory,Center);
            if(f.VolleyIn>1 && f.VolleyIn<=f.WarningTicks)
            {
                var danger=EventInfo(BattleEvent.Volley);
                Rect warning=R(347,302,906,42);
                Fill(warning,C(0x220f11,248));
                Label(warning,$"{danger.name}倒计时   {volley:0.0} 秒",21,danger.color,Center);
            }

            Fill(R(0,580,W,320),C(0x071917,247));
            Fill(R(0,580,W,2),brass);
            string previous="尚未接敌";
            if(f.Tick>0)
            {
                var h=f.History;
                var v=h[f.Tick-1];
                string trick=v.Used==Order.Trick?(v.TrickWorked?"奏效":"失手"):"";
                previous=$"上次：{OrderName(v.Used)}{trick}";
                var lastEvent=EventInfo(v.Event);
                Label(R(335,596,405,47),lastEvent.name,21,lastEvent.color);
            }
            Label(R(65,596,265,47),previous,21,ivory);
            Label(R(765,596,408,47),$"当前：{OrderName(f.Selected)}    下次 {next:0.0} 秒",21,gold,Right);
            Bar(65,650,1106,1-next*2,gold);
            OrderCards(f,65,681,354);
            HoldButton(f);
        }

        void StrengthBar(float x,string title,double value,double max,Color color,bool enemy)
        {
            Label(R(x,22,592,49),title,30,ivory,enemy?Right:Left,true);
            Label(R(x,26,592,44),"军力",22,color,enemy?Left:Right);
            Fill(R(x,87,592,21),C(0x344541));
            float width=(float)(592*value/max);
            Fill(R(x+(enemy?592-width:0),87,width,21),color);
            for(int i=1;i<5;i++) Fill(R(x+118.4f*i,87,2,21),deep);
            Label(R(x,115,592,31),enemy?"当地守军":"常规军",16,muted,enemy?Right:Left);
        }

        void Formation(float seam,int dir,Order shape,double ratio,Color tint,float pulse,float blend)
        {
            int ranks=Mathf.CeilToInt((float)ratio*5);
            for(int row=-2;row<=2;row++)
            {
                if (shape==Order.Trick && row==0) continue;
                float shift=shape==Order.Attack?Mathf.Abs(row)*42:shape==Order.Guard?78:24;
                float spacing=shape==Order.Guard?30:shape==Order.Trick?49:39;
                float y=440+row*spacing;
                float x=seam-dir*(77+shift*blend-pulse*20);
                for(int j=0;j<ranks;j++)
                {
                    float px=x-dir*j*47;
                    Jewel(px,y,28,deep);
                    Jewel(px,y,21,tint,j!=0);
                }
                if (shape==Order.Guard) Line(x+dir*25,y-14,x+dir*25,y+14,tint,5);
            }
        }

        void FinishDrill()
        {
            chapter.BattleGuideSeen = true;
            drillStep = -1;
        }

        void BattleDrill(Skirmish f)
        {
            Head(R(176,105,1248,690),"战前演练",$"{chapter.Target.Battlefield}    /    第 {drillStep+1} 步，共 3 步    ·    不计时，无战损");
            string title = drillStep switch
            {
                0 => "怒吼对砍，试试正面进攻",
                1 => "齐射即将落下，切换防守",
                _ => "敌方阵脚不稳，趁机奇袭"
            };
            string tip = drillStep switch
            {
                0 => "进攻能削弱敌军，但也会遭到猛烈反击。",
                1 => $"倒计时归零前切到防守，借{chapter.Target.Cover}挡箭。",
                _ => "此时奇袭更易得手，失手则会露出破绽。"
            };
            Label(R(235,230,1128,54),title,28,EventInfo(drillStep switch { 0=>BattleEvent.Clash, 1=>BattleEvent.Volley, _=>BattleEvent.Opening }).color,Left,true);
            Label(R(235,286,1128,52),tip,21,ivory);
            Divide(235,348,1128);
            OrderCards(f,235,432,360);
            Label(R(235,612,1128,66),"实战每 0.5 秒结算一次，指令持续生效，不用连点。演练结束后可自由选择开场战术。",20,muted);
            if(Button(R(235,699,258,56),"返回敌情")) { BattleBack(); return; }
            if(Button(R(1000,699,363,56),"跳过演练")) FinishDrill();
        }

        void PrepareField(Skirmish f)
        {
            Head(R(176,105,1248,690),chapter.Target.Battlefield,"战前布阵    /    外围战斗");
            Label(R(235,232,1120,46),$"我方常规兵 {f.Army} 人    ·    初始军力 {f.StartPower:0.##}          {chapter.Target.Holder} {chapter.Target.Estimate}",24,ivory);
            string penalty=f.Penalty==0?"补给正常":(M.FoodShort?"缺粮 ":"")+(M.GoldShort?"缺金 ":"")+$"军力 −{f.Penalty}%";
            if (f.TerrainBonus > 0) penalty += $"    /    {(chapter.Target.Lord?"领界测绘":"山地向导")} +{f.TerrainBonus}%";
            Label(R(235,282,1130,43),penalty+$"    /    {chapter.Target.Cover}可挡箭，齐射前切换防守。",20,gold);
            Divide(235,348,1128);
            Label(R(235,362,1128,62),"选择开场战术",26,ivory,Left,true);
            OrderCards(f,235,432,360);
            Label(R(235,612,1128,66),"每 0.5 秒结算一次，点击或按 1 / 2 / 3 随时换招。交锋不能暂停，长按 1 秒可撤退。",20,muted);
            if(Button(R(235,699,258,56),"返回敌情")) { BattleBack(); return; }
            if(Button(R(520,699,258,56),"重温演练"))
            {
                drillStep=0;
                drillRetry=false;
                return;
            }
            if(Button(R(1000,699,363,56),"开始交锋",true,openingOrder.HasValue) &&
                chapter.StartBattle(openingOrder.Value,BattleTime))
            {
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
            Label(tab,$"{(drillRetry?"再试一次":"点击这里")}  /  按 {step+1}",22,deep,Center,true);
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
                Label(R(r.x+20,y+9,width-38,48),$"{i+1}    {OrderName(o)}",28,chosen?deep:ivory,Left,true);
                if(chosen) Jewel(r.xMax-31,y+33,10,deep);
                string summary=i==0?"正面施压，稳步削弱敌军":i==1?"稳住阵形，减轻伤亡":"冒险突袭，抓住敌军破绽";
                Label(R(r.x+20,y+60,width-35,41),summary,19,chosen?ink:muted);
                if(step>=0 && i!=step) Fill(r,C(0x020d0c,135));
                if(Hit(i==step?R(r.x-8,y-56,width+16,r.height+64):r)) PickOrder(o);
            }
            int hover=-1;
            for(int i=0;i<3;i++) if(Over(R(x+i*(width+22),y,width,115))) hover=i;
            string help=hover switch
            {
                0 => "进攻  /  正面交锋，持续削弱敌军。冲锋时更有威力，但挡不住敌军反击。",
                1 => $"防守  /  收拢阵形，减少损失，反击较弱。齐射时可借{chapter.Target.Cover}挡箭。",
                2 => "奇袭  /  绕击侧翼，敌方阵脚不稳时更容易得手。失手会让己方暴露在反击下。",
                _ => step>=0?"按金框提示练习换招。悬停可查看战术详情。":preparing?"悬停查看详情。开战后沿用当前指令，连点不会增加攻击次数。":"点击或按 1 / 2 / 3 换招，指令持续生效。悬停查看详情。"
            };
            Label(R(x,y+125,3*width+44,46),help,18,hover<0?muted:gold);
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
