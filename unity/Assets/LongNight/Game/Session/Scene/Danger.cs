#nullable enable
using System;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// How close the player is to being hunted, from what they have been told. It rises at once and falls slowly, and it
    /// knows nothing that the player could not know.
    /// </summary>
    public sealed class Danger
    {
        private double _level, _victory;

        /// <summary>0 calm, 1 hunted.</summary>
        public double Level => _level;
        /// <summary>The beast that has shown itself, or null.</summary>
        public CreatureKind? Beast { get; private set; }
        /// <summary>0 without a fight, otherwise 1 to 3.</summary>
        public int Phase { get; private set; }
        /// <summary>True for a while after a beast was slain.</summary>
        public bool Victory => _victory > 0;
        /// <summary>How quiet the world is. It stays quiet until the beast shows itself, and not after.</summary>
        public double Hush { get; private set; }

        public void Tell(BeastEvent e)
        {
            switch (e.Deed)
            {
                case BeastDeed.Meet: Beast = e.Beast; Phase = e.Manner + 1; _victory = 0; break;
                case BeastDeed.Turn: Beast = e.Beast; Phase = Math.Min(3, e.Manner + 1); break;
                case BeastDeed.Slain: Beast = null; Phase = 0; _victory = 34; _level = 0; break;
                default: Beast = null; Phase = 0; break;
            }
        }

        /// <param name="nearest">Distance to the nearest beast in sight, or infinity.</param>
        /// <param name="manner">Its manner, for somebody who arrives in the middle of a fight.</param>
        public void Step(double nearest, CreatureKind? inSight, int manner, bool isFighting, double hush, double dt)
        {
            _victory = Math.Max(0, _victory - dt);
            if (Phase == 0 && isFighting && inSight != null) { Beast = inSight; Phase = manner + 1; }
            // Its end may have been told while the player was away.
            if (Phase > 0 && inSight == null && hush < 0.01) { Beast = null; Phase = 0; }
            double wanted = Phase > 0 ? 1 : inSight != null ? GameMath.Clamp(1.35 - nearest / 45) : hush * 0.35;
            _level += (wanted - _level) * (1 - Math.Exp(-(wanted > _level ? 2.2 : 0.35) * dt));
            double quiet = Phase > 0 ? 0 : inSight != null && nearest < 40 ? 0.35 : hush;
            Hush += (quiet - Hush) * (1 - Math.Exp(-1.2 * dt));
        }

        public void Reset() { _level = _victory = Hush = 0; Beast = null; Phase = 0; }
    }
}
