#nullable enable
using System;
using LongNight.Rules;

namespace LongNight.Interface
{
    /// <summary>
    /// How the map lies under the eye: which place is in the middle, how large it is, and how far it is turned. This is the
    /// only way between places of the world and points of the interface, whose x runs right and whose y runs down.
    /// <para>
    /// Seen from above with north at the top, east lies to the right in the rules (+X) and in Unity alike, where the same
    /// place has the other sign (see <see cref="UnitySpace"/>). So the map needs no mirror, only the space of the rules.
    /// </para>
    /// </summary>
    public readonly struct ChartLens : IEquatable<ChartLens>
    {
        public readonly double X, Z, Scale;
        /// <summary>Degrees that the sheet is turned clockwise from north up.</summary>
        public readonly double Turn;
        private readonly double _sin, _cos;

        /// <param name="scale">Points of the interface for each metre.</param>
        public ChartLens(double x, double z, double scale, double turn)
        {
            X = x; Z = z; Scale = scale; Turn = turn;
            _sin = Math.Sin(turn * Math.PI / 180); _cos = Math.Cos(turn * Math.PI / 180);
        }

        /// <summary>The turn that puts up on the map what is up on the screen.</summary>
        /// <param name="viewYaw">The direction of the camera in Unity, in degrees. At 180 it looks north.</param>
        public static double TurnFor(double viewYaw) => Wrap(180 - viewYaw);

        /// <summary>How far an arrow that points up has to be turned to point along a yaw of the rules.</summary>
        public double Heading(double yaw) => Wrap(UnitySpace.ToUnityYaw(yaw) - 180 + Turn);

        /// <summary>From a place to points right of and below the middle.</summary>
        public void ToPoints(double x, double z, out float right, out float down)
        {
            double dx = (x - X) * Scale, dz = (z - Z) * Scale;
            right = (float)(dx * _cos - dz * _sin); down = (float)(dx * _sin + dz * _cos);
        }

        /// <summary>From points right of and below the middle to a place.</summary>
        public GroundPoint ToPlace(double right, double down) => new GroundPoint(X + (right * _cos + down * _sin) / Scale, Z + (-right * _sin + down * _cos) / Scale);

        /// <summary>The same view after the sheet was pushed by so many points.</summary>
        public ChartLens Pushed(double right, double down) { GroundPoint p = ToPlace(-right, -down); return new ChartLens(p.X, p.Z, Scale, Turn); }

        /// <summary>Nearer or further, while the place under a point stays where it is.</summary>
        public ChartLens Zoomed(double scale, double right, double down)
        {
            GroundPoint held = ToPlace(right, down), after = new ChartLens(X, Z, scale, Turn).ToPlace(right, down);
            return new ChartLens(X + held.X - after.X, Z + held.Z - after.Z, scale, Turn);
        }

        private static double Wrap(double degrees) { degrees %= 360; return degrees > 180 ? degrees - 360 : degrees <= -180 ? degrees + 360 : degrees; }

        public bool Equals(ChartLens o) => X == o.X && Z == o.Z && Scale == o.Scale && Turn == o.Turn;
        public override bool Equals(object? o) => o is ChartLens l && Equals(l);
        public override int GetHashCode() => X.GetHashCode() ^ Z.GetHashCode() * 31 ^ Scale.GetHashCode() * 17;
    }
}
