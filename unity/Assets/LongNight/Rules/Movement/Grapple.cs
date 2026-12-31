#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>
    /// The hook of the Veteran. It flies, takes hold and hauls inside <see cref="PlayerStep"/>, from the body and the foes
    /// that the step is given, so that a client foretells all of what happens to himself. What happens to those who are
    /// caught is decided by the server alone: see GameServer.Veteran.cs.
    /// </summary>
    public static class Grapple
    {
        /// <summary>Metres above the feet at which it flies, and the most that it rises or falls in a step to follow the ground.</summary>
        internal const double Arm = 1.2;
        private const double Climbs = 0.35, Dt = Simulation.Step;
        /// <summary>A step in which he comes no further than this is one against something solid.</summary>
        private const double Held = 0.03;

        /// <summary>What stops him from shooting it, or null when nothing does. The server and the client both ask.</summary>
        /// <param name="wait">Seconds until the chain is wound up.</param>
        public static string? WhyNot(Body b, double wait)
        {
            if (!Callings.Get(b.Calling).HasHook) return "You have two hands, and no hook.";
            if (wait > 0) return "The chain is not wound up yet.";
            return b.Stamina < PlayerStep.NearlySpent ? "You have no breath left for it." : null;
        }

        /// <summary>Whether the step has to be told of the foes further away.</summary>
        public static bool NeedsFoes(Body b) => b.HookOut > 0 || b.HookHolds != 0 || b.Action == ActionId.Hook;

        /// <summary>The chain is slack and runs back on to its drum. Whoever was hauled comes to a stand within half a pace, and not in the river.</summary>
        public static void LetGo(Body b)
        {
            double speed = b.HookHolds == 0 || b.Action == ActionId.Dodge ? 0 : b.Speed;
            if (speed > Moving.Travel) { b.VelocityX *= Moving.Travel / speed; b.VelocityZ *= Moving.Travel / speed; }
            b.HookOut = 0; b.HookHolds = 0;
            if (b.Action == ActionId.Haul) b.Begin(ActionId.Move);
        }

        /// <summary>At the end of every step of a player.</summary>
        /// <param name="foes">Whoever could be caught, solid and in sight. Friends, townsfolk and decoys are never among them.</param>
        /// <param name="came">Metres that the body has just moved.</param>
        internal static void Step(Body b, IPhysics physics, Crowd? foes, double came)
        {
            if (b.Action == ActionId.Hook && b.ActionTime >= Hooking.Leaves && b.ActionTime - Dt < Hooking.Leaves) LeaveArm(b, b.Yaw);
            if (b.HookOut <= 0 && b.HookHolds == 0) return;
            if (b.Action == ActionId.Stagger || b.Action == ActionId.Drag || b.Action == ActionId.Down || b.Action == ActionId.Dead) { LetGo(b); return; }
            if (b.HookHolds == 0) Fly(b, physics, foes);
            if (b.HookHolds != 0) Hold(b, physics, foes, came);
        }

        /// <summary>The whole flight at once, if everybody stood still. The body needs only a place.</summary>
        /// <returns>The id of whoever would be caught, or 0.</returns>
        public static int Foretell(Body b, double yaw, IPhysics physics, Crowd foes)
        {
            LeaveArm(b, yaw);
            while (b.HookOut > 0 && b.HookHolds == 0) Fly(b, physics, foes);
            return b.HookHolds;
        }

        private static void LeaveArm(Body b, double yaw) { b.HookX = b.X; b.HookY = b.Y + Arm; b.HookZ = b.Z; b.HookYaw = yaw; b.HookOut = 1e-6; b.HookHolds = 0; }

        private static void Fly(Body b, IPhysics physics, Crowd? foes)
        {
            double s = StableMath.Sin(b.HookYaw), c = StableMath.Cos(b.HookYaw), step = Math.Min(Hooking.Speed * Dt, Hooking.Reach - b.HookOut), nearest = double.PositiveInfinity;
            int caught = 0;
            for (int i = 0; foes != null && i < foes.Count; i++)
            {
                ref readonly Bulk f = ref foes[i];
                double dx = f.X - b.HookX, dz = f.Z - b.HookZ, along = dx * s + dz * c, aside = dx * c - dz * s, wide = f.Radius + Hooking.Width;
                if (along <= 0 || Math.Abs(aside) >= wide) continue;
                double meets = Math.Max(0, along - Math.Sqrt(wide * wide - aside * aside));
                if (meets > step || meets >= nearest || Math.Abs(physics.GroundHeight(f.X, f.Z) + Arm - b.HookY) > 1.5) continue;
                if (!IsOpen(physics, b.HookX + s * meets, b.HookY, b.HookZ + c * meets, f.X, f.Z, f.Radius)) continue;
                nearest = meets; caught = f.Id;
            }
            double up = GameMath.Clamp(physics.GroundHeight(b.HookX + s * step, b.HookZ + c * step) + Arm - b.HookY, -Climbs, Climbs), length = Math.Sqrt(step * step + up * up);
            double free = length < 1e-9 ? 0 : physics.Raycast(b.HookX, b.HookY, b.HookZ, s * step / length, up / length, c * step / length, length) / length;
            if (caught != 0 && nearest <= step * free + 1e-9) { b.HookX += s * nearest; b.HookZ += c * nearest; b.HookOut += nearest; b.HookHolds = caught; return; }
            b.HookX += s * step * free; b.HookY += up * free; b.HookZ += c * step * free; b.HookOut += step * free;
            if (free < 1 || b.HookOut >= Hooking.Reach - 1e-6) LetGo(b);
        }

        /// <summary>
        /// The claws take hold a hand before they touch. So a body behind a thin wall can be near enough, and the way from the
        /// hook to its skin has to be open too.
        /// </summary>
        public static bool IsOpen(IPhysics physics, double x, double y, double z, double toX, double toZ, double radius)
        {
            double dx = toX - x, dz = toZ - z, d = StableMath.Hypot(dx, dz), left = d - radius;
            return left <= 1e-6 || physics.Raycast(x, y, z, dx / d, 0, dz / d, left) >= left - 1e-6;
        }

        /// <summary>Only a great beast concerns the body. It is too heavy to come, so he goes.</summary>
        private static void Hold(Body b, IPhysics physics, Crowd? foes, double came)
        {
            int at = -1;
            for (int i = 0; foes != null && i < foes.Count && at < 0; i++) if (foes[i].Id == b.HookHolds) at = i;
            if (at < 0) { if (b.Action == ActionId.Haul) LetGo(b); return; }
            ref readonly Bulk f = ref foes![at];
            if (f.Weight < Bodies.Great) return;
            double dx = f.X - b.X, dz = f.Z - b.Z, d = StableMath.Hypot(dx, dz), left = d - f.Radius - Moving.Radius - Hooking.HaulBefore;
            if (b.Action == ActionId.Dodge || left < 0.1) { LetGo(b); return; }
            dx /= d; dz /= d;
            b.DodgeX = b.X + dx * left; b.DodgeZ = b.Z + dz * left;
            if (b.Action != ActionId.Haul)
            {
                // In the middle of a thrust he finishes it first.
                if (b.Action == ActionId.Hook || PlayerStep.CanAct(b)) { b.Begin(ActionId.Haul); b.Yaw = GameMath.Heading(dx, dz); }
                return;
            }
            b.Yaw = GameMath.DampAngle(b.Yaw, GameMath.Heading(dx, dz), 16, Dt);
            if (b.ActionTime >= Hooking.HaulTime || (b.ActionTime > 0.15 && came < Held)) LetGo(b);
            else if (IsBarred(b, dx, dz, physics)) { b.VelocityX = b.VelocityZ = 0; LetGo(b); }
        }

        /// <summary>Never into the river, through anything solid or over an edge.</summary>
        private static bool IsBarred(Body b, double dx, double dz, IPhysics physics)
        {
            double x = b.X + dx * 0.9, z = b.Z + dz * 0.9;
            return (physics.IsBlocked(x, z, 0) && !physics.IsBlocked(b.X, b.Z, 0)) || physics.GroundHeight(x, z) < b.Y - 1.1;
        }
    }
}
