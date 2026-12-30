using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>What a fight gives back: health that is owed, ripostes, and strokes that can be cut short.</summary>
    public sealed class ExchangeTests
    {
        [Test]
        public void OwedHealthIsWonBackByStrikingAndDrainsWhenNothingIsDone()
        {
            var o = new OwedHealth();
            o.Owe(20, false, 0);
            double owed = 20 * Exchange.OwedShare, won = o.WinBack(10);
            Assert.That(won, Is.EqualTo(10 * Exchange.Won).Within(1e-9));
            Assert.That(o.WinBack(1000), Is.EqualTo(owed - won).Within(1e-9));
            Assert.That(o.Amount, Is.Zero);
            o.Owe(20, false, 10); o.Step(50, 10 + Exchange.Hold - 0.1, 0.5);
            Assert.That(o.Amount, Is.EqualTo(owed).Within(1e-9));
            o.Step(50, 10 + Exchange.Hold + 0.1, 0.5);
            Assert.That(o.Amount, Is.EqualTo(owed - Exchange.Drain / 2).Within(1e-9));
            o.Step(50, 20, 5);
            Assert.That(o.Amount, Is.Zero);
        }

        [Test]
        public void WhatAGuardLetsThroughIsOwedInFullAndNothingGoesBeyondFullHealth()
        {
            var o = new OwedHealth();
            o.Owe(10, true, 0);
            Assert.That(o.Amount, Is.EqualTo(10));
            o.Step(96, 0, 0.03);
            Assert.That(o.Amount, Is.EqualTo(4));
        }

        [Test]
        public void StrikingBackHealsInARealFight()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Hound, 1.6);
            b.Freeze(); s.Run(0.1);
            ServerPlayer p = s.Player(a);
            Hunt.FaceUp(p, b); s.Hit(b, p, Moves.Get("hound_snap"));
            double low = p.Health; s.Run(0.1);
            Assert.That(a.Self.Owed, Is.GreaterThan(5));
            s.Wound(b, p, 16, WeaponId.Sword, false, 0);
            Assert.That(p.Health, Is.EqualTo(low + 16 * Exchange.Won).Within(0.01));
        }

        [Test]
        public void AWoundClosesSlowlyInAFightAndTheNextBlowUndoesTheRest()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Saint, 6);
            b.States.Go(Fight.Close); b.Freeze();
            ServerPlayer p = s.Player(a);
            p.Health = 20; a.Send(new UseMessage(ItemId.Bandage)); s.Run(1);
            Assert.That(p.Health, Is.EqualTo(20 + Survival.MendRate).Within(0.5));
            Assert.That(a.Self.Mending, Is.GreaterThan(30));
            s.Run(4.5);
            Assert.That(p.Health, Is.EqualTo(65).Within(0.5));
            p.Health = 60; s.Run(1.3); a.Send(new UseMessage(ItemId.Bandage)); s.Run(0.1); s.Hit(b, p, Moves.Get("marrow_cast"));
            double low = p.Health; s.Run(1);
            Assert.That(p.Health, Is.EqualTo(low));
            a.Dev("hush"); s.Run(0.5); a.Dev("give bandage", 1); p.Health = 20; p.Body.Begin(ActionId.Move); a.Send(new UseMessage(ItemId.Bandage));
            Assert.That(p.Health, Is.EqualTo(65), "in peace it closes at once");
        }

        [Test]
        public void AParryOpensTheBeastToOneTellingBlowOfWhoeverParried()
        {
            GameServer s = World.Server(Hunt.EndlessNight);
            Bot a = Bot.Join(s, "A"), o = Bot.Join(s, "O");
            a.Dev("road", 1240); o.Dev("road", 1241); s.Run(1); a.Dev("summon hound", 0, 2);
            Beast b = s.BeastOf(CreatureKind.Hound);
            ServerPlayer p = s.Player(a), q = s.Player(o);
            Hunt.FaceUp(p, b, ActionId.Block, 0.05);
            Assert.That(s.Hit(b, p, Moves.Get("hound_snap")), Is.False);
            Assert.That((p.Health, b.States.Current), Is.EqualTo((100, Fight.Thrown)));
            double Dealt(ServerPlayer by) { double before = b.Health; s.Wound(b, by, 10, WeaponId.Sword, false, 0); return before - b.Health; }
            double other = Dealt(q), telling = Dealt(p), after = Dealt(p);
            Assert.That(other, Is.EqualTo(after).Within(1e-9));
            Assert.That(telling / after, Is.GreaterThan(5), "iron tells as well, this once");
            s.Run(0.1);
            Assert.That(a.Events.OfType<HitEvent>().Count(e => e.Result == HitResult.Riposte), Is.EqualTo(1));
        }

        private static readonly double Dt = Simulation.Step;

        private static List<ActionId> Play(Body b, int ticks, System.Func<int, Buttons> buttons)
        {
            var physics = new PlainPhysics(World.Map);
            var seen = new List<ActionId>();
            for (int i = 0; i < ticks; i++) { PlayerStep.Run(b, new InputCommand(i + 1, 1, 0, 0, buttons(i)), physics); if (seen.Count == 0 || seen[^1] != b.Action) seen.Add(b.Action); }
            return seen;
        }

        private static Body Somebody(WeaponId weapon = WeaponId.Sword) => new Body(0, World.Map.Height(0, -40), -40, 0) { Weapon = weapon };

        [Test]
        public void ALandedStrokeCanBeBrokenOffWithADodgeAndAWindupCannot()
        {
            Attack light = Weapons.Get(WeaponId.Sword).Light;
            int early = (int)(light.Windup * 0.6 / Dt), late = (int)System.Math.Round((light.Windup + light.Active + light.Recover * 0.3) / Dt) + 1;
            Assert.That(Play(Somebody(), early + 3, i => i == 1 ? Buttons.Light : i == early ? Buttons.Dodge : Buttons.None), Has.No.Member(ActionId.Dodge));
            Body b = Somebody();
            Assert.That(Play(b, late + 4, i => i == 1 ? Buttons.Light : i == late ? Buttons.Dodge : Buttons.None), Has.Member(ActionId.Dodge));
            Assert.That(b.DodgeX, Is.EqualTo(1).Within(1e-9));
        }

        [Test]
        public void LightStrokesRunOnWhileThereIsBreathAndACrossbowHasToBeSpanned()
        {
            Body b = Somebody();
            Buttons Tap(int i) => i % 2 != 0 ? Buttons.Light : Buttons.None;
            Assert.That(Play(b, 45, Tap).Where(a => a == ActionId.Light1 || a == ActionId.Light2).Take(3), Is.EqualTo(new[] { ActionId.Light1, ActionId.Light2, ActionId.Light1 }));
            Assert.That(b.Stamina, Is.LessThan(75));
            Assert.That(Play(Somebody(WeaponId.Crossbow), 40, Tap), Has.No.Member(ActionId.Light2));
        }
    }
}
