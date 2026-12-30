#nullable enable
using System;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// One mark on the ground, in its own space: x across, z ahead, in metres. The distance to its edge is worked out
    /// here for every point that is painted, from the same measures as the server's test of a hit.
    /// </summary>
    public struct Veil
    {
        public enum Form { Circle, Ring, Cone, Line }

        public Form form;
        public float radius, inner, halfAngle, halfWidth, length;

        /// <summary>Half the side of the square that holds it, with a margin for its soft edge.</summary>
        public float Reach => (form == Form.Line ? Math.Max(length, halfWidth) : radius) + 0.8f;

        /// <summary>Metres to the edge: negative inside, positive outside.</summary>
        public float Edge(float x, float z)
        {
            float d = MathF.Sqrt(x * x + z * z);
            switch (form)
            {
                case Form.Circle: return d - radius;
                case Form.Ring: return Math.Max(d - radius, inner - d);
                case Form.Cone:
                    // The side is a ray from the origin. Beyond a right angle the nearest point of it is the origin itself.
                    float a = MathF.Abs(MathF.Atan2(x, z)) - halfAngle, side = a <= 0 ? -d * MathF.Sin(Math.Min(-a, MathF.PI / 2)) : a < MathF.PI / 2 ? d * MathF.Sin(a) : d;
                    return Math.Max(d - radius, side);
                default:
                    float outX = Math.Abs(x) - halfWidth, outZ = Math.Max(z - length, -z);
                    return outX > 0 && outZ > 0 ? MathF.Sqrt(outX * outX + outZ * outZ) : Math.Max(outX, outZ);
            }
        }

        /// <summary>From 0 at the beast to 1 at the far end: the way in which it gathers.</summary>
        public float Along(float x, float z)
        {
            float d = MathF.Sqrt(x * x + z * z);
            switch (form)
            {
                case Form.Line: return Clamp(z / Math.Max(0.1f, length));
                case Form.Ring: return Clamp((radius - d) / Math.Max(0.1f, radius - inner));
                default: return Clamp(d / Math.Max(0.1f, radius));
            }
        }

        private static float Clamp(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }

    /// <summary>One part of a blow that is announced or lands, ready to be drawn.</summary>
    public struct VeilPart
    {
        /// <summary>The same number as long as it is the same part.</summary>
        public int Id;
        public Veil Veil;
        /// <summary>Its origin and direction, in the space of the rules.</summary>
        public double X, Z, Yaw;
        /// <summary>Seconds since the warning began, and from then until this part lands.</summary>
        public double Elapsed, Duration;
        /// <summary>Ground that something will run over, as opposed to ground that is struck at once.</summary>
        public bool IsPath;
    }

    /// <summary>Takes a blow of the server apart into marks on the ground.</summary>
    public static class Veils
    {
        private const int PartsOfOne = 16;

        /// <summary>How many parts a blow has at this moment. Parts that are over count as well, and answer false.</summary>
        public static int CountOf(in TelegraphState t) => t.Move.Shape.Kind == ShapeKind.Falls ? Math.Min(t.Mark.Points.Count, PartsOfOne) : t.Move.Shape.Runs ? 2 : 1;

        /// <param name="nowMs">Server time that is being drawn, and not the newest that is known.</param>
        public static bool TryPart(in TelegraphState t, int part, double nowMs, out VeilPart p)
        {
            MoveShape s = t.Move.Shape;
            double since = (nowMs - t.LandsAtMs) / 1000, windup = t.Move.Windup;
            p = new VeilPart { Id = t.Id * PartsOfOne + part, X = t.Mark.X, Z = t.Mark.Z, Yaw = t.Mark.Yaw, Elapsed = windup + since, Duration = windup };
            switch (s.Kind)
            {
                case ShapeKind.Circle:
                    p.X += StableMath.Sin(p.Yaw) * s.Ahead; p.Z += StableMath.Cos(p.Yaw) * s.Ahead;
                    p.Veil = new Veil { form = Veil.Form.Circle, radius = (float)s.Radius };
                    return since < t.Move.Active;
                case ShapeKind.Cone:
                    p.Veil = new Veil { form = Veil.Form.Cone, radius = (float)s.Radius, halfAngle = (float)s.HalfAngle };
                    return since < t.Move.Active;
                case ShapeKind.Line:
                    // The server strikes a little behind the origin as well.
                    p.X -= StableMath.Sin(p.Yaw) * Back; p.Z -= StableMath.Cos(p.Yaw) * Back;
                    p.Veil = new Veil { form = Veil.Form.Line, length = (float)(s.Length + Back), halfWidth = (float)s.HalfWidth };
                    return since < t.Move.Active;
                case ShapeKind.Ring:
                    p.Veil = new Veil { form = Veil.Form.Ring, radius = (float)s.Radius, inner = (float)s.Inner };
                    return since < t.Move.Active;
                case ShapeKind.Falls:
                    p.X = t.Mark.Points[part].X; p.Z = t.Mark.Points[part].Z;
                    p.Duration = windup + part * s.Every;
                    p.Veil = new Veil { form = Veil.Form.Circle, radius = (float)s.Radius };
                    return since < part * s.Every + MoveShape.FallTime;
                default: return Running(s, part, since, windup, ref p);
            }
        }

        private const double Back = 0.3;

        /// <summary>The first part is the ground that it will cross, and the second its crest.</summary>
        private static bool Running(in MoveShape s, int part, double since, double windup, ref VeilPart p)
        {
            bool wave = s.Kind == ShapeKind.Wave;
            double reach = wave ? s.Radius : s.Length, at = s.Speed * Math.Max(0, since);
            if (since > reach / s.Speed) return false;
            p.IsPath = part == 0;
            if (part == 0 && wave)
            {
                p.Veil = new Veil { form = Veil.Form.Ring, radius = (float)(reach + s.Thickness), inner = (float)Math.Max(0, at - s.Thickness) };
                return true;
            }
            if (part == 0)
            {
                // The wall is as thick behind its middle as before it, so it begins a little behind the origin.
                p.X -= StableMath.Sin(p.Yaw) * s.Thickness; p.Z -= StableMath.Cos(p.Yaw) * s.Thickness;
                p.Veil = new Veil { form = Veil.Form.Line, length = (float)(reach + s.Thickness * 2), halfWidth = (float)s.HalfWidth };
                return true;
            }
            if (since < -0.35) return false;
            p.Elapsed = p.Duration = windup;
            if (wave) p.Veil = new Veil { form = Veil.Form.Ring, radius = (float)(at + s.Thickness), inner = (float)Math.Max(0, at - s.Thickness) };
            else
            {
                double from = at - s.Thickness;
                p.X += StableMath.Sin(p.Yaw) * from; p.Z += StableMath.Cos(p.Yaw) * from;
                p.Veil = new Veil { form = Veil.Form.Line, length = (float)(s.Thickness * 2), halfWidth = (float)s.HalfWidth };
            }
            return true;
        }
    }
}
