using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        int campId=District.East;
        int raised;
        float raisedAt=-10;
        static readonly Rect GoalRect=new Rect(28,214,303,96);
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
            Label(R(48,242,192,39),chapter.JamLocked && !M.Unified?"抵御联军":LastExpedition?"第六地胜后禁攻":"统一完整领土",24,ivory,Left,true);
            Label(R(227,242,81,39),$"{count} / 9",23,tint,Right);
            for(int i=0;i<District.Count;i++) Fill(R(48+29*i,288,25,6),i<count?mint:C(0x526153));
            if (Hit(r,"查看九片领土、进军方向和收复进度")) Show(Page.Frontier);
        }

        // A single hit surface replaces the pin + leader + two-line card.
        // Owned lots keep their own building target, even in the overview.
        bool ShortPlate => Tier==MapTier.Routes || Tier==MapTier.Jobs;
        bool ShowBanner(District a) => !M.Owns(a.Id) || Tier==MapTier.Routes ||
            (Tier==MapTier.Crests && a.Lord);
        Rect PreferredBanner(District a)
        {
            Vector2 pin=Anchor(a.Site);
            bool ours=M.Owns(a.Id);
            if(!ShortPlate && !ours) return R(pin.x-20,pin.y-22,40,44);
            float width=ShortPlate ? (chapter.CanAttack(a.Id) ? 126 : 82) : 40;
            float height=ShortPlate ? 36 : 44;
            float direction=pin.y<175 || (a.Lord && pin.y<650) ? 1 : -1;
            var p=pin+new Vector2(0,direction*50);
            return R(p.x-width/2,p.y-height/2,width,height);
        }

        // The six keeps are fixed in survey space. Reuse the drawn rectangles
        // for pointer tests, including when an owned banner gives way to names.
        readonly Vector2[] keepOffsets=new Vector2[District.Count+1];
        readonly Rect[] keepBodies=new Rect[District.Count+1], groveCards=new Rect[District.Count+1];
        readonly Rect[] reserved=new Rect[2*(District.LastSite+1)+2*District.Count];
        int cardFrame=-1, reservedCount, reservedSites;
        float cardZoom;
        Vector2 cardPan;

        bool RoomForBanner(Rect r)
        {
            if(!VisibleLabel(r)) return false;
            for(int k=0;k<reservedCount;k++) if(reserved[k].Overlaps(r)) return false;
            return true;
        }

        Rect PlaceBanner(Rect preferred,Vector2 pin)
        {
            if(RoomForBanner(preferred)) return preferred;
            // Use the actual footprint, not the retired 190 x 58 card.
            Rect best=default;
            float distance=float.PositiveInfinity;
            for(int x=-2;x<=2;x++) for(int y=-3;y<=3;y++)
            {
                var spot=pin+new Vector2((preferred.width*.5f+32)*x,52*y);
                float d=(spot-pin).sqrMagnitude;
                if(d>=distance) continue;
                var r=preferred;
                r.center=spot;
                if(!RoomForBanner(r)) continue;
                best=r;
                distance=d;
            }
            return best;
        }

        void ArrangeGroveCards()
        {
            if(cardFrame==Time.frameCount && cardZoom==zoom && cardPan==pan) return;
            cardFrame=Time.frameCount;
            cardZoom=zoom;
            cardPan=pan;
            reservedCount=0;
            for(int site=0;site<=District.LastSite;site++)
            {
                bool open=M.OpenLand(site);
                if(!open && District.OfSite(site).Extra==site) continue;
                Vector2 p=Anchor(site);
                if(!mapArea.Contains(p)) continue;
                float radius=open ? PinRadius(site) : 27;
                reserved[reservedCount++]=R(p.x-radius,p.y-radius,radius*2,radius*2);
                if(!open || Tier==MapTier.Detail) continue;
                var name=MarkerRect(site,SiteTitle(site));
                if(VisibleLabel(name)) reserved[reservedCount++]=name;
            }
            reservedSites=reservedCount;
            float unit=1/grove.MetresPerPoint(mapArea,zoom);
            for(int i=4;i<=District.Count;i++)
            {
                if(keepOffsets[i]==Vector2.zero) keepOffsets[i]=grove.CitadelOffset(i,mapArea);
                Vector2 p=mapArea.center+pan+keepOffsets[i]*zoom;
                // 20 m base plus wall height, foreshortened at 36 degrees.
                keepBodies[i]=R(p.x-10*unit,p.y-11*unit,20*unit,22*unit);
                reserved[reservedCount++]=keepBodies[i];
            }
            for(int i=1;i<=District.Count;i++)
            {
                var a=chapter.Region(i);
                var pin=Anchor(a.Site);
                groveCards[i]=default;
                if(!mapArea.Contains(pin) || pin.y>=deck.yMax || !ShowBanner(a)) continue;
                var preferred=PreferredBanner(a);
                // Enemy shields sit on the existing target. The reservation
                // for their own pin already keeps the other controls away.
                if(!ShortPlate && !M.Owns(i)){
                    groveCards[i]=preferred;
                    continue;
                }
                groveCards[i]=PlaceBanner(preferred,pin);
                if(groveCards[i].width>0) reserved[reservedCount++]=In(groveCards[i],-4);
            }
        }

        Rect BannerRect(District a)
        {
            if(!InGrove) return PreferredBanner(a);
            ArrangeGroveCards();
            return groveCards[a.Id];
        }

        void InspectKeep()
        {
            if(block || pointerUsed || !mapArea.Contains(mouse) || OverMapUI(R(mouse.x,mouse.y,1,1))) return;
            for(int i=4;i<=District.Count;i++)
            {
                if(!keepBodies[i].Contains(mouse)) continue;
                // The building marker, its text and its actual footprint win
                // over the tower, even when both are visible in close-up.
                for(int k=0;k<reservedSites;k++) if(reserved[k].Contains(mouse)) return;
                if(GroveBodyAt(false)>=0) return;
                var a=chapter.Region(i);
                Border(a);
                tooltip=RegionTip(a);
                if(Hit(keepBodies[i])) Show(Page.Camp,i);
                return;
            }
        }

        bool LastExpedition => chapter.IsJam && M.LandCount==5;

        string SixthLandWarning(District target)
        {
            string others="";
            for(int i=1;i<=District.Count;i++)
                if(i!=target.Id && !M.Owns(i))
                    others+=(others==""?"":"、")+chapter.Region(i).ShortName;
            return $"胜后停止出征，{others}将联合外军攻庄。";
        }

        string RegionTip(District a) => M.Owns(a.Id) ? a.Name+"  ·  已归属庄园" :
            chapter.JamLocked ? a.ShortName+"  ·  已加入联军，无法出征" :
            chapter.CanAttack(a.Id) ? a.ShortName+"  ·  "+a.Holder+"\n可攻 "+a.Estimate+"  ·  建造点 "+a.Plots+" 处"+
                (LastExpedition?"\n"+SixthLandWarning(a):"") :
                a.ShortName+" · "+a.Holder+" · 未接壤";

        void Border(District a)
        {
            Vector2[] loop=(InGrove?groveBorders:borders)[a.Id];
            Color tint=M.Owns(a.Id)?mint:chapter.CanAttack(a.Id)?coral:gold;
            Vector2 Pos(Vector2 pt) => InGrove ? mapArea.center+pan+zoom*(pt-mapArea.center) :
                mapArea.center+pan+zoom*new Vector2(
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
            return !block && (BannerRect(a).Contains(mouse) || (!M.Owns(a.Id) && (pin-mouse).sqrMagnitude<27*27));
        }

        void FrontierLayer()
        {
            if(InGrove) ArrangeGroveCards();
            for(int i=1;i<=District.Count;i++)
            {
                var a=chapter.Region(i);
                bool ours=M.Owns(i);
                Vector2 pin=Anchor(a.Site);
                if (!mapArea.Contains(pin) || pin.y>=deck.yMax) continue;
                if (raised==i && Now-raisedAt<1.8f)
                {
                    float t=(Now-raisedAt)/1.8f;
                    Jewel(pin.x,pin.y,32+110*t,C(0x92efbc,(int)(255*(1-t))),true);
                }
                if(!ShowBanner(a))
                {
                    if(!block && (pin-mouse).sqrMagnitude<22*22) Border(a);
                    continue;
                }

                Rect r=BannerRect(a);
                bool hover=RegionHover(a);
                bool ready=chapter.CanAttack(i);
                Color accent=ours?mint:ready?coral:gold;
                if(hover) Border(a);
                if(!ShortPlate)
                {
                    // Draw a smaller crest than the active pointer area.
                    float scale=Tier==MapTier.Detail ? .46f : .68f;
                    if(VisibleLabel(r))
                        Seal(a,r.center-Vector2.up*2,ours,hover ? .81f : scale);
                    else if(!ours && !OverMapUI(R(pin.x-6,pin.y-6,12,12)))
                        Jewel(pin.x,pin.y,9,accent);
                }
                else if(r.width>0)
                {
                    if(!NamesVisible && !ours && !OverMapUI(R(pin.x-7,pin.y-7,14,14)))
                    {
                        Line(pin.x,pin.y,r.center.x,r.center.y,deep,2.8f);
                        Line(pin.x,pin.y,r.center.x,r.center.y,accent,1.2f);
                        Jewel(pin.x,pin.y,10,deep);
                        Jewel(pin.x,pin.y,6,accent);
                    }
                    Fill(r,ours?C(0x153a30,231):ready?C(0x391c18,236):C(0x14211f,232));
                    Stroke(r,hover?ivory:accent,hover?2:1);
                    Seal(a,new Vector2(r.x+18,r.center.y-1),ours,.54f);
                    Label(R(r.x+32,r.y,46,r.height),a.ShortName,18,ivory,Center);
                    if(ready)
                    {
                        Fill(R(r.x+80,r.y+6,1,24),C(0xffbb86,140));
                        Label(R(r.x+81,r.y,43,r.height),"可攻",16,accent,Center);
                    }
                }
                if(!hover) continue;
                tooltip=RegionTip(a);
                // The adjacent plot, not the crest, handles construction after conquest.
                if(Hit(r) || (!ours && Hit(R(pin.x-27,pin.y-27,54,54)))) Show(Page.Camp,i);
            }
            if(InGrove) InspectKeep();
        }

        // The command board and the clickable map use the exact same adjacency graph.
        static readonly Vector2[] routes={
            new(800,274),new(430,409),new(800,409),new(1170,409),
            new(300,597),new(500,597),new(700,597),new(900,597),new(1100,597),new(1300,597)
        };
        void Campaign()
        {
            Head(R(169,98,1262,714),"统一完整领土",M.Unified?"主线完成   /   河湾重归一统":
                chapter.JamLocked?"联军集结   /   停止出征":LastExpedition?"第六地   /   胜后停止出征":"主线任务   /   收复庄园外围的九片领土");
            Label(R(761,134,581,49),$"{NobleTitle.Name(chapter.Rank)}    已收复 {chapter.TerritoryGain} / 9    威望 {chapter.Prestige}    可战 {M.Troops} 人",22,gold,Right);
            for(int i=1;i<=District.Count;i++)
            {
                District a=chapter.Region(i);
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
                District a=chapter.Region(i);
                bool own=M.Owns(i), open=chapter.CanAttack(i);
                Vector2 v=routes[i];
                Rect r=R(v.x-87,v.y-56,174,112);
                Color accent=own?mint:open?coral:muted;
                Fill(r,own?C(0x193b31):open?C(0x492921):C(0x23302c));
                Stroke(r,Over(r)?ivory:accent,Over(r)?2.5f:1);
                Seal(a,v+new Vector2(-59,-27),own,.68f);
                Label(R(r.x+53,r.y+8,119,35),a.Name,20,ivory,Left,true);
                Label(R(r.x+5,r.y+43,164,30),own?$"建造点 {a.Plots} 处":a.Holder,17,muted,Center);
                Label(R(r.x+2,r.y+72,170,34),own?"已收复":open?"可攻  "+a.Estimate:chapter.JamLocked?"已加入联军":"未接壤",17,accent,Center);
                if(Hit(r,own?"查看已收复土地":chapter.JamLocked?"联军集结，无法出征":
                    open && LastExpedition?SixthLandWarning(a):open?$"查看敌情  ·  建造点 {a.Plots} 处":"查看占领者及相邻路线"))
                { Show(Page.Camp,i); return; }
            }
            Divide(213,690,1174);
            if(chapter.IsJam)
                Label(R(214,704,924,77),M.Unified?"九区统一，晋升子爵。":chapter.JamLocked?
                    "联军集结，不能主动出征。连胜五波并解决全部来报，余下三地归降。":
                    "收复第一地、第四地时分别开启一场局势。\n收复第六地后立即停止出征，余下三地将联合外军攻庄。",19,LastExpedition?gold:ivory);
            else if(M.Unified)
            {
                Label(R(214,704,672,77),"主线一已完成，解锁大地图。也可从庄园左侧的路牌进入。",20,mint);
                if(Button(R(894,717,236,51),"打开大地图",true)) Show(Page.Atlas);
            }
            else Label(R(214,704,924,77),
                "沿线接壤即可出征，收复后永久开放当地建造点。点击据点查看详情。\n未接壤时只知道占领者。收复全部九片领土后解锁大地图。",19,ivory);
            if(Button(R(1150,717,231,51),"返回庄园",!M.Unified)) Close();
        }

        void DistrictIntel(District area)
        {
            bool own=M.Owns(area.Id), ready=chapter.CanAttack(area.Id), locked=chapter.JamLocked && !own;
            Head(R(432,176,736,540),area.Name,own?"主庄园   /   已收复":ready?"外围军情   /   可出征":
                locked?"外围军情   /   已加入联军":"外围军情   /   未接壤");
            Seal(area,new Vector2(506,343),own,1.35f);
            bool arrivals=ready && (chapter.RewardFreemen(area)>0 || chapter.RewardSerfs(area.Id)>0);
            Label(R(568,arrivals?284:296,555,48),own?manorName:area.Holder,29,ivory,Left,true);
            string claim=own?$"建造点 {area.Plots} 处   ·   {area.Terrain}":ready?
                $"敌军{area.Estimate}    /    我军 {M.Troops} 人":locked?"联军集结，无法主动出征。":"与已控制的土地接壤后，才能探明守军。";
            Label(R(568,arrivals?323:344,558,46),claim,20,own?mint:ready?coral:muted);
            if(arrivals) ArrivalPreview(R(568,365,558,34),area,false);
            Divide(470,405,658);
            string road=area.Borders(0)?"主庄园":"";
            for(int j=1;j<=District.Count;j++) if(area.Borders(j))
                road+=(road==""?"":"、")+chapter.Region(j).Name;
            Label(R(470,414,661,ready?42:70),(ready||own||locked?"相邻：":"需先收复其中一处：")+road,19,gold);
            if(ready)
            {
                Label(R(470,478,658,44),chapter.Spoils(area),chapter.IsJam?18:20,ivory);
                Label(R(470,524,658,40),$"建造点 {area.Plots} 处"+(LastExpedition?"   ·   "+SixthLandWarning(area):""),
                    LastExpedition?18:19,LastExpedition?gold:muted);
            }
            else Label(R(470,490,658,70),own?"选择地块查看建设情况，建造费用以金币支付。":
                locked?"连胜五波并解决全部来报，余下三地归降。":"可在行军图中查看其他路线。",21,ivory);
            Divide(470,582,658);
            if (Button(R(470,612,190,57),"行军图")) Show(Page.Frontier);
            if (own && area.Extra>=0)
            {
                if(Button(R(680,612,208,57),"地块乙")) OpenSite(area.Extra);
            }
            else if(Button(R(680,612,208,57),"定位据点")) { Show(Page.None); FocusSite(area.Site); }
            if(Button(R(908,612,220,57),own?(area.Plots>1?"地块甲":"查看地块"):ready?"出征布阵":locked?"停止出征":"尚未接壤",true,ready||own))
            {
                if(own) OpenSite(area.Site);
                else Deploy();
            }
        }

        void ArrivalPreview(Rect r,District area,bool showReward=true)
        {
            int tenants=chapter.RewardFreemen(area), serfs=chapter.RewardSerfs(area.Id);
            int need=TrialBalance.Space[1]*tenants+TrialBalance.Space[0]*serfs;
            int free=M.HousingCap-M.HousingUsed;
            if(chapter.IsJam && showReward)
            {
                Label(R(r.x,r.y,r.width,30),chapter.Spoils(area),17,mint);
                r=R(r.x,r.y+30,r.width,r.height-30);
                showReward=false;
            }
            if(need==0) return;
            if(showReward) Label(r,$"收复可得  {area.Grain} 粮、{area.Freemen} 名自由民",18,mint);
            string housing=free>=need ? $"住房需 {need}，余 {free}" : $"住房缺 {need-free}，先住帐篷";
            if(free<need && tenants>0 && serfs>0)
            {
                // 首攻西林：先安置自由民。仅余一格时农奴可入住，自由民等房。
                string waiting=free>=TrialBalance.Space[1]?"农奴等房":free>=TrialBalance.Space[0]?"自由民等房":"两人等房";
                housing=$"住房需 {need}，余 {free}  ·  {waiting}";
            }
            Label(r,housing,18,free>=need?ivory:gold,showReward?Right:Left);
        }

        bool NewJamDispatch => chapter.IsJam && (M.LandCount==1 || M.LandCount==4 || M.LandCount==6);

        void ReturnFromVictory(bool build)
        {
            // Only leaving the ninth victory report triggers the interlude, never viewing a saved map.
            if (M.Unified)
            {
                BeginStory(build ? StoryExit.Plot : StoryExit.Routes);
                return;
            }
            AfterPromotion(() => ShowVictoryDestination(build));
        }

        void ShowVictoryDestination(bool build)
        {
            raised=chapter.Target.Id;
            raisedAt=Now;
            ResetMap();
            if(build) OpenSite(chapter.Target.Site);
            else Show(NewJamDispatch?Page.World:M.Unified?Page.Frontier:Page.None);
            Note(chapter.News);
        }
    }
}
