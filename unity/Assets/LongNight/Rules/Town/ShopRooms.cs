#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LongNight.Rules
{
    /// <summary>
    /// The room of a shop that can be entered: its walls, its furniture, its door, and the places where people stand in it.
    /// tools/unity/shops/shops.ts holds one table for the picture and for this, so what is seen and what is solid agree.
    /// The world of the recordings has none of them: there every house is one solid.
    /// </summary>
    public sealed partial class ShopRoom
    {
        /// <summary>A place to stand, the way to face there, and what to do.</summary>
        internal readonly struct Place
        {
            public readonly double X, Z, Yaw;
            public readonly string Act, Prop;
            public Place(double x, double z, double yaw, string act = Pastime.Stand, string prop = "") { X = x; Z = z; Yaw = yaw; Act = act; Prop = prop; }
        }

        /// <summary>A solid from the floor up.</summary>
        internal readonly struct Block
        {
            public readonly bool IsRound;
            public readonly double X, Z, HalfX, HalfZ, Top;
            private Block(bool isRound, double x, double z, double halfX, double halfZ, double top) { IsRound = isRound; X = x; Z = z; HalfX = halfX; HalfZ = halfZ; Top = top; }
            public static Block Box(double x, double z, double halfX, double halfZ, double top) => new Block(false, x, z, halfX, halfZ, top);
            public static Block Round(double x, double z, double radius, double top) => new Block(true, x, z, radius, radius, top);
        }

        private static readonly ConditionalWeakTable<WorldMap, ShopRoom[]> Known = new ConditionalWeakTable<WorldMap, ShopRoom[]>();

        private readonly string _house;
        private readonly double _x0, _x1, _z0, _z1, _front;
        private readonly Block[] _blocks;
        /// <summary>The leaves of the front door where they stand open, square to the front.</summary>
        private readonly Block[] _leaves;
        private readonly Place _counter, _buyer, _latch, _back;
        private readonly Place[] _works, _looks, _seats;
        private Placement? _placed;
        private List<GroundPoint>? _nodes;
        private bool[]? _sees;

        private ShopRoom(ShopId shop, string house, double x0, double x1, double z0, double z1, double front, double doorAt, double doorWidth, bool isOpen,
            Place counter, Place buyer, Place latch, Place back, Place[] works, Place[] looks, Place[] seats, Block[] blocks)
        {
            Shop = shop; _house = house; _x0 = x0; _x1 = x1; _z0 = z0; _z1 = z1; _front = front; DoorAt = doorAt; DoorWidth = doorWidth; IsWorkshop = isOpen;
            _counter = counter; _buyer = buyer; _latch = latch; _back = back; _works = works; _looks = looks; _seats = seats; _blocks = blocks;
            double z = front - Hung - doorWidth / 4;
            _leaves = isOpen ? Array.Empty<Block>() : new[] { Block.Box(doorAt - doorWidth / 2, z, LeafHalf, doorWidth / 4, LeafTop), Block.Box(doorAt + doorWidth / 2, z, LeafHalf, doorWidth / 4, LeafTop) };
        }

        /// <summary>How far behind the face of the wall a door hangs, half the thickness of a leaf with its irons, and its height.</summary>
        private const double Hung = 0.17, LeafHalf = 0.045, LeafTop = 2.2;

        public ShopId Shop { get; }
        /// <summary>Middle of the front door along the front of the house, and its width.</summary>
        public double DoorAt { get; }
        public double DoorWidth { get; }
        /// <summary>A workshop with an open side. It has no door that could be shut.</summary>
        public bool IsWorkshop { get; }
        public Placement House => _placed ?? throw new InvalidOperationException("This room stands in no world.");

        /// <summary>The look of whoever keeps a shop, by which a client knows the trader among those in the room. A test compares it with the people.</summary>
        public static int LookOfKeeper(ShopId shop) => shop switch
        {
            ShopId.Apothecary => 2, ShopId.Smith => 3, ShopId.Innkeep => 4, ShopId.Baker => 70, ShopId.Merchant => 71, ShopId.Pawnbroker => 72, ShopId.Chandler => 73, _ => -1,
        };

        /// <summary>Every shop of a world that can be entered. None in a bare one.</summary>
        public static IReadOnlyList<ShopRoom> In(WorldMap map)
        {
            if (!map.HasRooms) return Array.Empty<ShopRoom>();
            lock (Known)
            {
                if (Known.TryGetValue(map, out ShopRoom[]? rooms)) return rooms;
                rooms = s_all.Select(r => (Room: r, House: map.Settlements.FirstOrDefault(p => p.Id == r._house))).Where(r => r.House != null).Select(r => r.Room.At(r.House!)).ToArray();
                Known.Add(map, rooms);
                return rooms;
            }
        }

        private ShopRoom At(Placement house) =>
            new ShopRoom(Shop, _house, _x0, _x1, _z0, _z1, _front, DoorAt, DoorWidth, IsWorkshop, _counter, _buyer, _latch, _back, _works, _looks, _seats, _blocks) { _placed = house };

        /// <summary>
        /// Adds the solids of a house with a room in it, or of what stands in a workshop, which comes on top of its own solids.
        /// False when there is nothing of the kind.
        /// </summary>
        internal static bool AddSolids(Placement p, List<Solid> into, bool isWorkshop)
        {
            if (p.Kind != "house" && p.Kind != "forge") return false;
            foreach (ShopRoom r in s_all)
            {
                if (r.IsWorkshop != isWorkshop || r._house != p.Id) continue;
                var shape = new LocalSolids(p, into);
                foreach (Block b in r._blocks)
                {
                    if (!b.IsRound) { shape.Box(b.X, b.Top / 2, b.Z, b.HalfX, b.Top / 2, b.HalfZ); continue; }
                    GroundPoint at = GroundPoint.FromLocal(p.X, p.Z, p.Yaw, b.X, b.Z);
                    into.Add(Solid.Cylinder(at.X, p.Y + b.Top / 2, at.Z, b.HalfX, b.Top / 2));
                }
                return true;
            }
            return false;
        }

        // --- Where things are ---

        private GroundPoint World(double x, double z) => GroundPoint.FromLocal(House.X, House.Z, House.Yaw, x, z);
        internal GroundPoint PointOf(in Place p) => World(p.X, p.Z);
        internal double YawOf(in Place p) => GameMath.WrapAngle(House.Yaw + p.Yaw);

        private void ToLocal(double x, double z, out double lx, out double lz)
        {
            double s = StableMath.Sin(House.Yaw), c = StableMath.Cos(House.Yaw), dx = x - House.X, dz = z - House.Z;
            lx = dx * c - dz * s; lz = dx * s + dz * c;
        }

        internal Place Counter => _counter;
        internal Place Buyer => _buyer;
        internal Place Latch => _latch;
        internal IReadOnlyList<Place> Works => _works;
        internal IReadOnlyList<Place> Looks => _looks;
        /// <summary>Seats, for those who stay for the evening. Only the tavern has any.</summary>
        internal IReadOnlyList<Place> Seats => _seats;
        internal Place Foot => new Place(_back.X + StableMath.Sin(_back.Yaw) * 0.62, _back.Z + StableMath.Cos(_back.Yaw) * 0.62, _back.Yaw + Math.PI, "move");

        /// <summary>Before the front door, on the pavement, and just inside it.</summary>
        public GroundPoint Doorstep => Outside;
        internal GroundPoint Outside => World(DoorAt, _front + HouseDoor.Outside);
        internal GroundPoint Entry => World(DoorAt, _z1 - 0.7);
        /// <summary>Before the doorway to the back stairs, and behind it where nobody sees anybody any more.</summary>
        internal GroundPoint StairFoot => PointOf(Foot);
        internal GroundPoint Stairs => World(_back.X - StableMath.Sin(_back.Yaw) * 1.2, _back.Z - StableMath.Cos(_back.Yaw) * 1.2);

        /// <summary>
        /// Somebody stands in the room or in its doorway. The leaf is never shut on them, and it lets them out at any hour.
        /// Whoever stands before a shut door cannot come so near, so nobody can walk in.
        /// </summary>
        public bool Contains(double x, double z)
        {
            ToLocal(x, z, out double lx, out double lz);
            if (lz > _z0 && lz < _z1 && lx > _x0 && lx < _x1) return true;
            return !IsWorkshop && Math.Abs(lx - DoorAt) < DoorWidth / 2 && lz >= _z1 && lz < _front + 0.12;
        }

        /// <summary>The leaf of the door while it is shut. It stands a hand's breadth behind the face of the wall.</summary>
        internal Solid Door
        {
            get { GroundPoint at = World(DoorAt, _front - Hung); return Solid.Box(at.X, House.Y + 1.5, at.Z, DoorWidth / 2 + 0.05, 1.5, 0.05, House.Yaw); }
        }

        /// <summary>A leaf of the open door, 0 or 1. It stands into the room, and whoever goes by goes round it. See <see cref="ShopDoors"/>.</summary>
        internal Solid LeafOf(int side)
        {
            Block b = _leaves[side];
            GroundPoint at = World(b.X, b.Z);
            return Solid.Box(at.X, House.Y + b.Top / 2, at.Z, b.HalfX, b.Top / 2, b.HalfZ, House.Yaw);
        }

        /// <summary>For tests: a wall or a piece of furniture is here, whatever the doors do.</summary>
        internal bool IsInFurniture(double x, double z, double radius)
        {
            ToLocal(x, z, out double lx, out double lz);
            foreach (Block b in _blocks) if (Math.Abs(lx - b.X) < b.HalfX + radius && Math.Abs(lz - b.Z) < b.HalfZ + radius) return true;
            return false;
        }

        // --- Ways through the room ---

        /// <summary>Room that somebody who walks here keeps from walls and furniture.</summary>
        private const double Berth = TownGrid.Body + 0.02;

        /// <summary>
        /// A way between two places of the room, or to and from the pavement before it. The grid of the town knows nothing of
        /// rooms, so that nobody who has no business here is ever led through one.
        /// </summary>
        /// <param name="sitting">People who will not step aside. The way goes round them, if there is one.</param>
        internal bool TryFind(GroundPoint from, GroundPoint to, List<GroundPoint> path, IReadOnlyList<GroundPoint>? sitting = null)
        {
            path.Clear();
            ToLocal(from.X, from.Z, out double ax, out double az);
            ToLocal(to.X, to.Z, out double bx, out double bz);
            // Whoever was pushed against a counter first takes half a step back from it. From there the ways can be seen.
            if (StepBack(ref ax, ref az)) { from = World(ax, az); path.Add(from); }
            if (Sees(ax, az, bx, bz) && IsFreeOf(sitting, from, to)) { path.Add(to); return true; }
            List<GroundPoint> nodes = Nodes();
            int n = nodes.Count;
            var cost = new double[n]; var came = new int[n]; var done = new bool[n];
            for (int i = 0; i < n; i++) { cost[i] = Reaches(ax, az, nodes[i]) && IsFreeOf(sitting, from, World(nodes[i].X, nodes[i].Z)) ? Far(ax, az, nodes[i]) : double.PositiveInfinity; came[i] = -1; }
            int last = -1;
            double best = double.PositiveInfinity;
            while (true)
            {
                int at = -1;
                for (int i = 0; i < n; i++) if (!done[i] && !double.IsInfinity(cost[i]) && (at < 0 || cost[i] < cost[at])) at = i;
                if (at < 0 || cost[at] >= best) break;
                done[at] = true;
                if (Reaches(bx, bz, nodes[at]) && IsFreeOf(sitting, World(nodes[at].X, nodes[at].Z), to) && cost[at] + Far(bx, bz, nodes[at]) < best) { best = cost[at] + Far(bx, bz, nodes[at]); last = at; }
                for (int i = 0; i < n; i++)
                {
                    if (done[i] || !_sees![at * n + i]) continue;
                    double c = cost[at] + nodes[at].DistanceTo(nodes[i]);
                    if (c < cost[i] && IsFreeOf(sitting, World(nodes[at].X, nodes[at].Z), World(nodes[i].X, nodes[i].Z))) { cost[i] = c; came[i] = at; }
                }
            }
            if (last < 0) return sitting != null && sitting.Count > 0 && TryFind(from, to, path);
            int first = path.Count;
            for (int i = last; i >= 0; i = came[i]) path.Add(World(nodes[i].X, nodes[i].Z));
            path.Reverse(first, path.Count - first);
            path.Add(to);
            return true;
        }

        private bool StepBack(ref double x, ref double z)
        {
            bool moved = false;
            for (int turn = 0; turn < 4; turn++)
            {
                bool again = false;
                foreach (Block b in _blocks) again |= Leave(b, ref x, ref z);
                foreach (Block b in _leaves) again |= Leave(b, ref x, ref z);
                if (!again) break;
                moved = true;
            }
            return moved;
        }

        private static bool Leave(in Block b, ref double x, ref double z)
        {
            double dx = x - b.X, dz = z - b.Z, ox = b.HalfX + Berth - Math.Abs(dx), oz = b.HalfZ + Berth - Math.Abs(dz);
            if (ox <= 0 || oz <= 0) return false;
            if (ox < oz) x += dx < 0 ? -ox - 0.005 : ox + 0.005; else z += dz < 0 ? -oz - 0.005 : oz + 0.005;
            return true;
        }

        /// <summary>A straight step that comes near nobody who sits.</summary>
        internal static bool IsFreeOf(IReadOnlyList<GroundPoint>? sitting, GroundPoint a, GroundPoint b)
        {
            if (sitting == null) return true;
            double dx = b.X - a.X, dz = b.Z - a.Z, d2 = Math.Max(1e-9, dx * dx + dz * dz);
            foreach (GroundPoint s in sitting)
            {
                double k = GameMath.Clamp(((s.X - a.X) * dx + (s.Z - a.Z) * dz) / d2, 0, 1);
                if (s.DistanceTo(a.X + dx * k, a.Z + dz * k) < TownFolk.Apart + 0.06) return false;
            }
            return true;
        }

        /// <summary>A straight step between two points of the world that touches nothing.</summary>
        internal bool IsClear(GroundPoint a, GroundPoint b) { ToLocal(a.X, a.Z, out double ax, out double az); ToLocal(b.X, b.Z, out double bx, out double bz); return Sees(ax, az, bx, bz); }

        private bool Reaches(double x, double z, GroundPoint node) => Sees(x, z, node.X, node.Z);
        private static double Far(double x, double z, GroundPoint node) => GameMath.Distance(x, z, node.X, node.Z);

        /// <summary>Corners to turn at: a step away from every corner of the furniture and of the door.</summary>
        private List<GroundPoint> Nodes()
        {
            if (_nodes != null) return _nodes;
            var nodes = new List<GroundPoint> { new GroundPoint(DoorAt, _z1 - 0.6), new GroundPoint(DoorAt, _front + 0.9) };
            const double off = Berth + 0.06;
            foreach (Block b in _blocks.Concat(_leaves))
                for (int i = 0; i < 4; i++)
                {
                    double x = b.X + (i % 2 == 0 ? -1 : 1) * (b.HalfX + off), z = b.Z + (i < 2 ? -1 : 1) * (b.HalfZ + off);
                    if (x > _x0 && x < _x1 && z > _z0 && z < _z1 && Sees(x, z, x, z)) nodes.Add(new GroundPoint(x, z));
                }
            int n = nodes.Count;
            var sees = new bool[n * n];
            for (int i = 0; i < n; i++) for (int k = i + 1; k < n; k++) sees[i * n + k] = sees[k * n + i] = Sees(nodes[i].X, nodes[i].Z, nodes[k].X, nodes[k].Z);
            _sees = sees;
            return _nodes = nodes;
        }

        private bool Sees(double ax, double az, double bx, double bz)
        {
            foreach (Block b in _blocks) if (Crosses(b, ax, az, bx, bz)) return false;
            foreach (Block b in _leaves) if (Crosses(b, ax, az, bx, bz)) return false;
            return true;
        }

        /// <summary>Whether a line comes nearer to a block than somebody's shoulders allow. Round things count as square, as they do for those who walk.</summary>
        private static bool Crosses(in Block b, double ax, double az, double bx, double bz)
        {
            double from = 0, to = 1;
            return Cuts(ax - b.X, bx - ax, b.HalfX + Berth, ref from, ref to) && Cuts(az - b.Z, bz - az, b.HalfZ + Berth, ref from, ref to);
        }

        private static bool Cuts(double at, double by, double half, ref double from, ref double to)
        {
            if (Math.Abs(by) < 1e-9) return Math.Abs(at) < half;
            double a = (-half - at) / by, b = (half - at) / by;
            from = Math.Max(from, Math.Min(a, b)); to = Math.Min(to, Math.Max(a, b));
            return from < to;
        }
    }
}
