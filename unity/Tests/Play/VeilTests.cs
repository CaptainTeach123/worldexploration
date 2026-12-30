using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Rules;
using LongNight.Session;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    /// <summary>What is painted on the ground must be what the server strikes.</summary>
    public class VeilTests
    {
        public static IEnumerable<Move> All => Moves.All;

        [TestCaseSource(nameof(All))]
        public void TheMarkIsTheBlow(Move move)
        {
            var random = new Random(8);
            GroundPoint[] points = Enumerable.Range(0, move.Shape.Count).Select(_ => new GroundPoint(40 + random.NextDouble() * 12 - 6, -900 + random.NextDouble() * 12 - 6)).ToArray();
            var mark = new Mark(40, -900, 0.7, points);
            var state = new TelegraphState(3, 1, move, mark, 100000, true);
            int inside = 0;
            for (int i = 0; i < 6000; i++)
            {
                double r = move.Shape.Extent + 1.5, x = 40 + (random.NextDouble() * 2 - 1) * r, z = -900 + (random.NextDouble() * 2 - 1) * r;
                double since = random.NextDouble() * move.Lasts;
                bool struck = move.Shape.Covers(mark, since, move.Active, x, z), drawn = false, near = false;
                for (int part = 0; part < Veils.CountOf(state); part++)
                {
                    if (!Veils.TryPart(state, part, 100000 + since * 1000, out VeilPart p) || p.IsPath) continue;
                    // A falling disc strikes at its own moment and not before.
                    if (move.Shape.Kind == ShapeKind.Falls && p.Elapsed < p.Duration) continue;
                    double dx = x - p.X, dz = z - p.Z, s = Math.Sin(p.Yaw), c = Math.Cos(p.Yaw);
                    float edge = p.Veil.Edge((float)(dx * c - dz * s), (float)(dx * s + dz * c));
                    drawn |= edge < 0; near |= Math.Abs(edge) < 0.02f;
                    Assert.That(edge < 0 && Math.Max(Math.Abs(dx * c - dz * s), Math.Abs(dx * s + dz * c)) > p.Veil.Reach, Is.False, "It reaches beyond its picture.");
                }
                if (near) continue;
                Assert.That(drawn, Is.EqualTo(struck), $"{move.Id} at {x - 40:0.00} {z + 900:0.00}, {since:0.00} s after landing");
                if (struck) inside++;
            }
            Assert.That(inside, Is.GreaterThan(20));
        }

        [TestCaseSource(nameof(All))]
        public void EverythingThatWillBeStruckIsAnnounced(Move move)
        {
            var random = new Random(8);
            GroundPoint[] points = Enumerable.Range(0, move.Shape.Count).Select(_ => new GroundPoint(random.NextDouble() * 12 - 6, random.NextDouble() * 12 - 6)).ToArray();
            var mark = new Mark(0, 0, -2, points);
            var state = new TelegraphState(3, 1, move, mark, 100000, true);
            for (int i = 0; i < 3000; i++)
            {
                double r = move.Shape.Extent + 1, x = (random.NextDouble() * 2 - 1) * r, z = (random.NextDouble() * 2 - 1) * r;
                bool drawn = false;
                for (int part = 0; part < Veils.CountOf(state); part++)
                {
                    if (!Veils.TryPart(state, part, 100000 - move.Windup * 1000, out VeilPart p)) continue;
                    double dx = x - p.X, dz = z - p.Z, s = Math.Sin(p.Yaw), c = Math.Cos(p.Yaw);
                    drawn |= p.Veil.Edge((float)(dx * c - dz * s), (float)(dx * s + dz * c)) < 0.02f;
                    Assert.That(p.Elapsed, Is.EqualTo(0).Within(1e-6));
                }
                if (move.Shape.Threatens(mark, x, z)) Assert.That(drawn, $"{move.Id} at {x:0.00} {z:0.00}");
            }
        }
    }
}
