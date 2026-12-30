#nullable enable
using System;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// How far a Professor is the shadow of herself, from 0 to 1. It follows the act that changes her, and a blow that
    /// strikes her out of it lets her sink back.
    /// </summary>
    public sealed class Shade
    {
        /// <summary>Most that it changes in a second. The act itself needs less, so that this only shows when it is broken off.</summary>
        private const double Quickest = 3;

        private bool _isKnown;

        public double Level { get; private set; }

        /// <param name="act">The act of the body, by the name of the server.</param>
        /// <param name="time">Seconds since it began.</param>
        /// <param name="aura">Null for everybody who has none. It changes when the act is over.</param>
        public double Step(string act, double time, AuraKind? aura, double dt)
        {
            double wanted = aura == AuraKind.Shadow ? 1 : 0;
            if (act == "turn_shadow") wanted = Along(time);
            else if (act == "turn_light") wanted = 1 - Along(time);
            // Whoever is seen for the first time has been what they are for a while.
            Level = _isKnown ? Level + GameMath.Clamp(wanted - Level, -Quickest * dt, Quickest * dt) : wanted;
            _isKnown = true;
            return Level;
        }

        private static double Along(double time) { double t = GameMath.Clamp(time / Healing.TurnTime, 0, 1); return t * t * (3 - 2 * t); }
    }
}
