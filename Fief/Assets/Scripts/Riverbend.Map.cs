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
        string ZoomHint => Tier switch {
            MapTier.Crests => "悬停纹章看军情  ·  1.5 倍看地名",
            MapTier.Routes => "可攻表示已接壤  ·  2 倍看岗位",
            MapTier.Jobs => InGrove ? "点击名称管理  ·  4 倍收起名牌" : "点击名称管理建筑",
            _ => "悬停查看  ·  点击建筑管理"
        };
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
                0=>new(-72,-44),1=>new(65,-47),2=>new(60,-56),3=>new(86,22),
                4=>new(28,51),5=>new(-79,-27),6=>new(42,58),
                7=>new(-69,34),8=>new(75,-63),9=>new(9,63),
                13 or 14 or 15 or 16 or 17=>new(0,55),18=>new(-24,56),19=>new(15,57),22=>new(-12,58),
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
            Label(R(193,145,530,50),"河  湾  庄  园       /       序  章",20,gold,Left,false,true);
            Label(R(92,205,645,151),"封地之上",118,ivory,Left,true,true);
            Divide(110,375,415);
            Label(R(111,402,610,99),"初春，四位领民在等你的安排。\n你继承的庄园里，只剩十二枚金币。",25,ivory,Left,false,true);
            if(Button(R(111,553,297,67),"接 掌 庄 园",true,true,"",25,-2)) naming = true;
            if(Button(R(430,553,208,67),"读取存档",false,true,"查看自动档和手动档",23)) OpenFiles(false);
            if(Button(R(111,638,174,49),"玩法说明")) Show(Page.Help);
            if(Button(R(298,638,110,49),"退出")) Quit();
            AudioButtons(111,709,297);
            Label(R(110,797,720,48),"九境统一     /     领地经营试玩     ·     0.1",17,C(0xded9ba));
            Label(R(1020,797,500,48),"河湾封地     ·     西岸",18,ivory,Right,true,true);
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
        bool OverMapUI(Rect bounds) =>
            bounds.Overlaps(deck) || bounds.Overlaps(FooterArea()) || bounds.Overlaps(R(1255,99,318,95)) ||
            (page==Page.None && (bounds.Overlaps(R(28,112,303,91)) || bounds.Overlaps(GoalRect) ||
                (chapter.Threat && bounds.Overlaps(R(1270,220,299,52)))));

        void World()
        {
            if(!InGrove) LoadScenery();
            var e=Event.current;
            if(e.rawType==EventType.MouseUp) dragging=false;
            bool usable=!block && mapArea.Contains(mouse) && !OverMapUI(R(mouse.x,mouse.y,1,1));
            if(usable && e.type==EventType.ScrollWheel)
            {
                ZoomAt(mouse,zoom-e.delta.y*.085f);
                e.Use();
            }
            if(!block && e.type==EventType.MouseDrag && dragging)
            {
                MoveMap(mouse-dragAnchor);
                e.Use();
            }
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
                FrontierLayer();
                bool click=reviewClick || (e.type==EventType.MouseDown && e.button==0);
                int bodyId=InGrove && usable && !pointerUsed && (click || (Tier==MapTier.Detail && e.type==EventType.Repaint))
                    ? GroveBodyAt(false) : -1;
                for(int i=0;i<points.Length;i++) if(M.OpenLand(i)) Marker(i,bodyId==i);
                if(click && bodyId>=0 && Hit(mapArea)) InspectFromMap(bodyId);
            }
            if(page==Page.None) { Task(); GoalCard(); }
            if(usable && !pointerUsed && e.type==EventType.MouseDown && e.button==0)
            {
                dragging=true;
                dragAnchor=mouse-pan;
            }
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
                if(!drop && NamesVisible){
                    var label=MarkerRect(i,SiteTitle(i));
                    if(VisibleLabel(label) && label.Contains(mouse)) return -1;
                }
                var d=mouse-pin;
                float pinRange=PinRadius(i);
                if(!drop && Mathf.Abs(d.x)<=pinRange && Mathf.Abs(d.y)<=pinRange) return -1;
                if(drop && !WorkSite(i)) continue;
                // Field rows lie on a rotated plot; undo the foreshortening
                // before testing the two axes instead of taking its large AABB.
                d*=grove.MetresPerPoint(mapArea,zoom);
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

        void Marker(int id,bool bodyHover)
        {
            Vector2 pin=Anchor(id);
            if(!mapArea.Contains(pin)) return;
            bool blank=M.Level(id)==0;
            string name=SiteTitle(id);
            int job=M.JobOf(id);
            int staffed=M.SiteWorkers(id);
            Color tint=blank?gold:staffed>0?mint:ivory;
            string residents="";
            if (staffed>0)
                for (int c=0;c<3;c++)
                    if (M.SiteWorkers(id,c)>0) residents+=ranks[c]+M.SiteWorkers(id,c)+" ";
            string tip=name+"  ·  "+(blank?(M.FarmBonus(id)>0?$"农田每岗多产 {M.FarmBonus(id)} 粮":"建造住宅或农田"):
                id==0?"月度账本   B":job<0?$"住房 {M.Capacity(id)}":
                staffed==0?$"空 {M.Capacity(id)} 岗 · 拖入底部领民卡":
                residents+(staffed>1 && M.SiteWorkers(id,0)==1?" · 点开选择要调动的阶层":" · 拖动换岗，右键撤回"));
            if (Manor.HasAideWing(id))
                tip=$"{name}  ·  主岗 {M.MainWorkers(id)}/{M.Capacity(id)}  ·  "+
                    (M.AideLevel(id)==0?"可建助手所":$"助手 {M.Aides(id)}/{M.AideLevel(id)}")+
                    (M.Aides(id)>0 && M.MainWorkers(id)==0?"  ·  主岗空缺":"");
            Vector2 p=NamePosition(id);
            Rect rect=MarkerRect(id,name);
            float width=rect.width;
            bool label=NamesVisible && VisibleLabel(rect);
            float radius=PinRadius(id);
            Rect target=R(pin.x-radius,pin.y-radius,radius*2,radius*2);
            bool pinActive=mapArea.Contains(mouse) && Over(target) && !OverMapUI(R(mouse.x,mouse.y,1,1));
            bool active=bodyHover || pinActive || (label && Over(rect)) || (page==Page.Site && selected==id);
            if(bodyHover) tooltip=tip;
            if(label)
            {
                Line(p.x,p.y,pin.x,pin.y,deep,4);
                Line(p.x,p.y,pin.x,pin.y,tint,1.6f);
                Fill(R(rect.x+1,rect.y+4,width,40),C(0x02100e,78));
                Fill(rect,active?C(0x314b3e):blank?C(0x4a341e,244):C(0x102420,232));
                Stroke(rect,active?ivory:blank?gold:brass,1.5f);
                Icon(blank?7:id==0?6:job<0?5:job,rect.x+22,p.y,.74f,tint);
                Label(R(rect.x+37,rect.y,width-41,40),name,18,tint,Center);
                if(job>=0 && !blank)
                {
                    int cap=M.Capacity(id), extra=M.AideLevel(id), main=M.MainWorkers(id);
                    float w=(width-8)/(cap+extra);
                    for(int j=0;j<cap+extra;j++)
                    {
                        Color status=j<cap ? (j<main?mint:C(0x526455)) : (j-cap<M.Aides(id)?gold:C(0x7a5c31));
                        Fill(R(rect.x+5+w*j,rect.yMax-3,w-3,3),status);
                    }
                }
                if(changedSite==id && Now-changedAt<1.3f)
                {
                    float t=(Now-changedAt)/1.3f;
                    Stroke(In(rect,-3-10*t),C(0xffda8f,(int)(235*(1-t))),2);
                    Label(R(p.x-99,p.y-68-t*22,198,40),M.Level(id)>1?"已升级":"已建成",22,ivory,Center,false,true);
                }
            }
            // No second oversized east-bank badge after reclamation.
            if(!OverMapUI(R(pin.x-4,pin.y-4,8,8)))
            {
                bool close=Tier==MapTier.Detail;
                float size=active?11:label?7:blank?9:close?5:7;
                float opacity=active || label ? 1 : close ? .58f : .88f;
                Color edge=deep, ink=active ? mint : tint;
                edge.a*=opacity; ink.a*=opacity;
                Jewel(pin.x,pin.y,size+3,edge);
                Jewel(pin.x,pin.y,size,ink);
                if(blank && !label) Jewel(pin.x,pin.y,size*.5f,edge);
            }
            if((label && Hit(rect,tip)) || (pinActive && Hit(target,tip)))
            {
                InspectFromMap(id);
            }
        }
        void InspectFromMap(int id)
        {
            if(!ManageZoom && id>=3) OpenSite(id);
            else Inspect(id);
        }
        Rect MarkerRect(int id,string name)
        {
            Vector2 p=NamePosition(id);
            float width=56+19*name.Length;
            return R(p.x-width*.5f,p.y-20,width,40);
        }
        string SiteTitle(int id)
        {
            if (M.Level(id)>0) return M.SiteName(id)+(M.Level(id)>1?" "+Manor.Grade(M.Level(id)):"");
            if (id<Manor.EastBank) return id==9?"肥沃地":"空地";
            District area=District.OfSite(id);
            return area.ShortName+"空地"+(area.Plots==1?"":id==area.Site?"甲":"乙");
        }

        void Inspect(int id)
        {
            if(id==0) Show(Page.Ledger);
            else if(id==1) Show(Page.Study);
            else if(id==2) Show(Page.Army);
            else Show(Page.Site,id);
        }
        void Task()
        {
            string top,sub; Page action;
            if(chapter.EventId>0) { top="商队驻足"; sub="有一封来信待答复"; action=Page.Decision; }
            else if(chapter.Turn==0 && M.Workers(0)==0) {top="春耕正当时";sub="拖底部农奴卡到普通田";action=Page.Guide;}
            else if(chapter.Crisis>0)
            {
                top=chapter.Crisis==1?"河堤决口":"严冬赈济";
                sub=$"余 {chapter.Left} 月  ·  "+(chapter.Crisis==1?$"已修 {chapter.Labor} / 4 人月":"赈粮或外购"); action=Page.Danger;
            }
            else if(CurrentPrelude!=null)
            {
                top=CurrentPrelude.Title;
                sub=CurrentPrelude.Summary;
                action=Page.Prelude;
            }
            else if(M.Tents>0 && M.Level(7)==0 && M.Gold>=6) {top=$"{M.Tents} 人在帐篷等房";sub="点击空地，为领民建造住宅";action=Page.Site;}
            else if(M.Workers(0)==M.Slots(0) && M.Level(9)==0 && M.Gold>=6)
            {top="河岸有片沃土";sub="开田后，把领民拖到新田上";action=Page.Site;}
            else if(M.Idle>0 && M.Available(0)>0) {top="农田还有空岗"; sub="拖农奴或自由民到空岗";action=Page.Guide;}
            else if(M.FoodShort || M.GoldShort) {top="偿还欠账";sub="连续两个月末不欠账方可恢复";action=Page.Ledger;}
            else if(chapter.Threat) {top="东岸贼寇";sub=$"敌军{chapter.Estimate}，查看或出征";action=Page.Camp;}
            else if(M.AvailableResearch>0) {top=$"{M.AvailableResearch} 项科技可研究";sub="去天文台，查看经济与军事";action=Page.Study;}
            else if(M.Workers(2)==0 && M.NeedsResearch) {top="天文台缺少贵族";sub="拖贵族到天文台，积累科技点";action=Page.Study;}
            else {top=chapter.Turn<10?"为过冬储粮":"自由经营";sub="点击主堡，核对本月收支";action=Page.Ledger;}
            Rect r=R(28,112,303,91);
            Fill(r,C(0x0e211f,Over(r)?248:222)); Stroke(r,rule);
            Fill(R(28,112,4,91),gold);
            Label(R(48,120,262,37),top,23,gold);
            Label(R(48,157,269,34),sub,17,ivory);
            if (Hit(r,action==Page.Prelude?"查看前奏":"查看事务"))
            {
                if(action==Page.Site) OpenSite(M.Tents>0 && M.Level(7)==0 ? 7:9);
                else Show(action);
            }
        }
        void Header()
        {
            Fill(R(0,0,W,77),C(0x0b1d1c,246)); Fill(R(0,73,W,1),rule); Fill(R(0,77,W,2),gold);
            Crest(52,34,.94f);
            Label(R(98,7,224,60), manorName, Mathf.Min(31, 216 / Mathf.Max(1, manorName.Length)), ivory, Left, true);
            if(Hit(R(14,2,306,71),"庄园菜单   Esc")) Show(Page.Pause);
            Stat(325,0,"粮食",M.Food,Signed(FoodNet),FoodNet,Page.Ledger,"库存与本月净收入   B");
            Stat(505,1,"金币",M.Gold,Signed(GoldNet),GoldNet,Page.Ledger,"已支付的费用不会重复扣除");
            Stat(685,2,"科技",M.Science,Signed(M.ScienceDelta),M.ScienceDelta,Page.Study,$"经济与军事科技树   T   ·   {M.AvailableResearch} 项可研究");
            Stat(865,4,"人口",M.Population,M.Idle+" 闲",0,Page.People,"领民名册与住房安置   P");
            Stat(1045,5,"住房",M.HousingUsed,"/ "+M.HousingCap,M.Tents>0?-1:0,Page.People,$"帐篷 {M.Tents} 人 · 全庄需 {M.HousingNeeded} 空间",1);
            int increase=M.Wounded+ExpectedRecruits;
            Stat(1225,3,"可战",M.Troops,Signed(increase),increase,Page.Army,ReinforcementForecast);
            if(Button(R(1425,16,67,44),"？",false,true,"玩法说明",23)) Show(Page.Help);
            Rect menu=R(1506,16,67,44);Fill(menu,Over(menu)?C(0x385348):C(0x1e3531));Stroke(menu,brass);
            for(int i=0;i<3;i++)Fill(R(1527,30+i*7,25,2),gold);
            if(Hit(menu,"庄园菜单   Esc"))Show(Page.Pause);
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
            Rect controls=R(1260,105,309,82);
            Fill(controls,C(0x0b1d1c,230));
            Stroke(controls,rule);
            if(Button(R(1268,112,45,39),"−",false,zoom>1,"缩小",24)) ZoomAt(mapArea.center,zoom-.5f);
            Label(R(1316,112,83,39),$"{Mathf.Floor(zoom*10)/10:0.0} ×",20,ivory,Center);
            if(Button(R(1402,112,45,39),"+",false,zoom<MaxZoom,"放大",23)) ZoomAt(mapArea.center,zoom+.5f);
            if(Button(R(1456,112,104,39),"复位",false,true,"Home  ·  显示整张地图",18))
            { pending=Cue.Map; ResetMap(); Show(Page.None); }
            Label(R(1266,152,298,32),ZoomHint,16,muted,Center);
            if(chapter.Threat && page==Page.None &&
                Button(R(1270,220,299,52),$"东岸失粮  −{chapter.RaidLoss}   ·   查看敌情  ›",false,true,"查看东岸贼寇营地",19))
                Show(Page.Camp);
            if(page==Page.None && (saveWarning!="" || Now-savedAt<4))
            {
                Rect message=R(1260,731,308,40);
                Fill(message,C(0x0b1d1c,231));
                Label(message,saveWarning!=""?saveWarning:"月末进度已自动保存",17,saveWarning!=""?coral:mint,Center);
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
