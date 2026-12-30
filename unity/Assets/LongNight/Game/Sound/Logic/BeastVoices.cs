#nullable enable
using System;

namespace LongNight.Sound
{
    /// <summary>
    /// The signature of each beast. Whatever the move, its warning is the same short rising sound that nothing else in
    /// the game makes, and great blows have another, longer one. Pitch and length tell the moves apart.
    /// </summary>
    public static class BeastVoices
    {
        /// <summary>A warning longer than this announces a great blow.</summary>
        private const double Great = 1.45;

        public static bool IsBeast(string kind) => kind == "hound" || kind == "marrow" || kind == "warden" || kind == "voice" || kind == "saint";

        /// <summary>The warning of a move.</summary>
        /// <param name="move">Named after its beast, such as "hound_pounce".</param>
        /// <param name="warning">Seconds until the blow.</param>
        public static Layer Warning(string kind, string move, double warning)
        {
            bool great = warning >= Great;
            // Slower moves are announced lower. The name adds a small shift that is always the same for one move.
            double pitch = (great ? 1.8 : 1.05) / Math.Max(0.6, warning);
            pitch = Math.Min(1.18, Math.Max(0.84, pitch)) + (Hash(move) % 9 - 4) * 0.012;
            return new Layer(great ? kind + "_doom" : kind + "_warn", great ? 1.15 : 1, pitch);
        }

        /// <summary>The blow of a move, and what remains of it in the air.</summary>
        /// <param name="weight">0 for a snap, 1 for the worst that the beast can do.</param>
        public static Layer[] Blow(string kind, string move, double weight)
        {
            double pitch = 1.12 - weight * 0.28 + (Hash(move) % 7 - 3) * 0.01;
            return weight > 0.45
                ? new[] { new Layer(kind + "_blow", 0.8 + weight * 0.4, pitch), new Layer("blow_tail", weight, 1.15 - weight * 0.4, 0.02) }
                : new[] { new Layer(kind + "_blow", 0.8 + weight * 0.4, pitch) };
        }

        private static int Hash(string s) { int h = 17; foreach (char c in s) h = unchecked(h * 31 + c) & 0x7fffffff; return h; }
    }
}
