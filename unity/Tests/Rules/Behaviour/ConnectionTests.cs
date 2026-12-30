using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    // From tests/unit/sim.test.ts (authority) and classes.test.ts (saving and joining).
    public sealed class ConnectionTests
    {
        [Test]
        public void PredictsExactlyWhatTheServerComputes()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "Ada");
            var physics = new PlainPhysics(World.Map);
            Body body = a.Self.Body.Copy();
            for (int i = 0; i < 90; i++)
            {
                var c = new InputCommand(i + 1, Math.Sin(i / 20.0), -1, 3, i > 40 && i < 60 ? Buttons.Sprint : i == 70 ? Buttons.Dodge : Buttons.None);
                PlayerStep.Run(body, c, physics);
                a.Send(new InputMessage(c)); s.Tick();
            }
            s.Run(0.1);
            Assert.That((a.Self.Body.X, a.Self.Body.Y, a.Self.Body.Z), Is.EqualTo((body.X, body.Y, body.Z)));
            Assert.That(GameMath.Distance(body.X, body.Z, 0, -22), Is.GreaterThan(4));
        }

        [Test]
        public void DoesNotLetAClientMoveFasterBySendingMore()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "Fast");
            double z = a.Self.Body.Z;
            s.Run(3, () => { for (int i = 0; i < 6; i++) a.Move(0, -1); });
            Assert.That(Math.Abs(a.Self.Body.Z - z), Is.LessThan(Moving.Travel * 3 + 2.5));
        }

        [Test]
        public void RejectsMalformedMessagesImpossiblePurchasesAndUnownedWeapons()
        {
            GameServer s = World.Server(dev: false);
            Bot a = Bot.Join(s, "Mal");
            a.Send(new InputMessage(new InputCommand(1, 50, 0, 0))); a.Send((ClientMessage?)null);
            a.Send(new EquipMessage(WeaponId.Axe)); a.Send(new BuyMessage(1, WeaponId.Axe)); a.Send(new UseMessage(ItemId.Salt)); a.Dev("give coin", 999); a.Send(new GiveMessage(999, ItemId.Coin));
            s.Run(0.5);
            Assert.That((a.Self.Body.Weapon, a.Self.Pack[ItemId.Coin], a.Sees(e => e.Kind == EntityKind.Ward)), Is.EqualTo((WeaponId.Sword, 60, false)));
        }

        [Test]
        public void DropsAClientThatKeepsSendingNonsense()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "Noise");
            for (int i = 0; i < 20; i++) a.Send((ClientMessage?)null);
            Assert.That(a.IsClosed, Is.False);
            a.Send(new InteractMessage(-1));
            Assert.That((a.IsClosed, s.Player(a).IsHere), Is.EqualTo((true, false)));
        }

        [Test]
        public void LimitsACompanyToFourAndGivesADroppedPlayerTheirPlaceBack()
        {
            GameServer s = World.Server();
            Bot[] bots = Enumerable.Range(0, 4).Select(i => Bot.Join(s, $"P{i}")).ToArray();
            Assert.That(Bot.Join(s, "Fifth").Refused, Does.Contain("four"));
            bots[1].Dev("tp", 40, -300); s.Run(0.3);
            double x = bots[1].Self.Body.X;
            bots[1].Close(); s.Run(2);
            Bot back = Bot.Join(s, "P1", bots[1].Token); s.Run(0.2);
            Assert.That((back.Id, s.PlayerCount), Is.EqualTo((bots[1].Id, 4)));
            Assert.That(back.Self.Body.X, Is.EqualTo(x).Within(0.5));
        }

        [Test]
        public void SimulatesPlayersInDistantRegionsTogether()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "North"), b = Bot.Join(s, "South");
            a.Dev("road", 5000); s.Run(1);
            Assert.That(a.Self.Body.Y, Is.EqualTo(World.Map.Height(a.Self.Body.X, a.Self.Body.Z)).Within(0.6));
            Assert.That(b.Self.Body.Y, Is.EqualTo(24).Within(0.5));
            Assert.That((a.Sees(e => e.Id == b.Id), a.Snapshot.Party.Count), Is.EqualTo((false, 2)));
        }

        [Test]
        public void RefusesAnotherVersion()
        {
            GameServer s = World.Server();
            Bot a = Bot.Connect(s);
            a.Send(new JoinMessage(Protocol.Version + 1, "Old"));
            Assert.That((a.Refused, s.PlayerCount), Is.EqualTo(("Your game is a different version from this server.", 0)));
        }

        [TestCase("<b>Ada</b>", "bAdab")]
        [TestCase("  Jo-Ann O'Neil’s 2 ", "Jo-Ann O'Neil’s 2")]
        [TestCase("Žofie 雪", "Žofie 雪")]
        [TestCase("!!!", "Traveller")]
        [TestCase("a\U0001F600b\ud83d", "ab")]
        public void CleansNames(string sent, string shown)
        {
            GameServer s = World.Server();
            Bot.Join(s, sent);
            Assert.That(s.Players[0].Name, Is.EqualTo(shown));
        }

        [Test]
        public void NeverLetsOneTravellerJoinTwiceWhileTheirPackIsLoading()
        {
            var persistence = new MemoryPersistence(slow: true);
            GameServer s = World.Server(persistence: persistence);
            Bot a = Bot.Join(s, "A", new string('a', 36)), b = Bot.Join(s, "A", new string('a', 36));
            Assert.That(s.PlayerCount, Is.EqualTo(0));
            persistence.FinishLoading(); s.Run(0.1);
            Assert.That((s.PlayerCount, a.IsClosed, b.IsClosed), Is.EqualTo((1, true, false)));
        }

        [Test]
        public void DoesNotHoldAPlaceForSomeoneWhoLeftWhileLoading()
        {
            var persistence = new MemoryPersistence(slow: true);
            GameServer s = World.Server(persistence: persistence);
            string token = new string('b', 36);
            Bot a = Bot.Join(s, "Gone", token);
            a.Close(); persistence.FinishLoading(); s.Run(0.1);
            Assert.That(s.Players.All(p => !p.IsHere));
            s.SaveAll();
            GameServer t = World.Server(persistence: persistence);
            Bot.Join(t, "Renamed", token); persistence.FinishLoading(); t.Run(0.1);
            Assert.That(t.Players[0].Name, Is.EqualTo("Renamed"));
        }

        private sealed class BrokenPersistence : IPersistence
        {
            public int Saved { get; private set; }
            public Task<CharacterSave?> LoadCharacterAsync(string token) => Task.FromException<CharacterSave?>(new InvalidOperationException("The disk is gone."));
            public void SaveCharacter(string token, CharacterSave character) => Saved++;
            public void SaveWorld(WorldSave world) { }
        }

        [Test]
        public void DoesNotReplaceACharacterThatCouldNotBeRead()
        {
            var persistence = new BrokenPersistence();
            GameServer s = World.Server(persistence: persistence);
            Bot a = Bot.Join(s, "A", new string('c', 36));
            s.SaveAll();
            Assert.That((a.Refused != null, s.PlayerCount, persistence.Saved), Is.EqualTo((true, 0, 0)));
        }

        [Test]
        public void RemembersSpentPursesAndPickedHerbs()
        {
            var persistence = new MemoryPersistence();
            GatherSpot spot = Forage.Build(World.Map).First(g => g.Item == ItemId.Mushroom);
            GameServer s = World.Server(persistence: persistence);
            Bot f = Bot.Join(s, "F", null, CallingId.Farmer);
            EntityState[] Near(Bot b) => b.Entities.Where(e => e.Kind == EntityKind.Gather && GameMath.Distance(e.X, e.Z, spot.X, spot.Z) < 3).ToArray();
            f.Dev("tp", spot.X + 0.6, spot.Z); s.Run(0.6);
            f.Send(new InteractMessage(Near(f)[0].Id)); s.Run(0.2);
            f.Dev("tp", World.Inn.X, World.Inn.Z); f.Dev("give stew", 2); s.Run(0.6);
            int id = s.Visit(f, World.Bram);
            f.Send(new SellMessage(id, ItemId.Stew)); s.Run(0.2);
            int left = f.Shop.Purse;
            Assert.That(left, Is.LessThan(Prices.DailyPurse));
            s.SaveAll();

            GameServer t = World.Server(persistence: persistence);
            t.Restore(persistence.LoadWorld());
            Bot g = Bot.Join(t, "G", null, CallingId.Farmer);
            g.Dev("tp", spot.X + 0.6, spot.Z); t.Run(0.6);
            Assert.That(Near(g), Is.Empty);
            g.Dev("tp", World.Inn.X, World.Inn.Z); t.Run(0.6); t.Visit(g, World.Bram);
            Assert.That(g.Shop.Purse, Is.EqualTo(left));
        }

        [Test]
        public void ReadsDamagedSavesWithoutHarm()
        {
            Assert.That(SaveJson.ReadCharacter("{"), Is.Null);
            Assert.That(SaveJson.ReadCharacter("[]"), Is.Null);
            Assert.That(SaveJson.ReadWorld("{}"), Is.Null);
            CharacterSave c = SaveJson.ReadCharacter("{\"name\":\"A\",\"inv\":{\"coin\":-5,\"nothing\":3},\"weapons\":[\"gun\",7],\"deals\":{\"smith\":{\"day\":1,\"won\":99}},\"lore\":{\"hound\":[1,1]}}")!;
            Assert.That((c.Health, c.Pack[ItemId.Coin], c.Weapons.Count, c.Deals["smith"].Won, c.Journal.Lessons.Count), Is.EqualTo((100, 0, 0, 3, 1)));
        }
    }
}
