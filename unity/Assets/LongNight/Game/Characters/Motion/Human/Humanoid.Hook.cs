#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    // The left side of a Veteran: a launcher with a hook where the forearm was. The bones of that forearm are still there, and
    // carry the launcher and everything that the left hand of others would. See HookBlows.
    public sealed partial class Humanoid
    {
        private static readonly Track Shoots = new Track(HookBlows.Shot(), 0.3f, 0.05f, 0.15f), Hangs = new Track(HookBlows.Hauled(), 0.1f, 0.1f, 1.2f);

        /// <summary>The launcher, from the elbow, with the hook along +Y. Only for whoever has one.</summary>
        public Held HookArm;
        /// <summary>One hand only, and nothing that the other would hold is held by it.</summary>
        public bool HasHook => _style.HasHook;

        private static bool IsHooking(string act) => act == "hook" || act == "haul";

        /// <summary>Raises the launcher, or is pulled along behind it. False for every other act.</summary>
        private bool Winch(in ActorFrame f, string act, float walk, float dt)
        {
            if (!_style.HasHook || !IsHooking(act)) return false;
            if (f.Weapon != null && _armed > 0.02f) Ready(f, walk);
            Track t = act == "hook" ? Shoots : Hangs; t.Sample(f.ActTime, _v);
            float hips = 1 - _legsBusy * 0.8f, k = act == "haul" ? 1 : Turn.Smooth(0, 0.1f, f.ActTime);
            Strike(_v, k, hips * k, 1, false, false); _grips = 0;
            Footing(t, 0); _stance = Turn.Damp(_stance, 1 - walk, 12, dt); _ease = 0.12f;
            return true;
        }

        /// <summary>Where the launcher is, once the arm is where it stays.</summary>
        private void Harness()
        {
            HookArm.Shown = _style.HasHook; if (!HookArm.Shown) return;
            Vector3 elbow = _s.P[_lf], along = Turn.Unit(_s.P[_lh] - elbow, -Vector3.UnitY);
            // The drum lies on top when the arm points ahead, and outside when it hangs.
            Vector3 top = Vector3.Lerp(new Vector3(-1, 0.1f, 0), Vector3.UnitY, Turn.Smooth(0.2f, 0.75f, Math.Abs(along.Z)));
            HookArm.Place = elbow; HookArm.Turn = Turn.Frame(along, top);
        }
    }
}
