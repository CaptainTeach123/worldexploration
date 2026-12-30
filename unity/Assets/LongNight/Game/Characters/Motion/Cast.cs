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

        public Cast(string body, int first, int second, float stature, float shoulders = 1, float belly = 1, float head = 1)
        {
            Body = body; First = first; Second = second; Stature = stature; Shoulders = shoulders; Belly = belly; Head = head;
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
        };
        private static readonly Cast[] InOrder = All.OrderBy(c => c.Key).Select(c => c.Value).ToArray();
        /// <summary>The watch wears one uniform in many washings.</summary>
        private static readonly int[] Reds = { 0x6a2026, 0x4a1d22, 0x7a3a2a, 0x5a2a3a, 0x3e2428 };

        public static IReadOnlyDictionary<int, Cast> Known => All;

        /// <param name="look">The number that the rules send. Three wardens each share 5 and 6.</param>
        /// <param name="seed">Tells those apart who share a look.</param>
        public static Cast Of(int look, int seed)
        {
            if (look == 5 || look == 6) { int i = (seed & 0x7fffffff) % 10; return new Cast("guard", Reds[i % 5], None, i < 5 ? 0.98f : 1.05f, i < 5 ? 1 : 1.06f); }
            return All.TryGetValue(look, out Cast known) ? known : InOrder[(look & 0x7fffffff) % InOrder.Length];
        }
    }
}
