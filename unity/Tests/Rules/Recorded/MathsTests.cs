using System.Text.Json;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>Random numbers and mathematics against the browser version. No tolerance: every bit must agree.</summary>
    public sealed class MathsTests
    {
        private static readonly JsonElement Recorded = Fixture.Load("maths");

        [Test]
        public void RandomSequencesAreTheSame()
        {
            foreach (JsonElement row in Recorded.GetProperty("random").EnumerateArray())
            {
                var random = new Rng((uint)row[0].GetInt64());
                foreach (JsonElement expected in row[1].EnumerateArray()) Assert.That(random.Next(), Is.EqualTo(expected.GetDouble()), $"seed {row[0]}");
            }
        }

        [Test]
        public void HashesAndNoiseAreTheSame()
        {
            foreach (JsonElement row in Recorded.GetProperty("hash").EnumerateArray()) Assert.That(Noise.Hash(row.I(0), row.I(1), row.I(2)), Is.EqualTo(row.D(3)), row.GetRawText());
            foreach (JsonElement row in Recorded.GetProperty("noise").EnumerateArray())
            {
                Assert.That(Noise.Value(row.D(0), row.D(1), row.I(2)), Is.EqualTo(row.D(3)), row.GetRawText());
                Assert.That(Noise.Fractal(row.D(0), row.D(1), 3, row.I(2)), Is.EqualTo(row.D(4)), row.GetRawText());
            }
        }

        [Test]
        public void FunctionsAreTheSame()
        {
            foreach (JsonElement row in Recorded.GetProperty("functions").EnumerateArray())
            {
                double x = row.D(0), y = row.D(1);
                double[] actual = { StableMath.Sin(x), StableMath.Cos(x), StableMath.Atan2(x, y), StableMath.Exp(x / 50), StableMath.Hypot(x, y) };
                for (int i = 0; i < actual.Length; i++)
                {
                    double expected = row[i + 2].ValueKind == JsonValueKind.String ? double.PositiveInfinity : row.D(i + 2);
                    Assert.That(actual[i], Is.EqualTo(expected), $"function {i} of {row.GetRawText()}");
                }
            }
        }

        [Test]
        public void AnglesAndDaylightAreTheSame()
        {
            foreach (JsonElement row in Recorded.GetProperty("angles").EnumerateArray())
            {
                Assert.That(GameMath.WrapAngle(row.D(0)), Is.EqualTo(row.D(2)));
                Assert.That(GameMath.DampAngle(row.D(0), row.D(1), 11, Simulation.Step), Is.EqualTo(row.D(3)));
            }
            var clock = new DayClock(TableTests.BrowserCycle);
            foreach (JsonElement row in Recorded.GetProperty("day").EnumerateArray())
            {
                Assert.That(DayClock.DaylightAt(row.D(0), clock.Dusk, clock.Nightfall), Is.EqualTo(row.D(1)));
                Assert.That(DayClock.SunHeight(row.D(0), clock.Nightfall), Is.EqualTo(row.D(2)));
            }
        }

        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(1e300)]
        [TestCase(-1e18)]
        public void ExtremeAnglesDoNoHarm(double angle)
        {
            double s = StableMath.Sin(angle), c = StableMath.Cos(angle);
            Assert.That(double.IsNaN(s) || (s >= -1 && s <= 1 && c >= -1 && c <= 1));
        }

        [Test]
        public void ConvertsToUnitySpaceAndBack()
        {
            // Facing east in the rules (+X) is facing -X in Unity, which is a rotation of -90 degrees.
            Assert.That(UnitySpace.X(3), Is.EqualTo(-3));
            Assert.That(UnitySpace.ToUnityYaw(System.Math.PI / 2), Is.EqualTo(-90).Within(1e-12));
            Assert.That(UnitySpace.FromUnityYaw(UnitySpace.ToUnityYaw(1.234)), Is.EqualTo(1.234).Within(1e-12));
        }
    }
}
