#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>How near the packs are to a player.</summary>
    public enum PackPress
    {
        None,
        /// <summary>Something goes round them.</summary>
        Stalked,
        /// <summary>They are here.</summary>
        Pressed,
    }

    /// <summary>
    /// What a player knows of the packs around, from what the server told and from what can be seen. It rises at once and is
    /// forgotten when nothing has been seen for a while. It is kept apart from <see cref="Danger"/>, which is for the beasts:
    /// a pack has no music of its own, and no mark of a demon begins the fight with a beast.
    /// </summary>
    public sealed class PackSense
    {
        /// <summary>Seconds without anything in sight after which a pack is taken to be gone.</summary>
        private const double Forgets = 9;
        /// <summary>A little longer than the silence of the server, so that the rush ends it and not the clock.</summary>
        private const double Hushes = 1.5;
        /// <summary>From how near a pack that swarms is a fight. The server gives the same.</summary>
        private const double Upon = 34;

        private readonly Dictionary<int, PackPress> _packs = new Dictionary<int, PackPress>();
        private double _unseen, _hushFor, _nearest = double.PositiveInfinity;

        public PackPress Press { get; private set; }
        /// <summary>0 calm, 0.45 while they stalk, 1 when they are here.</summary>
        public double Level { get; private set; }
        /// <summary>The silence before a rush: 1 at once, and 0 at once when they come.</summary>
        public double Hush => _hushFor > 0 ? 1 : 0;
        /// <summary>Seconds since the silence began, for the eyes that go out in it.</summary>
        public double SinceHush { get; private set; } = 99;

        public void Tell(PackEvent e)
        {
            switch (e.Deed)
            {
                case PackDeed.Stalk: case PackDeed.Chosen: if (!_packs.ContainsKey(e.Pack)) _packs[e.Pack] = PackPress.Stalked; break;
                case PackDeed.Break: _packs[e.Pack] = PackPress.Stalked; break;
                case PackDeed.Hush:
                    _packs[e.Pack] = PackPress.Stalked;
                    // In the middle of a fight with another pack there is no silence to be heard. It is kept for when it frightens.
                    if (!_packs.ContainsValue(PackPress.Pressed) || _nearest >= Upon) { _hushFor = Hushes; SinceHush = 0; }
                    break;
                case PackDeed.Rush: _packs[e.Pack] = PackPress.Pressed; _hushFor = 0; break;
                default: _packs.Remove(e.Pack); if (_packs.Count == 0) _hushFor = 0; break;
            }
            _unseen = 0;
        }

        /// <param name="nearest">Metres to the nearest demon in sight, or infinity.</param>
        public void Step(double nearest, double dt)
        {
            _hushFor = Math.Max(0, _hushFor - dt); SinceHush += dt;
            _nearest = nearest;
            _unseen = nearest < 45 ? 0 : _unseen + dt;
            if (_unseen > Forgets) _packs.Clear();
            Press = PackPress.None;
            foreach (KeyValuePair<int, PackPress> k in _packs) if (k.Value > Press) Press = k.Value;
            // Whoever walks into a pack that somebody else has met is in the middle of it.
            if (nearest < 6 && Press == PackPress.None) Press = PackPress.Stalked;
            double wanted = Press == PackPress.Pressed && nearest < Upon ? 1 : Press != PackPress.None ? 0.45 : 0;
            Level += (wanted - Level) * (1 - Math.Exp(-(wanted > Level ? 5 : 0.45) * dt));
        }

        public void Reset() { _packs.Clear(); _unseen = _hushFor = Level = 0; SinceHush = 99; Press = PackPress.None; _nearest = double.PositiveInfinity; }
    }
}
