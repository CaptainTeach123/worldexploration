#nullable enable
using System;

namespace LongNight.Rules
{
    // Blows, in both directions.
    public sealed partial class GameServer
    {
        /// <summary>Lands a creature's blow on everyone in reach. False when somebody parried it.</summary>
        public bool Strike(Beast beast, in Blow blow)
        {
            foreach (ServerPlayer p in _players)
            {
                if (!p.IsUp || !p.IsHere) continue;
                Body b = p.Body;
                double d = beast.DistanceTo(b.X, b.Z);
                if (d > blow.Reach + Moving.Radius || (d > 1 && beast.AngleTo(b.X, b.Z) > blow.Arc) || Math.Abs(b.Y - beast.Y) > 2.5) continue;
                if (b.Action == ActionId.Dodge && b.ActionTime >= Moving.DodgeSafeFrom && b.ActionTime <= Moving.DodgeSafeUntil) continue;
                bool guarded = !blow.Unstoppable && b.Action == ActionId.Block && Math.Abs(GameMath.WrapAngle(GameMath.Heading(beast.X - b.X, beast.Z - b.Z) - b.Yaw)) < 1.1;
                if (guarded && b.ActionTime < p.Calling.ParryTime)
                {
                    ReportHit(beast.Id, p.Id, 0, beast.X, beast.Y + 1, beast.Z, HitResult.Parry);
                    PlaySound("parry", b.X, b.Y + 1.2, b.Z, 1);
                    return false;
                }
                double damage = guarded ? TakeOnGuard(p, blow.Damage) : blow.Damage;
                if (!guarded)
                {
                    b.Begin(ActionId.Stagger);
                    if (blow.Snuffs && p.LanternLit) { p.LanternLit = false; Toast(p, "Your lantern gutters out."); }
                }
                damage *= p.Calling.Hide;
                Hurt(p, damage);
                ReportHit(p.Id, beast.Id, damage, b.X, b.Y + 1.1, b.Z, guarded ? HitResult.Block : HitResult.Hit);
                PlaySound(guarded ? "parry" : "flesh", b.X, b.Y + 1.1, b.Z, 0.8);
            }
            return true;
        }

        /// <summary>Returns what comes through a raised guard. A guard without stamina behind it breaks.</summary>
        private static double TakeOnGuard(ServerPlayer p, double damage)
        {
            Body b = p.Body;
            b.Stamina -= Stamina.BlockHit;
            b.StaminaDelay = 0.8;
            if (b.Stamina > 0) return damage * (Weapons.Get(b.Weapon).BlockThrough * p.Calling.Guard);
            b.Stamina = 0;
            b.Begin(ActionId.Stagger);
            return damage * 0.7;
        }

        private void Hurt(ServerPlayer p, double damage)
        {
            if (!p.IsUp) return;
            p.Health -= damage; p.LastHurt = Now; p.Reviving = 0; p.Cooking = null;
            if (p.IsUp) return;
            p.Health = 0; p.DownSince = Now; p.LanternLit = false;
            p.Body.Begin(ActionId.Down);
            Tell(new DeathEvent(p.Id));
            ToastAll($"{p.Name} has fallen.", p);
        }

        /// <summary>Runs after each step of a player. Does nothing except while a stroke can land.</summary>
        private void Attack(ServerPlayer p)
        {
            Body b = p.Body;
            Weapon weapon = Weapons.Get(b.Weapon);
            Attack? attack = weapon.AttackFor(b.Action);
            if (attack == null || !attack.Lands(b.ActionTime)) return;
            bool silvered = p.SilverUntil > Now;
            if (weapon.Ranged) { if (!p.HasFired) Shoot(p, attack, silvered); return; }
            foreach (Beast c in _beasts)
            {
                if (c.Asleep || c.Hidden || p.Struck.Contains(c.Id) || c.DistanceTo(b.X, b.Z) - c.Species.Radius > attack.Reach) continue;
                if (Math.Abs(GameMath.WrapAngle(GameMath.Heading(c.X - b.X, c.Z - b.Z) - b.Yaw)) > attack.Arc + 0.25) continue;
                p.Struck.Add(c.Id);
                Wound(c, p, attack.Damage, b.Weapon, silvered, attack.Stagger);
            }
            if (p.Struck.Count == 0) MakeNoise(b.X, b.Z, 16, p.Id);
        }

        private void Shoot(ServerPlayer p, Attack attack, bool silvered)
        {
            Body b = p.Body;
            p.HasFired = true;
            if (!p.Pack.TryTake(ItemId.Bolt, 1)) { Toast(p, "No quarrels."); return; }
            double dx = StableMath.Sin(b.Yaw), dz = StableMath.Cos(b.Yaw);
            Thing bolt = Place(EntityKind.Bolt, b.X + dx * 0.6, b.Y + 1.4, b.Z + dz * 0.6);
            bolt.Yaw = b.Yaw; bolt.VelocityX = dx * 52; bolt.VelocityY = 1.2; bolt.VelocityZ = dz * 52;
            bolt.Damage = attack.Damage; bolt.Silvered = silvered; bolt.Owner = p.Id; bolt.Until = Now + 1.6;
            MakeNoise(b.X, b.Z, 20, p.Id);
        }

        internal void Wound(Beast c, ServerPlayer by, double damage, WeaponId weapon, bool silvered, double stagger)
        {
            double effect = c.Species.HurtBy(c, weapon, silvered), dealt = damage * effect * by.Calling.Might;
            c.Health -= dealt;
            ReportHit(c.Id, by.Id, dealt, c.X, c.Y + Math.Min(1.3, c.Species.Height * 0.6), c.Z, effect < 0.5 ? HitResult.Immune : HitResult.Hit);
            PlaySound("flesh", c.X, c.Y + 1, c.Z, effect < 0.5 ? 0.35 : 1);
            MakeNoise(c.X, c.Z, 30, by.Id);
            c.Memory.Note(by.Id, by.Body.X, by.Body.Z, Now, 1);
            if (c.Kind == CreatureKind.Warden)
            {
                c.Drive = 1;
                if (c.States.Current == WardenStates.Rooted || c.States.Current == WardenStates.Appeased) c.States.Go(WardenStates.Watch);
            }
            if (c.Kind == CreatureKind.Hound && stagger * effect >= 0.5) c.States.Go(HoundStates.Reel);
            if (c.Health <= 0) Slay(c);
        }

        private void Slay(Beast c)
        {
            bool isWarden = c.Kind == CreatureKind.Warden;
            c.Health = c.Species.Health; c.Asleep = true; c.Hidden = true;
            Tell(new DeathEvent(c.Id), c.X, c.Z);
            PlaySound(isWarden ? "groan" : "shriek", c.X, c.Y + 1, c.Z, 1);
            _calmUntil = Now + 200;
            foreach (ServerPlayer p in _players) if (p.DistanceTo(c.X, c.Z) < 60) Gain(p, ItemId.Coin, isWarden ? 80 : 30);
        }

        private void ReportHit(int target, int by, double damage, double x, double y, double z, HitResult result) =>
            Tell(new HitEvent(target, by, (int)GameMath.RoundHalfUp(damage), GameMath.RoundTo(x), GameMath.RoundTo(y), GameMath.RoundTo(z), result), x, z);
    }
}
