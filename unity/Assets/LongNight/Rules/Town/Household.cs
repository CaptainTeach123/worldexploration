#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// The hours of a house whose people never come out of doors. Each has its own, so that windows light and shutters
    /// open one by one. Some houses never wake at all: the sickness was there.
    /// </summary>
    internal readonly struct Household
    {
        /// <summary>Share of the houses in which nobody is left.</summary>
        private const double Empty = 0.16;

        private readonly Hour _wake, _lamp, _bed;
        private readonly bool _isDead;
        /// <summary>Somebody with a timetable lives here and opens the shutters by hand.</summary>
        public readonly bool HasResident;

        private Household(Hour wake, Hour lamp, Hour bed, bool isDead, bool hasResident) { _wake = wake; _lamp = lamp; _bed = bed; _isDead = isDead; HasResident = hasResident; }

        public static Household[] Draw(TownPlan plan, IReadOnlyList<Timetable> tables, Rng random)
        {
            var homes = new HashSet<int>();
            foreach (Timetable t in tables) if (t.Home != null) homes.Add(t.Home.Number);
            var all = new Household[plan.Houses.Count];
            for (int i = 0; i < all.Length; i++)
            {
                double wake = random.Next(), lamp = random.Next(), bed = random.Next();
                bool lives = homes.Contains(i), isDead = random.Next() < Empty && !lives;
                all[i] = new Household(wake < 0.8 ? Hour.Dawn(0.1 + wake) : Hour.Day((wake - 0.8) * 0.3), Hour.Dusk(0.05 + lamp * 0.85), Hour.Night(0.08 + bed * bed * 0.6), isDead, lives);
            }
            return all;
        }

        public bool HasShuttersOpen(double seconds, DayCycle c) => !_isDead && seconds > _wake.In(c) && seconds < _lamp.In(c) + c.Twilight * 0.12;
        /// <summary>From the lighting of the lamp until bed, and again for a moment in the dark of the morning.</summary>
        public bool HasLight(double seconds, DayCycle c) => !_isDead && ((seconds > _lamp.In(c) && seconds < _bed.In(c)) || (seconds > _wake.In(c) - c.Dawn * 0.12 && seconds < c.Dawn * 0.75));
        public bool HasSmoke(double seconds, DayCycle c) => !_isDead && ((seconds > _wake.In(c) && seconds < c.Dawn + c.Day * 0.35) || (seconds > _lamp.In(c) - c.Day * 0.12 && seconds < _bed.In(c) + c.Night * 0.1));
    }

    internal sealed partial class TownFolk
    {
        private void StepHouseholds()
        {
            double seconds = _clock.Seconds;
            for (int i = 0; i < _households.Length; i++)
            {
                Household h = _households[i];
                Change(State.Windows.Set(i, h.HasLight(seconds, _clock.Cycle)));
                Change(State.Smoke.Set(i, h.HasSmoke(seconds, _clock.Cycle)));
                if (!h.HasResident) Change(State.Shutters.Set(i, h.HasShuttersOpen(seconds, _clock.Cycle)));
            }
        }
    }
}
