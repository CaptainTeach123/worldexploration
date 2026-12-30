using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    // From tests/unit/sim.test.ts: the gate, companions, fires and the expedition. Beasts have tests of their own.
    public sealed class NightTests
    {
        [Test]
        public void ShutsTheGateAtNightfallAndOpensItAtDawn()
        {
            GameServer s = World.Server(new DayCycle(6, 1, 4));
            Bot a = Bot.Join(s, "Gate");
            a.Dev("tp", 0, -112); s.Run(7.2);
            Assert.That(a.Snapshot.World.GateOpen, Is.False);
            s.Run(3, () => a.Move(0, -1));
            Assert.That(a.Self.Body.Z, Is.GreaterThan(-118));
            s.Run(2.5);
            Assert.That(a.Snapshot.World.GateOpen);
            s.Run(4, () => a.Move(0, -1));
            Assert.That(a.Self.Body.Z, Is.LessThan(-119));
        }

        [Test]
        public void LetsACompanionRaiseTheFallen()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "A"), b = Bot.Join(s, "B");
            ServerPlayer fallen = s.Player(b);
            fallen.Health = 0; fallen.Body.Action = ActionId.Down; fallen.DownSince = s.Now;
            a.Send(new InteractMessage(b.Id)); s.Run(4);
            Assert.That(b.Self.Health, Is.GreaterThan(30));
            Assert.That(b.Self.Body.Action, Is.EqualTo(ActionId.Move));
        }

        [Test]
        public void BuildsAndFeedsAFire()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "Camp");
            a.Dev("road", 1240); a.Dev("give wood", 6); s.Run(0.3); a.Send(new CampMessage()); s.Run(0.2);
            EntityState fire = a.Find(e => e.Kind == EntityKind.Fire);
            int wood = a.Self.Pack[ItemId.Wood];
            Assert.That(fire.Light, Is.GreaterThan(0));
            a.Send(new InteractMessage(fire.Id)); s.Run(0.2);
            Assert.That(a.Self.Pack[ItemId.Wood], Is.EqualTo(wood - 1));
            Assert.That(a.Find(e => e.Id == fire.Id).Light, Is.GreaterThan(fire.Light));
        }

        [Test]
        public void BurnsOutAFireThatNobodyFeeds()
        {
            GameServer s = World.Server(new DayCycle(9000, 1, 1));
            Bot a = Bot.Join(s, "Ash");
            a.Dev("weather clear"); a.Dev("road", 1240); a.Dev("give wood", 3); s.Run(0.3); a.Send(new CampMessage());
            s.Run(Survival.FireStartWood * Survival.FireFuelPerWood + 1);
            Assert.That(a.Toasts, Does.Contain("The fire dies."));
        }

        [Test]
        public void PlaysTheExpeditionFromCommissionToArrival()
        {
            GameServer s = World.Server(new DayCycle(9000, 1, 1));
            Bot a = Bot.Join(s, "Quest");
            void At(double x, double z) { a.Dev("tp", x, z); s.Run(0.7); }
            void Read(string id) { ClueSpot c = World.Map.Clues.First(q => q.Id == id); At(c.X, c.Z); a.Send(new InteractMessage(a.Find(e => e.Name == id).Id)); s.Run(0.2); }
            At(22.8, 9); s.Visit(a, "Captain Ysolde");
            Assert.That(a.Snapshot.Quest.Stage, Is.EqualTo(1));
            At(0, -130);
            Assert.That(a.Snapshot.Quest.Stage, Is.EqualTo(2));
            Read("wagon_ledger"); Read("caravan_journal");
            Assert.That(a.Snapshot.Quest.Stage, Is.EqualTo(4));
            GroundPoint abbey = World.Map.Terrain.Abbey;
            At(abbey.X, abbey.Z + 11);
            Assert.That(a.Snapshot.Quest.Stage, Is.EqualTo(5));
            s.Visit(a, "Prior Anselm");
            Assert.That(a.Snapshot.Quest.Title, Is.EqualTo("The Long Night"));
            Assert.That(a.Events.OfType<LoreEvent>(), Is.Not.Empty);
        }
    }
}
