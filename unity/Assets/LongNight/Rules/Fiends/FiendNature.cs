#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>The demons that hunt in packs. In words: small ones, and leaders.</summary>
    public enum FiendKind
    {
        /// <summary>What is left when the ribs forget the rest. Low, on four legs, and the only one that catches a runner.</summary>
        Ribling,
        /// <summary>The shadow of somebody who died on the road. It walks like somebody one used to know, and it speaks.</summary>
        Murmur,
        /// <summary>He counts heads. He is always one short. The leader of a pack.</summary>
        Reeve,
    }

    /// <summary>The body of one kind of demon. Never changes. What the distance adds is in <see cref="Depth"/>.</summary>
    public sealed class FiendNature
    {
        private static readonly FiendNature[] Known =
        {
            new FiendNature(FiendKind.Ribling, "ribling", "The Riblings", FoeRank.Small) { Health = 22, Radius = 0.35, Height = 0.6, Weight = Bodies.Ribling, Creep = 1.6, Run = 6.4, Dart = 8, Strike = 1.5, Spin = 9 },
            new FiendNature(FiendKind.Murmur, "murmur", "The Murmurs", FoeRank.Small) { Health = 32, Radius = 0.34, Height = 1.75, Weight = Bodies.Murmur, Creep = 1.25, Run = 5.3, Dart = 6, Strike = 1.4, Spin = 6 },
            new FiendNature(FiendKind.Reeve, "reeve", "The Reeve", FoeRank.Elite) { Health = 300, Radius = 0.5, Height = 2.4, Weight = Bodies.Leader, Creep = 1.5, Run = 4.6, Dart = 5, Strike = 2.4, Spin = 3.4 },
        };

        private FiendNature(FiendKind kind, string id, string name, FoeRank rank) { Kind = kind; Id = id; Name = name; Rank = rank; }

        public static FiendNature Of(FiendKind kind) => Known[(int)kind];
        public static IReadOnlyList<FiendNature> All => Known;

        public FiendKind Kind { get; }
        /// <summary>Begins the names of its moves and sounds.</summary>
        public string Id { get; }
        /// <summary>For reports of a death.</summary>
        public string Name { get; }
        internal FoeRank Rank { get; }
        public bool IsLeader => Rank == FoeRank.Elite;
        /// <summary>In the first step of the depth, against one traveller.</summary>
        public double Health { get; private set; }
        public double Radius { get; private set; }
        public double Height { get; private set; }
        /// <summary>See <see cref="Bodies"/>.</summary>
        public double Weight { get; private set; }
        /// <summary>Metres per second: unseen, in the open, and in a burst.</summary>
        public double Creep { get; private set; }
        public double Run { get; private set; }
        public double Dart { get; private set; }
        /// <summary>How near it comes to strike, and how quickly it turns.</summary>
        internal double Strike { get; private set; }
        internal double Spin { get; private set; }
        /// <summary>What it counts for in the budget of a wave.</summary>
        public int Cost => IsLeader ? 3 : 1;

        /// <summary>Leaders grow with the company. Small ones never do.</summary>
        internal static double Company(int players) => players <= 1 ? 1 : players == 2 ? 1.35 : players == 3 ? 1.7 : 2;

        internal static EntityKind EntityOf(FiendKind kind) => kind == FiendKind.Ribling ? EntityKind.Ribling : kind == FiendKind.Murmur ? EntityKind.Murmur : EntityKind.Reeve;

        /// <summary>The demon that is told of under this kind, or null for everything else.</summary>
        public static FiendKind? KindOf(EntityKind kind) => kind == EntityKind.Ribling ? FiendKind.Ribling : kind == EntityKind.Murmur ? FiendKind.Murmur : kind == EntityKind.Reeve ? FiendKind.Reeve : (FiendKind?)null;
    }
}
