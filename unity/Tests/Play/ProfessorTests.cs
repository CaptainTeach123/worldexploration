using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Interface;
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

        /// <summary>The sparks are drawn on those from whom the server takes, among many more who stand as near, and on nobody from within a ring of salt.</summary>
        [TestCase(false), TestCase(true)]
        public void TheClientKnowsOnWhomHerShadowFeeds(bool inSalt)
        {
            GameServer server = Worlds.Server(); var link = new SlowLink(server, 0); var map = new WorldMap();
            var session = new ClientSession(link, map, new PlainPhysics(map)); session.Join("Ada", null, CallingId.Professor);
            double now = 1; void Run(double seconds, Action? each = null) { for (double end = now + seconds; now < end;) { now += Simulation.Step; link.Tick(); session.Update(now, Simulation.Step); each?.Invoke(); } }
            Run(1); session.Send(new DevMessage("road", 1240)); session.Send(new DevMessage("night")); Run(0.5);
            ServerPlayer p = server.Players[0]; var prey = new ShadowPrey(); int right = 0, wrong = 0, most = 0, near = 0;
            if (inSalt) { p.Pack[ItemId.Salt] = 1; session.Send(new UseMessage(ItemId.Salt)); Run(0.3); }
            session.Send(new DevMessage(inSalt ? "demons ribling" : "swarm", inSalt ? 8 : 24, 7)); Run(2);
            var before = new Dictionary<int, double>(); var fedAt = new Dictionary<int, double>();
            Run(12, () =>
            {
                p.Health = p.FullHealth; p.Body.Aura = AuraKind.Shadow; if (server.Now < 1) return;
                Body she = session.Snapshot!.Self.Body; prey.Look(session.Remotes, map, she.X, she.Z); most = Math.Max(most, prey.Count);
                // Of several who all touch her, now this one is the nearest and now that one. So whoever has lost something within a third of a second is right.
                foreach (Fiend f in server.Fiends) { if (before.TryGetValue(f.Id, out double had) && f.Health < had) fedAt[f.Id] = server.Now; if (f.Health < 15) f.PutAt(f.X, f.Z, f.Yaw, 60); before[f.Id] = f.Health; }
                int[] shown = Enumerable.Range(0, prey.Count).Select(i => prey[i].Id).ToArray(), fed = shown.Where(id => fedAt.TryGetValue(id, out double at) && server.Now - at < 0.34).ToArray();
                right += shown.Count(fed.Contains); wrong += shown.Count(id => !fed.Contains(id)); near = Math.Max(near, server.Fiends.Count(f => GameMath.Distance(f.X, f.Z, p.Body.X, p.Body.Z) < Healing.AuraRadius));
            });
            TestContext.Out.WriteLine($"{right} right, {wrong} wrong, at most {most} shown and {near} near");
            if (inSalt) { Assert.That(most, Is.Zero); Assert.That(server.FiendCount, Is.GreaterThan(0)); return; }
            Assert.That(near, Is.GreaterThan(8)); Assert.That(most, Is.EqualTo(p.Means.ShadowMouths)); Assert.That(right, Is.GreaterThan(500)); Assert.That(wrong, Is.LessThan(right * 0.12));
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
            Assert.That(t.Her.WhyNotCast(id), Does.Contain("no wound")); Assert.That(t.Her.WhyNotCast(987654), Does.Contain("nobody")); Assert.That(t.Her.CanCast(id) || t.Her.CanCast(987654), Is.False);
            t.Her.Send(new CastMessage(id)); Assert.That(t.Her.Body!.Action, Is.EqualTo(ActionId.Move));
            t.Him.Send(new CastMessage(t.Him.Id)); Assert.That(t.Him.Body!.Action, Is.EqualTo(ActionId.Move));
            t.Him.Send(new AuraMessage(AuraKind.Shadow)); Assert.That(t.Him.Body!.Action, Is.EqualTo(ActionId.Move));
            t.Play(1);
            Assert.That(t.Her.Snapshot!.Self.Answered, Is.EqualTo(1));
            // Afterwards the two still count alike.
            t.Player(t.Her).Health = 20; t.Play(0.6);
            Assert.That(t.Her.WhyNotCast(id), Is.Null); Assert.That(t.Her.CanCast(id));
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

        // --- What the screen makes of it ---

        private static Remote Mate(int id, double x, double z, double health, EntityKind kind = EntityKind.Player) =>
            new Remote(id) { Pose = new DrawnPose(x, 0, z, 0), State = new EntityState { Id = id, Kind = kind, Name = "Mate " + id, X = x, Z = z, Health = health } };

        private static int Pointed(GroundPoint? pointer, double aim, int last, params Remote[] all) => Targets.ToMend(all.ToDictionary(r => r.Id), new DrawnPose(0, 0, 0, 0), aim, pointer, last)?.Id ?? 0;

        [Test]
        public void TheSpellGoesToTheWoundedOneWhoIsPointedAt()
        {
            Remote near = Mate(1, 0, 5, 0.5), beside = Mate(2, 1.5, 5, 0.5), whole = Mate(3, 0.2, 5, 1), fallen = Mate(4, 0, 5.2, 0), beast = Mate(5, 0, 5, 0.5, EntityKind.Hound), far = Mate(6, 0, 18, 0.5);
            Assert.That(Pointed(new GroundPoint(0.1, 5), 0, 0, near, beside, whole, beast), Is.EqualTo(1));
            Assert.That(Pointed(new GroundPoint(1.4, 5), 0, 0, near, beside), Is.EqualTo(2));
            Assert.That(Pointed(new GroundPoint(0, 5), 0, 0, whole, beast), Is.EqualTo(3), "plainly meant, so it is refused and not spent on herself");
            Assert.That(Pointed(new GroundPoint(0, 5), 0, 0, whole, fallen), Is.EqualTo(4)); Assert.That(Pointed(new GroundPoint(0.2, 5), 0, 3, whole, beside), Is.EqualTo(2), "whoever has a wound comes first");
            Assert.That(Pointed(new GroundPoint(0, 3), 0, 0, whole), Is.Zero, "only somewhere near them");
            Assert.That(Pointed(new GroundPoint(0, 3), 0, 3, whole), Is.EqualTo(3), "their wound closed while she pointed at them");
            Assert.That(Pointed(null, 0, 3, whole), Is.Zero);
            Assert.That(Pointed(new GroundPoint(0, -4), 0, 0, near, beside), Is.Zero);
            Assert.That(Pointed(new GroundPoint(0, 5.2), 0, 0, near, fallen), Is.EqualTo(1), "no spell lifts the fallen");
            Assert.That(Pointed(new GroundPoint(0, 5.2), 0, 0, fallen), Is.EqualTo(4), "but it says so when nobody else is meant");
            Assert.That(Pointed(new GroundPoint(0, 18), 0, 0, far), Is.EqualTo(6), "too far, and not quietly spent on herself");
            // Between two of them it stays with the one it had.
            Assert.That(Pointed(new GroundPoint(0.8, 5), 0, 1, near, beside), Is.EqualTo(1)); Assert.That(Pointed(new GroundPoint(0.7, 5), 0, 2, near, beside), Is.EqualTo(2));
            // The stick only has a direction.
            Assert.That(Pointed(null, 0, 0, near, beside, far), Is.EqualTo(1)); Assert.That(Pointed(null, 0.3, 0, near, beside), Is.EqualTo(2));
            Assert.That(Pointed(null, Math.PI, 0, near, beside), Is.Zero); Assert.That(Pointed(null, 0, 0, far), Is.Zero);
        }

        [Test]
        public void HerShadowGrowsWithTheActAndSinksBackWhenItIsBroken()
        {
            Table t = Sit(2);
            var shade = new Shade(); double last = 0, most = 0;
            void Watch() { Body b = t.Her.Body!; double now = shade.Step(b.Action.Name(), t.Her.ActTime, b.Aura, 0.013); Assert.That(now, Is.GreaterThanOrEqualTo(last - 1e-9)); most = Math.Max(most, now - last); last = now; }
            t.Play(0.2, Watch); Assert.That(last, Is.Zero);
            t.Her.Send(new AuraMessage(AuraKind.Shadow));
            // The session is brought up to date before anything is drawn, here as in the game.
            t.Play(0.02);
            t.Play(0.75, Watch); Assert.That(last, Is.InRange(0.3, 0.7), "half way");
            t.Play(1.2, Watch); Assert.That(last, Is.EqualTo(1)); Assert.That(most, Is.LessThan(0.05), "without a jump");
            // The same for whoever looks at her, and they see it at once when they come late.
            EntityState seen = t.Him.Remotes[t.Her.Id].State;
            Assert.That(seen.Aura, Is.EqualTo(AuraKind.Shadow)); Assert.That(new Shade().Step(seen.Animation, seen.AnimationTime, seen.Aura, 0.013), Is.EqualTo(1));

            shade = new Shade(); shade.Step("move", 0, AuraKind.Mending, 0.02);
            for (double a = 0; a < 0.8; a += 0.02) shade.Step("turn_shadow", a, AuraKind.Mending, 0.02);
            Assert.That(shade.Level, Is.GreaterThan(0.4));
            for (double a = 0; a < 0.4; a += 0.02) shade.Step("stagger", a, AuraKind.Mending, 0.02);
            Assert.That(shade.Level, Is.Zero);
        }

        [Test]
        public void TheScreenTellsWhatSheCanDo()
        {
            Table t = Sit(1);
            var craft = new Craft[3];
            SelfState Look(string? whom = null, bool canMend = true) { SelfState s = t.Her.Snapshot!.Self; Words.Crafts(s, whom, canMend, craft); return s; }
            Look(); Assert.That(craft.Select(c => c.Action), Is.EqualTo(new[] { PlayAction.Mend, PlayAction.Shade, PlayAction.Herb }));
            Assert.That(craft[0].Text, Is.EqualTo("Mend yourself")); Assert.That(craft[0].IsReady, Is.False, "she is whole"); Assert.That(craft[1].IsReady && craft[2].IsReady);
            Look("Bran"); Assert.That((craft[0].Text, craft[0].IsReady), Is.EqualTo(("Mend Bran", true)));
            Look("Bran", false); Assert.That((craft[0].Text, craft[0].IsReady), Is.EqualTo(("Mend Bran", false)), "he is whole, or has fallen");
            int key = Words.CraftKey(Look(), 0, false); Assert.That(Words.CraftKey(Look(), t.Him.Id, true), Is.Not.EqualTo(key)); Assert.That(Words.CraftKey(Look(), t.Him.Id, true), Is.Not.EqualTo(Words.CraftKey(Look(), t.Him.Id, false)));
            t.Player(t.Him).Health = 20; t.Play(0.3); t.Her.Send(new CastMessage(t.Him.Id)); t.Play(1.2);
            Look("Bran"); Assert.That(craft[0].Text, Does.StartWith("Mend, in ")); Assert.That(craft[0].IsReady, Is.False);
            Assert.That(Words.CraftKey(Look(), 0, false), Is.Not.EqualTo(key)); Assert.That(Words.Strength(Look()), Does.StartWith("There are 3 more spells"));
            t.Player(t.Her).Mana = 10; t.Player(t.Her).Pack[ItemId.Yarrow] = 0; t.Play(3);
            Look("Bran"); Assert.That(craft[0].Text, Is.EqualTo("Spent, until Gravehaven")); Assert.That(craft[2].IsReady, Is.False); Assert.That(Words.WhyNoHerb(Look()), Does.Contain("no yarrow"));
            Assert.That(Words.WhyNoHerb(t.Him.Snapshot!.Self), Does.Contain("work for a professor"));
            t.Her.Send(new AuraMessage(AuraKind.Shadow)); t.Play(1.9);
            Look("Bran"); Assert.That(craft[0].Text, Does.Contain("heals nobody")); Assert.That(craft[1].Text, Does.StartWith("Be yourself, in "));
            foreach (string line in Words.CraftLines) Assert.That(Words.WithKeys(line, a => "K"), Does.Not.Contain("{"));
            Assert.That(Words.Use(ItemId.Yarrow, CallingId.Professor), Is.EqualTo("Share")); Assert.That(Words.Use(ItemId.Yarrow, CallingId.Cook), Is.EqualTo("Eat")); Assert.That(Words.Use(ItemId.Salt, CallingId.Professor), Is.EqualTo("Use"));
        }

        [Test]
        public void OnlySheIsShownTheHerbs()
        {
            Table t = Sit(1);
            GatherSpot spot = t.Server.Map.Herbs[0];
            void Go(double x, double z) { foreach (ClientSession s in new[] { t.Her, t.Him }) s.Send(new DevMessage("tp", x, z)); t.Play(1); }
            Remote? Yarrow(ClientSession s) => s.Remotes.Values.FirstOrDefault(r => r.State.Kind == EntityKind.Gather && r.State.Name == "yarrow" && GameMath.Distance(r.State.X, r.State.Z, spot.X, spot.Z) < 7);
            Go(spot.X, spot.Z);
            // It grows a few steps away when something else stands on the spot itself.
            Remote? place = Yarrow(t.Her); Assert.That(place, Is.Not.Null); Assert.That(Yarrow(t.Him), Is.Null);
            Go(place!.State.X + 0.5, place.State.Z);
            Remote? herb = Targets.ToUse(t.Her.Remotes, t.Her.View, t.Her.View.Yaw);
            Assert.That(herb, Is.Not.Null); Assert.That(Words.Prompt(herb!.State), Is.EqualTo("Gather yarrow"));
            t.Player(t.Her).Pack[ItemId.Yarrow] = 0; t.Her.Send(new InteractMessage(herb.Id)); t.Play(0.6);
            Assert.That(t.Her.Snapshot!.Self.Pack[ItemId.Yarrow], Is.EqualTo(spot.Count)); Assert.That(Yarrow(t.Her), Is.Null);
            Assert.That(Words.IsFull("yarrow", t.Her.Snapshot.Self.Pack), Is.False); Assert.That(Words.IsFull("yarrow", new Inventory { { ItemId.Yarrow, 6 } }));
        }
    }
}
