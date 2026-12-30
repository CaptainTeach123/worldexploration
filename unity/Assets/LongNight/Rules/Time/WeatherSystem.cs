#nullable enable
using System;

namespace LongNight.Rules
{
    public enum Weather { Clear, Overcast, Mist, Rain, Storm }

    /// <summary>Drifts from one kind of weather to the next, and soaks or dries the ground.</summary>
    public sealed class WeatherSystem
    {
        /// <summary>What may follow each kind. An entry given twice is twice as likely.</summary>
        private static readonly Weather[][] Next =
        {
            new[] { Weather.Clear, Weather.Overcast, Weather.Overcast },
            new[] { Weather.Clear, Weather.Mist, Weather.Rain, Weather.Overcast },
            new[] { Weather.Overcast, Weather.Mist, Weather.Rain },
            new[] { Weather.Overcast, Weather.Rain, Weather.Storm, Weather.Mist },
            new[] { Weather.Rain, Weather.Rain },
        };

        private readonly Pace _pace;
        private double _untilChange;

        internal WeatherSystem(Pace pace) { _pace = pace; _untilChange = pace.WeatherFirst; }

        public Weather Current { get; internal set; } = Weather.Overcast;
        /// <summary>How wet the ground is, in 0..1.</summary>
        public double Wetness { get; private set; } = 0.35;

        /// <summary>How fast a camp fire burns.</summary>
        public double FireBurnRate => Current == Weather.Storm ? 2.2 : Current == Weather.Rain ? 1.5 : 1;

        internal void Advance(double dt, Rng rng)
        {
            _untilChange -= dt;
            if (_untilChange <= 0)
            {
                Current = rng.Pick(Next[(int)Current]);
                _untilChange = rng.Range(_pace.WeatherLeast, _pace.WeatherMost);
            }
            double target = Current == Weather.Rain || Current == Weather.Storm ? 1 : Current == Weather.Mist ? 0.5 : 0.15;
            Wetness += (target - Wetness) * dt * (target > Wetness ? _pace.SoakRate : _pace.DryRate);
        }

        /// <summary>Holds one kind of weather. For development.</summary>
        internal void Hold(Weather weather)
        {
            Current = weather;
            _untilChange = 9999;
            Wetness = weather == Weather.Rain || weather == Weather.Storm ? 1 : weather == Weather.Clear ? 0.15 : 0.5;
        }
    }
}
