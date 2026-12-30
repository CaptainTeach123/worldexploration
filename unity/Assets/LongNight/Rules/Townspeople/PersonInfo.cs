#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Who somebody in town is, where they stand and what they say.</summary>
    public sealed class PersonInfo
    {
        internal PersonInfo(string id, string name, double x, double z, double yaw, int look, string[] byDay, string[]? byNight = null, ShopId? shop = null, double roam = 0, bool indoors = false, string? voice = null)
        {
            Id = id; Name = name; X = x; Z = z; Yaw = yaw; Look = look; ByDay = byDay; ByNight = byNight; Shop = shop; Roam = roam; GoesIndoors = indoors; Voice = voice ?? id;
        }

        public string Id { get; }
        public string Name { get; }
        public double X { get; }
        public double Z { get; }
        public double Yaw { get; }
        /// <summary>Picks an appearance.</summary>
        public int Look { get; }
        public IReadOnlyList<string> ByDay { get; }
        /// <summary>Null when they say the same at any hour.</summary>
        public IReadOnlyList<string>? ByNight { get; }
        public ShopId? Shop { get; }
        /// <summary>How far they wander, in metres. Zero keeps them in place.</summary>
        public double Roam { get; }
        /// <summary>Goes indoors at nightfall.</summary>
        public bool GoesIndoors { get; }
        /// <summary>A child, to be drawn at two thirds of the size of a grown person.</summary>
        public bool IsChild { get; internal set; }
        /// <summary>Whose recorded lines to use.</summary>
        public string Voice { get; }
    }
}
