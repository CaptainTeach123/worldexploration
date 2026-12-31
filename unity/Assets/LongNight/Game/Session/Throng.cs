#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// The foes around the player as they will stand when the server uses the next command. It begins with the places of
    /// the newest snapshot, which are exactly those for the first command that the snapshot has not seen, and carries
    /// everybody on by one step for each command after that. So the player is pushed at once, and mostly by as much as the
    /// server will say.
    /// </summary>
    public sealed class Throng
    {
        /// <summary>A little more than what <see cref="Crowd"/> asks for, so that those who come near are drawn right before they touch.</summary>
        private const double Reach = 7;
        /// <summary>Nobody goes on for ever as they last went. For each step.</summary>
        private const double Fades = 0.88, ThrownFades = 0.79;
        /// <summary>Further than this from one snapshot to the next is no walk.</summary>
        private const double Fastest = 25;

        private readonly HashSet<int> _thrown = new HashSet<int>(), _waders = new HashSet<int>();

        /// <summary>For the next command.</summary>
        public Crowd Ahead { get; } = new Crowd();
        /// <summary>Everybody whom the hook of a Veteran could reach, or null for whoever has none. See <see cref="Grapple"/>.</summary>
        public Crowd? Quarry { get; private set; }

        /// <summary>Whether anybody of this kind takes up room. Whoever burns or has gone out like a candle does not.</summary>
        public static bool IsSolid(in EntityState e)
        {
            if (Targets.IsBeast(e.Kind)) return true;
            return FiendNature.KindOf(e.Kind) != null && e.Animation != "burn" && !(e.Animation == "out" && e.AnimationTime > 0.12);
        }

        /// <param name="before">Everybody as the snapshot before this one told of them.</param>
        /// <param name="seconds">Between the two.</param>
        public void Begin(SnapshotMessage m, Dictionary<int, Remote> before, double seconds)
        {
            for (double reach = Reach; ; reach *= 0.7) { Gather(m, before, seconds, reach); if (!Ahead.IsTooMuch) return; }
        }

        private void Gather(SnapshotMessage m, Dictionary<int, Remote> before, double seconds, double reach)
        {
            Ahead.Clear(); _thrown.Clear(); _waders.Clear();
            Body b = m.Self.Body;
            if (m.Self.HasHook) (Quarry ??= new Crowd(Hooking.Quarry)).Clear(); else Quarry = null;
            double sight = Quarry == null ? reach : Math.Max(reach, Hooking.Reach + 3);
            for (int i = 0; i < m.Entities.Count; i++)
            {
                EntityState e = m.Entities[i];
                bool isBeast = Targets.IsBeast(e.Kind);
                FiendKind? kind = isBeast ? null : FiendNature.KindOf(e.Kind);
                if (!isBeast && kind == null) continue;
                double dx = e.X - b.X, dz = e.Z - b.Z, d2 = dx * dx + dz * dz;
                if (d2 > sight * sight || !IsSolid(e)) continue;
                var f = new Bulk { Id = e.Id, X = e.X, Z = e.Z, Presses = e.Animation == "press" };
                if (kind is FiendKind k) { FiendNature n = FiendNature.Of(k); f.Radius = n.Radius; f.Weight = n.Weight; }
                else { f.Radius = Species.Of(Targets.CreatureOf(e.Kind)).Radius; f.Weight = Bodies.Great; }
                if (seconds > 0 && seconds < 0.3 && before.TryGetValue(e.Id, out Remote? r))
                {
                    double vx = (e.X - r.State.X) / seconds, vz = (e.Z - r.State.Z) / seconds;
                    if (vx * vx + vz * vz < Fastest * Fastest) { f.VelocityX = vx; f.VelocityZ = vz; }
                }
                if (kind == FiendKind.Murmur) _waders.Add(e.Id);
                if (e.Animation == "thrown" || e.Animation == "stumble") _thrown.Add(e.Id);
                Quarry?.Add(f);
                // Only a touch asks who is level with him. The hook follows the ground, and the server lets it take hold of whoever stands higher or lower.
                if (d2 > reach * reach || !Bodies.AreLevel(e.Y, b.Y)) continue;
                Ahead.Add(f);
            }
        }

        /// <summary>Whoever is near stands where they were just foretold, and the others go on as they went.</summary>
        private void StepQuarry(Crowd quarry)
        {
            for (int i = 0; i < quarry.Count; i++)
            {
                ref Bulk f = ref quarry[i];
                int at = -1;
                for (int k = 0; k < Ahead.Count && at < 0; k++) if (Ahead[k].Id == f.Id) at = k;
                if (at >= 0) { f = Ahead[at]; continue; }
                f.X += f.VelocityX * Simulation.Step; f.Z += f.VelocityZ * Simulation.Step;
                f.VelocityX *= Fades; f.VelocityZ *= Fades;
            }
        }

        /// <summary>One step further, after the player has taken theirs.</summary>
        /// <param name="physics">What the server asks as well, so that nobody is foretold to go where a trunk stands.</param>
        public void Step(Body b, IPhysics physics)
        {
            const double dt = Simulation.Step;
            Weapon weapon = Weapons.Get(b.Weapon);
            Attack? stroke = weapon.Ranged ? null : weapon.AttackFor(b.Action);
            if (stroke != null && !stroke.Lands(b.ActionTime)) stroke = null;
            for (int i = 0; i < Ahead.Count; i++)
            {
                ref Bulk f = ref Ahead[i];
                if (stroke != null && f.Presses && f.IsSmall && IsStruck(b, stroke, f)) Fell(ref f, b, stroke);
                f.X += f.VelocityX * dt; f.Z += f.VelocityZ * dt;
                double fades = _thrown.Contains(f.Id) ? ThrownFades : Fades;
                f.VelocityX *= fades; f.VelocityZ *= fades;
                double dx = f.X - b.X, dz = f.Z - b.Z, d = Math.Sqrt(dx * dx + dz * dz), gap = d - f.Radius - Moving.Radius;
                if (gap > 0.1 || d < 1e-6) continue;
                // It comes up against the player and no further. The server stops it there too.
                dx /= d; dz /= d;
                double into = -(f.VelocityX * dx + f.VelocityZ * dz);
                if (into > 0) { f.VelocityX += dx * into; f.VelocityZ += dz * into; }
                if (f.IsSmall && Bodies.GiveWay(b, f.Id, f.X, f.Z, f.Radius, f.Weight, out double mx, out double mz, out double tx, out double tz))
                {
                    if ((tx != 0 || tz != 0) && _thrown.Add(f.Id)) { f.VelocityX = tx * 7; f.VelocityZ = tz * 7; f.Presses = false; }
                    Nudge(ref f, mx, mz, physics);
                }
            }
            if (Quarry != null) StepQuarry(Quarry);
        }

        private static bool IsStruck(Body b, Attack stroke, in Bulk f)
        {
            double dx = f.X - b.X, dz = f.Z - b.Z;
            return Math.Sqrt(dx * dx + dz * dz) - f.Radius <= stroke.Reach && Math.Abs(GameMath.WrapAngle(GameMath.Heading(dx, dz) - b.Yaw)) <= stroke.Arc + 0.25;
        }

        /// <summary>
        /// The player's own stroke finds one that leans on them: a heavy stroke throws it, and a light one that takes
        /// enough of it makes it reel, and then it leans no more. Without this the player was drawn as still pushed by those
        /// whom they had just thrown off.
        /// </summary>
        private void Fell(ref Bulk f, Body b, Attack stroke)
        {
            bool isHeavy = b.Action == ActionId.Heavy;
            double health = FiendNature.Of(_waders.Contains(f.Id) ? FiendKind.Murmur : FiendKind.Ribling).Health * Depth.Of(Depth.StepAt(b.X, b.Z)).SmallHealth;
            if (!isHeavy && stroke.Damage < health * Bodies.FootingShare) return;
            f.Presses = false;
            if (!isHeavy || !_thrown.Add(f.Id)) return;
            double dx = f.X - b.X, dz = f.Z - b.Z, d = Math.Max(1e-6, Math.Sqrt(dx * dx + dz * dz));
            double metres = Bodies.HeavyThrow * Callings.Get(b.Calling).Push;
            f.VelocityX = dx / d * metres * 7; f.VelocityZ = dz / d * metres * 7;
        }

        /// <summary>As far as there is room, and along a wall when not straight on: the same as the server does with it.</summary>
        private void Nudge(ref Bulk f, double dx, double dz, IPhysics physics)
        {
            if (IsClosed(f, f.X, f.Z, physics) || !IsClosed(f, f.X + dx, f.Z + dz, physics)) { f.X += dx; f.Z += dz; }
            else if (!IsClosed(f, f.X + dx, f.Z, physics)) f.X += dx;
            else if (!IsClosed(f, f.X, f.Z + dz, physics)) f.Z += dz;
        }

        private bool IsClosed(in Bulk f, double x, double z, IPhysics physics) => _waders.Contains(f.Id) ? physics.IsWalled(x, z, f.Radius) : physics.IsBlocked(x, z, f.Radius);
    }
}
