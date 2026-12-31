#nullable enable
using System;

namespace LongNight.View
{
    /// <summary>
    /// Decides when the view turns by itself to look along a street. Whoever has walked in one for two seconds, with no beast and no
    /// turn by hand for twenty, gets one slow turn of 45 degrees, and the old view back in the open. Holds no engine.
    /// </summary>
    public sealed class StreetView
    {
        private const float Settle = 2, Quiet = 20, Slow = 4;
        private float _inside, _outside, _quiet = Quiet, _turning, _given;

        /// <summary>True while a turn that nobody asked for is under way.</summary>
        public bool IsTurning => _turning > 0;

        public void TurnedByHand() { _quiet = 0; _given = 0; _turning = 0; }

        /// <summary>0 for a street that runs north to south, 90 for one that runs east to west, or null in the open. In Unity's space; tools/unity/streets/plan.ts has the same streets.</summary>
        public static float? Street(float x, float z)
        {
            if (Math.Abs(x) < 5.4f && z > -117 && z < -28) return 0;
            if (Math.Abs(z + 3) < 4.2f && Math.Abs(x) > 40 && Math.Abs(x) < 98) return 90;
            return null;
        }

        /// <summary>Returns by how many degrees the view has to turn now, which is nearly always 0.</summary>
        public float Step(float x, float z, float turn, bool danger, float dt)
        {
            _quiet = danger ? 0 : _quiet + dt;
            _turning = danger ? 0 : Math.Max(0, _turning - dt);
            float? street = Street(x, z);
            _inside = street == null ? 0 : _inside + dt;
            _outside = street != null ? 0 : _outside + dt;
            if (_quiet < Quiet || _turning > 0) return 0;
            if (street is float way)
            {
                // How far the nearer end of the street lies from where the view looks now, between -90 and 90.
                float off = Wrap(way - turn, 180);
                if (_inside < Settle || Math.Abs(off) < 1 || Math.Abs(off) > 46) return 0;
                _given += off; _turning = Slow;
                return off;
            }
            if (_outside < Settle || _given == 0) return 0;
            float back = Math.Max(-45, Math.Min(45, -_given));
            _given = 0; _turning = Slow;
            return back;
        }

        private static float Wrap(float degrees, float round) { degrees %= round; return degrees > round / 2 ? degrees - round : degrees <= -round / 2 ? degrees + round : degrees; }
    }
}
