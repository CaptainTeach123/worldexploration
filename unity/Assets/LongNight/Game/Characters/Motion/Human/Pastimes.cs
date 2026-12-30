#nullable enable
using System.Collections.Generic;

namespace LongNight.Motion
{
    /// <summary>
    /// Small endless movements for people who stand about: arms folded, hands behind the back, a hand on the belt,
    /// and work for those who have a trade. They lie over the recorded clips, so that no two people match.
    /// </summary>
    internal static class Pastimes
    {
        private static readonly Dictionary<string, Blow> All = new Dictionary<string, Blow>();
        private static readonly Dictionary<Blow, Track> Tracks = new Dictionary<Blow, Track>();
        private static readonly Dictionary<string, string[]> Trades = new Dictionary<string, string[]>
        {
            ["smith"] = new[] { "hammer", "hammer", "hammer", "brow", "belt" }, ["herbs"] = new[] { "grind", "grind", "folded", "" }, ["inn"] = new[] { "wipe", "wipe", "belt", "" }, ["guard"] = new[] { "belt", "behind", "", "belt" },
            ["priest"] = new[] { "clasped", "clasped", "" }, ["warm"] = new[] { "warm", "" }, [""] = new[] { "", "folded", "", "belt", "", "behind", "clasped", "" },
        };
        private static readonly Dictionary<string, float> Seconds = new Dictionary<string, float> { ["hammer"] = 1.05f, ["grind"] = 1.6f, ["wipe"] = 2.6f, ["brow"] = 5, ["warm"] = 5, ["folded"] = 8, ["belt"] = 9, ["behind"] = 9, ["clasped"] = 10 };

        static Pastimes() { Hammer(); Grind(); Wipe(); Brow(); Folded(); Belt(); Behind(); Clasped(); Warm(); }

        public static Blow? Of(string trade, float clock, float seed, out string name)
        {
            string[] list = Trades.TryGetValue(trade, out string[]? own) ? own : Trades[""]; name = list[(int)(clock / (9 + seed * 7) + seed * 11) % list.Length]; return name == "" ? null : All[name];
        }
        public static Track TrackOf(Blow b) { lock (Tracks) return Tracks.TryGetValue(b, out Track? t) ? t : Tracks[b] = new Track(b, Seconds[b.Name], 1, 1); }
        /// <summary>One by its name, or nothing.</summary>
        public static Track? Named(string name) => All.TryGetValue(name, out Blow? b) ? TrackOf(b) : null;
        public static IEnumerable<string> Names => All.Keys;

        private static Blow New(string name) => All[name] = new Blow(name) { Ease = 0.5f, Settle = 0 };

        private static void Hammer()
        {
            Blow b = New("hammer");
            b.At(0).Still().Hips(0, -0.03f, 0.01f).Hip(0.10f, 0.1f).Chest(0.36f, 0.05f).Head(0.45f, 0).Right(0.10f, 0.60f, 0.27f).Left(-0.10f, 0.585f, 0.24f).Elbows(0.3f, 0.3f);
            b.At(0.55f).Still().Hips(0, -0.02f, 0).Chest(0.18f, 0.35f, -0.08f).Right(0.20f, 0.92f, 0.10f).Elbows(0.8f, 0.3f); b.At(0.70f).Right(0.17f, 0.86f, 0.18f); b.At(0.82f).Chest(0.38f, 0.02f).Right(0.10f, 0.59f, 0.27f).Elbows(0.3f, 0.3f); b.At(0.90f).Still().Right(0.10f, 0.625f, 0.27f); b.Again(1, 0).Still();
        }
        private static void Grind()
        {
            Blow b = New("grind"); b.At(0).Hips(0, -0.01f, 0).Hip(0.05f, 0).Chest(0.24f, 0).Head(0.4f, 0).Right(0.05f, 0.66f, 0.22f).Left(-0.06f, 0.61f, 0.21f).Elbows(0.4f, 0.3f);
            b.At(0.25f).Right(0.08f, 0.655f, 0.24f); b.At(0.5f).Right(0.05f, 0.66f, 0.26f).Chest(0.27f, 0); b.At(0.75f).Right(0.02f, 0.655f, 0.24f); b.Again(1, 0);
        }
        private static void Wipe()
        {
            Blow b = New("wipe"); b.At(0).Still().Hips(0, -0.02f, 0.01f).Hip(0.08f, 0).Chest(0.30f, 0.12f).Head(0.3f, 0.1f).Right(0.22f, 0.56f, 0.24f).Left(-0.14f, 0.56f, 0.22f).Elbows(0.3f, 0.2f);
            b.At(0.25f).Chest(0.36f, 0).Right(0.10f, 0.56f, 0.31f); b.At(0.5f).Still().Chest(0.30f, -0.12f).Right(-0.02f, 0.56f, 0.25f); b.At(0.75f).Chest(0.26f, 0).Right(0.10f, 0.56f, 0.21f); b.Again(1, 0).Still();
        }
        private static void Brow()
        {
            Blow b = New("brow"); b.At(0).Still().Hips(0, 0, 0).Chest(0.05f, 0).Head(0, 0).Right(0.17f, 0.52f, 0.05f).Left(-0.17f, 0.52f, 0.05f).Elbows(0, 0);
            b.At(0.2f).Chest(0, -0.1f).Head(0.15f, 0.1f).Right(0.06f, 0.92f, 0.135f).Elbows(0.9f, 0); b.At(0.42f).Still().Right(-0.03f, 0.925f, 0.13f).Head(0.1f, -0.15f); b.At(0.7f).Still().Chest(0.05f, 0).Head(0, 0).Right(0.17f, 0.52f, 0.05f).Elbows(0, 0); b.Again(1, 0).Still();
        }
        private static void Folded()
        {
            Blow b = New("folded"); b.At(0).Still().Hips(0.012f, 0, 0).Hip(0, 0.05f, 0.03f).Chest(-0.02f, 0.04f).Head(0, 0).Right(-0.065f, 0.70f, 0.135f).Left(0.065f, 0.675f, 0.165f).Elbows(0.35f, 0.35f); b.At(0.5f).Still().Hips(-0.012f, -0.002f, 0).Hip(0, -0.04f, -0.03f).Chest(0.02f, -0.05f).Right(-0.065f, 0.705f, 0.135f).Left(0.065f, 0.68f, 0.165f); b.Again(1, 0).Still();
        }
        private static void Belt()
        {
            Blow b = New("belt"); b.At(0).Still().Hips(0.018f, -0.004f, 0).Hip(0, 0.08f, 0.05f).Chest(0, 0.05f, -0.03f).Head(0, 0).Right(0.13f, 0.605f, 0.08f).Left(-0.18f, 0.51f, 0.04f).Elbows(0.75f, 0); b.At(0.5f).Still().Hips(0.010f, 0, 0).Chest(0.03f, -0.08f, -0.02f).Left(-0.18f, 0.51f, 0.055f); b.Again(1, 0).Still();
        }
        private static void Behind()
        {
            Blow b = New("behind"); b.At(0).Still().Hips(0, 0, 0.004f).Chest(-0.05f, 0).Head(0, 0).Right(0.045f, 0.565f, -0.125f).Left(-0.045f, 0.555f, -0.125f).Elbows(0.5f, 0.5f); b.At(0.5f).Still().Hips(0, 0.004f, 0.012f).Chest(-0.07f, 0.06f); b.Again(1, 0).Still();
        }
        private static void Clasped()
        {
            Blow b = New("clasped"); b.At(0).Still().Hips(0, 0, 0).Chest(0.05f, 0).Head(0.12f, 0).Right(0.03f, 0.60f, 0.165f).Left(-0.03f, 0.59f, 0.165f).Elbows(0.2f, 0.2f); b.At(0.5f).Still().Chest(0.02f, 0.05f).Head(0.05f, 0).Right(0.03f, 0.61f, 0.165f).Left(-0.03f, 0.60f, 0.165f); b.Again(1, 0).Still();
        }
        private static void Warm()
        {
            Blow b = New("warm"); b.At(0).Still().Hips(0, -0.02f, 0).Hip(0.05f, 0).Chest(0.18f, 0).Head(0.2f, 0).Right(0.09f, 0.62f, 0.27f).Left(-0.09f, 0.62f, 0.27f).Elbows(0.2f, 0.2f); b.At(0.35f).Right(0.03f, 0.63f, 0.22f).Left(-0.03f, 0.63f, 0.22f); b.At(0.45f).Right(0.03f, 0.63f, 0.25f).Left(-0.03f, 0.63f, 0.20f); b.At(0.55f).Right(0.03f, 0.63f, 0.20f).Left(-0.03f, 0.63f, 0.25f); b.Again(1, 0).Still();
        }
    }
}
