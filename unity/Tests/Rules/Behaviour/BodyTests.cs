using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>
    /// "I want them to use their bodies to swarm and push players while at the same time players can push them out of the way.
    /// I do not want the player to automatically take damage."
    /// </summary>
    public sealed class BodyTests
    {
        private static readonly CallingId[] Everybody = Names.Callings.All.ToArray();

        [Test]
        public void TwelveWhoOnlyPressDoNoHarmInAMinute()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            Pack k = s.Puppets(p, FiendKind.Ribling, Demons.Ring(12, 2.5));
            double x = p.Body.X, z = p.Body.Z, way = 0, touched = 0;
            for (int i = 0; i < 60 * 30; i++)
            {
                k.AllLean(p, (i / 150) * 0.9 + (i % 12) * 0.1); s.Tick(a);
                way += GameMath.Distance(x, z, p.Body.X, p.Body.Z); x = p.Body.X; z = p.Body.Z; touched += s.Touching(p);
                Assert.That(p.Body.Action, Is.EqualTo(ActionId.Move), "a press is no blow");
            }
            Assert.That(p.Health, Is.EqualTo(p.FullHealth));
            Assert.That(a.Events.OfType<HitEvent>(), Is.Empty);
            Assert.That(touched / 1800, Is.GreaterThan(2), "they do press");
            Assert.That(way, Is.GreaterThan(15), "and they move somebody who only stands there");
        }

        /// <summary>One at 0.4 m/s, two at 0.8, three at 1.3 and never more. A guard halves it.</summary>
        [Test]
        public void MoreOfThemPushHarderAndNeverFasterThanTheyMay()
        {
            double Pace(int count, Buttons held)
            {
                (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
                Pack k = s.Puppets(p, FiendKind.Ribling, Enumerable.Range(0, count).Select(i => ((i - (count - 1) / 2.0) * 0.62, 0.8)).ToArray());
                for (int i = 0; i < 20; i++) { foreach (Fiend f in k.Members) Lean(f, i); s.Tick(a, Math.PI, held); }
                double z = p.Body.Z, most = 0;
                for (int i = 0; i < 60; i++) { double at = p.Body.Z; foreach (Fiend f in k.Members) Lean(f, i); s.Tick(a, Math.PI, held); most = Math.Max(most, at - p.Body.Z); }
                Assert.That(most * 30, Is.LessThan(Bodies.PressMost + 0.02), $"{count} of them");
                return (z - p.Body.Z) / 2;

                void Lean(Fiend f, int i) { int n = k.Members.IndexOf(f); f.Order = new Order { Gait = Gait.Press, Prey = p.Id, Side = (n - (count - 1) / 2.0) * 1.06 }; }
            }
            double one = Pace(1, Buttons.None), two = Pace(2, Buttons.None), three = Pace(3, Buttons.None), five = Pace(5, Buttons.None), guarded = Pace(3, Buttons.Block);
            TestContext.Out.WriteLine($"one {one:F2}, two {two:F2}, three {three:F2}, five {five:F2}, three against a guard {guarded:F2} m/s");
            Assert.That(one, Is.EqualTo(0.4).Within(0.08)); Assert.That(two, Is.EqualTo(0.8).Within(0.1)); Assert.That(three, Is.EqualTo(1.2).Within(0.15));
            Assert.That(five, Is.LessThan(1.32)); Assert.That(guarded, Is.EqualTo(three / 2).Within(0.15));
        }

        [Test]
        public void EverybodyGetsOutOfAFullRingFromEverySide([Values(Buttons.None, Buttons.Sprint, Buttons.Dodge)] Buttons how, [Values(0.0, 100.0)] double breath)
        {
            var slowest = new List<string>();
            foreach (CallingId c in Everybody)
            {
                for (int side = 0; side < 8; side++)
                {
                    (GameServer s, Bot a, ServerPlayer p) = Demons.Road(c);
                    Pack k = s.Puppets(p, side % 2 == 0 ? FiendKind.Ribling : FiendKind.Murmur, Demons.Ring(9, 1.1, 0.2));
                    double yaw = side * Math.PI / 4;
                    for (int i = 0; i < 30; i++) { k.AllLean(p); s.Tick(a); }
                    double x = p.Body.X, z = p.Body.Z, out_ = 0;
                    p.Body.Stamina = breath;
                    int ticks = 0;
                    for (; ticks < 180 && out_ < 2.5; ticks++)
                    {
                        if (breath == 0) p.Body.Stamina = 0;
                        k.AllLean(p); s.Tick(a, yaw, how == Buttons.Dodge ? ticks % 20 == 0 ? how : Buttons.None : how, Math.Sin(yaw), Math.Cos(yaw));
                        out_ = (p.Body.X - x) * Math.Sin(yaw) + (p.Body.Z - z) * Math.Cos(yaw);
                    }
                    Assert.That(out_, Is.GreaterThanOrEqualTo(2.5), $"{c.Name()} to {side}, {how}, with {breath} breath: {out_:F2} m in {ticks / 30.0:F1} s");
                    slowest.Add($"{ticks / 30.0:F1}");
                }
            }
            TestContext.Out.WriteLine($"{how} with {breath}: {slowest.Min()} to {slowest.Max()} s for 2.5 m");
        }

        [Test]
        public void WhoeverIsHemmedInMayLeapOutWithoutBreath()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            Pack k = s.Puppets(p, FiendKind.Reeve, Demons.Ring(6, 0.95));
            foreach (Fiend f in k.Members) f.Order = new Order { Gait = Gait.Hold, Prey = p.Id };
            double x = p.Body.X, z = p.Body.Z;
            for (int i = 0; i < 20; i++) { p.Body.Stamina = 0; s.Tick(a, 0, Buttons.None, 0, 1); }
            for (int i = 0; i < 40; i++) { p.Body.Stamina = 0; s.Tick(a, 0, Buttons.None, 0, 1); }
            Assert.That(GameMath.Distance(x, z, p.Body.X, p.Body.Z), Is.LessThan(0.5), "six leaders are a wall");
            s.Tick(a, 0, Buttons.None, 0, 1); s.Tick(a, 0, Buttons.None, 0, 1); s.Tick(a, 0, Buttons.None, 0, 1);
            Assert.That(p.Body.Hemmed, Is.EqualTo(Bodies.HemmedTime).Within(1e-9));
            Assert.That(PlayerStep.Accepts(p.Body) & Buttons.Dodge, Is.Not.EqualTo(Buttons.None));
            p.Body.Stamina = 0;
            for (int i = 0; i < 15; i++) s.Tick(a, 0, Buttons.Dodge, 0, 1);
            Assert.That(p.Body.Z - z, Is.GreaterThan(1.7), "out of the ring");
            Assert.That(p.Body.Stamina, Is.LessThan(15)); Assert.That(p.Body.Hemmed, Is.Zero, "once");
        }

        [Test]
        public void ARunThrowsThemAsideAndCostsALittleBreathAndADodgeThrowsThemFurther()
        {
            (double Aside, string Act, double Breath) Through(Buttons how)
            {
                (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
                Pack k = s.Puppets(p, FiendKind.Ribling, (0.15, 2.4));
                Fiend f = k.Members[0];
                f.Order = new Order { Gait = Gait.Hold, Prey = p.Id };
                f.LookBack(0, 1);
                double x = f.X, z = f.Z, breath = 0;
                string act = "";
                for (int i = 0; i < 24; i++)
                {
                    double before = p.Body.Stamina;
                    s.Tick(a, 0, how == Buttons.Dodge ? i == 6 ? how : Buttons.None : how, 0, 1);
                    breath += Math.Max(0, before - p.Body.Stamina - Stamina.Sprint / 30.0);
                    if (f.Animation == "stumble") act = f.Animation;
                }
                return (GameMath.Distance(x, z, f.X, f.Z), act, breath);
            }
            var run = Through(Buttons.Sprint); var leap = Through(Buttons.Dodge);
            TestContext.Out.WriteLine($"a run throws it {run.Aside:F2} m for {run.Breath:F1} breath, a dodge {leap.Aside:F2} m");
            Assert.That(run.Act, Is.EqualTo("stumble")); Assert.That(leap.Act, Is.EqualTo("stumble"));
            Assert.That(run.Aside, Is.InRange(0.55, 1.3)); Assert.That(run.Breath, Is.InRange(0.3, 5));
            Assert.That(leap.Aside, Is.InRange(1.1, 2.2));
        }

        [Test]
        public void AHeavyBlowThrowsThemIntoThoseBehind()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            Pack k = s.Puppets(p, FiendKind.Murmur, (0, 1.5), (0, 2.3), (0.3, 3));
            foreach (Fiend f in k.Members) f.Order = new Order { Gait = Gait.Hold, Prey = p.Id };
            Fiend first = k.Members[0], second = k.Members[1];
            double z1 = first.Z, z2 = second.Z;
            s.Land(first, new Blow { By = p, Harm = 5, Weapon = WeaponId.Sword, Stagger = 1, Flags = BlowFlags.First | BlowFlags.Heavy });
            var acts = new HashSet<string>();
            for (int i = 0; i < 20; i++) { s.Tick(a); acts.Add(second.Animation); }
            Assert.That(first.Animation, Is.EqualTo("thrown"));
            Assert.That(first.Z - z1, Is.GreaterThan(0.7)); Assert.That(second.Z - z2, Is.GreaterThan(0.2)); Assert.That(acts, Does.Contain("stumble"));
        }

        [Test]
        public void NobodyWalksThroughALeaderAndNoLeapGoesThroughAnybody()
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            Pack k = s.Puppets(p, FiendKind.Reeve, (0, 2));
            Fiend reeve = k.Members[0];
            reeve.Order = new Order { Gait = Gait.Hold, Prey = p.Id };
            double nearest = 9;
            foreach (Buttons how in new[] { Buttons.None, Buttons.Sprint, Buttons.Dodge })
                for (int i = 0; i < 25; i++) { s.Tick(a, 0, how == Buttons.Dodge ? i == 2 ? how : 0 : how, 0, 1); nearest = Math.Min(nearest, GameMath.Distance(p.Body.X, p.Body.Z, reeve.X, reeve.Z)); }
            Assert.That(nearest, Is.GreaterThan(0.5 + Moving.Radius - 0.12));
            
            // The beasts too. A pounce goes nine metres, and ends against whoever stands in its way.
            (s, a, p) = Demons.Road();
            Beast hound = s.BeastOf(CreatureKind.Hound);
            a.Dev("summon hound", 0, 6); s.Tick(a);
            p.Health = 1e5; p.Body.Yaw = 0;
            hound.States.Go(Fight.Act); Fight.Begin(hound, Moves.Get("hound_pounce"));
            for (int i = 0; i < 48; i++) { p.Health = 1e5; s.Tick(a); if (hound.Move != null) Assert.That(hound.DistanceTo(p.Body.X, p.Body.Z), Is.GreaterThan(hound.Species.Radius + Moving.Radius - 0.25), $"tick {i}"); }
            Assert.That(a.Events.OfType<HitEvent>().Any(h => h.Target == p.Id), "its blow is judged as before");
        }

        /// <summary>Between a wall and a pack it is the pack that gives way. Nobody is pushed into the river or off the bridge, and nobody is thrown about.</summary>
        [Test]
        public void NobodyIsPushedWhereTheyCouldNotGo()
        {
            WorldMap map = World.Map;
            BridgeSite bridge = map.Terrain.Bridge;
            RoadPoint road = map.Terrain.Road.At(2360);
            var places = new List<(string Name, double X, double Z)> { ("bridge", bridge.X, bridge.Z), ("road", road.X, road.Z) };
            // Beside a wall, a trunk and the bank of the river, wherever the first ones are found.
            var physics = new PlainPhysics(map);
            foreach (double along in new[] { 900.0, 1500, 2360, 3300 })
            {
                RoadPoint q = map.Terrain.Road.At(along);
                for (double r = 3; r < 40; r += 0.5) { double x = q.X + r, z = q.Z; if (!physics.IsBlocked(x, z, 0.4) && physics.IsBlocked(x + 0.9, z, 0.3) && Depth.StepAt(x, z) > 0) { places.Add(($"something solid at {along}", x, z)); break; } }
            }
            for (double r = 6; r < 40; r += 0.5) { double x = bridge.X + 14, z = bridge.Z - r; if (!physics.IsBlocked(x, z, 0.4)) { places.Add(("bank", x, z)); break; } }
            Assert.That(places, Has.Count.GreaterThanOrEqualTo(5));
            foreach ((string name, double px, double pz) in places)
            {
                for (int side = 0; side < 4; side++)
                {
                    (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
                    a.Dev("tp", px, pz); s.Run(0.5);
                    bool stood = !s.Physics.IsBlocked(p.Body.X, p.Body.Z, 0);
                    Pack k = s.Puppets(p, FiendKind.Ribling, Demons.Ring(6, 1.4));
                    double x = p.Body.X, z = p.Body.Z, y = p.Body.Y, longest = 0, together = 0;
                    for (int i = 0; i < 300; i++)
                    {
                        k.AllLean(p, side * Math.PI / 2 + (k.Members.Count > 0 ? 0 : 0)); s.Tick(a);
                        longest = Math.Max(longest, GameMath.Distance(x, z, p.Body.X, p.Body.Z));
                        Assert.That(y - p.Body.Y, Is.LessThan(0.8), $"{name}: over an edge");
                        x = p.Body.X; z = p.Body.Z; y = p.Body.Y;
                        if (stood) Assert.That(s.Physics.IsBlocked(x, z, 0), Is.False, $"{name}: into something, from side {side}");
                        together = s.Fiends.Any(f => GameMath.Distance(f.X, f.Z, x, z) < 0.45) ? together + 1 : 0;
                        Assert.That(together, Is.LessThan(12), $"{name}: two in one place");
                    }
                    Assert.That(longest * 30, Is.LessThan(2.2), $"{name}: thrown about");
                }
            }
        }

        [Test]
        public void AGuardIsARockBehindWhichSomebodyCanStand()
        {
            double Pushed(bool isGuarded)
            {
                (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
                Bot b = Bot.Join(s, "B", null, CallingId.Professor);
                ServerPlayer q = s.Player(b);
                void Place() { q.Body.X = p.Body.X; q.Body.Z = p.Body.Z - 0.9; q.Body.Y = p.Body.Y; }
                Place();
                Pack k = s.Puppets(p, FiendKind.Ribling, (-0.6, 2), (0, 2), (0.6, 2));
                double z = p.Body.Z;
                for (int i = 0; i < 90; i++) { foreach (Fiend f in k.Members) f.Order = new Order { Gait = Gait.Press, Prey = p.Id, Side = (k.Members.IndexOf(f) - 1) * 0.75 }; b.Aim(0); s.Tick(a, 0, isGuarded ? Buttons.Block : Buttons.None); }
                Assert.That((p.Health, q.Health), Is.EqualTo((p.FullHealth, q.FullHealth)));
                return z - p.Body.Z;
            }
            Assert.That(Pushed(true), Is.LessThan(Pushed(false) * 0.62));
        }

        [Test]
        public void TheSameSeedGivesTheSamePress()
        {
            string Play()
            {
                (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
                a.Dev("demons ribling", 6, 5); a.Dev("demons murmur", 5, 6);
                var random = new Random(3);
                for (int i = 0; i < 900; i++) { p.Health = 100; double w = random.NextDouble() * 6; s.Tick(a, w, (Buttons)(i % 40 == 0 ? (int)Buttons.Dodge : 0), Math.Sin(w), Math.Cos(w)); }
                return $"{p.Body.X:R} {p.Body.Z:R} {string.Join(" ", s.Fiends.Select(f => $"{f.X:R},{f.Z:R},{f.Animation}"))}";
            }
            Assert.That(Play(), Is.EqualTo(Play()));
        }

        /// <summary>
        /// Touch never harms, by any foe. A great beast that walks into somebody, stands on them and is pushed against them takes
        /// nothing: only its moves do.
        /// </summary>
        [Test]
        public void NoBeastHarmsByItsTouch()
        {
            foreach (CreatureKind kind in Names.Creatures.All)
            {
                (GameServer s, Bot a, ServerPlayer p) = Demons.Road(along: kind == CreatureKind.Marrow ? 3400 : 1240);
                a.Dev($"summon {kind.Name()}", 0, 2); s.Tick(a);
                Beast b = s.BeastOf(kind);
                b.Freeze();
                for (int i = 0; i < 300; i++) { b.PutAt(p.Body.X + Math.Sin(i * 0.1) * 0.6, p.Body.Z + Math.Cos(i * 0.1) * 0.6); s.Tick(a); }
                Assert.That(p.Health, Is.EqualTo(p.FullHealth), kind.Name());
                Assert.That(a.Events.OfType<HitEvent>(), Is.Empty, kind.Name());
            }
        }
    }
}
