using System;

namespace Fief
{
    // Region IDs follow design 4.17. Keep site 10 for old east-bank saves.
    public sealed class District
    {
        public const int East = 3, Count = 9, LastSite = 22;
        public const int All = (1 << Count) - 1;
        public readonly int Id, Site, Extra, Fertility, Grain, Gold, Renown;
        internal readonly int Defenders;
        public readonly string Name, Holder, Battlefield, Cover, ShortName;
        public int Plots => Extra < 0 ? 1 : 2;
        public int Bit => 1 << (Id-1);
        public bool Lord => Id > 3;
        public string Estimate { get; }
        public string Spoils => (Grain>0 ? $"粮食 +{Grain}" : $"金币 +{Gold}") + $"     威望 +{Renown}     领地规模 +1";
        public string Terrain => Fertility == 0 ? "普通地" : $"沃土  ·  每岗 +{Fertility} 粮";

        District(int id, string name, string shortName, string holder, string battlefield, string cover,
            int troops, int site, int extra, int fertility, int grain, int gold, int renown)
        {
            Id=id; Name=name; ShortName=shortName; Holder=holder; Battlefield=battlefield; Cover=cover;
            Defenders=troops; Site=site; Extra=extra; Fertility=fertility;
            Grain=grain; Gold=gold; Renown=renown;
            int error=Math.Max(1,troops/8);
            Estimate=$"约 {troops-error}～{troops+error} 人";
        }

        // Trial values: fixed armies, no scaling with month or player strength.
        static readonly District[] list = {
            null,
            new(1,"西部林地","西林","灰狼盗匪","西林栈道","树干",8,11,-1,0,0,5,1),
            new(2,"南部荒地","南原","荒原叛军","南原岗哨","土垒",10,12,-1,1,10,0,1),
            new(3,"东部丘陵","东岸","东岸贼寇","东岸石桥","桥栏",6,10,-1,0,6,0,1),
            new(4,"西北领地","松岭","罗兰·白松","松岭山口","石墙",24,13,19,2,0,14,3),
            new(5,"西部平原","赤原","伊莎·赤鹿","赤原狭道","木栅",13,14,-1,1,0,8,2),
            new(6,"西南领地","麦湾","奥托·金穗","麦湾浅滩","堤岸",18,15,20,1,16,0,2),
            new(7,"东南领地","蓝谷","艾琳·蓝隼","蓝谷山隘","岩壁",21,16,21,2,0,12,3),
            new(8,"东部河岸","白渡","雨果·银桨","白渡河口","河堤",15,17,-1,1,14,0,2),
            new(9,"东北领地","暮湖","薇拉·紫冠","暮湖要塞","城垛",28,18,22,3,0,18,4)
        };
        public static District At(int id) => id >= 1 && id <= Count ? list[id] : null;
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
