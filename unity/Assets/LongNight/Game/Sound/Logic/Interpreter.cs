#nullable enable
using System;

namespace LongNight.Sound
{
    /// <summary>
    /// The server names a few plain sounds and leaves it to the game what they become. A groan is something else from the
    /// Widow than from the Warden, so the beast that stands where the sound comes from decides.
    /// </summary>
    public static class Interpreter
    {
        /// <param name="sound">The plain name, such as "groan".</param>
        /// <param name="own">The name of its own that it may have, such as "hound_snap_tell".</param>
        /// <param name="beast">The beast at the place of the sound, or an empty text.</param>
        /// <param name="weight">For the blow of a move: 0 to 1. For its warning: the seconds that it lasts.</param>
        public static Layer[] Read(string sound, string? own, string beast, double weight)
        {
            if (own != null)
            {
                int first = own.IndexOf('_'), last = own.LastIndexOf('_');
                if (first > 0 && BeastVoices.IsBeast(own.Substring(0, first)))
                {
                    string kind = own.Substring(0, first), end = own.Substring(last + 1);
                    switch (end)
                    {
                        case "tell": return new[] { BeastVoices.Warning(kind, own.Substring(0, last), weight) };
                        case "land": return BeastVoices.Blow(kind, own.Substring(0, last), weight);
                        case "cry": return new[] { new Layer(kind + "_cry"), new Layer("blow_tail", 0.5, 0.8, 0.2) };
                        case "hurt": return new[] { new Layer(kind + "_cry", 0.8, 1.22) };
                        // Omens come from far away, each a little plainer than the last.
                        case "1": return new[] { new Layer("shot_forest", 0.9, 0.86) };
                        case "2": return new[] { new Layer(kind + "_cry", 0.42, 0.88) };
                        case "3": return new[] { new Layer(kind + "_warn", 0.8, 0.8) };
                    }
                }
                if (first > 0 && last > first && BeastVoices.IsFiend(own.Substring(0, first)))
                {
                    string kind = own.Substring(0, first);
                    return own.EndsWith("_tell", StringComparison.Ordinal) ? new[] { BeastVoices.FiendWarning(kind, weight) } : BeastVoices.FiendBlow(kind);
                }
                if (own == "riposte") return new[] { new Layer("parry", 0.7, 0.8), new Layer(LayerTable.Impact(beast), 1.3, 0.86), new Layer("blow_tail", 0.9, 1, 0.03) };
                if (own == "spell" || own == "turn_shadow" || own == "turn_light" || own == "hook_shot" || own == "hook_bite" || own == "hook_miss") return LayerTable.Of(own);
                if (own == "fire_out") return new[] { new Layer("impact_wet", 0.8, 0.7) };
            }
            if (BeastVoices.IsBeast(beast))
            {
                switch (sound)
                {
                    case "groan": case "howl": case "shriek": return new[] { new Layer(beast + "_cry", 0.9) };
                    case "growl": case "voice_closer": return new[] { new Layer(beast + "_warn", 0.6, 0.85) };
                    case "bell": if (beast == "saint") return new[] { new Layer("hand_bell", 0.8, 0.6), new Layer("saint_warn", 0.35, 0.8) }; break;
                    case "stomp": return new[] { new Layer(beast + "_blow", 0.5, 0.9) };
                    case "flesh": return new[] { new Layer(LayerTable.Impact(beast)) };
                }
            }
            if (BeastVoices.IsFiend(beast))
            {
                if (sound == "flesh") return new[] { new Layer(LayerTable.Impact(beast), 0.9, beast == "ribling" ? 1.25 : 1), new Layer("cloth_move", 0.5) };
                if (sound == "growl" || sound == "voice_lost" || sound == "groan") return new[] { BeastVoices.FiendCry(beast), new Layer("body_fall", 0.5, beast == "ribling" ? 1.4 : 1, 0.25) };
                if (sound == "voice_closer") return new[] { new Layer("whoosh_light", 0.5, 0.5), BeastVoices.FiendWarning(beast, 1) };
            }
            // The great bell hangs in the city. Any other is held in a hand.
            if (sound == "bell_near") return LayerTable.Of("bell_hand");
            return LayerTable.Of(sound);
        }
    }
}
