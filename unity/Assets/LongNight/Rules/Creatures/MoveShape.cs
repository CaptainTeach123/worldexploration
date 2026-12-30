#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    public enum ShapeKind
    {
        /// <summary>A disc, which may lie ahead of the origin.</summary>
        Circle,
        Cone,
        /// <summary>A strip that runs ahead of the origin.</summary>
        Line,
        /// <summary>Safe on the inside, close to the beast.</summary>
        Ring,
        /// <summary>Discs that land one after another.</summary>
        Falls,
        /// <summary>A ring that runs outwards.</summary>
        Wave,
        /// <summary>A wall that runs ahead.</summary>
        Front,
    }

    /// <summary>Where a shape lies on the ground.</summary>
    public readonly struct Mark
    {
        public readonly double X, Z, Yaw;
        /// <summary>Middles of falling discs, in the order in which they land. Empty for every other shape.</summary>
        public readonly IReadOnlyList<GroundPoint> Points;

        public Mark(double x, double z, double yaw, IReadOnlyList<GroundPoint>? points = null) { X = x; Z = z; Yaw = yaw; Points = points ?? Array.Empty<GroundPoint>(); }
    }

    /// <summary>
    /// What a blow covers on the ground. The server decides from these shapes who is struck, and presentation draws
    /// the same ones, so nothing outside the mark is ever hit. Metres, seconds and radians.
    /// </summary>
    public readonly struct MoveShape
    {
        /// <summary>How long one falling disc can hurt.</summary>
        public const double FallTime = 0.14;

        public readonly ShapeKind Kind;
        /// <summary>Outer radius of a circle, cone or ring, of each falling disc, or how far a wave runs.</summary>
        public readonly double Radius;
        /// <summary>Everything nearer than this is safe in a ring.</summary>
        public readonly double Inner;
        /// <summary>How far ahead of the origin the middle of a circle lies.</summary>
        public readonly double Ahead;
        public readonly double HalfAngle;
        /// <summary>Of a line, or how far a front runs.</summary>
        public readonly double Length;
        public readonly double HalfWidth;
        /// <summary>How many discs fall, how far from the first, and the seconds between one and the next.</summary>
        public readonly int Count;
        public readonly double Spread, Every;
        /// <summary>Of a wave or a front, with half of its thickness.</summary>
        public readonly double Speed, Thickness;

        private MoveShape(ShapeKind kind, double radius = 0, double inner = 0, double ahead = 0, double halfAngle = 0, double length = 0, double halfWidth = 0, int count = 0, double spread = 0, double every = 0, double speed = 0, double thickness = 0)
        {
            Kind = kind; Radius = radius; Inner = inner; Ahead = ahead; HalfAngle = halfAngle; Length = length; HalfWidth = halfWidth;
            Count = count; Spread = spread; Every = every; Speed = speed; Thickness = thickness;
        }

        internal static MoveShape Circle(double radius, double ahead = 0) => new MoveShape(ShapeKind.Circle, radius: radius, ahead: ahead);
        internal static MoveShape Cone(double radius, double halfAngle) => new MoveShape(ShapeKind.Cone, radius: radius, halfAngle: halfAngle);
        internal static MoveShape Line(double length, double halfWidth) => new MoveShape(ShapeKind.Line, length: length, halfWidth: halfWidth);
        internal static MoveShape Ring(double inner, double radius) => new MoveShape(ShapeKind.Ring, radius: radius, inner: inner);
        internal static MoveShape Falls(int count, double radius, double spread, double every) => new MoveShape(ShapeKind.Falls, radius: radius, count: count, spread: spread, every: every);
        internal static MoveShape Wave(double speed, double thickness, double reach) => new MoveShape(ShapeKind.Wave, radius: reach, speed: speed, thickness: thickness);
        internal static MoveShape Front(double speed, double thickness, double halfWidth, double length) => new MoveShape(ShapeKind.Front, length: length, halfWidth: halfWidth, speed: speed, thickness: thickness);

        /// <summary>True for shapes that run over the ground after they have landed.</summary>
        public bool Runs => Kind == ShapeKind.Wave || Kind == ShapeKind.Front;

        /// <summary>Seconds after landing for which some part is still dangerous.</summary>
        /// <param name="active">How long a shape that lands all at once stays so.</param>
        public double Lasts(double active)
        {
            switch (Kind)
            {
                case ShapeKind.Falls: return (Count - 1) * Every + FallTime;
                case ShapeKind.Wave: return Radius / Speed;
                case ShapeKind.Front: return Length / Speed;
                default: return active;
            }
        }

        /// <summary>Furthest that it reaches from its origin.</summary>
        public double Extent
        {
            get
            {
                switch (Kind)
                {
                    case ShapeKind.Circle: return Radius + Ahead;
                    case ShapeKind.Line: return StableMath.Hypot(Length, HalfWidth);
                    case ShapeKind.Falls: return Spread + Radius;
                    case ShapeKind.Wave: return Radius + Thickness;
                    case ShapeKind.Front: return StableMath.Hypot(Length + Thickness, HalfWidth);
                    default: return Radius;
                }
            }
        }

        /// <summary>Whether a point is struck some seconds after landing. There is no other test of a hit.</summary>
        internal bool Covers(in Mark at, double since, double active, double x, double z)
        {
            if (since < 0 || since > Lasts(active)) return false;
            Local(at, x, z, out double ahead, out double aside, out double distance);
            switch (Kind)
            {
                case ShapeKind.Circle: return StableMath.Hypot(ahead - Ahead, aside) < Radius;
                case ShapeKind.Cone: return distance < Radius && Math.Abs(StableMath.Atan2(aside, ahead)) < HalfAngle;
                case ShapeKind.Line: return ahead > -0.3 && ahead < Length && Math.Abs(aside) < HalfWidth;
                case ShapeKind.Ring: return distance > Inner && distance < Radius;
                case ShapeKind.Wave: return Math.Abs(distance - Speed * since) < Thickness;
                case ShapeKind.Front: return Math.Abs(aside) < HalfWidth && Math.Abs(ahead - Speed * since) < Thickness;
                default:
                    for (int i = 0; i < at.Points.Count; i++)
                        if (since >= i * Every && since <= i * Every + FallTime && at.Points[i].DistanceTo(x, z) < Radius) return true;
                    return false;
            }
        }

        /// <summary>Whether a point will be struck at any moment, or lies within a margin of one that will.</summary>
        public bool Threatens(in Mark at, double x, double z, double margin = 0)
        {
            Local(at, x, z, out double ahead, out double aside, out double distance);
            switch (Kind)
            {
                case ShapeKind.Circle: return StableMath.Hypot(ahead - Ahead, aside) < Radius + margin;
                case ShapeKind.Cone: return distance < Radius + margin && (distance < margin || Math.Abs(StableMath.Atan2(aside, ahead)) < HalfAngle + margin / Math.Max(distance, 1));
                case ShapeKind.Line: return ahead > -0.3 - margin && ahead < Length + margin && Math.Abs(aside) < HalfWidth + margin;
                case ShapeKind.Ring: return distance > Inner - margin && distance < Radius + margin;
                case ShapeKind.Wave: return distance < Radius + Thickness + margin;
                case ShapeKind.Front: return Math.Abs(aside) < HalfWidth + margin && ahead > -Thickness - margin && ahead < Length + Thickness + margin;
                default:
                    for (int i = 0; i < at.Points.Count; i++) if (at.Points[i].DistanceTo(x, z) < Radius + margin) return true;
                    return false;
            }
        }

        /// <summary>Seconds after landing at which it reaches a point, or infinity when it never does.</summary>
        public double Reaches(in Mark at, double x, double z, double margin = 0)
        {
            if (!Threatens(at, x, z, margin)) return double.PositiveInfinity;
            Local(at, x, z, out double ahead, out _, out double distance);
            if (Kind == ShapeKind.Wave) return Math.Max(0, distance - Thickness) / Speed;
            if (Kind == ShapeKind.Front) return Math.Max(0, ahead - Thickness) / Speed;
            if (Kind != ShapeKind.Falls) return 0;
            for (int i = 0; i < at.Points.Count; i++) if (at.Points[i].DistanceTo(x, z) < Radius + margin) return i * Every;
            return double.PositiveInfinity;
        }

        private static void Local(in Mark at, double x, double z, out double ahead, out double aside, out double distance)
        {
            double dx = x - at.X, dz = z - at.Z, s = StableMath.Sin(at.Yaw), c = StableMath.Cos(at.Yaw);
            ahead = dx * s + dz * c; aside = dx * c - dz * s; distance = StableMath.Hypot(dx, dz);
        }
    }
}
