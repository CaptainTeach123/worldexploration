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

    public enum CreatureKind { Hound, Warden, Voice }

    /// <summary>The ground that a creature keeps to.</summary>
    public sealed class Territory
    {
        internal Territory(string id, CreatureKind creature, double x, double z, double radius) { Id = id; Creature = creature; X = x; Z = z; Radius = radius; }

        public string Id { get; }
        public CreatureKind Creature { get; }
        public double X { get; }
        public double Z { get; }
        public double Radius { get; }

        public bool Contains(double x, double z) => GameMath.Distance(x, z, X, Z) < Radius;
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
