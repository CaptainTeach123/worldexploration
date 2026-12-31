#nullable enable
using System;

namespace LongNight.Rules
{
    // What the hook of a Veteran does to a demon. See GameServer.Veteran.cs.
    internal sealed partial class Fiend
    {
        /// <summary>
        /// Off its feet, and robbed of whatever it was about to do, for as long as it is dragged and a moment longer. For small ones.
        /// Whoever has struck already keeps its turn, or fetching one that is spent would call the next blow.
        /// </summary>
        internal void Sprawl(double seconds)
        {
            if (Now == State.Burn) return;
            if (Now != State.Thrown || Animation != "thrown") { TakeBack(); Move = null; Blow = null; _isBursting = false; Now = State.Thrown; Replay("thrown"); }
            _pushX = _pushZ = 0; _loss = 0;
            _until = Math.Max(_until, World.Now + seconds); RestsUntil = Math.Max(RestsUntil, _until + 0.4);
        }

        /// <summary>Pulled along a straight line, in steps short enough to notice whatever stands there. False when something does.</summary>
        internal bool Pull(double dx, double dz, double metres)
        {
            for (double left = metres; left > 1e-6; left -= 0.25)
            {
                double step = Math.Min(left, 0.25), x = X + dx * step, z = Z + dz * step;
                // Whoever leans on a wall may step away from it, but nothing is dragged through one. A shade that wades already is
                // drawn on through the water and out of it, and nobody is pulled into it.
                if (!CanStand(x, z) || World.Physics.IsWalled(x, z, 0.05)) return false;
                if (World.Physics.IsBlocked(x, z, 0.05) && !(Wades && World.Physics.IsBlocked(X, Z, 0.05))) return false;
                MoveTo(x, z);
            }
            return true;
        }

        /// <summary>
        /// Nothing turns or moves a leader whose blow is set: its mark lies on the ground already, and no mark ever lies.
        /// </summary>
        internal bool IsPlanted => Now == State.Act && Blow != null && Blow.IsSet;

        internal void SpinTo(double x, double z) => Yaw = GameMath.Heading(x - X, z - Z);
    }
}
