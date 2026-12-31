#nullable enable
using System;
using System.Numerics;
using LongNight.Rules;

namespace LongNight.Session
{
    // How the chain hangs and where each piece of it lies. It uses nothing else of the session, so that Tests/Motion/Strips can draw it.
    public static partial class Hooks
    {
        /// <summary>
        /// The things of tools/unity/veteran.py, in metres: from one piece of two links to the next, the ring of the grapnel behind
        /// its shoulder, how far its claws stand ahead of that, and more pieces than the longest chain has.
        /// </summary>
        public const float Pitch = 0.108f, Ring = 0.10f, Claws = 0.19f;
        public const int MostPieces = 140;
        /// <summary>So deep the claws go into whatever they take hold of.</summary>
        private const float Sinks = 0.06f;

        public struct Laid { public Vector3 At; public Quaternion Turn; }

        /// <summary>
        /// How far a chain hangs through in its middle, in metres. It is slack while the hook flies out and when it runs back,
        /// and straight as soon as something pulls at the other end.
        /// </summary>
        /// <param name="tension">0 for slack, 1 for taut.</param>
        public static double Sag(double length, double tension) => Math.Min(1.1, 0.10 * length) * (1 - GameMath.Clamp(tension));

        /// <summary>One point of the chain, from the arm at 0 to the hook at 1: how far below the straight line, and how far to the side it sways.</summary>
        public static (double Down, double Aside) Hangs(double part, double length, double tension, double time)
        {
            double bow = 4 * part * (1 - part), slack = 1 - GameMath.Clamp(tension);
            // A chain that is let out in a hurry runs in waves, and one that has just been pulled tight sings a little.
            double wave = Math.Sin(part * length * 1.9 - time * 26) * 0.07 * slack * Math.Min(1, length / 3) * bow, song = Math.Sin(part * Math.PI * 3) * Math.Sin(time * 90) * 0.02 * GameMath.Clamp(tension) * Math.Exp(-time * 6);
            return (Sag(length, tension) * bow + song, wave);
        }

        /// <summary>The grapnel at the end of its chain, with its claws at the hook. Near the arm it sits in the muzzle as it does at rest.</summary>
        /// <param name="from">The muzzle.</param>
        /// <param name="head">Where the hook is, as the rules have it.</param>
        /// <param name="way">Where it was shot, for as long as it is not yet anywhere.</param>
        public static Laid Grapnel(Vector3 from, Vector3 head, Vector3 way, double tension, double time)
        {
            Vector3 line = head - from; float length = line.Length();
            // It looks along the last hand of the chain, and comes out of the barrel straight.
            Vector3 along = length > 0.6f ? head - On(from, line, 0.97f, tension, time) : length > 0.05f ? line : way;
            along = Vector3.Normalize(along);
            return new Laid { At = head - along * Math.Min(Claws - Sinks, length), Turn = Along(along) };
        }

        /// <summary>
        /// Lays the pieces one behind the other from the ring back to the arm, each at its true length. The last one reaches
        /// into the barrel. So a chain that is let out comes out of the muzzle, and no link ever slides through another.
        /// </summary>
        /// <returns>How many there are. +Y of each looks to the arm.</returns>
        public static int Lay(Vector3 from, in Laid grapnel, double tension, double time, Laid[] into)
        {
            Vector3 ring = grapnel.At - Vector3.Transform(Vector3.UnitY, grapnel.Turn) * Ring, line = ring - from; float length = line.Length();
            if (length < 0.02f || Vector3.Dot(line, grapnel.At - from) <= 0) return 0;
            // A shallow arc is longer than its chord by so much.
            double sag = Sag(length, tension) / length, arc = length * (1 + 8.0 / 3 * sag * sag);
            int count = Math.Min(Math.Min(MostPieces, into.Length), (int)Math.Ceiling(arc / Pitch));
            float step = (float)Math.Max(Pitch / arc, 1.0 / count * (arc > count * Pitch ? 1 : 0));
            Vector3 at = ring;
            for (int i = 0; i < count; i++)
            {
                Vector3 next = On(from, line, 1 - (i + 1) * step, tension, time), along = next - at; float far = along.Length();
                along = far > 1e-5f ? along / far : -line / length;
                // Turned by half a right angle, so that neither of its two links is ever seen as a mere stroke.
                into[i] = new Laid { At = at, Turn = Along(along) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.6f) };
                at = next;
            }
            return count;
        }

        /// <summary>A point of the chain, and beyond the arm one on the straight line.</summary>
        private static Vector3 On(Vector3 from, Vector3 line, float part, double tension, double time)
        {
            (double down, double aside) = Hangs(Math.Max(0, part), line.Length(), tension, time);
            Vector3 side = Vector3.Cross(Vector3.UnitY, line); side = side.LengthSquared() > 1e-9f ? Vector3.Normalize(side) : Vector3.Zero;
            return from + line * part - Vector3.UnitY * (float)down + side * (float)aside;
        }

        /// <summary>+Y along a direction, and +Z as near to the sky as that allows.</summary>
        private static Quaternion Along(Vector3 y)
        {
            Vector3 z = Vector3.UnitY - y * y.Y; if (z.LengthSquared() < 1e-6f) z = Vector3.UnitZ - y * y.Z;
            z = Vector3.Normalize(z); Vector3 x = Vector3.Cross(y, z);
            return Quaternion.CreateFromRotationMatrix(new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1));
        }
    }
}
