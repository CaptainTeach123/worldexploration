#nullable enable
using System;

namespace LongNight.Session
{
    /// <summary>
    /// The time of an act as it is shown. A blow that lands holds both bodies still for a few frames, which the eye reads
    /// as weight. The simulation never stops, so the shown time then hurries until it has caught up.
    /// </summary>
    public sealed class ActClock
    {
        /// <summary>How much faster than real time it catches up.</summary>
        private const double Hurry = 1.6;

        private double _behind, _held;
        private string _act = "";

        /// <summary>What the player asks for with a button. Such an act is never kept waiting, not even by a blow that has just landed.</summary>
        private static bool IsWilled(string act) => act == "dodge" || act == "light1" || act == "light2" || act == "heavy" || act == "block"
            || act == "cast" || act == "turn_shadow" || act == "turn_light"
            || act == "riposte" || act == "hook";

        /// <summary>Holds still for some seconds.</summary>
        public void Hold(double seconds) => _held = Math.Max(_held, seconds);
        public bool IsHeld => _held > 0;

        /// <summary>Returns the time to show, and how much of this frame passes for the body.</summary>
        public double Show(string act, double time, double dt, out double bodyTime)
        {
            // A new act begins at its beginning, whatever was held before.
            if (act != _act) { _act = act; _behind = Math.Min(_behind, 0.05); if (IsWilled(act)) _held = _behind = 0; }
            if (_held > 0)
            {
                double still = Math.Min(dt, _held);
                _held -= still; _behind += still;
                bodyTime = dt - still;
            }
            else
            {
                double catchUp = Math.Min(_behind, dt * Hurry);
                _behind -= catchUp;
                bodyTime = dt + catchUp;
            }
            return Math.Max(0, time - _behind);
        }
    }
}
