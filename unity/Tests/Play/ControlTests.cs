using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Rules;
using LongNight.Session;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    public class ControlTests
    {
        private const Buttons All = Buttons.Light | Buttons.Heavy | Buttons.Dodge;

        [Test]
        public void EveryActionHasItsRowAndNoTwoShareAKey()
        {
            Assert.That(Bindings.All.Select(b => b.Action), Is.EqualTo((PlayAction[])Enum.GetValues(typeof(PlayAction))));
            List<string> keys = Bindings.All.SelectMany(b => new[] { b.Keyboard, b.Second }).Where(k => k != null).Select(k => k!).ToList();
            Assert.That(keys, Is.Unique);
            Assert.That(Bindings.All.Where(b => b.Gamepad != null).Select(b => (b.Gamepad, b.WithShoulder)), Is.Unique);
        }

        [Test]
        public void EverythingButWalkingAndTheTenKeysIsOnTheGamepad()
        {
            foreach (Binding b in Bindings.All)
                if (b.Action > PlayAction.Right && b.Action != PlayAction.Walk && b.Action < PlayAction.Slot1) Assert.That(b.Gamepad, Is.Not.Null, b.Label);
        }

        [Test]
        public void AdviceNamesTheKeysOfThePlayer()
        {
            foreach (CreatureKind k in Rules.Names.Creatures.All)
                foreach (string text in new[] { Counsel.Of(k).Shelter, Counsel.Of(k).Weakness, Counsel.Of(k).Escape, Counsel.Marks })
                    Assert.That(Interface.Words.WithKeys(text, a => a.ToString().ToUpperInvariant()), Does.Not.Contain("{"), text);
            Assert.That(Interface.Words.WithKeys("Press {Dodge} now.", a => "Space"), Is.EqualTo("Press Space now."));
        }

        [Test]
        public void UpOnTheScreenIsAwayFromTheCamera()
        {
            // At yaw 0 the rules look along +Z, and their +X lies to the left of that, because the space is right-handed.
            GroundPoint up = IntentMaker.OnGround(0, 1, 0), right = IntentMaker.OnGround(1, 0, 0), diagonal = IntentMaker.OnGround(1, 1, 0.7);
            Assert.That((up.X, up.Z), Is.EqualTo((0.0, 1.0)));
            Assert.That((right.X, right.Z), Is.EqualTo((-1.0, 0.0)));
            Assert.That(Math.Sqrt(diagonal.X * diagonal.X + diagonal.Z * diagonal.Z), Is.EqualTo(1).Within(1e-9));
        }

        [Test]
        public void AShortTapIsNeverLost()
        {
            var maker = new IntentMaker();
            maker.Frame(new RawInput { Pressed = Buttons.Dodge }, 0, default, null, 0.004);
            maker.Frame(new RawInput(), 0, default, null, 0.004);
            Assert.That(maker.Step(All).Buttons, Is.EqualTo(Buttons.Dodge));
            Assert.That(maker.Step(All).Buttons, Is.EqualTo(Buttons.None));
        }

        [Test]
        public void TwoQuickTapsAreTwoPresses()
        {
            var maker = new IntentMaker();
            maker.Frame(new RawInput { Pressed = Buttons.Light, Held = Buttons.Light }, 0, default, null, 0.01);
            var seen = new List<Buttons> { maker.Step(All).Buttons };
            maker.Frame(new RawInput { Pressed = Buttons.Light, Held = Buttons.Light }, 0, default, null, 0.01);
            for (int i = 0; i < 3; i++) seen.Add(maker.Step(All).Buttons);
            Assert.That(seen, Is.EqualTo(new[] { Buttons.Light, Buttons.None, Buttons.Light, Buttons.Light }));
        }

        [Test]
        public void APressDuringAnActWaitsALittle()
        {
            var maker = new IntentMaker();
            maker.Frame(new RawInput { Pressed = Buttons.Light }, 0, default, null, 0.01);
            maker.Frame(new RawInput(), 0, default, null, 0.01);
            Assert.That(maker.Step(Buttons.None).Buttons, Is.EqualTo(Buttons.None));
            Assert.That(maker.Step(Buttons.None).Buttons, Is.EqualTo(Buttons.None));
            Assert.That(maker.Step(All).Buttons, Is.EqualTo(Buttons.Light));

            maker.Frame(new RawInput { Pressed = Buttons.Light }, 0, default, null, 0.01);
            maker.Frame(new RawInput(), 0, default, null, 0.01);
            for (int i = 0; i < 12; i++) maker.Step(Buttons.None);
            Assert.That(maker.Step(All).Buttons, Is.EqualTo(Buttons.None), "An old press must not become a surprise.");
        }

        [Test]
        public void TheMouseAimsWhereItPoints()
        {
            var maker = new IntentMaker();
            maker.Frame(new RawInput { Pointer = new GroundPoint(5, 5) }, 0, new DrawnPose(4, 0, 5, 0), null, 0.01);
            Assert.That(maker.Yaw, Is.EqualTo(Math.PI / 2).Within(1e-6));
        }

        [Test]
        public void TheStickIsDrawnToABeastItNearlyPointsAt()
        {
            var maker = new IntentMaker();
            double view = 0, off = 0.2;
            var raw = new RawInput { Gamepad = true, AimX = 0, AimY = 1 };
            var beast = new AimTarget { X = Math.Sin(off) * 6, Z = Math.Cos(off) * 6, Distance = 6 };
            for (int i = 0; i < 100; i++) maker.Frame(raw, view, default, beast, 0.02);
            Assert.That(maker.Yaw, Is.EqualTo(off * 0.7).Within(0.01));
        }
    }
}
