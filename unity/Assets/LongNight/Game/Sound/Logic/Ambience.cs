#nullable enable
using System;

namespace LongNight.Sound
{
    /// <summary>
    /// How loud each bed should be. Birds and crickets are the player's warning system: they fail before anything
    /// arrives, and before a beast shows itself everything falls silent.
    /// </summary>
    public sealed class Ambience
    {
        public static readonly string[] Beds = { "amb_city_day", "amb_city_night", "amb_forest_day", "amb_forest_night", "amb_moor", "amb_river", "amb_church", "amb_rain" };
        private const int CityDay = 0, CityNight = 1, ForestDay = 2, ForestNight = 3, Moor = 4, River = 5, Church = 6, Rain = 7;

        private readonly double[] _wanted = new double[8], _now = new double[8];

        /// <summary>Present level of each bed, in the order of <see cref="Beds"/>.</summary>
        public double[] Levels => _now;

        public void Step(in MoodFacts m, double dt)
        {
            Aim(m);
            for (int i = 0; i < _now.Length; i++)
            {
                // Life falls silent quickly and comes back slowly.
                double rate = _wanted[i] < _now[i] && (m.Hush > 0.3 || m.Danger > 0.5) ? 1.6 : 0.45;
                _now[i] += (_wanted[i] - _now[i]) * (1 - Math.Exp(-rate * dt));
                if (_now[i] < 0.0005 && _wanted[i] == 0) _now[i] = 0;
            }
        }

        private void Aim(in MoodFacts m)
        {
            Array.Clear(_wanted, 0, _wanted.Length);
            bool city = m.Place == "city" || m.Place == "square", church = m.Place == "church" || m.Indoors;
            double outside = church ? 0.22 : 1, quiet = 1 - Clamp(m.Hush);
            // What is alive is scared by danger. Wind and water are not, but the hush takes them as well.
            double alive = quiet * (1 - 0.9 * Clamp(m.Danger)), dead = 0.25 + 0.75 * quiet;
            if (city) _wanted[m.Night ? CityNight : CityDay] = (m.Night ? 0.7 : m.Place == "square" ? 0.8 : 0.6) * outside * (m.Night ? dead : alive);
            else if (m.Place == "moor" || m.Place == "abbey") _wanted[Moor] = 0.75 * outside * dead;
            else
            {
                _wanted[m.Night ? ForestNight : ForestDay] = (m.Place == "forest" ? 0.75 : 0.5) * outside * alive;
                _wanted[Moor] = (m.Place == "forest" ? 0.12 : 0.28) * outside * dead;
            }
            if (m.Place == "bridge") _wanted[River] = 0.9 * dead;
            if (church) _wanted[Church] = 0.7;
            double rain = m.Weather == "storm" ? 1 : m.Weather == "rain" ? 0.7 : 0;
            _wanted[Rain] = rain * (church ? 0.35 : 1);
        }

        private static double Clamp(double v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }

    /// <summary>Lonely sounds around the listener, now and then. Each one is a place in the dark, not a loop.</summary>
    public sealed class Scatter
    {
        private readonly Random _random;
        private double _next = 6, _thunder = 10;

        public Scatter(Random random) => _random = random;

        public struct Shot { public string Cue; public double Angle, Distance, Height, Level; }

        /// <summary>True when something sounds now.</summary>
        public bool Step(in MoodFacts m, double dt, out Shot shot)
        {
            shot = default;
            if (m.Title) return false;
            if (m.Weather == "storm" && (_thunder -= dt) < 0)
            {
                _thunder = 14 + _random.NextDouble() * 40;
                shot = new Shot { Cue = "thunder", Angle = Turn(), Distance = 70, Height = 40, Level = m.Indoors ? 0.5 : 1 };
                return true;
            }
            // Silence is the warning, so nothing breaks it.
            if (m.Hush > 0.3 || m.Danger > 0.55 || m.BossPhase > 0) { _next = Math.Max(_next, 9); return false; }
            if ((_next -= dt) > 0) return false;
            bool city = m.Place == "city" || m.Place == "square";
            _next = (m.Night ? 11 : 17) + _random.NextDouble() * (m.Night ? 24 : 32);
            shot = new Shot { Cue = city ? "shot_city" : "shot_forest", Angle = Turn(), Distance = 14 + _random.NextDouble() * 24, Height = city ? 2.5 : 1.5, Level = (m.Indoors ? 0.35 : 0.8) * (0.6 + _random.NextDouble() * 0.4) };
            return true;
        }

        private double Turn() => _random.NextDouble() * Math.PI * 2;
    }
}
