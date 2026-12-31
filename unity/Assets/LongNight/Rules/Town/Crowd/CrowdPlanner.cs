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
    /// Errands are given out along the clock, by what a player would see: whenever a picture from <see cref="CrowdViews"/> shows fewer than
    /// the hour wants, somebody is sent there, out of a door that is near to it.
    /// </para>
    /// </summary>
    internal sealed partial class CrowdPlanner
    {
        /// <summary>How many should be in one picture at some seconds of the usual day, together with those who have a name.</summary>
        private static readonly (double At, double Many)[] Wanted = { (0, 2.5), (12, 3.5), (30, 6), (45, 6.8), (150, 6.8), (200, 7), (235, 7), (315, 6.6), (332, 4), (350, 2.5), (375, 0.9), (395, 0.3), (415, 0) };
        /// <summary>Of these, so many come out in the rain.</summary>
        private const double InRain = 0.68;
        private const int Bin = 5, Bins = 84;

        private readonly WorldMap _map;
        private readonly TownPlan _town;
        private readonly CrowdSpots _spots;
        /// <summary>When each door is in use, by those with a name and by the crowd itself.</summary>
        private readonly Dictionary<int, List<(double From, double To)>> _doors = new Dictionary<int, List<(double, double)>>();
        private readonly List<GroundPoint> _path = new List<GroundPoint>(), _line = new List<GroundPoint>();
        /// <summary>How many are in each picture in every five seconds, and how many of them would come in the rain as well.</summary>
        private readonly double[,] _out = new double[CrowdViews.All.Count, Bins], _hardy = new double[CrowdViews.All.Count, Bins];
        private bool _isMarket;
        /// <summary>Who is where in every five seconds, so that two of one look are not sent to the same corner.</summary>
        private readonly List<(GroundPoint At, int Washing)>?[] _looks = new List<(GroundPoint, int)>?[Bins * Looks];
        private const int Looks = 160;
        /// <summary>
        /// How many without a name are in the square in every five seconds. Most of those with a name are there as well, so nobody is added
        /// beyond <see cref="Full"/> unless a corner is nearly empty.
        /// </summary>
        private readonly double[] _inSquare = new double[Bins];
        private const double Full = 17;

        private DayCycle _cycle;
        private Rng _random = new Rng(1);
        private readonly List<CrowdMember> _members = new List<CrowdMember>();
        private readonly List<Party> _parties = new List<Party>();

        public CrowdPlanner(WorldMap map) : this(map, TownPlan.Of(map).WithPeople(), null, new SolidIndex(map)) { }

        /// <param name="grid">Open ground that nobody else searches at the same time, or null for one of its own.</param>
        public CrowdPlanner(WorldMap map, TownPlan town, TownGrid? grid, SolidIndex solids)
        {
            _map = map; _town = town; Solids = solids; Grid = grid!;
            if (grid == null) { Grid = new TownGrid(Solids, 0, 0, Gravehaven.WallRadius - 5, Gravehaven.SpawnX, Gravehaven.SpawnZ, ShopRoom.In(map), true); Grid.Strew(Litter.InTown); }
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
            public double FreeAt = -60, Speed = 1.1;
        }

        public CrowdPlan Make(int day, uint seed, DayCycle cycle)
        {
            CrowdPlan plan = Begin(day, seed, cycle);
            TownAffair affair = TownDay.AffairOf(day);
            _isMarket = affair == TownAffair.Market;
            Named(day); Physician(); Beg(); Gather(2); Mass(); Errands();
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
            _members.Clear(); _parties.Clear(); Array.Clear(_out, 0, _out.Length); Array.Clear(_hardy, 0, _hardy.Length); Array.Clear(_inSquare, 0, Bins); foreach (List<(GroundPoint, int)>? l in _looks) l?.Clear(); _worn.Clear(); Array.Clear(_asked, 0, 5); foreach (CrowdSpot s in _spots.All) s.Clear();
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

        /// <summary>Stand for "some man" and so on until <see cref="Found"/> gives them a look.</summary>
        private const int SomeMan = -1, SomeWoman = -2, SomeChild = -3, SomeAged = -4;
        private readonly int[] _asked = new int[5];
        private readonly HashSet<(int, int)> _worn = new HashSet<(int, int)>();
        private static int Man() => SomeMan;
        private static int Woman() => SomeWoman;

        /// <summary>
        /// One after another through all looks, so that there are as many of each as of every other. Every fifth number wears a look in the
        /// same washing, so a pair of both is given out only once as long as there are others.
        /// </summary>
        private int LookFor(int wish)
        {
            if (wish >= 0) return wish;
            int[] all = wish == SomeMan ? Men : wish == SomeWoman ? Women : wish == SomeChild ? Children : Aged;
            int n = _asked[-wish]++, washing = _members.Count % 5;
            for (int i = 0; i < all.Length; i++) { int look = all[(n * 5 + i) % all.Length]; if (_worn.Add((look, washing))) return look; }
            return all[n * 5 % all.Length];
        }
        private static readonly int[] Men = { 80, 81, 82, 83, 84, 85, 86, 87, 88, 89, 90, 91, 92, 93, 120, 121, 128, 129 }, Aged = { 106, 107, 108, 109, 130, 131 }, Children = { 112, 113, 114, 115, 116, 117, 132, 133 }, Women = { 94, 95, 96, 97, 98, 99, 100, 101, 102, 103, 104, 105, 122, 123, 124, 125, 126, 127 };

        private Party Found(Kind kind, double speed, params (int Look, double Right, double Behind)[] all)
        {
            var p = new Party { Kind = kind, Speed = speed, Members = new CrowdMember[all.Length], Door = -1 };
            double hardiness = _random.Next();
            for (int i = 0; i < all.Length; i++)
            {
                int look = LookFor(all[i].Look);
                CrowdMember m = p.Members[i] = Add(look, _parties.Count);
                m.Right = all[i].Right; m.Behind = all[i].Behind; m.Hardiness = hardiness; m.IsMan = look < 94 || Array.IndexOf(Men, look) >= 0; m.IsChild = Array.IndexOf(Children, look) >= 0; m.IsOld = Array.IndexOf(Aged, look) >= 0;
                p.Legs.Add(new List<CrowdLeg>());
            }
            _parties.Add(p);
            return p;
        }

        private void Gather(double many)
        {
            int N(int n) => (int)Math.Round(n * many);
            for (int i = 0; i < N(58); i++) Found(Kind.Alone, i % 17 == 5 ? 2.15 : _random.Range(0.98, 1.36), (i % 2 == 0 ? Man() : Woman(), _random.Range(0.05, 0.55), 0));
            for (int i = 0; i < 7; i++) Found(Kind.Alone, _random.Range(0.70, 0.82), (SomeAged, _random.Range(0.2, 0.6), 0));
            for (int i = 0; i < N(20); i++) Found(Kind.Friends, _random.Range(0.98, 1.18), (i % 3 == 0 ? Man() : Woman(), -0.42, 0), (i % 3 == 1 ? Woman() : Man(), 0.42, _random.Range(0, 0.35)));
            for (int i = 0; i < 4; i++) Found(Kind.OldMen, 0.76, (SomeAged, 0, 0), (Man(), -0.75, 0.55), (SomeAged, 0.78, 0.7));
            for (int i = 0; i < N(11); i++) Found(Kind.Mother, _random.Range(0.95, 1.05), (Woman(), -0.35, 0), (SomeChild, 0.45, _random.Range(-0.1, 0.4)));
            for (int i = 0; i < N(4); i++)
            {
                Party p = Found(Kind.Hamper, 0.94, (i % 2 == 0 ? Woman() : Man(), -0.62, 0), (Woman(), 0.62, 0)); p.Members[1].Leader = p.Members[0].Id; p.Members[0].Body = 0.62;
            }
            Found(Kind.Nuns, 0.92, (110, -0.4, 0), (111, 0.42, 0.25));
            for (int i = 0; i < 2; i++) Found(Kind.Family, 0.88, (Man(), -0.5, 0), (Woman(), 0.45, 0.3), (SomeChild, 0.0, 1.35), (SomeChild, 0.85, 1.6));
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

        /// <summary>Many of the same ways are asked for again and again, also on other days, and nothing in the town moves.</summary>
        private GroundPoint[]? Find(GroundPoint from, GroundPoint to)
        {
            (double, double, double, double) key = (from.X, from.Z, to.X, to.Z);
            if (_found.TryGetValue(key, out GroundPoint[]? way)) return way;
            if (_found.Count > 12000) _found.Clear();
            return _found[key] = Grid.TryFind(from.X, from.Z, to, _path) ? _path.ToArray() : null;
        }
        private readonly Dictionary<(double, double, double, double), GroundPoint[]?> _found = new Dictionary<(double, double, double, double), GroundPoint[]?>();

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
                    if (Find(from, next) is not GroundPoint[] found) return null;
                    foreach (GroundPoint p in found) if (_line[_line.Count - 1].DistanceTo(p.X, p.Z) > 0.05) _line.Add(p);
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

        private void Note(CrowdWay way, double start, double speed, double until, int many, bool isHardy = true, Party? who = null)
        {
            for (double t = Math.Max(0, start); t < until; t += Bin)
            {
                double s = (t - start) * speed;
                if ((way.From >= 0 && s < 2.4) || (way.To >= 0 && s > way.Length - 2.4)) continue;
                GroundPoint at = way.At(Math.Min(way.Length, s), out _);
                NoteAt(at, t, many, isHardy);
                int b = (int)(t / Bin);
                if (b >= Bins) return;
                if (at.DistanceTo(3, -4) < 24) _inSquare[b] += many;
                if (who != null) foreach (CrowdMember m in who.Members) (_looks[b * Looks + m.Look] ??= new List<(GroundPoint, int)>()).Add((at, m.Id % 5));
            }
        }

        private void NoteAt(GroundPoint at, double t, double many, bool isHardy)
        {
            int b = (int)(t / Bin);
            if (b < 0 || b >= Bins) return;
            for (int v = 0; v < CrowdViews.All.Count; v++)
            {
                if (!CrowdViews.Sees(CrowdViews.All[v], at.X, at.Z)) continue;
                _out[v, b] += many;
                if (isHardy) _hardy[v, b] += many;
            }
        }

        /// <summary>Those with a name are in the picture too. Nobody knows here how long each stop takes them, so they count for a part at each.</summary>
        private void Named(int day)
        {
            foreach (Timetable main in _town.Timetables)
            {
                Timetable t = main.For(day, Weather.Overcast), wet = main.For(day, Weather.Rain);
                if (t.Duties.Count == 0 || wet.Duties.Count == 0) continue;
                for (double at = 2; at < Bins * Bin; at += Bin)
                {
                    Duty d = t.Duties[t.At(at, _cycle)], w = wet.Duties[wet.At(at, _cycle)];
                    foreach (Stop s in d.Stops) NoteAt(s.At, at, 0.75 / d.Stops.Count, false);
                    foreach (Stop s in w.Stops) { int b = (int)(at / Bin); for (int v = 0; v < CrowdViews.All.Count; v++) if (CrowdViews.Sees(CrowdViews.All[v], s.At.X, s.At.Z)) _hardy[v, b] += 0.75 / w.Stops.Count; }
                }
            }
        }

        // --- Errands ---

        /// <summary>
        /// Goes through the day by the moments at which somebody is to arrive. A picture that will be too empty then gets a party that leaves its
        /// door just early enough.
        /// </summary>
        private void Errands()
        {
            for (double usual = 0; usual < 380; usual += 2.5)
            {
                double t = Sec(usual);
                _tried.Clear();
                for (int tries = 0; tries < 40; tries++)
                {
                    int where = Emptiest(t);
                    if (where < 0) break;
                    if (!Send(where, t)) _tried.Add(where);
                }
            }
        }
        private readonly HashSet<int> _tried = new HashSet<int>();

        /// <summary>How many are missing from a picture in the time after a moment.</summary>
        private double Missing(int view, double t, double[,] seen, double share)
        {
            CrowdView v = CrowdViews.All[view];
            double miss = 0, worst = 0; int n = 0;
            for (double at = Math.Max(0, t); at < t + 24; at += Bin)
            {
                int b = Math.Min(Bins - 1, (int)(at / Bin));
                double want = Want(at) * v.Share * share * (_isMarket && v.Quarter == Quarter.Square ? 1.2 : 1);
                if (v.Quarter == Quarter.Square && share == 1 && _inSquare[b] > (_isMarket ? Full + 4 : Full)) want = Math.Min(want, 3.6);
                double lacks = want - seen[view, b];
                miss += lacks; worst = Math.Max(worst, lacks - want * 0.4); n++;
            }
            // A moment with hardly anybody weighs as much as a long time with a few too few.
            return miss / n + worst * 0.6;
        }

        private int Emptiest(double t)
        {
            int where = -1; double worst = 0;
            for (int v = 0; v < CrowdViews.All.Count; v++)
            {
                if (_tried.Contains(v)) continue;
                double miss = Missing(v, t, _out, 1);
                if (miss <= 0.4) continue;
                miss /= 0.3 + CrowdViews.All[v].Share;
                if (miss > worst) { worst = miss; where = v; }
            }
            return where;
        }

        /// <summary>The picture that they go to next, one that is not far and has too few people in it. Or -1, and they go home.</summary>
        private int Next(GroundPoint from, double t, double speed)
        {
            int best = -1; double most = 0;
            for (int v = 0; v < CrowdViews.All.Count; v++)
            {
                double d = from.DistanceTo(CrowdViews.All[v].X, CrowdViews.All[v].Z), score = (Missing(v, t + d / speed, _out, 1) - 0.3) / (1 + d / 14) * _random.Range(0.6, 1.4);
                if (score > most) { most = score; best = v; }
            }
            return best;
        }

        /// <summary>For so long they have to be indoors before they may come out of another house. Behind the houses all yards are joined.</summary>
        private const double ThroughYards = 40;

        private readonly HashSet<Party> _refused = new HashSet<Party>();

        private bool Send(int view, double t)
        {
            double mx = CrowdViews.All[view].X, mz = CrowdViews.All[view].Z;
            int near = DoorNear(mx, mz, t - 15);
            if (near < 0) return false;
            double way = _town.Houses[near].Step.DistanceTo(mx, mz);
            _refused.Clear();
            for (int parties = 0; parties < 6; parties++)
            {
                Party? best = null;
                double least = double.PositiveInfinity;
                foreach (Party p in _parties)
                {
                    if (p.FreeAt > t - 8 || p.Members[0].IsSolemn || _refused.Contains(p)) continue;
                    double l = p.Door < 0 || p.FreeAt < t - ThroughYards ? way : _town.Houses[p.Door].Step.DistanceTo(mx, mz);
                    if (l > Math.Max(30, way) || p.FreeAt > t - 3 - l * 1.1 / p.Speed) continue;
                    // Those who have been in for long come first.
                    l = (8 + l) / (20 + Math.Min(120, t - p.FreeAt)) * _random.Range(0.5, 1.8);
                    if (HasTwin(p, new GroundPoint(mx, mz), t, t + 25)) l *= 3;
                    if (l < least) { least = l; best = p; }
                }
                if (best == null) return false;
                int door = best.Door;
                if (door < 0 || best.FreeAt < t - ThroughYards) best.Door = parties == 0 ? near : DoorNear(mx, mz, t - 15);
                if (best.Door < 0) { best.Door = door; return false; }
                for (int tries = 0; tries < 2; tries++) if (TryErrand(best, view, t, parties < 3 ? 4 : parties < 5 ? 12 : 40)) return true;
                best.Door = door; _refused.Add(best);
            }
            return false;
        }

        /// <summary>Out of the door, to one place after another, and in by a door again before the streets have to be empty.</summary>
        /// <param name="t">When they are to be at the first place.</param>
        /// <param name="patience">For so many seconds they may be near somebody who looks the same.</param>
        private bool TryErrand(Party p, int where, double t, double patience)
        {
            double late = Sec(414);
            int door = p.Door;
            GroundPoint at = _town.Houses[door].Step;
            bool isBrief = p.Kind == Kind.Alone && !p.Members[0].IsOld && CrowdViews.Sees(CrowdViews.All[where], at.X, at.Z) && _random.Next() < (t < Sec(50) ? 0.5 : 0.3);
            // Enough of those in every picture come out in the rain. They keep to doorways and awnings.
            bool isHardy = Missing(where, t, _hardy, InRain) > 0.3;
            var ways = new List<(double Start, CrowdWay Way, double Speed, CrowdSpot Spot, double Until)>();
            double now = double.NaN, leaves = double.NaN, speed = p.Speed;
            int stops = isBrief ? 1 : t > Sec(300) ? 1 : 1 + _random.Index(3), view = where;
            if (p.Kind == Kind.Hamper)
            {
                stops = 0; now = leaves = t - 9;
                if (now < p.FreeAt) return false;
            }
            for (int i = 0; i < stops; i++)
            {
                CrowdSpot? s = null; double stays = _random.Range(14, 40);
                if (isBrief) { foreach (CrowdSpot o in _spots.All) if (o.Kind == SpotKind.Doorstep && o.Door == door) s = o; }
                else s = Choose(p, view, at, i == 0 ? t - 14 : now, speed, isHardy, out stays);
                // What is known without looking for the way is asked first, because looking for it is what takes time.
                if (s == null || (i == 0 && (t + stays + 30 > late || !s.IsFree(t - 3, t + stays + 2) || t - at.DistanceTo(s.At.X, s.At.Z) / speed - 1.2 < Math.Max(p.FreeAt, -30)))) { if (i == 0) return false; break; }
                if (Way(at, s.At, i == 0 ? door : -1) is not CrowdWay w) { if (i == 0) return false; break; }
                double takes = w.Length / speed + 1.2, there = i == 0 ? t : now + takes;
                if (i == 0 && t - takes < Math.Max(p.FreeAt, -30)) return false;
                if (there + stays + 30 > late || !s.IsFree(there - 3, there + stays + 2)) { if (i == 0) return false; break; }
                if (i == 0) leaves = now = t - takes;
                ways.Add((now, w, speed, s, there + stays)); at = s.At; now = there + stays;
                if ((view = Next(at, now, speed)) < 0) break;
            }
            if (!IsOpen(_town.Houses[door], leaves)) return false;
            // Home, or to whoever lives here.
            int into = isBrief ? door : p.Kind == Kind.Hamper ? DoorIn(where, now, door) : DoorNear(at.X, at.Z, now, _random.Next() < 0.5 ? -1 : door);
            if (into < 0) return false;
            double hurry = now > Sec(326) ? speed * 1.28 : speed;
            if (Way(at, default, ways.Count == 0 ? door : -1, into) is not CrowdWay back) return false;
            if (p.Kind == Kind.Hamper && !IsWide(back = Widened(back, 1), 0.92)) return false;
            double ends = now + back.Length / hurry;
            if (ends > late || !IsOpen(_town.Houses[into], ends)) return false;

            double twins = MeetsTwins(p, back, now, hurry, ends);
            foreach ((double start, CrowdWay way, double pace, CrowdSpot _, double until) in ways) twins += MeetsTwins(p, way, start, pace, until);
            if (twins > patience) return false;

            UseDoor(door, leaves - 5, leaves + 5 + p.Members.Length * 1.5); UseDoor(into, ends - 5, ends + 5 + p.Members.Length * 1.5);
            string? load = LoadOf(p);
            double hardiness = isHardy ? _random.Next() * 0.6 : 0.6 + _random.Next() * 0.4;
            int first = p.Legs[0].Count;
            foreach ((double start, CrowdWay way, double pace, CrowdSpot spot, double until) in ways)
            {
                spot.Take(way.Length / pace + start - 2, until + 3);
                Do(p, start, way, pace, spot, until, load);
                Note(way, start, pace, until, p.Members.Length, isHardy, p);
            }
            Go(p, now, back, hurry, i => { GroundPoint end = back.At(back.Length, out double yaw); return (end, yaw, Array.Empty<CrowdAct>(), PropOf(p, i, load), null); });
            Note(back, now, hurry, ends, p.Members.Length, isHardy, p);
            foreach (List<CrowdLeg> legs in p.Legs) for (int i = first; i < legs.Count; i++) legs[i].Hardiness = hardiness;
            p.Door = into; p.FreeAt = ends + 6 + _random.Range(0, 20) + MostBehind(p);
            return true;
        }

        private static double MostBehind(Party p) { double m = 0; foreach (CrowdMember a in p.Members) m = Math.Max(m, a.Behind); return m; }

        private int DoorIn(int view, double t, int not) => DoorNear(CrowdViews.All[view].X + _random.Range(-9, 9), CrowdViews.All[view].Z + _random.Range(-9, 9), t, not);

        /// <summary>0 when nobody near looks like one of them, 1 when somebody has the same look, and 2 when it is in the same washing too.</summary>
        private int Twins(Party p, GroundPoint at, int bin)
        {
            int worst = 0;
            foreach (CrowdMember m in p.Members)
            {
                List<(GroundPoint At, int Washing)>? all = _looks[bin * Looks + m.Look];
                if (all == null) continue;
                foreach ((GroundPoint o, int washing) in all) if (Math.Abs(o.X - at.X) <= 13 && Math.Abs(o.Z - at.Z) <= 13) { if (washing == m.Id % 5) return 2; worst = 1; }
            }
            return worst;
        }

        /// <summary>For so many seconds of this walk and the stop after it somebody who looks the same is near.</summary>
        private double MeetsTwins(Party p, CrowdWay way, double start, double speed, double until)
        {
            double n = 0;
            for (double t = Math.Max(0, start); t < until && t < Bins * Bin; t += Bin)
            {
                int k = Twins(p, way.At(Math.Min(way.Length, (t - start) * speed), out _), (int)(t / Bin));
                n += k == 2 ? Bin * 12 : k * Bin;
            }
            return n;
        }

        /// <summary>Somebody who looks the same is near there at the time.</summary>
        private bool HasTwin(Party p, GroundPoint at, double from, double to)
        {
            for (int b = Math.Max(0, (int)(from / Bin)); b < Bins && b * Bin < to; b++) if (Twins(p, at, b) > 0) return true;
            return false;
        }

        /// <summary>Somewhere in this picture that suits them and is free when they come. Near is better than far.</summary>
        private CrowdSpot? Choose(Party p, int view, GroundPoint from, double now, double speed, bool isHardy, out double stays)
        {
            CrowdView v = CrowdViews.All[view];
            CrowdSpot? best = null;
            double most = 0; stays = 0;
            foreach (CrowdSpot s in _spots.All)
            {
                double likes = Likes(p, s.Kind, now);
                if (likes <= 0) continue;
                double d = s.At.DistanceTo(from.X, from.Z);
                if (d < 3) continue;
                double score = likes * _random.Next() / (1 + d / 45) * (CrowdViews.Sees(v, s.At.X, s.At.Z) ? 1 : s.Quarter == v.Quarter ? 0.05 : 0.004) * (isHardy && s.IsSheltered ? 2.5 : 1), there = now + d * 1.15 / speed;
                if (score <= most || !s.IsFree(there - 8, there + 30)) continue;
                if (HasTwin(p, s.At, there, there + 30)) { score *= 0.08; if (score <= most) continue; }
                most = score; best = s;
            }
            if (best != null) stays = Stay(best.Kind);
            return best;
        }

        private double Likes(Party p, SpotKind k, double now)
        {
            bool isMan = p.Members[0].IsMan, isOld = p.Members[0].IsOld, dawn = now < Sec(55), late = now > Sec(300);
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
                case SpotKind.Lean: return _random.Range(26, 55);
                case SpotKind.Bench: return _random.Range(35, 80);
                case SpotKind.Talk: return _random.Range(28, 58);
                case SpotKind.Chop: case SpotKind.Carpenter: case SpotKind.Window: return _random.Range(34, 70);
                case SpotKind.Shrine: return _random.Range(18, 34);
                default: return _random.Range(16, 32);
            }
        }
    }
}
