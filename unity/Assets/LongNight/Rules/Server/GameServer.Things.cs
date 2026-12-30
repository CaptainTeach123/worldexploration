#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // Camp fires, wards, quarrels in flight and everything else that lies in the world.
    public sealed partial class GameServer
    {
        private const int BoltSteps = 3;

        private void MakeCamp(ServerPlayer p)
        {
            Body b = p.Body;
            double x = b.X + StableMath.Sin(b.Yaw) * 1.8, z = b.Z + StableMath.Cos(b.Yaw) * 1.8;
            if (Map.IsSanctuary(b.X, b.Z)) { Toast(p, "Not inside the walls."); return; }
            if (Physics.IsBlocked(x, z, 0.7) || Map.Terrain.Slope(x, z) > 0.45 || Map.Terrain.Bridge.Covers(x, z)) { Toast(p, "The ground here will not hold a fire."); return; }
            if (FireNear(x, z, 6) != null) { Toast(p, "There is a fire here already."); return; }
            if (!p.Pack.TryTake(ItemId.Wood, Survival.FireStartWood)) { Toast(p, $"A camp needs {Survival.FireStartWood} pieces of firewood."); return; }
            Thing fire = Place(EntityKind.Fire, x, z);
            fire.Yaw = b.Yaw; fire.Fuel = Survival.FireStartWood * Survival.FireFuelPerWood;
            p.CampFire = fire.Id;
            Offend(x, z, 0.3);
        }

        private void FeedFire(ServerPlayer p, Thing fire)
        {
            if (!p.Pack.TryTake(ItemId.Wood, 1)) { Toast(p, "You have no wood to feed it."); return; }
            fire.Fuel = Math.Min(Survival.FireFuelMax, fire.Fuel + Survival.FireFuelPerWood);
            p.CampFire = fire.Id;
        }

        /// <summary>The nearest burning fire within a distance.</summary>
        public NearFire? FireNear(double x, double z, double radius)
        {
            NearFire? best = null;
            double nearest = radius;
            for (int i = 0; i < _things.Count; i++)
            {
                Thing t = _things[i];
                if (!t.IsBurning) continue;
                double d = GameMath.Distance(t.X, t.Z, x, z);
                if (d < nearest) { nearest = d; best = new NearFire(t.X, t.Z, d); }
            }
            return best;
        }

        /// <summary>True inside a ring of salt.</summary>
        public bool IsWarded(double x, double z)
        {
            for (int i = 0; i < _things.Count; i++)
            {
                Thing t = _things[i];
                if (t.Kind == EntityKind.Ward && GameMath.Distance(t.X, t.Z, x, z) < Survival.WardRadius) return true;
            }
            return false;
        }

        private void StepThings()
        {
            for (int i = _things.Count - 1; i >= 0; i--)
            {
                Thing t = _things[i];
                if (t.Until != 0 && Now > t.Until) { _things.Remove(t.Id); continue; }
                if (t.IsBurning) Burn(t);
                else if (t.Kind == EntityKind.Gather) { if (t.Amount == 0 && Now > t.GrowsBackAt) t.Amount = 2; }
                else if (t.Kind == EntityKind.Bolt) Fly(t);
            }
        }

        private void Burn(Thing fire)
        {
            fire.Fuel = Math.Max(0, fire.Fuel - Dt * _weather.FireBurnRate);
            // Ashes stay for a minute, and can be fed back to life.
            if (fire.Fuel > 0) { fire.Until = 0; return; }
            fire.Until = Now + 60;
            foreach (ServerPlayer p in _players) if (p.DistanceTo(fire.X, fire.Z) < 25) Toast(p, "The fire dies.");
        }

        private void Fly(Thing bolt)
        {
            bolt.VelocityY -= 9.8 * Dt;
            for (int k = 0; k < BoltSteps; k++)
            {
                bolt.X += bolt.VelocityX * Dt / BoltSteps; bolt.Y += bolt.VelocityY * Dt / BoltSteps; bolt.Z += bolt.VelocityZ * Dt / BoltSteps;
                Beast? struck = BeastAt(bolt.X, bolt.Y, bolt.Z);
                if (struck != null)
                {
                    ServerPlayer? owner = FindPlayer(bolt.Owner);
                    if (owner != null) Wound(struck, owner, bolt.Damage, WeaponId.Crossbow, bolt.Silvered, 1);
                }
                else if (bolt.Y >= Physics.GroundHeight(bolt.X, bolt.Z) && !Physics.IsBlocked(bolt.X, bolt.Z, 0)) continue;
                _things.Remove(bolt.Id);
                return;
            }
        }

        private Beast? BeastAt(double x, double y, double z)
        {
            foreach (Beast b in _beasts)
                if (!b.Asleep && !b.Hidden && b.DistanceTo(x, z) < b.Species.Radius + 0.35 && y > b.Y && y < b.Y + b.Species.Height + 0.2) return b;
            return null;
        }

        /// <summary>
        /// Trunks are only known near someone. So what grows here is moved out of them as a player comes near, not
        /// all at once at the start.
        /// </summary>
        private void SettleGatherSpots(double x, double z)
        {
            foreach (Thing t in _gatherSpots)
            {
                if (t.Settled || GameMath.Distance(t.X, t.Z, x, z) >= 70) continue;
                t.Settled = true;
                GroundPoint open = Forage.OpenGround(Physics, t.X, t.Z);
                if (open.X == t.X && open.Z == t.Z) continue;
                t.X = open.X; t.Z = open.Z; t.Y = Physics.GroundHeight(open.X, open.Z);
            }
        }
    }
}
