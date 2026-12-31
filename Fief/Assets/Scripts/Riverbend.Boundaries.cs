using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // 520 m valley at 1x, in logical HUD points (1600 x 900, map y=79..900).
        // Border applies the same centred zoom and pan as Anchor. Shared chains
        // run in reverse on the other side; the gaps at 4/5 and 8/9 are ridges.
        // Presentation only: the route graph remains in District.
        static readonly Vector2[][] groveBorders={
            null,
            // 1 West bank between the stone crossing and the high pass.
            new Vector2[]{
                new(311,326),new(368,356),new(425,348),new(473,363),new(546,336),
                new(570,388),new(603,417),new(620,473),new(591,491),new(585,534),
                new(546,582),new(479,615),new(405,584),new(340,612),new(312,547),
                new(324,512),new(302,474),new(334,412),new(330,369)
            },
            // 2 Southern camp, below the manor fields.
            new Vector2[]{
                new(578,635),new(652,609),new(727,627),new(801,611),new(844,638),
                new(919,626),new(971,641),new(931,679),new(917,755),new(863,779),
                new(824,821),new(734,842),new(678,821),new(659,769),new(626,739),
                new(615,684)
            },
            // 3 Eastern hills, west of the river watch.
            new Vector2[]{
                new(1036,354),new(1106,368),new(1163,338),new(1235,362),new(1281,333),
                new(1324,340),new(1306,399),new(1338,438),new(1326,498),new(1355,534),
                new(1349,585),new(1322,622),new(1255,605),new(1193,637),new(1102,622),
                new(1074,565),new(1001,533),new(1023,460),new(995,421)
            },
            // 4 Pine ridge encloses 13 and 19 on opposite sides of its tower.
            new Vector2[]{
                new(4,83),new(790,83),new(751,161),new(702,193),new(691,260),
                new(623,314),new(546,336),new(473,363),new(425,348),new(368,356),
                new(311,326),new(239,305),new(188,273),new(113,319),new(4,295)
            },
            // 5 Red plain, south of the northern ridge.
            new Vector2[]{
                new(4,376),new(112,354),new(195,373),new(240,344),new(311,326),
                new(330,369),new(334,412),new(302,474),new(324,512),new(312,547),
                new(340,612),new(268,637),new(178,599),new(124,620),new(75,612),
                new(4,638)
            },
            // 6 Wheat bend, including both the western and eastern plots.
            new Vector2[]{
                new(4,638),new(75,612),new(124,620),new(178,599),new(268,637),
                new(340,612),new(402,639),new(491,648),new(578,635),new(615,684),
                new(626,739),new(659,769),new(678,821),new(734,842),new(710,896),
                new(4,896)
            },
            // 7 Blue valley and its foothills.
            new Vector2[]{
                new(710,896),new(734,842),new(824,821),new(863,779),new(917,755),
                new(931,679),new(971,641),new(1023,658),new(1157,665),new(1237,648),
                new(1322,622),new(1398,635),new(1479,589),new(1535,619),new(1596,607),
                new(1596,896)
            },
            // 8 Silver ford, up to the watchtower in the east.
            new Vector2[]{
                new(1324,340),new(1381,381),new(1451,388),new(1533,365),new(1596,385),
                new(1596,607),new(1535,619),new(1479,589),new(1398,635),new(1322,622),
                new(1349,585),new(1355,534),new(1326,498),new(1338,438),new(1306,399)
            },
            // 9 The lake heights include both plots 18 and 22.
            new Vector2[]{
                new(960,83),new(1596,83),new(1596,311),new(1532,302),new(1463,339),
                new(1396,309),new(1324,340),new(1281,333),new(1235,362),new(1163,338),
                new(1106,368),new(1036,354),new(982,267),new(991,214),new(952,172)
            }
        };
    }
}
