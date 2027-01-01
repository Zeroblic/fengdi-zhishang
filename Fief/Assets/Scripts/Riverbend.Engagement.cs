using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // Rendering only. Arrows follow the battle deadline; hit effects follow
        // committed history, even if the player changes orders during that frame.
        const float FrontY = 449;
        void DrawEngagement(Skirmish f, float next)
        {
            if (Event.current.type != EventType.Repaint) return;
            float ours = (float)(f.Power / f.StartPower);
            float theirs = (float)(f.EnemyPower / f.EnemyStartPower);
            float seam = 800 + (ours - theirs) * 155;
            float beat = 1 - next / (float)Skirmish.Step;
            float impact = f.Tick == 0 ? 0 : Mathf.Max(0, 1 - beat * 3);
            float push = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f, 1, beat));
            float change = Mathf.SmoothStep(0, 1, (Now-formationAt)*5);
            bool oursBroken = f.Situation == BattleEvent.OurCollapse;
            bool theirsBroken = f.Situation is BattleEvent.Rout or BattleEvent.EnemyCollapse;

            Fill(R(0,165,W,415),C(0x081610,49));
            if (f.Situation==BattleEvent.Fog) Fill(R(0,165,W,415),C(0xc8e2df,97));
            Line(seam,337,seam,561,C(0xffdda4,118),2);
            Jewel(seam,FrontY,11 + 12*impact,gold,true);
            Formation(seam,1,oursBroken?Order.Attack:f.Selected,ours,mint,push,impact,change,oursBroken);
            var enemyShape=f.Alert switch
            {
                TraitAlert.ForestRaid or TraitAlert.Split or TraitAlert.LakeCenter => Order.Trick,
                TraitAlert.WarCry or TraitAlert.LakeRush or TraitAlert.Overreach => Order.Attack,
                _ => f.Formation
            };
            Formation(seam,-1,enemyShape,theirs,coral,push,impact,1,theirsBroken,
                f.Situation==BattleEvent.LooseRanks || f.Alert==TraitAlert.Rotation);
            if (f.Situation is BattleEvent.EnemyLeaderLost or BattleEvent.OurLeaderLost)
            {
                // The standard falls behind the disrupted line, away from the arrow callout.
                bool friendly = f.Situation==BattleEvent.OurLeaderLost;
                float side=friendly?-1:1;
                float tilt=Mathf.SmoothStep(0,1,Mathf.Clamp01((4-f.ResponseBeatsLeft+beat)*.8f))*1.23f;
                float dx=side*Mathf.Sin(tilt), dy=-Mathf.Cos(tilt);
                float x=800+side*561, y=355;
                Line(x,y,x+dx*107,y+dy*107,deep,9);
                Line(x,y,x+dx*107,y+dy*107,gold,4);
                for(int i=0;i<13;i++)
                {
                    float l=100-i*3, w=side*(68-i*4);
                    Line(x+dx*l,y+dy*l,x+dx*l-dy*w,y+dy*l+dx*w,friendly?mint:coral,4);
                }
                Jewel(x,y,12,gold,true);
            }
            if (f.VolleyIn==1) ArrowFlight(seam,beat,f.Situation==BattleEvent.Barrage);
            BattleSignals(f,next);
            if (f.Tick != 0) HitResponse(f,seam,beat,impact);
        }

        void BattleSignals(Skirmish f, float next)
        {
            var box = R(405,180,790,90);
            if (f.Alert!=TraitAlert.None)
            {
                var order=f.AlertOrder;
                var tint=AlertTint(order);
                var cue=AlertInfo(f.Alert);
                Fill(box,order==Order.Guard?C(0x431a1a,251):C(0x0b2420,251));
                Stroke(box,tint,2);
                Label(R(420,185,296,73),cue.name,34,tint,Center,true);
                var key=R(730,197,54,51);
                Fill(key,tint);
                Label(key,$"{(int)order+1}",30,deep,Center);
                Label(R(804,185,213,73),(f.Selected==order?"保持":"立即")+OrderName(order),30,ivory);
                Fill(R(1016,201,1,42),tint);
                Label(R(1022,185,161,73),$"{next:0.00} 秒",23,tint,Center);
                Bar(box.x+1,box.yMax-6,box.width-2,next/(float)Skirmish.Step,tint);
            }
            else SituationPanel(f,box,next);
            VolleyOrIntent(f,box,next);
        }

        void SituationPanel(Skirmish f,Rect box,float next)
        {
            var info = EventInfo(f.Situation);
            Fill(box,C(0x081c1a,245));
            Stroke(box,info.color);
            Label(R(box.x,185,box.width,41),info.name,26,info.color,Center,true);
            string detail = f.Cause is BattleCause.None or BattleCause.Adapted ? info.effect : $"{CauseName(f.Cause)}，{info.effect}";
            Label(R(box.x,226,box.width,37),detail,20,ivory,Center);
            if (f.ResponseBeatsLeft>0)
            {
                float remaining = (f.ResponseBeatsLeft-1 + next/(float)Skirmish.Step) / 4;
                Fill(R(box.x,box.yMax-4,box.width*remaining,4),info.color);
            }
        }

        void VolleyOrIntent(Skirmish f,Rect box,float next)
        {
            var strip = R(box.x,box.yMax,box.width,48);
            // The last four beats have no volley warning, even with scouts.
            if (f.Intent is BattleEvent intent)
            {
                float delay = (f.ResponseBeatsLeft-1)*(float)Skirmish.Step+next;
                string advice = intent switch
                {
                    BattleEvent.EnemyCharge => "冲锋    防守迎击",
                    BattleEvent.Divide => "分兵    正面进攻",
                    _ => "列盾    奇袭侧翼"
                };
                Fill(strip,C(0x302817,248));
                Stroke(strip,gold);
                Label(strip,$"{delay:0.0} 秒后    敌军{advice}",22,gold,Center,true);
                return;
            }
            if (f.VolleyIn > f.WarningTicks) return;

            // With or without scouts the urgent cue always coincides with the bow.
            float seconds = (f.VolleyIn-1)*(float)Skirmish.Step+next;
            bool imminent = f.VolleyIn<=3;
            Color red = EventInfo(BattleEvent.Volley).color;
            Fill(strip,imminent?C(0x641f1e,248):C(0x220f11,238));
            string cue = !imminent?"敌军张弓":f.VolleyIn==1?"箭矢离弦":"箭雨将至";
            Label(strip,$"{cue}   {seconds:0.0} 秒",imminent?24:20,imminent?ivory:red,Center);
            float length = strip.width * .5f * seconds / (f.WarningTicks*(float)Skirmish.Step);
            Fill(R(800-length,strip.yMax-4,2*length,4),red);
            if (imminent)
            {
                Stroke(strip,red,2);
                for (int dir=-1;dir<=1;dir+=2)
                {
                    float x = 800+dir*(147+seconds*64);
                    Line(x+dir*12,285,x,294,red,3);
                    Line(x,294,x+dir*12,303,red,3);
                }
            }
        }

        void Formation(float seam,int dir,Order shape,float ratio,Color tint,
            float push,float impact,float blend,bool scattering,bool loose=false)
        {
            int ranks = Mathf.CeilToInt(ratio*5);
            bool wall = shape==Order.Guard, wings = shape==Order.Trick;
            float recoil = impact*(wall?3:10);
            for (int row=-2;row<=2;row++)
            {
                if (wings && row==0) continue;
                int flank = Mathf.Abs(row);
                float spacing = wall?32:wings?46:40;
                float y = FrontY+row*Mathf.Lerp(38,spacing,blend);
                float distance = wall?145:wings?110-flank*23:76+flank*39;
                float lunge = wall?0:wings?push*flank*24:push*51;
                if (loose)
                {
                    // Break the line without the retreat animation used for a rout.
                    y += row*6;
                    distance += (row%2==0 ? 51 : 4) + row*11;
                    lunge *= .25f;
                }
                if (scattering)
                {
                    float fallBack = (Mathf.Sin(Now*5+row)+1)*18;
                    distance += flank*28+fallBack;
                    y += row*fallBack*.21f;
                    lunge = 0;
                }
                float x = seam-dir*(Mathf.Lerp(106,distance,blend)+recoil-lunge);
                for (int j=0;j<ranks;j++)
                {
                    float px = x-dir*j*(wall?40:47);
                    float py=loose ? y+((j+row+2)%3-1)*6 : y;
                    Jewel(px,py,28,deep);
                    Jewel(px,py,21,tint,j!=0);
                }
                if (wall)
                {
                    float edge = x+dir*29;
                    Line(edge,y-16,edge,y+16,deep,12);
                    Line(edge,y-15,edge,y+15,tint,6);
                    Jewel(edge,y,10,deep);
                    Jewel(edge,y,6,gold);
                }
                else if (!loose && !scattering && (!wings || flank==2))
                {
                    // Forward-facing tips; the two outer wings reach past the centre.
                    Line(x+dir*19,y-7,x+dir*26,y,tint,3);
                    Line(x+dir*26,y,x+dir*19,y+7,tint,3);
                }
            }
        }

        void ArrowFlight(float seam,float beat,bool dense)
        {
            int rows=dense?4:2;
            for (int i=-rows;i<=rows;i++)
            {
                float lane = i * (2f/rows);
                float t = Mathf.Clamp01((beat-.045f*Mathf.Abs(lane))*1.1f);
                float x = seam+190-306*t;
                float y = FrontY+lane*29-40*Mathf.Sin(t*Mathf.PI);
                float slope = 13*Mathf.Cos(t*Mathf.PI);
                Line(x+49,y+slope*1.5f,x,y,C(0xffbe6c,108),5);
                Line(x+32,y+slope,x,y,ivory,2);
                Line(x+10,y+slope*.3f-6,x,y,coral,4);
                Line(x+10,y+slope*.3f+6,x,y,coral,4);
            }
        }

        void HitResponse(Skirmish f,float seam,float beat,float impact)
        {
            var hit = f.History[f.Tick-1];
            bool block = hit.Volley && hit.Used==Order.Guard;
            if (impact>0)
            {
                float x = hit.Volley?seam-116:seam;
                for (int i=0;i<8;i++)
                {
                    float a = i*Mathf.PI/4;
                    float dx = Mathf.Cos(a), dy = Mathf.Sin(a);
                    float d = 12+(1-impact)*34;
                    Line(x+d*dx,FrontY+d*dy,x+(d+impact*17)*dx,FrontY+(d+impact*17)*dy,
                         block?mint:gold,3);
                }
            }
            // Keep a volley result readable for a full second while tactics resume.
            if (hit.Volley || (f.Tick>=2 && f.History[f.Tick-2].Volley))
            {
                var shot = hit.Volley?hit:f.History[f.Tick-2];
                bool held = shot.Used==Order.Guard;
                string message=shot.Alert!=TraitAlert.None ? AlertResult(shot).text : held?"格挡成功":"箭雨命中";
                BattleCallout(174,message,held?mint:coral,(hit.Volley?beat:1+beat)*.5f);
            }
            if (hit.Alert!=TraitAlert.None && !hit.Volley)
            {
                var result=AlertResult(hit);
                BattleCallout(hit.AlertOrder==Order.Guard?174:1426,result.text,result.color,beat);
            }
            else if (hit.Used==Order.Trick && !hit.Suppressed)
            {
                bool heavy=hit.Event==BattleEvent.LooseRanks ||
                    (f.Trait==GuardTrait.Entrenched && f.TraitWindow(hit.Event));
                BattleCallout(1426,!hit.TrickWorked?"奇袭失手":heavy?"奇袭重创":"奇袭得手",hit.TrickWorked?mint:coral,beat);
            }
        }

        void BattleCallout(float centre,string message,Color tint,float age)
        {
            Rect box = R(centre-100,FrontY-15-age*15,200,50);
            Fill(box,C(0x081c1a,239));
            Stroke(box,tint);
            Label(box,message,23,tint,Center,true);
        }
    }
}
