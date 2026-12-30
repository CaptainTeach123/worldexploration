#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Everything that is told about the end of a character: to its player, and later by the grave.</summary>
    public sealed class DeathReport
    {
        public string Name { get; internal set; } = "";
        public CallingId Calling { get; internal set; }
        /// <summary>Dawns seen.</summary>
        public int Dawns { get; internal set; }
        /// <summary>Day of the world on which they died.</summary>
        public int Day { get; internal set; } = 1;
        /// <summary>What killed them. Null when no beast did.</summary>
        public CreatureKind? Killer { get; internal set; }
        /// <summary>Id of the last blow. See <see cref="Moves.TryGet"/>.</summary>
        public string? Blow { get; internal set; }
        /// <summary>The nearest place with a name.</summary>
        public string Place { get; internal set; } = "";
        /// <summary>What is gone with them.</summary>
        public int Coin { get; internal set; }
        public IReadOnlyList<OwnedTrophy> Trophies { get; internal set; } = System.Array.Empty<OwnedTrophy>();

        /// <summary>Who did it, in words. The blow tells of a demon, because only beasts are written down by name.</summary>
        internal string? KillerName => Killer != null ? Species.Of(Killer.Value).Name : Moves.TryGet(Blow, out Move move) && move.Fiend is FiendKind fiend ? FiendNature.Of(fiend).Name : null;

        private string Seen => Dawns == 0 ? "who did not see a dawn" : Dawns == 1 ? "who saw one dawn" : $"who saw {Dawns} dawns";

        /// <summary>What is carved on the grave.</summary>
        public string Inscription => $"Here lies {Name}, {Callings.Get(Calling).Name.ToLowerInvariant()}, {Seen}. " + (KillerName == null ? "The road took them." : $"Killed by {KillerName}.");

        /// <summary>How it ended, for the one whom it happened to.</summary>
        public string Account
        {
            get
            {
                string by = KillerName == null ? "The road took you" : $"{KillerName} took you" + (Moves.TryGet(Blow, out Move move) ? $", with {move.Title}" : "");
                return $"{by}{(Place.Length > 0 ? $", near {Place}" : "")}, on day {Day}.";
            }
        }
    }

    /// <summary>A grave stays for the rest of its world, until too many newer ones stand on it.</summary>
    public sealed class Grave
    {
        internal Grave(DeathReport of, double x, double z, double yaw) { Of = of; X = x; Z = z; Yaw = yaw; }

        public DeathReport Of { get; }
        public double X { get; }
        public double Z { get; }
        public double Yaw { get; }
    }
}
