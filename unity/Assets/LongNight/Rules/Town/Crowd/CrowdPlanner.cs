#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Works out a day for everybody who has no name: who leaves which door at what moment, where they stop, with whom and for how long.
    /// The same day, seed and map give the same plan on every machine, so nothing of it is ever sent. It takes some tenths of a second
    /// and is meant for a thread of its own, with a map of its own.
    /// <para>
    /// Errands are given out along the clock. Whenever fewer are out than the hour wants, somebody is sent to that quarter of the town
    /// which misses them most, out of a door that is near to it.
    /// </para>
    /// </summary>
    internal sealed partial class CrowdPlanner
    {
        /// <summary>How many are out of doors at some seconds of the usual day.</summary>
        private static readonly (double At, double Many)[] Wanted = { (0, 14), (12, 28), (45, 66), (90, 80), (150, 86), (200, 100), (235, 100), (300, 78), (335, 42), (360, 17), (395, 4), (415, 0) };
        /// <summary>Shares of the quarters, in the order of <see cref="Quarter"/>.</summary>
        private static readonly double[] Usual = { 0.28, 0.32, 0.18, 0.18, 0.04 }, OnMarketDays = { 0.23, 0.46, 0.135, 0.135, 0.04 };
        private const int Bin = 5, Bins = 84;

        private readonly WorldMap _map;
        private readonly TownPlan _town;
        private readonly CrowdSpots _spots;
        /// <summary>When each door is in use, by those with a name and by the crowd itself.</summary>
        private readonly Dictionary<int, List<(double From, double To)>> _doors = new Dictionary<int, List<(double, double)>>();
        private readonly List<GroundPoint> _path = new List<GroundPoint>(), _line = new List<GroundPoint>();
        private readonly double[,] _out = new double[5, Bins];

        private DayCycle _cycle;
        private Rng _random = new Rng(1);
        private readonly List<CrowdMember> _members = new List<CrowdMember>();
        private readonly List<Party> _parties = new List<Party>();

        public CrowdPlanner(WorldMap map) : this(map, TownPlan.Of(map).WithPeople(), null, new SolidIndex(map)) { }

        /// <param name="grid">Open ground that nobody else searches at the same time, or null for one of its own.</param>
        public CrowdPlanner(WorldMap map, TownPlan town, TownGrid? grid, SolidIndex solids)
        {
            _map = map; _town = town; Solids = solids; Grid = grid!;
            if (grid == null) { Grid = new TownGrid(Solids, 0, 0, Gravehaven.WallRadius - 5, Gravehaven.SpawnX, Gravehaven.SpawnZ); Grid.Strew(Litter.InTown); }
            _spots = new CrowdSpots(map, _town, Grid, Solids);
        }

        /// <summary>Both are for whoever plays the plan, once it is made.</summary>
        public TownGrid Grid { get; }
        public SolidIndex Solids { get; }
        public IReadOnlyList<CrowdSpot> Spots => _spots.All;
        public IReadOnlyList<HouseDoor> Doors => _town.Houses;

        private enum Kind { Alone, Friends, OldMen, Mother, Hamper, Nuns, Family }

        /// <summary>Those who go together all day.</summary>
        private sealed class Party
        {
            public Kind Kind;
            public CrowdMember[] Members = Array.Empty<CrowdMember>();
            public readonly List<List<CrowdLeg>> Legs = new List<List<CrowdLeg>>();
            /// <summary>The door behind which they are, and from when on they may come out again.</summary>
            public int Door;
            public double FreeAt, Speed = 1.1;
        }

        public CrowdPlan Make(int day, uint seed, DayCycle cycle)
        {
            CrowdPlan plan = Begin(day, seed, cycle);
            TownAffair affair = TownDay.AffairOf(day);
            Physician(); Beg(); Gather(affair == TownAffair.Market ? 1.25 : 1); Mass(); Errands(affair);
            return Finish(plan);
        }

        /// <summary>Only the funeral or the penitents, and the same as in the whole plan, because they come first in it.</summary>
        public CrowdPlan Solemn(int day, uint seed, DayCycle cycle) => Finish(Begin(day, seed, cycle));

        private CrowdPlan Finish(CrowdPlan plan)
        {
            foreach (Party p in _parties) for (int i = 0; i < p.Members.Length; i++) p.Members[i].Legs = p.Legs[i].ToArray();
            plan.Members = _members.ToArray();
            return plan;
        }

        private CrowdPlan Begin(int day, uint seed, DayCycle cycle)
        {
            _cycle = cycle; _random = new Rng(unchecked(seed * 2654435761u + (uint)day * 40503u + 77u));
            _members.Clear(); _parties.Clear(); Array.Clear(_out, 0, _out.Length); foreach (CrowdSpot s in _spots.All) s.Clear();
            Residents();
            var plan = new CrowdPlan { Day = day };
            TownAffair affair = TownDay.AffairOf(day);
            if (affair == TownAffair.Funeral) Funeral(plan); else if (affair == TownAffair.Penitents) Penitents();
            return plan;
        }

        /// <summary>From seconds of the usual day to those of this one.</summary>
        private double Sec(double usual) { DayCycle u = DayCycle.Default; return Hour.At(usual, u).In(_cycle); }
        private double Want(double usual)
        {
            for (int i = 1; i < Wanted.Length; i++) if (usual < Wanted[i].At) return GameMath.Lerp(Wanted[i - 1].Many, Wanted[i].Many, (usual - Wanted[i - 1].At) / (Wanted[i].At - Wanted[i - 1].At));
            return 0;
        }

        // --- Who there is ---

        private CrowdMember Add(int look, int party)
        {
            var m = new CrowdMember { Id = _members.Count, Look = look, Party = party, Hardiness = _random.Next() };
            _members.Add(m);
            return m;
        }

        private int Man() => 80 + _random.Index(14);
        private int Woman() => 94 + _random.Index(12);

        private Party Found(Kind kind, double speed, params (int Look, double Right, double Behind)[] all)
        {
            var p = new Party { Kind = kind, Speed = speed, Members = new CrowdMember[all.Length], Door = -1 };
            double hardiness = _random.Next();
            for (int i = 0; i < all.Length; i++)
            {
                CrowdMember m = p.Members[i] = Add(all[i].Look, _parties.Count);
                m.Right = all[i].Right; m.Behind = all[i].Behind; m.Hardiness = hardiness; m.IsChild = all[i].Look >= 112 && all[i].Look < 118; m.IsOld = all[i].Look >= 106 && all[i].Look < 110;
                p.Legs.Add(new List<CrowdLeg>());
            }
            _parties.Add(p);
            return p;
        }

        private void Gather(double many)
        {
            int N(int n) => (int)Math.Round(n * many);
            for (int i = 0; i < N(46); i++) Found(Kind.Alone, i % 17 == 5 ? 2.15 : _random.Range(0.98, 1.36), (i % 2 == 0 ? Man() : Woman(), _random.Range(0.05, 0.55), 0));
            for (int i = 0; i < 7; i++) Found(Kind.Alone, _random.Range(0.70, 0.82), (106 + i % 4, _random.Range(0.2, 0.6), 0));
            for (int i = 0; i < N(14); i++) Found(Kind.Friends, _random.Range(0.98, 1.18), (i % 3 == 0 ? Man() : Woman(), -0.42, 0), (i % 3 == 1 ? Woman() : Man(), 0.42, _random.Range(0, 0.35)));
            for (int i = 0; i < 4; i++) Found(Kind.OldMen, 0.76, (106 + i % 2, 0, 0), (Man(), -0.75, 0.55), (108 + i % 2, 0.78, 0.7));
            for (int i = 0; i < N(9); i++) Found(Kind.Mother, _random.Range(0.95, 1.05), (Woman(), -0.35, 0), (112 + i % 6, 0.45, _random.Range(-0.1, 0.4)));
            for (int i = 0; i < N(4); i++)
            {
                Party p = Found(Kind.Hamper, 0.94, (i % 2 == 0 ? Woman() : Man(), -0.62, 0), (Woman(), 0.62, 0)); p.Members[1].Leader = p.Members[0].Id; p.Members[0].Body = 0.62;
            }
            Found(Kind.Nuns, 0.92, (110, -0.4, 0), (111, 0.42, 0.25));
            for (int i = 0; i < 2; i++) Found(Kind.Family, 0.88, (Man(), -0.5, 0), (Woman(), 0.45, 0.3), (112 + i * 3, 0.0, 1.35), (113 + i * 3, 0.85, 1.6));
        }

        // --- Doors and ways ---

        /// <summary>Those with a name use their own doors when a duty begins at home or ends there, and the crowd keeps out of them then.</summary>
        private void Residents()
        {
            _doors.Clear();
            foreach (Timetable main in _town.Timetables) foreach (Timetable t in main.All)
            {
                if (t.Home == null) continue;
                for (int i = 0; i < t.Duties.Count; i++)
                {
                    Duty d = t.Duties[i], before = t.Duties[(i + t.Duties.Count - 1) % t.Duties.Count];
                    double from = d.From.In(_cycle);
                    bool atStep = false;
                    foreach (Stop s in d.Stops) atStep |= s.At.DistanceTo(t.Home.Step.X, t.Home.Step.Z) < 0.5;
                    if (d.IsHome || atStep || before.IsHome || before.MustFinish) UseDoor(t.Home.Number, from - 6, from + (before.IsHome && !d.IsHome ? 22 : 75));
                }
            }
        }

        private void UseDoor(int door, double from, double to) { if (!_doors.TryGetValue(door, out List<(double, double)>? all)) _doors[door] = all = new List<(double, double)>(); all.Add((from, to)); }

        private bool IsOpen(HouseDoor d, double t)
        {
            if (!d.IsUsable || CrowdSpots.IsShopFront(d.Sill.X, d.Sill.Z)) return false;
            if (_doors.TryGetValue(d.Number, out List<(double From, double To)>? all)) foreach ((double a, double b) in all) if (t > a && t < b) return false;
            return true;
        }

        private int DoorNear(double x, double z, double t, int not = -1)
        {
            int best = -1;
            double least = double.PositiveInfinity;
            foreach (HouseDoor d in _town.Houses)
            {
                if (d.Number == not || !IsOpen(d, t)) continue;
                double l = d.Step.DistanceTo(x, z) * _random.Range(0.75, 1.6);
                if (l < least) { least = l; best = d.Number; }
            }
            return best;
        }

        /// <summary>A way over open ground, out of one door and into another if there are any. Null when there is none.</summary>
        private CrowdWay? Way(GroundPoint from, GroundPoint to, int outOf = -1, int into = -1, IReadOnlyList<GroundPoint>? by = null)
        {
            _line.Clear();
            HouseDoor? a = outOf >= 0 ? _town.Houses[outOf] : null, b = into >= 0 ? _town.Houses[into] : null;
            if (a != null) { _line.Add(a.Hall); from = a.Step; }
            _line.Add(from);
            GroundPoint end = b != null ? b.Step : to;
            for (int i = 0; i <= (by?.Count ?? 0); i++)
            {
                GroundPoint next = by != null && i < by.Count ? by[i] : end;
                if (from.DistanceTo(next.X, next.Z) > 0.3)
                {
                    if (!Grid.TryFind(from.X, from.Z, next, _path)) return null;
                    foreach (GroundPoint p in _path) if (_line[_line.Count - 1].DistanceTo(p.X, p.Z) > 0.05) _line.Add(p);
                }
                from = next;
            }
            if (b != null) _line.Add(b.Hall);
            if (_line.Count < 2) _line.Add(new GroundPoint(end.X + 0.02, end.Z));
            var way = new CrowdWay(_line) { From = outOf, To = into };
            if (a != null) way.OutAt = 0;
            if (b != null) way.InAt = way.Length - 0.04;
            return way;
        }

        /// <summary>Moves a way away from walls and posts, for those who walk beside one another with something between them.</summary>
        private CrowdWay Widened(CrowdWay way, double room)
        {
            const double Doorway = HouseDoor.Inside + HouseDoor.Outside;
            double from = way.From >= 0 ? Doorway : 0, to = way.Length - (way.To >= 0 ? Doorway : 0);
            _line.Clear();
            if (way.From >= 0) { _line.Add(way.Points[0]); _line.Add(way.Points[1]); }
            double off = 0;
            for (double s = from + 1; s < to - 1; s += 1)
            {
                GroundPoint p = way.At(s, out double yaw), best = p;
                double least = double.PositiveInfinity, found = off;
                for (double x = -2.4; x <= 2.41; x += 0.3)
                {
                    GroundPoint q = GroundPoint.FromLocal(p.X, p.Z, yaw, x, 0);
                    if (Solids.IsBlocked(q.X, q.Z, room) || !Grid.IsOpen(q.X, q.Z)) continue;
                    double cost = Math.Abs(x) + Math.Abs(x - off) * 0.7;
                    if (cost < least) { least = cost; best = q; found = x; }
                }
                off = found; _line.Add(best);
            }
            if (way.To >= 0) { _line.Add(way.Points[way.Points.Length - 2]); _line.Add(way.Points[way.Points.Length - 1]); } else _line.Add(way.Points[way.Points.Length - 1]);
            for (int pass = 0; pass < 3; pass++) for (int i = (way.From >= 0 ? 2 : 1); i < _line.Count - (way.To >= 0 ? 2 : 1); i++) { GroundPoint a = _line[i - 1], b = _line[i], c = _line[i + 1]; var m = new GroundPoint((a.X + b.X * 2 + c.X) / 4, (a.Z + b.Z * 2 + c.Z) / 4); if (!Solids.IsBlocked(m.X, m.Z, room - 0.1)) _line[i] = m; }
            var wide = new CrowdWay(_line) { From = way.From, To = way.To, OutAt = way.OutAt };
            if (way.To >= 0) wide.InAt = wide.Length - 0.04;
            return wide;
        }

        private bool IsWide(CrowdWay way, double room)
        {
            for (double s = way.From >= 0 ? 4 : 0; s < way.Length - (way.To >= 0 ? 4 : 0); s += 0.5) { GroundPoint p = way.At(s, out _); if (Solids.IsBlocked(p.X, p.Z, room)) return false; }
            return true;
        }

        /// <summary>Gives a leg to everybody of a party. Each stands on their own place at the end of it.</summary>
        private double Go(Party p, double start, CrowdWay way, double speed, Func<int, (GroundPoint At, double Yaw, CrowdAct[] Acts, string? Prop, string? PropThere)>? there)
        {
            double latest = 0;
            for (int i = 0; i < p.Members.Length; i++)
            {
                GroundPoint end = way.At(way.Length, out double yaw);
                var l = new CrowdLeg { Start = start, Speed = speed, Way = way, Goal = end, Yaw = yaw };
                l.IsTogether = p.Kind == Kind.Hamper;
                if (there != null) (l.Goal, l.Yaw, l.Acts, l.Prop, l.PropThere) = there(i);
                p.Legs[i].Add(l);
                latest = Math.Max(latest, l.Arrives(p.Members[i].Behind));
            }
            return latest;
        }

        private void Note(CrowdWay way, double start, double speed, double until, int many)
        {
            for (double t = start; t < until; t += Bin)
            {
                int b = (int)(t / Bin);
                if (b < 0 || b >= Bins) continue;
                GroundPoint at = way.At(Math.Min(way.Length, (t - start) * speed), out _);
                _out[(int)CrowdSpots.QuarterOf(at.X, at.Z), b] += many;
            }
        }

        // --- Errands ---

        private void Errands(TownAffair affair)
        {
            double[] shares = affair == TownAffair.Market ? OnMarketDays : Usual;
            double more = affair == TownAffair.Market ? 1.25 : 1;
            // Some are on their way already when the day begins.
            for (double usual = -20; usual < 372; usual += 2.5)
            {
                double t = usual < 0 ? usual : Sec(usual), ahead = Math.Max(0, t + 14);
                int bin = Math.Min(Bins - 1, (int)(ahead / Bin));
                for (int tries = 0; tries < 6; tries++)
                {
                    double all = 0, worst = 0;
                    int where = 0;
                    for (int q = 0; q < 5; q++) { double miss = shares[q] * Want(ahead) * more - _out[q, bin]; all += miss; if (miss > worst) { worst = miss; where = q; } }
                    if (all < 0.8 || worst <= 0.4) break;
                    if (!Send((Quarter)where, t)) break;
                }
            }
        }

        private static readonly (double X, double Z)[] Middles = { (0, -70), (0, -2), (66, -3), (-66, -3), (0, 70) };

        private bool Send(Quarter where, double t)
        {
            // Whoever is behind the nearest door goes. Whoever has not been out today may be behind any door.
            (double mx, double mz) = Middles[(int)where];
            if (where == Quarter.Main) mz = _random.Range(-108, -32); else if (where == Quarter.East || where == Quarter.West) mx = Math.Sign(mx) * _random.Range(42, 94);
            Party? best = null;
            double least = double.PositiveInfinity;
            foreach (Party p in _parties)
            {
                if (p.FreeAt > t || p.Members[0].IsSolemn) continue;
                double l = p.Door < 0 ? 26 : _town.Houses[p.Door].Step.DistanceTo(mx, mz);
                l *= _random.Range(0.6, 1.7);
                if (l < least) { least = l; best = p; }
            }
            if (best == null) return false;
            if (best.Door < 0) { best.Door = DoorNear(mx, mz, t); if (best.Door < 0) return false; }
            for (int tries = 0; tries < 5; tries++) if (TryErrand(best, where, t)) return true;
            best.FreeAt = t + 12;
            return true;
        }

        /// <summary>Out of the door, to one place after another, and in by a door again before the streets have to be empty.</summary>
        private bool TryErrand(Party p, Quarter where, double t)
        {
            double usual = Math.Max(0, t), late = Sec(414);
            if (!IsOpen(_town.Houses[p.Door], t)) { int other = DoorNear(_town.Houses[p.Door].Step.X, _town.Houses[p.Door].Step.Z, t, p.Door); if (other < 0) return false; p.Door = other; }
            int door = p.Door, out0 = p.Door;
            bool isBrief = p.Kind == Kind.Alone && !p.Members[0].IsOld && _random.Next() < (usual < Sec(50) ? 0.45 : usual > Sec(322) ? 0.55 : 0.10);
            var ways = new List<(double Start, CrowdWay Way, double Speed, CrowdSpot? Spot, double Until)>();
            double now = t, speed = p.Speed;
            GroundPoint at = _town.Houses[door].Step;
            if (isBrief)
            {
                CrowdSpot? own = null;
                foreach (CrowdSpot s in _spots.All) if (s.Kind == SpotKind.Doorstep && s.Door == door) own = s;
                if (own == null || Way(at, own.At, door) is not CrowdWay w) return false;
                double there = now + w.Length / speed + 1.2, stays = _random.Range(9, 30);
                if (!own.IsFree(there - 4, there + stays)) return false;
                ways.Add((now, w, speed, own, there + stays)); at = own.At; now = there + stays;
            }
            else
            {
                int stops = p.Kind == Kind.Hamper ? 0 : usual > Sec(300) ? 1 : 1 + _random.Index(3);
                Quarter q = where;
                for (int i = 0; i < stops; i++)
                {
                    CrowdSpot? s = Choose(p, q, at, now, speed, out double stays);
                    if (s == null) { if (i == 0) return false; break; }
                    if (Way(at, s.At, i == 0 ? out0 : -1) is not CrowdWay w) return false;
                    double there = now + w.Length / speed + 1.2;
                    if (there + stays + 30 > late || !s.IsFree(there - 3, there + stays + 2)) { if (i == 0) return false; break; }
                    ways.Add((now, w, speed, s, there + stays)); at = s.At; now = there + stays;
                    if (_random.Next() < 0.35) q = Near(q);
                }
            }
            // Home, or to whoever lives here.
            int into = isBrief ? door : p.Kind == Kind.Hamper ? DoorIn(where, now, door) : DoorNear(at.X, at.Z, now, isBrief ? -1 : _random.Next() < 0.5 ? -1 : door);
            if (into < 0) return false;
            double hurry = now > Sec(326) ? speed * 1.28 : speed;
            if (Way(at, default, ways.Count == 0 ? out0 : -1, into) is not CrowdWay back) return false;
            if (p.Kind == Kind.Hamper && !IsWide(back = Widened(back, 1), 0.92)) return false;
            double ends = now + back.Length / hurry;
            if (ends > late || !IsOpen(_town.Houses[into], ends)) return false;

            UseDoor(door, t - 5, t + 5 + p.Members.Length * 1.5); UseDoor(into, ends - 5, ends + 5 + p.Members.Length * 1.5);
            string? load = LoadOf(p);
            double before = double.NegativeInfinity;
            foreach ((double start, CrowdWay way, double pace, CrowdSpot? spot, double until) in ways)
            {
                spot!.Take(before = way.Length / pace + start - 2, until + 3);
                Do(p, start, way, pace, spot, until, load);
                Note(way, start, pace, until, p.Members.Length);
            }
            Go(p, now, back, hurry, i => { GroundPoint end = back.At(back.Length, out double yaw); return (end, yaw, Array.Empty<CrowdAct>(), PropOf(p, i, load), null); });
            Note(back, now, hurry, ends, p.Members.Length);
            p.Door = into; p.FreeAt = ends + 6 + _random.Range(0, 30) + MostBehind(p);
            return true;
        }

        private static double MostBehind(Party p) { double m = 0; foreach (CrowdMember a in p.Members) m = Math.Max(m, a.Behind); return m; }

        private Quarter Near(Quarter q) => q == Quarter.Square ? (Quarter)_random.Index(4) : q == Quarter.Lanes ? Quarter.Lanes : Quarter.Square;

        private int DoorIn(Quarter q, double t, int not)
        {
            (double x, double z) = Middles[(int)q];
            if (q == Quarter.Main) z = _random.Range(-108, -32); else if (q == Quarter.East || q == Quarter.West) x = Math.Sign(x) * _random.Range(42, 94);
            return DoorNear(x, z, t, not);
        }

        /// <summary>Somewhere in this quarter that suits them and is free when they come. Near is better than far.</summary>
        private CrowdSpot? Choose(Party p, Quarter q, GroundPoint from, double now, double speed, out double stays)
        {
            CrowdSpot? best = null;
            double most = 0; stays = 0;
            foreach (CrowdSpot s in _spots.All)
            {
                double likes = Likes(p, s.Kind, now);
                if (likes <= 0) continue;
                double d = s.At.DistanceTo(from.X, from.Z);
                if (d < 3) continue;
                double score = likes * _random.Next() / (1 + d / 45) * (s.Quarter == q ? 1 : 0.12) * (s.Quarter == Quarter.Square && s.At.DistanceTo(0, -4) < 17 ? 2.2 : 1), there = now + d * 1.15 / speed;
                if (score <= most || !s.IsFree(there - 8, there + 30)) continue;
                most = score; best = s;
            }
            if (best != null) stays = Stay(best.Kind);
            return best;
        }

        private double Likes(Party p, SpotKind k, double now)
        {
            bool isMan = p.Members[0].Look < 94, isOld = p.Members[0].IsOld, dawn = now < Sec(55), late = now > Sec(300);
            switch (p.Kind)
            {
                case Kind.Alone:
                    switch (k)
                    {
                        case SpotKind.Lean: return isMan && !isOld ? 0.9 : 0.35;
                        case SpotKind.Bench: return isMan || isOld ? 2.4 : 0;
                        case SpotKind.Shrine: return 0.7;
                        case SpotKind.Stall: return dawn || late ? 0 : 1.2;
                        case SpotKind.Fountain: return 0.8;
                        case SpotKind.Talk: return 0.25;
                        case SpotKind.Board: return isOld ? 0.3 : 0.9;
                        case SpotKind.Chop: case SpotKind.Carpenter: return isMan && !isOld ? 2.2 : 0;
                        case SpotKind.Window: return isMan && !isOld ? 1 : 0;
                        case SpotKind.Brazier: return dawn || late || isOld ? 1.6 : 0.4;
                        case SpotKind.Grave: return isMan ? 0.2 : 0.7;
                        default: return 0;
                    }
                case Kind.Friends: return k == SpotKind.Talk ? 1.6 : k == SpotKind.Stall && !dawn && !late ? 0.5 : k == SpotKind.Fountain ? 0.5 : 0;
                case Kind.OldMen: return k == SpotKind.Talk ? 1 : 0;
                case Kind.Mother: return k == SpotKind.Stall && !dawn && !late ? 1.4 : k == SpotKind.Talk ? 0.7 : k == SpotKind.Shrine ? 0.5 : k == SpotKind.Fountain ? 0.6 : 0;
                case Kind.Nuns: return k == SpotKind.Shrine ? 1.5 : k == SpotKind.Grave ? 1 : k == SpotKind.Talk ? 0.4 : 0;
                case Kind.Family: return k == SpotKind.Talk ? 1 : k == SpotKind.Shrine ? 0.6 : 0;
                default: return 0;
            }
        }

        private double Stay(SpotKind k)
        {
            switch (k)
            {
                case SpotKind.Lean: return _random.Range(20, 42);
                case SpotKind.Bench: return _random.Range(28, 55);
                case SpotKind.Talk: return _random.Range(20, 36);
                case SpotKind.Chop: case SpotKind.Carpenter: case SpotKind.Window: return _random.Range(26, 48);
                case SpotKind.Shrine: return _random.Range(14, 26);
                default: return _random.Range(12, 24);
            }
        }
    }
}
