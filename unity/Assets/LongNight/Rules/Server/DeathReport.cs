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

        private string Seen => Dawns == 0 ? "who did not see a dawn" : Dawns == 1 ? "who saw one dawn" : $"who saw {Dawns} dawns";

        /// <summary>What is carved on the grave.</summary>
        public string Inscription => $"Here lies {Name}, {Callings.Get(Calling).Name.ToLowerInvariant()}, {Seen}. " + (Killer == null ? "The road took them." : $"Killed by {Species.Of(Killer.Value).Name}.");

        /// <summary>How it ended, for the one whom it happened to.</summary>
        public string Account
        {
            get
            {
                string by = Killer == null ? "The road took you" : $"{Species.Of(Killer.Value).Name} took you" + (Moves.TryGet(Blow, out Move move) ? $", with {move.Title}" : "");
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
