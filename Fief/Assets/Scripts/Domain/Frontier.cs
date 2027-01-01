using System;

namespace Fief
{
    // World battles borrow tactics, never the region's passive. The final
    // coalition army has its own explicit trait, independent of troop count.
    public enum GuardTrait { None, Ambusher, Resolute, Loose, Entrenched, Encircler, Cautious, Rash, Marksman, Versatile, Resilient }

    // Combat ground is visible before deployment, unlike farmland fertility.
    // Timings are shared by all districts; only the tactics at each beat differ.
    public sealed class FieldPlan
    {
        public readonly string Style, Tactic, Ground;
        internal readonly BattleEvent First, Approach, Alternate, Volley;
        internal readonly int TrickBonus, BraceChance;
        internal readonly double GuardRate, VolleyHit, CoveredHit, ChargeHit;

        internal FieldPlan(string style, string tactic, string ground,
            BattleEvent first=BattleEvent.Clash, BattleEvent approach=BattleEvent.Standoff,
            BattleEvent? alternate=null, BattleEvent volley=BattleEvent.Volley,
            int trickBonus=0, int braceChance=35, double guardRate=.5,
            double volleyHit=6, double? coveredHit=null, double chargeHit=3.5)
        {
            Style=style; Tactic=tactic; Ground=ground;
            First=first; Approach=approach; Alternate=alternate ?? approach; Volley=volley;
            TrickBonus=trickBonus; BraceChance=braceChance; GuardRate=guardRate;
            VolleyHit=volleyHit; CoveredHit=coveredHit ?? volleyHit/3; ChargeHit=chargeHit;
        }
    }

    // Region IDs follow design 4.17. Keep site 10 for old east-bank saves.
    public sealed class District
    {
        public const int East = 3, Count = 9, LastSite = 22;
        public const int All = (1 << Count) - 1;
        public readonly int Id, Site, Extra, Fertility, Grain, Gold, Renown, Freemen;
        internal readonly int Defenders;
        public readonly string Name, Holder, Battlefield, Cover, ShortName;
        public readonly FieldPlan Plan;
        public readonly GuardTrait Trait;
        public string TraitName => Trait == GuardTrait.Resilient ? "坚韧" : Plan.Style;
        public string Briefing => Trait switch
        {
            GuardTrait.Ambusher => "变招时更倾向于主动突袭。",
            GuardTrait.Resolute => "兵力落后时也不易溃败。",
            GuardTrait.Loose => "队形松散，受到的伤害提高。",
            GuardTrait.Entrenched => "受到的正面进攻伤害降低。",
            GuardTrait.Encircler => "我军近战防守时挡下的伤害减少。",
            GuardTrait.Cautious => "我军奇袭更难得手。",
            GuardTrait.Rash => "突袭或冲锋时更怕我军防守反击。",
            GuardTrait.Marksman => "敌军齐射的伤害提高。",
            GuardTrait.Versatile => "我军上轮最常用的战术，本轮伤害降低。",
            GuardTrait.Resilient => "中军受到的所有伤害降低。",
            _ => Plan.Tactic
        };
        public int Plots => Extra < 0 ? 1 : 2;
        public int Bit => Id == 0 ? 0 : 1 << (Id-1);
        public bool Lord => Id > 3;
        public bool Defense { get; }
        public string Estimate { get; }
        public string Spoils => (Grain>0 ? $"粮食 +{Grain}" : $"金币 +{Gold}")
            + (Freemen>0 ? $"     自由民 +{Freemen}" : "") + $"     威望 +{Renown}     领地规模 +1";
        public string Terrain => Fertility == 0 ? "普通地" : $"沃土  ·  每岗 +{Fertility} 粮";

        District(int id, string name, string shortName, string holder, string battlefield, string cover,
            int troops, int site, int extra, int fertility, int grain, int gold, int renown, FieldPlan plan, GuardTrait trait=GuardTrait.None, int freemen=0, bool defense=false)
        {
            Plan=plan; Trait=trait;
            Defense=defense;
            Id=id; Name=name; ShortName=shortName; Holder=holder; Battlefield=battlefield; Cover=cover;
            Defenders=troops; Site=site; Extra=extra; Fertility=fertility>0 ? fertility+TrialBalance.Fertility-1 : 0;
            Grain=grain; Gold=gold; Renown=renown; Freemen=freemen;
            Estimate=EstimateFor(troops);
        }

        // 两套规则共用地形、战法与已换算的地力，不重复叠加肥沃田加成。
        District(District area, int troops, int grain, int gold, int freemen=0)
        {
            Id=area.Id; Name=area.Name; ShortName=area.ShortName; Holder=area.Holder;
            Battlefield=area.Battlefield; Cover=area.Cover; Plan=area.Plan; Trait=area.Trait;
            Site=area.Site; Extra=area.Extra; Fertility=area.Fertility; Renown=area.Renown;
            Defenders=troops; Grain=grain; Gold=gold; Freemen=freemen;
            Estimate=EstimateFor(troops);
        }

        static string EstimateFor(int troops)
        {
            int error=Math.Max(1,troops/8);
            return $"约 {troops-error}～{troops+error} 人";
        }

        // 局势的战场借用外围战法；不占地区编号、建造点或邻接关系。
        internal static District WorldBattle(string name, string holder, string field, string cover,
            int troops, FieldPlan plan, bool defense, GuardTrait trait=GuardTrait.None) =>
            new District(0,name,name,holder,field,cover,troops,0,-1,0,0,0,0,plan,trait:trait,defense:defense);

        // Trial values: fixed armies, no scaling with month or player strength.
        static readonly District[] list = {
            null,
            new(1,"西部林地","西林","灰狼盗匪","西林栈道","树干",8,11,-1,0,0,5,1,
                new("善于偷袭","借林木掩护，择机发动偷袭。","林木掩护，奇袭更易得手",trickBonus:10),GuardTrait.Ambusher),
            new(2,"南部荒地","南原","荒原叛军","南原岗哨","土垒",10,12,-1,1,10,0,1,
                new("士气高涨","一开战就猛冲，攻势很强。","荒地少遮蔽，箭雨更凶",first:BattleEvent.Rush,volleyHit:7),GuardTrait.Resolute),
            new(3,"东部丘陵","东岸","东岸贼寇","东岸石桥","桥栏",6,10,-1,0,6,0,1,
                new("部队松散","打上一阵，攻势就会慢下来。","借桥栏防守，可减轻箭雨伤害"),GuardTrait.Loose),
            new(4,"西北领地","松岭","罗兰·白松","松岭山口","石墙",24,13,19,2,0,14,3,
                new("严阵以待","开战就举起重盾，正面很难攻破。","山口狭窄，近战防守更稳",first:BattleEvent.Bulwark,guardRate:.4),GuardTrait.Entrenched),
            new(5,"西部平原","赤原","伊莎·赤鹿","赤原狭道","木栅",13,14,-1,1,0,8,2,
                new("擅长包抄","常从两侧进攻，光守正面挡不住。","平原开阔，我军冲锋更强",approach:BattleEvent.Encircle,chargeHit:4),GuardTrait.Encircler),
            new(6,"西南领地","麦湾","奥托·金穗","麦湾浅滩","堤岸",18,15,20,1,8,0,2,
                new("行事谨慎","每次放箭前，都会先举盾护住正面。","涉水缓行，我军冲锋减弱",approach:BattleEvent.Bulwark,chargeHit:3.25),GuardTrait.Cautious,freemen:1),
            new(7,"东南领地","蓝谷","艾琳·蓝隼","蓝谷山隘","岩壁",21,16,21,2,0,12,3,
                new("容易冒进","放箭前喜欢冲上来，容易被反击。","岩壁遮蔽，挡箭更有效",approach:BattleEvent.Breakthrough,coveredHit:1.5),GuardTrait.Rash),
            new(8,"东部河岸","白渡","雨果·银桨","白渡河口","河堤",15,17,-1,1,7,0,2,
                new("箭术精湛","齐射时威力更强，不挡箭会损失惨重。","借河堤防守，可挡下额外箭雨",volley:BattleEvent.Barrage,volleyHit:8,coveredHit:2),GuardTrait.Marksman,freemen:1),
            new(9,"东北领地","暮湖","薇拉·紫冠","暮湖要塞","城垛",28,18,22,3,0,18,4,
                new("战术多变","时而包抄，时而埋伏。","城垛坚固，敌军重整后更难奇袭",
                    approach:BattleEvent.Encircle,alternate:BattleEvent.Ambush,braceChance:25),GuardTrait.Versatile)
        };
        public static District At(int id) => id >= 1 && id <= Count ? list[id] : null;

        // 按地图编号索引；白渡原有的自由民改由任意首地结算。旧局和演练仍用 At。
        static readonly District[] jamList = {
            null,
            new(list[1],  10,  0,  6), // 西林
            new(list[2],  16, 15,  0), // 南原
            new(list[3],   6, 10,  0), // 东岸
            new(list[4], 135,  0, 18), // 松岭
            new(list[5],  25,  0, 10), // 赤原
            new(list[6],  60, 10,  0, freemen:1), // 麦湾
            new(list[7],  90,  0, 16), // 蓝谷
            new(list[8],  40, 14,  0), // 白渡
            new(list[9], 200,  0, 26)  // 暮湖
        };
        public static District JamAt(int id) => id >= 1 && id <= Count ? jamList[id] : null;

        public static District OfSite(int site)
        {
            if (site < Manor.EastBank || site > LastSite) return null;
            for(int i=1;i<=Count;i++) if(list[i].Site==site || list[i].Extra==site) return list[i];
            throw new InvalidOperationException("建造点没有对应领地");
        }

        // Undirected routes; 0 denotes the home manor.
        static readonly int[] adjacent = Routes();
        static int[] Routes()
        {
            var a = new int[Count+1];
            void Link(int u,int v)
            {
                a[u] |= list[v].Bit;
                if (u!=0) a[v] |= list[u].Bit;
            }
            Link(0,1); Link(0,2); Link(0,3);
            Link(1,4); Link(1,5); Link(2,6); Link(2,7); Link(3,8); Link(3,9);
            Link(5,6); Link(6,7); Link(7,8);
            return a;
        }
        public bool Borders(int id) => id>=0 && id<=Count && (adjacent[id]&Bit)!=0;
        public bool Reachable(int held) => Borders(0) || (held & adjacent[Id])!=0;
        internal static bool ValidHoldings(int mask)
        {
            if ((mask & ~All)!=0) return false;
            int seen=0, last;
            do
            {
                last=seen;
                for (int i=1;i<=Count;i++)
                    if ((mask & list[i].Bit)!=0 && list[i].Reachable(seen)) seen |= list[i].Bit;
            } while (seen!=last);
            return seen==mask;
        }
    }

    public sealed partial class Manor
    {
        int holdings;
        public bool Owns(int region) => District.At(region) is District area && (holdings & area.Bit)!=0;
        public bool CanAttack(int region) => District.At(region) is District area && !Owns(region) && area.Reachable(holdings);
        public bool Reclaimed => Owns(District.East);
        public bool Unified => holdings==District.All;
        public bool OpenLand(int id) => id>=0 && id<=District.LastSite &&
            (id<EastBank || Owns(District.OfSite(id).Id));
        internal void Reclaim(District area)
        {
            if (!CanAttack(area.Id)) throw new InvalidOperationException("不能收复该区域");
            holdings |= area.Bit;
        }
        public int LandCount
        {
            get
            {
                int n=0;
                for(int i=1;i<=District.Count;i++) if(Owns(i)) n++;
                return n;
            }
        }
        public int FarmBonus(int site) => site==9 ? TrialBalance.Fertility :
            site>=EastBank && OpenLand(site) ? District.OfSite(site).Fertility : 0;
    }
}
