#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Sound
{
    /// <summary>One layer of a recipe.</summary>
    public readonly struct Layer
    {
        public readonly string Cue;
        public readonly double Level, Pitch, Delay;

        public Layer(string cue, double level = 1, double pitch = 1, double delay = 0) { Cue = cue; Level = level; Pitch = pitch; Delay = delay; }

        /// <summary>The same layer, louder or quieter, higher or lower.</summary>
        public Layer Scaled(double level, double pitch) => new Layer(Cue, Level * level, Pitch * pitch, Delay);
    }

    /// <summary>
    /// What to play for each thing that happens. A blow is never one file: it is the weapon in the air, the cloth of whoever
    /// swings it, what it meets and what is left ringing.
    /// </summary>
    public static class LayerTable
    {
        private static readonly Dictionary<string, Layer[]> Named = new Dictionary<string, Layer[]>(StringComparer.Ordinal)
        {
            // Names that the server sends.
            ["swing"] = new[] { new Layer("whoosh_light", 0.8), new Layer("cloth_move", 0.5) },
            ["swing_heavy"] = new[] { new Layer("whoosh_heavy"), new Layer("cloth_move", 0.8), new Layer("effort", 0.7) },
            ["flesh"] = new[] { new Layer("impact_flesh"), new Layer("hurt", 0.75, 1, 0.05) },
            ["parry"] = new[] { new Layer("parry"), new Layer("blow_tail", 0.25, 1.5) },
            ["fire"] = new[] { new Layer("gather", 0.6), new Layer("impact_wood", 0.2, 1.4) },
            ["bell"] = new[] { new Layer("bell_toll") },
            ["bell_hand"] = new[] { new Layer("hand_bell") },
            ["gate"] = new[] { new Layer("gate_move") },
            ["branch"] = new[] { new Layer("shot_forest", 0.8), new Layer("step_leaves", 0.6, 0.8) },
            ["rain"] = new[] { new Layer("marrow_doom", 0.7) },
            ["growl"] = new[] { new Layer("hound_warn") },
            ["howl"] = new[] { new Layer("hound_cry") },
            ["bite"] = new[] { new Layer("hound_blow"), new Layer("impact_flesh", 0.6, 0.9, 0.02) },
            ["groan"] = new[] { new Layer("warden_warn", 1, 0.85) },
            ["stomp"] = new[] { new Layer("warden_blow"), new Layer("blow_tail", 0.8, 1, 0.03) },
            ["shriek"] = new[] { new Layer("voice_cry") },

            // Names that the game itself uses.
            ["guard"] = new[] { new Layer("block"), new Layer("gear_rattle", 0.6), new Layer("effort", 0.4, 0.95, 0.04) },
            ["dodge"] = new[] { new Layer("dodge"), new Layer("gear_rattle", 0.7, 1, 0.12) },
            ["crossbow"] = new[] { new Layer("crossbow_shot"), new Layer("cloth_move", 0.4) },
            ["fall"] = new[] { new Layer("body_fall"), new Layer("hurt", 0.9, 0.86), new Layer("blow_tail", 0.6, 0.8, 0.35) },
            ["meal"] = new[] { new Layer("eat_drink") },
            ["beast_slain"] = new[] { new Layer("blow_tail", 1.4, 0.7), new Layer("bell_toll", 0.35, 0.8, 1.6) },
            ["quest"] = new[] { new Layer("ui_page"), new Layer("hand_bell", 0.2, 0.7, 0.3) },
            // The craft of the Professor. The first is heard when she begins, the others when the server says so.
            ["cast"] = new[] { new Layer("cloth_move", 1, 0.9), new Layer("gather", 0.5, 1.3, 0.1) },
            ["spell"] = new[] { new Layer("hand_bell", 1.3, 1.6), new Layer("blow_tail", 0.8, 1.9), new Layer("step_leaves", 1.4, 1.25, 0.05) },
            ["turn_shadow"] = new[] { new Layer("whoosh_heavy", 1.1, 0.5), new Layer("impact_shade", 1.3, 0.62, 0.35), new Layer("blow_tail", 1.3, 0.55, 0.5) },
            ["turn_light"] = new[] { new Layer("whoosh_light", 1.6, 0.6), new Layer("hand_bell", 1.2, 0.95, 0.9), new Layer("step_leaves", 1.6, 1.1, 1) },
            // The hook and the blade of the Veteran. The raising, the shot of the player's own and the riposte are heard at once.
            ["hook_raise"] = new[] { new Layer("gear_rattle", 1.1, 0.8), new Layer("cloth_move", 0.6, 0.9) },
            ["hook_shot"] = new[] { new Layer("crossbow_shot", 0.9, 0.72), new Layer("gear_rattle", 1.2, 1.5, 0.04), new Layer("whoosh_light", 0.7, 1.2) },
            ["hook_bite"] = new[] { new Layer("parry", 0.6, 0.55), new Layer("impact_bone", 0.9, 0.8), new Layer("gear_rattle", 1.4, 0.7, 0.05), new Layer("blow_tail", 0.6, 1.2, 0.02) },
            ["hook_miss"] = new[] { new Layer("parry", 0.16, 1.7), new Layer("gear_rattle", 0.9, 1.25, 0.05) },
            ["riposte_open"] = new[] { new Layer("parry", 0.35, 1.9), new Layer("hand_bell", 0.22, 2.1, 0.03) },
            ["riposte_thrust"] = new[] { new Layer("whoosh_light", 1.1, 1.45), new Layer("effort", 0.7, 1.1) },
            ["refuse"] = new[] { new Layer("ui_move", 1.2, 0.6) },
        };

        private static readonly Dictionary<string, Layer[]> Single = new Dictionary<string, Layer[]>(StringComparer.Ordinal);

        /// <summary>The layers of a name. A name without a recipe is a cue of its own.</summary>
        public static Layer[] Of(string name)
        {
            if (Named.TryGetValue(name, out Layer[]? layers)) return layers;
            if (!Single.TryGetValue(name, out layers)) Single[name] = layers = new[] { new Layer(name) };
            return layers;
        }

        public static IEnumerable<KeyValuePair<string, Layer[]>> All => Named;

        /// <summary>What a weapon meets when it strikes this kind of thing.</summary>
        public static string Impact(string kind)
        {
            switch (kind)
            {
                case "hound": case "saint": case "ribling": return "impact_bone";
                case "warden": case "reeve": return "impact_wood";
                case "marrow": return "impact_wet";
                case "voice": case "murmur": return "impact_shade";
                default: return "impact_flesh";
            }
        }
    }
}
