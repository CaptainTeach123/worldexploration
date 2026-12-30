#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Motion
{
    /// <summary>One way of walking, and the speed in metres per second at which it is at home.</summary>
    public readonly struct Pace
    {
        public readonly string Clip; public readonly float Speed, Stride;
        public Pace(string clip, float speed, float stride = 1) { Clip = clip; Speed = speed; Stride = stride; }
    }

    /// <summary>How a kind of person or beast moves.</summary>
    public sealed class Style
    {
        public Pace[] Paces = Array.Empty<Pace>();
        /// <summary>What it does while nothing happens. The seed decides on the order.</summary>
        public string[] Stands = { "stand" };
        /// <summary>How much a long skirt holds back the feet, 0 to 1.</summary>
        public float Hem;
        /// <summary>Slides above the ground instead of walking.</summary>
        public bool Glide;
        /// <summary>Moves as a beast from <see cref="BeastActs"/> by this name.</summary>
        public string? Beast;
        /// <summary>Never lets go of this.</summary>
        public string? Holds;
        /// <summary>How far the blow of a beast bends its walk, and how heavy its body is.</summary>
        public float Weight = 1;

        private static readonly Pace[] Man = { new Pace("walk", 0.62f), new Pace("stride", 1.45f), new Pace("jog", 3.1f, 0.82f), new Pace("sprint", 5.5f) };
        private static readonly Pace[] Thinker = { new Pace("walk_ponder", 0.62f), new Pace("stride", 1.45f), new Pace("jog_loose", 3.3f, 0.8f), new Pace("sprint", 5.5f) };
        private static readonly Pace[] Woman = { new Pace("walkw", 1f, 0.86f), new Pace("walkw", 1.7f, 0.95f), new Pace("jog", 3.1f, 0.6f), new Pace("jog", 5.5f, 0.68f) };
        private static readonly Pace[] Cook = { new Pace("walk", 0.62f, 0.9f), new Pace("stride", 1.5f, 0.92f), new Pace("jog", 3.1f, 0.72f), new Pace("sprint", 5.5f, 0.85f) };

        private static readonly Dictionary<string, Style> All = new Dictionary<string, Style>
        {
            ["soldier"] = new Style { Paces = Man, Stands = new[] { "stand", "stand2" }, Hem = 0.25f }, ["merchant"] = new Style { Paces = Man, Stands = new[] { "stand2", "stand" }, Hem = 0.2f },
            ["farmer"] = new Style { Paces = Man, Stands = new[] { "stand", "stand2" }, Hem = 0.25f }, ["cook"] = new Style { Paces = Cook, Stands = new[] { "stand", "stand2" }, Hem = 0.4f },
            ["hunter"] = new Style { Paces = Man, Stands = new[] { "stand", "stand2" }, Hem = 0.15f }, ["guard"] = new Style { Paces = Man, Stands = new[] { "stand", "stand2" } },
            ["townsman"] = new Style { Paces = Man, Stands = new[] { "stand", "stand2" } }, ["townswoman"] = new Style { Paces = Woman, Hem = 0.8f },
            ["voice"] = new Style { Glide = true, Beast = "voice" }, ["marrow"] = new Style { Glide = true, Beast = "marrow", Weight = 1.4f },
            ["warden"] = new Style { Paces = new[] { new Pace("orc", 1.2f), new Pace("orc", 2.4f), new Pace("orc", 5f, 1.25f) }, Beast = "warden", Weight = 2.6f }, ["saint"] = new Style { Paces = new[] { new Pace("walk_ponder", 1.6f, 0.8f), new Pace("walk", 2.6f, 0.95f), new Pace("stride", 5f, 1) }, Beast = "saint", Holds = "crook", Hem = 0.5f, Weight = 2 },
        };

        public static Style Of(string kind, int seed)
        {
            Style s = All.TryGetValue(kind, out Style? found) ? found : All["townsman"];
            return kind == "townsman" && seed % 3 == 1 ? new Style { Paces = Thinker, Stands = new[] { "stand2", "stand" } } : s;
        }
        public static bool Has(string kind) => All.ContainsKey(kind);
    }

    /// <summary>A movement that plays once.</summary>
    internal sealed class Single
    {
        public readonly string Clip; public readonly float From, To, Seconds, Ease;
        /// <summary>Stays in its last pose, finishes after its act has ended, or leaves the ground.</summary>
        public readonly bool Hold, Tail, Free;
        public Single(string clip, float from, float to, float seconds, float ease, bool hold = false, bool tail = false, bool free = false) { Clip = clip; From = from; To = to; Seconds = seconds; Ease = ease; Hold = hold; Tail = tail; Free = free; }

        public static Single? Of(string act) => act switch
        {
            "roll" => Roll, "down" => Down, "dead" => Down, "drag" => Drag, "getup" => GetUp, "gather" => Gather, "kneel" => Kneel, "revive" => Kneel, "cook" => Kneel, _ => null,
        };
        public static readonly Single Roll = new Single("roll", 0.48f, 1.53f, 0.56f, 0.1f, tail: true, free: true);
        private static readonly Single Down = new Single("fall", 0.1f, 3.23f, 1.7f, 0.18f, hold: true, free: true), Drag = new Single("fall", 0.1f, 1.9f, 0.6f, 0.12f, hold: true, free: true);
        public static readonly Single GetUp = new Single("kneel", 1.66f, 0, 1.25f, 0.45f, tail: true);
        private static readonly Single Kneel = new Single("kneel", 0, 1.66f, 0.8f, 0.3f, hold: true), Gather = new Single("gather", 0.4f, 7, 5.2f, 0.35f, tail: true);
    }
}
