using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // Points are tied to the framing of the supplied V0.3 close-up, not the regional sketch.
        static readonly Vector2[] points={
            new(445,178),new(932,155),new(690,221),new(1094,476),new(1255,735),
            new(647,589),new(832,674),new(464,467),new(1025,818),new(1425,627)
        };
        Vector2 Anchor(int i) => (points[i]-new Vector2(800,450))*zoom+new Vector2(800,450)+pan;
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
            Label(R(111,402,610,99),"初春，四名流民叩响了城门。\n你继承的庄园里，只剩十二枚金币。",25,ivory,Left,false,true);
            if(Button(R(111,553,297,67),"接 掌 庄 园",true,true,"",25,-2)) naming = true;
            if(Button(R(111,638,174,49),"玩法说明")) Show(Page.Help);
            if(Button(R(298,638,110,49),"退出")) Quit();
            AudioButtons(111,709,297);
            Label(R(110,797,720,48),"三月到岁末     /     领地经营试玩     ·     0.1",17,C(0xded9ba));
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
            if (Button(R(500,490,280,65), "接掌庄园", true, true, "", 25, -2)) { manorName = string.IsNullOrWhiteSpace(manorName) ? "河湾庄园" : manorName.Trim(); naming = false; StartGame(); }
            if (Button(R(820,490,280,65), "返回", false, true, "", 25, -2)) naming = false;

        }
                void World()
        {
            var e=Event.current;
            if(!overview && !block && mouse.y>80 && mouse.y<895 && !FooterArea().Contains(mouse))
            {
                if(e.type==EventType.ScrollWheel)
                {
                    float z=zoom;
                    zoom=Mathf.Clamp(zoom-e.delta.y*.06f,1,1.9f);
                    Vector2 d=mouse-new Vector2(800,450);
                    pan=d-(d-pan)*zoom/z;
                    ClampPan();
                    e.Use();
                }
                if(e.type==EventType.MouseDrag && dragging)
                {
                    pan=mouse-dragAnchor;
                    ClampPan();
                    e.Use();
                }
            }
            if(e.type==EventType.MouseUp) dragging=false;
            Rect back=overview ? R(0,0,W,H) : R(800-800*zoom+pan.x,450-450*zoom+pan.y,W*zoom,H*zoom);
            Pic(back,overview?valley:manor,Color.white);
            if(Season=="冬") Fill(R(0,0,W,H),C(0x92acbe,55));
            Pic(R(0,695,W,205),shade,C(0x091412,179));
            if(!cover && Now-seasonTime<1.25f)
            {
                float t=(Now-seasonTime)/1.25f;
                Fill(R(0,78,W,H-78),C(0x192c27,(int)(130*(1-t))));
            }
            if(overview)
            {
                Rect returnArea=R(651,300,265,57);
                int returnAlpha=Over(returnArea) ? 255 : (int)(205+20*Mathf.Sin(Time.unscaledTime*1.2f));
                Label(returnArea, "返回" + manorName, Mathf.Min(28, 255 / Mathf.Max(1, manorName.Length + 2)), C(0xfff4da, returnAlpha), Center, false, true);
                if(Hit(returnArea)) { pending=Cue.Map; overview=false; ResetMap(); }
            }
            else for(int i=0;i<points.Length;i++) Marker(i);
            if(!overview && !block && !pointerUsed && e.type==EventType.MouseDown && e.button==0 && mouse.y>90
                && !FooterArea().Contains(mouse) && !R(1430,100,164,106).Contains(mouse)
                && (page!=Page.None || !R(28,112,303,91).Contains(mouse)))
            {
                // A building itself can also be clicked. Its nameplate always wins overlaps.
                for(int i=0;i<7;i++)
                {
                    var point=Anchor(i);
                    float w=i==0 ? 134: i==3 ? 89:68;
                    if(!R(point.x-w*zoom,point.y+20,w*2*zoom,74*zoom).Contains(mouse))continue;
                    pointerUsed=true;
                    e.Use();
                    Inspect(i);
                    break;
                }
            }
            if(page==Page.None) Task();
            if(!block && e.type==EventType.MouseDown && e.button==0 && mouse.y>84 && !FooterArea().Contains(mouse))
            {
                dragging=true; dragAnchor=mouse-pan;
            }
        }
        void ClampPan()
        {
            pan.x=Mathf.Clamp(pan.x,-800*(zoom-1),800*(zoom-1));
            pan.y=Mathf.Clamp(pan.y,-450*(zoom-1),450*(zoom-1));
        }
        void Marker(int id)
        {
            Vector2 p=Anchor(id);
            if(p.x<58 || p.x>1542 || p.y<104 || p.y>870 || (p.x>1290 && p.y>779)) return;
            bool blank=M.Level(id)==0;
            string s=blank?(id==9?"肥沃地":"空地"):M.SiteName(id)+(M.Level(id)>1?" Ⅱ":"");
            if(id==0) s="主堡";
            float width=56+19*s.Length;
            var r=R(p.x-width*.5f,p.y-20,width,40);
            bool active=Over(In(r,-6)) || (page==Page.Site && id==selected);
            var accent=blank?gold:ivory;
            if(active)accent=gold;
            Fill(R(r.x+1,r.y+4,width,40),C(0x02100e,78));
            Fill(r,active?C(0x314b3e):blank?C(0x4a341e,244):C(0x102420,228));
            Stroke(r,active?ivory:blank?gold:brass,1.5f);
            int job=M.JobOf(id);
            int icon=blank?7:id==0?6:job<0?5:job;
            Icon(icon,r.x+22,r.center.y,.74f,accent);
            Label(R(r.x+37,r.y,width-41,40),s,18,accent,Center);
            if(job>=0 && !blank)
            {
                int cap=M.Capacity(id);
                float w=(width-8)/cap;
                for(int j=0;j<cap;j++)Fill(R(r.x+5+w*j,r.yMax-3,w-3,3),M.SiteWorkers(id)>j?mint:C(0x526455));
            }
            Fill(R(p.x-1,r.yMax,2,13),gold);
            Jewel(p.x,r.yMax+14,8,deep); Jewel(p.x,r.yMax+14,5,gold);
            string tip=blank ? (id==9?"肥沃河岸 · 农田每岗多产 1 粮":"建造住宅或农田 · 6 金")
                : id==0?"月度账本   B":job<0?$"提供 {M.Capacity(id)} 住房空间":
                  $"{M.SiteWorkers(id)} / {M.Capacity(id)} 人在岗  ·  点击管理";
            if(changedSite==id && Now-changedAt<1.3f)
            {
                float t=(Now-changedAt)/1.3f;
                Stroke(In(r,-3-10*t),C(0xffda8f,(int)(235*(1-t))),2);
                Label(R(p.x-99,p.y-68-t*22,198,40),M.Level(id)>1?"已升级":"已建成",22,ivory,Center,false,true);
            }
            if(Hit(In(r,-6),tip)) Inspect(id);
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
            if(chapter.EventId>0) { top=chapter.EventId==1?"城门外的流民":"商队驻足"; sub="有一封来信待答复"; action=Page.Decision; }
            else if(chapter.Crisis>0)
            {
                top=chapter.Crisis==1?"河堤决口":"严冬赈济";
                sub=$"余 {chapter.Left} 月  ·  "+(chapter.Crisis==1?$"已修 {chapter.Labor} / 4 人月":"赈粮或外购"); action=Page.Danger;
            }
            else if(chapter.Turn==1) {top="上游连日暴雨";sub="堤岸渗水，留些金币或人手";action=Page.Ledger;}
            else if(chapter.Turn==7) {top="北路初雪";sub="车队迟迟未到，先备好冬粮";action=Page.Ledger;}
            else if(M.Tents>0 && M.Level(7)==0 && M.Gold>=6) {top=$"{M.Tents} 人在帐篷等房";sub="点击空地，为领民建造住宅";action=Page.Site;}
            else if(M.Workers(0)==M.Slots(0) && M.Level(9)==0 && M.Gold>=6)
            {top="河岸有片沃土";sub="建田后农夫会自动转去高产田";action=Page.Site;}
            else if(M.Idle>0 && M.Available(0)>0) {top="农田还有空岗"; sub="点击人口，派闲人务农";action=Page.People;}
            else if(M.FoodShort || M.GoldShort) {top="偿还欠账";sub="连续两个月末不欠账方可恢复";action=Page.Ledger;}
            else if(M.Workers(2)==0 && M.Science<6 && !M.Researched(0)) {top="让骑士研习农法";sub=M.Available(2)>0?"有闲置贵族，可直接派去研究":M.AtJob(3,2)>0?"从驻营撤下贵族，派去研究":"从经商撤下一人，派去研究";action=Page.People;}
            else if(M.Science>=6 && (!M.Researched(0)||!M.Researched(1))) {top="可以研究了";sub="去天文台，解锁建筑升级";action=Page.Study;}
            else {top=chapter.Turn<10?"为过冬储粮":"自由经营";sub="点击主堡，核对本月收支";action=Page.Ledger;}
            Rect r=R(28,112,303,91);
            Fill(r,C(0x0e211f,Over(r)?248:222)); Stroke(r,rule);
            Fill(R(28,112,4,91),gold);
            Label(R(48,120,262,37),top,23,gold);
            Label(R(48,157,269,34),sub,17,ivory);
            if (Hit(r,"查看事务"))
            {
                if(action==Page.Site) {overview=false; ResetMap(); Show(action,M.Tents>0 && M.Level(7)==0 ? 7:9);}
                else Show(action);
            }
        }
        void Header()
        {
            Fill(R(0,0,W,77),C(0x0b1d1c,246)); Fill(R(0,73,W,1),rule); Fill(R(0,77,W,2),gold);
            Crest(52,34,.94f);
            Label(R(98,7,224,60), manorName, Mathf.Min(31, 216 / Mathf.Max(1, manorName.Length)), ivory, Left, true);
            if(Hit(R(14,2,306,71),"庄园菜单   Esc")) Show(Page.Pause);
            Stat(325,0,"粮食",M.Food,Signed(FoodNet),FoodNet,Page.Ledger,"收成、口粮与月末结余   B");
            Stat(505,1,"金币",M.Gold,Signed(GoldNet),GoldNet,Page.Ledger,"已支付的费用不会重复扣除");
            Stat(685,2,"科技",M.Science,Signed(M.ScienceDelta),M.ScienceDelta,Page.Study,"进入天文台   T");
            Stat(865,4,"人口",M.Population,M.Idle+" 闲",0,Page.People,"岗位调配与人口安置   P");
            Stat(1045,5,"住房",M.HousingUsed,"/ "+M.HousingCap,M.Tents>0?-1:0,Page.People,$"帐篷 {M.Tents} 人 · 全庄需 {M.HousingNeeded} 空间",1);
            Stat(1225,3,"兵力",M.Troops,Signed(NextTroops),NextTroops,Page.Army,"实兵与预计补充 · 军费按实兵计算");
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
            if(Button(R(1437,105,132,43),overview?"回到庄园":"封地全景",false,true,"切换远景与近景",18))
            { overview=!overview; pending=Cue.Map; ResetMap(); Show(Page.None); }
            if(zoom>1 && Button(R(1437,158,132,41),"复位视野",false,true,"Home",18)) ResetMap();
            Rect r=R(1319,782,250,99);
            Fill(r,C(0x0d1d1b,236)); Stroke(r,brass,1.6f);
            Label(R(1321,785,245,35),Date,18,ivory,Center);
            if(Button(R(1326,822,236,52),"结束本月   ›",true,true,"按下 Enter 也可结束本月",22))RequestClose();
        }
        void Toast()
        {
            float elapsed=Now-noteTime;
            string s=elapsed<8 && notice!="" ? notice : Modal ? "" : "滚轮缩放   ·   拖动平移   ·   右键返回";
            if(s.Length==0) return;
            Pic(R(0,786,960,114),fade,C(0x071612,178));
            Label(R(35,802,840,76),s,19,ivory,Left,false,true);
        }
    }
}
