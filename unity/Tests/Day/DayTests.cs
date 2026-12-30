using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace LongNight.Day.Tests
{
    public sealed class DayTests
    {
        internal static readonly string Root = Find();
        private static readonly DayFile File_ = JsonConvert.DeserializeObject<DayFile>(File.ReadAllText(Path.Combine(Root, "Assets/LongNight/World/day.json")))!;
        private static readonly DayPhases Twelve = DayPhases.FromLengths(45, 315, 75, 285);
        private static DayCurve Curve() => new DayCurve(File_, Twelve);

        [Test]
        public void AgreesWithThePictures()
        {
            // Written by tools/unity/detail/day.py. A difference means that the pictures show another day than the game.
            var rows = JObject.Parse(File.ReadAllText(Path.Combine(Root, "Tests/Day/Fixtures/day-samples.json")))["rows"]!.ToObject<double[][]>()!;
            DayCurve curve = Curve();
            foreach (double[] r in rows)
            {
                curve.Sample(r[0], out DayLook l);
                double[] got = { r[0], l.sunLux, l.sunColor.g, l.moonLux, l.skyNits, l.skyLow.b, l.fogMetres, l.mist, l.ev, l.saturation, l.frost, l.sun.azimuth, l.sun.height, l.sun.share, l.moon.azimuth, l.moon.height, l.moon.share };
                for (int i = 0; i < r.Length; i++) Assert.That(got[i], Is.EqualTo(r[i]).Within(1e-4 * Math.Max(1, Math.Abs(r[i]))), $"value {i} at {r[0]:F3}");
            }
        }

        [Test]
        public void HasAtLeastEightMomentsAndGoesThroughEachOfThem()
        {
            Assert.That(File_.moments, Has.Length.GreaterThanOrEqualTo(8));
            DayCurve curve = Curve();
            foreach (MomentEntry m in File_.moments)
            {
                curve.Sample(Twelve.When(m.phase, m.at), out DayLook l);
                Assert.That(l.ev, Is.EqualTo(m.ev).Within(1e-3), m.name);
                Assert.That(l.skyNits, Is.EqualTo(m.skyNits).Within(m.skyNits * 1e-3), m.name);
            }
        }

        /// <summary>What a grey stone in the shade looks like after exposure may drift, but never jump or swing.</summary>
        [Test]
        public void DoesNotPump()
        {
            DayCurve curve = Curve();
            const int frames = 12 * 60 * 60;
            double before = 0, least = 99, most = -99, lastTurn = 0;
            int turns = 0, direction = 0;
            for (int i = 0; i <= frames; i++)
            {
                curve.Sample((double)i / frames, out DayLook l);
                double lit = Math.Log(l.skyNits * Math.PI + l.sunLux * l.sun.share * Math.Max(0.1, Math.Sin(l.sun.height * Math.PI / 180)) + l.moonLux * l.moon.share * Math.Max(0.1, Math.Sin(l.moon.height * Math.PI / 180)), 2) - l.ev;
                if (i > 0) Assert.That(Math.Abs(lit - before), Is.LessThan(0.004), $"a step at {12.0 * i / frames:F2} min");
                least = Math.Min(least, lit); most = Math.Max(most, lit);
                int now = Math.Sign(lit - before);
                if (i > 0 && now != 0 && now != direction) { if (direction != 0 && Math.Abs(lit - lastTurn) > 0.12) turns++; direction = now; lastTurn = lit; }
                before = lit;
            }
            TestContext.Out.WriteLine($"grey stone in the open: {least:F2} to {most:F2} stops, {turns} turns");
            Assert.That(most - least, Is.LessThan(2.6));
            Assert.That(turns, Is.LessThanOrEqualTo(8));
        }

        /// <summary>The one light changes from sun to moon only while neither can throw a shadow that anybody sees.</summary>
        [Test]
        public void ChangesFromSunToMoonInTheDark()
        {
            DayCurve curve = Curve();
            bool moon = false;
            for (int i = 0; i < 43200; i++)
            {
                curve.Sample(i / 43200.0, out DayLook l);
                double s = l.sunLux * l.sun.share, m = l.moonLux * l.moon.share;
                bool now = moon ? !(s > m * 1.5) : m > s * 1.5;
                if (now != moon && i > 0) Assert.That(Math.Max(s, m) / (l.skyNits * Math.PI), Is.LessThan(0.05), $"at {i / 3600.0:F2} min");
                moon = now;
            }
        }

        [Test]
        public void TurnsTheSunSlowlyEnoughForItsShadows()
        {
            DayCurve curve = Curve();
            double most = 0;
            curve.Sample(0, out DayLook a);
            for (int i = 1; i <= 43200; i++)
            {
                curve.Sample(i / 43200.0, out DayLook b);
                if (a.sun.share > 0.3 && b.sun.share > 0.3) most = Math.Max(most, Math.Sqrt(Math.Pow((b.sun.azimuth - a.sun.azimuth) * Math.Cos(b.sun.height * Math.PI / 180), 2) + Math.Pow(b.sun.height - a.sun.height, 2)));
                a = b;
            }
            TestContext.Out.WriteLine($"{most * 60:F2} degrees a second");
            Assert.That(most * 60, Is.InRange(0.2, 1.2));
        }

        [Test]
        public void LightsWindowsAndLampsOneByOne()
        {
            DayCurve curve = Curve();
            int WindowsAt(double t) => Enumerable.Range(0, 88).Count(i => curve.Window(t, i / 88f) > 0.5f);
            int LampsAt(double t) => Enumerable.Range(0, 68).Count(i => curve.Lamp(t, i / 68f) > 0.5f);
            Assert.That(WindowsAt(Twelve.When("day", 0.5)), Is.Zero);
            Assert.That(LampsAt(Twelve.When("day", 0.5)), Is.Zero);
            Assert.That(WindowsAt(Twelve.When("dusk", 0.4)), Is.InRange(20, 70));
            Assert.That(LampsAt(Twelve.When("dusk", 0.45)), Is.InRange(15, 50));
            Assert.That(WindowsAt(Twelve.When("dusk", 0.99)), Is.EqualTo(88));
            Assert.That(LampsAt(Twelve.When("night", 0.5)), Is.EqualTo(68));
            Assert.That(WindowsAt(Twelve.When("night", 0.95)), Is.InRange(8, 30), "a few keep a light all night");
            Assert.That(LampsAt(Twelve.When("day", 0.02)), Is.Zero);
        }

        [Test]
        public void FitsADayOfAnotherLength()
        {
            // A clock that starts at sunrise and knows no dawn of its own.
            var other = new DayPhases(0.96, 0.02, 0.55, 0.66);
            var curve = new DayCurve(File_, other);
            curve.Sample(0.28, out DayLook noon); curve.Sample(0.8, out DayLook night);
            Assert.That(noon.ev, Is.GreaterThan(7)); Assert.That(night.ev, Is.LessThan(2));
            Assert.That(noon.sun.height, Is.GreaterThan(35)); Assert.That(night.moon.height, Is.GreaterThan(35)); Assert.That(night.sun.height, Is.Zero);
        }

        [Test]
        public void MakesNoGarbage()
        {
            DayCurve curve = Curve();
            curve.Sample(0.1, out _); curve.Window(0.1, 0.5f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) { curve.Sample(i / 1000.0, out _); curve.Window(i / 1000.0, 0.3f); }
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        }

        private static string Find()
        {
            for (DirectoryInfo? d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
                if (Directory.Exists(Path.Combine(d.FullName, "Assets/LongNight"))) return d.FullName;
            throw new DirectoryNotFoundException("unity/Assets/LongNight");
        }
    }
}
