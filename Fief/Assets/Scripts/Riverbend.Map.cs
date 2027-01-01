using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // Positions in Valley.png (1672 x 941). Terrain, pins and site windows all
        // follow this one transform, including the camp after it becomes a plot.
        static readonly Vector2[] points={
            new(777,386),new(857,390),new(886,464),new(890,494),new(950,521),
            new(809,485),new(837,502),new(738,469),new(807,555),new(707,541),new(1295,490),
            new(466,498),new(818,695),new(466,175),new(243,411),new(332,763),
            new(1450,786),new(1525,436),new(1467,186),new(390,225),new(473,764),
            new(1276,746),new(1325,217)
        };
        // Fixed screen offsets fan the labels out from the close-packed village.
        static readonly Vector2[] labelOffsets={
            new(0,-55),new(27,-46),new(55,-60),new(106,-11),new(74,48),
            new(-25,-54),new(47,42),new(-43,-25),new(-8,43),new(-34,-30),new(0,-51),
            new(0,-53),new(0,-57),new(27,54),new(0,52),new(5,-55),
            new(0,-58),new(-25,53),new(-12,59),new(21,52),new(3,-50),
            new(-5,-58),new(-25,57)
        };
        const float LabelZoom=2;
        float MaxZoom => InGrove ? 8f : 3.5f;
        static readonly Rect mapArea=new Rect(0,79,W,H-79);
        // Display density is independent of inspection and staffing. A close-up
        // still has full-size hit targets, but no invisible name buttons.
        enum MapTier { Crests, Routes, Jobs, Detail }
        MapTier Tier => zoom<1.5f ? MapTier.Crests : zoom<LabelZoom ? MapTier.Routes :
            zoom<4 ? MapTier.Jobs : MapTier.Detail;
        bool ManageZoom => zoom>=LabelZoom;
        bool NamesVisible => Tier==MapTier.Jobs;
        float PinRadius(int id) => id==Manor.EastBank ? 25 : ManageZoom ? 22 : 14;
        Vector2 MapOffset(int id)
        {
            if(InGrove) return grove.SurveyOffset(id,mapArea);
            Vector2 p=SitePoint(id);
            return new Vector2((p.x/1672f-.5f)*mapArea.width,(p.y/941f-.5f)*mapArea.height);
        }
        Vector2 Anchor(int id) => mapArea.center+pan+MapOffset(id)*zoom;
        Vector2 NamePosition(int id)
        {
            Vector2 shift=labelOffsets[id];
            if(InGrove) shift=id switch{
                // Keep the taller market badge beside the stall, clear of the field at 2×.
                0=>new(0,-66),1=>new(58,-47),2=>new(50,-48),3=>new(83,1),
                4=>new(14,54),5=>new(-15,-42),6=>new(-12,46),
                7=>new(-44,54),8=>new(42,-43),9=>new(-20,-46),
                13 or 14 or 15 or 16 or 17=>new(0,55),18=>new(-24,56),19=>new(-10,57),22=>new(-12,58),
                _=>new(0,-56)};
            else if(scenery!=null)
            {
                if(id==0) shift=new Vector2(-60-80*Mathf.Max(0,zoom-2),-76);
                if(id==1) shift=new Vector2(88,-52);
                if(id==19) shift=new Vector2(36,-55);
            }
            return Anchor(id)+shift;
        }

        void MoveMap(Vector2 position)
        {
            Vector2 limit=mapArea.size*((zoom-1)*.5f);
            pan=Vector2.Min(limit,Vector2.Max(-limit,position));
            AlignMap();
        }

        void ZoomAt(Vector2 pivot,float scale)
        {
            float old=zoom;
            zoom=Mathf.Clamp(scale,1,MaxZoom);
            Vector2 d=pivot-mapArea.center;
            MoveMap(d-(d-pan)*(zoom/old));
            dragging=false;
        }

        void FocusSite(int id)
        {
            zoom=Mathf.Max(LabelZoom,zoom);
            MoveMap(-MapOffset(id)*zoom);
        }

        bool naming; string manorName = "河湾庄园";
        void Cover()
        {
            float pad=40;
            GUI.BeginGroup(R(0,0,W,H));
            Pic(R(-pad,-pad*.5625f,W+pad*2,H+pad*1.125f),valley,Color.white);
            GUI.EndGroup();
            Pic(R(0,0,1040,H),fade,C(0x081817,241));
            Pic(R(0,0,645,H),fade,C(0x0a211e,145));
            Pic(R(0,565,W,335),shade,C(0x05100f,226));
            Stroke(R(24,24,W-48,H-48),C(0xe7c386,100));
            if (naming) { NameManor(); return; }
            Crest(137,173,1.2f);
            Label(R(193,145,530,50),"河  湾  庄  园       /       九 区 合 围",20,gold,Left,false,true);
            Label(R(92,205,645,151),"封地之上",118,ivory,Left,true,true);
            Divide(110,375,415);
            Label(R(111,402,610,99),"初春，四位领民在等你的安排。\n从一季春耕开始，让河湾九区重归一统。",25,ivory,Left,false,true);
            if(Button(R(111,553,297,67),"接 掌 庄 园",true,true,"",25,-2)) naming = true;
            if(Button(R(430,553,208,67),"读取存档",false,true,"查看自动档和手动档",23)) OpenFiles(false);
            if(Button(R(111,638,174,49),"玩法说明")) Show(Page.Help);
            if(Button(R(298,638,110,49),"退出")) Quit();
            if(Button(R(430,638,208,49),"旧版晋爵演练",false,true,"试选四次封赏，不写入存档",21))
                BeginTitlePractice();
            AudioButtons(111,709,297);
            if(Button(R(430,709,208,49),"旧版局势演练",false,true,"选择一场战事或灾害，从确报月开始，不写入存档",21))
                Show(Page.WorldMenu);
            Label(R(110,797,720,48),$"九区合围     /     Game Jam v{Application.version}",17,C(0xded9ba));
            Label(R(1020,797,500,48),"河湾封地     ·     西岸",18,ivory,Right,true,true);
        }
        Chapter preWorldPractice;
        string prePracticeName;
        bool worldPractice => preWorldPractice!=null;
        readonly (WorldKind kind,string title,string hint)[] drills = {
            (WorldKind.Riders,"渡口夜骑","派农奴修拒马，守住河湾驿站"),
            (WorldKind.Flood,"洪峰分流","先救粮仓，还是调船去商栈？"),
            (WorldKind.Pass,"山道会师","趁前锋落单截击，或送粮封路"),
            (WorldKind.Trade,"驿路塌方","商税骤减，军饷还能发多久？"),
            (WorldKind.Siege,"诸侯围城","城外来了几支不同旗号的军队"),
            (WorldKind.Famine,"北境大饥荒","粮仓里的存粮够不够救急？")
        };
        void WorldMenu()
        {
            Panel(R(296,88,1008,724));
            Crest(365,156,1.02f);
            Label(R(411,110,555,76),"旧版局势演练",42,ivory,Left,true);
            Label(R(413,177,743,34),"从确报月开始。可调岗、研究或出征，演练不写入存档。",20,muted);
            if(X(1230,126)) { Close(); return; }
            Divide(345,229,910);
            for(int i=0;i<6;i++)
            {
                var item=drills[i];
                float x=i%2==0?345:808, y=248+147*(i/2);
                var area=R(x,y,447,130);
                Color accent=i%2==0?gold:mint;
                Fill(area,Over(area)?C(0x39584d):C(0x203630));
                Fill(R(x,y,4,130),accent);
                if(Over(area)) Stroke(area,accent);
                Label(R(x+25,y+9,382,33),i%2==0?"战事":"灾害",17,accent);
                Label(R(x+23,y+39,366,45),item.title,29,ivory,Left,true);
                Label(R(x+25,y+84,395,35),item.hint,19,muted);
                Label(R(x+389,y+27,42,63),"›",37,accent,Center);
                if(Hit(area)) { OpenWorldPractice(item.kind); return; }
            }
            Divide(345,700,910);
            Label(R(345,713,656,62),"按 G 重读来报。回庄后按 Esc，可结束演练换一场。",19,gold);
            if(Button(R(1027,717,228,54),"返回主菜单")) Close();
        }
        void OpenWorldPractice(WorldKind kind)
        {
            var demo=Chapter.WorldPractice(kind);
            preWorldPractice=chapter;
            prePracticeName=manorName;
            chapter=demo;
            manorName="河湾庄园 · 演练";
            cover=naming=returningToMenu=false;
            lesson=SpringStep.Off;
            noteTime=seasonTime=savedAt=-10;
            changedSite=-1;
            raised=0;
            ResetMap();
            Show(Page.World);
        }
        void LeaveWorldPractice()
        {
            if(!worldPractice) return;
            chapter=preWorldPractice;
            preWorldPractice=null;
            manorName=prePracticeName;
            afterPromotion=null;
            cover=true;
            ResetMap();
            Show(Page.WorldMenu);
        }

        void NameManor()
        {
            Fill(R(395,210,810,440), C(0x0b1d1c,245));
            Stroke(R(395,210,810,440), gold);
            Label(R(460,255,680,60), "为庄园命名", 38, ivory, Center, true, true);
            Label(R(500,330,600,35), "输入庄园名称（最多8个字符）", 22, gold, Left);
            var style = new GUIStyle(GUI.skin.textField);
            style.font = body; style.fontSize = 30; style.alignment = TextAnchor.MiddleLeft;
            style.padding = new RectOffset(16,16,0,0);
            manorName = GUI.TextField(R(500,375,600,60), manorName, 8, style);
            if (Button(R(500,490,280,65), "接掌庄园", true, true, "", 25, -2))
            {
                manorName = string.IsNullOrWhiteSpace(manorName) ? "河湾庄园" : manorName.Trim();
                naming = false;
                GUI.FocusControl(null);
                StartGame(withStory: true);
            }
            if (Button(R(820,490,280,65), "返回", false, true, "", 25, -2)) naming = false;

        }
        // The atlas sign occupies plot 19's 1× drop label. While staffing,
        // hide the sign and release the same hit area until the drag ends.
        bool ShowAtlasSign => M.Unified && !chapter.IsJam && !Placing;
        bool OverMapUI(Rect bounds) =>
            bounds.Overlaps(deck) || bounds.Overlaps(FooterArea()) ||
            (page==Page.Ford && bounds.Overlaps(FordPanelRect)) ||
            (page==Page.None && (bounds.Overlaps(R(28,112,303,91)) || bounds.Overlaps(GoalRect) ||
                (ShowAtlasSign && bounds.Overlaps(AtlasSign)) ||
                (chapter.Threat && bounds.Overlaps(R(1270,220,299,52)))));

        // 只有玩家操作地图才推进引导。打开建筑、镜头自动定位不算平移。
        Vector2 panAtPress;
        bool MapGesture(EventType type,int button,float wheel)
        {
            if(type==EventType.MouseUp) dragging=false;
            if(block) return false;
            if(type==EventType.MouseDrag && dragging)
            {
                MoveMap(mouse-dragAnchor);
                if(lesson==SpringStep.Pan && (pan-panAtPress).sqrMagnitude>=12*12)
                    lesson=SpringStep.Assign;
                return true;
            }
            if(pointerUsed || !mapArea.Contains(mouse) || OverMapUI(R(mouse.x,mouse.y,1,1))) return false;
            if(type==EventType.ScrollWheel)
            {
                ZoomAt(mouse,zoom-wheel*.085f);
                if(lesson==SpringStep.Zoom && zoom>1) lesson=SpringStep.Pan;
                if(lesson==SpringStep.Pan && zoom==1) lesson=SpringStep.Zoom;
                return true;
            }
            if(type==EventType.MouseDown && button==0)
            {
                dragging=true;
                panAtPress=pan;
                dragAnchor=mouse-pan;
            }
            return false;
        }

        void World()
        {
            if(!InGrove) LoadScenery();
            var e=Event.current;
            if(e.rawType==EventType.MouseUp) dragging=false;
            bool usable=!block && mapArea.Contains(mouse) && !OverMapUI(R(mouse.x,mouse.y,1,1));
            // Sample only the visible region; the full map fits below the header at 1x.
            float span=1/zoom, edge=(1-span)*.5f;
            if(!InGrove && e.type==EventType.Repaint)
            {
                var uv=R(edge-pan.x*span/mapArea.width,edge+pan.y*span/mapArea.height,span,span);
                if(relief==null || !relief.Draw(mapArea,uv))
                    GUI.DrawTextureWithTexCoords(mapArea,scenery?.Ground ?? valley,uv);
                if(scenery!=null) PaintScenery();
            }
            if(Season=="冬") Fill(mapArea,C(0x92acbe,55));
            Pic(R(0,695,W,205),shade,C(0x091412,179));
            if(Now-seasonTime<1.25f)
                Fill(mapArea,C(0x192c27,(int)(130*(1-(Now-seasonTime)/1.25f))));

            if(page==Page.Site && (!ManageZoom || !mapArea.Contains(Anchor(selected)))) Show(Page.None);
            if(!Placing)
            {
                if (M.FordOpen) DrawFord(false);
                else if (chapter.FordFortified || chapter.LeveeRepaired) DrawFinishedFord();
                FrontierLayer();
                bool click=reviewClick || (e.type==EventType.MouseDown && e.button==0);
                int labelId=usable ? LabelAtPointer() : -1;
                int bodyId=InGrove && usable && labelId<0 && !pointerUsed && (click || (Tier==MapTier.Detail && e.type==EventType.Repaint))
                    ? GroveBodyAt(false) : -1;
                for(int i=0;i<points.Length;i++) if(M.OpenLand(i)) Marker(i,bodyId==i,labelId);
                if(click && bodyId>=0 && Hit(mapArea)) InspectFromMap(bodyId);
            }
            if(page==Page.None) { Task(); GoalCard(); if(ShowAtlasSign) AtlasSignpost(); }
            if(MapGesture(e.type,e.button,e.delta.y)) e.Use();
        }

        // Logical silhouettes in metres around the same survey points as
        // the pins. Only unclaimed clicks reach here: the actual HUD,
        // territory cards, job labels and small direct hit targets win.
        int GroveBodyAt(bool drop)
        {
            if(!mapArea.Contains(mouse) || OverMapUI(R(mouse.x,mouse.y,1,1))) return -1;
            int found=-1;
            float best=1;
            for(int i=0;i<points.Length;i++){
                if(!M.OpenLand(i)) continue;
                var pin=Anchor(i);
                if(!mapArea.Contains(pin)) continue;
                var d=mouse-pin;
                float pinRange=PinRadius(i);
                if(!drop && Mathf.Abs(d.x)<=pinRange && Mathf.Abs(d.y)<=pinRange) return -1;
                if(drop && !WorkSite(i)) continue;
                // Field rows lie on a rotated plot; undo the foreshortening
                // before testing the two axes instead of taking its large AABB.
                d*=grove.MetresPerPoint(mapArea,zoom);
                // Include taller upper stories and satellite workshops; keep
                // ground-level pins and visible labels ahead of the new meshes.
                if(grove.ModelHit(i,d)) return i;
                float score;
                if(i==4){
                    float z=grove.GroundDepth(d.y);
                    score=Mathf.Max(Mathf.Abs(.970f*d.x+.243f*z)/13.9f,Mathf.Abs(.970f*z-.243f*d.x)/11.3f);
                }else{
                    Vector2 radius=i switch{
                        0=>new(13.2f,8.4f),1=>new(3.46f,3.75f),2=>new(6.2f,3.27f),3=>new(4.95f,3.42f),
                        5 or 6=>new(3.95f,3.28f),_=>new(5.75f,3.54f)};
                    if(i==0) d.x-=2.6f;
                    if(i>=7 && M.Level(i)>0 && M.JobOf(i)<0) d.y+=1.78f;
                    score=Mathf.Max(Mathf.Abs(d.x)/radius.x,Mathf.Abs(d.y)/radius.y);
                }
                if(score<best){found=i;best=score;}
            }
            return found;
        }

        // The visible card takes priority over any neighbouring model or
        // padded hit area. StaffPointer uses the same test for drags/recalls.
        int LabelAtPointer()
        {
            if(Tier==MapTier.Detail) return -1;
            for(int id=0;id<points.Length;id++)
            {
                if(!M.OpenLand(id) || !mapArea.Contains(Anchor(id))) continue;
                Rect rect=MarkerRect(id,SiteTitle(id));
                if(rect.Contains(mouse) && VisibleLabel(rect)) return id;
            }
            return -1;
        }

        void Marker(int id,bool bodyHover,int labelId)
        {
            Vector2 pin=Anchor(id);
            if(!mapArea.Contains(pin)) return;
            bool blank=M.Level(id)==0;
            string name=SiteTitle(id);
            int job=M.JobOf(id);
            bool production=!blank && job>=0;
            Rect rect=MarkerRect(id,name);
            float radius=PinRadius(id);
            Rect target=R(pin.x-radius,pin.y-radius,radius*2,radius*2);
            bool pinActive=labelId<0 && mapArea.Contains(mouse) && Over(target) && !OverMapUI(R(mouse.x,mouse.y,1,1));
            bool hovered=bodyHover || pinActive || labelId==id;
            bool active=hovered || (page==Page.Site && selected==id);
            if(Tier!=MapTier.Detail && VisibleLabel(rect))
            {
                Fill(R(rect.x+1,rect.y+3,rect.width,rect.height),C(0x02100e,78));
                Fill(rect,active?C(0x314b3e):blank?C(0x4a341e,244):C(0x102420,238));
                Stroke(rect,active?ivory:blank?gold:NamesVisible?brass:rule,active?2:1.4f);
                if(production)
                {
                    if(NamesVisible)
                    {
                        Label(R(rect.x,rect.y+1,rect.width,27),name,18,ivory,Center);
                        ProductionBadge(id,R(rect.x,rect.y+26,rect.width,27));
                        int cap=M.Capacity(id), extra=M.AideLevel(id), main=M.MainWorkers(id), aides=M.Aides(id);
                        float w=(rect.width-8)/(cap+extra);
                        for(int j=0;j<cap+extra;j++)
                        {
                            Color status=j<cap ? (j<main?mint:C(0x526455)) : (j-cap<aides?gold:C(0x7a5c31));
                            Fill(R(rect.x+5+w*j,rect.yMax-4,w-3,3),status);
                        }
                    }
                    else ProductionBadge(id,rect);
                }
                else
                {
                    Color tint=blank?gold:ivory;
                    Icon(blank?8:id==0?6:5,NamesVisible?rect.x+22:rect.center.x,rect.center.y,NamesVisible?.74f:.63f,tint);
                    if(NamesVisible) Label(R(rect.x+37,rect.y,rect.width-41,rect.height),name,18,tint,Center);
                }
                if(changedSite==id && Now-changedAt<1.3f)
                {
                    float t=(Now-changedAt)/1.3f;
                    Stroke(In(rect,-3-10*t),C(0xffda8f,(int)(235*(1-t))),2);
                    Label(R(rect.center.x-99,rect.y-48-t*22,198,40),M.Level(id)>1?"已升级":"已建成",22,ivory,Center,false,true);
                }
            }
            if(!hovered) return;
            tooltip=production ? ProductionTip(id) : name+"  ·  "+
                (blank ? id>=Manor.EastBank?"可建住宅、农田或商田":M.FarmBonus(id)>0?$"农田每岗多产 {M.FarmBonus(id)} 粮":"建造住宅或农田" :
                    id==0 ? (M.Level(0)<Manor.MaxLevel?"账本 B  ·  升级招来 1 名贵族":"已满级 / 月度账本   B") : $"住房 {M.Capacity(id)}");
            if((labelId==id && Hit(rect)) || (pinActive && Hit(target))) InspectFromMap(id);
        }

        void InspectFromMap(int id)
        {
            if(id==Manor.Ford) OpenFord();
            else if(id==0) Show(Page.Ledger);
            else if(!ManageZoom) OpenSite(id);
            else Show(Page.Site,id);
        }

        string ProductionTip(int id)
        {
            int actual=SiteOutput(id), room=SiteOutput(id,true)-actual;
            string jobs=$"{SiteTitle(id)}  ·  主岗 {M.MainWorkers(id)}/{M.Capacity(id)}";
            if(Manor.HasAideWing(id)) jobs+=M.AideLevel(id)==0?"  ·  可建助手所":$"  ·  助手 {M.Aides(id)}/{M.AideLevel(id)}";
            if(M.IsCashCrop(id))
                return jobs+$"\n月产 {actual} 粮、{M.SiteWorkers(id)*TrialBalance.CropGold} 金"+
                    (room>0?$"  ·  补满再增 {room} 粮、{(M.Capacity(id)-M.SiteWorkers(id))*TrialBalance.CropGold} 金":"");
            return jobs+$"\n月产 {actual} {OutputUnit(id)}"+(room>0?$"  ·  补满空岗再增 {room}":"");
        }

        // Empty jobs are the extra output from filling the *existing* slots,
        // not the next building level or the manor's net monthly balance.
        void ProductionBadge(int id,Rect rect)
        {
            int actual=SiteOutput(id), room=SiteOutput(id,true)-actual;
            bool large=rect.height>=40;
            if(M.IsCashCrop(id))
            {
                bool active=actual>0;
                int hands=active ? M.SiteWorkers(id) : M.Capacity(id);
                Label(rect,$"{(active?actual:room)}粮  {hands*TrialBalance.CropGold}金",large?20:16,active?mint:muted,Center);
                if(large && Over(rect)) tooltip=ProductionTip(id);
                return;
            }
            bool pair=actual>0 && room>0;
            float pitch=large?76:46;
            void Count(int amount,bool live,float x)
            {
                float pad=large?18:11;
                Icon(M.JobOf(id),x-pad,rect.center.y,large?.88f:.58f,live?gold:C(0xa1adaa));
                Label(R(x,rect.y,pitch*.5f,rect.height),amount.ToString(),large?23:16,live?mint:C(0xbcc5c2));
            }
            if(actual>0) Count(actual,true,rect.center.x-(pair?pitch*.5f:0));
            if(room>0) Count(room,false,rect.center.x+(pair?pitch*.5f:0));
            if(large && Over(rect)) tooltip=ProductionTip(id);
        }

        Rect MarkerRect(int id,string name)
        {
            bool production=M.Level(id)>0 && M.JobOf(id)>=0;
            if(!ManageZoom)
            {
                // The barracks and market are only 25 HUD points apart at 1×.
                // Separate the badges, tapering the offsets back to zero by 1.5×.
                Vector2 at=Anchor(id);
                if(InGrove)
                {
                    Vector2 shift=id switch {
                        1=>new(0,-5), 2=>new(-4,-5), 3=>new(-4,5), 4=>new(8,8),
                        5=>new(0,-3), 6=>new(0,2), 7=>new(-6,2),
                        8 when production=>new(21,0), 19=>new(-8,0), _=>default };
                    at+=shift*Mathf.Clamp01(3-2*zoom);
                }
                int actual=production?SiteOutput(id):0;
                float size=!production?28:M.IsCashCrop(id) || actual>0 && actual<SiteOutput(id,true)?96:50;
                return R(at.x-size*.5f,at.y-14,size,28);
            }
            Vector2 p=NamePosition(id);
            float width=production?Mathf.Max(106,20+18*name.Length):56+19*name.Length;
            float height=production?58:40;
            return R(p.x-width*.5f,p.y-height*.5f,width,height);
        }
        string SiteTitle(int id)
        {
            if (M.Level(id)>0) return M.SiteName(id)+(id==0 || M.Level(id)>1?" "+Manor.Grade(M.Level(id)):"");
            if (id<Manor.EastBank) return id==9?"肥沃地":"空地";
            District area=District.OfSite(id);
            return area.ShortName+"空地"+(area.Plots==1?"":id==area.Site?"甲":"乙");
        }

        void Task()
        {
            if(lesson is SpringStep.Zoom or SpringStep.Pan or SpringStep.Assign)
            {
                if(CanTeachFarm) { SpringTask(); return; }
                lesson=chapter.IsJam && M.SiteWorkers(4)>0 ? SpringStep.Study : SpringStep.Off;
            }
            if(lesson is SpringStep.Study or SpringStep.Aides)
            {
                if(chapter.WorldStage==0 && chapter.EventId==0 && chapter.Crisis==0)
                { StudyTask(); return; }
                lesson=SpringStep.Off;
            }
            string top,sub; Page action;
            if(chapter.WorldStage>0 && (!chapter.FreePlay || chapter.EventId==0))
            {
                top=chapter.JamInterceptWindow?"山口急报":WorldHeading;
                sub=chapter.JamInterceptWindow?"仅本月可截击前锋  ·  G":chapter.EventId==2?"商队也已到达  ·  查看来信":WorldSubtitle;
                action=Page.World;
            }
            else if(chapter.EventId>0) { top="商队驻足"; sub="有一封来信待答复"; action=Page.Decision; }
            else if(CanTeachFarm && M.Workers(0)==0) {top="春耕正当时";sub="拖底部"+ranks[FarmRank]+"卡到普通田";action=Page.Guide;}
            else if(chapter.Crisis>0)
            {
                top=chapter.Crisis==1?"河堤决口":"严冬赈济";
                sub=$"余 {chapter.Left} 月  ·  "+(chapter.Crisis==1?$"月底 {chapter.Labor+M.FordWorkers}/{Chapter.WorkNeeded} 人月":"赈粮或外购"); action=Page.Danger;
            }
            else if(CurrentPrelude!=null)
            {
                top=CurrentPrelude.Title;
                sub=CurrentPrelude.Summary;
                action=Page.Prelude;
            }
            else if(M.Tents>0 && M.Level(7)==0 && M.Gold>=M.Cost(7,false)) {top=$"{M.Tents} 人在帐篷等房";sub="点击空地，为领民建造住宅";action=Page.Site;}
            else if(M.Workers(0)==M.Slots(0) && M.Level(9)==0 && M.Gold>=M.Cost(9,true))
            {top="河岸有片沃土";sub="开田后，把领民拖到新田上";action=Page.Site;}
            else if(M.Idle>0 && M.Available(0)>0) {top="农田还有空岗"; sub="拖农奴或自由民到空岗";action=Page.Help;}
            else if(M.FoodShort || M.GoldShort) {top="偿还欠账";sub="连续两个月末不欠账方可恢复";action=Page.Ledger;}
            else if(chapter.Threat && !chapter.JamLocked) {top="东岸贼寇";sub=$"敌军{chapter.Estimate}，查看或出征";action=Page.Camp;}
            else if(M.AvailableResearch>0) {top=$"{M.AvailableResearch} 项科技可研究";sub="去天文台，查看经济与军事";action=Page.Study;}
            else if(M.Workers(2)==0 && M.NeedsResearch) {top="天文台缺少贵族";sub="拖贵族到天文台，积累科技点";action=Page.Study;}
            else {top=chapter.Turn<10?"为过冬储粮":"自由经营";sub="点击主堡，核对本月收支";action=Page.Ledger;}
            Rect r=R(28,112,303,91);
            Fill(r,C(0x0e211f,Over(r)?248:222)); Stroke(r,rule);
            Fill(R(28,112,4,91),gold);
            Label(R(48,120,262,37),top,23,gold);
            Label(R(48,157,269,34),sub,17,ivory);
            if (Hit(r,action==Page.World?"查看来报   G":action==Page.Prelude?"查看前奏":"查看事务"))
            {
                if(action==Page.Site) OpenSite(M.Tents>0 && M.Level(7)==0 ? 7:9);
                else
                {
                    if(action==Page.World && chapter.JamInterceptWindow) chapter.SelectJamStage(2);
                    Show(action);
                }
            }
        }
        void Header()
        {
            Fill(R(0,0,W,77),C(0x0b1d1c)); Fill(R(0,73,W,1),rule); Fill(R(0,77,W,2),gold);
            var titleLink=R(14,2,306,71);
            if(Over(titleLink)) Fill(titleLink,C(0x32473d));
            Crest(52,34,.94f);
            Label(R(96,3,222,37),manorName,Mathf.Min(26,210/Mathf.Max(1,manorName.Length)),ivory,Left,true);
            string titleHint=chapter.RetainerAvailable ? "旧臣待接纳" : $"威望 {chapter.Prestige}";
            Label(R(96,39,220,29),$"{NobleTitle.Name(chapter.Rank)}  ·  {titleHint}   J ›",18,gold);
            if(Hit(titleLink,"爵位簿   J   ·   查看晋升条件与封赏")) Show(Page.Titles);
            Stat(325,0,"粮食",M.Food,Signed(FoodNet),FoodNet,Page.Ledger,"库存与本月净收入   B");
            Stat(505,1,"金币",M.Gold,Signed(GoldNet),GoldNet,Page.Ledger,"已支付的费用不会重复扣除");
            int discoveries=chapter.AvailableEvents;
            Stat(685,2,discoveries>0?$"科技  ·  可领 {discoveries}":"科技",M.Science,Signed(M.ScienceDelta),M.ScienceDelta,Page.Study,$"科技树   T   ·   {M.AvailableResearch} 项可研究"+(discoveries>0?$"  ·  事件图鉴可领取 {discoveries} 项":""));
            Stat(865,4,"人口",M.Population,M.Idle>0?M.Idle+" 闲":"",0,Page.People,"领民名册与住房安置   P");
            Stat(1045,5,"住房",M.HousingUsed,"/ "+M.HousingCap,M.Tents>0?-1:0,Page.People,(M.Tents>0?$"等房 {M.Tents} 人 · ":"")+$"全庄需 {M.HousingNeeded} 空间",1);
            TroopStat(1225);
            if(Button(R(1425,16,67,44),"？",false,true,"玩法说明",23)) Show(Page.Help);
            Rect menu=R(1506,16,67,44);Fill(menu,Over(menu)?C(0x385348):C(0x1e3531));Stroke(menu,brass);
            for(int i=0;i<3;i++)Fill(R(1527,30+i*7,25,2),gold);
            if(Hit(menu,"庄园菜单   Esc"))Show(Page.Pause);
        }
        void TroopStat(int x)
        {
            Rect r=R(x,3,180,69);
            if(Over(r)) Fill(r,C(0x32473d));
            Fill(R(x,16,1.3f,42),rule);
            Icon(3,x+30,36,.96f,gold);
            Label(R(x+55,6,123,26),"兵力",16,muted);
            // 兵营训练是建筑产量，不是月末补兵预测，也不含归队伤兵。
            if(Event.current.type==EventType.Repaint)
            {
                string ready=M.Troops.ToString();
                string hurt=M.Wounded>0?$"（{M.Wounded}）":"";
                string training=$"+{M.Training}";
                const float gap=7;
                text.fontSize=26;
                float width=text.CalcSize(new GUIContent(ready+hurt+training)).x;
                int size=Mathf.Min(26,Mathf.FloorToInt(26*(120-gap)/width));
                text.fontSize=size;
                float left=x+53;
                void Part(string value,Color tint)
                {
                    float w=text.CalcSize(new GUIContent(value)).x;
                    Label(R(left,28,w+3,39),value,size,tint);
                    left+=w;
                }
                Part(ready,ivory);
                if(M.Wounded>0) Part(hurt,C(0xff7474));
                left+=gap;
                Part(training,mint);
            }
            string status=$"可战 {M.Troops} 人"+(M.Wounded>0?$"  ·  伤兵 {M.Wounded} 人":"");
            if(Hit(r,status+$"  ·  兵营训练 +{M.Training}\n"+ReinforcementForecast)) OpenSite(2);
        }
        void Stat(int x,int i,string name,int v,string extra,int delta,Page target,string tip,int index=0)
        {
            Rect r=R(x,3,180,69);
            if(Over(r)) Fill(r,C(0x32473d));
            Fill(R(x,16,1.3f,42),rule);
            Icon(i,x+30,36,.96f,gold);
            Label(R(x+55,6,123,26),name,16,muted);
            Label(R(x+53,28,78,39),v.ToString(),26,v<0?coral:ivory);
            Label(R(x+116,28,59,39),extra,18,delta<0?coral:delta>0?mint:muted,Right);
            if(Hit(r,tip))Show(target,index);
        }
        Rect FooterArea() => R(1296,774,304,126);
        void Footer()
        {
            if(chapter.Threat && page==Page.None &&
                Button(R(1270,220,299,52),$"东岸失粮  −{chapter.RaidLoss}   ·   查看敌情  ›",false,true,"查看东岸贼寇营地",19))
                Show(Page.Camp);
            if(page==Page.None && (saveWarning!="" || Now-savedAt<4))
            {
                Rect message=R(1260,731,308,40);
                Fill(message,C(0x0b1d1c,231));
                Label(message,saveWarning!=""?saveWarning:"进度已自动保存",17,saveWarning!=""?coral:mint,Center);
            }
            Rect r=R(1319,782,250,99);
            Fill(r,C(0x0d1d1b,236)); Stroke(r,brass,1.6f);
            Label(R(1321,785,245,35),Date,18,ivory,Center);
            if(Button(R(1326,822,236,52),"结束本月   ›",true,true,"按下 Enter 也可结束本月",22))RequestClose();
        }
        void Toast()
        {
            float elapsed=Now-noteTime;
            string s=elapsed<6 && notice!="" ? notice : "";
            if(s.Length==0) return;
            float y=Modal?803:page==Page.Site?110:700;
            float width=Mathf.Clamp(20*s.Length+36,310,740);
            float x=(W-width)/2;
            if (page==Page.Site && Manor.HasAideWing(selected))
            {
                Rect panel=SiteRect();
                // 不盖住主岗、助手所或底部的派工卡。
                width=Mathf.Min(width,570);
                x=panel.center.x<W/2 ? Mathf.Min(W-width-20,panel.xMax+28) : Mathf.Max(20,panel.x-width-28);
                y=x+width>1250 || x<338 ? 196 : 126;
            }
            Rect msg=R(x,y,width,66);
            Fill(msg,C(0x071612,218));
            Fill(R(x,y,3,66),gold);
            Label(R(x+15,y+1,width-29,64),s,18,ivory,Left,false,true);
        }
    }
}
