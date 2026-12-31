#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// The small life around one player: crows on the dead, rats between crates, deer at the edge of the trees, moths at
    /// the lamps, frogs by the river and bats at dusk. It is played on each client and never sent. The seed comes from
    /// the server, so companions find the same flock in the same field.
    /// <list type="bullet">
    /// <item>Each kind has its hours, its weather and its places.</item>
    /// <item>Nothing appears or vanishes in view. Animals are there before the player comes near, or they come from the
    /// sky, from under a crate or out of the water.</item>
    /// <item>Before a beast comes they stop calling, and then they go.</item>
    /// </list>
    /// Call <see cref="Step"/> once a frame, and draw what <see cref="Shown"/> gives. It makes no garbage.
    /// </summary>
    public sealed partial class WildLife
    {
        /// <summary>The camera sees less far than <see cref="Hidden"/>. Animals come and go beyond it.</summary>
        public const double Hidden = 38;
        private const double Outer = 62, Gone = 74;
        private const int Cell = 22, Most = 116;
        private const double Fixed = 1.0 / 30;
        /// <summary>From here on nothing new comes, and a little later everything that is left goes.</summary>
        private const double Uneasy = 0.3, Fled = 0.5;

        private readonly WorldMap _map;
        private readonly IPhysics _physics;
        private readonly uint _seed;
        private readonly TownPlan _town;
        private readonly Animal[] _animals = new Animal[Most];
        /// <summary>The same one step ago, for pictures between two steps.</summary>
        private readonly Animal[] _before = new Animal[Most];
        private readonly Group[] _groups = new Group[40];
        /// <summary>Places that have been left in this watch, so that a flock does not come back while somebody looks.</summary>
        private readonly long[] _left = new long[64];
        private readonly List<AnimalCall> _calls = new List<AnimalCall>(8);
        private WildFacts _now;
        private double _owed, _untilLook, _lastX, _lastZ;
        private int _lastId, _nextLeft, _scan;
        private bool _hasBegun;

        public WildLife(WorldMap map, IPhysics physics, uint seed) { _map = map; _physics = physics; _seed = seed; _town = TownPlan.Of(map); }

        private struct Group
        {
            public bool IsUsed, IsLeaving;
            public AnimalKind Kind;
            public long Place;
            public double X, Z, Y;
            public int Count;
            public double UntilCall;
            /// <summary>Seconds for which a flock of pigeons stays in the air.</summary>
            public double Up;
        }

        /// <summary>How many places of <see cref="this"/> to look at. Only those with <see cref="Animal.IsVisible"/> are to be drawn.</summary>
        public int Count => Most;
        /// <summary>Size 0 means that there is no animal here.</summary>
        public ref readonly Animal this[int i] => ref _animals[i];
        /// <summary>
        /// The same as it should be drawn in this frame. Animals live in steps of a thirtieth of a second, and a picture
        /// that showed only those would stutter on any faster screen.
        /// </summary>
        public Animal Shown(int i)
        {
            Animal b = _animals[i];
            ref readonly Animal a = ref _before[i];
            if (a.Id != b.Id || a.Size <= 0 || b.Size <= 0 || !a.IsVisible) return b;
            double t = GameMath.Clamp(_owed / Fixed);
            b.X = GameMath.Lerp(a.X, b.X, t); b.Y = GameMath.Lerp(a.Y, b.Y, t); b.Z = GameMath.Lerp(a.Z, b.Z, t);
            b.Yaw = GameMath.WrapAngle(a.Yaw + GameMath.WrapAngle(b.Yaw - a.Yaw) * t);
            b.Speed = GameMath.Lerp(a.Speed, b.Speed, t); b.Size = GameMath.Lerp(a.Size, b.Size, t); b.ActTime += _owed;
            return b;
        }
        /// <summary>Sounds made during the last <see cref="Step"/>.</summary>
        public IReadOnlyList<AnimalCall> Calls => _calls;

        public int CountOf(AnimalKind kind) { int n = 0; for (int i = 0; i < Most; i++) if (_animals[i].Size > 0 && _animals[i].Kind == kind) n++; return n; }

        public void Step(double dt, in WildFacts facts)
        {
            _calls.Clear();
            _now = facts;
            // Somebody who wakes elsewhere sees a place that has been going on without them.
            bool jumped = !_hasBegun || GameMath.Distance(facts.X, facts.Z, _lastX, _lastZ) > 25;
            _lastX = facts.X; _lastZ = facts.Z; _hasBegun = true;
            if (jumped) { Array.Clear(_animals, 0, Most); Array.Clear(_before, 0, Most); Array.Clear(_groups, 0, _groups.Length); Populate(0); }
            _owed = Math.Min(_owed + dt, 0.2);
            for (; _owed >= Fixed; _owed -= Fixed) Tick();
        }

        private void Tick()
        {
            Array.Copy(_animals, _before, Most);
            if ((_untilLook -= Fixed) < 0) { _untilLook = 0.4; Populate(Hidden); }
            for (int g = 0; g < _groups.Length; g++) if (_groups[g].IsUsed) StepGroup(g);
            for (int i = 0; i < Most; i++) if (_animals[i].Size > 0) StepAnimal(ref _animals[i]);
        }

        // --- Who lives where, and when ---

        /// <summary>Four watches a day. Whoever is driven off in one may be back in the next.</summary>
        private int Watch => _now.Day * 4 + (int)Hour.At(_now.Seconds, _now.Cycle).Part;

        private void Populate(double from)
        {
            if (_now.Hush > Uneasy) return;
            Haunted(from);
            int x0 = (int)Math.Floor((_now.X - Outer) / Cell), x1 = (int)Math.Floor((_now.X + Outer) / Cell), z0 = (int)Math.Floor((_now.Z - Outer) / Cell), z1 = (int)Math.Floor((_now.Z + Outer) / Cell);
            for (int ix = x0; ix <= x1; ix++)
            {
                for (int iz = z0; iz <= z1; iz++)
                {
                    long place = Place(ix, iz);
                    if (IsKnown(place)) continue;
                    var dice = new Dice(Mix(_seed, ix, iz, Watch));
                    double x = (ix + dice.Next()) * Cell, z = (iz + dice.Next()) * Cell, d = GameMath.Distance(x, z, _now.X, _now.Z);
                    if (d < from || d > Outer) continue;
                    if (!TryChoose(ref dice, ref x, ref z, out AnimalKind kind, out int count)) continue;
                    // A place that was found close by may lie in view after all.
                    if (GameMath.Distance(x, z, _now.X, _now.Z) < from && kind != AnimalKind.Rat && kind != AnimalKind.Bat && kind != AnimalKind.Moth) continue;
                    Settle(place, kind, x, z, count, ref dice, from == 0);
                }
            }
        }

        private long Place(int ix, int iz) => ((long)Watch << 40) ^ ((long)(ix + 32768) << 20) ^ (uint)(iz + 32768);

        private bool IsKnown(long place)
        {
            for (int g = 0; g < _groups.Length; g++) if (_groups[g].IsUsed && _groups[g].Place == place) return true;
            for (int i = 0; i < _left.Length; i++) if (_left[i] == place) return true;
            return false;
        }

        private bool TryChoose(ref Dice dice, ref double x, ref double z, out AnimalKind kind, out int count)
        {
            Hour h = Hour.At(_now.Seconds, _now.Cycle);
            double roll = dice.Next(), many = dice.Next();
            kind = default; count = 0;
            bool city = _map.RegionAt(x, z) == Region.Gravehaven, storm = _now.Weather == Weather.Storm, wet = storm || _now.Weather == Weather.Rain;
            bool byDay = h.Part == DayPart.Day || (h.Part == DayPart.Dawn && h.Share > 0.35) || (h.Part == DayPart.Dusk && h.Share < 0.35), byNight = !byDay;

            // Rats and moths share the street, so the same roll decides between them.
            if (byNight && roll < (city ? 0.5 : 0.2) && PropNear(ref x, ref z, s_ratHole)) { kind = AnimalKind.Rat; count = 1 + (int)(many * 2.6); return true; }
            if (byNight && !wet && roll < 0.85 && LampNear(ref x, ref z)) { kind = AnimalKind.Moth; count = 3 + (int)(many * 5); return true; }
            if (h.Part == DayPart.Dusk && h.Share > 0.15 || h.Part == DayPart.Night && (h.Share < 0.35 || h.Share > 0.85))
                if (!wet && roll > 0.86 && _map.RegionAt(x, z) != Region.Abbey) { kind = AnimalKind.Bat; count = 2 + (int)(many * 3); return true; }
            if (byNight && _map.Terrain.RiverDistance(x, z) < 26 && BankNear(ref x, ref z)) { kind = AnimalKind.Frog; count = 2 + (int)(many * (wet ? 5 : 3)); return roll < 0.9; }
            if (storm) return false;
            if (byDay && PropNear(ref x, ref z, s_carrion)) { kind = AnimalKind.Crow; count = 2 + (int)(many * 5); return roll < 0.55 && IsOpen(ref x, ref z, 0.4); }
            if (byDay && !city && roll < 0.08) { kind = AnimalKind.Crow; count = 1 + (int)(many * 4); return IsOpen(ref x, ref z, 0.4); }
            // Deer graze where the trees begin, and only while the light is low.
            bool low = h.Part == DayPart.Dawn || h.Part == DayPart.Dusk && h.Share < 0.8 || h.Part == DayPart.Day && (h.Share < 0.12 || h.Share > 0.9);
            if (!low || city || roll > 0.5) return false;
            double forest = _map.Forest(x, z);
            if (forest < 0.12 || forest > 0.75 || _map.IsSanctuary(x, z) || (_map.Terrain.Road.TryNearest(x, z, out RoadHit road) && road.Distance < 14)) return false;
            kind = AnimalKind.Deer; count = 1 + (int)(many * 2.8);
            return IsOpen(ref x, ref z, 0.9);
        }

        private static bool IsRatHole(string kind) => kind == "crates" || kind == "barrel" || kind == "sacks" || kind == "coffins" || kind == "m_clutter" || kind == "woodpile" || kind == "wagon";
        private static bool IsCarrion(string kind) => kind == "gibbet" || kind == "deadcart" || kind == "crosses" || kind == "cage" || kind == "wheelpole" || kind == "fallen" || kind == "cross" || kind == "tomb" || kind == "wagon";

        private static readonly Func<string, bool> s_ratHole = IsRatHole, s_carrion = IsCarrion;

        private bool PropNear(ref double x, ref double z, Func<string, bool> which)
        {
            IReadOnlyList<Placement> placed = _map.SettledIn(Chunk.At(x, z));
            double least = Cell * 0.8, bx = 0, bz = 0;
            bool found = false;
            for (int i = 0; i < placed.Count; i++)
            {
                Placement p = placed[i];
                double d = GameMath.Distance(p.X, p.Z, x, z);
                if (d >= least || !which(p.Kind)) continue;
                least = d; bx = p.X; bz = p.Z; found = true;
            }
            if (found) { x = bx; z = bz; }
            return found;
        }

        private bool LampNear(ref double x, ref double z)
        {
            IReadOnlyList<StreetLamp> lamps = _town.Lamps;
            for (int i = 0; i < lamps.Count; i++)
            {
                Placement l = lamps[i].Lamp;
                if (GameMath.Distance(l.X, l.Z, x, z) > Cell * 0.7 || (_now.Town != null && !_now.Town.Lamps[i])) continue;
                x = l.X; z = l.Z;
                return true;
            }
            return false;
        }

        private bool BankNear(ref double x, ref double z)
        {
            // Downhill towards the water, until there is a hand's breadth of bank left.
            for (int i = 0; i < 24; i++)
            {
                double d = _map.Terrain.RiverDistance(x, z);
                if (d < 9.5) return !_map.Terrain.IsInRiver(x, z) && !_physics.IsBlocked(x, z, 0.2);
                double dx = _map.Terrain.RiverDistance(x + 0.5, z) - d, dz = _map.Terrain.RiverDistance(x, z + 0.5) - d, l = StableMath.Hypot(dx, dz);
                if (l < 1e-6) return false;
                x -= dx / l; z -= dz / l;
            }
            return false;
        }

        private bool IsOpen(ref double x, ref double z, double radius)
        {
            for (int i = 0; i < 9; i++)
            {
                double a = i * 2.4, r = i * 0.55, px = x + StableMath.Sin(a) * r, pz = z + StableMath.Cos(a) * r;
                if (_physics.IsBlocked(px, pz, radius) || _map.Terrain.Slope(px, pz) > 0.7) continue;
                x = px; z = pz;
                return true;
            }
            return false;
        }

        private void Settle(long place, AnimalKind kind, double x, double z, int count, ref Dice dice, bool isBeginning)
        {
            int g = 0;
            while (g < _groups.Length && _groups[g].IsUsed) g++;
            if (g == _groups.Length) return;
            _groups[g] = new Group { IsUsed = true, Kind = kind, Place = place, X = x, Z = z, Y = _physics.GroundHeight(x, z), Count = count, UntilCall = 1 + dice.Next() * 6 };
            for (int k = 0; k < count; k++) Bear(g, ref dice, isBeginning);
        }

        // --- Groups ---

        private void StepGroup(int g)
        {
            ref Group q = ref _groups[g];
            double d = GameMath.Distance(q.X, q.Z, _now.X, _now.Z);
            int alive = 0;
            for (int i = 0; i < Most; i++) if (_animals[i].Size > 0 && _animals[i].Group == g) alive++;
            if (alive == 0 || d > Gone) { Forget(g); return; }
            if (q.Kind == AnimalKind.Pigeon) StepFlock(ref q, d);
            if (!q.IsLeaving && (_now.Hush > Fled || !IsTheirHour(q.Kind) || IsDisturbed(q, d))) { q.IsLeaving = true; Remember(q.Place); Alarm(g); }
            // They fall silent long before they go.
            if (q.IsLeaving || (q.UntilCall -= Fixed) > 0) return;
            q.UntilCall = CallEvery(q.Kind) * (0.5 + Chance(g));
            if (_now.Hush < 0.12 && d < 60 && !(q.Kind == AnimalKind.Frog && d < 7)) _calls.Add(new AnimalCall(q.Kind, q.X, q.Y + (q.Kind == AnimalKind.Bat ? 6 : 0.4), q.Z));
        }

        private double CallEvery(AnimalKind kind)
        {
            switch (kind)
            {
                case AnimalKind.Crow: return 9;
                case AnimalKind.Frog: return 2.6;
                case AnimalKind.Rat: return 14;
                case AnimalKind.Bat: return 7;
                case AnimalKind.Deer: return 40;
                case AnimalKind.Pigeon: return double.PositiveInfinity;
                case AnimalKind.Hen: return 8;
                case AnimalKind.Dog: return IsCurfew ? 5 : 26;
                case AnimalKind.Cat: return 45;
                default: return double.PositiveInfinity;
            }
        }

        private bool IsTheirHour(AnimalKind kind)
        {
            Hour h = Hour.At(_now.Seconds, _now.Cycle);
            bool day = h.Part == DayPart.Day && h.Share > 0.03 && h.Share < 0.97, wet = _now.Weather == Weather.Rain || _now.Weather == Weather.Storm;
            switch (kind)
            {
                case AnimalKind.Crow: return h.Part != DayPart.Night && !(h.Part == DayPart.Dusk && h.Share > 0.6) && _now.Weather != Weather.Storm;
                case AnimalKind.Rat: case AnimalKind.Frog: return !day;
                case AnimalKind.Moth: return !day && !wet;
                case AnimalKind.Bat: return !day && !wet;
                case AnimalKind.Pigeon: case AnimalKind.Dog: case AnimalKind.Cat: case AnimalKind.Hen: return IsAbout(kind, h);
                default: return h.Part != DayPart.Night && !(h.Part == DayPart.Day && h.Share > 0.2 && h.Share < 0.85) && _now.Weather != Weather.Storm;
            }
        }

        /// <summary>How near is too near. Running doubles it, creeping halves it, and a lantern warns the shy.</summary>
        private bool IsDisturbed(in Group q, double d)
        {
            double reach;
            switch (q.Kind)
            {
                case AnimalKind.Crow: reach = 7; break;
                case AnimalKind.Deer: reach = _now.Lantern ? 22 : 16; break;
                case AnimalKind.Frog: reach = 3; break;
                case AnimalKind.Rat: reach = 3.4; break;
                case AnimalKind.Cat: reach = 2.1; break;
                default: return false;
            }
            double loud = _now.Alarm ? 3 : _now.Speed > 4.5 ? 1.9 : _now.Speed < 0.3 ? 0.7 : _now.Crouched ? 0.5 : 1;
            return d < reach * loud;
        }

        private void Remember(long place) { _left[_nextLeft] = place; _nextLeft = (_nextLeft + 1) % _left.Length; }

        private void Forget(int g)
        {
            _groups[g].IsUsed = false;
            for (int i = 0; i < Most; i++) if (_animals[i].Group == g) _animals[i].Size = 0;
        }

        // --- Chance ---

        private double Chance(int salt) => Noise.Hash(++_scan, salt, unchecked((int)_seed));

        private static uint Mix(uint seed, int a, int b, int c)
        {
            unchecked
            {
                uint h = seed ^ 0x9e3779b9u;
                h = (h ^ (uint)a) * 0x85ebca6bu; h ^= h >> 13;
                h = (h ^ (uint)b) * 0xc2b2ae35u; h ^= h >> 16;
                h = (h ^ (uint)c) * 0x27d4eb2fu; h ^= h >> 15;
                return h;
            }
        }

        /// <summary>The numbers of <see cref="Rng"/> without an object for each place.</summary>
        private struct Dice
        {
            private uint _state;
            public Dice(uint seed) => _state = seed;
            public double Next()
            {
                unchecked
                {
                    _state += 0x6d2b79f5u;
                    uint a = _state, t = (a ^ (a >> 15)) * (1u | a);
                    t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
                    return (t ^ (t >> 14)) / 4294967296.0;
                }
            }
        }
    }
}
