#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>What a player sees who stands here with the camera at its usual distance.</summary>
    internal readonly struct CrowdView
    {
        public readonly double X, Z;
        public readonly Quarter Quarter;
        /// <summary>How many should be seen here, as a share of what the hour wants.</summary>
        public readonly double Share;
        public CrowdView(double x, double z, double share) { X = x; Z = z; Share = share; Quarter = CrowdSpots.QuarterOf(x, z); }
    }

    /// <summary>
    /// The town as a row of pictures. A street of ninety metres may be full of people and still show nobody, because the camera sees only some
    /// fifteen metres of it. So the crowd is planned by what is seen from every few metres of every street.
    /// </summary>
    internal static class CrowdViews
    {
        /// <summary>The camera of the game: 26 degrees high, looking 42 degrees down, 18 metres away, at a point on the chest of the player.</summary>
        private const double Pitch = 42 * Math.PI / 180, Half = 13 * Math.PI / 180, Zoom = 18, Aspect = 16.0 / 9;
        private static readonly double Sin = StableMath.Sin(Pitch), Cos = StableMath.Cos(Pitch), Tan = StableMath.Sin(Half) / StableMath.Cos(Half), Diagonal = Math.Sqrt(0.5);

        public static readonly IReadOnlyList<CrowdView> All = Make();

        private static List<CrowdView> Make()
        {
            var all = new List<CrowdView>();
            for (double z = -108; z <= -34; z += 7.4) all.Add(new CrowdView(0, z, 1));
            for (double x = 40; x <= 92; x += 7.4) { all.Add(new CrowdView(x, -3, 1)); all.Add(new CrowdView(-x, -3, 1)); }
            // The square is seen from many places at once, and those with names are there already.
            foreach ((double x, double z, double share) in new[] { (-9.0, -12.0, 1.15), (12.0, 0.0, 1.1), (0.0, 9.0, 1.15), (0.0, -20.0, 0.6), (-13.0, 1.0, 0.6), (13.0, -14.0, 0.6) }) all.Add(new CrowdView(x, z, share));
            for (double x = -34; x <= 34; x += 8.5) all.Add(new CrowdView(x, 94, 0.85));
            for (double z = 38; z <= 78; z += 10) { all.Add(new CrowdView(55, z, 0.2)); all.Add(new CrowdView(-55, z, 0.2)); }
            return all;
        }

        /// <summary>Whether somebody there is in the picture of whoever stands at the view. Nothing hides them.</summary>
        public static bool Sees(in CrowdView v, double x, double z)
        {
            // In the game, east is the other way round. The camera looks to the upper left of the map.
            double dx = v.X - x, dz = z - v.Z, ahead = (dz - dx) * Diagonal, right = (dx + dz) * Diagonal, down = 0.3;
            double depth = Zoom + ahead * Cos + down * Sin, up = ahead * Sin - down * Cos;
            return depth > 0 && Math.Abs(up) < Tan * depth && Math.Abs(right) < Tan * Aspect * depth;
        }
    }
}
