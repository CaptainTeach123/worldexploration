#nullable enable
using System;
using System.Linq;
using static LongNight.Rules.Hour;

namespace LongNight.Rules
{
    // Those who keep shops, and those who live to spend.
    internal sealed partial class Residents
    {
        private System.Collections.Generic.IReadOnlyList<ShopRoom> _rooms = Array.Empty<ShopRoom>();

        /// <summary>
        /// The three whom everybody knows. Their houses, and those of the four who came later, are given out before anybody
        /// else looks for a home.
        /// </summary>
        private void Traders()
        {
            _rooms = ShopRoom.In(_plan.Map);
            // In a world without rooms the three stand before their doors, as they always did.
            if (_rooms.Count == 0)
            {
                Keeper("apothecary", Tagged("Apothecary"), Dawn(0.2), Night(0.62), Pastime.Grind, (int)ShopId.Apothecary);
                Keeper("smith", Home(23.6, -26.85), Dawn(0.1), Night(0.55), Pastime.Hammer, (int)ShopId.Smith);
                Keeper("innkeep", Tagged("Drowned Lantern"), Dawn(0.25), Night(0.78), Pastime.Wipe, (int)ShopId.Innkeep);
                return;
            }
            foreach (ShopRoom r in _rooms) if (!r.IsWorkshop) _homes.Add(DoorOf(r).Number);
            Trader(Known("apothecary"), ShopId.Apothecary, Dawn(0.2), Night(0.62));
            Smith();
            // The tavern is the last to bar its door.
            Trader(Known("innkeep"), ShopId.Innkeep, Dawn(0.25), Night(0.78));
        }

        /// <summary>Everybody who came with the new shops. They stand at the end of the list, so that no number and no face of the others changes.</summary>
        private void Newcomers()
        {
            if (_rooms.Count == 0) return;
            Trader(Keeps("baker", "Marthe the Baker", 70, ShopId.Baker,
                new[] { "Bread, roots, and what the oven spares. Do not squeeze the loaf unless you mean to marry it.", "I still bake for the names on the slate. Somebody has to eat it. Would you?" },
                new[] { "The oven is out. Come at first light, and come before the others." }), ShopId.Baker, Dawn(0.03), Dusk(0.1));
            Trader(Keeps("merchant", "Oswald Reeve", 71, ShopId.Merchant,
                new[] { "Rope, wood, wire. The last honest goods before the gate, and the last honest price.", "Three packs stand there, paid for. If you meet anybody who has lost one, do not tell me how." },
                new[] { "I have locked up. What you forgot to buy, you will learn to do without." }), ShopId.Merchant, Dawn(0.3), Dusk(0.8));
            Trader(Keeps("pawnbroker", "Silas Quill", 72, ShopId.Pawnbroker,
                new[] { "Everything here belonged to somebody who was sure to come back for it.", "I pay fairly. I pay the living what I would have paid the dead." },
                new[] { "Leave it on the step. I will count it in the morning, and you as well." }), ShopId.Pawnbroker, Day(0.1), Night(0.3));
            Trader(Keeps("chandler", "Hedwig Tallow", 73, ShopId.Chandler,
                new[] { "Each light on that shelf is a house. When one goes out I send the boy round to knock.", "Oil burns longer, wax burns truer. In the wood I would take both." },
                new[] { "One candle in the window, all night. If you see it dark, do not stop at my door." }), ShopId.Chandler, Dawn(0.4), Night(0.25));

            Customer("shopper_a", "Townswoman", 74, Home(58.85, 56.2), 0, "Bread first. Then we see what is left to be worried about.", ShopId.Baker, ShopId.Chandler, ShopId.Apothecary);
            Customer("shopper_b", "Townsman", 75, Home(-58.85, 57.3), 1, "He weighs it with his thumb. Everybody knows. Where else would I go?", ShopId.Merchant, ShopId.Baker, ShopId.Pawnbroker);
            Customer("shopper_c", "Weaver", 76, Home(58.85, 47.7), 2, "I sold my loom on Tuesday. Today I bought candles. That is how it goes.", ShopId.Merchant, ShopId.Apothecary, ShopId.Pawnbroker);
            Customer("shopper_d", "Townswoman", 77, Home(-22.9, -32.85, true), 3, "She gives me something to sleep. It works. I wish I knew what I say.", ShopId.Apothecary, ShopId.Baker, ShopId.Chandler);
        }

        private HouseDoor DoorOf(ShopRoom r) => _plan.Houses.First(h => h.House.Id == r.House.Id);
        private ShopRoom RoomOf(ShopId shop) => _rooms.First(r => r.Shop == shop);
        private static PersonInfo Keeps(string id, string name, int look, ShopId shop, string[] day, string[] night) => new PersonInfo(id, name, 0, 0, 0, look, day, night, shop);

        /// <summary>
        /// Lives over the shop, opens it from within and keeps to it all day. What is done there from one minute to the next is
        /// decided in TownFolk.Traders.cs. The stops say only what has to be done, and where somebody stands who is not watched.
        /// </summary>
        private void Trader(PersonInfo who, ShopId shop, Hour opens, Hour closes)
        {
            ShopRoom room = RoomOf(shop);
            HouseDoor home = DoorOf(room);
            GroundPoint latch = room.PointOf(room.Latch), counter = room.PointOf(room.Counter);
            double yaw = room.YawOf(room.Latch);
            _all.Add(new Timetable(who, home, new[]
            {
                At(opens, new Stop(latch, yaw, Pastime.Shutter, 1, Chore.OpenShutters, home.Number), new Stop(latch, yaw, Pastime.Shutter, 1.5, Chore.OpenShop, (int)shop), Post(counter, room.YawOf(room.Counter), Pastime.Trade)),
                new Duty(closes, new[] { new Stop(latch, yaw, Pastime.Shutter, 1.5, Chore.CloseShop, (int)shop), new Stop(latch, yaw, Pastime.Shutter, 1, Chore.CloseShutters, home.Number) }) { MustFinish = true },
                AtHome(new Hour(closes.Part, closes.Share + 0.05)),
            }) { Shop = new ShopRole(room) });
        }

        /// <summary>His workshop has no fourth wall, so he walks in from the street like anybody else, and goes from the anvil to the fire and the bench. Whoever waits at the bench is served first: see TownFolk.Traders.cs.</summary>
        private void Smith()
        {
            ShopRoom forge = RoomOf(ShopId.Smith);
            HouseDoor home = Home(23.6, -26.85);
            GroundPoint In(double x, double z) => Spot(GroundPoint.FromLocal(forge.House.X, forge.House.Z, forge.House.Yaw, x, z).X, GroundPoint.FromLocal(forge.House.X, forge.House.Z, forge.House.Yaw, x, z).Z, 1);
            GroundPoint anvil = In(1.5, -0.9), fire = In(-1.4, -1.7), bench = In(3.9, 2.8), barrel = In(0.4, -2.4);
            double yaw = forge.House.Yaw;
            _all.Add(new Timetable(Known("smith"), home, new[]
            {
                new Duty(Dawn(0.1), new[]
                {
                    new Stop(home.Step, home.Yaw + Math.PI, Pastime.Shutter, 2.5, Chore.OpenShutters, home.Number),
                    new Stop(anvil, yaw, Pastime.Hammer, 1.5, Chore.OpenShop, (int)ShopId.Smith),
                }) { MustFinish = true },
                new Duty(Dawn(0.12), new[]
                {
                    new Stop(anvil, yaw, Pastime.Hammer, 32), new Stop(fire, yaw + Math.PI, Shopwork.Stoke, 14), new Stop(anvil, yaw, Pastime.Hammer, 38), new Stop(barrel, yaw - 0.4, Pastime.Draw, 6), new Stop(bench, yaw, Pastime.Trade, 26),
                }) { Loops = true },
                new Duty(Night(0.55), new[] { new Stop(bench, yaw, Pastime.Pack, 2, Chore.CloseShop, (int)ShopId.Smith), new Stop(home.Step, home.Yaw + Math.PI, Pastime.Shutter, 2, Chore.CloseShutters, home.Number) }) { MustFinish = true },
                AtHome(Night(0.6)),
            }) { Workshop = forge });
        }

        /// <summary>From one shop to the next, with a stop in the square between, and home before the light goes. Three of the four end the day in the tavern.</summary>
        private void Customer(string id, string name, int look, HouseDoor home, int number, string line, params ShopId[] shops)
        {
            Stop Into(ShopId shop, double seconds) { ShopRoom r = RoomOf(shop); return new Stop(r.Outside, r.House.Yaw + Math.PI, Pastime.Look, seconds) { Visit = r }; }
            GroundPoint rest = Spot(-2 + number * 3.2, -8.5 + number % 2 * 2.6);
            var stops = shops.Select(s => Into(s, 3)).ToList();
            stops.Insert(2, new Stop(rest, _random.Range(-3, 3), number % 2 == 0 ? Pastime.Stand : Pastime.Eat, 18));
            PersonInfo who = New(id, name, look, new[] { line, "Coin goes round and round. It is the only thing here that does." }, new[] { "I should have gone home when the bell said so." });
            var duties = new System.Collections.Generic.List<Duty>
            {
                new Duty(Dawn(0.35 + number * 0.14), new[] { new Stop(home.Step, home.Yaw + Math.PI, Pastime.Shutter, 2.5, Chore.OpenShutters, home.Number) }),
                new Duty(Dawn(0.5 + number * 0.14), stops) { Loops = true, Speed = 1.2 },
            };
            if (number < 3) duties.Add(new Duty(Day(0.76 + number * 0.03), new[] { Into(ShopId.Innkeep, 400) }) { Speed = 1.25 });
            // The furthest has a hundred metres to walk, and is behind her door long before the first light.
            Hour bed = number < 3 ? Night(0.36 + number * 0.05) : Dusk(0.05);
            duties.Add(new Duty(bed, new[] { new Stop(home.Step, home.Yaw + Math.PI, Pastime.Shutter, 2, Chore.CloseShutters, home.Number) }) { MustFinish = true, Speed = 1.4 });
            duties.Add(AtHome(new Hour(bed.Part, bed.Share + 0.03)));
            _all.Add(new Timetable(who, home, duties.ToArray()) { Shop = new ShopRole(null) });
        }
    }
}
