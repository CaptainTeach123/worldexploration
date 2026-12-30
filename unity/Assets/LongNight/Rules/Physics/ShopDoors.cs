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

        public ShopDoors(WorldMap map)
        {
            var rooms = new System.Collections.Generic.List<ShopRoom>();
            foreach (ShopRoom r in ShopRoom.In(map)) if (!r.IsWorkshop) rooms.Add(r);
            _rooms = rooms.ToArray();
            _doors = new Solid[_rooms.Length];
            for (int i = 0; i < _doors.Length; i++) _doors[i] = _rooms[i].Door;
        }

        /// <summary>One bit for each <see cref="ShopId"/> that is open.</summary>
        public int Open { get; set; } = -1;
        public int Count => _doors.Length;
        public ref readonly Solid this[int i] => ref _doors[i];
        public bool IsShut(int i) => (Open >> (int)_rooms[i].Shop & 1) == 0;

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
