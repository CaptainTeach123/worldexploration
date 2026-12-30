using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Interface;
using LongNight.Rules;
using LongNight.Session;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    public class PackTests
    {
        private static SelfState Somebody(CallingId calling, params (ItemId Item, int Count)[] pack)
        {
            var things = new Inventory();
            foreach ((ItemId item, int count) in pack) things[item] = count;
            var body = new Body { Calling = calling, Weapon = Callings.Get(calling).Weapons[0] };
            return new SelfState(1, 0, body, Callings.Get(calling).Weapons, things) { Health = 50, Food = 80 };
        }

        private static List<PackThing> All(PackSheet sheet) => ((Shelf[])Enum.GetValues(typeof(Shelf))).SelectMany(s => sheet[s]).ToList();

        [Test]
        public void EverythingCarriedIsOnThePageOnceWhateverTheOrder()
        {
            SelfState self = Somebody(CallingId.Merchant, Rules.Names.Items.All.Select(i => (i, 1)).ToArray());
            foreach (PackOrder order in (PackOrder[])Enum.GetValues(typeof(PackOrder)))
            {
                List<PackThing> all = All(PackSheet.Of(self, new BeltPlaces(), order));
                Assert.That(all.Where(t => t.Item != null).Select(t => t.Item!.Value), Is.EquivalentTo(Rules.Names.Items.All), order.ToString());
                Assert.That(all.Where(t => t.Weapon != null).Select(t => t.Weapon!.Value), Is.EqualTo(self.Weapons));
                Assert.That(all.Select(t => t.Key), Is.Unique);
            }
        }

        [Test]
        public void OrdersAreWhatTheySay()
        {
            SelfState self = Somebody(CallingId.Cook, (ItemId.Wood, 3), (ItemId.Turnip, 2), (ItemId.Bandage, 1), (ItemId.Stew, 1), (ItemId.Coin, 9), (ItemId.Salt, 1));
            string Names(PackOrder order) => string.Join(" ", All(PackSheet.Of(self, new BeltPlaces(), order)).Where(t => t.Item != null).Select(t => t.Item!.Value.Name()));
            Assert.That(Names(PackOrder.Kind), Is.EqualTo("bandage salt stew turnip coin wood"));
            Assert.That(Names(PackOrder.Found), Is.EqualTo("wood turnip bandage stew coin salt"));
            Assert.That(Names(PackOrder.Name), Is.EqualTo("salt coin wood stew bandage turnip"));
        }

        [Test]
        public void WhatIsGoneLeavesThePageUnlessItIsChosen()
        {
            SelfState self = Somebody(CallingId.Cook, (ItemId.Bread, 0), (ItemId.Stew, 1));
            Assert.That(PackSheet.Of(self, new BeltPlaces()).Find("item-bread"), Is.Null);
            PackThing bread = PackSheet.Of(self, new BeltPlaces(), PackOrder.Kind, "item-bread").Find("item-bread")!;
            Assert.That(bread.Count, Is.Zero);
            Assert.That(PackWords.Room(bread), Does.Contain("none left"));
        }

        [Test]
        public void RoomIsWhatTheServerWouldGive()
        {
            // The server itself is asked how much a merchant can take.
            GameServer server = Worlds.Server();
            var link = new SlowLink(server, 0);
            var map = new WorldMap();
            var session = new ClientSession(link, map, new PlainPhysics(map));
            session.Join("Osric", null, CallingId.Merchant);
            double now = 1;
            void Run(double seconds) { for (double end = now + seconds; now < end; now += Simulation.Step) { link.Tick(); session.Update(now, Simulation.Step); } }
            Run(0.5);
            foreach (ItemId i in Rules.Names.Items.All) session.Send(new DevMessage("give " + i.Name(), 5000));
            session.Send(new DevMessage("trophy hound")); session.Send(new DevMessage("trophy marrow"));
            Run(0.5);
            session.Send(new WearMessage(new[] { TrophyId.MarrowMerchant }));
            Run(0.5);
            SelfState self = session.Snapshot!.Self;
            PackSheet sheet = PackSheet.Of(self, new BeltPlaces());
            foreach (PackThing t in All(sheet).Where(t => t.Item != null)) Assert.That(t.IsFull && t.Room == 0, $"{t.Name} {t.Count} of {t.Most}");
            Assert.That(sheet[Shelf.Worn].Select(t => t.Trophy), Is.EqualTo(new TrophyId?[] { TrophyId.MarrowMerchant }));
            Assert.That(sheet[Shelf.Trophies].Select(t => t.Trophy), Is.EqualTo(new TrophyId?[] { TrophyId.HoundMerchant }));
        }

        [Test]
        public void TheSheetBeginsWithWhatIsInTheHand()
        {
            SelfState self = Somebody(CallingId.Soldier, (ItemId.Bread, 1));
            self.Body.Weapon = WeaponId.Crossbow;
            PackSheet sheet = PackSheet.Of(self, new BeltPlaces());
            Assert.That(sheet.First()!.Weapon, Is.EqualTo(WeaponId.Crossbow));
            Assert.That(sheet.InHand(), Is.SameAs(sheet.First()));
        }

        // --- The belt ---

        [Test]
        public void ANewBeltIsTheOldOne() => Assert.That(new BeltPlaces().Order, Is.EqualTo(Belt.Order));

        [Test]
        public void MovingOnTheBeltLosesNothing()
        {
            var belt = new BeltPlaces();
            int told = 0;
            belt.Changed += () => told++;
            ItemId was = belt[0];
            Assert.That(belt.KeyOf(ItemId.Berries), Is.EqualTo(-1));
            Assert.That(belt.Put(ItemId.Berries, 0));
            Assert.That(belt.KeyOf(ItemId.Berries), Is.Zero);
            Assert.That(belt.KeyOf(was), Is.EqualTo(-1));
            Assert.That(belt.Order, Is.EquivalentTo(Belt.Order));
            // What cannot be used has no place there, and neither has an eleventh key.
            Assert.That(belt.Put(ItemId.Coin, 1), Is.False);
            Assert.That(belt.Put(ItemId.Bread, 10), Is.False);
            Assert.That(belt.Put(ItemId.Berries, 0), Is.False);
            Assert.That(told, Is.EqualTo(1));
        }

        [Test]
        public void TheBeltIsRememberedAndBearsNonsense()
        {
            var belt = new BeltPlaces();
            belt.Put(ItemId.Pork, 3); belt.Put(ItemId.Yarrow, 9);
            var again = new BeltPlaces();
            again.Read(belt.Write());
            Assert.That(again.Order, Is.EqualTo(belt.Order));
            again.Read("salt,salt,nothing,coin,,bread");
            Assert.That(again.Order.Take(2), Is.EqualTo(new[] { ItemId.Salt, ItemId.Bread }));
            Assert.That(again.Order, Is.EquivalentTo(Belt.Order));
            again.Read(null); again.Read("");
            Assert.That(again[0], Is.EqualTo(ItemId.Salt));
        }

        [Test]
        public void TheGamepadGoesAlongTheBeltAsItIsLaid()
        {
            var belt = new BeltPlaces();
            belt.Put(ItemId.Pork, 0);
            var pack = new Inventory { { ItemId.Pork, 1 }, { ItemId.Oil, 1 } };
            int oil = belt.Next(pack, 0, 1);
            Assert.That(belt[oil], Is.EqualTo(ItemId.Oil));
            Assert.That(belt[belt.Next(pack, oil, 1)], Is.EqualTo(ItemId.Pork));
        }

        // --- Words ---

        [Test]
        public void EverythingIsToldInWholeSentencesForEverybody()
        {
            foreach (CallingId who in Rules.Names.Callings.All)
            {
                SelfState self = Somebody(who, Rules.Names.Items.All.Select(i => (i, 1)).ToArray());
                self.Trophies = Trophies.All.Where(t => t.Calling == who).Select(t => new OwnedTrophy(t.Id, 2)).ToList();
                foreach (PackThing t in All(PackSheet.Of(self, new BeltPlaces())))
                {
                    var lines = new List<string>(PackWords.Effects(t, who, Pace.Default)) { PackWords.Tale(t) };
                    Assert.That(lines, Has.Count.GreaterThan(1), t.Name);
                    foreach (string line in lines)
                    {
                        string said = Words.WithKeys(line, a => "T");
                        Assert.That(said, Does.Match("[.!?”]$").And.Not.Contain("{").And.Not.Contain("%"), t.Name);
                    }
                    Assert.That(PackWords.Kind(t), Is.Not.Empty);
                    Assert.That(Icons.Names, Does.Contain(t.Icon));
                }
            }
            foreach (bool pad in new[] { true, false }) Assert.That(Words.WithKeys(PackWords.Help(pad), a => "K"), Does.Not.Contain("{"));
        }

        [Test]
        public void ABandageGivesWhatThePageSays()
        {
            GameServer server = Worlds.Server();
            var link = new SlowLink(server, 0);
            var map = new WorldMap();
            var session = new ClientSession(link, map, new PlainPhysics(map));
            session.Join("Mara", null, CallingId.Soldier);
            double now = 1;
            void Run(double seconds) { for (double end = now + seconds; now < end; now += Simulation.Step) { link.Tick(); session.Update(now, Simulation.Step); } }
            Run(0.5);
            session.Send(new DevMessage("road", 900));
            session.Send(new DevMessage("food", 0));
            Run(40);
            double before = session.Snapshot!.Self.Health;
            Assume.That(before, Is.LessThan(100 - 1));
            session.Send(new UseMessage(ItemId.Bandage));
            Run(0.3);
            Assert.That(session.Snapshot!.Self.Health, Is.EqualTo(Math.Min(100, before + Survival.BandageHeals)).Within(1));
        }

        /// <summary>A server of its own with one player, and a way to let time pass.</summary>
        private static (ClientSession Session, Action<double> Run) Alone(CallingId calling)
        {
            var link = new SlowLink(Worlds.Server(), 0);
            var map = new WorldMap();
            var session = new ClientSession(link, map, new PlainPhysics(map));
            session.Join("Osric", null, calling);
            double now = 1;
            void Run(double seconds) { for (double end = now + seconds; now < end; now += Simulation.Step) { link.Tick(); session.Update(now, Simulation.Step); } }
            Run(0.5);
            return (session, Run);
        }

        private static bool CanUse(PackThing t, SelfState self)
        {
            var deeds = new List<PackDeed>();
            string line = PackDeeds.List(t, self, Array.Empty<PartyMember>(), false, Pace.Default, deeds);
            PackDeed use = deeds.Single(d => d.Name == "use");
            Assert.That(use.IsReady || line.Length > 0, "a dim button needs its reason");
            return use.IsReady;
        }

        [Test]
        public void AButtonIsDimWhenTheServerRefuses()
        {
            foreach (bool well in new[] { true, false })
                foreach (ItemId item in new[] { ItemId.Bandage, ItemId.Oil, ItemId.Bread, ItemId.Yarrow, ItemId.Turnip, ItemId.Mushroom, ItemId.Stew })
                {
                    (ClientSession session, Action<double> run) = Alone(CallingId.Merchant);
                    session.Send(new DevMessage("give " + item.Name(), 2));
                    if (!well) { session.Send(new DevMessage("road", 900)); session.Send(new DevMessage("food", 0)); }
                    run(well ? 0.3 : 40);
                    SelfState self = session.Snapshot!.Self;
                    if (!well) Assume.That(self.Health, Is.LessThan(self.MaxHealth - 1));
                    PackThing t = PackSheet.Of(self, new BeltPlaces()).Find(PackSheet.KeyOf(item))!;
                    bool can = CanUse(t, self);
                    session.Send(new UseMessage(item));
                    run(0.3);
                    Assert.That(session.Snapshot!.Self.Pack[item] < t.Count, Is.EqualTo(can), $"{item} {(well ? "well" : "hurt and hungry")}");
                }
            // A lantern that has burnt down takes oil again.
            SelfState dark = Somebody(CallingId.Cook, (ItemId.Oil, 1));
            PackThing oil = PackSheet.Of(dark, new BeltPlaces()).Find("item-oil")!;
            dark.Oil = 94; Assert.That(CanUse(oil, dark));
            dark.Oil = 95; Assert.That(CanUse(oil, dark), Is.False);
        }

        [Test]
        public void ACampCostsWhatThePageSays()
        {
            foreach (bool worn in new[] { true, false })
            {
                (ClientSession session, Action<double> run) = Alone(CallingId.Cook);
                session.Send(new DevMessage("road", 900));
                session.Send(new DevMessage("give wood", 5));
                if (worn) session.Send(new DevMessage("trophy warden"));
                run(0.5);
                SelfState self = session.Snapshot!.Self;
                int had = self.Pack[ItemId.Wood], costs = Uses.CampWood(self.Worn);
                Assert.That(costs, Is.EqualTo(worn ? 1 : Survival.FireStartWood));
                PackThing wood = PackSheet.Of(self, new BeltPlaces()).Find("item-wood")!;
                Assert.That(PackWords.Effects(wood, CallingId.Cook, Pace.Default, self.Worn)[0], Does.Contain(worn ? "one piece makes a camp" : "3 pieces make a camp"));
                wood.Count = costs; Assert.That(CanUse(wood, self));
                if (costs > 1) { wood.Count = costs - 1; Assert.That(CanUse(wood, self), Is.False); }
                session.Send(new CampMessage());
                run(0.5);
                Assert.That(session.Snapshot!.Self.Pack[ItemId.Wood], Is.EqualTo(had - costs));
            }
        }

        [Test]
        public void ThePageSaysWhatTradersPay()
        {
            foreach (CallingId who in Rules.Names.Callings.All)
                foreach (ItemId item in Rules.Names.Items.All.Where(i => i != ItemId.Coin))
                {
                    string said = PackWords.Worth(item, who);
                    Assert.That(PackWords.Effects(new PackThing("x", Shelf.Goods, "seal", "x") { Item = item, Most = 9 }, who, Pace.Default).Contains(said) || (item == ItemId.Yarrow && who == CallingId.Professor));
                    int[] numbers = System.Text.RegularExpressions.Regex.Matches(said, "[0-9]+").Select(m => int.Parse(m.Value)).ToArray();
                    Assert.That(numbers[0], Is.EqualTo(Items.Get(item).Price));
                    foreach (ShopId shop in (ShopId[])Enum.GetValues(typeof(ShopId)))
                    {
                        int pays = Prices.Sell(item, who, shop), told = numbers.Length == 1 ? 0 : numbers.Length == 2 ? numbers[1] : shop == ShopId.Abbey ? numbers[2] : numbers[1];
                        Assert.That(told, Is.EqualTo(pays), $"{who} {item} {shop}: {said}");
                    }
                }
        }

        [Test]
        public void EverythingThatHealsIsSaidToHealSlowlyInAFight()
        {
            foreach (ItemId item in Rules.Names.Items.All)
            {
                bool heals = item == ItemId.Bandage || Items.Get(item).Food?.Heal > 0;
                Assert.That(PackWords.Effects(new PackThing("x", Shelf.Food, "seal", "x") { Item = item, Most = 9 }, CallingId.Farmer, Pace.Default).Any(l => l.Contains("slowly")), Is.EqualTo(heals), item.ToString());
            }
        }

        [Test]
        public void WithThreeTrophiesWornTheLineNamesTheOneThatComesOff()
        {
            SelfState self = Somebody(CallingId.Cook);
            TrophyId[] mine = Trophies.All.Where(t => t.Calling == CallingId.Cook).Select(t => t.Id).Take(4).ToArray();
            self.Trophies = mine.Select(t => new OwnedTrophy(t, 1)).ToList();
            self.Worn = mine.Take(3).ToList();
            var deeds = new List<PackDeed>();
            string line = PackDeeds.List(PackSheet.Of(self, new BeltPlaces())[Shelf.Trophies].Single(), self, Array.Empty<PartyMember>(), false, Pace.Default, deeds);
            Assert.That(deeds.Single().Text, Is.EqualTo("Wear"));
            TrophyId off = self.Worn.Except(Words.Wear(self.Worn, mine[3])).Single();
            Assert.That(line, Does.StartWith(Trophies.Get(off).Name));
        }

        [TestCase(8, "8 seconds"), TestCase(90, "1 and a half minutes"), TestCase(240, "4 minutes"), TestCase(700, "11 and a half minutes")]
        public void TimeIsSaidAsPeopleSayIt(double seconds, string said) => Assert.That(PackWords.Time(seconds), Is.EqualTo(said));

        // --- Arms ---

        [Test]
        public void TheDotsTellTheFiveWeaponsApart()
        {
            int[] Of(WeaponId w) => Arsenal.Dots(Weapons.Get(w));
            foreach (WeaponId w in Rules.Names.Weapons.All) { Assert.That(Of(w), Has.All.InRange(1, Arsenal.Most)); Assert.That(Of(w).Length, Is.EqualTo(Arsenal.Rows.Length)); }
            Assert.That(Rules.Names.Weapons.All.Select(w => string.Join("", Of(w))), Is.Unique);
            // Never the other way round from the numbers behind them.
            foreach (WeaponId a in Rules.Names.Weapons.All)
                foreach (WeaponId b in Rules.Names.Weapons.All)
                {
                    Weapon p = Weapons.Get(a), q = Weapons.Get(b);
                    if (p.Light.Damage > q.Light.Damage) Assert.That(Of(a)[0], Is.GreaterThanOrEqualTo(Of(b)[0]));
                    if (p.Light.Length < q.Light.Length) Assert.That(Of(a)[1], Is.GreaterThanOrEqualTo(Of(b)[1]));
                    if (p.Light.Reach > q.Light.Reach) Assert.That(Of(a)[2], Is.GreaterThanOrEqualTo(Of(b)[2]));
                    if (p.BlockThrough < q.BlockThrough) Assert.That(Of(a)[3], Is.GreaterThanOrEqualTo(Of(b)[3]));
                }
            Assert.That(Arsenal.Dots(Weapons.Get(WeaponId.Sword), 1.36)[0], Is.GreaterThan(Of(WeaponId.Sword)[0]));
        }

        [Test]
        public void ThePackIsOnI()
        {
            Assert.That(Bindings.Get(PlayAction.Pack).Keyboard, Is.EqualTo("<Keyboard>/i"));
            Assert.That(Bindings.Get(PlayAction.Pack).Gamepad, Is.Not.Null);
        }
    }
}
