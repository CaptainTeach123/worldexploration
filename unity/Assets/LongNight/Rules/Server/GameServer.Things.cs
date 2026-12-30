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
            int wood = _charms.CampWood(p);
            if (!p.Pack.TryTake(ItemId.Wood, wood)) { Toast(p, wood == 1 ? "A camp needs a piece of firewood." : $"A camp needs {wood} pieces of firewood."); return; }
            Thing fire = Place(EntityKind.Fire, x, z);
            fire.Yaw = b.Yaw; fire.Owner = p.Id; fire.Fuel = Survival.FireStartWood * _pace.FirePerWood;
            Offend(x, z);
        }

        private void FeedFire(ServerPlayer p, Thing fire)
        {
            if (!p.Pack.TryTake(ItemId.Wood, 1)) { Toast(p, "You have no wood to feed it."); return; }
            fire.Fuel = Math.Min(_pace.FireFuelMax, fire.Fuel + _pace.FirePerWood);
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

        /// <summary>The nearest thing of a kind within a distance.</summary>
        private Thing? ThingNear(EntityKind kind, double x, double z, double radius)
        {
            Thing? best = null;
            for (int i = 0; i < _things.Count; i++)
            {
                Thing t = _things[i];
                if (t.Kind != kind || (t.Until != 0 && Now > t.Until)) continue;
                double d = GameMath.Distance(t.X, t.Z, x, z);
                if (d < radius) { radius = d; best = t; }
            }
            return best;
        }

        internal bool IsFireOf(int player, double x, double z, double radius)
        {
            for (int i = 0; i < _things.Count; i++) if (_things[i].Owner == player && _things[i].IsBurning && GameMath.Distance(_things[i].X, _things[i].Z, x, z) < radius) return true;
            return false;
        }

        /// <summary>Puts down something that a player made, for a while.</summary>
        internal Thing PlaceFor(ServerPlayer p, EntityKind kind, double x, double z, double seconds)
        {
            Thing t = Place(kind, x, z);
            t.Owner = p.Id; t.Until = Now + seconds;
            return t;
        }

        private void StepThings()
        {
            for (int i = _things.Count - 1; i >= 0; i--)
            {
                Thing t = _things[i];
                if (t.Until != 0 && Now > t.Until) { _things.Remove(t.Id); continue; }
                if (t.IsBurning) Burn(t);
                else if (t.Kind == EntityKind.Gather) { if (t.Amount == 0 && t.AtDawn == 0) { t.GrowsBackAt -= _dayDt - Dt; if (Now > t.GrowsBackAt) t.Amount = 2; } }
                else if (t.Kind == EntityKind.Bolt) Fly(t);
                else if (t.Kind == EntityKind.Grove) Shelter(t);
            }
        }

        /// <summary>A grove heals by the hand that laid it. When that is gone from the world it grows on by itself.</summary>
        private void Shelter(Thing grove)
        {
            ServerPlayer? owner = FindPlayer(grove.Owner);
            foreach (ServerPlayer p in _players)
            {
                if (!p.IsUp || p.DistanceTo(grove.X, grove.Z) >= 5) continue;
                if (owner == null) Heal(p, grove.Strength * Dt); else Cure(owner, p, grove.Strength * Dt);
            }
        }

        private void Burn(Thing fire)
        {
            fire.Fuel = Math.Max(0, fire.Fuel - _dayDt * _weather.FireBurnRate);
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
                IFoe? struck = FoeAt(bolt.X, bolt.Y, bolt.Z);
                if (struck != null)
                {
                    ServerPlayer? owner = FindPlayer(bolt.Owner);
                    if (owner != null) Land(struck, new Blow { By = owner, Harm = bolt.Damage, Weapon = WeaponId.Crossbow, Silvered = bolt.Silvered, Stagger = 1, Flags = BlowFlags.First | BlowFlags.Bolt });
                }
                else if (bolt.Y >= Physics.GroundHeight(bolt.X, bolt.Z) && !Physics.IsBlocked(bolt.X, bolt.Z, 0)) continue;
                _things.Remove(bolt.Id);
                return;
            }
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
