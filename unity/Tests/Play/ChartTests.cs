using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Interface;
using LongNight.Rules;
using LongNight.Session;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    /// <summary>Whether the map shows places where they are, and nothing that nobody has seen.</summary>
    public class ChartTests
    {
        private static readonly WorldMap Map = new WorldMap();

        // --- Coordinates ---

        [Test]
        public void KnownPlacesLieWhereTheyShouldWithNorthUp()
        {
            var lens = new ChartLens(0, 0, 4, 0);
            Goals goals = new Goals(Map);
            // The gate is north, so it is up. The guild is on the east side of the square, so it is right.
            lens.ToPoints(goals.WayOut.At.X, goals.WayOut.At.Z, out float x, out float y);
            Assert.That((x, y), Is.EqualTo((0f, -492f)));
            Placement guild = Map.Settlements.First(p => p.Tag == "Guild of Wardens"), inn = Map.Settlements.First(p => p.Tag == "The Drowned Lantern"), church = Map.Settlements.First(p => p.Kind == "church");
            lens.ToPoints(guild.X, guild.Z, out x, out _); Assert.That(x, Is.EqualTo(130).Within(0.01));
            lens.ToPoints(inn.X, inn.Z, out x, out y); Assert.That(x < 0 && y < 0, "The inn lies in the north-west of the square.");
            lens.ToPoints(church.X, church.Z, out _, out y); Assert.That(y, Is.GreaterThan(0), "The cathedral lies south.");
            Landmark abbey = Map.FindLandmark("abbey")!;
            lens.ToPoints(abbey.X, abbey.Z, out _, out y); Assert.That(y, Is.LessThan(-19000));
        }

        /// <summary>The camera is worked out here as Unity does it, so that the two agree by more than a shared mistake.</summary>
        [TestCase(-45), TestCase(0), TestCase(90), TestCase(137), TestCase(-180)]
        public void UpOnTheMapIsUpOnTheScreen(double viewYaw)
        {
            var player = new GroundPoint(12, -40);
            var lens = new ChartLens(player.X, player.Z, 3, ChartLens.TurnFor(viewYaw));
            double a = viewYaw * Math.PI / 180;
            foreach (GroundPoint place in new[] { new GroundPoint(0, -118), new GroundPoint(24.5, 9), new GroundPoint(-90, -3) })
            {
                // Unity: x has the other sign. Forward is (sin, cos) and right is (cos, -sin) in x and z.
                double ux = UnitySpace.X(place.X) - UnitySpace.X(player.X), uz = place.Z - player.Z;
                double up = ux * Math.Sin(a) + uz * Math.Cos(a), right = ux * Math.Cos(a) - uz * Math.Sin(a);
                lens.ToPoints(place.X, place.Z, out float x, out float y);
                Assert.That((x / 3.0, -y / 3.0), Is.EqualTo((right, up)).Using<(double, double)>((p, q) => Math.Abs(p.Item1 - q.Item1) + Math.Abs(p.Item2 - q.Item2) < 1e-3 ? 0 : 1));
                GroundPoint back = lens.ToPlace(x, y);
                Assert.That(back.DistanceTo(place), Is.LessThan(1e-3));
                // An arrow of the player who looks at the place points at it.
                double heading = lens.Heading(GameMath.Heading(place.X - player.X, place.Z - player.Z)) * Math.PI / 180;
                Assert.That(Math.Sin(heading) * -y - Math.Cos(heading) * x, Is.EqualTo(0).Within(0.02));
                Assert.That(Math.Sin(heading) * x + Math.Cos(heading) * -y, Is.GreaterThan(0));
            }
        }

        [Test]
        public void AtTheStartOfTheGameTheGateIsDownAndLeft()
        {
            var lens = new ChartLens(Gravehaven.SpawnX, Gravehaven.SpawnZ, 1, ChartLens.TurnFor(-45));
            lens.ToPoints(Gravehaven.GateX, Gravehaven.GateZ, out float x, out float y);
            Assert.That(x < -60 && y > 60, $"{x}, {y}");
        }

        [Test]
        public void PushingAndZoomingKeepHoldOfThePaper()
        {
            var lens = new ChartLens(10, -300, 2, 33);
            GroundPoint held = lens.ToPlace(120, -40);
            lens.Pushed(30, 15).ToPoints(held.X, held.Z, out float x, out float y);
            Assert.That((x, y), Is.EqualTo((150f, -25f)).Using<(float, float)>((p, q) => Math.Abs(p.Item1 - q.Item1) + Math.Abs(p.Item2 - q.Item2) < 0.01 ? 0 : 1));
            lens.Zoomed(5.5, 120, -40).ToPoints(held.X, held.Z, out x, out y);
            Assert.That((x, y), Is.EqualTo((120f, -40f)).Using<(float, float)>((p, q) => Math.Abs(p.Item1 - q.Item1) + Math.Abs(p.Item2 - q.Item2) < 0.01 ? 0 : 1));
        }

        // --- What is drawn ---

        /// <summary>How dark the ink is at a place, from 0 to 1.</summary>
        private static double Ink(byte[] bytes, ChartTile t, double x, double z, double radius = 0.4)
        {
            double k = (InkCanvas.Size - 2.0) / t.Side, sum = 0;
            int n = 0, r = Math.Max(1, (int)(radius * k)), i = (int)((x - t.West) * k) + 1, j = (int)((z - t.North) * k) + 1;
            for (int dj = -r; dj <= r; dj++)
                for (int di = -r; di <= r; di++)
                {
                    if (i + di < 0 || j + dj < 0 || i + di >= InkCanvas.Size || j + dj >= InkCanvas.Size) continue;
                    int at = ((j + dj) * InkCanvas.Size + i + di) * 4;
                    double tone = (bytes[at] + bytes[at + 1] * 2 + bytes[at + 2]) / 1020.0;
                    sum += bytes[at + 3] / 255.0 * (1 - tone); n++;
                }
            return sum / n;
        }

        private static ChartTile TileAt(bool city, double x, double z) =>
            (city ? ChartTile.City() : ChartTile.Country()).First(t => x >= t.West && x < t.West + t.Side && z >= t.North && z < t.North + t.Side);

        [Test]
        public void HousesAreInkAndStreetsAreNot()
        {
            var painter = new ChartPainter(Map);
            var known = new Discovery();
            var bytes = new byte[InkCanvas.Size * InkCanvas.Size * 4];
            foreach (Placement p in Map.Settlements.Where(p => p.Kind == "house" && Math.Abs(p.X) < 14 && p.Z < -40).Take(8))
            {
                ChartTile t = TileAt(true, p.X, p.Z);
                Assert.That(painter.Paint(t, known, bytes, false), Is.True);
                double street = p.X > 0 ? 1.6 : -1.6;
                if (street < t.West + 1 || street > t.West + t.Side - 1 || p.Z < t.North + 2 || p.Z > t.North + t.Side - 2) street = 0;
                double house = Ink(bytes, t, p.X, p.Z, 1.5);
                Assert.That(house, Is.GreaterThan(0.25), p.Id);
                if (street != 0) Assert.That(Ink(bytes, t, street, p.Z, 1), Is.LessThan(house * 0.7), p.Id);
            }
        }

        [Test]
        public void TheWoodKeepsItsSecrets()
        {
            var painter = new ChartPainter(Map);
            var known = new Discovery();
            var bytes = new byte[InkCanvas.Size * InkCanvas.Size * 4];
            Landmark wagon = Map.FindLandmark("wagon")!;
            ChartTile t = TileAt(false, wagon.X, wagon.Z);
            Assert.That(painter.Paint(t, known, bytes, false), Is.False, "Nobody has been there.");
            known.Reveal(wagon.X, wagon.Z);
            Assert.That(painter.Paint(t, known, bytes, false), Is.True);
            double k = (InkCanvas.Size - 2.0) / t.Side;
            int inked = 0;
            for (int j = 0; j < InkCanvas.Size; j++)
                for (int i = 0; i < InkCanvas.Size; i++)
                {
                    if (bytes[(j * InkCanvas.Size + i) * 4 + 3] == 0) continue;
                    inked++;
                    Assert.That(GameMath.Distance(t.West + i / k, t.North + j / k, wagon.X, wagon.Z), Is.LessThan(Discovery.Sight + Discovery.Cell * 1.6));
                }
            Assert.That(inked, Is.GreaterThan(1000));
        }

        [Test]
        public void EveryPlaceOfTheWorldIsOnSomePiece()
        {
            foreach (Landmark l in Map.Landmarks) Assert.DoesNotThrow(() => TileAt(false, l.X, l.Z), l.Name);
            for (double s = 0; s < Map.Terrain.Road.Length; s += 20) { RoadPoint p = Map.Terrain.Road.At(s); TileAt(false, p.X, p.Z); }
            Assert.That(ChartTile.City().Concat(ChartTile.Country()), Is.Unique);
        }

        [Test]
        public void NeighbouringPiecesFitTogether()
        {
            var painter = new ChartPainter(Map);
            var known = new Discovery();
            byte[] a = new byte[InkCanvas.Size * InkCanvas.Size * 4], b = new byte[a.Length];
            painter.Paint(new ChartTile(true, 2, 1), known, a, false); painter.Paint(new ChartTile(true, 2, 2), known, b, false);
            const int n = InkCanvas.Size;
            // The last two rows of the one are the first two of the other.
            for (int i = 0; i < n * 4; i++) Assert.That(Math.Abs(a[(n - 2) * n * 4 + i] - b[i]), Is.LessThan(4), $"point {i / 4}");
        }

        /// <summary>What a companion finds far away is drawn as well, and nothing is painted twice for nothing.</summary>
        [Test]
        public void WhatACompanionFindsIsPainted()
        {
            var known = new Discovery();
            var orders = new ChartOrders(known);
            var last = new Dictionary<ChartTile, Discovery>();
            int Work() { int n = 0; while (orders.TryTake(0, 0, out ChartTile t, out Discovery d)) { last[t] = d; n++; } return n; }
            Assert.That(Work(), Is.GreaterThan(ChartTile.City().Count()));
            Assert.That(Work(), Is.Zero);
            for (double s = 0; s <= 1200; s += 5)
            {
                RoadPoint p = Map.Terrain.Road.At(s);
                known.Reveal(p.X, p.Z);
                // The study is slower than the walker.
                if (s % 60 == 0 && orders.TryTake(0, 0, out ChartTile t, out Discovery d)) last[t] = d;
            }
            Assert.That(Work(), Is.GreaterThan(0));
            foreach (ChartTile t in ChartTile.Country())
            {
                int now = known.Count(t.West, t.North, t.West + t.Side, t.North + t.Side);
                Assert.That(last.TryGetValue(t, out Discovery? d) ? d.Count(t.West, t.North, t.West + t.Side, t.North + t.Side) : 0, Is.EqualTo(now), t.ToString());
            }
            known.Reveal(Map.Terrain.Road.At(600).X, Map.Terrain.Road.At(600).Z);
            Assert.That(Work(), Is.Zero, "Nothing new was seen.");
        }

        /// <summary>The dots begin at the player, however far the goal is and however near the sheet.</summary>
        [Test]
        public void TheDotsBeginAtThePlayer()
        {
            Goals goals = new Goals(Map);
            var ways = new Ways(new WorldMap());
            var known = new Discovery();
            var path = new List<GroundPoint>();
            var dots = new ChartDots();
            RoadPoint wood = Map.Terrain.Road.At(1960);
            for (int stage = 0; stage <= 5; stage++)
            {
                QuestState q = Expedition.StateAt(stage, Map);
                Goal goal = goals.OfStage(stage, q.Title, q.Target)!;
                foreach (GroundPoint at in new[] { new GroundPoint(Gravehaven.SpawnX, Gravehaven.SpawnZ), new GroundPoint(wood.X, wood.Z) })
                {
                    known.Reveal(at.X, at.Z);
                    Assert.That(ways.TryFind(at, goal.At, path));
                    var route = new Route(goal, path);
                    foreach (double scale in new[] { 0.17, 0.32, 0.8, 1.9, 2.5, 4.13, 6, 9 })
                    {
                        // Only as far as there is a way at all: near the goal its own mark is enough.
                        if (route.Left < 2 * ChartDots.Gap / scale) continue;
                        var lens = new ChartLens(at.X, at.Z, scale, 135);
                        double reach = ChartDots.ReachOf(1610, 1141, scale, false);
                        dots.Lay(route, known, lens, reach);
                        Assert.That(dots.All.Count, Is.InRange(1, ChartDots.Most));
                        Assert.That(dots.All.Min(d => d.At.DistanceTo(at)), Is.LessThan(2 * ChartDots.Gap / scale), $"stage {stage}, scale {scale}");
                        Assert.That(dots.AreStale(lens, reach, route.Left), Is.False);
                        Assert.That(dots.AreStale(lens.Pushed(900, 0), reach, route.Left), Is.True, "A pushed sheet needs others.");
                    }
                }
            }
        }

        [Test]
        public void NamesDoNotLieAcrossEachOther()
        {
            var names = new ChartNames();
            Assert.That(names.TryPut(0, 0, 200, 28), Is.True);
            Assert.That(names.TryPut(120, 5, 100, 28), Is.False);
            Assert.That(names.TryPut(120, 40, 100, 28), Is.True);
            Assert.That(names.TryPut(160, 5, 100, 28), Is.True);
            Assert.That(ChartSigns.NameOf(new Goals(Map).Houses.Last()), Is.EqualTo("Cathedral of the\nLamp Unfailing"));
        }

        // --- The dark ---

        /// <summary>Adds up the ink of all triangles over a place.</summary>
        private static double InkAt(List<ChartDepth.Corner> c, List<ushort> order, double x, double z)
        {
            double rest = 1;
            for (int t = 0; t < order.Count; t += 3)
            {
                ChartDepth.Corner a = c[order[t]], b = c[order[t + 1]], d = c[order[t + 2]];
                double area = (b.X - a.X) * (d.Z - a.Z) - (b.Z - a.Z) * (d.X - a.X), u = ((b.X - x) * (d.Z - z) - (b.Z - z) * (d.X - x)) / area, v = ((d.X - x) * (a.Z - z) - (d.Z - z) * (a.X - x)) / area;
                if (u < 0 || v < 0 || u + v > 1) continue;
                rest *= 1 - (a.Strength * u + b.Strength * v + d.Strength * (1 - u - v));
            }
            return 1 - rest;
        }

        [Test]
        public void TheDarkLiesWhereTheRulesSay()
        {
            var corners = new List<ChartDepth.Corner>();
            var order = new List<ushort>();
            ChartDepth.Lay(1.3, corners, order);
            Assert.That(corners.Count, Is.LessThan(65536));
            for (int t = 0; t < order.Count; t += 3)
            {
                // Unity leaves out whatever lies the other way round.
                ChartDepth.Corner a = corners[order[t]], b = corners[order[t + 1]], c = corners[order[t + 2]];
                Assert.That((b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X), Is.GreaterThan(-1e-6));
            }
            var random = new Random(5);
            int looked = 0;
            for (int i = 0; i < 900; i++)
            {
                double x = random.NextDouble() * 1600 - 800, z = random.NextDouble() * 5600 - 5200, far = Depth.Metres(x, z);
                // Not on a line, nor where two tones meet.
                if (far < 20 && far > 0 || Depth.Borders.Any(b => Math.Abs(b.Out - far) < 20)) continue;
                looked++;
                Assert.That(InkAt(corners, order, x, z), Is.EqualTo(ChartDepth.Tones[Depth.StepAt(x, z)]).Within(1e-3), $"{x:0} {z:0}");
            }
            Assert.That(looked, Is.GreaterThan(600));
            Assert.That(ChartDepth.Tones, Is.Ordered.And.Property("Length").EqualTo(5));
        }

        [Test]
        public void EachNameOfTheDarkStandsInItsOwnStep()
        {
            Assert.That(ChartDepth.Titles().Count(), Is.EqualTo(8));
            foreach (ChartDepth.Title t in ChartDepth.Titles())
                foreach (double scale in new[] { 0.17, 0.32, 0.75, 1.9, 4, 9 })
                    foreach (double turn in new[] { 0.0, 135, -135, 90, 180 })
                        for (int i = 0; i < ChartDepth.Tries; i++)
                        {
                            GroundPoint at = ChartDepth.PlaceOf(t, i, scale, turn, out double degrees);
                            Assert.That(Depth.StepAt(at.X, at.Z), Is.EqualTo(t.Step), $"{t.Text} at {scale}");
                            Assert.That(degrees, Is.InRange(-90, 90), "Nobody reads standing on their head.");
                        }
        }

        [Test]
        public void SlantingNamesTakeOnlyTheRoomTheyNeed()
        {
            var names = new ChartNames();
            Assert.That(names.TryPutAslant(0, 0, 200, 25, 45), Is.True);
            Assert.That(names.TryPutAslant(60, -60, 60, 25, 45), Is.True, "Beside the slope there is room.");
            Assert.That(names.TryPutAslant(50, 50, 60, 25, 0), Is.False);
            Assert.That(names.TryPut(-50, -62, 80, 25), Is.False);
        }

        // --- Words and signs ---

        [Test]
        public void EveryPlaceHasADrawing()
        {
            Goals goals = new Goals(Map);
            foreach (Goal g in goals.Houses.Concat(goals.Places).Append(goals.WayOut)) Assert.That(Icons.Of(g.Sign), Is.Not.SameAs(Icons.Of("nothing")).And.Property("Length").GreaterThan(0), g.Name);
            foreach (string name in ChartSigns.Names)
                foreach (Drawing d in Icons.Of(name))
                    foreach (Stroke s in d.Strokes) Assert.That(s.X >= 0 && s.X <= 48 && s.Y >= 0 && s.Y <= 48, name);
        }

        [Test]
        public void TheMapSaysWhenTheGateOpens()
        {
            DayCycle c = DayCycle.Default;
            WorldState At(double seconds, bool open) => new WorldState(seconds / c.Length, 1, Weather.Clear, 0, open, 0);
            Assert.That(ChartWords.Gate(ChartWords.GateMinutes(At(200, true), c)), Is.Empty);
            Assert.That(ChartWords.Gate(ChartWords.GateMinutes(At(c.Daylight + 5, true), c)), Is.EqualTo("The gate shuts at nightfall, in a minute."));
            Assert.That(ChartWords.Gate(ChartWords.GateMinutes(At(c.Daylight + c.Twilight, false), c)), Is.EqualTo("The gate is shut until first light, in 5 minutes."));
            Assert.That(ChartWords.Gate(ChartWords.GateMinutes(At(c.Length - 10, false), c)), Is.EqualTo("The gate is shut until first light, in moments."));
            Assert.That((ChartWords.Paces(83), ChartWords.Paces(444), ChartWords.Paces(2063), ChartWords.Paces(0.4)), Is.EqualTo((85, 440, 2050, 5)));
        }

        [Test]
        public void OnlyWaysThroughTheWallNeedTheGate()
        {
            Goals goals = new Goals(Map);
            Assert.That(goals.WayOut.NeedsGate(0, 0), Is.True);
            Assert.That(goals.WayOut.NeedsGate(0, -200), Is.True, "Whoever comes home at night has to know that it is shut.");
            Assert.That(goals.Places[0].NeedsGate(0, -200), Is.False);
            Assert.That(goals.Houses[0].NeedsGate(0, 0), Is.False);
            Assert.That(goals.Houses[0].NeedsGate(0, -200), Is.True);
        }
    }
}
