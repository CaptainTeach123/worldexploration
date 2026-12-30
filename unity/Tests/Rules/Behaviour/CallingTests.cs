using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    // From tests/unit/classes.test.ts: callings, forage, hunger, cooking, and faults found in review.
    public sealed class CallingTests
    {
        [Test]
        public void StartsEachWithItsOwnArmsAndKeepsThemAfterAReturn()
        {
            var persistence = new MemoryPersistence();
            foreach (CallingId calling in Names.Callings.All)
            {
                GameServer s = World.Server(persistence: persistence);
                Bot a = Bot.Join(s, "New", null, calling);
                Assert.That(a.Self.Body.Calling, Is.EqualTo(calling));
                Assert.That(a.Self.Weapons, Is.EqualTo(Callings.Get(calling).Weapons));
                Assert.That(Callings.Get(calling).Story.Count, Is.GreaterThan(1));
                a.Dev("food", 41); s.Run(0.1); s.SaveAll();
                Bot back = Bot.Join(World.Server(persistence: persistence), "New", a.Token, CallingId.Soldier);
                Assert.That(back.Self.Body.Calling, Is.EqualTo(calling));
                Assert.That(back.Self.Food, Is.EqualTo(41).Within(0.5));
            }
            Assert.That(Callings.Get(CallingId.Soldier).Weapons, Is.EqualTo(new[] { WeaponId.Sword, WeaponId.Crossbow }));
        }

        [Test]
        public void LetsAnOldCharacterTakeUpACallingWithoutLosingAnything()
        {
            // As the browser version wrote it before callings existed.
            const string token = "0123456789abcdef0123456789abcdef0123";
            var persistence = new MemoryPersistence();
            persistence.Characters[token] = "{\"name\":\"Old\",\"hp\":80,\"weapon\":\"spear\",\"weapons\":[\"sword\",\"spear\"],\"inv\":{\"coin\":333},\"lore\":{},\"x\":0,\"y\":25,\"z\":-22,\"oil\":50}";
            Bot a = Bot.Join(World.Server(persistence: persistence), "Old", token, CallingId.Farmer);
            Assert.That((a.Self.Body.Calling, a.Self.Body.Weapon, a.Self.Pack[ItemId.Coin]), Is.EqualTo((CallingId.Farmer, WeaponId.Spear, 333)));
            Assert.That(a.Self.Weapons, Is.EquivalentTo(new[] { WeaponId.Axe, WeaponId.Spear, WeaponId.Sword }));
        }

        [Test]
        public void MakesTheSoldierHitHarderAndTakeLess()
        {
            var lost = new Dictionary<CallingId, double>();
            var dealt = new Dictionary<CallingId, double>();
            foreach (CallingId calling in new[] { CallingId.Soldier, CallingId.Farmer })
            {
                GameServer s = World.Server(new DayCycle(1, 0.2, 5000));
                Bot a = Bot.Join(s, "F", null, calling);
                a.Dev("road", 1240); s.Run(2); a.Dev("summon hound", 0, 1.6); s.Run(0.1);
                Beast h = s.Beasts.First(q => q.Target == a.Id);
                ServerPlayer p = s.Player(a);
                h.X = p.Body.X; h.Z = p.Body.Z + 1.4; h.Y = p.Body.Y;
                double hp = p.Health;
                s.Hit(h, p, Moves.Get("hound_snap"));
                lost[calling] = hp - p.Health;
                s.Wound(h, p, 20, WeaponId.Sword, true, 0);
                dealt[calling] = h.FullHealth - h.Health;
            }
            Assert.That(lost[CallingId.Soldier] / lost[CallingId.Farmer], Is.EqualTo(0.85).Within(0.005));
            Assert.That(dealt[CallingId.Soldier] / dealt[CallingId.Farmer], Is.EqualTo(1.25).Within(0.005));
        }

        [Test]
        public void ShowsForageToTheFarmerAndTellsNobodyElseThatItExists()
        {
            List<GatherSpot> spots = Forage.Build(World.Map);
            Assert.That(spots.Count, Is.GreaterThan(80));
            Assert.That(Forage.Build(World.Map), Is.EqualTo(spots));
            Assert.That(spots.Any(g => World.Map.IsSanctuary(g.X, g.Z)), Is.False);
            GatherSpot spot = spots.First(g => g.Item == ItemId.Yarrow);
            GameServer s = World.Server();
            Bot f = Bot.Join(s, "F", null, CallingId.Farmer), c = Bot.Join(s, "C", null, CallingId.Cook);
            foreach (Bot b in new[] { f, c }) b.Dev("tp", spot.X + 0.8, spot.Z);
            s.Run(0.6);
            EntityState seen = f.Find(e => e.Kind == EntityKind.Gather && e.Name == "yarrow");
            Assert.That(c.Sees(e => e.Id == seen.Id), Is.False);
            c.Send(new InteractMessage(seen.Id)); s.Run(0.2);
            Assert.That(c.Self.Pack[ItemId.Yarrow], Is.EqualTo(0));
            int before = f.Self.Pack[ItemId.Yarrow];
            f.Send(new InteractMessage(seen.Id)); s.Run(0.2);
            Assert.That(f.Self.Pack[ItemId.Yarrow], Is.EqualTo(before + spot.Count + 1));
            f.Send(new GiveMessage(c.Id, ItemId.Yarrow)); s.Run(0.2);
            Assert.That(c.Self.Pack[ItemId.Yarrow], Is.EqualTo(1));
        }

        private static (GameServer Server, Bot Bot) ByAFire(CallingId calling)
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "K", null, calling);
            a.Dev("road", 1240); a.Dev("give wood", 6);
            foreach (string i in new[] { "turnip", "mushroom", "pork", "yarrow" }) a.Dev($"give {i}", 2);
            s.Run(0.3); a.Send(new CampMessage()); s.Run(0.2);
            return (s, a);
        }

        [Test]
        public void LetsOnlyTheCookCookAndOnlyBesideAFire()
        {
            (GameServer fs, Bot f) = ByAFire(CallingId.Farmer);
            f.Send(new CookMessage(RecipeId.Stew)); fs.Run(Hunger.CookTime + 1);
            Assert.That(f.Self.Pack[ItemId.Stew], Is.EqualTo(0));
            (GameServer s, Bot c) = ByAFire(CallingId.Cook);
            foreach (RecipeId r in Names.Recipes.All)
            {
                Recipe recipe = Recipes.Get(r);
                int before = c.Self.Pack[recipe.Makes];
                foreach (KeyValuePair<ItemId, int> need in recipe.Needs) c.Dev($"give {need.Key.Name()}", need.Value);
                s.Run(0.1); c.Send(new CookMessage(r)); s.Run(Hunger.CookTime + 0.5);
                Assert.That(c.Self.Pack[recipe.Makes], Is.EqualTo(before + 2), r.Name());
            }
            c.Dev("road", 1500); s.Run(0.4); c.Send(new CookMessage(RecipeId.Stew)); s.Run(5);
            Assert.That(c.Self.Pack[ItemId.Stew], Is.EqualTo(2));
        }

        [Test]
        public void MakesMealsHoldHungerOffFarLongerThanBread()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "E", null, CallingId.Cook);
            a.Dev("road", 1240); a.Dev("give stew", 1);
            (double Health, double Food) Eat(ItemId item)
            {
                a.Dev("food", 10); s.Player(a).Health = 30; s.Run(1.5);
                a.Send(new UseMessage(item)); s.Run(0.1);
                double health = a.Self.Health;
                s.Run(300);
                return (health, a.Self.Food);
            }
            (double Health, double Food) bread = Eat(ItemId.Bread), stew = Eat(ItemId.Stew);
            Assert.That(stew.Health, Is.GreaterThan(bread.Health + 30));
            Assert.That(stew.Food, Is.GreaterThan(99));
            Assert.That(bread.Food, Is.LessThan(30));
        }

        [Test]
        public void WearsTheHungryDownWithoutKillingThem()
        {
            GameServer s = World.Server(hunts: false);
            Bot a = Bot.Join(s, "H", null, CallingId.Merchant);
            a.Dev("road", 1240); a.Dev("food", 0); s.Run(s.Pace.StarvingLasts + 5);
            Assert.That(a.Self.Body.Hungry);
            Assert.That(a.Self.Health, Is.EqualTo(Hunger.StarveFloor).Within(0.5));
            Assert.That(a.Events.OfType<DeathEvent>(), Is.Empty);
        }

        [Test]
        public void CanFeedTheCookFromTheInnAlone() => Assert.That(Recipes.Get(RecipeId.Stew).Needs.All(n => Shops.Sells(ShopId.Innkeep, CallingId.Cook, n.Key)));

        [Test]
        public void DoesNotTakeFoodThatWouldDoNothing()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "E", null, CallingId.Cook);
            a.Dev("food", 100, 60); s.Player(a).Health = 50; s.Run(0.1);
            int turnips = a.Self.Pack[ItemId.Turnip];
            a.Send(new UseMessage(ItemId.Turnip)); s.Run(0.2);
            Assert.That(a.Self.Pack[ItemId.Turnip], Is.EqualTo(turnips));
            a.Send(new UseMessage(ItemId.Bread)); s.Run(0.2);
            Assert.That(a.Self.Pack[ItemId.Bread], Is.EqualTo(0));
            Assert.That(a.Self.Health, Is.GreaterThan(60));
        }

        [Test]
        public void DoesNotMakeTheAbsentHungry()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "Away");
            ServerPlayer p = s.Player(a);
            p.Sated = 100; a.Close(); s.Run(20);
            Assert.That(p.Sated, Is.EqualTo(100));
        }

        [Test]
        public void SpoilsAPotWhenItsMakingsAreEaten()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "K", null, CallingId.Cook);
            a.Dev("road", 1240); s.Run(0.3); a.Send(new CampMessage()); s.Run(0.2);
            a.Send(new CookMessage(RecipeId.Pottage)); s.Run(1);
            Assert.That(a.Self.Cooking, Is.Not.Null);
            a.Send(new UseMessage(ItemId.Mushroom)); s.Run(Hunger.CookTime + 1);
            Assert.That((a.Self.Pack[ItemId.Pottage], a.Self.Pack[ItemId.Turnip], a.Self.Cooking), Is.EqualTo((0, Callings.Get(CallingId.Cook).Kit[ItemId.Turnip], (double?)null)));
        }

        [Test]
        public void PutsEverythingThatCanBeGatheredOnOpenGround()
        {
            var physics = new PlainPhysics(World.Map);
            List<GatherSpot> forage = Forage.Build(World.Map), spots = forage.Concat(World.Map.Gather).ToList();
            Assert.That(spots.Any(g => physics.IsBlocked(g.X, g.Z, 0)));
            foreach (GatherSpot g in spots)
            {
                GroundPoint q = Forage.OpenGround(physics, g.X, g.Z);
                Assert.That(physics.IsBlocked(q.X, q.Z, 0.35), Is.False);
                Assert.That(q.DistanceTo(g.X, g.Z), Is.LessThan(6.1));
            }
            GatherSpot hidden = forage.First(g => physics.IsBlocked(g.X, g.Z, 0.35));
            GameServer s = World.Server();
            Bot f = Bot.Join(s, "F", null, CallingId.Farmer);
            f.Dev("tp", hidden.X + 3, hidden.Z + 3); s.Run(1);
            List<EntityState> seen = f.Entities.Where(e => e.Kind == EntityKind.Gather).ToList();
            Assert.That(seen, Is.Not.Empty);
            foreach (EntityState e in seen) Assert.That(physics.IsBlocked(e.X, e.Z, 0.3), Is.False);
        }

        [Test]
        public void GivesEveryCallingFoodForTwoDaysAndTheCoinToEatUntilTheAbbey()
        {
            foreach (CallingId id in Names.Callings.All)
            {
                double raw = 80 + Callings.Get(id).Kit.Sum(h => (Items.Get(h.Key).Food?.Filling ?? 0) * h.Value);
                double drain = Pace.Default.HungerDrain * (id == CallingId.Farmer ? Hunger.Farmer : 1), days = (raw - Hunger.Weak) / drain / DayCycle.Default.Length;
                Assert.That(days, Is.GreaterThan(1.9), id.Name());
                // With as much bread as fits, they are at the abbey after three nights by a fire before they grow weak.
                int bread = Items.Capacity(ItemId.Bread, Callings.Get(id)) - Callings.Get(id).Kit[ItemId.Bread];
                double way = World.Map.Terrain.Road.Length / Moving.Travel + 3 * DayCycle.Default.Night;
                Assert.That((raw + bread * Items.Get(ItemId.Bread).Food!.Filling - Hunger.Weak) / drain, Is.GreaterThan(way * 0.95), id.Name());
                Assert.That(Callings.Get(id).Kit[ItemId.Coin], Is.GreaterThanOrEqualTo(bread * Prices.Buy(ItemId.Bread)), id.Name());
            }
        }

        [Test]
        public void PredictsEveryCallingExactlyHungryOrFed()
        {
            foreach (CallingId calling in Names.Callings.All)
            {
                foreach (double food in new[] { 80.0, 5.0 })
                {
                    GameServer s = World.Server();
                    Bot a = Bot.Join(s, "P", null, calling);
                    a.Dev("food", food); s.Run(0.2);
                    var physics = new PlainPhysics(World.Map);
                    Body body = a.Self.Body.Copy();
                    Assert.That(body.Hungry, Is.EqualTo(food < Hunger.Weak));
                    for (int i = 0; i < 120; i++)
                    {
                        var c = new InputCommand(i + 1, 0, -1, 3, i < 40 ? Buttons.Sprint : i % 30 == 0 ? Buttons.Light : i == 70 ? Buttons.Heavy : Buttons.None);
                        PlayerStep.Run(body, c, physics);
                        a.Send(new InputMessage(c)); s.Tick();
                    }
                    s.Run(0.1);
                    Assert.That((a.Self.Body.X, a.Self.Body.Z, a.Self.Body.Stamina), Is.EqualTo((body.X, body.Z, body.Stamina)), calling.Name());
                }
            }
        }
    }
}
