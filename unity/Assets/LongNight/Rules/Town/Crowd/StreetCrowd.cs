#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LongNight.Rules
{
    /// <summary>Somebody whom the crowd did not bring: a player, or a person with a name.</summary>
    public struct CrowdOther
    {
        public double X, Z, VelocityX, VelocityZ;
        /// <summary>Everybody makes room for a player, and more for one who has just struck at something.</summary>
        public bool IsPlayer, IsFierce;
    }

    /// <summary>What the crowd goes by. Fill it once a frame.</summary>
    public struct CrowdFacts
    {
        /// <summary>Where the player is, and with that the picture.</summary>
        public double X, Z;
        public int Day;
        public double Seconds;
        public DayCycle Cycle;
        public Weather Weather;
        public double Hush;
        public IReadOnlyList<CrowdOther>? Others;
    }

    /// <summary>One of the crowd as they should be drawn at this moment. In the space of the rules.</summary>
    public struct Passer
    {
        /// <summary>Stays the same for a day.</summary>
        public int Id, Look;
        public double X, Y, Z, Yaw, VelocityX, VelocityZ;
        /// <summary>One of <see cref="Pastime"/>, or "move".</summary>
        public string Act;
        public double ActTime;
        public string? Prop;
        /// <summary>A small sign over whatever they do, and the seconds since it began.</summary>
        public string? Sign;
        public double SignTime;
        /// <summary>Turns the head to the player.</summary>
        public bool LooksAtPlayer;
        public bool IsWet, IsOld, IsSolemn;
    }

    /// <summary>
    /// The people without names. They are played on each client and never sent: the plan of a day follows from the seed of the world and the
    /// number of the day, and where somebody should be follows from the clock. So all players see the same people on the same errands.
    /// Only the small things differ: whoever is held up by a player steps aside, and makes up for it on the next few metres.
    /// <para>Nobody can speak to them, and they stop nobody. They come and go through doors, or so far away that nobody can see it.</para>
    /// Call <see cref="Step"/> once a frame and draw what <see cref="Shown"/> gives.
    /// </summary>
    public sealed partial class StreetCrowd
    {
        /// <summary>At most so many are drawn at once.</summary>
        public const int Most = 64;
        /// <summary>The camera never sees as far as <see cref="Unseen"/>. Whoever is beyond <see cref="Gone"/> is forgotten.</summary>
        internal const double Unseen = 28, Outer = 36, Gone = 40;
        /// <summary>The corner of the picture when the camera is as far away as it goes, and the length of a shadow.</summary>
        private const double OutOfPicture = 25;
        /// <summary>For so long somebody who has gone in by a door stays indoors, even if they are late for the next errand.</summary>
        private const double Indoors = 4;
        private const double Fixed = 1.0 / 30;

        private readonly uint _seed;
        private readonly Task<CrowdPlanner> _planner;
        private Task<CrowdPlan>? _making;
        private CrowdPlan? _plan;
        private DayCycle _planned;
        private Agent[] _agents = Array.Empty<Agent>();
        private readonly List<Agent> _shown = new List<Agent>(Most);
        private TownGrid _grid = null!;
        private SolidIndex _solids = null!;
        private CrowdFacts _now;
        private double _t, _seconds, _lastSeconds, _owed, _clock, _calmAt, _lastX, _lastZ;
        private bool _isFresh = true, _isAfraid;
        private int _tick;

        /// <param name="map">Makes a map of its own for the plans, which are worked out on another thread.</param>
        /// <param name="waits">Works everything out at once. For tests.</param>
        public StreetCrowd(uint seed, Func<WorldMap> map, bool waits = false)
        {
            _seed = seed;
            _planner = waits ? Task.FromResult(new CrowdPlanner(map())) : Task.Run(() => new CrowdPlanner(map()));
            _waits = waits;
        }
        private readonly bool _waits;

        /// <summary>Somebody of the plan, and how they fare.</summary>
        private sealed class Agent
        {
            public CrowdMember M = null!;
            public Agent? Leader;
            public bool IsShown;
            public int Leg;
            /// <summary>Metres along the way of the leg.</summary>
            public double S;
            public double X, Y, Z, Yaw, Speed, TurnSpeed, AsideX, AsideZ, Bend, WasX, WasY, WasZ, WasYaw, VelocityX, VelocityZ;
            public int Side = 1;
            public double SideUntil, Held, WaitsUntil, BackAt;
            public bool HasArrived;
            public string Act = "move";
            public double ActBegan;
            public string? Prop, Sign;
            public double SignBegan = -100, NoticedAt = -100;
            /// <summary>A way to the nearest door, for when something is wrong.</summary>
            public CrowdWay? Flight;
            /// <summary>The flight is only another way to the same goal, because the first one was blocked.</summary>
            public bool IsDetour;
            /// <summary>Where they were a while ago, to notice when they get no further.</summary>
            public double MarkX, MarkZ, MarkAt;
            /// <summary>The middle of those who go as one body.</summary>
            public double CX, CZ;
            /// <summary>How far apart they walk, from 0.5 in a door to 1.</summary>
            public double Spread = 1;
            /// <summary>Which way they step out of the line of somebody fast, and how long they keep to that.</summary>
            public int DodgeSide = 1;
            public double DodgeUntil;
            /// <summary>By how much they bear off their way to get round those who stand in it.</summary>
            public double Skirts;
            /// <summary>Where they were when they last got on, and since when they have not.</summary>
            public double StuckX, StuckZ, StuckAt;
            /// <summary>Nothing holds them up any more. For the few who would otherwise stand before a door for ever.</summary>
            public bool IsGhost;
            /// <summary>Metres along the way where that began.</summary>
            public double GhostAt;
            /// <summary>Lets go of whatever they carry together, and lowers it until this moment.</summary>
            public bool IsFree;
            public double LowersUntil;
        }

        // --- What is drawn ---

        public int Count => _shown.Count;
        public bool IsReady => _plan != null;

        public Passer Shown(int i)
        {
            Agent a = _shown[i];
            double t = GameMath.Clamp(_owed / Fixed);
            return new Passer
            {
                Id = a.M.Id, Look = a.M.Look, X = GameMath.Lerp(a.WasX, a.X, t), Y = GameMath.Lerp(a.WasY, a.Y, t), Z = GameMath.Lerp(a.WasZ, a.Z, t), Yaw = GameMath.WrapAngle(a.WasYaw + GameMath.WrapAngle(a.Yaw - a.WasYaw) * t),
                VelocityX = a.VelocityX, VelocityZ = a.VelocityZ, Act = a.Act, ActTime = Math.Max(0, _clock + _owed - a.ActBegan), Prop = a.Prop, Sign = _clock - a.SignBegan < 6 ? a.Sign : null, SignTime = _clock + _owed - a.SignBegan,
                LooksAtPlayer = _clock - a.NoticedAt < 4.5, IsWet = _now.Weather == Weather.Rain || _now.Weather == Weather.Storm, IsOld = a.M.IsOld, IsSolemn = a.M.IsSolemn,
            };
        }

        /// <summary>The doors of houses that stand open because one of the crowd goes through them, by their number in <see cref="TownPlan.Houses"/>.</summary>
        public HashSet<int> Doors { get; } = new HashSet<int>();

        /// <summary>The coffin on the day of a funeral, from the door of the house to the evening. Its middle, and the height of its floor.</summary>
        public bool TryCoffin(out double x, out double y, out double z, out double yaw)
        {
            x = y = z = yaw = 0;
            if (_plan == null || _plan.Coffin < 0) return false;
            Agent a = _agents[_plan.Coffin];
            double low = GameMath.SmoothStep(0.5, 2.4, _t - _plan.SetDown), t = GameMath.Clamp(_owed / Fixed);
            if (_isBroken)
            {
                // It lies where they let it down, and never comes to the grave.
                if (!_wasLeft || _plan.Day != _now.Day) return false;
                x = _left.X; z = _left.Z; yaw = _leftYaw;
                y = _solids.GroundHeight(x, z) + GameMath.Lerp(Bier.Shoulder, 0.02, GameMath.SmoothStep(0, Lowering, _clock + _owed - _leftAt));
                return true;
            }
            if (_t < _plan.SetDown)
            {
                if (!a.IsShown || a.Leg != 0) return false;
                x = GameMath.Lerp(_coffinWas.X, a.CX, t); z = GameMath.Lerp(_coffinWas.Z, a.CZ, t); yaw = GameMath.WrapAngle(a.WasYaw + GameMath.WrapAngle(a.Yaw - a.WasYaw) * t);
            }
            else
            {
                if (_plan.Day != _now.Day) return false;
                // Whoever was held up sets it down where they are.
                bool isLate = a.IsShown && a.Leg == 0;
                x = isLate ? a.CX : _plan.Grave.X; z = isLate ? a.CZ : _plan.Grave.Z; yaw = isLate ? a.Yaw : _plan.GraveYaw;
                if (isLate && !a.HasArrived) low = 0;
            }
            y = _solids.GroundHeight(x, z) + GameMath.Lerp(Bier.Shoulder, 0.02, low);
            return true;
        }
        private GroundPoint _coffinWas;

        // --- Every frame ---

        public void Step(double dt, in CrowdFacts facts)
        {
            _now = facts;
            if (!Prepare()) return;
            double since = facts.Seconds - _lastSeconds;
            // When a night ends while somebody looks on, the first of the morning come out of their doors like everybody after them.
            bool isMorning = since < 0 && since + facts.Cycle.Length < 4, jumped = (_isFresh && !isMorning) || GameMath.Distance(facts.X, facts.Z, _lastX, _lastZ) > 25 || (Math.Abs(since) > 4 && !isMorning);
            _isFresh = false;
            _lastX = facts.X; _lastZ = facts.Z; _lastSeconds = facts.Seconds;
            if (jumped) { Clear(); _seconds = facts.Seconds; _t = TownDay.Moving(_seconds, facts.Cycle); Admit(true); _owed = 0; }
            _owed = Math.Min(_owed + dt, 0.2);
            Ahead();
            for (; _owed >= Fixed; _owed -= Fixed) { _seconds = facts.Seconds - _owed + Fixed; Tick(); }
        }

        /// <summary>Has the plan of this day at hand, or asks for it.</summary>
        private Task<CrowdPlan>? _next;
        private int _nextDay;

        /// <summary>The next day is worked out in the dead of the night, when nobody walks who would need the same grid.</summary>
        private void Ahead()
        {
            if (_next != null || _waits || _shown.Count > 0 || _plan == null || Hour.At(_seconds, _now.Cycle).Part != DayPart.Night) return;
            CrowdPlanner p = _planner.Result;
            int day = _now.Day + 1; uint seed = _seed; DayCycle cycle = _now.Cycle;
            _nextDay = day; _next = Task.Run(() => p.Make(day, seed, cycle));
        }

        private bool Prepare()
        {
            if (!_planner.IsCompleted) return false;
            if (_planner.IsFaulted) return false;
            // Until the next day has been worked out nobody may walk, should the clock be turned back.
            if (_plan != null && _plan.Day == _now.Day && _planned.Length == _now.Cycle.Length) return _next == null || _next.IsCompleted;
            if (_making == null && _next != null && _nextDay == _now.Day) { _making = _next; _next = null; Clear(); _plan = null; }
            if (_making == null)
            {
                if (_next != null && !_next.IsCompleted) return false;
                _next = null;
                CrowdPlanner p = _planner.Result;
                int day = _now.Day; uint seed = _seed; DayCycle cycle = _now.Cycle;
                _grid = p.Grid; _solids = p.Solids; _planned = cycle;
                // The planner searches the same grid, so nobody walks until it has done.
                Clear(); _plan = null;
                _making = _waits ? Task.FromResult(p.Make(day, seed, cycle)) : Task.Run(() => p.Make(day, seed, cycle));
            }
            if (!_making.IsCompleted) return false;
            _plan = _making.IsFaulted ? new CrowdPlan { Day = _now.Day } : _making.Result; _making = null; _isFresh = true;
            _agents = new Agent[_plan.Members.Length];
            for (int i = 0; i < _agents.Length; i++) _agents[i] = new Agent { M = _plan.Members[i], Side = i % 2 == 0 ? 1 : -1 };
            foreach (Agent a in _agents) if (a.M.Leader >= 0) a.Leader = _agents[a.M.Leader];
            _isBroken = _wasLeft = false;
            return true;
        }

        private void Clear() { foreach (Agent a in _shown) a.IsShown = false; _shown.Clear(); Doors.Clear(); }

        private void Tick()
        {
            _tick++; _clock += Fixed;
            _t = TownDay.Moving(_seconds, _now.Cycle);
            if (_now.Hush > 0.55) { _isAfraid = true; _calmAt = _clock + 14; } else if (_isAfraid && _now.Hush < 0.3 && _clock > _calmAt) _isAfraid = false;
            _isLate = _seconds >= TownDay.Empty.In(_now.Cycle) - 5;
            BreakUp();
            if (_tick % 5 == 0) Admit(false);
            foreach (Agent a in _shown) { a.WasX = a.X; a.WasY = a.Y; a.WasZ = a.Z; a.WasYaw = a.Yaw; }
            if (_plan!.Coffin >= 0) _coffinWas = new GroundPoint(_agents[_plan.Coffin].CX, _agents[_plan.Coffin].CZ);
            _hasSearched = false;
            for (int i = 0; i < _shown.Count; i++)
            {
                Agent a = _shown[i];
                if (IsLed(a)) continue;
                // Nobody carries half of a thing alone.
                if (a.Leader != null && IsTogether(a, a.M.Legs[a.Leg]) && !a.Leader.IsShown) a.IsShown = false; else StepOne(a);
            }
            for (int i = 0; i < _shown.Count; i++) if (IsLed(_shown[i])) FollowLeader(_shown[i]);
            Doors.Clear();
            for (int i = _shown.Count - 1; i >= 0; i--)
            {
                Agent a = _shown[i];
                double k = 0.35;
                a.VelocityX += ((a.X - a.WasX) / Fixed - a.VelocityX) * k; a.VelocityZ += ((a.Z - a.WasZ) / Fixed - a.VelocityZ) * k;
                if (!a.IsShown) { _shown.RemoveAt(i); continue; }
                CrowdWay way = a.Flight ?? a.M.Legs[a.Leg].Way;
                if (way.From >= 0 && a.S < 4.3) Doors.Add(way.From);
                if (way.To >= 0 && way.Length - a.S < 4.5) Doors.Add(way.To);
            }
        }

        // --- Who is there ---

        private bool ComesOut(CrowdMember m, int leg)
        {
            double hardiness = m.Legs[leg].Hardiness;
            if (double.IsNaN(hardiness)) hardiness = m.Hardiness;
            switch (_now.Weather) { case Weather.Rain: return hardiness < 0.6; case Weather.Storm: return hardiness < 0.1; default: return true; }
        }

        private void Admit(bool isBeginning)
        {
            // The way out of sight for those who are far away and those whom nobody sees any more.
            for (int i = _shown.Count - 1; i >= 0; i--) { Agent a = _shown[i]; double d = GameMath.Distance(a.X, a.Z, _now.X, _now.Z); if (d > Gone || (d > Unseen && !IsLed(a) && a.M.IsHidden(_t) && a.M.IsHidden(_t - 3))) { a.IsShown = false; a.BackAt = _clock + 1; _shown.RemoveAt(i); } }
            // Nobody is left over for the night. Whoever is still out of the picture then is simply gone.
            if (_seconds >= TownDay.Empty.In(_now.Cycle)) for (int i = _shown.Count - 1; i >= 0; i--) { Agent a = _shown[i]; if (IsLed(a) || GameMath.Distance(a.X, a.Z, _now.X, _now.Z) < OutOfPicture) continue; Forget(a); i = Math.Min(i, _shown.Count); }
            if (_isAfraid || _isLate) return;
            PutRight();
            if (isBeginning) { AdmitNearest(); return; }
            foreach (Agent a in _agents)
            {
                if (a.IsShown || _clock < a.BackAt || a.IsFree || IsLed(a)) continue;
                CrowdMember m = a.M;
                int leg = m.LegAt(_t);
                if (leg < 0 || !ComesOut(m, leg)) continue;
                CrowdLeg l = m.Legs[leg];
                double s = m.Along(l, _t);
                int size = 1; foreach (Agent o in _agents) if (o.Leader == a) size++;
                bool isFull = _shown.Count + size > Most + (m.IsSolemn ? 8 : 0);
                if (l.Way.From >= 0 && s >= 0 && s < Math.Min(LateOut, l.Way.Length - 6))
                {
                    GroundPoint hall = l.Way.Points[0], step = l.Way.Points[1];
                    double d = GameMath.Distance(step.X, step.Z, _now.X, _now.Z);
                    if (d > Outer || (isFull && !MakeRoom(d)) || Doors.Contains(l.Way.From) || IsStoodOn(step, 0.9)) continue;
                    Doors.Add(l.Way.From);
                    Place(a, leg, 0, hall, GameMath.Heading(step.X - hall.X, step.Z - hall.Z)); a.WaitsUntil = _clock + 0.55;
                    continue;
                }
                if (m.IsHidden(_t)) continue;
                GroundPoint at = PlaceOf(a, l, s, out double yaw);
                double far = GameMath.Distance(at.X, at.Z, _now.X, _now.Z);
                if (far < Unseen + 0.5 || far > Outer || (isFull && !MakeRoom(far)) || !TryStand(ref at, 0.75)) continue;
                Place(a, leg, Math.Max(0, s), at, yaw);
            }
        }

        /// <summary>When everybody appears at once, those who are nearest are the ones who matter.</summary>
        private void AdmitNearest()
        {
            _order.Clear();
            foreach (Agent a in _agents)
            {
                if (a.IsFree || IsLed(a) || a.M.IsHidden(_t) || !ComesOut(a.M, a.M.LegAt(_t))) continue;
                int leg = a.M.LegAt(_t);
                GroundPoint p = PlaceOf(a, a.M.Legs[leg], a.M.Along(a.M.Legs[leg], _t), out _);
                double d = GameMath.Distance(p.X, p.Z, _now.X, _now.Z);
                if (d < Outer) _order.Add((a.M.IsSolemn ? d * 0.4 : d, a));
            }
            _order.Sort((x, y) => x.Far.CompareTo(y.Far));
            foreach ((double _, Agent a) in _order)
            {
                if (_shown.Count >= Most) break;
                int leg = a.M.LegAt(_t);
                CrowdLeg l = a.M.Legs[leg];
                double s = a.M.Along(l, _t);
                GroundPoint p = PlaceOf(a, l, s, out double yaw);
                // In a doorway or in one another they would be seen to be put there.
                if ((l.Way.From >= 0 && s < 4) || (l.Way.To >= 0 && s > l.Way.Length - 4.5) || !TryStand(ref p, 0.7)) continue;
                Place(a, leg, Math.Max(0, s), p, yaw);
            }
        }
        private readonly List<(double Far, Agent A)> _order = new List<(double, Agent)>();

        private GroundPoint PlaceOf(Agent a, CrowdLeg l, double s, out double yaw)
        {
            if (!l.IsTogether) return a.M.PlaceAt(_t, out yaw);
            return l.Way.At(Math.Max(0, s), out yaw);
        }

        /// <summary>Lets go of somebody whom nobody sees, for one who is nearer.</summary>
        private bool MakeRoom(double far)
        {
            Agent? worst = null;
            double most = Math.Max(Unseen + 2, far + 3);
            foreach (Agent a in _shown) { double d = GameMath.Distance(a.X, a.Z, _now.X, _now.Z); if (d > most && !a.M.IsSolemn && a.Leader == null) { most = d; worst = a; } }
            if (worst == null) return false;
            Forget(worst);
            return true;
        }

        /// <summary>Lets go of somebody, and of all who carry something with them.</summary>
        private void Forget(Agent a)
        {
            a.IsShown = false; a.BackAt = _clock + 1; _shown.Remove(a);
            for (int i = _shown.Count - 1; i >= 0; i--) if (_shown[i].Leader == a) { _shown[i].IsShown = false; _shown.RemoveAt(i); }
        }

        private void Place(Agent a, int leg, double s, GroundPoint at, double yaw)
        {
            a.IsShown = true; a.Leg = leg; a.S = s; a.X = a.WasX = a.CX = at.X; a.Z = a.WasZ = a.CZ = at.Z; a.Y = a.WasY = _solids.GroundHeight(at.X, at.Z); a.Yaw = a.WasYaw = yaw; a.TurnSpeed = a.AsideX = a.AsideZ = a.Bend = a.Held = 0; a.HasArrived = false; a.Flight = null; a.IsDetour = false; a.WaitsUntil = 0; a.MarkAt = a.StuckAt = _clock; a.MarkX = a.StuckX = at.X; a.MarkZ = a.StuckZ = at.Z; a.IsGhost = false;
            CrowdLeg l = a.M.Legs[leg];
            double along = a.M.Along(l, _t);
            a.HasArrived = along >= l.Way.Length - 0.3 && l.Way.To < 0; a.Speed = a.HasArrived || along <= 0 ? 0 : l.Speed; a.VelocityX = StableMath.Sin(yaw) * a.Speed; a.VelocityZ = StableMath.Cos(yaw) * a.Speed;
            a.Act = "move"; a.ActBegan = _clock; Dress(a, l); _shown.Add(a);
            if (!l.IsTogether) return;
            a.Spread = Squeeze(a);
            foreach (Agent o in _agents) if (o.Leader == a && !o.IsShown) { o.IsShown = true; o.Leg = leg; o.Flight = null; o.Speed = 0; o.HasArrived = a.HasArrived; o.Act = "move"; o.ActBegan = _clock; Dress(o, o.M.Legs[leg]); FollowLeader(o); o.WasX = o.X; o.WasY = o.Y; o.WasZ = o.Z; o.WasYaw = o.Yaw; _shown.Add(o); }
            Offset(a); a.WasX = a.X; a.WasZ = a.Z;
        }

        /// <summary>A free place there or a step beside it. Whoever is left out for want of room would be missing for one player and not for the other.</summary>
        private bool TryStand(ref GroundPoint p, double room)
        {
            if (!IsStoodOn(p, room) && !_solids.IsBlocked(p.X, p.Z, 0.23)) return true;
            if (!_grid.TryNearest(p.X, p.Z, out GroundPoint free, 2, 1, (x, z) => IsStoodOn(new GroundPoint(x, z), room))) return false;
            p = free;
            return true;
        }

        private bool IsStoodOn(GroundPoint p, double room)
        {
            foreach (Agent a in _shown) if (a.IsShown && GameMath.Distance(a.X, a.Z, p.X, p.Z) < room) return true;
            if (_now.Others != null) for (int i = 0; i < _now.Others.Count; i++) if (GameMath.Distance(_now.Others[i].X, _now.Others[i].Z, p.X, p.Z) < room) return true;
            return false;
        }

        // --- Two or four as one body ---

        private bool IsLed(Agent a) => a.Leader != null && !a.IsFree && (a.IsShown ? a.Leader.IsShown && a.M.Legs[Math.Min(a.Leader.Leg, a.M.Legs.Length - 1)].IsTogether : IsLedOn(a.M, a.M.LegAt(_t)));
        private static bool IsLedOn(CrowdMember m, int leg) => leg >= 0 && m.Legs[leg].IsTogether;

        /// <summary>From the middle of the body to the place of one of them.</summary>
        private void Offset(Agent a)
        {
            Agent lead = a.Leader ?? a;
            double back = a.M.Behind - lead.M.Behind - (lead.M.Id == _plan!.Coffin ? Bier.Along : 0);
            GroundPoint p = GroundPoint.FromLocal(lead.CX, lead.CZ, lead.Yaw, -a.M.Right * lead.Spread, -back);
            a.X = p.X; a.Z = p.Z; a.Yaw = lead.Yaw; a.Y = _solids.GroundHeight(p.X, p.Z);
        }

        /// <summary>A door is not made for two, so they draw together in it.</summary>
        private double Squeeze(Agent lead)
        {
            CrowdWay w = lead.Flight ?? lead.M.Legs[lead.Leg].Way;
            double near = Math.Min(w.From >= 0 ? lead.S : 99, w.To >= 0 ? w.Length - lead.S : 99), least = lead.M.Id == _plan!.Coffin ? 0.8 : 0.5;
            return GameMath.Lerp(least, 1, GameMath.SmoothStep(Doorway, Doorway + 1.8, near));
        }

        /// <summary>Draws them together or lets them go apart, a little at a time, and never into a wall.</summary>
        private void Spread(Agent lead)
        {
            double want = Squeeze(lead), step = GameMath.Clamp(want - lead.Spread, -0.9 * Fixed, 0.6 * Fixed);
            if (step > 0)
                foreach (Agent o in _shown)
                {
                    if ((o != lead && o.Leader != lead) || !o.IsShown) continue;
                    GroundPoint p = GroundPoint.FromLocal(lead.CX, lead.CZ, lead.Yaw, -o.M.Right * (lead.Spread + step + 0.06), 0);
                    if (_solids.IsBlocked(p.X, p.Z, 0.3)) return;
                }
            lead.Spread += step;
        }

        private void FollowLeader(Agent a)
        {
            Agent lead = a.Leader!;
            if (a.Leg != lead.Leg) a.Leg = lead.Leg;
            CrowdLeg l = a.M.Legs[a.Leg];
            a.S = lead.S; a.HasArrived = lead.HasArrived; a.Speed = lead.Speed;
            Offset(a); Perform(a, l);
            if (!lead.IsShown) a.IsShown = false;
        }

        private void Turn(Agent a, int leg) { a.Leg = leg; a.IsGhost = false; a.Flight = null; a.IsDetour = false; a.MarkAt = _clock; a.S = 0; a.HasArrived = false; a.Held = 0; a.CX = a.X; a.CZ = a.Z; Dress(a, a.M.Legs[leg]); }
        private static void Dress(Agent a, CrowdLeg l) => a.Prop = a.IsFree ? null : (a.HasArrived ? l.PropThere : l.Prop) ?? (a.M.IsOld ? TownProp.Cane : null);
    }
}
