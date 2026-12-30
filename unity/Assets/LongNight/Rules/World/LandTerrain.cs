#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>Where the road crosses the river.</summary>
    public readonly struct BridgeSite
    {
        public readonly double Along, X, Y, Z, Yaw;

        internal BridgeSite(double along, double x, double y, double z, double yaw) { Along = along; X = x; Y = y; Z = z; Yaw = yaw; }

        /// <summary>True over the deck.</summary>
        public bool Covers(double x, double z)
        {
            double s = StableMath.Sin(Yaw), c = StableMath.Cos(Yaw), dx = x - X, dz = z - Z;
            return Math.Abs(dx * c - dz * s) < 3.6 && Math.Abs(dx * s + dz * c) < 24;
        }
    }

    /// <summary>
    /// The ground as a formula. Any height can be worked out anywhere without loading data, which is what lets a
    /// server and every client agree on the ground under each player.
    /// </summary>
    public sealed class LandTerrain
    {
        public const double CityRadius = 150;
        public const double RiverZ = -2150;
        public const double CityHeight = 24;
        public const double AbbeyHeight = 118;
        /// <summary>The river bends 72 m either way at most, and its bed adds less than 9.</summary>
        private const double RiverReach = 81;
        /// <summary>Distance between samples of the height of the road.</summary>
        private const double ProfileStep = 4;

        /// <summary>Height of the road. Single precision, as in the browser version, so that heights agree exactly.</summary>
        private readonly float[] _profile;

        internal LandTerrain()
        {
            RoadPoint end = Road.At(Road.Length);
            Abbey = new GroundPoint(end.X, end.Z - 30);
            _profile = SmoothRoad();

            double along = 0, nearest = double.PositiveInfinity;
            foreach (Road.Node p in Road.Nodes)
            {
                double d = Math.Abs(p.Z - RiverLine(p.X));
                if (d < nearest) { nearest = d; along = p.Along; }
            }
            double bridgeHeight = _profile[(int)GameMath.RoundHalfUp(along / ProfileStep)];
            LevelRoad(along, bridgeHeight);

            RiverHeight = bridgeHeight - 5.2;
            RoadPoint b = Road.At(along);
            Bridge = new BridgeSite(along, b.X, bridgeHeight, b.Z, GameMath.Heading(b.DirectionX, b.DirectionZ));
        }

        public Road Road { get; } = new Road();
        /// <summary>The middle of the abbey's plateau.</summary>
        public GroundPoint Abbey { get; }
        public BridgeSite Bridge { get; }
        public double RiverHeight { get; }

        /// <summary>Distance from the middle of the river.</summary>
        public double RiverDistance(double x, double z) => Math.Abs(z - RiverLine(x)) * 0.92;

        /// <summary>True where the water is too deep to stand. Quick everywhere else, because the river never strays far.</summary>
        internal bool IsInRiver(double x, double z) => Math.Abs(z - RiverZ) < RiverReach && RiverDistance(x, z) < 8;

        public double Height(double x, double z)
        {
            double fromCity = StableMath.Hypot(x, z);
            if (fromCity < CityRadius - 12) return CityHeight;
            double h = Wild(x, z);

            // The crag of Saint Veyr: a plateau with cliffs, reached by the road along a spine.
            double fromAbbey = StableMath.Hypot(x - Abbey.X, (z - Abbey.Z) * 0.9);
            if (fromAbbey < 420)
            {
                double rough = ((Noise.Value(x / 21, z / 21, 71) - 0.5) * 26 + (Noise.Value(x / 7, z / 7, 72) - 0.5) * 9) * GameMath.SmoothStep(52, 80, fromAbbey);
                h = GameMath.Lerp(h, AbbeyHeight - 78 + (h - 40) * 0.25, GameMath.SmoothStep(420, 180, fromAbbey));
                h = GameMath.Lerp(h, AbbeyHeight + rough * 0.4, GameMath.SmoothStep(88 + rough, 62 + rough * 0.4, fromAbbey));
            }
            if (Road.TryNearest(x, z, out RoadHit road))
            {
                double nearCrag = GameMath.SmoothStep(Road.Length - 620, Road.Length - 300, road.Along);
                double outer = GameMath.Lerp(56, 30, nearCrag);
                // A slightly sunken track with raised verges.
                double bank = 0.45 * GameMath.SmoothStep(3, 6.5, road.Distance) * (1 - GameMath.SmoothStep(9, 22, road.Distance));
                h = GameMath.Lerp(RoadHeight(road.Along) + bank, h, GameMath.SmoothStep(5, outer, road.Distance));
            }
            double fromRiver = RiverDistance(x, z);
            if (fromRiver < 60)
            {
                double bank = GameMath.Lerp(Math.Max(h, RiverHeight + 1.2), h, GameMath.SmoothStep(26, 60, fromRiver));
                h = GameMath.Lerp(RiverHeight - 1.9, bank, GameMath.SmoothStep(5, 19, fromRiver));
            }
            if (fromCity < CityRadius + 60) h = GameMath.Lerp(CityHeight, h, GameMath.SmoothStep(CityRadius - 12, CityRadius + 60, fromCity));
            return h;
        }

        /// <summary>Steepness as rise over run.</summary>
        public double Slope(double x, double z)
        {
            const double e = 1.5;
            return StableMath.Hypot(Height(x + e, z) - Height(x - e, z), Height(x, z + e) - Height(x, z - e)) / (2 * e);
        }

        /// <summary>Height of the middle of the road.</summary>
        public double RoadHeight(double along)
        {
            double f = GameMath.Clamp(along / ProfileStep, 0, _profile.Length - 1.001);
            int i = (int)Math.Floor(f);
            return GameMath.Lerp(_profile[i], _profile[i + 1], f - i);
        }

        /// <summary>How far north of the middle of the river a place lies. Negative on the side of the city.</summary>
        internal double BeyondRiver(double x, double z) => RiverLine(x) - z;

        private static double RiverLine(double x) => RiverZ + 46 * StableMath.Sin(x / 170 + 0.6) + 26 * StableMath.Sin(x / 61);

        /// <summary>The land before roads and settlements.</summary>
        private static double Wild(double x, double z)
        {
            double h = 14 + Noise.Fractal(x / 380, z / 380, 3, 11) * 44 + (Noise.Fractal(x / 74, z / 74, 3, 23) - 0.5) * 11;
            double side = GameMath.SmoothStep(420, 1100, Math.Abs(x)), north = GameMath.SmoothStep(-3700, -5000, z);
            double ridge = 1 - Math.Abs(Noise.Value(x / 210, z / 210, 5) * 2 - 1);
            return h + (side * 150 + north * 90) * (0.35 + 0.9 * ridge * ridge);
        }

        /// <summary>The wild land under the road, averaged along its length.</summary>
        private float[] SmoothRoad()
        {
            const int window = 34;
            int n = (int)Math.Ceiling(Road.Length / ProfileStep) + 1;
            var raw = new float[n];
            for (int i = 0; i < n; i++) { RoadPoint p = Road.At(i * ProfileStep); raw[i] = (float)Wild(p.X, p.Z); }
            var smooth = new float[n];
            for (int i = 0; i < n; i++)
            {
                double sum = 0, weight = 0;
                for (int k = -window; k <= window; k += 2)
                {
                    int j = Math.Max(0, Math.Min(n - 1, i + k));
                    double g = StableMath.Exp(-(k / 16.0 * (k / 16.0)));
                    sum += raw[j] * g; weight += g;
                }
                smooth[i] = (float)(sum / weight);
            }
            return smooth;
        }

        /// <summary>Brings the road to the level of the city, the bridge and the abbey.</summary>
        private void LevelRoad(double bridgeAlong, double bridgeHeight)
        {
            for (int i = 0; i < _profile.Length; i++)
            {
                double s = i * ProfileStep;
                _profile[i] = (float)GameMath.Lerp(CityHeight, _profile[i], GameMath.SmoothStep(130, 420, s));
                _profile[i] = (float)GameMath.Lerp(bridgeHeight, _profile[i], GameMath.SmoothStep(24, 110, Math.Abs(s - bridgeAlong)));
                _profile[i] = (float)GameMath.Lerp(_profile[i], AbbeyHeight, GameMath.SmoothStep(Road.Length - 760, Road.Length - 40, s));
            }
        }
    }
}
