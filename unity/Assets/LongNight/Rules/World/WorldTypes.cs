#nullable enable
namespace LongNight.Rules
{
    public enum LightKind { Lamp, Torch, Candle, Forge, Window }

    /// <summary>A light that belongs to a place.</summary>
    public readonly struct LightSpot
    {
        public readonly double X, Y, Z, Red, Green, Blue, Intensity, Radius;
        public readonly LightKind Kind;

        public LightSpot(double x, double y, double z, double red, double green, double blue, double intensity, double radius, LightKind kind)
        {
            X = x; Y = y; Z = z; Red = red; Green = green; Blue = blue; Intensity = intensity; Radius = radius; Kind = kind;
        }

        internal LightSpot Raised(double by) => by == 0 ? this : new LightSpot(X, Y + by, Z, Red, Green, Blue, Intensity, Radius, Kind);
        internal static LightSpot Lamp(double x, double y, double z) => new LightSpot(x, y, z, 1, 0.56, 0.2, 28, 17, LightKind.Lamp);
        internal static LightSpot Torch(double x, double y, double z, double intensity, double radius) => new LightSpot(x, y, z, 1, 0.5, 0.16, intensity, radius, LightKind.Torch);
        internal static LightSpot Candle(double x, double y, double z, double intensity, double radius) => new LightSpot(x, y, z, 1, 0.62, 0.28, intensity, radius, LightKind.Candle);
    }

    /// <summary>A place with a name.</summary>
    public sealed class Landmark
    {
        internal Landmark(string id, string name, double x, double z, double radius, double along) { Id = id; Name = name; X = x; Z = z; Radius = radius; Along = along; }

        public string Id { get; }
        public string Name { get; }
        public double X { get; }
        public double Z { get; }
        public double Radius { get; }
        /// <summary>Distance along the road in metres.</summary>
        public double Along { get; }
    }

    /// <summary>The five named beasts, in the order in which the road meets them.</summary>
    public enum CreatureKind { Hound, Marrow, Warden, Voice, Saint }

    /// <summary>The lair of one beast: a circle round its landmark, and the stretch of road on which it hunts.</summary>
    public sealed class Territory
    {
        internal Territory(string id, CreatureKind creature, double x, double z, double radius, double from = 0, double to = 0) { Id = id; Creature = creature; X = x; Z = z; Radius = radius; From = from; To = to; }

        public string Id { get; }
        public CreatureKind Creature { get; }
        public double X { get; }
        public double Z { get; }
        public double Radius { get; }
        /// <summary>Metres along the road between which it hunts.</summary>
        public double From { get; }
        public double To { get; }

        public bool Contains(double x, double z) => GameMath.Distance(x, z, X, Z) < Radius;
        internal bool Reaches(double x, double z, double beyond) => GameMath.Distance(x, z, X, Z) < Radius + beyond;
    }

    /// <summary>Somewhere that a thing can be gathered.</summary>
    public readonly struct GatherSpot
    {
        public readonly double X, Z;
        public readonly ItemId Item;
        public readonly int Count;

        public GatherSpot(double x, double z, ItemId item, int count) { X = x; Z = z; Item = item; Count = count; }
    }

    public readonly struct ClueSpot
    {
        public readonly string Id;
        public readonly double X, Z;

        public ClueSpot(string id, double x, double z) { Id = id; X = x; Z = z; }
    }

    public enum Region { Gravehaven, Outskirts, Wychwood, Highlands, Abbey }
}
