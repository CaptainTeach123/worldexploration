#nullable enable
using System;

namespace LongNight.Day
{
    public struct Rgb
    {
        public float r, g, b;
        public Rgb(float r, float g, float b) { this.r = r; this.g = g; this.b = b; }
    }

    /// <summary>Where the sun or the moon stands: degrees from north over east, degrees above the horizon, and the share of its light that arrives.</summary>
    public struct Aloft { public float azimuth, height, share; }

    /// <summary>How the world looks at one moment. Lux, nits and EV as in World/day.json.</summary>
    public struct DayLook
    {
        public Aloft sun, moon;
        public float sunLux, moonLux, skyNits, fogMetres, fogHeight, mist, mistHeight, ev, contrast, saturation, frost, dew, smoke, motes;
        public Rgb sunColor, moonColor, skyTop, skyMiddle, skyLow, fogColor, shadowTint, lightTint;
    }

    /// <summary>
    /// The look of a whole day as one smooth line through the moments of World/day.json. Every value follows a cubic that
    /// never goes beyond its two neighbours, so nothing flares or dips between moments, and the end of the night runs into
    /// the dawn. Light and fog are read on a logarithmic scale, as the eye does. Knows nothing of Unity. Makes no garbage.
    /// tools/unity/detail/day.py does the same sums for pictures.
    /// </summary>
    public sealed class DayCurve
    {
        private const int Scalars = 14, Colours = 8, Channels = Scalars + Colours * 3;
        /// <summary>Channels 0 to 3 are stored as powers of two.</summary>
        private const int Logarithmic = 4;

        private readonly DayFile _file;
        private readonly double[] _times;
        private readonly double[,] _value, _slope;
        private double _sunRise, _sunSpan, _moonRise, _moonSpan;
        private Span _windows, _lamps;
        private DayPhases _phases;

        private struct Span { public double from, to, outFrom, outTo, last; }

        public DayCurve(DayFile file, DayPhases phases)
        {
            if (file.moments.Length < 3) throw new ArgumentException("A day needs at least three moments.", nameof(file));
            _file = file;
            _times = new double[file.moments.Length];
            _value = new double[Channels, file.moments.Length];
            _slope = new double[Channels, file.moments.Length];
            Phases = phases;
        }

        /// <summary>Setting other phases moves every moment to where it belongs in them.</summary>
        public DayPhases Phases { get => _phases; set { _phases = value; Lay(); } }

        private void Lay()
        {
            var order = (MomentEntry[])_file.moments.Clone();
            var times = new double[order.Length];
            for (int i = 0; i < order.Length; i++) times[i] = When(order[i].phase, order[i].at);
            Array.Sort(times, order);
            int n = order.Length;
            for (int i = 0; i < n; i++)
            {
                _times[i] = times[i];
                MomentEntry m = order[i];
                int c = 0;
                void Put(double v) => _value[c++, i] = v;
                void PutColour(float[] v) { Put(v[0]); Put(v[1]); Put(v[2]); }
                Put(Math.Log(m.sunLux, 2)); Put(Math.Log(m.moonLux, 2)); Put(Math.Log(m.skyNits, 2)); Put(Math.Log(m.fogMetres, 2));
                Put(m.fogHeight); Put(m.mist); Put(m.mistHeight); Put(m.ev); Put(m.contrast); Put(m.saturation); Put(m.frost); Put(m.dew); Put(m.smoke); Put(m.motes);
                PutColour(m.sunColor); PutColour(m.moonColor); PutColour(m.skyTop); PutColour(m.skyMiddle); PutColour(m.skyLow); PutColour(m.fogColor); PutColour(m.shadowTint); PutColour(m.lightTint);
            }
            for (int c = 0; c < Channels; c++)
            {
                for (int i = 0; i < n; i++)
                {
                    int before = (i + n - 1) % n, after = (i + 1) % n;
                    double h0 = DayPhases.Wrap(_times[i] - _times[before]), h1 = DayPhases.Wrap(_times[after] - _times[i]);
                    double a = (_value[c, i] - _value[c, before]) / h0, b = (_value[c, after] - _value[c, i]) / h1;
                    // Flat at every peak, otherwise the harmonic mean of the two sides.
                    _slope[c, i] = a * b <= 0 ? 0 : (3 * (h0 + h1)) / ((2 * h1 + h0) / a + (h1 + 2 * h0) / b);
                }
            }
            _sunRise = When(_file.sun.rise); _sunSpan = DayPhases.Wrap(When(_file.sun.set) - _sunRise);
            _moonRise = When(_file.moon.rise); _moonSpan = DayPhases.Wrap(When(_file.moon.set) - _moonRise);
            _windows = Read(_file.windows); _lamps = Read(_file.lamps);
        }

        private Span Read(SpanEntry s) => new Span { from = When(s.from), to = When(s.to), outFrom = When(s.outFrom), outTo = When(s.outTo), last = s.last };
        private double When(WhenEntry w) => When(w.phase, w.at);
        private double When(string phase, double at) => _phases.When(phase, at);

        /// <summary>The look at a time from 0 to 1 in the cycle.</summary>
        public void Sample(double time, out DayLook look)
        {
            time = DayPhases.Wrap(time);
            int n = _times.Length, i = n - 1;
            for (int k = 0; k < n; k++) { if (_times[k] <= time) i = k; else break; }
            if (_times[0] > time) i = n - 1;
            int next = (i + 1) % n;
            double h = DayPhases.Wrap(_times[next] - _times[i]), u = DayPhases.Wrap(time - _times[i]) / h;
            look = default;
            look.sunLux = Read(0, i, next, u, h); look.moonLux = Read(1, i, next, u, h); look.skyNits = Read(2, i, next, u, h); look.fogMetres = Read(3, i, next, u, h);
            look.fogHeight = Read(4, i, next, u, h); look.mist = Read(5, i, next, u, h); look.mistHeight = Read(6, i, next, u, h); look.ev = Read(7, i, next, u, h);
            look.contrast = Read(8, i, next, u, h); look.saturation = Read(9, i, next, u, h); look.frost = Read(10, i, next, u, h); look.dew = Read(11, i, next, u, h); look.smoke = Read(12, i, next, u, h); look.motes = Read(13, i, next, u, h);
            look.sunColor = Colour(0, i, next, u, h); look.moonColor = Colour(1, i, next, u, h); look.skyTop = Colour(2, i, next, u, h); look.skyMiddle = Colour(3, i, next, u, h);
            look.skyLow = Colour(4, i, next, u, h); look.fogColor = Colour(5, i, next, u, h); look.shadowTint = Colour(6, i, next, u, h); look.lightTint = Colour(7, i, next, u, h);
            look.sun = Along(_file.sun, _sunRise, _sunSpan, time);
            look.moon = Along(_file.moon, _moonRise, _moonSpan, time);
        }

        private Rgb Colour(int k, int i, int next, double u, double h) => new Rgb(Read(Scalars + k * 3, i, next, u, h), Read(Scalars + k * 3 + 1, i, next, u, h), Read(Scalars + k * 3 + 2, i, next, u, h));

        private float Read(int c, int i, int next, double u, double h)
        {
            double u2 = u * u, u3 = u2 * u;
            double v = (2 * u3 - 3 * u2 + 1) * _value[c, i] + (u3 - 2 * u2 + u) * h * _slope[c, i] + (3 * u2 - 2 * u3) * _value[c, next] + (u3 - u2) * h * _slope[c, next];
            return (float)(c < Logarithmic ? Math.Pow(2, v) : v);
        }

        private static Aloft Along(PathEntry p, double rise, double span, double time)
        {
            double u = DayPhases.Wrap(time - rise) / span;
            if (u <= 0 || u >= 1) return new Aloft { azimuth = u <= 0 ? p.azimuth[0] : p.azimuth[1] };
            double height = p.top * Math.Pow(Math.Sin(Math.PI * u), 0.8), k = Math.Min(1, height / p.fade);
            return new Aloft { azimuth = (float)(p.azimuth[0] + (p.azimuth[1] - p.azimuth[0]) * u), height = (float)height, share = (float)(k * k * (3 - 2 * k)) };
        }

        /// <summary>How brightly a window burns when the rules say nothing about the house. <paramref name="order"/> is its own number from 0 to 1.</summary>
        public float Window(double time, float order) => Burning(_windows, time, order);

        /// <summary>The same for a street lamp. The lamplighter comes to low numbers first.</summary>
        public float Lamp(double time, float order) => Burning(_lamps, time, order);

        private static float Burning(in Span s, double time, float order)
        {
            // Taking a flame up takes a couple of seconds of a twelve-minute day.
            const double kindle = 0.004;
            double on = s.from + DayPhases.Wrap(s.to - s.from) * order, off = order < s.last ? s.outTo + 0.12 : s.outFrom + DayPhases.Wrap(s.outTo - s.outFrom) * Shuffle(order);
            double since = DayPhases.Wrap(time - on), burns = DayPhases.Wrap(off - on);
            if (since < burns) return (float)Math.Min(1, since / kindle);
            return (float)Math.Max(0, 1 - (since - burns) / kindle);
        }

        /// <summary>The first to light a lamp are not the first to put it out.</summary>
        private static double Shuffle(float order) => DayPhases.Wrap(order * 7.618 + 0.37);
    }
}
