#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>
    /// The give and take of a fight up close. Part of what a blow takes is only owed: strike back quickly and it is
    /// won back, hesitate and it drains away. A guard lets little through and all of that is owed, so guarding is a
    /// wager too. Whoever turns a blow aside may answer with one telling blow.
    /// </summary>
    public static class Exchange
    {
        /// <summary>Share of an open wound that can be won back, and of what comes through a guard.</summary>
        public const double OwedShare = 0.45, OwedOnGuard = 1;
        /// <summary>Seconds before what is owed begins to drain, and health lost for good per second after that.</summary>
        public const double Hold = 3, Drain = 12;
        /// <summary>Health won back for each point of a weapon's own damage.</summary>
        public const double Won = 0.5;

        /// <summary>Seconds for which a parried beast staggers, and for which whoever parried it can riposte.</summary>
        public const double ThrownTime = 1.5, RiposteTime = 1.9;
        /// <summary>Multiplies a riposte. No hide protects against one.</summary>
        public const double Riposte = 2.6;

        /// <summary>Share of a stroke's recovery after which a dodge, or the next stroke, may cut it short.</summary>
        public const double DodgeCuts = 0.12, StrokeCuts = 0.42;
    }

    /// <summary>What one player could still win back.</summary>
    internal struct OwedHealth
    {
        private double _until;

        public double Amount { get; private set; }

        /// <summary>A blow has landed. Half of any older debt is forfeit.</summary>
        public void Owe(double damage, bool guarded, double now)
        {
            Amount = Amount * 0.5 + damage * (guarded ? Exchange.OwedOnGuard : Exchange.OwedShare);
            _until = now + Exchange.Hold;
        }

        /// <summary>Lets it drain, and never leaves more than there is room for below full health.</summary>
        public void Step(double health, double now, double dt, double full = 100)
        {
            if (Amount <= 0) return;
            if (now > _until) Amount -= Exchange.Drain * dt;
            Amount = GameMath.Clamp(Amount, 0, Math.Max(0, full - health));
        }

        /// <summary>Strikes back. Returns the health that is won.</summary>
        public double WinBack(double damage)
        {
            double won = Math.Min(Amount, damage * Exchange.Won);
            Amount -= won;
            return won;
        }

        public void Forfeit() => Amount = 0;
    }
}
