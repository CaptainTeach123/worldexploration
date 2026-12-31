#nullable enable
using System;

namespace LongNight.Rules
{
    // The hook of the Veteran, as far as it concerns anybody but himself. Its flight and what it does to him are in Grapple.
    public sealed partial class GameServer
    {
        private readonly Crowd _quarry = new Crowd(Hooking.Quarry);

        private string? BeginHook(ServerPlayer p, double yaw)
        {
            string? why = Grapple.WhyNot(p.Body, p.SpellReadyAt - Now);
            if (why != null) return why;
            PlayerStep.Begin(p.Body, ActionId.Hook, yaw);
            p.SpellReadyAt = Now + Hooking.Wait;
            return null;
        }

        /// <summary>Everybody whom his hook could take hold of. Whoever is hidden is not among them, and neither are friends, townsfolk and decoys. Their places are those that clients are told, or half a centimetre could decide whether it bites a step earlier there than here.</summary>
        private Crowd? QuarryOf(ServerPlayer p)
        {
            if (!Grapple.NeedsFoes(p.Body)) return null;
            _quarry.Clear();
            foreach (IFoe f in Foes(p.Body.X, p.Body.Z, Hooking.Reach + 2))
                if (f.IsSolid) _quarry.Add(new Bulk { Id = f.Id, X = GameMath.RoundTo(f.X), Z = GameMath.RoundTo(f.Z), VelocityX = f.VelocityX, VelocityZ = f.VelocityZ, Radius = f.Radius, Weight = f.Weight });
            return _quarry;
        }

        /// <summary>Whatever follows from the step that his body has just taken.</summary>
        private void FollowHook(ServerPlayer p, ActionId act, double time, int held)
        {
            Body b = p.Body;
            if (act == ActionId.Hook && time < Hooking.Leaves && time + Dt >= Hooking.Leaves)
            {
                p.HookThing = Place(EntityKind.Hook, b.X, b.Y + Grapple.Arm, b.Z);
                p.HookThing.Owner = p.Id; p.HookSince = Now; p.HookBit = false; p.HookPull = 0;
                PlaySound(Sounds.HookShot, b.X, b.Y + 1.2, b.Z);
                MakeNoise(b.X, b.Z, 20, p.Id);
            }
            if (p.HookThing == null) return;
            if (held == 0 && b.HookHolds != 0) Bite(p);
            if (b.HookHolds == 0 && b.HookOut <= 0) WindUp(p);
        }

        private void Bite(ServerPlayer p)
        {
            Body b = p.Body;
            if (!(FindFoe(b.HookHolds) is IFoe foe)) { Grapple.LetGo(b); return; }
            p.HookBit = true;
            PlaySound(Sounds.HookBite, b.HookX, b.HookY, b.HookZ);
            Land(foe, new Blow { By = p, Harm = Hooking.Harm, Weapon = b.Weapon, Stagger = Hooking.Stagger, Flags = BlowFlags.Thrown });
            if (FindFoe(foe.Id) == null || !foe.CanBeStruck) { Grapple.LetGo(b); return; }
            _charms.HasHooked(p, foe);
            if (!(foe is Fiend f)) return;
            if (f.Nature.IsLeader) { p.HookPull = Hooking.LeaderComes; if (!f.IsPlanted) f.SpinTo(b.X, b.Z); return; }
            p.HookPull = Math.Max(6, (p.DistanceTo(f.X, f.Z) - Hooking.Before) / Hooking.DragTime);
            f.Sprawl(Hooking.DragTime + Hooking.Sprawl);
        }

        /// <summary>Between the steps of the demons and the moment in which all bodies are moved apart.</summary>
        private void DragTheHooked()
        {
            for (int i = 0; i < _players.Count; i++)
            {
                ServerPlayer p = _players[i];
                if (p.HookThing == null || p.Body.HookHolds == 0 || !(FindFoe(p.Body.HookHolds) is Fiend f)) continue;
                if (f.Nature.IsLeader ? DragLeader(p, f) : DragSmall(p, f)) continue;
                Grapple.LetGo(p.Body);
            }
        }

        /// <summary>One tick on the chain. False when it is there, or can come no further.</summary>
        private bool DragSmall(ServerPlayer p, Fiend f)
        {
            double dx = p.Body.X - f.X, dz = p.Body.Z - f.Z, d = StableMath.Hypot(dx, dz), left = d - Hooking.Before;
            if (!f.IsSolid) return false;
            f.Sprawl(Hooking.Sprawl);
            if (left <= 0.05) return false;
            dx /= d; dz /= d;
            bool isOpen = f.Pull(dx, dz, Math.Min(left, p.HookPull * Dt));
            foreach (Fiend o in _fiends)
            {
                double ox = o.X - f.X, oz = o.Z - f.Z, near = f.Nature.Radius + o.Nature.Radius + 0.2;
                if (o == f || o.Nature.IsLeader || !o.IsSolid || ox * ox + oz * oz > near * near || o.Thrown > 1.5) continue;
                // To the side on which it stands already.
                double side = ox * dz - oz * dx >= 0 ? 1 : -1;
                o.Shove(dz * side + dx * 0.3, -dx * side + dz * 0.3, Bodies.ShoulderThrow * p.Calling.Push); o.Trip();
            }
            return isOpen && left > p.HookPull * Dt;
        }

        private bool DragLeader(ServerPlayer p, Fiend f)
        {
            double dx = p.Body.X - f.X, dz = p.Body.Z - f.Z, d = StableMath.Hypot(dx, dz), step = Math.Min(p.HookPull, Math.Min(Hooking.LeaderComes / Hooking.LeaderTime * Dt, d - Hooking.LeaderBefore));
            if (step <= 0 || !f.IsSolid || f.IsPlanted) return false;
            f.SpinTo(p.Body.X, p.Body.Z);
            p.HookPull -= step;
            return f.Pull(dx / d, dz / d, step) && p.HookPull > 1e-6;
        }

        /// <summary>Shows everybody where it is, and takes it back from somebody who has fallen, gone or fallen silent.</summary>
        private void StepHooks()
        {
            foreach (ServerPlayer p in _players)
            {
                if (!(p.HookThing is Thing hook)) continue;
                Body b = p.Body;
                IFoe? held = b.HookHolds == 0 ? null : FindFoe(b.HookHolds);
                bool isOver = !p.IsUp || !p.IsHere || Now - p.HookSince > Hooking.MostTime || (b.HookHolds != 0 && (held == null || !held.IsSolid));
                if (isOver) Grapple.LetGo(b);
                if (b.HookHolds == 0 && b.HookOut <= 0) { WindUp(p); continue; }
                if (held != null) { hook.X = held.X; hook.Y = held.Y + Math.Min(Grapple.Arm, held.Height * 0.6); hook.Z = held.Z; hook.Holds = held.Id; }
                else { hook.X = b.HookX; hook.Y = b.HookY; hook.Z = b.HookZ; hook.Holds = 0; }
                hook.Yaw = b.HookYaw;
            }
        }

        /// <summary>The chain runs back. Sooner ready again when there was nothing at the end of it.</summary>
        private void WindUp(ServerPlayer p)
        {
            if (!(p.HookThing is Thing hook)) return;
            Body b = p.Body;
            _things.Remove(hook.Id);
            p.HookThing = null;
            if (p.HookBit) return;
            p.SpellReadyAt = Math.Min(p.SpellReadyAt, Now + Hooking.WaitMissed);
            PlaySound(Sounds.HookMiss, b.HookX, b.HookY, b.HookZ);
        }

        /// <summary>Takes the hook out of the world at once: for somebody who falls, leaves or is carried elsewhere.</summary>
        private void DropHook(ServerPlayer p) { Grapple.LetGo(p.Body); WindUp(p); }
    }
}
