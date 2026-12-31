#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // Life in the shops. Rooms are not on the grid of the town, so traders and their customers follow ways of their own here:
    // through the door, round the furniture, to a few fixed places.
    internal sealed partial class TownFolk
    {
        /// <summary>Metres from the place before the counter within which somebody is waiting to be served.</summary>
        private const double AtCounter = 2.5;
        /// <summary>At most so many who only shop are in a room at once, and so many at the tables of the tavern.</summary>
        private const int MostShoppers = 2, MostDrinkers = 3;
        /// <summary>Work is done, and a stool is sat on, only so near to its place. Further off somebody just stands.</summary>
        private const double AtWork = 0.35, OnStool = 0.05;

        private enum Errand { Work, Serve, Open, Shut, Upstairs }
        private enum Visit { None, Entering, Looking, Queueing, Paying, Leaving }

        /// <summary>What somebody in a shop is about, beside what every <see cref="Walker"/> has.</summary>
        private sealed class Keep
        {
            public Errand Errand;
            /// <summary>Number of the present work, and seconds until the next.</summary>
            public int Work = -1;
            public double Left;
            public ShopRoom.Place Goal;
            public bool HasGoal;
            /// <summary>Who has been greeted since they came in.</summary>
            public readonly HashSet<int> Greeted = new HashSet<int>();
            public int Warnings;
            // Customers.
            public Visit Visit;
            public int Look;
            public string? Bought;
            public double SeenX, SeenZ;
            public ShopRoom? Room;
            /// <summary>Stays for the evening, on a stool if there is one.</summary>
            public bool Stays;
        }

        private readonly Dictionary<int, Keep> _keeps = new Dictionary<int, Keep>();

        private static readonly string[] Welcome = { "Shut the door behind you.", "Come in, come in. Wipe your feet. No, on the mat.", "You are alive. Good. What do you need?", "Look, by all means. Looking is still free." };
        private static readonly string[] LastCall = { "I am closing. Say what you want, and then home with you.", "That was the bell. Finish up.", "Out, before the lamps are all that is left in the street." };
        private static readonly string[] Locking = { "I bar the door now. It will let you out. It lets nobody in.", "Go. The door falls shut behind you." };

        private void StepTrader(Walker w)
        {
            if (!_keeps.TryGetValue(w.Index, out Keep? k)) _keeps[w.Index] = k = new Keep();
            ShopRoom? room = w.Table.Shop!.Room;
            if (room == null) { StepCustomer(w, k); return; }
            Townsperson n = w.N;
            ServerPlayer? visitor = Nearest(n, out double near);
            w.Time += _dt;
            // Whoever was put somewhere else by the hour begins afresh from there.
            if (GameMath.Distance(n.X, n.Z, k.SeenX, k.SeenZ) > 1.5) k.HasGoal = false;
            w.Duty = w.Table.At(_clock.Seconds, _clock.Cycle);
            // Duties of a trader are always these three: to open, to close, and to be upstairs.
            bool isDay = w.Duty == DutyThat(w, Chore.OpenShop), isOpen = State.Shops[(int)room.Shop];
            string act = "move";
            string? prop = null;
            switch (w.Phase)
            {
                case Phase.Inside:
                    n.Indoors = true; n.Speed = 0; k.HasGoal = false; k.Greeted.Clear();
                    if (!isDay && !isOpen) break;
                    if (IsNearAnybody(w, room.Stairs, 0.9)) break;
                    PutAt(n, room.Stairs);
                    n.Yaw = GameMath.Heading(room.StairFoot.X - n.X, room.StairFoot.Z - n.Z); n.TurnSpeed = 0; n.Indoors = false;
                    w.Phase = Phase.ComingOut; w.Time = 0;
                    break;
                case Phase.ComingOut: if (Straight(w, room.StairFoot)) { w.Phase = Phase.Busy; k.HasGoal = false; } break;
                case Phase.GoingIn: if (Straight(w, room.Stairs)) { w.Phase = Phase.Inside; n.Indoors = true; n.Speed = 0; } break;
                default:
                    Decide(w, k, room, isDay, isOpen);
                    Company(w, k, room, isDay, isOpen);
                    // Dough is kneaded at the trough and nowhere else. Everything else can be done from beside whoever stands there.
                    GroundPoint place = room.PointOf(k.Goal);
                    bool isWork = k.Errand == Errand.Work && k.Goal.Act != Pastime.Stand;
                    if (w.Phase == Phase.Walking)
                    {
                        if (isWork && (w.HeldTotal > 2 || (place.DistanceTo(n.X, n.Z) < 1.3 && IsStoodOn(place)))) { k.Left = 0; w.HeldTotal = 0; }
                        if (WalkRoom(w, room, place, near, visitor, isWork)) { w.Phase = Phase.Busy; w.Time = 0; }
                    }
                    else
                    {
                        StandAt(w, room.YawOf(k.Goal), near, visitor, k.Errand == Errand.Serve || (k.Errand == Errand.Work && near < 2));
                        bool isThere = place.DistanceTo(n.X, n.Z) < AtWork;
                        act = isThere || k.Errand == Errand.Serve ? k.Goal.Act : Pastime.Stand; prop = k.Goal.Prop;
                        // Pushed aside. They go back, or do something else while a traveller stands there.
                        if (isWork && !isThere) { if (IsStoodOn(place)) k.Left = 0; else { w.Phase = Phase.Walking; w.NeedsPath = true; } }
                        Finish(w, k, room);
                    }
                    break;
            }
            k.SeenX = n.X; k.SeenZ = n.Z;
            n.Prop = string.IsNullOrEmpty(prop) ? null : prop;
            n.Play(w.Phase == Phase.Busy && n.Speed < 0.1 ? act : "move", _now);
        }

        private static int DutyThat(Walker w, Chore chore)
        {
            for (int i = 0; i < w.Table.Duties.Count; i++)
            {
                IReadOnlyList<Stop> stops = w.Table.Duties[i].Stops;
                for (int j = 0; j < stops.Count; j++) if (stops[j].Chore == chore) return i;
            }
            return -1;
        }

        /// <summary>What to do next, looked at in every tick, so that somebody at the counter does not wait for a batch of dough.</summary>
        private void Decide(Walker w, Keep k, ShopRoom room, bool isDay, bool isOpen)
        {
            Errand wanted = isDay ? !isOpen ? Errand.Open : IsWaitedFor(w, room) ? Errand.Serve : Errand.Work : isOpen ? Errand.Shut : Errand.Upstairs;
            // The key is turned once it is in the lock.
            if (k.HasGoal && (k.Errand == Errand.Open || k.Errand == Errand.Shut) && w.Phase == Phase.Busy && wanted != k.Errand && k.Left > 0) return;
            if (k.HasGoal && wanted == k.Errand && (wanted != Errand.Work || k.Left > 0)) { if (w.Phase == Phase.Busy) k.Left -= _dt; return; }
            // They see a customer off before they turn away.
            if (k.HasGoal && k.Errand == Errand.Serve && wanted == Errand.Work && (k.Left -= _dt) > 0) return;
            ShopRoom.Place from = k.Goal;
            bool had = k.HasGoal;
            k.Errand = wanted; k.HasGoal = true;
            switch (wanted)
            {
                case Errand.Open: k.Goal = At(room.Latch, Pastime.Shutter); k.Left = 2.5; break;
                case Errand.Shut: k.Goal = At(room.Latch, Pastime.Shutter); k.Left = 2.5; k.Warnings = 0; break;
                case Errand.Serve: k.Goal = At(room.Counter, Pastime.Trade); k.Left = 4; break;
                case Errand.Work:
                    // One thing after the other, from somewhere in the round, and between 20 and 40 seconds at each.
                    k.Work = (k.Work < 0 ? _random.Index(room.Works.Count) : k.Work + 1) % room.Works.Count;
                    k.Left = _random.Range(20, 40);
                    // What a traveller stands before has to wait.
                    int tried = 0;
                    while (tried < room.Works.Count && IsStoodOn(room.PointOf(room.Works[k.Work]))) { k.Work = (k.Work + 1) % room.Works.Count; tried++; }
                    if (tried < room.Works.Count) k.Goal = room.Works[k.Work]; else { k.Goal = At(room.Counter, Pastime.Stand); k.Left = 5; }
                    break;
                default: k.Goal = room.Foot; k.Left = 1; break;
            }
            if (had && w.Phase == Phase.Busy && from.X == k.Goal.X && from.Z == k.Goal.Z) return;
            w.Phase = Phase.Walking; w.NeedsPath = true; w.Time = 0;
        }

        private static ShopRoom.Place At(in ShopRoom.Place p, string act) => new ShopRoom.Place(p.X, p.Z, p.Yaw, act);

        private void Finish(Walker w, Keep k, ShopRoom room)
        {
            if (k.Errand == Errand.Upstairs) { w.Phase = Phase.GoingIn; w.Time = 0; return; }
            if (k.Left > 0 || (k.Errand != Errand.Open && k.Errand != Errand.Shut)) return;
            bool opens = k.Errand == Errand.Open;
            Change(State.Shops.Set((int)room.Shop, opens));
            Change(State.Shutters.Set(w.Table.Home!.Number, opens));
            if (!opens && AnybodyIn(room)) CallOut(w, Locking);
            k.HasGoal = false;
        }

        /// <summary>A word for whoever comes in, once for each visit, and two warnings before the door is barred.</summary>
        private void Company(Walker w, Keep k, ShopRoom room, bool isDay, bool isOpen)
        {
            foreach (ServerPlayer p in _players)
            {
                bool isIn = p.IsHere && room.Contains(p.Body.X, p.Body.Z);
                if (!isIn) { k.Greeted.Remove(p.Id); continue; }
                if (isDay && isOpen && k.Greeted.Add(p.Id) && w.N.TalkUntil < _now) CallOut(w, Welcome);
            }
            if (isDay || !isOpen || k.Warnings > 0 || !AnybodyIn(room)) return;
            k.Warnings++;
            CallOut(w, LastCall);
        }

        private void CallOut(Walker w, string[] lines) { if (_world.CallOut(w.N, lines[_random.Index(lines.Length)], 8)) w.N.TalkUntil = Math.Max(w.N.TalkUntil, _now + 1.5); }

        private bool AnybodyIn(ShopRoom room)
        {
            foreach (ServerPlayer p in _players) if (p.IsHere && room.Contains(p.Body.X, p.Body.Z)) return true;
            return false;
        }

        private bool IsWaitedFor(Walker w, ShopRoom room)
        {
            GroundPoint at = room.PointOf(room.Buyer);
            foreach (ServerPlayer p in _players)
            {
                if (!p.IsHere || !p.IsUp) continue;
                bool isIn = room.Contains(p.Body.X, p.Body.Z);
                // Nobody walks away from somebody who has called from a shelf and is still choosing.
                if ((isIn || room.IsWorkshop) && at.DistanceTo(p.Body.X, p.Body.Z) < AtCounter) return true;
                if (isIn && p.Dealing == w.N.Id && p.DealingUntil > _now) return true;
            }
            foreach (KeyValuePair<int, Keep> o in _keeps)
                if (o.Key != w.Index && (o.Value.Visit == Visit.Paying || o.Value.Visit == Visit.Queueing) && at.DistanceTo(_walkers[o.Key].N.X, _walkers[o.Key].N.Z) < AtCounter) return true;
            return false;
        }

        /// <summary>
        /// Whoever keeps a workshop leaves the anvil for a customer, comes to the bench, and stays there for as long as somebody
        /// waits. He has no room to himself, so he walks there like everybody in the street.
        /// </summary>
        private void ComeToTheBench(Walker w, ShopRoom room)
        {
            if ((w.Phase != Phase.Walking && w.Phase != Phase.Busy) || !w.Now.Loops || !State.Shops[(int)room.Shop] || !IsWaitedFor(w, room)) return;
            for (int i = 0; i < w.Now.Stops.Count; i++)
            {
                if (w.Now.Stops[i].Act != Pastime.Trade) continue;
                if (w.Stop != i) { w.Stop = i; SetOut(w); }
                // The time at the bench begins to run out when they have gone.
                else if (w.Phase == Phase.Busy) w.Time = Math.Min(w.Time, w.Now.Stops[i].Seconds * 0.5);
                return;
            }
        }

        // --- Customers ---

        private void StepCustomer(Walker w, Keep k)
        {
            Townsperson n = w.N;
            // Whoever was put somewhere else by the hour has not come out by the door.
            if (k.Visit != Visit.None && GameMath.Distance(n.X, n.Z, k.SeenX, k.SeenZ) > 1.5) k.Visit = Visit.None;
            if (k.Visit == Visit.None)
            {
                if (StepOutside(w)) { k.SeenX = n.X; k.SeenZ = n.Z; return; }
                if (w.Phase == Phase.Inside) k.Bought = null;
                else if (k.Bought != null && n.Prop == null && w.Phase != Phase.Busy) n.Prop = k.Bought;
                if (w.Phase == Phase.Busy && w.Stop < w.Now.Stops.Count && w.Now.Stops[w.Stop].Visit is ShopRoom shop && w.Time > 0.8 && MayEnter(w, shop))
                {
                    k.Visit = Visit.Entering; k.Goal = PlaceIn(w, shop, IsEvening(w, shop)); w.NeedsPath = true; w.Time = 0; w.HeldTotal = 0;
                }
            }
            else
            {
                Stop? stop = w.Stop < w.Now.Stops.Count ? w.Now.Stops[w.Stop] : null;
                ShopRoom room = k.Room!;
                StepVisit(w, k, room, stop?.Visit == room);
            }
            k.SeenX = n.X; k.SeenZ = n.Z;
        }

        /// <summary>The usual day of somebody in the street, as in <see cref="StepOne"/>. True while they stand still for the bell or for the dead.</summary>
        private bool StepOutside(Walker w)
        {
            Townsperson n = w.N;
            ServerPlayer? visitor = Nearest(n, out double near);
            if (Honour(w, _dt, near)) return true;
            w.Time += _dt;
            ChooseDay(w);
            ChangeDuty(w);
            switch (w.Phase)
            {
                case Phase.Inside: n.Indoors = true; n.Speed = 0; if (w.Stop < w.Now.Stops.Count) ComeOut(w); break;
                case Phase.ComingOut: PassDoor(w, _dt, w.Table.Home!.Step, Phase.Walking); break;
                case Phase.GoingIn: PassDoor(w, _dt, w.Table.Home!.Hall, Phase.Inside); break;
                case Phase.Walking: Travel(w, _dt, visitor, near); break;
                case Phase.Busy: Work(w, _dt, visitor, near); break;
            }
            n.Prop = w.Prop;
            n.Play(w.Phase == Phase.Busy && n.Speed < 0.1 && w.Stop < w.Now.Stops.Count ? ActOf(w, w.Now.Stops[w.Stop]) : "move", _now);
            return false;
        }

        private bool MayEnter(Walker w, ShopRoom room)
        {
            if (!State.Shops[(int)room.Shop]) return false;
            int inside = 0;
            foreach (KeyValuePair<int, Keep> o in _keeps) if (o.Key != w.Index && o.Value.Visit != Visit.None && o.Value.Room == room) inside++;
            if (inside >= (IsEvening(w, room) ? MostDrinkers : MostShoppers)) return false;
            // Somebody in the doorway comes first.
            return !IsNearAnybody(w, room.Entry, 0.9);
        }

        /// <summary>A visit that lasts: the last stop of a day, at a table of the tavern.</summary>
        private static bool IsEvening(Walker w, ShopRoom room) => room.Shop == ShopId.Innkeep && w.Stop < w.Now.Stops.Count && w.Now.Stops[w.Stop].Seconds > 60;

        /// <summary>A place to look at things that nobody else has taken, or a seat for the evening. Without a free seat they drink on their feet.</summary>
        private ShopRoom.Place PlaceIn(Walker w, ShopRoom room, bool stays)
        {
            Keep k = _keeps[w.Index];
            k.Room = room; k.Bought = null; k.Stays = stays;
            if (stays && FreeSeat(w, room) is ShopRoom.Place seat) return seat;
            IReadOnlyList<ShopRoom.Place> places = room.Looks;
            int first = _random.Index(places.Count);
            for (int i = 0; i < places.Count; i++)
            {
                k.Look = (first + i) % places.Count;
                if (!IsTaken(w, room, places[k.Look])) break;
            }
            return stays ? At(places[k.Look], Pastime.Drink) : places[k.Look];
        }

        /// <summary>A stool on which nobody sits, to which nobody is on the way, and at which no traveller stands.</summary>
        private ShopRoom.Place? FreeSeat(Walker w, ShopRoom room)
        {
            int first = _random.Index(room.Seats.Count);
            for (int i = 0; i < room.Seats.Count; i++)
            {
                ShopRoom.Place seat = room.Seats[(first + i) % room.Seats.Count];
                if (!IsTaken(w, room, seat) && !IsStoodOn(room.PointOf(seat))) return seat;
            }
            return null;
        }

        private bool IsTaken(Walker w, ShopRoom room, in ShopRoom.Place place)
        {
            foreach (KeyValuePair<int, Keep> o in _keeps) if (o.Key != w.Index && o.Value.Visit != Visit.None && o.Value.Room == room && o.Value.Goal.X == place.X && o.Value.Goal.Z == place.Z) return true;
            return false;
        }

        private void StepVisit(Walker w, Keep k, ShopRoom room, bool isWanted)
        {
            Townsperson n = w.N;
            ServerPlayer? visitor = Nearest(n, out double near);
            w.Time += _dt;
            bool mustGo = !State.Shops[(int)room.Shop], isSitting = k.Goal.Act == Shopwork.Seated;
            // The next duty, or the bell, ends a visit from wherever it is.
            if ((mustGo || (k.Stays && w.Table.At(_clock.Seconds, _clock.Cycle) != w.Duty)) && k.Visit != Visit.Leaving) Leave();
            string act = "move";
            switch (k.Visit)
            {
                case Visit.Entering:
                    GroundPoint to = room.PointOf(k.Goal);
                    // Nobody sits down beside a stool. If somebody was quicker, there may be another.
                    if (isSitting && (w.HeldTotal > 2 || (to.DistanceTo(n.X, n.Z) < 1.3 && IsStoodOn(to)))) { Choose(PlaceIn(w, room, true)); break; }
                    if (WalkRoom(w, room, to, near, visitor, isSitting)) { k.Visit = Visit.Looking; w.Time = 0; k.Left = _random.Range(8, 15); }
                    break;
                case Visit.Looking:
                    if (isSitting)
                    {
                        act = Sit(w, room) ? Shopwork.Seated : Pastime.Stand;
                        // A traveller who pushes on to the very stool can have it.
                        if (IsStoodOn(room.PointOf(k.Goal), 0.4)) Choose(PlaceIn(w, room, true));
                        break;
                    }
                    if (k.Stays)
                    {
                        StandAt(w, room.YawOf(k.Goal), near, visitor, true); act = Pastime.Drink;
                        if (w.Time < 10) break;
                        w.Time = 0;
                        if (FreeSeat(w, room) is ShopRoom.Place seat) Choose(seat);
                        break;
                    }
                    StandAt(w, room.YawOf(k.Goal), near, visitor, false); act = k.Goal.Act == Pastime.Stand ? Shopwork.Browse : k.Goal.Act;
                    if (w.Time < k.Left || !IsFree(w, room)) break;
                    k.Goal = At(room.Buyer, Shopwork.Pay); k.Visit = Visit.Queueing; w.NeedsPath = true; w.Time = 0;
                    break;
                case Visit.Queueing:
                    if (!IsFree(w, room) && room.PointOf(room.Buyer).DistanceTo(n.X, n.Z) > 1.2) { StandAt(w, n.Yaw, near, visitor, false); if (w.Time > 25) Leave(); break; }
                    if (WalkRoom(w, room, room.PointOf(k.Goal), near, visitor)) { k.Visit = Visit.Paying; w.Time = 0; k.Left = _random.Range(13, 18); }
                    break;
                case Visit.Paying:
                    // First a word about the price, and then the coin.
                    StandAt(w, room.YawOf(k.Goal), near, visitor, false); act = w.Time < k.Left * 0.62 ? Pastime.Argue : Shopwork.Pay;
                    if (w.Time < k.Left) break;
                    k.Bought = room.Shop == ShopId.Baker ? TownProp.Bread : TownProp.Basket;
                    Leave();
                    break;
                case Visit.Leaving:
                    if (!WalkRoom(w, room, room.Outside, near, visitor)) break;
                    k.Visit = Visit.None; w.Phase = Phase.Busy;
                    // The errand is done, whatever is left of its time.
                    if (isWanted) NextStop(w); else SetOut(w);
                    break;
            }
            n.Prop = k.Stays && k.Visit == Visit.Looking ? TownProp.Mug : k.Bought;
            n.Play(n.Speed < 0.1 ? act : "move", _now);

            void Choose(ShopRoom.Place place) { k.Goal = place; k.Visit = Visit.Entering; w.NeedsPath = true; w.Time = 0; w.HeldTotal = 0; }
            void Leave() { k.Visit = Visit.Leaving; k.Goal = default; w.NeedsPath = true; w.Time = 0; w.HeldTotal = 0; }
        }

        /// <summary>Nobody stands before the counter.</summary>
        private bool IsFree(Walker w, ShopRoom room)
        {
            GroundPoint at = room.PointOf(room.Buyer);
            if (IsNearAnybody(w, at, 1.1)) return false;
            foreach (KeyValuePair<int, Keep> o in _keeps) if (o.Key != w.Index && o.Value.Room == room && (o.Value.Visit == Visit.Paying || o.Value.Visit == Visit.Queueing)) return false;
            return true;
        }

        // --- Steps ---

        private bool IsNearAnybody(Walker w, GroundPoint at, double room)
        {
            foreach (ServerPlayer p in _players) if (p.IsHere && at.DistanceTo(p.Body.X, p.Body.Z) < room) return true;
            foreach (Walker o in _walkers) if (o != w && !o.N.Indoors && at.DistanceTo(o.N.X, o.N.Z) < room) return true;
            return false;
        }

        /// <summary>Works at a place, and looks up at whoever is near.</summary>
        private void StandAt(Walker w, double yaw, double near, ServerPlayer? visitor, bool isSociable)
        {
            Townsperson n = w.N;
            bool isTalking = n.TalkUntil > _now;
            ServerPlayer? company = isTalking ? Find(n.TalkTo) ?? visitor : visitor;
            var intent = new Intent { Facing = company != null && near < 6 && (isTalking || isSociable) ? GameMath.Heading(company.Body.X - n.X, company.Body.Z - n.Z) : yaw };
            GiveWay(w, near, ref intent);
            TurnAndPace(n, _dt, ref intent);
            Move(w, _dt, intent);
        }

        /// <summary>Those on the stools of this room. They get up for nobody, so everybody goes round them.</summary>
        private readonly List<GroundPoint> _sitting = new List<GroundPoint>();
        private void FindSitting(Walker w, ShopRoom room)
        {
            _sitting.Clear();
            // The same for a traveller who has let nobody by for a while.
            if (w.HeldTotal > 0) foreach (ServerPlayer p in _players) if (p.IsHere && room.Contains(p.Body.X, p.Body.Z)) _sitting.Add(new GroundPoint(p.Body.X, p.Body.Z));
            if (room.Seats.Count == 0) return;
            foreach (KeyValuePair<int, Keep> o in _keeps)
                if (o.Key != w.Index && o.Value.Room == room && o.Value.Visit == Visit.Looking && o.Value.Goal.Act == Shopwork.Seated) _sitting.Add(new GroundPoint(_walkers[o.Key].N.X, _walkers[o.Key].N.Z));
        }

        /// <summary>Eases on to the stool, turns the right way, and is moved by nobody. True once they sit.</summary>
        private bool Sit(Walker w, ShopRoom room)
        {
            Townsperson n = w.N;
            ShopRoom.Place seat = _keeps[w.Index].Goal;
            GroundPoint to = room.PointOf(seat);
            var intent = new Intent { Facing = room.YawOf(seat) };
            TurnAndPace(n, _dt, ref intent);
            w.AsideX = w.AsideZ = 0;
            double left = to.DistanceTo(n.X, n.Z), step = Math.Min(left, Math.Min(0.5, left * 4 + 0.04) * _dt);
            if (left > 1e-6) { n.X += (to.X - n.X) * step / left; n.Z += (to.Z - n.Z) * step / left; n.Y = _physics.GroundHeight(n.X, n.Z); }
            return left - step < OnStool && Math.Abs(GameMath.WrapAngle(intent.Facing - n.Yaw)) < 0.4;
        }

        /// <summary>One step along a way through the room. True when the place is reached.</summary>
        /// <param name="exact">Only the place itself will do. Otherwise it is enough to stand beside whoever is there.</param>
        private bool WalkRoom(Walker w, ShopRoom room, GroundPoint to, double near, ServerPlayer? visitor, bool exact = false)
        {
            Townsperson n = w.N;
            FindSitting(w, room);
            if (w.NeedsPath)
            {
                w.NeedsPath = false; w.At = 0; w.Held = 0; w.LastX = n.X; w.LastZ = n.Z;
                if (!room.TryFind(new GroundPoint(n.X, n.Z), to, w.Path, _sitting)) { w.Path.Clear(); w.Path.Add(to); }
            }
            double left = to.DistanceTo(n.X, n.Z);
            // Somebody who stands on the very spot is served from beside it.
            if (left < 0.14 || (!exact && left < 1.3 && (w.HeldTotal > 2 || IsStoodOn(to))))
            {
                // The last step is still taken, or they would be seen to stumble.
                w.HeldTotal = 0;
                var rest = new Intent { Facing = n.Yaw };
                TurnAndPace(n, _dt, ref rest);
                Move(w, _dt, rest);
                return true;
            }
            bool isTalking = n.TalkUntil > _now && near < 4;
            var intent = new Intent { Facing = n.Yaw, Left = left };
            if (isTalking && visitor != null) intent.Facing = GameMath.Heading(visitor.Body.X - n.X, visitor.Body.Z - n.Z);
            else
            {
                var here = new GroundPoint(n.X, n.Z);
                while (w.At < w.Path.Count - 1 && (w.Path[w.At].DistanceTo(here) < 0.12 || (room.IsClear(here, w.Path[w.At + 1]) && ShopRoom.IsFreeOf(_sitting, here, w.Path[w.At + 1])))) w.At++;
                GroundPoint next = w.Path[Math.Min(w.At, w.Path.Count - 1)];
                intent.Facing = GameMath.Heading(next.X - n.X, next.Z - n.Z);
                intent.Pace = Math.Min(1.0, Math.Sqrt(2 * 1.1 * Math.Max(0, left - 0.06)) + 0.08);
            }
            double wanted = intent.Pace;
            // Once they have tried, they wait for a moment, and do not tread from one foot to the other before a traveller in a narrow place.
            if (w.HeldTotal < 2 && near < 1.1 && (w.HeldTotal >= 1 || (w.Held > 0.6 && GameMath.Distance(n.X, n.Z, w.LastX, w.LastZ) < 0.15))) intent.Pace = 0;
            // Whoever stands in the only way for long is squeezed past, or he could keep a shop shut.
            if (w.HeldTotal < 2) GiveWay(w, near, ref intent);
            TurnAndPace(n, _dt, ref intent);
            Move(w, _dt, intent);
            if (wanted < 0.1) return false;
            w.Held += _dt;
            if (w.Held < 1.5) return false;
            if (GameMath.Distance(n.X, n.Z, w.LastX, w.LastZ) < 0.3) { w.HeldTotal++; w.NeedsPath = true; } else w.HeldTotal = Math.Max(0, w.HeldTotal - 0.5);
            w.LastX = n.X; w.LastZ = n.Z; w.Held = 0;
            return false;
        }

        /// <summary>Through the doorway of the back stairs, in or out. Its walls do not count, but people do.</summary>
        private bool Straight(Walker w, GroundPoint to)
        {
            Townsperson n = w.N;
            double left = to.DistanceTo(n.X, n.Z);
            var intent = new Intent { Facing = GameMath.Heading(to.X - n.X, to.Z - n.Z), Left = left, Pace = Math.Min(0.95, Math.Sqrt(2 * Math.Max(0, left)) + 0.1) };
            TurnAndPace(n, _dt, ref intent);
            double step = Math.Min(n.Speed * _dt, left), x = n.X + (to.X - n.X) * step / Math.Max(1e-6, left), z = n.Z + (to.Z - n.Z) * step / Math.Max(1e-6, left);
            if (!IsCrowded(w, x, z) && !IsBarred(w, x, z, 0.7)) { n.X = x; n.Z = z; n.Y = _physics.GroundHeight(x, z); } else n.Speed = 0;
            if (to.DistanceTo(n.X, n.Z) > 0.06) return false;
            w.Waited = 0;
            return true;
        }
    }
}
