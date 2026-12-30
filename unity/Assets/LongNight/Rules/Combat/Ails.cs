#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>What everybody can see that a foe suffers from. Sent as bits, so the numbers are part of the protocol.</summary>
    [Flags]
    public enum Ail
    {
        None = 0,
        Burning = 1, Chilled = 2, Frozen = 4, Bleeding = 8, Afraid = 16,
        /// <summary>It cannot hide.</summary>
        Candlelit = 32,
        /// <summary>It cannot leave its place.</summary>
        Nailed = 64,
        Limping = 128,
    }

    /// <summary>
    /// The states of one foe. Nothing causes any yet. Gear and skills will change them through methods of this struct
    /// alone, so that every rest and every lid is kept in one place.
    /// </summary>
    internal struct Ails
    {
        public Ail Shown { get; private set; }
    }
}
