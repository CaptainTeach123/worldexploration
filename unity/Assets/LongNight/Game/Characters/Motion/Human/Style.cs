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
        /// <summary>Her eyes on the face at rest, in metres: half of the distance between them, their height, how far ahead, and the radius. Only whoever has another self that glares with them needs any.</summary>
        public System.Numerics.Vector4 Eyes;
        /// <summary>Never lets go of this.</summary>
        public string? Holds;
        /// <summary>How far the blow of a beast bends its walk, and how heavy its body is.</summary>
        public float Weight = 1;

        /// <summary>Has a launcher with a hook in the place of the left forearm. See <see cref="Humanoid.HookArm"/>.</summary>
        public bool HasHook;
        /// <summary>Is stiff in the left leg. See <see cref="Humanoid"/>.OneArm.</summary>
        public bool Limps;

        /// <summary>Goes down as people do, with their own movements, although it otherwise moves as a beast.</summary>
        public bool Falls;

        private static readonly Pace[] Man = { new Pace("walk", 0.62f), new Pace("stride", 1.45f), new Pace("jog", 3.1f, 0.82f), new Pace("sprint", 5.5f) };
        private static readonly Pace[] Thinker = { new Pace("walk_ponder", 0.62f), new Pace("stride", 1.45f), new Pace("jog_loose", 3.3f, 0.8f), new Pace("sprint", 5.5f) };
        private static readonly Pace[] Woman = { new Pace("walkw", 1f, 0.86f), new Pace("walkw", 1.7f, 0.95f), new Pace("jog", 3.1f, 0.6f), new Pace("jog", 5.5f, 0.68f) };
        private static readonly Pace[] Cook = { new Pace("walk", 0.62f, 0.9f), new Pace("stride", 1.5f, 0.92f), new Pace("jog", 3.1f, 0.72f), new Pace("sprint", 5.5f, 0.85f) };

        /// <summary>A heavy old soldier: long at a walk, short at a run.</summary>
        private static readonly Pace[] Sergeant = { new Pace("walk", 0.62f, 0.95f), new Pace("stride", 1.45f, 0.95f), new Pace("jog", 3.1f, 0.76f), new Pace("sprint", 5.5f, 0.9f) };

        /// <summary>A heavy woman in a long skirt: short steps, and a bustle where others would sprint.</summary>
        private static readonly Pace[] Scholar = { new Pace("walk", 0.62f, 0.84f), new Pace("walkw", 1.45f, 0.84f), new Pace("jog", 3.1f, 0.58f), new Pace("jog", 5.5f, 0.66f) };

        /// <summary>The same woman as a shadow: she prowls on longer steps than her own, and falls into a loose run.</summary>
        internal static readonly Pace[] Shadow = { new Pace("walk_ponder", 0.62f, 0.88f), new Pace("stride", 1.45f, 0.90f), new Pace("jog_loose", 3.3f, 0.60f), new Pace("jog_loose", 5.5f, 0.70f) };

        private static readonly Dictionary<string, Style> All = new Dictionary<string, Style>
        {
            ["soldier"] = new Style { Paces = Man, Stands = new[] { "stand", "stand2" }, Hem = 0.25f }, ["merchant"] = new Style { Paces = Man, Stands = new[] { "stand2", "stand" }, Hem = 0.2f },
            ["farmer"] = new Style { Paces = Man, Stands = new[] { "stand", "stand2" }, Hem = 0.25f }, ["cook"] = new Style { Paces = Cook, Stands = new[] { "stand", "stand2" }, Hem = 0.4f },
            ["professor"] = new Style { Paces = Scholar, Stands = new[] { "stand", "stand2" }, Hem = 0.75f, Eyes = new System.Numerics.Vector4(0.0297f, 1.567f, 0.080f, 0.0092f) },
            ["veteran"] = new Style { Paces = Sergeant, Stands = new[] { "stand", "stand2" }, Hem = 0.15f, HasHook = true, Limps = true },
            ["hunter"] = new Style { Paces = Man, Stands = new[] { "stand", "stand2" }, Hem = 0.15f }, ["guard"] = new Style { Paces = Man, Stands = new[] { "stand", "stand2" } },
            ["townsman"] = new Style { Paces = Man, Stands = new[] { "stand", "stand2" } }, ["townswoman"] = new Style { Paces = Woman, Hem = 0.8f },
            // The Murmurs walk as they did when they were alive, a little too slowly.
            ["murmur_shroud"] = new Style { Paces = Man, Stands = new[] { "stand", "stand2" }, Hem = 0.35f }, ["murmur_drowned"] = new Style { Paces = Woman, Stands = new[] { "stand", "stand2" }, Hem = 0.45f },
            ["voice"] = new Style { Glide = true, Beast = "voice" }, ["marrow"] = new Style { Glide = true, Beast = "marrow", Weight = 1.4f },
            ["warden"] = new Style { Paces = new[] { new Pace("orc", 1.2f), new Pace("orc", 2.4f), new Pace("orc", 5f, 1.25f) }, Beast = "warden", Weight = 2.6f }, ["saint"] = new Style { Paces = new[] { new Pace("walk_ponder", 1.6f, 0.8f), new Pace("walk", 2.6f, 0.95f), new Pace("stride", 5f, 1) }, Beast = "saint", Holds = "crook", Hem = 0.5f, Weight = 2 },
        };

        public static Style Of(string kind, int seed)
        {
            Style s = All.TryGetValue(kind, out Style? found) ? found : All["townsman"];
            return kind == "townsman" && seed % 3 == 1 ? new Style { Paces = Thinker, Stands = new[] { "stand2", "stand" } } : s;
        }
        /// <summary>A demon goes by its own name on the body of somebody else.</summary>
        public static Style OfFiend(string kind, string body) => kind == "murmur"
            ? new Style { Paces = body == "townswoman" || body == "murmur_drowned" ? Woman : Man, Beast = "murmur", Falls = true, Hem = All.TryGetValue(body, out Style? s) ? s.Hem : 0.3f }
            : new Style { Glide = body == "voice", Paces = body == "voice" ? Array.Empty<Pace>() : new[] { new Pace("walk_ponder", 1.6f, 0.8f), new Pace("walk", 2.6f, 0.95f), new Pace("stride", 5f, 1) }, Beast = "reeve", Holds = "crook", Hem = 0.5f, Weight = 2 };

        public static bool Has(string kind) => All.ContainsKey(kind);

        /// <summary>Whose body somebody wears until they have one of their own.</summary>
        public static string StandInFor(string kind) => kind == "veteran" ? "hunter" : kind;
    }
}
