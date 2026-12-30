using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    // From tests/unit/sim.test.ts: the gate, creatures, folklore, companions, fires and the expedition.
    public sealed class NightTests
    {
        private static readonly DayCycle EndlessNight = new DayCycle(1, 0.2, 5000);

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
        public void KeepsCreaturesDormantByDayAndOutOfSanctuariesByNight()
        {
            GameServer s = World.Server(new DayCycle(20, 4, 400));
            Bot a = Bot.Join(s, "Watch");
            a.Dev("time"); a.Dev("road", 1500);
            s.Run(10);
            Assert.That(s.Beasts.All(b => b.Asleep || b.States.Current == WardenStates.Rooted));
            s.Run(60);
            Assert.That(s.Beasts.Any(b => !b.Asleep));
            Assert.That(s.Beasts.Any(b => !b.Asleep && World.Map.IsSanctuary(b.X, b.Z)), Is.False);
            a.Dev("time", 0.001); s.Run(14);
            Assert.That(s.Beasts.All(b => b.Asleep || b.States.Current == WardenStates.Rooted));
        }

        [Test]
        public void FindsATravellerWhoIsCaughtOnTheMoorAfterDark()
        {
            int noticed = 0;
            for (uint seed = 1; seed <= 4; seed++)
            {
                GameServer s = World.Server(new DayCycle(1, 0.5, 5000), seed);
                Bot a = Bot.Join(s, "Late");
                a.Dev("road", 6000); s.Run(240);
                if (a.Events.OfType<SoundEvent>().Any(e => e.Sound == "howl" || e.Sound == "growl" || e.Sound.StartsWith("voice"))) noticed++;
            }
            Assert.That(noticed, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void NeverWakesACreatureBesideAPlayer()
        {
            for (uint seed = 1; seed < 6; seed++)
            {
                GameServer s = World.Server(new DayCycle(1, 0.5, 100), seed);
                Bot a = Bot.Join(s, "N");
                a.Dev("road", 1500); s.Run(1.6);
                foreach (Beast b in s.Beasts) if (!b.Asleep) Assert.That(b.DistanceTo(a.Self.Body.X, a.Self.Body.Z), Is.GreaterThan(50));
            }
        }

        private static (GameServer Server, Bot Bot, Beast Beast) Meet(string kind, double direction, double distance)
        {
            GameServer s = World.Server(EndlessNight);
            Bot a = Bot.Join(s, "Prey");
            a.Dev("road", 1240); s.Run(2); a.Dev($"summon {kind}", direction, distance);
            return (s, a, s.Beasts.First(b => b.Target == a.Id));
        }

        [Test]
        public void TheHoundAttacksALoneTravellerButWillNotCloseOnAFire()
        {
            (GameServer s, Bot a, _) = Meet("hound", 1, 25);
            s.Run(45);
            Assert.That(a.Events.Any(e => e is HitEvent || (e is SoundEvent sound && sound.Sound == "bite")));
            (GameServer t, Bot b, _) = Meet("hound", 1, 25);
            b.Dev("give wood", 9); b.Send(new CampMessage()); t.Run(45);
            Assert.That(b.Sees(e => e.Kind == EntityKind.Fire));
            Assert.That(b.Events.OfType<HitEvent>(), Is.Empty);
        }

        [Test]
        public void SilverBitesTheHoundAndIronBarelyDoes()
        {
            Beast hound = Meet("hound", 0, 2).Beast;
            Assert.That(hound.Species.HurtBy(hound, WeaponId.Sword, true) / hound.Species.HurtBy(hound, WeaponId.Sword, false), Is.GreaterThan(4));
        }

        [Test]
        public void SaltStopsTheBorrowedVoiceAndABellStripsIt()
        {
            (GameServer s, Bot a, Beast b) = Meet("voice", 0, 14);
            a.Dev("give salt", 3); a.Dev("give bell", 1);
            a.Send(new UseMessage(ItemId.Salt)); b.States.Go(VoiceStates.Chase); s.Run(6);
            Assert.That(a.Events.OfType<HitEvent>(), Is.Empty);
            Assert.That(b.DistanceTo(a.Self.Body.X, a.Self.Body.Z), Is.GreaterThan(5));
            a.Send(new UseMessage(ItemId.Bell)); s.Run(0.2);
            Assert.That(b.States.Current, Is.EqualTo(VoiceStates.Bared));
        }

        [Test]
        public void TheWardenAnswersToRowan()
        {
            (GameServer s, Bot a, Beast b) = Meet("warden", 0, 14);
            b.States.Go(WardenStates.Walk); a.Dev("give rowan", 2); s.Run(0.5);
            Assert.That(b.States.Current, Is.EqualTo(WardenStates.Walk));
            a.Send(new UseMessage(ItemId.Rowan)); s.Run(0.2);
            Assert.That(b.States.Current, Is.EqualTo(WardenStates.Appeased));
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
        public void BurnsOutAFireAndWakesTheFallenInGravehaven()
        {
            GameServer s = World.Server(new DayCycle(9000, 1, 1));
            Bot a = Bot.Join(s, "Ash");
            a.Dev("weather clear"); a.Dev("road", 1240); a.Dev("give wood", 3); s.Run(0.3); a.Send(new CampMessage());
            s.Run(Survival.FireStartWood * Survival.FireFuelPerWood + 1);
            Assert.That(a.Toasts, Does.Contain("The fire dies."));
            ServerPlayer p = s.Player(a);
            p.Health = 0; p.Body.Action = ActionId.Down; p.DownSince = s.Now;
            int coin = a.Self.Pack[ItemId.Coin];
            s.Run(7);
            Assert.That(World.Map.RegionAt(a.Self.Body.X, a.Self.Body.Z), Is.EqualTo(Region.Gravehaven));
            Assert.That(a.Self.Pack[ItemId.Coin], Is.EqualTo(coin / 2));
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
