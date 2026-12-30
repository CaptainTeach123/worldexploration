#nullable enable
namespace LongNight.Rules
{
    /// <summary>One trophy for each beast and calling, in that order. Their names are "hound_soldier" and so on.</summary>
    public enum TrophyId
    {
        HoundSoldier, HoundMerchant, HoundFarmer, HoundCook, HoundProfessor, HoundVeteran,
        MarrowSoldier, MarrowMerchant, MarrowFarmer, MarrowCook, MarrowProfessor, MarrowVeteran,
        WardenSoldier, WardenMerchant, WardenFarmer, WardenCook, WardenProfessor, WardenVeteran,
        VoiceSoldier, VoiceMerchant, VoiceFarmer, VoiceCook, VoiceProfessor, VoiceVeteran,
        SaintSoldier, SaintMerchant, SaintFarmer, SaintCook, SaintProfessor, SaintVeteran,
    }

    /// <summary>What everyone may know about a trophy.</summary>
    public sealed class Trophy
    {
        internal Trophy(TrophyId id, string name, string history, string effect, string deeper, double first, double second, string? call = null, double wait = 0)
        {
            Id = id; Name = name; History = history; Effect = effect; Deeper = deeper; Call = call; Wait = wait; First = first; Second = second;
        }

        public TrophyId Id { get; }
        public CreatureKind Beast => (CreatureKind)((int)Id / Trophies.PerBeast);
        public CallingId Calling => (CallingId)((int)Id % Trophies.PerBeast);
        public string Name { get; }
        /// <summary>Two sentences, told when it comes into somebody's hands.</summary>
        public string History { get; }
        public string Effect { get; }
        /// <summary>What the same beast adds in another world.</summary>
        public string Deeper { get; }
        /// <summary>The words on the button when it has to be called on. Null when it works by itself.</summary>
        public string? Call { get; }
        /// <summary>Seconds until it answers again.</summary>
        public double Wait { get; }
        /// <summary>The number behind the words, for the first and the second degree.</summary>
        internal double First { get; }
        internal double Second { get; }
    }

    /// <summary>A trophy that somebody owns, and how deep it goes: 1 or 2.</summary>
    public readonly struct OwnedTrophy
    {
        public readonly TrophyId Id;
        public readonly int Degree;

        internal OwnedTrophy(TrophyId id, int degree) { Id = id; Degree = degree; }
    }

    /// <summary>A worn trophy that can be called on.</summary>
    public readonly struct RiteState
    {
        public readonly TrophyId Id;
        /// <summary>Seconds until it answers again. Zero when it is ready.</summary>
        public readonly int Left;

        internal RiteState(TrophyId id, int left) { Id = id; Left = left; }
    }
}
