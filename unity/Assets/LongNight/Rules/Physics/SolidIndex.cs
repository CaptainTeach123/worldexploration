#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Finds the solids near a point quickly. Cells are filled when they are first asked for.</summary>
    public sealed class SolidIndex
    {
        /// <summary>Every solid that comes within this distance of a cell is listed in it.</summary>
        internal const double Margin = 2.5;
        private const int CellSize = 8;
        /// <summary>Furthest that a solid may reach from the chunk that holds it.</summary>
        private const int Overhang = 26;
        private const int MostCells = 6000;

        private readonly WorldMap _map;
        private readonly Dictionary<Chunk, Cell> _cells = new Dictionary<Chunk, Cell>();
        private readonly List<Solid> _walls = new List<Solid>(), _floors = new List<Solid>();

        public SolidIndex(WorldMap map) => _map = map;

        /// <summary>What stands near one square of ground.</summary>
        internal sealed class Cell
        {
            public readonly Solid[] Walls, Floors;
            public Cell(Solid[] walls, Solid[] floors) { Walls = walls; Floors = floors; }
        }

        internal Cell Near(double x, double z)
        {
            int ix = (int)Math.Floor(x / CellSize), iz = (int)Math.Floor(z / CellSize);
            // A cell is named like a chunk, by its two whole numbers.
            var key = new Chunk(ix, iz);
            if (_cells.TryGetValue(key, out Cell? known)) return known;
            Cell cell = Fill(ix * CellSize, iz * CellSize);
            if (_cells.Count > MostCells) _cells.Clear();
            _cells[key] = cell;
            return cell;
        }

        public bool IsBlocked(double x, double z, double radius) => IsWalled(x, z, radius) || (_map.Terrain.IsInRiver(x, z) && !_map.Terrain.Bridge.Covers(x, z));

        public bool IsWalled(double x, double z, double radius)
        {
            Solid[] walls = Near(x, z).Walls;
            for (int i = 0; i < walls.Length; i++)
            {
                // The piers of the bridge stop those who swim, not those who cross.
                if (walls[i].Overlaps(x, z, radius) && !(walls[i].Top < _map.Terrain.Bridge.Y && _map.Terrain.Bridge.Covers(x, z))) return true;
            }
            return false;
        }

        public double GroundHeight(double x, double z) => _map.Terrain.Bridge.Covers(x, z) ? _map.Terrain.Bridge.Y : _map.Height(x, z);

        private Cell Fill(double x0, double z0)
        {
            Chunk from = Chunk.At(x0 - Overhang, z0 - Overhang), to = Chunk.At(x0 + CellSize + Overhang, z0 + CellSize + Overhang);
            _walls.Clear(); _floors.Clear();
            for (int cx = from.X; cx <= to.X; cx++)
            {
                for (int cz = from.Z; cz <= to.Z; cz++)
                {
                    foreach (ref readonly Solid s in _map.SolidsIn(new Chunk(cx, cz)))
                    {
                        double r = s.Extent + Margin;
                        if (s.X + r > x0 && s.X - r < x0 + CellSize && s.Z + r > z0 && s.Z - r < z0 + CellSize) (s.IsFloor ? _floors : _walls).Add(s);
                    }
                }
            }
            return new Cell(_walls.ToArray(), _floors.ToArray());
        }
    }
}
