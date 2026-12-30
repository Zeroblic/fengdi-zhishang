using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        int campId=District.East;
        int raised;
        float raisedAt=-10;
        static readonly Rect GoalRect=new Rect(28,214,303,96);
        static readonly Vector2[] banners={
            default,new(0,-65),new(0,-72),new(-42,-66),
            new(0,-66),new(-14,-65),new(0,-66),new(0,-95),new(-23,-71),new(-260,-14)
        };
        // Map-space boundaries. Geography is presentation only: routes come from District.
        static readonly Vector2[][] borders={
            null,
            new Vector2[]{new(323,286),new(570,195),new(675,306),new(600,438),new(626,514),new(560,590),new(354,618),new(322,523),new(360,399)},
            new Vector2[]{new(560,590),new(694,608),new(811,598),new(956,570),new(1030,615),new(996,739),new(934,840),new(679,799),new(563,711)},
            new Vector2[]{new(956,570),new(1074,420),new(1080,300),new(1220,281),new(1374,335),new(1396,476),new(1274,588),new(1030,615)},
            new Vector2[]{new(4,4),new(677,4),new(570,195),new(323,286),new(125,262),new(4,323)},
            new Vector2[]{new(4,323),new(125,262),new(323,286),new(360,399),new(322,523),new(354,618),new(180,721),new(4,688)},
            new Vector2[]{new(4,688),new(180,721),new(354,618),new(560,590),new(563,711),new(679,799),new(682,938),new(4,938)},
            new Vector2[]{new(682,938),new(679,799),new(934,840),new(996,739),new(1030,615),new(1274,588),new(1499,636),new(1668,593),new(1668,938)},
            new Vector2[]{new(1374,335),new(1491,290),new(1668,299),new(1668,593),new(1499,636),new(1274,588),new(1396,476)},
            new Vector2[]{new(1030,4),new(1668,4),new(1668,299),new(1491,290),new(1374,335),new(1220,281),new(1080,300),new(980,150)}
        };
        static readonly int[] heraldry={0,0x84302b,0x9f4825,0x9d3726,0x385766,0x75333b,0x876421,0x304b77,0x3d6968,0x683e6f};
        static readonly int[] marks={0,3,3,3,2,7,0,3,1,6};

        void Seal(District area,Vector2 p,bool ours,float scale=1)
        {
            float x=p.x,y=p.y;
            Color cloth=ours?C(0x235746):C(heraldry[area.Id]);
            void Shield(float k, Color tint)
            {
                float v=k*scale;
                Fill(R(x-v,y-v*1.05f,2*v,1.52f*v),tint);
                for(int j=0;j<10;j++)
                {
                    float w=v*(1-j*.098f);
                    Fill(R(x-w,y+v*(.45f+j*.088f),2*w,v*.10f),tint);
                }
            }
            Shield(24,deep); Shield(21,ours?mint:gold); Shield(19,cloth);
            Icon(ours?6:marks[area.Id],x,y-scale,.94f*scale,ivory);
        }

        void GoalCard()
        {
            Rect r=GoalRect;
            int count=chapter.TerritoryGain;
            Color tint=M.Unified?mint:gold;
            Fill(r,C(Over(r)?0x243c32:0x102521,241)); Stroke(r,Over(r)?gold:rule);
            Fill(R(r.x,r.y,4,r.height),tint);
            Label(R(48,218,198,26),M.Unified?"主线已完成":"主线任务",16,tint);
            Label(R(185,218,125,26),"行军图   Q  ›",16,muted,Right);
            Label(R(48,242,192,39),"统一完整领土",24,ivory,Left,true);
            Label(R(227,242,81,39),$"{count} / 9",23,tint,Right);
            for(int i=0;i<District.Count;i++) Fill(R(48+29*i,288,25,6),i<count?mint:C(0x526153));
            if (Hit(r,"查看九片领土、进军方向和收复进度")) Show(Page.Frontier);
        }

        Rect BannerRect(District a)
        {
            Vector2 pin=Anchor(a.Site);
            Vector2 shift=Vector2.Lerp(banners[a.Id],new Vector2(0,-64),Mathf.Clamp01(zoom-1));
            Vector2 p=pin+shift;
            p.x=Mathf.Clamp(p.x,111,W-111);
            p.y=Mathf.Clamp(p.y,122,732);
            if(page==Page.None && p.y<351 && p.x<434) p.x=445;
            if(p.x>1150 && p.y<(chapter.Threat?308:226)) p.x=1140;
            return R(p.x-95,p.y-29,190,58);
        }

        void Border(District a)
        {
            Vector2[] loop=borders[a.Id];
            Color tint=M.Owns(a.Id)?mint:M.CanAttack(a.Id)?coral:gold;
            Vector2 Pos(Vector2 pt) => mapArea.center+pan+zoom*new Vector2(
                (pt.x/1672f-.5f)*mapArea.width,(pt.y/941f-.5f)*mapArea.height);
            Vector2 prev=Pos(loop[loop.Length-1]);
            foreach(var vertex in loop)
            {
                Vector2 end=Pos(vertex);
                Line(prev.x,prev.y,end.x,end.y,C(0x10221f,170),5);
                Line(prev.x,prev.y,end.x,end.y,tint,2);
                Jewel(end.x,end.y,5,tint);
                prev=end;
            }
        }

        bool RegionHover(District a)
        {
            if (!mapArea.Contains(mouse) || OverMapUI(R(mouse.x,mouse.y,1,1))) return false;
            Vector2 pin=Anchor(a.Site);
            return !block && (BannerRect(a).Contains(mouse) || (pin-mouse).sqrMagnitude<27*27);
        }

        void FrontierLayer()
        {
            for(int i=1;i<=District.Count;i++)
            {
                var a=District.At(i);
                bool ours=M.Owns(i);
                Vector2 pin=Anchor(a.Site);
                if (!mapArea.Contains(pin)) continue;
                if (raised==i && Now-raisedAt<1.8f)
                {
                    float t=(Now-raisedAt)/1.8f;
                    Jewel(pin.x,pin.y,32+110*t,C(0x92efbc,(int)(255*(1-t))),true);
                }
                if (ours && (!a.Lord || NamesVisible))
                {
                    if (a.Lord && !OverMapUI(R(pin.x-22,pin.y-54,44,44)))
                        Seal(a,pin+new Vector2(0,-38),true,.72f);
                    if(!block && (pin-mouse).sqrMagnitude<22*22) Border(a);
                    continue;
                }

                Rect r=BannerRect(a);
                bool hover=RegionHover(a);
                bool ready=M.CanAttack(i);
                Color accent=ours?mint:ready?coral:gold;
                if(hover) Border(a);
                Line(pin.x,pin.y,r.center.x,r.center.y,deep,4);
                Line(pin.x,pin.y,r.center.x,r.center.y,accent,1.5f);
                if(!OverMapUI(R(pin.x-9,pin.y-9,18,18)))
                {
                    Jewel(pin.x,pin.y,17,deep);
                    Jewel(pin.x,pin.y,12,accent);
                }
                Fill(R(r.x+2,r.y+4,r.width,r.height),C(0x07100c,114));
                Fill(r,ours?C(0x153a30,241):ready?C(0x411e19,242):C(0x211e1c,235));
                Stroke(r,hover?ivory:accent,hover?2.3f:1.2f);
                Seal(a,new Vector2(r.x+26,r.center.y),ours,.84f);
                Label(R(r.x+55,r.y+2,131,29),ours?a.Name:a.Holder,19,ivory);
                Label(R(r.x+55,r.y+29,131,25),ours?"已收复  ·  查看":ready?"可攻  "+a.Estimate:"未接壤",16,accent);
                if (!hover) continue;
                tooltip=ours?a.Name+"  ·  已归属庄园":ready?$"{a.Name}  ·  {a.Estimate}  ·  建造点 {a.Plots} 处":a.Name+"  ·  "+a.Holder;
                if(Hit(r) || Hit(R(pin.x-27,pin.y-27,54,54))) Show(Page.Camp,i);
            }
        }

        // The command board and the clickable map use the exact same adjacency graph.
        static readonly Vector2[] routes={
            new(800,274),new(430,409),new(800,409),new(1170,409),
            new(300,597),new(500,597),new(700,597),new(900,597),new(1100,597),new(1300,597)
        };
        void Campaign()
        {
            Head(R(169,98,1262,714),"统一完整领土",M.Unified?"主线完成   /   河湾重归一统":"主线任务   /   收复庄园外围的九片领土");
            Label(R(761,134,581,49),$"已收复 {chapter.TerritoryGain} / 9      威望 +{chapter.Prestige}      常规兵 {M.Troops} 人",22,gold,Right);
            for(int i=1;i<=District.Count;i++)
            {
                District a=District.At(i);
                for(int j=0;j<i;j++) if(a.Borders(j))
                {
                    bool linked=j==0 || M.Owns(i) || M.Owns(j);
                    Line(routes[j].x,routes[j].y,routes[i].x,routes[i].y,linked?gold:C(0x68756d),linked?3:2);
                }
            }
            Rect root=R(656,241,288,66);
            Fill(root,C(0x253e35)); Stroke(root,gold);
            Crest(698,274,.78f);
            Label(R(728,241,197,66),manorName,22,ivory,Center,true);
            for(int i=1;i<=District.Count;i++)
            {
                District a=District.At(i);
                bool own=M.Owns(i), open=M.CanAttack(i);
                Vector2 v=routes[i];
                Rect r=R(v.x-87,v.y-56,174,112);
                Color accent=own?mint:open?coral:muted;
                Fill(r,own?C(0x193b31):open?C(0x492921):C(0x23302c));
                Stroke(r,Over(r)?ivory:accent,Over(r)?2.5f:1);
                Seal(a,v+new Vector2(-59,-27),own,.68f);
                Label(R(r.x+53,r.y+8,119,35),a.Name,20,ivory,Left,true);
                Label(R(r.x+5,r.y+43,164,30),own?$"建造点 {a.Plots} 处":a.Holder,17,muted,Center);
                Label(R(r.x+2,r.y+72,170,34),own?"已收复":open?"可攻  "+a.Estimate:"未接壤",17,accent,Center);
                if(Hit(r,own?"查看已收复土地":open?$"查看敌情  ·  建造点 {a.Plots} 处":"查看占领者及相邻路线"))
                { Show(Page.Camp,i); return; }
            }
            Divide(213,690,1174);
            Label(R(214,704,934,77),M.Unified?"九片领土已全部收复。各处建造点永久开放，可继续经营庄园。":
                "从主庄园沿连线进军，接壤即可出征。点击任一据点查看详情。\n未接壤时只知道占领者。收复一片，永久开放当地建造点。",19,ivory);
            if(Button(R(1150,717,231,51),"返回庄园",true)) Close();
        }

        void DistrictIntel(District area)
        {
            bool own=M.Owns(area.Id), ready=M.CanAttack(area.Id);
            Head(R(432,176,736,540),area.Name,own?"主庄园   /   已收复":ready?"外围军情   /   可出征":"外围军情   /   未接壤");
            Seal(area,new Vector2(506,343),own,1.35f);
            Label(R(568,296,555,48),own?manorName:area.Holder,29,ivory,Left,true);
            string claim=own?$"建造点 {area.Plots} 处   ·   {area.Terrain}":ready?
                $"敌军{area.Estimate}    /    建造点 {area.Plots} 处": "与已控制的土地接壤后，才能探明守军。";
            Label(R(568,344,558,46),claim,20,own?mint:ready?coral:muted);
            Divide(470,405,658);
            string road=area.Borders(0)?"主庄园":"";
            for(int j=1;j<=District.Count;j++) if(area.Borders(j))
                road+=(road==""?"":"、")+District.At(j).Name;
            Label(R(470,418,661,70),(ready||own?"相邻：":"需先收复其中一处：")+road,19,gold);
            Label(R(470,490,658,70),own?"选择地块查看建设情况，建造费用以金币支付。":
                ready?$"我军 {M.Troops} 人     ·     本月预计补兵 {NextTroops} 人": "可在行军图中查看其他路线。",21,ivory);
            Divide(470,582,658);
            if (Button(R(470,612,190,57),"行军图")) Show(Page.Frontier);
            if (own && area.Extra>=0)
            {
                if(Button(R(680,612,208,57),"地块乙")) OpenSite(area.Extra);
            }
            else if(Button(R(680,612,208,57),"定位据点")) { Show(Page.None); FocusSite(area.Site); }
            if(Button(R(908,612,220,57),own?(area.Plots>1?"地块甲":"查看地块"):ready?"出征布阵":"尚未接壤",true,ready||own))
            {
                if(own) OpenSite(area.Site);
                else Deploy();
            }
        }

        void ReturnFromVictory(bool build)
        {
            raised=chapter.Target.Id;
            raisedAt=Now;
            ResetMap();
            if(build) OpenSite(chapter.Target.Site);
            else Show(M.Unified?Page.Frontier:Page.None);
            Note(chapter.News);
        }
    }
}
