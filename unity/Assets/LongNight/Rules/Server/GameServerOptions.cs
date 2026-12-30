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
        /// <summary>Packs of small demons rise at night. Counts only with <see cref="Hunts"/>. With them bodies are solid: see <see cref="Bodies"/>.</summary>
        public bool Packs { get; set; } = true;
        /// <summary>The slain leave something behind, and the forge works. Not built yet.</summary>
        public bool Spoils { get; set; } = true;
        /// <summary>The company learns. Not built yet, so everybody has the <see cref="Means"/> of the first level.</summary>
        public bool Grows { get; set; } = true;
        public uint Seed { get; set; } = 1337;
        /// <summary>
        /// The night as it was before the packs: great beasts alone, with the old odds and the old rest. For recordings,
        /// and for every table and test that was measured with it.
        /// </summary>
        public GameServerOptions OldNight() { Packs = Spoils = Grows = false; return this; }

        /// <summary>Makes the people. Null is the town as it is played.</summary>
        internal Func<GameServer, List<ServerPlayer>, Rng, ITown>? Town { get; set; }
        /// <summary>Makes the physics. Null uses <see cref="PlainPhysics"/>.</summary>
        public Func<WorldMap, IPhysics>? Physics { get; set; }
        /// <summary>Tells what happens only together with snapshots, as the browser version did. For its recordings.</summary>
        internal bool GathersEvents { get; set; }
    }
}
