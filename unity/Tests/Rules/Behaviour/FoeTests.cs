using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LongNight.Balance;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>The common ground of beasts and demons: one way to be struck, one way to be drained, one way to be healed.</summary>
    public sealed class FoeTests
    {
        /// <summary>Stands in for a demon until there are some. It only remembers what is done to it.</summary>
        private sealed class Dummy : IFoe
        {
            private Ails _ails;
            public int Id { get; set; }
            public FoeRank Rank { get; set; } = FoeRank.Small;
            public double X { get; set; }
            public double Y { get; set; }
            public double Z { get; set; }
            public double Radius { get; set; } = 0.4;
            public double Height => 1.6;
            public double VelocityX => 0;
            public double VelocityZ => 0;
            public double Weight => 1;
            public bool IsSolid => false;
            public bool Presses => false;
            public double Health { get; set; } = 1000;
            public double FullHealth => 1000;
            public bool CanBeStruck { get; set; } = true;
            public int Quarry => 0;
            public double Openness => 1;
            public Muster Muster { get; } = new Muster();
            public ref Ails Ails => ref _ails;
            public List<(double Harm, double Stagger, HarmKind How)> Suffered { get; } = new List<(double, double, HarmKind)>();
            public int Broken;
            public double HurtBy(WeaponId weapon, bool silvered) => 1;
            public void Suffer(double harm, ServerPlayer by, double stagger, HarmKind how) { Health -= harm; Suffered.Add((harm, stagger, how)); }
            public bool Break(ServerPlayer? by) { Broken++; return true; }
            public void Shove(double dx, double dz, double metres) { }
        }

        private static (GameServer, Bot, ServerPlayer) Road(CallingId calling)
        {
            GameServer s = World.Server(Hunt.EndlessNight, hunts: false);
            Bot a = Bot.Join(s, "A", null, calling);
            a.Dev("road", 1240); s.Run(1);
            return (s, a, s.Player(a));
        }

        private static Dummy Put(GameServer s, ServerPlayer p, double dx, double dz, FoeRank rank = FoeRank.Small)
        {
            var d = new Dummy { Id = 9000 + s.AllFoes.Count, X = p.Body.X + dx, Y = p.Body.Y, Z = p.Body.Z + dz, Rank = rank };
            s.AllFoes.Add(d);
            return d;
        }

        /// <summary>
        /// Recorded with the rules as they were before foes were joined (commit c71d43e). When a number of a beast, a weapon
        /// or a calling is changed on purpose, these change as well: then record them again. Otherwise a fight has changed
        /// that should not have. Recorded again when eight people came into the town with the shops: everybody after them has another
        /// number, and the places of all townsfolk are counted here too. Without those eight in the town and in the count, all five
        /// fights were the same to the last bit before and after.
        /// </summary>
        [TestCase(CreatureKind.Hound, 0xd24c5ec7u, 3975, CallingId.Soldier)]
        [TestCase(CreatureKind.Marrow, 0x26ecc47cu, 10856, CallingId.Soldier, CallingId.Merchant, CallingId.Farmer, CallingId.Professor)]
        [TestCase(CreatureKind.Warden, 0xceac2cb0u, 7713, CallingId.Soldier, CallingId.Merchant, CallingId.Farmer, CallingId.Professor)]
        [TestCase(CreatureKind.Voice, 0x6697c20cu, 4825, CallingId.Soldier, CallingId.Merchant, CallingId.Farmer, CallingId.Professor)]
        [TestCase(CreatureKind.Saint, 0x1317b72cu, 10868, CallingId.Farmer, CallingId.Cook)]
        public void AFightIsTheSameToTheLastBit(CreatureKind kind, uint hash, int ticks, params CallingId[] team)
        {
            var fight = FightHash.Play(new WorldMap(), new GameServerOptions().OldNight(), kind, team, Temper.Practised, 11 + (int)kind);
            Assert.That((fight.Hash, fight.Ticks), Is.EqualTo((hash, ticks)));
        }

        [Test]
        public void AStrokeWinsBackOnceHoweverManyItFinds()
        {
            double WonFrom(int bodies)
            {
                (GameServer s, Bot a, ServerPlayer p) = Road(CallingId.Farmer);
                List<Dummy> all = Enumerable.Range(0, bodies).Select(i => Put(s, p, (i - (bodies - 1) / 2.0) * 0.5, 1.5)).ToList();
                p.Health = 40; p.Owed.Owe(100, true, s.Now);
                a.Aim(0, Buttons.Light);
                for (int i = 0; i < 25; i++) { a.Aim(0); s.Tick(); }
                foreach (Dummy d in all) Assert.That(d.Suffered.Select(x => x.How), Is.EqualTo(new[] { HarmKind.Stroke }));
                return p.Health - 40;
            }
            Assert.That(WonFrom(1), Is.EqualTo(Weapons.Get(WeaponId.Axe).Light.Damage * Exchange.Won).Within(1e-6));
            Assert.That(WonFrom(5), Is.EqualTo(WonFrom(1)).Within(1e-9));
        }

        [Test]
        public void ThornsCountStrokesAndNotBodies()
        {
            (GameServer s, Bot a, Beast b) = Hunt.Meet(CreatureKind.Warden, calling: CallingId.Farmer);
            a.Dev("trophy saint"); s.Run(0.1); b.Freeze();
            ServerPlayer p = s.Player(a);
            Assert.That(p.Charm.Wears(TrophyId.SaintFarmer));
            int before = p.Charm.Thorns;
            s.Land(b, new Blow { By = p, Harm = 1, Weapon = WeaponId.Sword, Flags = BlowFlags.First });
            s.Land(b, new Blow { By = p, Harm = 1, Weapon = WeaponId.Sword });
            Assert.That(p.Charm.Thorns, Is.EqualTo(before + 1));
        }

        [Test]
        public void TheShadowFeedsOnEverybodyWithinItAndTakesLessFromSmallOnes()
        {
            (GameServer s, Bot a, ServerPlayer p) = Road(CallingId.Professor);
            Dummy far = Put(s, p, 4, 0), great = Put(s, p, 0, 3, FoeRank.Great), near = Put(s, p, 1, 0), second = Put(s, p, 0, 2), hidden = Put(s, p, 0.5, 0), beyond = Put(s, p, 9, 0);
            Dummy[] ring = Enumerable.Range(0, 20).Select(i => Put(s, p, 3 * Math.Sin(i), 3 * Math.Cos(i))).ToArray();
            hidden.CanBeStruck = false;
            p.Body.Aura = AuraKind.Shadow;
            s.Run(1);
            Assert.That(1000 - near.Health, Is.EqualTo(Healing.ShadowHarmSmall).Within(1e-6));
            Assert.That(ring.Append(second).Append(far).Select(f => 1000 - f.Health), Is.All.EqualTo(Healing.ShadowHarmSmall).Within(1e-6), "however many there are");
            Assert.That(1000 - great.Health, Is.EqualTo(Healing.ShadowHarm).Within(1e-6));
            Assert.That(new[] { hidden.Health, beyond.Health }, Is.All.EqualTo(1000));
            Assert.That(near.Suffered.Select(x => (x.Stagger, x.How)).Distinct(), Is.EqualTo(new[] { (0.0, HarmKind.Shadow) }));
            Assert.That(a.Events.OfType<HitEvent>(), Is.Empty, "Harm without a blow stops nobody and shakes nothing.");
        }

        /// <summary>From behind salt and a fire she would slay whole packs that cannot come to her.</summary>
        [TestCase(true), TestCase(false)]
        public void TheShadowDoesNotCrossSaltOrAFire(bool isSalt)
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road(CallingId.Professor);
            if (isSalt) { p.Pack[ItemId.Salt] = 1; a.Send(new UseMessage(ItemId.Salt)); } else { p.Pack[ItemId.Wood] = 5; a.Send(new CampMessage()); }
            s.Run(0.2);
            Thing bar = Enumerable.Range(0, s.Things.Count).Select(i => s.Things[i]).First(t => isSalt ? t.Kind == EntityKind.Ward : t.IsBurning);
            double holds = isSalt ? Survival.WardHolds : Survival.FireHolds(1);
            Pack k = s.Puppets(p, FiendKind.Ribling, (0, 12)); Fiend f = k.Members[0];
            double Lost(double she, double it)
            {
                p.Body.X = bar.X; p.Body.Z = bar.Z + she; f.PutAt(bar.X, bar.Z + it, 0, 100); k.Look();
                f.Order = new Order { Gait = Gait.Hold, X = f.X, Z = f.Z }; p.Health = p.FullHealth; p.Body.Aura = AuraKind.Shadow;
                s.Tick(a); return 100 - f.Health;
            }
            Assert.That(Lost(holds - 0.5, holds + 0.5), Is.Zero, "it stands outside and she within");
            Assert.That(Lost(holds + 0.5, holds + 2), Is.GreaterThan(0), "both stand outside");
            Assert.That(Lost(holds - 2, holds - 1), Is.GreaterThan(0), "both stand within");
        }

        [Test]
        public void AQuarrelAndAParryKnowDemonsToo()
        {
            (GameServer s, Bot a, ServerPlayer p) = Road(CallingId.Soldier);
            Dummy d = Put(s, p, 0, 6);
            p.Body.Weapon = WeaponId.Crossbow;
            a.Aim(0, Buttons.Light);
            for (int i = 0; i < 40; i++) { a.Aim(0); s.Tick(); }
            Assert.That(d.Suffered.Select(x => x.How), Is.EqualTo(new[] { HarmKind.Bolt }));
            p.Body.Weapon = WeaponId.Sword; p.Body.Yaw = 0; p.Body.Action = ActionId.Block; p.Body.ActionTime = 0.05;
            s.Strike(d, new Telegraph(-1, d.Id, Moves.Get("hound_snap"), d.X, d.Z, Math.PI, s.Now, null) { X = p.Body.X, Z = p.Body.Z + 1 });
            Assert.That(d.Broken, Is.EqualTo(1));
        }

        [Test]
        public void MarksOfDemonsAreToldOnlyNearby()
        {
            (GameServer s, Bot a, ServerPlayer p) = Road(CallingId.Soldier);
            Bot b = Bot.Join(s, "B"); b.Dev("road", 1330); s.Run(0.2);
            Dummy small = Put(s, p, 0, 5), great = Put(s, p, 0, 5, FoeRank.Great);
            var w = (ICreatureWorld)s;
            w.Announce(small, Moves.Get("saint_judgement"), small.X, small.Z, 0, null); w.Announce(great, Moves.Get("saint_judgement"), great.X, great.Z, 0, null);
            s.Run(0.1);
            Assert.That(a.Snapshot.Telegraphs.Select(t => t.By), Is.EqualTo(new[] { small.Id, great.Id }));
            Assert.That(b.Snapshot.Telegraphs.Select(t => t.By), Is.EqualTo(new[] { great.Id }));
            w.Hush(small); s.Run(0.1);
            Assert.That(a.Snapshot.Telegraphs.Select(t => t.By), Is.EqualTo(new[] { great.Id }));
        }

        [Test]
        public void TheFirstLevelChangesNoNumberOfAnyCalling()
        {
            foreach (CallingId id in Names.Callings.All)
            {
                Calling c = Callings.Get(id);
                Means m = Means.Of(id);
                Assert.That((m.Health, m.Might, m.Mana, m.MayHeal), Is.EqualTo((c.Health, c.Might, c.Mana, true)), c.Name);
                Assert.That((Means.Of(id, 12).Health - c.Health, Means.Of(id, 12).Might / c.Might), Is.EqualTo((22.0, 1.22)).Using<double>((x, y) => Math.Abs(x - y) < 1e-9), c.Name);
            }
        }

        /// <summary>
        /// Whatever one traveller does for another goes through Cure, or a Professor who has closed her hands would still
        /// heal by a way that somebody forgot.
        /// </summary>
        [Test]
        public void NothingHealsPastTheOneDoor()
        {
            string rules = TestContext.CurrentContext.TestDirectory;
            while (!Directory.Exists(Path.Combine(rules, "Assets", "LongNight", "Rules"))) rules = Path.GetDirectoryName(rules)!;
            var found = new List<string>();
            foreach (string file in Directory.GetFiles(Path.Combine(rules, "Assets", "LongNight", "Rules"), "*.cs", SearchOption.AllDirectories))
                foreach (string line in File.ReadAllLines(file)) if (Regex.IsMatch(line, @"\bHeal\(")) found.Add(Path.GetFileNameWithoutExtension(file) + ": " + line.Trim());
            Assert.That(found, Has.Count.EqualTo(6), string.Join("\n", found));
            Assert.That(found.Count(l => l.Contains("void Heal(")), Is.EqualTo(1));
            // Linen and food, what mends slowly in a fight, what a spell or a herb has begun, a grove whose owner is gone, and Cure itself.
            Assert.That(found.Select(l => l.Substring(0, l.IndexOf(':'))).Distinct(), Is.EquivalentTo(new[] { "GameServer.Food", "GameServer.Professor", "GameServer.Things", "GameServer.Blows" }));
        }

        [Test]
        public void TheOldNightHasNoneOfTheNew()
        {
            var o = new GameServerOptions();
            Assert.That((o.Packs, o.Spoils, o.Grows), Is.EqualTo((true, true, true)));
            var old = new GameServer(World.Map, new GameServerOptions().OldNight());
            Assert.That((old.HasPacks, old.HasSpoils, old.Grows), Is.EqualTo((false, false, false)));
            Assert.That(Hunting.OldOdds, Is.EqualTo(new[] { 0.6, 0.9, 1 }));
            Assert.That(Hunting.Odds, Is.EqualTo(new[] { 0.12, 0.25, 0.4 }));
            Assert.That((new GameServer(World.Map, new GameServerOptions()).HasBodies, old.HasBodies), Is.EqualTo((true, false)));
            Assert.That(new GameServer(World.Map, new GameServerOptions { Hunts = false }).HasPacks, Is.False);
            // Neither the ids nor the chances of the old world move.
            var now = new GameServer(World.Map, new GameServerOptions());
            Assert.That((now.EntityCount, now.Random.State, now.Beasts[4].Id, now.Things[now.Things.Count - 1].Id), Is.EqualTo((old.EntityCount, old.Random.State, old.Beasts[4].Id, old.Things[old.Things.Count - 1].Id)));
        }
    }
}
