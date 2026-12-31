using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Interface;
using LongNight.Rules;
using LongNight.Session;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    public class SceneTests
    {
        private static readonly WorldMap Map = new WorldMap();

        [Test]
        public void EveryPlaceIsKnown()
        {
            var s = new Surroundings(Map);
            Assert.That(s.Place(0, -100), Is.EqualTo("city"));
            Assert.That(s.Place(Map.Terrain.Bridge.X, Map.Terrain.Bridge.Z), Is.EqualTo("bridge"));
            Assert.That(s.Place(Map.Terrain.Abbey.X + 30, Map.Terrain.Abbey.Z + 30), Is.EqualTo("abbey").Or.EqualTo("church"));
            Placement plaza = Map.Settlements.First(p => p.Kind == "plaza");
            Assert.That(s.Place(plaza.X, plaza.Z), Is.EqualTo("square"));
            var along = new HashSet<string>();
            for (double d = 0; d < Map.Terrain.Road.Length; d += 20) { RoadPoint p = Map.Terrain.Road.At(d); along.Add(s.Place(p.X, p.Z)); Assert.That(s.Name(p.X, p.Z), Is.Not.Empty); }
            Assert.That(along, Is.SupersetOf(new[] { "city", "forest", "bridge", "moor" }));
        }

        [Test]
        public void ARoofShelters()
        {
            var s = new Surroundings(Map);
            Placement c = Map.Settlements.First(p => p.Kind == "church" && p.Sizes.Get("ruin", 0) <= 0);
            GroundPoint inside = GroundPoint.FromLocal(c.X, c.Z, c.Yaw, 0, -20), outside = GroundPoint.FromLocal(c.X, c.Z, c.Yaw, 0, 6);
            Assert.That(s.Shelter(inside.X, inside.Z), Is.EqualTo(1));
            Assert.That(s.Shelter(outside.X, outside.Z), Is.Zero);
            Assert.That(s.Place(inside.X, inside.Z), Is.EqualTo("church"));
        }

        [Test]
        public void ABlowHoldsStillAndCatchesUp()
        {
            var clock = new ActClock();
            double t = 0, shown = 0;
            for (int i = 0; i < 20; i++) { t += 0.016; shown = clock.Show("light1", t, 0.016, out _); }
            Assert.That(shown, Is.EqualTo(t));
            clock.Hold(0.08);
            double held = shown;
            for (int i = 0; i < 5; i++) { t += 0.016; shown = clock.Show("light1", t, 0.016, out _); }
            Assert.That(shown, Is.EqualTo(held).Within(1e-9));
            double last = shown;
            for (int i = 0; i < 12; i++) { t += 0.016; shown = clock.Show("light1", t, 0.016, out _); Assert.That(shown, Is.GreaterThan(last)); last = shown; }
            Assert.That(shown, Is.EqualTo(t).Within(1e-9));
        }

        [Test]
        public void TheHushEndsWhenTheBeastShowsItself()
        {
            GameServer server = Worlds.Server();
            var link = new SlowLink(server, 1);
            var map = new WorldMap();
            var session = new ClientSession(link, map, new PlainPhysics(map));
            var danger = new Danger();
            session.Happened += e => { if (e is BeastEvent b) danger.Tell(b); };
            session.Join("Mara", null, CallingId.Soldier);
            double now = 1;
            void Run(double seconds) { for (double end = now + seconds; now < end; now += Simulation.Step) { link.Tick(); session.Update(now, Simulation.Step); if (session.Snapshot == null) continue; Remote? r = Targets.NearestBeast(session.Remotes, session.View, 60, out double d); danger.Step(d, r == null ? (CreatureKind?)null : CreatureKind.Marrow, r?.State.Manner ?? 0, session.Snapshot.Telegraphs.Count > 0, session.Snapshot.World.Hush, Simulation.Step); } }
            Run(1);
            session.Send(new DevMessage("time", 0.8)); session.Send(new DevMessage("road", 900));
            Run(4);
            Assert.That(danger.Phase, Is.Zero);
            session.Send(new DevMessage("summon marrow", 0, 14));
            for (int i = 0; i < 60 && danger.Phase == 0; i++) Run(0.5);
            Run(3);
            Assert.That(danger.Phase, Is.GreaterThan(0));
            Assert.That(danger.Level, Is.GreaterThan(0.8));
            Assert.That(danger.Hush, Is.LessThan(0.2));
        }

        [Test]
        public void SomebodyNewMayFollowTheDead()
        {
            GameServer server = Worlds.Server();
            var link = new SlowLink(server, 1);
            var map = new WorldMap();
            var session = new ClientSession(link, map, new PlainPhysics(map));
            DeathReport? report = null;
            var tokens = new List<string>();
            session.Died += r => report = r;
            session.Joined += tokens.Add;
            session.Join("Mara", null, CallingId.Soldier);
            double now = 1;
            void Run(double seconds) { for (double end = now + seconds; now < end; now += Simulation.Step) { link.Tick(); session.Update(now, Simulation.Step); } }
            Run(1);
            session.Send(new DevMessage("fall"));
            Run(Dying.Alone + 2);
            Assert.That(report, Is.Not.Null);
            Assert.That(session.IsDead && session.Body == null);
            Assert.That(report!.Inscription, Does.Contain("Mara, soldier"));
            session.Join("Osric", null, CallingId.Cook);
            Run(1);
            Assert.That(session.IsDead, Is.False);
            Assert.That(session.Body!.Calling, Is.EqualTo(CallingId.Cook));
            Assert.That(tokens, Has.Count.EqualTo(2).And.Unique);
        }
    }

    public class WordTests
    {
        [Test]
        public void EveryDrawingCanBeRead()
        {
            foreach (string name in Icons.Names)
            {
                Drawing[] d = Icons.Of(name);
                Assert.That(d, Is.Not.Empty, name);
                foreach (Drawing p in d)
                {
                    Assert.That(p.Strokes[0].Kind, Is.EqualTo(StrokeKind.Move), name);
                    foreach (Stroke s in p.Strokes) Assert.That(s.X >= 0 && s.X <= 48 && s.Y >= 0 && s.Y <= 48, $"{name}: {s.X} {s.Y}");
                }
            }
            foreach (ItemId i in LongNight.Rules.Names.Items.All) Assert.That(Icons.Names, Does.Contain(i.Name()));
            foreach (WeaponId i in LongNight.Rules.Names.Weapons.All) Assert.That(Icons.Names, Does.Contain(i.Name()));
            foreach (CreatureKind i in LongNight.Rules.Names.Creatures.All) Assert.That(Icons.Names, Does.Contain(i.Name()));
        }

        [Test]
        public void AFourthTrophyTakesThePlaceOfTheFirst()
        {
            TrophyId[] worn = { TrophyId.HoundCook, TrophyId.MarrowCook, TrophyId.VoiceCook };
            Assert.That(Words.Wear(worn, TrophyId.SaintCook), Is.EqualTo(new[] { TrophyId.MarrowCook, TrophyId.VoiceCook, TrophyId.SaintCook }));
            Assert.That(Words.Wear(worn, TrophyId.MarrowCook), Is.EqualTo(new[] { TrophyId.HoundCook, TrophyId.VoiceCook }));
        }

        [TestCase(0, -500, "north"), TestCase(500, 0, "east"), TestCase(-500, 500, "south-west")]
        public void TheWayIsTold(double x, double z, string way) => Assert.That(Words.Way(new GroundPoint(x, z), 0, 0), Does.EndWith($"to the {way}."));

        [Test]
        public void TheDialCountsDown()
        {
            Assert.That(Words.Dial(0.06, DayCycle.Default), Does.EndWith("minutes of daylight"));
            Assert.That(Words.Dial(0.6, DayCycle.Default), Does.StartWith("Dark in"));
            Assert.That(Words.Dial(0.999, DayCycle.Default), Is.EqualTo("Dawn in moments"));
        }

        [Test]
        public void TheBeltSkipsWhatIsNotCarried()
        {
            Inventory kit = Callings.Get(CallingId.Cook).Kit;
            int at = 0;
            for (int i = 0; i < 40; i++) { at = Belt.Next(kit, at, i < 20 ? 1 : -1); Assert.That(kit[Belt.Order[at]], Is.GreaterThan(0)); }
            Assert.That(Belt.Next(new Inventory(), 3, 1), Is.EqualTo(3));
        }

        [Test]
        public void EverythingThatCanBeUsedHasAPrompt()
        {
            foreach (EntityState e in new[]
            {
                new EntityState { Kind = EntityKind.Npc, Name = "Bram" }, new EntityState { Kind = EntityKind.Clue, Name = Lore.Clues[0].Id }, new EntityState { Kind = EntityKind.Gather, Name = "wood" },
                new EntityState { Kind = EntityKind.Fire }, new EntityState { Kind = EntityKind.Grave, Name = "Mara" }, new EntityState { Kind = EntityKind.Sign, Name = "saint" }, new EntityState { Kind = EntityKind.Player, Name = "Osric", Health = 0 },
            }) Assert.That(Words.Prompt(e), Is.Not.Null.And.Not.Empty, e.Kind.ToString());
            Assert.That(Words.Prompt(new EntityState { Kind = EntityKind.Player, Name = "Osric", Health = 1 }), Is.Null);
        }

        /// <summary>The shelf names the price of the trade page: the one agreed today, and "about" before a merchant has asked.</summary>
        [Test]
        public void AShelfNamesThePriceThatIsAsked()
        {
            Goods bread = ItemId.Bread;
            int usual = Prices.Buy(bread), better = usual - 1;
            var told = new ShopEvent(5, 1, false, 10, new[] { new StockLine(bread, better, false) }, System.Array.Empty<Offer>(), null);
            Assert.That(Words.PriceToday(bread, CallingId.Merchant, told, true), Is.EqualTo(better));
            Assert.That(Words.PriceToday(bread, CallingId.Merchant, told, false), Is.Null);
            Assert.That(Words.PriceToday(bread, CallingId.Merchant, null, false), Is.Null);
            Assert.That(Words.PriceToday(bread, CallingId.Soldier, null, false), Is.EqualTo(usual));
            Assert.That(Words.OnShelf(bread, true, better, false), Does.StartWith("Ask for ").And.Contain($" {better} coin").And.Not.Contain("about"));
            Assert.That(Words.OnShelf(bread, true, null, false), Does.Contain($"about {usual} coin"));
            Assert.That(Words.OnShelf(WeaponId.Spear, false, 20, true), Does.Contain("You have one").And.Not.Contain("coin"));
        }
    }
}
