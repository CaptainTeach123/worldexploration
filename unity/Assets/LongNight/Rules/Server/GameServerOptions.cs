#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    public sealed class GameServerOptions
    {
        public DayCycle Cycle { get; set; } = DayCycle.Default;
        /// <summary>How long oil, wood, meals and weather last. Null follows from <see cref="Cycle"/>, which is what play wants.</summary>
        public Pace? Pace { get; set; }
        /// <summary>Null keeps nothing.</summary>
        public IPersistence? Persistence { get; set; }
        /// <summary>Lets clients send development commands. Never turn this on for a public server.</summary>
        public bool AllowDevCommands { get; set; }
        /// <summary>False keeps every beast asleep, for tests of everything else.</summary>
        public bool Hunts { get; set; } = true;
        public uint Seed { get; set; } = 1337;
        /// <summary>Makes the people. Null is the town as it is played.</summary>
        internal Func<GameServer, List<ServerPlayer>, Rng, ITown>? Town { get; set; }
        /// <summary>Makes the physics. Null uses <see cref="PlainPhysics"/>.</summary>
        public Func<WorldMap, IPhysics>? Physics { get; set; }
        /// <summary>Tells what happens only together with snapshots, as the browser version did. For its recordings.</summary>
        internal bool GathersEvents { get; set; }
    }
}
