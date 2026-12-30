#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>
    /// Moves the capsule of a player. Follows the browser version's character controller: a gap of 3 cm, steps of up
    /// to 42 cm, and a move that is turned along the ground. A push downhill adds a little speed and a climb costs
    /// some, until at about 66 degrees a walker makes no progress.
    /// </summary>
    internal sealed class CapsuleMover
    {
        private const double Radius = Moving.Radius, Height = Moving.Height;
        private const double Gap = 0.03;
        /// <summary>Edges no higher than this above the feet are stepped on, in the air as well: a jump and a step clear the parapet of the bridge.</summary>
        private const double StepHeight = 0.42;
        /// <summary>How far the feet are pulled down to stay on falling ground.</summary>
        private const double Snap = 0.35;
        /// <summary>Longest move made at once. Shorter than the thinnest wall and its gap.</summary>
        private const double Stride = 0.12;
        /// <summary>Steepest rise over run on which somebody can stand without sliding: 56 degrees.</summary>
        private const double Slippery = 1.4826;
        /// <summary>Feet closer to the ground than this are on it.</summary>
        private const double Touching = 0.02;
        /// <summary>Where the round foot of the capsule feels for higher ground beside it.</summary>
        private const double Feel = 0.2;

        private readonly GroundLattice _ground;
        private readonly SolidIndex _index;
        private readonly Solid _gate;
        private readonly ShopDoors _doors;

        public CapsuleMover(GroundLattice ground, SolidIndex index, Solid gate, ShopDoors doors) { _ground = ground; _index = index; _gate = gate; _doors = doors; }

        public bool GateShut { get; set; }

        public bool Move(ref double x, ref double y, ref double z, double dx, double dy, double dz)
        {
            bool stood = y - Support(x, y, z) < Touching;
            int strides = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx * dx + dz * dz) / Stride));
            double support = double.NegativeInfinity;
            for (int i = 0; i < strides; i++)
            {
                double mx = dx / strides, mz = dz / strides;
                TurnAlongGround(x, y, z, ref mx, dy / strides, ref mz);
                double nx = x + mx, nz = z + mz;
                int door = _doors.Against(x, z), open = _doors.OpenNear(x, z);
                // Whoever stands where a leaf swings to is not moved by it, and walks out of it as if it were not there.
                bool left = open >= 0 && !_doors.StandsIn(open, 0, x, z, Radius), right = open >= 0 && !_doors.StandsIn(open, 1, x, z, Radius);
                if (PushOut(ref nx, ref nz, y, door, left ? open : -1, right ? open : -1)) { x = nx; z = nz; }
                support = Support(x, y, z);
                if (support > y) y = support;
            }

            if (dy > 0) { y += dy; return false; }
            double target = y + dy;
            if (target > support && !(stood && y - support <= Snap)) { y = target; return false; }
            y = support;
            return true;
        }

        /// <summary>Takes away the part of a move that goes into the slope underfoot, and leaves what runs along it.</summary>
        private void TurnAlongGround(double x, double y, double z, ref double mx, double my, ref double mz)
        {
            GroundLattice.Facet under = _ground.At(x, z);
            double slope = under.Slope;
            if (slope < 1e-6 || y - RestOn(under) > Touching) return;
            double upX = under.RiseX / slope, upZ = under.RiseZ / slope, cos = 1 / Math.Sqrt(1 + slope * slope), sin = slope * cos;
            double uphill = mx * upX + mz * upZ;
            if (my * cos - uphill * sin >= 0) return;
            // Speed along the slope, positive upwards. Weight alone does not move anybody on ground that they can stand on.
            double climb = uphill * cos + my * sin;
            double turned = climb < 0 && uphill >= 0 && slope <= Slippery ? 0 : climb * cos;
            mx += upX * (turned - uphill); mz += upZ * (turned - uphill);
        }

        /// <summary>Height of the feet on a slope. A round foot touches uphill of its middle, and so stands a little high.</summary>
        private static double RestOn(in GroundLattice.Facet f) => f.Height + (Radius + Gap) * (Math.Sqrt(1 + f.RiseX * f.RiseX + f.RiseZ * f.RiseZ) - 1);

        /// <summary>Moves a point out of every wall. False when there is no room, and then the capsule must stay where it was.</summary>
        private bool PushOut(ref double x, ref double z, double feet, int door, int left, int right)
        {
            for (int attempt = 0; attempt < 6; attempt++)
            {
                bool moved = false;
                Solid[] walls = _index.Near(x, z).Walls;
                for (int i = 0; i < walls.Length; i++) moved |= PushOut(walls[i], ref x, ref z, feet);
                if (GateShut) moved |= PushOut(_gate, ref x, ref z, feet);
                if (door >= 0) moved |= PushOut(_doors[door], ref x, ref z, feet);
                if (left >= 0) moved |= PushOut(_doors.Leaf(left, 0), ref x, ref z, feet);
                if (right >= 0) moved |= PushOut(_doors.Leaf(right, 1), ref x, ref z, feet);
                if (!moved) return true;
            }
            return false;
        }

        private static bool PushOut(in Solid s, ref double x, ref double z, double feet)
        {
            double above = s.Top - feet;
            if (above <= StepHeight || s.Bottom >= feet + Height) return false;
            // The foot is round, so a low edge meets less than the full width.
            double keep = above >= Radius ? Radius + Gap : Math.Sqrt(Radius * Radius - (Radius - above) * (Radius - above)) + Gap;
            double dx = x - s.X, dz = z - s.Z;
            if (s.Shape == SolidShape.Cylinder)
            {
                double wanted = s.Radius + keep, d2 = dx * dx + dz * dz;
                if (d2 >= wanted * wanted - 1e-9) return false;
                double d = Math.Sqrt(d2);
                if (d < 1e-6) { x = s.X + wanted; return true; }
                x = s.X + dx / d * wanted; z = s.Z + dz / d * wanted;
                return true;
            }

            s.ToLocal(dx, dz, out double lx, out double lz);
            double px = GameMath.Clamp(lx, -s.HalfX, s.HalfX), pz = GameMath.Clamp(lz, -s.HalfZ, s.HalfZ);
            double ox = lx - px, oz = lz - pz, outside = ox * ox + oz * oz;
            if (outside >= keep * keep - 1e-9) return false;
            if (outside > 1e-12)
            {
                double k = keep / Math.Sqrt(outside);
                lx = px + ox * k; lz = pz + oz * k;
            }
            else if (s.HalfX - Math.Abs(lx) < s.HalfZ - Math.Abs(lz)) lx = lx < 0 ? -s.HalfX - keep : s.HalfX + keep;
            else lz = lz < 0 ? -s.HalfZ - keep : s.HalfZ + keep;
            s.ToWorld(lx, lz, out dx, out dz);
            x = s.X + dx; z = s.Z + dz;
            return true;
        }

        /// <summary>Height at which the feet come to rest, on the ground or on something no higher than a step.</summary>
        private double Support(double x, double feet, double z)
        {
            double support = RestOn(_ground.At(x, z));
            double beside = Math.Sqrt(Radius * Radius - Feel * Feel) - Radius;
            support = Math.Max(support, _ground.Height(x + Feel, z) + beside);
            support = Math.Max(support, _ground.Height(x - Feel, z) + beside);
            support = Math.Max(support, _ground.Height(x, z + Feel) + beside);
            support = Math.Max(support, _ground.Height(x, z - Feel) + beside);

            SolidIndex.Cell near = _index.Near(x, z);
            for (int i = 0; i < near.Floors.Length; i++) support = Math.Max(support, StandOn(near.Floors[i], x, feet, z));
            for (int i = 0; i < near.Walls.Length; i++) support = Math.Max(support, StandOn(near.Walls[i], x, feet, z));
            return support;
        }

        private static double StandOn(in Solid s, double x, double feet, double z)
        {
            if (s.Top > feet + StepHeight) return double.NegativeInfinity;
            double dx = x - s.X, dz = z - s.Z, away2;
            if (s.Shape == SolidShape.Cylinder)
            {
                double away = Math.Max(0, Math.Sqrt(dx * dx + dz * dz) - s.Radius);
                away2 = away * away;
            }
            else
            {
                s.ToLocal(dx, dz, out double lx, out double lz);
                double ox = Math.Max(0, Math.Abs(lx) - s.HalfX), oz = Math.Max(0, Math.Abs(lz) - s.HalfZ);
                away2 = ox * ox + oz * oz;
            }
            return away2 >= Radius * Radius ? double.NegativeInfinity : s.Top + Math.Sqrt(Radius * Radius - away2) - Radius;
        }
    }
}
