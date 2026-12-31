#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    // Made by tools/unity/dressing/rules.ts. Do not edit.
    public static partial class Dressing
    {
        private static readonly string[] s_removed =
        {
            "planter@-4.7,-75.0",
            "planter@-4.7,-42.5",
            "planter@-4.7,-34.2",
            "planter@-26.3,-27.3",
            "planter@17.8,-27.3",
            "planter@-49.8,-6.3",
            "planter@-81.9,-6.3",
            "planter@-62.8,0.3",
            "planter@-57.4,0.3",
            "house@-21.7,-36.6",
            "crates@-17.8,-42.7",
            "m_clutter@-25.7,-42.7",
            "house@-30.1,-37.0",
            "house@-38.1,-36.6",
            "crates@-34.5,-42.7",
            "house@-47.0,-36.6",
            "barrel@-43.2,-42.7",
            "house@-55.7,-36.8",
            "barrel@-59.3,-42.7",
            "planter@-51.7,-33.3",
            "planter@-35.5,-33.3",
            "planter@47.6,-6.3",
            "planter@55.3,-6.3",
            "planter@82.0,-6.3",
            "planter@97.3,0.3",
            "planter@91.3,0.3",
            "house@20.8,-37.4",
            "house@28.8,-36.6",
            "house@36.5,-37.2",
            "sacks@33.9,-42.7",
            "m_clutter@39.2,-42.7",
            "house@44.9,-36.6",
            "barrel@40.7,-42.7",
            "planter@49.1,-42.7",
            "house@54.9,-37.4",
            "barrel@50.6,-42.7",
            "planter@46.4,-33.3",
            "planter@38.1,-33.3",
            "planter@-14.1,99.3",
            "planter@-12.6,99.3",
            "planter@-5.7,99.3",
            "planter@2.6,99.3",
            "planter@28.7,99.3",
            "planter@37.4,99.3",
            "planter@59.3,28.8",
            "planter@59.3,36.3",
            "planter@59.3,44.3",
            "planter@59.3,45.8",
            "planter@59.3,52.1",
            "planter@59.3,72.4",
            "planter@59.3,87.3",
            "laundry@-55.0,-3.0",
            "laundry@-72.0,-3.0",
            "laundry@-89.0,-3.0",
            "laundry@55.0,-3.0",
            "laundry@72.0,-3.0",
            "laundry@89.0,-3.0",
            "m_clutter@-4.7,-84.3",
            "m_clutter@-4.7,-73.5",
            "bench@4.7,-92.7",
            "m_clutter@4.7,-43.5",
            "crates@4.7,-42.0",
            "m_clutter@4.7,-35.7",
            "m_clutter@26.3,-27.3",
            "bench@-64.3,0.3",
            "barrel@-48.5,0.3",
            "m_clutter@-45.0,-33.3",
            "m_clutter@40.8,-6.3",
            "crates@74.2,0.3",
            "m_clutter@46.5,0.3",
            "house@-41.5,105.1",
            "woodpile@-45.3,99.3",
            "bench@10.2,99.3",
            "house@41.3,105.5",
            "grave@48.0,60.1",
            "barrel@4.4,-86.0",
            "crates@4.2,-43.0",
            "ruinwall@-292.6,-715.9",
            "ruinwall@-269.1,-1519.8",
            "ruinwall@29.3,-3385.5",
            "garland@0.0,-101.0",
            "garland@0.0,-80.0",
            "garland@0.0,-52.0",
            "garland@0.0,-33.0",
            "garland@47.0,-3.0",
            "garland@81.0,-3.0",
            "garland@-47.0,-3.0",
            "garland@-81.0,-3.0",
            "barrel@4.7,-99.3",
            "m_clutter@57.1,0.3",
            "crates@-64.0,0.1",
            "woodpile@4.7,-73.9",
            "barrel@63.2,0.3",
            "crates@64.0,0.1",
            "m_clutter@-70.2,0.3",
            "m_clutter@-89.3,0.3",
            "sacks@-87.8,0.3",
            "sacks@74.2,-6.3",
            "m_clutter@89.9,-6.3",
            "m_clutter@-57.3,-6.3",
            "sacks@-89.0,-6.3",
            "m_clutter@-90.5,-6.3",
            "banner@-26.3,7.4",
            "crates@-25.0,-10.0",
            "crates@-50.0,0.3",
            "sacks@4.7,-66.8",
        };

        private static IEnumerable<Placement> List()
        {
            yield return new Placement("coffins", -4.42, 24, -97.78136843997449, 3.141592653589793, 0.9, 27700307, new Sizes { ["n"] = 2 });
            yield return new Placement("coffins", -26.04, 24, -27.02, 1.5707963267948966, 0.9, 827622280, new Sizes { ["n"] = 2 });
            yield return new Placement("vigil", 26.58, 24, 4.8, -1.5707963267948966, 1, 787053769);
            yield return new Placement("coffins", 26.02, 24, 17.05, 0, 0.9, 973532499, new Sizes { ["n"] = 2 });
            yield return new Placement("vigil", -97.19, 24, 0.5799999999999992, 3.141592653589793, 1, 143332550);
            yield return new Placement("vigil", -51.806464818530856, 24, -33.58, 0, 1, 231464368);
            yield return new Placement("urn", -43.25964514177229, 24, -33.28, 0, 1, 635139585);
            yield return new Placement("vigil", -35.41305376567894, 24, -33.58, 0, 1, 51580488);
            yield return new Placement("vigil", 49.115414713118, 24, -6.58, 0, 1, 323479485);
            yield return new Placement("coffins", 80.32587814133727, 24, -6.02, 1.5707963267948966, 0.9, 329527910, new Sizes { ["n"] = 2 });
            yield return new Placement("urn", 40.96000000000001, 24, 0.28000000000000025, 3.141592653589793, 1, 526882557);
            yield return new Placement("vigil", 59.19, 24, -33.58, 0, 1, 64906477);
            yield return new Placement("vigil", 44.82267527967819, 24, -33.58, 0, 1, 432991580);
            yield return new Placement("urn", -28.497673946258953, 24, 99.28, 3.141592653589793, 1, 190565558);
            yield return new Placement("vigil", -26.727673946258953, 24, 99.58, 3.141592653589793, 1, 664046793);
            yield return new Placement("urn", -59.28, 24, 80.46704149487566, 1.5707963267948966, 1, 595246465);
            yield return new Placement("vigil", -59.58, 24, 69.06318040759345, 1.5707963267948966, 1, 862664356);
            yield return new Placement("vigil", -59.58, 24, 61.354587260336366, 1.5707963267948966, 1, 922369360);
            yield return new Placement("urn", -59.28, 24, 36.928030130442494, 1.5707963267948966, 1, 494427905);
            yield return new Placement("coffins", 59.019999999999996, 24, 28.959999999999997, 0, 0.9, 907652241, new Sizes { ["n"] = 2 });
            yield return new Placement("urn", 59.28, 24, 38.00586642762539, -1.5707963267948966, 1, 994981783);
            yield return new Placement("vigil", 59.58, 24, 78.4505996630325, -1.5707963267948966, 1, 755789553);
            yield return new Placement("barricade", -3.3, 24, -105.5, 0.12, 1, 963534636, new Sizes { ["w"] = 2.5 });
            yield return new Placement("statue", 3.05, 24, -92.6, -1.5707963267948966, 1, 508714024, new Sizes { ["pose"] = 3 });
            yield return new Placement("vigil", 2.55, 24, -90.9, -1.5707963267948966, 1, 78665736);
            yield return new Placement("censer", -2.95, 24, -85.6, 0, 1, 395741104);
            yield return new Placement("vigil", 2.6, 24, -75.5, -1.5707963267948966, 1, 542671934);
            yield return new Placement("cage", -3.1, 24, -49.6, 2.2, 1.1, 650241239);
            yield return new Placement("vigil", -2.5, 24, -43.8, 1.5707963267948966, 1, 464121771);
            yield return new Placement("chainrow", -3, 24, -47.4, 1.5707963267948966, 1, 921491253, new Sizes { ["len"] = 2 });
            yield return new Placement("statue", 3.9799076965969338, 24, 6.608347138117383, 3.5342917352885173, 1, 47362771, new Sizes { ["pose"] = 0 });
            yield return new Placement("chainrow", 6.802367235014586, 24, 3.8023672350145867, 0.7853981633974483, 1, 751243029, new Sizes { ["len"] = 5.6 });
            yield return new Placement("urn", 9.608347138117383, 24, 0.9799076965969347, 1.1780972450961724, 1.1, 873812283);
            yield return new Placement("statue", 9.608347138117383, 24, -6.979907696596934, 5.105088062083414, 1, 5563951, new Sizes { ["pose"] = 2 });
            yield return new Placement("chainrow", 6.802367235014587, 24, -9.802367235014586, 2.356194490192345, 1, 880632364, new Sizes { ["len"] = 5.6 });
            yield return new Placement("urn", 3.979907696596935, 24, -12.608347138117383, 2.748893571891069, 1.1, 923016718);
            yield return new Placement("statue", -3.979907696596933, 24, -12.608347138117384, 6.675884388878311, 1, 540577446, new Sizes { ["pose"] = 3 });
            yield return new Placement("statue", -9.60834713811738, 24, 0.979907696596936, 8.246680715673207, 1, 256828049, new Sizes { ["pose"] = 1 });
            yield return new Placement("chainrow", -6.802367235014581, 24, 3.802367235014591, 5.497787143782139, 1, 403582736, new Sizes { ["len"] = 5.6 });
            yield return new Placement("urn", -3.9799076965969404, 24, 6.608347138117381, 5.890486225480862, 1.1, 956749576);
            yield return new Placement("vigil", 1.7978457697657613, 24, 0.29093460708889785, 0.5, 1, 628057259);
            yield return new Placement("vigil", 3.685455376167532, 24, -3.6927616258698466, 1.7566, 1, 212697167);
            yield return new Placement("vigil", 0.48015072148758825, 24, -6.719133673942757, 3.0132, 1, 506858463);
            yield return new Placement("vigil", -3.388672062524782, 24, -4.606051572230493, 4.2698, 1, 15142498);
            yield return new Placement("vigil", -2.574704115990227, 24, -0.2735740033694323, 5.5264, 1, 68294306);
            yield return new Placement("terrace", -18.4, 24, 20.8, 0, 1, 664476714, new Sizes { ["w"] = 6, ["d"] = 3, ["h"] = 0.8 });
            yield return new Placement("dead", -18.4, 24.75, 20.8, 0.1384446113370359, 0.7, 77678508);
            yield return new Placement("terrace", 17.6, 24, 21, 0, 1, 723397448, new Sizes { ["w"] = 6, ["d"] = 3, ["h"] = 0.72 });
            yield return new Placement("dead", 17.6, 24.669999999999998, 21, 4.30762215424329, 0.76, 10572803);
            yield return new Placement("terrace", -23, 24, -2.6, 1.5707963267948966, 1, 810429011, new Sizes { ["w"] = 6, ["d"] = 2.4, ["h"] = 0.6 });
            yield return new Placement("dead", -23, 24.55, -2.6, 5.23961847089231, 0.7, 576407961);
            yield return new Placement("wheelpole", 8.6, 24, -21.4, 0, 1, 174724622);
            yield return new Placement("notice", -12.9, 24, -11.6, 0.8, 1, 929206396);
            yield return new Placement("bed", -13, 24, -23.8, 0.05, 1, 189819544, new Sizes { ["w"] = 3.4, ["d"] = 1.4 });
            yield return new Placement("statue", -4.6, 24, -23.6, 0.5, 1, 371652989, new Sizes { ["pose"] = 4 });
            yield return new Placement("bier", -21.299999999999997, 24, 6.4, -0.009999999999999995, 1, 36564977);
            yield return new Placement("bier", -19.2, 24, 6.4, -0.06999999999999999, 1, 318510034);
            yield return new Placement("kneeler", -21.3, 24, 9.4, 3.141592653589793, 1, 297597148);
            yield return new Placement("brazier", 20.4, 24, 1.4, 0, 1, 835401054);
            yield return new Placement("coffins", 23.6, 24, 0.4, 0.5, 1, 107469409, new Sizes { ["n"] = 3 });
            yield return new Placement("barricade", 18.6, 24, 4.6, 0.9, 1, 806413831, new Sizes { ["w"] = 2.5 });
            yield return new Placement("rail", -10.6, 24, 20.4, 0, 1, 495356507, new Sizes { ["len"] = 6 });
            yield return new Placement("urn", -7, 24, 19.2, 0, 1, 301531932);
            yield return new Placement("vigil", -6.9, 24, 23.6, 3.141592653589793, 1, 111432831);
            yield return new Placement("bed", -10.6, 24, 22.6, 0, 1, 110899843, new Sizes { ["w"] = 5, ["d"] = 1.4 });
            yield return new Placement("rail", 10.6, 24, 20.4, 0, 1, 372442037, new Sizes { ["len"] = 6 });
            yield return new Placement("urn", 7, 24, 19.2, 0, 1, 729038096);
            yield return new Placement("vigil", 6.9, 24, 23.6, 3.141592653589793, 1, 324246610);
            yield return new Placement("bed", 10.6, 24, 22.6, 0, 1, 339446445, new Sizes { ["w"] = 5, ["d"] = 1.4 });
            yield return new Placement("bier", -8.8, 24.045, 37, 0.16931522623635828, 1, 676103337);
            yield return new Placement("coffins", -8.8, 24.045, 43, 0.2287743684835732, 1, 761554156, new Sizes { ["n"] = 3 });
            yield return new Placement("kneeler", -9.3, 24.045, 49, 1.5707963267948966, 1, 770825519);
            yield return new Placement("coffins", -8.8, 24.045, 55, 0.24044365428853778, 1, 573283871, new Sizes { ["n"] = 3 });
            yield return new Placement("bier", -8.8, 24.045, 61, 0.10209788598585874, 1, 544641802);
            yield return new Placement("kneeler", -9.3, 24.045, 67, 1.5707963267948966, 1, 357497473);
            yield return new Placement("bier", -8.8, 24.045, 73, 0.10961479099933058, 1, 558252590);
            yield return new Placement("bier", 8.8, 24.045, 37, 0.19278163388371466, 1, 132371353);
            yield return new Placement("coffins", 8.8, 24.045, 43, 0.04064060328528285, 1, 822397447, new Sizes { ["n"] = 3 });
            yield return new Placement("kneeler", 9.3, 24.045, 49, -1.5707963267948966, 1, 444652542);
            yield return new Placement("coffins", 8.8, 24.045, 55, 0.25414646258577706, 1, 955195677, new Sizes { ["n"] = 3 });
            yield return new Placement("bier", 8.8, 24.045, 61, 0.16683092799503355, 1, 698479386);
            yield return new Placement("kneeler", 9.3, 24.045, 67, -1.5707963267948966, 1, 519532571);
            yield return new Placement("bier", 8.8, 24.045, 73, 0.2055037738988176, 1, 511419492);
            yield return new Placement("terrace", -102.6, 24, -3, 1.5707963267948966, 1, 49766257, new Sizes { ["w"] = 5, ["d"] = 2.6, ["h"] = 0.8 });
            yield return new Placement("dead", -102.6, 24.75, -3, 4.150213590357453, 0.8, 940982552);
            yield return new Placement("statue", -100, 24, -3, 1.5707963267948966, 1.15, 972511460, new Sizes { ["pose"] = 0 });
            yield return new Placement("vigil", -99, 24, -0.9, 1.5707963267948966, 1, 986247673);
            yield return new Placement("terrace", 102.6, 24, -3, 1.5707963267948966, 1, 837888985, new Sizes { ["w"] = 5, ["d"] = 2.6, ["h"] = 0.8 });
            yield return new Placement("dead", 102.6, 24.75, -3, 5.3267428376711905, 0.8, 6335107);
            yield return new Placement("statue", 100, 24, -3, -1.5707963267948966, 1.15, 388210875, new Sizes { ["pose"] = 3 });
            yield return new Placement("vigil", 99, 24, -0.9, -1.5707963267948966, 1, 390201720);
            yield return new Placement("statue", 36.5, 24, 50.6, 3.141592653589793, 1.35, 50383841, new Sizes { ["pose"] = 3 });
            yield return new Placement("bed", 32.322429230902344, 24, 43.828500086208805, 0, 1, 265358441, new Sizes { ["w"] = 0.9, ["d"] = 1.5 });
            yield return new Placement("kneeler", 27.935817419551313, 24, 34.644178240094334, 0, 0.6, 8138613);
            yield return new Placement("bed", 53.9230404663831, 24, 49.1862083079759, 0, 1, 436177595, new Sizes { ["w"] = 0.9, ["d"] = 1.5 });
            yield return new Placement("bed", 51.15565911959857, 24, 72.41252348083071, 0, 1, 164807329, new Sizes { ["w"] = 0.9, ["d"] = 1.5 });
            yield return new Placement("bed", 35.669299928471446, 24, 34.86974574346095, 0, 1, 691524873, new Sizes { ["w"] = 0.9, ["d"] = 1.5 });
            yield return new Placement("kneeler", 37.09165006270632, 24, 64.28328632190824, 0, 0.6, 867873028);
            yield return new Placement("bed", 38.240531420800835, 24, 39.74693907238543, 0, 1, 794141020, new Sizes { ["w"] = 0.9, ["d"] = 1.5 });
            yield return new Placement("kneeler", 39.361835290677845, 24, 60.606728522339836, 0, 0.6, 147362693);
            yield return new Placement("statue", 30.778314106632024, 24, 50.12999468203634, -0.14146591546013954, 0.8, 314487393, new Sizes { ["pose"] = 0 });
            yield return new Placement("statue", 45.062589953653514, 24, 64.1236413740553, -0.010922646336257447, 0.8, 702444457, new Sizes { ["pose"] = 2 });
            yield return new Placement("bed", 34.788178062066436, 24, 63.340799358673394, 0, 1, 12623094, new Sizes { ["w"] = 0.9, ["d"] = 1.5 });
            yield return new Placement("kneeler", 47.662389633245766, 24, 43.50972371152602, 0, 0.6, 492983984);
            yield return new Placement("statue", 48.750286645721644, 24, 65.00632226048037, -0.044845320098102104, 0.8, 453046556, new Sizes { ["pose"] = 3 });
            yield return new Placement("statue", 30.32568224798888, 24, 43.320494167972356, 0.04505426464602352, 0.8, 214848839, new Sizes { ["pose"] = 3 });
            yield return new Placement("statue", 49.40631852345541, 24, 48.63793249800801, 0.09433370316401124, 0.8, 441262348, new Sizes { ["pose"] = 2 });
            yield return new Placement("kneeler", 28.12233170354739, 24, 41.9064819032792, 0, 0.6, 290924211);
            yield return new Placement("bed", 26.85543255507946, 24, 43.80468079820275, 0, 1, 239803724, new Sizes { ["w"] = 0.9, ["d"] = 1.5 });
            yield return new Placement("kneeler", 25.509127139579505, 24, 51.8134696749039, 0, 0.6, 285598998);
            yield return new Placement("crosses", 24.88486074125394, 24, -93.3543662042357, 0.013514087721705426, 1, 575353591, new Sizes { ["n"] = 4 });
            yield return new Placement("dead", 24.602748855017126, 24, -87.77961904136464, 5.563016285654157, 0.7791056110523641, 444246788);
            yield return new Placement("crosses", 24.957872084155678, 24, -80.33232005313039, -0.03594459383748472, 1, 668955553, new Sizes { ["n"] = 3 });
            yield return new Placement("crosses", 24.71031454540789, 24, -73.26712004384026, -0.13290687357075512, 1, 224825126, new Sizes { ["n"] = 3 });
            yield return new Placement("crosses", 25.334276427328586, 24, -67.7525680867955, 0.05458679313305764, 1, 153898138, new Sizes { ["n"] = 4 });
            yield return new Placement("deadcart", 25.054784429538994, 24, -61.14651316576637, 2.0886516608297825, 1, 333553319, new Sizes { ["n"] = 4 });
            yield return new Placement("crosses", 25.091299766581507, 24, -53.97172159682959, -0.08047290954273194, 1, 62261656, new Sizes { ["n"] = 3 });
            yield return new Placement("crosses", 31.48228229014203, 24, -93.45142915975302, -0.026787659805268052, 1, 999269859, new Sizes { ["n"] = 3 });
            yield return new Placement("crosses", 30.9869101472199, 24, -86.85515154483728, 0.09170929002575576, 1, 40933653, new Sizes { ["n"] = 4 });
            yield return new Placement("coffins", 31.01339666005224, 24, -80.0079241850879, 2.2030886330176145, 1, 291674727, new Sizes { ["n"] = 2 });
            yield return new Placement("crosses", 30.863728154823185, 24, -73.88802073104307, -0.037261773529462514, 1, 618324983, new Sizes { ["n"] = 3 });
            yield return new Placement("crosses", 30.7417132653296, 24, -67.66929979682901, -0.08122736639343202, 1, 462009674, new Sizes { ["n"] = 3 });
            yield return new Placement("crosses", 31.39663419611752, 24, -60.01028252267279, 0.08579588066786528, 1, 548068566, new Sizes { ["n"] = 3 });
            yield return new Placement("crosses", 31.052246648259462, 24, -53.77370840935036, -0.10038868237752467, 1, 281098711, new Sizes { ["n"] = 3 });
            yield return new Placement("crosses", 37.88403675872833, 24, -93.72011311440728, -0.021334258653223526, 1, 48586053, new Sizes { ["n"] = 4 });
            yield return new Placement("crosses", 37.07717369040474, 24, -87.48586313482373, -0.04427681418601423, 1, 236316742, new Sizes { ["n"] = 4 });
            yield return new Placement("crosses", 37.59319274462759, 24, -80.41228081546723, -0.12008962004911154, 1, 933189141, new Sizes { ["n"] = 3 });
            yield return new Placement("deadcart", 38.128396990336476, 24, -73.55058091641405, 2.5898750256747007, 1, 225069241, new Sizes { ["n"] = 4 });
            yield return new Placement("crosses", 37.48910639090464, 24, -67.29183254763484, -0.0060797687619924545, 1, 777723736, new Sizes { ["n"] = 3 });
            yield return new Placement("crosses", 37.463973476644604, 24, -53.47562768016942, 0.02424277109093964, 1, 519145892, new Sizes { ["n"] = 4 });
            yield return new Placement("deadcart", 43.80257091419771, 24, -87.37410477753728, 1.9212201931513846, 1, 96154595, new Sizes { ["n"] = 4 });
            yield return new Placement("crosses", 44.281293696165086, 24, -66.62080210247078, 0.09356688517145811, 1, 900189197, new Sizes { ["n"] = 4 });
            yield return new Placement("coffins", 43.54727614317089, 24, -60.742589578730986, 1.647995951352641, 1, 662406667, new Sizes { ["n"] = 2 });
            yield return new Placement("crosses", 43.5950220502913, 24, -53.580030013108626, 0.0757476445287466, 1, 574126053, new Sizes { ["n"] = 3 });
            yield return new Placement("crosses", 50.04816700797528, 24, -87.64074183413759, -0.07353336999658495, 1, 243191685, new Sizes { ["n"] = 4 });
            yield return new Placement("cairn", 50.468103629443796, 24, -80.05958084748126, 5.512893606908619, 0.8, 371912504);
            yield return new Placement("crosses", 50.54636034192518, 24, -73.40284988041968, 0.0413556813960895, 1, 45396595, new Sizes { ["n"] = 3 });
            yield return new Placement("crosses", 50.286481915693734, 24, -60.86007338245399, -0.057882263255305585, 1, 912215767, new Sizes { ["n"] = 4 });
            yield return new Placement("crosses", 49.63095180187375, 24, -54.15024895840324, -0.007832634611986578, 1, 624731473, new Sizes { ["n"] = 4 });
            yield return new Placement("dead", 56.38811520151794, 24, -80.50843027690425, 5.9583591925911605, 0.8146134828799404, 292636262);
            yield return new Placement("deadcart", 56.683141083735975, 24, -66.99003040399403, 5.180035850498825, 1, 651354136, new Sizes { ["n"] = 4 });
            yield return new Placement("dead", 56.443689891695975, 24, -60.01125659761019, 1.000349946320057, 0.850370486441534, 990100401);
            yield return new Placement("crosses", 56.07617979077622, 24, -54.16500870981253, 0.04901240235194565, 1, 62887367, new Sizes { ["n"] = 3 });
            yield return new Placement("fallen", 43.9, 24, -73.9, 0.6, 1, 315014548);
            yield return new Placement("yardgate", 40, 24, -47, 0, 1, 760558815, new Sizes { ["w"] = 2.8 });
            yield return new Placement("yardgate", -40, 24, -47, 0, 1, 89330273, new Sizes { ["w"] = 2.8 });
            yield return new Placement("rail", 29.5, 24, -47, 0, 1, 432669928, new Sizes { ["len"] = 5.4 });
            yield return new Placement("rail", 23.8, 24, -47, 0, 1, 333369386, new Sizes { ["len"] = 5.4 });
            yield return new Placement("rail", 50.5, 24, -47, 0, 1, 25618518, new Sizes { ["len"] = 5.4 });
            yield return new Placement("rail", 56.2, 24, -47, 0, 1, 685573001, new Sizes { ["len"] = 5.4 });
            yield return new Placement("rail", -50.5, 24, -47, 0, 1, 75676772, new Sizes { ["len"] = 5.4 });
            yield return new Placement("rail", -56.2, 24, -47, 0, 1, 941718954, new Sizes { ["len"] = 5.4 });
            yield return new Placement("rail", -29.5, 24, -47, 0, 1, 862100176, new Sizes { ["len"] = 5.4 });
            yield return new Placement("rail", -23.8, 24, -47, 0, 1, 382505159, new Sizes { ["len"] = 5.4 });
            yield return new Placement("terrace", -27, 24, -90, 0, 1, 743496070, new Sizes { ["w"] = 6, ["d"] = 3, ["h"] = 0.65 });
            yield return new Placement("dead", -27, 24.599999999999998, -90, 4.879212854895741, 0.7, 713613525);
            yield return new Placement("terrace", -27, 24, -79.2, 0, 1, 73597223, new Sizes { ["w"] = 6, ["d"] = 3, ["h"] = 0.8 });
            yield return new Placement("lowwall", -27, 24, -68.4, 0, 1, 536224966, new Sizes { ["len"] = 5.6 });
            yield return new Placement("dead", -24.6, 24, -66.4, 1.8470727014355361, 0.8465142997447401, 543384647);
            yield return new Placement("terrace", -27, 24, -57.599999999999994, 0, 1, 730153519, new Sizes { ["w"] = 6, ["d"] = 3, ["h"] = 0.65 });
            yield return new Placement("terrace", -35.6, 24, -90, 0, 1, 503152152, new Sizes { ["w"] = 6, ["d"] = 3, ["h"] = 0.65 });
            yield return new Placement("lowwall", -35.6, 24, -79.2, 1.5707963267948966, 1, 467523076, new Sizes { ["len"] = 5.6 });
            yield return new Placement("dead", -33.2, 24, -77.2, 2.7331733987666667, 0.8346095201559365, 432073676);
            yield return new Placement("terrace", -35.6, 24, -68.4, 0, 1, 1187634, new Sizes { ["w"] = 6, ["d"] = 3, ["h"] = 0.8 });
            yield return new Placement("terrace", -35.6, 24, -57.599999999999994, 0, 1, 720608329, new Sizes { ["w"] = 6, ["d"] = 3, ["h"] = 0.8 });
            yield return new Placement("lowwall", -44.2, 24, -90, 0, 1, 990838949, new Sizes { ["len"] = 5.6 });
            yield return new Placement("dead", -41.800000000000004, 24, -88, 2.942424561828375, 0.9604271515854634, 982228564);
            yield return new Placement("terrace", -44.2, 24, -79.2, 0, 1, 549166212, new Sizes { ["w"] = 6, ["d"] = 3, ["h"] = 0.5 });
            yield return new Placement("terrace", -44.2, 24, -68.4, 0, 1, 838799679, new Sizes { ["w"] = 6, ["d"] = 3, ["h"] = 0.8 });
            yield return new Placement("dead", -44.2, 24.75, -68.4, 0.6434001820161939, 0.7, 263970042);
            yield return new Placement("lowwall", -44.2, 24, -57.599999999999994, 1.5707963267948966, 1, 422712497, new Sizes { ["len"] = 5.6 });
            yield return new Placement("dead", -41.800000000000004, 24, -55.599999999999994, 0.43497440591454506, 0.9928531222976744, 980715246);
            yield return new Placement("terrace", -52.8, 24, -79.2, 0, 1, 56662696, new Sizes { ["w"] = 6, ["d"] = 3, ["h"] = 0.65 });
            yield return new Placement("lowwall", -52.8, 24, -68.4, 0, 1, 756193834, new Sizes { ["len"] = 5.6 });
            yield return new Placement("dead", -50.4, 24, -66.4, 0.7985378773882985, 0.9244495662860572, 230382277);
            yield return new Placement("terrace", -52.8, 24, -57.599999999999994, 0, 1, 451968749, new Sizes { ["w"] = 6, ["d"] = 3, ["h"] = 0.65 });
            yield return new Placement("dead", -52.8, 24.599999999999998, -57.599999999999994, 2.123085509520024, 0.7, 604434803);
            yield return new Placement("cistern", -40, 24, -73.6, 0, 1, 343354835);
            yield return new Placement("statue", -31.4, 24, -84.4, 0.6, 1, 302796452, new Sizes { ["pose"] = 1 });
            yield return new Placement("statue", -48.6, 24, -63, 2.4, 1, 843600982, new Sizes { ["pose"] = 4 });
            yield return new Placement("cistern", -38, 24, 54, 0, 1, 358621514);
            yield return new Placement("terrace", -46.2, 24, 54, 1.5707963267948966, 1, 262307694, new Sizes { ["w"] = 6, ["d"] = 2.4, ["h"] = 0.66 });
            yield return new Placement("terrace", -29.8, 24, 54, 1.5707963267948966, 1, 354911365, new Sizes { ["w"] = 6, ["d"] = 2.4, ["h"] = 0.66 });
            yield return new Placement("terrace", -38, 24, 62.2, 0, 1, 325812603, new Sizes { ["w"] = 6, ["d"] = 2.4, ["h"] = 0.66 });
            yield return new Placement("terrace", -38, 24, 44.8, 0, 1, 219684593, new Sizes { ["w"] = 6, ["d"] = 2.4, ["h"] = 0.66 });
            yield return new Placement("dead", -45.6, 24, 61.6, 5.175530845765024, 0.85, 489258690);
            yield return new Placement("dead", -30.4, 24, 61.6, 4.527266771066934, 0.85, 110636316);
            yield return new Placement("dead", -45.6, 24, 46.4, 4.538894085679203, 0.85, 209562439);
            yield return new Placement("dead", -30.4, 24, 46.4, 2.640440897550434, 0.85, 789500755);
            yield return new Placement("statue", -38, 24, 73, 3.141592653589793, 1.2, 229300624, new Sizes { ["pose"] = 2 });
            yield return new Placement("obelisk", -38, 24, 36.4, 0, 1, 662707274);
            yield return new Placement("fallen", -28, 24, 68, 0.7, 1, 726915290);
            yield return new Placement("rail", -51.8, 24, 31, 0, 1, 848733006, new Sizes { ["len"] = 5.4 });
            yield return new Placement("rail", -45.4, 24, 31, 0, 1, 651736774, new Sizes { ["len"] = 5.4 });
            yield return new Placement("rail", -39, 24, 31, 0, 1, 598920929, new Sizes { ["len"] = 5.4 });
            yield return new Placement("rail", -32.599999999999994, 24, 31, 0, 1, 537267781, new Sizes { ["len"] = 5.4 });
            yield return new Placement("rail", -26.199999999999996, 24, 31, 0, 1, 722233944, new Sizes { ["len"] = 5.4 });
            yield return new Placement("lychlamp", -2.0030756287000937, 24.147228206537495, -209.4525372222263, -1.1979362101881987, 1, 940372735);
            yield return new Placement("crosses", -3.22787642397958, 24.115257970385482, -214.904858917082, -1.0481922174557754, 1, 121028448, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -2.703781160098842, 24.114057339284276, -213.9950104932345, -1.0481922174557754, 1, 121036367, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -2.179685896218104, 24.115089443645573, -213.085162069387, -1.0481922174557754, 1, 121044286, new Sizes { ["n"] = 1 });
            yield return new Placement("shrine", -7.328898296431808, 24.55499838100327, -228.08940809990983, -1.2680969736659915, 0.86, 636653860);
            yield return new Placement("lowwall", -21.989398808303875, 24.739126784906823, -236.5427685932544, 1.8756131851688802, 1, 873531530, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", -24.20535299150707, 24.78174872510947, -241.4278369865733, 1.9516156029692184, 0.9, 747864621, new Sizes { ["pose"] = 1 });
            yield return new Placement("statue", -16.60031021517374, 24.958425836327653, -250.89180341437182, -0.9494729064620173, 1, 660117114, new Sizes { ["pose"] = 0 });
            yield return new Placement("lowwall", -18.83345659016582, 25.088676677261127, -254.81798050940196, -1.1159139946805217, 1, 227341047, new Sizes { ["len"] = 4 });
            yield return new Placement("wheelpole", -30.862817958847053, 25.32481553909874, -256.70569780485516, 1.998992980419316, 1, 817559175);
            yield return new Placement("barricade", -32.17829008572536, 25.34482360032183, -260.00913115553635, 1.8495682722169962, 1, 690460646, new Sizes { ["w"] = 2.5 });
            yield return new Placement("lychlamp", -31.387679558664928, 25.82677197675305, -279.3755262628997, -0.791438633088188, 1, 100521706);
            yield return new Placement("crosses", -32.897912034902134, 25.97130285002132, -284.913072571479, -1.201074861166149, 1, 245150773, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -32.51848851553564, 25.922055687772215, -283.93402313812464, -1.201074861166149, 1, 245158692, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -32.13906499616914, 25.875432600323293, -282.9549737047703, -1.201074861166149, 1, 245166611, new Sizes { ["n"] = 1 });
            yield return new Placement("gibbet", -45.649032265480784, 26.405047285800162, -284.87928757659165, 2.0321329766810106, 1, 407813682);
            yield return new Placement("fallen", -44.57075851831676, 27.00636193721572, -305.93340594764607, -2.365832070059138, 1, 261833692);
            yield return new Placement("lowwall", -57.44485979733906, 27.55509809115091, -322.3280664347067, -0.9625052527755171, 1, 79260207, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", -60.70613422627197, 27.71883407173023, -326.8670255500324, -0.7545162356211056, 0.9, 103371751, new Sizes { ["pose"] = 4 });
            yield return new Placement("statue", -66.96416241988503, 28.075190661845827, -335.04900026269246, -0.5759494503235072, 1, 304857705, new Sizes { ["pose"] = 0 });
            yield return new Placement("lowwall", -70.45788343486947, 28.150749493000482, -338.0062550725368, -0.906220016640848, 1, 860174362, new Sizes { ["len"] = 4 });
            yield return new Placement("lychlamp", -81.31484863935772, 28.517910677285432, -347.6790070882131, -0.6651209570510606, 1, 670460273);
            yield return new Placement("crosses", -84.50885344341141, 28.66746322005025, -352.5423374671601, -0.8752134032121242, 1, 346410466, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -83.83597874372546, 28.616439734818588, -351.73627317783667, -0.8752134032121242, 1, 346418385, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -83.16310404403951, 28.568494569768905, -350.9302088885132, -0.8752134032121242, 1, 346426304, new Sizes { ["n"] = 1 });
            yield return new Placement("statue", -98.36613672011043, 28.88898748616076, -350.05460910386233, 2.759224507351381, 1, 53268120, new Sizes { ["pose"] = 2 });
            yield return new Placement("lowwall", -101.79700091117742, 29.116064267964926, -352.7089170716274, 2.5242329614453576, 1, 615285436, new Sizes { ["len"] = 4 });
            yield return new Placement("wheelpole", -110.50093561846344, 29.51775057674345, -358.5633950394825, 2.5068600253866427, 1, 522877301);
            yield return new Placement("barricade", -113.02212688855312, 29.434122953872297, -361.13999729398193, 2.3635491770965813, 1, 176087411, new Sizes { ["w"] = 2.5 });
            yield return new Placement("shrine", -115.49033903027919, 29.750241358469182, -375.904528622629, -0.5792218759843506, 0.86, 669854116);
            yield return new Placement("shrine", -131.98311436130686, 29.949501666832955, -387.1675410049093, -0.6927966221981756, 0.86, 375903722);
            yield return new Placement("lychlamp", -147.0209783456664, 29.810303391004155, -385.32807084169076, 2.631934147132446, 1, 127266183);
            yield return new Placement("statue", -153.31503911594422, 29.832832650303956, -401.0370826649716, -0.381782050877609, 1, 807507318, new Sizes { ["pose"] = 4 });
            yield return new Placement("lowwall", -157.0699032431314, 29.91498476454215, -403.3125014367352, -0.5542149894997617, 1, 66576925, new Sizes { ["len"] = 4 });
            yield return new Placement("cairn", -168.47836610090616, 29.819039974802745, -412.13560074506177, -0.6231913086389118, 1, 9935286);
            yield return new Placement("gibbet", -187.61109139971865, 29.891791243507377, -426.12281537940635, -0.3838259279975059, 1, 718299692);
            yield return new Placement("cairn", -206.95950579743334, 29.79641516222867, -428.3342222141567, 2.527500179399485, 1, 918352704);
            yield return new Placement("lychlamp", -215.11236205944647, 30.107174058643064, -449.0283991148871, -0.7008738053031718, 1, 465394535);
            yield return new Placement("gibbet", -230.79660871874384, 30.497334402871182, -451.9105425658077, 2.0758710205176816, 1, 942704549);
            yield return new Placement("cairn", -241.507562242126, 30.754660329369536, -466.73465703129625, 1.9588054075369403, 1, 363299883);
            yield return new Placement("gibbet", -239.35700300400194, 31.21351138021834, -482.9475071388856, -1.3328279035344504, 1, 639695855);
            yield return new Placement("wheelpole", -248.68792190303003, 31.711782459024974, -497.24115512752235, -1.0168484087706067, 1, 191768216);
            yield return new Placement("barricade", -251.03532469467655, 31.63844612274502, -500.0221997010223, -0.968260887998442, 1, 509487810, new Sizes { ["w"] = 2.5 });
            yield return new Placement("lychlamp", -259.0627809018118, 31.894272364289165, -512.238153007295, -0.8362056513633997, 1, 160864465);
            yield return new Placement("crosses", -261.19400717439754, 31.902397777580497, -517.3443066865028, -1.2002289366851229, 1, 425564570, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -260.8137555890015, 31.887695524561853, -516.365578567052, -1.2002289366851229, 1, 425572489, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -260.4335040036055, 31.870919085363727, -515.3868504476012, -1.2002289366851229, 1, 425580408, new Sizes { ["n"] = 1 });
            yield return new Placement("statue", -272.84899366697664, 32.14050206501348, -540.8964550995028, -1.0297746409644601, 1, 980956858, new Sizes { ["pose"] = 4 });
            yield return new Placement("lowwall", -274.907874612688, 32.16122981393227, -544.7248761801285, -1.1072527433119017, 1, 155310039, new Sizes { ["len"] = 4 });
            yield return new Placement("gibbet", -290.4426996153816, 31.98932272118948, -554.1982321542434, 1.6085214454066354, 1, 45409308);
            yield return new Placement("fallen", -296.48682015964727, 31.495341699857807, -568.9758718916183, 3.4745868580141535, 1, 45816127);
            yield return new Placement("lychlamp", -298.50936900159036, 30.947086636631287, -582.1605488775363, 1.7468297802758963, 1, 130347947);
            yield return new Placement("crosses", -300.15652335462323, 30.74271805983094, -585.3852321415603, 1.731881398189894, 1, 614095851, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -300.3249321455588, 30.701096268242498, -586.421638663701, 1.731881398189894, 1, 614103770, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -300.4933409364944, 30.663086292327414, -587.4580451858416, 1.731881398189894, 1, 614111689, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -302.63725252217586, 30.40502778107968, -594.4128729518552, 1.8180099018399465, 1, 803617366, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -302.8941908827589, 30.372610886954206, -595.4309508854443, 1.8180099018399465, 1, 803625285, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -303.1511292433419, 30.33814845959394, -596.4490288190333, 1.8180099018399465, 1, 803633204, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -303.40806760392496, 30.304154871397724, -597.4671067526224, 1.8180099018399465, 1, 803641123, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -294.3208100182615, 29.200571074313814, -631.1992390206732, -1.7620428322856612, 1, 563590974, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -294.5203969809503, 29.203401867984955, -630.1683825591206, -1.7620428322856612, 1, 563598893, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -294.719983943639, 29.20832404854069, -629.1375260975681, -1.7620428322856612, 1, 563606812, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -294.9195709063278, 29.21685470370697, -628.1066696360155, -1.7620428322856612, 1, 563614731, new Sizes { ["n"] = 1 });
            yield return new Placement("lychlamp", -291.5431152543817, 28.416325865373455, -659.8703010168292, -1.7493836156319638, 1, 954450287);
            yield return new Placement("crosses", -289.6709131798984, 28.279418594040276, -664.8651988885655, -1.7320108746475054, 1, 557681892, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -289.8394561596671, 28.29089413445168, -663.8288141800857, -1.7320108746475054, 1, 557689811, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -290.00799913943587, 28.30328282420616, -662.7924294716059, -1.7320108746475054, 1, 557697730, new Sizes { ["n"] = 1 });
            yield return new Placement("wheelpole", -295.36766402973177, 28.5126240671238, -678.80831880829, 1.1881881100662368, 1, 546854020);
            yield return new Placement("barricade", -293.47888696648613, 28.348431988536348, -682.039480392686, 1.2445275144142585, 1, 389751665, new Sizes { ["w"] = 2.5 });
            yield return new Placement("gibbet", -278.36756288687894, 28.532336766384688, -689.4757035395143, -2.034010517711734, 1, 6059142);
            yield return new Placement("cairn", -278.8774805841935, 28.556597230023396, -710.066751983519, 1.279340503757437, 1, 674195254);
            yield return new Placement("fallen", -262.57206010156744, 29.055515921832367, -715.2492407269775, -0.5231525536753787, 1, 935892966);
            yield return new Placement("lychlamp", -253.2498430689662, 29.536979379736703, -731.5024271482392, -2.0049025152764486, 1, 645864680);
            yield return new Placement("statue", -241.410948216159, 30.31301716400601, -744.064895615351, -2.2523793270034993, 1, 714409383, new Sizes { ["pose"] = 0 });
            yield return new Placement("lowwall", -239.02539905818534, 30.482180641245765, -747.7265660050547, -2.2298425248727307, 1, 740826811, new Sizes { ["len"] = 4 });
            yield return new Placement("wheelpole", -229.50194043671092, 31.233839627391447, -757.3106297478718, -2.334792316791577, 1, 500858580);
            yield return new Placement("barricade", -227.4210439530416, 31.244526756187085, -760.3025670918787, -2.054955314766086, 1, 423560725, new Sizes { ["w"] = 2.5 });
            yield return new Placement("cairn", -218.02125728992027, 31.787922930729025, -769.163044514047, -2.6733982023594858, 1, 873134319);
            yield return new Placement("gibbet", -203.5204527962953, 32.85378851625513, -781.9578407425416, -2.4013284114947706, 1, 702407396);
            yield return new Placement("lychlamp", -197.53601440066876, 33.39146586447417, -799.6411714636452, 0.950779709748137, 1, 192155125);
            yield return new Placement("crosses", -195.25238225292952, 33.47897651680591, -802.4395167736341, 0.7715689324116082, 1, 961997030, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -194.49972377572846, 33.53140958830082, -803.1716405450671, 0.7715689324116082, 1, 962004949, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -193.7470652985274, 33.58679842280995, -803.9037643165002, 0.7715689324116082, 1, 962012868, new Sizes { ["n"] = 1 });
            yield return new Placement("lowwall", -165.4938777736725, 34.80311603826963, -809.7907572413415, -2.628832902455102, 1, 90972138, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", -160.71543121323057, 35.00245355175286, -812.1395989316865, -2.8344209476665845, 0.9, 312214167, new Sizes { ["pose"] = 3 });
            yield return new Placement("wheelpole", -150.32887051812884, 35.61758360450418, -816.8356724568009, -2.696707317508008, 1, 463500550);
            yield return new Placement("barricade", -147.38394587600484, 35.556702405069665, -818.8749011778549, -2.4071582088480485, 1, 350653266, new Sizes { ["w"] = 2.5 });
            yield return new Placement("crosses", -133.57604420853514, 35.96635065174679, -823.7276994955984, -2.61771104226497, 1, 399570090, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -134.4852223573831, 35.96390214485702, -823.2024423265302, -2.61771104226497, 1, 399578009, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -135.39440050623105, 35.96112449108588, -822.6771851574621, -2.61771104226497, 1, 399585928, new Sizes { ["n"] = 1 });
            yield return new Placement("lychlamp", -123.23401574284334, 36.28340757579316, -838.7382820499652, 0.41953017018714917, 1, 231413336);
            yield return new Placement("gibbet", -93.90380368123077, 36.92845358663642, -850.0335314330054, 0.4469466261177286, 1, 297096032);
            yield return new Placement("crosses", -59.59218319343256, 37.12409035099392, -860.4769680431167, 0.1377483869679284, 1, 275119053, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -58.552129126320004, 37.119789602781964, -860.6211468816563, 0.1377483869679284, 1, 275126972, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -57.51207505920745, 37.11918218215833, -860.7653257201958, 0.1377483869679284, 1, 275134891, new Sizes { ["n"] = 1 });
            yield return new Placement("lychlamp", -23.933516050858874, 37.73414926010998, -860.6814493203211, -2.5540008771992744, 1, 636870561);
            yield return new Placement("crosses", -18.384303029341947, 37.780527839799866, -861.5599150697149, -2.930254151406293, 1, 409603315, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -19.410941594737263, 37.75461048638234, -861.3396578200202, -2.930254151406293, 1, 409611234, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -20.43758016013258, 37.730719609768826, -861.1194005703255, -2.930254151406293, 1, 409619153, new Sizes { ["n"] = 1 });
            yield return new Placement("shrine", -6.409577622474928, 38.356555414925666, -864.8307034697935, -2.6827585766975357, 0.86, 719881660);
            yield return new Placement("fallen", 8.351031085438343, 38.83803689389079, -882.3138700432754, 1.7220001214760088, 1, 105469234);
            yield return new Placement("lowwall", 25.528557476189473, 39.16878671346123, -876.7344000340858, -2.802194681860484, 1, 971545946, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", 30.632518312955156, 39.32720391955288, -878.3723110813693, -2.8191745962680432, 0.9, 170226578, new Sizes { ["pose"] = 1 });
            yield return new Placement("wheelpole", 39.80568149202324, 39.873773923474204, -892.6208154196833, 0.31990753781280507, 1, 533155970);
            yield return new Placement("barricade", 43.35301149302934, 39.861330920457156, -893.4593169116398, 0.09118381576293322, 1, 574228819, new Sizes { ["w"] = 2.5 });
            yield return new Placement("lychlamp", 57.51572753599472, 40.16616172682663, -888.1726779914634, -2.841863220003098, 1, 970496789);
            yield return new Placement("crosses", 62.94494542395338, 40.24555742774456, -889.2612082071722, -2.6510339647929517, 1, 301568150, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 62.01877214706798, 40.21999644831011, -888.7665335047835, -2.6510339647929517, 1, 301576069, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 61.09259887018258, 40.20223598837562, -888.2718588023948, -2.6510339647929517, 1, 301583988, new Sizes { ["n"] = 1 });
            yield return new Placement("wheelpole", 74.12226270465418, 40.818724083260115, -892.4964523234788, -2.8573415679405434, 1, 829723984);
            yield return new Placement("barricade", 77.59313057639196, 40.90140557521364, -893.412764830778, -2.626421501510935, 1, 799063455, new Sizes { ["w"] = 2.5 });
            yield return new Placement("deadcart", 89.6197244353964, 41.36729104409821, -896.2413570297574, -1.1274290748218363, 1, 217608060, new Sizes { ["n"] = 3 });
            yield return new Placement("lychlamp", 124.68277649168213, 42.50977706638635, -916.6841465039219, 0.4964072568643101, 1, 496302270);
            yield return new Placement("deadcart", 138.1055880129516, 42.929691865816004, -922.1924487442868, 1.9934430915102423, 1, 688115651, new Sizes { ["n"] = 4 });
            yield return new Placement("statue", 160.07922006491955, 43.16416367846031, -917.5898620731645, -3.0808694170055357, 1, 95983368, new Sizes { ["pose"] = 3 });
            yield return new Placement("lowwall", 164.0099539798139, 43.17953543227656, -919.7938200663417, -2.808962129693401, 1, 929763457, new Sizes { ["len"] = 4 });
            yield return new Placement("deadcart", 175.5931569087122, 42.930893611108765, -935.6460197844726, 2.125248665638402, 1, 45317123, new Sizes { ["n"] = 0 });
            yield return new Placement("gibbet", 197.23368641458563, 42.38970800793987, -933.0864849873954, -2.9198696022591353, 1, 150395472);
            yield return new Placement("lychlamp", 212.43871768948662, 41.2781992053617, -942.724595555395, -2.7320775089935316, 1, 143556886);
            yield return new Placement("crosses", 217.89155836000822, 40.86727191965594, -944.6223568781188, -2.620248491298479, 1, 408877603, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 216.9810503262318, 40.93286518321972, -944.0994083907622, -2.620248491298479, 1, 408885522, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 216.0705422924554, 40.995680388374545, -943.5764599034055, -2.620248491298479, 1, 408893441, new Sizes { ["n"] = 1 });
            yield return new Placement("deadcart", 239.06724783241063, 39.121459677412936, -960.2541015217458, -1.3813780127043138, 1, 145615046, new Sizes { ["n"] = 3 });
            yield return new Placement("crosses", 253.22955017338558, 37.3436522099889, -973.8308142046587, -2.2656269808343366, 1, 813855944, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 252.55728204165032, 37.438353307830624, -973.0242439603196, -2.2656269808343366, 1, 813863863, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 251.88501390991507, 37.53495328540598, -972.2176737159805, -2.2656269808343366, 1, 813871782, new Sizes { ["n"] = 1 });
            yield return new Placement("gibbet", 254.00718831554528, 36.57062263496911, -989.9543762308822, 0.8273857917600324, 1, 915931217);
            yield return new Placement("lychlamp", 273.9678147754389, 34.791211532620856, -997.5074791143641, -2.2229572441417687, 1, 243669844);
            yield return new Placement("crosses", 278.1031274928129, 34.27888199811371, -1001.3529136767767, -2.117460910472432, 1, 510567003, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 277.55729465013405, 34.36482762075542, -1000.45593736279, -2.117460910472432, 1, 510574922, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 277.0114618074552, 34.45830935962837, -999.5589610488033, -2.117460910472432, 1, 510582841, new Sizes { ["n"] = 1 });
            yield return new Placement("shrine", 287.6823213999529, 33.36229370517647, -1012.8508903266791, -2.3147897666248314, 0.86, 260792910);
            yield return new Placement("crosses", 288.05628246017676, 31.90504945283485, -1032.1448940341515, 1.0416359353095936, 1, 135624601, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 288.58633164026486, 31.832843624409826, -1033.051286811422, 1.0416359353095936, 1, 135632520, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 289.11638082035296, 31.761157136783197, -1033.9576795886924, 1.0416359353095936, 1, 135640439, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 294.3914060939151, 31.057283028809596, -1043.1362679501428, 0.9880703938858681, 1, 998702907, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 294.96922323479197, 30.979964451464454, -1044.0129819010463, 0.9880703938858681, 1, 998710826, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 295.5470403756688, 30.902988606659253, -1044.88969585195, 0.9880703938858681, 1, 998718745, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 296.12485751654566, 30.82319750023133, -1045.7664098028533, 0.9880703938858681, 1, 998726664, new Sizes { ["n"] = 1 });
            yield return new Placement("lychlamp", 318.2932168727683, 28.031229834247245, -1090.993832576836, 1.4918207075605134, 1, 898682474);
            yield return new Placement("cairn", 332.2312140723476, 27.610124701731685, -1103.4302544443233, -2.1069911861495334, 1, 187262587);
            yield return new Placement("lowwall", 324.5070455892668, 27.324251328083733, -1122.6303203767243, 1.450413971486182, 1, 119427214, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", 324.692585799238, 27.23862617468004, -1127.7281045865684, 1.4673665046660338, 0.9, 154241036, new Sizes { ["pose"] = 4 });
            yield return new Placement("fallen", 335.80000176561407, 27.46385214877079, -1143.5240669422424, -3.0481027528026177, 1, 860082215);
            yield return new Placement("statue", 332.9558505303782, 27.553980108322495, -1155.6891267962053, -1.4695166769806018, 1, 773404120, new Sizes { ["pose"] = 4 });
            yield return new Placement("lowwall", 332.2075266837123, 27.829199334308434, -1160.2692790643914, -1.3445805811914675, 1, 658233564, new Sizes { ["len"] = 4 });
            yield return new Placement("lychlamp", 319.6496245689788, 28.460614876783126, -1172.4692277659797, 1.7259076219900809, 1, 468757983);
            yield return new Placement("crosses", 318.13584333982743, 28.56249052660965, -1175.4281619945473, 1.767868201639625, 1, 178413701, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 317.9302546779381, 28.630773478838993, -1176.4578383039293, 1.767868201639625, 1, 178421620, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 317.72466601604873, 28.703068951153895, -1177.4875146133113, 1.767868201639625, 1, 178429539, new Sizes { ["n"] = 1 });
            yield return new Placement("lychlamp", 296.48739701147645, 34.9959665644586, -1241.7731968622372, -1.159818296250781, 1, 79907189);
            yield return new Placement("statue", 281.4113830862086, 36.14498176656722, -1246.37830192499, 2.1810610031825606, 1, 535892675, new Sizes { ["pose"] = 2 });
            yield return new Placement("wheelpole", 275.005228589929, 37.07432005833666, -1256.259334161441, 2.2329463887293475, 1, 820549595);
            yield return new Placement("barricade", 272.7384678490641, 37.284420851065384, -1258.9643755567474, 1.8177550455920388, 1, 514975490, new Sizes { ["w"] = 2.5 });
            yield return new Placement("lowwall", 271.84673610452927, 38.07102192247907, -1275.6805423005733, -0.9140594832996071, 1, 844225613, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", 268.35479552356753, 38.410342847877466, -1279.905917843955, -0.44746554972944985, 0.9, 816551596, new Sizes { ["pose"] = 0 });
            yield return new Placement("shrine", 259.6868833099136, 39.16000717495904, -1289.5934233809467, -0.9365930515533446, 0.86, 350164603);
            yield return new Placement("lychlamp", 241.56061747534108, 39.70296842957657, -1293.014001284335, 2.21076717948195, 1, 748675555);
            yield return new Placement("crosses", 238.25802294961602, 39.77660311653815, -1294.352022056217, 2.2669761230430767, 1, 695525780, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 237.58466725207595, 39.7986029986446, -1295.157684581466, 2.2669761230430767, 1, 695533699, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 236.91131155453587, 39.82594745251236, -1295.9633471067148, 2.2669761230430767, 1, 695541618, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 229.56151883164813, 40.31071838323505, -1300.1822831291079, 2.328850488005127, 1, 124643174, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 228.83963361751339, 40.310425246374294, -1300.9447670552424, 2.328850488005127, 1, 124651093, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 228.11774840337867, 40.31100697959791, -1301.7072509813772, 2.328850488005127, 1, 124659012, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 227.39586318924393, 40.31736642786714, -1302.4697349075118, 2.328850488005127, 1, 124666931, new Sizes { ["n"] = 1 });
            yield return new Placement("statue", 216.66832332210512, 40.969715555589396, -1322.0293104921248, -0.6309018798131181, 1, 465752417, new Sizes { ["pose"] = 0 });
            yield return new Placement("lowwall", 212.33882909399722, 41.0467576983677, -1323.4574932986727, -0.45782757388423073, 1, 942193175, new Sizes { ["len"] = 4 });
            yield return new Placement("crosses", 199.60723558518308, 40.976462953058004, -1318.1049905093298, 2.955008808984682, 1, 370537030, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 198.57545972627724, 41.00199494247119, -1318.2997687857855, 2.955008808984682, 1, 370544949, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 197.54368386737139, 41.035951398572756, -1318.4945470622415, 2.955008808984682, 1, 370552868, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 196.51190800846555, 41.07672195883862, -1318.6893253386972, 2.955008808984682, 1, 370560787, new Sizes { ["n"] = 1 });
            yield return new Placement("deadcart", 186.00270387597126, 41.140386054074895, -1335.2036305826164, 1.3735258746184382, 1, 364710378, new Sizes { ["n"] = 3 });
            yield return new Placement("lychlamp", 167.62797416047468, 40.84349398689283, -1339.9366970005597, -0.4726477868644682, 1, 202999205);
            yield return new Placement("cairn", 145.25136692915876, 40.52320594716138, -1336.309950201587, 2.7848499926428447, 1, 99939960);
            yield return new Placement("gibbet", 128.69557754674233, 40.36825165434676, -1340.3522037899509, 3.007243873465117, 1, 558602795);
            yield return new Placement("gibbet", 119.85991942029506, 40.200033151040834, -1354.084380984029, -0.07063425873295456, 1, 176638793);
            yield return new Placement("wheelpole", 106.80270540133452, 40.16482445586417, -1357.3128821323621, -0.23976531831365033, 1, 151739927);
            yield return new Placement("barricade", 103.15943876504275, 39.973930349071736, -1357.5536075673344, -0.19512921199122574, 1, 858417315, new Sizes { ["w"] = 2.5 });
            yield return new Placement("lychlamp", 88.05415635582769, 39.94445669161716, -1351.7220242309177, 2.7768169703713745, 1, 216433661);
            yield return new Placement("lowwall", 72.77545940916825, 40.18179114988904, -1354.961908869414, 2.931335456661272, 1, 50586763, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", 67.48497094451999, 40.23952797258486, -1356.191256174263, 2.9155939818282213, 0.9, 572766938, new Sizes { ["pose"] = 0 });
            yield return new Placement("wheelpole", 63.50471203232741, 40.578246844096434, -1368.614287420161, -0.28032096504423976, 1, 1450048);
            yield return new Placement("barricade", 59.89494804477347, 40.46546341161901, -1368.9552840714396, -0.19539941414360978, 1, 970523559, new Sizes { ["w"] = 2.5 });
            yield return new Placement("wheelpole", 48.55558756983775, 40.83721180311952, -1361.2744709011224, 2.83723553929788, 1, 740624809);
            yield return new Placement("barricade", 45.27194357187722, 40.76317750170888, -1362.9897325106606, 2.693699282239257, 1, 960326498, new Sizes { ["w"] = 2.5 });
            yield return new Placement("wheelpole", 36.138820576618585, 41.183416626846586, -1365.278661103285, 2.8174172568039135, 1, 641758573);
            yield return new Placement("barricade", 32.98973948932142, 41.0836184352638, -1367.062698648138, 2.5646667090924464, 1, 781736651, new Sizes { ["w"] = 2.5 });
            yield return new Placement("lychlamp", 21.852584413094483, 41.44056382147283, -1380.2392516248888, 0.0021393695944743607, 1, 58481439);
            yield return new Placement("crosses", 5.4708266318988805, 41.85838269202232, -1386.120312675177, -0.3331513095334983, 1, 545821150, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 6.463093944174912, 41.823472783974935, -1385.7769388541183, -0.3331513095334983, 1, 545829069, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 7.455361256450945, 41.79001321988923, -1385.4335650330595, -0.3331513095334983, 1, 545836988, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 8.447628568726977, 41.75654131557358, -1385.0901912120007, -0.3331513095334983, 1, 545844907, new Sizes { ["n"] = 1 });
            yield return new Placement("wheelpole", -14.572798153467968, 42.39112572879275, -1380.6856565718035, 2.894698719255669, 1, 617594435);
            yield return new Placement("barricade", -18.121144277771062, 42.46388378863929, -1381.289062733432, 2.7588925811876286, 1, 531348596, new Sizes { ["w"] = 2.5 });
            yield return new Placement("deadcart", -26.221362513808796, 42.70376779245052, -1394.2058332906142, 1.3902263317550319, 1, 357184036, new Sizes { ["n"] = 0 });
            yield return new Placement("deadcart", -45.4759946676561, 42.92573424400413, -1387.38949987164, 4.500083743868597, 1, 870185262, new Sizes { ["n"] = 0 });
            yield return new Placement("lychlamp", -71.25431343693536, 43.01873989295543, -1404.1590271155455, -0.4802392984607479, 1, 340388529);
            yield return new Placement("lowwall", -87.54947181132052, 43.18192041486407, -1399.011789697037, 2.9017471461299325, 1, 587059886, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", -92.82201719347908, 43.10849930512905, -1400.343204293763, 2.521253028503552, 0.9, 875499250, new Sizes { ["pose"] = 3 });
            yield return new Placement("lowwall", -100.71164628998449, 43.229185454655656, -1413.4441347211475, -0.3271824734900625, 1, 898372029, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", -105.73860892088786, 43.17006118208405, -1415.2986758409772, -0.3346232046789429, 0.9, 5106074, new Sizes { ["pose"] = 0 });
            yield return new Placement("crosses", -112.79816489824533, 43.12092399280145, -1418.3981370382173, -0.35904066396775397, 1, 31280791, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -111.81511883880258, 43.115792020615366, -1418.0291919948652, -0.35904066396775397, 1, 31288710, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -110.83207277935982, 43.11094427384266, -1417.660246951513, -0.35904066396775397, 1, 31296629, new Sizes { ["n"] = 1 });
            yield return new Placement("lowwall", -125.31552261376393, 43.24219762805156, -1422.2210552435072, -0.2885247426612156, 1, 288847429, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", -130.16797679419417, 43.18819815966621, -1424.4381342678328, -0.06124212280218028, 0.9, 630885439, new Sizes { ["pose"] = 4 });
            yield return new Placement("lychlamp", -147.70288349588452, 43.17723646667727, -1421.9996645884016, 2.6231448642694954, 1, 869640346);
            yield return new Placement("crosses", -151.20412961719396, 43.1011321086153, -1422.9012405236099, 2.635813623714296, 1, 813090003, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -152.12266679106446, 43.10001230486077, -1423.4099540581437, 2.635813623714296, 1, 813097922, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -153.04120396493497, 43.098671519037936, -1423.9186675926776, 2.635813623714296, 1, 813105841, new Sizes { ["n"] = 1 });
            yield return new Placement("statue", -162.58478404246674, 43.23988431926091, -1428.6533965757042, 2.8757328123757304, 1, 926430368, new Sizes { ["pose"] = 0 });
            yield return new Placement("lowwall", -166.151288964388, 43.26307684499429, -1431.4640271973155, 2.5428917431802764, 1, 405185729, new Sizes { ["len"] = 4 });
            yield return new Placement("lowwall", -166.62845030964442, 43.22450352347628, -1443.7536163804514, -0.6827214272207924, 1, 802581132, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", -170.80671377987673, 43.1128213124306, -1446.9435246302066, -0.7665293885542999, 0.9, 802646710, new Sizes { ["pose"] = 2 });
            yield return new Placement("fallen", -178.29240943201063, 43.038663580754864, -1453.7256081431285, 0.7007150707928723, 1, 760716176);
            yield return new Placement("lychlamp", -198.3404560086807, 42.41260048735598, -1467.6012613243652, -0.7721929705767936, 1, 590932376);
            yield return new Placement("crosses", -201.98472016350942, 42.15163390659281, -1471.7674872801238, -0.8702725453179072, 1, 439644106, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -201.3078710440381, 42.18180307781565, -1470.964757394377, -0.8702725453179072, 1, 439652025, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -200.6310219245668, 42.21339787394778, -1470.1620275086304, -0.8702725453179072, 1, 439659944, new Sizes { ["n"] = 1 });
            yield return new Placement("cairn", -223.55426668446157, 41.05709399077835, -1493.5473144228079, -0.4185584013360951, 1, 218899267);
            yield return new Placement("crosses", -244.3011183536808, 40.01559287688135, -1500.3540746819608, 2.2876631167861046, 1, 532159782, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -244.9909955213826, 39.967092441028534, -1501.1456361094467, 2.2876631167861046, 1, 532167701, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -245.6808726890844, 39.91980578952345, -1501.937197536933, 2.2876631167861046, 1, 532175620, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -246.37074985678618, 39.874859119380865, -1502.7287589644188, 2.2876631167861046, 1, 532183539, new Sizes { ["n"] = 1 });
            yield return new Placement("wheelpole", -253.4504857175211, 39.628988154342856, -1511.4391762216292, 2.234084829734389, 1, 280849371);
            yield return new Placement("barricade", -255.51142548786066, 39.39099117564616, -1514.486793493771, 2.389694321607303, 1, 75077233, new Sizes { ["w"] = 2.5 });
            yield return new Placement("lychlamp", -254.79835995776875, 38.90867938276076, -1529.232058772787, -0.752083458601879, 1, 516513775);
            yield return new Placement("crosses", -256.67317256868955, 38.744994402864066, -1534.5700765264867, -1.0063945564799917, 1, 960675315, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -256.1115165833146, 38.76752070730345, -1533.682922338032, -1.0063945564799917, 1, 960683234, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -255.5498605979396, 38.79360381619109, -1532.7957681495775, -1.0063945564799917, 1, 960691153, new Sizes { ["n"] = 1 });
            yield return new Placement("shrine", -270.41122835523765, 38.78038960244757, -1534.8447792950958, 2.247573342483531, 0.86, 381965655);
            yield return new Placement("deadcart", -278.049848138256, 38.540318247903116, -1547.9381403129084, 3.6416077407391994, 1, 76722157, new Sizes { ["n"] = 4 });
            yield return new Placement("wheelpole", -285.5221421990674, 38.72411261437887, -1563.7541205494065, 1.9642636358880619, 1, 488056569);
            yield return new Placement("barricade", -286.509928260453, 38.645444946935555, -1567.3723000731907, 1.8787220453844709, 1, 20828027, new Sizes { ["w"] = 2.5 });
            yield return new Placement("shrine", -293.9982770064674, 39.39483340883217, -1589.8619421639762, 1.703844996111241, 0.86, 687853996);
            yield return new Placement("lychlamp", -294.90616063936943, 39.96038314012813, -1608.2408629455256, 1.8692053005480083, 1, 660560772);
            yield return new Placement("cairn", -295.55137469795915, 40.969504281410615, -1626.5286853886637, 1.3190094423891332, 1, 433767875);
            yield return new Placement("gibbet", -281.7645923493929, 42.012265616294705, -1640.7988189323223, -2.1034529411893, 1, 183089680);
            yield return new Placement("statue", -274.51477091262853, 43.3759470285988, -1666.092063511283, -1.6335058120305839, 1, 542745481, new Sizes { ["pose"] = 0 });
            yield return new Placement("lowwall", -273.5736712450726, 43.48930741196017, -1670.3416225938972, -2.0040075483828392, 1, 57417908, new Sizes { ["len"] = 4 });
            yield return new Placement("lychlamp", -279.17325733845234, 43.82701423858893, -1681.5038666030646, 1.1037352625392962, 1, 737194345);
            yield return new Placement("crosses", -278.32998879269553, 43.88761676563551, -1684.976933334571, 1.2775337481612847, 1, 328722447, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -278.0264578968565, 43.92883321224355, -1685.9821044619275, 1.2775337481612847, 1, 328730366, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -277.7229270010175, 43.972543614605854, -1686.987275589284, 1.2775337481612847, 1, 328738285, new Sizes { ["n"] = 1 });
            yield return new Placement("cairn", -269.6221349041214, 44.69944285328274, -1704.802381481451, 1.3372558801966083, 1, 4809265);
            yield return new Placement("cairn", -260.57003479741553, 45.08916523540008, -1720.6767041804346, 0.8506576528667604, 1, 935067719);
            yield return new Placement("gibbet", -243.2925493961872, 45.58255751217322, -1728.4032396601076, -1.9243945753305698, 1, 66831514);
            yield return new Placement("lychlamp", -242.9718972726233, 45.63803841051109, -1746.5617667936024, 0.7695084887963726, 1, 704117648);
            yield return new Placement("crosses", -241.43321496647138, 45.5974386512478, -1749.796132182776, 0.7526537006880327, 1, 758687243, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -240.66684366557112, 45.60801944063244, -1750.5138891257286, 0.7526537006880327, 1, 758695162, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -239.90047236467086, 45.61997498997896, -1751.2316460686811, 0.7526537006880327, 1, 758703081, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -226.78938391299758, 45.850359488309955, -1750.6894566056967, -2.446232023928158, 1, 183338364, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -227.5955977583596, 45.80095080223933, -1750.0167611058257, -2.446232023928158, 1, 183346283, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -228.4018116037216, 45.754471848428665, -1749.3440656059547, -2.446232023928158, 1, 183354202, new Sizes { ["n"] = 1 });
            yield return new Placement("shrine", -201.1561292416708, 45.80241989051416, -1795.2246011776392, 0.6494839816346578, 0.86, 778473719);
            yield return new Placement("lychlamp", -187.2004535518814, 45.224502926723765, -1803.0222423718503, 0.33404443964748187, 1, 614462631);
            yield return new Placement("crosses", -184.83203938109682, 45.09745849878019, -1806.047114568638, 0.5133544171192755, 1, 806552810, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -183.91738222807527, 45.06239627590555, -1806.5627717148375, 0.5133544171192755, 1, 806560729, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -183.00272507505372, 45.027334176457174, -1807.0784288610369, 0.5133544171192755, 1, 806568648, new Sizes { ["n"] = 1 });
            yield return new Placement("deadcart", -175.9299871727113, 44.880431030765564, -1810.69254662617, 2.2529718327504287, 1, 541751123, new Sizes { ["n"] = 2 });
            yield return new Placement("lowwall", -160.50082814287282, 44.26100989342549, -1806.293885828962, -2.6833027910910765, 1, 342631904, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", -155.5378691244131, 43.97540978835559, -1808.249754398732, -2.514223558878029, 0.9, 572005455, new Sizes { ["pose"] = 4 });
            yield return new Placement("shrine", -141.4997939367886, 43.2891712202746, -1813.4842587217079, -2.6939974171277954, 0.86, 979587124);
            yield return new Placement("statue", -124.27755520888012, 41.99972734384219, -1820.4521257760687, -2.682410584365318, 1, 848730893, new Sizes { ["pose"] = 2 });
            yield return new Placement("lowwall", -120.14851067504193, 41.817682572736686, -1821.9262220251221, -2.8537656380193908, 1, 628964481, new Sizes { ["len"] = 4 });
            yield return new Placement("lychlamp", -109.94976776495643, 40.92025730070792, -1835.3618861889893, 0.19753049935286424, 1, 517844162);
            yield return new Placement("crosses", -106.89777430829031, 40.64336556651623, -1837.0610820772736, 0.25663572576459504, 1, 720545873, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -105.88216244141974, 40.5822221473414, -1837.3276013746456, 0.25663572576459504, 1, 720553792, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -104.86655057454917, 40.52116185725083, -1837.5941206720177, 0.25663572576459504, 1, 720561711, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -95.1210121288478, 40.15434006792639, -1830.5228000814425, -2.564681895596372, 1, 274492620, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -96.00107134500573, 40.22995272222399, -1829.9500909265869, -2.564681895596372, 1, 274500539, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -96.88113056116366, 40.31637776747378, -1829.3773817717313, -2.564681895596372, 1, 274508458, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -85.8521631827259, 39.457165835567565, -1845.998485454963, 0.13525003357498794, 1, 118176755, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -84.8117521521849, 39.363209717387086, -1846.140065423633, 0.13525003357498794, 1, 118184674, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -83.77134112164389, 39.27648415115248, -1846.2816453923028, 0.13525003357498794, 1, 118192593, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -61.10553670135323, 38.15343992176537, -1844.4258599265547, -2.6248031129496154, 1, 251270416, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -62.01841711536126, 38.20700936144815, -1843.9070638686278, -2.6248031129496154, 1, 251278335, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -62.93129752936929, 38.26508210779938, -1843.3882678107009, -2.6248031129496154, 1, 251286254, new Sizes { ["n"] = 1 });
            yield return new Placement("statue", -51.16202921913261, 37.416250333031755, -1860.672824805079, 0.7173513877465987, 1, 86503238, new Sizes { ["pose"] = 2 });
            yield return new Placement("lowwall", -47.59790579323643, 37.28914433429086, -1863.0323707707607, 0.5303480582347067, 1, 453201388, new Sizes { ["len"] = 4 });
            yield return new Placement("lychlamp", -36.593914434620544, 36.721627632975135, -1869.998405362319, 0.8713595750648905, 1, 53621263);
            yield return new Placement("crosses", -34.45810080435962, 36.514928249761496, -1872.5414645348635, 0.7695653437929274, 1, 408046570, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -33.70397696400738, 36.48451735817266, -1873.2720788198405, 0.7695653437929274, 1, 408054489, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -32.949853123655146, 36.45115173557494, -1874.0026931048176, 0.7695653437929274, 1, 408062408, new Sizes { ["n"] = 1 });
            yield return new Placement("shrine", -16.196869367576152, 36.424259894806085, -1875.927862139789, -2.207903784898292, 0.86, 963692273);
            yield return new Placement("fallen", -3.3806427519024096, 36.370554091978626, -1890.6225340618555, -3.767988551720128, 1, 382630241);
            yield return new Placement("deadcart", -2.080148062506715, 36.71988324818077, -1914.1539396815265, 2.503463947864069, 1, 959656610, new Sizes { ["n"] = 0 });
            yield return new Placement("lychlamp", 19.606505615831598, 37.98091862641631, -1935.2493479044408, -1.9105189703790817, 1, 917137727);
            yield return new Placement("gibbet", 28.461918353922943, 39.48497279981705, -1954.0003385821792, -1.5998285928840486, 1, 560791238);
            yield return new Placement("statue", 21.9622016030146, 40.199182889526185, -1969.5206236719098, 1.3475512975260138, 1, 757327043, new Sizes { ["pose"] = 3 });
            yield return new Placement("lowwall", 23.925599135316425, 40.45601524624551, -1973.4664530284845, 1.1802686302707424, 1, 628852510, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", 37.30637584568825, 41.22625557630443, -1982.097721063368, -1.9728154818232309, 0.9, 91644183, new Sizes { ["pose"] = 0 });
            yield return new Placement("fallen", 41.573762868342264, 42.13638847141004, -1992.9964120112827, -2.9935752500149455, 1, 591738976);
            yield return new Placement("lychlamp", 45.00324066541268, 43.325686920166994, -2011.9994509750786, -1.6757259260921107, 1, 863801055);
            yield return new Placement("crosses", 51.315875617993576, 44.3920073901368, -2034.2912115513677, -1.7793217723147259, 1, 88656923, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 51.09850722842652, 44.35082589723201, -2033.263957452706, -1.7793217723147259, 1, 88664842, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 50.881138838859464, 44.30912672029458, -2032.2367033540445, -1.7793217723147259, 1, 88672761, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 50.66377044929241, 44.26552916834445, -2031.2094492553829, -1.7793217723147259, 1, 88680680, new Sizes { ["n"] = 1 });
            yield return new Placement("deadcart", 52.55784582823103, 44.756579265995704, -2050.091283562981, 0.08608649128550289, 1, 611766050, new Sizes { ["n"] = 3 });
            yield return new Placement("statue", 53.6821759426756, 44.78782627221336, -2136.2294593073657, -1.5588036812630752, 1, 538915359, new Sizes { ["pose"] = 2 });
            yield return new Placement("lowwall", 54.17752448494312, 44.94903009257641, -2140.5459061963174, -1.6997296094675738, 1, 642178165, new Sizes { ["len"] = 4 });
            yield return new Placement("crosses", 44.72810520122312, 44.88698068378216, -2150.7334928153464, 1.7219824278818965, 1, 109177885, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 44.56996385121504, 44.924728225582164, -2151.7715156057598, 1.7219824278818965, 1, 109185804, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 44.41182250120696, 44.971847830281035, -2152.809538396173, 1.7219824278818965, 1, 109193723, new Sizes { ["n"] = 1 });
            yield return new Placement("lychlamp", 46.669089283931896, 45.14509858422312, -2163.4228503110626, 1.3271201326637934, 1, 157819285);
            yield return new Placement("deadcart", 45.67739421591604, 45.48396118831272, -2179.0766463493505, 3.094229415258821, 1, 399531956, new Sizes { ["n"] = 4 });
            yield return new Placement("fallen", 44.99778023478552, 45.56802150852964, -2190.5988483121723, 3.186349113500957, 1, 410301798);
            yield return new Placement("deadcart", 56.64408180219263, 45.35844227009473, -2206.077854979591, -0.0904658791033725, 1, 160804530, new Sizes { ["n"] = 0 });
            yield return new Placement("crosses", 57.3067179074536, 44.939070134622554, -2219.0194422691698, -1.7270254167028425, 1, 620967598, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 57.14334385320592, 44.948872247015274, -2217.982230179769, -1.7270254167028425, 1, 620975517, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 56.97996979895824, 44.96129447746955, -2216.945018090368, -1.7270254167028425, 1, 620983436, new Sizes { ["n"] = 1 });
            yield return new Placement("lychlamp", 55.978463493125595, 44.477198770828934, -2230.103019034996, -1.6695540289339383, 1, 377461977);
            yield return new Placement("crosses", 57.15625224717111, 44.15887228344385, -2235.4773823731607, -1.596953943024876, 1, 844315203, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 57.12878988210027, 44.20725497156092, -2234.4277415686447, -1.596953943024876, 1, 844323122, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 57.10132751702943, 44.25667310789548, -2233.3781007641287, -1.596953943024876, 1, 844331041, new Sizes { ["n"] = 1 });
            yield return new Placement("cairn", 68.44195187160201, 41.80515137581679, -2276.862905283728, -1.6251986168446861, 1, 18895366);
            yield return new Placement("crosses", 79.63696592406849, 39.93293223053507, -2309.57347263403, 0.9696522681679869, 1, 458885918, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 80.23083157686597, 39.903556166044886, -2310.439396179401, 0.9696522681679869, 1, 458893837, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 80.82469722966344, 39.88336441827821, -2311.3053197247714, 0.9696522681679869, 1, 458901756, new Sizes { ["n"] = 1 });
            yield return new Placement("lychlamp", 94.01050517243101, 39.115577427925444, -2320.940778107155, 0.7629283572431709, 1, 786035109);
            yield return new Placement("cairn", 121.22980527461387, 37.54424350894913, -2341.8298425011094, 0.9488378785974086, 1, 896184097);
            yield return new Placement("deadcart", 139.93411496342097, 36.88751555873616, -2340.305004501855, -1.397322023105142, 1, 606363910, new Sizes { ["n"] = 3 });
            yield return new Placement("lychlamp", 165.72271194305506, 35.52547508554007, -2357.5124493292265, -2.669266168225394, 1, 451557394);
            yield return new Placement("lowwall", 178.4057969159329, 34.755971158953884, -2376.3577071580103, 0.5702661943629672, 1, 340540170, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", 182.81015620530854, 34.554080555713206, -2379.431867571776, 0.5733256753365688, 0.9, 975090540, new Sizes { ["pose"] = 0 });
            yield return new Placement("crosses", 190.58727280061288, 34.13746665975653, -2385.3516609052895, 0.5778113764360907, 1, 631620106, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 191.46681586749943, 34.09657984331324, -2385.9251624253325, 0.5778113764360907, 1, 631628025, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 192.34635893438596, 34.05640491545865, -2386.498663945376, 0.5778113764360907, 1, 631635944, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 193.22590200127252, 34.0142690634214, -2387.072165465419, 0.5778113764360907, 1, 631643863, new Sizes { ["n"] = 1 });
            yield return new Placement("lowwall", 211.08051079918621, 33.66611715538608, -2386.6258908805144, -2.5490740009966024, 1, 290518732, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", 215.55563194576104, 33.42335277187069, -2389.7760485900903, -2.1661669381982813, 0.9, 366088275, new Sizes { ["pose"] = 2 });
            yield return new Placement("lowwall", 216.78292404327755, 33.26768082423528, -2403.8280797115435, 0.7651518726858153, 1, 204536164, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", 220.85325921331898, 33.08022758739221, -2407.427412062168, 0.6774771072405434, 0.9, 425177138, new Sizes { ["pose"] = 4 });
            yield return new Placement("lychlamp", 233.5522937844954, 32.76957960565235, -2416.279242717727, 0.44830456119222634, 1, 948880981);
            yield return new Placement("crosses", 235.66177136422152, 32.685852322626225, -2419.2630473496088, 0.7995979222111864, 1, 142150321, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 236.3936162044933, 32.69084352375027, -2420.015977047368, 0.7995979222111864, 1, 142158240, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 237.12546104476507, 32.701749802569864, -2420.768906745127, 0.7995979222111864, 1, 142166159, new Sizes { ["n"] = 1 });
            yield return new Placement("deadcart", 254.13092561313763, 32.759587932998194, -2419.3593277366563, -0.8315624349218755, 1, 726707709, new Sizes { ["n"] = 3 });
            yield return new Placement("cairn", 259.7155451586823, 32.742243631235674, -2437.229788966107, 0.7828724024627761, 1, 984751007);
            yield return new Placement("lowwall", 289.1165485354075, 33.385193840423, -2458.443842189027, 0.6283883866528128, 1, 457198555, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", 293.2336099327605, 33.448327904526145, -2461.862308385471, 0.9410515137010529, 0.9, 54101979, new Sizes { ["pose"] = 0 });
            yield return new Placement("lychlamp", 308.9058229052033, 33.74679703279614, -2462.1233545590044, -2.359161096713931, 1, 236289057);
            yield return new Placement("cairn", 314.0034058626941, 34.18841058987342, -2479.323287594045, 0.6313233208709438, 1, 49242785);
            yield return new Placement("wheelpole", 336.5221643095342, 34.69254783362353, -2484.9108845216006, -2.3754672962585963, 1, 633422330);
            yield return new Placement("barricade", 338.9127979531323, 34.602831912645314, -2487.722792198216, -2.1684708007894207, 1, 877196579, new Sizes { ["w"] = 2.5 });
            yield return new Placement("statue", 344.2667665823549, 34.626510983859305, -2493.09207726457, -2.1366967965360466, 1, 559879744, new Sizes { ["pose"] = 1 });
            yield return new Placement("lowwall", 347.25831753234354, 34.767456928228256, -2496.439367622865, -2.317290257896921, 1, 402267831, new Sizes { ["len"] = 4 });
            yield return new Placement("crosses", 355.4314903326464, 34.51651404131608, -2505.594645898245, -2.1494319285517665, 1, 701166619, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 354.8572640658222, 34.53317690379751, -2504.7155758245367, -2.1494319285517665, 1, 701174538, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 354.283037798998, 34.551750382537264, -2503.8365057508286, -2.1494319285517665, 1, 701182457, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 353.70881153217385, 34.569849446561385, -2502.9574356771204, -2.1494319285517665, 1, 701190376, new Sizes { ["n"] = 1 });
            yield return new Placement("lychlamp", 362.43297260125695, 34.42933621722479, -2516.7374112530924, -2.2262255305097716, 1, 586734563);
            yield return new Placement("crosses", 362.31734478756107, 34.06387126260377, -2536.4430549738872, 1.1352228145152605, 1, 801622599, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 362.76037174235705, 34.04175243374603, -2537.395014593474, 1.1352228145152605, 1, 801630518, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 363.20339869715303, 34.01963954526303, -2538.346974213061, 1.1352228145152605, 1, 801638437, new Sizes { ["n"] = 1 });
            yield return new Placement("lowwall", 376.75767155050454, 34.149778810222166, -2601.135589856872, 1.5836379556482785, 1, 833607790, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", 376.7241153171275, 34.25809230589505, -2606.451092678696, 1.906888330446237, 0.9, 332914614, new Sizes { ["pose"] = 0 });
            yield return new Placement("lychlamp", 377.6484111689071, 34.53732282284917, -2615.2667045791222, 1.318680675366848, 1, 847545208);
            yield return new Placement("wheelpole", 375.7253438786469, 35.33872534487065, -2631.6232579593216, 1.6474651432644636, 1, 139496835);
            yield return new Placement("barricade", 375.8800434168567, 35.307406816901555, -2635.1626988829175, 1.5271554087129662, 1, 110460886, new Sizes { ["w"] = 2.5 });
            yield return new Placement("lowwall", 374.593005149021, 35.655673101926915, -2646.463162277786, 1.7318991615633572, 1, 975453831, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", 373.61426766770757, 35.78444584650392, -2651.688914566978, 2.0450598391523576, 0.9, 845638786, new Sizes { ["pose"] = 2 });
            yield return new Placement("statue", 371.5919558274291, 36.020500612931755, -2663.3435221420327, 2.0271598883289594, 1, 345496443, new Sizes { ["pose"] = 2 });
            yield return new Placement("lowwall", 370.76750399760795, 36.2133405372761, -2667.575077893833, 1.7890084740355727, 1, 49679423, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", 377.4776571490537, 36.285103638025745, -2682.2130582467557, -1.256991394528553, 1, 354963287, new Sizes { ["pose"] = 0 });
            yield return new Placement("lowwall", 376.0684325270456, 36.402937275617084, -2686.4872805119703, -1.296351026037065, 1, 960083872, new Sizes { ["len"] = 4 });
            yield return new Placement("lychlamp", 362.9771458004356, 36.31482386748126, -2695.947860696463, 1.9777277994006117, 1, 234121313);
            yield return new Placement("wheelpole", 356.22604186823185, 36.41068675590728, -2709.4911431109626, 2.0333483359342015, 1, 579034030);
            yield return new Placement("barricade", 354.74114630881036, 36.30147406533481, -2712.628152027773, 1.9403546592194165, 1, 513968964, new Sizes { ["w"] = 2.5 });
            yield return new Placement("wheelpole", 347.95592361124034, 36.30238353499233, -2724.1939841419608, 2.14415189171535, 1, 789182790);
            yield return new Placement("barricade", 345.98226875958574, 36.2371387641508, -2727.018911065219, 2.2506180488468472, 1, 759326072, new Sizes { ["w"] = 2.5 });
            yield return new Placement("cairn", 337.9381186940618, 36.14639803269418, -2735.8700847412974, 2.6939447521606916, 1, 458480637);
            yield return new Placement("lychlamp", 313.8296930781506, 35.92978267164541, -2757.1320017448716, 2.7395913577120194, 1, 175854941);
            yield return new Placement("crosses", 310.68853731463565, 35.84127668668881, -2758.4399972808205, 2.577476955986115, 1, 535661145, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 309.80122248803406, 35.8381122341768, -2759.0013994526125, 2.577476955986115, 1, 535669064, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 308.91390766143246, 35.834949379232754, -2759.5628016244045, 2.577476955986115, 1, 535676983, new Sizes { ["n"] = 1 });
            yield return new Placement("deadcart", 307.9257677667691, 35.97776691538375, -2772.1720194098934, 1.2436811290737932, 1, 508299330, new Sizes { ["n"] = 3 });
            yield return new Placement("wheelpole", 291.33589258189596, 36.05408746757818, -2768.6763508943886, 2.681594632589033, 1, 184013682);
            yield return new Placement("barricade", 288.2422662290185, 35.98186319526073, -2770.3908618202777, 2.6335800237420095, 1, 455931324, new Sizes { ["w"] = 2.5 });
            yield return new Placement("crosses", 279.9536518184882, 36.03389757932893, -2786.0762254159345, -0.37569676165413946, 1, 963791072, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 280.93041661946853, 36.02693972714246, -2785.690958594672, -0.37569676165413946, 1, 963798991, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 281.9071814204488, 36.022942081603276, -2785.305691773409, -0.37569676165413946, 1, 963806910, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 282.88394622142914, 36.019070464677085, -2784.9204249521463, -0.37569676165413946, 1, 963814829, new Sizes { ["n"] = 1 });
            yield return new Placement("cairn", 261.64239254271433, 36.37007542520761, -2792.613773478654, -0.23751582308511499, 1, 803632310);
            yield return new Placement("lychlamp", 245.5468090970218, 36.79321114455008, -2788.693945724253, 2.6601833065023057, 1, 950720742);
            yield return new Placement("lowwall", 233.02653976931109, 37.398160520649945, -2792.4315469542566, 2.6916530637901452, 1, 336898556, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", 227.8881823845839, 37.58506396557974, -2794.018017977219, 2.9674900480375577, 0.9, 3468571, new Sizes { ["pose"] = 4 });
            yield return new Placement("statue", 224.14241202306437, 38.01182293287695, -2806.6163209382353, -0.31749851775465565, 1, 536148379, new Sizes { ["pose"] = 3 });
            yield return new Placement("lowwall", 219.82049214646963, 38.200244281918, -2807.5980459684215, -0.36546547631448206, 1, 115097104, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", 206.04756364602258, 38.889119456951875, -2800.9588784550497, 2.7112858862469853, 1, 999327779, new Sizes { ["pose"] = 0 });
            yield return new Placement("lowwall", 202.12804043789185, 39.03433121697818, -2803.108731618233, 2.8200905312013957, 1, 241766007, new Sizes { ["len"] = 4 });
            yield return new Placement("shrine", 195.334429075149, 39.535830299152884, -2804.8305375748414, 2.8986640370461574, 0.86, 999738985);
            yield return new Placement("lychlamp", 183.7174009174026, 40.022956930014594, -2810.3215027988895, 3.0828208577899896, 1, 957593278);
            yield return new Placement("crosses", 179.9978175226809, 40.16255049186645, -2810.285536371746, 2.914198032788498, 1, 301492736, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 178.97484761219172, 40.22682217378844, -2810.5222483533475, 2.914198032788498, 1, 301500655, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 177.95187770170256, 40.291875694151024, -2810.7589603349493, 2.914198032788498, 1, 301508574, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 165.20934005681048, 40.83727018841211, -2815.4933534697843, 2.7734826813254587, 1, 828314724, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 164.22968045648875, 40.872831984120495, -2815.8711987655042, 2.7734826813254587, 1, 828322643, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 163.25002085616703, 40.9061727677244, -2816.2490440612237, 2.7734826813254587, 1, 828330562, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 162.2703612558453, 40.9359569715276, -2816.6268893569436, 2.7734826813254587, 1, 828338481, new Sizes { ["n"] = 1 });
            yield return new Placement("cairn", 141.76448804677378, 41.39596816059139, -2835.1851205139837, -0.047367556973967606, 1, 866620565);
            yield return new Placement("lychlamp", 111.0738708818863, 41.200981659760394, -2843.126327723007, -0.05936540970569054, 1, 653340003);
            yield return new Placement("crosses", 106.04486736125048, 41.106563110553246, -2845.885009186878, -0.2648998063364992, 1, 821542040, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 107.05824203582098, 41.120791525017474, -2845.6101059876623, -0.2648998063364992, 1, 821549959, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 108.07161671039148, 41.13416611055438, -2845.3352027884466, -0.2648998063364992, 1, 821557878, new Sizes { ["n"] = 1 });
            yield return new Placement("gibbet", 93.03409402883591, 41.12135660976957, -2849.1484201257567, -0.19197365425739016, 1, 77791830);
            yield return new Placement("lowwall", 77.83379188244636, 40.91133845030264, -2852.311189278148, -0.2988869095796719, 1, 794784617, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", 72.6289520226461, 40.77494698699843, -2853.793790896863, -0.5691805056893803, 0.9, 161834069, new Sizes { ["pose"] = 1 });
            yield return new Placement("shrine", 57.597061894762156, 40.90948418618242, -2857.8783882375897, -0.31934019481625653, 0.86, 157421552);
            yield return new Placement("shrine", 35.434921302178985, 41.06140476099934, -2851.82672563992, 3.0040599364544343, 0.86, 122323349);
            yield return new Placement("lychlamp", 7.924997534213074, 41.45503987133248, -2869.3145750929184, -0.13934594403310474, 1, 165144304);
            yield return new Placement("crosses", 2.74468798125429, 41.493049460409125, -2871.3188693606194, -0.24842097342236732, 1, 376187614, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 3.762454945876616, 41.466828363126844, -2871.060701961974, -0.24842097342236732, 1, 376195533, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 4.780221910498942, 41.44060726584456, -2870.802534563328, -0.24842097342236732, 1, 376203452, new Sizes { ["n"] = 1 });
            yield return new Placement("lowwall", -2.7305324379115357, 41.75713368525343, -2873.0897262120025, -0.3595560698381141, 1, 605087249, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", -7.822904184242219, 41.92787861716887, -2874.8124255538373, -0.14001551496737058, 0.9, 442515647, new Sizes { ["pose"] = 1 });
            yield return new Placement("gibbet", -14.31841865494441, 42.24051259995302, -2877.2299974821694, -0.6827414775659719, 1, 557572107);
            yield return new Placement("cairn", -53.65950990435728, 43.05025765580809, -2879.044180863227, 2.520848913910353, 1, 108997296);
            yield return new Placement("lychlamp", -67.15655357531568, 43.242227774832585, -2894.052735284733, -0.053238831374990636, 1, 277654858);
            yield return new Placement("cairn", -89.06604988828845, 43.27376382495067, -2890.955977242044, 2.74450696174756, 1, 145210047);
            yield return new Placement("lowwall", -103.20902364974235, 42.98023763912433, -2896.3462576684274, 2.7602030923778798, 1, 973367434, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", -108.40445979043214, 42.80667430905252, -2897.897209323742, 3.1611025016349505, 0.9, 151716309, new Sizes { ["pose"] = 4 });
            yield return new Placement("crosses", -120.35681091349201, 42.162595293675444, -2913.2377987687464, -0.41560925745105065, 1, 195687179, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -119.39619688408472, 42.19269652278058, -2912.8138640019415, -0.41560925745105065, 1, 195695098, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -118.43558285467742, 42.22314095843996, -2912.3899292351366, -0.41560925745105065, 1, 195703017, new Sizes { ["n"] = 1 });
            yield return new Placement("statue", -135.7514514620863, 41.76335216534513, -2907.824442260367, 2.8609039379554617, 1, 898664397, new Sizes { ["pose"] = 4 });
            yield return new Placement("lowwall", -139.933427667624, 41.67953739163048, -2909.2753592962094, 2.71727122879588, 1, 307081227, new Sizes { ["len"] = 4 });
            yield return new Placement("lychlamp", -145.65126291517709, 41.311764290156376, -2921.3983842309162, -0.46306143490909324, 1, 374072555);
            yield return new Placement("crosses", -150.4439158923759, 41.07694232232776, -2924.2732706358697, -0.25182092511665377, 1, 320269032, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -149.42703256526715, 41.11502162318933, -2924.0116443775387, -0.25182092511665377, 1, 320276951, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -148.4101492381584, 41.15638204643959, -2923.7500181192077, -0.25182092511665377, 1, 320284870, new Sizes { ["n"] = 1 });
            yield return new Placement("lowwall", -160.16660093347252, 41.10789854982772, -2917.17378236115, 2.839141809033811, 1, 327837015, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", -165.2650954248072, 40.90978188953859, -2919.0803853270004, 2.721563954613125, 0.9, 675048232, new Sizes { ["pose"] = 0 });
            yield return new Placement("shrine", -187.098590917313, 40.61977728310874, -2941.062077967358, -0.4915178049808753, 0.86, 420926020);
            yield return new Placement("lowwall", -202.64057792884824, 40.36892885500748, -2937.343269928328, 2.5680115279956595, 1, 519341319, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", -207.5483321941743, 40.250920375290235, -2939.92805654238, 2.3818622676571803, 0.9, 540728493, new Sizes { ["pose"] = 2 });
            yield return new Placement("lychlamp", -214.77025969481497, 40.05919331184765, -2945.3877076582667, 2.4283766280778685, 1, 701182035);
            yield return new Placement("wheelpole", -222.9655659688617, 39.85718570065656, -2963.1093863091496, -0.6531670660897759, 1, 745158135);
            yield return new Placement("barricade", -226.12708295711383, 39.56373058913862, -2964.736243507878, -0.8196414075628219, 1, 473138232, new Sizes { ["w"] = 2.5 });
            yield return new Placement("crosses", -242.90712718270325, 38.94193993485231, -2964.9772872766475, 2.594624442892922, 1, 940705704, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -243.80393772574755, 38.93224120067343, -2965.523392440407, 2.594624442892922, 1, 940713623, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -244.70074826879184, 38.92204274648829, -2966.0694976041664, 2.594624442892922, 1, 940721542, new Sizes { ["n"] = 1 });
            yield return new Placement("cairn", -252.83630593975653, 38.32550024526642, -2974.9928838501314, 2.671779972877624, 1, 817641366);
            yield return new Placement("wheelpole", -258.2857097224863, 37.39740071403249, -2996.1994813385136, -0.8581767781524917, 1, 911571149);
            yield return new Placement("barricade", -260.457683308371, 37.18125400178629, -2998.9918498250504, -1.0623450103815788, 1, 422534703, new Sizes { ["w"] = 2.5 });
            yield return new Placement("lychlamp", -273.50786565699326, 36.70276144553267, -3000.317577004761, 2.44216086187428, 1, 335527736);
            yield return new Placement("crosses", -276.4105295926446, 36.46718622857837, -3002.5876092839108, 2.1778682324689593, 1, 534854852, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -277.00951784370943, 36.42503155200395, -3003.4499972911826, 2.1778682324689593, 1, 534862771, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -277.60850609477427, 36.38186943922778, -3004.3123852984545, 2.1778682324689593, 1, 534870690, new Sizes { ["n"] = 1 });
            yield return new Placement("fallen", -274.14612651978524, 36.27190634627659, -3018.6639824335894, 0.4726027402996791, 1, 709545119);
            yield return new Placement("crosses", -285.1465758524836, 35.6984724580639, -3035.093738397136, -1.1719840143286109, 1, 732111113, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -284.7388355104727, 35.68846527912324, -3034.1261394029775, -1.1719840143286109, 1, 732119032, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -284.3310951684619, 35.678038222768464, -3033.1585404088187, -1.1719840143286109, 1, 732126951, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -283.92335482645103, 35.67093675039326, -3032.1909414146603, -1.1719840143286109, 1, 732134870, new Sizes { ["n"] = 1 });
            yield return new Placement("lowwall", -301.4992539189074, 35.55522845556045, -3040.487796676438, 2.0034818904156304, 1, 51508084, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", -304.35959869310165, 35.49815530280128, -3045.1517581288294, 2.003351129732725, 0.9, 461560390, new Sizes { ["pose"] = 0 });
            yield return new Placement("gibbet", -308.609715271179, 35.588318543377426, -3052.222974988797, 1.9756525014040724, 1, 510811694);
            yield return new Placement("lychlamp", -305.0203242831965, 35.42675821353785, -3067.2601350217365, -1.358060823996856, 1, 174865131);
            yield return new Placement("crosses", -306.4081610787125, 35.391098034215965, -3072.633561527907, -1.3269475792318568, 1, 381447678, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -306.1546498228099, 35.37696871688081, -3071.614624806059, -1.3269475792318568, 1, 381455597, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -305.9011385669073, 35.36967654514077, -3070.595688084211, -1.3269475792318568, 1, 381463516, new Sizes { ["n"] = 1 });
            yield return new Placement("cairn", -309.18328313471125, 35.58627565990363, -3080.128190984952, -1.1549762258862717, 1, 806613200);
            yield return new Placement("crosses", -315.07238579798036, 35.68596228074108, -3096.117003073216, -1.2132752328000622, 1, 915165343, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -314.70493498729144, 35.67683563725207, -3095.1333975111515, -1.2132752328000622, 1, 915173262, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -314.3374841766025, 35.66843892214686, -3094.149791949087, -1.2132752328000622, 1, 915181181, new Sizes { ["n"] = 1 });
            yield return new Placement("gibbet", -322.3938956495175, 36.47810061035729, -3124.0702136155587, -1.5733659923927998, 1, 121999723);
            yield return new Placement("lychlamp", -333.96740990440844, 36.75319995071747, -3137.0195276615946, 1.6485287300606666, 1, 218718627);
            yield return new Placement("lowwall", -332.755253950453, 38.34360287603812, -3170.689716039161, 1.4326763566815253, 1, 668349843, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", -331.87016044736504, 38.67339726810584, -3176.145553655789, 1.4371988674037413, 0.9, 425436199, new Sizes { ["pose"] = 1 });
            yield return new Placement("shrine", -328.32457040509183, 39.74220517440041, -3191.009842669924, 1.391430572295145, 0.86, 896993397);
            yield return new Placement("gibbet", -321.86508882426506, 40.93385019272317, -3208.816349915063, 0.8906469074909158, 1, 145590823);
            yield return new Placement("lychlamp", -305.03105798288306, 41.77088848392286, -3221.7568671256977, -1.9405973407650625, 1, 456249492);
            yield return new Placement("crosses", -302.08735342400826, 41.903061996200606, -3226.379131462461, -1.884281681138492, 1, 988964223, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -302.41114822063764, 41.86171822581925, -3225.3803036846757, -1.884281681138492, 1, 988972142, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -302.734943017267, 41.828094926255964, -3224.3814759068905, -1.884281681138492, 1, 988980061, new Sizes { ["n"] = 1 });
            yield return new Placement("deadcart", -306.41869463577933, 42.39233709964009, -3239.9133311996115, 2.6605821119339006, 1, 647366056, new Sizes { ["n"] = 0 });
            yield return new Placement("cairn", -298.64300683929935, 42.49604732029565, -3251.7597056128484, 0.7910240653311652, 1, 979313357);
            yield return new Placement("lowwall", -291.1738125594962, 42.57987909565841, -3262.4934711257874, 0.9664014523202651, 1, 990763322, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", -288.08478173074786, 42.41865698593331, -3267.0994243098276, 0.914291075947828, 0.9, 50813174, new Sizes { ["pose"] = 2 });
            yield return new Placement("crosses", -271.1562528117657, 42.0650008849899, -3270.481860317129, -2.4821073033966194, 1, 254009886, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -271.98607586246476, 42.057922218805246, -3269.838514605611, -2.4821073033966194, 1, 254017805, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -272.8158989131638, 42.056891086844566, -3269.195168894093, -2.4821073033966194, 1, 254025724, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -273.64572196386285, 42.05706831973252, -3268.5518231825754, -2.4821073033966194, 1, 254033643, new Sizes { ["n"] = 1 });
            yield return new Placement("lychlamp", -265.6927465542742, 41.59217165319894, -3279.932730198447, -2.0522521269365877, 1, 76850465);
            yield return new Placement("crosses", -261.3942415466376, 41.27859190738062, -3283.4621216120913, -2.3228981378670763, 1, 137454821, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -262.1115754279407, 41.3243689572836, -3282.695354305319, -2.3228981378670763, 1, 137462740, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -262.8289093092438, 41.37030502661297, -3281.928586998547, -2.3228981378670763, 1, 137470659, new Sizes { ["n"] = 1 });
            yield return new Placement("shrine", -250.75738054078104, 40.79049287465495, -3294.1210827239174, -2.2710136125431677, 0.86, 813559583);
            yield return new Placement("lowwall", -214.89395694428072, 37.9542123266296, -3324.327384414408, -2.5181563806450837, 1, 714328670, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", -210.24182205751242, 37.65090949176108, -3326.844509623737, -2.615801223701369, 0.9, 566383344, new Sizes { ["pose"] = 4 });
            yield return new Placement("statue", -202.02720650708466, 36.75946296956945, -3342.8182045362464, 0.559988654271514, 1, 832164171, new Sizes { ["pose"] = 4 });
            yield return new Placement("lowwall", -197.8427371073481, 36.473333055361245, -3344.467183417825, 0.3839314078632945, 1, 436824271, new Sizes { ["len"] = 4 });
            yield return new Placement("lychlamp", -187.83601014994176, 35.816839001661165, -3347.8895379966602, 0.6215117569306544, 1, 203698658);
            yield return new Placement("crosses", -184.72449035442568, 35.51177181450781, -3349.5818673713175, 0.34967663751869377, 1, 898180407, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -183.73803263320536, 35.448413430037206, -3349.9415911045417, 0.34967663751869377, 1, 898188326, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -182.75157491198505, 35.38781774610893, -3350.301314837766, 0.34967663751869377, 1, 898196245, new Sizes { ["n"] = 1 });
            yield return new Placement("wheelpole", -170.2071500554572, 35.040836770894536, -3344.42529639996, -2.814295976990283, 1, 924380529);
            yield return new Placement("barricade", -166.83923733711714, 34.77255750022483, -3345.532910951432, -3.1540405911553866, 1, 139930356, new Sizes { ["w"] = 2.5 });
            yield return new Placement("fallen", -161.05926729003465, 34.33553544578199, -3359.0818962401668, 2.1193894974913534, 1, 626357306);
            yield return new Placement("gibbet", -121.11648250949509, 32.70963753949919, -3357.507383685213, -2.8969428539660442, 1, 861589480);
            yield return new Placement("lychlamp", -111.13636543770312, 32.04965948360063, -3370.06040602697, 0.20507589564742837, 1, 332984544);
            yield return new Placement("wheelpole", -93.82395165117441, 31.62524170543054, -3364.7471903047285, -2.911976437817596, 1, 988691068);
            yield return new Placement("barricade", -90.2755563526085, 31.46287545558178, -3365.3831046159203, -3.190045338277547, 1, 514510183, new Sizes { ["w"] = 2.5 });
            yield return new Placement("wheelpole", -77.9373882227695, 31.19448867730266, -3367.9284721891113, -2.9070503841172237, 1, 803161892);
            yield return new Placement("barricade", -74.51004963142081, 30.936240345260835, -3369.1338773531597, -3.134255151312666, 1, 501737720, new Sizes { ["w"] = 2.5 });
            yield return new Placement("fallen", -61.00311469947604, 30.45123676345583, -3384.077447473018, 2.03732797700165, 1, 434658438);
            yield return new Placement("wheelpole", -45.70658022353427, 29.95477272896989, -3387.2231732900746, 0.2795032897442327, 1, 548759285);
            yield return new Placement("barricade", -42.23817268203194, 29.75663769711195, -3388.0434504960726, 0.38958608675319784, 1, 482233622, new Sizes { ["w"] = 2.5 });
            yield return new Placement("lychlamp", -23.071986176799868, 29.280967643707243, -3384.375623941991, -2.9835596575269068, 1, 521198009);
            yield return new Placement("crosses", -17.365977386655068, 29.144705880975703, -3385.02164833099, -2.813054065937496, 1, 887853935, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -18.359818024934274, 29.159087001218683, -3384.682855199854, -2.813054065937496, 1, 887861854, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -19.35365866321348, 29.174917788161018, -3384.3440620687184, -2.813054065937496, 1, 887869773, new Sizes { ["n"] = 1 });
            yield return new Placement("gibbet", -3.853737886182448, 29.244327786111725, -3389.5970833106085, -2.532475693799673, 1, 21675968);
            yield return new Placement("crosses", 7.7572086862001814, 29.111658094887915, -3405.023613122616, 0.3032990956623523, 1, 98212072, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 8.759282845836102, 29.124748411600514, -3405.3372169787626, 0.3032990956623523, 1, 98219991, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 9.761357005472023, 29.138010626771003, -3405.6508208349087, 0.3032990956623523, 1, 98227910, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 10.763431165107944, 29.15316183517096, -3405.9644246910552, 0.3032990956623523, 1, 98235829, new Sizes { ["n"] = 1 });
            yield return new Placement("statue", 23.925361472319615, 29.384609115658222, -3398.59888831293, -2.5668516056790467, 1, 518627835, new Sizes { ["pose"] = 0 });
            yield return new Placement("lowwall", 28.082023260514383, 29.51811347936675, -3400.0216549388892, -2.9373295365374745, 1, 188786482, new Sizes { ["len"] = 4 });
            yield return new Placement("shrine", 34.72796541105001, 29.825366525310503, -3412.9809972123367, 0.2947371796203361, 0.86, 998096160);
            yield return new Placement("lychlamp", 52.13371856295282, 29.890533610918737, -3407.669928655351, -2.776346152720277, 1, 785676491);
            yield return new Placement("crosses", 57.74115271899258, 29.868064187511514, -3408.245941965401, -2.954848059530021, 1, 904623015, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 56.70940818391907, 29.854412766797992, -3408.050997834056, -2.954848059530021, 1, 904630934, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 55.67766364884555, 29.84254223663677, -3407.856053702711, -2.954848059530021, 1, 904638853, new Sizes { ["n"] = 1 });
            yield return new Placement("cairn", 77.18203868418458, 29.8839532059162, -3413.6662843986337, -2.8465412408157187, 1, 100446647);
            yield return new Placement("statue", 86.78674060652305, 29.40011706593979, -3427.3975203747555, 0.24230851269929363, 1, 159115364, new Sizes { ["pose"] = 3 });
            yield return new Placement("lowwall", 90.90818460342722, 29.353291399195296, -3428.8866199614768, 0.35100842300643875, 1, 544897281, new Sizes { ["len"] = 4 });
            yield return new Placement("shrine", 100.38049358131056, 28.95897288680234, -3432.5815782461186, 0.24834205095957818, 0.86, 302030704);
            yield return new Placement("lychlamp", 115.188545322519, 28.10042927388636, -3427.185743366132, -2.7400913717124014, 1, 614368619);
            yield return new Placement("crosses", 120.90224504784234, 27.72864731613458, -3427.801523029675, -2.877851094412584, 1, 323067013, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 119.88855264723293, 27.78207232978905, -3427.5277937529313, -2.877851094412584, 1, 323074932, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 118.87486024662351, 27.83487916078186, -3427.2540644761875, -2.877851094412584, 1, 323082851, new Sizes { ["n"] = 1 });
            yield return new Placement("shrine", 127.16193765460913, 27.247875540629455, -3442.2192608172477, 0.29930304928861723, 0.86, 456244729);
            yield return new Placement("cairn", 144.463596186079, 26.051910139998988, -3449.771280384584, 0.4814651663080807, 1, 206651865);
            yield return new Placement("statue", 158.55927845369874, 25.384326660057216, -3456.562658348427, 0.7216924521198931, 1, 444427701, new Sizes { ["pose"] = 3 });
            yield return new Placement("lowwall", 162.66209200019122, 25.178734121679017, -3458.049527939886, 0.5174836164330325, 1, 855032742, new Sizes { ["len"] = 4 });
            yield return new Placement("crosses", 183.1151268319256, 24.763185640895266, -3457.441348722071, -2.588490265425117, 1, 334215212, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 182.22168304646385, 24.768327000413244, -3456.889752672212, -2.588490265425117, 1, 334223131, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 181.32823926100212, 24.77755149233112, -3456.3381566223534, -2.588490265425117, 1, 334231050, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 180.43479547554037, 24.788677335460818, -3455.7865605724946, -2.588490265425117, 1, 334238969, new Sizes { ["n"] = 1 });
            yield return new Placement("lychlamp", 190.0503741176738, 24.63848678700733, -3464.6279034482395, -2.7838633170238922, 1, 513676097);
            yield return new Placement("crosses", 195.04685360243968, 24.589673010387223, -3467.3746434394866, -2.4095128190895685, 1, 136497004, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 194.26587849861474, 24.58970514623137, -3466.672804506963, -2.4095128190895685, 1, 136504923, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 193.4849033947898, 24.590305858966914, -3465.9709655744396, -2.4095128190895685, 1, 136512842, new Sizes { ["n"] = 1 });
            yield return new Placement("shrine", 195.3047695855243, 24.938162617658513, -3481.514429465355, 0.7028028489252556, 0.86, 335524699);
            yield return new Placement("crosses", 219.28607507500405, 25.73170216490814, -3503.706199488059, 0.6584051471612418, 1, 739565454, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 220.11659258542142, 25.76040490475424, -3504.348648447036, 0.6584051471612418, 1, 739573373, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 220.94711009583878, 25.79314421927582, -3504.9910974060126, 0.6584051471612418, 1, 739581292, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 237.988323116192, 26.441586861684346, -3508.0594286536625, -2.231428541112685, 1, 587528817, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 237.3440261336915, 26.39134258274398, -3507.2303439786497, -2.231428541112685, 1, 587536736, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 236.69972915119098, 26.346030712910782, -3506.4012593036373, -2.231428541112685, 1, 587544655, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 236.0554321686905, 26.300665700910056, -3505.5721746286245, -2.231428541112685, 1, 587552574, new Sizes { ["n"] = 1 });
            yield return new Placement("lychlamp", 241.1226996602914, 27.354453196089107, -3525.8875269338146, 0.593378732543463, 1, 188913574);
            yield return new Placement("crosses", 259.0987222822286, 28.169488456318028, -3532.5150946758563, -2.2102733090972304, 1, 719103129, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 258.47210764033315, 28.117463018442457, -3531.6725662843096, -2.2102733090972304, 1, 719111048, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 257.8454929984377, 28.06484737255174, -3530.830037892763, -2.2102733090972304, 1, 719118967, new Sizes { ["n"] = 1 });
            yield return new Placement("fallen", 270.0269343324439, 29.243809544975367, -3546.966484144847, -3.53489984813387, 1, 192208613);
            yield return new Placement("fallen", 287.5352900860325, 30.53408457643985, -3576.7659176072666, -3.3487280969447077, 1, 344684877);
            yield return new Placement("fallen", 292.4709924851517, 30.8911268095249, -3587.23067048348, -3.2863892545810485, 1, 472075020);
            yield return new Placement("lychlamp", 297.5474785489073, 31.325482922760656, -3605.7643794459254, -1.8687323569938838, 1, 153246288);
            yield return new Placement("crosses", 300.401567961403, 31.45841701528616, -3610.7963726640796, -1.9526798105661032, 1, 719598000, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 300.01026557941486, 31.417085213171607, -3609.822010079694, -1.9526798105661032, 1, 719605919, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 299.61896319742675, 31.375134319076427, -3608.847647495308, -1.9526798105661032, 1, 719613838, new Sizes { ["n"] = 1 });
            yield return new Placement("cairn", 291.57315639464747, 31.773462596684958, -3620.4618225400154, 1.6045380106071625, 1, 939171272);
            yield return new Placement("gibbet", 305.3355718792293, 33.36521090004893, -3656.5519918081104, -1.332493430859809, 1, 923494860);
            yield return new Placement("deadcart", 292.0484801464488, 34.02148935793117, -3671.1070168421725, 3.1307235858209865, 1, 377093665, new Sizes { ["n"] = 3 });
            yield return new Placement("lychlamp", 297.59528097526686, 34.7676484263532, -3690.1813506791264, -1.0185644527566327, 1, 41393358);
            yield return new Placement("crosses", 296.68973079589404, 34.960907134570576, -3695.7975968866217, -1.326209530468538, 1, 151052498, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 296.94399400767, 34.90539086159333, -3694.778847545941, -1.326209530468538, 1, 151060417, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 297.198257219446, 34.85070475006814, -3693.7600982052604, -1.326209530468538, 1, 151068336, new Sizes { ["n"] = 1 });
            yield return new Placement("gibbet", 294.0138993328925, 35.7128360182033, -3705.245803690506, -1.4362228052076198, 1, 360482475);
            yield return new Placement("fallen", 276.7639778864353, 36.64921120638743, -3716.4184599299992, 0.11750131507535833, 1, 350975292);
            yield return new Placement("crosses", 271.05914126861256, 37.25942343041791, -3729.2350005340872, 1.8907849368409173, 1, 804933475, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 270.7288577323222, 37.293997720319005, -3730.231701485053, 1.8907849368409173, 1, 804941394, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 270.3985741960318, 37.331098279055034, -3731.2284024360183, 1.8907849368409173, 1, 804949313, new Sizes { ["n"] = 1 });
            yield return new Placement("statue", 261.29313336912134, 38.52018445917842, -3748.334730816897, 2.008398272892112, 1, 498992333, new Sizes { ["pose"] = 4 });
            yield return new Placement("lowwall", 259.2251248440083, 38.80220143183086, -3752.1459185037525, 2.04706888102924, 1, 965815272, new Sizes { ["len"] = 4 });
            yield return new Placement("lychlamp", 261.8119490701141, 39.24791389215872, -3765.408656492806, -1.288768515988038, 1, 386203128);
            yield return new Placement("crosses", 259.3824835145392, 39.47413770768954, -3770.512904411523, -1.1414319908577812, 1, 5958888, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 259.8195910819929, 39.41979138800966, -3769.55821232793, -1.1414319908577812, 1, 5966807, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 260.25669864944655, 39.364906088472516, -3768.6035202443372, -1.1414319908577812, 1, 5974726, new Sizes { ["n"] = 1 });
            yield return new Placement("fallen", 235.5433373207785, 40.86094327525935, -3783.720652105641, 0.6320357876345877, 1, 827312886);
            yield return new Placement("lowwall", 224.40135093081548, 41.591062282562994, -3798.6012731630067, 2.290662005346532, 1, 707374359, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", 220.63195353315123, 41.72305957942954, -3802.369311842834, 2.5994508544462653, 0.9, 443819172, new Sizes { ["pose"] = 4 });
            yield return new Placement("crosses", 218.13883804638633, 42.04927085371981, -3819.5128161144335, -0.8061457450832944, 1, 933209187, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 218.86573718309438, 42.01845375105646, -3818.755110601023, -0.8061457450832944, 1, 933217106, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 219.59263631980244, 41.988336992195514, -3817.997405087612, -0.8061457450832944, 1, 933225025, new Sizes { ["n"] = 1 });
            yield return new Placement("lychlamp", 198.17123016657916, 42.5480149786567, -3824.0301038668827, 2.3371869124656133, 1, 371036194);
            yield return new Placement("deadcart", 190.57275020087636, 42.87788108778184, -3840.7703291541848, 1.2293624372285645, 1, 892998953, new Sizes { ["n"] = 4 });
            yield return new Placement("fallen", 172.9832232600184, 43.13125199226578, -3850.457502836705, -1.9990654646880992, 1, 77485279);
            yield return new Placement("statue", 161.43721170543026, 42.94139653747426, -3853.9064835960694, -0.44849705662790784, 1, 565876549, new Sizes { ["pose"] = 4 });
            yield return new Placement("lowwall", 157.33903889088674, 43.08351394223623, -3855.6837566042527, -0.36792746627098794, 1, 164597638, new Sizes { ["len"] = 4 });
            yield return new Placement("lowwall", 141.50041480866545, 42.97016493534226, -3850.8007804210188, 2.9069045276890053, 1, 121374083, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", 136.40560534151717, 42.83264221411134, -3852.307236430658, 2.718715215526915, 0.9, 439276891, new Sizes { ["pose"] = 4 });
            yield return new Placement("lychlamp", 129.1538677169813, 42.61009034300934, -3864.603315472751, -0.1915060271572832, 1, 43958895);
            yield return new Placement("crosses", 124.17242245830566, 42.456267322176075, -3867.351753726856, -0.42363495199503154, 1, 391817020, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 125.12960321603305, 42.46424305502959, -3866.9201231011625, -0.42363495199503154, 1, 391824939, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 126.08678397376043, 42.47481850600481, -3866.4884924754692, -0.42363495199503154, 1, 391832858, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 97.30761161511488, 41.85310641034789, -3863.785360689213, 2.8909904651142977, 1, 330557218, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 96.29041018977571, 41.82866726268105, -3864.045747440581, 2.8909904651142977, 1, 330565137, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 95.27320876443653, 41.80523526211504, -3864.3061341919492, 2.8909904651142977, 1, 330573056, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 94.25600733909737, 41.78255295124657, -3864.5665209433173, 2.8909904651142977, 1, 330580975, new Sizes { ["n"] = 1 });
            yield return new Placement("lowwall", 87.11488695485609, 41.669924622825285, -3877.545993398207, -0.3034186308859228, 1, 122098044, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", 81.990920904835, 41.51559197647818, -3879.2249621194433, -0.44379259180965924, 0.9, 157789335, new Sizes { ["pose"] = 1 });
            yield return new Placement("deadcart", 67.30968590512767, 41.27577378542562, -3883.9837407576797, 1.2499669499852801, 1, 273167808, new Sizes { ["n"] = 3 });
            yield return new Placement("lychlamp", 47.346604507909916, 40.930240034022965, -3889.0777534011427, -0.44909142624823495, 1, 298046585);
            yield return new Placement("gibbet", 13.497371816132045, 40.87193188182181, -3892.0391026878347, 2.466227354227553, 1, 607557074);
            yield return new Placement("statue", 5.273121130979179, 40.60583331264242, -3908.295084526335, -0.3847841586786366, 1, 898932209, new Sizes { ["pose"] = 2 });
            yield return new Placement("lowwall", 1.2011431295238482, 40.609455506721254, -3910.0597893145114, -0.3987079477741842, 1, 871062322, new Sizes { ["len"] = 4 });
            yield return new Placement("crosses", -10.80685814746648, 40.345224606373016, -3904.545162642497, 2.6736098913343147, 1, 116963420, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -11.743962202989326, 40.330690675010835, -3905.018803845437, 2.6736098913343147, 1, 116971339, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -12.681066258512171, 40.31617397255308, -3905.4924450483777, 2.6736098913343147, 1, 116979258, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -13.618170314035018, 40.30156503726454, -3905.966086251318, 2.6736098913343147, 1, 116987177, new Sizes { ["n"] = 1 });
            yield return new Placement("lychlamp", -23.221822962287956, 40.16328915603219, -3921.327345045046, -0.5689917227224722, 1, 269746017);
            yield return new Placement("crosses", -27.649794966813516, 40.040432431271626, -3924.863527230813, -0.28917760182810714, 1, 573239717, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -26.643392312887638, 40.07467832033861, -3924.5641049568067, -0.28917760182810714, 1, 573247636, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -25.63698965896176, 40.11288122612061, -3924.2646826828004, -0.28917760182810714, 1, 573255555, new Sizes { ["n"] = 1 });
            yield return new Placement("statue", -41.45920243397184, 40.00369002771148, -3919.5446425935615, 2.4026977870085995, 1, 609432023, new Sizes { ["pose"] = 0 });
            yield return new Placement("lowwall", -45.25406730279993, 40.06000080340319, -3921.8214708025284, 2.738626941340149, 1, 981001303, new Sizes { ["len"] = 4 });
            yield return new Placement("deadcart", -58.35856689526397, 39.9323805226625, -3927.752473775968, 4.3074630997835195, 1, 346378095, new Sizes { ["n"] = 4 });
            yield return new Placement("fallen", -74.93518561369113, 39.96120212435772, -3935.7483626668377, 1.2459849165635004, 1, 691859762);
            yield return new Placement("shrine", -82.46884669678862, 40.158495085312985, -3953.4010171625705, -0.6590804547935709, 0.86, 781654613);
            yield return new Placement("lychlamp", -99.79975657786085, 40.31305432119025, -3962.256806171173, -0.6006050531768297, 1, 795171935);
            yield return new Placement("crosses", -104.12154107255786, 40.33817446995895, -3965.6958722378804, -0.6513021779719126, 1, 506085984, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -103.28648125596821, 40.319391246564344, -3965.0593385759917, -0.6513021779719126, 1, 506093903, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -102.45142143937856, 40.299906306915275, -3964.422804914103, -0.6513021779719126, 1, 506101822, new Sizes { ["n"] = 1 });
            yield return new Placement("fallen", -108.94742122516274, 40.74988737004577, -3970.527732618095, -2.041597749308552, 1, 582109601);
            yield return new Placement("cairn", -130.5301730701429, 40.90849248687976, -3972.3914787855206, 2.175940666180545, 1, 785331258);
            yield return new Placement("cairn", -135.39455979160343, 41.20508577075024, -3989.7054247156575, -0.7893664860076796, 1, 49810876);
            yield return new Placement("lowwall", -148.16535911739805, 41.71259602807492, -4002.8579002706347, -0.9162835047772275, 1, 41238485, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", -151.3535241538237, 41.87784354658593, -4007.051441407399, -0.8607706519314171, 0.9, 41594915, new Sizes { ["pose"] = 2 });
            yield return new Placement("lychlamp", -165.30079205093716, 42.16865983709216, -4010.181764968332, 2.154920398550314, 1, 712190992);
            yield return new Placement("crosses", -168.00146447838156, 42.23509978374457, -4012.6933985830024, 2.2968229406098843, 1, 387169427, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -168.69856316695214, 42.28710097552363, -4013.4786077388285, 2.2968229406098843, 1, 387177346, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -169.39566185552272, 42.34165401618775, -4014.2638168946546, 2.2968229406098843, 1, 387185265, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -179.68505328398695, 43.337345988587046, -4033.09794013913, 1.971930922458994, 1, 126564466, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -180.09503956339324, 43.39423265762229, -4034.0645896364654, 1.971930922458994, 1, 126572385, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -180.5050258427995, 43.451270087155294, -4035.0312391338007, 1.971930922458994, 1, 126580304, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -180.9150121222058, 43.498903875615376, -4035.997888631136, 1.971930922458994, 1, 126588223, new Sizes { ["n"] = 1 });
            yield return new Placement("deadcart", -175.31122376532062, 44.34946846209404, -4051.8091947010957, 0.7771613255442087, 1, 31642083, new Sizes { ["n"] = 3 });
            yield return new Placement("cairn", -180.59545674980046, 45.04322312008149, -4065.3022966884037, -1.4166536279461184, 1, 485739420);
            yield return new Placement("lychlamp", -186.34267952304774, 46.09761894722954, -4083.585067459924, -1.049940601352639, 1, 595662384);
            yield return new Placement("cairn", -189.44805642003564, 46.95930520039151, -4108.492428554963, -1.6537688654777296, 1, 450887144);
            yield return new Placement("lowwall", -191.64166719612942, 47.133975722956464, -4123.643971200819, -1.574076416015443, 1, 358693214, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", -191.7402908576317, 47.131980472705024, -4128.867167966584, -1.6496539621577535, 0.9, 579287119, new Sizes { ["pose"] = 4 });
            yield return new Placement("deadcart", -202.75443205590994, 47.225476561531984, -4141.585387292337, 3.1427650177619735, 1, 903231749, new Sizes { ["n"] = 0 });
            yield return new Placement("lychlamp", -201.0206405897126, 47.104390129906, -4152.9968220541905, 1.4471726933552245, 1, 622142149);
            yield return new Placement("statue", -200.04112366304605, 47.24414798959238, -4172.511805884482, 1.5214755994346727, 1, 317427904, new Sizes { ["pose"] = 3 });
            yield return new Placement("lowwall", -198.58612972701215, 47.27629735511713, -4176.851134399932, 1.411334926612558, 1, 154865316, new Sizes { ["len"] = 4 });
            yield return new Placement("cairn", -189.1548460387517, 48.03112416088723, -4206.5573767816695, 1.0692582271432198, 1, 687984102);
            yield return new Placement("statue", -169.8378190622976, 49.54234448917456, -4218.134704625855, -2.519007799560698, 0.9, 749142088, new Sizes { ["pose"] = 0 });
            yield return new Placement("lychlamp", -174.10005969973554, 50.188969818592966, -4228.475612691701, 1.140784614525495, 1, 381082128);
            yield return new Placement("lychlamp", -125.29590156452224, 65.69961367954193, -4277.311581054535, 0.8020364466187503, 1, 736845430);
            yield return new Placement("gibbet", -89.00172649355612, 75.62461899978231, -4306.422499791111, 0.2855292859516366, 1, 643304858);
            yield return new Placement("lowwall", -67.99380001805677, 76.87920212775934, -4308.300509372362, -2.5325184732466735, 1, 139434888, new Sizes { ["len"] = 5.6 });
            yield return new Placement("statue", -63.46251947637629, 77.09055158874523, -4311.230991333696, -2.1824898481504253, 0.9, 855037548, new Sizes { ["pose"] = 4 });
            yield return new Placement("lychlamp", -62.52727402774963, 77.16479602236411, -4323.479745665389, 0.8990246291750317, 1, 364571752);
            yield return new Placement("crosses", -60.156793173736304, 77.14880044616353, -4326.493922932125, 0.4813401661845135, 1, 582085143, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -59.226099144869636, 77.14712327211795, -4326.980038787279, 0.4813401661845135, 1, 582093062, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", -58.29540511600297, 77.12615229074567, -4327.466154642433, 0.4813401661845135, 1, 582100981, new Sizes { ["n"] = 1 });
            yield return new Placement("statue", -45.62354854211751, 77.03505124873564, -4334.720880945309, 0.27009215467452563, 1, 217287380, new Sizes { ["pose"] = 4 });
            yield return new Placement("lowwall", -41.5159964292462, 77.07327600733045, -4336.77659292515, 0.42339673820943813, 1, 17640005, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", -28.1389788271139, 76.86958082368686, -4342.901578359101, 0.3289051844249784, 1, 595167896, new Sizes { ["pose"] = 0 });
            yield return new Placement("lowwall", -24.119919542316403, 77.02505243808845, -4344.852177656325, 0.458059849926662, 1, 66052226, new Sizes { ["len"] = 4 });
            yield return new Placement("deadcart", -5.761360645302885, 77.51060581676899, -4340.824710995989, -0.9352354097602473, 1, 819346950, new Sizes { ["n"] = 3 });
            yield return new Placement("lychlamp", 18.478383544694317, 80.03899366319496, -4360.118850423923, 0.541361043457541, 1, 96529177);
            yield return new Placement("crosses", 21.414043357619697, 80.48813225887093, -4362.234527312586, 0.5328402185130177, 1, 755413848, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 22.318479513210228, 80.65226697468758, -4362.767908265058, 0.5328402185130177, 1, 755421767, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 23.22291566880076, 80.82999664495318, -4363.301289217531, 0.5328402185130177, 1, 755429686, new Sizes { ["n"] = 1 });
            yield return new Placement("wheelpole", 34.971677994233396, 82.35169551071259, -4355.891550708657, -2.801725484415694, 1, 138844087);
            yield return new Placement("barricade", 38.33128120127673, 82.88589617006693, -4357.239143603007, -1.9646484915620785, 1, 908248167, new Sizes { ["w"] = 2.5 });
            yield return new Placement("lychlamp", 78.07444741207401, 92.77694870082712, -4383.575564681297, 0.4308989158684546, 1, 703659501);
            yield return new Placement("crosses", 80.55748885855222, 93.46604783291843, -4385.868471857343, 0.5906936925501404, 1, 357272128, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 81.42957112104365, 93.70328170745837, -4386.453256029024, 0.5906936925501404, 1, 357280047, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 82.30165338353508, 93.94507512518987, -4387.038040200704, 0.5906936925501404, 1, 357287966, new Sizes { ["n"] = 1 });
            yield return new Placement("shrine", 102.32032510393505, 98.89665958451666, -4400.646807986118, 0.7925098036718775, 0.86, 671010723);
            yield return new Placement("statue", 122.72263060671966, 101.06884547912955, -4406.061877085123, -2.3678611400118763, 1, 832427328, new Sizes { ["pose"] = 1 });
            yield return new Placement("lowwall", 125.74494927577601, 101.54701776640168, -4409.411149609249, -2.2425304038043548, 1, 743084980, new Sizes { ["len"] = 4 });
            yield return new Placement("statue", 121.8880236425493, 102.15471971815872, -4421.426078370701, 0.7693635960778583, 1, 882937856, new Sizes { ["pose"] = 3 });
            yield return new Placement("lowwall", 125.02093727030665, 102.31688408990495, -4424.413996686777, 0.9735827590581726, 1, 792406091, new Sizes { ["len"] = 4 });
            yield return new Placement("lychlamp", 132.10888522958209, 102.79686470291327, -4433.05743021531, 0.7885933499794696, 1, 460141627);
            yield return new Placement("crosses", 133.28498930274355, 102.7928730535209, -4436.309415705429, 0.9514060688447835, 1, 482291650, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 133.89455503921488, 102.81568353047075, -4437.164359921691, 0.9514060688447835, 1, 482299569, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 134.5041207756862, 102.83959092654626, -4438.019304137953, 0.9514060688447835, 1, 482307488, new Sizes { ["n"] = 1 });
            yield return new Placement("statue", 147.67021146339727, 103.04148009007609, -4440.583771449977, -2.1939594666152145, 1, 877478877, new Sizes { ["pose"] = 0 });
            yield return new Placement("lowwall", 150.07077997377078, 103.25173976418657, -4444.385292883438, -2.075368222781783, 1, 19409478, new Sizes { ["len"] = 4 });
            yield return new Placement("coffins", 154.24232896273875, 103.23039735782332, -4452.143930139104, -0.4459055136294974, 1, 326909982, new Sizes { ["n"] = 2 });
            yield return new Placement("statue", 150.17740629513233, 103.37117497722888, -4468.001045237857, 1.1838831029101802, 1, 84768308, new Sizes { ["pose"] = 3 });
            yield return new Placement("lowwall", 152.3501169070497, 103.45873439972736, -4471.739869499474, 1.1899845951919652, 1, 106204856, new Sizes { ["len"] = 4 });
            yield return new Placement("lychlamp", 170.00521747249724, 104.06654475946125, -4494.729948238103, -2.051942592454873, 1, 253424855);
            yield return new Placement("statue", 173.96123947270715, 104.79217894036779, -4509.366219402146, -1.6431083477272417, 1, 850812988, new Sizes { ["pose"] = 0 });
            yield return new Placement("lowwall", 174.5199095340452, 105.06761011061252, -4513.869839259718, -1.71723546631033, 1, 408274494, new Sizes { ["len"] = 4 });
            yield return new Placement("gibbet", 164.99319001457087, 106.05546050628178, -4529.425968527696, 1.7254810156808604, 1, 246505213);
            yield return new Placement("statue", 174.9132971633029, 106.99122338918174, -4544.886701835912, -1.4852369629642834, 1, 440424212, new Sizes { ["pose"] = 3 });
            yield return new Placement("shrine", 160.82863204890398, 108.18252349506872, -4552.3413408307115, 2.110115189665256, 0.86, 679407609);
            yield return new Placement("lychlamp", 152.57922727899097, 110.20419262986148, -4569.321194668431, 1.9031250260460655, 1, 802890781);
            yield return new Placement("cairn", 137.02567195557089, 112.63033337403613, -4587.275024772608, 1.9782364836997723, 1, 772568990);
            yield return new Placement("lychlamp", 104.16709251941148, 116.41304986174286, -4619.211878509006, 2.191616866771829, 1, 186372967);
            yield return new Placement("crosses", 101.09157379143444, 116.51716292436424, -4620.995109352363, 2.4932901144782424, 1, 52701307, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 100.25460836346171, 116.57554236064081, -4621.629135276422, 2.4932901144782424, 1, 52709226, new Sizes { ["n"] = 1 });
            yield return new Placement("crosses", 99.41764293548898, 116.63580736816965, -4622.263161200481, 2.4932901144782424, 1, 52717145, new Sizes { ["n"] = 1 });
            yield return new Placement("statue", 92.22199156935905, 117.14545299773803, -4629.24033605848, 2.3985229337566976, 1, 261436175, new Sizes { ["pose"] = 2 });
            yield return new Placement("lowwall", 89.1098781477457, 117.35718486737035, -4632.445111445073, 2.407896161481677, 1, 942108271, new Sizes { ["len"] = 4 });
            yield return new Placement("cairn", 78.85578923543657, 117.44448641552209, -4643.300942557626, 2.330603701975946, 1, 994756983);
            yield return new Placement("statue", 78.18462089288607, 117.79765574538563, -4661.183208303516, -1.1138164904632846, 1, 980396606, new Sizes { ["pose"] = 1 });
            yield return new Placement("lowwall", 75.3415932995305, 117.9911119402342, -4664.535338880833, -0.9831365091415329, 1, 51649597, new Sizes { ["len"] = 4 });
            yield return new Placement("wheelpole", 71.09120985081763, 118.04872796694659, -4671.002717550322, -0.9389163083265415, 1, 657830048);
            yield return new Placement("barricade", 68.63710799269148, 118.00207773530866, -4673.620642624109, -0.9090292314100537, 1, 696375737, new Sizes { ["w"] = 2.5 });
            yield return new Placement("rail", 32.4, 118.35862692336785, -4764, 1.5707963267948966, 1, 243340503, new Sizes { ["len"] = 5.4 });
            yield return new Placement("bed", 30.8, 118.29641275479175, -4763.6, 0, 1, 380047149, new Sizes { ["w"] = 1.7, ["d"] = 5 });
            yield return new Placement("urn", 35.4, 118.01797540514934, -4753, 0, 1, 952913972);
            yield return new Placement("rail", 47.6, 118.35862692336785, -4764, 1.5707963267948966, 1, 411937137, new Sizes { ["len"] = 5.4 });
            yield return new Placement("bed", 49.2, 118.29641275479175, -4763.6, 0, 1, 609092395, new Sizes { ["w"] = 1.7, ["d"] = 5 });
            yield return new Placement("urn", 44.6, 118.12527951291597, -4753, 0, 1, 43806259);
            yield return new Placement("statue", 34.4, 118.31711704240197, -4767.4, 1.5707963267948966, 1.15, 971680415, new Sizes { ["pose"] = 0 });
            yield return new Placement("statue", 45.4, 118.31570361785244, -4767.6, -1.5707963267948966, 1.15, 714547659, new Sizes { ["pose"] = 2 });
            yield return new Placement("statue", 34.2, 118.18990973097401, -4760.8, 1.5707963267948966, 1.15, 339094219, new Sizes { ["pose"] = 3 });
            yield return new Placement("statue", 45.8, 118.19002531078716, -4760, -1.5707963267948966, 1.15, 744422599, new Sizes { ["pose"] = 1 });
            yield return new Placement("statue", 59.4, 117.94572222692985, -4758.4, 3.141592653589793, 1.3, 372473017, new Sizes { ["pose"] = 3 });
            yield return new Placement("statue", 27.4, 118.11476003671368, -4765.4, 0.8, 1, 438063639, new Sizes { ["pose"] = 4 });
            yield return new Placement("terrace", 26.4, 118.05999365208423, -4759.4, 0, 1, 1226864, new Sizes { ["w"] = 6, ["d"] = 3, ["h"] = 0.65 });
            yield return new Placement("dead", 26.4, 118.68999365208424, -4759.4, 4.158383592031896, 0.7, 74052460);
            yield return new Placement("lowwall", 52.6, 118.10349633057787, -4754, 0, 1, 364880418, new Sizes { ["len"] = 5.6 });
            yield return new Placement("cage", 30.6, 118.19695563868875, -4769.4, 0, 1, 161094742);
            yield return new Placement("coffins", 24.2, 117.97, -4778.4, 0.4, 1, 900678397, new Sizes { ["n"] = 3 });
            yield return new Placement("coffins", 26.4, 117.97, -4781.2, 1.8, 1, 263612925, new Sizes { ["n"] = 2 });
            yield return new Placement("bier", 49.4, 117.97, -4780.4, 0.2, 1, 842268465);
            yield return new Placement("censer", 44.6, 118.17945308024782, -4772.6, 0, 1, 639327901);
            yield return new Placement("fallen", 53, 118.07247732263122, -4765.6, -0.8, 1, 108327289);
            yield return new Placement("vigil", 35.6, 118.00435254401535, -4777.6, 0, 1, 281448328);
            yield return new Placement("vigil", 47.6, 117.98471862090196, -4777.6, 0, 1, 291096945);
            yield return new Placement("vigil", 54.8, 118.03392140979086, -4768.2, -0.4, 1, 147134254);
            yield return new Placement("coffinwork", 3.1500000000000004, 24, -74.4, 0, 1, 681293319, new Sizes { ["v"] = 0 });
            yield return new Placement("meal", 3.5000000000000004, 24, -52.75, -1.3707963267948966, 1, 631378535, new Sizes { ["v"] = 0 });
            yield return new Placement("chattel", 3.400000000000001, 24, -43.7, -1.2707963267948965, 1, 822672875, new Sizes { ["v"] = 1 });
            yield return new Placement("chattel", 3.250000000000001, 24, -42.2, -1.9707963267948965, 1, 739005730, new Sizes { ["v"] = 2 });
            yield return new Placement("mortar", -3.9500000000000006, 24, -28.75, 1.5707963267948966, 1, 371462640, new Sizes { ["v"] = 0 });
            yield return new Placement("barrow", 17.2, 24, -16.4, -0.7, 1, 932245881, new Sizes { ["v"] = 3 });
            yield return new Placement("chattel", 18.218419743479195, 24, -15.280705031686566, -0.09999999999999998, 1, 923679224, new Sizes { ["v"] = 3 });
            yield return new Placement("goods", -20.4, 24, 1.6, 1.5707963267948966, 1, 283376825, new Sizes { ["v"] = 11 });
            yield return new Placement("chattel", -20.299999999999997, 24, 3.3, 2.0707963267948966, 1, 188901888, new Sizes { ["v"] = 4 });
            yield return new Placement("goods", -19.9, 24, 9.75, 1.5707963267948966, 1, 781325740, new Sizes { ["v"] = 2 });
            yield return new Placement("goods", 20.3, 24, 8.2, -1.5707963267948966, 1, 438691486, new Sizes { ["v"] = 6 });
            yield return new Placement("goods", -48.300000000000004, 24, -6, 0, 1, 844273639, new Sizes { ["v"] = 1 });
            yield return new Placement("chattel", -77.35, 24, 0.19999999999999984, 3.3415926535897933, 1, 125011462, new Sizes { ["v"] = 2 });
            yield return new Placement("goods", -83.25, 24, -6.1, 0, 1, 726582325, new Sizes { ["v"] = 10 });
            yield return new Placement("scaffold", 65, 24, -6.65, 0, 1, 602851468, new Sizes { ["v"] = 0 });
            yield return new Placement("goods", 55.300000000000004, 24, -6.1000000000000005, 0, 1, 613341043, new Sizes { ["v"] = 4 });
            yield return new Placement("chattel", 82.45, 24, -6, 0.1, 1, 259054990, new Sizes { ["v"] = 4 });
            yield return new Placement("barrow", 10.350000000000001, 24, 98.3, 3.3415926535897933, 1, 449712478, new Sizes { ["v"] = 0 });
            yield return new Placement("chattel", -59.2, 24, 55.35, 1.5707963267948966, 1, 138978416, new Sizes { ["v"] = 4 });
            yield return new Placement("chattel", -59.2, 24, 53.75, 1.8707963267948966, 1, 237045977, new Sizes { ["v"] = 3 });
            yield return new Placement("coffinwork", 59.300000000000004, 24, 45.199999999999996, -1.5707963267948966, 1, 315144893, new Sizes { ["v"] = 0 });
            yield return new Placement("meal", 59.400000000000006, 24, 68.45, -1.5707963267948966, 1, 269993059, new Sizes { ["v"] = 0 });
            yield return new Placement("barrow", 38.02650438534503, 24, 45.882879965096315, 0.8, 1, 428231816, new Sizes { ["v"] = 1 });
            yield return new Placement("meal", 34.65327465273928, 24, 46.82166703949844, 0.5, 1, 128575324, new Sizes { ["v"] = 0 });
            yield return new Placement("coldcamp", 29.4444382661861, 24, -57.247490431604675, 0.4, 1, 327196732, new Sizes { ["v"] = 0 });
            yield return new Placement("chattel", -34.235455381651306, 26.399630963729905, -288.07829702615385, -0.45272244283788565, 1, 988684270, new Sizes { ["v"] = 3 });
            yield return new Placement("meal", -47.63733009663756, 37.4773092510037, -852.2438924864849, -2.4550624625700226, 1, 545536636, new Sizes { ["v"] = 0 });
            yield return new Placement("meal", 315.98422836746164, 29.729348783257638, -1059.2295826556528, -1.8172483621415696, 1, 850880590, new Sizes { ["v"] = 0 });
            yield return new Placement("hitch", 316.8909412696072, 29.579449191989738, -1061.1237504711019, -2.0172483621415696, 1, 204440876, new Sizes { ["v"] = 0 });
            yield return new Placement("meal", -236.89601977880608, 39.25033339242756, -3321.42952772942, 0.7841084270277865, 1, 225281483, new Sizes { ["v"] = 0 });
            yield return new Placement("chattel", 57.6, 118, -4785.4, -1.5707963267948966, 1, 825080187, new Sizes { ["v"] = 3 });
            yield return new Placement("barrow", 57.5, 118, -4787.299999999999, 0, 1, 892853107, new Sizes { ["v"] = 3 });
            yield return new Placement("goods", 20.8, 118, -4785.75, 1.5707963267948966, 1, 994029861, new Sizes { ["v"] = 0 });
            yield return new Placement("mortar", 24.4, 118.0379622023589, -4766, 0.3, 1, 692117571, new Sizes { ["v"] = 0 });
            yield return new Placement("goods", -4.78, 24, -84.95121415503795, 1.5707963267948966, 1, 774928935, new Sizes { ["v"] = 0 });
            yield return new Placement("hitch", 3.8500000000000005, 24, -81.53976161542262, -1.5707963267948966, 1, 391456133);
            yield return new Placement("goods", 4.78, 24, -57.19, -1.5707963267948966, 1, 218007763, new Sizes { ["v"] = 9 });
            yield return new Placement("hitch", -17.994779300689697, 24, -26.45, 0, 1, 941017066);
            yield return new Placement("hitch", -88.71434445313197, 24, -5.45, 0, 1, 740695742);
            yield return new Placement("chattel", -72.99687704075832, 24, 0.25, 3.3438439962738236, 1, 87648469, new Sizes { ["v"] = 4 });
            yield return new Placement("goods", -41.36000000000001, 24, 0.3799999999999999, 3.141592653589793, 1, 963954625, new Sizes { ["v"] = 0 });
            yield return new Placement("chattel", 45.95009020967869, 24, -6.25, -0.25823997445404534, 1, 252741972, new Sizes { ["v"] = 4 });
            yield return new Placement("hitch", 91.5313868220996, 24, -5.45, 0, 1, 11309096);
            yield return new Placement("chattel", 29.02088282485544, 24, -33.25, 0.338861633464694, 1, 293366518, new Sizes { ["v"] = 0 });
            yield return new Placement("goods", 18.251576258678064, 24, 99.38, 3.141592653589793, 1, 440980789, new Sizes { ["v"] = 1 });
            yield return new Placement("goods", -59.38, 24, 86.64, 1.5707963267948966, 1, 762570487, new Sizes { ["v"] = 7 });
            yield return new Placement("hitch", -58.45, 24, 63.76429702226907, 1.5707963267948966, 1, 278391766);
            yield return new Placement("chattel", -59.25, 24, 59.38802152650358, 1.226559285321508, 1, 242200241, new Sizes { ["v"] = 4 });
            yield return new Placement("hitch", -58.45, 24, 45.38079805428591, 1.5707963267948966, 1, 931777990);
            yield return new Placement("goods", 59.38, 24, 51.17464898303707, -1.5707963267948966, 1, 718714410, new Sizes { ["v"] = 8 });
            yield return new Placement("goods", 59.38, 24, 80.62059966303251, -1.5707963267948966, 1, 114577891, new Sizes { ["v"] = 0 });
            yield return new Placement("hitch", 20.05, 118, -4795.7375788908685, 1.5707963267948966, 1, 338504502);
            yield return new Placement("chattel", -16.268763367157113, 24, -11.85398978819514, 2.509279264113866, 1, 482191225, new Sizes { ["v"] = 3 });
            yield return new Placement("goods", -16.14217115390803, 24, 0.6618959648560852, 2.4654765657382085, 1, 999288067, new Sizes { ["v"] = 5 });
            yield return new Placement("goods", -9.860045045142137, 24, 10.20575036309343, 2.780517336237245, 1, 587312587, new Sizes { ["v"] = 5 });
            yield return new Placement("goods", -9.522423538712273, 24, 13.825124612477357, 6.264818690061192, 1, 85199392, new Sizes { ["v"] = 5 });
            yield return new Placement("meal", 6.53319409520255, 24, 20.6279766659057, 0.9407174676656723, 1, 711575779, new Sizes { ["v"] = 0 });
            yield return new Placement("meal", 19.465622609378293, 24, 2.4483934801707132, -0.7710260908817873, 1, 343225163, new Sizes { ["v"] = 0 });
            yield return new Placement("hitch", -4.53427954124568, 24, -17.784545253835457, 1.5707963267948966, 1, 272518344);
            yield return new Placement("hitch", 14.973851294383454, 24, -23.937468737824766, 3.141592653589793, 1, 659702001);
            yield return new Placement("hitch", -0.603482059936402, 24, 6.333859605141615, 4.71238898038469, 1, 279008633);
            yield return new Placement("hitch", 6.198396755475971, 24, -0.4511802641214535, 4.71238898038469, 1, 742418886);
            yield return new Placement("hitch", -14.59379015605042, 24, -2.7761326031789046, 6.283185307179586, 1, 606552351);
            yield return new Placement("hitch", -2.7765006158384984, 24, 8.533868374469867, 3.141592653589793, 1, 181439925);
            yield return new Placement("hitch", -59.46863302215934, 24, -5.216465746890753, 3.141592653589793, 1, 205755464);
            yield return new Placement("hitch", 28.35523951439628, 118.03452999936462, -4772.312781796071, 1.517938363860002, 1, 881292774, new Sizes { ["v"] = 0 });
            yield return new Placement("barrow", 30.281674093584627, 118.11707131571488, -4770.894801795995, 0.2718535853701682, 1, 777589576, new Sizes { ["v"] = 2 });
            yield return new Placement("chattel", 45.79443631569362, 118.41510044667825, -4745.162169068294, 5.849373067741389, 1, 306354916, new Sizes { ["v"] = 4 });
            yield return new Placement("hitch", 56.800476777820435, 117.98972835408209, -4769.401931524252, 5.337625655316128, 1, 483610149, new Sizes { ["v"] = 0 });
            yield return new Placement("chattel", 55.41684133344145, 118, -4787.081004706584, 0.38598577842841064, 1, 604005372, new Sizes { ["v"] = 3 });
            yield return new Placement("chattel", 23.47812882187668, 118, -4783.753025136602, 2.5948099770051507, 1, 329526925, new Sizes { ["v"] = 3 });
            yield return new Placement("barrow", 21.79565175421083, 118, -4783.62313403829, 4.811381179692851, 1, 566410599, new Sizes { ["v"] = 1 });
            yield return new Placement("chattel", 22.87554981287719, 118, -4782.072966625187, 1.890743497627371, 1, 603775012, new Sizes { ["v"] = 3 });
            yield return new Placement("chattel", 16.313803728215852, 118, -4780.229067013408, 5.607839723525253, 1, 776026088, new Sizes { ["v"] = 3 });
            yield return new Placement("chattel", 21.2634374005274, 117.99917644781144, -4760.650069653132, 4.756857560176673, 1, 862738948, new Sizes { ["v"] = 3 });
            yield return new Placement("chattel", 32.22563038362076, 118.40960889074135, -4755.701521262443, 1.510003701006588, 1, 77136838, new Sizes { ["v"] = 4 });
            yield return new Placement("chattel", 7.735965818009791, 24, 123.5478956378634, 1.8232948666811597, 1, 82997284, new Sizes { ["v"] = 3 });
            yield return new Placement("barrow", 8.060029034452786, 24, 88.28086848405015, 3.567210060434605, 1, 624669159, new Sizes { ["v"] = 1 });
            yield return new Placement("hitch", -16.039580282135823, 24, 91.91552865935377, 3.2441501276231, 1, 666406198, new Sizes { ["v"] = 0 });
            yield return new Placement("chattel", -45.058051931196886, 37.008086990131936, -838.0761252244716, 3.6948384949340474, 1, 977576790, new Sizes { ["v"] = 4 });
            yield return new Placement("chattel", -63.88205808540665, 43.39769774581566, -1405.1599670006226, 3.2537203723879227, 1, 666064524, new Sizes { ["v"] = 1 });
            yield return new Placement("chattel", -306.8370888327408, 38.088999144556276, -1569.1351611207874, 3.868571246206199, 1, 760104336, new Sizes { ["v"] = 4 });
            yield return new Placement("chattel", -308.5562632315607, 37.950325669488095, -1568.1906487496544, 1.7278940859071392, 1, 822804361, new Sizes { ["v"] = 3 });
            yield return new Placement("chattel", 53.83423621246343, 37.6128791809082, -2093.0472208157234, 0.06078167438356713, 1, 579351347, new Sizes { ["v"] = 0 });
            yield return new Placement("chattel", 38.13993209700578, 37.6128791809082, -2097.093937495171, 3.429619779944291, 1, 721073613, new Sizes { ["v"] = 4 });
            yield return new Placement("chattel", 81.45480053875184, 42.85312058116092, -2255.1124877109455, 0.32183626620659367, 1, 280531878, new Sizes { ["v"] = 2 });
            yield return new Placement("chattel", 70.97375905147149, 43.39318318855361, -2251.886672797847, 0.2373762430561863, 1, 479450408, new Sizes { ["v"] = 4 });
            yield return new Placement("chattel", 403.51949168146007, 33.43209922744813, -2564.5919595150367, 1.2656957410108536, 1, 807233080, new Sizes { ["v"] = 3 });
            yield return new Placement("chattel", 409.5039996286248, 34.2727741454065, -2543.133534419149, 4.1605373233766665, 1, 827565084, new Sizes { ["v"] = 4 });
            yield return new Placement("chattel", 29.34781845617148, 41.04643300778765, -2883.3649948122015, 3.12230585762304, 1, 376181124, new Sizes { ["v"] = 0 });
            yield return new Placement("chattel", -213.2745430366583, 38.5044253283873, -3308.2867088300627, 0.6978733722214366, 1, 724514301, new Sizes { ["v"] = 0 });
            yield return new Placement("chattel", -222.45838405728324, 39.176557037838144, -3302.336616311645, 1.79850930544019, 1, 856156528, new Sizes { ["v"] = 1 });
            yield return new Placement("chattel", -221.04583285743257, 39.036822574616345, -3304.8319682342308, 3.4120387654758986, 1, 656249896, new Sizes { ["v"] = 2 });
            yield return new Placement("chattel", 292.96806909693277, 29.691129273451335, -3556.3671034232652, 6.207351914448677, 1, 633049367, new Sizes { ["v"] = 1 });
            yield return new Placement("chattel", 281.5468907605462, 30.016807206425042, -3557.4785900834117, 5.170918511065851, 1, 178665326, new Sizes { ["v"] = 1 });
            yield return new Placement("stair", 4.6, 24, -98.5, -1.5707963267948966, 1, 11, new Sizes { ["n"] = 1 });
            yield return new Placement("stair", 4.6, 24, -50.8, -1.5707963267948966, 1, 12, new Sizes { ["n"] = 1 });
            yield return new Placement("stair", 56.3, 24, 0.3, 3.141592653589793, 1, 11, new Sizes { ["n"] = 1 });
            yield return new Placement("stair", -63.6, 24, 0.3, 3.141592653589793, 1, 12, new Sizes { ["n"] = 1 });
            yield return new Placement("stair", -79.6, 24, 0.3, 3.141592653589793, 1, 11, new Sizes { ["n"] = 0 });
            yield return new Placement("pier", 5.45, 24, -73.1, -1.5707963267948966, 1, 21);
            yield return new Placement("pier", 5.45, 24, -42.8, -1.5707963267948966, 1, 22);
            yield return new Placement("pier", -5.45, 24, -74.2, 1.5707963267948966, 1, 21);
            yield return new Placement("pier", -5.45, 24, -43.25, 1.5707963267948966, 1, 22);
            yield return new Placement("pier", 64.1, 24, 1.05, 3.141592653589793, 1, 21);
            yield return new Placement("pier", 90.6, 24, 1.05, 3.141592653589793, 1, 22);
            yield return new Placement("pier", -56.75, 24, 1.05, 3.141592653589793, 1, 21);
            yield return new Placement("pier", -70.9, 24, 1.05, 3.141592653589793, 1, 22);
            yield return new Placement("pier", -88.55, 24, 1.05, 3.141592653589793, 1, 21);
            yield return new Placement("pier", 73.45, 24, -7, 0, 1, 22);
            yield return new Placement("pier", 90.7, 24, -7, 0, 1, 21);
            yield return new Placement("pier", -58.1, 24, -7, 0, 1, 22);
            yield return new Placement("pier", -89.75, 24, -7, 0, 1, 21);
            yield return new Placement("corner", 5.95, 24, -27.45, -0.5, 1, 31);
            yield return new Placement("corner", -5.95, 24, -27.45, 0.5, 1, 31);
            yield return new Placement("corner", 26.45, 24, 3.45, -2.2, 1, 31);
            yield return new Placement("corner", 39.35, 24, 0.5, -2.6, 1, 31);
            yield return new Placement("corner", -39.4, 24, 0.5, 2.6, 1, 31);
            yield return new Placement("gateway", 31, 24, -3, 1.5707963267948966, 1, 91, new Sizes { ["len"] = 8 });
            yield return new Placement("gateway", -31, 24, -3, 1.5707963267948966, 1, 91, new Sizes { ["len"] = 8 });
            yield return new Placement("shoppost", -23.4, 24, 11.6, 0, 1, 951, new Sizes { ["v"] = 1, ["turn"] = -0.7853981633974483 });
            yield return new Placement("shoppost", -23.4, 24, -21.6, 0, 1, 952, new Sizes { ["v"] = 2, ["turn"] = -0.7853981633974483 });
            yield return new Placement("shoppost", 24.1, 24, -9, 0, 1, 953, new Sizes { ["v"] = 3, ["turn"] = -0.7853981633974483 });
        }
    }
}
