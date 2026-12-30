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

        /// <summary>
        /// Demons speak with recordings that were made for others, in another pitch and never as loud as a great beast. A cue of
        /// their own, such as "ribling_warn", takes the place of these when it is made: change it here and in cues.txt.
        /// </summary>
        public static bool IsFiend(string kind) => kind == "ribling" || kind == "murmur" || kind == "reeve";

        /// <summary>The warning of a small one is short and close. That of a leader carries.</summary>
        public static Layer FiendWarning(string kind, double warning)
        {
            double slow = Math.Min(1.1, 0.95 / Math.Max(0.7, warning));
            switch (kind)
            {
                case "ribling": return new Layer("hound_warn", 0.45, 1.6 * slow);
                case "murmur": return new Layer("voice_warn", 0.42, 0.78 * slow);
                default: return new Layer("saint_warn", 0.7, 0.85 * slow);
            }
        }

        public static Layer[] FiendBlow(string kind)
        {
            switch (kind)
            {
                case "ribling": return new[] { new Layer("hound_blow", 0.45, 1.5), new Layer("whoosh_light", 0.4, 1.3) };
                case "murmur": return new[] { new Layer("impact_shade", 0.6, 1.2), new Layer("whoosh_light", 0.5, 0.7) };
                default: return new[] { new Layer("whoosh_heavy", 0.9, 0.85), new Layer("impact_wood", 0.7, 0.7, 0.03), new Layer("blow_tail", 0.4, 1, 0.05) };
            }
        }

        /// <summary>What it cries when it is hurt badly, thrown, or slain.</summary>
        public static Layer FiendCry(string kind) => kind == "ribling" ? new Layer("hound_cry", 0.22, 1.85) : kind == "murmur" ? new Layer("voice_cry", 0.2, 0.7) : new Layer("saint_cry", 0.4, 0.9);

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
