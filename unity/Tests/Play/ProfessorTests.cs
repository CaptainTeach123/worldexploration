using System;
using System.Linq;
using LongNight.Rules;
using LongNight.Session;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    /// <summary>What a Professor does by a message answers at once on her own screen, and the server agrees with it.</summary>
    public class ProfessorTests
    {
        private sealed class Table
        {
            public GameServer Server = null!;
            public ClientSession Her = null!, Him = null!;
            public SlowLink Hers = null!, His = null!;
            public double Now = 1;
            private readonly Random _random = new Random(5);
            private double _owed;

            public void Play(double seconds, Action? each = null)
            {
                for (double end = Now + seconds; Now < end;)
                {
                    double dt = 0.006 + _random.NextDouble() * 0.014;
                    Now += dt; _owed += dt;
                    // Both lines tick with the one server.
                    while (_owed >= Simulation.Step) { _owed -= Simulation.Step; His.Deliver(); Hers.Tick(); }
                    each?.Invoke();
                    Her.Update(Now, dt); Him.Update(Now, dt);
                }
            }

            public ServerPlayer Player(ClientSession s) => Server.Players.First(p => p.Id == s.Id);
        }

        private static Table Sit(int delay)
        {
            var t = new Table { Server = new GameServer(new WorldMap(), new GameServerOptions { Seed = 7, AllowDevCommands = true, Hunts = false }) };
            ClientSession Join(string name, CallingId c, int late, out SlowLink link)
            {
                link = new SlowLink(t.Server, late);
                var map = new WorldMap();
                var session = new ClientSession(link, map, new PlainPhysics(map));
                session.Join(name, null, c);
                return session;
            }
            t.Her = Join("Ada", CallingId.Professor, delay, out t.Hers); t.Him = Join("Bran", CallingId.Merchant, 1, out t.His);
            t.Play(1.5);
            RoadPoint p = t.Server.Map.Terrain.Road.At(900);
            t.Her.Send(new DevMessage("tp", p.X, p.Z)); t.Him.Send(new DevMessage("tp", p.X + 3, p.Z));
            t.Play(1.5);
            return t;
        }

        [TestCase(0), TestCase(3), TestCase(6)]
        public void SpellAndChangeBeginAtOnceAndAreNeverTakenBack(int delay)
        {
            Table t = Sit(delay);
            t.Player(t.Him).Health = 20; t.Play(0.6);
            int corrections = t.Her.Prediction!.Corrections;
            ActionId last = t.Her.Body!.Action; int begun = 0, ended = 0; double worst = 0;
            void Watch()
            {
                ActionId now = t.Her.Body!.Action;
                if (now != last) { if (now == ActionId.Move) ended++; else begun++; }
                last = now;
                worst = Math.Max(worst, t.Her.Prediction!.Error);
            }
            // She is running when she casts, so where she comes to a stand depends on the very step in which it begins.
            t.Her.Controls = () => new Intent { MoveX = 0, MoveZ = 1, Buttons = Buttons.Sprint };
            t.Play(0.5, Watch);
            t.Her.Send(new CastMessage(t.Him.Id));
            Assert.That(t.Her.Body!.Action, Is.EqualTo(ActionId.Cast), "in the same frame");
            t.Play(1.6, Watch);
            Assert.That((begun, ended), Is.EqualTo((1, 1)));
            Assert.That(t.Her.Snapshot!.Self.Mana, Is.EqualTo(75)); Assert.That(t.Player(t.Him).Health, Is.GreaterThan(35));
            t.Her.Send(new AuraMessage(AuraKind.Shadow));
            Assert.That(t.Her.Body!.Action, Is.EqualTo(ActionId.TurnShadow));
            double turned = 0;
            // The act, there and back over the slow line, and a little.
            t.Play(2.3, () => { Watch(); if (turned == 0 && t.Her.Body!.Aura == AuraKind.Shadow) turned = t.Now; });
            Assert.That(turned, Is.GreaterThan(0)); Assert.That((begun, ended), Is.EqualTo((2, 2)));
            Assert.That(t.Her.Snapshot!.Self.Aura, Is.EqualTo(AuraKind.Shadow));
            Assert.That(t.Her.Prediction!.Corrections, Is.EqualTo(corrections), "the server never had to correct her"); Assert.That(worst, Is.LessThan(0.001));
        }

        [Test]
        public void WhatIsSureToBeRefusedIsNotShown()
        {
            Table t = Sit(4);
            int id = t.Her.Id;
            Assert.That(t.Her.WhyNotCast(id), Does.Contain("no wound")); Assert.That(t.Her.WhyNotCast(987654), Does.Contain("nobody"));
            t.Her.Send(new CastMessage(id)); Assert.That(t.Her.Body!.Action, Is.EqualTo(ActionId.Move));
            t.Him.Send(new CastMessage(t.Him.Id)); Assert.That(t.Him.Body!.Action, Is.EqualTo(ActionId.Move));
            t.Him.Send(new AuraMessage(AuraKind.Shadow)); Assert.That(t.Him.Body!.Action, Is.EqualTo(ActionId.Move));
            t.Play(1);
            Assert.That(t.Her.Snapshot!.Self.Answered, Is.EqualTo(1));
            // Afterwards the two still count alike.
            t.Player(t.Her).Health = 20; t.Play(0.6);
            Assert.That(t.Her.WhyNotCast(id), Is.Null);
            t.Her.Send(new CastMessage(id)); bool held = true;
            t.Play(0.8, () => held &= t.Her.Body!.Action == ActionId.Cast);
            Assert.That(held);
            Assert.That(t.Her.WhyNotTurn(AuraKind.Shadow), Is.Null);
        }

        [Test]
        public void ARefusalByTheServerIsShownAsSoonAsItIsKnown()
        {
            Table t = Sit(6);
            t.Player(t.Her).Health = 20; t.Play(0.6);
            // The client cannot know yet that her strength is gone.
            t.Player(t.Her).Mana = 0;
            t.Her.Send(new CastMessage(t.Her.Id));
            Assert.That(t.Her.Body!.Action, Is.EqualTo(ActionId.Cast));
            t.Play(0.6);
            Assert.That(t.Her.Body!.Action, Is.EqualTo(ActionId.Move));
            Assert.That(t.Player(t.Her).Health, Is.LessThan(22));
        }
    }
}
