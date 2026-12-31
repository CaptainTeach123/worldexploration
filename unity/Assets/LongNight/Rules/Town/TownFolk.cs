#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// The life of Gravehaven and the abbey. Everybody follows a <see cref="Timetable"/>, walks over open ground, and
    /// comes and goes only by a door. While nobody is near enough to see the town, nobody in it is simulated: when
    /// somebody comes, each is put where they would be at that hour, long before they can be seen.
    /// </summary>
    internal sealed partial class TownFolk : ITown
    {
        /// <summary>The town wakes when a traveller is this close to its walls. Nobody is sent a person from so far away.</summary>
        private const double Awake = Simulation.InterestRadius + 40;
        /// <summary>The two in the abbey stand still when nobody is this close.</summary>
        private const double FarAway = 100;
        /// <summary>A door opens this long before somebody comes out, and shuts this long after they are through.</summary>
        private const double DoorOpens = 0.55, DoorShuts = 0.5;

        private readonly GameServer _world;
        private readonly WorldMap _map;
        private readonly IPhysics _physics;
        private readonly TownPlan _plan;
        private readonly TownGrid _grid;
        private readonly IReadOnlyList<Timetable> _tables;
        private readonly List<ServerPlayer> _players;
        /// <summary>For the town alone, so that nothing it does changes the weather or a hunt.</summary>
        private readonly Rng _random;
        private readonly Walker[] _walkers;
        private readonly double[] _doorShutsAt;
        private readonly int[] _doorUser;
        private readonly Household[] _households;
        private double _lastSeconds, _now, _dt;
        private long _tick;
        private int _lastDay;
        private bool _isAwake, _isSettled, _hasSearched;
        private DayClock _clock = null!;

        public TownFolk(GameServer world, List<ServerPlayer> players, uint seed)
        {
            _world = world; _map = world.Map; _physics = world.Physics; _players = players;
            _plan = TownPlan.Of(_map).WithPeople(); _grid = _plan.Grid; _tables = _plan.Timetables;
            _random = new Rng(unchecked(seed * 1664525u + 1013904223u));
            State = new TownState(_plan.Lamps.Count, _plan.Houses.Count, _plan.Stalls.Count, Enum.GetValues(typeof(ShopId)).Length);
            _walkers = new Walker[_tables.Count];
            _doorShutsAt = new double[_plan.Houses.Count];
            _doorUser = new int[_plan.Houses.Count];
            for (int i = 0; i < _doorUser.Length; i++) _doorUser[i] = -1;
            _households = Household.Draw(_plan, _tables, new Rng(unchecked(seed ^ 0x51ed2701u)));
            var residents = new PersonInfo[_tables.Count];
            for (int i = 0; i < residents.Length; i++) residents[i] = _tables[i].Who;
            Residents = residents;
        }

        public IReadOnlyList<PersonInfo> Residents { get; }
        public TownState State { get; }
        public int UsualEvery => 2;
        public int Version { get; private set; } = 1;

        /// <summary>Somebody with a timetable.</summary>
        private sealed class Walker
        {
            public Townsperson N = null!;
            public Timetable Table = null!;
            public int Index;
            public int Duty, Stop;
            public Phase Phase;
            /// <summary>Seconds spent on the present phase.</summary>
            public double Time;
            public bool HasDone;
            /// <summary>Whoever they were to meet is here, or will not come any more.</summary>
            public bool HasMet, IsAlone;
            /// <summary>They stand still for the noon bell or for the dead.</summary>
            public bool Honours;
            public double HonourTime;
            public readonly List<GroundPoint> Path = new List<GroundPoint>();
            public int At;
            public bool NeedsPath;
            /// <summary>Seconds for which something has stood in the way, and how often that led to another path.</summary>
            public double Held, HeldTotal, Waited;
            public double SideUntil;
            public int Side;
            /// <summary>How far the feet are turned from where the body faces, to slide along something.</summary>
            public double Bend;
            /// <summary>How fast they step out of somebody's way at this moment.</summary>
            public double AsideX, AsideZ;
            public double LastX, LastZ;
            /// <summary>The cart that they pull, if any.</summary>
            public GroundPoint Cart;
            public bool HasCart;

            public Duty Now => Table.Duties[Duty];
            /// <summary>What they carry at this moment.</summary>
            public string? Prop
            {
                get
                {
                    if (Table.Duties.Count == 0) return null;
                    Duty d = Now;
                    string? own = Stop < d.Stops.Count ? d.Stops[Stop].Prop : null;
                    return own == null ? d.Prop : own.Length == 0 ? null : own;
                }
            }
            public Stop? Goal => Phase != Phase.Inside && Stop < Now.Stops.Count ? Now.Stops[Stop] : null;
        }

        private enum Phase
        {
            /// <summary>On the way to a stop, or to their own door.</summary>
            Walking,
            /// <summary>At a stop.</summary>
            Busy,
            /// <summary>Before their own door, waiting for it, and then through it.</summary>
            GoingIn,
            Inside,
            /// <summary>Behind the door, and then through it.</summary>
            ComingOut,
        }

        public void Begin(IReadOnlyList<Townsperson> people)
        {
            for (int i = 0; i < _walkers.Length; i++) _walkers[i] = new Walker { Index = i, N = people[i], Table = _tables[i], Side = i % 2 == 0 ? 1 : -1 };
        }

        public void Speak(Townsperson n, int textLength, double now)
        {
            n.TalkUntil = now + GameMath.Clamp(textLength * 0.065, 2, 9);
            double nearest = 9;
            foreach (ServerPlayer p in _players)
            {
                double d = GameMath.Distance(p.Body.X, p.Body.Z, n.X, n.Z);
                if (d < nearest) { nearest = d; n.TalkTo = p.Id; }
            }
        }

        public void Step(double dt, double now, long tick, DayClock clock)
        {
            _clock = clock; _now = now; _dt = dt; _tick = tick; _hasSearched = false;
            double seconds = clock.Seconds, passed = seconds - _lastSeconds + (clock.Day - _lastDay) * clock.Cycle.Length;
            bool jumped = _lastDay == 0 || Math.Abs(passed) > 2;
            _lastSeconds = seconds; _lastDay = clock.Day;

            if (IsAnyoneNear(_map.Terrain.Abbey, 50)) foreach (Walker w in _walkers) if (w.Table.Duties.Count == 0) StepAbbey(w);
            bool near = IsAnyoneNear(default, Gravehaven.WallRadius);
            // Nobody has seen the town for a while, or the hour has changed at a stroke.
            if (jumped) _isSettled = false;
            if (near && (!_isAwake || !_isSettled)) SettleAll();
            _isAwake = near;
            if (!near)
            {
                // Far away it is enough that the lights are right, for whoever looks back from the hills.
                if (tick % 60 == 0) { SettleLights(seconds); StepHouseholds(); }
                return;
            }
            ShutDoors();
            if (tick % 30 == 0) StepHouseholds();
            // A different one goes first each time, so that everybody gets their turn to think of a way.
            int first = (int)(tick % _walkers.Length);
            for (int i = 0; i < _walkers.Length; i++) StepOne(_walkers[(first + i) % _walkers.Length]);
        }

        private bool IsAnyoneNear(GroundPoint place, double radius)
        {
            foreach (ServerPlayer p in _players) if (p.IsHere && place.DistanceTo(p.Body.X, p.Body.Z) < radius + Awake) return true;
            return false;
        }

        private void StepOne(Walker w)
        {
            Townsperson n = w.N;
            if (w.Table.Duties.Count == 0) return;
            if (w.Table.Shop != null) { StepTrader(w); return; }
            ServerPlayer? visitor = Nearest(n, out double near);
            double dt = _dt;
            if (Honour(w, dt, near)) return;
            w.Time += dt;
            ChooseDay(w);
            ChangeDuty(w);
            if (w.Table.Workshop != null) ComeToTheBench(w, w.Table.Workshop);
            switch (w.Phase)
            {
                case Phase.Inside: n.Indoors = true; n.Speed = 0; if (w.Stop < w.Now.Stops.Count) ComeOut(w); break;
                case Phase.ComingOut: PassDoor(w, dt, w.Table.Home!.Step, Phase.Walking); break;
                case Phase.GoingIn: PassDoor(w, dt, w.Table.Home!.Hall, Phase.Inside); break;
                case Phase.Walking: Travel(w, dt, visitor, near); break;
                case Phase.Busy: Work(w, dt, visitor, near); break;
            }
            Pull(w);
            n.Prop = w.Prop;
            n.Play(w.Phase == Phase.Busy && n.Speed < 0.1 && w.Stop < w.Now.Stops.Count ? ActOf(w, w.Now.Stops[w.Stop]) : "move", _now);
            KeepTime(w);
        }

        // --- The timetable ---

        private void ChangeDuty(Walker w)
        {
            if (w.Phase == Phase.ComingOut || w.Phase == Phase.GoingIn) return;
            Duty d = w.Now;
            int next = w.Table.At(_clock.Seconds, _clock.Cycle);
            if (next == w.Duty) return;
            if (d.MustFinish && w.Stop < d.Stops.Count) return;
            // Between two strokes, and not in the middle of one.
            if (w.Phase == Phase.Busy && w.Stop < d.Stops.Count && !w.HasDone && d.Stops[w.Stop].Chore != Chore.None) return;
            if (d.AwaitsRelief && w.Phase == Phase.Busy && !IsRelieved(w) && Overdue(w, next) < 45) return;
            Begin(w, next);
        }

        /// <summary>Seconds since the next duty should have begun.</summary>
        private double Overdue(Walker w, int next)
        {
            double late = _clock.Seconds - w.Table.Duties[next].From.In(_clock.Cycle);
            return late < 0 ? late + _clock.Cycle.Length : late;
        }

        private bool IsRelieved(Walker w)
        {
            foreach (Walker o in _walkers)
                if (o != w && o.Phase != Phase.Inside && o.Table.Duties.Count > 0 && o.Now.AwaitsRelief && o.Now.Stops[0].At.DistanceTo(w.N.X, w.N.Z) < 1 && GameMath.Distance(o.N.X, o.N.Z, w.N.X, w.N.Z) < 2.6) return true;
            return false;
        }

        private void Begin(Walker w, int duty)
        {
            w.Duty = duty; w.Stop = 0; w.HasDone = false;
            if (w.Phase == Phase.Inside) return;
            SetOut(w);
        }

        private void SetOut(Walker w)
        {
            w.HasMet = w.IsAlone = false;
            w.Phase = Phase.Walking; w.Time = 0; w.NeedsPath = true; w.Path.Clear(); w.At = 0; w.Held = w.HeldTotal = w.Waited = 0; w.HasDone = false;
        }

        private void NextStop(Walker w)
        {
            Duty d = w.Now;
            GroundPoint here = w.Stop < d.Stops.Count ? d.Stops[w.Stop].At : default;
            if (w.Stop + 1 < d.Stops.Count) w.Stop++;
            else if (d.Loops) w.Stop = 0;
            else if (d.MustFinish)
            {
                // Done for now. The next duty may have begun already, and if not, they go home until it does.
                int next = w.Table.At(_clock.Seconds, _clock.Cycle);
                if (next != w.Duty) { Begin(w, next); return; }
                if (w.Table.Home == null) { w.Time = 0; w.HasDone = true; return; }
                w.Stop = d.Stops.Count;
            }
            else { w.Time = 0; w.HasDone = true; return; }
            // Something else at the same place needs no way to it.
            if (w.Phase == Phase.Busy && w.Stop < d.Stops.Count && d.Stops[w.Stop].At.DistanceTo(here.X, here.Z) < 0.05) { w.Time = 0; w.HasDone = w.HasMet = w.IsAlone = false; return; }
            SetOut(w);
        }

        // --- At a stop ---

        private void Work(Walker w, double dt, ServerPlayer? visitor, double near)
        {
            Townsperson n = w.N;
            Stop s = w.Now.Stops[Math.Min(w.Stop, w.Now.Stops.Count - 1)];
            bool isTalking = n.TalkUntil > _now, isIdle = s.Chore == Chore.None && near < 2.4 && IsSociable(s.Act);
            ServerPlayer? company = isTalking ? Find(n.TalkTo) ?? visitor : visitor;
            double facing = s.Yaw;
            if (company != null && (isTalking ? near < 9 : isIdle)) facing = GameMath.Heading(company.Body.X - n.X, company.Body.Z - n.Z);
            else if ((w.Now.Loops == false || s.With != null) && s.At.DistanceTo(n.X, n.Z) > 0.45 && near > 1.4 && w.Time > 1) { SetOut(w); return; }
            var intent = new Intent { Facing = facing };
            GiveWay(w, near, ref intent);
            TurnAndPace(n, dt, ref intent);
            Move(w, dt, intent);
            if (isTalking) { w.Time -= dt; return; }
            if (s.With != null && !Meet(w, s)) return;
            if (!w.HasDone && w.Time > s.Seconds * 0.6) { w.HasDone = true; Do(s); if (s.Calls != null) Call(w, s); }
            if (w.Time > s.Seconds) NextStop(w);
            // Whoever stays in one place says the next thing when the time comes round again.
            if (w.Phase == Phase.Busy && w.Time == 0 && s.Calls != null) w.HasDone = false;
        }

        /// <summary>Those who only stand about look at whoever comes close. Whoever works goes on with it.</summary>
        private static bool IsSociable(string act) => act == Pastime.Stand || act == Pastime.Trade || act == Pastime.Guard || act == Pastime.Wipe || act == Pastime.Look || act == Pastime.Talk || act == Pastime.Drink || act == Pastime.Eat || act == Pastime.Warm;

        private void Do(Stop s)
        {
            switch (s.Chore)
            {
                case Chore.LightLamp: Change(State.Lamps.Set(s.Of, true)); break;
                case Chore.DouseLamp: Change(State.Lamps.Set(s.Of, false)); break;
                case Chore.OpenShutters: Change(State.Shutters.Set(s.Of, true)); break;
                case Chore.CloseShutters: Change(State.Shutters.Set(s.Of, false)); break;
                case Chore.SetUpStall: Change(State.Stalls.Set(s.Of, true)); break;
                case Chore.PackStall: Change(State.Stalls.Set(s.Of, false)); break;
                case Chore.OpenShop: Change(State.Shops.Set(s.Of, true)); break;
                case Chore.CloseShop: Change(State.Shops.Set(s.Of, false)); break;
            }
        }

        private void Change(bool changed) { if (changed) Version++; }

        private void Call(Walker w, Stop s)
        {
            string line = s.IsNews ? News() : s.Calls![_random.Index(s.Calls.Count)];
            if (_world.CallOut(w.N, line, s.Act == Pastime.Preach || s.IsNews ? 17 : 13)) w.N.TalkUntil = Math.Max(w.N.TalkUntil, _now + 2.5);
        }

        // --- Doors ---

        private void ComeOut(Walker w)
        {
            HouseDoor home = w.Table.Home!;
            if (_doorUser[home.Number] >= 0 || IsTakenBut(w, home.Step, 1)) return;
            Townsperson n = w.N;
            PutAt(n, home.Hall);
            if (IsBarred(w, home.Step.X, home.Step.Z, 0.9)) return;
            _doorUser[home.Number] = w.Index; _doorShutsAt[home.Number] = double.PositiveInfinity;
            Change(State.Doors.Set(home.Number, true));
            n.Yaw = GameMath.WrapAngle(home.Yaw); n.Speed = 0; n.TurnSpeed = 0; n.Indoors = false;
            w.Phase = Phase.ComingOut; w.Time = 0;
        }

        /// <summary>Straight through a door, in or out. Walls do not count here, but other people do.</summary>
        private void PassDoor(Walker w, double dt, GroundPoint to, Phase then)
        {
            Townsperson n = w.N;
            HouseDoor home = w.Table.Home!;
            var intent = new Intent { Facing = GameMath.Heading(to.X - n.X, to.Z - n.Z), Left = to.DistanceTo(n.X, n.Z) };
            if (w.Time > DoorOpens) intent.Pace = Math.Min(1.05, Math.Sqrt(2 * Math.Max(0, intent.Left)) + 0.1);
            TurnAndPace(n, dt, ref intent);
            double step = Math.Min(n.Speed * dt, intent.Left), x = n.X + (to.X - n.X) * step / Math.Max(1e-6, intent.Left), z = n.Z + (to.Z - n.Z) * step / Math.Max(1e-6, intent.Left);
            if (!IsCrowded(w, x, z) && !IsBarred(w, x, z, 0.7)) { n.X = x; n.Z = z; n.Y = _physics.GroundHeight(x, z); } else n.Speed = 0;
            if (to.DistanceTo(n.X, n.Z) > 0.06) return;
            _doorUser[home.Number] = -1; _doorShutsAt[home.Number] = _now + DoorShuts;
            if (then == Phase.Inside) { w.Phase = Phase.Inside; w.Time = 0; w.Waited = 0; n.Indoors = true; n.Speed = 0; }
            else SetOut(w);
        }

        private void ShutDoors()
        {
            for (int i = 0; i < _doorShutsAt.Length; i++)
                if (State.Doors[i] && _now > _doorShutsAt[i]) Change(State.Doors.Set(i, false));
        }

        // --- Being nowhere and somewhere ---

        /// <summary>Puts everybody where they would be at this hour. Only for when nobody can see it.</summary>
        private void SettleAll()
        {
            for (int i = 0; i < _doorUser.Length; i++) { _doorUser[i] = -1; _doorShutsAt[i] = 0; }
            State.Doors.Clear();
            double seconds = _clock.Seconds;
            foreach (Walker w in _walkers)
            {
                if (w.Table.Duties.Count == 0) continue;
                w.Table = _tables[w.Index].For(_clock.Day, _world.Weather); w.HasMet = w.IsAlone = w.Honours = false;
                w.N.Indoors = true;
                w.Phase = Phase.Inside;
            }
            foreach (Walker w in _walkers)
            {
                if (w.Table.Duties.Count == 0) continue;
                w.Duty = w.Table.At(seconds, _clock.Cycle); w.Stop = 0; w.Time = 0; w.HasDone = false; w.N.Speed = 0;
                Duty d = w.Now;
                double since = Overdue(w, w.Duty);
                // A round that would be over by now has been finished.
                if (d.IsHome || (d.MustFinish && !d.Loops && since > Length(d))) { w.Phase = Phase.Inside; w.N.Indoors = true; if (!d.IsHome) SkipToEnd(w); continue; }
                w.Stop = StopAfter(d, since);
                Stop s = d.Stops[w.Stop];
                if (w.Table.Home != null && IsTakenBut(w, s.At, 0.8)) { w.Stop = 0; continue; }
                PutAt(w.N, s.At); w.N.Yaw = GameMath.WrapAngle(s.Yaw); w.N.Indoors = false;
                w.Cart = new GroundPoint(s.At.X - StableMath.Sin(s.Yaw) * HandCart.Shaft, s.At.Z - StableMath.Cos(s.Yaw) * HandCart.Shaft);
                w.Phase = Phase.Busy;
            }
            SettleLights(seconds);
            StepHouseholds();
            _isSettled = true;
            Version++;
        }

        private void SkipToEnd(Walker w)
        {
            // Those without a door of their own stay where the round ended.
            w.Stop = w.Now.Stops.Count;
            if (w.Table.Home != null) return;
            w.Stop--; w.N.Indoors = false; w.Phase = Phase.Busy; PutAt(w.N, w.Now.Stops[w.Stop].At);
        }

        /// <summary>Roughly how long a round takes, with the way between its stops.</summary>
        private static double Length(Duty d)
        {
            double t = 0;
            for (int i = 0; i < d.Stops.Count; i++) t += TimeAt(d, i);
            return t;
        }

        private static double TimeAt(Duty d, int i)
        {
            GroundPoint from = d.Stops[i > 0 ? i - 1 : d.Loops ? d.Stops.Count - 1 : 0].At;
            return d.Stops[i].Seconds + from.DistanceTo(d.Stops[i].At) * 1.25 / d.Speed;
        }

        private static int StopAfter(Duty d, double seconds)
        {
            if (d.Loops) seconds %= Length(d);
            for (int i = 0; i < d.Stops.Count - 1; i++) { seconds -= TimeAt(d, i); if (seconds < 0) return i; }
            return d.Stops.Count - 1;
        }

        /// <summary>Lamps, shutters, stalls and shops as they would be if everybody had kept to their hours.</summary>
        private void SettleLights(double seconds)
        {
            foreach (Timetable t in _tables)
            {
                // From this hour yesterday until now, so that the last thing done to each is what counts.
                int now = t.Duties.Count == 0 ? -1 : t.At(seconds, _clock.Cycle);
                for (int k = 1; k <= t.Duties.Count; k++)
                {
                    Duty d = t.Duties[(now + k) % t.Duties.Count];
                    double since = k < t.Duties.Count ? double.PositiveInfinity : Since(d, seconds);
                    double gone = 0;
                    for (int i = 0; i < d.Stops.Count; i++) { gone += TimeAt(d, i); if (gone < since) Do(d.Stops[i]); }
                }
            }
        }

        private double Since(Duty d, double seconds)
        {
            double late = seconds - d.From.In(_clock.Cycle);
            return late < 0 ? late + _clock.Cycle.Length : late;
        }

        private void PutAt(Townsperson n, GroundPoint p) { n.X = p.X; n.Z = p.Z; n.Y = _physics.GroundHeight(p.X, p.Z); }

        // --- The abbey ---

        /// <summary>The prior keeps to his door, for whoever arrives. The sister walks a few steps, and rings the hours of the night.</summary>
        private void StepAbbey(Walker w)
        {
            Townsperson n = w.N;
            ServerPlayer? visitor = Nearest(n, out double near);
            if (near > FarAway) return;
            bool isTalking = n.TalkUntil > _now;
            PersonInfo info = n.Info;
            var intent = new Intent { Facing = n.FacingWhenIdle };
            w.Time += _dt;
            if (visitor != null && (isTalking ? near < 9 : near < 2.4)) { intent.Facing = GameMath.Heading(visitor.Body.X - n.X, visitor.Body.Z - n.Z); n.Goal = null; w.Time = 0; }
            else if (n.Goal == null && w.Time > n.Wait && (info.Roam > 0 || GameMath.Distance(n.X, n.Z, info.X, info.Z) > 0.4))
            {
                double a = _random.Next() * GameMath.Tau, r = Math.Sqrt(_random.Next()) * info.Roam, x = info.X + StableMath.Sin(a) * r, z = info.Z + StableMath.Cos(a) * r;
                if (info.Roam == 0) { x = info.X; z = info.Z; }
                if (!_physics.IsBlocked(x, z, 0.55) && _physics.IsOpenWay(n.X, n.Z, x, z)) n.Goal = new GroundPoint(x, z); else n.Wait = w.Time + 0.5;
            }
            else if (n.Goal == null && info.Roam == 0) intent.Facing = info.Yaw;
            if (n.Goal is GroundPoint goal)
            {
                double left = goal.DistanceTo(n.X, n.Z);
                if (left < 0.2 || w.Time > n.Wait + 14) { n.Goal = null; w.Time = 0; n.Wait = 4 + _random.Next() * 10; n.FacingWhenIdle = info.Roam > 0 ? n.Yaw : info.Yaw; }
                else { intent.Facing = GameMath.Heading(goal.X - n.X, goal.Z - n.Z); intent.Left = left; intent.Pace = Math.Min(0.95, Math.Sqrt(2.2 * Math.Max(0, left - 0.1)) + 0.08); }
            }
            GiveWay(w, near, ref intent);
            TurnAndPace(n, _dt, ref intent);
            Move(w, _dt, intent);
        }

        public TownLine? Topic(ServerPlayer p, Townsperson n)
        {
            var facts = new TalkFacts { Hour = Hour.At(_clock), Weather = _world.Weather, Calling = p.CallingId, Slain = _world.Slain, Dawns = p.Dawns };
            IReadOnlyList<Grave> graves = _world.Graves;
            if (graves.Count > 0)
            {
                DeathReport last = graves[graves.Count - 1].Of;
                facts.Dead = last.Name; facts.DeadCalling = last.Calling; facts.DeadDaysAgo = _clock.Day - last.Day;
            }
            p.TimesSpoken.TryGetValue(n.Info.Id, out int times);
            return TownTalk.Pick(n.Info, facts, p.Heard, times, n.Id);
        }

        private ServerPlayer? Nearest(Townsperson n, out double distance)
        {
            ServerPlayer? nearest = null;
            distance = double.PositiveInfinity;
            foreach (ServerPlayer p in _players)
            {
                double d = GameMath.Distance(p.Body.X, p.Body.Z, n.X, n.Z);
                if (d < distance) { distance = d; nearest = p; }
            }
            return nearest;
        }

        private ServerPlayer? Find(int id)
        {
            foreach (ServerPlayer p in _players) if (p.Id == id) return p;
            return null;
        }
    }
}
