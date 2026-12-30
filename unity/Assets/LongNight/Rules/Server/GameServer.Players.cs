#nullable enable
using System;

namespace LongNight.Rules
{
    // What happens to each player on every tick.
    public sealed partial class GameServer
    {
        private void StepPlayers()
        {
            for (int i = 0; i < _players.Count;)
            {
                ServerPlayer p = _players[i];
                StepPlayer(p);
                if (!p.IsHere && Now - p.LeftAt > HoldPlaceFor) Remove(p); else i++;
            }
        }

        private void StepPlayer(ServerPlayer p)
        {
            // Somebody who wakes elsewhere gets a new body. The rest of this tick still belongs to the old one.
            Body b = p.Body;
            p.InputBudget = Math.Min(Simulation.InputBudgetMax, p.InputBudget + 1);
            if (p.IsUp) RunCommands(p); else LieDown(p);
            BurnLantern(p);

            double speed = b.Speed;
            p.NextNoise -= Dt;
            if (speed > 0.5 && p.NextNoise < 0) { p.NextNoise = NoiseLasts; MakeNoise(b.X, b.Z, speed > RunningSpeed ? 24 : speed > 2.5 ? 13 : 4, p.Id); }
            if (p.IsUp)
            {
                Rest(p, b);
                StepBelly(p, speed);
            }
            if (p.Reviving != 0) Raise(p, b, speed);
            if (TickCount % 15 == 0) LookAround(p, b);
        }

        /// <summary>Uses waiting commands. They are metered against real time, so sending faster does not move anyone faster.</summary>
        private void RunCommands(ServerPlayer p)
        {
            Body b = p.Body;
            for (int n = 0; p.Commands.Count > 0 && n < Simulation.MaxInputsPerTick && p.InputBudget >= 1; n++)
            {
                InputCommand c = p.Commands.Dequeue();
                p.Acknowledged = c.Sequence; p.Held = c.Buttons; p.InputBudget--;
                ActionId action = b.Action;
                double time = b.ActionTime;
                PlayerStep.Run(b, c, Physics);
                if (b.Action != action || b.ActionTime < time)
                {
                    p.Struck.Clear(); p.HasFired = false;
                    if (Weapons.Get(b.Weapon).AttackFor(b.Action) != null) PlaySound("swing", b.X, b.Y + 1.2, b.Z, 0.6);
                }
                Attack(p);
            }
        }

        private void LieDown(ServerPlayer p)
        {
            if (p.Commands.Count > 0) { p.Acknowledged = p.LastQueued; p.Commands.Clear(); }
            p.Body.ActionTime += Dt;
            bool hasHelp = false;
            foreach (ServerPlayer q in _players) hasHelp |= q != p && q.IsHere && q.IsUp;
            if (Now - p.DownSince > (hasHelp ? Survival.BleedOut : 6)) Respawn(p);
        }

        /// <summary>Wakes beside the last fire, or in Gravehaven, with half the coin.</summary>
        private void Respawn(ServerPlayer p)
        {
            Thing? fire = _things.Find(p.CampFire);
            bool lit = fire != null && fire.Fuel > 0;
            double x = lit ? fire!.X + 1.6 : Gravehaven.SpawnX, z = lit ? fire!.Z + 1.6 : Gravehaven.SpawnZ;
            p.Pack[ItemId.Coin] /= 2;
            p.Health = 60; p.Food = Math.Max(p.Food, 35);
            p.Body = new Body(x, Physics.GroundHeight(x, z) + 0.1, z, 0) { Weapon = p.Body.Weapon, Calling = p.CallingId };
            FocusOnPlayers();
            Toast(p, lit ? "You wake beside your fire." : "You wake in Gravehaven. No one will say who carried you.");
        }

        private void BurnLantern(ServerPlayer p)
        {
            if (!p.LanternLit) return;
            p.Oil = Math.Max(0, p.Oil - Survival.LanternBurn * Dt);
            if (p.Oil > 0) return;
            p.LanternLit = false;
            Toast(p, "The lantern burns dry.");
        }

        /// <summary>Slow healing by a fire or inside walls, for anyone who is not hungry and has not been hurt lately.</summary>
        private void Rest(ServerPlayer p, Body b)
        {
            if (Now - p.LastHurt <= 8 || p.Health >= 100 || b.Hungry) return;
            if (FireNear(b.X, b.Z, 5) != null || Map.IsSanctuary(b.X, b.Z)) p.Health = Math.Min(100, p.Health + Dt * 1.6);
        }

        /// <summary>Helps a fallen companion up. Takes a while, and both must stay where they are.</summary>
        private void Raise(ServerPlayer p, Body b, double speed)
        {
            ServerPlayer? q = FindPlayer(p.Reviving);
            if (q == null || q.IsUp || GameMath.Distance(b.X, b.Z, q.Body.X, q.Body.Z) > 2.8 || speed > 1) { p.Reviving = 0; return; }
            p.ReviveTime += Dt;
            if (p.ReviveTime < Survival.ReviveTime) return;
            q.Health = 35; q.Body.Begin(ActionId.Move);
            p.Reviving = 0;
            ToastAll($"{p.Name} pulls {q.Name} back to their feet.");
        }

        private void LookAround(ServerPlayer p, Body b)
        {
            SettleGatherSpots(b.X, b.Z);
            Region region = Map.RegionAt(b.X, b.Z);
            if (region != p.Region)
            {
                if (p.Region == Region.Gravehaven) Advance(TriggerKind.Leave, "gravehaven");
                if (region == Region.Abbey) Advance(TriggerKind.Reach, "abbey");
                p.Region = region;
            }
            // Nobody should fall through the world. If someone does, put them back on it.
            if (b.Y < Map.Terrain.RiverHeight - 6 && Map.Height(b.X, b.Z) > b.Y + 3) b.Y = Physics.GroundHeight(b.X, b.Z) + 0.2;
        }
    }
}
