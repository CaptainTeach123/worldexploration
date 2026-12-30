#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>What one player owns and wears, and what their trophies remember. Times are server time in seconds.</summary>
    internal sealed class CharmState
    {
        private readonly int[] _degrees = new int[Trophies.All.Count];

        /// <summary>When each trophy answers again.</summary>
        public double[] ReadyAt { get; } = new double[Trophies.All.Count];
        /// <summary>Replaced, never changed, because snapshots share it.</summary>
        public TrophyId[] Worn { get; set; } = System.Array.Empty<TrophyId>();
        /// <summary>Replaced, never changed, like the other.</summary>
        public OwnedTrophy[] Owned { get; private set; } = System.Array.Empty<OwnedTrophy>();

        /// <summary>Until when the clause is invoked, the candles burn, and nothing can touch them.</summary>
        public double PactUntil, CrownUntil, SparedUntil;
        /// <summary>Until when no blow throws them off balance, and how many ripostes one parry still gives.</summary>
        public double FirmUntil;
        public int Counts;
        /// <summary>The candles have burnt this night.</summary>
        public bool CrownSpent;
        /// <summary>Life that a blessed meal leaves them with in place of the next killing blow. Zero for no blessing.</summary>
        public double Grace;
        /// <summary>Since when they have stood still, and from when they can be overlooked again.</summary>
        public double StillSince, SeenUntil;
        public bool IsOverlooked;
        public int Thorns;
        /// <summary>The trader whose page the ledger falls open at.</summary>
        public string Trader = "";

        public int DegreeOf(TrophyId id) => _degrees[(int)id];

        public void Own(TrophyId id, int degree)
        {
            _degrees[(int)id] = degree;
            var owned = new List<OwnedTrophy>();
            for (int i = 0; i < _degrees.Length; i++) if (_degrees[i] > 0) owned.Add(new OwnedTrophy((TrophyId)i, _degrees[i]));
            Owned = owned.ToArray();
        }

        public bool Wears(TrophyId id) => System.Array.IndexOf(Worn, id) >= 0;
    }

    /// <summary>The part of it that is kept in a save. Times are seconds that are left.</summary>
    public sealed class CharmSave
    {
        public Dictionary<TrophyId, int> Owned { get; } = new Dictionary<TrophyId, int>();
        public List<TrophyId> Worn { get; } = new List<TrophyId>();
        public Dictionary<TrophyId, double> Waits { get; } = new Dictionary<TrophyId, double>();
        public bool CrownSpent { get; set; }
        public double Grace { get; set; }
        public string Trader { get; set; } = "";
    }
}
