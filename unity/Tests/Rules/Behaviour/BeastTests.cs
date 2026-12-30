using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>How beasts hunt, and that what the journal calls true is true.</summary>
    public sealed class BeastTests
    {
        [Test]
        public void ChangeTheirMannerTwiceWithAPauseThatHurtsNobody()
        {
            foreach (CreatureKind k in Names.Creatures.All)
            {
                (GameServer s, Bot a, Beast b) = Hunt.Meet(k, 6);
                b.States.Go(Fight.Close);
                s.WoundTo(b, a, 0.6);
                Assert.That((b.Manner, b.States.Current), Is.EqualTo((1, Fight.Turn)), k.Name());
                double health = s.Player(a).Health; s.Run(2);
                Assert.That(s.Player(a).Health, Is.GreaterThanOrEqualTo(health));
                s.Run(1.5); s.WoundTo(b, a, 0.25);
                Assert.That(b.Manner, Is.EqualTo(2));
                s.Run(0.2);
                Assert.That(a.Events.OfType<BeastEvent>().Where(e => e.Deed == BeastDeed.Turn).Select(e => e.Manner), Is.EqualTo(new[] { 1, 2 }));
            }
        }

        [Test]
        public void TheHoundAttacksALoneTravellerButWillNotCloseOnAFire()
        {
            (GameServer s, Bot a, Beast hound) = Hunt.Meet(CreatureKind.Hound, 25);
            s.Run(40, () => s.Player(a).Health = 100);
            Assert.That(a.Events.OfType<HitEvent>().Any(e => e.By == hound.Id));
            (GameServer t, Bot b, Beast h) = Hunt.Meet(CreatureKind.Hound, 25);
            b.Dev("give wood", 9); b.Send(new CampMessage()); t.Run(45);
            Assert.That(b.Sees(e => e.Kind == EntityKind.Fire));
            Assert.That(b.Events.OfType<HitEvent>(), Is.Empty);
            t.Run(90);
            Assert.That(h.Asleep, "it goes home in the end");
        }

        [Test]
        public void SilverBitesTheHoundAndIronBarelyDoes()
        {
            Beast b = Hunt.Meet(CreatureKind.Hound, 2).Beast;
            Assert.That(b.Species.HurtBy(b, WeaponId.Sword, true) / b.Species.HurtBy(b, WeaponId.Sword, false), Is.GreaterThan(2.5));
        }

        [Test]
        public void SaltStopsTheBorrowedVoiceAndABellStripsIt()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Voice, 14);
            a.Dev("give salt", 3); a.Dev("give bell", 1); a.Send(new UseMessage(ItemId.Salt)); b.States.Go(Fight.Close);
            double nearest = 99;
            s.Run(25, () => { nearest = System.Math.Min(nearest, b.DistanceTo(a.Self.Body.X, a.Self.Body.Z)); s.Player(a).Health = 100; });
            Assert.That(nearest, Is.GreaterThan(4.5));
            b.States.Go(Fight.Close); s.Player(a).Body.Begin(ActionId.Move);
            double before = b.Species.HurtBy(b, WeaponId.Sword, false);
            a.Send(new UseMessage(ItemId.Bell)); s.Run(0.2);
            Assert.That(b.States.Current, Is.EqualTo(Fight.Reel));
            Assert.That(b.Species.HurtBy(b, WeaponId.Sword, false), Is.GreaterThan(before * 2));
            Assert.That(a.Find(e => e.Id == b.Id).Bare);
        }

        [Test]
        public void TheVoiceCallsBeforeItComes()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Voice, 40);
            b.Hidden = true; s.Run(12);
            Assert.That(a.Events.OfType<SayEvent>().Any(e => e.Speaker == b.Id && e.Name == "A traveller"));
            Assert.That(a.Heard("voice_closer") || b.States.Current.Name == "lure");
        }

        [Test]
        public void TheWardenBowsToRowanOnceInEachMannerAndGoesWhenLeftAlone()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Warden, 14);
            a.Dev("give rowan", 3); b.States.Go(Fight.Close); a.Send(new UseMessage(ItemId.Rowan)); s.Run(0.2);
            Assert.That(b.States.Current, Is.EqualTo(Fight.Bow));
            a.Dev("tp", b.X + 24, b.Z); s.Run(7);
            Assert.That((b.IsAtPeace, b.States.Current), Is.EqualTo((true, Fight.Leave)));

            (s, a, b) = Hunt.Meet(CreatureKind.Warden, 6);
            a.Dev("give rowan", 3); b.States.Go(Fight.Close); a.Send(new UseMessage(ItemId.Rowan)); s.Run(7.5); s.Player(a).Health = 100;
            Assert.That(b.IsAtPeace, Is.False, "they stayed");
            a.Send(new UseMessage(ItemId.Rowan)); s.Run(0.2);
            Assert.That(b.States.Current, Is.Not.EqualTo(Fight.Bow));
        }

        [Test]
        public void SaltAndFireDryTheWidowAndSheHasNoFloodWhileDry()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Marrow, 3);
            b.States.Go(Fight.Close);
            double wet = b.Species.HurtBy(b, WeaponId.Sword, false);
            a.Dev("give salt", 1); a.Send(new UseMessage(ItemId.Salt)); s.Run(0.2);
            Assert.That(b.States.Current, Is.EqualTo(Fight.Reel));
            Assert.That(b.Species.HurtBy(b, WeaponId.Sword, false), Is.GreaterThan(wet * 2));
            Assert.That(b.Species.Refuses(b, Moves.Get("marrow_flood")));
            Assert.That(a.Sees(e => e.Kind == EntityKind.Ward), Is.False, "the salt is used up");
        }

        [Test]
        public void HerFloodPutsOutFires()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Marrow, 12);
            b.Freeze();
            a.Dev("give wood", 3); a.Send(new CampMessage()); s.Run(0.2);
            EntityState fire = a.Find(e => e.Kind == EntityKind.Fire);
            ((ICreatureWorld)s).Announce(b, Moves.Get("marrow_flood"), fire.X, fire.Z - 2, 0, null);
            s.Run(3);
            Assert.That(a.Find(e => e.Id == fire.Id).Light, Is.EqualTo(0));
        }

        [Test]
        public void TheHourBringsTheSaintToHisKneesAndHeHardlyFindsWhoeverCarriesNoLight()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Saint, 6);
            b.States.Go(Fight.Close); a.Dev("give bell", 1); a.Send(new UseMessage(ItemId.Bell)); s.Run(0.2);
            Assert.That(b.States.Current, Is.EqualTo(Fight.Bow));
            Prey p = ((ICreatureWorld)s).Prey[0];
            Assert.That(b.Species.Aim(b, p), Is.LessThan(0.5));
            s.Player(a).LanternLit = true; s.Tick();
            Assert.That(b.Species.Aim(b, ((ICreatureWorld)s).Prey[0]), Is.EqualTo(1));
        }

        [Test]
        public void TheNetPullsPeopleIntoReach()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Marrow, 11);
            b.Freeze();
            s.Hit(b, s.Player(a), Moves.Get("marrow_cast"));
            Assert.That(s.Player(a).Body.Action, Is.EqualTo(ActionId.Drag));
            s.Run(1.2, () => a.Move(0, 0));
            Assert.That(b.DistanceTo(a.Self.Body.X, a.Self.Body.Z), Is.InRange(1, 4.6));
        }

        [Test]
        public void ManyHeavyBlowsTakeAnyBeastOffItsFeet()
        {
            foreach (CreatureKind k in Names.Creatures.All)
            {
                (GameServer s, Bot a, Beast b) = Hunt.Meet(k, 6);
                b.States.Go(Fight.Close);
                int blows = 0;
                for (; b.States.Current != Fight.Reel && blows < 60; blows++) { b.Health = b.FullHealth; s.Wound(b, s.Player(a), 1, WeaponId.Axe, true, 1); }
                Assert.That(blows, Is.InRange(5, 25), k.Name());
            }
        }

        [Test]
        public void EveryBeastIsToldOfTrulyAndFalselyInCluesThatCanBeFound()
        {
            List<Lesson> taught = Lore.Clues.SelectMany(c => c.Lessons).ToList();
            Assert.That(Lore.Entries.Select(e => e.Id.Name()), Is.EqualTo(Names.Creatures.All.Select(k => k.Name())));
            foreach (LoreEntry e in Lore.Entries)
            {
                Assert.That(e.Lines.Any(l => !l.Reliable) && e.Lines.Count(l => l.Reliable) >= 3, e.Title);
                for (int i = 0; i < e.Lines.Count; i++) Assert.That(taught.Any(t => t.Entry == e.Id && t.Line == i), $"{e.Title} {i}");
            }
        }

        // --- Nights ---

        [Test]
        public void AtMostOneHuntsInANightAfterSignsNeverNearAnybodyAndSomeNightsStaySilent()
        {
            int hunts = 0, silent = 0;
            for (uint seed = 1; seed <= 8; seed++)
            {
                GameServer s = World.Server(new DayCycle(1, 120, 700), seed);
                Bot a = Bot.Join(s, "W"), b = Bot.Join(s, "V");
                a.Dev("road", 1500); b.Dev("road", 1503);
                var met = new HashSet<CreatureKind>();
                bool wasAsleep = true;
                s.Run(690, () =>
                {
                    foreach (ServerPlayer p in s.Players) p.Health = 100;
                    List<Beast> up = s.Beasts.Where(q => !q.Asleep).ToList();
                    Assert.That(up.Count, Is.LessThanOrEqualTo(1));
                    if (up.Count > 0 && wasAsleep)
                    {
                        Assert.That(a.Events.Concat(b.Events).OfType<OmenEvent>().Count(), Is.GreaterThanOrEqualTo(Hunting.OmenCount), "signs come first");
                        Assert.That(a.Snapshot.World.Hush, Is.GreaterThan(0.5));
                        foreach (ServerPlayer p in s.Players) Assert.That(up[0].DistanceTo(p.Body.X, p.Body.Z), Is.GreaterThanOrEqualTo(Hunting.Clear));
                    }
                    wasAsleep = up.Count == 0;
                    foreach (Beast q in up) { met.Add(q.Kind); Assert.That(World.Map.IsSanctuary(q.X, q.Z), Is.False); }
                });
                Assert.That(met.Count, Is.LessThanOrEqualTo(1));
                if (met.Count > 0) hunts++; else silent++;
            }
            TestContext.WriteLine($"{hunts} hunts, {silent} silent nights");
            Assert.That(hunts, Is.GreaterThanOrEqualTo(2));
            Assert.That(silent, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void SleepByDayAndNeverComeToTheCity()
        {
            GameServer s = World.Server(new DayCycle(20, 4, 400));
            Bot a = Bot.Join(s, "Stay");
            s.Run(420);
            Assert.That(s.Beasts.All(b => b.Asleep));
            Assert.That(a.Events.OfType<OmenEvent>(), Is.Empty);
        }

        [Test]
        public void SignsCanBeRead()
        {
            GameServer s = World.Server(Hunt.EndlessNight);
            Bot a = Bot.Join(s, "Reader");
            a.Dev("road", 3000); s.Run(0.6);
            Body p = a.Self.Body;
            Assert.That(s.PlaceSign(CreatureKind.Marrow, p.X + 1, p.Z, 0));
            s.Run(0.2);
            EntityState sign = a.Find(e => e.Kind == EntityKind.Sign);
            a.Send(new InteractMessage(sign.Id)); s.Run(0.2);
            Assert.That(sign.Name, Is.EqualTo("marrow"));
            Assert.That(a.Events.OfType<SayEvent>().Last().Name, Is.EqualTo("River weed"));
        }

        [Test]
        public void ComeBackAfterTheyWereOutrunHealedAlittleAndEvenAfterARestart()
        {
            var persistence = new MemoryPersistence();
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Hound, 12, road: 1500, persistence: persistence);
            s.Run(8, () => s.Player(a).Health = 100);
            Assert.That(b.HasMet);
            b.Health = b.FullHealth * 0.7;
            a.Dev("road", 1700); s.Run(14);
            Assert.That(b.Asleep && a.Saw(BeastDeed.BreakOff));
            s.SaveAll();

            GameServer t = World.Server(Hunt.EndlessNight, persistence: persistence);
            t.Restore(persistence.LoadWorld());
            Bot c = Bot.Join(t, "Prey", a.Token);
            bool returned = false;
            t.Run(110, () => { t.Player(c).Health = 100; Beast h = t.BeastOf(CreatureKind.Hound); if (!h.Asleep && !returned) { returned = true; Assert.That(h.Health / h.FullHealth, Is.EqualTo(0.7 + Hunting.Breath).Within(0.02)); } });
            Assert.That(returned);
        }

        [Test]
        public void ACompanyFacesAStrongerBeastButNoHarderBlows()
        {
            GameServer s = World.Server(Hunt.EndlessNight);
            Bot a = Bot.Join(s, "A"), b = Bot.Join(s, "B");
            a.Dev("road", 1240); b.Dev("road", 1242); s.Run(1); a.Dev("summon hound", 0, 30); s.Run(0.2);
            Beast h = s.BeastOf(CreatureKind.Hound);
            Assert.That(h.FullHealth, Is.EqualTo(h.Species.Health * Hunting.HealthFor(2)));
            Assert.That(h.Health, Is.EqualTo(h.FullHealth));
        }

        [Test]
        public void NoBeastEverStandsInsideATraveller()
        {
            foreach (CreatureKind k in Names.Creatures.All)
            {
                (GameServer s, Bot a, Beast b) = Hunt.Meet(k, 6);
                int inside = 0, ticks = 0;
                s.Run(40, () =>
                {
                    s.Player(a).Health = 100; ticks++; a.Move(0, 0);
                    if (!b.Asleep && b.DistanceTo(s.Player(a).Body.X, s.Player(a).Body.Z) < b.Species.Radius) inside++;
                });
                Assert.That(inside, Is.LessThan(ticks * 0.02), k.Name());
            }
        }
    }
}
