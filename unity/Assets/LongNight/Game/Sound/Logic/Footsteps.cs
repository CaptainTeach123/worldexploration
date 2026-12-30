#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Sound
{
    /// <summary>One foot coming down.</summary>
    public struct Footfall
    {
        /// <summary>As the world names it: "stone", "earth", "leaves", "wood", "snow", "water", "grass", "mud".</summary>
        public string Surface;
        /// <summary>Metres per second.</summary>
        public double Speed;
        /// <summary>1 for a person.</summary>
        public double Weight;
        /// <summary>0 dry, 1 streaming wet.</summary>
        public double Wetness;
        public bool Creeping, Armoured;
    }

    /// <summary>Which layers a footstep has.</summary>
    public static class Footsteps
    {
        /// <summary>Metres between two steps at a speed.</summary>
        public static double Stride(double speed, double weight) => (0.62 + speed * 0.19) * Math.Pow(Math.Max(0.3, weight), 0.3);

        /// <summary>Fills a list, so that walking leaves no garbage.</summary>
        public static void Layers(in Footfall f, List<Layer> into)
        {
            into.Clear();
            double effort = Clamp(f.Speed / 5.7), level = (0.28 + 0.62 * effort) * (f.Creeping ? 0.35 : 1) * Math.Pow(f.Weight, 0.4);
            // A heavier body lands lower, a running one a little higher and harder.
            double pitch = Math.Pow(Math.Max(0.3, f.Weight), -0.18) * (0.97 + effort * 0.06);
            into.Add(new Layer(GroundOf(f.Surface), level, pitch));
            double puddle = f.Surface == "water" ? 1 : f.Surface == "snow" ? 0 : Clamp((f.Wetness - 0.25) / 0.6) * (f.Surface == "leaves" ? 0.5 : 0.85);
            if (puddle > 0.05) into.Add(new Layer("step_wet", level * puddle * 0.8, pitch));
            if (f.Weight > 2.5) return;
            into.Add(new Layer("cloth_move", level * (0.25 + effort * 0.35), 1, 0.03));
            if (f.Armoured || effort > 0.55) into.Add(new Layer("gear_rattle", level * (f.Armoured ? 0.6 : 0.3) * (0.4 + effort * 0.6), 1, 0.02));
        }

        private static string GroundOf(string surface)
        {
            switch (surface)
            {
                case "stone": case "cobble": case "rock": case "paving": case "water": return "step_stone";
                case "wood": case "bridge": case "planks": return "step_wood";
                case "leaves": case "litter": return "step_leaves";
                case "snow": return "step_snow";
                default: return "step_earth";
            }
        }

        private static double Clamp(double v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }
}
