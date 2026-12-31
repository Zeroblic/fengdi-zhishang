using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // 只读示意图。外部领主沿用双路推演的示例，不能用作外交资格、战斗或月结输入。
        // 同一领主的多个据点共用一份概况。0 为当前存档，不把九片外围算成九座庄园。
        static readonly (string name, string title, int manors, int power, Color color)[] realms = {
            ("我的领地", "男爵", 0, 0, C(0x429e83)),
            ("松林领", "男爵", 1, 45, C(0x8c9e53)),
            ("青桥领", "子爵", 3, 70, C(0x488ab0)),
            ("铁岭领", "伯爵", 10, 100, C(0x8c7ab7)),
            ("北境领", "公爵", 35, 145, C(0x5baab4)),
            ("王室领", "国王", 100, 210, C(0xb45b64)),
            ("南境领", "公爵", 35, 155, C(0xb68155)),
            ("金谷领", "伯爵", 10, 110, C(0xc6a44e)),
            ("银渡领", "子爵", 4, 75, C(0x6979b8)),
            ("芦港领", "男爵", 1, 50, C(0xb46f98))
        };
        static readonly (string name, int owner, Vector2 at, bool above)[] estates = {
            ("主庄园", 0, new(105,310), false),
            ("松林", 1, new(205,134), true),
            ("青桥", 2, new(412,90), true),
            ("铁岭", 3, new(625,120), true),
            ("北境", 4, new(824,92), true),
            ("王都", 5, new(932,300), false),
            ("南境", 6, new(842,514), false),
            ("金谷", 7, new(621,548), false),
            ("银渡", 8, new(407,500), false),
            ("芦港", 9, new(190,532), false),
            ("石栈", 2, new(316,282), false),
            ("丰仓", 7, new(520,344), true),
            ("王家驿", 5, new(737,290), false)
        };
        // 无向边只列一次。绘线、直连标识、邻庄跳转都从这里读取，与色块边界无关。
        static readonly (int a,int b)[] roads = {
            (0,1),(1,2),(2,3),(3,4),(4,5),
            (0,9),(9,8),(8,7),(7,6),(6,5),
            (1,10),(2,10),(10,11),(11,8),(11,7),(11,12),(12,3),(12,4),(12,5)
        };
        // 最短距离只数路段，不代表行军耗时或政治资格。
        static readonly int[] atlasSteps = RoadDistances();
        static int[] RoadDistances()
        {
            var steps=new int[estates.Length];
            System.Array.Fill(steps,-1);
            steps[0]=0;
            var queue=new System.Collections.Generic.Queue<int>();
            queue.Enqueue(0);
            while(queue.Count>0)
            {
                int here=queue.Dequeue();
                foreach(var (a,b) in roads)
                {
                    if(a!=here && b!=here) continue;
                    int next=a==here?b:a;
                    if(steps[next]>=0) continue;
                    steps[next]=steps[here]+1;
                    queue.Enqueue(next);
                }
            }
            return steps;
        }

        static readonly Rect AtlasSign = R(28,321,303,54);
        static readonly Rect AtlasField = R(56,136,1040,650);
        int atlasSelection;
        Texture2D atlasRegions;

        void AtlasSignpost()
        {
            if (Button(AtlasSign,"大地图     M   ›",true,true,"查看界碑外的庄园、道路和归属",22))
                Show(Page.Atlas);
        }

        // 按最近庄园填色，仅在第一次打开时生成底图。
        // 同属庄园间没有分界；几何面积不代表领地规模。
        static Texture2D BuildAtlasRegions()
        {
            int w=(int)AtlasField.width, h=(int)AtlasField.height;
            var pixels=new Color32[w*h];
            var above=new int[w];
            var fills=new Color32[realms.Length];
            for(int i=0;i<fills.Length;i++) fills[i]=Color.Lerp(deep,realms[i].color,.56f);
            Color32 border=C(0x15292b);
            for(int y=0;y<h;y++)
            {
                int left=-1;
                for(int x=0;x<w;x++)
                {
                    int owner=0;
                    float best=float.MaxValue;
                    foreach(var node in estates)
                    {
                        float dx=x-node.at.x,dy=y-node.at.y;
                        float d=dx*dx+dy*dy;
                        if(d<best) { best=d; owner=node.owner; }
                    }
                    bool edge=(x>0 && owner!=left) || (y>0 && owner!=above[x]);
                    pixels[(h-1-y)*w+x]=edge ? border : fills[owner];
                    left=above[x]=owner;
                }
            }
            var regions=new Texture2D(w,h,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
            regions.SetPixels32(pixels);
            regions.Apply(false,true);
            return regions;
        }

        void OnDisable()
        {
            if(atlasRegions) Destroy(atlasRegions);
        }

        static void AtlasDot(Vector2 p, float r, Color color)
        {
            if(Event.current.type==EventType.Repaint)
                GUI.DrawTexture(R(p.x-r,p.y-r,2*r,2*r),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,r);
        }

        void AtlasPoint(int i)
        {
            var node=estates[i];
            var p=AtlasField.position+node.at;
            var tint=realms[node.owner].color;
            bool active=i==atlasSelection;
            float half=node.name.Length*11+16;
            Rect label=R(p.x-half,p.y+(node.above?-66:28),2*half,38);
            // 两端的南北道路从下方穿过，地名放在侧面。
            if(i==0) label.position=p+new Vector2(4-label.width,36);
            if(i==5) label.position=p+new Vector2(-4,36);
            Rect target=R(p.x-28,p.y-28,56,56);
            bool hover=Over(target) || Over(label);
            if(active || hover)
            {
                AtlasDot(p,26,active?gold:ivory);
                AtlasDot(p,23,deep);
            }
            AtlasDot(p,18,deep);
            AtlasDot(p,15,active?gold:ivory);
            AtlasDot(p,12,tint);
            AtlasDot(p,5,active?deep:ivory);
            Fill(label,active?gold:deep);
            if(hover) Stroke(label,ivory,2);
            Label(label,node.name,21,active?deep:ivory,Center);
            if(Hit(target) || Hit(label)) atlasSelection=i;
        }

        void AtlasDetail()
        {
            int id=atlasSelection;
            var realm=realms[estates[id].owner];
            Panel(R(1120,136,424,650));
            Fill(R(1154,172,22,22),realm.color);
            Label(R(1188,163,322,38),"归属   "+realm.name+"   /   "+(id==0 ? NobleTitle.Name(chapter.Rank) : realm.title),21,ivory);
            Label(R(1152,211,358,54),id==0?manorName:estates[id].name,36,gold,Left,true);
            if(id!=0) Label(R(1398,211,114,54),"示例",17,muted,Right);
            Divide(1152,279,360);
            void Value(int row,string key,string value)
            {
                int y=290+row*42;
                Label(R(1152,y,160,42),key,20,muted);
                Label(R(1308,y,202,42),value,22,ivory,Right);
            }
            if(id==0)
            {
                Value(0,"领民",M.Population+" 人");
                Value(1,"可战兵力",M.Troops+" 人");
                Value(2,"规模   /   威望",chapter.RealmSize+"   /   "+chapter.Prestige);
            }
            else
            {
                Value(0,"领主辖地",realm.manors+" 座庄园");
                Value(1,"领主军力",realm.power.ToString());
                Value(2,"距主庄园",atlasSteps[id]<0?"没有通路":atlasSteps[id]==1?"直接相连":$"最短 {atlasSteps[id]} 段路");
            }
            Divide(1152,431,360);
            int count=0;
            foreach(var (a,b) in roads)
            {
                if(a!=id && b!=id) continue;
                int other=a==id?b:a;
                Rect r=R(1152,496+count*62,360,52);
                var neighbor=estates[other];
                bool hover=Over(r);
                Fill(r,hover?C(0x385348):C(0x1e3531));
                Stroke(r,hover?gold:rule);
                Label(R(r.x+48,r.y,136,r.height),neighbor.name,20,hover?gold:ivory);
                Label(R(r.x+184,r.y,125,r.height),realms[neighbor.owner].name,18,muted,Right);
                if(Hit(r)) atlasSelection=other;
                Fill(R(r.x+17,r.y+17,18,18),realms[neighbor.owner].color);
                Label(R(r.xMax-58,r.y,40,r.height),"›",26,gold,Center);
                count++;
            }
            Label(R(1152,442,360,42),"直连庄园   /   "+count,22,gold);
        }

        void DrawAtlas()
        {
            Fill(R(0,0,W,H),deep);
            Label(R(56,39,201,70),"大地图",46,ivory,Left,true);
            Label(R(244,45,635,62),"界碑之外     /     "+Date,21,muted);
            Label(R(804,45,480,62),$"{realms.Length} 个势力    ·    {estates.Length} 处庄园    ·    {roads.Length} 条道路",20,gold,Right);
            if(Button(R(1320,47,224,58),"返回庄园   Esc")) { Close(); return; }
            if(Event.current.type==EventType.Repaint && !atlasRegions) atlasRegions=BuildAtlasRegions();
            Pic(AtlasField,atlasRegions,Color.white);
            Stroke(AtlasField,brass,2);
            foreach(var (a,b) in roads)
            {
                var u=AtlasField.position+estates[a].at;
                var v=AtlasField.position+estates[b].at;
                bool direct=a==atlasSelection || b==atlasSelection;
                Line(u.x,u.y,v.x,v.y,deep,direct?10:6);
                Line(u.x,u.y,v.x,v.y,direct?gold:muted,direct?6:3);
            }
            for(int i=0;i<estates.Length;i++) AtlasPoint(i);
            AtlasDetail();
            Label(R(56,804,245,60),"点击庄园或地名查看",20,ivory);
            Line(303,835,353,835,gold,6);
            Label(R(368,804,140,60),"直连道路",19,ivory);
            Line(505,835,555,835,muted,3);
            Label(R(570,804,140,60),"其他道路",19,muted);
            Fill(R(706,824,20,20),realms[0].color);
            Fill(R(731,824,20,20),realms[2].color);
            Fill(R(756,824,20,20),realms[5].color);
            Label(R(790,804,288,60),"同色表示同一归属",19,ivory);
            Label(R(1056,803,488,62),"外庄数据为示例，仅标出主要庄园",19,muted,Right);
        }
    }
}
