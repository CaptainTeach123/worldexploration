#nullable enable
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// Whom the shadow of a Professor feeds on, worked out from what a client is told as the server works it out in
    /// GameServer.StepShadow. So what is drawn on them never shows anybody who loses nothing.
    /// </summary>
    public sealed class ShadowPrey
    {
        private static readonly Means Hers = Means.Of(CallingId.Professor);

        private readonly Remote[] _found = new Remote[Hers.ShadowMouths];
        private readonly double[] _gaps = new double[Hers.ShadowMouths];

        /// <summary>The nearest comes first.</summary>
        public int Count { get; private set; }
        public Remote this[int place] => _found[place];

        /// <param name="x">Where she stood in the newest snapshot. All places are from it, because several often touch her and a hand's breadth decides.</param>
        public void Look(Dictionary<int, Remote> remotes, WorldMap map, double x, double z)
        {
            Count = 0;
            if (map.IsSanctuary(x, z)) return;
            foreach (KeyValuePair<int, Remote> pair in remotes)
            {
                Remote r = pair.Value;
                if (!Targets.IsFoe(r.State.Kind) || !(r.State.Health > 0) || !Throng.IsSolid(r.State)) continue;
                double radius = FiendNature.KindOf(r.State.Kind) is FiendKind k ? FiendNature.Of(k).Radius : Species.Of(Targets.CreatureOf(r.State.Kind)).Radius;
                double gap = GameMath.Distance(x, z, r.State.X, r.State.Z) - radius;
                if (gap > Hers.ShadowReach || (Count == _found.Length && gap >= _gaps[Count - 1]) || (Targets.IsFiend(r.State.Kind) && IsHeldOff(remotes, r, x, z))) continue;
                int at = Count < _found.Length ? Count++ : Count - 1;
                for (; at > 0 && _gaps[at - 1] > gap; at--) { _gaps[at] = _gaps[at - 1]; _found[at] = _found[at - 1]; }
                _gaps[at] = gap; _found[at] = r;
            }
        }

        /// <summary>A fire or a ring of salt lies between them.</summary>
        private static bool IsHeldOff(Dictionary<int, Remote> remotes, Remote foe, double x, double z)
        {
            foreach (KeyValuePair<int, Remote> pair in remotes)
            {
                EntityState e = pair.Value.State;
                double holds = e.Kind == EntityKind.Ward ? Survival.WardHolds : e.Kind == EntityKind.Fire ? Survival.FireHolds(e.Light ?? 0) : 0;
                if (holds > 0 && GameMath.Distance(x, z, e.X, e.Z) < holds && GameMath.Distance(foe.State.X, foe.State.Z, e.X, e.Z) >= holds) return true;
            }
            return false;
        }
    }
}
