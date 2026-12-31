#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace LongNight.Motion
{
    /// <summary>
    /// How somebody of the town looks: whose body, two dyes, height and build. The rules send only the number of a look. Whoever shares a
    /// place with somebody else of the same body differs from them in both dyes and in height.
    /// </summary>
    public readonly struct Cast
    {
        public const int None = -1;
        /// <summary>The name of the skeleton in rigs.json.</summary>
        public readonly string Body;
        /// <summary>Colours of a screen, as 0xRRGGBB, or None to leave the cloth as it is painted.</summary>
        public readonly int First, Second;
        /// <summary>Shares of the usual size. Beyond a tenth, hands no longer meet what they hold.</summary>
        public readonly float Stature, Shoulders, Belly, Head;
        /// <summary>A mesh that covers the whole head, or nothing.</summary>
        public readonly string Wears;

        public Cast(string body, int first, int second, float stature, float shoulders = 1, float belly = 1, float head = 1, string wears = "")
        {
            Wears = wears; Body = body; First = first; Second = second; Stature = stature; Shoulders = shoulders; Belly = belly; Head = head;
        }

        private static readonly Dictionary<int, Cast> All = new Dictionary<int, Cast>
        {
            [1] = new Cast("guard", 0x2b3350, None, 1, 0.96f, 0.96f, 1), // Captain Ysolde
            [2] = new Cast("townswoman", 0x3b2f45, 0x6f7a5e, 0.94f, 0.97f, 1.06f, 1.03f), // Mother Tansy
            [3] = new Cast("cook", 0x3a3a3c, 0x2b211b, 1.12f, 1.08f, 1.04f, 0.95f), // Harrow the smith
            [4] = new Cast("cook", 0x6b5a3a, 0x6e3f22, 1.04f, 1, 1.1f, 1), // Bram the innkeeper
            [7] = new Cast("soldier", 0x1d1b1e, 0x55534e, 0.98f, 0.95f, 1, 1), // Canon Oswin
            [8] = new Cast("hunter", 0x23211f, 0x2e2a26, 0.97f, 0.95f, 1.04f, 1), // Prior Anselm
            [9] = new Cast("townswoman", 0x1e1d20, 0xb9b3a4, 1, 1, 1, 1), // Sister Hale
            [70] = new Cast("townswoman", 0xa89a7c, 0x7a3f22, 0.97f, 1.09f, 1.05f, 1), // Marthe the Baker, white to the elbows
            [71] = new Cast("townsman", 0x2f4668, 0x4a3a2a, 1.03f, 1.05f, 1.02f, 1), // Oswald Reeve
            [72] = new Cast("hunter", 0x1c1c20, 0x3a3438, 1.05f, 0.91f, 0.93f, 1.02f), // Silas Quill
            [73] = new Cast("townswoman", 0x6a5f48, 0xb8a888, 1.02f, 0.95f, 0.97f, 1.01f), // Hedwig Tallow
            [74] = new Cast("townswoman", 0x5a2f3a, 0x8c8474, 0.95f, 1.03f, 1, 1), // shoppers
            [75] = new Cast("farmer", 0x4c4a34, 0x5e3a26, 1.01f, 1, 1, 1),
            [76] = new Cast("townsman", 0x6b5a3c, 0x33302e, 0.96f, 0.96f, 1, 1.02f),
            [77] = new Cast("townswoman", 0x2c3f44, 0x6e6250, 1.04f, 0.96f, 0.98f, 1),
            [20] = new Cast("merchant", 0x5b2f2a, 0x3a3330, 0.95f, 1, 1.08f, 1), // townsman
            [21] = new Cast("townswoman", 0x6a3030, 0xa08f6c, 1.01f, 1.03f, 1.05f, 1), // townswoman
            [22] = new Cast("farmer", 0x3a4a2e, 0x57503f, 0.95f, 1.05f, 1, 1), // carter
            [23] = new Cast("townswoman", 0x2f4a63, 0xc4b494, 0.97f, 0.97f, 0.97f, 1), // weaver
            [24] = new Cast("hunter", 0x7a6a35, 0x3b3a33, 0.98f, 0.96f, 0.96f, 1), // lamplighter
            [25] = new Cast("townsman", 0x4d5f3c, 0x4a3524, 1, 1, 1.08f, 1), // townsman
            [26] = new Cast("townswoman", 0x7a5a2c, 0x7d8790, 1.04f, 1, 1, 0.97f), // townswoman
            [27] = new Cast("townsman", 0x3f5a55, 0x5a4a30, 1.06f, 1.05f, 0.96f, 1), // carter
            [28] = new Cast("farmer", 0x6a5f78, 0x8a7f68, 0.88f, 0.93f, 0.96f, 1.04f), // weaver
            [29] = new Cast("townsman", 0x75603a, 0x2f2d2c, 1.05f, 0.96f, 0.95f, 0.97f), // lamplighter
            [30] = new Cast("merchant", 0x6b6250, 0x2f3a35, 0.91f, 0.97f, 1, 1.03f), // townsman
            [31] = new Cast("townswoman", 0x3f5a4c, 0x8d6a55, 0.95f, 1, 1.08f, 1.02f), // townswoman
            [32] = new Cast("townsman", 0x5a3a35, 0x5a4a35, 1.07f, 1.07f, 1.03f, 0.96f), // carter
            [33] = new Cast("townswoman", 0x54606c, 0x8c5c3a, 1.03f, 0.98f, 0.96f, 0.98f), // weaver
            [34] = new Cast("soldier", 0x3a2a1c, 0x5f4632, 0.95f, 0.95f, 1, 1.02f), // lamplighter
            [35] = new Cast("hunter", 0x6e3b30, 0x4a4a42, 1.02f, 1.03f, 1.05f, 1), // townsman
            [36] = new Cast("townswoman", 0x8a7a62, 0x4d3b36, 0.98f, 1.04f, 1.1f, 1), // townswoman
            [37] = new Cast("hunter", 0x4a5a3a, 0x6b553a, 1.07f, 1.07f, 1, 0.96f), // carter
            [38] = new Cast("farmer", 0x6b3f3a, 0x7a7364, 0.91f, 0.95f, 1, 1.02f), // weaver
            [39] = new Cast("merchant", 0x4a4a55, 0x4b3a2c, 0.97f, 0.96f, 0.95f, 1), // lamplighter
            [40] = new Cast("cook", 0x5a3338, 0x53532f, 0.99f, 0.97f, 1.06f, 1.02f), // townsman
            [41] = new Cast("townswoman", 0x2a2a2e, 0x4a4a50, 0.99f, 0.96f, 0.95f, 1), // the mourner
            [42] = new Cast("townsman", 0x7a7264, 0x3d3a36, 0.94f, 0.95f, 1, 1.04f), // sweeper
            [43] = new Cast("farmer", 0x7a7460, 0x4d4438, 0.86f, 0.94f, 1.05f, 1.04f), // sweeper
            [46] = new Cast("farmer", 0x2f4a66, 0x5d5548, 0.92f, 1.04f, 1, 1), // water carrier
            [47] = new Cast("townsman", 0x3c4c60, 0x3a2f28, 1.02f, 1.06f, 1, 1), // water carrier
            [50] = new Cast("hunter", 0x5a5246, 0x3f3a34, 1.04f, 0.95f, 0.94f, 1.03f), // Brother Osric
            [52] = new Cast("farmer", 0x2e2b29, 0x3b352e, 1, 1.05f, 1, 1), // Hob the gravedigger
            [60] = new Cast("townswoman", 0x8a4a3a, 0x6f8a86, 0.62f, 1, 1, 1.22f), // Wren
            [62] = new Cast("farmer", 0x7d5a28, 0x5f5a50, 0.64f, 1, 1, 1.22f), // Pim
            [63] = new Cast("townswoman", 0x3d5570, 0x8a5a50, 0.695f, 1, 1, 1.22f), // Mette
            [65] = new Cast("farmer", 0x8a7a5a, 0x3a4658, 0.745f, 1, 1, 1.22f), // Little Aldous
            // The crowd without names, 80 to 133. Everybody of these wears the dyes a little differently: see Of.
            [80] = new Cast("townsman", 0x6a4a30, 0x33302c, 0.99f, 1f, 1f),
            [81] = new Cast("farmer", 0x4f5646, 0x6a6252, 0.93f, 1.04f, 1.06f),
            [82] = new Cast("merchant", 0x4a3a2e, 0x2c2a30, 0.94f, 0.97f, 0.96f),
            [83] = new Cast("townsman", 0x39434a, 0x4a3c2e, 1.05f, 1.05f, 1f),
            [84] = new Cast("cook", 0x3c4038, 0x4a3a2c, 1.03f, 1f, 1.06f),
            [85] = new Cast("hunter", 0x4d4038, 0x3a3f3a, 0.99f, 1f, 0.96f),
            [86] = new Cast("townsman", 0x5c5440, 0x3c2c28, 0.95f, 1.04f, 1f),
            [87] = new Cast("farmer", 0x5e4636, 0x4c4a44, 0.89f, 0.97f, 1.06f),
            [88] = new Cast("hunter", 0x3c4650, 0x54483a, 1.03f, 1.05f, 0.96f),
            [89] = new Cast("townsman", 0x4a3036, 0x35352f, 1.03f, 1f, 1f),
            [90] = new Cast("hunter", 0x201e20, 0x26231f, 1.0f, 1f, 1.06f),
            [91] = new Cast("merchant", 0x3a4a3a, 0x3c3028, 0.9f, 1.04f, 0.96f),
            [92] = new Cast("cook", 0x4a4648, 0x5a4a34, 0.98f, 0.97f, 1f),
            [93] = new Cast("townsman", 0x6c6658, 0x453a30, 1.01f, 1.05f, 1.06f),
            [94] = new Cast("townswoman", 0x4a3a4c, 0x9a907a, 0.97f, 1f, 1f),
            [95] = new Cast("townswoman", 0x5a4030, 0x7d7a6c, 1.02f, 0.97f, 1.08f),
            [96] = new Cast("townswoman", 0x34463e, 0xa8987c, 0.94f, 1.03f, 0.96f),
            [97] = new Cast("townswoman", 0x64362e, 0x8a7a64, 1.0f, 1f, 1.04f, 1, "kerchief"),
            [98] = new Cast("townswoman", 0x3a3e52, 0x6e6858, 1.04f, 0.97f, 1f),
            [99] = new Cast("townswoman", 0x6c5a38, 0x9c9486, 0.96f, 1.03f, 1.08f),
            [100] = new Cast("townswoman", 0x232226, 0x5c5852, 0.97f, 1f, 0.96f, 1, "shawl"),
            [101] = new Cast("townswoman", 0x4e4a3a, 0x8a5a44, 1.02f, 0.97f, 1.04f, 1, "straw_hat"),
            [102] = new Cast("townswoman", 0x2f3f44, 0xb0a48c, 0.94f, 1.03f, 1f),
            [103] = new Cast("townswoman", 0x583848, 0x7a6e5a, 1.0f, 1f, 1.08f),
            [104] = new Cast("townswoman", 0x46382c, 0x66705e, 1.04f, 0.97f, 0.96f),
            [105] = new Cast("townswoman", 0x5a5a5e, 0xa29a88, 0.96f, 1.03f, 1.04f),
            [106] = new Cast("farmer", 0x4c4840, 0x6e685a, 0.86f, 0.93f, 1.04f, 1.03f), // the old, bent over a stick
            [107] = new Cast("townswoman", 0x33302f, 0x6a645a, 0.90f, 0.95f, 1.1f, 1.04f),
            [108] = new Cast("hunter", 0x4a463e, 0x3c362e, 0.90f, 0.92f, 1, 1.03f),
            [109] = new Cast("townsman", 0x5a564c, 0x3a3632, 0.91f, 0.94f, 1.06f, 1.04f),
            [110] = new Cast("townswoman", 0x17171a, 0xaaa594, 1.0f), // two sisters
            [111] = new Cast("townswoman", 0x1b1a1e, 0x9f998a, 0.95f, 1.02f, 1.05f),
            [112] = new Cast("townswoman", 0x5a4a5e, 0x8f8672, 0.63f, 1, 1, 1.22f), // children
            [113] = new Cast("farmer", 0x4e5a48, 0x6a5a44, 0.62f, 1, 1, 1.22f),
            [114] = new Cast("townswoman", 0x7a4a34, 0x6e7468, 0.68f, 1, 1, 1.22f),
            [115] = new Cast("townsman", 0x2a2a2e, 0x35302c, 0.76f, 1, 1, 1.2f),
            [116] = new Cast("farmer", 0x6a4e34, 0x3f4a52, 0.67f, 1, 1, 1.22f),
            [117] = new Cast("townswoman", 0x40564e, 0xa0907a, 0.72f, 1, 1, 1.2f),
            [118] = new Cast("hunter", 0x8a8680, 0x7a766e, 1, 1, 1, 1, "capirote"), // the penitents
            [119] = new Cast("hunter", 0x141416, 0x18171a, 1.05f, 1, 1, 1, "beak"), // the physician
            [120] = new Cast("soldier", 0x3e3a30, 0x4a3a30, 0.97f, 0.96f, 1),
            [121] = new Cast("merchant", 0x4a3428, 0x3a3a34, 0.99f, 1.03f, 1.04f),
            [122] = new Cast("townswoman", 0x3c3440, 0x5c5650, 0.98f, 1f, 1f, 1, "shawl"),
            [123] = new Cast("townswoman", 0x5e4a34, 0x9a8c72, 1.01f, 1.03f, 1.06f, 1, "kerchief"),
            [124] = new Cast("townswoman", 0x465046, 0xa89a7e, 0.95f, 1f, 1.04f, 1, "straw_hat"),
            [125] = new Cast("townswoman", 0x2b2a30, 0x4e4a46, 1.03f, 0.97f, 1.04f, 1, "shawl"),
            [126] = new Cast("townswoman", 0x3a4654, 0x8e8672, 0.97f, 0.98f, 0.98f, 1, "kerchief"),
            [127] = new Cast("townswoman", 0x6a4634, 0x8a8674, 1.0f, 1.03f, 1f, 1, "straw_hat"),
            [128] = new Cast("soldier", 0x46382e, 0x36383a, 1.02f, 1.04f, 1.02f),
            [129] = new Cast("cook", 0x4c3c34, 0x3a4038, 0.95f, 0.96f, 1.02f),
            [130] = new Cast("townswoman", 0x2a282b, 0x55504a, 0.88f, 0.96f, 1.08f, 1, "shawl"), // two more of the old
            [131] = new Cast("merchant", 0x4a4238, 0x3a3432, 0.88f, 0.93f, 1.02f, 1.03f),
            [132] = new Cast("townsman", 0x5c5038, 0x3e3a36, 0.65f, 1, 1, 1.2f), // and of the children
            [133] = new Cast("townswoman", 0x4a5066, 0x94886e, 0.66f, 1, 1, 1.22f),
        };
        private static readonly Cast[] InOrder = All.OrderBy(c => c.Key).Select(c => c.Value).ToArray();
        /// <summary>The watch wears one uniform in many washings.</summary>
        private static readonly int[] Reds = { 0x6a2026, 0x4a1d22, 0x7a3a2a, 0x5a2a3a, 0x3e2428 };

        public static IReadOnlyDictionary<int, Cast> Known => All;

        /// <summary>Somebody of the crowd, whom nobody can speak to.</summary>
        public static bool IsNameless(int look) => look >= 80 && look < 134;

        /// <summary>The same clothes in another washing, and another height: five of each, so that two who share a look are no twins.</summary>
        private static Cast Washed(in Cast c, int seed)
        {
            int n = (int)((uint)(seed * 7919) % 5); float k = 0.82f + n * 0.09f, warm = (n * 3 % 5 - 2) * 0.05f, tall = c.Stature * (0.975f + n * 2 % 5 * 0.0125f);
            return new Cast(c.Body, Shade(c.First, k, warm), Shade(c.Second, 1.84f - k, -warm), tall, c.Shoulders, c.Belly, c.Head, c.Wears);
        }
        private static int Shade(int rgb, float k, float warm)
        {
            if (rgb < 0) return rgb; int S(int shift, float by) => System.Math.Min(255, (int)((rgb >> shift & 255) * k * by)) << shift; return S(16, 1 + warm) | S(8, 1) | S(0, 1 - warm);
        }

        /// <param name="look">The number that the rules send. Three wardens each share 5 and 6.</param>
        /// <param name="seed">Tells those apart who share a look.</param>
        public static Cast Of(int look, int seed)
        {
            if (look == 5 || look == 6) { int i = (seed & 0x7fffffff) % 10; return new Cast("guard", Reds[i % 5], None, i < 5 ? 0.98f : 1.05f, i < 5 ? 1 : 1.06f); }
            if (IsNameless(look) && All.TryGetValue(look, out Cast one)) return Washed(one, seed);
            return All.TryGetValue(look, out Cast known) ? known : InOrder[(look & 0x7fffffff) % InOrder.Length];
        }
    }
}
