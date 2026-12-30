#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    public readonly struct NoiseMade
    {
        public readonly double X, Z;
        /// <summary>How far it carries, in metres.</summary>
        public readonly double Loudness;
        public readonly double Time;
        /// <summary>The player who made it.</summary>
        public readonly int By;

        internal NoiseMade(double x, double z, double loudness, double time, int by) { X = x; Z = z; Loudness = loudness; Time = time; By = by; }
    }

    /// <summary>How well a creature sees and hears.</summary>
    public sealed class Senses
    {
        private readonly double _sight, _edgeOfSight, _hearing, _lightUse;

        /// <param name="sight">Metres.</param>
        /// <param name="fieldOfView">Radians, all of it.</param>
        /// <param name="hearing">Multiplies how far noises carry.</param>
        /// <param name="lightUse">How much light helps it to see: 0 ignores light, and 1 depends on it.</param>
        internal Senses(double sight, double fieldOfView, double hearing, double lightUse) { _sight = sight; _edgeOfSight = StableMath.Cos(fieldOfView / 2); _hearing = hearing; _lightUse = lightUse; }

        /// <summary>How plainly a player can be seen, from 0 to 1, if nothing stands between.</summary>
        internal double Visibility(double x, double z, double yaw, Prey prey, double ambient)
        {
            double dx = prey.X - x, dz = prey.Z - z, d = StableMath.Hypot(dx, dz);
            double lit = GameMath.Clamp(ambient + prey.Light);
            double range = _sight * (1 - _lightUse + _lightUse * (0.35 + 0.65 * lit)) * (prey.Crouched ? 0.55 : 1) * (prey.Speed > 0.3 ? 1 : 0.8);
            if (d > range) return 0;
            double facing = d < 3 ? 1 : (dx * StableMath.Sin(yaw) + dz * StableMath.Cos(yaw)) / d;
            return facing < _edgeOfSight ? 0 : GameMath.Clamp(1.15 - d / range);
        }

        /// <summary>How loud a noise is here, from 0 to 1.</summary>
        internal double Audibility(double x, double z, in NoiseMade noise)
        {
            double d = GameMath.Distance(noise.X, noise.Z, x, z), range = noise.Loudness * _hearing;
            return d >= range ? 0 : 1 - d / range;
        }
    }

    /// <summary>When and where a creature last noticed each player, and how sure of them it is.</summary>
    public sealed class Memory
    {
        private const double FadeAfter = 1.5, FadeTime = 25;
        private readonly List<Trace> _traces = new List<Trace>();

        internal sealed class Trace
        {
            public int Id;
            public double X, Z, Time, Awareness;
        }

        internal IReadOnlyList<Trace> Traces => _traces;

        internal void Clear() => _traces.Clear();

        internal Trace? Of(int id)
        {
            foreach (Trace t in _traces) if (t.Id == id) return t;
            return null;
        }

        internal void Note(int id, double x, double z, double now, double gain)
        {
            Trace? t = Of(id);
            if (t == null) _traces.Add(t = new Trace { Id = id });
            t.X = x; t.Z = z; t.Time = now; t.Awareness = GameMath.Clamp(t.Awareness + gain);
        }

        internal void Fade(double now, double dt)
        {
            for (int i = 0; i < _traces.Count;)
            {
                Trace t = _traces[i];
                if (now - t.Time > FadeAfter) t.Awareness -= dt / FadeTime;
                if (t.Awareness <= 0) _traces.RemoveAt(i); else i++;
            }
        }

        /// <summary>The player it is most sure of.</summary>
        internal Trace? Surest()
        {
            Trace? best = null;
            foreach (Trace t in _traces) if (best == null || t.Awareness > best.Awareness) best = t;
            return best;
        }
    }
}
