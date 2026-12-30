#nullable enable
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Sound;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>
    /// What work sounds like, at the moment of the movement at which it makes a noise. Recordings that exist stand in where there is one that
    /// fits. Those that do not exist yet are named in tools/unity/cues.txt and stay silent until somebody makes them.
    /// </summary>
    internal sealed class StreetSounds
    {
        /// <summary>Beyond this nobody hears a coin.</summary>
        private const float Pocket = 5;

        private readonly struct Noise
        {
            public readonly Layer Layer; public readonly float Every, At;
            public Noise(string cue, double level, double pitch, float every, float at) { Layer = new Layer(cue, level, pitch); Every = every; At = at; }
        }

        /// <summary>The length of one round and the moment in it, as in StreetWorks.cs and Burdens.cs. Nobody is exactly in time, so a beat may be missed by a tenth of a second.</summary>
        private static readonly Dictionary<string, Noise> Noises = new Dictionary<string, Noise>
        {
            [Pastime.Hammer] = new Noise("parry", 0.16, 0.62, 1.05f, 0.82f), [Pastime.Nail] = new Noise("impact_wood", 0.30, 1.45, 1.25f, 0.62f), [Pastime.BoardUp] = new Noise("impact_wood", 0.36, 1.2, 0.65f, 0.4f),
            [Pastime.Chop] = new Noise("impact_wood", 0.55, 0.95, 2.8f, 0.58f), [Pastime.Saw] = new Noise("cloth_move", 0.9, 0.6, 0.85f, 0.4f), [Pastime.Scrub] = new Noise("cloth_move", 0.7, 0.8, 0.75f, 0.3f),
            [Pastime.Sweep] = new Noise("step_leaves", 0.42, 0.9, 1.7f, 0.2f), [Pastime.Dig] = new Noise("step_earth", 0.9, 0.7, 3.4f, 0.3f), [Pastime.CountCoins] = new Noise("coin", 0.10, 1.1, 0.77f, 0.5f),
            [Pastime.Toll] = new Noise("hand_bell", 0.35, 0.8, 2.6f, 0.28f), [Pastime.Knock] = new Noise("impact_wood", 0.30, 0.8, 2.6f, 0.14f), [Pastime.Cough] = new Noise("street_cough", 1, 1, 6.5f, 0.2f), [Pastime.CallOut] = new Noise("street_call", 1, 1, 6, 0.2f),
            [Pastime.Converse] = new Noise("street_murmur", 0.8, 1, 5.5f, 0.05f), [Pastime.Haggle] = new Noise("street_murmur", 1, 1.05, 6.5f, 0.05f), [Pastime.Slops] = new Noise("impact_wet", 0.35, 1.2, 4.5f, 0.45f),
        };

        private readonly SoundBoard _board;
        private readonly Dictionary<int, (string Act, double Time)> _before = new Dictionary<int, (string, double)>();
        public StreetSounds(SoundBoard board) => _board = board;

        public void Work(int who, string act, double time, Vector3 at, Vector3 ear)
        {
            _before.TryGetValue(who, out (string Act, double Time) was); _before[who] = (act, time);
            if (was.Act != act || !Noises.TryGetValue(act, out Noise n)) return;
            double beat = n.Every * n.At;
            if (System.Math.Floor((time - beat) / n.Every) <= System.Math.Floor((was.Time - beat) / n.Every) || time < beat) return;
            if (act == Pastime.CountCoins && (at - ear).sqrMagnitude > Pocket * Pocket) return;
            if (_before.Count > 400) _before.Clear();
            if (_board.Has(n.Layer.Cue)) _board.PlayLayer(n.Layer, at + Vector3.up, 1);
        }
    }
}
