#nullable enable
namespace LongNight.Rules
{
    /// <summary>
    /// Doors of shops, which come and go with the hours like the gate. A shut door only ever stops those who come from
    /// outside: whether it stops somebody follows from where they are and from what the server has told everybody, so a
    /// client that predicts its own steps never disagrees with the server about it.
    /// </summary>
    internal sealed class ShopDoors
    {
        private readonly ShopRoom[] _rooms;
        private readonly Solid[] _doors;
        /// <summary>Two for each door: where its leaves stand while it is open.</summary>
        private readonly Solid[] _leaves;

        public ShopDoors(WorldMap map)
        {
            var rooms = new System.Collections.Generic.List<ShopRoom>();
            foreach (ShopRoom r in ShopRoom.In(map)) if (!r.IsWorkshop) rooms.Add(r);
            _rooms = rooms.ToArray();
            _doors = new Solid[_rooms.Length];
            _leaves = new Solid[_doors.Length * 2];
            for (int i = 0; i < _doors.Length; i++) { _doors[i] = _rooms[i].Door; for (int side = 0; side < 2; side++) _leaves[i * 2 + side] = _rooms[i].LeafOf(side); }
        }

        /// <summary>One bit for each <see cref="ShopId"/> that is open.</summary>
        public int Open { get; set; } = -1;
        public int Count => _doors.Length;
        public ref readonly Solid this[int i] => ref _doors[i];
        public bool IsShut(int i) => (Open >> (int)_rooms[i].Shop & 1) == 0;

        public ref readonly Solid Leaf(int i, int side) => ref _leaves[i * 2 + side];

        /// <summary>The door that stands open near this place, or -1. Its leaves are in the way.</summary>
        public int OpenNear(double x, double z)
        {
            for (int i = 0; i < _doors.Length; i++)
            {
                double dx = x - _doors[i].X, dz = z - _doors[i].Z;
                if (dx * dx + dz * dz < 9) return IsShut(i) ? -1 : i;
            }
            return -1;
        }

        /// <summary>Whether a leaf reaches into a round body. Nearer than anybody comes who only walks up to it.</summary>
        public bool StandsIn(int i, int side, double x, double z, double radius)
        {
            Solid s = _leaves[i * 2 + side];
            s.ToLocal(x - s.X, z - s.Z, out double lx, out double lz);
            double ox = System.Math.Max(0, System.Math.Abs(lx) - s.HalfX), oz = System.Math.Max(0, System.Math.Abs(lz) - s.HalfZ);
            return ox * ox + oz * oz < radius * radius;
        }

        /// <summary>A leaf of an open door stands here.</summary>
        public bool IsBlocked(double x, double z, double radius)
        {
            int i = OpenNear(x, z);
            return i >= 0 && (_leaves[i * 2].Overlaps(x, z, radius) || _leaves[i * 2 + 1].Overlaps(x, z, radius));
        }

        /// <summary>A ray that starts here may meet a door before it has gone so far.</summary>
        public bool IsNear(int i, double x, double z, double dx, double dz, double max)
        {
            double ox = _doors[i].X - x, oz = _doors[i].Z - z, d2 = dx * dx + dz * dz, along = d2 < 1e-12 ? 0 : GameMath.Clamp((ox * dx + oz * dz) / d2, 0, max);
            ox -= dx * along; oz -= dz * along;
            return ox * ox + oz * oz < 9;
        }

        /// <summary>The shut door that somebody at this place may come up against, or -1. No two are near each other.</summary>
        public int Against(double x, double z)
        {
            for (int i = 0; i < _doors.Length; i++)
            {
                double dx = x - _doors[i].X, dz = z - _doors[i].Z;
                if (dx * dx + dz * dz > 9 || !IsShut(i)) continue;
                return _rooms[i].Contains(x, z) ? -1 : i;
            }
            return -1;
        }
    }
}
