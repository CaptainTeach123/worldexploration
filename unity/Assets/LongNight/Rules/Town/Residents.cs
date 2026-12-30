#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using static LongNight.Rules.Hour;

namespace LongNight.Rules
{
    /// <summary>
    /// Everybody who lives in Gravehaven, with their home, their trade and their day. The thirty-one of the browser
    /// version (<see cref="People"/>) come first and keep their names, faces and words. After them come those whom the
    /// city needs to live: sweepers, water carriers, a second watch at the gate, a gravedigger, a preacher and children.
    /// </summary>
    internal sealed partial class Residents
    {
        private readonly TownPlan _plan;
        private readonly IReadOnlyList<PersonInfo> _folk;
        private readonly List<Timetable> _all = new List<Timetable>();
        private readonly Rng _random = new Rng(4711);
        private readonly HashSet<int> _homes = new HashSet<int>();

        public Residents(WorldMap map, TownPlan plan)
        {
            _plan = plan;
            _folk = People.In(map);
            Notables();
            Lamplighters();
            StallKeepers();
            Carters();
            Townsfolk();
            Workers();
            Children();
            Days(map);
            // In the order of the list, so that numbers and faces stay with their people.
            var order = _folk.Select(p => p.Id).ToList();
            foreach (Timetable t in _all) if (!order.Contains(t.Who.Id)) order.Add(t.Who.Id);
            Timetables = order.Select(id => _all.Single(t => t.Who.Id == id)).ToArray();
        }

        public IReadOnlyList<Timetable> Timetables { get; }

        // --- Those whom everybody knows ---

        private void Notables()
        {
            const double north = Math.PI;
            // The captain has work for the player at any hour of the day, so she keeps to her place.
            Keeper("warden_captain", Tagged("Guild"), Dawn(0.15), Night(0.45), Pastime.Guard, -1);
            Keeper("apothecary", Tagged("Apothecary"), Dawn(0.2), Night(0.62), Pastime.Grind, (int)ShopId.Apothecary);
            Keeper("smith", Home(23.6, -26.85), Dawn(0.1), Night(0.55), Pastime.Hammer, (int)ShopId.Smith);
            // The tavern is the last to bar its door.
            Keeper("innkeep", Tagged("Drowned Lantern"), Dawn(0.25), Night(0.78), Pastime.Wipe, (int)ShopId.Innkeep);

            // Two watches at the gate. Nobody leaves before the next has come.
            GroundPoint west = Place("guard_w"), eastPost = Place("guard_e");
            PersonInfo w = Known("guard_w"), e = Known("guard_e");
            Watch(w, Home(-4.25, -103.2), west, north, Dawn(0.1), Dusk(0.25));
            Watch(e, Home(4.25, -105.5), eastPost, north, Dawn(0.2), Dusk(0.4));
            Watch(Other("guard_w_night", "Gate Warden", 6, w), Home(-4.25, -94.9), west, north, Dusk(0.2), Dawn(0.25));
            Watch(Other("guard_e_night", "Gate Warden", 5, e), Home(4.25, -94.3), eastPost, north, Dusk(0.35), Dawn(0.35));

            // The canon keeps the lamp in the cathedral, and sleeps beside it as far as anybody knows.
            GroundPoint porch = Place("priest"), altar = Spot(2.4, 71), nave = Spot(-1.5, 52);
            Add(Known("priest"), null,
                At(Dawn(0.2), Post(porch, north, Pastime.Pray)),
                At(Day(0.45), Post(altar, 0, Pastime.Pray)),
                At(Day(0.6), Post(porch, north, Pastime.Pray)),
                At(Night(0.12), new Stop(nave, 0, Pastime.Pray, 20), new Stop(altar, 0, Pastime.Pray, 60)));

            // The abbey keeps its own hours and is too small for a timetable. See TownFolk.
            Add(Known("prior"), null); Add(Known("monk"), null);
        }

        private void Keeper(string id, HouseDoor home, Hour opens, Hour closes, string act, int shop)
        {
            PersonInfo who = Known(id);
            GroundPoint post = Place(id);
            var stops = new List<Stop>();
            if (shop >= 0) stops.Add(new Stop(home.Step, home.Yaw + Math.PI, Pastime.Shutter, 2.5, Chore.OpenShutters, home.Number));
            stops.Add(new Stop(post, who.Yaw, act, shop >= 0 ? 1.5 : 60, shop >= 0 ? Chore.OpenShop : Chore.None, shop));
            stops.Add(Post(post, who.Yaw, act));
            var leave = shop < 0 ? new List<Stop>() : new List<Stop> { new Stop(post, who.Yaw, Pastime.Pack, 2, Chore.CloseShop, shop), new Stop(home.Step, home.Yaw + Math.PI, Pastime.Shutter, 2, Chore.CloseShutters, home.Number) };
            if (leave.Count > 0) Add(who, home, new Duty(opens, stops), new Duty(closes, leave) { MustFinish = true }, AtHome(new Hour(closes.Part, closes.Share + 0.05)));
            else Add(who, home, new Duty(opens, stops), AtHome(closes));
        }

        private void Watch(PersonInfo who, HouseDoor home, GroundPoint post, double yaw, Hour from, Hour to) =>
            Add(who, home, new Duty(from, new[] { new Stop(post, yaw, Pastime.Guard, 34 + _random.Range(0, 14)), new Stop(post, yaw, Pastime.Look, 8.5), new Stop(post, yaw, Pastime.Guard, 26), new Stop(post, yaw, Pastime.Stamp, 4.8) }) { AwaitsRelief = true, Loops = true, Prop = TownProp.Halberd }, AtHome(to));

        // --- Light ---

        /// <summary>Four lamplighters share the lamps. Each walks a round in order: once with fire, and once with a cap to put them out.</summary>
        private void Lamplighters()
        {
            StreetLamp[] main = Round(l => Math.Abs(l.Lamp.X) < 5 && l.Lamp.Z < -27, l => l.Lamp.Z);
            StreetLamp[] square = Order(Lamps(l => Math.Abs(l.Lamp.X) < 22 && l.Lamp.Z > -27 && l.Lamp.Z < 20), (21, -23), (8, -12), (-8, -12), (-21, -23), (-21, 17), (-8, 7), (8, 7), (21, 17));
            StreetLamp[] east = Round(l => l.Lamp.X > 25 && l.Lamp.Z < 20, l => -l.Lamp.X).Concat(Round(l => l.Lamp.X > 25 && l.Lamp.Z > 20, l => l.Lamp.Z)).ToArray();
            StreetLamp[] west = Round(l => l.Lamp.X < -25 && l.Lamp.Z < 20, l => l.Lamp.X).Concat(Round(l => l.Lamp.X < -25 && l.Lamp.Z > 20, l => l.Lamp.Z)).ToArray();
            Lamplighter("folk4", Home(4.25, -87.6), main);
            Lamplighter("folk14", Home(4.25, -37.4), square);
            Lamplighter("folk9", Home(94.4, -5.85), east);
            Lamplighter("folk19", Home(-94.96, -5.85), west);
        }

        private void Lamplighter(string id, HouseDoor home, StreetLamp[] round)
        {
            Stop[] Each(string act, Chore chore, double seconds) => round.Select(l => new Stop(l.Stand, Towards(l.Stand, l.Lamp), act, seconds, chore, Array.IndexOf(_plan.Lamps.ToArray(), l))).ToArray();
            // By day they trim wicks and stand about like anybody else.
            GroundPoint idle = Spot(home.Step.X * 0.93, home.Step.Z + (Math.Abs(home.Yaw) < 1 ? 1.4 : 3), 1);
            Add(Known(id), home,
                AtHome(Day(0.12)),
                At(Day(0.45), new Stop(idle, _random.Range(-3, 3), Pastime.Stand, 40), new Stop(round[0].Stand, Towards(round[0].Stand, round[0].Lamp), Pastime.Look, 12)).With(d => d.Loops = true),
                new Duty(Day(0.93), Each(Pastime.Light, Chore.LightLamp, 1.7)) { MustFinish = true, Speed = 1.55, Prop = TownProp.Pole },
                AtHome(Dusk(0.95)),
                new Duty(Night(0.86), Each(Pastime.Douse, Chore.DouseLamp, 1.1)) { MustFinish = true, Speed = 1.55, Prop = TownProp.Pole });
        }

        private IEnumerable<StreetLamp> Lamps(Func<StreetLamp, bool> which) => _plan.Lamps.Where(which);
        private StreetLamp[] Round(Func<StreetLamp, bool> which, Func<StreetLamp, double> by) => Lamps(which).OrderBy(by).ToArray();
        private static StreetLamp[] Order(IEnumerable<StreetLamp> lamps, params (double X, double Z)[] order)
        {
            StreetLamp[] all = lamps.ToArray();
            return order.Select(o => all.OrderBy(l => GameMath.Distance(l.Lamp.X, l.Lamp.Z, o.X, o.Z)).First()).ToArray();
        }

        // --- The market ---

        private void StallKeepers()
        {
            string[] who = { "folk1", "folk3", "folk6", "folk8", "folk11", "folk13", "folk16", "folk18" };
            (double X, double Z)[] homes = { (-22.7, -26.85), (-45.7, -5.85), (-51.6, -0.15), (45, -0.15), (4.25, -45.8), (-30.4, -32.85), (31.7, -32.85), (4.25, -54.6) };
            for (int i = 0; i < _plan.Stalls.Count; i++)
            {
                MarketStall s = _plan.Stalls[i];
                HouseDoor home = Home(homes[i].X, homes[i].Z);
                double yaw = s.Stall.Yaw, late = i * 0.012;
                GroundPoint noon = Spot(s.Behind.X * 0.8 + 1, s.Behind.Z * 0.8 + 2);
                Add(Known(who[i]), home,
                    new Duty(Dawn(0.2 + i * 0.04), new List<Stop>
                    {
                        new Stop(home.Step, home.Yaw + Math.PI, Pastime.Shutter, 2.5, Chore.OpenShutters, home.Number) { Prop = TownProp.Basket },
                        new Stop(s.Behind, yaw, Pastime.Unpack, 9, Chore.SetUpStall, i) { Prop = TownProp.Basket },
                    }.Concat(Selling(s, yaw, i)).ToArray()),
                    At(Day(0.48 + late), new Stop(noon, _random.Range(-3, 3), Pastime.Eat, 30) { Prop = TownProp.Bread }).With(d => d.Prop = TownProp.Bread),
                    At(Day(0.56 + late), Selling(s, yaw, i + 3).ToArray()),
                    new Duty(Day(0.92 + late * 0.5), new[]
                    {
                        new Stop(s.Behind, yaw, Pastime.Pack, 8, Chore.PackStall, i),
                        new Stop(home.Step, home.Yaw + Math.PI, Pastime.Shutter, 2, Chore.CloseShutters, home.Number) { Prop = TownProp.Basket },
                    }) { MustFinish = true, Speed = 1.35 },
                    AtHome(Dusk(0.3)));
            }
        }

        private void Carters()
        {
            GroundPoint street = Spot(-1.6, -31.5), smithy = Spot(18.5, -16.5), gate = Spot(1.4, -103), tavern = Spot(-23.2, -21), stack = Spot(24, -20.5), alley = Spot(-24, -4.5);
            Carter("folk2", Home(-4.25, -80.95), TownProp.Barrel, (gate, Pastime.Load, 9), (tavern, Pastime.Pour, 7));
            Carter("folk7", Home(4.25, -79), TownProp.Crate, (street, Pastime.Load, 7), (alley, Pastime.Unpack, 8), (_plan.Stalls[2].Before, Pastime.Buy, 8));
            Carter("folk12", Home(43.1, -32.85), TownProp.Crate, (smithy, Pastime.Load, 6), (stack, Pastime.Unpack, 8));
            Carter("folk17", Home(-38.7, -32.85), TownProp.Barrel, (tavern, Pastime.Load, 8), (street, Pastime.Unpack, 7), (smithy, Pastime.Load, 7));
        }

        private int _drinkers;

        private void Carter(string id, HouseDoor home, string load, params (GroundPoint At, string Act, double Seconds)[] round)
        {
            // Laden one way, and empty-handed back to where they load.
            Stop[] stops = round.SelectMany((r, i) =>
            {
                double yaw = _random.Range(-3, 3);
                var works = new Stop(r.At, yaw, r.Act, r.Seconds) { Prop = i > 0 ? load : "" };
                // A back has to be straightened before the next load.
                return i == 0 ? new[] { new Stop(r.At, yaw + 0.9, _drinkers % 2 == 0 ? Pastime.Stretch : Pastime.RubHands, 7) { Prop = "" }, works } : new[] { works };
            }).ToArray();
            double a = _drinkers++ * GameMath.Tau / 4;
            GroundPoint mug = Spot(-20.6 + StableMath.Sin(a) * 1.3, -14.8 + StableMath.Cos(a) * 1.3, 1);
            Add(Known(id), home,
                new Duty(Dawn(0.7 + _drinkers * 0.07), stops) { Loops = true, Speed = 1.2 },
                At(Day(0.86), new Stop(mug, a + Math.PI, Pastime.Drink, 400) { Prop = TownProp.Mug }),
                AtHome(Dusk(0.38 + _drinkers * 0.05)).With(d => d.Speed = 1.4));
        }

        private void Townsfolk()
        {
            GroundPoint here = Spot(4.6, -9.4, 1), there = Spot(6, -10.2, 1), board = Spot(-11.9, -10.5, 1), fountain = Spot(-3.8, 1.4), corner = Spot(5.6, 1.2), brazier = Spot(18.9, 2.3, 1), other = Spot(19, 0.2, 1);
            GroundPoint pew = Spot(-1.8, 60), aisle = Spot(1.8, 63), graveA = Spot(34, 47), graveB = Spot(43.5, 57), graveC = Spot(30.5, 58);
            IReadOnlyList<MarketStall> s = _plan.Stalls;
            Stop Buys(int i, double seconds) => new Stop(s[i].Before, s[i].Stall.Yaw + Math.PI, Pastime.Buy, seconds);
            Stop Look(GroundPoint p, string act, double seconds, double yaw) => new Stop(p, yaw, act, seconds);

            // Two who have disagreed since before the sickness, every morning at the fountain.
            Citizen("folk0", Home(-53.7, -32.85), Dusk(0.1),
                At(Dawn(0.8), Buys(0, 14), Look(board, Pastime.Read, 16, 0.8), Buys(3, 10)).With(d => d.Loops = true),
                At(Day(0.3), Look(here, Pastime.Argue, 400, Towards(here, there))),
                At(Day(0.42), Look(pew, Pastime.Pray, 35, 0), Buys(5, 12), Look(fountain, Pastime.Stand, 20, 2.4)).With(d => d.Loops = true),
                At(Day(0.88), Look(corner, Pastime.Talk, 400, -1.5)));
            Citizen("folk5", Home(-48.4, -32.85), Dusk(0.18),
                At(Dawn(0.95), Look(brazier, Pastime.Warm, 24, -2.2), Buys(7, 12)).With(d => d.Loops = true),
                At(Day(0.29), Look(there, Pastime.Argue, 400, Towards(there, here))),
                At(Day(0.43), Buys(1, 14), Look(board, Pastime.Read, 14, 0.8), Look(fountain, Pastime.Stand, 25, 2.4)).With(d => d.Loops = true));
            Citizen("folk10", Home(57.7, -32.85), Dusk(0.05),
                At(Day(0.06), Buys(4, 12), Buys(6, 10), Look(other, Pastime.Warm, 26, 0.9), Buys(2, 14)).With(d => { d.Loops = true; d.Prop = TownProp.Basket; }));
            Citizen("folk15", Home(76, -5.85), Dusk(0.3),
                At(Day(0.02), Look(brazier, Pastime.Warm, 30, -2.2), Look(board, Pastime.Read, 18, 0.8), Look(aisle, Pastime.Pray, 40, 0), Buys(7, 9)).With(d => d.Loops = true));
            Citizen("folk20", Home(48.8, -32.85), Dusk(0.22),
                At(Day(0.1), Look(aisle, Pastime.Pray, 45, 0), Buys(3, 12), Look(corner, Pastime.Stand, 25, -2)).With(d => d.Loops = true));
            // She has three graves to see to, and buys flowers for them first.
            Citizen("folk21", Home(58.85, 40.4), Dusk(0.12),
                At(Day(0.04), Buys(6, 10), Look(graveA, Pastime.Mourn, 45, 3), Look(graveB, Pastime.Mourn, 35, 3), Look(graveC, Pastime.Mourn, 40, 3), Look(pew, Pastime.Pray, 30, 0)).With(d => { d.Loops = true; d.Prop = TownProp.Flowers; d.Speed = 0.95; }));
        }

        private void Citizen(string id, HouseDoor home, Hour bed, params Duty[] duties)
        {
            var all = new List<Duty>(duties);
            Duty first = all[0];
            // Shutters are the first thing of the day.
            all[0] = new Duty(first.From, new[] { new Stop(home.Step, home.Yaw + Math.PI, Pastime.Shutter, 2.5, Chore.OpenShutters, home.Number) });
            Hour then = new Hour(first.From.Part, first.From.Share + (first.From.Part == DayPart.Dawn ? 0.12 : 0.02));
            all.Insert(1, new Duty(then, first.Stops) { Loops = first.Loops, Speed = first.Speed, Prop = first.Prop });
            // Everybody goes home in their own way, and does one last thing before the door.
            (string last, double seconds, double yaw, double speed) = id == "folk0" ? (Pastime.Look, 6, home.Yaw, 1.4) : id == "folk5" ? (Pastime.Peer, 3, home.Yaw, 2.3) : id == "folk10" ? (Pastime.CallOut, 6, home.Yaw, 1.45) : id == "folk15" ? (Pastime.Cross, 5.6, home.Yaw, 1.25) : id == "folk20" ? (Pastime.Knock, 5.2, home.Yaw + Math.PI, 1.6) : (Pastime.Mourn, 7, home.Yaw, 1.1);
            all.Add(new Duty(bed, new[] { new Stop(home.Step, home.Yaw + Math.PI, Pastime.Shutter, 2, Chore.CloseShutters, home.Number), new Stop(home.Step, yaw, last, seconds) }) { MustFinish = true, Speed = speed });
            all.Add(AtHome(new Hour(bed.Part, bed.Share + 0.02)));
            Add(Known(id), home, all.ToArray());
        }

        // --- New roles ---

        private void Workers()
        {
            Sweeper("sweeper_a", "Street sweeper", 42, Home(-4.25, -54.4), 1, new[] { (2.2, -101.0), (-1.6, -93), (1.8, -84), (-2, -72), (1.5, -65), (-1.2, -55), (1.6, -46), (-0.8, -37) });
            Sweeper("sweeper_b", "Street sweeper", 43, Home(-55.6, -5.85), 0, new[] { (-34.0, -3.0), (-19, -6), (-12, 2.5), (-3, 9.5), (4, 17), (12, 1.5), (10, -17), (-1, -16), (-13, -22) });

            WaterCarrier("water_a", "Water carrier", 46, Home(23.6, -26.85, true), (13.3, -20.2), 1.6, 41, 44, 57, 19, 16);
            WaterCarrier("water_b", "Water carrier", 47, Home(-58.85, 40.5), (-42.3, 33.6), -1.6, 74, 72, 26, 34, 24);

            GroundPoint notice = Spot(-9.3, -16.4), steps = Spot(3.6, 15.6);
            string[] sermon =
            {
                "You ask why the sun hurries. Would you stay, in its place?", "Bar the door, and then ask what the door was keeping in.",
                "Nine carts went out of this gate on Sunday. Count what came back, and then count the drivers.", "Light your lamp. Not to see by. To be seen by the right things.",
                "The wood signed its name under ours. Read the small hand at the foot of the page!",
            };
            Add(New("preacher", "Brother Osric", 50, new[] { "I say the same thing every day. One day somebody will have listened.", "They laughed, the first year. Look round you. Who is laughing?" }, new[] { "Go in, go in. God will still be there in the morning. I cannot promise the same of you." }),
                Home(13.5, 98.85),
                At(Day(0.12), Post(steps, Math.PI, Pastime.Preach, sermon)).With(d => d.Prop = TownProp.Book),
                At(Day(0.5), new Stop(Spot(-2, 66), 0, Pastime.Pray, 400)).With(d => d.Prop = TownProp.Book),
                At(Day(0.66), Post(notice, 0.6, Pastime.Preach, sermon)).With(d => d.Prop = TownProp.Book),
                AtHome(Dusk(0.15)));

            // Before dawn the cart goes from door to door. By day there is digging.
            GroundPoint pit = Spot(39.6, -57.5, 2), grave = Spot(52, 40.5);
            // The cart stays beside the pit when nobody pulls it. It does not fit through his door.
            GroundPoint yard = Spot(41, -55.5, 2);
            string[] cry = { "Bring them out.", "Any from this house?", "Gently. She was somebody’s." };
            Stop Door(double x, double z) => new Stop(Spot(x, z, 2), x > 0 ? 1.57 : -1.57, Pastime.Load, 5) { Calls = cry };
            Add(New("gravedigger", "Hob, the gravedigger", 52, new[] { "Six feet. I do not cut corners, whatever they tell you. Corners are how they get out.", "You will want to know if I am paid by the head. I am not. I would be a rich man." }, new[] { "Do not look in the cart. You would only start counting." }),
                Home(31.7, -32.85, true),
                At(Day(0.12), Digs(pit, 2.6)).With(d => { d.Prop = TownProp.Shovel; d.Loops = true; }),
                AtHome(Day(0.4)),
                At(Day(0.62), Digs(grave, 3)).With(d => { d.Prop = TownProp.Shovel; d.Loops = true; }),
                AtHome(Dusk(0.1)),
                new Duty(Night(0.62), new[] { new Stop(yard, 2.8, Pastime.Load, 3) { Prop = "" }, Door(1.2, -45), Door(-1.2, -70.4), Door(1, -88), Door(-1, -80), Door(1, -54.6), new Stop(yard, 2.8, Pastime.Unpack, 12) }) { MustFinish = true, Prop = TownProp.Handcart, Speed = 1.05 });

            string[] hours = { "The gate is down, and the lamps are lit. Sleep if you can.", "All quiet by the wall. Quiet is not the same as well.", "Third bell, and nothing on the road that we would let in.", "Stay behind your doors. Whatever it says its name is." };
            Watchman("watch_a", 5, Home(-4.25, -89), hours, (0, -104), (-1.5, -76), (1.5, -52), (0, -24), (-14, -5), (-40, -3), (-66, -3), (-40, -3), (13, 10), (1.5, -40));
            Watchman("watch_b", 6, Home(-4.25, -39.6), hours, (14, -8), (42, -3), (70, -3), (90, -3), (52, -3), (24, 24), (22, 40), (24, 78), (-24, 80), (-26, 44), (-24, 24), (0, 10));
        }

        private void Sweeper(string id, string name, int look, HouseDoor home, int first, (double X, double Z)[] places)
        {
            // Between two places they lean on the broom, cough, or look at what they have swept.
            string[] rests = { Pastime.Cough, Pastime.Look, Pastime.Stamp, Pastime.Yawn };
            Stop[] stops = places.SelectMany((p, i) =>
            {
                GroundPoint at = Spot(p.X, p.Z);
                double yaw = _random.Range(-3, 3);
                var sweeps = new Stop(at, yaw, Pastime.Sweep, _random.Range(10, 17));
                return i % 2 == first ? new[] { sweeps, new Stop(at, yaw + 1.3, rests[i / 2 % rests.Length], 6.5) } : new[] { sweeps };
            }).ToArray();
            Add(New(id, name, look, new[] { "Ash, mostly. You learn not to ask whose.", "I sweep it to the gutter, and in the morning it has come back. I have stopped mentioning it." }, new[] { "I should be indoors. So should you." }), home,
                new Duty(Dawn(0.15 + first * 0.2), stops) { Loops = true, Prop = TownProp.Broom, Speed = 1 }, AtHome(Day(0.94)));
        }

        private void WaterCarrier(string id, string name, int look, HouseDoor home, (double X, double Z) well, double yaw, params int[] doors)
        {
            GroundPoint draw = Spot(well.X, well.Z, 1);
            var stops = new List<Stop>();
            foreach (int d in doors)
            {
                HouseDoor house = _plan.Houses[d];
                stops.Add(new Stop(draw, yaw, Pastime.Draw, 7) { Prop = TownProp.Buckets });
                GroundPoint at = GroundPoint.FromLocal(house.Step.X, house.Step.Z, house.Yaw, 0.7, 0.5);
                stops.Add(new Stop(Spot(at.X, at.Z, 1), house.Yaw + Math.PI, Pastime.Pour, 5) { Prop = TownProp.Buckets });
            }
            Add(New(id, name, look, new[] { "Boil it. Twice. I would not carry it if I had to drink it.", "The well has got deeper. No, the rope is the same." }, new[] { "No more tonight. Things look up at you out of a well, at night." }), home,
                new Duty(Dawn(0.35), stops) { Loops = true, Prop = TownProp.Buckets, Speed = 1 }, AtHome(Day(0.96)));
        }

        private void Watchman(string id, int look, HouseDoor home, string[] calls, params (double X, double Z)[] places)
        {
            var stops = new List<Stop>();
            for (int i = 0; i < places.Length; i++) stops.Add(new Stop(Spot(places[i].X, places[i].Z), _random.Range(-3, 3), Pastime.Look, 4) { Calls = i % 3 == 0 ? calls : null });
            Add(New(id, "Night watch", look, new[] { "I sleep by day. Say what you want and let me get back to it." }, new[] { "You are out late. Walk under the lamps, and if one is dark, walk round.", "I count the lamps, all night. If the number comes out higher than it should, I go and stand by the gate." }), home,
                new Duty(Dusk(0.55), stops) { Loops = true, Prop = TownProp.WatchLight, Speed = 1.1 }, AtHome(Dawn(0.3)));
        }

        private static Stop[] Digs(GroundPoint at, double yaw) => new[] { new Stop(at, yaw, Pastime.Dig, 24), new Stop(at, yaw + 0.5, Pastime.Look, 8.5), new Stop(at, yaw, Pastime.Dig, 17), new Stop(at, yaw + 2, Pastime.Cough, 6.5) };

        /// <summary>One runs, another counts, a third looks round a corner, and all of them are dead at least once.</summary>
        private static readonly (string Act, double Seconds)[] Games = { (Pastime.Look, 1.5), (Pastime.Peer, 5), (Pastime.Play, 9), (Pastime.Point, 2.6), (Pastime.CallOut, 5), (Pastime.Play, 7.5), (Pastime.Jeer, 4), (Pastime.Look, 1.2), (Pastime.Weep, 4), (Pastime.Play, 6) };

        /// <summary>They play where they can be seen, and are all indoors before the light begins to go.</summary>
        private void Children()
        {
            (string Id, string Name, int Look, double X, double Z, string Line)[] all =
            {
                ("child_a", "Wren", 60, 53.5, -0.15, "We are playing Warden. You have to stand quite still, and then somebody is dead."),
                ("child_b", "Little Aldous", 65, 60.1, -0.15, "My brother went with the carts. He is bringing me a horse."),
                ("child_c", "Pim", 62, -59.5, -0.15, "I can count to eleven. That is how many there were."),
                ("child_d", "Mette", 63, -68.5, -0.15, "There is a man who stands outside our window. Mother says there is no man, and she says it very quickly."),
            };
            GroundPoint[] ring = { Spot(3.6, 3.6), Spot(8, -1), Spot(4, -13.6), Spot(-5.6, -13), Spot(-9, -4.5), Spot(-5, 4), Spot(11.5, -9), Spot(-1, 6.5) };
            for (int i = 0; i < all.Length; i++)
            {
                var stops = new List<Stop>();
                // Each runs the same ring from another place, so that they are always after one another.
                for (int k = 0; k < ring.Length; k++) stops.Add(new Stop(Spot(ring[(k + i * 2) % ring.Length].X, ring[(k + i * 2) % ring.Length].Z), _random.Range(-3, 3), Games[(k + i * 3) % Games.Length].Act, Games[(k + i * 3) % Games.Length].Seconds));
                PersonInfo who = New(all[i].Id, all[i].Name, all[i].Look, new[] { all[i].Line, "You smell of outside." }, new[] { "I am not supposed to open the door." });
                who.IsChild = true;
                Add(who, Home(all[i].X, all[i].Z), new Duty(Day(0.1 + i * 0.02), stops) { Loops = true, Speed = 2.1, Prop = i == 0 ? TownProp.Hoop : null }, new Duty(Day(0.77 + i * 0.01), Array.Empty<Stop>()) { Speed = 1.9 });
            }
        }

        // --- Helpers ---

        private void Add(PersonInfo who, HouseDoor? home, params Duty[] duties) => _all.Add(new Timetable(who, home, duties));
        private PersonInfo Known(string id) => _folk.First(p => p.Id == id);
        private GroundPoint Place(string id) { PersonInfo p = Known(id); return Spot(p.X, p.Z, 1); }

        private static PersonInfo New(string id, string name, int look, string[] day, string[] night) => new PersonInfo(id, name, 0, 0, 0, look, day, night);
        private static PersonInfo Other(string id, string name, int look, PersonInfo like) => new PersonInfo(id, name, like.X, like.Z, like.Yaw, look, like.ByDay.ToArray(), like.ByNight!.ToArray(), voice: like.Voice);

        private GroundPoint Spot(double x, double z, int room = 2) => _plan.Reserve(x, z, room);
        private static Duty At(Hour from, params Stop[] stops) => new Duty(from, stops);
        private static Duty AtHome(Hour from) => new Duty(from, Array.Empty<Stop>()) { Speed = 1.3 };
        private static Stop Post(GroundPoint at, double yaw, string act, IReadOnlyList<string>? calls = null) => new Stop(at, yaw, act, calls == null ? 60 : 16) { Calls = calls };
        private static double Towards(GroundPoint from, Placement to) => GameMath.Heading(to.X - from.X, to.Z - from.Z);
        private static double Towards(GroundPoint from, GroundPoint to) => GameMath.Heading(to.X - from.X, to.Z - from.Z);

        private HouseDoor Tagged(string sign) => Claim(_plan.Houses.First(h => h.House.Tag != null && h.House.Tag.Contains(sign)), false);

        /// <summary>The usable house nearest to a point that is nobody's home yet.</summary>
        private HouseDoor Home(double x, double z, bool shared = false) =>
            Claim(_plan.Houses.Where(h => h.IsUsable && (shared || !_homes.Contains(h.Number))).OrderBy(h => h.Step.DistanceTo(x, z)).First(), shared);

        private HouseDoor Claim(HouseDoor h, bool shared)
        {
            if (!_homes.Add(h.Number) && !shared) throw new InvalidOperationException($"House {h.Number} is taken.");
            return h;
        }
    }

    internal static class DutyExtensions
    {
        public static Duty With(this Duty d, Action<Duty> change) { change(d); return d; }
    }
}
