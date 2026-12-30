using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Rules;
using LongNight.Session;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    /// <summary>
    /// How long it takes from a finger to the picture, alone, at 60 frames a second. A frame reads the keys, steps, draws
    /// and is shown when the next one begins, so a frame is added to everything that is measured here.
    /// </summary>
    public class FeelTests
    {
        private const double Frame = 1 / 60.0;

        private sealed class Rig
        {
            public readonly GameServer Server = Worlds.Server();
            public readonly ClientSession Session;
            public readonly IntentMaker Maker = new IntentMaker();
            private readonly SlowLink _link;
            private double _owed;
            public double Now = 1;
            public RawInput Raw;
            /// <summary>As it was before: steps only when they are due.</summary>
            public bool Waits;

            public Rig()
            {
                _link = new SlowLink(Server, 0);
                var map = new WorldMap();
                Session = new ClientSession(_link, map, new PlainPhysics(map));
                Session.Controls = () => Maker.Step(Accepted);
                Session.IsUrgent = () => !Waits && Maker.IsUrgent(Accepted);
                Session.Join("Mara", null, CallingId.Soldier);
                Run(1.5);
                Session.Send(new DevMessage("road", 900));
                Run(1);
            }

            private Buttons Accepted => Session.Body is Body b ? PlayerStep.Accepts(b) : Buttons.None;

            public void Step()
            {
                Now += Frame; _owed += Frame;
                while (_owed >= Simulation.Step) { _owed -= Simulation.Step; _link.Tick(); }
                Maker.Frame(Raw, 0, Session.View, null, Frame);
                Raw.Pressed = 0;
                Session.Update(Now, Frame);
            }

            public void Run(double seconds) { for (double end = Now + seconds; Now < end;) Step(); }

            /// <summary>Presses at some moment between two frames. Returns the seconds until the picture shows it.</summary>
            public double Press(Buttons button, double phase, Func<bool> isSeen)
            {
                double pressed = Now + phase * Frame;
                Raw.Pressed = Raw.Held = button;
                for (int i = 0; i < 60; i++) { Step(); if (isSeen()) { Raw.Held = 0; return Now + Frame - pressed; } }
                return double.PositiveInfinity;
            }
        }

        private static readonly Buttons[] Presses = { Buttons.Light, Buttons.Heavy, Buttons.Dodge, Buttons.Block };

        private static (double Mean, double Worst) Measure(bool waits, Buttons button)
        {
            var rig = new Rig { Waits = waits };
            var random = new Random(3);
            var all = new List<double>();
            for (int i = 0; i < 40; i++)
            {
                rig.Run(1.5 + random.NextDouble() * 0.2);
                // Before, the picture showed the time of the last step, and at a time of zero nothing has moved yet.
                all.Add(rig.Press(button, random.NextDouble(), () => rig.Session.Body!.Action != ActionId.Move && (waits ? rig.Session.Body.ActionTime : rig.Session.ActTime) > 0));
            }
            return (all.Average() * 1000, all.Max() * 1000);
        }

        [Test]
        public void APressIsSeenWithinSixtyMilliseconds()
        {
            foreach (Buttons b in Presses)
            {
                (double mean, double worst) = Measure(false, b);
                (double meanBefore, double worstBefore) = Measure(true, b);
                TestContext.WriteLine($"{b,-6} {mean:F0} ms, at worst {worst:F0}. With steps only when they are due {meanBefore:F0}, at worst {worstBefore:F0}");
                Assert.That(worst, Is.LessThan(60), b.ToString());
            }
        }

        [Test]
        public void WalkingBeginsAtOnceAndNoStepIsWonByIt()
        {
            var rig = new Rig();
            var random = new Random(5);
            var all = new List<double>();
            for (int i = 0; i < 30; i++)
            {
                rig.Run(0.7);
                double x = rig.Session.View.X, z = rig.Session.View.Z, from = rig.Now + random.NextDouble() * Frame;
                rig.Raw.MoveY = i % 2 == 0 ? 1 : -1;
                do rig.Step(); while (GameMath.Distance(x, z, rig.Session.View.X, rig.Session.View.Z) < 0.004);
                all.Add((rig.Now + Frame - from) * 1000);
                rig.Run(0.4); rig.Raw.MoveY = 0;
            }
            TestContext.WriteLine($"a step is seen after {all.Average():F0} ms, at worst {all.Max():F0}");
            Assert.That(all.Max(), Is.LessThan(75));
            // Whoever hammers on the keys gets no more steps than anybody else.
            long before = rig.Session.Snapshot!.Self.Acknowledged; double begun = rig.Now;
            for (int i = 0; i < 300; i++) { rig.Raw.Pressed = i % 2 == 0 ? Buttons.Jump : Buttons.Light; rig.Raw.Held = rig.Raw.Pressed; rig.Step(); }
            Assert.That(rig.Session.Snapshot.Self.Acknowledged - before, Is.InRange((rig.Now - begun) * 30 - 4, (rig.Now - begun) * 30 + 3));
            Assert.That(rig.Session.Prediction!.Corrections, Is.LessThanOrEqualTo(3));
        }

        [Test]
        public void TheActRunsEvenlyAndIsRightWhenTheBlowLands()
        {
            var rig = new Rig();
            var random = new Random(7);
            foreach (Buttons b in new[] { Buttons.Light, Buttons.Heavy })
                for (int i = 0; i < 20; i++)
                {
                    rig.Run(1.5 + random.NextDouble() * 0.2);
                    Attack a = b == Buttons.Light ? Weapons.Get(rig.Session.Body!.Weapon).Light : Weapons.Get(rig.Session.Body!.Weapon).Heavy;
                    rig.Press(b, 0.5, () => true);
                    double last = rig.Session.ActTime;
                    while (rig.Session.ActTime < a.Windup)
                    {
                        rig.Step();
                        Assert.That(rig.Session.ActTime - last, Is.InRange(Frame * 0.6, Frame * 1.6), "a jerk");
                        last = rig.Session.ActTime;
                    }
                    Assert.That(rig.Session.Body.ActionTime, Is.EqualTo(rig.Session.ActTime).Within(0.045));
                }
        }

        [Test]
        public void NothingJerksWhenAStepComesEarly()
        {
            var rig = new Rig();
            var random = new Random(11);
            double x = rig.Session.View.X, z = rig.Session.View.Z, vx = 0, vz = 0, worst = 0;
            for (int i = 0; i < 1200; i++)
            {
                if (i % 23 == 0) { double a = random.NextDouble() * 6.28; rig.Raw.MoveX = Math.Sin(a); rig.Raw.MoveY = Math.Cos(a); }
                if (i % 41 == 0) rig.Raw.Pressed = Buttons.Light;
                rig.Step();
                double nx = (rig.Session.View.X - x) / Frame, nz = (rig.Session.View.Z - z) / Frame;
                if (i > 2) worst = Math.Max(worst, GameMath.Distance(nx, nz, vx, vz));
                x = rig.Session.View.X; z = rig.Session.View.Z; vx = nx; vz = nz;
            }
            TestContext.WriteLine($"greatest change of speed from one frame to the next {worst:F1} m/s");
            Assert.That(worst, Is.LessThan(4));
        }

        /// <summary>A press is kept until exactly the step that takes it.</summary>
        [Test]
        public void WhatIsAcceptedIsWhatTheNextStepDoes()
        {
            var physics = new PlainPhysics(new WorldMap());
            var random = new Random(2);
            RoadPoint at = new WorldMap().Terrain.Road.At(900);
            int taken = 0;
            foreach (WeaponId w in Names.Weapons.All)
            {
                var b = new Body(at.X, physics.GroundHeight(at.X, at.Z), at.Z, 0) { Weapon = w };
                for (int i = 0; i < 4000; i++)
                {
                    b.Stamina = 100;
                    Buttons one = new[] { Buttons.Light, Buttons.Heavy, Buttons.Dodge }[random.Next(3)], accepted = PlayerStep.Accepts(b);
                    Body trial = b.Copy(), idle = b.Copy();
                    trial.Held = 0;
                    PlayerStep.Run(trial, new InputCommand(1, 0, 0, 0, one), physics); PlayerStep.Run(idle, new InputCommand(1, 0, 0, 0, 0), physics);
                    bool began = trial.Action != ActionId.Move && trial.ActionTime == 0;
                    Assert.That(began, Is.EqualTo((accepted & one) != 0), $"{w} {b.Action} {b.ActionTime:F3} {one}");
                    if (began) taken++;
                    b = random.Next(12) == 0 ? trial : idle;
                }
            }
            Assert.That(taken, Is.GreaterThan(1000));
        }
    
        [Test]
        public void ABlowHoldsTheBodyButNeverTheHand()
        {
            var clock = new ActClock();
            double shown = 0;
            for (int i = 0; i < 12; i++) shown = clock.Show("light1", i * Frame, Frame, out _);
            clock.Hold(0.1);
            Assert.That(clock.Show("light1", 12 * Frame, Frame, out double passed), Is.EqualTo(shown).Within(1e-9));
            Assert.That(passed, Is.Zero);
            // A dodge out of a blow that has just landed begins in the same frame.
            Assert.That(clock.Show("dodge", Frame, Frame, out passed), Is.EqualTo(Frame));
            Assert.That(clock.IsHeld, Is.False);
            // A beast that reels from the blow does not choose to, and stays held.
            clock = new ActClock(); clock.Hold(0.1);
            Assert.That(clock.Show("reel", Frame, Frame, out passed), Is.Zero);
        }

        [Test]
        public void WithDangerNearTheBodyKeepsItsFaceToWhereThePlayerAims()
        {
            var facing = new Facing();
            var b = new Body { VelocityZ = -3.4 };
            double yaw = 0;
            for (int i = 0; i < 30; i++) yaw = facing.Step(b, Math.PI, 0.4, true, Frame);
            Assert.That(yaw, Is.EqualTo(0.4).Within(0.02), "walks backwards");
            b.Held = Buttons.Sprint; b.VelocityZ = -5.7;
            for (int i = 0; i < 30; i++) yaw = facing.Step(b, Math.PI, 0.4, true, Frame);
            Assert.That(Math.Abs(GameMath.WrapAngle(yaw - Math.PI)), Is.LessThan(0.02), "and turns to run");
            for (int i = 0; i < 30; i++) yaw = facing.Step(b, 1, 0.4, false, Frame);
            Assert.That(yaw, Is.EqualTo(1).Within(0.02), "without danger it looks where it goes");
        }
    }
}
