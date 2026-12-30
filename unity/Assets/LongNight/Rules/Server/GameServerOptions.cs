#nullable enable
using System;

namespace LongNight.Rules
{
    public sealed class GameServerOptions
    {
        public DayCycle Cycle { get; set; } = DayCycle.Default;
        /// <summary>Null keeps nothing.</summary>
        public IPersistence? Persistence { get; set; }
        /// <summary>Lets clients send development commands. Never turn this on for a public server.</summary>
        public bool AllowDevCommands { get; set; }
        /// <summary>False keeps every beast asleep, for tests of everything else.</summary>
        public bool Hunts { get; set; } = true;
        public uint Seed { get; set; } = 1337;
        /// <summary>Makes the physics. Null uses <see cref="PlainPhysics"/>.</summary>
        public Func<WorldMap, IPhysics>? Physics { get; set; }
    }
}
