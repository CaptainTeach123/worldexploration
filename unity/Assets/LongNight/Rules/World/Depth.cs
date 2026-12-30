#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Everything that grows with the distance from hallowed ground. Nothing else may read the step.</summary>
    public readonly struct DepthNumbers
    {
        /// <summary>Multiply health of small ones and of leaders, and the harm of both.</summary>
        public readonly double SmallHealth, LeaderHealth, Harm;
        /// <summary>Multiplies the pause between blows and their recoveries, never a warning.</summary>
        public readonly double Pause;
        /// <summary>The longest that one stands still while it is looked at, in seconds.</summary>
        public readonly double Stands;
        /// <summary>How many may strike at one player, and the seconds between two landings on them.</summary>
        public readonly int Turns;
        public readonly double LandingGap;
        /// <summary>Seconds from one wave to the next.</summary>
        public readonly double WavePause;
        /// <summary>Multiplies the bodies of a wave.</summary>
        public readonly double Bodies;
        /// <summary>Seconds for which a pack besieges a fire, and after which it lets a runner go.</summary>
        public readonly double Siege, LetsGo;
        /// <summary>Multiplies how fast its nerve grows. Then the seconds until it uses an opening.</summary>
        public readonly double Nerve, Opening;
        /// <summary>Experience for a whole wave, which is taught in full below this level.</summary>
        public readonly int Worth, TeachesBelow;
        /// <summary>For each share of the spoils.</summary>
        public readonly double Coin, Materials, Iron, Charms;
        /// <summary>Chance of a piece from the first pack of a night.</summary>
        public readonly double Piece;
        /// <summary>Chances that a piece has one, two or three edges, that it has two qualities, and that it is a named one.</summary>
        public readonly double Edge1, Edge2, Edge3, TwoQualities, Named;

        internal DepthNumbers((double Small, double Leader, double Harm) strength, (double Pause, double Stands, int Turns, double Gap) pace, (double Pause, double Bodies, double Siege, double LetsGo) wave,
            (double Nerve, double Opening) mind, (int Worth, int Below) lesson, (double Coin, double Materials, double Iron, double Charms) spoils, (double Chance, double Edge1, double Edge2, double Edge3, double Two, double Named) piece)
        {
            SmallHealth = strength.Small; LeaderHealth = strength.Leader; Harm = strength.Harm;
            Pause = pace.Pause; Stands = pace.Stands; Turns = pace.Turns; LandingGap = pace.Gap;
            WavePause = wave.Pause; Bodies = wave.Bodies; Siege = wave.Siege; LetsGo = wave.LetsGo;
            Nerve = mind.Nerve; Opening = mind.Opening; Worth = lesson.Worth; TeachesBelow = lesson.Below;
            Coin = spoils.Coin; Materials = spoils.Materials; Iron = spoils.Iron; Charms = spoils.Charms;
            Piece = piece.Chance; Edge1 = piece.Edge1; Edge2 = piece.Edge2; Edge3 = piece.Edge3; TwoQualities = piece.Two; Named = piece.Named;
        }
    }

    /// <summary>Where one step of the depth ends. Drawn, it is a circle round the city and another round the abbey.</summary>
    public readonly struct DepthBorder
    {
        /// <summary>The step on the inner side. The next one begins beyond it.</summary>
        public readonly int Step;
        /// <summary>Metres from hallowed ground.</summary>
        public readonly double Out;

        internal DepthBorder(int step, double metresOut) { Step = step; Out = metresOut; }

        /// <summary>Radii round <see cref="Depth.City"/> and <see cref="Depth.Abbey"/>.</summary>
        public double CityRadius => Depth.CityRadius + Out;
        public double AbbeyRadius => Depth.AbbeyRadius + Out;
    }

    /// <summary>
    /// How deep in the dark a place lies: 0 on hallowed ground, then 1 to 4. Measured straight over the land from the
    /// nearer of the two places whose wards still work, so that the wood counts like the road. Fixed numbers alone, which
    /// server and client ask alike and from any thread.
    /// </summary>
    public static class Depth
    {
        /// <summary>The two sanctuaries of <see cref="WorldMap.IsSanctuary"/>. A test compares them.</summary>
        public static readonly GroundPoint City = new GroundPoint(0, 0), Abbey = new GroundPoint(40, -4790);
        public const double CityRadius = Gravehaven.WallRadius + 2, AbbeyRadius = 48;
        public const int Deepest = 4;

        private static readonly DepthBorder[] Ends = { new DepthBorder(1, 340), new DepthBorder(2, 1300), new DepthBorder(3, 1900) };
        private static readonly string[] Names = { "Hallowed ground", "The Bells’ Reach", "The Thin Dark", "The Deep Dark", "The Forsaken Miles" };

        private static readonly DepthNumbers[] Table =
        {
            // Nothing rises on hallowed ground.
            default,
            // health of small ones, of leaders, harm; pause, stands, turns, gap; wave pause, bodies, siege, lets go; nerve, opening; worth, below; coin, materials, iron, charms; piece, edges, two qualities, named
            new DepthNumbers((1, 1, 1), (1, 1.6, 2, 0.75), (60, 0.85, 30, 24), (1, 1), (60, 5), (10, 1.4, 0.2, 0.25), (0.10, 1, 0, 0, 0, 0)),
            new DepthNumbers((1.25, 1.2, 1.3), (0.9, 1.3, 2, 0.65), (50, 1, 40, 24), (1.25, 0.7), (80, 8), (14, 1.9, 0.3, 0.35), (0.18, 0.8, 0.2, 0, 0.08, 0.10)),
            new DepthNumbers((1.8, 1.7, 1.8), (0.8, 1, 3, 0.55), (40, 1.15, 50, 35), (1.6, 0.4), (115, 12), (19, 2.5, 0.45, 0.45), (0.28, 0.45, 0.45, 0.1, 0.20, 0.17)),
            new DepthNumbers((3, 2.6, 2.5), (0.7, 0.7, 3, 0.5), (30, 1.3, 60, 50), (2, 0.2), (170, 12), (26, 3.2, 0.6, 0.6), (0.42, 0.1, 0.45, 0.45, 0.40, 0.25)),
        };

        /// <summary>From the innermost outwards. Nothing ends the last step.</summary>
        public static IReadOnlyList<DepthBorder> Borders => Ends;

        /// <summary>Metres from the nearer of the two, and 0 on hallowed ground.</summary>
        public static double Metres(double x, double z) => System.Math.Max(0, Beyond(x, z));

        public static int StepAt(double x, double z)
        {
            double far = Beyond(x, z);
            if (far < 0) return 0;
            int step = 1;
            while (step < Deepest && far > Ends[step - 1].Out) step++;
            return step;
        }

        public static DepthNumbers Of(int step) => Table[step];
        public static string NameOf(int step) => Names[step];

        private static double Beyond(double x, double z) => System.Math.Min(StableMath.Hypot(x, z) - CityRadius, Abbey.DistanceTo(x, z) - AbbeyRadius);
    }
}
